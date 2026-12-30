// Things that stand on the ground while the player flies far away: are they still there, where they stood, after a quicksave and quickloads?
// KSP puts a landed craft back by its origin; a part whose origin lies at its feet can end up below the ground and is lost.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class QuickloadTests
    {
        class Spot { public Guid Id; public string Name; public double Latitude, Longitude, Height; }

        // part (several) = each stands alone on the grass south of the runway; target = craft from KSP's folder that is flown (only read); km = how far away
        // times = quickloads one after the other. At the end the view goes back to the first part and everything is counted again.
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            float km = FlightTests.Number(node, "km", 7), height = FlightTests.Number(node, "height", 1500);
            int times = (int)FlightTests.Number(node, "times", 2);
            string target = Path.Combine(report.Folder, "target.craft");
            File.Copy(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("target")), target, true);
            List<AvailablePart> infos = node.GetValues("part").Select(Named).ToList();
            ConfigNode craft = Tests.OnePartCraft(infos[0]);
            for (int i = 1; i < infos.Count; i++) Tests.Hang(craft, infos[i], new Vector3(0, 0, 20 * i), Quaternion.identity, null, null);
            string file = Path.Combine(report.Folder, "standing.craft");
            craft.Save(file);
            yield return Scenes.Runway(file);

            // each a vessel of its own, set down on the grass
            Vessel first = FlightGlobals.ActiveVessel;
            CelestialBody body = first.mainBody;
            double metre = 1 / (body.Radius * Math.PI / 180), south = first.latitude - 250 * metre, west = first.longitude + 200 * metre;
            List<Part> parts = infos.Select(n => first.parts.FirstOrDefault(p => p.partInfo == n)).ToList();
            if (parts.Contains(null)) { result.Fail("test: " + parts.Count(p => p == null) + " parts were lost on the runway"); yield break; }
            foreach (Part p in parts.Skip(1)) if (p.parent != null) p.decouple(0);
            yield return new WaitForSeconds(1);
            for (int i = 0; i < parts.Count; i++)
            {
                alive();
                if (parts[i] == null) { result.Fail("test: " + infos[i].name + " was lost when the parts were separated"); continue; }
                SetDown(parts[i], body, south, west + 40 * i * metre);
                yield return new WaitForFixedUpdate();
            }
            for (float t = Time.time; Time.time - t < 12;) { alive(); yield return null; }
            var spots = new List<Spot>();
            for (int i = 0; i < parts.Count; i++)
            {
                if (parts[i] == null || parts[i].State == PartStates.DEAD) { result.Fail(infos[i].name + " did not survive being set down on the grass"); continue; }
                Vessel v = parts[i].vessel;
                v.vesselName = infos[i].name;
                spots.Add(new Spot { Id = v.id, Name = infos[i].name, Latitude = v.latitude, Longitude = v.longitude, Height = v.altitude });
                if (!v.LandedOrSplashed) result.Notes.Add(infos[i].name + " does not count as landed");
            }
            if (spots.Count == 0) yield break;

            MethodInfo spawn = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("BDArmory.VesselSpawning.VesselSpawner")).First(t => t != null).GetMethod("SpawnVesselFromCraftFile");
            double latitude = south, longitude = west + km * 1000 * metre;
            var aircraft = spawn.Invoke(null, new object[] { target, new Vector3d(latitude, longitude, height), 0f, 0f, 0f, null, null }) as Vessel;
            if (aircraft == null) { result.Fail("test: the aircraft was not made"); yield break; }
            aircraft.Landed = false;
            for (float wait = Time.realtimeSinceStartup; aircraft != null && (!aircraft.loaded || aircraft.packed) && Time.realtimeSinceStartup - wait < 30;) { alive(); yield return null; }
            if (aircraft == null || aircraft.packed) { result.Fail("test: the aircraft did not come to life"); yield break; }
            FlightGlobals.ForceSetActiveVessel(aircraft);
            float from = Time.time;
            while (Time.time - from < 5) { alive(); SamTests.Carry(aircraft, body, latitude, longitude, height); yield return new WaitForFixedUpdate(); }

            Guid flying = aircraft.id;
            var crashes = new List<string>();
            Application.LogCallback hear = (text, stack, type) => { if (text.IndexOf("crashed through terrain", StringComparison.OrdinalIgnoreCase) >= 0) crashes.Add(text); };
            Application.logMessageReceived += hear;
            try
            {
                GamePersistence.SaveGame("kerbachqa_quicksave", HighLogic.SaveFolder, SaveMode.OVERWRITE);
                for (int turn = 1; turn <= times; turn++)
                {
                    string when = "quickload " + turn;
                    alive();
                    Vessel old = FlightGlobals.ActiveVessel;
                    Game game = GamePersistence.LoadGame("kerbachqa_quicksave", HighLogic.SaveFolder, true, false);
                    if (game == null || game.flightState == null) { result.Fail("test: the quicksave can't be read"); yield break; }
                    HighLogic.CurrentGame = game;
                    GamePersistence.UpdateScenarioModules(game);
                    GamePersistence.SaveGame(game, "persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
                    FlightDriver.StartAndFocusVessel(game, game.flightState.activeVesselIdx);
                    for (float wait = Time.realtimeSinceStartup; ; )
                    {
                        yield return null;
                        alive();
                        Vessel now = FlightGlobals.fetch == null ? null : FlightGlobals.ActiveVessel;
                        if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && now != null && now != old && !now.packed) break;
                        if (Time.realtimeSinceStartup - wait > 90) { result.Fail("test: " + when + " did not come back to flight in 90 s"); yield break; }
                    }
                    body = FlightGlobals.ActiveVessel.mainBody;
                    aircraft = FlightGlobals.Vessels.FirstOrDefault(v => v != null && v.id == flying);
                    if (aircraft == null) { result.Fail("test: " + when + ": the aircraft is gone"); yield break; }
                    // Physics Range Extender lifts everything that stands, looks at one after the other and lowers them at 0.4 m/s, then gives the view back.
                    float calm = 0, highest = 0, began = Time.time;
                    while (calm < 10 && Time.time - began < 150)
                    {
                        alive();
                        if (!aircraft.packed) SamTests.Carry(aircraft, body, latitude, longitude, height);
                        foreach (Spot s in spots) { Vessel v = Find(s); if (v != null) highest = Mathf.Max(highest, (float)(v.altitude - s.Height)); }
                        calm = Waiting() == 0 && FlightGlobals.ActiveVessel == aircraft ? calm + Time.fixedDeltaTime : 0;
                        yield return new WaitForFixedUpdate();
                    }
                    result.Notes.Add(string.Format("{0}: Physics Range Extender was done after {1:0} s, it lifted them up to {2:0.0} m; {3} still waiting", when, Time.time - began - calm, highest, Waiting()));
                    if (FlightGlobals.ActiveVessel != aircraft) result.Fail(when + ": the view did not come back to the aircraft but stays with " + FlightGlobals.ActiveVessel.vesselName);
                    Look(spots, body, when, result);
                }

                Vessel back = spots.Select(s => Find(s)).FirstOrDefault(v => v != null && v.loaded);
                if (back == null) { result.Notes.Add("nothing that stands is loaded at " + km + " km, so the view was not taken back to it"); yield break; }
                FlightGlobals.ForceSetActiveVessel(back);
                for (from = Time.time; Time.time - from < 10;) { alive(); yield return null; }
                Look(spots, body, "back beside them", result);
                IEnumerator shot = FlightTests.Screen(report, result, "quickload_standing");
                while (shot.MoveNext()) yield return shot.Current;
            }
            finally
            {
                Application.logMessageReceived -= hear;
                if (crashes.Count > 0) result.Notes.Add("KSP.log: " + string.Join("; ", crashes.Distinct().Take(12).ToArray()));
            }
        }

        // How many standing vessels Physics Range Extender still holds; 0 without it.
        static int Waiting()
        {
            Type type = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("PhysicsRangeExtender.TerrainExtender")).FirstOrDefault(t => t != null);
            var list = type == null ? null : type.GetProperty("VesselsLandedToLoad").GetValue(null, null) as ICollection;
            return list == null ? 0 : list.Count;
        }

        static Vessel Find(Spot spot) { return FlightGlobals.Vessels.FirstOrDefault(v => v != null && v.id == spot.Id && v.state != Vessel.State.DEAD); }

        static void Look(List<Spot> spots, CelestialBody body, string when, Report.Result result)
        {
            var moved = new List<string>();
            int loaded = 0;
            foreach (Spot s in spots)
            {
                Vessel v = Find(s);
                if (v == null) { result.Fail(when + ": " + s.Name + " is gone"); continue; }
                if (v.loaded && !v.packed) loaded++;
                Vector3d gap = body.GetWorldSurfacePosition(v.latitude, v.longitude, v.altitude) - body.GetWorldSurfacePosition(s.Latitude, s.Longitude, s.Height);
                moved.Add(string.Format("{0} {1:0.00} m", s.Name.Replace("kerbach", ""), gap.magnitude));
                if (gap.magnitude > .5) result.Fail(string.Format("{0}: {1} moved {2:0.0} m ({3:0.0} m in height)", when, s.Name, gap.magnitude, v.altitude - s.Height));
            }
            result.Notes.Add(when + ": moved " + string.Join(", ", moved.ToArray()) + "; " + loaded + " of " + spots.Count + " alive in physics");
        }

        // Upright on the ground at a place some hundred metres away.
        static void SetDown(Part part, CelestialBody body, double latitude, double longitude)
        {
            Vessel v = part.vessel;
            foreach (CollisionEnhancer g in part.GetComponents<CollisionEnhancer>()) g.framesToSkip = 10;
            AttachNode sole = part.FindAttachNode("bottom");
            double ground = body.TerrainAltitude(latitude, longitude, true), feet = sole == null ? 1 : -sole.position.y;
            Vector3 up = body.GetSurfaceNVector(latitude, longitude);
            v.IgnoreGForces(20);
            v.SetRotation(Quaternion.FromToRotation(v.vesselTransform.up, up) * v.vesselTransform.rotation);
            Vector3d root = part.transform.position, at = v.vesselTransform.position;
            // what is really there to stand on: the space centre's lawn may lie above the planet's own ground
            Vector3d place = body.GetWorldSurfacePosition(latitude, longitude, ground);
            RaycastHit hit;
            if (Physics.Raycast((Vector3)place + up * 200, -up, out hit, 400, 1 << 15)) place = hit.point;
            v.SetPosition(place + (Vector3d)up * (feet + .2) + (at - root));
            v.SetWorldVelocity(Vector3d.zero);
            foreach (Part p in v.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }

        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no loaded part is called " + name);
            return info;
        }
    }
}
