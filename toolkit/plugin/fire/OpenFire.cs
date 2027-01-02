// How an open fire behaves, for any game: where its flames and its smoke are at this moment, how large, how old, which picture they show. Plain C#, no calls into Unity or KSP; lengths in metres, time in seconds, any axes.
// The drawing side hands in the time, the wind and how strongly it burns, and draws each Puff as a picture that faces the eye (FireSheet.cs builds the triangles, ../shippart/ShipEffects.cs shows them in KSP). Pictures: toolkit/fire_frames.py.
// Speeds, sizes and times by eye after films of burning ships and pool fires: GUESSES, except the height of the flames, see High().
using System;
using System.Collections.Generic;

namespace KerbachEngineering.Fires
{
    public struct Spot { public double x, y, z; public Spot(double x, double y, double z) { this.x = x; this.y = y; this.z = z; } }

    /// <summary>One picture to draw.</summary>
    public struct Puff
    {
        public bool flame;                                       // flame: stands upright with its foot at (x, y, z), turned to the eye only about the upright; smoke: (x, y, z) is its middle, turned to the eye wholly
        public double x, y, z; public float wide, high, turn;    // turn: degrees, smoke only. wide below 0: mirrored
        public float leanX, leanY, leanZ;                        // flame: how far its top is blown from above its foot
        public int frame, next; public float mix;                // show picture 'frame' with 1 - mix and 'next' with mix
        public float r, g, b, a;
    }

    /// <summary>One seat of fire. All that it remembers is its smoke; the flames follow from the clock alone.</summary>
    public class OpenFire
    {
        public const int FlameFrames = 32, SmokeFrames = 32; const float Rate = 17, Lasts = 15, Keep = .45f;     // pictures in a second; a puff's life; how much of the fire's own speed a new puff keeps
        struct Smoke { public double x, y, z; public float vx, vy, vz, age, life, size, turn, spin, pale; public bool mirror; }
        readonly List<Smoke> smoke = new List<Smoke>(); readonly Random dice; readonly int seed; float due, time, strength;

        /// <summary>0 to 1. It follows slowly what Step asks for, so a fire grows and dies instead of being switched.</summary>
        public float Strength { get { return strength; } }
        public int Clouds { get { return smoke.Count; } }
        public OpenFire(int seed) { this.seed = seed; dice = new Random(seed); }
        float Roll(float from, float to) { return from + (to - from) * (float)dice.NextDouble(); }
        static float Hash(int a, int b) { unchecked { uint h = (uint)(a * 374761393 + b * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }

        /// <summary>Height of the flames in metres over a burning place of this width. Heskestad's rule, L = 0.235 Q^0.4 - 1.02 D with Q in kW, for burning fuel at about 1.5 MW on each square metre (the figure: a GUESS).</summary>
        public static float High(float wide) { double q = 1500 * Math.PI / 4 * wide * wide; return (float)Math.Max(wide * .6, .235 * Math.Pow(q, .4) - 1.02 * wide); }

        /// <summary>Moves the fire on by dt. at: its seat; move: how fast the seat moves; wind: of the air over the ground; up: length 1; wide: across the burning place; burn: 0 to 1; smoulder: smoke without flames.</summary>
        public void Step(float dt, Spot at, Spot move, Spot wind, Spot up, float wide, float burn, bool smoulder)
        {
            if (dt <= 0) return; dt = Math.Min(dt, .5f); time += dt; strength += Math.Max(-dt / 3, Math.Min(dt / 2, burn - strength)); float u = Rise(wide);
            for (int i = smoke.Count - 1; i >= 0; i--)
            {
                Smoke s = smoke[i]; s.age += dt; if (s.age >= s.life) { smoke.RemoveAt(i); continue; }
                // it soon goes with the wind, and rises more slowly the cooler it is
                float k = 1 - (float)Math.Exp(-dt / 1.6), rise = u * (float)Math.Exp(-s.age / 7) + .8f; s.vx += ((float)(wind.x + up.x * rise) - s.vx) * k; s.vy += ((float)(wind.y + up.y * rise) - s.vy) * k; s.vz += ((float)(wind.z + up.z * rise) - s.vz) * k;
                s.x += s.vx * dt; s.y += s.vy * dt; s.z += s.vz * dt; s.turn += s.spin * dt; smoke[i] = s;
            }
            float much = smoulder ? .3f : strength; if (much < .03f || (burn <= 0 && !smoulder)) { due = 0; return; } float size = wide * (smoulder ? .8f : .75f + .35f * strength); due += dt * Math.Max(smoulder ? 1.1f : 1.6f + 1.6f * much, Math.Min(9, Past(move, wind, u) / (size * .45f))); if (due < 1) return; due = Math.Min(due - 1, .9f);
            float h = smoulder ? 0 : High(wide * (.45f + .55f * strength)) * .62f, a = Roll(0, 6.283f), far = wide * .3f * (float)Math.Sqrt(Roll(0, 1)); Spot p, q; Level(up, out p, out q); double c = far * Math.Cos(a), d = far * Math.Sin(a); Spot lean = Lean(move, wind, wide, h);
            smoke.Add(new Smoke
            {
                x = at.x + up.x * h + p.x * c + q.x * d + lean.x, y = at.y + up.y * h + p.y * c + q.y * d + lean.y, z = at.z + up.z * h + p.z * c + q.z * d + lean.z,
                vx = (float)(move.x * Keep + wind.x * (1 - Keep) + up.x * u), vy = (float)(move.y * Keep + wind.y * (1 - Keep) + up.y * u), vz = (float)(move.z * Keep + wind.z * (1 - Keep) + up.z * u),
                life = Lasts * Roll(.9f, 1.1f) * (smoulder ? .7f : .7f + .3f * strength), size = size * Roll(.85f, 1.2f), turn = Roll(-22, 22), spin = Roll(-3.5f, 3.5f), mirror = Roll(0, 1) < .5f, pale = smoulder ? .36f : .10f
            });
        }
        // how fast a new cloud leaves its seat: they follow each other closely enough to overlap, or a thin column falls apart into beads (seen in KSP 2027-01-01)
        static float Past(Spot move, Spot wind, float rise) { double x = wind.x - move.x, y = wind.y - move.y, z = wind.z - move.z; return (float)Math.Sqrt(x * x + y * y + z * z + rise * rise); }
        static float Rise(float wide) { return 2.6f + 1.3f * (float)Math.Sqrt(wide); }

        // how far the wind over the fire pushes something that is h above it
        static Spot Lean(Spot move, Spot wind, float wide, float h)
        {
            double x = wind.x - move.x, y = wind.y - move.y, z = wind.z - move.z, v = Math.Sqrt(x * x + y * y + z * z); if (v < .01) return new Spot(); double tilt = Math.Min(1.1, v / (Rise(wide) * 1.9)) * h / v; return new Spot(x * tilt, y * tilt, z * tilt);
        }
        static void Level(Spot up, out Spot p, out Spot q)       // two directions across 'up'
        {
            double ax = Math.Abs(up.x) < .7 ? 1 : 0, ay = 1 - ax, x = ay * up.z, y = -ax * up.z, z = ax * up.y - ay * up.x, n = Math.Sqrt(x * x + y * y + z * z); p = new Spot(x / n, y / n, z / n); q = new Spot(up.y * p.z - up.z * p.y, up.z * p.x - up.x * p.z, up.x * p.y - up.y * p.x);
        }

        /// <summary>Adds everything that is to be drawn now. light: daylight on the smoke, 0 to 1; the flames need none. Order() sorts it.</summary>
        public void Draw(List<Puff> into, Spot at, Spot move, Spot wind, Spot up, float wide, float light)
        {
            foreach (Smoke s in smoke)
            {
                float x = s.age / s.life, size = s.size * (1 + 2.6f * (float)Math.Pow(x, .7)), show = x * (SmokeFrames - 1); int f = (int)show; float thin = Math.Min(1, s.age / .5f) * (float)Math.Pow(1 - x, 1.15) * .97f, shade = (s.pale + .17f * x) * (.12f + .88f * light);
                float glow = s.pale > .2f ? 0 : Math.Max(0, 1 - s.age / .9f) * .32f * strength;      // young smoke is lit from below by the fire
                into.Add(new Puff { x = s.x, y = s.y, z = s.z, wide = s.mirror ? -size : size, high = size, turn = s.turn, frame = f, next = Math.Min(f + 1, SmokeFrames - 1), mix = show - f, r = shade + glow, g = shade + glow * .42f, b = shade + glow * .12f, a = thin });
            }
            if (strength < .02f) return;
            // three tongues, each at its own place in the loop; now and then one leaps up or ducks
            Spot p, q; Level(up, out p, out q); float w = wide * (.45f + .55f * strength), h = High(w);
            for (int i = 0; i < 3; i++)
            {
                float show = time * Rate * (.92f + .08f * i) + Hash(seed, i) * FlameFrames; int f = (int)show; double a = 2.094 * i + Hash(seed, 9) * 6.28, off = i == 0 ? 0 : w * .27; float big = (i == 0 ? 1 : .72f) * (.9f + .1f * (float)Math.Sin(time * (1.7 + .6 * i) + 5 * i) + .07f * (float)Math.Sin(time * (4.3 - i)));
                double c = off * Math.Cos(a), d = off * Math.Sin(a); float tall = h * big; Spot lean = Lean(move, wind, wide, tall);
                into.Add(new Puff { flame = true, x = at.x + p.x * c + q.x * d, y = at.y + p.y * c + q.y * d, z = at.z + p.z * c + q.z * d, wide = (Hash(seed, 20 + i) < .5f ? -1 : 1) * w * 1.75f * (i == 0 ? 1 : .8f), high = tall * 1.25f, leanX = (float)lean.x, leanY = (float)lean.y, leanZ = (float)lean.z, frame = f % FlameFrames, next = (f + 1) % FlameFrames, mix = show - f, r = 1, g = 1, b = 1, a = Math.Min(1, strength * 5) });
            }
        }

        /// <summary>The farthest first, as half-clear pictures must be drawn.</summary>
        public static void Order(List<Puff> all, Spot eye) { if (all.Count > 1) all.Sort((a, b) => Far(b, eye).CompareTo(Far(a, eye))); }
        static double Far(Puff p, Spot eye) { double x = p.x + p.leanX * .5 - eye.x, y = p.y + p.leanY * .5 - eye.y, z = p.z + p.leanZ * .5 - eye.z; return x * x + y * y + z * z; }

        public void Clear() { smoke.Clear(); due = 0; }
    }
}
