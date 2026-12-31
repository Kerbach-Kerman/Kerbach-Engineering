// The two trials for the tank designer (../tanktest): does BDArmory take the armor of the side that was hit, and do our own tracks drive?
// BDArmory and the trial's plugin are reached by name, so this builds without them.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KerbachQA
{
    public static class TankTests
    {
        static readonly string[] Sides = { "front", "rear", "right", "left", "top", "bottom" };
        static readonly Vector3[] Out = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.back, Vector3.forward };
        static readonly Quaternion Level = Quaternion.AngleAxis(90, Vector3.right);          // nose along the runway, roof up
        static readonly Quaternion OnRoof = Quaternion.FromToRotation(Vector3.up, Vector3.back);

        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (info == null) throw new Exception("no part " + name);
            return info;
        }

        // A plain hull with a gun on it stands on the runway; the armor box, parted from it, hangs km metres ahead and turns another side to the gun for each shot.
        // on = hull, gun = tank gun, target = armor box, metres = distance
        // shot = side | degrees the side is turned away | place of the shell on the gun's ammo slider | on, or off for BDArmory without our change
        // Passes if the thickness that BDArmory writes in its log is that of the side (off: the mean of all), through its slope, and only plates that were hit wear down.
        public static IEnumerator Armor(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            float metres = FlightTests.Number(node, "metres", 50);
            AvailablePart target = Named(node.GetValue("target"));
            ConfigNode craft = Tests.OnePartCraft(Named(node.GetValue("on")), Level);
            Tests.Hang(craft, Named(node.GetValue("gun")), new Vector3(0, 0, -.5f), Quaternion.LookRotation(Vector3.down, Vector3.back), null, null);
            Tests.Hang(craft, Named("missileController"), new Vector3(0, -2, -.52f), OnRoof, null, null);
            Tests.Hang(craft, target, new Vector3(0, 9, 0), Quaternion.identity, null, null);
            string file = Path.Combine(report.Folder, "armor.craft");
            craft.Save(file);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file);
            Vessel own = FlightGlobals.ActiveVessel;
            foreach (Part p in own.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);
            Part box = own.parts.FirstOrDefault(p => p.partInfo == target);
            PartModule gun = own.parts.Select(p => Reach.Module(p, "ModuleWeapon")).FirstOrDefault(m => m != null);
            if (box == null || gun == null) { result.Fail("test: box or gun is missing"); yield break; }
            PartModule armor = Reach.Module(box, "KerbachTestFaceArmor"), tracker = Reach.Module(box, "HitpointTracker");
            if (armor == null || tracker == null) { result.Fail("the box has no " + (armor == null ? "KerbachTestFaceArmor" : "HitpointTracker")); yield break; }
            if ((bool)Reach.Get(tracker, "ArmorPanel")) { result.Fail("BDArmory takes the box for a plain armor panel (its name holds \"armor\"), so hits cost it no hit points"); yield break; }
            box.decouple(0);
            yield return new WaitForSeconds(2);
            if (box.vessel == own) { result.Fail("test: the box did not part from the hull"); yield break; }
            if (FlightGlobals.ActiveVessel != own) { FlightGlobals.ForceSetActiveVessel(own); yield return new WaitForSeconds(2); }
            box.rb.constraints = RigidbodyConstraints.FreezeAll;
            result.Notes.Add(string.Format("box: armor type {0}, {1:0} hit points, {2:0.00} t", Reach.Get(tracker, "SelectedArmorType"), Reach.Get(tracker, "Hitpoints"), box.vessel.GetTotalMass()));

            Type settings = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("BDArmory.Settings.BDArmorySettings")).First(t => t != null);
            bool wroteArmor = (bool)Reach.Static(settings, "DEBUG_ARMOR"), wroteGuns = (bool)Reach.Static(settings, "DEBUG_WEAPONS");
            var lines = new List<string>();
            Application.LogCallback listen = (text, trace, type) => { if (lines.Count < 5000) lines.Add(text); };
            Application.logMessageReceived += listen;
            Tests.Afterwards += () =>
            {
                Application.logMessageReceived -= listen;
                settings.GetField("DEBUG_ARMOR").SetValue(null, wroteArmor); settings.GetField("DEBUG_WEAPONS").SetValue(null, wroteGuns);
            };
            settings.GetField("DEBUG_ARMOR").SetValue(null, true); settings.GetField("DEBUG_WEAPONS").SetValue(null, true);

            Reach.Call(gun, "EnableWeapon");
            for (float from = Time.time; Time.time - from < 6 && Reach.Get(gun, "weaponState").ToString() != "Enabled";) { alive(); yield return null; }
            Reach.Set(gun, "turret", null);                 // else it would follow the mouse
            PartResource rounds = gun.part.Resources[(string)Reach.Get(gun, "ammoName")];

            foreach (string line in node.GetValues("shot"))
            {
                alive();
                string[] w = line.Split('|').Select(x => x.Trim()).ToArray();
                int side = Array.IndexOf(Sides, w[0]);
                float turned = float.Parse(w[1], CultureInfo.InvariantCulture);
                bool on = w[3] == "on";
                if (box == null || box.State == PartStates.DEAD) { result.Fail("the box is gone before the shot at " + line); yield break; }
                Reach.Set(armor, "on", on);
                gun.Fields["AmmoTypeNum"].SetValue(float.Parse(w[2], CultureInfo.InvariantCulture), gun);
                Reach.Call(gun, "SetupAmmo", null, null, false);
                rounds.amount = rounds.maxAmount;

                // the box in the line of the barrel, the side towards the gun
                Transform muzzle = ((Transform[])Reach.Get(gun, "fireTransforms"))[0];
                Vector3 shot = muzzle.forward, up = own.upAxis;
                Vector3 faces = Quaternion.AngleAxis(turned, up) * -shot;
                box.vessel.SetRotation(Quaternion.FromToRotation(box.transform.rotation * Out[side], faces) * box.transform.rotation);
                box.vessel.SetPosition(muzzle.position + shot * metres);
                for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
                Reach.Call(armor, "Repair");
                float off = Vector3.Distance(box.transform.position, muzzle.position + shot * metres);
                if (off > .3f) result.Fail(line + ": test: the box stands " + off.ToString("0.0") + " m off its place");
                float before = (float)Reach.Get(tracker, "Hitpoints");
                lines.Clear();

                double had = rounds.amount;
                Reach.Set(gun, "agHoldFiring", true);
                for (float from = Time.time; Time.time - from < 15 && rounds.amount > had - .5;) { alive(); yield return null; }
                Reach.Set(gun, "agHoldFiring", false);
                bool fired = rounds.amount < had - .5;
                yield return new WaitForSeconds(1);
                if (!fired) { result.Fail(line + ": the gun did not fire"); continue; }
                if (box == null || box.State == PartStates.DEAD) { result.Fail(line + ": the box was destroyed"); yield break; }

                float lost = before - (float)Reach.Get(tracker, "Hitpoints"), used = -1, angle = 0, pierces = -1;
                foreach (string l in lines)
                {
                    Match m = Regex.Match(l, @"ArmorVars found.*thickness: ([\d.,]+); hit angle: ([\d.,]+)");
                    if (used < 0 && m.Success) { used = Read(m.Groups[1].Value); angle = Read(m.Groups[2].Value); }
                    m = Regex.Match(l, @"PooledBullet\] Penetration: ([\d.,]+)mm");
                    if (pierces < 0 && m.Success) pierces = Read(m.Groups[1].Value);
                }
                var hits = ((IEnumerable)Reach.Get(armor, "Hits")).Cast<object>().Select(h => new { Kind = (string)Reach.Get(h, "Kind"), Face = (string)Reach.Get(h, "Face"), Before = (float)Reach.Get(h, "Before"), After = (float)Reach.Get(h, "After") }).ToList();
                float[] full = Sides.Select((s, i) => (float)Reach.Call(armor, "Full", i)).ToArray(), now = Sides.Select((s, i) => (float)Reach.Call(armor, "Left", i)).ToArray();
                float plate = on ? full[side] : full.Average(), through = plate / Mathf.Cos(angle * Mathf.Deg2Rad);
                result.Notes.Add(string.Format("{0}: BDArmory took {1:0.0} mm at {2:0} degrees, expected {3:0.0}; the shell pierces {4:0} mm; {5:0} hit points lost; plates left {6}; {7}", line, used, angle, through, pierces, lost,
                    string.Join(", ", now.Select(n => n.ToString("0.0")).ToArray()), string.Join(" > ", hits.Select(h => string.Format("{0} {1} {2:0.0} to {3:0.0}", h.Kind, h.Face, h.Before, h.After)).ToArray())));
                if (used < 0) { result.Fail(line + ": BDArmory wrote no hit on the box in its log"); continue; }
                if (Mathf.Abs(used - through) > .02f * through) result.Fail(string.Format("{0}: BDArmory took {1:0.0} mm instead of {2:0.0}", line, used, through));
                if (Mathf.Abs(angle - turned) > 5) result.Fail(string.Format("{0}: hit at {1:0} degrees", line, angle));
                if (!on) continue;
                if (hits.Count == 0 || hits[0].Face != Sides[side]) result.Fail(line + ": our plugin saw " + (hits.Count == 0 ? "no hit" : "a hit on the " + hits[0].Face));
                for (int i = 0; i < 6; i++) if (now[i] < full[i] - .01f && !hits.Any(h => h.Face == Sides[i])) result.Fail(line + ": the " + Sides[i] + " plate wore down without a hit");
                if (pierces > 0 && w[2] == "1" && pierces < .66f * through && lost > 1)           // from .66 on BDArmory lets a plate that holds splinter inside (CalculateArmorDamage)
                    result.Fail(string.Format("{0}: cost {1:0} hit points though the plate held", line, lost));
                if (pierces > 0 && w[2] == "1" && pierces > 1.05f * through && lost < 1) result.Fail(line + ": went through and did no damage");
                report.Write();
            }
            yield return FlightTests.Screen(report, result, "armor_box");
            Tests.LogProblems(report, errors, result);
        }

        static float Read(string number) { return float.Parse(number.TrimEnd('.', ',').Replace(',', '.'), CultureInfo.InvariantCulture); }

        // on = hull, track = one track, side = metres from the hull's middle to a track's; pilot = part with BDArmory's ground pilot
        // First with set throttle and steering, as a player's keys give them, then the ground pilot drives to a point goal metres away, off to one side.
        public static IEnumerator Tracks(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            float side = FlightTests.Number(node, "side", 1.12f), goal = FlightTests.Number(node, "goal", 700);
            ConfigNode craft = Tests.OnePartCraft(Named(node.GetValue("on")), Level);
            Tests.Hang(craft, Named(node.GetValue("track")), new Vector3(side, 0, .2f), Quaternion.identity, null, null);
            Tests.Hang(craft, Named(node.GetValue("track")), new Vector3(-side, 0, .2f), Quaternion.identity, null, null);
            Tests.Hang(craft, Named("missileController"), new Vector3(0, -2, -.52f), OnRoof, null, null);
            Tests.Hang(craft, Named(node.GetValue("pilot")), new Vector3(0, -1.5f, -.52f), OnRoof, null, null);
            string file = Path.Combine(report.Folder, "tracks.craft");
            craft.Save(file);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file);
            Vessel v = FlightGlobals.ActiveVessel;
            int count = craft.GetNodes("PART").Length;
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);

            // stands
            double top = v.altitude, low = top;
            for (float from = Time.time; Time.time - from < 5;) { alive(); if (v == null) break; top = Math.Max(top, v.altitude); low = Math.Min(low, v.altitude); yield return new WaitForFixedUpdate(); }
            if (Broken(v, count, result, "while settling")) yield break;
            result.Notes.Add(string.Format("{0:0.0} t; after launch it moved {1:0.00} m up and down; {2}", v.GetTotalMass(), top - low, string.Join(" | ", v.parts.Select(p => Reach.Module(p, "KerbachTestTrack")).Where(m => m != null).Select(m => (string)Reach.Get(m, "state")).ToArray())));
            if (top - low > .5) result.Fail("jumped after launch");
            if (Vector3.Angle(Roof(v), v.upAxis) > 10) result.Fail("does not stand level");
            if (!v.Landed) result.Fail("KSP does not count it as landed");
            Vector3d stood = Place(v);
            yield return Drive(v, 10, 0, 0, true, alive, null);
            if (Broken(v, count, result, "while standing")) yield break;
            result.Notes.Add(string.Format("parked 10 s: moved {0:0.000} m", Away(v, stood)));
            if (Away(v, stood) > .1) result.Fail("creeps while parked");
            yield return FlightTests.Screen(report, result, "tracks_stand");

            // drives, steers, stops
            float heading = Heading(v); stood = Place(v);
            int air = 0, steps = 0;
            Action watch = () => { steps++; if (!v.Landed) air++; };
            yield return Drive(v, 15, 1, 0, false, alive, watch);
            if (Broken(v, count, result, "while driving")) yield break;
            result.Notes.Add(string.Format("full throttle 15 s: {0:0.0} m/s, {1:0} m, {2:0.0} degrees off its course", v.srfSpeed, Away(v, stood), Mathf.DeltaAngle(heading, Heading(v))));
            if (v.srfSpeed < 6) result.Fail("too slow: " + v.srfSpeed.ToString("0.0") + " m/s");
            if (Mathf.Abs(Mathf.DeltaAngle(heading, Heading(v))) > 5) result.Fail("does not drive straight");
            heading = Heading(v);
            yield return Drive(v, 3, 1, .5f, false, alive, watch);
            float left = Mathf.DeltaAngle(heading, Heading(v));
            result.Notes.Add(string.Format("half steering to the left for 3 s: {0:0} degrees, {1:0.0} m/s", left, v.srfSpeed));
            if (left > -10) result.Fail("does not steer to the left");
            stood = Place(v);
            double speed = v.srfSpeed;
            float began = Time.time;
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            while (v != null && v.srfSpeed > .2 && Time.time - began < 15) { alive(); yield return new WaitForFixedUpdate(); }
            if (Broken(v, count, result, "while braking")) yield break;
            result.Notes.Add(string.Format("brakes: from {0:0.0} m/s to a stop in {1:0.0} s and {2:0.0} m", speed, Time.time - began, Away(v, stood)));
            if (Time.time - began > 10) result.Fail("the brakes don't stop it");

            // turns on the spot, backs up
            stood = Place(v); heading = Heading(v);
            yield return Drive(v, 3, 0, -1, false, alive, watch);
            float right = Mathf.DeltaAngle(heading, Heading(v));
            result.Notes.Add(string.Format("full steering to the right on the spot for 3 s: {0:0} degrees, moved {1:0.0} m", right, Away(v, stood)));
            if (right < 20) result.Fail("does not turn on the spot");
            yield return Drive(v, 2, 0, 0, true, alive, null);
            Vector3 nose = v.ReferenceTransform.up;
            yield return Drive(v, 4, -1, 0, false, alive, watch);
            float back = Vector3.Dot(v.srf_velocity, nose);
            result.Notes.Add(string.Format("backwards after 4 s: {0:0.0} m/s", back));
            if (back > -1.5f) result.Fail("does not drive backwards");
            result.Notes.Add(string.Format("off the ground in {0} of {1} steps", air, steps));
            if (air > steps / 20) result.Fail("KSP often did not count it as landed while it drove");
            yield return Drive(v, 3, 0, 0, true, alive, null);
            if (Broken(v, count, result, "by hand")) yield break;

            // BDArmory's ground pilot
            PartModule pilot = v.parts.Select(p => Reach.Module(p, "BDModuleSurfaceAI")).FirstOrDefault(m => m != null);
            if (pilot == null) { result.Fail("no ground pilot on the craft"); yield break; }
            Reach.Set(pilot, "CruiseSpeed", 10f); Reach.Set(pilot, "MaxSpeed", 12f);
            Vector3 way = Quaternion.AngleAxis(-45, v.upAxis) * Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.upAxis).normalized;
            Vector3d at = v.CoM + way * goal;
            var place = new Vector3((float)v.mainBody.GetLatitude(at), (float)v.mainBody.GetLongitude(at), (float)v.altitude);
            Reach.Call(pilot, "ActivatePilot");
            if (!(bool)Reach.Get(pilot, "pilotOn")) { result.Fail("the ground pilot can't be switched on"); yield break; }
            Reach.Call(pilot, "CommandFlyTo", place);
            string track = "";
            float next = 0, limit = goal / 10 * 1.5f + 30; began = Time.time;
            double far = goal, fastest = 0;
            bool arrived = false;
            // it stops by itself within 250 m of the point (BDArmory's own figure)
            while (Time.time - began < limit && !arrived)
            {
                alive();
                if (Broken(v, count, result, "with the ground pilot")) yield break;
                Vector3d to = v.mainBody.GetWorldSurfacePosition(place.x, place.y, v.altitude) - v.CoMD;
                far = to.magnitude; fastest = Math.Max(fastest, v.srfSpeed);
                arrived = far < 260 && v.srfSpeed < 1;
                if (Time.time - began >= next)
                {
                    next += 5;
                    track += string.Format("{0}{1:0} s: {2:0} m to go, {3:0.0} m/s, throttle {4:0.0}, steering {5:0.0}, {6}", track == "" ? "" : " | ", Time.time - began, far, v.srfSpeed, v.ctrlState.wheelThrottle, v.ctrlState.wheelSteer, Reach.Get(pilot, "currentStatus"));
                }
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add("ground pilot: " + track);
            result.Notes.Add(string.Format("ground pilot: {0} after {1:0} s, {2:0} m from the point, fastest {3:0.0} m/s", arrived ? "stopped" : "still on its way", Time.time - began, far, fastest));
            if (!arrived) result.Fail("the ground pilot did not get there");
            yield return FlightTests.Screen(report, result, "tracks_pilot");
            Reach.Call(pilot, "DeactivatePilot");
            Tests.LogProblems(report, errors, result);
        }

        internal static IEnumerator Drive(Vessel v, float seconds, float throttle, float steer, bool brake, Action alive, Action each)
        {
            FlightInputCallback keys = s => { s.wheelThrottle = throttle; s.wheelSteer = steer; };
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, brake);
            v.OnFlyByWire += keys;
            for (float from = Time.time; Time.time - from < seconds && v != null && v.state != Vessel.State.DEAD;) { alive(); if (each != null) each(); yield return new WaitForFixedUpdate(); }
            if (v != null) v.OnFlyByWire -= keys;
        }

        internal static bool Broken(Vessel v, int count, Report.Result result, string when)
        {
            if (v != null && v.state != Vessel.State.DEAD && v.parts.Count == count && Vector3.Angle(Roof(v), v.upAxis) < 60) return false;
            result.Fail((v == null || v.state == Vessel.State.DEAD ? "destroyed " : v.parts.Count < count ? "lost parts " : "turned over ") + when);
            return true;
        }

        static Vector3 Roof(Vessel v) { return -v.ReferenceTransform.forward; }

        // degrees, more = to the right
        internal static float Heading(Vessel v)
        {
            Vector3 up = v.upAxis, north = Vector3.ProjectOnPlane(v.mainBody.transform.up, up).normalized;
            return Vector3.SignedAngle(north, Vector3.ProjectOnPlane(v.ReferenceTransform.up, up), up);
        }

        internal static Vector3d Place(Vessel v) { return new Vector3d(v.latitude, v.longitude, 0); }

        internal static double Away(Vessel v, Vector3d from)
        {
            double metres = Math.PI / 180 * v.mainBody.Radius, north = (v.latitude - from.x) * metres, east = (v.longitude - from.y) * metres * Math.Cos(from.x * Math.PI / 180);
            return Math.Sqrt(north * north + east * east);
        }
    }
}
