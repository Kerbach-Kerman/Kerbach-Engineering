// One short flight with nobody at the controls: BDArmory's AI pilot in the cockpit takes off, climbs and circles, and on the way the guns fire once.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class PilotTests
    {
        // craft = path from KSP's folder (a copy is flown, the file is only read)
        // site = launch site, KSP's runway if left out
        // without = part taken out of the copy first, such as a second weapon manager or AI pilot
        // airborne = seconds allowed from switching the pilot on to 10 m above the ground, seconds = length of the whole flight, fire = height at which the guns fire
        public static IEnumerator Fly(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            float allowed = FlightTests.Number(node, "airborne", 60), seconds = FlightTests.Number(node, "seconds", 120), fireAt = FlightTests.Number(node, "fire", 150);
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            foreach (string name in node.GetValues("without")) result.Notes.Add("taken out of the copy: " + TakeOut(craft, name) + " x " + name);
            string file = Path.Combine(report.Folder, "flight.craft");
            craft.Save(file);
            int errors = report.ErrorCount, count = craft.GetNodes("PART").Length;
            yield return Scenes.Runway(file, 1, false, node.GetValue("site") ?? "Runway");
            Vessel vessel = FlightGlobals.ActiveVessel;
            result.Notes.Add(vessel.parts.Count + " parts, " + vessel.GetTotalMass().ToString("0.00") + " t");
            if (vessel.parts.Count != count) { result.Fail("only " + vessel.parts.Count + " of " + count + " parts are there"); yield break; }
            PartModule pilot = Only(vessel, "BDModulePilotAI", result), manager = Only(vessel, "MissileFire", result);
            if (pilot == null || manager == null) yield break;

            // until somebody switches it on, the pilot must do nothing
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            yield return Wait(4, alive);
            Vector3d stood = new Vector3d(vessel.latitude, vessel.longitude, 0);
            float push = 0;
            for (float from = Time.time; Time.time - from < 8;)
            {
                alive();
                if (vessel == null || vessel.state == Vessel.State.DEAD) { result.Fail("destroyed while standing"); yield break; }
                push = Mathf.Max(push, vessel.ctrlState.mainThrottle, Mathf.Abs(vessel.ctrlState.pitch), Mathf.Abs(vessel.ctrlState.roll), Mathf.Abs(vessel.ctrlState.yaw));
                yield return new WaitForFixedUpdate();
            }
            double drift = Away(vessel, stood);
            result.Notes.Add(string.Format("before the pilot was on: moved {0:0.00} m in 8 s, largest control input {1:0.00}", drift, push));
            if ((bool)Reach.Get(pilot, "pilotOn")) result.Fail("the AI pilot is on by itself");
            if (drift > 0.5) result.Fail("moved before the pilot was switched on");

            List<ModuleEngines> engines = vessel.parts.SelectMany(p => p.FindModulesImplementing<ModuleEngines>()).ToList();
            foreach (ModuleEngines e in engines) if (!e.EngineIgnited) e.Activate();
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            Reach.Call(pilot, "ActivatePilot");
            if (!(bool)Reach.Get(pilot, "pilotOn")) { result.Fail("the AI pilot can't be switched on"); yield break; }

            float began = Time.time, nextNote = 0, up = -1;
            double top = 0, fastest = 0, most = 0, lowest = double.MaxValue;
            bool fired = false;
            string track = "";
            // rocking: how often the roll turns round, counted only when it swung more than 3 degrees since the last turn
            float bank = 0, edge = 0, farthest = 0, fastRoll = 0;
            int way = 0, turns = 0;
            while (Time.time - began < seconds)
            {
                alive();
                float now = Time.time - began;
                if (vessel == null || vessel.state == Vessel.State.DEAD || vessel.parts.Count == 0) { result.Fail("destroyed after " + now.ToString("0") + " s"); break; }
                if (vessel.parts.Count < count) { result.Fail("lost " + (count - vessel.parts.Count) + " parts after " + now.ToString("0") + " s"); break; }
                double height = vessel.radarAltitude;
                if (up < 0 && !vessel.LandedOrSplashed && height > 10) { up = now; yield return FlightTests.Screen(report, result, "flight_1_takeoff"); }
                if (up >= 0 && vessel.LandedOrSplashed) { result.Fail("touched the ground again after " + now.ToString("0") + " s"); break; }
                if (up < 0 && now > allowed + 30) { result.Fail("never left the ground"); break; }
                top = Math.Max(top, height); fastest = Math.Max(fastest, vessel.srfSpeed);
                if (up >= 0) { most = Math.Max(most, vessel.geeForce); if (now > up + 20) lowest = Math.Min(lowest, height); }
                Transform nose = vessel.ReferenceTransform;
                bank = Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.upAxis, nose.up), -nose.forward, nose.up);
                if (up >= 0)
                {
                    farthest = Mathf.Max(farthest, Mathf.Abs(bank));
                    fastRoll = Mathf.Max(fastRoll, Mathf.Abs(vessel.angularVelocity.y) * Mathf.Rad2Deg);
                    float moved = Mathf.DeltaAngle(edge, bank);
                    if (way != 0 && moved * way > 0) edge = bank;
                    else if (Mathf.Abs(moved) > 3)
                    {
                        if (way != 0) turns++;
                        way = moved > 0 ? 1 : -1;
                        edge = bank;
                    }
                }
                if (now >= nextNote)
                {
                    nextNote += 5;
                    track += string.Format("{0}{1:0} s: {2:0} m/s, {3:0} m, {4:+0;-0} m/s up, bank {6:0}, {5}", track == "" ? "" : " | ", now, vessel.srfSpeed, height, vessel.verticalSpeed, Reach.Get(pilot, "currentStatus"), bank);
                }
                if (!fired && up >= 0 && height > fireAt)
                {
                    fired = true;
                    yield return Fire(vessel, report, result, alive);
                }
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(track);
            result.Notes.Add(string.Format("in the air after {0}; highest {1:0} m, fastest {2:0} m/s, at most {3:0.0} g{4}", up < 0 ? "never" : up.ToString("0") + " s", top, fastest, most,
                lowest == double.MaxValue ? "" : string.Format(", never below {0:0} m once it had flown 20 s", lowest)));
            result.Notes.Add(string.Format("roll: changed direction {0} times by more than 3 degrees, banked at most {1:0} degrees, rolled at most {2:0} degrees a second", turns, farthest, fastRoll));
            if (up > allowed) result.Fail("needed " + up.ToString("0") + " s to get into the air");
            if (!fired) result.Fail("the guns were never fired: it did not reach " + fireAt.ToString("0") + " m");
            yield return FlightTests.Screen(report, result, "flight_3_end");
            if (vessel != null && vessel.state != Vessel.State.DEAD && pilot != null)
            {
                foreach (ModuleEngines e in engines.Where(e => e != null && (!e.EngineIgnited || e.flameout))) result.Fail(e.part.partInfo.name + " stopped: " + e.statusL2);
                Reach.Call(pilot, "DeactivatePilot");
                if ((bool)Reach.Get(pilot, "pilotOn")) result.Fail("the AI pilot can't be switched off");
            }
            Tests.LogProblems(report, errors, result);
        }

        // all guns at once for three seconds, while the pilot flies on; the rounds may lie in ammo boxes, so the whole craft is counted
        static IEnumerator Fire(Vessel vessel, Report report, Report.Result result, Action alive)
        {
            List<PartModule> guns = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).Where(m => m.moduleName == "ModuleWeapon").ToList();
            if (guns.Count == 0) { result.Fail("no guns on the craft"); yield break; }
            var before = new Dictionary<string, double>();
            foreach (string round in guns.Select(g => (string)Reach.Get(g, "ammoName")).Distinct()) before[round] = Rounds(vessel, round);
            foreach (PartModule gun in guns) Reach.Call(gun, "EnableWeapon");
            for (float from = Time.time; Time.time - from < 6 && guns.Any(g => g != null && Reach.Get(g, "weaponState").ToString() != "Enabled");) { alive(); yield return null; }
            int ready = guns.Count(g => g != null && Reach.Get(g, "weaponState").ToString() == "Enabled");
            double speed = vessel.srfSpeed, height = vessel.radarAltitude;
            foreach (PartModule gun in guns) if (gun != null) Reach.Set(gun, "agHoldFiring", true);
            yield return Wait(1.5f, alive);
            yield return FlightTests.Screen(report, result, "flight_2_fires");
            yield return Wait(1.5f, alive);
            int blocked = guns.Count(g => g != null && (bool)Reach.Get(g, "pointingAtSelf"));
            foreach (PartModule gun in guns) if (gun != null) { Reach.Set(gun, "agHoldFiring", false); Reach.Call(gun, "DisableWeapon"); }
            result.Notes.Add(string.Format("fired at {0:0} m and {1:0} m/s: {2} of {3} guns ready", height, speed, ready, guns.Count));
            if (ready < guns.Count) result.Fail((guns.Count - ready) + " guns can't be switched on");
            if (blocked > 0) result.Fail(blocked + " guns point at their own craft");
            foreach (var round in before)
            {
                double used = round.Value - Rounds(vessel, round.Key);
                result.Notes.Add(string.Format("{0}: used {1:0} of {2:0} rounds", round.Key, used, round.Value));
                if (used < 1) result.Fail("no " + round.Key + " rounds were used");
            }
        }

        static double Rounds(Vessel vessel, string name)
        {
            return vessel == null ? 0 : vessel.parts.Sum(p => p.Resources.Contains(name) ? p.Resources[name].amount : 0);
        }

        static PartModule Only(Vessel vessel, string name, Report.Result result)
        {
            List<PartModule> all = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).Where(m => m.moduleName == name).ToList();
            if (all.Count != 1) result.Fail(all.Count + " x " + name + " on the craft instead of 1");
            return all.FirstOrDefault();
        }

        static IEnumerator Wait(float seconds, Action alive)
        {
            for (float from = Time.time; Time.time - from < seconds;) { alive(); yield return new WaitForFixedUpdate(); }
        }

        static double Away(Vessel vessel, Vector3d from)
        {
            double metres = Math.PI / 180 * vessel.mainBody.Radius;
            double north = (vessel.latitude - from.x) * metres, east = (vessel.longitude - from.y) * metres * Math.Cos(from.x * Math.PI / 180);
            return Math.Sqrt(north * north + east * east);
        }

        // Removes parts that carry nothing themselves, and what points to them.
        public static int TakeOut(ConfigNode craft, string name)
        {
            List<ConfigNode> all = craft.GetNodes("PART").ToList();
            List<string> gone = all.Select(p => p.GetValue("part")).Where(id => id.Substring(0, id.LastIndexOf('_')) == name.Replace('_', '.')).ToList();
            craft.RemoveNodes("PART");
            foreach (ConfigNode part in all)
            {
                if (gone.Contains(part.GetValue("part")))
                {
                    if (part.HasValue("link")) throw new Exception(name + " carries other parts and can't be taken out");
                    continue;
                }
                foreach (string key in new[] { "link", "sym" })
                {
                    string[] kept = part.GetValues(key).Where(v => !gone.Contains(v)).ToArray();
                    part.RemoveValues(key);
                    foreach (string v in kept) part.AddValue(key, v);
                }
                craft.AddNode(part);
            }
            return gone.Count;
        }
    }
}
