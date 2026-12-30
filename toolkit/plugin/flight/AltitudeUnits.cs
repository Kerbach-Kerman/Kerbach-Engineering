// The unit for heights, metres or feet: chosen once, remembered, and the same everywhere. The tab under the altimeter changes it; cockpit dials can read
// it here: AltitudeUnits.From(metres), AltitudeUnits.Label, and AltitudeUnits.Changed to hear of a new choice.
using System;

namespace KerbachEngineering
{
    public enum AltitudeUnit { Metres, Feet }

    public static class AltitudeUnits
    {
        const double Foot = .3048, Mile = 1609.344;
        const double Full = 1000000;                        // KSP's altimeter has six digits
        static AltitudeUnit? current;

        /// <summary>Raised after the player chose another unit.</summary>
        public static event Action Changed;

        public static AltitudeUnit Current
        {
            get { if (current == null) current = UnitStore.Load("altitude") == "ft" ? AltitudeUnit.Feet : AltitudeUnit.Metres; return current.Value; }
            set
            {
                if (value == Current) return;
                current = value;
                UnitStore.Save("altitude", Label);
                if (Changed != null) Changed();
            }
        }

        public static string Label { get { return Current == AltitudeUnit.Feet ? "ft" : "m"; } }

        /// <summary>A height in metres, in the chosen unit: metres or feet.</summary>
        public static double From(double metres) { return Current == AltitudeUnit.Feet ? metres / Foot : metres; }

        /// <summary>A climb in metres per second, in the unit that goes with the height: metres per second or feet per minute.</summary>
        public static double ClimbFrom(double metresPerSecond) { return Current == AltitudeUnit.Feet ? metresPerSecond / Foot * 60 : metresPerSecond; }

        public static AltitudeUnit After(AltitudeUnit unit) { return unit == AltitudeUnit.Metres ? AltitudeUnit.Feet : AltitudeUnit.Metres; }

        /// <summary>What the six digits show for a height: feet, and miles once the feet no longer fit, as KSP goes from metres to kilometres.</summary>
        internal static double Digits(double metres, out bool miles)
        {
            double feet = metres / Foot;
            miles = Math.Abs(feet) >= Full;
            return miles ? metres / Mile : feet;
        }
    }
}
