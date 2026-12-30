// The faces and needles of one cockpit as one mesh. Nothing here needs a running KSP, so tests/PanelTests.cs can run it.
// Dials/dials.cfg (written by toolkit/dials.py) says where the dials are and what each face carries. Plane measures: x to the right, y up, 1 = the edge of the painted dial.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>What the instruments show, in m, s, degrees and fractions.</summary>
    public class Readings
    {
        public float airspeed, altitude, climb, heading, turn, slip, fuel, volts, oxygen, clock, pitch;
        public Vector2 sky = Vector2.up;                                                // where up is, seen on the panel: x to the right, y to the roof
        public float[] power = { 0f }, revs = { 0f }, heat = { 15f }, oil = { 0f };     // per engine, from left to right: power and speed as fractions, °C, oil pressure 0 to 1
        public float fullRevs = 3000f;

        /// <summary>i of n = which of several dials of this kind: they share the engines among them from left to right.</summary>
        public float Get(string source, int i, int n)
        {
            switch (source)
            {
                case "airspeed": return airspeed;
                case "altitude": return altitude;
                case "climb": return climb;
                case "heading": return heading;
                case "turn": return turn;
                case "slip": return slip;
                case "fuel": return fuel;
                case "volts": return volts;
                case "oxygen": return oxygen;
                case "clock": return clock;
                case "pitch": return pitch;
                case "rpm": return Of(revs, i, n) * fullRevs;
                case "boost": return Of(revs, i, n) <= 0.01f ? 0f : Mathf.Lerp(-6f, 15f, Of(power, i, n));             // lb/sq in over the outside air
                case "pressure": return Of(revs, i, n) <= 0.01f ? 1f : Mathf.Lerp(0.7f, 1.42f, Of(power, i, n));       // ata
                case "coolant": return Of(heat, i, n);
                case "cylinder": return Of(heat, i, n) * 2f;                            // an air-cooled engine runs hotter
                case "exhaust": return Of(heat, i, n) + (Of(revs, i, n) <= 0.05f ? 0f : 330f + 230f * Of(power, i, n));
                case "power": return Of(power, i, n);
                case "oilpress": return Of(oil, i, n);
            }
            throw new ArgumentException("no reading " + source);
        }
        static float Of(float[] all, int i, int n)
        {
            if (all.Length == 0) return 0f;
            if (n > 1) return all[Mathf.Clamp(i * all.Length / n, 0, all.Length - 1)];
            float sum = 0f;                                                             // a single dial shows the mean of all engines
            foreach (float f in all) sum += f;
            return sum / all.Length;
        }
    }

    /// <summary>All faces: where each lies on the picture, and what moves on it.</summary>
    public class DialFaces
    {
        public string texture;
        public class Face { public Vector3 place; public readonly List<string[]> parts = new List<string[]>(); }        // place = middle and half width on the picture
        public readonly Dictionary<string, Vector2> colours = new Dictionary<string, Vector2>();
        public readonly Dictionary<string, Face> all = new Dictionary<string, Face>();
        public void Colour(string line) { string[] p = Panel.Split(line); colours[p[0]] = new Vector2(Panel.Number(p[1]), Panel.Number(p[2])); }
        public void Add(string name, string place, IEnumerable<string> parts)
        {
            Face f = new Face { place = Panel.Vec(Panel.Split(place), 0) };
            foreach (string p in parts) f.parts.Add(Panel.Split(p));
            all[name] = f;
        }
    }

    public class Panel
    {
        const float Over = 0.0012f, Step = 0.0006f;                                     // metres in front of the painted dial, and between one layer and the next; the rims stand out 6 mm
        const int Round = 32, Arc = 20;

        public Vector3[] vertices;
        public Vector3[] normals;
        public Vector2[] uv;
        public int[] triangles;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
        readonly List<Vector2> u = new List<Vector2>();
        readonly List<int> t = new List<int>();
        readonly List<Action<Readings>> moves = new List<Action<Readings>>();
        readonly DialFaces faces;

        class Dial { public Vector3 middle, right, up, front; public float r; public int i, n; }

        public static string[] Split(string line) { string[] p = line.Split(','); for (int i = 0; i < p.Length; i++) p[i] = p[i].Trim(); return p; }
        public static float Number(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        /// <summary>A dial: face, middle, right, up, radius, i, n.</summary>
        public Panel(DialFaces faces, IEnumerable<string> dials)
        {
            this.faces = faces;
            foreach (string line in dials)
            {
                string[] p = Split(line);
                Dial d = new Dial { middle = Vec(p, 1), right = Vec(p, 4), up = Vec(p, 7), r = Number(p[10]), i = (int)Number(p[11]), n = (int)Number(p[12]) };
                d.front = -Vector3.Cross(d.right, d.up);                                // towards the eye; Unity's axes are left-handed
                Build(p[0], d);
            }
            vertices = v.ToArray(); normals = n.ToArray(); uv = u.ToArray(); triangles = t.ToArray();
        }
        public static Vector3 Vec(string[] p, int i) { return new Vector3(Number(p[i]), Number(p[i + 1]), Number(p[i + 2])); }

        public void Move(Readings now) { foreach (Action<Readings> m in moves) m(now); }

        static Vector2 At(float degrees, float length) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a) * length, Mathf.Cos(a) * length); }     // from the top, clockwise

        /// <summary>A convex shape, its corners clockwise as the pilot sees them.</summary>
        int Add(Dial d, int layer, Vector2[] shape, Func<Vector2, Vector2> picture)
        {
            int first = v.Count;
            foreach (Vector2 p in shape) { v.Add(Place(d, layer, p)); n.Add(d.front); u.Add(picture(p)); }
            for (int i = 1; i + 1 < shape.Length; i++) { t.Add(first); t.Add(first + i); t.Add(first + i + 1); }
            return first;
        }
        static Vector3 Place(Dial d, int layer, Vector2 p) { return d.middle + d.right * (p.x * d.r) + d.up * (p.y * d.r) + d.front * (Over + Step * layer); }
        void Set(Dial d, int layer, int first, Vector2[] shape) { for (int i = 0; i < shape.Length; i++) vertices[first + i] = Place(d, layer, shape[i]); }
        void Moving(Dial d, int layer, string colour, Func<Readings, Vector2[]> shape) { Moving(d, layer, Plain(colour), shape); }
        void Moving(Dial d, int layer, Func<Vector2, Vector2> picture, Func<Readings, Vector2[]> shape)
        {
            int first = Add(d, layer, shape(new Readings()), picture);
            moves.Add(now => Set(d, layer, first, shape(now)));
        }
        Func<Vector2, Vector2> Plain(string colour) { Vector2 c = faces.colours[colour]; return p => c; }
        static Func<Vector2, Vector2> Cell(Vector3 at) { return p => new Vector2(at.x + at.z * p.x, at.y + at.z * p.y); }

        static Vector2[] Disc(Vector2 middle, float r, int corners, float turned = 0f)
        {
            Vector2[] p = new Vector2[corners];
            for (int i = 0; i < corners; i++) p[i] = middle + At(turned + 360f * i / corners, r);
            return p;
        }
        static Vector2[] Hand(float angle, float length, float width, float tail)
        {
            Vector2 a = At(angle, 1f), s = new Vector2(a.y, -a.x);
            return new[] { a * length, a * (length * 0.55f) + s * width, -a * tail + s * (width * 0.8f), -a * tail - s * (width * 0.8f), a * (length * 0.55f) - s * width };
        }
        static Vector2[] Bar(Vector2 a, Vector2 b, float width)
        {
            Vector2 along = (b - a).normalized, s = new Vector2(along.y, -along.x) * (width / 2f);
            return new[] { b - s, b + s, a + s, a - s };
        }

        void Build(string kind, Dial d)
        {
            DialFaces.Face face;
            if (!faces.all.TryGetValue(kind, out face)) throw new ArgumentException("no face " + kind);
            Add(d, 0, Disc(Vector2.zero, 0.995f, Round), Cell(face.place));
            int layer = 1;
            foreach (string[] part in face.parts)
            {
                Func<int, float> f = i => Number(part[i]);
                int on = layer;
                string source = part[1];
                switch (part[0])
                {
                    case "hand":
                        {
                            float v0 = f(2), v1 = f(3), a0 = f(4), a1 = f(5), l = f(6), w = f(7), tail = f(8);
                            Moving(d, on, "needle", now => Hand(Mathf.Lerp(a0, a1, (now.Get(source, d.i, d.n) - v0) / (v1 - v0)), l, w, tail));
                            break;
                        }
                    case "round":
                        {
                            float turn = f(2), l = f(3), w = f(4), tail = f(5);
                            Moving(d, on, "needle", now => Hand(360f * Mathf.Repeat(Mathf.Max(0f, now.Get(source, 0, 1)) / turn, 1f), l, w, tail));
                            break;
                        }
                    case "slide":
                        {
                            float v0 = f(2), v1 = f(3), a0 = f(4), a1 = f(5), at = f(6), r = f(7);
                            Moving(d, on, part[8], now => Disc(At(Mathf.Lerp(a0, a1, (now.Get(source, 0, 1) - v0) / (v1 - v0)), at), r, 12));
                            break;
                        }
                    case "card":
                        {
                            float r = f(2); Func<Vector2, Vector2> cell = Cell(Vec(part, 3));
                            int first = Add(d, on, Disc(Vector2.zero, r, Round), cell);
                            moves.Add(now => Set(d, on, first, Disc(Vector2.zero, r, Round, -now.heading)));
                            break;
                        }
                    case "horizon":
                        {
                            float r = f(1), per = f(2);
                            Moving(d, on, "sky", now => Segment(now, r, per, false));
                            Moving(d, on, "ground", now => Segment(now, r, per, true));
                            Moving(d, ++layer, "needle", now => { Vector2[] s = Segment(now, r, per, false); return Bar(s[0], s[Arc] + At(Tilt(now) + 90f, 1e-4f), 0.03f); });
                            break;
                        }
                    case "pointer": { float r = f(1), l = f(2); Moving(d, on, "gold", now => { float a = Tilt(now); return new[] { At(a, r - 0.01f), At(a + 5f, r - l), At(a - 5f, r - l) }; }); break; }
                    case "wings":
                        {
                            float r = f(1), w = f(2) * 2f; Func<Vector2, Vector2> c = Plain(part[3]); Vector2 dip = new Vector2(0f, -0.14f), a = new Vector2(0.17f, 0f), e = new Vector2(r, 0f);
                            Add(d, on, Bar(-e, -a, w), c); Add(d, on, Bar(-a, dip, w), c); Add(d, on, Bar(dip, a, w), c); Add(d, on, Bar(a, e, w), c);
                            break;
                        }
                    case "line": Add(d, on, Bar(At(f(1), f(2)), At(f(3), f(4)), f(5) * 2f), Plain(part[6])); break;
                    case "disc": Add(d, on, Disc(new Vector2(f(1), f(2)), f(3), 12), Plain(part[4])); break;
                    case "aeroplane":
                        {
                            float s = f(1); Func<Vector2, Vector2> c = Plain("needle");
                            foreach (float[] q in new[] { new[] { 0f, 1f, 0.11f, 0.4f, 0.08f, -0.75f, -0.08f, -0.75f, -0.11f, 0.4f }, new[] { 0f, 0.32f, 0.72f, 0f, 0.72f, -0.08f, -0.72f, -0.08f, -0.72f, 0f }, new[] { 0f, -0.5f, 0.3f, -0.72f, 0.3f, -0.8f, -0.3f, -0.8f, -0.3f, -0.72f } })
                            { Vector2[] p = new Vector2[q.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(q[2 * i], q[2 * i + 1]) * s; Add(d, on, p, c); }
                            break;
                        }
                    default: throw new ArgumentException("no part " + part[0]);
                }
                layer++;
            }
        }
        static float Tilt(Readings now) { return Mathf.Atan2(now.sky.x, now.sky.y) * Mathf.Rad2Deg; }
        /// <summary>The part of a round window on one side of the horizon; its first and last corner are the ends of the horizon.</summary>
        static Vector2[] Segment(Readings now, float r, float perDegree, bool ground)
        {
            float half = Mathf.Acos(Mathf.Clamp(-now.pitch * perDegree / r, -0.999f, 0.999f)) * Mathf.Rad2Deg, tilt = Tilt(now);
            float a = ground ? tilt + half : tilt - half, b = ground ? tilt + 360f - half : tilt + half;
            Vector2[] p = new Vector2[Arc + 1];
            for (int i = 0; i <= Arc; i++) p[i] = At(Mathf.Lerp(a, b, i / (float)Arc), r);
            return p;
        }
    }
}
