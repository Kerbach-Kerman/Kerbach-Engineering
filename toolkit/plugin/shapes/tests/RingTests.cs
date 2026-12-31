// Checks RingFit.cs outside KSP: the fairing under a turret's ring on all sorts of parts. With a folder name it also writes samples there as .json for fitting_preview.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class RingTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 25) Console.WriteLine("FAILED: " + what); } }

    static SectionSize Part(string outline, float length, float w1, float h1, float w2, float h2)
    {
        Outline o = outline == null ? Outline.Box(1) : Outline.Parse(outline);
        SectionSize s = SectionSize.Simple(length, new Station { width = w1, height = h1, outline = o }, new Station { width = w2, height = h2, outline = o.Clone() });
        s.openRear = s.openFront = true; return s;
    }

    // a turret on a part: where its ring's middle is, which way is up for it and which way ahead
    class Seat
    {
        public Vector3 at, up, side, ahead;
        public Vector3 In(Vector3 p) { p -= at; return new Vector3(Vector3.Dot(p, side), Vector3.Dot(p, up), Vector3.Dot(p, ahead)); }
        public Vector3 Out(Vector3 p) { return at + Way(p); }
        public Vector3 Way(Vector3 p) { return side * p.x + up * p.y + ahead * p.z; }
    }

    static void Faces(MeshData m, Action<Vector3, Vector3, Vector3> each) { for (int i = 0; i < m.triangles.Count; i += 3) each(m.vertices[m.triangles[i]], m.vertices[m.triangles[i + 1]], m.vertices[m.triangles[i + 2]]); }

    // at this place along the part, on the skin found from "from" towards the part's middle; up is the skin's own way there unless given
    static Seat Sit(Body b, float y, Vector3 from, Vector3? up, float higher = 0)
    {
        var skin = new RootSkin(); Faces(b.skin, skin.Add); Faces(b.ends, skin.Add);
        float share; bool outside; Vector3 mid = new Vector3(0, y, 0);
        if (!skin.Meets(mid + from * 5, mid, out share, out outside) || !outside) throw new Exception("no skin there");
        var seat = new Seat { at = Vector3.Lerp(mid + from * 5, mid, share) };
        if (up == null)
        {
            Vector3 along = new Vector3(0, 1, 0), p, q; float s1, s2;
            skin.Meets(mid + along * .05f + from * 5, mid + along * .05f, out s1, out outside); skin.Meets(mid - along * .05f + from * 5, mid - along * .05f, out s2, out outside);
            p = Vector3.Lerp(mid + along * .05f + from * 5, mid + along * .05f, s1); q = Vector3.Lerp(mid - along * .05f + from * 5, mid - along * .05f, s2);
            Vector3 way = (p - q).normalized; up = (from - way * Vector3.Dot(from, way)).normalized;
        }
        seat.up = up.Value.normalized; Vector3 f = new Vector3(0, 1, 0); seat.ahead = (f - seat.up * Vector3.Dot(f, seat.up)).normalized; seat.side = Vector3.Cross(seat.up, seat.ahead);
        seat.at += seat.up * higher; return seat;
    }

    static RootSkin Seen(Body b, Seat s, float ring)
    {
        var skin = new RootSkin(); Action<Vector3, Vector3, Vector3> add = (p, q, r) => skin.Add(s.In(p), s.In(q), s.In(r));
        Faces(b.skin, add); Faces(b.ends, add); return skin;
    }

    static RingFit Fits(string name, Body b, Seat s, float ring, bool wanted = true)
    {
        RootSkin skin = Seen(b, s, ring); RingFit fit = RingFit.To(skin, ring);
        Check((fit != null) == wanted, name + (wanted ? ": no fairing" : ": a fairing where there is nothing under the ring"));
        if (fit == null) return null;
        RingFit again = RingFit.Parse(fit.ToString()); Check(again != null && again.Like(fit), name + ": not the same after saving"); fit = again;
        MeshData m = fit.Build(ring, new Vector4(0, 0, 1, 1), 0);
        Check(m.vertices.All(v => !float.IsNaN(v.x + v.y + v.z)) && m.normals.All(v => Mathf.Abs(v.magnitude - 1) < 1e-3f), name + ": a broken point or normal");
        Check(m.vertices.All(v => new Vector2(v.x, v.z).magnitude <= ring - .0035f), name + ": wider than the ring");
        Check(m.vertices.All(v => v.y <= .0001f), name + ": higher than the ring");
        int inward = 0; Faces(m, (p, q, r) => { Vector3 n = Vector3.Cross(q - p, r - p); if (n.magnitude > 1e-5f && Vector3.Dot(n.normalized, new Vector3((p + q + r).x, 0, (p + q + r).z).normalized) < -.05f) inward++; });
        Check(inward == 0, name + ": " + inward + " faces look inwards");
        // no gap: every place along the foot is under the skin. Cast from above
        float worst = -9; const int fine = 8;
        for (int i = 0; i < RingFit.Round; i++)
            for (int k = 0; k < fine; k++)
            {
                Func<int, Vector3> foot = j => { float a = (j % RingFit.Round) * 2 * Mathf.PI / RingFit.Round; return new Vector3(Mathf.Sin(a) * fit.reach[j % RingFit.Round], fit.foot[j % RingFit.Round], Mathf.Cos(a) * fit.reach[j % RingFit.Round]); };
                Vector3 p = Vector3.Lerp(foot(i), foot(i + 1), k / (float)fine); float share; bool outside;
                if (!skin.Meets(new Vector3(p.x, RingFit.Above, p.z), new Vector3(p.x, -RingFit.Deepest, p.z), out share, out outside)) { worst = 9; continue; }
                if (outside) worst = Mathf.Max(worst, p.y - Mathf.Lerp(RingFit.Above, -RingFit.Deepest, share));
            }
        Check(worst < 0, name + ": the foot stands " + worst.ToString("0.0000") + " m over the skin");
        return fit;
    }

    static int Main(string[] args)
    {
        string box = "0,-1,0 1,-1,0.9 1,1,0.7 0,1,0";
        Vector3 top = new Vector3(0, 0, -1), belly = new Vector3(0, 0, 1);
        Body wide = Part(null, 6, 1.6f, 1.6f, 1.6f, 1.6f).Build(), narrow = Part(null, 6, .9f, .9f, .9f, .9f).Build(), tail = Part(null, 5, .5f, .5f, 1.7f, 1.7f).Build(), square = Part(box, 6, 1.35f, 1.6f, 1.6f, 2).Build();
        foreach (float ring in new[] { .47f, .53f, .60f, .69f })
        {
            Fits("on top " + ring, wide, Sit(wide, 0, top, null), ring); Fits("belly " + ring, wide, Sit(wide, 0, belly, null), ring); Fits("side " + ring, wide, Sit(wide, 0, Vector3.right, null), ring);
            Fits("box " + ring, square, Sit(square, 0, top, null), ring); Fits("box belly " + ring, square, Sit(square, .5f, belly, null), ring);
            Fits("along a tapered tail " + ring, tail, Sit(tail, 0, top, null), ring); Fits("level on a tapered tail " + ring, tail, Sit(tail, 0, top, top), ring); Fits("level under a tapered tail " + ring, tail, Sit(tail, .3f, belly, belly), ring);
            Fits("slanting " + ring, wide, Sit(wide, 0, (top + Vector3.right * .6f).normalized, top), ring); Fits("raised " + ring, wide, Sit(wide, 0, top, null, .3f), ring); Fits("sunk " + ring, wide, Sit(wide, 0, top, null, -.08f), ring);
            Fits("narrow " + ring, narrow, Sit(narrow, 0, top, null), ring); Fits("over the end " + ring, wide, Sit(wide, 3 - .3f, top, null), ring);
        }
        // the B-17's nose (User, 2026-12-31): half the ring under the hull, which ends in a step, half under glass with an open seam exactly in the middle. It made two spikes and a notch
        {
            var nose = new RootSkin(); Action<float, float, Func<float, float, float>, float, float> sheet = (x0, x1, y, z0, z1) =>
            {
                const int n = 12; Func<int, int, Vector3> at = (i, j) => { float x = Mathf.Lerp(x0, x1, i / (float)n), z = Mathf.Lerp(z0, z1, j / (float)n); return new Vector3(x, y(x, z), z); };
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { nose.Add(at(i, j), at(i, j + 1), at(i + 1, j + 1)); nose.Add(at(i, j), at(i + 1, j + 1), at(i + 1, j)); }
            };
            Func<float, float, float> glass = (x, z) => -.24f - .8f * Mathf.Max(0, z - .46f) - .3f * x * x; sheet(-1, 1, (x, z) => -.4f * x * x, -1.5f, .46f); sheet(-1, -.002f, glass, .46f, 1); sheet(.002f, 1, glass, .46f, 1);
            RingFit fit = RingFit.To(nose, .62f); Check(fit != null && fit.reach[0] > .61f, "a seam in the glass draws the fairing in"); if (fit != null) for (int i = 0; i < RingFit.Round; i++)
                { float bend = fit.foot[i] - (fit.foot[(i + 1) % RingFit.Round] + fit.foot[(i + RingFit.Round - 1) % RingFit.Round]) / 2; Check(bend < .013f && fit.foot[i] > -.48f, "a notch or spike in the fairing under a nose of glass, place " + i + ": " + fit.foot[i]); }
        }
        Fits("far above", wide, Sit(wide, 0, top, null, 1.6f), .53f, false);
        // on top and well above, nothing is narrower than need be: a fuselage wider than the ring gets straight sides
        RingFit straight = Fits("straight", wide, Sit(wide, 0, top, null), .47f); Check(straight.reach.Min() > .462f, "the fairing draws in on a wide fuselage: " + straight.reach.Min());
        Check(RingFit.Parse("") == null && RingFit.Parse("1,2;3,4") == null && RingFit.Parse(string.Join(";", new string[64].Select(x => "NaN,1").ToArray())) == null, "nonsense read as a fairing");
        MeshData skirt = RingFit.Skirt(new Vector4(0, 0, 1, 1));
        int down = 0; Faces(skirt, (p, q, r) => { Vector3 n = Vector3.Cross(q - p, r - p); if (n.magnitude > 1e-6f && p.y > .01f && q.y > .01f && r.y > .01f && n.y < 0) down++; }); Check(down == 0, "the skirt has " + down + " faces that look down");
        Check(skirt.vertices.All(v => v.y < .045f && new Vector2(v.x, v.z).magnitude < .624f), "the skirt is too big");
        // clear of the ball and its window's frame at every elevation: points of both in turret axes. Ball .559 round, axis at .12, flat sides .41; frame .584 ahead, .226 in radius
        var sweep = new List<Vector3>();
        for (int e = 0; e <= 90; e += 3)
        {
            float a = e * Mathf.Deg2Rad; Action<float, float, float> put = (x, up, z) => sweep.Add(new Vector3(x, .12f + up * Mathf.Cos(a) + z * Mathf.Sin(a), z * Mathf.Cos(a) - up * Mathf.Sin(a)));
            for (int i = 0; i < 72; i++) { float t = i * Mathf.PI / 36; put(.226f * Mathf.Cos(t), .226f * Mathf.Sin(t), .580f); for (float x = -.41f; x < .42f; x += .041f) { float r = Mathf.Sqrt(.559f * .559f - x * x); put(x, r * Mathf.Cos(t), r * Mathf.Sin(t)); } }
        }
        int hit = 0;
        foreach (Vector3 p in sweep.Where(p => p.y > .012f && p.y < .041f))
        {
            float r = new Vector2(p.x, p.z).magnitude, a = Mathf.Atan2(p.x, p.z); if (a < 0) a += 2 * Mathf.PI; int i = Mathf.RoundToInt(a / (2 * Mathf.PI) * 128) % 128;
            float least = skirt.vertices.Where(v => { float b = Mathf.Atan2(v.x, v.z); if (b < 0) b += 2 * Mathf.PI; return Mathf.RoundToInt(b / (2 * Mathf.PI) * 128) % 128 == i; }).Min(v => new Vector2(v.x, v.z).magnitude);
            if (r > least + .002f) hit++;
        }
        Check(hit == 0, "the ball goes through the skirt at " + hit + " points");
        RootSkin many = Seen(wide, Sit(wide, 0, top, null), .6f); var watch = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 5; i++) RingFit.To(many, .6f); float ms = watch.ElapsedMilliseconds / 5f;
        if (args.Length > 0) Samples(args[0], wide, tail, narrow);
        Console.WriteLine(failed == 0 ? "turret fairings: all checks passed (" + ms + " ms a fit)" : "turret fairings: " + failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }

    // ---- samples for fitting_preview.py: the part, and beside it what the turrets add, each with its picture
    static string Num(float f) { return f.ToString("0.#####", CultureInfo.InvariantCulture); }
    static string Mesh(MeshData m, string more = "")
    {
        Func<IEnumerable<Vector3>, string> v3 = a => "[" + string.Join(",", a.Select(v => "[" + Num(v.x) + "," + Num(v.y) + "," + Num(v.z) + "]").ToArray()) + "]";
        var t = new List<string>(); for (int i = 0; i < m.triangles.Count; i += 3) t.Add("[" + m.triangles[i] + "," + m.triangles[i + 1] + "," + m.triangles[i + 2] + "]");
        return "{\"verts\":" + v3(m.vertices) + ",\"normals\":" + v3(m.normals) + ",\"uv\":[" + string.Join(",", m.uv.Select(v => "[" + Num(v.x) + "," + Num(v.y) + "]").ToArray()) + "],\"tris\":[" + string.Join(",", t.ToArray()) + "]" + more + "}";
    }

    static void Samples(string folder, Body wide, Body tail, Body narrow)
    {
        Vector3 top = new Vector3(0, 0, -1), belly = new Vector3(0, 0, 1);
        Vector4 domes = new Vector4(12 / 4096f, 1 - 2028 / 2048f, 912 / 4096f, 1 - 1908 / 2048f), balls = new Vector4(12 / 2048f, 1 - 472 / 2048f, 462 / 2048f, 1 - 402 / 2048f);
        Action<string, Body, Seat[], float[]> write = (name, b, seats, rings) =>
        {
            var extra = new List<string>();
            for (int i = 0; i < seats.Length; i++)
            {
                bool ball = rings[i] == .63f; Seat s = seats[i]; RingFit fit = RingFit.To(Seen(b, s, rings[i]), rings[i]); if (fit == null) continue;
                string picture = ",\"image\":\"Parts/" + (ball ? "kerbach_turrets.png" : "kerbach_domes.png") + "\"";
                Func<MeshData, bool, MeshData> placed = (m, turned) =>
                {
                    MeshData c = m.Copy(); Func<Vector3, Vector3> t = v => turned ? new Vector3(-v.x, v.y, -v.z) : v;      // the yaw transform looks the other way
                    for (int k = 0; k < c.vertices.Count; k++) { c.vertices[k] = s.Out(t(c.vertices[k])); c.normals[k] = s.Way(t(c.normals[k])); }
                    return c;
                };
                extra.Add(Mesh(placed(fit.Build(rings[i], ball ? balls : domes, ball ? .62f : 0), false), picture)); if (ball) extra.Add(Mesh(placed(RingFit.Skirt(balls), true), picture));
            }
            File.WriteAllText(folder + "/" + name + ".json", "{\"Skin\":" + Mesh(b.skin) + ",\"Ends\":" + Mesh(b.ends) + ",\"Glass\":" + Mesh(b.glass) + ",\"Inner\":" + Mesh(b.inner) + ",\"extra\":[" + string.Join(",", extra.ToArray())
                + "],\"mounts\":[" + string.Join(",", seats.Select(s => "[" + string.Join(",", new[] { s.at.x, s.at.y, s.at.z, s.up.x, s.up.y, s.up.z }.Select(Num).ToArray()) + "]").ToArray()) + "]}");
        };
        write("top", wide, new[] { Sit(wide, 1.6f, top, null), Sit(wide, -.2f, top, null), Sit(wide, -1.9f, top, null) }, new[] { .53f, .60f, .63f });
        write("belly", wide, new[] { Sit(wide, 1.6f, belly, null), Sit(wide, -.2f, belly, null), Sit(wide, -1.9f, belly, null) }, new[] { .53f, .60f, .63f });
        write("slope", tail, new[] { Sit(tail, 1.0f, top, top), Sit(tail, -.6f, top, top) }, new[] { .53f, .47f });
        write("narrow", narrow, new[] { Sit(narrow, 1.5f, top, null), Sit(narrow, -.6f, top, null) }, new[] { .69f, .53f });
    }
}
