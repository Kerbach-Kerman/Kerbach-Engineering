// TankDump OUT.json "DESIGN|key=value|..." ...: writes designed tanks for tank_preview.py.   TankDump - test: random designs; fails if a number is not finite, a face points inwards or a mesh is too large.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design; using UnityEngine;
static class TankDump
{
    static string N(float f) { return f.ToString("0.#####", CultureInfo.InvariantCulture); }
    static string P(Vector3 v) { return "[" + N(v.x) + "," + N(v.y) + "," + N(v.z) + "]"; }
    static string L(IEnumerable<string> l) { return "[" + string.Join(",", l.ToArray()) + "]"; }
    static string Json(PartMesh q) { return "{\"v\":" + L(q.vertices.Select(P)) + ",\"n\":" + L(q.normals.Select(P)) + ",\"uv\":" + L(q.uv.Select(v => "[" + N(v.x) + "," + N(v.y) + "]")) + ",\"t\":" + L(Enumerable.Range(0, q.triangles.Count / 3).Select(i => "[" + q.triangles[3 * i] + "," + q.triangles[3 * i + 1] + "," + q.triangles[3 * i + 2] + "]")) + "}"; }
    static bool Bad(float f) { return float.IsNaN(f) || float.IsInfinity(f); }
    static string Check(string name, PartMesh q, bool may)
    {
        if (q == null) return may ? null : name + " is missing"; if (q.vertices.Count > 65000) return name + " has too many corners"; foreach (Vector3 v in q.vertices) if (Bad(v.x + v.y + v.z) || v.magnitude > 14) return name + " corner " + P(v); foreach (Vector3 v in q.normals) if (Bad(v.x) || Mathf.Abs(v.magnitude - 1) > .01f) return name + " normal"; foreach (Vector2 v in q.uv) if (Bad(v.x + v.y)) return name + " picture";
        for (int i = 0; i < q.triangles.Count; i += 3) { Vector3 a = q.vertices[q.triangles[i]], b = q.vertices[q.triangles[i + 1]], c = q.vertices[q.triangles[i + 2]], w = Vector3.Cross(b - a, c - a); if (w.magnitude > 1e-5f && Vector3.Dot(w, q.normals[q.triangles[i]] + q.normals[q.triangles[i + 1]] + q.normals[q.triangles[i + 2]]) < 0) return name + " has a face the wrong way round"; } return null;
    }
    static string All(TankDesign d, out int triangles)
    {
        HullModel h = TankBuilder.Hull(d); TurretModelT t = TankBuilder.Turret(d); TrackModel k = TankBuilder.Track(d, 1); triangles = new[] { h.skin, h.metal, t.skin, t.metal, t.mantletSkin, t.barrelSkin, t.barrelMetal }.Sum(q => q.triangles.Count / 3) + 2 * (k.belts[0].triangles.Count + k.arms.triangles.Count + k.driveSkin.triangles.Count + k.driveMetal.triangles.Count + k.idlerSkin.triangles.Count + k.idlerMetal.triangles.Count + d.wheels * (k.wheelSkin.triangles.Count + k.wheelMetal.triangles.Count)) / 3;
        string e = Check("hull skin", h.skin, false) ?? Check("hull metal", h.metal, false) ?? Check("turret skin", t.skin, false) ?? Check("turret metal", t.metal, false) ?? Check("mantlet", t.mantletSkin, false) ?? Check("barrel", t.barrelSkin, false) ?? Check("bore", t.barrelMetal, false) ?? Check("belt", k.belts[1], false) ?? Check("arms", k.arms, false) ?? Check("wheel", k.wheelMetal, false) ?? Check("wheel skin", k.wheelSkin, false) ?? Check("sprocket", k.driveMetal, false) ?? Check("sprocket skin", k.driveSkin, false) ?? Check("idler", k.idlerSkin, false);
        if (e != null) return e; foreach (Vector3[] s in h.solids.Concat(new[] { t.solid, t.barrelSolid, k.solid })) if (s.Length < 4 || s.Length > 250 || s.Any(v => Bad(v.x + v.y + v.z))) return "collision shape with " + s.Length + " corners";
        foreach (string f in TankDesign.Plates) if (f != "tt" && !(f[0] == 't' ? t.plates : h.plates).Any(p => p.tag == f)) return "no plate " + f; if (Bad(t.least + t.most) || t.most <= t.least) return "aim"; return null;
    }
    static int Main(string[] a)
    {
        if (a[1] == "test")
        {
            int lines = 0, others = 0, failed = 0, most = 0; string worst = ""; var clock = System.Diagnostics.Stopwatch.StartNew(); foreach (string line in File.ReadAllLines(a[2]).Where((q, i) => i % 6 == 0)) { TankDesign d = TankDesign.Parse(line.Split('\t')[1]); int n; string e; try { e = All(d, out n); } catch (Exception x) { e = x.ToString(); n = 0; } lines++; if (n > most) { most = n; worst = d.ToString(); } if (e != null && failed++ < 6) Console.WriteLine("FAILED " + e + ": " + d); if (!d.Turret) continue; TankDesign w = d.Copy(); w.Set("like", TankDesign.RealTurrets[lines % TankDesign.RealTurrets.Length].id); if (lines % 3 == 0) { w.Set("tlo", (lines % 41).ToString()); w.Set("plan", TankDesign.Plans[lines % 5].id); w.Set("rnd", (lines * 7 % 101).ToString()); w.armt = TankDesign.Joints[lines % 3].id; } try { e = All(w, out n); } catch (Exception x) { e = x.ToString(); } others++; if (n > most) most = n; if (e != null && failed++ < 6) Console.WriteLine("FAILED " + e + ": " + w); }
            Console.WriteLine(lines + " tanks and " + others + " with other turrets, " + failed + " failed, at most " + most + " triangles, " + clock.ElapsedMilliseconds / (lines + others) + " ms each"); return failed == 0 ? 0 : 1;
        }
        var all = new List<string>(); foreach (string text in a.Skip(1))
        {
            string[] w = text.Split('|'); TankDesign d = TankDesign.Parse(w[0]); foreach (string q in w.Skip(1)) d.Set(q.Split('=')[0], q.Split('=')[1]); int n; string e = All(d, out n); HullModel h = TankBuilder.Hull(d); TurretModelT t = TankBuilder.Turret(d); TrackModel k = TankBuilder.Track(d, 1), k2 = TankBuilder.Track(d, -1); Console.WriteLine((e ?? "ok") + ", " + n + " triangles, belt " + k.belts[0].triangles.Count / 3 + ", links " + k.links + ", aim " + t.least + " to " + t.most);
            all.Add("{\"hull\":" + L(new[] { h.skin, h.metal }.Select(Json)) + ",\"turret\":" + P(h.turret) + ",\"tracks\":" + L(new[] { h.trackRight, h.trackLeft }.Select(P)) + ",\"half\":" + N((float)d.tw / 200) + ",\"rest\":" + N(k.rest) + ",\"tower\":" + L(new[] { t.skin, t.metal, t.mantletSkin, t.mantletMetal, t.barrelSkin, t.barrelMetal }.Select(Json)) + ",\"pivot\":" + P(t.pivot) + ",\"sides\":" + L(new[] { k, k2 }.Select(q => "{\"belt\":" + Json(q.belts[0]) + ",\"arms\":" + Json(q.arms) + ",\"wheel\":" + L(new[] { q.wheelSkin, q.wheelMetal }.Select(Json)) + ",\"wheels\":" + L(q.wheels.Select(P)) + ",\"drive\":" + L(new[] { q.driveSkin, q.driveMetal }.Select(Json)) + ",\"driveAt\":" + P(q.drive) + ",\"idler\":" + L(new[] { q.idlerSkin, q.idlerMetal }.Select(Json)) + ",\"idlerAt\":" + P(q.idler) + ",\"roller\":" + Json(q.roller) + ",\"rollers\":" + L(q.rollers.Select(P)) + "}")) + ",\"lap\":" + d.lap + ",\"cast\":[" + (d.armk == "cast" ? 1 : 0) + "," + (d.armt == "cast" ? 1 : 0) + "],\"casemate\":" + (d.Turret ? 0 : 1) + "}");
        }
        File.WriteAllText(a[0], "[" + string.Join(",\n", all.ToArray()) + "]"); return 0;
    }
}
