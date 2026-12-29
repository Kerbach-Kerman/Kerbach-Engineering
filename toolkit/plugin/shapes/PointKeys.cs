// SHARED by the fuselage's and the wing's window: keys that work on the picked points, after the ones Blender has. G moves them with the pointer, S
// scales them, R turns them; a click or Enter ends it, Esc or a right click takes it back, X or Y keeps it to one direction, Shift makes the steps
// fine. Without the pointer: the arrow keys nudge, Delete removes, Ctrl+A picks all, Esc none. Which points there are, and what moving one means, is
// the window's business; this class knows only places on a plane, x sideways and y up and down (down in the fuselage's outline, up in the wing's
// pictures; Upwards says which). The windows hold KSP's own keys back while the pointer is over them or one of their handles, or a move is under way.
using UnityEngine;

namespace KerbachEngineering
{
    internal enum Press { None, Move, Scale, Turn, All, Remove, Drop, Done, Left, Right, Up, Down }

    internal class PointKeys
    {
        static readonly KeyCode[] Arrows = { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow };

        Press does = Press.None;                            // Move, Scale or Turn while one is under way
        int only;                                           // 0 = free, 1 = sideways only, 2 = up and down only
        Vector2 start, now, pivot;
        float size, angle, last;                            // Scale: how far out counts as one; Turn: degrees so far, and the pointer's direction
        float upwards = 1;
        int polled = -1, ended = -1;                        // frames
        bool held;                                          // the click that ended it is still down
        float repeat;                                       // when an arrow key that is held counts again

        public static bool Fine { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
        public static bool Ctrl { get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } }

        public bool Active { get { return does != Press.None; } }
        /// <summary>The craft must not get any clicks or keys.</summary>
        public bool Busy { get { return Active || held; } }
        /// <summary>A click now is only for ending the move, not for what lies under the pointer.</summary>
        public bool Swallows { get { return Active || held || ended == Time.frameCount; } }

        /// <summary>What was pressed since the last frame. listen: the pointer is where the keys count. Call it on every Layout event; it answers once per frame.</summary>
        public Press Poll(bool listen)
        {
            if (polled == Time.frameCount) return Press.None;
            polled = Time.frameCount;
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) held = false;
            if (Active)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return Press.Done;
                if (Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape)) return Press.Drop;
                if (Input.GetKeyDown(KeyCode.X)) only = only == 1 ? 0 : 1;
                if (Input.GetKeyDown(KeyCode.Y)) only = only == 2 ? 0 : 2;
                return Press.None;
            }
            if (!listen || GUIUtility.keyboardControl != 0) return Press.None;             // a number or name is being typed
            if (Ctrl) return Input.GetKeyDown(KeyCode.A) ? Press.All : Press.None;         // Ctrl+Z and the like stay KSP's
            if (Input.GetKeyDown(KeyCode.G)) return Press.Move;
            if (Input.GetKeyDown(KeyCode.S)) return Press.Scale;
            if (Input.GetKeyDown(KeyCode.R)) return Press.Turn;
            if (Input.GetKeyDown(KeyCode.Delete)) return Press.Remove;
            if (Input.GetKeyDown(KeyCode.Escape)) return Press.Drop;
            for (int i = 0; i < 4; i++)
            {
                if (Input.GetKeyDown(Arrows[i])) repeat = Time.realtimeSinceStartup + .4f;
                else if (!Input.GetKey(Arrows[i]) || Time.realtimeSinceStartup < repeat) continue;
                else repeat = Time.realtimeSinceStartup + .06f;
                return Press.Left + i;
            }
            return Press.None;
        }

        /// <summary>One step of an arrow key.</summary>
        public static Vector2 Nudge(Press press, float step, float upwards)
        {
            return press == Press.Left ? new Vector2(-step, 0) : press == Press.Right ? new Vector2(step, 0) : new Vector2(0, press == Press.Up ? step * upwards : -step * upwards);
        }

        /// <summary>size: about how large the shape is, so that a scaling that starts close to the pivot is not too quick. upwards: 1 if y grows up on the screen, else -1.</summary>
        public void Begin(Press what, Vector2 pointer, Vector2 around, float shape, float up)
        {
            does = what; only = 0; start = now = pointer; pivot = around; angle = 0; upwards = up;
            size = Mathf.Max((start - pivot).magnitude, shape / 4, 1e-4f);
            last = Mathf.Atan2(start.y - pivot.y, start.x - pivot.x);
        }

        public void End() { does = Press.None; ended = Time.frameCount; held = Input.GetMouseButton(0) || Input.GetMouseButton(1); }
        /// <summary>The part is gone.</summary>
        public void Forget() { does = Press.None; held = false; }

        public void Follow(Vector2 pointer)
        {
            now = pointer;
            float way = Mathf.Atan2(now.y - pivot.y, now.x - pivot.x), turned = way - last;
            if (turned > Mathf.PI) turned -= 2 * Mathf.PI; else if (turned < -Mathf.PI) turned += 2 * Mathf.PI;
            angle += turned * Mathf.Rad2Deg; last = way;
        }

        static float Step(float value, float step) { return step <= 0 ? value : Mathf.Round(value / step) * step; }

        Vector2 Moved(Vector2 grid) { return new Vector2(only == 2 ? 0 : Step(now.x - start.x, grid.x), only == 1 ? 0 : Step(now.y - start.y, grid.y)); }
        float Share { get { return Mathf.Max(.05f, Step(1 + ((now - pivot).magnitude - (start - pivot).magnitude) / size, Fine ? .01f : .05f)); } }
        float Angle { get { return Step(angle, Fine ? 1 : 5); } }

        /// <summary>Where a point goes that was here when it began. grid: the steps of a move.</summary>
        public Vector2 To(Vector2 point, Vector2 grid)
        {
            if (does == Press.Move) return point + Moved(grid);
            Vector2 out0 = point - pivot;
            if (does == Press.Scale) return pivot + new Vector2(only == 2 ? out0.x : out0.x * Share, only == 1 ? out0.y : out0.y * Share);
            float a = Angle * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return pivot + new Vector2(cos * out0.x - sin * out0.y, sin * out0.x + cos * out0.y);
        }

        public string Label(Vector2 grid, string unit, float times = 1)
        {
            System.Func<float, string> text = f => (f * times).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            if (does == Press.Move) { Vector2 by = Moved(grid); return "Move " + text(by.x) + " " + unit + " across, " + text(by.y * upwards) + " " + unit + " up"; }
            return does == Press.Scale ? "Scale " + Mathf.RoundToInt(Share * 100) + " %" : "Turn " + Mathf.RoundToInt(-Angle * upwards) + "\u00b0";
        }

        public static string Ways(bool small) { return small ? "Click: done.  Esc: back." : "Click: done.  Esc: back.  X or Y: one direction.  Shift: fine."; }

        /// <summary>The middle of the points' extent.</summary>
        public static Vector2 Middle(System.Collections.Generic.IEnumerable<Vector2> points)
        {
            Vector2 least = Vector2.one * float.MaxValue, most = Vector2.one * float.MinValue;
            foreach (Vector2 p in points) { least = Vector2.Min(least, p); most = Vector2.Max(most, p); }
            return (least + most) / 2;
        }

        // ---- for the pictures in the windows

        /// <summary>The box drawn to pick what is in it.</summary>
        public static Rect Box(Vector2 a, Vector2 b) { return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y)); }

        /// <summary>The piece of a line that lies in the picture; false if none does.</summary>
        public static bool Clip(Rect r, ref Vector2 a, ref Vector2 b)
        {
            Vector2 way = b - a, from = a;
            float t0 = 0, t1 = 1;
            for (int side = 0; side < 4; side++)
            {
                float p = side == 0 ? -way.x : side == 1 ? way.x : side == 2 ? -way.y : way.y;
                float q = side == 0 ? from.x - r.xMin : side == 1 ? r.xMax - from.x : side == 2 ? from.y - r.yMin : r.yMax - from.y;
                if (p == 0) { if (q < 0) return false; continue; }
                if (p < 0) t0 = Mathf.Max(t0, q / p); else t1 = Mathf.Min(t1, q / p);
            }
            if (t0 > t1) return false;
            a = from + way * t0; b = from + way * t1;
            return true;
        }
    }
}
