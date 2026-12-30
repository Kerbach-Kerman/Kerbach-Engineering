// The small tab that switches a unit, on the navball for speeds and under the altimeter for heights.
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KerbachEngineering
{
    /// <summary>The tab itself. Not a Unity Button: that one stays selected after a click, and the space bar would then press it as well as stage.</summary>
    public class UnitTab : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public const float Wide = 38, High = 16;            // in KSP's interface units
        const float Letters = 11;
        const int Sharp = 4;                                // pixels per unit, enough for a large interface on a 4K screen
        // the colors of our windows, ../ui/WindowStyle.cs
        static readonly Color32 Key = new Color32(0x2b, 0x30, 0x2a, 255), KeyLit = new Color32(0x3b, 0x42, 0x39, 255), Rim = new Color32(0x65, 0x72, 0x5f, 255),
            Yellow = new Color32(0xf2, 0xc2, 0x30, 255), White = new Color32(0xf2, 0xf2, 0xea, 255);
        static Sprite usual, over, pressed;

        Image plate;
        TextMeshProUGUI label;
        bool inside, down;
        Func<string> says;
        Action clicked;

        /// <summary>A new tab inside parent, in its middle: the caller moves it. up: it stands on an edge; otherwise it hangs from one.</summary>
        public static UnitTab In(Transform parent, string name, TMP_FontAsset font, bool up, Func<string> says, Action clicked)
        {
            if (usual == null) { usual = Plate(Key, Rim); over = Plate(KeyLit, White); pressed = Plate(Key, Yellow); }
            var made = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer));
            made.layer = parent.gameObject.layer;
            var place = (RectTransform)made.transform;
            place.SetParent(parent, false);
            place.anchorMin = place.anchorMax = place.pivot = new Vector2(.5f, .5f);
            place.sizeDelta = new Vector2(Wide, High);

            var tab = made.AddComponent<UnitTab>();
            tab.says = says; tab.clicked = clicked;

            // the plate is an object of its own, so that it can be turned over without the letters
            var back = new GameObject("Plate", typeof(RectTransform), typeof(CanvasRenderer));
            back.layer = made.layer;
            Fill(back, place);
            back.transform.localScale = new Vector3(1, up ? 1 : -1, 1);
            tab.plate = back.AddComponent<Image>();

            var text = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer));
            text.layer = made.layer;
            Fill(text, place);
            tab.label = text.AddComponent<TextMeshProUGUI>();
            tab.label.font = font;
            tab.label.fontSize = Letters;
            tab.label.color = White;
            tab.label.alignment = TextAlignmentOptions.Midline;
            tab.label.enableWordWrapping = false;
            tab.label.raycastTarget = false;
            tab.Show();
            return tab;
        }

        static void Fill(GameObject made, RectTransform parent)
        {
            var fill = (RectTransform)made.transform;
            fill.SetParent(parent, false);
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        void OnDisable() { inside = down = false; }
        void OnEnable() { Show(); }

        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) { clicked(); Show(); } }
        public void OnPointerEnter(PointerEventData e) { inside = true; Show(); }
        public void OnPointerExit(PointerEventData e) { inside = false; Show(); }
        public void OnPointerDown(PointerEventData e) { down = true; Show(); }
        public void OnPointerUp(PointerEventData e) { down = false; Show(); }

        void Show()
        {
            if (plate == null || label == null) return;     // still being made
            plate.sprite = down && inside ? pressed : inside ? over : usual;
            label.text = says();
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
