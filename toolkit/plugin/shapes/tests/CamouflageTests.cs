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
