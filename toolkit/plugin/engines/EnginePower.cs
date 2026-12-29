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
            float full = EngineDesign.Thin(f.full), engine = density >= full ? 1 - .06f * (1 - density) / Mathf.Max(.02f, 1 - full) : .94f * density / full;
            return Mathf.Clamp01(Mathf.Min(f.horsepower * engine, f.most * density) / f.used);
        }

        public static float[][] Air(EngineFigures f)
        {
            float full = EngineDesign.Thin(f.full);
            return Straight(new[] { 0, .05f, .1f, .15f, .2f, .3f, .4f, .5f, .6f, .7f, .8f, .9f, 1, full, Mathf.Clamp01(f.horsepower / f.most), Mathf.Clamp01(.94f * f.horsepower / f.most) }, d => Share(f, d));
        }

        /// <summary>Thrust at a speed (Mach number) against standing still: full pull at first, then power times the propeller's efficiency divided by speed;
        /// near the speed of sound a propeller gives out.</summary>
        public static float[][] Speed(EngineFigures f)
        {
            float even = .88f * f.used * 745.7f / (f.thrust * 1000);        // m/s at which the two would be alike
            float[][] tips = { new[] { .5f, 1 }, new[] { .59f, .88f }, new[] { .7f, .55f }, new[] { .85f, .05f }, new[] { 2, .01f } };
            return Straight(new[] { 0, .04f, .08f, .12f, .16f, .2f, .25f, .3f, .35f, .4f, .45f, .5f, .55f, .59f, .65f, .7f, .78f, .85f, 2 }, mach =>
            {
                float u = mach * 340 / even, tip = 1;
                for (int i = 1; i < tips.Length; i++) if (mach > tips[i - 1][0]) tip = Mathf.Lerp(tips[i - 1][1], tips[i][1], (mach - tips[i - 1][0]) / (tips[i][0] - tips[i - 1][0]));
                return Mathf.Max(.005f, tip / Mathf.Sqrt(1 + u * u));
            });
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
