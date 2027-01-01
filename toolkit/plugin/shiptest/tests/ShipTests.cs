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
    static ShipForm Form(out float keel) { var f = new ShipForm(); keel = f.Solve(2.6f); return f; }
    static Flooding Inside(ShipForm f) { return new Flooding(f, 16, new[] { -1f, -.72f, .72f, 1f }, 9.8f, .004f, .01f); }

    class Sea
    {
        public float list, trim, sunk, water, speed, mostList, heading, rocking; public bool power = true, gone; public float goneAt; public string track = "";
        public double ms;
    }

    // hurry: seconds of flooding in one of the game; order: shot into it after one second; push: throttle; turn: rudder in degrees
    static Sea Sail(float seconds, float hurry, Action<Flooding> order, float throttle, float turn, float drop)
    {
        float keel; ShipForm f = Form(out keel); WaterHull hull = f.Water(24); Flooding inside = Inside(f); var push = new WaterForce(); var s = new Sea(); var G = new Vector3(0, 0, -keel);
        // rows: world x, y, and z down, of the hull's axes; the place is that of the centre of mass
        var R = new[] { Vector3.right, Vector3.up, new Vector3(0, 0, 1) }; Vector3 at = new Vector3(0, 0, f.draft - keel - drop), move = Vector3.zero, spin = Vector3.zero, moment; const float dt = .02f; float due = 0;
        var watch = new System.Diagnostics.Stopwatch(); int steps = (int)(seconds / dt); bool done = false; float kx = f.length * .25f, ky = f.beam * .4f;
        for (int n = 0; n < steps; n++)
        {
            if (!done && n * dt >= 1) { done = true; if (order != null) order(inside); }
            watch.Start(); Vector3 up = Back(R, new Vector3(0, 0, -1)); float height = -(at - Turn(R, G)).z; due += dt; if (due >= .2f) { inside.Step(up, height, due * hurry); due = 0; }
            float water = inside.Weigh(out moment), mass = f.weight + water; Vector3 v = Back(R, move);
            hull.Push(new WaterState { up = up, height = height, velocity = v + Vector3.Cross(spin, -G), spin = spin, gravity = 9.81f, density = 1.025f, step = dt, mass = mass }, push); watch.Stop();
            Vector3 force = push.force + up * (-mass * 9.81f), torque = push.torque - Vector3.Cross(G, push.force);
            if (water > 0) torque += Vector3.Cross(moment / water - G, up * (-water * 9.81f));
            if (throttle != 0 && inside.power) { Vector3 screw = new Vector3(0, -f.length * .45f, -f.draft * .3f), t = Vector3.up * (throttle * 150000 * .7457f * .6f / Mathf.Max(8, Mathf.Abs(v.y))); force += t; torque += Vector3.Cross(screw - G, t); }
            if (turn != 0) { Vector3 r = new Vector3(0, -f.length * .46f, -f.draft * .45f), flow = v + Vector3.Cross(spin, r - G), t = WaterFigures.Rudder(flow, turn, 45, 1.025f); force += t; torque += Vector3.Cross(r - G, t); }
            move += Turn(R, force) * (dt / mass); at += move * dt;
            var I = new Vector3(kx * kx * mass, ky * ky * 1.2f * mass, kx * kx * mass); torque -= Vector3.Cross(spin, new Vector3(spin.x * I.x, spin.y * I.y, spin.z * I.z));
            spin += new Vector3(torque.x / I.x, torque.y / I.y, torque.z / I.z) * dt;
            Vector3 ax = new Vector3(R[0].x, R[1].x, R[2].x), ay = new Vector3(R[0].y, R[1].y, R[2].y), ws = Turn(R, spin); ax += Vector3.Cross(ws, ax) * dt; ay += Vector3.Cross(ws, ay) * dt; ay = ay.normalized; ax = (ax - ay * Vector3.Dot(ax, ay)).normalized; Vector3 az = Vector3.Cross(ax, ay);
            R[0] = new Vector3(ax.x, ay.x, az.x); R[1] = new Vector3(ax.y, ay.y, az.y); R[2] = new Vector3(ax.z, ay.z, az.z);
            Vector3 u = Back(R, new Vector3(0, 0, -1)); s.list = Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg; s.trim = -Mathf.Asin(Mathf.Clamp(u.y, -1, 1)) * Mathf.Rad2Deg; s.mostList = Mathf.Max(s.mostList, Mathf.Abs(s.list));
            s.sunk = at.z; s.water = water; s.speed = move.magnitude; s.heading = Mathf.Atan2(ay.x, ay.y) * Mathf.Rad2Deg; s.power = inside.power; if (n * dt > seconds - 10) s.rocking = Mathf.Max(s.rocking, spin.magnitude * Mathf.Rad2Deg);
            if (n % (steps / 8) == 0) s.track += string.Format(CultureInfo.InvariantCulture, "\n         {0,5:0} s  list {1,6:0.0}  trim {2,5:0.0}  water {3,6:0} t  {4:0.0} m/s", n * dt, s.list, s.trim, water, s.speed);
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
        float keel; ShipForm f; Sea s;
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
                Check(proud < 1.5f, string.Format("{0} collision pieces; made convex, they stand out past the real side by at most {1:0.0} m", Pieces, proud));
                if (a.Length > 1) File.WriteAllText(a[1] + "/shape.json", "{\"full\":" + F(f.full) + ",\"keel\":" + F(keel) + ",\"depth\":" + F(f.depth) + ",\"draft\":" + F(f.draft) + ",\"deckLength\":" + F(f.deckLength) + ",\"deckWidth\":" + F(f.deckWidth) + ",\"deckHeight\":" + F(f.deckHeight) + ",\"deckThick\":" + F(f.deckThick) + ",\"hull\":" + hull + ",\"solid\":[" + string.Join(",", parts.ToArray()) + "]}");
                break;
            case "float": s = Sail(120, 30, null, 0, 0, .5f); f = Form(out keel); Check(Mathf.Abs(s.sunk - (f.draft - keel)) < .1f && s.mostList < .5f && s.rocking < .05f, string.Format("dropped from half a metre it lies {0:0.00} m off its draft after 2 minutes, list at most {1:0.0}, turning {2:0.000} degrees/s; {3:0.00} ms a step", s.sunk - (f.draft - keel), s.mostList, s.rocking, s.ms)); break;
            case "drive": s = Sail(300, 30, null, 1, 0, 0); float straight = s.speed; Sea turning = Sail(100, 30, null, 1, 35, 0);
                Check(straight > 12 && straight < 18 && Mathf.Abs(s.heading) < 1, string.Format("full power for 5 minutes: {0:0.0} m/s ({1:0} knots; the real ship 33), {2:0.0} degrees off its course", straight, straight / .5144f, s.heading));
                Check(turning.heading > 5, string.Format("rudder hard to starboard for 100 s: {0:0} degrees to starboard, list {1:0.0}", turning.heading, turning.list)); break;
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
