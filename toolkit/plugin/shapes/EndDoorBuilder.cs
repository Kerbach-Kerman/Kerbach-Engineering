// The doors that close the rear end of a cargo hold (C-130, C-47 gliders and the like): plain mathematics like BayBuilder.cs.
// They lie in the plane of the end, whatever its rake, inside the edge of the wall, and every one is the same thing: a piece of the end's outline between
// straight cuts, hinged on one side. Coordinates in that plane: x sideways as in the part, y down along the plane, in metres.
// Why a door can't rub on its way: seen square to the plane its inside is nowhere larger than its outside, and its hinge is on the outside.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>The kinds of door for an end, in Bay.kind when Bay.atEnd is set.</summary>
    public static class EndKind { public const int Ramp = 0, Pair = 1, RampAndTop = 2, HingeRight = 3, HingeLeft = 4, Top = 5, Count = 6; }

    public static partial class ShapeBuilder
    {
        // a corner of a door: on its outside, on its inside, and where the hollow between its frames begins
        struct Corner { public Vector2 outside, inside, pocket; }

        class EndPlane
        {
            public float x, y, z, rake, stretch;                // goes through (y, z); x: how far the end stands to the side
            public Vector2[] skin; public float wall;           // the end's outline as seen along the part, and the wall's thickness there
            public Vector3 normal, down;                        // outwards; and its own way down
            public Vector3 At(Vector2 p, float deep) { float down = p.y / stretch; return new Vector3(p.x + x, y - rake * (down - z), down) - normal * deep; }

            /// <summary>An outline so far within the lining, or null. All are made from the skin's: moving one inwards again and again would wear it out.</summary>
            public Vector2[] Within(float by)
            {
                Vector2[] loop = Inset(skin, wall + by);
                if (loop == null) return null;
                Untangle(loop);
                for (int i = 0; i < loop.Length; i++) loop[i].y *= stretch;
                return loop;
            }
        }

        /// <summary>Makes the doors of the rear end, and the plate above them if they don't reach the top. body and inner as Hollow takes them.</summary>
        internal static void EndDoors(Body body, Body inner, Bay bay, float wall, float rake, float length)
        {
            Vector2[] ring = inner.stretches[0][0]; float[] ringY = inner.stretchesY[0][0];
            var plane = new EndPlane { y = ringY[0], z = ring[0].y, rake = rake, stretch = Mathf.Sqrt(1 + rake * rake), normal = new Vector3(0, -1, -rake).normalized, down = new Vector3(0, -rake, 1).normalized };
            plane.x = ring[0].x;
            plane.skin = System.Array.ConvertAll(body.stretches[0][0], p => new Vector2(p.x - plane.x, p.y));
            for (plane.wall = wall; plane.wall > 1e-4f && Inset(plane.skin, plane.wall) == null;) plane.wall *= .75f;        // as for the lining itself
            float top = float.MaxValue, bottom = float.MinValue, wide = 0;
            foreach (Vector2 p in ring) { top = Mathf.Min(top, p.y * plane.stretch); bottom = Mathf.Max(bottom, p.y * plane.stretch); wide = Mathf.Max(wide, 2 * Mathf.Abs(p.x - plane.x)); }
            float high = bottom - top;
            float thick = Mathf.Min(Mathf.Clamp(bay.thick, .003f, .12f), Mathf.Min(Mathf.Min(wide, high) * .12f, length * .25f));
            float narrows = Narrows(inner, plane, thick);
            float open = Mathf.Clamp(bay.width, .2f, 1), cut = bottom - high * open;            // the doors are below this line
            bool whole = open > .995f;
            float half = Gap / 2;
            var all = new List<Vector3>();                                                      // a cut: what is on the side of (x, y) no further than z
            if (!whole) all.Add(new Vector3(0, -1, -cut - Gap));
            int kind = Mathf.Clamp(bay.kind, 0, EndKind.Count - 1);
            var down = new Vector2(0, 1); var right = new Vector2(1, 0);
            if (kind == EndKind.Pair)
            {
                body.doors.Add(EndDoor(plane, Gap, thick, narrows, With(all, new Vector3(-1, 0, -half)), right));
                body.doors.Add(EndDoor(plane, Gap, thick, narrows, With(all, new Vector3(1, 0, -half)), -right));
            }
            else if (kind == EndKind.RampAndTop)
            {
                float split = Mathf.Lerp(bottom, whole ? top : cut, Mathf.Clamp(bay.split, .2f, .8f));
                body.doors.Add(EndDoor(plane, Gap, thick, narrows, With(all, new Vector3(0, -1, -split - half)), down));
                Door upper = EndDoor(plane, Gap, thick, narrows, With(all, new Vector3(0, 1, split - half)), -down);
                upper.second = true;
                body.doors.Add(upper);
            }
            else body.doors.Add(EndDoor(plane, Gap, thick, narrows, all, kind == EndKind.Ramp ? down : kind == EndKind.HingeRight ? right : kind == EndKind.HingeLeft ? -right : -down));
            body.doors.RemoveAll(d => d == null);
            if (whole) return;
            Door plate = EndDoor(plane, 0, thick, narrows, new List<Vector3> { new Vector3(0, 1, cut) }, -down);
            if (plate == null) return;
            Append(body.ends, plate.mesh);
            body.hulls.AddRange(plate.hulls);
        }

        static List<Vector3> With(List<Vector3> cuts, Vector3 one) { return new List<Vector3>(cuts) { one }; }

        static void Append(MeshData to, MeshData more)
        {
            int first = to.vertices.Count;
            to.vertices.AddRange(more.vertices); to.normals.AddRange(more.normals); to.tangents.AddRange(more.tangents); to.uv.AddRange(more.uv);
            foreach (int i in more.triangles) to.triangles.Add(first + i);
        }

        // how much smaller than at the end, seen square to its plane, the lining is a door's thickness further in: with a rake, or where the part widens to the rear
        static float Narrows(Body inner, EndPlane plane, float thick)
        {
            List<Vector2[]> rings = inner.stretches[0]; List<float[]> y = inner.stretchesY[0];
            int n = rings[0].Length; float most = 0;
            for (int i = 0; i + 1 < n; i++)
            {
                Vector2 a = rings[0][i], b = rings[0][i + 1], next = rings[1][i];
                var edge = new Vector2(b.x - a.x, (b.y - a.y) * plane.stretch);
                if (edge.magnitude < 1e-5f) continue;
                Vector3 step = new Vector3(next.x - a.x, y[1][i] - y[0][i], next.y - a.y);
                float deep = -Vector3.Dot(step, plane.normal);
                if (deep < 1e-5f) continue;
                var aside = new Vector2(step.x, Vector3.Dot(step, plane.down)) / deep;
                most = Mathf.Max(most, Vector2.Dot(aside, new Vector2(edge.y, -edge.x) / edge.magnitude));          // inwards, as in Inset
            }
            return most * thick;
        }

        // null if there is nothing left of it. hinge: which way its hinge is
        static Door EndDoor(EndPlane plane, float gap, float thick, float narrows, List<Vector3> cuts, Vector2 hinge)
        {
            Vector2[] outside = plane.Within(gap) ?? plane.Within(0);
            if (outside == null) return null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                // too narrow for its frame, or for so much slant: thinner, and at last a plain board
                float slant = (.006f + narrows) * Mathf.Pow(.5f, attempt), deep = thick * Mathf.Pow(.5f, attempt), post = Post * Mathf.Pow(.6f, attempt);
                Vector2[] inside = plane.Within(gap + slant), pocket = plane.Within(gap + slant + post);
                if (attempt == 5) { inside = pocket = outside; slant = 0; }
                if (inside == null || pocket == null) continue;
                List<Corner> corners = Corners(outside, inside, pocket, cuts, slant, attempt == 5 ? 0 : post);
                if (corners == null) continue;
                if (corners.Count < 3) return null;
                float area = Area(corners.ConvertAll(c => c.outside));
                if (Mathf.Abs(area) < 1e-5f) return null;
                if (attempt < 5 && !(Fits(corners.ConvertAll(c => c.outside), corners.ConvertAll(c => c.inside)) && Fits(corners.ConvertAll(c => c.inside), corners.ConvertAll(c => c.pocket)))) continue;
                return EndDoor(plane, corners, deep, post, hinge, attempt == 5);
            }
            return null;
        }

        // the piece of the outline between the cuts. The three outlines keep their corners in step
        static List<Corner> Corners(Vector2[] outside, Vector2[] inside, Vector2[] pocket, List<Vector3> cuts, float slant, float post)
        {
            var list = new List<Corner>();
            for (int i = 0; i + 1 < outside.Length; i++) list.Add(new Corner { outside = outside[i], inside = inside[i], pocket = pocket[i] });
            foreach (Vector3 cut in cuts)
            {
                var way = new Vector2(cut.x, cut.y); var next = new List<Corner>();
                for (int i = 0; i < list.Count; i++)
                {
                    Corner a = list[i], b = list[(i + 1) % list.Count];
                    float da = Vector2.Dot(way, a.outside) - cut.z, db = Vector2.Dot(way, b.outside) - cut.z;
                    if (da <= 0) next.Add(a);
                    if (da < 0 != db < 0 && da != 0 && db != 0)
                    {
                        float t = da / (da - db);
                        next.Add(new Corner { outside = Vector2.Lerp(a.outside, b.outside, t), inside = Vector2.Lerp(a.inside, b.inside, t), pocket = Vector2.Lerp(a.pocket, b.pocket, t) });
                    }
                }
                if (next.Count < 3) return next;
                Vector2[] within = Cut(next, next.ConvertAll(c => c.inside), way, cut.z, cut.z - slant), hollow = Cut(next, next.ConvertAll(c => c.pocket), way, cut.z, cut.z - slant - post);
                if (within == null || hollow == null) return null;
                for (int i = 0; i < next.Count; i++)
                    next[i] = new Corner { outside = Vector2.Dot(way, next[i].outside) > cut.z - 1e-5f ? OnLine(next[i].outside, way, cut.z) : next[i].outside, inside = within[i], pocket = hollow[i] };
                list = next;
            }
            return list;
        }

        // the ways are along x or y, so this lies exactly on the line
        static Vector2 OnLine(Vector2 p, Vector2 way, float line) { return way.x != 0 ? new Vector2(line * way.x, p.y) : new Vector2(p.x, line * way.y); }

        // one of the inner outlines, cut at a line of its own: the corners beyond it gather where the outline crosses it, going out and coming back
        static Vector2[] Cut(List<Corner> corners, List<Vector2> loop, Vector2 way, float outer, float line)
        {
            int n = loop.Count, start = 0;
            System.Func<int, float> past = i => Vector2.Dot(way, loop[i % n]) - line;
            while (start < n && past(start) > 0) start++;
            if (start == n) return null;
            var result = loop.ToArray();
            for (int k = 0; k < n; k++)
            {
                int i = start + k;
                if (past(i) <= 0) continue;
                int j = i;
                while (past(j + 1) > 0) j++;                    // i to j are beyond it
                Vector2 out_ = OnLine(Vector2.Lerp(loop[(i - 1) % n], loop[i % n], past(i - 1) / (past(i - 1) - past(i))), way, line);
                Vector2 back = OnLine(Vector2.Lerp(loop[(j + 1) % n], loop[j % n], past(j + 1) / (past(j + 1) - past(j))), way, line);
                int half = (i + j) / 2;                         // up to this one they go to the first place: where the outside runs along its cut, if it does
                for (int m = i; m < j; m++) if (Vector2.Dot(way, corners[m % n].outside) > outer - 1e-5f && Vector2.Dot(way, corners[(m + 1) % n].outside) > outer - 1e-5f) { half = m; break; }
                for (int m = i; m <= j; m++) result[m % n] = m <= half ? out_ : back;
                k += j - i;
            }
            return result;
        }

        // at a tight bend an outline moved inwards may make a small knot: its corners gather where it crosses itself
        static void Untangle(Vector2[] loop)
        {
            int n = loop.Length - 1;                            // the last is the first again
            for (int i = 0; i < n; i++)
                for (int j = i + n / 2; j >= i + 2; j--)
                {
                    Vector2 p = loop[i], q = loop[(i + 1) % n], r = loop[j % n], s = loop[(j + 1) % n];
                    float a = Twice(p, q, r), b = Twice(p, q, s), c = Twice(r, s, p), d = Twice(r, s, q);
                    if (!(a < 0 && b > 0 || a > 0 && b < 0) || !(c < 0 && d > 0 || c > 0 && d < 0)) continue;
                    Vector2 cross = Vector2.Lerp(r, s, a / (a - b));
                    for (int k = i + 1; k <= j; k++) loop[k % n] = cross;
                    break;
                }
            loop[n] = loop[0];
        }

        static float Area(List<Vector2> loop)
        {
            float twice = 0;
            for (int i = 0; i < loop.Count; i++) twice += Twice(Vector2.zero, loop[i], loop[(i + 1) % loop.Count]);
            return twice / 2;
        }

        // does the smaller outline run the same way round, inside the other, without crossing itself?
        static bool Fits(List<Vector2> large, List<Vector2> small)
        {
            float a = Area(large), b = Area(small);
            if (a * b <= 0 || Mathf.Abs(b) < .15f * Mathf.Abs(a)) return false;
            var loop = new List<Vector2>(large) { large[0] }.ToArray();
            foreach (Vector2 p in small) if (!Within(loop, p, 0)) return false;
            int n = small.Count;
            for (int i = 0; i < n; i++)
                for (int j = i + 2; j < n; j++)
                {
                    if (i == 0 && j == n - 1) continue;
                    Vector2 p = small[i], q = small[i + 1], r = small[j], s = small[(j + 1) % n];
                    if ((q - p).sqrMagnitude < 1e-5f || (s - r).sqrMagnitude < 1e-5f) continue;          // too small to see
                    if (Twice(p, q, r) * Twice(p, q, s) < -1e-12f && Twice(r, s, p) * Twice(r, s, q) < -1e-12f) return false;
                }
            return true;
        }

        static Door EndDoor(EndPlane plane, List<Corner> corners, float deep, float post, Vector2 hinge, bool plain)
        {
            var door = new Door(); MeshData mesh = door.mesh;
            int n = corners.Count;
            float way = Area(corners.ConvertAll(c => c.outside)), floor = deep * .35f;
            door.area = Mathf.Abs(way);
            Face(mesh, plane, corners.ConvertAll(c => c.outside), 0, true, way);
            var a = new Vector3[n]; var b = new Vector3[n]; var c1 = new Vector3[n]; var d = new Vector3[n];
            for (int i = 0; i < n; i++) { a[i] = plane.At(corners[i].outside, 0); b[i] = plane.At(corners[i].inside, deep); c1[i] = plane.At(corners[i].pocket, deep); d[i] = plane.At(corners[i].pocket, floor); }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Board(mesh, a, b, i, j, way);
                if (plain) continue;
                Board(mesh, b, c1, i, j, way);
                Board(mesh, c1, d, i, j, way);
            }
            Face(mesh, plane, corners.ConvertAll(c => plain ? c.inside : c.pocket), plain ? deep : floor, false, way);
            if (!plain)
            {
                // ribs both ways: those from the hinge outwards are higher, the others run under them
                List<Vector2> pocket = corners.ConvertAll(c => c.pocket);
                bool upright = hinge.y != 0;
                Ribs(mesh, plane, pocket, upright, deep * .94f, floor * .8f, post, RibApart);
                Ribs(mesh, plane, pocket, !upright, deep * .78f, floor * .8f, post, RibApart * 1.3f);
            }

            // the collision shape: KSP closes it over hollows in any case
            List<Vector2> string_ = Outline.Hull(corners.ConvertAll(c => c.inside));
            while (string_.Count > 40)
            {
                int least = 0; float small = float.MaxValue;
                for (int i = 0; i < string_.Count; i++)
                {
                    float t = Mathf.Abs(Twice(string_[(i + string_.Count - 1) % string_.Count], string_[i], string_[(i + 1) % string_.Count]));
                    if (t < small) { small = t; least = i; }
                }
                string_.RemoveAt(least);
            }
            door.hulls.Add(Slab(plane, string_, 0, deep));

            // the hinge: along the outermost line of that side, on the outside
            float far = float.MinValue;
            foreach (Corner c in corners) far = Mathf.Max(far, Vector2.Dot(hinge, c.outside));
            door.pivot = plane.At(hinge * far, 0);
            var line = new Vector2(-hinge.y, hinge.x);
            door.axis = (Vector3.right * line.x + plane.down * line.y).normalized;
            Vector3 inwards = -(Vector3.right * hinge.x + plane.down * hinge.y);
            if (Vector3.Dot(Vector3.Cross(door.axis, inwards), plane.normal) < 0) door.axis = -door.axis;
            return door;
        }

        // a flat face that follows an outline, seen from outside or from the hold
        static void Face(MeshData mesh, EndPlane plane, List<Vector2> all, float deep, bool out_, float way)
        {
            var outline = new List<Vector2>();
            foreach (Vector2 p in all) if (outline.Count == 0 || !p.Equals(outline[outline.Count - 1])) outline.Add(p);
            while (outline.Count > 1 && outline[0].Equals(outline[outline.Count - 1])) outline.RemoveAt(outline.Count - 1);
            int first = mesh.vertices.Count;
            Vector3 normal = out_ ? plane.normal : -plane.normal;
            foreach (Vector2 p in outline) mesh.Vertex(plane.At(p, deep), normal, Vector3.right, plane.down, (p + new Vector2(.5f, .5f)) / PanelSize);
            foreach (int[] t in Plate(outline, way))            // these turn as a front needs them, and out here is the rear
                if (out_) mesh.Triangle(first + t[0], first + t[2], first + t[1]); else mesh.Triangle(first + t[0], first + t[1], first + t[2]);
        }

        // the strip between two outlines, the first one further out or nearer the outside, for corners i and j
        static void Board(MeshData mesh, Vector3[] one, Vector3[] two, int i, int j, float way)
        {
            if (way < 0) Strip(mesh, one[i], one[j], two[j], two[i]); else Strip(mesh, one[j], one[i], two[i], two[j]);
        }

        // like Flat, but never leaves one out, however small: its neighbours count on it
        static void Strip(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = (Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a)) * 1e4f;
            n = n.magnitude < 1e-7f ? Vector3.up : n / n.magnitude;
            Vector3 way = (b - a).sqrMagnitude > 1e-10f ? b - a : c - d;
            if (Vector3.Cross(n, way).sqrMagnitude < 1e-12f) way = Mathf.Abs(n.x) < .7f ? Vector3.right : Vector3.up;
            int first = mesh.vertices.Count;
            float along = (b - a).magnitude, high = (d - a).magnitude; Vector3 up = Vector3.Cross(n, way);
            mesh.Vertex(a, n, way, up, new Vector2(.3f, .3f)); mesh.Vertex(b, n, way, up, new Vector2(.3f + along, .3f));
            mesh.Vertex(c, n, way, up, new Vector2(.3f + along, .3f + high)); mesh.Vertex(d, n, way, up, new Vector2(.3f, .3f + high));
            Real(mesh, first, first + 1, first + 2); Real(mesh, first, first + 2, first + 3);
        }

        // bars on the floor of the pocket, from frame to frame. upright: they run along y. Each is a closed body of its own that reaches into frame and floor
        static void Ribs(MeshData mesh, EndPlane plane, List<Vector2> pocket, bool upright, float high, float low, float post, float apart)
        {
            float from = float.MaxValue, to = float.MinValue;
            foreach (Vector2 p in pocket) { float at = upright ? p.x : p.y; from = Mathf.Min(from, at); to = Mathf.Max(to, at); }
            int ribs = Mathf.Clamp(Mathf.RoundToInt((to - from) / apart) - 1, 0, 14);
            float half = Mathf.Min(Rib, (to - from) * .1f) / 2, more = post * .3f;
            for (int i = 1; i <= ribs; i++)
            {
                float middle = Mathf.Lerp(from, to, (float)i / (ribs + 1));
                List<float> one = Crossings(pocket, upright, middle - half), two = Crossings(pocket, upright, middle + half);
                if (one.Count != two.Count) continue;
                for (int k = 0; k + 1 < one.Count; k += 2)
                {
                    if (Mathf.Min(one[k + 1], two[k + 1]) - Mathf.Max(one[k], two[k]) < .1f) continue;
                    System.Func<float, float, Vector2> at = (across, along) => upright ? new Vector2(across, along) : new Vector2(along, across);
                    Append(mesh, Slab(plane, new List<Vector2> { at(middle - half, one[k] - more), at(middle + half, two[k] - more), at(middle + half, two[k + 1] + more), at(middle - half, one[k + 1] + more) }, low, high));
                }
            }
        }

        // where a line across an outline goes in and out of it
        static List<float> Crossings(List<Vector2> outline, bool upright, float line)
        {
            var list = new List<float>();
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                float pa = upright ? a.x : a.y, pb = upright ? b.x : b.y;
                if (pa < line == pb < line) continue;
                float t = (line - pa) / (pb - pa);
                list.Add(upright ? Mathf.Lerp(a.y, b.y, t) : Mathf.Lerp(a.x, b.x, t));
            }
            list.Sort();
            return list;
        }

        // a closed body between two depths
        static MeshData Slab(EndPlane plane, List<Vector2> outline, float from, float to)
        {
            var mesh = new MeshData();
            float way = Area(outline); int n = outline.Count;
            Face(mesh, plane, outline, from, true, way); Face(mesh, plane, outline, to, false, way);
            var a = new Vector3[n]; var b = new Vector3[n];
            for (int i = 0; i < n; i++) { a[i] = plane.At(outline[i], from); b[i] = plane.At(outline[i], to); }
            for (int i = 0; i < n; i++) Board(mesh, a, b, i, (i + 1) % n, way);
            return mesh;
        }
    }
}
