// Is a shape solid in flight? Its collision shapes must not be triggers, and a bomb that comes loose behind shut doors must stay in the bay.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class SolidTests
    {
        // part = pattern, each alone; craft = path from KSP's folder (a copy is used)
        // drop = bombs of that craft that come loose, bay = the part they must stay in; they are pushed to the rear at 2 m/s2 for 20 s
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            foreach (AvailablePart info in node.HasValue("part") ? Tests.Matching(node) : new List<AvailablePart>())
            {
                string alone = Path.Combine(report.Folder, "solid.craft");
                Tests.OnePartCraft(info).Save(alone);
                yield return One(alone, info.name, null, null, report, alive);
            }
            foreach (string path in node.GetValues("craft"))
            {
                string copy = Path.Combine(report.Folder, "solid.craft");
                ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path));
                if (craft == null) throw new Exception("no such craft: " + path);
                if (node.HasValue("bay")) summary.Notes.Add(Path.GetFileNameWithoutExtension(path) + ": " + Shut(craft, node.GetValue("bay").Replace('_', '.')) + " bays were saved open and shut in the copy");
                craft.Save(copy);
                yield return One(copy, Path.GetFileNameWithoutExtension(path), node.GetValue("drop"), node.GetValue("bay"), report, alive);
            }
        }

        // A craft may have been saved with its doors open. KSP keeps that in the animation's own fields.
        public static int Shut(ConfigNode craft, string bay)
        {
            int open = 0;
            foreach (ConfigNode m in craft.GetNodes("PART").Where(p => p.GetValue("part").StartsWith(bay + "_")).SelectMany(p => p.GetNodes("MODULE")).Where(m => m.GetValue("name") == "ModuleAnimateGeneric"))
            {
                if (m.GetValue("animSwitch") == "False") open++;
                m.SetValue("animSwitch", "True", true);
                m.SetValue("animTime", "0", true);
            }
            return open;
        }

        static IEnumerator One(string file, string name, string drop, string bayName, Report report, Action alive)
        {
            alive();
            Report.Result result = report.Add("solid: " + name);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 1);
            Vessel vessel = FlightGlobals.ActiveVessel;
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);
            foreach (var kind in vessel.parts.Where(p => p.partInfo.name.StartsWith("kerbachShape")).GroupBy(p => p.partInfo.name))
            {
                List<MeshCollider> hulls = kind.SelectMany(p => p.GetComponentsInChildren<MeshCollider>(true)).Where(c => c.name == "Hull").ToList();
                int open = hulls.Count(c => c.isTrigger), off = hulls.Count(c => !c.enabled);
                result.Notes.Add(string.Format("{0} x {1}: {2} collision shapes, {3} of them triggers, {4} switched off", kind.Count(), kind.Key, hulls.Count, open, off));
                if (hulls.Count == 0) result.Fail(kind.Key + " has no collision shape called Hull");
                if (open > 0) result.Fail(kind.Key + ": " + open + " collision shapes let everything through");
            }
            if (drop != null) yield return Drop(vessel, drop.Replace('_', '.'), bayName.Replace('_', '.'), report, result, alive);
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static IEnumerator Drop(Vessel vessel, string drop, string bayName, Report report, Report.Result result, Action alive)
        {
            Part bay = vessel.parts.FirstOrDefault(p => p.partInfo.name == bayName);
            List<Part> bombs = vessel.parts.Where(p => p.partInfo.name == drop).ToList();
            if (bay == null || bombs.Count == 0) { result.Fail("no " + (bay == null ? bayName : drop) + " on the craft"); yield break; }
            PartModule shape = Reach.Module(bay, "KerbachProceduralFuselage");
            float half = (float)Reach.Get(shape, "length") / 2, wide = Mathf.Max((float)Reach.Get(shape, "frontWidth"), (float)Reach.Get(shape, "rearWidth")) / 2,
                high = Mathf.Max((float)Reach.Get(shape, "frontHeight"), (float)Reach.Get(shape, "rearHeight")) / 2;
            var doors = bay.FindModuleImplementing<ModuleAnimateGeneric>();
            if (doors != null && doors.animTime > 0.01f) { result.Fail("the doors are not shut, so this proves nothing"); yield break; }
            Func<Part, Vector3> place = p => bay.transform.InverseTransformPoint(p.transform.position);
            var from = bombs.Select(place).ToArray();
            var far = (Vector3[])from.Clone();
            foreach (Part bomb in bombs)
            {
                bomb.decouple(0);
                if (bomb.rb != null) bomb.rb.constraints = RigidbodyConstraints.None;
            }
            float began = Time.time;
            while (Time.time - began < 20)
            {
                alive();
                for (int i = 0; i < bombs.Count; i++)
                {
                    if (bombs[i] == null || bombs[i].rb == null) continue;
                    bombs[i].rb.WakeUp();
                    bombs[i].rb.AddForce(-bay.transform.up * 2, ForceMode.Acceleration);
                    far[i] = place(bombs[i]);
                }
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(string.Format("the bay is {0:0.00} m long, {1:0.00} wide, {2:0.00} high", half * 2, wide * 2, high * 2));
            for (int i = 0; i < bombs.Count; i++)
            {
                string name = "bomb " + (i + 1) + ": ";
                result.Notes.Add(name + string.Format("from {0} to {1} (x sideways, y to the nose, z to the belly, from the bay's middle)", from[i].ToString("0.00"), far[i].ToString("0.00")));
                if (bombs[i] == null) result.Fail(name + "was destroyed");
                else if (Mathf.Abs(far[i].y) > half + 0.1f || Mathf.Abs(far[i].x) > wide || Mathf.Abs(far[i].z) > high) result.Fail(name + "left the bay");
                else if ((far[i] - from[i]).magnitude < 0.02f) result.Fail(name + "did not come loose, so this proves nothing");
            }
            yield return FlightTests.Screen(report, result, "solid_drop");
        }
    }
}
