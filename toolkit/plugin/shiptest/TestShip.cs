// A TRIAL, not part of the mod: one part as large as an Essex-class carrier that floats, drives, floods, lists and sinks.
// KerbachWater (KerbachWater.dll) does the water outside; Flooding.cs the water inside; Drive.cs the engines; ShipHits.cs turns BDArmory's hits into holes.
// The part's origin is its centre of mass; the child HullFrame stands on the keel amidships. Holes and water are not saved with the game.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BDArmory.Damage;
using KerbachEngineering;
using KerbachEngineering.Water;
using UnityEngine;

[assembly: AssemblyTitle("KerbachShipTest")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]
[assembly: KSPAssemblyDependency("KerbachWater", 1, 0)]

namespace KerbachShipTest
{
    public class KerbachTestShip : PartModule, IPartMassModifier, IWaterHull
    {
        // as in tests/ShipTests.cs, which works out full and keel (the centre of mass over the keel) and prints them
        [KSPField] public float length = 250, beam = 28.3f, draft = 8.4f, depth = 16.6f, weight = 36960, full = 3, keel = 8.8f, deck = 21.6f;       // deck: top of the flight deck over the keel
        [KSPField] public int bays = 16;
        [KSPField] public string walls = "-1,-.72,.72,1";
        [KSPField] public float armorDeck = 9.8f, doors = .004f, upper = .01f, pumps = .3f;
        [KSPField] public float horsepower = 150000, screw = 4.6f, rudder = 45;            // metres across a propeller; m2
        [KSPField] public int shafts = 4;

        [KSPField(guiActive = true, guiName = "Flooding speed"), UI_FloatRange(minValue = 1, maxValue = 60, stepIncrement = 1)] public float hurry = 30;
        [KSPField(guiActive = true, guiName = "List")] public string listText = "";
        [KSPField(guiActive = true, guiName = "Water inside")] public string waterText = "";
        [KSPField(guiActive = true, guiName = "Engines")] public string engineText = "";
        [KSPField(guiActive = true, guiName = "Last hit")] public string struck = "none";

        // the stability trial (Loads.cs): which load she carries, -1: none of them; and a weight shifted to starboard, t x m, to see how far she leans
        [KSPField] public int load = -1; [KSPField] public float vee = .8f; public float shifted; float added; public float Mass { get { return load < 0 ? keel : KerbachShipTest.Load.All[load].mass; } }

        // for the tests; throttle and steer below -5: the player's own keys count
        public float throttle = -10, steer = -10;
        public class Strike { public string Kind; public float Tnt, Away, Wide, Tall, Along, Height; public bool Starboard, UnderWater; public int Opened; }
        public readonly List<Strike> Strikes = new List<Strike>();

        ShipForm form; WaterHull hull; Flooding flooding; Drive drive; Transform frame;
        bool listening; float ahead, inside, due, angle; Vector3 moment; double spent; int spentSteps;
        const float Every = .2f;                                                        // seconds of the game between two steps of the flooding

        public WaterHull Hull { get { return hull; } }
        public Transform HullFrame { get { return frame; } }
        public Vector3 RudderAt { get { return new Vector3(0, -length * .46f, -draft * .45f); } }
        public float RudderArea { get { return rudder * (drive == null ? 1 : drive.Wash(ahead, 1.025f)); } }
        public float RudderAngle { get { return angle; } }

        public Flooding Inside { get { return flooding; } }
        public float WaterInside { get { return inside; } }                             // t
        public float Thrust { get { return drive == null ? 0 : drive.thrust; } }         // kN
        public float EnginesAt { get { return drive == null ? 0 : drive.now; } }         // share of full power, minus: astern
        public bool Power { get { return flooding.power; } }
        public double StepCost { get { return spentSteps == 0 ? 0 : spent / spentSteps; } }     // ms of our own code in a physics step, without KerbachWater
        Vector3 Up { get { return frame.InverseTransformDirection(FlightGlobals.getUpAxis(vessel.mainBody, frame.position)); } }
        float Height { get { return (float)FlightGlobals.getAltitudeAtPos((Vector3d)frame.position, vessel.mainBody); } }
        public float List { get { Vector3 u = Up; return Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg; } }              // plus: to starboard
        public float Trim { get { return -Mathf.Asin(Mathf.Clamp(Up.y, -1, 1)) * Mathf.Rad2Deg; } }                // plus: by the bow
        public float DraftHere { get { return form.Floats(hull, (float)vessel.mainBody.oceanDensity); } }          // how deep she should lie in this planet's sea
        public float DraftNow { get { return -Height; } }

        public override void OnStart(StartState state)
        {
            form = new ShipForm { length = length, beam = beam, draft = draft, depth = depth, weight = weight, full = full, vee = vee };
            if (load >= 0) Carry(load);
            hull = form.Water(24);
            flooding = new Flooding(form, bays, walls.Split(',').Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray(), armorDeck, doors, upper) { pumps = pumps };
            drive = new Drive { horsepower = horsepower, shafts = shafts, wide = screw };
            frame = part.FindModelTransform("HullFrame");
            if (frame == null) { Debug.LogError("[KerbachShipTest] the model has no HullFrame"); hull = null; return; }
            if (!HighLogic.LoadedSceneIsFlight) return;
            TimingManager.FixedUpdateAdd(TimingManager.TimingStage.FashionablyLate, Sail); listening = true;
        }

        void OnDestroy() { if (listening) TimingManager.FixedUpdateRemove(TimingManager.TimingStage.FashionablyLate, Sail); }

        // KSP adds this to the part's own mass, at its centre of mass; Sail adds the turning force for where the water really is.
        // BDArmory weighs its armor by the part's box, which made the ship 6,000 t too heavy. Her armor is in her weight already, so that is taken off again.
        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit)
        {
            if (tracker == null) tracker = part.FindModuleImplementing<HitpointTracker>();
            return inside + added - (tracker == null ? 0 : tracker.armorMass + tracker.HullMassAdjust);
        }
        HitpointTracker tracker;
        public ModifierChangeWhen GetModuleMassChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }

        /// <summary>Loads her as Loads.cs says; the hull stays as it is, so only loads for her own beam are right.</summary>
        public void Carry(int which)
        {
            KerbachShipTest.Load l = KerbachShipTest.Load.All[which]; if (load < 0 || Mathf.Abs(l.beam - beam) > .1f) { Debug.LogError("[KerbachShipTest] this hull can't carry \"" + l.name + "\""); return; }
            load = which; added += l.weight - weight; weight = form.weight = l.weight; part.CoMOffset = new Vector3(0, 0, keel - l.mass);      // z points down, the part's origin lies at "keel"
        }
        public string LoadName { get { return load < 0 ? "" : KerbachShipTest.Load.All[load].name; } }
        public float WindowSteady { get { return KerbachShipTest.Load.All[load].steady; } }
        public float WindowLean { get { return KerbachShipTest.Load.All[load].lean; } }
        public float FoundLean { get { return KerbachShipTest.Load.All[load].found; } }
        /// <summary>Metacentric height by the hull's own shape in this planet's sea, m.</summary>
        public float SteadyHere { get { return form.Steady(hull, (float)vessel.mainBody.oceanDensity, Mass); } }

        void Sail()
        {
            if (part == null || part.rb == null || vessel == null || vessel.packed || !vessel.loaded || frame == null || !vessel.mainBody.ocean) return;
            var watch = System.Diagnostics.Stopwatch.StartNew(); float step = TimeWarp.fixedDeltaTime; Vector3 up = Up; float height = Height;
            due += step;
            if (due >= Every) { flooding.Step(up, height, due * hurry); due = 0; }
            inside = flooding.Weigh(out moment);
            float g = (float)FlightGlobals.getGeeForceAtPosition(frame.position).magnitude;
            if (inside > 0)
            {
                Vector3 arm = moment / inside - frame.InverseTransformPoint(part.rb.worldCenterOfMass);
                part.AddTorque(frame.TransformDirection(Vector3.Cross(arm, up * (-inside * g))));
            }
            if (shifted != 0) part.AddTorque(frame.TransformDirection(Vector3.Cross(Vector3.right * shifted, up * -g)));
            float ask = throttle > -5 ? throttle : vessel.ctrlState.mainThrottle, turn = steer > -5 ? steer : vessel.ctrlState.yaw;
            angle = Mathf.MoveTowards(angle, Mathf.Clamp(turn, -1, 1) * 35, 5 * step);
            drive.Step(ask, flooding.power, step);
            float speed = frame.InverseTransformDirection(part.rb.velocity + Krakensbane.GetFrameVelocityV3f()).y; Vector3 bow = frame.TransformDirection(Vector3.up); ahead = speed;
            drive.Push(form, up, height, speed, (float)vessel.mainBody.oceanDensity, (at, push) => part.AddForceAtPosition(bow * push, frame.TransformPoint(at)));
            spent += watch.Elapsed.TotalMilliseconds; spentSteps++;
        }

        void Update()
        {
            if (!listening || frame == null || vessel == null || Time.frameCount % 15 != 0) return;
            float list = List, trim = Trim;
            listText = Mathf.Abs(list).ToString("0.0") + "° to " + (list >= 0 ? "starboard" : "port") + ", " + Mathf.Abs(trim).ToString("0.0") + "° by the " + (trim >= 0 ? "bow" : "stern");
            waterText = inside.ToString("N0") + " t, " + flooding.Holed + " compartments holed" + (flooding.power ? "" : ", no power");
            engineText = (drive.now * 100).ToString("0") + " % of their power, thrust " + drive.thrust.ToString("N0") + " kN";
        }

        /// <summary>The nearest point of the hull, both as places in the world.</summary>
        public Vector3 Nearest(Vector3 point) { return form == null || frame == null ? point : frame.TransformPoint(form.Nearest(frame.InverseTransformPoint(point))); }
        public float Away(Vector3 point) { return form == null || frame == null ? 999 : form.Away(frame.InverseTransformPoint(point), deck); }
        public bool OnDeck(Vessel v) { Vector3 p = frame.InverseTransformPoint(v.CoM); return Mathf.Abs(p.x) < 20 && Mathf.Abs(p.y) < length / 2 + 6 && -p.z > deck && -p.z < deck + 10; }
        public bool Within(Vector3 point) { if (form == null || frame == null) return false; Vector3 p = frame.InverseTransformPoint(point); return Mathf.Abs(p.x) < form.Half(p.y, -p.z); }

        /// <summary>An explosion or a shot at this point of the world. away: metres between the charge and the hull. tnt: kg; caliber: mm, for a shot that only makes a small hole.</summary>
        public Strike Struck(string kind, Vector3 point, float tnt, float away, float caliber)
        {
            if (flooding == null) return null;
            Vector3 at = frame.InverseTransformPoint(point); float wide, tall; int inward; bool under = FlightGlobals.getAltitudeAtPos((Vector3d)point, vessel.mainBody) < 0;
            if (caliber > 0) { wide = tall = caliber / 1000; inward = 0; }
            else { Hole.Size(tnt, under, out wide, out tall, out inward); float weaker = Mathf.Clamp01(1 - away / Mathf.Max(1, wide)); wide *= weaker; tall *= weaker; }
            var s = new Strike { Kind = kind, Tnt = tnt, Away = away, Wide = wide, Tall = tall, Along = at.y, Height = -at.z, Starboard = at.x >= 0, UnderWater = under };
            if (wide > 0 && -at.z < depth) s.Opened = flooding.Hit(s.Starboard, at.y, Mathf.Clamp(-at.z, 0, depth), wide, tall, inward);
            if (Strikes.Count < 500) Strikes.Add(s);
            struck = string.Format("{0}, {1} {2:0} m {3} of the middle, {4:0} m over the keel: {5}", kind, s.Starboard ? "starboard" : "port", Mathf.Abs(at.y), at.y >= 0 ? "ahead" : "astern", -at.z, s.Opened == 0 ? "no compartment opened" : string.Format("hole of {0:0.0} x {1:0.0} m, {2} compartments", wide, tall, s.Opened));
            Debug.Log("[KerbachShipTest] " + struck + string.Format(" ({0:0} kg TNT, {1:0.0} m away)", tnt, away));
            return s;
        }

        /// <summary>Without a weapon: a torpedo at this place of the side.</summary>
        public void Torpedo(bool starboard, float y)
        {
            float h = draft * .5f; Struck("Torpedo", frame.TransformPoint(new Vector3((starboard ? 1 : -1) * form.Half(y, h), y, -h)), 320, 0, 0);
        }

        [KSPEvent(guiActive = true, guiName = "Torpedo to starboard, amidships")] public void StarboardEvent() { Torpedo(true, 0); }
        [KSPEvent(guiActive = true, guiName = "Five torpedoes to port")] public void PortEvent() { foreach (float y in new[] { -60f, -25f, 10f, 45f, 75f }) Torpedo(false, y); }
        [KSPEvent(guiActive = true, guiName = "Tear the bow open")] public void BowEvent() { foreach (float y in new[] { 110f, 90f, 70f, 50f }) { Torpedo(true, y); Torpedo(false, y); } }
        [KSPEvent(guiActive = true, guiName = "Mend and pump dry")] public void MendEvent() { flooding.Mend(); struck = "none"; }
    }
}
