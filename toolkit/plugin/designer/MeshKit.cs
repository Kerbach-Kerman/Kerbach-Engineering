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
        /// <summary>The faces that asked for the look "paint", with picture places in metres: they wear a skin of the procedural parts, not kerbach.png, so
        /// they need an object of their own. Null when there are none.</summary>
        public PartMesh paint;

        public void Add(PartMesh more)
        {
            int n = vertices.Count; vertices.AddRange(more.vertices); normals.AddRange(more.normals); uv.AddRange(more.uv);
            foreach (int i in more.triangles) triangles.Add(n + i);
            if (more.paint != null) { if (paint == null) paint = new PartMesh(); paint.Add(more.paint); }
        }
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
        public void Face(Vector3[] p, Vector2[] t) { starts.Add(points.Count); paints.Add(0); points.AddRange(p); spots.AddRange(t); }

        // Painted skin keeps the real size of its panels and rivets whatever the shape: its corners get their place on the picture in Ready(), measured on the
        // finished shape. Faces of one surface form a sheet, rows (along the part) by columns (around it).
        readonly List<int> paints = new List<int>();        // for each face: 0 = not painted, 1 = painted by itself, more = the number of its sheet
        int sheets = 1;
        /// <summary>A number for a new painted surface. like: surfaces that go on from one another share one. place: where its top and widest row lie on the picture, in
        /// metres, instead of where the surface lies on the part.</summary>
        public int Sheet(Girth like = null, Vector2? place = null) { sheets++; if (like != null) likes[sheets] = like; if (place != null) placed[sheets] = place.Value; return sheets; }
        /// <summary>How the picture is shared out round surfaces that follow one another, so that it runs on from each to the next: as on the widest of them. They need the same
        /// number of columns; a kit whose Ready() comes later must not be wider.</summary>
        public class Girth { internal float most = -1, first, side = 1; internal bool round; internal float[] around; }
        readonly Dictionary<int, Girth> likes = new Dictionary<int, Girth>(); readonly Dictionary<int, Vector2> placed = new Dictionary<int, Vector2>();
        /// <summary>One painted face. sheet 1: a face by itself; else corners holds the row (x) and column (y) of each corner.</summary>
        public void Paint(int sheet, Vector3[] p, Vector2[] corners = null) { starts.Add(points.Count); paints.Add(sheet); points.AddRange(p); spots.AddRange(corners ?? new Vector2[p.Length]); }
        const int Laid = int.MaxValue;
        /// <summary>One painted face whose corners say themselves where they lie on the picture, in metres.</summary>
        public void Lay(Vector3[] p, Vector2[] places) { starts.Add(points.Count); paints.Add(Laid); points.AddRange(p); spots.AddRange(places); }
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
        public void Lathe(string look, float[] path, int around = 32, Frame? own = null, float from = 0, float to = 1, float shift = 0, float repeat = 1, Func<float, float, float> radius = null, Girth like = null, Vector2? place = null)
        {
            int n = path.Length / 2;
            var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = along[i - 1] + new Vector2(path[2 * i] - path[2 * i - 2], path[2 * i + 1] - path[2 * i - 1]).magnitude;
            Frame f = own ?? new Frame { across = Vector3.right, away = Vector3.up, ahead = Vector3.forward };
            Func<float, float, float, Vector3> p = (x, r, a) => { if (radius != null) r = radius(r, a); return f.On(r * Mathf.Cos(a * Mathf.Deg2Rad), r * Mathf.Sin(a * Mathf.Deg2Rad), -x); };
            bool plain = Plain(look); int sheet = look == "paint" ? Sheet(like, place) : 0;
            for (int i = 0; i < n - 1; i++)
            {
                float x0 = path[2 * i], r0 = path[2 * i + 1], x1 = path[2 * i + 2], r1 = path[2 * i + 3];
                float v0 = plain ? 0 : V(look, from + (to - from) * along[i] / along[n - 1]), v1 = plain ? 0 : V(look, from + (to - from) * along[i + 1] / along[n - 1]);
                for (int j = 0; j < around; j++)
                {
                    float a0 = 360f * j / around, a1 = 360f * (j + 1) / around, u0 = shift + repeat * j / around, u1 = shift + repeat * (j + 1) / around;
                    var q = new List<Vector3> { p(x0, r0, a0), p(x1, r1, a0), p(x1, r1, a1), p(x0, r0, a1) };
                    var t = plain ? new List<Vector2> { Color(look, .3f, .3f), Color(look, .3f, .7f), Color(look, .7f, .7f), Color(look, .7f, .3f) }
                        : sheet > 0 ? new List<Vector2> { new Vector2(i, j), new Vector2(i + 1, j), new Vector2(i + 1, j + 1), new Vector2(i, j + 1) }
                        : new List<Vector2> { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) };
                    if (r0 < 1e-6f) { q.RemoveAt(3); t.RemoveAt(3); } else if (r1 < 1e-6f) { q.RemoveAt(2); t.RemoveAt(2); }
                    if (sheet > 0) Paint(sheet, q.ToArray(), t.ToArray()); else Face(q.ToArray(), t.ToArray());
                }
            }
        }

        /// <summary>A strip of skin between two angles: rows of (x, r). turned: seen from inside.</summary>
        public void Strip(string look, float[] path, float a0, float a1, int around, bool turned = false, float from = 0, float to = 1, float lower = 0)
        {
            int n = path.Length / 2, sheet = look == "paint" ? Sheet() : 0;
            for (int i = 0; i < n - 1; i++)
                for (int j = 0; j < around; j++)
                {
                    float b0 = a0 + (a1 - a0) * j / around, b1 = a0 + (a1 - a0) * (j + 1) / around, v0 = from + (to - from) * i / (n - 1), v1 = from + (to - from) * (i + 1) / (n - 1);
                    var q = new[] { At(path[2 * i], path[2 * i + 1] - lower, b0), At(path[2 * i + 2], path[2 * i + 3] - lower, b0), At(path[2 * i + 2], path[2 * i + 3] - lower, b1), At(path[2 * i], path[2 * i + 1] - lower, b1) };
                    var t = Plain(look) ? new[] { Color(look, .3f, .3f), Color(look, .3f, .7f), Color(look, .7f, .7f), Color(look, .7f, .3f) }
                        : sheet > 0 ? new[] { new Vector2(i, j), new Vector2(i + 1, j), new Vector2(i + 1, j + 1), new Vector2(i, j + 1) }
                        : new[] { new Vector2(b0 / 360, V(look, v0)), new Vector2(b0 / 360, V(look, v1)), new Vector2(b1 / 360, V(look, v1)), new Vector2(b1 / 360, V(look, v0)) };
                    if (turned) { Array.Reverse(q); Array.Reverse(t); }
                    if (sheet > 0) Paint(sheet, q, t); else Face(q, t);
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
            Measure(turned);
            PartMesh all = new PartMesh(), mesh = all; var bare = new Dictionary<long, List<int>>(); var painted = new Dictionary<long, List<int>>();
            for (int f = 0; f < faces; f++)
            {
                if (normal[f] == Vector3.zero) continue;
                Dictionary<long, List<int>> same = paints[f] > 0 ? painted : bare; mesh = paints[f] == 0 ? all : all.paint ?? (all.paint = new PartMesh());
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
            return all;
        }

        // ---- where painted corners lie on the picture: x = metres around, from the top, so that the seam is under the belly; y = metres along, more towards the
        // aircraft's nose. A sheet has its true width where it is widest and runs together from there, as the panels of a real tail do.

        int End(int face) { return face + 1 < starts.Count ? starts[face + 1] : points.Count; }

        void Measure(bool turned)
        {
            var faces = new Dictionary<int, List<int>>();
            for (int f = 0; f < starts.Count; f++)
            {
                if (paints[f] == 1) Alone(f);
                if (paints[f] < 2 || paints[f] == Laid) continue;
                List<int> of; if (!faces.TryGetValue(paints[f], out of)) faces[paints[f]] = of = new List<int>(); of.Add(f);
            }
            foreach (var s in faces) Spread(s.Value, s.Key, true);            // first find the widest of those that belong together
            foreach (var s in faces) Spread(s.Value, s.Key, false);
            if (turned) for (int f = 0; f < starts.Count; f++) if (paints[f] > 0) for (int i = starts[f]; i < End(f); i++) spots[i] = new Vector2(spots[i].x, -spots[i].y);
        }

        static float FromTop(Vector3 p) { return Mathf.Atan2(-p.x, p.y); }     // grows with the angle of At()
        static float Out(Vector3 p) { return new Vector2(p.x, p.y).magnitude; }

        // a small flat face: laid down as it is
        void Alone(int f)
        {
            int a = starts[f], b = End(f); Vector3 n = Vector3.zero, middle = Vector3.zero; for (int i = a; i < b; i++) middle += points[i] / (b - a);
            for (int i = a + 1; i < b - 1; i++) n += Vector3.Cross(points[i] - points[a], points[i + 1] - points[a]);
            n = n.magnitude > 1e-12f ? n / n.magnitude : Vector3.up; Vector3 up = Mathf.Abs(n.z) < .8f ? Vector3.forward : Vector3.up; up = (up - n * Vector3.Dot(up, n)).normalized; Vector3 side = Vector3.Cross(up, n);
            float u = FromTop(middle) * Out(middle); for (int i = a; i < b; i++) spots[i] = new Vector2(u + Vector3.Dot(points[i] - middle, side), middle.z + Vector3.Dot(points[i] - middle, up));
        }

        void Spread(List<int> faces, int sheet, bool look)
        {
            int n = 0, m = 0; foreach (int f in faces) for (int i = starts[f]; i < End(f); i++) { n = Mathf.Max(n, (int)spots[i].x + 1); m = Mathf.Max(m, (int)spots[i].y + 1); }
            var at = new Vector3[n, m]; var known = new bool[n, m];
            foreach (int f in faces) for (int i = starts[f]; i < End(f); i++) { int r = (int)spots[i].x, c = (int)spots[i].y; at[r, c] = points[i]; known[r, c] = true; }
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) if (!known[i, j]) at[i, j] = at[i, j > 0 ? j - 1 : 1];       // the tip of a cone
            // the widest row, how far each row is from the first along the skin, and how far forward it lies
            int wide = 0; float most = -1; var along = new float[n]; var ahead = new float[n]; var around = new float[m];
            for (int i = 0; i < n; i++)
            {
                float w = 0; for (int j = 1; j < m; j++) w += (at[i, j] - at[i, j - 1]).magnitude; if (w > most + 1e-4f) { most = w; wide = i; }
                for (int j = 0; j < m; j++) { ahead[i] += at[i, j].z / m; if (i > 0) along[i] += (at[i, j] - at[i - 1, j]).magnitude / m; } if (i > 0) along[i] += along[i - 1];
            }
            float way = (wide < n - 1 ? ahead[n - 1] - ahead[wide] : ahead[wide] - ahead[0]) < 0 ? -1 : 1, turn = 0, first = 0, mean = 0; int top = 0;
            for (int j = 0; j < m; j++)
            {
                Vector3 p = at[wide, j]; mean += Out(p) / m; if (Mathf.Abs(FromTop(p)) < Mathf.Abs(FromTop(at[wide, top]))) top = j; if (j == 0) continue;
                around[j] = around[j - 1] + (p - at[wide, j - 1]).magnitude; turn += Mathf.DeltaAngle(FromTop(at[wide, j - 1]) * Mathf.Rad2Deg, FromTop(p) * Mathf.Rad2Deg);
            }
            bool round = Mathf.Abs(turn) > 300; float side = turn < 0 ? -1 : 1;
            if (round) first = side * FromTop(at[wide, top]) * Out(at[wide, top]) - around[top];
            else { Vector3 middle = Vector3.zero; for (int j = 0; j < m; j++) middle += at[wide, j] / m; first = side * FromTop(middle) * mean - most / 2; }
            Girth like; if (likes.TryGetValue(sheet, out like))
            {
                if (look) { if (most > like.most + 1e-4f) { like.most = most; like.around = around; like.first = first; like.side = side; like.round = round; } }
                else { most = like.most; around = like.around; first = like.first; side = like.side; round = like.round; }
            }
            if (look) return;
            Vector2 at0; float across = 0, start = ahead[wide]; if (placed.TryGetValue(sheet, out at0)) { across = at0.x; start = at0.y; }
            foreach (int f in faces)
            {
                // round the axis: what lies past the belly belongs to the other side
                int a = starts[f], b = End(f); float x = 0, shift = 0; for (int i = a; i < b; i++) x += (first + around[(int)spots[i].y]) / (b - a); if (round) shift = x > most / 2 ? -most : x < -most / 2 ? most : 0;
                for (int i = a; i < b; i++) { int r = (int)spots[i].x; spots[i] = new Vector2(across + side * (first + around[(int)spots[i].y] + shift), start + way * (along[r] - along[wide])); }
            }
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
