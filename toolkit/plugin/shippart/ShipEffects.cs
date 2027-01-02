// What one sees of a ship in flight besides herself: flames and black smoke while she burns, and the foam round and behind her (Wake.cs). Only for the eye: nothing here pushes, burns or wets anything.
// Flames and smoke are KSP's own emitters, made as in ../gunpart/Blast.cs, with the pictures of our bombs (toolkit/explosions.py).
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public class ShipEffects : MonoBehaviour
    {
        class Site { public Transform at; public KSPParticleEmitter flame, smoke; public bool burns, smokes; public int level; }
        struct Past { public Vector3d from; public float time, way, strong; }       // from: seen from the planet's middle. Near the ground KSP holds the planet still and moves only the world's origin

        KerbachShip ship; readonly List<Site> sites = new List<Site>(); Light glow; float check, size; int heard;
        readonly List<Past> track = new List<Past>(); readonly List<WakeRow> rows = new List<WakeRow>(); readonly WakeShape shape = new WakeShape(); GameObject foam; Mesh mesh; Material paint; Vector3d anchor, last; bool has; float way, draw; bool bare, plain;
        static bool told;

        /// <summary>For the test plugin: places that burn and that smoke now, and triangles of foam.</summary>
        public int Burning { get { return sites.Count(s => s.burns); } } public int Smoking { get { return sites.Count(s => s.smokes); } } public int Foam { get { return foam != null && foam.activeSelf ? shape.t.Count / 3 : 0; } }

        public static ShipEffects Of(KerbachShip ship)
        {
            var e = ship.gameObject.GetComponent<ShipEffects>(); if (e == null) e = ship.gameObject.AddComponent<ShipEffects>(); e.ship = ship; return e;
        }
        static Material Look(string shader, string picture)
        {
            Shader s = Shader.Find(shader); Texture2D t = GameDatabase.Instance.GetTexture("KerbachEngineering/" + picture, false); if (s != null && t != null) return new Material(s) { mainTexture = t };
            if (!told) { told = true; Debug.LogWarning("[KerbachShips] no " + (s == null ? "shader " + shader : "picture " + picture) + ": ships burn and steam without smoke or foam"); } return null;
        }

        void LateUpdate()
        {
            if (ship == null || ship.Body == null || ship.HullFrame == null || ship.vessel == null || ship.vessel.mainBody == null) return; CelestialBody sea = ship.vessel.mainBody; if (!sea.ocean) return;
            Vector3 up = FlightGlobals.getUpAxis(sea, ship.HullFrame.position); check -= Time.deltaTime; if (check <= 0) { check = .5f; Burn(up, sea); }
            if (glow != null && glow.enabled) glow.intensity = 1.6f + .9f * Mathf.PerlinNoise(Time.time * 7, 0); Steam(up, sea);
        }

        // ---- fire

        static readonly Color[] Flame = { new Color(1, .95f, .75f, .75f), new Color(1, .82f, .45f, .85f), new Color(1, .58f, .2f, .8f), new Color(.75f, .3f, .1f, .45f), new Color(.25f, .12f, .08f, 0) };
        static readonly Color[] Black = { new Color(.10f, .08f, .07f, .55f), new Color(.06f, .055f, .05f, .85f), new Color(.09f, .09f, .09f, .7f), new Color(.15f, .15f, .15f, .38f), new Color(.25f, .25f, .25f, 0) };
        static readonly Color[] Gray = { new Color(.35f, .34f, .33f, 0), new Color(.33f, .33f, .33f, .45f), new Color(.38f, .38f, .38f, .32f), new Color(.45f, .45f, .45f, .14f), new Color(.5f, .5f, .5f, 0) };
        static readonly float[] Usual = { .04f, -.2f, .24f };      // where she burns if no bomb has told it: shares of her length ahead of the middle

        void Burn(Vector3 up, CelestialBody sea)
        {
            float fire = ship.Fire; bool wreck = fire <= 0 && ship.BurntOut; int level = fire <= 0 ? 0 : 1 + Mathf.Min(3, (int)(fire * 4)), want = wreck ? 1 : level == 0 ? 0 : level == 1 ? 1 : level == 2 ? 2 : 3;
            if (sites.Count == 0 && (want == 0 || bare || (bare = !Ready()))) return;
            Places(); float top = 0; Site bright = null;
            for (int i = 0; i < sites.Count; i++)
            {
                // under water nothing burns
                Site s = sites[i]; bool dry = FlightGlobals.getAltitudeAtPos((Vector3d)s.at.position, sea) > 0, smokes = i < want && dry, burns = smokes && !wreck; int step = burns ? level : smokes ? -1 : 0; s.smoke.worldVelocity = up * 6;
                if (burns && top == 0) { top = 1; bright = s; } if (step == s.level) continue; s.level = step; s.burns = burns; s.smokes = smokes; float big = size * (.55f + .15f * level);
                s.flame.minSize = big * .6f; s.flame.maxSize = big * 1.2f; s.flame.minEmission = 8 + 2 * level; s.flame.maxEmission = 11 + 3 * level; s.flame.emit = burns; s.flame.SetDirty();
                s.smoke.minSize = big * 1.3f; s.smoke.maxSize = big * 2.3f; s.smoke.minEmission = wreck ? 2 : 4 + level; s.smoke.maxEmission = wreck ? 3 : 6 + level; s.smoke.colorAnimation = wreck ? Gray : Black; s.smoke.emit = smokes; s.smoke.SetDirty();
            }
            if (glow == null) return; glow.enabled = bright != null; if (bright != null) { glow.transform.SetParent(bright.at, false); glow.transform.localPosition = new Vector3(0, 0, -size * 1.5f); glow.range = size * (7 + 3 * level); }
        }

        bool Ready()
        {
            Material hot = Look("KSP/Particles/Alpha Blended", "Explosions/kerbach_blast_fire"), dark = Look("KSP/Particles/Alpha Blended", "Explosions/kerbach_blast_smoke"); if (hot == null || dark == null) return false; size = Mathf.Clamp(ship.beam * .3f, 2, 11);
            foreach (float a in Usual)
            {
                var at = new GameObject("KerbachShipFire") { layer = ship.gameObject.layer }; at.transform.SetParent(ship.HullFrame, false); at.transform.localPosition = new Vector3(0, a * ship.length, -ship.deck + size * .1f); var spread = new Vector3(ship.beam * .16f, ship.length * .03f, .5f);
                var s = new Site { at = at.transform }; s.flame = Add(at.transform, "Flame", hot, spread, .6f, 1.2f, new Vector3(0, 0, -size * .7f), size * .18f, .3f, Flame, false); s.smoke = Add(at.transform, "Smoke", dark, spread, 9, 14, Vector3.zero, 1.3f, .14f, Black, true); sites.Add(s);
            }
            var lamp = new GameObject("KerbachShipGlow"); lamp.transform.SetParent(sites[0].at, false); glow = lamp.AddComponent<Light>(); glow.type = LightType.Point; glow.color = new Color(1, .6f, .28f); glow.shadows = LightShadows.None; glow.enabled = false; return true;
        }

        // bombs say where they set her alight; the newest three places count that lie apart from each other
        void Places()
        {
            if (sites.Count == 0 || ship.Bursts.Count == heard) return; heard = ship.Bursts.Count; var at = new List<float>();
            for (int i = ship.Bursts.Count - 1; i >= 0 && at.Count < sites.Count; i--) { float y = Mathf.Clamp(ship.Bursts[i].Along, -ship.length * .42f, ship.length * .42f); if (ship.Bursts[i].Fire > 0 && at.All(o => Mathf.Abs(o - y) > ship.length * .12f)) at.Add(y); }
            foreach (float a in Usual) if (at.Count < sites.Count && at.All(o => Mathf.Abs(o - a * ship.length) > ship.length * .08f)) at.Add(a * ship.length);
            for (int i = 0; i < at.Count; i++) { Vector3 p = sites[i].at.localPosition; p.y = at[i]; sites[i].at.localPosition = p; }
        }

        // every field by hand: KSP fills in its usual values only in Unity's editor
        static KSPParticleEmitter Add(Transform on, string name, Material look, Vector3 spread, float brief, float lasting, Vector3 speed, float stray, float grow, Color[] colors, bool stays)
        {
            var o = new GameObject("KerbachShip" + name) { layer = on.gameObject.layer }; o.transform.SetParent(on, false); var e = o.AddComponent<KSPParticleEmitter>(); e.emit = false; e.shape = KSPParticleEmitter.EmissionShape.Ellipsoid; e.shape3D = spread; e.shape2D = Vector2.one; e.shape1D = 1; e.color = Color.white; e.useWorldSpace = stays;
            e.minSize = e.maxSize = 1; e.minEnergy = brief; e.maxEnergy = lasting; e.localVelocity = speed; e.rndVelocity = Vector3.one * stray; e.rndAngularVelocity = 15; e.rndRotation = true; e.doesAnimateColor = true; e.colorAnimation = colors; e.sizeGrow = grow; e.damping = 1; e.maxParticleSize = 1;
            e.particleRenderMode = ParticleSystemRenderMode.Billboard; e.uvAnimationXTile = e.uvAnimationYTile = e.uvAnimationCycles = 1; e.material = look; Renderer r = o.GetComponent<Renderer>(); if (r != null) r.sharedMaterial = look; EffectBehaviour.AddParticleEmitter(e); return e;
        }

        // ---- foam

        // how high over the water the foam lies: more from far away, where the screen can no longer tell two heights apart
        static float Lift(float far) { return .2f + far * .0012f; }

        void Steam(Vector3 up, CelestialBody sea)
        {
            Transform hull = ship.HullFrame; Vector3 ahead = Vector3.ProjectOnPlane(hull.up, up); if (ahead.sqrMagnitude < .05f) { Hide(); return; } ahead = ahead.normalized; Vector3 right = Vector3.Cross(up, ahead).normalized; Vector3d here = (Vector3d)hull.position - sea.position;
            // a dive takes the foam away with it
            float speed = Mathf.Max(0, ship.Ahead), dry = Mathf.Clamp01((ship.depth - ship.DraftNow) / 1.5f); if (ship.vessel.packed) speed = 0;
            if (has) { float gone = (float)(here - last).magnitude; if (gone > ship.length) { track.Clear(); way = 0; } else if (ship.Ahead > 0) way += gone; } last = here; has = true;
            if (speed > .5f && (track.Count == 0 || way - track[track.Count - 1].way > ship.length / 9)) track.Add(new Past { from = here, time = Time.time, way = way, strong = WakeShape.Strong(speed) * dry });
            while (track.Count > 0 && (Time.time - track[0].time > WakeShape.Lasts * 1.6f || track.Count > 110)) track.RemoveAt(0);
            if (foam != null && foam.activeSelf) foam.transform.position = (Vector3)(anchor + sea.position); draw -= Time.deltaTime; if (draw > 0) return; draw = .1f;
            if (speed * dry < .5f && track.Count == 0) { Hide(); return; }
            Camera eye = FlightCamera.fetch == null ? null : FlightCamera.fetch.mainCamera; if (eye == null) return; if (foam == null && (plain || (plain = !Foamy()))) return;
            Vector3d from = (Vector3d)eye.transform.position - sea.position; double radius = sea.Radius; anchor = Level(here, radius, 0); rows.Clear();
            for (int i = track.Count - 1; i >= 0; i--)
            {
                Past p = track[i]; Vector3d at = Level(p.from, radius, Lift((float)(p.from - from).magnitude)); Vector3 along = i + 1 < track.Count ? (Vector3)(track[i + 1].from - p.from) : ahead, side = Vector3.Cross(up, along); if (side.sqrMagnitude < .01f) side = right; side = side.normalized;
                float behind = way - p.way; rows.Add(new WakeRow { at = (Vector3)(at - anchor), right = side, behind = behind, age = Mathf.Max(0, Time.time - p.time - ship.length / 2 / Mathf.Max(3, speed)), strong = p.strong });
            }
            Vector3 mid = (Vector3)(Level(here, radius, Lift((float)(here - from).magnitude)) - anchor); float draft = Mathf.Min(ship.DraftNow, ship.depth);
            shape.Build(mid, ahead, right, ship.length, ship.beam, y => ship.Body.Half(y, draft), speed * dry, way, Day(up), rows); foam.SetActive(shape.t.Count > 0); if (shape.t.Count == 0) return;
            mesh.Clear(); mesh.SetVertices(shape.v); mesh.SetUVs(0, shape.uv); mesh.SetColors(shape.c); mesh.SetTriangles(shape.t, 0); mesh.RecalculateBounds(); foam.transform.position = (Vector3)(anchor + sea.position);
        }
        static Vector3d Level(Vector3d from, double radius, float lift) { return from * ((radius + lift) / from.magnitude); }
        // the foam's shader knows no light: dark at night
        static float Day(Vector3 up) { if (Planetarium.fetch == null || Planetarium.fetch.Sun == null) return 1; Vector3 sun = (Vector3)(Planetarium.fetch.Sun.position - FlightGlobals.ActiveVessel.mainBody.position); return Mathf.Lerp(.05f, .92f, Mathf.Clamp01(Vector3.Dot(sun.normalized, up) * 3 + .25f)); }
        void Hide() { if (foam != null && foam.activeSelf) foam.SetActive(false); }
        bool Foamy()
        {
            paint = Look("KSP/Particles/Alpha Blended", "Parts/kerbach_ship_foam"); if (paint == null) return false; paint.renderQueue = 2990; mesh = new Mesh { name = "KerbachShipFoam" }; mesh.MarkDynamic(); foam = new GameObject("KerbachShipFoam") { layer = ship.gameObject.layer };
            foam.AddComponent<MeshFilter>().sharedMesh = mesh; var r = foam.AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return true;
        }

        void OnDestroy()
        {
            foreach (Site s in sites) { EffectBehaviour.RemoveParticleEmitter(s.flame); EffectBehaviour.RemoveParticleEmitter(s.smoke); } if (sites.Count > 0) { Destroy(sites[0].flame.material); Destroy(sites[0].smoke.material); }
            if (foam != null) Destroy(foam); if (mesh != null) Destroy(mesh); if (paint != null) Destroy(paint);
        }
    }
}
