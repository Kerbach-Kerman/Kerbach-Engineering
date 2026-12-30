// Scratch trial, not mod code: lays damage pictures onto the visible skin by cutting out the triangles under each hit.
using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Diagnostics; using UnityEngine; using KerbachEngineering.Shapes;
class Trial
{
    struct P { public Vector3 v, n; public float a, b, c; }
    public class Out { public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(); public List<int> t = new List<int>(); }
    static P Mid(P x, P y, float f) { return new P { v = x.v + (y.v - x.v) * f, n = x.n + (y.n - x.n) * f, a = x.a + (y.a - x.a) * f, b = x.b + (y.b - x.b) * f, c = x.c + (y.c - x.c) * f }; }
    static List<P> Cut(List<P> p, Func<P, float> f)
    {
        var r = new List<P>(); for (int i = 0; i < p.Count; i++) { P x = p[i], y = p[(i + 1) % p.Count]; float d = f(x), e = f(y); if (d >= 0) r.Add(x); if (d >= 0 != e >= 0) r.Add(Mid(x, y, d / (d - e))); } return r;
    }
    // nearest front face along the shot; the game's collider is only roughly the skin
    static bool Meet(Vector3[] v, int[] t, Vector3 o, Vector3 d, out Vector3 at, out Vector3 n)
    {
        float best = 1e9f; at = n = Vector3.zero;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], e = v[t[i + 1]] - a, f = v[t[i + 2]] - a, m = Vector3.Cross(e, f); float k = Vector3.Dot(m, d); if (k >= 0) continue;
            float s = Vector3.Dot(a - o, m) / k; if (s < 0 || s >= best) continue; Vector3 q = o + d * s - a, c = Vector3.Cross(d, f); float z = Vector3.Dot(e, c); if (Mathf.Abs(z) < 1e-12f) continue;
            float u = Vector3.Dot(o - a, c) / z; if (u < 0 || u > 1) continue; float w = Vector3.Dot(d, Vector3.Cross(o - a, e)) / z; if (w < 0 || u + w > 1) continue; best = s; at = o + d * s; n = m.normalized;
        }
        return best < 1e8f;
    }
    static int Lay(Vector3[] v, Vector3[] nor, int[] t, Vector3 at, Vector3 n, Vector3 up, float size, int cell, Out o, float lift)
    {
        Vector3 r = Vector3.Cross(up, n).normalized, u = Vector3.Cross(n, r); float h = size / 2, deep = Mathf.Max(.03f, size * .35f); int before = o.t.Count; float reach = h * 1.5f + deep;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
            if (Mathf.Min(a.y, b.y, c.y) > at.y + reach || Mathf.Max(a.y, b.y, c.y) < at.y - reach) continue;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a).normalized, n) < .25f) continue;
            var p = new List<P>(6); foreach (int k in new[] { t[i], t[i + 1], t[i + 2] }) { Vector3 q = v[k] - at; p.Add(new P { v = v[k], n = nor[k], a = Vector3.Dot(q, r), b = Vector3.Dot(q, u), c = Vector3.Dot(q, n) }); }
            p = Cut(p, x => x.a + h); if (p.Count > 2) p = Cut(p, x => h - x.a); if (p.Count > 2) p = Cut(p, x => x.b + h); if (p.Count > 2) p = Cut(p, x => h - x.b); if (p.Count > 2) p = Cut(p, x => x.c + deep); if (p.Count > 2) p = Cut(p, x => deep - x.c);
            if (p.Count < 3) continue; int s = o.v.Count;
            foreach (P x in p) { o.v.Add(x.v + x.n.normalized * (.002f + lift)); o.n.Add(x.n.normalized); o.uv.Add(new Vector2((cell % 4 + (x.a / size + .5f)) / 4, (cell / 4 + (x.b / size + .5f)) / 4)); }
            for (int k = 2; k < p.Count; k++) { o.t.Add(s); o.t.Add(s + k - 1); o.t.Add(s + k); }
        }
        return (o.t.Count - before) / 3;
    }
    static void Write(string f, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
    {
        using (var w = new BinaryWriter(File.Create(f))) { w.Write(v.Count); w.Write(t.Count); foreach (var x in v) { w.Write(x.x); w.Write(x.y); w.Write(x.z); } foreach (var x in n) { w.Write(x.x); w.Write(x.y); w.Write(x.z); } foreach (var x in uv) { w.Write(x.x); w.Write(x.y); } foreach (int x in t) w.Write(x); }
    }
    static SectionSize Tail()
    {
        const string shape = "0,-1,0 0.2314,-0.9596,0.5 0.4335,-0.8574,0.5 0.5938,-0.7227,0.5 0.7138,-0.579,0.5 0.8014,-0.4395,0.5 0.8649,-0.3095,0.5 0.9178,-0.1685,0.5 0.9775,0.0781,0.5 0.9992,0.2976,0.5 0.998,0.5133,0.5 0.9867,0.6271,0.5 0.9514,0.7427,0.5 0.8738,0.848,0.5 0.7481,0.926,0.5 0.5926,0.9708,0.5 0.4323,0.991,0.5 0,1,0";
        float[] at = { 0, .1006f, .2189f, .3373f, .4556f, .5858f, .7041f, .858f, 1 }, wide = { .1f, .38f, .66f, .9f, 1.14f, 1.27f, 1.37f, 1.42f, 1.424f }, high = { .7f, .995f, 1.14f, 1.32f, 1.505f, 1.715f, 1.87f, 1.98f, 1.994f };
        var size = new SectionSize { length = 8.45f, smooth = true, stations = new List<Station>() };
        for (int i = 0; i < at.Length; i++) size.stations.Add(new Station { at = at[i], width = wide[i], height = high[i], outline = Outline.Parse(shape) });
        return size;
    }
    static void Main(string[] args)
    {
        string dir = args[0]; var wing = new WingShape { span = 6 };
        wing.stations.Add(new WingStation { at = 0, chord = 2.4f, foil = Airfoil.Naca("2412"), thickness = .12f }); wing.stations.Add(new WingStation { at = 1, chord = 1.3f, foil = Airfoil.Naca("2412"), thickness = .12f });
        foreach (var item in new[] { new { name = "tail", mesh = Tail().Build().skin }, new { name = "wing", mesh = wing.Ready().Build().skin } })
        {
            var m = item.mesh; Vector3[] v = m.vertices.ToArray(), n = m.normals.ToArray(); int[] t = m.triangles.ToArray(); Write(Path.Combine(dir, item.name + ".bin"), m.vertices, m.normals, m.uv, m.triangles);
            Vector3 lo = v[0], hi = v[0]; foreach (var p in v) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            var rnd = new System.Random(7); Func<float> R = () => (float)rnd.NextDouble(); var o = new Out(); var clock = new Stopwatch(); var each = new List<double>(); var tris = new List<int>(); var log = new StringWriter();
            for (int i = 0; i < 260; i++)
            {
                bool shown = i < 34; if (i == 34) { Write(Path.Combine(dir, item.name + "_hits.bin"), o.v, o.n, o.uv, o.t); }
                Vector3 d, from; int kind = i % 8 == 7 ? 2 : i % 3 == 2 ? 1 : 0;       // .50, 20 mm explosive, 37 mm
                if (item.name == "tail") { float y = Mathf.Lerp(lo.y + 1.6f, hi.y - .3f, R()); from = new Vector3(-6, y, Mathf.Lerp(-.62f, .45f, R())); d = new Vector3(1, .15f, .12f).normalized; from -= d * 0; }
                else { from = new Vector3(Mathf.Lerp(lo.x + .2f, hi.x - .2f, R()), Mathf.Lerp(lo.y + .1f, hi.y - .1f, R()), -6); d = new Vector3(.1f, .1f, 1).normalized; }
                clock.Restart(); Vector3 at, nor; if (!Meet(v, t, from, d, out at, out nor)) continue;
                float size = kind == 0 ? .09f : kind == 1 ? .34f : .7f; float a = R() * 6.283f; Vector3 up = Mathf.Abs(nor.y) > .9f ? new Vector3(1, 0, 0) : new Vector3(0, 1, 0); up = up * Mathf.Cos(a) + Vector3.Cross(nor, up) * Mathf.Sin(a);
                int c = Lay(v, n, t, at, nor, up, size, kind * 4 + rnd.Next(4), o, i % 34 * .0002f); clock.Stop(); each.Add(clock.Elapsed.TotalMilliseconds); tris.Add(c);
                if (shown) log.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6}", at.x, at.y, at.z, nor.x, nor.y, nor.z, kind));
            }
            File.WriteAllText(Path.Combine(dir, item.name + "_hits.txt"), log.ToString()); each.RemoveRange(0, 10); each.Sort();
            Console.WriteLine("{0}: skin {1} triangles, {2} hits; ms a hit: middle {3:0.000}, worst {4:0.000}; triangles a hit: {5:0} on average, {6} at most; all hits {7} triangles, {8:0} KB", item.name, t.Length / 3, tris.Count, each[each.Count / 2], each[each.Count - 1], tris.Average(), tris.Max(), o.t.Count / 3, o.v.Count * 32 / 1024.0 + o.t.Count * 4 / 1024.0);
        }
    }
}
