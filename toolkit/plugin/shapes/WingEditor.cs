// The Shape window of the procedural wing. From top to bottom: the wing from above, where every rib has a node on the leading and the trailing edge; from
// the front, with a node for its height and one for its thickness; and the picked rib's airfoil, drawn through nodes too. Beside it the same in numbers,
// and airfoils to start from: ready-made ones, any NACA number, coordinate files, the player's own, and those of real aircraft. The handles on the part
// itself are in WingHandles.cs. The drawing helpers are the fuselage window's (ProfileEditor.cs).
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
        const float Wide = 760, High = 718, Pad = 12, Row = 28, Right = 400, RightWide = Wide - Right - Pad, SmallHigh = 420, FuelHigh = 132, FoilWide = 376;
        const float FoilScale = 340;                            // pixels the chord is long in the airfoil's picture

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
        static Airfoil.Side side; static bool upper; static int node = -1;       // the picked node of the airfoil

        static string Folder { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData"); } }
        static string SavedFile { get { return Path.Combine(Folder, "airfoils.cfg"); } }
        static string FileFolder { get { return Path.Combine(Folder, "airfoils"); } }

        public static bool IsOpen { get { return open; } }

        public static void Open(KerbachProceduralWing module)
        {
            PartsList.Beside(ref window, ref put);
            open = true;
            Load();
            if (module == null || module == target) return;
            target = module; craftId = module.part.craftID; dragging = Drag.None;
            Show(station);
        }

        public static void OpenAny()
        {
            PartsList.Beside(ref window, ref put);
            open = true;
            Load();
            ProfileEditor.typing.Clear();
            if (target == null) { Find(); if (target == null && all.Count > 0) Open(all[0]); }
        }

        public static void Close()
        {
            open = false; dragging = Drag.None;
            LetGo();
            Light(null);
            InputLockManager.RemoveControlLock(Lock);
        }

        public static void Lost(KerbachProceduralWing module)
        {
            if (lit == module.part) lit = null;
            if (target == module) { target = null; dragging = Drag.None; LetGo(); }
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

        public static void Draw()
        {
            if (!open) return;
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup - listed > .5f && dragging == Drag.None && !Pulling) Find();
            GUI.skin = WindowStyle.Skin;
            window.width = target != null && small ? RightWide + 2 * Pad : Wide; window.height = target == null ? 104 : small ? SmallHigh + (fuelShown ? FuelHigh : 0) : High;
            window.x = Mathf.Clamp(window.x, 60 - window.width, Screen.width - 60); window.y = Mathf.Clamp(window.y, 0, Mathf.Max(0, Screen.height - 60));
            bool overWindow = window.Contains(Event.current.mousePosition), busy = dragging != Drag.None;
            DrawHandles(overWindow || busy);
            window = GUI.Window(0x4B455749, window, Window, "");
            // while the pointer is over the window or a handle, clicks must not reach the craft behind it. Undo still works, except while typing
            if (overWindow || busy || HandleBusy) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 && overWindow ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
            if (!overWindow && Event.current.type == EventType.Repaint) Light(null);
        }

        static void Show(int index)
        {
            station = Mathf.Clamp(index, 0, target.StationCount - 1);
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

        static string Name(int index) { return index == 0 ? "Root" : index == target.StationCount - 1 ? "Tip" : "Rib " + index; }
        static bool Button(float x, float y, float width, string text, string hint = "") { return ProfileEditor.Button(x, y, width, text, hint); }
        static float Step(float value) { return Mathf.Round(value * 40) / 40; }

        static void Window(int id)
        {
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
            string weighs = "Area " + target.Body.area.ToString("0.0#") + " m\u00b2    " + target.WeightText;

            if (small)
            {
                if (!DrawChooser(34)) return;
                GUI.Label(new Rect(window.width - 176, 34, 168, 25), weighs);
                DrawSpan(Pad, 62, RightWide);
                DrawStations(92);
                DrawNumbers(Pad, 122);
                DrawSwitches(Pad, 294, RightWide);
                fuelShown = GUI.Toggle(new Rect(Pad, 352, RightWide, 25), fuelShown, new GUIContent("Fuel", "A tank inside the wing"), GUI.skin.button);
                if (fuelShown) DrawFuel(Pad, 382);
                Help(fuelShown ? 382 + FuelHigh : 382, "Pull the arrows on the wing itself, or type a number.");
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
                if (sharp != side.sharp[node]) { side.sharp[node] = sharp; if (node == 0) current.foil.top.sharp[0] = current.foil.bottom.sharp[0] = sharp; Redrawn(); }
            }
            if (Button(Pad + 276, 552, 100, "Turn over", "Turns this airfoil upside down, as for a tailplane that pushes down")) { current.foil = current.foil.TurnedOver(); node = -1; Apply(); }
            bool one = GUI.Toggle(new Rect(Pad, 580, FoilWide, 25), target.oneFoil, new GUIContent("The same airfoil from root to tip", "Off: every rib has its own, and the wing blends from one to the next"));
            if (one != target.oneFoil) { target.oneFoil = one; Apply(); }
            DrawSwitches(Pad, 608, FoilWide);

            float y = DrawNumbers(Right, 360) + 4;
            DrawShelves(y);
            Help(688, "Drag a node to move it, click a line to add one, right-click one to remove it.");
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

        static void Help(float y, string usual)
        {
            bool crosses = current.foil.Crosses;
            string help = GUI.tooltip != "" ? GUI.tooltip : crosses ? "The airfoil's lower line runs above its upper line. Move a node until it doesn't." : message != "" ? message : usual;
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
            if (dragging == Drag.None || planScale <= 0)
            {
                float front = float.MinValue, rear = float.MaxValue;
                for (int i = 0; i <= 30; i++) { WingStation r = shape.Rib(i / 30f); front = Mathf.Max(front, r.Front); rear = Mathf.Min(rear, r.Rear); }
                planScale = Mathf.Min((canvas.width - 210) / target.span, (canvas.height - 34) / (front - rear));
                planFrom = new Vector2(canvas.center.x - target.span * planScale / 2, canvas.center.y + (front + rear) / 2 * planScale);
            }
            float scale = planScale;
            Vector2 zero = planFrom;
            System.Func<float, float, Vector2> spot = (s, y) => zero + new Vector2(s * target.span, -y) * scale;
            GUI.Box(canvas, new GUIContent("", "From above. Drag a node of the leading or trailing edge; click an edge for a new rib"));
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    int hit = -1; Drag what = Drag.None;
                    foreach (int i in PickedFirst(count))
                    {
                        WingStation r = target.GetStation(i);
                        if (hit < 0 && Near(spot(r.at, r.Front), e.mousePosition)) { hit = i; what = Drag.Front; }
                        if (hit < 0 && Near(spot(r.at, r.Rear), e.mousePosition)) { hit = i; what = Drag.Rear; }
                    }
                    if (e.button == 1) { if (hit > 0 && hit < count - 1) { target.RemoveCut(hit); Show(hit); } e.Use(); break; }
                    if (e.button != 0) break;
                    if (hit < 0)                                // on an edge: a new rib there. Between the edges: the nearest rib is picked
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
                            else if (e.mousePosition.y > front && e.mousePosition.y < rear)
                            {
                                int nearest = 0;
                                for (int i = 1; i < count; i++) if (Mathf.Abs(target.GetStation(i).at - s) < Mathf.Abs(target.GetStation(nearest).at - s)) nearest = i;
                                if (nearest != station) Show(nearest);
                            }
                        }
                    }
                    if (hit >= 0)
                    {
                        if (hit != station) Show(hit);
                        dragging = what; GUIUtility.hotControl = control;
                        grabbed = spot(current.at, what == Drag.Front ? current.Front : current.Rear) - e.mousePosition;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control || dragging != Drag.Front && dragging != Drag.Rear) break;
                    Vector2 to = e.mousePosition + grabbed;
                    float out0 = Step((to.x - zero.x) / scale), y = Step(-(to.y - zero.y) / scale);
                    MoveEdge(dragging == Drag.Front, y, out0);
                    planFrom.y += lastShift * planScale;            // the root's middle has moved: the picture stays
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = Drag.None;
                    e.Use();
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
                    for (int i = 0; i < count; i++) { WingStation r = target.GetStation(i); Node(spot(r.at, r.Front), i == station); Node(spot(r.at, r.Rear), i == station); }
                    GUI.Label(new Rect(canvas.x + 6, canvas.y + 3, 90, 22), "From above");
                    GUI.Label(new Rect(canvas.xMax - 34, canvas.center.y - 12, 32, 22), "Tip");
                    break;
            }
        }

        // the picked rib's nodes win where two lie on each other
        static IEnumerable<int> PickedFirst(int count) { yield return station; for (int i = 0; i < count; i++) if (i != station) yield return i; }

        static float lastShift;                                 // how far back the last change moved the root's middle

        // an edge of the picked rib, and the rib itself along the span (the tip: the span)
        static void MoveEdge(bool front, float y, float out0)
        {
            lastShift = 0;
            float least = Mathf.Max(.05f, WingShape.LeastChord), f = current.Front, r = current.Rear;
            if (front) f = Mathf.Max(y, r + least); else r = Mathf.Min(y, f - least);
            bool changed = Mathf.Abs(f - current.Front) + Mathf.Abs(r - current.Rear) > 1e-4f;
            int count = target.StationCount;
            if (station == count - 1)
            {
                float to = Mathf.Clamp(out0, .1f, KerbachProceduralWing.MostSpan);
                if (Mathf.Abs(to - target.span) > 1e-4f) { target.span = to; changed = true; }
            }
            else if (station > 0)
            {
                float at = Mathf.Clamp(out0 / target.span, target.GetStation(station - 1).at, target.GetStation(station + 1).at);
                if (Mathf.Abs(at - current.at) * target.span > .012f) { current.at = at; changed = true; }
            }
            if (!changed) return;
            ProfileEditor.typing.Clear();
            current.SetEdges(f, r);
            if (station == 0) lastShift = current.back;
            Apply();
        }

        // the wing from the front: root on the left. The middle node raises the rib, the upper one makes it thicker
        static void DrawFront(Rect canvas)
        {
            WingShape shape = target.Shape;
            int count = target.StationCount;
            System.Func<WingStation, float, Vector2> level = (r, over) => new Vector2(r.at * target.span, r.up + over);
            if (dragging == Drag.None || frontScale <= 0)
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
                        if (hit != station) Show(hit);
                        if (what == Drag.Thick || station > 0) { dragging = what; GUIUtility.hotControl = control; }
                        grabbed = spot(level(current, what == Drag.Thick ? current.chord * current.thickness / 2 : 0)) - e.mousePosition;
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    float y = -(e.mousePosition.y + grabbed.y - frontFrom.y) / scale;
                    if (dragging == Drag.Up && Mathf.Abs(Step(y) - current.up) > 1e-4f) { current.up = Step(y); ProfileEditor.typing.Clear(); Apply(); }
                    if (dragging == Drag.Thick)
                    {
                        float thick = Mathf.Clamp(Mathf.Round((y - current.up) * 2 / current.chord * 200) / 200, .02f, .4f);
                        if (Mathf.Abs(thick - current.thickness) > 1e-4f) { current.thickness = thick; ProfileEditor.typing.Clear(); Apply(); }
                    }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = Drag.None;
                    e.Use();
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
                        if (i > 0) Node(a, i == station);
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
            if (dragging != Drag.Foil && Mathf.Abs(current.foil.Thickness - current.thickness) > 7e-4f)      // drawn at the rib's own thickness, so that a node is where it is on the wing
            {
                current.foil = current.foil.Scaled(current.thickness);
                if (node >= 0) side = upper ? current.foil.top : current.foil.bottom;
            }
            Airfoil foil = current.foil;
            var zero = new Vector2(canvas.x + (canvas.width - FoilScale) / 2, canvas.center.y);
            System.Func<Vector2, Vector2> spot = p => zero + new Vector2(p.x, -p.y) * FoilScale;
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (!canvas.Contains(e.mousePosition)) break;
                    int hit = -1; bool top = true; float best = 9;
                    foreach (bool t in new[] { true, false })
                    {
                        Airfoil.Side s = t ? foil.top : foil.bottom;
                        for (int i = 0; i < s.nodes.Count; i++) { float d = (spot(s.nodes[i]) - e.mousePosition).magnitude; if (d < best) { best = d; hit = i; top = t; } }
                    }
                    Vector2 p = new Vector2(e.mousePosition.x - zero.x, zero.y - e.mousePosition.y) / FoilScale;
                    if (e.button == 1)
                    {
                        Airfoil.Side s = top ? foil.top : foil.bottom;
                        if (hit > 0 && hit < s.nodes.Count - 1 && s.nodes.Count > 3) { s.nodes.RemoveAt(hit); s.sharp.RemoveAt(hit); node = -1; Redrawn(); }
                    }
                    else if (e.button == 0)
                    {
                        if (hit < 0 && p.x > 0 && p.x < 1)      // on a line: a new node there
                        {
                            float a = Mathf.Abs(foil.top.At(p.x) - p.y), b = Mathf.Abs(foil.bottom.At(p.x) - p.y);
                            top = a <= b;
                            Airfoil.Side s = top ? foil.top : foil.bottom;
                            int next = s.nodes.FindIndex(n => n.x > p.x);
                            if (Mathf.Min(a, b) * FoilScale < 9 && next > 0 && s.nodes.Count < Airfoil.MaxNodes && s.nodes[next].x - p.x > .012f && p.x - s.nodes[next - 1].x > .012f)
                            {
                                s.nodes.Insert(next, new Vector2(p.x, s.At(p.x))); s.sharp.Insert(next, false); s.Changed();
                                hit = next;
                                Redrawn();
                            }
                        }
                        node = hit; upper = top; side = top ? foil.top : foil.bottom;
                        if (hit > 0) { dragging = Drag.Foil; GUIUtility.hotControl = control; grabbed = spot(side.nodes[hit]) - e.mousePosition; }
                    }
                    e.Use();
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control || dragging != Drag.Foil || node <= 0) break;
                    Vector2 to = e.mousePosition + grabbed;
                    to = new Vector2(to.x - zero.x, zero.y - to.y) / FoilScale;
                    bool last = node == side.nodes.Count - 1;
                    to.x = last ? 1 : Mathf.Clamp(to.x, side.nodes[node - 1].x + 2 * Airfoil.Apart, side.nodes[node + 1].x - 2 * Airfoil.Apart);
                    to.y = Mathf.Clamp(to.y, -.27f, .27f);
                    if (last) to.y = upper ? Mathf.Max(to.y, foil.bottom.nodes[foil.bottom.nodes.Count - 1].y) : Mathf.Min(to.y, foil.top.nodes[foil.top.nodes.Count - 1].y);
                    if ((to - side.nodes[node]).magnitude > .0005f) { side.nodes[node] = to; Redrawn(); }
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = Drag.None;
                    e.Use();
                    break;
                case EventType.Repaint:
                    ProfileEditor.Line(spot(Vector2.zero), spot(Vector2.right), new Color(1, 1, 1, .2f), 1);
                    for (int i = 1; i < 4; i++) ProfileEditor.Line(spot(new Vector2(i / 4f, .26f)), spot(new Vector2(i / 4f, -.26f)), new Color(1, 1, 1, .08f), 1);
                    TraceFoil(foil, zero, FoilScale, Color.white, 2);
                    foreach (bool t in new[] { true, false })
                    {
                        Airfoil.Side s = t ? foil.top : foil.bottom;
                        for (int i = 0; i < s.nodes.Count; i++) Node(spot(s.nodes[i]), i == node && t == upper);
                    }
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

        static void TraceFoil(Airfoil foil, Vector2 nose, float chord, Color color, float width)
        {
            const int parts = 28;
            foreach (Airfoil.Side s in new[] { foil.top, foil.bottom })
            {
                Vector2 before = nose;
                for (int i = 1; i <= parts; i++)
                {
                    float x = i / (float)parts; x *= x;
                    Vector2 at = nose + new Vector2(x, -s.At(x)) * chord;
                    ProfileEditor.Line(before, at, color, width);
                    before = at;
                }
            }
            ProfileEditor.Line(nose + new Vector2(1, -foil.top.At(1)) * chord, nose + new Vector2(1, -foil.bottom.At(1)) * chord, color, width);
        }
    }
}
