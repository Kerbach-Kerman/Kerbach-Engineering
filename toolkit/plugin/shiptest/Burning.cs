// A TRIAL, not part of the mod: the ship's own hit points, and a fire that takes them bit by bit. BDArmory's hit points of the one part only show how much is left: they are set to that
// share again and again and never to nothing, so that BDArmory can't destroy the part. At no hit points she is burnt out: no engines, no pumps, and she drifts as a wreck.
using System;
using System.Collections.Generic;
using System.Globalization;
using BDArmory.Damage;
using UnityEngine;

namespace KerbachShipTest
{
    public class KerbachTestFire : PartModule
    {
        // from the designer's window for its Essex: mm of deck; where hangar and machinery lie, metres ahead of her middle; a minute of fire
        [KSPField] public float flightDeck = 0, hangarDeck = 64, armorDeck = 38, hangarFrom = -107, hangarTo = 92, enginesFrom = -70, enginesTo = 20, feed = .032f, fight = .0386f, hitPoints = 30800;
        [KSPField] public bool parked = true, closed = false;
        [KSPField(isPersistant = true)] public float left = -1, fire = 0, lost = 0;
        [KSPField(guiActive = true, guiName = "Hit points")] public string leftText = "";
        [KSPField(guiActive = true, guiName = "Fire")] public string fireText = "";
        const float Least = .01f;                                            // of BDArmory's hit points, however badly she burns

        public class Burst { public string Name, Kind, Where, From; public float Tnt, Kilograms, Along, HitPoints, Fire; }      // From: how the bomb was recognized
        public readonly List<Burst> Bursts = new List<Burst>();
        KerbachTestShip ship; HitpointTracker tracker; Blaze blaze; float due;

        public float Share { get { return blaze == null ? 1 : Mathf.Clamp(blaze.left / blaze.full, Least, 1); } }
        public float Left { get { return blaze.left; } }
        public float Fire { get { return blaze.fire; } }
        public bool BurntOut { get { return blaze.BurntOut; } }
        public float BarShows { get { return tracker.Hitpoints / tracker.GetMaxHitpoints(); } }          // what BDArmory has now
        public void Try(float hitPointsLeft, float burning) { blaze.left = hitPointsLeft; blaze.fire = burning; }

        public override void OnStart(StartState state)
        {
            ship = part.FindModuleImplementing<KerbachTestShip>(); tracker = part.FindModuleImplementing<HitpointTracker>();
            blaze = new Blaze { full = hitPoints, left = left < 0 ? hitPoints : left, fire = fire, lost = lost, feed = feed, fight = fight };
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || blaze == null || ship == null || ship.Inside == null || vessel == null || vessel.packed) return;
            due += TimeWarp.fixedDeltaTime; if (due < .2f) return;
            blaze.Step(due * ship.hurry / 60, ship.Power ? 1 : 0); due = 0; left = blaze.left; fire = blaze.fire; lost = blaze.lost;
            if (blaze.BurntOut) ship.Inside.power = false;
            Keep();
            leftText = blaze.left.ToString("N0") + " of " + blaze.full.ToString("N0") + (blaze.BurntOut ? ", burnt out" : ""); fireText = fire <= 0 ? "none" : (fire * 100).ToString("0") + " %, " + (lost * 100).ToString("0") + " % of the aircraft below lost";
        }

        /// <summary>BDArmory's bar shows what is left of the ship.</summary>
        public void Keep() { if (tracker != null) tracker.Hitpoints = tracker.GetMaxHitpoints() * Share; }

        /// <summary>An explosion on or in her, above water. y: metres ahead of her middle; info: the bomb's part, if it is known.</summary>
        public void Explodes(AvailablePart info, string from, float tnt, float y)
        {
            float kilograms = 0, pierces = 0;
            if (info != null) { if (info.partPrefab != null) kilograms = info.partPrefab.mass * 1000; if (info.partConfig != null && info.partConfig.HasValue("kerbachPierces")) float.TryParse(info.partConfig.GetValue("kerbachPierces"), NumberStyles.Float, CultureInfo.InvariantCulture, out pierces); }
            float own = Charge(info); BombKind kind = Bomb.Kind(pierces, own > 0 ? own : tnt, kilograms);
            BombHit h = Bomb.Strike(kind, pierces, tnt, flightDeck, hangarDeck, armorDeck, (y > hangarFrom && y < hangarTo), (y > enginesFrom && y < enginesTo), Mathf.Abs(y) < ship.length * .3f, parked, closed);
            blaze.Hit(h);                                                    // not Keep() yet: BDArmory takes its own damage after this, and with 1 % on the bar that destroyed the burnt-out wreck (2026-12-31). ShipHits.After does it
            var b = new Burst { Name = info == null ? "unknown" : info.title, Kind = kind == BombKind.ArmorPiercing ? "armor-piercing" : "high-explosive", Where = h.where, From = from, Tnt = tnt, Kilograms = kilograms, Along = y, HitPoints = h.hitPoints, Fire = h.fire };
            if (Bursts.Count < 500) Bursts.Add(b);
            Debug.Log(string.Format("[KerbachShipTest] {0} ({1}, known by {2}, {3:0} kg with {4:0} kg TNT) bursts in the {5} {6:0} m ahead: {7:0} hit points, fire {8:0.00}", b.Name, b.Kind, from, kilograms, tnt, b.Where, y, b.HitPoints, b.Fire));
        }
        /// <summary>kg of TNT in the bomb's own .cfg, 0 if unknown. What kind it is must not depend on the blast BDArmory reports: a 500 kg bomb that burst with 1 kg was taken for armor-piercing.</summary>
        static float Charge(AvailablePart info)
        {
            if (info == null || info.partPrefab == null) return 0;
            foreach (PartModule m in info.partPrefab.Modules) if (m.moduleName == "BDExplosivePart") { object tnt = m.Fields.GetValue("tntMass"); if (tnt is float) return (float)tnt; }
            return 0;
        }
        public void Torpedoed(float tnt) { blaze.Hit(1500 * Bomb.Size(tnt, 300)); }
    }
}
