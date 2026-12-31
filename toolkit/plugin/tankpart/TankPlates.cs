// Damage by plate. BDArmory keeps one thickness for a part. Harmony wraps the methods that work out a hit: before one runs, the figures of the plate that was hit stand in BDArmory's
// module; afterwards what is left of them is kept for that plate, and the part's mean figures come back. Tried out in KSP with ../tanktest (FaceArmor.cs).
// The slope isn't counted here: BDArmory works it out from the direction of the shot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Damage;
using BDArmory.Settings;
using HarmonyLib;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>The plates of one part.</summary>
    public class PlateSet
    {
        readonly TankPiece piece; readonly HitpointTracker tracker; readonly Transform frame; readonly List<PlatePlace> plates; readonly float[] full, now; readonly string[] names;
        int face = -1;                                                      // the plate whose figures stand in BDArmory's module; -1: the whole part's

        public bool Hurt { get { return Enumerable.Range(0, now.Length).Any(i => now[i] < full[i]); } }

        /// <summary>frame: the object in whose axes the plates are given. left: ToString of an earlier one, or "".</summary>
        public PlateSet(TankPiece piece, HitpointTracker tracker, Transform frame, List<PlatePlace> plates, TankDesign d, string left)
        {
            this.piece = piece; this.tracker = tracker; this.frame = frame; this.plates = plates;
            // a turret's underside hangs over the hull and has no plate of its own in the window
            Func<string, bool> known = tag => Array.IndexOf(TankDesign.Plates, tag) >= 0; full = plates.Select(p => !known(p.tag) ? 15 : d.Has(p.tag) ? Mathf.Max(1, (float)(d.N(p.tag) * d.Strength(p.tag))) : 1).ToArray(); names = plates.Select(p => known(p.tag) ? TankDesign.PlateNames[Array.IndexOf(TankDesign.Plates, p.tag)] : "Underside").ToArray();
            float n; float[] kept = left.Split(',').Select(w => float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? n : -1).ToArray(); now = kept.Length == full.Length && !kept.Contains(-1) && HighLogic.LoadedSceneIsFlight ? kept.Select((k, i) => Mathf.Min(k, full[i])).ToArray() : (float[])full.Clone();
        }

        public override string ToString() { return string.Join(",", now.Select(x => x.ToString("R", CultureInfo.InvariantCulture)).ToArray()); }

        /// <summary>The plate at this point of the world, whose surface looks that way. Without a direction, the one the point is furthest outside of.</summary>
        public int Find(Vector3 normal, Vector3 point) { return Find(plates, normal.sqrMagnitude > .25f ? frame.InverseTransformDirection(normal).normalized : Vector3.zero, frame.InverseTransformPoint(point)); }

        public static int Find(List<PlatePlace> plates, Vector3 way, Vector3 at)
        {
            int best = 0; float most = float.MinValue;
            for (int i = 0; i < plates.Count; i++) { float outside = Vector3.Dot(at, plates[i].n) - plates[i].d, score = way == Vector3.zero ? outside : Vector3.Dot(way, plates[i].n) - Mathf.Abs(outside) - .02f * (at - plates[i].mid).magnitude; if (score > most) { most = score; best = i; } }
            return best;
        }

        // One hit may set off another on the same part, so the plate that stood there before comes back afterwards.
        public int Enter(int next) { int before = face; Keep(); face = next; Put(); return before; }

        public void Leave(int before)
        {
            Keep(); face = before; Put();
        }

        /// <summary>The plate whose figures stand in BDArmory's module: what it is called, and what BDArmory reckons with, in mm.</summary>
        public string Name { get { return face < 0 ? "" : names[face]; } }
        public float Thick { get { return face < 0 ? 0 : tracker.Armor; } }
        public void Tell(string text) { piece.struck = text; }

        void Keep() { if (face >= 0) now[face] = tracker.Armor; }
        float Tons(float mm, float m2) { return mm / 1000 * m2 * tracker.Density / 1000; }

        void Put()
        {
            if (face < 0) { Whole(); return; }
            float area = Mathf.Max(.05f, plates[face].area); tracker.StartingArmor = full[face]; tracker.Armor = tracker.Armour = now[face]; tracker.StartingArmorQty = Tons(full[face], area); tracker.totalArmorQty = Tons(now[face], area); tracker.ArmorRemaining = 100 * now[face] / full[face];
        }

        /// <summary>No hit is being worked out: BDArmory sees the part as a whole.</summary>
        public void Rest() { if (tracker != null && face < 0) Whole(); }

        // the weight of all plates, and the mean thickness for all that still knows one only
        void Whole()
        {
            float sum = 0, start = 0, rest = 0; for (int i = 0; i < full.Length; i++) { float a = Mathf.Max(.05f, plates[i].area); sum += a; start += full[i] * a; rest += now[i] * a; }
            tracker.StartingArmor = start / sum; tracker.Armor = tracker.Armour = rest / sum; tracker.StartingArmorQty = Tons(start, 1); tracker.totalArmorQty = Tons(rest, 1); tracker.armorMass = tracker.totalArmorQty * BDArmorySettings.ARMOR_MASS_MOD; tracker.ArmorRemaining = 100 * rest / start;
        }
    }

    public struct TankVisit { public PlateSet Plates; public int Before; public string Plate, Of; public float Thick, Mass, Mm; public double Way; public Vector3 Flies; }

    /// <summary>What a hit did, in words. Apart from KSP, so that tests/part.sh can read it.</summary>
    public static class HitReport
    {
        /// <summary>angle: between the shot and a line square to the plate. pierces below 0: a shell that works by its charge, so its own punch says nothing.</summary>
        public static string Text(string plate, float thick, float angle, float pierces, bool bounced)
        {
            float counts = Counts(thick, angle); string wall = plate + ", " + thick.ToString("0") + " mm" + (angle >= 10 ? " hit at " + angle.ToString("0") + "°, counts as " + counts.ToString("0") + " mm" : "");
            return pierces < 0 ? wall : wall + (bounced ? ": bounced off, " : pierces >= counts ? ": pierced, " : ": held, ") + "shell pierces " + pierces.ToString("0") + " mm";
        }
        /// <summary>The way through the plate, as BDArmory reckons it.</summary>
        public static float Counts(float thick, float angle) { return thick / Mathf.Max(.01f, Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad))); }
    }

    // not earlier: wrapping a method makes BDArmory's settings class start
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class TankPlatesPatch : MonoBehaviour
    {
        void Start()
        {
            try { Debug.Log("[KerbachTanks] damage by plate: " + Apply(new Harmony("KerbachTanks")) + " methods of BDArmory wrapped"); }
            catch (Exception e) { Debug.LogError("[KerbachTanks] damage by plate can't be put into BDArmory: " + e); }
        }

        // BDArmory's method and our prefix for it. The parameters' names must be BDArmory's.
        public static Dictionary<MethodBase, string> Targets()
        {
            Assembly bda = typeof(HitpointTracker).Assembly; var all = new Dictionary<MethodBase, string>();
            foreach (string[] t in new[] { new[] { "BDArmory.Bullets.PooledBullet", "BulletHitAnalysis", "Bullet" }, new[] { "BDArmory.Bullets.PooledRocket", "HitAnalysis", "Rocket" }, new[] { "BDArmory.Utils.ProjectileUtils", "CalculateExplosiveArmorDamage", "Blast" }, new[] { "BDArmory.FX.ExplosionFx", "ExecutePartBlastEvent", "Event" } })
            {
                Type type = bda.GetType(t[0]); MethodInfo m = type == null ? null : type.GetMethod(t[1], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                if (m == null) throw new Exception("BDArmory has no " + t[0] + "." + t[1]); all[m] = t[2];
            }
            return all;
        }

        public static int Apply(Harmony harmony) { foreach (var t in Targets()) Wrap(harmony, t.Key, t.Value); return Targets().Count; }
        public static void Wrap(Harmony harmony, MethodBase method, string before) { harmony.Patch(method, new HarmonyMethod(typeof(TankPlatesPatch), before), null, null, new HarmonyMethod(typeof(TankPlatesPatch), before == "Bullet" ? "AfterBullet" : "After")); }

        // On its way out a shell meets a plate from behind, and BDArmory has turned the direction of the surface round
        static void Bullet(PooledBullet __instance, BulletHit bulletHit, ref TankVisit __state)
        {
            Part part = Of(bulletHit.hit); Begin(part, bulletHit.isReverseHit ? -bulletHit.hit.normal : bulletHit.hit.normal, bulletHit.hit.point, ref __state); if (__state.Plates == null || bulletHit.isReverseHit) return;
            __state.Plate = __state.Plates.Name; __state.Thick = __state.Plates.Thick; __state.Of = part.vessel == null ? "" : part.vessel.GetName(); __state.Mm = __instance.caliber; __state.Mass = __instance.bulletMass; __state.Way = Met(__instance);
            __state.Flies = __instance.currentVelocity - (part.rb == null ? Vector3.zero : part.rb.velocity + Krakensbane.GetFrameVelocityV3f());
        }

        // BDArmory notes how far a shot has come, plus the steel it went through, only for a hit that it really works out: not for the shooter's own parts, nor for the same part a second time
        static readonly FieldInfo way = typeof(PooledBullet).GetField("distanceLastHit", BindingFlags.Instance | BindingFlags.NonPublic), fast = typeof(PooledBullet).GetField("impactSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
        static double Met(PooledBullet b) { return way == null ? 0 : (double)way.GetValue(b); }
        static ScreenMessage said;

        static void AfterBullet(PooledBullet __instance, BulletHit bulletHit, ref TankVisit __state)
        {
            if (__state.Plates == null) return;
            try { if (__state.Plate != null && fast != null && Met(__instance) != __state.Way) Report(__instance, bulletHit.hit, __state); }
            catch (Exception e) { Debug.LogWarning("[KerbachTanks] a hit could not be described: " + e.Message); }
            finally { __state.Plates.Leave(__state.Before); }
        }

        // BDArmory's own sum, which is internal
        public static readonly MethodInfo Sum = typeof(HitpointTracker).Assembly.GetType("BDArmory.Utils.ProjectileUtils").GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).FirstOrDefault(m => m.Name == "CalculatePenetration" && m.GetParameters().Length == 11);
        static float Punch(float mm, float speed, float kg, float factor, HitpointTracker t, bool sabot)
        {
            return Sum == null ? TankShells.Steel(mm, speed, kg) * factor : (float)Sum.Invoke(null, new object[] { mm, speed, kg, factor, t.Strength, t.vFactor, t.muParam1, t.muParam2, t.muParam3, sabot, 0f });
        }

        static void Report(PooledBullet b, RaycastHit hit, TankVisit s)
        {
            Part part = Of(hit); HitpointTracker t = part == null ? null : part.FindModuleImplementing<HitpointTracker>(); if (t == null) return; float speed = (float)fast.GetValue(b);
            string text = HitReport.Text(s.Plate, s.Thick, Vector3.Angle(s.Flies, -hit.normal), b.HEType == PooledBullet.PooledBulletTypes.Shaped ? -1 : Punch(s.Mm, speed, s.Mass, b.apBulletMod, t, b.sabot), b.hasRicocheted);
            s.Plates.Tell(text); if (s.Mm < 20) return;
            Debug.Log("[KerbachTanks] " + s.Of + " hit by " + b.sourceVesselName + ": " + text);
            Vessel own = FlightGlobals.ActiveVessel; if (own == null || own != part.vessel && own != b.sourceVessel) return;
            // one line that the next hit replaces, or an automatic cannon would fill the screen
            if (said != null) ScreenMessages.RemoveMessage(said); said = ScreenMessages.PostScreenMessage(s.Of + ": " + text, 8, ScreenMessageStyle.UPPER_CENTER);
        }

        static void Rocket(RaycastHit hit, ref TankVisit __state) { Begin(Of(hit), hit.normal, hit.point, ref __state); }
        static void Blast(Part hitPart, RaycastHit hit, ref TankVisit __state) { Begin(hitPart, hit.normal, hit.point, ref __state); }

        // BDArmory's class of this parameter is internal, so its properties are read by name
        static PropertyInfo eventPart, eventHit, eventPoint;
        static void Event(object eventToExecute, ref TankVisit __state)
        {
            if (eventPart == null) { Type t = eventToExecute.GetType(); eventHit = t.GetProperty("Hit"); eventPoint = t.GetProperty("HitPoint"); eventPart = t.GetProperty("Part"); }
            var part = (Part)eventPart.GetValue(eventToExecute, null); if (part == null || Of(part) == null) return;
            Begin(part, ((RaycastHit)eventHit.GetValue(eventToExecute, null)).normal, (Vector3)eventPoint.GetValue(eventToExecute, null), ref __state);
        }

        static Part Of(RaycastHit hit) { return hit.collider == null ? null : hit.collider.gameObject.GetComponentInParent<Part>(); }
        static PlateSet Of(Part part) { var piece = part.FindModuleImplementing<TankPiece>(); return piece == null ? null : piece.Plates; }

        static void Begin(Part part, Vector3 normal, Vector3 point, ref TankVisit state)
        {
            if (part == null) return; PlateSet plates = Of(part); if (plates == null) return;
            state.Before = plates.Enter(plates.Find(normal, point)); state.Plates = plates;                 // last: only then After takes the plate out again
        }

        // also runs if BDArmory's method fails
        static void After(ref TankVisit __state) { if (__state.Plates != null) __state.Plates.Leave(__state.Before); }
    }
}
