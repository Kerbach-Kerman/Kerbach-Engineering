// The parts of the speed switch that need no KSP: conversion, the order of the units, and which navball texts are changed.
using System;

namespace KerbachEngineering
{
    public static partial class SpeedUnits
    {
        static SpeedUnit saved = SpeedUnit.MetresPerSecond;
        static SpeedUnit Load() { return saved; }
        static void Save(SpeedUnit unit) { saved = unit; }

        static int bad;
        static void Same(object got, object want, string what)
        {
            if (Equals(got, want)) return;
            bad++; Console.WriteLine("WRONG " + what + ": " + (got ?? "null") + ", not " + (want ?? "null"));
        }

        static int Main()
        {
            const SpeedUnit ms = SpeedUnit.MetresPerSecond, kmh = SpeedUnit.KilometresPerHour, mph = SpeedUnit.MilesPerHour;
            // KSP's and Ferram's plain surface speed: from the exact speed, not from the rounded text
            Same(Rewritten("100.0m/s", "m/s", 100.04, kmh), "360.1km/h", "km/h");
            Same(Rewritten("100.0m/s", "m/s", 100, mph), "223.7mph", "mph");
            Same(Rewritten("0.0m/s", "m/s", 0.004, mph), "0.0mph", "standing still");
            Same(Rewritten("2400.0m/s", "m/s", 2400, kmh), "8640.0km/h", "fast");
            // Ferram's indicated airspeed in m/s: the number that is shown
            Same(Rewritten("80.0 m/s", "m/s", 120, kmh), "288.0km/h", "indicated airspeed");
            // left alone
            Same(Rewritten("100.0m/s", "m/s", 100, ms), null, "m/s chosen");
            Same(Rewritten("0.812", "m/s", 270, mph), null, "Mach");
            Same(Rewritten("194.4 knots", "m/s", 100, mph), null, "knots");
            Same(Rewritten("360.0km/h", "m/s", 100, mph), null, "Ferram's own km/h, or our text of the last frame");
            Same(Rewritten("Mach m/s", "m/s", 100, mph), null, "no number");
            Same(Rewritten("", "m/s", 0, mph), null, "empty");
            Same(Rewritten(null, null, 0, mph), null, "nothing");
            // other languages
            Same(Rewritten("100,0\u043c/\u0441", "\u043c/\u0441", 100, kmh), "360,0km/h", "Russian");
            // the choice: remembered, told once, round in three clicks
            int told = 0; Changed += () => told++;
            Same(Current, ms, "at first"); Same(From(10), 10.0, "10 m/s");
            Current = After(Current); Same(Current, kmh, "one click"); Same(From(10), 36.0, "in km/h"); Same(Label, "km/h", "label");
            Current = kmh; Same(told, 1, "told");
            Current = After(Current); Same(Current, mph, "two clicks"); Same(Math.Round(From(44.704), 6), 100.0, "100 mph");
            current = null; Same(Current, mph, "loaded again");
            Current = After(Current); Same(Current, ms, "three clicks"); Same(told, 3, "told three times");
            foreach (SpeedUnit u in Enum.GetValues(typeof(SpeedUnit))) Same(Named(LabelOf(u)), u, "name");
            Same(Named(null), ms, "no file"); Same(Named("furlongs"), ms, "a broken file");
            Console.WriteLine(bad == 0 ? "Speed switch: all right" : bad + " wrong");
            return bad;
        }
    }
}
