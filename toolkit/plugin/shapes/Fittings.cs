// Windows, blisters (bubbles) and turret spots on a fuselage: plain mathematics like ShapeBuilder.cs, no calls into the running game.
// Each stands on the skin at two shares, round (0 belly, .25 right, .5 top) and along (0 rear). It is laid out flat, in metres on the plane that
// touches the skin there, and then put on the skin, so a round window is round whatever the skin does. The skin is a grid of points: a fitting takes a
// rectangle of it out, and a patch closes what is left between the rectangle and the fitting's own edge.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>One window, blister or turret spot, or a row of the same windows, as the player set it.</summary>
    public class Fitting
    {
        public const int Window = 0, Blister = 1, Turret = 2;
        public const int Most = 16, MostPlaces = 40, Mounts = 8;    // fittings on a part, all their copies together, attachment points
        public int kind;
        public float place = .25f, at = .5f;                    // its middle: shares of the way round and of the length
        public float length = .5f, height = .4f;                // metres along the part and across. A turret spot is round: length is its diameter
        public float round = .4f;                               // its corners: 0 square, 1 an ellipse
        public float rise;                                      // metres a blister stands out, or a turret spot stands off the skin
        public int count = 1; public float gap = .15f;          // a row along the part, metres between two
        public bool both;                                       // the same on the other side
        public int bars, rails;                                 // bars across the glass, and along it
        public bool glass = true, slim, gun;                    // blister: glass or metal, drawn out to the rear; gun: an attachment point in the middle
        public float tilt;                                      // turret spot: degrees its top leans forward
        public int mount, mirrorMount;                          // numbers of its attachment points here and on the other side, 0 = none

        public bool HasMount { get { return kind == Turret || gun; } }
        public bool IsMiddle { get { float p = Mathf.Repeat(place, .5f); return p < .002f || p > .498f; } }        // on the belly or the top: there is no other side
        public bool OnBoth { get { return both && !IsMiddle; } }
        public int Count { get { return HasMount ? 1 : Mathf.Clamp(count, 1, 20); } }

        public Fitting Clone() { return (Fitting)MemberwiseClone(); }

        public static Fitting New(int kind)
        {
            if (kind == Blister) return new Fitting { kind = kind, length = .8f, height = .55f, round = 1, rise = .22f, bars = 2, rails = 1 };
            if (kind == Turret) return new Fitting { kind = kind, place = .5f, length = 1.1f, height = 1.1f, round = 1, rise = .02f };
            return new Fitting { kind = Window };
        }

        public void Tidy()
        {
            kind = Mathf.Clamp(kind, 0, 2);
            place = Mathf.Repeat(place, 1); at = Mathf.Clamp01(at);
            length = Mathf.Clamp(length, .08f, 6); height = kind == Turret ? length : Mathf.Clamp(height, .08f, 6);
            round = Mathf.Clamp01(round); rise = Mathf.Clamp(rise, kind == Blister ? .02f : 0, 1.5f);
            count = Mathf.Clamp(count, 1, 20); gap = Mathf.Clamp(gap, .06f, 5);
            bars = Mathf.Clamp(bars, 0, 8); rails = Mathf.Clamp(rails, 0, 4); tilt = Mathf.Clamp(tilt, -45, 45);
            mount = Mathf.Clamp(mount, 0, Mounts); mirrorMount = Mathf.Clamp(mirrorMount, 0, Mounts);
        }

        /// <summary>Gives every fitting that needs one an attachment point of its own, and leaves those that have one alone: a gun may hang on it.
        /// False if there are too few.</summary>
        public static bool Number(List<Fitting> all)
        {
            var taken = new HashSet<int>(); bool enough = true;
            foreach (Fitting f in all)
            {
                if (!f.HasMount || f.mount > 0 && !taken.Add(f.mount)) f.mount = 0;
                if (!f.HasMount || !f.OnBoth || f.mirrorMount > 0 && !taken.Add(f.mirrorMount)) f.mirrorMount = 0;
            }
            System.Func<int> next = () => { for (int i = 1; i <= Mounts; i++) if (taken.Add(i)) return i; enough = false; return 0; };
            foreach (Fitting f in all)
            {
                if (f.HasMount && f.mount == 0) f.mount = next();
                if (f.HasMount && f.OnBoth && f.mirrorMount == 0) f.mirrorMount = next();
            }
            return enough;
        }

        public override string ToString()
        {
            int flags = (both ? 1 : 0) + (glass ? 2 : 0) + (slim ? 4 : 0) + (gun ? 8 : 0);
            var text = new List<string>();
            foreach (float f in new[] { kind, place, at, length, height, round, rise, count, gap, flags, bars, rails, tilt, mount, mirrorMount }) text.Add(f.ToString("0.#####", CultureInfo.InvariantCulture));
            return string.Join(",", text.ToArray());
        }

        /// <summary>Null if the text is no fitting. More numbers than are known here, from a later version, are left out.</summary>
        public static Fitting Parse(string text)
        {
            string[] parts = (text ?? "").Split(',');
            if (parts.Length < 15) return null;
            var n = new float[15];
            for (int i = 0; i < 15; i++) if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i]) || float.IsNaN(n[i]) || float.IsInfinity(n[i])) return null;
            int flags = Mathf.RoundToInt(n[9]);
            var f = new Fitting
            {
                kind = Mathf.RoundToInt(n[0]), place = n[1], at = n[2], length = n[3], height = n[4], round = n[5], rise = n[6], count = Mathf.RoundToInt(n[7]), gap = n[8],
                both = (flags & 1) != 0, glass = (flags & 2) != 0, slim = (flags & 4) != 0, gun = (flags & 8) != 0,
                bars = Mathf.RoundToInt(n[10]), rails = Mathf.RoundToInt(n[11]), tilt = n[12], mount = Mathf.RoundToInt(n[13]), mirrorMount = Mathf.RoundToInt(n[14])
            };
            f.Tidy();
            return f;
        }

        public static List<Fitting> ParseAll(string text)
        {
            var all = new List<Fitting>();
            foreach (string one in (text ?? "").Split('|')) { Fitting f = Parse(one); if (f != null && all.Count < Most) all.Add(f); }
            return all;
        }

        public static string Join(List<Fitting> all) { return string.Join("|", all.ConvertAll(f => f.ToString()).ToArray()); }
    }

    /// <summary>Where one copy of a fitting came to stand.</summary>
    public class Spot
    {
        public int fitting; public bool other;                  // its number in the list; on the other side
        public bool fits;                                       // false: no room for it, so it was left out
        public Vector3 middle, normal;                          // on the skin
        public int mount; public Vector3 mountAt, mountWay;     // its attachment point, 0 = none
    }

    public static partial class ShapeBuilder
    {
        const int Round = 48;                                   // points round a fitting's edge
        const float FrameHigh = .008f, GlassDeep = .006f;       // metres a window's frame stands out, and the glass lies in
        const float Collar = .15f;                              // radius of the plate that a gun sits on

        struct Place { public Vector3 p, n; public Vector2 uv; }

        // the skin at a place between its points. Shares round may run past 0 and 1
        static Place On(Grid g, float u, float v)
        {
            float turns = Mathf.Floor(u);
            Line column = Between(g.u, u - turns), row = Between(g.v, v);
            Place at; Vector4 t;
            Sample(g, row, column, out at.p, out at.n, out t, out at.uv);
            at.uv.x += turns * g.mesh.uv[g.columns - 1].x;
            return at;
        }

        static Line Between(float[] there, float at)
        {
            int low = 0, high = there.Length - 1;               // the last line that is not beyond it
            while (low < high) { int m = (low + high + 1) / 2; if (there[m] <= at) low = m; else high = m - 1; }
            if (low == there.Length - 1) return new Line { first = low, at = at };
            float share = (at - there[low]) / Mathf.Max(1e-9f, there[low + 1] - there[low]);
            return new Line { first = low, at = at, share = share < 1e-6f ? 0 : Mathf.Min(share, 1) };
        }

        // the plane a fitting is laid out on: a forward, b round the part, n outwards
        class Flat2
        {
            public Grid g; public Vector3 c, a, b, n; public Vector2 uv; public float u0, v0, low, high, steep;

            public Vector2 Of(Vector3 p) { return new Vector2(Vector3.Dot(p - c, a), Vector3.Dot(p - c, b)); }

            /// <summary>The place on the skin that lies over (x forward, y round) of the plane, from a guess nearby. False if the skin turns away before that.</summary>
            public bool Find(Vector2 to, ref Vector2 uv)
            {
                const float d = 1e-3f;
                for (int i = 0; i < 24; i++)
                {
                    Vector2 off = to - Of(On(g, uv.x, uv.y).p);
                    if (off.sqrMagnitude < 1e-8f) return uv.y > low && uv.y < high && Mathf.Abs(uv.x - u0) < .4f && Vector3.Dot(On(g, uv.x, uv.y).n, n) > steep;
                    float dv = uv.y + d < 1 ? d : -d;
                    Vector2 here = to - off, pu = (Of(On(g, uv.x + d, uv.y).p) - here) / d, pv = (Of(On(g, uv.x, uv.y + dv).p) - here) / dv;
                    float det = pu.x * pv.y - pu.y * pv.x;
                    if (Mathf.Abs(det) < 1e-6f) return false;
                    var step = new Vector2((off.x * pv.y - off.y * pv.x) / det, (pu.x * off.y - pu.y * off.x) / det);
                    if (i > 8) step *= .5f;                     // back and forth over a fold: smaller steps
                    uv.x += Mathf.Clamp(step.x, -.06f, .06f); uv.y = Mathf.Clamp(uv.y + Mathf.Clamp(step.y, -.2f, .2f), 0, 1);
                }
                return false;
            }
        }

        // an edge with rounded corners in the plane, x forward and y round: points anticlockwise seen from outside, starting at the middle of the +y side
        struct Edge
        {
            public float x, y, rx, ry;                          // half its sizes, and its corners' radii
            public Edge(float x, float y, float round)
            {
                this.x = x; this.y = y;
                float least = Mathf.Min(x, y), much = round * round * round;
                rx = Mathf.Clamp(round * Mathf.Lerp(least, x, much), .1f * least, x); ry = Mathf.Clamp(round * Mathf.Lerp(least, y, much), .1f * least, y);
            }
            public Edge Wider(float by) { return new Edge { x = x + by, y = y + by, rx = rx + by, ry = ry + by }; }

            public Vector2[] Points()
            {
                var all = new Vector2[Round]; const int quarter = Round / 4;
                int ahead = x - rx > .02f * x ? 3 : 0, flat = y - ry > .02f * y ? 3 : 0, arc = quarter - ahead - flat;    // none on a side that is all corner
                for (int i = 0; i < quarter; i++)               // from the middle of the +y side to the middle of the front
                {
                    Vector2 p;
                    if (i < ahead) p = new Vector2((x - rx) * i / ahead, y);
                    else if (i <= ahead + arc) { float t = (float)(i - ahead) / arc * Mathf.PI / 2; p = new Vector2(x - rx + rx * Mathf.Sin(t), y - ry + ry * Mathf.Cos(t)); }
                    else p = new Vector2(x, (y - ry) * (quarter - i) / flat);
                    all[i] = p; all[(Round / 2 - i) % Round] = new Vector2(p.x, -p.y); all[Round / 2 + i] = -p; all[(Round - i) % Round] = new Vector2(-p.x, p.y);
                }
                all[quarter] = new Vector2(x, 0); all[3 * quarter] = new Vector2(-x, 0);
                return all;
            }

            // how far out a point is: 0 in the middle, 1 on the edge
            public float Share(Vector2 p)
            {
                float px = Mathf.Abs(p.x), py = Mathf.Abs(p.y), low = 0, high = 4;
                for (int i = 0; i < 22; i++)
                {
                    float s = (low + high) / 2, qx = x * s, qy = y * s, cx = rx * s, cy = ry * s;
                    bool inside = px <= qx && py <= qy && (px <= qx - cx || py <= qy - cy || Square((px - qx + cx) / cx) + Square((py - qy + cy) / cy) <= 1);
                    if (inside) high = s; else low = s;
                }
                return high;
            }

            // half the way across at a distance along (forward) or the other way about
            public float Across(float at, bool forward)
            {
                float far = forward ? x : y, r = forward ? rx : ry, other = forward ? y : x, r2 = forward ? ry : rx;
                float beyond = (Mathf.Abs(at) - far + r) / r;
                return beyond <= 0 ? other : other - r2 + r2 * Mathf.Sqrt(Mathf.Max(0, 1 - beyond * beyond));
            }
        }

        static float Square(float f) { return f * f; }

        // rows of points from ring to ring, each ring as many points round, with one smooth shading; seen from outside if the rings run inwards or upwards
        static void Sheet(MeshData mesh, Flat2 on, List<Vector3[]> rings, bool cap, bool back = false)
        {
            int first = mesh.vertices.Count, n = Round;
            var points = new List<Vector3>(); var far = new List<float>();
            float way = 0;
            for (int r = 0; r < rings.Count; r++) points.AddRange(rings[r]);
            if (cap) { Vector3 m = Vector3.zero; foreach (Vector3 p in rings[rings.Count - 1]) m += p / n; points.Add(m); }
            var faces = new List<int>();
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < n; i++)
                {
                    int a = r * n + i, b = r * n + (i + 1) % n, c = a + n, d = b + n;
                    faces.AddRange(new[] { a, b, d, a, d, c });
                }
            if (cap) for (int i = 0, r = (rings.Count - 1) * n; i < n; i++) faces.AddRange(new[] { r + i, r + (i + 1) % n, points.Count - 1 });
            var normals = new Vector3[points.Count];
            for (int i = 0; i < faces.Count; i += 3)
            {
                Vector3 q = Vector3.Cross(points[faces[i + 1]] - points[faces[i]], points[faces[i + 2]] - points[faces[i]]);
                for (int k = 0; k < 3; k++) normals[faces[i + k]] += q;
            }
            for (int i = 0; i < points.Count; i++)
            {
                // the picture lies flat on the plane, unrolled where the sheet stands up from it
                Vector2 q = on.Of(points[i]); int ring = i / n;
                if (i < rings.Count * n && ring > 0) way = far[i - n] + (points[i] - points[i - n]).magnitude; else way = 0;
                far.Add(way);
                Vector2 start = i < rings.Count * n ? on.Of(points[i % n]) : Vector2.zero, dir = start.normalized;
                if (i < rings.Count * n) { float s = Vector2.Dot(q - start, dir); q = start + dir * (Mathf.Abs(s) > .3f * way ? s : way); }
                Vector3 normal = normals[i].magnitude < 1e-12f ? on.n : normals[i] / normals[i].magnitude;
                mesh.Vertex(points[i], back ? -normal : normal, on.b, on.a, on.uv + new Vector2(q.y, q.x));
            }
            for (int i = 0; i < faces.Count; i += 3)
            {
                int a = first + faces[i], b = first + faces[i + 1], c = first + faces[i + 2];
                if (back) Real(mesh, a, c, b); else Real(mesh, a, b, c);
            }
        }

        static void Sheet(MeshData mesh, Flat2 on, Vector3[] from, Vector3[] to) { Sheet(mesh, on, new List<Vector3[]> { from, to }, false); }

        static Vector3[] Each(Vector3[] from, System.Func<int, Vector3> what) { var to = new Vector3[from.Length]; for (int i = 0; i < to.Length; i++) to[i] = what(i); return to; }

        // a fitting that has found its place, before the skin is cut
        class Fitted
        {
            public Fitting f; public Flat2 on; public Spot spot;
            public Edge edge;                                   // of the opening, or a turret spot's foot
            public float frame;                                 // width of the frame round it
            public Vector2[] foot, hole;                        // shares on the skin of the outer edge, and of the opening within its frame
            public float u1, u2, v1, v2;                        // the rectangle it takes out of the skin
            public bool Opens { get { return f.kind == Fitting.Window || f.kind == Fitting.Blister && f.glass; } }
            public bool Meets(Fitted o)
            {
                if (v1 >= o.v2 || o.v1 >= v2) return false;
                for (int turn = -1; turn <= 1; turn++) if (u1 < o.u2 + turn && o.u1 + turn < u2) return true;
                return false;
            }
        }

        static Fitted Fit(Grid g, Fitting f, float place, float at, float length, float around)
        {
            float rim = Mathf.Min(.2f, .02f / length);
            Place c = On(g, place, at);
            Vector3 n = c.n;
            if (f.kind == Fitting.Turret)                       // level along the part, not square to a skin that tapers
            {
                n = new Vector3(n.x, 0, n.z).normalized;
                n = n * Mathf.Cos(f.tilt * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(f.tilt * Mathf.Deg2Rad);
            }
            Vector3 a = (Vector3.up - n * n.y).normalized;
            var on = new Flat2 { g = g, c = c.p, n = n, a = a, b = Vector3.Cross(a, n), uv = c.uv, u0 = place, v0 = at, low = rim, high = 1 - rim, steep = f.kind == Fitting.Turret ? .15f : .05f };
            var fit = new Fitted { f = f, on = on, spot = new Spot { middle = c.p, normal = n } };
            float x = f.length / 2, y = f.height / 2;
            fit.frame = Mathf.Clamp(.09f * Mathf.Min(x, y) * 2, .012f, .035f);
            if (f.kind == Fitting.Turret) { fit.frame = 0; x = y = f.length / 2 * 1.12f + .03f; }
            // where the skin bends away before the fitting's edge, it gets narrower, or a turret spot's foot does
            for (int tries = 0; tries < 16; tries++, y *= .9f)
            {
                if (y < .04f) return null;
                fit.edge = new Edge(x, y, f.kind == Fitting.Turret ? 1 : f.round);
                fit.foot = Trace(on, fit.edge.Wider(fit.frame).Points());
                fit.hole = fit.foot == null || fit.frame == 0 ? fit.foot : Trace(on, fit.edge.Points());
                if (fit.hole != null) break;
            }
            if (fit.hole == null) return null;
            fit.u1 = fit.v1 = float.MaxValue; fit.u2 = fit.v2 = float.MinValue;
            foreach (Vector2 q in fit.foot) { fit.u1 = Mathf.Min(fit.u1, q.x); fit.u2 = Mathf.Max(fit.u2, q.x); fit.v1 = Mathf.Min(fit.v1, q.y); fit.v2 = Mathf.Max(fit.v2, q.y); }
            fit.u1 -= .012f / around; fit.u2 += .012f / around; fit.v1 = Mathf.Max(rim / 2, fit.v1 - .012f / length); fit.v2 = Mathf.Min(1 - rim / 2, fit.v2 + .012f / length);
            return fit.u2 - fit.u1 > .8f ? null : fit;
        }

        static Vector2[] Trace(Flat2 on, Vector2[] points)
        {
            var found = new Vector2[points.Length];
            var guess = new Vector2(on.u0, on.v0);
            // out from the middle to the first, then from each to the next
            for (int k = 1; k <= 4; k++) if (!on.Find(points[0] * k / 4, ref guess)) return null;
            for (int i = 0; i < points.Length; i++) { if (!on.Find(points[i], ref guess)) return null; found[i] = guess; }
            return found;
        }

        /// <summary>Puts the fittings on a finished part. skin and lining: the grids of its skin and, if hollow, of its inside, taken before Hollow.</summary>
        static void Furnish(Body body, Grid skin, Grid lining, List<Fitting> fittings, float length)
        {
            var all = new List<Fitted>();
            float around = Mathf.Max(.05f, body.around);
            for (int k = 0; k < fittings.Count; k++)
            {
                Fitting f = fittings[k];
                for (int i = 0; i < f.Count; i++)
                    foreach (bool other in f.OnBoth ? new[] { false, true } : new[] { false })
                    {
                        float at = f.at + (i - (f.Count - 1) / 2f) * (f.length + f.gap) / length, place = other ? 1 - f.place : f.place;
                        Fitted fit = at <= 0 || at >= 1 || all.Count >= Fitting.MostPlaces ? null : Fit(skin, f, place, at, length, around);
                        bool fits = fit != null && !all.Exists(o => o.Meets(fit));
                        Spot spot = fit != null ? fit.spot : null;
                        if (spot == null) { Place c = On(skin, place, Mathf.Clamp01(at)); spot = new Spot { middle = c.p, normal = c.n }; }
                        spot.fitting = k; spot.other = other; spot.fits = fits; spot.mount = !fits || !f.HasMount ? 0 : other ? f.mirrorMount : f.mount;
                        body.spots.Add(spot);
                        if (fits) all.Add(fit);
                    }
            }
            if (all.Count == 0) return;

            var us = new List<float>(); var vs = new List<float>();
            foreach (Fitted fit in all) { us.Add(Mathf.Repeat(fit.u1, 1)); us.Add(Mathf.Repeat(fit.u2, 1)); vs.Add(fit.v1); vs.Add(fit.v2); }
            List<Line> columns = Lines(skin.u, us.ToArray()), rows = Lines(skin.v, vs.ToArray());
            // what each takes out: its rows, and its columns as they run round, over the seam at the belly if need be
            var openSkin = new bool[rows.Count, columns.Count]; var openLining = new bool[rows.Count, columns.Count];
            var edges = new List<List<int>>();
            foreach (Fitted fit in all)
            {
                int r1 = rows.FindLastIndex(l => l.at <= fit.v1 + 1.5f * Near), r2 = rows.FindIndex(l => l.at >= fit.v2 - 1.5f * Near);
                float u1 = Mathf.Repeat(fit.u1, 1), u2 = Mathf.Repeat(fit.u2, 1);
                int c1 = columns.FindLastIndex(l => l.at <= u1 + 1.5f * Near), c2 = columns.FindIndex(l => l.at >= u2 - 1.5f * Near), last = columns.Count - 1;
                var across = new List<int>();
                if (u1 < u2) for (int c = c1; c <= c2; c++) across.Add(c);
                else { for (int c = c1; c <= last; c++) across.Add(c); for (int c = 1; c <= c2; c++) across.Add(c); }
                for (int r = r1; r < r2; r++)
                    for (int i = 0; i + 1 < across.Count; i++)
                    {
                        int c = across[i] == last ? 0 : across[i];
                        openSkin[r, c] = true; openLining[r, c] |= fit.Opens;
                    }
                var edge = new List<int>(); int nc = columns.Count, m = across.Count - 1;      // anticlockwise: to the right, forward, to the left, back
                for (int i = 0; i < m; i++) edge.Add(r1 * nc + across[i]);
                for (int r = r1; r < r2; r++) edge.Add(r * nc + across[m]);
                for (int i = m; i > 0; i--) edge.Add(r2 * nc + across[i]);
                for (int r = r2; r > r1; r--) edge.Add(r * nc + across[0]);
                edges.Add(edge);
            }

            MeshData outside = Recut(skin, rows, columns, openSkin), inside = lining == null ? null : Recut(lining, rows, columns, openLining);
            for (int i = 0; i < all.Count; i++)
            {
                Fitted fit = all[i];
                Patch(outside, skin, fit, edges[i], fit.foot);
                if (inside != null && fit.Opens) Patch(inside, lining, fit, edges[i], fit.hole);
                float area = Build(body, outside, lining, fit);
                body.skinArea += Mathf.Max(0, area);
            }
            if (inside != null)                                 // the lining faces inwards, as Hollow has it
            {
                int first = outside.vertices.Count;
                for (int i = 0; i < inside.vertices.Count; i++) outside.Vertex(inside.vertices[i], -inside.normals[i], Way(inside.tangents[i]), Vector3.up, inside.uv[i]);
                for (int i = 0; i < inside.triangles.Count; i += 3) outside.Triangle(first + inside.triangles[i], first + inside.triangles[i + 2], first + inside.triangles[i + 1]);
            }
            body.skin = outside;
        }

        /// <summary>A part with its fittings. inner: its inside, if hollow, which finish then joins to it.</summary>
        internal static Body Furnished(Body body, Body inner, List<Fitting> fittings, float length, System.Action finish = null)
        {
            Grid skin = GridOf(body, null), lining = inner == null ? null : GridOf(inner, skin.u);
            if (inner != null) skin.mesh = body.skin.Copy();    // the inside is added to it
            if (finish != null) finish();
            body.plain = skin;
            if (fittings != null && fittings.Count > 0) Furnish(body, skin, lining, fittings, length);
            return body;
        }

        static MeshData Recut(Grid g, List<Line> rows, List<Line> columns, bool[,] open)
        {
            var mesh = Recut(g, rows, columns, new bool[rows.Count], new bool[columns.Count]);
            mesh.triangles.Clear();
            for (int r = 0; r + 1 < rows.Count; r++)
            {
                if (rows[r].share == 0 && g.seam[rows[r].first]) continue;
                if (r == 0 || r + 2 == rows.Count) { Verge(mesh, r * columns.Count, columns, r > 0); continue; }
                for (int c = 0; c + 1 < columns.Count; c++)
                {
                    if (open[r, c]) continue;
                    int a = r * columns.Count + c, b = a + 1, d = a + columns.Count, e = d + 1;
                    mesh.Triangle(a, b, e); mesh.Triangle(a, e, d);
                }
            }
            return mesh;
        }

        // the skin next to an end of the part: the points on the end itself stay those that the end plate has
        static void Verge(MeshData mesh, int row, List<Line> columns, bool front)
        {
            int all = columns.Count;
            for (int c = 0; c + 1 < all;)
            {
                int next = c + 1; while (columns[next].share > 0) next++;
                int a = row + c, b = row + next, d = a + all, e = b + all;
                if (front) { for (int i = a; i < b; i++) mesh.Triangle(i, i + 1, e); mesh.Triangle(a, e, d); }
                else { mesh.Triangle(a, b, e); for (int i = d; i < e; i++) mesh.Triangle(a, i + 1, i); }
                c = next;
            }
        }

        // the skin between the rectangle's edge (points of the mesh) and a fitting's own (shares on the skin), both anticlockwise
        static void Patch(MeshData mesh, Grid g, Fitted fit, List<int> edge, Vector2[] within)
        {
            float u0 = (fit.u1 + fit.u2) / 2, v0 = (fit.v1 + fit.v2) / 2, us = fit.u2 - fit.u1, vs = fit.v2 - fit.v1, whole = g.mesh.uv[g.columns - 1].x, tall = g.mesh.uv[g.mesh.uv.Count > 0 ? (g.v.Length - 1) * g.columns : 0].y;
            int first = mesh.vertices.Count, m = edge.Count, k = within.Length;
            var flat = new List<Vector2>();                     // all of them laid out flat, in about the right proportions
            System.Action<float, float> lay = (u, v) => flat.Add(new Vector2((u - u0) / us * fit.edge.y, (v - v0) / vs * fit.edge.x));
            foreach (int e in edge)                             // once more, so that the picture runs on over the seam
            {
                Vector2 uv = mesh.uv[e];
                float u = uv.x / whole; u += Mathf.Round(u0 - u);
                mesh.vertices.Add(mesh.vertices[e]); mesh.normals.Add(mesh.normals[e]); mesh.tangents.Add(mesh.tangents[e]); mesh.uv.Add(new Vector2(u * whole, uv.y));
                lay(u, uv.y / tall);
            }
            foreach (Vector2 q in within)
            {
                Place p = On(g, q.x, q.y);
                mesh.Vertex(p.p, p.n, fit.on.b, fit.on.a, p.uv);
                lay(q.x, q.y);
            }
            // round both from one line across to the next: of all the ways to do that the one with the shortest lines, and no triangle the wrong way round
            int start = 0;
            for (int j = 1; j < k; j++) if ((flat[m + j] - flat[0]).sqrMagnitude < (flat[m + start] - flat[0]).sqrMagnitude) start = j;
            var cost = new float[m + 1, k + 1]; var alongEdge = new bool[m + 1, k + 1];
            for (int i = 0; i <= m; i++)
                for (int j = 0; j <= k; j++)
                {
                    if (i + j == 0) continue;
                    Vector2 o = flat[i % m], p = flat[m + (start + j) % k];
                    float one = float.MaxValue, two = float.MaxValue;
                    if (i > 0) one = cost[i - 1, j] + (Twice(flat[i - 1], o, p) < -1e-8f ? 1000 : 0);
                    if (j > 0) two = cost[i, j - 1] + (Twice(o, p, flat[m + (start + j - 1) % k]) < -1e-8f ? 1000 : 0);
                    alongEdge[i, j] = one <= two; cost[i, j] = Mathf.Min(one, two) + (o - p).magnitude;
                }
            for (int i = m, j = k; i + j > 0;)
            {
                int o = first + i % m, p = first + m + (start + j) % k;
                if (alongEdge[i, j]) { i--; Real(mesh, first + i, o, p); } else { j--; Real(mesh, o, p, first + m + (start + j) % k); }
            }
        }

        // everything but the patch. Returns how many m2 of skin it adds
        static float Build(Body body, MeshData skin, Grid lining, Fitted fit)
        {
            Fitting f = fit.f; Flat2 on = fit.on; Vector3 n = on.n;
            Vector3[] foot = new Vector3[Round], footN = new Vector3[Round];
            for (int i = 0; i < Round; i++) { Place p = On(on.g, fit.foot[i].x, fit.foot[i].y); foot[i] = p.p; footN[i] = p.n; }
            if (f.kind == Fitting.Turret) return Turret(body, skin, fit, foot);

            // the frame: up from the skin, inwards, and down to the glass
            Vector3[] hole = new Vector3[Round], holeN = new Vector3[Round];
            for (int i = 0; i < Round; i++) { Place p = On(on.g, fit.hole[i].x, fit.hole[i].y); hole[i] = p.p; holeN[i] = p.n; }
            Vector2[] flat = fit.edge.Points();
            float collar = f.gun ? Mathf.Min(Collar, .8f * Mathf.Min(fit.edge.x, fit.edge.y)) : 0;
            Vector3[] sill = Each(hole, i => hole[i] - holeN[i] * GlassDeep);
            if (fit.Opens)
            {
                Vector3[] top = Each(foot, i => foot[i] + footN[i] * FrameHigh), lip = Each(hole, i => hole[i] + holeN[i] * FrameHigh);
                Sheet(skin, on, foot, top); Sheet(skin, on, top, lip); Sheet(skin, on, lip, sill);
                if (lining != null)                             // through the wall
                    Sheet(body.inner, on, sill, Each(hole, i => On(lining, fit.hole[i].x, fit.hole[i].y).p));
                else                                            // a solid part: a shallow room behind the glass
                {
                    Vector3 core = Core(on);
                    float deep = Mathf.Min(.14f, .4f * Vector3.Dot(on.c - core, n), .5f * Mathf.Min(fit.edge.x, fit.edge.y));
                    float low = float.MaxValue; foreach (Vector3 p in sill) low = Mathf.Min(low, Vector3.Dot(p - on.c, n));
                    Vector3[] floor = Each(sill, i => { Vector3 p = sill[i] - n * deep; return p + (core - p) * .04f; });
                    Sheet(body.inner, on, sill, floor); Sheet(body.inner, on, new List<Vector3[]> { floor }, true);
                }
            }

            // the glass, or a metal blister, in rings from the edge to the middle or to a gun's plate
            bool blister = f.kind == Fitting.Blister;
            Vector3[] rim = fit.Opens ? sill : foot; Vector2[] rimAt = fit.Opens ? fit.hole : fit.foot;
            if (!fit.Opens) flat = fit.edge.Wider(fit.frame).Points();
            var middle = new Vector2(on.u0, on.v0);
            var rings = new List<Vector3[]> { rim };
            int steps = blister ? 7 : 3; float sunk = fit.Opens ? GlassDeep : 0;
            for (int s = 1; s <= steps; s++)
            {
                float share = blister ? Mathf.Cos(s * Mathf.PI / 2 / steps) : 1 - (float)s / steps;
                if (s == steps) { if (collar == 0) break; share = 0; }          // the last is one point, which Sheet makes
                rings.Add(Each(rim, i =>
                {
                    float of = share + (1 - share) * collar / flat[i].magnitude;
                    Place p = On(on.g, Mathf.Lerp(middle.x, rimAt[i].x, of), Mathf.Lerp(middle.y, rimAt[i].y, of));
                    return p.p - p.n * sunk + (blister ? n * Swell(f, of, flat[i].normalized.x) : Vector3.zero);
                }));
            }
            Vector3 peak = on.c + n * (blister ? f.rise : 0) - n * sunk;
            MeshData pane = fit.Opens ? body.glass : skin;
            if (collar == 0) rings.Add(Each(rim, i => peak + (rings[rings.Count - 1][i] - peak) * .02f));
            Sheet(pane, on, rings, collar == 0);
            if (fit.Opens && (blister || lining != null)) Sheet(pane, on, rings, collar == 0, true);        // seen from inside too

            float high = 0;
            if (collar > 0)
            {
                Vector3[] seat = rings[rings.Count - 1];
                foreach (Vector3 p in seat) high = Mathf.Max(high, Vector3.Dot(p - on.c, n));
                high += .015f;
                Vector3[] plate = Each(seat, i => seat[i] + n * (high - Vector3.Dot(seat[i] - on.c, n)));
                Sheet(skin, on, seat, plate); Sheet(skin, on, new List<Vector3[]> { plate }, true);
                if (fit.Opens) Sheet(skin, on, new List<Vector3[]> { seat }, true, true);                   // its back, behind the glass
                fit.spot.mountAt = on.c + n * high; fit.spot.mountWay = n;
                if (!blister) body.hulls.Add(Pile(new List<Vector3[]> { seat, plate }));
                rings.Add(plate);
            }
            if (fit.Opens) Bars(skin, fit, collar);
            if (!blister) return 0;

            var shape = new List<Vector3[]> { Each(foot, i => foot[i] - footN[i] * .004f) };
            foreach (int s in new[] { 2, 4, 6 }) shape.Add(rings[s]);
            if (collar > 0) shape[shape.Count - 1] = rings[rings.Count - 1];
            body.hulls.Add(Pile(shape));
            return Area(rings) - Area(new List<Vector3[]> { rim });
        }

        // how high a blister stands at a share of the way out to its edge. forward: 1 ahead of its middle, -1 behind
        static float Swell(Fitting f, float share, float forward)
        {
            float back = f.slim ? Mathf.SmoothStep(0, 1, -forward) : 0;
            return f.rise * Mathf.Pow(Mathf.Max(0, 1 - share * share), .5f + .75f * back);
        }

        // the middle of the part's slice behind a fitting
        static Vector3 Core(Flat2 on)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < 16; i++) sum += On(on.g, i / 16f, on.v0).p / 16;
            return sum;
        }

        // bars across the glass and along it: closed square rods that follow it
        static void Bars(MeshData mesh, Fitted fit, float collar)
        {
            Fitting f = fit.f; Flat2 on = fit.on; Edge e = fit.edge;
            float wide = Mathf.Clamp(.05f * Mathf.Min(e.x, e.y) * 2, .01f, .022f);
            bool blister = f.kind == Fitting.Blister;
            foreach (bool across in new[] { true, false })
            {
                int many = across ? f.bars : f.rails; float half = across ? e.x : e.y;
                for (int k = 1; k <= many; k++)
                {
                    float at = -half + 2 * half * k / (many + 1), far = e.Across(at, across) - .002f;
                    const int pieces = 14;
                    var line = new List<Vector3>(); var up = new List<Vector3>();
                    var guess = new Vector2(on.u0, on.v0);
                    // from the middle out both ways, so that every guess is a near one
                    foreach (int hand in new[] { 1, -1 })
                    {
                        guess = new Vector2(on.u0, on.v0); bool found = true;
                        for (int s = 0; s <= pieces / 2 && found; s++)
                        {
                            float to = hand * far * (blister ? Mathf.Sin(s * Mathf.PI / pieces) : 2f * s / pieces);
                            Vector2 q = across ? new Vector2(at, to) : new Vector2(to, at);
                            if (s == 0) on.Find(q / 2, ref guess);
                            if (!on.Find(q, ref guess)) { found = false; break; }
                            if (s == 0 && hand < 0) continue;
                            Place p = On(on.g, guess.x, guess.y);
                            Vector3 point = p.p - p.n * GlassDeep, normal = p.n;
                            if (blister)
                            {
                                float share = e.Share(q), high = Swell(f, share, q.magnitude < 1e-4f ? 1 : q.normalized.x);
                                point += on.n * high;
                                normal = (on.a * q.x / (e.x * e.x) + on.b * q.y / (e.y * e.y) + on.n * Mathf.Max(high, .02f * f.rise) / (f.rise * f.rise)).normalized;
                            }
                            if (hand > 0) { line.Add(point); up.Add(normal); } else { line.Insert(0, point); up.Insert(0, normal); }
                        }
                    }
                    // in pieces if a gun's plate is in the way
                    int from = 0;
                    for (int s = 0; s <= line.Count; s++)
                    {
                        bool hidden = s < line.Count && collar > 0 && on.Of(line[s]).magnitude < collar * .93f;
                        if (s < line.Count && !hidden) continue;
                        if (s - from >= 2) Rod(mesh, on, line.GetRange(from, s - from), up.GetRange(from, s - from), wide, blister ? .009f : .01f);
                        from = s + 1;
                    }
                }
            }
        }

        static void Rod(MeshData mesh, Flat2 on, List<Vector3> line, List<Vector3> up, float wide, float high)
        {
            int n = line.Count; var ring = new Vector3[n, 4];
            for (int i = 0; i < n; i++)
            {
                Vector3 way = (line[Mathf.Min(n - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized, side = Vector3.Cross(up[i], way).normalized, top = Vector3.Cross(way, side);
                ring[i, 0] = line[i] - side * wide / 2 - top * .003f; ring[i, 1] = line[i] - side * wide / 2 + top * high; ring[i, 2] = line[i] + side * wide / 2 + top * high; ring[i, 3] = line[i] + side * wide / 2 - top * .003f;
            }
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 4; k++) Slab(mesh, on, ring[i, k], ring[i + 1, k], ring[i + 1, (k + 1) % 4], ring[i, (k + 1) % 4]);
            Slab(mesh, on, ring[0, 0], ring[0, 1], ring[0, 2], ring[0, 3]); Slab(mesh, on, ring[n - 1, 3], ring[n - 1, 2], ring[n - 1, 1], ring[n - 1, 0]);
        }

        static void Slab(MeshData mesh, Flat2 on, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (n.magnitude < 1e-12f) return;
            int first = mesh.vertices.Count;
            foreach (Vector3 p in new[] { a, b, c, d }) { Vector2 q = on.Of(p); mesh.Vertex(p, n / n.magnitude, on.b, on.a, on.uv + new Vector2(q.y, q.x)); }
            Real(mesh, first, first + 1, first + 2); Real(mesh, first, first + 2, first + 3);
        }

        /// <summary>The turret spot that fits a turret with a collar of this radius: its ring lies just under the collar's edge, so that no gap shows and the collar's wall
        /// (it reaches 17 cm down, for turrets that stand on bare skin) stays inside the fairing.</summary>
        public static float SpotFor(float collar) { return 2 * (collar - .01f); }
        const float Collared = .185f;                           // how far down the fairing leaves room for that wall

        // a level ring on a fairing that rises from the skin, with a floor for the turret's foot
        static float Turret(Body body, MeshData skin, Fitted fit, Vector3[] foot)
        {
            Fitting f = fit.f; Flat2 on = fit.on; Vector3 n = on.n;
            float r = f.length / 2, high = 0;
            for (int k = 0; k <= 3; k++)                        // clear of the skin everywhere under it
                for (int i = 0; i < Round; i += 2)
                {
                    float share = k / 4f;
                    Place p = On(on.g, Mathf.Lerp(on.u0, fit.foot[i].x, share), Mathf.Lerp(on.v0, fit.foot[i].y, share));
                    high = Mathf.Max(high, Vector3.Dot(p.p - on.c, n));
                }
            foreach (Vector3 p in foot) high = Mathf.Max(high, Vector3.Dot(p - on.c, n));
            high += .006f + f.rise;
            Vector2[] circle = new Edge(1, 1, 1).Points();
            System.Func<float, float, Vector3[]> ring = (radius, up) => Each(foot, i => on.c + (on.a * circle[i].x + on.b * circle[i].y) * radius + n * up);
            const float lip = .012f; float track = Mathf.Min(.035f, .06f * r);
            Vector3[] shoulder = ring(r + track, high + lip * .4f);
            // the fairing swells a little on its way up
            var rise = new List<Vector3[]> { foot };
            for (int s = 1; s < 5; s++)
            {
                float t = s / 5f;
                rise.Add(Each(foot, i =>
                {
                    Vector3 up = shoulder[i] - foot[i]; float drop = Vector3.Dot(up, n); up -= n * drop;
                    if (Vector3.ProjectOnPlane(foot[i] - on.c, n).sqrMagnitude > (r + track) * (r + track)) return foot[i] + up * t + n * drop * (t + .35f * t * (1 - t));
                    // the foot is narrower than the ring: straight down past the turret's collar, and only then in to the foot
                    float wall = Mathf.Min(Collared, drop * .97f), deep = s > 2 ? wall * (5 - s) / 2 : Mathf.Lerp(drop, wall, s / 3f);
                    return foot[i] + up * (s > 2 ? 1 : s / 3f) + n * (drop - deep);
                }));
            }
            rise.Add(shoulder);
            Sheet(skin, on, rise, false);
            Vector3[] crest = ring(r + track * .75f, high + lip), edge = ring(r, high + lip), floor = ring(r, high);
            Sheet(skin, on, shoulder, crest); Sheet(skin, on, crest, edge); Sheet(skin, on, edge, floor);
            Sheet(body.inner, on, new List<Vector3[]> { floor, ring(r * .5f, high) }, true);
            fit.spot.mountAt = on.c + n * high; fit.spot.mountWay = n;
            body.hulls.Add(Pile(new List<Vector3[]> { Each(foot, i => foot[i] - n * .004f), rise[3], shoulder, floor }));
            return Area(rise) - Area(new List<Vector3[]> { foot }) + Mathf.PI * r * r;
        }

        static float Area(List<Vector3[]> rings)                // of the sheet through them; a single one: of the plate in it
        {
            float area = 0;
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < Round; i++)
                {
                    Vector3 a = rings[r][i], b = rings[r][(i + 1) % Round], c = rings[r + 1][(i + 1) % Round], d = rings[r + 1][i];
                    area += (Vector3.Cross(b - a, c - a).magnitude + Vector3.Cross(c - a, d - a).magnitude) / 2;
                }
            if (rings.Count > 1) return area;
            Vector3 m = Vector3.zero; foreach (Vector3 p in rings[0]) m += p / Round;
            for (int i = 0; i < Round; i++) area += Vector3.Cross(rings[0][i] - m, rings[0][(i + 1) % Round] - m).magnitude / 2;
            return area;
        }

        // a closed collision shape through rings from the skin upwards. Half the points: the game takes 255 at most
        static MeshData Pile(List<Vector3[]> rings)
        {
            var hull = new MeshData(); const int n = Round / 2;
            foreach (Vector3[] ring in rings) for (int i = 0; i < n; i++) hull.vertices.Add(ring[2 * i]);
            for (int end = 0; end < 2; end++) { Vector3 m = Vector3.zero; for (int i = 0; i < n; i++) m += hull.vertices[(end == 0 ? 0 : (rings.Count - 1) * n) + i] / n; hull.vertices.Add(m); }
            int bottom = rings.Count * n, top = bottom + 1, last = (rings.Count - 1) * n;
            for (int r = 0; r + 1 < rings.Count; r++)
                for (int i = 0; i < n; i++) { int a = r * n + i, b = r * n + (i + 1) % n; hull.Triangle(a, b, b + n); hull.Triangle(a, b + n, a + n); }
            for (int i = 0; i < n; i++) { hull.Triangle(bottom, (i + 1) % n, i); hull.Triangle(top, last + i, last + (i + 1) % n); }
            return hull;
        }

        /// <summary>Where a line of sight (its way of length 1) first meets the skin from outside, or else passes nearest to it, as shares round and along.</summary>
        internal static bool Aim(Grid g, Vector3 eye, Vector3 way, out float place, out float at)
        {
            place = at = 0; float nearest = float.MaxValue;
            List<Vector3> v = g.mesh.vertices;
            for (int r = 0; r + 1 < g.v.Length; r++)
            {
                if (g.seam[r]) continue;
                for (int c = 0; c + 1 < g.columns; c++)
                    for (int half = 0; half < 2; half++)
                    {
                        int a = r * g.columns + c, b = half == 0 ? a + 1 : a + g.columns + 1, d = half == 0 ? a + g.columns + 1 : a + g.columns;
                        Vector3 p = v[a], e1 = v[b] - p, e2 = v[d] - p, h = Vector3.Cross(way, e2);
                        float det = Vector3.Dot(e1, h);
                        if (Mathf.Abs(det) < 1e-12f || Vector3.Dot(Vector3.Cross(e1, e2), way) > 0) continue;
                        Vector3 s = eye - p, q = Vector3.Cross(s, e1);
                        float x = Vector3.Dot(s, h) / det, y = Vector3.Dot(way, q) / det, far = Vector3.Dot(e2, q) / det;
                        if (x < 0 || y < 0 || x + y > 1 || far <= 0 || far >= nearest) continue;
                        nearest = far;
                        place = Mathf.Lerp(g.u[c], g.u[c + 1], half == 0 ? x + y : x); at = Mathf.Lerp(g.v[r], g.v[r + 1], half == 0 ? y : x + y);
                    }
            }
            if (nearest < float.MaxValue) return true;
            // it passes beside the part: the place on the skin that it comes nearest to
            for (int r = 0; r < g.v.Length; r++)
                for (int c = 0; c + 1 < g.columns; c++)
                    foreach (bool along in new[] { false, true })
                    {
                        if (along && (r + 1 == g.v.Length || g.seam[r])) continue;
                        int a = r * g.columns + c;
                        Vector3 p = v[a] - eye, e = v[along ? a + g.columns : a + 1] - v[a], pf = p - way * Vector3.Dot(p, way), ef = e - way * Vector3.Dot(e, way);
                        float t = ef.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(-Vector3.Dot(pf, ef) / ef.sqrMagnitude), off = (pf + ef * t).sqrMagnitude;
                        if (off >= nearest) continue;
                        nearest = off; place = along ? g.u[c] : Mathf.Lerp(g.u[c], g.u[c + 1], t); at = along ? Mathf.Lerp(g.v[r], g.v[r + 1], t) : g.v[r];
                    }
            return nearest < float.MaxValue;
        }
    }
}
