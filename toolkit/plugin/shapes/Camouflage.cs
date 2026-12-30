// Camouflage that does not repeat: the mathematics, testable without KSP. SkinPaint.cs puts it on the parts.
// The skins' pictures are 4 m square and are laid side by side, which is fine for panels and rivets but shows in patches of color. So the patches come
// from here: a number for every place on the craft, in metres, the same for whatever part is at that place. A part's skin is cut where one picture
// ends and the next begins (a Tile), and each tile gets a mask of its own, 512 pixels square, which says how much of each paint a point has. The masks'
// only repeating part are the little chips in the paint. That happens on paper only: CamouflagePicture.cs lays the tiles side by side and paints one picture
// for the whole part from them. The part itself stays in one piece.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>One picture's worth of a skin: which picture along and across, and which face (two faces of a wing lie on the same place of the picture).</summary>
    public struct Tile
    {
        public int u, v, face;
        public override int GetHashCode() { return u * 73856093 ^ v * 19349663 ^ face * 83492791; }
        public override bool Equals(object other) { return other is Tile && ((Tile)other).u == u && ((Tile)other).v == v && ((Tile)other).face == face; }
    }

    public static class Camouflage
    {
        public const int None = 0, Disruptive = 1, Mottle = 2;
        public const int Size = 512;                            // pixels in a mask, each way
        const int Nodes = 65, Step = Size / (Nodes - 1);        // places on the craft are worked out at these points of a tile, and what lies between is blended

        // ---- cutting a skin into tiles

        /// <summary>The skin with its triangles cut along the edges of the pictures. scale: pictures to a unit of the skin's texture coordinates.
        /// flat: a wing, whose upper and lower side share their texture coordinates.</summary>
        public static MeshData Cut(MeshData skin, float scale, bool flat, Dictionary<Tile, List<int>> tiles)
        {
            tiles.Clear();
            MeshData cut = skin.Copy();
            cut.triangles.Clear();
            var piece = new List<Corner>(); var spare = new List<Corner>();
            for (int i = 0; i + 2 < skin.triangles.Count; i += 3)
            {
                int a = skin.triangles[i], b = skin.triangles[i + 1], c = skin.triangles[i + 2];
                Vector2 p = skin.uv[a] * scale, q = skin.uv[b] * scale, r = skin.uv[c] * scale;
                int face = 0;
                if (flat) { Vector3 n = skin.normals[a] + skin.normals[b] + skin.normals[c]; face = Mathf.Abs(n.x) > 2.4f ? 2 : n.z > 0 ? 1 : 0; }
                int u0 = Low(Mathf.Min(p.x, Mathf.Min(q.x, r.x))), v0 = Low(Mathf.Min(p.y, Mathf.Min(q.y, r.y)));
                int u1 = Mathf.Max(u0, High(Mathf.Max(p.x, Mathf.Max(q.x, r.x)))), v1 = Mathf.Max(v0, High(Mathf.Max(p.y, Mathf.Max(q.y, r.y))));
                if (u0 == u1 && v0 == v1) { Add(tiles, u0, v0, face, a, b, c); continue; }
                for (int u = u0; u <= u1; u++)
                    for (int v = v0; v <= v1; v++)
                    {
                        piece.Clear();
                        piece.Add(new Corner { at = p, a = 1 }); piece.Add(new Corner { at = q, b = 1 }); piece.Add(new Corner { at = r, c = 1 });
                        Clip(ref piece, ref spare, 0, u, 1); Clip(ref piece, ref spare, 0, u + 1, -1);
                        Clip(ref piece, ref spare, 1, v, 1); Clip(ref piece, ref spare, 1, v + 1, -1);
                        if (piece.Count < 3) continue;
                        int first = -1, before = -1;
                        for (int k = 0; k < piece.Count; k++)
                        {
                            Corner w = piece[k];
                            int at = w.a == 1 ? a : w.b == 1 ? b : w.c == 1 ? c : Between(cut, a, b, c, w);
                            if (k == 0) first = at; else if (k > 1) Add(tiles, u, v, face, first, before, at);
                            before = at;
                        }
                    }
            }
            foreach (List<int> triangles in tiles.Values) cut.triangles.AddRange(triangles);
            return cut;
        }

        const float Near = 1e-4f;                               // a corner this close to a picture's edge counts as on it
        static int Low(float x) { return Mathf.FloorToInt(x + Near); }
        static int High(float x) { return Mathf.CeilToInt(x - Near) - 1; }

        struct Corner { public Vector2 at; public float a, b, c; }

        static void Clip(ref List<Corner> from, ref List<Corner> to, int axis, float edge, float side)
        {
            to.Clear();
            for (int i = 0; i < from.Count; i++)
            {
                Corner p = from[i], q = from[(i + 1) % from.Count];
                float dp = (p.at[axis] - edge) * side, dq = (q.at[axis] - edge) * side;
                if (dp >= 0) to.Add(p);
                if (dp > 0 && dq < 0 || dp < 0 && dq > 0)
                {
                    // always worked out from the same end, so that the triangles on both sides of a line get the same corner
                    if (p.at.x > q.at.x || p.at.x == q.at.x && p.at.y > q.at.y) { Corner s = p; p = q; q = s; float d = dp; dp = dq; dq = d; }
                    float t = dp / (dp - dq);
                    to.Add(new Corner { at = Vector2.Lerp(p.at, q.at, t), a = p.a + (q.a - p.a) * t, b = p.b + (q.b - p.b) * t, c = p.c + (q.c - p.c) * t });
                }
            }
            List<Corner> swap = from; from = to; to = swap;
        }

        static int Between(MeshData m, int a, int b, int c, Corner w)
        {
            m.vertices.Add(m.vertices[a] * w.a + m.vertices[b] * w.b + m.vertices[c] * w.c);
            Vector3 n = m.normals[a] * w.a + m.normals[b] * w.b + m.normals[c] * w.c;
            m.normals.Add(n / Mathf.Max(1e-6f, n.magnitude));
            Vector4 t = m.tangents[a] * w.a + m.tangents[b] * w.b + m.tangents[c] * w.c;
            float long_ = Mathf.Max(1e-6f, new Vector3(t.x, t.y, t.z).magnitude);
            m.tangents.Add(new Vector4(t.x / long_, t.y / long_, t.z / long_, m.tangents[a].w));
            m.uv.Add(m.uv[a] * w.a + m.uv[b] * w.b + m.uv[c] * w.c);
            return m.vertices.Count - 1;
        }

        static void Add(Dictionary<Tile, List<int>> tiles, int u, int v, int face, int a, int b, int c)
        {
            var key = new Tile { u = u, v = v, face = face }; List<int> list;
            if (!tiles.TryGetValue(key, out list)) tiles[key] = list = new List<int>();
            list.Add(a); list.Add(b); list.Add(c);
        }

        // ---- where on the craft each point of a tile lies

        /// <summary>The place of every node of one tile. The skin's holes (doors, windows) and what lies beyond its edge are filled in from what is next to them.</summary>
        public class Places
        {
            internal readonly Vector3[] at = new Vector3[Nodes * Nodes];
            internal readonly bool[] known = new bool[Nodes * Nodes];

            public void Add(MeshData mesh, List<int> triangles, Tile tile, float scale, Matrix4x4 toCraft)
            {
                for (int i = 0; i + 2 < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    Vector2 p = Node(mesh.uv[a], tile, scale), q = Node(mesh.uv[b], tile, scale), r = Node(mesh.uv[c], tile, scale);
                    float area = (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
                    if (Mathf.Abs(area) < 1e-9f) continue;
                    Vector3 A = toCraft.MultiplyPoint3x4(mesh.vertices[a]), B = toCraft.MultiplyPoint3x4(mesh.vertices[b]), C = toCraft.MultiplyPoint3x4(mesh.vertices[c]);
                    int x0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(p.x, Mathf.Min(q.x, r.x)) - .01f)), x1 = Mathf.Min(Nodes - 1, Mathf.FloorToInt(Mathf.Max(p.x, Mathf.Max(q.x, r.x)) + .01f));
                    int y0 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(p.y, Mathf.Min(q.y, r.y)) - .01f)), y1 = Mathf.Min(Nodes - 1, Mathf.FloorToInt(Mathf.Max(p.y, Mathf.Max(q.y, r.y)) + .01f));
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float wb = ((x - p.x) * (r.y - p.y) - (y - p.y) * (r.x - p.x)) / area, wc = ((q.x - p.x) * (y - p.y) - (q.y - p.y) * (x - p.x)) / area;
                            if (wb < -.001f || wc < -.001f || wb + wc > 1.001f || known[y * Nodes + x]) continue;      // the first one stays: the outside comes before the lining
                            at[y * Nodes + x] = A + (B - A) * wb + (C - A) * wc; known[y * Nodes + x] = true;
                        }
                }
            }

            static Vector2 Node(Vector2 uv, Tile tile, float scale) { return new Vector2((uv.x * scale - tile.u) * (Nodes - 1), (uv.y * scale - tile.v) * (Nodes - 1)); }

            /// <summary>False if nothing is known at all.</summary>
            internal bool Fill()
            {
                bool any = false;
                foreach (bool k in known) any |= k;
                if (!any) return false;
                for (int x = 0; x < Nodes; x++) Line(x, Nodes);         // first along the part: straight over a door from its front to its rear
                for (int y = 0; y < Nodes; y++) Line(y * Nodes, 1);
                for (int x = 0; x < Nodes; x++) Line(x, Nodes);
                return true;
            }

            void Line(int first, int step)
            {
                int last = -1;
                for (int i = 0; i < Nodes; i++)
                {
                    int here = first + i * step;
                    if (!known[here]) continue;
                    if (last < 0) for (int k = i - 1; k >= 0; k--) Beyond(first + k * step, here, step, i - k, i + 1 < Nodes);
                    else for (int k = last + 1; k < i; k++) Put(first + k * step, Vector3.Lerp(at[first + last * step], at[here], (k - last) / (float)(i - last)));
                    last = i;
                }
                if (last >= 0) for (int k = last + 1; k < Nodes; k++) Beyond(first + k * step, first + last * step, -step, k - last, last > 0);
            }

            // straight on from the last two points, but not far
            void Beyond(int here, int edge, int inwards, int far, bool more)
            {
                Vector3 way = more && known[edge + inwards] ? at[edge] - at[edge + inwards] : Vector3.zero;
                Put(here, at[edge] + way * Mathf.Min(far, 4));
            }

            void Put(int here, Vector3 place) { at[here] = place; known[here] = true; }
        }

        // ---- the patches

        // A sum of waves in all directions, with lengths as a blur of this many metres would leave them: soft blots without any repeat. Mean 0, deviation 1
        class Blots
        {
            const int Count = 64;
            readonly float[] x = new float[Count], y = new float[Count], z = new float[Count], from = new float[Count];
            public Blots(int seed, float across, float along)
            {
                var random = new System.Random(seed);
                for (int i = 0; i < Count; i++)
                {
                    x[i] = Normal(random) * .7071f / across; y[i] = Normal(random) * .7071f / along; z[i] = Normal(random) * .7071f / across;
                    from[i] = (float)random.NextDouble() * 6.2831853f;
                }
            }
            public float At(Vector3 p)
            {
                double sum = 0;
                for (int i = 0; i < Count; i++) sum += System.Math.Cos(p.x * x[i] + p.y * y[i] + p.z * z[i] + from[i]);
                return (float)sum * .1767767f;                  // the root of 2 / Count
            }
        }

        static float Normal(System.Random random) { return (float)(System.Math.Sqrt(-2 * System.Math.Log(1 - random.NextDouble())) * System.Math.Cos(6.283185307 * random.NextDouble())); }

        // the broad waves of the two-color camouflage, and where the mottles crowd. Sizes as in skin_paint.py (zones_of), in metres
        static readonly Blots waves = new Blots(1940, .293f, .371f), crowds = new Blots(1941, .41f, .41f);

        // fine grain that repeats in the picture, both ways: a plain blur of random numbers, this many pixels wide
        class Grain
        {
            public readonly int high; public readonly float[] value;
            public Grain(int seed, float blur, int high)
            {
                this.high = high; value = new float[Size * high];
                var random = new System.Random(seed);
                for (int i = 0; i < value.Length; i++) value[i] = Normal(random);
                int far = Mathf.CeilToInt(blur * 2.5f); var weight = new float[far + 1];
                for (int i = 0; i <= far; i++) weight[i] = Mathf.Exp(-i * i / (2 * blur * blur));
                value = Blur(value, high, 1, Size, weight); value = Blur(value, high, Size, high, weight);
                double mean = 0, square = 0;
                foreach (float v in value) mean += v;
                mean /= value.Length;
                foreach (float v in value) square += (v - mean) * (v - mean);
                float scale = (float)(1 / System.Math.Sqrt(square / value.Length));
                for (int i = 0; i < value.Length; i++) value[i] = (value[i] - (float)mean) * scale;
            }
            static float[] Blur(float[] from, int high, int step, int count, float[] weight)
            {
                var to = new float[from.Length]; int far = weight.Length - 1;
                for (int y = 0; y < high; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        int here = y * Size + x, i = step == 1 ? x : y, start = here - i * step; float sum = from[here];
                        for (int k = 1; k <= far; k++)
                        {
                            int a = i - k, b = i + k;
                            if (a < 0) a += count; if (b >= count) b -= count;
                            sum += (from[start + a * step] + from[start + b * step]) * weight[k];
                        }
                        to[here] = sum;
                    }
                return to;
            }
        }

        // made when first needed. Each is two layers of different height, so that together they repeat only after some 200 m along the part
        class Pair
        {
            readonly Grain a, b;
            public Pair(int seed, float blur) { a = new Grain(seed, blur, Size); b = new Grain(seed + 1, blur, 397); }
            public int RowA(int row) { return Wrap(row, a.high) * Size; }
            public int RowB(int row) { return Wrap(row, b.high) * Size; }
            public float At(int rowA, int rowB, int x) { return (a.value[rowA + x] + b.value[rowB + x]) * .7071f; }
            static int Wrap(int i, int n) { i %= n; return i < 0 ? i + n : i; }
        }
        static Pair ragged, spots, dots, clouds, wisps;
        static readonly object making = new object();

        static float Edge(float value, float at, float soft) { float t = (value - at) / soft + .5f; t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

        /// <summary>One tile's mask, 3 bytes a pixel, the lowest row first: the share of the main, second and detail paint. chips: 512 x 512, how much paint is left
        /// (255 = all of it), or null. Returns null if the tile is empty.</summary>
        public static byte[] Mask(int kind, Tile tile, Places places, byte[] chips)
        {
            if (!places.Fill()) return null;
            var field = new float[Nodes * Nodes];
            Blots blots = kind == Mottle ? crowds : waves;
            for (int i = 0; i < field.Length; i++) field[i] = blots.At(places.at[i]);
            lock (making)                                           // parts are painted side by side in the background
            {
                if (kind == Mottle && spots == null) { dots = new Pair(13, 2); clouds = new Pair(15, 6.5f); wisps = new Pair(17, 2.5f); spots = new Pair(11, 4.75f); }
                if (kind != Mottle && ragged == null) ragged = new Pair(19, 7.5f);
            }

            var mask = new byte[Size * Size * 3];
            for (int y = 0; y < Size; y++)
            {
                // pixel middles; the last node of one tile is the first of the next
                float ny = (y + .5f) / Step; int j = (int)ny; float ty = ny - j;
                int row = tile.v * Size + y, sa = 0, sb = 0;
                Pair any = kind == Mottle ? spots : ragged; sa = any.RowA(row); sb = any.RowB(row);
                for (int x = 0; x < Size; x++)
                {
                    float nx = (x + .5f) / Step; int i = (int)nx; float tx = nx - i; int n = j * Nodes + i;
                    float low = field[n] + (field[n + 1] - field[n]) * tx, high = field[n + Nodes] + (field[n + Nodes + 1] - field[n + Nodes]) * tx, here = low + (high - low) * ty;
                    float main, second, detail = 0;
                    if (kind == Mottle)
                    {
                        float thick = .55f * here;
                        float a = Mathf.Min(.85f, Edge(spots.At(sa, sb, x) + .45f * dots.At(sa, sb, x) + thick, 1.15f, 1.7f));
                        float b = Mathf.Min(.8f, Edge(clouds.At(sa, sb, x) + .4f * wisps.At(sa, sb, x) + thick, .85f, 1.9f));
                        main = (1 - a) * (1 - b); second = a; detail = (1 - a) * b;
                    }
                    else { second = Edge(here + .1f * ragged.At(sa, sb, x), 0, .1f); main = 1 - second; }
                    float paint = chips == null ? 255 : chips[y * Size + x];
                    int to = (y * Size + x) * 3;
                    mask[to] = (byte)(main * paint + .5f); mask[to + 1] = (byte)(second * paint + .5f); mask[to + 2] = (byte)(detail * paint + .5f);
                }
            }
            return mask;
        }
    }
}
