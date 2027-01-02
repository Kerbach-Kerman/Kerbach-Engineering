// ShipDump OUT.json "DESIGN" ...: writes designed destroyers for ship_preview.py; DESIGN: a ready-made ship, also with changes: "Fletcher sty:jp".   ShipDump - test: all ready-made ships and many others.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design; using UnityEngine;
static class ShipDump
{
    static string N(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
    static string P(Vector3 v) { return "[" + N(v.x) + "," + N(v.y) + "," + N(v.z) + "]"; }
    static string L(IEnumerable<string> l) { return "[" + string.Join(",", l.ToArray()) + "]"; }
    static string Json(PartMesh q) { return "{\"v\":" + L(q.vertices.Select(P)) + ",\"n\":" + L(q.normals.Select(P)) + ",\"uv\":" + L(q.uv.Select(v => "[" + N(v.x) + "," + N(v.y) + "]")) + ",\"t\":" + L(Enumerable.Range(0, q.triangles.Count / 3).Select(i => "[" + q.triangles[3 * i] + "," + q.triangles[3 * i + 1] + "," + q.triangles[3 * i + 2] + "]")) + "}"; }
    static bool Bad(float f) { return float.IsNaN(f) || float.IsInfinity(f); }
    // null, or what is wrong
    static string Check(DestroyerDesign d, DestroyerFigures r, ShipModel m, out string floats)
    {
        HullForm f = m.form; double volume = 0, up = 0, inertia = 0; const int K = 200, Y = 400; for (int i = 0; i < K; i++) { double h = (i + .5) / K * f.T, a = 0; for (int j = 0; j < Y; j++) a += 2 * f.Half((j + .5f) / Y * f.L - f.L / 2, (float)h) * f.L / Y; a *= f.T / K; volume += a; up += a * h; } for (int i = 0; i < Y; i++) { float w = f.Half((i + .5f) / Y * f.L - f.L / 2, f.T); inertia += 2 / 3.0 * w * w * w * f.L / Y; }
        double steady = up / volume + inertia / volume, rule = .53 * r.T + .052 * d.bwl * d.bwl / (r.T * d.cb); floats = string.Format(CultureInfo.InvariantCulture, "displaces {0:0} t, weighs {1:0}; metacentre {2:0.00} m over the keel, by the rules {3:0.00}", volume * 1.025, r.t, steady, rule);
        if (Math.Abs(volume * 1.025 / r.t - 1) > .012) return "floats wrong: " + floats; if (Math.Abs(steady - rule) > (d.cb * d.lwl / d.bwl < 4.7 ? .09 : .012) * rule) return "steadiness: " + floats;
        foreach (string need in new[] { "bottom", "band", "side", "house", "deck", "dark", "steel", "bronze" }) if (!m.skins.ContainsKey(need)) return "no surface " + need;
        foreach (var s in m.skins)
        {
            PartMesh q = s.Value; if (q.vertices.Count > 65000) return s.Key + " has too many corners: " + q.vertices.Count; foreach (Vector3 v in q.vertices) if (Bad(v.x + v.y + v.z) || Mathf.Abs(v.x) > d.bwl * .5f + 5 || Mathf.Abs(v.y) > d.lwl * .56f || v.z > 1 || v.z < -45) return s.Key + " corner " + P(v);
            for (int i = 0; i < q.triangles.Count; i += 3) { Vector3 a = q.vertices[q.triangles[i]], b = q.vertices[q.triangles[i + 1]], c = q.vertices[q.triangles[i + 2]], w = Vector3.Cross(b - a, c - a); if (w.magnitude > 1e-4f && Vector3.Dot(w, q.normals[q.triangles[i]]) < -1e-5f) return s.Key + " has a face turned inwards at " + P(a); }
        }
        foreach (Vector3[] s in m.solids) if (s.Length < 8 || s.Length > 250 || s.Any(v => Bad(v.x + v.y + v.z))) return "collision shape with " + s.Length + " corners"; return Stands(d, r);
    }
    // nothing stands in anything else: guns, tubes, funnels and the bridge, as seen from above
    static string Stands(DestroyerDesign d, DestroyerFigures r)
    {
        var big = r.plan.items.Where(i => i.kind == "gun" || i.kind == "tubes" || i.kind == "funnel" || i.kind == "bridge").ToList(); foreach (DeckItem a in big) foreach (DeckItem b in big) if (big.IndexOf(a) < big.IndexOf(b)) { double la = Math.Abs(a.way) == 90 ? a.w : a.l, lb = Math.Abs(b.way) == 90 ? b.w : b.l, wa = Math.Abs(a.way) == 90 ? a.l : a.w, wb = Math.Abs(b.way) == 90 ? b.l : b.w; if (Math.Abs(a.z - b.z) < (la + lb) / 2 - .35 && Math.Abs(a.x - b.x) < (wa + wb) / 2 - .05) return a.kind + " stands in " + b.kind + " at " + N((float)a.z) + " and " + N((float)b.z); }
        foreach (DeckItem a in big) if (Math.Abs(a.x) + (Math.Abs(a.way) == 90 ? 1 : a.w / 2) > r.plan.Half(a.z) + .9) return a.kind + " stands over the side at " + N((float)a.z); return Turning(d, r.plan);
    }
    // every main gun turns from its rest to both sides, fires abeam, and meets no light gun on the way round
    static string Turning(DestroyerDesign d, DestroyerPlan p)
    {
        foreach (DestroyerPlan.Arc a in p.Arcs())
        {
            string which = "gun " + (a.gun.n + 1); if (a.Port < 60 || a.Starboard < 60) return which + " turns only " + a.Port + " degrees to port and " + a.Starboard + " to starboard"; if (!(a.gun.x > -1 && a.Fires(90)) && !(a.gun.x < 1 && a.Fires(270))) return which + " can't fire abeam"; if (a.gun.x == 0 && a.Fires(90) != a.Fires(270)) return which + " fires to one side only";
            foreach (DeckItem i in p.items.Where(i => i.kind == "mb" || i.kind == "lb")) { double r = i.kind == "lb" ? .9 : i.n > 2 ? 1.9 : 1.55, far = Math.Sqrt((i.x - a.gun.x) * (i.x - a.gun.x) + (i.z - a.gun.z) * (i.z - a.gun.z)); if (far < p.Swing + r && i.foot + 1.8 > a.gun.foot + .2 && i.foot < a.gun.foot + a.gun.h) return which + " turns into a light gun at " + N((float)i.z); }
        }
        return null;
    }
    static int Main(string[] a)
    {
        string said; if (a[1] == "test")
        {
            int share = a.Length > 2 ? int.Parse(a[2]) : 0, of = a.Length > 2 ? int.Parse(a[3]) : 1, failed = 0, n = 0, most = 0; var dice = new System.Random(7); if (share == 0) foreach (var s in DestroyerDesign.Ships) { DestroyerDesign d = DestroyerDesign.Of(s.title); DestroyerFigures r = d.Figures(); ShipModel m = DestroyerBuilder.Build(d, r); string e = Check(d, r, m, out said); int set = r.plan.items.Where(i => i.kind == "mb").Sum(i => i.n), low = r.plan.items.Where(i => i.kind == "lb").Sum(i => i.n); if (e == null && (set != d.mb || low != d.lb)) e = "only " + set + " of " + d.mb + " medium and " + low + " of " + d.lb + " light guns have a place"; if (e != null) failed++; Console.WriteLine((e == null ? "ok     " : "WRONG  ") + s.title + ": " + (e ?? said) + "; " + m.Triangles + " triangles"); }
            string[] keys = new DestroyerDesign().ToString().Split(' ').Skip(1).Select(x => x.Split(':')[0]).ToArray(); var clock = System.Diagnostics.Stopwatch.StartNew(); int built = 0; for (int i = 0; i < 480; i++)
            {
                if (i % of != share) continue;
                DestroyerDesign d = DestroyerDesign.Of(DestroyerDesign.Ships[i % 12].title); if (i < 108) d.sty = DestroyerDesign.Styles[i / 12].key; else { dice = new System.Random(i); for (int k = 0; k < 2 + i % 8; k++) { string key = keys[dice.Next(keys.Length)], was = d.Get(key); double v; d.Put(key, double.TryParse(was, NumberStyles.Float, CultureInfo.InvariantCulture, out v) && dice.Next(3) > 0 ? (v * (.75 + .5 * dice.NextDouble()) + dice.Next(3) - 1).ToString(CultureInfo.InvariantCulture) : DestroyerDesign.Of(DestroyerDesign.Ships[dice.Next(12)].title).Get(key)); } }
                d.Tidy(); DestroyerFigures r = d.Figures(); if (d.Faults(r).Count > 0) continue; ShipModel m = DestroyerBuilder.Build(d, r); built++; most = Math.Max(most, m.Triangles); string e = Check(d, r, m, out said); if (e != null) { if (n++ < 14) Console.WriteLine("WRONG  " + e + "\n       " + d); failed++; }
            }
            Console.WriteLine((failed == 0 ? "ok     " : "WRONG  ") + built + " other designs without a fault, " + failed + " broken, at most " + most + " triangles, " + clock.ElapsedMilliseconds / Math.Max(1, built) + " ms each"); return failed == 0 ? 0 : 1;
        }
        var all = new List<string>(); foreach (string text in a.Skip(1))
        {
            var real = DestroyerDesign.Ships.Where(s => text == s.title || text.StartsWith(s.title + " ") && text.Contains(":")).FirstOrDefault(); DestroyerDesign d = DestroyerDesign.Parse(real != null ? real.set + text.Substring(real.title.Length) : text); DestroyerFigures r = d.Figures(); ShipModel m = DestroyerBuilder.Build(d, r); string e = Check(d, r, m, out said); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + text + ": " + (e ?? said) + "; " + m.Triangles + " triangles"); foreach (var w in d.Faults(r)) Console.WriteLine("       fault: " + w.text);
            all.Add("{\"name\":\"" + (real != null ? real.name + ", " + real.country : "") + "\",\"T\":" + N(m.form.T) + ",\"caliber\":203,\"heavy\":127,\"skins\":{" + string.Join(",", m.skins.Select(s => "\"" + s.Key + "\":" + Json(s.Value)).ToArray()) + "},\"guns\":[]}");
        }
        File.WriteAllText(a[0], "[" + string.Join(",\n", all.ToArray()) + "]"); return 0;
    }
}
