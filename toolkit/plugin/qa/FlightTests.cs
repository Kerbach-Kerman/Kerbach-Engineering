// Tests on the runway: does a craft stand still, and does an engine give what its .cfg says.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class FlightTests
    {
        // part = pattern (each part alone), craft = path from KSP's folder (a copy is flown, the file is only read)
        // seconds = how long to watch, tilt = degrees allowed (a tail-dragger sits down on its tail)
        public static IEnumerator Stand(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            float seconds = Number(node, "seconds", 60), tiltAllowed = Number(node, "tilt", 10);
            var crafts = new List<KeyValuePair<string, string>>();
            foreach (AvailablePart info in node.HasValue("part") ? Tests.Matching(node) : new List<AvailablePart>())
            {
                string file = Path.Combine(report.Folder, info.name + ".craft");
                Tests.OnePartCraft(info).Save(file);
                crafts.Add(new KeyValuePair<string, string>(info.name, file));
            }
            foreach (string path in node.GetValues("craft"))
            {
                string from = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path);
                string to = Path.Combine(report.Folder, Path.GetFileName(path));
                File.Copy(from, to, true);
                crafts.Add(new KeyValuePair<string, string>(Path.GetFileNameWithoutExtension(path), to));
            }
            foreach (var craft in crafts)
            {
                alive();
                Report.Result result = report.Add("stands still: " + craft.Key);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                yield return Scenes.Runway(craft.Value);
                yield return Watch(FlightGlobals.ActiveVessel, seconds, tiltAllowed, result, alive);
                yield return Screen(report, result, "stand_" + craft.Key);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator Watch(Vessel vessel, float seconds, float tiltAllowed, Report.Result result, Action alive)
        {
            int parts = vessel.parts.Count;
            vessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            double height = vessel.altitude, highest = height, power, powerMax;
            vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out power, out powerMax);
            Quaternion turn = vessel.transform.rotation;
            Vector3d settled = Vector3d.zero;
            float tilt = 0, fastest = 0, began = Time.time, settleTime = Mathf.Min(10, seconds / 2);
            bool hasSettled = false, radarTried = false;
            var radars = new List<PartModule>();
            foreach (Part p in vessel.parts) foreach (PartModule m in p.Modules) if (m.moduleName == "ModuleRadar") radars.Add(m);

            while (Time.time - began < seconds)
            {
                alive();
                if (vessel == null || vessel.state == Vessel.State.DEAD || vessel.parts.Count == 0)
                {
                    result.Fail("destroyed after " + (Time.time - began).ToString("0.0") + " s");
                    yield break;
                }
                highest = Math.Max(highest, vessel.altitude);
                tilt = Mathf.Max(tilt, Quaternion.Angle(turn, vessel.transform.rotation));
                float age = Time.time - began;
                if (!hasSettled && age > settleTime)
                {
                    hasSettled = true;
                    settled = new Vector3d(vessel.latitude, vessel.longitude, vessel.altitude);
                }
                if (hasSettled) fastest = Mathf.Max(fastest, (float)vessel.srfSpeed);
                if (!radarTried && age > 3)
                {
                    radarTried = true;
                    foreach (PartModule r in radars) Call(r, "EnableRadar");
                }
                yield return new WaitForFixedUpdate();
            }

            double metres = Math.PI / 180 * vessel.mainBody.Radius;
            double north = (vessel.latitude - settled.x) * metres;
            double east = (vessel.longitude - settled.y) * metres * Math.Cos(settled.x * Math.PI / 180);
            double drift = Math.Sqrt(north * north + east * east), jump = highest - height;
            result.Notes.Add(string.Format("rose at most {0:0.00} m, turned at most {1:0.0} degrees, moved {2:0.00} m and at most {3:0.00} m/s after settling",
                jump, tilt, drift, fastest));
            if (jump > 0.5) result.Fail("jumped " + jump.ToString("0.00") + " m");
            if (tilt > tiltAllowed) result.Fail("tilted " + tilt.ToString("0") + " degrees");
            if (drift > 0.5) result.Fail("moved " + drift.ToString("0.00") + " m after settling");
            if (vessel.parts.Count < parts) result.Fail("lost " + (parts - vessel.parts.Count) + " parts");
            double after, max;
            vessel.GetConnectedResourceTotals(PartResourceLibrary.ElectricityHashcode, out after, out max);
            if (powerMax > 0)
            {
                result.Notes.Add(string.Format("electric charge {0:0.0} at the start, {1:0.0} at the end, of {2:0.0}", power, after, max));
                if (radars.Count > 0 && after < power - 0.05 * powerMax) result.Fail("loses power");
            }
            foreach (PartModule r in radars)
            {
                FieldInfo on = r.GetType().GetField("radarEnabled");
                if (on != null && !(bool)on.GetValue(r)) result.Fail("the radar did not stay on");
                else if (on != null) result.Notes.Add("the radar is on");
            }
        }

        // part = pattern. Each engine alone, held in place, all its propellants kept full, run at full throttle in every mode.
        public static IEnumerator Engines(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            float limit = Number(node, "seconds", 40);
            List<AvailablePart> engines = Tests.Matching(node).Where(p => p.partPrefab.FindModuleImplementing<ModuleEngines>() != null).ToList();
            if (engines.Count == 0) throw new Exception("no engine matches");
            summary.Notes.Add(engines.Count + " engines");
            foreach (AvailablePart info in engines)
            {
                alive();
                Report.Result result = report.Add("runs: " + info.name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                string file = Path.Combine(report.Folder, "engine.craft");
                Tests.OnePartCraft(info).Save(file);
                yield return Scenes.Runway(file);
                Part part = FlightGlobals.ActiveVessel.rootPart;
                part.rb.constraints = RigidbodyConstraints.FreezeAll;

                List<ModuleEngines> modes = part.FindModulesImplementing<ModuleEngines>();
                var switcher = part.FindModuleImplementing<MultiModeEngine>();
                foreach (string fuel in modes.SelectMany(m => m.propellants).Select(p => p.name).Distinct())
                    if (!part.Resources.Contains(fuel))
                    {
                        var tank = new ConfigNode("RESOURCE");
                        tank.AddValue("name", fuel);
                        tank.AddValue("amount", 1000);
                        tank.AddValue("maxAmount", 1000);
                        part.AddResource(tank);
                    }
                for (int i = 0; i < modes.Count; i++)
                {
                    if (i > 0)
                    {
                        if (switcher == null) break;
                        switcher.ModeEvent();
                        yield return new WaitForFixedUpdate();
                    }
                    ModuleEngines engine = switcher == null ? modes[0] : modes.First(m => m.engineID ==
                        (switcher.runningPrimary ? switcher.primaryEngineID : switcher.secondaryEngineID));
                    yield return RunEngine(part, engine, limit, result, alive);
                    if (part == null) break;
                }
                yield return Screen(report, result, "engine_" + info.name);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator RunEngine(Part part, ModuleEngines engine, float limit, Report.Result result, Action alive)
        {
            engine.independentThrottle = true;
            engine.independentThrottlePercentage = 100;
            if (!engine.EngineIgnited) engine.Activate();
            float began = Time.time, last = -1, steadySince = Time.time;
            while (Time.time - began < limit)
            {
                alive();
                if (part == null || part.State == PartStates.DEAD) { result.Fail(engine.engineID + ": the engine exploded"); yield break; }
                foreach (Propellant p in engine.propellants)
                {
                    PartResource tank = part.Resources.Get(p.id);
                    if (tank != null) tank.amount = tank.maxAmount;
                }
                if (Mathf.Abs(engine.finalThrust - last) > 0.0005f * engine.maxThrust) steadySince = Time.time;
                last = engine.finalThrust;
                if (Time.time - began > 5 && Time.time - steadySince > 2) break;
                yield return new WaitForFixedUpdate();
            }
            // what the .cfg promises here: full thrust, changed by the curves for air density and for standing still
            float flow = 1, air = (float)(part.atmDensity / 1.225);
            if (engine.atmChangeFlow) flow = engine.useAtmCurve ? engine.atmCurve.Evaluate(air) : air;
            if (engine.useVelCurve) flow *= engine.velCurve.Evaluate((float)part.machNumber);
            float isp = engine.atmosphereCurve.Evaluate((float)(part.staticPressureAtm));
            float promised = engine.maxThrust * flow * isp / engine.atmosphereCurve.Evaluate(0);
            string name = engine.engineID + ": ";
            result.Notes.Add(name + string.Format("{0:0.00} kN of {1:0.00} promised standing still (maxThrust {2:0.00}), {3:0} kg of propellant an hour, steady after {4:0.0} s",
                engine.finalThrust, promised, engine.maxThrust, engine.requestedMassFlow * 3600000, steadySince - began));
            if (!engine.EngineIgnited) result.Fail(name + "did not start");
            else if (engine.flameout) result.Fail(name + "flamed out: " + engine.statusL2);
            else if (Mathf.Abs(engine.finalThrust - promised) > 0.05f * promised)
                result.Fail(name + string.Format("gives {0:0.00} kN instead of {1:0.00}", engine.finalThrust, promised));
        }

        static IEnumerator Screen(Report report, Report.Result result, string name)
        {
            yield return new WaitForEndOfFrame();
            foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
            Photo.Screen(Path.Combine(report.Folder, name + ".jpg"));
            result.Pictures.Add(name + ".jpg");
        }

        static void Call(PartModule module, string method)
        {
            MethodInfo m = module.GetType().GetMethod(method, Type.EmptyTypes);
            if (m != null) m.Invoke(module, null);
        }

        static float Number(ConfigNode node, string name, float otherwise)
        {
            float value;
            return float.TryParse(node.GetValue(name), out value) ? value : otherwise;
        }
    }
}
