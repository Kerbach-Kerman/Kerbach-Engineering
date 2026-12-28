// Checks BayBuilder outside KSP. With a file name it also writes the two new parts (cargo_bay.json, bomb_bay.json) for shape_part.py into that folder.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class BayTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 20) Console.WriteLine("FAILED: " + what); } }

    static string Key(Vector3 v) { return (v.x + 0f).ToString("R") + "," + (v.y + 0f).ToString("R") + "," + (v.z + 0f).ToString("R"); }

    static int Gaps(params MeshData[] meshes)
    {
        var edges = new Dictionary<string, int>();
        foreach (MeshData m in meshes)
            for (int i = 0; i < m.triangles.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    string p = Key(m.vertices[m.triangles[i + k]]), q = Key(m.vertices[m.triangles[i + (k + 1) % 3]]);
                    if (p == q) continue;
                    bool forward = string.CompareOrdinal(p, q) < 0;
                    string e = forward ? p + "|" + q : q + "|" + p;
                    int n; edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
                }
        return edges.Values.Count(n => n != 0);
    }

    static float Volume(MeshData m)
    {
        float v = 0;
        for (int i = 0; i < m.triangles.Count; i += 3) v += Vector3.Dot(m.vertices[m.triangles[i]], Vector3.Cross(m.vertices[m.triangles[i + 1]], m.vertices[m.triangles[i + 2]])) / 6;
        return v;
    }

    // is a point inside the convex shape round a mesh's corners?
    static bool Holds(MeshData mesh, Vector3 p)
    {
        for (int i = 0; i < 300; i++)
        {
            float level = 1 - (i + .5f) / 150, wide = Mathf.Sqrt(Mathf.Max(0, 1 - level * level)), a = i * 2.39996f;
            var way = new Vector3(wide * Mathf.Cos(a), level, wide * Mathf.Sin(a));
            float here = Vector3.Dot(way, p); bool parted = true;
            foreach (Vector3 q in mesh.vertices) if (Vector3.Dot(way, q) >= here) { parted = false; break; }
            if (parted) return false;
        }
        return true;
    }

    static void Sound(SectionSize s, string name)
    {
        Body body = s.Build();
        Check(Gaps(body.skin, body.ends) == 0, name + ": " + Gaps(body.skin, body.ends) + " gaps in the skin");
        foreach (MeshData m in new[] { body.skin, body.ends }.Concat(body.doors.Select(d => d.mesh)))
            Check(m.vertices.All(v => !float.IsNaN(v.x + v.y + v.z)) && m.normals.All(v => Mathf.Abs(v.magnitude - 1) < 1e-3f), name + ": a broken point or normal");
        Check(body.hulls.Count > 0 && body.hulls.Count < 200, name + ": " + body.hulls.Count + " collision shapes");
        Check(body.hulls.Concat(body.doors.SelectMany(d => d.hulls)).All(h => Gaps(h) == 0 && h.vertices.Count <= 255), name + ": a collision shape has gaps or too many points");
        Check(body.inside > 0, name + ": no volume");
        int doors = s.bay.Tidied(s.length, body.around).rows * (s.bay.kind == Bay.Pair ? 2 : 1);
        Check(body.doors.Count == doors, name + ": " + body.doors.Count + " doors instead of " + doors);
        foreach (Door d in body.doors)
        {
            Check(Gaps(d.mesh) == 0, name + ": " + Gaps(d.mesh) + " gaps in a door");
            Check(Volume(d.mesh) > 0 && d.hulls.Count > 0, name + ": a door without volume or collision shape");
            Check(Mathf.Abs(d.axis.magnitude - 1) < 1e-3f, name + ": a door without a hinge");
        }
    }

    static SectionSize Tube(float length, float width, float height, float round, Bay bay)
    {
        SectionSize s = SectionSize.Simple(length, new Station { width = width, height = height, outline = Outline.Box(round) }, new Station { width = width, height = height, outline = Outline.Box(round) });
        s.wall = .06f; s.bay = bay;
        return s;
    }

    static int Main(string[] args)
    {
        // a round part: the opening is free, the doors fill it when closed, are outside when open, and weigh about what the skin did
        foreach (int kind in new[] { 0, 1, 2, 3, 4 })
            foreach (float place in new[] { 0f, .25f, .5f, .83f })
            {
                string name = "round, kind " + kind + " at " + place;
                var bay = new Bay { place = place, width = .3f, from = .1f, to = .9f, kind = kind, rows = 1, thick = .045f };
                SectionSize s = Tube(4, 1.6f, 1.6f, 1, bay);
                Body body = s.Build();
                Sound(s, name);
                var out_ = new Vector3(Mathf.Sin(place * 2 * Mathf.PI), 0, Mathf.Cos(place * 2 * Mathf.PI));
                for (float y = -1.5f; y < 1.6f; y += .75f)
                    for (float r = 0; r < 1; r += .25f) Check(!body.hulls.Any(h => Holds(h, out_ * r + new Vector3(0, y, 0))), name + ": the opening is blocked at " + y + ", " + r);
                Check(body.hulls.Any(h => Holds(h, out_ * -.77f)) && body.hulls.Any(h => Holds(h, out_ * .77f + new Vector3(0, 1.8f, 0))), name + ": the wall round the opening is there");
                if (kind != 0) Check(body.doors.Any(d => d.hulls.Any(h => Holds(h, out_ * .775f))), name + ": a closed door fills the opening");
                foreach (Door d in body.doors)
                {
                    // on its way every corner of the door stays outside the wall, which is a ring here, but for a hair at the hinge
                    foreach (float angle in new[] { 5f, 20, 45, 90 })
                        foreach (Vector3 v in d.mesh.vertices.Where((v, i) => i % 9 == 0))
                        {
                            Vector3 p = d.Turned(v, angle);
                            float far = Mathf.Sqrt(p.x * p.x + p.z * p.z), off = Mathf.Acos(Mathf.Clamp(Vector3.Dot(p, out_) / far, -1, 1)) * Mathf.Rad2Deg;
                            if (far < .794f && far > .742f) Check(off < 54.2f && Mathf.Abs(p.y) < 1.602f, name + ": the door runs through the wall at " + angle);
                        }
                    Vector3 middle = d.mesh.vertices.Aggregate(Vector3.zero, (a, b) => a + b) / d.mesh.vertices.Count;
                    Check(Vector3.Dot(d.Turned(middle, 60) - middle, out_) > .1f, name + ": the door opens inwards");
                }
                bay = null; s.bay = null;
                float whole = s.Build().skinArea;
                Check(Mathf.Abs(body.skinArea + body.doors.Sum(d => d.area) - whole) < .02f * whole, name + ": skin and doors are " + (body.skinArea + body.doors.Sum(d => d.area)) + " m2 instead of " + whole);
            }

        int part; int.TryParse(Environment.GetEnvironmentVariable("SHAPE_PART"), out part);
        var random = new System.Random(3);
        Func<float, float, float> pick = (a, b) => a + (float)random.NextDouble() * (b - a);
        for (int i = 0; i < 400; i++)
        {
            Outline o = random.Next(3) == 0 ? Outline.Parse("0,-1,0.5 0.7,-0.9,0.6 1,-0.2,0.4 0.9,0.7,0 0.4,1,0.3 0,1,0") : Outline.Box(random.Next(5) / 4f);
            var s = SectionSize.Simple(pick(.5f, 12), new Station { width = pick(.4f, 4), height = pick(.4f, 4), rake = pick(-25, 25), outline = o }, new Station { width = pick(.4f, 4), height = pick(.4f, 4), up = pick(-.5f, .5f), side = pick(-.3f, .3f), outline = o });
            for (int cut = random.Next(4); cut > 0; cut--) s.stations.Insert(1, new Station { at = cut * .25f, width = pick(.4f, 4), height = pick(.4f, 4), rake = pick(-10, 10), outline = random.Next(2) == 0 ? o : Outline.Box(1) });
            s.smooth = random.Next(2) == 0;
            s.LimitRake();
            s.wall = pick(.02f, .15f); s.openRear = random.Next(2) == 0; s.openFront = random.Next(2) == 0;
            float from = pick(0, .8f);
            // often right on the lines the skin has anyway
            s.bay = new Bay { place = random.Next(2) == 0 ? random.Next(4) / 4f : pick(0, 1), width = random.Next(3) == 0 ? .5f : pick(.05f, .7f), from = random.Next(3) == 0 ? .25f : from, to = random.Next(3) == 0 ? .75f : pick(from, 1), kind = random.Next(5), rows = random.Next(1, 5), thick = pick(.01f, .1f) };
            if (part == 0 || i % 4 == part - 1) Sound(s, "random " + i);
        }
        Console.WriteLine(failed == 0 ? "bay builder: all checks passed" : failed + " bay checks failed");
        if (args.Length > 0 && failed == 0)
        {
            Write(Path.Combine(args[0], "cargo_bay.json"), Tube(3.75f, 1.5f, 1.5f, 1, new Bay { place = .5f, width = .5f, from = .06f, to = .94f, thick = .045f, rows = 1 }));
            Write(Path.Combine(args[0], "bomb_bay.json"), Tube(3.75f, 1.25f, 1.6f, .9f, new Bay { place = 0, width = .26f, from = .06f, to = .94f, thick = .045f, rows = 1 }));
        }
        if (args.Length > 1 && failed == 0)                     // harder ones, for bay_preview.py
        {
            string bomber = "0,-1,0.5 0.8,-1,0.8 1,0.2,0.6 0.75,1,0.6 0,1,0";
            var s = SectionSize.Simple(6, new Station { width = 1.0f, height = 1.4f, up = .35f, outline = Outline.Parse(bomber) }, new Station { width = 1.3f, height = 1.7f, rake = 12, outline = Outline.Parse(bomber) });
            s.stations.Insert(1, new Station { at = .55f, width = 1.7f, height = 2.2f, outline = Outline.Parse(bomber) });
            s.smooth = true; s.wall = .07f;
            s.bay = new Bay { place = 0, width = .24f, from = .08f, to = .92f, rows = 3, thick = .052f };
            Write(Path.Combine(args[1], "bay_curved.json"), s);
            s.bay = new Bay { place = 0, width = .3f, from = .05f, to = .5f, kind = Bay.RampFront, thick = .052f };
            Write(Path.Combine(args[1], "bay_ramp.json"), s);
        }
        return failed == 0 ? 0 : 1;
    }

    // Skin and Ends, the collision shape of a new part, and its doors
    static void Write(string file, SectionSize size)
    {
        Body body = size.Build();
        var text = new System.Text.StringBuilder("{" + Mesh("Skin", body.skin) + "," + Mesh("Ends", body.ends) + "," + Mesh("Hull", body.hulls[0]) + ",\"hulls\":[" + string.Join(",", body.hulls.Select(h => "{" + Mesh("Hull", h) + "}").ToArray()) + "],\"doors\":[");
        text.Append(string.Join(",", body.doors.Select(d => "{" + Mesh("Door", d.mesh) + "," + "\"hulls\":[" + string.Join(",", d.hulls.Select(h => "{" + Mesh("Hull", h) + "}").ToArray()) + "],\"pivot\":" + Text(new[] { d.pivot.x, d.pivot.y, d.pivot.z }) + ",\"axis\":" + Text(new[] { d.axis.x, d.axis.y, d.axis.z }) + "}").ToArray()));
        text.Append("],\"area\":" + (body.skinArea + 1.5f * body.doors.Sum(d => d.area)).ToString(CultureInfo.InvariantCulture) + "}");
        File.WriteAllText(file, text.ToString());
    }

    static string Text(IEnumerable<float> f) { return "[" + string.Join(",", f.Select(x => x.ToString("0.######", CultureInfo.InvariantCulture)).ToArray()) + "]"; }
    static string Mesh(string name, MeshData m)
    {
        return "\"" + name + "\":{\"verts\":[" + string.Join(",", m.vertices.Select(v => Text(new[] { v.x, v.y, v.z })).ToArray()) + "],\"normals\":[" + string.Join(",", m.normals.Select(v => Text(new[] { v.x, v.y, v.z })).ToArray())
            + "],\"tangents\":[" + string.Join(",", m.tangents.Select(v => Text(new[] { v.x, v.y, v.z, v.w })).ToArray()) + "],\"uv\":[" + string.Join(",", m.uv.Select(v => Text(new[] { v.x, v.y })).ToArray())
            + "],\"tris\":[" + string.Join(",", Enumerable.Range(0, m.triangles.Count / 3).Select(i => "[" + m.triangles[3 * i] + "," + m.triangles[3 * i + 1] + "," + m.triangles[3 * i + 2] + "]").ToArray()) + "]}";
    }
}
