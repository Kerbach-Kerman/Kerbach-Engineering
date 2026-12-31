// Designed turrets and loaders: the window's change from one mount to another, weights, and turrets on a fuselage and a wing in the air:
// who sits where, do they aim and turn as the window says, do the shells reach the point aimed at, what is seen from the seats.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class TurretDesignTests
    {
        const string Body = "kerbachShape_procedural_fuselage", Wing = "kerbachShape_procedural_wing", Box = "kerbachAmmo_auto";
        static List<Part> Ship { get { return EditorLogic.fetch.ship.parts; } }
        static List<Part> Guns(IEnumerable<Part> parts) { return parts.Where(p => p != null && Reach.Module(p, GunDesignTests.Module) != null).ToList(); }

        // ---- weights: weigh = part | kg without rounds | design, if it is a designed gun
        public static IEnumerator Weights(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            foreach (string line in node.GetValues("weigh"))
            {
                alive();
                string[] words = line.Split('|').Select(w => w.Trim()).ToArray();
                AvailablePart info = GunDesignTests.Info(words[0]);
                ConfigNode craft = Tests.OnePartCraft(info);
                if (words.Length > 2) GunDesignTests.Settings(craft.GetNode("PART"), GunDesignTests.Read(words[2]).ToString());
                var own = new Report.Result();
                yield return Tests.LoadAlone(GunDesignTests.Info("kerbachCockpit_spitfire"), report, own);
                yield return Tests.Load(craft, info, 1, report, own);
                foreach (string p in own.Problems) result.Fail(words[0] + ": " + p);
                if (own.Problems.Count > 0) continue;
                Part part = Ship[0];
                if (part.variants != null && part.variants.variantList.Any(v => v.Name == "Bare")) { part.variants.SetVariant("Bare"); yield return ShapeTests.Settle(alive); }
                float kg = part.mass * 1000, wanted = float.Parse(words[1], System.Globalization.CultureInfo.InvariantCulture);
                result.Notes.Add(string.Format("{0}{1}: {2:0} kg, {3:0} wanted", words[0], words.Length > 2 ? " " + words[2] : "", kg, wanted));
                if (words.Length > 2 && GunDesignTests.Text(part) != GunDesignTests.Read(words[2]).ToString()) result.Fail(words[0] + ": the design became " + GunDesignTests.Text(part));
                if (Mathf.Abs(kg - wanted) > .03f * wanted) result.Fail(string.Format("{0}: weighs {1:0} kg instead of {2:0}", words[0], kg, wanted));
            }
            Tests.LogProblems(report, errors, result);
        }

        // ---- the window: start = design; step = choices, each made on top of the last, with one undo
        public static IEnumerator Window(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart body = GunDesignTests.Info(Body);
            string start = GunDesignTests.Read(node.GetValue("start")).ToString();
            yield return Fuselage(8, 2.4f, report, result, alive);
            if (result.Problems.Count > 0) yield break;
            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            GunDesignTests.Settings(OnSkin(craft, Ship[0], Ship[0], GunDesignTests.PartOf(start), 0, 0, "top", result), start);
            yield return Tests.LoadAlone(GunDesignTests.Info("kerbachCockpit_spitfire"), report, result);
            yield return Tests.Load(craft, body, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Part gun = Guns(Ship).First();
            Vector3 place = Ship[0].transform.InverseTransformPoint(gun.transform.position);
            Reach.CallStatic(GunDesignTests.Designer, "Open", gun);
            yield return null;
            int number = 0;
            foreach (string step in node.GetValues("step"))
            {
                number++;
                string from = GunDesignTests.Now, to = GunDesignTests.Read(from + " " + step).ToString();
                object was = GunDesignTests.Read(from), d = GunDesignTests.Read(to);
                float before = RingSize(Guns(Ship).First());
                yield return GunDesignTests.Take(to, result, alive);
                gun = Guns(Ship).FirstOrDefault();
                if (gun == null) { result.Fail(step + ": the gun is gone"); yield break; }
                yield return new WaitForSecondsRealtime(.8f);
                GunDesignTests.Matches(gun, step, to, result);
                string part = GunDesignTests.PartOf(to).name;
                if (gun.partInfo.name != part) result.Fail(step + ": the part is " + gun.partInfo.name + " instead of " + part);
                if (!step.Contains("cal:") && (GunDesignTests.Number(was, "cal") != GunDesignTests.Number(d, "cal") || GunDesignTests.Number(was, "bar") != GunDesignTests.Number(d, "bar"))) result.Fail(step + ": caliber or barrel changed");
                float moved = Vector3.Distance(place, Ship[0].transform.InverseTransformPoint(gun.transform.position));
                if (moved > .002f) result.Fail(step + ": the part moved by " + (moved * 1000).ToString("0") + " mm");
                float now = RingSize(gun);
                result.Notes.Add(string.Format("{0}: {1}, ring {2:0.00} m, seats {3}", step, gun.partInfo.name, now * 2, gun.CrewCapacity));
                if (step.StartsWith("ring:") && Mathf.Abs(now - before) < .05f) result.Fail(step + ": the ring did not change its size");
                Fairing(gun, d, step, result);
                yield return new WaitForEndOfFrame();
                Vector3 up = Ship[0].transform.InverseTransformDirection(gun.transform.up);
                yield return ShapeTests.Look(report, result, "turret_step_" + number, new[] { new Photo.View { From = up * .5f + new Vector3(1, .8f, 0), At = place + up * .3f, Distance = 6 }, new Photo.View { From = up * .5f + new Vector3(-1, -.8f, 0), At = place + up * .3f, Distance = 6 } });
                if (step.Contains("mount:")) { Reach.Set(GunDesignTests.Window, "tab", "mnt"); yield return WindowTests.Shoot(report, result, "turret_window_" + number, report.ErrorCount); }
                yield return GunDesignTests.Undo(alive);
                if (GunDesignTests.Now != from) result.Fail(step + ": one undo gives " + (GunDesignTests.Now ?? "no gun") + " instead of " + from);
                yield return GunDesignTests.Take(to, result, alive);
            }
            Reach.CallStatic(GunDesignTests.Designer, "Forget");
            Tests.LogProblems(report, errors, result);
        }

        static float RingSize(Part gun)
        {
            Transform t = gun.FindModelTransform("TurretRing");
            MeshFilter f = t == null ? null : t.GetComponent<MeshFilter>();
            return f == null || f.sharedMesh == null ? 0 : f.sharedMesh.bounds.extents.x;
        }

        static void Fairing(Part gun, object design, string when, Report.Result result)
        {
            string mount = (string)Reach.Get(design, "mount");
            if (mount == "fixed") return;
            if (mount != "sock") { FairingTests.Shown(gun, when, result); return; }
            if (gun.GetComponentsInChildren<MeshRenderer>(true).Any(m => m.name == "TurretFairing" && m.gameObject.activeInHierarchy)) result.Fail(when + ": a ball mount shows a fairing");
        }

        static IEnumerator Fuselage(float length, float wide, Report report, Report.Result result, Action alive)
        {
            AvailablePart info = GunDesignTests.Info(Body);
            yield return Tests.LoadAlone(GunDesignTests.Info("kerbachCockpit_spitfire"), report, result);
            yield return Tests.Load(Tests.OnePartCraft(info, Quaternion.Euler(90, 0, 0)), info, 1, report, result);
            if (result.Problems.Count > 0) yield break;
            PartModule shape = Reach.Module(Ship[0], "KerbachProceduralFuselage");
            Reach.Set(shape, "length", length);
            ShapeTests.Each(shape, s => { Reach.Set(s, "width", wide); Reach.Set(s, "height", wide); });
            yield return ShapeTests.Settle(alive);
            yield return ShapeTests.Settle(alive);
        }

        // On the skin of a part of the open craft, guns to the nose: where = top, below or side (the right one); x (on a side: upwards) and y metres from the root's middle.
        static ConfigNode OnSkin(ConfigNode craft, Part root, Part on, AvailablePart info, float x, float y, string where, Report.Result result)
        {
            Vector3 way = where == "side" ? Vector3.right : new Vector3(0, 0, where == "below" ? 1 : -1), from = where == "side" ? new Vector3(6, y, -x) : new Vector3(x, y, where == "below" ? 6 : -6);
            Vector3? skin = null;
            foreach (RaycastHit hit in Physics.RaycastAll(root.transform.TransformPoint(from), -root.transform.TransformDirection(way), 12).OrderBy(h => h.distance))
                if (skin == null && hit.collider.GetComponentInParent<Part>() == on) skin = root.transform.InverseTransformPoint(hit.point);
            if (skin == null) throw new Exception("test: no skin found for " + info.name + " at " + x + ", " + y);
            AttachNode own = info.partPrefab.srfAttachNode;
            Quaternion turn = Quaternion.FromToRotation(own.orientation.normalized, -way);
            turn = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(turn * Vector3.back, way), Vector3.up, way), way) * turn;
            return Tests.Hang(craft, info, skin.Value - turn * own.position, turn, null, null);
        }

        // ---- in the air

        class One
        {
            public string Name; public Part Part; public object Design, Figures; public bool Below, Side, Turns; public PartModule Weapon, Turret;
            public Transform Base, Yaw, Pitch; public Transform[] Barrels; public Vector3 Target; public Report.Result Result;
            public List<Transform> Heads = new List<Transform>(); public List<Vector3> Looked = new List<Vector3>();
            public float YawWas, From = -1, To = -1, Low, High; public double Rounds; public List<float> Misses = new List<float>();
            public string Mount { get { return (string)Reach.Get(Design, "mount"); } }
        }
        class Shell { public One Of; public Vector3 At; public float Age, Miss = 999, Born; }

        // turret = name | top or below | x, y (metres from the root's middle) | design; length, wide = of the fuselage; wing = true: on a wing beside a cockpit instead
        // load = kg in the box; seconds = how long they fire; seats = true: also what each kerbal sees
        public static IEnumerator Fight(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            bool wing = node.GetValue("wing") == "true";
            AvailablePart cockpit = GunDesignTests.Info("kerbachCockpit_spitfire"), root = wing ? cockpit : GunDesignTests.Info(Body);
            float length = FlightTests.Number(node, "length", 10);
            string label = new string(node.GetValue("name").Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            ConfigNode craft;
            if (wing)
            {
                yield return Tests.LoadAlone(GunDesignTests.Info(Body), report, summary);
                craft = Tests.OnePartCraft(cockpit, Quaternion.Euler(90, 0, 0));
                Tests.Hang(craft, GunDesignTests.Info(Wing), new Vector3(.3f, 0, .4f), Quaternion.identity, null, null);
                yield return Tests.Load(craft, cockpit, 2, report, summary);
            }
            else yield return Fuselage(length, FlightTests.Number(node, "wide", 2.4f), report, summary, alive);
            if (summary.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Part first = Ship[0], on = wing ? Ship[1] : first;
            craft = EditorLogic.fetch.ship.SaveShip();
            var lines = node.GetValues("turret").Select(l => l.Split('|').Select(w => w.Trim()).ToArray()).ToList();
            var designs = lines.Select(l => GunDesignTests.Read(l[3]).ToString()).ToList();
            for (int i = 0; i < lines.Count; i++)
            {
                float[] at = lines[i][2].Split(',').Select(f => float.Parse(f, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
                GunDesignTests.Settings(OnSkin(craft, first, on, GunDesignTests.PartOf(designs[i]), at[0], at[1], lines[i][1], summary), designs[i]);
            }
            Tests.Hang(craft, GunDesignTests.Info(Box), new Vector3(0, wing ? -2 : -length / 2 - .6f, 0), Quaternion.identity, null, null);
            if (!wing)
            {
                AttachNode front = first.FindAttachNode("top");
                Tests.Snap(craft, cockpit, "top", front.position, front.orientation, "bottom");
            }
            int count = craft.GetNodes("PART").Length;
            yield return Tests.LoadAlone(GunDesignTests.Info("kerbach_merlin"), report, summary);
            yield return Tests.Load(craft, root, count, report, summary);
            if (summary.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Part box = Ship.First(p => p.partInfo.name == Box.Replace('_', '.'));
            PartModule store = Reach.Module(box, "KerbachAmmoBox");
            BaseField slider = store.Fields["load"];
            object old = slider.GetValue(store);
            slider.SetValue(FlightTests.Number(node, "load", 300), store);
            slider.uiControlEditor.onFieldChanged(slider, old);
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
            yield return new WaitForSecondsRealtime(1.2f);
            summary.Notes.Add("box: " + string.Join(", ", box.Resources.Cast<PartResource>().Select(r => r.resourceName + " " + r.amount.ToString("0")).ToArray()));

            List<Part> parts = Guns(Ship);
            if (parts.Count != lines.Count) { summary.Fail(parts.Count + " guns in the hangar instead of " + lines.Count); yield break; }
            var all = new List<One>();
            for (int i = 0; i < parts.Count; i++)
            {
                object d = GunDesignTests.Read(designs[i]);
                var o = new One { Name = lines[i][0] + (lines[i][1] == "below" ? " below" : lines[i][1] == "side" ? " on a side" : " on top"), Design = d, Figures = Reach.Call(d, "Figures"), Below = lines[i][1] == "below", Side = lines[i][1] == "side", Turns = (bool)Reach.Get(d, "Turns") };
                o.Result = report.Add((wing ? "on a wing: " : "on a fuselage: ") + o.Name);
                all.Add(o);
                GunDesignTests.Matches(parts[i], "hangar", designs[i], o.Result);
                if (!wing) Fairing(parts[i], d, "in the hangar", o.Result);         // a wing ends under most of a ring, so there it has none
            }
            List<string> states = parts.Select(State).ToList();
            yield return ShapeTests.Again(EditorLogic.fetch.ship.SaveShip(), report, summary);
            yield return new WaitForSecondsRealtime(1.5f);
            parts = Guns(Ship);
            if (parts.Count != lines.Count) { summary.Fail(parts.Count + " guns after save and reload instead of " + lines.Count); yield break; }
            for (int i = 0; i < parts.Count; i++)
            {
                GunDesignTests.Matches(parts[i], "after reload", designs[i], all[i].Result);
                if (!wing) Fairing(parts[i], all[i].Design, "after reload", all[i].Result);
                if (State(parts[i]) != states[i]) all[i].Result.Fail("after save and reload: " + State(parts[i]) + " instead of " + states[i]);
            }
            string file = Path.Combine(report.Folder, "turret_designs.craft");
            EditorLogic.fetch.ship.SaveShip().Save(file);
            report.Write();

            int seats = Ship.Sum(p => p.CrewCapacity);
            yield return Scenes.Runway(file, seats + 2, true);
            alive();
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != count) { summary.Fail("runway: " + vessel.parts.Count + " parts instead of " + count); yield break; }
            foreach (Part p in vessel.parts)
            {
                if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                p.highlightType = Part.HighlightType.Disabled;
                p.SetHighlight(false, false);
            }
            yield return new WaitForSeconds(3);
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.None;
            yield return Aloft.Lift(vessel, 600, 0, null, summary, alive);
            if (summary.Problems.Any(p => p.StartsWith("test:"))) yield break;
            yield return new WaitForSeconds(5);         // hit points are set again and again in the first seconds
            parts = Guns(vessel.parts);
            for (int i = 0; i < parts.Count; i++)
            {
                One o = all[i];
                o.Part = parts[i];
                o.Weapon = Reach.Module(o.Part, "ModuleWeapon"); o.Turret = Reach.Module(o.Part, "ModuleTurret");
                o.Barrels = o.Part.FindModelTransforms("fireTransform");
                o.Base = o.Part.FindModelTransform("turretBase"); o.Yaw = o.Part.FindModelTransform("yawTransform"); o.Pitch = o.Part.FindModelTransform("pitchTransform");
                GunDesignTests.Matches(o.Part, "in flight", designs[i], o.Result);
                if (State(o.Part) != states[i]) o.Result.Fail("in flight: " + State(o.Part) + " instead of " + states[i]);
                PartModule life = Reach.Module(o.Part, "HitpointTracker");
                float wanted = Mathf.Round(GunDesignTests.Number(o.Figures, "hits")), max = life == null ? 0 : GunDesignTests.Number(life, "maxHitPoints");
                if (Mathf.Abs(max - wanted) > 1) o.Result.Fail(max.ToString("0") + " hit points instead of " + wanted.ToString("0"));
                Crew(o, vessel);
            }
            yield return new WaitForEndOfFrame();
            Pictures(all, vessel, report, summary, label + "_ahead");
            report.Write();

            // switched on, or BDArmory keeps them stowed; then its own aim is taken off, which would follow the mouse
            foreach (One o in all) Reach.Call(o.Weapon, "EnableWeapon", false);
            for (float from = Time.time; Time.time - from < 8 && all.Any(o => Reach.Get(o.Weapon, "weaponState").ToString() != "Enabled");) yield return null;
            foreach (One o in all)
            {
                if (Reach.Get(o.Weapon, "weaponState").ToString() != "Enabled") o.Result.Fail("can't be switched on");
                Reach.Set(o.Weapon, "turret", null);
            }
            List<One> turning = all.Where(o => o.Turns && o.Turret != null && o.Base != null && o.Yaw != null).ToList();
            foreach (One o in all.Where(o => o.Turns && !turning.Contains(o))) o.Result.Fail("has no turret of BDArmory's");
            foreach (One o in turning) Target(o, o.Mount == "sock" ? -20 : 60, 15);
            yield return Aim(turning, alive, false);
            foreach (One o in turning) Target(o, o.Mount == "sock" ? 20 : 150, 15);
            yield return Aim(turning, alive, true);
            foreach (One o in turning)
            {
                float off = o.Barrels.Max(b => Vector3.Angle(b.forward, o.Target - b.position)), says = GunDesignTests.Number(o.Figures, "turn");
                string speed = o.To > o.From && o.From > 0 ? ((o.High - o.Low) / (o.To - o.From)).ToString("0.0") : "?";
                o.Result.Notes.Add(string.Format("aims within {0:0.00} degrees of a point 150 m away; turns {1} degrees a second, the window says {2:0.0}", off, speed, says));
                if (off > 2) o.Result.Fail("points " + off.ToString("0.0") + " degrees beside the target");
                if (speed == "?" || Mathf.Abs((o.High - o.Low) / (o.To - o.From) - says) > .1f * says) o.Result.Fail("turns " + speed + " degrees a second, the window says " + says.ToString("0.0"));
                float yawed = Mathf.DeltaAngle(0, o.Yaw.localEulerAngles.y);
                for (int k = 0; k < o.Heads.Count; k++)
                {
                    float with = Vector3.SignedAngle(Flat(o, o.Looked[k]), Flat(o, o.Heads[k].forward), o.Base.up), wrong = Mathf.Abs(Mathf.DeltaAngle(with, yawed - o.YawWas));
                    o.Result.Notes.Add(string.Format("kerbal {0} turned by {1:0} degrees, the guns by {2:0}", k + 1, with, yawed - o.YawWas));
                    if (o.Side && o.Mount == "ring") { float swung = Vector3.Angle(o.Looked[k], o.Heads[k].forward);      /* he faces along the axis, so an angle round it says nothing */ if (swung > 25) o.Result.Fail("the kerbal in a ring on a side turned with the guns, " + swung.ToString("0") + " degrees"); }
                    else if (wrong > 8) o.Result.Fail(string.Format("kerbal {0} turned by {1:0} degrees, the guns by {2:0}", k + 1, with, yawed - o.YawWas));
                }
            }
            yield return new WaitForEndOfFrame();
            Pictures(all, vessel, report, summary, label + "_turned");
            report.Write();

            yield return Shoot(all, turning, vessel, FlightTests.Number(node, "seconds", 3), report, summary, alive);
            if (node.GetValue("seats") == "true") yield return Seats(all, label, report, alive);
            if (vessel == null || vessel.parts.Count != count) summary.Fail("parts were lost: " + (vessel == null ? 0 : vessel.parts.Count) + " of " + count + " left");
            Tests.LogProblems(report, errors, summary);
            report.Write();
        }

        static string State(Part p)
        {
            PartModule t = Reach.Module(p, "ModuleTurret");
            string aim = t == null ? "no turret" : string.Format(System.Globalization.CultureInfo.InvariantCulture, "pitch {0:0.#} to {1:0.#}, yaw {2:0.#}, {3:0.0} a second", Reach.Get(t, "minPitch"), Reach.Get(t, "maxPitch"), Reach.Get(t, "yawRange"), Reach.Get(t, "yawSpeedDPS"));
            return GunDesignTests.Text(p) + ", " + aim + ", crew " + Reach.Get(Reach.Module(p, GunDesignTests.Module), "crew");
        }

        static Vector3 Flat(One o, Vector3 v) { return Vector3.ProjectOnPlane(v, o.Base.up); }
        static void Target(One o, float side, float up) { o.Target = o.Pitch.position + o.Base.rotation * (Quaternion.Euler(-up, side, 0) * Vector3.forward) * 150; }
        static float Off(One o) { return Vector3.Angle(o.Barrels[0].forward, o.Target - o.Barrels[0].position); }

        // BDArmory's own turning, step by step, until every turret points at its target.
        static IEnumerator Aim(List<One> turning, Action alive, bool timed)
        {
            var start = turning.ToDictionary(o => o, o => o.Yaw.localRotation);
            if (timed) foreach (One o in turning) { o.From = o.To = -1; }
            float began = Time.fixedTime;
            while (Time.fixedTime - began < 45 && turning.Any(o => Off(o) > .1f))
            {
                yield return new WaitForFixedUpdate();
                alive();
                foreach (One o in turning)
                {
                    Reach.Call(o.Turret, "AimToTarget", o.Target);
                    if (!timed) continue;
                    // between the first and the last degrees it turns at full speed
                    float gone = Quaternion.Angle(start[o], o.Yaw.localRotation), least = o.Mount == "sock" ? 3 : 5, most = o.Mount == "sock" ? 24 : 60;
                    if (o.From < 0 && gone >= least) { o.From = Time.fixedTime; o.Low = gone; }
                    if (o.From > 0 && gone <= most) { o.To = Time.fixedTime; o.High = gone; }
                }
            }
        }

        // Who sits where, before the guns have moved.
        static void Crew(One o, Vessel vessel)
        {
            Report.Result result = o.Result;
            Part p = o.Part;
            bool loader = (bool)Reach.Get(o.Design, "Loader"), crewed = (bool)Reach.Get(o.Design, "Crewed");
            int seats = (crewed ? 1 : 0) + (loader ? 1 : 0), shown = crewed ? seats : 0;
            if (p.CrewCapacity != seats) result.Fail(p.CrewCapacity + " seats instead of " + seats);
            if (p.protoModuleCrew.Count != seats) result.Fail(p.protoModuleCrew.Count + " kerbals aboard instead of " + seats);
            List<Transform> holders = p.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("KerbachCrew ")).ToList();
            if (holders.Count != shown) result.Fail(holders.Count + " figures are shown instead of " + shown);
            if (o.Yaw != null) o.YawWas = Mathf.DeltaAngle(0, o.Yaw.localEulerAngles.y);
            if (shown == 0) return;
            string mount = o.Mount;
            float half = GunDesignTests.Number(o.Design, "HalfWidth"), back = GunDesignTests.Number(Activator.CreateInstance(WindowTests.Find("TurretShape"), o.Design), "back");
            var places = new List<Vector3>();
            foreach (ProtoCrewMember c in p.protoModuleCrew.OrderBy(c => c.seatIdx))
            {
                Transform holder = holders.FirstOrDefault(t => t.name == "KerbachCrew " + c.name);
                if (holder == null) { result.Fail("no figure of " + c.name + " in seat " + (c.seatIdx + 1)); continue; }
                o.Heads.Add(holder); o.Looked.Add(holder.forward);
                float tilt = Vector3.Angle(holder.up, -vessel.ReferenceTransform.forward);
                List<Transform> bones = holder.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("bn_")).ToList();
                Transform head = bones.FirstOrDefault(t => t.name == "bn_headPivot_b01");
                if (head == null) { result.Fail("the figure in seat " + (c.seatIdx + 1) + " has no head"); continue; }
                float low = bones.Min(t => p.transform.InverseTransformPoint(t.position).y), high = bones.Max(t => p.transform.InverseTransformPoint(t.position).y);
                Vector3 at = o.Yaw.InverseTransformPoint(head.position);
                places.Add(at);
                result.Notes.Add(string.Format("seat {0}: head up within {1:0} degrees, joints from {2:0.00} to {3:0.00} m outside the skin, head {4} from the turret's middle (right, up, ahead)", c.seatIdx + 1, tilt, low, high, at.ToString("0.00")));
                if (tilt > (mount == "ball" ? 60 : 50)) result.Fail("seat " + (c.seatIdx + 1) + ": sits upside down or on the side, " + tilt.ToString("0") + " degrees");
                if (mount != "dome" && low < -.03f) result.Fail("seat " + (c.seatIdx + 1) + ": " + (-low * 100).ToString("0") + " cm of the kerbal are inside the aircraft");
                // in a ring he sits behind the grips and looks along the guns
                foreach (Transform b in o.Barrels)
                {
                    float beside = Mathf.Abs(o.Yaw.InverseTransformPoint(b.position).x - at.x);
                    if (mount != "ring" && beside < half + .08f && at.z > -back - .1f) result.Fail(string.Format("seat {0}: the head is {1:0.00} m beside a gun's line, whose half width is {2:0.00}", c.seatIdx + 1, beside, half));
                }
            }
            if (!loader || places.Count < 2) return;
            float apart = Vector3.Distance(places[0], places[1]);
            result.Notes.Add("the two heads are " + apart.ToString("0.00") + " m apart");
            if (apart < .4f) result.Fail("gunner and loader sit in each other, " + apart.ToString("0.00") + " m apart");
            float gun = o.Barrels.Average(b => o.Yaw.InverseTransformPoint(b.position).x);
            if (!(bool)Reach.Get(o.Design, "Astride") && (places[0].x - gun) * (places[1].x - gun) >= 0) result.Fail("gunner and loader sit on the same side of the guns");
        }

        static void Pictures(List<One> all, Vessel vessel, Report report, Report.Result summary, string name)
        {
            Part root = vessel.rootPart;
            foreach (string where in new[] { "top", "below", "side" })
            {
                bool below = where == "below", side = where == "side";
                List<One> some = all.Where(o => o.Below == below && o.Side == side && o.Turns).ToList();
                if (some.Count == 0) continue;
                var views = new List<Photo.View>();
                foreach (One o in some)
                {
                    float ring = o.Mount == "sock" ? .5f : GunDesignTests.Number(o.Design, "ring"), up = below ? .45f : -.45f;
                    Vector3 at = root.transform.InverseTransformPoint(o.Part.transform.position + o.Part.transform.up * .35f * Mathf.Max(ring, .6f));
                    views.AddRange(new[] { new Vector3(.8f, .7f, up), new Vector3(1, 0, up / 3), new Vector3(-.6f, -.7f, up * 1.6f) }.Select(d => side ? new Vector3(.8f, d.y, -.3f) : d).Select(d => new Photo.View { From = d, At = at, Distance = 2.8f * Mathf.Max(ring, .9f) }));
                }
                string file = name + "_" + where + ".jpg";
                Photo.Views(new List<Part> { root }.Concat(vessel.parts.Where(p => p != root)).ToList(), Path.Combine(report.Folder, file), views);
                summary.Pictures.Add(file);
                summary.Notes.Add(file + ", a row each: " + string.Join(", ", some.Select(o => o.Name).ToArray()));
            }
        }

        // BDArmory uses its bullets again, and then their age starts at 0. But every bullet older than 5 s is set back by 1 s for its smoke trail (PooledBullet.SetTracerPosition):
        // taken for a new shell, it was measured along a straight line from the muzzle, some 5 m beside the point. That was the 75 mm turrets' "1 of 3 astray" until 2026-12-31.
        internal static bool Fresh(float age, float before) { return age < before && age < .5f; }

        static void Judge(Shell s)
        {
            if (s.Age > .3f) s.Of.Misses.Add(s.Miss);
            if (s.Miss >= 2 || s.Age <= .3f) s.Of.Result.Notes.Add(string.Format("shell first seen after {0:0.00} s, last {1:0.00} s old: {2:0.0} m beside the point{3}", s.Born, s.Age, s.Miss, s.Age > .3f ? "" : ", too young to count"));
        }

        // All at once, each held on its own target; how near do the shells come to it?
        static IEnumerator Shoot(List<One> all, List<One> turning, Vessel vessel, float seconds, Report report, Report.Result summary, Action alive)
        {
            Type bullets = all[0].Weapon.GetType().Assembly.GetType("BDArmory.Bullets.PooledBullet");
            if (bullets == null) { summary.Fail("test: BDArmory's class PooledBullet was not found"); yield break; }
            foreach (One o in all.Where(o => !turning.Contains(o))) o.Target = o.Barrels[0].position + o.Barrels[0].forward * 150;
            foreach (One o in all) GunDesignTests.Trigger(o.Weapon, true);
            var flying = new Dictionary<int, Shell>();
            float began = Time.fixedTime;
            bool on = true, pictured = false;
            var self = new HashSet<One>();
            while (Time.fixedTime - began < seconds + 1)
            {
                yield return new WaitForFixedUpdate();
                alive();
                foreach (One o in turning) Reach.Call(o.Turret, "AimToTarget", o.Target);
                foreach (One o in all) if ((bool)Reach.Get(o.Weapon, "pointingAtSelf")) self.Add(o);
                if (on && Time.fixedTime - began > seconds) { on = false; foreach (One o in all) GunDesignTests.Trigger(o.Weapon, false); }
                foreach (UnityEngine.Object b in UnityEngine.Object.FindObjectsOfType(bullets))
                {
                    int id = b.GetInstanceID();
                    float age = (float)Reach.Get(b, "timeAlive");
                    Vector3 at = ((Component)b).transform.position;
                    Shell s;
                    if (!flying.TryGetValue(id, out s) || Fresh(age, s.Age))
                    {
                        if (s != null) Judge(s);
                        One of = all.FirstOrDefault(o => o.Part == (Part)Reach.Get(b, "sourceWeapon"));
                        if (of == null) { flying.Remove(id); continue; }
                        flying[id] = s = new Shell { Of = of, Born = Time.fixedTime - began, At = of.Barrels.OrderBy(t => (t.position - at).sqrMagnitude).First().position };
                    }
                    Vector3 way = at - s.At;
                    float along = way.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector3.Dot(s.Of.Target - s.At, way) / way.sqrMagnitude);
                    s.Miss = Mathf.Min(s.Miss, (s.At + way * along - s.Of.Target).magnitude);
                    s.At = at; s.Age = age;
                }
                if (pictured || Time.fixedTime - began < .5f) continue;
                pictured = true;
                yield return FlightTests.Screen(report, summary, "turret_designs_firing" + (all.Count > 5 ? "" : "_" + all.Count));
            }
            foreach (Shell s in flying.Values) Judge(s);      // younger ones have not flown 150 m
            foreach (One o in all)
            {
                Reach.Call(o.Weapon, "DisableWeapon");
                // a shell fired in the last moment has not got there
                List<float> there = o.Misses.Where(m => m < 100).OrderBy(m => m).ToList();
                int near = there.Count(m => m < 2);
                o.Result.Notes.Add(string.Format("{0} shells seen, {1} flew 150 m, {2} of them within 2 m of the point aimed at, half of them within {3}", o.Misses.Count, there.Count, near, there.Count == 0 ? "?" : there[there.Count / 2].ToString("0.0") + " m"));
                if (self.Contains(o)) o.Result.Fail("BDArmory held its fire at times: the guns point at the aircraft itself");
                if (there.Count == 0) o.Result.Fail(o.Misses.Count == 0 ? "did not fire" : "no shell reached the target's distance");
                else if (near < .8f * there.Count) o.Result.Fail("only " + near + " of " + there.Count + " shells came within 2 m of the target");
            }
        }

        static IEnumerator Seats(List<One> all, string label, Report report, Action alive)
        {
            GameEvents.onHideUI.Fire();
            foreach (One o in all.Where(o => o.Heads.Count > 0))
                foreach (ProtoCrewMember c in o.Part.protoModuleCrew.OrderBy(c => c.seatIdx).ToList())
                {
                    alive();
                    string seat = "view from seat " + (c.seatIdx + 1) + ": ";
                    if (c.KerbalRef == null || c.seat == null) { o.Result.Fail(seat + c.name + " is not in the interior"); continue; }
                    if (!CameraManager.Instance.SetCameraIVA(c.KerbalRef, true)) { o.Result.Fail(seat + "none"); continue; }
                    yield return new WaitForSecondsRealtime(1);
                    yield return new WaitForEndOfFrame();
                    float off = Vector3.Angle(InternalSpace.InternalToWorld(InternalCamera.Instance.transform.rotation) * Vector3.forward, o.Barrels[0].forward);
                    o.Result.Notes.Add(seat + off.ToString("0") + " degrees from the guns' direction");
                    if (off > 45 && !(o.Side && o.Mount == "ring")) o.Result.Fail(seat + off.ToString("0") + " degrees away from the guns' direction");
                    string file = label + "_seat_" + new string(o.Name.Select(x => char.IsLetterOrDigit(x) ? x : '_').ToArray()) + "_" + (c.seatIdx + 1) + ".jpg";
                    Photo.Screen(Path.Combine(report.Folder, file));
                    o.Result.Pictures.Add(file);
                }
            CameraManager.Instance.SetCameraFlight();
            GameEvents.onShowUI.Fire();
            yield return new WaitForSecondsRealtime(1);
        }
    }
}
