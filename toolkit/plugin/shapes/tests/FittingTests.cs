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
        foreach (MeshData m in new[] { body.skin, body.glass, body.inner })
        {
            Check(m.vertices.All(v => !float.IsNaN(v.x + v.y + v.z)) && m.normals.All(v => Mathf.Abs(v.magnitude - 1) < 1e-3f), name + ": a broken point or normal");
            Check(m.uv.All(v => !float.IsNaN(v.x + v.y)), name + ": a broken place on the picture");
            // faces of more than a square centimetre that look the other way than their shading. A wild shape has some of its own, without any fitting
            float far; int against = Against(m, body, out far), usual = 0; number++;
            if (against > 0 && number == 1) { SectionSize bare = s; bare.fittings = null; float unused; usual = Against(bare.Build().skin, body, out unused); }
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
        Check(Fitting.Parse(odd.ToString()).ToString() == odd.ToString() && Fitting.Parse(odd + ",9,9").ToString() == odd.ToString(), "a fitting as text");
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
        float at1, at2; SectionSize plain = Part(null, 4, 1.5f, 1.5f, 1.5f, 1.5f, 0);
        Check(ShapeBuilder.Aim(plain.Build().plain, new Vector3(5, 1, 0), Vector3.left, out at1, out at2) && Mathf.Abs(at1 - .25f) < .003f && Mathf.Abs(at2 - .75f) < .003f, "aim at the side: " + at1 + ", " + at2);
        // random parts: whatever does fit is sound
        var random = new System.Random(5); Func<float, float, float> any = (a, b) => a + (b - a) * (float)random.NextDouble();
        for (int i = 0; i < 150; i++)
        {
            var f = new List<Fitting>();
            for (int k = random.Next(1, 5); k > 0; k--) f.Add(new Fitting { kind = random.Next(3), place = any(0, 1), at = any(.05f, .95f), length = any(.1f, 1.3f), height = any(.1f, 1), round = any(0, 1), rise = any(.02f, .4f), count = random.Next(1, 4), gap = any(.06f, .4f), both = random.Next(2) == 0, bars = random.Next(4), rails = random.Next(3), glass = random.Next(3) > 0, slim = random.Next(2) == 0, gun = random.Next(3) == 0, tilt = any(-15, 15) });
            f.ForEach(x => x.Tidy());
            SectionSize s = Part(new[] { null, box, waist }[random.Next(3)], any(2, 8), any(.6f, 2.5f), any(.6f, 2.5f), any(.6f, 2.5f), any(.6f, 2.5f), random.Next(2) == 0 ? 0 : .04f, f.ToArray());
            s.smooth = random.Next(2) == 0;
            if (random.Next(2) == 0) s.stations.Insert(1, new Station { at = any(.3f, .7f), width = any(.6f, 2.5f), height = any(.6f, 2.5f), rake = any(-15, 15), up = any(-.2f, .2f), outline = Outline.Box(any(0, 1)) });
            s.LimitRake(); if (only < 0 || i % 4 == only) Sound(s, "random " + i + " " + Fitting.Join(f));
        }
        if (args.Length > 0) Samples(args[0]);
        Console.WriteLine(failed == 0 ? "fittings: all checks passed (" + ms + " ms while dragging, " + bare + " ms without)" : "fittings: " + failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }

    static void Samples(string folder)
    {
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
