// What one sees of a ship in flight besides herself: flames and black smoke while she burns, and the foam round and behind her (Wake.cs). Only for the eye: nothing here pushes, burns or wets anything.
// Flames and smoke come from ../fire, which knows nothing of KSP; here they only get their place, the ship's speed and the daylight, and are drawn as one mesh.
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Fires;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public class ShipEffects : MonoBehaviour
    {
        class Site { public Transform at; public OpenFire blaze; public bool burns, smokes; public Vector3d last; public bool has; }
        struct Past { public Vector3d from; public float time, way, strong; }       // from: seen from the planet's middle. Near the ground KSP holds the planet still and moves only the world's origin

        KerbachShip ship; readonly List<Site> sites = new List<Site>(); Light glow; float check, size, side = 1.5f; int heard;
        readonly List<Past> track = new List<Past>(); readonly List<WakeRow> rows = new List<WakeRow>(); readonly WakeShape shape = new WakeShape(); GameObject foam; Mesh mesh; Material paint; Vector3d anchor, last; bool has; float way, draw; bool bare, plain;
        static bool told;
        readonly List<Puff> puffs = new List<Puff>(); readonly List<Corner> corners = new List<Corner>(); readonly List<Vector3> fv = new List<Vector3>(); readonly List<Vector2> fuv = new List<Vector2>(); readonly List<Color> fc = new List<Color>(); readonly List<int> ft = new List<int>(); GameObject blaze; Mesh fires; Material hot;

        /// <summary>For the test plugin: places that burn and that smoke now, and triangles of foam.</summary>
        public int Burning { get { return sites.Count(s => s.burns); } } public int Smoking { get { return sites.Count(s => s.smokes); } } /// <summary>Pictures of flames and smoke drawn now.</summary>
        public int Drawn { get { return blaze != null && blaze.activeSelf ? corners.Count / 4 : 0; } }
        public int Foam { get { return foam != null && foam.activeSelf ? shape.t.Count / 3 : 0; } }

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
            Vector3 up = FlightGlobals.getUpAxis(sea, ship.HullFrame.position); check -= Time.deltaTime; if (check <= 0) { check = .5f; side = Mathf.Clamp((ship.depth - ship.DraftHere) * .6f, .2f, 1.5f); Burn(up, sea); } Blazes(up, sea);
            Steam(up, sea);
        }

        // ---- fire

        static readonly float[] Usual = { .04f, -.2f, .24f };      // where she burns if no bomb has told it: shares of her length ahead of the middle

        void Burn(Vector3 up, CelestialBody sea)
        {
            float fire = ship.Fire; bool wreck = fire <= 0 && ship.BurntOut; int level = fire <= 0 ? 0 : 1 + Mathf.Min(3, (int)(fire * 4)), want = wreck ? 1 : level == 0 ? 0 : level == 1 ? 1 : level == 2 ? 2 : 3;
            if (sites.Count == 0 && (want == 0 || bare || (bare = !Ready()))) return; Places();
            for (int i = 0; i < sites.Count; i++) { Site s = sites[i]; bool dry = FlightGlobals.getAltitudeAtPos((Vector3d)s.at.position, sea) > 0; s.smokes = i < want && dry; s.burns = s.smokes && !wreck; }      // under water nothing burns
            if (glow == null) return; Site bright = sites.FirstOrDefault(s => s.burns); glow.enabled = bright != null; if (bright != null) { glow.transform.SetParent(bright.at, false); glow.transform.localPosition = new Vector3(0, 0, -size); glow.range = size * (5 + 2 * level); }
        }

        static Spot To(Vector3d v) { return new Spot(v.x, v.y, v.z); }

        // every frame: the fire goes on and is drawn anew, seen from the planet's middle, so that a jump of the world's origin does nothing to it
        void Blazes(Vector3 up, CelestialBody sea)
        {
            if (sites.Count == 0) return; float dt = Time.deltaTime, day = Day(up); Camera eye = FlightCamera.fetch == null ? null : FlightCamera.fetch.mainCamera; Spot above = To(up); puffs.Clear();
            foreach (Site s in sites)
            {
                Vector3d at = (Vector3d)s.at.position - sea.position; if (s.has && (at - s.last).magnitude > ship.length) s.blaze.Clear(); Spot here = To(at), move = s.has && dt > 0 && !ship.vessel.packed ? To(ship.vessel.srf_velocity) : new Spot(); s.last = at; s.has = true;
                s.blaze.Step(dt, here, move, new Spot(), above, size, s.burns ? .3f + .7f * Mathf.Clamp01(ship.Fire) : 0, s.smokes && !s.burns); if (eye != null) s.blaze.Draw(puffs, here, move, new Spot(), above, size, day);
            }
            if (glow != null && glow.enabled) glow.intensity = (1.6f + .9f * Mathf.PerlinNoise(Time.time * 7, 0)) * sites.Max(s => s.blaze.Strength);
            if (puffs.Count == 0) { corners.Clear(); blaze.SetActive(false); return; }
            Vector3d seat = (Vector3d)sites[0].at.position - sea.position; Spot look = To((Vector3d)eye.transform.position - sea.position); OpenFire.Order(puffs, look); FireSheet.Build(puffs, To(seat), look, above, To(eye.transform.right), To(eye.transform.up), corners); fv.Clear(); fuv.Clear(); fc.Clear(); ft.Clear();
            foreach (Corner c in corners) { fv.Add(new Vector3(c.x, c.y, c.z)); fuv.Add(new Vector2(c.u, c.v)); fc.Add(new Color(c.r, c.g, c.b, c.a)); } for (int i = 0; i < corners.Count; i += 4) { ft.Add(i); ft.Add(i + 1); ft.Add(i + 2); ft.Add(i); ft.Add(i + 2); ft.Add(i + 3); }
            fires.Clear(); fires.SetVertices(fv); fires.SetUVs(0, fuv); fires.SetColors(fc); fires.SetTriangles(ft, 0); fires.RecalculateBounds(); blaze.transform.position = sites[0].at.position; blaze.SetActive(true);
        }

        bool Ready()
        {
            hot = Look("KSP/Particles/Alpha Blended", "Explosions/kerbach_fire"); if (hot == null) return false; hot.renderQueue = 3030; size = Mathf.Clamp(ship.beam * .42f, 3, 14); fires = new Mesh { name = "KerbachShipFire" }; fires.MarkDynamic(); blaze = new GameObject("KerbachShipBlaze") { layer = ship.gameObject.layer };
            blaze.AddComponent<MeshFilter>().sharedMesh = fires; var r = blaze.AddComponent<MeshRenderer>(); r.sharedMaterial = hot; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; blaze.SetActive(false);
            foreach (float a in Usual) { var at = new GameObject("KerbachShipFire") { layer = ship.gameObject.layer }; at.transform.SetParent(ship.HullFrame, false); at.transform.localPosition = new Vector3(0, a * ship.length, -ship.deck + size * .02f); sites.Add(new Site { at = at.transform, blaze = new OpenFire(sites.Count * 7 + 3) }); }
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

        // ---- foam

        // how high over the water the foam lies: more from far away, where the screen can no longer tell two heights apart
        static float Lift(float far) { return .2f + far * .0012f; }

        void Steam(Vector3 up, CelestialBody sea)
        {
            Transform hull = ship.HullFrame; Vector3 ahead = Vector3.ProjectOnPlane(hull.up, up); if (ahead.sqrMagnitude < .05f) { Hide(); return; } ahead = ahead.normalized; Vector3 right = Vector3.Cross(up, ahead).normalized; Vector3d here = (Vector3d)hull.position - sea.position;
            // a dive takes the foam away with it
            float speed = Mathf.Max(0, ship.Ahead), dry = Mathf.Clamp01((ship.depth - ship.DraftNow) / side); if (ship.vessel.packed) speed = 0;
            if (has) { float gone = (float)(here - last).magnitude; if (gone > ship.length) { track.Clear(); way = 0; } else if (ship.Ahead > 0) way += gone; } last = here; has = true;
            if (speed > .5f && (track.Count == 0 || way - track[track.Count - 1].way > ship.length / 9)) track.Add(new Past { from = here, time = Time.time, way = way, strong = WakeShape.Strong(speed, ship.length) * dry });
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
            if (blaze != null) Destroy(blaze); if (fires != null) Destroy(fires); if (hot != null) Destroy(hot);
            if (foam != null) Destroy(foam); if (mesh != null) Destroy(mesh); if (paint != null) Destroy(paint);
        }
    }
}
