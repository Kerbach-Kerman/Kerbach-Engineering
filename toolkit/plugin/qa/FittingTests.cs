// Windows, gun bubbles and turret spots of the procedural fuselage: do guns and turrets sit on them, follow them and survive save and reload?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class FittingTests
    {
        const string Body = "kerbachShape.procedural.fuselage", Module = "KerbachProceduralFuselage";

        // A new fitting through the plugin's own AddFitting; kind 0 window, 1 bubble, 2 turret spot. Gives its number.
        public static int Add(PartModule shape, int kind, float place, float at, bool both, bool gun)
        {
            // the engines' plugin has a class of that name too: take the one that belongs to this shape
            object fitting = Reach.CallStatic(shape.GetType().Assembly.GetTypes().First(t => t.Name == "Fitting"), "New", kind);
            Reach.Set(fitting, "place", place);
            Reach.Set(fitting, "at", at);
            Reach.Set(fitting, "both", both);
            Reach.Set(fitting, "gun", gun);
            return (int)Reach.Call(shape, "AddFitting", fitting);
        }

        // turret, ball = the parts for the top and for both sides; plain = path of a craft whose fuselages must have none of it
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            AvailablePart info = PartLoader.getPartInfoByName(Body), turret = PartLoader.getPartInfoByName(node.GetValue("turret").Replace('_', '.')), ball = PartLoader.getPartInfoByName(node.GetValue("ball").Replace('_', '.'));
            if (turret == null || ball == null) throw new Exception("no such turret or ball");
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            yield return Tests.LoadAlone(info, report, result);
            if (result.Problems.Count > 0) yield break;
            Part body = EditorLogic.fetch.ship.parts[0];
            PartModule shape = Reach.Module(body, Module);
            Reach.Set(shape, "length", 6f);
            ShapeTests.Each(shape, s => { Reach.Set(s, "width", 1.8f); Reach.Set(s, "height", 1.8f); });
            int spot = Add(shape, 2, .5f, .6f, false, false);
            Add(shape, 1, .25f, .3f, true, true);
            int row = Add(shape, 0, .28f, .7f, true, false);
            object windows = Reach.Call(shape, "GetFitting", row);
            Reach.Set(windows, "count", 3);
            Reach.Set(windows, "length", .35f);
            Reach.Call(shape, "SetFitting", row, windows);
            yield return ShapeTests.Settle(alive);
            foreach (object s in (IEnumerable)Reach.Get(shape, "Spots"))
                if (!(bool)Reach.Get(s, "fits")) result.Fail("no room for a copy of fitting " + Reach.Get(s, "fitting"));
            Nodes(body, 3, "new", result);
            if (result.Problems.Count > 0) yield break;

            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            for (int i = 1; i <= 3; i++)
            {
                AttachNode at = body.FindAttachNode("mount" + i);
                Tests.Snap(craft, i == 1 ? turret : ball, "mount" + i, at.position, at.orientation, "bottom");
            }
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Sits("on the mounts", result);
            yield return Look("fittings", report, result);

            body = EditorLogic.fetch.ship.parts[0];
            shape = Reach.Module(body, Module);
            Part top = body.FindAttachNode("mount1").attachedPart;
            if (top == null) { Tests.LogProblems(report, errors, result); yield break; }
            Vector3 was = body.transform.InverseTransformPoint(top.transform.position);
            object moved = Reach.Call(shape, "GetFitting", spot);
            Reach.Set(moved, "at", (float)Reach.Get(moved, "at") + .5f / 6);
            Reach.Call(shape, "SetFitting", spot, moved);
            yield return ShapeTests.Settle(alive);
            Vector3 by = body.transform.InverseTransformPoint(top.transform.position) - was;
            result.Notes.Add("the turret spot went 0.5 m forward, the turret " + by.y.ToString("0.000") + " m forward and " + new Vector2(by.x, by.z).magnitude.ToString("0.000") + " m aside");
            if (Mathf.Abs(by.y - .5f) > .01f || new Vector2(by.x, by.z).magnitude > .01f) result.Fail("the turret did not follow its spot by 0.5 m");
            Sits("after moving the spot", result);

            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            string text = (string)Reach.Get(shape, "fittings");
            yield return ShapeTests.Again(saved, report, result);
            if (EditorLogic.fetch.ship.parts.Count == 4)
            {
                yield return ShapeTests.Settle(alive);
                if ((string)Reach.Get(Reach.Module(EditorLogic.fetch.ship.parts[0], Module), "fittings") != text) result.Fail("after save and reload: the fittings are not the same");
                Sits("after save and reload", result);
                yield return Look("fittings_reloaded", report, result);
            }

            string path = node.GetValue("plain");
            if (path != null)
            {
                ConfigNode plain = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path));
                if (plain == null) throw new Exception("no such craft: " + path);
                yield return ShapeTests.Again(plain, report, result);
                List<Part> bodies = EditorLogic.fetch.ship.parts.Where(p => p.partInfo.name == Body).ToList();
                foreach (Part p in bodies)
                {
                    int has = (int)Reach.Get(Reach.Module(p, Module), "FittingCount");
                    if (has != 0) result.Fail(Path.GetFileNameWithoutExtension(path) + ": a fuselage has " + has + " fittings");
                    if (p.FindModelComponents<Renderer>().Any(r => (r.name == "Glass" || r.name == "Inside") && r.enabled && r.gameObject.activeInHierarchy)) result.Fail(Path.GetFileNameWithoutExtension(path) + ": a fuselage without windows shows glass");
                    Nodes(p, 0, Path.GetFileNameWithoutExtension(path), result);
                }
                result.Notes.Add(Path.GetFileNameWithoutExtension(path) + ": " + bodies.Count + " fuselages without fittings");
                yield return ShapeTests.Look(report, result, "fittings_plain_craft", new[] { new Photo.View { From = new Vector3(0.7f, 0.9f, -0.4f) }, new Photo.View { From = Vector3.right } });
            }
            Tests.LogProblems(report, errors, result);
        }

        // The first ones in use can be snapped to, the rest are hidden.
        static void Nodes(Part body, int used, string when, Report.Result result)
        {
            for (int i = 1; i <= 8; i++)
            {
                AttachNode node = body.FindAttachNode("mount" + i);
                if (node == null) { result.Fail(when + ": no mount" + i); continue; }
                bool open = node.nodeType == AttachNode.NodeType.Stack && node.radius > .1f, hidden = node.nodeType == AttachNode.NodeType.Dock && node.radius < .01f;
                if (i <= used && !open) result.Fail(when + ": mount" + i + " can't be snapped to");
                if (i > used && !hidden) result.Fail(when + ": mount" + i + " is not in use but can be seen");
            }
        }

        static void Sits(string when, Report.Result result)
        {
            Part body = EditorLogic.fetch.ship.parts[0];
            Nodes(body, 3, when, result);
            for (int i = 1; i <= 3; i++)
            {
                AttachNode node = body.FindAttachNode("mount" + i);
                Part part = node.attachedPart;
                string name = when + ", mount" + i + ": ";
                if (part == null || part.parent != body) { result.Fail(name + "nothing is joined to it"); continue; }
                AttachNode own = part.FindAttachNode("bottom");
                float gap = Vector3.Distance(body.transform.TransformPoint(node.position), part.transform.TransformPoint(own.position));
                Vector3 way = body.transform.InverseTransformDirection(i == 1 ? part.transform.up : part.FindModelTransform("fireTransform").forward);
                Vector3 should = i == 1 ? Vector3.back : node.position.x > 0 ? Vector3.right : Vector3.left;
                float off = Vector3.Angle(way, should);
                result.Notes.Add(name + string.Format("{0}, {1:0.0} mm from the node, {2:0.0} degrees from {3}", part.partInfo.name, gap * 1000, off, i == 1 ? "straight up" : "straight out"));
                if (gap > .01f) result.Fail(name + "sits " + (gap * 1000).ToString("0") + " mm from the node");
                if (off > (i == 1 ? 1 : 4)) result.Fail(name + "points " + off.ToString("0") + " degrees away from " + (i == 1 ? "straight up" : "straight out"));
            }
            float left = body.FindAttachNode("mount2").position.x, right = body.FindAttachNode("mount3").position.x;
            if (left * right > 0) result.Fail(when + ": both gun bubbles are on one side");
        }

        static IEnumerator Look(string name, Report report, Report.Result result)
        {
            yield return ShapeTests.Look(report, result, name, new[] { new Photo.View { From = new Vector3(0.7f, 0.9f, -0.4f) }, new Photo.View { From = Vector3.right }, new Photo.View { From = new Vector3(0, 0.05f, -1) },
                new Photo.View { From = new Vector3(1, 0.4f, -0.3f), At = new Vector3(.9f, -1.2f, 0), Distance = 3 }, new Photo.View { From = new Vector3(1, 0.4f, -0.3f), At = new Vector3(.9f, 1.2f, 0), Distance = 3 },
                new Photo.View { From = new Vector3(0.8f, 0.6f, -0.5f), At = new Vector3(0, .6f, -1.2f), Distance = 4 } });
        }
    }
}
