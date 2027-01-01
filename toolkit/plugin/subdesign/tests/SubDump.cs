// SubDump OUT.json "DESIGN" ...: writes submarines for ../../shipdesign/tests/ship_preview.py; DESIGN: a real boat's name, also with changes after it.   SubDump - test: real and random boats; fails if a shape is broken.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design; using UnityEngine;
static class SubDump
{
    static string N(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
    static string P(Vector3 v) { return "[" + N(v.x) + "," + N(v.y) + "," + N(v.z) + "]"; }
    static string L(IEnumerable<string> l) { return "[" + string.Join(",", l.ToArray()) + "]"; }
    static string Json(PartMesh q) { return "{\"v\":" + L(q.vertices.Select(P)) + ",\"n\":" + L(q.normals.Select(P)) + ",\"uv\":" + L(q.uv.Select(v => "[" + N(v.x) + "," + N(v.y) + "]")) + ",\"t\":" + L(Enumerable.Range(0, q.triangles.Count / 3).Select(i => "[" + q.triangles[3 * i] + "," + q.triangles[3 * i + 1] + "," + q.triangles[3 * i + 2] + "]")) + "}"; }
    static bool Bad(float f) { return float.IsNaN(f) || float.IsInfinity(f); }
    static string Check(SubDesign d, SubFigures r, ShipModel m)
    {
        SubForm f = m == null ? null : r.form; if (Math.Abs(f.volume / r.body - 1) > .01 || Math.Abs(f.afloat * 1.025 / r.w - 1) > .01) return "holds " + f.volume + " m3 in place of " + r.body; foreach (string need in new[] { "bottom", "side", "house", "deck", "dark", "steel", "bronze" }) if (!m.skins.ContainsKey(need)) return "no surface " + need;
        foreach (var s in m.skins)
        {
            PartMesh q = s.Value; if (q.vertices.Count > 65000) return s.Key + " has too many corners"; foreach (Vector3 v in q.vertices) if (Bad(v.x + v.y + v.z) || Mathf.Abs(v.x) > d.beam * .5 + 3 || Mathf.Abs(v.y) > d.len * .5 + 6 || v.z > .05f || v.z < -(r.tower + 9)) return s.Key + " corner " + P(v);
            for (int i = 0; i < q.triangles.Count; i += 3) { Vector3 a = q.vertices[q.triangles[i]], b = q.vertices[q.triangles[i + 1]], c = q.vertices[q.triangles[i + 2]], w = Vector3.Cross(b - a, c - a); if (w.magnitude > 1e-4f && Vector3.Dot(w, q.normals[q.triangles[i]]) < -1e-5f) return s.Key + " has a face turned inwards at " + P(a); }
        }
        foreach (Vector3[] s in m.solids) if (s.Length < 8 || s.Length > 250 || s.Any(v => Bad(v.x + v.y + v.z))) return "collision shape with " + s.Length + " corners"; if (m.screws.Count != d.shafts) return "screws are missing"; double R = SubDesign.Screw(d) / 2; foreach (Vector3 s in m.screws) if (s.y + R > r.T + .05 || s.y - R < 0) return "a screw out of the water or under the keel: " + P(s) + " radius " + R.ToString("0.00"); return null;
    }
    static int Main(string[] a)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture; if (a[1] == "test")
        {
            int bad = 0, most = 0, n = 0; foreach (var s in SubDesign.Boats) { SubDesign d = SubDesign.Parse(s.set); SubFigures r = d.Figures(); ShipModel m = SubBuilder.Build(d, r); string e = Check(d, r, m); if (e != null) bad++; Console.WriteLine((e == null ? "ok     " : "WRONG  ") + s.title + ": " + (e ?? "") + m.Triangles + " triangles, " + m.solids.Count + " collision shapes"); }
            var any = new System.Random(3); var fields = typeof(SubDesign).GetFields().Where(f => !f.IsStatic).ToArray(); var clock = System.Diagnostics.Stopwatch.StartNew(); while (n < 150 && clock.ElapsedMilliseconds < 50000)
            {
                SubDesign d = SubDesign.Parse(SubDesign.Boats[any.Next(SubDesign.Boats.Length)].set); for (int k = 0; k < 4; k++) { var f = fields[any.Next(fields.Length)]; object v = f.GetValue(d); if (v is double) d.Put(f.Name, ((double)v * (.7 + any.NextDouble() * .7)).ToString(CultureInfo.InvariantCulture)); else if (v is int) d.Put(f.Name, ((int)v + any.Next(-2, 3)).ToString()); else d.Put(f.Name, (string)f.GetValue(SubDesign.Parse(SubDesign.Boats[any.Next(SubDesign.Boats.Length)].set))); }
                d.Put("sty", SubDesign.Styles[any.Next(SubDesign.Styles.Length)].key); d.Tidy(); SubFigures r = d.Figures(); if (d.Faults(r).Count > 0) continue; n++; ShipModel m = SubBuilder.Build(d, r); most = Math.Max(most, m.Triangles); string e = Check(d, r, m); if (e != null && bad++ < 8) Console.WriteLine("WRONG  " + e + "\n       " + d);
            }
            Console.WriteLine((bad == 0 ? "ok     " : "WRONG  ") + n + " other boats without a fault, " + bad + " broken, at most " + most + " triangles"); return bad == 0 ? 0 : 1;
        }
        var all = new List<string>(); foreach (string text in a.Skip(1))
        {
            var real = SubDesign.Boats.FirstOrDefault(s => text == s.title || text.StartsWith(s.title + " ") && text.Contains(":")); SubDesign d = SubDesign.Parse(real != null ? real.set + text.Substring(real.title.Length) : text); SubFigures r = d.Figures(); ShipModel m = SubBuilder.Build(d, r); string e = Check(d, r, m); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + text + ": " + e + " " + m.Triangles + " triangles");
            all.Add("{\"name\":\"" + (real != null ? real.title + ", " + real.country + " " + real.year : "") + "\",\"T\":" + N((float)r.T) + ",\"caliber\":0,\"heavy\":88,\"skins\":{" + string.Join(",", m.skins.Select(s => "\"" + s.Key + "\":" + Json(s.Value)).ToArray()) + "},\"guns\":[]}");
        }
        File.WriteAllText(a[0], "[" + string.Join(",\n", all.ToArray()) + "]"); return 0;
    }
}
