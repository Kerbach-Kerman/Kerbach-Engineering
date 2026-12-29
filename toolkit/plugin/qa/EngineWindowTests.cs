// The engine window: the parts list shows the two mounts instead of the single engines, and choosing an engine puts it where the old one was,
// on a cockpit's node and on a mirrored pair, with one undo step each. The plugin is reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using KSP.UI.Screens;

namespace KerbachQA
{
    public static class EngineWindowTests
    {
        const float Near = 0.001f;      // metres a joint may move

        // on = cockpit; mount = empty mount, the cockpit's node, the mount's node, engines there must be (several)
        // single = engine that stays in the parts list by itself; steps = engines chosen one after the other on the first mount, the last one undone and run
        // pair = craft (only read), engine that hangs on it twice, engine to choose instead
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            yield return Scenes.Editor();
            Report.Result result = report.Add("engine window: parts list");
            PartsList(node, result);
            report.Write();

            AvailablePart cockpit = Info(node.GetValue("on"));
            string[] steps = Words(node.GetValue("steps"));
            string runs = null;
            foreach (string line in node.GetValues("mount"))
            {
                alive();
                string[] w = Words(line);
                result = report.Add("engine window: " + w[0]);
                float began = Time.realtimeSinceStartup;
                yield return Mount(cockpit, w, runs == null ? steps : new string[0], result, report, alive);
                if (runs == null) { runs = Path.Combine(report.Folder, "chosen_engine.craft"); }
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            if (node.HasValue("pair"))
            {
                alive();
                result = report.Add("engine window: mirrored pair");
                float began = Time.realtimeSinceStartup;
                yield return Pair(Words(node.GetValue("pair")), result, report, alive);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            result = report.Add("engine window: a chosen engine runs");
            if (runs == null || !File.Exists(runs)) { result.Fail("test: no craft with a chosen engine"); yield break; }
            int errors = report.ErrorCount;
            yield return Scenes.Runway(runs);
            yield return new WaitForSeconds(2);
            yield return FlightTests.StartEngines(FlightGlobals.ActiveVessel, result, alive);
            yield return FlightTests.Screen(report, result, "chosen_engine");
            Tests.LogProblems(report, errors, result);
        }

        static string[] Words(string text) { return text.Split(',').Select(x => x.Trim()).ToArray(); }

        static AvailablePart Info(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no such part: " + name);
            return info;
        }

        // the filters that KSP's own list asks
        static void PartsList(ConfigNode node, Report.Result result)
        {
            if ((bool)Reach.Static(WindowTests.Find("EngineRack"), "Single")) { result.Fail("test: the player's switch for single engines is on, so the list can't be checked"); return; }
            Func<AvailablePart, bool> shown = p =>
            {
                foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters) if (!rule.FilterCriteria(p)) return false;
                return true;
            };
            List<AvailablePart> ours = PartLoader.LoadedPartsList.Where(p => p.partPrefab != null && p.name.StartsWith("kerbach") && p.category == PartCategories.Engine).ToList();
            var wanted = node.GetValues("mount").Select(m => Info(Words(m)[0]).name).Concat(node.GetValues("single").Select(s => Info(s).name)).OrderBy(n => n).ToList();
            var seen = ours.Where(shown).Select(p => p.name).OrderBy(n => n).ToList();
            result.Notes.Add(ours.Count + " engine parts of ours, the parts list shows " + string.Join(", ", seen.ToArray()));
            foreach (string name in wanted.Except(seen)) result.Fail("not in the parts list: " + name);
            foreach (string name in seen.Except(wanted)) result.Fail("still in the parts list: " + name);
        }

        static IEnumerator Mount(AvailablePart cockpit, string[] line, string[] steps, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            AvailablePart mount = Info(line[0]);
            AttachNode at = cockpit.partPrefab.FindAttachNode(line[1]);
            if (at == null) { result.Fail("test: the cockpit has no node " + line[1]); yield break; }
            ConfigNode craft = Tests.OnePartCraft(cockpit);
            Tests.Snap(craft, mount, line[1], at.position, at.orientation, line[2]);
            yield return Tests.Load(craft, cockpit, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);

            Type window = WindowTests.Find("EngineWindow");
            Reach.CallStatic(window, "Open", Engine());
            yield return null;
            object chooser = Reach.Static(window, "Chooser");
            List<object> choices = ((IEnumerable)Reach.Get(chooser, "choices")).Cast<object>().ToList();
            result.Notes.Add(choices.Count + " engines in the window");
            if (choices.Count != int.Parse(line[3])) result.Fail(choices.Count + " engines in the window instead of " + line[3]);
            if (GameDatabase.Instance.GetTexture((string)Reach.Get(chooser, "sheet"), false) == null) result.Fail("the sheet of pictures is not loaded");
            foreach (object c in choices)
            {
                if ((int)Reach.Get(c, "picture") < 0) result.Fail(Name(c) + ": no picture in the window");
                if (Reach.Get(c, "blocked") != null) result.Fail(Name(c) + ": can't be chosen: " + Reach.Get(c, "blocked"));
            }
            if (choices.Select(c => (int)Reach.Get(c, "picture")).Distinct().Count() != choices.Count) result.Fail("two engines share a picture");
            yield return WindowTests.Shoot(report, result, "EngineWindow_" + mount.name, report.ErrorCount);

            Vector3 node = NodeOf(EditorLogic.fetch.ship.parts[0], line[1]);
            // the steps, then one back, then forward again to the engine that is run later
            string last = mount.name;
            foreach (string step in steps)
            {
                string name = Info(step).name;
                yield return Choose(chooser, choices, name, result, alive);
                Joined(line[1], node, name, "", result);
                if (steps.Last() != step) { last = name; continue; }
                yield return Undo(alive);
                Joined(line[1], node, last, "after one undo: ", result);
                EditorLogic.fetch.ship.SaveShip().Save(Path.Combine(report.Folder, "chosen_engine.craft"));
                yield return LookUndo(result, alive);
            }

            // every engine once, as a click on each would do
            var sheet = new Photo.Sheet(6, (choices.Count + 5) / 6);
            for (int i = 0; i < choices.Count; i++)
            {
                string name = Name(choices[i]);
                yield return Choose(chooser, choices, name, result, alive);
                if (!Joined(line[1], node, name, "", result)) continue;
                yield return new WaitForEndOfFrame();
                Photo.Look seen = sheet.Take(Engine(), i % 6, i / 6);
                foreach (string problem in seen.Problems) result.Fail(name + ": " + problem);
                if (seen.Share < 0.005f) result.Fail(name + ": nothing to see in the picture");
                else if (seen.Brightness < 0.04f) result.Fail(name + ": the picture is black");
            }
            string file = "engines_" + mount.name + ".jpg";
            sheet.Save(Path.Combine(report.Folder, file));
            result.Pictures.Add(file);
            Reach.CallStatic(window, "Close");
            Tests.LogProblems(report, errors, result);
        }

        // The look of the engine that is there now, changed by the window's button and taken back.
        static IEnumerator LookUndo(Report.Result result, Action alive)
        {
            Type rack = WindowTests.Find("EngineRack");
            Part engine = Engine();
            string old = (string)Reach.CallStatic(rack, "Look", engine);
            string other = engine.variants == null ? null : engine.variants.variantList.Select(v => v.Name).FirstOrDefault(n => n != old);
            if (other == null) { result.Notes.Add("only one look, so no undo of the look was tried"); yield break; }
            Reach.CallStatic(rack, "SetLook", engine, other);
            yield return ShapeTests.Settle(alive);
            string now = (string)Reach.CallStatic(rack, "Look", Engine());
            if (now != other) result.Fail("the look is " + now + " instead of " + other);
            yield return Undo(alive);
            now = (string)Reach.CallStatic(rack, "Look", Engine());
            result.Notes.Add("look " + old + ", then " + other + ", after one undo " + now);
            if (now != old) result.Fail("after one undo the look is " + now + " instead of " + old);
        }

        static IEnumerator Pair(string[] w, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            string old = Info(w[1]).name, name = Info(w[2]).name;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), w[0]));
            if (craft == null) { result.Fail("no such craft: " + w[0]); yield break; }
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            int count = EditorLogic.fetch.ship.parts.Count;
            List<Part> two = Named(old);
            if (two.Count != 2 || two[0].symmetryCounterparts.Count != 1) { result.Fail("test: the craft has no mirrored pair of " + old); yield break; }
            uint[] parents = two.Select(p => p.parent.craftID).ToArray();
            Vector3[] joints = two.Select(Held).ToArray();

            Type window = WindowTests.Find("EngineWindow");
            Reach.CallStatic(window, "Open", two[0]);
            yield return null;
            object chooser = Reach.Static(window, "Chooser");
            yield return Choose(chooser, ((IEnumerable)Reach.Get(chooser, "choices")).Cast<object>().ToList(), name, result, alive);
            Both(name, "after the choice", parents, joints, count, result);
            yield return ShapeTests.Look(report, result, "engine_pair", new[] { new Photo.View { From = new Vector3(0.5f, 0.6f, -0.8f) }, new Photo.View { From = Vector3.up }, new Photo.View { From = new Vector3(0, 0.05f, -1) } });
            yield return Undo(alive);
            Both(old, "after one undo", parents, joints, count, result);
            Reach.CallStatic(window, "Close");
            Tests.LogProblems(report, errors, result);
        }

        static void Both(string name, string when, uint[] parents, Vector3[] joints, int count, Report.Result result)
        {
            if (EditorLogic.fetch.ship.parts.Count != count) result.Fail(when + ": the craft has " + EditorLogic.fetch.ship.parts.Count + " parts instead of " + count);
            List<Part> two = Named(name);
            if (two.Count != 2) { result.Fail(when + ": " + two.Count + " x " + name + " instead of 2"); return; }
            if (two[0].symmetryCounterparts.Count != 1 || two[0].symmetryCounterparts[0] != two[1]) result.Fail(when + ": the two are no mirrored pair any more");
            foreach (Part p in two)
            {
                int i = p.parent == null ? -1 : Array.IndexOf(parents, p.parent.craftID);
                if (i < 0) { result.Fail(when + ": an engine hangs on another part"); continue; }
                float off = Vector3.Distance(Held(p), joints[i]);
                result.Notes.Add(string.Format("{0}: {1}, joint moved {2:0.00} mm", when, name, off * 1000));
                if (off > Near) result.Fail(when + ": the joint of an engine moved " + (off * 1000).ToString("0.0") + " mm");
            }
        }

        // where a part that sits on a surface is held, in its parent's own directions
        static Vector3 Held(Part p) { return p.parent.transform.InverseTransformPoint(p.transform.TransformPoint(p.srfAttachNode.position)); }

        static List<Part> Named(string name) { return EditorLogic.fetch.ship.parts.Where(p => p.partInfo.name == name).ToList(); }

        static string Name(object choice) { return (string)Reach.Get(choice, "name"); }

        static Part Engine() { return EditorLogic.fetch.ship.parts.FirstOrDefault(p => Reach.Module(p, "KerbachEngineMount") != null); }

        static Vector3 NodeOf(Part part, string id) { return part.transform.TransformPoint(part.FindAttachNode(id).position); }

        // the same as a click: the window takes it in its next Update
        static IEnumerator Choose(object chooser, List<object> choices, string name, Report.Result result, Action alive)
        {
            alive();
            object choice = choices.FirstOrDefault(c => Name(c) == name);
            if (choice == null) { result.Fail("not in the window: " + name); yield break; }
            Reach.Set(chooser, "wanted", choice);
            for (int wait = 0; wait < 300 && Named(name).Count == 0; wait++) yield return null;
            if (Named(name).Count == 0) { result.Fail(name + " did not come. The window says: " + Reach.Get(chooser, "message")); yield break; }
            for (int wait = 0; wait < 15; wait++) yield return null;
        }

        static IEnumerator Undo(Action alive)
        {
            Reach.Call(EditorLogic.fetch, "RestoreState", -1);
            yield return ShapeTests.Settle(alive);
        }

        static bool Joined(string id, Vector3 node, string name, string when, Report.Result result)
        {
            List<Part> parts = EditorLogic.fetch.ship.parts;
            Part engine = Engine();
            string have = engine == null ? "nothing" : engine.partInfo.name;
            if (have != name) { result.Fail(when + "there is " + have + " instead of " + name); return false; }
            if (parts.Count != 2) result.Fail(when + name + ": the craft has " + parts.Count + " parts instead of 2");
            AttachNode front = parts[0].FindAttachNode(id), own = engine.FindAttachNodeByPart(parts[0]);
            if (engine.parent != parts[0] || front.attachedPart != engine || own == null) { result.Fail(when + name + ": is not attached to the cockpit's node"); return true; }
            float moved = Vector3.Distance(NodeOf(parts[0], id), node), gap = Vector3.Distance(NodeOf(parts[0], id), engine.transform.TransformPoint(own.position));
            result.Notes.Add(string.Format("{0}{1}: joint {2:0.00} mm apart, cockpit's node moved {3:0.00} mm", when, name, gap * 1000, moved * 1000));
            if (gap > Near || moved > Near) result.Fail(string.Format("{0}{1}: joint {2:0.0} mm apart, cockpit's node moved {3:0.0} mm", when, name, gap * 1000, moved * 1000));
            return true;
        }
    }
}
