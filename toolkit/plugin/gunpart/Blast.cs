// What a gun does at a shot beyond BDArmory's own flash: how far it is heard, and from 34 mm on a tongue of fire, jets out of a muzzle brake, a cloud of smoke and a flash of light
// (User, 2026-12-31: "I can hear them but they are very weak. Also the visuals of them firing are lackluster").
// BDArmory gives every gun an AudioSource with minDistance .3 m: at 30 m away a 120 mm gun is turned down to a hundredth, exactly like a rifle. A machine gun's loop still carries, one single shot doesn't.
// A bigger gun is now at full loudness further out. The clips themselves are unchanged.
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Weapons;
using UnityEngine;

namespace KerbachEngineering
{
    public class Blast
    {
        const float Big = 34;
        readonly ModuleWeapon weapon; readonly float cal; float last, lit; Light light; float bright;
        readonly List<KSPParticleEmitter> all = new List<KSPParticleEmitter>();

        /// <summary>m from the gun up to which it is as loud as its clip; beyond that half as loud at twice the distance.</summary>
        public static float Carries(float cal) { return .3f * Mathf.Pow(Mathf.Max(1, cal / 13), 1.35f); }

        /// <summary>After BDArmory's weapon has started. brake: its gases leave to the sides too.</summary>
        public Blast(Part part, ModuleWeapon weapon, float cal, bool brake)
        {
            this.weapon = weapon; this.cal = cal; last = weapon.timeFired;
            foreach (string name in new[] { "audioSource", "audioSource2" })
            {
                FieldInfo field = typeof(ModuleWeapon).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic); var source = field == null ? null : field.GetValue(weapon) as AudioSource;
                if (source == null) Debug.LogWarning("[KerbachGunDesigner] BDArmory's " + name + " was not found: big guns stay quiet"); else source.minDistance = Mathf.Max(source.minDistance, Carries(cal));
            }
            if (!HighLogic.LoadedSceneIsFlight || cal < 16) return;
            Material fire = null, smoke = null; float more = Mathf.Pow(cal / 12.7f, .6f);
            foreach (KSPParticleEmitter puff in part.FindModelComponents<KSPParticleEmitter>())
            {
                if (puff.useWorldSpace) smoke = smoke ?? puff.material; else fire = fire ?? puff.material;
                puff.minSize *= more; puff.maxSize *= more; if (cal >= Big && !puff.useWorldSpace) puff.minEmission = puff.maxEmission = 0; puff.SetDirty();
            }
            if (cal < Big || fire == null || smoke == null) return;
            float c = cal / 1000; Transform[] muzzles = part.FindModelTransforms(weapon.fireTransformName); int rich = muzzles.Length <= 4 ? 2 : 1;
            foreach (Transform muzzle in muzzles)
            {
                KSPParticleEmitter e = Add(muzzle, "Tongue", fire, new Vector3(0, 0, 9 * c), Quaternion.identity, new Vector3(1.2f * c, 1.2f * c, 9 * c), 5 * c, 11 * c, .07f, .16f, 7 * rich, new Vector3(0, 0, 150 * c), 40 * c, 150, Fire);
                Add(muzzle, "Star", fire, new Vector3(0, 0, 2.5f * c), Quaternion.identity, Vector3.one * c, 11 * c, 16 * c, .04f, .09f, 3, Vector3.zero, 0, 20, Fire);
                if (brake) foreach (int q in new[] { -1, 1 }) Add(muzzle, "Jet", fire, new Vector3(q * 6 * c, 0, -3.5f * c), Quaternion.Euler(0, q * 110, 0), new Vector3(c, c, 5 * c), 3.5f * c, 7.5f * c, .06f, .13f, 4 * rich, new Vector3(0, 0, 100 * c), 25 * c, 100, Fire);
                Add(muzzle, "Cloud", smoke, new Vector3(0, 0, 13 * c), Quaternion.identity, new Vector3(3 * c, 3 * c, 13 * c), 8 * c, 17 * c, 1.1f, 2.8f, 8 * rich, new Vector3(0, 0, 25 * c), 14 * c, .75f, Smoke, true);
                if (brake) foreach (int q in new[] { -1, 1 }) Add(muzzle, "Side cloud", smoke, new Vector3(q * 7 * c, 0, -4 * c), Quaternion.Euler(0, q * 110, 0), new Vector3(2 * c, 2 * c, 6 * c), 6 * c, 12 * c, .9f, 2.2f, 3 * rich, new Vector3(0, 0, 30 * c), 10 * c, .75f, Smoke, true);
            }
            var lamp = new GameObject("KerbachBlastLight"); lamp.transform.SetParent(muzzles[0], false); lamp.transform.localPosition = new Vector3(0, 0, 8 * c);
            light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1, .74f, .42f); light.range = 260 * c; light.shadows = LightShadows.None; light.enabled = false; bright = Mathf.Clamp(45 * c, 1.8f, 5);
        }

        static readonly Color[] Fire = { new Color(1, 1, .92f, 1), new Color(1, .86f, .55f, .9f), new Color(1, .62f, .26f, .6f), new Color(.9f, .38f, .12f, .28f), new Color(.5f, .2f, .08f, 0) };
        static readonly Color[] Smoke = { new Color(.95f, .86f, .74f, .85f), new Color(.92f, .88f, .82f, .62f), new Color(.96f, .95f, .92f, .38f), new Color(1, 1, 1, .16f), new Color(1, 1, 1, 0) };       // the smoke's material halves color and strength

        // every field by hand: KSP fills in its usual values only in Unity's editor
        KSPParticleEmitter Add(Transform muzzle, string name, Material look, Vector3 at, Quaternion turned, Vector3 shape, float small, float large, float brief, float lasting, int count, Vector3 speed, float stray, float grow, Color[] colors, bool stays = false)
        {
            var o = new GameObject("Kerbach" + name); o.layer = muzzle.gameObject.layer; o.transform.SetParent(muzzle, false); o.transform.localPosition = at; o.transform.localRotation = turned;
            var e = o.AddComponent<KSPParticleEmitter>(); e.emit = false; e.shape = KSPParticleEmitter.EmissionShape.Ellipsoid; e.shape3D = shape; e.shape2D = Vector2.one; e.shape1D = 1; e.color = Color.white; e.useWorldSpace = stays;
            e.minSize = small; e.maxSize = large; e.minEnergy = brief; e.maxEnergy = lasting; e.minEmission = count; e.maxEmission = count + 3; e.localVelocity = speed; e.rndVelocity = Vector3.one * stray; e.rndAngularVelocity = stays ? 20 : 0; e.rndRotation = true;
            e.doesAnimateColor = true; e.colorAnimation = colors; e.sizeGrow = grow; e.damping = 1; e.maxParticleSize = 1; e.particleRenderMode = ParticleSystemRenderMode.Billboard; e.uvAnimationXTile = e.uvAnimationYTile = e.uvAnimationCycles = 1; e.material = look;
            Renderer r = o.GetComponent<Renderer>(); if (r != null) r.sharedMaterial = look;
            EffectBehaviour.AddParticleEmitter(e); all.Add(e); return e;       // KSP then moves the smoke along when it shifts the world's origin
        }

        /// <summary>Every frame in flight. True: it has just fired.</summary>
        public bool Fired()
        {
            if (light != null && light.enabled) { float left = 1 - (Time.time - lit) / .11f; light.enabled = left > 0; light.intensity = bright * Mathf.Max(0, left); }
            if (weapon == null || weapon.timeFired <= last) { return false; }
            last = weapon.timeFired; foreach (KSPParticleEmitter e in all) if (e != null) e.Emit();
            if (light != null) { lit = Time.time; light.intensity = bright; light.enabled = true; }
            return true;
        }

        public void Gone() { foreach (KSPParticleEmitter e in all) if (e != null) EffectBehaviour.RemoveParticleEmitter(e); all.Clear(); }
    }

    /// <summary>For the finished guns; Parts/gun_blast.cfg puts it on them. A design has its own.</summary>
    public class KerbachMuzzle : PartModule
    {
        [KSPField] public bool brake;
        Blast blast;
        public override void OnStartFinished(StartState state)
        {
            ModuleWeapon weapon = part.FindModuleImplementing<ModuleWeapon>(); if (weapon == null || weapon.eWeaponType != ModuleWeapon.WeaponTypes.Ballistic || weapon.caliber <= 0) return;
            blast = new Blast(part, weapon, weapon.caliber, brake);
        }
        void LateUpdate() { if (blast != null && HighLogic.LoadedSceneIsFlight) blast.Fired(); }
        void OnDestroy() { if (blast != null) blast.Gone(); }
    }
}
