// The rounds of a designed gun, and the figures that BDArmory needs for it: shot speed, damage, what a round goes through, heat, the ammunition it takes.
// Damage and penetration are worked out as BDArmory 1.13.1 does with its usual settings, so that the window shows what the game will do.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>One kind of round: m/s, kg, kg of filling, factor of penetration; damage in hit points, mm of steel.</summary>
    public class GunRound { public string kind, title; public int color; public float speed, kg, filling, pierces, damage, steel; public bool burns; }

    public partial class GunDesign
    {
        // in the order of Rounds: title, short title for a button
        public static readonly string[] RoundTitles = { "Ball", "Armor piercing", "Armor piercing incendiary", "Incendiary", "Explosive", "Mine shell" }, RoundWords = { "Ball", "AP", "API", "Inc", "HE", "Mine" };
        static readonly int[] RoundColors = { 0xc98f4a, 0x20241f, 0x5b6f8f, 0xb8442f, 0xd9a92a, 0x7fae5a };
        // from which caliber; speed, weight and filling against the solid round; BDArmory's factor of penetration
        static readonly float[][] RoundTable = { new[] { 0, 1, 1, 0, .8f }, new[] { 0, 1, 1, 0, 1.1f }, new[] { 0, 1.02f, .95f, 0, 1 }, new[] { 0, 1.03f, .9f, 0, .6f }, new[] { 12.5f, 1, 1, 1, .5f }, new[] { 20, 1.05f, .75f, 2, .3f } };

        public string[] Order { get { return belt.Split(','); } }
        public static int RoundColor(string kind) { return RoundColors[Array.IndexOf(Rounds, kind)]; }
        public bool Loads(string kind) { return cal >= RoundTable[Array.IndexOf(Rounds, kind)][0]; }

        public GunRound Round(string kind)
        {
            int i = Array.IndexOf(Rounds, kind); float[] t = RoundTable[i];
            var r = new GunRound { kind = kind, title = RoundTitles[i], color = RoundColors[i], speed = Mathf.Round(Speed * t[1]), kg = Between(3) * t[2], filling = Between(4) * Mathf.Exp(-.3f * Large) * t[3], pierces = t[4], burns = i > 1 };
            r.damage = .5f * r.kg * r.speed * r.speed * 1.55e-4f + Blast(r.filling); r.steel = Steel(cal, r.speed, r.kg, r.pierces); return r;
        }

        static float Blast(float kg)
        {
            if (kg <= 0) return 0;
            double u = 2.06761908721 + 3.0760329666 * Math.Log10(.0674); return (float)(.55 * Math.Pow(kg, 1 / 3.0) * Math.Pow(10, 2.52455620925 - .502992763686 * u + .171335645235 * u * u + .0450176963051 * u * u * u - .0118964626402 * u * u * u * u));
        }

        static float Steel(float mm, float speed, float kg, float factor)
        {
            float length = (kg * 4e5f / (mm * mm * Mathf.PI * 11.34f) + 1) * 10, f = 9.4776185184e-7f * speed * speed, p = ((length - mm) * (1 - Mathf.Exp(-f * .656060636f)) * 1.2019093f + mm * 1.77791929f * Mathf.Log(1 + f)) * factor;
            return length < mm ? p * length / mm : p;
        }

        // seconds of fire until it overheats, if its heat came evenly. A gun slower than 50 shots a minute heats and cools slower too, or its first shot would be its last
        float Steady { get { return 3600 * C[0] * (.6f + .4f * Longer) * Mathf.Exp(-.35f * Large) / Mathf.Max(30, 675 * Z[1] * Z[2] - C[1]) * Slow; } }
        float Slow { get { return Mathf.Max(1, 60 * Guns / Rate / 1.2f); } }

        /// <summary>BDArmory's maxHeat, heatLoss (a second) and heatPerShot (of one barrel).</summary>
        public void Heat(out float most, out float loss, out float shot)
        {
            if (Ship) { most = 3600; loss = 1200; shot = 100; return; }        // fires as long as it is fed
            most = 3600 * C[0] * (.6f + .4f * Longer) * Mathf.Exp(-.35f * Large); loss = C[1] * Mathf.Exp(-.7f * Large) / Slow; shot = (most / Steady + loss) * 60 / Rate;
        }

        // How long BDArmory lets it fire and rest. All barrels fire together and each volley brings its heat at once, so a slow gun stops at a whole shot:
        // a 57 mm at its third, 3.8 s after the first, where even heat would give 5. It stops above maxHeat and fires again below a third of it.
        void Times(GunFigures f)
        {
            float most, loss, shot; Heat(out most, out loss, out shot);
            float volley = shot * Guns, wait = 60 * Guns / f.rate, more = volley - wait * loss, third = most / 3;
            float last = Mathf.Max(0, Mathf.Floor((most - volley) / more) + 1); f.hot = last * wait; f.ready = (volley + last * more - third) / loss;
            // in a long fight it starts each burst at a third
            last = Mathf.Max(0, Mathf.Floor((most - third - volley) / more) + 1); f.share = Mathf.Min(1, (last + 1) * wait / (last * wait + (volley + last * more) / loss));
        }

        // ---- ammunition: the finished guns' own where the caliber is theirs, else a resource for each half millimetre (Ammo/designed_ammo.cfg, by gun_designer_parts.py)
        static readonly Dictionary<float, string> Shared = new Dictionary<float, string> { { 7.7f, "303BritishAmmo" }, { 12.7f, "50CalAmmo" }, { 13.2f, "50CalAmmo" }, { 20, "20mmWW2Ammo" }, { 23, "23x152Ammo" }, { 30, "30x90Ammo" }, { 37, "37x145Ammo" }, { 40, "57mmWW2Ammo" }, { 50, "57mmWW2Ammo" }, { 57, "57mmWW2Ammo" }, { 75, "75mmWW2Ammo" }, { 102, "75mmWW2Ammo" }, { 120, "120mmTankAmmo" } };
        public string Ammo { get { string name; return Ship ? "KerbachShip" + Mathf.RoundToInt(cal) + "Ammo" : Shared.TryGetValue(cal, out name) ? name : "Kerbach" + Mathf.RoundToInt(cal * 10) + "Ammo"; } }
        /// <summary>kg of a whole round.</summary>
        public float RoundWeight { get { return Between(7); } }

        // ---- names
        static readonly Dictionary<float, string> Known = new Dictionary<float, string> { { 7.7f, ".303" }, { 12.7f, ".50 cal" } };
        public static string CaliberName(float cal) { string name; return Known.TryGetValue(cal, out name) ? name : cal.ToString("0.#", CultureInfo.InvariantCulture) + " mm"; }
        public static IEnumerable<float> NavalCalibers { get { return Naval.Select(r => r[0]); } }
        public static IEnumerable<float> RealCalibers { get { return Real.Select(r => r[0]); } }
        public string Name { get { return (Guns == 1 ? "" : ny > 1 ? nx + " x " + ny + ", " : nx + " x ") + CaliberName(cal) + (mount == "ring" ? " ring" : mount == "sock" ? " ball mount" : mount == "dome" ? " dome turret" : mount == "ball" ? " ball turret" : Ship ? " ship gun" : ""); } }

        /// <summary>For an era's guns above their best caliber: how much heavier, and how much slower the shell and the firing. 0, 0, 0 = none.</summary>
        public float[] Strain { get { return new[] { Mathf.Exp(.3f * Large) - 1, 1 - Mathf.Exp(-.4f * Large), 1 - Mathf.Exp(-.6f * Large) }; } }
        public float BestCaliber { get { return era > 2 ? LargestCaliber : Good[era]; } }
    }
}
