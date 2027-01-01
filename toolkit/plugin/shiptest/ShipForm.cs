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
        public float deckLength = 262, deckWidth = 33, deckHeight = 21.6f, deckThick = .8f;     // flight deck: its top over the keel

        /// <summary>Half the width at this place and height over the keel; 0 outside.</summary>
        public float Half(float y, float h)
        {
            if (h < 0 || h > depth) return 0;
            float u = Mathf.Min(1, Mathf.Abs(y) / (length / 2)), plan = 1 - Mathf.Pow(u, full), fine = .10f + .8f * u * u * u;
            return beam / 2 * plan * Mathf.Pow(Mathf.Clamp(h / (draft * .9f), .0001f, 1), fine);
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

        public WaterHull Water(int strips) { var v = new List<Vector3>(); var t = new List<int>(); Mesh(48, 12, v, t); return WaterHull.From(v, t, strips); }

        /// <summary>Upright in still water of 1.025 t/m3 at this draft, leaning to starboard by so many degrees.</summary>
        public static WaterState Still(float draft, float lean)
        {
            float a = lean * Mathf.Deg2Rad;
            return new WaterState { up = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = 1.025f, step = .02f, mass = 1 };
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
