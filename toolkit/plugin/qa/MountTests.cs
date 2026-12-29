// Joins parts to a cockpit's nodes in the hangar: do they sit on the node, which way do guns point, does a matched cowl meet the skin behind it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class MountTests
    {
        // on = cockpit; mount = its node, part, the part's node (several allowed)
        // and after that, for a gun, where it should point: degrees from the nose, degrees from straight up
        // match = true also presses "Match cowl to the part behind" on every part that has the button
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            AvailablePart root;
            List<Tests.Mount> mounts;
            ConfigNode craft = Craft(node, out root, out mounts);
            yield return Scenes.Editor();
            alive();
            int errors = report.ErrorCount;
            yield return Tests.Load(craft, root, mounts.Count + 1, report, result);
            if (result.Problems.Count > 0) yield break;

            List<Part> parts = EditorLogic.fetch.ship.parts;
            Part cockpit = parts[0];
            foreach (Tests.Mount m in mounts)
            {
                string name = m.RootNode + ", " + m.Part.name + ": ";
                AttachNode at = cockpit.FindAttachNode(m.RootNode);
                Part part = at.attachedPart;
                AttachNode own = part == null ? null : part.FindAttachNode(m.PartNode);
                if (part == null || part.parent != cockpit || own.attachedPart != cockpit) { result.Fail(name + "is not joined"); continue; }

                float gap = Vector3.Distance(cockpit.transform.TransformPoint(at.position), part.transform.TransformPoint(own.position));
                result.Notes.Add(name + string.Format("nodes {0:0.0} mm apart, node sizes {1} and {2}", gap * 1000, at.size, own.size));
                if (gap > 0.01f) result.Fail(name + "sits " + (gap * 1000).ToString("0") + " mm from the node");
                // KSP snaps a part only if the two nodes face each other within about 45 degrees
                if (Vector3.Dot(own.orientation.normalized, at.orientation.normalized) >= -0.7f)
                    result.Notes.Add(name + "as it comes out of the parts list it does not snap here; it has to be turned with the keys first");
                Vector3 nose = cockpit.transform.up, roof = -cockpit.transform.forward;
                result.Notes.Add(name + string.Format("its own +y is {0:0} degrees from the nose and {1:0} from straight up, its -z is {2:0} degrees from straight up",
                    Vector3.Angle(part.transform.up, nose), Vector3.Angle(part.transform.up, roof), Vector3.Angle(-part.transform.forward, roof)));
                Transform barrel = part.FindModelTransform("fireTransform");
                if (barrel != null)
                {
                    float ahead = Vector3.Angle(barrel.forward, nose), above = Vector3.Angle(barrel.forward, roof);
                    result.Notes.Add(name + string.Format("the guns point {0:0} degrees away from the nose and {1:0} from straight up", ahead, above));
                    if (m.Aim != null && (Mathf.Abs(ahead - m.Aim[0]) > 4 || Mathf.Abs(above - m.Aim[1]) > 4))
                        result.Fail(name + string.Format("the guns should point {0:0} degrees away from the nose and {1:0} from straight up", m.Aim[0], m.Aim[1]));
                }
                else if (m.Aim != null) result.Fail(name + "has no fireTransform");
                if (node.GetValue("match") == "true") Match(cockpit, part, own, name, result);
            }
            for (int i = 0; i < 5; i++) yield return null;
            yield return new WaitForEndOfFrame();
            string file = "mount_" + root.name + (node.GetValue("picture") ?? "") + ".jpg";
            // from the front right, the right side and straight ahead; then each joint close by
            var views = new List<Photo.View> { new Photo.View { From = new Vector3(0.7f, 0.9f, -0.4f) }, new Photo.View { From = Vector3.right },
                new Photo.View { From = Vector3.up } };
            if (node.GetValue("below") == "true") views.AddRange(new[] { Vector3.forward, new Vector3(0.5f, 0.3f, 1), new Vector3(-0.5f, 0.3f, 1) }.Select(d => new Photo.View { From = d }));
            foreach (Tests.Mount m in mounts)
                views.Add(new Photo.View { From = new Vector3(1, 0.3f, -0.3f), At = cockpit.FindAttachNode(m.RootNode).position, Distance = 3 });
            Photo.Views(parts, Path.Combine(report.Folder, file), views);
            result.Pictures.Add(file);
            Tests.LogProblems(report, errors, result);
        }

        // The cockpit with everything on its nodes, for this test and for FireTests.
        public static ConfigNode Craft(ConfigNode node, out AvailablePart root, out List<Tests.Mount> mounts)
        {
            root = Find(node.GetValue("on"));
            mounts = new List<Tests.Mount>();
            foreach (string line in node.GetValues("mount"))
            {
                string[] words = line.Split(',').Select(w => w.Trim()).ToArray();
                if (words.Length != 3 && words.Length != 5) throw new Exception("mount needs a node, a part and the part's node, and may give two angles: " + line);
                mounts.Add(new Tests.Mount { RootNode = words[0], Part = Find(words[1]), PartNode = words[2],
                    Aim = words.Length == 5 ? new[] { float.Parse(words[3]), float.Parse(words[4]) } : null });
            }
            return Tests.MountCraft(root, mounts);
        }

        static AvailablePart Find(string name)
        {
            AvailablePart part = name == null ? null : PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (part == null) throw new Exception("no loaded part is called " + name);
            return part;
        }

        // Presses the button, then compares the two outlines 4 mm to either side of the joint.
        static void Match(Part cockpit, Part engine, AttachNode joint, string name, Report.Result result)
        {
            PartModule module = null;
            foreach (PartModule m in engine.Modules) if (m.moduleName == "KerbachFittedCowl") module = m;
            if (module == null) return;
            Transform cowl = engine.FindModelTransform((string)module.GetType().GetField("cowl").GetValue(module));
            if (cowl == null || !cowl.gameObject.activeInHierarchy) { result.Fail(name + "the cowl is not shown"); return; }
            Matrix4x4 toEngine = engine.transform.worldToLocalMatrix;
            float y = joint.position.y;
            float[] behind = Outline(cockpit.FindModelComponents<MeshFilter>(), toEngine, joint.position, y - 0.004f);
            float[] before = Outline(new List<MeshFilter> { cowl.GetComponent<MeshFilter>() }, toEngine, joint.position, y + 0.004f);
            module.GetType().GetMethod("MatchCowl").Invoke(module, null);
            if ((string)module.GetType().GetField("outline").GetValue(module) == "") { result.Fail(name + "the cowl could not be matched"); return; }
            float[] after = Outline(new List<MeshFilter> { cowl.GetComponent<MeshFilter>() }, toEngine, joint.position, y + 0.004f);
            result.Notes.Add(name + "step between cowl and skin, round cowl: " + Step(before, behind));
            result.Notes.Add(name + "step between cowl and skin, matched: " + Step(after, behind));
            // a pipe or a scoop that crosses the joint stands out in a few directions; a cowl that does not fit is off in many
            int off = behind.Where((r, i) => Mathf.Abs(after[i] - r) > 0.03f).Count();
            result.Notes.Add(name + "matched cowl more than 30 mm off in " + off + " of " + behind.Length + " directions");
            if (off > behind.Length / 8) result.Fail(name + "the matched cowl does not meet the skin behind it");
        }

        static string Step(float[] a, float[] b)
        {
            int unseen = a.Where((r, i) => r <= 0 || b[i] <= 0).Count();
            return string.Format("mean {0:0} mm, at most {1:0} mm{2}", a.Select((r, i) => Mathf.Abs(r - b[i])).Average() * 1000,
                a.Select((r, i) => Mathf.Abs(r - b[i])).Max() * 1000, unseen == 0 ? "" : ", nothing found in " + unseen + " of " + a.Length + " directions");
        }

        // The outermost distance from the joint's middle to the meshes cut at height y, in 72 directions; 0 where nothing is found.
        public static float[] Outline(List<MeshFilter> meshes, Matrix4x4 toPart, Vector3 middle, float y)
        {
            var far = new float[72];
            foreach (MeshFilter filter in meshes)
            {
                Renderer shown = filter.GetComponent<Renderer>();
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || shown == null || !shown.enabled || !filter.gameObject.activeInHierarchy) continue;
                Matrix4x4 m = toPart * filter.transform.localToWorldMatrix;
                Vector3[] v = filter.sharedMesh.vertices.Select(p => m.MultiplyPoint3x4(p)).ToArray();
                int[] t = filter.sharedMesh.triangles;
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    var cut = new List<Vector2>();
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 a = v[t[i + k]], b = v[t[i + (k + 1) % 3]];
                        if ((a.y < y) == (b.y < y)) continue;
                        Vector3 p = Vector3.Lerp(a, b, (y - a.y) / (b.y - a.y));
                        cut.Add(new Vector2(p.x - middle.x, p.z - middle.z));
                    }
                    if (cut.Count != 2) continue;
                    Vector2 side = cut[1] - cut[0];
                    for (int d = 0; d < far.Length; d++)
                    {
                        float angle = 2 * Mathf.PI * d / far.Length;
                        var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        float cross = way.x * side.y - way.y * side.x;
                        if (Mathf.Abs(cross) < 1e-9f) continue;
                        float r = (cut[0].x * side.y - cut[0].y * side.x) / cross, s = (cut[0].x * way.y - cut[0].y * way.x) / cross;
                        if (r > 0 && s >= -1e-4f && s <= 1.0001f) far[d] = Mathf.Max(far[d], r);
                    }
                }
            }
            return far;
        }
    }
}
