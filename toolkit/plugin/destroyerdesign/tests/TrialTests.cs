// The twelve under torpedoes and a bomb, as the window's damage test sees it, and how long it takes to work out.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using KerbachEngineering.Design;
static class TrialTests
{
    static int Main()
    {
        CultureInfo.DefaultThreadCurrentCulture = System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; int bad = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); int runs = 0; var all = new Dictionary<string, int>();
        foreach (var s in DestroyerDesign.Ships)
        {
            DestroyerDesign d = DestroyerDesign.Of(s.title); DestroyerFigures r = d.Figures(); string line = s.title.PadRight(14); Func<DestroyerHit[], string> one = h => { var t = new DestroyerTrial(d, r, h); runs++; var z = t.states.Last(); return t.lost > 0 ? t.how + " " + t.lost.ToString("0") + "'" : "lives " + z.water.ToString("0") + " t " + z.list.ToString("0") + "/" + z.trim.ToString("0.0") + " " + z.kn.ToString("0") + "kn"; };
            line += " middle: " + one(new[] { new DestroyerHit { at = -.05 } }).PadRight(26) + " bow: " + one(new[] { new DestroyerHit { at = .7 } }).PadRight(24) + " stern: " + one(new[] { new DestroyerHit { at = -.85 } }).PadRight(24) + " two: " + one(new[] { new DestroyerHit { at = -.05 }, new DestroyerHit { at = .45 } }).PadRight(20) + " 490 kg: " + one(new[] { new DestroyerHit { at = -.05, kind = "large" } }).PadRight(24) + " bomb: " + one(new[] { new DestroyerHit { at = -.05, kind = "bomb" } }).PadRight(20); int n = all[s.title] = DestroyerTrial.Survives(d, r); Console.WriteLine(line + " takes " + n);
        }
        Console.WriteLine(clock.ElapsedMilliseconds / (runs + 20) + " ms each"); if (all["V class"] > 0 || all["Clemson"] > 0) { bad++; Console.WriteLine("WRONG  an old small ship lives through a torpedo amidships"); } if (all.Values.Max() > 2) { bad++; Console.WriteLine("WRONG  three torpedoes are too few"); } if (all["Gearing"] < 1) { bad++; Console.WriteLine("WRONG  the large late ones should live through one"); } return bad;
    }
}
