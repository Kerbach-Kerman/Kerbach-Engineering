// Tests of WaterHull.cs without KSP: buoyancy against plain geometry, planing against Savitsky's formulas for prismatic hulls.
using System;
using System.Collections.Generic;
using KerbachEngineering.Water;
using UnityEngine;

static class WaterHullTests
{
    static int bad;
    static void Near(string what, float is_, float should, float within)
    {
        bool ok = Mathf.Abs(is_ - should) <= within;
        if (!ok) bad++;
        Console.WriteLine((ok ? "ok    " : "WRONG ") + what + ": " + is_.ToString("0.####") + ", should be " + should.ToString("0.####"));
    }

    // a prism along y from a half outline: x, z (z towards the belly), top to bottom
    static WaterHull Prism(float length, int strips, params Vector2[] half)
    {
        var ring = new List<Vector2>(half);
        for (int i = half.Length - 1; i >= 0; i--) if (half[i].x > 0) ring.Add(new Vector2(-half[i].x, half[i].y));
        var v = new List<Vector3>(); var t = new List<int>(); int n = ring.Count;
        foreach (float y in new[] { -length / 2, length / 2 }) foreach (Vector2 p in ring) v.Add(new Vector3(p.x, y, p.y));
        Vector3 inside = Vector3.zero; foreach (Vector3 p in v) inside += p / v.Count;
        Action<int, int, int> face = (a, b, c) => { if (Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), v[a] - inside) < 0) { int s = b; b = c; c = s; } t.Add(a); t.Add(b); t.Add(c); };
        for (int i = 0; i < n; i++) { int j = (i + 1) % n; face(i, j, n + i); face(j, n + j, n + i); }
        for (int i = 1; i + 1 < n; i++) { face(0, i, i + 1); face(n, n + i, n + i + 1); }
        return WaterHull.From(v, t, strips);
    }

    static WaterState Still(float height, float roll = 0, float pitch = 0)
    {
        // roll and pitch in degrees; the belly is +z, so up is -z
        Vector3 up = new Vector3(Mathf.Sin(roll * Mathf.Deg2Rad), Mathf.Sin(pitch * Mathf.Deg2Rad), -Mathf.Cos(roll * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad)).normalized;
        return new WaterState { up = up, height = height, gravity = 9.81f, density = 1, step = .02f, mass = 1000 };
    }

    // lift over (rho/2 U2 b2), and the centre of pressure's distance from the transom over the mean wet length
    static void Savitsky(float beta, float trim, float lambda, float cv, out float lift, out float at)
    {
        float cl0 = Mathf.Pow(trim, 1.1f) * (.012f * Mathf.Sqrt(lambda) + .0055f * Mathf.Pow(lambda, 2.5f) / (cv * cv));
        lift = cl0 - .0065f * beta * Mathf.Pow(cl0, .6f);
        at = .75f - 1 / (5.21f * cv * cv / (lambda * lambda) + 2.39f);
    }

    static int Main()
    {
        // SET=PileUp=1.4,AddedMass=.9 tries other figures
        foreach (string set in (Environment.GetEnvironmentVariable("SET") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            typeof(WaterFigures).GetField(set.Split('=')[0]).SetValue(null, float.Parse(set.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture));
        var f = new WaterForce();
        WaterHull box = Prism(4, 20, new Vector2(0, -.5f), new Vector2(.5f, -.5f), new Vector2(.5f, .5f), new Vector2(0, .5f));
        Near("box volume", box.volume, 4, .001f);
        box.Push(Still(.2f), f); Near("box 0.3 m deep, lift", Vector3.Dot(f.force, Still(0).up), .3f * 4 * 9.81f, .01f);
        box.Push(Still(-5), f); Near("box sunk, volume", f.volume, 4, .001f); Near("box sunk, no torque", f.torque.magnitude, 0, .01f);
        box.Push(Still(0, 30), f); Near("box rolled 30, half under", f.volume, 2, .002f);
        box.Push(Still(0, 0, 10), f); Near("box pitched 10, half under", f.volume, 2, .01f);
        box.Push(Still(-.3f, 180), f); Near("box upside down 0.8 m deep", f.volume, 3.2f, .002f);
        // rolled a little, a box twice as wide as deep must right itself
        WaterHull raft = Prism(4, 20, new Vector2(0, -.25f), new Vector2(1, -.25f), new Vector2(1, .25f), new Vector2(0, .25f));
        WaterState r = Still(0, 5); raft.Push(r, f);
        Near("raft rolled 5 degrees, righting arm", f.torque.magnitude / f.force.magnitude, (4 / 12f / .25f / 2 * 2 - .125f) * Mathf.Sin(5 * Mathf.Deg2Rad), .012f);

        // planing hulls: put the keel so that the mean wet length is lambda beams
        Console.WriteLine("dead trim lambda cv | lift Savitsky ours ratio | centre Savitsky ours");
        float worst = 0, sum = 0, off = 0, square = 0; int n = 0;
        foreach (float beta in new[] { 10f, 20, 30 }) foreach (float trim in new[] { 4f, 8 }) foreach (float lambda in new[] { 1f, 2, 3 }) foreach (float cv in new[] { 1.5f, 3, 5 })
        {
            const float b = 1; float tb = Mathf.Tan(beta * Mathf.Deg2Rad), tt = Mathf.Tan(trim * Mathf.Deg2Rad), U = cv * Mathf.Sqrt(9.81f * b);
            WaterHull hull = Prism(8, 160, new Vector2(0, -1.5f), new Vector2(.5f, -1.5f), new Vector2(.5f, -tb / 2), new Vector2(0, 0));
            float keelWet = lambda * b + b * tb / (2 * Mathf.PI * tt);              // keel, against the mean of keel and chine
            float deep = keelWet * Mathf.Sin(trim * Mathf.Deg2Rad);
            WaterState w = Still(0, 0, trim);                                      // bow up: +y has a part along up
            w.height = 4 * w.up.y - deep;                                         // the transom's keel, at y = -4, this deep
            Vector3 flat = (Vector3.up - w.up * w.up.y).normalized; w.velocity = flat * U;
            hull.Push(w, f);
            float ours = Vector3.Dot(f.force, w.up) / (.5f * U * U * b * b), lift, at;
            Savitsky(beta, trim, lambda, cv, out lift, out at);
            float arm = f.torque.x / f.force.z, where = (arm + 4) / (lambda * b);
            if (Environment.GetEnvironmentVariable("ALL") != null) Console.WriteLine(beta + " " + trim + " " + lambda + " " + cv + " | " + lift.ToString("0.000") + " " + ours.ToString("0.000") + " " + (ours / lift).ToString("0.00") + " | " + at.ToString("0.00") + " " + where.ToString("0.00"));
            worst = Mathf.Max(worst, Mathf.Abs(Mathf.Log(ours / lift))); sum += Mathf.Log(ours / lift); square += Mathf.Log(ours / lift) * Mathf.Log(ours / lift); off += (where - at) * lambda; n++;
        }
        Console.WriteLine("mean ratio " + Mathf.Exp(sum / n).ToString("0.00") + ", worst factor " + Mathf.Exp(worst).ToString("0.00") + ", usual factor " + Mathf.Exp(Mathf.Sqrt(square / n)).ToString("0.00") + ", centre too far forward by " + (off / n).ToString("0.00") + " beams");
        if (Mathf.Abs(sum / n) > .15f || worst > .55f) { bad++; Console.WriteLine("WRONG  too far from Savitsky"); }
        return bad;
    }
}
