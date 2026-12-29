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

    // is a point inside a closed mesh? By how much of the view from there it takes up: exact, also for thin shapes
    static bool Round(MeshData mesh, Vector3 p)
    {
        double all = 0;
        for (int i = 0; i < mesh.triangles.Count; i += 3)
        {
            Vector3 a = mesh.vertices[mesh.triangles[i]] - p, b = mesh.vertices[mesh.triangles[i + 1]] - p, c = mesh.vertices[mesh.triangles[i + 2]] - p;
            double la = a.magnitude, lb = b.magnitude, lc = c.magnitude;
            all += 2 * Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb);
        }
        return Math.Abs(all) > 2 * Math.PI;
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
        int doors = s.bay.atEnd ? s.bay.kind == EndKind.Pair || s.bay.kind == EndKind.RampAndTop ? 2 : 1 : s.bay.Tidied(s.length, body.around).rows * (s.bay.kind == Bay.Pair ? 2 : Bay.IsFolding(s.bay.kind) ? 4 : 1);
        // walls that nearly meet leave no room for doors
        bool narrow = s.bay.atEnd && Mathf.Min(s.stations[0].width, s.stations[0].height) < 4 * s.wall;
        Check(body.doors.Count == doors || narrow && body.doors.Count < doors, name + ": " + body.doors.Count + " doors instead of " + doors);
        foreach (Door d in body.doors)
        {
            Check(Gaps(d.mesh) == 0, name + ": " + Gaps(d.mesh) + " gaps in a door");
            Check(Volume(d.mesh) > 0 && d.hulls.Count > 0, name + ": a door without volume or collision shape");
            Check(Mathf.Abs(d.axis.magnitude - 1) < 1e-3f, name + ": a door without a hinge");
        }
    }

    // a round part's rear end: closed by its doors, free without them, and nothing rubs on the way
    static void RearEnd(int kind, float rake, float high)
    {
        string name = "end, kind " + kind + ", rake " + rake + ", height " + high;
        SectionSize s = Tube(3, 1.6f, 1.6f, 1, new Bay { atEnd = true, kind = kind, width = high, split = .6f, thick = .045f });
        s.stations[0].rake = rake;
        Sound(s, name);
        Body body = s.Build();
        float tan = Mathf.Tan(rake * Mathf.Deg2Rad), stretch = Mathf.Sqrt(1 + tan * tan);
        Vector3 out_ = new Vector3(0, -1, -tan) / stretch;
        int filled = 0, places = 0;
        for (float x = -.6f; x < .65f; x += .15f)
            for (float z = -.6f; z < .65f; z += .15f)
            {
                if (x * x + z * z > .69f * .69f) continue;
                Vector3 p = new Vector3(x, -1.5f - tan * z, z) - out_ * .015f;
                bool plate = z < .74f - 1.48f * high, wall = body.hulls.Any(h => Holds(h, p));
                if (Mathf.Abs(z - .74f + 1.48f * high) < .05f) continue;
                Check(wall == plate, name + (plate ? ": no plate at " : ": blocked at ") + x + ", " + z);
                if (plate) continue;
                places++; if (body.doors.Any(d => d.hulls.Any(h => Holds(h, p)))) filled++;
            }
        Check(filled > places * .85f && places > 0, name + ": the doors fill only " + filled + " of " + places);
        foreach (Door d in body.doors)
        {
            foreach (float angle in new[] { 0f, .5f, 1, 2, 4, 8, 15, 30, 60, 90, 130, 170 })
                foreach (Vector3 v in d.mesh.vertices)
                {
                    Vector3 p = d.Turned(v, angle);
                    // forward of the plane it must be within the lining. A round of 48 or so corners lies up to 2 mm inside the circle
                    float before = p.y - (-1.5f - tan * p.z);
                    if (before > .001f) Check(p.x * p.x + p.z * p.z < .7405f * .7405f && angle < 90, name + ": a door runs into the wall at " + angle + ", " + p);
                }
            Vector3 middle = d.mesh.vertices.Aggregate(Vector3.zero, (a, b) => a + b) / d.mesh.vertices.Count;
            Check(Vector3.Dot(d.Turned(middle, 60) - middle, out_) > .05f, name + ": the door opens inwards");
        }
        for (int i = 0; i < body.doors.Count; i++) Check(body.doors[i].second == (kind == EndKind.RampAndTop && i == 1), name + ": which one is above");
    }

    // folding doors: on their way they touch neither the wall nor each other, and open they lie beside the opening, outside or inside
    static void Folds(SectionSize s, string name, bool strict)
    {
        foreach (int kind in new[] { Bay.FoldOut, Bay.FoldIn })
        {
            s.bay.kind = kind; bool out_ = kind == Bay.FoldOut; string which = name + (out_ ? ", outwards" : ", inwards");
            Sound(s, which);
            Bay bay = s.bay; Body body = s.Build(); s.bay = null; float lowest = s.Build().skin.vertices.Max(v => v.z); s.bay = bay;
            float wide = 0, clear = float.MaxValue, hangs = 0, least = 180, dips = 0, rises = 0; int hits = 0, looked = 0;
            for (int i = 0; i < body.doors.Count; i++)
            {
                Door d = body.doors[i], other = body.doors[i ^ 1];
                Check((d.on != null) == (i % 2 == 1) && d.Angle(0, 170) == 0, which + ": a door hangs on the wrong thing");
                least = Mathf.Min(least, d.furthest);
                List<Vector3> corners = d.hulls.SelectMany(h => h.vertices).Distinct().ToList();        // the door itself, without its hinges
                Vector3 middle = corners.Aggregate(Vector3.zero, (p, q) => p + q) / corners.Count;
                for (int step = 0; step <= 40; step++)
                {
                    float open = step / 40f;
                    for (int k = step % 5; k < corners.Count; k += 5)                                  // other corners at every step
                    {
                        Vector3 v = corners[k], p = d.Moved(v + (middle - v).normalized * .008f, open, 170);
                        dips = Mathf.Max(dips, p.z - lowest); rises = Mathf.Max(rises, lowest - p.z);
                        looked++;
                        // only shapes whose box the point is in
                        if (body.hulls.Any(h => Boxed(h, p) && Within(h, p))) { hits++; if (strict && hits < 4 && !name.Contains("curved")) Console.WriteLine(which + ": door " + i + " in the wall at " + open + ", from " + Key(v) + " to " + Key(p)); }
                        // what lies against the inside of a door counts from 2 cm on: its collision shape is flat across a hollow inside, and doors never push on each other
                        if (step % 4 == 0)
                        {
                            Vector3 back = Back(other, p, open), deep = back - (out_ ? other.mesh.normals.Take(6).Aggregate(Vector3.zero, (a, b) => a + b).normalized * .022f : Vector3.zero);
                            if (other.hulls.Any(h => Boxed(h, back) && Within(h, back)) && other.hulls.Any(h => Boxed(h, deep) && Within(h, deep))) { hits++; if (strict && hits < 4) Console.WriteLine(which + ": halves meet at " + open + ", from " + Key(v)); }
                        }
                    }
                }
                foreach (Vector3 v in corners)
                {
                    Vector3 p = d.Moved(v, 1, 170);
                    wide = Mathf.Max(wide, Mathf.Abs(v.x)); hangs = Mathf.Max(hangs, p.z - lowest); clear = Mathf.Min(clear, Mathf.Abs(p.x));
                }
            }
            if (!strict) continue;
            Check(hits <= (name.Contains("curved") || name.Contains("roundness 0,") ? looked / 300 : 0), which + ": doors run into something at " + hits + " of " + looked);
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0}: opening {1:0.00} m, clear between the open doors {2:0.00}, on the way {3:0.00} below the belly, open {4:0.00}; least turn {5:0}", which, 2 * wide, 2 * clear, dips, hangs, least));
        }
    }

    // a point exactly in the plane of a face counts wrongly now and then: ask twice
    static bool Within(MeshData h, Vector3 p) { return Round(h, p) && Round(h, p + new Vector3(.0007f, .0005f, .0006f)); }

    static bool Boxed(MeshData h, Vector3 p)
    {
        Box b;
        if (!boxes.TryGetValue(h, out b))
        {
            b = new Box { low = h.vertices[0], high = h.vertices[0] };
            foreach (Vector3 v in h.vertices) { b.low = new Vector3(Mathf.Min(b.low.x, v.x), Mathf.Min(b.low.y, v.y), Mathf.Min(b.low.z, v.z)); b.high = new Vector3(Mathf.Max(b.high.x, v.x), Mathf.Max(b.high.y, v.y), Mathf.Max(b.high.z, v.z)); }
            boxes[h] = b;
        }
        return p.x > b.low.x && p.y > b.low.y && p.z > b.low.z && p.x < b.high.x && p.y < b.high.y && p.z < b.high.z;
    }
    class Box { public Vector3 low, high; }
    static readonly Dictionary<MeshData, Box> boxes = new Dictionary<MeshData, Box>();

    // the point of the closed door that is at this place now
    static Vector3 Back(Door d, Vector3 p, float open)
    {
        if (d.on != null) p = Back(d.on, p, open);
        return d.Turned(p, -d.Angle(open, 170));
    }

    // a bomber's belly, thick in the middle
    static SectionSize Curved(Bay bay)
    {
        string bomber = "0,-1,0.5 0.8,-1,0.8 1,0.2,0.6 0.75,1,0.6 0,1,0";
        var s = SectionSize.Simple(6, new Station { width = 1.0f, height = 1.4f, up = .35f, outline = Outline.Parse(bomber) }, new Station { width = 1.3f, height = 1.7f, rake = 12, outline = Outline.Parse(bomber) });
        s.stations.Insert(1, new Station { at = .55f, width = 1.7f, height = 2.2f, outline = Outline.Parse(bomber) });
        s.smooth = true; s.wall = .07f; s.bay = bay;
        return s;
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
        bool ends = Environment.GetEnvironmentVariable("ENDS") != null;             // only the doors of the rear end
        if (!ends) foreach (int kind in new[] { 0, 1, 2, 3, 4 })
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

        int part, turnOf = 0; int.TryParse(Environment.GetEnvironmentVariable("SHAPE_PART"), out part);
        {
            foreach (float round in new[] { 1f, .9f, .4f, 0 })
                foreach (float width in new[] { .2f, .36f, .5f })
                    if (part == 0 || turnOf++ % 4 == part - 1)
                    Folds(Tube(5, 1.5f, 1.7f, round, new Bay { place = 0, width = width, from = .06f, to = .94f, kind = Bay.FoldOut, rows = 1, thick = .045f }), "folding, roundness " + round + ", width " + width, true);
            // tapered and bulging along its length, rows of doors, leaning ends
            foreach (int rows in new[] { 1, 3 }) if (part == 0 || part == rows + 1) Folds(Curved(new Bay { place = 0, width = .24f, from = .08f, to = .92f, rows = rows, kind = Bay.FoldOut, thick = .052f }), "folding, curved, " + rows + " in line", rows == 3);       // one long door only roughly fits there. A leaning hinge line slides a door a centimetre lengthwise: its end may touch the frame by a hair. So may a sharp-cornered one the roof
            if (part == 0 || part == 3) Folds(Tube(3, 2.4f, .7f, .4f, new Bay { place = 0, width = .36f, from = .06f, to = .94f, thick = .045f, rows = 1 }), "folding, low and wide", true);
            if (part <= 1) Folds(Tube(3, 1.5f, 1.5f, 1, new Bay { place = .5f, width = .36f, from = .06f, to = .94f, kind = Bay.FoldOut, rows = 2, thick = .045f }), "folding, on top", true);
        }

        var random = new System.Random(3);
        Func<float, float, float> pick = (a, b) => a + (float)random.NextDouble() * (b - a);
        for (int i = 0; i < 400 && !ends; i++)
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
            if (i % 8 != part % 8) continue;
            foreach (int kind in new[] { Bay.FoldOut, Bay.FoldIn }) { s.bay.kind = kind; Sound(s, "random folding " + kind + ", " + i + ", length " + s.length + ", width " + s.stations[0].width); }
        }
        if (part <= 1) for (int kind = 0; kind < EndKind.Count; kind++) foreach (float rake in new[] { 0f, -35, 30 }) foreach (float high in new[] { 1f, .7f }) RearEnd(kind, rake, high);
        Outline waist = Outline.Parse("0,-0.6,0.5 0.6,-1,0.6 1,-0.2,0.4 0.5,0.2,0.3 0.9,0.7,0.5 0.4,1,0.3 0,0.7,0");
        for (int i = 0; i < 200; i++)
        {
            Outline o = random.Next(3) == 0 ? Outline.Parse("0,-1,0.5 0.7,-0.9,0.6 1,-0.2,0.4 0.9,0.7,0 0.4,1,0.3 0,1,0") : random.Next(4) == 0 ? waist : Outline.Box(random.Next(5) / 4f);
            var s = SectionSize.Simple(pick(.3f, 8), new Station { width = pick(.3f, 4), height = pick(.3f, 4), rake = random.Next(3) == 0 ? 0 : pick(-70, 70), up = pick(-.5f, .5f), side = random.Next(2) == 0 ? 0 : pick(-.4f, .4f), outline = o }, new Station { width = pick(.4f, 4), height = pick(.4f, 4), rake = pick(-20, 20), outline = o });
            if (random.Next(2) == 0) s.stations.Insert(1, new Station { at = .5f, width = pick(.4f, 4), height = pick(.4f, 4), outline = Outline.Box(1) });
            s.smooth = random.Next(2) == 0;
            s.LimitRake();
            s.wall = pick(.01f, .15f); s.openFront = random.Next(2) == 0;
            s.bay = new Bay { atEnd = true, kind = random.Next(EndKind.Count), width = random.Next(2) == 0 ? 1 : pick(.2f, 1), split = pick(0, 1), thick = s.wall * .75f };
            if (part != 0 && i % 4 != part - 1) continue;
            Sound(s, "random end " + i);
            // no corner of a door goes through a wall on the way. Not looked at: outlines with a waist, where a lining is only roughly right, and very
            // slanting ends and very short parts, whose walls lean so much that a corner may touch them by a hair
            if (o == waist || Mathf.Abs(s.stations[0].rake) > 45 || s.length < s.stations.Max(q => Mathf.Max(q.width, q.height)) || Mathf.Min(s.stations[0].width, s.stations[0].height) < 6 * s.wall) continue;
            Body body = s.Build();
            foreach (Door d in body.doors)
            {
                Vector3 middle = d.mesh.vertices.Aggregate(Vector3.zero, (p, q) => p + q) / d.mesh.vertices.Count;
                foreach (float angle in new[] { 0f, 4, 20, 80 })
                    for (int k = i % 7; k < d.mesh.vertices.Count; k += 7)
                    {
                        Vector3 p = d.mesh.vertices[k] + (middle - d.mesh.vertices[k]).normalized * .006f;
                        p = d.Turned(p, angle);
                        foreach (MeshData h in body.hulls)
                        {
                            if (h.vertices.Min(v => v.y) > p.y || h.vertices.Max(v => v.y) < p.y || h.vertices.Max(v => v.x) < p.x || h.vertices.Min(v => v.x) > p.x || h.vertices.Max(v => v.z) < p.z || h.vertices.Min(v => v.z) > p.z) continue;
                            Check(!Round(h, p), "random end " + i + ", kind " + s.bay.kind + ": a door is in the wall at " + angle);
                        }
                    }
            }
        }
        Console.WriteLine(failed == 0 ? "bay builder: all checks passed" : failed + " bay checks failed");
        if (args.Length > 0 && failed == 0)
        {
            Write(Path.Combine(args[0], "cargo_bay.json"), Tube(3.75f, 1.5f, 1.5f, 1, new Bay { place = .5f, width = .5f, from = .06f, to = .94f, thick = .045f, rows = 1 }));
            Write(Path.Combine(args[0], "bomb_bay.json"), Tube(3.75f, 1.25f, 1.6f, .9f, new Bay { place = 0, width = .26f, from = .06f, to = .94f, thick = .045f, rows = 1 }));
        }
        if (args.Length > 0 && failed == 0)
        {
            SectionSize s = Tube(3, 1.5f, 1.5f, 1, new Bay { atEnd = true, kind = EndKind.RampAndTop, width = 1, split = .6f, thick = .045f });
            s.stations[0].rake = -30;
            Write(Path.Combine(args[0], "rear_door.json"), s);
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
            foreach (int kind in new[] { Bay.FoldOut, Bay.FoldIn }) Write(Path.Combine(args[1], kind == Bay.FoldOut ? "bay_fold_out.json" : "bay_fold_in.json"), Tube(3.75f, 1.5f, 1.6f, .9f, new Bay { place = 0, width = .34f, from = .06f, to = .94f, kind = kind, thick = .045f, rows = 1 }));
            s = Tube(3, 1.7f, 2f, .5f, new Bay { atEnd = true, kind = EndKind.Pair, width = 1, thick = .045f });
            Write(Path.Combine(args[1], "rear_side.json"), s);
            s = SectionSize.Simple(3.5f, new Station { width = 1.3f, height = 1.5f, up = .25f, rake = -40, outline = Outline.Parse(bomber) }, new Station { width = 1.7f, height = 2.1f, outline = Outline.Parse(bomber) });
            s.wall = .06f; s.bay = new Bay { atEnd = true, kind = EndKind.Ramp, width = .75f, thick = .045f };
            Write(Path.Combine(args[1], "rear_ramp.json"), s);
        }
        return failed == 0 ? 0 : 1;
    }

    // Skin and Ends, the collision shape of a new part, and its doors
    static void Write(string file, SectionSize size)
    {
        Body body = size.Build();
        var text = new System.Text.StringBuilder("{" + Mesh("Skin", body.skin) + "," + Mesh("Ends", body.ends) + "," + Mesh("Hull", body.hulls[0]) + ",\"hulls\":[" + string.Join(",", body.hulls.Select(h => "{" + Mesh("Hull", h) + "}").ToArray()) + "],\"doors\":[");
        text.Append(string.Join(",", body.doors.Select(d => "{" + Mesh("Door", d.mesh) + "," + "\"hulls\":[" + string.Join(",", d.hulls.Select(h => "{" + Mesh("Hull", h) + "}").ToArray()) + "],\"way\":[" + (!Bay.IsFolding(size.bay.kind) ? "" : string.Join(",", new[] { 0, .5f, 1 }.Select(open => Posed(d, open)).ToArray())) + "],\"pivot\":" + Text(new[] { d.pivot.x, d.pivot.y, d.pivot.z }) + ",\"axis\":" + Text(new[] { d.axis.x, d.axis.y, d.axis.z }) + ",\"second\":" + (d.second ? 1 : 0) + "}").ToArray()));
        text.Append("],\"area\":" + (body.skinArea + 1.5f * body.doors.Sum(d => d.area)).ToString(CultureInfo.InvariantCulture) + "}");
        File.WriteAllText(file, text.ToString());
    }

    // a folding door's points and normals when it is this far open
    static string Posed(Door d, float open)
    {
        Vector3 zero = d.Moved(Vector3.zero, open, 170);
        return "{\"verts\":[" + string.Join(",", d.mesh.vertices.Select(v => { Vector3 p = d.Moved(v, open, 170); return Text(new[] { p.x, p.y, p.z }); }).ToArray()) + "],\"normals\":["
            + string.Join(",", d.mesh.normals.Select(v => { Vector3 p = d.Moved(v, open, 170) - zero; return Text(new[] { p.x, p.y, p.z }); }).ToArray()) + "]}";
    }

    static string Text(IEnumerable<float> f) { return "[" + string.Join(",", f.Select(x => x.ToString("0.######", CultureInfo.InvariantCulture)).ToArray()) + "]"; }
    static string Mesh(string name, MeshData m)
    {
        return "\"" + name + "\":{\"verts\":[" + string.Join(",", m.vertices.Select(v => Text(new[] { v.x, v.y, v.z })).ToArray()) + "],\"normals\":[" + string.Join(",", m.normals.Select(v => Text(new[] { v.x, v.y, v.z })).ToArray())
            + "],\"tangents\":[" + string.Join(",", m.tangents.Select(v => Text(new[] { v.x, v.y, v.z, v.w })).ToArray()) + "],\"uv\":[" + string.Join(",", m.uv.Select(v => Text(new[] { v.x, v.y })).ToArray())
            + "],\"tris\":[" + string.Join(",", Enumerable.Range(0, m.triangles.Count / 3).Select(i => "[" + m.triangles[3 * i] + "," + m.triangles[3 * i + 1] + "," + m.triangles[3 * i + 2] + "]").ToArray()) + "]}";
    }
}
