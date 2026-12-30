// One color picture for a whole part in camouflage: the patches from Camouflage.cs over the panels, rivets and dirt of the "worn" skin, packed as the graphics
// card wants it (DXT5, with the smaller copies for the distance). Testable without KSP and safe on a background thread: nothing in here asks Unity for anything.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>The neutral skin with its panels, rivets and dirt, 1024 pixels for 4 m. Its alpha says how shiny a point is.</summary>
    public class WornSkin
    {
        public const int Size = 1024;
        readonly byte[][] levels = new byte[3][];                           // 1024, 512 and 256 pixels, 4 bytes each, the lowest row first
        public int LevelFor(float pixels) { return pixels > 724 ? 0 : pixels > 362 ? 1 : 2; }
        public byte[] Level(int i) { return levels[i]; }

        /// <summary>pixels: red, green, blue, alpha, the lowest row first; side a power of 2 from 1024.</summary>
        public WornSkin(byte[] pixels, int side)
        {
            while (side > Size) { pixels = Half(pixels, side, side); side /= 2; }
            if (side != Size) throw new ArgumentException("the worn skin is only " + side + " pixels wide");
            levels[0] = pixels; levels[1] = Half(pixels, Size, Size); levels[2] = Half(levels[1], Size / 2, Size / 2);
        }

        /// <summary>From a picture as KSP keeps it: DXT5, only the largest copy is read.</summary>
        public static byte[] Unpack(byte[] dxt5, int side)
        {
            var to = new byte[side * side * 4]; var alpha = new int[8]; var c = new int[4, 3];
            for (int by = 0, at = 0; by < side; by += 4)
                for (int bx = 0; bx < side; bx += 4, at += 16)
                {
                    int a0 = alpha[0] = dxt5[at], a1 = alpha[1] = dxt5[at + 1];
                    for (int i = 2; i < 8; i++) alpha[i] = a0 > a1 ? ((8 - i) * a0 + (i - 1) * a1) / 7 : i < 6 ? ((6 - i) * a0 + (i - 1) * a1) / 5 : i == 6 ? 0 : 255;
                    ulong which = 0; for (int i = 0; i < 6; i++) which |= (ulong)dxt5[at + 2 + i] << 8 * i;
                    for (int e = 0; e < 2; e++)
                    {
                        int v = dxt5[at + 8 + e * 2] | dxt5[at + 9 + e * 2] << 8, r = v >> 11, g = v >> 5 & 63, b = v & 31;
                        c[e, 0] = r << 3 | r >> 2; c[e, 1] = g << 2 | g >> 4; c[e, 2] = b << 3 | b >> 2;
                    }
                    for (int k = 0; k < 3; k++) { c[2, k] = (2 * c[0, k] + c[1, k]) / 3; c[3, k] = (c[0, k] + 2 * c[1, k]) / 3; }
                    for (int i = 0; i < 16; i++)
                    {
                        int pick = dxt5[at + 12 + i / 4] >> i % 4 * 2 & 3, o = ((by + i / 4) * side + bx + i % 4) * 4;
                        to[o] = (byte)c[pick, 0]; to[o + 1] = (byte)c[pick, 1]; to[o + 2] = (byte)c[pick, 2]; to[o + 3] = (byte)alpha[(int)(which >> 3 * i & 7)];
                    }
                }
            return to;
        }

        internal static byte[] Half(byte[] from, int wide, int high)
        {
            int w = Math.Max(1, wide / 2), h = Math.Max(1, high / 2), right = wide > 1 ? 4 : 0, up = high > 1 ? wide * 4 : 0; var to = new byte[w * h * 4];
            for (int y = 0, o = 0; y < h; y++)
                for (int x = 0, i = y * 2 * wide * 4; x < w; x++, i += 8)
                    for (int c = 0; c < 4; c++, o++) to[o] = (byte)(from[i + c] + from[i + right + c] + from[i + up + c] + from[i + up + right + c] + 2 >> 2);
            return to;
        }
    }

    /// <summary>The three paints. Color parts go from 0 to 1, a = how shiny (.16 is usual).</summary>
    public struct Paints { public Vector4 main, second, detail; public Vector3 lines; }     // lines: how strongly panels and dirt show, for each paint

    public class CamouflagePicture
    {
        // where the picture lies: skin coordinates times scale, minus from, divided by size, gives 0 to 1 over the picture
        public float scale; public Vector2 from, size;
        public float[] shift;                                               // how far each face's skin coordinates are moved along, so that a wing's sides don't share a place; null: not at all
        public int width, height; public byte[] data;                       // DXT5 with all smaller copies

        /// <summary>Paints. skins: the skin and what lies on the same coordinates (doors). toCraft: from the part's measure to the craft's.</summary>
        public static CamouflagePicture Make(int kind, IList<MeshData> skins, bool flat, float scale, Matrix4x4 toCraft, Paints paints, WornSkin worn, byte[] chips)
        {
            var p = new CamouflagePicture { scale = scale };
            if (flat) { p.shift = Shifts(skins[0], scale); skins = new[] { Unwrap(skins[0], p.shift) }; }
            Vector2 low = Vector2.one * 1e9f, high = -low;
            foreach (MeshData skin in skins)
                foreach (int i in skin.triangles)
                {
                    float u = skin.uv[i].x * scale, v = skin.uv[i].y * scale;
                    if (u < low.x) low.x = u; if (u > high.x) high.x = u; if (v < low.y) low.y = v; if (v > high.y) high.y = v;
                }
            if (low.x > high.x) return null;
            low -= Vector2.one * Rim; high += Vector2.one * Rim;
            p.from = low; p.size = high - low;
            p.width = Pixels(p.size.x, 2048); p.height = Pixels(p.size.y, 4096);
            while (p.width * p.height > Most) if (p.width > p.height * p.size.x / p.size.y) p.width /= 2; else p.height /= 2;

            // the masks of all tiles
            var all = new Dictionary<Tile, Camouflage.Places>(); var tiles = new Dictionary<Tile, List<int>>();
            foreach (MeshData skin in skins)
            {
                MeshData cut = Camouflage.Cut(skin, scale, false, tiles);
                foreach (var pair in tiles)
                {
                    Camouflage.Places places;
                    if (!all.TryGetValue(pair.Key, out places)) all[pair.Key] = places = new Camouflage.Places();
                    places.Add(cut, pair.Value, pair.Key, scale, toCraft);
                }
            }
            var masks = new Dictionary<Tile, byte[]>();
            foreach (var pair in all) { byte[] mask = Camouflage.Mask(kind, pair.Key, pair.Value, chips); if (mask != null) masks[pair.Key] = mask; }
            if (masks.Count == 0) return null;

            byte[] pixels = p.Blend(masks, paints, kind, worn);
            p.data = Pack(pixels, p.width, p.height);
            return p;
        }

        const float Rim = .01f;                                             // 4 cm more all round, so that no edge shows from afar
        const int Most = 1 << 22;
        static int Pixels(float pictures, int most) { int n = 64; while (n < most && n * 1.42f < pictures * WornSkin.Size) n *= 2; return n; }

        // ---- a wing's faces, apart

        static int Face(MeshData m, int i)                                  // 0 and 1: the two sides, 2: a blunt tip. As in Camouflage.Cut
        {
            Vector3 n = m.normals[m.triangles[i]] + m.normals[m.triangles[i + 1]] + m.normals[m.triangles[i + 2]];
            return Mathf.Abs(n.x) > 2.4f ? 2 : n.z > 0 ? 1 : 0;
        }

        // whole metres (a quarter of the 4 m picture), along the chord: the lines from nose to tail still meet at the leading edge
        static float[] Shifts(MeshData m, float scale)
        {
            float[] low = { 1e9f, 1e9f, 1e9f }, high = { -1e9f, -1e9f, -1e9f }, shift = new float[3];
            for (int i = 0; i + 2 < m.triangles.Count; i += 3)
            {
                int f = Face(m, i);
                for (int k = 0; k < 3; k++) { float v = m.uv[m.triangles[i + k]].y * scale; low[f] = Math.Min(low[f], v); high[f] = Math.Max(high[f], v); }
            }
            float top = -1e9f;
            for (int f = 0; f < 3; f++)
            {
                if (low[f] > high[f]) continue;
                if (top > -1e8f) shift[f] = Mathf.Max(0, Mathf.Ceil((top + .05f - low[f]) * 4) / 4) / scale;
                top = Math.Max(top, high[f] + shift[f] * scale);
            }
            return shift;
        }

        /// <summary>The same skin with each face's coordinates moved along by its shift. Corners that two faces share are doubled.</summary>
        public static MeshData Unwrap(MeshData m, float[] shift)
        {
            var to = new MeshData(); var known = new Dictionary<int, int>();
            for (int i = 0; i + 2 < m.triangles.Count; i += 3)
            {
                int f = Face(m, i);
                for (int k = 0; k < 3; k++)
                {
                    int v = m.triangles[i + k], at;
                    if (!known.TryGetValue(v * 3 + f, out at))
                    {
                        known[v * 3 + f] = at = to.vertices.Count;
                        to.vertices.Add(m.vertices[v]); to.normals.Add(m.normals[v]); to.tangents.Add(m.tangents[v]); to.uv.Add(new Vector2(m.uv[v].x, m.uv[v].y + shift[f]));
                    }
                    to.triangles.Add(at);
                }
            }
            return to;
        }

        // ---- the colors

        // the picture's mean brightness under each paint, measured on the worn skin (skin_paint.py)
        static readonly Vector3 normDisruptive = new Vector3(.878f, .897f, .887f), normMottle = new Vector3(.867f, .934f, .913f);

        [ThreadStatic] static byte[] room;                                  // used again and again: 8 MB of litter for each part would make the game stop to clean up
        byte[] Blend(Dictionary<Tile, byte[]> masks, Paints paints, int kind, WornSkin worn)
        {
            const int S = Camouflage.Size;
            if (room == null || room.Length < width * height * 4) room = new byte[width * height * 4];
            byte[] to = room; Vector3 norm = kind == Camouflage.Mottle ? normMottle : normDisruptive;
            int level = worn.LevelFor(Mathf.Max(width / size.x, height / size.y)), W = WornSkin.Size >> level; byte[] skin = worn.Level(level);
            Vector4 A = paints.main, B = paints.second, C = paints.detail;
            // along a row: the same for all rows
            var tileU = new int[width]; var mx = new int[width]; var mt = new int[width]; var sx0 = new int[width]; var sx1 = new int[width]; var st = new int[width];
            for (int x = 0; x < width; x++) Along(from.x + (x + .5f) / width * size.x, W, out tileU[x], out mx[x], out mt[x], out sx0[x], out sx1[x], out st[x]);
            for (int y = 0; y < height; y++)
            {
                int v, my, ny, sy0, sy1, ty; Along(from.y + (y + .5f) / height * size.y, W, out v, out my, out ny, out sy0, out sy1, out ty); sy0 *= W; sy1 *= W;
                int last = int.MinValue, o = y * width * 4; byte[] mask = null; bool isLeft = false, isRight = false; int row0 = 0, row1 = 0;
                for (int x = 0; x < width; x++, o += 4)
                {
                    if (tileU[x] != last)
                    {
                        last = tileU[x]; int du, dv; mask = Near(masks, last, v, out du, out dv);
                        isLeft = du < 0; isRight = du > 0;                  // the tile taken lies to the left or right of where we are, or above or below: its edge goes on
                        row0 = dv < 0 ? S - 1 : dv > 0 ? 0 : my; row1 = Math.Min(S - 1, dv == 0 ? row0 + 1 : row0); row0 *= S; row1 *= S;
                    }
                    int x0 = isLeft ? S - 1 : isRight ? 0 : mx[x], x1 = Math.Min(S - 1, x0 + 1), fx = mt[x], fy = ny;
                    int a = (row0 + x0) * 3, b = (row0 + x1) * 3, c = (row1 + x0) * 3, d = (row1 + x1) * 3;
                    int w0 = (256 - fx) * (256 - fy), w1 = fx * (256 - fy), w2 = (256 - fx) * fy, w3 = fx * fy;
                    float m0 = (mask[a] * w0 + mask[b] * w1 + mask[c] * w2 + mask[d] * w3) * Unit, m1 = (mask[a + 1] * w0 + mask[b + 1] * w1 + mask[c + 1] * w2 + mask[d + 1] * w3) * Unit,
                          m2 = (mask[a + 2] * w0 + mask[b + 2] * w1 + mask[c + 2] * w2 + mask[d + 2] * w3) * Unit;
                    fx = st[x]; fy = ty; w0 = (256 - fx) * (256 - fy); w1 = fx * (256 - fy); w2 = (256 - fx) * fy; w3 = fx * fy;
                    a = (sy0 + sx0[x]) * 4; b = (sy0 + sx1[x]) * 4; c = (sy1 + sx0[x]) * 4; d = (sy1 + sx1[x]) * 4;
                    float r = (skin[a] * w0 + skin[b] * w1 + skin[c] * w2 + skin[d] * w3) * Unit, g = (skin[a + 1] * w0 + skin[b + 1] * w1 + skin[c + 1] * w2 + skin[d + 1] * w3) * Unit,
                          l = (skin[a + 2] * w0 + skin[b + 2] * w1 + skin[c + 2] * w2 + skin[d + 2] * w3) * Unit, shine = (skin[a + 3] * w0 + skin[b + 3] * w1 + skin[c + 3] * w2 + skin[d + 3] * w3) * Unit;
                    float sum = m0 + m1 + m2, rest = sum < 1 ? 1 - sum : 0;
                    float line = 1 + (.22f * r + .707f * g + .071f * l - (m0 * norm.x + m1 * norm.y + m2 * norm.z)) * (1 - rest) * (m0 * paints.lines.x + m1 * paints.lines.y + m2 * paints.lines.z);
                    to[o] = Byte((m0 * A.x + m1 * B.x + m2 * C.x) * line + rest * r);
                    to[o + 1] = Byte((m0 * A.y + m1 * B.y + m2 * C.y) * line + rest * g);
                    to[o + 2] = Byte((m0 * A.z + m1 * B.z + m2 * C.z) * line + rest * l);
                    to[o + 3] = Byte(shine * ((m0 * A.w + m1 * B.w + m2 * C.w) * 6.25f + rest));       // .16 leaves it as it is
                }
            }
            return to;
        }
        const float Unit = 1 / (255f * 65536);
        static byte Byte(float f) { return f <= 0 ? (byte)0 : f >= 1 ? (byte)255 : (byte)(f * 255 + .5f); }

        // one place along the pictures: its tile, the mask's pixel there and the share of the next one, and the same for the worn skin, which goes on over the edge
        static void Along(float at, int skinSize, out int tile, out int pixel, out int next, out int skin0, out int skin1, out int skinNext)
        {
            tile = Mathf.FloorToInt(at); float f = at - tile, m = Mathf.Clamp(f * Camouflage.Size - .5f, 0, Camouflage.Size - 1);
            pixel = (int)m; next = (int)((m - pixel) * 256);
            float s = f * skinSize - .5f; if (s < 0) s += skinSize;
            skin0 = Math.Min(skinSize - 1, (int)s); skinNext = Math.Max(0, Math.Min(256, (int)((s - skin0) * 256))); skin1 = skin0 + 1 == skinSize ? 0 : skin0 + 1;
        }

        // the mask of this tile, or of the nearest that the part has
        static byte[] Near(Dictionary<Tile, byte[]> masks, int u, int v, out int du, out int dv)
        {
            byte[] found; du = dv = 0;
            if (masks.TryGetValue(new Tile { u = u, v = v }, out found)) return found;
            int best = int.MaxValue;
            foreach (var pair in masks) { int x = pair.Key.u - u, y = pair.Key.v - v, far = x * x + y * y; if (far < best) { best = far; du = x; dv = y; found = pair.Value; } }
            return found;
        }

        // ---- packing: DXT5, blocks of 4 x 4 pixels in 16 bytes

        static byte[] Pack(byte[] pixels, int width, int height)
        {
            int all = 0;
            for (int w = width, h = height; ; w = Math.Max(1, w / 2), h = Math.Max(1, h / 2)) { all += (w + 3) / 4 * ((h + 3) / 4) * 16; if (w == 1 && h == 1) break; }
            var to = new byte[all]; int at = 0; var p = new int[64];
            for (int w = width, h = height; ;)
            {
                for (int by = 0; by < h; by += 4)
                    for (int bx = 0; bx < w; bx += 4, at += 16)
                    {
                        for (int i = 0; i < 16; i++)
                        {
                            int from = (Math.Min(h - 1, by + (i >> 2)) * w + Math.Min(w - 1, bx + (i & 3))) * 4;
                            p[i * 4] = pixels[from]; p[i * 4 + 1] = pixels[from + 1]; p[i * 4 + 2] = pixels[from + 2]; p[i * 4 + 3] = pixels[from + 3];
                        }
                        Block(p, to, at);
                    }
                if (w == 1 && h == 1) return to;
                pixels = WornSkin.Half(pixels, w, h); w = Math.Max(1, w / 2); h = Math.Max(1, h / 2);
            }
        }

        static void Block(int[] p, byte[] to, int at)
        {
            int r0 = 255, g0 = 255, b0 = 255, a0 = 255, r1 = 0, g1 = 0, b1 = 0, a1 = 0, mr = 0, mg = 0, mb = 0;
            for (int i = 0; i < 64; i += 4)
            {
                int r = p[i], g = p[i + 1], b = p[i + 2], a = p[i + 3]; mr += r; mg += g; mb += b;
                if (r < r0) r0 = r; if (r > r1) r1 = r; if (g < g0) g0 = g; if (g > g1) g1 = g; if (b < b0) b0 = b; if (b > b1) b1 = b; if (a < a0) a0 = a; if (a > a1) a1 = a;
            }
            // the shine: 8 steps from the highest to the lowest
            to[at] = (byte)a1; to[at + 1] = (byte)a0;
            if (a1 > a0)
            {
                ulong bits = 0; int span = a1 - a0;
                for (int i = 0; i < 16; i++) { int step = ((a1 - p[i * 4 + 3]) * 14 + span) / (2 * span); bits |= (ulong)(step == 0 ? 0 : step == 7 ? 1 : step + 1) << 3 * i; }
                for (int i = 0; i < 6; i++) to[at + 2 + i] = (byte)(bits >> 8 * i);
            }
            // the color: 4 steps between two corners of the box around all 16. Which corners: red and blue may fall where green rises (brown to green)
            mr >>= 4; mg >>= 4; mb >>= 4; int rg = 0, bg = 0;
            for (int i = 0; i < 64; i += 4) { int g = p[i + 1] - mg; rg += (p[i] - mr) * g; bg += (p[i + 2] - mb) * g; }
            if (g1 - g0 < 3 && r1 - r0 > g1 - g0) { rg = 1; bg = 0; for (int i = 0; i < 64; i += 4) bg += (p[i] - mr) * (p[i + 2] - mb); }
            int ir = r1 - r0 >> 4, ig = g1 - g0 >> 4, ib = b1 - b0 >> 4; r0 += ir; r1 -= ir; g0 += ig; g1 -= ig; b0 += ib; b1 -= ib;
            if (rg < 0) { int t = r0; r0 = r1; r1 = t; }
            if (bg < 0) { int t = b0; b0 = b1; b1 = t; }
            int high = To565(r1, g1, b1), low = To565(r0, g0, b0);
            if (high < low) { int t = high; high = low; low = t; }
            to[at + 8] = (byte)high; to[at + 9] = (byte)(high >> 8); to[at + 10] = (byte)low; to[at + 11] = (byte)(low >> 8);
            if (high == low) return;
            r1 = From5(high >> 11); g1 = From6(high >> 5 & 63); b1 = From5(high & 31); r0 = From5(low >> 11); g0 = From6(low >> 5 & 63); b0 = From5(low & 31);
            int dr = r0 - r1, dg = g0 - g1, db = b0 - b1, length = dr * dr + dg * dg + db * db;
            for (int i = 0; i < 16; i++)
            {
                int share = ((p[i * 4] - r1) * dr + (p[i * 4 + 1] - g1) * dg + (p[i * 4 + 2] - b1) * db) * 6, step = share <= length ? 0 : share <= 3 * length ? 2 : share <= 5 * length ? 3 : 1;
                to[at + 12 + (i >> 2)] |= (byte)(step << (i & 3) * 2);
            }
        }
        static int To565(int r, int g, int b) { return (r * 31 + 127) / 255 << 11 | (g * 63 + 127) / 255 << 5 | (b * 31 + 127) / 255; }
        static int From5(int v) { return v << 3 | v >> 2; }
        static int From6(int v) { return v << 2 | v >> 4; }
    }
}
