// The engine designer: every choice of its window on a craft, undo, a mirrored pair, locked options, ends that match their neighbours, and designed engines at work.
// The window's own functions are used, reached by name, as a click would.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachQA
{
    public static class DesignerTests
    {
        const string Module = "KerbachDesignedEngine", Fuselage = "kerbachShape_procedural_fuselage";
        const float Near = .001f;       // metres between two joined nodes

        static Type Designer { get { return WindowTests.Find("EngineDesigner"); } }
        static object Window { get { return Reach.Static(Designer, "Window"); } }
        static object Family { get { return Reach.Static(WindowTests.Find("EngineFamily"), "One"); } }
        static string Now { get { return ((Func<string>)Reach.Get(Window, "now"))(); } }
        static string Get(string design, string key) { return (string)Reach.Call(Family, "Get", design, key); }
        static string Set(string design, string key, string value) { return (string)Reach.Call(Family, "Set", design, key, value); }

        /// <summary>A design: the usual one of a layout, with the choices in words such as "cover:2 shape:3".</summary>
        static string Design(string layout, string words)
        {
            string d = Set(Reach.CallStatic(WindowTests.Find("EngineDesign"), "Parse", "").ToString(), "layout", layout);
            foreach (string w in (words ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) d = Set(d, w.Split(':')[0], w.Split(':')[1]);
            return d;
        }

        static AvailablePart Info(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (info == null) throw new Exception("no such part: " + name);
            return info;
        }

        static string PartOf(string design) { return ((string)Reach.CallStatic(WindowTests.Find("EngineFamily"), "PartName", Get(design, "layout"), int.Parse(Get(design, "era")))).Replace('_', '.'); }
        static List<Part> Engines(IEnumerable<Part> parts) { return parts.Where(p => p != null && Reach.Module(p, Module) != null).ToList(); }
        static Part Engine { get { return Engines(EditorLogic.fetch.ship.parts).FirstOrDefault(); } }
        static string Text(Part engine, string field) { return (string)Reach.Get(Reach.Module(engine, Module), field) ?? ""; }
        static float Figure(Part engine, string name) { return (float)Reach.Get(Reach.Get(Reach.Module(engine, Module), "Figures"), name); }

        // ---- the window on a cockpit

        // on = cockpit; mount = empty mount, the cockpit's node, the mount's node; layout; with = choices that make more rows show
        // skip = tabs left alone; undo = choices, each made and taken back; presets = layout: opens these real engines and photographs them
        // looks = name | choices, one picture each; pair = craft (only read), engine on it twice, choices to make on the pair; lock = option part, tab, choice; many = how many engines at once
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart cockpit = Info(node.GetValue("on"));
            string[] w = Words(node.GetValue("mount"));
            AttachNode at = cockpit.partPrefab.FindAttachNode(w[1]);
            ConfigNode craft = Tests.OnePartCraft(cockpit);
            Tests.Snap(craft, Info(w[0]), w[1], at.position, at.orientation, w[2]);
            yield return Tests.Load(craft, cockpit, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            string layout = node.GetValue("layout"), start = Design(layout, node.GetValue("with"));
            string problem = (string)Reach.CallStatic(Designer, "Start", EditorLogic.fetch.ship.parts[1], null);
            if (problem != null) { result.Fail("Design your own: " + problem); yield break; }
            yield return ShapeTests.Settle(alive);
            Joined("as it opens", result);
            string first = Now;
            result.Notes.Add("it begins with " + Get(first, "layout") + ", era " + Get(first, "era"));
            if (Get(first, "layout") != layout)
            {
                string other = Set(first, "layout", layout);
                yield return Take(other, result, alive);
                yield return ShapeTests.Settle(alive);
                Joined("changed to " + layout, result);
                yield return Undo(alive);
                Same(first, "one undo of the layout", result);
                Joined("after undoing the layout", result);
            }
            yield return Take(start, result, alive);
            yield return ShapeTests.Settle(alive);

            if (node.GetValue("only") == "lock") { yield return Lock(Words(node.GetValue("lock")), report, alive); yield break; }
            yield return Choices(start, (node.GetValue("skip") ?? "").Split(',').Select(s => s.Trim()).ToList(), result, alive);
            yield return Take(start, result, alive);
            yield return ShapeTests.Settle(alive);
            foreach (string word in (node.GetValue("undo") ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string to = Set(start, word.Split(':')[0], word.Split(':')[1]);
                if (to == start) { result.Fail("test: " + word + " changes nothing"); continue; }
                yield return Take(to, result, alive);
                yield return ShapeTests.Settle(alive);
                yield return Undo(alive);
                Same(start, "one undo of " + word, result);
                Joined("after undoing " + word, result);
                if (Now != start) { yield return Take(start, result, alive); yield return ShapeTests.Settle(alive); }
            }
            Tests.LogProblems(report, errors, result);
            report.Write();

            if (node.HasValue("looks")) yield return Looks(node.GetValues("looks"), layout, report, alive);
            if (node.HasValue("presets")) yield return Presets(node.GetValue("presets").Split(',').Select(s => s.Trim()).ToList(), layout, report, alive);
            if (node.HasValue("lock")) yield return Lock(Words(node.GetValue("lock")), report, alive);
            Reach.CallStatic(WindowTests.Find("EngineWindow"), "Close");
            if (node.HasValue("many")) yield return Many(cockpit, int.Parse(node.GetValue("many")), layout, report, alive);
            if (node.HasValue("pair")) yield return Pair(Words(node.GetValue("pair")), layout, report, alive);
            Reach.CallStatic(WindowTests.Find("EngineWindow"), "Close");
        }

        // Every choice of every tab, each made from the same design; sliders to both ends.
        static IEnumerator Choices(string start, List<string> skip, Report.Result result, Action alive)
        {
            int made = 0, left = 0;
            float slowest = 0; string slow = "";
            var stuck = (Func<string, string, string>)Reach.Get(Window, "stuck");
            foreach (object tab in (IEnumerable)Reach.Call(Family, "Tabs", start))
            {
                if (skip.Contains((string)Reach.Get(tab, "id"))) continue;
                foreach (object row in (IEnumerable)Reach.Get(tab, "rows"))
                {
                    string key = (string)Reach.Get(row, "key");
                    var values = new List<string>();
                    var options = (IEnumerable)Reach.Get(row, "options");
                    float least = (float)Reach.Get(row, "least"), most = (float)Reach.Get(row, "most");
                    if (options != null) foreach (object o in options) { if (Reach.Get(o, "off") == null) values.Add((string)Reach.Get(o, "value")); else left++; }
                    else if (most > least) { values.Add(least.ToString(CultureInfo.InvariantCulture)); values.Add(most.ToString(CultureInfo.InvariantCulture)); }
                    foreach (string value in values)
                    {
                        if (stuck(key, value) != null) { left++; continue; }
                        string to = Set(start, key, value), what = key + ":" + value;
                        float from = Time.realtimeSinceStartup;
                        yield return Take(to, result, alive);
                        float took = Time.realtimeSinceStartup - from;
                        if (took > slowest) { slowest = took; slow = what; }
                        made++;
                        if (Now != to) { result.Fail(what + ": the craft has another design"); yield return Take(start, result, alive); continue; }
                        if (key != "shape" && Get(to, key) != value && options != null) result.Fail(what + " was not taken, it is " + Get(to, key));
                        Joined(what, result, false);
                    }
                }
            }
            result.Notes.Add(made + " choices made, " + left + " can't be made here; slowest " + slow + ", " + slowest.ToString("0.00") + " s");
        }

        static IEnumerator Looks(string[] looks, string layout, Report report, Action alive)
        {
            Report.Result result = report.Add("designer: looks of " + layout);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            var sheet = new Photo.Sheet(4, (looks.Length + 3) / 4);
            for (int i = 0; i < looks.Length; i++)
            {
                string[] l = looks[i].Split('|');
                yield return Take(Design(layout, l[1].Trim()), result, alive);
                yield return Picture(sheet, i, 4, l[0].Trim(), result);
            }
            Save(sheet, "designer_looks_" + layout, looks.Select(l => l.Split('|')[0].Trim()), 4, report, result);
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static IEnumerator Presets(List<string> layouts, string name, Report report, Action alive)
        {
            Report.Result result = report.Add("designer: real engines, " + string.Join(", ", layouts.ToArray()));
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            List<object> all = ((IEnumerable)Reach.Static(WindowTests.Find("EnginePreset"), "All")).Cast<object>().Where(p => layouts.Contains(Get((string)Reach.Get(p, "design"), "layout"))).ToList();
            var sheet = new Photo.Sheet(5, (all.Count + 4) / 5);
            for (int i = 0; i < all.Count; i++)
            {
                string title = (string)Reach.Get(all[i], "name");
                yield return Take((string)Reach.Get(all[i], "design"), result, alive);
                Joined(title, result, false);
                yield return Picture(sheet, i, 5, title, result);
            }
            Save(sheet, "designer_presets_" + name, all.Select(p => (string)Reach.Get(p, "name")), 5, report, result);
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static IEnumerator Picture(Photo.Sheet sheet, int i, int columns, string name, Report.Result result)
        {
            for (int k = 0; k < 3; k++) yield return null;
            yield return new WaitForEndOfFrame();
            if (Engine == null) { result.Fail(name + ": no engine to photograph"); yield break; }
            Photo.Look seen = sheet.Take(Engine, i % columns, i / columns);
            foreach (string p in seen.Problems) result.Fail(name + ": " + p);
            if (seen.Share < .005f) result.Fail(name + ": nothing to see in the picture");
            else if (seen.Brightness < .04f) result.Fail(name + ": the picture is black");
        }

        static void Save(Photo.Sheet sheet, string file, IEnumerable<string> names, int columns, Report report, Report.Result result)
        {
            sheet.Save(Path.Combine(report.Folder, file + ".jpg"));
            result.Pictures.Add(file + ".jpg");
            result.Notes.Add(columns + " in a row: " + string.Join(", ", names.ToArray()));
        }

        // The hidden parts are in no list; an option whose part can't be had is greyed out.
        static IEnumerator Lock(string[] w, Report report, Action alive)
        {
            Report.Result result = report.Add("designer: parts list and locked options");
            alive();
            Func<AvailablePart, bool> shown = p => { foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters) if (!rule.FilterCriteria(p)) return false; return true; };
            List<AvailablePart> hidden = PartLoader.LoadedPartsList.Where(p => p.name.StartsWith("kerbachDesign") || p.name.StartsWith("kerbachOption")).ToList();
            result.Notes.Add(hidden.Count + " parts of the designer");
            if (hidden.Count == 0) result.Fail("test: the designer's parts were not found");
            // one gun and one turret stand in the list for all of them
            foreach (AvailablePart p in hidden.Where(p => p.name != "kerbachDesign.gun.ww2late" && p.name != "kerbachDesign.ww2late.turret").Where(shown)) result.Fail("in the parts list: " + p.name);

            string part = Info(w[0]).name;
            var locked = (Func<string, string>)Reach.Get(Window, "locked");
            // the test save is a sandbox: there every option can be had, whatever our own filters hide from the parts list
            if (HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX) foreach (AvailablePart p in hidden) if (locked(p.name) != null) result.Fail("locked in sandbox: " + p.name);
            if (locked(part) != null) result.Fail(part + " is blocked already");
            var rule2 = new EditorPartListFilter<AvailablePart>("KerbalsOfIron.QA", p => p.name != part, "")   /* in sandbox only a campaign's rules lock */;
            EditorPartList.Instance.ExcludeFilters.AddFilter(rule2);
            string old = Now;
            yield return Take(Set(old, w[2].Split(':')[0], w[2].Split(':')[1]), result, alive);
            Reach.Set(Window, "tab", w[1]);
            yield return new WaitForSecondsRealtime(1.3f);          // the window asks once a second
            object option = null;
            foreach (object tab in (IEnumerable)Reach.Call(Family, "Tabs", Now)) foreach (object row in (IEnumerable)Reach.Get(tab, "rows"))
                if (Reach.Get(row, "options") != null) foreach (object o in (IEnumerable)Reach.Get(row, "options")) if (((string)Reach.Get(o, "part") ?? "").Replace('_', '.') == part) option = o;
            string why = option == null ? null : (string)Reach.Call(Window, "Locked", option);
            result.Notes.Add("locked: " + (why ?? "no") + "; the picture must show the choice greyed out and an orange dot");
            if (option == null) result.Fail("no option belongs to " + part); else if (why == null) result.Fail("the option is not locked");
            yield return WindowTests.Shoot(report, result, "designer_locked", report.ErrorCount);
            EditorPartList.Instance.ExcludeFilters.RemoveFilter(rule2);
            yield return new WaitForSecondsRealtime(1.3f);
            if (option != null && Reach.Call(Window, "Locked", option) != null) result.Fail("the option stays locked");
            yield return Take(old, result, alive);
            report.Write();
        }

        // Frame time in the hangar with one cockpit alone, then with so many engines round it.
        static IEnumerator Many(AvailablePart cockpit, int count, string layout, Report report, Action alive)
        {
            Report.Result result = report.Add("designer: " + count + " engines at once");
            float began = Time.realtimeSinceStartup, alone = 0, all = 0;
            int errors = report.ErrorCount;
            yield return Tests.LoadAlone(cockpit, report, result);
            yield return ShapeTests.Settle(alive);
            yield return FrameTime(t => alone = t, alive);
            string design = Design(layout, "turbo:1 scoop:3 spin:1");
            ConfigNode craft = Tests.OnePartCraft(cockpit);
            for (int i = 0; i < count; i++)
            {
                ConfigNode engine = Tests.Hang(craft, Info(PartOf(design)), new Vector3((i - (count - 1) / 2f) * 3, -4, 0), Quaternion.identity, null, null);
                Settings(engine, design);
            }
            yield return Tests.Load(craft, cockpit, count + 1, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            yield return FrameTime(t => all = t, alive);
            int triangles = Engine.FindModelComponents<MeshFilter>().Where(f => f.sharedMesh != null && f.gameObject.activeInHierarchy).Sum(f => f.sharedMesh.triangles.Length / 3);
            result.Notes.Add(string.Format("{0} triangles each; {1:0.0} ms a frame without them, {2:0.0} ms with {3}", triangles, alone * 1000, all * 1000, count));
            if (all - alone > .01f) result.Fail("the engines cost " + ((all - alone) * 1000).ToString("0.0") + " ms a frame");
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        /// <summary>Mean time of a frame, not held back to the screen's rhythm.</summary>
        internal static IEnumerator FrameTime(Action<float> tell, Action alive)
        {
            alive();
            int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            for (int i = 0; i < 20; i++) yield return null;
            float from = Time.realtimeSinceStartup;
            for (int i = 0; i < 120; i++) yield return null;
            float mean = (Time.realtimeSinceStartup - from) / 120;
            QualitySettings.vSyncCount = sync; Application.targetFrameRate = rate;
            tell(mean);
        }

        static IEnumerator Pair(string[] w, string layout, Report report, Action alive)
        {
            Report.Result result = report.Add("designer: mirrored pair");
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), w[0]));
            if (craft == null) { result.Fail("no such craft: " + w[0]); yield break; }
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            string old = Info(w[1]).name;
            int count = EditorLogic.fetch.ship.parts.Count;
            Part one = EditorLogic.fetch.ship.parts.FirstOrDefault(p => p.partInfo.name == old && p.symmetryCounterparts.Count == 1);
            if (one == null) { result.Fail("test: no mirrored pair of " + old); yield break; }
            string start = Design(layout, "");
            if (Reach.Module(one, Module) != null)
            {
                Reach.CallStatic(Designer, "Open", one);
                yield return null;
                yield return Take(start, result, alive);
            }
            else
            {
                string problem = (string)Reach.CallStatic(Designer, "Start", one, start);
                if (problem != null) { result.Fail(problem); yield break; }
            }
            yield return ShapeTests.Settle(alive);
            Twins(start, count, "designed", result);
            string last = start;
            for (int i = 2; i < w.Length; i++)
            {
                string to = Set(last, w[i].Split(':')[0], w[i].Split(':')[1]);
                yield return Take(to, result, alive);
                yield return ShapeTests.Settle(alive);
                Twins(to, count, w[i], result);
                if (i == w.Length - 1)
                {
                    yield return ShapeTests.Look(report, result, "designer_pair", new[] { new Photo.View { From = new Vector3(.5f, .6f, -.8f) }, new Photo.View { From = Vector3.up }, new Photo.View { From = new Vector3(0, .05f, -1) } });
                    yield return Undo(alive);
                    Twins(last, count, "after one undo", result);
                }
                last = to;
            }
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static void Twins(string design, int count, string when, Report.Result result)
        {
            List<Part> two = Engines(EditorLogic.fetch.ship.parts);
            if (EditorLogic.fetch.ship.parts.Count != count) result.Fail(when + ": the craft has " + EditorLogic.fetch.ship.parts.Count + " parts instead of " + count);
            if (two.Count != 2) { result.Fail(when + ": " + two.Count + " designed engines instead of 2"); return; }
            if (two[0].symmetryCounterparts.Count != 1 || two[0].symmetryCounterparts[0] != two[1]) result.Fail(when + ": they are no mirrored pair any more");
            foreach (Part p in two) if (Text(p, "design") != design) result.Fail(when + ": one of the two has another design");
            result.Notes.Add(when + ": both checked");
        }

        // ---- helpers for the window

        // the same as a click: the window takes it in its next Update
        static IEnumerator Take(string design, Report.Result result, Action alive)
        {
            alive();
            if (Now == design) yield break;
            Reach.Set(Window, "message", "");
            Reach.Set(Window, "wanted", design);
            for (int i = 0; i < 300 && Reach.Get(Window, "wanted") != null; i++) yield return null;
            for (int i = 0; i < 300 && Now != design; i++)
            {
                if ((string)Reach.Get(Window, "message") != "") break;
                yield return null;
            }
            string said = (string)Reach.Get(Window, "message");
            if (!string.IsNullOrEmpty(said)) result.Fail("the window says: " + said);
            else if (Now == null) result.Fail("the window has lost its engine");
            yield return null; yield return null;
        }

        static IEnumerator Undo(Action alive)
        {
            ((Action)Reach.Get(Window, "undo"))();
            yield return ShapeTests.Settle(alive);
        }

        static void Same(string design, string when, Report.Result result)
        {
            if (Now == design) { result.Notes.Add(when + ": the design is back"); return; }
            result.Fail(when + ": not the design from before: " + Different(design, Now));
        }

        static string Different(string a, string b) { return b == null ? "no engine" : string.Join(", ", a.Split(' ').Except(b.Split(' ')).Select(x => x + " is missing").Concat(b.Split(' ').Except(a.Split(' ')).Select(x => x + " instead")).Take(8).ToArray()); }

        // each part on the engine's nodes, or the part that it hangs on
        static void Joined(string when, Report.Result result, bool tell = true)
        {
            Part engine = Engine;
            if (engine == null) { result.Fail(when + ": no designed engine on the craft"); return; }
            int joints = 0;
            foreach (AttachNode own in engine.attachNodes.Where(n => n.attachedPart != null))
            {
                AttachNode other = own.attachedPart.FindAttachNodeByPart(engine);
                if (other == null) { result.Fail(when + ": " + own.attachedPart.partInfo.name + " is joined on one side only"); continue; }
                joints++;
                float gap = Vector3.Distance(engine.transform.TransformPoint(own.position), other.owner.transform.TransformPoint(other.position));
                if (tell) result.Notes.Add(string.Format("{0}: joint {1} {2:0.00} mm apart", when, own.id, gap * 1000));
                if (gap > Near) result.Fail(string.Format("{0}: joint {1} is {2:0.0} mm apart", when, own.id, gap * 1000));
                if (tell && Get(Text(engine, "design"), "layout") != "Radial")
                {
                    Vector3 line = engine.transform.InverseTransformPoint(engine.FindModelTransform("thrustTransform").position);
                    result.Notes.Add(string.Format("{0}: joint {1} is {2:0} mm off the propeller's line", when, own.id, new Vector2(own.position.x - line.x, own.position.z - line.z).magnitude * 1000));
                }
            }
            if (joints == 0) result.Fail(when + ": the engine is not attached");
        }

        static string[] Words(string text) { return text.Split(',').Select(x => x.Trim()).ToArray(); }

        // ---- engines written straight into a craft

        static void Settings(ConfigNode part, string design)
        {
            ConfigNode m = part.AddNode("MODULE");
            m.AddValue("name", Module); m.AddValue("isEnabled", "True"); m.AddValue("design", design);
        }

        // The engine first, the others on its joints: before and behind are a part and its node, or null.
        static ConfigNode Craft(string design, string[] ahead, string[] behind, out AvailablePart engine)
        {
            engine = Info(PartOf(design));
            object model = Reach.CallStatic(WindowTests.Find("EngineBuilder"), "Build", Reach.CallStatic(WindowTests.Find("EngineDesign"), "Parse", design), null, null);
            ConfigNode craft = Tests.OnePartCraft(engine);
            Settings(craft.GetNode("PART"), design);
            foreach (bool top in new[] { true, false })
            {
                string[] part = top ? ahead : behind;
                if (part == null) continue;
                if (!(bool)Reach.Get(model, top ? "hasTop" : "hasBottom")) throw new Exception("this design has no joint " + (top ? "in front" : "behind"));
                Tests.Snap(craft, Info(part[0]), top ? "top" : "bottom", (Vector3)Reach.Get(model, top ? "top" : "bottom"), top ? Vector3.up : Vector3.down, part[1]);
            }
            return craft;
        }

        static void Ends(string text, out string[] ahead, out string[] behind)
        {
            ahead = behind = null;
            foreach (string end in text.Split(','))
            {
                string[] w = end.Trim().Split(' ');         // "behind kerbachCockpit_spitfire top"
                if (w[0] == "ahead") ahead = new[] { w[1], w[2] }; else behind = new[] { w[1], w[2] };
            }
        }

        // ---- Match attached parts

        // fit = name | layout | choices | "behind PART NODE" and/or "ahead PART NODE"
        // Pressed once: the outline 4 mm on either side of the joint, one undo, the same after save and reload.
        public static IEnumerator Fits(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            foreach (string line in node.GetValues("fit"))
            {
                alive();
                string[] w = line.Split('|').Select(x => x.Trim()).ToArray();
                Report.Result result = report.Add("designer, matched ends: " + w[0]);
                float began = Time.realtimeSinceStartup;
                yield return Scenes.Editor();
                int errors = report.ErrorCount;
                string[] ahead, behind;
                Ends(w[3], out ahead, out behind);
                string design = Design(w[1], w[2]);
                AvailablePart info;
                ConfigNode craft = Craft(design, ahead, behind, out info);
                int count = craft.GetNodes("PART").Length;
                yield return Again(craft, info, count, report, result);
                if (result.Problems.Count > 0) continue;
                yield return ShapeTests.Settle(alive);
                Reach.CallStatic(Designer, "Open", Engine);
                yield return null;
                if (Now != design) result.Fail("the engine came with another design: " + Different(design, Now ?? ""));
                Joined("round", result);
                Steps(Engine, "round", false, design, result);
                string problem = ((Func<string>)Reach.Get(Window, "act"))();
                if (problem != null) { result.Fail("Match attached parts: " + problem); continue; }
                yield return ShapeTests.Settle(alive);
                string fit = Text(Engine, "fit"), tail = Text(Engine, "fitTail");
                if (fit == "" && tail == "") result.Fail("nothing was matched");
                if (Get(design, "at") == "mid" && (fit == "" || tail == "")) result.Fail("only one end was matched");
                Joined("matched", result);
                Steps(Engine, "matched", true, design, result);
                string file = "fit_" + w[0].Replace(' ', '_');
                Vector3 joint = EditorLogic.fetch.ship.parts[0].FindAttachNode(behind != null ? "bottom" : "top").position;
                yield return ShapeTests.Look(report, result, file, new[] { new Photo.View { From = new Vector3(.7f, .6f, -.5f) }, new Photo.View { From = Vector3.right }, new Photo.View { From = new Vector3(.6f, .3f, -.8f), At = joint, Distance = 3 } });

                string state = State(Engine);
                yield return Undo(alive);
                if (Engine == null) { result.Fail("no engine after the undo"); continue; }
                if (Text(Engine, "fit") != "" || Text(Engine, "fitTail") != "") result.Fail("one undo did not take the match back");
                Reach.CallStatic(Designer, "Open", Engine);
                ((Func<string>)Reach.Get(Window, "act"))();
                yield return ShapeTests.Settle(alive);
                ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
                yield return Again(saved, info, count, report, result);
                yield return ShapeTests.Settle(alive);
                if (Engine == null) { result.Fail("no engine after save and reload"); continue; }
                Compare(state, State(Engine), "after save and reload", result);
                Joined("after save and reload", result);
                Reach.CallStatic(WindowTests.Find("EngineWindow"), "Close");
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator Again(ConfigNode craft, AvailablePart root, int count, Report report, Report.Result result)
        {
            yield return Tests.LoadAlone(Info(Fuselage), report, result);
            yield return Tests.Load(craft, root, count, report, result);
        }

        static void Steps(Part engine, string when, bool judge, string design, Report.Result result)
        {
            foreach (AttachNode own in engine.attachNodes.Where(n => n.attachedPart != null))
            {
                float way = own.id == "top" ? 1 : -1;
                Func<Part, float, float[]> at = (p, away) => MountTests.Outline(p.FindModelComponents<MeshFilter>(), engine.transform.worldToLocalMatrix, own.position, own.position.y + way * away);
                float[] theirs = at(own.attachedPart, .004f), ours = at(engine, -.004f), theirs2 = at(own.attachedPart, .008f), ours2 = at(engine, -.008f);
                int none = ours.Where((r, i) => r <= 0 || theirs[i] <= 0).Count();
                float[] off = ours.Select((r, i) => r - theirs[i]).ToArray();
                result.Notes.Add(string.Format("{0}, joint {1}: skin against the neighbour's, mean {2:0.0} mm, most {3:0.0} mm outside and {4:0.0} mm inside{5}", when, own.id,
                    off.Average(o => Mathf.Abs(o)) * 1000, off.Max() * 1000, -off.Min() * 1000, none == 0 ? "" : ", nothing found in " + none + " of " + off.Length + " directions"));
                if (!judge) continue;
                if (Get(design, "cover") == "2" || own.id == "bottom" && Get(design, "at") == "mid")
                {
                    // one pipe that crosses the joint is no fault, a step along the edge is
                    // a cone as steep as the plain tail's is off by its slope 4 mm away: there, carry both lines on to the joint
                    int bad = off.Where((o, i) => Mathf.Abs(o) > .005f && Mathf.Abs(2 * ours[i] - ours2[i] - 2 * theirs[i] + theirs2[i]) > .005f).Count();
                    result.Notes.Add(string.Format("carried on to the joint {0}: mean {1:0.0} mm", own.id, ours.Select((r, i) => Mathf.Abs(2 * r - ours2[i] - 2 * theirs[i] + theirs2[i])).Average() * 1000));
                    if (bad > off.Length / 8) result.Fail(string.Format("joint {0}: more than 5 mm off in {1} of {2} directions", own.id, bad, off.Length));
                }
                // without a cowling only the feet of the mount reach out
                else if (off.Max() > .005f) result.Fail(string.Format("joint {0}: the mount sticks out by {1:0.0} mm", own.id, off.Max() * 1000));
            }
        }

        // what must survive saving, loading and the launch
        static string State(Part p)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return string.Join("|", new[] { Text(p, "design"), "fit " + Text(p, "fit"), "tail " + Text(p, "fitTail"), "weight " + p.mass.ToString("0.0000", c), "cost " + (p.partInfo.cost + p.GetModuleCosts(p.partInfo.cost, ModifierStagingSituation.CURRENT)).ToString("0.0", c) }
                .Concat(p.attachNodes.Where(n => n.attachedPart != null).OrderBy(n => n.id).Select(n => n.id + " at " + n.position.ToString("0.0000"))).ToArray());
        }

        static void Compare(string was, string now, string when, Report.Result result)
        {
            string[] a = was.Split('|'), b = now.Split('|');
            if (a.Length != b.Length) { result.Fail(when + ": another number of joints"); return; }
            bool same = true;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) { same = false; result.Fail(when + ": " + (i == 0 ? Different(a[0], b[0]) : a[i].Length > 80 ? a[i].Split(' ')[0] + " has changed" : b[i] + " instead of " + a[i])); }
            if (same) result.Notes.Add(when + ": design, fit, weight, cost and joints are the same");
        }

        // ring = name | layout | choices | part and node ahead | part and node behind. The ring follows its neighbours without a button; one undo of a change; save, reload, launch
        public static IEnumerator Rings(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            foreach (string line in node.GetValues("ring"))
            {
                alive();
                string[] w = line.Split('|').Select(x => x.Trim()).ToArray();
                Report.Result result = report.Add("spinner ring: " + w[0]);
                yield return Scenes.Editor();
                int errors = report.ErrorCount;
                string design = Design(w[1], w[2]);
                AvailablePart info;
                ConfigNode craft = Craft(design, w[3].Split(' '), w[4].Split(' '), out info);
                yield return Again(craft, info, 3, report, result);
                if (result.Problems.Count > 0) continue;
                yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
                if (Text(Engine, "fit") == "" || Text(Engine, "fitTail") == "") result.Fail("the ring did not follow both neighbours by itself: fit \"" + (Text(Engine, "fit") == "" ? "none" : "there") + "\", tail \"" + (Text(Engine, "fitTail") == "" ? "none" : "there") + "\"");
                Joined("in the hangar", result);
                Steps(Engine, "in the hangar", true, design, result);
                yield return ShapeTests.Look(report, result, "ring_" + w[0].Replace(' ', '_'), new[] { new Photo.View { From = new Vector3(.7f, .6f, -.5f) }, new Photo.View { From = Vector3.right }, new Photo.View { From = new Vector3(.6f, .3f, -.8f), At = Vector3.zero, Distance = 4 } });

                Reach.CallStatic(Designer, "Open", Engine);
                yield return null;
                string from = Now;
                var middle = new Vector3[2];
                for (int i = 0; i < 2; i++) { yield return Take(Set(from, "inside", i.ToString()), result, alive); yield return ShapeTests.Settle(alive); middle[i] = Engine.CoMOffset; }
                result.Notes.Add("centre of mass, metres ahead of the part: engine behind " + middle[0].y.ToString("0.00") + ", ahead " + middle[1].y.ToString("0.00"));
                if (!(middle[0].y < 0 && middle[1].y > 0)) result.Fail("the engine's place does not move the centre of mass to either side of the ring");
                yield return Undo(alive);
                if (Engine == null) { result.Fail("no engine after the undo"); continue; }
                if (Now != Set(from, "inside", "0")) result.Fail("one undo gives " + Different(Set(from, "inside", "0"), Now));
                yield return ShapeTests.Settle(alive);

                // another width beside it
                Part body = EditorLogic.fetch.ship.parts.FirstOrDefault(p => p.partInfo.name == Fuselage.Replace('_', '.'));
                string was = Text(Engine, "fit") + Text(Engine, "fitTail");
                if (body != null)
                {
                    PartModule shape = Reach.Module(body, "KerbachProceduralFuselage");
                    ShapeTests.Each(shape, s => Reach.Set(s, "width", (float)Reach.Get(s, "width") + .3f));
                    yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
                    if (Text(Engine, "fit") + Text(Engine, "fitTail") == was) result.Fail("the ring did not follow a wider neighbour");
                    Steps(Engine, "after widening the neighbour", true, Now, result);
                }
                string state = State(Engine), text = Now;
                ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
                yield return Again(saved, info, 3, report, result);
                yield return ShapeTests.Settle(alive);
                if (Engine == null) { result.Fail("no engine after save and reload"); continue; }
                Compare(state, State(Engine), "after save and reload", result);
                Steps(Engine, "after save and reload", true, text, result);
                Reach.CallStatic(Designer, "Forget");
                string file = Path.Combine(report.Folder, "ring.craft");
                saved.Save(file);
                yield return Scenes.Runway(file, 1);
                yield return new WaitForSeconds(3);
                Part flying = Engines(FlightGlobals.ActiveVessel.parts).FirstOrDefault();
                if (flying == null) result.Fail("no engine on the runway"); else Compare(state, State(flying), "on the runway", result);
                yield return FlightTests.Screen(report, result, "ring_runway_" + w[0].Replace(' ', '_'));
                Tests.LogProblems(report, errors, result);
                report.Write();
            }
        }

        // ---- on the runway

        // run = name | layout | choices: on a cockpit, held in place, full throttle
        public static IEnumerator Works(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            string cockpit = node.GetValue("on");
            foreach (string line in node.GetValues("run"))
            {
                alive();
                string[] w = line.Split('|').Select(x => x.Trim()).ToArray();
                Report.Result result = report.Add("designer, runs: " + w[0]);
                float began = Time.realtimeSinceStartup;
                yield return Scenes.Editor();
                int errors = report.ErrorCount;
                AvailablePart info;
                ConfigNode craft = Craft(Design(w[1], w[2]), null, new[] { cockpit, "top" }, out info);
                yield return Again(craft, info, 2, report, result);
                if (result.Problems.Count > 0) continue;
                yield return ShapeTests.Settle(alive);
                string state = State(Engine);
                string file = Path.Combine(report.Folder, "designed.craft");
                EditorLogic.fetch.ship.SaveShip().Save(file);
                yield return Scenes.Runway(file, 1);
                Vessel vessel = FlightGlobals.ActiveVessel;
                foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                Part engine = Engines(vessel.parts).FirstOrDefault();
                if (engine == null || vessel.parts.Count != 2) { result.Fail("only " + vessel.parts.Count + " of 2 parts are there"); continue; }
                Compare(state, State(engine), "after the launch", result);
                Transform spin = engine.FindModelTransform("PropSpin"), blades = engine.FindModelTransform("Blades"), blur = engine.FindModelTransform("Blur");
                if (blades.localScale.x < .9f || blur.localScale.x > .1f) result.Fail("standing still, the blades are not shown");
                if (!engine.Resources.Contains("LiquidFuel"))
                {
                    var tank = new ConfigNode("RESOURCE");
                    tank.AddValue("name", "LiquidFuel"); tank.AddValue("amount", 1000); tank.AddValue("maxAmount", 1000);
                    engine.AddResource(tank);
                }
                TimeWarp.fetch.Mode = TimeWarp.Modes.LOW;
                TimeWarp.SetRate(3, true, false);
                ModuleEngines motor = engine.FindModuleImplementing<ModuleEngines>();
                yield return FlightTests.RunEngine(engine, motor, true, 60, result, alive);
                TimeWarp.SetRate(0, true, false);
                if (engine == null) continue;
                float says = Figure(engine, "thrust"), air = motor.atmChangeFlow && motor.useAtmCurve ? motor.atmCurve.Evaluate((float)(engine.atmDensity / 1.225)) : 1;
                result.Notes.Add(string.Format("the window says {0:0.00} kN, it gives {1:0.00} in air that leaves {2:0.0} % of the power", says, motor.finalThrust, air * 100));
                if (Mathf.Abs(motor.finalThrust / air - says) > .02f * says) result.Fail(string.Format("gives {0:0.00} kN, the window says {1:0.00}", motor.finalThrust / air, says));
                foreach (ModuleResourceIntake intake in engine.FindModulesImplementing<ModuleResourceIntake>()) result.Notes.Add(string.Format("intake: {0:0.000} units of air a second", intake.airFlow));
                float turned = 0;
                for (int i = 0; i < 10; i++) { Quaternion was = spin.localRotation; yield return null; turned = Mathf.Max(turned, Quaternion.Angle(was, spin.localRotation)); }
                if (turned < 1) result.Fail("the propeller does not turn");
                if (blades.localScale.x > .1f || blur.localScale.x < .9f) result.Fail("the blades did not change into the turning disc");
                // BDArmory's number is set again for some seconds after a launch
                PartModule life = Reach.Module(engine, "HitpointTracker");
                if (life == null) result.Fail("BDArmory gives it no hit points");
                else
                {
                    float most = (float)Reach.Get(life, "maxHitPoints"), wanted = Mathf.Round(Figure(engine, "hitPoints"));
                    result.Notes.Add(string.Format("hit points: the window says {0:0}, BDArmory's most is {1:0}, now {2:0}", wanted, most, (float)Reach.Get(life, "Hitpoints")));
                    if (Mathf.Abs(most - wanted) > 1) result.Fail("BDArmory's hit points are " + most + " instead of " + wanted);
                }
                yield return FlightTests.Screen(report, result, "designed_" + w[0]);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        // An engine alone in the hangar: the propeller in front, behind and in the middle, each taken back by one undo.
        public static IEnumerator Places(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            string start = Design(node.GetValue("layout"), node.GetValue("with"));
            AvailablePart info;
            yield return Again(Craft(start, null, null, out info), info, 1, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Reach.CallStatic(Designer, "Open", Engine);
            yield return null;
            var sheet = new Photo.Sheet(3, 1);
            string[] places = { "rear", "mid", "front" };
            for (int i = 0; i < 3; i++)
            {
                string old = Now, to = Set(old, "at", places[i]);
                yield return Take(to, result, alive);
                yield return ShapeTests.Settle(alive);
                if (Now != to) result.Fail(places[i] + ": the engine has another design");
                Part e = Engine;
                bool top = e.FindAttachNode("top").nodeType == AttachNode.NodeType.Stack, bottom = e.FindAttachNode("bottom").nodeType == AttachNode.NodeType.Stack;
                result.Notes.Add(places[i] + ": joint in front " + (top ? "yes" : "no") + ", behind " + (bottom ? "yes" : "no"));
                if (top != (places[i] != "front") || bottom != (places[i] != "rear")) result.Fail(places[i] + ": the wrong joints are open");
                yield return Picture(sheet, i, 3, places[i], result);
                yield return Undo(alive);
                Same(old, "one undo of " + places[i], result);
                yield return Take(to, result, alive);
                yield return ShapeTests.Settle(alive);
            }
            Save(sheet, "designer_places", places, 3, report, result);
            Reach.CallStatic(WindowTests.Find("EngineWindow"), "Close");
            Tests.LogProblems(report, errors, result);
        }
    }
}
