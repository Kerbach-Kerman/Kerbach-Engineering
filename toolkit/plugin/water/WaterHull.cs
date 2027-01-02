// Water on a hull of any shape: floating, planing, slamming, friction, waves, drifting. Made for floats; meant for boats, submarines and swimming tanks too,
// so it knows nothing about any of them, nor about the running game: WaterHullTests.cs runs it without KSP. Numbers: WaterFigures.cs. In KSP: KerbachWater.cs.
//
// The hull is cut into strips along its length (y, forward). Each strip keeps its outline as loose pieces of line, taken from the hull's mesh. How much of it is
// under water at any height, roll and pitch follows from cutting those pieces at the surface, so buoyancy is exact for the shape, also upside down or sunk.
// Planing: a slice of water that stands still is pushed down by the bottom running over it. The force is how fast the water moving with the bottom grows.
// Units: metres, seconds, tonnes, kilonewtons.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Water
{
    /// <summary>How the hull lies and moves, in its own axes.</summary>
    public struct WaterState
    {
        public Vector3 up;                      // away from the planet, length 1
        public float height;                    // of the hull's origin over the water
        public Vector3 velocity, spin;          // of the origin, and radians per second
        public float gravity, density;          // m/s2, t/m3
        public float step, mass;                // seconds this force will act; tonnes of the whole craft, to keep one blow from throwing it back
    }

    public class WaterForce
    {
        public Vector3 force, torque;           // kN, and kNm about the hull's origin
        public float volume, wetArea, wetLength, depth;     // m3 and m2 under water, metres of the length, metres the deepest point is under
        // what the force is made of, for the read-out and the tests
        public float floating, planing, friction, waves, form;
        public bool stepDry;
        public void Clear() { force = torque = Vector3.zero; volume = wetArea = wetLength = floating = planing = friction = waves = form = 0; depth = float.MinValue; stepDry = false; }
        public void Add(Vector3 f, Vector3 at) { force += f; torque += Vector3.Cross(at, f); }
    }

    public class WaterHull
    {
        class Strip
        {
            public float y, wide, tall;         // its middle, how long it is, and from its lowest to its highest point
            public bool afterStep;              // the bottom jumps between the strip in front of it and this one
            public Vector2[] a, b;              // the outline's pieces, x and z. The hull is on their left seen with x right and z up
            public Vector2 middle;
            // worked out each time
            public float low;                   // how far its lowest point is under the surface, along the strip; minus: above
            public Vector2 keel;                // that point
            public float area, moment, wet; public Vector2 centre, wetCentre;
            public float drop;                  // the surface lies this much lower here: the hollow behind a dry step
        }

        readonly List<Strip> strips = new List<Strip>();        // from the front to the rear
        public float length, volume;
        /// <summary>A displacement ship: never planes, keeps its stern wet, and its waves and shape drag follow ShipFigures.cs. Floats and boats leave this off.</summary>
        public bool ship;
        /// <summary>A ship that also goes under, a submarine: deep down she makes no waves by heaving and rolling, and her side is no higher than she is. Off: nothing changes.</summary>
        public bool dives;
        public Vector3 centre;                                  // of the whole volume
        public int Count { get { return strips.Count; } }

        /// <summary>From closed meshes, wound outwards. steps: places along y where the bottom jumps, which no strip may run across.</summary>
        public static WaterHull From(IList<Vector3> vertices, IList<int> triangles, int count, params float[] steps)
        {
            var hull = new WaterHull();
            float rear = float.MaxValue, front = float.MinValue;
            foreach (int i in triangles) { rear = Mathf.Min(rear, vertices[i].y); front = Mathf.Max(front, vertices[i].y); }
            if (front - rear < .01f) return hull;
            hull.length = front - rear;
            var edges = new List<float> { front };
            foreach (float step in steps) if (step > rear + .02f && step < front - .02f) edges.Add(step);
            edges.Add(rear); edges.Sort(); edges.Reverse();
            for (int e = 0; e + 1 < edges.Count; e++)
            {
                float stretch = edges[e] - edges[e + 1];
                int n = Mathf.Max(2, Mathf.RoundToInt(count * stretch / hull.length));
                for (int i = 0; i < n; i++)
                {
                    var strip = new Strip { wide = stretch / n, y = edges[e] - (i + .5f) * stretch / n, afterStep = e > 0 && i == 0 };
                    Cut(vertices, triangles, strip);
                    hull.strips.Add(strip);
                }
            }
            foreach (Strip s in hull.strips)
            {
                Measure(s, new Vector2(0, -1), 1000);
                float high = s.low; Measure(s, new Vector2(0, 1), 1000); s.tall = Mathf.Max(0, high + s.low - 2000); Measure(s, new Vector2(0, -1), 1000);
                hull.volume += s.area * s.wide; hull.centre += new Vector3(s.centre.x, s.y, s.centre.y) * (s.area * s.wide);
            }
            if (hull.volume > 0) hull.centre /= hull.volume;
            return hull;
        }

        static void Cut(IList<Vector3> v, IList<int> t, Strip strip)
        {
            var a = new List<Vector2>(); var b = new List<Vector2>();
            float y = strip.y + 1.3e-5f;                        // off the round numbers on which outlines stand
            for (int i = 0; i < t.Count; i += 3)
            {
                Vector3 p = v[t[i]], q = v[t[i + 1]], r = v[t[i + 2]];
                if (p.y > y == q.y > y && q.y > y == r.y > y) continue;
                Vector2 one = Vector2.zero, two = Vector2.zero; int found = 0;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 from = k == 0 ? p : k == 1 ? q : r, to = k == 0 ? q : k == 1 ? r : p;
                    if (from.y > y == to.y > y) continue;
                    Vector3 at = Vector3.Lerp(from, to, (y - from.y) / (to.y - from.y));
                    if (found++ == 0) one = new Vector2(at.x, at.z); else two = new Vector2(at.x, at.z);
                }
                Vector3 n = Vector3.Cross(q - p, r - p);        // outwards
                Vector2 d = two - one;
                if (d.sqrMagnitude < 1e-12f) continue;
                if (d.y * n.x - d.x * n.z < 0) { Vector2 swap = one; one = two; two = swap; }      // outwards on the right
                a.Add(one); b.Add(two);
            }
            strip.a = a.ToArray(); strip.b = b.ToArray();
            for (int i = 0; i < strip.a.Length; i++) strip.middle += strip.a[i] / strip.a.Length;
        }

        // the part of a strip under the surface. up: in the strip's plane, length 1; under: how far the plane's origin is under the surface
        static void Measure(Strip s, Vector2 up, float under)
        {
            s.area = s.moment = s.wet = 0; s.centre = s.wetCentre = Vector2.zero; s.low = float.MinValue; s.keel = Vector2.zero;
            Vector2 mean = Vector2.zero; float means = 0;
            foreach (Vector2[] ends in new[] { s.a, s.b })
                foreach (Vector2 p in ends)
                {
                    float q = under - Vector2.Dot(p, up);
                    if (q > s.low + 1e-5f) { s.low = q; mean = p; means = 1; }
                    else if (q > s.low - 1e-5f) { mean += p; means++; }
                }
            if (means == 0) return;
            s.keel = mean / means;
            if (s.low <= 0) return;
            Vector2 origin = up * under;                        // a point on the surface: the closing line along it then adds nothing
            for (int i = 0; i < s.a.Length; i++)
            {
                Vector2 a = s.a[i], b = s.b[i];
                float qa = under - Vector2.Dot(a, up), qb = under - Vector2.Dot(b, up);
                if (qa <= 0 && qb <= 0) continue;
                if (qa < 0) { a = Vector2.Lerp(a, b, qa / (qa - qb)); qa = 0; }
                else if (qb < 0) { b = Vector2.Lerp(b, a, qb / (qb - qa)); qb = 0; }
                Vector2 p = a - origin, r = b - origin;
                float twice = p.x * r.y - p.y * r.x;
                s.area += twice / 2; s.centre += (p + r) * (twice / 6);
                s.moment += (qa + qb) * twice / 6;
                float run = (b - a).magnitude;
                s.wet += run; s.wetCentre += (a + b) * (run / 2);
            }
            if (s.area < 0) { s.area = -s.area; s.centre = -s.centre; s.moment = -s.moment; }
            s.centre = s.area > 1e-9f ? origin + s.centre / s.area : s.keel;
            s.wetCentre = s.wet > 1e-9f ? s.wetCentre / s.wet : s.keel;
        }

        // half the width of the strip up to this far over its lowest point: never less higher up, so that a hull that draws in counts as wet to its chines
        static float HalfWidth(Strip s, Vector2 up, float under, float over, out float middle)
        {
            middle = 0;
            if (over <= 0) return 0;
            float least = float.MaxValue, most = float.MinValue, line = s.low - over;
            var side = new Vector2(up.y, -up.x);
            for (int i = 0; i < s.a.Length; i++)
            {
                float qa = under - Vector2.Dot(s.a[i], up) - line, qb = under - Vector2.Dot(s.b[i], up) - line;
                if (qa <= 0 && qb <= 0) continue;
                float ea = Vector2.Dot(s.a[i], side), eb = Vector2.Dot(s.b[i], side);
                if (qa < 0) ea = Mathf.Lerp(ea, eb, qa / (qa - qb)); else if (qb < 0) eb = Mathf.Lerp(eb, ea, qb / (qb - qa));
                least = Mathf.Min(least, Mathf.Min(ea, eb)); most = Mathf.Max(most, Mathf.Max(ea, eb));
            }
            if (most < least) return 0;
            middle = (least + most) / 2;
            return (most - least) / 2;
        }

        static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3 - 2 * x); }

        /// <summary>What the water does to the hull now.</summary>
        public void Push(WaterState w, WaterForce result)
        {
            result.Clear();
            if (strips.Count == 0) return;
            float rho = w.density, g = w.gravity;
            var flat = new Vector2(w.up.x, w.up.z);
            float tilt = Mathf.Max(.2f, flat.magnitude);        // a hull standing on its nose: its strips lie flat in the water
            Vector2 up = flat.magnitude > 1e-4f ? flat.normalized : new Vector2(0, -1);
            float ahead = w.velocity.y;

            // where each strip lies, from the front to the rear, with the hollow behind a dry step
            float hollow = 0, hollowAt = 0;
            for (int i = 0; i < strips.Count; i++)
            {
                Strip s = strips[i];
                float under = -(w.height + w.up.y * s.y) / tilt;
                if (s.afterStep)
                {
                    Strip last = strips[i - 1];
                    hollow = last.low > 0 && ahead > 0 && !ship ? last.low * Dry(ahead, g, last.low) : 0; hollowAt = last.y - last.wide / 2;
                    result.stepDry = hollow > .5f * last.low && hollow > 0;
                }
                s.drop = 0;
                if (hollow > 0) { float t = (hollowAt - s.y) / Mathf.Max(.1f, ahead); s.drop = Mathf.Max(0, hollow - g * t * t / 2); }
                Measure(s, up, under - s.drop);
                result.depth = Mathf.Max(result.depth, s.low);
                if (s.low > 0) { result.volume += s.area * s.wide; result.wetArea += s.wet * s.wide; result.wetLength += s.wide; }
            }
            if (result.depth <= 0) return;

            float speed = w.velocity.magnitude, rubbing = 0; ShipShape shape = new ShipShape();
            if (ship) { shape = Shape(up, w, tilt, result); }
            if (speed > .01f) { float re = Mathf.Max(1e4f, speed * result.wetLength / WaterFigures.Viscosity), log = Mathf.Log10(re) - 2; rubbing = .075f / (log * log) * (ship ? (float)(ShipFigures.Form(shape) + ShipFigures.Fittings) : 1) + WaterFigures.Rough; }
            var blow = new WaterForce();                         // planing and slamming, held back below if it is too much for one step
            Vector3 pull = Vector3.zero; float deepSide = 0, sideArea = 0; Vector3 sideCentre = Vector3.zero;
            for (int i = 0; i < strips.Count; i++)
            {
                Strip s = strips[i];
                bool first = i == 0 || s.afterStep, last = i == strips.Count - 1 || strips[i + 1].afterStep;
                float reach = s.low + s.wide;                   // a strip whose middle is just out of the water may have an end in it
                if (reach <= 0) continue;
                float under = -(w.height + w.up.y * s.y) / tilt - s.drop;

                // the bottom's line past this strip
                Strip before = first ? s : strips[i - 1], after = last ? s : strips[i + 1];
                Vector3 keel = new Vector3(s.keel.x, s.y, s.keel.y), along = new Vector3(before.keel.x, before.y, before.keel.y) - new Vector3(after.keel.x, after.y, after.keel.y);
                along = along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.up;
                Vector3 down = -new Vector3(up.x, 0, up.y);
                down = (down - along * Vector3.Dot(down, along)).normalized;
                Vector3 moving = w.velocity + Vector3.Cross(w.spin, keel);
                if (ship) moving -= Vector3.up * moving.y;       // the bow's slope pushes water aside, the stern's takes it back: what is lost is in ShipFigures
                float into = Vector3.Dot(moving, down);         // how fast the bottom goes into the water, square to it

                // how the pressure falls off towards the edge the water leaves
                float middle, wide = HalfWidth(s, up, under, Mathf.Max(0, s.low), out middle), hold = 1;
                Strip edge = s; int k = i;
                while (k + 1 < strips.Count && !strips[k + 1].afterStep) k++;
                edge = strips[k];
                if (ahead > 0 && edge.low > 0 && !ship)
                {
                    float beam = Mathf.Max(.05f, 2 * wide), dry = Dry(ahead, g, edge.low);
                    float far = WaterFigures.TransomReach * beam * ahead / Mathf.Sqrt(g * beam);
                    hold = Mathf.Lerp(1, (float)System.Math.Tanh(2.5f * (s.y - edge.y + edge.wide / 2) / Mathf.Max(.01f, far)), dry);
                }

                if (into > 0)
                {
                    // the water that moves with the bottom, at the strip's front and rear end and at this step's begin and end: its mean growth, which adds up
                    // over the strips to exactly what is left behind at the edge
                    float rise = first && last ? 0 : Mathf.Abs(before.low - after.low) / Mathf.Max(1e-4f, before.y - after.y) * s.wide, span = Mathf.Max(.002f, rise + into * w.step);
                    float m1, m2, more = HalfWidth(s, up, under, WaterFigures.PileUp * (s.low + span / 2), out m2), less = HalfWidth(s, up, under, WaterFigures.PileUp * (s.low - span / 2), out m1);
                    float dead = wide > .01f ? Mathf.Atan2(Mathf.Max(0, s.low), wide) : 0;
                    float grows = WaterFigures.AddedMass * rho * Mathf.PI / 2 * Mathf.Max(.2f, 1 - WaterFigures.VeeLoss * dead) * (more * more - less * less) / span;
                    float f = (grows + WaterFigures.CrossFlow * Mathf.Cos(dead) * rho * wide) * into * into * s.wide * hold;
                    var side = new Vector2(up.y, -up.x);
                    float slide = m2 - Vector2.Dot(s.keel, side);   // rolled over, it pushes at the middle of what is wet, not at the lowest edge
                    blow.Add(-down * f, keel + new Vector3(side.x, 0, side.y) * slide);
                }
                if (s.low <= 0) continue;
                if (into < 0 && s.low > 2.2f * wide) blow.Add(-down * (-into * into * WaterFigures.CrossFlow * rho * wide * s.wide), keel);     // deep under: the same drag going up

                // floating
                Vector3 mid = new Vector3(s.centre.x, s.y, s.centre.y);
                float lift = rho * g * s.area * s.wide * hold;
                result.Add(w.up * lift, mid); result.floating += lift;
                if (last && ahead > 0 && !ship) { float dry = rho * g * s.moment * tilt * Dry(ahead, g, s.low); pull -= Flat(w) * dry; result.Add(-Flat(w) * dry, mid); result.form += dry; }

                // the waves of bobbing and rolling carry its energy away
                float still = 2 * WaterFigures.Heave * rho * Mathf.Sqrt(g * 2 * wide * Mathf.PI / 2) * wide * s.wide, sink = Vector3.Dot(moving, -w.up);
                still += WaterFigures.Calm * rho * wide * wide * Mathf.Abs(ahead) * s.wide;
                float side_ = s.low; if (dives) { side_ = Mathf.Min(s.low, s.tall); still *= 1 - Mathf.Clamp01((s.low - s.tall) / Mathf.Max(.5f, 2 * wide)); }
                result.Add(w.up * (still * sink), mid);
                result.torque -= Vector3.up * (still * wide * wide / 3 * w.spin.y);

                // friction
                var skin = new Vector3(s.wetCentre.x, s.y, s.wetCentre.y);
                Vector3 past = w.velocity + Vector3.Cross(w.spin, skin);
                Vector3 rub = past * (-.5f * rho * rubbing * past.magnitude * s.wet * s.wide);
                result.Add(rub, skin); result.friction += rub.magnitude;

                // sideways
                var across = new Vector3(up.y, 0, -up.x);
                float drift = Vector3.Dot(past, across);
                result.Add(across * (-.5f * rho * (ship ? (float)ShipFigures.SideDrag : WaterFigures.SideDrag) * side_ * s.wide * drift * Mathf.Abs(drift)), mid);
                deepSide = Mathf.Max(deepSide, side_); sideArea += side_ * s.wide; sideCentre += mid * (side_ * s.wide);
            }

            if (sideArea > 0)
            {
                sideCentre /= sideArea;
                var across = new Vector3(up.y, 0, -up.x);
                if (ship)
                {
                    double side, yaw; Vector3 starboard = -across, turning = new Vector3(up.x, 0, up.y);
                    ShipFigures.Steering(shape, ahead, Vector3.Dot(w.velocity + Vector3.Cross(w.spin, new Vector3(sideCentre.x, 0, sideCentre.z)), starboard), Vector3.Dot(w.spin, turning), rho, out side, out yaw);
                    result.Add(starboard * (float)side, new Vector3(sideCentre.x, 0, sideCentre.z)); result.torque += turning * (float)yaw;
                }
                float drift = ship ? 0 : Vector3.Dot(w.velocity + Vector3.Cross(w.spin, sideCentre), across);
                result.Add(across * (-WaterFigures.SideLift * rho * Mathf.PI / 2 * deepSide * deepSide * Mathf.Abs(ahead) * drift), sideCentre);
            }

            if (result.volume > 1e-4f && speed > .05f && result.depth < result.wetLength)
            {
                float froude = speed / Mathf.Sqrt(g * result.wetLength), stubby = 5 / (result.wetLength / Mathf.Pow(result.volume, 1 / 3f));
                float sunk = Mathf.Clamp01(1 - (float)(result.volume / Mathf.Max(1e-4f, volume) - .95f) * 20);       // deep under it makes none
                float waves = result.floating * (ship ? (float)ShipFigures.Waves(shape, froude) : WaterFigures.Wave(froude) * Mathf.Min(4, stubby * stubby)) * sunk;
                result.Add(-Flat(w) * waves, sideCentre); result.waves = waves;
            }

            // one step's blow may stop the craft's fall, not throw it back
            float most = .5f * Mathf.Max(.01f, w.mass) * speed / Mathf.Max(.001f, w.step), much = blow.force.magnitude;
            if (much > most) { blow.force *= most / much; blow.torque *= most / much; }
            result.force += blow.force; result.torque += blow.torque; result.planing = Vector3.Dot(blow.force, w.up);
        }

        // the part under water as ShipFigures wants it, from the strips as they were just measured
        ShipShape Shape(Vector2 up, WaterState w, float tilt, WaterForce result)
        {
            float deep = result.depth, tall = 0, beam = 0, most = 0, plane = 0, centre = 0, front = float.MinValue, rear = float.MaxValue, middle;
            foreach (Strip s in strips)
            {
                if (s.low <= 0) continue; tall = Mathf.Max(tall, s.tall);
                float wide = 2 * HalfWidth(s, up, -(w.height + w.up.y * s.y) / tilt, s.low, out middle);
                beam = Mathf.Max(beam, wide); most = Mathf.Max(most, s.area); plane += wide * s.wide; centre += s.y * s.area * s.wide;
                front = Mathf.Max(front, s.y + s.wide / 2); rear = Mathf.Min(rear, s.y - s.wide / 2);
            }
            if (dives) deep = Mathf.Min(deep, tall);
            double length = Mathf.Max(1, result.wetLength), v = Mathf.Max(1e-3f, result.volume);
            return new ShipShape { length = length, beam = beam, draft = deep, volume = v, prismatic = v / (length * Mathf.Max(1e-3f, most)), middle = most / Mathf.Max(1e-3f, beam * deep),
                plane = plane / (length * Mathf.Max(1e-3f, beam)), centre = 100 * (centre / v - (front + rear) / 2) / length }.Held();
        }

        static float Dry(float ahead, float g, float depth) { return Smooth((ahead / Mathf.Sqrt(g * Mathf.Max(.01f, depth)) - WaterFigures.DryFrom) / (WaterFigures.DryAt - WaterFigures.DryFrom)); }

        // the way it goes over the water, length 1
        static Vector3 Flat(WaterState w) { Vector3 v = w.velocity - w.up * Vector3.Dot(w.velocity, w.up); return v.sqrMagnitude > 1e-8f ? v.normalized : Vector3.zero; }
    }
}
