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
    /// half the width, y from -1 (top) to 1 (belly) the share of half the height. A corner may lie beyond 1: the width and height are only the measure
    /// that all corners scale with, not a wall (Station.Reach says how far the shape really goes). A box with full rounding is an exact ellipse.</summary>
    public class Outline
    {
        public const int MaxPoints = 24, FilletSteps = 16;
        public const float Beyond = 300;                        // the most a corner's share may be: 7.5 m out at the least width, 5 cm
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
                o.Add(Mathf.Clamp(x, 0, Beyond), Mathf.Clamp(y, -Beyond, Beyond), Mathf.Clamp01(r));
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
            float farX = 1, farY = 1;                       // corners may lie beyond the width and height
            foreach (Vector2 p in points) { farX = Mathf.Max(farX, p.x); farY = Mathf.Max(farY, Mathf.Abs(p.y)); }
            float seen = .005f * (width * farX + height * farY);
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
                if (r <= 0 || straight || Mathf.Max(tb, ta) < seen)         // too small a rounding to see: a sharp corner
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

        /// <summary>The section of a skin at a joint. triangles: three corners each, y along the part. Every triangle edge that crosses the plane at
        /// y is followed to the plane at joint, or to its own end if it stops short of it, and gives one point (x sideways, z towards the belly).
        /// So skin that slopes away from the joint is read where it meets the joint, and a small rim or chamfer at the very end is left out.</summary>
        public static List<Vector2> Cut(List<Vector3> triangles, float y, float joint)
        {
            var cloud = new List<Vector2>();
            for (int i = 0; i + 2 < triangles.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = triangles[i + k], b = triangles[i + (k + 1) % 3];
                    if (a.y < y == b.y < y) continue;
                    float t = Mathf.Clamp01((joint - a.y) / (b.y - a.y));
                    cloud.Add(new Vector2(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t));
                }
            return cloud;
        }

        /// <summary>The string round a cloud of points, anticlockwise: sorted, then the lower and upper halves swept, keeping only left turns.</summary>
        public static List<Vector2> Hull(List<Vector2> cloud)
        {
            var all = new List<Vector2>(cloud);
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
            return hull;
        }

        /// <summary>The attached part's section at the joint, as a cloud of points (x sideways, z): the skin that a plane just beyond the joint cuts,
        /// followed back to the joint itself, so that a canopy fairing that starts to rise right at the joint, an intake or a fin further along stays
        /// out of it. Some parts have a narrow rim at the very end: if the cut is larger all round a little deeper and then stays the same, that is
        /// the part's real size; if it grows on one side only, or keeps growing, the first cut is right. side: +1 if the part lies towards +y.
        /// Null if nothing is there.</summary>
        public static List<Vector2> AtJoint(List<Vector3> triangles, float plane, float side)
        {
            var depths = new[] { .01f, .03f, .05f, .1f, .2f, .4f };
            var clouds = new List<Vector2>[depths.Length]; var widths = new float[depths.Length]; var heights = new float[depths.Length];
            int first = -1;
            for (int d = 0; d < depths.Length && (first < 0 || d < 3); d++)
            {
                List<Vector2> cloud = Cut(triangles, plane + side * depths[d], plane);
                if (cloud.Count >= 6 && Fit(cloud, out widths[d], out heights[d]) != null) clouds[d] = cloud;
                if (clouds[d] != null && first < 0) first = d;
            }
            if (first < 0) return null;
            if (first == 0 && clouds[1] != null && clouds[2] != null && widths[1] > widths[0] * 1.005f && heights[1] > heights[0] * 1.005f
                && Mathf.Abs(widths[2] - widths[1]) < .01f * widths[1] && Mathf.Abs(heights[2] - heights[1]) < .01f * heights[1]) return clouds[1];
            return clouds[first];
        }

        /// <summary>The outline that wraps a cloud of points, such as the corners of another part's skin near where it joins: x sideways, y towards the
        /// belly, in metres from the axis. The cloud is taken as the same left and right, and hollows are bridged. pairs: the cloud
        /// is a section from Cut or AtJoint, every two points a piece of its line; then hollows are followed too. Gives a rounded box where one fits, otherwise up to MaxPoints corners. Null if there are too few points. width and height are what the end must be set to.</summary>
        public static Outline Fit(List<Vector2> cloud, out float width, out float height, bool pairs = false)
        {
            width = height = 0;
            var all = new List<Vector2>();
            foreach (Vector2 p in cloud) { all.Add(new Vector2(Mathf.Abs(p.x), p.y)); all.Add(new Vector2(-Mathf.Abs(p.x), p.y)); }
            if (all.Count < 6) return null;
            List<Vector2> hull = Hull(all);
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
            if (pairs) half = Outside(cloud, top, bottom) ?? half;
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
            var keep = new List<int>();                         // numbers of the corners in half
            for (int i = 0; i < half.Count; i++) keep.Add(i);
            for (float allowed = .002f * size; ; allowed *= 1.25f)
            {
                for (bool removed = true; removed;)
                {
                    removed = false;
                    int least = -1; float leastOut = allowed;
                    for (int i = 1; i < keep.Count - 1; i++)
                    {
                        var chord = new List<Vector2> { half[keep[i - 1]], half[keep[i + 1]] };
                        float stands = 0;                       // of all the points this would leave out
                        for (int k = keep[i - 1] + 1; k < keep[i + 1]; k++) stands = Mathf.Max(stands, Away(half[k], chord));
                        if (stands < leastOut) { leastOut = stands; least = i; }
                    }
                    if (least > 0) { keep.RemoveAt(least); removed = true; }
                }
                if (keep.Count <= MaxPoints) break;
            }
            var o = new Outline();
            for (int i = 0; i < keep.Count; i++)
            {
                // a gentle bend among many is part of a curve: round it; a real corner stays sharp
                float bend = 0;
                if (i > 0 && i < keep.Count - 1) bend = Vector2.Angle(half[keep[i]] - half[keep[i - 1]], half[keep[i + 1]] - half[keep[i]]);
                Vector2 p = half[keep[i]];
                o.Add(Mathf.Clamp01(p.x / (w / 2)), Mathf.Clamp(p.y / (h / 2), -1, 1), bend > 0 && bend < 40 && keep.Count >= 6 ? .5f : 0);
            }
            return o.points.Count >= 3 ? o : null;
        }

        // the right half of a section's outside, from the top middle to the bottom middle. pieces: every two points a piece of the section's line, in
        // any order, taken as the same left and right. Looks out from a point on the middle line and keeps the farthest corner in each direction, so
        // whatever lies inside is left out, hollows are followed, and a gap in the skin is closed with a straight line. Tries several places to look
        // from and takes the one that sees deepest into the hollows. Null if the section does not go round
        static List<Vector2> Outside(List<Vector2> pieces, float top, float bottom)
        {
            var ends = new List<Vector2>(pieces.Count * 2);
            foreach (Vector2 p in pieces) ends.Add(p);
            for (int i = 0; i + 1 < pieces.Count; i += 2) { ends.Add(new Vector2(-pieces[i].x, pieces[i].y)); ends.Add(new Vector2(-pieces[i + 1].x, pieces[i + 1].y)); }
            List<Vector2> best = null; float least = float.MaxValue;
            for (int step = 2; step <= 8; step++)
            {
                var eye = new Vector2(0, Mathf.Lerp(top, bottom, step / 10f));
                var seen = new List<Vector2>();
                var ways = new List<Vector2> { new Vector2(0, -1), new Vector2(0, 1) };
                foreach (Vector2 p in ends) if (p.x > 1e-4f) ways.Add(p - eye);
                foreach (Vector2 way in ways)
                {
                    float far = Farthest(ends, eye, way.normalized);
                    if (far <= 0) continue;
                    bool middle = way.x == 0;
                    if (middle || far <= way.magnitude + 2e-4f) seen.Add(middle ? eye + way * far : eye + way);
                }
                seen.Sort((p, q) => Mathf.Atan2(p.x, eye.y - p.y).CompareTo(Mathf.Atan2(q.x, eye.y - q.y)));
                for (int i = seen.Count - 1; i > 0; i--) if ((seen[i] - seen[i - 1]).magnitude < 5e-4f) seen.RemoveAt(i == seen.Count - 1 ? i - 1 : i);
                if (seen.Count < 3) continue;
                if (seen[0].x > 0) seen.Insert(0, new Vector2(0, seen[0].y));
                if (seen[seen.Count - 1].x > 0) seen.Add(new Vector2(0, seen[seen.Count - 1].y));
                float area = 0;
                for (int i = 0; i + 1 < seen.Count; i++) area += Mathf.Abs(ShapeBuilder.Twice(eye, seen[i], seen[i + 1]));
                if (area < least * .999f) { least = area; best = seen; }
            }
            return best;
        }

        static float Farthest(List<Vector2> ends, Vector2 eye, Vector2 way)
        {
            float far = 0;
            for (int i = 0; i + 1 < ends.Count; i += 2)
            {
                Vector2 a = ends[i] - eye, b = ends[i + 1] - eye;
                float sa = way.x * a.y - way.y * a.x, sb = way.x * b.y - way.y * b.x;       // which side of the ray each end is on
                if (sa > 1e-5f && sb > 1e-5f || sa < -1e-5f && sb < -1e-5f) continue;
                float da = Vector2.Dot(a, way), db = Vector2.Dot(b, way);
                far = Mathf.Max(far, Mathf.Abs(sa - sb) < 2e-5f ? Mathf.Max(da, db) : Mathf.Lerp(da, db, sa / (sa - sb)));
            }
            return far;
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
            return Matched(new[] { rear, front }, new[] { rearWidth, frontWidth }, new[] { rearHeight, frontHeight });
        }

        /// <summary>Any number of outlines as profiles with matching points: each gets a point wherever any of them needs one.</summary>
        public static Profile[] Matched(Outline[] outlines, float[] widths, float[] heights)
        {
            bool byCorner = true;
            foreach (Outline o in outlines) byCorner &= o.points.Count == outlines[0].points.Count;
            var halves = new Half[outlines.Length];
            var places = new List<float>();
            for (int h = 0; h < halves.Length; h++)
            {
                halves[h] = new Half(outlines[h], widths[h], heights[h], byCorner);
                places.AddRange(halves[h].Places());
            }
            places.Sort();
            System.Func<float, bool> sharpAt = at => { foreach (Half half in halves) if (half.SharpAt(at)) return true; return false; };
            var kept = new List<float>();
            foreach (float at in places)
            {
                if (kept.Count > 0 && at == kept[kept.Count - 1]) continue;
                if (!sharpAt(at) && kept.Count > 0 && at - kept[kept.Count - 1] < 5e-4f && at < 1) continue;             // a needless near double
                if (kept.Count > 1 && at == 1 && 1 - kept[kept.Count - 1] < 5e-4f && !sharpAt(kept[kept.Count - 1])) kept.RemoveAt(kept.Count - 1);
                kept.Add(at);
            }
            var result = new Profile[halves.Length];
            for (int h = 0; h < halves.Length; h++)
            {
                var points = new List<Vector2>(); var normals = new List<Vector2>();
                foreach (float at in kept) halves[h].At(at, at > 0 && at < 1 && sharpAt(at), points, normals);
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

        public MeshData Copy() { return new MeshData { vertices = new List<Vector3>(vertices), normals = new List<Vector3>(normals), tangents = new List<Vector4>(tangents), uv = new List<Vector2>(uv), triangles = new List<int>(triangles) }; }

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
        public float across;                                    // how many metres of picture go once round the skin: a whole number
        public List<MeshData> hulls = new List<MeshData>();     // the collision shapes: positions and faces. One for each stretch between two outlines, more where that is hollow
                                                                // only. Each closed and outward facing, because Ferram Aerospace may measure them in
                                                                // place of the skin. The game wraps each in a shape without hollows, so a waist or a
                                                                // curve along the part is only hit correctly because every stretch has its own
        public List<Vector2[]> side = new List<Vector2[]>();    // seen from the side, from the rear: the top and the belly of every ring (x along, y towards the belly)
        public float skinArea, volume;                          // m2 without the end plates, m3
        public float inside;                                    // m3 a tank can use: all of it, or what is within the walls of a hollow part
        internal List<List<Vector2[]>> stretches; internal List<List<float[]>> stretchesY; internal float around;       // the rings of every stretch, for the collision shapes
        public float Around { get { return around; } }
        internal List<bool> openStretch; internal bool[] openColumn;            // a bay: which stretches its opening is in, and which columns of points it takes out there
        public List<Door> doors = new List<Door>();
        public MeshData glass = new MeshData(), inner = new MeshData();         // Fittings.cs: panes, and what is behind them
        public List<Spot> spots = new List<Spot>();             // every window, blister and turret spot, also those that found no room
        internal ShapeBuilder.Grid plain;                       // the skin without them, to find places on it
        internal List<ShapeBuilder.Cap> caps = new List<ShapeBuilder.Cap>();    // the plates in ends
        public Vector3 skinCentre;                              // centre of the skin's area: the centre of mass of an empty shell
    }

    public static partial class ShapeBuilder
    {
        const int Rings = 4, SmoothRings = 6;
        const float PanelSize = 1f;                             // metres one picture of the skin covers, before rounding to whole panels

        /// <summary>The scale nearest to the one asked for at which the picture goes a whole number of times, at least once, round a skin of this many metres.</summary>
        public static float PictureScale(float across, float asked) { return Mathf.Max(1, Mathf.Round(across * asked)) / Mathf.Max(1, across); }

        /// <summary>A straight blend between two outlines, the first at y = -length/2 and the second at +length/2.</summary>
        public static Body Section(float length, Profile rear, Profile front) { return Section(length, new[] { 0f, 1f }, new[] { rear, front }, false); }

        /// <summary>A skin through any number of outlines with matching points. at = where each stands, as a share of the length from the rear (0)
        /// to the front (1), rising. Straight from one to the next, or smooth: a curve through all of them that never swings past any.</summary>
        public static Body Section(float length, float[] at, Profile[] profiles, bool smooth) { return Section(length, at, profiles, smooth, null); }

        /// <summary>The same with rake: how far each outline leans, as metres forward per metre up (0 = upright). The outline keeps its shape as
        /// seen from the end; its points only slide along the part, the top forward and the belly back, or the other way round.
        /// offset: how far each outline's middle stands from the part's axis (x sideways, y towards the belly).
        /// shell: only the skin, without ends and collision shapes (for Hollow).</summary>
        public static Body Section(float length, float[] at, Profile[] profiles, bool smooth, float[] rake, Vector2[] offset = null, bool coarse = false, bool shell = false)
        {
            var body = new Body();
            int stations = profiles.Length, count = profiles[0].points.Length;
            var y = new float[stations];
            var ys = new float[stations][];                     // where each point of each outline stands along the part
            float around = 0;
            var u = new float[count];
            for (int k = 0; k < stations; k++)
            {
                y[k] = (at[k] - .5f) * length;
                ys[k] = new float[count];
                for (int i = 0; i < count; i++) ys[k][i] = y[k] - (rake == null ? 0 : rake[k]) * profiles[k].points[i].y;
                around += profiles[k].perimeter / stations;
                for (int i = 0; i < count; i++) u[i] += profiles[k].along[i] / stations;
            }
            float across = Mathf.Max(1, Mathf.Round(around / PanelSize)), lengthwise = Mathf.Max(1, Mathf.Round(length / PanelSize));

            body.across = across;
            if (offset != null)                                 // each about its own middle until here, from here on where it stands
            {
                profiles = (Profile[])profiles.Clone();
                for (int k = 0; k < stations; k++)
                {
                    var moved = new Vector2[count];
                    for (int i = 0; i < count; i++) moved[i] = profiles[k].points[i] + offset[k];
                    profiles[k] = new Profile(moved, profiles[k].normals);
                }
            }

            // smooth: how fast each point moves sideways per metre along, at each outline: the mean of its ways from the outline before and to
            // the one after, but nothing where the point turns back, and never more than three times the straight way to a neighbour. So no
            // point ever swings out past the outlines it runs between. Every point takes its own way, though: between two outlines that
            // differ a lot in size or rounding, neighbours near a corner can overtake each other and crease the skin there. Straight is exact
            var lean = new Vector2[stations][];
            for (int k = 0; k < stations; k++)
            {
                lean[k] = new Vector2[count];
                if (!smooth) continue;
                for (int i = 0; i < count; i++)
                {
                    Vector2 here = profiles[k].points[i];
                    Vector2 before = k > 0 ? (here - profiles[k - 1].points[i]) / (ys[k][i] - ys[k - 1][i]) : (profiles[1].points[i] - here) / (ys[1][i] - ys[0][i]);
                    Vector2 after = k < stations - 1 ? (profiles[k + 1].points[i] - here) / (ys[k + 1][i] - ys[k][i]) : before;
                    lean[k][i] = new Vector2(Lean(before.x, after.x), Lean(before.y, after.y));
                }
            }

            int rings = smooth && stations > 2 ? SmoothRings : Rings;
            var stretches = new List<List<Vector2[]>>(); var stretchesY = new List<List<float[]>>();
            for (int k = 0; k < stations - 1; k++)
            {
                Profile rear = profiles[k], front = profiles[k + 1];
                int first = body.skin.vertices.Count;
                var ringPoints = new List<Vector2[]>(); var ringY = new List<float[]>();
                for (int ring = 0; ring <= rings; ring++)
                {
                    float t = (float)ring / rings;
                    var points = new Vector2[count]; var slopes = new Vector2[count]; var yy = new float[count];
                    float leaning = rake == null ? 0 : Mathf.Lerp(rake[k], rake[k + 1], t);
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 a = rear.points[i], b = front.points[i];
                        float reach = ys[k + 1][i] - ys[k][i];
                        yy[i] = ring == 0 ? ys[k][i] : ring == rings ? ys[k + 1][i] : Mathf.Lerp(ys[k][i], ys[k + 1][i], t);
                        if (smooth)
                        {
                            float t2 = t * t, t3 = t2 * t;
                            points[i] = (2 * t3 - 3 * t2 + 1) * a + (t3 - 2 * t2 + t) * reach * lean[k][i] + (-2 * t3 + 3 * t2) * b + (t3 - t2) * reach * lean[k + 1][i];
                            slopes[i] = ((6 * t2 - 6 * t) * a + (3 * t2 - 4 * t + 1) * reach * lean[k][i] + (-6 * t2 + 6 * t) * b + (3 * t2 - 2 * t) * reach * lean[k + 1][i]) / reach;
                        }
                        else { points[i] = Vector2.Lerp(a, b, t); slopes[i] = (b - a) / reach; }
                        if (ring == 0) points[i] = a; else if (ring == rings) points[i] = b;        // the outlines exactly, to meet the end plates and each other
                    }
                    int highest = 0, lowest = 0;
                    for (int i = 1; i < count; i++) { if (points[i].y < points[highest].y) highest = i; if (points[i].y > points[lowest].y) lowest = i; }
                    body.side.Add(new[] { new Vector2(yy[highest], points[highest].y), new Vector2(yy[lowest], points[lowest].y) });
                    if (ring == 0 || ring == rings || rings > Rings) { ringPoints.Add(points); ringY.Add(yy); }
                    for (int i = 0; i < count; i++)
                    {
                        Vector2 n = Vector2.Lerp(rear.normals[i], front.normals[i], t).normalized;
                        // two very different outlines: their blended normals can point well away from the skin between them, so measure it there
                        int before = i == 0 ? count - 2 : i - 1, after = i == count - 1 ? 1 : i + 1;
                        Vector2 round = points[after] - points[before];
                        var measured = new Vector2(-round.y, round.x).normalized;
                        if (round.sqrMagnitude > 1e-10f && Vector2.Dot(n, measured) < .8f) n = measured;
                        // square to the skin's two ways: round the outline (which leans with the rake) and along the part
                        float span = round.magnitude;
                        var roundWay = new Vector3(n.y, span > 1e-5f ? (yy[after] - yy[before]) / span * Mathf.Sign(round.x * n.y - round.y * n.x) : leaning * n.x, -n.x);
                        Vector3 normal = Vector3.Cross(roundWay, new Vector3(slopes[i].x, 1, slopes[i].y)).normalized;
                        body.skin.Vertex(new Vector3(points[i].x, yy[i], points[i].y), normal, roundWay.normalized, Vector3.up, new Vector2(u[i] * across, (Mathf.Lerp(y[k], y[k + 1], t) / length + .5f) * lengthwise));     // the picture leans with the outlines
                    }
                }
                for (int ring = 0; ring < rings; ring++)
                    for (int i = 0; i < count - 1; i++)
                    {
                        int a = first + ring * count + i, b = a + 1, c = a + count, d = c + 1;
                        body.skin.Triangle(a, b, d);
                        body.skin.Triangle(a, d, c);
                    }
                stretches.Add(ringPoints); stretchesY.Add(ringY);
            }
            body.stretches = stretches; body.stretchesY = stretchesY; body.around = around;
            if (shell) return body;
            // collision shapes that leave out hollows: finer than a centimetre is for nobody, and a part with too many pieces gets coarser ones
            for (float hollow = coarse ? 1000 : Fine(around); ; hollow *= 1.6f)
            {
                body.hulls.Clear();
                for (int k = 0; k < stations - 1; k++) Hulls(body.hulls, stretches[k], stretchesY[k], hollow);
                if (body.hulls.Count <= Mathf.Max(MostHulls, stations - 1)) break;
            }
            End(body, profiles[0], ys[0], rake == null ? 0 : rake[0], -1);
            End(body, profiles[stations - 1], ys[stations - 1], rake == null ? 0 : rake[stations - 1], 1);
            Measure(body);
            return body;
        }

        static float Lean(float before, float after)
        {
            if (before * after <= 0) return 0;
            float most = 3 * Mathf.Min(Mathf.Abs(before), Mathf.Abs(after));
            return Mathf.Clamp((before + after) / 2, -most, most);
        }

        // each place of an outline once: the points stacked in a sharp corner count as one
        static List<int> Once(Vector2[] points)
        {
            var once = new List<int>();
            for (int i = 0; i < points.Length - 1; i++)
                if (once.Count == 0 || !points[i].Equals(points[once[once.Count - 1]])) once.Add(i);          // Equals: exactly, != lets 0.01 mm pass
            return once;
        }

        // The game closes every collision shape over its hollows, so a stretch is cut into pieces that have none deeper than `hollow`: first along the
        // part, where its rings sink in below the straight way from one to a later one, then each of those slices across, from the bottom of
        // a hollow to the place opposite that leaves the least. A stretch without hollows stays one piece
        static void Hulls(List<MeshData> hulls, List<Vector2[]> rings, List<float[]> y, float hollow)
        {
            for (int from = 0; from < rings.Count - 1;)
            {
                int to = from + 1;
                while (to < rings.Count - 1 && !Sinks(rings, y, from, to + 1, hollow)) to++;
                var slice = new List<Vector2[]> { rings[from] }; var sliceY = new List<float[]> { y[from] };
                if (to > from + 1) { slice.Add(rings[(from + to) / 2]); sliceY.Add(y[(from + to) / 2]); }
                slice.Add(rings[to]); sliceY.Add(y[to]);
                List<List<int>> pieces = Pieces(slice, hollow);
                foreach (List<int> piece in pieces)
                {
                    MeshData hull = Hull(slice, sliceY, piece, pieces.Count == 1);
                    if (pieces.Count == 1 || Volume(hull) > 1e-5f) hulls.Add(hull);          // the game can't make a shape of one that is all but flat
                }
                from = to;
            }
        }

        static float Volume(MeshData mesh)
        {
            float volume = 0;
            for (int i = 0; i < mesh.triangles.Count; i += 3) volume += Vector3.Dot(mesh.vertices[mesh.triangles[i]], Vector3.Cross(mesh.vertices[mesh.triangles[i + 1]], mesh.vertices[mesh.triangles[i + 2]])) / 6;
            return volume;
        }

        // does the skin between two rings lie deeper than the straight way between them? way = -1: does it stand out further?
        static bool Sinks(List<Vector2[]> rings, List<float[]> y, int from, int to, float hollow, int way = 1)
        {
            Vector2[] a = rings[from], b = rings[to];
            for (int r = from + 1; r < to; r++)
                for (int i = 0; i < a.Length - 1; i++)
                {
                    int before = i == 0 ? a.Length - 2 : i - 1;
                    Vector2 round = rings[r][i + 1] - rings[r][before];
                    if (round.sqrMagnitude < 1e-10f) continue;
                    Vector2 off = rings[r][i] - Vector2.Lerp(a[i], b[i], (y[r][i] - y[from][i]) / (y[to][i] - y[from][i]));
                    if ((off.y * round.x - off.x * round.y) / round.magnitude * way < -hollow) return true;
                }
            return false;
        }

        // the outline's points in groups, each the corners of a piece that is hollow nowhere, on none of the rings
        static List<List<int>> Pieces(List<Vector2[]> rings, float hollow)
        {
            var once = new List<int>();
            for (int i = 0; i < rings[0].Length - 1; i++)
            {
                bool moved = once.Count == 0;
                foreach (Vector2[] ring in rings) moved |= ring[i] != ring[once.Count == 0 ? 0 : once[once.Count - 1]];
                if (moved) once.Add(i);
            }
            var some = new List<int>();                         // a collision shape may have 255 points
            for (int i = 0, step = (once.Count * rings.Count + 253) / 254; i < once.Count; i += step) some.Add(once[i]);
            var done = new List<List<int>>(); var open = new Stack<List<int>>();
            open.Push(some);
            while (open.Count > 0)
            {
                List<int> piece = open.Pop(), one = null, two = null;
                int bottom;
                float deep = Depth(rings, piece, out bottom), least = float.MaxValue;
                if (deep > hollow && done.Count + open.Count < MostPieces)
                {
                    int n = piece.Count, step = Mathf.Max(1, n / 28);
                    int mirrored = piece.IndexOf(rings[0].Length - 1 - piece[bottom]);         // the same place on the other side of the part
                    for (int q = 0; q < n; q++)
                    {
                        int apart = Mathf.Abs(q - bottom);
                        if (apart < 2 || apart > n - 2 || q % step != 0 && q != mirrored) continue;
                        int low = Mathf.Min(q, bottom);
                        List<int> a = piece.GetRange(low, apart + 1), b = piece.GetRange(low + apart, n - low - apart);
                        b.AddRange(piece.GetRange(0, low + 1));
                        int unused;
                        float inA = Depth(rings, a, out unused), inB = Depth(rings, b, out unused), left = inA + inB + Mathf.Max(inA, inB);
                        // straight across is nicest if it is about as good
                        if (Mathf.Max(inA, inB) > deep * 1.001f || left >= (q == mirrored ? least * 1.05f : least) || !Inside(rings, piece, low, low + apart)) continue;
                        least = left; one = a; two = b;
                    }
                }
                if (one == null) done.Add(piece); else { open.Push(two); open.Push(one); }
            }
            return done;
        }

        static float Fine(float around) { return Mathf.Max(.01f, .008f * around / Mathf.PI); }

        // ---- a part that is open inside

        /// <summary>The outlines moved inwards by the thickness of the wall, point by point, so that they blend like the outer ones. Where the wall is
        /// thicker than a bend is wide, the points in between gather at the nearest that is still right. A wall too thick for an outline gets thinner.</summary>
        public static Profile[] Inset(Profile[] outer, float wall)
        {
            var result = new Profile[outer.Length];
            for (int k = 0; k < outer.Length; k++)
            {
                Vector2[] inner = null;
                for (float w = wall; inner == null; w *= .75f) inner = w < 1e-4f ? (Vector2[])outer[k].points.Clone() : Inset(outer[k].points, w);
                result[k] = new Profile(inner, outer[k].normals);
            }
            return result;
        }

        static Vector2[] Inset(Vector2[] loop, float wall)
        {
            int n = loop.Length - 1, half = loop.Length / 2;
            var inner = new Vector2[n + 1]; var good = new bool[n + 1];
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = loop[i], before = p, after = p;
                for (int k = 1; k < n && (before - p).sqrMagnitude < 1e-10f; k++) before = loop[(i - k + n) % n];
                for (int k = 1; k < n && (after - p).sqrMagnitude < 1e-10f; k++) after = loop[(i + k) % n];
                Vector2 a = (p - before).normalized, b = (after - p).normalized;
                Vector2 na = new Vector2(a.y, -a.x), nb = new Vector2(b.y, -b.x);           // inwards, for a loop that runs as Matched makes them
                inner[i] = p + (na + nb) / Mathf.Max(.02f, 1 + Vector2.Dot(na, nb)) * wall;
                good[i] = Within(loop, inner[i], wall * .98f);
                any |= good[i];
            }
            if (!any) return null;
            for (int i = 0; i < n; i++)
            {
                if (good[i]) continue;
                int back = 1, on = 1;
                while (!good[(i - back + n) % n]) back++;
                while (!good[(i + on) % n]) on++;
                Vector2 a = inner[(i - back + n) % n], b = inner[(i + on) % n];
                inner[i] = back <= on ? a : b;
                // a waist narrower than its two walls: the way across would cut through the outside, so it runs along the middle, where both sides meet
                bool free = true;
                for (int k = 1; k < 8 && free; k++) free = Within(loop, Vector2.Lerp(a, b, k / 8f), wall * .4f);
                if (!free) inner[i] = new Vector2(0, Mathf.Lerp(a.y, b.y, (float)back / (back + on)));
            }
            // the middle line stays the middle line, and the loop closes
            inner[0] = inner[n] = new Vector2(0, inner[0].y);
            inner[half - 1] = inner[half] = new Vector2(0, inner[half].y);
            for (int i = 1; i < half - 1; i++) inner[n - i] = new Vector2(-inner[i].x, inner[i].y);
            float all = 0, left = 0;
            for (int i = 0; i < n; i++) { all += Twice(Vector2.zero, loop[i], loop[i + 1]); left += Twice(Vector2.zero, inner[i], inner[i + 1]); }
            return left / all > .02f ? inner : null;
        }

        // inside a loop, and at least so far from every edge of it?
        static bool Within(Vector2[] loop, Vector2 p, float far)
        {
            bool inside = false;
            for (int i = 0; i + 1 < loop.Length; i++)
            {
                Vector2 a = loop[i], b = loop[i + 1], way = b - a;
                float t = way.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
                if ((p - a - way * t).sqrMagnitude < far * far) return false;
                if (a.y > p.y != b.y > p.y && p.x < a.x + (p.y - a.y) / (b.y - a.y) * way.x) inside = !inside;
            }
            return inside;
        }

        /// <summary>Puts the skin of the inside into a part: both without ends (Section with shell). An open end shows the wall's edge, a closed one a plate.
        /// The collision shapes are pieces of the wall, so the part is open for whatever goes in there and for the air.</summary>
        public static Body Hollow(Body body, Body inner, bool openRear, bool openFront, float rearRake, float frontRake, bool coarse)
        {
            int last = body.stretches.Count - 1, end = body.stretches[last].Count - 1;
            for (int side = -1; side <= 1; side += 2)
            {
                int k = side < 0 ? 0 : last, ring = side < 0 ? 0 : end;
                Vector2[] outside = body.stretches[k][ring], within = inner.stretches[k][ring];
                float[] outsideY = body.stretchesY[k][ring], withinY = inner.stretchesY[k][ring];
                float rake = side < 0 ? rearRake : frontRake;
                if (side < 0 ? openRear : openFront) Rim(body.ends, outside, outsideY, within, withinY, rake, side);
                else
                {
                    End(body, new Profile(outside, null), outsideY, rake, side);
                    End(body, new Profile(within, null), Shorten(inner.skin, outside, within, withinY, side), rake, -side, true);
                }
            }
            Measure(body);                                      // weight goes by the outer skin alone: frames and all are in it, hollow or not
            float area = body.skinArea; Vector3 centre = body.skinCentre;
            MeshData skin = body.skin, lining = inner.skin;
            int first = skin.vertices.Count;
            for (int i = 0; i < lining.vertices.Count; i++) skin.Vertex(lining.vertices[i], -lining.normals[i], new Vector3(lining.tangents[i].x, lining.tangents[i].y, lining.tangents[i].z), Vector3.up, lining.uv[i]);
            for (int i = 0; i < lining.triangles.Count; i += 3) skin.Triangle(first + lining.triangles[i], first + lining.triangles[i + 2], first + lining.triangles[i + 1]);
            body.volume = 0; body.skinArea = 0; body.skinCentre = Vector3.zero;
            Measure(body);
            body.skinArea = area; body.skinCentre = centre;

            if (coarse)                                         // while it is being pulled: filled, which is quicker
            {
                for (int k = 0; k <= last; k++) Hulls(body.hulls, body.stretches[k], body.stretchesY[k], 1000);
                return body;
            }
            for (float hollow = Fine(body.around) * 1.5f; ; hollow *= 1.6f)
            {
                body.hulls.Clear();
                for (int k = 0; k <= last; k++) Walls(body.hulls, body.stretches[k], body.stretchesY[k], inner.stretches[k], inner.stretchesY[k], hollow, body.openStretch != null && body.openStretch[k] ? body.openColumn : null);
                if (body.hulls.Count <= MostWalls || hollow > 5) break;
            }
            if (!openRear) Lid(body.hulls, body.stretches[0], body.stretchesY[0], 0, 1, Fine(body.around));
            if (!openFront) Lid(body.hulls, body.stretches[last], body.stretchesY[last], end, end - 1, Fine(body.around));
            return body;
        }

        const float LidThickness = .02f;

        // the inside of a closed end lies this much further in: in the plane of the joint it would flicker with the end of the part attached there.
        // Every point moves straight along the part, so its outline stays as it is; less far if a tapering skin comes too near
        static float[] Shorten(MeshData lining, Vector2[] outside, Vector2[] within, float[] withinY, int side)
        {
            int count = within.Length, end = side < 0 ? 0 : lining.vertices.Count - count, next = end - side * count;
            float gap = LidThickness;
            for (int i = 0; i < count; i++)
            {
                Vector3 step = lining.vertices[next + i] - lining.vertices[end + i];
                float along = Mathf.Abs(step.y), aside = new Vector2(step.x, step.z).magnitude;
                gap = Mathf.Min(gap, along / 2);
                if (aside > 1e-5f) gap = Mathf.Min(gap, (outside[i] - within[i]).magnitude / 2 * along / aside);
            }
            var y = new float[count];
            for (int i = 0; i < count; i++)
            {
                y[i] = withinY[i] - side * gap;
                Vector3 at = lining.vertices[end + i];
                lining.vertices[end + i] = new Vector3(at.x, y[i], at.z);
            }
            return y;
        }

        const int MostWalls = 96;

        // the edge of the wall at an open end
        static void Rim(MeshData mesh, Vector2[] outside, float[] outsideY, Vector2[] within, float[] withinY, float rake, int side)
        {
            Vector3 normal = new Vector3(0, side, side * rake).normalized, down = new Vector3(0, -rake, 1).normalized;
            int first = mesh.vertices.Count, count = outside.Length;
            for (int i = 0; i < count; i++)
            {
                mesh.Vertex(new Vector3(outside[i].x, outsideY[i], outside[i].y), normal, Vector3.right, down, (outside[i] + new Vector2(.5f, .5f)) / PanelSize);
                mesh.Vertex(new Vector3(within[i].x, withinY[i], within[i].y), normal, Vector3.right, down, (within[i] + new Vector2(.5f, .5f)) / PanelSize);
            }
            for (int i = 0; i + 1 < count; i++)
            {
                int a = first + 2 * i, b = a + 1, c = a + 2, d = a + 3;
                if (side < 0) { Real(mesh, a, d, c); Real(mesh, a, b, d); } else { Real(mesh, a, c, d); Real(mesh, a, d, b); }
            }
        }

        static void Real(MeshData mesh, int a, int b, int c)    // a triangle, unless two of its corners are one
        {
            if (!mesh.vertices[a].Equals(mesh.vertices[b]) && !mesh.vertices[b].Equals(mesh.vertices[c]) && !mesh.vertices[a].Equals(mesh.vertices[c])) mesh.Triangle(a, b, c);
        }

        // the collision shapes of a stretch of wall: slices along the part, and round each as many pieces as its bends need
        static void Walls(List<MeshData> hulls, List<Vector2[]> rings, List<float[]> y, List<Vector2[]> inner, List<float[]> innerY, float hollow, bool[] open = null)
        {
            int count = rings[0].Length;
            for (int from = 0; from < rings.Count - 1;)
            {
                int to = from + 1;
                while (to < rings.Count - 1 && !Sinks(rings, y, from, to + 1, hollow) && !Sinks(inner, innerY, from, to + 1, hollow, -1)) to++;
                var slice = new List<Vector2[]>(); var sliceY = new List<float[]>();
                foreach (int r in to > from + 1 ? new[] { from, (from + to) / 2, to } : new[] { from, to })
                {
                    var both = new Vector2[2 * count]; var bothY = new float[2 * count];
                    rings[r].CopyTo(both, 0); inner[r].CopyTo(both, count); y[r].CopyTo(bothY, 0); innerY[r].CopyTo(bothY, count);
                    slice.Add(both); sliceY.Add(bothY);
                }
                for (int i = 0; i < count - 1;)
                {
                    if (open != null && open[i]) { i++; continue; }
                    List<int> piece = Wall(i, i + 1, count);
                    int j = i + 1, unused;
                    while (j < count - 1 && (open == null || !open[j]) && 2 * (j + 2 - i) * slice.Count <= 254)
                    {
                        List<int> longer = Wall(i, j + 1, count);
                        if (Depth(slice, longer, out unused) > hollow) break;
                        piece = longer; j++;
                    }
                    MeshData hull = Hull(slice, sliceY, piece, false);
                    if (Volume(hull) > 1e-6f) hulls.Add(hull);
                    i = j;
                }
                from = to;
            }
        }

        // the corners of a piece of wall: along the outside, and back along the inside, whose points follow after the outer ones
        static List<int> Wall(int from, int to, int count)
        {
            var piece = new List<int>();
            for (int i = from; i <= to; i++) piece.Add(i);
            for (int i = to; i >= from; i--) piece.Add(count + i);
            return piece;
        }

        // the collision shapes of a closed end: a plate 2 cm thick, or less if the part is shorter
        static void Lid(List<MeshData> hulls, List<Vector2[]> rings, List<float[]> y, int end, int next, float hollow)
        {
            int count = rings[end].Length;
            float reach = 0;
            for (int i = 0; i < count; i++) reach = Mathf.Max(reach, Mathf.Abs(y[next][i] - y[end][i]));
            float t = Mathf.Min(.5f, LidThickness / reach);
            var ring = new Vector2[count]; var ringY = new float[count];
            for (int i = 0; i < count; i++) { ring[i] = Vector2.Lerp(rings[end][i], rings[next][i], t); ringY[i] = Mathf.Lerp(y[end][i], y[next][i], t); }
            if (end == 0) Hulls(hulls, new List<Vector2[]> { rings[end], ring }, new List<float[]> { y[end], ringY }, hollow);
            else Hulls(hulls, new List<Vector2[]> { ring, rings[end] }, new List<float[]> { ringY, y[end] }, hollow);
        }

        const int MostPieces = 8, MostHulls = 64;               // for one slice, and for the whole part

        // how far the bottom of the deepest hollow is from the line over it, on any of the rings, and which point that is
        static float Depth(List<Vector2[]> rings, List<int> piece, out int bottom)
        {
            float most = 0;
            bottom = 0;
            int n = piece.Count;
            foreach (Vector2[] ring in rings)
            {
                // from a corner that is surely on the outside: the lowest x. Then round the outline, dropping what lies inside
                int start = 0;
                for (int i = 1; i < n; i++) if (ring[piece[i]].x < ring[piece[start]].x || ring[piece[i]].x == ring[piece[start]].x && ring[piece[i]].y < ring[piece[start]].y) start = i;
                var order = new int[n];
                for (int i = 0; i < n; i++) order[i] = i;
                System.Array.Sort(order, (a, b) => { int c = ring[piece[a]].x.CompareTo(ring[piece[b]].x); return c != 0 ? c : ring[piece[a]].y.CompareTo(ring[piece[b]].y); });
                var outside = new bool[n];
                for (int side = 1; side >= -1; side -= 2)
                {
                    var chain = new List<int>();
                    foreach (int k in order)
                    {
                        while (chain.Count > 1 && Twice(ring[piece[chain[chain.Count - 2]]], ring[piece[chain[chain.Count - 1]]], ring[piece[k]]) * side <= 0) chain.RemoveAt(chain.Count - 1);
                        chain.Add(k);
                    }
                    foreach (int k in chain) outside[k] = true;
                }
                for (int i = 0; i < n;)
                {
                    int next = i + 1;
                    while (next < n && !outside[(start + next) % n]) next++;
                    Vector2 a = ring[piece[(start + i) % n]], b = ring[piece[(start + next) % n]], way = b - a;
                    for (int k = i + 1; k < next; k++)
                    {
                        Vector2 p = ring[piece[(start + k) % n]];
                        float t = way.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude), d = (p - a - way * t).magnitude;
                        if (d > most) { most = d; bottom = (start + k) % n; }
                    }
                    i = next;
                }
            }
            return most;
        }

        // does the straight line between two corners of a piece run inside it on every ring?
        static bool Inside(List<Vector2[]> rings, List<int> piece, int from, int to)
        {
            int n = piece.Count;
            foreach (Vector2[] ring in rings)
            {
                Vector2 a = ring[piece[from]], b = ring[piece[to]];
                float all = 0, part = Twice(Vector2.zero, b, a);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = ring[piece[i]], q = ring[piece[(i + 1) % n]];
                    float area = Twice(Vector2.zero, p, q);
                    all += area;
                    if (i >= from && i < to) part += area;
                    if (i == from || i == to || (i + 1) % n == from || (i + 1) % n == to) continue;
                    if (Twice(a, b, p) * Twice(a, b, q) < 0 && Twice(p, q, a) * Twice(p, q, b) < 0) return false;
                }
                if (part * all < 0 || Mathf.Abs(part) > Mathf.Abs(all)) return false;           // the line runs outside, over a hollow
            }
            return true;
        }

        // a closed shape through some of the points of a few rings, with a plate at each end
        static MeshData Hull(List<Vector2[]> rings, List<float[]> y, List<int> some, bool whole)
        {
            var hull = new MeshData();
            int n = some.Count;
            for (int r = 0; r < rings.Count; r++)
                foreach (int i in some) hull.vertices.Add(new Vector3(rings[r][i].x, y[r][i], rings[r][i].y));
            for (int r = 0; r < rings.Count - 1; r++)
                for (int i = 0; i < n; i++)
                {
                    int a = r * n + i, b = r * n + (i + 1) % n, c = a + n, d = b + n;
                    // a cut between two pieces runs back in one of them: both must fold it along the same line
                    if (!whole && some[(i + 1) % n] < some[i]) { hull.Triangle(a, b, c); hull.Triangle(b, d, c); continue; }
                    hull.Triangle(a, b, d);
                    hull.Triangle(a, d, c);
                }
            var rearPlate = new List<Vector2>(); var frontPlate = new List<Vector2>();
            foreach (int i in some) { rearPlate.Add(rings[0][i]); frontPlate.Add(rings[rings.Count - 1][i]); }
            int last = (rings.Count - 1) * n;
            float turns = whole ? 0 : -1;                       // a piece can be flat at one end, which doesn't tell which way round it goes
            foreach (int[] t in Plate(rearPlate, turns)) hull.Triangle(t[0], t[2], t[1]);
            foreach (int[] t in Plate(frontPlate, turns)) hull.Triangle(last + t[0], last + t[1], last + t[2]);
            return hull;
        }

        // a flat plate; the picture lies flat on it at its real size, a panel line half a metre either side of the middle
        // side: the way it looks, 1 forward; lining: it is the inside of a hollow part's end
        static void End(Body body, Profile profile, float[] y, float rake, int side, bool lining = false)
        {
            MeshData mesh = body.ends;
            List<int> once = Once(profile.points);
            int first = mesh.vertices.Count;
            Vector3 normal = new Vector3(0, side, side * rake).normalized;
            var outline = new List<Vector2>();
            foreach (int i in once)
            {
                Vector2 p = profile.points[i];
                outline.Add(p);
                mesh.Vertex(new Vector3(p.x, y[i], p.y), normal, Vector3.right, new Vector3(0, -rake, 1).normalized, (p + new Vector2(.5f, .5f)) / PanelSize);
            }
            int from = mesh.triangles.Count;
            foreach (int[] t in Plate(outline))
                if (side > 0) mesh.Triangle(first + t[0], first + t[1], first + t[2]); else mesh.Triangle(first + t[0], first + t[2], first + t[1]);
            body.caps.Add(new Cap { side = side, lining = lining, outline = outline, first = first, from = from, count = mesh.triangles.Count - from });
        }

        /// <summary>A plate at an end, and where it is in the mesh, so that fittings can cut holes into it.</summary>
        internal class Cap { public int side; public bool lining; public List<Vector2> outline; public int first, from, count; }

        public static float Twice(Vector2 a, Vector2 b, Vector2 c) { return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x); }      // twice the area of a triangle, with its sign

        /// <summary>Cuts an outline, which may have hollows, into triangles by cutting off one corner after another. The triangles turn the way the
        /// front plate needs. Every edge of the outline is the edge of one triangle, flat ones included, so the plate meets the skin without gaps.
        /// turns: which way round it runs, by its sign, if that is known better than the outline itself tells.</summary>
        public static List<int[]> Plate(List<Vector2> outline, float turns = 0)
        {
            var left = new List<int>();
            for (int i = 0; i < outline.Count; i++) left.Add(i);
            bool known = turns != 0;
            for (int i = 0; i < outline.Count && !known; i++) turns += Twice(Vector2.zero, outline[i], outline[(i + 1) % outline.Count]);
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
            body.inside = body.volume;
        }
    }

    /// <summary>One outline of a part and where it stands: at = share of the length from the rear (0) to the front (1).</summary>
    public class Station
    {
        public float at, width, height;
        public float rake;                                      // degrees the outline leans: its top forward (+) or back (-), 0 = upright
        public float side, up;                                  // metres its middle stands from the part's axis: towards +x, and towards the top
        public Outline outline;

        public Vector2 Offset { get { return new Vector2(side, -up); } }        // as x and z in the part

        public Station Clone() { return new Station { at = at, width = width, height = height, rake = rake, side = side, up = up, outline = outline.Clone() }; }

        public const float Most = 7.5f;                         // metres a corner may be from the middle, each way

        /// <summary>How far the outline goes from its middle: up (which = -1) or down (1), in metres. At least half the height.</summary>
        public float Reach(int which) { float far = 1; foreach (Vector2 p in outline.points) far = Mathf.Max(far, p.y * which); return far * height / 2; }
        public float Tall { get { return Mathf.Max(Reach(-1), Reach(1)); } }
        /// <summary>The same sideways.</summary>
        public float Wide { get { float far = 1; foreach (Vector2 p in outline.points) far = Mathf.Max(far, p.x); return far * width / 2; } }

        /// <summary>A corner in metres from the middle, x out and y towards the belly.</summary>
        public Vector2 Corner(int index) { return new Vector2(outline.points[index].x * width / 2, outline.points[index].y * height / 2); }

        /// <summary>The same with some corners of the outline at other places, in metres from the middle (x out, y towards the belly). Everything else
        /// stays, the width and height too: a corner may go beyond them.</summary>
        public Station WithCorners(IList<int> which, IList<Vector2> to)
        {
            Station s = Clone();
            for (int i = 0; i < which.Count; i++)
            {
                bool middle = which[i] == 0 || which[i] == outline.points.Count - 1;
                s.outline.points[which[i]] = new Vector2(middle ? 0 : Mathf.Clamp(to[i].x, 0, Most) * 2 / width, Mathf.Clamp(to[i].y, -Most, Most) * 2 / height);
            }
            return s;
        }

        /// <summary>Width and height within bounds, and so small that no corner is too far out.</summary>
        public void LimitSize()
        {
            width = Mathf.Clamp(width, .05f, 2 * Most); height = Mathf.Clamp(height, .05f, 2 * Most);
            if (Wide > Most) width *= Most / Wide;
            if (Tall > Most) height *= Most / Tall;
        }

        /// <summary>As text for the craft file: where, width, height, outline, with colons between; then rake if it leans, and rake, side and up if it is offset.</summary>
        public override string ToString()
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            return at.ToString("0.####", culture) + ":" + width.ToString("0.####", culture) + ":" + height.ToString("0.####", culture) + ":" + outline + (Mathf.Abs(rake) < .005f && side == 0 && up == 0 ? "" : ":" + rake.ToString("0.##", culture))
                + (side == 0 && up == 0 ? "" : ":" + side.ToString("0.####", culture) + ":" + up.ToString("0.####", culture));
        }

        /// <summary>Null if the text is no station.</summary>
        public static Station Parse(string text)
        {
            string[] f = (text ?? "").Split(':');
            var style = System.Globalization.NumberStyles.Float; var culture = System.Globalization.CultureInfo.InvariantCulture;
            var s = new Station();
            if (f.Length < 4 || f.Length == 6 || f.Length > 7 || f.Length > 4 && !float.TryParse(f[4], style, culture, out s.rake)
                || f.Length == 7 && (!float.TryParse(f[5], style, culture, out s.side) || !float.TryParse(f[6], style, culture, out s.up)) || !float.TryParse(f[0], style, culture, out s.at) || !float.TryParse(f[1], style, culture, out s.width) || !float.TryParse(f[2], style, culture, out s.height)) return null;
            s.outline = Outline.Parse(f[3]);
            return s.outline == null || float.IsNaN(s.at + s.width + s.height + s.rake + s.side + s.up) || s.width <= 0 || s.height <= 0 ? null : s;
        }
    }

    /// <summary>The sizes and outlines of a fuselage section, and where things attached to it belong.</summary>
    public struct SectionSize
    {
        public float length;
        public bool smooth;                                     // a curve through the outlines instead of straight from one to the next
        public float wall;                                      // metres; 0 = not hollow
        public bool openRear, openFront;                        // a hollow part's ends: open, or closed by a plate
        public bool joinedRear, joinedFront;                    // another part is attached there: no windows or turret spots on that end
        public Bay bay;                                         // the opening with doors in a hollow part, or null
        public List<Fitting> fittings;                          // windows, blisters and turret spots, or null. Not on a bay
        public List<Station> stations;                          // from the rear end (at 0) to the front end (at 1), any cuts between

        public Station Rear { get { return stations[0]; } }
        public Station Front { get { return stations[stations.Count - 1]; } }

        public static SectionSize Simple(float length, Station rear, Station front)
        {
            rear.at = 0; front.at = 1;
            return new SectionSize { length = length, stations = new List<Station> { rear, front } };
        }

        /// <summary>coarse: collision shapes that ignore hollows, which is much quicker, for while a handle is being pulled.</summary>
        public Body Build(bool coarse = false)
        {
            int n = stations.Count;
            var outlines = new Outline[n]; var widths = new float[n]; var heights = new float[n]; var at = new float[n];
            var rake = new float[n]; var offset = new Vector2[n]; bool isOffset = false;
            for (int i = 0; i < n; i++)
            {
                outlines[i] = stations[i].outline; widths[i] = stations[i].width; heights[i] = stations[i].height; at[i] = stations[i].at;
                rake[i] = Mathf.Tan(stations[i].rake * Mathf.Deg2Rad);
                offset[i] = stations[i].Offset; isOffset |= offset[i] != Vector2.zero;
            }
            Profile[] profiles = Outline.Matched(outlines, widths, heights);
            if (wall <= 0) return ShapeBuilder.Furnished(ShapeBuilder.Section(length, at, profiles, smooth, rake, isOffset ? offset : null, coarse), null, fittings, length, null, joinedRear, joinedFront);
            Body outer = ShapeBuilder.Section(length, at, profiles, smooth, rake, isOffset ? offset : null, coarse, true);
            Body inner = ShapeBuilder.Section(length, at, ShapeBuilder.Inset(profiles, wall), smooth, rake, isOffset ? offset : null, coarse, true);
            if (bay != null && bay.atEnd)
            {
                ShapeBuilder.Hollow(outer, inner, true, openFront, rake[0], rake[n - 1], coarse);
                ShapeBuilder.EndDoors(outer, inner, bay, wall, rake[0], length);
                return outer;
            }
            if (bay != null) ShapeBuilder.Open(outer, inner, bay, length);
            if (bay != null) return ShapeBuilder.Hollow(outer, inner, openRear, openFront, rake[0], rake[n - 1], coarse);
            bool rearOpen = openRear, frontOpen = openFront;    // a struct's fields can't go into the function below
            return ShapeBuilder.Furnished(outer, inner, fittings, length, () => ShapeBuilder.Hollow(outer, inner, rearOpen, frontOpen, rake[0], rake[n - 1], coarse), joinedRear, joinedFront);
        }

        public const float MaxRake = 75, Apart = .02f;

        /// <summary>Makes the rakes fit: two outlines next to each other may lean towards each other only so far that they stay Apart (metres)
        /// at their nearest; if not, both give way in proportion.</summary>
        public void LimitRake()
        {
            foreach (Station s in stations) s.rake = float.IsNaN(s.rake) ? 0 : Mathf.Clamp(s.rake, -MaxRake, MaxRake);
            for (int i = 0; i + 1 < stations.Count; i++)
            {
                Station a = stations[i], b = stations[i + 1];
                float room = Mathf.Max(0, (b.at - a.at) * length - Apart);
                float la = Mathf.Tan(a.rake * Mathf.Deg2Rad), lb = Mathf.Tan(b.rake * Mathf.Deg2Rad), down = a.up - b.up;
                // how far each reaches towards the other: at its own top or belly, and, if the other one is offset the way it leans, that much further
                float ra = a.Tall + (la * down < 0 ? Mathf.Abs(down) : 0), rb = b.Tall + (lb * down < 0 ? Mathf.Abs(down) : 0);
                float ta = Mathf.Abs(la) * ra, tb = Mathf.Abs(lb) * rb;
                if (ta + tb <= room) continue;
                a.rake = Mathf.Sign(a.rake) * Mathf.Atan(ta * room / (ta + tb) / ra) * Mathf.Rad2Deg;
                b.rake = Mathf.Sign(b.rake) * Mathf.Atan(tb * room / (ta + tb) / rb) * Mathf.Rad2Deg;
            }
        }

        /// <summary>The middle of the belly halfway along: where the part's own surface attachment sits.</summary>
        public Vector3 Belly
        {
            get
            {
                Station a = stations[0], b = a;
                for (int i = 1; i < stations.Count && b.at < .5f; i++) { a = b; b = stations[i]; }
                Vector2 middle = CentreAt(.5f);
                float t = Mathf.Clamp01((.5f - a.at) / Mathf.Max(1e-6f, b.at - a.at));
                return new Vector3(middle.x, 0, middle.y + Mathf.Lerp(a.outline.points[a.outline.points.Count - 1].y * a.height, b.outline.points[b.outline.points.Count - 1].y * b.height, t) / 2);
            }
        }

        /// <summary>The middle of the part's slice at a share of the length.</summary>
        public Vector3 Middle(float t) { Vector2 m = CentreAt(t); return new Vector3(m.x, (t - .5f) * length, m.y); }

        /// <summary>Metres from anywhere inside to anywhere else inside, at most.</summary>
        public float Reach
        {
            get
            {
                float wide = 0;
                foreach (Station s in stations) wide = Mathf.Max(wide, 2 * Mathf.Max(s.Wide, s.Tall) + s.Offset.magnitude);
                return Mathf.Sqrt(length * length + wide * wide);
            }
        }

        /// <summary>Width (x) and height (y) at a share of the length, straight between the outlines.</summary>
        public Vector2 SizeAt(float t)
        {
            for (int i = 1; i < stations.Count; i++)
                if (t <= stations[i].at || i == stations.Count - 1)
                {
                    Station a = stations[i - 1], b = stations[i];
                    float s = Mathf.Clamp01((t - a.at) / Mathf.Max(1e-6f, b.at - a.at));
                    return new Vector2(Mathf.Lerp(a.width, b.width, s), Mathf.Lerp(a.height, b.height, s));
                }
            return new Vector2(Rear.width, Rear.height);
        }

        // the middle of the part's slice at a share of the length, straight between the outlines
        Vector2 CentreAt(float t)
        {
            for (int i = 1; i < stations.Count; i++)
                if (t <= stations[i].at || i == stations.Count - 1)
                    return Vector2.Lerp(stations[i - 1].Offset, stations[i].Offset, Mathf.Clamp01((t - stations[i - 1].at) / Mathf.Max(1e-6f, stations[i].at - stations[i - 1].at)));
            return Vector2.zero;
        }

        // how far forward the part leans at a share of the length, in metres per metre up, straight between the outlines
        float LeanAt(float t)
        {
            for (int i = 1; i < stations.Count; i++)
                if (t <= stations[i].at || i == stations.Count - 1)
                {
                    Station a = stations[i - 1], b = stations[i];
                    return Mathf.Lerp(Mathf.Tan(a.rake * Mathf.Deg2Rad), Mathf.Tan(b.rake * Mathf.Deg2Rad), Mathf.Clamp01((t - a.at) / Mathf.Max(1e-6f, b.at - a.at)));
                }
            return 0;
        }

        // the share of the length whose (leaning) slice a point lies in
        float ShareAt(Vector3 point)
        {
            float low = 0, high = 1;
            for (int i = 0; i < 24; i++)
            {
                float t = (low + high) / 2;
                if ((t - .5f) * length - LeanAt(t) * (point.z - CentreAt(t).y) < point.y) low = t; else high = t;
            }
            return (low + high) / 2;
        }

        /// <summary>Where a point on this section goes when the section becomes the other one: same share of the length, same side.</summary>
        public Vector3 Move(Vector3 point, SectionSize to)
        {
            float t = ShareAt(point);
            Vector2 was = SizeAt(t), now = to.SizeAt(t), from = CentreAt(t), centre = to.CentreAt(t);
            float up = point.z - from.y, z = up * now.y / was.y, beyond = point.y - ((t - .5f) * length - LeanAt(t) * up);       // beyond: off either end
            return new Vector3(centre.x + (point.x - from.x) * now.x / was.x, (t - .5f) * to.length - to.LeanAt(t) * z + beyond, centre.y + z);
        }
    }
}
