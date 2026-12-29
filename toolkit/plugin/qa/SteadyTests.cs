// Does SAS hold a craft steady in roll? It scales its strength by the torque that the parts say they have; the craft is let go in level flight and gets one push.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class SteadyTests
    {
        // craft = path from KSP's folder (a copy is flown, the file is only read), several allowed, each followed by its own speed in m/s if a comma is there
        // height = metres, push = degrees a second of roll
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            foreach (string line in node.GetValues("craft"))
            {
                int comma = line.LastIndexOf(',');
                string path = comma < 0 ? line : line.Substring(0, comma).Trim();
                float speed = comma < 0 ? 100 : float.Parse(line.Substring(comma + 1));
                Report.Result result = report.Add("SAS holds steady: " + Path.GetFileNameWithoutExtension(path));
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path));
                if (craft == null) { result.Fail("no such craft: " + path); continue; }
                SolidTests.Shut(craft, "kerbachShape.procedural.bomb.bay");
                string file = Path.Combine(report.Folder, "steady.craft");
                craft.Save(file);
                yield return Scenes.Runway(file, 1);
                yield return One(FlightGlobals.ActiveVessel, speed, FlightTests.Number(node, "height", 1500), FlightTests.Number(node, "push", 30), report, result, alive);
                yield return FlightTests.Screen(report, result, "steady_" + Path.GetFileNameWithoutExtension(path));
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator One(Vessel vessel, float speed, float height, float push, Report report, Report.Result result, Action alive)
        {
            int count = vessel.parts.Count;
            for (float from = Time.time; Time.time - from < 2;) { alive(); yield return new WaitForFixedUpdate(); }
            yield return Aloft.Lift(vessel, height, 3, null, result, alive);
            if (result.Problems.Count > 0) yield break;
            foreach (ModuleEngines e in vessel.parts.SelectMany(p => p.FindModulesImplementing<ModuleEngines>()))
            {
                e.independentThrottle = true;
                e.independentThrottlePercentage = 60;
                if (!e.EngineIgnited) e.Activate();
            }
            for (float from = Time.time; Time.time - from < 3;) { alive(); yield return new WaitForFixedUpdate(); }
            Aloft.Release(vessel, speed);
            vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, true);
            bool on = vessel.Autopilot.Enable(VesselAutopilot.AutopilotMode.StabilityAssist);
            if (!on && !vessel.Autopilot.Enabled) { result.Fail("test: SAS can't be switched on"); yield break; }

            var bank = new List<Vector2>();                      // seconds since the push, degrees
            float began = Time.time, pushed = -1, next = 0;
            string track = "";
            while (pushed < 0 || Time.time - pushed < 30)
            {
                alive();
                if (vessel == null || vessel.state == Vessel.State.DEAD) { result.Fail("destroyed after " + (Time.time - began).ToString("0") + " s"); yield break; }
                if (vessel.parts.Count < count) { result.Fail("lost " + (count - vessel.parts.Count) + " parts after " + (Time.time - began).ToString("0") + " s"); yield break; }
                if (vessel.LandedOrSplashed) { result.Fail("came down before the test was over"); yield break; }
                if (pushed < 0 && Time.time - began > 5)
                {
                    Torque(vessel, result);
                    Push(vessel, push);
                    pushed = Time.time;
                }
                Transform nose = vessel.ReferenceTransform;
                float now = Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.upAxis, nose.up), -nose.forward, nose.up);
                if (pushed >= 0) bank.Add(new Vector2(Time.time - pushed, now));
                if (Time.time - began >= next)
                {
                    next += pushed >= 0 && Time.time - pushed < 5 ? 0.5f : 2;
                    track += string.Format("{0}{1:0.0} s: bank {2:0.0}, {3:0} m/s, {4:0} m, roll command {5:0.00}", track == "" ? "" : " | ", Time.time - began, now, vessel.srfSpeed, vessel.altitude, vessel.ctrlState.roll);
                }
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(track);
            float most = bank.Max(b => Mathf.Abs(Mathf.DeltaAngle(bank[0].y, b.y)));
            float[] late = bank.Where(b => b.x > 15).Select(b => b.y).ToArray();
            float swing = late.Max() - late.Min();
            // how often it turns round after the first five seconds, by more than one degree
            int turns = 0, way = 0;
            float edge = 0;
            bool first = true;
            foreach (float b in bank.Where(b => b.x > 5).Select(b => b.y))
            {
                if (first) { edge = b; first = false; continue; }
                float moved = b - edge;
                if (way != 0 && moved * way > 0) edge = b;
                else if (Mathf.Abs(moved) > 1) { if (way != 0) turns++; way = moved > 0 ? 1 : -1; edge = b; }
            }
            result.Notes.Add(string.Format("pushed {0:0} degrees a second: rolled at most {1:0.0} degrees; from 15 to 30 s after it the bank stayed within {2:0.0} degrees; turned round {3} times by more than 1 degree after the first 5 s", push, most, swing, turns));
            if (swing > 1) result.Fail("still moves by " + swing.ToString("0.0") + " degrees in roll 15 to 30 s after the push");
            if (turns > 2) result.Fail("rocks: turned round " + turns + " times");
        }

        // added up as VesselAutopilot.VesselSAS.GetTotalVesselTorque does it
        static void Torque(Vessel vessel, Report.Result result)
        {
            Vector3 pos = Vector3.zero, neg = Vector3.zero;
            foreach (Part p in vessel.parts)
                foreach (PartModule m in p.Modules)
                {
                    var gives = m as ITorqueProvider;
                    if (gives == null) continue;
                    Vector3 a, b;
                    gives.GetPotentialTorque(out a, out b);
                    pos += a; neg += b;
                }
            Vector3 most = Vector3.Max(pos, neg);
            float pitch = most.x / vessel.MOI.x, roll = most.y / vessel.MOI.y, yaw = most.z / vessel.MOI.z;
            result.Notes.Add(string.Format("at {0:0} m/s the parts report {1:0.00} for pitch, {2:0.00} for roll, {3:0.00} for yaw (torque by inertia; below 0.1 SAS raises its strength, up to 10 times)", vessel.srfSpeed, pitch, roll, yaw));
            if (vessel.srfSpeed < 60) result.Fail("test: only " + vessel.srfSpeed.ToString("0") + " m/s, too slow to judge the report");
            if (roll <= 0.1f) result.Fail("reports too little torque for roll: " + roll.ToString("0.000"));
            if (pitch <= 0.05f) result.Fail("reports too little torque for pitch: " + pitch.ToString("0.000"));
        }

        // the whole craft starts to turn about its long axis, as in a gust
        static void Push(Vessel vessel, float degrees)
        {
            Vector3 turn = vessel.ReferenceTransform.up * degrees * Mathf.Deg2Rad, middle = vessel.CoM;
            foreach (Part p in vessel.parts.Where(p => p.rb != null))
            {
                p.rb.angularVelocity += turn;
                p.rb.velocity += Vector3.Cross(turn, p.rb.worldCenterOfMass - middle);
            }
        }
    }
}
