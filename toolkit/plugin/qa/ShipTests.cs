// A ship made of one part: floats, drives, carries aircraft on its deck and below, takes real hits, burns and sinks; and the ship designer in the hangar. For the designed ship (../shippart) and the trial before it (../shiptest). The plugins are reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class ShipTests
    {
        const string Module = "KerbachShip or KerbachTestShip";
        static PartModule Any(Part p, params string[] names) { return names.Select(n => Reach.Module(p, n)).FirstOrDefault(m => m != null); }
        static PartModule Ship(Part p) { return Any(p, "KerbachShip", "KerbachTestShip"); }
        static PartModule Hangar(Part p) { return Any(p, "KerbachShipHangar", "KerbachTestHangar"); }
        static PartModule Parking(Part p) { return Any(p, "KerbachShipParking", "KerbachTestParking"); }
        static PartModule Fire(Part p) { return Any(p, "KerbachShip", "KerbachTestFire"); }
        // "Mend", "Port": five torpedoes, "Bow": torn open on both sides. The trial ship has buttons for them
        static void Order(PartModule ship, string what)
        {
            if (ship.moduleName != "KerbachShip") { Reach.Call(ship, what + "Event"); return; } if (what == "Mend") { Reach.Call(ship, "Mend"); return; } float l = Number(ship, "length") / 250;
            foreach (float y in what == "Bow" ? new[] { 110f, 90f, 70f, 50f } : new[] { -60f, -25f, 10f, 45f, 75f }) { Reach.Call(ship, "Torpedo", false, y * l); if (what == "Bow") Reach.Call(ship, "Torpedo", true, y * l); }
        }
        // design = a ready-made ship's name, then changes if wanted: "Essex | sty:jp side:none". Nothing: the part's own
        // Other kinds of ship begin with the kind: "kind:dd Fletcher | sty:jp". Without a ready-made ship's name the line is a whole design.
        static readonly Dictionary<string, string> Kinds = new Dictionary<string, string> { { "kind:dd", "DestroyerDesign" }, { "kind:sub", "SubDesign" } };
        static string Design(string line)
        {
            Type of = WindowTests.Find("ShipDesign"); string[] w = line.Split('|'); string key = w[0].Trim().Split(' ')[0], named; if (key.StartsWith("kind:"))
            {
                string ship = w[0].Trim().Substring(key.Length).Trim(); if (ship.IndexOf(':') < 0 && Kinds.TryGetValue(key, out named)) ship = Reach.CallStatic(WindowTests.Find(named), "Of", ship).ToString();
                return (string)Reach.Get(Plan((ship.StartsWith("kind:") ? "" : key + " ") + ship + (w.Length < 2 ? "" : " " + w[1].Trim())), "line");
            }
            string text = Reach.CallStatic(of, "Of", w[0].Trim()).ToString(); return w.Length < 2 ? text : Reach.CallStatic(of, "Parse", text + " " + w[1].Trim()).ToString();
        }
        // a picture's name with the ready-made ship's in it, so that two ships in one run don't overwrite each other's: ship_hit_V_class
        static string Named(ConfigNode node, string picture) { string w = (node.GetValue("design") ?? "").Split('|')[0].Trim(); if (w.StartsWith("kind:")) w = w.IndexOf(' ') < 0 ? "" : w.Substring(w.IndexOf(' ')).Trim(); return w == "" || w.IndexOf(':') >= 0 ? picture : picture + "_" + w.Replace(' ', '_'); }
        // a design worked out: weight, keel, deck, cost, beam
        static object Plan(string design) { return Reach.Call(Reach.CallStatic(WindowTests.Find("ShipKind"), "Of", design), "Plan", design); }
        // the same of the ship that a test is about: by its design, or the part's own
        static object Plain(ConfigNode node) { return node.HasValue("design") ? Plan(Design(node.GetValue("design"))) : Ship(Named(node.GetValue("on")).partPrefab); }
        static float Number(object of, string name) { return Convert.ToSingle(Reach.Get(of, name), CultureInfo.InvariantCulture); }
        static Transform Frame(PartModule ship) { return (Transform)Reach.Get(ship, "HullFrame"); }
        static PartModule Ship(Vessel v) { return v == null ? null : v.parts.Select(p => Ship(p)).FirstOrDefault(m => m != null); }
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
            if (node.HasValue("design")) { ConfigNode own = craft.GetNode("PART").AddNode("MODULE"); own.AddValue("name", "KerbachShip"); own.AddValue("isEnabled", "True"); own.AddValue("design", Design(node.GetValue("design"))); }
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
            float draft = Number(ship, "DraftHere"); result.Notes.Add(string.Format("the sea weighs {0:0.000} t/m3 here, so she should lie {1:0.00} m deep", v.mainBody.oceanDensity, draft));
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

        // ---- the designer in the hangar

        // type = ship designer.  on = the ship; design = as in Design, each in turn: her weight, price and shape must follow. Then undo, the window, and a craft saved and loaded
        public static IEnumerator Designer(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor(); int errors = report.ErrorCount; AvailablePart info = Named(node.GetValue("on")); string file = Path.Combine(report.Folder, "ship_designer.craft"); Type designer = WindowTests.Find("ShipDesigner"); object window = Reach.Static(designer, "Window");
            Func<Part> root = () => EditorLogic.fetch.ship.parts.FirstOrDefault(p => p.partInfo.name == info.name); Func<PartModule> ship = () => root() == null ? null : Ship(root());
            Tests.OnePartCraft(info, Quaternion.AngleAxis(90, Vector3.right)).Save(file); EditorLogic.LoadShipFromFile(file); for (int i = 0; i < 300 && root() == null; i++) yield return null;
            if (ship() == null) { result.Fail("the ship did not load in the hangar"); yield break; }
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 5 && !(bool)Reach.Get(window, "open");) yield return null;
            if (!(bool)Reach.Get(window, "open")) result.Fail("the window did not open by itself"); yield return ShapeTests.Settle(alive); yield return WindowTests.Shoot(report, result, "ship_window", errors); errors = report.ErrorCount;
            float real = Time.realtimeSinceStartup; int frames = Time.frameCount; while (Time.realtimeSinceStartup - real < 3) yield return null; result.Notes.Add(string.Format("window open: {0:0} pictures a second", (Time.frameCount - frames) / (Time.realtimeSinceStartup - real)));
            Reach.Set(window, "open", false); string was = (string)Reach.Get(ship(), "design"), before = was; int n = 0;
            foreach (string line in node.GetValues("design"))
            {
                alive(); string text = Design(line); before = (string)Reach.Get(ship(), "design"); real = Time.realtimeSinceStartup; Reach.Call(ship(), "Take", text, (string)Reach.Get(ship(), "paint")); float took = Time.realtimeSinceStartup - real;
                yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive); Part p = root(); if (p == null) { result.Fail(line + ": the ship is gone"); yield break; }
                object figures = Plan(text); float should = Number(figures, "weight"), price = Number(figures, "cost"), dry, fuel, cost = EditorLogic.fetch.ship.GetShipCosts(out dry, out fuel), mass = EditorLogic.fetch.ship.GetShipMass(out dry, out fuel); int guns = EditorLogic.fetch.ship.parts.Count(x => Reach.Module(x, "KerbachDesignedGun") != null), wanted = ((ICollection)Reach.Get(figures, "DeckGuns")).Count; if (guns != wanted) result.Fail(line + ": " + guns + " guns on deck instead of " + wanted); Bounds box = new Bounds(p.transform.position, Vector3.zero); foreach (Renderer r in p.FindModelComponents<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) box.Encapsulate(r.bounds);
                result.Notes.Add(string.Format("{0}: {1:0} t, costs {2:0}, {3:0} x {4:0} x {5:0} m, {6} collision shapes, built in {7:0} ms", line, mass, cost, box.size.x, box.size.y, box.size.z, p.FindModelComponents<Collider>().Count(), took * 1000));
                if ((string)Reach.Get(ship(), "design") != text) result.Fail(line + ": she has another design"); if (Mathf.Abs(mass / should - 1) > .01f) result.Fail(string.Format("{0}: weighs {1:0} t instead of {2:0}", line, mass, should)); if (Mathf.Abs(cost / price - 1) > .02f) result.Fail(string.Format("{0}: costs {1:0} instead of {2:0}", line, cost, price));
                if (Mathf.Max(box.size.x, box.size.z) < Number(ship(), "length") * .95f) result.Fail(line + ": shorter than her design"); yield return WindowTests.Shoot(report, result, "ship_design_" + ++n, errors); errors = report.ErrorCount;
                Views(p, Path.Combine(report.Folder, "ship_views_" + n + ".jpg"));
            }
            string last = (string)Reach.Get(ship(), "design"); if (last != before)
            {
                Reach.CallStatic(designer, "Open", root()); ((Action)Reach.Get(window, "undo"))(); yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
                if (ship() == null || (string)Reach.Get(ship(), "design") != before) result.Fail("one undo does not give the design before"); else { Reach.Call(ship(), "Take", last, (string)Reach.Get(ship(), "paint")); yield return ShapeTests.Settle(alive); }
            }
            if (ship() != null && last != was) { Reach.CallStatic(designer, "Open", root()); yield return ShapeTests.Settle(alive); yield return WindowTests.Shoot(report, result, "ship_window_last", errors); errors = report.ErrorCount; Reach.Set(window, "open", false); }
            if (ship() != null) { EditorLogic.fetch.ship.SaveShip().Save(file); EditorLogic.LoadShipFromFile(file); yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive); if (ship() == null || (string)Reach.Get(ship(), "design") != last) result.Fail("saved and loaded, she has another design"); else result.Notes.Add("saved and loaded: the same design"); }
            // paint = a paint; each in turn, for a look by eye
            foreach (string coat in node.GetValues("paint"))
            {
                alive(); if (ship() == null) break; Reach.Call(ship(), "Take", (string)Reach.Get(ship(), "design"), coat); yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
                if (ship() == null || (string)Reach.Get(ship(), "paint") != coat) { result.Fail(coat + ": she has another paint"); break; }
                Views(root(), Path.Combine(report.Folder, "ship_paint_" + coat.Replace(' ', '_') + ".jpg")); result.Notes.Add("painted: " + coat);
            }
            Tests.LogProblems(report, errors, result);
        }

        // from ahead, a quarter, abeam, above; then the island from near by, twice, a little apart
        static void Views(Part p, string file)
        {
            var near = new Vector3(14, 0, -24); Photo.Views(new List<Part> { p }, file, new List<Photo.View> { new Photo.View { From = new Vector3(0, 1, -.12f) }, new Photo.View { From = new Vector3(.8f, .7f, -.45f) }, new Photo.View { From = new Vector3(1, 0, -.1f) }, new Photo.View { From = new Vector3(0, .01f, -1) },
                new Photo.View { From = new Vector3(1, .6f, -.4f), At = near, Distance = 70 }, new Photo.View { From = new Vector3(1, .62f, -.4f), At = near, Distance = 72 } });
        }

        // ---- floats and drives

        // type = ship floats.  on = the ship; design = as in Design, for the designed ship; out = metres east of the runway
        public static IEnumerator Floats(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            yield return Launch(node, Path.Combine(report.Folder, "ship.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v); float draft = Number(ship, "DraftHere");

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
            if (!v.Splashed || v.situation != Vessel.Situations.SPLASHED) result.Fail("KSP does not count her as splashed");
            if (high - low > .05 || shake > .05f) result.Fail("does not lie still");
            if (lean > 3) result.Fail("lists " + lean.ToString("0.0") + " degrees undamaged");
            if (Math.Abs(Number(ship, "DraftNow") - draft) > .1) result.Fail("lies " + (Number(ship, "DraftNow") - draft).ToString("0.00") + " m deeper than she should");
            yield return FlightTests.Screen(report, result, Named(node, "ship_afloat"));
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
            result.Notes.Add(string.Format("full power: {0}; {1:0.0} degrees off her course", track, off)); float expect = FlightTests.Number(node, "expect", 15.5f);      // 250 m: 16.3 outside KSP; 330 m: 15.6
            if (Math.Abs(v.srfSpeed / expect - 1) > .23) result.Fail(string.Format("makes {0:0.0} m/s after 4 minutes, about {1:0.0} expected", v.srfSpeed, expect));
            if (Mathf.Abs(off) > 5) result.Fail("does not hold her course");
            yield return FlightTests.Screen(report, result, Named(node, "ship_under_way"));
            course = TankTests.Heading(v); Reach.Set(ship, "steer", 1f); lean = 0;
            for (began = Time.time; Time.time - began < 40;) { alive(); if (Lost(v, "turning", result)) yield break; lean = Mathf.Max(lean, Mathf.Abs(Number(ship, "List"))); yield return new WaitForFixedUpdate(); }
            float turned = Mathf.DeltaAngle(course, TankTests.Heading(v));
            result.Notes.Add(string.Format("rudder to starboard for 40 s: {0:0} degrees to starboard, listed at most {1:0.0}", turned, lean));
            Weight(v, ship, "after the turn", result);
            if (turned < 5) result.Fail("does not turn to starboard");
            if (lean > 15) result.Fail("lists " + lean.ToString("0") + " degrees in a turn");
            Tests.LogProblems(report, errors, result);
        }

        // ---- speed from real power

        // type = ship speed.  on, out as above; expect = m/s at full power that the simulation outside KSP gives; real = m/s of real ships with that weight and power
        public static IEnumerator Speed(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; float expect = FlightTests.Number(node, "expect", 17.4f), real = FlightTests.Number(node, "real", 16.6f);
            yield return Launch(node, Path.Combine(report.Folder, "ship_speed.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), water = Reach.Module(ship.part, "KerbachWater"); string home = water.GetType().Assembly.GetName().Name;
            result.Notes.Add("water physics come from " + home + ".dll"); if (home != "KerbachWater") result.Fail("the water physics come from " + home + ".dll, not from a plugin of their own");
            for (float from = Time.time; Time.time - from < 20;) { alive(); if (Lost(v, "afloat", result)) yield break; yield return new WaitForFixedUpdate(); }
            Weight(v, ship, "afloat", result); float trim = Number(ship, "Trim"), course = TankTests.Heading(v);
            if (Math.Abs(Number(ship, "DraftNow") - Number(ship, "DraftHere")) > .1) result.Fail("does not lie on her draft: " + How(ship)); result.Notes.Add("afloat: " + How(ship) + ", KSP says " + v.situation);

            // full power until she gains less than 2 cm/s in 30 s
            string track = ""; float began = Time.time, next = 0, last = -1, deep = 0; Reach.Set(ship, "throttle", 1f);
            while (Time.time - began < 720)
            {
                alive(); if (Lost(v, "under way", result)) yield break;
                deep = Mathf.Max(deep, Mathf.Abs(Number(ship, "Trim") - trim));
                if (Time.time - began >= next)
                {
                    next += 30; float now = (float)v.srfSpeed; track += string.Format("{0}{1:0} s: {2:0.00}", track == "" ? "" : " | ", Time.time - began, now);
                    if (Time.time - began > 200 && now - last < .02f) break; last = now;
                }
                yield return new WaitForFixedUpdate();
            }
            float top = (float)v.srfSpeed, off = Mathf.DeltaAngle(course, TankTests.Heading(v)); object push = Reach.Get(water, "Push");
            result.Notes.Add(string.Format("full power, m/s: {0}", track));
            result.Notes.Add(string.Format("top speed {0:0.00} m/s ({1:0.0} knots); outside KSP {2:0.0}, real ships {3:0.0}", top, top / .5144f, expect, real));
            result.Notes.Add(string.Format("thrust {0:0} kN; the water's friction and shape {1:0} kN, waves {2:0} kN; the rest is air: {3:0} kN", Number(ship, "Thrust"), Number(push, "friction"), Number(push, "waves"), Number(ship, "Thrust") - Number(push, "friction") - Number(push, "waves")));
            result.Notes.Add(string.Format("trim changed by at most {0:0.00} degrees, {1:0.0} degrees off her course; KSP says {2}", deep, off, v.situation));
            if (Mathf.Abs(top / real - 1) > .1f) result.Fail(string.Format("{0:0.0} m/s is more than 10 % off the real ships' {1:0.0}", top, real));
            if (Mathf.Abs(top / expect - 1) > .05f) result.Fail(string.Format("{0:0.0} m/s is more than 5 % off the {1:0.0} found outside KSP", top, expect));
            if (Mathf.Abs(off) > 5) result.Fail("does not hold her course"); if (deep > 1) result.Fail("trims by " + deep.ToString("0.0") + " degrees under way");
            yield return FlightTests.Screen(report, result, Named(node, "ship_speed")); yield return Pace(10, "at full speed", result, alive); report.Write();

            // full astern until she stops
            double lat = v.latitude, lon = v.longitude; began = Time.time; Reach.Set(ship, "throttle", -1f); Transform f = Frame(ship); float stopped = -1;
            while (Time.time - began < 500)
            {
                alive(); if (Lost(v, "stopping", result)) yield break;
                if (f.InverseTransformDirection(v.GetSrfVelocity()).y <= 0) { stopped = Time.time - began; break; }
                yield return new WaitForFixedUpdate();
            }
            Reach.Set(ship, "throttle", 0f); double a = (v.latitude - lat) * Math.PI / 180, b = (v.longitude - lon) * Math.PI / 180 * Math.Cos(lat * Math.PI / 180), ran = Math.Sqrt(a * a + b * b) * v.mainBody.Radius;
            result.Notes.Add(stopped < 0 ? "full astern: still going ahead after 500 s" : string.Format("full astern: stopped after {0:0} s and {1:0} m, {2:0.0} ship's lengths", stopped, ran, ran / Number(ship, "length")));
            if (stopped < 0) result.Fail("does not stop");
            Tests.LogProblems(report, errors, result);
        }

        // ---- steadiness from weights and beam

        // type = ship stability.  on, out as above; loads = lines of ../shiptest/Loads.cs that this hull carries, the last may roll over; turn = metres she needs to turn about, 0: unknown
        // Each load: leaned 2 degrees by a known moment (that gives the metacentric height), let go, rolls timed; then each in a turn at full speed. Loads that roll over by themselves come last.
        public static IEnumerator Stability(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; float real = FlightTests.Number(node, "turn", 0);
            int[] loads = node.GetValue("loads").Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            yield return Launch(node, Path.Combine(report.Folder, "ship_stability.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v); Rigidbody body = ship.part.rb; Transform f = Frame(ship); int falls = -1;

            foreach (int load in loads)
            {
                Reach.Call(ship, "Carry", load); string name = (string)Reach.Get(ship, "LoadName"); float steady = Number(ship, "SteadyHere"), window = Number(ship, "WindowSteady");
                if (window < 0) { falls = load; continue; }
                yield return Wait(v, 40, name, result, alive); if (result.Problems.Count > 0) yield break;
                float mass = -f.InverseTransformPoint(body.worldCenterOfMass).z; Weight(v, ship, name, result);
                // not earlier: right after the launch her turning was still frozen, and it read 0 (probably that was why)
                if (load == loads[0]) { Vector3 inertia = body.inertiaTensor; result.Notes.Add(string.Format("KSP's turning inertia, as a radius over the beam: {0:0.00}; the simulation outside KSP takes 0.44", Mathf.Sqrt(Mathf.Min(inertia.x, inertia.y, inertia.z) / body.mass) / Number(ship, "beam"))); }
                if (Mathf.Abs(mass - Number(ship, "Mass")) > .05f) result.Fail(string.Format("{0}: her centre of mass lies {1:0.00} m over the keel instead of {2:0.00}", name, mass, Number(ship, "Mass")));
                float tons = (float)v.GetTotalMass(), moment = tons * steady * Mathf.Sin(2 * Mathf.Deg2Rad), level = Number(ship, "List"), sum = 0; int count = 0;
                Reach.Set(ship, "shifted", moment);
                for (float from = Time.time; Time.time - from < 120;) { alive(); if (Lost(v, name, result)) yield break; if (Time.time - from > 90) { sum += Number(ship, "List"); count++; } yield return new WaitForFixedUpdate(); }
                float leans = sum / count - level, found = moment / tons / Mathf.Sin(leans * Mathf.Deg2Rad); Reach.Set(ship, "shifted", 0f);
                float last = Number(ship, "List") - level, first = -1, second = -1;
                for (float from = Time.time; Time.time - from < 90 && second < 0;) { alive(); if (Lost(v, name, result)) yield break; float now = Number(ship, "List") - level; if (now * last < 0) { if (first < 0) first = Time.time; else second = Time.time; } last = now; yield return new WaitForFixedUpdate(); }
                result.Notes.Add(string.Format("{0}: {1:0} t x m lean her {2:0.00} degrees, metacentric height {3:0.00} m (her shape {4:0.00}, the designer {5:0.00}); {6}; draft {7:0.00} m", name, moment, leans, found, steady, window, second < 0 ? "no whole roll timed" : string.Format("rolls in {0:0} s", 2 * (second - first)), Number(ship, "DraftNow")));
                if (leans <= 0 || Mathf.Abs(found - window) > .25f) result.Fail(name + ": metacentric height " + found.ToString("0.00") + " m, the designer says " + window.ToString("0.00"));
                report.Write();
            }

            // the same loads in a turn at full speed
            foreach (int load in loads)
            {
                if (load == falls) continue;
                Reach.Call(ship, "Carry", load); string name = (string)Reach.Get(ship, "LoadName"); float outside = Number(ship, "FoundLean"), window = Number(ship, "WindowLean");
                Reach.Set(ship, "steer", 0f); Reach.Set(ship, "throttle", 1f); yield return Wait(v, 400, name + ", gaining speed", result, alive); if (result.Problems.Count > 0) yield break;
                float speed = (float)v.srfSpeed, course = TankTests.Heading(v), last = course, turned = 0, most = 0, aside = 0; double lat = v.latitude, lon = v.longitude; Reach.Set(ship, "steer", 1f);
                for (float from = Time.time; Time.time - from < 300;)
                {
                    alive(); if (Lost(v, name + ", turning", result)) yield break;
                    float now = TankTests.Heading(v); turned += Mathf.DeltaAngle(last, now); last = now; most = Mathf.Max(most, -Number(ship, "List"));
                    if (aside == 0 && turned >= 180) { double north = (v.latitude - lat) * Math.PI / 180 * v.mainBody.Radius, east = (v.longitude - lon) * Math.PI / 180 * Math.Cos(lat * Math.PI / 180) * v.mainBody.Radius; aside = (float)(east * Math.Cos(course * Math.PI / 180) - north * Math.Sin(course * Math.PI / 180)); }
                    yield return new WaitForFixedUpdate();
                }
                if (load == loads[0]) yield return FlightTests.Screen(report, result, "ship_turning");
                result.Notes.Add(string.Format("{0}: rudder hard to starboard at {1:0.0} m/s: leans at most {2:0.0} degrees to port, {3:0.0} at the end at {4:0.0} m/s; outside KSP {5:0.0}, the designer {6:0.0}; turned about {7}", name, speed, most, -Number(ship, "List"), v.srfSpeed, outside, window, aside == 0 ? "not in 300 s" : "after " + aside.ToString("0") + " m sideways"));
                if (Mathf.Abs(most - outside) > Mathf.Max(1, outside * .2f)) result.Fail(name + ": leans " + most.ToString("0.0") + " degrees in the turn, outside KSP " + outside.ToString("0.0"));
                if (load == loads[0] && real > 0 && Mathf.Abs(aside / real - 1) > .15f) result.Fail("turns about in " + aside.ToString("0") + " m, " + real.ToString("0") + " expected");
                report.Write();
            }

            if (falls >= 0)
            {
                Reach.Set(ship, "steer", 0f); Reach.Set(ship, "throttle", 0f); yield return Wait(v, 120, "slowing down", result, alive); if (result.Problems.Count > 0) yield break;
                Reach.Call(ship, "Carry", falls); string name = (string)Reach.Get(ship, "LoadName"); float began = Time.time, over = -1, most = 0; bool sunk = false;
                while (Time.time - began < 600)
                {
                    alive(); if (v == null || v.state == Vessel.State.DEAD || Ship(v) == null) { sunk = true; break; }
                    most = Mathf.Max(most, Mathf.Abs(Number(ship, "List"))); if (most > 45) { over = Time.time - began; break; }
                    yield return new WaitForFixedUpdate();
                }
                result.Notes.Add(string.Format("{0}: {1}", name, sunk ? "the ship was lost at a list of " + most.ToString("0") + " degrees" : over < 0 ? "after 600 s still at a list of " + most.ToString("0.0") + " degrees" : "leaned past 45 degrees after " + over.ToString("0") + " s"));
                if (most <= 45) result.Fail(name + ": does not roll over, the designer says she would");
                if (!sunk) yield return FlightTests.Screen(report, result, "ship_rolled_over");
            }
            Tests.LogProblems(report, errors, result);
        }

        static IEnumerator Wait(Vessel v, float seconds, string when, Report.Result result, Action alive)
        {
            for (float from = Time.time; Time.time - from < seconds;) { alive(); if (Lost(v, when, result)) yield break; yield return new WaitForFixedUpdate(); }
        }

        // ---- what one sees of her

        // heading and pitch: degrees, as KSP's free camera counts them, heading from her own course; far: metres
        // heading: the way the camera looks, clockwise from her own way: 0 from astern, -90 from starboard to port. Degrees that are still missing, from her hull and the camera's real place
        static float Aside(Vessel v, float heading)
        {
            Camera eye = FlightCamera.fetch.mainCamera; PartModule ship = Ship(v); if (eye == null || ship == null) return 0; Transform hull = Frame(ship); Vector3 up = v.upAxis, ahead = Vector3.ProjectOnPlane(hull.up, up), from = Vector3.ProjectOnPlane(eye.transform.position - hull.position, up);
            return ahead.sqrMagnitude < .01f ? 0 : Mathf.DeltaAngle(Vector3.SignedAngle(ahead, from, up), heading + 180);
        }
        static IEnumerator Shot(Report report, Report.Result result, string name, Vessel v, float heading, float pitch, float far)
        {
            FlightCamera c = FlightCamera.fetch; FlightCamera.SetModeImmediate(FlightCamera.Modes.FREE); c.SetDistanceImmediate(far); c.camHdg = (TankTests.Heading(v) + heading) * Mathf.Deg2Rad; c.camPitch = pitch * Mathf.Deg2Rad; GameEvents.onHideUI.Fire();
            // not SetMode: that takes some 20 s to change over, and meanwhile sets camHdg back in every picture
            // in free flight the camera's zero does not turn with the ship: see where it stands, and go on until it stands right
            for (int i = 0; i < 10; i++) yield return null; float sign = 1, off = Aside(v, heading);
            for (int n = 0; n < 5 && Mathf.Abs(off) > 4; n++) { c.camHdg += sign * off * Mathf.Deg2Rad; for (int i = 0; i < 15; i++) yield return null; float now = Aside(v, heading); if (Mathf.Abs(now) > Mathf.Abs(off)) sign = -sign; off = now; }
            if (Mathf.Abs(off) > 15) result.Notes.Add("PICTURE: the camera stands " + off.ToString("0") + " degrees beside its place for " + name);
            for (int i = 0; i < 30; i++) yield return null; yield return new WaitForEndOfFrame(); Photo.Screen(Path.Combine(report.Folder, name + ".jpg")); result.Pictures.Add(name + ".jpg"); GameEvents.onShowUI.Fire();
        }

        // type = ship looks.  on, out, design as above. The lines on deck from near and far, KSP's word for her, the foam at full speed and in a turn, flames, smoke, the smoke of a burnt-out wreck, hit marks, the anchor, and her place after a quicksave and quickload. Most of it is for the eye: look at the pictures
        public static IEnumerator Looks(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; string name = "looks_" + new string(node.GetValue("name").Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray()) + "_"; yield return Launch(node, Path.Combine(report.Folder, "ship_looks.craft"), null, result, report, alive); if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v); float from = Time.time, size = Number(ship, "length"); while (v.situation != Vessel.Situations.SPLASHED && Time.time - from < 40) { alive(); if (Lost(v, "afloat", result)) yield break; yield return new WaitForFixedUpdate(); }
            result.Notes.Add(string.Format("KSP says {0} {1:0} s after she was let go", v.situation, Time.time - from)); if (v.situation != Vessel.Situations.SPLASHED) result.Fail("afloat at rest, KSP says " + v.situation); yield return Wait(v, 5, "afloat", result, alive); if (v.situation != Vessel.Situations.SPLASHED) result.Fail("KSP went back to " + v.situation);
            Component show = ship.GetComponent("ShipEffects"); if (show == null) { result.Fail("she has no ShipEffects"); yield break; } if (Number(show, "Foam") > 0) result.Fail("foam round a ship at rest"); if (Number(show, "Burning") + Number(show, "Smoking") > 0) result.Fail("smoke from a sound ship");
            foreach (float far in new[] { .8f, 1.6f, 3.5f, 8 }) yield return Shot(report, result, name + "deck_" + (size * far).ToString("0") + "m", v, 60, 14, size * far);

            Reach.Set(ship, "throttle", 1f); yield return Wait(v, 150, "under way", result, alive); if (result.Problems.Count > 0) yield break; result.Notes.Add(string.Format("at {0:0.0} m/s: {1:0} triangles of foam", v.srfSpeed, Number(show, "Foam"))); if (Number(show, "Foam") < 50) result.Fail("no foam at speed");
            yield return Shot(report, result, name + "wake_quarter", v, 50, 18, size * 1.5f); yield return Shot(report, result, name + "wake_astern", v, 10, 25, size * 2.5f); yield return Shot(report, result, name + "wake_low", v, 130, 5, size * .9f); yield return Pace(8, "with foam", result, alive);
            Reach.Set(ship, "steer", 1f); yield return Wait(v, 45, "turning", result, alive); if (result.Problems.Count > 0) yield break; yield return Shot(report, result, name + "wake_turn", v, 10, 45, size * 3.5f); Reach.Set(ship, "steer", 0f);

            foreach (float fire in new[] { .2f, .9f })
            {
                Reach.Call(ship, "Try", Number(ship, "Left"), fire); yield return Wait(v, 20, "burning", result, alive); if (result.Problems.Count > 0) yield break; int places = (int)Number(show, "Burning"); result.Notes.Add(string.Format("fire {0:0.00}: burns in {1} places, {2} pictures of flames and smoke", Number(ship, "Fire"), places, (int)Number(show, "Drawn"))); if (places < 1 || Number(show, "Drawn") < 10) result.Fail("a fire of " + fire + " doesn't show");
                yield return Shot(report, result, name + "fire_" + (fire * 100).ToString("0"), v, 70, 8, size * 1.6f);
            }
            yield return Pace(8, "with foam, flames and smoke", result, alive); Reach.Call(ship, "Try", 0f, 0f); Reach.Set(ship, "throttle", 0f); yield return Wait(v, 25, "burnt out", result, alive); if (result.Problems.Count > 0) yield break;
            if (Number(show, "Burning") > 0 || Number(show, "Smoking") < 1) result.Fail("burnt out she should smoke without flames"); yield return Shot(report, result, name + "wreck", v, 70, 8, size * 1.6f);
            Reach.Call(ship, "Mend"); yield return Wait(v, 3, "mended", result, alive); if (Number(show, "Smoking") > 0) result.Fail("mended she still smokes"); report.Write();

            // hit marks: shots at her side, as BDArmory would report them, then the ship's own torpedo
            Type queue = WindowTests.Find("MarkQueue"); if (queue == null) result.Fail("no hit marks: KerbachMarks.dll is missing");
            else
            {
                Transform f = Frame(ship); var dice = new System.Random(3); int shots = 0; float deck = Number(ship, "deck"), beam = Number(ship, "beam"); float[] guns = { 12.7f, 20, 40, 127, 203 }; Func<string, int> count = n => Convert.ToInt32(Reach.Static(queue, n)); int laid = count("Laid"), flat = count("Flat"), missed = count("Missed"), dropped = count("Dropped");
                for (int i = 0; i < 600 && shots < 120; i++)
                {
                    Vector3 way = f.TransformDirection(new Vector3(-1, (float)dice.NextDouble() * .6f - .3f, .1f)).normalized, at = f.TransformPoint(new Vector3(beam / 2, ((float)dice.NextDouble() - .5f) * .8f * size, -deck * (.5f + .7f * (float)dice.NextDouble())));
                    foreach (RaycastHit hit in Physics.RaycastAll(at - way * 60, way, 120).OrderBy(h => h.distance)) { if (hit.collider.gameObject.GetComponentInParent<Part>() != ship.part) continue; shots++; int kind = new[] { 0, 1, 2, 3, 5 }[shots % 5]; Reach.CallStatic(queue, "Add", ship.part, hit.collider.transform, hit.point, way, hit.normal, Enum.ToObject(WindowTests.Find("Mark"), kind), guns[dice.Next(5)]); break; }
                }
                yield return new WaitForSeconds(3); laid = count("Laid") - laid; flat = count("Flat") - flat; missed = count("Missed") - missed; dropped = count("Dropped") - dropped; result.Notes.Add(string.Format("{0} shots at her side: {1} pieces of marks on the skin, {2} flat, {3} left out for want of skin, {4} dropped; slowest picture {5:0.0} ms", shots, laid, flat, missed, dropped, Reach.Static(queue, "Slowest")));
                if (shots < 60 || laid < shots * .8f || flat > 0 || missed > shots * .1f || dropped > 0) result.Fail("hit marks don't lie on her as they should"); Reach.Call(ship, "Torpedo", true, size * .1f); yield return Wait(v, 2, "hit", result, alive); Reach.Call(ship, "Mend");
                yield return Shot(report, result, name + "marks", v, -90, 6, size * .45f); yield return Shot(report, result, name + "marks_far", v, -90, 10, size * 1.2f); yield return Shot(report, result, name + "marks_low", v, -70, -6, size * .3f); report.Write();
            }

            // the anchor, then saved and loaded as she lies
            Reach.Set(ship, "throttle", 1f); yield return Wait(v, 60, "under way again", result, alive); if (result.Problems.Count > 0) yield break; double quick = v.srfSpeed; Reach.Set(ship, "anchored", true); from = Time.time; Reach.Set(ship, "throttle", 0f);
            while (!(bool)Reach.Get(ship, "Steady") && Time.time - from < 120) { alive(); if (Lost(v, "stopping", result)) yield break; yield return new WaitForFixedUpdate(); } result.Notes.Add(string.Format("anchor down at {0:0.0} m/s: still after {1:0} s", quick, Time.time - from)); if (!(bool)Reach.Get(ship, "Steady")) { result.Fail("the anchor does not stop her"); yield break; }
            yield return Wait(v, 15, "at anchor", result, alive); result.Notes.Add("at anchor: " + v.srfSpeed.ToString("0.000") + " m/s; to saving KSP says " + Reach.CallStatic(typeof(FlightGlobals), "ClearToSave")); if (v.srfSpeed > .1) result.Fail("at anchor she drifts");
            double lat = v.latitude, lon = v.longitude, high = Number(ship, "DraftNow"); Guid id = v.id; GamePersistence.SaveGame("kerbachqa_quicksave", HighLogic.SaveFolder, SaveMode.OVERWRITE); Game game = GamePersistence.LoadGame("kerbachqa_quicksave", HighLogic.SaveFolder, true, false); if (game == null || game.flightState == null) { result.Fail("test: the quicksave can't be read"); yield break; }
            HighLogic.CurrentGame = game; GamePersistence.UpdateScenarioModules(game); GamePersistence.SaveGame(game, "persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE); FlightDriver.StartAndFocusVessel(game, game.flightState.activeVesselIdx);
            for (float wait = Time.realtimeSinceStartup; ;) { yield return null; alive(); Vessel now = FlightGlobals.fetch == null ? null : FlightGlobals.ActiveVessel; if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && now != null && now != v && !now.packed) break; if (Time.realtimeSinceStartup - wait > 90) { result.Fail("test: the quickload did not come back to flight in 90 s"); yield break; } }
            v = FlightGlobals.ActiveVessel; ship = Ship(v); if (v.id != id || ship == null) { result.Fail("after the quickload the view is not on the ship"); yield break; } float wild = 0; for (from = Time.time; Time.time - from < 20;) { alive(); if (Lost(v, "after the quickload", result)) yield break; wild = Mathf.Max(wild, Mathf.Abs(Number(ship, "DraftNow") - (float)high)); yield return new WaitForFixedUpdate(); }
            double off = Math.Sqrt(Math.Pow(v.latitude - lat, 2) + Math.Pow((v.longitude - lon) * Math.Cos(lat * Math.PI / 180), 2)) * Math.PI / 180 * v.mainBody.Radius; result.Notes.Add(string.Format("20 s after the quickload: {0:0.0} m from her place, {1:0.000} m/s, rose or sank by at most {2:0.00} m, anchor {3}, KSP says {4}", off, v.srfSpeed, wild, (bool)Reach.Get(ship, "anchored") ? "down" : "up", v.situation));
            if (off > 3 || v.srfSpeed > .1 || wild > 1) result.Fail("loaded, she does not lie where and as she lay"); if (!(bool)Reach.Get(ship, "anchored")) result.Fail("the anchor was not saved"); Tests.LogProblems(report, errors, result);
        }

        // ---- submarines

        // type = ship dives.  on, out, design as above; depth = metres (of the keel) she goes to after periscope depth (60); dived = m/s under water at full power, found outside KSP; crush = also order her deeper than her hull can stand, at the end
        // Crash dive to periscope depth, full speed dived, slowly at depth, stopped, every bottle open. Depth charges are not in this test: no part drops them yet
        public static IEnumerator Dives(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; float deep = FlightTests.Number(node, "depth", 60), dived = FlightTests.Number(node, "dived", 0);
            yield return Launch(node, Path.Combine(report.Folder, "ship_dives.craft"), null, result, report, alive); if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), sub = Reach.Module(ship.part, "KerbachSubmarine"); yield return Wait(v, 20, "afloat", result, alive); if (result.Problems.Count > 0) yield break;
            object q = sub == null ? null : Reach.Get(sub, "Dive"); if (q == null) { result.Fail("the ship has no KerbachSubmarine, or it did not start"); yield break; }
            Func<float> depth = () => Number(q, "Depth"); Func<string> how = () => string.Format("keel at {0:0.0} m, trim {1:0.0}, list {2:0.0}, {3:0.0} m/s, tanks {4:0} %, battery {5:0} %, air {6:0} %", depth(), Number(ship, "Trim"), Number(ship, "List"), v.srfSpeed, Number(q, "Tanks") * 100, 100 * Number(q, "kwh") / Number(q, "kwhFull"), 100 * Number(q, "bottles") / Number(q, "bottlesFull"));
            // what steers her, to fit the simulation (../subpart/tests) to KSP
            Func<string> steers = () => string.Format("{0:0.0} m, sinks {1:0.00} m/s, {2:0.0} m/s, by the bow {3:0.00} deg, planes {4:0.0} {5:0.0}, trim {6:0.0} t, held {7:0.0} t, quick {8:0.0} t", depth(), -v.verticalSpeed, v.srfSpeed, Number(ship, "Trim"), Number(q, "bowPlane"), Number(q, "sternPlane"), Number(q, "trim"), Number(q, "heldFor"), Number(q, "quick"));
            Func<string> turns = () => { Rigidbody rb = ship.part.rb; Vector3 i = rb.inertiaTensor; float mL = rb.mass * Number(q, "length") * Number(q, "length"); return string.Format("rb.inertiaTensor over mass x length squared: {0:0.0000} {1:0.0000} {2:0.0000}, rb.mass {3:0} t, rb.angularDrag {4:0.0000}, KSP's air drag {5:0.0} kN at {6:0.0} m/s", i.x / mL, i.y / mL, i.z / mL, rb.mass, rb.angularDrag, ship.part.dragScalar, v.srfSpeed); };
            float deck = Number(q, "deck"), peri = Number(q, "peri"), level = Number(ship, "Trim"); result.Notes.Add("afloat: " + how() + ", KSP says " + v.situation); Weight(v, ship, "afloat", result);
            if (Mathf.Abs(Number(ship, "DraftNow") - Number(ship, "DraftHere")) > .2f) result.Fail("does not lie on her draft"); if (Mathf.Abs(Number(ship, "List")) > 3) result.Fail("lists undamaged");

            // under way, then the alarm
            // pace 1: the battery must last through the whole test
            Reach.Set(sub, "pace", 1f); Reach.Set(ship, "throttle", 1f); yield return Wait(v, 60, "under way", result, alive); if (result.Problems.Count > 0) yield break; result.Notes.Add("under way: " + how()); result.Notes.Add(turns());
            Reach.Call(sub, "Order", peri, true); float began = Time.time, gone = -1, steep = 0, lowest = 0; string track = "", helm = ""; float next = 0;
            while (Time.time - began < 180)
            {
                alive(); if (Lost(v, "diving", result)) yield break; float t = Time.time - began; if (gone < 0 && depth() > deck) gone = t; lowest = Mathf.Max(lowest, depth()); steep = Mathf.Max(steep, Mathf.Abs(Number(ship, "Trim") - level));
                if (t >= next) { next += 10; track += string.Format("{0}{1:0} s: {2:0.0}", track == "" ? "" : " | ", t, depth()); helm += string.Format("{0}{1:0} s: {2}", helm == "" ? "" : " | ", t, steers()); } yield return new WaitForFixedUpdate();
            }
            result.Notes.Add("alarm, depth of the keel, m: " + track); result.Notes.Add("alarm, her helm: " + helm); result.Notes.Add(turns()); result.Notes.Add(string.Format("deck under after {0:0} s, at most {1:0.0} degrees, deepest {2:0.0} m, ordered {3:0.0}; {4}", gone, steep, lowest, peri, how()));
            if (gone < 0 || gone > 80) result.Fail("does not dive"); if (Mathf.Abs(depth() - peri) > 1.5f) result.Fail("does not hold periscope depth"); if (lowest > peri + 6) result.Fail("goes far past the depth ordered"); if (steep > 20) result.Fail("dives too steeply");
            yield return FlightTests.Screen(report, result, Named(node, "submarine_periscope")); yield return Pace(10, "at periscope depth", result, alive); report.Write(); if (result.Problems.Count > 0) yield break;

            // full speed under water, deep enough that a boat with a snorkel runs on her battery, too
            Reach.Call(sub, "Order", peri + 10, false); yield return Wait(v, 120, "dived at full speed", result, alive); if (result.Problems.Count > 0) yield break; result.Notes.Add(string.Format("dived at full power: {0:0.00} m/s, outside KSP {1:0.00}; {2}", v.srfSpeed, dived, how()));
            if (dived > 0 && Math.Abs(v.srfSpeed / dived - 1) > .1) result.Fail(string.Format("makes {0:0.0} m/s dived, {1:0.0} expected", v.srfSpeed, dived));

            // deep and slow, then stopped: both must hold
            foreach (float ask in new[] { .25f, 0f })
            {
                Reach.Set(ship, "throttle", ask); if (ask > 0) Reach.Call(sub, "Order", deep, false); yield return Wait(v, ask > 0 ? 300 : 120, "at " + deep.ToString("0") + " m", result, alive); if (result.Problems.Count > 0) yield break; float low = depth(), high = low;
                for (float from = Time.time; Time.time - from < 60;) { alive(); if (Lost(v, "deep", result)) yield break; low = Mathf.Max(low, depth()); high = Mathf.Min(high, depth()); yield return new WaitForFixedUpdate(); }
                result.Notes.Add(string.Format("{0} m ordered, {1}: between {2:0.0} and {3:0.0} m; {4}", deep, ask > 0 ? "a quarter of the power" : "stopped", high, low, how())); if (low > deep + 8 || high < deep - 8) result.Fail("does not hold " + deep.ToString("0") + " m");
            }
            yield return FlightTests.Screen(report, result, Named(node, "submarine_deep")); report.Write(); if (result.Problems.Count > 0) yield break;

            // up with every bottle open
            Reach.Call(sub, "Blow"); began = Time.time; float up = -1; while (Time.time - began < 400 && up < 0) { alive(); if (Lost(v, "blowing", result)) yield break; if (depth() < deck - 1) up = Time.time - began; yield return new WaitForFixedUpdate(); }
            result.Notes.Add(up < 0 ? "every bottle open: not up after 400 s; " + how() : string.Format("every bottle open: up after {0:0} s; {1}", up, how())); if (up < 0) { result.Fail("does not come up"); yield break; }
            yield return Wait(v, 90, "up again", result, alive); if (result.Problems.Count > 0) yield break; result.Notes.Add("up again: " + how()); if (Mathf.Abs(Number(ship, "DraftNow") - Number(ship, "DraftHere")) > .5f) result.Fail("does not float as before"); yield return FlightTests.Screen(report, result, Named(node, "submarine_up")); report.Write();

            // ordered deeper than her hull can stand: it must give way near the depth the designer says, and she is gone
            if (node.GetValue("crush") == "yes")
            {
                float collapse = Number(q, "collapse"), at = -1; Reach.Call(sub, "Order", collapse, false); Reach.Set(q, "order", collapse * 1.2f); Reach.Set(ship, "throttle", 1f); result.Notes.Add("her hull should give way with its middle at " + collapse.ToString("0") + " m");
                for (began = Time.time; Time.time - began < 1200 && at < 0;) { alive(); if (v == null || v.state == Vessel.State.DEAD || Ship(v) == null) break; if ((bool)Reach.Get(q, "crushed")) at = depth(); yield return new WaitForFixedUpdate(); }
                result.Notes.Add(at < 0 ? "not crushed in 20 minutes" : "crushed with her keel at " + at.ToString("0") + " m"); if (at < 0 || Mathf.Abs(at / (collapse + Number(q, "middle")) - 1) > .1f) result.Fail("her hull does not give way where it should");
            }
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
            if (Mathf.Abs(top - Number(ship, "deck")) > .1f) { result.Fail("test: no flight deck where it should be"); yield break; }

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

        // The aircraft's centre of mass in the hull's axes, both as physics has them at this moment. Vessel.CoM is worked out before the physics step and the ship's place read after it: at 16 m/s that
        // alone moved a lashed aircraft .32 m astern (third run, 2027-01-01: .34 m measured)
        static Vector3 Over(PartModule ship, Vessel air)
        {
            Vector3 sum = Vector3.zero; float mass = 0; foreach (Part p in air.parts) if (p != null && p.rb != null) { sum += p.rb.worldCenterOfMass * p.rb.mass; mass += p.rb.mass; }
            Rigidbody hull = ship.part.rb; if (mass <= 0 || hull == null) return Frame(ship).InverseTransformPoint(air.CoM);
            return Frame(ship).InverseTransformPoint(ship.part.transform.TransformPoint(Quaternion.Inverse(hull.rotation) * (sum / mass - hull.position)));
        }
        static float slid;                                   // metres over the deck in the last Stay
        static IEnumerator Stay(Vessel air, PartModule ship, float top, int count, float seconds, string what, float may, Report.Result result, Action alive)
        {
            for (float from = Time.time; Time.time - from < 4;) { alive(); yield return new WaitForFixedUpdate(); }        // it settles on its wheels
            if (air == null || air.state == Vessel.State.DEAD) { result.Fail(what + ": the aircraft was destroyed"); yield break; }
            Vector3 stood = Over(ship, air); Vector3 gone = Vector3.zero; float jump = 0, far = 0; slid = 0;
            for (float from = Time.time; Time.time - from < seconds;)
            {
                alive(); if (Lost(ship.vessel, what, result)) yield break;
                if (air == null || air.state == Vessel.State.DEAD) { result.Fail(what + ": the aircraft was destroyed"); yield break; }
                Vector3 now = Over(ship, air) - stood; jump = Mathf.Max(jump, Mathf.Abs(now.z)); far = Mathf.Max(far, new Vector2(now.x, now.y).magnitude); gone = now;
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add(string.Format("{0} for {1:0} s: slid {2:0.00} m (at the end {8:0.00} to starboard, {9:0.00} ahead), rose or sank {3:0.00} m, {4} of {5} parts left, ship at {6:0.0} m/s, aircraft counts as {7}", what, seconds, far, jump, air.parts.Count, count, ship.vessel.srfSpeed, air.situation, gone.x, gone.y)); slid = far;
            if (far > may) result.Fail(what + ": slid " + far.ToString("0.0") + " m over the deck");
            if (jump > .5f) result.Fail(what + ": jumps on the deck or sinks into it");
            if (air.parts.Count < count) result.Fail(what + ": the aircraft lost parts");
        }

        // ---- an aircraft below deck and back

        // type = ship stowing.  on, out as above; craft = path of an aircraft (only read), with a kerbal if it has a seat; times = how often it goes below and comes back while she turns (5);
        // slide = metres it may slide before the test stops (60). Over .3 m while it is lashed fails too, but only at the end, so that one run shows everything. For a minute at full speed it also stands loose, to see where it creeps.
        // Marked first: a third of its fuel and shells gone, one part at 60 % of its hit points. Everything must come back as it was, also after a quicksave and quickload with it below.
        public static IEnumerator Stowing(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount, times = (int)FlightTests.Number(node, "times", 5); float slide = FlightTests.Number(node, "slide", 60); string plane = Crowd.Copies(node, report)[0];
            yield return Launch(node, Path.Combine(report.Folder, "ship_stowing.craft"), null, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), hangar = Hangar(ship.part), parking = Parking(ship.part); if (hangar == null || parking == null) { result.Fail("the ship has no hangar module or no parking module"); yield break; } var late = new List<string>();
            yield return Wait(v, 15, "afloat", result, alive); if (result.Problems.Count > 0) yield break;
            float top = Top(ship), length = Number(ship, "length"); if (Mathf.Abs(top - Number(ship, "deck")) > .1f) { result.Fail("test: no flight deck where it should be"); yield break; }
            var all = new List<Vessel> { v }; yield return Crowd.Bring(plane, v.latitude, v.longitude, 120, all, result, alive); if (result.Problems.Count > 0) yield break;
            Vessel air = all[1]; int count = air.parts.Count; air.ActionGroups.SetGroup(KSPActionGroup.Gear, true); air.ActionGroups.SetGroup(KSPActionGroup.Brakes, true); air.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            yield return Crowd.Hold(all, 6, alive); if (Lost(v, "while the aircraft was made", result)) yield break;
            // a pilot of our own, if BDArmory made it without one
            Part seat = air.parts.FirstOrDefault(p => p.CrewCapacity > p.protoModuleCrew.Count);
            if (seat != null && air.GetVesselCrew().Count == 0) { ProtoCrewMember pilot = HighLogic.CurrentGame.CrewRoster.GetNextAvailableKerbal(); if (pilot != null) { seat.AddCrewmember(pilot); pilot.rosterStatus = ProtoCrewMember.RosterStatus.Assigned; } }
            if (air.GetVesselCrew().Count == 0) result.Notes.Add("test: no kerbal aboard, so the crew was not tried");
            foreach (PartResource r in air.parts.SelectMany(p => p.Resources.Cast<PartResource>())) if (r.resourceName != "ElectricCharge") r.amount = Math.Floor(r.amount * .67);
            PartModule hurt = air.parts.Where(p => p != air.rootPart).Select(p => Reach.Module(p, "HitpointTracker")).FirstOrDefault(m => m != null); if (hurt != null) Reach.Set(hurt, "Hitpoints", Number(hurt, "Hitpoints") * .6f); else result.Notes.Add("test: no part with hit points, so damage was not tried");
            yield return Onto(air, ship, top, length * .1f, .15f, Vector3.zero, alive); yield return Stay(air, ship, top, count, 15, "parked, ship at rest", .5f, result, alive); if (result.Problems.Count > 0) yield break;
            var before = (List<string>)Reach.Call(hangar, "Tally", air); float tons = (float)air.GetTotalMass(); int vessels = FlightGlobals.VesselsLoaded.Count;      // only those nearby: KSP finds new asteroids while the test runs
            result.Notes.Add(string.Format("aircraft {0}: {1:0.00} t, {2} parts, crew {3}, {4} figures compared", air.GetName(), tons, count, string.Join(", ", air.GetVesselCrew().Select(c => c.name).ToArray()), before.Count));

            // she gets under way with it parked; then it goes below and comes back while she turns hard and leans
            Reach.Set(ship, "throttle", 1f); yield return Stay(air, ship, top, count, 300, "parked and lashed, ship to full speed", slide, result, alive); if (result.Problems.Count > 0) yield break;
            if (!(bool)Reach.Call(parking, "Holds", air)) late.Add("parked with its brakes on, the aircraft is not lashed"); if (slid > .3f) late.Add("lashed, it slid " + slid.ToString("0.00") + " m while the ship gained speed");
            Reach.Set(parking, "off", true); yield return Stay(air, ship, top, count, 60, "loose, at full speed", slide, result, alive); Reach.Set(parking, "off", false); if (result.Problems.Count > 0) yield break;
            { yield return Onto(air, ship, top, length * .1f, .15f, Vector3.zero, alive); yield return Stay(air, ship, top, count, 2, "put back on its place", slide, result, alive); if (result.Problems.Count > 0) yield break; }
            for (int round = 1; round <= times; round++)
            {
                string what = "round " + round; float ship0 = (float)v.GetTotalMass(); string crew = string.Join(",", air.GetVesselCrew().Select(c => c.name).ToArray());
                if (!(bool)Reach.Call(hangar, "Take", air)) { result.Fail(what + ": not taken below: " + Reach.Get(hangar, "Problem")); yield break; }
                if (round == 1) Reach.Set(ship, "steer", 1f);
                yield return Wait(v, round == 1 ? 45 : 5, what, result, alive); if (result.Problems.Count > 0) yield break;
                if (air != null && air.state != Vessel.State.DEAD) result.Fail(what + ": the aircraft is still in the world"); if (FlightGlobals.VesselsLoaded.Count >= vessels) result.Fail(what + ": " + FlightGlobals.VesselsLoaded.Count + " craft nearby, one less than " + vessels + " expected");
                float more = hangar.moduleName == "KerbachShipHangar" ? 0 : tons;      // the designed ship always weighs as if all the aircraft she is made for were aboard
                if (Mathf.Abs((float)v.GetTotalMass() - ship0 - more) > .5f) result.Fail(string.Format("{0}: the ship weighs {1:0.00} t more, not {2:0.00}", what, v.GetTotalMass() - ship0, more));
                foreach (string name in crew.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { ProtoCrewMember c = HighLogic.CurrentGame.CrewRoster[name]; if (c == null || c.rosterStatus != ProtoCrewMember.RosterStatus.Assigned) result.Fail(what + ": below deck " + name + " counts as " + (c == null ? "gone" : c.rosterStatus.ToString())); }
                float list = Number(ship, "List"); var got = new List<Vessel>(); yield return Back(ship, hangar, before, tons, what, slide, got, result, alive); if (slid > .3f) late.Add(what + ": lashed, it slid " + slid.ToString("0.00") + " m"); if (got.Count == 0 || result.Problems.Count > 0) { yield return FlightTests.Screen(report, result, "ship_stowing"); yield break; }
                air = got[0]; if (round == 1 && Mathf.Abs(list) < 3) result.Fail("test: she leans only " + list.ToString("0.0") + " degrees"); if (round == 1) yield return FlightTests.Screen(report, result, "ship_stowing"); report.Write();
            }

            // saved and loaded while it is below
            Reach.Set(ship, "steer", 0f); Reach.Set(ship, "throttle", 0f); yield return Wait(v, 10, "before the quicksave", result, alive);
            if (!(bool)Reach.Call(hangar, "Take", air)) { result.Fail("before the quicksave: not taken below: " + Reach.Get(hangar, "Problem")); yield break; }
            yield return Wait(v, 120, "slowing down", result, alive); if (result.Problems.Count > 0) yield break;
            Guid id = v.id; GamePersistence.SaveGame("kerbachqa_quicksave", HighLogic.SaveFolder, SaveMode.OVERWRITE); Game game = GamePersistence.LoadGame("kerbachqa_quicksave", HighLogic.SaveFolder, true, false);
            if (game == null || game.flightState == null) { result.Fail("test: the quicksave can't be read"); yield break; }
            HighLogic.CurrentGame = game; GamePersistence.UpdateScenarioModules(game); GamePersistence.SaveGame(game, "persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE); FlightDriver.StartAndFocusVessel(game, game.flightState.activeVesselIdx);
            for (float wait = Time.realtimeSinceStartup; ;)
            {
                yield return null; alive(); Vessel now = FlightGlobals.fetch == null ? null : FlightGlobals.ActiveVessel;
                if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && now != null && now != v && !now.packed) break;
                if (Time.realtimeSinceStartup - wait > 90) { result.Fail("test: the quickload did not come back to flight in 90 s"); yield break; }
            }
            v = FlightGlobals.ActiveVessel; ship = Ship(v); if (v.id != id || ship == null) { result.Fail("after the quickload the view is not on the ship"); yield break; }
            hangar = Hangar(ship.part); yield return Wait(v, 20, "after the quickload", result, alive); if (result.Problems.Count > 0) yield break;
            result.Notes.Add("after the quickload: " + How(ship) + ", below deck " + Reach.Get(hangar, "Count") + ", KSP says " + v.situation); if ((int)Reach.Get(hangar, "Count") != 1) { result.Fail("after the quickload the hangar holds " + Reach.Get(hangar, "Count") + " aircraft, not 1"); yield break; }
            var last = new List<Vessel>(); yield return Back(ship, hangar, before, tons, "after the quickload", slide, last, result, alive); if (last.Count > 0 && slid > .3f) late.Add("after the quickload: lashed, it slid " + slid.ToString("0.00") + " m"); foreach (string l in late) result.Fail(l);
            Tests.LogProblems(report, errors, result);
        }

        // brings the last one back, watches it for 20 s and compares it
        static IEnumerator Back(PartModule ship, PartModule hangar, List<string> before, float tons, string what, float may, List<Vessel> got, Report.Result result, Action alive)
        {
            Vessel v = ship.vessel; float y = Number(ship, "length") * .1f; Transform f = Frame(ship);
            if (!(bool)Reach.Call(hangar, "Bring", (int)Reach.Get(hangar, "Count") - 1, 0f, y)) { result.Fail(what + ": not brought back: " + Reach.Get(hangar, "Problem")); yield break; }
            while ((bool)Reach.Get(hangar, "Busy")) { alive(); if (Lost(v, what, result)) yield break; yield return new WaitForFixedUpdate(); }
            var air = (Vessel)Reach.Get(hangar, "Brought"); if (air == null) { result.Fail(what + ": " + Reach.Get(hangar, "Problem")); yield break; }
            // in the first second the figures must be the old ones; whatever breaks later is the landing gear's affair
            List<string> differ = (List<string>)Reach.Call(hangar, "Compare", before, air); Vector3 stood = f.InverseTransformPoint(air.CoM); float rise = 0, sink = 0, list = Number(ship, "List"); int count = air.parts.Count;
            for (float from = Time.time; Time.time - from < 4;)
            {
                alive(); if (Lost(v, what, result)) yield break; if (air == null || air.state == Vessel.State.DEAD) { result.Fail(what + ": the aircraft was destroyed on deck"); yield break; }
                float up = stood.z - f.InverseTransformPoint(air.CoM).z; rise = Mathf.Max(rise, up); sink = Mathf.Max(sink, -up); yield return new WaitForFixedUpdate();
            }
            Vector3 slid = f.InverseTransformPoint(air.CoM) - stood;
            result.Notes.Add(string.Format("{0}: back on deck with the ship at {1:0.0} m/s and {2:0.0} degrees of list; KSP took {3:0.00} s to wake it, she ran {4:0} m meanwhile; let go, it rose {5:0.00} m, sank {6:0.00} m, slid {7:0.00} m; {8}", what, v.srfSpeed, list, Number(hangar, "Woke"), Number(hangar, "Ran"), rise, sink, new Vector2(slid.x, slid.y).magnitude, differ.Count == 0 ? "all as it was" : "changed: " + string.Join("; ", differ.Take(8).ToArray())));
            if (differ.Count > 0) result.Fail(what + ": " + differ.Count + " figures are not as they were"); if (rise > .3f || sink > .3f) result.Fail(what + ": jumps on the deck or sinks into it"); if (Mathf.Abs((float)air.GetTotalMass() - tons) > .02f) result.Fail(what + ": weighs " + air.GetTotalMass().ToString("0.00") + " t, not " + tons.ToString("0.00"));
            yield return Stay(air, ship, Number(ship, "deck"), count, 20, what + ", parked", may, result, alive); if (air != null && air.state != Vessel.State.DEAD) got.Add(air);
        }

        // ---- bombs and fire

        // type = ship burning.  on, out as above; bomb = part | metres ahead of her middle | metres over the flight deck | armor-piercing or high-explosive. Higher than 2 m it hangs there and is dropped, lower it is made when its turn comes and set off: a blast would take all others with it.
        // Each must be recognized and take hit points; then the fire takes them bit by bit, BDArmory's bar follows, and at no hit points the part is still there, without engines. One last bomb hits the wreck.
        public static IEnumerator Burning(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; var bombs = node.GetValues("bomb").Select(l => l.Split('|').Select(w => w.Trim()).ToArray()).ToList();
            object plain = Plain(node); float keel = Number(plain, "keel"), deck = Number(plain, "deck"), Aside = -Mathf.Min(8, Number(plain, "beam") / 4);
            yield return Launch(node, Path.Combine(report.Folder, "ship_burning.craft"), craft =>
            {
                foreach (string[] b in bombs) if (Figure(b[2]) >= 2) Tests.Hang(craft, Named(b[0]), new Vector3(Aside, Figure(b[1]), keel - deck - Figure(b[2])), Quaternion.identity, null, null);
            }, result, report, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), fire = Fire(ship.part); Transform f = Frame(ship); if (fire == null) { result.Fail("the ship has no fire module"); yield break; }
            yield return Wait(v, 15, "afloat", result, alive); if (result.Problems.Count > 0) yield break; var bursts = (IList)Reach.Get(fire, "Bursts"); var strikes = (IList)Reach.Get(ship, "Strikes");
            result.Notes.Add(string.Format("{0:0} hit points of her own; BDArmory's bar shows {1:0.0} %", Number(fire, "Left"), Number(fire, "BarShows") * 100)); string[] wreck = bombs[bombs.Count - 1]; float own = Number(fire, "Left");

            foreach (string[] b in bombs)
            {
                string what = string.Join(" ", b); float y = Figure(b[1]), high = Figure(b[2]); int before = bursts.Count, struck = strikes.Count; float left = Number(fire, "Left");
                if (b == wreck)
                {
                    // first the fire: an hour of its time, then 3 % left and all ablaze. The fire takes a share of her hit points, so a fixed number would only suit one size of ship
                    if (Number(fire, "Fire") <= 0) result.Fail("after the bombs nothing burns"); string track = ""; float last = Number(fire, "Left"), off = 0;
                    for (int i = 0; i <= 4; i++)
                    {
                        float now = Number(fire, "Left"); track += string.Format("{0}{1} s: fire {2:0.00}, {3:0} hit points", i == 0 ? "" : " | ", i * 30, Number(fire, "Fire"), now); if (i > 0 && now >= last && Number(fire, "Fire") > 0) result.Fail("the fire takes no hit points"); last = now;
                        if (i < 4) for (float from = Time.time; Time.time - from < 30;) { alive(); if (Lost(v, "burning", result)) yield break; off = Mathf.Max(off, Mathf.Abs(Number(fire, "BarShows") - Number(fire, "Share"))); yield return new WaitForFixedUpdate(); }
                    }
                    result.Notes.Add("burning: " + track + string.Format("; BDArmory's bar was off by at most {0:0.00} %", off * 100)); if (off > .005f) result.Fail("BDArmory's hit points do not follow the ship's"); yield return FlightTests.Screen(report, result, Named(node, "ship_burning")); report.Write();
                    Reach.Set(ship, "throttle", 1f); float few = own * .03f; Reach.Call(fire, "Try", few, 1f); float began = Time.time; while (!(bool)Reach.Get(fire, "BurntOut") && Time.time - began < 120) { alive(); if (Lost(v, "burning out", result)) yield break; yield return new WaitForFixedUpdate(); }
                    if (!(bool)Reach.Get(fire, "BurntOut")) { result.Fail(string.Format("not burnt out after 120 s: fire {0:0.00}, {1:0} of {2:0} hit points", Number(fire, "Fire"), Number(fire, "Left"), own)); yield break; }
                    began = Time.time - began; yield return Wait(v, 90, "burnt out", result, alive); if (result.Problems.Count > 0) yield break;
                    result.Notes.Add(string.Format("burnt out {0:0} s after only {3:0} hit points were left; 90 s later the part is still there, BDArmory shows {1:0.0} %, engines at {2:0} %", began, Number(fire, "BarShows") * 100, Number(ship, "EnginesAt") * 100, few));
                    if (Number(ship, "Power") > 0 || Number(ship, "EnginesAt") > .05f) result.Fail("burnt out, but the engines still run"); before = bursts.Count; struck = strikes.Count; left = 0;
                }
                Vector3 spot = new Vector3(Aside, y, -(deck + high)); Part bomb;
                if (high >= 2) bomb = v.parts.Where(p => p != ship.part && p.partInfo == Named(b[0])).OrderBy(p => Vector3.Distance(p.transform.position, f.TransformPoint(spot))).FirstOrDefault();
                else
                {
                    string file = Path.Combine(report.Folder, "bomb.craft"); Tests.OnePartCraft(Named(b[0]), Quaternion.identity).Save(file); var all = new List<Vessel> { v };
                    yield return Crowd.Bring(file, v.latitude, v.longitude, 150, all, result, alive); if (Lost(v, what, result) || all.Count < 2) yield break; Vessel one = all[1]; bomb = one.rootPart;
                    for (int i = 0; i < 5 && one != null; i++) { one.IgnoreGForces(20); one.SetPosition(f.TransformPoint(spot)); one.SetWorldVelocity((Vector3d)ship.part.rb.GetPointVelocity(f.TransformPoint(spot))); yield return new WaitForFixedUpdate(); }
                    before = bursts.Count; struck = strikes.Count; if (b != wreck) left = Number(fire, "Left");
                }
                PartModule warhead = bomb == null ? null : Reach.Module(bomb, "BDExplosivePart");
                if (warhead == null) { result.Fail(what + ": test: no such bomb, or one without BDExplosivePart"); continue; }
                // 2026-12-31: bombs made by BDArmory's own spawner burst with 1 kg (its default) instead of the part's charge; cause not known. Said here, then set right, because this test is about the ship.
                float charge = Number(warhead, "tntMass"), full = Number(Reach.Module(Named(b[0]).partPrefab, "BDExplosivePart"), "tntMass"); result.Notes.Add(string.Format("{0}: charge {1:0.#} kg, {2:0.#} at the start, the part's own {3:0.#}", what, charge, Number(warhead, "startuptntMass"), full));
                if (full > 1) Reach.Set(warhead, "tntMass", full);
                if (high < 2)
                {
                    Reach.Set(warhead, "Armed", true); string set = new[] { "DetonateIfPossible", "Detonate", "DetonateEvent" }.FirstOrDefault(n => warhead.GetType().GetMethod(n, Type.EmptyTypes) != null);
                    if (set == null) { result.Fail(what + ": test: BDExplosivePart has none of the methods this test knows"); yield break; } Reach.Call(warhead, set);
                }
                else { PartModule launcher = Reach.Module(bomb, "MissileLauncher"); if (launcher == null) { result.Fail(what + ": test: no MissileLauncher"); continue; } 
                    // without a weapon manager BDArmory gives the bomb no team, and its warhead then fails on the team's name instead of bursting (read in its code)
                    PropertyInfo team = launcher.GetType().GetProperty("Team"); if (team != null) team.SetValue(launcher, Reach.CallStatic(team.PropertyType, "Get", "Neutral"), null);
                    Reach.Call(launcher, "FireMissile"); }
                for (float from = Time.time; Time.time - from < (high < 2 ? 4 : 12);) { alive(); if (Lost(v, what, result)) yield break; yield return new WaitForFixedUpdate(); }
                if (bursts.Count == before) { result.Fail(what + ": no bomb burst on her; BDArmory reported " + (strikes.Count - struck) + " explosions" + (bomb == null ? "" : ", the bomb is still there")); continue; }
                for (int i = before; i < bursts.Count; i++) { object s = bursts[i]; result.Notes.Add(string.Format("{0}: {1}, {2}, known by {3}; {4:0} kg with {5:0} kg TNT, bursts in the {6} {7:0} m ahead, takes {8:0} hit points, fire {9:0.00}", what, Reach.Get(s, "Name"), Reach.Get(s, "Kind"), Reach.Get(s, "From"), Number(s, "Kilograms"), Number(s, "Tnt"), Reach.Get(s, "Where"), Number(s, "Along"), Number(s, "HitPoints"), Number(s, "Fire"))); }
                object first = bursts[before]; if ((string)Reach.Get(first, "Kind") != b[3]) result.Fail(what + ": taken for " + Reach.Get(first, "Kind")); if ((string)Reach.Get(first, "Name") == "unknown") result.Fail(what + ": the bomb was not recognized"); if (bursts.Count - before > 1) result.Fail(what + ": counted " + (bursts.Count - before) + " times");
                if (b != wreck && Number(fire, "Left") >= left) result.Fail(what + ": took no hit points"); if (Mathf.Abs(Number(fire, "BarShows") - Number(fire, "Share")) > .005f) result.Fail(what + string.Format(": BDArmory shows {0:0.0} %, the ship has {1:0.0} %", Number(fire, "BarShows") * 100, Number(fire, "Share") * 100)); report.Write();
            }
            yield return FlightTests.Screen(report, result, Named(node, "ship_burnt_out")); Tests.LogProblems(report, errors, result);
        }
        static float Figure(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        // ---- her main guns

        // way, went: where the shell was when last seen in the air, from the target's keel (across her, along her, up), and its way in a second; over: its path is settled, passed: where it goes through the upright plane along the target's middle
        class Flown { public Vector3 at, way, went, passed; public float age, when, near = float.MaxValue; public bool over, through; public Part gun; }

        // Shells fall at 1 to 5 degrees, so one that is a metre low drops into the sea 60 m short: the distance to the hull says little about the aim. So every shell's path is followed to the upright plane along the target,
        // and a shell that meets the sea or her side before is carried on from there as if nothing had stood in its way. Shells have no drag in BDArmory.
        static void Follow(Flown f, Vector3 now, float time, float sea, float radius)
        {
            if (f.over) return; sea -= (now.x * now.x + now.y * now.y) / (2 * radius);      // the planet is round: 8 km off the sea lies 53 m lower, and a destroyer's muzzles would be under it
            Vector3 moved = now - f.way; float t = time - f.when; if (t <= 0 || moved.magnitude < 1) return; bool turned = f.went != Vector3.zero && Vector3.Angle(moved, f.went) > 3;
            if (!turned && now.z > sea && f.way.x * now.x <= 0) { f.passed = Vector3.Lerp(f.way, now, f.way.x / (f.way.x - now.x)); f.through = f.over = true; return; }
            if (turned || now.z <= sea) { if (f.went == Vector3.zero) f.went = moved / t; End(f); return; } f.way = now; f.went = moved / t; f.when = time;
        }
        static void End(Flown f) { if (f.over) return; f.over = true; if (f.went == Vector3.zero) return; float t = -f.way.x / f.went.x; if (f.went.x == 0 || t < 0 || t > 60) return; f.passed = f.way + f.went * t + Vector3.back * 4.9f * t * t; f.through = true; }

        // Degrees between two turns. Quaternion.Angle calls everything under .16 degrees zero
        static float Lean(Quaternion a, Quaternion b) { Quaternion q = Quaternion.Inverse(a) * b; return 2 * Mathf.Asin(Mathf.Clamp01(new Vector3(q.x, q.y, q.z).magnitude)) * Mathf.Rad2Deg; }
        static IEnumerator Then(IEnumerator first, Action then) { yield return first; then(); }

        // type = ship guns.  on, out, design as above: the ship with the guns; target = another design, without guns of her own; range = metres | aim | spread | hits, each in turn: how many metres the shells' mean may lie beside her centre of mass, where BDArmory aims, in height and to the side, how far they may scatter about that mean (standard deviation), and how many must strike;
        // seconds = how long she fires at each; lean = degrees that a gun may lean against the deck when it fires, swing = at any time. First her guns are put on deck in the hangar, as for a player. BDArmory's weapon manager aims and fires, nothing is steered by hand. At the end she burns out, and the guns must stop.
        public static IEnumerator Guns(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; AvailablePart info = Named(node.GetValue("on")); string design = Design(node.GetValue("design")), file = Path.Combine(report.Folder, "ship_guns.craft"), goal = Path.Combine(report.Folder, "ship_guns_target.craft"); object plan = Plan(design); var want = ((IEnumerable)Reach.Get(plan, "DeckGuns")).Cast<object>().ToList();
            float[] ranges = node.GetValues("range").Select(l => Figure(l.Split('|')[0])).ToArray(), beside = node.GetValues("range").Select(l => Figure(l.Split('|')[1])).ToArray(), spread = node.GetValues("range").Select(l => Figure(l.Split('|')[2])).ToArray(), hits = node.GetValues("range").Select(l => Figure(l.Split('|')[3])).ToArray(); float steady = FlightTests.Number(node, "lean", .05f), swing = FlightTests.Number(node, "swing", .2f); float seconds = FlightTests.Number(node, "seconds", 60);
            Func<string, ConfigNode> alone = d => { ConfigNode c = Tests.OnePartCraft(info, Quaternion.AngleAxis(90, Vector3.right)), m = c.GetNode("PART").AddNode("MODULE"); m.AddValue("name", "KerbachShip"); m.AddValue("isEnabled", "True"); m.AddValue("design", d); return c; };
            Func<Part, bool> gun = p => Reach.Module(p, "KerbachDesignedGun") != null; alone(Design(node.GetValue("target"))).Save(goal); alone(design).Save(file);

            // in the hangar: the window comes up by itself and puts the guns on deck
            yield return Scenes.Editor(); EditorLogic.LoadShipFromFile(file); for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 20 && (EditorLogic.fetch.ship == null || EditorLogic.fetch.ship.parts.Count(gun) < want.Count);) { alive(); yield return null; }
            yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive); List<Part> all = EditorLogic.fetch.ship.parts; if (all.Count(gun) != want.Count) { result.Fail("in the hangar " + all.Count(gun) + " guns stand on deck instead of " + want.Count); yield break; }
            float dry, fuel, mass = EditorLogic.fetch.ship.GetShipMass(out dry, out fuel), should = Number(plan, "weight"); result.Notes.Add(string.Format("hangar: {0} parts, {1:0} t, the design says {2:0}", all.Count, mass, should)); if (Mathf.Abs(mass / should - 1) > .01f) result.Fail("in the hangar she weighs " + mass.ToString("0") + " t instead of " + should.ToString("0"));
            Part hull = all.First(p => Ship(p) != null); Transform frame = Frame(Ship(hull)); var stood = new Dictionary<int, Quaternion>(); var spot = new Dictionary<int, Vector3>();
            foreach (Part p in all.Where(gun))
            {
                int place = (int)Reach.Get(Reach.Module(p, "KerbachDesignedGun"), "place"); stood[place] = Quaternion.Inverse(hull.transform.rotation) * p.transform.rotation; spot[place] = hull.transform.InverseTransformPoint(p.transform.position); object g = want.FirstOrDefault(w => (int)Reach.Get(w, "place") == place); if (g == null) { result.Fail("a gun on deck has the place " + place); continue; }
                float off = Vector3.Distance(frame.InverseTransformPoint(p.transform.position), (Vector3)Reach.Get(g, "at")), lean = Vector3.Angle(p.transform.up, -frame.forward), t = p.mass, due = Number(g, "tonnes"); result.Notes.Add(string.Format("gun {0}: {1:0.0} t, {2:0.00} m from its place, leans {3:0.0} degrees", place + 1, t, off, lean));
                if (off > .05f || lean > .5f) result.Fail("gun " + (place + 1) + " does not stand on its place"); if (Mathf.Abs(t / due - 1) > .03f) result.Fail(string.Format("gun {0} weighs {1:0.0} t instead of {2:0.0}", place + 1, t, due));
            }
            object window = Reach.Static(WindowTests.Find("ShipDesigner"), "Window"); Reach.Set(window, "open", false); Views(hull, Path.Combine(report.Folder, Named(node, "ship_guns_views") + ".jpg")); ConfigNode ready = EditorLogic.fetch.ship.SaveShip(), bare = node.CreateCopy(); bare.RemoveValues("design"); report.Write();

            yield return Launch(bare, file, c => { c.ClearData(); ready.CopyTo(c); }, result, report, alive); if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel; PartModule ship = Ship(v), manager = Reach.Module(ship.part, "MissileFire"), pilot = Reach.Module(ship.part, "BDModuleSurfaceAI"); yield return Wait(v, 15, "afloat", result, alive); if (result.Problems.Count > 0) yield break;
            List<Part> guns = v.parts.Where(gun).ToList(); if (guns.Count != want.Count) { result.Fail("afloat " + guns.Count + " guns are left of " + want.Count); yield break; } Weight(v, ship, "afloat", result); result.Notes.Add("afloat: " + How(ship)); if (Mathf.Abs(Number(ship, "List")) > 1 || Mathf.Abs(Number(ship, "Trim")) > 1 || Mathf.Abs(Number(ship, "DraftNow") - Number(ship, "DraftHere")) > .2f) result.Fail("with her guns she does not lie as designed: " + How(ship));
            if (manager == null) { result.Fail("she has no weapon manager"); yield break; } if (pilot == null) result.Fail("she has no BDModuleSurfaceAI"); else result.Notes.Add(string.Format("pilot: for {0}, engages to {1} m, top speed {2} m/s", Reach.Get(pilot, "SurfaceTypeName"), Reach.Get(pilot, "MaxEngagementRange"), Reach.Get(pilot, "MaxSpeed")));
            result.Notes.Add(string.Format("weapon manager: guns to {0} m, looks to {1} m; each gun to {2} m", Reach.Get(manager, "gunRange"), Reach.Get(manager, "guardRange"), string.Join(", ", guns.Select(g => Reach.Get(Reach.Module(g, "ModuleWeapon"), "maxEffectiveDistance").ToString()).Distinct().ToArray())));
            string ammo = (string)Reach.Get(want[0], "ammo"); int load = want.Sum(g => (int)Reach.Get(g, "rounds")); Func<double> left = () => v.parts.Where(p => p.Resources.Contains(ammo)).Sum(p => p.Resources[ammo].amount); if (Math.Abs(left() - load) > 1) result.Fail("her magazine holds " + left().ToString("0") + " shells instead of " + load);

            var crafts = new List<Vessel> { v }; yield return Crowd.Bring(goal, v.latitude, v.longitude, 150, crafts, result, alive); if (crafts.Count < 2) yield break; Vessel t_ = crafts[1]; PartModule aim = Ship(t_), other = Reach.Module(t_.rootPart, "MissileFire"); if (aim == null || other == null) { result.Fail("test: the target is no ship of ours, or has no weapon manager"); yield break; }
            Type teams = Crowd.Named("BDArmory.Competition.BDTeam"); Reach.Call(manager, "SetTeam", Reach.CallStatic(teams, "Get", "A")); Reach.Call(other, "SetTeam", Reach.CallStatic(teams, "Get", "B")); Transform there = Frame(aim), here = Frame(ship); object body = Reach.Get(aim, "Body"); var strikes = (IList)Reach.Get(aim, "Strikes"); var own = (IList)Reach.Get(ship, "Strikes");
            Type bullets = Crowd.Named("BDArmory.Bullets.PooledBullet");
            // how firmly the guns stand: each against the hull as it stood in the hangar, after every physics step
            int[] places = guns.Select(g => (int)Reach.Get(Reach.Module(g, "KerbachDesignedGun"), "place")).ToArray(); if (places.Any(p => !stood.ContainsKey(p))) { result.Fail("test: a gun's place is not known from the hangar"); yield break; } float[] leans = new float[guns.Count];
            foreach (Part g in guns)
            {
                List<ConfigurableJoint> joints = g.GetComponents<ConfigurableJoint>().Where(j => j.connectedBody == ship.part.rb).Concat(ship.part.GetComponents<ConfigurableJoint>().Where(j => j.connectedBody == g.rb)).ToList(); Func<ConfigurableJoint, int> locked = j => new[] { j.xMotion, j.yMotion, j.zMotion, j.angularXMotion, j.angularYMotion, j.angularZMotion }.Count(m => m == ConfigurableJointMotion.Locked);
                result.Notes.Add(string.Format("gun {0}: {1} joints to the hull, {2} of 6 directions locked, breaks at {3:0} kN", places[guns.IndexOf(g)] + 1, joints.Count, string.Join("/", joints.Select(j => locked(j).ToString()).ToArray()), joints.Count == 0 ? 0 : joints[0].breakForce)); if (joints.Count == 0 || joints.Any(j => locked(j) < 6)) result.Fail("gun " + (places[guns.IndexOf(g)] + 1) + " has no rigid joint to the hull");
            }
            for (int r = 0; r < ranges.Length; r++)
            {
                // abeam, broadside on, at rest and as deep as she should lie
                Vector3 up = v.upAxis, aside = Vector3.ProjectOnPlane(here.right, up).normalized; Vector3 course = Vector3.ProjectOnPlane(here.up, up).normalized; bool still = false;
                for (int i = 0; i < 150; i++)
                {
                    alive(); if (Lost(v, "waiting", result) || Lost(t_, "the target, set down", result)) yield break; t_.IgnoreGForces(20); Vector3d to = (Vector3d)v.CoM + (Vector3d)(aside * ranges[r]); CelestialBody b = v.mainBody; Vector3d place = b.GetWorldSurfacePosition(b.GetLatitude(to), b.GetLongitude(to), 0); Vector3 high = (Vector3)(place - b.position).normalized;
                    if (!still) { t_.SetRotation(Quaternion.FromToRotation(there.up, course) * t_.transform.rotation); t_.SetRotation(Quaternion.FromToRotation(-there.forward, high) * t_.transform.rotation); still = i > 3; }
                    t_.SetPosition((Vector3d)t_.transform.position + place - (Vector3d)there.position - (Vector3d)(high * Number(aim, "DraftHere"))); Aloft.Go(t_, Vector3d.zero); foreach (Part p in t_.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero; yield return new WaitForFixedUpdate();
                }
                yield return Wait(t_, 4, "the target, let go", result, alive); if (result.Problems.Any(x => x.Contains("destroyed"))) yield break;
                string what = ranges[r].ToString("0") + " m"; double had = left(); int struck = strikes.Count; float[] worst = new float[guns.Count], atShot = new float[guns.Count]; float slid = 0; bool pictured = true; Vector3 aimed = Vector3.zero; var flying = new Dictionary<int, Flown>(); var shells = new List<Flown>(); float first = -1, began = Time.time, wide = 0; bool shot = false; if (!(bool)Reach.Get(manager, "guardMode")) Reach.Call(manager, "ToggleGuardMode");
                // the axes stay as they are at the start: if they turned with the target, a shell 4 km off would seem to drift
                Vector3 zenith = (Vector3)((Vector3d)there.position - t_.mainBody.position).normalized, across = Vector3.ProjectOnPlane(there.right, zenith).normalized, along = Vector3.ProjectOnPlane(there.up, zenith).normalized; Func<Vector3, Vector3> seen = w => { Vector3 off = w - there.position; return new Vector3(Vector3.Dot(off, across), Vector3.Dot(off, along), Vector3.Dot(off, zenith)); };
                // those still in the air when the time is up may land
                while (Time.time - began < seconds + ranges[r] / 250)
                {
                    alive(); if (Lost(v, what, result)) yield break; if (t_ == null || t_.state == Vessel.State.DEAD) { result.Notes.Add(what + ": the target is gone"); break; } if (Time.time - began > seconds && (bool)Reach.Get(manager, "guardMode")) Reach.Call(manager, "ToggleGuardMode");
                    if (aimed == Vector3.zero) aimed = seen((Vector3)t_.CoM); float sea = Number(aim, "DraftNow"); var before = (float[])leans.Clone();
                    for (int i = 0; i < guns.Count; i++) { Part g = guns[i]; if (g == null || g.rb == null) continue; Rigidbody deck = ship.part.rb; leans[i] = Lean(stood[places[i]], Quaternion.Inverse(deck.rotation) * g.rb.rotation); worst[i] = Mathf.Max(worst[i], leans[i]); slid = Mathf.Max(slid, Vector3.Distance(Quaternion.Inverse(deck.rotation) * (g.rb.position - deck.position), spot[places[i]])); }
                    foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(bullets))
                    {
                        Part from = Reach.Get(o, "sourceWeapon") as Part; if (from == null || !guns.Contains(from)) continue; int id = o.GetInstanceID(); float age = (float)Reach.Get(o, "timeAlive"); Vector3 real = ((Component)o).transform.position, at = there.InverseTransformPoint(real); Flown f;
                        if (!flying.TryGetValue(id, out f) || TurretDesignTests.Fresh(age, f.age))
                        {
                            if (f != null) End(f); flying[id] = f = new Flown { at = at, way = seen(real), when = Time.fixedTime, gun = from }; shells.Add(f); if (first < 0) first = Time.time - began;
                            int n = guns.IndexOf(from); atShot[n] = Mathf.Max(atShot[n], before[n]); // as it stood in the step before: the shell itself kicks it
                        }
                        else Follow(f, seen(real), Time.fixedTime, sea, (float)t_.mainBody.Radius);
                        // a shell flies several metres in a step: the way in between counts too. Far away the exact distance to her side doesn't matter
                        for (int k = 1; k <= 4; k++) { Vector3 q = Vector3.Lerp(f.at, at, k / 4f); if (q.magnitude < 400) f.near = Mathf.Min(f.near, (float)Reach.Call(body, "Away", q)); else f.near = Mathf.Min(f.near, q.magnitude); } f.at = at; f.age = age;
                    }
                    foreach (Part g in guns) { if (g == null) continue; PartModule m = Reach.Module(g, "KerbachDesignedGun"); Transform yaw = g.FindModelTransform("yawTransform"); if (yaw == null) continue; Vector3 look = g.transform.InverseTransformDirection(yaw.forward); float turned = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg; wide = Mathf.Max(wide, turned > 0 ? turned - Number(m, "starboard") : -turned - Number(m, "port")); }
                    if (!shot && shells.Count > 3) { shot = true; pictured = false; HighLogic.fetch.StartCoroutine(Then(Shot(report, result, Named(node, "ship_guns_" + ranges[r].ToString("0")), v, 120, 12, Number(ship, "length") * 1.1f), () => pictured = true)); } yield return new WaitForFixedUpdate();
                }
                for (float from = Time.realtimeSinceStartup; !pictured && Time.realtimeSinceStartup - from < 20;) { alive(); yield return null; }
                foreach (Flown f in shells) End(f); int hit = strikes.Cast<object>().Skip(struck).Count(s => ((string)Reach.Get(s, "Kind")).StartsWith("Shot")); double used = had - left();
                // those that went quite elsewhere, while a gun was still turning for instance, are counted, not averaged
                List<Vector3> passes = shells.Where(f => f.through).Select(f => f.passed - aimed).Where(p => Mathf.Abs(p.y) < spread[r] * 10 && Mathf.Abs(p.z) < spread[r] * 10).ToList(); int astray = shells.Count - passes.Count; List<float> far = shells.Select(f => f.near).OrderBy(n => n).ToList();
                float side = passes.Count == 0 ? 0 : passes.Average(p => p.y), height = passes.Count == 0 ? 0 : passes.Average(p => p.z), wideBy = passes.Count < 2 ? 0 : Mathf.Sqrt(passes.Sum(p => (p.y - side) * (p.y - side)) / (passes.Count - 1)), highBy = passes.Count < 2 ? 0 : Mathf.Sqrt(passes.Sum(p => (p.z - height) * (p.z - height)) / (passes.Count - 1));
                result.Notes.Add(string.Format("{0}: first shot after {1:0} s, {2} shells seen, {3:0} taken from the magazine, by gun {4}; {5} hit her, the middle one came within {6:0} m of her hull", what, first, shells.Count, used, string.Join("/", guns.Select(g => shells.Count(f => f.gun == g).ToString()).ToArray()), hit, far.Count == 0 ? -1 : far[far.Count / 2]));
                result.Notes.Add(string.Format("{0}: through the plane of the target {1:0.0} m {2} and {3:0.0} m {4} the aim point, which is {5:0.0} m from the sea's surface; scatter {6:0.0} m in height, {7:0.0} m to the side; {8} astray", what, Mathf.Abs(height), height < 0 ? "under" : "over", Mathf.Abs(side), side < 0 ? "astern of" : "ahead of", aimed.z - Number(aim, "DraftHere"), highBy, wideBy, astray));
                result.Notes.Add(string.Format("{0}: lean of the guns at the shot {1} degrees, largest {2}, moved {3:0.0} mm from their places", what, string.Join("/", atShot.Select(a => a.ToString("0.000")).ToArray()), string.Join("/", worst.Select(a => a.ToString("0.000")).ToArray()), slid * 1000));
                if (astray > 0) result.Notes.Add(what + ": astray " + string.Join(", ", shells.Where(f => !f.through || !passes.Contains(f.passed - aimed)).Take(8).Select(f => string.Format("gun {0} {1}", guns.IndexOf(f.gun) + 1, f.through ? string.Format("{0:0} m in height, {1:0} m to the side", f.passed.z - aimed.z, f.passed.y - aimed.y) : "path not known")).ToArray()));
                // the target lies abeam to starboard: every gun whose limits reach that far has to fire, and no other
                for (int i = 0; i < guns.Count; i++)
                {
                    object g = want.First(w => (int)Reach.Get(w, "place") == places[i]); float turn = Mathf.DeltaAngle(Number(g, "way"), 90); bool bears = turn <= Number(g, "starboard") - 3 && -turn <= Number(g, "port") - 3, fired = shells.Any(f => f.gun == guns[i]);
                    if (bears && !fired) result.Fail(what + ": gun " + (places[i] + 1) + " can reach the target but did not fire"); if (fired && !bears && (turn > Number(g, "starboard") + 3 || -turn > Number(g, "port") + 3)) result.Fail(what + ": gun " + (places[i] + 1) + " fired past its limit");
                }
                if (shells.Count == 0) result.Fail(what + ": she did not fire");
                else
                {
                    for (int i = 0; i < guns.Count; i++) if (shells.Count(f => f.gun == guns[i]) < 3) result.Fail(what + ": gun " + (i + 1) + " fired " + shells.Count(f => f.gun == guns[i]) + " shells");
                    if (astray > shells.Count * .05f + 1) result.Fail(what + ": " + astray + " of " + shells.Count + " shells went astray"); if (Mathf.Abs(height) > beside[r] || Mathf.Abs(side) > beside[r]) result.Fail(string.Format("{0}: on average the shells pass {1:0.0} m in height and {2:0.0} m to the side of the aim point, allowed {3}", what, height, side, beside[r]));
                    if (highBy > spread[r] || wideBy > spread[r]) result.Fail(string.Format("{0}: the shells scatter by {1:0.0} m in height and {2:0.0} m to the side, allowed {3}", what, highBy, wideBy, spread[r])); if (hit < hits[r]) result.Fail(what + ": " + hit + " hits, wanted " + hits[r]); if (Math.Abs(used - shells.Count) > shells.Count * .03 + 2) result.Fail(what + ": " + shells.Count + " shells seen, but " + used.ToString("0") + " taken from the magazine");
                    if (atShot.Max() > steady) result.Fail(string.Format("{0}: a gun leans {1:0.000} degrees when it fires, allowed {2}", what, atShot.Max(), steady)); if (worst.Max() > swing) result.Fail(string.Format("{0}: a gun swings {1:0.000} degrees, allowed {2}", what, worst.Max(), swing));
                }
                if (wide > 2) result.Fail(what + ": a gun turned " + wide.ToString("0") + " degrees past its limit"); if (own.Count > 0) { result.Fail(what + ": she hit herself: " + Reach.Get(own[0], "Told")); own.Clear(); } if (guns.Any(g => g == null)) { result.Fail(what + ": she lost a gun"); yield break; } Reach.Call(aim, "Mend"); report.Write();
            }
            // burnt out she must fall silent, with the target still there
            if (!(bool)Reach.Get(manager, "guardMode")) Reach.Call(manager, "ToggleGuardMode"); yield return Wait(v, 20, "before burning out", result, alive); Reach.Call(ship, "Try", 0f, 1f); yield return Wait(v, 5, "burnt out", result, alive); if (result.Problems.Any(x => x.Contains("destroyed"))) yield break; double rest = left(); yield return Wait(v, 20, "burnt out", result, alive);
            result.Notes.Add(string.Format("burnt out: {0}, then {1:0} shells in 20 s", Reach.Get(ship, "BurntOut"), rest - left())); if (!(bool)Reach.Get(ship, "BurntOut")) result.Fail("she did not burn out"); if (rest - left() > .5) result.Fail("burnt out, she still fires");
            // rigid or not, a mount can be shot away, and only that one
            Part gone = guns[0]; PartModule life = Reach.Module(gone, "HitpointTracker"); if (life == null) result.Fail("a gun has no HitpointTracker"); else { Reach.Call(life, "AddDamage", 1e7f); yield return Wait(v, 5, "a gun shot away", result, alive); int left_ = guns.Count(g => g != null && g.vessel == v && g.State != PartStates.DEAD); result.Notes.Add("gun " + (places[0] + 1) + " shot away: " + left_ + " of " + guns.Count + " guns left, ship " + (v != null && Ship(v) != null ? "there" : "gone")); if (left_ != guns.Count - 1) result.Fail("one gun was shot away, " + left_ + " of " + guns.Count + " are left"); }
            Tests.LogProblems(report, errors, result);
        }

        // ---- hits and sinking

        // type = ship hits.  on, out as above; charge = part with BDArmory's warhead | port or starboard | metres ahead of her middle | metres over the keel, each set off in turn;
        // then sink = port or bow, by the ship's own torpedoes without a weapon; seconds = longest wait for her to go
        public static IEnumerator Hits(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount; var charges = node.GetValues("charge").Select(l => l.Split('|').Select(w => w.Trim()).ToArray()).ToList();
            object plain = Plain(node); float keel = Number(plain, "keel"), beam = Number(plain, "beam");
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
            result.Notes.Add("40 s later: " + How(ship)); yield return FlightTests.Screen(report, result, Named(node, "ship_hit"));
            if (charges.Count > 0 && Number(ship, "WaterInside") < 50) result.Fail("no water comes in");
            report.Write();

            string way = node.GetValue("sink"); if (string.IsNullOrEmpty(way)) yield break;
            Reach.Set(ship, "hurry", 60f); Order(ship, "Mend"); Order(ship, way == "bow" ? "Bow" : "Port");
            float limit = FlightTests.Number(node, "seconds", 400), began = Time.time, next = 0, deep = Number(ship, "depth") + 25; string track = ""; bool under = false; int shots = 0, tipped = 0; var when = new[] { 4f, 10, 16, 40, 100, 160, 220 };
            while (Time.time - began < limit && !under)
            {
                alive();
                if (v == null || v.state == Vessel.State.DEAD || Ship(v) == null) { result.Notes.Add("KSP removed her after " + (Time.time - began).ToString("0") + " s"); break; }
                if (Time.time - began >= next)
                {
                    next += 20; track += string.Format("{0}{1:0} s: {2}", track == "" ? "" : " | ", Time.time - began, How(ship));
                }
                if (shots < when.Length && Time.time - began >= when[shots]) { shots++; yield return FlightTests.Screen(report, result, Named(node, "ship_sinking_" + shots)); }
                if (tipped < 3 && Mathf.Abs(Number(ship, "List")) > new[] { 15, 40, 90 }[tipped]) { tipped++; yield return FlightTests.Screen(report, result, Named(node, "ship_capsizing_" + tipped)); }
                under = Number(ship, "DraftNow") > deep && v.altitude < -15;
                yield return new WaitForFixedUpdate();
            }
            result.Notes.Add("sinking: " + track); result.Notes.Add(under ? "under after " + (Time.time - began).ToString("0") + " s" : "still there after " + limit.ToString("0") + " s");
            if (!under && v != null && v.state != Vessel.State.DEAD && way != "bow") result.Fail("does not sink");
            Tests.LogProblems(report, errors, result);
        }
    }
}
