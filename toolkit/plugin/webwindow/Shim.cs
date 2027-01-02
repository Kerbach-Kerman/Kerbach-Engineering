// Stands in for Unity, KSP and our window look (Scaled, WindowStyle, Resize), so that the real DesignerWindow.cs runs in a browser. Every call becomes one
// drawing order in Ui.ops, which page.html paints on a canvas. One unit is one unit; the page does the scaling.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public Vector2 position { get { return new Vector2(x, y); } set { x = value.x; y = value.y; } }
        public Vector2 center { get { return new Vector2(x + width / 2, y + height / 2); } }
        public float xMin { get { return x; } }
        public float yMin { get { return y; } }
        public float xMax { get { return x + width; } }
        public float yMax { get { return y + height; } }
        public static Rect MinMaxRect(float a, float b, float c, float d) { return new Rect(a, b, c - a, d - b); }
        public bool Contains(Vector2 p) { return p.x >= x && p.y >= y && p.x < x + width && p.y < y + height; }
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1, 1); } }
        public static implicit operator Color(Color32 c) { return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); }
    }
    public enum EventType { Repaint, MouseDown, MouseDrag, MouseUp, Wheel, Used }
    public class GUIContent { public static GUIContent none = new GUIContent(""); public string text; public GUIContent(string t, string h = "") { text = t; } }
    public class GUIStyle { public string name; }
    public class GUISkin { public GUIStyle button = new GUIStyle { name = "button" }; }
    public static class GUIUtility { public static int keyboardControl; }
    public static class Time { public static float realtimeSinceStartup; public static int frameCount; }
    public static class Input { public static bool down; public static bool GetMouseButton(int i) { return i == 0 && down; } }
    public static class Debug { public static void Log(object o) { } public static void LogError(object o) { } public static void LogWarning(object o) { } }
    public class Object { public static void Destroy(object o) { } }
    public enum HideFlags { HideAndDontSave } public enum TextureFormat { RGBA32 } public enum FilterMode { Bilinear } public enum TextureWrapMode { Clamp }
    public class Texture2D : Object
    {
        public static readonly Texture2D whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        public HideFlags hideFlags; public FilterMode filterMode; public TextureWrapMode wrapMode; public List<object[]> shapes;
        public Texture2D(int w, int h, TextureFormat f, bool m) { shapes = KerbachEngineering.Design.Painter.last; KerbachEngineering.Design.Painter.last = null; }
        public void SetPixels32(Color32[] c) { } public void Apply() { }
    }
}
public enum ControlTypes { ALLBUTCAMERAS = 3, EDITOR_UNDO_REDO = 1 }
public static class InputLockManager { public static void SetControlLock(ControlTypes c, string s) { } public static void RemoveControlLock(string s) { } }

namespace KerbachEngineering.Design
{
    /// <summary>In place of the painter in Sketch.cs (build.py renames that one PixelPainter): keeps the shapes, the browser fills them.</summary>
    public class Painter
    {
        public static List<object[]> last;
        public readonly int wide = 0, high = 0; public readonly Color32[] pixels = new Color32[0];
        public Painter(int wide, int high, float size, Color32 ground) { last = new List<object[]>(); }
        public void Paint(SketchView view, Fit fit, Rect clip, string open, Color32 bright)
        {
            last.Add(new object[] { "view", (double)clip.x, (double)clip.y, (double)clip.width, (double)clip.height });
            foreach (Piece p in view.pieces)
            {
                bool lit = p.tab == open && !p.open; var lines = new List<double[]>();
                foreach (Vector2[] o in p.outlines) { var xy = new double[o.Length * 2]; for (int i = 0; i < o.Length; i++) { Vector2 q = fit.To(o[i]); xy[2 * i] = q.x; xy[2 * i + 1] = q.y; } lines.Add(xy); }
                last.Add(new object[] { "shape", p.open ? "" : Ui.Css(p.fill), Ui.Css(lit ? bright : p.line), (double)(lit ? 2 : p.width), lines.ToArray() });
            }
        }
        public static string At(SketchView view, Vector2 p) { return PixelPainter.At(view, p); }
    }
}

namespace KerbachEngineering
{
    /// <summary>The drawing orders of one pass, and what the pointer did.</summary>
    public static class Ui
    {
        public static List<object[]> ops = new List<object[]>();
        public static EventType type; public static Vector2 mouse, pressed; public static float wheel;
        public static Vector2 off; public static Rect clip = new Rect(0, 0, 9999, 9999);
        public static int count, hot = -1; public static float grab;      // the slider or scroll bar in hand
        public static Func<string, string, string> Typed = (place, text) => text;       // what the page's text box holds
        public static string Css(Color32 c) { return "rgba(" + c.r + "," + c.g + "," + c.b + "," + (c.a / 255.0).ToString("0.###", CultureInfo.InvariantCulture) + ")"; }
        public static string Css(Color c) { Func<float, int> n = v => (int)Math.Round(Math.Max(0, Math.Min(1, v)) * 255); return "rgba(" + n(c.r) + "," + n(c.g) + "," + n(c.b) + "," + ((double)c.a).ToString("0.###", CultureInfo.InvariantCulture) + ")"; }
        public static void Op(string kind, Rect r, string text, int on = 0) { if (type == EventType.Repaint) ops.Add(new object[] { kind, (double)(r.x + off.x), (double)(r.y + off.y), (double)r.width, (double)r.height, text ?? "", on, Css(GUI.color), GUI.enabled }); }
        public static bool In(Rect r, Vector2 p) { return clip.Contains(p) && r.Contains(p - off); }
        public static bool Click(Rect r) { if (type != EventType.MouseUp || !GUI.enabled || hot >= 0 || !In(r, mouse) || !In(r, pressed)) return false; type = EventType.Used; return true; }
    }
    internal class Event
    {
        public static readonly Event current = new Event();
        public EventType type { get { return Ui.type; } }
        public int button { get { return 0; } }
        public Vector2 mousePosition { get { return Ui.mouse - Ui.off; } }
        public void Use() { Ui.type = EventType.Used; }
    }
    internal static class GUI
    {
        public static GUISkin skin = new GUISkin(); public static Color color = Color.white; public static bool enabled = true;
        public static void Label(Rect r, string t) { Ui.Op("label", r, t); }
        public static void Box(Rect r, GUIContent t) { Ui.Op("box", r, t.text); }
        public static bool Button(Rect r, string t) { Ui.Op("button", r, t); return Ui.Click(r); }
        public static bool Button(Rect r, GUIContent t) { return Button(r, t.text); }
        public static bool Toggle(Rect r, bool on, string t, GUIStyle s) { Ui.Op(s.name, r, t, on ? 1 : 0); return Ui.Click(r) ? !on : on; }
        public static string TextField(Rect r, string t, int most) { string now = Ui.Typed(r.x + "," + r.y, t); if (now.Length > most) now = now.Substring(0, most); Ui.Op("field", r, now, most); return now; }
        public static float HorizontalSlider(Rect r, float v, float a, float b)
        {
            int id = ++Ui.count; var reach = new Rect(r.x - 4, r.y - 6, r.width + 8, r.height + 12); const float Grip = 12;
            float share = Math.Max(0, Math.Min(1, (v - a) / (b - a))); Ui.Op("slider", r, share.ToString(CultureInfo.InvariantCulture), Ui.hot == id ? 1 : 0); if (!GUI.enabled) return v;
            float x = Ui.mouse.x - Ui.off.x - r.x, thumb = share * (r.width - Grip);
            if (Ui.type == EventType.MouseDown && Ui.In(reach, Ui.mouse)) { Ui.hot = id; Ui.grab = x >= thumb - 2 && x <= thumb + Grip + 2 ? x - thumb : Grip / 2; if (Ui.grab != Grip / 2) { Ui.type = EventType.Used; return v; } }
            else if (Ui.hot != id || Ui.type != EventType.MouseDrag) return v;
            Ui.type = EventType.Used; return a + (b - a) * Math.Max(0, Math.Min(1, (x - Ui.grab) / (r.width - Grip)));
        }
        static Rect clipWas; static Vector2 offWas;
        public static Vector2 BeginScrollView(Rect r, Vector2 s, Rect inside)
        {
            int id = ++Ui.count; float most = Math.Max(0, inside.height - r.height); bool bar = most > 0;
            if (Ui.type == EventType.Wheel && Ui.In(r, Ui.mouse)) { s.y += Ui.wheel; Ui.type = EventType.Used; }
            if (bar)
            {
                var groove = new Rect(r.xMax - 14, r.y, 14, r.height); float high = Math.Max(24, r.height * r.height / inside.height), way = r.height - high, y = Ui.mouse.y - Ui.off.y - r.y, top = s.y / most * way;
                if (Ui.type == EventType.MouseDown && Ui.In(groove, Ui.mouse)) { Ui.hot = id; Ui.grab = y >= top && y <= top + high ? y - top : high / 2; Ui.type = EventType.MouseDrag; }
                if (Ui.hot == id && Ui.type == EventType.MouseDrag) { s.y = (y - Ui.grab) / way * most; Ui.type = EventType.Used; }
                s.y = Math.Max(0, Math.Min(most, s.y)); Ui.Op("scroll", groove, (s.y / most * way).ToString(CultureInfo.InvariantCulture), (int)high);
            }
            else s.y = 0;
            s.x = 0; offWas = Ui.off; clipWas = Ui.clip; Ui.clip = new Rect(r.x + Ui.off.x, r.y + Ui.off.y, r.width - (bar ? 14 : 0), r.height); Ui.Op("clip", new Rect(r.x, r.y, r.width - (bar ? 14 : 0), r.height), ""); Ui.off = new Vector2(Ui.off.x + r.x, Ui.off.y + r.y - s.y); return s;
        }
        public static void EndScrollView() { Ui.off = offWas; Ui.clip = clipWas; Ui.Op("unclip", new Rect(), ""); }
        public delegate void WindowFunction(int id);
        public static Rect Window(int id, Rect r, WindowFunction draw, string t) { Ui.count = 0; Ui.off = new Vector2(0, 0); Ui.Op("window", new Rect(0, 0, r.width, r.height), ""); draw(id); return r; }
        public static void DragWindow() { }
        public static void DrawTexture(Rect r, Texture2D t) { if (t == null) return; if (t.shapes == null) Ui.Op("rect", r, ""); else { Ui.Op("sketch", r, ""); if (Ui.type == EventType.Repaint) Ui.ops.Add(t.shapes.ToArray()); } }
        public static void Line(Vector2 a, Vector2 b, float width, Texture2D white) { Ui.Op("line", new Rect(a.x, a.y, b.x - a.x, b.y - a.y), ""); }
    }
    internal static class Scaled { public static float Factor { get { return 1; } } }
    internal static class Resize { public static void Keep(int id, ref Rect r) { } public static bool Over(int id, Rect r) { return false; } }
    internal static class PartsList { public static void Beside(int id, ref Rect r, ref Vector2 put) { } }
    internal static class WindowStyle
    {
        public static readonly GUISkin Skin = new GUISkin(); public static readonly GUIStyle Row = new GUIStyle { name = "row" };
        public static Color Chosen { get { return Hex(0xf2c230); } }
        public static Color Quiet { get { return Hex(0x8d9a84); } }
        public static Color32 Hex(int c) { return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
        public static void Header(string title) { Ui.Op("header", new Rect(0, 0, 660, 30), title); }
    }
}
