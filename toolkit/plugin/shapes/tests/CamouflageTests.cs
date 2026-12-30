// Checks Camouflage.cs outside KSP. With a folder name it also writes three joined fuselage parts and a wing there, for camouflage_preview.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class CamouflageTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FAILED: " + what); } }

    static float Area(MeshData m)
    {
        float sum = 0;
        for (int i = 0; i < m.triangles.Count; i += 3) sum += Vector3.Cross(m.vertices[m.triangles[i + 1]] - m.vertices[m.triangles[i]], m.vertices[m.triangles[i + 2]] - m.vertices[m.triangles[i]]).magnitude / 2;
        return sum;
    }

    // edges with a skin on one side only: cutting must not add any along the pictures' edges
    static float Open(MeshData m)
    {
        var edges = new Dictionary<string, int>(); var longs = new Dictionary<string, float>();
        Func<Vector3, string> key = v => Math.Round(v.x, 4) + "," + Math.Round(v.y, 4) + "," + Math.Round(v.z, 4);
        for (int i = 0; i < m.triangles.Count; i += 3)
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = m.vertices[m.triangles[i + k]], b = m.vertices[m.triangles[i + (k + 1) % 3]]; string p = key(a), q = key(b);
                if (p == q) continue;
                bool forward = string.CompareOrdinal(p, q) < 0; string e = forward ? p + "|" + q : q + "|" + p; int n;
                edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1); longs[e] = (a - b).magnitude;
            }
        return edges.Where(e => e.Value != 0).Sum(e => longs[e.Key]);
    }

    static SectionSize Tube(float length, float rear, float front) 
    {
        Func<float, float, Station> end = (at, wide) => new Station { at = at, width = wide, height = wide * 1.15f, outline = Outline.Box(1) };
        return new SectionSize { length = length, stations = new List<Station> { end(0, rear), end(1, front) } };
    }

    class Piece { public MeshData mesh; public Dictionary<Tile, List<int>> tiles = new Dictionary<Tile, List<int>>(); public Dictionary<Tile, byte[]> masks = new Dictionary<Tile, byte[]>(); public Matrix4x4 at; public float scale; }

    static double spent; static int painted;
    static Piece Make(MeshData skin, float scale, bool flat, Vector3 place, int kind)
    {
        var p = new Piece { scale = scale, at = Matrix4x4.identity };
        p.at.m03 = place.x; p.at.m13 = place.y; p.at.m23 = place.z;
        p.mesh = Camouflage.Cut(skin, scale, flat, p.tiles);
        Check(Mathf.Abs(Area(p.mesh) / Area(skin) - 1) < 1e-3f, "area " + Area(p.mesh) + " instead of " + Area(skin));
        // a wing's blunt rear edge has other texture coordinates than the skin it meets, so the two are cut at other places on the same straight line
        Check(Open(p.mesh) < Open(skin) + (flat ? .2f : .01f), "open edges " + Open(p.mesh) + " instead of " + Open(skin));
        foreach (var t in p.tiles)
            foreach (int i in t.Value)
            {
                Vector2 uv = p.mesh.uv[i] * scale - new Vector2(t.Key.u, t.Key.v);
                if (uv.x < -.001f || uv.y < -.001f || uv.x > 1.001f || uv.y > 1.001f) { Check(false, "a corner outside its tile: " + uv); break; }
            }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (var t in p.tiles)
        {
            var places = new Camouflage.Places(); places.Add(p.mesh, t.Value, t.Key, scale, p.at);
            byte[] mask = Camouflage.Mask(kind, t.Key, places, null);
            if (mask != null) { p.masks[t.Key] = mask; painted++; }
        }
        spent += watch.Elapsed.TotalMilliseconds;
        return p;
    }

    // the finished picture, looked up as the game does it, must show each point's paint: the masks above say which. Tells brown from green by red against green
    static double pictureTime; static int pictures;
    static CamouflagePicture Picture(string name, MeshData skin, float scale, bool flat, Vector3 place, string folder)
    {
        Piece p = Make(skin, scale, flat, place, Camouflage.Disruptive);
        var paints = new Paints { main = new Vector4(126, 106, 80, 40.8f) / 255, second = new Vector4(76, 84, 66, 40.8f) / 255, detail = new Vector4(112, 114, 114, 40.8f) / 255, lines = Vector3.one * 1.14f };
        var watch = System.Diagnostics.Stopwatch.StartNew();
        CamouflagePicture made = CamouflagePicture.Make(Camouflage.Disruptive, new[] { skin }, flat, scale, p.at, paints, worn, null);
        pictureTime += watch.Elapsed.TotalMilliseconds; pictures++;
        int w = made.width, h = made.height; byte[] seen = Unpack(made.data, w, h);
        MeshData shown = made.shift == null ? skin : CamouflagePicture.Unwrap(skin, made.shift);
        Check(Mathf.Abs(Area(shown) / Area(skin) - 1) < 1e-4f && shown.triangles.Count == skin.triangles.Count, name + ": the skin lost something");
        int wrong = 0, all = 0, brown = 0, outside = 0, lines = 0, off = 0;
        for (int i = 0; i + 2 < skin.triangles.Count; i += 3)
            for (int k = 0; k < 7; k++)
            {
                float a = .1f + .13f * k, b = (1 - a) * .37f, c = 1 - a - b; Func<MeshData, Vector2> middle = m => m.uv[m.triangles[i]] * a + m.uv[m.triangles[i + 1]] * b + m.uv[m.triangles[i + 2]] * c;
                Vector2 to = middle(shown) * made.scale - made.from; to = new Vector2(to.x / made.size.x, to.y / made.size.y);
                if (to.x < 0 || to.y < 0 || to.x > 1 || to.y > 1) { outside++; continue; }
                int o = (Mathf.Min(h - 1, (int)(to.y * h)) * w + Mathf.Min(w - 1, (int)(to.x * w))) * 4;
                Vector2 uv = middle(skin) * scale; Vector3 n = skin.normals[skin.triangles[i]] + skin.normals[skin.triangles[i + 1]] + skin.normals[skin.triangles[i + 2]];
                var tile = new Tile { u = Mathf.FloorToInt(uv.x), v = Mathf.FloorToInt(uv.y), face = !flat ? 0 : Mathf.Abs(n.x) > 2.4f ? 2 : n.z > 0 ? 1 : 0 }; byte[] mask;
                if (!p.masks.TryGetValue(tile, out mask)) continue;
                int green = Green(mask, Mathf.Clamp((int)((uv.x - tile.u) * Camouflage.Size), 0, 511), Mathf.Clamp((int)((uv.y - tile.v) * Camouflage.Size), 0, 511));
                if (green > 30 && green < 225) continue;                    // on an edge
                bool isBrown = seen[o] > seen[o + 1]; all++;
                // the panels' lines must lie where the relief has them
                if (made.shift == null || made.shift[tile.face] == 0)
                {
                    float light = worn.Level(0)[(Mathf.Clamp((int)((uv.y - tile.v) * 1024), 0, 1023) * 1024 + Mathf.Clamp((int)((uv.x - tile.u) * 1024), 0, 1023)) * 4] / 255f, norm = isBrown ? .878f : .897f;
                    lines++; if (Mathf.Abs(seen[o + 1] - (isBrown ? 106 : 84) * (1 + (light - norm) * 1.14f)) > 7) off++;
                }
                if (isBrown) brown++; if (isBrown != green < 128) wrong++;
            }
        Check(outside == 0, name + ": " + outside + " points outside the picture");
        // a wing's far side lies elsewhere on the picture, where the ragged edges of the patches fall a little differently
        Check(all > 100 && wrong < all * (flat ? .05f : .01f), name + ": " + wrong + " of " + all + " points in the wrong paint");
        Check(lines > 50 && off < lines * .1f, name + ": the panels' lines are not in their place at " + off + " of " + lines);
        Check(brown > all * .15f && brown < all * .85f, name + ": all one color, " + brown + " of " + all + " brown");
        Console.WriteLine(name + ": " + w + " x " + h + ", " + brown * 100 / Math.Max(1, all) + " % brown");
        if (folder != null) { File.WriteAllBytes(Path.Combine(folder, name + "_" + w + ".rgba"), seen); File.WriteAllBytes(Path.Combine(folder, name + ".dxt5"), made.data); }
        return made;
    }

    static byte[] Unpack(byte[] dxt5, int w, int h)                         // WornSkin.Unpack takes squares only: cut into them
    {
        int side = Math.Min(w, h), n = Math.Max(w, h) / side; var to = new byte[w * h * 4];
        for (int s = 0; s < n; s++)
        {
            var square = new byte[side * side]; int left = w > h ? s * side : 0, low = w > h ? 0 : s * side;
            for (int y = 0; y < side; y += 4) Buffer.BlockCopy(dxt5, (low + y) * w + left * 4, square, y * side, side * 4);
            byte[] got = WornSkin.Unpack(square, side);
            for (int y = 0; y < side; y++) Buffer.BlockCopy(got, y * side * 4, to, ((low + y) * w + left) * 4, side * 4);
        }
        return to;
    }

    // stands in for the worn skin: light, with a darker line every half metre
    static readonly WornSkin worn = new WornSkin(Lines(), 1024);
    static byte[] Lines()
    {
        string[] args = Environment.GetCommandLineArgs(); string real = args.Length > 1 ? Path.Combine(args[1], "worn.rgba") : "";      // the real one, 1024 pixels square, for a look at the result
        if (File.Exists(real)) return File.ReadAllBytes(real);
        var p = new byte[1024 * 1024 * 4];
        for (int i = 0; i < 1024 * 1024; i++) { byte v = (byte)(i % 128 < 2 || i / 1024 % 128 < 2 ? 150 : 226); p[i * 4] = p[i * 4 + 1] = p[i * 4 + 2] = v; p[i * 4 + 3] = 40; }
        return p;
    }

    // the tail in the User's bug report of 2026-12-29: 8.45 m, a smooth curve through nine outlines
    static SectionSize Tail()
    {
        const string shape = "0,-1,0 0.2314,-0.9596,0.5 0.4335,-0.8574,0.5 0.5938,-0.7227,0.5 0.7138,-0.579,0.5 0.8014,-0.4395,0.5 0.8649,-0.3095,0.5 0.9178,-0.1685,0.5 0.9775,0.0781,0.5 0.9992,0.2976,0.5 0.998,0.5133,0.5 0.9867,0.6271,0.5 0.9514,0.7427,0.5 0.8738,0.848,0.5 0.7481,0.926,0.5 0.5926,0.9708,0.5 0.4323,0.991,0.5 0,1,0";
        float[] at = { 0, .1006f, .2189f, .3373f, .4556f, .5858f, .7041f, .858f, 1 }, wide = { .1f, .38f, .66f, .9f, 1.14f, 1.27f, 1.37f, 1.42f, 1.424f }, high = { .7f, .995f, 1.14f, 1.32f, 1.505f, 1.715f, 1.87f, 1.98f, 1.994f };
        var size = new SectionSize { length = 8.45f, smooth = true, stations = new List<Station>() };
        for (int i = 0; i < at.Length; i++) size.stations.Add(new Station { at = at[i], width = wide[i], height = high[i], outline = Outline.Parse(shape) });
        return size;
    }

    static int Green(byte[] mask, int x, int y) { return mask[(y * Camouflage.Size + x) * 3 + 1]; }

    static int Main(string[] args)
    {
        // three joined fuselage parts, as on the picture of 2026-12-29: one tapers to the tail
        var pieces = new List<Piece>(); float[] lengths = { 5, 6, 7 }, wide = { 2, 2.2f, 2.2f, .7f }; float y = 0; int S = Camouflage.Size;
        for (int i = 0; i < 3; i++)
        {
            Body body = Tube(lengths[i], wide[i + 1], wide[i]).Build();
            y -= lengths[i] / 2;
            pieces.Add(Make(body.skin, ShapeBuilder.PictureScale(body.across, .25f), false, new Vector3(0, y, 0), Camouflage.Disruptive));
            y -= lengths[i] / 2;
        }

        // the patches run on from one tile to the next, along and round
        foreach (Piece p in pieces)
            foreach (var t in p.masks)
            {
                int round = 1 + p.masks.Keys.Max(k => k.u); byte[] next;
                double off = 0; int n = 0;
                if (p.masks.TryGetValue(new Tile { u = (t.Key.u + 1) % round, v = t.Key.v }, out next)) for (int k = 0; k < S; k++) { off += Math.Abs(Green(t.Value, S - 1, k) - Green(next, 0, k)); n++; }
                if (n > 0) Check(off / n < 9, "patches break off round the part: " + off / n);
                off = 0; n = 0;
                if (p.masks.TryGetValue(new Tile { u = t.Key.u, v = t.Key.v + 1 }, out next)) for (int k = 0; k < S; k++) { off += Math.Abs(Green(t.Value, k, S - 1) - Green(next, k, 0)); n++; }
                if (n > 0) Check(off / n < 9, "patches break off along the part: " + off / n);
            }

        // and from one part to the next: the front of the second against the rear of the first
        for (int i = 0; i + 1 < pieces.Count; i++)
        {
            Piece a = pieces[i], b = pieces[i + 1]; double off = 0; int n = 0;
            float top = b.mesh.uv.Max(u => u.y) * b.scale; int v = Mathf.CeilToInt(top - .001f) - 1, row = Mathf.Clamp((int)((top - v) * S) - 1, 0, S - 1);
            float roundA = a.mesh.uv.Max(u => u.x) * a.scale, roundB = b.mesh.uv.Max(u => u.x) * b.scale;
            for (int k = 0; k < 400; k++)
            {
                float ua = k / 400f * roundA, ub = k / 400f * roundB;
                off += Math.Abs(Green(a.masks[new Tile { u = (int)ua, v = 0 }], (int)(ua % 1 * S), 0) - Green(b.masks[new Tile { u = (int)ub, v = v }], (int)(ub % 1 * S), row)); n++;
            }
            Check(off / n < 20, "patches break off at a joint: " + off / n);
        }

        // no repeat: a long straight body compared with itself moved along. Two random patterns agree about as often as not
        Piece tall = Make(Tube(24, 1.2f, 1.2f).Build().skin, .25f, false, Vector3.zero, Camouflage.Disruptive);
        var line = new List<int[]>();
        for (int v = 0; v < 6; v++) for (int r = 0; r < S; r += 16) { var l = new int[32]; for (int k = 0; k < 32; k++) l[k] = Green(tall.masks[new Tile { v = v }], k * 16, r) > 127 ? 1 : -1; line.Add(l); }
        float worst = 0, share = (float)line.Average(l => l.Average());
        for (int move = 48; move < line.Count / 2 + 16; move++)
        {
            double sum = 0; int n = 0;
            for (int i = 0; i + move < line.Count; i++) for (int k = 0; k < 32; k++) { sum += (line[i][k] - share) * (line[i + move][k] - share); n++; }
            worst = Mathf.Max(worst, (float)(sum / n) / (1 - share * share));
        }
        Check(worst < .5f, "the patches repeat: " + worst);
        Check(Mathf.Abs(share) < .35f, "one color covers too much: " + share);
        double disruptive = spent / painted; spent = 0; painted = 0;

        // wing: both sides, and an empty picture edge
        var wing = new WingShape { span = 6 };
        wing.stations.Add(new WingStation { at = 0, chord = 2.4f, foil = Airfoil.Naca("2412"), thickness = .12f }); wing.stations.Add(new WingStation { at = 1, chord = 1.3f, foil = Airfoil.Naca("2412"), thickness = .12f });
        Piece sides = Make(wing.Ready().Build().skin, .25f, true, new Vector3(1, -5, 0), Camouflage.Disruptive);
        Check(sides.masks.Keys.Any(k => k.face == 0) && sides.masks.Keys.Any(k => k.face == 1), "the wing's two sides are not apart");
        var spotted = new List<Piece>(); y = 0;
        for (int i = 0; i < 3; i++)
        {
            Body body = Tube(lengths[i], wide[i + 1], wide[i]).Build(); y -= lengths[i] / 2;
            spotted.Add(Make(body.skin, ShapeBuilder.PictureScale(body.across, .25f), false, new Vector3(0, y, 0), Camouflage.Mottle)); y -= lengths[i] / 2;
        }

        string folder = args.Length > 0 ? args[0] : null;
        Body tail = Tail().Build();
        Picture("tail", tail.skin, ShapeBuilder.PictureScale(tail.across, .25f), false, new Vector3(0, -5.63f, -.35f), folder);
        Picture("wing", wing.Ready().Build().skin, .25f, true, new Vector3(1, -5, 0), folder);
        Picture("small", Tube(.8f, .5f, .6f).Build().skin, ShapeBuilder.PictureScale(2, .25f), false, new Vector3(0, 2, 0), null);
        Picture("long", Tube(24, 3, 3).Build().skin, .25f, false, Vector3.zero, null);
        if (args.Length > 0) Console.WriteLine("ms a picture, in the background: " + (pictureTime / pictures).ToString("0"));

        if (args.Length > 0) { Write(args[0], "disruptive", pieces.Concat(new[] { sides })); Write(args[0], "mottle", spotted); }
        Console.WriteLine(failed == 0 ? "Camouflage: all passed, likeness to itself at most " + worst.ToString("0.00") : "Camouflage: " + failed + " FAILED");
        if (args.Length > 0) Console.WriteLine("ms a mask: " + disruptive.ToString("0") + " and " + (spent / painted).ToString("0") + "; masks: " + string.Join(" ", pieces.Concat(new[] { sides }).Select(p => p.masks.Count.ToString()).ToArray()));
        return failed == 0 ? 0 : 1;
    }

    static void Write(string folder, string name, IEnumerable<Piece> pieces)
    {
        using (var w = new BinaryWriter(File.Create(Path.Combine(folder, name + ".bin"))))
            foreach (Piece p in pieces)
                foreach (var t in p.tiles)
                {
                    byte[] mask; if (!p.masks.TryGetValue(t.Key, out mask)) mask = new byte[S3];
                    w.Write(t.Value.Count); w.Write(mask);
                    foreach (int i in t.Value)
                    {
                        Vector3 v = p.at.MultiplyPoint3x4(p.mesh.vertices[i]), n = p.mesh.normals[i]; Vector2 uv = p.mesh.uv[i] * p.scale - new Vector2(t.Key.u, t.Key.v);
                        foreach (float f in new[] { v.x, v.y, v.z, n.x, n.y, n.z, uv.x, uv.y }) w.Write(f);
                    }
                }
    }
    const int S3 = Camouflage.Size * Camouflage.Size * 3;
}
