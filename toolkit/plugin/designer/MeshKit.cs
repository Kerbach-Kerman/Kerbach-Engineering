// Builds the meshes of designed parts while the game runs: the tools of toolkit/jetkit.py and propkit.py, in C#. Knows no family of parts.
// Measures are metres in the drawing's own axes: x runs backwards along the part, r is the distance from the centre line, a the angle in degrees
// (0 = the part's one side, 90 = top). A face's corners run anticlockwise seen from outside. Ready() turns all of it into the axes of a KSP part:
// y forward, z towards the belly, clockwise faces. The pictures are kerbach.png (bands.py) and kerbach_radial.png (radial_sheet.py).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>One mesh, ready for Unity.</summary>
    public class PartMesh
    {
        public List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> triangles = new List<int>();
    }

    /// <summary>A place on the part with axes of its own: across = around the part, out = away from the centre line, ahead = forwards.</summary>
    public struct Frame
    {
        public Vector3 at, across, away, ahead;
        public Vector3 On(float x, float y, float z) { return at + across * x + away * y + ahead * z; }
        public Vector3 On(Vector3 p) { return On(p.x, p.y, p.z); }
        /// <summary>Turned round its own "across", so that the front dips towards the centre line.</summary>
        public Frame Tilt(float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Frame { at = at, across = across, away = away * c + ahead * s, ahead = ahead * c - away * s };
        }
        /// <summary>For things that stand up from the part: their length runs outwards instead of forwards.</summary>
        public Frame Standing() { return new Frame { at = at, across = across, away = ahead * -1, ahead = away }; }
        /// <summary>For things whose length runs around the part.</summary>
        public Frame Lying() { return new Frame { at = at, across = ahead * -1, away = away, ahead = across }; }
    }

    public struct Spot { public float x, r, a; public Spot(float x, float r, float a) { this.x = x; this.r = r; this.a = a; } }

    public class MeshKit
    {
        // ---- the shared picture, as in bands.py
        const float Size = 2048, PixelsPerMetre = 640;
        static readonly Dictionary<string, int[]> Bands = new Dictionary<string, int[]> { { "paint", new[] { 0, 512 } }, { "steel", new[] { 512, 896 } }, { "heat", new[] { 896, 1280 } },
            { "cast", new[] { 1280, 1536 } }, { "alu", new[] { 1536, 1728 } }, { "blade", new[] { 1728, 1856 } }, { "dark", new[] { 1856, 1920 } }, { "swatch", new[] { 1920, 2048 } } };
        static readonly string[] Swatches = { "copper", "black", "orange", "red", "brass", "iron", "white", "blue" };

        public static float V(string band, float t) { int[] b = Bands[band]; return 1 - (b[0] + 7 + (b[1] - b[0] - 14) * t) / Size; }
        static bool Plain(string look) { return !Bands.ContainsKey(look); }
        /// <summary>A place on one of the plain colors.</summary>
        public static Vector2 Color(string name, float u, float t) { return new Vector2((Array.IndexOf(Swatches, name) + .15f + .7f * Mathf.Clamp01(u)) / Swatches.Length, V("swatch", .1f + .8f * Mathf.Clamp01(t))); }
        /// <summary>A pixel row of kerbach_radial.png.</summary>
        public static float Row(float y) { return 1 - y / 1024; }

        // ---- the mesh
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> spots = new List<Vector2>();
        readonly List<int> starts = new List<int>();
        /// <summary>Moves every corner made so far.</summary>
        public void Change(Func<Vector3, Vector3> to) { for (int i = 0; i < points.Count; i++) points[i] = to(points[i]); }
        public int Faces { get { return starts.Count; } }

        /// <summary>One face of three or more corners, anticlockwise seen from outside.</summary>
        public void Face(Vector3[] p, Vector2[] t) { starts.Add(points.Count); points.AddRange(p); spots.AddRange(t); }
        void Face(string color, params Vector3[] p)
        {
            var t = new Vector2[p.Length];
            for (int i = 0; i < p.Length; i++) t[i] = Color(color, i == 1 || i == 2 ? .7f : .3f, i > 1 ? .7f : .3f);
            Face(p, t);
        }

        public static Vector3 At(float x, float r, float a) { return new Vector3(r * Mathf.Cos(a * Mathf.Deg2Rad), r * Mathf.Sin(a * Mathf.Deg2Rad), -x); }

        public static Frame On(float x, float r, float a)
        {
            var away = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0); var ahead = new Vector3(0, 0, 1);
            return new Frame { at = At(x, r, a), across = Vector3.Cross(away, ahead), away = away, ahead = ahead };
        }

        /// <summary>A shape turned round the part's centre line, or round a line of its own (its "ahead"). path: x, r, x, r ... from front to rear for an
        /// outside, from rear to front for an inside. from, to: which share of the band's height it takes; shift, repeat: round the band.</summary>
        public void Lathe(string look, float[] path, int around = 32, Frame? own = null, float from = 0, float to = 1, float shift = 0, float repeat = 1, Func<float, float, float> radius = null)
        {
            int n = path.Length / 2;
            var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + new Vector2(path[2 * i] - path[2 * i - 2], path[2 * i + 1] - path[2 * i - 1]).magnitude;
            Frame f = own ?? new Frame { across = Vector3.right, away = Vector3.up, ahead = Vector3.forward };
            Func<float, float, float, Vector3> p = (x, r, a) => { if (radius != null) r = radius(r, a); return f.On(r * Mathf.Cos(a * Mathf.Deg2Rad), r * Mathf.Sin(a * Mathf.Deg2Rad), -x); };
            bool plain = Plain(look);
            for (int i = 0; i < n - 1; i++)
            {
                float x0 = path[2 * i], r0 = path[2 * i + 1], x1 = path[2 * i + 2], r1 = path[2 * i + 3];
                float v0 = plain ? 0 : V(look, from + (to - from) * along[i] / along[n - 1]), v1 = plain ? 0 : V(look, from + (to - from) * along[i + 1] / along[n - 1]);
                for (int j = 0; j < around; j++)
                {
                    float a0 = 360f * j / around, a1 = 360f * (j + 1) / around, u0 = shift + repeat * j / around, u1 = shift + repeat * (j + 1) / around;
                    var q = new List<Vector3> { p(x0, r0, a0), p(x1, r1, a0), p(x1, r1, a1), p(x0, r0, a1) };
                    var t = plain ? new List<Vector2> { Color(look, .3f, .3f), Color(look, .3f, .7f), Color(look, .7f, .7f), Color(look, .7f, .3f) }
                        : new List<Vector2> { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
                    if (r0 < 1e-6f) { q.RemoveAt(3); t.RemoveAt(3); } else if (r1 < 1e-6f) { q.RemoveAt(2); t.RemoveAt(2); }
                    Face(q.ToArray(), t.ToArray());
                }
            }
        }

        /// <summary>A strip of skin between two angles: rows of (x, r). turned: seen from inside.</summary>
        public void Strip(string look, float[] path, float a0, float a1, int around, bool turned = false, float from = 0, float to = 1, float lower = 0)
        {
            int n = path.Length / 2;
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    float b0 = a0 + (a1 - a0) * j / around, b1 = a0 + (a1 - a0) * (j + 1) / around, v0 = from + (to - from) * i / (n - 1), v1 = from + (to - from) * (i + 1) / (n - 1);
                    var q = new[] { At(path[2 * i], path[2 * i + 1] - lower, b0), At(path[2 * i + 2], path[2 * i + 3] - lower, b0), At(path[2 * i + 2], path[2 * i + 3] - lower, b1), At(path[2 * i], path[2 * i + 1] - lower, b1) };
                    var t = Plain(look) ? new[] { Color(look, .3f, .3f), Color(look, .3f, .7f), Color(look, .7f, .7f), Color(look, .7f, .3f) }
                        : new[] { new Vector2(b0 / 360, V(look, v0)), new Vector2(b0 / 360, V(look, v1)), new Vector2(b1 / 360, V(look, v1)), new Vector2(b1 / 360, V(look, v0)) };
                    if (turned) { Array.Reverse(q); Array.Reverse(t); }
                    Face(q, t);
                }
        }

        /// <summary>A box with its edges cut off; w around the part, h outwards, l along it.</summary>
        public void Box(string look, Frame f, float w, float h, float l, float cut = .012f)
        {
            var half = new[] { w / 2, h / 2, l / 2 };
            cut = Mathf.Min(cut, Mathf.Min(w, Mathf.Min(h, l)) * .35f);
            // a corner next to the face that looks along axis k
            Func<int, int, int, int, Vector3> corner = (k, sx, sy, sz) =>
            {
                var s = new[] { sx, sy, sz }; var p = new float[3];
                for (int i = 0; i < 3; i++) p[i] = s[i] * (half[i] - (i == k ? 0 : cut));
                return new Vector3(p[0], p[1], p[2]);
            };
            Action<Vector3, Vector3[]> put = (n, p) =>
            {
                // seen from outside anticlockwise, whichever way it was listed
                if (Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), n) < 0) Array.Reverse(p);
                var t = new Vector2[p.Length];
                int k = Mathf.Abs(n.x) >= Mathf.Abs(n.y) && Mathf.Abs(n.x) >= Mathf.Abs(n.z) ? 0 : Mathf.Abs(n.y) >= Mathf.Abs(n.z) ? 1 : 2;
                for (int i = 0; i < p.Length; i++)
                {
                    float u = k == 0 ? p[i].z : p[i].x, v = k == 1 ? p[i].z : p[i].y;
                    t[i] = Plain(look) ? Color(look, .5f + u, .5f + v) : new Vector2(u * PixelsPerMetre / Size, V(look, Mathf.Clamp01(.5f + v * PixelsPerMetre / (Bands[look][1] - Bands[look][0]))));
                    p[i] = f.On(p[i]);
                }
                Face(p, t);
            };
            var sign = new[] { -1, 1 };
            for (int k = 0; k < 3; k++)
                foreach (int s in sign)
                {
                    int kk = k; Func<int, int, Vector3> c = (p, q) => kk == 0 ? corner(0, s, p, q) : kk == 1 ? corner(1, p, s, q) : corner(2, p, q, s);
                    var n = new Vector3(k == 0 ? s : 0, k == 1 ? s : 0, k == 2 ? s : 0);
                    put(n, new[] { c(-1, -1), c(1, -1), c(1, 1), c(-1, 1) });
                }
            foreach (int s in sign) foreach (int t in sign)
                {
                    put(new Vector3(s, t, 0), new[] { corner(0, s, t, -1), corner(0, s, t, 1), corner(1, s, t, 1), corner(1, s, t, -1) });
                    put(new Vector3(s, 0, t), new[] { corner(0, s, -1, t), corner(0, s, 1, t), corner(2, s, 1, t), corner(2, s, -1, t) });
                    put(new Vector3(0, s, t), new[] { corner(1, -1, s, t), corner(1, 1, s, t), corner(2, 1, s, t), corner(2, -1, s, t) });
                    foreach (int u in sign) put(new Vector3(s, t, u), new[] { corner(0, s, t, u), corner(1, s, t, u), corner(2, s, t, u) });
                }
        }

        /// <summary>A round bar with closed ends, along the frame's "ahead".</summary>
        public void Bar(string look, Frame f, float radius, float length, int around = 14, float cut = .01f)
        {
            float h = length / 2; cut = Mathf.Min(cut, Mathf.Min(radius, length) * .4f);
            Lathe(look, new[] { -h, 0, -h, radius - cut, -h + cut, radius, h - cut, radius, h, radius - cut, h, 0 }, around, f, 0, 1, 0, Mathf.Max(.1f, 2 * Mathf.PI * radius * PixelsPerMetre / Size));
        }

        /// <summary>A tube through these places, with rounded corners.</summary>
        public void Pipe(string color, float radius, int around, int smooth, params Spot[] through)
        {
            var given = new List<Vector3>();
            foreach (Spot s in through) given.Add(At(s.x, s.r, s.a));
            Pipe(color, radius, around, smooth, given);
        }

        public void Pipe(string color, float radius, int around, int smooth, List<Vector3> given)
        {
            var path = new List<Vector3> { given[0] };
            for (int i = 1; i < given.Count - 1; i++)
            {
                Vector3 a = given[i - 1], b = given[i], c = given[i + 1];
                float k = Mathf.Min(.45f, .07f / Mathf.Max(1e-6f, Mathf.Min((a - b).magnitude, (c - b).magnitude)));
                Vector3 p = Vector3.Lerp(b, a, k), q = Vector3.Lerp(b, c, k);
                for (int s = 0; s <= smooth; s++) { float t = (float)s / smooth; path.Add(Vector3.Lerp(Vector3.Lerp(p, b, t), Vector3.Lerp(b, q, t), t)); }
            }
            path.Add(given[given.Count - 1]);
            Vector3 side = Vector3.zero; var rings = new List<Vector3[]>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 way = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) side = Vector3.Cross(way, Mathf.Abs(way.x) < .7f ? Vector3.right : Vector3.up);
                side = (side - way * Vector3.Dot(side, way)).normalized;
                Vector3 other = Vector3.Cross(way, side);
                var ring = new Vector3[around];
                for (int j = 0; j < around; j++) { float w = 2 * Mathf.PI * j / around; ring[j] = path[i] + (side * Mathf.Cos(w) + other * Mathf.Sin(w)) * radius; }
                rings.Add(ring);
            }
            for (int i = 0; i < rings.Count - 1; i++)
                for (int j = 0; j < around; j++) { int k = (j + 1) % around; Face(color, rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]); }
        }

        /// <summary>A ring of bolt heads that look forwards.</summary>
        public void Bolts(string color, float x, float r, int count, float size, float first = 0)
        {
            for (int k = 0; k < count; k++)
            {
                Frame f = On(x, r, first + 360f * k / count);
                var low = new Vector3[4]; var high = new Vector3[4];
                for (int j = 0; j < 4; j++) { float w = Mathf.PI / 2 * j + Mathf.PI / 4, c = size * Mathf.Cos(w), s = size * Mathf.Sin(w); low[j] = f.On(c, s, 0); high[j] = f.On(c * .8f, s * .8f, size); }
                Face(color, high[0], high[1], high[2], high[3]);
                for (int j = 0; j < 4; j++) { int i = (j + 1) % 4; Face(color, low[j], low[i], high[i], high[j]); }
            }
        }

        // ---- pieces of radial engines and propellers, on kerbach_radial.png

        /// <summary>A cylinder with cooling fins standing on the engine: out, radius, out, radius ... top, bottom: the picture's pixel rows of its fins.</summary>
        public void Ribbed(Frame f, float[] path, float top, float bottom, int around, float widen = 1, float repeat = 1)
        {
            int n = path.Length / 2; var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + new Vector2(path[2 * i] - path[2 * i - 2], path[2 * i + 1] - path[2 * i - 1]).magnitude;
            Func<int, float, Vector3> p = (k, t) => f.On(path[2 * k + 1] * widen * Mathf.Cos(t), path[2 * k], path[2 * k + 1] * Mathf.Sin(t));
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    float t0 = 2 * Mathf.PI * j / around, t1 = 2 * Mathf.PI * (j + 1) / around, u0 = repeat * j / around, u1 = repeat * (j + 1) / around, v0 = Row(top + (bottom - top) * along[i] / along[n - 1]), v1 = Row(top + (bottom - top) * along[i + 1] / along[n - 1]);
                    var q = new List<Vector3> { p(i, t0), p(i + 1, t0), p(i + 1, t1), p(i, t1) }; var t = new List<Vector2> { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
                    if (path[2 * i + 3] < 1e-6f) { q.RemoveAt(2); t.RemoveAt(2); }
                    Face(q.ToArray(), t.ToArray());
                }
        }

        /// <summary>The rounded cover over a valve.</summary>
        public void Rocker(Frame f, float aside, float w, float h, float l)
        {
            w /= 2; h /= 2; l /= 2; var g = new List<Vector3>();
            foreach (float[] s in new[] { new[] { -h, 1 }, new[] { h * .4f, 1 }, new[] { h, .6f } })
                foreach (int[] c in new[] { new[] { -1, -1 }, new[] { 1, -1 }, new[] { 1, 1 }, new[] { -1, 1 } }) g.Add(f.On(aside + c[0] * w * s[1], s[0], c[1] * l * s[1]));
            foreach (int i in new[] { 0, 4 })
                for (int j = 0; j < 4; j++)
                {
                    float b = i == 0 ? 384 : 392, u = j % 2 * .125f;
                    Face(new[] { g[i + 4 + j], g[i + 4 + (j + 1) % 4], g[i + (j + 1) % 4], g[i + j] }, new[] { new Vector2(u + .01f, Row(b + 4)), new Vector2(u + .115f, Row(b + 4)), new Vector2(u + .115f, Row(b + 118)), new Vector2(u + .01f, Row(b + 118)) });
                }
            Face(new[] { g[11], g[10], g[9], g[8] }, new[] { new Vector2(.005f, Row(388)), new Vector2(.12f, Row(388)), new Vector2(.12f, Row(508)), new Vector2(.005f, Row(508)) });
        }

        /// <summary>Where a blade is on the picture: u at root and tip, pixel row of its front and of its back, height of a row.</summary>
        public struct BladeLook { public float root, tip, front, back, high; }

        /// <summary>Propeller blades: radius, chord, thickness, pitch in degrees, again and again from root to tip. Clockwise seen from the cockpit;
        /// other: for a propeller that turns the other way.</summary>
        public void Blades(float x, int count, float[] st, float first, BladeLook look, bool other)
        {
            var section = new[] { .5f, 0, .28f, .42f, -.12f, .5f, -.5f, 0, -.12f, -.32f, .28f, -.34f }; const int k = 6;
            int n = st.Length / 4; float R = st[4 * n - 4], side = other ? -1 : 1;
            Func<float, float> U = r => look.root + (look.tip - look.root) * r / R;
            Func<int, int, float> W = (s, j) => Row((j < 3 ? look.front : look.back) + look.high * (.5f - section[2 * (s % k)]));
            for (int b = 0; b < count; b++)
            {
                Frame f = On(x, 0, first + 360f * b / count); var rings = new Vector3[n][];
                for (int i = 0; i < n; i++)
                {
                    float w = st[4 * i + 3] * Mathf.Deg2Rad, c = Mathf.Cos(w), s = Mathf.Sin(w); rings[i] = new Vector3[k];
                    for (int j = 0; j < k; j++) { float p = section[2 * j] * st[4 * i + 1], q = section[2 * j + 1] * st[4 * i + 2]; rings[i][j] = f.On(side * (s * q - c * p), st[4 * i], s * p + c * q); }
                }
                for (int i = 0; i < n - 1; i++)
                    for (int j = 0; j < k; j++)
                    {
                        int l = (j + 1) % k; float u0 = U(st[4 * i]), u1 = U(st[4 * i + 4]);
                        Put(new[] { rings[i][j], rings[i][l], rings[i + 1][l], rings[i + 1][j] }, new[] { new Vector2(u0, W(j, j)), new Vector2(u0, W(l, j)), new Vector2(u1, W(l, j)), new Vector2(u1, W(j, j)) }, other);
                    }
                var end = new Vector2[k]; for (int j = 0; j < k; j++) end[j] = new Vector2(U(.99f * R), W(j, 0));
                Put((Vector3[])rings[n - 1].Clone(), end, other);
            }
        }

        void Put(Vector3[] p, Vector2[] t, bool turn) { if (turn) { Array.Reverse(p); Array.Reverse(t); } Face(p, t); }

        /// <summary>The blurred disc of a turning propeller; middle and radius on the picture in pixels.</summary>
        public void Disc(float x, float R, float middleX, float middleY, float radius, int around = 48)
        {
            for (int j = 0; j < around; j++)
            {
                float a0 = 360f * j / around, a1 = 360f * (j + 1) / around;
                Func<float, float, Vector2> t = (r, a) => new Vector2((middleX + radius * r * Mathf.Cos(a * Mathf.Deg2Rad)) / 1024, Row(middleY + radius * r * Mathf.Sin(a * Mathf.Deg2Rad)));
                Face(new[] { At(x - .002f, 0, 0), At(x - .002f, R, a0), At(x - .002f, R, a1) }, new[] { t(0, 0), t(1, a0), t(1, a1) });
                Face(new[] { At(x + .002f, 0, 0), At(x + .002f, R, a1), At(x + .002f, R, a0) }, new[] { t(0, 0), t(1, a1), t(1, a0) });
            }
        }

        // ---- the finished mesh

        struct Key : IEquatable<Key>
        {
            readonly int x, y, z;
            public Key(Vector3 p, float grid) { x = Mathf.RoundToInt(p.x / grid); y = Mathf.RoundToInt(p.y / grid); z = Mathf.RoundToInt(p.z / grid); }
            public bool Equals(Key o) { return x == o.x && y == o.y && z == o.z; }
            public override int GetHashCode() { return x * 73856093 ^ y * 19349663 ^ z * 83492791; }
        }

        /// <summary>In the axes of the part. joint: the x that lies in the part's middle, y = 0; turned: the whole thing faces backwards. Faces that meet at
        /// less than "sharp" degrees share one smooth surface.</summary>
        public PartMesh Ready(float joint, bool turned, float sharp = 38)
        {
            int faces = starts.Count; var normal = new Vector3[faces]; var weight = new Vector3[faces]; float limit = Mathf.Cos(sharp * Mathf.Deg2Rad);
            var place = new int[points.Count]; var known = new Dictionary<Key, int>(); var meet = new List<List<int>>();
            for (int f = 0; f < faces; f++)
            {
                int a = starts[f], b = f + 1 < faces ? starts[f + 1] : points.Count; Vector3 sum = Vector3.zero;
                for (int i = a + 1; i < b - 1; i++) sum += Vector3.Cross(points[i] - points[a], points[i + 1] - points[a]);
                weight[f] = sum; float m = sum.magnitude; normal[f] = m > 1e-12f ? sum / m : Vector3.zero;
                for (int i = a; i < b; i++)
                {
                    var key = new Key(points[i], 2e-4f); int at;
                    if (!known.TryGetValue(key, out at)) { known[key] = at = meet.Count; meet.Add(new List<int>()); }
                    place[i] = at; meet[at].Add(f);
                }
            }
            var mesh = new PartMesh(); var same = new Dictionary<long, List<int>>();
            for (int f = 0; f < faces; f++)
            {
                if (normal[f] == Vector3.zero) continue;
                int a = starts[f], b = f + 1 < faces ? starts[f + 1] : points.Count; var made = new int[b - a];
                for (int i = a; i < b; i++)
                {
                    Vector3 n = Vector3.zero;
                    foreach (int g in meet[place[i]]) if (g == f || Vector3.Dot(normal[g], normal[f]) > limit) n += weight[g];
                    n = n.magnitude > 1e-12f ? n / n.magnitude : normal[f];
                    // a corner is shared where place, picture and smooth surface are the same
                    List<int> near; if (!same.TryGetValue(place[i], out near)) same[place[i]] = near = new List<int>();
                    Vector3 way = Way(n, turned); int v = near.FindIndex(o => (mesh.uv[o] - spots[i]).sqrMagnitude < 1e-9f && Vector3.Dot(mesh.normals[o], way) > .9999f);
                    if (v >= 0) made[i - a] = near[v];
                    else
                    {
                        Vector3 p = points[i]; p.z += joint; made[i - a] = mesh.vertices.Count; near.Add(mesh.vertices.Count);
                        mesh.vertices.Add(Way(p, turned)); mesh.normals.Add(way); mesh.uv.Add(spots[i]);
                    }
                }
                bool hollow = false; for (int i = a + 1; i < b - 1 && !hollow; i++) hollow = Vector3.Dot(Vector3.Cross(points[i] - points[a], points[i + 1] - points[a]), normal[f]) < -1e-8f;
                if (hollow) Ears(mesh.triangles, made, a, normal[f]);
                else for (int i = 1; i < made.Length - 1; i++) { mesh.triangles.Add(made[0]); mesh.triangles.Add(made[i + 1]); mesh.triangles.Add(made[i]); }
            }
            return mesh;
        }

        /// <summary>Triangles for an outline with hollows: cuts off one corner after the other that has no other corner in it.</summary>
        void Ears(List<int> triangles, int[] made, int a, Vector3 n)
        {
            var left = new List<int>(); for (int i = 0; i < made.Length; i++) left.Add(i);
            Func<Vector3, Vector3, Vector3, float> area = (p, q, r) => Vector3.Dot(Vector3.Cross(q - p, r - p), n);
            while (left.Count > 2)
            {
                int best = -1; float most = float.NegativeInfinity;
                for (int k = 0; k < left.Count; k++)
                {
                    int i0 = left[(k + left.Count - 1) % left.Count], i1 = left[k], i2 = left[(k + 1) % left.Count]; Vector3 p = points[a + i0], q = points[a + i1], r = points[a + i2]; float size = area(p, q, r);
                    if (size > 0) foreach (int o in left) { if (o == i0 || o == i1 || o == i2) continue; Vector3 v = points[a + o]; if (area(p, q, v) > 1e-9f && area(q, r, v) > 1e-9f && area(r, p, v) > 1e-9f) { size = float.NegativeInfinity; break; } }
                    // the roundest corner first, or the least harm where the outline crosses itself
                    if (size > 0) size /= (q - p).sqrMagnitude + (r - q).sqrMagnitude + (p - r).sqrMagnitude;
                    if (size > most || best < 0) { most = size; best = k; }
                }
                int c = left.Count; if (most > 0) { triangles.Add(made[left[(best + c - 1) % c]]); triangles.Add(made[left[(best + 1) % c]]); triangles.Add(made[left[best]]); }
                left.RemoveAt(best);
            }
        }

        /// <summary>From the drawing's axes to the part's. Mirrors, so faces change their direction.</summary>
        public static Vector3 Way(Vector3 p, bool turned) { return turned ? new Vector3(p.x, -p.z, -p.y) : new Vector3(-p.x, p.z, -p.y); }
    }
}
