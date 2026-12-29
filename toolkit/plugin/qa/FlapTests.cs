// Deploys a mirrored pair of control surfaces as flaps and measures which way each one moves, in the hangar and on the runway.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class FlapTests
    {
        // craft = path from KSP's folder (a copy is used, the file is only read); pair = the two parts' numbers in that file
        // action = action group that deploys them on the runway, such as Custom01; without it they are switched on directly
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            string from = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft"));
            uint[] pair = node.GetValue("pair").Split(',').Select(n => uint.Parse(n.Trim())).ToArray();
            ConfigNode craft = ConfigNode.Load(from);
            if (craft == null) throw new Exception("no such craft: " + from);
            ConfigNode[] parts = craft.GetNodes("PART");
            string first = parts[0].GetValue("part");
            AvailablePart root = PartLoader.getPartInfoByName(first.Substring(0, first.LastIndexOf('_')).Replace('_', '.'));
            if (root == null) throw new Exception("the craft starts with an unknown part: " + first);

            int errors = report.ErrorCount;
            yield return Scenes.Editor();
            alive();
            yield return Tests.Load(craft, root, parts.Length, report, result);
            if (result.Problems.Count > 0) yield break;
            result.Notes.Add(parts.Length + " parts loaded in the hangar");
            yield return new WaitForSecondsRealtime(2);
            yield return Deploy(EditorLogic.fetch.ship.parts, pair, Vector3.up, null, "hangar: ", result);

            alive();
            string file = Path.Combine(report.Folder, "flaps.craft");
            File.Copy(from, file, true);
            yield return Scenes.Runway(file);
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != parts.Length) result.Fail("runway: only " + vessel.parts.Count + " of " + parts.Length + " parts are there");
            yield return new WaitForSecondsRealtime(5);
            alive();
            Action toggle = null;
            if (node.HasValue("action"))
            {
                var group = (KSPActionGroup)Enum.Parse(typeof(KSPActionGroup), node.GetValue("action"));
                toggle = () => vessel.ActionGroups.ToggleGroup(group);
            }
            yield return Deploy(vessel.parts, pair, vessel.upAxis, toggle, "runway: ", result);
            yield return FlightTests.Screen(report, result, "flaps_" + Path.GetFileNameWithoutExtension(from));
            Tests.LogProblems(report, errors, result);
        }

        static IEnumerator Deploy(List<Part> parts, uint[] pair, Vector3 up, Action toggle, string where, Report.Result result)
        {
            var surfaces = new List<ModuleControlSurface>();
            foreach (uint id in pair)
            {
                Part part = parts.FirstOrDefault(p => p.craftID == id);
                var surface = part == null ? null : part.FindModuleImplementing<ModuleControlSurface>();
                if (surface == null) { result.Fail(where + "part " + id + " has no control surface"); yield break; }
                surfaces.Add(surface);
            }
            Transform root = parts[0].transform;
            Vector3 roof = root.InverseTransformDirection(up).normalized;
            Vector3[] before = surfaces.Select(s => Middle(s, root)).ToArray();
            Quaternion[] turned = surfaces.Select(s => Turn(s, root)).ToArray();
            if (toggle != null) toggle(); else foreach (ModuleControlSurface s in surfaces) s.deploy = true;
            yield return new WaitForSecondsRealtime(5);

            var angles = new float[surfaces.Count];
            for (int i = 0; i < surfaces.Count; i++)
            {
                ModuleControlSurface s = surfaces[i];
                float down = -Vector3.Dot(Middle(s, root) - before[i], roof);
                angles[i] = Quaternion.Angle(turned[i], Turn(s, root));
                string name = where + (root.InverseTransformPoint(s.part.transform.position).x < 0 ? "left" : "right");
                result.Notes.Add(string.Format("{0}: turned {1:0.0} degrees of {2:0}, its surface moved {3:0} mm {4}; mirrorDeploy {5}, partDeployInvert {6}",
                    name, angles[i], s.deployAngle, Mathf.Abs(down) * 1000, down > 0 ? "down" : "up", s.mirrorDeploy, s.partDeployInvert));
                if (!s.deploy) result.Fail(name + " was not deployed");
                else if (down < 0.005f) result.Fail(name + " did not move down");
            }
            if (angles.Max() - angles.Min() > 3) result.Fail(where + "the two turned by different angles");
        }

        // The hinge is at the front edge, so the middle of what moves goes the way the trailing edge goes.
        public static Vector3 Middle(ModuleControlSurface surface, Transform root)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (MeshFilter filter in Moving(surface).GetComponentsInChildren<MeshFilter>(false))
            {
                if (filter.sharedMesh == null) continue;
                sum += root.InverseTransformPoint(filter.transform.TransformPoint(filter.sharedMesh.bounds.center));
                count++;
            }
            if (count == 0) throw new Exception("the control surface shows no mesh that moves");
            return sum / count;
        }

        static Quaternion Turn(ModuleControlSurface surface, Transform root) { return Quaternion.Inverse(root.rotation) * Moving(surface).rotation; }

        static Transform Moving(ModuleControlSurface surface)
        {
            Transform moving = surface.part.FindModelTransform(surface.transformName);
            if (moving == null) throw new Exception("no " + surface.transformName + " in " + surface.part.name);
            return moving;
        }
    }
}
