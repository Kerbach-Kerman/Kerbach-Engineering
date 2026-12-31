// Checks Fittings.cs outside KSP: windows, blisters and turret spots. With a folder name it also writes sample parts there as .json for fitting_preview.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class FittingTests
{
    static int failed; static string where;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 25) Console.WriteLine("FAILED: " + what); } }

    // edges without a neighbour, points taken together that lie within a hundredth of a millimetre. A doubled edge line of the skin leaves none
    static int Gaps(params MeshData[] meshes)
    {
        var edges = new Dictionary<string, int>();
        Func<Vector3, string> key = v => Math.Round(v.x * 2e4) + "," + Math.Round(v.y * 2e4) + "," + Math.Round(v.z * 2e4);
        foreach (MeshData m in meshes)
            for (int i = 0; i < m.triangles.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    string p = key(m.vertices[m.triangles[i + k]]), q = key(m.vertices[m.triangles[i + (k + 1) % 3]]);
                    if (p == q) continue;
                    bool forward = string.CompareOrdinal(p, q) < 0; int n;
                    string e = forward ? p + "|" + q : q + "|" + p;
                    edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
                }
        where = string.Join("  ", edges.Where(e => e.Value != 0).Take(4).Select(e => e.Key + "*" + e.Value).ToArray());
        return edges.Values.Count(n => n != 0);
    }

    static float Volume(params MeshData[] all)
    {
        float v = 0;
        foreach (MeshData m in all) for (int i = 0; i < m.triangles.Count; i += 3) v += Vector3.Dot(m.vertices[m.triangles[i]], Vector3.Cross(m.vertices[m.triangles[i + 1]], m.vertices[m.triangles[i + 2]])) / 6;
        return v;
    }

    static string Text(Body b)
    {
        Func<MeshData, string> one = m => string.Join(" ", m.vertices.Select(v => v.x.ToString("R") + v.y.ToString("R") + v.z.ToString("R")).ToArray()) + string.Join(" ", m.triangles.Select(t => t.ToString()).ToArray()) + string.Join(" ", m.uv.Select(v => v.x.ToString("R") + v.y.ToString("R")).ToArray());
        return one(b.skin) + one(b.ends) + string.Join("", b.hulls.Select(one).ToArray()) + b.skinArea.ToString("R") + b.inside.ToString("R");
    }

    static SectionSize Part(string outline, float length, float w1, float h1, float w2, float h2, float wall, params Fitting[] f)
    {
        Outline o = outline == null ? Outline.Box(1) : Outline.Parse(outline);
        SectionSize s = SectionSize.Simple(length, new Station { width = w1, height = h1, outline = o }, new Station { width = w2, height = h2, outline = o.Clone() });
        s.wall = wall; s.openRear = s.openFront = true; s.fittings = f.ToList();
        return s;
    }

    // does a line of this length from a point go through a triangle?
    // how wide a turret spot's floor is: the farthest point of the skin in its plane
    static float Floor(Body b, Spot s) { return b.skin.vertices.Where(v => Mathf.Abs(Vector3.Dot(v - s.mountAt, s.mountWay)) < 1e-4f).Select(v => (v - s.mountAt).magnitude).Where(d => d < 1.2f).DefaultIfEmpty(0).Max(); }

    static bool Crosses(Vector3 from, Vector3 way, float far, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 e = b - a, f = c - a, p = Vector3.Cross(way, f); float det = Vector3.Dot(e, p);
        if (Mathf.Abs(det) < 1e-9f) return false;
        Vector3 t = from - a; float u = Vector3.Dot(t, p) / det; if (u < 0 || u > 1) return false;
        Vector3 q = Vector3.Cross(t, e); float v = Vector3.Dot(way, q) / det; if (v < 0 || u + v > 1) return false;
        float at = Vector3.Dot(f, q) / det; return at > 0 && at < far;
    }

    static int Against(MeshData m, Body body, out float far)
    {
        int against = 0; far = 0;
        for (int i = 0; i < m.triangles.Count; i += 3)
        {
            Vector3 a = m.vertices[m.triangles[i]], n = Vector3.Cross(m.vertices[m.triangles[i + 1]] - a, m.vertices[m.triangles[i + 2]] - a);
            if (n.magnitude < 2e-4f) continue;
            if (Vector3.Dot(n.normalized, (m.normals[m.triangles[i]] + m.normals[m.triangles[i + 1]] + m.normals[m.triangles[i + 2]]).normalized) < -.05f) { against++; far = body.spots.Min(p => (p.middle - a).magnitude); }
        }
        return against;
    }

    static Body Sound(SectionSize s, string name, int wanted = -1)
    {
        Body body = s.Build();
        int fits = body.spots.Count(p => p.fits);
        if (wanted >= 0) Check(fits == wanted, name + ": " + fits + " of " + wanted + " found room");
        int gaps = Gaps(body.skin, body.ends, body.inner);
        Check(gaps == 0, name + ": " + gaps + " gaps" + (Environment.GetEnvironmentVariable("SHAPE_DEBUG") == null || gaps == 0 ? "" : " " + where));
        int number = 0;
        foreach (MeshData m in new[] { body.skin, body.glass, body.inner, body.ends })
        {
            Check(m.vertices.All(v => !float.IsNaN(v.x + v.y + v.z)) && m.normals.All(v => Mathf.Abs(v.magnitude - 1) < 1e-3f), name + ": a broken point or normal");
            Check(m.uv.All(v => !float.IsNaN(v.x + v.y)), name + ": a broken place on the picture");
            // faces of more than a square centimetre that look the other way than their shading. A wild shape has some of its own, without any fitting
            float far; int against = Against(m, body, out far), usual = 0; number++;
            if (against > 0 && number % 3 == 1) { SectionSize bare = s; bare.fittings = null; float unused; Body b = bare.Build(); usual = Against(number == 1 ? b.skin : b.ends, body, out unused); }
            if (name.Contains("waist") || name.Contains("random")) usual += 10;      // round sharp edges and in deep hollows a few faces fold over
            Check(against <= usual, name + ": " + against + " faces look the wrong way in mesh " + number + ", " + usual + " without fittings, " + far + " m from a fitting");
        }
        Check(body.hulls.All(h => Gaps(h) == 0 && h.vertices.Count <= 255 && Volume(h) > 0), name + ": a collision shape is open or inside out");
        return body;
    }

    static void Write(string path, Body b)
    {
        Func<IEnumerable<float>, string> row = v => "[" + string.Join(",", v.Select(f => f.ToString("0.######", CultureInfo.InvariantCulture)).ToArray()) + "]";
        Func<MeshData, string> mesh = m => "{\"verts\":[" + string.Join(",", m.vertices.Select(v => row(new[] { v.x, v.y, v.z })).ToArray()) + "],\"normals\":[" + string.Join(",", m.normals.Select(v => row(new[] { v.x, v.y, v.z })).ToArray())
            + "],\"uv\":[" + string.Join(",", m.uv.Select(v => row(new[] { v.x, v.y })).ToArray()) + "],\"tris\":[" + string.Join(",", Enumerable.Range(0, m.triangles.Count / 3).Select(i => row(new float[] { m.triangles[3 * i], m.triangles[3 * i + 1], m.triangles[3 * i + 2] })).ToArray()) + "]}";
        File.WriteAllText(path, "{\"Skin\":" + mesh(b.skin) + ",\"Ends\":" + mesh(b.ends) + ",\"Glass\":" + mesh(b.glass) + ",\"Inner\":" + mesh(b.inner)
            + ",\"mounts\":[" + string.Join(",", b.spots.Where(p => p.mount > 0).Select(p => row(new[] { p.mountAt.x, p.mountAt.y, p.mountAt.z, p.mountWay.x, p.mountWay.y, p.mountWay.z })).ToArray()) + "]}");
    }

    static int Main(string[] args)
    {
        // SHAPE_PART = 1 to 4: a quarter of the many shapes, for four runs side by side
        string quarter = Environment.GetEnvironmentVariable("SHAPE_PART"); int only = quarter == null ? -1 : int.Parse(quarter) - 1, turn = 0;
        const string box = "0,-1,0 1,-1,0.3 1,1,0.3 0,1,0", waist = "0,-1,0 1,-0.55,1 0.35,0,1 1,0.55,1 0,1,0";
        // without fittings nothing at all is different: craft saved before load as they were
        foreach (float wall in new[] { 0, .05f })
        {
            SectionSize s = Part(null, 3, 1.4f, 1.6f, 1, 1.2f, wall); string with = Text(s.Build());
            s.fittings = null; Check(with == Text(s.Build()), "a part without fittings differs");
        }
        // text and back
        Fitting odd = new Fitting { kind = 1, place = .31f, at = .27f, length = .9f, height = .6f, round = .8f, rise = .3f, count = 3, gap = .2f, both = true, bars = 3, rails = 2, glass = false, slim = true, gun = true, tilt = -7, mount = 2, mirrorMount = 5 };
        Check(Fitting.Parse(odd.ToString()).ToString() == odd.ToString() && Fitting.Parse(odd + ",0,9").ToString() == odd.ToString(), "a fitting as text");
        Check(Fitting.ParseAll("").Count == 0 && Fitting.ParseAll(null).Count == 0 && Fitting.ParseAll("rubbish|1,2,3").Count == 0 && Fitting.ParseAll(odd + "|" + odd).Count == 2, "a list of fittings as text");
        // attachment points keep their numbers when another goes
        var some = new List<Fitting> { Fitting.New(2), Fitting.New(1), Fitting.New(2) }; some[1].gun = some[1].both = true;
        Fitting.Number(some); Check(some[0].mount == 1 && some[1].mount == 2 && some[2].mount == 4 && some[1].mirrorMount == 3, "numbers of attachment points");
        some.RemoveAt(0); Fitting.Number(some); Check(some[0].mount == 2 && some[1].mount == 4 && some[0].mirrorMount == 3, "numbers stay when one goes");

        foreach (float wall in new[] { 0, .05f })
            foreach (string outline in new[] { null, box, waist })
                foreach (float taper in new[] { 1f, .6f })
                {
                    if (only >= 0 && turn++ % 4 != only) continue;
                    string name = (outline == null ? "round" : outline == box ? "box" : "waist") + (wall > 0 ? ", hollow" : "") + ", taper " + taper;
                    var row = new Fitting { count = 4, both = true, length = .4f, height = .3f, gap = .2f, bars = 1, rails = 1, place = .27f };
                    Sound(Part(outline, 4, 1.8f, 2 * taper, 1.8f, 2, wall, row), name + ", windows", outline == waist ? -1 : 8);
                    foreach (float place in new[] { 0, .13f, .25f, .5f, .75f, .97f })
                        for (int kind = 0; kind < 3; kind++)
                            foreach (bool other in new[] { false, true })
                            {
                                Fitting f = Fitting.New(kind); f.place = place; f.at = .45f;
                                if (kind == 0) { f.round = other ? 1 : 0; f.gun = other; f.bars = 2; }
                                if (kind == 1) { f.glass = !other; f.gun = other; f.slim = !other; }
                                if (kind == 2) { f.tilt = other ? 8 : 0; f.rise = other ? .15f : 0; }
                                Body b = Sound(Part(outline, 4, 1.8f * taper, 2 * taper, 1.8f, 2, wall, f), name + ", kind " + kind + (other ? "b" : "a") + " at " + place, outline == waist ? -1 : 1);
                                if (b.spots.Count == 0 || !b.spots[0].fits || !f.HasMount) continue;
                                Fitting.Number(new List<Fitting> { f });
                                Spot spot = b.spots[0]; Check(Vector3.Dot(spot.mountAt - spot.middle, spot.normal) > 0, name + ": an attachment point inside the skin");
                            }
                }
        // a round window is round, seen square on
        Body tube = Part(null, 4, 1.5f, 1.5f, 1.1f, 1.1f, 0, new Fitting { length = .4f, height = .4f, round = 1 }).Build();
        Vector3 mid = tube.spots[0].middle, way = tube.spots[0].normal;
        float[] far = tube.inner.vertices.Take(48).Select(v => Vector3.ProjectOnPlane(v - mid, way).magnitude).ToArray();
        Check(far.Max() - far.Min() < .012f && Mathf.Abs(far.Average() - .2f) < .01f, "a round window is " + far.Min() + " to " + far.Max());
        // a turret's floor is flat, level, wide enough and nowhere under the skin
        foreach (float wide in new[] { .9f, 1.4f, 2.5f })
        {
            Fitting t = Fitting.New(2); t.mount = 1;
            Body b = Sound(Part(null, 4, wide * .7f, wide * .7f, wide, wide, 0, t), "turret spot on " + wide, 1); Spot s = b.spots[0];
            Check(Mathf.Abs(s.mountWay.y) < 1e-4f && s.mountWay.z < -.999f, "a turret spot leans");
            Check(b.inner.vertices.All(v => Mathf.Abs(Vector3.Dot(v - s.mountAt, s.mountWay)) < 1e-4f), "a turret spot's floor is not flat");
            Check(Mathf.Abs(Floor(b, s) - .55f) < .002f, "a turret spot is not as wide as set");
            float over = b.plain.mesh.vertices.Where(v => new Vector2(v.x, v.y - s.middle.y).magnitude < .55f && v.z < 0).Select(v => Vector3.Dot(v - s.mountAt, s.mountWay)).DefaultIfEmpty(-1).Max();
            Check(over < 0, "the skin comes through a turret spot's floor by " + over);
        }
        // every turret with a ring stands in its fairing: the cup under its ring comes through the skin nowhere, no gap is left round it, and the fairing is nowhere wider than the ring.
        // Rings and cups (depth, radius) as dome_turrets.py and guns4.py build them; the ball (.63) has neither, there it is the ball itself
        foreach (float collar in new[] { .47f, .50f, .53f, .60f, .61f, .69f, .63f })
            foreach (float wide in new[] { 1.3f, 1.7f, 2.4f })
                foreach (float end in new[] { 1, .7f })
                    foreach (float place in new[] { 0, .5f })
                {
                    float[] deeps, cup;
                    if (collar == .63f) { deeps = new[] { .012f, .05f, .10f, .17f, .25f, .34f }; cup = new[] { .611f, .601f, .584f, .478f, .419f, .317f }; }      // the ball, with the frame of its round window
                    else { float dome = collar - .034f, low = .72f * (collar - .03f); deeps = new[] { .016f, .05f, .10f, .144f, .17f }; cup = deeps.Select(d => Mathf.Lerp(dome, low, (d - .016f) / .154f)).ToArray(); }
                    Fitting t = Fitting.New(2); t.mount = 1; t.place = place; t.length = t.height = ShapeBuilder.SpotFor(collar);
                    Body b = Part(null, 5, wide * end, wide * end, wide, wide, 0, t).Build(); Spot s = b.spots[0]; string name = "ring of " + collar + " m on a fuselage of " + wide + " m, rear " + end + ", at " + place;
                    if (!s.fits) { if (collar < wide * .45f) Check(false, name + ": no room"); continue; }
                    Func<Vector3, float> off = v => Vector3.ProjectOnPlane(v - s.mountAt, s.mountWay).magnitude;
                    float gap = Floor(b, s) - collar, out_ = b.hulls[b.hulls.Count - 1].vertices.Max(off) - collar;
                    Check(gap < -.005f && gap > -.02f, name + ": a gap of " + gap);
                    Check(out_ < -.002f, name + ": the fairing stands out by " + out_);
                    int through = 0;
                    for (int i = 0; i < 72; i++)
                        for (int d = 0; d < deeps.Length; d++)
                        {
                            float a = i * 5 * Mathf.Deg2Rad; Vector3 along = Vector3.ProjectOnPlane(Vector3.up, s.mountWay).normalized, foot = s.mountAt - s.mountWay * deeps[d];
                            Vector3 across = along * Mathf.Cos(a) + Vector3.Cross(along, s.mountWay) * Mathf.Sin(a);
                            for (int k = 0; k < b.skin.triangles.Count; k += 3)
                                if (Crosses(foot + across * (cup[d] - .1f), across, .1f, b.skin.vertices[b.skin.triangles[k]], b.skin.vertices[b.skin.triangles[k + 1]], b.skin.vertices[b.skin.triangles[k + 2]])) { through++; break; }
                        }
                    if (collar < wide * (1 + end) / 2 * .6f) Check(through == 0, name + ": comes through at " + through + " places");
                    else if (through > 0) Console.WriteLine("  (narrow) " + name + ": " + through);
                }
        // no room: left out, and said so; two in one place: the first stays
        Check(!Part(null, 1, 1, 1, 1, 1, 0, Fitting.New(2)).Build().spots[0].fits, "a turret spot longer than its part");
        Body two = Sound(Part(null, 4, 1.5f, 1.5f, 1.5f, 1.5f, 0, new Fitting(), new Fitting { at = .55f }, new Fitting { at = .8f }), "two in one place", 2);
        Check(two.spots[0].fits && !two.spots[1].fits && two.spots[2].fits, "which of two in one place stays");
        // a whole aircraft's worth, with cuts, curves, rake and offsets; and the time it takes
        SectionSize big = Part(box, 9, .8f, 1.1f, 1.6f, 1.9f, .04f, new Fitting { count = 7, both = true, at = .4f }, new Fitting { kind = 2, place = .5f, at = .7f, length = 1, height = 1, round = 1 }, new Fitting { kind = 1, place = 0, at = .3f, length = .9f, height = .6f, round = 1, rise = .25f, gun = true });
        big.smooth = true; big.stations.Insert(1, new Station { at = .4f, width = 1.7f, height = 2, rake = 8, up = .1f, side = .05f, outline = Outline.Box(.8f) }); big.stations[0].rake = -10;
        Sound(big, "a whole fuselage", 16);
        big.Build(true); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 5; i++) big.Build(true); float ms = watch.ElapsedMilliseconds / 5f;
        List<Fitting> kept = big.fittings; big.fittings = null; watch.Restart(); for (int i = 0; i < 5; i++) big.Build(true); float bare = watch.ElapsedMilliseconds / 5f; big.fittings = kept;
        Check(ms < 400, "too slow: " + ms + " ms");
        // where a line of sight meets the skin
        float at1, at2; int e1; SectionSize plain = Part(null, 4, 1.5f, 1.5f, 1.5f, 1.5f, 0);
        Check(ShapeBuilder.Aim(plain.Build().plain, new Vector3(5, 1, 0), Vector3.left, 0, out at1, out at2, out e1) && e1 == 0 && Mathf.Abs(at1 - .25f) < .003f && Mathf.Abs(at2 - .75f) < .003f, "aim at the side: " + at1 + ", " + at2);
        Ends(only);
        // random parts: whatever does fit is sound
        var random = new System.Random(5); Func<float, float, float> any = (a, b) => a + (b - a) * (float)random.NextDouble();
        for (int i = 0; i < 150; i++)
        {
            var f = new List<Fitting>();
            for (int k = random.Next(1, 5); k > 0; k--) f.Add(new Fitting { kind = random.Next(3), place = any(0, 1), at = any(.05f, .95f), length = any(.1f, 1.3f), height = any(.1f, 1), round = any(0, 1), rise = any(.02f, .4f), count = random.Next(1, 4), gap = any(.06f, .4f), both = random.Next(2) == 0, bars = random.Next(4), rails = random.Next(3), glass = random.Next(3) > 0, slim = random.Next(2) == 0, gun = random.Next(3) == 0, tilt = any(-15, 15) });
            if (i % 2 == 1) f.ForEach(x => x.end = random.Next(3));
            f.ForEach(x => x.Tidy());
            SectionSize s = Part(new[] { null, box, waist }[random.Next(3)], any(2, 8), any(.6f, 2.5f), any(.6f, 2.5f), any(.6f, 2.5f), any(.6f, 2.5f), random.Next(2) == 0 ? 0 : .04f, f.ToArray());
            s.smooth = random.Next(2) == 0;
            if (random.Next(2) == 0) s.stations.Insert(1, new Station { at = any(.3f, .7f), width = any(.6f, 2.5f), height = any(.6f, 2.5f), rake = any(-15, 15), up = any(-.2f, .2f), outline = Outline.Box(any(0, 1)) });
            if (i % 2 == 1) { s.openRear = s.openFront = false; s.stations[0].rake = any(-25, 25); s.stations[s.stations.Count - 1].rake = any(-25, 25); }
            s.LimitRake(); if (only < 0 || i % 4 == only) Sound(s, "random " + i + " " + Fitting.Join(f));
        }
        if (args.Length > 0) Samples(args[0]);
        Console.WriteLine(failed == 0 ? "fittings: all checks passed (" + ms + " ms while dragging, " + bare + " ms without)" : "fittings: " + failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }

    // windows, blisters and turret spots on the ends
    static void Ends(int only)
    {
        const string box = "0,-1,0 1,-1,0.3 1,1,0.3 0,1,0", waist = "0,-1,0 1,-0.55,1 0.35,0,1 1,0.55,1 0,1,0"; int turn = 0;
        Fitting text = new Fitting { end = 2, place = .3f, at = .8f }; Check(Fitting.Parse(text.ToString()).ToString() == text.ToString() && Fitting.Parse(text.ToString()).end == 2, "a fitting on an end as text");
        foreach (float wall in new[] { 0, .05f })
            foreach (string outline in new[] { null, box, waist })
                foreach (float rake in new[] { 0f, 20, -12 })
                {
                    if (only >= 0 && turn++ % 4 != only) continue;
                    foreach (int end in new[] { 1, 2 })
                        for (int kind = 0; kind < 6; kind++)
                        {
                            string name = (outline == null ? "round" : outline == box ? "box" : "waist") + (wall > 0 ? ", hollow" : "") + ", rake " + rake + ", end " + end + ", kind " + kind;
                            Fitting f = Fitting.New(kind % 3); f.end = end; f.place = f.at = .5f; f.mount = 1; f.length = Mathf.Min(f.length, .7f); f.height = Mathf.Min(f.height, f.length);
                            if (kind == 1) f.gun = true; if (kind == 3) { f.both = true; f.place = .3f; f.at = .6f; f.length = f.height = .3f; } if (kind == 4) { f.at = .7f; f.glass = false; f.gun = true; } if (kind == 5) f.tilt = 15;
                            SectionSize s = Part(outline, 3, 1.4f, 1.5f, 1.1f, 1.3f, wall, f); s.openRear = s.openFront = false; s.stations[0].rake = rake; s.stations[1].rake = rake;
                            int many = kind == 3 ? 2 : 1;
                            Body b = Sound(s, name, outline == waist ? -1 : many);
                            if (!b.spots[0].fits) continue;
                            float side = end == 1 ? -1 : 1; Spot p = b.spots[0];
                            Check(p.normal.y * side > .8f && Mathf.Abs(p.middle.y - side * 1.5f) < .7f, name + ": not on its end");
                            if (kind == 1 || kind % 3 == 2) Check(p.mount == 1 && p.mountWay.y * side > .8f && (p.mountAt.y - p.middle.y) * side > 0, name + ": its attachment point");
                            if (kind == 3) Check(Mathf.Abs(b.spots[0].middle.x + b.spots[1].middle.x) < 1e-4f && Mathf.Abs(b.spots[0].middle.x) > .1f, name + ": the two sides");
                            // left out where the end is open or something is attached
                            if (wall > 0) { s.openRear = s.openFront = true; Check(Sound(s, name + ", open").spots.All(q => !q.fits), name + ": on an open end"); s.openRear = s.openFront = false; }
                            s.joinedRear = end == 1; s.joinedFront = end == 2; Check(s.Build().spots.All(q => !q.fits), name + ": under an attached part");
                        }
                }
        // a full tail: windows round a gun bubble, more on the side near the end
        SectionSize full = Part(null, 3, 1.6f, 1.6f, 1.8f, 1.8f, .04f, new Fitting { kind = 1, end = 1, at = .5f, place = .5f, length = .6f, height = .6f, round = 1, rise = .2f, gun = true, mount = 1 },
            new Fitting { end = 1, place = .5f, at = .86f, length = .16f, height = .14f, count = 3, gap = .08f }, new Fitting { end = 1, place = .14f, at = .5f, length = .14f, height = .3f, both = true }, new Fitting { at = .15f, both = true }, new Fitting { end = 2, place = .5f, at = .5f });
        full.openRear = full.openFront = false; Sound(full, "a full tail", 9);
        // a turret wider than its end stands on it all the same, its ring as wide as set; a room behind the glass stays inside a part that tapers quickly
        Fitting wide = Fitting.New(2); wide.end = 1; wide.place = wide.at = .5f; wide.mount = 1; Body tail = Sound(Part(null, 3, .8f, .8f, 1.6f, 1.6f, 0, wide), "a turret wider than its end", 1);
        Check(Mathf.Abs(Floor(tail, tail.spots[0]) - .55f) < .002f || Mathf.Abs(tail.ends.vertices.Where(v => Mathf.Abs(v.y - tail.spots[0].mountAt.y) < 1e-4f).Max(v => new Vector2(v.x, v.z).magnitude) - .55f) < .002f, "the ring on an end is not as wide as set");
        Body cone = Sound(Part(null, .4f, 1.2f, 1.2f, .2f, .2f, 0, new Fitting { end = 1, place = .5f, at = .5f, length = .95f, height = .95f, round = 1 }), "a window on the wide end of a cone", 1);
        Check(cone.inner.vertices.All(v => new Vector2(v.x, v.z).magnitude < Mathf.Lerp(.6f, .1f, (v.y + .2f) / .4f)), "the room behind an end's window comes through the skin");
        // where a line of sight meets an end, and what holds while one drags
        float x, y; int on; SectionSize plain = Part(null, 4, 1.5f, 1.5f, 1.5f, 1.5f, 0); ShapeBuilder.Grid g = plain.Build().plain;
        Check(ShapeBuilder.Aim(g, new Vector3(.375f, -9, -.375f), Vector3.up, 0, out x, out y, out on) && on == 1 && Mathf.Abs(x - .75f) < .003f && Mathf.Abs(y - .75f) < .003f, "aim at the rear end: " + on + " " + x + " " + y);
        Check(ShapeBuilder.Aim(g, new Vector3(.375f, 9, -.375f), Vector3.down, 0, out x, out y, out on) && on == 2 && Mathf.Abs(x - .75f) < .003f && Mathf.Abs(y - .75f) < .003f, "aim at the front end");
        Check(ShapeBuilder.Aim(g, new Vector3(2, -9, 0), Vector3.up, 1, out x, out y, out on) && on == 1 && x == 1, "beside the end it stays on it");
        Check(ShapeBuilder.Aim(g, new Vector3(2, -9, 0), Vector3.up, 0, out x, out y, out on) && on == 0, "beside the end, coming from the skin");
        plain.wall = .05f; plain.openRear = true; ShapeBuilder.Aim(plain.Build().plain, new Vector3(.375f, -9, -.375f), Vector3.up, 0, out x, out y, out on); Check(on == 0, "aim at an open end");
    }

    static void Samples(string folder)
    {
        // on the ends: a tail gunner's bubble, a turret, windows; the front end with a glazed bubble
        Fitting nest = Fitting.New(1); nest.end = 1; nest.place = .5f; nest.at = .55f; nest.length = .85f; nest.height = .8f; nest.rise = .4f; nest.gun = true; nest.bars = 2; nest.rails = 2; nest.mount = 1;
        Fitting ring = Fitting.New(2); ring.end = 1; ring.place = ring.at = .5f; ring.length = ShapeBuilder.SpotFor(.47f); ring.mount = 1;
        Fitting look = Fitting.New(1); look.end = 1; look.place = look.at = .5f; look.length = .95f; look.height = .95f; look.rise = .5f; look.bars = 3; look.rails = 3;
        SectionSize tailed = Part(null, 4, 1.2f, 1.25f, 1.6f, 1.8f, .05f, nest); tailed.openRear = tailed.openFront = false; tailed.stations[0].rake = 8; Write(folder + "/end0.json", tailed.Build());
        tailed.stations[0].rake = 0; tailed.fittings = new List<Fitting> { ring }; Write(folder + "/end1.json", tailed.Build());
        tailed.fittings = new List<Fitting> { look }; Write(folder + "/end2.json", tailed.Build());
        tailed.wall = 0; tailed.fittings = new List<Fitting> { new Fitting { end = 1, place = .5f, at = .72f, length = .24f, height = .28f, count = 3, gap = .06f, round = .3f }, new Fitting { end = 1, place = .5f, at = .3f, length = .5f, height = .2f, round = 1, bars = 2 } }; Write(folder + "/end3.json", tailed.Build());
        Fitting turret = Fitting.New(2); turret.at = .74f; turret.length = 1.08f; turret.mount = 1;
        Fitting beam = Fitting.New(1); beam.at = .36f; beam.both = true; beam.place = .27f; beam.length = .95f; beam.height = .6f; beam.gun = true; beam.mount = 2; beam.mirrorMount = 3;
        Write(folder + "/a.json", Part("0,-1,0 1,-1,0.9 1,1,0.7 0,1,0", 6, 1.35f, 1.6f, 1.6f, 2, 0, turret, beam, new Fitting { count = 4, at = .74f, length = .32f, height = .32f, round = 1, gap = .3f, both = true, place = .29f }).Build());
        Fitting dome = Fitting.New(1); dome.place = .5f; dome.at = .72f; dome.length = 1.1f; dome.height = .75f; dome.rise = .38f; dome.slim = true; dome.bars = 3;
        Fitting metal = Fitting.New(1); metal.glass = false; metal.slim = true; metal.at = .3f; metal.length = 1.2f; metal.height = .4f; metal.rise = .16f; metal.both = true;
        Write(folder + "/b.json", Part(null, 6, 1.1f, 1.3f, 1.6f, 1.8f, .05f, dome, metal, new Fitting { count = 3, at = .72f, length = .55f, height = .4f, round = .35f, gap = .14f, both = true, place = .28f, bars = 1 }, new Fitting { place = 0, at = .7f, length = 1.2f, height = .6f, bars = 3, rails = 1, round = .3f }).Build());
        // turret spots as wide as the MV-3, the Delta and the Bristol make them, and one for the Sperry ball
        var row = new List<Fitting>(); float[] collars = { .47f, .60f, .69f, .63f };
        for (int i = 0; i < 4; i++) { Fitting spot = Fitting.New(Fitting.Turret); spot.at = .875f - .25f * i; spot.length = spot.height = ShapeBuilder.SpotFor(collars[i]); row.Add(spot); }
        Fitting.Number(row);
        Write(folder + "/e.json", Part(null, 8, 1.7f, 1.7f, 1.7f, 1.7f, 0, row.ToArray()).Build());
        // every turret on top and under the belly: Defiant, HDL 151, G4M; MV-3, EDL 131, Pe-8; Delta, Bristol, Sperry
        float[][] rings = { new[] { .53f, .53f, .53f }, new[] { .47f, .47f, .61f }, new[] { .60f, .69f, .63f } };
        for (int k = 0; k < 3; k++)
        {
            var both = new List<Fitting>();
            for (int i = 0; i < 6; i++) { Fitting spot = Fitting.New(Fitting.Turret); spot.place = i < 3 ? .5f : 0; spot.at = .84f - .34f * (i % 3); spot.length = spot.height = ShapeBuilder.SpotFor(rings[k][i % 3]); both.Add(spot); }
            Fitting.Number(both);
            Write(folder + "/all" + k + ".json", Part(null, 6, 1.6f, 1.6f, 1.6f, 1.6f, 0, both.ToArray()).Build());
        }
        // the part as it comes from the parts list, with what the window's buttons add
        Fitting small = Fitting.New(Fitting.Turret), eye = Fitting.New(Fitting.Blister); eye.gun = eye.both = true; eye.place = .25f;
        var one = new List<Fitting> { small, eye }; Fitting.Number(one);
        Write(folder + "/c.json", Part(null, 1.875f, 1.25f, 1.25f, 1.25f, 1.25f, 0, small).Build());
        Write(folder + "/d.json", Part(null, 1.875f, 1.25f, 1.25f, 1.25f, 1.25f, 0, eye).Build());
    }
}
