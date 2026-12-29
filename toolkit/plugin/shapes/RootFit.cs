// The wing's root cut to the shape of the part it is attached to. Every point of the root rib goes along the wing's own surface, inwards or outwards, until it
// lies just under that part's skin: the seam is then where the two surfaces meet. Plain mathematics, testable without KSP; WingRoot.cs brings the part's meshes.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>How far out from the plain root the skin begins (metres, below 0: further in), at places along the chord, on either side.</summary>
    public class RootFit
    {
        public readonly List<float> at = new List<float>(), top = new List<float>(), bottom = new List<float>();
        public const float Sink = .01f;                         // so far under the other part's skin, so that no gap shows between two points

        public float Depth(float x, bool upper)
        {
            List<float> v = upper ? top : bottom;
            int j = 0, last = at.Count - 1;
            while (j < last - 1 && x > at[j + 1]) j++;
            return Mathf.Lerp(v[j], v[j + 1], (x - at[j]) / (at[j + 1] - at[j]));
        }

        public override string ToString()
        {
            var text = new List<string>();
            for (int i = 0; i < at.Count; i++) text.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.#####},{1:0.####},{2:0.####}", at[i], top[i], bottom[i]));
            return string.Join(";", text.ToArray());
        }

        /// <summary>Null for a plain root, and for text that makes no sense.</summary>
        public static RootFit Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var fit = new RootFit();
            foreach (string one in text.Split(';'))
            {
                string[] n = one.Split(',');
                var f = new float[3];
                if (n.Length != 3) return null;
                for (int i = 0; i < 3; i++) if (!float.TryParse(n[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) || !(Mathf.Abs(f[i]) < 100)) return null;
                if (fit.at.Count > 0 && f[0] <= fit.at[fit.at.Count - 1]) return null;
                fit.at.Add(f[0]); fit.top.Add(f[1]); fit.bottom.Add(f[2]);
            }
            return fit.at.Count < 2 ? null : fit;
        }

        /// <summary>The same as the other one, to within a millimetre?</summary>
        public bool Like(RootFit other)
        {
            if (other == null || other.at.Count != at.Count) return false;
            for (int i = 0; i < at.Count; i++) if (Mathf.Abs(at[i] - other.at[i]) > 1e-4f || Mathf.Abs(top[i] - other.top[i]) > .001f || Mathf.Abs(bottom[i] - other.bottom[i]) > .001f) return false;
            return true;
        }

        /// <summary>Fits the wing to these surfaces. deepest: where to stop on the way in (below 0). middle: a point that passes above or below the part goes
        /// that far, so that the two halves of a low wing meet; otherwise it does as its neighbours do. Null if the wing touches nothing.</summary>
        public static RootFit To(WingShape wing, RootSkin skin, float deepest, bool middle)
        {
            wing.Ready();
            float[] x = wing.Places;
            int n = x.Length, count = 2 * n - 1;                // once round: tail over the top to the nose and back, and the places halfway between
            float most = Mathf.Min(wing.MostTrim, Mathf.Max(0, skin.most.x + .02f));
            var depth = new float[2 * count - 1]; var hit = new bool[2 * count - 1];
            bool any = false;
            for (int i = 0; i < depth.Length; i++)
            {
                float place = i % 2 == 0 ? x[Mathf.Abs(i / 2 - (n - 1))] : (x[Mathf.Abs(i / 2 - (n - 1))] + x[Mathf.Abs(i / 2 + 1 - (n - 1))]) / 2;
                bool upper = i <= count - 1;
                float found; Vector3 at0 = wing.OnSkin(0, place, upper);
                hit[i] = Find(wing, skin, place, upper, most, deepest, out found);
                if (!hit[i] && middle && at0.y > skin.least.y && at0.y < skin.most.y) { hit[i] = true; found = deepest; }
                else if (hit[i]) any = true;
                depth[i] = Mathf.Max(found, deepest);
            }
            if (!any) return null;
            // past the end of the other part: as the nearest point that meets it
            for (int i = 0; i < depth.Length; i++)
            {
                if (hit[i]) continue;
                for (int far = 1; far < depth.Length; far++)
                {
                    int a = i - far, b = i + far;
                    if (a >= 0 && hit[a]) { depth[i] = depth[a]; break; }
                    if (b < depth.Length && hit[b]) { depth[i] = depth[b]; break; }
                }
            }
            // the edge runs straight from point to point: where the skin lies deeper in between, both go further in
            var final = new float[count];
            for (int i = 0; i < count; i++) final[i] = depth[2 * i];
            for (int i = 0; i + 1 < count; i++)
            {
                float lack = (depth[2 * i] + depth[2 * i + 2]) / 2 - depth[2 * i + 1];
                if (lack <= 0) continue;
                final[i] = Mathf.Min(final[i], depth[2 * i] - lack); final[i + 1] = Mathf.Min(final[i + 1], depth[2 * i + 2] - lack);
            }
            var fit = new RootFit();
            for (int j = 0; j < n; j++)
            {
                fit.at.Add(x[j]);
                fit.top.Add(Mathf.Max(final[n - 1 - j], deepest)); fit.bottom.Add(Mathf.Max(final[n - 1 + j], deepest));
            }
            return fit;
        }

        // from outside along the wing's surface to the other part's skin
        static bool Find(WingShape wing, RootSkin skin, float x, bool upper, float most, float deepest, out float depth)
        {
            const int steps = 6;
            float span = wing.span;
            Vector3 from = wing.OnSkin(most / span, x, upper);
            for (int k = 1; k <= steps + 1; k++)
            {
                float to = k > steps ? deepest : most * (steps - k) / steps;
                if (k <= steps && most <= 0) continue;
                Vector3 next = wing.OnSkin(to / span, x, upper);
                float share; bool outside;
                if (skin.Meets(from, next, out share, out outside))
                {
                    // the inside of a skin first: the wing is still in there at the furthest place it can be cut
                    depth = outside ? Mathf.Lerp(from.x, next.x, share) - Sink : most;
                    return true;
                }
                from = next;
            }
            depth = 0;
            return false;
        }
    }

    /// <summary>Triangles of the parts to fit to, in the wing's frame. Seen from outside their corners run clockwise, as Unity has them.</summary>
    public class RootSkin
    {
        readonly List<Vector3> a = new List<Vector3>(), ab = new List<Vector3>(), ac = new List<Vector3>();
        public Vector3 least = Vector3.one * 1e9f, most = Vector3.one * -1e9f;
        public int Count { get { return a.Count; } }

        public void Add(Vector3 p, Vector3 q, Vector3 r)
        {
            a.Add(p); ab.Add(q - p); ac.Add(r - p);
            least = Vector3.Min(least, Vector3.Min(p, Vector3.Min(q, r))); most = Vector3.Max(most, Vector3.Max(p, Vector3.Max(q, r)));
        }

        /// <summary>The first triangle on the way. outside: it was met from its outer side.</summary>
        public bool Meets(Vector3 from, Vector3 to, out float share, out bool outside)
        {
            Vector3 way = to - from; float length = Mathf.Max(way.magnitude, 1e-6f), close = .001f / length;
            share = 2; outside = false;
            float lowY = Mathf.Min(from.y, to.y), highY = Mathf.Max(from.y, to.y), lowZ = Mathf.Min(from.z, to.z), highZ = Mathf.Max(from.z, to.z);
            for (int i = 0; i < a.Count; i++)
            {
                Vector3 p = a[i], u = ab[i], v = ac[i];
                if (p.y + Mathf.Max(0, Mathf.Max(u.y, v.y)) < lowY || p.y + Mathf.Min(0, Mathf.Min(u.y, v.y)) > highY || p.z + Mathf.Max(0, Mathf.Max(u.z, v.z)) < lowZ || p.z + Mathf.Min(0, Mathf.Min(u.z, v.z)) > highZ) continue;
                Vector3 h = Vector3.Cross(way, v); float det = Vector3.Dot(u, h);
                if (Mathf.Abs(det) < 1e-12f) continue;
                Vector3 s = from - p; float m = Vector3.Dot(s, h) / det;
                if (m < -1e-4f || m > 1.0001f) continue;
                Vector3 q = Vector3.Cross(s, u); float n = Vector3.Dot(way, q) / det;
                if (n < -1e-4f || m + n > 1.0001f) continue;
                float t = Vector3.Dot(v, q) / det;
                if (t < 0 || t > 1) continue;
                bool outer = det > 0;                           // Cross(ab, ac) looks out of the part, against the way
                // of a sheet with two sides the outer one counts
                if (t < share - close || t < share + close && outer && !outside) { share = t; outside = outer; }
            }
            return share <= 1;
        }
    }
}
