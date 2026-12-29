// The Shape window of the control surface: the wing from above with the surface in it, the same in numbers, and what it steers. On the wing itself a ball
// at each end of the hinge moves that end along the wing and back and forth. The arrows' and balls' looks are in SolidHandles.cs.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    class ControlTool : ShapeTool
    {
        public override bool IsOpen { get { return ControlEditor.IsOpen; } }
        public override bool Takes(Part part) { return part.Modules.GetModule<KerbachProceduralControl>() != null; }
        public override void Open(Part part)
        {
            if (part == null && EditorLogic.fetch != null && EditorLogic.fetch.ship != null) part = EditorLogic.fetch.ship.parts.Find(Takes);
            ControlEditor.Open(part == null ? null : part.Modules.GetModule<KerbachProceduralControl>());
        }
        public override void Close() { ControlEditor.Close(); }
        public override void Draw() { ControlEditor.Draw(); }
    }

    public static class ControlEditor
    {
        const string Lock = "KerbachControlEditor";
        const float Wide = 372, High = 488, Pad = 12, Row = 28, Inside = Wide - 2 * Pad;

        static KerbachProceduralControl target;
        static bool open, handles = true, alike = true;         // alike: the same depth at both ends
        const int Id = 0x4B455843;
        static Rect window = new Rect(120, 100, Wide, High);
        static Vector2 put;                                 // where PartsList.Beside left it

        enum Grab { None, Inner, Outer, Whole }
        static Grab dragging, pulled, hover;                    // in the window; on the wing
        static Vector2 grabbed;                                 // from the pointer to the node, in the window; metres
        static float scale; static Vector2 zero;                // of the picture, held still while something is dragged
        static Vector3 pulledPoint, pulledFrom;                 // on the wing's plane, in the wing's frame

        static readonly Color Yellow = new Color(1, .8f, .2f), Blue = new Color(.45f, .7f, 1, .8f);

        public static bool IsOpen { get { return open; } }

        public static void Open(KerbachProceduralControl module)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            if (module == null || module == target) return;
            target = module; dragging = pulled = hover = Grab.None;
            alike = Mathf.Abs(module.inner - module.outer) < .001f;
            ProfileEditor.typing.Clear();
        }

        public static void Close()
        {
            open = false; dragging = pulled = hover = Grab.None;
            InputLockManager.RemoveControlLock(Lock);
        }

        public static void Lost(KerbachProceduralControl module) { if (target == module) { target = null; dragging = pulled = hover = Grab.None; } }

        /// <summary>The part whose shape the open window shows, or null.</summary>
        internal static KerbachProceduralControl Target { get { return open ? target : null; } }

        public static void Draw()
        {
            if (!open) return;
            GUI.skin = WindowStyle.Skin;
            window.height = target == null || target.Wing == null ? 104 : High;
            Resize.Keep(Id, ref window);
            bool overWindow = Resize.Over(Id, window), busy = dragging != Grab.None;
            DrawHandles(overWindow || busy);
            window = GUI.Window(Id, window, Window, "");
            if (overWindow || busy || pulled != Grab.None || hover != Grab.None) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 && overWindow ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static bool Number(float y, string label, string hint, ref float value, float least, float most, float floor, float step, string unit)
        { return ProfileEditor.Number(Pad, y, Inside, label, hint, ref value, least, most, floor, step, unit); }

        static void Window(int id)
        {
            WindowStyle.Header("Control Surface");
            if (GUI.Button(new Rect(window.width - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            KerbachProceduralWing wing = target == null ? null : target.Wing;
            if (wing == null || target.Body == null)
            {
                GUI.Label(new Rect(Pad, 34, Inside, 60), "Put a Procedural Control Surface anywhere on a Procedural Wing. It goes to the trailing edge there and takes the wing's shape.");
                GUI.DragWindow();
                return;
            }
            WingShape shape = wing.Shape;
            GUI.Label(new Rect(Pad, 34, Inside, 25), "Area " + target.Body.area.ToString("0.0##", ProfileEditor.Plain) + " m\u00b2    " + target.WeightText);
            DrawPlan(new Rect(Pad, 60, Inside, 146), shape);

            float y = 212, w = (Inside - 3 * 4) / 4, least, most;
            target.Room(wing, (target.from + target.to) / 2, out least, out most);
            if (Button(0, y, w, "Whole", "As much of the trailing edge as is free")) Span(least, most);
            if (Button(1, y, w, "Inner half", "From the root to the middle of the wing, as for a flap")) Span(0, .5f);
            if (Button(2, y, w, "Outer half", "From the middle of the wing to near the tip, as for an aileron")) Span(.5f, .95f);
            if (Button(3, y, w, "Rib to rib", "From the rib before it to the rib after it"))
            {
                float middle = (target.from + target.to) / 2, a = 0, b = 1;
                foreach (WingStation rib in shape.stations) { if (rib.at <= middle) a = Mathf.Max(a, rib.at); else b = Mathf.Min(b, rib.at); }
                Span(a, b);
            }
            y += Row + 4;

            float start = target.from * shape.span, size = (target.to - target.from) * shape.span;
            if (Number(y, "Starts", "Distance of its inner end from the wing's root", ref start, 0, shape.span, 0, .025f, "m")) { target.Slide(start / shape.span - target.from); target.Edited(); }
            y += Row;
            if (Number(y, "Length", "Along the wing", ref size, KerbachProceduralControl.LeastLength, shape.span, KerbachProceduralControl.LeastLength, .025f, "m")) { target.to = target.from + size / shape.span; target.Edited(); }
            y += Row;
            float inner = Mathf.Round((1 - target.inner) * 1000) / 10, outer = Mathf.Round((1 - target.outer) * 1000) / 10;
            if (Number(y, "Depth in", "At its inner end, in percent of the wing's chord there", ref inner, 5, 60, 4, 1, "%")) { target.inner = 1 - inner / 100; if (alike) target.outer = target.inner; target.Edited(); }
            y += Row;
            if (Number(y, "and out", "At its outer end, in percent of the wing's chord there", ref outer, 5, 60, 4, 1, "%")) { target.outer = 1 - outer / 100; if (alike) target.inner = target.outer; target.Edited(); }
            y += Row;
            float travel = target.Travel;
            if (Number(y, "Travel", "How far it turns either way", ref travel, 5, 40, 1, 1, "\u00b0")) target.Travel = travel;
            y += Row;

            bool now = GUI.Toggle(new Rect(Pad, y, 172, 25), target.grows, new GUIContent("Grows with the wing", "On: it keeps its share of the wing. Off: it keeps its own length and depth when the wing changes"));
            if (now != target.grows) { target.grows = now; target.Edited(); }
            now = GUI.Toggle(new Rect(Pad + 178, y, 170, 25), alike, new GUIContent("Same depth", "The same percentage at both ends"));
            if (now != alike) { alike = now; if (alike && target.inner != target.outer) { target.outer = target.inner; target.Edited(); } }
            y += Row;
            string[] names = { "Pitch", "Yaw", "Roll" };
            GUI.Label(new Rect(Pad, y, 50, 25), "Steers");
            for (int i = 0; i < 3; i++)
            {
                bool on = target.Steers(i);
                if (GUI.Toggle(new Rect(Pad + 54 + i * 62, y, 60, 25), on, new GUIContent(names[i], i == 0 ? "As an elevator" : i == 1 ? "As a rudder" : "As an aileron")) != on) target.Steer(i, !on);
            }
            if (target.HasFerram)
            {
                bool flap = target.IsFlap;
                if (GUI.Toggle(new Rect(Pad + 240, y, 90, 25), flap, new GUIContent("Flap", "Ferram Aerospace lowers it in steps with its flap keys")) != flap) target.Flap(!flap);
            }
            y += Row;
            handles = GUI.Toggle(new Rect(Pad, y, 200, 25), handles, new GUIContent("Handles on the wing", "Balls at both ends of the hinge"));
            GUI.Label(new Rect(Pad, y + 24, Inside, 26), GUI.tooltip != "" ? GUI.tooltip : "Drag its corners, or its middle to slide it.");
            GUI.DragWindow();
        }

        static bool Button(int place, float y, float w, string text, string hint) { return ProfileEditor.Button(Pad + place * (w + 4), y, w, text, hint); }

        static void Span(float from, float to)
        {
            float least, most;
            target.Room(target.Wing, (target.from + target.to) / 2, out least, out most);
            from = Mathf.Max(from, least); to = Mathf.Min(to, most);
            if (to - from < .02f) { from = least; to = most; }         // no room there: what is free
            target.from = from; target.to = to;
            ProfileEditor.typing.Clear();
            target.Edited();
        }

        // one end of the hinge goes to this place on the wing seen from above, in metres; or all of it moves there (Whole: x is the inner end)
        static void Move(Grab what, float x, float y, WingShape shape)
        {
            float least, most, room = KerbachProceduralControl.LeastLength / shape.span, s = Mathf.Round(x * 40) / 40 / shape.span, inner = target.inner, outer = target.outer, from = target.from, to = target.to;
            target.Room(target.Wing, (from + to) / 2, out least, out most);
            // near a rib, an end of the wing or the next surface it snaps there
            var marks = new List<float> { least, most };
            foreach (WingStation rib in shape.stations) marks.Add(rib.at);
            foreach (float mark in marks) if (Mathf.Abs(mark - x / shape.span) * shape.span < .04f) s = mark;
            if (what == Grab.Whole) target.Slide(s - from);
            else
            {
                if (what == Grab.Inner) target.from = Mathf.Clamp(s, least, Mathf.Max(least, to - room)); else target.to = Mathf.Clamp(s, Mathf.Min(most, from + room), most);
                WingStation at = shape.Rib(what == Grab.Inner ? target.from : target.to);
                float share = Mathf.Clamp(1 - Mathf.Round((1 - (at.Front - y) / at.chord) * 200) / 200, 1 - KerbachProceduralControl.MostDepth, 1 - KerbachProceduralControl.LeastDepth);
                if (what == Grab.Inner) { target.inner = share; if (alike) target.outer = share; } else { target.outer = share; if (alike) target.inner = share; }
            }
            if (inner == target.inner && outer == target.outer && Mathf.Abs(from - target.from) + Mathf.Abs(to - target.to) < 2e-5f) return;
            ProfileEditor.typing.Clear();
            target.Edited();
        }

        static Vector2 Corner(WingShape shape, bool inner)
        {
            WingStation rib = shape.Rib(inner ? target.from : target.to);
            return new Vector2(rib.at * shape.span, rib.Front - rib.chord * (inner ? target.inner : target.outer));
        }

        static void DrawPlan(Rect canvas, WingShape shape)
        {
            if (dragging == Grab.None || scale <= 0)
            {
                float front = float.MinValue, rear = float.MaxValue;
                for (int i = 0; i <= 30; i++) { WingStation r = shape.Rib(i / 30f); front = Mathf.Max(front, r.Front); rear = Mathf.Min(rear, r.Rear); }
                scale = Mathf.Min((canvas.width - 50) / shape.span, (canvas.height - 34) / (front - rear));
                zero = new Vector2(canvas.center.x - shape.span * scale / 2, canvas.center.y + (front + rear) / 2 * scale);
            }
            System.Func<Vector2, Vector2> spot = p => zero + new Vector2(p.x, -p.y) * scale;
            GUI.Box(canvas, new GUIContent("", "The wing from above. Drag the corners of the surface, or its middle to slide it"));
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Vector2 mouse = new Vector2(e.mousePosition.x - zero.x, zero.y - e.mousePosition.y) / scale, a = Corner(shape, true), b = Corner(shape, false);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !canvas.Contains(e.mousePosition)) break;
                    float da = (spot(a) - e.mousePosition).magnitude, db = (spot(b) - e.mousePosition).magnitude;
                    WingStation rib = shape.Rib(mouse.x / shape.span);
                    if (Mathf.Min(da, db) < 11) dragging = da <= db ? Grab.Inner : Grab.Outer;
                    else if (mouse.x > a.x && mouse.x < b.x && mouse.y > rib.Rear - 4 / scale && mouse.y < Mathf.Lerp(a.y, b.y, (mouse.x - a.x) / (b.x - a.x)) + 4 / scale) dragging = Grab.Whole;
                    if (dragging != Grab.None) { GUIUtility.hotControl = control; grabbed = (dragging == Grab.Outer ? b : a) - mouse; }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    Move(dragging, mouse.x + grabbed.x, mouse.y + grabbed.y, shape);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = Grab.None;
                    e.Use();
                    break;
                case EventType.Repaint:
                    const int parts = 48;
                    var line = new List<float>();
                    for (int i = 0; i <= parts; i++) line.Add(i / (float)parts);
                    foreach (WingStation r in shape.stations) line.Add(r.at);
                    line.Sort();
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        WingStation p = shape.Rib(line[i]), q = shape.Rib(line[i + 1]);
                        ProfileEditor.Line(spot(new Vector2(p.at * shape.span, p.Front)), spot(new Vector2(q.at * shape.span, q.Front)), Color.white, 1.5f);
                        bool mine = p.at >= target.from - 1e-4f && q.at <= target.to + 1e-4f;
                        ProfileEditor.Line(spot(new Vector2(p.at * shape.span, p.Rear)), spot(new Vector2(q.at * shape.span, q.Rear)), mine ? Yellow : Color.white, mine ? 2.5f : 1.5f);
                    }
                    foreach (WingStation r in shape.stations) ProfileEditor.Line(spot(new Vector2(r.at * shape.span, r.Front)), spot(new Vector2(r.at * shape.span, r.Rear)), Blue, 1);
                    foreach (WingNotch notch in shape.notches) Outline(shape, notch, spot, Blue, 1.5f);
                    Outline(shape, target.Notch, spot, Yellow, 2.5f);
                    ProfileEditor.Square(spot(a), 5, Color.white); ProfileEditor.Square(spot(b), 5, Color.white);
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 90, 22), "From above");
                    break;
            }
        }

        static void Outline(WingShape shape, WingNotch notch, System.Func<Vector2, Vector2> spot, Color color, float width)
        {
            WingStation a = shape.Rib(notch.from), b = shape.Rib(notch.to);
            Vector2 p = new Vector2(a.at * shape.span, a.Front - a.chord * notch.hinge), q = new Vector2(b.at * shape.span, b.Front - b.chord * notch.Outer);
            ProfileEditor.Line(spot(p), spot(q), color, width);
            ProfileEditor.Line(spot(p), spot(new Vector2(p.x, a.Rear)), color, width); ProfileEditor.Line(spot(q), spot(new Vector2(q.x, b.Rear)), color, width);
        }

        // ---- on the wing itself

        static Vector3 On(WingShape shape, bool inner)
        {
            float s = inner ? target.from : target.to, x = inner ? target.inner : target.outer;
            return shape.Point(s, x, shape.Height(s, x, true));
        }

        static void DrawHandles(bool pointerTaken)
        {
            EditorLogic editor = EditorLogic.fetch;
            KerbachProceduralWing wing = target == null ? null : target.Wing;
            if (!handles || wing == null || editor == null || editor.editorCamera == null || EditorLogic.SelectedPart != null || editor.EditorConstructionMode != ConstructionMode.Place) { pulled = hover = Grab.None; return; }
            Event e = Event.current;
            Camera camera = editor.editorCamera;
            Transform frame = wing.Frame;
            if (e.type == EventType.Layout && pulled != Grab.None)
            {
                Vector3 now;
                if (!Input.GetMouseButton(0)) pulled = Grab.None;
                else if (OnPlane(camera, frame, out now)) { now += pulledFrom - pulledPoint; Move(pulled, now.x, now.y, wing.Shape); }
            }
            WingShape shape = wing.Shape;
            Vector2 a, b;
            bool seen = SolidHandles.OnScreen(camera, frame.TransformPoint(On(shape, true)), out a) & SolidHandles.OnScreen(camera, frame.TransformPoint(On(shape, false)), out b);
            if (!seen) { if (pulled == Grab.None) hover = Grab.None; return; }
            if (e.type == EventType.Layout && pulled == Grab.None)
            {
                float da = (a - e.mousePosition).magnitude, db = (b - e.mousePosition).magnitude;
                hover = pointerTaken || Input.GetMouseButton(1) || Input.GetMouseButton(2) || ProfileEditor.OverGameWindow || Mathf.Min(da, db) > 11 ? Grab.None : da <= db ? Grab.Inner : Grab.Outer;
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && hover != Grab.None && !pointerTaken)
            {
                GUIUtility.keyboardControl = 0;
                Vector2 corner = Corner(shape, hover == Grab.Inner);
                pulledFrom = new Vector3(corner.x, corner.y, On(shape, hover == Grab.Inner).z);
                pulled = hover;
                if (!OnPlane(camera, frame, out pulledPoint)) pulled = Grab.None;
                e.Use();
            }
            else if (e.type == EventType.Repaint)
            {
                Grab lit = pulled != Grab.None ? pulled : hover;
                for (int i = 0; i < 16; i++)
                {
                    Vector2 p, q;
                    WingNotch notch = target.Notch;
                    float s = Mathf.Lerp(notch.from, notch.to, i / 16f), t = Mathf.Lerp(notch.from, notch.to, (i + 1) / 16f), x = shape.HingeAt(notch, s), z = shape.HingeAt(notch, t);
                    if (SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(s, x, shape.Height(s, x, true))), out p) && SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(t, z, shape.Height(t, z, true))), out q)) ProfileEditor.Line(p, q, Yellow, 2);
                }
                SolidHandles.Ball(a, lit == Grab.Inner ? 9 : 7, Yellow, 1); SolidHandles.Ball(b, lit == Grab.Outer ? 9 : 7, Yellow, 1);
                SolidHandles.Flush();
            }
        }

        // where the pointer is on the plane through the pulled ball in which the wing lies, in the wing's frame; false if that is seen edge on
        static bool OnPlane(Camera camera, Transform frame, out Vector3 point)
        {
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            Vector3 normal = frame.TransformVector(Vector3.forward).normalized;
            float b = Vector3.Dot(sight.direction, normal), t = Mathf.Abs(b) < .12f ? 0 : Vector3.Dot(frame.TransformPoint(pulledFrom) - sight.origin, normal) / b;
            point = frame.InverseTransformPoint(sight.origin + sight.direction * t);
            return t > 0;
        }
    }
}
