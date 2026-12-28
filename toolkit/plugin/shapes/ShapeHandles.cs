// The handles on the part itself while the shape window is open: a ring round every end and cut (click one to pick it, drag a cut's along the part), and
// on the picked one colored handles for width (red), height (green), up and sideways (blue), rake (yellow), and on the ends length (white). A plus
// between two rings adds a cut there. Drawn flat over the scene, so nothing hides them and no part of the game's own picking is touched: while the
// pointer is on a handle, the window's input lock keeps the click from the craft.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KerbachEngineering
{
    public static partial class ProfileEditor
    {
        enum Grab { None, Ring, Width, Height, Up, Side, Rake, Length, Add }

        class Handle
        {
            public Grab what;
            public int station;                             // for a ring, or the cut or end before a plus
            public Vector2 at, foot;                        // on the screen: the handle, and the start of its line
            public Vector3 origin, way;                     // in the world: where it is, and the direction in which it is pulled
            public Vector2[] ring; public bool[] near;      // on the screen, and which of its points face the player
            public float lever;                             // rake: how far above the middle it sits, in metres
        }

        static bool handles = true;
        static readonly List<Handle> shown = new List<Handle>();
        static Handle hover, pulled;
        static Station pulledFrom; static float pulledLength, pulledAlong;

        static bool Pulling { get { return pulled != null; } }
        static bool HandleBusy { get { return pulled != null || hover != null; } }

        static void LetGo() { pulled = null; hover = null; shown.Clear(); }

        static Color ColorOf(Grab what)
        {
            switch (what)
            {
                case Grab.Width: return new Color(1, .35f, .3f);
                case Grab.Height: return new Color(.4f, .95f, .4f);
                case Grab.Up: case Grab.Side: return new Color(.35f, .75f, 1);
                case Grab.Rake: return new Color(1, .8f, .2f);
                default: return Color.white;
            }
        }

        static void DrawHandles(bool pointerTaken)
        {
            EditorLogic editor = EditorLogic.fetch;
            // not while a part is in the hand, or while KSP's own move and rotate tools show their arrows
            if (!handles || target == null || !target.IsShown || editor == null || editor.editorCamera == null || EditorLogic.SelectedPart != null || editor.EditorConstructionMode != ConstructionMode.Place)
            {
                LetGo();
                return;
            }
            Event e = Event.current;
            Camera camera = editor.editorCamera;
            if (e.type == EventType.Layout)
            {
                if (pulled != null)
                {
                    if (Input.GetMouseButton(0)) Pull(camera); else pulled = null;
                }
                Place(camera);
                if (pulled == null) hover = pointerTaken || Input.GetMouseButton(1) || Input.GetMouseButton(2) || OverGameWindow ? null : Under(e.mousePosition);
            }
            else if (e.type == EventType.MouseDown && e.button == 0 && hover != null && !pointerTaken)
            {
                Take(hover, camera);
                e.Use();
            }
            else if (e.type == EventType.Repaint) Paint(e.mousePosition);
        }

        static bool OverGameWindow { get { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); } }

        // where a point of the world is on the screen, y downwards as the window counts; false if it is behind the camera
        static bool OnScreen(Camera camera, Vector3 world, out Vector2 at)
        {
            Vector3 p = camera.WorldToScreenPoint(world);
            at = new Vector2(p.x, Screen.height - p.y);
            return p.z > .05f;
        }

        // works out where everything is on the screen now
        static void Place(Camera camera)
        {
            shown.Clear();
            Transform body = target.part.transform;
            Vector3 eye = camera.transform.position;
            int count = target.StationCount;
            var tops = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Station s = i == station ? current : target.GetStation(i);
                Vector3 middle = new Vector3(s.side, (s.at - .5f) * target.length, -s.up);
                float lean = Mathf.Tan(s.rake * Mathf.Deg2Rad);
                var line = new List<Vector2>();
                s.outline.Trace(s.width, s.height, line, new List<bool>(), new List<float>());
                int step = Mathf.Max(1, line.Count / 24);
                var half = new List<Vector2>();
                for (int k = 0; k < line.Count - 1; k += step) half.Add(line[k]);
                half.Add(line[line.Count - 1]);
                int n = half.Count;
                var ring = new Handle { what = Grab.Ring, station = i, ring = new Vector2[2 * n - 1], near = new bool[2 * n - 1], origin = body.TransformPoint(middle), way = body.up };
                bool visible = OnScreen(camera, ring.origin, out ring.at);
                for (int k = 0; k < 2 * n - 1; k++)         // down the right side and up the left
                {
                    Vector2 q = k < n ? half[k] : new Vector2(-half[2 * n - 2 - k].x, half[2 * n - 2 - k].y);
                    Vector3 world = body.TransformPoint(middle + new Vector3(q.x, -lean * q.y, q.y));
                    visible &= OnScreen(camera, world, out ring.ring[k]);
                    ring.near[k] = Vector3.Dot(body.TransformDirection(new Vector3(q.x / s.width, 0, q.y / s.height)), eye - world) > 0;
                }
                float high = s.outline.points[0].y * s.height / 2;
                tops[i] = middle + new Vector3(0, -lean * high, high);
                if (!visible) continue;
                shown.Add(ring);
                if (i != station) continue;

                // metres that 1 pixel is there
                Vector2 one;
                OnScreen(camera, ring.origin + camera.transform.right, out one);
                float pixel = 1 / Mathf.Max(1, (one - ring.at).magnitude);
                Vector3 up = new Vector3(0, lean, -1).normalized, side = Vector3.right;
                float tall = s.height / 2 / Mathf.Cos(s.rake * Mathf.Deg2Rad);          // from the middle to the top along the leaning outline
                Vector2 wide = Vector2.zero;                // where the outline is widest, as near to the middle as it can be
                foreach (Vector2 q in line) if (q.x > wide.x * 1.005f || q.x > wide.x * .995f && Mathf.Abs(q.y) < Mathf.Abs(wide.y)) wide = q;
                foreach (int hand in new[] { 1, -1 })
                {
                    Add(camera, body, Grab.Width, middle + new Vector3(hand * wide.x, -lean * wide.y, wide.y), side * hand, 16 * pixel);
                    Add(camera, body, Grab.Height, middle + up * hand * tall, up * hand, 16 * pixel);
                }
                Add(camera, body, Grab.Up, middle, new Vector3(0, 0, -1), 42 * pixel);
                Add(camera, body, Grab.Side, middle, side, 42 * pixel);
                // the rake is pulled along the part, from a place above the top
                float lever = s.height / 2 + 46 * pixel;
                Vector3 above = middle + new Vector3(0, lean * lever, -lever);
                Add(camera, body, Grab.Rake, above, Vector3.up, 0);
                Handle last = shown[shown.Count - 1];
                if (last.what == Grab.Rake) { last.lever = lever; OnScreen(camera, body.TransformPoint(middle + up * tall), out last.foot); }
                if (i == 0 || i == count - 1) Add(camera, body, Grab.Length, middle, i == 0 ? Vector3.down : Vector3.up, 74 * pixel);
            }
            if (count - 2 >= KerbachProceduralFuselage.MaxCuts) return;
            for (int i = 0; i + 1 < count; i++)
            {
                Vector2 a, b;
                if (!OnScreen(camera, body.TransformPoint(tops[i]), out a) || !OnScreen(camera, body.TransformPoint(tops[i + 1]), out b) || (a - b).magnitude < 90) continue;
                var plus = new Handle { what = Grab.Add, station = i };
                OnScreen(camera, body.TransformPoint((tops[i] + tops[i + 1]) / 2), out plus.at);
                shown.Add(plus);
            }
        }

        // a handle some way out from a point of the part; none if it would point at the player or away, where pulling it can't be seen
        static void Add(Camera camera, Transform body, Grab what, Vector3 from, Vector3 way, float reach)
        {
            var handle = new Handle { what = what, station = station, origin = body.TransformPoint(from + way * reach), way = body.TransformDirection(way) };
            if (Mathf.Abs(Vector3.Dot(handle.way, (handle.origin - camera.transform.position).normalized)) > .96f) return;
            if (!OnScreen(camera, handle.origin, out handle.at) || !OnScreen(camera, body.TransformPoint(from), out handle.foot)) return;
            shown.Add(handle);
        }

        // the handle under the pointer: a colored one first, then the nearest ring on the side that faces the player
        static Handle Under(Vector2 mouse)
        {
            Handle best = null; float least = 11;
            foreach (Handle handle in shown)
            {
                float d = handle.what == Grab.Ring ? float.MaxValue : (handle.at - mouse).magnitude;
                if (d < least) { least = d; best = handle; }
            }
            if (best != null) return best;
            least = 7;
            foreach (Handle handle in shown)
                for (int k = 0; handle.what == Grab.Ring && k + 1 < handle.ring.Length; k++)
                {
                    if (!handle.near[k] && !handle.near[k + 1]) continue;
                    float d = Distance(mouse, handle.ring[k], handle.ring[k + 1]);
                    if (d < least) { least = d; best = handle; }
                }
            return best;
        }

        static void Take(Handle handle, Camera camera)
        {
            message = "";
            GUIUtility.keyboardControl = 0;
            if (handle.what == Grab.Add) { AddCut(handle.station); hover = null; return; }
            if (handle.what == Grab.Ring && handle.station != station) Show(handle.station);
            if (handle.what == Grab.Ring && (station == 0 || station == target.StationCount - 1)) return;          // an end's place is the length
            pulled = handle; pulledFrom = current.Clone(); pulledLength = target.length;
            if (!Along(camera, out pulledAlong)) pulled = null;
        }

        // how far along the pulled handle's way the pointer is: the point of that line nearest to the line of sight
        static bool Along(Camera camera, out float along)
        {
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            Vector3 between = pulled.origin - sight.origin;
            float b = Vector3.Dot(pulled.way, sight.direction), flat = 1 - b * b;
            along = flat < .01f ? 0 : (b * Vector3.Dot(sight.direction, between) - Vector3.Dot(pulled.way, between)) / flat;
            return flat >= .01f;
        }

        static float Step(float value, float step) { return Mathf.Round(value / step) * step; }

        static void Pull(Camera camera)
        {
            float along;
            if (!Along(camera, out along)) return;
            float by = along - pulledAlong;
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float step = fine ? .005f : .025f;
            const float most = KerbachProceduralFuselage.MaxOffset;
            Station now = current.Clone();
            switch (pulled.what)
            {
                case Grab.Width: now.width = Mathf.Clamp(Step(pulledFrom.width + 2 * by, step), .05f, 15); break;
                case Grab.Height: now.height = Mathf.Clamp(Step(pulledFrom.height + 2 * by * Mathf.Cos(pulledFrom.rake * Mathf.Deg2Rad), step), .05f, 15); break;
                case Grab.Up: now.up = Mathf.Clamp(Step(pulledFrom.up + by, step), -most, most); break;
                case Grab.Side: now.side = Mathf.Clamp(Step(pulledFrom.side + by, step), -most, most); break;
                case Grab.Ring:
                    float from = Step(pulledFrom.at * target.length + by, step);
                    now.at = Mathf.Clamp(from, target.GetStation(station - 1).at * target.length + .05f, target.GetStation(station + 1).at * target.length - .05f) / target.length;
                    break;
                case Grab.Rake:
                    float lean = Mathf.Atan(Mathf.Tan(pulledFrom.rake * Mathf.Deg2Rad) + by / pulled.lever) * Mathf.Rad2Deg;
                    lean = Mathf.Clamp(Step(lean, fine ? .1f : 1), -SectionSize.MaxRake, SectionSize.MaxRake);
                    if (Mathf.Abs(lean - current.rake) > .01f) { typing.Clear(); Lean(lean); }
                    return;
                case Grab.Length:
                    float length = Mathf.Clamp(Step(pulledLength + by, step), .1f, 30);
                    if (Mathf.Abs(length - target.length) > 1e-4f) { typing.Clear(); target.Stretch(length, station > 0); }
                    return;
            }
            if (Mathf.Abs(now.width - current.width) + Mathf.Abs(now.height - current.height) + Mathf.Abs(now.up - current.up) + Mathf.Abs(now.side - current.side) + Mathf.Abs(now.at - current.at) < 1e-4f) return;
            typing.Clear();
            current = now;
            Apply();
        }

        static string Label(Handle handle)
        {
            switch (handle.what)
            {
                case Grab.Width: return "Width " + current.width.ToString("0.###", Plain) + " m";
                case Grab.Height: return "Height " + current.height.ToString("0.###", Plain) + " m";
                case Grab.Up: return "Up " + current.up.ToString("0.###", Plain) + " m";
                case Grab.Side: return "Sideways " + current.side.ToString("0.###", Plain) + " m";
                case Grab.Rake: return "Rake " + current.rake.ToString("0.#", Plain) + "\u00b0";
                case Grab.Length: return "Length " + target.length.ToString("0.###", Plain) + " m";
                case Grab.Add: return "Add a cut here";
                default: return pulled == handle ? "Position " + (current.at * target.length).ToString("0.###", Plain) + " m" : Name(handle.station);
            }
        }

        static void Paint(Vector2 mouse)
        {
            Handle lit = pulled ?? hover;
            foreach (Handle handle in shown)
            {
                if (handle.what != Grab.Ring) continue;
                bool picked = handle.station == station, bright = lit != null && lit.what == Grab.Ring && lit.station == handle.station;
                Color color = picked ? new Color(1, .8f, .2f) : new Color(.45f, .7f, 1);
                for (int k = 0; k + 1 < handle.ring.Length; k++)
                {
                    color.a = handle.near[k] || handle.near[k + 1] ? .95f : .25f;
                    Line(handle.ring[k], handle.ring[k + 1], color, bright ? 4 : picked ? 2.5f : 1.5f);
                }
            }
            foreach (Handle handle in shown)
            {
                if (handle.what == Grab.Ring) continue;
                bool bright = lit != null && lit.what == handle.what && (lit.at - handle.at).magnitude < 12;
                Color color = ColorOf(handle.what);
                float r = bright ? 8 : 6;
                if (handle.what == Grab.Add)
                {
                    Square(handle.at, r + 2, new Color(0, 0, 0, .6f));
                    Line(handle.at - new Vector2(r, 0), handle.at + new Vector2(r, 0), color, 2.5f);
                    Line(handle.at - new Vector2(0, r), handle.at + new Vector2(0, r), color, 2.5f);
                    continue;
                }
                Line(handle.foot, handle.at, color, 2);
                Square(handle.at, r + 1.5f, new Color(0, 0, 0, .6f));
                Square(handle.at, r, color);
            }
            if (lit == null) return;
            string text = Label(lit);
            var place = new Rect(mouse.x + 18, mouse.y - 32, 16 + 8.5f * text.Length, 25);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, .7f);
            GUI.DrawTexture(place, White);
            GUI.color = old;
            GUI.Label(new Rect(place.x + 6, place.y + 1, place.width, 24), text);
        }

        static void Square(Vector2 at, float r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(at.x - r, at.y - r, 2 * r, 2 * r), White);
            GUI.color = old;
        }
    }
}
