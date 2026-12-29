// From an engine's figures to the curves that KSP's ModuleEnginesFX flies with. No Unity scene, so tests compare them with the finished engines'.
// A key: place, value, slope before it, slope after it.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public static class EnginePower
    {
        public static float[][] Impulse(float seconds) { return new[] { new[] { 0, seconds, 0, 0 } }; }

        /// <summary>Share of the takeoff power for the density of the air (1 = sea level): the engine keeps its power up to its full height, and the propeller
        /// grips less the thinner the air is.</summary>
        public static float Share(EngineFigures f, float density)
        {
            float full = EngineDesign.Thin(f.full), engine = density >= full ? 1 - .06f * (1 - density) / Mathf.Max(.02f, 1 - full) : .94f * Mathf.Max(0, 1.133f * density / full - .133f);      // Gagg and Farrar's rule: friction stays the same in thin air
            return Mathf.Clamp01(Mathf.Min(f.horsepower * engine, f.most * density) / f.used);
        }

        public static float[][] Air(EngineFigures f)
        {
            float full = EngineDesign.Thin(f.full);
            return Straight(new[] { 0, .05f, .1f, .117f * full, .15f, .2f, .3f, .4f, .5f, .6f, .7f, .8f, .9f, 1, full, Mathf.Clamp01(f.horsepower / f.most), Mathf.Clamp01(.94f * f.horsepower / f.most) }, d => Share(f, d));
        }

        /// <summary>Thrust at a speed (Mach number) against standing still: full pull at first, then power times the propeller's efficiency divided by speed;
        /// near the speed of sound a propeller gives out.</summary>
        public static float[][] Speed(EngineFigures f)
        {
            return Straight(new[] { 0, .04f, .08f, .12f, .16f, .2f, .25f, .3f, .35f, .4f, .45f, .5f, .55f, .59f, .65f, .7f, .78f, .85f, 2 }, mach => Slowed(f, mach));
        }

        static readonly float[][] Tips = { new[] { .5f, 1 }, new[] { .59f, .88f }, new[] { .7f, .55f }, new[] { .85f, .05f }, new[] { 2, .01f } };

        static float Slowed(EngineFigures f, float mach)
        {
            float even = .88f * f.used * 745.7f / (f.thrust * 1000), u = mach * 340 / even, tip = 1;        // even: m/s at which the two would be alike
            for (int i = 1; i < Tips.Length; i++) if (mach > Tips[i - 1][0]) tip = Mathf.Lerp(Tips[i - 1][1], Tips[i][1], (mach - Tips[i - 1][0]) / (Tips[i][0] - Tips[i - 1][0]));
            return Mathf.Max(.005f, tip / Mathf.Sqrt(1 + u * u));
        }

        /// <summary>Kerbin's air is the real one with every height a fifth lower: 10 km in the game are as thin as 12.5 km on Earth.</summary>
        public const float Kerbin = .8f;

        /// <summary>Height in the game, km, where an ordinary aircraft for this engine stops climbing: it weighs 3.5 times the engine and 150 kg, has wings to match, and
        /// flies at its best speed, where its drag is a tenth of its weight. The thrust is what the curves above give in that air. The finished engines' curves, tried
        /// the same way on their real aircraft, come within about 1.5 km of 13 of 16 real ceilings (the Fw 190, the F4U and a full B-17 miss by more).</summary>
        public static float Ceiling(EngineFigures f)
        {
            float gross = 3.5f * f.tonnes + .15f, wing = gross * 1000 / (40 * Mathf.Pow(gross, .9f)), need = gross * .981f;
            for (float density = 1; density > .05f; density -= .005f)
            {
                float km = EngineDesign.Height(density), sound = Mathf.Max(295, 340 - 4.1f * km), speed = Mathf.Sqrt(2 * gross * 9810 / (1.225f * density * wing * .6f));
                if (f.thrust * Share(f, density) * Slowed(f, speed / sound) < need) return density > .999f ? 0 : km * Kerbin;
            }
            return EngineDesign.Height(.05f) * Kerbin;
        }

        /// <summary>Area of the air intake: r2800.cfg's for its fuel, more for an engine that still breathes in thinner air.</summary>
        public static float Intake(EngineFigures f) { return Mathf.Max(.0003f, .0042f * f.fuel / .139f * Mathf.Max(1, .57f / EngineDesign.Thin(f.full)) * 1.15f); }

        // straight lines between the places: no overshoot
        static float[][] Straight(IEnumerable<float> places, System.Func<float, float> value)
        {
            var at = new List<float>();
            foreach (float p in places.OrderBy(p => p)) if (at.Count == 0 || p - at[at.Count - 1] > .004f) at.Add(p);
            var v = at.ConvertAll(p => value(p)); var keys = new List<float[]>();
            for (int i = 0; i < at.Count; i++)
            {
                float before = i == 0 ? 0 : (v[i] - v[i - 1]) / (at[i] - at[i - 1]), after = i == at.Count - 1 ? 0 : (v[i + 1] - v[i]) / (at[i + 1] - at[i]);
                keys.Add(new[] { at[i], v[i], i == 0 ? after : before, after });
            }
            return keys.ToArray();
        }
    }
}
