// Weapons against submarines and what finds them: plain figures, nothing about destroyers in here, so that submarines can use the same numbers from the other side.
// Weights, charges, sinking speeds and ranges: NavWeaps, pages WAMUS_ASW and WAMBR_ASW, read 1 January 2027. ESTIMATE marks the rest.
using System;
using System.Linq;

namespace KerbachEngineering.Design
{
    /// <summary>t: weight of one; tnt: kg; sinks: m/s; deepest: m it can be set to.</summary>
    public class DepthCharge { public string key, title, country; public int era; public double t, tnt, sinks, deepest; }

    public static class Antisub
    {
        public static readonly DepthCharge[] Charges = {
            new DepthCharge { key = "d", title = "Type D", country = "UK", era = 0, t = .191, tnt = 136, sinks = 2.1, deepest = 91 },
            new DepthCharge { key = "m6", title = "Mark 6", country = "USA", era = 2, t = .191, tnt = 136, sinks = 2.4, deepest = 91 },
            new DepthCharge { key = "m7", title = "Mark VII Heavy", country = "UK", era = 2, t = .191, tnt = 132, sinks = 5.1, deepest = 150 },      // deepest: ESTIMATE
            new DepthCharge { key = "m9", title = "Mark 9", country = "USA", era = 3, t = .154, tnt = 86, sinks = 6.9, deepest = 183 } };
        public static DepthCharge Of(string key) { return Charges.FirstOrDefault(c => c.key == key) ?? Charges[0]; }

        // a thrower sends one charge 55 to 137 m to the side; a hedgehog throws 24 bombs of 29.5 kg with 15.9 kg of Torpex 244 to 259 m ahead, and only a hit sets one off
        public const double Throws = 70, HedgehogAhead = 250, HedgehogCircle = 20, HedgehogTnt = 15.9 * 1.3, HedgehogSinks = 7;     // m, m, m across half the circle, kg of TNT, m/s
        public const int HedgehogBombs = 24;
        /// <summary>The mounting with six reloads: 13 t. Thrower and rack: ESTIMATE.</summary>
        public const double HedgehogT = 13, ThrowerT = .6, RackT = 1.6;

        /// <summary>Metres from a charge at which the pressure hull of a submarine is split, and at which she is forced up. Mark VII Heavy: 6 and 12 m (20 and 40 feet) against 22 mm of plate; grows with the root of the charge. ESTIMATE for the others.</summary>
        public static double Kills(double tnt) { return 6.1 * Math.Sqrt(tnt / 132); }
        public static double Forces(double tnt) { return 12.2 * Math.Sqrt(tnt / 132); }

        /// <summary>What listens and looks under water. range: m at which a submarine at 100 m is found by a ship at 15 knots; fast: knots above which it is deaf. ESTIMATE, from the usual accounts of hydrophones and asdic.</summary>
        public class Sonar { public string title; public int era; public double t, range, fast; }
        public static readonly Sonar[] Sonars = {
            new Sonar { title = "None", era = 0 }, new Sonar { title = "Hydrophones", era = 0, t = 2, range = 900, fast = 6 }, new Sonar { title = "Asdic", era = 1, t = 5, range = 1500, fast = 18 }, new Sonar { title = "Late asdic, finds depth", era = 3, t = 9, range = 2200, fast = 22 } };

        /// <summary>Chance that one attack sinks a submarine that was found. In the Second World War British depth charge attacks sank one in 60, hedgehog attacks one in 5.7 (usual figures, not checked at their source). Patterns of ten charges count as the usual one. GUESS</summary>
        public static double Chance(int pattern, DepthCharge c, int hedgehogs, int sonar)
        {
            double eye = new[] { .15, .35, 1, 1.5 }[sonar], drop = 1 - Math.Pow(1 - 1 / 60.0, pattern / 10.0 * Kills(c.tnt) / Kills(136) * Math.Pow(c.sinks / 2.4, .6)), ahead = 1 - Math.Pow(1 - 1 / 5.7, hedgehogs);
            return Math.Min(.6, eye * (1 - (1 - drop) * (1 - ahead)));
        }
    }
}
