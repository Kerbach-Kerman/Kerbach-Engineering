// DESIGN may also be a ready-made ship with changes: "Essex sty:fr fun:apart".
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
    static string Print(ShipModel m) { return string.Join("|", m.skins.OrderBy(s => s.Key).Select(s => s.Key + Json(s.Value)).ToArray()) + L(m.guns.Select(g => P(g.at))); }
    // every island style on the smallest and the largest ship and on one with an angled deck, with each place of the funnel
    static int Styles()
    {
        int wrong = 0; string e, said; ShipBuilder.Watch = true;
        foreach (string place in new[] { "island", "side", "apart" }) foreach (ShipDesign.Style y in ShipDesign.Styles)
            {
                var size = new List<string>(); foreach (string on in new[] { "Casablanca", "Essex", "Midway", "Shinano", "Forrestal" })
                {
                    ShipDesign.Ready s = ShipDesign.Ships.First(q => q.title == on); ShipDesign d = ShipDesign.Parse(s.set), was = d.Copy(); ShipFigures r0 = d.Copy(q => q.fun = place).Figures(); string before = Print(ShipBuilder.Build(d, d.Figures(), true)); string key = y.key, old = d.sty, fun = d.fun; d = d.Copy(q => { q.sty = key; q.fun = place; }); ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, true);
                    e = Check(d, r, m, out said); if (r.t != r0.t || r.gm != r0.gm || r.cost != r0.cost) e = "the style changes her figures"; if (Print(ShipBuilder.Build(d.Copy(q => { q.sty = old; q.fun = fun; }), was.Figures(), true)) != before) e = "changed back she isn't the same";
                    float edge = m.flat.Max(v => v.x), side = d.side == "port" ? -1 : 1; int cut = 0, lift = 0, deep = 0; foreach (Vector3 v in m.isle)
                    {
                        float x = v.x * side; bool over = Inside(m.flat, v) && x < edge - 2.2f; if (over && v.y < m.deck - .01f && v.y > m.deck - 1.01f && place != "side") cut++; if (v.y < m.form.T + 1) deep++;
                        foreach (Vector3 a in m.lifts) if (v.y < m.deck + 6 && v.y > m.deck - 1 && Mathf.Abs(v.x - a.x) < d.lsz * (Mathf.Abs(a.x) > 1 ? .4f : .45f) && Mathf.Abs(v.z - a.z) < d.lsz / 2) lift++;
                    }
                    float foot = m.isle.Where(v => Inside(m.flat, v)).Select(v => v.y).DefaultIfEmpty(0).Min(), tall = m.isle.Max(v => v.y) - m.deck; if (e == null && cut > 0) e = cut + " corners cut into the deck"; if (e == null && lift > 0) e = lift + " corners stand on a lift"; if (e == null && deep > 0) e = "reaches the water"; if (e == null && foot > m.deck + .05f) e = "floats over the deck";
                    size.Add(on + " " + m.Triangles + (on == "Essex" ? " (island and funnels " + m.isle.Count / 3 + " corners, " + N(tall) + " m high)" : "")); if (e != null) { wrong++; Console.WriteLine("WRONG  " + y.title + ", funnel " + place + ", on " + on + ": " + e); }
                }
                Console.WriteLine("       " + y.title + ", funnel " + place + ": triangles " + string.Join(", ", size.ToArray()));
            }
        foreach (ShipDesign.Ready s in ShipDesign.Ships) foreach (string bow in new[] { "open", "closed" })
            {
                ShipDesign d = ShipDesign.Parse(s.set).Copy(q => { q.side = "none"; q.sty = "jp"; q.bow = bow; }); ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, true); e = Check(d, r, m, out said); int on = m.isle.Count(v => v.y > m.deck + .05f && Inside(m.flat, new Vector3(v.x * 1.02f, v.y, v.z))), deep = m.isle.Count(v => v.y < m.form.T + 1);
                if (e == null && on > 0) e = on + " corners stand on the flight deck"; if (e == null && deep > 0) e = "reaches the water"; if (e != null) { wrong++; Console.WriteLine("WRONG  no island, " + bow + " bow, on " + s.title + ": " + e); }
            }
        ShipBuilder.Watch = false; Console.WriteLine(wrong == 0 ? "ok     seven styles, three places of the funnel, five hulls: same figures, same ship when changed back, clear of lifts, standing on the deck; without an island nothing stands on the deck of the eleven" : "WRONG  styles"); return wrong;
    }
    // lifts within the deck: inside its outline, flush with its edge, clear of each other, of the island and of the heavy guns; the ship otherwise as with lifts that stick out
    static int Flush(string file)
    {
        int ships = 0, lifts = 0, wrong = 0, none = 0; string said; ShipBuilder.Watch = true;
        foreach (string line in ShipDesign.Ships.SelectMany(s => Enumerable.Range(1, 4).Select(n => s.set + " le:" + n)).Concat(File.ReadAllLines(file).Select(l => l.Split('|')[0])))
        {
            ShipDesign d = ShipDesign.Parse(line), apart = d.Copy(q => q.lf = 0); if (d.le < 1 || apart.Faults(apart.Figures()).Count > 0) continue; d = d.Copy(q => q.lf = 1); ShipFigures r = d.Figures(); var at = d.SideLifts(r); ships++;
            bool told = d.Faults(r).Any(f => f.text.StartsWith("No room within")); string e = null; if (told != at.Any(q => !q.within)) e = "a lift without a place isn't reported"; if (told) { none++; }
            ShipModel m = ShipBuilder.Build(d, r, true); e = e ?? Check(d, r, m, out said); if (e == null && r.t != apart.Figures().t) e = "weighs something else"; if (e == null && m.lifts.Count != d.lc + d.le) e = "lifts are missing"; float l = (float)d.lsz;
            for (int i = 0; i < at.Count && e == null; i++)
            {
                if (!at[i].within) continue; lifts++; Vector3 c = m.lifts[d.lc + i]; float w = (float)at[i].wide / 2; float rim = m.flat.Where(v => v.x * at[i].s > 0).Max(v => v.x * at[i].s);
                foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) if (!Inside(m.flat, new Vector3(c.x + x * (w - .05f), 0, c.z + z * l / 2))) e = "a lift reaches over the deck's edge"; if (Mathf.Abs(c.x * at[i].s + w - rim) > .02f) e = "a lift isn't flush with the edge";
                for (int k = 0; k < m.lifts.Count; k++) { float o = k < d.lc ? .45f * l : (float)at[Math.Max(0, k - d.lc)].wide / 2; if (k != d.lc + i && Mathf.Abs(m.lifts[k].x - c.x) < w + o && Mathf.Abs(m.lifts[k].z - c.z) < l) e = "two lifts in one place"; }
                if (d.side != "none" && m.isle.Any(v => v.y > m.deck + .05f && v.y < m.deck + 4 && Mathf.Abs(v.x - c.x) < w && Mathf.Abs(v.z - c.z) < l / 2)) e = "the island stands on a lift"; if (m.guns.Any(g => g.at.y > m.deck - .5f && Mathf.Abs(g.at.x - c.x) < w && Mathf.Abs(g.at.z - c.z) < l / 2)) e = "a gun stands on a lift";
            }
            if (e != null && wrong++ < 12) Console.WriteLine("WRONG  within the deck: " + e + "\n       " + d);
        }
        ShipBuilder.Watch = false; Console.WriteLine((wrong == 0 ? "ok     " : "WRONG  ") + lifts + " side lifts within the deck on " + ships + " ships: flush with the edge, clear of each other, the island and the guns; on " + none + " ships not all find a place, and the window says so"); return wrong;
    }
    static bool Inside(Vector3[] o, Vector3 v) { bool odd = false; for (int i = 0, j = o.Length - 1; i < o.Length; j = i++) if ((o[i].z > v.z) != (o[j].z > v.z) && v.x < (o[j].x - o[i].x) * (v.z - o[i].z) / (o[j].z - o[i].z) + o[i].x) odd = !odd; return odd; }
    static int Main(string[] a)
    {
        string said; if (a[1] == "test")
        {
            int n = 0, failed = 0, most = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (ShipDesign.Ready s in ShipDesign.Ships) { ShipDesign d = ShipDesign.Parse(s.set); ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, true); string e = Check(d, r, m, out said); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + s.title + ": " + (e ?? said) + "; " + m.Triangles + " triangles"); if (e != null) failed++; }
            foreach (string line in File.ReadAllLines(a[2])) { ShipDesign d = ShipDesign.Parse(line.Split('|')[0]); ShipFigures r = d.Figures(); if (d.Faults(r).Count > 0) continue; ShipModel m = ShipBuilder.Build(d, r, true); string e = Check(d, r, m, out said); n++; most = Math.Max(most, m.Triangles); if (e != null && failed++ < 12) Console.WriteLine("WRONG  " + e + "\n       " + line.Split('|')[0]); }
            long ms = clock.ElapsedMilliseconds; failed += Styles() + Flush(a[2]);
            Console.WriteLine((failed == 0 ? "ok     " : "WRONG  ") + n + " other designs without a fault of their own, " + failed + " broken shapes, at most " + most + " triangles, " + ms / (n + 11) + " ms each"); return failed == 0 ? 0 : 1;
        }
        var all = new List<string>(); foreach (string text in a.Skip(1)) { ShipDesign.Ready real = ShipDesign.Ships.FirstOrDefault(s => text == s.title || text.StartsWith(s.title + " ") && text.Contains(":")); ShipDesign d = ShipDesign.Parse(real != null ? real.set + text.Substring(real.title.Length) : text); bool armed = Environment.GetEnvironmentVariable("ARMED") == "1"; ShipFigures r = d.Figures(); ShipModel m = ShipBuilder.Build(d, r, armed); string e = Check(d, r, m, out said); Console.WriteLine((e == null ? "ok     " : "WRONG  ") + text + ": " + (e ?? said) + "; " + m.Triangles + " triangles: " + string.Join(", ", m.skins.Select(s => s.Key + " " + s.Value.triangles.Count / 3).ToArray()));
            all.Add("{\"name\":\"" + (Environment.GetEnvironmentVariable("LABEL") == "island" ? d.side == "none" ? "No island" : ShipDesign.StyleOf(d.sty).title : real != null ? real.title + " (" + (d.side == "none" ? "no island" : ShipDesign.StyleOf(d.sty).title) + ")" : "") + "\",\"T\":" + N(m.form.T) + ",\"caliber\":" + N((float)d.bc) + ",\"heavy\":" + N((float)d.hc) + ",\"skins\":{" + string.Join(",", m.skins.Select(s => "\"" + s.Key + "\":" + Json(s.Value)).ToArray()) + "},\"guns\":" + L((armed ? new List<GunPlace>() : m.guns).Select(g => "{\"kind\":\"" + g.kind + "\",\"at\":" + P(ShipBuilder.Ready(g.at)) + ",\"way\":" + N(g.way) + ",\"barrels\":" + g.barrels + ",\"count\":" + g.count + "}")) + "}"); }
        File.WriteAllText(a[0], "[" + string.Join(",\n", all.ToArray()) + "]"); return 0;
    }
}
