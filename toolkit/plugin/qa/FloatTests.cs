// The procedural float: on a craft in the hangar, then on the sea: floats, steers, takes off, folds, lands. The plugin is reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class FloatTests
    {
        const string Float = "kerbachShape.procedural.float", Module = "KerbachProceduralFloat", Wing = "kerbachShape.procedural.wing";
        static List<Part> Ship { get { return EditorLogic.fetch.ship.parts; } }
        static List<PartModule> Floats(IEnumerable<Part> parts) { return parts.Where(p => p != null).Select(p => Reach.Module(p, Module)).Where(m => m != null).ToList(); }
        static Vector3 Node(PartModule m) { return m.part.transform.TransformPoint((Vector3)Reach.Get(Reach.Get(m, "Shape"), "node")); }
        static Vector3 Seen(PartModule m) { return Ship[0].transform.InverseTransformPoint(Node(m)); }
        static float Number(object of, string name) { return Convert.ToSingle(Reach.Get(of, name)); }
        static Type Craft { get { return WindowTests.Find("FloatCraft"); } }
        static float Look(PartModule m, string name) { Reach.CallStatic(Craft, "Look", m); return Convert.ToSingle(Reach.Static(Craft, name)); }

        // craft = path (only read), an aircraft with procedural wings; side = metres from its middle to each float; preset = name of a ready-made pair
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            string file = Path.Combine(report.Folder, "floats.craft");
            float under = float.NaN;
            Report.Result result = report.Add("floats: hangar");
            yield return Hangar(node, file, u => under = u, result, report, alive);
            report.Write();
            if (!File.Exists(file)) yield break;
            result = report.Add("floats: on the sea");
            yield return Sea(file, under, result, report, alive);
            report.Write();
        }

        // ---- hangar

        internal static IEnumerator Hangar(ConfigNode node, string file, Action<float> tell, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            craft = EditorLogic.fetch.ship.SaveShip();
            Part root = Ship[0];
            Vector3 middle = Vector3.zero; float mass = 0;
            foreach (Part p in Ship) { float m = p.mass + p.GetResourceMass(); mass += m; middle += p.transform.TransformPoint(p.CoMOffset) * m; }
            middle = root.transform.InverseTransformPoint(middle / mass);
            AvailablePart info = PartLoader.getPartInfoByName(Float);
            Vector3 own = info.partPrefab.srfAttachNode.position;
            float side = FlightTests.Number(node, "side", 1.3f);
            var made = new List<ConfigNode>();
            foreach (int way in new[] { 1, -1 })
            {
                Vector3? skin = null;
                foreach (RaycastHit hit in Physics.RaycastAll(root.transform.TransformPoint(new Vector3(way * side, middle.y, 6)), -root.transform.forward, 12).OrderBy(h => h.distance))
                { Part p = hit.collider.GetComponentInParent<Part>(); if (skin == null && p != null && p.partInfo.name == Wing) skin = root.transform.InverseTransformPoint(hit.point); }
                if (skin == null) { result.Fail("test: no wing found " + (way * side) + " m beside the middle"); yield break; }
                made.Add(Tests.Hang(craft, info, skin.Value - own, Quaternion.identity, null, null));
            }
            made[0].AddValue("sym", made[1].GetValue("part")); made[1].AddValue("sym", made[0].GetValue("part"));
            int count = craft.GetNodes("PART").Length;
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            List<PartModule> two = Floats(Ship);
            if (two.Count != 2 || two[0].part.symmetryCounterparts.Count != 1) { result.Fail("test: the two floats did not load as a mirrored pair"); yield break; }

            // every ready-made one: held where it was, level, the right way round
            Vector3[] held = two.Select(Seen).ToArray();
            foreach (object preset in (IEnumerable)Reach.Static(WindowTests.Find("FloatPreset"), "All"))
            {
                string name = (string)Reach.Get(preset, "name");
                Reach.Call(two[0], "SetPreset", preset);
                yield return ShapeTests.Settle(alive);
                Hangs(two, held, name, result);
                if ((string)Reach.Get(two[1], "preset") != name) result.Fail(name + ": the other float did not follow");
                bool folds = (int)Reach.Get(two[0], "fold") != 0;
                if (folds)
                {
                    float[] was = two.Select(m => Outside(m)).ToArray();
                    Reach.Call(two[0], "FoldEvent");
                    for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 15 && two.Any(m => Number(m, "far") < 1);) { alive(); yield return null; }
                    if (two.Any(m => Number(m, "far") < 1)) result.Fail(name + ": not folded after 15 s");
                    result.Notes.Add(string.Format("{0}: folding moves the hulls {1:0.00} and {2:0.00} m outwards", name, Outside(two[0]) - was[0], Outside(two[1]) - was[1]));
                    if (Mathf.Abs(Outside(two[0]) - was[0] - (Outside(two[1]) - was[1])) > .02f) result.Fail(name + ": the two floats fold differently");
                    if ((int)Reach.Get(two[0], "fold") == 1 && Outside(two[0]) <= was[0]) result.Fail(name + ": should fold outwards");
                    if (name == "Folds out to the tip" || name == "Sponson") yield return Picture(report, result, "float_folded_" + name.Replace(' ', '_'));
                    Reach.Call(two[0], "FoldEvent");
                    for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 15 && two.Any(m => Number(m, "far") > 0);) { alive(); yield return null; }
                    yield return ShapeTests.Settle(alive);
                    Hangs(two, held, name + ", lowered again", result);
                }
                if (folds || name == "Sponson") yield return Picture(report, result, "float_" + name.Replace(' ', '_'));
            }

            // the pair for the sea, sized and placed as the window's two buttons do it
            object wanted = ((IEnumerable)Reach.Static(WindowTests.Find("FloatPreset"), "All")).Cast<object>().First(p => (string)Reach.Get(p, "name") == node.GetValue("preset"));
            Reach.Call(two[0], "SetPreset", wanted);
            yield return ShapeTests.Settle(alive);
            string before = (string)Reach.Get(two[0], "preset"); float longBefore = Number(two[0], "length");
            float weight = Look(two[0], "weight"), lift = Convert.ToSingle(Reach.Static(Craft, "lift")), reserve = Convert.ToSingle(Reach.Static(WindowTests.Find("FloatEditor"), "Reserve"));
            object size = Reach.Call(two[0], "GetSize");
            Reach.Call(size, "Scale", Mathf.Pow(reserve * weight / lift, 1 / 3f));
            Reach.Call(two[0], "SetSize", size);
            yield return ShapeTests.Settle(alive);
            weight = Look(two[0], "weight"); lift = Convert.ToSingle(Reach.Static(Craft, "lift"));
            result.Notes.Add(string.Format("sized for the craft: {0:0.00} t, floats lift {1:0.00} t, {2:0.0} m long", weight, lift, Number(two[0], "length")));
            if (Mathf.Abs(lift / weight - reserve) > .08f) result.Fail("\"Size for this craft\" gives " + (lift / weight).ToString("0.00") + " times the weight instead of " + reserve);
            Hangs(two, held, "sized for the craft", result);
            Reach.Call(EditorLogic.fetch, "RestoreState", -1);
            yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
            two = Floats(Ship);
            if (two.Count != 2) { result.Fail("after one undo there are " + two.Count + " floats"); yield break; }
            result.Notes.Add("one undo: \"" + Reach.Get(two[0], "preset") + "\", " + Number(two[0], "length").ToString("0.00") + " m long, before " + longBefore.ToString("0.00"));
            if ((string)Reach.Get(two[0], "preset") != before || Mathf.Abs(Number(two[0], "length") - longBefore) > .001f) result.Fail("one undo does not bring the size before it back");
            Reach.Call(two[0], "SetSize", size);
            yield return ShapeTests.Settle(alive);
            float ahead = Look(two[0], "ahead"), want = Convert.ToSingle(Reach.Static(WindowTests.Find("FloatEditor"), "Want"));
            size = Reach.Call(two[0], "GetSize");
            Reach.Set(size, "place", Number(size, "place") + (want - ahead) / Number(size, "length"));
            Reach.Call(two[0], "SetSize", size);
            yield return ShapeTests.Settle(alive);
            Hangs(two, held, "step under the weight", result);
            result.Notes.Add(string.Format("centre of mass {0:0.00} m ahead of the step, the window wants {1:0.00}", Look(two[0], "ahead"), Convert.ToSingle(Reach.Static(WindowTests.Find("FloatEditor"), "Want"))));
            Reach.CallStatic(WindowTests.Find("FloatEditor"), "Open", two[0]);
            yield return WindowTests.Shoot(report, result, "float_window", report.ErrorCount);
            Reach.CallStatic(WindowTests.Find("FloatEditor"), "Close");
            yield return Picture(report, result, "float_craft");

            string[] state = two.Select(State).ToArray();
            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return ShapeTests.Again(saved, report, result);
            yield return ShapeTests.Settle(alive);
            two = Floats(Ship);
            if (two.Count != 2) { result.Fail(two.Count + " floats after save and reload"); yield break; }
            for (int i = 0; i < 2; i++) if (State(two[i]) != state[i]) result.Fail("after save and reload: " + State(two[i]) + " instead of " + state[i]);
            tell(Look(two[0], "under"));
            result.Notes.Add("the window's water line is " + Look(two[0], "under").ToString("0.00") + " m over the hull's middle");
            EditorLogic.fetch.ship.SaveShip().Save(file);
            Tests.LogProblems(report, errors, result);
        }

        static string State(PartModule m) { return string.Format("{0}, {1:0.000} x {2:0.000} x {3:0.000}, place {4:0.000}, hand {5}, held at {6}", Reach.Get(m, "preset"), Reach.Get(m, "length"), Reach.Get(m, "beam"), Reach.Get(m, "height"), Reach.Get(m, "place"), Reach.Get(m, "hand"), HighLogic.LoadedSceneIsEditor ? Seen(m).ToString("F2") : ""); }
        static float Outside(PartModule m) { return Mathf.Abs(Ship[0].transform.InverseTransformPoint(((Transform)Reach.Get(m, "HullFrame")).position).x); }

        static void Hangs(List<PartModule> two, Vector3[] held, string when, Report.Result result)
        {
            for (int i = 0; i < 2; i++)
            {
                Type gear = WindowTests.Find("KerbachLandingGear");
                Vector3 up = (Vector3)Reach.Static(gear, "CraftUp"), forward = (Vector3)Reach.Static(gear, "CraftForward");
                Transform t = two[i].part.transform;
                float moved = Vector3.Distance(Seen(two[i]), held[i]), tilt = Mathf.Max(Vector3.Angle(t.forward, -up), Vector3.Angle(t.up, forward));
                if (moved > .01f) result.Fail(when + string.Format(": float {0} moved {1:0} mm on the craft", i + 1, moved * 1000));
                if (tilt > 1) result.Fail(when + string.Format(": float {0} hangs {1:0.0} degrees askew", i + 1, tilt));
                float hand = Number(two[i], "hand");
                if (hand * held[i].x <= 0) result.Fail(when + ": float " + (i + 1) + " takes itself for one on the other side, hand " + hand);
            }
            if (Mathf.Abs(Outside(two[0]) - Outside(two[1])) > .01f) result.Fail(when + ": one hull is " + Outside(two[0]).ToString("0.00") + " m from the middle, the other " + Outside(two[1]).ToString("0.00"));
        }

        static IEnumerator Picture(Report report, Report.Result result, string name)
        {
            yield return ShapeTests.Look(report, result, name, new[] { new Photo.View { From = new Vector3(.8f, .8f, .25f) }, new Photo.View { From = Vector3.up }, new Photo.View { From = Vector3.right } });
        }

        // ---- the sea

        static double Height(Vessel v, Vector3 at) { return FlightGlobals.getAltitudeAtPos((Vector3d)at, v.mainBody); }
        static Transform Frame(PartModule m) { return (Transform)Reach.Get(m, "HullFrame"); }
        static double Hull(Vessel v, List<PartModule> two) { return two.Average(m => Height(v, Frame(m).position)); }

        // up and forward shares of what the water does to all floats, in kN
        static void Water(Vessel v, List<PartModule> two, out float up, out float drag)
        {
            up = drag = 0;
            Vector3 ahead = Vector3.ProjectOnPlane(v.ReferenceTransform.up, v.upAxis).normalized;
            foreach (PartModule m in two)
            {
                PartModule water = Reach.Module(m.part, "KerbachWater");
                Vector3 force = Frame(m).TransformDirection((Vector3)Reach.Get(Reach.Get(water, "Push"), "force"));
                up += Vector3.Dot(force, v.upAxis); drag -= Vector3.Dot(force, ahead);
            }
        }

        // hangs it level so that the hulls' middle is this high over the water
        static IEnumerator Hold(Vessel v, List<PartModule> two, float height, Report.Result result, Action alive)
        {
            foreach (Part p in v.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.None;
            for (int i = 0; i < 4 && v != null && Math.Abs(height - Hull(v, two)) > .03; i++)
            {
                yield return Aloft.Lift(v, (float)(height - Hull(v, two)), 0, null, result, alive, 0, 0, i == 0 ? 100 : 20);
                if (result.Problems.Any(p => p.StartsWith("test:"))) yield break;
            }
        }

        static float Pitch(Vessel v) { return 90 - Vector3.Angle(v.ReferenceTransform.up, v.upAxis); }
        static float Bank(Vessel v) { return 90 - Vector3.Angle(v.ReferenceTransform.right, v.upAxis); }          // + = right wing up

        static IEnumerator Sea(string file, float under, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 1);
            Vessel v = FlightGlobals.ActiveVessel;
            int count = v.parts.Count;
            yield return new WaitForSeconds(2);
            List<PartModule> two = Floats(v.parts);
            if (two.Count != 2) { result.Fail(two.Count + " floats after the launch"); yield break; }
            yield return Aloft.Lift(v, 60, 0, null, result, alive, 0, 6000);
            if (result.Problems.Count > 0) yield break;
            double ground = v.mainBody.TerrainAltitude(v.latitude, v.longitude, true);
            result.Notes.Add("sea bed " + ground.ToString("0") + " m");
            if (ground > -5) { result.Fail("test: no deep water here"); yield break; }
            v.ActionGroups.SetGroup(KSPActionGroup.Gear, false);
            yield return new WaitForSeconds(6);
            yield return Hold(v, two, -under + .1f, result, alive);
            if (result.Problems.Count > 0) yield break;

            // afloat
            Aloft.Release(v, 0);
            double high = double.MinValue, low = double.MaxValue; float began = Time.time, most = 0;
            while (Time.time - began < 30 && v != null && v.state != Vessel.State.DEAD)
            {
                alive();
                most = Mathf.Max(most, Vector3.Angle(-v.ReferenceTransform.forward, v.upAxis));
                if (Time.time - began > 20) { double h = Hull(v, two); high = Math.Max(high, h); low = Math.Min(low, h); }
                yield return new WaitForFixedUpdate();
            }
            if (Lost(v, count, "afloat", result)) yield break;
            float up, drag; Water(v, two, out up, out drag);
            float weight = (float)(v.GetTotalMass() * FlightGlobals.getGeeForceAtPosition(v.CoM).magnitude);
            result.Notes.Add(string.Format("afloat: {0:0.00} t, the water carries {1:0.0} of {2:0.0} kN, water line {3:0.00} m over the hulls' middle (window {4:0.00}), bobs {5:0.0} cm, nose {6:0.0} degrees up, bank {7:0.0}, tilted at most {8:0}, situation {9}, drifts {10:0.00} m/s",
                v.GetTotalMass(), up, weight, -Hull(v, two), under, (high - low) * 100, Pitch(v), Bank(v), most, v.situation, v.srfSpeed));
            if (!v.Splashed) result.Fail("KSP does not count it as splashed");
            if (Vector3.Angle(-v.ReferenceTransform.forward, v.upAxis) > 12) result.Fail("does not float upright");
            if (high - low > .05) result.Fail("still bobs " + ((high - low) * 100).ToString("0") + " cm after 20 s");
            if (Mathf.Abs(up - weight) > .05f * weight) result.Fail("the water carries " + up.ToString("0.0") + " kN of a weight of " + weight.ToString("0.0"));
            if (Math.Abs(-Hull(v, two) - under) > .05) result.Fail("lies " + ((-Hull(v, two) - under) * 100).ToString("0") + " cm deeper than the window's water line");
            yield return FlightTests.Screen(report, result, "float_afloat");
            // folding is refused in the water (this pair stays, so it is allowed to for the test)
            foreach (PartModule m in two) Reach.Set(m, "fold", 1);
            Reach.Call(two[0], "FoldEvent");
            yield return new WaitForSeconds(1);
            if (two.Any(m => (bool)Reach.Get(m, "folded"))) { result.Fail("folds in the water"); foreach (PartModule m in two) { Reach.Set(m, "folded", false); Reach.Set(m, "far", 0f); } } else result.Notes.Add("folding in the water is refused");
            foreach (PartModule m in two) { Reach.Set(m, "fold", 0); Reach.Call(m, "Pose"); }
            Tests.LogProblems(report, errors, result);
            errors = report.ErrorCount;
            report.Write();

            // taxi and steer, then take off
            foreach (ModuleEngines e in v.parts.SelectMany(p => p.FindModulesImplementing<ModuleEngines>())) if (!e.EngineIgnited) e.Activate();
            float throttle = 0, yaw = 0, nose = 0, course = TankTests.Heading(v); bool hold = false;
            FlightInputCallback fly = s =>
            {
                s.mainThrottle = throttle; s.yaw = yaw;
                Vector3 spin = v.ReferenceTransform.InverseTransformDirection(v.rootPart.rb.angularVelocity);
                if (hold)
                {
                    s.yaw = Mathf.Clamp(Mathf.DeltaAngle(TankTests.Heading(v), course) * .08f, -1, 1);
                    s.roll = Mathf.Clamp(Bank(v) * .03f - spin.y * .3f, -1, 1);
                    s.pitch = v.srfSpeed < 8 ? 0 : Mathf.Clamp((nose - Pitch(v)) * .08f, -.6f, .6f);
                }
            };
            v.OnFlyByWire += fly;
            try
            {
                for (began = Time.time; Time.time - began < 30 && v != null && v.state != Vessel.State.DEAD && v.srfSpeed < 5;) { alive(); throttle = .35f; yield return new WaitForFixedUpdate(); }
                if (Lost(v, count, "taxiing", result)) yield break;
                float heading = TankTests.Heading(v), at = (float)v.srfSpeed;
                yaw = 1;
                yield return new WaitForSeconds(5);
                if (Lost(v, count, "turning", result)) yield break;
                float turned = Mathf.DeltaAngle(heading, TankTests.Heading(v));
                result.Notes.Add(string.Format("yaw right for 5 s at {0:0.0} m/s: {1:0.0} degrees to the right", at, turned));
                if (turned < 3) result.Fail("does not steer to the right on the water");

                yaw = 0; hold = true; course = TankTests.Heading(v); nose = 7; throttle = 1; began = Time.time;
                float next = 0, worst = 0, worstAt = 0, dry = -1, off = 0, gone = -1; string track = ""; bool shot = false;
                while (Time.time - began < 90 && v != null && v.state != Vessel.State.DEAD && gone < 0)
                {
                    alive();
                    Water(v, two, out up, out drag);
                    if (Time.time - began > 3 && drag > worst) { worst = drag; worstAt = (float)v.srfSpeed; }
                    off = Mathf.Max(off, Mathf.Abs(Mathf.DeltaAngle(course, TankTests.Heading(v))));
                    if (up > 0) dry = -1; else if (dry < 0) dry = Time.time;
                    if (dry > 0 && Time.time - dry > 2) gone = dry - began;
                    if (Time.time - began >= next) { next += 5; track += string.Format("{0}{1:0} s: {2:0} m/s, nose {3:0}, bank {4:0}, drag {5:0.0} kN, carried {6:0} %", track == "" ? "" : " | ", Time.time - began, v.srfSpeed, Pitch(v), Bank(v), drag, 100 * up / weight); }
                    if (!shot && v.srfSpeed > 20 && up > 0) { shot = true; yield return FlightTests.Screen(report, result, "float_planing"); }
                    yield return new WaitForFixedUpdate();
                }
                result.Notes.Add("full throttle: " + track);
                if (Lost(v, count, "taking off", result)) yield break;
                result.Notes.Add(string.Format("{0}; most water drag {1:0.0} kN, {2:0} % of the weight, at {3:0} m/s; at most {4:0.0} degrees off its course", gone < 0 ? "still on the water after 90 s" : "off the water after " + gone.ToString("0") + " s", worst, 100 * worst / weight, worstAt, off));
                if (gone < 0 || gone > 60) result.Fail(gone < 0 ? "does not take off in 90 s" : "takes " + gone.ToString("0") + " s to take off");
                if (worst > .4f * weight || worst < .15f * weight) result.Fail("most water drag is " + (100 * worst / weight).ToString("0") + " % of the weight, 15 to 40 expected");
                if (off > 10) result.Fail("swerves " + off.ToString("0") + " degrees");

                // folding in the air, held still
                throttle = 0; hold = false;
                yield return Hold(v, two, 30, result, alive);
                if (Lost(v, count, "held in the air", result)) yield break;
                foreach (PartModule m in two) Reach.Set(m, "fold", 1);
                foreach (bool to in new[] { true, false })
                {
                    Reach.Call(two[0], "FoldEvent");
                    began = Time.time;
                    while (Time.time - began < 15 && two.Any(m => Number(m, "far") != (to ? 1 : 0))) { alive(); yield return new WaitForFixedUpdate(); }
                    result.Notes.Add((to ? "folded" : "lowered") + " in the air in " + (Time.time - began).ToString("0.0") + " s");
                    if (Time.time - began > 9.5f) result.Fail("does not " + (to ? "fold" : "come down") + " in the air within 9.5 s");
                }
                foreach (PartModule m in two) { Reach.Set(m, "fold", 0); Reach.Call(m, "Pose"); }

                // sets down at 1.5 m/s
                yield return Hold(v, two, 1.2f, result, alive);
                if (Lost(v, count, "before the landing", result)) yield break;
                hold = true; nose = 5; course = TankTests.Heading(v);
                Aloft.Release(v, 0);
                Aloft.Go(v, v.ReferenceTransform.up * 32 - (Vector3)v.upAxis * 1.5f);
                float sink = 0; bool touched = false; began = Time.time;
                while (Time.time - began < 15 && v != null && v.state != Vessel.State.DEAD)
                {
                    alive();
                    Water(v, two, out up, out drag);
                    if (!touched) sink = (float)-v.verticalSpeed;
                    touched |= up > 0;
                    yield return new WaitForFixedUpdate();
                }
                if (Lost(v, count, "landing", result)) yield break;
                result.Notes.Add(string.Format("{0} at {1:0.0} m/s sink, 15 s later {2:0.0} m/s, bank {3:0}, all {4} parts there", touched ? "touched the water" : "did not touch the water", sink, v.srfSpeed, Bank(v), count));
                if (!touched) result.Fail("test: it did not come down");
                yield return FlightTests.Screen(report, result, "float_landed");
            }
            finally { if (v != null) v.OnFlyByWire -= fly; }
            Tests.LogProblems(report, errors, result);
        }

        static bool Lost(Vessel v, int count, string when, Report.Result result)
        {
            if (v != null && v.state != Vessel.State.DEAD && v.parts.Count == count) return false;
            result.Fail(when + ": " + (v == null || v.state == Vessel.State.DEAD ? "the craft was destroyed" : "lost " + (count - v.parts.Count) + " parts"));
            return true;
        }
    }
}
