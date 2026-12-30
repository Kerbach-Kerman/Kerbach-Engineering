// The vertical speed dial beside the altimeter follows the altimeter's tab: metres per second, or feet per minute while feet are chosen. The numbers on
// KSP's dial are part of its picture (0, 5, 10, 100, 1000), so they stay and count hundreds of feet per minute, as on real dials; the lettering says so.
// KSP hands the vertical speed to its needle every frame. While feet are chosen it hands it to a stand-in, which converts it and passes it on, so the
// order in which KSP's own pieces run doesn't matter and the lamp for a high sink rate goes on working in m/s.
using KSP.UI.Screens;
using KSP.UI.Screens.Flight;
using TMPro;
using UnityEngine;

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    [DefaultExecutionOrder(10000)]
    public class ClimbSwitch : MonoBehaviour
    {
        const string Lettering = "x100\nft/min";
        const float Wider = 3;                              // room for the lettering on each side, in KSP's interface units

        ClimbNeedle standIn;
        VerticalSpeedGauge dial;                            // the one that has the stand-in
        TextMeshProUGUI label;
        string text;
        float size;
        bool auto, wrap;
        Vector4 margin;

        void LateUpdate()
        {
            if (AltitudeUnits.Current == AltitudeUnit.Metres) { Give(); return; }
            if (dial != null) return;
            AltitudeTumbler altimeter = AltitudeTumbler.Instance;
            if (altimeter == null || altimeter.altitudeModeBtn == null) return;
            Transform frame = altimeter.altitudeModeBtn.transform.parent;
            VerticalSpeedGauge found = frame == null || frame.parent == null ? null : frame.parent.GetComponentInChildren<VerticalSpeedGauge>(true);
            if (found != null && found.gauge != null) Take(found);
        }

        void Take(VerticalSpeedGauge from)
        {
            label = from.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) return;                      // never another unit without saying so
            if (standIn == null) standIn = gameObject.AddComponent<ClimbNeedle>();
            dial = from;
            standIn.needle = from.gauge;
            from.gauge = standIn;
            text = label.text; size = label.fontSize; auto = label.enableAutoSizing; wrap = label.enableWordWrapping; margin = label.margin;
            label.enableWordWrapping = false;
            label.margin = margin - new Vector4(Wider, 0, Wider, 0);
            label.fontSizeMax = size; label.fontSizeMin = size / 2; label.enableAutoSizing = true;
            label.text = Lettering;
        }

        void Give()
        {
            if (dial != null)
            {
                dial.gauge = standIn.needle;
                if (label != null) { label.enableAutoSizing = auto; label.fontSize = size; label.enableWordWrapping = wrap; label.margin = margin; label.text = text; }
            }
            dial = null; label = null;
        }

        void OnDestroy() { Give(); }
    }

    /// <summary>Takes a vertical speed in m/s and shows it on KSP's needle in hundreds of feet per minute. Has no needle of its own.</summary>
    public class ClimbNeedle : RotationalGauge
    {
        internal RotationalGauge needle;

        protected override void Awake() { }
        protected override void LateUpdate() { }
        public override void SetValue(float metresPerSecond) { if (needle != null) needle.SetValue((float)(AltitudeUnits.ClimbFrom(metresPerSecond) / 100)); }
    }
}
