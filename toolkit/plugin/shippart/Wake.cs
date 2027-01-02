// The foam that a moving ship leaves on the water, as one flat mesh: a white line along each side from the bow, spreading behind her, and the broad track of the propellers. No calls into the game.
// ShipEffects.cs remembers where she went and draws it; tests/run.sh checks the shape. Widths, angles and times by eye after photos of warships at speed: GUESSES.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    /// <summary>A place on the water where the ship's middle has been.</summary>
    public struct WakeRow { public Vector3 at, right; public float behind, age, strong; }      // right: level, to starboard; behind: metres along her way from her middle to here; age: s since her stern left it; strong: 0 to 1

    public class WakeShape
    {
        public const float Lasts = 100, Tile = 37;               // s; metres that the foam's picture shows
        const int Hull = 10, Wide = 11;                          // rows along the hull; corners in a row
        public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<Color> c = new List<Color>(); public readonly List<int> t = new List<int>();

        /// <summary>0 at rest, 1 from about 12 m/s on, or earlier on a short ship: waves go by speed against the root of the length (Froude's number, full from .33 on).</summary>
        public static float Strong(float speed, float length) { float x = Mathf.Clamp01(Mathf.Max((speed - 1) / 11, (speed - 1) / (.33f * Mathf.Sqrt(9.81f * length) - 1))); return x * x * (3 - 2 * x); }

        /// <summary>mid: her middle on the water; ahead, right: level, length 1. half: half her width at the water line, so many metres ahead of her middle. way: metres she has gone in all, so that the foam stays where it is while she moves on. light: 0 to 1.
        /// trail: places behind her, the nearest first.</summary>
        public void Build(Vector3 mid, Vector3 ahead, Vector3 right, float length, float beam, Func<float, float> half, float speed, float way, float light, List<WakeRow> trail)
        {
            v.Clear(); uv.Clear(); c.Clear(); t.Clear(); float now = Strong(speed, length);
            for (int i = 0; i <= Hull; i++) { float d = length * ((float)i / Hull - .5f); Row(mid - ahead * d, right, d, 0, now, length, beam, Mathf.Max(0, half(-d)), way, light); }
            Vector3 stern = mid - ahead * (length / 2);
            foreach (WakeRow r in trail)
            {
                if (r.behind <= length * .52f || r.age >= Lasts) continue;
                // in a turn she slides a little beside her track: the first length behind her leads from her real stern over to it
                float over = Mathf.Clamp01((r.behind - length / 2) / length); Vector3 straight = stern - ahead * (r.behind - length / 2); Row(Vector3.Lerp(straight, r.at, over), (right * (1 - over) + r.right * over).normalized, r.behind, r.age, r.strong, length, beam, 0, way, light);
            }
            for (int i = 0; i + 1 < v.Count / Wide; i++) { Strip(i, 0, 3, true); Strip(i, 3, 3, false); Strip(i, 6, 5, false); }      // the port side runs outward the other way
        }

        void Row(Vector3 at, Vector3 right, float d, float age, float strong, float length, float beam, float half, float way, float light)
        {
            float old = Mathf.Clamp01(1 - age / Lasts), b = d + length / 2, past = d - length / 2, arm = strong * strong * .95f * Mathf.Exp(-b / length * .8f - Mathf.Max(0, past) / length * .9f) * old, out_ = Mathf.Max(half, beam * .5f * Mathf.Clamp01(b / (length * .2f)) * Mathf.Clamp01(1 - past / length)) + .11f * b * (.4f + .6f * strong), w = (Mathf.Max(1.2f, beam * .07f) + Mathf.Min(b, length) * .03f) * Mathf.Clamp01(b / (length * .08f));      // from a point at the bow
            foreach (int s in new[] { -1, 1 })
            {
                // from the hull out: thin foam, the crest, nothing
                float inn = past < 0 ? half * .96f : Mathf.Max(0, out_ - w * 1.3f); Put(at, right, s * inn, d, arm * (past < 0 ? .45f : .05f), way, light); Put(at, right, s * out_, d, arm, way, light); Put(at, right, s * (out_ + w), d, 0, way, light);
            }
            float track = beam * (.36f + .3f * (1 - Mathf.Exp(-Mathf.Max(0, past) / (3 * beam)))) + Mathf.Max(0, past) * .012f, white = past < -length * .12f ? 0 : strong * old * old * (.25f + .7f * Mathf.Exp(-Mathf.Max(0, past) / (length * 1.5f)));
            Put(at, right, -track, d, 0, way, light); Put(at, right, -track * .7f, d, white, way, light); Put(at, right, 0, d, white * .85f, way, light); Put(at, right, track * .7f, d, white, way, light); Put(at, right, track, d, 0, way, light);
        }
        void Put(Vector3 at, Vector3 right, float x, float d, float alpha, float way, float light) { v.Add(at + right * x); uv.Add(new Vector2(x / Tile, (way - d) / Tile)); c.Add(new Color(.93f * light, .97f * light, light, Mathf.Clamp01(alpha))); }
        void Strip(int row, int from, int wide, bool port)
        {
            int a = row * Wide + from, b = a + Wide; for (int i = 0; i + 1 < wide; i++) { if (c[a + i].a + c[a + i + 1].a + c[b + i].a + c[b + i + 1].a < .004f) continue; int p = port ? 1 : 0, q = 1 - p; t.AddRange(new[] { a + i + p, a + i + q, b + i + p, b + i + p, a + i + q, b + i + q }); }
        }
    }
}
