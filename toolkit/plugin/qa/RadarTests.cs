// Does a radar on the runway find an aircraft in the air, and if it can lock: does it lock it and turn to it?
// BDArmory is reached by name, so this builds without it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class RadarTests
    {
        // part = pattern of radars that stand alone; target = path of a craft from KSP's folder (only read)
        // km = how far away it hangs in the air, height = metres above the sea
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            float km = FlightTests.Number(node, "km", 15), height = FlightTests.Number(node, "height", 3000);
            string target = Path.Combine(report.Folder, "target.craft");
            File.Copy(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("target")), target, true);
            Type spawner = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("BDArmory.VesselSpawning.VesselSpawner")).FirstOrDefault(t => t != null);
            MethodInfo spawn = spawner == null ? null : spawner.GetMethod("SpawnVesselFromCraftFile");
            if (spawn == null) throw new Exception("BDArmory can't put a second craft into the air");
            foreach (AvailablePart info in Tests.Matching(node))
            {
                alive();
                Report.Result result = report.Add("finds an aircraft: " + info.name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                string file = Path.Combine(report.Folder, "radar.craft");
                Tests.OnePartCraft(info).Save(file);
                yield return Scenes.Runway(file);
                yield return Watch(FlightGlobals.ActiveVessel, spawn, target, km, height, result, alive);
                yield return FlightTests.Screen(report, result, "radar_" + info.name);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator Watch(Vessel own, MethodInfo spawn, string file, float km, float height, Report.Result result, Action alive)
        {
            PartModule radar = own.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName == "ModuleRadar");
            if (radar == null) { result.Fail("no radar on the craft"); yield break; }
            yield return new WaitForSeconds(5);
            // east of the runway is the sea, so no hill stands between them
            CelestialBody body = own.mainBody;
            double latitude = own.latitude, longitude = own.longitude + km * 1000 / (body.Radius * Math.PI / 180);
            object[] with = { file, new Vector3d(latitude, longitude, height), 270f, 0f, 0f, null, null };
            var aircraft = spawn.Invoke(null, with) as Vessel;
            if (aircraft == null) { result.Fail("test: the aircraft was not made"); yield break; }
            aircraft.Landed = false;
            for (float wait = Time.realtimeSinceStartup; aircraft != null && (!aircraft.loaded || aircraft.packed) && Time.realtimeSinceStartup - wait < 30;) { alive(); yield return null; }
            if (aircraft == null || !aircraft.loaded || aircraft.packed) { result.Fail("test: the aircraft did not come to life"); yield break; }

            radar.GetType().GetMethod("EnableRadar", Type.EmptyTypes).Invoke(radar, null);
            float turnTime = 360 / Mathf.Max(1, (float)Get(radar, "scanRotationSpeed")), limit = Mathf.Min(120, 2 * turnTime + 5), began = Time.time;
            bool found = false;
            while (!found && Time.time - began < limit)
            {
                alive();
                if (!Hold(aircraft, body, latitude, longitude, height)) { result.Fail("test: the aircraft broke up"); yield break; }
                yield return new WaitForFixedUpdate();
                found = Shown(radar).Contains(aircraft);
            }
            Component info = aircraft.GetComponents<MonoBehaviour>().FirstOrDefault(c => c.GetType().Name == "TargetInfo");
            result.Notes.Add(string.Format("aircraft {0:0.0} km away and {1:0} m up, radar cross-section {2} m2", Vector3d.Distance(own.CoM, aircraft.CoM) / 1000,
                aircraft.altitude, info == null ? "unknown" : ((float)Get(info, "radarBaseSignature")).ToString("0.0")));
            if (!found) { result.Fail("did not find the aircraft in " + limit.ToString("0") + " s"); yield break; }
            result.Notes.Add("found it after " + (Time.time - began).ToString("0.0") + " s; a full turn takes " + turnTime.ToString("0.0") + " s");
            if (!(bool)Get(radar, "canLock")) { result.Notes.Add("this radar does not lock"); yield break; }

            object data = Get(radar, "vesselRadarData");
            MethodInfo tryLock = data.GetType().GetMethod("TryLockTarget", new[] { typeof(Vessel), typeof(bool) });
            bool locked = (bool)tryLock.Invoke(data, new object[] { aircraft, false });
            if (!locked) { result.Fail("found it but did not lock it"); yield break; }
            // the slowest turret turns 20 degrees a second
            for (float from = Time.time; Time.time - from < 14;)
            {
                alive();
                if (!Hold(aircraft, body, latitude, longitude, height)) { result.Fail("test: the aircraft broke up"); yield break; }
                yield return new WaitForFixedUpdate();
            }
            if (!(bool)Get(radar, "locked")) result.Fail("lost the lock within 14 s");
            else result.Notes.Add("locked it and held the lock for 14 s");
            Transform aim = radar.part.FindModelTransform("pitchTransform");
            if (aim == null) yield break;
            float off = Vector3.Angle(aim.forward, aircraft.CoM - aim.position);
            result.Notes.Add("the aerials point " + off.ToString("0.0") + " degrees past the aircraft");
            if (off > 5) result.Fail("does not turn to the aircraft: " + off.ToString("0") + " degrees off");
        }

        // Keeps the aircraft where it is, as if it hung on a string. False when it is gone.
        static bool Hold(Vessel aircraft, CelestialBody body, double latitude, double longitude, double height)
        {
            if (aircraft == null || aircraft.state == Vessel.State.DEAD) return false;
            if (aircraft.packed) return true;
            aircraft.IgnoreGForces(5);
            aircraft.SetPosition(body.GetWorldSurfacePosition(latitude, longitude, height));
            aircraft.SetWorldVelocity(Vector3d.zero);
            return true;
        }

        // what stands on the radar's screen
        static List<Vessel> Shown(PartModule radar)
        {
            var seen = new List<Vessel>();
            object data = Get(radar, "vesselRadarData");
            if (data == null || data.Equals(null)) return seen;
            foreach (object target in (IEnumerable)Get(data, "displayedTargets")) seen.Add(Get(target, "vessel") as Vessel);
            return seen;
        }

        static object Get(object from, string name)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            FieldInfo field = from.GetType().GetField(name, any);
            if (field != null) return field.GetValue(from);
            PropertyInfo property = from.GetType().GetProperty(name, any);
            if (property == null) throw new Exception(from.GetType().Name + " has no " + name);
            return property.GetValue(from, null);
        }
    }
}
