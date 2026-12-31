// The opening and the doors of a cargo or bomb bay in a hollow part: plain mathematics like ShapeBuilder.cs, no calls into the running game.
// Every place on the skin has two numbers: the share of the way round (0 = middle of the belly, up the +x side, .5 = middle of the top) and the share
// of the length (0 = rear). An opening is a rectangle in these, so its edges follow the outline, cuts, rake and offsets, and the doors are the same
// piece of skin again: closed, they lie exactly in it.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    public class Bay
    {
        public const int Pair = 0, HingeRight = 1, HingeLeft = 2, RampFront = 3, RampRear = 4, FoldOut = 5, FoldIn = 6;      // the last two: two doors, each hinged lengthwise in its middle too, see Fold
        public float place, width;                              // shares of the way round: the opening's middle, and how much of it is open
        public float from, to;                                  // shares of the length
        public int kind, rows;                                  // one of the above; how many doors one behind the other
        public float thick;                                     // metres; never more than the wall
        public bool atEnd;                                      // the opening is the rear end itself, see EndDoorBuilder.cs: kind is an EndKind then, width the share
        public float split = .6f;                               // of the end's height that opens, from the bottom, and split what a ramp with a door above it takes of that

        /// <summary>Within bounds: some skin stays all round the opening.</summary>
        public Bay Tidied(float length, float around)
        {
            float edge = Mathf.Min(.2f, .03f / Mathf.Max(.01f, length)), least = Mathf.Min(.3f, .1f / Mathf.Max(.01f, length));
            var b = (Bay)MemberwiseClone();
            b.place = Mathf.Repeat(place, 1);
            b.width = Mathf.Clamp(width, Mathf.Min(.3f, .1f / Mathf.Max(.01f, around)), Widest(kind));
            b.from = Mathf.Clamp(from, edge, 1 - edge - least);
            b.to = Mathf.Clamp(to, b.from + least, 1 - edge);
            b.kind = Mathf.Clamp(kind, 0, FoldIn);
            b.rows = IsRamp(b.kind) ? 1 : Mathf.Clamp(rows, 1, 6);
            return b;
        }

        public static bool IsRamp(int kind) { return kind == RampFront || kind == RampRear; }

        /// <summary>The largest share of the way round that may open. Folding doors need room beside it.</summary>
        public static float Widest(int kind) { return kind == FoldOut ? .5f : kind == FoldIn ? .4f : .75f; }

        public static bool IsFolding(int kind) { return kind == FoldOut || kind == FoldIn; }
    }

    /// <summary>One door, closed, in the part's axes. It opens by turning about the line through pivot along axis, by a positive angle.</summary>
    public class Door
    {
        public MeshData mesh = new MeshData();
        public List<MeshData> hulls = new List<MeshData>();
        public Vector3 pivot, axis;
        public float area;                                      // m2 of its outside
        public bool second;                                     // the door above a ramp, which has an angle of its own

        // a folding door is two of these. The lower half hangs on the upper one, on a hinge between them, and folds against it
        public Door on;
        public float[] links;                                   // folding inwards: how far down (degrees) the hinge to hinge and hinge to free edge lines point, their lengths, and how far the free edge may be
        public float furthest = 180;                            // degrees it can turn before it touches something

        /// <summary>By how many degrees it has turned about its own hinge when it is this far open (0 to 1).</summary>
        public float Angle(float open, float opens)
        {
            open = Mathf.Clamp01(open);
            if (on != null)
            {
                // twice as fast as the upper half, so that the free edge runs straight for the hinge
                float first = on.Angle(open, opens), second = 2 * first;
                // a curved door that folds inwards is flattened first: then ahead of that, or its free edge would run into the other door's
                if (links != null && first > 0) second = Mathf.Max(second, Mathf.Min(8 * first, first - links[1] + Mathf.Acos(Mathf.Clamp((links[4] - links[2] * Mathf.Cos((first - links[0]) * Mathf.Deg2Rad)) / links[3], -1, 1)) * Mathf.Rad2Deg));
                return Mathf.Min(furthest, second);
            }
            return Mathf.Min(furthest, opens) * open * open * (3 - 2 * open);
        }

        /// <summary>A point of the closed door when it is this far open.</summary>
        public Vector3 Moved(Vector3 point, float open, float opens)
        {
            point = Turned(point, Angle(open, opens));
            return on == null ? point : on.Moved(point, open, opens);
        }

        public Vector3 Turned(Vector3 point, float degrees)
        {
            Vector3 v = point - pivot;
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return pivot + v * c + Vector3.Cross(axis, v) * s + axis * Vector3.Dot(axis, v) * (1 - c);
        }
    }

    public static partial class ShapeBuilder
    {
        // a skin as rows of points, with the numbers of every column and row. A row lies between two of the rows it was made from
        internal class Grid
        {
            public MeshData mesh; public int columns; public float[] u, v; public bool[] seam;      // seam: nothing between this row and the next: they are the same place
            public Grid[] ends;                                 // of the skin: its rear and front end (EndGrid in Fittings.cs)
            public Vector2[] loop; public Rect box; public bool open; public float wide, tall;      // of an end: its outline (x, z), closed, and what that measures; it has no plate; metres the grid covers
        }

        struct Line { public int first; public float share, at; }        // a column or row: between number first and the one after it

        static Grid GridOf(Body body, float[] sameU)
        {
            int columns = body.stretches[0][0].Length, rows = body.skin.vertices.Count / columns, each = rows / body.stretches.Count;
            var g = new Grid { mesh = body.skin, columns = columns, u = sameU ?? new float[columns], v = new float[rows], seam = new bool[rows] };
            if (sameU == null) for (int i = 0; i < columns; i++) g.u[i] = body.skin.uv[i].x / body.skin.uv[columns - 1].x;
            float all = body.skin.uv[(rows - 1) * columns].y;
            for (int r = 0; r < rows; r++) { g.v[r] = body.skin.uv[r * columns].y / all; g.seam[r] = (r + 1) % each == 0; }
            return g;
        }

        const float Near = 2e-4f;                               // an edge this close to a line of the skin takes that line

        // the lines there are, and new ones at these places
        static List<Line> Lines(float[] there, float[] wanted)
        {
            var lines = new List<Line>();
            for (int i = 0; i < there.Length; i++)
            {
                lines.Add(new Line { first = i, at = there[i] });
                if (i + 1 == there.Length) break;
                var between = new List<float>();
                foreach (float w in wanted) if (w > there[i] + Near && w < there[i + 1] - Near && !between.Exists(b => Mathf.Abs(b - w) < Near)) between.Add(w);
                between.Sort();
                foreach (float w in between) lines.Add(new Line { first = i, share = (w - there[i]) / (there[i + 1] - there[i]), at = w });
            }
            return lines;
        }

        static void Sample(Grid g, Line row, Line column, out Vector3 p, out Vector3 n, out Vector4 t, out Vector2 uv)
        {
            int a = row.first * g.columns + column.first, b = column.share > 0 ? a + 1 : a, c = row.share > 0 ? a + g.columns : a, d = c + b - a;
            float s = column.share, r = row.share;
            MeshData m = g.mesh;
            if (s == 0 && r == 0) { p = m.vertices[a]; n = m.normals[a]; t = m.tangents[a]; uv = m.uv[a]; return; }     // exactly, to meet what is there
            p = Vector3.Lerp(Vector3.Lerp(m.vertices[a], m.vertices[b], s), Vector3.Lerp(m.vertices[c], m.vertices[d], s), r);
            n = Vector3.Lerp(Vector3.Lerp(m.normals[a], m.normals[b], s), Vector3.Lerp(m.normals[c], m.normals[d], s), r).normalized;
            Vector4 old = m.tangents[a];
            var way = Vector3.Lerp(Vector3.Lerp(Way(m.tangents[a]), Way(m.tangents[b]), s), Vector3.Lerp(Way(m.tangents[c]), Way(m.tangents[d]), s), r);
            way = (way - n * Vector3.Dot(n, way)).normalized;
            t = new Vector4(way.x, way.y, way.z, old.w);
            uv = Vector2.Lerp(Vector2.Lerp(m.uv[a], m.uv[b], s), Vector2.Lerp(m.uv[c], m.uv[d], s), r);
        }

        static Vector3 Way(Vector4 tangent) { return new Vector3(tangent.x, tangent.y, tangent.z); }

        static Vector3 Sample(Grid g, Line row, Line column)
        {
            Vector3 p, n; Vector4 t; Vector2 uv;
            Sample(g, row, column, out p, out n, out t, out uv);
            return p;
        }

        // where a place on the way round lies among the columns
        static Line Find(float[] there, float at)
        {
            for (int i = 0; i + 1 < there.Length; i++)
                if (at >= there[i] && at < there[i + 1]) return new Line { first = i, share = (at - there[i]) / (there[i + 1] - there[i]), at = at };
            return new Line { first = there.Length - 1, at = at };
        }

        /// <summary>Cuts the opening into a part's skin and lining (both from Section with shell, before Hollow), puts in the edge of the wall all
        /// round it, and makes the doors.</summary>
        internal static void Open(Body outer, Body inner, Bay bay, float length)
        {
            bay = bay.Tidied(length, outer.around);
            Grid outside = GridOf(outer, null), within = GridOf(inner, outside.u);
            float u1 = Mathf.Repeat(bay.place - bay.width / 2, 1), u2 = Mathf.Repeat(bay.place + bay.width / 2, 1);
            List<Line> columns = Lines(outside.u, new[] { u1, u2 }), rows = Lines(outside.v, new[] { bay.from, bay.to });
            int nc = columns.Count, nr = rows.Count;
            // where the edges really are, if they took a line of the skin
            foreach (Line c in columns) { if (Mathf.Abs(c.at - u1) <= Near) u1 = c.at; if (Mathf.Abs(c.at - u2) <= Near) u2 = c.at; }
            float v1 = bay.from, v2 = bay.to;
            foreach (Line r in rows) { if (Mathf.Abs(r.at - v1) <= Near) v1 = r.at; if (Mathf.Abs(r.at - v2) <= Near) v2 = r.at; }
            float wide = Mathf.Repeat(u2 - u1, 1), middle = u1 + wide / 2;

            var openColumn = new bool[nc]; var openRow = new bool[nr];               // between this line and the next
            for (int c = 0; c + 1 < nc; c++) openColumn[c] = Mathf.Abs(Mathf.Repeat((columns[c].at + columns[c + 1].at) / 2 - middle + .5f, 1) - .5f) < wide / 2;
            for (int r = 0; r + 1 < nr; r++) openRow[r] = (rows[r].at + rows[r + 1].at) / 2 > v1 && (rows[r].at + rows[r + 1].at) / 2 < v2;

            Doors(outer, outside, within, bay, u1, u1 + wide, v1, v2, length);
            MeshData skin = Recut(outside, rows, columns, openRow, openColumn), lining = Recut(within, rows, columns, openRow, openColumn);

            // the edge of the wall round the opening: each piece runs against the edge of the skin beside it
            System.Action<int, int, int, int> edge = (ra, ca, rb, cb) =>
            {
                int a = ra * nc + ca, b = rb * nc + cb;
                Flat(outer.ends, skin.vertices[a], skin.vertices[b], lining.vertices[b], lining.vertices[a]);
            };
            for (int r = 0; r + 1 < nr; r++)
                for (int c = 0; c + 1 < nc; c++)
                {
                    if (!openRow[r] || !openColumn[c]) continue;
                    if (columns[c].at > 0 && !openColumn[c - 1]) edge(r + 1, c, r, c);
                    if (columns[c + 1].at < 1 && !openColumn[c + 1]) edge(r, c + 1, r + 1, c + 1);
                    // at the middle of the belly the skin's first column and its last are one place
                    if (c == 0 && !openColumn[nc - 2]) edge(r + 1, 0, r, 0);
                    if (c == nc - 2 && !openColumn[0]) edge(r, nc - 1, r + 1, nc - 1);
                    if (!openRow[r - 1]) edge(r, c, r, c + 1);
                    if (!openRow[r + 1]) edge(r + 1, c + 1, r + 1, c);
                }

            // the rings again for the collision shapes, in stretches that are open or closed all along
            // in straight parts only the first and last ring of a stretch count
            int each = outside.v.Length / outer.stretches.Count; bool all = outer.stretches[0].Count == each;
            var openStretch = new List<bool>();
            var outerRings = new List<List<Vector2[]>>(); var outerY = new List<List<float[]>>(); var innerRings = new List<List<Vector2[]>>(); var innerY = new List<List<float[]>>();
            for (int r = 0; r < nr; r++)
            {
                bool first = rows[r].share == 0 && rows[r].first % each == 0, last = rows[r].share == 0 && rows[r].first % each == each - 1;
                bool border = !first && !last && openRow[r] != openRow[r - 1];
                if (!first && !last && !border && !all) continue;
                if (first) Begin(openStretch, openRow[r], outerRings, outerY, innerRings, innerY);
                Ring(skin, r, nc, outerRings, outerY); Ring(lining, r, nc, innerRings, innerY);
                if (!border) continue;
                Begin(openStretch, openRow[r], outerRings, outerY, innerRings, innerY);
                Ring(skin, r, nc, outerRings, outerY); Ring(lining, r, nc, innerRings, innerY);
            }
            outer.skin = skin; inner.skin = lining;
            outer.stretches = outerRings; outer.stretchesY = outerY; inner.stretches = innerRings; inner.stretchesY = innerY;
            outer.openStretch = openStretch; outer.openColumn = openColumn;
        }

        static void Begin(List<bool> flags, bool open, params object[] lists)
        {
            flags.Add(open);
            foreach (object list in lists) { var rings = list as List<List<Vector2[]>>; if (rings != null) rings.Add(new List<Vector2[]>()); else ((List<List<float[]>>)list).Add(new List<float[]>()); }
        }

        static void Ring(MeshData mesh, int row, int columns, List<List<Vector2[]>> rings, List<List<float[]>> y)
        {
            var ring = new Vector2[columns]; var along = new float[columns];
            for (int c = 0; c < columns; c++) { Vector3 p = mesh.vertices[row * columns + c]; ring[c] = new Vector2(p.x, p.z); along[c] = p.y; }
            rings[rings.Count - 1].Add(ring); y[y.Count - 1].Add(along);
        }

        static MeshData Recut(Grid g, List<Line> rows, List<Line> columns, bool[] openRow, bool[] openColumn)
        {
            var mesh = new MeshData();
            foreach (Line r in rows)
                foreach (Line c in columns)
                {
                    Vector3 p, n; Vector4 t; Vector2 uv;
                    Sample(g, r, c, out p, out n, out t, out uv);
                    mesh.vertices.Add(p); mesh.normals.Add(n); mesh.tangents.Add(t); mesh.uv.Add(uv);
                }
            for (int r = 0; r + 1 < rows.Count; r++)
            {
                if (rows[r].share == 0 && g.seam[rows[r].first]) continue;
                for (int c = 0; c + 1 < columns.Count; c++)
                {
                    if (openRow[r] && openColumn[c]) continue;
                    int a = r * columns.Count + c, b = a + 1, d = a + columns.Count, e = d + 1;
                    mesh.Triangle(a, b, e); mesh.Triangle(a, e, d);
                }
            }
            return mesh;
        }

        // four corners with a normal of their own, seen from the side on which a, b, c, d run as the skin's triangles do
        static void Flat(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (n.magnitude < 1e-12f) return;
            n = n / n.magnitude;                                // normalized gives nothing for very small ones
            Vector3 way = (b - a).sqrMagnitude > 1e-10f ? b - a : c - d, up = Vector3.Cross(n, way);
            int first = mesh.vertices.Count;
            float along = (b - a).magnitude, high = (d - a).magnitude;
            mesh.Vertex(a, n, way, up, new Vector2(.3f, .3f)); mesh.Vertex(b, n, way, up, new Vector2(.3f + along, .3f));
            mesh.Vertex(c, n, way, up, new Vector2(.3f + along, .3f + high)); mesh.Vertex(d, n, way, up, new Vector2(.3f, .3f + high));
            Real(mesh, first, first + 1, first + 2); Real(mesh, first, first + 2, first + 3);
        }

        const float Gap = .004f;                                // metres between a door and what is next to it
        const float Post = .06f, Rib = .035f, RibApart = .45f;  // the frame round a door's inside, the ribs across it, and how far apart they are

        static void Doors(Body body, Grid outside, Grid within, Bay bay, float u1, float u2, float v1, float v2, float length)
        {
            float gu = Gap / body.around, gv = Gap / length;
            for (int row = 0; row < bay.rows; row++)
            {
                float a = Mathf.Lerp(v1, v2, (float)row / bay.rows) + (row == 0 ? gv : gv / 2), b = Mathf.Lerp(v1, v2, (row + 1f) / bay.rows) - (row == bay.rows - 1 ? gv : gv / 2);
                if (bay.kind == Bay.Pair)
                {
                    float middle = (u1 + u2) / 2;
                    body.doors.Add(MakeDoor(outside, within, bay, u1 + gu, middle - gu / 2, a, b, body.around, length, Bay.HingeLeft));
                    body.doors.Add(MakeDoor(outside, within, bay, middle + gu / 2, u2 - gu, a, b, body.around, length, Bay.HingeRight));
                }
                else if (Bay.IsFolding(bay.kind))
                {
                    // their hinges lean where the part tapers, which moves them a little lengthwise as they turn: more room at the ends
                    a += gv; b -= gv;
                    for (int side = 0; side < 2; side++)
                    {
                        int way = side == 0 ? 1 : -1, hinge = side == 0 ? Bay.HingeLeft : Bay.HingeRight;
                        float edge = side == 0 ? u1 : u2, wide = (u2 - u1) / 2 - gu / 2, joint = bay.kind == Bay.FoldIn ? wide * .6f : Mathf.Min(wide * .6f, wide / 2 + .025f / body.around);
                        // the lower half is the shorter one: outwards, so that its free edge passes the edge of the wall, inwards, so that it leaves more room
                        System.Func<float, float, Door> make = (p, q) => MakeDoor(outside, within, bay, way > 0 ? edge + p : edge - q, way > 0 ? edge + q : edge - p, a, b, body.around, length, hinge);
                        Door upper = make(gu, joint - gu / 2), lower = make(joint + gu / 2, wide);
                        Fold(body, upper, lower, outside, within, bay.thick, body.around, length, edge, way, joint, gu, wide, a, b, bay.kind == Bay.FoldIn);
                        body.doors.Add(upper); body.doors.Add(lower);
                    }
                }
                else body.doors.Add(MakeDoor(outside, within, bay, u1 + gu, u2 - gu, a, b, body.around, length, bay.kind));
            }
        }

        // A folding door is hinged in its middle as well as at the edge of the opening. Outwards: the edge hinge is on the skin, the middle one on the
        // door's inside, and the halves fold together under the part and swing up beside it. Inwards it is the other way round: the edge hinge is on the
        // lining, the middle one on the door's outside, and they end against the wall inside. How far they can turn is found in flat slices across the
        // hinge line: x from the edge of the opening towards its middle, y out of the part. A place round the skin is counted from that edge: more than 0
        // in the opening, less on the wall.
        class Slice { public List<float> q = new List<float>(); public List<Vector2> skin = new List<Vector2>(), lining = new List<Vector2>(); }

        const float Clear = .003f;                              // metres between a folded door and what it lies against, but for the pins that hold them apart
        const float Pin = .011f, Leaf = .006f;                  // a hinge's radius, and how thick the plates are that hold it

        static void Fold(Body body, Door upper, Door lower, Grid outside, Grid within, float thick, float around, float length, float edge, int way, float joint, float gap, float wide, float v1, float v2, bool inwards)
        {
            // a place on the door or the wall: metres in from the skin, and the way out there
            System.Func<float, float, float, Surface> at = (q, v, deep) =>
            {
                Line row = Find(outside.v, v), column = Find(outside.u, Mathf.Repeat(edge + way * q, 1)); Vector3 p, n; Vector4 t; Vector2 uv;
                Sample(outside, row, column, out p, out n, out t, out uv);
                Vector3 wall = Sample(within, row, column) - p; float most = wall.magnitude;
                return new Surface { at = p + wall * Mathf.Min(1, deep / Mathf.Max(1e-6f, most)), out_ = n };
            };
            const float Through = 100;                          // deeper than any wall: on the lining
            Hinge(upper, v => at(0, v, inwards ? Through : 0), inwards ? -1 : 1, v1, v2);
            Hinge(lower, v => at(joint, v, inwards ? 0 : thick), inwards ? 1 : -1, v1, v2);
            // which way round: the upper half's middle goes out or in, the lower half's the other way
            Vector3 middle = at(joint / 2, (v1 + v2) / 2, 0).at, outer = at(joint / 2, (v1 + v2) / 2, 0).out_, below = at((joint + wide) / 2, (v1 + v2) / 2, 0).at, under = at((joint + wide) / 2, (v1 + v2) / 2, 0).out_;
            if (Vector3.Dot(Vector3.Cross(upper.axis, middle - upper.pivot), outer) < 0 != inwards) upper.axis = -upper.axis;
            if (Vector3.Dot(Vector3.Cross(lower.axis, below - lower.pivot), under) > 0 != inwards) lower.axis = -lower.axis;
            lower.on = upper;
            if (inwards)
            {
                // seen along the part: x level to the middle of the opening, y out
                Vector3 up = at(wide, (v1 + v2) / 2, 0).out_, along = Vector3.Cross(up, upper.axis).normalized;
                if (Vector3.Dot(along, below - middle) < 0) along = -along;
                up = (up - along * Vector3.Dot(up, along)).normalized;
                Vector3 a = lower.pivot - upper.pivot, b = at(wide, (v1 + v2) / 2, 0).at - lower.pivot;
                float ax = Vector3.Dot(a, along), ay = Vector3.Dot(a, up), bx = Vector3.Dot(b, along), by = Vector3.Dot(b, up);
                lower.links = new[] { Mathf.Atan2(ay, ax) * Mathf.Rad2Deg, Mathf.Atan2(by, bx) * Mathf.Rad2Deg, Mathf.Sqrt(ax * ax + ay * ay), Mathf.Max(.01f, Mathf.Sqrt(bx * bx + by * by)), ax + bx };
            }

            // the slices, from beyond where the door will lie to the middle of the opening
            Vector3 axis = upper.axis, y = (outer - axis * Vector3.Dot(outer, axis)).normalized, x = Vector3.Cross(y, axis);
            int sign = inwards ? -1 : 1;                        // turning by a positive angle takes x to y, or away from it
            x = x * sign;
            float beyond = Mathf.Min(joint * 1.3f, .2f), from = Mathf.Min(edge - way * beyond, edge + way * wide), to = Mathf.Max(edge - way * beyond, edge + way * wide);
            var own = new List<float> { from, to };
            foreach (float q in new[] { 0, gap, joint }) own.Add(edge + way * q);
            List<Line> lines = DoorLines(outside.u, from, to, own, true);
            if (way < 0) lines.Reverse();
            var slices = new List<Slice>();
            for (int i = 0; i < 5; i++)
            {
                float place = Vector3.Dot(axis, Vector3.Lerp(at(0, v1, 0).at, at(0, v2, 0).at, .02f + .24f * i)); var s = new Slice();
                foreach (Line line in lines)
                {
                    Vector3 p = Across(outside, line, axis, place) - upper.pivot, r = Across(within, line, axis, place) - upper.pivot;
                    s.q.Add((line.at - edge) * way); s.skin.Add(new Vector2(Vector3.Dot(p, x), Vector3.Dot(p, y))); s.lining.Add(new Vector2(Vector3.Dot(r, x), Vector3.Dot(r, y)));
                }
                slices.Add(s);
            }
            float near = Mathf.Min(.05f / around, joint * .25f);         // beside a hinge things are close anyway
            Vector2 centre = new Vector2(Vector3.Dot(lower.pivot - upper.pivot, x), Vector3.Dot(lower.pivot - upper.pivot, y));
            upper.furthest = Furthest(slices, (s, off) => inwards ? Part(s, s.lining, -beyond, -off) : Part(s, s.skin, -beyond, -off), s => inwards ? Panel(s, gap, joint, thick) : Part(s, s.skin, gap, joint), Vector2.zero, sign, inwards ? -1 : 1, near);
            lower.furthest = Furthest(slices, (s, off) => inwards ? Part(s, s.skin, gap, joint - off) : Panel(s, gap, joint - off, thick), s => inwards ? Part(s, s.skin, joint, wide) : Panel(s, joint, wide, thick), centre, -sign, inwards ? 1 : -1, near);

            if (inwards)
            {
                // the folded middle must not reach through the roof of a low bay, or the other wall
                var round = new List<Vector2>();
                for (int i = 0; i < 48; i++) { Vector3 p = at(i / 48f, (v1 + v2) / 2, Through).at - upper.pivot; round.Add(new Vector2(Vector3.Dot(p, x), Vector3.Dot(p, y))); }
                Vector2 tip = centre * (1 + .05f / Mathf.Max(.05f, centre.magnitude));
                float free = 60;
                while (free < upper.furthest && Encloses(round, Turn(tip, sign * free))) free += 2.5f;
                upper.furthest = Mathf.Min(upper.furthest, free);
            }

            // the hinges one can see: a pin with a plate on either side, every metre or so
            float metres = (v2 - v1) * length; int count = Mathf.Clamp(Mathf.RoundToInt(metres / .8f) + 1, 2, 8);
            float plate = Mathf.Min(.12f / around, joint * .4f), narrow = Mathf.Min((Post - .008f) / around, joint * .24f);
            if (Mathf.Min(plate, narrow) * around < .012f || metres < .15f) count = 0;                 // no room on a tiny door
            for (int i = 0; i < count; i++)
            {
                float inset = Mathf.Min(.14f / length, (v2 - v1) * .15f), v = Mathf.Lerp(v1 + inset, v2 - inset, (float)i / (count - 1)), broad = Mathf.Min(.09f, metres * .12f);
                System.Func<float, float, float, Surface[]> strip = (q1, q2, deep) => new[] { at(q1, v, deep), at((q1 + q2) / 2, v, deep), at(q2, v, deep) };
                float wallDeep = inwards ? Through : 0, edgeDeep = inwards ? thick : 0, jointDeep = inwards ? 0 : thick, bevel = .002f / around;
                Plate(body.ends, upper, strip(-bevel, -plate, wallDeep), inwards, broad, true);
                Plate(upper.mesh, upper, strip(gap + bevel, gap + (inwards ? narrow : plate), edgeDeep), inwards, broad, false);
                Plate(upper.mesh, lower, strip(joint - gap / 2 - bevel, joint - gap / 2 - (inwards ? plate : narrow), jointDeep), !inwards, broad, true);
                Plate(lower.mesh, lower, strip(joint + gap / 2 + bevel, joint + gap / 2 + (inwards ? plate : narrow), jointDeep), !inwards, broad, false);
            }
        }

        static bool Cross(List<Vector2> one, List<Vector2> two)
        {
            System.Func<Vector2, Vector2, Vector2, bool> left = (a, b, p) => (b.x - a.x) * (p.y - a.y) > (b.y - a.y) * (p.x - a.x);
            for (int i = 0; i + 1 < one.Count; i++)
                for (int k = 0; k + 1 < two.Count; k++)
                    if (left(one[i], one[i + 1], two[k]) != left(one[i], one[i + 1], two[k + 1]) && left(two[k], two[k + 1], one[i]) != left(two[k], two[k + 1], one[i + 1])) return true;
            return false;
        }

        static bool Encloses(List<Vector2> round, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = round.Count - 1; i < round.Count; j = i++)
                if (round[i].y > p.y != round[j].y > p.y && p.x < (round[j].x - round[i].x) * (p.y - round[i].y) / (round[j].y - round[i].y) + round[i].x) inside = !inside;
            return inside;
        }

        struct Surface { public Vector3 at, out_; }

        // a door's hinge line, along these places from one end of the door to the other, standing a pin's radius off the outermost of them
        static void Hinge(Door door, System.Func<float, Surface> line, int outwards, float v1, float v2)
        {
            Vector3 one = line(v1).at, two = line(v2).at, off = line((v1 + v2) / 2).out_ * outwards;
            door.axis = (two - one).normalized;
            off = (off - door.axis * Vector3.Dot(off, door.axis)).normalized;
            float beyond = 0;
            for (int i = 0; i <= 12; i++) beyond = Mathf.Max(beyond, Vector3.Dot(line(Mathf.Lerp(v1, v2, i / 12f)).at - one, off));
            door.pivot = one + off * (beyond + Pin);
        }

        // how far a half can turn about its hinge before it comes near what it folds against. solid and moving are the two faces, side the way to be clear in
        static float Furthest(List<Slice> slices, System.Func<Slice, float, List<Vector2>> solid, System.Func<Slice, List<Vector2>> moving, Vector2 centre, int turn, int side, float near)
        {
            List<List<Vector2>> still = slices.ConvertAll(s => solid(s, near)), whole = slices.ConvertAll(s => solid(s, 0)), closed = slices.ConvertAll(s => moving(s));
            float last = 180;
            for (int i = 0; i < slices.Count; i++)
            {
                List<Vector2> wall = still[i];
                Vector2 along = (wall[wall.Count - 1] - wall[0]).normalized, clear = new Vector2(-along.y, along.x) * side;
                for (float angle = 20; angle < last; angle += 2.5f)
                {
                    List<Vector2> there = closed[i].ConvertAll(p => Turn(p - centre, turn * angle) + centre);
                    if (Push(wall, there, clear) > 0 || Push(whole[i], there, clear) > Clear + 1e-4f || Cross(whole[i], there)) { last = angle - 2.5f; break; }
                }
            }
            return last;
        }

        // half a hinge: a plate that lies on a surface and reaches to the pin, and its share of the pin
        static void Plate(MeshData mesh, Door hinge, Surface[] on, bool inside, float broad, bool ends)
        {
            Vector3 axis = hinge.axis, pin = hinge.pivot + axis * Vector3.Dot(on[0].at - hinge.pivot, axis);
            int side = inside ? -1 : 1;
            var low = new List<Vector3> { pin }; var up = new List<Vector3> { on[0].out_ * side * Leaf };
            foreach (Surface s in on) { low.Add(s.at - s.out_ * side * .001f); up.Add(s.out_ * side * (Leaf + .001f)); }
            var ring = new List<Vector3[]>();
            for (int i = 0; i < low.Count; i++)
            {
                Vector3 half = axis * (broad / 2);
                ring.Add(new[] { low[i] - half, low[i] + half, low[i] + half + up[i], low[i] - half + up[i] });
            }
            Bar(mesh, ring);
            // the pin: its middle on one half, its ends on the other
            Vector3 a = (hinge.axis.x * hinge.axis.x < .5f ? Vector3.Cross(axis, new Vector3(1, 0, 0)) : Vector3.Cross(axis, new Vector3(0, 0, 1))).normalized, b = Vector3.Cross(axis, a);
            foreach (Vector2 piece in ends ? new[] { new Vector2(-.5f, -.18f), new Vector2(.18f, .5f) } : new[] { new Vector2(-.17f, .17f) })
            {
                var bar = new List<Vector3[]>();
                foreach (float place in new[] { piece.x, piece.y })
                {
                    var round = new Vector3[8];
                    for (int k = 0; k < 8; k++) round[k] = pin + axis * (place * broad) + (a * Mathf.Cos(k * Mathf.PI / 4) + b * Mathf.Sin(k * Mathf.PI / 4)) * Pin;
                    bar.Add(round);
                }
                Bar(mesh, bar);
            }
        }

        // a closed bar through rings of 4 or 8 corners
        static void Bar(MeshData mesh, List<Vector3[]> rings)
        {
            int n = rings[0].Length, before = mesh.vertices.Count;
            Vector3 way = Middle(rings[1]) - Middle(rings[0]);
            // which way round the corners run
            bool turned = Vector3.Dot(Vector3.Cross(rings[0][1] - rings[0][0], rings[0][2] - rings[0][0]), way) < 0;
            System.Action<Vector3, Vector3, Vector3, Vector3> face = (a, b, c, d) => { if (turned) Flat(mesh, d, c, b, a); else Flat(mesh, a, b, c, d); };
            for (int r = 0; r + 1 < rings.Count; r++) for (int k = 0; k < n; k++) face(rings[r][k], rings[r][(k + 1) % n], rings[r + 1][(k + 1) % n], rings[r + 1][k]);
            Vector3[] front = rings[0], back = rings[rings.Count - 1];
            for (int k = 1; k + 2 < n; k += 2) { face(front[0], front[k + 2], front[k + 1], front[k]); face(back[0], back[k], back[k + 1], back[k + 2]); }
            // all of it in the colour of the seam between two panels, dark on most skins, so that it stands out
            for (int i = before; i < mesh.uv.Count; i++) mesh.uv[i] = new Vector2(.0029f, .26f);
        }

        static Vector3 Middle(Vector3[] ring) { Vector3 all = Vector3.zero; foreach (Vector3 v in ring) all += v; return all / ring.Length; }

        static Vector2 Turn(Vector2 v, float degrees)
        {
            float c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        static Vector3 Short(Vector3 v) { return v * Mathf.Min(1, .1f / Mathf.Max(1e-6f, v.magnitude)); }

        // where a line along the part crosses a plane square to the axis; beyond its ends it runs straight on, but not far: a part that widens quickly would throw it out
        static Vector3 Across(Grid g, Line column, Vector3 axis, float at)
        {
            Vector3 before = Sample(g, new Line(), column); float d0 = Vector3.Dot(axis, before); Vector3 p = before;
            bool found = false;
            for (int r = 1; r < g.v.Length; r++)
            {
                Vector3 next = Sample(g, new Line { first = r }, column); float d1 = Vector3.Dot(axis, next);
                if (Mathf.Abs(d1 - d0) < 1e-6f) { before = next; continue; }
                float share = (at - d0) / (d1 - d0);
                if (!found || share >= 0) p = share < 0 ? before + Short((next - before) * share) : share > 1 ? next + Short((next - before) * (share - 1)) : before + (next - before) * share;
                found = true;
                if (share <= 1) break;
                before = next; d0 = d1;
            }
            return p;
        }

        static Vector2 Value(Slice s, float q, bool lining)
        {
            List<Vector2> of = lining ? s.lining : s.skin;
            for (int i = 0; i + 1 < s.q.Count; i++) if (q <= s.q[i + 1]) return Vector2.Lerp(of[i], of[i + 1], Mathf.Clamp01((q - s.q[i]) / Mathf.Max(1e-9f, s.q[i + 1] - s.q[i])));
            return of[of.Count - 1];
        }

        // a stretch of the skin or lining
        static List<Vector2> Part(Slice s, List<Vector2> of, float from, float to)
        {
            var part = new List<Vector2> { Value(s, from, of == s.lining) };
            for (int i = 0; i < of.Count; i++) if (s.q[i] > from + 1e-6f && s.q[i] < to - 1e-6f) part.Add(of[i]);
            part.Add(Value(s, to, of == s.lining));
            return part;
        }

        // the inside of a door
        static List<Vector2> Panel(Slice s, float from, float to, float thick)
        {
            List<Vector2> skin = Part(s, s.skin, from, to), lining = Part(s, s.lining, from, to);
            for (int i = 0; i < skin.Count; i++) { Vector2 wall = lining[i] - skin[i]; skin[i] += wall * Mathf.Min(1, thick / Mathf.Max(1e-6f, wall.magnitude)); }
            return skin;
        }

        // how far something must move this way to be clear of what lies behind it
        static float Push(List<Vector2> solid, List<Vector2> moving, Vector2 way)
        {
            float most = float.MinValue;
            Highest(solid, moving, way, 1, ref most); Highest(moving, solid, way, -1, ref most);
            return most == float.MinValue ? 0 : most + Clear;
        }

        static void Highest(List<Vector2> corners, List<Vector2> edges, Vector2 way, int sign, ref float most)
        {
            foreach (Vector2 p in corners)
            {
                float at = p.x * way.y - p.y * way.x, height = p.x * way.x + p.y * way.y;
                for (int i = 0; i + 1 < edges.Count; i++)
                {
                    float a = edges[i].x * way.y - edges[i].y * way.x, b = edges[i + 1].x * way.y - edges[i + 1].y * way.x;
                    if (at < Mathf.Min(a, b) || at > Mathf.Max(a, b) || Mathf.Abs(b - a) < 1e-7f) continue;
                    Vector2 q = Vector2.Lerp(edges[i], edges[i + 1], (at - a) / (b - a));
                    most = Mathf.Max(most, sign * (height - (q.x * way.x + q.y * way.y)));
                }
            }
        }

        // the lines of the skin from one place to another, and lines of the door's own: at its edges, and beside its frame and ribs
        static List<Line> DoorLines(float[] there, float from, float to, List<float> own, bool round)
        {
            var lines = new List<Line>();
            for (int turn = round ? -1 : 0; turn <= (round ? 1 : 0); turn++)
                for (int i = 0; i < there.Length; i++)
                    if (there[i] + turn > from + 1e-6f && there[i] + turn < to - 1e-6f) lines.Add(new Line { first = i, at = there[i] + turn });
            own.Sort();
            foreach (float at in own)
            {
                if (lines.Exists(l => Mathf.Abs(l.at - at) < 1e-6f)) continue;
                Line line = Find(there, round ? Mathf.Repeat(at, 1) : at);
                line.at = at;
                int before = lines.FindIndex(l => l.at > at);
                lines.Insert(before < 0 ? lines.Count : before, line);
            }
            return lines;
        }

        static bool Within(List<Vector2> bands, float at) { return bands.Exists(b => at > b.x && at < b.y); }

        // the bands of full thickness across a door: a frame at both ends, ribs between
        static List<Vector2> Bands(float from, float to, float size)
        {
            float metre = 1 / size, wide = (to - from) * size, post = Mathf.Min(Post, .25f * wide) * metre, rib = Mathf.Min(Rib, .1f * wide) * metre;
            var bands = new List<Vector2> { new Vector2(from, from + post), new Vector2(to - post, to) };
            int ribs = Mathf.Clamp(Mathf.RoundToInt(wide / RibApart) - 1, 0, 14);
            for (int i = 1; i <= ribs; i++) { float at = Mathf.Lerp(from, to, (float)i / (ribs + 1)); bands.Add(new Vector2(at - rib / 2, at + rib / 2)); }
            return bands;
        }

        static Door MakeDoor(Grid outside, Grid within, Bay bay, float u1, float u2, float v1, float v2, float around, float length, int hinge)
        {
            var door = new Door(); MeshData mesh = door.mesh;
            List<Vector2> across = Bands(u1, u2, around), along = Bands(v1, v2, length);
            float bevelU = Mathf.Min(.008f / around, (u2 - u1) * .05f), bevelV = Mathf.Min(.008f / length, (v2 - v1) * .05f);
            var ownU = new List<float> { u1, u1 + bevelU, u2 - bevelU, u2 }; var ownV = new List<float> { v1, v1 + bevelV, v2 - bevelV, v2 };
            foreach (Vector2 b in across) { ownU.Add(b.x); ownU.Add(b.y); }
            foreach (Vector2 b in along) { ownV.Add(b.x); ownV.Add(b.y); }
            List<Line> columns = DoorLines(outside.u, u1, u2, ownU, true), rows = DoorLines(outside.v, v1, v2, ownV, false);
            int nc = columns.Count, nr = rows.Count;

            // its outside: the skin itself. deep = metres in from there, no deeper than the wall
            var skin = new Vector3[nr, nc]; var deepest = new Vector3[nr, nc];
            for (int r = 0; r < nr; r++)
                for (int c = 0; c < nc; c++)
                {
                    Vector3 p, n; Vector4 t; Vector2 uv;
                    Sample(outside, rows[r], columns[c], out p, out n, out t, out uv);
                    mesh.vertices.Add(p); mesh.normals.Add(n); mesh.tangents.Add(t); mesh.uv.Add(uv);
                    skin[r, c] = p;
                    Vector3 wall = Sample(within, rows[r], columns[c]) - p;
                    float most = wall.magnitude;
                    deepest[r, c] = most < 1e-6f ? Vector3.zero : wall * Mathf.Min(1, bay.thick / most);
                }
            for (int r = 0; r + 1 < nr; r++)
                for (int c = 0; c + 1 < nc; c++)
                {
                    int a = r * nc + c, b = a + 1, d = a + nc, e = d + 1;
                    mesh.Triangle(a, b, e); mesh.Triangle(a, e, d);
                }
            for (int i = 0; i < mesh.triangles.Count; i += 3) door.area += Vector3.Cross(mesh.vertices[mesh.triangles[i + 1]] - mesh.vertices[mesh.triangles[i]], mesh.vertices[mesh.triangles[i + 2]] - mesh.vertices[mesh.triangles[i]]).magnitude / 2;

            // its inside: full thickness at the frame and ribs, thin between them
            System.Func<int, int, bool> thickCell = (r, c) => Within(along, (rows[r].at + rows[r + 1].at) / 2) || Within(across, (columns[c].at + columns[c + 1].at) / 2);
            System.Func<int, int, bool, Vector3> at = (r, c, thick) => skin[r, c] + deepest[r, c] * (!thick ? .3f : r == 0 || c == 0 || r == nr - 1 || c == nc - 1 ? .8f : 1);
            for (int r = 0; r + 1 < nr; r++)
                for (int c = 0; c + 1 < nc; c++)
                {
                    bool thick = thickCell(r, c);
                    Flat(mesh, at(r, c, thick), at(r + 1, c, thick), at(r + 1, c + 1, thick), at(r, c + 1, thick));
                    if (thick) continue;                        // the frame goes all round, so a thin cell always has neighbours
                    if (thickCell(r - 1, c)) Flat(mesh, at(r, c, true), at(r, c, false), at(r, c + 1, false), at(r, c + 1, true));
                    if (thickCell(r + 1, c)) Flat(mesh, at(r + 1, c, false), at(r + 1, c, true), at(r + 1, c + 1, true), at(r + 1, c + 1, false));
                    if (thickCell(r, c - 1)) Flat(mesh, at(r, c, false), at(r, c, true), at(r + 1, c, true), at(r + 1, c, false));
                    if (thickCell(r, c + 1)) Flat(mesh, at(r, c + 1, true), at(r, c + 1, false), at(r + 1, c + 1, false), at(r + 1, c + 1, true));
                }
            for (int c = 0; c + 1 < nc; c++)
            {
                Flat(mesh, skin[0, c + 1], skin[0, c], at(0, c, true), at(0, c + 1, true));
                Flat(mesh, skin[nr - 1, c], skin[nr - 1, c + 1], at(nr - 1, c + 1, true), at(nr - 1, c, true));
            }
            for (int r = 0; r + 1 < nr; r++)
            {
                Flat(mesh, skin[r, 0], skin[r + 1, 0], at(r + 1, 0, true), at(r, 0, true));
                Flat(mesh, skin[r + 1, nc - 1], skin[r, nc - 1], at(r, nc - 1, true), at(r + 1, nc - 1, true));
            }

            // its collision shapes: the full thickness, in pieces that follow the bend
            var rings = new List<Vector2[]>(); var y = new List<float[]>(); var innerRings = new List<Vector2[]>(); var innerY = new List<float[]>();
            for (int r = 0; r < nr; r++)
            {
                if (r > 0 && r < nr - 1 && rows[r].share != 0) continue;
                var ring = new Vector2[nc]; var ringY = new float[nc]; var inner = new Vector2[nc]; var ringInner = new float[nc];
                for (int c = 0; c < nc; c++)
                {
                    Vector3 p = skin[r, c], q = p + deepest[r, c];
                    ring[c] = new Vector2(p.x, p.z); ringY[c] = p.y; inner[c] = new Vector2(q.x, q.z); ringInner[c] = q.y;
                }
                if (y.Count > 0 && Mathf.Abs(ringY[0] - y[y.Count - 1][0]) < 1e-4f && Mathf.Abs(ringY[nc / 2] - y[y.Count - 1][nc / 2]) < 1e-4f && r < nr - 1) continue;
                rings.Add(ring); y.Add(ringY); innerRings.Add(inner); innerY.Add(ringInner);
            }
            for (float hollow = Fine(around) * 1.5f; ; hollow *= 1.6f)
            {
                door.hulls.Clear();
                Walls(door.hulls, rings, y, innerRings, innerY, hollow);
                if (door.hulls.Count <= 12 || hollow > 5) break;
            }

            // the hinge: along one edge on the outside, so that an opening door swings clear of the wall
            // where that edge bulges, the hinge stands off to its outermost point: a door that turned about a line further in would cut into the skin
            var side = new List<int>();                         // the edge's points, by their number in the mesh
            if (hinge == Bay.HingeLeft || hinge == Bay.HingeRight) for (int r = 0; r < nr; r++) side.Add(r * nc + (hinge == Bay.HingeLeft ? 0 : nc - 1));
            else for (int c = 0; c < nc; c++) side.Add((hinge == Bay.RampFront ? nr - 1 : 0) * nc + c);
            Vector3 one = mesh.vertices[side[0]], two = mesh.vertices[side[side.Count - 1]];
            door.axis = (two - one).normalized;
            Vector3 off = mesh.normals[side[side.Count / 2]];
            off = (off - door.axis * Vector3.Dot(off, door.axis)).normalized;
            float beyond = 0;
            foreach (int i in side) beyond = Mathf.Max(beyond, Vector3.Dot(mesh.vertices[i] - one, off));
            door.pivot = one + off * beyond;
            Vector3 centre = (skin[nr / 2, nc / 2] + skin[(nr - 1) / 2, (nc - 1) / 2]) / 2, out_ = mesh.normals[nr / 2 * nc + nc / 2];
            if (Vector3.Dot(Vector3.Cross(door.axis, centre - one), out_) < 0) door.axis = -door.axis;
            return door;
        }
    }
}
