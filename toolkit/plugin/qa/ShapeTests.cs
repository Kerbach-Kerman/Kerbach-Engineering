// The procedural shapes, changed as their windows change them, then checked after undo, save and reload, and launch. The plugin is reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class ShapeTests
    {
        const string Fuselage = "kerbachShape.procedural.fuselage", Wing = "kerbachShape.procedural.wing", FuselageModule = "KerbachProceduralFuselage", WingModule = "KerbachProceduralWing";

        // The plugin stores each change for Ctrl+Z itself, 0.3 s after it.
        // A corner of the outline pulled out beyond the part's width: the width stays, the mesh follows.
        public static IEnumerator Corners(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            AvailablePart info = PartLoader.getPartInfoByName(Fuselage);
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            yield return Tests.LoadAlone(info, report, result);
            if (result.Problems.Count > 0) yield break;
            EditorLogic editor = EditorLogic.fetch;
            PartModule shape = Reach.Module(editor.ship.parts[0], FuselageModule);
            Each(shape, s => { Reach.Set(s, "width", 2f); Reach.Set(s, "height", 2f); });
            yield return Settle(alive);
            Size(shape, "2 x 2 m", 2, 2, result);
            Each(shape, s => Corner(s, 1.5f));
            yield return Settle(alive);
            Size(shape, "corner 1 at 1.5 m", 2, 3, result);
            yield return Look(report, result, "corners", new[] { new Photo.View { From = new Vector3(0.7f, 0.9f, -0.4f) }, new Photo.View { From = Vector3.up }, new Photo.View { From = new Vector3(0, 0.05f, -1) } });

            Each(shape, s => Corner(s, 1));
            yield return Settle(alive);
            Size(shape, "corner 1 back at 1 m", 2, 2, result);
            Reach.Call(editor, "RestoreState", -1);
            yield return Settle(alive);
            Size(Reach.Module(editor.ship.parts[0], FuselageModule), "after undo", 2, 3, result);

            ConfigNode saved = editor.ship.SaveShip();
            yield return Again(saved, report, result);
            if (editor.ship.parts.Count == 1) Size(Reach.Module(editor.ship.parts[0], FuselageModule), "after save and reload", 2, 3, result);
            Tests.LogProblems(report, errors, result);
        }

        // Conform to fuselage: a mirrored pair of the wings of a craft (path from KSP's folder, only read) on a round fuselage, and on the craft's own cockpit.
        public static IEnumerator Roots(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            Report.Result result = report.Add("wing root on a round fuselage");
            yield return Root(OnFuselage(craft), true, result, report, alive);
            result = report.Add("wing root on the craft's own cockpit");
            yield return Root(craft, false, result, report, alive);
        }

        static IEnumerator Root(ConfigNode craft, bool round, Report.Result result, Report report, Action alive)
        {
            float began = Time.realtimeSinceStartup;
            yield return Scenes.Editor();
            alive();
            int errors = report.ErrorCount;
            yield return Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            string name = round ? "root_fuselage" : "root_cockpit";
            yield return new WaitForSecondsRealtime(1);
            List<PartModule> wings = Wings();
            if (wings.Count != 2) { result.Fail(wings.Count + " wings on the first part instead of 2"); yield break; }
            if (wings[0].part.symmetryCounterparts.Count != 1) result.Fail("the two wings are no mirrored pair");
            Vector3 root = EditorLogic.fetch.ship.parts[0].transform.InverseTransformPoint(wings[0].part.transform.position);
            // from the front right above, from above, from below, and both roots from straight ahead
            float side = Mathf.Sign(root.x);
            Vector3 seam = new Vector3(side * 0.6f, root.y, root.z);
            Photo.View[] views = { new Photo.View { From = new Vector3(side * 0.6f, 0.5f, -1), At = seam, Distance = 5 }, new Photo.View { From = new Vector3(side * 0.3f, -0.4f, -1), At = seam, Distance = 5 },
                new Photo.View { From = new Vector3(side * 0.6f, 0.5f, 1), At = seam, Distance = 5 }, new Photo.View { From = new Vector3(side * 0.3f, -0.4f, 1), At = seam, Distance = 5 } };
            yield return Look(report, result, name + "_plain", views);

            float off = 0, on = 0;
            yield return FrameTime(t => off = t, alive);
            Reach.Call(wings[0], "Conform", true);
            float since = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - since < 5 && wings.Any(w => Fit(w) == "")) yield return null;
            float needed = Time.realtimeSinceStartup - since;
            result.Notes.Add(string.Format("both roots fitted after {0:0.00} s", needed));
            if (wings.Any(w => Fit(w) == "")) { result.Fail("a root was not fitted within 5 s"); yield break; }
            if (needed > 1) result.Fail("the fit took longer than 1 s");
            yield return Settle(alive);
            yield return FrameTime(t => on = t, alive);
            result.Notes.Add(string.Format("time per frame {0:0.0} ms with the switch off, {1:0.0} ms with it on", off * 1000, on * 1000));
            yield return Look(report, result, name + "_fitted", views);
            string[] fit = wings.Select(Fit).ToArray();

            if (round)
            {
                PartModule body = Reach.Module(EditorLogic.fetch.ship.parts[0], FuselageModule);
                Wider(body, 0.5f);
                yield return new WaitForSecondsRealtime(1.5f);
                for (int i = 0; i < 2; i++) if (Fit(wings[i]) == fit[i]) result.Fail("wing " + (i + 1) + " did not follow the wider fuselage");
                yield return Look(report, result, name + "_wider", views);
                fit = wings.Select(Fit).ToArray();
                Reach.Call(wings[0], "Conform", false);
                Wider(body, -0.5f);
                yield return new WaitForSecondsRealtime(1.5f);
                for (int i = 0; i < 2; i++) if (Fit(wings[i]) != fit[i]) result.Fail("wing " + (i + 1) + " changed although the switch was off");
            }

            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return Again(saved, report, result);
            yield return new WaitForSecondsRealtime(1.5f);
            Same(Wings(), fit, "after save and reload", result);
            Reach.Call(Wings()[0], "FlatRoot");
            yield return Settle(alive);
            if (Wings().Any(w => Fit(w) != "" || (bool)Reach.Get(w, "conform"))) result.Fail("Flat root left a fit, or the switch on");

            alive();
            string file = Path.Combine(report.Folder, name + ".craft");
            saved.Save(file);
            yield return Scenes.Runway(file);
            yield return new WaitForSeconds(2);
            var flying = FlightGlobals.ActiveVessel.rootPart.children.Where(p => p.partInfo.name == Wing).Select(p => Reach.Module(p, WingModule)).ToList();
            Same(flying, fit, "after launch", result);
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static void Same(List<PartModule> wings, string[] fit, string when, Report.Result result)
        {
            if (wings.Count != 2) result.Fail(when + ": " + wings.Count + " wings instead of 2");
            else if (!wings.Select(Fit).OrderBy(f => f, StringComparer.Ordinal).SequenceEqual(fit.OrderBy(f => f, StringComparer.Ordinal))) result.Fail(when + ": the fit is not the same");
            else result.Notes.Add(when + ": the same fit");
        }

        static string Fit(PartModule wing) { return (string)Reach.Get(wing, "rootFit") ?? ""; }

        internal static List<PartModule> Wings()
        {
            return EditorLogic.fetch.ship.parts[0].children.Where(p => p.partInfo.name == Wing).Select(p => Reach.Module(p, WingModule)).ToList();
        }

        // A round fuselage 5 m long with the two wings that sit on the craft's first part, without what they carry.
        internal static ConfigNode OnFuselage(ConfigNode craft)
        {
            var made = new ConfigNode();
            foreach (ConfigNode.Value v in craft.values) made.AddValue(v.name, v.value);
            ConfigNode[] parts = craft.GetNodes("PART");
            string cockpit = parts[0].GetValue("part"), id = Fuselage + "_4290000001";
            ConfigNode body = made.AddNode(parts[0].CreateCopy());
            body.SetValue("part", id);
            foreach (string key in new[] { "link", "attN", "sym", "srfN" }) body.RemoveValues(key);
            body.RemoveNodes("MODULE"); body.RemoveNodes("RESOURCE");
            ConfigNode shape = body.AddNode("MODULE");
            shape.AddValue("name", FuselageModule);
            shape.AddValue("isEnabled", "True");
            shape.AddValue("length", "5");
            string middle = body.GetValue("pos");
            foreach (ConfigNode from in parts.Where(p => p.GetValue("part").StartsWith(Wing + "_") && (p.GetValue("srfN") ?? "").Contains(cockpit)))
            {
                ConfigNode wing = made.AddNode(from.CreateCopy());
                wing.RemoveValues("link");
                foreach (ConfigNode m in wing.GetNodes("MODULE").Where(m => m.GetValue("name") == WingModule)) m.RemoveValues("notches");
                Vector3 at = KSPUtil.ParseVector3(middle);
                at.x += 0.3f * Mathf.Sign(KSPUtil.ParseVector3(from.GetValue("pos")).x - at.x);
                wing.SetValue("pos", KSPUtil.WriteVector(at));
                wing.SetValue("attPos", "0,0,0");
                wing.SetValue("attPos0", KSPUtil.WriteVector(new Vector3(at.x - KSPUtil.ParseVector3(middle).x, 0, 0)));
                wing.SetValue("srfN", from.GetValue("srfN").Replace(cockpit, id).Replace("SkinHull", "Hull"));
                body.AddValue("link", wing.GetValue("part"));
            }
            return made;
        }

        // Loads a craft over another one, so that it is really made anew.
        internal static IEnumerator Again(ConfigNode craft, Report report, Report.Result result)
        {
            string first = craft.GetNode("PART").GetValue("part");
            AvailablePart root = PartLoader.getPartInfoByName(first.Substring(0, first.LastIndexOf('_')).Replace('_', '.'));
            if (root == null) throw new Exception("the craft starts with an unknown part: " + first);
            yield return Tests.LoadAlone(PartLoader.getPartInfoByName(Wing), report, result);
            yield return Tests.Load(craft, root, craft.GetNodes("PART").Length, report, result);
        }

        // Every outline of a fuselage, changed as the shape window does it.
        internal static void Each(PartModule shape, Action<object> change)
        {
            for (int i = 0; i < (int)Reach.Get(shape, "StationCount"); i++)
            {
                object station = Reach.Call(shape, "GetStation", i);
                change(station);
                Reach.Call(shape, "SetStation", i, station);
            }
        }

        static void Wider(PartModule shape, float by) { Each(shape, s => Reach.Set(s, "width", (float)Reach.Get(s, "width") + by)); }

        // the outline's first corner beside the middle, sharp, at x metres; WithCorners gives a new station, so its outline is taken over
        static void Corner(object station, float x)
        {
            object outline = Reach.Get(station, "outline");
            ((List<float>)Reach.Get(outline, "rounding"))[1] = 0;
            var at = (Vector2)Reach.Call(station, "Corner", 1);
            object moved = Reach.Call(station, "WithCorners", new List<int> { 1 }, new List<Vector2> { new Vector2(x, at.y) });
            Reach.Set(station, "outline", Reach.Get(moved, "outline"));
        }

        internal static void Size(PartModule shape, string when, float width, float meshWide, Report.Result result)
        {
            Bounds box = new Bounds();
            bool any = false;
            foreach (MeshFilter f in shape.part.FindModelComponents<MeshFilter>())
            {
                Renderer shown = f.GetComponent<Renderer>();
                if (f.sharedMesh == null || shown == null || !shown.enabled || !f.gameObject.activeInHierarchy || f.sharedMesh.vertexCount == 0) continue;
                foreach (Vector3 v in f.sharedMesh.vertices)
                {
                    Vector3 p = shape.part.transform.InverseTransformPoint(f.transform.TransformPoint(v));
                    if (!any) { box = new Bounds(p, Vector3.zero); any = true; } else box.Encapsulate(p);
                }
            }
            for (int i = 0; i < (int)Reach.Get(shape, "StationCount"); i++)
            {
                float set = (float)Reach.Get(Reach.Call(shape, "GetStation", i), "width");
                if (Mathf.Abs(set - width) > 0.001f) result.Fail(string.Format("{0}: the width of outline {1} is {2:0.000} m instead of {3:0.000}", when, i + 1, set, width));
            }
            result.Notes.Add(string.Format("{0}: the mesh is {1:0.000} m wide and {2:0.000} high", when, box.size.x, box.size.z));
            if (Mathf.Abs(box.size.x - meshWide) > 0.01f) result.Fail(string.Format("{0}: the mesh is {1:0.000} m wide instead of {2:0.000}", when, box.size.x, meshWide));
        }

        internal static IEnumerator Settle(Action alive) { alive(); yield return new WaitForSecondsRealtime(0.7f); }

        static IEnumerator FrameTime(Action<float> tell, Action alive)
        {
            alive();
            float from = Time.realtimeSinceStartup;
            const int frames = 60;
            for (int i = 0; i < frames; i++) yield return null;
            tell((Time.realtimeSinceStartup - from) / frames);
        }

        internal static IEnumerator Look(Report report, Report.Result result, string name, IEnumerable<Photo.View> views)
        {
            yield return new WaitForEndOfFrame();
            Photo.Views(new List<Part>(EditorLogic.fetch.ship.parts), Path.Combine(report.Folder, name + ".jpg"), views.ToList());
            result.Pictures.Add(name + ".jpg");
        }
    }
}
