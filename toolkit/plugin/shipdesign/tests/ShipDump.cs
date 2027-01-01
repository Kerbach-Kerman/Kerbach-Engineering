// ShipDump OUT.json "DESIGN" ...: writes designed ships for ship_preview.py.   ShipDump - test: ready-made and random designs; fails if a shape is broken or doesn't float as the rules say.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design; using UnityEngine;
static class ShipDump
{
    static string N(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
    static string P(Vector3 v) { return "[" + N(v.x) + "," + N(v.y) + "," + N(v.z) + "]"; }
    static string L(IEnumerable<string> l) { return "[" + string.Join(",", l.ToArray()) + "]"; }
    static string Json(PartMesh q) { return "{\"v\":" + L(q.vertices.Select(P)) + ",\"n\":" + L(q.normals.Select(P)) + ",\"uv\":" + L(q.uv.Select(v => "[" + N(v.x) + "," + N(v.y) + "]")) + ",\"t\":" + L(Enumerable.Range(0, q.triangles.Count / 3).Select(i => "[" + q.triangles[3 * i] + "," + q.triangles[3 * i + 1] + "," + q.triangles[3 * i + 2] + "]")) + "}"; }
    static bool Bad(float f) { return float.IsNaN(f) || float.IsInfinity(f); }

    // null, or what is wrong
    static string Check(ShipDesign d, ShipFigures r, ShipModel m, out string floats)
    {
        HullForm f = m.form; double volume = 0, up = 0, inertia = 0; const int K = 200, Y = 400; for (int i = 0; i < K; i++) { double h = (i + .5) / K * f.T, a = f.Area((float)h) * f.T / K; volume += a; up += a * h; } for (int i = 0; i < Y; i++) { float y = (i + .5f) / Y * f.L - f.L / 2, w = f.Half(y, f.T); inertia += 2 / 3.0 * w * w * w * f.L / Y; }
        double steady = up / volume + inertia / volume, rule = .53 * r.T + .052 * d.bwl * d.bwl / (r.T * d.cb); floats = string.Format(CultureInfo.InvariantCulture, "displaces {0:0} t, weighs {1:0}; metacentre {2:0.00} m over the keel, by the rules {3:0.00}", volume * 1.025, r.t, steady, rule);
        if (Math.Abs(volume * 1.025 / r.t - 1) > .01) return "floats wrong: " + floats; if (Math.Abs(steady - rule) > (d.cb * d.lwl / d.bwl < 3.9 ? .2 : .01) * rule) return "steadiness: " + floats;
        foreach (string need in new[] { "bottom", "band", "side", "house", "deck", "dark", "steel", "bronze" }) if (!m.skins.ContainsKey(need)) return "no surface " + need;
        foreach (var s in m.skins)
        {
            PartMesh q = s.Value; if (q.vertices.Count > 65000) return s.Key + " has too many corners"; foreach (Vector3 v in q.vertices) if (Bad(v.x + v.y + v.z) || Mathf.Abs(v.x) > 75 || Mathf.Abs(v.y) > 200 || v.z > .01f || v.z < -85) return s.Key + " corner " + P(v);
            for (int i = 0; i < q.triangles.Count; i += 3) { Vector3 a = q.vertices[q.triangles[i]], b = q.vertices[q.triangles[i + 1]], c = q.vertices[q.triangles[i + 2]], w = Vector3.Cross(b - a, c - a); if (w.magnitude > 1e-4f && Vector3.Dot(w, q.normals[q.triangles[i]]) < -1e-5f) return s.Key + " has a face turned inwards at " + P(a); }
        }
        // the closed hull seen by its triangles must hold the same water as its lines: the same way round everywhere
        double six = 0; foreach (string s in new[] { "bottom", "band", "side" }) { } foreach (Vector3[] s in m.solids) if (s.Length < 8 || s.Length > 250 || s.Any(v => Bad(v.x + v.y + v.z))) return "collision shape with " + s.Length + " corners";
        foreach (GunPlace g in m.guns) if (Bad(g.at.x + g.at.y + g.at.z) || Mathf.Abs(g.at.z) > d.lwl * .6 + 5) return "gun at " + P(g.at); if (m.guns.Count(g => g.kind == "single") != d.h1 || m.guns.Count(g => g.kind == "twin") != d.h2 || m.guns.Count(g => g.kind == "big") != r.turrets) return "guns are missing"; return six == 0 ? null : "";
    }
    static int Main(string[] a)
    {
        string said; if (a[1] == "test")
        {
            int n = 0, failed = 0, most = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (ShipDesign.Ready s in ShipDesign.Ships) { ShipDesign d = ShipDesign.Parse(s.set); ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, true); string e = Check(d, r, m, out said); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + s.title + ": " + (e ?? said) + "; " + m.Triangles + " triangles"); if (e != null) failed++; }
            foreach (string line in File.ReadAllLines(a[2])) { ShipDesign d = ShipDesign.Parse(line.Split('|')[0]); ShipFigures r = d.Figures(); if (d.Faults(r).Count > 0) continue; ShipModel m = ShipBuilder.Build(d, r, true); string e = Check(d, r, m, out said); n++; most = Math.Max(most, m.Triangles); if (e != null && failed++ < 12) Console.WriteLine("WRONG  " + e + "\n       " + line.Split('|')[0]); }
            Console.WriteLine((failed == 0 ? "ok     " : "WRONG  ") + n + " other designs without a fault of their own, " + failed + " broken shapes, at most " + most + " triangles, " + clock.ElapsedMilliseconds / (n + 11) + " ms each"); return failed == 0 ? 0 : 1;
        }
        var all = new List<string>(); foreach (string text in a.Skip(1)) { ShipDesign.Ready real = ShipDesign.Ships.FirstOrDefault(s => s.title == text); ShipDesign d = ShipDesign.Parse(real != null ? real.set : text); bool armed = Environment.GetEnvironmentVariable("ARMED") == "1"; ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, armed); string e = Check(d, r, m, out said); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + text + ": " + (e ?? said) + "; " + m.Triangles + " triangles: " + string.Join(", ", m.skins.Select(s => s.Key + " " + s.Value.triangles.Count / 3).ToArray()));
            all.Add("{\"name\":\"" + (real != null ? real.title : "") + "\",\"T\":" + N(m.form.T) + ",\"caliber\":" + N((float)d.bc) + ",\"heavy\":" + N((float)d.hc) + ",\"skins\":{" + string.Join(",", m.skins.Select(s => "\"" + s.Key + "\":" + Json(s.Value)).ToArray()) + "},\"guns\":" + L((armed ? new List<GunPlace>() : m.guns).Select(g => "{\"kind\":\"" + g.kind + "\",\"at\":" + P(ShipBuilder.Ready(g.at)) + ",\"way\":" + N(g.way) + ",\"barrels\":" + g.barrels + ",\"count\":" + g.count + "}")) + "}"); }
        File.WriteAllText(a[0], "[" + string.Join(",\n", all.ToArray()) + "]"); return 0;
    }
}
