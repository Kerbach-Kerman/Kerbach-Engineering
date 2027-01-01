// The plain shape of a big ship: no calls into the game. Axes of the hull: x starboard, y forward, z down, origin on the keel amidships. Metres and tonnes.
using System.Collections.Generic;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachShipTest
{
    public class ShipForm
    {
        public float length = 250, beam = 28.3f, draft = 8.4f, depth = 16.6f;   // depth: keel to the hangar deck, where the watertight hull ends
        public float weight = 36960;
        public float full = 3;                                                   // fullness of the waterline; Solve finds the one that carries the weight
        public float vee = .8f;                                                  // how V-shaped bow and stern are: a wide water line over a narrow keel steadies her
        public float deckLength = 262, deckWidth = 33, deckHeight = 21.6f, deckThick = .8f;     // flight deck: its top over the keel

        /// <summary>The second test ship, 330 m: between Forrestal and the later supercarriers, no real ship. Figures chosen for the trial.</summary>
        public static ShipForm Long() { return new ShipForm { length = 330, beam = 41, draft = 11.7f, depth = 22, weight = 97000, deckLength = 340, deckWidth = 48, deckHeight = 28 }; }

        /// <summary>Half the width at this place and height over the keel; 0 outside.</summary>
        public float Half(float y, float h)
        {
            if (h < 0 || h > depth) return 0;
            float u = Mathf.Min(1, Mathf.Abs(y) / (length / 2)), plan = 1 - Mathf.Pow(u, full), fine = .10f + vee * u * u * u;
            return beam / 2 * plan * Mathf.Pow(Mathf.Clamp(h / (draft * .9f), .0001f, 1), fine);
        }

        /// <summary>The point of the hull's side or bottom nearest to this place. A place inside the hull gets the side beside it.</summary>
        public Vector3 Nearest(Vector3 p)
        {
            float side = p.x < 0 ? -1 : 1, x = Mathf.Abs(p.x), y = Mathf.Clamp(p.y, -length / 2, length / 2), h = Mathf.Clamp(-p.z, 0, depth), best = float.MaxValue;
            if (-p.z >= 0 && -p.z <= depth && x <= Half(p.y, -p.z)) return new Vector3(side * Half(p.y, -p.z), p.y, p.z);
            float aheadOf = length / 2, upBy = depth;                       // search ever closer around the best place so far
            for (int round = 0; round < 12; round++)
            {
                float y0 = y, h0 = h;
                for (int i = -6; i <= 6; i++) for (int k = -6; k <= 6; k++)
                {
                    float a = Mathf.Clamp(y0 + aheadOf * i / 6, -length / 2, length / 2), b = Mathf.Clamp(h0 + upBy * k / 6, 0, depth), w = Mathf.Min(x, Half(a, b));
                    // below the keel or over the top edge the nearest point lies inward of the side
                    if (b > 0 && b < depth) w = Half(a, b);
                    float far = (x - w) * (x - w) + (p.y - a) * (p.y - a) + (-p.z - b) * (-p.z - b);
                    if (far < best) { best = far; y = a; h = b; }
                }
                aheadOf *= .4f; upBy *= .4f;
            }
            float half = h > 0 && h < depth ? Half(y, h) : Mathf.Min(x, Half(y, h));
            return new Vector3(side * half, y, -h);
        }

        /// <summary>Metres between a charge and the ship: her side, or the flight deck for what bursts over it. deck: its top over the keel.</summary>
        public float Away(Vector3 p, float deck)
        {
            float hull = (Nearest(p) - p).magnitude, up = -p.z; if (Mathf.Abs(p.x) < Half(p.y, up)) return 0;
            if (up < depth || Mathf.Abs(p.x) > deckWidth / 2 + 1 || Mathf.Abs(p.y) > deckLength / 2 + 1) return hull;
            return Mathf.Min(hull, Mathf.Max(0, up - deck));
        }

        /// <summary>The closed hull, wound outwards (by the right-hand rule in these axes, as WaterHull wants it).</summary>
        public void Mesh(int stations, int levels, List<Vector3> v, List<int> t) { Piece(length / 2, -length / 2, stations, levels, v, t); }

        /// <summary>A stretch of it with both ends closed: one convex collision shape.</summary>
        public void Piece(float front, float rear, int stations, int levels, List<Vector3> v, List<int> t)
        {
            v.Clear(); t.Clear(); int ring = 2 * (levels + 1);
            for (int i = 0; i <= stations; i++)
            {
                float y = Mathf.Lerp(front, rear, i / (float)stations); int from = v.Count;
                for (int k = 0; k <= levels; k++) { float h = depth * Mathf.Pow(k / (float)levels, 1.6f); v.Add(new Vector3(Mathf.Max(.05f, Half(y, h)), y, -h)); }
                for (int k = levels; k >= 0; k--) { Vector3 p = v[from + k]; v.Add(new Vector3(-p.x, p.y, p.z)); }
            }
            for (int i = 0; i < stations; i++) for (int k = 0; k < ring; k++) { int a = i * ring + k, b = i * ring + (k + 1) % ring, c = a + ring, d = b + ring; t.AddRange(new[] { a, b, c, b, d, c }); }
            int last = stations * ring;
            for (int k = 1; k + 1 < ring; k++) { t.AddRange(new[] { 0, k + 1, k }); t.AddRange(new[] { last, last + k, last + k + 1 }); }
            double six = 0;
            for (int i = 0; i < t.Count; i += 3) six += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
            if (six < 0) for (int i = 0; i < t.Count; i += 3) { int s = t[i]; t[i] = t[i + 1]; t[i + 1] = s; }
        }

        public WaterHull Water(int strips) { var v = new List<Vector3>(); var t = new List<int>(); Mesh(48, 12, v, t); WaterHull hull = WaterHull.From(v, t, strips); hull.ship = true; return hull; }

        /// <summary>Upright in still water of 1.025 t/m3 at this draft, leaning to starboard by so many degrees.</summary>
        public static WaterState Still(float draft, float lean)
        {
            float a = lean * Mathf.Deg2Rad;
            return new WaterState { up = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = 1.025f, step = .02f, mass = 1 };
        }

        /// <summary>How deep she lies, upright and empty, in water of this density. KSP's sea on Kerbin is lighter (1 t/m3) than the real one (1.025), so there she lies deeper.</summary>
        public float Floats(WaterHull hull, float density)
        {
            float low = 0, high = depth; var push = new WaterForce();
            for (int i = 0; i < 30; i++) { float d = (low + high) / 2; WaterState w = Still(d, 0); w.density = density; hull.Push(w, push); if (push.floating > weight * w.gravity) high = d; else low = d; }
            return low;
        }

        /// <summary>Metacentric height with the centre of mass so high over the keel: leaned by a degree, how long is the arm that rights her?</summary>
        public float Steady(WaterHull hull, float density, float mass)
        {
            var push = new WaterForce(); WaterState w = Still(Floats(hull, density), 1); w.density = density; hull.Push(w, push);
            return Mathf.Abs(push.torque.y) / (push.floating * Mathf.Sin(Mathf.Deg2Rad)) - mass;
        }

        /// <summary>Finds the fullness, and how high the centre of mass must lie for this metacentric height.</summary>
        public float Solve(float metacentric)
        {
            float low = 1.2f, high = 12; var push = new WaterForce();
            for (int i = 0; i < 20; i++) { full = (low + high) / 2; Water(40).Push(Still(draft, 0), push); if (push.volume * 1.025f < weight) low = full; else high = full; }
            Water(40).Push(Still(draft, 1), push);
            return Mathf.Abs(push.torque.y) / (push.floating * Mathf.Sin(Mathf.Deg2Rad)) - metacentric;
        }
    }
}
