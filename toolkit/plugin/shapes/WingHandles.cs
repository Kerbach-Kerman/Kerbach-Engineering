// The handles on the wing itself while its window is open: a line round every rib, a ball at each end of it to drag about freely, and on the picked rib
// KSP-style arrows for its leading and trailing edge (light blue), its place along the span or the span itself (orange) and its height (green). A plus on
// the leading edge adds a rib there. Ctrl+click on balls picks several, which move together and answer to the keys of PointKeys.cs. The arrows are drawn by SolidHandles.cs.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public static partial class WingEditor
    {
        enum Grab { Line, Ball, Front, Rear, Out, Up, Add }

        class Handle
        {
            public Grab what;
            public int station;
            public bool front;                                  // a ball: which edge
            public float add;                                   // a plus: where along the span
            public Vector2 at, foot;                            // on the screen
            public Vector3 origin, way, tail, tip;              // in the world
            public float pixel;
            public Vector2[] line;
        }

        static readonly List<Handle> shown = new List<Handle>();
        static Handle hover, pulled;
        static WingStation pulledFrom;
        static float pulledAlong;
        static Vector2 lastOnWing;
        static Vector3 pulledPoint;                             // a ball: where on the wing's plane it was taken

        static bool Pulling { get { return pulled != null; } }
        static bool HandleBusy { get { return pulled != null || hover != null; } }
        static void LetGo() { pulled = null; hover = null; shown.Clear(); }

        static Color ColorOf(Grab what)
        {
            switch (what)
            {
                case Grab.Out: return new Color(1, .33f, .02f);
                case Grab.Up: return new Color(.05f, .95f, .05f);
                case Grab.Front: case Grab.Rear: return new Color(0, .9f, 1);
                default: return Color.white;
            }
        }

        static void DrawHandles(bool pointerTaken)
        {
            EditorLogic editor = EditorLogic.fetch;
            // not while a part is in the hand, or while KSP's own move and rotate tools show their arrows
            if (!handles || target == null || !target.IsShown || current == null || editor == null || editor.editorCamera == null || EditorLogic.SelectedPart != null || editor.EditorConstructionMode != ConstructionMode.Place)
            {
                LetGo();
                return;
            }
            Event e = Event.current;
            Camera camera = editor.editorCamera;
            if (e.type == EventType.Layout)
            {
                if (pulled != null) { if (Input.GetMouseButton(0)) Pull(camera); else pulled = null; }
                Place(camera);
                if (pulled == null) hover = pointerTaken || Input.GetMouseButton(1) || Input.GetMouseButton(2) || ProfileEditor.OverGameWindow ? null : Under(e.mousePosition);
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && hover != null && !pointerTaken) { Take(hover, camera); e.Use(); }
            else if (e.type == EventType.Repaint) Paint(e.mousePosition);
        }

        static void Place(Camera camera)
        {
            shown.Clear();
            WingShape shape = target.Shape;
            Transform frame = target.Frame;
            int count = target.StationCount;
            for (int i = 0; i < count; i++)
            {
                if (onlyPicked && i != station) continue;
                WingStation rib = i == station ? current : target.GetStation(i);
                var line = new Handle { what = Grab.Line, station = i, line = new Vector2[29] };
                bool visible = true;
                for (int k = 0; k < 29; k++)                    // from the tail over the top to the nose and back below
                {
                    float x = Mathf.Abs(k - 14) / 14f; x *= x;
                    visible &= SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(rib.at, x, shape.Height(rib.at, x, k <= 14))), out line.line[k]);
                }
                if (!visible) continue;
                shown.Add(line);
                foreach (bool front in new[] { true, false })
                {
                    var ball = new Handle { what = Grab.Ball, station = i, front = front, origin = frame.TransformPoint(shape.Point(rib.at, front ? 0 : 1, 0)) };
                    if (SolidHandles.OnScreen(camera, ball.origin, out ball.at)) shown.Add(ball);
                }
                if (i != station) continue;
                Vector3 middle = shape.Point(rib.at, .5f, (shape.Height(rib.at, .5f, true) + shape.Height(rib.at, .5f, false)) / 2);
                Arrow(camera, frame, Grab.Front, shape.Point(rib.at, 0, 0), Vector3.up, 14, 74);
                Arrow(camera, frame, Grab.Rear, shape.Point(rib.at, 1, 0), Vector3.down, 14, 74);
                if (i > 0) Arrow(camera, frame, Grab.Up, shape.Point(rib.at, .5f, shape.Height(rib.at, .5f, true)), Vector3.back, 4, 72);
                if (i > 0) Arrow(camera, frame, Grab.Out, middle, Vector3.right, i == count - 1 ? 14 : 0, i == count - 1 ? 84 : 70);
            }
            if (onlyPicked || count - 2 >= KerbachProceduralWing.MaxCuts) return;
            for (int i = 0; i + 1 < count; i++)
            {
                float a = target.GetStation(i).at, b = target.GetStation(i + 1).at;
                Vector2 p, q;
                if (!SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(a, 0, 0)), out p) || !SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(b, 0, 0)), out q) || (p - q).magnitude < 90) continue;
                var plus = new Handle { what = Grab.Add, station = i, add = (a + b) / 2 };
                SolidHandles.OnScreen(camera, frame.TransformPoint(shape.Point(plus.add, 0, 0)), out plus.at);
                shown.Add(plus);
            }
        }

        // way: in the frame of the wing's mesh. TransformVector, because on a mirrored copy that frame is turned inside out
        static void Arrow(Camera camera, Transform frame, Grab what, Vector3 from, Vector3 way, float start, float end)
        {
            Vector3 world = frame.TransformPoint(from);
            var handle = new Handle { what = what, station = station, way = frame.TransformVector(way).normalized, pixel = SolidHandles.PixelAt(camera, world) };
            handle.tail = world + handle.way * start * handle.pixel; handle.tip = world + handle.way * end * handle.pixel;
            handle.origin = handle.tip - handle.way * SolidHandles.Head / 2 * handle.pixel;
            // none that points at the player or away: pulling it could not be seen
            if (Mathf.Abs(Vector3.Dot(handle.way, (handle.origin - camera.transform.position).normalized)) > .96f) return;
            if (SolidHandles.OnScreen(camera, handle.origin, out handle.at) && SolidHandles.OnScreen(camera, handle.tail, out handle.foot)) shown.Add(handle);
        }

        // the handle under the pointer: an arrow, ball or plus first, then the nearest rib line
        static Handle Under(Vector2 mouse)
        {
            Handle best = null; float least = 11;
            foreach (Handle handle in shown)
            {
                if (handle.what == Grab.Line) continue;
                float d = (handle.at - mouse).magnitude;
                if (handle.what != Grab.Ball && handle.what != Grab.Add) d = Mathf.Min(d, ProfileEditor.Distance(mouse, handle.foot, handle.at) + 3);
                if (d < least) { least = d; best = handle; }
            }
            if (best != null) return best;
            least = 6;
            foreach (Handle handle in shown)
                for (int k = 0; handle.what == Grab.Line && k + 1 < handle.line.Length; k++)
                {
                    float d = ProfileEditor.Distance(mouse, handle.line[k], handle.line[k + 1]);
                    if (d < least) { least = d; best = handle; }
                }
            return best;
        }

        static void Take(Handle handle, Camera camera)
        {
            message = "";
            GUIUtility.keyboardControl = 0;
            if (handle.what == Grab.Add) { AddRib(handle.add); hover = null; return; }
            if (handle.what == Grab.Line) { Show(handle.station); return; }
            if (handle.station != station) Show(handle.station, true);
            if (handle.what == Grab.Ball) { if (Pick(Area.Plan, 2 * station + (handle.front ? 0 : 1))) return; }
            // an arrow moves its own edge, or all picked nodes if that edge or rib is among them
            else if (handle.what == Grab.Front || handle.what == Grab.Rear) Join(2 * station + (handle.what == Grab.Front ? 0 : 1));
            else if (handle.what == Grab.Out && !Has(Area.Plan, 2 * station) && !Has(Area.Plan, 2 * station + 1)) Join(2 * station);
            pulled = handle; pulledFrom = current.Clone(); Hold();
            if (handle.what == Grab.Ball ? !OnPlane(camera, handle.origin, out pulledPoint) : !Along(camera, out pulledAlong)) pulled = null;
        }

        static void Join(int code)
        {
            if (Has(Area.Plan, code)) return;
            picked.Clear(); node = -1; area = Area.Plan;
            picked.Add(code);
        }

        // where the pointer is on the plane of the picked rib, in metres out and forward from where the root's middle was when it began
        static bool OnWing(out Vector2 at)
        {
            Transform frame = target.Frame;
            Vector3 point;
            bool seen = OnPlane(EditorLogic.fetch.editorCamera, frame.TransformPoint(target.Shape.Point(current.at, .5f, 0)), out point);
            point = frame.InverseTransformPoint(point);
            at = new Vector2(point.x, point.y - heldShift);
            return seen;
        }

        // how far along the pulled arrow's way the pointer is: the point of that line nearest to the line of sight
        static bool Along(Camera camera, out float along)
        {
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            Vector3 between = pulled.origin - sight.origin;
            float b = Vector3.Dot(pulled.way, sight.direction), flat = 1 - b * b;
            along = flat < .01f ? 0 : (b * Vector3.Dot(sight.direction, between) - Vector3.Dot(pulled.way, between)) / flat;
            return flat >= .01f;
        }

        // where the pointer is on the plane through the ball in which the wing lies; false if that is seen edge on
        static bool OnPlane(Camera camera, Vector3 from, out Vector3 point)
        {
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            Vector3 normal = target.Frame.TransformVector(Vector3.forward).normalized;
            float b = Vector3.Dot(sight.direction, normal), t = Mathf.Abs(b) < .12f ? 0 : Vector3.Dot(from - sight.origin, normal) / b;
            point = sight.origin + sight.direction * t;
            return t > 0;
        }

        static void Pull(Camera camera)
        {
            float step = PointKeys.Fine ? .005f : .025f, by = 0, out0 = 0;
            if (pulled.what == Grab.Ball)
            {
                Vector3 now;
                if (!OnPlane(camera, pulled.origin, out now)) return;
                Vector3 moved = target.Frame.InverseTransformVector(now - pulledPoint);
                by = moved.y;
                if (station > 0) out0 = moved.x;
            }
            else
            {
                float along;
                if (!Along(camera, out along)) return;
                by = along - pulledAlong;
                if (pulled.what == Grab.Up)
                {
                    float up = ProfileEditor.Step(pulledFrom.up + by, step);
                    if (Mathf.Abs(up - current.up) > 1e-4f) { current.up = up; ProfileEditor.typing.Clear(); Apply(); }
                    return;
                }
                if (pulled.what == Grab.Out) { out0 = by; by = 0; }
                else if (pulled.what == Grab.Rear) by = -by;
            }
            bool front = pulled.what == Grab.Front || pulled.what == Grab.Ball && pulled.front || pulled.what == Grab.Out && Has(Area.Plan, 2 * station);
            PullTo(front, Was(2 * station + (front ? 0 : 1)) + new Vector2(out0, by), step);
        }

        static string Label(Handle handle)
        {
            System.Func<float, string> m = f => f.ToString("0.###", ProfileEditor.Plain) + " m";
            switch (handle.what)
            {
                case Grab.Front: case Grab.Rear: return "Chord " + m(current.chord);
                case Grab.Up: return "Up " + m(current.up);
                case Grab.Out: return station == target.StationCount - 1 ? "Span " + m(target.span) : "Position " + m(current.at * target.span);
                case Grab.Add: return "Add a rib here";
                case Grab.Ball: return pulled == handle ? "Chord " + m(current.chord) + ", " + m(current.at * target.span) + " out" : Name(handle.station) + (handle.front ? ", leading edge" : ", trailing edge");
                default: return Name(handle.station);
            }
        }

        static void Paint(Vector2 mouse)
        {
            Handle bright = pulled ?? hover;
            System.Predicate<Handle> isLit = h => bright != null && bright.what == h.what && bright.station == h.station && bright.front == h.front && bright.add == h.add;
            foreach (Handle handle in shown)
            {
                if (handle.what != Grab.Line) continue;
                bool picked = handle.station == station;
                Color color = picked ? Yellow : Blue;
                for (int k = 0; k + 1 < handle.line.Length; k++) ProfileEditor.Line(handle.line[k], handle.line[k + 1], color, isLit(handle) ? 4 : picked ? 2.5f : 1.5f);
            }
            Camera camera = EditorLogic.fetch.editorCamera;
            foreach (Handle handle in shown)
            {
                bool lit = isLit(handle);
                if (handle.what == Grab.Ball) SolidHandles.Ball(handle.at, lit ? 9 : 7, (area == Area.Plan && picked.Count > 0 ? Has(Area.Plan, 2 * handle.station + (handle.front ? 0 : 1)) : handle.station == station) ? Yellow : Color.white, 1);
                else if (handle.what == Grab.Add)
                {
                    float r = lit ? 8 : 6;
                    ProfileEditor.Square(handle.at, r + 2, new Color(0, 0, 0, .6f));
                    ProfileEditor.Line(handle.at - new Vector2(r, 0), handle.at + new Vector2(r, 0), Color.white, 2.5f);
                    ProfileEditor.Line(handle.at - new Vector2(0, r), handle.at + new Vector2(0, r), Color.white, 2.5f);
                }
                else if (handle.what != Grab.Line) SolidHandles.Arrow(camera, handle.tail, handle.tip, handle.pixel * (lit ? 1.2f : 1), lit ? Color.Lerp(ColorOf(handle.what), Color.white, .45f) : ColorOf(handle.what));
            }
            SolidHandles.Flush();
            if (bright == null && !(keys.Active && keysOnPart)) return;
            string text = bright == null ? Doing : Label(bright);
            var place = new Rect(mouse.x + 18, mouse.y - 32, 16 + 8.5f * text.Length, 25);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, .7f);
            GUI.DrawTexture(place, ProfileEditor.White);
            GUI.color = old;
            GUI.Label(new Rect(place.x + 6, place.y + 1, place.width, 24), text);
        }
    }
}
