// The window of the procedural landing gears (LandingGear.cs), and the handles on the gear itself while it is open: green pulls the height, light blue
// leans the leg forward, orange outward, yellow sizes the tire. A ready-made gear to start from, then wheels, leg, folding, tires and spring; and what
// the gear carries on this craft against what it is rated for. Opened from the part's menu or the button on the editor's toolbar (ShapeButton.cs).
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    class GearTool : ShapeTool
    {
        public override bool IsOpen { get { return GearEditor.IsOpen; } }
        public override bool Takes(Part part) { return part.Modules.GetModule<KerbachLandingGear>() != null; }
        public override void Open(Part part) { GearEditor.Open(part == null ? null : part.Modules.GetModule<KerbachLandingGear>()); }
        public override void Close() { GearEditor.Close(); }
        public override void Draw() { GearEditor.Draw(); }
    }

    public static class GearEditor
    {
        const string Lock = "KerbachGearEditor";
        const float Wide = 440, Pad = 12, Inner = Wide - 2 * Pad, Row = 28;

        static KerbachLandingGear target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static bool open, handles = true;
        static int shelf;                                   // 0 basic sizes, 1 real aircraft
        const int Id = 0x4B454752;
        static Rect window = new Rect(140, 80, Wide, 700);
        static Vector2 put;                                 // where PartsList.Beside left it
        static Vector2 scroll;
        static string message = "";
        static readonly List<KerbachLandingGear> all = new List<KerbachLandingGear>();             // on this craft, one of each symmetry group
        static float listed = -1;

        // what the target carries on this craft
        static float load; static bool loadKnown, tips;

        public static bool IsOpen { get { return open; } }

        /// <summary>Opens the window for this gear, or turns it to it. Null: the one shown last, or the first on the craft.</summary>
        public static void Open(KerbachLandingGear module)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            if (module == null && target == null) { Find(); if (target == null && all.Count > 0) module = all[0]; }
            if (module == null || module == target) return;
            if (target != null) target.StopPlaying();
            ProfileEditor.typing.Clear();
            target = module; craftId = module.part.craftID; message = "";
            LetGo();
            GearPreset ready = GearPreset.All.Find(p => p.name == module.preset && p.size.folds == module.folds);
            if (ready != null) shelf = ready.real ? 1 : 0;
            listed = -1;
        }

        public static void Close()
        {
            open = false;
            if (target != null) target.StopPlaying();
            LetGo();
            ProfileEditor.typing.Clear();
            InputLockManager.RemoveControlLock(Lock);
        }

        /// <summary>A part is going away: deleted, or made anew by an undo.</summary>
        public static void Lost(KerbachLandingGear module)
        {
            if (target != module) return;
            target = null; listed = -1;
            LetGo();
        }

        static void Find()
        {
            listed = Time.realtimeSinceStartup;
            all.Clear(); loadKnown = false;
            if (EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                var module = part.Modules.GetModule<KerbachLandingGear>();
                if (module == null) continue;
                if (target == null && craftId != 0 && part.craftID == craftId) Open(module);
                if (!all.Exists(m => m.part.symmetryCounterparts.Contains(part))) all.Add(module);
            }
            listed = Time.realtimeSinceStartup;
            Weigh();
        }

        // shares the craft's weight among everything on it that rolls
        static void Weigh()
        {
            if (target == null) return;
            Vector3 up = KerbachLandingGear.CraftUp, ahead = KerbachLandingGear.CraftForward, side = Vector3.Cross(up, ahead), middle = Vector3.zero;
            var points = new List<Vector2>();
            int mine = -1; float tonnes = 0;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                float mass = part.mass + part.GetResourceMass();
                tonnes += mass; middle += part.transform.TransformPoint(part.CoMOffset) * mass;
                var wheel = part.Modules.GetModule<ModuleWheelBase>();
                if (wheel == null) continue;
                var gear = part.Modules.GetModule<KerbachLandingGear>();
                Transform place = gear != null ? null : part.FindModelTransform(wheel.wheelColliderTransformName);
                Vector3 at = gear != null ? part.transform.TransformPoint(gear.Shape.middle) : place != null ? place.position : part.transform.position;
                if (gear == target) mine = points.Count;
                points.Add(new Vector2(Vector3.Dot(at, side), Vector3.Dot(at, ahead)));
            }
            if (mine < 0 || points.Count < 3 || tonnes <= 0) return;
            middle /= tonnes;
            float[] loads = GearShape.Loads(points, new Vector2(Vector3.Dot(middle, side), Vector3.Dot(middle, ahead)), tonnes);
            load = loads[mine]; tips = System.Array.Exists(loads, l => l < -.01f * tonnes); loadKnown = true;
        }

        /// <summary>Called from the toolbar button's OnGUI.</summary>
        /// <summary>The part whose shape the open window shows, or null.</summary>
        internal static KerbachLandingGear Target { get { return open ? target : null; } }

        public static void Draw()
        {
            if (!open) return;
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup - listed > .5f && pulled == null) Find();
            GUI.skin = WindowStyle.Skin;
            window.height = target == null ? 104 : High();
            Resize.Keep(Id, ref window);
            bool over = Resize.Over(Id, window);
            DrawHandles(over);
            window = GUI.Window(Id, window, Window, "");
            // while the pointer is over the window or a handle, clicks must not reach the craft behind it. Undo still works, except while typing
            if (over || pulled != null || hover != null) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 && over ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        // ---- the window

        static readonly string[] Wheels = { "1", "2 abreast", "2 in line", "4", "6" };
        static readonly string[] WheelHints = { "One wheel", "Two wheels side by side", "Two wheels one behind the other", "Two pairs of wheels", "Three pairs of wheels" };
        static readonly int[] Abreast = { 1, 2, 1, 2, 2 }, Axles = { 1, 1, 2, 2, 3 };

        static float room = -1, roomTime;
        // what it hangs on may be too thin for the folded wheel
        static string Room()
        {
            if (Time.unscaledTime - roomTime > .5f || Time.unscaledTime < roomTime) { roomTime = Time.unscaledTime; room = target.Room(); }
            string need = target.Shape.inside.ToString("0.00", ProfileEditor.Plain), has = room.ToString("0.00", ProfileEditor.Plain);
            if (room < .01f) return target.weightText + ", needs " + need + " m depth";
            return room < target.Shape.inside - .005f ? "Too thin here: " + has + " of " + need + " m" : target.weightText + ", needs " + need + " of " + has + " m";
        }

        // a truck that lies flat can turn to any angle; a standing one only over
        static bool TruckNumber(GearSize size) { return size.axles > 1 && size.Lies; }

        static float High() { return target.folds ? 738 + (TruckNumber(target.Shape.size) ? 2 : 1) * Row : target.style == GearSize.Struts ? 710 : 654; }

        static void Window(int id)
        {
            WindowStyle.Header(target != null && !target.folds ? "Fixed Landing Gear" : "Landing Gear");
            if (GUI.Button(new Rect(window.width - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (target == null)
            {
                GUI.Label(new Rect(Pad, 34, Inner, 25), "Place a Procedural Landing Gear, or click one on your craft.");
                if (all.Count > 0 && ProfileEditor.Button(Pad, 64, 220, "Show the first on this craft")) Open(all[0]);
                GUI.DragWindow();
                return;
            }
            GearSize size = target.GetSize();
            bool changed = false, rest = false;             // rest: something beside the size
            float y = 34, third = (Inner - 12) / 3;

            // which one
            int which = all.FindIndex(m => m == target || target.part.symmetryCounterparts.Contains(m.part));
            if (all.Count > 1)
            {
                int turn = 0;
                if (ProfileEditor.Button(Pad, y, 28, "<", "The gear before this one on the craft")) turn = -1;
                GUI.Label(new Rect(Pad + 34, y, 120, 25), which < 0 ? "Not attached yet" : "Gear " + (which + 1) + " of " + all.Count);
                if (ProfileEditor.Button(Pad + 156, y, 28, ">", "The next gear on the craft")) turn = 1;
                if (turn != 0) { Open(all[(Mathf.Max(which, 0) + turn + all.Count) % all.Count]); return; }
            }
            else GUI.Label(new Rect(Pad, y, 180, 25), which < 0 ? "Not attached yet" : "");
            GUI.Label(new Rect(Pad + 190, y, Inner - 190, 25), new GUIContent(target.folds ? Room() : target.weightText, target.folds ? "How deep the folded gear reaches in, and how thick the part is where the wheel goes" : null));

            // ready-made gears
            y += Row + 2;
            int now = Choose(y, shelf, new[] { "Basic sizes", "Real aircraft" }, null);
            if (now != shelf) { shelf = now; scroll = Vector2.zero; }
            y += Row + 2;
            List<GearPreset> ready = GearPreset.All.FindAll(p => p.size.folds == target.folds && p.real == (shelf == 1));
            scroll = GUI.BeginScrollView(new Rect(Pad, y, Inner, 4 * 27), scroll, new Rect(0, 0, Inner - 22, (ready.Count + 1) / 2 * 27));
            for (int i = 0; i < ready.Count; i++)
            {
                float half = (Inner - 28) / 2;
                bool lit = target.preset == ready[i].name;
                if (GUI.Toggle(new Rect(i % 2 * (half + 4), i / 2 * 27, half, 25), lit, new GUIContent(ready[i].name, ready[i].note), GUI.skin.button) == lit) continue;
                GUI.EndScrollView();
                ProfileEditor.typing.Clear();
                target.SetPreset(ready[i]);
                message = ready[i].note + ".";
                return;
            }
            GUI.EndScrollView();
            y += 4 * 27 + 6;

            // wheels and leg
            int wheels = size.axles == 3 ? 4 : size.axles == 2 ? (size.abreast == 2 ? 3 : 2) : size.abreast - 1;
            now = Choose(y, wheels, Wheels, WheelHints);
            if (now != wheels) { size.abreast = Abreast[now]; size.axles = Axles[now]; changed = true; if (now > 0) size.style = GearSize.Strut; }
            y += Row;
            string[] legs = target.folds ? new[] { "Leg beside wheel", "Fork" } : new[] { "Leg beside wheel", "Fork", "Two struts" };
            now = Choose(y, size.style, legs, new[] { "One leg, beside a single wheel or between two", "One wheel, held on both sides: best on the middle line, and for steering", "Two struts in a V with an axle, as in the first war" });
            if (now != size.style) { size.style = now; changed = true; if (now != GearSize.Strut) size.abreast = size.axles = 1; }
            y += Row;
            string[] covers = target.folds ? new[] { "No door", "Leg door", "Leg and wheel door" } : new[] { "Bare", size.style == GearSize.Struts ? "Axle wing" : "Leg fairing", size.style == GearSize.Struts ? "Wing and spats" : "Fairing and spats" };
            now = Choose(y, size.cover, covers, null);
            if (now != size.cover) { size.cover = now; changed = true; }
            y += Row + 4;

            // the numbers
            changed |= ProfileEditor.Number(Pad, y, Inner, "Rated", "The weight this gear is made to carry. All its wheels together", ref size.rating, .1f, 60, .05f, .1f, "t"); y += Row;
            GUI.Label(new Rect(Pad, y, Inner - 134, 25), LoadText(size.rating));
            if (loadKnown && !tips && load > 0 && ProfileEditor.Button(Pad + Inner - 130, y, 130, "Rate to fit", "Rates it for what it carries now and a fifth more")) { size.rating = Mathf.Ceil(load * 12) / 10; changed = true; }
            y += Row;
            changed |= ProfileEditor.Number(Pad, y, Inner, "Height", "From the surface it hangs on to the bottom of the tire", ref size.height, .3f, 5, .15f, .025f, "m"); y += Row;
            changed |= ProfileEditor.Number(Pad, y, Inner, "Lean", "Degrees the leg leans forward, or back with a minus", ref size.lean, -40, 40, -40, 1, "\u00b0"); y += Row;
            changed |= ProfileEditor.Number(Pad, y, Inner, "Outward", "Degrees the leg leans outward, or inward with a minus", ref size.splay, -40, 40, -40, 1, "\u00b0"); y += Row;
            changed |= ProfileEditor.Number(Pad, y, Inner, "Tire", "Its diameter", ref size.tire, .15f, 2, .1f, .01f, "m"); y += Row;
            changed |= ProfileEditor.Number(Pad, y, Inner, "Width", "Of one tire", ref size.width, .04f, .8f, .03f, .005f, "m"); y += Row;
            if (ProfileEditor.Button(Pad, y, third, "Fit tires", "Tires of a usual size for this weight and number of wheels")) { size.tire = Mathf.Round(GearSize.TireFor(size.rating, size.Wheels) * 100) / 100; size.width = Mathf.Round(size.tire * 27) / 100; changed = true; }
            bool on = GUI.Toggle(new Rect(Pad + third + 6, y, third, 25), size.old, new GUIContent("Old wheel", "A thin tire on a wheel with covered spokes, as in the first war"));
            if (on != size.old) { size.old = on; changed = true; }
            on = GUI.Toggle(new Rect(Pad + 2 * third + 12, y, third, 25), target.upright, new GUIContent("Keep straight", "The gear stands straight on the craft, even on a sloping surface. Off: it follows the part, which you can turn yourself"));
            if (on != target.upright) { target.upright = on; rest = true; }
            y += Row + 4;

            // folding
            if (target.folds)
            {
                now = Choose(y, size.fold, new[] { "Folds in", "Out", "Forward", "Back" }, new[] { "Towards the middle of the craft", "Towards the wing tip", null, null });
                if (now != size.fold) { size.fold = now; changed = true; }
                y += Row;
                if (ProfileEditor.Button(Pad, y, 130, target.GoingIn ? "Extend" : "Retract", "Plays the whole movement at its real speed, here only: the craft still starts with the gear out")) target.PlayFold();
                GUI.Label(new Rect(Pad + 138, y, 50, 25), new GUIContent("Show", "Pull it to any point of the movement, here only"));
                float held = target.Folded, slid = GUI.HorizontalSlider(new Rect(Pad + 190, y + 7, Inner - 190, 14), held, 0, 1);
                if (Mathf.Abs(slid - held) > 1e-4f) target.Preview = slid < .02f ? 0 : slid;
                y += Row;
                bool can = size.fold >= 2 && !(size.axles == 2 && size.abreast == 1), number = TruckNumber(size);
                GUI.enabled = can;
                on = GUI.Toggle(new Rect(Pad, y, 190, 25), size.fold < 2 || size.flat, new GUIContent("Turn wheel flat", "Folding forward or back, the wheel turns to lie flat in the wing"));
                GUI.enabled = true;
                if (can && on != size.flat) { size.flat = on; changed = true; }
                // several axles: the truck turns too, as on airliners
                if (!number)
                {
                    GUI.enabled = size.axles > 1;
                    on = GUI.Toggle(new Rect(Pad + 200, y, Inner - 200, 25), size.turn > 90, new GUIContent("Truck turns over", "With wheels behind one another: the truck turns upside down while it folds, as on airliners that fold it back into a pod"));
                    GUI.enabled = true;
                    if (size.axles > 1 && on != size.turn > 90) { size.turn = on ? 180 : 0; changed = true; }
                }
                y += Row;
                if (number) { changed |= ProfileEditor.Number(Pad, y, Inner, "Truck", "Degrees the truck with the wheels turns while it folds, as on airliners. 90 lays it along the leg, a minus turns it the other way", ref size.turn, -180, 180, -180, 5, "\u00b0"); y += Row; }
                rest |= ProfileEditor.Number(Pad, y, Inner, "Time", "Seconds it takes to fold", ref target.seconds, 1, 20, .5f, .5f, "s"); y += Row;
            }
            else if (size.style == GearSize.Struts)
            {
                on = GUI.Toggle(new Rect(Pad, y, Inner, 25), target.meet, new GUIContent("Axle runs to the middle of the craft", "With mirror symmetry, the two halves make one axle"));
                if (on != target.meet) { target.meet = on; rest = true; }
                y += Row;
                if (!target.meet) changed |= ProfileEditor.Number(Pad, y, Inner, "Axle", "How far the axle runs on inward from the struts", ref size.axle, 0, 3, 0, .025f, "m");
                y += Row;
            }
            float soft = target.softness * 100;
            if (ProfileEditor.Number(Pad, y, Inner, "Spring", "How soft the spring is. 100 is usual for the rated weight, more is softer", ref soft, 40, 250, 30, 5, "%")) { target.softness = Mathf.Clamp(soft / 100, .3f, 3); rest = true; }
            y += Row;
            if (target.Brakes != null) rest |= ProfileEditor.Number(Pad, y, Inner, "Brakes", "Strong brakes can tip a tail-dragger on its nose. 0 = none", ref target.Brakes.brakeTweakable, 0, 200, 0, 5, "%");
            y += Row;
            if (target.Steering != null)
            {
                on = GUI.Toggle(new Rect(Pad, y, third, 25), target.Steering.steeringEnabled, new GUIContent("Steers", "The wheel turns with the rudder keys. Usual for the nose or tail wheel only"));
                if (on != target.Steering.steeringEnabled) { target.Steering.steeringEnabled = on; rest = true; }
            }
            handles = GUI.Toggle(new Rect(Pad + third + 6, y, third, 25), handles, new GUIContent("Handles", "Arrows on the gear itself"));
            y += Row;

            string help = GUI.tooltip != "" ? GUI.tooltip : message != "" ? message : "Pull the arrows on the gear, or pick a ready-made one and change it.";
            GUI.Label(new Rect(Pad, y, Inner, window.height - y - 4), help);
            if (changed) { message = ""; target.SetSize(size); }
            else if (rest) target.Edited();
            GUI.DragWindow();
        }

        // one of several, as a row of buttons; returns which one is chosen now
        static int Choose(float y, int now, string[] names, string[] hints)
        {
            float width = (Inner - 4 * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
                if (GUI.Toggle(new Rect(Pad + i * (width + 4), y, width, 25), now == i, new GUIContent(names[i], hints == null ? "" : hints[i] ?? ""), GUI.skin.button) && now != i) return i;
            return now;
        }

        static string LoadText(float rating)
        {
            if (!loadKnown) return "Its load shows with three wheels on.";
            if (tips) return "<color=#ff7755>The craft tips over on these wheels.</color>";
            string text = "Carries " + load.ToString("0.0#", ProfileEditor.Plain) + " t on this craft";
            return load > rating ? "<color=#ff7755>" + text + ": too much</color>" : text;
        }

        // ---- the handles

        enum Grab { Height, Lean, Splay, Tire }

        class Handle { public Grab what; public Vector2 at, foot; public Vector3 tail, tip, origin, way; public float pixel; }

        static readonly List<Handle> shown = new List<Handle>();
        static Handle hover, pulled;
        static GearSize pulledFrom; static float pulledAlong;

        static void LetGo() { pulled = null; hover = null; shown.Clear(); }

        static Color ColorOf(Grab what)
        {
            switch (what)
            {
                case Grab.Height: return new Color(.05f, .95f, .05f);
                case Grab.Lean: return new Color(0, .9f, 1);
                case Grab.Splay: return new Color(1, .33f, .02f);
                default: return new Color(1, .85f, .05f);
            }
        }

        static void DrawHandles(bool pointerTaken)
        {
            EditorLogic editor = EditorLogic.fetch;
            // not while a part is in the hand, KSP's own move and rotate tools show their arrows, or the gear is folded
            if (!handles || target == null || !target.IsShown || target.Folded > 0 || editor == null || editor.editorCamera == null || EditorLogic.SelectedPart != null || editor.EditorConstructionMode != ConstructionMode.Place)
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
            else if (e.type == EventType.MouseDown && e.button == 0 && hover != null && !pointerTaken)
            {
                message = ""; GUIUtility.keyboardControl = 0;
                pulled = hover; pulledFrom = target.GetSize();
                if (!Along(camera, out pulledAlong)) pulled = null;
                e.Use();
            }
            else if (e.type == EventType.Repaint) Paint(camera, e.mousePosition);
        }

        static void Place(Camera camera)
        {
            shown.Clear();
            GearShape shape = target.Shape; GearSize size = shape.size;
            Vector3 side = Vector3.Cross(size.up, size.forward) * size.hand, hub = shape.middle;
            float r = size.tire / 2 + size.tire * .55f * (size.axles - 1), half = size.width / 2 + (size.abreast - 1) * size.width;
            Add(camera, Grab.Height, hub - size.up * size.tire / 2, -size.up);
            Add(camera, Grab.Lean, hub + size.forward * r, size.forward);
            Add(camera, Grab.Splay, hub + side * half, side);
            Vector3 slant = (-size.forward - size.up).normalized;
            Add(camera, Grab.Tire, hub - size.forward * (r - size.tire / 2) + slant * size.tire / 2, slant);
        }

        static void Add(Camera camera, Grab what, Vector3 from, Vector3 way)
        {
            Transform body = target.part.transform;
            Vector3 world = body.TransformPoint(from);
            var handle = new Handle { what = what, way = body.TransformDirection(way), pixel = SolidHandles.PixelAt(camera, world) };
            handle.tail = world + handle.way * 12 * handle.pixel; handle.tip = world + handle.way * 74 * handle.pixel;
            handle.origin = handle.tip - handle.way * SolidHandles.Head / 2 * handle.pixel;
            bool endOn = Mathf.Abs(Vector3.Dot(handle.way, (handle.origin - camera.transform.position).normalized)) > .96f;       // pulling it couldn't be seen
            if (!endOn && SolidHandles.OnScreen(camera, handle.origin, out handle.at) && SolidHandles.OnScreen(camera, handle.tail, out handle.foot)) shown.Add(handle);
        }

        static Handle Under(Vector2 mouse)
        {
            Handle best = null; float least = 11;
            foreach (Handle handle in shown)
            {
                float d = Mathf.Min((handle.at - mouse).magnitude, ProfileEditor.Distance(mouse, handle.foot, handle.at) + 3);
                if (d < least) { least = d; best = handle; }
            }
            return best;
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

        static void Pull(Camera camera)
        {
            float along;
            if (!Along(camera, out along)) return;
            float by = along - pulledAlong;
            bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            GearSize size = target.GetSize();
            float was = Value(size, pulled.what), drop = pulledFrom.height - pulledFrom.tire / 2;
            switch (pulled.what)
            {
                case Grab.Height: size.height = ProfileEditor.Step(pulledFrom.height + by, fine ? .005f : .025f); break;
                case Grab.Lean: size.lean = ProfileEditor.Step(Mathf.Atan(Mathf.Tan(pulledFrom.lean * Mathf.Deg2Rad) + by / drop) * Mathf.Rad2Deg, fine ? .1f : 1); break;
                case Grab.Splay: size.splay = ProfileEditor.Step(Mathf.Atan(Mathf.Tan(pulledFrom.splay * Mathf.Deg2Rad) + by / drop) * Mathf.Rad2Deg, fine ? .1f : 1); break;
                case Grab.Tire: size.tire = ProfileEditor.Step(pulledFrom.tire + 2 * by, fine ? .005f : .02f); break;
            }
            size.Tidy();
            if (Mathf.Abs(Value(size, pulled.what) - was) < 1e-4f) return;
            ProfileEditor.typing.Clear();
            target.SetSize(size);
        }

        static float Value(GearSize size, Grab what) { return what == Grab.Height ? size.height : what == Grab.Lean ? size.lean : what == Grab.Splay ? size.splay : size.tire; }

        static void Paint(Camera camera, Vector2 mouse)
        {
            Handle lit = pulled ?? hover;
            foreach (Handle handle in shown)
            {
                bool bright = lit != null && lit.what == handle.what;
                SolidHandles.Arrow(camera, handle.tail, handle.tip, handle.pixel * (bright ? 1.2f : 1), Color.Lerp(ColorOf(handle.what), Color.white, bright ? .45f : 0));
            }
            SolidHandles.Flush();
            if (lit == null) return;
            string number = Value(target.GetSize(), lit.what).ToString("0.###", ProfileEditor.Plain);
            string text = lit.what == Grab.Height ? "Height " + number + " m" : lit.what == Grab.Lean ? "Lean " + number + "\u00b0" : lit.what == Grab.Splay ? "Outward " + number + "\u00b0" : "Tire " + number + " m";
            var place = new Rect(mouse.x + 18, mouse.y - 32, 16 + 8.5f * text.Length, 25);
            Color old = GUI.color;
            GUI.color = new Color(0, 0, 0, .7f);
            GUI.DrawTexture(place, ProfileEditor.White);
            GUI.color = old;
            GUI.Label(new Rect(place.x + 6, place.y + 1, place.width, 24), text);
        }
    }
}
