// The three lines in the lower right corner of every window: drag them and the window grows or shrinks with everything in it; a double click brings the
// usual size back. Each window has its own size, kept in PluginData/windows.cfg. Outside a window's own drawing, everything counts in the screen's
// units; a window's width and height count in its own units, which are Of(id, window) times as large.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace KerbachEngineering
{
    internal static class Resize
    {
        const float Smallest = .5f, Most = 3, Readable = .75f, Grip = 18;

        // half the usual size, but on a small screen no smaller than text can be read
        static float Least { get { return Mathf.Max(Smallest, Mathf.Min(1, Readable / Scaled.Whole)); } }

        static ConfigNode file;
        static readonly Dictionary<int, float> sizes = new Dictionary<int, float>();
        static int held;                                    // the window whose corner is being dragged, or 0
        static Vector2 grab;                                // from the window's corner to the pointer, in real pixels
        static int id;                                      // the window being drawn, and its rectangle
        static Rect frame;

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/windows.cfg"); } }

        static float Wanted(int window)
        {
            float size;
            if (sizes.TryGetValue(window, out size)) return size;
            if (file == null) file = (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode();
            if (!float.TryParse(file.GetValue(Name(window)) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out size)) size = 1;
            return sizes[window] = Mathf.Clamp(size, Least, Most);
        }

        static string Name(int window) { return "size_" + window.ToString("X"); }

        /// <summary>How many times its usual size a window has. Never so large that the whole window can't be seen.</summary>
        public static float Of(int window, Rect place)
        {
            return Mathf.Min(Wanted(window), Mathf.Min(Screen.width / place.width, Screen.height / place.height));
        }

        public static void Set(int window, float size) { sizes[window] = Mathf.Clamp(Mathf.Round(size * 100) / 100, Least, Most); }

        /// <summary>The pointer is over the window, or drags its corner: clicks must not reach the craft.</summary>
        public static bool Over(int window, Rect place)
        {
            float size = Of(window, place);
            return held == window || new Rect(place.x, place.y, place.width * size, place.height * size).Contains(Event.current.mousePosition);
        }

        /// <summary>Before each drawing: the whole window stays on the screen, so that its corner can always be reached.</summary>
        public static void Keep(int window, ref Rect place)
        {
            float size = Of(window, place);
            place.x = Mathf.Clamp(place.x, 0, Mathf.Max(0, Screen.width - place.width * size));
            place.y = Mathf.Clamp(place.y, 0, Mathf.Max(0, Screen.height - place.height * size));
        }

        // around the drawing of a window; for GUI.Window
        internal static void Begin(int window, Rect place) { id = window; frame = place; Scaled.Zoom = Of(window, place); }
        internal static void End() { id = 0; Scaled.Zoom = 1; }

        /// <summary>The corner, last thing in a window. For GUI.DragWindow.</summary>
        internal static void Corner()
        {
            if (id == 0) return;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var e = UnityEngine.Event.current;              // real pixels, from the window's upper left corner
            var usual = new Vector2(frame.width, frame.height);
            bool over = new Rect(usual.x - Grip, usual.y - Grip, Grip, Grip).Contains(e.mousePosition / Scaled.Factor);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!over || e.button != 0) break;
                    if (e.clickCount == 2) { Set(id, 1); Save(id); }
                    else { held = id; grab = e.mousePosition - usual * Scaled.Factor; GUIUtility.hotControl = control; GUIUtility.keyboardControl = 0; }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (held != id || GUIUtility.hotControl != control) break;
                    // the size that brings the corner nearest to the pointer, but it stops at the edge of the screen
                    float room = Mathf.Min((Screen.width - frame.x) / usual.x, (Screen.height - frame.y) / usual.y);
                    Set(id, Mathf.Min(Vector2.Dot(e.mousePosition - grab, usual) / usual.sqrMagnitude / Scaled.Whole, Mathf.Floor(room * 100) / 100));
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (held != id || GUIUtility.hotControl != control) break;
                    held = 0; GUIUtility.hotControl = 0; Save(id);
                    e.Use();
                    break;
                case EventType.Repaint:
                    if (held == id && GUIUtility.hotControl != control) { held = 0; Save(id); }      // let go where the window could not see it
                    Color before = GUI.color;
                    GUI.color = over || held == id ? WindowStyle.Chosen : WindowStyle.Quiet;
                    for (int i = 1; i <= 3; i++) GUI.Line(new Vector2(usual.x - 4 - 4 * i, usual.y - 4), new Vector2(usual.x - 4, usual.y - 4 - 4 * i), 1.5f, Texture2D.whiteTexture);
                    GUI.color = before;
                    break;
            }
        }

        // every one of our plugins has its own windows in the same file, so it is read again first
        static void Save(int window)
        {
            file = (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode();
            file.SetValue(Name(window), Wanted(window).ToString("0.00", CultureInfo.InvariantCulture), true);
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
            file.Save(SavedFile);
            Debug.Log("[Kerbach Engineering] Window " + window.ToString("X") + " has size " + Wanted(window).ToString("0.00", CultureInfo.InvariantCulture));
        }
    }
}
