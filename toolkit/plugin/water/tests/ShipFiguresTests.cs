// Tests of ShipFigures.cs without KSP: the worked example of Holtrop and Mennen's paper, then real carriers at their designed power.
using System;
using KerbachEngineering.Water;

static class ShipFiguresTests
{
    static int bad;
    static void Near(string what, double is_, double should, double within)
    {
        bool ok = Math.Abs(is_ - should) <= within; if (!ok) bad++;
        Console.WriteLine((ok ? "ok    " : "WRONG ") + what + ": " + is_.ToString("0.###") + ", should be " + should.ToString("0.###"));
    }

    // friction by the same rule as WaterHull.cs; the wetted area by Denny's rule, 1.7 x length x draft + volume / draft
    public static double Drag(ShipShape s, double v)
    {
        double wet = 1.7 * s.length * s.draft + s.volume / s.draft, log = Math.Log10(v * s.length / 1.19e-6) - 2, rub = .075 / (log * log);
        return .5 * 1.025 * v * v * wet * (rub * (ShipFigures.Form(s) + ShipFigures.Fittings) + .0006) + s.volume * 1.025 * 9.81 * ShipFigures.Waves(s, v / Math.Sqrt(9.81 * s.length));
    }

    static double Knots(ShipShape s, double horsepower, double shafts, double wide)
    {
        double low = 1, high = 40;
        for (int i = 0; i < 40; i++) { double v = (low + high) / 2; if (ShipFigures.Thrust(horsepower * .7457, v, shafts * Math.PI / 4 * wide * wide, 1.025) > Drag(s, v)) low = v; else high = v; }
        return low / .514444;
    }

    static int Main(string[] a)
    {
        if (a.Length > 0) ShipFigures.Propeller = double.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture);
        var e = new ShipShape { length = 205, beam = 32, draft = 10, volume = 37500, prismatic = .5833, middle = .98, plane = .75, centre = -.75 };
        double fn = 25 * .514444 / Math.Sqrt(9.81 * 205);
        Near("paper, half angle at the bow", ShipFigures.Entrance(e), 12.08, .05);
        Near("paper, shape factor", ShipFigures.Form(e) * 1.03, 1.156, .003);       // 1.03: that ship's U-shaped stern, which ShipFigures leaves out
        Near("paper, wave drag at 25 knots, kN", ShipFigures.Waves(e, fn, .7595 * .9592) * 37500 * 1.025 * 9.81, 557.11, 6);
        Near("propeller: power is used up", Used(50000, 15, 60), 50000 * ShipFigures.Propeller, 1); Near("propeller: also at rest", Used(50000, 0, 60), 50000 * ShipFigures.Propeller, 1);

        // name | length beam draft full load t | block coefficient from them | horsepower shafts | knots
        double sum = 0; Console.WriteLine("ship              ours   real knots");
        foreach (string line in Ships)
        {
            string[] w = line.Split('|'); double[] n = Array.ConvertAll(w[1].Trim().Split(' '), x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
            var s = new ShipShape { length = n[0], beam = n[1], draft = n[2], volume = n[3] / 1.025, middle = .97, centre = -1 };
            double block = s.volume / (n[0] * n[1] * n[2]); s.prismatic = block / .97; s.plane = .18 + .86 * s.prismatic;
            double k = Knots(s, n[4], n[5], n[6]), off = k / n[7] - 1; bool must = w[2].Trim() == "must"; if (Math.Abs(off) > (must ? .06 : .10)) bad++; sum += off;
            Console.WriteLine("{0,-16} {1,5:0.0}  {2,5:0.0}  {3,4:0} %   block {4:0.00}, drag {5:0} kN, waves {6:0} %", w[0].Trim(), k, n[7], off * 100, block, Drag(s, n[7] * .5144), 100 * s.volume * 1.025 * 9.81 * ShipFigures.Waves(s, n[7] * .5144 / Math.Sqrt(9.81 * n[0])) / Drag(s, n[7] * .5144));
        }
        Console.WriteLine("       on average {0:+0.0;-0.0} %", 100 * sum / Ships.Length); if (Math.Abs(sum / Ships.Length) > .03) bad++;
        // nothing may jump or come out broken, whatever state the hull is in
        var dice = new Random(3); double worst = 0;
        for (int i = 0; i < 20000; i++)
        {
            var s = new ShipShape { length = 5 + 400 * dice.NextDouble(), beam = 60 * dice.NextDouble(), draft = 40 * dice.NextDouble(), volume = 1 + 90000 * dice.NextDouble(), prismatic = 2 * dice.NextDouble(), middle = 2 * dice.NextDouble(), plane = 2 * dice.NextDouble(), centre = 60 * dice.NextDouble() - 30 }.Held();
            s.volume = s.prismatic * s.middle * s.length * s.beam * s.draft; double last = 0;
            for (double f = 0; f < 2; f += .01) { double x = ShipFigures.Waves(s, f), form = ShipFigures.Form(s); if (double.IsNaN(x + form) || x < 0 || x > .5 || form < .9 || form > 3) { bad++; if (bad < 9) Console.WriteLine("WRONG  waves " + x + " shape " + form + " at " + f + " cp " + s.prismatic + " L/B " + s.length / s.beam + " B/T " + s.beam / s.draft); break; } worst = Math.Max(worst, x - last); last = x; }
        }
        Console.WriteLine("       20,000 odd hulls: steepest rise of the wave drag {0:0.0000} of the weight for a hundredth of Froude number", worst);
        Console.WriteLine(bad == 0 ? "all right" : bad + " WRONG"); return bad == 0 ? 0 : 1;
    }

    static double Used(double power, double v, double area) { double t = ShipFigures.Thrust(power, v, area, 1.025), add = 0; for (double x = 0; x < 40; x += .0001) if (1.025 * area * (v + x / 2) * x >= t) { add = x; break; } return t * (v + add / 2); }

    // length beam draft tonnes horsepower shafts propeller's width knots.  must: the US Navy's own figure for that weight (ibiblio.org/hyperwar/USN/ref/Fuel/Fuel-CV.html);
    // the others: full load against a top speed that was often reached at less weight (docs/research/carrier-figures.md)
    static readonly string[] Ships =
    {
        "Essex, Navy      | 249.9 28.3 8.4 37187 150000 4 4.6 31.4 | must",
        "Lexington, Navy  | 259.1 32.1 9.9 48465 180000 4 4.5 31.2 | must",
        "Ranger, Navy     | 222.5 24.4 6.8 20219 53500 2 4.6 26.1 | must",
        "Casablanca       | 149.4 19.9 6.3 11077 9000 2 3.9 19 | ",
        "Independence     | 182.9 21.8 7.4 14751 100000 4 3.5 31.5 | ",
        "Ark Royal        | 219.9 28.9 8.5 28164 102000 3 4.9 31 | ",
        "Yorktown         | 234.7 25.3 7.9 25900 120000 4 4.2 32.5 | ",
        "Illustrious      | 216.4 29.2 8.8 29465 111000 3 4.9 30 | ",
        "Shokaku          | 250 26 8.9 32105 160000 4 4.2 34.5 | ",
        "Shinano          | 256 36.3 10.8 73000 150000 4 5.1 28 | ",
        "Midway           | 274.6 34.4 10.5 60963 212000 4 5.5 33 | ",
        "Forrestal        | 301.7 39.4 10.9 82300 280000 4 6.4 34 | ",
    };
}
