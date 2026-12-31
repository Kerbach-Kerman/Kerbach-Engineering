// Turns a GunDesign into meshes: barrel, cooling, muzzle, receiver, feed and the frame that joins several guns. All on the finished guns' picture kerbach_guns.png.
// Here x = metres behind the muzzle, s = sideways, y = up from the frame's underside. The result has the axes of our finished guns: barrel along -Z, +Y up, the attach point at 0.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class GunModel
    {
        public PartMesh mesh; public int slides, slid;        // the corners from "slides" up to "slid" are the barrels, which run back at a shot
        public List<Vector3> muzzles = new List<Vector3>(), ejects = new List<Vector3>();
        /// <summary>Boxes for collisions: middle and size.</summary>
        public List<Vector3[]> boxes = new List<Vector3[]>();
    }

    public class GunBuilder
    {
        const float Foot = .034f;                               // from the frame's underside to the lowest gun
        readonly GunDesign d; readonly GunBody b; readonly float k, front, attach; MeshKit kit = new MeshKit(); readonly MeshKit moving = new MeshKit();        // moving: what runs back at a shot
        float s0, y0; bool lastInRow;                                           // the gun being built: its bore
        float fit = 1;                                                          // in a tight turret the receiver is drawn shorter: TurretShape.fit
        float gear = 9;                                                          // how far the recoil cylinders may stand out ahead of the receiver: in a turret they stay inside
        float room = 1, hang = float.NaN;                                       // in a turret: how far a belt may stand out beside the outermost gun, and how low it may hang

        GunBuilder(GunDesign d) { this.d = d; b = d.Body; k = d.Scale; front = d.Front; attach = front + .45f * (b.rear - b.front) * k; }

        // ---- shapes
        static Vector3 V(float x, float s, float y) { return new Vector3(s, y, -x); }
        static Vector2 At(string art, float u, float v) { float[] r = GunArt.At[art]; return new Vector2((r[0] + u * r[2]) / GunArt.Size, 1 - (r[1] + v * r[3]) / GunArt.Size); }

        void Face(Vector3[] p, Vector2[] t, Vector3 outwards)
        {
            Vector3 n = Vector3.zero; for (int i = 1; i < p.Length - 1; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]);
            if (Vector3.Dot(n, outwards) < 0) { Array.Reverse(p); Array.Reverse(t); }
            kit.Face(p, t);
        }

        /// <summary>A round piece along the gun. whole: the picture covers its full length, "tiles" times; else 1000 pixels a metre from "from" on.</summary>
        void Tube(string art, float[] path, int around = 10, float s = 0, float y = 0, bool whole = false, float u0 = 0, float u1 = 1)
        {
            int n = path.Length / 2; float x0 = path[0], length = Mathf.Max(1e-5f, path[2 * n - 2] - x0), wide = GunArt.At[art][2], run = .01f;
            for (int i = 0; i < n - 1; i++)
            {
                float xa = path[2 * i], ra = path[2 * i + 1], xb = path[2 * i + 2], rb = path[2 * i + 3], step = new Vector2(xb - xa, rb - ra).magnitude * 1000 / wide;
                float ua = whole ? Mathf.Lerp(u0, u1, (xa - x0) / length) : Mathf.Min(run, .97f), ub = whole ? Mathf.Lerp(u0, u1, (xb - x0) / length) : Mathf.Min(.99f, ua + Mathf.Max(.012f, step)); run += step;
                for (int j = 0; j < around; j++)
                {
                    float a = 2 * Mathf.PI * j / around, c = 2 * Mathf.PI * (j + 1) / around, va = .02f + .96f * j / around, vc = .02f + .96f * (j + 1) / around;
                    Func<float, float, float, Vector3> p = (x, r, w) => V(x, s0 + s + r * Mathf.Cos(w), y0 + y + r * Mathf.Sin(w));
                    float m = (a + c) / 2; var slope = new Vector3(Mathf.Cos(m) * (xb - xa), Mathf.Sin(m) * (xb - xa), rb - ra);
                    // a step straight outwards or inwards: its picture must have an area too
                    if (Mathf.Abs(ub - ua) < 1e-4f) ub = ua + .012f;
                    var q = new List<Vector3> { p(xa, ra, a), p(xb, rb, a), p(xb, rb, c), p(xa, ra, c) }; var t = new List<Vector2> { At(art, ua, va), At(art, ub, va), At(art, ub, vc), At(art, ua, vc) };
                    if (ra < 1e-5f) { q.RemoveAt(3); t.RemoveAt(3); } else if (rb < 1e-5f) { q.RemoveAt(2); t.RemoveAt(2); }
                    Face(q.ToArray(), t.ToArray(), slope);
                }
            }
        }

        /// <summary>A round end. part: how much of the picture's half width it uses.</summary>
        void Cap(string art, float x, float r, bool ahead, int around = 10, float s = 0, float y = 0, float part = .44f)
        {
            var p = new Vector3[around]; var t = new Vector2[around];
            for (int j = 0; j < around; j++) { float a = 2 * Mathf.PI * j / around, c = Mathf.Cos(a), h = Mathf.Sin(a); p[j] = V(x, s0 + s + r * c, y0 + y + r * h); t[j] = At(art, .5f + part * c, .5f - part * h); }
            Face(p, t, new Vector3(0, 0, ahead ? 1 : -1));
        }
        static string Swatch(string strip) { return strip.StartsWith("t_") ? strip.Substring(2) : strip; }

        /// <summary>A box on plain swatches, in the frame's own measures.</summary>
        void Box(string art, float x0, float x1, float a0, float a1, float h0, float h1, string skip = "")
        {
            Action<char, Vector3, Vector3, Vector3, Vector3, Vector3> f = (c, n, p, q, r, t) => { if (skip.IndexOf(c) < 0) Face(new[] { p, q, r, t }, new[] { At(art, .06f, .06f), At(art, .06f, .94f), At(art, .94f, .94f), At(art, .94f, .06f) }, n); };
            f('l', Vector3.left, V(x0, a0, h0), V(x0, a0, h1), V(x1, a0, h1), V(x1, a0, h0)); f('r', Vector3.right, V(x0, a1, h0), V(x0, a1, h1), V(x1, a1, h1), V(x1, a1, h0));
            f('t', Vector3.up, V(x0, a0, h1), V(x0, a1, h1), V(x1, a1, h1), V(x1, a0, h1)); f('b', Vector3.down, V(x0, a0, h0), V(x0, a1, h0), V(x1, a1, h0), V(x1, a0, h0));
            f('f', Vector3.forward, V(x0, a0, h0), V(x0, a0, h1), V(x0, a1, h1), V(x0, a1, h0)); f('k', Vector3.back, V(x1, a0, h0), V(x1, a0, h1), V(x1, a1, h1), V(x1, a1, h0));
        }

        // ---- the receiver of a finished gun, scaled
        float X(float x) { return front + (x - b.front) * k * fit; }

        void Receiver()
        {
            if (d.Big) { Breech(); return; }
            float vx0 = b.view[0], vx1 = b.view[1], lo = b.view[2], hi = b.view[3], half = b.view[4]; Func<float, float> u = x => Mathf.Clamp01((x - vx0) / (vx1 - vx0));
            foreach (GunBody.Slab q in b.slabs)
            {
                int n = q.at.Length / 2; bool own = q.art != ""; float low = Enumerable.Range(0, n).Min(i => q.at[2 * i + 1]), high = Enumerable.Range(0, n).Max(i => q.at[2 * i + 1]), xl = Enumerable.Range(0, n).Min(i => q.at[2 * i]), xh = Enumerable.Range(0, n).Max(i => q.at[2 * i]);
                Func<float, float> w = y => q.w + (q.top - q.w) * (y - low) / (high - low); Func<float, float, float, Vector3> p = (x, s, y) => V(X(x), s0 + (q.side + s) * k, y0 + y * k);
                foreach (int side in new[] { -1, 1 })
                {
                    if (q.skip.IndexOf(side < 0 ? 'l' : 'r') >= 0) continue;
                    var c = new Vector3[n]; var t = new Vector2[n];
                    for (int i = 0; i < n; i++) { float x = q.at[2 * i], y = q.at[2 * i + 1]; c[i] = p(x, side * w(y), y); t[i] = own ? At(q.art, .06f + .88f * (x - xl) / (xh - xl), .94f - .88f * (y - low) / (high - low)) : At(b.art + "_side", u(x), (hi - y) / (hi - lo)); }
                    Face(c, t, new Vector3(side, 0, 0));
                }
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n; float xa = q.at[2 * i], ya = q.at[2 * i + 1], xb = q.at[2 * j], yb = q.at[2 * j + 1], nx = yb - ya, ny = xa - xb, e = Mathf.Sqrt(nx * nx + ny * ny); nx /= e; ny /= e;
                    char f = ny > .3f ? 't' : ny < -.3f ? 'b' : nx < 0 ? 'f' : 'k'; if (q.skip.IndexOf(f) >= 0) continue;
                    var c = new[] { p(xa, -w(ya), ya), p(xb, -w(yb), yb), p(xb, w(yb), yb), p(xa, w(ya), ya) }; Vector2[] t;
                    if (f == 't' && !own) t = new[] { At(b.art + "_top", u(xa), .5f + (q.side - w(ya)) / (2 * half)), At(b.art + "_top", u(xb), .5f + (q.side - w(yb)) / (2 * half)), At(b.art + "_top", u(xb), .5f + (q.side + w(yb)) / (2 * half)), At(b.art + "_top", u(xa), .5f + (q.side + w(ya)) / (2 * half)) };
                    else { string a = own ? q.art : f == 'f' || f == 'k' ? q.end : "black"; t = new[] { At(a, .06f, .06f), At(a, .06f, .94f), At(a, .94f, .94f), At(a, .94f, .06f) }; }
                    Face(c, t, new Vector3(0, ny, -nx));
                }
            }
            foreach (GunBody.Round r in b.rounds)
            {
                var path = new float[r.at.Length]; for (int i = 0; i < path.Length; i += 2) { path[i] = X(r.at[i]); path[i + 1] = r.at[i + 1] * k; }
                Tube(r.art, path, r.around, r.side * k, r.up * k); if (r.closed) Cap(Swatch(r.art), path[path.Length - 2], path[path.Length - 1], false, r.around, r.side * k, r.up * k);
            }
        }

        // ---- barrel, cooling, muzzle
        float Thin { get { return .0090f * Mathf.Pow(d.cal / 7.7f, .78f); } }
        float Bore { get { return d.cal / 2000; } }

        // ---- from 34 mm on a gun is built like artillery (User, 2026-12-31: "They shouldnt have the same cooling jacket looks"): a stepped barrel that runs back in a cradle,
        // two recoil cylinders below it, a breech block with a sliding wedge. The outside measures stay those of GunBody, so nothing around the gun moves
        void Ring(string art, float x, float wide, float inner, float r) { Tube(art, new[] { x, inner, x + .0005f, r, x + wide, r, x + wide + .0005f, inner }, 12); }
        void Slide(Action what) { MeshKit still = kit; kit = moving; what(); kit = still; }

        void Cannon()
        {
            float r = Thin, c = d.cal / 1000, f = front, end = front + .55f * (b.rear - b.front) * k * this.fit, fit = d.HalfWidth * .98f;
            Slide(() =>
            {
                float start = 0;
                if (d.muz == "brake")
                {
                    // two baffles with open sides between them
                    float a = 2.0f * r, l = Mathf.Min(4.4f * c, f * .24f), w = l / 8; Cap("disc", 0, r * 1.3f, true, 12, 0, 0, Mathf.Min(.49f, .21f * r * 1.3f / Bore));
                    Tube("t_dark", new[] { 0, r * 1.3f, w * .5f, a * .90f, w * 1.6f, a, w * 2.4f, a * .97f, w * 2.7f, r * 1.15f, w * 4.3f, r * 1.15f, w * 4.4f, a * .88f, w * 5.2f, a, w * 6.2f, a * .97f, w * 7, r * 1.25f, l, r * 1.1f }, 14);
                    foreach (int q in new[] { -1, 1 }) Box("dark", w * 2.3f, w * 4.6f, s0 - r * .75f, s0 + r * .75f, y0 + (q < 0 ? -a * .92f : r * .9f), y0 + (q < 0 ? -r * .9f : a * .92f), "fk");
                    start = l;
                }
                else if (d.muz == "cone")
                {
                    float a = 1.8f * r, l = Mathf.Min(2.6f * c, f * .2f); Tube("t_dark", new[] { 0, a, l * .5f, r * 1.35f, l, r * 1.12f }, 14); Tube("t_dark", new[] { l * .7f, Bore, 0, a * .93f }, 14); Tube("t_steel", new[] { 0, a * .93f, .0004f, a }, 14); start = l;
                }
                else if (d.muz == "boost")
                {
                    float a = 2.0f * r, l = Mathf.Min(4.2f * c, f * .25f); Cap("disc", 0, r * 1.25f, true, 12, 0, 0, Mathf.Min(.49f, .21f * r * 1.25f / Bore)); Tube("t_cast", new[] { 0, r * 1.25f, l * .2f, r * 1.35f, l * .35f, a, l * .92f, a, l, a * .7f, l + .001f, r }, 14); start = l;
                }
                else { Cap("disc", 0, r * 1.22f, true, 12, 0, 0, Mathf.Min(.49f, .21f * r * 1.22f / Bore)); Tube("t_dark", new[] { 0, r * 1.22f, c * .15f, r * 1.32f, c * .8f, r * 1.32f, c * 1.3f, r }, 12); start = c * 1.3f; }
                if (d.cool == "heavy") Tube("t_dark", new[] { start, r * 1.2f, f * .24f, r * 1.28f, f * .26f, r * 1.6f, f * .55f, r * 1.68f, f * .56f, r * 1.88f, front, r * 1.88f, front + .001f, Mathf.Min(fit * .88f, r * 1.8f), end, Mathf.Min(fit * .88f, r * 1.8f) }, 14);
                else Tube("t_dark", new[] { start, r, f * .5f, r * 1.18f, f * .51f, r * 1.34f, f * .8f, r * 1.42f, f * .81f, r * 1.55f, end, r * 1.55f }, 14);
                if (d.cool == "fins")
                {
                    const int n = 8; float from = f * .58f, step = f * .38f / n;
                    for (int i = 0; i < n; i++) { float x = from + i * step; Tube("t_cast", new[] { x, r * 1.35f, x + step * .10f, r * 2.0f, x + step * .48f, r * 2.0f, x + step * .58f, r * 1.35f }, 10); }
                }
            });
            if (d.cool == "jacket")
            {
                float x0 = f * .52f; Tube("t_cast", new[] { x0 - .001f, r * 1.2f, x0, r * 1.60f, x0 + r * .5f, r * 1.72f, f, r * 1.75f, f + .001f, r * 1.4f }, 14);
                foreach (float q in new[] { .55f, .74f, .93f }) { Ring("t_dark", f * q, r * .8f, r * 1.7f, r * 1.88f); Box("steel", f * q + r * .1f, f * q + r * .7f, s0 - r * .3f, s0 + r * .3f, y0 + r * 1.8f, y0 + r * 2.1f, "b"); }
            }
            if (d.cool == "water")
            {
                float x0 = f * .42f, a = r * 2.3f; Tube("t_cast", new[] { x0 - .001f, r * 1.2f, x0, a * .86f, x0 + r * .5f, a, x0 + (f - x0) * .5f, a, f - r * .5f, a, f, a * .86f, f + .001f, r * 1.4f }, 16);
                foreach (float q in new[] { .10f, .5f, .86f }) Ring("t_steel", x0 + (f - x0) * q, r * .5f, a * .98f, a * 1.06f);
                foreach (float q in new[] { .16f, .92f }) { float x = x0 + (f - x0) * q; Box("steel", x, x + r * .9f, s0 - r * .4f, s0 + r * .4f, y0 + a * .95f, y0 + a * 1.22f, "b"); }
            }
        }

        void Breech()
        {
            float r = Thin, L = (b.rear - b.front) * k * fit, lo = b.under * k, hi = b.top * k, w = d.HalfWidth, under = d.cool == "water" ? 2.5f : 2.0f; Func<float, float> at = q => front + q * L;
            // the cradle: a trough under the barrel, its cheeks, two straps over the barrel, trunnions
            Box("cast", front, at(.57f), s0 - w * .80f, s0 + w * .80f, y0 + lo, y0 - r * .9f); foreach (int q in new[] { -1, 1 }) { Box("iron", at(.02f), at(.56f), s0 + (q < 0 ? -w * .96f : w * .72f), s0 + (q < 0 ? -w * .72f : w * .96f), y0 + lo * .55f, y0 + r * .15f); }
            float strap = Mathf.Min(w * .97f, r * 1.98f); foreach (float x in new[] { .04f, .20f }) Ring("t_steel", at(x), .035f * L, r * 1.5f, strap);
            Tube("t_steel", new[] { front - .0005f, r * 1.4f, front, strap * .98f, at(.04f), strap * .98f }, 12);
            // recoil cylinders side by side below the barrel, their rods, and the yoke by which the barrel pulls them
            float rc = Mathf.Min(.62f * r, (w * .94f) / 2.1f), y = -(under * r + rc * .9f), off = rc * 1.08f, ahead = Mathf.Min(front * .28f, gear), rod = front * .08f;
            if (ahead > .06f) foreach (int q in new[] { -1, 1 })
                {
                    Tube("t_iron", new[] { front - ahead - .001f, rc * .3f, front - ahead, rc * .86f, front - ahead + rc * .2f, rc, front + .01f, rc }, 10, q * off, y); Cap("iron", front - ahead - .0005f, rc * .86f, true, 10, q * off, y);
                    Tube("t_steel", new[] { front - ahead * .5f, rc, front - ahead * .5f + .0005f, rc * 1.12f, front - ahead * .5f + rc * .7f, rc * 1.12f, front - ahead * .5f + rc * .7f + .0005f, rc }, 10, q * off, y); int side = q;
                    if (gear > 5) Slide(() => Tube("t_steel", new[] { front - ahead - rod, rc * .34f, front - ahead * .7f, rc * .34f }, 6, side * off, y));
                }
            if (ahead > .06f && gear > 5) Slide(() => { float x = front - ahead - rod - r * .3f; Box("dark", x, x + r * .8f, s0 - off - rc * .8f, s0 + off + rc * .8f, y0 + y - rc * .7f, y0 - r * .6f); if (d.cool == "bare" || d.cool == "heavy") Ring("t_dark", x, r * .8f, r * 1.2f, r * (d.cool == "heavy" ? 2.0f : 1.72f)); });
            // the breech block with its sliding wedge and lever, a guard behind it
            Box("plate", at(.55f), at(.80f), s0 - w, s0 + w, y0 + lo, y0 + hi); Box("dark", at(.565f), at(.785f), s0 - w * .8f, s0 + w * .8f, y0 + hi, y0 + hi + .008f * k, "b");
            foreach (int q in new[] { -1, 1 }) Box("steel", at(.61f), at(.73f), s0 + (q < 0 ? -w - .004f * k : w - .01f), s0 + (q < 0 ? -w + .01f : w + .004f * k), y0 - r * 1.15f, y0 + Mathf.Min(hi * .85f, r * 1.15f));
            Box("iron", at(.745f), at(.775f), s0 + w - .002f, s0 + w + .012f * k, y0 - r * 1.6f, y0 + hi * .6f); Box("steel", at(.735f), at(.785f), s0 + w + .008f * k, s0 + w + .030f * k, y0 + hi * .35f, y0 + hi * .75f);
            Cap("disc", at(.80f) + .0005f, r * 1.25f, false, 12);
            foreach (int q in new[] { -1, 1 }) Box("iron", at(.80f), at(1), s0 + q * w * .88f - .005f * k, s0 + q * w * .88f + .005f * k, y0 + lo * .62f, y0 + hi * .15f); Box("cast", at(.80f), at(.985f), s0 - w * .87f, s0 + w * .87f, y0 + lo * .66f, y0 + lo * .56f); Box("iron", at(.975f), at(1), s0 - w * .87f, s0 + w * .87f, y0 + lo * .62f, y0 - r * 1.1f);
            // a gun that feeds itself has a housing over the barrel; a hand-loaded one is open there
            if (d.feed != "hand") { Box("cast", at(.27f), at(.56f), s0 - w * .93f, s0 + w * .93f, y0 - r * .5f, y0 + hi, "b"); Box("dark", at(.31f), at(.52f), s0 - w * .55f, s0 + w * .55f, y0 + hi, y0 + hi + .006f * k, "b"); }
        }

        void Barrel()
        {
            if (d.Big) { Cannon(); return; }
            float r = Thin, c = d.cal / 1000, end = front + .004f, start = 0; bool shortOne = front < .12f;
            // the hole in the picture is 21 hundredths of its width
            Action<float> hole = q => Cap("disc", 0, q, true, 10, 0, 0, Mathf.Min(.49f, .21f * q / Bore));
            if (d.muz == "cone")
            {
                float a = 2.1f * r, l = Mathf.Min(3.4f * c, front * .3f);
                Tube("t_dark", new[] { 0, a, l, r * 1.1f }); Tube("t_dark", new[] { l * .7f, Bore, 0, a * .93f }); Tube("t_steel", new[] { 0, a * .93f, .0004f, a }); start = l;
            }
            else if (d.muz == "brake")
            {
                float a = 1.75f * r, l = Mathf.Min(4.6f * c, front * .35f), w = l / 5; hole(a * .94f);
                Tube("t_dark", new[] { 0, a * .94f, w * .15f, a, w, a, w * 1.02f, r * 1.05f, w * 2, r * 1.05f, w * 2.02f, a, w * 3, a, w * 3.02f, r * 1.05f, w * 4, r * 1.05f, w * 4.02f, a, w * 5, a, w * 5.02f, r }, 12);
                foreach (int q in new[] { -1, 1 }) foreach (int z in new[] { 1, 3 }) Box("dark", w * z, w * (z + 1.02f), s0 - r * .9f, s0 + r * .9f, y0 + (q < 0 ? -a * .94f : r * .6f), y0 + (q < 0 ? -r * .6f : a * .94f), "fk");
                start = l;
            }
            else if (d.muz == "boost")
            {
                float a = 2.3f * r, l = Mathf.Min(5.2f * c, front * .35f); hole(r * 1.25f);
                Tube("t_cast", new[] { 0, r * 1.25f, l * .28f, r * 1.35f, l * .42f, a, l * .95f, a, l, a * .8f, l + .001f, r }, 12); start = l;
            }
            else hole(r);
            if (d.cool == "bare" || shortOne) { Tube("t_dark", new[] { start, r, start + (front - start) * .55f, r * 1.06f, start + (front - start) * .56f, r * 1.22f, end, r * 1.35f }); return; }
            if (d.cool == "heavy")
            {
                float a = 1.55f * r, x0 = Mathf.Max(start + .01f, front * .05f); Tube("t_dark", new[] { start, r * 1.1f, x0, r * 1.1f, x0 + .012f, a, front * .6f, a, front * .6f + .006f, a * 1.16f, end, a * 1.2f }, 12); return;
            }
            float open = Mathf.Max(start, front * (d.cool == "water" ? .10f : .08f)) + .006f, wide = r * (d.cool == "jacket" ? 1.95f : d.cool == "fins" ? 2.1f : 2.75f);
            Tube("t_steel", new[] { start, r * 1.05f, open, r * 1.05f }, 8);
            if (d.cool == "jacket")
            {
                string art = d.cal < 10 ? "jacket303" : "jacket50"; float[] box = GunArt.At[art]; int tiles = Mathf.Max(1, Mathf.RoundToInt((end - open) / (2 * Mathf.PI * wide * box[2] / box[3])));
                Tube("t_cast", new[] { open - .006f, r * 1.05f, open - .0055f, wide * 1.04f, open + .008f, wide * 1.04f, open + .0082f, wide });
                for (int i = 0; i < tiles; i++) Tube(art, new[] { open + .008f + (end - open - .008f) * i / tiles, wide, open + .008f + (end - open - .008f) * (i + 1) / tiles, wide }, 10, 0, 0, true, .05f, 1);
            }
            else if (d.cool == "fins")
            {
                float[] box = GunArt.At["jacket99"]; int tiles = Mathf.Max(1, Mathf.RoundToInt((end - open) / (2 * Mathf.PI * wide * box[2] / box[3])));
                for (int i = 0; i < tiles; i++) Tube("jacket99", new[] { open + (end - open) * i / tiles, wide, open + (end - open) * (i + 1) / tiles, wide }, 12, 0, 0, true, .08f, .92f);
                Tube("t_cast", new[] { open - .012f, r * 1.05f, open - .010f, wide * .9f, open, wide * 1.05f, open + .012f, wide * 1.05f, open + .013f, wide }, 12);
            }
            else
            {
                float l = end - open;
                Tube("t_cast", new[] { open - .004f, r * 1.05f, open - .003f, wide * .82f, open + .010f, wide * 1.06f, open + .030f, wide * 1.06f, open + .031f, wide, open + l * .5f, wide, end - .040f, wide, end - .039f, wide * 1.06f, end, wide * 1.06f, end + .001f, r }, 14);
                foreach (float x in new[] { open + l * .10f, open + l * .86f }) Box("steel", x, x + wide * .7f, s0 - wide * .3f, s0 + wide * .3f, y0 + wide * .9f, y0 + wide * 1.28f, "b");       // filler plugs
                Tube("t_steel", new[] { open + .012f, .30f * wide, open + .013f + wide * .5f, .30f * wide }, 8, 0, -wide * 1.15f); Cap("steel", open + .012f, .30f * wide, true, 8, 0, -wide * 1.15f); Cap("steel", open + .013f + wide * .5f, .30f * wide, false, 8, 0, -wide * 1.15f);      // steam outlet
            }
        }

        // ---- feed
        void Feed()
        {
            float c = d.cal / 1000, middle = X((b.feedFrom + b.feedTo) / 2), top = y0 + b.top * k;
            if (d.feed == "drum")
            {
                float r = d.DrumWide / 2, h = d.DrumHigh, l = Mathf.Max(c * 5.8f, .07f);
                if (d.cal < 10)                                 // a pan lying on the gun
                {
                    const int m = 20; Func<float, float, int, Vector3> p = (h1, q, j) => V(middle + q * Mathf.Cos(2 * Mathf.PI * j / m), s0 + q * Mathf.Sin(2 * Mathf.PI * j / m), h1); float[] at = { top - .012f, r * .96f, top - .006f, r, top - .012f + h * .8f, r, top - .012f + h, r * .8f };
                    for (int i = 0; i < 3; i++) for (int j = 0; j < m; j++)
                    {
                        float w = 2 * Mathf.PI * (j + .5f) / m; var t = new[] { At("t_cast", .02f + .3f * i, .9f * j / m), At("t_cast", .3f + .3f * i, .9f * j / m), At("t_cast", .3f + .3f * i, .9f * (j + 1) / m), At("t_cast", .02f + .3f * i, .9f * (j + 1) / m) };
                        Face(new[] { p(at[2 * i], at[2 * i + 1], j), p(at[2 * i + 2], at[2 * i + 3], j), p(at[2 * i + 2], at[2 * i + 3], j + 1), p(at[2 * i], at[2 * i + 1], j + 1) }, t, new Vector3(Mathf.Sin(w), .3f, -Mathf.Cos(w)));
                    }
                    foreach (int end in new[] { 0, 3 }) { var g = Enumerable.Range(0, m).Select(j => p(at[2 * end], at[2 * end + 1], j)).ToArray(); var t = Enumerable.Range(0, m).Select(j => At("drum", .5f + .48f * Mathf.Cos(2 * Mathf.PI * j / m), .5f + .48f * Mathf.Sin(2 * Mathf.PI * j / m))).ToArray(); Face(g, t, end == 0 ? Vector3.down : Vector3.up); }
                }
                else
                {
                    float up = b.top * k + r * .86f; Tube("t_cast", new[] { middle - l / 2, r * .95f, middle - l / 2 + .006f, r, middle + l / 2 - .006f, r, middle + l / 2, r * .95f }, 18, 0, up);
                    Cap("drum", middle - l / 2, r * .95f, true, 18, 0, up, .48f); Cap("drum", middle + l / 2, r * .95f, false, 18, 0, up, .48f);
                    Box("cast", middle - l * .4f, middle + l * .4f, s0 - r * .4f, s0 + r * .4f, top - .03f * k, top + r * .3f, "tb");
                }
                return;
            }
            if (d.feed == "auto")                               // rounds waiting one above the other in an open frame on the gun
            {
                float r = .72f * c, l = Mathf.Min(5.4f * c, (b.rear - b.front) * k * fit * .6f), high = d.Atop, w = Mathf.Min(d.HalfWidth, 2.2f * r); int row = w > 2 * r + .004f ? 2 : 1;
                Box("cast", middle - l * .55f, middle + l * .55f, s0 - w, s0 + w, top - .02f * k, top + .10f * high);
                foreach (float x in new[] { -.42f, .42f }) foreach (int q in new[] { -1, 1 }) Box("iron", middle + x * l - .06f * l, middle + x * l + .06f * l, s0 + q * w - .005f, s0 + q * w + .005f, top + .05f * high, top + high * .98f);
                foreach (float x in new[] { -.42f, .42f }) Box("iron", middle + x * l - .06f * l, middle + x * l + .06f * l, s0 - w, s0 + w, top + high * .94f, top + high);
                for (int j = 0; j < 2; j++) for (int i = 0; i < row; i++) Round(middle, new Vector2(s0 + (i - (row - 1) / 2f) * 2.06f * r, top + .10f * high + r * (1.02f + 2.02f * j)), l, r, d.Order[(i + j * row) % d.Order.Length], 0);
                return;
            }
            if (!d.OneByOne) Belt(middle, lastInRow);
        }

        // the tip of each kind of round, as on the window's belt; Ball: bare copper
        static readonly Dictionary<string, string> Tips = new Dictionary<string, string> { { "AP", "black" }, { "API", "iron" }, { "INC", "red" }, { "HE", "brass" }, { "MINE", "olive" } };

        /// <summary>Real rounds in steel links (User, 2026-12-30: "model the rounds in the belt better than those stickers"). The belt leaves the feed opening and hangs down beside the gun, as far as the next gun leaves room.</summary>
        void Belt(float middle, bool free)
        {
            float c = d.cal / 1000, r = .72f * c, pitch = 1.98f * r, room = free ? this.room : d.gx - 2 * d.HalfWidth, side = (b.feedSide + .0005f) * k; if (room < 2.4f * r) return;
            float length = Mathf.Min(c * Mathf.Max(6, 10 * Mathf.Min(1, Mathf.Pow(13 / d.cal, .75f))), 1.2f * (b.feedTo - b.feedFrom) * k * fit), off = Mathf.Min(r * 4.2f, room - 1.2f * r), y = y0 + b.feedUp * k, down = Mathf.Max(float.IsNaN(hang) ? Foot * .3f + r : hang, d.ny > 1 ? y0 - d.gy * .4f : 0);
            float bend = Mathf.Min(off * .85f, Mathf.Max(r, y - down)); var line = new List<Vector2> { new Vector2(s0 + side - r * .4f, y), new Vector2(s0 + side + off - bend, y) };
            for (int i = 1; i <= 6; i++) { float a = Mathf.PI / 2 * i / 6; line.Add(new Vector2(s0 + side + off - bend + bend * Mathf.Sin(a), y - bend + bend * Mathf.Cos(a))); }
            line.Add(new Vector2(s0 + side + off, Mathf.Min(down, y - bend))); string[] order = d.belt.Split(','); float next = 0, run = 0; int n = 0;
            for (int i = 0; i < line.Count - 1 && n < 14; i++)
            {
                float step = (line[i + 1] - line[i]).magnitude; if (step < 1e-6f) continue; Vector2 way = (line[i + 1] - line[i]) / step;
                for (; next <= run + step && n < 14; next += pitch, n++) Round(middle, line[i] + way * (next - run), length, r, order[n % order.Length], Mathf.Atan2(way.y, way.x));
                run += step;
            }
        }

        static Vector2 Flat(string art, float u, float v) { return At(art, .3f + .4f * Mathf.Clamp01(u), .3f + .4f * Mathf.Clamp01(v)); }

        void Round(float middle, Vector2 at, float length, float r, string kind, float turn)
        {
            float x0 = middle - length / 2; const int m = 6;     // nose forwards: tip, bullet, neck, case, base
            float[] x = { 0, .13f, .27f, .36f, 1 }, q = { 0, .72f * r * .62f / .72f, .68f * r, r, r };
            Func<int, int, Vector3> p = (i, j) => { float a = turn + 2 * Mathf.PI * (j + .5f) / m; return V(x0 + x[i] * length, at.x + q[i] * Mathf.Cos(a), at.y + q[i] * Mathf.Sin(a)); };
            for (int j = 0; j < m; j++)
            {
                float a = turn + 2 * Mathf.PI * (j + 1) / m; var o = new Vector3(Mathf.Cos(a), Mathf.Sin(a), .2f); string tip; bool bare = !Tips.TryGetValue(kind, out tip);
                // copper: the bullets on the belt's picture
                Func<float, float, Vector2> color = (u, v) => bare ? At("belt", .10f + .06f * u, .055f + .02f * v) : Flat(tip, u, v);
                Face(new[] { p(0, j), p(1, j), p(1, j + 1) }, new[] { color(.5f, 0), color(0, 1), color(1, 1) }, o);
                Face(new[] { p(1, j), p(2, j), p(2, j + 1), p(1, j + 1) }, new[] { At("belt", .10f, .055f), At("belt", .16f, .055f), At("belt", .16f, .075f), At("belt", .10f, .075f) }, o);
                for (int i = 2; i < 4; i++) Face(new[] { p(i, j), p(i + 1, j), p(i + 1, j + 1), p(i, j + 1) }, new[] { Flat("brass", x[i], j / 6f), Flat("brass", x[i + 1], j / 6f), Flat("brass", x[i + 1], (j + 1) / 6f), Flat("brass", x[i], (j + 1) / 6f) }, o);
                // the link: a band round the case that touches the next one
                Func<float, int, Vector3> w = (z, i) => { float g = turn + 2 * Mathf.PI * (i + .5f) / m; return V(x0 + z * length, at.x + 1.14f * r * Mathf.Cos(g), at.y + 1.14f * r * Mathf.Sin(g)); };
                Face(new[] { w(.50f, j), w(.68f, j), w(.68f, j + 1), w(.50f, j + 1) }, new[] { Flat("cast", 0, 0), Flat("cast", 1, 0), Flat("cast", 1, 1), Flat("cast", 0, 1) }, o);
            }
            Face(Enumerable.Range(0, m).Select(j => p(4, j)).ToArray(), Enumerable.Range(0, m).Select(j => Flat("brass", .5f + .5f * Mathf.Cos(j * Mathf.PI / 3), .5f + .5f * Mathf.Sin(j * Mathf.PI / 3))).ToArray(), Vector3.back);
        }

        // ---- the frame that carries the guns
        void Frame(float low)
        {
            float w = d.HalfWidth * .62f, W = (d.nx - 1) * d.gx / 2, xa = X(b.front + (b.rear - b.front) * .30f), xb = X(b.front + (b.rear - b.front) * .78f), t = .024f * Mathf.Max(1, k);
            for (int e = 0; e < 2; e++)
            {
                float x = e == 0 ? xa : xb;
                if (d.nx > 1) Box("iron", x - t, x + t, -W - w - .012f, W + w + .012f, 0, .012f);
                for (int j = 0; j < d.ny; j++)
                {
                    float under = low + j * d.gy + b.under * k; if (j > 0) Box("iron", x - t * .8f, x + t * .8f, -W - d.HalfWidth - .014f, W + d.HalfWidth + .014f, under - .014f, under - .002f);
                    for (int i = 0; i < d.nx; i++) { float s = -W + i * d.gx; if (j == 0) { Box("black", x - t * .62f, x + t * .62f, s - w * .55f, s + w * .55f, .010f, under + .006f, "tb"); if (d.nx == 1) Box("steel", x - t, x + t, s - w, s + w, 0, .012f); } }
                }
                if (d.ny > 1) foreach (int q in new[] { -1, 1 }) { float s = q * (W + d.HalfWidth + .009f); Box("iron", x - t * .5f, x + t * .5f, s - .005f, s + .005f, 0, low + (d.ny - 1) * d.gy + b.under * k); }
            }
            if (d.ny > 1 && d.nx == 1) foreach (float x in new[] { xa, xb }) Box("iron", x - t, x + t, -d.HalfWidth - .014f, d.HalfWidth + .014f, 0, .012f);
            if (d.nx > 1) foreach (int q in new[] { -1, 1 }) Box("iron", xa - t, xb + t, q * W * .5f - .016f, q * W * .5f + .016f, .0005f, .010f);       // ties the two crossbars
        }

        // the barrels' corners come last, so that the plugin can move them alone
        void Join(GunModel m)
        {
            m.mesh = kit.Ready(0, false, 38); m.slides = m.slid = m.mesh.vertices.Count; if (moving.Faces == 0) return;
            PartMesh more = moving.Ready(0, false, 38); m.mesh.vertices.AddRange(more.vertices); m.mesh.normals.AddRange(more.normals); m.mesh.uv.AddRange(more.uv); m.mesh.triangles.AddRange(more.triangles.Select(i => i + m.slides)); m.slid = m.mesh.vertices.Count;
        }

        /// <summary>The guns of a turret, without the frame, as they lie about their pivot: X = right, Y = up, Z = where they shoot. pivot: metres from the muzzles back to it; left: how far
        /// the middle of the guns stands to the left; room: for the belt of the outermost gun; whole: false = only the barrels, for a ball mount.</summary>
        internal static GunModel Loose(GunDesign d, float pivot, float left, float room, bool whole, float fit = 1)
        {
            var g = new GunBuilder(d) { fit = fit, room = room, gear = d.Closed ? Mathf.Max(0, d.ring * .42f - (pivot - d.Front)) : d.mount == "sock" ? 0 : 9 }; var m = new GunModel(); float H = (d.ny - 1) * d.gy / 2;
            g.hang = -H + g.b.under * g.k - .16f;
            for (int j = 0; j < d.ny; j++) for (int i = 0; i < d.nx; i++)
                {
                    g.s0 = left + d.Place(i); g.y0 = -H + j * d.gy; g.lastInRow = i == d.nx - 1; g.Barrel(); if (whole) { g.Receiver(); g.Feed(); }
                    m.muzzles.Add(new Vector3(-g.s0, g.y0, pivot)); m.ejects.Add(new Vector3(-g.s0, g.y0 + g.b.under * g.k, pivot - g.X((g.b.feedFrom + g.b.feedTo) / 2)));
                }
            g.Join(m);
            for (int i = 0; i < m.mesh.vertices.Count; i++) { Vector3 v = m.mesh.vertices[i], n = m.mesh.normals[i]; m.mesh.vertices[i] = new Vector3(v.x, -v.z, pivot + v.y); m.mesh.normals[i] = new Vector3(n.x, -n.z, n.y); }
            return m;
        }

        public static GunModel Build(GunDesign d)
        {
            var g = new GunBuilder(d); var m = new GunModel(); float low = Mathf.Max(Foot - g.b.under * g.k, d.cool == "water" ? g.Thin * 4.02f : 0), W = (d.nx - 1) * d.gx / 2;
            for (int j = 0; j < d.ny; j++) for (int i = 0; i < d.nx; i++)
                {
                    g.s0 = -W + i * d.gx; g.y0 = low + j * d.gy; g.lastInRow = i == d.nx - 1; g.Barrel(); g.Receiver(); g.Feed();
                    m.muzzles.Add(new Vector3(g.s0, g.y0, -g.attach)); m.ejects.Add(new Vector3(g.s0, g.y0 + g.b.under * g.k, g.X((g.b.feedFrom + g.b.feedTo) / 2) - g.attach));
                }
            g.Frame(low); g.Join(m);
            Func<Vector3, Vector3> turn = v => new Vector3(-v.x, -v.z, -v.y);
            for (int i = 0; i < m.mesh.vertices.Count; i++) { m.mesh.vertices[i] = turn(m.mesh.vertices[i]) - new Vector3(0, 0, g.attach); m.mesh.normals[i] = turn(m.mesh.normals[i]); }
            float high = low + (d.ny - 1) * d.gy + g.b.top * g.k, rear = d.Length - g.attach, r = 2 * g.Thin; if (d.feed == "drum") high += d.DrumHigh * .9f; else high += d.Atop;
            m.boxes.Add(new[] { new Vector3(0, high / 2, (d.Front - g.attach + rear) / 2), new Vector3(d.Wide, high, rear - d.Front + g.attach) });
            m.boxes.Add(new[] { new Vector3(0, low + (d.ny - 1) * d.gy / 2, d.Front / 2 - g.attach), new Vector3(2 * W + 2 * r, (d.ny - 1) * d.gy + 2 * r, d.Front) });
            return m;
        }
    }
}
