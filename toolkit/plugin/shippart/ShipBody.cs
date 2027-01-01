// A designed ship as the sea, a torpedo and a parked aircraft meet her: made from the same design, lines and figures as her drawing. No calls into the game; tests/SeaTests.cs sails her without KSP.
// Axes of the hull: x starboard, y ahead, z down, origin on the keel amidships. Metres and tonnes. ESTIMATE marks figures without a source.
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Water;
using UnityEngine;

using ShipFigures = KerbachEngineering.Design.ShipFigures;       // the water has figures of the same name

namespace KerbachEngineering.Ships
{
    public class ShipBody
    {
        public readonly ShipDesign d; public readonly ShipFigures r; public readonly HullForm form; public readonly WaterHull hull; public readonly Flooding flooding; public readonly Drive drive; public readonly Blaze blaze;
        public readonly float deck, weight, mass;                // top of the flight deck over the keel; t; centre of mass over the keel
        public readonly float wall;                              // metres of tight plating above the hangar deck: round closed hangars, and round the lower of two, which lies inside the hull
        public readonly Vector2[] flat; public readonly Vector3[] lifts; readonly Vector2 low, high;      // the flight deck from above: outline, the box round it

        public ShipBody(ShipDesign design, ShipFigures figures, ShipModel model)
        {
            d = design; r = figures; form = model.form; deck = model.deck; weight = (float)r.t; mass = (float)r.kg;
            flat = model.flat.Select(ShipBuilder.Ready).Select(p => new Vector2(p.x, p.y)).ToArray(); lifts = model.lifts.Select(ShipBuilder.Ready).ToArray();
            low = new Vector2(flat.Min(p => p.x), flat.Min(p => p.y)); high = new Vector2(flat.Max(p => p.x), flat.Max(p => p.y));
            var v = new List<Vector3>(); var t = new List<int>(); wall = d.sides == "closed" || d.lev > 1 ? (float)d.hh * .6f : 0; Closed(form, 48, v, t, wall); hull = WaterHull.From(v, t, 24); hull.ship = true; mass += Mathf.Clamp(Steady(1.025f) - (float)r.gm, -.6f, .6f);      // by decimetres, so that she is as steady as the window says
            drive = new Drive { horsepower = (float)d.shp, wide = ShipBuilder.Screw(d, r), screws = model.screws.Select(ShipBuilder.Ready).ToArray(), lost = new bool[model.screws.Count] }; Tune((float)r.kn * .5144f);

            // A torpedo lets some 700 t in through torn seams behind the bulkhead of an Essex before the crew has stopped them, as in the window (ShipDamage.cs).
            // side layers: three and more are a torpedo bulkhead; fewer only rooms at the side, and then a bulkhead down the middle line
            float side = Mathf.Max(.06f * (float)d.bwl, d.lay * (d.lay >= 3 ? 1.1f : .6f)), ease = Mathf.Clamp((float)r.ease, .7f, 1.05f); float[] stops = { 0, .15f, .42f, .6f };
            float leak = .0022f * (1 - stops[d.skill] * ease) / (1 - stops[2]), armor = Mathf.Min(form.T + 1.4f, (form.T + form.top) / 2), middle = -.1f * (float)d.lwl;
            // pumps: m3 a second, more in a larger ship; ESTIMATE
            flooding = new Flooding(form, d.bulk + 1, side, d.lay < 3, armor, leak, leak * 2.5f, middle - (float)r.plant / 2, middle + (float)r.plant / 2, d.units > 0 ? 2 : 1, wall)
                { ship = weight, pumps = new[] { .1f, .3f, .6f }[d.pump] * weight / 40000, through = d.lay >= 3 ? .0021f / d.lay * (1 - (float)d.tb / 200) : .6f - .15f * d.lay, stopping = new[] { 0, 6000, 3600, 2400 }[d.skill] / ease };
            // as the window's fire (ShipDamage.cs, Track)
            blaze = new Blaze { full = (float)r.hp, left = (float)r.hp, pumps = new[] { .5f, 1, 1.5f }[d.pump], fight = .046f * (float)r.eff,
                feed = .030f * (d.sides == "closed" ? 1.35f : 1) * (.6f + .4f * Mathf.Min(2.5f, (float)(r.planes + .6 * r.stores) / 900)) };
        }

        // The window's speed follows real ships' power and weight; the water's drag comes from model tests and makes full hulls up to 12 % slower. So that she runs as fast as the window says, the propellers
        // work a little better or worse than usual.
        void Tune(float speed)
        {
            var push = new WaterForce(); WaterState w = Still(Floats(1.025f), 0, 1.025f); w.velocity = new Vector3(0, speed, 0); w.mass = weight; hull.Push(w, push); float drag = -push.force.y, a = .6f, b = 1.8f; if (drag <= 0) return; float full = drive.horsepower; drive.now = 1;
            for (int i = 0; i < 20; i++) { drive.horsepower = full * (a + b) / 2; drive.Push(w.up, w.height, speed, w.density, (at, kN) => { }); if (drive.thrust < drag) a = (a + b) / 2; else b = (a + b) / 2; }
            Tuned = (a + b) / 2; drive.now = drive.thrust = 0;
        }
        public float Tuned { get; private set; }

        /// <summary>The closed watertight hull up to the hangar deck, wound outwards (by the right-hand rule in these axes, as WaterHull wants it).</summary>
        public static void Closed(HullForm f, int stations, List<Vector3> v, List<int> t, float wall = 0)
        {
            v.Clear(); t.Clear(); List<float> h = f.Levels(); if (wall > 0) h.Add(f.top + wall); float[] s = HullForm.Stations(stations); int levels = h.Count - 1, ring = 2 * (levels + 1);
            foreach (float u in s)
            {
                int from = v.Count; for (int k = 0; k <= levels; k++) { Vector3 p = ShipBuilder.Ready(f.On(u, Mathf.Min(h[k], f.top), 1)); v.Add(new Vector3(Mathf.Max(.05f, p.x), p.y, -h[k])); }
                for (int k = levels; k >= 0; k--) { Vector3 p = v[from + k]; v.Add(new Vector3(-p.x, p.y, p.z)); }
            }
            for (int i = 0; i < stations; i++) for (int k = 0; k < ring; k++) { int a = i * ring + k, b = i * ring + (k + 1) % ring, c = a + ring, e = b + ring; t.AddRange(new[] { a, b, c, b, e, c }); }
            int last = stations * ring; for (int k = 1; k + 1 < ring; k++) { t.AddRange(new[] { 0, k + 1, k }); t.AddRange(new[] { last, last + k, last + k + 1 }); }
            double six = 0; for (int i = 0; i < t.Count; i += 3) six += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            if (six < 0) for (int i = 0; i < t.Count; i += 3) { int x = t[i]; t[i] = t[i + 1]; t[i + 1] = x; }
        }

        // ---- at rest

        static WaterState Still(float draft, float lean, float density)
        {
            float a = lean * Mathf.Deg2Rad; return new WaterState { up = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = density, step = .02f, mass = 1 };
        }
        /// <summary>How deep she lies, upright and dry, in water of this density, t/m3.</summary>
        public float Floats(float density)
        {
            float a = 0, b = form.top; var push = new WaterForce(); for (int i = 0; i < 24; i++) { float m = (a + b) / 2; hull.Push(Still(m, 0, density), push); if (push.floating > weight * 9.81f) b = m; else a = m; } return a;
        }
        /// <summary>Metacentric height: leaned by a degree, how long is the arm that rights her?</summary>
        public float Steady(float density)
        {
            var push = new WaterForce(); hull.Push(Still(Floats(density), 1, density), push); return Mathf.Abs(push.torque.y) / (push.floating * Mathf.Sin(Mathf.Deg2Rad)) - mass;
        }

        // two rudders or one; 2 % of length x draft is usual for large warships. ESTIMATE
        public Vector3 RudderAt { get { return new Vector3(0, -form.L * .462f, -form.T * .45f); } }
        public float RudderArea { get { return .0205f * form.L * form.T; } }

        // ---- where things are

        /// <summary>The point of the hull's side or bottom nearest to this place. A place inside the hull gets the side beside it.</summary>
        public Vector3 Nearest(Vector3 p)
        {
            float side = p.x < 0 ? -1 : 1, x = Mathf.Abs(p.x), long_ = form.L / 2 * 1.06f, y = Mathf.Clamp(p.y, -long_, long_), h = Mathf.Clamp(-p.z, 0, form.top), best = float.MaxValue; if (Within(p)) return new Vector3(side * form.Half(p.y, -p.z), p.y, p.z);
            float along = long_, upBy = form.top;                      // search ever closer around the best place so far
            for (int round = 0; round < 12; round++)
            {
                float y0 = y, h0 = h;
                for (int i = -6; i <= 6; i++) for (int k = -6; k <= 6; k++)
                {
                    float b = Mathf.Clamp(h0 + upBy * k / 6, 0, form.top), a = Mathf.Clamp(y0 + along * i / 6, -form.End(b, false), form.End(b, true)), w = form.Half(a, b); if (b <= 0 || b >= form.top) w = Mathf.Min(x, w);
                    float far = (x - w) * (x - w) + (p.y - a) * (p.y - a) + (-p.z - b) * (-p.z - b); if (far < best) { best = far; y = a; h = b; }
                }
                along *= .4f; upBy *= .4f;
            }
            float half = form.Half(y, h); return new Vector3(side * (h > 0 && h < form.top ? half : Mathf.Min(x, half)), y, -h);
        }
        public bool Within(Vector3 p) { return -p.z >= 0 && -p.z <= form.top && Mathf.Abs(p.x) < form.Half(p.y, -p.z); }

        /// <summary>Is this place over the flight deck, at most so many metres outside its edge?</summary>
        public bool Over(float x, float y, float outside = 0)
        {
            if (x < low.x - outside || x > high.x + outside || y < low.y - outside || y > high.y + outside) return false; bool inside = false;
            for (int i = 0, j = flat.Length - 1; i < flat.Length; j = i++)
            {
                Vector2 a = flat[i], b = flat[j]; if (a.y > y != b.y > y && x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                if (outside > 0) { Vector2 e = b - a; float u = Mathf.Clamp01(((x - a.x) * e.x + (y - a.y) * e.y) / Mathf.Max(1e-6f, e.sqrMagnitude)), dx = a.x + e.x * u - x, dy = a.y + e.y * u - y; if (dx * dx + dy * dy < outside * outside) return true; }
            }
            return inside;
        }

        /// <summary>Metres between a charge and the ship: her side, or the flight deck for what bursts over it. Between hull and flight deck, in the hangar, it is inside.</summary>
        public float Away(Vector3 p)
        {
            float far = (Nearest(p) - p).magnitude, up = -p.z; if (Within(p)) return 0; if (up < form.top || !Over(p.x, p.y, 1)) return far; return Mathf.Min(far, Mathf.Max(0, up - deck));
        }

        /// <summary>mm of steel in her side here: the belt covers the middle 60 %, 2.5 m under the water line to 2 m over it, as the rules weigh it.</summary>
        public float Plate(float y, float h) { return Mathf.Abs(y) < form.L * .3f && h > form.T - 2.5f && h < form.T + 2 ? (float)d.belt : 0; }

        // ---- hits

        public class Strike { public string Kind, Told; public float Tnt, Away, Wide, Tall, Along, Height; public bool Starboard, UnderWater; public int Opened; }

        /// <summary>An explosion or a shot at this place of the hull. away: metres between the charge and the hull; tnt: kg. caliber, pierces: mm, for a shot that only makes a small hole.</summary>
        public Strike Struck(string kind, Vector3 at, float tnt, float away, float caliber, float pierces, bool under)
        {
            float wide, tall; int inward;
            if (caliber > 0) { wide = tall = caliber / 1000; inward = 0; if (pierces < Plate(at.y, -at.z)) wide = tall = 0; }
            else { Hole.Size(tnt, under, out wide, out tall, out inward); float weaker = Mathf.Clamp01(1 - away / Mathf.Max(1, wide)); wide *= weaker; tall *= weaker; }
            var s = new Strike { Kind = kind, Tnt = tnt, Away = away, Wide = wide, Tall = tall, Along = at.y, Height = -at.z, Starboard = at.x >= 0, UnderWater = under };
            if (wide > 0 && -at.z < form.top) s.Opened = flooding.Hit(s.Starboard, at.y, Mathf.Clamp(-at.z, 0, form.top), wide, tall, inward);
            if (under && tnt > 100 && away < 3 && at.y < -.375f * form.L) drive.Lose(at);
            s.Told = string.Format("{0}, {1} {2:0} m {3} of the middle, {4:0} m over the keel: {5}", kind, s.Starboard ? "starboard" : "port", Mathf.Abs(at.y), at.y >= 0 ? "ahead" : "astern", -at.z, caliber > 0 && wide == 0 ? "stopped by the belt" : s.Opened == 0 ? "no compartment opened" : string.Format("hole of {0:0.0} x {1:0.0} m, {2} compartments", wide, tall, s.Opened)); return s;
        }

        /// <summary>A bomb on her at this place, metres ahead of the middle. parked: aircraft stand on the flight deck.</summary>
        public BombHit Bombed(BombKind kind, float pierces, float tnt, float y, bool parked)
        {
            float at = y / (form.L / 2); BombHit h = Bomb.Strike(kind, pierces, tnt, (float)d.fd, (float)d.hdk, (float)d.mdk, Mathf.Abs(y + .03f * form.L) < (float)r.hl / 2, Mathf.Abs(y + .1f * form.L) < (float)r.plant / 2, Mathf.Abs(at) < .6f, parked, d.sides == "closed"); blaze.Hit(h); return h;
        }
        public void Torpedoed(float tnt) { blaze.Hit(1500 * Bomb.Size(tnt, 300)); }

        /// <summary>The place on deck where a shot or hole test begins: her side at half the draft.</summary>
        public Vector3 Side(bool starboard, float y) { float h = form.T * .5f; return new Vector3((starboard ? 1 : -1) * form.Half(y, h), y, -h); }
    }
}
