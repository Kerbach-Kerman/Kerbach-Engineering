// Lets every window and handle grow with the screen. Inside this mod the names GUI, Event and Screen mean the classes below, not Unity's: all of our code
// counts in units, one pixel each on a screen 1080 pixels high, and only here do units become real pixels. So text and frames are drawn at their
// real size and stay sharp. Input.mousePosition and the cameras still count in real pixels: ScreenPointToRay(Input.mousePosition) is right as it is.
using UnityEngine;
using Real = UnityEngine.GUI;

namespace KerbachEngineering
{
    internal static class Scaled
    {
        const float Usual = 1080, Tallest = 800, Widest = 800;      // Tallest, Widest: room for the largest window

        /// <summary>The size the player gave the window that is being drawn (Resize.cs); 1 outside of windows.</summary>
        public static float Zoom = 1;

        /// <summary>Real pixels per unit.</summary>
        public static float Factor { get { return Whole * Zoom; } }

        /// <summary>The same outside of windows. Below 1080 pixels it stays 1 for as long as the largest window fits.</summary>
        public static float Whole { get { return For(UnityEngine.Screen.width, UnityEngine.Screen.height); } }

        internal static float For(float wide, float high)
        {
            return Mathf.Max(.5f, Mathf.Min(high >= Usual ? high / Usual : Mathf.Min(1, high / Tallest), wide / Widest));
        }

        /// <summary>Whole pixels, so that frames stay sharp.</summary>
        public static Rect Pixels(Rect r)
        {
            float f = Factor;
            return Rect.MinMaxRect(Mathf.Round(r.xMin * f), Mathf.Round(r.yMin * f), Mathf.Round(r.xMax * f), Mathf.Round(r.yMax * f));
        }

        /// <summary>For lines and drawings, which may lie between pixels.</summary>
        public static Rect Exact(Rect r) { float f = Factor; return new Rect(r.x * f, r.y * f, r.width * f, r.height * f); }
    }

    internal static class Screen
    {
        public static float width { get { return UnityEngine.Screen.width / Scaled.Whole; } }
        public static float height { get { return UnityEngine.Screen.height / Scaled.Whole; } }
    }

    internal class Event
    {
        static readonly Event one = new Event();
        public static Event current { get { return one; } }
        public EventType type { get { return UnityEngine.Event.current.type; } }
        public int button { get { return UnityEngine.Event.current.button; } }
        public Vector2 mousePosition { get { return UnityEngine.Event.current.mousePosition / Scaled.Factor; } }
        public EventType GetTypeForControl(int control) { return UnityEngine.Event.current.GetTypeForControl(control); }
        public void Use() { UnityEngine.Event.current.Use(); }
    }

    internal static class GUI
    {
        public static GUISkin skin { get { return Real.skin; } set { Real.skin = value; } }
        public static Color color { get { return Real.color; } set { Real.color = value; } }
        public static Color contentColor { get { return Real.contentColor; } set { Real.contentColor = value; } }
        public static bool enabled { get { return Real.enabled; } set { Real.enabled = value; } }
        public static string tooltip { get { return Real.tooltip; } }

        public static void Label(Rect r, string text) { Real.Label(Scaled.Pixels(r), text); }
        public static void Label(Rect r, GUIContent text) { Real.Label(Scaled.Pixels(r), text); }
        public static void Box(Rect r, GUIContent text) { Real.Box(Scaled.Pixels(r), text); }
        public static bool Button(Rect r, string text) { return Real.Button(Scaled.Pixels(r), text); }
        public static bool Button(Rect r, GUIContent text) { return Real.Button(Scaled.Pixels(r), text); }
        public static bool Button(Rect r, GUIContent text, GUIStyle style) { return Real.Button(Scaled.Pixels(r), text, style); }
        public static bool Toggle(Rect r, bool on, string text) { return Real.Toggle(Scaled.Pixels(r), on, text); }
        public static bool Toggle(Rect r, bool on, GUIContent text) { return Real.Toggle(Scaled.Pixels(r), on, text); }
        public static bool Toggle(Rect r, bool on, string text, GUIStyle style) { return Real.Toggle(Scaled.Pixels(r), on, text, style); }
        public static bool Toggle(Rect r, bool on, GUIContent text, GUIStyle style) { return Real.Toggle(Scaled.Pixels(r), on, text, style); }
        public static string TextField(Rect r, string text, int most) { return Real.TextField(Scaled.Pixels(r), text, most); }
        public static float HorizontalSlider(Rect r, float value, float left, float right) { return Real.HorizontalSlider(Scaled.Pixels(r), value, left, right); }

        public static Vector2 BeginScrollView(Rect r, Vector2 scroll, Rect inside)
        {
            float f = Scaled.Factor;
            return Real.BeginScrollView(Scaled.Pixels(r), scroll * f, Scaled.Pixels(inside)) / f;
        }
        public static void EndScrollView() { Real.EndScrollView(); }

        public static Rect Window(int id, Rect r, Real.WindowFunction draw, string title)
        {
            float f = Scaled.Whole, size = f * Resize.Of(id, r);
            GUISkin before = Real.skin;
            Resize.Begin(id, r); Real.skin = WindowStyle.Skin;
            // Unity calls this later, after everything else
            Real.WindowFunction inside = i => { Resize.Begin(id, r); try { draw(i); } finally { Resize.End(); } };
            Rect now;
            try { now = Real.Window(id, new Rect(Mathf.Round(r.x * f), Mathf.Round(r.y * f), Mathf.Round(r.width * size), Mathf.Round(r.height * size)), inside, title); }
            finally { Resize.End(); Real.skin = before; }
            return new Rect(now.x / f, now.y / f, r.width, r.height);
        }
        /// <summary>Last thing in every window: the corner that changes its size, and the rest of it moves it.</summary>
        public static void DragWindow() { Resize.Corner(); Real.DragWindow(); }

        public static void DrawTexture(Rect r, Texture2D picture) { Real.DrawTexture(Scaled.Exact(r), picture); }
        public static void DrawTextureWithTexCoords(Rect r, Texture2D picture, Rect part) { Real.DrawTextureWithTexCoords(Scaled.Pixels(r), picture, part); }

        /// <summary>A straight line, which Unity can only draw as a turned rectangle.</summary>
        public static void Line(Vector2 a, Vector2 b, float width, Texture2D white)
        {
            Matrix4x4 before = Real.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg, a * Scaled.Factor);
            DrawTexture(new Rect(a.x, a.y - width / 2, (b - a).magnitude, width), white);
            Real.matrix = before;
        }
    }
}
