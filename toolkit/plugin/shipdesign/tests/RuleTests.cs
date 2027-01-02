// Compares ShipDesign.cs and ShipDamage.cs with the mock-up (reference.js), figure for figure, and reads back what it saves.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Design;

static class RuleTests
{
    static int designs, figures, wrong; static readonly CultureInfo C = CultureInfo.InvariantCulture;
    static double D(string s) { return s == "inf" ? double.PositiveInfinity : double.Parse(s, C); }
    static void Same(string what, double a, double b) { figures++; if (a == b || Math.Abs(a - b) <= 1e-6 * Math.Max(1, Math.Abs(b))) return; if (wrong++ < 20) Console.WriteLine("WRONG  design " + designs + ", " + what + ": " + a + ", the mock-up " + b); }
    static void Text(string what, string a, string b) { figures++; if (a == b) return; if (wrong++ < 20) Console.WriteLine("WRONG  design " + designs + ", " + what + ": " + a + "\n       the mock-up " + b); }
    static int Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE");     // a PC that writes 1,5
        foreach (string line in File.ReadAllLines(args[0]))
        {
            string[] w = line.Split('|'); designs++; ShipDesign d = ShipDesign.Parse(w[0]); ShipFigures r = d.Figures();
            foreach (string one in w[1].Split(',')) { string[] p = one.Split(' '); object v = typeof(ShipFigures).GetField(p[0]).GetValue(r); Same(p[0], Convert.ToDouble(v), D(p[1])); }
            Text("faults", string.Join(" ", d.Faults(r).Select(f => f.tab + "/" + string.Join("/", f.cures.Where(c => c[1] != "lf").Select(c => c[1] == "craft" ? "craft" : c[1] == "group" ? "group=" + double.Parse(c[2], C).ToString("0.000000", C) : c[1] + "=" + c[2]).ToArray())).ToArray()), w[2]);
            var hits = w[3].Split(' ').Select(h => h.Split(',')).Select(h => new ShipHit { at = D(h[0]), side = int.Parse(h[1]), bomb = h[2] != "t", pierces = h[2] == "ap" }).ToList(); double[] after = { 0, 30, 400, double.PositiveInfinity }; string[] states = w[4].Split(' ');
            for (int i = 0; i < 4; i++) { ShipState a = d.Afloat(r, hits, after[i]); string[] q = states[i].Split(','); var mine = new[] { a.w, a.list, a.trim, a.edge, a.hp, a.fire, a.kn, a.burnt }; for (int k = 0; k < 8; k++) Same("damage figure " + k + " after " + after[i], mine[k], D(q[k])); Text("end", a.lost == "" ? "-" : a.lost.Replace(' ', '_'), q[8]); }
            double lost; bool saved; List<ShipLesson> L = d.Lessons(hits, out lost, out saved); int cut = w[5].IndexOf(' '); Same("lost after", lost, D(w[5].Substring(0, cut))); Text("lessons", string.Join(" ", L.Select(c => c.key + "=" + c.value).ToArray()), w[5].Substring(cut + 1));
            string saves = d.ToString(); Text("saved and read", ShipDesign.Parse(saves).ToString(), saves); if (saves.Contains("=")) Text("sign in the saved line", "=", "");
        }
        // anything typed into a file gives a ship, not a crash
        var rnd = new Random(3); string[] odd = { "-5", "0", "1e9", "NaN", "abc", "", "1,5", "999999", "a;b;c", "x;1;1;1;1;1" }; var keys = typeof(ShipDesign).GetFields().Where(f => !f.IsStatic).Select(f => f.Name).ToArray();
        for (int i = 0; i < 2000; i++) { string s = string.Join(" ", Enumerable.Range(0, 8).Select(k => keys[rnd.Next(keys.Length)] + ":" + odd[rnd.Next(odd.Length)]).ToArray()); ShipDesign d = ShipDesign.Parse(s); ShipFigures r = d.Figures(); d.Faults(r); foreach (double v in new[] { r.t, r.T, r.gm, r.kn, r.lean, r.cost, r.hp, r.space }) if (double.IsNaN(v) || double.IsInfinity(v)) Text("broken figure", s, ""); }
        foreach (ShipDesign.Ready s in ShipDesign.Ships) if (ShipDesign.Parse(s.set).Faults(ShipDesign.Parse(s.set).Figures()).Count > 0) Text("ready-made ship with a fault", s.title, "");
        Console.WriteLine((wrong == 0 ? "ok     " : "WRONG  ") + designs + " designs, " + figures + " figures compared with the mock-up, " + wrong + " differ; 2000 nonsense designs give a ship"); return wrong == 0 ? 0 : 1;
    }
}
