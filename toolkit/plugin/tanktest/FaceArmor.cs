// A trial for the tank designer: a different armor thickness on each side of one part.
// BDArmory keeps one thickness for a part. Harmony wraps the methods that work out a hit: before one runs, the figures of the side that was hit
// stand in BDArmory's module; afterwards what is left of them is kept for that side, and the part's own figures come back.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Damage;
using BDArmory.Settings;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyTitle("KerbachTankTest")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]

namespace KerbachTankTest
{
    public class KerbachTestFaceArmor : PartModule
    {
        public static readonly string[] Names = { "front", "rear", "right", "left", "top", "bottom" };
        // of a part whose nose is +y and whose roof is -z, as KSP's hangar turns it
        static readonly Vector3[] Out = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.back, Vector3.forward };

        [KSPField] public string plates = "";               // mm, in the order of Names
        [KSPField] public string areas = "";                // m2
        [KSPField(isPersistant = true)] public string left = "";
        [KSPField(guiActive = true, guiName = "Armor left")] public string shown = "";
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Armor by side"), UI_Toggle(enabledText = "on", disabledText = "off")] public bool on = true;

        public class Hit { public string Kind, Face; public float Before, After; }
        public readonly List<Hit> Hits = new List<Hit>();   // for the tests

        float[] full, now, area;
        HitpointTracker tracker;
        int face = -1;                                      // the side whose figures stand in BDArmory's module; -1: the whole part's

        public override void OnStart(StartState state)
        {
            full = Numbers(plates); area = Numbers(areas);
            now = left == "" ? (float[])full.Clone() : Numbers(left);
            tracker = part.FindModuleImplementing<HitpointTracker>();
            Show();
        }

        public override void OnSave(ConfigNode node) { if (now != null) node.SetValue("left", Text(now), true); }

        public float Left(int i) { return now[i]; }
        public float Full(int i) { return full[i]; }

        public void Repair()
        {
            now = (float[])full.Clone(); Hits.Clear();
            tracker.Hitpoints = tracker.GetMaxHitpoints();
            Whole(); Show();
        }

        // normal: of the surface that was hit, in the world; without one, the side nearest to the point
        public int FaceOf(Vector3 normal, Vector3 point)
        {
            Vector3 way = normal.sqrMagnitude > .25f ? part.transform.InverseTransformDirection(normal) : part.transform.InverseTransformPoint(point);
            return Nearest(way);
        }

        public static int Nearest(Vector3 way)
        {
            int best = 0;
            for (int i = 1; i < 6; i++) if (Vector3.Dot(way, Out[i]) > Vector3.Dot(way, Out[best])) best = i;
            return best;
        }

        // One hit may set off another on the same part, so the side that stood there before comes back afterwards.
        public int Enter(int next)
        {
            int before = face;
            Keep(); face = next; Put();
            return before;
        }

        public void Leave(int before, float thick, string kind)
        {
            Keep();
            if (Hits.Count < 200) Hits.Add(new Hit { Kind = kind, Face = Names[face], Before = thick, After = now[face] });
            face = before; Put(); Show();
        }

        void Keep() { if (face >= 0) now[face] = tracker.Armor; }

        float Tons(float mm, float m2) { return mm / 1000 * m2 * tracker.Density / 1000; }

        void Put()
        {
            if (face < 0) { Whole(); return; }
            tracker.StartingArmor = full[face];
            tracker.Armor = tracker.Armour = now[face];
            tracker.StartingArmorQty = Tons(full[face], area[face]);
            tracker.totalArmorQty = Tons(now[face], area[face]);
            tracker.ArmorRemaining = 100 * now[face] / full[face];
        }

        // the part as a whole: the weight of all plates, and the mean thickness for all that still knows one only
        void Whole()
        {
            float sum = area.Sum(), start = 0, rest = 0;
            for (int i = 0; i < 6; i++) { start += full[i] * area[i]; rest += now[i] * area[i]; }
            tracker.StartingArmor = start / sum;
            tracker.Armor = tracker.Armour = rest / sum;
            tracker.StartingArmorQty = Tons(start, 1);
            tracker.totalArmorQty = Tons(rest, 1);
            tracker.armorMass = tracker.totalArmorQty * BDArmorySettings.ARMOR_MASS_MOD;
            tracker.ArmorRemaining = 100 * rest / start;
        }

        void Show() { shown = string.Join(", ", now.Select(n => n.ToString("0")).ToArray()); }

        static float[] Numbers(string text)
        {
            float[] n = text.Split(',').Select(w => float.Parse(w, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            if (n.Length != 6) throw new Exception("[KerbachTankTest] six numbers are needed, not: " + text);
            return n;
        }

        static string Text(float[] n) { return string.Join(",", n.Select(x => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).ToArray()); }
    }

    public struct Visit { public KerbachTestFaceArmor Armor; public int Before; public float Thick; }

    // not earlier: wrapping a method makes BDArmory's settings class start
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class FaceArmorPatch : MonoBehaviour
    {
        void Start()
        {
            try { Debug.Log("[KerbachTankTest] armor by side: " + Apply(new Harmony("KerbachTankTest")) + " methods of BDArmory wrapped"); }
            catch (Exception e) { Debug.LogError("[KerbachTankTest] armor by side can't be put into BDArmory: " + e); }
        }

        // BDArmory's method and our prefix for it. The parameters' names must be BDArmory's.
        public static Dictionary<MethodBase, string> Targets()
        {
            Assembly bda = typeof(HitpointTracker).Assembly;
            var all = new Dictionary<MethodBase, string>();
            foreach (string[] t in new[] {
                new[] { "BDArmory.Bullets.PooledBullet", "BulletHitAnalysis", "Bullet" },
                new[] { "BDArmory.Bullets.PooledRocket", "HitAnalysis", "Rocket" },
                new[] { "BDArmory.Utils.ProjectileUtils", "CalculateExplosiveArmorDamage", "Blast" },
                new[] { "BDArmory.FX.ExplosionFx", "ExecutePartBlastEvent", "Event" } })
            {
                Type type = bda.GetType(t[0]);
                MethodInfo m = type == null ? null : type.GetMethod(t[1], BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
                if (m == null) throw new Exception("BDArmory has no " + t[0] + "." + t[1]);
                all[m] = t[2];
            }
            return all;
        }

        public static int Apply(Harmony harmony)
        {
            foreach (var t in Targets()) Wrap(harmony, t.Key, t.Value);
            return Targets().Count;
        }

        public static void Wrap(Harmony harmony, MethodBase method, string before)
        {
            harmony.Patch(method, new HarmonyMethod(typeof(FaceArmorPatch), before), null, null, new HarmonyMethod(typeof(FaceArmorPatch), "After"));
        }

        static void Bullet(BulletHit bulletHit, ref Visit __state) { Begin(Of(bulletHit.hit), bulletHit.hit, bulletHit.hit.point, ref __state); }
        static void Rocket(RaycastHit hit, ref Visit __state) { Begin(Of(hit), hit, hit.point, ref __state); }
        static void Blast(Part hitPart, RaycastHit hit, ref Visit __state) { Begin(hitPart, hit, hit.point, ref __state); }

        // BDArmory's class of this parameter is internal, so its properties are read by name
        static PropertyInfo eventPart, eventHit, eventPoint;
        static void Event(object eventToExecute, ref Visit __state)
        {
            if (eventPart == null)
            {
                Type t = eventToExecute.GetType();
                eventHit = t.GetProperty("Hit"); eventPoint = t.GetProperty("HitPoint"); eventPart = t.GetProperty("Part");
            }
            var part = (Part)eventPart.GetValue(eventToExecute, null);
            if (part == null || !part.Modules.Contains("KerbachTestFaceArmor")) return;
            Begin(part, (RaycastHit)eventHit.GetValue(eventToExecute, null), (Vector3)eventPoint.GetValue(eventToExecute, null), ref __state);
        }

        static Part Of(RaycastHit hit) { return hit.collider == null ? null : hit.collider.gameObject.GetComponentInParent<Part>(); }

        static void Begin(Part part, RaycastHit hit, Vector3 point, ref Visit state)
        {
            if (part == null) return;
            var armor = part.FindModuleImplementing<KerbachTestFaceArmor>();
            if (armor == null || !armor.on) return;
            int face = armor.FaceOf(hit.normal, point);
            state.Before = armor.Enter(face);
            state.Thick = armor.Left(face);
            state.Armor = armor;                            // last: only then After takes the side out again
        }

        // also runs if BDArmory's method fails
        static void After(MethodBase __originalMethod, ref Visit __state)
        {
            if (__state.Armor != null) __state.Armor.Leave(__state.Before, __state.Thick, __originalMethod.Name);
        }
    }
}
