// Listens to BDArmory's hits. BDArmory draws a disc for a shot that goes through and for one that bounces off, but nothing at all for one that the armor simply stops; and by then it has changed the shot's caliber.
// So its method that works out a hit is wrapped, and SpawnDecal, which draws the disc, is replaced. BDArmory's own switches (bullet hits, bullet hole decals) still count.
using System;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Damage;
using BDArmory.Extensions;
using BDArmory.FX;
using BDArmory.Settings;
using HarmonyLib;
using UnityEngine;

namespace KerbachEngineering.Marks
{
    // not earlier: wrapping a method makes BDArmory's settings class start
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class MarksPatch : MonoBehaviour
    {
        /// <summary>The shot whose hit BDArmory is working out just now.</summary>
        class Shot { public RaycastHit hit; public float caliber; public bool burst, outward, marked; public Vector3 speed; }
        static Shot now;

        void Start()
        {
            try { Apply(new Harmony("KerbachMarks")); Debug.Log("[KerbachMarks] ready"); } catch (Exception e) { Debug.LogError("[KerbachMarks] can't listen to BDArmory's hits, its own marks stay: " + e); }
        }

        public static void Apply(Harmony harmony)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            MethodInfo bullet = typeof(PooledBullet).GetMethod("BulletHitAnalysis", any), rocket = typeof(PooledRocket).GetMethod("HitAnalysis", any), disc = typeof(BulletHitFX).GetMethod("SpawnDecal", any);
            if (bullet == null || rocket == null || disc == null) throw new Exception("BDArmory has changed");
            Type me = typeof(MarksPatch); harmony.Patch(bullet, new HarmonyMethod(me, "Bullet"), new HarmonyMethod(me, "AfterBullet"), null, new HarmonyMethod(me, "Over"));
            harmony.Patch(rocket, new HarmonyMethod(me, "Rocket"), new HarmonyMethod(me, "AfterRocket"), null, new HarmonyMethod(me, "Over")); harmony.Patch(disc, new HarmonyMethod(me, "Disc"));
        }

        static bool Wanted { get { return MarkQueue.On && BDArmorySettings.BULLET_HITS && BDArmorySettings.BULLET_DECALS && !BDArmorySettings.PAINTBALL_MODE; } }

        // before: the shot that was being worked out, if one hit sets off another
        static void Bullet(PooledBullet __instance, BulletHit bulletHit, out object __state)
        {
            __state = now; now = null; PooledBullet b = __instance; if (!Wanted || !b.hasPenetrated || b.hasRicocheted || b.hasDetonated) return;
            // an armor-piercing shell with a small charge and a delayed fuze leaves the mark of a solid one
            bool charge = b.HEType != PooledBullet.PooledBulletTypes.Slug && b.tntMass > 0 && b.fuzeType != PooledBullet.BulletFuzeTypes.None;
            now = new Shot { hit = bulletHit.hit, outward = bulletHit.isReverseHit, caliber = b.bullet != null ? b.bullet.caliber : b.caliber, burst = charge && b.fuzeType != PooledBullet.BulletFuzeTypes.Penetrating && b.fuzeType != PooledBullet.BulletFuzeTypes.Delay, speed = b.currentVelocity };
        }

        static void Rocket(PooledRocket __instance, RaycastHit hit, out object __state)
        {
            __state = now; now = null; PooledRocket r = __instance; if (!Wanted || !r.hasPenetrated) return;
            now = new Shot { hit = hit, caliber = r.caliber, burst = r.tntMass > 0, speed = r.currentVelocity };
        }

        // BDArmory clears hasPenetrated only when the plate stopped the shot
        static void AfterBullet(PooledBullet __instance) { if (now != null && !now.marked && !now.outward && !__instance.hasPenetrated && !__instance.hasRicocheted) Held(); }
        static void AfterRocket(PooledRocket __instance) { if (now != null && !now.marked && !__instance.hasPenetrated) Held(); }

        static void Held()
        {
            try { Part part = now.hit.collider == null ? null : now.hit.collider.gameObject.GetComponentInParent<Part>(); if (part != null && !part.IgnoreDecal()) Lay(part, now, false, false); }
            catch (Exception e) { Once(e); }
        }

        // also runs if BDArmory's method fails
        static void Over(object __state) { now = (Shot)__state; }

        /// <summary>In place of BDArmory's disc. true: BDArmory draws its own after all.</summary>
        static bool Disc(RaycastHit hit, Part hitPart, float caliber, float penetrationfactor, Vector3 colliderLocalHitPoint)
        {
            if (!Wanted || hitPart == null || hit.collider == null) return true;
            try
            {
                if (now != null) { now.marked = true; return !Lay(hitPart, now, penetrationfactor >= 1, penetrationfactor < 1); }
                if (penetrationfactor < 1) return true;                             // a laser, at work on one spot for seconds
                Transform on = hit.collider.transform; Vector3 at = colliderLocalHitPoint == default(Vector3) ? hit.point : on.TransformPoint(colliderLocalHitPoint);
                return !Add(hitPart, on, at, -hit.normal, hit.normal, Mark.Jet, caliber);     // the jet of a hollow charge
            }
            catch (Exception e) { Once(e); return true; }
        }

        static bool Lay(Part part, Shot s, bool pierced, bool bounced)
        {
            Vector3 way = s.speed - (part.rb == null ? Vector3.zero : part.rb.velocity + Krakensbane.GetFrameVelocityV3f()), normal = s.hit.normal;
            // on its way out a shot meets the skin from behind; BDArmory has turned the normal round, so out of the part is the other way
            if (s.outward) { normal = -normal; way = -way; }
            var t = part.FindModuleImplementing<HitpointTracker>(); bool plate = t != null && t.Armor >= MarkQueue.Plate;
            return Add(part, s.hit.collider.transform, s.hit.point, way, normal, MarkStyle.Kind(pierced, bounced, s.burst, s.outward, plate), s.caliber);
        }

        // a tank's belt changes its shape as it runs, so nothing can lie on it
        static bool Add(Part part, Transform on, Vector3 at, Vector3 way, Vector3 normal, Mark kind, float caliber) { return part.Modules.Contains("KerbachTankTrack") || MarkQueue.Add(part, on, at, way, normal, kind, caliber); }

        static bool told; static void Once(Exception e) { if (told) return; told = true; Debug.LogWarning("[KerbachMarks] a hit could not be marked: " + e); }
    }
}
