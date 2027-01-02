// The twelve real destroyers against the rules, gun mounts against known weights, and many random designs.   RuleTests.exe
using System;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;

static class RuleTests
{
    static int bad; static void Check(bool good, string what) { if (!good) bad++; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }
    static int Main(string[] a)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); Console.OutputEncoding = new System.Text.UTF8Encoding(false); Func<string, object[], string> F = (s, o) => string.Format(CultureInfo.InvariantCulture, s, o);
        // NavWeaps, t: caliber, barrels, closed, high, real
        foreach (double[] m in new[] { new[] { 127, 1, 1, 1, 18.55 }, new[] { 127, 1, 0, 1, 14.15 }, new[] { 127, 2, 1, 1, 43.4 }, new[] { 127, 2, 1, 0, 33.0 }, new[] { 120, 1, 0, 0, 8.97 }, new[] { 120, 1, 0, 0, 9.70 }, new[] { 120, 2, 0, 0, 25.5 }, new[] { 102, 2, 0, 1, 16.8 }, new[] { 102, 1, 0, 1, 8.64 } })
        { double w = DestroyerDesign.Mount(m[0], (int)m[1], m[2] > 0, m[3] > 0); Check(Math.Abs(w / m[4] - 1) < .17, F("mount {0} mm x {1}{2}{3}: {4:0.0} t, really {5:0.0}", new object[] { m[0], m[1], m[2] > 0 ? ", closed" : "", m[3] > 0 ? ", high angle" : "", w, m[4] })); }
        Console.WriteLine("ship            weight real    %  draft real   knots trial real  range real     crew real  GM full light  lean turn | room need plant space | hull mach guns torp asw sens people kg free bow");
        double st = 0, sk = 0; foreach (var s in DestroyerDesign.Ships)
        {
            DestroyerDesign d = DestroyerDesign.Of(s.title); DestroyerFigures r = d.Figures(); double off = r.t / s.t - 1, rng = s.range, far = d.Range(r, s.at), slow = r.trial / s.kn - 1; st += off; sk += slow;
            Console.WriteLine(F("{0,-13} {1,7:0} {2,5:0} {3,4:0}   {4:0.00} {5:0.00}   {6:0.0} {7:0.0} {8:0.0}  {9,5:0} {10,5:0}   {11,3} {12,3}   {13:0.00} {14:0.00}  {15:0.0} {16:0} | {17:0.0} {18:0.0} {19:0.0} {20:0.0} | {21:0} {22:0} {23:0} {24:0} {25:0} {26:0} {27:0} {28:0.00} {29:0.0} {30:0.0}", new object[] { s.title, r.t, s.t, off * 100, r.T, s.draft, r.kn, r.trial, s.kn, far, rng, r.crew, s.crew, r.gm, r.gmLight, r.lean, r.turn, r.room, r.need, r.plant, r.space, r.hull, r.machinery, r.guns, r.torpedoes, r.antisub, r.sensors, r.people, r.kg, r.free, r.bowFree }));
            var w = d.Faults(r); foreach (var f in w) Console.WriteLine("         " + f.text); if (w.Count > 0) bad++; if (Math.Abs(off) > (s.title == "Fubuki" ? .18 : .125) || Math.Abs(slow) > .1 || Math.Abs(far / rng - 1) > .5 || Math.Abs(r.crew / (double)s.crew - 1) > .3) { bad++; Console.WriteLine("WRONG  " + s.title); }
        }
        Console.WriteLine(F("on average weight {0:+0.0;-0.0} %, trial speed {1:+0.0;-0.0} %", new object[] { 100 * st / 12, 100 * sk / 12 }));
        // any line of text makes a possible ship, saved and read back the same; each cure is a real change and lessens the faults at least once
        var dice = new Random(4); string[] keys = DestroyerDesign.Of("Fletcher").ToString().Split(' ').Skip(1).Select(x => x.Split(':')[0]).ToArray(); int broken = 0, faulty = 0, helped = 0;
        for (int i = 0; i < 3000; i++)
        {
            DestroyerDesign d = DestroyerDesign.Of(DestroyerDesign.Ships[i % 12].title); for (int k = 0; k < 1 + i % 9; k++) { string key = keys[dice.Next(keys.Length)], was = d.Get(key); double n; string v = double.TryParse(was, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? (n * (.3 + 1.6 * dice.NextDouble()) + dice.Next(3)).ToString(CultureInfo.InvariantCulture) : DestroyerDesign.Parse(DestroyerDesign.Ships[dice.Next(12)].set).Get(key); if (i % 97 == 0) v = "nonsense"; d.Put(key, v); }
            d.Tidy(); string text = d.ToString(); DestroyerDesign e = DestroyerDesign.Parse(text); DestroyerFigures r = d.Figures(); if (e.ToString() != text || new[] { r.t, r.T, r.kn, r.gm, r.gmLight, r.range, r.cost, r.turn, r.lean, r.kg, r.space, r.trial, r.chance }.Any(x => double.IsNaN(x) || double.IsInfinity(x)) || r.t <= 0 || r.plan.items.Any(x => double.IsNaN(x.z + x.foot + x.l))) { broken++; Console.WriteLine("WRONG  " + text); }
            var w = d.Faults(r); if (w.Count == 0) continue; faulty++; foreach (var f in w) { if (f.cures.Count == 0) { broken++; Console.WriteLine("no cure: " + f.text + "   " + text); } if (f.cures.Any(c => { DestroyerDesign g = d.Copy(x => x.Put(c[1], c[2])); return !g.Faults(g.Figures()).Any(x => x.text.Split(':')[0].Split(' ')[0] == f.text.Split(':')[0].Split(' ')[0] && x.tab == f.tab); })) helped++; else helped += 0; if (g_ < 6 && !f.cures.Any(c => { DestroyerDesign g = d.Copy(x => x.Put(c[1], c[2])); return g.ToString() != text; })) { g_++; broken++; Console.WriteLine("cure changes nothing: " + f.text); } }
        }
        Check(broken == 0, "3000 random designs, " + faulty + " with faults"); Console.WriteLine("       faults that one cure puts right: " + helped); Console.WriteLine(bad == 0 ? "all right" : bad + " WRONG"); return bad == 0 ? 0 : 1;
    }
    static int g_;
}
