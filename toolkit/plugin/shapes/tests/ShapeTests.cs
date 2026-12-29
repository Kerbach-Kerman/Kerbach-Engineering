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

    // one corner moved in metres: it gets there, and no other corner moves, also when the outline has to grow
    static void Corners()
    {
        var from = new Station { width = 2, height = 1, outline = Outline.Box(.5f) };
        foreach (Vector2 to in new[] { new Vector2(.4f, -.3f), new Vector2(1.7f, -.3f), new Vector2(.4f, -1.2f), new Vector2(3, 2) })
            for (int k = 0; k < 4; k++)
            {
                Station s = Station.Parse(from.WithCorners(new[] { k }, new[] { to }).ToString());
                for (int i = 0; i < 4; i++)
                {
                    Vector2 q = s.outline.points[i], old = from.outline.points[i], want = i == k ? new Vector2(k == 0 || k == 3 ? 0 : to.x, to.y) : new Vector2(old.x, old.y / 2);
                    Check((new Vector2(q.x * s.width / 2, q.y * s.height / 2) - want).magnitude < 1e-4f && s.width == 2 && s.height == 1, "corner " + i + " when corner " + k + " moves");
                }
            }
        Station far = from.WithCorners(new[] { 1, 2 }, new[] { new Vector2(3, -2), new Vector2(1, 1.5f) });
        Check(Mathf.Abs(far.Wide - 3) + Mathf.Abs(far.Reach(-1) - 2) + Mathf.Abs(far.Reach(1) - 1.5f) + Mathf.Abs(far.Tall - 2) < 1e-4f, "how far corners beyond the width and height reach");
        far.width = 15; far.height = .01f; far.LimitSize();
        Check(far.Wide < Station.Most + .001f && far.Tall < Station.Most + .001f && far.height >= .05f, "limits of a size whose corners lie beyond it");
        // two that lean towards each other must not touch, however far their corners reach
        var lean = SectionSize.Simple(1, new Station { width = 1, height = 1, rake = 60, outline = Outline.Parse("0,-3,0 1,-1,0 1,1,0 0,1,0") }, new Station { width = 1, height = 1, rake = -60, outline = Outline.Parse("0,-3,0 1,-1,0 1,1,0 0,1,0") });
        lean.LimitRake();
        Check(1 - 1.5f * (Mathf.Tan(lean.Rear.rake * Mathf.Deg2Rad) - Mathf.Tan(lean.Front.rake * Mathf.Deg2Rad)) > SectionSize.Apart - .001f, "leaning ends with corners beyond the height meet");
        Check(from.ToString() == new Station { width = 2, height = 1, outline = Outline.Box(.5f) }.ToString(), "moving a corner leaves the first station as it was");
    }

    // the game makes every collision shape convex: just outside a hollow in the skin there must still be nothing
    static void Hollows()
    {
        // User's: two lobes and a waist; a hollow back; a cross; a circle, which has none
        string[] shapes = { "0,-1,0 1,-0.55,1 0.35,0,1 1,0.55,1 0,1,0", "0,-0.4,1 0.6,-1,0.5 1,0,1 0,1,0", "0,-1,0 0.3,-1,0 0.3,-0.3,0 1,-0.3,0 1,0.3,0 0.3,0.3,0 0.3,1,0 0,1,0", "0,-1,0 1,-1,1 1,1,1 0,1,0" };
        for (int s = 0; s < shapes.Length; s++)
            foreach (bool smooth in new[] { false, true })
            {
                var size = SectionSize.Simple(4, new Station { width = 1.4f, height = 4, outline = Outline.Parse(shapes[s]) }, new Station { width = 1.2f, height = 3.6f, outline = Outline.Parse(shapes[s]) });
                if (smooth) { size.smooth = true; size.stations.Insert(1, new Station { at = .5f, width = .7f, height = 2, outline = Outline.Parse(shapes[s]) }); }
                Body body = size.Build();
                float worst = 0;
                for (int i = 0; i < body.skin.triangles.Count; i += 3)
                {
                    Vector3 a = body.skin.vertices[body.skin.triangles[i]], b = body.skin.vertices[body.skin.triangles[i + 1]], c = body.skin.vertices[body.skin.triangles[i + 2]], n = Vector3.Cross(b - a, c - a);
                    if (n.magnitude < 1e-3f) continue;
                    n = n.normalized;
                    for (float beyond = .01f; beyond < .5f; beyond += .01f)
                        if (body.hulls.Any(h => Holds(h, (a + b + c) / 3 + n * beyond, n))) worst = Mathf.Max(worst, beyond); else break;
                }
                if (Environment.GetEnvironmentVariable("SHAPE_DEBUG") != null) Console.WriteLine("hollow " + s + (smooth ? " smooth" : "") + ": " + body.hulls.Count + " pieces, stands out " + worst);
                Check(worst <= .045f, "hollow shape " + s + (smooth ? " smooth" : "") + ": the collision shape stands out " + worst + " m");
                if (s == 3 && !smooth) Check(body.hulls.Count == 1, "a round part has one collision shape");
            }
    }

    // parts that are open inside: closed walls of the right thickness, and collision shapes that leave the inside free
    static void Tubes(Func<int, bool> mine)
    {
        foreach (bool smooth in new[] { false, true })
        {
            var tube = SectionSize.Simple(3, new Station { width = 1.2f, height = 1.2f, outline = Outline.Box(1) }, new Station { width = 1.2f, height = 1.2f, outline = Outline.Box(1) });
            if (smooth) { tube.smooth = true; tube.stations.Insert(1, new Station { at = .5f, width = 2, height = 1.6f, outline = Outline.Box(1) }); }
            Body full = tube.Build();
            tube.wall = .1f; tube.openRear = tube.openFront = true;
            Body body = tube.Build();
            Closed(body, "tube", 1e-2);
            if (!smooth) Near(body.inside, Math.PI * (.36 - .25) * 3, .02, "volume of the tube's wall");
            Check(body.skinArea == full.skinArea && (body.skinCentre - full.skinCentre).magnitude < 1e-5f, "a hollow part weighs what its outer skin does");
            for (float y = -1.4f; y < 1.5f; y += .2f)
                foreach (Vector3 p in new[] { new Vector3(0, y, 0), new Vector3(.4f, y, 0), new Vector3(0, y, -.4f), new Vector3(-.3f, y, .3f) })
                    Check(!body.hulls.Any(h => Holds(h, p, Vector3.right)), "the inside of the tube is not free at " + p);
            if (Environment.GetEnvironmentVariable("SHAPE_DEBUG") != null) Console.WriteLine("tube" + (smooth ? " smooth" : "") + ": " + body.hulls.Count + " pieces");
            tube.openRear = false;
            Body cup = tube.Build();
            Closed(cup, "cup", 1);
            for (int i = 0; i < cup.ends.vertices.Count; i++)
                Check(cup.ends.normals[i].y < 0 || cup.ends.vertices[i].y > -1.485f, "the inside of a closed end lies in the joint, where it flickers with the next part");
            Check(cup.hulls.Any(h => Holds(h, new Vector3(0, -1.49f, 0), Vector3.up)) && !cup.hulls.Any(h => Holds(h, new Vector3(0, 1.45f, 0), Vector3.up)), "the cup is closed behind and open in front");
        }
        var random = new System.Random(5);
        Func<float, float, float> pick = (a, b) => a + (float)random.NextDouble() * (b - a);
        for (int i = 0; i < 200; i++)
        {
            var s = SectionSize.Simple(pick(.3f, 8), new Station { width = pick(.2f, 3), height = pick(.2f, 3), rake = pick(-20, 20), outline = Drawn(random, pick) }, new Station { width = pick(.2f, 3), height = pick(.2f, 3), up = pick(-.5f, .5f), outline = i % 2 == 0 ? Drawn(random, pick) : Outline.Box(pick(0, 1)) });
            if (i % 3 == 0) { s.smooth = true; s.stations.Insert(1, new Station { at = pick(.3f, .7f), width = pick(.2f, 3), height = pick(.2f, 3), outline = Outline.Box(pick(0, 1)) }); }
            s.LimitRake();
            s.wall = pick(.01f, .4f); s.openRear = random.Next(3) > 0; s.openFront = random.Next(3) > 0;
            if (mine(i)) Closed(s.Build(), "hollow " + i + " wall " + s.wall, s.openRear && s.openFront ? .35 : 1);
        }
    }

    static void Closed(Body body, string name, double share)
    {
        var edges = new Dictionary<string, int>();
        foreach (MeshData m in new[] { body.skin, body.ends }) Edges(m, edges);
        Check(edges.Values.All(n => n == 0), name + ": the skin has gaps");
        float volume = 0;
        foreach (MeshData hull in body.hulls)
        {
            edges.Clear(); Edges(hull, edges);
            Check(edges.Values.All(n => n == 0), name + ": a collision shape has gaps");
            Check(hull.vertices.Count <= 255, name + ": too many points for a collision shape");
            for (int i = 0; i < hull.triangles.Count; i += 3) volume += Vector3.Dot(hull.vertices[hull.triangles[i]], Vector3.Cross(hull.vertices[hull.triangles[i + 1]], hull.vertices[hull.triangles[i + 2]])) / 6;
        }
        Check(body.skin.vertices.Concat(body.ends.vertices).All(v => !float.IsNaN(v.x + v.y + v.z)) && body.skin.normals.Concat(body.ends.normals).All(v => Mathf.Abs(v.magnitude - 1) < 1e-3f), name + ": a broken point or normal");
        Check(body.inside > 0, name + ": no volume");
        if (share < 1) Near(volume, body.inside, share, name + ": volume of the collision shapes");
        Check(body.hulls.Count > 0 && body.hulls.Count < 130, name + ": " + body.hulls.Count + " collision shapes");
    }

    static void Edges(MeshData m, Dictionary<string, int> edges)
    {
        for (int i = 0; i < m.triangles.Count; i += 3)
            for (int k = 0; k < 3; k++)
            {
                string p = Key(m.vertices[m.triangles[i + k]]), q = Key(m.vertices[m.triangles[i + (k + 1) % 3]]);
                if (p == q) continue;
                bool forward = string.CompareOrdinal(p, q) < 0;
                string e = forward ? p + "|" + q : q + "|" + p;
                int n; edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
            }
    }

    // is a point inside the convex shape round a mesh's corners? Tried with many directions that could part them, half of them close to the skin's own
    static bool Holds(MeshData mesh, Vector3 p, Vector3 n)
    {
        Vector3 u = Vector3.Cross(n, Mathf.Abs(n.y) < .9f ? Vector3.up : Vector3.right).normalized, v = Vector3.Cross(n, u);
        for (int i = 0; i < 800; i++)
        {
            float r = 3f * Mathf.Pow(i / 400f, 3), a = i * 2.39996f, level = 1 - (i - 399.5f) / 200, wide = Mathf.Sqrt(Mathf.Max(0, 1 - level * level));
            Vector3 way = i < 400 ? n + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r : new Vector3(wide * Mathf.Cos(a), level, wide * Mathf.Sin(a));
            float here = Vector3.Dot(way, p); bool parted = true;
            foreach (Vector3 q in mesh.vertices) if (Vector3.Dot(way, q) >= here) { parted = false; break; }
            if (parted) return false;
        }
        return true;
    }

    static SectionSize Size(float l, float fw, float fh, float fr, float rw, float rh, float rr)
    {
        return SectionSize.Simple(l, new Station { width = rw, height = rh, outline = Outline.Box(rr) }, new Station { width = fw, height = fh, outline = Outline.Box(fr) });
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
                // (raked outlines are looked at as they stand first: there a steep skin can face inwards as seen along the axis, and be right)
                bool flat = m == body.skin && size.stations.All(k => k.rake == 0);
                if (flat) { face.y = 0; n.y = 0; }
                float shortest = Math.Min((m.vertices[a] - m.vertices[b]).magnitude, Math.Min((m.vertices[b] - m.vertices[c]).magnitude, (m.vertices[c] - m.vertices[a]).magnitude));
                float longest = Math.Max((m.vertices[a] - m.vertices[b]).magnitude, Math.Max((m.vertices[b] - m.vertices[c]).magnitude, (m.vertices[c] - m.vertices[a]).magnitude));
                if (face.magnitude < 1e-7f || m == body.skin && (!skinToo || shortest < .02f * longest)) continue;               // a sliver in a nearly sharp corner
                // at a knife edge the corners of a face disagree, so a face is wrong only if it looks away from all three of them
                Vector3 na = m.normals[a], nb = m.normals[b], nc = m.normals[c];
                if (flat) { na.y = 0; nb.y = 0; nc.y = 0; }
                bool good = m == body.skin ? Vector3.Dot(face, na) > 0 || Vector3.Dot(face, nb) > 0 || Vector3.Dot(face, nc) > 0 : Vector3.Dot(face, n) > 0;
                if (!good && m == body.skin && !flat)       // raked: right as it stands, or as seen along the axis
                {
                    face.y = 0; na.y = 0; nb.y = 0; nc.y = 0;
                    // (a stretch that lies almost flat across the part, between very different outlines close together, is not judged)
                    good = Vector3.Dot(face, na) > 0 || Vector3.Dot(face, nb) > 0 || Vector3.Dot(face, nc) > 0 || Math.Max(na.magnitude, Math.Max(nb.magnitude, nc.magnitude)) < .25f;
                }
                Check(good, (m == body.skin ? "SKIN " : "END ") + name + ": a face looks inwards" + (Environment.GetEnvironmentVariable("SHAPE_DEBUG") == null ? "" : " at " + m.vertices[a].ToString("F3") + m.vertices[b].ToString("F3") + m.vertices[c].ToString("F3") + " normals " + na + nb + nc + " " + string.Join("|", size.stations.Select(k => k.ToString()).ToArray())));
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
        float hullVolume = 0;
        foreach (MeshData hull in body.hulls)
        {
            edges.Clear();
            for (int i = 0; i < hull.triangles.Count; i += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    string p = Key(hull.vertices[hull.triangles[i + k]]), q = Key(hull.vertices[hull.triangles[i + (k + 1) % 3]]);
                    if (p == q) continue;
                    bool forward = string.CompareOrdinal(p, q) < 0;
                    string e = forward ? p + "|" + q : q + "|" + p;
                    int n; edges.TryGetValue(e, out n); edges[e] = n + (forward ? 1 : -1);
                }
                hullVolume += Vector3.Dot(hull.vertices[hull.triangles[i]], Vector3.Cross(hull.vertices[hull.triangles[i + 1]], hull.vertices[hull.triangles[i + 2]])) / 6;
            }
            Check(edges.Values.All(n => n == 0), name + ": a collision shape has gaps");
            Check(hull.vertices.Count <= 255, name + ": too many points for a collision shape");
        }
        Check(body.hulls.Count >= size.stations.Count - 1 && body.hulls.Count <= 64, name + ": " + body.hulls.Count + " collision shapes");
        Near(hullVolume, body.volume, size.smooth ? .2 : name.StartsWith("drawn") ? .15 : name.StartsWith("cuts") ? 8e-2 : 1e-3, name + ": volume of the collision shapes");
        Check(body.volume > 0 && body.skinArea > 0, name + ": no volume");
        int last = body.skin.uv.Count - 1, count = body.skin.uv.Count / ((size.stations.Count - 1) * ((size.smooth && size.stations.Count > 2 ? 6 : 4) + 1));
        Check(Math.Abs(body.skin.uv[count - 1].x - Math.Round(body.skin.uv[count - 1].x)) < 1e-4 && Math.Abs(body.skin.uv[last].y - Math.Round(body.skin.uv[last].y)) < 1e-4, name + ": the picture doesn't close");
    }

    // corners beyond the width and height are nothing new to the builder: the shape is the same as one that is so much larger, with its corners inside
    static void Beyond()
    {
        var random = new System.Random(9);
        Func<float, float, float> pick = (a, b) => a + (float)random.NextDouble() * (b - a);
        for (int i = 0; i < 60; i++)
        {
            var inside = SectionSize.Simple(pick(1, 6), new Station { width = pick(1, 3), height = pick(1, 3), rake = pick(-20, 20), outline = Drawn(random, pick) }, new Station { width = pick(1, 3), height = pick(1, 3), up = pick(-.5f, .5f), outline = Drawn(random, pick) });
            // full to the edge, so that both know how far they reach
            foreach (Station s in inside.stations) { float x = s.outline.points.Max(p => p.x), y = s.outline.points.Max(p => Mathf.Abs(p.y)); s.outline.points = s.outline.points.Select(p => new Vector2(p.x / x, p.y / y)).ToList(); }
            var beyond = SectionSize.Simple(inside.length, inside.Rear.Clone(), inside.Front.Clone());
            foreach (Station s in beyond.stations)
            {
                float x = pick(1, 2.5f), y = pick(1, 2.5f);
                s.width /= x; s.height /= y; s.outline.points = s.outline.points.Select(p => new Vector2(p.x * x, p.y * y)).ToList();
            }
            if (i % 2 == 0) inside.wall = beyond.wall = .05f;
            inside.LimitRake(); beyond.LimitRake();
            Near(beyond.Rear.rake, inside.Rear.rake, .001, "beyond " + i + ": rake"); Near(beyond.Reach, inside.Reach, .001, "beyond " + i + ": reach");
            Body a = inside.Build(), b = beyond.Build();
            Near(b.skinArea, a.skinArea, .01, "beyond " + i + ": skin"); Near(b.volume, a.volume, .01, "beyond " + i + ": volume"); Near(b.inside, a.inside, .01, "beyond " + i + ": inside");
            Near(b.hulls.Sum(h => h.vertices.Count), a.hulls.Sum(h => h.vertices.Count), .1, "beyond " + i + ": points of the collision shapes");
        }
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

    // a cowling: slim oval widening to a 1.25 m circle at y = -1, whose middle is below the part's axis; matched to a narrow, deep, off-centre outline
    static void Cowling()
    {
        const int n = 48; var rows = new List<Vector3[]>();
        for (int i = 0; i <= 12; i++)
        {
            float d = i * .18f, f = Mathf.Clamp01(1 - d / .9f); f = f * f * (3 - 2 * f);
            var row = new Vector3[n];
            for (int j = 0; j < n; j++) { float a = 2 * Mathf.PI * j / n; row[j] = new Vector3(Mathf.Lerp(.42f, .625f, f) * Mathf.Cos(a), d - 1, Mathf.Lerp(-.05f, -.12f, f) + Mathf.Lerp(.45f, .625f, f) * Mathf.Sin(a)); }
            rows.Add(row);
        }
        var faces = new List<Vector3>();
        for (int i = 0; i + 1 < rows.Count; i++)
            for (int j = 0; j < n; j++) { int k = (j + 1) % n; faces.AddRange(new[] { rows[i][j], rows[i + 1][j], rows[i + 1][k], rows[i][j], rows[i + 1][k], rows[i][k] }); }
        faces.AddRange(new[] { new Vector3(.1f, -.5f, -.9f), new Vector3(-.1f, -.5f, -.9f), new Vector3(0, -.2f, -.9f) });         // an intake under it: not part of the skin
        var wanted = new List<Vector2>();
        for (int j = 0; j < 200; j++) { float a = 2 * Mathf.PI * j / 200; wanted.Add(new Vector2(.43f * Mathf.Cos(a), -.08f + .63f * Mathf.Sin(a))); }
        var fit = new CowlFit { joint = new Vector3(0, -1, -.12f), sides = .85f, under = 1.6f };
        fit.Read(faces);
        Check(fit.Ready, "cowling: the skin was not found");
        foreach (Vector3[] row in rows) foreach (Vector3 p in row) Check(fit.Move(p) == p, "cowling: moves without a target");
        fit.target = Radii.Parse(Radii.Of(wanted).ToString());
        Check(fit.target != null && Radii.Parse("1,2") == null && Radii.Parse("") == null, "cowling: outline does not survive saving");
        foreach (Vector3 p in rows[0])
        {
            Vector3 q = fit.Move(p); float x = q.x / .43f, z = (q.z + .12f + .08f) / .63f;
            Near(Mathf.Sqrt(x * x + z * z), 1, .006, "cowling: the edge misses the outline"); Check(q.y == p.y, "cowling: the edge leaves the joint");
        }
        foreach (Vector3 p in rows[12]) Check((fit.Move(p) - p).magnitude < 1e-5f, "cowling: the front moves");
        for (int j = 0; j < n; j++)                                  // no bulge: on the sides the half width stays between that of the front and of the outline
            foreach (Vector3[] row in rows) if (j == 0 || j == n / 2) { float w = Mathf.Abs(fit.Move(row[j]).x); Check(w > .40f && w < .45f, "cowling: bulges to " + w); }
        foreach (Vector3[] row in rows)
            foreach (Vector3 p in row)
            {
                Vector3 normal = new Vector3(p.x, 0, p.z + .1f).normalized, tangent = Vector3.up; fit.Turn(p, ref normal, ref tangent);
                Check(Math.Abs(normal.magnitude - 1) < 1e-3 && Math.Abs(tangent.magnitude - 1) < 1e-3 && normal.x * p.x + normal.z * (p.z + .1f) > 0, "cowling: bad normal");
            }
        Check(Radii.Of(new List<Vector2> { new Vector2(1, 1), new Vector2(2, 1), new Vector2(1, 2) }) == null, "cowling: an outline beside the joint is accepted");
    }

    static int Main(string[] args)
    {
        // SHAPE_PART = 1 to 4: only that quarter of the random shapes, so that four runs side by side do them all
        int part; int.TryParse(Environment.GetEnvironmentVariable("SHAPE_PART"), out part);
        Func<int, bool> mine = i => part == 0 || i % 4 == part - 1;
        Cowling();
        Corners(); Beyond();
        Hollows();
        Tubes(mine);
        Body b = Size(2, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build();
        Near(b.volume, Math.PI * .625 * .625 * 2, .01, "volume of a cylinder"); Near(b.skinArea, Math.PI * 1.25 * 2, .01, "skin of a cylinder");
        Check(b.skinCentre.magnitude < 1e-4, "centre of a cylinder");
        foreach (float wide in new[] { .2f, .6f, 1.25f, 1.9f, 3.1f, 6 })            // a 4 m picture goes a whole number of times round, seam on seam
        {
            Body tube = Size(3, wide, wide, 1, wide, wide, 1).Build(); float most = 0;
            foreach (Vector2 uv in tube.skin.uv) most = Mathf.Max(most, uv.x);
            float times = most * ShapeBuilder.PictureScale(tube.across, .25f);
            Check(Math.Abs(most - tube.across) < 1e-3 && times > .999f && Math.Abs(times - Math.Round(times)) < 1e-3, "picture round a tube of " + wide + " m: " + times);
        }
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
            if (mine(i)) Sound(s, "random " + i);
            var at = new Vector3(0, pick(-.5f, .5f) * s.length, 0); at.x = Mathf.Lerp(s.Rear.width, s.Front.width, at.y / s.length + .5f) / 2;
            Vector3 to = s.Move(at, t);
            Near(to.x, Mathf.Lerp(t.Rear.width, t.Front.width, to.y / t.length + .5f) / 2, 1e-3, "an attached part leaves the skin");
            Check((t.Move(to, s) - at).magnitude < 1e-2, "an attached part doesn't come back");
        }
        // drawn outlines: random corners down the right side, some hollow, with random roundings
        for (int i = 0; i < 1500; i++)
        {
            SectionSize s = Size(pick(.1f, 15), pick(.1f, 10), pick(.1f, 10), 1, pick(.1f, 10), pick(.1f, 10), random.Next(3) / 2f);
            s.Front.outline = Drawn(random, pick);
            if (i % 3 == 0) s.Rear.outline = Drawn(random, pick); else if (i % 3 == 1) s.Rear.outline = s.Front.outline;
            Outline back = Outline.Parse(s.Front.outline.ToString());
            Check(back != null && back.ToString() == s.Front.outline.ToString(), "an outline changes when saved and loaded: " + s.Front.outline);
            // two very different drawn outlines can cross each other on the way from one to the other: there the skin is only checked for gaps
            if (mine(i)) Sound(s, "drawn " + i + " " + s.Front.outline + " / " + s.Rear.outline, i % 3 == 1);
        }
        // loop cuts: one to four outlines between the ends, straight or as a curve
        for (int i = 0; i < 600; i++)
        {
            SectionSize s = Size(pick(.5f, 15), pick(.1f, 10), pick(.1f, 10), random.Next(21) / 20f, pick(.1f, 10), pick(.1f, 10), random.Next(21) / 20f);
            int cuts = 1 + random.Next(4);
            for (int k = 0; k < cuts; k++)
                s.stations.Insert(1 + k, new Station { at = (k + pick(.2f, .8f)) / cuts, width = pick(.1f, 10), height = pick(.1f, 10), outline = i % 3 == 0 ? Hull(random, pick) : Outline.Box(random.Next(21) / 20f) });
            s.smooth = i % 2 == 0;
            // every fourth: a gentle shape, the same outline all along and each size within a third of the one before, as a fuselage is
            bool gentle = i % 4 == 0;
            for (int k = 1; gentle && k < s.stations.Count; k++)
            {
                s.stations[k].outline = s.stations[0].outline.Clone();
                s.stations[k].width = s.stations[k - 1].width * pick(.75f, 1.33f); s.stations[k].height = s.stations[k - 1].height * pick(.75f, 1.33f);
            }
            // two in three: raked outlines, each leaning its own way, as far as they have room for
            if (i % 3 != 2) foreach (Station k in s.stations) k.rake = (float)Math.Round(pick(-70, 70));
            if (i % 5 == 0) foreach (Station k in s.stations) { k.side = pick(-1, 1) * k.width / 2; k.up = pick(-1, 1) * k.height / 2; }
            s.LimitRake();
            for (int k = 0; k + 1 < s.stations.Count; k++)
            {
                Station sa = s.stations[k], sb = s.stations[k + 1];
                double gap = (sb.at - sa.at) * s.length - Math.Abs(Math.Tan(sa.rake * Math.PI / 180)) * sa.height / 2 - Math.Abs(Math.Tan(sb.rake * Math.PI / 180)) * sb.height / 2;
                Check(gap > .015, "cuts " + i + ": raked outlines meet: " + gap);
            }
            Station copy = Station.Parse(s.stations[1].ToString());
            Check(copy != null && copy.ToString() == s.stations[1].ToString(), "a cut changes when saved and loaded: " + s.stations[1]);
            // a curve between very different outlines can crease near a corner (see Section): those are only checked for gaps
            if (!mine(i)) continue;
            Sound(s, "cuts " + i + (s.smooth ? " smooth" : " straight"), gentle && !(s.smooth && s.stations.Any(k => Math.Abs(k.rake) > 20)) || !s.smooth && i % 3 != 0);
            Body cut = s.Build();
            float widest = s.stations.Max(k => k.width + 2 * Math.Abs(k.side)), highest = s.stations.Max(k => k.height + 2 * Math.Abs(k.up));
            Check(cut.skin.vertices.All(v => Math.Abs(v.x) <= widest / 2 + 1e-3f && Math.Abs(v.z) <= highest / 2 + 1e-3f), "cuts " + i + ": the skin swings out past its outlines");
        }
        // rake slides every slice along the part, so it changes no volume; the top of an outline raked 45 degrees stands half its height forward
        {
            SectionSize upright = Size(4, 2, 1.5f, .5f, 1, 1, 1), raked = Size(4, 2, 1.5f, .5f, 1, 1, 1);
            foreach (Station k in raked.stations) k.rake = 45;
            raked.LimitRake();
            Body ub = upright.Build(), rb = raked.Build();
            Near(ub.volume, rb.volume, 1e-4, "a raked section's volume");
            Check(Math.Abs(rb.skin.vertices.Max(v => v.y) - (2 + .75f)) < 1e-4 && Math.Abs(rb.skin.vertices.Min(v => v.y) - (-2 - .5f)) < 1e-4, "where a raked section's ends reach");
            Sound(raked, "raked 45");
            // something on the skin stays on the skin: a corner point of the upright part is the same corner point of the raked one
            for (int i = 0; i < ub.skin.vertices.Count; i += 7)
                Check((upright.Move(ub.skin.vertices[i], raked) - rb.skin.vertices[i]).magnitude < 2e-3f && (raked.Move(rb.skin.vertices[i], upright) - ub.skin.vertices[i]).magnitude < 2e-3f, "a part on the skin of a raked section is left behind");
            // offsets: every slice slides sideways and up, so the volume stays; what is on the skin goes along
            SectionSize shifted = Size(4, 2, 1.5f, .5f, 1, 1, 1);
            for (int i = 0; i < 2; i++) { shifted.stations[i].rake = raked.stations[i].rake; shifted.stations[i].side = i == 0 ? -.4f : .7f; shifted.stations[i].up = i == 0 ? 1.2f : -.3f; }
            Sound(shifted, "offset");
            Body sb = shifted.Build();
            SectionSize slid = Size(4, 2, 1.5f, .5f, 1, 1, 1); slid.Front.up = 1; slid.Front.side = -.5f;
            Near(ub.volume, slid.Build().volume, 1e-4, "an offset section's volume");
            for (int i = 0; i < ub.skin.vertices.Count; i += 7)
                Check((upright.Move(ub.skin.vertices[i], shifted) - sb.skin.vertices[i]).magnitude < 2e-3f && (shifted.Move(sb.skin.vertices[i], upright) - ub.skin.vertices[i]).magnitude < 2e-3f, "a part on the skin of an offset section is left behind");
            Check(sb.skin.vertices.All(v => v.x < 1.7001f && v.x > -.9001f), "where an offset section stands");
            Check(Math.Abs(shifted.Belly.x - .15f) < 1e-4f && Math.Abs(shifted.Belly.z - (-.45f + .625f)) < 1e-4f, "the belly of an offset section");
            Station kept = Station.Parse(shifted.stations[0].ToString());
            Check(kept != null && kept.side == -.4f && kept.up == 1.2f && kept.rake == 45, "an offset is lost when saved and loaded");
            Station back = Station.Parse(raked.stations[0].ToString());
            Check(back != null && back.rake == 45 && Station.Parse(upright.stations[0].ToString()).rake == 0, "rake is lost when saved and loaded");
        }
        Check(Station.Parse("") == null && Station.Parse("0.5:1:1") == null && Station.Parse("0.5:0:1:0,-1,0 1,-1,1 1,1,1 0,1,0") == null, "a broken cut is accepted");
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
        // a round tube whose top rises away from the joint like a canopy fairing (as the stock Mk1 Inline Cockpit does), with a small chamfer
        // at the very end: the section read at the joint is the plain circle
        {
            var skin = new List<Vector3>();
            const int around = 24;
            for (int i = 0; i < around; i++)
            {
                Vector3[] ring = new Vector3[6];
                for (int k = 0; k < 2; k++)
                {
                    float a = (i + k) * Mathf.PI * 2 / around, sx = Mathf.Sin(a), cz = -Mathf.Cos(a), rise = cz < -.7f ? 1.2f : 0;
                    ring[k] = new Vector3(.55f * sx, 0, .55f * cz);                                     // chamfer
                    ring[2 + k] = new Vector3(.625f * sx, .004f, .625f * cz);                           // the joint's real size
                    ring[4 + k] = new Vector3(.625f * sx, .5f, .625f * cz + (cz < 0 ? -rise * .5f * -cz : 0));
                }
                for (int r = 0; r < 4; r += 2) skin.AddRange(new[] { ring[r], ring[r + 1], ring[r + 2], ring[r + 1], ring[r + 3], ring[r + 2] });
            }
            float cw, ch;
            Outline cut = Outline.Fit(Outline.Cut(skin, .01f, 0), out cw, out ch);
            Check(cut != null && Mathf.Abs(cw - 1.25f) < .005f && Mathf.Abs(ch - 1.25f) < .005f, "the section at a joint under a rising canopy: " + cw + " x " + ch);
            Check(cut != null && cut.ToString() == Outline.Box(1).ToString(), "that section is round");
        }
        // a hollow outline (a narrow spine on a round body, as behind the Wildcat's cockpit), cut into pieces in no order, with something inside it
        {
            Outline spine = Outline.Parse("0,-1,0.0 0.2,-0.95,0.3 0.4,-0.5,0.4 0.8,-0.3,0.5 1,0.2,0.5 0.7,0.8,0.5 0,1,0");
            var line = new List<Vector2>();
            spine.Trace(1.4f, 1.9f, line, new List<bool>(), new List<float>());
            var pieces = new List<Vector2> { new Vector2(-.3f, .2f), new Vector2(.3f, .1f), new Vector2(.1f, -.4f), new Vector2(.1f, .4f) };
            for (int i = 0; i + 1 < line.Count; i++)
            {
                int k = (i * 7) % (line.Count - 1);
                if ((line.Count - 1) % 7 == 0) k = i;
                pieces.Add(line[k]); pieces.Add(line[k + 1]); pieces.Add(new Vector2(-line[k + 1].x, line[k + 1].y)); pieces.Add(new Vector2(-line[k].x, line[k].y));
            }
            float pw, ph;
            Outline read = Outline.Fit(pieces, out pw, out ph, true);
            Check(read != null && read.points.Count <= Outline.MaxPoints && Mathf.Abs(pw - 2 * line.Max(q => q.x)) < .01f && Mathf.Abs(ph - 1.9f) < .01f, "a hollow section's size");
            var again = new List<Vector2>();
            if (read != null) read.Trace(pw, ph, again, new List<bool>(), new List<float>());
            foreach (List<Vector2>[] pair in new[] { new[] { line, again }, new[] { again, line } })
                foreach (Vector2 p in pair[0])
                {
                    float near = float.MaxValue;
                    for (int i = 0; i + 1 < pair[1].Count; i++)
                    {
                        Vector2 a = pair[1][i], ab = pair[1][i + 1] - a;
                        near = Mathf.Min(near, (p - a - ab * (ab.sqrMagnitude < 1e-12f ? 0 : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude))).magnitude);
                    }
                    Check(near < .012f, "a hollow section is not followed: " + near + " at " + p);
                }
        }
        float none; Check(Outline.Fit(new List<Vector2>(), out none, out none) == null, "an outline from nothing");
        Check(Outline.Parse("") == null && Outline.Parse("1,2;3") == null && Outline.Parse("0,-1,0;0,1,0") == null, "a broken outline is accepted");
        // file name: writes the section a new part starts as; with length, front width, height, roundness, rear width, height, roundness: that one
        Func<int, float> arg = i => float.Parse(args[i], CultureInfo.InvariantCulture);
        if (args.Length == 10)          // and two drawn outlines, front and rear
        {
            SectionSize drawn = Size(arg(1), arg(2), arg(3), arg(4), arg(5), arg(6), arg(7));
            drawn.Front.outline = Outline.Parse(args[8]); drawn.Rear.outline = Outline.Parse(args[9]);
            Check(drawn.Front.outline != null && drawn.Rear.outline != null && !drawn.Front.outline.Crosses(drawn.Front.width, drawn.Front.height) && !drawn.Rear.outline.Crosses(drawn.Rear.width, drawn.Rear.height), "not a proper outline");
            Sound(drawn, "the outlines given");
            File.WriteAllText(args[0], Json(drawn.Build()));
        }
        else if (args.Length == 3)      // a section with cuts: length, then its stations with | between, a leading ~ for smooth
        {
            var cut = new SectionSize { length = arg(1), smooth = args[2].StartsWith("~"), stations = args[2].TrimStart('~').Split('|').Select(Station.Parse).ToList() };
            Sound(cut, "cuts given", false);
            Body all = cut.Build();
            File.WriteAllText(args[0], "{\"Skin\":" + Json(all.skin) + ",\"Ends\":" + Json(all.ends) + "}");
        }
        else if (args.Length == 8) File.WriteAllText(args[0], Json(Size(arg(1), arg(2), arg(3), arg(4), arg(5), arg(6), arg(7)).Build()));
        else if (args.Length > 0) File.WriteAllText(args[0], Json(Size(1.875f, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build()));
        b = Size(1.875f, 1.25f, 1.25f, 1, 1.25f, 1.25f, 1).Build();
        Console.WriteLine("default section: skin " + b.skinArea + " m2, " + b.skin.triangles.Count / 3 + " + " + b.ends.triangles.Count / 3 + " triangles, " + b.hulls[0].vertices.Count + " hull points");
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
    static string Json(Body b) { return "{\"Skin\":" + Json(b.skin) + ",\"Ends\":" + Json(b.ends) + ",\"Hull\":" + Json(b.hulls[0]) + "}"; }
}
