// The small tab on the navball's speed box, left of KSP's own: a click changes the unit of the surface speed. Orbit and target speed stay in m/s, and
// the tab is hidden for them. KSP and Ferram both write the readout anew in every LateUpdate (Ferram at order 1); this runs after them and
// changes the finished text, so neither needs to know about it, and what is drawn is always the last word.
using KSP.Localization;
using KSP.UI.Screens.Flight;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    [DefaultExecutionOrder(10000)]
    public class SpeedSwitch : MonoBehaviour
    {
        string metres;
        SpeedTab tab;

        void Start() { metres = Localizer.Format("#autoLOC_180095"); }

        void LateUpdate()
        {
            SpeedDisplay display = SpeedDisplay.Instance;
            if (display == null || display.textSpeed == null || display.button == null) return;
            if (tab == null) tab = SpeedTab.On(display);
            bool surface = FlightGlobals.speedDisplayMode == FlightGlobals.SpeedDisplayModes.Surface;
            if (tab.gameObject.activeSelf != surface) tab.gameObject.SetActive(surface);
            if (!surface || !FlightGlobals.ready) return;
            string text = SpeedUnits.Rewritten(display.textSpeed.text, metres, FlightGlobals.ship_srfSpeed, SpeedUnits.Current);
            if (text != null) display.textSpeed.text = text;
        }

        void OnDestroy() { if (tab != null) Destroy(tab.gameObject); }
    }

    /// <summary>The tab itself. Not a Unity Button: that one stays selected after a click, and the space bar would then press it as well as stage.</summary>
    public class SpeedTab : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        // in KSP's interface units; KSP's own tab is 38 by 16 as well, 36 right of the middle of the speed box
        const float Wide = 38, High = 16, Left = -37, Up = 32.5f, Letters = 11;
        const int Sharp = 4;                                // pixels per unit, enough for a large interface on a 4K screen
        // the colors of our windows, ../ui/WindowStyle.cs
        static readonly Color32 Key = new Color32(0x2b, 0x30, 0x2a, 255), KeyLit = new Color32(0x3b, 0x42, 0x39, 255), Rim = new Color32(0x65, 0x72, 0x5f, 255),
            Yellow = new Color32(0xf2, 0xc2, 0x30, 255), White = new Color32(0xf2, 0xf2, 0xea, 255);
        static Sprite usual, over, pressed;

        Image plate;
        TextMeshProUGUI label;
        bool inside, down;

        public static SpeedTab On(SpeedDisplay display)
        {
            if (usual == null) { usual = Plate(Key, Rim); over = Plate(KeyLit, White); pressed = Plate(Key, Yellow); }
            Transform box = display.button.transform;
            var made = new GameObject("KerbachSpeedUnit", typeof(RectTransform), typeof(CanvasRenderer));
            made.layer = box.gameObject.layer;
            var place = (RectTransform)made.transform;
            place.SetParent(box.parent, false);
            place.SetSiblingIndex(box.GetSiblingIndex());   // behind the box, like KSP's tab
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(.5f, .5f);
            place.sizeDelta = new Vector2(Wide, High);
            place.localPosition = box.localPosition + new Vector3(Left, Up, 0);

            var tab = made.AddComponent<SpeedTab>();
            tab.plate = made.AddComponent<Image>();

            var text = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            text.layer = made.layer;
            var fill = (RectTransform)text.transform;
            fill.SetParent(place, false);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
            tab.label = text.AddComponent<TextMeshProUGUI>();
            tab.label.font = display.textSpeed.font;
            tab.label.fontSize = Letters;
            tab.label.color = White;
            tab.label.alignment = TextAlignmentOptions.Midline;
            tab.label.enableWordWrapping = false;
            tab.label.raycastTarget = false;
            tab.Show();
            return tab;
        }

        void Awake() { SpeedUnits.Changed += Show; }
        void OnDestroy() { SpeedUnits.Changed -= Show; }
        void OnDisable() { inside = down = false; }
        void OnEnable() { Show(); }

        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) SpeedUnits.Current = SpeedUnits.After(SpeedUnits.Current); }
        public void OnPointerEnter(PointerEventData e) { inside = true; Show(); }
        public void OnPointerExit(PointerEventData e) { inside = false; Show(); }
        public void OnPointerDown(PointerEventData e) { down = true; Show(); }
        public void OnPointerUp(PointerEventData e) { down = false; Show(); }

        void Show()
        {
            if (plate == null || label == null) return;     // still being made
            plate.sprite = down && inside ? pressed : inside ? over : usual;
            label.text = SpeedUnits.Label;
        }

        // round corners at the top; the lower edge meets the box
        static Sprite Plate(Color32 fill, Color32 rim)
        {
            int wide = (int)Wide * Sharp, high = (int)High * Sharp;
            var pixels = new Color32[wide * high];
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++)
            {
                float outer = Inside(x, y, wide, high, 4 * Sharp, 0), inner = Inside(x, y, wide, high, 4 * Sharp, Sharp);
                Color32 c = Color32.Lerp(rim, fill, inner);
                pixels[y * wide + x] = new Color32(c.r, c.g, c.b, (byte)(255 * outer));
            }
            var picture = new Texture2D(wide, high, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            picture.SetPixels32(pixels);
            picture.Apply();
            return Sprite.Create(picture, new Rect(0, 0, wide, high), new Vector2(.5f, .5f), 100);
        }

        // how much of a pixel lies in the plate, edge pixels in from its rim; y from the bottom, where the plate runs on
        static float Inside(int x, int y, float wide, float high, float round, float edge)
        {
            float px = Mathf.Abs(x + .5f - wide / 2) - wide / 2 + round, py = y + .5f - high + round;
            float outside = new Vector2(Mathf.Max(px, 0), Mathf.Max(py, 0)).magnitude + Mathf.Min(Mathf.Max(px, py), 0) - round + edge;
            return Mathf.Clamp01(.5f - outside);
        }
    }
}
