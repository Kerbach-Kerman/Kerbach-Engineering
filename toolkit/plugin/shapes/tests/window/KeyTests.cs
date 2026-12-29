// Picks and moves corners of the fuselage's outline and nodes of the wing the way a player does, with mouse and keys, against the stand-ins in Stub.cs,
// and checks where they end up. Run by preview.sh MANAGED - keys. Also the stand-in for the wing's module.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KerbachEngineering;
using KerbachEngineering.Shapes;
using UnityEngine;
using Event = UnityEngine.Event;
using GUI = UnityEngine.GUI;

namespace KerbachEngineering
{
    public abstract class ShapeTool { public abstract bool IsOpen { get; } public abstract bool Takes(Part part); public abstract void Open(Part part); public abstract void Close(); public abstract void Draw(); }

    public class KerbachProceduralWing
    {
        public const int MaxCuts = 8;
        public const float MostSpan = 40, MostOffset = 30, MostTwist = 30;
        public Part part = new Part();
        public float span = 3, strength = 1, tankReach = .6f, TankVolume;
        public bool smooth, roundTip, oneFoil = true, tank;
        public List<WingStation> ribs;
        public float moved;                                 // how far the part went back
        public void Take(ReadyShape r) { span = r.size; smooth = r.smooth; roundTip = r.roundTip; ribs = r.ribs.ConvertAll(q => q.Clone()); }
        public int StationCount { get { return ribs.Count; } }
        public WingStation GetStation(int i) { return ribs[i].Clone(); }
        public WingShape Shape { get { var s = new WingShape { span = span, smooth = smooth, roundTip = roundTip }; foreach (WingStation r in ribs) s.stations.Add(r.Clone()); return s.Ready(); } }
        public WingBody Body { get { return Shape.Build(); } }
        public bool IsShown { get { return true; } }
        public Transform Frame { get { return part.transform; } }
        public string WeightText { get { return "0.100 t"; } }
        public void Edited() { Tidy(); }
        void Tidy() { float back = ribs[0].back; foreach (WingStation r in ribs) r.back -= back; moved += back; part.transform.position -= part.transform.up * back; }
        public void SetStation(int i, WingStation r) { ribs[i] = r.Clone(); if (oneFoil) foreach (WingStation s in ribs) s.foil = r.foil.Clone(); Tidy(); }
        public void SetStations(List<WingStation> all) { ribs = all; Tidy(); }
        public float SetStations(List<WingStation> all, float newSpan) { float shift = all[0].back; ribs = all; span = newSpan; Tidy(); return shift; }
        public int AddCut(float at) { return -1; }
        public void RemoveCut(int i) { ribs.RemoveAt(i); }
        public float Share(string n) { return 0; }
        public void SetShare(string n, float v) { }
        public string FillForEngines() { return ""; }
        public bool conform = Environment.GetEnvironmentVariable("CONFORM") == "1", HasFit = Environment.GetEnvironmentVariable("CONFORM") != null;
        public void Conform(bool on) { conform = on; }
        public void FlatRoot() { HasFit = false; }
    }
}

static class KeyTests
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Static;
    static int checks, faults;
    static Type editor; static Action draw;

    static T Get<T>(string name) { FieldInfo f = editor.GetField(name, F); return (T)(f != null ? f.GetValue(null) : editor.GetProperty(name, F).GetValue(null, null)); }
    static void Call(string name, params object[] with) { editor.GetMethod(name, F).Invoke(null, with); }
    static void Check(bool good, string what) { checks++; if (!good) { faults++; Console.Error.WriteLine("FAULT: " + what); } }
    static void Near(Vector2 a, Vector2 b, string what, float by = .002f) { Check((a - b).magnitude < by, what + ": " + a.ToString("F4") + " instead of " + b.ToString("F4")); }

    static void Send(EventType type, int button = 0) { Event.current.type = type; Event.current.button = button; draw(); }
    static void Frame() { Time.frameCount++; Send(EventType.Layout); Send(EventType.Layout); Send(EventType.Repaint); Input.pressed.Clear(); }
    // the pointer to a place in the window, in its units
    static void At(Vector2 p)
    {
        Rect w = Get<Rect>("window"); int id = editor == typeof(ProfileEditor) ? 0x4B455348 : 0x4B455749;
        Pixels((w.position + p * Resize.Of(id, w)) * Scaled.Whole);
    }
    static void Pixels(Vector2 m) { Event.current.mousePosition = m; Input.mousePosition = new Vector3(m.x, UnityEngine.Screen.height - m.y, 0); }
    static void Down() { Frame(); Input.down = true; Send(EventType.MouseDown); }
    static void Up() { Send(EventType.MouseUp); Input.down = false; Frame(); }
    static void Click(Vector2 p, bool ctrl = false) { if (ctrl) Input.keys.Add(KeyCode.LeftControl); At(p); Down(); Up(); Input.keys.Clear(); }
    static void Drag(Vector2 from, Vector2 to) { At(from); Down(); for (int i = 1; i <= 4; i++) { At(from + (to - from) * i / 4); Send(EventType.MouseDrag); Frame(); } Up(); }
    static void Key(KeyCode key) { Frame(); Input.pressed.Add(key); Input.keys.Add(key); Frame(); Input.keys.Clear(); }
    // a click that ends or drops a move; Unity sends the window a mouse button event in the same frame
    static void Finish(int button = 0) { Time.frameCount++; Input.clicked = button; Send(EventType.Layout); Send(EventType.MouseDown, button); Input.clicked = -1; Send(EventType.MouseUp, button); Frame(); }

    // ---- fuselage

    static readonly Rect Canvas = new Rect(12, 234, 332, 388);
    static Station Now { get { return Get<Station>("current"); } }
    static Vector2 Spot(Vector2 metres) { return Canvas.center + metres * Get<float>("canvasScale"); }
    static Vector2 Corner(int i) { return Spot(Now.Corner(i)); }
    static string Picks { get { return string.Join(" ", Get<HashSet<int>>("picked").OrderBy(i => i).Select(i => i.ToString()).ToArray()); } }

    static void Fuselage(KerbachProceduralFuselage part)
    {
        editor = typeof(ProfileEditor); draw = ProfileEditor.Draw;
        Action fresh = () =>
        {
            part.s = SectionSize.Simple(4, new Station { width = 2, height = 2, outline = Outline.Parse("0,-1,0 1,-1,0 1,1,0 0,1,0") }, new Station { width = 2, height = 2, outline = Outline.Box(1) });
            part.length = 4;
            Call("Show", 0); At(new Vector2(5, 5)); Frame(); Frame();
        };
        fresh();
        Drag(Corner(1), Spot(new Vector2(1.5f, -1)));
        Near(Now.Corner(1), new Vector2(1.5f, -1), "a corner dragged past the width");
        Near(Now.Corner(2), new Vector2(1, 1), "the corner below it stays"); Near(new Vector2(Now.width, Now.height), new Vector2(2, 2), "width and height stay");
        Station again = Station.Parse(Now.ToString()); Near(again.Corner(1), new Vector2(1.5f, -1), "saved and read again");
        Frame(); Near(new Vector2(Now.Wide, Now.Tall), new Vector2(1.5f, 1), "how far it really reaches");

        fresh();
        Click(Corner(1)); Check(Picks == "1", "a click picks one, not " + Picks);
        Click(Corner(2), true); Check(Picks == "1 2", "Ctrl+click picks another, not " + Picks);
        Drag(Corner(1), Corner(1) + new Vector2(.25f, -.25f) * Get<float>("canvasScale"));
        Near(Now.Corner(1), new Vector2(1.25f, -1.25f), "two dragged: the first"); Near(Now.Corner(2), new Vector2(1.25f, .75f), "two dragged: the second");
        Check(Picks == "1 2", "both stay picked");
        Click(Corner(1)); Check(Picks == "1", "a plain click leaves one, not " + Picks);
        Click(Corner(1), true); Check(Picks == "", "Ctrl+click takes it out again");

        fresh();
        Drag(Spot(new Vector2(.5f, -1.15f)), Spot(new Vector2(1.15f, 1.15f))); Check(Picks == "1 2", "the box picks two, not " + Picks);
        At(Spot(new Vector2(1, 0))); Key(KeyCode.S); Check(ProfileEditor.IsMoving, "S begins");
        At(Spot(new Vector2(1.5f, 0))); Frame(); Near(Now.Corner(1), new Vector2(1.5f, -1.5f), "S: 1.5 times"); Near(Now.Corner(2), new Vector2(1.5f, 1.5f), "S: 1.5 times, the other");
        Key(KeyCode.X); Near(Now.Corner(1), new Vector2(1.5f, -1), "S then X: only sideways"); Key(KeyCode.Y); Near(Now.Corner(1), new Vector2(1, -1.5f), "S then Y: only up and down");
        Finish(1); Near(Now.Corner(1), new Vector2(1, -1), "a right click takes it back"); Check(!ProfileEditor.IsMoving && Now.outline.points.Count == 4, "and removes no corner");
        Key(KeyCode.G); At(Spot(new Vector2(1.5f, .25f))); Frame(); Frame();
        Near(Now.Corner(2), new Vector2(1, 1.25f), "G moves only by how far the pointer went");
        Finish(); Near(Now.Corner(1), new Vector2(1, -.75f), "a click ends it"); Check(Picks == "1 2" && !ProfileEditor.IsMoving, "and picks nothing else, not " + Picks);

        fresh();
        Click(Corner(1)); Click(Corner(2), true); At(Spot(new Vector2(1.5f, 0))); Key(KeyCode.R);
        At(Spot(new Vector2(1, .5f))); Frame(); Near(Now.Corner(1), new Vector2(2, 0), "R: a quarter turn"); Near(Now.Corner(2), new Vector2(0, 0), "R: the other");
        Key(KeyCode.Escape); Near(Now.Corner(1), new Vector2(1, -1), "Esc takes it back");
        Key(KeyCode.UpArrow); Near(Now.Corner(1), new Vector2(1, -1.025f), "arrow up"); Input.shift = true; Key(KeyCode.RightArrow); Input.shift = false; Near(Now.Corner(2), new Vector2(1.005f, .975f), "Shift and arrow right");
        GUIUtility.keyboardControl = 5; Key(KeyCode.UpArrow); Key(KeyCode.S); Check(!ProfileEditor.IsMoving, "no keys while a number is typed"); Near(Now.Corner(1), new Vector2(1.005f, -1.025f), "nor arrows"); GUIUtility.keyboardControl = 0;
        Rect w = Get<Rect>("window"); Pixels((w.position + w.size + new Vector2(60, 60)) * Scaled.Whole); Key(KeyCode.G); Check(!ProfileEditor.IsMoving, "no keys away from the window");
        At(Canvas.center); Input.keys.Add(KeyCode.LeftControl); Key(KeyCode.A); Input.keys.Clear(); Check(Picks == "0 1 2 3", "Ctrl+A picks all, not " + Picks);
        Key(KeyCode.G); At(Canvas.center + new Vector2(.5f, 0) * Get<float>("canvasScale")); Frame(); Check(Now.outline.points[0].x == 0 && Now.outline.points[3].x == 0, "the two on the middle line stay on it"); Key(KeyCode.Return);
        Near(Now.Corner(1), new Vector2(1.505f, -1.025f), "Enter ends it");
        Key(KeyCode.Escape); Check(Picks == "", "Esc picks none"); Click(Corner(2)); Key(KeyCode.Delete); Check(Now.outline.points.Count == 3, "Delete removes one");
        Click(Corner(1)); Key(KeyCode.Delete); Check(Now.outline.points.Count == 3, "but three stay");
        Click(Corner(1)); Key(KeyCode.G); At(Spot(new Vector2(40, 0))); Frame(); Key(KeyCode.Return); Check(Now.Wide <= Station.Most + .001f, "no farther than " + Station.Most + " m");
        Frame(); Check(Canvas.Contains(Corner(1)), "the picture shows it again afterwards");

        // on the part: a ball with Ctrl, then S with the pointer on a ball
        fresh(); part.part.transform.position = Vector3.zero;
        At(new Vector2(5, 5)); Frame();
        Func<int, Vector2> ball = corner => { foreach (object h in Get<System.Collections.IEnumerable>("shown")) { Type t = h.GetType(); if (t.GetField("what").GetValue(h).ToString() == "Corner" && (int)t.GetField("corner").GetValue(h) == corner && (int)t.GetField("hand").GetValue(h) == 1) return (Vector2)t.GetField("at").GetValue(h) * Scaled.Whole; } return new Vector2(-1, -1); };
        w = Get<Rect>("window");
        Pixels(ball(1)); Down(); Up(); Input.keys.Add(KeyCode.LeftControl); Pixels(ball(2)); Down(); Up(); Input.keys.Clear(); Check(Picks == "1 2", "balls on the part: picks " + Picks);
        Pixels(ball(2)); Frame(); Key(KeyCode.G); Check(ProfileEditor.IsMoving, "G on the part");
        Pixels(ball(2) + new Vector2(0, 60)); Frame(); Frame(); Vector2 a = Now.Corner(1), b = Now.Corner(2); Near(b - a, new Vector2(0, 2), "both move alike on the part", .011f); Check((a - new Vector2(1, -1)).magnitude > .1f, "and they do move: " + a);
        Key(KeyCode.Escape); Near(Now.Corner(1), new Vector2(1, -1), "Esc on the part");
        Pixels(ball(1)); Down(); Pixels(ball(1) + new Vector2(0, -60)); Frame(); Frame(); a = Now.Corner(1); b = Now.Corner(2); Near(b - a, new Vector2(0, 2), "a dragged ball takes the other along", .011f); Check((a - new Vector2(1, -1)).magnitude > .1f, "and it moves: " + a); Input.down = false; Frame();
        ProfileEditor.Close();
    }

    // ---- wing

    static KerbachProceduralWing wing;
    static void MakeWing()
    {
        editor = typeof(WingEditor); draw = WingEditor.Draw;
        Airfoil foil = Airfoil.Naca("2412");
        wing = new KerbachProceduralWing();
        Func<float, float, float, WingStation> rib = (at, chord, back) => new WingStation { at = at, chord = chord, back = back, foil = foil.Clone(), thickness = .12f };
        wing.ribs = new List<WingStation> { rib(0, 2, 0), rib(.5f, 1.5f, .1f), rib(1, 1, .2f) }; wing.span = 4;
        wing.part.transform.up = Vector3.up; wing.part.transform.right = Vector3.right; wing.part.transform.forward = Vector3.forward;
        wing.part.Modules.m = wing; wing.part.craftID = 77;
        EditorLogic.fetch.ship.parts.Clear();
        WingEditor.Open(wing);
        editor.GetField("small", F).SetValue(null, false);
        Call("Show", 0, false); At(new Vector2(5, 5)); Frame(); Frame();
    }
    static Vector2 Edge(int code) { WingStation r = wing.ribs[code / 2]; return Plan(new Vector2(r.at * wing.span, code % 2 == 0 ? r.Front : r.Rear)); }
    static Vector2 Plan(Vector2 p) { return Get<Vector2>("planFrom") + new Vector2(p.x, -p.y) * Get<float>("planScale"); }
    static Vector2 Foil(int code) { Airfoil f = Get<WingStation>("current").foil; Vector2 p = (code % 2 == 0 ? f.top : f.bottom).nodes[code / 2]; return new Vector2(200, 455) + new Vector2((p.x - .5f), -p.y) * Get<float>("foilScale"); }
    static float Out(int i) { return wing.ribs[i].at * wing.span; }

    static void Wing()
    {
        MakeWing();
        float scale = Get<float>("planScale");
        Drag(Edge(4), Edge(4) + new Vector2(1, 0) * scale);
        Near(new Vector2(wing.span, Out(1)), new Vector2(5, 2), "the tip pulled out leaves the other rib where it is"); Near(new Vector2(wing.ribs[2].chord, wing.ribs[2].back), new Vector2(1, .2f), "and keeps its chord");
        MakeWing(); scale = Get<float>("planScale");
        Click(Edge(2)); Click(Edge(4), true); Check(Picks == "2 4", "two leading edge nodes, not " + Picks);
        Drag(Edge(2), Edge(2) + new Vector2(0, -.5f) * scale);
        Near(new Vector2(wing.ribs[1].Front, wing.ribs[2].Front), new Vector2(1.15f, .8f), "both forward"); Near(new Vector2(wing.ribs[1].Rear, wing.ribs[2].Rear), new Vector2(-.85f, -.7f), "the trailing edge stays");
        MakeWing(); scale = Get<float>("planScale");
        Click(Edge(0)); Vector2 rear = Edge(3); Drag(Edge(0), Edge(0) + new Vector2(0, -.5f) * scale);
        Near(new Vector2(wing.ribs[0].chord, wing.moved), new Vector2(2.5f, -.25f), "the root's leading edge: chord, and the part goes along"); Near(new Vector2(wing.ribs[1].Front - wing.moved, wing.ribs[1].Rear - wing.moved), new Vector2(.65f, -.85f), "the next rib stays in its place on the craft");
        MakeWing(); scale = Get<float>("planScale");
        At(new Vector2(380, 150)); Input.keys.Add(KeyCode.LeftControl); Key(KeyCode.A); Input.keys.Clear(); Check(Picks == "0 1 2 3 4 5", "Ctrl+A: " + Picks);
        At(Plan(new Vector2(4, 0))); Key(KeyCode.S); At(Plan(new Vector2(8, 0))); Frame(); Frame(); Key(KeyCode.Return);
        Near(new Vector2(wing.span, Out(1)), new Vector2(wing.ribs[0].chord * 2, wing.ribs[0].chord), "S with the root scales it all from the root", .01f); Check(wing.span > 5, "S scaled it to " + wing.span);
        MakeWing(); scale = Get<float>("planScale");
        Drag(Plan(new Vector2(1.5f, 1.1f)), Plan(new Vector2(2.5f, -1.05f))); Check(Picks == "2 3", "the box picks a whole rib, not " + Picks); Check(Get<int>("station") == 1, "and shows it");
        Key(KeyCode.G); At(Plan(new Vector2(12, -1.05f))); Frame(); Frame(); Check(Out(1) < wing.span && Out(1) > 3.9f && Mathf.Abs(wing.span - 4) < .001f, "no rib passes the tip: " + Out(1)); Finish(1);
        Near(new Vector2(Out(1), wing.ribs[1].back), new Vector2(2, .1f), "a right click takes it back"); Check(wing.ribs.Count == 3, "and removes no rib");
        At(new Vector2(380, 150)); Key(KeyCode.Delete); Check(wing.ribs.Count == 2, "Delete takes the rib out");

        // the airfoil
        MakeWing();
        string name = Get<WingStation>("current").foil.name; int n = Get<WingStation>("current").foil.top.nodes.Count;
        Click(Foil(4)); Click(Foil(6), true); Check(Picks == "4 6", "two nodes of the airfoil, not " + Picks);
        Vector2 p4 = Get<WingStation>("current").foil.top.nodes[2], p6 = Get<WingStation>("current").foil.top.nodes[3];
        At(Foil(4)); Key(KeyCode.G); At(Foil(4) + new Vector2(0, -.3f) * Get<float>("foilScale")); Frame(); Frame();
        Airfoil now = Get<WingStation>("current").foil; Near(now.top.nodes[2] - p4, new Vector2(0, .3f), "a node past the picture's old limit"); Near(now.top.nodes[3] - p6, new Vector2(0, .3f), "and the other");
        Key(KeyCode.Escape); Check(Get<WingStation>("current").foil.name == name && Mathf.Abs(Get<WingStation>("current").thickness - .12f) < .001f, "Esc brings back the airfoil and its name: " + Get<WingStation>("current").foil.name);
        Drag(Foil(4), Foil(4) + new Vector2(0, -20)); Near(Get<WingStation>("current").foil.top.nodes[3] - p6, new Vector2(0, 20 / 340f), "dragged together", .003f);
        Click(Foil(6)); Check(Picks == "6", "one again: " + Picks); Key(KeyCode.Delete); Check(Get<WingStation>("current").foil.top.nodes.Count == n - 1, "Delete takes a node out");
        // the last rib is picked, and every ready-made wing is taken with fewer or more ribs than that
        MakeWing(); ReadyWindow.Toggle(true, 0x4B455749, Get<Rect>("window"));
        var list = (List<ReadyShape>)typeof(ReadyWindow).GetField("all", F).GetValue(null);
        foreach (ReadyShape shape in list.FindAll(s => s.isWing))
        {
            Call("Show", wing.StationCount - 1, false);
            typeof(ReadyWindow).GetField("clicked", F).SetValue(null, shape); Frame(); Frame();
            Check(wing.span == shape.size && wing.StationCount == shape.ribs.Count && Get<int>("station") == 0, shape.title + " taken from the list");
        }
        Check(ReadyWindow.IsOpen(true), "the list stays open");
        WingEditor.Close();
        Check(!ReadyWindow.IsOpen(true), "the list closes with the Shape window");
    }

    public static int Run(KerbachProceduralFuselage part)
    {
        var said = Console.Out; Console.SetOut(System.IO.TextWriter.Null);
        try { Fuselage(part); Wing(); } catch (Exception e) { faults++; Console.Error.WriteLine(e.InnerException ?? e); }
        Console.SetOut(said);
        Console.WriteLine(faults == 0 ? checks + " checks of picks and keys passed" : faults + " of " + checks + " checks of picks and keys failed");
        return faults == 0 ? 0 : 1;
    }

    public static void DrawWing()
    {
        var said = Console.Out; Console.SetOut(System.IO.TextWriter.Null);
        MakeWing(); Click(Edge(2)); Click(Edge(4), true); At(new Vector2(5, 5));
        if (Environment.GetEnvironmentVariable("READY") != null) ReadyWindow.Toggle(true, 0x4B455749, Get<Rect>("window"));
        Frame();
        Console.SetOut(said); GUI.skin = WindowStyle.Skin; WindowStyle.Skin.Write(); Send(EventType.Repaint);
    }
}
