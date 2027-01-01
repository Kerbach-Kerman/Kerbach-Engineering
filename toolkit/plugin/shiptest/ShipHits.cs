// Turns BDArmory's hits on the test ship into holes, and keeps the one part alive: its hit points are filled up again around every hit, so that only water sinks it.
// The same four methods of BDArmory are wrapped as for the tanks (../tankpart/TankPlates.cs); an explosion's charge and place are read by name.
using System;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Damage;
using HarmonyLib;
using UnityEngine;

namespace KerbachShipTest
{
    // not earlier: wrapping a method makes BDArmory's settings class start
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class ShipHits : MonoBehaviour
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        void Start()
        {
            try { Debug.Log("[KerbachShipTest] " + Apply(new Harmony("KerbachShipTest")) + " methods of BDArmory wrapped"); }
            catch (Exception e) { Debug.LogError("[KerbachShipTest] hits can't be read from BDArmory: " + e); }
        }

        public static int Apply(Harmony harmony)
        {
            Assembly bda = typeof(HitpointTracker).Assembly; int done = 0;
            foreach (string[] t in new[] { new[] { "BDArmory.Bullets.PooledBullet", "BulletHitAnalysis", "Bullet" }, new[] { "BDArmory.Bullets.PooledRocket", "HitAnalysis", "Rocket" }, new[] { "BDArmory.FX.ExplosionFx", "ExecutePartBlastEvent", "Blast" } })
            {
                Type type = bda.GetType(t[0]); MethodInfo m = type == null ? null : type.GetMethod(t[1], Any);
                if (m == null) throw new Exception("BDArmory has no " + t[0] + "." + t[1]);
                harmony.Patch(m, new HarmonyMethod(typeof(ShipHits), t[2]), null, null, new HarmonyMethod(typeof(ShipHits), "After")); done++;
            }
            return done;
        }

        static KerbachTestShip Of(Part part) { return part == null ? null : part.FindModuleImplementing<KerbachTestShip>(); }
        static KerbachTestShip Of(RaycastHit hit) { return hit.collider == null ? null : Of(hit.collider.gameObject.GetComponentInParent<Part>()); }

        static void Heal(KerbachTestShip ship) { var t = ship.part.FindModuleImplementing<HitpointTracker>(); if (t != null) t.Hitpoints = t.GetMaxHitpoints(); }

        static void Bullet(PooledBullet __instance, BulletHit bulletHit, ref KerbachTestShip __state)
        {
            __state = Of(bulletHit.hit); if (__state == null) return; Heal(__state);
            // an explosive shell's charge comes as a blast of its own; a shell that leaves again has already made its hole
            if (!bulletHit.isReverseHit) Tell(__state, "Shot of " + __instance.caliber.ToString("0") + " mm", bulletHit.hit.point, __instance.caliber);
        }

        static void Rocket(PooledRocket __instance, RaycastHit hit, ref KerbachTestShip __state)
        {
            __state = Of(hit); if (__state == null) return; Heal(__state);
            Tell(__state, "Rocket", hit.point, __instance.caliber);
        }

        static void Tell(KerbachTestShip ship, string kind, Vector3 at, float caliber) { try { ship.Struck(kind, at, 0, 0, caliber); } catch (Exception e) { Once(e.ToString()); } }

        static void Blast(object __instance, object eventToExecute, ref KerbachTestShip __state)
        {
            try
            {
                var part = Read(eventToExecute, "Part") as Part; __state = Of(part); if (__state == null) return; Heal(__state);
                // BDArmory sends every blast twice: the pressure wave, then the suction after it, which has no place of its own
                if (Read(eventToExecute, "IsNegativePressure") is bool && (bool)Read(eventToExecute, "IsNegativePressure")) return;
                object point = Read(eventToExecute, "HitPoint"), power = Read(__instance, "Power"), from = Read(__instance, "Position");
                if (!(point is Vector3) || power == null) { Once("an explosion's place or charge can't be read"); return; }
                // BDArmory looks from the charge towards the part's middle, which on a long hull meets the side far from the charge: so the nearest point counts
                Vector3 at = (Vector3)point; float away = 0;
                if (from is Vector3) { at = __state.Nearest((Vector3)from); away = Vector3.Distance((Vector3)from, at); if (__state.Within((Vector3)from)) away = 0; }
                __state.Struck("Explosion", at, Convert.ToSingle(power), away, 0);
            }
            catch (Exception e) { Once(e.ToString()); }
        }

        static object Read(object from, string name)
        {
            if (from == null) return null;
            PropertyInfo p = from.GetType().GetProperty(name, Any); if (p != null) return p.GetValue(from, null);
            FieldInfo f = from.GetType().GetField(name, Any); return f == null ? null : f.GetValue(from);
        }

        // also runs if BDArmory's method fails
        static void After(ref KerbachTestShip __state) { if (__state != null && __state.part != null) Heal(__state); }

        static bool told; static void Once(string why) { if (told) return; told = true; Debug.LogError("[KerbachShipTest] " + why); }
    }
}
