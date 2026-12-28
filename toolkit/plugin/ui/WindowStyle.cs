// The look of every Kerbach Engineering window: an instrument panel, cockpit green with black dials, white lettering and yellow for what is chosen.
// This one file is compiled into each plugin that has a window (see their build.sh), so all windows change together and no plugin needs another.
// A window uses it in two places: GUI.skin = WindowStyle.Skin; before GUI.Window, and WindowStyle.Header(title); as the first line of the window itself,
// whose own title stays "". The pictures are drawn here by code. KSP can't load a font from a file (it comes out empty, without an error), so the
// titles are drawn letter by letter from UI/title.png (toolkit/title_letters.py), and all other text is in a font of the computer's own.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering
{
    internal static class WindowStyle
    {
        // the colors
        static readonly Color32 Panel = Hex(0x4a5647), Rim = Hex(0x23291f), Bar = Hex(0x1c1f1b), Dial = Hex(0x191b18), DialRim = Hex(0x2f352d),
            Key = Hex(0x2b302a), KeyRim = Hex(0x65725f), KeyLit = Hex(0x3b4239), Yellow = Hex(0xf2c230), YellowLit = Hex(0xffd75a), White = Hex(0xf2f2ea), Lamp = Hex(0x8d9a84);

        public const float BarHigh = 30;
        const string Logo = "KerbachEngineering/Agencies/kerbach_tab", Letters = "KerbachEngineering/UI/title", LargeLetters = "KerbachEngineering/UI/title2";
        // title.png, and title2.png at twice the size: the letters from ! on, ten in a row, in squares of 25 pixels; each starts 4 pixels in. Widths: A = 0 pixels, B = 1...
        const string Widths = "FIMLNNEGGFIFHFGMHLLLKLKLLFFHHHJNLLMMJJMMGLLJPMMLMLLKLKRLKKFLFIKFKLJKKHKLFFLFQLKLKJJHLJPJJJGEGI";
        const int Cell = 25, Across = 10, Sheet = 256, Space = 5;
        // the first one this computer has, and its size: Windows, then Mac, then Linux
        static readonly string[] Fonts = { "Bahnschrift", "Segoe UI", "Helvetica Neue", "Noto Sans", "DejaVu Sans" };
        static readonly int[] Sizes = { 13, 12, 12, 12, 11 };
        static Font font;
        static int fontSize, textSize;                      // the font's size in units, and in pixels for the look that is being made
        static float made;                                  // the scale the skin was drawn for; the picture sizes below are for scale 1


        // one look for each size of window in use, the last few of them; below, the one for the size that is being drawn
        class Look { public float made; public int used; public GUISkin skin; public GUIStyle picture, row; public List<Texture2D> pictures = new List<Texture2D>(); }
        static readonly List<Look> looks = new List<Look>();
        const int MostLooks = 12;
        static List<Texture2D> pictures;
        static GUISkin skin;
        static GUIStyle picture, row;

        public static Color Chosen { get { return Yellow; } }
        public static Color Quiet { get { return Lamp; } }

        /// <summary>For GUI.skin, inside OnGUI.</summary>
        public static GUISkin Skin { get { Ready(); return skin; } }

        /// <summary>A button that shows a drawing instead of text.</summary>
        public static GUIStyle Picture { get { Ready(); return picture; } }

        /// <summary>A large button with white labels on it, as in a list; the chosen one gets a yellow frame.</summary>
        public static GUIStyle Row { get { Ready(); return row; } }

        /// <summary>The title bar: the winged K and the window's name. First thing in every window.</summary>
        public static void Header(string title)
        {
            if (Event.current.type != EventType.Repaint) return;
            Texture2D logo = GameDatabase.Instance.GetTexture(Logo, false), letters = GameDatabase.Instance.GetTexture(made > 1.05f ? LargeLetters : Letters, false);
            if (logo != null) GUI.DrawTexture(new Rect(9, 3, 24, 24), logo);
            if (letters == null) { GUI.Label(new Rect(40, 3, 250, 25), title); return; }
            float x = 40;
            foreach (char letter in title)
            {
                int place = letter - '!';
                if (place < 0 || place >= Widths.Length) { x += Space; continue; }
                GUI.DrawTextureWithTexCoords(new Rect(x - 4, 3, Cell, Cell), letters, new Rect(place % Across * Cell / (float)Sheet, 1 - (place / Across + 1) * Cell / (float)Sheet, Cell / (float)Sheet, Cell / (float)Sheet));
                x += Widths[place] - 'A';
            }
        }

        static void Ready()
        {
            if (skin != null && made == Scaled.Factor) return;
            made = Scaled.Factor;
            Look look = looks.Find(l => l.made == made && l.skin != null);
            if (look == null)
            {
                look = new Look { made = made };
                pictures = look.pictures;
                Make();
                look.skin = skin; look.picture = picture; look.row = row;
                looks.Add(look);
                if (looks.Count > MostLooks) Forget();
            }
            skin = look.skin; picture = look.picture; row = look.row; look.used = Time.frameCount;
        }

        // the look that was not used for the longest time; one from the last frames may still be on the screen
        static void Forget()
        {
            Look old = looks[0];
            foreach (Look look in looks) if (look.used < old.used && look.made != made) old = look;
            if (old.made == made || old.used > Time.frameCount - 3) return;
            looks.Remove(old);
            foreach (Texture2D one in old.pictures) UnityEngine.Object.Destroy(one);
            if (old.skin != null && old.skin != HighLogic.Skin) UnityEngine.Object.Destroy(old.skin);
        }

        // units to whole pixels
        static int Px(float units) { return units == 0 ? 0 : Math.Max(1, Mathf.RoundToInt(units * made)); }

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
            Font text = Find();
            skin = UnityEngine.Object.Instantiate(HighLogic.Skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            if (text != null) skin.font = text;

            GUIStyle s = skin.window = Style(text, TextAnchor.UpperLeft, new RectOffset(), new RectOffset(6, 6, 34, 6));
            Paint(s, White, WindowPicture(), null, null, White, null);
            s.onNormal.background = s.normal.background; s.onNormal.textColor = White;             // the window in front

            skin.label = Style(text, TextAnchor.UpperLeft, new RectOffset(3, 0, 5, 0), new RectOffset());
            skin.label.normal.textColor = White; skin.label.wordWrap = true; skin.label.clipping = TextClipping.Overflow;

            skin.box = Style(text, TextAnchor.UpperLeft, new RectOffset(4, 4, 4, 4), new RectOffset(5, 5, 5, 5));
            Paint(skin.box, White, Plate(16, 16, 3, Dial, DialRim, 2), null, null, White, null);

            s = skin.button = Style(text, TextAnchor.MiddleCenter, new RectOffset(3, 3, 0, 1), new RectOffset(5, 5, 5, 5));
            Paint(s, White, Plate(16, 16, 3, Key, KeyRim, 1), Plate(16, 16, 3, KeyLit, Lamp, 1), Plate(16, 16, 3, Bar, Yellow, 1), Bar, Plate(16, 16, 3, Yellow, Yellow, 1), Plate(16, 16, 3, YellowLit, YellowLit, 1));

            picture = Style(text, TextAnchor.MiddleCenter, new RectOffset(), new RectOffset(5, 5, 5, 5));
            Paint(picture, White, Plate(16, 16, 3, Dial, DialRim, 2), Plate(16, 16, 3, Key, Lamp, 2), Plate(16, 16, 3, Bar, Yellow, 2), White, Plate(16, 16, 3, Key, Yellow, 2));
            row = new GUIStyle(picture);

            // the lamp keeps its size and place at the upper left; everything right of it and below is empty and stretches
            s = skin.toggle = Style(text, TextAnchor.UpperLeft, new RectOffset(24, 0, 5, 0), new RectOffset(22, 1, 23, 1));
            s.clipping = TextClipping.Overflow;
            Paint(s, White, LampPicture(false, Lamp), LampPicture(false, White), LampPicture(false, Yellow), White, LampPicture(true, Lamp), LampPicture(true, White));

            s = skin.textField = Style(text, TextAnchor.MiddleLeft, new RectOffset(6, 3, 0, 1), new RectOffset(5, 5, 5, 5));
            Paint(s, White, Plate(16, 16, 2, Dial, DialRim, 1), Plate(16, 16, 2, Dial, Lamp, 1), null, White, null);
            Texture2D typing = Plate(16, 16, 2, Dial, Yellow, 1);
            s.focused.background = s.onFocused.background = typing; s.focused.textColor = s.onFocused.textColor = White;
            s.clipping = TextClipping.Clip;

            // a dark groove, 4 pixels of a slider's 14, and a white grip a little taller than that
            s = skin.horizontalSlider = Style(text, TextAnchor.UpperLeft, new RectOffset(0, 0, -1, -1), new RectOffset(3, 3, 0, 0));
            Paint(s, White, Drawn(Px(12), Px(14), (x, y) => Over(new Color32(), Dial, Inside(x, y - Px(5), Px(12), Px(4), Px(4) / 2f))), null, null, White, null);
            s = skin.horizontalSliderThumb = Style(text, TextAnchor.UpperLeft, new RectOffset(6, 6, 0, 0), new RectOffset(4, 4, 4, 4));
            s.fixedWidth = Px(12);
            Paint(s, White, Plate(12, 16, 2, White, Rim, 1), Plate(12, 16, 2, YellowLit, Rim, 1), Plate(12, 16, 2, Yellow, Rim, 1), White, null);

            s = skin.verticalScrollbar = Style(text, TextAnchor.UpperLeft, new RectOffset(2, 2, 2, 2), new RectOffset(5, 5, 5, 5));
            s.fixedWidth = Px(14); s.margin = Px(new RectOffset(4, 0, 0, 0));
            Paint(s, White, Plate(14, 14, 4, Dial, Dial, 1), null, null, White, null);
            s = skin.verticalScrollbarThumb = Style(text, TextAnchor.UpperLeft, new RectOffset(0, 0, 12, 12), new RectOffset(4, 4, 4, 4));
            Paint(s, White, Plate(10, 10, 3, KeyRim, KeyRim, 1), Plate(10, 10, 3, Lamp, Lamp, 1), Plate(10, 10, 3, Yellow, Yellow, 1), White, null);
            skin.verticalScrollbarUpButton = new GUIStyle(); skin.verticalScrollbarDownButton = new GUIStyle();
            skin.scrollView = new GUIStyle();

            skin.settings.cursorColor = White; skin.settings.selectionColor = new Color(.95f, .76f, .19f, .4f);
        }

        // null: KSP's own font
        static Font Find()
        {
            // the same font does for every size
            if (font != null) { textSize = Px(fontSize); Tell(font.name); return font; }
            string[] here = Font.GetOSInstalledFontNames();
            for (int i = 0; i < Fonts.Length; i++)
            {
                if (Array.IndexOf(here, Fonts[i]) < 0) continue;
                font = Font.CreateDynamicFontFromOSFont(Fonts[i], Px(Sizes[i]));
                // an empty font is no error for Unity, only text without width
                if (font == null || !font.dynamic || new GUIStyle { font = font, fontSize = Px(Sizes[i]) }.CalcSize(new GUIContent("Kerbach")).x < 15) continue;
                font.hideFlags = HideFlags.HideAndDontSave; font.name = Fonts[i]; fontSize = Sizes[i]; textSize = Px(fontSize);
                Tell(font.name);
                return font;
            }
            font = null;
            Debug.Log("[Kerbach Engineering] Windows use KSP's font");
            return null;
        }

        // not for each step while a window is being resized
        static void Tell(string name) { if (Scaled.Zoom == 1) Debug.Log("[Kerbach Engineering] Windows use the font " + name + ", scale " + made.ToString("0.00")); }

        static RectOffset Px(RectOffset r) { return new RectOffset(Signed(r.left), Signed(r.right), Signed(r.top), Signed(r.bottom)); }
        static int Signed(int units) { return units < 0 ? -Px(-units) : Px(units); }

        static GUIStyle Style(Font font, TextAnchor anchor, RectOffset padding, RectOffset border)
        {
            // with KSP's font, its own size
            return new GUIStyle { font = font, fontSize = font == null ? 0 : textSize, alignment = anchor, padding = Px(padding), border = Px(border), richText = true, clipping = TextClipping.Clip };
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

        static Texture2D Plate(int wide, int high, float round, Color32 fill, Color32 rim, int thick) { return Drawn(Px(wide), Px(high), (x, y) => Framed(x, y, Px(wide), Px(high), round * made, fill, rim, Px(thick))); }

        static Texture2D WindowPicture() { return Drawn(Px(16), Px(48), (x, y) => Framed(x, y, Px(16), Px(48), 4 * made, y < Px(BarHigh) ? Bar : Panel, Rim, Px(1))); }

        static Texture2D LampPicture(bool on, Color32 ring)
        {
            int left = Px(3), top = Px(5), size = Px(15), edge = Px(3);
            return Drawn(Px(24), Px(25), (x, y) =>
            {
                Color32 lamp = Framed(x - left, y - top, size, size, size / 2f, Dial, ring, Px(1));
                return on && lamp.a > 0 ? Over(lamp, Yellow, Inside(x - left - edge, y - top - edge, size - 2 * edge, size - 2 * edge, size / 2f - edge)) : lamp;
            });
        }

        static Texture2D Drawn(int wide, int high, Func<int, int, Color32> color)
        {
            var pixels = new Color32[wide * high];
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) pixels[(high - 1 - y) * wide + x] = color(x, y);     // a texture starts at the lower left
            var made = new Texture2D(wide, high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(pixels); made.Apply();
            WindowStyle.pictures.Add(made);
            return made;
        }
    }
}
