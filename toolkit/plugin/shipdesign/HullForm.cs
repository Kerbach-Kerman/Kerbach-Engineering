// The lines of a designed hull: how wide she is at any place. No calls into the game. Metres; y ahead of her middle, h over the keel; the water line of a full load lies at h = T.
// Two figures of the rules decide the shape: the block coefficient (how much water she pushes aside) and the steadiness of her water line (bm = .052 x beam^2 / (draft x block coefficient)).
// What is drawn, what floats and what a torpedo meets is this one shape.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class HullForm
    {
        public readonly float L, B, T, top, cb;                 // water line, beam, draft, height of the watertight hull (the hangar deck), block coefficient
        float low, mid, flat = .72f;                            // fullness of the keel and of the water line; share of the beam that is flat bottom amidships
        /// <summary>Width of the stern's flat end at the water line and above, as a share of the beam. 0: the stern ends in a point, as on the carriers.</summary>
        public readonly float stern;
        /// <summary>The bow over the water: how far its top reaches ahead, as a share of half the length; curve: 1 a straight stem, more: upright at the water and ever further ahead, a clipper's; flare: how much fuller it gets upwards. The water line stays as it is. round: over this share of half the length the stern's end is rounded, for a drawing.</summary>
        readonly float rake, curve, flare, round; const float Fore = .88f, Aft = 1.16f;                   // the bow is finer than the stern

        public HullForm(ShipDesign d, ShipFigures r) : this((float)d.lwl, (float)d.bwl, (float)r.T, (float)d.cb, (float)(r.T + Math.Max(1.5, r.floor))) { }
        public HullForm(float length, float beam, float draft, float cb, float top, float stern = 0, float rake = .05f, float curve = 1, float flare = .55f, float round = 0)
        {
            this.stern = stern; this.round = round; this.rake = rake; this.curve = curve; this.flare = flare; L = length; B = beam; T = draft; this.cb = cb; this.top = Mathf.Max(top, draft + .5f);
            // the metacentre lies where the rules put it (.53 x draft + .052 x beam^2 / (draft x block coefficient) over the keel); the water line is made full enough for that, the keel for the weight
            float rule = .53f * T + .052f * B * B / (T * cb); mid = Half(1.3f, 14, n => { mid = n; Carry(); return Metacentre() < rule; }); Carry();
            // no such shape (a very broad, fine hull): the weight counts, and she is a little less steady than the rules say
            while (mid > 1.3f && Block(low) > cb * 1.003f) { mid -= .05f; Carry(); }
        }
        // the underwater shape that displaces her weight. A fine ship gives up bottom: first its ends, then the flat amidships, so that her sides run down in a V
        void Carry()
        {
            flat = .72f; if (Block(1.1f) < cb) { low = Half(1.1f, 24, n => Block(n) < cb); return; }
            low = 1.1f; flat = Half(0, .72f, n => { flat = n; return Block(1.1f) < cb; }); if (Block(1.1f) > cb * 1.001f) low = Half(.3f, 1.1f, n => Block(n) < cb);
        }
        float Metacentre()
        {
            float v = 0, up = 0; const int N = 24; for (int i = 0; i < N; i++) { float h = (i + .5f) / N * T, a = Area(h); v += a * T / N; up += a * h * T / N; }
            return up / v + Inertia(mid) * L * B * B * B / v;
        }
        static float Half(float a, float b, Func<float, bool> less) { for (int i = 0; i < 20; i++) { float m = (a + b) / 2; if (less(m)) a = m; else b = m; } return (a + b) / 2; }
        static float Cubed(float n) { return 1 - 3 / (n + 1) + 3 / (2 * n + 1) - 1 / (3 * n + 1); }
        float Inertia(float n) { float k = n * Aft, a = 1 - stern; return (Cubed(n * Fore) + (stern == 0 ? Cubed(k) : 1 - 3 * a / (k + 1) + 3 * a * a / (2 * k + 1) - a * a * a / (3 * k + 1))) / 24; }
        float Block(float keel) { float was = low, sum = 0; low = keel; const int N = 24; for (int i = 0; i < N; i++) sum += Area((i + .5f) / N * T) / (N * L * B); low = was; return sum; }

        /// <summary>Where bow (ahead) or stern ends at this height, metres from the middle.</summary>
        public float End(float h, bool ahead)
        {
            float t = h / T, up = Mathf.Clamp01((h - T) / (top - T)), down = Mathf.Clamp01(1 - t);
            return L / 2 * (ahead ? 1 + rake * (curve == 1 ? up : Mathf.Pow(up, curve)) - .07f * Mathf.Pow(down, 2.2f) : 1 + .02f * up - .18f * Mathf.Pow(down, 1.6f));
        }
        float Full(float h) { float t = Mathf.Clamp01(h / T); return h > T ? mid * (1 + flare * (curve == 1 ? Mathf.Clamp01((h - T) / (top - T)) : Mathf.Pow(Mathf.Clamp01((h - T) / (top - T)), curve))) : low + (mid - low) * t * (2 - t); }
        /// <summary>Share of the beam at this height amidships: a flat bottom, then the round of the bilge.</summary>
        float Bilge(float h) { float s = (.72f - flat) / .72f, u = 1 - Mathf.Clamp01(h / ((.42f + .5f * s) * T)), p = 3 - 1.4f * s; return flat + (1 - flat) * Mathf.Pow(1 - Mathf.Pow(u, p), 1 / p); }

        // how wide the stern's end is at this height: nothing deep down, where the screws need clear water
        float Flat(float h) { if (stern == 0) return 0; float t = Mathf.Clamp01((h / T - .62f) / .38f); return stern * t * t * (3 - 2 * t); }

        /// <summary>Half her width at this place, 0 outside.</summary>
        public float Half(float y, float h)
        {
            if (h < 0 || h > top + .001f) return 0; bool ahead = y > 0; float v = Mathf.Abs(y) / End(h, ahead);
            if (round > 0 && !ahead && v > 1 - round + 1e-5f && v <= 1) { float u = Mathf.Clamp01((v - 1 + round) / round); return Half(-(.9999f - round) * End(h, false), h) * Mathf.Sqrt(Mathf.Max(0, 1 - u * u)); }
            return v > 1 || (v == 1 && (ahead || stern == 0)) ? 0 : B / 2 * Bilge(h) * (1 - (ahead ? 1 : 1 - Flat(h)) * Mathf.Pow(v, Full(h) * (ahead ? Fore : Aft)));
        }
        /// <summary>m2 of the water line at this height.</summary>
        public float Area(float h) { float n = Full(h); return B * Bilge(h) * (End(h, true) * n * Fore / (n * Fore + 1) + End(h, false) * (n * Aft + Flat(h)) / (n * Aft + 1)); }

        /// <summary>Heights of the water lines a drawing needs: close together at the bilge, and one at each edge of the painted band.</summary>
        public List<float> Levels()
        {
            var h = new List<float>(); foreach (float t in new[] { 0, .012f, .05f, .12f, .22f, .34f, .5f, .7f }) h.Add(t * T); h.Add(T - .7f); h.Add(T + .7f); float room = top - T - .7f; int n = Mathf.Max(1, Mathf.RoundToInt(room / 3)); for (int i = 1; i <= n; i++) h.Add(T + .7f + room * i / n); return h;
        }
        /// <summary>Stations from stern (-1) to bow (1), closer together at the ends.</summary>
        public static float[] Stations(int n) { var v = new float[n + 1]; for (int i = 0; i <= n; i++) { float u = 2f * i / n - 1; v[i] = .45f * u + .55f * Mathf.Sin(u * Mathf.PI / 2); } v[0] = -1; v[n] = 1; return v; }
        public Vector3 On(float v, float h, int side) { float e = End(h, v > 0), y = v * e; return new Vector3(side * (Mathf.Abs(v) > .9999f ? v < 0 && round == 0 ? B / 2 * Bilge(h) * Flat(h) : 0 : Half(y, h)), h, y); }
    }
}
