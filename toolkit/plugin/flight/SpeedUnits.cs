// The unit for surface speeds: chosen once, remembered, and the same everywhere. The button at the navball changes it; anything else that shows a speed
// (cockpit dials) reads it here: SpeedUnits.From(metres per second), SpeedUnits.Label, and SpeedUnits.Changed to hear of a new choice.
using System;
using System.Globalization;

namespace KerbachEngineering
{
    public enum SpeedUnit { MetresPerSecond, KilometresPerHour, MilesPerHour, Knots }

    public static class SpeedUnits
    {
        static readonly string[] Labels = { "m/s", "km/h", "mph", "kt" };
        static readonly double[] Factors = { 1, 3.6, 3600 / 1609.344, 3600 / 1852.0 };
        const double Shown = .06;                           // a readout with one decimal is this near to the real speed

        static SpeedUnit? current;

        /// <summary>Raised after the player chose another unit.</summary>
        public static event Action Changed;

        public static SpeedUnit Current
        {
            get { if (current == null) current = Named(UnitStore.Load("unit")); return current.Value; }
            set
            {
                if (value == Current) return;
                current = value;
                UnitStore.Save("unit", LabelOf(value));
                if (Changed != null) Changed();
            }
        }

        public static string Label { get { return LabelOf(Current); } }
        public static string LabelOf(SpeedUnit unit) { return Labels[(int)unit]; }
        public static double Factor(SpeedUnit unit) { return Factors[(int)unit]; }

        /// <summary>A speed in metres per second, in the chosen unit.</summary>
        public static double From(double metresPerSecond) { return metresPerSecond * Factor(Current); }

        /// <summary>m/s, km/h, mph, kt, and round again.</summary>
        public static SpeedUnit After(SpeedUnit unit) { return (SpeedUnit)(((int)unit + 1) % Labels.Length); }

        internal static SpeedUnit Named(string label) { return (SpeedUnit)Math.Max(0, Array.IndexOf(Labels, label)); }

        /// <summary>
        /// What the navball should say instead of the text it shows, or null to leave it. Only a number in m/s is converted, whoever wrote it, so Ferram's
        /// indicated airspeed follows the switch too, while Mach numbers and units chosen in another mod stay as they are.
        /// metres: the unit as KSP writes it in the player's language. exact: the surface speed, used where the text is just that one, rounded.
        /// </summary>
        internal static string Rewritten(string shown, string metres, double exact, SpeedUnit unit)
        {
            if (unit == SpeedUnit.MetresPerSecond || string.IsNullOrEmpty(shown)) return null;
            string end = !string.IsNullOrEmpty(metres) && shown.EndsWith(metres, StringComparison.Ordinal) ? metres : shown.EndsWith(Labels[0], StringComparison.Ordinal) ? Labels[0] : null;
            if (end == null) return null;
            string number = shown.Substring(0, shown.Length - end.Length).Trim();
            bool comma = number.IndexOf(',') >= 0;
            double speed;
            if (!double.TryParse(number.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out speed)) return null;
            if (Math.Abs(speed - exact) < Shown) speed = exact;
            string text = (speed * Factor(unit)).ToString("0.0", CultureInfo.InvariantCulture);
            return (comma ? text.Replace('.', ',') : text) + LabelOf(unit);
        }
    }
}
