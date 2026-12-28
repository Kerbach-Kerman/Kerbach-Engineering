// Checks GearShape outside KSP. With file names it also writes the default gears (for gear_part.py) and, if a folder is given last, every ready-made
// gear folded out, half way and in (for gear_preview.py).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class GearTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 25) Console.WriteLine("FAILED: " + what); } }
    static string F(float v) { return v.ToString("0.#####", CultureInfo.InvariantCulture); }
    static bool Real(Vector3 v) { return !(float.IsNaN(v.x + v.y + v.z) || float.IsInfinity(v.x + v.y + v.z)); }

    static void Gear(GearSize size, string name)
    {
        var g = new GearShape(size); GearSize s = g.size;
        Vector3 side = Vector3.Cross(s.up, s.forward);
        int before = failed;
        foreach (GearShape.Piece p in g.pieces)
        {
            MeshData m = p.mesh;
            Check(m.vertices.All(Real) && m.normals.All(Real) && m.uv.All(u => !float.IsNaN(u.x + u.y)), name + " numbers in " + p.name);
            Check(m.normals.All(n => Mathf.Abs(n.magnitude - 1) < 1e-3f), name + " normals of " + p.name);
            Check(m.tangents.All(t => Mathf.Abs(new Vector3(t.x, t.y, t.z).magnitude - 1) < 1e-2f), name + " tangents of " + p.name);
            int against = 0;
            for (int i = 0; i < m.triangles.Count; i += 3)
            {
                int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
                if (Vector3.Dot(Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]), m.normals[a] + m.normals[b] + m.normals[c]) < -1e-9f) against++;
            }
            Check(against == 0, name + ": " + against + " faces of " + p.name + " look against their normals");
        }
        foreach (MeshData h in new[] { g.baseHull, g.legHull })
        {
            float v = 0;
            for (int i = 0; i < h.triangles.Count; i += 3) v += Vector3.Dot(h.vertices[h.triangles[i]], Vector3.Cross(h.vertices[h.triangles[i + 1]], h.vertices[h.triangles[i + 2]])) / 6;
            Check(h.triangles.Count == 36 && v > 0, name + " collision shape closed and outward");
        }
        Check(g.SpinMass > .0101f, name + ": KSP switches a wheel of " + g.SpinMass + " t off");
        // set down at 3 m/s in the game's own steps, on a craft from a tenth to three times what the gear is rated for, and as much of it as the wheel has to
        // push up: it never leaves faster than it came, and comes to rest
        foreach (float craft in new[] { .1f, .5f, 1f, 3f })
            foreach (float share in new[] { .2f, .5f, 1f })
                foreach (float soft in new[] { .3f, 1f, 3f })
                {
                    float rate, damper, m = share * Mathf.Max(.05f, craft * s.rating), x = 0, v = 3, fastest = 0;
                    g.Spring(soft, Mathf.Max(.05f, craft * s.rating), .02f, out rate, out damper);
                    for (int i = 0; i < 1500; i++)
                    {
                        float force = x > 0 ? Mathf.Max(0, rate * x + damper * v) : 0;
                        v += (9.81f - force / m) * .02f; x += v * .02f;
                        if (i < 1400) fastest = Mathf.Max(fastest, -v);
                    }
                    Check(fastest < 3 && Mathf.Abs(v) < .05f, name + " on the ground: craft " + craft + " share " + share + " softness " + soft + " leaves at " + fastest + " m/s, ends at " + v);
                }
        // folded out: the bottom of the tire where it was asked, upright, pointing ahead
        var pose = g.Pose(0, 0, 0, 0).ToDictionary(p => p.name);
        Check(Mathf.Abs(Vector3.Dot(pose["Wheel0"].at, s.up) - s.tire / 2 + s.height) < 2e-3f, name + " height " + (s.tire / 2 - Vector3.Dot(pose["Wheel0"].at, s.up)) + " instead of " + s.height);
        Check((pose["Wheel0"].turn.On(Vector3.right) - side).magnitude < 1e-3f, name + " wheel upright");
        Check((pose["Ground"].turn.z - s.forward).magnitude < 1e-3f && (pose["Ground"].turn.y - s.up).magnitude < 1e-3f, name + " ground axes");
        Vector3 mid = Vector3.zero; for (int i = 0; i < s.Wheels; i++) mid += pose["Wheel" + i].at / s.Wheels;
        Check((mid - pose["Ground"].at).magnitude < 1e-3f, name + " ground point in the middle of the wheels");
        // the spring pressed together: all wheels straight up by that much
        var pressed = g.Pose(0, g.travel, 0, 0).ToDictionary(p => p.name);
        Check(Mathf.Abs(Vector3.Dot(pressed["Wheel0"].at - pose["Wheel0"].at, s.up) - g.travel) < 1e-3f, name + " spring");
        Check(g.mass > 0 && g.mass < s.rating * .25f + .15f && g.cost > 0, name + " weight " + g.mass);
        for (int step = 0; step <= 10; step++)
            foreach (GearShape.Place p in g.Pose(step / 10f, step % 3 * g.travel / 2, step * 3, step * 40))
                Check(Real(p.at) && Mathf.Abs(Vector3.Dot(Vector3.Cross(p.turn.x, p.turn.y), p.turn.z) - 1) < 1e-2f, name + " place of " + p.name);
        if (s.folds)
        {
            var folded = g.Pose(1, 0, 0, 0).ToDictionary(p => p.name);
            float low = float.MaxValue;
            foreach (GearShape.Piece p in g.pieces)
            {
                float lowest = p.mesh.vertices.Count == 0 ? 9 : p.mesh.vertices.Min(v => folded[p.name].at.y + folded[p.name].turn.On(v).y);
                low = Mathf.Min(low, lowest);
                Check(lowest > -.045f, name + ": folded " + p.name + " sticks out " + -lowest);
            }
            Check(g.inside < 4, name + " depth " + g.inside);
            Vector3 way = (folded["Ground"].at - g.pivot).normalized;
            Vector3 want = (s.fold == GearSize.In ? Vector3.left * s.hand : s.fold == GearSize.Out ? Vector3.right * s.hand : s.fold == GearSize.Forward ? Vector3.forward : Vector3.back) * Mathf.Sign(s.forward.z);
            Check(Vector3.Dot(way, want) > .75f, name + " folds the wrong way: " + way);
            bool lying = s.fold < 2 || s.flat;
            Check(lying ? Mathf.Abs(folded["Wheel0"].turn.x.y) > .9999f : Mathf.Abs(folded["Wheel0"].turn.x.y) < .1f, name + " wheel lies " + folded["Wheel0"].turn.x);
            // one wheel beside its leg takes no more depth than its own width or the leg, however the leg leans
            if (lying && s.Wheels == 1 && s.style == GearSize.Strut) Check(g.inside < Mathf.Max(s.width * 1.7f + .07f, g.pivot.y + 1.5f * g.radius), name + " needs " + g.inside + " for a tire of " + s.width);
            // no piece jumps while it folds
            var last = g.Pose(0, 0, 0, 0).ToDictionary(p => p.name);
            for (int step = 1; step <= 50; step++)
            {
                var now = g.Pose(step / 50f, 0, 0, 0).ToDictionary(p => p.name);
                Check((now["Wheel0"].at - last["Wheel0"].at).magnitude < .15f * (s.height + 2 * s.tire + s.width), name + " wheel jumps at " + step);
                last = now;
            }
            // the truck: turned by what was asked, or level again and, if asked, upside down
            if (s.axles > 1)
            {
                Vector3 row = (folded["Wheel0"].at - folded["Wheel" + (s.Wheels - s.abreast)].at).normalized;
                if (lying)
                {
                    // turned on the leg, and then levelled with its axles upright by the shortest way
                    Vector3 axle = folded["Lower"].turn.On(side), plumb = Vector3.up * Mathf.Sign(axle.y), round = Vector3.Cross(axle, plumb), on = folded["Lower"].turn.On(s.forward * Mathf.Cos(s.turn * Mathf.Deg2Rad) + s.up * Mathf.Sin(s.turn * Mathf.Deg2Rad));
                    if (round.magnitude > 1e-4f) on = Turn.Round(round.normalized, Mathf.Asin(Mathf.Clamp01(round.magnitude))).On(on);
                    Check(Vector3.Dot(row, on) > .999f && Mathf.Abs(row.y) < .01f, name + " truck turned by " + s.turn + ": " + row + on);
                }
                else Check(Mathf.Abs(row.y) < .15f && Mathf.Abs(folded["Bogie"].turn.On(s.up).y) > .9f && folded["Bogie"].turn.On(s.up).y < 0 == s.turn > 90, name + " truck level: " + row + folded["Bogie"].turn.On(s.up));
            }
            // braces and links reach what they hold
            for (int step = 0; step <= 10; step++)
            {
                var now = g.Pose(step / 10f, 0, 0, 0).ToDictionary(p => p.name);
                if (!now.ContainsKey("BraceB")) continue;
                float bar = g.pieces.First(p => p.name == "BraceA").mesh.vertices.Max(v => v.z);
                Check(Mathf.Abs((now["BraceB"].at - now["BraceA"].at).magnitude - bar) < .02f * bar + .002f, name + " brace holds together at " + step + ": " + (now["BraceB"].at - now["BraceA"].at).magnitude + " / " + bar);
            }
        }
        if (failed > before) Console.WriteLine("   in " + name);
    }

    static string Json(MeshData m)
    {
        Func<IEnumerable<string>, string> list = x => "[" + string.Join(",", x.ToArray()) + "]";
        Func<Vector3, string> v3 = v => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
        return "{\"verts\":" + list(m.vertices.Select(v3)) + ",\"normals\":" + list(m.normals.Select(v3)) + ",\"tangents\":" + list(m.tangents.Select(t => "[" + F(t.x) + "," + F(t.y) + "," + F(t.z) + "," + F(t.w) + "]"))
            + ",\"uv\":" + list(m.uv.Select(u => "[" + F(u.x) + "," + F(u.y) + "]")) + ",\"tris\":" + list(Enumerable.Range(0, m.triangles.Count / 3).Select(i => "[" + m.triangles[3 * i] + "," + m.triangles[3 * i + 1] + "," + m.triangles[3 * i + 2] + "]")) + "}";
    }

    static string Json(GearShape g, float[] folds)
    {
        Func<Vector3, string> v3 = v => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
        var poses = folds.Select(f => "{" + string.Join(",", g.Pose(f, 0, 0, 0).Select(p => "\"" + p.name + "\":[" + v3(p.at) + "," + v3(p.turn.x) + "," + v3(p.turn.y) + "," + v3(p.turn.z) + "]").ToArray()) + "}");
        return "{\"pieces\":{" + string.Join(",", g.pieces.Select(p => "\"" + p.name + "\":" + Json(p.mesh)).ToArray()) + "},\"baseHull\":" + Json(g.baseHull) + ",\"legHull\":" + Json(g.legHull)
            + ",\"fields\":{" + string.Join(",", new[] { "height:" + F(g.size.height), "lean:" + F(g.size.lean), "splay:" + F(g.size.splay), "tire:" + F(g.size.tire), "width:" + F(g.size.width), "abreast:" + g.size.abreast, "axles:" + g.size.axles, "style:" + g.size.style, "fold:" + g.size.fold, "cover:" + g.size.cover, "rating:" + F(g.size.rating) }.Select(x => "\"" + x.Replace(":", "\":")).ToArray()) + "}"
            + ",\"mass\":" + F(g.mass) + ",\"cost\":" + F(g.cost) + ",\"centre\":" + v3(g.centre) + ",\"inside\":" + F(g.inside) + ",\"height\":" + F(g.size.height) + ",\"poses\":[" + string.Join(",", poses.ToArray()) + "]}";
    }

    static int Main(string[] files)
    {
        foreach (GearPreset p in GearPreset.All)
            foreach (float hand in new[] { 1f, -1f }) { GearSize s = p.size.Clone(); s.hand = hand; Gear(s, p.name + (hand > 0 ? " right" : " left")); }
        var rng = new System.Random(5);
        Func<double, double, float> any = (a, b) => (float)(a + (b - a) * rng.NextDouble());
        for (int i = 0; i < 3000; i++)
        {
            var s = new GearSize { folds = rng.Next(3) > 0, height = any(.3, 4), lean = any(-25, 25), splay = any(-20, 20), tire = any(.2, 1.6), width = any(.05, .5), abreast = rng.Next(1, 3), axles = rng.Next(1, 4),
                style = rng.Next(3), fold = rng.Next(4), cover = rng.Next(3), flat = rng.Next(2) == 0, turn = rng.Next(2) == 0 ? 0 : any(-180, 180), old = rng.Next(4) == 0, rating = any(.1, 60), axle = any(0, 1), hand = rng.Next(2) * 2 - 1 };
            s.height = Mathf.Max(s.height, s.tire * 1.7f + .1f);
            s.up = new Vector3(any(-.15, .15), 1, any(-.15, .15)); s.forward = new Vector3(any(-.1, .1), 0, i % 5 == 0 ? -1 : 1);        // some are turned back to front on the craft
            Gear(s, "random " + i + " (style " + s.style + " fold " + s.fold + (s.flat ? " flat" : "") + " wheels " + s.abreast + "x" + s.axles + " lean " + F(s.lean) + " splay " + F(s.splay) + " tire " + F(s.tire) + " height " + F(s.height) + " turn " + F(s.turn) + ")");
        }
        // weight on the wheels: two in front, one behind, the middle a fifth of the way back
        float[] load = GearShape.Loads(new[] { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -5) }, new Vector2(0, -1), 10);
        Check(Mathf.Abs(load[0] - 4) < .01f && Mathf.Abs(load[1] - 4) < .01f && Mathf.Abs(load[2] - 2) < .01f, "weight on three wheels " + load[0] + " " + load[1] + " " + load[2]);
        Check(GearShape.Loads(new[] { new Vector2(0, 0), new Vector2(0, -5) }, new Vector2(0, -1), 10).Sum() > 9.99f, "weight on two wheels in line");
        if (files.Length > 0)
        {
            File.WriteAllText(Path.Combine(files[0], "gear_folding.json"), Json(new GearShape(GearPreset.All.First(p => p.name == "Fighter" && p.size.folds).size), new[] { 0f }));
            File.WriteAllText(Path.Combine(files[0], "gear_fixed.json"), Json(new GearShape(GearPreset.All.First(p => p.name.StartsWith("Fighter with")).size), new[] { 0f }));
        }
        if (files.Length > 1)
            for (int i = 0; i < GearPreset.All.Count; i++)
                File.WriteAllText(Path.Combine(files[1], i.ToString("00") + ".json"), Json(new GearShape(GearPreset.All[i].size), new[] { 0f, .35f, .7f, 1f }).Insert(1, "\"name\":\"" + GearPreset.All[i].name + "\","));
        Console.WriteLine(failed == 0 ? "gear: all checks passed" : "gear: " + failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }
}
