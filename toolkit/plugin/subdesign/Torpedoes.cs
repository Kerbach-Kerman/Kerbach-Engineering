// Torpedoes of two world wars, for submarines and every other ship that carries tubes. Knows nothing of any kind of ship and makes no calls into the game.
// From the tables of navweaps.com (WTGER_WWII, WTGER_PreWWII, WTJAP_WWII, WTUS_WWII, WTBR_WWII, WTBR_PreWWII, WTRussian_WWII, WTFR_Main), read 2027-01-01. guess: what no table gave us; docs/research/submarine-figures.md.
using System.Collections.Generic;
using System.Linq;

namespace KerbachEngineering.Design
{
    /// <summary>One type. caliber in mm, length in m, weight and charge in kg, range in m at the speed in knots; slow, far: its longest setting, 0 if it has only one. electric: leaves no track of bubbles.</summary>
    public class Torpedo
    {
        public string key, title, country, guess = ""; public int year; public double caliber, length, weight, charge, knots, range, slow, far; public bool electric, homing;
        /// <summary>Seconds to a target so many metres away, at the setting that gets there soonest; infinite when out of reach.</summary>
        public double Runs(double metres) { return metres <= range ? metres / (knots * .5144) : far > 0 && metres <= far ? metres / (slow * .5144) : double.PositiveInfinity; }
    }

    public static class Torpedoes
    {
        static Torpedo T(string key, string title, string country, int year, double caliber, double length, double weight, double charge, double knots, double range, double slow, double far, string guess = "", bool electric = false, bool homing = false)
        { return new Torpedo { key = key, title = title, country = country, year = year, caliber = caliber, length = length, weight = weight, charge = charge, knots = knots, range = range, slow = slow, far = far, guess = guess, electric = electric, homing = homing }; }

        public static readonly Torpedo[] All = {
            T("mk8s", "18-inch Mark VIII", "UK", 1913, 450, 5.2, 840, 145, 35, 2300, 29, 3650, "length and weight"),
            T("g6", "G6, 50 cm", "Germany", 1911, 500, 6.0, 1160, 160, 35, 2200, 27, 5000, "weight"),
            T("g7a", "G7a", "Germany", 1938, 533, 7.19, 1528, 280, 44, 6000, 30, 14000),
            T("g7e", "G7e T3, electric", "Germany", 1942, 533, 7.19, 1603, 280, 30, 5000, 0, 0, "", true),
            T("t5", "T5 Zaunkönig, homing", "Germany", 1943, 533, 7.19, 1497, 200, 24.5, 5700, 0, 0, "weight", true, true),
            T("mk8", "21-inch Mark VIII**", "UK", 1936, 533, 6.58, 1566, 365, 45.5, 4570, 41, 6400),
            T("mk14", "Mark 14", "USA", 1931, 533, 6.25, 1388, 303, 46, 4100, 30.5, 8200),
            T("mk18", "Mark 18, electric", "USA", 1943, 533, 6.22, 1388, 270, 29, 3650, 0, 0, "", true),
            T("mk16", "Mark 16", "USA", 1945, 533, 6.25, 1799, 435, 46, 10500, 0, 0),
            T("t95", "Type 95", "Japan", 1938, 533, 7.15, 1665, 405, 50, 9000, 46, 12000),
            T("k38", "53-38", "USSR", 1938, 533, 7.2, 1615, 300, 44.5, 4000, 30.5, 10000),
            T("k39", "53-39", "USSR", 1941, 533, 7.5, 1780, 317, 51, 4000, 34, 10000),
            T("f24", "24V, 55 cm", "France", 1924, 550, 6.63, 1490, 310, 45, 3000, 35, 7000) };
        public static Torpedo Of(string key) { return All.FirstOrDefault(t => t.key == key) ?? All[3]; }
        /// <summary>The types that go into a tube of this caliber: a smaller one doesn't fit tightly enough to be thrown out.</summary>
        public static IEnumerable<Torpedo> For(double caliber) { return All.Where(t => System.Math.Abs(t.caliber - caliber) < 1); }
    }
}
