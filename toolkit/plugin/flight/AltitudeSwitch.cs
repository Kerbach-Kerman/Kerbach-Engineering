// The small tab under the altimeter at the top of the screen: a click changes it between metres and feet, above sea level and above the ground alike.
// KSP has a multiplier for the altimeter (AltitudeTumbler.altitudeMultiplier), but forgets it above the ground, and setting the drums a second time after KSP
// would make them spin. So while feet are chosen KSP's altimeter is left without its drums, which it allows, and this sets them instead. KSP's button
// for sea level and ground goes on working, and its choice is read here every frame.
using System.Reflection;
using KSP.UI.Screens;
using KSP.UI.Screens.Flight;
using TMPro;
using UnityEngine;

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    [DefaultExecutionOrder(10000)]
    public class AltitudeSwitch : MonoBehaviour
    {
        // KSP turns to the next name when the number is too long for six digits; the drum also shows the names next to the right one, half hidden
        static readonly string[] Feet = { "ft", "mi", "K", "M", "G", "T" }, Miles = { "mi", "K", "M", "G", "T", "P" };
        static readonly FieldInfo Names = typeof(uGUITumblerObject).GetField("Values", BindingFlags.Instance | BindingFlags.NonPublic);

        UnitTab tab;
        AltitudeTumbler altimeter;                          // the one whose drums we have
        KSP.UI.Screens.Tumbler drums;
        string[] metres;
        float letters;

        void Start()
        {
            if (Names != null) return;
            Debug.LogWarning("[Kerbach Engineering] No feet on the altimeter: this KSP names its units in another way");
            enabled = false;
        }

        void LateUpdate()
        {
            AltitudeTumbler now = AltitudeTumbler.Instance;
            if (now == null || now.altitudeModeBtn == null) return;
            if (tab == null) tab = Tab(now);
            if (AltitudeUnits.Current == AltitudeUnit.Metres) { Give(); return; }
            if (now != altimeter) { Give(); Take(now); }
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (drums == null || !FlightGlobals.ready || vessel == null) return;
            bool miles;
            double digits = AltitudeUnits.Digits(now.CurrentMode == AltimeterDisplayState.AGL ? vessel.radarAltitude : vessel.altitude * AltitudeTumbler.altitudeMultiplier, out miles);
            Names.SetValue(drums.unitTumbler, miles ? Miles : Feet);
            drums.SetValue(digits);
        }

        void Take(AltitudeTumbler from)
        {
            if (from.tumbler == null || from.tumbler.unitTumbler == null) return;
            altimeter = from; drums = from.tumbler;
            from.tumbler = null;
            metres = (string[])Names.GetValue(drums.unitTumbler);
            foreach (TextMeshProUGUI name in drums.unitTumbler.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                // "mi" is a little too wide for the drum at full size
                letters = name.fontSize;
                name.fontSizeMax = letters; name.fontSizeMin = letters / 2; name.enableAutoSizing = true;
            }
        }

        void Give()
        {
            if (drums != null && altimeter != null)
            {
                altimeter.tumbler = drums;
                Names.SetValue(drums.unitTumbler, metres);
                foreach (TextMeshProUGUI name in drums.unitTumbler.GetComponentsInChildren<TextMeshProUGUI>(true)) { name.enableAutoSizing = false; name.fontSize = letters; }
            }
            altimeter = null; drums = null;
        }

        // under the left end of the altimeter; on the right, KSP hangs its filters there in the map
        static UnitTab Tab(AltitudeTumbler altimeter)
        {
            Transform frame = altimeter.altitudeModeBtn.transform.parent;
            SpeedDisplay speed = SpeedDisplay.Instance;
            TMP_FontAsset font = speed != null && speed.textSpeed != null ? speed.textSpeed.font : TMP_Settings.defaultFontAsset;
            UnitTab made = UnitTab.In(frame, "KerbachAltitudeUnit", font, false, () => AltitudeUnits.Current == AltitudeUnit.Feet ? "ft/mi" : "m/km",
                () => AltitudeUnits.Current = AltitudeUnits.After(AltitudeUnits.Current));
            var place = (RectTransform)made.transform;
            place.SetAsFirstSibling();
            place.anchorMin = place.anchorMax = new Vector2(.5f, 0);
            place.anchoredPosition = new Vector2(-96, -UnitTab.High / 2 + .5f);
            return made;
        }

        void OnDestroy()
        {
            Give();
            if (tab != null) Destroy(tab.gameObject);
        }
    }
}
