// The lines of a submarine's watertight body: pressure hull and tanks in one skin. Above it stand casing, guns and tower, through which the water runs (SubBuilder.cs). No calls into the game.
// Metres; y ahead of the origin, h over the keel. The origin lies where her weight does when she floats level on the surface. What is drawn, what floats and what a depth charge meets is this one shape.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class SubForm
    {
        public readonly float L, B, top, volume, T, afloat;      // length and width of the body, its height; m3 when dived; draft and m3 on the surface
        public readonly float shift;                             // how far the origin lies ahead of the body's middle
        public readonly float kb, kbUp, bm, deep;                // heights over the keel of the buoyancy, dived and on the surface; metacentre over the latter; deep: place of the dived buoyancy, ahead of the origin
        public readonly bool tight;                              // the body is too small for what it must hold: it holds less
        float n, m; const int N = 60; const float Fore = 1.05f, Aft = .78f;      // m: how square the sections are. The stern runs out finer than the bow

        /// <summary>length, width, height: of the body; volume: m3 that it must hold; afloat: m3 under water on the surface; round: 2 for a circle, more is squarer.</summary>
        public SubForm(float length, float width, float height, float volume, float afloat, float round)
        {
            L = length; B = width; top = height; m = round; n = Mid(.7f, 16, x => { n = x; return Holds() < volume; });
            if (Holds() < volume * .999f) m = Mid(round, 8, x => { m = x; return Holds() < volume; }); if (Holds() > volume * 1.001f) m = Mid(1.1f, round, x => { m = x; return Holds() < volume; });
            this.volume = Holds(); tight = this.volume < volume * .99f; this.afloat = Mathf.Min(afloat, this.volume * .985f);
            T = Mid(0, top, h => Under(h, 0) < this.afloat); shift = Under(T, 2) / this.afloat; kb = Under(top, 1) / this.volume; kbUp = Under(T, 1) / this.afloat; deep = Under(top, 2) / this.volume - shift;
            float wide = 0; for (int i = 0; i < N; i++) { float y = Y(i), b = Raw(y, T); wide += 2 / 3f * b * b * b * L / N; } bm = wide / this.afloat;
        }
        static float Mid(float a, float b, Func<float, bool> less) { for (int i = 0; i < 26; i++) { float x = (a + b) / 2; if (less(x)) a = x; else b = x; } return (a + b) / 2; }
        float Y(int i) { return ((i + .5f) / N - .5f) * L; }

        // ---- one section. v: -1 stern to 1 bow
        float Wide(float v) { return B / 2 * Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(v), n * (v > 0 ? Fore : Aft))); }
        /// <summary>The keel rises towards bow and, for the propellers, more towards the stern; the body's back falls a little.</summary>
        public float Low(float v) { float a = Mathf.Abs(v); return top * (v > 0 ? .20f * Mathf.Pow(a, 6) : .46f * Mathf.Pow(a, 4)); }
        public float High(float v) { float a = Mathf.Abs(v); return top * (1 - (v > 0 ? .10f : .24f) * Mathf.Pow(a, 4)); }
        float Raw(float y, float h)
        {
            float v = 2 * y / L; if (v <= -1 || v >= 1) return 0; float a = Low(v), b = High(v); if (h <= a || h >= b) return 0; float u = Mathf.Abs(2 * (h - a) / (b - a) - 1); return Wide(v) * Mathf.Pow(1 - Mathf.Pow(u, m), 1 / m);
        }
        // A section is the same figure everywhere, only wider and taller: its area up to each height, and that times the height, are worked out once for each m.
        const int K = 96; float tableOf = -1; readonly float[] area = new float[K + 1], lever = new float[K + 1];
        void Table()
        {
            if (tableOf == m) return; tableOf = m; for (int i = 0; i < K; i++) { float a = Mathf.Cos(Mathf.PI * (1 - i / (float)K)), b = Mathf.Cos(Mathf.PI * (1 - (i + 1) / (float)K)), u = (a + b) / 2, w = Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(u), m), 1 / m) * (b - a); area[i + 1] = area[i] + w; lever[i + 1] = lever[i] + w * u; }
        }
        static float At(float[] t, float u) { float x = Mathf.Clamp(1 - Mathf.Acos(Mathf.Clamp(u, -1, 1)) / Mathf.PI, 0, 1) * K; int i = Mathf.Min(K - 1, (int)x); return Mathf.Lerp(t[i], t[i + 1], x - i); }
        float Holds() { return Under(top * 2, 0); }
        // m3 below this height (0), times their height (1), times their place (2)
        float Under(float h, int what)
        {
            Table(); float sum = 0; for (int i = 0; i < N; i++)
            {
                float y = Y(i), v = 2 * y / L, a = Low(v), b = High(v); if (h <= a) continue; float half = (b - a) / 2, u = Mathf.Min(1, (h - a) / half - 1), s = 2 * Wide(v) * half * At(area, u);
                sum += L / N * (what == 1 ? s * (a + half) + 2 * Wide(v) * half * half * At(lever, u) : what == 2 ? s * y : s);
            }
            return sum;
        }

        // ---- in the ship's axes
        public float Bow { get { return L / 2 - shift; } } public float Stern { get { return -L / 2 - shift; } }
        public float V(float y) { return Mathf.Clamp(2 * (y + shift) / L, -1, 1); }
        /// <summary>Half her width at this place, 0 outside.</summary>
        public float Half(float y, float h) { return Raw(y + shift, h); }
        public float Widest(float y) { return Wide(V(y)); }
        /// <summary>A corner of her skin: v from stern to bow, u from 0 at the keel line to 1 at the back, with the water line of the surface at a half.</summary>
        public Vector3 On(float v, float u, int side)
        {
            float a = Low(v), b = High(v), t = Mathf.Clamp(T, a, b), y = v * L / 2, h = u <= .5f ? a + (t - a) * (1 - Mathf.Cos(u * Mathf.PI)) / 1 : t + (b - t) * Mathf.Sin((u - .5f) * Mathf.PI); return new Vector3(side * (Mathf.Abs(v) > .9999f ? 0 : Raw(y, h)), h, y - shift);
        }
        public static float[] Stations(int n) { var v = new float[n + 1]; for (int i = 0; i <= n; i++) { float u = 2f * i / n - 1; v[i] = .5f * u + .5f * Mathf.Sin(u * Mathf.PI / 2); } v[0] = -1; v[n] = 1; return v; }
        /// <summary>The closed skin in the part's axes (x starboard, y ahead, z down), wound outwards, as WaterHull wants it.</summary>
        public void Closed(int stations, int half, List<Vector3> v, List<int> t)
        {
            v.Clear(); t.Clear(); int ring = 2 * half; foreach (float s in Stations(stations)) { for (int k = 0; k <= half; k++) v.Add(Ready(On(s, k / (float)half, 1))); for (int k = half - 1; k > 0; k--) v.Add(Ready(On(s, k / (float)half, -1))); }
            for (int i = 0; i < stations; i++) for (int k = 0; k < ring; k++) { int a = i * ring + k, b = i * ring + (k + 1) % ring, c = a + ring, e = b + ring; t.AddRange(new[] { a, b, c, b, e, c }); }
            double six = 0; for (int i = 0; i < t.Count; i += 3) six += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]])); if (six < 0) for (int i = 0; i < t.Count; i += 3) { int x = t[i]; t[i] = t[i + 1]; t[i + 1] = x; }
        }
        static Vector3 Ready(Vector3 p) { return new Vector3(p.x, p.z, -p.y); }
    }
}
