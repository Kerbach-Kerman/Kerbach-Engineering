// The handles on the part itself while the shape window is open, made to look like the arrows of KSP's own move tool. Every end and cut has a ring:
// click one to pick it, drag a cut's along the part. The picked one has arrows at its middle that move it (orange sideways, green up, light blue along
// the part; on an end that one changes the length), arrows at its edges for width (orange) and height (green), a yellow double arrow above it for the
// rake, and a ball on every corner of its outline. Drag a ball to move that corner; a picked corner gets two arrows of its own in place of the others
// until its ring is clicked. Ctrl+click picks several, which move together and answer to the keys of PointKeys.cs. A plus between two rings adds a cut there. Drawn flat over the scene, so nothing hides them and no part of the game's own
// picking is touched: while the pointer is on a handle, the window's input lock keeps the click from the craft.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KerbachEngineering
{
    public static partial class ProfileEditor
    {
        enum Grab { None, Ring, Slide, Width, Height, Up, Side, Rake, Length, Add, Corner, CornerSide, CornerUp, Spot, SpotLong, SpotHigh, SpotOut }        // the last four are in FittingEditor.cs

        class Handle
        {
            public Grab what;
            public int station;                             // for a ring, or the cut or end before a plus
            public Vector2 at, foot;                        // on the screen: the middle of its head, and the start of its shaft
            public Vector3 tail, tip;                       // in the world: an arrow's two ends
            public float pixel;                             // metres that one pixel is there
            public int corner, hand;                        // for a corner's: which one, and on which side of the part (1 or -1)
            public bool faces = true;                       // a corner on the side that faces the player
            public Vector3 origin, way;                     // in the world: where it is, and the direction in which it is pulled
            public Vector2[] ring; public bool[] near;      // on the screen, and which of its points face the player
            public float lever;                             // rake: how far above the middle it sits, in metres. Width, height: how many times half of it the outline reaches
        }

        static bool handles = true, only;                   // only: nothing but the picked ring, or the picked corner
        static int cornerHand = 1;                          // the side of the part on which the corner was picked
        static readonly List<Handle> shown = new List<Handle>();
        static Handle hover, pulled;
        static Station pulledFrom; static float pulledLength, pulledAlong; static Vector2 pulledAt;

        static bool Pulling { get { return pulled != null; } }
        static bool HandleBusy { get { return pulled != null || hover != null; } }

        static void LetGo() { pulled = null; hover = null; shown.Clear(); }

        // the colors of KSP's arrows: orange sideways, green up, light blue along the part
        static Color ColorOf(Grab what)
        {
            switch (what)
            {
                case Grab.Width: case Grab.Side: case Grab.CornerSide: return new Color(1, .33f, .02f);
                case Grab.Height: case Grab.Up: case Grab.CornerUp: return new Color(.05f, .95f, .05f);
                case Grab.Slide: case Grab.Length: case Grab.SpotLong: return new Color(0, .9f, 1);
                case Grab.SpotHigh: return new Color(1, .33f, .02f);
                case Grab.SpotOut: return new Color(.05f, .95f, .05f);
                case Grab.Spot: return SpotColor;
                case Grab.Rake: return new Color(1, .85f, .05f);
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
            else if (e.type == EventType.Repaint) Paint(camera, e.mousePosition);
        }

        internal static bool OverGameWindow { get { return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(); } }

        // works out where everything is on the screen now
        static void Place(Camera camera)
        {
            shown.Clear();
            if (Fits) { PlaceFittings(camera); return; }
            Transform body = target.part.transform;
            Vector3 eye = camera.transform.position;
            int count = target.StationCount;
            var tops = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                Station s = i == station ? current : target.GetStation(i);
                Vector3 middle = new Vector3(s.side, (s.at - .5f) * target.length, -s.up);
                float lean = Mathf.Tan(s.rake * Mathf.Deg2Rad);
                var line = new List<Vector2>(); var sharp = new List<bool>();
                s.outline.Trace(s.width, s.height, line, sharp, new List<float>());
                int step = Mathf.Max(1, line.Count / 40);
                var half = new List<Vector2>();
                for (int k = 0; k < line.Count; k++) if (k % step == 0 || sharp[k] || k == line.Count - 1) half.Add(line[k]);
                int n = half.Count;
                var ring = new Handle { what = Grab.Ring, station = i, ring = new Vector2[2 * n - 1], near = new bool[2 * n - 1], origin = body.TransformPoint(middle), way = body.up };
                bool visible = SolidHandles.OnScreen(camera, ring.origin, out ring.at);
                // an end that is turned to the player shows all of its ring
                bool open = i == 0 && Vector3.Dot(body.TransformDirection(new Vector3(0, -1, -lean)), eye - ring.origin) > 0
                    || i == count - 1 && Vector3.Dot(body.TransformDirection(new Vector3(0, 1, lean)), eye - ring.origin) > 0;
                for (int k = 0; k < 2 * n - 1; k++)         // down the right side and up the left
                {
                    Vector2 q = k < n ? half[k] : new Vector2(-half[2 * n - 2 - k].x, half[2 * n - 2 - k].y);
                    Vector3 world = body.TransformPoint(middle + new Vector3(q.x, -lean * q.y, q.y));
                    visible &= SolidHandles.OnScreen(camera, world, out ring.ring[k]);
                    ring.near[k] = open || Vector3.Dot(body.TransformDirection(new Vector3(q.x / s.width, 0, q.y / s.height)), eye - world) > 0;
                }
                float high = s.outline.points[0].y * s.height / 2;
                tops[i] = middle + new Vector3(0, -lean * high, high);
                if (!visible || only && i != station) continue;
                shown.Add(ring);
                if (i != station) continue;

                Vector3 up = new Vector3(0, lean, -1).normalized, side = Vector3.right;
                bool cornerPicked = selected >= 0 && selected < s.outline.points.Count;
                for (int k = 0; k < s.outline.points.Count; k++)
                {
                    if (only && cornerPicked && !picked.Contains(k)) continue;
                    Vector2 q = new Vector2(s.outline.points[k].x * s.width / 2, s.outline.points[k].y * s.height / 2);
                    foreach (int hand in new[] { 1, -1 })
                    {
                        if (hand < 0 && q.x == 0) continue;                         // on the middle line there is one, not two
                        Vector3 place = middle + new Vector3(hand * q.x, -lean * q.y, q.y);
                        var ball = new Handle { what = Grab.Corner, station = i, corner = k, hand = hand, origin = body.TransformPoint(place), way = body.right };
                        if (!SolidHandles.OnScreen(camera, ball.origin, out ball.at)) continue;
                        ball.faces = open || Vector3.Dot(body.TransformDirection(new Vector3(hand * q.x / s.width, 0, q.y / s.height)), eye - ball.origin) > 0;
                        shown.Add(ball);
                        if (k != selected || q.x != 0 && hand != cornerHand) continue;
                        if (k > 0 && k < s.outline.points.Count - 1) Arrow(camera, body, Grab.CornerSide, place, side * hand, 12, 74, k, hand);
                        Arrow(camera, body, Grab.CornerUp, place, up, 12, 74, k, hand);
                    }
                }
                if (cornerPicked) continue;                 // one set of arrows at a time

                float cos = Mathf.Cos(s.rake * Mathf.Deg2Rad), tall = s.Reach(-1) / cos;          // from the middle to the top along the leaning outline
                Vector2 wide = Vector2.zero;                // where the outline is widest, as near to the middle as it can be
                foreach (Vector2 q in line) if (q.x > wide.x * 1.005f || q.x > wide.x * .995f && Mathf.Abs(q.y) < Mathf.Abs(wide.y)) wide = q;
                foreach (int hand in new[] { 1, -1 })
                {
                    Arrow(camera, body, Grab.Width, middle + new Vector3(hand * wide.x, -lean * wide.y, wide.y), side * hand, 12, 72);
                    if (shown[shown.Count - 1].what == Grab.Width) shown[shown.Count - 1].lever = Mathf.Max(.2f, wide.x * 2 / s.width);
                    float reach = s.Reach(-hand);
                    Arrow(camera, body, Grab.Height, middle + up * hand * reach / cos, up * hand, 12, 72);
                    if (shown[shown.Count - 1].what == Grab.Height) shown[shown.Count - 1].lever = reach * 2 / s.height;
                }
                // at the middle, as KSP's move tool has them
                Arrow(camera, body, Grab.Up, middle, new Vector3(0, 0, -1), 20, 102);
                Arrow(camera, body, Grab.Side, middle, side, 20, 102);
                Arrow(camera, body, i == 0 || i == count - 1 ? Grab.Length : Grab.Slide, middle, i == 0 ? Vector3.down : Vector3.up, 20, 102);
                // the rake is pulled along the part, from a place above the top
                float pixel = SolidHandles.PixelAt(camera, body.TransformPoint(middle + up * tall)), far = tall + 98 * pixel;
                var rake = new Handle { what = Grab.Rake, station = i, origin = body.TransformPoint(middle + up * far), way = body.up, tail = body.TransformPoint(middle), lever = far * cos, pixel = pixel };
                if (SolidHandles.OnScreen(camera, rake.origin, out rake.at) && !EndOn(camera, rake)) { rake.foot = rake.at; shown.Add(rake); }
            }
            if (only) return;
            if (count - 2 >= KerbachProceduralFuselage.MaxCuts) return;
            for (int i = 0; i + 1 < count; i++)
            {
                Vector2 a, b;
                if (!SolidHandles.OnScreen(camera, body.TransformPoint(tops[i]), out a) || !SolidHandles.OnScreen(camera, body.TransformPoint(tops[i + 1]), out b) || (a - b).magnitude < 90) continue;
                var plus = new Handle { what = Grab.Add, station = i };
                SolidHandles.OnScreen(camera, body.TransformPoint((tops[i] + tops[i + 1]) / 2), out plus.at);
                shown.Add(plus);
            }
        }

        // it points at the player or away, where pulling it can't be seen
        static bool EndOn(Camera camera, Handle handle) { return Mathf.Abs(Vector3.Dot(handle.way, (handle.origin - camera.transform.position).normalized)) > .96f; }

        // an arrow that starts and ends so many pixels out from a point of the part
        static void Arrow(Camera camera, Transform body, Grab what, Vector3 from, Vector3 way, float start, float end, int corner = -1, int hand = 1)
        {
            Vector3 world = body.TransformPoint(from);
            var handle = new Handle { what = what, station = station, corner = corner, hand = hand, way = body.TransformDirection(way), pixel = SolidHandles.PixelAt(camera, world) };
            handle.tail = world + handle.way * start * handle.pixel; handle.tip = world + handle.way * end * handle.pixel;
            handle.origin = handle.tip - handle.way * SolidHandles.Head / 2 * handle.pixel;
            if (!EndOn(camera, handle) && SolidHandles.OnScreen(camera, handle.origin, out handle.at) && SolidHandles.OnScreen(camera, handle.tail, out handle.foot)) shown.Add(handle);
        }

        // the handle under the pointer: an arrow, ball or plus first, then the nearest ring on the side that faces the player
        static Handle Under(Vector2 mouse)
        {
            Handle best = null; float least = 11;
            foreach (Handle handle in shown)
            {
                if (handle.what == Grab.Ring || !handle.faces) continue;
                float d = (handle.at - mouse).magnitude;
                if (handle.what == Grab.Rake) d = Mathf.Max(0, d - 14);                                         // it is a wide one
                else if (handle.what != Grab.Corner && handle.what != Grab.Add && handle.what != Grab.Spot) d = Mathf.Min(d, Distance(mouse, handle.foot, handle.at) + 3);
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
            if (TakeFitting(handle, camera)) return;
            if (handle.what == Grab.Add) { AddCut(handle.station); hover = null; return; }
            if (handle.what == Grab.Ring) { if (handle.station != station) Show(handle.station); else selected = -1; }
            if (handle.what == Grab.Corner)
            {
                cornerHand = handle.hand;
                if (PointKeys.Ctrl) { Toggle(handle.corner); return; }
                if (picked.Contains(handle.corner)) chosen = handle.corner; else selected = handle.corner;
            }
            if (handle.what == Grab.Ring && (station == 0 || station == target.StationCount - 1)) return;          // an end's place is the length
            pulled = handle; pulledFrom = held = current.Clone(); pulledLength = target.length;
            if (handle.what == Grab.Corner) pulledAt = OnPlane(camera, pulledFrom, handle.origin);
            else if (!Along(camera, out pulledAlong)) pulled = null;
        }

        // where the pointer is on the leaning plane of a ring: metres sideways and towards the belly from its middle. Seen from the edge, only up and down count
        static Vector2 OnPlane(Camera camera, Station ring, Vector3 from)
        {
            Transform body = target.part.transform;
            float lean = Mathf.Tan(ring.rake * Mathf.Deg2Rad);
            Vector3 middle = body.TransformPoint(new Vector3(ring.side, (ring.at - .5f) * target.length, -ring.up));
            Vector3 side = body.right, down = body.TransformDirection(new Vector3(0, -lean, 1)), flat = Vector3.Cross(side, down).normalized;
            Ray sight = camera.ScreenPointToRay(Input.mousePosition);
            float slant = Vector3.Dot(flat, sight.direction);
            if (Mathf.Abs(slant) > .12f)
            {
                Vector3 hit = sight.origin + sight.direction * (Vector3.Dot(flat, middle - sight.origin) / slant) - middle;
                return new Vector2(Vector3.Dot(hit, side), Vector3.Dot(hit, down) / down.sqrMagnitude);
            }
            Vector3 way = down.normalized, between = from - sight.origin;
            float b = Vector3.Dot(way, sight.direction), along = (b * Vector3.Dot(sight.direction, between) - Vector3.Dot(way, between)) / Mathf.Max(.01f, 1 - b * b);
            return new Vector2(0, along / down.magnitude);
        }

        // where a corner is in the world, on the side of the part on which the corners were picked
        static Vector3 OnRing(Station ring, Vector2 q)
        {
            return target.part.transform.TransformPoint(new Vector3(ring.side + cornerHand * q.x, (ring.at - .5f) * target.length - Mathf.Tan(ring.rake * Mathf.Deg2Rad) * q.y, q.y - ring.up));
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

        internal static float Step(float value, float step) { return Mathf.Round(value / step) * step; }

        static void Pull(Camera camera)
        {
            if (PullFitting(camera)) return;
            float along = 0;
            if (pulled.what != Grab.Corner && !Along(camera, out along)) return;
            float by = along - pulledAlong;
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            float step = fine ? .005f : .025f;
            const float most = KerbachProceduralFuselage.MaxOffset;
            Station now = current.Clone();
            switch (pulled.what)
            {
                case Grab.Width: now.width = Mathf.Clamp(Step(pulledFrom.width + 2 * by / pulled.lever, step), .05f, 15); break;
                case Grab.Height: now.height = Mathf.Clamp(Step(pulledFrom.height + 2 * by * Mathf.Cos(pulledFrom.rake * Mathf.Deg2Rad) / pulled.lever, step), .05f, 15); break;
                case Grab.Up: now.up = Mathf.Clamp(Step(pulledFrom.up + by, step), -most, most); break;
                case Grab.Side: now.side = Mathf.Clamp(Step(pulledFrom.side + by, step), -most, most); break;
                case Grab.Ring: case Grab.Slide:
                    float from = Step(pulledFrom.at * target.length + by, step);
                    now.at = Mathf.Clamp(from, target.GetStation(station - 1).at * target.length + .05f, target.GetStation(station + 1).at * target.length - .05f) / target.length;
                    break;
                case Grab.Corner: case Grab.CornerSide: case Grab.CornerUp:
                    if (pulled.corner >= pulledFrom.outline.points.Count) return;
                    Vector2 was = pulledFrom.Corner(pulled.corner), to = was;
                    if (pulled.what == Grab.Corner) { Vector2 moved = OnPlane(camera, pulledFrom, pulled.origin) - pulledAt; to += new Vector2(pulled.hand * moved.x, moved.y); }
                    else if (pulled.what == Grab.CornerSide) to.x += by;
                    else to.y -= by * Mathf.Cos(pulledFrom.rake * Mathf.Deg2Rad);
                    if (Mathf.Abs(to.x - was.x) > step / 2) to.x = Step(to.x, step); else to.x = was.x;
                    if (Mathf.Abs(to.y - was.y) > step / 2) to.y = Step(to.y, step); else to.y = was.y;
                    Put(q => q + to - was);                     // and the other picked ones with it
                    return;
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
                case Grab.Corner: case Grab.CornerSide: case Grab.CornerUp:
                    if (handle.corner >= outline.points.Count) return "";
                    Vector2 q = outline.points[handle.corner];
                    return "Corner " + (handle.corner + 1) + ":  " + (q.x * current.width / 2).ToString("0.###", Plain) + " m out, " + (-q.y * current.height / 2).ToString("0.###", Plain) + " m up";
                case Grab.Slide: return "Position " + (current.at * target.length).ToString("0.###", Plain) + " m";
                case Grab.Add: return "Add a cut here";
                case Grab.Spot: case Grab.SpotLong: case Grab.SpotHigh: case Grab.SpotOut: return FittingLabel(handle);
                default: return pulled == handle ? "Position " + (current.at * target.length).ToString("0.###", Plain) + " m" : Name(handle.station);
            }
        }

        static void Paint(Camera camera, Vector2 mouse)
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
                bool bright = lit != null && lit.what == handle.what && lit.corner == handle.corner && (lit.at - handle.at).magnitude < 12;
                Color color = Color.Lerp(ColorOf(handle.what), Color.white, bright ? .45f : 0);
                float big = bright ? 1.2f : 1;
                if (handle.what == Grab.Add)
                {
                    float r = 6 * big;
                    Square(handle.at, r + 2, new Color(0, 0, 0, .6f));
                    Line(handle.at - new Vector2(r, 0), handle.at + new Vector2(r, 0), color, 2.5f);
                    Line(handle.at - new Vector2(0, r), handle.at + new Vector2(0, r), color, 2.5f);
                }
                else if (handle.what == Grab.Corner) SolidHandles.Ball(handle.at, (handle.faces ? 5.5f : 3.5f) * big, picked.Contains(handle.corner) ? new Color(1, .8f, .2f) : color, handle.faces ? 1 : .4f);
                else if (handle.what == Grab.Spot) SolidHandles.Ball(handle.at, (handle.faces ? 7 : 4) * big, handle.corner == fitted ? new Color(1, .8f, .2f) : color, handle.faces ? 1 : .4f);
                else if (handle.what == Grab.Rake) SolidHandles.Bow(camera, handle.tail, handle.origin, handle.way, handle.pixel * big, color);
                else SolidHandles.Arrow(camera, handle.tail, handle.tip, handle.pixel * big, color);
            }
            SolidHandles.Flush();
            if (lit == null && !(keys.Active && keysOnPart)) return;
            string text = lit == null ? keys.Label(Grid, "m") : Label(lit);
            var place = new Rect(mouse.x + 18, mouse.y - 32, 16 + 8.5f * text.Length, 25);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, .7f);
            GUI.DrawTexture(place, White);
            GUI.color = old;
            GUI.Label(new Rect(place.x + 6, place.y + 1, place.width, 24), text);
        }

        internal static void Square(Vector2 at, float r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(at.x - r, at.y - r, 2 * r, 2 * r), White);
            GUI.color = old;
        }
    }
}
