// The Match button of one engine, measured in numbers: how wide and deep is its cowl at the joint, round, matched, after a reload, round again.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class CowlTests
    {
        // on, mount (one engine) as in the mount test; look = VARIANT that has the button
        // round = half width all round, matched = half width, belly, top; all in metres, 5 mm allowed
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            AvailablePart root;
            List<Tests.Mount> mounts;
            ConfigNode craft = MountTests.Craft(node, out root, out mounts);
            string nodeName = mounts[0].PartNode, look = node.GetValue("look");
            float round = FlightTests.Number(node, "round", 0);
            float[] matched = node.GetValue("matched").Split(',').Select(w => float.Parse(w.Trim())).ToArray();
            yield return Scenes.Editor();
            alive();
            int errors = report.ErrorCount;
            yield return Tests.Load(craft, root, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            Part engine = EditorLogic.fetch.ship.parts[1];
            engine.variants.SetVariant(look);
            for (int i = 0; i < 5; i++) yield return null;

            Vector3 joint = engine.FindAttachNode(nodeName).position, place = engine.transform.position;
            Check(engine, joint, "round", new[] { round, round, round }, result);
            Reach.Call(Reach.Module(engine, "KerbachFittedCowl"), "MatchCowl");
            for (int i = 0; i < 5; i++) yield return null;
            Check(engine, joint, "matched", matched, result);
            float moved = Mathf.Max(Vector3.Distance(joint, engine.FindAttachNode(nodeName).position), Vector3.Distance(place, engine.transform.position));
            result.Notes.Add(string.Format("the joint moved {0:0.0} mm", moved * 1000));
            if (moved > 0.001f) result.Fail("the joint moved");

            var parts = new List<Part>(EditorLogic.fetch.ship.parts);
            yield return new WaitForEndOfFrame();
            string file = "cowl_" + engine.partInfo.name + ".jpg";
            // front right, right side, above; then from below: straight, from the left front, from the right rear
            Photo.Views(parts, Path.Combine(report.Folder, file), new[] { new Vector3(0.7f, 0.9f, -0.4f), Vector3.right, new Vector3(0, 0.05f, -1) }.Select(d => new Photo.View { From = d })
                .Concat(new[] { new Vector3(0, 0.05f, 1), new Vector3(-0.5f, 0.5f, 1), new Vector3(0.6f, -0.4f, 0.8f) }
                    .Select(d => new Photo.View { From = d, At = parts[0].transform.InverseTransformPoint(engine.transform.position), Distance = 5 })).ToList());
            result.Pictures.Add(file);

            // saved and loaded again
            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return Tests.LoadAlone(engine.partInfo, report, result);
            yield return Tests.Load(saved, root, 2, report, result);
            if (result.Problems.Any(p => p.StartsWith("did not load"))) yield break;
            engine = EditorLogic.fetch.ship.parts[1];
            Check(engine, joint, "after save and reload", matched, result);
            Reach.Call(Reach.Module(engine, "KerbachFittedCowl"), "RoundCowl");
            for (int i = 0; i < 5; i++) yield return null;
            Check(engine, joint, "round again", new[] { round, round, round }, result);

            // the button is there in this look only
            foreach (PartVariant v in engine.variants.variantList)
            {
                engine.variants.SetVariant(v.Name);
                for (int i = 0; i < 3; i++) yield return null;
                bool shown = Reach.Module(engine, "KerbachFittedCowl").Events["MatchCowl"].guiActiveEditor;
                result.Notes.Add("button in look " + v.DisplayName + ": " + (shown ? "yes" : "no"));
                if (shown != (v.Name == look)) result.Fail("look " + v.DisplayName + (shown ? " has" : " lacks") + " the Match button");
            }
            Tests.LogProblems(report, errors, result);
        }

        // the outline 4 mm in front of the joint: the sides, the belly (+z) and the top
        static void Check(Part engine, Vector3 joint, string when, float[] wanted, Report.Result result)
        {
            Transform cowl = engine.FindModelTransform((string)Reach.Get(Reach.Module(engine, "KerbachFittedCowl"), "cowl"));
            if (cowl == null || !cowl.gameObject.activeInHierarchy) { result.Fail(when + ": the cowl is not shown"); return; }
            float[] all = MountTests.Outline(new List<MeshFilter> { cowl.GetComponent<MeshFilter>() }, engine.transform.worldToLocalMatrix, joint, joint.y + 0.004f);
            float[] seen = { Mathf.Max(all[0], all[36]), all[18], all[54] };    // angle 0 = +x, 90 degrees = +z = the belly
            result.Notes.Add(string.Format("{0}: half width {1:0.000}, belly {2:0.000}, top {3:0.000} m", when, seen[0], seen[1], seen[2]));
            string[] names = { "half width", "belly", "top" };
            for (int i = 0; i < 3; i++)
                if (Mathf.Abs(seen[i] - wanted[i]) > 0.005f) result.Fail(string.Format("{0}: {1} is {2:0.000} m instead of {3:0.000}", when, names[i], seen[i], wanted[i]));
        }
    }
}
