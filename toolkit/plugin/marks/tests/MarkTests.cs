// MarkTests PANTHER'S_DESIGN [DIR]: lays marks on a tank, an aircraft's tail and a mirrored, stretched copy without KSP, and checks them. With DIR it writes meshes and marks for mark_preview.py.
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq; using KerbachEngineering.Design; using KerbachEngineering.Marks; using KerbachEngineering.Shapes; using UnityEngine;
static class MarkTests
{
    static int wrong; static void Say(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "WRONG ") + what); if (!ok) wrong++; }
    static Matrix4x4 Axes(Vector3 x, Vector3 y, Vector3 z, Vector3 at) { var m = new Matrix4x4(); m.SetColumn(0, x); m.SetColumn(1, y); m.SetColumn(2, z); m.SetColumn(3, new Vector4(at.x, at.y, at.z, 1)); return m; }
    static Matrix4x4 Back(Matrix4x4 m)
    {
        Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2), p = m.GetColumn(3), a = Vector3.Cross(y, z), b = Vector3.Cross(z, x), c = Vector3.Cross(x, y); float d = Vector3.Dot(x, a); a /= d; b /= d; c /= d; var r = new Matrix4x4(); r.SetRow(0, new Vector4(a.x, a.y, a.z, -Vector3.Dot(a, p))); r.SetRow(1, new Vector4(b.x, b.y, b.z, -Vector3.Dot(b, p))); r.SetRow(2, new Vector4(c.x, c.y, c.z, -Vector3.Dot(c, p))); r.m33 = 1; return r;
    }
    static readonly Matrix4x4 One = Axes(Vector3.right, Vector3.up, Vector3.forward, Vector3.zero);
    static void Write(string f, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t) { using (var w = new BinaryWriter(File.Create(f))) { w.Write(v.Count); w.Write(t.Count); foreach (var x in v) { w.Write(x.x); w.Write(x.y); w.Write(x.z); } foreach (var x in n) { w.Write(x.x); w.Write(x.y); w.Write(x.z); } foreach (var x in uv) { w.Write(x.x); w.Write(x.y); } foreach (int x in t) w.Write(x); } }

    class Body { public SkinMesh skin; public Matrix4x4 world = One, back = One; public Patch all = new Patch(); public List<double> ms = new List<double>(); public int triangles, most, laid; }
    static readonly System.Random dice = new System.Random(5); static float R { get { return (float)dice.NextDouble(); } }

    static bool Hit(Body b, Vector3 from, Vector3 way, Mark kind, float mm, bool ask = true)
    {
        way = way.normalized; var clock = Stopwatch.StartNew(); float off = 30; Vector3 at, n; if (!b.skin.Meet(b.world, b.back, from, way, ref off, out at, out n)) { if (ask) Say(false, "no skin at " + from); return false; }
        // as in the game: the shot's place is known to 0.4 m
        off = .4f; Vector3 near = at + way * .2f, seen; Vector3 n2; if (!b.skin.Meet(b.world, b.back, near, way, ref off, out seen, out n2)) { Say(false, "skin lost"); return false; }
        clock.Restart(); off = .4f; b.skin.Meet(b.world, b.back, near, way, ref off, out at, out n); float size = MarkStyle.Size(kind, mm); Vector3 top = way - n * Vector3.Dot(way, n); if (kind != Mark.Scrape || top.sqrMagnitude < 1e-4f) { top = Vector3.Cross(n, Mathf.Abs(n.y) > .9f ? Vector3.right : Vector3.up).normalized; float a = 6.28f * R; top = top * Mathf.Cos(a) + Vector3.Cross(n, top) * Mathf.Sin(a); }
        Rect uv = MarkStyle.Place(kind, dice.Next(4)); Patch p = b.skin.Cut(b.world, b.back, at, n, top.normalized, size, uv); b.ms.Add(clock.Elapsed.TotalMilliseconds); if (p == null) { Say(false, "no mark at " + at); return false; }
        b.laid++; b.triangles += p.t.Count / 3; b.most = Math.Max(b.most, p.t.Count / 3); int s = b.all.v.Count; float reach = 0; bool facing = true, inside = true;
        foreach (Vector3 v in p.v) { Vector3 w = b.world.MultiplyPoint3x4(v); reach = Mathf.Max(reach, (w - at).magnitude); b.all.v.Add(w); } b.all.n.AddRange(p.n.Select(x => b.world.MultiplyVector(x).normalized)); b.all.uv.AddRange(p.uv); foreach (int i in p.t) b.all.t.Add(s + i);
        foreach (Vector2 q in p.uv) if (q.x < uv.xMin - 1e-4f || q.x > uv.xMax + 1e-4f || q.y < uv.yMin - 1e-4f || q.y > uv.yMax + 1e-4f) inside = false;
        float turn = Vector3.Dot(Vector3.Cross(b.world.GetColumn(0), b.world.GetColumn(1)), b.world.GetColumn(2)) < 0 ? -1 : 1; for (int i = 0; i < p.t.Count; i += 3) { Vector3 q = b.all.v[s + p.t[i]], m = Vector3.Cross(b.all.v[s + p.t[i + 1]] - q, b.all.v[s + p.t[i + 2]] - q) * turn; if (m.magnitude > 1e-7f && Vector3.Dot(m, n) < 0) facing = false; }
        if (float.IsNaN(reach) || reach > size * .8f + .05f || !facing || !inside) Say(false, kind + " " + mm + ": reach " + reach + " of " + size + ", facing out " + facing + ", in its picture " + inside); return true;
    }
    static void Tell(string name, Body b) { b.ms.RemoveRange(0, Math.Min(5, b.ms.Count / 2)); b.ms.Sort(); Say(b.ms[b.ms.Count / 2] < 1.5, string.Format("{0}: skin of {1} triangles, {2} marks, {3:0.00} ms each, worst {4:0.00}; {5} triangles a mark, most {6}", name, b.skin.Triangles, b.laid, b.ms[b.ms.Count / 2], b.ms[b.ms.Count - 1], b.triangles / b.laid, b.most)); }

    static SectionSize Tail()
    {
        const string shape = "0,-1,0 0.2314,-0.9596,0.5 0.4335,-0.8574,0.5 0.5938,-0.7227,0.5 0.7138,-0.579,0.5 0.8014,-0.4395,0.5 0.8649,-0.3095,0.5 0.9178,-0.1685,0.5 0.9775,0.0781,0.5 0.9992,0.2976,0.5 0.998,0.5133,0.5 0.9867,0.6271,0.5 0.9514,0.7427,0.5 0.8738,0.848,0.5 0.7481,0.926,0.5 0.5926,0.9708,0.5 0.4323,0.991,0.5 0,1,0";
        float[] at = { 0, .1006f, .2189f, .3373f, .4556f, .5858f, .7041f, .858f, 1 }, wide = { .1f, .38f, .66f, .9f, 1.14f, 1.27f, 1.37f, 1.42f, 1.424f }, high = { .7f, .995f, 1.14f, 1.32f, 1.505f, 1.715f, 1.87f, 1.98f, 1.994f }; var size = new SectionSize { length = 8.45f, smooth = true, stations = new List<Station>() };
        for (int i = 0; i < at.Length; i++) size.stations.Add(new Station { at = at[i], width = wide[i], height = high[i], outline = Outline.Parse(shape) }); return size;
    }

    static int Main(string[] a)
    {
        string dir = a.Length > 1 ? a[1] : null;
        Say(MarkStyle.Kind(true, false, false, false, false) == Mark.Hole && MarkStyle.Kind(true, false, true, false, false) == Mark.Torn && MarkStyle.Kind(true, false, true, false, true) == Mark.PlateHole && MarkStyle.Kind(true, false, false, true, true) == Mark.Exit, "pierced: hole, torn, plate hole, exit");
        Say(MarkStyle.Kind(false, false, false, false, true) == Mark.Dent && MarkStyle.Kind(false, false, true, false, true) == Mark.Burst && MarkStyle.Kind(false, true, true, false, true) == Mark.Scrape, "not pierced: dent, burst, scrape");
        float[] guns = { 7.7f, 12.7f, 20, 37, 57, 76, 88, 120 }; Say(Enumerable.Range(0, 8).All(k => Enumerable.Range(1, 7).All(i => MarkStyle.Size((Mark)k, guns[i]) >= MarkStyle.Size((Mark)k, guns[i - 1])) && MarkStyle.Size((Mark)k, 120) > 2 * MarkStyle.Size((Mark)k, 12.7f)), "a bigger gun leaves a bigger mark");

        // Panther: hull in the part's axes (ahead +y, down +z), turret in its own (right, up, ahead)
        TankDesign d = TankDesign.Parse(a[0]); HullModel h = TankBuilder.Hull(d); TurretModelT t = TankBuilder.Turret(d); Func<PartMesh, SkinMesh> made = m => new SkinMesh(m.vertices.ToArray(), m.normals.ToArray(), m.triangles.ToArray());
        var hull = new Body { skin = made(h.skin) }; var top = new Body { skin = made(t.skin), world = Axes(Vector3.right, Vector3.back, Vector3.up, h.turret) }; top.back = Back(top.world);
        Vector3 ahead = new Vector3(0, -1, 0); float y = h.skin.vertices.Max(v => v.y) + 1, z = h.skin.vertices.Min(v => v.z), low = h.skin.vertices.Max(v => v.z); Func<float, float, Vector3> f = (x, down) => new Vector3(x, y, z + down * (low - z));
        Hit(hull, f(.75f, .16f), ahead, Mark.PlateHole, 88); Hit(hull, f(-.15f, .20f), ahead, Mark.Dent, 76); Hit(hull, f(-.95f, .24f), ahead, Mark.Burst, 75); Hit(hull, f(.05f, .42f) + new Vector3(-.5f, 0, .5f), new Vector3(.35f, -1, -.35f), Mark.Scrape, 76); Hit(hull, f(-.55f, .12f), ahead, Mark.Jet, 75); Hit(hull, f(1.15f, .30f), ahead, Mark.Dent, 37); Hit(hull, f(.55f, .40f), ahead, Mark.PlateHole, 57); Hit(hull, f(-.45f, .38f) + new Vector3(.75f, 0, .3f), new Vector3(-.5f, -1, -.2f), Mark.Scrape, 37);
        for (int i = 0; i < 9; i++) Hit(hull, f(-.5f + 1.1f * R, .10f + .3f * R), ahead, i % 3 == 0 ? Mark.Scrape : Mark.Dent, i % 2 == 0 ? 12.7f : 20);
        if (dir != null) { Write(Path.Combine(dir, "hull.bin"), h.skin.vertices, h.skin.normals, h.skin.uv, h.skin.triangles); Write(Path.Combine(dir, "hull_marks.bin"), hull.all.v, hull.all.n, hull.all.uv, hull.all.t); }
        for (int i = 0; i < 200; i++) Hit(hull, new Vector3(4, Mathf.Lerp(-y + 2, y - 2, R), Mathf.Lerp(z, low, .2f + .3f * R)), Vector3.left, (Mark)dice.Next(8), guns[dice.Next(8)], false); Tell("Panther hull", hull);
        Vector3 tower = top.world.MultiplyPoint3x4(new Vector3(0, .35f, 0)); Hit(top, tower + new Vector3(.62f, 4, .0f), ahead, Mark.Dent, 76); Hit(top, tower + new Vector3(-.60f, 4, -.05f), ahead, Mark.PlateHole, 88);
        if (dir != null) { Write(Path.Combine(dir, "turret.bin"), t.skin.vertices.Select(v => top.world.MultiplyPoint3x4(v)).ToList(), t.skin.normals.Select(v => top.world.MultiplyVector(v)).ToList(), t.skin.uv, t.skin.triangles); Write(Path.Combine(dir, "turret_marks.bin"), top.all.v, top.all.n, top.all.uv, top.all.t); }
        for (int i = 0; i < 60; i++) Hit(top, tower + new Vector3(4, -.8f + 1.6f * R, -.2f + .3f * R), Vector3.left, (Mark)dice.Next(8), guns[dice.Next(8)], false); Tell("Panther turret, turned axes", top);

        var skin = Tail().Build().skin; var tail = new Body { skin = new SkinMesh(skin.vertices.ToArray(), skin.normals.ToArray(), skin.triangles.ToArray()) }; Vector3 right = new Vector3(1, .12f, .08f); float end = skin.vertices.Max(v => v.y), low2 = skin.vertices.Min(v => v.y);
        Func<float, float, Vector3> g = (along, up) => new Vector3(-6, Mathf.Lerp(end, low2, along), up); for (int i = 0; i < 9; i++) Hit(tail, g(.10f + .22f * R, -.5f + .5f * R), right, Mark.Hole, 7.7f); for (int i = 0; i < 6; i++) Hit(tail, g(.30f + .16f * R, -.5f + .8f * R), right, Mark.Hole, 12.7f);
        Hit(tail, g(.40f, -.15f), right, Mark.Torn, 20); Hit(tail, g(.46f, .20f), right, Mark.Torn, 20); Hit(tail, g(.54f, -.05f), right, Mark.Torn, 37); Hit(tail, g(.22f, .30f), right, Mark.Exit, 20); Hit(tail, g(.33f, .42f), right, Mark.Exit, 12.7f); Hit(tail, g(.50f, .32f) + new Vector3(4, 7, 0), new Vector3(1, -2.6f, 0), Mark.Scrape, 20); Hit(tail, g(.64f, -.05f), right, Mark.Hole, 76);
        if (dir != null) { Write(Path.Combine(dir, "tail.bin"), skin.vertices, skin.normals, skin.uv, skin.triangles); Write(Path.Combine(dir, "tail_marks.bin"), tail.all.v, tail.all.n, tail.all.uv, tail.all.t); }
        for (int i = 0; i < 200; i++) Hit(tail, g(.05f + .85f * R, -.4f + .8f * R), right, (Mark)dice.Next(8), guns[dice.Next(8)], false); Tell("aircraft tail", tail);

        // a mirrored part, stretched differently along each axis, turned and moved
        var odd = new Body { skin = tail.skin, world = Axes(new Vector3(-1.2f, 0, 0), new Vector3(0, .8f * .8f, .8f * .6f), new Vector3(0, -.9f * .6f, .9f * .8f), new Vector3(30, -12, 7)) }; odd.back = Back(odd.world); Vector3 into = odd.world.MultiplyVector(right);
        for (int i = 0; i < 100; i++) Hit(odd, odd.world.MultiplyPoint3x4(g(.05f + .85f * R, -.4f + .8f * R)), into, (Mark)dice.Next(8), guns[dice.Next(8)], false); Tell("mirrored and stretched", odd);
        Patch flat = SkinMesh.Flat(odd.back, odd.world, new Vector3(30, -12, 7), Vector3.up, Vector3.right, 1, new Rect(0, 0, 1, 1)); Vector3 c0 = odd.world.MultiplyPoint3x4(flat.v[flat.t[0]]), c1 = odd.world.MultiplyPoint3x4(flat.v[flat.t[1]]), c2 = odd.world.MultiplyPoint3x4(flat.v[flat.t[2]]); Say(Vector3.Dot(Vector3.Cross(c1 - c0, c2 - c0), Vector3.up) < 0, "flat mark on a mirrored part faces out");
        Say(MarkStyle.Hidden(Mark.Dent, .4f, Mark.Dent, .3f, .05f) && !MarkStyle.Hidden(Mark.Dent, .4f, Mark.PlateHole, .3f, .05f) && !MarkStyle.Hidden(Mark.Dent, .1f, Mark.Dent, .4f, 0), "a mark on top of the same one is left out");
        // marks that touch lie on different layers, newer ones higher; a pile never grows past the top
        var spots = new List<Vector3>(); var wide = new List<float>(); int gone = 0; for (int i = 0; i < 300; i++) { spots.Add(new Vector3(R, R, 0)); wide.Add(.1f + .5f * R); for (int k; (k = MarkStyle.Spare(spots.ToArray(), wide.ToArray())) >= 0;) { spots.RemoveAt(k); wide.RemoveAt(k); gone++; } if (spots.Count > 60) { spots.RemoveAt(0); wide.RemoveAt(0); } }
        int[] layer = MarkStyle.Layers(spots.ToArray(), wide.ToArray()); bool apart = true; for (int i = 0; i < layer.Length; i++) for (int k = 0; k < i; k++) if ((spots[i] - spots[k]).magnitude < .7f * (wide[i] + wide[k]) && layer[i] <= layer[k]) apart = false;
        Say(apart && layer.Max() <= MarkStyle.Top && gone > 0, "300 marks on one square metre: " + spots.Count + " stay, in " + (layer.Max() + 1) + " layers, none cuts another"); int[] far = MarkStyle.Layers(new[] { Vector3.zero, Vector3.right }, new[] { .3f, .3f }); Say(far[1] == 0, "marks apart stay on the skin");
        Body two = new Body { skin = tail.skin, world = odd.world, back = odd.back }; Hit(two, odd.world.MultiplyPoint3x4(g(.4f, 0)), into, Mark.Torn, 37); float off2 = 30; Vector3 p0, n0; two.skin.Meet(two.world, two.back, odd.world.MultiplyPoint3x4(g(.4f, 0)), into.normalized, ref off2, out p0, out n0); Patch cut = two.skin.Cut(two.world, two.back, p0, n0, Vector3.Cross(n0, Vector3.up).normalized, .4f, new Rect(0, 0, 1, 1)); Say(cut.up.Count == cut.v.Count && cut.up.All(x => Mathf.Abs(two.world.MultiplyVector(x).magnitude - 1) < .01f), "a layer is as thick on a stretched part");
        Console.WriteLine(wrong == 0 ? "all right" : wrong + " wrong"); return wrong == 0 ? 0 : 1;
    }
}
