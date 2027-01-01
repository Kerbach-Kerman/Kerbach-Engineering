// A designed ship without KSP: the same ShipBody that the part uses, on a simulated sea.   SeaTests.exe CASE "SHIP" | SeaTests.exe figures
// Cases: sail (floats, speed, turn), sink (one torpedo, then as many as the window says she takes, and more), figures (places, saved water, fire, strikes). Ends with exit code 1 if a check fails.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Ships;
using KerbachEngineering.Water;
using UnityEngine;

using Sea_ = KerbachEngineering.Water.ShipFigures;
using ShipFigures = KerbachEngineering.Design.ShipFigures;

public static class SeaTests
{
    static bool bad; static void Check(bool good, string what) { if (!good) bad = true; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }
    const float Salt = 1;                                    // t/m3: the sea on Kerbin, measured in KSP
    static string F(string how, params object[] of) { return string.Format(CultureInfo.InvariantCulture, how, of); }

    static ShipBody Of(string name) { ShipDesign d = ShipDesign.Ships.Any(s => s.title == name) ? ShipDesign.Of(name) : ShipDesign.Parse(name); ShipFigures r = d.Figures(); var b = new ShipBody(d, r, ShipBuilder.Build(d, r)); b.flooding.Density = Salt; return b; }

    class Sea { public float list, trim, sunk, water, speed, mostList, turned, tactical, before, heading, goneAt, out_, power; public bool gone; public string track = ""; public double ms; }

    static Action<Sea, ShipBody> watching;
    static Vector3 Turn(Vector3[] R, Vector3 v) { return new Vector3(Vector3.Dot(R[0], v), Vector3.Dot(R[1], v), Vector3.Dot(R[2], v)); }
    static Vector3 Back(Vector3[] R, Vector3 v) { return R[0] * v.x + R[1] * v.y + R[2] * v.z; }

    // the forces in the order in which the part's module gives them; the sums of motion are Unity's work in the game
    static Sea Sail(ShipBody b, float seconds, float hurry, Action<ShipBody> order, float throttle, float turn, float turnAt)
    {
        WaterHull hull = b.hull; var push = new WaterForce(); var s = new Sea(); float keel = b.mass; var G = new Vector3(0, 0, -keel); var R = new[] { Vector3.right, Vector3.up, new Vector3(0, 0, 1) };
        Vector3 at = new Vector3(0, 0, b.Floats(Salt) - keel), move = Vector3.zero, spin = Vector3.zero, moment; const float dt = .02f; float due = 0, kx = b.form.L * .25f, ky = b.form.B * .4f; int steps = (int)(seconds / dt); bool done = false; var watch = new System.Diagnostics.Stopwatch();
        for (int n = 0; n < steps; n++)
        {
            if (!done && n * dt >= 1) { done = true; if (order != null) order(b); }
            watch.Start(); Vector3 up = Back(R, new Vector3(0, 0, -1)); float height = -(at - Turn(R, G)).z; due += dt; if (due >= .2f) { b.flooding.Step(up, height, due * hurry); due = 0; }
            float water = b.flooding.Weigh(out moment), mass = b.weight + water; Vector3 v = Back(R, move);
            hull.Push(new WaterState { up = up, height = height, velocity = v + Vector3.Cross(spin, -G), spin = spin, gravity = 9.81f, density = Salt, step = dt, mass = mass }, push); watch.Stop();
            Vector3 force = push.force + up * (-mass * 9.81f), torque = push.torque - Vector3.Cross(G, push.force); if (water > 0) torque += Vector3.Cross(moment / water - G, up * (-water * 9.81f));
            b.drive.Step(throttle, b.flooding.Power, dt); b.drive.Push(up, height, v.y, Salt, (place, kN) => { force += Vector3.up * kN; torque += Vector3.Cross(place - G, Vector3.up * kN); });
            if (turn != 0 && n * dt >= turnAt) { float since = n * dt - turnAt; Vector3 r = b.RudderAt, flow = v + Vector3.Cross(spin, r - G), t; flow.x *= (float)Sea_.Straight; t = WaterFigures.Rudder(flow, Mathf.Min(since * 5, turn), b.RudderArea * b.drive.Wash(v.y, Salt), Salt, (float)Sea_.RudderMost); force += t; torque += Vector3.Cross(r - G, t); }
            move += Turn(R, force) * (dt / mass); at += move * dt; var I = new Vector3(kx * kx * mass, ky * ky * 1.2f * mass, kx * kx * mass); torque -= Vector3.Cross(spin, new Vector3(spin.x * I.x, spin.y * I.y, spin.z * I.z)); spin += new Vector3(torque.x / I.x, torque.y / I.y, torque.z / I.z) * dt;
            Vector3 ax = new Vector3(R[0].x, R[1].x, R[2].x), ay = new Vector3(R[0].y, R[1].y, R[2].y), ws = Turn(R, spin); ax += Vector3.Cross(ws, ax) * dt; ay += Vector3.Cross(ws, ay) * dt; ay = ay.normalized; ax = (ax - ay * Vector3.Dot(ax, ay)).normalized; Vector3 az = Vector3.Cross(ax, ay);
            R[0] = new Vector3(ax.x, ay.x, az.x); R[1] = new Vector3(ax.y, ay.y, az.y); R[2] = new Vector3(ax.z, ay.z, az.z);
            Vector3 u = Back(R, new Vector3(0, 0, -1)); s.list = Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg; s.trim = -Mathf.Asin(Mathf.Clamp(u.y, -1, 1)) * Mathf.Rad2Deg; s.mostList = Mathf.Max(s.mostList, Mathf.Abs(s.list)); s.sunk = at.z; s.water = water; s.speed = move.magnitude; s.power = b.flooding.Power;
            float h = Mathf.Atan2(ay.x, ay.y) * Mathf.Rad2Deg, d = h - s.heading; if (d > 180) d -= 360; if (d < -180) d += 360; if (n * dt < turnAt) s.before = at.x; else if (s.turned < 180 && s.turned + d >= 180) s.tactical = at.x - s.before; s.turned += d; s.heading = h;
            if (n * dt < turnAt) s.out_ = s.speed; if (n % Math.Max(1, steps / 5) == 0) s.track += F("  {0:0} s {1:0.0}° {2:0} t", n * dt, s.list, water) + (b.flooding.Power < 1 ? " (power " + b.flooding.Power.ToString("0.0") + ")" : "");
            if (watching != null) watching(s, b);
            if (float.IsNaN(s.list) || at.z > b.form.top + 12) { s.gone = true; s.goneAt = n * dt; break; }
        }
        s.ms = watch.Elapsed.TotalMilliseconds / steps; return s;
    }

    static void Hit(ShipBody b, bool starboard, float y) { b.Struck("Torpedo", b.Side(starboard, y), 300, 0, 0, 0, true); }

    public static int Main(string[] a)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        if (a[0] == "figures") return Figures();
        ShipBody b = Of(a[1]); string name = a[1].Length > 20 ? a[1].Substring(0, 20) : a[1]; Sea s;
        if (a[0] == "sail")
        {
            float gm = b.Steady(1.025f), draft = b.Floats(1.025f); s = Sail(b, 1000, 30, null, 1, 35, 500); float kn = s.out_ / .5144f;
            bool steady = Mathf.Abs(gm - (float)b.r.gm) < .03f && Mathf.Abs(draft / (float)b.r.T - 1) < .015f, fast = Mathf.Abs(kn / (float)b.r.kn - 1) < .04f, turns = s.turned > 180 && Mathf.Abs(s.tactical / (float)b.r.turn - 1) < .35f && s.list < 0;
            Check(steady, F("{0}: draft {1:0.00} m, metacentric height {2:0.00} m; the window {3:0.00} and {4:0.00}", name, draft, gm, b.r.T, b.r.gm));
            Check(fast, F("{0}: {1:0.0} knots at full power, the window {2:0.0}; trim {3:0.00}; propellers at {4:0.00} of their usual work", name, kn, b.r.kn, s.trim, b.Tuned));
            Check(turns, F("{0}: turns about in {1:0} m, the window {2:0}; leans out at most {3:0.0}°, the window {4:0.0}; {5:0.00} ms a step", name, s.tactical, b.r.turn, s.mostList, b.r.lean, s.ms));
        }
        // SeaTests.exe trace "SHIP" 2 30 1200: 1200 s with that many torpedoes (0: the five of ../../qa/ShipTests.cs), every 30 game seconds her state and how much is where
        if (a[0] == "trace")
        {
            float[] where = { 0, .35f, -.35f, .6f, -.6f, .15f, -.15f, .45f, -.45f, .25f, -.25f, .7f }; int m = int.Parse(a[2]); if (m == 0) { m = 5; where = new[] { -.48f, -.2f, .08f, .36f, .6f }; } float next = 0, now = 0; Console.WriteLine(F("{0} rooms; T {1:0.0}, top {2:0.0}, hangar floor {3:0.0} over the water, {4:0} t", b.flooding.Rooms.Count, b.form.T, b.form.top, b.r.floor, b.weight)); watching = (z, x) => { now += .02f; if (now < next) return; next += float.Parse(a[3], CultureInfo.InvariantCulture); var R = x.flooding.Rooms; Console.WriteLine(F("{0,5:0} s  list {1,5:0.0}  trim {2,5:0.0}  {3,6:0} t | below: struck {4:0}, others {5:0}; above: struck {6:0}, others {7:0}", now, z.list, z.trim, z.water, R.Where(r => r.deck == 0 && r.hole > 0).Sum(r => r.water), R.Where(r => r.deck == 0 && r.hole <= 0).Sum(r => r.water), R.Where(r => r.deck == 1 && r.hole > 0).Sum(r => r.water), R.Where(r => r.deck == 1 && r.hole <= 0).Sum(r => r.water))); };
            Sail(b, a.Length > 4 ? float.Parse(a[4], CultureInfo.InvariantCulture) : 1200, 60, x => { for (int i = 0; i < m; i++) Hit(x, true, where[i] * x.form.L / 2); }, 0, 0, 1e9f); return 0;
        }
        if (a[0] == "sink")
        {
            s = Sail(b, 900, 60, x => Hit(x, true, 0), 0, 0, 1e9f); Check(!s.gone, F("{0}: one torpedo amidships:{1}", name, s.track));
            float[] places = { 0, .35f, -.35f, .6f, -.6f, .15f, -.15f, .45f, -.45f, .25f, -.25f, .7f }; int held = 0; string how = "";
            for (int n = 2; n <= 12; n++) { b = Of(a[1]); int m = n; s = Sail(b, 1200, 60, x => { for (int i = 0; i < m; i++) Hit(x, true, places[i] * x.form.L / 2); }, 0, 0, 1e9f); if (s.gone || Mathf.Abs(s.list) > 40) { how = F("{0} torpedoes to one side: {1} {2}", n, s.gone ? "gone after " + s.goneAt.ToString("0") + " s" : "on her side", s.track); break; } held = n; }
            Console.WriteLine(F("       {0}: stays up with {1} torpedoes to one side here, {2} by the window's rule. {3}", name, Math.Max(1, held), b.r.torps, how)); Check(held < 12, name + " can be sunk");
        }
        return bad ? 1 : 0;
    }

    static int Figures()
    {
        // places: the nearest point of the hull, against a fine search
        foreach (string name in new[] { "Essex", "Forrestal" })
        {
            ShipBody b = Of(name); var dice = new System.Random(5); float worst = 0, L = b.form.L; var all = new List<Vector3>(); for (float y = -L * .56f; y <= L * .56f; y += .5f) for (float up = 0; up <= b.form.top; up += .25f) { float w = b.form.Half(y, up); if (w > 0) all.Add(new Vector3(w, y, -up)); }
            for (int i = 0; i < 40; i++)
            {
                var p = new Vector3((float)dice.NextDouble() * 50 - 25, ((float)dice.NextDouble() - .5f) * L * 1.2f, 6 - (float)dice.NextDouble() * (b.form.top + 4)); if (b.Within(p)) continue; var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                float least = all.Min(c => { var g = c; if ((c.z > -.01f || -c.z > b.form.top - .26f) && q.x < c.x) g.x = q.x; return (g - q).magnitude; }); worst = Mathf.Max(worst, (b.Nearest(p) - p).magnitude - least);
            }
            Check(worst < .35f, F("{0}: the nearest point of the hull is found to within {1:0.00} m", name, worst));
            Check(b.Away(new Vector3(0, 30, -(b.deck + .6f))) < .61f && b.Away(new Vector3(0, 0, -(b.form.top + 2))) == 0 && b.Away(new Vector3(60, 0, -b.form.T)) > 15, name + ": a bomb on the flight deck or in the hangar counts as a hit, one in the sea beside her does not");
        }
        ShipBody e = Of("Essex"), ang = Of("Forrestal");
        Check(e.Over(0, 0) && !e.Over(20, 0) && e.Over(17, 0, 1) && !e.Over(0, 140) && ang.Over(-38, 0) && !ang.Over(-38, 140), "over the deck or not, also on an angled one");
        // her own figures: what the trial's Essex had
        Check(Mathf.Abs(e.blaze.feed - .032f) < .001f && Mathf.Abs(e.blaze.fight - .046f * (float)e.r.eff) < 1e-5f && e.blaze.full > 30000, F("fire: feeds {0:0.0000}, fought {1:0.0000}, {2:0} hit points", e.blaze.feed, e.blaze.fight, e.blaze.full));
        // saved and read back, in a country that writes 1,5
        for (int i = 0; i < 3; i++) Hit(e, i > 0, i * 30 - 20); for (int i = 0; i < 600; i++) e.flooding.Step(new Vector3(0, 0, -1), -8.6f, 6); e.flooding.Stop(); var home = System.Threading.Thread.CurrentThread.CurrentCulture; System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); string text = e.flooding.Write(); ShipBody f = Of("Essex"); f.flooding.Read(text); System.Threading.Thread.CurrentThread.CurrentCulture = home;
        Check(e.flooding.Water > 1000 && Mathf.Abs(f.flooding.Water - e.flooding.Water) < .1f && f.flooding.Holed == e.flooding.Holed && f.flooding.Power == 0 && text.IndexOf('=') < 0 && text.IndexOf('{') < 0, F("{0:0} m3 in {1} holed rooms, saved in {2} letters and read back", e.flooding.Water, e.flooding.Holed, text.Length));
        f.flooding.Read("nonsense;1:2|x"); f.flooding.Read(null); f.flooding.Read("9999:1:1:1:1:1|0"); e.flooding.Mend(); Check(e.flooding.Water == 0 && e.flooding.Power == 1, "a broken line in a saved game does no harm; mended");
        // armor and propellers
        ShipBody s = Of("Shinano"); var side = s.Side(true, 0); side.z = -s.form.T; Check(s.Struck("Shot", side, 0, 0, 356, 250, false).Opened == 0 && s.Struck("Shot", side, 0, 0, 406, 400, false).Opened > 0, "a belt of 300 mm stops a shell that goes through 250 mm, not one that goes through 400");
        Hit(s, true, -.43f * s.form.L); Check(s.drive.Left == 3, "a torpedo at the stern takes one propeller");
        // one unit drowned of two: half the power; of one: all
        foreach (int units in new[] { 1, 0 }) { ShipBody u = Of(ShipDesign.Of("Essex").Copy(x => x.units = units).ToString()); foreach (Room r in u.flooding.Rooms) if (r.deck == 0 && r.high.y > -100 && r.high.y < (units > 0 ? -25 : 20)) r.water = r.volume; u.flooding.Step(new Vector3(0, 0, -1), -8.6f, .01f); Check(units > 0 ? u.flooding.Power == .5f : u.flooding.Power == 0, F("engine rooms under water, " + (units > 0 ? "aft" : "all") + ", {0}: {1:0} % of the power left", units > 0 ? "separate units" : "one unit", u.flooding.Power * 100)); }
        // the window's bombs and the ship's own: the same places, the same hit points over two hours
        int bombs = 0; float off = 0; foreach (var one in ShipDesign.Ships) foreach (double at in new[] { 0, .35, -.3, .8, -.85 }) foreach (bool ap in new[] { true, false })
        {
            ShipBody x = Of(one.title); var h = new ShipHit { at = at, bomb = true, pierces = ap }; string where = x.d.Bursts(x.r, h).Replace("deck", "flight deck"); BombHit got = x.Bombed(ap ? BombKind.ArmorPiercing : BombKind.HighExplosive, 0, ap ? 70 : 220, (float)at * x.form.L / 2, x.r.deck > 0); if (got.where != where) Check(false, one.title + " " + at + ": " + got.where + ", the window " + where);
            float power = got.where == "machinery" ? x.d.units > 0 ? .5f : 0 : 1; x.blaze.Step(120, power); off = Mathf.Max(off, Mathf.Abs(x.blaze.left - (float)x.d.Afloat(x.r, new[] { h }, 120).hp) / x.blaze.full); bombs++;
        }
        Check(off < .02f, F("{0} bombs on eleven ships burst where the window says; hit points after two hours differ by at most {1:0.0} %", bombs, off * 100));
        return bad ? 1 : 0;
    }
}
