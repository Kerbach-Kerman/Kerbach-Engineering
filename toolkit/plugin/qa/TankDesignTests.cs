// The tank designer (../tankpart): turret and tracks that add themselves, the presets, undo, saving, driving, gun and damage by plate. Our plugin and BDArmory are reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class TankDesignTests
    {
        const string Hull = "kerbachTankDesign.hull";
        static readonly Quaternion Level = Quaternion.AngleAxis(90, Vector3.right);          // nose along the runway, roof up
        static readonly Quaternion OnRoof = Quaternion.FromToRotation(Vector3.up, Vector3.back);
        static Type Designer { get { return WindowTests.Find("TankDesigner"); } }
        static object Window { get { return Reach.Static(Designer, "Window"); } }
        static string Now { get { return ((Func<string>)Reach.Get(Window, "now"))(); } }
        static List<Part> Ship { get { return EditorLogic.fetch.ship.parts; } }
        static Part Root { get { return Ship.FirstOrDefault(p => p.partInfo.name == Hull); } }
        static PartModule Of(Part p) { return p.Modules.Cast<PartModule>().FirstOrDefault(m => m.moduleName.StartsWith("KerbachTank")); }
        static PartModule Module(IEnumerable<Part> parts, string name) { return parts.Select(p => Reach.Module(p, name)).FirstOrDefault(m => m != null); }
        static double Figure(Part hull, string name) { return Convert.ToDouble(Reach.Get(Reach.Get(Of(hull), "Figures"), name)); }

        // preset = how its name begins: into the hangar and onto the runway; missing = true: a track is taken off and put back; plates = true: shots at a second hull; pilot = BDArmory's ground pilot
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            var files = new Dictionary<string, string>();
            Report.Result result = report.Add("tank in the hangar: " + (node.GetValue("preset") ?? "parts put back"));
            float began = Time.realtimeSinceStartup;
            yield return Hangar(result, report, alive, files, node);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
            foreach (var f in files)
            {
                result = report.Add("tank on the runway: " + f.Key);
                began = Time.realtimeSinceStartup;
                yield return Drives(f.Key, f.Value, result, report, alive);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            string gun = files.Values.FirstOrDefault();
            if (gun == null || node.GetValue("plates") != "true") yield break;
            result = report.Add("tank: damage by plate");
            yield return Plates(gun, result, report, alive);
            report.Write();
        }

        // ---- hangar

        static IEnumerator Put(string design, Report.Result result, Action alive)
        {
            if (Now == design) yield break;
            Reach.Set(Window, "message", "");
            Reach.Set(Window, "wanted", design);
            for (int i = 0; i < 300 && (Reach.Get(Window, "wanted") != null || Now != design && (string)Reach.Get(Window, "message") == ""); i++) yield return null;
            string said = (string)Reach.Get(Window, "message");
            if (!string.IsNullOrEmpty(said)) result.Fail("the window says: " + said);
            yield return ShapeTests.Settle(alive);
        }

        static IEnumerator Undo(Action alive) { ((Action)Reach.Get(Window, "undo"))(); yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive); }

        static IEnumerator Until(int parts, float seconds) { for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < seconds && Ship.Count != parts;) yield return null; }

        // one turret and two tracks, each where the hull says and turned like it
        static void Whole(string when, string design, Report.Result result)
        {
            Part hull = Root;
            if (hull == null) { result.Fail(when + ": no hull"); return; }
            List<PartModule> all = hull.children.Select(Of).Where(m => m != null).ToList();
            int turrets = all.Count(m => m.moduleName == "KerbachTankTurret");
            int[] sides = all.Where(m => m.moduleName == "KerbachTankTrack").Select(m => (int)Reach.Get(m, "side")).OrderBy(s => s).ToArray();
            if (Ship.Count != 4 || turrets != 1 || sides.Length != 2 || sides[0] != -1 || sides[1] != 1) { result.Fail(when + ": " + Ship.Count + " parts, " + turrets + " turrets, tracks on sides " + string.Join(", ", sides.Select(s => s.ToString()).ToArray())); return; }
            foreach (PartModule m in all)
            {
                int side = m.moduleName == "KerbachTankTrack" ? (int)Reach.Get(m, "side") : 0;
                Vector3 at = hull.transform.InverseTransformPoint(m.part.transform.position), should = (Vector3)Reach.Call(Of(hull), "Place", side);
                float off = Vector3.Distance(at, should), turned = Quaternion.Angle(hull.transform.rotation, m.part.transform.rotation);
                if (off > .005f || turned > .1f) result.Fail(when + string.Format(": {0} is {1:0} mm and {2:0.0} degrees off its place", m.moduleName + (side < 0 ? " left" : side > 0 ? " right" : ""), off * 1000, turned));
                if (side != 0 && at.x * side <= 0) result.Fail(when + ": a track is on the wrong side");
                if ((string)Reach.Get(m, "design") != design) result.Fail(when + ": " + m.moduleName + " has another design than the hull");
            }
            if ((string)Reach.Get(Of(hull), "design") != design) result.Fail(when + ": the hull has another design");
            Belts(when, hull, all, result);
        }

        // Each belt lies along the hull, reaches the ground and goes round the wheels at its ends. On 2026-12-31 all belts stood upright, and only the pictures showed it.
        static void Belts(string when, Part hull, IEnumerable<PartModule> pieces, Report.Result result)
        {
            float length = (float)Convert.ToDouble(Reach.Get(Reach.Get(Of(hull), "Made"), "len"));
            foreach (PartModule m in pieces.Where(p => p.moduleName == "KerbachTankTrack"))
            {
                Transform belt = m.part.FindModelTransform("Belt"), on = m.part.transform;
                Bounds b = belt.GetComponent<MeshFilter>().sharedMesh.bounds, box = new Bounds(on.InverseTransformPoint(belt.TransformPoint(b.center)), Vector3.zero);
                for (int i = 0; i < 8; i++) box.Encapsulate(on.InverseTransformPoint(belt.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)))));
                float rest = (float)Reach.Get(Reach.Get(m, "model"), "rest");
                string found = string.Format(": belt {0:0.00} m long, {1:0.00} m high, down to {2:0.00} m; hull {3:0.00} m, ground at {4:0.00} m", box.size.y, box.size.z, box.max.z, length, rest);
                if (box.size.y < .8f * length || box.size.y > 1.1f * length || Mathf.Abs(box.max.z - rest) > .05f) result.Fail(when + found);
                foreach (string end in new[] { "Drive", "Idler" })
                    if (!box.Contains(on.InverseTransformPoint(m.part.FindModelTransform(end).position))) result.Fail(when + ": " + end + " is outside its belt" + found);
            }
        }

        static float Weight(IEnumerable<Part> parts)
        {
            return parts.Where(p => Of(p) != null).Sum(p => p.mass - new[] { "kerbalMass", "kerbalInventoryMass", "kerbalResourceMass" }.Sum(m => (float)Reach.Get(p, m)) + p.Resources.Cast<PartResource>().Sum(r => (float)(r.amount * r.info.density)));
        }

        static IEnumerator Hangar(Report.Result result, Report report, Action alive, Dictionary<string, string> files, ConfigNode node)
        {
            yield return Scenes.Editor();
            yield return Tests.LoadAlone(PartLoader.getPartInfoByName("kerbachCockpit.spitfire"), report, result);
            int errors = report.ErrorCount;
            string file = Path.Combine(report.Folder, "tank_hull.craft");
            Tests.OnePartCraft(PartLoader.getPartInfoByName(Hull), Level).Save(file);
            EditorLogic.LoadShipFromFile(file);
            for (int i = 0; i < 300 && Root == null; i++) yield return null;
            float from = Time.realtimeSinceStartup;
            yield return Until(4, 6);
            result.Notes.Add(Ship.Count + " parts " + (Time.realtimeSinceStartup - from).ToString("0.0") + " s after the hull was put down");
            yield return ShapeTests.Settle(alive);
            if (Root == null || Ship.Count != 4) { result.Fail("turret and tracks did not add themselves: " + Ship.Count + " parts; the window says \"" + Reach.Get(Window, "message") + "\""); Tests.LogProblems(report, errors, result); yield break; }
            if (!(bool)Reach.Get(Window, "open")) result.Fail("the window did not open");
            Whole("just put down", Now, result);
            yield return WindowTests.Shoot(report, result, "tank_window", errors);

            // the adding is one step; undone, the parts must not come back by themselves
            yield return Undo(alive);
            if (Ship.Count != 1) result.Fail("one undo of the adding leaves " + Ship.Count + " parts instead of 1");
            yield return new WaitForSecondsRealtime(1.5f);
            if (Root == null) { result.Fail("no hull after undoing the adding"); yield break; }
            if (Ship.Count != 1) result.Fail("after the undo the parts came back by themselves");
            Reach.CallStatic(Designer, "Open", Root);
            yield return Missing("after undoing the adding", result, alive);
            if (node.GetValue("missing") == "true")
            {
                Part track = Ship.First(p => Reach.Module(p, "KerbachTankTrack") != null);
                Tests.TakeOff(track);
                yield return ShapeTests.Settle(alive);
                if (Ship.Count != 3) result.Fail("test: the track was not taken off, " + Ship.Count + " parts");
                yield return Missing("after taking a track off", result, alive);
            }
            Tests.LogProblems(report, errors, result);
            errors = report.ErrorCount;

            var presets = ((IEnumerable)Reach.Static(WindowTests.Find("TankPreset"), "All")).Cast<object>().Where(p => ((string)Reach.Get(p, "name")).StartsWith(node.GetValue("preset") ?? "none")).ToList();
            foreach (object preset in presets)
            {
                alive();
                string name = (string)Reach.Get(preset, "name"), design = (string)Reach.Get(preset, "design"), before = Now;
                float took = Time.realtimeSinceStartup;
                yield return Put(design, result, alive);
                took = Time.realtimeSinceStartup - took;
                Whole(name, design, result);
                if (Root == null) yield break;
                if (before != design)
                {
                    yield return Undo(alive);
                    if (Now != before) result.Fail(name + ": one undo does not bring the tank before it back");
                    Whole("undo of " + name, before, result);
                    yield return Put(design, result, alive);
                }
                float kg = Weight(Ship); double t = Figure(Root, "t");
                result.Notes.Add(string.Format("{0}: {1:0.00} t, the window says {2:0.00}; taken in {3:0.0} s", name, kg, t, took));
                if (Math.Abs(kg - t) > .02 * t) result.Fail(name + ": weighs " + kg.ToString("0.00") + " t instead of " + t.ToString("0.00"));
                string label = new string(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
                yield return ShapeTests.Look(report, result, "tank_" + label, new[] { new Photo.View { From = new Vector3(.8f, .9f, -.5f) }, new Photo.View { From = Vector3.right }, new Photo.View { From = new Vector3(0, 1, -.05f) }, new Photo.View { From = new Vector3(-.7f, -.9f, -.6f) }, new Photo.View { From = Vector3.back }, new Photo.View { From = Vector3.forward } });

                ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
                yield return Tests.LoadAlone(PartLoader.getPartInfoByName("kerbachCockpit.spitfire"), report, result);
                yield return Tests.Load(saved, PartLoader.getPartInfoByName(Hull), 4, report, result);
                yield return new WaitForSecondsRealtime(1);
                Whole(name + " after save and reload", design, result);
                if (Root == null) yield break;
                float again = Weight(Ship);
                if (Mathf.Abs(again - kg) > .01f) result.Fail(name + ": weighs " + again.ToString("0.00") + " t after save and reload, " + kg.ToString("0.00") + " before");
                var roof = (Vector3)Reach.Call(Of(Root), "Place", 0);
                float back = -.4f * (float)Convert.ToDouble(Reach.Get(Reach.Get(Of(Root), "Made"), "len"));
                Tests.Hang(saved, PartLoader.getPartInfoByName("missileController"), new Vector3(-.3f, back, roof.z), OnRoof, null, null);
                Tests.Hang(saved, PartLoader.getPartInfoByName(node.GetValue("pilot")), new Vector3(.3f, back, roof.z), OnRoof, null, null);
                string craft = Path.Combine(report.Folder, "tank_" + label + ".craft");
                saved.Save(craft);
                files[name] = craft;
                Reach.CallStatic(Designer, "Open", Root);
                yield return null;
                Tests.LogProblems(report, errors, result);
                errors = report.ErrorCount;
                report.Write();
            }
            Reach.CallStatic(Designer, "Forget");
        }

        static IEnumerator Missing(string when, Report.Result result, Action alive)
        {
            string said = ((Func<string>)Reach.Get(Window, "act"))();
            yield return Until(4, 3);
            yield return ShapeTests.Settle(alive);
            if (Ship.Count != 4) result.Fail(when + ": \"Put missing parts back\" leaves " + Ship.Count + " parts and says " + (said ?? "nothing"));
            else Whole(when + ", put back", Now, result);
        }

        // ---- runway

        static IEnumerator Drives(string name, string file, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 5);
            Vessel v = FlightGlobals.ActiveVessel;
            int count = v.parts.Count;
            if (count != 6) result.Fail(count + " parts on the runway instead of 6");
            Part hull = v.parts.First(p => p.partInfo.name == Hull);
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            double top = v.altitude, low = top;
            for (float from = Time.time; Time.time - from < 6 && v != null;) { alive(); top = Math.Max(top, v.altitude); low = Math.Min(low, v.altitude); yield return new WaitForFixedUpdate(); }
            if (TankTests.Broken(v, count, result, "while settling")) yield break;
            result.Notes.Add(string.Format("{0:0.0} t, moved {1:0.00} m up and down while settling", v.GetTotalMass(), top - low));
            Belts("on the runway", hull, v.parts.Select(Of).Where(m => m != null), result);
            if (top - low > .15) result.Fail("jumped or sank " + (top - low).ToString("0.00") + " m after the launch");
            if (!v.Landed) result.Fail("KSP does not count it as landed");
            foreach (Part p in v.parts.Where(p => Of(p) != null)) result.Notes.Add(string.Format("{0}: {1:0} hit points", p.partInfo.name, Reach.Get(Reach.Module(p, "HitpointTracker"), "maxHitPoints")));
            yield return FlightTests.Screen(report, result, "tank_runway_" + new string(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()));

            // to its top speed
            double says = Figure(hull, "top"), best = 0; float heading = TankTests.Heading(v), reached = -1, began = Time.time;
            int steps = 0, air = 0;
            string speeds = "";
            yield return TankTests.Drive(v, 45, 1, 0, false, alive, () =>
            {
                steps++; if (!v.Landed) air++;
                double kmh = v.srfSpeed * 3.6; best = Math.Max(best, kmh);
                if (reached < 0 && kmh > .9 * says) reached = Time.time - began;
                if (steps % 250 == 0) speeds += " " + kmh.ToString("0");
            });
            if (TankTests.Broken(v, count, result, "at full throttle")) yield break;
            float off = Mathf.DeltaAngle(heading, TankTests.Heading(v));
            result.Notes.Add(string.Format("full throttle: at most {0:0.0} km/h, the window says {1:0.0}, 90 % after {2:0.0} s; every 5 s:{3}; {4:0.0} degrees off its course; off the ground in {5} of {6} steps", best, says, reached, speeds, off, air, steps));
            if (Math.Abs(best - says) > .1 * says) result.Fail(string.Format("top speed {0:0.0} km/h instead of {1:0.0}", best, says));
            if (Mathf.Abs(off) > 5) result.Fail("does not drive straight, " + off.ToString("0") + " degrees off");
            began = Time.time;
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            while (v != null && v.srfSpeed > .2 && Time.time - began < 20) { alive(); yield return new WaitForFixedUpdate(); }
            if (TankTests.Broken(v, count, result, "while braking")) yield break;
            Belts("after driving", hull, v.parts.Select(Of).Where(m => m != null), result);
            result.Notes.Add("stops in " + (Time.time - began).ToString("0.0") + " s");
            if (Time.time - began > 12) result.Fail("the brakes don't stop it in 12 s");
            foreach (int way in new[] { -1, 1 })
            {
                heading = TankTests.Heading(v);
                yield return TankTests.Drive(v, 3, 0, way, false, alive, null);
                if (TankTests.Broken(v, count, result, "while turning")) yield break;
                float turned = Mathf.DeltaAngle(heading, TankTests.Heading(v));
                result.Notes.Add("steering " + (way < 0 ? "right" : "left") + " 3 s on the spot: " + turned.ToString("0") + " degrees");
                if (-way * turned < 15) result.Fail("does not turn " + (way < 0 ? "right" : "left"));
                yield return TankTests.Drive(v, 1.5f, 0, 0, true, alive, null);
            }
            Vector3 nose = v.ReferenceTransform.up;
            yield return TankTests.Drive(v, 5, -1, 0, false, alive, null);
            float back = Vector3.Dot(v.srf_velocity, nose);
            result.Notes.Add("backwards after 5 s: " + (-back * 3.6f).ToString("0.0") + " km/h");
            if (back > -1) result.Fail("does not back up");
            yield return TankTests.Drive(v, 3, 0, 0, true, alive, null);
            if (TankTests.Broken(v, count, result, "backing up")) yield break;
            Tests.LogProblems(report, errors, result);
            errors = report.ErrorCount;
            report.Write();

            yield return Bump(name, v, hull, result, report, alive);
            if (TankTests.Broken(v, count, result, "on the beam")) yield break;
            yield return Gun(v, result, alive);
            if (TankTests.Broken(v, count, result, "while firing")) yield break;

            PartModule pilot = Module(v.parts, "BDModuleSurfaceAI");
            if (pilot == null) { result.Fail("test: no ground pilot on the craft"); yield break; }
            Reach.Set(pilot, "CruiseSpeed", 8f); Reach.Set(pilot, "MaxSpeed", 10f);
            Vector3d at = v.CoM + Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.upAxis).normalized * 600;
            Reach.Call(pilot, "ActivatePilot");
            Reach.Call(pilot, "CommandFlyTo", new Vector3((float)v.mainBody.GetLatitude(at), (float)v.mainBody.GetLongitude(at), (float)v.altitude));
            float off2 = -1; began = Time.time;
            while (Time.time - began < 12 && v != null) { alive(); if (off2 < 0 && v.srfSpeed > .7) off2 = Time.time - began; yield return new WaitForFixedUpdate(); }
            if (TankTests.Broken(v, count, result, "with the ground pilot")) yield break;
            result.Notes.Add(string.Format("ground pilot: sets off after {0:0.0} s, {1:0.0} m/s after 12 s", off2, v.srfSpeed));
            if (off2 < 0 || off2 > 3) result.Fail(off2 < 0 ? "the ground pilot does not set off in 12 s" : "the ground pilot sets off only after " + off2.ToString("0.0") + " s");
            Reach.Call(pilot, "DeactivatePilot");
            Tests.LogProblems(report, errors, result);
        }

        // over a beam 12 cm high: the road wheels must rise and drop one by one
        static IEnumerator Bump(string name, Vessel v, Part hull, Report.Result result, Report report, Action alive)
        {
            Vector3 up = v.upAxis, ahead = Vector3.ProjectOnPlane(hull.transform.up, up).normalized; float length = (float)Convert.ToDouble(Reach.Get(Reach.Get(Of(hull), "Made"), "len")); RaycastHit ground;
            if (!Physics.Raycast(hull.transform.position + ahead * (length / 2 + 4) + up * 5, -up, out ground, 20, 1 << 15)) { result.Fail("test: no ground ahead for the beam"); yield break; }
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube); beam.layer = 15; beam.transform.position = ground.point; beam.transform.rotation = Quaternion.LookRotation(ahead, up); beam.transform.localScale = new Vector3(8, .24f, .5f);
            float high = 0, low = 0; bool there = false;
            Action look = () => { foreach (Part p in v.parts) { PartModule track = Reach.Module(p, "KerbachTankTrack"); if (track == null) continue; var places = (List<Vector3>)Reach.Get(Reach.Get(track, "model"), "wheels"); Transform[] wheels = p.FindModelTransforms("Wheel"); for (int i = 0; i < wheels.Length && i < places.Count; i++) { float rise = places[i].z - wheels[i].localPosition.z; high = Mathf.Max(high, rise); low = Mathf.Min(low, rise); } } };
            for (float from = Time.time; Time.time - from < 15 && v != null && !there;) { yield return TankTests.Drive(v, .1f, .25f, 0, false, alive, look); there = v != null && Vector3.Dot(hull.transform.position - ground.point, ahead) > -length * .15f; }
            if (v == null) yield break; yield return TankTests.Drive(v, 2, 0, 0, true, alive, look);
            yield return FlightTests.Screen(report, result, "tank_beam_" + new string(name.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()));
            result.Notes.Add(string.Format("over a beam of 12 cm: a wheel rose {0:0.00} m at most and dropped {1:0.00} m", high, -low)); if (!there) result.Fail("does not get onto the beam"); else if (high < .05f || low > -.02f) result.Fail("the road wheels don't follow the ground");
            UnityEngine.Object.Destroy(beam); yield return TankTests.Drive(v, 2, 0, 0, true, alive, null);
        }

        static IEnumerator Gun(Vessel v, Report.Result result, Action alive)
        {
            PartModule gun = Module(v.parts, "ModuleWeapon"), turret = Module(v.parts, "ModuleTurret"), ours = Module(v.parts, "KerbachTankTurret");
            if (gun == null || turret == null || ours == null) { result.Fail("no gun, turret or turret module"); yield break; }
            Reach.Call(gun, "EnableWeapon");
            for (float from = Time.time; Time.time - from < 8 && Reach.Get(gun, "weaponState").ToString() != "Enabled";) { alive(); yield return null; }
            if (Reach.Get(gun, "weaponState").ToString() != "Enabled") { result.Fail("the gun can't be switched on"); yield break; }
            Reach.Set(gun, "turret", null);                 // else it would follow the mouse
            Transform yaw = ours.part.FindModelTransform("yawTransform"), pitch = ours.part.FindModelTransform("pitchTransform");
            Quaternion rest = yaw.localRotation;
            Vector3 right = v.ReferenceTransform.right;
            float range = (float)Reach.Get(turret, "yawRange"), most = 0, aimed = Time.time;
            while (Time.time - aimed < 12) { alive(); Reach.Call(turret, "AimToTarget", pitch.position + right * 500); most = Mathf.Max(most, Quaternion.Angle(rest, yaw.localRotation)); yield return new WaitForFixedUpdate(); }
            result.Notes.Add(string.Format("aimed at a point square to the right for 12 s: turned {0:0} degrees, its arc is {1:0}, {2:0} degrees a second", most, range, Reach.Get(turret, "yawSpeedDPS")));
            if (range >= 359) { if (most < Mathf.Min(85, 9 * (float)Reach.Get(turret, "yawSpeedDPS"))) result.Fail("the turret turned only " + most.ToString("0") + " degrees"); }
            else if (most > range / 2 + 1 || most < 1) result.Fail("the casemate's gun swung " + most.ToString("0.0") + " degrees, its arc is " + range.ToString("0") + " in all");

            for (int k = 0; k < 2; k++)
            {
                PartResource rounds = ours.part.Resources[(string)Reach.Get(gun, "ammoName")];
                if (rounds == null) { result.Fail("no ammunition in the turret"); yield break; }
                double had = rounds.amount;
                Transform slide = ours.part.FindModelTransform("Slide");
                float ran = 0, from = Time.time;
                Reach.Set(gun, "agHoldFiring", true);
                while (Time.time - from < 25 && rounds.amount > had - .5) { alive(); yield return null; }
                Reach.Set(gun, "agHoldFiring", false);
                for (float t = Time.time; Time.time - t < .5f;) { ran = Mathf.Max(ran, -slide.localPosition.z); yield return null; }
                result.Notes.Add(string.Format("shot {0}: {1:0.0} rounds used after {2:0.0} s, barrel ran back {3:0.00} m, now \"{4}\"", k + 1, had - rounds.amount, Time.time - from - .5f, ran, Reach.Get(ours, "shell")));
                if (rounds.amount > had - .5) result.Fail("the gun does not fire");
                if (k > 0) break;
                object was = Reach.Get(ours, "loaded"), kind = Reach.Get(gun, "currentType");
                Reach.Call(ours, "NextShell");
                yield return null;
                result.Notes.Add("next shell: " + was + " to " + Reach.Get(ours, "loaded") + ", BDArmory " + kind + " to " + Reach.Get(gun, "currentType"));
                if (Equals(was, Reach.Get(ours, "loaded"))) result.Fail("\"Next shell\" does not change the kind");
                // the choice on the gun's and on the hull's menu, as a click on it does
                foreach (PartModule on in new[] { ours, Of(ours.part.parent) })
                {
                    BaseField field = on.Fields[on == ours ? "choice" : "shell"]; var pick = field.uiControlFlight as UI_ChooseOption;
                    if (!field.guiActive || pick == null || pick.display == null || pick.display.Length < 2) { result.Fail("no choice of shells on " + on.part.partInfo.name); continue; }
                    string to = Reach.Get(ours, "loaded").ToString() == "0" ? "1" : "0";
                    field.SetValue(to, on); pick.onFieldChanged(field, null); yield return null;
                    result.Notes.Add("chosen on " + on.part.partInfo.name + ": " + pick.display[int.Parse(to)] + ", now " + Reach.Get(ours, "shell"));
                    if (Reach.Get(ours, "loaded").ToString() != to || Reach.Get(gun, "AmmoTypeNum").ToString() != (int.Parse(to) + 1).ToString()) result.Fail("the choice on " + on.part.partInfo.name + " does not reach the gun");
                }
            }
            Reach.Call(gun, "DisableWeapon");
        }

        // ---- a second hull with a very thick front and thin sides, parted from the tank, floats 50 m ahead of its gun

        static IEnumerator Plates(string file, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = ConfigNode.Load(file);
            string design = Reach.CallStatic(WindowTests.Find("TankDesign"), "Parse", craft.GetNode("PART").GetNodes("MODULE").First(m => m.GetValue("name") == "KerbachTankHull").GetValue("design") + " hf:200 hn:200 hs:30").ToString();
            ConfigNode second = Tests.Hang(craft, PartLoader.getPartInfoByName(Hull), new Vector3(0, 14, 0), Quaternion.identity, null, null);
            ConfigNode module = second.AddNode("MODULE");
            module.AddValue("name", "KerbachTankHull"); module.AddValue("isEnabled", "True"); module.AddValue("design", design); module.AddValue("assembled", "True");
            string to = Path.Combine(report.Folder, "tank_plates.craft");
            craft.Save(to);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(to, 5);
            Vessel own = FlightGlobals.ActiveVessel;
            foreach (Part p in own.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(8);
            Part box = own.parts.FirstOrDefault(p => p != own.rootPart && p.partInfo.name == Hull);
            PartModule gun = Module(own.parts, "ModuleWeapon");
            if (box == null || gun == null) { result.Fail("test: the second hull or the gun is missing"); yield break; }
            box.decouple(0);
            yield return new WaitForSeconds(2);
            if (box.vessel == own) { result.Fail("test: the second hull did not part from the tank"); yield break; }
            if (FlightGlobals.ActiveVessel != own) { FlightGlobals.ForceSetActiveVessel(own); yield return new WaitForSeconds(2); }
            box.rb.constraints = RigidbodyConstraints.FreezeAll;
            PartModule life = Reach.Module(box, "HitpointTracker"), plates = Of(box);
            Reach.Call(gun, "EnableWeapon");
            for (float from = Time.time; Time.time - from < 8 && Reach.Get(gun, "weaponState").ToString() != "Enabled";) { alive(); yield return null; }
            Reach.Set(gun, "turret", null);
            PartResource rounds = gun.part.Resources[(string)Reach.Get(gun, "ammoName")];
            var lost = new Dictionary<string, float>();
            foreach (string side in new[] { "front", "right" })
            {
                alive();
                Vector3 shot = ((Transform[])Reach.Get(gun, "fireTransforms"))[0].forward, muzzle = ((Transform[])Reach.Get(gun, "fireTransforms"))[0].position, up = own.upAxis;
                Vector3 nose = side == "front" ? -shot : Vector3.Cross(-up, -shot);
                box.vessel.SetRotation(Quaternion.LookRotation(-up, nose));
                box.vessel.SetPosition(muzzle + shot * 50 - (side == "right" ? .35f : 0) * up);      // the side is struck in the middle of its upper plate, not at the edge
                for (int i = 0; i < 20; i++) yield return new WaitForFixedUpdate();
                float before = (float)Reach.Get(life, "Hitpoints");
                double had = rounds.amount;
                Reach.Set(plates, "struck", "");
                Reach.Set(gun, "agHoldFiring", true);
                for (float from = Time.time; Time.time - from < 25 && rounds.amount > had - .5;) { alive(); yield return null; }
                Reach.Set(gun, "agHoldFiring", false);
                yield return new WaitForSeconds(1);
                if (rounds.amount > had - .5) { result.Fail(side + ": test: the gun did not fire"); yield break; }
                bool gone = box == null || box.State == PartStates.DEAD;
                lost[side] = gone ? before : before - (float)Reach.Get(life, "Hitpoints");
                result.Notes.Add(string.Format("shot at the {0}: {1:0} of {2:0} hit points lost{3}; {4}", side, lost[side], before, gone ? ", destroyed" : "", gone ? "" : (string)Reach.Get(plates, "struck") + ", all plates " + Reach.Get(plates, "Plates")));
                if (!gone && (string)Reach.Get(plates, "struck") == "") result.Fail(side + ": our plugin saw no hit");
                if (gone) break;
                string marks = MarksTests.On(box);
                result.Notes.Add("marks after the shot at the " + side + ": " + marks);
                if (marks == "none") result.Fail(side + ": the hit left no mark");
                else if (side == "right" && lost[side] > 0 && !marks.Contains("Hole") && !marks.Contains("Torn")) result.Fail("pierced side without a hole: " + marks);
                else if (side == "front" && marks.Contains("Hole")) result.Fail("a hole although the front held: " + marks);
// close to where the shell went in, the whole hull from the gun, and close to where it would come out
                Func<Vector3, Vector3, Vector3?> on = (start, along) => Physics.RaycastAll(start, along, 100).Where(h => !h.collider.isTrigger && h.collider.gameObject.GetComponentInParent<Part>() == box).OrderBy(h => h.distance).Select(h => (Vector3?)box.transform.InverseTransformPoint(h.point)).FirstOrDefault();
                Vector3 back = box.transform.InverseTransformDirection((-shot - .3f * up).normalized), behind = box.transform.InverseTransformDirection((shot - .3f * up).normalized);      // from below: from above, the overhang of the hull hides the lower side
                Photo.Views(new List<Part> { box }, Path.Combine(report.Folder, "tank_marks_" + side + ".jpg"), new List<Photo.View> { new Photo.View { From = back, At = on(muzzle, shot), Distance = 2 }, new Photo.View { From = back }, new Photo.View { From = behind, At = on(muzzle + shot * 100, -shot), Distance = 2 } });
                result.Pictures.Add("tank_marks_" + side + ".jpg");
                if (side == "front") yield return FlightTests.Screen(report, result, "tank_plates");
            }
            if (lost.Count < 2) result.Fail("only one side was hit"); else if (lost["front"] > .5f * lost["right"]) result.Fail("the thick front does not protect: " + lost["front"].ToString("0") + " hit points lost there, " + lost["right"].ToString("0") + " on the side");
            Tests.LogProblems(report, errors, result);
        }
    }
}
