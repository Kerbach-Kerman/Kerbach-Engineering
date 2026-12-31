// Tests of FloatShape.cs without KSP, and takeoffs of simple floatplanes on the water physics. With a folder name it writes every preset for float_preview.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using KerbachEngineering.Shapes;
using KerbachEngineering.Water;
using UnityEngine;

static class FloatTests
{
    static int bad; static float roughest;
    static void Check(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("WRONG " + what); } }

    static float Volume(MeshData m)
    {
        float v = 0;
        for (int i = 0; i < m.triangles.Count; i += 3) v += Vector3.Dot(m.vertices[m.triangles[i]], Vector3.Cross(m.vertices[m.triangles[i + 1]], m.vertices[m.triangles[i + 2]])) / 6;
        return v;
    }

    // every edge used once each way
    static bool Closed(MeshData m)
    {
        var edges = new Dictionary<string, int>();
        for (int i = 0; i < m.triangles.Count; i += 3) for (int k = 0; k < 3; k++)
        {
            string a = m.vertices[m.triangles[i + k]].ToString("F4"), b = m.vertices[m.triangles[i + (k + 1) % 3]].ToString("F4");
            int n; if (a == b) continue; string there = a + b, back = b + a;
            edges.TryGetValue(there, out n); edges[there] = n + 1; edges.TryGetValue(back, out n); edges[back] = n - 1;
        }
        foreach (int n in edges.Values) if (n != 0) return false;
        return true;
    }

    static float Facing(MeshData m)
    {
        int good = 0, all = 0;
        for (int i = 0; i < m.triangles.Count; i += 3)
        {
            int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
            Vector3 n = Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]);
            if (n.magnitude < 1e-7f) continue;
            all++; if (Vector3.Dot(n, m.normals[a] + m.normals[b] + m.normals[c]) > 0) good++;
        }
        return good / (float)Mathf.Max(1, all);
    }

    static void Json(StringBuilder t, string name, MeshData m)
    {
        var c = System.Globalization.CultureInfo.InvariantCulture; Func<float, string> f = x => x.ToString("0.#####", c);
        t.Append("\"" + name + "\":{\"verts\":["); for (int i = 0; i < m.vertices.Count; i++) { Vector3 v = m.vertices[i]; t.Append((i > 0 ? "," : "") + "[" + f(v.x) + "," + f(v.y) + "," + f(v.z) + "]"); }
        if (m.normals.Count > 0)
        {
            t.Append("],\"normals\":["); for (int i = 0; i < m.normals.Count; i++) { Vector3 v = m.normals[i]; t.Append((i > 0 ? "," : "") + "[" + f(v.x) + "," + f(v.y) + "," + f(v.z) + "]"); }
            t.Append("],\"tangents\":["); for (int i = 0; i < m.tangents.Count; i++) { Vector4 v = m.tangents[i]; t.Append((i > 0 ? "," : "") + "[" + f(v.x) + "," + f(v.y) + "," + f(v.z) + "," + f(v.w) + "]"); }
            t.Append("],\"uv\":["); for (int i = 0; i < m.uv.Count; i++) t.Append((i > 0 ? "," : "") + "[" + f(m.uv[i].x) + "," + f(m.uv[i].y) + "]");
        }
        t.Append("],\"tris\":["); for (int i = 0; i < m.triangles.Count; i += 3) t.Append((i > 0 ? "," : "") + "[" + m.triangles[i] + "," + m.triangles[i + 1] + "," + m.triangles[i + 2] + "]"); t.Append("]}");
    }

    static void Write(string file, string name, FloatShape shape)
    {
        var t = new StringBuilder("{\"name\":\"" + name + "\",");
        Json(t, "Skin", shape.skin); t.Append(","); Json(t, "Ends", shape.ends); t.Append(","); Json(t, "Rudder", shape.blade); t.Append(",\"hulls\":[");
        for (int i = 0; i < shape.hulls.Count; i++) { t.Append(i > 0 ? ",{" : "{"); Json(t, "Hull", shape.hulls[i]); t.Append("}"); }
        var c = System.Globalization.CultureInfo.InvariantCulture;
        t.Append("],\"node\":[" + shape.node.x.ToString(c) + "," + shape.node.y.ToString(c) + "," + shape.node.z.ToString(c) + "],\"hinge\":[0," + shape.hinge.y.ToString(c) + ",0],\"volume\":" + shape.water.volume.ToString(c) + "}");
        File.WriteAllText(file, t.ToString());
    }

    // a floatplane that moves forward, up and in pitch: two floats (or one), thrust, a wing, a tail. Returns the takeoff's seconds, or -1
    public static float TakeOff(FloatSize size, int floats, float tonnes, float thrust, float area, bool tell, out float hump, out float humpTrim, out float swing)
    {
        var shape = new FloatShape(size); var f = new WaterForce(); WaterHull hull = shape.water;
        float dt = float.Parse(Environment.GetEnvironmentVariable("DT") ?? "0.02", System.Globalization.CultureInfo.InvariantCulture);
        float cgAhead = shape.stepAt + .035f * size.length, cgUp = size.height / 2 + size.stand + .5f;      // the craft's centre over the float's origin
        float inertia = tonnes * Mathf.Pow(.27f * size.length * 1.1f, 2);
        float x = 0, z = cgUp + .3f, pitch = 2 * Mathf.Deg2Rad, vx = 0, vz = 0, q = 0, off = -1, stick = 0; hump = humpTrim = swing = 0; float low = 99, high = -99; int air = 0; float calm = 0, rough = 0;
        for (int i = 0; i < 90 / dt; i++)
        {
            float t = i * dt, c = Mathf.Cos(pitch), s = Mathf.Sin(pitch), speed = Mathf.Sqrt(vx * vx + vz * vz);
            // the float's axes: y ahead, z down. world up in them:
            var up = new Vector3(0, s, -c); var ahead = new Vector3(0, c, s);
            Vector3 spin = new Vector3(q, 0, 0), arm = new Vector3(0, cgAhead, -cgUp);              // the centre in the float's axes; nose up = +y towards up = turn about +x?
            // turning about +x takes +y to +z (down), so nose up is minus x
            spin = -spin;
            Vector3 v = ahead * vx + up * vz + Vector3.Cross(spin, -arm);
            var w = new WaterState { up = up, height = z - Vector3.Dot(arm, up), velocity = v, spin = spin, gravity = 9.81f, density = 1.025f, step = dt, mass = tonnes / floats };
            hull.Push(w, f);
            Vector3 force = f.force * floats, torque = (f.torque - Vector3.Cross(arm, f.force)) * floats;
            float alpha = pitch - Mathf.Atan2(vz, Mathf.Max(1, vx)) + 3 * Mathf.Deg2Rad, press = .5f * .001225f * speed * speed;
            float cl = Mathf.Clamp(4.6f * alpha, -.8f, 1.35f), lift = press * area * cl, drag = press * area * (.045f + cl * cl / (Mathf.PI * 5));
            float on = t > 8 ? thrust * Mathf.Max(.3f, 1 - vx / 130) : 0;
            // the pilot holds the nose at 6 degrees, weakly: the tail does little at low speed
            stick = t > 8 ? Mathf.Clamp((7 * Mathf.Deg2Rad - pitch) * 8 - q * 5, -1, 1) : 0;
            float tail = press * area * .16f * (stick * 1.2f - 2.2f * (pitch - Mathf.Atan2(vz, Mathf.Max(1, vx)) + q * size.length * .6f / Mathf.Max(3, speed))) * size.length * .6f;
            float fx = on * c - drag + Vector3.Dot(force, ahead), fz = on * s + lift + Vector3.Dot(force, up) - tonnes * 9.81f, m = -torque.x + tail;
            float resist = calm += (-Vector3.Dot(force, ahead) - calm) * dt / .7f;            // over most of a second
            if (t > 9 && resist / (tonnes * 9.81f) > hump) { hump = resist / (tonnes * 9.81f); humpTrim = pitch * Mathf.Rad2Deg; }
            vx += fx / tonnes * dt; vz += fz / tonnes * dt; q += m / inertia * dt; x += vx * dt; z += vz * dt; pitch += q * dt;
            if (t > 6 && t < 8) { low = Mathf.Min(low, z); high = Mathf.Max(high, z); }
            if (tell && i % Mathf.RoundToInt(2 / dt) == 0) Console.WriteLine(t.ToString("0") + " s  " + vx.ToString("0.0") + " m/s  trim " + (pitch * Mathf.Rad2Deg).ToString("0.0") + "  resist/weight " + (resist / tonnes / 9.81f).ToString("0.000") + "  deep " + f.depth.ToString("0.00") + " volume " + f.volume.ToString("0.00") + (f.stepDry ? " dry step" : ""));
            if (t > 9 && f.volume > 0) rough = Mathf.Max(rough, Mathf.Abs(q) * Mathf.Rad2Deg);
            if (float.IsNaN(z) || Mathf.Abs(pitch) > 1) { swing = 99; return -1; }
            air = f.volume <= 0 && t > 8 ? air + 1 : 0;
            if (air * dt > 2) { off = t - 10; break; }
        }
        swing = high - low; roughest = rough;
        return off;
    }

    static int Main(string[] args)
    {
        foreach (string set in (Environment.GetEnvironmentVariable("SET") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            typeof(WaterFigures).GetField(set.Split('=')[0]).SetValue(null, float.Parse(set.Split('=')[1], System.Globalization.CultureInfo.InvariantCulture));
        foreach (FloatPreset p in FloatPreset.All)
        {
            var s = new FloatShape(p.size);
            var whole = new MeshData(); whole.vertices.AddRange(s.skin.vertices); whole.triangles.AddRange(s.skin.triangles);
            float hulls = Volume(s.hulls[0]) + Volume(s.hulls[1]);
            Check(Mathf.Abs(hulls - s.water.volume) < .16f * s.water.volume, p.name + ": collision shapes " + hulls + " against " + s.water.volume);
            foreach (MeshData h in s.hulls) { Check(Volume(h) > 0, p.name + ": collision shape inside out"); Check(Closed(h), p.name + ": collision shape open"); }
            Check(Facing(s.skin) > .995f, p.name + ": skin faces " + Facing(s.skin)); Check(Facing(s.ends) > .98f, p.name + ": struts face " + Facing(s.ends)); Check(s.blade.triangles.Count == 0 || Facing(s.blade) == 1, p.name + ": rudder faces " + Facing(s.blade));
            Console.WriteLine(p.name.PadRight(26) + s.water.volume.ToString("0.00") + " m3, skin " + s.hullArea.ToString("0.0") + " m2, struts " + s.strutArea.ToString("0.0") + " m2, " + (s.skin.triangles.Count + s.ends.triangles.Count) / 3 + " triangles");
            // folding: the place it is held at stays, outwards is away from the craft on both sides, and a float drawn up rises
            foreach (int side in new[] { 1, -1 })
            {
                if (p.size.fold == FloatSize.Stays) break;
                FloatSize z = p.size.Clone(); z.hand = side; var f = new FloatShape(z); Vector3 at, half; Quaternion way; f.Fold(1, out at, out way); f.Fold(.5f, out half, out way); f.Fold(1, out at, out way);
                Vector3 middle = at + way * f.water.centre, held = at + way * f.node;
                if (z.fold == FloatSize.Up) Check(middle.z < f.water.centre.z - .3f, p.name + " is not drawn up"); else Check((held - f.node).magnitude < 1e-3f && middle.x * side * (z.fold == FloatSize.Out ? 1 : -1) > .5f, p.name + " folds the wrong way: " + middle);
                if (args.Length == 0 || side < 0) continue;
                foreach (MeshData m in new[] { s.skin, s.ends }) for (int i = 0; i < m.vertices.Count; i++) { m.vertices[i] = at + way * m.vertices[i]; m.normals[i] = way * m.normals[i]; }
                s.blade = new MeshData(); Write(Path.Combine(args[0], "folded" + FloatPreset.All.IndexOf(p).ToString("00") + ".json"), p.name + ", folded", s); s = new FloatShape(p.size);
            }
            if (args.Length > 0) Write(Path.Combine(args[0], FloatPreset.All.IndexOf(p).ToString("00") + ".json"), p.name, s);
        }
        // odd sizes must still give a closed, forward hull
        var random = new System.Random(5); Func<float, float, float> any = (a, b) => a + (float)random.NextDouble() * (b - a);
        for (int i = 0; i < 300; i++)
        {
            var z = new FloatSize { length = any(1, 20), beam = any(.2f, 3), height = any(.2f, 3), step = any(.35f, .75f), stepHeight = any(0, .15f), dead = any(0, 40), bowDead = any(0, 65), bowRise = any(.1f, .85f), bluntness = any(0, 1), tail = any(0, 14), tailWidth = any(.05f, 1), deck = any(0, 1), mount = random.Next(4), sunk = any(0, 1), fold = random.Next(4), stand = any(0, 3), spread = any(-1, 1), hand = random.Next(2) * 2 - 1, bars = true, reach = 2 };
            var s = new FloatShape(z);
            Check(s.water.volume > 0 && !float.IsNaN(s.water.volume) && Facing(s.skin) > .97f, "odd size " + i + ": volume " + s.water.volume + ", faces " + Facing(s.skin));
        }
        var test = new[] { new object[] { "Light, pair", 2, 1f, 4f, 15f }, new object[] { "Fighter, pair", 2, 3.5f, 16f, 22f }, new object[] { "Bomber, pair", 2, 10f, 42f, 87f }, new object[] { "Nakajima A6M2-N", 1, 2.9f, 13f, 22.4f }, new object[] { "Boat hull, small", 1, 3f, 13f, 24f }, new object[] { "Boat hull, large", 1, 25f, 100f, 130f }, new object[] { "Flat pontoon", 2, .75f, 3.2f, 22f } };
        foreach (object[] t in test)
        {
            float hump, trim, swing, off = TakeOff(FloatPreset.All.Find(p => p.name == (string)t[0]).size, (int)t[1], (float)t[2], (float)t[3], (float)t[4], Environment.GetEnvironmentVariable("TELL") == (string)t[0], out hump, out trim, out swing);
            Console.WriteLine("takeoff " + ((string)t[0]).PadRight(18) + " after " + off.ToString("0.0") + " s, most drag " + (hump * 100).ToString("0") + " % of its weight at " + trim.ToString("0.0") + " degrees, bobs " + (swing * 100).ToString("0.0") + " cm at rest, nods at most " + roughest.ToString("0") + " degrees/s");
            Check(off > 3 && off < 60 && hump > .08f && hump < .35f && swing < .05f, "takeoff " + t[0]);
        }
        var clock = System.Diagnostics.Stopwatch.StartNew(); var hull = new FloatShape(FloatPreset.All[1].size).water; var made = clock.ElapsedMilliseconds; var push = new WaterForce(); clock.Restart();
        for (int i = 0; i < 2000; i++) hull.Push(new WaterState { up = new Vector3(0, .05f, -1).normalized, height = .1f, velocity = new Vector3(0, 12, 0), gravity = 9.81f, density = 1, step = .02f, mass = 2 }, push);
        Console.WriteLine("built in " + made + " ms; one push " + (clock.ElapsedMilliseconds / 2000f).ToString("0.000") + " ms");
        // going ahead with the trailing edge turned to the right (+x), the stern is pushed left and the nose goes right; the other way round when it backs up
        Check(WaterFigures.Rudder(new Vector3(0, 8, 0), 20, .1f, 1).x < -.5f && WaterFigures.Rudder(new Vector3(0, -8, 0), 20, .1f, 1).x > .5f && WaterFigures.Rudder(new Vector3(3, 8, 0), 0, .1f, 1).x < -.5f, "water rudder pushes the wrong way");
        Console.WriteLine(bad == 0 ? "floats: all good" : bad + " floats wrong");
        return bad;
    }
}
