// The Shape window of the procedural wing. From top to bottom: the wing from above, where every rib has a node on the leading and the trailing edge; from
// the front, with a node for its height and one for its thickness; and the picked rib's airfoil, drawn through nodes too. Beside it the same in numbers,
// and airfoils to start from: ready-made ones, any NACA number, coordinate files, the player's own, and those of real aircraft. The handles on the part
// itself are in WingHandles.cs. Ctrl+click or a box round them picks several nodes, which then move together; keys: PointKeys.cs. The drawing helpers are the fuselage window's (ProfileEditor.cs).
using System.Collections.Generic;
using System.IO;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    class WingTool : ShapeTool
    {
        public override bool IsOpen { get { return WingEditor.IsOpen; } }
        public override bool Takes(Part part) { return part.Modules.GetModule<KerbachProceduralWing>() != null; }
        public override void Open(Part part) { if (part == null) WingEditor.OpenAny(); else WingEditor.Open(part.Modules.GetModule<KerbachProceduralWing>()); }
        public override void Close() { WingEditor.Close(); }
        public override void Draw() { WingEditor.Draw(); }
    }

    public static partial class WingEditor
    {
        const string Lock = "KerbachWingEditor";
        const float Wide = 760, High = 726, Pad = 12, Row = 28, Right = 400, RightWide = Wide - Right - Pad, SmallHigh = 450, FuelHigh = 132, FoilWide = 376;

        static readonly string[] Naca = { "0012", "0009", "2412", "2415", "4412", "23012", "23015", "6409" };
        static readonly string[,] Drawn =
        {
            // the published points of the Clark Y, turned onto its chord line; the others are drawn by eye after types of their time
            { "Clark Y", "0,0 0.0125,0.01994 0.05,0.04575 0.1,0.0645 0.2,0.0856 0.3,0.0925 0.4,0.093 0.6,0.0775 0.8,0.0452 1,0:0,0 0.0125,-0.01526 0.05,-0.02395 0.1,-0.0273 0.2,-0.0277 0.3,-0.0245 0.6,-0.014 1,0" },
            { "Thin, arched (1916)", "0,0 0.02,0.022 0.08,0.046 0.2,0.066 0.36,0.072 0.6,0.058 0.8,0.035 1,0:0,0 0.02,-0.006 0.08,0.004 0.2,0.018 0.4,0.027 0.7,0.019 1,0" },
            { "Thick, arched (1917)", "0,0 0.015,0.035 0.06,0.074 0.17,0.112 0.32,0.12 0.55,0.095 0.8,0.048 1,0:0,0 0.015,-0.015 0.06,-0.016 0.2,-0.008 0.5,0.002 0.8,0.002 1,0" },
            { "Flat plate", "0,0 0.015,0.012,1 0.94,0.012,1 1,0,1:0,0 0.015,-0.012,1 0.94,-0.012,1 1,0,1" },
        };
        // root and tip, from David Lednicer's list "The Incomplete Guide to Airfoil Usage"
        static readonly string[,] Aircraft =
        {
            { "Spitfire", "2213", "2209.4" }, { "P-40", "2215", "2209" }, { "F4F Wildcat", "23015", "23009" }, { "Fw 190", "23015.3", "23009" },
            { "La-5FN", "23016", "23010" }, { "Typhoon", "2219", "2213" }, { "CR.42 (lower)", "2316", "2310" }, { "B-17", "0018", "0010" },
        };
        static readonly string[] Outlines = { "Straight", "Tapered", "Swept", "Delta", "Elliptical" };

        static KerbachProceduralWing target;
        static uint craftId;
        static bool open, small, handles = true, onlyPicked, fuelShown;      // fuelShown: in the small window
        static int station;                                     // the picked rib: 0 = root
        static WingStation current;                             // a copy of it, changed here and handed back
        const int Id = 0x4B455749;
        static Rect window = new Rect(120, 100, Wide, High);
        static Vector2 put;                                 // where PartsList.Beside left it
        static string message = "", number = "", saveName = "";
        static int shelf;                                       // 0 ready-made, 1 aircraft, 2 files, 3 the player's own, 4 outlines from above, 5 fuel
        static Vector2 scroll;
        static List<Airfoil> saved, files;
        static List<Airfoil> ready;
        static List<KerbachProceduralWing> all = new List<KerbachProceduralWing>();
        static float listed = -1;
        static Part lit;

        // what is dragged in the window
        enum Drag { None, Front, Rear, Up, Thick, Foil }
        static Drag dragging;
        static float planScale, frontScale;                     // pixels per metre, held still while something is dragged
        static Vector2 planFrom, frontFrom;                     // where the root's middle is on the screen
        static Vector2 grabbed;                                 // from the pointer to the node when it was taken
        static float foilScale = 340;                           // pixels the chord is long in the airfoil's picture

        // the picked nodes, all of one picture. In Plan and Foil a number is 2 x the rib's or node's, + 1 for the trailing edge or the lower side; in
        // Front it is the rib's. The rib shown in the numbers is station, the node with the Corner switch is node
        enum Area { None, Plan, Front, Foil }
        static Area area;
        static readonly HashSet<int> picked = new HashSet<int>();
        static readonly PointKeys keys = new PointKeys();
        static bool keysOnPart;                                 // the pointer moves them on the wing, not in the window
        static List<WingStation> held; static float heldSpan, heldShift;       // the wing as it was when a drag or a move by key began, and how far back the root's middle has moved since
        static Airfoil heldFoil;
        static Vector2 planPointer, frontPointer, foilPointer;  // where the pointer is in each picture, in its own measure
        static Vector2 pressedAt; static Area boxing;           // where the button went down; the picture in which a box is drawn
        static Airfoil.Side side; static bool upper; static int node = -1;       // the picked node of the airfoil

        static string Folder { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData"); } }
        static string SavedFile { get { return Path.Combine(Folder, "airfoils.cfg"); } }
        static string FileFolder { get { return Path.Combine(Folder, "airfoils"); } }

        public static bool IsOpen { get { return open; } }
        /// <summary>Nodes follow the pointer without a mouse button held: not yet a finished step.</summary>
        public static bool IsMoving { get { return keys.Active; } }

        public static void Open(KerbachProceduralWing module)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            Load();
            if (module == null || module == target) return;
            target = module; craftId = module.part.craftID; dragging = Drag.None; boxing = Area.None; keys.Forget();
            Show(station);
        }

        public static void OpenAny()
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            Load();
            ProfileEditor.typing.Clear();
            if (target == null) { Find(); if (target == null && all.Count > 0) Open(all[0]); }
        }

        public static void Close()
        {
            if (keys.Active && target != null) TakeBack();
            open = false; dragging = Drag.None; boxing = Area.None; keys.Forget();
            if (ReadyWindow.IsOpen(true)) ReadyWindow.Close();
            LetGo();
            Light(null);
            InputLockManager.RemoveControlLock(Lock);
        }

        public static void Lost(KerbachProceduralWing module)
        {
            if (lit == module.part) lit = null;
            if (target == module) { target = null; dragging = Drag.None; boxing = Area.None; keys.Forget(); LetGo(); }
            listed = -1;
        }

        static void Load()
        {
            if (saved != null) return;
            saved = new List<Airfoil>();
            ready = new List<Airfoil>();
            foreach (string name in Naca) ready.Add(Airfoil.Naca(name));
            for (int i = 0; i < Drawn.GetLength(0); i++) ready.Add(Airfoil.Parse(Drawn[i, 0].Replace(",", "") + ":" + Drawn[i, 1]));
            ReadFiles();
            ConfigNode file = File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null;
            if (file == null) return;
            handles = file.GetValue("handles") != "False"; small = file.GetValue("small") == "True"; onlyPicked = file.GetValue("onlyPicked") == "True";
            foreach (string text in file.GetValues("airfoil")) { Airfoil foil = Airfoil.Parse(text); if (foil != null) saved.Add(foil); }
        }

        static void Save()
        {
            var file = new ConfigNode();
            file.AddValue("handles", handles); file.AddValue("small", small); file.AddValue("onlyPicked", onlyPicked);
            foreach (Airfoil foil in saved) file.AddValue("airfoil", foil.ToString());
            Directory.CreateDirectory(Folder);
            file.Save(SavedFile);
        }

        static void ReadFiles()
        {
            files = new List<Airfoil>();
            if (!Directory.Exists(FileFolder)) return;
            string[] names = Directory.GetFiles(FileFolder, "*.dat");
            System.Array.Sort(names);
            foreach (string name in names)
            {
                Airfoil foil = null;
                try { if (new FileInfo(name).Length < 500000) foil = Airfoil.FromFile(File.ReadAllText(name), Path.GetFileNameWithoutExtension(name)); }
                catch (IOException) { }
                if (foil != null) files.Add(foil); else Debug.LogWarning("[KerbachShapes] " + name + " could not be read as an airfoil");
            }
        }

        static void Find()
        {
            listed = Time.realtimeSinceStartup;
            all.Clear();
            if (EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                var module = part.Modules.GetModule<KerbachProceduralWing>();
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

        /// <summary>The part whose shape the open window shows, or null.</summary>
        internal static KerbachProceduralWing Target { get { return open ? target : null; } }

        public static void Draw()
        {
            if (!open) return;
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup - listed > .5f && dragging == Drag.None && !Pulling) Find();
            GUI.skin = WindowStyle.Skin;
            window.width = target != null && small ? RightWide + 2 * Pad : Wide; window.height = target == null ? 104 : small ? SmallHigh + (fuelShown ? FuelHigh : 0) : High;
            Resize.Keep(Id, ref window);
            bool overWindow = Resize.Over(Id, window), busy = dragging != Drag.None || boxing != Area.None;
            DrawHandles(overWindow || busy || keys.Swallows || ReadyWindow.Over);
            if (Event.current.type == EventType.Layout) Keys(overWindow);
            window = GUI.Window(Id, window, Window, "");
            ReadyShape ready = ReadyWindow.Draw(true);
            if (ready != null && target != null && target.IsShown && !keys.Active) TakeReady(ready);
            // while the pointer is over the window or a handle, clicks must not reach the craft behind it. Undo still works, except while typing
            if (overWindow || busy || keys.Busy || HandleBusy) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 && overWindow ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
            if (!overWindow && Event.current.type == EventType.Repaint) Light(null);
        }

        static void Show(int index, bool keep = false)          // keep: the picked nodes stay picked
        {
            station = Mathf.Clamp(index, 0, target.StationCount - 1);
            if (!keep || area == Area.Foil) { area = Area.None; picked.Clear(); }
            current = target.GetStation(station); node = -1; message = ""; ProfileEditor.typing.Clear();
        }

        // hands the changed rib back, and takes over what the part made of it
        static void Apply()
        {
            Airfoil foil = current.foil;
            target.SetStation(station, current);
            current = target.GetStation(station);
            current.foil = foil;                                // the same object: the picked node belongs to it
        }

        // ---- the picked nodes

        static bool Has(Area where, int code) { return area == where && picked.Contains(code); }

        // the button went down on a node. With Ctrl: one more, or one fewer, and true. Without: this one, or all the picked ones if it is one of them
        static bool Pick(Area where, int code)
        {
            if (area != where) { picked.Clear(); area = where; }
            if (where != Area.Foil) node = -1;
            if (PointKeys.Ctrl) { if (!picked.Remove(code)) picked.Add(code); }
            else if (!picked.Contains(code)) { picked.Clear(); picked.Add(code); }
            return PointKeys.Ctrl;
        }

        // the button came up: a plain click on one of several leaves only that one. Or it ends a box
        static void Released(Area where, int code, Vector2 mouse) { if (picked.Count > 1 && area == where && (mouse - pressedAt).magnitude < 3) { picked.Clear(); picked.Add(code); } }

        static void PickBox(Area where, Vector2 mouse, int codes, System.Func<int, Vector2> spot)
        {
            Rect box = PointKeys.Box(pressedAt, mouse);
            if (area != where || !PointKeys.Ctrl) picked.Clear();
            area = where;
            if (where != Area.Foil) node = -1;
            for (int i = 0; i < codes; i++) if (Exists(i) && box.Contains(spot(i))) picked.Add(i);
            if (where == Area.Foil) TakeNode(picked.Count > 0 ? Picked()[0] : -1);
        }

        static List<int> Picked() { var all = new List<int>(picked); all.Sort(); return all; }

        static int Codes { get { return area == Area.Foil ? 2 * Mathf.Max(current.foil.top.nodes.Count, current.foil.bottom.nodes.Count) : area == Area.Front ? target.StationCount : 2 * target.StationCount; } }
        static bool Exists(int code) { return area != Area.Foil || code / 2 < (code % 2 == 0 ? current.foil.top : current.foil.bottom).nodes.Count; }

        // the airfoil's node with the Corner switch
        static void TakeNode(int code)
        {
            node = code < 0 ? -1 : code / 2; upper = code % 2 == 0;
            side = upper ? current.foil.top : current.foil.bottom;
        }

        static void Hold()
        {
            held = Ribs(); heldSpan = target.span; heldShift = 0;
            heldFoil = current.foil.Clone();
        }

        // where a node was when it began: metres out and forward, metres out and up, or shares of the chord back and up
        static Vector2 Was(int code)
        {
            if (area == Area.Foil) return (code % 2 == 0 ? heldFoil.top : heldFoil.bottom).nodes[code / 2];
            WingStation rib = held[area == Area.Front ? code : code / 2];
            return new Vector2(rib.at * heldSpan, area == Area.Front ? rib.up : code % 2 == 0 ? rib.Front : rib.Rear);
        }

        // the picked nodes go from where they were to where this says
        static void Put(System.Func<Vector2, Vector2> where)
        {
            List<int> which = Picked();
            if (which.Count == 0) return;
            List<Vector2> to = which.ConvertAll(code => where(Was(code)));
            if (area == Area.Foil)
            {
                Airfoil now = heldFoil.Moved(which, to);
                if (now.ToString() == current.foil.ToString()) return;
                current.foil = now;
                if (node >= 0) side = upper ? now.top : now.bottom;
                Redrawn();
                return;
            }
            float span = heldSpan;
            List<WingStation> ribs;
            if (area == Area.Plan) ribs = WingShape.Moved(held, heldSpan, which, to, KerbachProceduralWing.MostSpan, out span);
            else
            {
                ribs = held.ConvertAll(rib => rib.Clone());
                for (int i = 0; i < which.Count; i++) if (which[i] > 0) ribs[which[i]].up = to[i].y;
            }
            bool changed = Mathf.Abs(span - target.span) > 1e-4f;
            for (int i = 0; i < ribs.Count; i++)
            {
                ribs[i].back -= heldShift;                      // the root's middle may be elsewhere by now
                WingStation now = target.GetStation(i);
                changed |= Mathf.Abs(ribs[i].at - now.at) + Mathf.Abs(ribs[i].chord - now.chord) + Mathf.Abs(ribs[i].back - now.back) + Mathf.Abs(ribs[i].up - now.up) > 1e-4f;
            }
            if (!changed) return;
            ProfileEditor.typing.Clear();
            float shift = target.SetStations(ribs, span);
            heldShift += shift;
            planFrom.y += shift * planScale;                    // the picture stays
            Airfoil foil = current.foil;
            current = target.GetStation(station);
            current.foil = foil;                                // the same object: the picked node belongs to it
        }

        static void TakeBack()
        {
            if (area != Area.Foil) { Put(p => p); return; }
            current.foil = heldFoil.Clone(); current.thickness = held[station].thickness;           // with its name
            if (node >= 0) side = upper ? current.foil.top : current.foil.bottom;
            Apply();
        }

        static Vector2 Grid { get { return Vector2.one * (area == Area.Foil ? 0 : PointKeys.Fine ? .005f : .025f); } }
        static string Doing { get { return keys.Label(Grid, area == Area.Foil ? "%" : "m", area == Area.Foil ? 100 : 1); } }

        // the keys for the picked nodes (PointKeys.cs)
        static void Keys(bool overWindow)
        {
            bool usable = target != null && target.IsShown && current != null && EditorLogic.SelectedPart == null;
            if (!usable) { keys.Forget(); return; }
            Press press = keys.Poll((overWindow || hover != null) && dragging == Drag.None && boxing == Area.None && pulled == null);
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
            if (press == Press.All)
            {
                if (area == Area.None) area = Area.Plan;
                for (int i = 0; i < Codes; i++) if (Exists(i)) picked.Add(i);
                return;
            }
            if (press == Press.Drop) { picked.Clear(); area = Area.None; node = -1; return; }
            if (picked.Count == 0) { message = "First pick nodes: click one, Ctrl+click more, or draw a box round them."; return; }
            if (press == Press.Remove) { Remove(Picked()); return; }
            Hold();
            if (press >= Press.Left)
            {
                float step = (area == Area.Foil ? .2f : 1) * (PointKeys.Fine ? .005f : .025f);
                Vector2 by = PointKeys.Nudge(press, step, 1);
                Put(p => p + by);
                return;
            }
            keysOnPart = small || !overWindow;
            Vector2 point;
            if (keysOnPart && (area != Area.Plan || !OnWing(out point))) { message = "Hold the pointer over the big window for this."; return; }
            if (press == Press.Turn && picked.Count < 2) { message = "Pick at least two nodes to turn them."; return; }
            List<Vector2> all = Picked().ConvertAll(code => Was(code));
            Vector2 middle = PointKeys.Middle(all);
            if (press == Press.Scale && area == Area.Plan && (picked.Contains(0) || picked.Contains(1))) middle.x = 0;       // with the root, which stays on its part
            float far = .1f;
            foreach (Vector2 p in all) far = Mathf.Max(far, (p - middle).magnitude);
            keys.Begin(press, Pointer(), middle, 2 * far, 1);
        }

        static Vector2 Pointer()
        {
            Vector2 point;
            if (keysOnPart) return OnWing(out point) ? lastOnWing = point : lastOnWing;
            // the plan's own measure moves with the root
            return area == Area.Foil ? foilPointer : area == Area.Front ? frontPointer : planPointer - new Vector2(0, heldShift);
        }

        // takes out ribs between root and tip, or nodes of the airfoil between nose and tail
        static void Remove(List<int> which)
        {
            if (area == Area.Foil)
            {
                for (int k = which.Count - 1; k >= 0; k--)
                {
                    Airfoil.Side s = which[k] % 2 == 0 ? current.foil.top : current.foil.bottom;
                    int i = which[k] / 2;
                    if (i > 0 && i < s.nodes.Count - 1 && s.nodes.Count > 3) { s.nodes.RemoveAt(i); s.sharp.RemoveAt(i); }
                }
                picked.Clear(); node = -1;
                Redrawn();
                return;
            }
            var ribs = new List<int>();
            foreach (int code in which) { int i = area == Area.Front ? code : code / 2; if (i > 0 && i < target.StationCount - 1 && !ribs.Contains(i)) ribs.Add(i); }
            for (int k = ribs.Count - 1; k >= 0; k--) target.RemoveCut(ribs[k]);
            Show(station);
        }

        static string Name(int index) { return index == 0 ? "Root" : index == target.StationCount - 1 ? "Tip" : "Rib " + index; }
        static bool Button(float x, float y, float width, string text, string hint = "") { return ProfileEditor.Button(x, y, width, text, hint); }

        static void Window(int id)
        {
            if (keys.Swallows && Event.current.type == EventType.MouseDown) Event.current.Use();       // the click that ends a move
            WindowStyle.Header("Wing Shape");
            if (GUI.Button(new Rect(window.width - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (target == null || !target.IsShown)
            {
                GUI.Label(new Rect(Pad, 34, Wide - 2 * Pad, 25), "Place a Procedural Wing, or click one on your craft, to change its shape.");
                if (all.Count > 0 && Button(Pad, 64, 220, "Show the first on this craft")) Open(all[0]);
                GUI.DragWindow();
                return;
            }
            if (GUI.Button(new Rect(window.width - 98, 5, 62, 22), new GUIContent(small ? "Full" : "Small", small ? "Shows the pictures and the airfoils too" : "Shows only the numbers"))) { small = !small; Save(); return; }
            if (GUI.Toggle(new Rect(window.width - 192, 5, 88, 22), ReadyWindow.IsOpen(true), new GUIContent("Ready-made", "Whole wings and tails of real aircraft, to change from there"), GUI.skin.button) != ReadyWindow.IsOpen(true)) ReadyWindow.Toggle(true, Id, window);
            string weighs = "Area " + target.Body.area.ToString("0.0#") + " m\u00b2    " + target.WeightText;

            if (small)
            {
                if (!DrawChooser(34)) return;
                GUI.Label(new Rect(window.width - 176, 34, 168, 25), weighs);
                DrawSpan(Pad, 62, RightWide);
                DrawStations(92);
                DrawNumbers(Pad, 122);
                DrawSwitches(Pad, 294, RightWide);
                DrawRoot(Pad, 352, RightWide);
                fuelShown = GUI.Toggle(new Rect(Pad, 382, RightWide, 25), fuelShown, new GUIContent("Fuel", "A tank inside the wing"), GUI.skin.button);
                if (fuelShown) DrawFuel(Pad, 412);
                Help(fuelShown ? 412 + FuelHigh : 412, picked.Count > 0 ? "Keys: G move, S scale, R turn, arrows nudge, Del removes." : "Pull the arrows on the wing itself, or type a number.");
                GUI.DragWindow();
                return;
            }

            if (!DrawChooser(34)) return;
            DrawSpan(226, 34, 330);
            GUI.Label(new Rect(574, 34, 180, 25), weighs);
            DrawPlan(new Rect(Pad, 64, Wide - 2 * Pad, 172));
            DrawFront(new Rect(Pad, 240, Wide - 2 * Pad, 84));
            DrawStations(330);
            bool smooth = GUI.Toggle(new Rect(Right + 6, 330, 164, 25), target.smooth, new GUIContent("Curved outline", "Curves through the ribs instead of straight stretches. Needs at least one rib between root and tip"));
            bool round = GUI.Toggle(new Rect(Right + 176, 330, 160, 25), target.roundTip, new GUIContent("Rounded tip", "Closes the tip with a half round instead of a flat plate"));
            if (smooth != target.smooth || round != target.roundTip) { target.smooth = smooth; target.roundTip = round; target.Edited(); }

            DrawFoil(new Rect(Pad, 360, FoilWide, 190));
            string name = current.foil.name == "" ? "Own airfoil" : current.foil.name;
            GUI.Label(new Rect(Pad, 552, 186, 25), name);
            if (node >= 0 && node < side.nodes.Count)
            {
                bool sharp = GUI.Toggle(new Rect(Pad + 190, 552, 80, 25), side.sharp[node], new GUIContent("Corner", "A sharp corner instead of a curve through this node. Between two corners the line is straight"));
                if (sharp != side.sharp[node]) { side.sharp[node] = sharp; foreach (int code in picked) if (area == Area.Foil && Exists(code)) (code % 2 == 0 ? current.foil.top : current.foil.bottom).sharp[code / 2] = sharp; if (node == 0) current.foil.top.sharp[0] = current.foil.bottom.sharp[0] = sharp; Redrawn(); }
            }
            if (Button(Pad + 276, 552, 100, "Turn over", "Turns this airfoil upside down, as for a tailplane that pushes down")) { current.foil = current.foil.TurnedOver(); node = -1; if (area == Area.Foil) picked.Clear(); Apply(); }
            bool one = GUI.Toggle(new Rect(Pad, 580, FoilWide, 25), target.oneFoil, new GUIContent("The same airfoil from root to tip", "Off: every rib has its own, and the wing blends from one to the next"));
            if (one != target.oneFoil) { target.oneFoil = one; Apply(); }
            DrawSwitches(Pad, 608, FoilWide);
            DrawRoot(Pad, 666, FoilWide);

            float y = DrawNumbers(Right, 360) + 4;
            DrawShelves(y);
            Help(696, picked.Count > 0 ? "Keys: G move, S scale, R turn, arrows nudge, Del removes, Ctrl+A all. Ctrl+click or a box picks more." : "Drag a node to move it, click a line to add one, right-click one to remove it.");
            GUI.DragWindow();
        }

        static void DrawSwitches(float x, float y, float width)
        {
            float share = target.strength * 100;
            if (ProfileEditor.Number(x, y, width, "Strength", "Of spars and skin. A stronger wing bears more before it breaks (with Ferram Aerospace), and weighs more", ref share, 25, 300, 10, 5, "%")) { target.strength = share / 100; target.Edited(); }
            bool on = GUI.Toggle(new Rect(x, y + 28, 172, 25), handles, new GUIContent("Handles on the wing", "Arrows on the wing itself"));
            bool picked = GUI.Toggle(new Rect(x + 178, y + 28, width - 178, 25), onlyPicked, new GUIContent("Only the picked rib's", "Hides the lines and plus signs of the other ribs"));
            if (on != handles || picked != onlyPicked) { handles = on; onlyPicked = picked; Save(); }
        }

        static void DrawRoot(float x, float y, float width)
        {
            bool on = GUI.Toggle(new Rect(x, y, 160, 25), target.conform, new GUIContent("Conform to fuselage", target.conform ? "Press again to stop: the root keeps the shape it has now" : "Fits the root to the part the wing is on, without a gap, and again after every change"), GUI.skin.button);
            if (on != target.conform) target.Conform(on);
            if (!target.conform && target.HasFit) { if (Button(x + 166, y, 90, "Flat root", "Back to the plain, flat root")) target.FlatRoot(); }
            else if (target.conform) GUI.Label(new Rect(x + 168, y, width - 168, 25), target.HasFit ? "Root is fitted" : target.part.parent == null ? "Not attached yet" : "Nothing to fit to here");
        }

        static void Help(float y, string usual)
        {
            bool crosses = current.foil.Crosses;
            string help = keys.Active ? Doing + ".  " + PointKeys.Ways(small) : GUI.tooltip != "" ? GUI.tooltip : crosses ? "The airfoil's lower line runs above its upper line. Move a node until it doesn't." : message != "" ? message : usual;
            Color old = GUI.contentColor;
            if (crosses) GUI.contentColor = new Color(1, .4f, .3f);
            GUI.Label(new Rect(Pad, y, window.width - 2 * Pad, window.height - y - 4), help);
            GUI.contentColor = old;
        }

        static bool DrawChooser(float y)
        {
            int which = all.FindIndex(m => m == target || target.part.symmetryCounterparts.Contains(m.part));
            var chooser = new Rect(Pad, y, 196, 25);
            if (all.Count > 1)
            {
                int turn = 0;
                if (Button(Pad, y, 28, "<", "The wing before this one on the craft")) turn = -1;
                GUI.Label(new Rect(Pad + 34, y, 128, 25), which < 0 ? "Not attached yet" : "Wing " + (which + 1) + " of " + all.Count);
                if (Button(Pad + 166, y, 28, ">", "The next wing on the craft")) turn = 1;
                if (turn != 0) { Open(all[(Mathf.Max(which, 0) + turn + all.Count) % all.Count]); return false; }
            }
            if (Event.current.type == EventType.Repaint) Light(all.Count > 1 && chooser.Contains(Event.current.mousePosition) ? target.part : null);
            return true;
        }

        static void DrawSpan(float x, float y, float width)
        {
            if (ProfileEditor.Number(x, y, width, "Span", "From root to tip, of this one wing", ref target.span, .25f, 15, .1f, .025f, "m")) target.Edited();
        }

        static void DrawStations(float y)
        {
            int count = target.StationCount;
            if (Button(Pad, y, 28, "<", "Go one towards the root") && station > 0) Show(station - 1);
            GUI.Label(new Rect(Pad + 34, y, 46, 25), Name(station));
            if (Button(Pad + 84, y, 28, ">", "Go one towards the tip") && station < count - 1) Show(station + 1);
            if (count - 2 < KerbachProceduralWing.MaxCuts && Button(Pad + 120, y, 90, "Add rib", "A new rib halfway to the next one, shaped as the wing is there"))
            {
                int from = Mathf.Min(station, count - 2);
                AddRib((target.GetStation(from).at + target.GetStation(from + 1).at) / 2);
            }
            count = target.StationCount;
            if (station > 0 && station < count - 1 && Button(Pad + 216, y, 110, "Remove rib")) { target.RemoveCut(station); Show(station); }
        }

        static bool AddRib(float at)
        {
            int added = target.AddCut(at);
            if (added > 0) Show(added); else message = "A wing can have " + KerbachProceduralWing.MaxCuts + " ribs between root and tip.";
            return added > 0;
        }

        // the picked rib in numbers; returns where the next row goes
        static float DrawNumbers(float x, float y)
        {
            int count = target.StationCount;
            if (station > 0 && station < count - 1)
            {
                float from = current.at * target.span;
                if (Number(x, y, "Position", "Distance of this rib from the root", ref from, .05f, target.span - .05f, .02f, .025f, "m")) { current.at = from / target.span; Apply(); }
            }
            else if (station == 0) GUI.Label(new Rect(x, y, RightWide, 25), "The root sits on the part it is attached to.");
            else
            {
                WingStation before = target.GetStation(station - 1);
                float edge = Mathf.Atan2(before.Front - current.Front, (current.at - before.at) * target.span) * Mathf.Rad2Deg;
                GUI.Label(new Rect(x, y, RightWide, 25), "Leading edge swept " + edge.ToString("0.#", ProfileEditor.Plain) + "\u00b0 up to here");
            }
            y += Row;
            if (Number(x, y, "Chord", "From the leading to the trailing edge. The middle stays where it is", ref current.chord, .1f, 6, WingShape.LeastChord, .025f, "m")) Apply();
            y += Row;
            if (station > 0)
            {
                if (Number(x, y, "Set back", "How far the middle of this rib lies behind the middle of the root", ref current.back, -4, 4, -KerbachProceduralWing.MostOffset, .025f, "m")) Apply();
                if (Number(x, y + Row, "Up", "Raises this rib, or lowers it below 0", ref current.up, -2, 2, -KerbachProceduralWing.MostOffset, .025f, "m")) Apply();
            }
            y += 2 * Row;
            if (Number(x, y, "Twist", "Above 0 the nose of this rib points up. Shown on the wing; the lift doesn't count it yet", ref current.twist, -10, 10, -KerbachProceduralWing.MostTwist, .25f, "\u00b0")) Apply();
            y += Row;
            float thick = current.thickness * 100;
            if (Number(x, y, "Thick", "Thickness of the airfoil, in percent of the chord", ref thick, 2, 30, 1, .5f, "%")) { current.thickness = thick / 100; Apply(); }
            return y + Row;
        }

        static bool Number(float x, float y, string label, string hint, ref float value, float least, float most, float floor, float step, string unit)
        { return ProfileEditor.Number(x, y, RightWide, label, hint, ref value, least, most, floor, step, unit); }

        // ---- airfoils and outlines to start from

        static readonly string[] Shelves = { "Airfoils", "Aircraft", "Files", "Mine", "Outlines", "Fuel" };
        static readonly string[] ShelfHints = { "Ready-made airfoils, and any NACA number", "Root and tip airfoils of real aircraft", "Airfoils read from .dat files", "Airfoils you saved", "Ready-made wing shapes, as seen from above. They keep the span and the root", "A tank inside the wing" };
        static readonly float[] ShelfWide = { 64, 62, 46, 46, 64, 46 };

        static void DrawShelves(float y)
        {
            float w = Right;
            for (int i = 0; i < Shelves.Length; w += ShelfWide[i++] + 4)
                if (GUI.Toggle(new Rect(w, y, ShelfWide[i], 25), shelf == i, new GUIContent(Shelves[i], ShelfHints[i]), GUI.skin.button) && shelf != i) { shelf = i; scroll = Vector2.zero; }
            y += 29;
            if (shelf == 5) DrawFuel(Right, y);
            else if (shelf == 0)
            {
                const float h = 30;
                w = (RightWide - 3 * 4) / 4;
                for (int i = 0; i < ready.Count; i++)
                {
                    var place = new Rect(Right + i % 4 * (w + 4), y + i / 4 * (h + 3), w, h);
                    if (GUI.Button(place, new GUIContent("", ready[i].name), WindowStyle.Picture)) Take(ready[i]);
                    if (Event.current.type == EventType.Repaint) TraceFoil(ready[i], new Vector2(place.x + 7, place.center.y + 1), w - 14, Color.white, 1.5f);
                }
                y += 3 * (h + 3) + 1;
                GUI.Label(new Rect(Right, y, 48, 25), "NACA");
                number = GUI.TextField(new Rect(Right + 50, y, 80, 24), number, 8);
                if (Button(Right + 136, y, 60, "Use", "Four digits like 2412, or five like 23015. The thickness may have a point: 2209.4"))
                {
                    Airfoil foil = Airfoil.Naca(number);
                    if (foil != null) Take(foil); else message = "No formula for NACA " + number + ". Use four digits like 2412, or five like 23015.";
                }
            }
            else if (shelf == 1)
            {
                w = (RightWide - 6) / 2;
                for (int i = 0; i < Aircraft.GetLength(0); i++)
                    if (Button(Right + i % 2 * (w + 6), y + i / 2 * 28, w, Aircraft[i, 0], "Root NACA " + Aircraft[i, 1] + ", tip NACA " + Aircraft[i, 2] + ". Only the airfoils, not the wing's outline")) TakePair(Aircraft[i, 1], Aircraft[i, 2]);
            }
            else if (shelf == 4)
            {
                w = (RightWide - 6) / 2;
                for (int i = 0; i < Outlines.Length; i++) if (Button(Right + i % 2 * (w + 6), y + i / 2 * 28, w, Outlines[i])) TakeOutline(i);
            }
            else
            {
                List<Airfoil> list = shelf == 2 ? files : saved;
                if (shelf == 2)
                {
                    if (Button(Right, y, 110, "Read again", "Reads the files in the folder again")) ReadFiles();
                    if (Button(Right + 116, y, 130, "Open the folder", "Airfoil coordinate files (.dat) put there show up here")) { Directory.CreateDirectory(FileFolder); Application.OpenURL("file:///" + Path.GetFullPath(FileFolder).Replace('\\', '/')); }
                }
                else
                {
                    saveName = GUI.TextField(new Rect(Right, y, RightWide - 76, 25), saveName, 30);
                    if (Button(Right + RightWide - 70, y, 70, "Save", "Saves this airfoil under the name on the left") && Airfoil.Clean(saveName).Length > 0)
                    {
                        Airfoil keep = current.foil.Scaled(current.thickness);
                        keep.name = Airfoil.Clean(saveName);
                        saved.RemoveAll(f => f.name == keep.name);
                        saved.Add(keep);
                        Save();
                    }
                }
                var place = new Rect(Right, y + 30, RightWide, 82);
                if (list.Count == 0) { GUI.Label(place, shelf == 2 ? "Put airfoil coordinate files (.dat) in the folder, then press Read again." : "Airfoils you save here can be used on every wing and craft."); return; }
                scroll = GUI.BeginScrollView(place, scroll, new Rect(0, 0, RightWide - 22, list.Count * Row));
                int remove = -1;
                for (int i = 0; i < list.Count; i++)
                {
                    if (Button(0, i * Row, RightWide - 58, list[i].name)) Take(list[i]);
                    if (shelf == 3 && Button(RightWide - 52, i * Row, 28, "X", "Deletes this saved airfoil")) remove = i;
                }
                GUI.EndScrollView();
                if (remove >= 0) { saved.RemoveAt(remove); Save(); }
            }
        }

        // the tank between the spars, and what is in it
        static void DrawFuel(float x, float y)
        {
            const float row = 25;
            bool tank = GUI.Toggle(new Rect(x, y, 100, 25), target.tank, new GUIContent("Fuel tank", "Between the spars, from the root outwards. It ends in front of control surfaces"));
            if (tank != target.tank) { target.tank = tank; target.Edited(); }
            float litres = target.TankVolume * 1000;
            GUI.Label(new Rect(x + 104, y, 100, 25), new GUIContent(litres.ToString("#,0", ProfileEditor.Plain) + " L", "What the tank in this one wing holds, all fuels together"));
            if (tank && Button(x + 206, y, RightWide - 206, "Fill for engines", "Fills it with what the craft's engines burn, in the right proportion")) { message = target.FillForEngines(); ProfileEditor.typing.Clear(); }
            float reach = target.tankReach * 100;
            if (ProfileEditor.Number(x, y + row, RightWide, "Reaches", "How far out the tank goes, in percent of the span", ref reach, 10, 100, 5, 5, "%")) { target.tankReach = reach / 100; target.Edited(); }
            if (!tank) return;
            y += row;
            foreach (Fuel fuel in Fuel.All)
            {
                y += row;
                float share = target.Share(fuel.name) * 100;
                if (ProfileEditor.Number(x, y, RightWide - 92, fuel.title, fuel.hint, ref share, 0, 100, 0, 1, "%")) target.SetShare(fuel.name, share / 100);
                GUI.Label(new Rect(x + RightWide - 84, y, 90, 25), (litres * target.Share(fuel.name)).ToString("#,0", ProfileEditor.Plain) + " L");
            }
        }

        static void Take(Airfoil foil)
        {
            if (area == Area.Foil) picked.Clear();
            current.foil = foil.Clone(); current.thickness = Whole(foil.Thickness); node = -1; message = "";
            ProfileEditor.typing.Clear();
            if (target.oneFoil)                                 // then every rib gets this thickness too
            {
                List<WingStation> ribs = Ribs();
                foreach (WingStation rib in ribs) { rib.foil = foil.Clone(); rib.thickness = current.thickness; }
                target.SetStations(ribs);
                Show(station);
            }
            else Apply();
        }

        static void TakeReady(ReadyShape shape)
        {
            target.Take(shape);
            area = Area.None; picked.Clear();
            Show(0);
            message = shape.title + ". Change it as you like; Ctrl+Z brings the old shape back.";
        }

        static float Whole(float thickness) { return Mathf.Round(thickness * 1000) / 1000; }        // in steps of a tenth of a percent

        static List<WingStation> Ribs() { var ribs = new List<WingStation>(); for (int i = 0; i < target.StationCount; i++) ribs.Add(target.GetStation(i)); return ribs; }

        static void TakePair(string root, string tip)
        {
            Airfoil a = Airfoil.Naca(root), b = Airfoil.Naca(tip);
            List<WingStation> ribs = Ribs();
            foreach (WingStation rib in ribs) { rib.foil = (rib.at < .5f ? a : b).Clone(); rib.thickness = Whole(Mathf.Lerp(a.Thickness, b.Thickness, rib.at)); }
            target.oneFoil = false;
            target.SetStations(ribs);
            Show(station);
            message = "Root NACA " + root + ", tip NACA " + tip + ".";
        }

        static void TakeOutline(int which)
        {
            WingStation root = target.GetStation(0), tip = target.GetStation(target.StationCount - 1);
            float c = root.chord;
            var ribs = new List<WingStation> { root };
            System.Action<float, float, float> add = (at, chord, back) => ribs.Add(new WingStation { at = at, chord = chord, back = back, up = tip.up * at, twist = tip.twist * at, thickness = Mathf.Lerp(root.thickness, tip.thickness, at), foil = (at < .5f ? root : tip).foil.Clone() });
            target.smooth = which == 4;
            switch (which)
            {
                case 0: add(1, c, 0); break;
                case 1: add(1, c * .5f, c * .1f); break;                                    // the trailing edge does most of the tapering
                case 2: add(1, c * .45f, target.span * .6f); break;
                case 3: add(1, Mathf.Min(.1f, c * .1f), c / 2 - Mathf.Min(.1f, c * .1f) / 2); break;       // a straight trailing edge
                default:
                    // half an ellipse, on a straight line through the quarter of the chords. Ribs closer together where it bends most
                    foreach (float at in new[] { .3f, .55f, .74f, .87f, .95f, 1 })
                    {
                        float chord = at == 1 ? c * .12f : c * Mathf.Sqrt(1 - at * at);
                        add(at, chord, -(c - chord) / 4);
                    }
                    break;
            }
            target.SetStations(ribs);
            Show(which == 4 ? 0 : station);
        }

        // ---- the pictures

        static readonly Color Yellow = new Color(1, .8f, .2f), Blue = new Color(.45f, .7f, 1, .8f), Tank = new Color(1, .55f, .25f, .9f);

        static void Node(Vector2 at, bool picked) { ProfileEditor.Square(at, picked ? 5 : 4, picked ? Yellow : Color.white); }
        static bool Near(Vector2 a, Vector2 b) { return (a - b).magnitude <= 9; }

        // the wing from above: root on the left, front at the top
        static void DrawPlan(Rect canvas)
        {
            WingShape shape = target.Shape;
            int count = target.StationCount;
            if (dragging == Drag.None && boxing == Area.None && !keys.Active || planScale <= 0)
            {
                float front = float.MinValue, rear = float.MaxValue;
                for (int i = 0; i <= 30; i++) { WingStation r = shape.Rib(i / 30f); front = Mathf.Max(front, r.Front); rear = Mathf.Min(rear, r.Rear); }
                planScale = Mathf.Min((canvas.width - 210) / target.span, (canvas.height - 34) / (front - rear));
                planFrom = new Vector2(canvas.center.x - target.span * planScale / 2, canvas.center.y + (front + rear) / 2 * planScale);
            }
            float scale = planScale;
            Vector2 zero = planFrom;
            System.Func<float, float, Vector2> spot = (s, y) => zero + new Vector2(s * target.span, -y) * scale;
            System.Func<int, Vector2> nodeAt = code => { WingStation r = target.GetStation(code / 2); return spot(r.at, code % 2 == 0 ? r.Front : r.Rear); };
            GUI.Box(canvas, new GUIContent("", "From above. Drag a node of the leading or trailing edge; click an edge for a new rib. The tip moves without taking the other ribs along; the Span above stretches them all"));
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    GUIUtility.keyboardControl = 0;             // no number is being typed any more: the keys work
                    pressedAt = e.mousePosition;
                    int hit = -1; Drag what = Drag.None;
                    foreach (int i in PickedFirst(count))
                    {
                        WingStation r = target.GetStation(i);
                        if (hit < 0 && Near(spot(r.at, r.Front), e.mousePosition)) { hit = i; what = Drag.Front; }
                        if (hit < 0 && Near(spot(r.at, r.Rear), e.mousePosition)) { hit = i; what = Drag.Rear; }
                    }
                    if (e.button == 1) { if (hit > 0 && hit < count - 1) { target.RemoveCut(hit); Show(hit); } e.Use(); break; }
                    if (e.button != 0) break;
                    if (hit < 0 && !PointKeys.Ctrl)             // on an edge: a new rib there
                    {
                        float s = (e.mousePosition.x - zero.x) / scale / target.span;
                        if (s > .01f && s < .99f)
                        {
                            WingStation r = shape.Rib(s);
                            float front = spot(s, r.Front).y, rear = spot(s, r.Rear).y;
                            if (Mathf.Abs(front - e.mousePosition.y) < 8 || Mathf.Abs(rear - e.mousePosition.y) < 8)
                            {
                                what = Mathf.Abs(front - e.mousePosition.y) < Mathf.Abs(rear - e.mousePosition.y) ? Drag.Front : Drag.Rear;
                                if (AddRib(s)) hit = station;
                            }
                        }
                    }
                    if (hit >= 0)
                    {
                        if (hit != station) Show(hit, true);
                        if (!Pick(Area.Plan, 2 * hit + (what == Drag.Front ? 0 : 1)))
                        {
                            dragging = what; GUIUtility.hotControl = control; Hold();
                            grabbed = spot(current.at, what == Drag.Front ? current.Front : current.Rear) - e.mousePosition;
                        }
                    }
                    else { boxing = Area.Plan; GUIUtility.hotControl = control; }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    e.Use();
                    if (dragging != Drag.Front && dragging != Drag.Rear) break;
                    Vector2 to = e.mousePosition + grabbed;
                    PullTo(dragging == Drag.Front, new Vector2((to.x - zero.x) / scale, -(to.y - zero.y) / scale - heldShift), PointKeys.Fine ? .005f : .025f);
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    if (boxing == Area.Plan)
                    {
                        if ((e.mousePosition - pressedAt).magnitude > 4) { Area was = area; area = Area.Plan; if (was != Area.Plan) picked.Clear(); PickBox(Area.Plan, e.mousePosition, 2 * count, nodeAt); if (picked.Count > 0 && !picked.Contains(2 * station) && !picked.Contains(2 * station + 1)) Show(Picked()[0] / 2, true); }
                        else if (!PointKeys.Ctrl)               // a click between the edges picks the nearest rib, one beside the wing none
                        {
                            float s = (e.mousePosition.x - zero.x) / scale / target.span;
                            int nearest = station;
                            if (s > 0 && s < 1) for (int i = 0; i < count; i++) if (Mathf.Abs(target.GetStation(i).at - s) < Mathf.Abs(target.GetStation(nearest).at - s)) nearest = i;
                            Show(nearest);
                        }
                    }
                    else Released(Area.Plan, 2 * station + (dragging == Drag.Front ? 0 : 1), e.mousePosition);
                    GUIUtility.hotControl = 0; dragging = Drag.None; boxing = Area.None;
                    e.Use();
                    break;
                case EventType.Layout:
                    planPointer = new Vector2(e.mousePosition.x - zero.x, zero.y - e.mousePosition.y) / scale;
                    break;
                case EventType.Repaint:
                    for (int i = 0; i < count; i++)
                    {
                        WingStation r = target.GetStation(i);
                        ProfileEditor.Line(spot(r.at, r.Front), spot(r.at, r.Rear), i == station ? Yellow : Blue, i == station ? 2.5f : 1.5f);
                    }
                    int parts = target.smooth && count > 2 ? 60 : 0;
                    var line = new List<float>();
                    if (parts > 0) for (int i = 0; i <= parts; i++) line.Add(i / (float)parts); else for (int i = 0; i < count; i++) line.Add(target.GetStation(i).at);
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        WingStation a = shape.Rib(line[i]), b = shape.Rib(line[i + 1]);
                        ProfileEditor.Line(spot(line[i], a.Front), spot(line[i + 1], b.Front), Color.white, 2);
                        ProfileEditor.Line(spot(line[i], a.Rear), spot(line[i + 1], b.Rear), Color.white, 2);
                    }
                    if (target.tank)                            // its outline
                    {
                        const int steps = 40;
                        System.Func<int, bool, Vector2> corner = (i, rear) => { float s = target.tankReach * i / steps; WingStation r = shape.Rib(s); return spot(s, r.Front - r.chord * (rear ? shape.TankRear(s) : WingShape.FrontSpar)); };
                        for (int i = 0; i < steps; i++) { ProfileEditor.Line(corner(i, false), corner(i + 1, false), Tank, 1.5f); ProfileEditor.Line(corner(i, true), corner(i + 1, true), Tank, 1.5f); }
                        ProfileEditor.Line(corner(0, false), corner(0, true), Tank, 1.5f); ProfileEditor.Line(corner(steps, false), corner(steps, true), Tank, 1.5f);
                    }
                    foreach (WingNotch notch in shape.notches)
                    {
                        WingStation a = shape.Rib(notch.from), b = shape.Rib(notch.to);
                        Vector2 p = spot(notch.from, a.Front - a.chord * notch.hinge), q = spot(notch.to, b.Front - b.chord * notch.Outer);
                        ProfileEditor.Line(p, q, Blue, 1.5f); ProfileEditor.Line(p, spot(notch.from, a.Rear), Blue, 1.5f); ProfileEditor.Line(q, spot(notch.to, b.Rear), Blue, 1.5f);
                    }
                    for (int i = 0; i < 2 * count; i++) Node(nodeAt(i), Has(Area.Plan, i));
                    if (boxing == Area.Plan) ProfileEditor.DrawBox(canvas, pressedAt, e.mousePosition);
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 90, 22), "From above");
                    GUI.Label(new Rect(canvas.xMax - 34, canvas.center.y - 12, 32, 22), "Tip");
                    break;
            }
        }

        // the picked rib's nodes win where two lie on each other
        static IEnumerable<int> PickedFirst(int count) { yield return station; for (int i = 0; i < count; i++) if (i != station) yield return i; }

        // an edge of the picked rib is pulled to this place, metres out and forward as they were when the pull began; the other picked nodes go as far
        static void PullTo(bool front, Vector2 to, float step)
        {
            Vector2 was = Was(2 * station + (front ? 0 : 1)), by = to - was;
            by.x = Mathf.Abs(by.x) < step / 2 ? 0 : ProfileEditor.Step(to.x, step) - was.x;
            by.y = Mathf.Abs(by.y) < step / 2 ? 0 : ProfileEditor.Step(to.y, step) - was.y;
            Put(p => p + by);
        }

        // the wing from the front: root on the left. The middle node raises the rib, the upper one makes it thicker
        static void DrawFront(Rect canvas)
        {
            WingShape shape = target.Shape;
            int count = target.StationCount;
            System.Func<WingStation, float, Vector2> level = (r, over) => new Vector2(r.at * target.span, r.up + over);
            if (dragging == Drag.None && !keys.Active || frontScale <= 0)
            {
                float high = float.MinValue, low = float.MaxValue;
                for (int i = 0; i < count; i++) { WingStation r = target.GetStation(i); high = Mathf.Max(high, r.up + r.chord * r.thickness / 2); low = Mathf.Min(low, r.up - r.chord * r.thickness / 2); }
                frontScale = Mathf.Min((canvas.width - 230) / target.span, (canvas.height - 22) / (high - low));
                frontFrom = new Vector2(canvas.center.x - target.span * frontScale / 2, canvas.center.y + (high + low) / 2 * frontScale);
            }
            float scale = frontScale;
            System.Func<Vector2, Vector2> spot = p => frontFrom + new Vector2(p.x, -p.y) * scale;
            GUI.Box(canvas, new GUIContent("", "From the front. Drag a middle node to raise or lower that rib, an upper one to make it thicker"));
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition) || e.button != 0) break;
                    GUIUtility.keyboardControl = 0; pressedAt = e.mousePosition;
                    int hit = -1; Drag what = Drag.None; float best = 10;
                    for (int i = 0; i < count; i++)
                    {
                        WingStation r = target.GetStation(i);
                        float a = (spot(level(r, 0)) - e.mousePosition).magnitude, b = (spot(level(r, r.chord * r.thickness / 2)) - new Vector2(0, 5) - e.mousePosition).magnitude;
                        if (a < best) { best = a; hit = i; what = Drag.Up; }
                        if (b < best) { best = b; hit = i; what = Drag.Thick; }
                    }
                    if (hit >= 0)
                    {
                        if (hit != station) Show(hit, true);
                        if (what == Drag.Up && station > 0 && Pick(Area.Front, hit)) { e.Use(); break; }
                        if (what == Drag.Thick || station > 0) { dragging = what; GUIUtility.hotControl = control; Hold(); }
                        grabbed = spot(level(current, what == Drag.Thick ? current.chord * current.thickness / 2 : 0)) - e.mousePosition;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    float y = -(e.mousePosition.y + grabbed.y - frontFrom.y) / scale;
                    if (dragging == Drag.Up) { float by = ProfileEditor.Step(y, PointKeys.Fine ? .005f : .025f) - held[station].up; if (Mathf.Abs(y - held[station].up) < .0125f) by = 0; Put(p => p + new Vector2(0, by)); }
                    if (dragging == Drag.Thick)
                    {
                        float thick = Mathf.Clamp(Mathf.Round((y - current.up) * 2 / current.chord * 200) / 200, .02f, .4f);
                        if (Mathf.Abs(thick - current.thickness) > 1e-4f) { current.thickness = thick; ProfileEditor.typing.Clear(); Apply(); }
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    if (dragging == Drag.Up) Released(Area.Front, station, e.mousePosition);
                    GUIUtility.hotControl = 0; dragging = Drag.None;
                    e.Use();
                    break;
                case EventType.Layout:
                    frontPointer = new Vector2(e.mousePosition.x - frontFrom.x, frontFrom.y - e.mousePosition.y) / scale;
                    break;
                case EventType.Repaint:
                    var top = new List<Vector2>(); var bottom = new List<Vector2>();
                    int parts = target.smooth && count > 2 ? 40 : 0;
                    var line = new List<float>();
                    if (parts > 0) for (int i = 0; i <= parts; i++) line.Add(i / (float)parts); else for (int i = 0; i < count; i++) line.Add(target.GetStation(i).at);
                    foreach (float s in line)
                    {
                        float high = float.MinValue, low = float.MaxValue;
                        for (int k = 0; k <= 12; k++) { float x = k * k / 144f; high = Mathf.Max(high, -shape.Point(s, x, shape.Height(s, x, true)).z); low = Mathf.Min(low, -shape.Point(s, x, shape.Height(s, x, false)).z); }
                        top.Add(spot(new Vector2(s * target.span, high))); bottom.Add(spot(new Vector2(s * target.span, low)));
                    }
                    for (int i = 0; i + 1 < top.Count; i++) { ProfileEditor.Line(top[i], top[i + 1], Color.white, 1.5f); ProfileEditor.Line(bottom[i], bottom[i + 1], Color.white, 1.5f); }
                    for (int i = 0; i < count; i++)
                    {
                        WingStation r = target.GetStation(i);
                        Vector2 a = spot(level(r, 0)), b = spot(level(r, r.chord * r.thickness / 2)) - new Vector2(0, 5);
                        ProfileEditor.Line(a, b, i == station ? Yellow : Blue, 1.5f);
                        if (i > 0) Node(a, area == Area.Front && picked.Count > 0 ? picked.Contains(i) : i == station);
                        ProfileEditor.Square(b, 3, i == station ? Yellow : Blue);
                    }
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 100, 22), "From the front");
                    break;
            }
        }

        // the picked rib's airfoil as it is: as thick as the rib
        static void DrawFoil(Rect canvas)
        {
            GUI.Box(canvas, new GUIContent("", "The airfoil of this rib. Drag its nodes, click a line for a new one, right-click one to remove it"));
            if (dragging != Drag.Foil && !keys.Active && Mathf.Abs(current.foil.Thickness - current.thickness) > 7e-4f)      // drawn at the rib's own thickness, so that a node is where it is on the wing
            {
                current.foil = current.foil.Scaled(current.thickness);
                if (node >= 0) side = upper ? current.foil.top : current.foil.bottom;
            }
            Airfoil foil = current.foil;
            if (dragging == Drag.None && boxing == Area.None && !keys.Active)              // smaller for an airfoil that is too high for the picture
            {
                float high = .01f;
                foreach (Airfoil.Side s in new[] { foil.top, foil.bottom }) foreach (Vector2 n in s.nodes) high = Mathf.Max(high, Mathf.Abs(n.y));
                foilScale = Mathf.Min(canvas.width - 36, (canvas.height / 2 - 10) / high);
            }
            float scale = foilScale;
            var zero = new Vector2(canvas.x + (canvas.width - scale) / 2, canvas.center.y);
            System.Func<Vector2, Vector2> spot = p => zero + new Vector2(p.x, -p.y) * scale;
            System.Func<int, Vector2> nodeAt = code => spot((code % 2 == 0 ? foil.top : foil.bottom).nodes[code / 2]);
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    GUIUtility.keyboardControl = 0; pressedAt = e.mousePosition;
                    int hit = -1; bool top = true; float best = 9;
                    foreach (bool t in new[] { true, false })
                    {
                        Airfoil.Side s = t ? foil.top : foil.bottom;
                        for (int i = 0; i < s.nodes.Count; i++) { float d = (spot(s.nodes[i]) - e.mousePosition).magnitude; if (d < best) { best = d; hit = i; top = t; } }
                    }
                    Vector2 p = new Vector2(e.mousePosition.x - zero.x, zero.y - e.mousePosition.y) / scale;
                    if (e.button == 1)
                    {
                        Airfoil.Side s = top ? foil.top : foil.bottom;
                        if (hit > 0 && hit < s.nodes.Count - 1 && s.nodes.Count > 3) { s.nodes.RemoveAt(hit); s.sharp.RemoveAt(hit); node = -1; picked.Clear(); Redrawn(); }
                    }
                    else if (e.button == 0)
                    {
                        if (hit < 0 && !PointKeys.Ctrl && p.x > 0 && p.x < 1)      // on a line: a new node there
                        {
                            float a = Mathf.Abs(foil.top.At(p.x) - p.y), b = Mathf.Abs(foil.bottom.At(p.x) - p.y);
                            top = a <= b;
                            Airfoil.Side s = top ? foil.top : foil.bottom;
                            int next = s.nodes.FindIndex(n => n.x > p.x);
                            if (Mathf.Min(a, b) * scale < 9 && next > 0 && s.nodes.Count < Airfoil.MaxNodes && s.nodes[next].x - p.x > .012f && p.x - s.nodes[next - 1].x > .012f)
                            {
                                s.nodes.Insert(next, new Vector2(p.x, s.At(p.x))); s.sharp.Insert(next, false); s.Changed();
                                hit = next; picked.Clear();
                                Redrawn();
                            }
                        }
                        GUIUtility.hotControl = control;
                        if (hit < 0) { boxing = Area.Foil; e.Use(); break; }
                        int code = 2 * hit + (top ? 0 : 1);
                        if (Pick(Area.Foil, code)) { TakeNode(picked.Contains(code) ? code : picked.Count > 0 ? Picked()[0] : -1); GUIUtility.hotControl = 0; e.Use(); break; }
                        TakeNode(code);
                        dragging = Drag.Foil; Hold(); grabbed = spot(side.nodes[hit]) - e.mousePosition;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    e.Use();
                    if (dragging != Drag.Foil || node < 0) break;
                    Vector2 moved = (e.mousePosition - pressedAt) / scale;
                    Put(q => q + new Vector2(moved.x, -moved.y));
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    if (boxing == Area.Foil)
                    {
                        if ((e.mousePosition - pressedAt).magnitude > 4) { if (area != Area.Foil) picked.Clear(); area = Area.Foil; PickBox(Area.Foil, e.mousePosition, Codes, nodeAt); }
                        else if (!PointKeys.Ctrl) { node = -1; if (area == Area.Foil) picked.Clear(); }
                    }
                    else if (node >= 0) Released(Area.Foil, 2 * node + (upper ? 0 : 1), e.mousePosition);
                    GUIUtility.hotControl = 0; dragging = Drag.None; boxing = Area.None;
                    e.Use();
                    break;
                case EventType.Layout:
                    foilPointer = new Vector2(e.mousePosition.x - zero.x, zero.y - e.mousePosition.y) / scale;
                    break;
                case EventType.Repaint:
                    ProfileEditor.Line(spot(Vector2.zero), spot(Vector2.right), new Color(1, 1, 1, .2f), 1);
                    for (int i = 1; i < 4; i++) ProfileEditor.Line(new Vector2(spot(new Vector2(i / 4f, 0)).x, canvas.y + 6), new Vector2(spot(new Vector2(i / 4f, 0)).x, canvas.yMax - 6), new Color(1, 1, 1, .08f), 1);
                    TraceFoil(foil, zero, scale, Color.white, 2, canvas);
                    foreach (bool t in new[] { true, false })
                    {
                        Airfoil.Side s = t ? foil.top : foil.bottom;
                        for (int i = 0; i < s.nodes.Count; i++) if (canvas.Contains(spot(s.nodes[i]))) Node(spot(s.nodes[i]), Has(Area.Foil, 2 * i + (t ? 0 : 1)));
                    }
                    if (boxing == Area.Foil) ProfileEditor.DrawBox(canvas, pressedAt, e.mousePosition);
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 100, 22), "Front");
                    GUI.Label(new Rect(canvas.xMax - 44, canvas.y + 3, 42, 22), "Rear");
                    break;
            }
        }

        // the player changed the airfoil's nodes: it is as thick as it was drawn, and no longer the one it is named after
        static void Redrawn()
        {
            current.foil.top.Changed(); current.foil.bottom.Changed();
            current.thickness = Mathf.Clamp(Whole(current.foil.Thickness), WingShape.LeastThickness, .5f);
            current.foil.name = "";
            ProfileEditor.typing.Clear();
            Apply();
        }

        static void TraceFoil(Airfoil foil, Vector2 nose, float chord, Color color, float width, Rect? within = null)
        {
            System.Action<Vector2, Vector2> draw = (a, b) => { if (within == null || PointKeys.Clip(within.Value, ref a, ref b)) ProfileEditor.Line(a, b, color, width); };
            const int parts = 28;
            foreach (Airfoil.Side s in new[] { foil.top, foil.bottom })
            {
                Vector2 before = nose;
                for (int i = 1; i <= parts; i++)
                {
                    float x = i / (float)parts; x *= x;
                    Vector2 at = nose + new Vector2(x, -s.At(x)) * chord;
                    draw(before, at);
                    before = at;
                }
            }
            draw(nose + new Vector2(1, -foil.top.At(1)) * chord, nose + new Vector2(1, -foil.bottom.At(1)) * chord);
        }
    }
}
