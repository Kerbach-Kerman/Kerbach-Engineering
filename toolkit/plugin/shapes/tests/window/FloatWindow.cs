// The float's window without KSP: draws it (preview.sh with FLOAT set) and pulls every square of its drawing (preview.sh MANAGED - keys). The stand-ins for the
// module and for the craft on its floats are here too.
using System;
using System.Collections.Generic;
using System.Reflection;
using KerbachEngineering;
using KerbachEngineering.Shapes;
using KerbachEngineering.Water;
using UnityEngine;
using Event = UnityEngine.Event;
using GUI = UnityEngine.GUI;
using Screen = UnityEngine.Screen;

namespace KerbachEngineering
{
    public class KerbachProceduralFloat
    {
        public Part part = new Part(); public string preset = "Light, pair"; public bool level = true, folded; public float far, seconds = 8, length = 5;
        FloatSize size = new FloatSize(); FloatShape shape;
        public FloatSize GetSize() { return size.Clone(); }
        public void SetSize(FloatSize s) { s.Tidy(); size = s; shape = null; length = s.length; }
        public void SetPreset(FloatPreset p) { preset = p.name; SetSize(p.size.Clone()); }
        public FloatShape Shape { get { return shape ?? (shape = new FloatShape(size)); } }
        public WaterHull Hull { get { return Shape.water; } }
        public string weightText { get { return ((Shape.hullArea + Shape.strutArea) * .009f * (size.fold == 0 ? 1 : 1.25f)).ToString("F3") + " t"; } }
        public void FoldEvent() { folded = !folded; }
        public void Landed() { }
    }

    static class FloatCraft
    {
        public static readonly List<KerbachProceduralFloat> all = new List<KerbachProceduralFloat>(), every = new List<KerbachProceduralFloat>();
        public static float weight = 1, lift = 1.9f, under, ahead = .12f, above = 2;
        public static bool swims = true;
        // two of them carry a craft of a little over half their volume
        public static void Look(KerbachProceduralFloat target)
        {
            if (target == null) return;
            lift = 2 * target.Hull.volume; weight = lift / 1.8f;
            var f = new WaterForce(); float low = -3, high = 3;
            for (int i = 0; i < 20; i++) { float h = (low + high) / 2; target.Hull.Push(new WaterState { up = Vector3.back, height = h, gravity = 9.81f, density = 1, step = .02f, mass = 1 }, f); if (f.volume > weight / 2) low = h; else high = h; }
            under = -low;
        }
    }
}

static class FloatWindow
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Static;
    static KerbachProceduralFloat part;
    static void Set(string n, object v) { typeof(FloatEditor).GetField(n, F).SetValue(null, v); }
    static void Send(EventType k, Vector2 at) { Event.current.mousePosition = at; Input.mousePosition = new Vector3(at.x, Screen.height - at.y, 0); Event.current.type = k; Event.current.button = 0; FloatEditor.Draw(); }

    static void Make()
    {
        part = new KerbachProceduralFloat(); part.part.Modules.m = part; part.part.craftID = 88;
        part.SetPreset(FloatPreset.All.Find(p => p.name == (Environment.GetEnvironmentVariable("PRESET") ?? "Fighter, pair")));
        FloatCraft.all.Clear(); FloatCraft.all.Add(part);
        FloatEditor.Open(part); Set("group", int.Parse(Environment.GetEnvironmentVariable("FLOAT") ?? "0"));
    }

    public static void Draw()
    {
        var said = Console.Out; Console.SetOut(System.IO.TextWriter.Null);
        Make(); Send(EventType.Layout, new Vector2(5, 5)); Send(EventType.Repaint, new Vector2(5, 5));
        Console.SetOut(said); GUI.skin = WindowStyle.Skin; WindowStyle.Skin.Write(); Send(EventType.Repaint, new Vector2(5, 5));
    }

    /// <summary>Pulls each square and looks whether its number moved the right way. The pulling itself is Pull(), whose places come from Drawing().</summary>
    public static int Run()
    {
        var said = Console.Out; Console.SetOut(System.IO.TextWriter.Null); int bad = 0, done = 0; string words = "";
        var grab = typeof(FloatEditor).GetNestedType("Grab", F);
        var tries = new Dictionary<string, Func<FloatSize, FloatSize, bool>> {
            { "Bow", (a, b) => b.length > a.length && b.bowRise < a.bowRise }, { "Step", (a, b) => b.step < a.step && b.height > a.height }, { "Stern", (a, b) => b.length < a.length && b.tail < a.tail },
            { "Hold", (a, b) => b.place > a.place && b.stand < a.stand }, { "Beam", (a, b) => b.beam > a.beam }, { "Tail", (a, b) => b.tailWidth > a.tailWidth }, { "Full", (a, b) => b.bluntness > a.bluntness }, { "Chine", (a, b) => b.dead < a.dead } };
        foreach (var t in tries)
        {
            Make(); FloatSize before = part.GetSize();
            Set("dragging", Enum.Parse(grab, t.Key)); Set("was", before.Clone()); Set("held", 50f);
            typeof(FloatEditor).GetMethod("Pull", F).Invoke(null, new object[] { new Vector2(6, 4) });
            Set("dragging", Enum.Parse(grab, "None")); done++;
            if (!t.Value(before, part.GetSize())) { bad++; words += " " + t.Key; }
        }
        // and with the mouse: some place in the window must take the beam and widen it
        bool widened = false; Make(); Send(EventType.Layout, new Vector2(5, 5)); float beam = part.GetSize().beam;
        var window = (Rect)typeof(FloatEditor).GetField("window", F).GetValue(null);
        for (float y = window.y + 150; y < window.yMax && !widened; y += 8) for (float x = window.x + 10; x < window.xMax && !widened; x += 8)
        {
            Vector2 at = new Vector2(x, y) * Scaled.Whole;
            Send(EventType.MouseDown, at);
            if (typeof(FloatEditor).GetField("dragging", F).GetValue(null).ToString() == "Beam") { Send(EventType.MouseDrag, at + new Vector2(0, 20)); widened = part.GetSize().beam > beam + .02f; }
            Send(EventType.MouseUp, at);
        }
        if (!widened) { bad++; words += " mouse"; }
        FloatEditor.Close(); Console.SetOut(said);
        Console.WriteLine(bad == 0 ? done + 1 + " checks of the float's drawing passed" : "the float's drawing fails at" + words);
        return bad;
    }
}
