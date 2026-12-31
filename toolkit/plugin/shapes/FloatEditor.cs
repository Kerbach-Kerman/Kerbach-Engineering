// The window of the procedural float (ProceduralFloat.cs): a ready-made one to start from, the float drawn from the side,
// above and the front with squares to pull and the water where the craft will lie, its sizes in three groups, and whether the floats carry this craft. Opened from the part's menu or the button on the editor's toolbar.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    class FloatTool : ShapeTool
    {
        public override bool IsOpen { get { return FloatEditor.IsOpen; } }
        public override bool Takes(Part part) { return part.Modules.GetModule<KerbachProceduralFloat>() != null; }
        public override void Open(Part part) { FloatEditor.Open(part == null ? null : part.Modules.GetModule<KerbachProceduralFloat>()); }
        public override void Close() { FloatEditor.Close(); }
        public override void Draw() { FloatEditor.Draw(); }
        public override void Attached(Part part) { part.Modules.GetModule<KerbachProceduralFloat>().Landed(); }
    }

    public static class FloatEditor
    {
        const string Lock = "KerbachFloatEditor";
        const float Wide = 440, High = 744, Pad = 12, Inner = Wide - 2 * Pad, Row = 28, Reserve = 1.8f, Least = 1.3f;

        static KerbachProceduralFloat target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static bool open;
        static int shelf, group;                            // FloatPreset.kind; 0 hull, 1 bottom, 2 how it is held
        const int Id = 0x4B45464C;
        static Rect window = new Rect(140, 80, Wide, High);
        static Vector2 put, scroll;
        static float listed = -1;
        static List<KerbachProceduralFloat> all { get { return FloatCraft.all; } }
        static float weight { get { return FloatCraft.weight; } }
        static float lift { get { return FloatCraft.lift; } }
        static float ahead { get { return FloatCraft.ahead; } }
        static float above { get { return FloatCraft.above; } }

        static readonly Color Yellow = new Color(1, .8f, .2f), Blue = new Color(.45f, .7f, 1, .9f);

        public static bool IsOpen { get { return open; } }
        internal static KerbachProceduralFloat Target { get { return open ? target : null; } }

        public static void Open(KerbachProceduralFloat module)
        {
            PartsList.Beside(Id, ref window, ref put);
            open = true;
            if (module == null && target == null) { Find(); if (target == null && all.Count > 0) module = all[0]; }
            if (module == null || module == target) return;
            ProfileEditor.typing.Clear();
            target = module; craftId = module.part.craftID;
            FloatPreset ready = FloatPreset.All.Find(p => p.name == module.preset);
            if (ready != null) shelf = ready.kind;
            listed = -1;
        }

        public static void Close() { open = false; dragging = Grab.None; ProfileEditor.typing.Clear(); InputLockManager.RemoveControlLock(Lock); }

        public static void Lost(KerbachProceduralFloat module) { if (target == module) { target = null; listed = -1; dragging = Grab.None; } }

        static void Find()
        {
            listed = Time.realtimeSinceStartup;
            FloatCraft.Look(target);
            if (target != null || craftId == 0) return;
            KerbachProceduralFloat again = FloatCraft.every.Find(f => f.part.craftID == craftId);
            if (again == null) return;
            Open(again); FloatCraft.Look(target); listed = Time.realtimeSinceStartup;
        }

        /// <summary>Called from the toolbar button's OnGUI.</summary>
        public static void Draw()
        {
            if (!open) return;
            if (Event.current.type == EventType.Layout && Time.realtimeSinceStartup - listed > .5f) Find();
            GUI.skin = WindowStyle.Skin;
            window.height = target == null ? 104 : High;
            Resize.Keep(Id, ref window);
            bool over = Resize.Over(Id, window);
            window = GUI.Window(Id, window, Window, "");
            if (over || dragging != Grab.None) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static bool Number(ref float y, string label, string hint, ref float value, float least, float most, float floor, float step, string unit)
        { y += Row; return ProfileEditor.Number(Pad, y - Row, Inner, label, hint, ref value, least, most, floor, step, unit); }

        static bool Share(ref float y, string label, string hint, ref float value, float least, float most, float step = 1)
        {
            float shown = Mathf.Round(value * 1000) / 10;
            if (!Number(ref y, label, hint, ref shown, least, most, 0, step, "%")) return false;
            value = shown / 100; return true;
        }

        static void Window(int id)
        {
            WindowStyle.Header("Float");
            if (GUI.Button(new Rect(window.width - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (target == null || target.Shape == null)
            {
                GUI.Label(new Rect(Pad, 34, Inner, 25), "Place a Procedural Float, or click one on your craft.");
                if (all.Count > 0 && ProfileEditor.Button(Pad, 64, 220, "Show the first on this craft")) Open(all[0]);
                GUI.DragWindow();
                return;
            }
            FloatSize size = target.GetSize();
            bool changed = false;
            float y = 34;

            int which = all.FindIndex(m => m == target || target.part.symmetryCounterparts.Contains(m.part));
            if (all.Count > 1)
            {
                int turn = 0;
                if (ProfileEditor.Button(Pad, y, 28, "<", "The float before this one on the craft")) turn = -1;
                GUI.Label(new Rect(Pad + 34, y, 120, 25), which < 0 ? "Not attached yet" : "Float " + (which + 1) + " of " + all.Count);
                if (ProfileEditor.Button(Pad + 156, y, 28, ">", "The next float on the craft")) turn = 1;
                if (turn != 0) { Open(all[(Mathf.Max(which, 0) + turn + all.Count) % all.Count]); return; }
            }
            else GUI.Label(new Rect(Pad, y, 180, 25), which < 0 ? "Not attached yet" : "");
            GUI.Label(new Rect(Pad + 190, y, Inner - 190, 25), new GUIContent(target.weightText + ", lifts " + target.Hull.volume.ToString("0.0#", ProfileEditor.Plain) + " t", "Its own weight, and the most it can carry before it goes under"));

            y += Row + 2;
            int now = Choose(y, shelf, new[] { "Floats", "Wing floats", "Boat hulls", "Real aircraft" }, null);
            if (now != shelf) { shelf = now; scroll = Vector2.zero; }
            y += Row + 2;
            List<FloatPreset> ready = FloatPreset.All.FindAll(p => p.kind == shelf);
            scroll = GUI.BeginScrollView(new Rect(Pad, y, Inner, 3 * 27), scroll, new Rect(0, 0, Inner - 22, (ready.Count + 1) / 2 * 27));
            for (int i = 0; i < ready.Count; i++)
            {
                float half = (Inner - 28) / 2;
                bool lit = target.preset == ready[i].name;
                if (GUI.Toggle(new Rect(i % 2 * (half + 4), i / 2 * 27, half, 25), lit, new GUIContent(ready[i].name, ready[i].note), GUI.skin.button) == lit) continue;
                GUI.EndScrollView();
                ProfileEditor.typing.Clear();
                target.SetPreset(ready[i]);
                listed = -1;
                return;
            }
            GUI.EndScrollView();
            y += 3 * 27 + 6;

            hint = "";
            Drawing(new Rect(Pad, y, Inner, 194));
            y += 200;

            now = Choose(y, group, new[] { "Hull", "Bottom", "Mounting", "Folding" }, new[] { "Length, beam, bow and deck", "The V of the bottom and the step it planes on", "What holds it to the craft", "Drawn up or swung away in flight, with the landing gear key" });
            if (now != group) { group = now; ProfileEditor.typing.Clear(); }
            y += Row + 4;
            float rows = y;
            if (group == 0)
            {
                changed |= Number(ref y, "Length", "From bow to stern", ref size.length, .6f, 25, .6f, .1f, "m");
                changed |= Number(ref y, "Beam", "Width at the step", ref size.beam, .1f, 4, .1f, .02f, "m");
                changed |= Number(ref y, "Height", "From the keel at the step to the deck", ref size.height, .1f, 2.5f, .1f, .02f, "m");
                changed |= Share(ref y, "Bow up", "How far the keel comes up to the bow, in percent of the height", ref size.bowRise, 10, 85);
                changed |= Share(ref y, "Bow full", "How full the bow is, seen from above", ref size.bluntness, 0, 100);
                changed |= Share(ref y, "Stern", "Width of the stern, in percent of the beam", ref size.tailWidth, 5, 100);
                changed |= Share(ref y, "Deck", "How round the deck is", ref size.deck, 0, 100);
            }
            else if (group == 1)
            {
                changed |= Number(ref y, "V at step", "How steep the bottom is at the step. A flat one lifts off sooner, a steep one lands softer", ref size.dead, 0, 40, 0, 1, "\u00b0");
                changed |= Number(ref y, "V at bow", "How steep the bottom is at the bow", ref size.bowDead, 0, 65, 0, 1, "\u00b0");
                changed |= Share(ref y, "Step at", "Where the step is, from the bow. Best just behind the craft's centre of mass", ref size.step, 35, 75);
                changed |= Share(ref y, "Step", "How high the step is, in percent of the beam. 0 = no step", ref size.stepHeight, 0, 15, .5f);
                changed |= Number(ref y, "Tail up", "How much the keel rises behind the step, so that the nose can come up", ref size.tail, 0, 14, 0, .5f, "\u00b0");
            }
            else if (group == 2)
            {
                now = Choose(y, size.mount, new[] { "On the belly", "Struts", "Pylon", "At the side" }, new[] { "Its deck goes against the craft, as the bottom of a flying boat", "Two struts with a brace", "One faired pylon", "It stands out sideways from a hull, as a sponson" });
                if (now != size.mount) { size.mount = now; changed = true; }
                y += Row;
                if (size.mount == FloatSize.Flush || size.mount == FloatSize.Side)
                    changed |= Number(ref y, "Sunk in", "How far it reaches into the craft, so that a round belly leaves no gap", ref size.sunk, 0, size.mount == FloatSize.Side ? .45f * size.beam : .9f * size.height, 0, .02f, "m");
                else
                {
                    changed |= Number(ref y, "Height", "From the deck up to the craft", ref size.stand, 0, 3, 0, .05f, "m");
                    changed |= Number(ref y, "Out", "How far the float is further out than the place it is held at", ref size.spread, -2, 2, -4, .05f, "m");
                    changed |= Number(ref y, size.mount == FloatSize.Pylon ? "Chord" : "Apart", size.mount == FloatSize.Pylon ? "Length of the pylon along the float" : "Distance between the two struts", ref size.gap, .1f, Mathf.Max(.2f, .6f * size.length), .1f, .05f, "m");
                }
                changed |= Share(ref y, "Forward", "Where the float is held, ahead of its step, in percent of its length", ref size.place, -35, 35);
                float third = Inner / 3;
                bool on = GUI.Toggle(new Rect(Pad, y, third, 25), size.rudder, new GUIContent("Water rudder", "Steers on the water with the yaw keys"));
                if (on != size.rudder) { size.rudder = on; changed = true; }
                on = GUI.Toggle(new Rect(Pad + third, y, third, 25), size.bars, new GUIContent("Cross bars", "Bars to the float on the other side"));
                if (on != size.bars) { size.bars = on; changed = true; }
                on = GUI.Toggle(new Rect(Pad + 2 * third, y, third, 25), target.level, new GUIContent("Hangs level", "Straight on the craft, however the surface slopes"));
                if (on != target.level) { target.level = on; changed = true; }
            }
            else if (group == 3)
            {
                now = Choose(y, size.fold, new[] { "Stays", "Outwards", "Inwards", "Up" }, new[] { "It does not fold", "Swings out about the top of its struts, and can become the wing's tip", "Swings in, under the wing", "Drawn straight up against the craft. The struts need room above them" });
                if (now != size.fold) { size.fold = now; changed = true; if (now == FloatSize.Stays) { target.folded = false; target.far = 0; } }
                y += Row;
                if (size.fold == FloatSize.Out || size.fold == FloatSize.In) changed |= Number(ref y, "Swings", "How far it turns", ref size.turn, 30, 180, 10, 1, "\u00b0");
                if (size.fold != FloatSize.Stays)
                {
                    float seconds = target.seconds;
                    if (Number(ref y, "Takes", "Time to fold", ref seconds, 2, 30, 1, 1, "s")) { target.seconds = seconds; changed = true; }
                    if (ProfileEditor.Button(Pad, y, Inner / 2 - 2, target.folded ? "Lower" : "Fold", "Try it here. The craft starts as you leave it")) target.FoldEvent();
                }
            }
            y = rows + 7 * Row + 2;

            // the craft on its floats
            bool known = which >= 0 && weight > 0;
            string text = !known ? "Attach it to see how the craft floats" : (lift < weight * Least ? "<color=#ff7755>" : "") + "Craft " + weight.ToString("0.0#", ProfileEditor.Plain) + " t, floats lift " + lift.ToString("0.0#", ProfileEditor.Plain) + " t"
                + (lift < weight ? ": it sinks</color>" : lift < weight * Least ? ": too little to spare</color>" : "");
            GUI.Label(new Rect(Pad, y, Inner, 25), new GUIContent(text, "Real floats lift about 1.8 times the craft's weight"));
            y += 24;
            GUI.Label(new Rect(Pad, y, Inner, 25), !known ? "" : "Centre of mass " + Mathf.Abs(ahead).ToString("0.00", ProfileEditor.Plain) + " m " + (ahead >= 0 ? "ahead of" : "behind") + " the step" + (Good ? "" : ahead < 0 ? ": it will not hold its nose down" : ": the nose will not come up"));
            y += Row;
            GUI.enabled = known;
            if (ProfileEditor.Button(Pad, y, Inner / 2 - 2, "Size for this craft", "Makes the craft's floats larger or smaller, until they lift 1.8 times its weight"))
            {
                Find();
                float by = Mathf.Pow(Reserve * weight / Mathf.Max(.001f, lift), 1 / 3f);
                foreach (KerbachProceduralFloat each in new List<KerbachProceduralFloat>(all)) { FloatSize its = each.GetSize(); its.Scale(by); each.SetSize(its); }
                ProfileEditor.typing.Clear(); listed = -1; GUI.enabled = true;
                return;
            }
            if (ProfileEditor.Button(Pad + Inner / 2 + 2, y, Inner / 2 - 2, "Step under the weight", "Moves the float along its struts, so that its step is just behind the centre of mass"))
            {
                Find();
                size.place += (Want - ahead) / size.length; changed = true;
                ProfileEditor.typing.Clear();
            }
            GUI.enabled = true;
            y += Row;
            GUI.Label(new Rect(Pad, y, Inner, 25), GUI.tooltip != "" ? GUI.tooltip : hint != "" ? hint : "Pull the squares in the drawing, or set the numbers.");
            if (changed) { target.SetSize(size); listed = Mathf.Min(listed, Time.realtimeSinceStartup - .4f); }
            GUI.DragWindow();
        }

        // the step belongs a little behind the centre of mass, more the higher that is: about 7 degrees
        static float Want { get { return .12f * Mathf.Max(.2f, above); } }
        static bool Good { get { return ahead > -.02f && ahead < .35f * Mathf.Max(.5f, above) + .05f * target.length; } }

        static int Choose(float y, int now, string[] names, string[] hints)
        {
            float width = (Inner - 4 * (names.Length - 1)) / names.Length;
            for (int i = 0; i < names.Length; i++)
                if (GUI.Toggle(new Rect(Pad + i * (width + 4), y, width, 25), now == i, new GUIContent(names[i], hints == null ? "" : hints[i]), GUI.skin.button) && now != i) return i;
            return now;
        }

        // ---- the drawing: from the side, from above and from the front, with squares to pull

        enum Grab { None, Bow, Step, Stern, Hold, Beam, Tail, Full, Chine }
        static Grab dragging; static Vector2 from; static FloatSize was; static float held;     // what is pulled, where the pointer took it, the size then, and the drawing's scale

        class Knob { public Grab what; public Vector2 at; public string hint; }

        static void Drawing(Rect all)
        {
            FloatShape shape = target.Shape; FloatSize s = shape.size;
            Rect side = new Rect(all.x, all.y, all.width, 112), plan = new Rect(all.x, all.y + 116, all.width - 124, 78), front = new Rect(all.xMax - 120, all.y + 116, 120, 78);
            float top = Mathf.Min(shape.node.z, -s.height / 2), bottom = s.height / 2 + .05f * s.length;
            float scale = Mathf.Min((side.width - 30) / (1.08f * s.length), Mathf.Min((side.height - 22) / (bottom - top), (plan.height - 16) / s.beam)), near = Mathf.Min((front.width - 20) / s.beam, (front.height - 20) / s.height);
            if (dragging != Grab.None) { if (dragging == Grab.Chine) near = held; else scale = held; }
            float middle = (top + bottom) / 2;
            System.Func<float, float, Vector2> onSide = (along, down) => new Vector2(side.center.x + along * scale, side.center.y + (down - middle) * scale);
            System.Func<float, float, Vector2> onPlan = (along, across) => new Vector2(plan.center.x + (along * scale) * plan.width / side.width, plan.center.y + across * scale);
            System.Func<float, float, Vector2> onFront = (across, down) => new Vector2(front.center.x + across * near, front.center.y + down * near);
            foreach (Rect box in new[] { side, plan, front }) GUI.Box(box, new GUIContent(""));

            Vector4 bow = shape.Cut(s.length / 2), stern = shape.Cut(-s.length / 2), main = shape.Cut(shape.stepAt + .02f);
            float full = Mathf.Lerp(shape.stepAt, s.length / 2, .8f);
            var knobs = new List<Knob>
            {
                new Knob { what = Grab.Bow, at = onSide(s.length / 2, (bow.y + bow.z) / 2), hint = "Bow: along for the length, up and down for how far it rises" },
                new Knob { what = Grab.Step, at = onSide(shape.stepAt, main.z), hint = "Step: along for its place, up and down for the height" },
                new Knob { what = Grab.Stern, at = onSide(-s.length / 2, stern.z), hint = "Stern: along for the length, up and down for how the tail rises" },
                new Knob { what = Grab.Hold, at = onSide(shape.node.y, shape.node.z), hint = "Where it is held: along to move the float under the craft, up and down for the distance" },
                new Knob { what = Grab.Beam, at = onPlan(shape.stepAt, s.beam / 2), hint = "Beam at the step" },
                new Knob { what = Grab.Tail, at = onPlan(-s.length / 2, stern.x), hint = "Width of the stern" },
                new Knob { what = Grab.Full, at = onPlan(full, shape.Cut(full).x), hint = "How full the bow is" },
                new Knob { what = Grab.Chine, at = onFront(main.x, main.w), hint = "How steep the V of the bottom is at the step" },
            };
            Event e = Event.current;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            Knob over = null; float least = 11;
            foreach (Knob k in knobs) { float d = (k.at - e.mousePosition).magnitude; if (d < least) { least = d; over = k; } }
            switch (e.GetTypeForControl(control))
            {
                case EventType.MouseDown:
                    if (e.button != 0 || !all.Contains(e.mousePosition)) break;
                    if (over != null) { dragging = over.what; from = e.mousePosition; was = target.GetSize(); held = dragging == Grab.Chine ? near : scale; GUIUtility.hotControl = control; }
                    e.Use();                                // or the window would move
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != control) break;
                    Pull(e.mousePosition - from);
                    e.Use();
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl != control) break;
                    GUIUtility.hotControl = 0; dragging = Grab.None;
                    e.Use();
                    break;
                case EventType.Repaint:
                    // from the side: outline, and the chine
                    for (int i = 0; i + 1 < shape.side.Count; i++)
                        for (int k = 0; k < 2; k++) Draw(onSide(shape.side[i][k].x, shape.side[i][k].y), onSide(shape.side[i + 1][k].x, shape.side[i + 1][k].y));
                    Draw(onSide(-s.length / 2, stern.y), onSide(-s.length / 2, stern.z)); Draw(onSide(s.length / 2, bow.y), onSide(s.length / 2, bow.z));
                    const int parts = 40;
                    for (int i = 0; i < parts; i++)
                    {
                        float a = Mathf.Lerp(-s.length / 2, s.length / 2, i / (float)parts), b = Mathf.Lerp(-s.length / 2, s.length / 2, (i + 1f) / parts);
                        Vector4 p = shape.Cut(a), q = shape.Cut(b);
                        ProfileEditor.Line(onSide(a, p.w), onSide(b, q.w), Dim, 1);
                        Draw(onPlan(a, p.x), onPlan(b, q.x)); Draw(onPlan(a, -p.x), onPlan(b, -q.x));
                    }
                    Draw(onPlan(-s.length / 2, stern.x), onPlan(-s.length / 2, -stern.x));
                    ProfileEditor.Line(onPlan(-s.length / 2, 0), onPlan(s.length / 2, 0), Dim, 1);
                    ProfileEditor.Line(onPlan(shape.stepAt, s.beam / 2), onPlan(shape.stepAt, -s.beam / 2), Yellow, 2);
                    ProfileEditor.Line(onSide(shape.stepAt, main.w), onSide(shape.stepAt, main.z), Yellow, 2);
                    // struts and rudder
                    if ((s.mount == FloatSize.Struts || s.mount == FloatSize.Pylon) && s.stand > .01f)
                    {
                        Vector2 a = onSide(shape.node.y - s.gap / 2, shape.Cut(shape.node.y - s.gap / 2).y), b = onSide(shape.node.y - s.gap / 2, shape.node.z), c = onSide(shape.node.y + s.gap / 2, shape.Cut(shape.node.y + s.gap / 2).y), d = onSide(shape.node.y + s.gap / 2, shape.node.z);
                        Draw(a, b); Draw(c, d);
                        if (s.mount == FloatSize.Pylon) Draw(b, d); else if (s.stand > .25f) Draw(a, d);
                    }
                    if (s.rudder) ProfileEditor.Line(onSide(shape.hinge.y - .018f * s.length, stern.y), onSide(shape.hinge.y - .018f * s.length, shape.bladeMiddle.z + .025f * s.length), Color.white, 3);
                    // from the front: the cut at the step
                    float round = .95f * s.deck;
                    var line = new List<Vector2> { new Vector2(0, main.z), new Vector2(main.x, main.w) };
                    for (int i = 0; i <= 8; i++) { float t = Mathf.PI / 2 * i / 8; line.Add(new Vector2(main.x * (1 - round * (1 - Mathf.Cos(t))), main.y + round * (main.w - main.y) * (1 - Mathf.Sin(t)))); }
                    line.Add(new Vector2(0, main.y));
                    for (int i = 0; i + 1 < line.Count; i++) { Draw(onFront(line[i].x, line[i].y), onFront(line[i + 1].x, line[i + 1].y)); Draw(onFront(-line[i].x, line[i].y), onFront(-line[i + 1].x, line[i + 1].y)); }
                    // the water where the craft will lie
                    if (FloatCraft.swims)
                    {
                        float z = Mathf.Clamp(-FloatCraft.under, top, bottom), y = onSide(0, z).y, y2 = Mathf.Clamp(onFront(0, z).y, front.y + 3, front.yMax - 3);
                        ProfileEditor.Line(new Vector2(side.x + 4, y), new Vector2(side.xMax - 4, y), Blue, 2); ProfileEditor.Line(new Vector2(front.x + 4, y2), new Vector2(front.xMax - 4, y2), Blue, 2);
                    }
                    foreach (Knob k in knobs) ProfileEditor.Square(k.at, k.what == dragging || dragging == Grab.None && k == over ? 5 : 4, k.what == dragging || dragging == Grab.None && k == over ? Yellow : Color.white);
                    break;
            }
            if (dragging != Grab.None) over = knobs.Find(k => k.what == dragging);
            if (over != null) hint = over.hint;
        }
        static string hint = "";
        static readonly Color Dim = new Color(1, 1, 1, .4f);
        static void Draw(Vector2 a, Vector2 b) { ProfileEditor.Line(a, b, Color.white, 1.5f); }

        // by: pixels from where it was taken. The drawing stays centred, so the float grows at both ends
        static void Pull(Vector2 by)
        {
            FloatSize s = was.Clone();
            float x = by.x / held, z = by.y / held;
            switch (dragging)
            {
                case Grab.Bow: s.length = Whole(was.length + 2 * x, .05f); s.bowRise = Whole(was.bowRise - z / (.6f * was.height), .01f); break;
                case Grab.Step: s.step = Whole(was.step - x / was.length, .005f); s.height = Whole(was.height + 2 * z, .01f); break;
                case Grab.Stern:
                    s.length = Whole(was.length - 2 * x, .05f);
                    s.tail = Whole(was.tail - Mathf.Atan(z / ((1 - was.step) * was.length)) * Mathf.Rad2Deg, .25f); break;
                case Grab.Hold:
                    s.place = Whole(was.place + x / was.length, .005f);
                    if (was.mount == FloatSize.Flush) s.sunk = Whole(was.sunk + z, .01f); else if (was.mount != FloatSize.Side) s.stand = Whole(was.stand - z, .01f); break;
                case Grab.Beam: s.beam = Whole(was.beam + 2 * z, .01f); break;
                case Grab.Tail: s.tailWidth = Whole(was.tailWidth + 2 * z / was.beam, .01f); break;
                case Grab.Full: s.bluntness = Whole(was.bluntness + z / (.12f * was.beam), .01f); break;
                case Grab.Chine: s.dead = Whole(Mathf.Atan(Mathf.Tan(was.dead * Mathf.Deg2Rad) - z / (was.beam / 2)) * Mathf.Rad2Deg, .5f); break;
            }
            ProfileEditor.typing.Clear();
            s.Tidy();
            target.SetSize(s); listed = Mathf.Min(listed, Time.realtimeSinceStartup - .4f);
        }
        static float Whole(float value, float step) { return Mathf.Round(value / step) * step; }
    }
}
