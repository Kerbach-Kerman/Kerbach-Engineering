// The trial of a ship made of one part (../shiptest): floats, drives, carries aircraft on its deck, takes real hits and sinks. The plugins are reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class ShipTests
    {
        const string Module = "KerbachTestShip";
        static float Number(object of, string name) { return Convert.ToSingle(Reach.Get(of, name), CultureInfo.InvariantCulture); }
        static Transform Frame(PartModule ship) { return (Transform)Reach.Get(ship, "HullFrame"); }
        static PartModule Ship(Vessel v) { return v == null ? null : v.parts.Select(p => Reach.Module(p, Module)).FirstOrDefault(m => m != null); }
        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (info == null) throw new Exception("no part " + name);
            return info;
        }

        // ---- getting her to sea

        // on = the ship; out: metres east of the runway. charges hang on her hull from the start
        static IEnumerator Launch(ConfigNode node, string file, Action<ConfigNode> add, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = Tests.OnePartCraft(Named(node.GetValue("on")), Quaternion.AngleAxis(90, Vector3.right));
            if (add != null) add(craft);
            craft.Save(file);
            // 37,000 t would break the runway, so this has to be set before physics takes hold of her
            // KSP asks every listener for its object, so the lambda has to hold on to something: an empty one is static and throws here
            EventVoid.OnEvent spare = () => { if (result != null) HighLogic.CurrentGame.Parameters.Difficulty.IndestructibleFacilities = true; };
            GameEvents.onFlightReady.Add(spare);
            yield return Scenes.Runway(file);
            GameEvents.onFlightReady.Remove(spare);
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v);
            if (ship == null || Frame(ship) == null) { result.Fail("the launched ship has no " + Module + " or no HullFrame"); yield break; }
            result.Notes.Add(string.Format("{0:0} t in {1} part(s), {2:0} x {3:0} x {4:0} m as KSP sees her", v.GetTotalMass(), v.parts.Count, v.vesselSize.x, v.vesselSize.y, v.vesselSize.z));
            yield return Aloft.Lift(v, 80, 0, null, result, alive, 0, FlightTests.Number(node, "out", 9000));
            if (result.Problems.Count > 0) yield break;
            double ground = v.mainBody.TerrainAltitude(v.latitude, v.longitude, true);
            result.Notes.Add("sea bed " + ground.ToString("0") + " m");
            if (ground > -40) { result.Fail("test: the sea is too shallow here, raise \"out\""); yield break; }
            // the keel a quarter of a metre higher than she should lie
            float draft = Number(ship, "draft");
            for (int i = 0; i < 4 && Math.Abs(Number(ship, "DraftNow") - (draft - .25f)) > .03; i++)
            {
                foreach (Part p in v.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.None;
                yield return Aloft.Lift(v, Number(ship, "DraftNow") - (draft - .25f), 0, null, result, alive, 0, 0, i == 0 ? 100 : 20);
                if (result.Problems.Count > 0) yield break;
            }
            Aloft.Release(v, 0);
        }

        static bool Lost(Vessel v, string when, Report.Result result)
        {
            if (v != null && v.state != Vessel.State.DEAD && Ship(v) != null) return false;
            result.Fail(when + ": the ship was destroyed"); return true;
        }

        static string How(PartModule ship) { return string.Format("list {0:0.0}, trim {1:0.0}, draft {2:0.00} m, {3:0} t of water inside", Number(ship, "List"), Number(ship, "Trim"), Number(ship, "DraftNow"), Number(ship, "WaterInside")); }

        // BDArmory must not add armor by the part's box, which also changes with her heading
        static void Weight(Vessel v, PartModule ship, string when, Report.Result result)
        {
            double tons = v.GetTotalMass() - Number(ship, "WaterInside"), should = Number(ship, "weight");
            result.Notes.Add(string.Format("{0}: she weighs {1:0} t without the water inside", when, tons));
            if (Math.Abs(tons - should) > should * .01) result.Fail(when + ": weighs " + tons.ToString("0") + " t instead of " + should.ToString("0"));
        }

        // how much game time passes in a second, pictures a second
        static IEnumerator Pace(float seconds, string what, Report.Result result, Action alive)
        {
            float real = Time.realtimeSinceStartup, game = Time.time; int frames = Time.frameCount;
            while (Time.realtimeSinceStartup - real < seconds) { alive(); yield return null; }
            real = Time.realtimeSinceStartup - real;
            result.Notes.Add(string.Format("{0}: {1:0} pictures a second, the game runs at {2:0} % of real speed", what, (Time.frameCount - frames) / real, 100 * (Time.time - game) / real));
        }

        // ---- floats and drives

        // type = ship floats.  on = kerbachTest_ship; out = metres east of the runway
        public static IEnumerator Floats(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            yield return Launch(node, Path.Combine(report.Folder, "ship.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v); float draft = Number(ship, "draft");

            // afloat: a minute by herself, the last 20 s count
            double high = double.MinValue, low = double.MaxValue; float began = Time.time, lean = 0, shake = 0;
            while (Time.time - began < 60)
            {
                alive(); if (Lost(v, "afloat", result)) yield break;
                if (Time.time - began > 40) { double d = Number(ship, "DraftNow"); high = Math.Max(high, d); low = Math.Min(low, d); shake = Mathf.Max(shake, ship.part.rb.angularVelocity.magnitude * Mathf.Rad2Deg); }
                lean = Mathf.Max(lean, Mathf.Abs(Number(ship, "List")));
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(string.Format("afloat: {0}, bobs {1:0.0} cm, turns at most {2:0.000} degrees/s, listed at most {3:0.0}, situation {4}, drifts {5:0.00} m/s", How(ship), (high - low) * 100, shake, lean, v.situation, v.srfSpeed));
            Weight(v, ship, "afloat", result);
            if (!v.Splashed) result.Fail("KSP does not count her as splashed");
            if (high - low > .05 || shake > .05f) result.Fail("does not lie still");
            if (lean > 3) result.Fail("lists " + lean.ToString("0.0") + " degrees undamaged");
            if (Math.Abs(Number(ship, "DraftNow") - draft) > .2) result.Fail("lies " + (Number(ship, "DraftNow") - draft).ToString("0.00") + " m deeper than she should");
            yield return FlightTests.Screen(report, result, "ship_afloat");
            yield return Pace(10, "afloat", result, alive);
            result.Notes.Add("the ship's own code without the outer water: " + Number(ship, "StepCost").ToString("0.000") + " ms a physics step");
            report.Write();

            // under way, then hard to starboard
            float course = TankTests.Heading(v), next = 0; string track = ""; began = Time.time; Reach.Set(ship, "throttle", 1f);
            while (Time.time - began < 240)
            {
                alive(); if (Lost(v, "under way", result)) yield break;
                if (Time.time - began >= next) { next += 30; track += string.Format("{0}{1:0} s: {2:0.0} m/s", track == "" ? "" : " | ", Time.time - began, v.srfSpeed); }
                yield return new WaitForFixedUpdate();
            }
            float off = Mathf.DeltaAngle(course, TankTests.Heading(v));
            result.Notes.Add(string.Format("full power: {0}; {1:0.0} degrees off her course; outside KSP about 15.5 m/s after 5 minutes", track, off));
            if (v.srfSpeed < 12 || v.srfSpeed > 19) result.Fail("makes " + v.srfSpeed.ToString("0.0") + " m/s after 4 minutes, 12 to 19 expected");
            if (Mathf.Abs(off) > 5) result.Fail("does not hold her course");
            yield return FlightTests.Screen(report, result, "ship_under_way");
            course = TankTests.Heading(v); Reach.Set(ship, "steer", 1f); lean = 0;
            for (began = Time.time; Time.time - began < 40;) { alive(); if (Lost(v, "turning", result)) yield break; lean = Mathf.Max(lean, Mathf.Abs(Number(ship, "List"))); yield return new WaitForFixedUpdate(); }
            float turned = Mathf.DeltaAngle(course, TankTests.Heading(v));
            result.Notes.Add(string.Format("rudder to starboard for 40 s: {0:0} degrees to starboard, listed at most {1:0.0}", turned, lean));
            Weight(v, ship, "after the turn", result);
            if (turned < 5) result.Fail("does not turn to starboard");
            if (lean > 15) result.Fail("lists " + lean.ToString("0") + " degrees in a turn");
            Tests.LogProblems(report, errors, result);
        }

        // ---- aircraft on the deck

        // type = ship deck.  on, out as above; craft = path of an aircraft (only read); speed = m/s over the deck when it lands (25)
        public static IEnumerator Deck(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; string plane = Crowd.Copies(node, report)[0];
            yield return Launch(node, Path.Combine(report.Folder, "ship.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v); Transform frame = Frame(ship);
            for (float from = Time.time; Time.time - from < 15;) { alive(); yield return new WaitForFixedUpdate(); }
            float top = Top(ship), length = Number(ship, "length");
            result.Notes.Add("the deck's collision shape lies " + top.ToString("0.00") + " m over the keel");
            if (Mathf.Abs(top - 21.6f) > .1f) { result.Fail("test: no flight deck where it should be"); yield break; }

            var all = new List<Vessel> { v };
            yield return Crowd.Bring(plane, v.latitude, v.longitude, 120, all, result, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel air = all[1]; int count = air.parts.Count;
            air.ActionGroups.SetGroup(KSPActionGroup.Gear, true); air.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); air.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            result.Notes.Add(string.Format("aircraft {0}: {1:0.0} t, {2} parts", air.GetName(), air.GetTotalMass(), count));
            yield return Crowd.Hold(all, 6, alive);                                     // until the wheels are down
            if (Lost(v, "while the aircraft was made", result)) yield break;

            // parked on the ship at rest, then while she gets under way
            yield return Onto(air, ship, top, length * .1f, .15f, Vector3.zero, alive);
            yield return Stay(air, ship, top, count, 20, "parked, ship at rest", .5f, result, alive);
            if (result.Problems.Count > 0) { yield return FlightTests.Screen(report, result, "ship_deck"); yield break; }
            yield return FlightTests.Screen(report, result, "ship_deck");
            Reach.Set(ship, "throttle", 1f);
            yield return Stay(air, ship, top, count, 60, "parked, ship gets under way", 2, result, alive);
            if (result.Problems.Count > 0) yield break;
            report.Write();

            // lands: over the stern, sinking 2 m/s, brakes on
            float speed = FlightTests.Number(node, "speed", 25);
            yield return Onto(air, ship, top, -length * .42f, 1.5f, new Vector3(0, speed, 2), alive);
            float began = Time.time, stopped = -1, lowest = 99; Vector3 at = Vector3.zero;
            while (Time.time - began < 15)
            {
                alive(); if (Lost(v, "landing", result)) yield break;
                if (air == null || air.state == Vessel.State.DEAD) { result.Fail("landing: the aircraft was destroyed"); yield break; }
                at = frame.InverseTransformPoint(air.CoM); lowest = Mathf.Min(lowest, -at.z - top);
                if (stopped < 0 && Time.time - began > 1 && Past(air, ship) < .3f) stopped = Time.time - began;
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(string.Format("landing at {0:0} m/s over the deck of a ship at {1:0.0} m/s: {2}, now {3:0} m from her middle and {4:0.0} m off the centre line, middle of the aircraft never lower than {5:0.0} m over the deck, {6} of {7} parts left",
                speed, v.srfSpeed, stopped < 0 ? "still rolling after 15 s" : "stopped after " + stopped.ToString("0.0") + " s", at.y, at.x, lowest, air.parts.Count, count));
            if (lowest < 0) result.Fail("the aircraft went through the deck or over its edge");
            if (air.parts.Count < count) result.Fail("the aircraft lost " + (count - air.parts.Count) + " parts when it landed");
            if (stopped < 0) result.Fail("the aircraft did not stop on the deck");
            yield return FlightTests.Screen(report, result, "ship_landed");
            yield return Pace(10, "ship under way with one aircraft", result, alive);
            Tests.LogProblems(report, errors, result);
        }

        // height over the keel of what a ray from above meets on the centre line
        static float Top(PartModule ship)
        {
            Transform f = Frame(ship);
            foreach (RaycastHit hit in Physics.RaycastAll(f.TransformPoint(new Vector3(0, 0, -60)), f.TransformDirection(Vector3.forward), 80).OrderBy(h => h.distance))
                if (hit.collider.GetComponentInParent<Part>() == ship.part) return -f.InverseTransformPoint(hit.point).z;
            return -1;
        }

        static Vector3 Move(Vessel v) { return v.rootPart.rb.velocity; }
        // speed of the aircraft over the deck
        static float Past(Vessel air, PartModule ship) { return (Move(air) - ship.part.rb.GetPointVelocity(air.CoM)).magnitude; }

        // Sets it on the deck, nose ahead. y: metres ahead of the ship's middle; clear: its lowest point over the deck; over: its speed in the hull's axes, z down
        static IEnumerator Onto(Vessel air, PartModule ship, float top, float y, float clear, Vector3 over, Action alive)
        {
            Transform f = Frame(ship);
            for (int i = 0; i < 6; i++)
            {
                alive(); air.IgnoreGForces(20);
                air.SetRotation(ship.vessel.ReferenceTransform.rotation * Quaternion.Inverse(air.ReferenceTransform.rotation) * air.vesselTransform.rotation);
                float lowest = float.MaxValue;
                foreach (Collider c in air.parts.SelectMany(p => p.GetComponentsInChildren<Collider>())) if (c.enabled && !c.isTrigger) lowest = Mathf.Min(lowest, Low(c, f));
                // wheels hang lower than their collision shapes: KSP's wheel is a ray
                foreach (WheelCollider w in air.parts.SelectMany(p => p.GetComponentsInChildren<WheelCollider>())) lowest = Mathf.Min(lowest, -f.InverseTransformPoint(w.transform.TransformPoint(w.center)).z - w.radius - w.suspensionDistance);
                Vector3 now = f.InverseTransformPoint(air.CoM), want = new Vector3(0, y, now.z + lowest - top - clear);
                air.SetPosition(air.vesselTransform.position + f.TransformDirection(want - now));
                air.SetWorldVelocity((Vector3d)(ship.part.rb.GetPointVelocity(f.TransformPoint(want)) + f.TransformDirection(over)));
                foreach (Part p in air.parts) if (p.rb != null) p.rb.angularVelocity = ship.part.rb.angularVelocity;
                yield return new WaitForFixedUpdate();
            }
        }

        static float Low(Collider c, Transform f)
        {
            Bounds b = c.bounds; float low = float.MaxValue;
            for (int i = 0; i < 8; i++) low = Mathf.Min(low, -f.InverseTransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))).z);
            return low;
        }

        static IEnumerator Stay(Vessel air, PartModule ship, float top, int count, float seconds, string what, float may, Report.Result result, Action alive)
        {
            Transform f = Frame(ship);
            for (float from = Time.time; Time.time - from < 4;) { alive(); yield return new WaitForFixedUpdate(); }        // it settles on its wheels
            if (air == null || air.state == Vessel.State.DEAD) { result.Fail(what + ": the aircraft was destroyed"); yield break; }
            Vector3 stood = f.InverseTransformPoint(air.CoM); float jump = 0, far = 0;
            for (float from = Time.time; Time.time - from < seconds;)
            {
                alive(); if (Lost(ship.vessel, what, result)) yield break;
                if (air == null || air.state == Vessel.State.DEAD) { result.Fail(what + ": the aircraft was destroyed"); yield break; }
                Vector3 now = f.InverseTransformPoint(air.CoM) - stood; jump = Mathf.Max(jump, Mathf.Abs(now.z)); far = Mathf.Max(far, new Vector2(now.x, now.y).magnitude);
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(string.Format("{0} for {1:0} s: slid {2:0.00} m, rose or sank {3:0.00} m, {4} of {5} parts left, ship at {6:0.0} m/s, aircraft counts as {7}", what, seconds, far, jump, air.parts.Count, count, ship.vessel.srfSpeed, air.situation));
            if (far > may) result.Fail(what + ": slid " + far.ToString("0.0") + " m over the deck");
            if (jump > .5f) result.Fail(what + ": jumps on the deck or sinks into it");
            if (air.parts.Count < count) result.Fail(what + ": the aircraft lost parts");
        }

        // ---- hits and sinking

        // type = ship hits.  on, out as above; charge = part with BDArmory's warhead | port or starboard | metres ahead of her middle | metres over the keel, each set off in turn;
        // then sink = port or bow, by the ship's own torpedoes without a weapon; seconds = longest wait for her to go
        public static IEnumerator Hits(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; var charges = node.GetValues("charge").Select(l => l.Split('|').Select(w => w.Trim()).ToArray()).ToList();
            PartModule plain = Reach.Module(Named(node.GetValue("on")).partPrefab, Module); float keel = Number(plain, "keel"), beam = Number(plain, "beam");
            yield return Launch(node, Path.Combine(report.Folder, "ship_hits.craft"), craft =>
            {
                foreach (string[] c in charges)
                    Tests.Hang(craft, Named(c[0]), new Vector3((c[1] == "port" ? -1 : 1) * (beam / 2 + .4f), float.Parse(c[2], CultureInfo.InvariantCulture), keel - float.Parse(c[3], CultureInfo.InvariantCulture)), Quaternion.identity, null, null);
            }, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), tracker = Reach.Module(ship.part, "HitpointTracker"); Transform f = Frame(ship);
            if (tracker == null) { result.Fail("the ship has no HitpointTracker"); yield break; }
            for (float from = Time.time; Time.time - from < 15;) { alive(); yield return new WaitForFixedUpdate(); }
            result.Notes.Add(string.Format("{0:0} hit points", Number(tracker, "Hitpoints")));
            var strikes = (IList)Reach.Get(ship, "Strikes");

            foreach (string[] c in charges)
            {
                string what = string.Join(" ", c); float along = float.Parse(c[2], CultureInfo.InvariantCulture); bool port = c[1] == "port";
                Part charge = v.parts.Where(p => p != ship.part && p.partInfo == Named(c[0])).OrderBy(p => Vector3.Distance(p.transform.position, f.TransformPoint(new Vector3((port ? -1 : 1) * beam / 2, along, -float.Parse(c[3], CultureInfo.InvariantCulture))))).FirstOrDefault();
                PartModule warhead = charge == null ? null : Reach.Module(charge, "BDExplosivePart");
                if (warhead == null) { result.Fail(what + ": test: no such charge, or one without BDExplosivePart"); continue; }
                int before = strikes.Count; Vector3 at = f.InverseTransformPoint(charge.transform.position);
                Reach.Set(warhead, "Armed", true);
                // not looked up in BDArmory's own code: whichever of these names it has
                string set = new[] { "DetonateIfPossible", "Detonate", "DetonateEvent" }.FirstOrDefault(n => warhead.GetType().GetMethod(n, Type.EmptyTypes) != null);
                if (set == null) { result.Fail(what + ": test: BDExplosivePart has none of the methods this test knows; look its name up and add it here"); yield break; }
                Reach.Call(warhead, set);
                for (float from = Time.time; Time.time - from < 4;) { alive(); if (Lost(v, what, result)) yield break; yield return new WaitForFixedUpdate(); }
                if (strikes.Count == before) { result.Fail(what + ": BDArmory reported no explosion on the hull"); continue; }
                for (int i = before; i < strikes.Count; i++)
                {
                    object s = strikes[i];
                    result.Notes.Add(string.Format("{0}: {1}, {2:0} kg TNT, {3:0.0} m away, {4} {5:0} m ahead, {6:0.0} m over the keel, hole {7:0.0} x {8:0.0} m, {9} compartments", what, Reach.Get(s, "Kind"), Number(s, "Tnt"), Number(s, "Away"), (bool)Reach.Get(s, "Starboard") ? "starboard" : "port", Number(s, "Along"), Number(s, "Height"), Number(s, "Wide"), Number(s, "Tall"), Reach.Get(s, "Opened")));
                }
                object first = strikes[before];
                if ((bool)Reach.Get(first, "Starboard") == port) result.Fail(what + ": the hole is on the wrong side");
                if (Mathf.Abs(Number(first, "Along") - at.y) > 3 || Mathf.Abs(Number(first, "Height") + at.z) > 6) result.Fail(what + ": the hole is not where the charge was (" + at.y.ToString("0") + " m ahead, " + (-at.z).ToString("0") + " m over the keel)");
                if (Number(first, "Tnt") < 20) result.Fail(what + ": the charge's strength was not read");
                if (strikes.Count - before > 3) result.Fail(what + ": one explosion was counted " + (strikes.Count - before) + " times");
                if (Number(tracker, "Hitpoints") < 1000) result.Fail(what + ": the hit points run out");
            }
            for (float from = Time.time; Time.time - from < 40;) { alive(); if (Lost(v, "after the charges", result)) yield break; yield return new WaitForFixedUpdate(); }
            result.Notes.Add("40 s later: " + How(ship)); yield return FlightTests.Screen(report, result, "ship_hit");
            if (charges.Count > 0 && Number(ship, "WaterInside") < 50) result.Fail("no water comes in");
            report.Write();

            string way = node.GetValue("sink"); if (string.IsNullOrEmpty(way)) yield break;
            Reach.Set(ship, "hurry", 60f); Reach.Call(ship, "MendEvent"); Reach.Call(ship, way == "bow" ? "BowEvent" : "PortEvent");
            float limit = FlightTests.Number(node, "seconds", 400), began = Time.time, next = 0, deep = Number(ship, "depth") + 25; string track = ""; bool under = false; int shots = 0, tipped = 0;
            while (Time.time - began < limit && !under)
            {
                alive();
                if (v == null || v.state == Vessel.State.DEAD || Ship(v) == null) { result.Notes.Add("KSP removed her after " + (Time.time - began).ToString("0") + " s"); break; }
                if (Time.time - began >= next)
                {
                    next += 20; track += string.Format("{0}{1:0} s: {2}", track == "" ? "" : " | ", Time.time - began, How(ship));
                    if (shots < 6 && next % 60 < 1) { shots++; yield return FlightTests.Screen(report, result, "ship_sinking_" + shots); }
                }
                if (tipped < 3 && Mathf.Abs(Number(ship, "List")) > new[] { 15, 40, 90 }[tipped]) { tipped++; yield return FlightTests.Screen(report, result, "ship_capsizing_" + tipped); }
                under = Number(ship, "DraftNow") > deep && v.altitude < -15;
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add("sinking: " + track); result.Notes.Add(under ? "under after " + (Time.time - began).ToString("0") + " s (outside KSP about 150 s after five torpedoes to port)" : "still there after " + limit.ToString("0") + " s");
            if (!under && v != null && v.state != Vessel.State.DEAD && way != "bow") result.Fail("does not sink");
            Tests.LogProblems(report, errors, result);
        }
    }
}
