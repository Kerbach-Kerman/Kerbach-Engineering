// The shapes of a designed submarine, made while the game runs: body, casing, tower, guns, planes, rudders and screws. Metres; x to starboard, y over the keel, z ahead.
// The watertight body is the one the rules and the water know (SubForm.cs); what stands on it is open to the sea. The looks follow the boats named in SubDesign.Styles, drawn freely after descriptions and
// main measures, not traced from any plan. Tubes, guns and the aircraft's catapult are shapes only.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class SubBuilder : ShipKit
    {
        readonly SubDesign d; readonly SubFigures r; readonly SubForm f; readonly string sty; readonly bool fair, old;      // old: of the First World War
        float deck, tip, tail, tz, tx, mid, th, tw, tl;         // deck over the keel; where bow and stern of the casing end; the tower's place, half its length and width, its height over the deck
        const float Bare = .04f;                                // between a flat marking and what it lies on
        SubBuilder(SubDesign d, SubFigures r) { this.d = d; this.r = r; f = r.form; sty = d.sty; fair = d.skin == "fair"; old = sty == "old" || sty == "e14"; }
        public static ShipModel Build(SubDesign d, SubFigures r) { return new SubBuilder(d, r).All(); }

        protected override bool RaftsOn(Vector3 way) { return false; }

        ShipModel All()
        {
            deck = m.deck = F(r.deck); tip = F(d.len) / 2 - f.shift; tail = -F(d.len) / 2 - f.shift; th = F(r.tower) - deck; mid = F(.25 + d.ph * d.Tall / 2);
            tz = f.L * (sty == "us" ? .055f : sty == "uk" ? .04f : sty == "jp" ? .06f : sty == "fr" ? .04f : .025f); tx = d.planes > 1 ? -F(d.beam) * .1f : 0;
            tl = (fair ? .085f : sty == "us" ? .062f : sty == "jp" ? .07f : sty == "fr" ? .065f : old ? .045f : .055f) * f.L; tl = Mathf.Clamp(tl, 2.2f, 8.5f); tw = Mathf.Min(F(d.beam) * (fair ? .15f : .2f), fair ? 1.15f : 1.75f);
            Body(); Casing(); DeckThings(); if (d.planes > 0) Hangar(); if (fair) Sail(); else Tower(); Guns(); Doors(); Planes(); Stern(); Solids(); return Done();
        }

        // ---- the body
        void Body()
        {
            float[] v = SubForm.Stations(54); int n = v.Length - 1; const int K = 18; var u = new List<float>(); for (int k = 0; k <= K; k++) u.Add(k / (float)K);
            foreach (int s in new[] { -1, 1 }) for (int k = 0; k < K; k++) for (int i = 0; i < n; i++)
                    {
                        Vector3 a = f.On(v[i], u[k], s), b = f.On(v[i + 1], u[k], s), c = f.On(v[i + 1], u[k + 1], s), e = f.On(v[i], u[k + 1], s); float h = (a.y + c.y) / 2; var o = new Vector3(s * .6f, h - f.top * .5f, (v[i] + v[i + 1]) * .3f); string skin = k < K / 2 ? "bottom" : "side"; if (Mathf.Abs(a.x) + Mathf.Abs(b.x) + Mathf.Abs(c.x) > .002f) Face(skin, o, a, b, c); if (Mathf.Abs(a.x) + Mathf.Abs(e.x) + Mathf.Abs(c.x) > .002f) Face(skin, o, a, c, e);
                    }
            // a bar keel, flat enough to sit on the blocks
            Prism("bottom", new[] { new Vector2(-.32f, f.Stern * .42f), new Vector2(.32f, f.Stern * .42f), new Vector2(.32f, f.Bow * .6f), new Vector2(-.32f, f.Bow * .6f) }, .0f, .3f);
        }

        /// <summary>Height of the casing's deck here: a little sheer towards the bow, falling towards the stern. The fast boats' casing bends down to a rounded nose; outside tubes lift the T class's into a hump.</summary>
        float Y(float z)
        {
            float v = z > 0 ? z / tip : z / -tail; if (v <= 0 && z <= 0 && v < 0) v = -v; if (z <= 0) return deck - f.top * (fair ? .2f : .14f) * v * v * v * v;
            if (fair) { float e = Mathf.Max(0, (v - .88f) / .12f); return deck + .1f * v * v * v - (deck - f.T) * .5f * e * e; }
            float rise = sty == "us" ? 1.15f : sty == "jp" ? 1.25f : sty == "uk" ? .6f : sty == "de" ? .45f : sty == "ru" ? .6f : sty == "fr" ? .5f : .35f, y = deck + rise * v * v * v; if (sty == "uk" && d.ext > 0) { float k = Mathf.Clamp01((v - .66f) / .14f), g = Mathf.Clamp01((1 - v) / .10f); y += .55f * k * k * (3 - 2 * k) * Mathf.Sqrt(g) - .25f * (1 - g); } return y;
        }
        /// <summary>Half the casing's width here.</summary>
        float W(float z)
        {
            float v = z > 0 ? z / tip : z / -tail, a = Mathf.Abs(v), most = F(d.beam) * (fair ? .22f : sty == "us" || sty == "jp" ? .34f : sty == "fr" ? .36f : sty == "uk" ? .30f : sty == "e14" ? .2f : .27f); if (d.form == "two") most *= .8f;
            return a >= 1 ? 0 : most * (1 - Mathf.Pow(a, v > 0 ? Full : 2.6f));
        }
        // how long the deck stays wide towards the bow: the Japanese boats flare out to it, the T class is blunt round her outside tubes
        float Full { get { return fair ? 4.5f : sty == "us" ? 4.5f : sty == "jp" ? 6 : sty == "uk" ? d.ext > 0 ? 8 : 4 : sty == "fr" ? 4 : 3.2f; } }
        float Mid(float v) { return (f.Low(v) + f.High(v)) / 2; }
        // the stem rises from the body's foremost point; each country has its own line: how far forward, how far up, 0 to 1
        float[] Line { get { switch (fair ? "fair" : sty) {
            case "fair": return new[] { .55f, .2f, .84f, .45f, .97f, .75f };            // round
            case "jp": return new[] { .1f, .38f, .32f, .7f, .64f, .89f };              // hollow, sweeping out to the deck
            case "us": return new[] { .2f, .22f, .5f, .58f, .78f, .84f };              // a round knuckle below, straight above
            case "uk": return new[] { .5f, .2f, .86f, .5f, .98f, .8f };                // blunt
            case "fr": return new[] { .45f, .3f, .75f, .62f, .92f, .86f };
            case "ru": return new[] { .12f, .25f, .42f, .6f, .72f, .84f };
            case "e14": return new[] { .6f, .25f, .9f, .55f, .99f, .82f };              // upright, rounded below
            default: return new[] { .28f, .45f, .5f, .62f, .76f, .82f }; } } }
        Vector3[] bent; Vector3[] Bend() { if (bent != null) return bent; Vector3 low = V(0, f.Low(1) + .02f, f.Bow - .06f), nose = V(0, Y(tip), tip); float[] q = Line; return bent = new[] { low, V(0, Mathf.Lerp(low.y, nose.y, q[1]), Mathf.Lerp(low.z, nose.z, q[0])), V(0, Mathf.Lerp(low.y, nose.y, q[3]), Mathf.Lerp(low.z, nose.z, q[2])), V(0, Mathf.Lerp(low.y, nose.y, q[5]), Mathf.Lerp(low.z, nose.z, q[4])), nose }; }
        float Stem(float z) { Vector3[] b = Bend(); int i = 0; while (i < b.Length - 2 && z > b[i + 1].z) i++; return Mathf.Lerp(b[i].y, b[i + 1].y, (z - b[i].z) / Mathf.Max(.01f, b[i + 1].z - b[i].z)); }
        // where the casing's side comes down onto the body
        Vector3 Foot(float z, int s)
        {
            float w = W(z) * 1.06f, v = f.V(z); if (z >= f.Bow - .001f) return V(0, Stem(z), z); if (z <= f.Stern + .001f) return V(0, Mathf.Lerp(Mid(-1), Y(tail) - .45f, (f.Stern - z) / Mathf.Max(.1f, f.Stern - tail)), z);
            float lo = Mid(v), hi = f.High(v), goal = Mathf.Min(w, f.Widest(z) * .985f); for (int i = 0; i < 18; i++) { float h = (lo + hi) / 2; if (f.Half(z, h) > goal) lo = h; else hi = h; } return V(s * goal, lo - .02f, z);
        }

        void Casing()
        {
            const int N = 64; var z = new List<float>(); foreach (float q in SubForm.Stations(N)) z.Add(Mathf.Lerp(tail, tip, (q + 1) / 2)); z.Add(f.Bow - .01f); z.Add(f.Bow); z.Add(f.Stern + .01f); foreach (Vector3 b in Bend()) if (b.z > f.Bow && b.z < tip) z.Add(b.z); z.Sort(); string top = old && !fair ? "steel" : "deck";
            for (int i = 0; i + 1 < z.Count; i++) foreach (int s in new[] { -1, 1 })
                {
                    Vector3 a = V(s * W(z[i]), Y(z[i]), z[i]), b = V(s * W(z[i + 1]), Y(z[i + 1]), z[i + 1]), p = Foot(z[i], s), q = Foot(z[i + 1], s); var o = V(s, 0, (z[i] + z[i + 1]) / (tip - tail) * .5f); Split(o, p, q, b, a);
                    // the planking keeps clear of a steel edge
                    float e = .82f; Vector3 c = V(a.x * e, a.y, a.z), g = V(b.x * e, b.y, b.z); Face("steel", Vector3.up, a, b, g); Face("steel", Vector3.up, a, g, c); Face(top, Vector3.up, c, g, V(0, g.y, g.z)); Face(top, Vector3.up, c, V(0, g.y, g.z), V(0, c.y, c.z));
                }
            // the stem, and the water's way in and out of the casing
            Vector3[] bend = Bend(); for (int i = 0; i + 1 < bend.Length; i++) { Vector3 a = bend[i], b = bend[i + 1]; float t = Mathf.Clamp01((f.T - a.y) / (b.y - a.y)); Vector3 c = Vector3.Lerp(a, b, t); if (t > 0) Bar("bottom", a, c, .14f, 6); if (t < 1) Bar("side", c, b, .14f, 6); }
            float from = f.Stern * .82f, to = f.Bow * .86f, step = sty == "us" ? 1.05f : 1.35f; int k = 0;
            for (float x = from; x < to; x += step, k++) foreach (int s in new[] { -1, 1 })
                {
                    if (W(x) < .7f) continue; if (sty == "de" && !fair && k % 9 == 8) continue; float wide = fair ? .9f : sty == "us" ? .42f : sty == "jp" ? .8f : .95f, high = sty == "us" ? .28f : .2f, at = fair ? .42f : .5f; Slot(x, wide, high, at, s); if (!fair && (sty == "de" || sty == "ru") && Mathf.Abs(x) < f.L * .34f) Slot(x + step * .5f, wide * .8f, .16f, .95f, s);
                }
        }
        // a strip of the casing's side, p and q below: the part under the water line has the bottom's paint
        void Split(Vector3 o, Vector3 p, Vector3 q, Vector3 b, Vector3 a)
        {
            var at = new[] { p, q, b, a }; foreach (bool under in new[] { true, false })
            {
                var c = new List<Vector3>(); for (int i = 0; i < 4; i++) { Vector3 u = at[i], v = at[(i + 1) % 4]; float g = u.y - f.T, h = v.y - f.T; if (under ? g <= 0 : g > 0) c.Add(u); if (g * h < 0) c.Add(Vector3.Lerp(u, v, g / (g - h))); }
                for (int i = 1; i + 1 < c.Count; i++) if (Vector3.Cross(c[i] - c[0], c[i + 1] - c[0]).sqrMagnitude > 1e-10f) Face(under ? "bottom" : "side", o, c[0], c[i], c[i + 1]);
            }
        }
        // a dark opening in the casing's side, so many metres under the deck
        void Slot(float z, float wide, float high, float down, int s)
        {
            Func<float, float, Vector3> on = (x, k) => { Vector3 a = Foot(x, s), b = V(s * W(x), Y(x), x); return Vector3.Lerp(a, b, k) + V(s * .03f, .012f, 0); }; float tall = Mathf.Max(.2f, (V(s * W(z), Y(z), z) - Foot(z, s)).magnitude), h = Mathf.Min(.42f, high / tall / 2), at = Mathf.Clamp(1 - down / tall, h + .05f, .93f - h);
            Face("dark", V(s, .2f, 0), on(z - wide / 2, at - h), on(z + wide / 2, at - h), on(z + wide / 2, at + h), on(z - wide / 2, at + h));
        }

        // ---- on deck
        void Hatch(float x, float z, float w, float l) { float y = Y(z); Prism("steel", Oval(x, z, w, l, 10, 5), y, y + .09f, null, false); Bar("steel", V(x - w * .3f, y + .16f, z), V(x + w * .3f, y + .16f, z), .06f, 4); }
        void DeckThings()
        {
            float gz = tz + tl + GunGap(); foreach (float q in new[] { .34f, .52f }) { float z = f.Bow * q; if (Mathf.Abs(z - gz) > 3 && Clear(z)) Hatch(0, z, .8f, .8f); } foreach (float q in new[] { .30f, .52f }) { float z = f.Stern * q; if (Clear(z)) Hatch(0, z, .8f, .8f); }
            if (d.bow > 0 && Clear(f.Bow * .43f) && Mathf.Abs(f.Bow * .43f - gz) > 3.5f) Hatch(0, f.Bow * .43f, .75f, 2.6f);      // slanted: torpedoes go in here
            foreach (float q in new[] { .9f, .74f, -.5f, -.72f }) { float z = q > 0 ? q * tip : -q * tail; foreach (int s in new[] { -1, 1 }) { float x = s * W(z) * .68f, y = Y(z); if (W(z) < .35f || !Clear(z)) continue; foreach (float e in new[] { -.22f, .22f }) Bar("steel", V(x, y, z + e), V(x, y + .3f, z + e), .17f, 8); Box("steel", x - .14f, x + .14f, y, y + .05f, z - .42f, z + .42f); } }
            if (!fair) { float z = f.Bow * .8f; Bar("steel", V(0, Y(z), z), V(0, Y(z) + .38f, z), .38f, 10); Bar("steel", V(0, Y(z) + .38f, z), V(0, Y(z) + .46f, z), .5f, 10); }      // capstan
            // anchor in its pocket, starboard
            float az = f.Bow * .84f; Vector3 p = Foot(az, 1); Vector3 t = V(W(az), Y(az), az); Vector3 c = Vector3.Lerp(p, t, .35f) + V(.07f, 0, 0); Bar("dark", c + V(0, -.45f, 0), c + V(0, .45f, .05f), .12f, 6); Bar("dark", c + V(0, -.42f, -.38f), c + V(0, -.42f, .38f), .14f, 6);
            if (sty == "old") { Vector3 n = V(0, Y(tip * .985f), tip * .985f); Bar("steel", n + V(0, -.1f, -2.4f), n + V(0, 1.15f, .15f), .1f, 4); for (int i = 0; i < 6; i++) { float k = .25f + .13f * i; Vector3 a = Vector3.Lerp(n + V(0, -.1f, -2.4f), n + V(0, 1.15f, .15f), k); Face("steel", Vector3.right, a, a + V(0, .05f, .34f), a + V(0, .26f, .1f)); Face("steel", -Vector3.right, a, a + V(0, .05f, .34f), a + V(0, .26f, .1f)); } }      // net cutter
            // wires from bow and stern to the tower guide nets and mines past her, and carry the radio
            if (!fair) { float up = deck + th * (sty == "us" ? 1.3f : 1.02f); foreach (int s in sty == "de" || old ? new[] { -1, 1 } : new[] { 0 }) { Wires(V(tx + s * tw * .55f, up, tz - tl * .55f), V(0, Y(tail * .93f) + .1f, tail * .93f)); } if (sty != "us" && d.planes == 0) Wires(V(tx, up, tz + tl * .5f), V(0, Y(tip * .95f) + .1f, tip * .95f)); }
        }
        void Wires(Vector3 a, Vector3 b) { const int N = 6; Vector3 last = a; for (int i = 1; i <= N; i++) { float k = i / (float)N; Vector3 p = Vector3.Lerp(a, b, k) - Vector3.up * (4 * k * (1 - k) * .22f); Wire("steel", last, p, .045f); last = p; } foreach (float k in new[] { .06f, .09f, .93f }) { Vector3 p = Vector3.Lerp(a, b, k) - Vector3.up * (4 * k * (1 - k) * .22f); Bar("dark", p - (b - a).normalized * .14f, p + (b - a).normalized * .14f, .13f, 6); } }
        float GunGap() { return d.gun > 150 ? 7.5f : d.planes > 0 && sty == "jp" ? 3 : 3.1f + F(d.gun) * .006f; }
        bool Clear(float z) { if (z > tz - tl * 1.3f && z < tz + tl * 1.15f) return false; if (d.planes == 0) return true; float a, b; HangarAt(out a, out b); return z < a - 1 || z > b + 1 && (sty == "fr" || z < b); }

        // ---- the tower: an oval wall with an open bridge
        Vector2[] Ring(float z0, float z1, float half, float power = 2.2f, int n = 22) { return Oval(tx, tz + (z0 + z1) / 2, half * 2, z1 - z0, n, power); }
        // an open bridge: the wall goes on up as a parapet round a floor
        void Bridge(Vector2[] o, float y, float wall, string floor = "deck") { Prism("house", o, deck - .4f, y, floor, false); Parapet(o, y, wall); }
        void Lip(Vector2[] o, float y, float wide, float high) { Vector2 c = Vector2.zero; foreach (Vector2 p in o) c += p / o.Length; Vector2[] q = o.Select(p => p + (p - c).normalized * wide).ToArray(); Slant("house", o, y - high, q, y, false); Slant("house", q, y, o, y + .05f, false); }
        void Scope(float x, float z, float y, float up, float thick, bool eye = true) { Bar("steel", V(x, y, z), V(x, y + up * .45f, z), thick * 2.1f, 10, thick * 1.7f); Bar("steel", V(x, y + up * .45f, z), V(x, y + up, z), thick, 8, thick * .6f); if (eye) { Bar("steel", V(x, y + up, z), V(x, y + up + .22f, z), thick * .8f, 8); Face("dark", Vector3.forward, V(x - .05f, y + up + .06f, z + thick * .42f), V(x + .05f, y + up + .06f, z + thick * .42f), V(x + .05f, y + up + .17f, z + thick * .42f), V(x - .05f, y + up + .17f, z + thick * .42f)); } }
        void Platform(float z0, float z1, float half, float y, bool rail, bool wall = false) { Vector2[] o = Ring(z0, z1, half, 2.6f); Prism("house", o, y - .12f, y, "deck"); if (rail) Rail(Ring(z0 + .08f, z1 - .08f, half - .08f, 2.6f), y); if (wall) Parapet(o, y, .8f); }
        void Aerial(float x, float z, float y, float w, float h) { Bar("steel", V(x, y, z), V(x, y + .9f, z), .12f, 6); float c = y + .9f + h / 2; for (int i = 0; i <= 4; i++) { float e = c - h / 2 + h * i / 4; Wire("steel", V(x - w / 2, e, z), V(x + w / 2, e, z), .05f); } for (int i = 0; i <= 5; i++) { float e = x - w / 2 + w * i / 5; Wire("steel", V(e, c - h / 2, z), V(e, c + h / 2, z), .05f); } }
        void Snort(float x, float z, float y, float up) { Bar("steel", V(x, y, z), V(x, y + up, z), .34f, 10); Bar("steel", V(x, y + up, z), V(x, y + up + .55f, z), .62f, 10, .5f); Bar("steel", V(x, y + up * .8f, z), V(x, y + up * .8f - .2f, z - .75f), .28f, 8); }

        void Tower()
        {
            float y = deck + th; const float Wall = 1.15f; float floor = y - Wall;
            switch (sty)
            {
                case "us":
                    {
                        // a long low base, the bridge cut down to a small shield, guns on the platforms before and behind it, and the periscope shears over all
                        float low = deck + th * .45f; Prism("house", Ring(-tl, tl, tw, 2.3f), deck - .5f, low, "deck", false); Rail(Ring(-tl + .1f, -tl * .12f, tw - .1f, 2.6f), low); Vector2[] o = Ring(-tl * .2f, tl * .6f, tw * .84f, 2.3f); Prism("house", o, low, floor, "deck", false); Parapet(o, floor, Wall); Ports(Ring(tl * .0f, tl * .605f, tw * .85f, 2.3f), floor - .5f, .9f);
                        Lip(Ring(tl * .1f, tl * .62f, tw * .85f, 2.3f), y, .14f, .2f); foreach (int s in new[] { 0, 1 }) { float z = tz + tl * (.02f - .22f * s); Bar("house", V(tx, low, z), V(tx, y + 2.1f, z), .85f, 12, .5f); Scope(tx, z, y + 2, 2.3f + .5f * s, .2f); foreach (int q in new[] { -1, 1 }) Bar("steel", V(tx + q * .75f, low, z), V(tx + q * .2f, y + 1.9f, z), .13f, 5); }
                        Prism("steel", Oval(tx, tz - tl * .09f, 1.9f, 1.2f, 12, 2.4f), y + .85f, y + .93f); Rail(Oval(tx, tz - tl * .09f, 1.85f, 1.15f, 12, 2.4f), y + .93f); if (d.radar > 0) { Aerial(tx, tz - tl * .42f, y + 1.1f, 1.5f, .55f); Bar("steel", V(tx, low, tz - tl * .42f), V(tx, y + 1.1f, tz - tl * .42f), .3f, 8, .2f); Bar("steel", V(tx, y + 1, tz - tl * .31f), V(tx, y + 4.1f, tz - tl * .31f), .14f, 6, .08f); } break;
                    }
                case "uk":
                    {
                        // smooth fronted, the gun high up before the bridge behind a breastwork, two thick standards for the periscopes
                        Vector2[] foot = Ring(-tl, tl * .85f, tw, 2.2f), o = Ring(-tl * .55f, tl * .6f, tw * .88f, 2.3f); Prism("house", foot, deck - .5f, deck + th * .5f, "deck", false); Prism("house", o, deck + th * .5f, floor, "deck", false); Parapet(o, floor, Wall); Lip(Ring(tl * .0f, tl * .62f, tw * .9f, 2.2f), y, .18f, .3f); Openings(Ring(-tl * 1.005f, tl * .86f, tw * 1.012f, 2.2f), deck, 1.2f, false);
                        Rail(Ring(-tl * .95f, -tl * .5f, tw * .9f, 2.6f), deck + th * .5f); foreach (int s in new[] { 0, 1 }) { float z = tz - tl * (.02f + .24f * s); Bar("house", V(tx, floor, z), V(tx, y + 1.5f, z), .7f, 12, .55f); Scope(tx, z, y + 1.4f, 2.2f + .6f * s, .2f); } if (d.radar > 0) { Bar("steel", V(tx, floor, tz - tl * .42f), V(tx, y + 2.4f, tz - tl * .42f), .22f, 8); Aerial(tx, tz - tl * .42f, y + 1.9f, 1.1f, .5f); } break;
                    }
                case "jp":
                    {
                        // broad and rounded, windows round the front of the bridge
                        Vector2[] o = Ring(-tl, tl * .8f, tw, 2.2f), up = Ring(-tl * .45f, tl * .68f, tw * .92f, 2.3f); Prism("house", o, deck - .5f, deck + th * .55f, "deck", false); Prism("house", up, deck + th * .55f, floor, "deck", false); Parapet(up, floor, Wall); Panes(Ring(0, tl * .69f, tw * .93f, 2.3f), floor + .5f, floor + .95f); foreach (Spot s in Walk(Ring(-tl * .1f, tl * .68f, tw * .92f, 2.3f), 0, .75f)) if (s.way.z > .1f) Plate("dark", s, floor + .73f, .5f, .4f, .04f);
                        Lip(Ring(-tl * .1f, tl * .7f, tw * .93f, 2.3f), y, .12f, .15f); Rail(Ring(-tl * .97f, -tl * .4f, tw * .94f, 2.5f), deck + th * .55f); foreach (int s in new[] { 0, 1 }) Scope(tx, tz - tl * (.02f + .2f * s), floor, 3.4f + .5f * s, .24f); foreach (int s in new[] { -1, 1 }) { Vector3 p = V(tx + s * tw * .45f, floor, tz + tl * .28f); Bar("steel", p, p + V(0, 1.35f, 0), .2f, 6); Bar("dark", p + V(0, 1.45f, -.35f), p + V(0, 1.5f, .35f), .3f, 6); } if (d.radar > 0) Aerial(tx, tz - tl * .4f, y + .2f, 1.3f, .6f); break;
                    }
                case "fr":
                    {
                        Vector2[] o = Ring(-tl, tl, tw * 1.12f, 2.1f), up = Ring(-tl * .2f, tl * .72f, tw, 2.3f); Prism("house", o, deck - .5f, deck + th * .6f, "deck", false); Prism("house", up, deck + th * .6f, floor, "deck", false); Parapet(up, floor, Wall); Lip(Ring(tl * .1f, tl * .74f, tw * 1.02f, 2.2f), y, .15f, .2f); Openings(Ring(-tl * 1.005f, tl * 1.005f, tw * 1.13f, 2.1f), deck, 1.3f, false);
                        Rail(Ring(-tl * .96f, -tl * .15f, tw * 1.05f, 2.4f), deck + th * .6f); foreach (int s in new[] { 0, 1 }) Scope(tx, tz + tl * (.16f - .2f * s), floor, 3.8f + .5f * s, .26f); Bar("steel", V(tx, deck + th * .6f, tz - tl * .45f), V(tx, y + 3.2f, tz - tl * .45f), .2f, 6, .1f); break;
                    }
                case "ru":
                    {
                        Vector2[] o = Ring(-tl, tl, tw, 2.1f), up = Ring(-tl * .35f, tl * .66f, tw * .9f, 2.3f); Prism("house", o, deck - .5f, deck + th * .52f, "deck", false); Prism("house", up, deck + th * .52f, floor, "deck", false); Parapet(up, floor, Wall); Rail(Ring(-tl * .97f, -tl * .3f, tw * .94f, 2.5f), deck + th * .52f); Rail(Ring(tl * .5f, tl * .97f, tw * .8f, 2.4f), deck + th * .52f); Lip(Ring(tl * .0f, tl * .68f, tw * .92f, 2.3f), y, .2f, .25f);
                        Ports(Ring(-tl * .2f, tl * .67f, tw * .905f, 2.3f), floor - .55f, 1.1f); foreach (int s in new[] { 0, 1 }) Scope(tx, tz + tl * (.02f - .22f * s), floor, 3 + .4f * s, .22f); break;
                    }
                case "old":
                    {
                        // small and plain, with a canvas screen on rails
                        Vector2[] o = Ring(-tl * .75f, tl * .85f, tw * .8f, 2); Prism("house", o, deck - .4f, floor, "steel", false); Platform(-tl * 1.15f, tl * .9f, tw * .92f, floor + .06f, true); Parapet(Ring(tl * .0f, tl * .92f, tw * .93f, 2.2f), floor + .06f, 1.05f); Ports(Ring(-tl * .75f, tl * .855f, tw * .803f, 2), floor - .6f, 1.3f); foreach (int s in new[] { 0, 1 }) Scope(tx, tz + tl * (.12f - .3f * s), floor, 3.3f - .5f * s, .18f);
                        Bar("steel", V(tx, floor, tz + tl * .6f), V(tx, floor + 1.3f, tz + tl * .6f), .24f, 8); break;
                    }
                case "e14":
                    {
                        // the E class: a low, round conning tower inside a long light bridge deck on posts, a canvas screen only in front, two stout standards for the periscopes
                        float low = deck + (floor - deck) * .8f; Vector2[] o = Ring(-tl * .5f, tl * .55f, tw * .72f, 2); Prism("house", o, deck - .4f, low, "steel", false); Prism("house", Ring(-tl * .9f, tl * 1.0f, tw * .98f, 2.3f), deck - .4f, deck + .55f, "steel", false);
                        Platform(-tl * 1.35f, tl * .72f, tw * .8f, low + .05f, true); foreach (int s in new[] { -1, 1 }) foreach (float q in new[] { -1.15f, -.8f }) Bar("steel", V(tx + s * tw * .5f, deck - .1f, tz + tl * q), V(tx + s * tw * .5f, low, tz + tl * q), .09f, 5); Vector2[] w = Ring(-tl * .05f, tl * .74f, tw * .82f, 2.1f); Parapet(w, low + .05f, 1.05f);
                        foreach (int s in new[] { 0, 1 }) { float z = tz + tl * (.16f - .42f * s); Bar("house", V(tx, low, z), V(tx, low + 1.9f, z), .5f, 10, .36f); Scope(tx, z, low + 1.8f, 2.4f - .5f * s, .17f); } Ports(Ring(-tl * .5f, tl * .555f, tw * .723f, 2), low - .5f, 1.4f);
                        Bar("steel", V(tx + .3f, low, tz + tl * .62f), V(tx + .3f, low + 1.25f, tz + tl * .62f), .24f, 8); Bar("steel", V(tx, low, tz - tl * 1.25f), V(tx, low + 3.4f, tz - tl * 1.25f), .09f, 5, .05f); break;
                    }
                default:
                    {
                        // the German boats of 1941: a slim oval with a lip half way up and one at the top, which throw the spray aside, and the winter garden for the gun behind
                        Vector2[] o = Ring(-tl * .5f, tl * .72f, tw * .92f, 2.1f); Bridge(o, floor, Wall); Lip(Ring(-tl * .1f, tl * .725f, tw * .925f, 2.1f), deck + th * .55f, .22f, .22f); Lip(Ring(-tl * .3f, tl * .73f, tw * .93f, 2.1f), y, .16f, .16f); Platform(-tl * 1.25f, -tl * .38f, tw * .95f, floor, true); foreach (int s in new[] { -1, 1 }) { Bar("house", V(tx + s * tw * .5f, deck - .1f, tz - tl * .95f), V(tx + s * tw * .5f, floor - .1f, tz - tl * .95f), .14f, 6); }
                        Prism("house", Oval(tx, tz + tl * .74f, .8f, .9f, 12, 2.2f), deck - .2f, deck + .95f); Slant("house", Ring(-tl * .9f, -tl * .2f, tw * .7f, 2.2f), deck - .2f, Ring(-tl * .8f, -tl * .2f, tw * .6f, 2.2f), floor - .12f, false);      // the compass under its bulge; air shafts
                        Scope(tx, tz + tl * .12f, floor, 2.6f, .2f); Scope(tx, tz - tl * .16f, floor, 2.2f, .18f); Bar("steel", V(tx, floor, tz + tl * .4f), V(tx, floor + 1.25f, tz + tl * .4f), .22f, 8); Bar("dark", V(tx - .2f, floor + 1.38f, tz + tl * .4f), V(tx + .2f, floor + 1.38f, tz + tl * .4f), .2f, 6); foreach (int s in new[] { -1, 1 }) Ladder(new Spot { at = V(tx + s * tw * .8f, 0, tz - tl * .3f), way = V(s, 0, 0) }, deck, floor + .9f); break;
                    }
            }
            if (d.snork > 0) Snort(tx + tw * .55f, tz - tl * .3f, floor, 3.2f); Lights(floor);
        }
        void Lights(float y) { Bar("steel", V(tx, deck + th * .4f, tz - tl * .5f), V(tx, y + 1.27f, tz - tl * .5f), .07f, 5); Bar("line", V(tx, y + 1.25f, tz - tl * .5f), V(tx, y + 1.4f, tz - tl * .5f), .14f, 6); }

        // the closed, streamlined tower of the fast boats
        void Sail()
        {
            float y = deck + th; Func<float, float, Vector2[]> at = (k, wide) => Leaf(tz - tl + .35f * k, tz + tl - .2f * k, tw * wide); Slant("house", at(0, 1.12f), deck - .4f, at(.3f, 1), deck + th * .2f, false); Slant("house", at(.3f, 1), deck + th * .2f, at(1, .93f), y - .25f, false); Slant("house", at(1, .93f), y - .25f, at(1.6f, .72f), y, true, "steel");
            bool us = sty == "us"; // openings of the bridge on top, with a low glass before them
            foreach (float q in us ? new[] { .62f } : new[] { .42f, .1f }) { Prism("dark", Oval(tx, tz + tl * q, tw * .95f, 1.15f, 12, 3), y - .02f, y + Bare, null, false); Parapet(Oval(tx, tz + tl * q, tw * 1.0f, 1.25f, 12, 3), y, .14f); Slant("house", Oval(tx, tz + tl * q + .72f, tw * .9f, .1f, 8, 3), y, Oval(tx, tz + tl * q + .82f, tw * .7f, .06f, 8, 3), y + .34f, true); }
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float z = tz + tl * (.55f - .5f * i); float x = Side(z) * .99f; for (int k = 0; k < 3; k++) { float h = deck + .55f + k * th * .24f; Face("dark", V(s, 0, 0), V(tx + s * (x + .03f), h, z - .17f), V(tx + s * (x + .03f), h, z + .17f), V(tx + s * (x + .03f), h + .16f, z + .17f), V(tx + s * (x + .03f), h + .16f, z - .17f)); } }
            if (d.lb > 1 && !us) foreach (float q in new[] { .8f, -.72f }) { float z = tz + tl * q; Bar("house", V(tx, y - .6f, z), V(tx, y + .32f, z), tw * 1.35f, 14, tw * 1.15f); Bar("house", V(tx, y + .32f, z), V(tx, y + .5f, z), tw * 1.15f, 14, tw * .6f); foreach (int s in new[] { -1, 1 }) Bar("steel", V(tx + s * .25f, y + .15f, z + Mathf.Sign(q) * .5f), V(tx + s * .25f, y + .3f, z + Mathf.Sign(q) * 2), .09f, 6); }
            Scope(tx, tz - tl * .1f, y - .1f, 2.6f, .2f); Scope(tx, tz - tl * .26f, y - .1f, 2.1f, .19f); if (d.snork > 0) Snort(tx, tz - tl * .45f, y - .1f, 1.9f); if (d.radar > 0) { Bar("steel", V(tx, y - .1f, tz + tl * (us ? .2f : -.58f)), V(tx, y + .6f, tz + tl * (us ? .2f : -.58f)), .2f, 8); Aerial(tx, tz + tl * (us ? .2f : -.58f), y + .3f, 1, .5f); } Bar("steel", V(tx - tw * .4f, y - .1f, tz - tl * .62f), V(tx - tw * .4f, y + 3.4f, tz - tl * .62f), .08f, 5, .03f);
            if (us) { foreach (int s in new[] { -1, 1 }) Fin("house", V(tx + s * Side(tz + tl * .55f) * .9f, deck + th * .55f, tz + tl * .55f), V(s, 0, 0), .0f, 0, 0, .1f); }
        }
        Vector2[] Leaf(float z0, float z1, float half)
        {
            const int N = 12; var o = new List<Vector2>(); Func<float, float> w = k => half * Mathf.Min(1, Mathf.Pow(k / .28f, .55f)) * Mathf.Min(1, Mathf.Pow((1 - k) / .55f, .8f)); for (int i = 0; i <= N; i++) { float k = (1 - Mathf.Cos(Mathf.PI * i / N)) / 2; o.Add(new Vector2(tx + Mathf.Max(.03f, w(k)), Mathf.Lerp(z1, z0, k))); } for (int i = N; i >= 0; i--) { float k = (1 - Mathf.Cos(Mathf.PI * i / N)) / 2; o.Add(new Vector2(tx - Mathf.Max(.03f, w(k)), Mathf.Lerp(z1, z0, k))); } return o.ToArray();
        }
        float Side(float z) { float k = Mathf.Clamp01((tz + tl - z) / (2 * tl)); return tw * Mathf.Min(1, Mathf.Pow(k / .28f, .55f)) * Mathf.Min(1, Mathf.Pow((1 - k) / .55f, .8f)); }

        // ---- guns: shapes only
        void Guns()
        {
            float q = F(d.gun); if (d.guns > 0)
            {
                if (q > 150) Turret(tz + tl + 5.2f, q); else
                {
                    bool aft = d.planes > 0 && sty == "jp"; float ahead = tz + tl * (sty == "de" || old ? .75f : 1) + GunGap(), astern = tz - tl * 1.25f - GunGap(); if (aft) { float from, to; HangarAt(out from, out to); astern = Mathf.Min(astern, from - 5f); } float first = aft ? astern : ahead; bool high = sty == "uk"; if (high) { first = tz + tl * .85f + 1.3f; Prism("house", Oval(0, first, tw * 1.9f, 3.4f, 16, 2.2f), deck - .4f, deck + 1.1f, "deck", false); Parapet(Oval(0, first, tw * 1.9f, 3.4f, 16, 2.2f), deck + 1.1f, .55f); }
                    DeckGun(V(0, high ? deck + 1.1f : Y(first), first), q, aft ? 180 : 0, 0); if (d.guns > 1) { float z = aft ? astern - 4 : astern; DeckGun(V(0, Y(z), z), q, 180, 0); }
                }
            }
            if (fair) return; float y = deck + th - 1.15f; var place = new List<Vector3>(); float low = sty == "us" ? deck + th * .45f : sty == "uk" ? deck + th * .5f : sty == "jp" ? deck + th * .55f : sty == "fr" ? deck + th * .6f : sty == "ru" ? deck + th * .52f : y;
            float back = sty == "de" ? -.85f : old ? -.9f : -.72f; place.Add(V(tx, low, tz + tl * back)); if (sty == "us" || sty == "ru") place.Add(V(tx, low, tz + tl * .74f)); if (sty == "fr" || sty == "jp") { place.Add(V(tx - .8f, low, tz - tl * .55f)); place.Add(V(tx + .8f, low, tz - tl * .55f)); }
            place.Add(V(0, Y(tz - tl * 1.6f), tz - tl * 1.6f)); place.Add(V(0, Y(tz - tl * 2.1f), tz - tl * 2.1f)); if (d.planes == 0) place.Add(V(0, Y(tz + tl * 1.35f), tz + tl * 1.35f)); int n = 0; for (int i = 0; i < d.mb && n < place.Count; i += 2) { DeckGun(place[n], 40, place[n].z < tz ? 180 : 0, 0, Mathf.Min(2, d.mb - i)); n++; }
            for (int i = 0; i < d.lb && n < place.Count; i += 2) { int two = Mathf.Min(2, d.lb - i); DeckGun(place[n], 20, place[n].z < tz ? 180 : 0, two > 1 ? 0 : 2, two); n++; }
        }
        // a gun on a post: cradle, barrel with its recoil cylinder, wheels for the layers; shield: 1 before a large one, 2 the small plate of a light one
        void DeckGun(Vector3 at, float mm, float way, int shield, int barrels = 1)
        {
            float q = mm / 88, w = way * Mathf.Deg2Rad, s = Mathf.Sin(w), c = Mathf.Cos(w); bool light = mm < 60; float high = light ? 1.15f : .95f + .25f * q, len = mm / 1000 * (light ? 62 : 46), tilt = .12f; Func<float, float, float, Vector3> p = (a, b, up) => V(at.x + s * a + c * b, at.y + up, at.z + c * a - s * b); Func<float, float, float, Vector3> on = (a, b, up) => p(a * Mathf.Cos(tilt) - up * Mathf.Sin(tilt), b, high + a * Mathf.Sin(tilt) + up * Mathf.Cos(tilt));
            if (!light) { Bar("steel", p(0, 0, 0), p(0, 0, .12f), 1.5f * q, 14); } Bar("house", p(0, 0, 0), p(0, 0, high - .12f * q), light ? .42f : .95f * q, 12, light ? .22f : .6f * q); float g = light ? .13f : 0; for (int i = 0; i < barrels; i++)
            {
                float b = barrels > 1 ? (i * 2 - 1) * Mathf.Max(.11f, mm / 1000 * 2.3f) : 0; float d_ = mm / 1000; Bar("steel", on(-len * .18f, b, g), on(len * .3f, b, g), d_ * (light ? 2.4f : 2.9f), 8); Bar("steel", on(len * .3f, b, g), on(len * .82f, b, g), d_ * (light ? 1.5f : 1.9f), 8, d_ * 1.45f); Bar("dark", on(len * .82f, b, g), on(len * .822f, b, g), d_ * .9f, 8); if (!light) { Bar("steel", on(-len * .05f, b, g - d_ * 2.1f), on(len * .26f, b, g - d_ * 2.1f), d_ * 1.3f, 6); Box_(p, on, len, q); } else Bar("dark", on(-.02f, b, g + .1f), on(-.02f, b, g + .28f), .16f, 8);
            }
            if (shield == 1) { Func<float, float, Vector3> sh = (b, up) => p(.75f * q - Mathf.Abs(b) * .25f, b, up); foreach (int k in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Face("house", V(s, 0, c) * e, sh(k * .16f * q, .45f * q), sh(k * 1.05f * q, .45f * q), sh(k * .95f * q, high + .8f * q), sh(k * .16f * q, high + .8f * q)); }
            if (shield == 2) foreach (int k in new[] { -1, 1 }) foreach (int e in new[] { 0, 1 }) { float u = e * .03f; Face("house", V(s, 0, c) * (1 - 2 * e), p(.35f - u, k * .09f, high - .35f), p(.28f - u, k * .48f, high - .3f), p(.28f - u, k * .44f, high + .5f), p(.35f - u, k * .09f, high + .5f)); } if (light) foreach (int k in new[] { -1, 1 }) Bar("steel", p(-.55f, k * .2f, high - .15f), p(-.1f, k * .1f, high + .05f), .06f, 5);
        }
        void Box_(Func<float, float, float, Vector3> p, Func<float, float, float, Vector3> on, float len, float q)
        {
            foreach (int k in new[] { -1, 1 }) { Bar("house", p(-.25f * q, k * .32f * q, .55f), on(0, k * .32f * q, 0), .2f * q, 6); Bar("steel", on(.1f, k * .45f * q, .05f), on(.1f, k * .52f * q, .05f), .36f * q, 10); Bar("dark", on(.0f, k * .48f * q, .24f * q), on(.35f, k * .48f * q, .24f * q), .11f * q, 6); } Bar("steel", on(-len * .18f, 0, 0), on(-len * .22f, 0, 0), .36f * q, 8);
        }
        // a turret that keeps the water out, two barrels
        void Turret(float z, float mm)
        {
            float q = mm / 203, y = Y(z) + .9f * q, w = 2.6f * q; Prism("house", Oval(0, z, w * 1.9f, w * 2, 22, 2), deck - .5f, y, null, false); Vector2[] o = { new Vector2(-w * .8f, z - 3.1f * q), new Vector2(w * .8f, z - 3.1f * q), new Vector2(w, z - 1.2f * q), new Vector2(w, z + 1.2f * q), new Vector2(w * .62f, z + 3 * q), new Vector2(-w * .62f, z + 3 * q), new Vector2(-w, z + 1.2f * q), new Vector2(-w, z - 1.2f * q) }; Prism("house", o, y, y + 1.5f * q, null, true); Vector2[] up = o.Select(p => new Vector2(p.x * .82f, z + (p.y - z) * .86f)).ToArray(); Slant("house", o, y + 1.5f * q, up, y + 2.25f * q, true);
            foreach (int s in new[] { -1, 1 }) { float x = s * .85f * q; Bar("house", V(x, y + 1.15f * q, z + 2.3f * q), V(x, y + 1.25f * q, z + 3.7f * q), .8f * q, 10, .58f * q); Bar("steel", V(x, y + 1.22f * q, z + 3.4f * q), V(x, y + 1.75f * q, z + 11.5f * q), .48f * q, 10, .32f * q); Bar("dark", V(x, y + 1.75f * q, z + 11.5f * q), V(x, y + 1.752f * q, z + 11.53f * q), .21f * q, 8); } Bar("house", V(-w * .95f, y + 1.9f * q, z - 1.7f * q), V(w * .95f, y + 1.9f * q, z - 1.7f * q), .42f * q, 8);
        }

        // ---- aircraft: a pressure-tight tube faired into the tower, its door, and the catapult
        void HangarAt(out float a, out float b) { float l = d.planes > 1 ? 10.3f * d.planes : 9; if (sty == "fr" || sty == "de") { b = tz - tl * .8f; a = b - l; } else if (d.planes > 1) { a = tz - tl - l * .25f; b = a + l + 2 * tl * .3f; } else { a = tz + tl * .2f; b = tz + tl * .6f + l; } }
        void Hangar()
        {
            float a, b; HangarAt(out a, out b); float R = d.planes > 1 ? 1.95f : 1.35f, x = d.planes > 1 ? F(d.beam) * .09f : 0, y = deck + R * .72f; bool ahead = sty != "fr" && sty != "de"; int way = ahead ? 1 : -1; float door = ahead ? b : a, end = ahead ? a : b; Vector3 p = V(x, y, end), q = V(x, y, door); Bar("house", p, q, 2 * R, 24); Bar("house", p, p - V(0, 0, way * R * .6f), 2 * R, 24, R * .7f);
            Box("house", x - R * .98f, x + R * .98f, deck - .5f, y, Mathf.Min(a, b), Mathf.Max(a, b) - .3f, null, false); Bar("steel", q, q + V(0, 0, way * .3f), 2.16f * R, 24); for (int i = 0; i < 3; i++) Bar("house", q + V(0, 0, way * (.3f + .22f * i)), q + V(0, 0, way * (.52f + .22f * i)), 2 * R * (1 - .1f * i * i), 20, 2 * R * (1 - .1f * (i + 1) * (i + 1))); for (int i = 0; i < 8; i++) { float e = i * Mathf.PI / 4 + .39f; Vector3 c = q + V(Mathf.Cos(e) * R * 1.1f, Mathf.Sin(e) * R * 1.1f, way * .1f); if (c.y > deck + .1f) Bar("dark", c - V(0, 0, .2f), c + V(0, 0, .25f), .16f, 5); }
            for (float z = Mathf.Min(a, b) + 2; z < Mathf.Max(a, b) - 1; z += 2.4f) Bar("house", V(x, y, z), V(x, y, z + .14f), 2.06f * R, 24);
            // the track runs to the bow, a hand's breadth over the deck
            if (ahead)
            {
                float from = b + 1.2f, to = Mathf.Min(tip * .93f, from + (d.planes > 1 ? 26 : 19)); foreach (int s in new[] { -1, 1 }) for (float z = from; z < to - .5f; z += 3) { float z1 = Mathf.Min(to, z + 3); Box("steel", s * .65f - .09f, s * .65f + .09f, Mathf.Min(Y(z), Y(z1)) - .05f, Y(z1) + .28f, z, z1); } for (float z = from + .5f; z < to; z += 1.1f) Box("dark", -.65f, .65f, Y(z) - .05f, Y(z) + .12f, z - .09f, z + .09f); Box("steel", -.8f, .8f, Y(from) + .28f, Y(from) + .46f, from, from + 1.9f);
                // the crane lies in its bed to port
                float cz = b + 1.5f, cx = -Mathf.Min(W(cz) * .8f, 2.2f); Bar("steel", V(cx, Y(cz), cz), V(cx, Y(cz) + .55f, cz), .5f, 8); Bar("steel", V(cx, Y(cz) + .55f, cz), V(cx * .95f, Y(cz + 8) + .5f, cz + 8), .32f, 4, .18f);
            }
        }

        // ---- torpedo tubes: doors in the bow, one or two in the stern, openings in the casing for the outer ones
        void Doors()
        {
            float cal = F(d.cal) / 1000, half = cal * .62f; int rows = (d.bow + 1) / 2; float z = f.Bow - Mathf.Max(2.4f, f.L * .05f), step = Mathf.Min(cal * 1.55f, f.top * .62f / Mathf.Max(1, rows)), c = Mathf.Min(mid * .95f, f.T * .62f) - (rows > 2 ? .32f * step : 0);
            for (int i = 0; i < d.bow; i++) { int s = i % 2 == 0 ? 1 : -1; float h = c + ((i / 2) - (rows - 1) / 2f) * step; Door(z, h, half, s); }
            for (int i = 0; i < d.aft; i++) { int s = i % 2 == 0 ? 1 : -1; float first = f.Low(-.9f) + f.top * .26f, high = first + (d.aft - 1) / 2 * step; if (Mathf.Abs(high - f.T) < half * 1.2f) first -= high - f.T + half * 1.2f; float h = first + (i / 2) * step, q = f.Stern + f.L * .045f; if (d.aft == 1) { Bar("bottom", V(0, h + .1f, q + 3), V(0, h + .1f, f.Stern - .2f), cal * 1.5f, 12, cal * 1.35f); Bar("dark", V(0, h + .1f, f.Stern - .2f), V(0, h + .1f, f.Stern - .22f), cal * 1.1f, 12); } else Door(q, h, half, s, -1); }
            for (int i = 0; i < d.ext; i++) { int s = i % 2 == 0 ? 1 : -1; bool ahead = i < 4; float q = ahead ? (i < 2 ? f.Bow * .9f : tz - tl * 1.6f) : f.Stern * .74f; if (W(q) < .3f) continue; float x = Mathf.Max(.32f, W(q) * .55f), y = Y(q) - cal * .6f; Bar("side", V(s * x, y, q - 5 * (ahead ? 1 : -1)), V(s * x, y, q + .3f * (ahead ? 1 : -1)), cal * 1.5f, 12); Bar("dark", V(s * x, y, q + .3f * (ahead ? 1 : -1)), V(s * x, y, q + .33f * (ahead ? 1 : -1)), cal * 1.15f, 12); }
        }
        void Door(float z, float h, float half, int s, int way = 1)
        {
            h = Mathf.Clamp(h, f.Low(f.V(z)) + half * 1.2f, f.High(f.V(z)) - half * 1.2f); Func<float, float, float, Vector3> on = (a, k, off) => { float y = h + Mathf.Sin(a) * half * k, x = z + way * Mathf.Cos(a) * half * 2.1f * k; return V(s * (f.Half(x, y) + off), y, x); }; const int N = 14; var ring = Enumerable.Range(0, N).Select(i => i * 2 * Mathf.PI / N).ToArray(); var o = V(s, 0, way * .3f);
            for (int i = 0; i < N; i++) { float a = ring[i], b = ring[(i + 1) % N]; Face("dark", o, on(0, 0, .035f), on(a, 1.12f, .03f), on(b, 1.12f, .03f)); Face(h + half < f.T ? "bottom" : "side", o, on(0, 0, .075f), on(a, .93f, .06f), on(b, .93f, .06f)); }
        }

        // ---- planes, rudders, screws
        /// <summary>A plane, fin or rudder: a flat wing from its root outwards; root and end: its depth there, thick: at the root, sweep: how far the end lies back.</summary>
        void Fin(string skin, Vector3 at, Vector3 way, float span, float root, float end, float thick, float sweep = 0)
        {
            if (span <= 0) return; Vector3 n = Vector3.Cross(way, Vector3.forward).normalized; float[] c = { .5f, .36f, .05f, -.5f }, t = { 0, .8f, 1, .08f }; Vector3 o = at + way * span - V(0, 0, sweep); Func<Vector3, float, int, int, Vector3> q = (p, l, i, s) => p + V(0, 0, c[i] * l) + n * (s * t[i] * thick / 2 * (l / root));
            for (int i = 0; i < 3; i++) foreach (int s in new[] { -1, 1 }) Face(skin, n * s, q(at, root, i, s), q(at, root, i + 1, s), q(o, end, i + 1, s), q(o, end, i, s)); for (int i = 0; i < 3; i++) Face(skin, way, q(o, end, i, 1), q(o, end, i + 1, 1), q(o, end, i + 1, -1), q(o, end, i, -1)); foreach (Vector3[] e in new[] { new[] { at, o } }) { Face(skin, V(0, 0, -1), q(e[0], root, 3, 1), q(e[0], root, 3, -1), q(e[1], end, 3, -1), q(e[1], end, 3, 1)); }
        }
        void Planes()
        {
            float area = .013f * f.L * F(d.ph) * .5f, span = Mathf.Sqrt(area * 1.15f), chord = area / span; bool high = !fair && (sty == "us" || sty == "uk" || sty == "jp" || sty == "fr"); float z = high ? f.Bow * .8f : f.Bow * .84f, y = high ? Mathf.Min(Y(z) - .55f, f.High(f.V(z)) + .05f) : f.T * .5f;
            foreach (int s in new[] { -1, 1 }) { float x = Mathf.Max(.15f, high ? Mathf.Lerp(Foot(z, s).x, s * W(z), .5f) * s : f.Half(z, y)) - .12f; Bar("steel", V(s * x, y, z), V(s * (x + .35f), y, z), .34f, 8); Fin(high ? "side" : "bottom", V(s * (x + .2f), y, z), V(s, 0, 0), span, chord * 1.1f, chord * .85f, .2f); if (!high) Bar("bottom", V(s * (f.Half(z + chord * 1.5f, y) - .05f), y, z + chord * 1.5f), V(s * (x + span * .7f), y, z + chord * .55f), .11f, 5); }
        }
        void Stern()
        {
            float R = F(SubDesign.Screw(d)) / 2, back = f.Stern; int n = d.shafts; bool one = n == 1; float sy = Mathf.Max(f.Low(-.93f) * (one ? 1.5f : 1.0f), R + .35f); if (!one) sy = Mathf.Min(sy, f.T - R - .15f); else sy = Mathf.Clamp(Mid(-1) - R - .12f, R + .1f, f.T - R * .7f);
            float area = .013f * f.L * F(d.ph) * .5f, span = Mathf.Sqrt(area * 1.15f), chord = area / span, pz = one ? back - .35f : back + Mathf.Max(1, f.L * .02f), off = one ? 0 : Mathf.Max(R + .16f, Mathf.Min(F(d.beam) * .2f, R * 1.35f));
            for (int i = 0; i < n; i++)
            {
                int s = i % 2 == 0 ? 1 : -1; float x = one ? 0 : s * (n > 2 && i < 2 ? off * 1.9f : off), z = pz + (n > 2 && i < 2 ? 4 : 0); var hub = V(x, sy, z); m.screws.Add(hub); Bar("bronze", hub + V(0, 0, .18f * R + .1f), hub - V(0, 0, .42f * R), R * .42f, 12, R * .14f); for (int b = 0; b < 3; b++) Blade(hub, b * 120 + (s > 0 ? 20 : 50), R, s);
                // the shaft leaves the body where it is wide enough, and a bracket holds its end
                float start = z, rise = 0; while (start < 0 && f.Half(start, sy + rise) < Mathf.Abs(x) * .9f + .05f) { start += .25f; rise = (start - z) * .05f; } float on = s * Mathf.Min(Mathf.Abs(x), f.Half(start, sy + rise)); if (!one) { Bar("steel", V(on, sy + rise, start + .5f), hub + V(0, 0, .15f), .2f + .05f * R, 8); Bar("bottom", V(on * .96f, sy + rise * 1.1f, start + 1.5f), Vector3.Lerp(V(on, sy + rise, start), hub, .45f), .75f, 10, .3f); } else Bar("bottom", V(0, sy + .12f * f.top, z + 4), V(0, sy, z + .15f), Mathf.Min(f.top * .5f, R * 1.3f), 14, R * .46f);
                if (!one) foreach (float up in new[] { .5f, -.28f }) { float bz = z + .55f * R + .3f, by = Mathf.Clamp(sy + up * f.top * .32f, f.Low(f.V(bz)) + .1f, f.High(f.V(bz)) - .1f); Bar("bottom", V(x, sy, bz), V(s * Mathf.Max(0, f.Half(bz, by) - .08f), by, bz + .2f), .16f, 6); }
            }
            // stern planes behind the screws, rudders behind them or on the middle line
            float ry = sy, rz = back - chord * .1f; if (one) rz = pz + chord * .6f + .5f; foreach (int s in new[] { -1, 1 }) { float x = one ? Mathf.Max(.1f, f.Half(rz + .6f, ry) * .7f) : .08f; Fin("bottom", V(s * x, one ? ry + .05f : ry, one ? rz + .3f : rz - chord * .35f), V(s, 0, 0), one ? span : Mathf.Max(span, off + R * .6f), chord * (one ? 1.1f : .9f), chord * .75f, .18f); }
            float tall = Mathf.Clamp(.011f * f.L * f.T / (chord * 1.1f) , .9f, f.T * .62f), lo = Mathf.Max(.25f, ry - tall * .55f); bool twin = !one && (sty == "de" && !fair); float q = one ? pz - R * .5f - chord * .55f : back - chord * 1.25f - .2f; if (twin) q = pz - R * .45f - chord * .55f;
            foreach (int s in twin ? new[] { -1, 1 } : new[] { 0 }) { Fin("bottom", V(s * off, lo, q), Vector3.up, tall, chord * 1.05f, chord * .9f, .2f); Bar("steel", V(s * off, lo + tall - .1f, q + chord * .15f), twin ? Foothold(s, lo + tall + off * .55f) : V(0, lo + tall + .12f, q + chord * .15f), .18f, 6); }
            float mouth = d.aft == 1 ? f.Low(-.9f) + f.top * .26f + .1f - F(d.cal) / 1000 * .85f : 99;        // a skeg stays below the mouth of a single stern tube
            if (one) { Bar("bottom", V(0, f.Low(f.V(pz + 3.5f)) + .1f, pz + 3.5f), V(0, lo + .05f, q + chord * .1f), .22f, 6); Bar("bottom", V(0, lo + tall + .1f, q + chord * .1f), V(0, Mathf.Max(lo + tall + .15f, Y(tail) - .55f), tail + .5f), .2f, 6); } else if (!twin) { Box("bottom", -.09f, .09f, lo + tall * .25f, Mathf.Min(mouth, Mathf.Max(lo + tall * .7f, f.High(-.98f) - .1f)), q + chord * .5f, back + .6f); }      // a skeg carries rudder and planes
            if (twin) { Box("bottom", -.09f, .09f, ry - .18f, Mathf.Min(mouth, f.High(-.97f) - .1f), rz - chord * .5f, back + f.L * .02f); foreach (int s in new[] { -1, 1 }) Bar("bottom", V(0, ry, back + .5f), V(s * off, ry, rz - chord * .35f), .2f, 6); }
        }

        /// <summary>Just inside the body near its after end, where the stock of a rudder that stands beside it goes in.</summary>
        Vector3 Foothold(int s, float y) { float z = f.Stern + f.L * .025f; y = Mathf.Min(y, f.High(f.V(z)) - .15f); return V(s * Mathf.Max(0, f.Half(z, y) - .08f), y, z); }

        // ---- what other parts and the sea floor touch: convex pieces
        void Solids()
        {
            float[] cut = { -1, -.72f, -.4f, 0, .4f, .74f, 1 }; for (int i = 0; i + 1 < cut.Length; i++)
            {
                var p = new List<Vector3>(); foreach (float v in new[] { cut[i], (cut[i] + cut[i + 1]) / 2, cut[i + 1] }) { float u = Mathf.Clamp(v, -.985f, .985f); for (int k = 0; k <= 6; k++) foreach (int s in new[] { -1, 1 }) p.Add(f.On(u, k / 6f, s)); float z = u * f.L / 2 - f.shift; foreach (int s in new[] { -1, 1 }) p.Add(V(s * Mathf.Max(.1f, W(z)), Y(z), z)); } m.solids.Add(p.ToArray());
            }
            Vector2[] o = fair ? Leaf(tz - tl, tz + tl, tw) : Ring(-tl, tl * .8f, tw, 2.2f, 14); m.solids.Add(o.SelectMany(q => new[] { V(q.x, deck - .2f, q.y), V(q.x, deck + th, q.y) }).ToArray()); if (d.planes > 0) { float a, b; HangarAt(out a, out b); float R = d.planes > 1 ? 1.95f : 1.35f, x = d.planes > 1 ? F(d.beam) * .09f : 0; m.solids.Add(new[] { a, b }.SelectMany(z => Enumerable.Range(0, 8).Select(i => V(x + R * Mathf.Cos(i * Mathf.PI / 4), deck + R * .72f + R * Mathf.Sin(i * Mathf.PI / 4), z))).ToArray()); }
        }
    }
}
