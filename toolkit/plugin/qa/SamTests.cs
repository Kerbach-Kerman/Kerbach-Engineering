// Radar-guided missiles from their stands: does the stand link to its radar, does the missile stand right, leave clean and find an aircraft in flight?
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
    public static class SamTests
    {
        const float Apart = 14, Speed = 110;                // metres between stand and radar; m/s of the aircraft

        // launch = stand | missile | radar | the missile's nose in degrees above level (several); target = path of a craft from KSP's folder (only read)
        // km = how far away the aircraft is at the launch, height = its metres above the sea; it is carried level to the north
        // Stand and radar are launched as one craft and then parted, so that the radar is a vessel of its own as in play.
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            float km = FlightTests.Number(node, "km", 9), height = FlightTests.Number(node, "height", 3000);
            string target = Path.Combine(report.Folder, "target.craft");
            File.Copy(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("target")), target, true);
            MethodInfo spawn = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("BDArmory.VesselSpawning.VesselSpawner")).First(t => t != null).GetMethod("SpawnVesselFromCraftFile");
            foreach (string line in node.GetValues("launch"))
            {
                string[] words = line.Split('|').Select(w => w.Trim()).ToArray();
                alive();
                Report.Result result = report.Add("launch: " + words[1]);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                AvailablePart stand = Named(words[0]), radar = Named(words[2]);
                ConfigNode craft = Tests.OnePartCraft(stand);
                Tests.Hang(craft, radar, new Vector3(Apart, 0, 0), Quaternion.identity, null, null);
                string file = Path.Combine(report.Folder, "launch.craft");
                craft.Save(file);
                yield return Scenes.Runway(file);
                yield return One(FlightGlobals.ActiveVessel, radar, Named(words[1]), float.Parse(words[3], System.Globalization.CultureInfo.InvariantCulture), spawn, target, km, height, report, result, alive);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator One(Vessel own, AvailablePart radarPart, AvailablePart missile, float rise, MethodInfo spawn, string file, float km, float height, Report report, Report.Result result, Action alive)
        {
            yield return new WaitForSeconds(3);
            Part stand = own.rootPart, set = own.parts.FirstOrDefault(p => p.partInfo == radarPart);
            if (set == null) { result.Fail("test: the radar is not on the craft"); yield break; }
            set.decouple(0);
            yield return new WaitForSeconds(3);
            if (set.vessel == own) { result.Fail("test: the radar did not part from the stand"); yield break; }
            if (FlightGlobals.ActiveVessel != own) { FlightGlobals.ForceSetActiveVessel(own); yield return new WaitForSeconds(2); }
            PartModule radar = Reach.Module(set, "ModuleRadar"), link = Reach.Module(stand, "ModuleRadar"), manager = Reach.Module(stand, "MissileFire");
            if (radar == null || link == null || manager == null) { result.Fail("no " + (radar == null ? "radar" : link == null ? "data link" : "weapon manager")); yield break; }

            // the missile that stands on the stand before the launch
            Vector3 up = own.upAxis;
            Transform rail = stand.FindModelTransform("launchPoints");
            if (rail == null) result.Fail("no launchPoints on the stand");
            else foreach (Transform one in rail)
            {
                float nose = 90 - Vector3.Angle(one.forward, up);
                result.Notes.Add("the rail points " + nose.ToString("0.0") + " degrees above level");
                if (Mathf.Abs(nose - rise) > 2) result.Fail("the rail points " + nose.ToString("0.0") + " degrees above level instead of " + rise);
                List<Renderer> shown = one.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r is MeshRenderer).ToList();
                if (shown.Count == 0) { result.Fail("no missile is shown on the stand"); continue; }
                // from the stand's own feet (its bottom node; the part's origin lies 1 m above them), by the corners of every mesh
                AttachNode sole = stand.FindAttachNode("bottom");
                float feet = sole == null ? 0 : sole.position.y;
                float low = float.MaxValue, high = float.MinValue;
                foreach (MeshFilter f in shown.Select(r => r.GetComponent<MeshFilter>()).Where(f => f != null && f.sharedMesh != null))
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 corner = f.sharedMesh.bounds.center + Vector3.Scale(f.sharedMesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                        float at = Vector3.Dot(f.transform.TransformPoint(corner) - stand.transform.position, stand.transform.up) - feet;
                        low = Mathf.Min(low, at); high = Mathf.Max(high, at);
                    }
                result.Notes.Add(string.Format("the missile shown reaches from {0:0.00} to {1:0.00} m above the stand's foot", low, high));
            }
            yield return new WaitForEndOfFrame();
            string name = "launch_" + missile.name;
            Photo.Views(new List<Part> { stand }, Path.Combine(report.Folder, name + "_stand.jpg"), new List<Photo.View> { new Photo.View { From = new Vector3(1, .2f, 0) }, new Photo.View { From = new Vector3(0, .2f, 1) }, new Photo.View { From = new Vector3(-.7f, .5f, -.7f) } });
            result.Pictures.Add(name + "_stand.jpg");

            // the aircraft east of the runway, over the sea
            CelestialBody body = own.mainBody;
            double latitude = own.latitude, longitude = own.longitude + km * 1000 / (body.Radius * Math.PI / 180);
            var aircraft = spawn.Invoke(null, new object[] { file, new Vector3d(latitude, longitude, height), 0f, 0f, 0f, null, null }) as Vessel;
            if (aircraft == null) { result.Fail("test: the aircraft was not made"); yield break; }
            aircraft.Landed = false;
            for (float wait = Time.realtimeSinceStartup; aircraft != null && (!aircraft.loaded || aircraft.packed) && Time.realtimeSinceStartup - wait < 30;) { alive(); yield return null; }
            if (aircraft == null || !aircraft.loaded || aircraft.packed) { result.Fail("test: the aircraft did not come to life"); yield break; }
            if (FlightGlobals.ActiveVessel != own) { FlightGlobals.ForceSetActiveVessel(own); yield return new WaitForFixedUpdate(); }
            PartModule enemy = aircraft.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName == "MissileFire");
            if (enemy != null) Reach.Call(enemy, "SetTeamByName", "B");
            int whole = aircraft.parts.Count;
            float health = 0;
            stale = staleUp = 0;
            float from = Time.time;
            double metre = 1 / (body.Radius * Math.PI / 180);
            Func<bool> carry = () => Carry(aircraft, body, latitude - 1500 * metre + (Time.time - from) * Speed * metre, longitude, height);

            Reach.Call(radar, "EnableRadar");
            Reach.Call(link, "EnableRadar");
            for (int i = 0; i < 50; i++) { carry(); yield return new WaitForFixedUpdate(); }
            object mine = Reach.Get(link, "vesselRadarData"), theirs = Reach.Get(radar, "vesselRadarData");
            if (mine == null || theirs == null) { result.Fail(mine == null ? "the stand's data link does not switch on" : "the radar does not switch on"); yield break; }
            Reach.Call(mine, "RefreshAvailableLinks");
            object team = Reach.Get(manager, "Team"), other = Reach.Get(Reach.Module(set, "MissileFire"), "Team");
            result.Notes.Add("teams: stand " + team + ", radar " + other + "; BDArmory offers " + Offered(mine) + " link(s) to the stand");
            if (Offered(mine) == 0) result.Fail("BDArmory does not offer the radar to the stand");
            Reach.Call(mine, "LinkVRD", theirs);

            MethodInfo seek = theirs.GetType().GetMethod("TryLockTarget", new[] { typeof(Vessel), typeof(bool) });
            bool locked = false;
            for (float t = Time.time; !locked && Time.time - t < 45;)
            {
                alive();
                if (!carry()) { result.Fail("test: the aircraft broke up"); yield break; }
                yield return new WaitForFixedUpdate();
                if (Shows(theirs, aircraft)) locked = (bool)seek.Invoke(theirs, new object[] { aircraft, false });
            }
            if (!locked) { result.Fail("the radar did not lock the aircraft in 45 s"); yield break; }
            for (int i = 0; i < 150; i++) { carry(); yield return new WaitForFixedUpdate(); }
            result.Notes.Add(string.Format("locked {0:0.0} km away, {1:0} m up; the stand sees {2} locked target(s)", Vector3.Distance(own.CoM, aircraft.CoM) / 1000, aircraft.altitude, Reach.Get(mine, "numLockedTargets")));
            if ((int)Reach.Get(mine, "numLockedTargets") == 0) { result.Fail("the stand does not get the locked target from the radar"); yield break; }

            if (!BayTests.Choose(manager, "Missile")) { result.Fail("BDArmory does not list the missile"); yield break; }
            for (int i = 0; i < 5; i++) { carry(); yield return new WaitForFixedUpdate(); }
            Vector3 stood = stand.transform.position - set.transform.position;
            float fired = Time.time;
            Reach.Call(manager, "FireMissile");
            Part gone = null;
            while (gone == null && Time.time - fired < 5)
            {
                carry(); yield return new WaitForFixedUpdate();
                gone = FlightGlobals.VesselsLoaded.Where(v => v != own).SelectMany(v => v.parts).FirstOrDefault(p => p.partInfo == missile);
            }
            if (gone == null) { result.Fail("no missile left the stand within 5 s"); yield break; }
            PartModule launcher = Reach.Module(gone, "MissileLauncher");
            Func<Vector3> nosed = () => (Vector3)Reach.Call(launcher, "GetForwardTransform");
            float start = Time.time, fastest = 0, nearest = float.MaxValue, highest = 0, next = 0, slant = 90 - Vector3.Angle(nosed(), up), lean = 0;
            result.Notes.Add("the missile starts " + slant.ToString("0.0") + " degrees above level");
            if (Mathf.Abs(slant - rise) > 3) result.Fail("the missile starts " + slant.ToString("0.0") + " degrees above level instead of " + rise);
            Transform booster = gone.FindModelTransform("Booster");
            bool touched = false, lost = false, dropped = false;
            float skin = float.MaxValue;
            string passing = "";
            health = Health(aircraft);
            float close = float.MaxValue, behind = 0, droppedAt = 0;
            var way = new List<string>();
            var pictures = new Queue<float>(new[] { .8f, 3f, 6f });
            Vector3 gap = gone.transform.position - aircraft.CoM;
            while (gone != null && gone.State != PartStates.DEAD && Time.time - start < 150)
            {
                alive();
                float since = Time.time - start;
                bool there = carry();
                Vector3 now = there ? gone.transform.position - aircraft.CoM : gap;
                // the closest point on the way between two steps
                Vector3 step = now - gap;
                float share = step.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(-Vector3.Dot(gap, step) / step.sqrMagnitude);
                Vector3 at = gap + step * share;
                nearest = Mathf.Min(nearest, at.magnitude);
                if (there && at.magnitude < 100)
                {
                    float part = Nearest(aircraft, aircraft.CoM + at);
                    if (part < skin)
                    {
                        skin = part;
                        Vector3 along = aircraft.srf_velocity.normalized, top = aircraft.upAxis;
                        passing = string.Format("{0:0} m ahead, {1:0} m above, {2:0} m to the right of the aircraft's centre, flying {3:0} degrees across its way (0 = same way)",
                            Vector3.Dot(at, along), Vector3.Dot(at, top), Vector3.Dot(at, Vector3.Cross(top, along)), Vector3.Angle(gone.vessel.srf_velocity, along));
                    }
                }
                gap = now;
                float speed = (float)gone.vessel.srfSpeed, high = (float)gone.vessel.altitude;
                fastest = Mathf.Max(fastest, speed); highest = Mathf.Max(highest, high);
                if (since < 3 && gone.currentCollisions.Count > 0) touched = true;
                if (since < 1.5f) lean = Mathf.Max(lean, Vector3.Angle(nosed(), up));
                if (!lost && since > 6 && there && !(bool)Reach.Get(launcher, "TargetAcquired")) { lost = true; result.Fail("the missile lost its target " + since.ToString("0") + " s after the launch"); }
                if (booster != null && !booster.IsChildOf(gone.transform))
                {
                    if (!dropped) { dropped = true; droppedAt = since; }
                    Vector3 off = booster.position - gone.transform.position;
                    behind = -Vector3.Dot(off, nosed());
                    if (since - droppedAt > .3f) close = Mathf.Min(close, off.magnitude);
                }
                if (since >= next) { way.Add(string.Format("{0:0} s: {1:0} m/s, {2:0} m up, {3:0} m to go", since, speed, high, gap.magnitude)); next += since < 9.9f ? 2 : 5; }
                if (pictures.Count > 0 && since > pictures.Peek())
                {
                    string shot = name + "_" + pictures.Dequeue().ToString("0") + "s.jpg";
                    int flames = gone.GetComponentsInChildren<KSPParticleEmitter>().Count(e => e.emit);
                    result.Notes.Add(since.ToString("0.0") + " s after the start: " + flames + " flames and smokes burn");
                    if (flames == 0) result.Fail("no flame " + since.ToString("0.0") + " s after the start");
                    yield return new WaitForEndOfFrame();
                    if (gone == null) break;
                    Photo.Views(new List<Part> { gone }, Path.Combine(report.Folder, shot), new List<Photo.View> { new Photo.View { From = new Vector3(1, 0, .3f), At = Vector3.zero, Distance = 9 }, new Photo.View { From = new Vector3(.3f, 0, 1), At = Vector3.zero, Distance = 9 } });
                    result.Pictures.Add(shot);
                }
                yield return new WaitForFixedUpdate();
            }
            float flown = Time.time - start;
            for (int i = 0; i < 100; i++) { carry(); yield return new WaitForFixedUpdate(); }
            result.Notes.Add("the flight: " + string.Join("; ", way.ToArray()));
            result.Notes.Add(string.Format("flew {0:0.0} s, fastest {1:0} m/s, highest {2:0} m, passed the aircraft at {3:0} m; the aircraft has {4} of {5} parts left", flown, fastest, highest, nearest, aircraft == null || aircraft.state == Vessel.State.DEAD ? 0 : aircraft.parts.Count, whole));
            float left = Health(aircraft);
            result.Notes.Add(string.Format("nearest to a part of the aircraft (its collider's box): {0:0.0} m; there it was {1}; the aircraft flew north, the stand is west of it", skin, passing));
            result.Notes.Add(string.Format("KSP reported up to {0:0.0} m/s2 of acceleration for the carried aircraft ({1:0.0} upward); the test sets it to nothing, because BDArmory aims with it", stale, staleUp));
            result.Notes.Add(string.Format("BDArmory's hit points of the aircraft: {0:0} before, {1:0} after", health, left));
            if (aircraft != null && aircraft.state != Vessel.State.DEAD && aircraft.parts.Count >= whole) result.Fail("the aircraft kept all its parts");
            if (booster != null || dropped) result.Notes.Add(dropped ? string.Format("the booster fell off after {0:0.0} s and was then {1:0.0} m behind at the last look, never nearer than {2:0.0} m", droppedAt, behind, close) : "the booster stayed on");
            if (missile.name.EndsWith("lark") && !dropped) result.Fail("the booster did not fall off");
            if (touched) result.Fail("the missile touched something in its first 3 s");
            float moved = own == null || set == null ? 0 : (stand.transform.position - set.transform.position - stood).magnitude;
            if (moved > .1f) result.Fail("the start pushed the stand by " + moved.ToString("0.00") + " m");
            if (gone != null && gone.State != PartStates.DEAD) result.Fail("the missile still flew after 150 s");
            if (nearest > 60) result.Fail("the missile passed the aircraft at " + nearest.ToString("0") + " m");
        }

        static float Health(Vessel craft)
        {
            if (craft == null || craft.state == Vessel.State.DEAD) return 0;
            return craft.parts.Select(p => Reach.Module(p, "HitpointTracker")).Where(m => m != null).Sum(m => Convert.ToSingle(Reach.Get(m, "Hitpoints")));
        }

        static float Nearest(Vessel craft, Vector3 point)
        {
            return craft.parts.SelectMany(p => p.FindModelComponents<Collider>()).Where(c => c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy)
                .Select(c => (c.ClosestPointOnBounds(point) - point).magnitude).DefaultIfEmpty(float.MaxValue).Min();
        }

        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no loaded part is called " + name);
            return info;
        }

        // Level to the north at one speed. False when the aircraft is gone.
        static float stale, staleUp;
        static bool Carry(Vessel aircraft, CelestialBody body, double latitude, double longitude, double height)
        {
            if (aircraft == null || aircraft.state == Vessel.State.DEAD) return false;
            if (aircraft.packed) return true;
            aircraft.IgnoreGForces(5);
            // while it ignores g-forces KSP keeps the last acceleration, that of the fall after it was made, and BDArmory would aim below the aircraft
            float pull = (float)aircraft.acceleration.magnitude;
            if (pull > stale) { stale = pull; staleUp = Vector3.Dot(aircraft.acceleration, aircraft.upAxis); }
            aircraft.acceleration = aircraft.acceleration_immediate = Vector3d.zero;
            aircraft.SetPosition(body.GetWorldSurfacePosition(latitude, longitude, height));
            Vector3 up = aircraft.upAxis;
            aircraft.SetWorldVelocity(Vector3.ProjectOnPlane(body.transform.up, up).normalized * Speed);
            foreach (Part p in aircraft.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
            return true;
        }

        static bool Shows(object data, Vessel wanted)
        {
            foreach (object target in (IEnumerable)Reach.Get(data, "displayedTargets")) if ((Vessel)Reach.Get(target, "vessel") == wanted) return true;
            return false;
        }

        static int Offered(object data) { return ((ICollection)Reach.Get(data, "availableExternalVRDs")).Count; }
    }
}
