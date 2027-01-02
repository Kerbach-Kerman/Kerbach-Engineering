using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Fires;
static class FireTests
{
    static int bad; static void Say(bool ok, string what) { Console.WriteLine((ok ? "ok     " : "WRONG  ") + what); if (!ok) bad++; }
    static readonly Spot Up = new Spot(0, 0, 1), Still = new Spot();
    static OpenFire Run(float seconds, float wide, float burn, Spot move, out Spot at, float dt = .02f, int seed = 3, bool smoulder = false)
    { var f = new OpenFire(seed); at = new Spot(); for (float t = 0; t < seconds; t += dt) { at = new Spot(at.x + move.x * dt, at.y + move.y * dt, at.z + move.z * dt); f.Step(dt, at, move, Still, Up, wide, burn, smoulder); } return f; }
    static List<Puff> See(OpenFire f, Spot at, Spot move, float wide) { var l = new List<Puff>(); f.Draw(l, at, move, Still, Up, wide, 1); return l; }
    static int Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Spot at; if (a.Length > 0) { Write(a); return 0; } var east = new Spot(1, 0, 0);
        Say(Math.Abs(OpenFire.High(10) - 14.5) < 1.5, "flames over a fire 10 m wide: " + OpenFire.High(10).ToString("0.0") + " m");
        OpenFire fire = Run(40, 8, 1, Still, out at); var all = See(fire, at, Still, 8); var smoke = all.Where(p => !p.flame).ToList();
        Say(all.Count(p => p.flame) == 3 && all.Where(p => p.flame).All(p => p.z == 0), "every flame has its foot on the deck"); Say(smoke.Count > 25 && smoke.Count < 60, smoke.Count + " clouds of smoke, the highest at " + smoke.Max(p => p.z).ToString("0") + " m");
        Say(smoke.All(p => p.z > 0 && p.a >= 0 && p.a <= 1 && p.frame < 32 && p.next < 32), "all smoke above its seat, pictures and clearness in range");
        var other = Run(40, 8, 1, Still, out at, .05f); Say(Math.Abs(other.Clouds - fire.Clouds) <= 4, "as much smoke at 20 pictures a second as at 50: " + other.Clouds + ", " + fire.Clouds);
        Spot go = new Spot(16, 0, 0); var run = Run(40, 8, 1, go, out at); all = See(run, at, go, 8); double back = all.Min(p => p.x - at.x); Say(all.Where(p => p.flame).All(p => p.leanX < 0), "at 16 m/s the flames lean back"); Say(back < -100 && all.Where(p => !p.flame).Max(p => p.x - at.x) < 5, "and the smoke trails " + (-back).ToString("0") + " m behind");
        int left = -1; for (int i = 0; i < 1000; i++) { fire.Step(.02f, Still, Still, Still, Up, 8, 0, false); if (left < 0 && !See(fire, Still, Still, 8).Any(p => p.flame)) left = i; }
        Say(left > 50 && left < 200, "put out: last flame after " + (left * .02).ToString("0.0") + " s"); Say(fire.Clouds == 0 && See(fire, Still, Still, 8).Count == 0, "no smoke 20 s later");
        var wreck = Run(40, 8, 0, Still, out at, .02f, 3, true); all = See(wreck, at, Still, 8); Say(all.Count > 3 && !all.Any(p => p.flame), "a wreck smokes without flames");
        foreach (var g in new[] { new[] { 3f, 8.4f, 1 }, new[] { 3f, 8.4f, 0 }, new[] { 3f, 4, 1 }, new[] { 5f, 18, 1 }, new[] { 5f, 18, 0 }, new[] { 12f, 16, 1 }, new[] { 14f, 0, 1 } })
        {
            bool smoulder = g[2] > 0; var by = new Spot(g[1], 0, 0); var f = Run(40, g[0], smoulder ? 0 : 1, by, out at, .02f, 5, smoulder); var l = See(f, at, by, g[0]).Where(p => !p.flame).ToList(); double gap = 0;
            for (int i = 1; i < l.Count; i++) { if (Math.Max(l[i].a, l[i - 1].a) < .3f) continue; double x = l[i].x - l[i - 1].x, y = l[i].y - l[i - 1].y, z = l[i].z - l[i - 1].z; gap = Math.Max(gap, Math.Sqrt(x * x + y * y + z * z) / ((l[i].high + l[i - 1].high) / 2)); } Say(gap < .95 && f.Clouds < 140, (smoulder ? "smouldering " : "burning ") + g[0] + " m wide at " + g[1] + " m/s: widest gap " + gap.ToString("0.00") + " of a cloud's width, " + f.Clouds + " clouds");
        }
        // the sheet
        all = See(Run(40, 8, 1, go, out at), at, go, 8); var c = new List<Corner>(); Spot eye = new Spot(at.x, at.y - 200, 30); OpenFire.Order(all, eye); FireSheet.Build(all, at, eye, Up, east, Up, c);
        Say(c.Count % 4 == 0 && c.Count <= all.Count * 8 && c.All(p => p.u > 0 && p.u < 1 && p.v > 0 && p.v < 1 && !float.IsNaN(p.x + p.y + p.z)), c.Count / 4 + " pictures drawn, all within the sheet"); Say(c.Any(p => p.v < .5f) && c.Any(p => p.v > .5f), "flames from the upper half, smoke from the lower");
        bool thin = false; for (int i = 0; i <= 20; i++) { var one = new List<Puff> { new Puff { wide = 1, high = 1, next = 1, mix = i / 20f, a = 1 } }; FireSheet.Build(one, Still, eye, Up, east, Up, c); double open = 1; for (int k = 0; k < c.Count; k += 4) open *= 1 - c[k].a; if (open > .01) thin = true; } Say(!thin, "no pulsing while one picture turns into the next");
        foreach (double e in new[] { 0, .5, 1, 1.4, 1.57 })
        {
            var one = new List<Puff> { new Puff { flame = true, wide = 8, high = 12, a = 1 } }; eye = new Spot(0, -100 * Math.Cos(e), 100 * Math.Sin(e)); FireSheet.Build(one, Still, eye, Up, east, new Spot(0, Math.Sin(e), Math.Cos(e)), c); Func<Corner, double> h = p => p.y * Math.Sin(e) + p.z * Math.Cos(e);
            double tall = c.Max(h) - c.Min(h); Say(tall > 6 && Math.Abs(c.Max(p => p.x) - 4) < .1, "seen from " + (e * 57.3).ToString("0") + " degrees up a flame 12 m high looks " + tall.ToString("0.0") + " m high");
        }
        var three = Enumerable.Range(0, 3).Select(i => Run(40, 14, 1, go, out at, .02f, i)).ToList(); var w = Stopwatch.StartNew();
        for (int i = 0; i < 2000; i++) { all.Clear(); foreach (var f in three) { f.Step(.0005f, at, go, Still, Up, 14, 1, false); f.Draw(all, at, go, Still, Up, 14, 1); } OpenFire.Order(all, eye); FireSheet.Build(all, at, eye, Up, east, Up, c); }
        double ms = w.Elapsed.TotalMilliseconds / 2000; Say(ms < .5, "three large fires, " + c.Count / 4 + " pictures: " + ms.ToString("0.00") + " ms, without the drawing itself"); Console.WriteLine(bad == 0 ? "all ok" : bad + " WRONG"); return bad == 0 ? 0 : 1;
    }
    // FILE wide burn speed seconds EYE RIGHT RISE SEATS, places as "x y z", seats parted by ";". The ship goes along +x and is at 0 at the end
    static Spot P(string s) { var v = s.Split(' ').Select(double.Parse).ToArray(); return new Spot(v[0], v[1], v[2]); }
    static void Write(string[] a)
    {
        float wide = float.Parse(a[1]), burn = float.Parse(a[2]), speed = float.Parse(a[3]), seconds = float.Parse(a[4]); Spot eye = P(a[5]), go = new Spot(speed, 0, 0); var all = new List<Puff>(); int n = 0;
        foreach (Spot seat in a[8].Split(';').Select(P)) { var f = new OpenFire(n++ * 7 + 3); for (float t = 0; t < seconds; t += .02f) f.Step(.02f, new Spot(seat.x - speed * (seconds - t), seat.y, seat.z), go, Still, Up, wide, burn, false); f.Draw(all, seat, go, Still, Up, wide, 1); }
        OpenFire.Order(all, eye); var c = new List<Corner>(); FireSheet.Build(all, Still, eye, Up, P(a[6]), P(a[7]), c); File.WriteAllLines(a[0], c.Select(q => string.Join(" ", new[] { q.x, q.y, q.z, q.u, q.v, q.r, q.g, q.b, q.a })));
    }
}
