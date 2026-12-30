// The small tab on the navball's speed box, left of KSP's own: a click changes the unit of the surface speed. Orbit and target speed stay in m/s, and
// the tab is hidden for them. KSP and Ferram both write the readout anew in every LateUpdate (Ferram at order 1); this runs after them and
// changes the finished text, so neither needs to know about it, and what is drawn is always the last word.
using KSP.Localization;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    [DefaultExecutionOrder(10000)]
    public class SpeedSwitch : MonoBehaviour
    {
        string metres;
        UnitTab tab;

        void Start() { metres = Localizer.Format("#autoLOC_180095"); }

        void LateUpdate()
        {
            SpeedDisplay display = SpeedDisplay.Instance;
            if (display == null || display.textSpeed == null || display.button == null) return;
            if (tab == null) tab = Tab(display);
            bool surface = FlightGlobals.speedDisplayMode == FlightGlobals.SpeedDisplayModes.Surface;
            if (tab.gameObject.activeSelf != surface) tab.gameObject.SetActive(surface);
            if (!surface || !FlightGlobals.ready) return;
            string text = SpeedUnits.Rewritten(display.textSpeed.text, metres, FlightGlobals.ship_srfSpeed, SpeedUnits.Current);
            if (text != null) display.textSpeed.text = text;
        }

        // behind the box, like KSP's own tab, which is 38 by 16 as well and 36 right of the middle
        static UnitTab Tab(SpeedDisplay display)
        {
            Transform box = display.button.transform;
            UnitTab made = UnitTab.In(box.parent, "KerbachSpeedUnit", display.textSpeed.font, true, () => SpeedUnits.Label, () => SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current));
            made.transform.SetSiblingIndex(box.GetSiblingIndex());
            made.transform.localPosition = box.localPosition + new Vector3(-37, 32.5f, 0);
            return made;
        }

        void OnDestroy() { if (tab != null) Destroy(tab.gameObject); }
    }
}
