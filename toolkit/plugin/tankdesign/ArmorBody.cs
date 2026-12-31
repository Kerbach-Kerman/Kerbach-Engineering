// A body made of plates: each plate is a plane, and the body is what lies behind all of them. So plates of any slope meet cleanly, and every body is convex, which
// BDArmory's hits and Unity's collision shapes need. Knows no tank. Axes as in MeshKit: x to the right, y up, z ahead, metres.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class ArmorBody
    {
        /// <summary>The body lies where Dot(n, p) is at most d. keep: its edges stay sharp; hidden: not drawn.</summary>
        public class Plate { public Vector3 n; public float d; public string tag; public bool keep, hidden; }

        public readonly List<Plate> plates = new List<Plate>();

        public ArmorBody Add(string tag, Vector3 way, Vector3 through, bool keep = false, bool hidden = false) { way = way.normalized; plates.Add(new Plate { n = way, d = Vector3.Dot(way, through), tag = tag, keep = keep, hidden = hidden }); return this; }

        static List<Vector3> Cut(List<Vector3> p, Plate by)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < p.Count; i++)
            {
                Vector3 a = p[i], b = p[(i + 1) % p.Count]; float x = by.d - Vector3.Dot(by.n, a), y = by.d - Vector3.Dot(by.n, b);
                if (x >= -1e-6f) o.Add(a); if (x > 1e-6f && y < -1e-6f || x < -1e-6f && y > 1e-6f) o.Add(a + (b - a) * (x / (x - y)));
            }
            return o;
        }

        /// <summary>The corners of one plate, anticlockwise seen from outside, or nothing if the others cut it away.</summary>
        public List<Vector3> Face(Plate q)
        {
            Vector3 a = Vector3.Cross(q.n, Mathf.Abs(q.n.y) < .9f ? Vector3.up : Vector3.forward).normalized, b = Vector3.Cross(q.n, a), m = q.n * q.d; const float Far = 30;
            var p = new List<Vector3> { m - a * Far - b * Far, m + a * Far - b * Far, m + a * Far + b * Far, m - a * Far + b * Far };
            foreach (Plate o in plates) { if (o == q) continue; if (Vector3.Dot(o.n, q.n) > .99999f && o.d >= q.d - 1e-5f) continue; p = Cut(p, o); if (p.Count < 3) return new List<Vector3>(); }
            var r = new List<Vector3>(); foreach (Vector3 c in p) if (r.Count == 0 || (c - r[r.Count - 1]).sqrMagnitude > 1e-8f) r.Add(c); while (r.Count > 1 && (r[0] - r[r.Count - 1]).sqrMagnitude <= 1e-8f) r.RemoveAt(r.Count - 1);
            return r.Count < 3 ? new List<Vector3>() : r;
        }

        /// <summary>Rounds the edges as if a ball of that radius had rolled along them: twice, each time with a plate that touches the ball. radius: of the edge between two plates, 0 = stays sharp.</summary>
        public void Round(System.Func<Plate, Plate, float> radius, int times = 2)
        {
            var sizes = new Dictionary<Plate, float>();
            for (int step = 0; step < times; step++)
            {
                var faces = plates.Select(q => new { q, p = Face(q) }).Where(f => f.p.Count > 2).ToList(); var add = new List<Plate>();
                for (int i = 0; i < faces.Count; i++) for (int j = i + 1; j < faces.Count; j++)
                {
                    Plate a = faces[i].q, b = faces[j].q; if (a.keep || b.keep) continue; float dot = Vector3.Dot(a.n, b.n); if (dot > .995f || dot < -.95f) continue;
                    var both = faces[i].p.Where(c => faces[j].p.Any(e => (c - e).sqrMagnitude < 1e-6f)).ToList(); if (both.Count < 2 || (both[0] - both[1]).sqrMagnitude < 1e-6f) continue;
                    float r, s; bool x = sizes.TryGetValue(a, out r), y = sizes.TryGetValue(b, out s); if (!x && !y) r = radius(a, b); else if (!x) r = s; else if (y) r = Mathf.Min(r, s); if (r <= 0) continue;
                    float half = Mathf.Cos(Mathf.Acos(Mathf.Clamp(dot, -1, 1)) / 2); Vector3 n = (a.n + b.n).normalized; float cut = r / half - r, d = Vector3.Dot(n, both[0]) - cut;
                    var made = new Plate { n = n, d = d, tag = Mathf.Abs(a.n.y) < Mathf.Abs(b.n.y) ? a.tag : b.tag }; add.Add(made); sizes[made] = r;
                }
                plates.AddRange(add);
            }
        }

        public List<Vector3> Corners()
        {
            var o = new List<Vector3>(); foreach (Plate q in plates) foreach (Vector3 c in Face(q)) if (!o.Any(e => (e - c).sqrMagnitude < 1e-5f)) o.Add(c); return o;
        }

        /// <summary>Draws it into the kit's painted skin.</summary>
        public void Draw(MeshKit kit) { foreach (Plate q in plates) { if (q.hidden) continue; List<Vector3> p = Face(q); if (p.Count > 2) kit.Paint(1, p.ToArray()); } }

        /// <summary>A block between two corners.</summary>
        public static ArmorBody Block(Vector3 least, Vector3 most) { return new ArmorBody().Add("", Vector3.right, most).Add("", Vector3.left, least).Add("", Vector3.up, most).Add("", Vector3.down, least).Add("", Vector3.forward, most).Add("", Vector3.back, least); }
    }
}
