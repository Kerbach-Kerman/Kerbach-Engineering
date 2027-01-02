// The page's side of the designer window: one design in hand, undo, the visitor's own presets. page.html calls it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
#if H5
    [H5.Reflectable] [H5.Name("Designer")]
#endif
    public static class Host
    {
        static string design; static int steps;      // steps: W.changes at the last change, as a whole drag is one of them
         static readonly List<string> past = new List<string>(); static readonly Dictionary<string, string> saved = new Dictionary<string, string>();
        static readonly ShipKinds S = ShipKinds.One;
        static readonly DesignerWindow W = new DesignerWindow(1, "x") {
            family = S, now = () => design, take = t => { if (W.changes != steps) past.Add(design); steps = W.changes; design = t; return null; }, stuck = (k, v) => null, locked = p => null, undo = () => { if (past.Count == 0) return; design = past[past.Count - 1]; past.RemoveAt(past.Count - 1); steps = W.changes; },
            presets = () => saved.Keys.ToList(), save = (n, d) => saved[n] = d, delete = n => saved.Remove(n) };

        public static void Start(string first)
        {
            foreach (ShipKind k in ShipKind.All) { string key = k.Key; k.Lists(() => saved.Where(p => ShipKind.KeyOf(p.Value) == key).ToList(), () => new List<Plane>()); }
            design = first != "" && ShipKind.Of(first) != null ? first : ShipKind.All.First(k => k.Key == "sub").First; W.Open();
        }
        public static void Typing(Func<string, string, string> typed) { Ui.Typed = typed; }
        public static void Preset(string name, string line) { if (line == null) saved.Remove(name); else saved[name] = line; }
        public static string[][] Presets() { return saved.Select(p => new[] { p.Key, p.Value }).ToArray(); }
        public static string Design() { return design; }
        public static string Kind() { return ShipKind.KeyOf(design); }
        public static bool IsOpen() { return W.open; }
        public static void Open() { W.Open(); }
        /// <summary>The buttons over the window: another kind of ship, and its list of real ones.</summary>
        public static void Show(string kind) { string to = S.Set(design, "kind", "of:" + kind); if (to != design) { past.Add(design); design = to; W.changes++; steps = W.changes; } W.tab = "real"; W.Open(); }

        /// <summary>kind: down, drag, up, wheel. The window is run once with it, and what was clicked is done.</summary>
        public static void Pointer(string kind, double x, double y, double wheel, double seconds)
        {
            Time.realtimeSinceStartup = (float)seconds; Ui.mouse = new Vector2((float)x, (float)y); Ui.wheel = (float)wheel;
            if (kind == "down") { Ui.pressed = Ui.mouse; Input.down = true; }
            Ui.type = kind == "down" ? EventType.MouseDown : kind == "drag" ? EventType.MouseDrag : kind == "up" ? EventType.MouseUp : EventType.Wheel;
            W.Draw(); if (kind == "up") { Input.down = false; Ui.hot = -1; } W.Update();
        }
        /// <summary>The drawing orders. Twice, because rows that scroll learn their height from the pass before.</summary>
        public static object[][] Draw(double seconds)
        {
            Time.realtimeSinceStartup = (float)seconds; Time.frameCount++; for (int i = 0; i < 2; i++) { Ui.ops = new List<object[]>(); Ui.type = EventType.Repaint; GUI.color = Color.white; GUI.enabled = true; W.Draw(); W.Update(); }
            return Ui.ops.ToArray();
        }
        /// <summary>A slider or scroll bar is in hand.</summary>
        public static bool Held() { return Ui.hot >= 0; }
        /// <summary>True while a damage test plays: the page must draw again.</summary>
        public static bool Moves(double seconds) { Time.realtimeSinceStartup = (float)seconds; int was = S.Seen; Time.realtimeSinceStartup += .2f; bool moves = S.Seen != was; Time.realtimeSinceStartup -= .2f; return moves; }

        static string Num(double v) { return double.IsNaN(v) || double.IsInfinity(v) ? v.ToString(CultureInfo.InvariantCulture) : v.ToString("0.###", CultureInfo.InvariantCulture); }
        /// <summary>Everything the window would say about a design, to compare the browser with .NET.</summary>
        public static string Tell(string d)
        {
            var o = new List<string> { S.Name(d) }; foreach (Dial f in S.Figures(d)) o.Add(f.title + "=" + (f.text ?? Num(Math.Round(f.value, 2)) + f.unit));
            foreach (DesignTab t in S.Tabs(d)) foreach (Row r in t.rows) o.Add(t.id + "|" + r.key + "|" + r.title + "|" + r.text + "|" + r.below + "|" + (r.key == null ? "" : S.Get(d, r.key)) + "|" + (r.options == null ? "" : string.Join(";", r.options.Select(x => x.value + "," + x.title + "," + x.hint + "," + x.off).ToArray())));
            foreach (Trouble t in S.Troubles(d)) o.Add("fault " + t.title + "|" + t.text + "|" + string.Join(";", t.cures.Select(c => string.Join(",", c)).ToArray()));
            foreach (RoomBar b in S.Bars(d)) o.Add(b.title + " " + b.say + " " + Num(Math.Round(b.mark, 2)) + " " + string.Join(",", b.use.Select(u => Num(Math.Round(u, 1))).ToArray()));
            foreach (string tab in new[] { "hull", "dmg" }) { S.Show(tab); Sketch s = S.Draw(d); double sum = 0; foreach (SketchView v in new[] { s.side, s.front }) foreach (Piece p in v.pieces) foreach (Vector2[] l in p.outlines) foreach (Vector2 q in l) sum += Math.Abs(q.x) + Math.Abs(q.y); o.Add("drawing " + tab + " " + s.side.pieces.Count + " " + s.front.pieces.Count + " " + Math.Round(sum / 100)); }
            return string.Join("\n", o.ToArray());
        }
        /// <summary>Real ships of all kinds, then mixed ones: every option of every tab and both ends and the middle of every slider; and the damage test.</summary>
        public static string[] Samples()
        {
            var all = new List<string>(); foreach (ShipKind k in ShipKind.All) { Row real = k.Family.Tabs(k.First)[0].rows.First(r => r.search); var real5 = new List<string>(); foreach (Option o in real.options) { all.Add(o.value); real5.Add(o.value); }
                for (int n = 0; n < real5.Count; n += 4) { string at = real5[n]; foreach (DesignTab t in S.Tabs(at)) { if (t.id == "real" || t.id == "dmg") continue; foreach (Row r in t.rows) { if (r.most > r.least) foreach (double f in new[] { 0, .37, .5, 1 }) all.Add(S.Set(at, r.key, Num(Math.Round((r.least + f * (r.most - r.least)) / r.step) * r.step))); else if (r.options != null) foreach (Option o in r.options) if (o.off == null && r.key != "craftin") all.Add(S.Set(at, r.key, o.value)); } } } }
            return all.Distinct().ToArray();
        }
        /// <summary>The damage test of a submarine and a destroyer, played to its end.</summary>
        public static string Damage(string d)
        {
            S.Show("dmg"); string o = ""; var tab = S.Tabs(d).First(t => t.id == "dmg"); foreach (Row r in tab.rows.Where(x => x.options != null && x.key == "hit").ToList()) foreach (Option p in r.options.Take(2).ToList()) { S.Set(d, r.key, p.value); int last = S.Seen; for (int i = 0; i < 120; i++) { Time.realtimeSinceStartup += .1f; last = S.Seen; } o += Tell(d) + "\n"; }
            S.Set(d, "hit", "mend"); return o;
        }
    }
#if !H5
    static class Program { static void Main() { Console.OutputEncoding = new System.Text.UTF8Encoding(false); CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; Host.Start(""); var all = Host.Samples(); Console.WriteLine(all.Length); foreach (string d in all) { Console.WriteLine("## " + d); Console.WriteLine(Host.Tell(d)); } foreach (string d in all.Where(x => x.StartsWith("kind:") ).Take(25).Concat(all.Where(x => x.StartsWith("kind:dd")).Take(12)).Distinct()) { Console.WriteLine("#D " + d); Console.WriteLine(Host.Damage(d)); } } }
#endif
}
