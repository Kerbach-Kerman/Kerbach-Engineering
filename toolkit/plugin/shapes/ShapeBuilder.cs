// The shape builder of the procedural parts: blends outlines (profiles) along an axis into a skin, end plates and a collision shape, and measures
// them. Plain mathematics without calls into the running game, so tests/ShapeTests.cs can check it outside KSP.
// Axes are the part's: +Y forward, X sideways, +Z towards the belly in the spaceplane hangar. Lengths in metres.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>A closed outline seen along the axis, ready for building. x = sideways, y = the part's Z. Starts at the middle of the belly, runs up the
    /// +x side and down the -x side; the last point repeats the first. A sharp corner is two points in one place with different normals. All
    /// profiles blended together need the same number of points: Outline.Pair makes two that match.</summary>
    public class Profile
    {
        public Vector2[] points, normals;
        public float[] along;               // share of the way round, 0 to 1
        public float perimeter;

        public Profile(Vector2[] points, Vector2[] normals)
        {
            this.points = points;
            this.normals = normals;
            along = new float[points.Length];
            for (int i = 1; i < points.Length; i++) along[i] = along[i - 1] + (points[i] - points[i - 1]).magnitude;
            perimeter = along[points.Length - 1];
            for (int i = 0; i < points.Length; i++) along[i] /= perimeter;
        }
    }

    /// <summary>An outline as the player draws it: the right half of a shape that is the same left and right, as corner points from the top middle
    /// (x = 0) to the bottom middle (x = 0), each with a rounding from 0 (sharp) to 1 (as round as its two edges allow). x from 0 to 1 is the share of
    /// half the width, y from -1 (top) to 1 (belly) the share of half the height. A box with full rounding is an exact ellipse.</summary>
    public class Outline
    {
        public const int MaxPoints = 14, FilletSteps = 16;
        public List<Vector2> points = new List<Vector2>();
        public List<float> rounding = new List<float>();

        public static Outline Box(float roundness)
        {
            float r = Mathf.Clamp01(roundness);
            var o = new Outline();
            o.Add(0, -1, 0); o.Add(1, -1, r); o.Add(1, 1, r); o.Add(0, 1, 0);
            return o;
        }

        public Outline Add(float x, float y, float r) { points.Add(new Vector2(x, y)); rounding.Add(r); return this; }

        public Outline Clone() { return new Outline { points = new List<Vector2>(points), rounding = new List<float>(rounding) }; }

        /// <summary>The same rounding on every corner but the two in the middle.</summary>
        public void RoundAll(float r) { for (int i = 1; i < rounding.Count - 1; i++) rounding[i] = Mathf.Clamp01(r); }

        public override string ToString()
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < points.Count; i++)
                text.Append(i > 0 ? " " : "").Append(Number(points[i].x)).Append(',').Append(Number(points[i].y)).Append(',').Append(Number(rounding[i]));
            return text.ToString();
        }

        static string Number(float f) { return f.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>Null if the text is no outline.</summary>
        public static Outline Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var o = new Outline();
            foreach (string point in text.Trim().Split(' '))
            {
                string[] f = point.Split(',');
                float x, y, r;
                var style = System.Globalization.NumberStyles.Float; var culture = System.Globalization.CultureInfo.InvariantCulture;
                if (f.Length != 3 || !float.TryParse(f[0], style, culture, out x) || !float.TryParse(f[1], style, culture, out y) || !float.TryParse(f[2], style, culture, out r)) return null;
                if (float.IsNaN(x + y + r)) return null;
                o.Add(Mathf.Clamp01(x), Mathf.Clamp(y, -1, 1), Mathf.Clamp01(r));
            }
            if (o.points.Count < 3 || o.points.Count > MaxPoints) return null;
            o.points[0] = new Vector2(0, o.points[0].y); o.points[o.points.Count - 1] = new Vector2(0, o.points[o.points.Count - 1].y);
            return o;
        }

        /// <summary>The right half as a fine line of points in metres, from the top middle to the bottom middle; sharp[i] marks a sharp corner;
        /// where[i] says which corner a point belongs to: the corner's number at a sharp one, from a quarter before to a quarter after it round a rounding.</summary>
        public void Trace(float width, float height, List<Vector2> line, List<bool> sharp, List<float> where)
        {
            int k = points.Count - 1;
            var scale = new Vector2(width / 2, height / 2);
            System.Func<int, Vector2> corner = i => { Vector2 p = Vector2.Scale(points[i < 0 ? -i : i > k ? 2 * k - i : i], scale); if (i < 0 || i > k) p.x = -p.x; return p; };
            System.Func<int, float> round = i => rounding[i < 0 ? -i : i > k ? 2 * k - i : i];
            for (int i = 0; i <= k; i++)
            {
                Vector2 p = corner(i), toBefore = corner(i - 1) - p, toAfter = corner(i + 1) - p;
                float r = round(i), before = toBefore.magnitude, after = toAfter.magnitude;
                // each edge is shared by the roundings at its two ends, so they never overlap
                float tb = r <= 0 ? 0 : before * r * r / (r + round(i - 1)), ta = r <= 0 ? 0 : after * r * r / (r + round(i + 1));
                float cos = before > 1e-9f && after > 1e-9f ? Vector2.Dot(toBefore, toAfter) / before / after : -1;
                bool straight = cos < -.99985f;                 // under 1 degree
                if (r <= 0 || straight || Mathf.Max(tb, ta) < .005f * (width + height))         // too small a rounding to see: a sharp corner
                {
                    Put(line, sharp, where, p, !straight, i);
                    continue;
                }
                Vector2 a = p + toBefore / before * tb, b = p + toAfter / after * ta;
                float w = Mathf.Sqrt(Mathf.Max(0, (1 - cos) / 2));         // sine of half the corner's angle: a circle's arc when the two legs are equal
                int from = i == 0 ? FilletSteps / 2 : 0, to = i == k ? FilletSteps / 2 : FilletSteps;
                for (int step = from; step <= to; step++)
                {
                    float u = (float)step / FilletSteps, ka = (1 - u) * (1 - u), kp = 2 * u * (1 - u) * w, kb = u * u;
                    Put(line, sharp, where, (ka * a + kp * p + kb * b) / (ka + kp + kb), false, i + (u - .5f) / 2);
                }
            }
            line[0] = new Vector2(0, line[0].y); line[line.Count - 1] = new Vector2(0, line[line.Count - 1].y);
        }

        static void Put(List<Vector2> line, List<bool> sharp, List<float> where, Vector2 p, bool isSharp, float at)
        {
            if (line.Count > 0 && (line[line.Count - 1] - p).sqrMagnitude < 1e-12f) { sharp[sharp.Count - 1] |= isSharp; return; }
            line.Add(p); sharp.Add(isSharp); where.Add(at);
        }

        /// <summary>True if the outline, at this width and height, runs across itself: such a shape has no proper inside.</summary>
        public bool Crosses(float width, float height)
        {
            var line = new List<Vector2>();
            Trace(width, height, line, new List<bool>(), new List<float>());
            for (int i = line.Count - 2; i > 0; i--) line.Add(new Vector2(-line[i].x, line[i].y));
            int n = line.Count;
            for (int i = 0; i < n; i++)
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;         // neighbours round the end
                    Vector2 a = line[i], b = line[(i + 1) % n], c = line[j], d = line[(j + 1) % n];
                    float ab = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x), ab2 = (b.x - a.x) * (d.y - a.y) - (b.y - a.y) * (d.x - a.x);
                    float cd = (d.x - c.x) * (a.y - c.y) - (d.y - c.y) * (a.x - c.x), cd2 = (d.x - c.x) * (b.y - c.y) - (d.y - c.y) * (b.x - c.x);
                    if (ab * ab2 < 0 && cd * cd2 < 0) return true;
                }
            return false;
        }

        /// <summary>The outline that wraps a cloud of points, such as the corners of another part's skin near where it joins: x sideways, y towards the
        /// belly, in metres from the axis. The cloud is taken as the same left and right, and hollows are bridged. Gives a rounded box where one
        /// fits, otherwise up to MaxPoints corners. Null if there are too few points. width and height are what the end must be set to.</summary>
        public static Outline Fit(List<Vector2> cloud, out float width, out float height)
        {
            width = height = 0;
            var all = new List<Vector2>();
            foreach (Vector2 p in cloud) { all.Add(new Vector2(Mathf.Abs(p.x), p.y)); all.Add(new Vector2(-Mathf.Abs(p.x), p.y)); }
            if (all.Count < 6) return null;
            // the string round the cloud: sorted, then the lower and upper halves swept, keeping only left turns
            all.Sort((p, q) => p.x != q.x ? p.x.CompareTo(q.x) : p.y.CompareTo(q.y));
            var hull = new List<Vector2>();
            for (int pass = 0; pass < 2; pass++)
            {
                int start = hull.Count;
                for (int i = 0; i < all.Count; i++)
                {
                    Vector2 p = pass == 0 ? all[i] : all[all.Count - 1 - i];
                    while (hull.Count >= start + 2 && ShapeBuilder.Twice(hull[hull.Count - 2], hull[hull.Count - 1], p) <= 0) hull.RemoveAt(hull.Count - 1);
                    hull.Add(p);
                }
                hull.RemoveAt(hull.Count - 1);
            }
            float top = float.MaxValue, bottom = float.MinValue;
            foreach (Vector2 p in hull) { width = Mathf.Max(width, 2 * p.x); top = Mathf.Min(top, p.y); bottom = Mathf.Max(bottom, p.y); }
            height = 2 * Mathf.Max(-top, bottom);
            if (width < .01f || bottom - top < .01f || height < .01f) return null;
            // its right half from the top middle to the bottom middle, in shares of half the width and height
            float middle = (top + bottom) / 2, w = width, h = height;
            var half = hull.FindAll(p => p.x >= 0);
            half.Sort((p, q) => Mathf.Atan2(Mathf.Abs(p.x), middle - p.y).CompareTo(Mathf.Atan2(Mathf.Abs(q.x), middle - q.y)));       // Abs: -0 would count as the far side
            if (half[0].x > 0) half.Insert(0, new Vector2(0, half[0].y));
            if (half[half.Count - 1].x > 0) half.Add(new Vector2(0, half[half.Count - 1].y));
            float size = Mathf.Max(width, height);

            // a rounded box, if one lies within 1.5 % of the size everywhere
            Outline best = null; float bestMiss = .015f * size;
            for (int step = 0; step <= 20; step++)
            {
                Outline box = Box(step / 20f);
                var line = new List<Vector2>();
                box.Trace(width, height, line, new List<bool>(), new List<float>());
                float miss = 0;
                foreach (Vector2 p in half) miss = Mathf.Max(miss, Away(p, line));
                foreach (Vector2 p in line) miss = Mathf.Max(miss, Away(p, half));
                if (miss < bestMiss) { bestMiss = miss; best = box; }
            }
            if (best != null) return best;

            // otherwise its corners, leaving out those that stand out least until few enough are left
            var keep = new List<Vector2>(half);
            for (float allowed = .003f * size; ; allowed *= 1.5f)
            {
                for (bool removed = true; removed;)
                {
                    removed = false;
                    int least = -1; float leastOut = allowed;
                    for (int i = 1; i < keep.Count - 1; i++)
                    {
                        float stands = Away(keep[i], new List<Vector2> { keep[i - 1], keep[i + 1] });
                        if (stands < leastOut) { leastOut = stands; least = i; }
                    }
                    if (least > 0) { keep.RemoveAt(least); removed = true; }
                }
                if (keep.Count <= MaxPoints) break;
            }
            var o = new Outline();
            for (int i = 0; i < keep.Count; i++)
            {
                // a gentle bend is part of a curve: round it; a real corner stays sharp
                float bend = 0;
                if (i > 0 && i < keep.Count - 1) bend = Vector2.Angle(keep[i] - keep[i - 1], keep[i + 1] - keep[i]);
                o.Add(Mathf.Clamp01(keep[i].x / (w / 2)), Mathf.Clamp(keep[i].y / (h / 2), -1, 1), bend > 0 && bend < 40 ? .5f : 0);
            }
            return o.points.Count >= 3 ? o : null;
        }

        // how far a point is from a line of points
        static float Away(Vector2 p, List<Vector2> line)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < line.Count - 1; i++)
            {
                Vector2 ab = line[i + 1] - line[i];
                float t = ab.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - line[i], ab) / ab.sqrMagnitude);
                nearest = Mathf.Min(nearest, (p - (line[i] + ab * t)).magnitude);
            }
            return nearest;
        }

        // one half outline, measured
        class Half
        {
            public List<Vector2> line = new List<Vector2>();
            public List<bool> sharp = new List<bool>();
            public float[] share;                   // 0 to 1 down the half: by corner number, so that two outlines with as many corners match corner to
                                                    // corner whatever their sizes, or by distance if they have different numbers of corners
            public float[] arc;                     // 0 to 1 by distance
            public Vector2[] face, smooth;          // outward normal of the piece after each point, and of each point

            public Half(Outline o, float width, float height, bool byCorner)
            {
                var where = new List<float>();
                o.Trace(width, height, line, sharp, where);
                int n = line.Count;
                arc = new float[n]; face = new Vector2[n]; smooth = new Vector2[n];
                for (int i = 1; i < n; i++) arc[i] = arc[i - 1] + (line[i] - line[i - 1]).magnitude;
                for (int i = 0; i < n; i++) arc[i] /= arc[n - 1];
                arc[n - 1] = 1;
                share = arc;
                if (byCorner)
                {
                    share = new float[n];
                    for (int i = 0; i < n; i++) share[i] = where[i] / (o.points.Count - 1);
                    share[0] = 0; share[n - 1] = 1;
                }
                for (int i = 0; i < n - 1; i++) { Vector2 t = (line[i + 1] - line[i]).normalized; face[i] = new Vector2(t.y, -t.x); }
                face[n - 1] = face[n - 2];
                for (int i = 1; i < n - 1; i++) smooth[i] = (face[i - 1] + face[i]).normalized;
                smooth[0] = sharp[0] ? face[0] : new Vector2(0, -1);
                smooth[n - 1] = sharp[n - 1] ? face[n - 2] : new Vector2(0, 1);
            }

            /// <summary>The places this outline needs a point: corners, where a bend starts and ends, every few degrees round a bend, and not too far apart.</summary>
            public List<float> Places()
            {
                int n = line.Count;
                var turn = new float[n];
                for (int i = 1; i < n - 1; i++) turn[i] = Mathf.Acos(Mathf.Clamp(Vector2.Dot(face[i - 1], face[i]), -1, 1)) * Mathf.Rad2Deg;
                for (float coarser = 1; ; coarser *= 1.5f)
                {
                    var places = new List<float> { 0 };
                    float bend = 0, last = 0;
                    for (int i = 1; i < n - 1; i++)
                    {
                        bend += turn[i];
                        bool edge = turn[i] > .05f && (turn[i - 1] <= .05f || turn[i + 1] <= .05f) && coarser == 1;
                        if (!sharp[i] && !edge && bend < 11.2f * coarser && arc[i] - last < coarser / 12) continue;
                        places.Add(share[i]); bend = 0; last = arc[i];
                    }
                    places.Add(1);
                    if (places.Count <= 40 || coarser > 20) return places;
                }
            }

            /// <summary>Adds the point at this share of the way, twice if doubled: the second with the normal of what follows.</summary>
            public void At(float at, bool doubled, List<Vector2> points, List<Vector2> normals)
            {
                int i = System.Array.BinarySearch(share, at);
                Vector2 p, before, after;
                if (i >= 0)
                {
                    p = line[i];
                    before = sharp[i] && i > 0 ? face[i - 1] : smooth[i]; after = sharp[i] && i < line.Count - 1 ? face[i] : smooth[i];
                }
                else
                {
                    i = Mathf.Clamp(~i - 1, 0, line.Count - 2);
                    float t = Mathf.Clamp01((at - share[i]) / (share[i + 1] - share[i]));
                    p = Vector2.Lerp(line[i], line[i + 1], t);
                    before = after = Vector2.Lerp(sharp[i] ? face[i] : smooth[i], sharp[i + 1] ? face[i] : smooth[i + 1], t).normalized;
                }
                points.Add(p); normals.Add(before);
                if (doubled) { points.Add(p); normals.Add(after); }
            }

            public bool SharpAt(float at) { int i = System.Array.BinarySearch(share, at); return i >= 0 && sharp[i]; }
        }

        /// <summary>The two ends of a section as profiles with matching points: each gets a point wherever either of them needs one.</summary>
        public static Profile[] Pair(Outline rear, float rearWidth, float rearHeight, Outline front, float frontWidth, float frontHeight)
        {
            bool byCorner = rear.points.Count == front.points.Count;
            var halves = new[] { new Half(rear, rearWidth, rearHeight, byCorner), new Half(front, frontWidth, frontHeight, byCorner) };
            var places = new List<float>(halves[0].Places());
            places.AddRange(halves[1].Places());
            places.Sort();
            var kept = new List<float>();
            foreach (float at in places)
            {
                if (kept.Count > 0 && at == kept[kept.Count - 1]) continue;
                bool sharp = halves[0].SharpAt(at) || halves[1].SharpAt(at);
                if (!sharp && kept.Count > 0 && at - kept[kept.Count - 1] < 5e-4f && at < 1) continue;             // a needless near double
                if (kept.Count > 1 && at == 1 && 1 - kept[kept.Count - 1] < 5e-4f && !halves[0].SharpAt(kept[kept.Count - 1]) && !halves[1].SharpAt(kept[kept.Count - 1])) kept.RemoveAt(kept.Count - 1);
                kept.Add(at);
            }
            var result = new Profile[2];
            for (int h = 0; h < 2; h++)
            {
                var points = new List<Vector2>(); var normals = new List<Vector2>();
                foreach (float at in kept) halves[h].At(at, at > 0 && at < 1 && (halves[0].SharpAt(at) || halves[1].SharpAt(at)), points, normals);
                int n = points.Count;
                points[0] = new Vector2(0, points[0].y); points[n - 1] = new Vector2(0, points[n - 1].y);
                var loop = new Vector2[2 * n]; var loopNormals = new Vector2[2 * n];
                for (int i = 0; i < n; i++)
                {
                    // up the right side, backwards through the half, then down the left
                    int j = n - 1 - i;
                    loop[i] = points[j]; loopNormals[i] = normals[j];
                    loop[n + i] = new Vector2(points[i].x == 0 ? 0 : -points[i].x, points[i].y); loopNormals[n + i] = new Vector2(-normals[i].x, normals[i].y);
                }
                result[h] = new Profile(loop, loopNormals);
            }
            return result;
        }
    }

    /// <summary>A mesh as plain arrays. Triangles are wound so that cross(b - a, c - a) points outwards, as Unity wants.</summary>
    public class MeshData
    {
        public List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        public List<Vector4> tangents = new List<Vector4>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> triangles = new List<int>();

        public void Triangle(int a, int b, int c)
        {
            Vector3 p = vertices[a], q = vertices[b], r = vertices[c];
            if (!p.Equals(q) && !q.Equals(r) && !r.Equals(p))       // skips the points stacked in a sharp corner; Equals is exact, == is not
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }
        }

        public void Vertex(Vector3 position, Vector3 normal, Vector3 uDirection, Vector3 vDirection, Vector2 texture)
        {
            Vector3 t = (uDirection - normal * Vector3.Dot(normal, uDirection)).normalized;
            float hand = Vector3.Dot(Vector3.Cross(normal, t), vDirection) < 0 ? -1 : 1;
            vertices.Add(position); normals.Add(normal); tangents.Add(new Vector4(t.x, t.y, t.z, hand)); uv.Add(texture);
        }
    }

    public class Body
    {
        public MeshData skin = new MeshData(), ends = new MeshData();
        public MeshData hull = new MeshData();                  // the collision shape: positions and faces only, the two end outlines joined.
                                                                // Closed and outward facing, because Ferram Aerospace may measure it in place of the skin
        public float skinArea, volume;                          // m2 without the end plates, m3
        public Vector3 skinCentre;                              // centre of the skin's area: the centre of mass of an empty shell
    }

    public static class ShapeBuilder
    {
        const int Rings = 4;
        const float PanelSize = 1f;                             // metres one picture of the skin covers, before rounding to whole panels

        /// <summary>A straight blend between two outlines, the first at y = -length/2 and the second at +length/2.</summary>
        public static Body Section(float length, Profile rear, Profile front)
        {
            var body = new Body();
            int count = rear.points.Length;
            float across = Mathf.Max(1, Mathf.Round((rear.perimeter + front.perimeter) / 2 / PanelSize)), lengthwise = Mathf.Max(1, Mathf.Round(length / PanelSize));
            for (int ring = 0; ring <= Rings; ring++)
            {
                float t = (float)ring / Rings;
                for (int i = 0; i < count; i++)
                {
                    Vector2 p = ring == 0 ? rear.points[i] : ring == Rings ? front.points[i] : Vector2.Lerp(rear.points[i], front.points[i], t);     // the ends exactly, to meet the end plates
                    Vector2 n = Vector2.Lerp(rear.normals[i], front.normals[i], t).normalized;
                    // two very different outlines: their blended normals can point well away from the skin between them, so measure it there
                    int before = i == 0 ? count - 2 : i - 1, after = i == count - 1 ? 1 : i + 1;
                    Vector2 round = Vector2.Lerp(rear.points[after], front.points[after], t) - Vector2.Lerp(rear.points[before], front.points[before], t);
                    var measured = new Vector2(-round.y, round.x).normalized;
                    if (round.sqrMagnitude > 1e-10f && Vector2.Dot(n, measured) < .8f) n = measured;
                    Vector2 slope = (front.points[i] - rear.points[i]) / length;
                    var normal = new Vector3(n.x, -Vector2.Dot(slope, n), n.y).normalized;
                    float u = (rear.along[i] + front.along[i]) / 2;
                    body.skin.Vertex(new Vector3(p.x, (t - .5f) * length, p.y), normal, new Vector3(n.y, 0, -n.x), Vector3.up, new Vector2(u * across, t * lengthwise));
                }
            }
            for (int ring = 0; ring < Rings; ring++)
                for (int i = 0; i < count - 1; i++)
                {
                    int a = ring * count + i, b = a + 1, c = a + count, d = c + 1;
                    body.skin.Triangle(a, b, d);
                    body.skin.Triangle(a, d, c);
                }
            // the end plates and the collision shape use each place once; a place counts as one if both ends have their points together there
            var once = new List<int>();
            for (int i = 0; i < count - 1; i++)
                if (once.Count == 0 || rear.points[i] != rear.points[once[once.Count - 1]] || front.points[i] != front.points[once[once.Count - 1]]) once.Add(i);
            End(body.ends, rear, once, -length / 2, -1);
            End(body.ends, front, once, length / 2, 1);
            MeshData hull = body.hull;
            var some = new List<int>();                         // a collision shape may have 255 points
            for (int i = 0, step = (once.Count * 2 + 253) / 254; i < once.Count; i += step) some.Add(once[i]);
            foreach (int i in some) hull.vertices.Add(new Vector3(rear.points[i].x, -length / 2, rear.points[i].y));
            foreach (int i in some) hull.vertices.Add(new Vector3(front.points[i].x, length / 2, front.points[i].y));
            for (int i = 0, n = some.Count; i < n; i++)
            {
                int a = i, b = (i + 1) % n, c = n + i, d = n + b;
                hull.Triangle(a, b, d);
                hull.Triangle(a, d, c);
            }
            var rearPlate = new List<Vector2>(); var frontPlate = new List<Vector2>();
            foreach (int i in some) { rearPlate.Add(rear.points[i]); frontPlate.Add(front.points[i]); }
            foreach (int[] t in Plate(rearPlate)) hull.Triangle(t[0], t[2], t[1]);
            foreach (int[] t in Plate(frontPlate)) hull.Triangle(some.Count + t[0], some.Count + t[1], some.Count + t[2]);
            Measure(body);
            return body;
        }

        // a flat plate; the picture lies flat on it at its real size, a panel line half a metre either side of the middle
        static void End(MeshData mesh, Profile profile, List<int> once, float y, int side)
        {
            int first = mesh.vertices.Count;
            var normal = new Vector3(0, side, 0);
            var outline = new List<Vector2>();
            foreach (int i in once)
            {
                Vector2 p = profile.points[i];
                outline.Add(p);
                mesh.Vertex(new Vector3(p.x, y, p.y), normal, Vector3.right, Vector3.forward, (p + new Vector2(.5f, .5f)) / PanelSize);
            }
            foreach (int[] t in Plate(outline))
                if (side > 0) mesh.Triangle(first + t[0], first + t[1], first + t[2]); else mesh.Triangle(first + t[0], first + t[2], first + t[1]);
        }

        public static float Twice(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }      // twice the area of a triangle, with its sign

        /// <summary>Cuts an outline, which may have hollows, into triangles by cutting off one corner after another. The triangles turn the way the
        /// front plate needs. Every edge of the outline is the edge of one triangle, flat ones included, so the plate meets the skin without gaps.</summary>
        public static List<int[]> Plate(List<Vector2> outline)
        {
            var left = new List<int>();
            for (int i = 0; i < outline.Count; i++) left.Add(i);
            float turns = 0;
            for (int i = 0; i < outline.Count; i++) turns += outline[i].x * outline[(i + 1) % outline.Count].y - outline[(i + 1) % outline.Count].x * outline[i].y;
            float way = turns < 0 ? -1 : 1;
            var triangles = new List<int[]>();
            while (left.Count > 2)
            {
                int best = -1; float bestArea = float.MinValue;
                for (int i = 0; i < left.Count && best < 0; i++)
                {
                    Vector2 a = outline[left[(i + left.Count - 1) % left.Count]], b = outline[left[i]], c = outline[left[(i + 1) % left.Count]];
                    float area = Twice(a, b, c) * way;
                    if (area < -1e-9f) continue;
                    bool flat = area <= 1e-9f, free = !flat || Vector2.Dot(a - b, c - b) <= 0;          // a flat corner goes if it lies between its neighbours
                    for (int j = 0; j < left.Count && free && !flat; j++)
                    {
                        Vector2 q = outline[left[j]];
                        if (q == a || q == b || q == c) continue;
                        free = !(Twice(a, b, q) * way >= 0 && Twice(b, c, q) * way >= 0 && Twice(c, a, q) * way >= 0);       // on the edge counts as inside
                    }
                    if (free) best = i;
                }
                if (best < 0)                                   // an outline that crosses itself: cut where it is least wrong
                    for (int i = 0; i < left.Count; i++)
                    {
                        float area = Twice(outline[left[(i + left.Count - 1) % left.Count]], outline[left[i]], outline[left[(i + 1) % left.Count]]) * way;
                        if (area > bestArea) { bestArea = area; best = i; }
                    }
                int before = left[(best + left.Count - 1) % left.Count], after = left[(best + 1) % left.Count];
                triangles.Add(way > 0 ? new[] { before, after, left[best] } : new[] { before, left[best], after });
                left.RemoveAt(best);
            }
            return triangles;
        }

        static void Measure(Body body)
        {
            foreach (MeshData mesh in new[] { body.skin, body.ends })
                for (int i = 0; i < mesh.triangles.Count; i += 3)
                {
                    Vector3 a = mesh.vertices[mesh.triangles[i]], b = mesh.vertices[mesh.triangles[i + 1]], c = mesh.vertices[mesh.triangles[i + 2]];
                    body.volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6;
                    if (mesh != body.skin) continue;
                    float area = Vector3.Cross(b - a, c - a).magnitude / 2;
                    body.skinArea += area;
                    body.skinCentre += (a + b + c) / 3 * area;
                }
            body.skinCentre /= body.skinArea;
        }
    }

    /// <summary>The sizes and outlines of a fuselage section, and where things attached to it belong.</summary>
    public struct SectionSize
    {
        public float length, frontWidth, frontHeight, rearWidth, rearHeight;
        public Outline front, rear;

        public Body Build()
        {
            Profile[] ends = Outline.Pair(rear, rearWidth, rearHeight, front, frontWidth, frontHeight);
            return ShapeBuilder.Section(length, ends[0], ends[1]);
        }

        /// <summary>The middle of the belly halfway along: where the part's own surface attachment sits.</summary>
        public Vector3 Belly { get { return new Vector3(0, 0, (front.points[front.points.Count - 1].y * frontHeight + rear.points[rear.points.Count - 1].y * rearHeight) / 4); } }

        /// <summary>Where a point on this section goes when the section becomes the other one: same share of the length, same side.</summary>
        public Vector3 Move(Vector3 point, SectionSize to)
        {
            float t = Mathf.Clamp01(point.y / length + .5f);
            return new Vector3(point.x * Mathf.Lerp(to.rearWidth, to.frontWidth, t) / Mathf.Lerp(rearWidth, frontWidth, t), point.y * to.length / length,
                               point.z * Mathf.Lerp(to.rearHeight, to.frontHeight, t) / Mathf.Lerp(rearHeight, frontHeight, t));
        }
    }
}
