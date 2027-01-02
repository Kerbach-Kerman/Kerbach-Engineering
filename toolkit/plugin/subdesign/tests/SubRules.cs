// Real boats against the rules; cures cure; random designs break nothing.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using KerbachEngineering.Design;
static class SubRules
{
    static bool bad; static void Check(bool good, string what) { if (!good) bad = true; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }
    static string P(double a, double b) { return b == 0 ? "   -" : ((a / b - 1) * 100).ToString("+0;-0;0", CultureInfo.InvariantCulture).PadLeft(4); }
    static int Main(string[] a)
    {
        CultureInfo.DefaultThreadCurrentCulture = System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; Console.WriteLine("       boat            t   dt%   T m  dT%   kn  d%  dived d%  nm dived d% @  crew d%  lead%  gm   bg   safe/crush dive  room  most  cost");
        foreach (var s in SubDesign.Boats)
        {
            SubDesign d = SubDesign.Parse(s.set); SubFigures r = d.Figures(); double[] q = s.real; double far = q[7] > 0 ? d.Far(r, q[7]) : 0;
            Console.WriteLine("       {0,-12}{1,6:0} {2}  {3,5:0.00} {4}  {5,5:0.0}{6}  {7,5:0.0}{8}  {9,5:0}{10} @{11,-4} {12,4}{13}  {14,5:0.0}  {15:0.00} {16:0.00} {17,4:0}/{18:0} {19,4:0}s {20:0}/{21:0} {22}/{23} {24:0}k", s.title, r.w, P(r.w, q[0]), r.T, P(r.T, q[2]), r.kn, P(r.kn, q[3]), r.knd, P(r.knd, q[4]), far, P(far, q[6]), q[7], r.crew, P(r.crew, q[8]), 100 * r.lead / r.w, r.gm, r.bg, r.safe, r.collapse, r.dive, r.rooms, r.room, d.load, r.most, r.cost / 1000);
            var f = d.Faults(r); if (f.Count > 0) Check(false, s.title + ": " + string.Join(" | ", f.Select(x => x.text).ToArray()));
            if (a.Length > 0) Console.WriteLine("              " + string.Join(" ", new[] { "shell", "outer", "diesels", "motors", "battery", "outfit", "fuel", "torps", "guns", "hangar", "crewT", "lead" }.Select(z => z + " " + ((double)typeof(SubFigures).GetField(z).GetValue(r)).ToString("0")).ToArray()) + "; kb " + r.form.kb.ToString("0.00") + " up " + r.form.kbUp.ToString("0.00") + " bm " + r.form.bm.ToString("0.00") + " kg " + r.kg.ToString("0.00") + " shift " + r.form.shift.ToString("0.00") + " deep " + r.form.deep.ToString("0.00"));
            Check(Math.Abs(r.w / q[0] - 1) < .05 && Math.Abs(r.kn / q[3] - 1) < .07 && Math.Abs(r.knd / q[4] - 1) < .13 && Math.Abs(r.T / q[2] - 1) < .15, s.title + ": weight within 5 %, draft 15 %, knots 7 %, knots dived 13 %"); Check(SubDesign.Parse(d.ToString()).ToString() == d.ToString(), s.title + ": saved and read again the same");
        }
        var any = new Random(7); int n = 0, faults = 0, cures = 0, dead = 0, none = 0; var said = new Dictionary<string, int>(); var fields = typeof(SubDesign).GetFields().Where(f => !f.IsStatic).ToArray();
        for (int i = 0; i < 400; i++)
        {
            SubDesign d = SubDesign.Parse(SubDesign.Boats[any.Next(SubDesign.Boats.Length)].set); for (int k = 0; k < 3; k++) { var f = fields[any.Next(fields.Length)]; object v = f.GetValue(d); if (v is double) d.Put(f.Name, ((double)v * (.5 + any.NextDouble() * 1.2)).ToString(CultureInfo.InvariantCulture)); else if (v is int) d.Put(f.Name, ((int)v + any.Next(-2, 4)).ToString()); else { var o = SubDesign.Parse(SubDesign.Boats[any.Next(SubDesign.Boats.Length)].set); d.Put(f.Name, (string)f.GetValue(o)); } }
            d.Tidy(); SubFigures r = d.Figures(); n++; foreach (var f in typeof(SubFigures).GetFields()) if (f.FieldType == typeof(double)) { double v = (double)f.GetValue(r); if (double.IsNaN(v) || double.IsInfinity(v)) Check(false, f.Name + " is no number: " + d); }
            foreach (ShipFault f in d.Faults(r)) { faults++; string head = f.text.Split(':')[0]; int c; said.TryGetValue(head, out c); said[head] = c + 1; if (f.cures.Count == 0) none++; foreach (string[] c_ in f.cures) { cures++; SubDesign e = c_[1] == "preset" ? SubDesign.Parse(c_[2]) : d.Copy(x => x.Put(c_[1], c_[2])); if (e.Faults(e.Figures()).Any(x => x.text.Split(':')[0] == head)) { dead++; if (dead < 6) Console.WriteLine("       no cure: " + f.text + " -> " + c_[0]); } } }
        }
        Check(dead == 0, n + " designs with three choices changed: " + faults + " faults, " + cures + " cures, " + dead + " don't help; " + none + " faults have no single cure"); foreach (var s in said) Console.WriteLine("       " + s.Value + " x " + s.Key); return bad ? 1 : 0;
    }
}
