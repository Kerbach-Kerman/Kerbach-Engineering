// The list of ready-made shapes (ReadyShapes.cs) beside the Shape window of a wing or fuselage: a search box, the filters of the parts tab (../catalog)
// and a picture of each. A click gives the shape to the part in the Shape window, which owns this window: it opens, draws and closes it.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering
{
    public static class ReadyWindow
    {
        const string Lock = "KerbachReadyShapes";
        const float Wide = 600, High = 620, Pad = 12, Inner = Wide - 2 * Pad, Line = Choices.Line, Step = Choices.Step, Row = 68, PictureWide = 150, PictureHigh = 52;
        const int Id = 0x4B455253, Sharp = 2;                   // Sharp: the pictures have this many pixels per unit, for large screens

        static bool open, wings;
        static List<ReadyShape> all;                            // of both windows
        static readonly Dictionary<ReadyShape, Texture2D> pictures = new Dictionary<ReadyShape, Texture2D>();
        static string typed = "";
        static int era = Catalog.All, country = Catalog.All;
        static readonly int[] kinds = { Catalog.All, Catalog.All };     // of the fuselage's window and of the wing's
        static bool older;
        static Rect window = new Rect(900, 100, Wide, High);
        static bool placed;
        static Vector2 scroll;

        static int Kind { get { return kinds[wings ? 1 : 0]; } set { kinds[wings ? 1 : 0] = value; } }

        /// <summary>Whether it is open for this window.</summary>
        public static bool IsOpen(bool forWings) { return open && wings == forWings; }

        /// <summary>The pointer is over it: nothing behind it may react.</summary>
        public static bool Over { get { return open && Resize.Over(Id, window); } }

        /// <summary>From the button of a Shape window, whose place is owner.</summary>
        public static void Toggle(bool forWings, int ownerId, Rect owner)
        {
            if (IsOpen(forWings)) { Close(); return; }
            open = true; wings = forWings; scroll = Vector2.zero;
            if (all == null) Load();
            if (placed) return;
            // beside the Shape window, where there is more room
            float right = owner.x + owner.width * Resize.Of(ownerId, owner) + 8, own = Wide * Resize.Of(Id, window);
            window.position = new Vector2(right + own <= Screen.width ? right : owner.x >= own + 8 ? owner.x - own - 8 : Screen.width - own, owner.y);
            placed = true;
        }

        public static void Close()
        {
            if (!open) return;
            open = false;
            InputLockManager.RemoveControlLock(Lock);
        }

        static void Load()
        {
            all = new List<ReadyShape>();
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("KERBACH_READY_SHAPE"))
            {
                ConfigNode n = node;
                ReadyShape shape = ReadyShape.Read(name => n.HasValue(name) ? n.GetValue(name) : null, n.GetValues("station"));
                if (shape != null) all.Add(shape); else Debug.LogWarning("[KerbachShapes] The ready-made shape " + n.GetValue("title") + " could not be read");
            }
        }

        static bool Fits(ReadyShape shape, int era, int kind, int country) { return shape.isWing == wings && Catalog.Fits(shape.entry, era, kind, country, older) && shape.Has(typed); }
        static int Count(int era, int kind, int country) { int count = 0; foreach (ReadyShape shape in all) if (Fits(shape, era, kind, country)) count++; return count; }

        /// <summary>From the Shape window's OnGUI, after its own window. Returns the shape that was clicked, or null.</summary>
        public static ReadyShape Draw(bool forWings)
        {
            if (!IsOpen(forWings)) return null;
            GUI.skin = WindowStyle.Skin;
            window.width = Wide; window.height = Mathf.Min(High, Screen.height - 60);
            Resize.Keep(Id, ref window);
            window = GUI.Window(Id, window, Window, "");
            // while the pointer is over it, clicks and letters typed into the search must not reach the craft
            if (Over) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
            ReadyShape shape = clicked; clicked = null;
            return shape;
        }
        static ReadyShape clicked;                              // Unity draws the window after OnGUI, so the owner hears of it the next time

        static void Window(int id)
        {
            WindowStyle.Header("Ready-made Shapes");
            if (GUI.Button(new Rect(Wide - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            float y = 36;
            GUI.Label(new Rect(Pad, y, 50, Line), "Search");
            string before = typed;
            typed = GUI.TextField(new Rect(Pad + 52, y, 240, Line), typed, 40);
            bool wasOlder = older;
            older = GUI.Toggle(new Rect(Pad + 302, y, 150, Line), older, new GUIContent("Earlier eras too", "Also shows shapes from the eras before the chosen one"));
            GUI.enabled = typed != "" || era != Catalog.All || country != Catalog.All || Kind != Catalog.All;
            if (GUI.Button(new Rect(Wide - Pad - 80, y, 80, Line), "Show all")) { typed = ""; era = country = Kind = Catalog.All; scroll = Vector2.zero; GUIUtility.keyboardControl = 0; }
            GUI.enabled = true;
            y += Step + 4;

            int e = era, k = Kind, c = country;
            string[] titles = wings ? ReadyShape.WingKinds : ReadyShape.BodyKinds;
            Kind = Choices.Draw(Pad, ref y, Inner, "All kinds", new List<string>(titles), null, titles.Length + 1, false, k, i => Count(e, i, c));
            era = Choices.Draw(Pad, ref y, Inner, "All eras", Choices.Titles(Catalog.Eras), null, 6, false, e, i => Count(i, k, c));
            country = Choices.Draw(Pad, ref y, Inner, "All", Choices.Titles(Catalog.Countries), null, 8, false, c, i => Count(e, k, i));
            if (typed != before || older != wasOlder || era != e || Kind != k || country != c) scroll = Vector2.zero;
            y += 4;

            List<ReadyShape> shown = all.FindAll(s => Fits(s, era, Kind, country));
            var frame = new Rect(Pad, y, Inner, window.height - y - 38);
            if (shown.Count == 0) GUI.Label(new Rect(Pad, y, Inner, Line), "Nothing fits this search and these choices.");
            scroll = GUI.BeginScrollView(frame, scroll, new Rect(0, 0, Inner - 22, shown.Count * Row));
            for (int i = 0; i < shown.Count; i++) DrawShape(shown[i], i * Row, Inner - 24);
            GUI.EndScrollView();
            GUI.Label(new Rect(Pad, window.height - 32, Inner, Line), GUI.tooltip != "" ? GUI.tooltip : "Click one to give your part its shape. Ctrl+Z brings the old shape back.");
            GUI.DragWindow();
        }

        static void DrawShape(ReadyShape shape, float y, float width)
        {
            if (GUI.Button(new Rect(0, y, width, Row - 4), new GUIContent("", ""), WindowStyle.Row)) { clicked = shape; GUIUtility.keyboardControl = 0; }
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(new Rect(8, y + (Row - 4 - PictureHigh) / 2, PictureWide, PictureHigh), Picture(shape));
            float x = PictureWide + 20, w = width - x - 4;
            GUI.Label(new Rect(x, y + 1, w, 22), "<b>" + shape.title + "</b>");
            GUI.Label(new Rect(x, y + 20, w, 22), shape.Origin + (shape.note == "" ? "" : " · " + shape.note));
            GUI.Label(new Rect(x, y + 39, w, 22), shape.figures);
        }

        static Texture2D Picture(ReadyShape shape)
        {
            Texture2D made;
            if (pictures.TryGetValue(shape, out made) && made != null) return made;
            int wide = (int)PictureWide * Sharp, high = (int)PictureHigh * Sharp;
            float[] fill = shape.Paint(wide, high);
            var pixels = new Color32[wide * high];
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++) pixels[(high - 1 - y) * wide + x] = new Color32(242, 242, 234, (byte)(fill[y * wide + x] * 255));      // a texture starts at the lower left
            made = new Texture2D(wide, high, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            made.SetPixels32(pixels); made.Apply();
            return pictures[shape] = made;
        }
    }
}
