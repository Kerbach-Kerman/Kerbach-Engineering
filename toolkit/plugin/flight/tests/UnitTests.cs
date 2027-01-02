// The parts of the unit switches that need no KSP: conversion, the order of the units, which navball texts are changed, and the altimeter's digits.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace KerbachEngineering
{
    // a stand-in for the file
    static class UnitStore
    {
        static readonly Dictionary<string, string> kept = new Dictionary<string, string>();
        public static string Load(string name) { string unit; kept.TryGetValue(name, out unit); return unit; }
        public static void Save(string name, string unit) { kept[name] = unit; }
    }

    static class SpeedTests
    {
        static int bad;
        static void Same(object got, object want, string what)
        {
            if (Equals(got, want)) return;
            bad++; Console.WriteLine("WRONG " + what + ": " + (got ?? "null") + ", not " + (want ?? "null"));
        }

        static int Main()
        {
            const SpeedUnit ms = SpeedUnit.MetresPerSecond, kmh = SpeedUnit.KilometresPerHour, mph = SpeedUnit.MilesPerHour, kt = SpeedUnit.Knots;
            // KSP's and Ferram's plain surface speed: from the exact speed, not from the rounded text
            Same(SpeedUnits.Rewritten("100.0m/s", "m/s", 100.04, kmh), "360.1km/h", "km/h");
            Same(SpeedUnits.Rewritten("100.0m/s", "m/s", 100, mph), "223.7mph", "mph");
            Same(SpeedUnits.Rewritten("100.0m/s", "m/s", 100, kt), "194.4kt", "knots");
            Same(SpeedUnits.Rewritten("0.0m/s", "m/s", 0.004, mph), "0.0mph", "standing still");
            Same(SpeedUnits.Rewritten("2400.0m/s", "m/s", 2400, kmh), "8640.0km/h", "fast");
            // Ferram's indicated airspeed in m/s: the number that is shown
            Same(SpeedUnits.Rewritten("80.0 m/s", "m/s", 120, kmh), "288.0km/h", "indicated airspeed");
            // left alone
            Same(SpeedUnits.Rewritten("100.0m/s", "m/s", 100, ms), null, "m/s chosen");
            Same(SpeedUnits.Rewritten("0.812", "m/s", 270, mph), null, "Mach");
            Same(SpeedUnits.Rewritten("194.4 knots", "m/s", 100, mph), null, "Ferram's own knots");
            Same(SpeedUnits.Rewritten("360.0km/h", "m/s", 100, mph), null, "Ferram's own km/h, or our text of the last frame");
            Same(SpeedUnits.Rewritten("Mach m/s", "m/s", 100, mph), null, "no number");
            Same(SpeedUnits.Rewritten("", "m/s", 0, mph), null, "empty");
            Same(SpeedUnits.Rewritten(null, null, 0, mph), null, "nothing");
            // other languages
            Same(SpeedUnits.Rewritten("100,0\u043c/\u0441", "\u043c/\u0441", 100, kmh), "360,0km/h", "Russian");
            // the choice: remembered, told once, round in four clicks
            int told = 0; SpeedUnits.Changed += () => told++;
            Same(SpeedUnits.Current, ms, "at first"); Same(SpeedUnits.From(10), 10.0, "10 m/s");
            SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current); Same(SpeedUnits.Current, kmh, "one click"); Same(SpeedUnits.From(10), 36.0, "in km/h"); Same(SpeedUnits.Label, "km/h", "label");
            SpeedUnits.Current = kmh; Same(told, 1, "told");
            SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current); Same(SpeedUnits.Current, mph, "two clicks"); Same(Math.Round(SpeedUnits.From(44.704), 6), 100.0, "100 mph");
            Forget(typeof(SpeedUnits)); Same(SpeedUnits.Current, mph, "loaded again");
            SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current); Same(SpeedUnits.Current, kt, "three clicks"); Same(Math.Round(SpeedUnits.From(1852.0 / 36), 6), 100.0, "100 kt");
            SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current); Same(SpeedUnits.Current, ms, "four clicks"); Same(told, 4, "told four times");
            foreach (SpeedUnit u in Enum.GetValues(typeof(SpeedUnit))) Same(SpeedUnits.Named(SpeedUnits.LabelOf(u)), u, "name");
            Same(SpeedUnits.Named(null), ms, "no file"); Same(SpeedUnits.Named("furlongs"), ms, "a broken file");

            Same(AltitudeUnits.ClimbFrom(5.08), 5.08, "climb in m/s");
            // heights: feet to 999,999, then miles; below sea level too
            bool miles;
            Same(Math.Round(AltitudeUnits.Digits(304.8, out miles), 6), 1000.0, "1000 ft"); Same(miles, false, "in feet");
            Same(Math.Floor(AltitudeUnits.Digits(70000, out miles)), 229658.0, "the edge of space"); Same(miles, false, "still feet");
            Same(Math.Floor(AltitudeUnits.Digits(304799, out miles)), 999996.0, "the last feet"); Same(miles, false, "last feet");
            Same(Math.Floor(AltitudeUnits.Digits(304801, out miles)), 189.0, "the first miles"); Same(miles, true, "miles");
            Same(Math.Round(AltitudeUnits.Digits(-30.48, out miles), 6), -100.0, "under water"); Same(miles, false, "under water in feet");
            Same(AltitudeUnits.Current, AltitudeUnit.Metres, "metres at first"); Same(AltitudeUnits.From(100), 100.0, "100 m");
            AltitudeUnits.Current = AltitudeUnits.After(AltitudeUnits.Current); Same(AltitudeUnits.Current, AltitudeUnit.Feet, "feet"); Same(Math.Round(AltitudeUnits.From(3.048), 6), 10.0, "10 ft");
            Same(Math.Round(AltitudeUnits.ClimbFrom(5.08), 6), 1000.0, "1000 ft/min"); Same(Math.Round(AltitudeUnits.ClimbFrom(-.508), 6), -100.0, "sinking");
            Forget(typeof(AltitudeUnits)); Same(AltitudeUnits.Current, AltitudeUnit.Feet, "feet, loaded again"); Same(SpeedUnits.Current, ms, "the speed's unit is another one");
            AltitudeUnits.Current = AltitudeUnits.After(AltitudeUnits.Current); Same(AltitudeUnits.Label, "m", "back to metres");
            Console.WriteLine(bad == 0 ? "Units: all right" : bad + " wrong");
            return bad;
        }

        static void Forget(Type units) { units.GetField("current", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null); }
    }
}
