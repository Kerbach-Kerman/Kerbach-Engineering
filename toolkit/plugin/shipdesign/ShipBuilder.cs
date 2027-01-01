// The shapes of a designed carrier, made while the game runs: hull, hangar, flight deck, lifts, island, sponsons, screws and rudder. Metres; x to starboard, y over the keel, z ahead of her middle.
// Everything is in the places the designer's drawing shows. Ready() turns it into the axes of the part: x starboard, y ahead, z down, origin on the keel amidships (the HullFrame of ../shiptest).
// Surfaces are meshes of their own, so that each can wear its own paint; corners carry their place on the picture in metres.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A place for a gun part: kind "big", "single", "twin", "forty" or "twenty"; way: degrees from ahead, to starboard.</summary>
    public class GunPlace { public string kind; public Vector3 at; public float way; public int barrels, count = 1; }

    public class ShipModel
    {
        /// <summary>bottom, band, side, house (superstructure), deck (wood or steel of the flight deck), dark (openings, funnel tops), steel (bare decks, masts), line (markings), bronze.</summary>
        public Dictionary<string, PartMesh> skins = new Dictionary<string, PartMesh>(); public List<GunPlace> guns = new List<GunPlace>(); public List<Vector3[]> solids = new List<Vector3[]>();
        public HullForm form; public List<Vector3> isle;              // isle: corners of island and funnels, only while they are drawn for a test
        public float deck; public Vector3[] flat; public Vector3 island; public List<Vector3> screws = new List<Vector3>(), lifts = new List<Vector3>();
        public int Triangles { get { return skins.Values.Sum(m => m.triangles.Count / 3); } }
    }

    public class ShipBuilder
    {
        readonly ShipDesign d; readonly ShipFigures r; readonly ShipModel m = new ShipModel(); readonly Dictionary<string, MeshKit> kits = new Dictionary<string, MeshKit>();
        HullForm f; float fd, half, wide, mid, floor, bow, stern, body;          // flight deck over the keel, half its length and width, its middle (bow guns cut it short), hangar floor
        static float F(double v) { return (float)v; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        public static ShipModel Build(ShipDesign d) { return new ShipBuilder(d, d.Figures()).All(); }
        /// <summary>armed: with plain shapes of the guns on their places; they don't fire.</summary>
        public static ShipModel Build(ShipDesign d, ShipFigures r, bool armed = false) { return new ShipBuilder(d, r) { armed = armed }.All(); }
        public static bool Watch;                                 // for the tests
        bool armed; ShipBuilder(ShipDesign d, ShipFigures r) { this.d = d; this.r = r; }

        // ---- faces
        MeshKit Kit(string skin) { MeshKit k; if (!kits.TryGetValue(skin, out k)) kits[skin] = k = new MeshKit(); return k; }
        /// <summary>One flat face; out: any direction that points away from the solid. Its picture lies flat on it, in metres.</summary>
        void Face(string skin, Vector3 outside, params Vector3[] p)
        {
            Vector3 n = Vector3.zero; for (int i = 1; i + 1 < p.Length; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); if (n.sqrMagnitude < 1e-10f) return;
            var q = new Vector3[p.Length]; var t = new Vector2[p.Length]; float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z); bool turn = Vector3.Dot(n, outside) > 0;            // x is mirrored below, and with it the way round
            for (int i = 0; i < p.Length; i++) { Vector3 v = p[turn ? p.Length - 1 - i : i]; t[i] = ay >= ax && ay >= az ? new Vector2(v.x, v.z) : ax >= az ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y); q[i] = V(-v.x, v.y, v.z); }
            Kit(skin).Lay(q, t); if (m.isle != null) m.isle.AddRange(p);
        }
        void Box(string skin, float x0, float x1, float y0, float y1, float z0, float z1, string roof = null, bool under = true)
        {
            Prism(skin, new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) }, y0, y1, roof, under);
        }
        /// <summary>An upright body over an outline (x, z) that bulges nowhere inwards more than a little; its roof and floor are cut into triangles from the middle.</summary>
        void Prism(string skin, Vector2[] o, float y0, float y1, string roof = null, bool under = true, float shrink = 1, string foot = null)
        {
            int n = o.Length; Vector2 c = Vector2.zero; foreach (Vector2 p in o) c += p / n; Func<int, float, Vector3> at = (i, y) => { Vector2 p = y == y1 ? c + (o[i % n] - c) * shrink : o[i % n]; return V(p.x, y, p.y); };
            for (int i = 0; i < n; i++) { Vector2 a = o[i], b = o[(i + 1) % n], e = b - a; if (e.sqrMagnitude < 1e-8f) continue; var outward = new Vector2(e.y, -e.x); if (Area(o) < 0) outward = -outward; Face(skin, V(outward.x, 0, outward.y), at(i, y0), at(i + 1, y0), at(i + 1, y1), at(i, y1)); }
            for (int i = 0; i < n; i++) { Face(roof ?? skin, Vector3.up, V(c.x, y1, c.y), at(i, y1), at(i + 1, y1)); if (under) Face(foot ?? skin, -Vector3.up, V(c.x, y0, c.y), at(i, y0), at(i + 1, y0)); }
        }
        static float Area(Vector2[] o) { float s = 0; for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; s += a.x * b.y - b.x * a.y; } return s; }
        // a bar between two places
        void Bar(string skin, Vector3 a, Vector3 b, float thick, int around = 6, float end = -1)
        {
            if (end < 0) end = thick; Vector3 w = (b - a).normalized, s = Vector3.Cross(w, Mathf.Abs(w.y) < .8f ? Vector3.up : Vector3.right).normalized, u = Vector3.Cross(w, s);
            for (int i = 0; i < around; i++)
            {
                float p = 2 * Mathf.PI * i / around, q = 2 * Mathf.PI * (i + 1) / around; Vector3 e = s * Mathf.Cos(p) + u * Mathf.Sin(p), g = s * Mathf.Cos(q) + u * Mathf.Sin(q);
                Face(skin, e + g, a + e * thick / 2, a + g * thick / 2, b + g * end / 2, b + e * end / 2); Face(skin, w, b, b + e * end / 2, b + g * end / 2); Face(skin, -w, a, a + e * thick / 2, a + g * thick / 2);
            }
        }
        static Vector2[] Oval(float x, float z, float w, float l, int n = 16, float power = 3) { var o = new Vector2[n]; for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * (i + .5f) / n, c = Mathf.Cos(a), s = Mathf.Sin(a); o[i] = new Vector2(x + w / 2 * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / power), z + l / 2 * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2 / power)); } return o; }

        // ---- the ship
        ShipModel All()
        {
            m.form = f = new HullForm(d, r); fd = m.deck = F(d.hgt); half = F(r.fl) / 2; wide = F(d.fw) / 2; mid = -F(r.cut) / 2; floor = f.top; bow = f.End(f.top, true); stern = -f.End(f.top, false); body = d.ang > 0 ? Mathf.Min(F(d.bwl) * 1.05f, F(d.fw)) : F(d.fw);
            Hull(); Hangar(); Deck(); if (Watch) m.isle = new List<Vector3>(); Island(); List<Vector3> seen = m.isle; m.isle = null; Guns(); if (armed) foreach (GunPlace g in m.guns) Gun(g); Stern(); Solids(); m.isle = seen;
            foreach (var k in kits) { PartMesh q = k.Value.Ready(0, false, 32).paint; if (q != null && q.triangles.Count > 0) m.skins[k.Key] = q; } return m;
        }

        void Hull()
        {
            List<float> h = f.Levels(); float[] v = HullForm.Stations(56); int n = v.Length - 1;
            foreach (int s in new[] { -1, 1 })
            {
                for (int k = 0; k + 1 < h.Count; k++)
                {
                    string skin = h[k + 1] <= f.T - .69f ? "bottom" : h[k] < f.T + .69f ? "band" : "side";
                    for (int i = 0; i < n; i++) { Vector3 a = f.On(v[i], h[k], s), b = f.On(v[i + 1], h[k], s), c = f.On(v[i + 1], h[k + 1], s), e = f.On(v[i], h[k + 1], s), o = V(s, -.05f, (v[i] + v[i + 1]) * .4f); Face(skin, o, a, b, c); Face(skin, o, a, c, e); }
                }
                for (int i = 0; i < n; i++) Face("bottom", -Vector3.up, f.On(v[i], 0, s), f.On(v[i + 1], 0, s), V(0, 0, f.On(v[i + 1], 0, s).z), V(0, 0, f.On(v[i], 0, s).z));
                for (int i = 0; i < n; i++) Face("steel", Vector3.up, f.On(v[i], f.top, s), f.On(v[i + 1], f.top, s), V(0, f.top, f.On(v[i + 1], f.top, s).z), V(0, f.top, f.On(v[i], f.top, s).z));
            }
            // the forecastle, a deck higher than the hangar; a closed bow goes up to the flight deck
            bool closed = d.bow == "closed"; float to = closed ? fd - 1 : Mathf.Min(f.top + 2.6f, fd - 3); if (to > f.top + .5f) Raised(closed ? .62f : .70f, 1, to, closed ? 1.5f : .6f, true);
            if (d.sides == "closed") Raised(-1, -.72f, Mathf.Min(f.top + 2.6f, fd - 3), 0, false);
        }
        // the sides carried on upwards between two stations
        void Raised(float from, float till, float to, float lean, bool ahead)
        {
            const int N = 18; Func<int, int, bool, Vector3> at = (i, s, up) => { float u = Mathf.Lerp(from, till, i / (float)N), w = ahead ? 1 - (1 - (u - from) / (till - from)) * (1 - (u - from) / (till - from)) : 1; u = ahead ? from + (till - from) * w : u; Vector3 p = f.On(u, f.top, s); if (!up) return p; float k = Mathf.Abs(u) > .9999f ? 0 : 1; return V(p.x + s * lean * k * (ahead ? w : 1), to, p.z + (ahead ? lean * w : 0)); };
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < N; i++)
                {
                    Vector3 a = at(i, s, false), b = at(i + 1, s, false), c = at(i + 1, s, true), e = at(i, s, true); var o = V(s, 0, ahead ? .3f : -.3f); Face("side", o, a, b, c); Face("side", o, a, c, e); Face("steel", Vector3.up, e, c, V(0, to, c.z), V(0, to, e.z));
                }
            Vector3 l = at(ahead ? 0 : N, -1, false), t = at(ahead ? 0 : N, -1, true); Face("house", V(0, 0, ahead ? -1 : 1), l, V(-l.x, l.y, l.z), V(-t.x, t.y, t.z), t);
        }

        void Hangar()
        {
            float hl = F(r.hl), z0 = -.5f * F(d.hl) - F(d.lwl) * .03f, z1 = z0 + hl, under = fd - 1, x = Mathf.Min(F(d.bwl) * .485f, F(d.hw) / 2 + 2.6f), gallery = Mathf.Max(floor + 2.5f, under - 2.5f); bool open = d.sides == "open";
            // the gallery deck hangs below the flight deck all round
            float gx = Mathf.Min(body / 2 - .6f, x + 2.2f); Box("house", -gx, gx, gallery, under, z0 - 9, z1 + 9);
            // the hangar: a wall with tall openings, each with a shutter half rolled up, or a closed wall
            int bays = Mathf.Max(3, Mathf.RoundToInt(hl / 13)); float step = hl / bays; Func<float, float> X = z => Mathf.Max(2, Mathf.Min(x, f.Half(z, f.top) - .25f));      // never wider than the deck it stands on
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < bays; i++)
                {
                    float a = z0 + step * i, b = open ? a + step * .2f : a + step, c = a + step, xa = X(a), xb = X(b), xc = X(c); Face("house", V(s, 0, 0), V(s * xa, floor, a), V(s * xb, floor, b), V(s * xb, gallery, b), V(s * xa, gallery, a)); if (!open) continue; float lip = gallery - (i % 3 == 1 ? .25f : .6f) * (gallery - floor) * .6f;
                    Face("house", V(s, 0, 0), V(s * xb, lip, b), V(s * xc, lip, c), V(s * xc, gallery, c), V(s * xb, gallery, b)); Face("dark", V(s, 0, 0), V(s * (xb - .7f), floor, b), V(s * (xc - .7f), floor, c), V(s * (xc - .7f), lip, c), V(s * (xb - .7f), lip, b));
                    Face("house", -Vector3.up, V(s * xb, lip, b), V(s * xc, lip, c), V(s * (xc - .7f), lip, c), V(s * (xb - .7f), lip, b)); foreach (float z in new[] { b, c }) { float w = z == b ? xb : xc; Face("house", V(0, 0, z == b ? 1 : -1), V(s * w, floor, z), V(s * (w - .7f), floor, z), V(s * (w - .7f), lip, z), V(s * w, lip, z)); }
                }
            foreach (float z in new[] { z0, z1 }) { float w = X(z); Face("house", V(0, 0, z == z0 ? -1 : 1), V(-w, floor, z), V(w, floor, z), V(w, gallery, z), V(-w, gallery, z)); }
            // quarters before and behind it, as far as the hull below is wide enough, then pillars under the ends of the flight deck
            foreach (int way in new[] { -1, 1 })
            {
                float from = way < 0 ? z0 : z1, to = from; while (Mathf.Abs(to) < f.L * .47f && f.Half(to + way * 2, f.top) > 5.5f) to += way * 2; if (way > 0) nose = to; if (Mathf.Abs(to - from) < 3) continue; float w = Mathf.Min(x * .8f, f.Half(to, f.top) - .6f), v = X(from) * .9f;
                Prism("house", way < 0 ? new[] { new Vector2(-w, to), new Vector2(w, to), new Vector2(v, from), new Vector2(-v, from) } : new[] { new Vector2(-v, from), new Vector2(v, from), new Vector2(w, to), new Vector2(-w, to) }, floor, under, null, false);
                float end = mid + way * (half - 3); if (d.bow == "closed" && way > 0) continue;
                for (float z = to + way * 7; way * (end - z) > 0 && Mathf.Abs(z) < Mathf.Abs(way < 0 ? stern : bow) - 4; z += way * 9) foreach (int s in new[] { -1, 1 }) { float px = Mathf.Min(f.Half(z, f.top) - .8f, body * .38f); if (px > 1) Bar("house", V(s * px, f.top, z), V(s * Mathf.Min(body * .4f, px + 2), under, z), .9f); }
            }
        }

        /// <summary>The flight deck from above (x, z), as the drawing has it.</summary>
        Vector2[] Outline()
        {
            float w = wide, g = half, b = body; Func<float, float, Vector2> q = (z, x) => new Vector2(x, z + mid);
            if (d.ang > 0) return new[] { q(-g, -b * .42f), q(-g * .72f, -b * .6f), q(-g * .45f, -(w + 4)), q(g * .42f, -(w + 4)), q(g * .58f, -b * .55f), q(g, -b * .34f), q(g, b * .34f), q(g * .7f, b * .5f), q(g * .45f, w - 4), q(-g * .5f, w - 4), q(-g * .72f, b * .5f), q(-g, b * .42f) };
            return new[] { q(-g, -w * .78f), q(-g * .88f, -w), q(g * .82f, -w), q(g, -w * .66f), q(g, w * .66f), q(g * .82f, w), q(-g * .88f, w), q(-g, w * .78f) };
        }

        void Deck()
        {
            Vector2[] o = Outline(); m.flat = o.Select(p => V(p.x, fd, p.y)).ToArray(); Prism("side", o, fd - 1, fd, "deck", true, 1, "house");
            // round-downs at both ends
            foreach (int way in new[] { -1, 1 }) { float w = way < 0 ? (d.ang > 0 ? body * .42f : wide * .78f) : d.ang > 0 ? body * .34f : wide * .66f, z = mid + way * half; for (int i = 0; i < 3; i++) { float a = i * 30 * Mathf.Deg2Rad, b = (i + 1) * 30 * Mathf.Deg2Rad; Face("deck", V(0, 1, way), V(-w, fd - 1.6f * (1 - Mathf.Cos(a)), z + way * 1.6f * Mathf.Sin(a)), V(w, fd - 1.6f * (1 - Mathf.Cos(a)), z + way * 1.6f * Mathf.Sin(a)), V(w, fd - 1.6f * (1 - Mathf.Cos(b)), z + way * 1.6f * Mathf.Sin(b)), V(-w, fd - 1.6f * (1 - Mathf.Cos(b)), z + way * 1.6f * Mathf.Sin(b))); } }
            // markings lie 6 cm over the deck: closer, and far away both flicker through each other
            const float Up = .06f; Action<string, Vector2, Vector2, float> stripe = (skin, a, b, w) => { Vector2 e = (b - a).normalized * w / 2; var n = new Vector2(-e.y, e.x); Face(skin, Vector3.up, V(a.x + n.x, fd + Up, a.y + n.y), V(b.x + n.x, fd + Up, b.y + n.y), V(b.x - n.x, fd + Up, b.y - n.y), V(a.x - n.x, fd + Up, a.y - n.y)); };
            float an = F(d.ang) * Mathf.Deg2Rad, l = F(d.lsz);
            if (d.ang > 0)
            {
                Func<float, float, Vector2> p = (along, x) => { float z = -half * .95f + along * Mathf.Cos(an) + x * Mathf.Sin(an); return new Vector2(body * .16f - along * Mathf.Sin(an) + x * Mathf.Cos(an), z + mid); };
                float len = half * 1.42f; foreach (float x in new[] { -11f, 11 }) stripe("line", p(0, x), p(len, x), .6f); for (float a = 4; a < len - 8; a += 14) stripe("line", p(a, 0), p(a + 8, 0), .6f);
                for (int i = 0; i < d.wires; i++) { float a = half * .25f + i * half * .42f / Mathf.Max(1, d.wires); stripe("dark", p(a, -13), p(a, 13), .22f); }
            }
            else
            {
                for (float z = -half * .97f; z < half * .97f - 8; z += 14) stripe("line", new Vector2(0, z + mid), new Vector2(0, z + mid + 8), .5f); foreach (int s in new[] { -1, 1 }) stripe("line", new Vector2(s * wide * .5f, -half * .95f + mid), new Vector2(s * wide * .5f, half * .9f + mid), .35f);
                for (int i = 0; i < d.wires; i++) { float z = -half * .86f + i * half * .78f / Mathf.Max(1, d.wires); stripe("dark", new Vector2(-wide * .85f, z + mid), new Vector2(wide * .85f, z + mid), .22f); }
                for (int i = 0; i < d.barr * 3; i++) foreach (int s in new[] { -1, 1 }) { float z = half * (-.04f + i * .05f) + mid; Bar("dark", V(s * wide * .8f, fd, z), V(s * wide * .8f, fd + 1.3f, z), .35f); if (s > 0) stripe("dark", new Vector2(-wide * .8f, z), new Vector2(wide * .8f, z), .35f); }
            }
            // lifts in the middle: a frame round the plate; at the edge: a platform on brackets
            float[] at = new[] { new float[0], new[] { 0f }, new[] { .46f, -.5f }, new[] { .5f, .02f, -.52f }, new[] { .6f, .22f, -.18f, -.56f } }[d.lc];
            foreach (float a in at) { float z = a * half + mid, w = l * .45f; m.lifts.Add(V(0, fd, z)); foreach (int s in new[] { -1, 1 }) { stripe("dark", new Vector2(s * w, z - l / 2), new Vector2(s * w, z + l / 2), .3f); stripe("dark", new Vector2(-w, z + s * l / 2), new Vector2(w, z + s * l / 2), .3f); } }
            float[][] edges = d.ang > 0 ? new[] { new[] { .33f, 1f }, new[] { -.1f, 1f }, new[] { -.42f, 1f }, new[] { .44f, -1f } } : new[] { new[] { .05f, -1f }, new[] { -.35f, 1f }, new[] { .35f, 1f }, new[] { -.55f, -1f } };
            for (int i = 0; i < d.le; i++)
            {
                float s = edges[i][1] * (d.ang > 0 ? 1 : Way), z = edges[i][0] * half + mid, x = d.ang > 0 ? (s > 0 ? wide - 4 : wide + 4) : wide, w = l * .8f; m.lifts.Add(V(s * (x + w / 2), fd, z)); Box("side", Mathf.Min(s * x, s * (x + w)), Mathf.Max(s * x, s * (x + w)), fd - .8f, fd, z - l / 2, z + l / 2, "deck");
                foreach (float e in new[] { -.42f, 0, .42f }) Bar("house", V(s * (x - 2), fd - 5.5f, z + e * l), V(s * (x + w * .85f), fd - .8f, z + e * l), .5f);
            }
            // catapults
            for (int i = 0; i < d.nc; i++) { float x = i < 2 ? (d.nc < 2 ? -.3f : i > 0 ? .34f : -.34f) * Mathf.Min(wide, body / 2) : -(body / 2 + (i - 2) * 9 + 2), z = i < 2 ? half * .96f : half * .4f, len = d.cat == "steam" ? 76 : 30; if (i > 1) { z += mid; stripe("dark", new Vector2(x, z), new Vector2(x + len * Mathf.Sin(an) * .9f, z - len), .5f); } else stripe("dark", new Vector2(x, z + mid), new Vector2(x, z + mid - len), .5f); }
        }

        float Ix { get { float il = Il; return Mathf.Min(F(d.lwl) * .06f, half + mid - il / 2 - 4); } }
        float Il { get { return Mathf.Min(F(d.il), F(r.fl) * .3f); } }
        float Way { get { return d.side == "port" ? -1 : 1; } }
        float Edge { get { return Way * (d.ang > 0 ? wide - 4 * Way : wide); } }

        /// <summary>Six metres of room along the deck edge that guns keep clear of: funnels at the side, the French funnel chamber. x: the side, z: the middle, y: half the length.</summary>
        float nose;                                               // how far ahead the quarters under the flight deck reach
        readonly List<Vector3> busy = new List<Vector3>();

        // The island in the style of a country (ShipDesign.Styles says after which ships). Looks only: island length and funnel place decide weight, height and room, whatever the style.
        // Every style stands on the same piece of deck, l by w; the funnel is in the island, by itself behind a short island, or at the deck's side.
        void Island()
        {
            if (d.fun == "side") SideFunnels(); if (d.side == "none") { Flush(); return; }
            float l = Il, z = Ix, w = Mathf.Min(6.4f, 3.6f + l * .1f), x = Edge - Way * (w / 2 + .4f), y = fd; bool apart = d.fun == "apart", stack = d.fun == "island"; m.island = V(x, y, z);
            if (apart) { float back = z - l / 2, n = l * .58f; Funnel(x, back + n / 2, w, n, y, y + .4f); z += l / 2; l = Mathf.Max(6, l * .3f); z -= l / 2; }
            float mz = z, foot = y + 9.9f, hz = z - l * .12f, hy = y + 6;       // the mast and what it stands on; where the height radar stands
            if (d.sty == "uk")
            {
                // long and low with round ends, the bridge at its front, a round funnel with a cap in the middle, clear on both sides; two masts, the front one with a homing beacon's lantern
                Prism("house", Oval(x, z, w, l, 24, 2.7f), y, y + 3.2f, "steel", false); Prism("house", Oval(x, z + l * .03f, w * .88f, l * .88f, 24, 2.7f), y + 3.2f, y + 5.6f, "steel", false);
                Openings(Oval(x, z, w, l, 24, 2.7f), y, 1.9f); Openings(Oval(x, z + l * .03f, w * .88f, l * .88f, 24, 2.7f), y + 3.2f, 2.1f, false); Rail(Oval(x, z, w * .97f, l * .985f, 24, 2.7f), y + 3.2f); Rail(Oval(x, z + l * .03f, w * .85f, l * .865f, 24, 2.7f), y + 5.6f); Ladder(Aft(Oval(x, z, w, l, 24, 2.7f)), y, y + 4.2f); Ladder(Aft(Oval(x, z + l * .03f, w * .88f, l * .88f, 24, 2.7f)), y + 3.2f, y + 6.6f);
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .22f, z - l * .3f, y + 5.6f, V(s, .1f, -.5f)); Halyards(x + s * 2.2f, y + 17.6f, z + l * .27f - Mathf.Max(5, l * .3f) * .62f, y + 6.2f, -1.6f); }
                float bz = z + l * .27f, bl = Mathf.Max(5, l * .3f); Rooms(x, bz, w * .92f, bl, y + 5.6f, 2, 2.3f, 1.12f); float top = y + 5.6f + 2 * 2.3f; Director(x, bz + bl * .1f, top, 1.4f); Director(x, z - l * .38f, y + 5.6f, 1.1f);
                if (stack) Funnel(x, z - l * .09f, w, Mathf.Max(4, l * .15f), y + 5.6f, y); mz = bz - bl * .62f; foot = y + 5.6f; Mast(x, mz, foot, y + 21, y + 27, foot); Prism("steel", Oval(x, mz, 2.2f, 2.2f, 10, 2), y + 21, y + 21.3f); Bar("house", V(x, y + 27, mz), V(x, y + 28.8f, mz), 1.5f, 10);
                Bar("house", V(x, y + 5.6f, z - l * .26f), V(x, y + 21, z - l * .26f), .55f, 6, .25f); Yard(x, y + 16.5f, z - l * .26f, 2.6f); hz = z - l * .3f; hy = y + 5.6f;
            }
            else if (d.sty == "jp")
            {
                // a short, tall tower of many floors with a walk round each; the funnel leans out over the side
                float tl = apart || !stack ? l * .9f : l * .46f, tz = z + l / 2 - tl / 2; Prism("house", Oval(x, z, w, l, 20, 5), y, y + 2.7f, "steel", false);
                Openings(Oval(x, z, w, l, 20, 5), y, 1.8f); Rail(Oval(x, z, w * .97f, l * .985f, 20, 5), y + 2.7f); Ladder(Aft(Oval(x, z, w, l, 20, 5)), y, y + 3.7f); Ladder(Aft(Oval(x, tz, w * .86f, tl * .86f, 20, 4)), y + 2.7f, y + 9);
                for (int i = 0; i < 4; i++) { float a = y + 2.7f + i * 2.6f, k = 1 - .07f * i; Floor(x, tz + i * .25f, w * .86f * k, tl * .86f * k, a, 2.6f, i > 1, 4, 1.3f - .04f * i); } float top = y + 2.7f + 4 * 2.6f;
                Bar("house", V(x, top, tz + tl * .12f), V(x, top + 1.3f, tz + tl * .12f), 2.2f, 12); Box("house", x - 1.5f, x + 1.5f, top + 1.3f, top + 2.7f, tz + tl * .12f - 1.1f, tz + tl * .12f + 1.1f); Bar("house", V(x - 3, top + 2, tz + tl * .12f), V(x + 3, top + 2, tz + tl * .12f), .8f, 8); Ends(x, top + 2, tz + tl * .12f, 3, .6f); Posts(Oval(x, tz + .75f, w * .86f * .79f * 1.1f, tl * .86f * .79f * 1.1f, 20, 4), top);
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .2f, z - l * .47f + 1, y + 2.7f, V(s, .1f, -.3f)); Halyards(x + s * 2.4f, y + 16.8f, tz - tl * .3f, y + 11, -1.2f); }
                if (stack) Funnel(x, z - l * .2f, w, Mathf.Max(4, l * .34f), y + 2.7f, y); mz = tz - tl * .3f; foot = top; Mast(x, mz, foot, y + 20, y + 26, y + 2.7f); hz = z - l * .44f; hy = y + 2.7f;
            }
            else if (d.sty == "de")
            {
                // very long and low with flat sides; a square tower ahead, directors under round hoods at both ends, a broad funnel with a cap bent aft
                Prism("house", Oval(x, z, w, l, 20, 8), y, y + 2.9f, "steel", false); Prism("house", Oval(x, z, w * .9f, l * .94f, 20, 8), y + 2.9f, y + 5.6f, "steel", false); for (int i = 0; i < 2; i++) Prism("house", Oval(x, z + l * (i > 0 ? -.3f : .02f), w * 1.12f, Mathf.Max(3, l * .14f), 14, 4), y + 5.2f, y + 5.6f, "steel");
                Openings(Oval(x, z, w, l, 20, 8), y, 1.8f); Openings(Oval(x, z, w * .9f, l * .94f, 20, 8), y + 2.9f, 2.3f, false); Rail(Oval(x, z, w * .88f, l * .925f, 20, 8), y + 5.6f); Ladder(Aft(Oval(x, z, w, l, 20, 8)), y, y + 3.9f); Ladder(Aft(Oval(x, z, w * .9f, l * .94f, 20, 8)), y + 2.9f, y + 6.6f);
                foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Light(x + s * w * .42f, z + l * (i > 0 ? -.3f : .02f), y + 5.6f, V(s, .1f, .2f));
                float tl = Mathf.Max(5, l * .22f), tz = z + l * .28f; Rooms(x, tz, w * .84f, tl, y + 5.6f, 2, 3, 1.14f, 7); float top = y + 11.6f; Hood(x, tz + tl * .2f, top, 1.9f); Hood(x, z + l * .44f, y + 5.6f, 1.5f); Hood(x, z - l * .44f, y + 5.6f, 1.7f);
                if (stack) Funnel(x, z - l * .08f, w, Mathf.Max(4, l * .26f), y + 5.6f, y); mz = tz - tl * .3f; foot = top; Bar("house", V(x, foot, mz), V(x, y + 21, mz), 1.1f, 8, .7f); Bar("house", V(x, y + 21, mz), V(x, y + 28, mz), .45f, 6, .2f); Yard(x, y + 18, mz, 3.6f); Yard(x, y + 23, mz, 2.4f); Prism("house", Oval(x, mz, 2.8f, 2.8f, 12, 2), y + 20.6f, y + 21.2f, "steel"); Rail(Oval(x, mz, 2.7f, 2.7f, 12, 2), y + 21.2f); Halyards(x - 2.8f, y + 18, mz, y + 12, -1.4f); Halyards(x + 2.8f, y + 18, mz, y + 12, -1.4f); hz = z - l * .27f; hy = y + 5.6f;
            }
            else if (d.sty == "fr")
            {
                // set outwards on a chamber at the ship's side that mixes air into the smoke; the funnel is the island's own back, wide below and narrow above; two directors over each other on a round tower, two side by side aft
                x += Way * w * .45f; m.island = V(x, y, z); Chamber(x, z - l * .05f, w, l * .8f); Prism("house", Oval(x, z, w, l, 24, 3.4f), y, y + 3.6f, "steel", false, 1, "house");
                Openings(Oval(x, z, w, l, 24, 3.4f), y, 1.9f); Rail(Oval(x, z, w * .97f, l * .985f, 24, 3.4f), y + 3.6f); Ladder(Aft(Oval(x, z, w, l, 24, 3.4f)), y, y + 4.6f);
                float tl = Mathf.Min(w * .95f, l * .4f), tz = z + l / 2 - tl * .62f; Prism("house", Oval(x, tz, w * 1.1f, tl * 1.15f, 20, 2.6f), y + 3.6f, y + 6.2f, "steel", false); Openings(Oval(x, tz, w * 1.1f, tl * 1.15f, 20, 2.6f), y + 3.6f, 1.8f, false); Rail(Oval(x, tz, w * 1.07f, tl * 1.12f, 20, 2.6f), y + 6.2f); Rooms(x, tz, w * .8f, tl * .84f, y + 6.2f, 2, 2.5f, 1.25f, 2); float top = y + 11.2f; Director(x, tz, top, .9f, 1.12f); Director(x, tz - .2f, top + 2.3f, .8f, .9f);
                if (stack) Funnel(x, z - l * .12f, w, Mathf.Max(4.5f, l * .44f), y + 3.6f, y); foreach (int s in new[] { -1, 1 }) { Bar("house", V(x + s * w * .25f, y + 3.6f, z - l * .42f), V(x + s * w * .25f, y + 5, z - l * .42f), 1.5f, 10); Box("house", x + s * w * .25f - .9f, x + s * w * .25f + .9f, y + 5, y + 6.2f, z - l * .42f - .9f, z - l * .42f + .9f); }
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .28f, z - l * .34f, y + 3.6f, V(s, .1f, -.2f)); Halyards(x + s * 2.4f, y + 15, tz - tl * .55f, y + 7, -1.2f); } mz = tz - tl * .55f; foot = y + 6.2f; Mast(x, mz, foot, y + 18, y + 25, y + 3.6f); hz = z - l * .4f; hy = y + 3.6f;
            }
            else if (d.sty == "ru")
            {
                // after the cruisers: a tower like a slim cone with a big director on top, two slender funnels raked aft, the mast between them
                Prism("house", Oval(x, z, w, l, 20, 3.6f), y, y + 2.8f, "steel", false); float tl = Mathf.Min(w * 1.05f, l * .42f), tz = z + l / 2 - tl * .62f; Prism("house", Oval(x, tz, w * .98f, tl, 20, 2), y + 2.8f, y + 8, null, false, .74f); Prism("house", Oval(x, tz, w * 1.05f, tl * 1.05f, 20, 2), y + 5, y + 5.5f, "steel");
                Openings(Oval(x, z, w, l, 20, 3.6f), y, 1.9f); Rail(Oval(x, z, w * .97f, l * .985f, 20, 3.6f), y + 2.8f); Rail(Oval(x, tz, w * 1.03f, tl * 1.03f, 20, 2), y + 5.5f); Ports(Oval(x, tz, w * .87f, tl * .89f, 20, 2), y + 6.6f, 1.5f); Ports(Oval(x, tz, w * .59f, tl * .59f, 20, 2), y + 12.3f, 1.4f); Ladder(Aft(Oval(x, z, w, l, 20, 3.6f)), y, y + 3.8f); Ladder(Aft(Oval(x, tz, w * .98f, tl, 20, 2)), y + 2.8f, y + 8);
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .3f, z - l * .1f, y + 2.8f, V(s, .1f, 0)); Halyards(x + s * 2.4f, y + 17, z - l * .1f, y + 3.4f, -1); }
                Floor(x, tz, w * .78f, tl * .78f, y + 8, 2.3f, true, 2, 1.18f); Prism("house", Oval(x, tz, w * .66f, tl * .66f, 20, 2), y + 10.3f, y + 14, null, false, .72f); Floor(x, tz, w * .56f, tl * .56f, y + 14, 1.8f, true, 2, 1.25f); Bar("house", V(x, y + 15.8f, tz), V(x, y + 16.5f, tz), 1.6f, 12); Hood(x, tz, y + 16.4f, 1.5f); Bar("house", V(x - 2.4f, y + 17, tz), V(x + 2.4f, y + 17, tz), .6f, 8); Director(x, z - l * .44f, y + 2.8f, 1.1f);
                mz = z - l * .1f; if (stack) { float n = Mathf.Max(2.6f, l * .15f); Funnel(x, z + l * .03f, w, n, y + 2.8f, y); Funnel(x, z - l * .23f, w, n, y + 2.8f, y); } else mz = tz - tl * .75f; foot = y + 2.8f; Mast(x, mz, foot, y + 20, y + 26, foot, stack ? .35f : 1); hz = z - l * .36f; hy = y + 2.8f;
            }
            else if (d.sty == "it")
            {
                // a tall round tower, as thick above as below, with a walk at every second floor; then a gap, and one large upright round funnel. No mast of its own, only a pole behind the tower
                Prism("house", Oval(x, z, w, l, 24, 3), y, y + 2.8f, "steel", false); float tl = Mathf.Min(w * .9f, l * .36f), tz = z + l / 2 - tl * .7f; for (int i = 0; i < 4; i++) Floor(x, tz, w * .78f, tl * .9f, y + 2.8f + i * 2.9f, 2.9f, i == 1 || i == 3, 2, i % 2 > 0 ? 1.34f : 1.02f); float top = y + 14.4f;
                Openings(Oval(x, z, w, l, 24, 3), y, 1.9f); Rail(Oval(x, z, w * .97f, l * .985f, 24, 3), y + 2.8f); Ladder(Aft(Oval(x, z, w, l, 24, 3)), y, y + 3.8f); Ladder(Aft(Oval(x, tz, w * .78f, tl * .9f, 20, 2)), y + 2.8f, y + 7.8f);
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .3f, z - l * .34f, y + 2.8f, V(s, .1f, -.2f)); Halyards(x + s * 1.8f, y + 20, tz - tl * .52f, y + 12, -1.2f); } Ends(x, top + 1.8f, tz, 3.2f, .55f);
                Bar("house", V(x, top, tz), V(x, top + 1, tz), 2.4f, 12); Prism("house", Oval(x, tz, 3.4f, 3.4f, 16, 2), top + 1, top + 2.6f, null, true, .8f); Bar("house", V(x - 3.2f, top + 1.8f, tz), V(x + 3.2f, top + 1.8f, tz), .75f, 8); Director(x, z - l * .44f, y + 2.8f, 1);
                if (stack) Funnel(x, z - l * .17f, w, Mathf.Max(4.5f, l * .25f), y + 2.8f, y); mz = tz - tl * .52f; foot = y + 8; Bar("house", V(x, foot, mz), V(x, y + 24, mz), .5f, 6, .2f); Yard(x, y + 20, mz, 2.4f); hz = z - l * .36f; hy = y + 2.8f;
            }
            else
            {
                // American: a broad stepped block with the bridges ahead of the middle and a thick, short, flat-sided funnel in it; a three-legged mast
                Prism("house", Oval(x, z, w, l, 20, 5), y, y + 2.8f, "steel", false); Prism("house", Oval(x, z, w * .96f, l * .97f, 20, 5), y + 2.8f, y + 6, "steel", false);
                Openings(Oval(x, z, w, l, 20, 5), y, 1.8f); Openings(Oval(x, z, w * .96f, l * .97f, 20, 5), y + 2.8f, 2.1f, false); Rail(Oval(x, z, w * .94f, l * .955f, 20, 5), y + 6); Ladder(Aft(Oval(x, z, w, l, 20, 5)), y, y + 7);
                // bridge, flag bridge and pilot house, each with a dark row of windows
                float bz = z + l * .12f, bl = Mathf.Max(6, l * .36f); Prism("house", Oval(x, bz, w * 1.12f, bl * 1.1f, 20, 4), y + 6, y + 7.1f, "steel"); Prism("house", Oval(x, bz, w * .9f, bl * .92f, 20, 4), y + 7.1f, y + 8.1f, null, false); Prism("dark", Oval(x, bz, w * .88f, bl * .9f, 20, 4), y + 8.1f, y + 8.9f, null, false);
                Prism("house", Oval(x, bz, w * 1.1f, bl, 20, 4), y + 8.9f, y + 9.9f, "steel"); Prism("house", Oval(x, bz, w * .74f, bl * .7f, 16, 4), y + 9.9f, y + 10.7f, null, false); Prism("dark", Oval(x, bz, w * .72f, bl * .68f, 16, 4), y + 10.7f, y + 11.4f, null, false); Prism("house", Oval(x, bz, w * .84f, bl * .78f, 16, 4), y + 11.4f, y + 12, "steel");
                Panes(Oval(x, bz, w * .9f, bl * .92f, 20, 4), y + 8.1f, y + 8.9f); Panes(Oval(x, bz, w * .74f, bl * .7f, 16, 4), y + 10.7f, y + 11.4f); Rail(Oval(x, bz, w * 1.1f, bl * 1.08f, 20, 4), y + 7.1f); Rail(Oval(x, bz, w * 1.08f, bl * .98f, 20, 4), y + 9.9f); Rail(Oval(x, bz, w * .81f, bl * .75f, 16, 4), y + 12); Gussets(Oval(x, bz, w * .96f, bl * 1.02f, 20, 4), y + 6, w * .07f);
                foreach (int s in new[] { -1, 1 }) { Light(x + s * w * .3f, z - l * .1f, y + 6, V(s, .1f, -.2f)); Halyards(x + s * 2.4f, y + 17, bz - bl * .34f, y + 10.4f, -1.4f); Box("steel", x + s * w * .36f - .35f, x + s * w * .36f + .35f, y + 9.9f, y + 10.9f, bz - bl * .44f, bz - bl * .44f + 1.1f); }
                // gun directors, each with its radar on the roof
                Director(x, bz + bl * .18f, y + 12, 1.4f, 1.05f); Director(x, z - l * .46f, y + 6, 2.4f);
                if (stack) Funnel(x, z - l * .27f, w, Mathf.Max(4, l * .28f), y + 6, y); mz = bz - bl * .34f; Mast(x, mz, foot, y + 20, y + 29, y + 6); Yard(x, y + 24, mz, 2.4f);
            }
            if (d.radar > 0) Net(x, y + 22.4f, mz + 1, 5.2f, 2.6f, y + 20); if (d.radar > 1) { Net(x, y + 16.6f, hz, 3, 4.6f, hy); Net(x, y + 27, mz + .8f, 7, 2, y + 25.5f); }
        }
        // one or more floors over each other: a wall, a dark row of windows and a walk with a low wall round it, rim times as wide
        void Rooms(float x, float z, float w, float l, float y, int floors, float high, float rim, float power = 2.7f) { for (int i = 0; i < floors; i++) { float k = 1 - .12f * i; Floor(x, z, w * k, l * k, y + i * high, high, true, power, rim); } }
        void Floor(float x, float z, float w, float l, float y, float high, bool windows, float power, float rim)
        {
            float a = y + high * .42f, b = y + high * .74f; if (windows) { Prism("house", Oval(x, z, w, l, 20, power), y, a, null, false); Prism("dark", Oval(x, z, w * .97f, l * .97f, 20, power), a, b, null, false); Panes(Oval(x, z, w, l, 20, power), a, b); } else { Prism("house", Oval(x, z, w, l, 20, power), y, b, null, false); Openings(Oval(x, z, w, l, 20, power), y, high * .5f, false); } Prism("house", Oval(x, z, w * rim, l * rim, 20, power), b, y + high, "steel"); if (rim > 1.09f) Rail(Oval(x, z, w * rim * .97f, l * rim * .97f, 20, power), y + high);
        }
        void Yard(float x, float y, float z, float half) { Bar("house", V(x - half, y, z), V(x + half, y, z), .22f, 4); foreach (int s in new[] { -1, 1 }) { Wire("steel", V(x + s * half, y, z), V(x + s * half, y + 1.7f, z), .07f); Box("steel", x + s * half * .6f - .14f, x + s * half * .6f + .14f, y + .1f, y + .5f, z - .14f, z + .14f); } }
        // three legs, or one when narrow, and a pole on top; the two rear legs stand lower
        void Mast(float x, float z, float foot, float top, float tip, float low, float spread = 1)
        {
            foreach (float[] leg in new[] { new[] { 0f, 0f }, new[] { -1.5f, -2.6f }, new[] { 1.5f, -2.6f } }) Bar("house", V(x + leg[0] * spread, leg[1] < 0 ? low : foot, z + leg[1] * spread), V(x, top, z), .7f, 6, .5f); Bar("house", V(x, top - 1, z), V(x, tip, z), .5f, 6, .2f); Yard(x, top - 3, z, 3.4f); Yard(x, top, z, 2.95f); Prism("house", Oval(x, z, 2.6f, 2.6f, 8, 2), top - .4f, top, "steel"); Rail(Oval(x, z, 2.5f, 2.5f, 8, 2), top);
            Func<float, float, Vector3> leg_ = (side, k) => Vector3.Lerp(V(x + side * 1.5f * spread, low, z - 2.6f * spread), V(x, top, z), k); for (int i = 0; i < 3; i++) { float k = .12f + .24f * i; Wire("house", leg_(-1, k), leg_(1, k), .16f); Wire("house", leg_(-1, k), leg_(1, k + .24f), .12f); Wire("house", leg_(1, k), leg_(-1, k + .24f), .12f); }
        }
        void Director(float x, float z, float y, float foot, float size = 1)
        {
            float a = y + foot, b = a + 1.5f * size, r = 2.3f * size; Bar("house", V(x, y, z), V(x, a, z), 2.4f * size, 12); Prism("house", Oval(x, z, 3.2f * size, 2.3f * size, 16, 4), a, b, null, true, .93f); Bar("house", V(x - r, a + .85f * size, z), V(x + r, a + .85f * size, z), .5f * size, 8); Ends(x, a + .85f * size, z, r, .36f * size);
            foreach (int s in new[] { -1, 1 }) Face("dark", Vector3.forward, V(x + s * .9f * size - .3f, a + .7f * size, z + 1.17f * size), V(x + s * .9f * size + .3f, a + .7f * size, z + 1.17f * size), V(x + s * .9f * size + .3f, a + 1.1f * size, z + 1.17f * size), V(x + s * .9f * size - .3f, a + 1.1f * size, z + 1.17f * size)); Bar("steel", V(x, b, z - .5f * size), V(x, b + .15f, z - .5f * size), .8f * size, 10);
            if (d.sty == "us" && d.radar > 0) { Bar("steel", V(x, b, z), V(x, b + .5f, z), .3f, 6); foreach (int s in new[] { 0, 1 }) { float h = b + .45f + .75f * s; for (int i = 0; i < 4; i++) { float p = (-60 + 30 * i) * Mathf.Deg2Rad, q = p + 30 * Mathf.Deg2Rad; Vector3 e = V(0, h + .36f * Mathf.Sin(p), z + .4f - .36f * Mathf.Cos(p)), g = V(0, h + .36f * Mathf.Sin(q), z + .4f - .36f * Mathf.Cos(q)), half_ = V(1.2f, 0, 0); foreach (int t in new[] { -1, 1 }) Face("steel", V(0, 0, t), V(x, 0, 0) + e - half_, V(x, 0, 0) + e + half_, V(x, 0, 0) + g + half_, V(x, 0, 0) + g - half_); } } }      // two troughs over each other
        }
        // ---- without an island, as on Ryujo, Zuiho and Hosho: a glazed bridge under the front of the flight deck, platforms at the deck's edge from where the flying is directed, and radio masts that fold down outwards
        void Flush()
        {
            float y1 = fd - 1; bool closed = d.bow == "closed";
            if (!closed)
            {
                float y0 = Mathf.Max(floor, y1 - 3.1f), z = Mathf.Min(nose + 1, mid + half - 8), w = Mathf.Min(f.Half(nose, f.top) * 2 + 5, body * .84f), l = 11, a = y0 + (y1 - y0) * .34f, b = y0 + (y1 - y0) * .8f; Vector2[] o = Oval(0, z, w, l, 32, 3.2f);
                Prism("house", o, y0, a, null, false); Prism("dark", Oval(0, z, w * .985f, l * .97f, 32, 3.2f), a, b, null, false); Panes(o, a, b); Prism("house", o, b, y1, null, false); Vector2[] walk = Oval(0, z + .4f, w * 1.07f, l * 1.16f, 32, 3.2f); Prism("house", walk, y0 - .3f, y0, "steel"); Rail(Oval(0, z + .4f, w * 1.055f, l * 1.14f, 32, 3.2f), y0);
                if (y0 - floor > 2) { Vector2[] under = Oval(0, z - .8f, w * .84f, l * .8f, 32, 3.2f); Prism("house", under, floor, y0 - .3f, null, false); Openings(under, floor, Mathf.Min(1.9f, y0 - floor - .8f), false); Gussets(under, y0 - .3f, w * .1f); }
                foreach (int s in new[] { -1, 1 }) Light(s * w * .5f, z - l * .3f, y0, V(s, .1f, .6f));
            }
            // starboard: a glazed room under an open platform, with the director and a searchlight; longer where the bow is closed and the bridge moves in here
            float at = Clear(1, Ix, closed ? 9.5f : 7), len = closed ? 17 : 11.5f, e = Rim(1, at, closed ? 9.2f : 6.3f), x = e + 1.75f; Vector2[] room = Oval(x, at, 3.5f, len, 24, 5), top = Oval(x + .15f, at, 4.2f, len * 1.08f, 24, 5); float low = fd - 4, deck = fd - 1.15f;
            Prism("house", room, low, low + 1.05f); Prism("dark", Oval(x, at, 3.4f, len * .985f, 24, 5), low + 1.05f, low + 2.1f, null, false); Panes(room, low + 1.05f, low + 2.1f); Prism("house", room, low + 2.1f, deck - .2f, null, false); Prism("house", top, deck - .2f, deck, "steel"); Parapet(top, deck, 1.05f); Props(1, e, at, len, low);
            Director(x + .1f, at + len * .3f, deck, .9f, .8f); Light(x + .5f, at - len * .36f, deck, V(1, .15f, -.2f)); Posts(Oval(x + .9f, at - len * .03f, 1.6f, len * .24f, 8, 5), deck); foreach (float q in new[] { -.16f, .12f }) Wire("steel", V(x + 1.6f, deck, at + len * q), V(x + 1.6f, deck + 4.2f, at + len * q), .09f); busy.Add(V(1, len / 2 + .6f, at));
            // port: a lookout's platform
            at = Clear(-1, Ix + 8, 4); e = Rim(-1, at, 3.5f); x = -(e + 1.3f); top = Oval(x, at, 2.6f, 6.5f, 20, 5); Prism("house", top, deck - .3f, deck, "steel"); Parapet(top, deck, 1.05f); Props(-1, e, at, 6.5f, deck - .3f); Light(x, at - 1.9f, deck, V(-1, .15f, -.2f)); Posts(Oval(x - .2f, at + 1.2f, 1.2f, 2.6f, 8, 5), deck); busy.Add(V(-1, 3.6f, at));
            // the masts: a lattice of two chords, hinged at the deck's edge and lowered for flying
            foreach (int s in new[] { -1, 1 }) foreach (float share in new[] { .52f, -.5f })
                {
                    float z = Clear(s, mid + half * share, 1.2f), h = Rim(s, z, 1); Vector3 foot = V(s * (h - .6f), fd - 1.5f, z), way = V(s, .13f, 0).normalized, wide_ = V(0, 0, .55f); const float Long = 15; Box("steel", Mathf.Min(s * (h - .6f), s * (h + .6f)), Mathf.Max(s * (h - .6f), s * (h + .6f)), fd - 2, fd - 1, z - .9f, z + .9f);
                    Func<float, int, Vector3> p = (k, t) => foot + way * Long * k + wide_ * t * (1 - .75f * k); foreach (int t in new[] { -1, 1 }) Wire("steel", p(0, t), p(1, t), .16f); for (int i = 0; i < 9; i++) { int t = i % 2 > 0 ? 1 : -1; Wire("steel", p(i / 9f, t), p((i + 1) / 9f, -t), .08f); } Wire("steel", p(.72f, 0) - V(0, 0, 1.6f), p(.72f, 0) + V(0, 0, 1.6f), .12f); Wire("steel", V(foot.x, fd - 4, z), p(.3f, 0), .12f); busy.Add(V(s, 1.1f, z));
                }
        }
        // how far the flight deck reaches to one side, at its widest between z - l and z + l
        float Rim(int s, float z, float l)
        {
            float far = 0; for (int i = 0; i < m.flat.Length; i++) { Vector3 a = m.flat[i], b = m.flat[(i + 1) % m.flat.Length]; if (Mathf.Abs(a.z - z) <= l) far = Mathf.Max(far, a.x * s); foreach (float q in new[] { z - l, z + l }) if (a.z > q != b.z > q) far = Mathf.Max(far, (a.x + (b.x - a.x) * (q - a.z) / (b.z - a.z)) * s); } return far;
        }
        // like Free, on a side of its own choice
        float Clear(int s, float z, float long_) { for (int i = 0; i < 120; i++) { float p = z + (i % 2 > 0 ? -1 : 1) * ((i + 1) / 2) * 1.5f; if (m.lifts.All(q => q.x * s < wide * .8f || Mathf.Abs(q.z - p) > long_ + F(d.lsz) / 2 + .3f) && busy.All(q => q.x != s || Mathf.Abs(q.z - p) > long_ + q.y)) return p; } return z; }
        // a wall breast high round a platform
        void Parapet(Vector2[] o, float y, float high)
        {
            Vector2 c = Vector2.zero; foreach (Vector2 p in o) c += p / o.Length; Func<Vector2, Vector2> inner = p => p - (p - c).normalized * .08f;      // both faces in one place would share their shading and turn black
            for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length], g = new Vector2(b.y - a.y, a.x - b.x), p = inner(a), q = inner(b); if (Area(o) < 0) g = -g; var way = V(g.x, 0, g.y); Face("house", way, V(a.x, y, a.y), V(b.x, y, b.y), V(b.x, y + high, b.y), V(a.x, y + high, a.y)); Face("house", -way, V(p.x, y, p.y), V(q.x, y, q.y), V(q.x, y + high, q.y), V(p.x, y + high, p.y)); Face("house", Vector3.up, V(a.x, y + high, a.y), V(b.x, y + high, b.y), V(q.x, y + high, q.y), V(p.x, y + high, p.y)); }
        }
        // struts from a platform at the deck's edge down to the ship
        void Props(int s, float edge, float z, float l, float y) { for (int i = -1; i < 2; i++) Bar("house", V(s * (edge + 2.4f), y + .1f, z + i * l * .36f), V(s * Mathf.Min(edge - 1, body / 2 - 1.2f), y - 2.6f, z + i * l * .36f), .3f, 6); }
        // ---- small things on an island: all thin, seen from near by
        class Spot { public Vector3 at, way; }
        /// <summary>Places along an outline, step apart, each with the way it faces.</summary>
        List<Spot> Walk(Vector2[] o, float y, float step)
        {
            float all = 0, gone = 0; for (int i = 0; i < o.Length; i++) all += (o[(i + 1) % o.Length] - o[i]).magnitude; int n = Mathf.Max(3, (int)(all / step + .5f)); float next = all / n / 2; bool turn = Area(o) < 0; var s = new List<Spot>();
            for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], e = o[(i + 1) % o.Length] - a; float k = e.magnitude; if (k < 1e-4f) continue; var g = new Vector2(e.y, -e.x) / k; if (turn) g = -g; while (next <= gone + k && s.Count < n) { Vector2 p = a + e * ((next - gone) / k); s.Add(new Spot { at = V(p.x, y, p.y), way = V(g.x, 0, g.y) }); next += all / n; } gone += k; } return s;
        }
        Spot Aft(Vector2[] o) { return Walk(o, 0, .5f).OrderBy(s => s.at.z + Mathf.Abs(s.way.x)).First(); }
        // a flat plate on a wall, off in front of it
        void Plate(string skin, Spot s, float y, float w, float h, float off) { Vector3 c = s.at + s.way * off, u = Vector3.Cross(Vector3.up, s.way) * w / 2; c.y = y; Vector3 v = Vector3.up * h / 2; Face(skin, s.way, c - u - v, c + u - v, c + u + v, c - u + v); }
        void Port(Spot s, float y, float r) { Vector3 c = s.at + s.way * .04f, u = Vector3.Cross(Vector3.up, s.way); c.y = y; Face("dark", s.way, Enumerable.Range(0, 8).Select(i => c + u * r * Mathf.Cos(i * Mathf.PI / 4) + Vector3.up * r * Mathf.Sin(i * Mathf.PI / 4)).ToArray()); }
        void Ports(Vector2[] o, float y, float step) { foreach (Spot s in Walk(o, y, step)) Port(s, y, .2f); }
        /// <summary>Portholes eye high over the floor y, a steel door at every sixth place, and life rafts on the side away from the deck.</summary>
        void Openings(Vector2[] o, float y, float eye, bool rafts = true)
        {
            int i = 0; foreach (Spot s in Walk(o, y, 1.7f)) { int k = i++ % 6; if (k == 2) { Plate("dark", s, y + 1.05f, .98f, 2, .03f); Plate("house", s, y + 1.05f, .8f, 1.82f, .06f); } else if (rafts && k == 4 && s.way.x * Way > .7f) { Raft(s, y + .75f); Raft(s, y + 2.05f); } else Port(s, y + eye, .2f); }
        }
        // an oval float with a net in it, hung on a wall
        void Raft(Spot s, float y)
        {
            Vector3 c = s.at, u = Vector3.Cross(Vector3.up, s.way); c.y = y; Func<int, float, float, Vector3> at = (i, k, off) => c + s.way * off + u * (Mathf.Cos(i * Mathf.PI / 5) * 1.15f * k) + Vector3.up * (Mathf.Sin(i * Mathf.PI / 5) * .6f * k);
            for (int i = 0; i < 10; i++) { Vector3 e = (at(i, 1, 0) + at(i + 1, 1, 0)) / 2 - c; Face("house", e, at(i, 1, .02f), at(i + 1, 1, .02f), at(i + 1, 1, .26f), at(i, 1, .26f)); Face("house", -e, at(i, .76f, .02f), at(i + 1, .76f, .02f), at(i + 1, .76f, .26f), at(i, .76f, .26f)); Face("house", s.way, at(i, 1, .26f), at(i + 1, 1, .26f), at(i + 1, .76f, .26f), at(i, .76f, .26f)); } Face("steel", s.way, Enumerable.Range(0, 10).Select(i => at(i, .78f, .08f)).ToArray());
        }
        // posts between the panes of a row of windows
        void Panes(Vector2[] o, float y0, float y1) { foreach (Spot s in Walk(o, y0, 1)) Plate("house", s, (y0 + y1) / 2, .2f, y1 - y0, .01f); }
        // three-sided, without ends
        void Wire(string skin, Vector3 a, Vector3 b, float thick)
        {
            Vector3 w = (b - a).normalized, s = Vector3.Cross(w, Mathf.Abs(w.y) < .8f ? Vector3.up : Vector3.right).normalized * thick / 2, u = Vector3.Cross(w, s); Func<int, Vector3> e = i => s * Mathf.Cos(i * 2 * Mathf.PI / 3) + u * Mathf.Sin(i * 2 * Mathf.PI / 3); for (int i = 0; i < 3; i++) Face(skin, e(i) + e(i + 1), a + e(i), a + e(i + 1), b + e(i + 1), b + e(i));
        }
        void Rail(Vector2[] o, float y) { List<Spot> s = Walk(o, y, 1.8f); for (int i = 0; i < s.Count; i++) { Vector3 a = s[i].at, b = s[(i + 1) % s.Count].at; Wire("steel", a, a + Vector3.up * 1.05f, .07f); foreach (float h in new[] { .55f, 1.05f }) Wire("steel", a + Vector3.up * h, b + Vector3.up * h, .05f); } }
        void Ladder(Spot s, float y0, float y1)
        {
            Vector3 c = s.at + s.way * .18f, u = Vector3.Cross(Vector3.up, s.way) * .25f; foreach (int k in new[] { -1, 1 }) Wire("steel", V(c.x, y0, c.z) + u * k, V(c.x, y1, c.z) + u * k, .07f); for (float h = y0 + .35f; h < y1; h += .35f) Wire("steel", V(c.x, h, c.z) - u, V(c.x, h, c.z) + u, .05f);
        }
        // triangular plates under a platform that stands out by far
        void Gussets(Vector2[] o, float y, float far) { foreach (Spot s in Walk(o, y, 2.2f)) { Vector3 u = Vector3.Cross(Vector3.up, s.way); foreach (int k in new[] { -1, 1 }) Face("house", u * k, s.at, s.at + s.way * far, s.at - Vector3.up * .9f); } }
        // a searchlight on its pedestal
        void Light(float x, float z, float y, Vector3 way) { way = way.normalized; Vector3 c = V(x, y + 1.35f, z); Bar("steel", V(x, y, z), V(x, y + .9f, z), .4f, 8); Bar("house", c - way * .4f, c + way * .45f, 1.15f, 12); Bar("line", c + way * .45f, c + way * .48f, .95f, 12); }
        // signal lines from a yard down to the signal deck
        void Halyards(float x, float y, float z, float low, float back) { for (int i = -1; i < 2; i++) Wire("steel", V(x + i * .45f, y, z), V(x + i * .25f, low, z + back), .035f); }
        // the glass at both ends of a range finder
        void Ends(float x, float y, float z, float half, float r) { foreach (int s in new[] { -1, 1 }) Face("dark", Vector3.forward, V(x + s * (half - .35f) - r / 2, y - r / 2, z + r * .8f), V(x + s * (half - .35f) + r / 2, y - r / 2, z + r * .8f), V(x + s * (half - .35f) + r / 2, y + r / 2, z + r * .8f), V(x + s * (half - .35f) - r / 2, y + r / 2, z + r * .8f)); }
        // men's range glasses on posts along a parapet
        void Posts(Vector2[] o, float y) { foreach (Spot s in Walk(o, y, 2)) { Bar("steel", s.at, s.at + Vector3.up * 1.2f, .22f, 6); Bar("dark", s.at + Vector3.up * 1.3f - s.way * .3f, s.at + Vector3.up * 1.3f + s.way * .3f, .32f, 6); } }
        // a director under a round hood
        void Hood(float x, float z, float y, float r)
        {
            Bar("house", V(x, y, z), V(x, y + r * .8f, z), r * 1.3f, 12); float c = y + r * 1.5f; if (d.sty == "de") { Bar("house", V(x - r * 1.55f, c, z), V(x + r * 1.55f, c, z), r * .34f, 8); Ends(x, c, z, r * 1.55f, r * .24f); } for (int i = 0; i < 5; i++) { float a = (-60 + 30 * i) * Mathf.Deg2Rad, b = a + 30 * Mathf.Deg2Rad; Slant("house", Oval(x, z, 2 * r * Mathf.Cos(a), 2 * r * Mathf.Cos(a), 14, 2), c + r * Mathf.Sin(a), Oval(x, z, Mathf.Max(.02f, 2 * r * Mathf.Cos(b)), Mathf.Max(.02f, 2 * r * Mathf.Cos(b)), 14, 2), c + r * Mathf.Sin(b), false); }
        }
        // the skin between two outlines at two heights, with or without the upper one filled
        void Slant(string skin, Vector2[] a, float y0, Vector2[] b, float y1, bool roof, string top = null)
        {
            int n = a.Length; Vector2 c = Vector2.zero, e = Vector2.zero; for (int i = 0; i < n; i++) { c += a[i] / n; e += b[i] / n; }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; Vector2 o = (a[i] + a[j]) / 2 - c, u = (b[i] + b[j]) / 2 - e; var way = V(o.x + u.x, 0, o.y + u.y); Vector3 p = V(a[i].x, y0, a[i].y), q = V(a[j].x, y0, a[j].y), s = V(b[j].x, y1, b[j].y), t = V(b[i].x, y1, b[i].y); Face(skin, way, p, q, s); Face(skin, way, p, s, t); if (roof) Face(top ?? skin, Vector3.up, V(e.x, y1, e.y), t, s);
            }
        }
        /// <summary>A funnel in the country's style on a place l long: from foot up; y: the flight deck. One that stands by itself begins on the deck and is taller, for its length.</summary>
        void Funnel(float x, float z, float w, float l, float foot, float y)
        {
            bool apart = d.fun == "apart"; float high = y + (apart ? 16.5f : 14.4f), lean = 0, rake = 0, wide = .82f, power = 3.4f, grow = 1, cap = 1.05f, band = 1.4f;
            if (d.sty == "uk") { wide = .8f; power = 2; if (!apart) high += 2.6f; cap = 1.18f; band = .9f; } else if (d.sty == "jp") { lean = (high - foot) * .488f; wide = .72f; power = 2.6f; cap = 1.04f; band = 2.2f; }      // .488: 26 degrees, as on Taiho
            else if (d.sty == "de") { wide = .84f; power = 2.6f; high -= 1.6f; rake = -.6f; } else if (d.sty == "fr") { wide = .8f; power = 4; grow = .62f; } else if (d.sty == "ru") { wide = .58f; power = 2; rake = -(high - foot) * .2f; cap = 1.08f; band = 1.7f; } else if (d.sty == "it") { wide = .9f; power = 2; high += .4f; cap = 1.02f; band = 2.6f; }
            float u = high - band, t = (u - foot) / (high - foot); Func<float, float, Vector2[]> at = (k, size) => { float g = Mathf.Lerp(1, grow, k); return Oval(x + Way * lean * k, z + rake * k, w * wide * size * (grow < 1 ? Mathf.Lerp(1.05f, .92f, k) : 1), l * size * g, 24, power); };
            Slant("house", at(0, 1), foot, at(t, 1), u, false); Prism("band", at(t, cap), u - .05f, u, "band"); Slant("band", at(t, cap), u, at(1, cap), high, true, "band"); Prism("dark", at(1, .8f), high, high + .1f, null, false);
            if (d.sty == "de") { float b = z + rake; Slant("band", Oval(x, b, w * wide * 1.05f, l * 1.05f, 24, power), high, Oval(x, b - 1.1f, w * wide * 1.05f, l * .98f, 24, power), high + 1.5f, false); Slant("band", Oval(x, b - 1.1f, w * wide * 1.05f, l * .98f, 24, power), high + 1.5f, Oval(x, b - 2.7f, w * wide * .95f, l * .7f, 24, power), high + 2.4f, true, "dark"); }      // the cap bends the smoke aft
            if (d.sty == "it") foreach (float h in new[] { .35f, .62f }) Prism("house", at(h, 1.07f), Mathf.Lerp(foot, high, h), Mathf.Lerp(foot, high, h) + .25f, "steel");
            // steam pipes with a whistle, a ladder, hoops, a walk below the cap, and a grating over the smoke
            Func<float, float, float, Vector3> skin_ = (k, side, e) => V(x + Way * lean * k + side * w * wide * .18f, Mathf.Lerp(foot, high, k), z + rake * k + e * (l * .5f * Mathf.Lerp(1, grow, k) + .16f)); foreach (int s in new[] { -1, 1 }) Bar("steel", skin_(.01f, s, 1), skin_(.985f, s, 1), .24f, 6); Bar("steel", skin_(.8f, 0, 1), skin_(.8f, 0, 1) + V(0, .9f, .35f), .4f, 8);
            for (float h = .03f; h < .97f; h += .4f / (high - foot)) Wire("steel", skin_(h, -.5f, -1), skin_(h, .5f, -1), .06f); foreach (float s in new[] { -.5f, .5f }) Wire("steel", skin_(.02f, s, -1), skin_(.98f, s, -1), .07f);
            if (d.sty != "it") foreach (float h in new[] { .25f, .5f }) Prism("house", at(h, 1.015f), Mathf.Lerp(foot, high, h), Mathf.Lerp(foot, high, h) + .12f); float walk = t - .14f, wy = Mathf.Lerp(foot, high, walk); Vector2[] ring = at(walk, 1.12f); Prism("steel", ring, wy, wy + .12f); Rail(ring, wy + .12f); if (d.sty == "it") foreach (float h in new[] { .35f, .62f }) Rail(at(h, 1.06f), Mathf.Lerp(foot, high, h) + .25f);
            if (d.sty != "de") { float gx = x + Way * lean, gz = z + rake, gw = w * wide * .36f * (grow < 1 ? .92f : 1), gl = l * grow * .36f; for (float e = -gl; e <= gl; e += .8f) Wire("steel", V(gx - gw, high + .16f, gz + e), V(gx + gw, high + .16f, gz + e), .12f); Wire("steel", V(gx, high + .2f, gz - gl), V(gx, high + .2f, gz + gl), .16f); }
        }
        // below a French island: a chamber with slots on the ship's side, that carries the part of the island outside the deck
        void Chamber(float x, float z, float w, float l)
        {
            float top = fd - 1.02f, low = Mathf.Max(f.T + 2.5f, fd - 9), inner = Mathf.Min(F(d.bwl) * .485f - .5f, Mathf.Abs(Edge) - 2), far = Mathf.Abs(x) + w * .5f; Func<float, float, Vector2[]> o = (k, e) => new[] { new Vector2(Way * (inner - 1), z - l / 2 * e), new Vector2(Way * Mathf.Lerp(inner + .3f, far, k), z - l / 2 * e), new Vector2(Way * Mathf.Lerp(inner + .3f, far, k), z + l / 2 * e), new Vector2(Way * (inner - 1), z + l / 2 * e) };
            float mid_ = Mathf.Lerp(low, top, .45f); Slant("house", o(0, .7f), low, o(1, 1), mid_, false); Slant("house", o(1, 1), mid_, o(1, 1), top, true, "steel"); float rim = Mathf.Abs(Edge); Box("house", Mathf.Min(Way * rim, Way * far), Mathf.Max(Way * rim, Way * far), top, fd + .05f, z - l * .51f, z + l * .51f, "steel", false);
            for (int i = 0; i < 3; i++) { float h = Mathf.Lerp(mid_, top, .15f + .28f * i), g = (top - mid_) * .14f, e = Way * (far + .03f); Face("dark", V(Way, 0, 0), V(e, h, z - l * .44f), V(e, h, z + l * .44f), V(e, h + g, z + l * .44f), V(e, h + g, z - l * .44f)); } busy.Add(V(Way, l / 2 + 1, z));
        }
        // the place nearest to z where something half so long stands clear of the lifts on the island's side
        float Free(float z, float half)
        {
            for (int i = 0; i < 80; i++) { float p = z + (i % 2 > 0 ? -1 : 1) * ((i + 1) / 2) * 2; if (m.lifts.All(q => q.x * Way < wide * .8f || Mathf.Abs(q.z - p) > half + F(d.lsz) / 2 + .3f) && busy.All(q => Mathf.Abs(q.z - p) > half + q.y)) return p; } return z;
        }
        // funnels at the deck's edge: American ones are upright pipes on brackets outside it, Japanese ones bend down to the sea, the others point outwards
        void SideFunnels()
        {
            float at = F(d.lwl); string style = d.sty; if (style == "us")
            {
                float shift = Free(-at * .098f, at * .048f + 1.2f) + at * .098f;
                for (int i = 0; i < 4; i++) { float z = shift - at * (.05f + .032f * i), x = Edge + Way * 2.1f; Bar("house", V(Edge - Way * 1.5f, fd - 4.2f, z), V(x, fd - 2.6f, z), 1.9f, 12); Bar("house", V(x, fd - 3.2f, z), V(x, fd + 4.2f, z), 1.9f, 14); Bar("band", V(x, fd + 4.2f, z), V(x, fd + 5, z), 2, 14); Bar("dark", V(x, fd + 5, z), V(x, fd + 5.06f, z), 1.6f, 14); Bar("house", V(Edge - Way * .5f, fd - .7f, z), V(x, fd + .2f, z), .35f, 6); } busy.Add(V(Way, at * .048f + 2.5f, shift - at * .098f)); return;
            }
            foreach (float a in new[] { -.055f, -.125f })
            {
                float z = Free(a * at, 3.4f); if (style == "jp") { Vector3 p = V(Edge - Way * 2, fd - 3.2f, z), q = V(Edge + Way * 2.2f, fd - 3.6f, z - .6f), e = V(Edge + Way * 4.2f, fd - 5.4f, z - 1.4f), g = V(Edge + Way * 5, fd - 8, z - 2); Bar("house", p, q, 4.2f, 16); Bar("house", q, e, 4.2f, 16, 4); Bar("band", e, g, 4, 16, 3.7f); Bar("dark", g, g + (g - e).normalized * .1f, 3.2f, 16); Bar("house", V(Edge - Way * 1, fd - 6.5f, z - 1.2f), e, .5f, 6); }
                else { Vector3 p = V(Edge - Way, fd - 3.5f, z), q = V(Edge + Way * 3.2f, fd - 1.6f, z); Bar("house", p, q, 3.4f, 14); Bar("dark", q, q + (q - p).normalized * .25f, 2.9f, 14); } busy.Add(V(Way, 3.2f, z - (style == "jp" ? 1 : 0)));
            }
        }
        // a radar's net: a frame with bars
        void Net(float x, float y, float z, float w, float h, float foot)
        {
            Bar("house", V(x, foot, z), V(x, y, z), .4f); int r = Mathf.Max(3, (int)(h / .5f)), c = Mathf.Max(4, (int)(w / .6f)); for (int i = 0; i <= r; i++) { float e = y - h / 2 + h * i / r; Wire("steel", V(x - w / 2, e, z + .3f), V(x + w / 2, e, z + .3f), i % r == 0 ? .16f : .07f); } for (int i = 0; i <= c; i++) { float e = x - w / 2 + w * i / c; Wire("steel", V(e, y - h / 2, z + .3f), V(e, y + h / 2, z + .3f), i % c == 0 ? .16f : .07f); }
            foreach (int s in new[] { -1, 1 }) { Bar("steel", V(x, y, z), V(x + s * w * .3f, y + h * .3f, z + .3f), .14f, 4); Bar("steel", V(x, y, z), V(x + s * w * .3f, y - h * .3f, z + .3f), .14f, 4); }
        }

        // ---- guns: places for the gun parts, and what carries them
        void Guns()
        {
            int edged = d.h1 + (d.h2p == "isl" ? 0 : d.h2), bat = r.bat, n = edged + bat; float hi = d.ang > 0 ? body * .5f + 4 : wide; int forties = Mathf.CeilToInt(d.mb / 4f), twenties = d.lb, each = Mathf.Max(1, (n + 1) / 2);
            for (int i = 0; i < n; i++)
            {
                bool heavy = i < edged; int s = i % 2 == 1 ? 1 : -1; float z = half * (.9f - 1.8f * (i / 2 + .5f) / each), edge = s < 0 && d.ang > 0 && Mathf.Abs(z) < half * .55f ? wide + 4 : hi; z += mid;
                float w = heavy ? 6.4f : 4.6f, l = heavy ? 9 : 13, drop = heavy ? 3.2f : 2.2f, x = s * (edge + w / 2 - .8f), off = F(d.lsz) / 2 + l / 2 + .5f; foreach (Vector3 q in m.lifts) if (Mathf.Abs(q.x) > wide * .8f && Mathf.Sign(q.x) == s && Mathf.Abs(q.z - z) < off) z = q.z + (z < q.z ? -off : off); foreach (Vector3 q in busy) if (q.x == s && Mathf.Abs(q.z - z) < q.y + l / 2) z = q.z + (z < q.z ? -1 : 1) * (q.y + l / 2); Tub(x, fd - drop, z, w, l, s, edge);
                if (heavy) { m.guns.Add(new GunPlace { kind = i < d.h1 ? "single" : "twin", barrels = i < d.h1 ? 1 : 2, at = V(x + s * .4f, fd - drop, z), way = s * 90 }); continue; }
                int k = i - edged, four = forties / bat + (k < forties % bat ? 1 : 0), two = twenties / bat + (k < twenties % bat ? 1 : 0); if (four > 0) m.guns.Add(new GunPlace { kind = "forty", barrels = 4, count = four, at = V(x, fd - drop, z + 3.2f), way = s * 90 }); if (two > 0) m.guns.Add(new GunPlace { kind = "twenty", barrels = 1, count = two, at = V(x, fd - drop, z - 3.2f), way = s * 90 });
            }
            float q0 = d.bc > 0 ? F(r.ring) / 6 : 0; if (d.side != "none" && d.h2p == "isl") for (int i = 0; i < d.h2; i++) { int way = i % 2 == 1 ? -1 : 1; m.guns.Add(new GunPlace { kind = "twin", barrels = 2, at = V(Edge - Way * 3.6f, fd + (i / 2 == 0 ? 2.2f : 0), Ix + way * (Il / 2 + 5 + i / 2 * 9 + (d.bi > 0 ? 26 * q0 : 0))), way = way > 0 ? 0 : 180 }); if (i / 2 == 0) Prism("house", Oval(Edge - Way * 3.6f, m.guns[m.guns.Count - 1].at.z, 5, 5, 16, 2), fd, fd + 2.2f, "steel", false); }
            if (d.bc <= 0) return; float pitch = 6 + 3 * F(r.ring), fore = Mathf.Max(f.T + 2, Mathf.Min(f.top + 1.7f, fd - 3));
            for (int i = 0; i < d.bo; i++) { float foot = fore + (d.bo - 1 - i) * 2.6f * q0, z = half + mid + pitch * (i + .5f); Prism("house", Oval(0, z, F(r.ring), F(r.ring), 20, 2), f.top - 1, foot, "steel", false); m.guns.Add(new GunPlace { kind = "big", barrels = d.bt, at = V(0, foot, z) }); }
            for (int i = 0; i < d.bi; i++) { int way = i % 2 == 1 ? -1 : 1, k = i / 2; float foot = fd + (k > 0 ? 0 : 3.5f * q0), x = Edge - Way * (F(r.ring) * .6f + 1), z = Ix + way * (Il / 2 + 8 * q0 + k * 14 * q0); Prism("house", Oval(x, z, F(r.ring), F(r.ring), 20, 2), fd - .5f, foot + .05f, "steel", false); m.guns.Add(new GunPlace { kind = "big", barrels = d.bt, at = V(x, foot, z), way = way > 0 ? 0 : 180 }); }
            for (int i = 0; i < d.bs; i++) { int s = i % 2 == 1 ? 1 : -1; float z = -f.L / 2 * .35f - i / 2 * 11 * q0, y = Mathf.Max(f.T + 1, f.top - 1); m.guns.Add(new GunPlace { kind = "big", barrels = 1, at = V(s * f.Half(z, y), y, z), way = s * 90 }); }
        }
        // ahead, to its right and up of a gun that looks its own way
        void Gun(GunPlace g)
        {
            float w = g.way * Mathf.Deg2Rad, s = Mathf.Sin(w), c = Mathf.Cos(w), q = F(d.hc) / 127; Func<float, float, float, Vector3> p = (a, b, up) => V(g.at.x + s * a + c * b, g.at.y + up, g.at.z + c * a - s * b);
            Action<string, float, float, float, float, float, float> box = (skin, a0, a1, b0, b1, y0, y1) => Prism(skin, new[] { p(a0, b0, 0), p(a0, b1, 0), p(a1, b1, 0), p(a1, b0, 0) }.Select(v => new Vector2(v.x, v.z)).ToArray(), g.at.y + y0, g.at.y + y1);
            Action<float, float, float> post = (r, y0, y1) => Prism("house", Oval(g.at.x, g.at.z, r * 2, r * 2, 14, 2), g.at.y + y0, g.at.y + y1);
            if (g.kind == "twin") { post(2 * q, 0, .4f); box("house", -2.4f * q, 2.3f * q, -2.1f * q, 2.1f * q, .3f, 3 * q); foreach (float b in new[] { -.45f, .45f }) Bar("steel", p(2 * q, b * q, 1.9f * q), p(6 * q, b * q, 2.4f * q), .26f * q, 8); }
            else if (g.kind == "single") { post(.9f * q, 0, 1.2f * q); box("steel", -q, .9f * q, -q, q, 1.1f * q, 2 * q); Bar("steel", p(-q, 0, 1.7f * q), p(4.2f * q, 0, 2.3f * q), .3f * q, 8); }
            else if (g.kind == "big")
            {
                q = F(d.bc) / 203; float wide = new[] { 0, 2.1f, 3.1f, 4.1f }[g.barrels]; post(2.5f * q, 0, .5f * q); box("house", -5 * q, 3.6f * q, -wide * q, wide * q, .4f * q, 3.6f * q);
                for (int i = 0; i < g.barrels; i++) { float b = (i - (g.barrels - 1) / 2f) * (g.barrels == 2 ? 2 : 1.6f) * q; Bar("steel", p(3 * q, b, 2.3f * q), p(13.5f * q, b, 3 * q), .55f * q, 10, .36f * q); }
            }
            else
            {
                bool four = g.kind == "forty"; for (int i = 0; i < g.count; i++)
                {
                    float b = (i - (g.count - 1) / 2f) * (four ? 2.9f : 1.5f); if (!four) { Bar("house", p(0, b, 0), p(0, b, 1.1f), .3f, 4); Bar("steel", p(-.4f, b, 1.1f), p(1.3f, b, 1.5f), .1f, 4); continue; }
                    Bar("house", p(0, b, 0), p(0, b, .9f), 1.6f, 8); box("steel", -.7f, .5f, b - 1, b + 1, .9f, 1.5f); foreach (float e in new[] { -.7f, -.45f, .45f, .7f }) Bar("steel", p(.4f, b + e, 1.3f), p(2.6f, b + e, 1.9f), .1f, 4);
                }
            }
        }

        // a sponson: floor, a low wall round it, and a bracket down to the hull
        void Tub(float x, float y, float z, float w, float l, int s, float edge)
        {
            Vector2[] o = Oval(x, z, w, l, 14, 3.4f), i = Oval(x, z, w - .3f, l - .3f, 14, 3.4f); Prism("house", o, y - .3f, y, "steel"); for (int k = 0; k < o.Length; k++) { int j = (k + 1) % o.Length; Vector2 c = (o[k] + o[j]) / 2 - new Vector2(x, z); Face("house", V(c.x, 0, c.y), V(o[k].x, y, o[k].y), V(o[j].x, y, o[j].y), V(o[j].x, y + 1.1f, o[j].y), V(o[k].x, y + 1.1f, o[k].y)); Face("house", V(-c.x, 0, -c.y), V(i[k].x, y, i[k].y), V(i[j].x, y, i[j].y), V(i[j].x, y + 1.1f, i[j].y), V(i[k].x, y + 1.1f, i[k].y)); Face("house", Vector3.up, V(o[k].x, y + 1.1f, o[k].y), V(o[j].x, y + 1.1f, o[j].y), V(i[j].x, y + 1.1f, i[j].y), V(i[k].x, y + 1.1f, i[k].y)); }
            float inner = Mathf.Min(edge - 1, F(d.bwl) * .485f - .5f); foreach (float e in new[] { -.3f, .3f }) { Vector3 a = V(x + s * w * .2f, y - .3f, z + e * l), b = V(s * inner, y - .3f, z + e * l), c = V(s * inner, y - 3.2f, z + e * l); Vector3 t = V(0, 0, .12f); Face("house", t, a + t, b + t, c + t); Face("house", -t, a - t, b - t, c - t); Face("house", V(s, -1, 0), a + t, a - t, c - t, c + t); }
        }

        /// <summary>Metres across one propeller. Real ones of large ships: about 4.5 to 6.5.</summary>
        public static float Screw(ShipDesign d, ShipFigures r) { return Mathf.Clamp(1.15f * Mathf.Pow(F(d.shp) / d.shafts, .135f), 2.2f, F(r.T) * .62f); }

        void Stern()
        {
            float size = Screw(d, r); float[] xs = d.shafts == 1 ? new[] { 0f } : d.shafts == 2 ? new[] { -.2f, .2f } : d.shafts == 3 ? new[] { -.24f, 0, .24f } : new[] { -.31f, -.13f, .13f, .31f };
            foreach (float a in xs)
            {
                float x = a * f.B, z = -f.L * (Mathf.Abs(a) > .25f ? .385f : Mathf.Abs(a) < .01f ? .445f : .42f), y = size * .5f + .3f, root = z + f.L * .05f; while (root < 0 && f.Half(root, y) < Mathf.Abs(x) + .3f) root += 1; Vector3 p = V(x, y, z); m.screws.Add(p); Bar("steel", p, V(x, y + .25f, root + 2), .65f, 8); Bar("bronze", V(x, y, z - .7f), V(x, y, z + .5f), .95f, 10, 1.1f);
                // a bracket up and inwards to the hull
                float over = 0; while (over < f.T && f.Half(z + 1.5f, y + over) < Mathf.Abs(x) - over * .6f) over += .25f; if (over > .5f) Bar("steel", V(x, y, z + 1.4f), V(x - Mathf.Sign(x) * (over + .4f) * .6f, y + over + .4f, z + 1.4f), .4f, 6);
                int turn = a > 0 ? 1 : -1; for (int b = 0; b < 4; b++) Blade(p, b * 90 + 20, size / 2, turn);
            }
            // two rudders behind the inner screws, or one behind a single one
            foreach (float x in d.shafts == 1 || d.shafts == 3 ? new[] { 0f } : new[] { -.07f * f.B, .07f * f.B }) { float z = -f.L * .462f, low = .8f, high = low; while (high < f.T && f.Half(z, high) < Mathf.Abs(x) + .2f) high += .25f; high = Mathf.Max(high + .3f, low + 2); float c = F(r.T) * .5f; Prism("bottom", new[] { new Vector2(x - .1f, z - c * .6f), new Vector2(x + .1f, z - c * .6f), new Vector2(x + .45f, z + c * .15f), new Vector2(x + .15f, z + c * .4f), new Vector2(x - .15f, z + c * .4f), new Vector2(x - .45f, z + c * .15f) }, low, high); }
        }
        void Blade(Vector3 p, float angle, float R, int turn)
        {
            float[][] st = { new[] { .16f, .22f, 55 }, new[] { .45f, .42f, 38 }, new[] { .75f, .46f, 28 }, new[] { .95f, .26f, 23 }, new[] { 1, .08f, 22 } }; var a = new List<Vector3>(); var b = new List<Vector3>(); float t = angle * Mathf.Deg2Rad; Vector3 away = V(Mathf.Cos(t), Mathf.Sin(t), 0), across = V(-Mathf.Sin(t), Mathf.Cos(t), 0) * turn;
            foreach (float[] s in st) { float w = s[2] * Mathf.Deg2Rad; Vector3 e = across * Mathf.Cos(w) + V(0, 0, Mathf.Sin(w)), c = p + away * s[0] * R; a.Add(c - e * s[1] * R / 2); b.Add(c + e * s[1] * R / 2); }
            for (int i = 0; i + 1 < a.Count; i++) { Vector3 n = Vector3.Cross(b[i] - a[i], a[i + 1] - a[i]).normalized * .05f; foreach (int s in new[] { -1, 1 }) Face("bronze", n * s, a[i] + n * s, b[i] + n * s, b[i + 1] + n * s, a[i + 1] + n * s); }
        }

        // ---- convex collision pieces: the hull in lengths, the flight deck, the island
        void Solids()
        {
            const int N = 8; for (int i = 0; i < N; i++) { var p = new List<Vector3>(); float a = -1 + 2f * i / N, b = -1 + 2f * (i + 1) / N; foreach (float v in new[] { a, (a + b) / 2, b }) foreach (float h in new[] { 0, .12f * f.T, .45f * f.T, f.T, f.top }) foreach (int s in new[] { -1, 1 }) { Vector3 q = f.On(v, h, s); q.x = s * Mathf.Max(.05f, Mathf.Abs(q.x)); p.Add(q); } m.solids.Add(p.ToArray()); }
            // the deck's outline may be hollow (angled), so it is cut across into convex lengths
            Vector2[] o = Outline(); var cuts = o.Select(q => q.y).Distinct().OrderBy(q => q).ToList(); var rows = cuts.Select(z => { float x0 = 1e9f, x1 = -1e9f; for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; if ((a.y - z) * (b.y - z) > 0) continue; foreach (float x in Mathf.Abs(a.y - b.y) < 1e-4f ? new[] { a.x, b.x } : new[] { a.x + (b.x - a.x) * (z - a.y) / (b.y - a.y) }) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); } } return new Vector2(x0, x1); }).ToList();
            for (int i = 0; i + 1 < cuts.Count; i++) if (cuts[i + 1] - cuts[i] > .05f) m.solids.Add(new[] { fd - 1, fd }.SelectMany(y => new[] { V(rows[i].x, y, cuts[i]), V(rows[i].y, y, cuts[i]), V(rows[i + 1].x, y, cuts[i + 1]), V(rows[i + 1].y, y, cuts[i + 1]) }).ToArray());
            if (d.side != "none") m.solids.Add(new[] { fd, fd + 12 }.SelectMany(y => Oval(m.island.x, m.island.z, 6.4f, Il, 8, 5).Select(q => V(q.x, y, q.y))).ToArray());
            for (int i = 0; i < d.le; i++) { Vector3 c = m.lifts[d.lc + i]; float w = F(d.lsz) * .4f, l = F(d.lsz) / 2; m.solids.Add(new[] { -.8f, 0 }.SelectMany(y => new[] { c + V(-w, y, -l), c + V(w, y, -l), c + V(w, y, l), c + V(-w, y, l) }).ToArray()); }
        }

        /// <summary>A place in these axes as the part has it: x starboard, y ahead, z down.</summary>
        public static Vector3 Ready(Vector3 p) { return new Vector3(p.x, p.z, -p.y); }
    }
}
