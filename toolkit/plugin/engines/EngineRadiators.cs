// The radiators of liquid-cooled engines: a ring inside the cowling's mouth, a chin, one on each side, a flat front, or a pod that hangs below. Each has a rounded lip, a core that
// sits back inside with a picture of honeycomb, fins or mesh (radiator_tiles.py), and flaps where the air leaves. Ducts lie on the undeepened skin; Cowling() deepens all of it at the end.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A duct's place: angle, from x0 to x1, half its width, distance from the skin to its floor, distance of its far side from the axis, how far the flaps reach behind it.</summary>
    public struct Duct { public float a, x0, x1, half, gap, far, flap, wall; public bool sunk; }

    public partial class EngineBuilder
    {
        const float Tile = .12f, Wall = .010f;
        readonly MeshKit inside = new MeshKit(), comb = new MeshKit();      // radiator parts on the main picture and on the radials'

        bool Liquid(string way) { return d.liquid == 1 && d.cool == way; }
        bool Gills { get { return d.cover == 2 && (d.cool == "flaps" || (Liquid("ring") || Liquid("flat")) && d.radflap > 0); } }
        /// <summary>How far a flat radiator stands in front of the lip.</summary>
        float FlatNose { get { return Liquid("flat") && !bare ? .13f * k * d.radlong : 0; } }

        float Base(float x) { return bare ? head + .015f * k : Along(skin, x); }

        Duct Place(float a)
        {
            var q = new Duct { a = a }; float s = Mathf.Pow(d.radsize, .7f), w = Mathf.Pow(d.radwide, .6f), t = 1 / Mathf.Pow(d.radwide, .4f), high, length;
            bool pod = d.cool == "pod", side = d.cool == "sides";
            q.half = (pod ? .21f : side ? .18f : .27f) * k * s * w; high = (pod ? .30f : side ? .19f : .27f) * k * s * t; length = (pod ? .80f : side ? .95f : 1.05f) * k * d.radlong;
            q.half = Mathf.Min(q.half, (side ? .42f : .62f) * RC); q.sunk = d.cover == 2 && !pod; q.gap = pod ? .11f * k : q.sunk ? .008f : .030f * k; q.flap = pod ? .10f * k : .15f * k; q.wall = Wall;
            float first = bare ? -.36f * k : Lip + .05f * k, most = joint - .03f - q.flap;
            if (!bare) for (int i = 0; i < 19; i++) if (Along(skin, first) < RC * .90f) first += .03f * k;
            length = Mathf.Clamp(length, .45f * k, Mathf.Max(.45f * k, most - first)); q.x0 = Mathf.Lerp(first, Mathf.Max(first, most - length), d.radplace);
            if (turned) q.x0 = Mathf.Lerp(Mathf.Max(first + q.flap, joint - .04f - length), first + q.flap, d.radplace);      // on an engine that faces backwards the mouth is at the joint
            q.x1 = q.x0 + length;
            q.far = (bare ? head : RC) + q.gap + high; return q;
        }

        public List<Duct> Ducts()
        {
            var all = new List<Duct>(); if (d.liquid == 0) return all;
            if (d.cool == "chin" || d.cool == "pod") all.Add(Place(270)); else if (d.cool == "sides") { float a = Vee ? SideAngle : 12; all.Add(Place(a)); all.Add(Place(180 - a)); }
            return all;
        }

        /// <summary>Half the angle that a radiator below takes; exhausts and turbos stay out of it.</summary>
        float BelowAngle { get { if (!Liquid("chin") && !Liquid("pod")) return 0; Duct q = Place(270); return q.half / RC * Mathf.Rad2Deg; } }

        // a face turned so that it looks along "to"
        static void Quad(MeshKit m, string look, Vector3 to, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u0, float u1, float v0, float v1)
        {
            if (look == "paint") { Skin(m, to, 1, 0, 0, p0, p1, p2, p3); return; }
            var p = new[] { p0, p1, p2, p3 }; bool plain = Array.IndexOf(Bands, look) < 0;
            var t = plain ? new[] { MeshKit.Color(look, .3f, .3f), MeshKit.Color(look, .3f, .7f), MeshKit.Color(look, .7f, .7f), MeshKit.Color(look, .7f, .3f) }
                : new[] { new Vector2(u0, MeshKit.V(look, v0)), new Vector2(u0, MeshKit.V(look, v1)), new Vector2(u1, MeshKit.V(look, v1)), new Vector2(u1, MeshKit.V(look, v0)) };
            if (Vector3.Dot(Vector3.Cross(p2 - p0, p3 - p1), to) < 0) { Array.Reverse(p); Array.Reverse(t); }
            m.Face(p, t);
        }
        /// <summary>A painted face, its corners in rows (0, 1, 1, 0) and columns (0, 0, 1, 1) from i and j of a sheet of MeshKit.</summary>
        static void Skin(MeshKit m, Vector3 to, int sheet, int i, int j, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
        {
            var p = new[] { p0, p1, p2, p3 }; var t = new[] { new Vector2(i, j), new Vector2(i + 1, j), new Vector2(i + 1, j + 1), new Vector2(i, j + 1) };
            if (Vector3.Dot(Vector3.Cross(p2 - p0, p3 - p1), to) < 0) { Array.Reverse(p); Array.Reverse(t); }
            m.Paint(sheet, p, t);
        }
        static readonly string[] Bands = { "paint", "steel", "heat", "cast", "alu", "blade", "dark" };

        /// <summary>Rows of points that go round something, joined to a skin. outward: seen from outside, else from inside.</summary>
        static void Loops(MeshKit m, string look, List<Vector3[]> rows, bool outward, float u0, float v0, float v1, float round = .12f)
        {
            int n = rows[0].Length, sheet = look == "paint" ? m.Sheet() : 0;
            for (int i = 0; i < rows.Count - 1; i++)
            {
                Vector3 c = Vector3.zero; foreach (Vector3 p in rows[i]) c += p / (2 * n); foreach (Vector3 p in rows[i + 1]) c += p / (2 * n);
                for (int j = 0; j < n; j++)
                {
                    int l = (j + 1) % n; Vector3 a = rows[i][j], b = rows[i + 1][j], e = rows[i + 1][l], f = rows[i][l], to = (a + b + e + f) / 4 - c; to.z = 0;
                    if (sheet > 0) { Skin(m, outward ? to : -to, sheet, i, j, a, b, e, f); continue; }
                    Quad(m, look, outward ? to : -to, a, b, e, f, u0 + round * j / n, u0 + round * (j + 1) / n, v0 + (v1 - v0) * i / (rows.Count - 1), v0 + (v1 - v0) * (i + 1) / (rows.Count - 1));
                }
            }
        }

        /// <summary>A radiator core as tiles of the picture: least and most height at a place across, and where a point of it lies.</summary>
        void Core(float s0, float s1, Func<float, Vector2> span, Func<float, float, Vector3> at, Vector3 to, int kind)
        {
            float half = Tile / 2; kind = kind == 3 ? 0 : kind; Func<float, float> X = f => (897 + 126 * f) / 1024, Y = f => MeshKit.Row(641 + 128 * kind + 126 * f);
            // columns along the tiles, and narrow ones at both ends where the outline is steep
            var cuts = new List<float> { s0, s1 }; for (int i = Mathf.CeilToInt(s0 / half); i * half < s1; i++) cuts.Add(i * half);
            foreach (float f in new[] { .004f, .02f, .06f, .12f }) { cuts.Add(Mathf.Lerp(s0, s1, f)); cuts.Add(Mathf.Lerp(s1, s0, f)); }
            cuts.Sort();
            for (int n = 0; n < cuts.Count - 1; n++)
            {
                float a = cuts[n], b = cuts[n + 1]; if (b - a < 1e-3f) continue; int i = Mathf.FloorToInt((a + b) / 2 / half);
                Vector2 A = span(a), B = span(b); float u0 = a / Tile - Mathf.Floor(i / 2f), u1 = b / Tile - Mathf.Floor(i / 2f);
                for (int j = Mathf.FloorToInt(Mathf.Min(A.x, B.x) / Tile); j * Tile < Mathf.Max(A.y, B.y); j++)
                {
                    float l = j * Tile, h = l + Tile; Func<float, Vector2, float> c = (y, r) => Mathf.Clamp(y, r.x, Mathf.Max(r.x, r.y));
                    float a0 = c(l, A), a1 = c(h, A), b0 = c(l, B), b1 = c(h, B); if (a1 - a0 + b1 - b0 < 1e-4f) continue;
                    var p = new[] { at(a, a0), at(a, a1), at(b, b1), at(b, b0) }; var t = new[] { new Vector2(X(u0), Y((a0 - l) / Tile)), new Vector2(X(u0), Y((a1 - l) / Tile)), new Vector2(X(u1), Y((b1 - l) / Tile)), new Vector2(X(u1), Y((b0 - l) / Tile)) };
                    if (Vector3.Dot(Vector3.Cross(p[2] - p[0], p[3] - p[1]), to) < 0) { Array.Reverse(p); Array.Reverse(t); }
                    var keep = Enumerable.Range(0, 4).Where(q => (p[q] - p[(q + 1) % 4]).sqrMagnitude > 1e-6f).ToArray(); if (keep.Length < 3) continue;      // three corners at the edge
                    comb.Face(keep.Select(q => p[q]).ToArray(), keep.Select(q => t[q]).ToArray());
                }
            }
        }

        static float Oval(float cos, float power) { return Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 2 / power); }

        void BuildDuct(Duct q)
        {
            const int M = 36; float n = d.radround, turn = Mathf.Rad2Deg / (bare ? head : RC), lipSize = .020f * k, exit = d.cool == "pod" ? .50f : .55f; bool pod = d.cool == "pod"; float g = turned ? -1 : 1;      // g: which way the air goes
            Func<float, float> soft = t => Mathf.SmoothStep(0, 1, Mathf.Clamp01(t)), X = t => turned ? Mathf.Lerp(q.x1, q.x0, t) : Mathf.Lerp(q.x0, q.x1, t), body = x => q.sunk ? Mathf.Min(RC, Base(Mathf.Max(x, (bare ? 0 : skin[18])))) : bare ? head : RC;
            float tall = q.far - (bare ? head : RC) - q.gap;
            // floor and far side of the duct along its length: the mouth a little smaller than the core, the outlet about half
            Func<float, bool, Vector2> span = (t, outer) =>
            {
                float x = X(t), grow = t < .3f ? .90f + .10f * soft(t / .3f) : Mathf.Lerp(1, exit, soft((t - .3f) / .7f)), low, high;
                if (pod) { float mid = body(x) + q.gap + tall * .5f; return new Vector2(mid - tall / 2 * grow, mid + tall / 2 * grow); }
                low = Base(x) + q.gap; if (q.sunk) low -= .7f * tall * soft(t / .25f); high = body(x) + q.gap + tall * grow; return new Vector2(low, high);
            };
            Func<float, float> wide = t => q.half * (t < .3f ? .90f + .10f * soft(t / .3f) : Mathf.Lerp(1, pod ? .62f : .84f, soft((t - .3f) / .7f)));
            Func<float, float, float, Vector3> put = (x, r, s) => MeshKit.At(x, r, q.a + s * turn);
            Func<float, float, bool, float, Vector3[]> loop = (t, inset, outer, ahead) =>
            {
                Vector2 h = span(t, outer); float floor = outer || !q.sunk ? 0 : Base(X(t)) + .006f, w = wide(t) - inset, mid = (h.x + h.y) / 2, hh = (h.y - h.x) / 2 - inset; var p = new Vector3[M];
                for (int j = 0; j < M; j++) { float w0 = 2 * Mathf.PI * (j + .5f) / M; p[j] = put(X(t) - g * ahead, Mathf.Max(floor, mid + hh * Oval(Mathf.Sin(w0), n)), w * Oval(Mathf.Cos(w0), n)); }
                return p;
            };
            float shift = q.a / 360; string edge = EngineDesign.Looks[d.lip];
            // the rolled lip, then the outside
            var rows = new List<Vector3[]>(); for (int i = 0; i <= 6; i++) { float w = Mathf.PI * i / 6; rows.Add(loop(0, lipSize * (1 - Mathf.Cos(w)), true, lipSize * 1.3f * Mathf.Sin(w))); }
            Vector3 heart = Vector3.zero; foreach (Vector3 p in rows[3]) heart += p / M;
            for (int i = 0; i < 6; i++) for (int j = 0; j < M; j++)
                { int l = (j + 1) % M; Vector3 a = rows[i][j], b = rows[i + 1][j], e = rows[i + 1][l], f = rows[i][l], c = (rows[0][j] + rows[6][j] + rows[0][l] + rows[6][l]) / 4; Quad(cowl, edge, (a + b + e + f) / 4 - c, a, b, e, f, shift + .12f * j / M, shift + .12f * (j + 1) / M, .10f + .01f * i, .11f + .01f * i); }
            var stops = new[] { 0, .05f, .11f, .19f, .30f, .42f, .55f, .68f, .82f, 1 };
            Loops(cowl, "paint", stops.Select(t => loop(t, 0, true, 0)).ToList(), true, shift, .16f, .85f);
            // where it stands on the skin a hollow curve leads over from one to the other
            if (q.sunk) foreach (int side in new[] { -1, 1 })
                {
                    var foot = new List<Vector3[]>();
                    for (int i = 0; i <= 9; i++)
                    {
                        float t = Mathf.Lerp(.06f, 1, i / 9f), x = X(t), full = Mathf.Sin(Mathf.PI / 2 * Mathf.Min(1, t * 3)); Vector2 h = span(t, true); float skinAt = Base(x), up = (h.y - skinAt) * .30f * full + .002f, reach = (h.y - skinAt) * .42f * full + .002f;
                        float mid = (h.x + h.y) / 2, hh = (h.y - h.x) / 2, s = wide(t) * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs((skinAt + up - mid) / hh), n)), 1 / n), s0 = wide(t) * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs((skinAt - mid) / hh), n)), 1 / n); var row = new Vector3[6];
                        for (int j = 0; j < 6; j++) { float w = j / 5f, a = (1 - w) * (1 - w), b = 2 * w * (1 - w), c = w * w; row[j] = put(x, skinAt + a * up + b * .002f + c * .001f, side * (a * s + b * Mathf.Max(s, s0) + c * (Mathf.Max(s, s0) + reach))); }
                        foot.Add(row);
                    }
                    int sheet = cowl.Sheet(); for (int i = 0; i < 9; i++) for (int j = 0; j < 5; j++) { Vector3 a = foot[i][j], b = foot[i + 1][j], e = foot[i + 1][j + 1], f = foot[i][j + 1], away = MeshKit.On(0, 1, q.a).away + MeshKit.On(0, 1, q.a).across * -side; Skin(cowl, away, sheet, i, j, a, b, e, f); }
                }
            // the throat, the core set back in it, and the way out
            float at = .27f, behind = at + .11f * k / (q.x1 - q.x0) * 1.2f;
            Loops(inside, "alu", new[] { 0, .09f, .18f, at }.Select((t, i) => loop(t, i == 0 ? 2 * lipSize : Mathf.Lerp(2 * lipSize, Wall, i / 3f), false, 0)).ToList(), false, shift, .1f, .8f);
            Loops(inside, "dark", new[] { behind, .55f, .75f, 1 }.Select(t => loop(t, Wall, false, 0)).ToList(), false, shift, .1f, .9f);
            Action<float, bool> face = (t, front) =>
            {
                Vector2 h = span(t, false); float w = wide(t) - Wall, mid = (h.x + h.y) / 2, hh = (h.y - h.x) / 2 - Wall, x = X(t), floor = q.sunk ? Base(x) + .006f : 0;
                Core(-w, w, s => { float e = hh * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Min(1, Mathf.Abs(s) / w), n)), 1 / n); return new Vector2(Mathf.Max(floor, mid - e), mid + e); }, (s, r) => put(x, r, s), new Vector3(0, 0, front ? g : -g), d.radcore);
                // its frame, and bars that part it into blocks
                var rim = new List<Vector3[]> { loop(t, Wall + .014f * k, false, front ? .010f : -.010f), loop(t, Wall, false, front ? .010f : -.010f) };
                for (int j = 0; j < M; j++) { int l = (j + 1) % M; Quad(inside, "brass", new Vector3(0, 0, front ? g : -g), rim[0][j], rim[1][j], rim[1][l], rim[0][l], 0, 1, 0, 1); }
                float o = front ? -.004f * g : .004f * g; int parts = Mathf.Clamp(Mathf.RoundToInt(2 * w / (.17f * k)), 2, 6);
                for (int i = 1; i < parts; i++) { float s = -w + 2 * w * i / parts, e = hh * Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(s) / w, n), 1 / n); inside.Box("brass", MeshKit.On(x + o, mid, q.a + s * turn), .013f * k, 2 * e, .014f, .002f); }
                if (front && d.radcore == 3) Slats(-w, w, s => hh * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(s) / w, n)), 1 / n), s => MeshKit.On(x - .030f * k * g, mid, q.a + s * turn));
            };
            face(at, true); face(behind, false);
            // the edge of the outlet, and flaps that swing out from it
            Vector3[] r0 = loop(1, 0, true, 0), r1 = loop(1, Wall, true, 0); for (int j = 0; j < M; j++) { int l = (j + 1) % M; Quad(cowl, "iron", new Vector3(0, 0, -g), r0[j], r1[j], r1[l], r0[l], 0, 1, 0, 1); }
            int flaps = Mathf.Clamp(Mathf.RoundToInt(2 * q.half / (.16f * k)), 2, 5); float angle = Mathf.Lerp(-6, 32, d.radflap) * Mathf.Deg2Rad, wx = wide(1);
            for (int half = 0; half < (pod ? 2 : 1); half++) for (int i = 0; i < flaps; i++)
                {
                    Vector2 h = span(1, true); float mid = (h.x + h.y) / 2, hh = (h.y - h.x) / 2, dir = half == 0 ? 1 : -1, x = X(1) + .002f * g; const int m = 4; Func<int, float, float, Vector3> on = (j, far, under) =>
                    {
                        float s = Mathf.Lerp(-.93f, .93f, (i + .03f + .94f * j / m) / flaps), e = hh * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(s), n)), 1 / n);
                        return put(x + g * far * q.flap * Mathf.Cos(angle), mid + dir * (e - under + far * q.flap * Mathf.Sin(angle)), s * wx);
                    };
                    Vector3 up = MeshKit.On(0, 1, q.a).away * dir, back = new Vector3(0, 0, -g);
                    int sheet = cowl.Sheet(); for (int j = 0; j < m; j++)
                    {
                        Skin(cowl, up, sheet, 0, j, on(j, 0, 0), on(j, 1, 0), on(j + 1, 1, 0), on(j + 1, 0, 0)); Quad(cowl, "dark", -up, on(j, 0, .007f), on(j, 1, .007f), on(j + 1, 1, .007f), on(j + 1, 0, .007f), shift, shift + .02f, .2f, .8f);
                        Quad(cowl, "iron", back, on(j, 1, 0), on(j, 1, .007f), on(j + 1, 1, .007f), on(j + 1, 1, 0), 0, 1, 0, 1);
                    }
                    foreach (int j in new[] { 0, m }) Quad(cowl, "iron", MeshKit.On(0, 1, q.a).across * (j == 0 ? 1 : -1), on(j, 0, 0), on(j, 1, 0), on(j, 1, .007f), on(j, 0, .007f), 0, 1, 0, 1);
                    Frame hinge = MeshKit.On(x, mid + dir * hh * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(Mathf.Lerp(-.93f, .93f, (i + .5f) / flaps)), n)), 1 / n), q.a + Mathf.Lerp(-.93f, .93f, (i + .5f) / flaps) * wx * turn); cowl.Bar("iron", hinge.Lying(), .007f * k, 1.2f * wx / flaps, 6, .001f);
                }
            // what holds it, where it doesn't stand on the cowling
            float mx = (q.x0 + q.x1) / 2;
            if (pod)
            {
                float top = span(.45f, true).x + .03f * k, from = Base(mx) - .03f, chord = .42f * k, thick = .055f * k; var fin = new List<Vector3[]>(); const int c = 14;
                foreach (float r in new[] { from, (from + top) / 2, top }) { var p = new Vector3[c]; for (int j = 0; j < c; j++) { float w = 2 * Mathf.PI * j / c, z = Mathf.Cos(w); p[j] = put(mx + z * chord / 2 * (r == from ? 1.15f : 1), r, thick * Mathf.Sin(w) * (z > 0 ? 1 - .75f * z : 1)); } fin.Add(p); }
                int sheet = cowl.Sheet(); for (int i = 0; i < 2; i++) for (int j = 0; j < c; j++) { int l = (j + 1) % c; Vector3 mid = MeshKit.At(mx, (from + top) / 2, q.a), a = fin[i][j], b = fin[i + 1][j], e = fin[i + 1][l], f = fin[i][l], to = (a + b + e + f) / 4 - mid; to.y = 0; Skin(cowl, to, sheet, i, j, a, b, e, f); }
                if (d.cover < 2) foreach (int o in new[] { -1, 1 }) inside.Pipe("copper", .022f * k, 8, 2, S(mx + .12f * k, from - .02f, q.a + o * 16), S(mx + .10f * k, (from + top) / 2, q.a + o * 14), S(mx - .02f * k, top + .02f * k, q.a + o * 8));
            }
            else if (!q.sunk) foreach (float x in new[] { Mathf.Lerp(q.x0, q.x1, .28f), Mathf.Lerp(q.x0, q.x1, .72f) }) foreach (int o in new[] { -1, 1 }) inside.Pipe("iron", .012f * k, 6, 1, S(x, Base(x) - .05f * k, q.a + o * 4), S(x, Base(x) + q.gap + .03f * k, q.a + o * q.half * .6f * turn));
            if (d.cover < 2) foreach (int o in new[] { -1, 1 })                    // water to and from the engine
                { float side = d.cool == "sides" ? 6 : 13, x = X(behind) + .06f * k * g, r = pod ? Base(mx) - .04f : span(.5f, true).x + .02f; inside.Pipe("copper", .026f * k, 8, 3, S(x, r, q.a + o * side), S(x + .08f * k, r - .05f * k, q.a + o * (side + 5)), S(B(1.80f), R(.46f), q.a + o * (side + 11)), S(B(1.84f), R(.34f), q.a + o * (side + 9))); }
        }

        // upright shutters, half open
        void Slats(float s0, float s1, Func<float, float> half, Func<float, Frame> on)
        {
            int n = Mathf.Max(3, Mathf.RoundToInt((s1 - s0) / (.046f * k))); float open = Mathf.Lerp(78, 25, d.radflap) * Mathf.Deg2Rad;
            for (int i = 0; i < n; i++)
            {
                float s = Mathf.Lerp(s0, s1, (i + .5f) / n), h = half(s) * 2 - .01f; if (h < .02f) continue;
                Frame f = on(s); Vector3 a = f.across, b = f.ahead; f.across = a * Mathf.Sin(open) + b * Mathf.Cos(open); f.ahead = b * Mathf.Sin(open) - a * Mathf.Cos(open); inside.Box("alu", f, .043f * k, h, .004f, .001f);
            }
        }

        void Radiator()
        {
            foreach (Duct q in Ducts()) BuildDuct(q);
            if (d.cool == "ring") Ring(); else if (d.cool == "flat") Flat();
            float back = B(1.80f);
            if (d.cool == "away" && Vee) foreach (int o in new[] { -1, 1 }) { Vector2 pump = Low(o * .045f, -.21f), wall = new Vector2(o * .16f * k, jointUp - end * .45f); core.Pipe("iron", .030f * k, 8, 2, new List<Vector3> { To(BlockRear + .05f * k, pump), To(BlockRear + .16f * k, pump), To(joint - .10f * k, wall), To(joint, wall) }); }
            else if (d.cool == "away") foreach (int o in new[] { -1, 1 }) core.Pipe("iron", .034f * k, 8, 2, S(back, R(.33f), 270 + o * 40), S(back + .02f * k, R(.44f), 270 + o * 36), S(back + .16f * k, R(.44f), 270 + o * 30), S(joint, R(.42f), 270 + o * 26));
        }

        float RingOuter { get { return bare ? head * .97f : Mouth - .040f * k; } }
        float RingInner { get { return Mathf.Clamp(RingOuter * (.80f - .26f * d.radsize), Mathf.Min(R(.27f), RingOuter * .8f), RingOuter * .84f); } }

        void Ring()
        {
            float outer = RingOuter, inner = RingInner, roll = .026f * k, front = bare ? -.40f * k : Lip, x = bare ? front + .05f * k * d.radlong : Mathf.Max(front + .02f * k, Mathf.Min(front + .11f * k * d.radlong, -.22f * k)), depth = .09f * k; MeshKit to = bare ? cowl : inside;
            // walls to both sides of the core; the inner one starts with a round lip of its own
            if (!bare) inside.Lathe("alu", new[] { x + .01f, outer + .002f, front + .05f * k, outer + .004f, front + .03f * k, outer + .012f * k }, 56);
            else
            {
                var band = new List<float> { x, outer - .004f }; for (int i = 0; i <= 6; i++) { float w = Mathf.PI * i / 6; band.Add(front + roll * (1 - 1.2f * Mathf.Sin(w))); band.Add(outer + roll - roll * Mathf.Cos(w)); }
                band.AddRange(new[] { x + depth * .6f, outer + 2.1f * roll, x + depth, outer + 1.6f * roll, x + depth + .001f, outer - .004f }); cowl.Lathe(d.lip == 0 ? "paint" : EngineDesign.Looks[d.lip], band.ToArray(), 56);
                for (int i = 0; i < 6; i++) { float a = 30 + 60 * i; core.Pipe("iron", .014f * k, 6, 1, S(x + depth - .01f, (outer + inner) / 2, a), S(Vee ? BlockFront - .08f * k : F(1.02f), Vee ? .19f * k : R(.31f), a + 8)); }
                if (Vee) foreach (int o in new[] { 1, -1 }) { Vector2 q = Bank(o, .02f, .50f); core.Pipe("copper", .026f * k, 8, 3, S(x + depth - .01f, outer * .9f, Angle(q)), S(x + depth + .05f * k, outer * .95f, Angle(q)), S(BlockFront + .02f * k, q.magnitude, Angle(q))); }
                else foreach (int o in new[] { -1, 1 }) core.Pipe("copper", .030f * k, 8, 3, S(x + depth - .01f, outer * .93f, 270 + o * 12), S(x + depth + .08f * k, outer * .98f, 270 + o * 12), S(last + .16f * k, head + .04f * k, 270 + o * 12), S(B(1.80f), R(.46f), 270 + o * 20), S(B(1.84f), R(.34f), 270 + o * 22));
            }
            float start = bare ? front + .01f * k : front + .02f * k; var lip = new List<float> { start + .07f * k, inner - 2.2f * roll }; for (int i = 0; i <= 6; i++) { float w = Mathf.PI * i / 6; lip.Add(start + roll * (1 - 1.2f * Mathf.Sin(w))); lip.Add(inner - roll - roll * Mathf.Cos(w)); }
            lip.Add(x + .01f); lip.Add(inner - .002f); to.Lathe(d.lip == 0 ? "paint" : EngineDesign.Looks[d.lip], lip.ToArray(), 48);
            to.Lathe("dark", new[] { start + .069f * k, .10f * k, start + .07f * k, inner - 2.2f * roll }, 40);
            float middle = (outer + inner) / 2; int cells = Mathf.Max(8, Mathf.RoundToInt(2 * Mathf.PI * middle / Tile)); float arc = cells * Tile; Vector3 ahead = new Vector3(0, 0, 1);
            Core(0, arc, s => new Vector2(inner, outer), (s, r) => MeshKit.At(x, r, 360 * s / arc), ahead, d.radcore); Core(0, arc, s => new Vector2(inner, outer), (s, r) => MeshKit.At(x + depth, r, 360 * s / arc), -ahead, d.radcore);
            inside.Lathe("brass", new[] { x - .008f, outer - .018f * k, x - .008f, outer + .004f }, 56); inside.Lathe("brass", new[] { x - .008f, inner - .002f, x - .008f, inner + .016f * k }, 56);
            for (int i = 0; i < 10; i++) inside.Box("brass", MeshKit.On(x - .003f, middle, 36 * i + 18), .020f * k, outer - inner, .018f, .003f);
            if (d.radcore == 3) { int n = Mathf.RoundToInt(arc / (.050f * k)); float open = Mathf.Lerp(78, 25, d.radflap) * Mathf.Deg2Rad; for (int i = 0; i < n; i++) { Frame f = MeshKit.On(x - .03f * k, middle, 360f * i / n); Vector3 a = f.across, b = f.ahead; f.across = a * Mathf.Sin(open) + b * Mathf.Cos(open); f.ahead = b * Mathf.Sin(open) - a * Mathf.Cos(open); inside.Box("alu", f, .044f * k, outer - inner - .01f, .004f, .001f); } }
        }

        // a car's radiator in front of the engine: water tank on top with its cap, a frame round the core, the cowling led over from its outline into the round
        float FlatUp { get { return Vee ? (Body(90) - Body(270)) / 2 * (bare ? 1 : .9f) : 0; } }       // middle of the radiator above the shaft
        Vector2 FlatHalf { get { if (Vee) { float z = Mathf.Pow(d.radsize, .35f) * (bare ? .92f : Mathf.Clamp(d.mouth + .06f, .5f, 1.02f)), c = Mathf.Pow(d.radwide, .25f), s = 0; for (int i = 0; i < Around; i++) s = Mathf.Max(s, body[i] * Mathf.Cos(2 * Mathf.PI * i / Around)); return new Vector2(s * z * c, (Body(90) + Body(270)) / 2 * z / c); } float b = (bare ? head * .74f : Mathf.Min(Mouth * 1.14f, RC * .95f)) * Mathf.Pow(d.radsize, .35f), w = Mathf.Pow(d.radwide, .25f); return new Vector2(b * w, b / w); } }

        void Flat()
        {
            Vector2 H = FlatHalf; float n = Mathf.Max(2, d.radround), x0 = bare ? -.44f * k : Lip - FlatNose, depth = .13f * k * (bare ? d.radlong : 1), roll = .018f * k, tank = .30f; const int M = 60; MeshKit shell = Vee ? new MeshKit() : cowl; string edge = d.lip == 0 ? "brass" : EngineDesign.Looks[d.lip];
            Func<float, float, float, Vector3[]> outline = (x, inset, unused) => { var p = new Vector3[M]; for (int j = 0; j < M; j++) { float w = 2 * Mathf.PI * j / M; p[j] = new Vector3((H.x - inset) * Oval(Mathf.Cos(w), n), (H.y - inset) * Oval(Mathf.Sin(w), n), -x); } return p; };
            var rows = new List<Vector3[]>(); for (int i = 0; i <= 6; i++) { float w = Mathf.PI * i / 6; rows.Add(outline(x0 - roll * 1.2f * Mathf.Sin(w), roll * (1 - Mathf.Cos(w)), 0)); }
            for (int i = 0; i < 6; i++) for (int j = 0; j < M; j++) { int l = (j + 1) % M; Vector3 a = rows[i][j], b = rows[i + 1][j], e = rows[i + 1][l], f = rows[i][l]; Quad(shell, edge, (a + b + e + f) / 4 - (rows[0][j] + rows[6][j] + rows[0][l] + rows[6][l]) / 4, a, b, e, f, (float)j / M, (j + 1f) / M, .1f + .01f * i, .11f + .01f * i); }
            float xc = x0 + .045f * k; Loops(inside, "alu", new List<Vector3[]> { rows[6], outline(xc, 2 * roll, 0) }, false, 0, .1f, .5f);
            if (bare) { Loops(shell, "paint", new List<Vector3[]> { rows[0], outline(x0 + depth * .5f, 0, 0), outline(x0 + depth, 0, 0) }, true, 0, .2f, .6f, 1); Vector3[] r0 = outline(x0 + depth, 0, 0), r1 = outline(x0 + depth, 2 * roll, 0); for (int j = 0; j < M; j++) { int l = (j + 1) % M; Quad(shell, "iron", new Vector3(0, 0, -1), r0[j], r1[j], r1[l], r0[l], 0, 1, 0, 1); } }
            else if (!Vee)
            {
                // from the frame's outline to the round cowling, always outside of it
                float x1 = Mathf.Min(FlapStart - .02f, Mathf.Max(skin[18] + .10f * k, x0 + .45f * k)); var body = new List<Vector3[]>();
                for (int i = 0; i <= 10; i++)
                {
                    float t = i / 10f, x = Mathf.Lerp(x0, x1, t), g = Mathf.Sin(Mathf.PI / 2 * t); Vector3[] p = outline(x, 0, 0);
                    for (int j = 0; j < M; j++) { float r = new Vector2(p[j].x, p[j].y).magnitude, end = Along(skin, x1) + .002f, want = Mathf.Lerp(r, end, r > end ? Mathf.SmoothStep(0, 1, t) : g); if (x > Lip - .01f) want = Mathf.Max(want, Along(skin, x) + .004f * (1 - t) + .002f); p[j].x *= want / r; p[j].y *= want / r; }
                    body.Add(p);
                }
                Loops(cowl, "paint", body, true, 0, .14f, .55f, 1);
            }
            float hx = H.x - 2 * roll, hy = H.y - 2 * roll, top = hy * (1 - 2 * tank * .55f), hole = .115f * k + .012f; Func<float, float> half = s => hy * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Min(1, Mathf.Abs(s) / hx), n)), 1 / n);
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? xc : x0 + depth; Vector3 to = new Vector3(0, 0, side == 0 ? 1 : -1); if (side == 1 && !bare) break;
                Core(-hx, hx, s => { float h = half(s); return new Vector2(-h, Mathf.Min(h, top)); }, (s, y) => new Vector3(s, y, -x), to, d.radcore);
                const int c = 24; for (int i = 0; i < c; i++) { float s0 = Mathf.Lerp(-hx, hx, (float)i / c), s1 = Mathf.Lerp(-hx, hx, (i + 1f) / c), h0 = Mathf.Max(top, half(s0)), h1 = Mathf.Max(top, half(s1)); if (h0 + h1 > 2 * top + 1e-4f) Quad(inside, "brass", to, new Vector3(s0, top, -x + to.z * .012f), new Vector3(s0, h0, -x + to.z * .012f), new Vector3(s1, h1, -x + to.z * .012f), new Vector3(s1, top, -x + to.z * .012f), 0, 1, 0, 1); }
                float wide = hx; for (int i = 0; i < 40 && half(wide) < top; i++) wide -= hx / 40;
                inside.Box("brass", new Frame { at = new Vector3(0, top, -x + to.z * .006f), across = Vector3.right, away = Vector3.up, ahead = Vector3.forward }, 2 * wide, .022f * k, .03f, .004f);
                if (side == 0) for (int i = -2; i <= 2; i++) { float s = i * hx / 3; if (i == 0) continue; float h = half(s); inside.Box("brass", new Frame { at = new Vector3(s, (Mathf.Min(top, h) - h) / 2, -x + .004f), across = Vector3.right, away = Vector3.up, ahead = Vector3.forward }, .013f * k, Mathf.Min(top, h) + h, .016f, .002f); }
            }
            if (d.radcore == 3) Slats(-hx, hx, s => (half(s) + Mathf.Min(top, half(s))) / 2, s => new Frame { at = new Vector3(s, (Mathf.Min(top, half(s)) - half(s)) / 2, -xc + .028f * k), across = Vector3.right, away = Vector3.up, ahead = Vector3.forward });
            // on a V the radiator stands higher or lower than the shaft, in front of the engine's own cross-section
            float shift = FlatUp; if (Vee) { Func<Vector3, Vector3> lift = p => new Vector3(p.x, p.y + shift, p.z); shell.Change(lift); inside.Change(lift); comb.Change(lift); extra.Add(shell); }
            if (Vee && !bare)
            {
                float x1 = Mathf.Min(FlapStart - .02f, Mathf.Max(Lip + noseLong + .08f * k, x0 + .42f * k)); var body = new List<Vector3[]>();
                for (int i = 0; i <= 12; i++)
                {
                    float t = i / 12f, x = Mathf.Lerp(x0, x1, t), g = Mathf.SmoothStep(0, 1, t); Vector3[] p = outline(x, 0, 0);
                    for (int j = 0; j < M; j++) { p[j].y += shift; float r = new Vector2(p[j].x, p[j].y).magnitude, a = Mathf.Atan2(p[j].y, p[j].x) * Mathf.Rad2Deg, want = Mathf.Lerp(r, VSkin(x1, a) + .002f, g); if (x > Lip - .02f) want = Mathf.Max(want, VSkin(x, a) + .005f * (1 - t) + .002f); p[j].x *= want / r; p[j].y *= want / r; }
                    body.Add(p);
                }
                Loops(shell, "paint", body, true, 0, .14f, .55f, 1);
            }
            // collar round the shaft, cap on the tank
            inside.Lathe("brass", new[] { xc - .040f * k, hole, xc - .040f * k, hole + .03f * k, xc - .02f * k, hole + .045f * k, xc + .01f, hole + .045f * k }, 32);
            Frame cap = MeshKit.On(x0 + .055f * k, H.y + .012f * k, 90).Standing(); cap.at += Vector3.up * shift; shell.Bar("brass", cap, .040f * k, .05f * k, 16, .006f); cap.at += Vector3.up * .03f * k; shell.Bar("brass", cap, .052f * k, .018f * k, 16, .004f);
            if (bare && Vee) foreach (int o in new[] { 1, -1 }) { Vector2 q = Bank(o, .02f, .50f); core.Pipe("copper", .026f * k, 8, 3, new List<Vector3> { To(x0 + depth - .02f, new Vector2(o * H.x * .4f, shift + H.y * .8f)), To(x0 + depth + .06f * k, new Vector2(o * H.x * .4f, shift + H.y * .8f)), To(BlockFront + .02f * k, q) }); core.Pipe("iron", .016f * k, 6, 1, new List<Vector3> { To(x0 + depth - .01f, new Vector2(o * H.x * .5f, shift - H.y * .7f)), To(BlockFront, Low(o * .13f, 0)) }); }
            else if (bare)
            {
                foreach (int o in new[] { -1, 1 }) { core.Pipe("iron", .016f * k, 6, 1, S(x0 + depth - .01f, H.y * .80f, 270 + o * 38), S(F(1.02f), R(.31f), 270 + o * 30)); core.Pipe("iron", .016f * k, 6, 1, S(x0 + depth - .01f, H.y * .78f, 90 + o * 42), S(F(1.02f), R(.31f), 90 + o * 34)); }
                core.Pipe("copper", .032f * k, 8, 3, S(x0 + depth - .02f, H.y * .84f, 90), S(x0 + depth + .06f * k, H.y * .90f, 90), S(0, head + .05f * k, 90 + 180f / d.per), S(last + .16f * k, head + .03f * k, 90 + 180f / d.per), S(B(1.80f), R(.40f), 100)); core.Pipe("copper", .032f * k, 8, 3, S(x0 + depth - .02f, H.y * .84f, 270), S(x0 + depth + .06f * k, H.y * .90f, 270), S(0, head + .05f * k, 270), S(last + .16f * k, head + .03f * k, 270), S(B(1.80f), R(.40f), 262));
            }
        }

        // collision shapes: a rounded box round each radiator that stands out
        IEnumerable<PartMesh> RadiatorHulls()
        {
            foreach (Duct q in Ducts())
            {
                var kit = new MeshKit(); float turn = Mathf.Rad2Deg / (bare ? head : RC), low = (bare ? head : RC) + (d.cool == "pod" ? q.gap : -.05f); var rows = new List<Vector3[]>(); const int M = 10;
                foreach (float t in new[] { 0, .3f, 1 }) { float g = t == 0 ? .88f : t == 1 ? .6f : 1, far = Mathf.Lerp(low, q.far, d.cool == "pod" ? .5f + g / 2 : g), near = d.cool == "pod" ? Mathf.Lerp(low, q.far, .5f - g / 2) : low; var p = new Vector3[M]; for (int j = 0; j < M; j++) { float w = 2 * Mathf.PI * (j + .5f) / M; p[j] = MeshKit.At(Mathf.Lerp(q.x0, q.x1, t), (near + far) / 2 + (far - near) / 2 * Oval(Mathf.Sin(w), 3), q.a + q.half * g * Oval(Mathf.Cos(w), 3) * turn); } rows.Add(p); }
                Loops(kit, "steel", rows, true, 0, 0, 1); foreach (int e in new[] { 0, 2 }) { var p = (Vector3[])rows[e].Clone(); if (Vector3.Cross(p[1] - p[0], p[4] - p[0]).z * (e == 0 ? 1 : -1) < 0) Array.Reverse(p); kit.Face(p, new Vector2[M]); }
                kit.Change(Deep); yield return kit.Ready(joint, turned, 1);
            }
            if (Liquid("flat"))
            {
                var kit = new MeshKit(); Vector2 H = FlatHalf; float x0 = bare ? -.44f * k : Lip - FlatNose, x1 = x0 + .13f * k; var rows = new List<Vector3[]>(); const int M = 12;
                foreach (float x in new[] { x0, x1 }) { var p = new Vector3[M]; for (int j = 0; j < M; j++) { float w = 2 * Mathf.PI * (j + .5f) / M; p[j] = new Vector3(H.x * Oval(Mathf.Cos(w), 3), H.y * Oval(Mathf.Sin(w), 3) + FlatUp, -x); } rows.Add(p); }
                Loops(kit, "steel", rows, true, 0, 0, 1); kit.Face(rows[0], new Vector2[M]); Array.Reverse(rows[1]); kit.Face(rows[1], new Vector2[M]); kit.Change(Deep); yield return kit.Ready(joint, turned, 1);
            }
        }
    }
}
