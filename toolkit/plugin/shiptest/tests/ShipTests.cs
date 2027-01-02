// The test ship without KSP: ShipForm, Flooding and the mod's WaterHull on a simulated sea.   ShipTests.exe CASE [OUT]
// cases: form (figures for the .cfg, and OUT/shape.json for parts.py), float, drive, one, port, both, bow, hole, near. Ends with exit code 1 if a check fails.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Water;
using KerbachShipTest;
using UnityEngine;

public static class ShipTests
{
    static bool bad; static void Check(bool good, string what) { if (!good) bad = true; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }

    // the same as in GameData/KerbachShipTest/hull.cfg; parts.py compares them
    const float Salt = 1;                                    // t/m3: the sea on Kerbin, by CelestialBody.oceanDensity. ESTIMATE from the second KSP run, where she lay 8.54 m deep
    static bool big;                                         // the ship of 330 m (cases that end with 330)
    static string size = ""; static Load load; static ShipForm Form(out float keel) { if (load != null) { ShipForm l = Load.Form(load.beam); l.weight = load.weight; keel = load.mass; return l; } var f = big ? ShipForm.Long() : new ShipForm(); keel = f.Solve(big ? 3.5f : 2.6f); return f; }
    static Flooding Inside(ShipForm f) { return new Flooding(f, big ? 20 : 16, new[] { -1f, -.72f, .72f, 1f }, big ? 13 : 9.8f, .004f, .01f); }
    static Drive Engines() { return big ? new Drive { horsepower = 280000, wide = 6.4f } : new Drive(); }

    class Sea
    {
        public float list, trim, sunk, water, speed, mostList, heading, rocking; public bool power = true, gone; public float goneAt; public string track = "", speeds = ""; public float stopped, ran, turned, circle, tactical, before;
        public double ms; public List<float> lists = new List<float>();        // one every 0.2 s
    }
    static float shifted, until;                             // t x m to starboard until this second: an inclining test

    // hurry: seconds of flooding in one of the game; order: shot into it after one second; push: throttle; turn: rudder in degrees
    static Sea Sail(float seconds, float hurry, Action<Flooding> order, float throttle, float turn, float drop, float reverseAt = 1e9f, float turnAt = 0)
    {
        float keel; ShipForm f = Form(out keel); WaterHull hull = f.Water(24); Flooding inside = Inside(f); Drive drive = Engines(); float area = big ? 70 : 45; Vector3 from = Vector3.zero; var push = new WaterForce(); var s = new Sea(); var G = new Vector3(0, 0, -keel);
        // rows: world x, y, and z down, of the hull's axes; the place is that of the centre of mass
        var R = new[] { Vector3.right, Vector3.up, new Vector3(0, 0, 1) }; Vector3 at = new Vector3(0, 0, f.Floats(hull, Salt) - keel - drop), move = Vector3.zero, spin = Vector3.zero, moment; const float dt = .02f; float due = 0;
        var watch = new System.Diagnostics.Stopwatch(); int steps = (int)(seconds / dt); bool done = false; float kx = f.length * .25f, ky = f.beam * .4f;
        for (int n = 0; n < steps; n++)
        {
            if (!done && n * dt >= 1) { done = true; if (order != null) order(inside); }
            watch.Start(); Vector3 up = Back(R, new Vector3(0, 0, -1)); float height = -(at - Turn(R, G)).z; due += dt; if (due >= .2f) { inside.Step(up, height, due * hurry); due = 0; }
            float water = inside.Weigh(out moment), mass = f.weight + water; Vector3 v = Back(R, move);
            hull.Push(new WaterState { up = up, height = height, velocity = v + Vector3.Cross(spin, -G), spin = spin, gravity = 9.81f, density = Salt, step = dt, mass = mass }, push); watch.Stop();
            Vector3 force = push.force + up * (-mass * 9.81f), torque = push.torque - Vector3.Cross(G, push.force);
            if (water > 0) torque += Vector3.Cross(moment / water - G, up * (-water * 9.81f));
            if (shifted != 0 && n * dt < until) torque += Vector3.Cross(Vector3.right * shifted, up * -9.81f);
            drive.Step(n * dt < reverseAt ? throttle : -1, inside.power, dt);
            drive.Push(f, up, height, v.y, Salt, (place, kN) => { force += Vector3.up * kN; torque += Vector3.Cross(place - G, Vector3.up * kN); });
            if (turn != 0 && n * dt >= turnAt) { float since = n * dt - turnAt; Vector3 r = new Vector3(0, -f.length * .46f, -f.draft * .45f), flow = v + Vector3.Cross(spin, r - G), t; flow.x *= (float)ShipFigures.Straight; t = WaterFigures.Rudder(flow, since * 5 < Mathf.Abs(turn) ? Mathf.Sign(turn) * since * 5 : turn, area * drive.Wash(v.y, Salt), Salt, (float)ShipFigures.RudderMost); force += t; torque += Vector3.Cross(r - G, t); }
            move += Turn(R, force) * (dt / mass); at += move * dt;
            var I = new Vector3(kx * kx * mass, ky * ky * 1.2f * mass, kx * kx * mass); torque -= Vector3.Cross(spin, new Vector3(spin.x * I.x, spin.y * I.y, spin.z * I.z));
            spin += new Vector3(torque.x / I.x, torque.y / I.y, torque.z / I.z) * dt;
            Vector3 ax = new Vector3(R[0].x, R[1].x, R[2].x), ay = new Vector3(R[0].y, R[1].y, R[2].y), ws = Turn(R, spin); ax += Vector3.Cross(ws, ax) * dt; ay += Vector3.Cross(ws, ay) * dt; ay = ay.normalized; ax = (ax - ay * Vector3.Dot(ax, ay)).normalized; Vector3 az = Vector3.Cross(ax, ay);
            R[0] = new Vector3(ax.x, ay.x, az.x); R[1] = new Vector3(ax.y, ay.y, az.y); R[2] = new Vector3(ax.z, ay.z, az.z);
            Vector3 u = Back(R, new Vector3(0, 0, -1)); s.list = Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg; s.trim = -Mathf.Asin(Mathf.Clamp(u.y, -1, 1)) * Mathf.Rad2Deg; s.mostList = Mathf.Max(s.mostList, Mathf.Abs(s.list));
            if (n % 10 == 0) s.lists.Add(s.list);
            s.sunk = at.z; s.water = water; s.speed = move.magnitude; { float h = Mathf.Atan2(ay.x, ay.y) * Mathf.Rad2Deg, d = h - s.heading; if (d > 180) d -= 360; if (d < -180) d += 360; if (n * dt < turnAt) s.before = at.x; else if (s.turned < 180 && s.turned + d >= 180) s.tactical = at.x - s.before; s.turned += d; s.heading = h; } if (Mathf.Abs(ws.z) > 1e-4f) s.circle = 2 * s.speed / Mathf.Abs(ws.z); s.power = inside.power; if (n * dt > seconds - 10) s.rocking = Mathf.Max(s.rocking, spin.magnitude * Mathf.Rad2Deg);
            if (n % (steps / 8) == 0) s.track += string.Format(CultureInfo.InvariantCulture, "\n         {0,5:0} s  list {1,6:0.0}  trim {2,5:0.0}  water {3,6:0} t  {4:0.0} m/s", n * dt, s.list, s.trim, water, s.speed);
            if (n % 3000 == 0) s.speeds += (n == 0 ? "" : ", ") + s.speed.ToString("0.0", CultureInfo.InvariantCulture);
            if (n * dt < reverseAt) from = at; else if (s.stopped == 0 && Vector3.Dot(move, new Vector3(ay.x, ay.y, 0)) <= 0) { s.stopped = n * dt - reverseAt; s.ran = (at - from).magnitude; }
            if (float.IsNaN(s.list) || at.z > f.depth + 15) { s.gone = true; s.goneAt = n * dt; break; }
        }
        s.ms = watch.Elapsed.TotalMilliseconds / steps; return s;
    }
    static Vector3 Turn(Vector3[] R, Vector3 v) { return new Vector3(Vector3.Dot(R[0], v), Vector3.Dot(R[1], v), Vector3.Dot(R[2], v)); }
    static Vector3 Back(Vector3[] R, Vector3 v) { return R[0] * v.x + R[1] * v.y + R[2] * v.z; }

    static string F(float x) { return x.ToString("0.####", CultureInfo.InvariantCulture); }
    static string Json(List<Vector3> v, List<int> t) { return "{\"verts\":[" + string.Join(",", v.Select(p => "[" + F(p.x) + "," + F(p.y) + "," + F(p.z) + "]").ToArray()) + "],\"tris\":[" + string.Join(",", Enumerable.Range(0, t.Count / 3).Select(i => "[" + t[3 * i] + "," + t[3 * i + 1] + "," + t[3 * i + 2] + "]").ToArray()) + "]}"; }

    public static int Main(string[] a)
    {
        if (Environment.GetEnvironmentVariable("SHIP") != null) foreach (string set in Environment.GetEnvironmentVariable("SHIP").Split(',')) typeof(ShipFigures).GetField(set.Split('=')[0]).SetValue(null, double.Parse(set.Split('=')[1], CultureInfo.InvariantCulture));
        foreach (string set in (Environment.GetEnvironmentVariable("SET") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) typeof(WaterFigures).GetField(set.Split('=')[0]).SetValue(null, float.Parse(set.Split('=')[1], CultureInfo.InvariantCulture));      // SET=SideDrag=.5 tries other figures
        foreach (string end in new[] { "essex", "wide" }) if (a[0].EndsWith(end)) { size = end; load = Load.All[end == "wide" ? 1 : 0]; a[0] = a[0].Replace(end, ""); }
        if (a[0].EndsWith("330")) { big = true; size = "330"; a[0] = a[0].Replace("330", ""); }
        float keel; ShipForm f; Sea s; int named = 0, compared = 0;
        switch (a[0])
        {
            case "form":
                f = Form(out keel); var v = new List<Vector3>(); var t = new List<int>(); var parts = new List<string>();
                Console.WriteLine("       full = " + F(f.full) + ", keel = " + F(keel));
                f.Mesh(40, 8, v, t); string hull = Json(v, t); const int Pieces = 10; float proud = 0;
                for (int i = 0; i < Pieces; i++)
                {
                    f.Piece(f.length * (.5f - i / (float)Pieces), f.length * (.5f - (i + 1) / (float)Pieces), 2, 6, v, t); parts.Add(Json(v, t));
                    if (t.Count / 3 > 255) Check(false, "collision piece " + i + " has " + t.Count / 3 + " faces");
                    // KSP makes a piece convex: how far does that stand out past the real side, half way along it?
                    float front = f.length * (.5f - i / (float)Pieces), rear = front - f.length / Pieces, middle = (front + rear) / 2;
                    for (float one = 0; one <= f.depth; one += .4f) for (float two = 0; two <= f.depth; two += .4f) proud = Mathf.Max(proud, (f.Half(front, one) + f.Half(rear, two)) / 2 - f.Half(middle, (one + two) / 2));
                }
                Check(proud < (load == null ? 1.5f : 2.5f), string.Format("{0} collision pieces; made convex, they stand out past the real side by at most {1:0.0} m", Pieces, proud));
                if (a.Length > 1) File.WriteAllText(a[1] + "/shape" + size + ".json", "{\"length\":" + F(f.length) + ",\"beam\":" + F(f.beam) + ",\"weight\":" + F(f.weight) + ",\"full\":" + F(f.full) + ",\"vee\":" + F(f.vee) + ",\"keel\":" + F(keel) + ",\"depth\":" + F(f.depth) + ",\"draft\":" + F(f.draft) + ",\"deckLength\":" + F(f.deckLength) + ",\"deckWidth\":" + F(f.deckWidth) + ",\"deckHeight\":" + F(f.deckHeight) + ",\"deckThick\":" + F(f.deckThick) + ",\"hull\":" + hull + ",\"solid\":[" + string.Join(",", parts.ToArray()) + "]}");
                break;
            case "float": s = Sail(120, 30, null, 0, 0, .5f); f = Form(out keel); float lies = f.Floats(f.Water(24), Salt); Check(Mathf.Abs(s.sunk - (lies - keel)) < .1f && s.mostList < .5f && s.rocking < .05f, string.Format("draft {4:0.00} m, in KSP's lighter water {5:0.00}; dropped from half a metre it lies {0:0.00} m off that after 2 minutes, list at most {1:0.0}, turning {2:0.000} degrees/s; {3:0.00} ms a step", s.sunk - (lies - keel), s.mostList, s.rocking, s.ms, f.draft, lies)); break;
            case "drive":
                // the US Navy's own figure for an Essex of this weight is 31.4 knots, books say 33; of the long ship nothing real is known, Forrestal made 34 with the same power
                float real = (big ? 33f : 32.2f) * .5144f; string name = big ? "330 m, 97,000 t, 280,000 hp" : "250 m, 36,960 t, 150,000 hp";
                s = Sail(600, 30, null, 1, 0, 0); Check(Mathf.Abs(s.speed / real - 1) < .1f && Mathf.Abs(s.heading) < 1 && Mathf.Abs(s.trim) < .6f, string.Format("{0}: {1:0.0} m/s ({2:0.0} knots) after 10 minutes of full power, real ships about {3:0}; trim {4:0.00}, {5:0.0} degrees off her course; every minute {6}", name, s.speed, s.speed / .5144f, real / .5144f, s.trim, s.heading, s.speeds));
                break;
            case "slow": s = Sail(900, 30, null, .25f, 0, 0); f = Form(out keel); Check(s.speed > (big ? 10 : 9.5f) && s.speed < 13, string.Format("a quarter of the power: {0:0.0} m/s ({1:0} knots)", s.speed, s.speed / .5144f)); break;
            case "turn": s = Sail(1000, 30, null, 1, 35, 0, 1e9f, 400); Check(s.turned > 180 && s.mostList < 20 && (big || Mathf.Abs(s.tactical / 700 - 1) < .1f), string.Format("rudder hard to starboard at full speed: turned about after {0:0} m sideways, {1:0.0} ship's lengths{2}; then circles of {3:0} m at {4:0.0} m/s; listed at most {5:0.0}", s.tactical, s.tactical / Form(out keel).length, big ? "" : " (Essex: 700 m at 30 knots)", s.circle, s.speed, s.mostList)); break;
            case "load0": case "load1": case "load2": case "load3": case "load4":
                // the same loads as in the designer's window: does the hull's shape give the steadiness the window's rule gives? And how far does she lean when she turns at full speed?
                load = Load.All[a[0][4] - '0']; f = Form(out keel); WaterHull water = f.Water(24); float over = f.Steady(water, 1.025f, keel);
                Check(Mathf.Abs(over - load.steady) < .12f, string.Format("{0}: {1:0} t, draft {2:0.00} m, metacentric height {3:0.00} m by her shape, {4:0.00} by the window", load.name, load.weight, f.Floats(water, 1.025f), over, load.steady));
                s = Sail(700, 30, null, 1, 35, 0, 1e9f, 400);
                if (load.steady < 0) Check(s.gone || s.mostList > 45, "       rolls over by herself, as the window says: list " + s.mostList.ToString("0"));
                else Check(!s.gone && s.list < 0 && Mathf.Abs(s.mostList / load.found - 1) < .1f, string.Format("       leans outward in the turn, at most {0:0.0} degrees and {1:0.0} at the end at {2:0.0} m/s; the window says {3:0.0}", s.mostList, -s.list, s.speed, load.lean));
                break;
            case "incline0": case "incline1": case "incline2": case "incline3":
                // the same steps as the KSP test "ship stability": lean her by a known moment, then let go and time her rolls
                load = Load.All[a[0][7] - '0']; f = Form(out keel); over = f.Steady(f.Water(24), Salt, keel); shifted = f.weight * over * Mathf.Sin(2 * Mathf.Deg2Rad); until = 120; s = Sail(240, 30, null, 0, 0, 0);
                float leans = s.lists.Skip(450).Take(150).Average(), by = shifted / f.weight / Mathf.Sin(leans * Mathf.Deg2Rad); var roll = s.lists.Skip(600).ToList(); var cross = Enumerable.Range(1, roll.Count - 1).Where(i => roll[i - 1] * roll[i] < 0).ToList();
                float period = cross.Count < 2 ? 0 : 2 * .2f * (cross[1] - cross[0]), formula = 2 * Mathf.PI * f.beam * .4f * Mathf.Sqrt(1.2f / (9.81f * over));
                Check(Mathf.Abs(by - over) < .1f && Mathf.Abs(by - load.steady) < .2f && Mathf.Abs(period / formula - 1) < .25f, string.Format("{0}: {1:0} t x m lean her {2:0.00} degrees, so the metacentric height is {3:0.00} m (shape {4:0.00}, window {5:0.00}); rolls in {6:0} s, by the formula {7:0}", load.name, shifted, leans, by, over, load.steady, period, formula));
                break;
            case "fire":
                // every bomb of the mod: weight and charge as in its .cfg (read by run.sh)
                foreach (string row in (Environment.GetEnvironmentVariable("BOMBS") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] w3 = row.Split(','); float tnt = float.Parse(w3[2], CultureInfo.InvariantCulture), kg = float.Parse(w3[1], CultureInfo.InvariantCulture) * 1000; bool steel = w3[0].EndsWith("type99") || w3[0].EndsWith("fritzx"), says = Bomb.Kind(0, tnt, kg) == BombKind.ArmorPiercing;
                    if (says != steel) Check(false, w3[0] + ": charge " + (tnt / kg).ToString("0.00") + " of its weight, taken for " + (says ? "armor-piercing" : "high-explosive"));
                    named++;
                }
                Check(named >= 20, named + " bombs of the mod told apart by weight: Type 99 and Fritz X pierce armor, the others don't");
                Check(Bomb.Kind(120, 200, 500) == BombKind.ArmorPiercing && Bomb.Kind(45, 20, 500) == BombKind.HighExplosive && Bomb.Kind(0, 200, 0) == BombKind.HighExplosive, "what a bomb says of itself counts more than its weight; an unknown one is high-explosive");
                // the window's own figures for its Essex (tests/window_fire.js): minutes | fire | hit points | share of 52 aircraft lost
                Func<BombKind, float, BombHit> falls = (kind, along) => Bomb.Strike(kind, 0, kind == BombKind.ArmorPiercing ? 70 : 220, 0, 64, 38, along > -107 && along < 92, along > -70 && along < 20, Mathf.Abs(along) < 75, true, false);
                foreach (string row in (Environment.GetEnvironmentVariable("WINDOW") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] c = row.Split(':'); var b = new Blaze(); foreach (char one in c[0]) b.Hit(falls(one == 'A' ? BombKind.ArmorPiercing : BombKind.HighExplosive, 0)); float now = 0, offFire = 0, offLeft = 0; string told = ""; compared++;
                    foreach (string point in c[1].Split(' ')) { float[] q = point.Split('/').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray(); while (now < q[0] - .01f) { b.Step(.1f, 1); now += .1f; } offFire = Mathf.Max(offFire, Mathf.Abs(b.fire - q[1])); offLeft = Mathf.Max(offLeft, Mathf.Abs(b.left - q[2]) / b.full); told = string.Format("{0:0} hit points left after {1:0} minutes, the window {2:0}", b.left, q[0], q[2]); }
                    Check(offFire < .03f && offLeft < .02f, string.Format("{0} ({1}): {2}; the fire differs by at most {3:0.000}", c[0].Replace("H", "high-explosive ").Replace("A", "armor-piercing ").Trim(), falls(c[0][0] == 'A' ? BombKind.ArmorPiercing : BombKind.HighExplosive, 0).where, told, offFire));
                }
                Check(compared == 4, compared + " fires compared with the window");
                f = Form(out keel); Check(Mathf.Abs(f.Away(new Vector3(-8, 30, -22.2f), 21.6f) - .6f) < .01f && f.Away(new Vector3(0, 0, -18), 21.6f) == 0 && f.Away(new Vector3(30, 0, -22), 21.6f) > 14 && Mathf.Abs(f.Away(new Vector3(0, 0, -61.6f), 21.6f) - 40) < .01f, "a bomb on the flight deck or in the hangar counts as a hit, one in the sea beside her does not");
                var doomed = new Blaze { left = 900, fire = 1 }; float lasts = 0; while (!doomed.BurntOut && lasts < 600) { doomed.Step(.1f, 0); lasts += .1f; } Check(doomed.BurntOut && doomed.left == 0 && lasts > 3 && lasts < 20, "with 900 hit points and a full fire she is burnt out after " + lasts.ToString("0") + " minutes, and never below nothing");
                break;
            case "lashed":
                // 2.7 t on a deck that leans 13 degrees, in a turn and in the wind; its tires give way like KSP's did, .1 m/s under a steady pull of .3 m/s2. Loose, then lashed, then a push that must part the lashings
                Func<float, bool, float, Vector3> parked = (pull, lash, time) => { Vector3 x = Vector3.zero, u = Vector3.zero; for (float n = 0; n < time; n += .02f) { Vector3 push = new Vector3(pull, -.15f, 0) - u * 3 + (lash && !Lashing.Parted(x) ? Lashing.Pull(x, u) : Vector3.zero); u += push * .02f; x += u * .02f; } return x; };
                float slope = 9.81f * Mathf.Sin(13 * Mathf.Deg2Rad) + .6f; Vector3 loose = parked(.3f, false, 300), tied = parked(slope, true, 300), torn = parked(8, true, 10);
                Check(loose.magnitude > 20 && tied.magnitude < .05f && torn.magnitude > 1, string.Format("a parked aircraft creeps {0:0} m in 5 minutes when loose; lashed it moves {1:0.0} cm, leaning 13 degrees in a turn; pushed with 8 m/s2 it tears loose", loose.magnitude, tied.magnitude * 100));
                break;
            case "stow":
                // a tail-wheel aircraft that stands across the deck of a leaning ship, nose up 11 degrees: written down, read back in a country that writes 1,5, and put elsewhere, nose ahead
                float up11 = 11 * Mathf.Deg2Rad, way = 70 * Mathf.Deg2Rad; var ahead0 = new Vector3(Mathf.Sin(way) * Mathf.Cos(up11), Mathf.Cos(way) * Mathf.Cos(up11), -Mathf.Sin(up11)); var roof0 = new Vector3(Mathf.Sin(way) * Mathf.Sin(up11), Mathf.Cos(way) * Mathf.Sin(up11), Mathf.Cos(up11));
                var put = new Stowed { name = "Spitfire, IX", crew = "Jebediah Kerman", tons = 2.9f, size = new Vector3(11.2f, 9.5f, 3.5f) }; put.Stands(new Vector3(4, -30, -27.85f), ahead0, roof0, 26.2f);
                var home = System.Threading.Thread.CurrentThread.CurrentCulture; System.Threading.Thread.CurrentThread.CurrentCulture = new CultureInfo("de-DE"); var lines = put.Write(); Stowed got = Stowed.Read(k => lines[k]); System.Threading.Thread.CurrentThread.CurrentCulture = home;
                Check(got.name == put.name && got.crew == put.crew && got.tons == put.tons && got.high == put.high && (got.nose - put.nose).magnitude == 0 && (got.roof - put.roof).magnitude == 0 && (got.size - put.size).magnitude == 0, "what is written down reads back the same, also where figures have commas");
                Vector3 again = got.Place(0, 25, 26.2f, .03f); Check(Mathf.Abs(-again.z - 27.88f) < .001f && Mathf.Abs(got.nose.x) < 1e-5f && Mathf.Abs(Mathf.Asin(-got.nose.z) - up11) < 1e-4f && Mathf.Abs(Vector3.Dot(got.nose, got.roof)) < 1e-5f && Mathf.Abs(got.roof.x) < 1e-5f, "it stands as high and as far nose up as before, now dead ahead");
                Func<float, float, float, float, int, string> ask = (wide, along, high, tons, aboard) => Stowed.Refused(new Vector3(wide, along, high), tons, aboard, 20, 14.6f, 13.4f, 5.3f, 12.7f);
                Check(ask(11.2f, 9.5f, 3.5f, 2.9f, 0) == null && ask(12, 14, 3.5f, 5, 0) == null && ask(31.1f, 17.9f, 6, 17, 0) != null && ask(11, 9, 5.4f, 3, 0) != null && ask(11, 9, 3, 13, 0) != null && ask(11, 9, 3, 3, 20) != null, "a Spitfire goes below; a Lancaster, one too tall, one too heavy and the 21st do not");
                var then = new[] { "parts = 21", "wing 1 hit points = 812.5", "wing 2 hit points = 812.5", "tank 3 AvGas = 120.25", "ai 4 team = A" };
                Check(Stowed.Differ(then, then).Count == 0 && Stowed.Differ(then, new[] { "parts = 21", "wing 1 hit points = 812.6", "wing 2 hit points = 1000", "tank 3 AvGas = 120.25", "gun 5 shells = 3" }).Count == 3, "the comparison finds a mended wing, a lost line and a new one, and forgives rounding");
                break;
            case "stop": s = Sail(1100, 30, null, 1, 0, 0, 500); Check(s.stopped > 60 && s.stopped < 560, string.Format("full astern from full speed: stops after {0:0} s and {1:0} m, {2:0.0} ship's lengths", s.stopped, s.ran, s.ran / Form(out keel).length)); break;
            case "one": s = Sail(1200, 30, i => i.Hit(true, 0, 4.2f, 12, 9, 0), 0, 0, 0); Check(!s.gone && s.list > 1 && s.list < 12, "one torpedo to starboard: afloat after 10 hours of flooding" + s.track); break;
            case "port": s = Sail(600, 60, i => { foreach (float y in new[] { -60f, -25f, 10f, 45f, 75f }) i.Hit(false, y, 4.2f, 12, 9, 1); }, 0, 0, 0); Check(s.gone && s.mostList > 8, "five torpedoes to port: " + (s.gone ? "gone after " + s.goneAt.ToString("0") + " s" : "still afloat") + s.track); break;
            case "both": s = Sail(900, 60, i => { foreach (float y in new[] { -60f, -10f, 40f }) { i.Hit(false, y, 4.2f, 12, 9, 1); i.Hit(true, y, 4.2f, 12, 9, 1); } }, 0, 0, 0); Check(s.water > 20000 || s.gone, "three to each side: " + (s.gone ? "gone after " + s.goneAt.ToString("0") + " s" : "still afloat") + ", most list " + s.mostList.ToString("0") + s.track); break;
            case "bow": s = Sail(900, 60, i => { foreach (float y in new[] { 110f, 90f, 70f, 50f }) { i.Hit(false, y, 4.2f, 12, 9, 1); i.Hit(true, y, 4.2f, 12, 9, 1); } }, 0, 0, 0); Check(s.trim > 2, "bow torn open: trim " + s.trim.ToString("0.0") + " by the bow" + s.track); break;
            case "near":
                f = Form(out keel); float worst = 0, beside = 0; var dice = new System.Random(5); var spots = new List<Vector3>();
                for (int i = 0; i < 60; i++) spots.Add(new Vector3((float)dice.NextDouble() * 50 - 25, (float)dice.NextDouble() * 290 - 145, 6 - (float)dice.NextDouble() * 24));
                foreach (Vector3 p in spots)
                {
                    float found = (f.Nearest(p) - p).magnitude, least = float.MaxValue; if (Mathf.Abs(p.x) < f.Half(p.y, -p.z)) continue;
                    for (float y = -125; y <= 125; y += .5f) for (float up = 0; up <= f.depth; up += .2f) { float half = f.Half(y, up), x = up < .01f || up > f.depth - .1f ? Mathf.Min(Mathf.Abs(p.x), half) : half; least = Mathf.Min(least, (new Vector3(x, y, -up) - new Vector3(Mathf.Abs(p.x), p.y, p.z)).magnitude); }
                    worst = Mathf.Max(worst, Mathf.Abs(found - least));
                }
                Vector3 mark13 = new Vector3(-f.beam / 2 - .4f, 40, -4), spot = f.Nearest(mark13); beside = (spot - mark13).magnitude;
                Check(worst < .25f, string.Format("the nearest point of the hull is found to within {0:0.00} m", worst));
                float across = f.beam / 2 + .4f - f.Half(40, 4);
                Check(beside <= across + .01f && beside > across * .8f && Mathf.Abs(spot.y - 40) < 1 && spot.x < 0, string.Format("the charge 40 m ahead lies {0:0.0} m from the hull ({2:0.0} straight across), nearest {1:0.0} m ahead", beside, spot.y, across)); break;
            case "hole":
                float w, h; int inward; Hole.Size(320, true, out w, out h, out inward); Check(w > 11 && w < 13.5f && h > 8 && h < 10 && inward == 1, string.Format("a torpedo of 320 kg tears {0:0.0} x {1:0.0} m", w, h)); Hole.Size(130, false, out w, out h, out inward); Check(w < 4 && inward == 0, string.Format("a 130 kg bomb above water {0:0.0} x {1:0.0} m", w, h));
                f = Form(out keel); var inside = Inside(f); Check(inside.Hit(true, 0, 4.2f, 12, 9, 0) > 0 && inside.Rooms.Where(r => r.hole > 0).All(r => r.lane == 2), "a hit to starboard opens only starboard rooms"); inside.Mend(); Check(inside.Holed == 0, "mended");
                inside.Hit(false, 0, 4.2f, .05f, .05f, 0); Vector3 m; for (int i = 0; i < 300; i++) inside.Step(new Vector3(0, 0, -1), -f.draft, 6); Check(inside.Weigh(out m) < 300, "a 50 mm shot lets in little: " + inside.Weigh(out m).ToString("0") + " t in half an hour"); break;
        }
        return bad ? 1 : 0;
    }
}
