// The rules in C# against the mock-up's: reads what reference.js wrote, repeats each change and compares the design and every figure.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design;
static class RuleTests
{
    static double P(string s) { return double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }
    static int Main(string[] args)
    {
        TankDesign d = null; int lines = 0, wrong = 0; var seen = new Dictionary<string, int>();
        foreach (string line in File.ReadAllLines(args[0]))
        {
            string[] c = line.Split('\t'); lines++;
            if (c[0] == "start") d = TankDesign.Parse(c[1]); else { int i = c[0].IndexOf('='); d.Set(c[0].Substring(0, i), c[0].Substring(i + 1).Replace('_', ' ')); if (c[0].StartsWith("armk=")) d.armt = d.armk; }
            Action<string, string, string> no = (w, a, b) => { wrong++; int n; seen.TryGetValue(w, out n); seen[w] = n + 1; if (n < 2) Console.WriteLine("WRONG line " + lines + " after " + (c[0].Length > 40 ? "start" : c[0]) + ": " + w + " is " + a + ", the mock-up says " + b); };
            foreach (string w in c[1].Split(' ')) { int i = w.IndexOf(':'); string k = w.Substring(0, i), v = w.Substring(i + 1).Replace('_', ' '), mine = d.Get(k); double x, y; if (mine != v && !(double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.TryParse(mine, NumberStyles.Float, CultureInfo.InvariantCulture, out y) && Math.Abs(x - y) < 1e-3)) no("choice " + k, mine, v); }
            var r = d.Run(); var l = r.lay; int a_, b_; Shell s = d.Round(0);
            var f = new Dictionary<string, double> { { "t", r.t }, { "hull", r.hull }, { "body", r.body }, { "gun", r.gun }, { "trk", r.trk }, { "top", r.top }, { "range", r.range }, { "hits", r.hits }, { "reload", r.reload }, { "force", r.force }, { "pen", r.best.pen }, { "room", r.room }, { "used", r.used }, { "room2", r.room2 }, { "used2", r.used2 }, { "cost", r.cost }, { "turn", r.turn }, { "climb", r.climb }, { "have", d.Have }, { "most", d.Most }, { "need", r.need }, { "least", d.Least }, { "xc", l.xc }, { "x0", l.x0 }, { "x1", l.x1 }, { "z", l.z }, { "ex", l.ex }, { "el", l.el }, { "short", l.missing }, { "dep", d.AimsDown(20) }, { "front", d.Protects("hf") }, { "side", d.Protects("ts") }, { "seats", d.Seats(out a_, out b_) }, { "rock", r.rock }, { "p500", s.At(500) }, { "v", s.speed }, { "kg", s.kg } };
            foreach (string w in c[2].Split(' ')) { int i = w.IndexOf('='); string k = w.Substring(0, i); double v = P(w.Substring(i + 1)); if (Math.Abs(f[k] - v) > 1e-4 * Math.Max(1, Math.Abs(v))) no(k, f[k].ToString("R", CultureInfo.InvariantCulture), v.ToString("R", CultureInfo.InvariantCulture)); }
            string mineF = string.Join("|", d.Faults().Select(q => q.title).ToArray()); if (mineF != c[3]) no("faults", mineF, c[3]);
            foreach (Fault q in d.Faults()) foreach (string[] cure in q.cures) if (!TankDesign.Knows(cure[1])) no("cure", cure[1], "a choice");
            if (TankDesign.Parse(d.ToString()).ToString() != d.ToString()) no("saved text", TankDesign.Parse(d.ToString()).ToString(), d.ToString());
            if (wrong > 60) break;
        }
        Console.WriteLine(lines + " designs, " + wrong + " differences"); return wrong == 0 ? 0 : 1;
    }
}
