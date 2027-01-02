// A designed destroyer as meshes: hull with its sheer and forecastle, bridges and funnels in the manner of nine navies, guns, torpedo tubes, depth charges and what lies about on deck.
// Everything stands where DestroyerPlan puts it. Axes and tools: ../shipdesign/ShipKit.cs. No calls into the game. Shapes are drawn from general knowledge of the types; single measures are ESTIMATES.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class DestroyerBuilder : ShipKit
    {
        readonly DestroyerDesign d; readonly DestroyerFigures r; readonly DestroyerPlan p; HullForm f, lines; readonly float H = F(DestroyerPlan.Level); float L, B; readonly string sty;
        protected override bool RadarOnDirectors { get { return d.radar > 1; } }
        protected override bool RaftsOn(Vector3 way) { return false; }
        public static ShipModel Build(DestroyerDesign d) { return Build(d, d.Figures()); }
        /// <summary>apart: places of main guns that are parts of their own and not drawn here, or null.</summary>
        public static ShipModel Build(DestroyerDesign d, DestroyerFigures r, ICollection<int> apart = null) { return new DestroyerBuilder(d, r) { apart = apart }.All(); }
        ICollection<int> apart; bool Apart(DeckItem g) { return apart != null && apart.Contains(p.Guns.IndexOf(g)); }
        DestroyerBuilder(DestroyerDesign d, DestroyerFigures r) { this.d = d; this.r = r; p = r.plan; sty = d.sty; }

        /// <summary>The closed hull up to the main deck: what floats. A forecastle on top of it is drawn, but holds no water back.</summary>
        public static HullForm Form(DestroyerDesign d, DestroyerFigures r) { return new HullForm(F(d.lwl), F(d.bwl), F(r.T), F(d.cb), F(d.hgt), End(d)); }
        public static float End(DestroyerDesign d) { return d.stern == "flat" ? .52f : .26f; }

        bool Old { get { return sty == "us1" || sty == "uk1"; } }
        float Deck(float z) { return F(p.Deck(z)); }
        ShipModel All()
        {
            m.form = f = Form(d, r); L = f.L; B = f.B; lines = new HullForm(L, B, f.T, f.cb, F(p.Deck(L / 2)), End(d), d.bow == "plumb" ? .008f : d.bow == "clipper" ? .052f : .036f, d.bow == "clipper" ? 1.35f : d.bow == "plumb" ? 1 : 1.12f, d.bow == "clipper" ? 1.25f : d.bow == "plumb" ? .35f : .8f, d.stern == "round" ? .03f : 0); m.deck = F(d.hgt);
            Hull(); Forward(); Bridge(); foreach (DeckItem h in p.Houses) House(h); foreach (DeckItem g in p.Funnels) Funnel(g); foreach (DeckItem g in p.Guns) if (Apart(g)) Lockers(g); else Gun(g); foreach (DeckItem t in p.Tubes) Tubes(t); foreach (DeckItem a in p.items.Where(i => i.kind == "mb" || i.kind == "lb")) Small(a);
            Masts(); Boats(); Charges(); Quarterdeck(); Gear(); Solids(); return Done();
        }

        // ---- hull
        float Edge(float z, float h) { return lines.Half(z, Mathf.Min(h, lines.top)); }
        Vector3[] edge;                                                            // the deck's starboard edge from stern to bow, twice at the break
        void Hull()
        {
            float[] all = HullForm.Stations(52); if (d.stern == "round") all = all.Concat(new[] { -.9985f, -.994f, -.987f, -.979f, -.97f }).OrderBy(x => x).ToArray(); float cut = (float)p.step, vb = cut > L ? 2 : cut / lines.End(f.T + 2, cut > 0); var rim = new List<Vector3>(); float band = .55f;
            for (int part = 0; part < 2; part++)
            {
                if (part == 1 && vb > 1) break; List<float> v = part == 0 ? all.Where(x => x < vb - .012f).ToList() : all.Where(x => x > vb + .012f).ToList(); if (vb < 1) { if (part == 0) v.Add(vb); else v.Insert(0, vb); }
                Func<float, float> deck = x => { float z = x * lines.End(f.T + 2, x > 0), y = F(p.Deck(z)); if (vb < 1 && Mathf.Abs(x - vb) < 1e-5f) y = F(p.Deck(cut - .01)) + (part == 1 ? F(DestroyerPlan.Step) : 0); return y; };
                var under = new List<float>(); foreach (float t in new[] { 0, .012f, .05f, .12f, .22f, .34f, .5f, .7f }) under.Add(t * f.T); under.Add(f.T - band); under.Add(f.T + band); int n = under.Count, over = 4;
                Func<int, int, int, Vector3> at = (i, k, s) => { float h = k < n ? under[k] : Mathf.Lerp(f.T + band, deck(v[i]), (k - n + 1) / (float)over); return lines.On(v[i], h, s); };
                foreach (int s in new[] { -1, 1 })
                {
                    for (int k = 0; k + 1 < n + over; k++) { string skin = k + 1 < n - 1 ? "bottom" : k + 1 == n - 1 ? "band" : "side"; if (k == n - 2) skin = "band"; if (k + 1 <= n - 2) skin = "bottom"; for (int i = 0; i + 1 < v.Count; i++) { Vector3 a = at(i, k, s), b = at(i + 1, k, s), c = at(i + 1, k + 1, s), e = at(i, k + 1, s), o = V(s, -.05f, (v[i] + v[i + 1]) * .4f); Face(skin, o, a, b, c); Face(skin, o, a, c, e); } }
                    for (int i = 0; i + 1 < v.Count; i++) { Vector3 a = at(i, 0, s), b = at(i + 1, 0, s); Face("bottom", -Vector3.up, a, b, V(0, 0, b.z), V(0, 0, a.z)); a = at(i, n + over - 1, s); b = at(i + 1, n + over - 1, s); Face("deck", Vector3.up, a, b, V(0, b.y, b.z), V(0, a.y, a.z)); }
                }
                if (part == 0) for (int k = 0; k + 1 < n + over; k++) { Vector3 a = at(0, k, 1), b = at(0, k + 1, 1); if (a.x + b.x > .05f) Face(k + 1 <= n - 2 ? "bottom" : k == n - 2 ? "band" : "side", -Vector3.forward, a, b, V(-b.x, b.y, b.z), V(-a.x, a.y, a.z)); }
                for (int i = 0; i < v.Count; i++) rim.Add(at(i, n + over - 1, 1));
                if (part == 1)
                {
                    Vector3 a = at(0, n + over - 1, 1), b = rim[rim.Count - v.Count - 1]; Face("house", -Vector3.forward, a, V(b.x, b.y, b.z), V(-b.x, b.y, b.z), V(-a.x, a.y, a.z));
                    foreach (int s in new[] { -1, 1 }) { var q = new Spot { at = V(s * b.x * .62f, 0, Mathf.Min(a.z, b.z)), way = -Vector3.forward }; Plate("dark", q, b.y + 1.05f, .98f, 2, .03f); Plate("house", q, b.y + 1.05f, .8f, 1.82f, .06f); }
                }
            }
            edge = rim.ToArray(); foreach (int s in new[] { -1, 1 }) { Line(s); Holes(s); Keels(s); }
        }
        Vector3 Rim(float z, float side, float inwards) { float y = Deck(z); return V(side * Mathf.Max(0, Edge(z, y) - inwards), y, z); }
        // the railing along the deck's edge, three wires high, with gaps where depth charges go over
        void Line(int s)
        {
            Vector3 last = Vector3.zero; bool had = false; float from = edge[0].z + .3f, to = edge[edge.Length - 1].z - .9f; int n = Mathf.RoundToInt((to - from) / 2); for (int i = 0; i <= n; i++)
            {
                float z = Mathf.Lerp(from, to, i / (float)n); Vector3 a = Rim(z, s, .12f); bool jump = had && Mathf.Abs(a.y - last.y) > 1; Wire("steel", a, a + Vector3.up * 1.05f, .07f); if (had && !jump) foreach (float h in new[] { .38f, .72f, 1.05f }) Wire("steel", last + Vector3.up * h, a + Vector3.up * h, .045f); last = a; had = true;
            }
        }
        // portholes ahead and aft of the machinery, one row, two under a forecastle
        void Holes(int s)
        {
            bool few = sty == "us"; float aft = F(p.aft.Fore) - 2, fore = F(p.bridge.Aft); for (float z = -L / 2 + 5; z < L / 2 - 6; z += few ? 3.6f : 2.1f)
            {
                if (z > aft && z < fore) continue; float y = Deck(z); bool two = z > p.step && p.step < L; foreach (float down in two && !few ? new[] { 1.1f, 3.3f } : new[] { 1.15f })
                {
                    float h = y - down; if (h < f.T + .9f) continue; float a = lines.Half(z - .3f, h), b = lines.Half(z + .3f, h), c = lines.Half(z, h + .3f), e = lines.Half(z, h - .3f); if (a < .8f || b < .8f) continue; Vector3 way = V(s * .6f, e - c, a - b).normalized, u = Vector3.Cross(Vector3.up, way).normalized, w = Vector3.Cross(way, u), at = V(s * lines.Half(z, h), h, z) + way * .03f;
                    Face("dark", way, Enumerable.Range(0, 8).Select(i => at + u * .17f * Mathf.Cos(i * Mathf.PI / 4) + w * .17f * Mathf.Sin(i * Mathf.PI / 4)).ToArray());
                }
            }
        }
        // bilge keels: a long fin along the turn of the bilge
        void Keels(int s)
        {
            const int N = 10; Func<int, bool, Vector3> at = (i, far) => { float z = L * Mathf.Lerp(-.17f, .17f, i / (float)N), h = f.T * .2f, x = lines.Half(z, h); return far ? V(s * (x + .42f), h - .42f, z) : V(s * (x - .05f), h + .05f, z); };
            for (int i = 0; i < N; i++) foreach (float o in new[] { .03f, -.03f }) { var up = V(s * o, o, 0); Face("bottom", up, at(i, false) + up, at(i + 1, false) + up, at(i + 1, true) + up, at(i, true) + up); }
        }

        // ---- the forecastle: anchors with chains, capstan, breakwater, bollards, a staff
        void Forward()
        {
            float z0 = L / 2 - .5f; foreach (int s in new[] { -1, 1 })
            {
                float z = L / 2 - L * .052f, y = Deck(z) - 1.5f, x = lines.Half(z, y); var o = V(s * .3f, .12f, 0); Vector3 at = V(s * (x + .14f), y, z); Bar("dark", at - o, at + V(s * .06f, 0, 0), .8f, 10); Bar("steel", at + V(s * .1f, .6f, .1f), at + V(s * .05f, -.75f, -.05f), .2f, 6); foreach (int k in new[] { -1, 1 }) Bar("steel", at + V(s * .1f, -.7f, 0), at + V(s * .16f, -.2f, k * .62f), .24f, 5, .1f);
                float zc = L / 2 - L * .095f; Vector3 h = Rim(z, s, .55f) + V(0, .1f, 0), c = V(s * .75f, Deck(zc) + .12f, zc); Bar("dark", h, c, .17f, 4); Bar("steel", V(c.x, c.y - .1f, c.z), V(c.x, c.y + .75f, c.z), .62f, 10, .5f);
            }
            float bw = L / 2 - L * .118f, half = Edge(bw, Deck(bw)) - .25f; foreach (int s in new[] { -1, 1 }) { Vector3 a = V(0, Deck(bw), bw + half * .55f), b = V(s * half, Deck(bw), bw); foreach (float e in new[] { .05f, -.05f }) { var o = V(0, 0, e); Face("house", V(s * .5f * e, 0, e), a + o, b + o, b + o + V(0, .5f, 0), a + o + V(0, .9f, 0)); } }
            foreach (float k in new[] { .07f, .15f, .25f }) foreach (int s in new[] { -1, 1 }) Bollard(L / 2 - L * k, s); foreach (float k in new[] { .04f, .2f, .3f }) foreach (int s in new[] { -1, 1 }) Bollard(-L / 2 + L * k, s);
            Wire("steel", V(0, Deck(z0), z0), V(0, Deck(z0) + 3.2f, z0 + .3f), .09f); Hatch(L / 2 - L * .137f, .55f, 1.1f);
        }
        void Bollard(float z, int s) { Vector3 a = Rim(z, s, .55f); if (Mathf.Abs(a.x) < .6f) return; foreach (float e in new[] { -.35f, .35f }) Bar("steel", a + V(0, 0, e), a + V(0, .55f, e), .3f, 6); }
        void Hatch(float z, float w, float l) { float y = Deck(z); Box("house", -w, w, y - .2f, y + .55f, z - l / 2, z + l / 2, null, false); }

        // ---- houses
        static Vector2[] Round(float x, float z, float w, float l, float c) { float a = w / 2, b = l / 2; c = Mathf.Min(c, Mathf.Min(a, b) * .9f); float e = c * .3f; return new[] { new Vector2(x + a, z + b - c), new Vector2(x + a - e, z + b - e), new Vector2(x + a - c, z + b), new Vector2(x - a + c, z + b), new Vector2(x - a + e, z + b - e), new Vector2(x - a, z + b - c), new Vector2(x - a, z - b + c), new Vector2(x - a + e, z - b + e), new Vector2(x - a + c, z - b), new Vector2(x + a - c, z - b), new Vector2(x + a - e, z - b + e), new Vector2(x + a, z - b + c) }; }
        /// <summary>The front of a bridge. round: half a circle; bow: broad corners cut off; box: nearly square.</summary>
        static Vector2[] Front(string how, float w, float front, float aft, float deep)
        {
            var o = new List<Vector2> { new Vector2(w / 2, aft), new Vector2(w / 2, front - deep) }; int n = how == "round" ? 8 : how == "bow" ? 2 : 1;
            if (how == "box") { o.Add(new Vector2(w / 2 - .5f, front)); o.Add(new Vector2(-w / 2 + .5f, front)); } else if (how == "bow") { o.Add(new Vector2(w * .2f, front)); o.Add(new Vector2(-w * .2f, front)); } else for (int i = 1; i < n; i++) { float a = Mathf.PI * i / n; o.Add(new Vector2(w / 2 * Mathf.Cos(a), front - deep + deep * Mathf.Sin(a))); }
            o.Add(new Vector2(-w / 2, front - deep)); o.Add(new Vector2(-w / 2, aft)); return o.ToArray();
        }
        void Walls(Vector2[] o, float y, float high, bool windows, bool eave = true)
        {
            if (windows) { float a = y + high * .46f, b = y + high * .8f; Vector2 c = Vector2.zero; foreach (Vector2 q in o) c += q / o.Length; Vector2[] i = o.Select(q => c + (q - c) * .975f).ToArray(); Prism("house", o, y, a, null, false); Prism("dark", i, a, b, null, false); foreach (Spot s in Walk(o, a, .85f)) Plate("house", s, (a + b) / 2, .17f, b - a, .005f); Prism("house", o, b, y + high, "steel", true); }
            else { Prism("house", o, y, y + high, "steel", false); Holes(o, y); }
            if (eave) { Vector2 c = Vector2.zero; foreach (Vector2 q in o) c += q / o.Length; Prism("house", o.Select(q => c + (q - c) * 1.03f).ToArray(), y + high - .1f, y + high, "steel"); }
        }
        // portholes, doors only in walls that face aft, and no porthole behind a raft
        void Holes(Vector2[] o, float y) { bool door = false; foreach (Spot s in Walk(o, y, 1.7f)) { if (s.way.z < -.7f && !door) { door = true; Plate("dark", s, y + 1.05f, .98f, 2, .03f); Plate("house", s, y + 1.05f, .8f, 1.82f, .06f); } else if (!rafts.Any(z => Mathf.Abs(s.way.x) > .7f && Mathf.Abs(s.at.z - z) < 1.5f && Mathf.Abs(y - raftsOn) < .1f)) Port(s, y + 1.55f, .2f); } }
        readonly List<float> rafts = new List<float>(); float raftsOn;
        void House(DeckItem h)
        {
            float w = F(h.w), l = F(h.l), z = F(h.z), y = F(h.foot), low = Mathf.Min(Deck(z - l / 2), Deck(z + l / 2)) - .1f, top = F(h.foot + h.h); if (w < 1 || l < .8f) return; Vector2[] o = Round(0, z, w, l, .7f);
            Prism("house", o, low, top, "steel", false); if (h.n == 1) { foreach (int s in new[] { -1, 1 }) for (float e = -l / 2 + 1; e < l / 2 - .8f; e += 1.6f) Box("steel", s > 0 ? w / 2 : -w / 2 - .12f, s > 0 ? w / 2 + .12f : -w / 2, y + .5f, y + 1.5f, z + e, z + e + .9f); return; }
            Openings(o, y, 1.5f, false); Prism("house", Round(0, z, w * 1.03f, l + .2f, .7f), top - .1f, top + .01f, "steel"); if (h.n == 2) { Rail(Round(0, z, w - .2f, l - .2f, .7f), top); Ladder(new Spot { at = V(w / 2, 0, z - l * .2f), way = Vector3.right }, y, top); Mushrooms(z, w, l, y); }
        }
        // mushroom heads of the air shafts beside a house
        void Mushrooms(float z, float w, float l, float y) { foreach (int s in new[] { -1, 1 }) foreach (float e in new[] { -.3f, .1f, .4f }) { float x = s * (w / 2 + .55f); if (Mathf.Abs(x) + .4f > Edge(z + e * l, y)) continue; Bar("house", V(x, y, z + e * l), V(x, y + .8f, z + e * l), .3f, 6); Bar("house", V(x, y + .8f, z + e * l), V(x, y + 1.05f, z + e * l), .72f, 8, .5f); } }

        // ---- bridges
        float roof, top;                                                         // the bridge's open floor; the highest solid thing on it
        void Bridge()
        {
            DeckItem b = p.bridge; float w = F(b.w), front = F(b.Fore), aft = F(b.Aft), y = F(b.foot), low = Mathf.Min(Deck(front), Deck(aft)) - .1f, l = front - aft; int n = b.n; string how = sty == "us" ? "box" : sty == "uk" || sty == "uk1" || sty == "ru" ? "bow" : "round"; float deep = how == "round" ? w * (sty == "jp" ? .42f : .5f) : how == "bow" ? 1.7f : .6f;
            Action<float, float> wings = (at, far) => { Vector2[] o = { new Vector2(w / 2 + far, at - 1.5f), new Vector2(w / 2 + far, at + 1.1f), new Vector2(-w / 2 - far, at + 1.1f), new Vector2(-w / 2 - far, at - 1.5f) }; Prism("house", o, roof - .12f, roof, "steel"); Parapet(o, roof, 1.05f); foreach (int s in new[] { -1, 1 }) foreach (float e in new[] { -1.3f, .9f }) Wire("house", V(s * (w / 2 + far - .2f), roof - .1f, at + e), V(s * w / 2, roof - 1.6f, at + e), .14f); };
            if (Old)
            {
                // a chart house with a wheelhouse, and an open bridge with canvas over it
                float k = l * .62f; Vector2[] a = Front(sty == "us1" ? "box" : "bow", w * .72f, front, front - k, w * .3f); Prism("house", a, low, y, null, false); Walls(a, y, H, false); roof = y + H; Vector2[] c = Front(sty == "us1" ? "box" : "bow", w * .78f, front + .25f, front - k * .8f, w * .32f);
                if (sty == "us1") { Walls(c, roof, H * .95f, true); roof += H * .95f; Prism("steel", c, roof - .05f, roof + .01f); Rail(c, roof); top = roof + 1; wings(front - k * .6f, 1.0f); roof += .01f; Bar("steel", V(0, roof, front - 2), V(0, roof + 1.5f, front - 2), .3f, 6); Bar("steel", V(-1.3f, roof + 1.5f, front - 2), V(1.3f, roof + 1.5f, front - 2), .24f, 6); }
                else { Prism("house", c, roof - .12f, roof, "steel"); Vector2[] w1 = Front("bow", w * .55f, front - .6f, front - k * .7f, 1); Walls(w1, roof, H * .9f, true); roof += H * .9f; Vector2[] o = Front("bow", w * .8f, front + .2f, front - k * .85f, 1.5f); Prism("house", o, roof - .1f, roof, "steel"); Parapet(o, roof, 1.15f); Posts(Front("bow", w * .6f, front - .5f, front - k * .7f, 1.2f), roof); top = roof + 1.2f; wings(front - k * .7f, .9f); Bar("steel", V(0, roof, front - 3), V(0, roof + 1.4f, front - 3), .4f, 6); Bar("steel", V(-1.6f, roof + 1.5f, front - 3), V(1.6f, roof + 1.5f, front - 3), .28f, 6); }
                Light(0, aft + l * .18f, y + H, Vector3.right); Box("house", -1, 1, low, y + H, aft, aft + l * .36f, "steel", false); return;
            }
            float half = (front - deep + aft) / 2; rafts.Add(half - 1.4f); rafts.Add(half + 1.4f); raftsOn = y; roof = y; Func<float, float, float, Vector2[]> tier = (share, ahead, back) => Front(how, w * share, front - ahead, aft + back, deep * share); Vector2[] first = tier(1, 0, 0); Prism("house", first, low, y + .01f, null, false);
            if (sty == "us")
            {
                // two closed floors, the pilot house with portholes standing back from a walk, an open bridge round the director's base
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Vector2[] up = tier(.8f, 1.1f, .6f); Walls(up, roof, H, false); foreach (Spot s in Walk(Front(how, w * .8f, front - 1.1f, front - 3.4f, .5f), 0, .8f)) if (s.way.z > -.5f) Port(s, roof + 1.55f, .24f); roof += H;
                Vector2[] open = tier(.86f, 1.0f, 2.2f); Prism("house", open, roof - .1f, roof, "steel"); Parapet(open, roof, 1.15f); Posts(tier(.6f, 1.8f, 3.5f), roof); wings(front - l * .36f, .8f); if (n > 2) { Vector2[] hut = Round(0, aft + l * .42f, w * .46f, l * .42f, .5f); Walls(hut, roof, H * .85f, false); roof += H * .85f; } Aim(0, aft + l * .42f, roof, .5f);
            }
            else if (sty == "uk")
            {
                // a broad front with cut corners, a wheelhouse, the open compass platform with its wind screen, director and range finder behind each other
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Vector2[] up = tier(.72f, .7f, l * .3f); Walls(up, roof, H, true); roof += H; Vector2[] open = tier(.86f, .2f, l * .22f); Prism("house", open, roof - .12f, roof, "steel"); Parapet(open, roof, 1.25f); Posts(tier(.55f, 1.4f, l * .5f), roof); wings(front - l * .45f, 1);
                Box("house", -.9f, .9f, roof, roof + 1.5f, aft + l * .44f, aft + l * .60f); Aim(0, aft + l * .5f, roof + 1.5f, 0); if (d.dir > 0) { Box("house", -1.3f, 1.3f, low + H, roof - .3f, aft + .3f, aft + l * .26f, "steel", false); Range(0, aft + l * .15f, roof - .3f, 1.9f); }
            }
            else if (sty == "jp")
            {
                // a tall, narrow tower, rounded in front, with a closed compass bridge; the director on a drum above it
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Walls(tier(.84f, .3f, l * .16f), roof, H * .9f, false); roof += H * .9f; if (n > 2) { Walls(tier(.8f, .2f, l * .24f), roof, H * .8f, false, false); roof += H * .8f; } Walls(tier(.84f, .05f, l * .28f), roof, H, true); wings(front - l * .38f, .6f); roof += H;
                Parapet(tier(.8f, .15f, l * .34f), roof, .6f); Bar("house", V(0, roof, front - l * .42f), V(0, roof + 1.5f, front - l * .42f), 2.2f, 12); Aim(0, front - l * .42f, roof + 1.5f, 0); Range(0, aft + l * .2f, roof - H * .3f, 1.6f); Box("house", -1.1f, 1.1f, low + H, roof - H * .3f, aft + l * .1f, aft + l * .32f, "steel", false);
            }
            else if (sty == "de")
            {
                // low and broad: a rounded front, a wheelhouse right across, an open bridge, the director on a stump and a range finder
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Walls(tier(.9f, .5f, l * .2f), roof, H, true); roof += H; Vector2[] open = tier(.94f, .25f, l * .15f); Prism("house", open, roof - .12f, roof, "steel"); Parapet(open, roof, 1.2f); wings(front - l * .42f, 1.3f); Box("house", -1.5f, 1.5f, roof, roof + 1.9f, aft + l * .3f, aft + l * .58f); Posts(tier(.6f, 1.2f, l * .62f), roof); Aim(0, aft + l * .44f, roof + 1.9f, 0); foreach (int s in new[] { -1, 1 }) Light(s * w * .32f, aft + l * .22f, roof, V(s, 0, .3f));
            }
            else if (sty == "fr")
            {
                // streamlined: round floors one on the other, each with a walk, the director high on a column
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Walls(tier(.82f, .4f, l * .15f), roof, H, false); roof += H; Vector2[] walk = tier(.95f, .05f, l * .2f); Prism("house", walk, roof - .12f, roof, "steel"); Parapet(walk, roof, 1); Walls(tier(.68f, .8f, l * .34f), roof, H, true); wings(front - l * .45f, .7f); roof += H; Rail(tier(.64f, .9f, l * .36f), roof); Bar("house", V(0, roof, front - l * .42f), V(0, roof + 1.9f, front - l * .42f), 1.9f, 12); Aim(0, front - l * .42f, roof + 1.9f, 0);
            }
            else if (sty == "ru")
            {
                // a small armored wheelhouse in front, an open bridge, and the director on a tall round column behind it
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Vector2[] con = Oval(0, front - w * .42f, w * .6f, w * .66f, 14, 2); Prism("house", con, roof, roof + H * 1.05f, "steel", false); Plates(con, roof + H * .78f); Walls(Round(0, aft + l * .36f, w * .55f, l * .42f, .5f), roof, H, false); roof += H; Vector2[] open = tier(.84f, .4f, l * .2f); Prism("house", open, roof - .12f, roof, "steel"); Parapet(open, roof, 1.15f); Posts(tier(.55f, 1.4f, l * .5f), roof); wings(front - l * .45f, .8f); float c = aft + l * .36f; Bar("house", V(0, roof, c), V(0, roof + 2.4f, c), 2.0f, 12, 1.7f); Aim(0, c, roof + 2.4f, 0);
            }
            else
            {
                // Italian: two smooth round floors and a small round wheelhouse, the director close above
                Walls(first, y, H, false); roof += H; Rail(tier(.97f, .1f, .1f), roof); Walls(tier(.76f, .5f, l * .22f), roof, H, true); roof += H; Vector2[] open = tier(.84f, .3f, l * .24f); Prism("house", open, roof - .12f, roof, "steel"); Parapet(open, roof, 1.1f); wings(front - l * .4f, .9f); Posts(tier(.55f, 1.2f, l * .6f), roof); Bar("house", V(0, roof, aft + l * .46f), V(0, roof + 1.6f, aft + l * .46f), 2.3f, 12); Aim(0, aft + l * .46f, roof + 1.6f, 0);
            }
            Ladder(new Spot { at = V(w * .3f, 0, aft), way = -Vector3.forward }, y, y + H); Ladder(new Spot { at = V(-w * .3f, 0, aft), way = -Vector3.forward }, y, y + H); if (sty != "de") foreach (int s in new[] { -1, 1 }) Light(s * w * .36f, aft + .9f, y + H, V(s, 0, 0)); foreach (int s in new[] { -1, 1 }) foreach (float e in rafts) Raft(new Spot { at = V(s * w / 2, 0, e), way = V(s, 0, 0) }, y + 1.5f);
        }
        // narrow slits of an armored house
        void Plates(Vector2[] o, float y) { foreach (Spot s in Walk(o, y, .8f)) Plate("dark", s, y, .5f, .2f, .02f); }
        void Aim(float x, float z, float y, float foot)
        {
            if (d.dir == 0) { Range(x, z, y, 1.5f); top = y + 1.6f; return; }
            if (d.dir == 1 || sty == "de" && d.dir < 2) { if (sty == "de" || sty == "fr" || sty == "it") Hood(x, z, y, 1.0f, true); else Director(x, z, y, .15f, .74f); top = y + 2.4f; return; }
            if (sty == "jp") { Bar("house", V(x, y, z), V(x, y + .5f, z), 2.2f, 12); Prism("house", Oval(x, z - .2f, 3, 3.4f, 16, 2.6f), y + .5f, y + 2.5f, "house", true, .9f); Bar("house", V(x - 2.3f, y + 1.7f, z), V(x + 2.3f, y + 1.7f, z), .5f, 8); Ends(x, y + 1.7f, z, 2.3f, .36f); top = y + 2.6f; return; }
            // the large American director: a box with the range finder's ears and a radar on its roof
            Bar("house", V(x, y, z), V(x, y + foot + .5f, z), 2.3f, 12); float a = y + foot + .4f; Prism("house", new[] { new Vector2(x + 1.45f, z - 1.6f), new Vector2(x + 1.45f, z + 1.1f), new Vector2(x + .9f, z + 1.7f), new Vector2(x - .9f, z + 1.7f), new Vector2(x - 1.45f, z + 1.1f), new Vector2(x - 1.45f, z - 1.6f) }, a, a + 2.1f, "house", true, .94f); Bar("house", V(x - 2.35f, a + 1.3f, z - .5f), V(x + 2.35f, a + 1.3f, z - .5f), .62f, 10); foreach (int s in new[] { -1, 1 }) Bar("dark", V(x + s * 2.0f, a + 1.3f, z - .1f), V(x + s * 2.0f, a + 1.3f, z - .15f), .4f, 8);
            foreach (float e in new[] { -.55f, .1f, .6f }) Face("dark", Vector3.forward, V(x + e - .18f, a + 1.2f, z + 1.68f), V(x + e + .18f, a + 1.2f, z + 1.68f), V(x + e + .18f, a + 1.5f, z + 1.66f), V(x + e - .18f, a + 1.5f, z + 1.66f)); top = a + 2.2f;
            if (d.radar > 0) { Bar("steel", V(x, a + 2, z), V(x, a + 2.6f, z), .4f, 6); for (int i = 0; i <= 8; i++) { float g = (-70 + 17.5f * i) * Mathf.Deg2Rad, g2 = g + 17.5f * Mathf.Deg2Rad; if (i == 8) break; Vector3 u = V(0, a + 3.1f + .75f * Mathf.Sin(g), z + .5f - .55f * Mathf.Cos(g)), v = V(0, a + 3.1f + .75f * Mathf.Sin(g2), z + .5f - .55f * Mathf.Cos(g2)), half = V(1.15f, 0, 0); var way = V(0, -Mathf.Sin(g), Mathf.Cos(g)); Face("steel", way, u - half, u + half, v + half, v - half); Face("steel", -way, u - half - way * .04f, u + half - way * .04f, v + half - way * .04f, v - half - way * .04f); } top = a + 4; }
        }
        void Range(float x, float z, float y, float half) { Bar("house", V(x, y, z), V(x, y + .9f, z), .7f, 10); Prism("house", Oval(x, z, 1.5f, 1.3f, 12, 3), y + .7f, y + 1.5f); Bar("house", V(x - half, y + 1.15f, z), V(x + half, y + 1.15f, z), .36f, 8); Ends(x, y + 1.15f, z, half, .3f); }
        // ---- funnels
        float FunnelTop { get { return F(p.bridgeTop) + (Old ? sty == "us1" ? 3.7f : 4.6f : sty == "it" ? 1.4f : .9f); } }
        void Funnel(DeckItem g)
        {
            float w = F(g.w), l = F(g.l), z = F(g.z), y = F(g.foot), up = FunnelTop - (g.n == 0 || sty == "us1" ? 0 : sty == "uk1" ? 2.4f : sty == "uk" ? 1.1f : .5f), high = up - y; float back = sty == "jp" ? .24f : sty == "us" ? .05f : sty == "us1" ? .03f : sty == "uk1" ? 0 : sty == "fr" ? .17f : sty == "ru" ? .13f : .11f, grow = sty == "us1" || sty == "uk1" ? .96f : sty == "jp" ? .86f : .9f, rake = -high * back; if (sty == "uk1" && g.n == 0) { l *= .72f; w *= .8f; } else if (sty == "uk1") { l *= 1.25f; w *= 1.1f; }
            if (sty == "jp" && d.fun == 1) rake *= 1.5f; Func<float, float, Vector2[]> at = (k, size) => { float e = sty == "jp" ? k * k * .6f + k * .4f : k; return Oval(0, z + rake * e, w * size * Mathf.Lerp(1, grow, k), l * size * Mathf.Lerp(1, grow, k), 18, 2.3f); };
            Prism("house", Oval(0, z, w * 1.22f, l * 1.12f, 18, 2.4f), y - .05f, y + .55f); const int N = 5; for (int i = 0; i < N; i++) { float a = i / (float)N * .86f, b = (i + 1f) / N * .86f; Slant("house", at(a, 1), Mathf.Lerp(y, up, a), at(b, 1), Mathf.Lerp(y, up, b), false); } Slant(sty == "jp" || Old ? "band" : sty == "us" ? "house" : "band", at(.86f, 1), Mathf.Lerp(y, up, .86f), at(1, 1), up, false); Slant("dark", at(1, 1), up, at(.97f, .84f), up - .35f, true);
            // the rim on top: a hood that stands out on German, French and Italian funnels, a plain lip on the others
            if (sty == "de" || sty == "fr" || sty == "it") { Slant("band", at(.93f, 1), Mathf.Lerp(y, up, .93f), at(1, 1.13f), up + .05f, false); Slant("band", at(1, 1.13f), up + .05f, at(1, .9f), up + .45f, false); Slant("dark", at(1, .9f), up + .45f, at(1, .7f), up + .2f, true); } else Prism("steel", at(.975f, 1.04f), Mathf.Lerp(y, up, .965f), Mathf.Lerp(y, up, .985f));
            if (g.n == 0 && (sty == "ru" || sty == "uk")) Prism("line", at(.7f, 1.01f), Mathf.Lerp(y, up, .68f), Mathf.Lerp(y, up, .74f));
            Trim((k, size) => at(k, size), 0, z, w, l, y, up, 0, rake, grow, Old ? .55f : .62f, true, sty == "us" || sty == "uk");
            // air intakes beside it
            if (!Old) foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 + .75f); Bar("house", V(x, y - .1f, z + l * .32f), V(x, y + 1.3f, z + l * .32f), .6f, 8); Bar("house", V(x, y + 1.3f, z + l * .1f), V(x, y + 1.3f, z + l * .32f + .55f), .85f, 8); Bar("dark", V(x, y + 1.3f, z + l * .32f + .55f), V(x, y + 1.3f, z + l * .32f + .57f), .66f, 8); }
            else foreach (int s in new[] { -1, 1 }) { float x = s * (w / 2 + .6f), zz = z - l * .5f - .5f; Bar("house", V(x, y - .1f, zz), V(x, y + 2.3f, zz), .5f, 8); Bar("house", V(x, y + 2.2f, zz - .2f), V(x, y + 2.5f, zz + .55f), .55f, 10, 1.05f); Bar("dark", V(x, y + 2.5f, zz + .56f), V(x, y + 2.5f, zz + .58f), .85f, 10); }
        }

        // ---- main guns
        Func<float, float, float, Vector3> Place(DeckItem g) { float a = g.way * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a), x = F(g.x), y = F(g.foot), z = F(g.z); return (ahead, right, up) => V(x + s * ahead + c * right, y + up, z + c * ahead - s * right); }
        /// <summary>A house whose outline from the side is o (ahead, up) and half as wide at each corner as the third figure says. open: the side between the last and the first corner is a hole.</summary>
        void Shell(Func<float, float, float, Vector3> at, float q, float[][] o, string open = null)
        {
            int n = o.Length; Vector3 mid = Vector3.zero; foreach (float[] c in o) mid += at(c[0] * q, 0, c[1] * q) / n; for (int i = 0; i < n; i++)
            {
                float[] a = o[i], b = o[(i + 1) % n]; Vector3 al = at(a[0] * q, -a[2] * q, a[1] * q), ar = at(a[0] * q, a[2] * q, a[1] * q), bl = at(b[0] * q, -b[2] * q, b[1] * q), br = at(b[0] * q, b[2] * q, b[1] * q); Face(i == n - 1 && open != null ? open : "house", (al + ar + bl + br) / 4 - mid, al, ar, br, bl);
                float half = o.Max(c => c[2]); foreach (int s in new[] { -1, 1 }) { Vector3 c = at(0, s * half * q, 1.3f * q); Face("house", c - mid, s < 0 ? al : ar, s < 0 ? bl : br, c); }
            }
        }
        void Gun(DeckItem g)
        {
            var at = Place(g); float q = F(d.mc) / 127, bore = F(d.mc) / 1000; bool two = d.mk > 1, us = DestroyerPlan.American(d); float cal = F(DestroyerPlan.Calibers(d)), len = cal * bore, lift = 1.55f * q, rise = .06f; string h = "house";
            Action<float, float> barrel = (from, b) => { Vector3 a = at(from, b, lift + from * rise), e = at(from + len * .8f, b, lift + (from + len * .8f) * rise), c = Vector3.Lerp(a, e, .42f); Bar("dark", at(from - .25f * q, b, lift + from * rise), at(from + .28f * q, b, lift + (from + .28f) * rise), bore * 3.6f, 8, bore * 2.6f); Bar("steel", a, c, bore * 2.3f, 10, bore * 1.9f); Bar("steel", c, e, bore * 1.75f, 10, bore * 1.45f); Bar("dark", e, e + (e - a).normalized * .015f, bore * .95f, 8); };
            float[] bs = two ? new[] { -.5f * q, .5f * q } : new[] { 0f }; float cy = F(g.foot); Prism("steel", Oval(F(g.x), F(g.z), (two ? 4.1f : 3.1f) * q, (two ? 4.1f : 3.1f) * q, 20, 2), cy - .05f, cy + .28f);
            if (d.enc > 0)
            {
                float w = two ? 2.25f : 1.55f, b = two ? 2.7f : 2.25f; if (us) { Shell(at, q, new[] { new[] { -b, .28f, w }, new[] { -b, 2.35f, w }, new[] { -b + .45f, 2.85f, w - .3f }, new[] { 1.1f, 2.85f, w - .3f }, new[] { b - .45f, 2.3f, w - .08f }, new[] { b - .1f, 1.0f, w }, new[] { b - .1f, .28f, w } }); foreach (float e in bs) barrel((b - .35f) * q, e); }
                else if (sty == "jp") { float k = two ? 1 : .72f; Shell(at, q, new[] { new[] { -2.7f, .28f, 1.75f * k }, new[] { -2.8f, 2.0f, 1.8f * k }, new[] { -2.3f, 2.6f, 1.5f * k }, new[] { .9f, 2.75f, 1.5f * k }, new[] { 2.0f, 2.2f, 1.7f * k }, new[] { 2.5f, 1.1f, 1.85f * k }, new[] { 2.4f, .28f, 1.85f * k } }); foreach (float e in bs) barrel(2.1f * q, e * 1.05f); }
                else { Shell(at, q, new[] { new[] { -b, .28f, w * .8f }, new[] { -b - .1f, 2.2f, w * .8f }, new[] { -b + .6f, 2.7f, w * .7f }, new[] { .7f, 2.75f, w * .8f }, new[] { 1.9f, 2.0f, w }, new[] { 2.1f, .28f, w } }); foreach (float e in bs) barrel(1.75f * q, e); }
                // a door in the back, sight hoods on the roof, steps
                Vector3 back = at(-1, 0, 0) - at(0, 0, 0); var s0 = new Spot { at = at((us ? -b : sty == "jp" ? -2.82f : -b - .11f) * q, 0, 0), way = back }; Plate("dark", s0, cy + 1.25f * q, .85f * q, 1.55f * q, .03f); Plate(h, s0, cy + 1.25f * q, .7f * q, 1.4f * q, .06f); foreach (float e in new[] { -w * .5f, w * .5f }) { Vector3 c = at(.5f * q, e * q, 2.7f * q); Bar(h, c, c + V(0, .38f * q, 0), .6f * q, 8, .45f * q); }
                return;
            }
            // open mounts behind a shield: pedestal, cradle, breech, the shield's front, roof and wings, a loading platform
            float u = two ? 1.85f : 1.2f; Bar("steel", at(0, 0, .2f), at(0, 0, 1.3f * q), (two ? 1.9f : 1.15f) * q, 12, .9f * q); foreach (float e in bs) { Bar("steel", at(-1.5f * q, e, lift - .1f * q), at(.9f * q, e, lift + .05f), .5f * q, 8); Bar("dark", at(-1.75f * q, e, lift - .12f * q), at(-1.45f * q, e, lift - .1f * q), .62f * q, 8); barrel(1.0f * q, e); }
            bool bare = Old; float deep = bare ? -.1f : sty == "uk" || sty == "de" || sty == "it" ? -1.15f : -.75f, tall = bare ? 2.0f : 2.45f;
            Action<Vector3, Vector3[]> both = (way, c) => { Vector3 o = way.normalized * .03f; Face(h, way, c.Select(x => x + o).ToArray()); Face("steel", -way, c.Select(x => x - o).ToArray()); }; Vector3 fore = at(1, 0, 0) - at(0, 0, 0), right = at(0, 1, 0) - at(0, 0, 0);
            both(fore + Vector3.up * .25f, new[] { at(1.35f * q, -u * q, .45f * q), at(1.35f * q, u * q, .45f * q), at(.95f * q, u * .92f * q, tall * q), at(.95f * q, -u * .92f * q, tall * q) });
            foreach (int s in new[] { -1, 1 }) both(right * s, bare ? new[] { at(1.35f * q, s * u * q, .45f * q), at(.95f * q, s * u * .92f * q, tall * q), at(.3f * q, s * u * 1.05f * q, tall * .9f * q), at(.5f * q, s * u * 1.1f * q, .5f * q) } : new[] { at(1.35f * q, s * u * q, .45f * q), at(.95f * q, s * u * .92f * q, tall * q), at(deep * q, s * u * q, tall * .96f * q), at(deep * .55f * q, s * u * 1.06f * q, .5f * q) });
            if (!bare) both(Vector3.up, new[] { at(.95f * q, -u * .92f * q, tall * q), at(.95f * q, u * .92f * q, tall * q), at(deep * q, u * q, tall * .96f * q), at(deep * q, -u * q, tall * .96f * q) });
            foreach (int s in new[] { -1, 1 }) { float e = (two ? 1.3f : .75f) * s; Vector3 a = at(1.29f * q, (e - .16f) * q, 1.55f * q), b = at(1.29f * q, (e + .16f) * q, 1.55f * q); Face("dark", fore, a, b, b + Vector3.up * .32f * q - fore * .02f, a + Vector3.up * .32f * q - fore * .02f); Bar("steel", at(-.3f * q, s * u * .62f * q, .28f), at(-.3f * q, s * u * .62f * q, 1.1f * q), .25f, 6); }
            Lockers(g);
        }
        // ready shells stand in lockers behind an open mount
        void Lockers(DeckItem g)
        {
            if (d.enc > 0 || g.raised) return; var at = Place(g); float q = F(d.mc) / 127, cy = F(g.foot); foreach (int s in new[] { -1, 1 }) { Vector3 c = at(-3.1f * q, s * 1.2f, 0); Box("house", c.x - .45f, c.x + .45f, cy, cy + .9f, c.z - .35f, c.z + .35f); }
        }

        // ---- torpedo tubes, resting along the middle line with their mouths aft
        void Tubes(DeckItem t)
        {
            float x = F(t.x), z = F(t.z), y = F(t.foot), one = F(d.ts) / 1000 * 1.35f, l = F(t.l), rad = F(d.ts) / 1000 * 1.2f, floor = Deck(z); int n = d.tn; float w = n * one; bool house = sty == "jp" && d.ts > 600, cab = sty == "us" || sty == "de" || sty == "fr";
            Prism("house", Oval(x, z, 2.3f, 2.3f, 18, 2), floor, y + .18f, "steel", false); Box("steel", x - w / 2 + .1f, x + w / 2 - .1f, y + .15f, y + .4f, z - l * .3f, z + l * .32f);
            for (int i = 0; i < n; i++)
            {
                float a = x + (i - (n - 1) / 2f) * one, c = y + .42f + rad / 2 + (n == 3 && i == 1 && sty == "fr" ? .3f : 0); Bar("steel", V(a, c, z - l * .44f), V(a, c, z + l * .46f), rad, 12); foreach (float e in new[] { -.3f, -.02f, .26f, .42f }) Bar("steel", V(a, c, z + l * e), V(a, c, z + l * e + .12f), rad * 1.13f, 12); Bar("dark", V(a, c, z - l * .445f), V(a, c, z - l * .44f), rad * .84f, 12); Bar("house", V(a, c, z + l * .46f), V(a, c, z + l * .475f), rad * 1.05f, 12, rad * .5f);
                // a spoon over the mouth keeps the fish level while it leaves
                for (int k = 0; k < 4; k++) { float g0 = (30 + 30 * k) * Mathf.Deg2Rad, g1 = g0 + 30 * Mathf.Deg2Rad; Vector3 u = V(Mathf.Cos(g0), Mathf.Sin(g0), 0) * rad / 2, v = V(Mathf.Cos(g1), Mathf.Sin(g1), 0) * rad / 2, o = V(a, c, z - l * .44f), e = V(0, 0, -l * .07f); Face("steel", u + v, o + u, o + v, o + v + e, o + u + e); Face("steel", -u - v, o + u * .94f, o + v * .94f, o + v * .94f + e, o + u * .94f + e); }
            }
            float up = y + .42f + rad + .05f; if (house) Prism("house", Round(x, z + l * .1f, w + .7f, l * .5f, .5f), y + .2f, up + 1.0f, "house", true, .94f); else if (cab) { Box("house", x - .75f, x + .75f, up, up + 1.15f, z + l * .02f, z + l * .2f); foreach (float e in new[] { -.4f, .4f }) Box("dark", x + e - .15f, x + e + .15f, up + .65f, up + .9f, z + l * .02f - .02f, z + l * .02f - .01f); } else { Box("steel", x - .35f, x + .35f, up, up + .5f, z + l * .05f, z + l * .15f); Bar("steel", V(x, up + .5f, z + l * .1f), V(x, up + 1, z + l * .1f), .12f, 5); Rail(new[] { new Vector2(x + .8f, z - .2f), new Vector2(x + .8f, z + 1.6f), new Vector2(x - .8f, z + 1.6f), new Vector2(x - .8f, z - .2f) }, up); }
            if (d.rl > 0) foreach (int s in new[] { -1, 1 }) { float e = s * (F(p.funnelW) / 2 + 1.75f), zz = z + l * .5f + 2.5f; if (Mathf.Abs(e) + 1 > B / 2) continue; Box("house", e - .8f, e + .8f, Deck(zz) - .05f, Deck(zz) + 1.5f, zz - l * .25f, zz + l * .55f); }
        }

        // ---- light guns
        void Small(DeckItem g)
        {
            var at = Place(g); float x = F(g.x), y = F(g.foot), z = F(g.z); bool big = g.kind == "mb"; float q = big ? g.n > 2 ? 1.9f : g.n > 1 ? 1.55f : 1.2f : g.n > 1 ? 1.0f : .8f; Vector2[] tub = Oval(x, z, 2 * q, 2 * q, 14, 2);
            if (g.raised && big) { Bar("house", V(x, Deck(z), z), V(x, y, z), 1.5f, 10); Prism("house", tub, y - .12f, y, "steel"); foreach (Spot s in Walk(tub, y, 2.6f)) Wire("house", s.at - Vector3.up * .1f - s.way * .1f, V(x, y - 1.3f, z) + s.way * .7f, .13f); } else if (g.raised) { Prism("house", tub, y - .12f, y, "steel"); Wire("house", V(x, y - .1f, z), V(x - Mathf.Sign(x) * .9f, y - 1.2f, z), .16f); }
            if (big || sty == "us") Parapet(tub, y, big ? 1.05f : .9f);
            if (!big) { Bar("steel", at(0, 0, 0), at(0, 0, 1.15f), .34f, 8, .22f); for (int i = 0; i < g.n; i++) { float b = (i - (g.n - 1) / 2f) * .3f; Bar("steel", at(-.5f, b, 1.15f), at(.35f, b, 1.35f), .16f, 6); Wire("steel", at(.3f, b, 1.34f), at(1.25f, b, 1.58f), .07f); Bar("dark", at(0, b, 1.3f), at(0, b, 1.52f), .22f, 8); } foreach (int s in new[] { -1, 1 }) { Vector3 a = at(.35f, s * .12f, .95f), e = at(.35f, s * .62f, .95f), w = at(1, 0, 0) - at(0, 0, 0), h = V(0, .85f, 0); Face("house", w, a, e, e + h, a + h); Face("house", -w, a - w * .03f, e - w * .03f, e + h - w * .03f, a + h - w * .03f); } return; }
            bool pom = sty == "uk" && g.n == 4; Bar("house", at(0, 0, 0), at(0, 0, .75f), g.n > 1 ? 1.5f : .8f, 12, g.n > 1 ? 1.2f : .5f); float half = g.n > 2 ? .95f : .6f; Func<float, float, float, float, float, float, Vector2[]> foot = (a0, a1, b0, b1, u, v) => new[] { at(a0, b0, 0), at(a0, b1, 0), at(a1, b1, 0), at(a1, b0, 0) }.Select(c => new Vector2(c.x, c.z)).ToArray();
            Prism("steel", foot(-.8f, .45f, -half, half, 0, 0), y + .75f, y + .95f); foreach (int s in new[] { -1, 1 }) { Prism("house", foot(-.45f, .5f, s * half - .05f, s * half + .05f, 0, 0), y + .9f, y + 1.65f); Bar("steel", at(-.9f, s * (half + .35f), .9f), at(-.5f, s * (half + .35f), .9f), .36f, 6); }
            for (int i = 0; i < g.n; i++) { float b = (i - (g.n - 1) / 2f) * (g.n > 2 ? .42f : .45f), lift = pom && i % 2 == 1 ? .28f : 0; if (pom) b = (i / 2 - .5f) * .6f; Prism("steel", foot(-.75f, .35f, b - .12f, b + .12f, 0, 0), y + 1.2f + lift, y + 1.5f + lift); Bar("steel", at(.3f, b, 1.4f + lift), at(.9f, b, 1.5f + lift), .17f, 8, .13f); Bar("steel", at(.9f, b, 1.5f + lift), at(pom ? 1.5f : 2.35f, b, (pom ? 1.6f : 1.78f) + lift), .11f, 6, .09f); if (!pom) Bar("dark", at(2.3f, b, 1.77f), at(2.5f, b, 1.8f), .1f, 6, .18f); else Bar("dark", at(1.5f, b, 1.6f + lift), at(1.72f, b, 1.64f + lift), .14f, 6, .2f); }
        }

        // ---- masts
        void Pole(string skin, float x, float z, float y0, float y1, float thick, float rake) { Bar(skin, V(x, y0, z), V(x, y1, z - rake), thick, 8, thick * .5f); }
        void Arm(float y, float z, float half) { Bar("steel", V(-half, y, z), V(half, y, z), .13f, 5, .13f); foreach (int s in new[] { -1, 1 }) { Wire("steel", V(s * half, y, z), V(0, y + 1.3f, z), .04f); foreach (float e in new[] { .55f, .95f }) { Bar("dark", V(s * half * e, y, z), V(s * half * e, y + .22f, z), .1f, 4); } } }
        void Masts()
        {
            float z = F(p.bridge.Aft) + (Old ? -.3f : .5f), foot = Deck(z), high = top + (Old ? 11 : sty == "us" ? 8.5f : 7.5f), rake = sty == "jp" ? 1.3f : .5f; bool legs = sty == "jp" || sty == "fr" || sty == "it" || sty == "ru" || sty == "uk" && d.radar > 0; Pole("house", 0, z, foot, high, .42f, rake); Func<float, float> back = y => z - rake * (y - foot) / (high - foot);
            if (legs) { float joint = Mathf.Lerp(foot, high, .68f); foreach (int s in new[] { -1, 1 }) Bar("house", V(s * 1.5f, foot, z - 1.5f), V(0, joint, back(joint)), .28f, 6, .22f); for (int i = 1; i < 4; i++) { float k = i * .22f; Vector3 a = Vector3.Lerp(V(-1.5f, foot, z - 1.5f), V(0, joint, back(joint)), k), b = V(-a.x, a.y, a.z); Wire("house", a, b, .1f); } }
            float crow = Mathf.Lerp(top, high, .28f); Prism("house", Oval(0, back(crow) + .1f, 1.3f, 1.3f, 10, 2), crow, crow + 1.05f, "dark"); float yard = Mathf.Lerp(top, high, .62f); Arm(yard, back(yard), 3.3f); Arm(Mathf.Lerp(top, high, .85f), back(Mathf.Lerp(top, high, .85f)), 2.0f); Halyards(-1.9f, yard, back(yard), F(p.bridge.foot) + H * 1.1f, -1.2f); Halyards(1.9f, yard, back(yard), F(p.bridge.foot) + H * 1.1f, -1.2f);
            for (float y = foot + H * 2; y < crow; y += .4f) Wire("steel", V(-.22f, y, back(y) - .24f), V(.22f, y, back(y) - .24f), .04f); foreach (int s in new[] { -1, 1 }) Wire("steel", V(0, yard - .6f, back(yard)), V(s * (B / 2 - .5f), Deck(z - 4), z - 4.5f), .05f);
            if (d.radar > 0) { float y = Mathf.Lerp(top, high, .5f); Box("steel", -.5f, .5f, y, y + .12f, back(y) - .2f, back(y) + 1.1f); Bar("house", V(0, y, back(y) + .7f), V(0, y + .9f, back(y) + .7f), .9f, 10, .5f); } if (d.radar > 1) Net(0, high + .7f, z - rake, 3.6f, 1.5f, high - .2f); else if (d.radar == 1 && sty == "de") Net(0, top + 1.6f, back(top) + .9f, 2.6f, 1.6f, top - .5f);
            // the after mast, with the aerials between both
            DeckItem last = p.Funnels.Last(); float za = d.fun > 1 || p.aft.l < 3 ? F(last.Aft) - 1.1f : F(p.aft.Fore) + .2f, ya = Deck(za), ha = Mathf.Max(FunnelTop + 2, high - (sty == "us" ? 12 : 5.5f)); if (!p.items.Any(i => i.kind == "mb" && i.x == 0 && Mathf.Abs(F(i.z) - za) < 1.8f)) { Pole("house", 0, za, ya, ha, .32f, .2f); Arm(ha - 1.2f, za - .2f, 1.8f); if (sty != "us") foreach (int s in new[] { -1, 1 }) Bar("house", V(s * 1.2f, ya, za - 1.3f), V(0, Mathf.Lerp(ya, ha, .6f), za - .12f), .2f, 5); } else ha = FunnelTop;
            foreach (int s in new[] { -1, 1 }) Wire("steel", V(s * 1.7f, yard + .1f, back(yard)), V(s * 1.5f, ha - 1.2f, za - .2f), .035f); float ze = -L / 2 + 1.4f; Wire("steel", V(0, ha - .3f, za - .2f), V(0, Deck(ze) + 3, ze), .035f); Wire("steel", V(0, Deck(ze), ze), V(0, Deck(ze) + 3.6f, ze - .5f), .1f);
            // direction finder on the after house or the bridge
            if (!Old) { float zd = F(p.aft.Fore) - .9f, yd = F(p.aft.foot + p.aft.h); if (p.aft.h > 1 && !p.items.Any(i => i.kind != "house" && Math.Abs(i.x) < 1 && Math.Abs(i.z - zd) < i.l / 2 + .7)) { Bar("steel", V(0, yd, zd), V(0, yd + 1.1f, zd), .2f, 6); for (int i = 0; i < 10; i++) { float a = i * Mathf.PI / 5, b = a + Mathf.PI / 5; Wire("steel", V(.5f * Mathf.Cos(a), yd + 1.6f + .5f * Mathf.Sin(a), zd), V(.5f * Mathf.Cos(b), yd + 1.6f + .5f * Mathf.Sin(b), zd), .07f); } } }
        }

        // ---- boats in their davits
        void Boats()
        {
            var spots = new List<float>(); DeckItem g = p.Funnels[0]; spots.Add(F(g.z) - 1.5f); spots.Add(F(p.bridge.Aft) - 2.6f); if (d.fun > 1) spots.Add(F(p.Funnels[1].z)); if (d.fun > 2) spots.Add(F(p.Funnels[2].z) - 2); spots.Add(F(p.aft.Fore) + 2.5f); int done = 0; var put = new List<float>(); foreach (float z in spots)
            {
                float l = Mathf.Min(7.2f, L * .066f), x = B / 2 - 1.15f; if (done >= ((sty == "fr" || sty == "de" || sty == "us1") && L > 90 ? 2 : 1)) break; if (p.items.Any(i => i.kind != "house" && i.kind != "bridge" && Math.Abs(i.x) + i.w / 2 > x - 1.1 && Math.Abs(i.z - z) < i.l / 2 + l / 2 + .2) || z + l / 2 > p.bridge.Aft - .1 && p.bridge.w / 2 > x - 1 || put.Any(q => Mathf.Abs(q - z) < l + .6f)) continue; done++; put.Add(z);
                foreach (int s in new[] { -1, 1 })
                {
                    float y = Deck(z) + 1.15f, px = s * x; Vector2[] low = Oval(px, z, .5f, l * .8f, 16, 2), mid = Oval(px, z, 1.7f, l * .95f, 16, 2), up = Oval(px, z, 2.0f, l, 16, 2), inn = Oval(px, z, 1.75f, l * .96f, 16, 2); Slant("house", low, y, mid, y + .55f, false); Slant("house", mid, y + .55f, up, y + 1.05f, false); Slant("steel", up, y + 1.05f, inn, y + .9f, true); Face("house", -Vector3.up, low.Select(c => V(c.x, y, c.y)).ToArray()); foreach (float e in new[] { -.25f, 0, .25f }) Box("line", px - .8f, px + .8f, y + .95f, y + 1.02f, z + e * l - .12f, z + e * l + .12f);
                    foreach (float e in new[] { -.36f, .36f }) { Vector3 a = V(s * (x - .75f), Deck(z), z + e * l), b = V(s * (x - .35f), y + 2.0f, z + e * l), c = V(s * (x + .2f), y + 2.5f, z + e * l); Bar("steel", a, b, .2f, 6, .16f); Bar("steel", b, c, .16f, 6, .12f); Wire("steel", c, V(px, y + 1, z + e * l), .05f); Box("steel", s * x - .5f, s * x + .5f, Deck(z) - .05f, y + .1f, z + e * l * .6f - .08f, z + e * l * .6f + .08f); }
                }
            }
        }

        // ---- against submarines
        void Drum(Vector3 a, bool across) { Vector3 o = across ? V(.35f, 0, 0) : V(0, .35f, 0); Bar("dark", a - o, a + o, .45f, 10); }
        void Charges()
        {
            float tail = -L / 2 + .6f; for (int i = 0; i < d.rack; i++)
            {
                float x = d.rack == 1 ? 0 : d.rack == 2 ? (i * 2 - 1) * Mathf.Min(1.9f, Edge(tail + 1, Deck(tail + 1)) - .7f) : (i - 1) * 1.7f, l = 5.2f; Func<float, float> up = z => Deck(z) + .55f + (z - tail) * .07f; foreach (int s in new[] { -1, 1 }) { Bar("steel", V(x + s * .48f, up(tail) - .28f, tail - .3f), V(x + s * .48f, up(tail + l) - .28f, tail + l), .13f, 4); Bar("steel", V(x + s * .48f, up(tail) + .42f, tail - .1f), V(x + s * .48f, up(tail + l) + .42f, tail + l), .1f, 4); for (float e = 0; e <= l; e += l / 4) Bar("steel", V(x + s * .48f, Deck(tail + e) - .05f, tail + e), V(x + s * .48f, up(tail + e) + .42f, tail + e), .1f, 4); }
                int n = Mathf.Min(10, Mathf.CeilToInt(d.dc / (float)Mathf.Max(1, d.rack))); for (int k = 0; k < n; k++) Drum(V(x, up(tail + .3f + k * .48f) - .02f, tail + .3f + k * .48f), true);
            }
            int pairs = (d.thr + 1) / 2; float z0 = F(p.aft.Aft) + 1.5f, step = pairs > 1 ? Mathf.Min(5, (F(p.aft.l) + 4) / pairs) : 0; for (int i = 0; i < d.thr; i++)
            {
                int s = i % 2 * 2 - 1; float z = z0 + i / 2 * step; Vector3 a = Rim(z, s, 1.15f), b = a + V(s * .45f, 1.0f, 0); Box("steel", a.x - .35f, a.x + .35f, a.y - .05f, a.y + .2f, z - .35f, z + .35f); Bar("steel", a + V(0, .1f, 0), b, .32f, 8); Bar("steel", b - V(0, 0, .3f), b + V(0, 0, .3f), .1f, 4); Bar("dark", b + V(s * .08f, .2f, -.35f), b + V(s * .08f, .2f, .35f), .45f, 10); Vector3 c = Rim(z + 1.35f, s, 1.0f); for (int k = 0; k < 3; k++) Drum(c + V(0, .36f, k * .5f), false); Bar("steel", c + V(-s * .3f, .05f, -.3f), c + V(-s * .3f, .05f, 1.3f), .1f, 4);
            }
            for (int i = 0; i < d.hh; i++)
            {
                // 24 spigots in four rows, each with its round-headed bomb, leaning ahead
                float x = d.hh == 1 ? 0 : i == 0 ? -2.3f : 2.3f, z = d.gf > 1 ? F(p.bridge.Fore) + 1.6f : F(p.bridge.Fore) + 1.2f, y = Deck(z); if (d.hh == 1) x = -2.4f; Box("house", x - 1.0f, x + 1.0f, y - .05f, y + .3f, z - .8f, z + .8f); for (int a = 0; a < 4; a++) for (int b = 0; b < 6; b++) { Vector3 q = V(x - .8f + .32f * b, y + .3f, z - .6f + .4f * a), e = q + V(0, .75f, .35f); Wire("steel", q, e, .07f); Bar("dark", e, e + V(0, .32f, .15f), .18f, 6); }
            }
            if (d.mine > 0) foreach (int s in new[] { -1, 1 })
                {
                    float z1 = F(p.aft.Aft) + F(p.aft.l) * .8f, x0 = -1; Vector3 was = Vector3.zero; for (float z = -L / 2 + .7f; z < z1; z += 1.5f) { float h = Deck(z), x = s * Mathf.Max(.9f, Mathf.Min(Edge(z, h) - 1.5f, B / 2 - 1.9f)); foreach (float e in new[] { -.3f, .3f }) if (x0 > 0) Bar("steel", was + V(e, 0, 0), V(x + e, h + .1f, z), .09f, 4); was = V(x, h + .1f, z); x0 = 1; }
                    for (int k = 0; k < Mathf.Min(14, d.mine / 2); k++) { float z = -L / 2 + 6.5f + k * 1.25f, h = Deck(z), x = s * Mathf.Max(.9f, Mathf.Min(Edge(z, h) - 1.5f, B / 2 - 1.9f)); if (z > z1 - 1) break; if (p.Guns.Any(g => !g.raised && g.z < 0 && Math.Abs(g.z - z) < 3 && Math.Abs(x) < g.w / 2 + .8)) continue; Box("steel", x - .4f, x + .4f, h + .1f, h + .4f, z - .4f, z + .4f); Bar("dark", V(x, h + .4f, z), V(x, h + .72f, z), .5f, 10, .86f); Bar("dark", V(x, h + .72f, z), V(x, h + 1.1f, z), .86f, 10, .4f); }
                }
        }
        void Quarterdeck()
        {
            float z = -L / 2 + (d.rack > 0 ? 7.6f : 4); Bar("steel", V(0, Deck(z), z), V(0, Deck(z) + .7f, z), .7f, 10, .55f); DeckItem last = p.Guns.LastOrDefault(g => !g.raised && g.z < 0); foreach (float e in new[] { -1.6f, 1.6f }) { float zz = z + 1.8f; if (last == null || zz < last.Aft - .6) Box("house", e - .45f, e + .45f, Deck(zz) - .05f, Deck(zz) + .5f, zz - .45f, zz + .45f); }
            if (sty == "us" || sty == "uk") foreach (int s in new[] { -1, 1 }) foreach (float k in new[] { .2f, .75f }) { float zz = Mathf.Lerp(F(p.aft.Aft), F(p.aft.Fore), k); Raft(new Spot { at = V(s * F(p.aft.w) / 2, 0, zz), way = V(s, 0, 0) }, F(p.aft.foot) + 1.45f); }
        }

        // ---- under water
        void Gear()
        {
            float size = F(d.Screw(r.T)); float[] xs = d.shafts == 1 ? new[] { 0f } : d.shafts == 2 ? new[] { -.235f, .235f } : d.shafts == 3 ? new[] { -.26f, 0, .26f } : new[] { -.33f, -.15f, .15f, .33f };
            foreach (float a in xs)
            {
                float x = a * B, z = -L * (Mathf.Abs(a) < .01f ? .44f : Mathf.Abs(a) > .3f ? .375f : .415f), y = Mathf.Max(size * .5f - .35f, f.T * .34f), root = z + L * .05f; while (root < 0 && lines.Half(root, y + .3f) < Mathf.Abs(x) + .2f) root += 1; Vector3 c = V(x, y, z); m.screws.Add(c); Bar("steel", c, V(x, y + .3f, root + 2), .42f, 8); Bar("bronze", V(x, y, z - .6f), V(x, y, z + .45f), .5f, 10, .72f);
                float over = 0; while (over < f.T && lines.Half(z + 1.3f, y + over) < Mathf.Abs(x) * .8f) over += .2f; foreach (float e in new[] { .25f, 1 }) Bar("steel", V(x, y, z + 1.2f), V(x - Mathf.Sign(x) * Mathf.Abs(x) * (1 - e) * .9f, y + over + .3f, z + 1.5f), .26f, 6); int turn = a > 0 ? 1 : -1; for (int b = 0; b < 3; b++) Blade(c, b * 120 + 20, size / 2, turn);
            }
            foreach (float x in d.rud == 1 ? new[] { 0f } : new[] { -.12f * B, .12f * B }) { float z = -L * (d.rud == 1 ? .468f : .462f), low = .25f * f.T, high = low; while (high < f.T && lines.Half(z, high) < Mathf.Abs(x) + .15f) high += .2f; high = Mathf.Max(high + .3f, low + 1.5f); float c = f.T * (d.rud == 1 ? .8f : .62f); Prism("bottom", new[] { new Vector2(x - .06f, z - c * .55f), new Vector2(x + .06f, z - c * .55f), new Vector2(x + .24f, z + c * .15f), new Vector2(x + .1f, z + c * .45f), new Vector2(x - .1f, z + c * .45f), new Vector2(x - .24f, z + c * .15f) }, low, high); }
            if (d.son > 1) Prism("steel", Oval(0, L * .32f, 1.1f, 2.2f, 14, 2), -.9f, .4f);
        }

        // ---- what others bump into: the hull in eight lengths, bridge, funnels, houses and guns as plain boxes
        void Solids()
        {
            const int N = 8; for (int i = 0; i < N; i++) { var c = new List<Vector3>(); float a = -1 + 2f * i / N, b = -1 + 2f * (i + 1) / N; foreach (float v in new[] { a, (a + b) / 2, b }) foreach (float h in new[] { 0, .12f * f.T, .45f * f.T, f.T, -1 }) foreach (int s in new[] { -1, 1 }) { float z = v * L / 2; Vector3 q = lines.On(v, h < 0 ? Deck(Mathf.Min(z, L / 2)) : h, s); q.x = s * Mathf.Max(.05f, Mathf.Abs(q.x)); c.Add(q); } m.solids.Add(c.ToArray()); }
            Action<float, float, float, float, float, float> box = (x, z, w, l, y0, y1) => m.solids.Add(new[] { y0, y1 }.SelectMany(y => new[] { V(x - w / 2, y, z - l / 2), V(x + w / 2, y, z - l / 2), V(x + w / 2, y, z + l / 2), V(x - w / 2, y, z + l / 2) }).ToArray());
            DeckItem g = p.bridge; box(0, F(g.z), F(g.w), F(g.l), F(g.foot) - .2f, roof); foreach (DeckItem h in p.Houses) if (h.l > .8) box(0, F(h.z), F(h.w), F(h.l), F(h.foot) - .2f, F(h.foot + h.h)); foreach (DeckItem h in p.Funnels) box(0, F(h.z), F(h.w), F(h.l), F(h.foot), FunnelTop); foreach (DeckItem h in p.Guns) { if (Apart(h)) continue; bool across = Mathf.Abs(h.way) == 90; box(F(h.x), F(h.z), F(across ? h.l : h.w), F(across ? h.w : h.l), F(h.foot), F(h.foot + h.h)); }
        }
    }
}
