// The list of ready-made shapes: does it open from both Shape windows, and does a click give the part the shape, with undo and after save and reload?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class ReadyTests
    {
        const string Body = "kerbachShape.procedural.fuselage";

        // count = shapes there must be; craft = path of a craft with a mirrored pair of wings on its first part (only read)
        // wing = title, span; body = title, length, front width
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount, there = GameDatabase.Instance.GetConfigNodes("KERBACH_READY_SHAPE").Length;
            result.Notes.Add(there + " ready-made shapes");
            if (there != int.Parse(node.GetValue("count"))) result.Fail(there + " ready-made shapes instead of " + node.GetValue("count"));

            string[] wing = node.GetValue("wing").Split(',').Select(w => w.Trim()).ToArray(), body = node.GetValue("body").Split(',').Select(w => w.Trim()).ToArray();
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            yield return ShapeTests.Again(ShapeTests.OnFuselage(craft), report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            if (ShapeTests.Wings().Count != 2) { result.Fail("test: no pair of wings"); yield break; }
            float[] old = Spans();
            yield return Take("WingEditor", ShapeTests.Wings()[0], true, wing[0], report, result, alive);
            Check(Spans(), float.Parse(wing[1]), wing[0], result);
            yield return ShapeTests.Look(report, result, "ready_wing", new[] { new Photo.View { From = new Vector3(0.5f, 0.6f, -0.8f) }, new Photo.View { From = new Vector3(0, 0.05f, -1) }, new Photo.View { From = Vector3.up } });
            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            Reach.Call(EditorLogic.fetch, "RestoreState", -1);
            yield return ShapeTests.Settle(alive);
            Check(Spans(), old[0], "after undo", result);
            yield return ShapeTests.Again(saved, report, result);
            yield return ShapeTests.Settle(alive);
            Check(Spans(), float.Parse(wing[1]), "after save and reload", result);

            yield return Tests.LoadAlone(PartLoader.getPartInfoByName(Body), report, result);
            yield return ShapeTests.Settle(alive);
            Vector2 was = Size();
            yield return Take("ProfileEditor", Shape(), false, body[0], report, result, alive);
            var wanted = new Vector2(float.Parse(body[1]), float.Parse(body[2]));
            Same(wanted, body[0], result);
            yield return ShapeTests.Look(report, result, "ready_fuselage", new[] { new Photo.View { From = new Vector3(0.7f, 0.9f, -0.4f) }, new Photo.View { From = Vector3.right }, new Photo.View { From = new Vector3(0, 0.05f, -1) } });
            saved = EditorLogic.fetch.ship.SaveShip();
            Reach.Call(EditorLogic.fetch, "RestoreState", -1);
            yield return ShapeTests.Settle(alive);
            Same(was, "after undo", result);
            yield return ShapeTests.Again(saved, report, result);
            yield return ShapeTests.Settle(alive);
            Same(wanted, "after save and reload", result);
            Tests.LogProblems(report, errors, result);
        }

        // Opens the Shape window and the list beside it, and clicks a shape: the list hands it over the next time it is drawn.
        static IEnumerator Take(string editor, PartModule module, bool wings, string title, Report report, Report.Result result, Action alive)
        {
            Type window = WindowTests.Find(editor), list = WindowTests.Find("ReadyWindow");
            Reach.CallStatic(window, "Open", module);
            yield return null;
            Reach.CallStatic(list, "Toggle", wings, Reach.Static(window, "Id"), Reach.Static(window, "window"));
            yield return WindowTests.Shoot(report, result, "ReadyWindow_" + editor, report.ErrorCount);
            if (!(bool)Reach.CallStatic(list, "IsOpen", wings)) result.Fail("the list did not open from " + editor);
            object shape = ((IEnumerable)Reach.Static(list, "all")).Cast<object>().FirstOrDefault(s => (string)Reach.Get(s, "title") == title);
            if (shape == null) { result.Fail("not in the list: " + title); yield break; }
            list.GetField("clicked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, shape);
            yield return ShapeTests.Settle(alive);
            yield return ShapeTests.Settle(alive);
            Reach.CallStatic(window, "Close");
        }

        static float[] Spans() { return ShapeTests.Wings().Select(w => (float)Reach.Get(w, "span")).ToArray(); }

        static void Check(float[] spans, float span, string when, Report.Result result)
        {
            result.Notes.Add(when + ": spans " + string.Join(" and ", spans.Select(s => s.ToString("0.000")).ToArray()) + " m");
            if (spans.Length != 2 || spans.Any(s => Mathf.Abs(s - span) > .005f)) result.Fail(when + ": not both wings have a span of " + span.ToString("0.000") + " m");
        }

        static PartModule Shape() { return Reach.Module(EditorLogic.fetch.ship.parts[0], "KerbachProceduralFuselage"); }

        static Vector2 Size() { PartModule s = Shape(); return new Vector2((float)Reach.Get(s, "length"), (float)Reach.Get(s, "frontWidth")); }

        static void Same(Vector2 wanted, string when, Report.Result result)
        {
            Vector2 now = Size();
            result.Notes.Add(when + string.Format(": {0:0.000} m long, {1:0.000} m wide in front", now.x, now.y));
            if ((now - wanted).magnitude > .005f) result.Fail(when + string.Format(": should be {0:0.000} m long and {1:0.000} m wide in front", wanted.x, wanted.y));
        }
    }
}
