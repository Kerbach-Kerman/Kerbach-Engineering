// Dives, steers and surfaces submarines without KSP: her weight, the water on her and her own forces, in the plane through keel and course. Roll is looked at by itself.
using System; using System.Collections.Generic; using System.Globalization; using System.Linq; using KerbachEngineering.Design; using KerbachEngineering.Ships; using KerbachEngineering.Water; using UnityEngine;
class Dip
{
    public SubBody b; public float wrong, lazy = .055f, held, air; public float t, x, z, pitch, u, w, q, ask = 1, density, hurry = 1; float due; readonly WaterForce push = new WaterForce(); public Vector3 torque;     // lazy: her turning inertia over mass x length squared; held: share of her pitching that is lost each second; air: kN for each (m/s)2 that KSP's air takes, also under water. wrong: m/s2 that the game takes off her weight and the water does not know of; z: of the centre of mass over the sea; u ahead, w up, in the hull's axes; pitch: bow up
    public Dip(SubBody body, float density, float knots) { b = body; this.density = density; b.Sea(density); b.dive.air = b.dive.cap * 1.3f; u = knots * .5144f; z = b.mass - b.Floats(density); b.drive.now = knots > 0 ? 1 : 0; }
    public float Keel { get { return -(z - b.mass * Mathf.Cos(pitch)); } } public float Knots { get { return u / .5144f; } } public float Rise { get { return u * Mathf.Sin(pitch) + w * Mathf.Cos(pitch); } }
    public void Run(float seconds, Func<bool> till = null, Action each = null)
    {
        const float dt = .05f; for (float end = t + seconds; t < end; t += dt)
        {
            float s = Mathf.Sin(pitch), c = Mathf.Cos(pitch); var up = new Vector3(0, s, -c); float height = -Keel; due += dt; if (due >= .2f) { b.Flood(up, height, due, hurry); due = 0; }
            Vector3 moment; float inside = b.Weigh(out moment), m = b.weight + inside; var com = new Vector3(0, 0, -b.mass); var state = new WaterState { up = up, height = height, velocity = new Vector3(0, u, -w), spin = new Vector3(-q, 0, 0), gravity = 9.81f, density = density, step = dt, mass = m };
            // the origin moves otherwise than the centre of mass when she pitches; KSP's module gives the water the speed of the origin
            state.velocity += Vector3.Cross(state.spin, -com); b.hull.Push(state, push); Vector3 force = push.force; torque = push.torque - Vector3.Cross(com, push.force); b.Push(state, ask, (at, f) => { force += f; torque += Vector3.Cross(at - com, f); });
            force.y -= air * u * Mathf.Abs(u); force -= up * (m * (9.81f - wrong)); if (inside > 0) torque += Vector3.Cross(moment / inside - com, up * (-inside * 9.81f));
            float L = b.form.L, inertia = m * L * L * lazy; u += (force.y / m - q * w) * dt; w += (-force.z / m + q * u) * dt; q += -torque.x / inertia * dt; q *= 1 - held * dt; pitch += q * dt; z += (u * Mathf.Sin(pitch) + w * Mathf.Cos(pitch)) * dt; x += u * dt; if (each != null) each(); if (till != null && till()) return;
        }
    }
}
static class DiveTests
{
    static bool bad; static void Check(bool good, string what) { if (!good) bad = true; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }
    static SubBody Body(string name) { var s = SubDesign.Boats.First(x => x.title == name); var plan = new SubPlan(SubDesign.Parse(s.set)); var m = new ShipModel(); for (int i = 0; i < plan.d.shafts; i++) m.screws.Add(new Vector3(plan.d.shafts == 1 ? 0 : i % 2 == 0 ? 1.8f : -1.8f, 1.4f, plan.r.form.Stern * .9f)); return new SubBody(plan, m) { Pace = 1 }; }
    static string N(float v, int p = 1) { return v.ToString("F" + p, CultureInfo.InvariantCulture); }
    static int Main(string[] a)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; if (a[0] == "trace") { Trace(a[1]); return 0; } foreach (string name in a) One(name); return bad ? 1 : 0;
    }
    static void Trace(string name)
    {
        var s = new Dip(Body(name), 1, 10); float next = 0; Action say = () => { if (s.t < next) return; next = s.t + 10; var d = s.b.dive; Console.WriteLine("{0,5:0} s keel {1,6:0.0} m pitch {2,5:0.0} {3,4:0.0} kn sinks {4,5:0.00} tanks {5,3:0}% quick {6,4:0.0} trim {7,5:0.0} planes {8,3:0} {9,3:0} air {10,3:0}% kWh {11:0}", s.t, s.Keel, s.pitch * 57.3, s.Knots, -s.Rise, d.Tanks * 100, d.quick, d.trim, d.bowPlane, d.sternPlane, 100 * d.bottles / d.bottlesFull, d.kwh); };
        s.Run(20, null, say); s.b.dive.order = s.b.dive.peri; s.Run(160, null, say); s.b.dive.order = 60; s.ask = .3f; s.Run(200, null, say); s.b.dive.order = 0; s.Run(250, null, say);
    }
    static void One(string name)
    {
        SubBody b = Body(name); var q = b.dive; var r = b.r; Console.WriteLine("       " + name + ": " + N(b.weight, 0) + " t, " + N(b.hull.volume, 0) + " m3, tanks " + N(q.cap, 0) + " m3, periscope depth " + N(q.peri) + " m, drag of fittings " + N(b.Tuned, 2));
        // on the surface
        var s = new Dip(b, 1.025f, (float)r.kn * .8f); float gm = b.Steady(1.025f); s.Run(240); Check(Math.Abs(s.Knots / r.kn - 1) < .05 && Math.Abs(s.Keel - r.T) < .6 && Math.Abs(s.pitch) < .03, "on the surface " + N(s.Knots) + " knots (window " + N((float)r.kn) + "), draft " + N(s.Keel, 2) + " m (" + N((float)r.T, 2) + "), " + N(s.pitch * 57.3f) + " degrees"); Check(gm > .1f && Math.Abs(gm - r.gm) < .12, "metacentric height " + N(gm, 2) + " m (window " + N((float)r.gm, 2) + ")");
        // the alarm: from cruising speed to periscope depth, in Kerbin's sea
        foreach (float sea in new[] { 1f, 1.025f })
        {
            b = Body(name); q = b.dive; s = new Dip(b, sea, Mathf.Min(10, (float)r.kn * .7f)); s.ask = .5f; s.Run(30); float from = s.t; q.order = q.peri + 3; q.crash = true; s.ask = 1; float steep = 0, deepest = 0; s.Run(200, () => s.Keel >= q.deck + .3f, () => steep = Mathf.Min(steep, s.pitch)); float gone = s.t - from; q.crash = false; s.Run(180, null, () => { deepest = Mathf.Max(deepest, s.Keel); steep = Mathf.Min(steep, s.pitch); });
            Check(gone > .5 * r.dive && gone < 1.5 * r.dive && deepest < q.peri + 15 && steep > -.33f, "sea of " + N(sea, 3) + ": tower under after " + N(gone, 0) + " s (window " + N((float)r.dive, 0) + "), at most " + N(-steep * 57.3f, 0) + " degrees down, " + N(deepest - q.peri - 3) + " m past the order"); Check(Mathf.Abs(s.Keel - q.peri - 3) < 1 && Mathf.Abs(s.pitch) < .06f, "holds " + N(q.peri + 3) + " m: " + N(s.Keel) + " m, " + N(s.pitch * 57.3f) + " degrees");
            if (sea > 1) break; s.Run(240); Check(Math.Abs(s.Knots / r.knd - 1) < .08, "dived " + N(s.Knots) + " knots (window " + N((float)r.knd) + ")");
            // deep and slow
            float deep = Mathf.Min((float)r.safe, 100); q.order = deep; s.ask = .12f; s.Run(700); float low = s.Keel, high = s.Keel; s.Run(200, null, () => { low = Mathf.Max(low, s.Keel); high = Mathf.Min(high, s.Keel); }); Check(low < deep + 3 && high > deep - 3, "at " + N(s.Knots) + " knots holds " + N(deep, 0) + " m between " + N(high) + " and " + N(low));
            s.ask = 0; s.Run(500); low = high = s.Keel; s.Run(300, null, () => { low = Mathf.Max(low, s.Keel); high = Mathf.Min(high, s.Keel); }); Check(low < deep + 8 && high > deep - 8, "stopped, hangs between " + N(high) + " and " + N(low) + " m, trim " + N(q.trim) + " t");
            // up again
            s.ask = .5f; from = s.t; q.order = 0; float leap = 0; s.Run(600, () => s.Keel < q.draft + 1.2f && q.Tanks < .12f, () => leap = Mathf.Min(leap, s.Keel)); Check(s.Keel < q.draft + 1.3f && s.t - from < 590, "from " + N(deep, 0) + " m afloat again after " + N(s.t - from, 0) + " s, with " + N(100 * q.bottles / q.bottlesFull, 0) + " % of the air left"); s.Run(200); Check(Mathf.Abs(s.Keel - b.Floats(sea)) < .5f && Mathf.Abs(s.pitch) < .04f, "lies at " + N(s.Keel, 2) + " m, dry tanks would give " + N(b.Floats(sea), 2));
        }
        // the orders and times of "ship dives" in ../qa. The water and the game disagree a little about her weight, as KSP did in the first run (.051 m/s2, the turning of Kerbin): her crew must find the right trim by themselves
        foreach (float wrong in new[] { 0, .051f, -.051f })
        {
            b = Body(name); q = b.dive; s = new Dip(b, 1, 0) { wrong = wrong }; s.Run(20); s.ask = 1; s.Run(60); q.order = q.peri; q.crash = true; float lowest = 0; s.Run(180, null, () => lowest = Mathf.Max(lowest, s.Keel)); float held = s.Keel; q.order = q.peri + 10; s.Run(130); float fast = s.Knots; q.crash = false; float deep = Mathf.Min((float)r.safe * .8f, 100); s.ask = .25f; q.order = deep; s.Run(300); float low = s.Keel, high = s.Keel; s.Run(60, null, () => { low = Mathf.Max(low, s.Keel); high = Mathf.Min(high, s.Keel); });
            s.ask = 0; s.Run(120); float low2 = s.Keel, high2 = s.Keel; s.Run(60, null, () => { low2 = Mathf.Max(low2, s.Keel); high2 = Mathf.Min(high2, s.Keel); });
            Check((wrong == 0 ? Mathf.Abs(held - q.peri) < 1.5f && lowest < q.peri + 6 : held > q.peri - 2.2f && held < q.peri * 1.35f) && Math.Abs(fast / r.knd - 1) < .08 && low < deep + 4 && high > deep - 4 && low2 < deep + 4 && high2 > deep - 4, (wrong == 0 ? "the KSP test, right weight: " : wrong > 0 ? "half a percent too light: " : "half a percent too heavy: ") + N(held) + " m at periscope depth " + N(q.peri) + ", then between " + N(high) + " and " + N(low) + " m, stopped between " + N(high2) + " and " + N(low2) + ", " + N(deep, 0) + " ordered, " + N(fast) + " knots, " + N(s.pitch * 57.3f) + " degrees");
        }
        // KSP's boats swung wider than these in the second run, the more the longer: most like one that is slower to begin and to stop pitching. She must settle with all of it
        float over = 0, off = 0, swing = 0; foreach (var c in new[] { new[] { .15f, 0 }, new[] { .3f, 0 }, new[] { .3f, .1f } })
        {
            b = Body(name); q = b.dive; s = new Dip(b, 1, 0) { lazy = c[0], held = c[1], air = .2f * Mathf.Pow(b.form.L / 67, 2), ask = 0 }; s.Run(20); s.ask = 1; s.Run(60); q.order = q.peri; q.crash = true; s.Run(180, null, () => over = Mathf.Max(over, s.Keel - q.peri)); off = Mathf.Max(off, Mathf.Abs(s.Keel - q.peri));
            float low = s.Keel, high = s.Keel; s.Run(150, null, () => { low = Mathf.Max(low, s.Keel); high = Mathf.Min(high, s.Keel); }); swing = Mathf.Max(swing, low - high);
        }
        Check(over < 4.5f && off < 1.3f && swing < 2.5f, "slow to pitch, as in KSP: " + N(over) + " m past periscope depth, " + N(off) + " m off after 180 s, then swings by " + N(swing) + " m");
        // blown up with everything, motors dead
        b = Body(name); q = b.dive; s = new Dip(b, 1, 3); q.order = Mathf.Min((float)r.safe, 80); s.ask = 1; s.Run(400); s.ask = 0; for (int i = 0; i < b.drive.lost.Length; i++) b.drive.lost[i] = true; float t0 = s.t, start = s.Keel; q.order = 0; q.blow = true; s.Run(400, () => s.Keel < q.deck - 1); Check(s.Keel < q.deck, "without engines blown up from " + N(start, 0) + " m in " + N(s.t - t0, 0) + " s");
        // a battery run flat brings her up by itself
        b = Body(name); b.Pace = 60; q = b.dive; s = new Dip(b, 1, 3); q.order = 50; s.ask = 1; s.Run(900, () => q.empty); bool told = q.empty; s.Run(300, () => s.Keel < q.deck - 1); Check(told && s.Keel < q.deck, "with a flat battery she comes up");
        // upright at every stage between afloat and dived
        float worst = 9; string when = ""; b = Body(name); q = b.dive; b.Sea(1); for (int i = 0; i <= 20; i++)
        {
            float share = i / 20f; q.air = 0; var push = new WaterForce(); float water = q.cap * share, all = b.weight + water, lo = 0, hi = b.Top + 30; for (int k = 0; k < 30; k++) { float m = (lo + hi) / 2; b.hull.Push(Lie(m, 0), push); if (push.floating > all * 9.81f * 1.0002f) hi = m; else lo = m; }
            float deg = 2, arm; b.hull.Push(Lie(lo, deg), push); float kg = (b.weight * b.mass + water * q.tankUp) / all; arm = Mathf.Abs(push.torque.y) / (push.floating * Mathf.Sin(deg * Mathf.Deg2Rad)) - kg; if (arm < worst) { worst = arm; when = N(share * 100, 0) + " % full"; }
        }
        Check(worst > .03f, "rights herself at every stage of the dive, least with tanks " + when + ": " + N(worst, 2) + " m");
        // hurt
        b = Body(name); q = b.dive; s = new Dip(b, 1, 3); q.order = 40; s.ask = .5f; s.Run(300); var hit = b.Struck("Depth charge", new Vector3(2, 0, -3), 130, 3, 0, 0, true); q.Density = 1; s.Run(300, () => s.Keel > 300); Check(s.Keel > 60 || q.Flooded > 20, "a charge of 130 kg at 3 m: " + hit.Told + "; " + N(q.Flooded, 0) + " m3 of water, " + N(s.Keel, 0) + " m deep after 5 minutes");
        b = Body(name); q = b.dive; s = new Dip(b, 1, 3); q.order = 40; s.ask = .5f; s.Run(300); hit = b.Struck("Depth charge", new Vector3(2, 0, -3), 130, 30, 0, 0, true); s.Run(300); Check(Mathf.Abs(s.Keel - 40) < 3, "the same at 30 m: " + hit.Told + "; she still holds " + N(s.Keel, 0) + " m");
        b = Body(name); q = b.dive; s = new Dip(b, 1, 3); q.order = (float)r.collapse * 1.15f; s.ask = 1; s.Run(1500, () => q.crushed); Check(q.crushed && Mathf.Abs(s.Keel - q.middle - q.collapse) < 8, "ordered too deep she is crushed at " + N(s.Keel, 0) + " m (window " + N((float)r.collapse, 0) + ")"); string saved = b.Write(); b.Mend(); b.Read(saved); Check(b.Write() == saved && q.crushed, "her state saved and read again is the same");
    }
    static WaterState Lie(float draft, float lean) { float a = lean * Mathf.Deg2Rad; return new WaterState { up = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = 1, step = .02f, mass = 1 }; }
}
