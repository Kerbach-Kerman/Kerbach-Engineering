// The shape window of the procedural parts. From top to bottom: which part, its length; the part from the side, where an end or a cut is picked, slid
// along and leaned; and the picked one's size and outline, which the player draws: drag corners, click the line for a new one, right-click one to
// remove it, and give each a rounding. Ctrl+click or a box round them picks several, which then move together; keys: PointKeys.cs. An end can take the shape of the part attached to it. Outlines can be saved under a name for other parts and
// craft. The small version shows the numbers only. The handles on the part itself are in ShapeHandles.cs. Opened from a part's right-click menu or the button on the editor's toolbar (ShapeButton.cs), which also draws it.
using System.Collections.Generic;
using System.IO;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public static partial class ProfileEditor
    {
        const string Lock = "KerbachProfileEditor";
        const float Grip = 9, Wide = 700, High = 690, Pad = 12, Row = 28, Right = 356, RightWide = Wide - Right - Pad, SmallHigh = 420, InsideHigh = 162, BayHigh = 192;
        internal static readonly System.Globalization.CultureInfo Plain = System.Globalization.CultureInfo.InvariantCulture;

        // name, outline: ready-made shapes to start from
        static readonly string[,] Presets =
        {
            { "Round", "0,-1,0 1,-1,1 1,1,1 0,1,0" },
            { "Box", "0,-1,0 1,-1,0 1,1,0 0,1,0" },
            { "Rounded box", "0,-1,0 1,-1,0.3 1,1,0.3 0,1,0" },
            { "Flat sides", "0,-1,0 1,-1,1 1,-0.3,0 1,0.3,0 1,1,1 0,1,0" },
            { "Flat floor", "0,-1,0 1,-1,1 1,1,0.25 0,1,0" },
            { "Egg", "0,-1,0 0.62,-1,1 1,0.3,1 0.8,1,1 0,1,0" },
            { "Six sides", "0,-1,0 0.5,-1,0 1,0,0 0.5,1,0 0,1,0" },
            { "Chined", "0,-1,0 0.45,-1,0.6 1,0.1,0 0.45,1,0.6 0,1,0" },
            { "Cabin", "0,-1,0 0.7,-1,0.25 1,0.1,0.15 1,1,0.1 0,1,0" },
            { "Boat, V bottom", "0,-1,0 1,-1,0 1,-0.2,0.3 0,1,0.15" },
            { "Boat, round bottom", "0,-1,0 1,-1,0 1,1,1 0,1,0" },
        };

        static KerbachProceduralFuselage target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static bool open, snap = true, dragging;
        static int station;                                 // which end or cut is shown: 0 = rear end
        static Station current;                             // a copy of it, changed here and handed back
        static Outline outline { get { return current.outline; } set { current.outline = value; } }
        static int chosen = -1;                             // the corner picked last, which has the arrows and the rounding
        static readonly HashSet<int> picked = new HashSet<int>();      // all picked corners, chosen among them
        static int selected { get { return chosen; } set { chosen = value; picked.Clear(); if (value >= 0) picked.Add(value); } }
        static readonly PointKeys keys = new PointKeys();
        static Station held;                                // as it was when a drag or a move by key began
        static bool keysOnPart;                             // the pointer moves them on the part, not in the window
        static Vector2 pointer;                             // in the outline's picture: metres from the middle
        static float canvasScale;                           // pixels per metre there, held still while something moves
        static bool boxing; static Vector2 boxFrom;         // a box is drawn to pick corners
        const int Id = 0x4B455348;
        static Rect window = new Rect(120, 120, Wide, High);
        static Vector2 put;                                 // where PartsList.Beside left it
        static string message = "";
        internal static readonly Dictionary<string, string> typing = new Dictionary<string, string>();       // number boxes being typed in
        static Vector2 scroll;
        static string saveName = "";
        static int shelf;                                   // 0 = ready-made shapes, 1 = the player's own, 2 = hollow and fuel, 3 = a bay's doors, 4 = windows and turret spots
        static bool inside;                                 // the small window shows hollow and fuel too
        static bool doors;                                  // or a bay's doors
        static bool HasBay { get { return target != null && target.Bay != null; } }
        static float Below { get { return HasBay && doors ? BayHigh : Fits ? FitsHigh : inside ? InsideHigh : 0; } }
        static float Extra { get { return HasBay && shelf == 3 ? 52 : Fits ? 106 : 0; } }          // the doors need a taller window
        static bool small;                                  // the window with the numbers only
        static bool autoMatch = true;                       // an end that was never shaped by hand takes the shape of what it is attached to
        static float sideScale;                             // pixels per metre in the side view, held still while something is dragged there
        static Vector2 dragFrom;                            // where the drag began
        static int dragWay;                                 // 0 = not clear yet, 1 = up and down, 2 = along the part
        static float dragUp;                                // how far up it was then
        static int sideGrip;                                // what is dragged there: -1 the top, 1 the belly, 0 the whole cut
        static List<KeyValuePair<string, string>> saved;
        static List<KerbachProceduralFuselage> all = new List<KerbachProceduralFuselage>();         // on this craft, one of each symmetry group
        static float listed = -1;
        static Part lit;
        static Texture2D white;

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/profiles.cfg"); } }

        public static bool IsOpen { get { return open; } }
        /// <summary>Corners follow the pointer without a mouse button held: not yet a finished step.</summary>
        public static bool IsMoving { get { return keys.Active; } }

        /// <summary>Opens the window for this part, or turns it to this part if it is open.</summary>
        public static void Open(KerbachProceduralFuselage module)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            Load();
            if (module == null || module == target) return;
            target = module; craftId = module.part.craftID; dragging = boxing = false; keys.Forget();
            Show(station);
        }

        /// <summary>From the toolbar: the part shown last if it is still there, else the first on the craft.</summary>
        public static void OpenAny()
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            Load();
            if (target == null) { Find(); if (target == null && all.Count > 0) Open(all[0]); }
        }

        public static void Close()
        {
            if (keys.Active && target != null) TakeBack();
            open = false; dragging = boxing = false; keys.Forget();
            if (ReadyWindow.IsOpen(false)) ReadyWindow.Close();
            LetGo();
            Light(null);
            InputLockManager.RemoveControlLock(Lock);
        }

        /// <summary>A part is going away: deleted, or made anew by an undo.</summary>
        public static void Lost(KerbachProceduralFuselage module)
        {
            if (lit == module.part) lit = null;
            if (target == module) { target = null; dragging = boxing = false; keys.Forget(); LetGo(); }
            listed = -1;
        }

        static void Load()
        {
            if (saved != null) return;
            saved = new List<KeyValuePair<string, string>>();
            ConfigNode file = File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null;
            if (file == null) return;
            autoMatch = file.GetValue("autoMatch") != "False"; handles = file.GetValue("handles") != "False"; small = file.GetValue("small") == "True"; only = file.GetValue("only") == "True";
            foreach (ConfigNode node in file.GetNodes("PROFILE"))
                if (node.HasValue("name") && Outline.Parse(node.GetValue("outline")) != null)
                    saved.Add(new KeyValuePair<string, string>(node.GetValue("name"), node.GetValue("outline")));
        }

        static void Save()
        {
            var file = new ConfigNode();
            file.AddValue("autoMatch", autoMatch); file.AddValue("handles", handles); file.AddValue("small", small); file.AddValue("only", only);
            foreach (KeyValuePair<string, string> profile in saved)
            {
                ConfigNode node = file.AddNode("PROFILE");
                node.AddValue("name", profile.Key); node.AddValue("outline", profile.Value);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
            file.Save(SavedFile);
        }

        /// <summary>A procedural part was just attached: its ends take the shapes of what they touch, unless the player shaped them or wants none of it.</summary>
        public static void Attached(KerbachProceduralFuselage module)
        {
            Load();
            if (!autoMatch) return;
            string said = module.AutoMatch();
            if (said != "" && target == module) { Show(station); message = said; }
        }

        // lists the craft's procedural parts, and finds the target again after an undo
        static void Find()
        {
            listed = Time.realtimeSinceStartup;
            all.Clear();
            if (EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                var module = part.Modules.GetModule<KerbachProceduralFuselage>();
                if (module == null) continue;
                if (target == null && part.craftID == craftId) Open(module);
                if (!all.Exists(m => m.part.symmetryCounterparts.Contains(part))) all.Add(module);
            }
        }

        static void Light(Part part)
        {
            if (lit == part) return;
            if (lit != null) lit.SetHighlight(false, false);
            lit = part;
            if (lit != null) lit.SetHighlight(true, false);
        }

        /// <summary>Called from the toolbar button's OnGUI.</summary>
        /// <summary>The part whose shape the open window shows, or null.</summary>
        internal static KerbachProceduralFuselage Target { get { return open ? target : null; } }

        public static void Draw()
        {
            if (!open) return;
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup - listed > .5f && !dragging && !Pulling) Find();
            GUI.skin = WindowStyle.Skin;
            window.width = target != null && small ? RightWide + 2 * Pad : Wide; window.height = target == null ? 104 : small ? SmallHigh + Below : High + Extra;
            Resize.Keep(Id, ref window);
            bool overWindow = Resize.Over(Id, window);
            DrawHandles(overWindow || dragging || boxing || keys.Swallows || ReadyWindow.Over);
            if (Event.current.type == EventType.Layout) Keys(overWindow);
            window = GUI.Window(Id, window, Window, "");
            ReadyShape ready = ReadyWindow.Draw(false);
            if (ready != null && target != null && target.IsShown && !keys.Active) TakeReady(ready);
            // while the pointer is over the window or a handle, clicks must not reach the craft behind it. Undo still works, except while typing
            if (overWindow || dragging || boxing || keys.Busy || HandleBusy) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 && overWindow ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
            if (!overWindow && Event.current.type == EventType.Repaint) Light(null);
        }

        static void Show(int index)
        {
            station = Mathf.Clamp(index, 0, target.StationCount - 1);
            current = target.GetStation(station); selected = -1; message = ""; typing.Clear();
        }

        // hands the changed end or cut back, and takes over what the part made of its place, rake and offset
        static void Apply()
        {
            target.SetStation(station, current);
            Station now = target.GetStation(station);
            current.at = now.at; current.rake = now.rake; current.side = now.side; current.up = now.up;
        }

        static void Lean(float degrees)
        {
            current.rake = degrees;
            Apply();
            message = Mathf.Abs(current.rake - degrees) < .01f ? "" : "It can lean no further here. A longer part, or more room to the next cut, allows more.";
        }

        static string Name(int index) { return index == 0 ? "Rear end" : index == target.StationCount - 1 ? "Front end" : "Cut " + index; }

        internal static bool Button(float x, float y, float width, string text, string hint = "") { return GUI.Button(new Rect(x, y, width, 25), new GUIContent(text, hint)); }

        // a slider with a box to type the exact number in; true if the number changed. floor: the smallest number that may be typed
        internal static bool Number(float x, float y, float width, string label, string hint, ref float value, float least, float most, float floor, float step, string unit)
        {
            GUI.Label(new Rect(x, y, 62, 25), new GUIContent(label, hint));
            float now = value;
            float held = Mathf.Clamp(now, least, most), slid = GUI.HorizontalSlider(new Rect(x + 64, y + 7, width - 154, 14), held, least, most);
            // only when the slider itself was moved: then in whole steps. A typed or matched number in between stays as it is
            if (slid != held) { now = Mathf.Clamp(Mathf.Round(slid / step) * step, least, most); typing.Remove(label); }
            string shown, plain = now.ToString("0.###", Plain);
            float number;
            var style = System.Globalization.NumberStyles.Float;
            // what is being typed stays as typed ("1." or "1.50") for as long as it still means the number shown
            if (!typing.TryGetValue(label, out shown)) shown = plain;
            else if (float.TryParse(shown.Replace(',', '.'), style, Plain, out number) && number >= floor && Mathf.Abs(number - now) > .0005f) shown = plain;
            string typed = GUI.TextField(new Rect(x + width - 82, y, 58, 24), shown, 7);
            if (typed != shown)
            {
                typing[label] = typed;
                if (float.TryParse(typed.Replace(',', '.'), style, Plain, out number) && number >= floor) now = number;
            }
            GUI.Label(new Rect(x + width - 20, y, 22, 25), unit);
            if (now == value) return false;
            value = now;
            return true;
        }

        static List<int> Picked() { var all = new List<int>(picked); all.Sort(); return all; }

        // one more corner picked, or one fewer
        static void Toggle(int corner)
        {
            if (picked.Remove(corner)) { if (chosen == corner) chosen = picked.Count == 0 ? -1 : Picked()[0]; }
            else { picked.Add(corner); chosen = corner; }
        }

        // the picked corners go from where they were when it began to where this says
        static void Put(System.Func<Vector2, Vector2> where)
        {
            List<int> which = Picked();
            if (which.Count == 0 || which[which.Count - 1] >= held.outline.points.Count) return;
            Station now = held.WithCorners(which, which.ConvertAll(i => where(held.Corner(i))));
            if (now.outline.ToString() == current.outline.ToString()) return;
            typing.Clear();
            current.outline = now.outline;
            Apply();
        }

        static void TakeBack() { current.outline = held.outline.Clone(); Apply(); }

        // the steps of a move in metres: in the window those of its grid, on the part a round number
        static Vector2 Grid
        {
            get
            {
                if (keysOnPart) return Vector2.one * (PointKeys.Fine ? .005f : .025f);
                return snap && !PointKeys.Fine ? new Vector2(held.width / 40, held.height / 40) : Vector2.one * .001f;
            }
        }

        // the keys for the picked corners (PointKeys.cs). The pivot lies on the middle line, because the other half of the shape does the same
        static void Keys(bool overWindow)
        {
            bool usable = target != null && !Fits && target.IsShown && EditorLogic.SelectedPart == null;
            if (!usable) { keys.Forget(); return; }
            Press press = keys.Poll((overWindow || hover != null) && !dragging && !boxing && pulled == null);
            if (keys.Active)
            {
                if (press == Press.Drop) { TakeBack(); keys.End(); return; }
                keys.Follow(Pointer());
                Vector2 grid = Grid;
                Put(p => keys.To(p, grid));
                if (press == Press.Done) keys.End();
                return;
            }
            if (press == Press.None) return;
            message = "";
            if (press == Press.All) { for (int i = 0; i < outline.points.Count; i++) picked.Add(i); if (chosen < 0) chosen = 0; return; }
            if (press == Press.Drop) { selected = -1; return; }
            if (picked.Count == 0) { message = "First pick corners: click one, Ctrl+click more, or draw a box round them."; return; }
            if (press == Press.Remove) { Remove(Picked()); return; }
            held = current.Clone();
            if (press >= Press.Left) { Vector2 by = PointKeys.Nudge(press, PointKeys.Fine ? .005f : .025f, -1); Put(p => p + by); return; }
            keysOnPart = small || !overWindow;
            Vector2 middle = PointKeys.Middle(Picked().ConvertAll(i => held.Corner(i)));
            if (press == Press.Turn)
            {
                if (picked.Count < 2) { message = "Pick at least two corners to turn them."; return; }
            }
            else middle.x = 0;
            keys.Begin(press, Pointer(), middle, Mathf.Max(held.Wide, held.Tall), -1);
        }

        static Vector2 Pointer()
        {
            if (!keysOnPart) return pointer;
            Vector2 at = OnPlane(EditorLogic.fetch.editorCamera, held, OnRing(held, held.Corner(Mathf.Clamp(chosen, 0, held.outline.points.Count - 1))));
            return new Vector2(cornerHand * at.x, at.y);
        }

        // takes corners out; the two on the middle line stay, and at least three in all
        static void Remove(List<int> which)
        {
            for (int i = which.Count - 1; i >= 0; i--)
                if (which[i] > 0 && which[i] < outline.points.Count - 1 && outline.points.Count > 3) { outline.points.RemoveAt(which[i]); outline.rounding.RemoveAt(which[i]); }
            selected = -1; Apply();
        }

        static void Window(int id)
        {
            if (keys.Swallows && Event.current.type == EventType.MouseDown) Event.current.Use();       // the click that ends a move
            WindowStyle.Header(target != null && small ? "Fuselage" : "Fuselage Shape");       // the small one has no room for more beside its buttons
            if (GUI.Button(new Rect(window.width - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (target == null)
            {
                GUI.Label(new Rect(Pad, 34, Wide - 2 * Pad, 25), "Place a Procedural Fuselage, or click one on your craft, to change its shape.");
                if (all.Count > 0 && Button(Pad, 64, 220, "Show the first on this craft")) Open(all[0]);
                GUI.DragWindow();
                return;
            }
            if (GUI.Button(new Rect(window.width - 98, 5, 62, 22), new GUIContent(small ? "Full" : "Small", small ? "Shows the outline and the ready-made shapes too" : "Shows only the numbers"))) { small = !small; Save(); return; }

            if (GUI.Toggle(new Rect(window.width - 192, 5, 88, 22), ReadyWindow.IsOpen(false), new GUIContent("Ready-made", "Whole fuselage sections of real aircraft, to change from there"), GUI.skin.button) != ReadyWindow.IsOpen(false)) ReadyWindow.Toggle(false, Id, window);

            if (small)
            {
                if (!DrawChooser(34)) return;
                GUI.Label(new Rect(window.width - 130, 34, 120, 25), "Weight " + target.WeightText);
                DrawLength(Pad, 62, RightWide);
                DrawStations(92, 156, 236, Pad, 120);
                DrawNumbers(Pad, 150);
                DrawSwitches(Pad, 322);
                float halfway = (RightWide - 6) / 2;
                if (HasBay && GUI.Toggle(new Rect(Pad, 350, halfway, 25), doors, "Doors", GUI.skin.button) != doors) { doors = !doors; inside = false; typing.Clear(); }
                if (GUI.Toggle(HasBay ? new Rect(Pad + halfway + 6, 350, halfway, 25) : new Rect(Pad, 350, target.CanFit ? halfway : RightWide, 25), inside, HasBay ? "Wall and ends" : "Hollow and fuel", GUI.skin.button) != inside) { inside = !inside; doors = false; fits = false; }
                if (target.CanFit && GUI.Toggle(new Rect(Pad + halfway + 6, 350, halfway, 25), fits, new GUIContent("Windows, turrets", "Windows, bubbles and places for guns and turrets"), GUI.skin.button) != fits) { fits = !fits; inside = false; typing.Clear(); message = ""; }
                if (HasBay && doors) DrawBay(Pad, 380); else if (Fits) DrawFittings(Pad, 380); else if (inside) DrawInside(Pad, 380);
                Help(378 + Below, Fits ? "Drag a ball on the part to move it." : picked.Count > 0 ? "Keys: G move, S scale, R turn, arrows nudge, Del removes." : "Drag the arrows and corners on the part. Click a ring to pick it.");
                GUI.DragWindow();
                return;
            }

            if (!DrawChooser(34)) return;
            DrawLength(226, 34, 300);
            GUI.Label(new Rect(552, 34, 140, 25), "Weight " + target.WeightText);
            DrawSide(new Rect(Pad, 64, Wide - 2 * Pad, 130));
            DrawStations(200, 170, 260, 392, 200);

            // its outline
            float y = 234;
            DrawCanvas(new Rect(Pad, y, 332, 388));
            if (selected >= 0 && selected < outline.points.Count)
            {
                GUI.Label(new Rect(Pad, 628, 130, 25), "Corner rounding");
                float held = outline.rounding[selected], slid = GUI.HorizontalSlider(new Rect(Pad + 126, 635, 150, 14), held, 0, 1);
                GUI.Label(new Rect(Pad + 284, 628, 56, 25), Mathf.RoundToInt(slid * 100) + " %");
                if (slid != held) { foreach (int i in picked) outline.rounding[i] = Mathf.Round(slid * 20) / 20; Apply(); }
            }
            else GUI.Label(new Rect(Pad, 628, 332, 25), "Click a corner to round it, Ctrl+click for more.");

            y = DrawNumbers(Right, y) + 2;
            float half = (RightWide - 6) / 2;
            if (station > 0 && Button(Right, y, half, "Copy " + Name(station - 1), "Takes the outline and size of the one behind this")) Copy(station - 1);
            if (station < target.StationCount - 1 && Button(Right + half + 6, y, half, "Copy " + Name(station + 1), "Takes the outline and size of the one in front of this")) Copy(station + 1);

            // outlines to start from
            y += Row + 6;
            if (shelf == 3 && !HasBay || shelf == 4 && !target.CanFit) shelf = 0;
            if (HasBay)
            {
                if (GUI.Toggle(new Rect(Right, y, 66, 25), shelf == 0, new GUIContent("Shapes", "Ready-made outlines to start from"), GUI.skin.button)) shelf = 0;
                if (GUI.Toggle(new Rect(Right + 70, y, 86, 25), shelf == 1, new GUIContent("My shapes", "Outlines you saved"), GUI.skin.button)) shelf = 1;
                if (GUI.Toggle(new Rect(Right + 160, y, 104, 25), shelf == 2, new GUIContent("Wall, ends", "The wall's thickness, and whether the ends are open"), GUI.skin.button)) shelf = 2;
                if (GUI.Toggle(new Rect(Right + 268, y, RightWide - 268, 25), shelf == 3, new GUIContent("Doors", "The opening and its doors"), GUI.skin.button)) { if (shelf != 3) typing.Clear(); shelf = 3; }
            }
            else
            {
            if (GUI.Toggle(new Rect(Right, y, 56, 25), shelf == 0, new GUIContent("Shapes", "Ready-made outlines to start from"), GUI.skin.button)) shelf = 0;
            if (GUI.Toggle(new Rect(Right + 59, y, 76, 25), shelf == 1, new GUIContent("My shapes", "Outlines you saved"), GUI.skin.button)) shelf = 1;
            if (GUI.Toggle(new Rect(Right + 138, y, 86, 25), shelf == 2, new GUIContent("Hollow, fuel", "Opens the part up, or makes it a fuel tank"), GUI.skin.button)) shelf = 2;
            if (target.CanFit && GUI.Toggle(new Rect(Right + 227, y, RightWide - 227, 25), shelf == 4, new GUIContent("Windows, guns", "Windows, bubbles and places for guns and turrets"), GUI.skin.button) && shelf != 4) { shelf = 4; selected = -1; typing.Clear(); message = ""; }
            }
            y += Row + 2;
            if (shelf == 0) DrawPresets(y); else if (shelf == 1) DrawSaved(y); else if (shelf == 2) DrawInside(Right, y); else if (shelf == 3) DrawBay(Right, y); else DrawFittings(Right, y);

            snap = GUI.Toggle(new Rect(Right + 216, 632 + Extra, 116, 25), snap, new GUIContent("Snap to grid", "Corners dragged in this window jump in steps of 5 %"));
            DrawSwitches(Right, 632 + Extra);
            Help(660 + Extra, Fits ? "Drag a ball on the part to move it, and the arrows for its size. Shift: fine." : picked.Count > 0 ? "Keys: G move, S scale, R turn, arrows nudge, Del removes, Ctrl+A all. Shift: fine." : "Drag a corner to move it, click the line to add one, right-click one to remove it.");
            GUI.DragWindow();
        }

        // a setting that is kept for the next time
        static void Switch(float x, float y, float width, ref bool on, string text, string hint)
        {
            bool now = GUI.Toggle(new Rect(x, y, width, 25), on, new GUIContent(text, hint));
            if (now != on) { on = now; Save(); }
        }

        // what is drawn on the part itself
        static void DrawSwitches(float x, float y)
        {
            Switch(x, y, 90, ref handles, "Handles", "Rings, arrows and corners on the part itself");
            Switch(x + 92, y, 122, ref only, "Selected only", "Hides the other rings, and the other corners once you pick one. Click the ring to see all its corners again");
        }

        // one line of help
        static void Help(float y, string usual)
        {
            bool crosses = outline.Crosses(current.width, current.height);
            string help = keys.Active ? keys.Label(Grid, "m") + ".  " + PointKeys.Ways(small) : crosses ? "The outline crosses itself. Move a corner until it doesn't." : GUI.tooltip != "" ? GUI.tooltip : message != "" ? message : usual;
            Color old = GUI.contentColor;
            if (crosses) GUI.contentColor = new Color(1, .4f, .3f);
            GUI.Label(new Rect(Pad, y, window.width - 2 * Pad, window.height - y - 4), help);
            GUI.contentColor = old;
        }

        static void TakeReady(ReadyShape shape)
        {
            target.Take(shape);
            Show(target.StationCount - 1);
            message = shape.title + ". Change it as you like; Ctrl+Z brings the old shape back.";
        }

        // steps through the fuselages on the craft; false if it turned to another one
        static bool DrawChooser(float y)
        {
            int which = all.FindIndex(m => m == target || target.part.symmetryCounterparts.Contains(m.part));
            var chooser = new Rect(Pad, y, 196, 25);
            if (all.Count > 1)
            {
                int turn = 0;
                if (Button(Pad, y, 28, "<", "The fuselage before this one on the craft")) turn = -1;
                GUI.Label(new Rect(Pad + 34, y, 128, 25), which < 0 ? "Not attached yet" : "Fuselage " + (which + 1) + " of " + all.Count);
                if (Button(Pad + 166, y, 28, ">", "The next fuselage on the craft")) turn = 1;
                if (turn != 0) { Open(all[(Mathf.Max(which, 0) + turn + all.Count) % all.Count]); return false; }
            }
            if (Event.current.type == EventType.Repaint) Light(all.Count > 1 && chooser.Contains(Event.current.mousePosition) ? target.part : null);
            return true;
        }

        static void DrawLength(float x, float y, float width)
        {
            if (Number(x, y, width, "Length", "Length of the whole part", ref target.length, .1f, 15, .05f, .025f, "m")) target.Edited();
        }

        // which end or cut, adding and removing cuts, and how the skin runs through them
        static void DrawStations(float y, float add, float remove, float smoothX, float smoothY)
        {
            int count = target.StationCount;
            if (Button(Pad, y, 28, "<", "Go one towards the rear") && station > 0) Show(station - 1);
            GUI.Label(new Rect(Pad + 36, y, 74, 25), Name(station));
            if (Button(Pad + 110, y, 28, ">", "Go one towards the front") && station < count - 1) Show(station + 1);
            if (count - 2 < KerbachProceduralFuselage.MaxCuts && Button(add, y, 76, "Add cut", "A new cut halfway to the next one, shaped as the skin is there"))
                AddCut(station == count - 1 ? station - 1 : station);
            count = target.StationCount;
            if (station > 0 && station < count - 1 && Button(remove, y, 106, "Remove cut")) { target.RemoveCut(station); Show(station); }
            count = target.StationCount;
            if (count <= 2) return;
            bool smooth = GUI.Toggle(new Rect(smoothX, smoothY, 290, 25), target.smooth, new GUIContent("Smooth curve through the cuts", "A curve along the part instead of straight stretches"));
            if (smooth != target.smooth) { target.smooth = smooth; target.Edited(); }
        }

        static void AddCut(int after)
        {
            int added = target.AddCut(after);
            if (added > 0) Show(added);
        }

        // the place, size, lean and offset of the end or cut; returns where the next row goes
        static float DrawNumbers(float x, float y)
        {
            const float most = KerbachProceduralFuselage.MaxOffset;
            if (station > 0 && station < target.StationCount - 1)
            {
                float from = current.at * target.length;
                if (Number(x, y, RightWide, "Position", "Distance of this cut from the rear end", ref from, target.GetStation(station - 1).at * target.length + .05f, target.GetStation(station + 1).at * target.length - .05f, .05f, .025f, "m"))
                { current.at = from / target.length; Apply(); }
            }
            else
            {
                if (Button(x, y, 164, "Match attached part", "Takes the outline and size of the part attached to this end")) { string said = target.Match(station > 0); Show(station); message = said; }
                Switch(x + 172, y, RightWide - 172, ref autoMatch, "Match by itself", "A fuselage you attach takes the shape of the part there, if you haven't shaped that end yet");
            }
            y += Row;
            if (Number(x, y, RightWide, "Width", "All corners scale with it. A corner may be pulled beyond it, which leaves the others where they are", ref current.width, .1f, 10, .05f, .025f, "m")) Apply();
            y += Row;
            if (Number(x, y, RightWide, "Height", "All corners scale with it. A corner may be pulled beyond it, which leaves the others where they are", ref current.height, .1f, 10, .05f, .025f, "m")) Apply();
            y += Row;
            float rake = current.rake;
            if (Number(x, y, RightWide, "Rake", "Leans it: above 0 the top goes forward, below 0 it goes back", ref rake, -SectionSize.MaxRake, SectionSize.MaxRake, -SectionSize.MaxRake, 1, "\u00b0")) Lean(rake);
            y += Row;
            if (Number(x, y, RightWide, "Up", "Moves its middle up, or down below 0. Something attached to an end goes along", ref current.up, -5, 5, -most, .025f, "m")) Apply();
            y += Row;
            if (Number(x, y, RightWide, "Sideways", "Moves its middle to one side, or below 0 to the other", ref current.side, -5, 5, -most, .025f, "m")) Apply();
            return y + Row;
        }

        // the inside of the part: open or not, and what is in it
        static void DrawInside(float x, float y)
        {
            const float row = 26;
            bool hollow = HasBay || GUI.Toggle(new Rect(x, y, 82, 25), target.hollow, new GUIContent("Hollow", "Open inside, with a wall of the thickness on the right"));
            if (!HasBay && hollow != target.hollow) { target.hollow = hollow; target.Edited(); }
            if (hollow)
            {
                if (Number(x + 84, y, RightWide - 84, "Wall", "Thickness of the wall. It gets thinner by itself where there is no room for it", ref target.wall, .01f, .5f, .005f, .01f, "m")) target.Edited();
                y += row;
                for (int end = 0; end < 2; end++)
                {
                    if (end == 0 && HasBay && target.Bay.atEnd) continue;           // its doors are there
                    bool atFront = end == 1, open = target.IsOpen(atFront), joined = atFront ? target.frontJoined : target.rearJoined;
                    string name = atFront ? "Front" : "Rear";
                    bool cap = GUI.Toggle(new Rect(x + 160 * end, y, 155, 25), !open, new GUIContent(name + " end cap", joined ? "Came off because a part is attached here. Tick it to put it back" : "A plate that closes this end. It comes off by itself when a part is attached here"));
                    if (cap == open) target.OpenEnd(atFront, !cap);
                }
            }
            else y += row;
            if (HasBay) return;                             // no fuel in a bay
            y += row;
            bool tank = GUI.Toggle(new Rect(x, y, 100, 25), target.tank, new GUIContent("Fuel tank", hollow ? "The fuel goes into the wall" : "The fuel goes into the inside of the part"));
            if (tank != target.tank) { target.tank = tank; target.Edited(); }
            float litres = target.TankVolume * 1000;
            GUI.Label(new Rect(x + 104, y, 100, 25), new GUIContent(litres.ToString("#,0", Plain) + " L", "What a tank in here holds, all fuels together"));
            if (!tank) return;
            if (Button(x + 206, y, RightWide - 206, "Fill for engines", "Fills it with what the craft's engines burn, in the right proportion")) { message = target.FillForEngines(); typing.Clear(); }
            foreach (Fuel fuel in Fuel.All)
            {
                y += row;
                float share = target.Share(fuel.name) * 100;
                if (Number(x, y, RightWide - 92, fuel.title, fuel.hint, ref share, 0, 100, 0, 1, "%")) target.SetShare(fuel.name, share / 100);
                GUI.Label(new Rect(x + RightWide - 84, y, 90, 25), (litres * target.Share(fuel.name)).ToString("#,0", Plain) + " L");
            }
        }

        static readonly string[] Kinds = { "Two doors", "One door, hinged right", "One door, hinged left", "Ramp, hinged in front", "Ramp, hinged behind", "Folding outwards", "Folding inwards" };

        // folding doors go all the way round, plain ones just past hanging straight down
        static void Choose(KerbachBayDoors bay, int kind)
        {
            if (Bay.IsFolding(kind) != Bay.IsFolding(bay.kind)) bay.opens = Bay.IsFolding(kind) ? 170 : 95;
            bay.kind = kind;
        }

        static readonly string[] EndKinds = { "Ramp", "Two side doors", "Ramp and upper door", "One door, hinged right", "One door, hinged left", "One door, hinged on top" };

        // the doors of the rear end
        static void DrawEndDoors(float x, float y)
        {
            const float row = 26;
            KerbachBayDoors bay = target.Bay;
            int kind = Mathf.Clamp(bay.kind, 0, EndKinds.Length - 1);
            if (Button(x, y, 26, "<", "Another kind of door")) { bay.kind = (kind + EndKinds.Length - 1) % EndKinds.Length; target.Edited(); }
            GUI.Label(new Rect(x + 32, y, 176, 25), EndKinds[kind]);
            if (Button(x + 210, y, 26, ">", "Another kind of door")) { bay.kind = (kind + 1) % EndKinds.Length; target.Edited(); }
            y += row;
            float high = bay.width * 100, split = bay.split * 100;
            if (Number(x, y, RightWide, "Opens", "How much of the end's height the doors take, from the bottom. Above them stays a plate, for a tail to sit on", ref high, 20, 100, 20, 5, "%")) { bay.width = high / 100; target.Edited(); }
            y += row;
            if (kind == EndKind.RampAndTop)
            {
                if (Number(x, y, RightWide, "Ramp", "How much of that height is the ramp. The rest is the door above it", ref split, 20, 80, 20, 5, "%")) { bay.split = split / 100; target.Edited(); }
                y += row;
            }
            bool ramp = kind == EndKind.Ramp || kind == EndKind.RampAndTop;
            if (Number(x, y, RightWide, ramp ? "Ramp to" : "Opens to", ramp ? "How far the ramp swings. On an upright end 90 makes it level, and more brings its tip down to the ground" : "How far the doors swing", ref bay.opens, 20, 170, 5, 5, "\u00b0")) target.Edited();
            y += row;
            if (kind == EndKind.RampAndTop)
            {
                if (Number(x, y, RightWide, "Upper to", "How far the door above the ramp swings up", ref bay.opensTop, 20, 170, 5, 5, "\u00b0")) target.Edited();
                y += row;
            }
            float seconds = bay.seconds;
            if (Number(x, y, RightWide - 96, "Takes", "Time to open or close", ref seconds, .5f, 20, .2f, .1f, "s")) { bay.SetSeconds(seconds); target.Edited(); }
            if (Button(x + RightWide - 90, y, 90, bay.IsMoving ? "Moving" : bay.IsOpen ? "Close" : "Open", "Opens or closes the doors here in the hangar")) bay.Toggle();
        }

        // the opening of a cargo or bomb bay, and its doors
        static void DrawBay(float x, float y)
        {
            const float row = 26;
            KerbachBayDoors bay = target.Bay;
            if (bay.atEnd) { DrawEndDoors(x, y); return; }
            float around = Mathf.Max(.1f, target.Around), length = target.length;
            if (GUI.Toggle(new Rect(x, y, 60, 25), Mathf.Abs(bay.place) < .001f, new GUIContent("Belly", "Opens downwards"), GUI.skin.button) && Mathf.Abs(bay.place) >= .001f) { bay.place = 0; target.Edited(); }
            if (GUI.Toggle(new Rect(x + 62, y, 46, 25), Mathf.Abs(bay.place - .5f) < .001f, new GUIContent("Top", "Opens upwards"), GUI.skin.button) && Mathf.Abs(bay.place - .5f) >= .001f) { bay.place = .5f; target.Edited(); }
            float turned = bay.place * 360;
            if (Number(x + 112, y, RightWide - 112, "Turned", "Where the opening is: 0 on the belly, 90 on one side, 180 on top, 270 on the other side", ref turned, 0, 355, 0, 5, "\u00b0")) { bay.place = Mathf.Repeat(turned / 360, 1); target.Edited(); }
            y += row;
            float wide = bay.width * around, rear = bay.rear * length, front = bay.front * length;
            if (Number(x, y, RightWide, "Opening", "Width of the opening, measured along the skin", ref wide, .1f, around * Bay.Widest(bay.kind), .1f, .025f, "m")) { bay.width = Mathf.Clamp(wide / around, .01f, Bay.Widest(bay.kind)); target.Edited(); }
            y += row;
            if (Number(x, y, RightWide, "Behind", "How much of the length stays closed behind the doors", ref rear, .03f, Mathf.Max(.05f, length - front - .1f), .03f, .025f, "m")) { bay.rear = Mathf.Clamp(rear / length, 0, .9f); target.Edited(); }
            y += row;
            if (Number(x, y, RightWide, "In front", "How much of the length stays closed in front of the doors", ref front, .03f, Mathf.Max(.05f, length - rear - .1f), .03f, .025f, "m")) { bay.front = Mathf.Clamp(front / length, 0, .9f); target.Edited(); }
            y += row;
            int kind = Mathf.Clamp(bay.kind, 0, Kinds.Length - 1);
            if (Button(x, y, 26, "<", "Another kind of door")) { Choose(bay, (kind + Kinds.Length - 1) % Kinds.Length); target.Edited(); }
            GUI.Label(new Rect(x + 32, y, 150, 25), Kinds[kind]);
            if (Button(x + 184, y, 26, ">", "Another kind of door")) { Choose(bay, (kind + 1) % Kinds.Length); target.Edited(); }
            if (!Bay.IsRamp(kind))
            {
                if (Button(x + 218, y, 26, "-", "Fewer doors one behind the other") && bay.rows > 1) { bay.rows--; target.Edited(); }
                GUI.Label(new Rect(x + 250, y, 54, 25), new GUIContent(bay.rows + " in line", "Several short doors one behind the other follow a curved part better than one long one"));
                if (Button(x + RightWide - 26, y, 26, "+", "More doors one behind the other") && bay.rows < 6) { bay.rows++; target.Edited(); }
            }
            y += row;
            if (Number(x, y, RightWide, "Opens to", kind == Bay.FoldOut ? "How far the folded doors swing up beside the part. They stop before they touch it" : kind == Bay.FoldIn ? "How far the folded doors swing up inside. They stop before they touch the wall, and need room between it and the bombs" : "How far the doors swing", ref bay.opens, 20, 170, 5, 5, "\u00b0")) target.Edited();
            y += row;
            float seconds = bay.seconds;
            if (Number(x, y, RightWide - 96, "Takes", "Time to open or close. BDArmory lets go of a bomb 2 seconds after it opens the bay, so keep a bomb bay under that", ref seconds, .5f, 10, .2f, .1f, "s")) { bay.SetSeconds(seconds); target.Edited(); }
            if (Button(x + RightWide - 90, y, 90, bay.IsMoving ? "Moving" : bay.IsOpen ? "Close" : "Open", "Opens or closes the doors here in the hangar")) bay.Toggle();
        }

        static void Copy(int from)
        {
            Station other = target.GetStation(from);
            current.width = other.width; current.height = other.height; current.outline = other.outline;
            selected = -1; message = ""; typing.Clear(); Apply();
        }

        static void Take(string text) { outline = Outline.Parse(text); selected = -1; message = ""; Apply(); }

        // the ready-made outlines as little pictures, four in a row
        static void DrawPresets(float top)
        {
            const float w = 78, h = 48;
            for (int i = 0; i < Presets.GetLength(0); i++)
            {
                var place = new Rect(Right + i % 4 * (w + 5), top + i / 4 * (h + 5), w, h);
                if (GUI.Button(place, new GUIContent("", Presets[i, 0]), WindowStyle.Picture)) Take(Presets[i, 1]);
                if (Event.current.type == EventType.Repaint) Trace(Outline.Parse(Presets[i, 1]), new Vector2(1, 1), place.center, h - 14, Color.white, 1.5f);
            }
        }

        static void DrawSaved(float top)
        {
            saveName = GUI.TextField(new Rect(Right, top, RightWide - 76, 25), saveName, 30);
            if (Button(Right + RightWide - 70, top, 70, "Save", "Saves this outline under the name on the left") && saveName.Trim().Length > 0)
            {
                saved.RemoveAll(p => p.Key == saveName.Trim());
                saved.Add(new KeyValuePair<string, string>(saveName.Trim(), outline.ToString()));
                Save();
            }
            var place = new Rect(Right, top + 31, RightWide, 122);
            if (saved.Count == 0) { GUI.Label(place, "Shapes you save here can be used on every part and craft."); return; }
            scroll = GUI.BeginScrollView(place, scroll, new Rect(0, 0, RightWide - 22, saved.Count * Row));
            int remove = -1;
            for (int i = 0; i < saved.Count; i++)
            {
                if (Button(0, i * Row, RightWide - 58, saved[i].Key)) Take(saved[i].Value);
                if (Button(RightWide - 52, i * Row, 28, "X", "Deletes this saved shape")) remove = i;
            }
            GUI.EndScrollView();
            if (remove >= 0) { saved.RemoveAt(remove); Save(); }
        }

        // the part from the side, front to the right. Click an end or a cut to pick it; drag a cut along; drag the square at its top or belly to lean it
        static void DrawSide(Rect canvas)
        {
            List<Vector2[]> side = target.Side;
            if (side.Count == 0) return;
            int count = target.StationCount;
            if (!dragging || sideScale <= 0)
            {
                float far = target.length / 2, high = .05f;
                foreach (Vector2[] ring in side)
                    foreach (Vector2 p in ring) { far = Mathf.Max(far, Mathf.Abs(p.x)); high = Mathf.Max(high, Mathf.Abs(p.y)); }
                for (int i = 0; i < count; i++) { Station s = target.GetStation(i); high = Mathf.Max(high, Mathf.Abs(s.up) + s.Tall); }
                sideScale = Mathf.Min((canvas.width - 120) / 2 / far, (canvas.height - 26) / 2 / high);
            }
            Vector2 middle = canvas.center;
            float scale = sideScale;
            // the line of an end or cut: its top (-1) or its belly (1)
            System.Func<Station, int, Vector2> tip = (s, which) => middle + new Vector2((s.at - .5f) * target.length - which * Mathf.Tan(s.rake * Mathf.Deg2Rad) * s.Reach(which), which * s.Reach(which) - s.up) * scale;

            GUI.Box(canvas, new GUIContent("", "Click an end or a cut to pick it. Drag it up or down, a cut also along the part, or a yellow square to lean it."));
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition) || e.button != 0) break;
                    sideGrip = 0;
                    bool grabbed = false;
                    foreach (int which in new[] { -1, 1 })
                        if ((tip(current, which) - e.mousePosition).magnitude <= Grip) { sideGrip = which; grabbed = true; }
                    if (!grabbed)
                    {
                        int nearest = -1; float near = 12;
                        for (int i = 0; i < count; i++)
                        {
                            Station s = target.GetStation(i);
                            float d = Distance(e.mousePosition, tip(s, -1), tip(s, 1));
                            if (d < near) { near = d; nearest = i; }
                        }
                        if (nearest >= 0) { if (nearest != station) Show(nearest); grabbed = true; }
                    }
                    if (grabbed) { dragging = true; dragFrom = e.mousePosition; dragWay = 0; dragUp = current.up; GUIUtility.hotControl = control; }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (!dragging || GUIUtility.hotControl != control) break;
                    if (sideGrip != 0)
                    {
                        float forward = e.mousePosition.x - middle.x - (current.at - .5f) * target.length * scale;
                        float lean = Mathf.Clamp(Mathf.Round(Mathf.Atan2(-sideGrip * forward, current.Reach(sideGrip) * scale) * Mathf.Rad2Deg), -SectionSize.MaxRake, SectionSize.MaxRake);
                        if (lean != current.rake) { typing.Remove("Rake"); Lean(lean); }
                    }
                    else if (dragWay == 0)                      // decides by the first few pixels whether it goes up and down or along
                    {
                        Vector2 moved = e.mousePosition - dragFrom;
                        if (moved.magnitude > 5) dragWay = Mathf.Abs(moved.y) > Mathf.Abs(moved.x) ? 1 : 2;
                    }
                    else if (dragWay == 1)
                    {
                        float up = Mathf.Clamp(Mathf.Round((dragUp - (e.mousePosition.y - dragFrom.y) / scale) * 40) / 40, -KerbachProceduralFuselage.MaxOffset, KerbachProceduralFuselage.MaxOffset);
                        if (Mathf.Abs(up - current.up) > 1e-4f) { typing.Remove("Up"); current.up = up; Apply(); }
                    }
                    else if (station > 0 && station < count - 1)
                    {
                        float from = Mathf.Round(((e.mousePosition.x - middle.x) / scale + target.length / 2) * 40) / 40;
                        from = Mathf.Clamp(from, target.GetStation(station - 1).at * target.length + .05f, target.GetStation(station + 1).at * target.length - .05f);
                        if (Mathf.Abs(from / target.length - current.at) > 1e-5f) { typing.Remove("Position"); current.at = from / target.length; Apply(); }
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = false;
                    e.Use();
                    break;
                case EventType.Repaint:
                    for (int i = 0; i < side.Count - 1; i++)
                        foreach (int k in new[] { 0, 1 }) Line(middle + side[i][k] * scale, middle + side[i + 1][k] * scale, new Color(1, 1, 1, .8f), 1.5f);
                    for (int i = 0; i < count; i++)
                    {
                        Station s = target.GetStation(i);
                        if (i != station) Line(tip(s, -1), tip(s, 1), new Color(.45f, .7f, 1, .8f), 1.5f);
                    }
                    var yellow = new Color(1, .8f, .2f);
                    Line(tip(current, -1), tip(current, 1), yellow, 2.5f);
                    foreach (int which in new[] { -1, 1 })
                    {
                        Vector2 at = tip(current, which);
                        Color old = GUI.color;
                        GUI.color = yellow;
                        GUI.DrawTexture(new Rect(at.x - 4, at.y - 4, 8, 8), White);
                        GUI.color = old;
                    }
                    foreach (Spot spot in target.Spots) Square(middle + new Vector2(spot.middle.y, spot.middle.z) * scale, 4, spot.fits ? SpotColor : new Color(1, .4f, .3f));
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 52, 50, 24), "Rear");
                    GUI.Label(new Rect(canvas.xMax - 48, canvas.y + 52, 46, 24), "Front");
                    break;
            }
        }

        static void DrawCanvas(Rect canvas)
        {
            GUI.Box(canvas, GUIContent.none);
            Station neighbour = target.GetStation(station == 0 ? 1 : station - 1);
            Vector2 size = new Vector2(current.width, current.height), other = new Vector2(neighbour.width, neighbour.height);
            Vector2 apart = neighbour.Offset - current.Offset;
            // pixels per metre: this outline in the middle, and the neighbour where it stands from here, up to twice as far out as this one reaches
            // with room round it to pull corners outwards
            Vector2 real = 2 * new Vector2(current.Wide, current.Tall), beside = 2 * new Vector2(neighbour.Wide, neighbour.Tall);
            float wide = Mathf.Max(real.x, Mathf.Min(beside.x + 2 * Mathf.Abs(apart.x), 2 * real.x), beside.x), tall = Mathf.Max(real.y, Mathf.Min(beside.y + 2 * Mathf.Abs(apart.y), 2 * real.y), beside.y);
            if (!dragging && !boxing && !keys.Active || canvasScale <= 0) canvasScale = Mathf.Min((canvas.width - 80) / wide, (canvas.height - 80) / tall);
            float scale = canvasScale;
            Vector2 middle = canvas.center;
            System.Func<Vector2, Vector2> toScreen = p => middle + new Vector2(p.x * size.x / 2, p.y * size.y / 2) * scale;
            System.Func<Vector2, Vector2> toOutline = p => new Vector2((p.x - middle.x) / scale / (size.x / 2), (p.y - middle.y) / scale / (size.y / 2));

            Event e = Event.current;
            if (e.type == EventType.Layout) pointer = (e.mousePosition - middle) / scale;
            System.Action<Vector2, Vector2, Color, float> line = (a, b, color, width) => { if (PointKeys.Clip(canvas, ref a, ref b)) Line(a, b, color, width); };
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    GUIUtility.keyboardControl = 0;             // no number is being typed any more: the keys work
                    int hit = -1;
                    for (int i = 0; i < outline.points.Count; i++)
                        if ((toScreen(outline.points[i]) - e.mousePosition).magnitude <= Grip && (hit < 0 || (toScreen(outline.points[i]) - e.mousePosition).magnitude < (toScreen(outline.points[hit]) - e.mousePosition).magnitude)) hit = i;
                    if (e.button == 1)
                    {
                        if (hit > 0 && hit < outline.points.Count - 1 && outline.points.Count > 3)
                        {
                            outline.points.RemoveAt(hit); outline.rounding.RemoveAt(hit); selected = -1; Apply();
                        }
                    }
                    else if (e.button == 0)
                    {
                        if (PointKeys.Ctrl && hit >= 0) { Toggle(hit); e.Use(); break; }
                        if (hit < 0 && !PointKeys.Ctrl && outline.points.Count < Outline.MaxPoints) hit = Insert(e.mousePosition, toScreen, toOutline, size);
                        if (hit >= 0 && picked.Contains(hit)) chosen = hit; else if (hit >= 0 || !PointKeys.Ctrl) selected = hit;
                        message = ""; GUIUtility.hotControl = control; boxFrom = e.mousePosition; held = current.Clone();
                        if (hit >= 0) dragging = true; else boxing = true;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    e.Use();
                    if (!dragging || (e.mousePosition - boxFrom).magnitude < 3 && current.outline.ToString() == held.outline.ToString()) break;       // a click that shook a little
                    Vector2 p = toOutline(e.mousePosition);
                    if (snap && !PointKeys.Fine) p = new Vector2(Mathf.Round(p.x * 20) / 20, Mathf.Round(p.y * 20) / 20);
                    // the one under the pointer goes there, the other picked ones as far
                    Vector2 by = new Vector2(p.x * size.x / 2, p.y * size.y / 2) - held.Corner(chosen);
                    Put(q => q + by);
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    if (boxing)
                    {
                        Rect box = PointKeys.Box(boxFrom, e.mousePosition);
                        if (box.width + box.height > 6)
                            for (int i = 0; i < outline.points.Count; i++) if (box.Contains(toScreen(outline.points[i]))) { picked.Add(i); chosen = i; }
                    }
                    else if (dragging && picked.Count > 1 && (e.mousePosition - boxFrom).magnitude < 3) selected = chosen;      // a plain click: only this one
                    GUIUtility.hotControl = 0; dragging = boxing = false;
                    e.Use();
                    break;
                case EventType.Repaint:
                    for (int i = -10; i <= 10; i += 5)              // a grid at every half of the half width and height
                    {
                        var faint = new Color(1, 1, 1, i == 0 ? .25f : i % 10 == 0 ? .2f : .08f);           // the outermost show the width and height
                        line(toScreen(new Vector2(i / 10f, -1)), toScreen(new Vector2(i / 10f, 1)), faint, 1);
                        line(toScreen(new Vector2(-1, i / 10f)), toScreen(new Vector2(1, i / 10f)), faint, 1);
                    }
                    Trace(neighbour.outline, other, middle + apart * scale, scale, new Color(.45f, .7f, 1, .45f), 1.5f, canvas);
                    for (int i = 0; i < outline.points.Count - 1; i++)
                        line(toScreen(outline.points[i]), toScreen(outline.points[i + 1]), new Color(1, .8f, .2f, .35f), 1);
                    Trace(outline, size, middle, scale, Color.white, 2, canvas);
                    for (int i = 0; i < outline.points.Count; i++)
                    {
                        Vector2 at = toScreen(outline.points[i]);
                        if (!canvas.Contains(at)) continue;
                        Color old = GUI.color;
                        GUI.color = picked.Contains(i) ? new Color(1, .8f, .2f) : Color.white;
                        GUI.DrawTexture(new Rect(at.x - 4, at.y - 4, 8, 8), White);
                        GUI.color = old;
                    }
                    if (boxing) DrawBox(canvas, boxFrom, e.mousePosition);
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 60, 22), "Top");
                    // how large it really is, with the corners beyond the width and height
                    float low = float.MaxValue, high = float.MinValue, out1 = 0;
                    for (int i = 0; i < outline.points.Count; i++) { Vector2 q = current.Corner(i); low = Mathf.Min(low, q.y); high = Mathf.Max(high, q.y); out1 = Mathf.Max(out1, q.x); }
                    GUI.Label(new Rect(canvas.xMax - 118, canvas.y + 3, 115, 22), (2 * out1).ToString("0.##", Plain) + " x " + (high - low).ToString("0.##", Plain) + " m");
                    GUI.Label(new Rect(canvas.x + 6, canvas.yMax - 25, 60, 22), "Belly");
                    GUI.Label(new Rect(canvas.xMax - 118, canvas.yMax - 25, 115, 22), "Blue: " + Name(station == 0 ? 1 : station - 1));
                    break;
            }
        }

        // a new corner where the line was clicked: on the edge between two corners that passes closest
        static int Insert(Vector2 mouse, System.Func<Vector2, Vector2> toScreen, System.Func<Vector2, Vector2> toOutline, Vector2 size)
        {
            var line = new List<Vector2>();
            outline.Trace(size.x, size.y, line, new List<bool>(), new List<float>());
            float nearLine = float.MaxValue;
            for (int i = 0; i < line.Count - 1; i++)
                nearLine = Mathf.Min(nearLine, Distance(mouse, toScreen(new Vector2(line[i].x / (size.x / 2), line[i].y / (size.y / 2))), toScreen(new Vector2(line[i + 1].x / (size.x / 2), line[i + 1].y / (size.y / 2)))));
            int edge = -1; float nearEdge = float.MaxValue;
            for (int i = 0; i < outline.points.Count - 1; i++)
            {
                float d = Distance(mouse, toScreen(outline.points[i]), toScreen(outline.points[i + 1]));
                if (d < nearEdge) { nearEdge = d; edge = i; }
            }
            if (Mathf.Min(nearLine, nearEdge) > Grip || edge < 0) return -1;
            Vector2 p = toOutline(mouse);
            outline.points.Insert(edge + 1, new Vector2(Mathf.Max(p.x, .01f), p.y));
            outline.rounding.Insert(edge + 1, 0);
            Apply();
            return edge + 1;
        }

        internal static float Distance(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 1e-9f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        static void Trace(Outline o, Vector2 size, Vector2 middle, float scale, Color color, float width, Rect? within = null)
        {
            var line = new List<Vector2>();
            o.Trace(size.x, size.y, line, new List<bool>(), new List<float>());
            for (int i = 0; i < line.Count - 1; i++)
                foreach (int hand in new[] { 1, -1 })
                {
                    Vector2 a = middle + new Vector2(hand * line[i].x, line[i].y) * scale, b = middle + new Vector2(hand * line[i + 1].x, line[i + 1].y) * scale;
                    if (within == null || PointKeys.Clip(within.Value, ref a, ref b)) Line(a, b, color, width);
                }
        }

        // the box that picks what is in it
        internal static void DrawBox(Rect canvas, Vector2 from, Vector2 to)
        {
            Rect r = PointKeys.Box(from, to);
            var corners = new[] { new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax) };
            for (int i = 0; i < 4; i++) { Vector2 a = corners[i], b = corners[(i + 1) % 4]; if (PointKeys.Clip(canvas, ref a, ref b)) Line(a, b, new Color(1, .8f, .2f, .8f), 1); }
        }

        internal static Texture2D White
        {
            get
            {
                if (white == null) { white = new Texture2D(1, 1); white.SetPixel(0, 0, Color.white); white.Apply(); }
                return white;
            }
        }

        internal static void Line(Vector2 a, Vector2 b, Color color, float width)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.Line(a, b, width, White);
            GUI.color = old;
        }
    }
}
