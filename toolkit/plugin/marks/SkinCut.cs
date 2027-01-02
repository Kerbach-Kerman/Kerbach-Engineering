// Finds the visible skin under a hit and cuts out the piece that a mark covers. Without KSP, so tests/marks.sh can run it.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Marks
{
    /// <summary>One mark's own triangles, in the axes of the mesh it lies on.</summary>
    public class Patch
    {
        /// <summary>up: a metre out of the skin, for marks that lie on other marks.</summary>
        public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), up = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>();
    }

    /// <summary>A mesh kept ready for hits: copies of its lists, and a box round every triangle.</summary>
    public class SkinMesh
    {
        struct Box { public float x0, y0, z0, x1, y1, z1; }
        struct Corner { public Vector3 v, n; public float a, b, c; }           // a, b: across the mark; c: out of the skin; m

        public const float Lift = .003f;                                       // m above the skin
        public const int Most = 2500;                                          // triangles in one mark; beyond that a flat one is used
        readonly Vector3[] v, n; readonly int[] t; readonly Box[] box; readonly List<int> near = new List<int>(); List<Corner> one = new List<Corner>(12), two = new List<Corner>(12);
        public int Triangles { get { return t.Length / 3; } }
        public int Vertices { get { return v.Length; } }

        public SkinMesh(Vector3[] v, Vector3[] n, int[] t)
        {
            this.v = v; this.n = n.Length == v.Length ? n : null; this.t = t; box = new Box[t.Length / 3];
            for (int i = 0; i < box.Length; i++)
            {
                Vector3 a = v[t[3 * i]], b = v[t[3 * i + 1]], c = v[t[3 * i + 2]];
                box[i] = new Box { x0 = Math.Min(a.x, Math.Min(b.x, c.x)), y0 = Math.Min(a.y, Math.Min(b.y, c.y)), z0 = Math.Min(a.z, Math.Min(b.z, c.z)), x1 = Math.Max(a.x, Math.Max(b.x, c.x)), y1 = Math.Max(a.y, Math.Max(b.y, c.y)), z1 = Math.Max(a.z, Math.Max(b.z, c.z)) };
            }
        }

        // triangles whose box comes within r metres of a point of the world
        void Near(ref Matrix4x4 back, Vector3 at, float r)
        {
            Vector3 p = back.MultiplyPoint3x4(at); float x = r * Row(back.m00, back.m01, back.m02), y = r * Row(back.m10, back.m11, back.m12), z = r * Row(back.m20, back.m21, back.m22);
            float x0 = p.x - x, x1 = p.x + x, y0 = p.y - y, y1 = p.y + y, z0 = p.z - z, z1 = p.z + z; near.Clear();
            for (int i = 0; i < box.Length; i++) if (box[i].x1 >= x0 && box[i].x0 <= x1 && box[i].y1 >= y0 && box[i].y0 <= y1 && box[i].z1 >= z0 && box[i].z0 <= z1) near.Add(i);
        }
        static float Row(float a, float b, float c) { return Mathf.Sqrt(a * a + b * b + c * c); }

        // by hand, because Unity's own need the game. Turned: a normal, by the transposed matrix; with the matrix the other way round this carries it into the other axes, whatever the scale
        static bool Mirrored(ref Matrix4x4 m) { return m.m00 * (m.m11 * m.m22 - m.m12 * m.m21) - m.m01 * (m.m10 * m.m22 - m.m12 * m.m20) + m.m02 * (m.m10 * m.m21 - m.m11 * m.m20) < 0; }
        static Vector3 Turned(ref Matrix4x4 m, Vector3 n) { return new Vector3(m.m00 * n.x + m.m10 * n.y + m.m20 * n.z, m.m01 * n.x + m.m11 * n.y + m.m21 * n.z, m.m02 * n.x + m.m12 * n.y + m.m22 * n.z); }

        /// <summary>Where a shot flying along way through the point from meets the outside of this skin, at most far metres before or behind it. off: how far from that point; only a nearer place than off counts.</summary>
        public bool Meet(Matrix4x4 world, Matrix4x4 back, Vector3 from, Vector3 way, ref float off, out Vector3 at, out Vector3 normal)
        {
            at = normal = Vector3.zero; bool found = false; float turn = Mirrored(ref world) ? -1 : 1; Near(ref back, from, off);
            foreach (int i in near)
            {
                Vector3 a = world.MultiplyPoint3x4(v[t[3 * i]]) - from, e = world.MultiplyPoint3x4(v[t[3 * i + 1]]) - from - a, f = world.MultiplyPoint3x4(v[t[3 * i + 2]]) - from - a, m = Vector3.Cross(e, f) * turn;
                float k = Vector3.Dot(m, way); if (k >= 0) continue; float s = Vector3.Dot(a, m) / k; if (Mathf.Abs(s) >= off) continue;
                Vector3 q = way * s - a, c = Vector3.Cross(f, way); float z = Vector3.Dot(e, c); if (Mathf.Abs(z) < 1e-14f) continue;
                float u = Vector3.Dot(q, c) / z; if (u < -1e-4f || u > 1.0001f) continue;
                float w = Vector3.Dot(q, Vector3.Cross(e, way)) / Vector3.Dot(f, Vector3.Cross(e, way)); if (w < -1e-4f || u + w > 1.0001f) continue;
                off = Mathf.Abs(s); at = from + way * s; normal = m.normalized; found = true;
            }
            return found;
        }

        /// <summary>Cuts a square of the skin out round a point of the world. top: where the picture's upper edge points. uv: the picture's place on the sheet.</summary>
        public Patch Cut(Matrix4x4 world, Matrix4x4 back, Vector3 at, Vector3 normal, Vector3 top, float size, Rect uv, float lift = Lift)
        {
            Vector3 right = Vector3.Cross(top, normal).normalized, up = Vector3.Cross(normal, right); float h = size / 2, deep = Mathf.Max(.03f, size * .35f), turn = Mirrored(ref world) ? -1 : 1; Patch o = new Patch();
            Near(ref back, at, Mathf.Sqrt(2 * h * h + deep * deep));
            foreach (int i in near)
            {
                Vector3 a = world.MultiplyPoint3x4(v[t[3 * i]]) - at, b = world.MultiplyPoint3x4(v[t[3 * i + 1]]) - at, c = world.MultiplyPoint3x4(v[t[3 * i + 2]]) - at, m = Vector3.Cross(b - a, c - a) * turn;
                float f = Vector3.Dot(m, normal); if (f <= 0 || f * f < .0625f * m.sqrMagnitude) continue;       // more than 75 degrees away from the hit's own face
                one.Clear(); Add(a, t[3 * i], m, ref back, right, up, normal); Add(b, t[3 * i + 1], m, ref back, right, up, normal); Add(c, t[3 * i + 2], m, ref back, right, up, normal);
                for (int side = 0; side < 6 && one.Count > 2; side++) Slice(side, h, deep);
                if (one.Count < 3) continue; int s = o.v.Count; if (o.t.Count > 3 * Most) return null;
                foreach (Corner p in one)
                {
                    Vector3 w = p.n.normalized; o.v.Add(back.MultiplyPoint3x4(at + p.v + w * lift)); o.up.Add(back.MultiplyVector(w)); o.n.Add(Turned(ref world, w).normalized);
                    o.uv.Add(new Vector2(uv.x + uv.width * (p.a / size + .5f), uv.y + uv.height * (p.b / size + .5f)));
                }
                for (int k = 2; k < one.Count; k++) { o.t.Add(s); o.t.Add(s + k - 1); o.t.Add(s + k); }
            }
            return o.t.Count == 0 ? null : o;
        }

        void Add(Vector3 p, int i, Vector3 face, ref Matrix4x4 back, Vector3 right, Vector3 up, Vector3 normal)
        {
            one.Add(new Corner { v = p, n = n == null ? face.normalized : Turned(ref back, n[i]).normalized, a = Vector3.Dot(p, right), b = Vector3.Dot(p, up), c = Vector3.Dot(p, normal) });
        }

        static float Inside(ref Corner p, int side, float h, float deep) { switch (side) { case 0: return p.a + h; case 1: return h - p.a; case 2: return p.b + h; case 3: return h - p.b; case 4: return p.c + deep; default: return deep - p.c; } }

        void Slice(int side, float h, float deep)
        {
            two.Clear();
            for (int i = 0; i < one.Count; i++)
            {
                Corner x = one[i], y = one[(i + 1) % one.Count]; float d = Inside(ref x, side, h, deep), e = Inside(ref y, side, h, deep); if (d >= 0) two.Add(x); if (d >= 0 == e >= 0) continue;
                float f = d / (d - e); two.Add(new Corner { v = x.v + (y.v - x.v) * f, n = x.n + (y.n - x.n) * f, a = x.a + (y.a - x.a) * f, b = x.b + (y.b - x.b) * f, c = x.c + (y.c - x.c) * f });
            }
            var swap = one; one = two; two = swap;
        }

        /// <summary>A flat mark, for skin that can't be read.</summary>
        public static Patch Flat(Matrix4x4 back, Matrix4x4 world, Vector3 at, Vector3 normal, Vector3 top, float size, Rect uv)
        {
            Vector3 right = Vector3.Cross(top, normal).normalized * size / 2, up = Vector3.Cross(normal, right.normalized) * size / 2; var o = new Patch(); at += normal * Lift; Vector3 n = Turned(ref world, normal).normalized;
            foreach (Vector2 c in new[] { new Vector2(-1, -1), new Vector2(-1, 1), new Vector2(1, 1), new Vector2(1, -1) }) { o.v.Add(back.MultiplyPoint3x4(at + right * c.x + up * c.y)); o.up.Add(back.MultiplyVector(normal)); o.n.Add(n); o.uv.Add(new Vector2(uv.x + uv.width * (c.x + 1) / 2, uv.y + uv.height * (c.y + 1) / 2)); }
            o.t.AddRange(Mirrored(ref world) ? new[] { 0, 1, 2, 0, 2, 3 } : new[] { 0, 2, 1, 0, 3, 2 }); return o;
        }
    }
}
