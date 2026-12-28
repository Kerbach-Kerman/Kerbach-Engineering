// Bends an engine's cowling so that it runs into the outline of the part behind it instead of ending in a circle.
// Plain mathematics, no calls into the running game: the tests and the preview use it outside KSP.
// Everything is in the engine part's own axes: y along the engine, the joint a plane of constant y, the cowling in front of it (towards +y).
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>The distance from the joint's middle to the outline, in Count directions; direction 0 is +x, a quarter of the way round is +z.</summary>
    public class Radii
    {
        public const int Count = 96;
        public readonly float[] r = new float[Count];

        /// <summary>Of the string round a cloud of points measured from the joint's middle. Null if the middle is not inside it.</summary>
        public static Radii Of(List<Vector2> cloud)
        {
            List<Vector2> hull = Outline.Hull(cloud);
            if (hull.Count < 3) return null;
            var found = new Radii();
            for (int i = 0; i < Count; i++)
            {
                float a = 2 * Mathf.PI * i / Count;
                Vector2 way = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float least = float.MaxValue;
                for (int k = 0; k < hull.Count; k++)            // anticlockwise, so every side has the inside on its left
                {
                    Vector2 p = hull[k], side = hull[(k + 1) % hull.Count] - p, outward = new Vector2(side.y, -side.x).normalized;
                    if (side.sqrMagnitude < 1e-8f) continue;            // two points in nearly the same place
                    float gap = Vector2.Dot(p, outward), speed = Vector2.Dot(way, outward);
                    if (gap < .02f) return null;
                    if (speed > 1e-6f) least = Mathf.Min(least, gap / speed);
                }
                found.r[i] = least;
            }
            return found;
        }

        public float At(float angle)
        {
            float f = angle / (2 * Mathf.PI) * Count;
            int i = Mathf.FloorToInt(f);
            float t = f - i;
            return r[((i % Count) + Count) % Count] * (1 - t) + r[(((i + 1) % Count) + Count) % Count] * t;
        }

        /// <summary>Millimetres, with commas between: this is what a craft file keeps.</summary>
        public override string ToString()
        {
            var text = new string[Count];
            for (int i = 0; i < Count; i++) text[i] = Mathf.RoundToInt(r[i] * 1000).ToString(CultureInfo.InvariantCulture);
            return string.Join(",", text);
        }

        public static Radii Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] parts = text.Split(',');
            if (parts.Length != Count) return null;
            var found = new Radii();
            for (int i = 0; i < Count; i++)
            {
                int mm;
                if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out mm) || mm < 10 || mm > 20000) return null;
                found.r[i] = mm / 1000f;
            }
            return found;
        }
    }

    public class CowlFit
    {
        public Vector3 joint;                       // middle of the flat end: the attachment node
        public Vector2 belly = new Vector2(0, -1);  // which way the belly is, as (x, z)
        public float sides = .85f, under = 1.6f;    // how far from the joint the change begins, on the sides and top and under the belly
        public float chin = 1;                      // 1 = the belly slopes evenly; more = it drops early, behind the spinner, like a Spitfire's (3)
        public Radii target;                        // null = as built

        readonly List<float> ringAt = new List<float>();        // distance from the joint, growing
        readonly List<Radii> rings = new List<Radii>();
        public bool Ready { get { return rings.Count >= 3; } }

        /// <summary>Reads the cowling's own skin. triangles: three corners each. Only the skin that hangs together with the edge at the joint
        /// counts, so an intake or a slot laid on it does not, but it moves along with the skin.</summary>
        public void Read(List<Vector3> triangles)
        {
            var number = new Dictionary<string, int>(); var points = new List<Vector3>(); var index = new int[triangles.Count];
            for (int i = 0; i < triangles.Count; i++)
            {
                Vector3 p = triangles[i];
                string key = Mathf.RoundToInt(p.x * 5000) + "," + Mathf.RoundToInt(p.y * 5000) + "," + Mathf.RoundToInt(p.z * 5000);
                if (!number.TryGetValue(key, out index[i])) { index[i] = number[key] = points.Count; points.Add(p); }
            }
            var group = new int[points.Count];
            for (int i = 0; i < group.Length; i++) group[i] = i;
            for (int i = 0; i + 2 < index.Length; i += 3)
                for (int k = 1; k < 3; k++) group[Root(group, index[i])] = Root(group, index[i + k]);
            var atJoint = new Dictionary<int, int>();
            int skin = -1;
            for (int i = 0; i < points.Count; i++)
            {
                if (Mathf.Abs(points[i].y - joint.y) > .002f) continue;
                int g = Root(group, i), n;
                atJoint.TryGetValue(g, out n);
                atJoint[g] = n + 1;
                if (skin < 0 || n + 1 > atJoint[skin]) skin = g;
            }
            ringAt.Clear(); rings.Clear();
            var row = new List<Vector3>();
            for (int i = 0; i < points.Count; i++) if (Root(group, i) == skin) row.Add(points[i]);
            row.Sort((p, q) => p.y.CompareTo(q.y));
            for (int i = 0; i < row.Count;)
            {
                var cloud = new List<Vector2>();
                float y = row[i].y;
                for (; i < row.Count && row[i].y - y < .001f; i++) cloud.Add(new Vector2(row[i].x - joint.x, row[i].z - joint.z));
                Radii ring = cloud.Count < 8 ? null : Radii.Of(cloud);
                if (ring == null) continue;
                ringAt.Add(y - joint.y); rings.Add(ring);
            }
        }

        static int Root(int[] group, int i)
        {
            while (group[i] != i) i = group[i] = group[group[i]];
            return i;
        }

        float Own(float d, float angle)
        {
            if (d <= ringAt[0]) return rings[0].At(angle);
            for (int i = 1; i < rings.Count; i++)
                if (d <= ringAt[i]) return Mathf.Lerp(rings[i - 1].At(angle), rings[i].At(angle), (d - ringAt[i - 1]) / (ringAt[i] - ringAt[i - 1]));
            return rings[rings.Count - 1].At(angle);
        }

        /// <summary>How far the skin moves outwards at this distance from the joint, in this direction.</summary>
        public float Shift(float d, float angle)
        {
            if (target == null || !Ready) return 0;
            float down = Mathf.Cos(angle) * belly.x + Mathf.Sin(angle) * belly.y;
            float w = Mathf.Clamp01((down - .05f) / .75f);
            w = w * w * (3 - 2 * w);
            return (1 - w) * Shift(d, angle, sides, 1) + w * Shift(d, angle, under, chin);
        }

        float Shift(float d, float angle, float reach, float fullness)
        {
            reach = Mathf.Min(reach, ringAt[ringAt.Count - 1]);
            if (d >= reach) return 0;
            float t = Mathf.Clamp01(1 - d / reach), from = Own(reach, angle), to = target.At(angle), whole = to - from;
            // a chin: most of the depth is reached early on, and the rest runs level into the part behind
            if (fullness > 1) return from + whole * (1 - Mathf.Pow(1 - t, fullness)) - Own(d, angle);
            // from the skin where the change begins, carrying on in its own direction, to the target: one smooth curve that ignores the flare between
            float ahead = Mathf.Min(reach + .1f, ringAt[ringAt.Count - 1]);
            float slope = ahead - reach < .02f ? whole : (from - Own(ahead, angle)) / (ahead - reach) * reach;
            slope = whole >= 0 ? Mathf.Clamp(slope, 0, 2 * whole) : Mathf.Clamp(slope, 2 * whole, 0);      // never past the target and back
            float t2 = t * t, t3 = t2 * t;
            return from + slope * (t3 - 2 * t2 + t) + whole * (3 * t2 - 2 * t3) + .5f * whole * (t3 - t2) - Own(d, angle);
        }

        public Vector3 Move(Vector3 p)
        {
            float x = p.x - joint.x, z = p.z - joint.z, r = Mathf.Sqrt(x * x + z * z);
            if (r < .001f) return p;
            float k = Mathf.Max(.001f, r + Shift(p.y - joint.y, Mathf.Atan2(z, x))) / r;
            return new Vector3(joint.x + x * k, p.y, joint.z + z * k);
        }

        /// <summary>A normal and a tangent at p after the move. The part of the mesh in front of the change keeps its own.</summary>
        public void Turn(Vector3 p, ref Vector3 normal, ref Vector3 tangent)
        {
            const float h = .004f;
            float y = Mathf.Max(p.y, joint.y + h);
            p.y = y;
            Vector3 a = (Move(p + new Vector3(h, 0, 0)) - Move(p - new Vector3(h, 0, 0))) / (2 * h);
            Vector3 b = (Move(p + new Vector3(0, h, 0)) - Move(p - new Vector3(0, h, 0))) / (2 * h);
            Vector3 c = (Move(p + new Vector3(0, 0, h)) - Move(p - new Vector3(0, 0, h))) / (2 * h);
            Vector3 n = normal.x * Vector3.Cross(b, c) + normal.y * Vector3.Cross(c, a) + normal.z * Vector3.Cross(a, b);
            Vector3 t = a * tangent.x + b * tangent.y + c * tangent.z;
            if (n.sqrMagnitude > 1e-12f) normal = n.normalized;
            t -= normal * Vector3.Dot(t, normal);
            if (t.sqrMagnitude > 1e-12f) tangent = t.normalized;
        }
    }
}
