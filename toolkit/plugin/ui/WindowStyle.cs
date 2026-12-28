// The look of every Kerbach Engineering window: an instrument panel, cockpit green with black dials, white lettering and yellow for what is chosen.
// This one file is compiled into each plugin that has a window (see their build.sh), so all windows change together and no plugin needs another.
// A window uses it in two places: GUI.skin = WindowStyle.Skin; before GUI.Window, and WindowStyle.Header(); as the first line of the window itself.
// The pictures are drawn here by code. The two fonts are read from GameData/KerbachEngineering/UI; without them KSP's own font is used.
using System;
using System.IO;
using UnityEngine;

namespace KerbachEngineering
{
    internal static class WindowStyle
    {
        // the colors
        static readonly Color32 Panel = Hex(0x4a5647), Rim = Hex(0x23291f), Bar = Hex(0x1c1f1b), Dial = Hex(0x191b18), DialRim = Hex(0x2f352d),
            Key = Hex(0x2b302a), KeyRim = Hex(0x65725f), KeyLit = Hex(0x3b4239), Yellow = Hex(0xf2c230), YellowLit = Hex(0xffd75a), White = Hex(0xf2f2ea), Lamp = Hex(0x8d9a84);

        public const float BarHigh = 30;
        const string Folder = "GameData/KerbachEngineering/UI/", Logo = "KerbachEngineering/Agencies/kerbach_tab";
        const int TextSize = 12, TitleSize = 18;

        static GUISkin skin;
        static GUIStyle picture, row;

        /// <summary>For GUI.skin, inside OnGUI.</summary>
        public static GUISkin Skin { get { if (skin == null) Make(); return skin; } }

        /// <summary>A button that shows a drawing instead of text.</summary>
        public static GUIStyle Picture { get { if (skin == null) Make(); return picture; } }

        /// <summary>A large button with white labels on it, as in a list; the chosen one gets a yellow frame.</summary>
        public static GUIStyle Row { get { if (skin == null) Make(); return row; } }

        /// <summary>The winged K in the title bar. First thing in every window.</summary>
        public static void Header()
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D logo = GameDatabase.Instance.GetTexture(Logo, false);
            if (logo != null) GUI.DrawTexture(new Rect(9, 3, 24, 24), logo);
        }

        // whatever goes wrong here, the windows still open, in KSP's own look
        static void Make()
        {
            try { Draw(); }
            catch (Exception e)
            {
                Debug.LogError("[Kerbach Engineering] The look of the windows could not be made: " + e);
                skin = HighLogic.Skin; picture = row = skin.button;
            }
        }

        static void Draw()
        {
            Font text = Read("B612-Regular.ttf"), title = Read("RacingSansOne-Regular.ttf");
            skin = UnityEngine.Object.Instantiate(HighLogic.Skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            if (text != null) skin.font = text;

            GUIStyle s = skin.window = Style(title != null ? title : text, title != null ? TitleSize : TextSize, TextAnchor.UpperLeft, new RectOffset(40, 100, title != null ? 5 : 8, 0), new RectOffset(6, 6, 34, 6));
            Paint(s, White, WindowPicture(), null, null, White, null);
            s.onNormal.background = s.normal.background; s.onNormal.textColor = White;             // the window in front

            skin.label = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(3, 0, 5, 0), new RectOffset());
            skin.label.normal.textColor = White; skin.label.wordWrap = true; skin.label.clipping = TextClipping.Overflow;

            skin.box = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(4, 4, 4, 4), new RectOffset(5, 5, 5, 5));
            Paint(skin.box, White, Plate(16, 16, 3, Dial, DialRim, 2), null, null, White, null);

            s = skin.button = Style(text, TextSize, TextAnchor.MiddleCenter, new RectOffset(3, 3, 0, 1), new RectOffset(5, 5, 5, 5));
            Paint(s, White, Plate(16, 16, 3, Key, KeyRim, 1), Plate(16, 16, 3, KeyLit, Lamp, 1), Plate(16, 16, 3, Bar, Yellow, 1), Bar, Plate(16, 16, 3, Yellow, Yellow, 1), Plate(16, 16, 3, YellowLit, YellowLit, 1));

            picture = Style(text, TextSize, TextAnchor.MiddleCenter, new RectOffset(), new RectOffset(5, 5, 5, 5));
            Paint(picture, White, Plate(16, 16, 3, Dial, DialRim, 2), Plate(16, 16, 3, Key, Lamp, 2), Plate(16, 16, 3, Bar, Yellow, 2), White, Plate(16, 16, 3, Key, Yellow, 2));
            row = new GUIStyle(picture);

            // the lamp keeps its size and place at the upper left; everything right of it and below is empty and stretches
            s = skin.toggle = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(24, 0, 5, 0), new RectOffset(22, 1, 23, 1));
            s.clipping = TextClipping.Overflow;
            Paint(s, White, LampPicture(false, Lamp), LampPicture(false, White), LampPicture(false, Yellow), White, LampPicture(true, Lamp), LampPicture(true, White));

            s = skin.textField = Style(text, TextSize, TextAnchor.MiddleLeft, new RectOffset(6, 3, 0, 1), new RectOffset(5, 5, 5, 5));
            Paint(s, White, Plate(16, 16, 2, Dial, DialRim, 1), Plate(16, 16, 2, Dial, Lamp, 1), null, White, null);
            Texture2D typing = Plate(16, 16, 2, Dial, Yellow, 1);
            s.focused.background = s.onFocused.background = typing; s.focused.textColor = s.onFocused.textColor = White;
            s.clipping = TextClipping.Clip;

            // a dark groove, 4 pixels of a slider's 14, and a white grip a little taller than that
            s = skin.horizontalSlider = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(0, 0, -1, -1), new RectOffset(3, 3, 0, 0));
            Paint(s, White, Drawn(12, 14, (x, y) => Over(new Color32(), Dial, Inside(x, y - 5, 12, 4, 2))), null, null, White, null);
            s = skin.horizontalSliderThumb = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(6, 6, 0, 0), new RectOffset(4, 4, 4, 4));
            s.fixedWidth = 12;
            Paint(s, White, Plate(12, 16, 2, White, Rim, 1), Plate(12, 16, 2, YellowLit, Rim, 1), Plate(12, 16, 2, Yellow, Rim, 1), White, null);

            s = skin.verticalScrollbar = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(2, 2, 2, 2), new RectOffset(5, 5, 5, 5));
            s.fixedWidth = 14; s.margin = new RectOffset(4, 0, 0, 0);
            Paint(s, White, Plate(14, 14, 4, Dial, Dial, 1), null, null, White, null);
            s = skin.verticalScrollbarThumb = Style(text, TextSize, TextAnchor.UpperLeft, new RectOffset(0, 0, 12, 12), new RectOffset(4, 4, 4, 4));
            Paint(s, White, Plate(10, 10, 3, KeyRim, KeyRim, 1), Plate(10, 10, 3, Lamp, Lamp, 1), Plate(10, 10, 3, Yellow, Yellow, 1), White, null);
            skin.verticalScrollbarUpButton = new GUIStyle(); skin.verticalScrollbarDownButton = new GUIStyle();
            skin.scrollView = new GUIStyle();

            skin.settings.cursorColor = White; skin.settings.selectionColor = new Color(.95f, .76f, .19f, .4f);
        }

        static Font Read(string name)
        {
            string path = Path.Combine(KSPUtil.ApplicationRootPath, Folder + name);
            if (!File.Exists(path)) { Debug.LogWarning("[Kerbach Engineering] " + path + " is missing; its windows use KSP's font"); return null; }
            return new Font(Path.GetFullPath(path)) { hideFlags = HideFlags.HideAndDontSave };
        }

        static GUIStyle Style(Font font, int size, TextAnchor anchor, RectOffset padding, RectOffset border)
        {
            // with KSP's font, its own size
            return new GUIStyle { font = font, fontSize = font == null ? 0 : size, alignment = anchor, padding = padding, border = border, richText = true, clipping = TextClipping.Clip };
        }

        // over and pressed: null for the usual picture; on: for one that is switched on
        static void Paint(GUIStyle s, Color text, Texture2D usual, Texture2D over, Texture2D pressed, Color onText, Texture2D on, Texture2D onOver = null)
        {
            s.normal.background = usual; s.hover.background = over != null ? over : usual; s.active.background = pressed != null ? pressed : s.hover.background; s.focused.background = usual;
            s.normal.textColor = s.hover.textColor = s.active.textColor = s.focused.textColor = text;
            if (on == null) return;
            s.onNormal.background = s.onFocused.background = on; s.onHover.background = s.onActive.background = onOver != null ? onOver : on;
            s.onNormal.textColor = s.onHover.textColor = s.onActive.textColor = s.onFocused.textColor = onText;
        }

        // ---- the pictures; x to the right and y down, from the upper left

        internal static Color32 Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

        // how much of this pixel lies inside a box with round corners, 0 to 1
        static float Inside(int x, int y, float wide, float high, float round)
        {
            float px = Math.Abs(x + .5f - wide / 2) - wide / 2 + round, py = Math.Abs(y + .5f - high / 2) - high / 2 + round;
            float outside = (float)Math.Sqrt(Math.Max(px, 0) * Math.Max(px, 0) + Math.Max(py, 0) * Math.Max(py, 0)) + Math.Min(Math.Max(px, py), 0) - round;
            return Math.Max(0, Math.Min(1, .5f - outside));
        }

        static Color32 Over(Color32 under, Color32 top, float share)
        {
            if (under.a == 0) return new Color32(top.r, top.g, top.b, (byte)(255 * share + .5f));
            return new Color32((byte)(under.r + (top.r - under.r) * share), (byte)(under.g + (top.g - under.g) * share), (byte)(under.b + (top.b - under.b) * share), under.a);
        }

        static Color32 Framed(int x, int y, int wide, int high, float round, Color32 fill, Color32 rim, int thick)
        {
            Color32 outer = Over(new Color32(), rim, Inside(x, y, wide, high, round));
            return outer.a == 0 ? outer : Over(outer, fill, Inside(x - thick, y - thick, wide - 2 * thick, high - 2 * thick, Math.Max(round - thick, 0)));
        }

        static Texture2D Plate(int wide, int high, float round, Color32 fill, Color32 rim, int thick) { return Drawn(wide, high, (x, y) => Framed(x, y, wide, high, round, fill, rim, thick)); }

        static Texture2D WindowPicture() { return Drawn(16, 48, (x, y) => Framed(x, y, 16, 48, 4, y < BarHigh ? Bar : Panel, Rim, 1)); }

        static Texture2D LampPicture(bool on, Color32 ring)
        {
            return Drawn(24, 25, (x, y) =>
            {
                Color32 lamp = Framed(x - 3, y - 5, 15, 15, 7.5f, Dial, ring, 1);
                return on && lamp.a > 0 ? Over(lamp, Yellow, Inside(x - 6, y - 8, 9, 9, 4.5f)) : lamp;
            });
        }

        static Texture2D Drawn(int wide, int high, Func<int, int, Color32> color)
        {
            var pixels = new Color32[wide * high];
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) pixels[(high - 1 - y) * wide + x] = color(x, y);     // a texture starts at the lower left
            var made = new Texture2D(wide, high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(pixels); made.Apply();
            return made;
        }
    }
}
