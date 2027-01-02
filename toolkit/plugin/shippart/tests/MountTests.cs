// The guns on a designed ship's deck against the gun designer that makes them, and the craft file that they are written into. See mounts.sh.
using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering; using KerbachEngineering.Design; using UnityEngine;

// as much of KSP's as GunAssembly.cs uses, working
public class ConfigNode
{
    public string name; readonly List<KeyValuePair<string, string>> values = new List<KeyValuePair<string, string>>(); readonly List<ConfigNode> nodes = new List<ConfigNode>(); public ConfigNode(string n) { name = n; }
    public string GetValue(string n) { return values.Where(v => v.Key == n).Select(v => v.Value).FirstOrDefault(); } public string[] GetValues(string n) { return values.Where(v => v.Key == n).Select(v => v.Value).ToArray(); } public void AddValue(string n, string v) { values.Add(new KeyValuePair<string, string>(n, v)); }
    public bool SetValue(string n, string v) { int i = values.FindIndex(o => o.Key == n); if (i < 0) return false; values[i] = new KeyValuePair<string, string>(n, v); return true; } public bool SetValue(string n, string v, bool make) { if (SetValue(n, v)) return true; if (make) AddValue(n, v); return make; } public void RemoveValues(string n) { values.RemoveAll(v => v.Key == n); }
    public ConfigNode[] GetNodes(string n) { return nodes.Where(o => o.name == n).ToArray(); } public ConfigNode AddNode(string n) { var o = new ConfigNode(n); nodes.Add(o); return o; } public void AddNode(ConfigNode o) { nodes.Add(o); } public void RemoveNodes(string n) { nodes.RemoveAll(o => o.name == n); }
    public ConfigNode CreateCopy() { var c = new ConfigNode(name); c.values.AddRange(values); foreach (ConfigNode o in nodes) c.nodes.Add(o.CreateCopy()); return c; }
}

static class MountTests
{
    static int wrong; static void Ok(bool good, string what) { if (!good) { wrong++; if (wrong < 25) Console.WriteLine("WRONG  " + what); } }
    static string S(string form, params object[] with) { return string.Format(CultureInfo.InvariantCulture, form, with); }
    static Dictionary<string, float> shells; static int cramped;

    static string Check(string who, DestroyerShipPlan plan)
    {
        List<DeckGun> guns = plan.DeckGuns; int cal = (int)Math.Round(plan.d.mc); if (cal < 100 || cal > 150) { Ok(guns.Count == 0, who + ": guns of " + cal + " mm"); return who + ": " + cal + " mm guns stay shapes"; }
        Ok(guns.Count == plan.r.mounts, who + ": " + guns.Count + " guns instead of " + plan.r.mounts); if (guns.Count == 0) return who + ": none"; GunDesign g = GunDesign.Parse(guns[0].design); g.Tidy(); GunFigures f = g.Figures(); ShipMountModel m = ShipMountBuilder.Build(g);
        Ok(g.ToString() == guns[0].design, who + ": the gun designer reads\n       " + guns[0].design + " as\n       " + g); Ok(Math.Abs(f.kg / 1000 - guns[0].tonnes) < .001f * guns[0].tonnes, who + S(": weighs {0} t there, {1} here", f.kg / 1000, guns[0].tonnes)); Ok(Math.Abs(f.cost - guns[0].cost) < .002f * f.cost, who + S(": costs {0} there, {1} here", f.cost, guns[0].cost));
        Ok(g.Ammo == guns[0].ammo && shells.ContainsKey(g.Ammo), who + ": fires " + g.Ammo + ", the magazine holds " + guns[0].ammo); Ok(Math.Abs(f.rate / g.Guns - DestroyerDesign.Rate(cal, plan.d.enc > 0, plan.d.dp > 0)) < .1, who + S(": fires {0} a minute and barrel", f.rate / g.Guns)); Ok(guns[0].part == "kerbachShipGun_" + new[] { "ww1", "interwar", "ww2early", "ww2late", "postwar" }[g.era], who + ": part " + guns[0].part);
        float reach = m.muzzles.Max(v => v.z); Ok(reach < plan.r.plan.Muzzle + .25, who + S(": the barrels reach {0:0.00} m, the ship left room for {1:0.00}", reach, plan.r.plan.Muzzle)); float round = m.body.Max(v => Mathf.Sqrt(v.x * v.x + v.z * v.z)); Ok(round < plan.r.plan.Swing + .2, who + S(": its house turns in {0:0.00} m, the ship left {1:0.00}", round, plan.r.plan.Swing));
        foreach (DeckGun one in guns)
        {
            Ok(one.port >= 60 && one.starboard >= 60 && one.port <= 180 && one.starboard <= 180, who + S(": gun {0} turns {1} and {2}", one.place, one.port, one.starboard)); DeckItem at = plan.r.plan.Guns[one.place]; Quaternion turn = GunAssembly.Facing(one.way);
            Vector3 up = turn * Vector3.up, ahead = turn * Vector3.forward, right = turn * Vector3.right; double a = at.way * Math.PI / 180; Ok((up - new Vector3(0, 0, -1)).magnitude < 1e-3f && (ahead - new Vector3((float)Math.Sin(a), (float)Math.Cos(a), 0)).magnitude < 1e-3f, who + S(": gun {0} looks {1}, up {2}", one.place, ahead, up));
            Ok((right - new Vector3((float)Math.Cos(a), -(float)Math.Sin(a), 0)).magnitude < 1e-3f, who + ": gun " + one.place + " has left and right changed");       // looks astern: its right is the ship's port side
        }
        float shell = guns.Sum(x => x.rounds) * shells[g.Ammo], all = guns.Sum(x => x.tonnes); Ok(shell + all < plan.r.guns + .008f * plan.weight, who + S(": guns and shells of {0:0} t, the ship counted {1:0}", shell + all, plan.r.guns));       // a small gun's whole round weighs more than the ship's rule says: the hull makes up for it, up to .8 % of the ship
        ShipModel full = plan.Model(), bare = plan.Model(guns.Select(x => x.place).ToList()), one_ = plan.Model(new[] { 0 }); Ok((guns.Count == 1 || bare.Triangles < one_.Triangles) && one_.Triangles < full.Triangles, who + ": the hull still draws its guns"); Ok(full.solids.Count - bare.solids.Count == guns.Count && full.solids.Count - one_.solids.Count == 1, who + ": collision shapes " + full.solids.Count + ", without guns " + bare.solids.Count);
        return S("{0}: {1} x {2}, {3:0.0} t each, {4} shells = {5:0} t, {6}, {7}/{8} triangles", who, guns.Count, g.Name, guns[0].tonnes, guns.Sum(x => x.rounds), shell, string.Join(" ", guns.Select(x => x.port + "/" + x.starboard).ToArray()), bare.Triangles, full.Triangles);
    }

    // carriers: single and twin mounts on one ship, each with limits of its own. Worked out again here: a shot, level and as wide as the barrels, along every degree that the gun may turn to
    static string Check(string who, CarrierPlan plan, bool ready)
    {
        ShipDesign d = plan.d; List<DeckGun> guns = plan.DeckGuns; int cal = (int)Math.Round(d.hc); if (cal < 100) { Ok(guns.Count == 0, who + ": guns of " + cal + " mm"); return who + ": " + cal + " mm guns stay shapes"; }
        if (!ready) cramped += d.h1 + d.h2 - guns.Count; else Ok(guns.Count == d.h1 + d.h2, who + ": " + guns.Count + " guns instead of " + (d.h1 + d.h2)); if (guns.Count == 0) return who + ": none"; ShipModel full = plan.Model(), bare = plan.Model(guns.Select(x => x.place).ToList()), less = plan.Model(new[] { 0 }); List<GunPlace> places = full.guns.Where(g => g.Heavy).ToList(); var said = new List<string>(); double shell = 0, all = 0; float top = full.deck;
        Ok((guns.Count == 1 || bare.Triangles < less.Triangles) && less.Triangles < full.Triangles, who + ": the hull still draws its guns"); Ok(full.solids.Count == bare.solids.Count, who + ": collision shapes change with the guns");
        foreach (DeckGun one in guns)
        {
            GunPlace at = places[one.place]; bool two = at.kind == "twin"; GunDesign g = GunDesign.Parse(one.design); g.Tidy(); GunFigures f = g.Figures(); ShipMountModel m = ShipMountBuilder.Build(g); string gun = who + ": gun " + (one.place + 1); Ok(g.ToString() == one.design, gun + ": the gun designer reads\n       " + one.design + " as\n       " + g); Ok(g.nx == (two ? 2 : 1) && g.High && g.Housed == ((two ? d.e2 : d.e1) > 0), gun + ": " + g.Name);
            Ok(Math.Abs(f.kg / 1000 - one.tonnes) < .001f * one.tonnes, gun + S(" weighs {0} t there, {1} here", f.kg / 1000, one.tonnes)); Ok(Math.Abs(f.cost - one.cost) < .002f * f.cost, gun + " costs " + f.cost + ", here " + one.cost); Ok(g.Ammo == one.ammo && shells.ContainsKey(g.Ammo), gun + " fires " + g.Ammo); Ok(one.part == "kerbachShipGun_" + new[] { "ww1", "interwar", "ww2early", "ww2late", "postwar" }[g.era], gun + ": part " + one.part);
            shell += one.rounds * shells[one.ammo]; all += one.tonnes; float round = m.body.Max(v => Mathf.Sqrt(v.x * v.x + v.z * v.z)), reach = m.muzzles.Max(v => v.z); Ok(round < d.Swing(two) + .2f, gun + S(" turns in {0:0.00} m, the ship left {1:0.00}", round, d.Swing(two)));
            Quaternion turn = GunAssembly.Facing(one.way); double a = at.way * Math.PI / 180; Ok((turn * Vector3.up - new Vector3(0, 0, -1)).magnitude < 1e-3f && (turn * Vector3.forward - new Vector3((float)Math.Sin(a), (float)Math.Cos(a), 0)).magnitude < 1e-3f, gun + " looks the wrong way");
            // clear of her own flight deck while it turns, and of the deck and the lifts when it fires
            bool low = -one.at.z < top - 1; float gap = low ? Beside(full.flat, new Vector2(one.at.x, one.at.y)) : 99; Ok(gap > round, gun + S(" stands {0:0.00} m from the flight deck and turns in {1:0.00}", gap, round));
            foreach (int deg in new[] { -(int)one.port, (int)one.starboard }) for (float out_ = reach; low && out_ < 300; out_ += 1) { double w = (one.way + deg) * Math.PI / 180; var p = new Vector2(one.at.x + out_ * (float)Math.Sin(w), one.at.y + out_ * (float)Math.Cos(w)); if (Within(full.flat, p)) { Ok(false, gun + " fires under the flight deck at " + deg + " degrees"); break; } if (full.lifts.Skip(d.lc).Any(l => Math.Abs(l.x - p.x) < d.lsz * .4 && Math.Abs(l.z - p.y) < d.lsz / 2)) { Ok(false, gun + " fires through a lift at " + deg + " degrees"); break; } }
            foreach (DeckGun o in guns) if (o.place != one.place) { float far = new Vector2(o.at.x - one.at.x, o.at.y - one.at.y).magnitude; Ok(far > round + d.Swing(places[o.place].kind == "twin") || Math.Abs(o.at.z - one.at.z) > 3, gun + S(" and {0} are {1:0.0} m apart", o.place + 1, far)); }
            if (ready) Ok(one.port >= 40 && one.starboard >= 40, gun + S(" turns only {0} and {1}", one.port, one.starboard)); said.Add(one.port + "/" + one.starboard);
        }
        Ok(shell + all < plan.r.guns + .008f * plan.weight, who + S(": guns and shells of {0:0} t, the ship counted {1:0}", shell + all, plan.r.guns)); return S("{0}: {1} single, {2} twin of {3} mm, {4:0} t, {5} shells = {6:0} t of {7:0}, {8}, {9}/{10} triangles", who, d.h1, d.h2, cal, all, guns.Sum(x => x.rounds), shell, plan.r.guns, string.Join(" ", said.ToArray()), bare.Triangles, full.Triangles);
    }
    static float Beside(Vector3[] o, Vector2 p) { float best = 1e9f; for (int i = 0; i < o.Length; i++) { Vector3 a = o[i], b = o[(i + 1) % o.Length]; var s = new Vector2(b.x - a.x, b.z - a.z); float t = Mathf.Clamp01(((p.x - a.x) * s.x + (p.y - a.z) * s.y) / s.sqrMagnitude); best = Mathf.Min(best, new Vector2(a.x + s.x * t - p.x, a.z + s.y * t - p.y).magnitude); } return Within(o, p) ? -best : best; }
    static bool Within(Vector3[] o, Vector2 v) { bool odd = false; for (int i = 0, j = o.Length - 1; i < o.Length; j = i++) if ((o[i].z > v.y) != (o[j].z > v.y) && v.x < (o[j].x - o[i].x) * (v.y - o[i].z) / (o[j].z - o[i].z) + o[i].x) odd = !odd; return odd; }

    static ConfigNode Hull()
    {
        var c = new ConfigNode("craft"); ConfigNode p = c.AddNode("PART"); foreach (string v in new[] { "part|kerbachShipDesign.hull_4294", "partName|Part", "persistentId|7", "pos|0,20,5", "attPos|0,0,0", "attPos0|0,20,5", "rot|0.7071068,0,0,0.7071068", "attRot|0,0,0,1", "attRot0|0.7071068,0,0,0.7071068", "mir|1,1,1", "attm|0", "modCost|5", "modMass|9", "modSize|0,0,0", "attN|top,Null_0_0|0|-14_0|0|-1_0|0|-14_0|0|-1", "link|aircraft_55" }) p.AddValue(v.Split('|')[0], v.Substring(v.IndexOf('|') + 1)); p.AddNode("MODULE").AddValue("name", "KerbachShip"); p.AddNode("RESOURCE"); p.AddNode("EVENTS");
        c.AddNode("PART").AddValue("part", "aircraft_55"); return c;
    }

    static void Craft()
    {
        var plan = new DestroyerShipPlan(DestroyerDesign.Of("Fletcher").ToString()); ConfigNode c = Hull(); uint id = 100; Func<DeckGun, NewGun> make = g => new NewGun { gun = g, id = ++id, persistent = id + 1000, at = g.at + new Vector3(0, 0, plan.keel), turn = GunAssembly.Facing(g.way), coat = "1,1,1|1,1,1", picture = "x|12" };
        string no = GunAssembly.Change(c, 0, new List<uint>(), plan.DeckGuns.Select(make).ToList()); ConfigNode[] p = c.GetNodes("PART"); Ok(no == null && p.Length == 2 + plan.DeckGuns.Count, "craft: " + no + ", " + p.Length + " parts"); Ok(p[0].GetValues("link").Length == 1 + plan.DeckGuns.Count, "craft: the hull's links");
        foreach (ConfigNode g in p.Skip(2)) { Ok(g.GetValue("part").StartsWith("kerbachShipGun.ww2late_") && p[0].GetValues("link").Contains(g.GetValue("part")) && g.GetValues("link").Length == 0 && g.GetValues("attN").Length == 0 && g.GetNodes("MODULE").Length == 1 && g.GetNodes("RESOURCE").Length == 0 && g.GetValue("attm") == "1" && g.GetValue("srfN").StartsWith("srfAttach,kerbachShipDesign.hull_4294,Hull,"), "craft: a gun's text"); }
        // in the hangar she lies with her deck up: every gun stands over the hull's place by its height over the centre of mass, and its own up is the hangar's
        for (int i = 0; i < plan.DeckGuns.Count; i++)
        {
            float[] at = p[2 + i].GetValue("pos").Split(',').Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray(), r = p[2 + i].GetValue("rot").Split(',').Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray(); DeckGun g = plan.DeckGuns[i]; Vector3 up = new Quaternion(r[0], r[1], r[2], r[3]) * Vector3.up, ahead = new Quaternion(r[0], r[1], r[2], r[3]) * Vector3.forward;
            Ok(Mathf.Abs(at[1] - (20 - g.at.z - plan.keel)) < .01f && Mathf.Abs(at[2] - (5 + g.at.y)) < .01f && Mathf.Abs(at[0] - g.at.x) < .01f, S("craft: gun {0} at {1}", i, p[2 + i].GetValue("pos"))); Ok((up - Vector3.up).magnitude < .001f && (ahead - Vector3.forward * (g.way == 0 ? 1 : -1)).magnitude < .001f, S("craft: gun {0} up {1}, ahead {2}", i, up, ahead));
        }
        no = GunAssembly.Change(c, 0, new List<uint> { 102, 104 }, new List<NewGun> { make(plan.DeckGuns[1]) }); p = c.GetNodes("PART"); Ok(no == null && p.Length == 2 + plan.DeckGuns.Count - 1 && p[0].GetValues("link").Length == plan.DeckGuns.Count && p[0].GetValue("part").StartsWith("kerbachShipDesign") && !p.Any(x => x.GetValue("part").EndsWith("_102") || x.GetValue("part").EndsWith("_104")) && p[0].GetValues("link").Contains("aircraft_55"), "craft: guns exchanged, " + no + ", " + p.Length + " parts");
        int had = p.Length; Ok(GunAssembly.Change(c, 0, new List<uint> { 999 }, new List<NewGun>()) != null && c.GetNodes("PART").Length == had, "craft: an unknown gun taken off"); Console.WriteLine("ok     craft file: five guns put on, two taken off, one put back"); 
    }

    // the hull without its plain guns and the real ones on their places, for ../../shipdesign/tests/ship_preview.py. turned: degrees from rest, up to each gun's limit
    static string Json(ShipPlan plan, string name, float turned)
    {
        ShipModel hull = plan.Model(plan.DeckGuns.Select(g => g.place).ToList()); foreach (DeckGun g in plan.DeckGuns)
        {
            GunDesign d = GunDesign.Parse(g.design); d.Tidy(); ShipMountModel m = ShipMountBuilder.Build(d); Quaternion turn = GunAssembly.Facing(g.way + Mathf.Clamp(turned, -g.port, g.starboard));
            foreach (var part in new[] { P("steel", m.stand, false), P("house", m.house, false), P("steel", m.steel, false), P("dark", m.dark, false), P("steel", m.cradle, true), P("steel", m.guns, true), P("dark", m.bores, true) })
            {
                PartMesh to = hull.skins[part.Key], from = part.Value.Key; int at = to.vertices.Count; to.vertices.AddRange(from.vertices.Select(v => g.at + turn * (part.Value.Value ? v + m.pivot : v))); to.normals.AddRange(from.normals.Select(v => turn * v)); to.uv.AddRange(from.uv); to.triangles.AddRange(from.triangles.Select(i => i + at));
            }
        }
        Func<Vector3, string> c = v => S("[{0:0.###},{1:0.###},{2:0.###}]", v.x, v.y, v.z); return "{\"name\":\"" + name + "\",\"T\":" + S("{0:0.###}", hull.form.T) + ",\"caliber\":203,\"heavy\":127,\"skins\":{" + string.Join(",", hull.skins.Select(k => "\"" + k.Key + "\":{\"v\":[" + string.Join(",", k.Value.vertices.Select(c).ToArray()) + "],\"n\":[" + string.Join(",", k.Value.normals.Select(c).ToArray()) + "],\"uv\":[" + string.Join(",", k.Value.uv.Select(v => S("[{0:0.###},{1:0.###}]", v.x, v.y)).ToArray())
            + "],\"t\":[" + string.Join(",", Enumerable.Range(0, k.Value.triangles.Count / 3).Select(i => S("[{0},{1},{2}]", k.Value.triangles[3 * i], k.Value.triangles[3 * i + 1], k.Value.triangles[3 * i + 2])).ToArray()) + "]}").ToArray()) + "},\"guns\":[]}";
    }
    static KeyValuePair<string, KeyValuePair<PartMesh, bool>> P(string skin, PartMesh mesh, bool tilts) { return new KeyValuePair<string, KeyValuePair<PartMesh, bool>>(skin, new KeyValuePair<PartMesh, bool>(mesh, tilts)); }

    static int Main(string[] a)
    {
        if (a.Length > 2) { File.WriteAllText(a[1], "[" + string.Join(",", a.Skip(2).Select(w => { string[] q = w.Split('@'); return Json(ShipDesign.Ships.Any(s => s.title == q[0]) ? (ShipPlan)new CarrierPlan(ShipDesign.Of(q[0]).ToString()) : new DestroyerShipPlan(DestroyerDesign.Of(q[0]).ToString()), q[0], q.Length > 1 ? float.Parse(q[1], CultureInfo.InvariantCulture) : 0); }).ToArray()) + "]"); return 0; }
        shells = new Dictionary<string, float>(); string name = ""; foreach (string l in File.ReadAllLines(a[0] + "/Ammo/designed_ammo.cfg")) { string[] w = l.Split('='); if (w[0].Trim() == "name") name = w[1].Trim(); if (w[0].Trim() == "density") shells[name] = float.Parse(w[1], CultureInfo.InvariantCulture); }
        foreach (var s in DestroyerDesign.Ships) { int was = wrong; string said = Check(s.title, new DestroyerShipPlan(DestroyerDesign.Of(s.title).ToString())); Console.WriteLine((was == wrong ? "ok     " : "WRONG  ") + said); }
        foreach (var s in ShipDesign.Ships) { int was = wrong; string said = Check(s.title, new CarrierPlan(ShipDesign.Of(s.title).ToString()), true); Console.WriteLine((was == wrong ? "ok     " : "WRONG  ") + said); } Craft();
        if (a.Length > 1 && a[1] == "ready") return wrong == 0 ? 0 : 1;
        string[] keys = { "mc", "mk", "enc", "dp", "gf", "gm", "ga", "gmp", "rnd", "sty", "lwl", "bwl", "deck", "fcl" }; int n = 0; var r = new System.Random(3);
        for (int i = 0; i < 400; i++)
        {
            DestroyerDesign d = DestroyerDesign.Of(DestroyerDesign.Ships[i % 12].title); for (int k = 0; k < 3 + i % 5; k++) { string key = keys[r.Next(keys.Length)], was = d.Get(key); double v; if (key == "sty") was = DestroyerDesign.Styles[r.Next(DestroyerDesign.Styles.Length)].key; else if (key == "gmp") was = r.Next(2) == 0 ? "line" : "side"; else if (key == "deck") was = new[] { "flush", "fore", "long" }[r.Next(3)]; else if (key == "mc") was = (76 + 76 * r.NextDouble()).ToString("0.#", CultureInfo.InvariantCulture); else if (double.TryParse(was, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) was = (key == "mk" ? 1 + r.Next(2) : key == "enc" || key == "dp" ? r.Next(2) : key[0] == 'g' ? r.Next(4) : v * (.8 + .4 * r.NextDouble())).ToString("0.###", CultureInfo.InvariantCulture); d.Put(key, was); }
            d.Tidy(); if (d.Faults(d.Figures()).Count > 0) continue; n++; Check(d.ToString(), new DestroyerShipPlan(d.ToString()));
        }
        string[] own = { "hc", "h1", "h2", "h2p", "e1", "e2", "sty", "fun", "le", "lsz", "side", "bow", "bi", "ang" }; int c = 0; double least = 360;
        for (int i = 0; i < 300; i++)
        {
            ShipDesign d = ShipDesign.Of(ShipDesign.Ships[i % 11].title); for (int k = 0; k < 2 + i % 5; k++) { string key = own[r.Next(own.Length)]; d.Put(key, key == "sty" ? ShipDesign.Styles[r.Next(7)].key : key == "h2p" ? new[] { "edge", "isl" }[r.Next(2)] : key == "fun" ? new[] { "island", "side", "apart" }[r.Next(3)] : key == "side" ? new[] { "star", "port", "none" }[r.Next(3)] : key == "bow" ? new[] { "open", "closed" }[r.Next(2)] : key == "hc" ? new[] { "88", "100", "105", "114", "120", "127", "133" }[r.Next(7)] : key == "h1" || key == "h2" ? r.Next(15).ToString() : key == "lsz" ? (12 + r.Next(8)).ToString() : key == "ang" ? (r.Next(2) * 9).ToString() : r.Next(key == "le" ? 4 : key == "bi" ? 1 : 2).ToString()); }
            d.lf = i % 2; d.Tidy(); if (d.Faults(d.Figures()).Count > 0) continue; c++; var plan = new CarrierPlan(d.ToString()); Check(d.ToString(), plan, false); foreach (DeckGun g in plan.DeckGuns) least = Math.Min(least, g.port + g.starboard);
        }
        Console.WriteLine((wrong == 0 ? "ok     " : "WRONG  ") + c + " other carriers, the least a gun of theirs turns is " + least + " degrees, " + cramped + " guns have no room and stay shapes"); Console.WriteLine((wrong == 0 ? "ok     " : "WRONG  ") + n + " other ships, " + wrong + " faults in all"); return wrong == 0 ? 0 : 1;
    }
}
