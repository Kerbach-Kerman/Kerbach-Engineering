// Checks ShapeBuilder outside KSP. With a file name it also writes the default section for shape_part.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class ShapeTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 20) Console.WriteLine("FAILED: " + what); } }
    static void Near(double value, double wanted, double share, string what) { Check(Math.Abs(value - wanted) <= share * Math.Abs(wanted), what + ": " + value + " instead of " + wanted); }

    static SectionSize Size(float l, float fw, float fh, float fr, float rw, float rh, float rr)
    {
        return new SectionSize { length = l, frontWidth = fw, frontHeight = fh, front = Outline.Box(fr), rearWidth = rw, rearHeight = rh, rear = Outline.Box(rr) };
    }

    static string Key(Vector3 v) { return (v.x + 0f).ToString("R") + "," + (v.y + 0f).ToString("R") + "," + (v.z + 0f).ToString("R"); }      // + 0 turns -0 into 0

    static void Sound(SectionSize size, string name, bool skinToo = true)
    {
        Body body = size.Build();
        foreach (MeshData m in new[] { body.skin, body.ends })
        {
            Check(m.vertices.Count == m.normals.Count && m.vertices.Count == m.uv.Count && m.vertices.Count == m.tangents.Count, name + ": arrays of different length");
            for (int i = 0; i < m.vertices.Count; i++)
            {
                Check(!float.IsNaN(m.vertices[i].sqrMagnitude + m.uv[i].sqrMagnitude + m.tangents[i].sqrMagnitude), name + ": not a number");
                Check(Math.Abs(m.normals[i].magnitude - 1) < 1e-3, name + ": normal is not of length 1");
                Check(Math.Abs(new Vector3(m.tangents[i].x, m.tangents[i].y, m.tangents[i].z).magnitude - 1) < 1e-3, name + ": tangent is not of length 1");
            }
            for (int i = 0; i < m.triangles.Count; i += 3)
            {
                int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
                Vector3 face = Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]);
                Vector3 n = m.normals[a] + m.normals[b] + m.normals[c];
                // seen along the axis for the skin: a very short section between very different outlines lies almost flat, and there
                // the lengthwise part of a normal changes sign from one corner of a face to the next
                if (m == body.skin) { face.y = 0; n.y = 0; }
                float shortest = Math.Min((m.vertices[a] - m.vertices[b]).magnitude, Math.Min((m.vertices[b] - m.vertices[c]).magnitude, (m.vertices[c] - m.vertices[a]).magnitude));
                float longest = Math.Max((m.vertices[a] - m.vertices[b]).magnitude, Math.Max((m.vertices[b] - m.vertices[c]).magnitude, (m.vertices[c] - m.vertices[a]).magnitude));
                if (face.magnitude < 1e-7f || m == body.skin && (!skinToo || shortest < .02f * longest)) continue;               // a sliver in a nearly sharp corner
                // at a knife edge the corners of a face disagree, so a face is wrong only if it looks away from all three of them
                Vector3 na = m.normals[a], nb = m.normals[b], nc = m.normals[c];
                if (m == body.skin) { na.y = 0; nb.y = 0; nc.y = 0; }
                bool good = m == body.skin ? Vector3.Dot(face, na) > 0 || Vector3.Dot(face, nb) > 0 || Vector3.Dot(face, nc) > 0 : Vector3.Dot(face, n) > 0;
                Check(good, (m == body.skin ? "SKIN " : "END ") + name + ": a face looks inwards");
            }
        }
        var edges = new Dictionary<string, int>();                  // closed: every edge is used once in each direction
        foreach (MeshData m in new[] { body.skin, body.ends })
            for (int i = 0; i < m.triangles.Count; i += 3)
                for (int k = 0; k < 3; k++)
                {
                    string p = Key(m.vertices[m.triangles[i + k]]), q = Key(m.vertices[m.triangles[i + (k + 1) % 3]]);
                    if (p == q) continue;
                    bool forward = string.CompareOrdinal(p, q) < 0;
                    string e = forward ? p + "|" + q : q + "|" + p;
                    int n; edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
                }
        Check(edges.Values.All(n => n == 0), name + ": the skin has gaps");
        edges.Clear();
        float hullVolume = 0;
        for (int i = 0; i < body.hull.triangles.Count; i += 3)
        {
            for (int k = 0; k < 3; k++)
            {
                string p = Key(body.hull.vertices[body.hull.triangles[i + k]]), q = Key(body.hull.vertices[body.hull.triangles[i + (k + 1) % 3]]);
                bool forward = string.CompareOrdinal(p, q) < 0;
                string e = forward ? p + "|" + q : q + "|" + p;
                int n; edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
            }
            hullVolume += Vector3.Dot(body.hull.vertices[body.hull.triangles[i]], Vector3.Cross(body.hull.vertices[body.hull.triangles[i + 1]], body.hull.vertices[body.hull.triangles[i + 2]])) / 6;
        }
        Check(edges.Values.All(n => n == 0), name + ": the collision shape has gaps");
        Near(hullVolume, body.volume, name.StartsWith("drawn") ? 8e-2 : 1e-3, name + ": volume of the collision shape");
        Check(body.hull.vertices.Count <= 255, name + ": too many points for a collision shape");
        Check(body.volume > 0 && body.skinArea > 0, name + ": no volume");
        int last = body.skin.uv.Count - 1, count = body.skin.uv.Count / 5;
        Check(Math.Abs(body.skin.uv[count - 1].x - Math.Round(body.skin.uv[count - 1].x)) < 1e-4 && Math.Abs(body.skin.uv[last].y - Math.Round(body.skin.uv[last].y)) < 1e-4, name + ": the picture doesn't close");
    }

    static Outline Drawn(System.Random random, Func<float, float, float> pick)
    {
        int n = 1 + random.Next(Outline.MaxPoints - 2);
        var o = new Outline().Add(0, random.Next(3) == 0 ? pick(-1, -.6f) : -1, random.Next(3) == 0 ? pick(0, 1) : 0);
        for (int i = 0; i < n; i++) o.Add(pick(.15f, 1), Mathf.Lerp(-1, 1, (i + pick(.1f, .9f)) / n), random.Next(3) == 0 ? 0 : pick(0, 1));
        o.Add(0, random.Next(3) == 0 ? pick(.6f, 1) : 1, random.Next(3) == 0 ? pick(0, 1) : 0);
        o = Outline.Parse(o.ToString());
        return o.Crosses(1, 1) || o.Crosses(10, 1) || o.Crosses(1, 10) ? Drawn(random, pick) : o;
    }

    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return (p - (a + ab * t)).magnitude;
    }

    // an outline without hollows: corners on an ellipse, some rounded
    static Outline Hull(System.Random random, Func<float, float, float> pick)
    {
        int n = 1 + random.Next(6);
        var o = new Outline().Add(0, -1, 0);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * (i + pick(.2f, .8f)) / n;
            o.Add(Mathf.Sin(a), -Mathf.Cos(a), random.Next(2) == 0 ? 0 : pick(0, 1));
        }
        return Outline.Parse(o.Add(0, 1, 0).ToString());
    }

    static int Main(string[] args)
    {
        Body b = Size(2, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build();
        Near(b.volume, Math.PI * .625 * .625 * 2, .01, "volume of a cylinder"); Near(b.skinArea, Math.PI * 1.25 * 2, .01, "skin of a cylinder");
        Check(b.skinCentre.magnitude < 1e-4, "centre of a cylinder");
        b = Size(3, 2, 1, 0, 2, 1, 0).Build();
        Near(b.volume, 6, 1e-4, "volume of a box"); Near(b.skinArea, 18, 1e-4, "skin of a box");
        b = Size(3, 1, 1, 1, 2, 2, 1).Build();
        Near(b.volume, Math.PI * 3 / 3 * (1 + .5 + .25), .01, "volume of a cone section"); Check(b.skinCentre.y < -.1f, "a cone's weight sits at its wide end");
        Near(b.skinArea, Math.PI * 1.5 * Math.Sqrt(9 + .25), .01, "skin of a cone section");

        foreach (float r in new[] { 0f, .05f, .5f, 1f }) foreach (float q in new[] { 0f, .5f, 1f }) Sound(Size(1.5f, 1, 1.6f, r, 1.2f, .9f, q), "roundness " + r + " to " + q);
        var random = new System.Random(1);
        Func<float, float, float> pick = (lo, hi) => lo + (hi - lo) * (float)random.NextDouble();
        for (int i = 0; i < 1500; i++)
        {
            SectionSize s = Size(pick(.1f, 15), pick(.1f, 10), pick(.1f, 10), random.Next(21) / 20f, pick(.1f, 10), pick(.1f, 10), random.Next(21) / 20f), t = Size(pick(.1f, 15), pick(.1f, 10), pick(.1f, 10), 1, pick(.1f, 10), pick(.1f, 10), 1);
            Sound(s, "random " + i);
            var at = new Vector3(0, pick(-.5f, .5f) * s.length, 0); at.x = Mathf.Lerp(s.rearWidth, s.frontWidth, at.y / s.length + .5f) / 2;
            Vector3 to = s.Move(at, t);
            Near(to.x, Mathf.Lerp(t.rearWidth, t.frontWidth, to.y / t.length + .5f) / 2, 1e-3, "an attached part leaves the skin");
            Check((t.Move(to, s) - at).magnitude < 1e-2, "an attached part doesn't come back");
        }
        // drawn outlines: random corners down the right side, some hollow, with random roundings
        for (int i = 0; i < 1500; i++)
        {
            SectionSize s = Size(pick(.1f, 15), pick(.1f, 10), pick(.1f, 10), 1, pick(.1f, 10), pick(.1f, 10), random.Next(3) / 2f);
            s.front = Drawn(random, pick);
            if (i % 3 == 0) s.rear = Drawn(random, pick); else if (i % 3 == 1) s.rear = s.front;
            Outline back = Outline.Parse(s.front.ToString());
            Check(back != null && back.ToString() == s.front.ToString(), "an outline changes when saved and loaded: " + s.front);
            // two very different drawn outlines can cross each other on the way from one to the other: there the skin is only checked for gaps
            Sound(s, "drawn " + i + " " + s.front + " / " + s.rear, i % 3 == 1);
        }
        // matching another part: the outline found from points on a shape is that shape again
        for (int i = 0; i < 300; i++)
        {
            float w = pick(.3f, 6), h = pick(.3f, 6); bool box = i % 2 == 0;
            Outline shape = box ? Outline.Box(random.Next(21) / 20f) : Hull(random, pick);
            var line = new List<Vector2>(); var cloud = new List<Vector2>();
            shape.Trace(w, h, line, new List<bool>(), new List<float>());
            foreach (Vector2 p in line) { cloud.Add(random.Next(2) == 0 ? p : new Vector2(-p.x, p.y)); cloud.Add(p * pick(0, 1)); }      // and points inside, which must not matter
            float fw, fh;
            Outline found = Outline.Fit(cloud, out fw, out fh);
            Check(found != null && !found.Crosses(fw, fh), "no outline found for " + shape);
            if (found == null) continue;
            Near(fw, 2 * line.Max(p => p.x), 1e-3, "width of a matched outline"); Near(fh, 2 * line.Max(p => Math.Abs(p.y)), 1e-3, "height of a matched outline");
            var back = new List<Vector2>();
            found.Trace(fw, fh, back, new List<bool>(), new List<float>());
            float miss = 0;
            foreach (Vector2 p in line) { float near = float.MaxValue; for (int k = 0; k < back.Count - 1; k++) near = Math.Min(near, Segment(p, back[k], back[k + 1])); miss = Math.Max(miss, near); }
            Check(miss < .03f * Math.Max(w, h), "a matched outline is " + miss + " m off on " + w + " x " + h + ": " + shape + " became " + found);
            if (box) Check(found.points.Count == 4, "a rounded box is not matched as one: " + shape + " became " + found);
        }
        float none; Check(Outline.Fit(new List<Vector2>(), out none, out none) == null, "an outline from nothing");
        Check(Outline.Parse("") == null && Outline.Parse("1,2;3") == null && Outline.Parse("0,-1,0;0,1,0") == null, "a broken outline is accepted");
        // file name: writes the section a new part starts as; with length, front width, height, roundness, rear width, height, roundness: that one
        Func<int, float> arg = i => float.Parse(args[i], CultureInfo.InvariantCulture);
        if (args.Length == 10)          // and two drawn outlines, front and rear
        {
            SectionSize drawn = Size(arg(1), arg(2), arg(3), arg(4), arg(5), arg(6), arg(7));
            drawn.front = Outline.Parse(args[8]); drawn.rear = Outline.Parse(args[9]);
            Check(drawn.front != null && drawn.rear != null && !drawn.front.Crosses(drawn.frontWidth, drawn.frontHeight) && !drawn.rear.Crosses(drawn.rearWidth, drawn.rearHeight), "not a proper outline");
            Sound(drawn, "the outlines given");
            File.WriteAllText(args[0], Json(drawn.Build()));
        }
        else if (args.Length == 8) File.WriteAllText(args[0], Json(Size(arg(1), arg(2), arg(3), arg(4), arg(5), arg(6), arg(7)).Build()));
        else if (args.Length > 0) File.WriteAllText(args[0], Json(Size(1.875f, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build()));
        b = Size(1.875f, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build();
        Console.WriteLine("default section: skin " + b.skinArea + " m2, " + b.skin.triangles.Count / 3 + " + " + b.ends.triangles.Count / 3 + " triangles, " + b.hull.vertices.Count + " hull points");
        Console.WriteLine(failed == 0 ? "all checks passed" : failed + " checks FAILED");
        return failed == 0 ? 0 : 1;
    }

    static string List(IEnumerable<float[]> rows) { return "[" + string.Join(",", rows.Select(r => "[" + string.Join(",", r.Select(f => f.ToString("R", CultureInfo.InvariantCulture)).ToArray()) + "]").ToArray()) + "]"; }
    static string Json(MeshData m)
    {
        return "{\"verts\":" + List(m.vertices.Select(v => new[] { v.x, v.y, v.z })) + ",\"normals\":" + List(m.normals.Select(v => new[] { v.x, v.y, v.z }))
             + ",\"tangents\":" + List(m.tangents.Select(v => new[] { v.x, v.y, v.z, v.w })) + ",\"uv\":" + List(m.uv.Select(v => new[] { v.x, v.y }))
             + ",\"tris\":[" + string.Join(",", Enumerable.Range(0, m.triangles.Count / 3).Select(i => "[" + m.triangles[3 * i] + "," + m.triangles[3 * i + 1] + "," + m.triangles[3 * i + 2] + "]").ToArray()) + "]}";
    }
    static string Json(Body b) { return "{\"Skin\":" + Json(b.skin) + ",\"Ends\":" + Json(b.ends) + ",\"Hull\":" + Json(b.hull) + "}"; }
}
