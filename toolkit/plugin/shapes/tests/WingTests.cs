// Checks Airfoil and WingBuilder outside KSP. With a file name it also writes the default wing for shape_part.py.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class WingTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; if (failed < 25) Console.WriteLine("FAILED: " + what); } }
    static void Near(double value, double wanted, double within, string what) { Check(Math.Abs(value - wanted) <= within, what + ": " + value + " instead of " + wanted); }

    static WingStation Rib(float at, float chord, float back, string naca, float up = 0, float twist = 0)
    {
        Airfoil foil = Airfoil.Naca(naca);
        return new WingStation { at = at, chord = chord, back = back, up = up, twist = twist, foil = foil, thickness = foil.Thickness };
    }

    static WingShape Wing(float span, bool smooth, bool round, params WingStation[] ribs) { return new WingShape { span = span, smooth = smooth, roundTip = round, stations = ribs.ToList() }; }

    static string Key(Vector3 v) { return Math.Round(v.x * 2e4) + "," + Math.Round(v.y * 2e4) + "," + Math.Round(v.z * 2e4); }

    // volume of a closed mesh, and how many of its edges lack their opposite
    static double Volume(IEnumerable<MeshData> meshes, out int open)
    {
        double volume = 0; var edges = new Dictionary<string, int>();
        foreach (MeshData m in meshes)
            for (int i = 0; i < m.triangles.Count; i += 3)
            {
                Vector3 a = m.vertices[m.triangles[i]], b = m.vertices[m.triangles[i + 1]], c = m.vertices[m.triangles[i + 2]];
                volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6;
                string[] k = { Key(a), Key(b), Key(c) };
                if (k[0] == k[1] || k[1] == k[2] || k[2] == k[0]) continue;
                for (int e = 0; e < 3; e++)
                {
                    string there = k[e] + ">" + k[(e + 1) % 3], back = k[(e + 1) % 3] + ">" + k[e];
                    int n;
                    if (edges.TryGetValue(back, out n) && n > 0) edges[back] = n - 1;
                    else { edges.TryGetValue(there, out n); edges[there] = n + 1; }
                }
            }
        open = edges.Values.Sum();
        return volume;
    }

    static void Faces(MeshData m, string name)
    {
        for (int i = 0; i < m.triangles.Count; i += 3)
        {
            int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
            Vector3 face = Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]);
            if (face.magnitude > 2e-7f) Check(Vector3.Dot(face, m.normals[a]) > 0 || Vector3.Dot(face, m.normals[b]) > 0 || Vector3.Dot(face, m.normals[c]) > 0, name + ": a face looks inwards at " + m.vertices[a].ToString("F3"));
        }
    }

    static WingBody Sound(WingShape wing, string name, bool closed = true)
    {
        WingBody body = wing.Build();
        foreach (MeshData m in new[] { body.skin, body.ends })
        {
            for (int i = 0; i < m.vertices.Count; i++)
            {
                Check(!float.IsNaN(m.vertices[i].sqrMagnitude + m.uv[i].sqrMagnitude), name + ": not a number");
                Check(Math.Abs(m.normals[i].magnitude - 1) < 1e-3, name + ": normal is not of length 1");
                Check(Math.Abs(new Vector3(m.tangents[i].x, m.tangents[i].y, m.tangents[i].z).magnitude - 1) < 1e-3, name + ": tangent is not of length 1");
            }
            for (int i = 0; i < m.triangles.Count; i += 3)
            {
                int a = m.triangles[i], b = m.triangles[i + 1], c = m.triangles[i + 2];
                Vector3 face = Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]);
                if (face.magnitude < 2e-7f) continue;
                Check(Vector3.Dot(face, m.normals[a]) > 0 || Vector3.Dot(face, m.normals[b]) > 0 || Vector3.Dot(face, m.normals[c]) > 0, name + ": a face looks inwards at " + m.vertices[a].ToString("F3"));
            }
        }
        int open;
        double volume = Volume(new[] { body.skin, body.ends }, out open);
        Check(volume > 0, name + ": inside out");
        if (closed) Check(open == 0, name + ": " + open + " open edges in the skin");
        double hulls = 0;
        foreach (MeshData hull in body.hulls)
        {
            double v = Volume(new[] { hull }, out open); hulls += v;
            Check(v > 0 && open == 0, name + ": collision shape open or inside out (" + open + ", " + v + ")");
            Check(hull.vertices.Count < 100, name + ": collision shape has too many points");
        }
        Check(hulls > .7 * volume && hulls < 1.05 * volume + 1e-4, name + ": collision shapes hold " + hulls + " of " + volume + " m3");
        return body;
    }

    // several nodes moved at once, wildly: ribs and nodes keep their order, and nothing else moves
    static void Several()
    {
        var dice = new System.Random(3);
        for (int i = 0; i < 300; i++)
        {
            var row = new List<WingStation> { Rib(0, 2, 0, "2412", 0, 0), Rib(.3f, 1.8f, .1f, "2412", 0, 0), Rib(.6f, 1.5f, .1f, "2412", 0, 0), Rib(1, 1, .2f, "2412", 0, 0) };
            var which = new List<int>(); var to = new List<Vector2>();
            for (int k = 0; k < 8; k++) if (dice.Next(2) == 0) { which.Add(k); to.Add(new Vector2((float)dice.NextDouble() * 12 - 4, (float)dice.NextDouble() * 6 - 3)); }
            float wide;
            List<WingStation> now = WingShape.Moved(row, 4, which, to, 40, out wide);
            for (int k = 0; k < 4; k++)
            {
                Check(k == 0 || now[k].at > now[k - 1].at || !(which.Contains(2 * k) || which.Contains(2 * k + 1)) , "ribs " + (k - 1) + " and " + k + " change places");
                Check(now[k].chord > .049f, "a rib without a chord");
                if (!which.Contains(2 * k) && !which.Contains(2 * k + 1)) { Near(now[k].chord, row[k].chord, 1e-4, "chord of a rib that wasn't moved"); if (k < 3) Near(now[k].at * wide, row[k].at * 4, 1e-3, "place of a rib that wasn't moved"); }
            }
            Airfoil before = Airfoil.Naca("2412"); int nodes = 2 * before.top.nodes.Count;
            which.Clear(); to.Clear();
            for (int k = 0; k < nodes; k++) if (dice.Next(4) == 0) { which.Add(k); to.Add(new Vector2((float)dice.NextDouble() * 1.4f - .2f, (float)dice.NextDouble() * 1.4f - .7f)); }
            Airfoil after = before.Moved(which, to);
            Check(Airfoil.Parse(after.ToString()) != null, "an airfoil that can't be read again: " + after);
            Check(after.top.nodes[0] == Vector2.zero && after.top.At(1) >= after.bottom.At(1), "nose or tail of a moved airfoil");
        }
    }

    // a round body along y, its axis at x and z, from one end to the other, closed; its radius shrinks towards the rear end
    static RootSkin Round(float x, float z, float radius, float rear, float front, float rearRadius)
    {
        var skin = new RootSkin(); const int n = 48, along = 12;
        Func<int, int, Vector3> p = (i, k) => { double turn = 2 * Math.PI * i / n; float r = rearRadius + (radius - rearRadius) * k / along; return new Vector3(x + r * (float)Math.Cos(turn), rear + (front - rear) * k / along, z + r * (float)Math.Sin(turn)); };
        for (int i = 0; i < n; i++)
        {
            for (int k = 0; k < along; k++) { skin.Add(p(i, k), p(i, k + 1), p(i + 1, k + 1)); skin.Add(p(i, k), p(i + 1, k + 1), p(i + 1, k)); }
            skin.Add(new Vector3(x, front, z), p(i + 1, along), p(i, along)); skin.Add(new Vector3(x, rear, z), p(i, 0), p(i + 1, 0));
        }
        return skin;
    }

    // the root cut to a round body: its rim lies under the skin all the way round, and not deep
    static void Roots()
    {
        float share; bool outside;
        Check(Round(-1, 0, 1, -5, 5, 1).Meets(new Vector3(2, 0, .01f), new Vector3(-1, 0, .01f), out share, out outside) && outside && Math.Abs(share - 2 / 3f) < .002, "the skin's outside, at " + share);
        Check(Round(-1, 0, 1, -5, 5, 1).Meets(new Vector3(-1, 0, .01f), new Vector3(1, 0, .01f), out share, out outside) && !outside, "the skin's inside");
        foreach (bool smooth in new[] { false, true })
            foreach (float high in new[] { 0, .31f, -.5f, .7f })
                foreach (float rearRadius in new[] { 1, .4f })
                    foreach (float lean in new[] { 0, .4f })
                        foreach (bool notch in new[] { false, true })
                        {
                            string name = "root at " + high + ", rear radius " + rearRadius + ", lean " + lean + (smooth ? " smooth" : "") + (notch ? " with a surface" : "");
                            WingShape wing = Wing(4, smooth, true, Rib(0, 2, 0, "2415"), Rib(.5f, 1.7f, lean, "2412", lean / 2, -1), Rib(1, 1, 2 * lean, "2409", lean, -3));
                            float axis = -(float)Math.Sqrt(1 - high * high);        // the root's middle sits on the skin of the straight body
                            wing.fit = RootFit.To(wing, Round(axis, high, 1, -3, 3, rearRadius), axis, true);
                            Check(wing.fit != null, name + ": no fit"); if (wing.fit == null) continue;
                            Check(wing.fit.Like(RootFit.Parse(wing.fit.ToString())), name + ": text there and back");
                            if (notch) wing.notches = new List<WingNotch> { new WingNotch { from = 0, to = .4f, hinge = .75f } };
                            WingBody body = Sound(wing, name, !notch);
                            wing.Ready(); float[] x = wing.Places; double most = 0, least = 9;
                            foreach (bool upper in new[] { true, false })
                                for (int j = 0; j + 1 < x.Length; j++)
                                    for (int k = 0; k <= 8; k++)
                                    {
                                        Vector3 a = wing.OnSkin(wing.fit.Depth(x[j], upper) / 4, x[j], upper), b = wing.OnSkin(wing.fit.Depth(x[j + 1], upper) / 4, x[j + 1], upper), at = Vector3.Lerp(a, b, k / 8f);
                                        double r = Math.Sqrt((at.x - axis) * (at.x - axis) + (at.z - high) * (at.z - high)) / (rearRadius + (1 - rearRadius) * (at.y + 3) / 6);
                                        if (at.x > axis + .002f) most = Math.Max(most, r); least = Math.Min(least, r);
                                    }
                            // high up on a thin tail the wing passes over the body: there it goes on to the middle instead
                            Check(most < (high == .7f && rearRadius < 1 ? 1.05 : 1.0005), name + ": a gap, the rim lies at " + most + " of the radius");
                            if (high != .7f) Check(least > .9, name + ": the rim lies deep, at " + least);
                            WingShape plain = Wing(4, smooth, true, wing.stations.ToArray()); plain.notches = wing.notches;
                            WingBody was = plain.Build();
                            Check(was.area == body.area && was.quarter == body.quarter, name + ": the lift changed");
                        }
        // a low wing, half below the body: its lower side goes on to the middle, where the other half meets it
        WingShape low = Wing(4, false, true, Rib(0, 2, 0, "2415"), Rib(1, 1, 0, "2412"));
        low.fit = RootFit.To(low, Round(-.1f, -.95f, 1, -3, 3, 1), -.1f, true);
        Check(low.fit != null && low.fit.bottom.Min() < -.099f, "a low wing's lower side reaches the middle"); low.fit = low.fit ?? null; Sound(low, "low wing");
        // past the end of the body the root goes on as at the end; far from everything there is nothing to fit
        WingShape wide = Wing(4, false, true, Rib(0, 2, 0, "0012"), Rib(1, 1, 0, "0012"));
        wide.fit = RootFit.To(wide, Round(-1, 0, 1, -3, .5f, 1), -1, true);
        Check(wide.fit != null && wide.fit.top[0] > -.1f && wide.fit.top[0] < 0, "past the body's end"); Sound(wide, "past the end");
        Check(RootFit.To(wide, Round(-1, 9, 1, -3, 3, 1), -1, false) == null, "nothing to fit to");
        // sunk into the body: cut away up to its skin
        wide.fit = RootFit.To(wide, Round(-.5f, 0, 1, -3, 3, 1), -.5f, true);
        Check(wide.fit != null && wide.fit.top.Min() > .4f && wide.fit.top.Max() < .5f, "a sunk root is cut away"); Sound(wide, "sunk root");
        foreach (string bad in new[] { "", "x", "0,1", "0,1,1", "0,1,1;0,1,1", "0,1,1;1,NaN,1" }) Check(RootFit.Parse(bad) == null, "bad root text taken: " + bad);
    }

    static int Main(string[] args)
    {
        Roots();
        // against the published figures (NACA report 460 for 0012 and 2412, report 537 for 23012; percent of the chord)
        Airfoil foil = Airfoil.Naca("0012"); float up, down;
        foreach (float[] p in new[] { new[] { 1.25f, 1.894f }, new[] { 5f, 3.555f }, new[] { 10f, 4.683f }, new[] { 30f, 6.002f }, new[] { 50f, 5.294f }, new[] { 70f, 3.664f }, new[] { 80f, 2.623f } })
        { foil.At(p[0] / 100, out up, out down); Near(up * 100, p[1], .08, "NACA 0012 at " + p[0]); Near(down * 100, -p[1], .08, "NACA 0012 below at " + p[0]); }
        foil = Airfoil.Naca("2412");
        foreach (float[] p in new[] { new[] { 5f, 4.13f, -3.01f }, new[] { 10f, 5.63f, -3.75f }, new[] { 30f, 7.88f, -4.12f }, new[] { 50f, 7.24f, -3.34f }, new[] { 80f, 3.75f, -1.50f } })
        { foil.At(p[0] / 100, out up, out down); Near(up * 100, p[1], .1, "NACA 2412 at " + p[0]); Near(down * 100, p[2], .1, "NACA 2412 below at " + p[0]); }
        foil = Airfoil.Naca("NACA 23012");
        foreach (float[] p in new[] { new[] { 5f, 4.91f, -2.26f }, new[] { 10f, 6.43f, -2.92f }, new[] { 30f, 7.55f, -4.46f }, new[] { 50f, 6.41f, -4.17f }, new[] { 80f, 3.08f, -2.16f } })
        { foil.At(p[0] / 100, out up, out down); Near(up * 100, p[1], .1, "NACA 23012 at " + p[0]); Near(down * 100, p[2], .1, "NACA 23012 below at " + p[0]); }
        Near(Airfoil.Naca("2209.4").Thickness, .094, .001, "thickness of 2209.4");
        foreach (string bad in new[] { "", "12", "66212", "2x12", "2012", "23112", "9900" }) Check(Airfoil.Naca(bad) == null, "NACA " + bad + " should be refused");

        // text there and back
        string text = foil.ToString();
        Check(Airfoil.Parse(text) != null && Airfoil.Parse(text).ToString() == text, "airfoil text there and back");
        foreach (string bad in new[] { "", "a:b", "x:0,0 1,0:0,0", "x:0,0 .5,NaN 1,0:0,0 1,0", "x:0,0 .6,0 .5,0 1,0:0,0 1,0" }) Check(Airfoil.Parse(bad) == null, "bad text taken: " + bad);
        var station = Rib(.3f, 1.2f, .1f, "2412", .05f, -2);
        Check(WingStation.Parse(station.ToString()).ToString() == station.ToString(), "station text there and back");
        Near(Airfoil.Naca("2412").TurnedOver().bottom.At(.3f), -Airfoil.Naca("2412").top.At(.3f), 1e-6, "turned over");

        Several();

        // coordinate files in both orders, also in other sizes
        foil = Airfoil.Naca("2412");
        string once = "MY FOIL 2412\r\n", twice = "MY FOIL 2412\n 41. 41.\n\n";
        for (int i = -40; i <= 40; i++) { float x = i * i / 1600f; once += string.Format(CultureInfo.InvariantCulture, "  {0:0.00000}  {1:0.00000}\r\n", x * 100, 100 * (i < 0 ? foil.top.At(x) : foil.bottom.At(x))); }
        foreach (int side in new[] { 1, -1 }) { for (int i = 0; i <= 40; i++) { float x = i * i / 1600f; twice += string.Format(CultureInfo.InvariantCulture, "{0:0.00000}\t{1:0.00000}\n", x, side > 0 ? foil.top.At(x) : foil.bottom.At(x)); } twice += "\n"; }
        foreach (string file in new[] { once, twice })
        {
            Airfoil read = Airfoil.FromFile(file, "x");
            Check(read != null && read.name == "MY FOIL 2412", "file not read");
            if (read != null) for (int i = 0; i <= 20; i++) { Near(read.top.At(i / 20f), foil.top.At(i / 20f), .0015, "file, top at " + i / 20f); Near(read.bottom.At(i / 20f), foil.bottom.At(i / 20f), .0015, "file, bottom at " + i / 20f); }
        }
        Check(Airfoil.FromFile("hello\nworld", "x") == null && Airfoil.FromFile("a\n1 2\n3 4\n1 9\n0 3\n5 5\n1 1\n4 4\n2 2", "x") == null, "rubbish read as an airfoil");

        // a plain rectangle and a tapered wing: known areas, centres, volumes
        WingBody body = Sound(Wing(4, false, false, Rib(0, 2, 0, "0012"), Rib(1, 2, 0, "0012")), "rectangle");
        Near(body.area, 8, 1e-3, "area"); Near(body.taper, 1, .02, "taper"); Near(body.sweep, 0, .01, "sweep"); Near(body.middle.x, 2, 1e-3, "middle"); Near(body.quarter.y, .5, 1e-3, "quarter chord");
        int open; Near(Volume(new[] { body.skin, body.ends }, out open), .685 * .12 * 2 * 2 * 4, .02, "volume of a 12 % wing");
        body = Sound(Wing(5, false, true, Rib(0, 2, 0, "2415"), Rib(1, 1, .5f, "2409")), "tapered");
        Near(body.area, 7.5, .01, "tapered area"); Near(body.taper, .5, .005, "tapered taper"); Near(body.sweep, Math.Atan(.1) * 180 / Math.PI, .05, "tapered sweep");
        Check(body.skin.vertices.Max(v => v.x) > 5.03f && body.skin.vertices.Max(v => v.x) < 5.06f, "round tip");
        body = Sound(Wing(3, false, false, Rib(0, 3, 0, "0006"), Rib(1, .02f, 1.49f, "0006")), "delta"); Near(body.taper, .01, .012, "delta taper"); Near(body.sweep, 26.4, .5, "delta sweep");
        // the tank: grows with its reach, twice the size holds eight times as much, lies inside the wing, and keeps out of a control surface's room
        {
            Vector3 at, far; WingShape box = Wing(4, false, false, Rib(0, 2, 0, "0012"), Rib(1, 2, 0, "0012")).Ready();
            float all = box.Tank(1, out far), half = box.Tank(.5f, out at);
            Near(half, all / 2, 1e-3, "half a tank"); Near(at.x, 1, .01, "its centre along the span"); Near(far.x, 2, .01, "centre of the whole one"); Near(at.z, 0, 1e-3, "its height");
            // the thickness formula of a 0012 between .15 and .65 of the chord, integrated
            double exact = 0; for (int i = 0; i < 1000; i++) { double x = .15 + .5 * (i + .5) / 1000; exact += 2 * .6 * (.2969 * Math.Sqrt(x) - .126 * x - .3516 * x * x + .2843 * x * x * x - .1036 * x * x * x * x) * .5 / 1000; }
            Near(all, exact * 2 * 2 * 4, .01 * all, "tank of a 0012"); Check(at.y > .15f && at.y < .3f, "tank lies at " + at.y);
            Near(Wing(8, false, false, Rib(0, 4, 0, "0012"), Rib(1, 4, 0, "0012")).Ready().Tank(1, out far), 8 * all, 1e-2 * all, "tank of a wing twice the size");
            box.notches = new List<WingNotch> { new WingNotch { from = .5f, to = .9f, hinge = .55f } };
            box.Ready(); Check(box.Tank(1, out far) < .95f * all && Math.Abs(box.Tank(.5f, out at) - half) < 1e-4f && box.TankRear(.7f) < .53f, "tank in a control surface's room");
        }
        // the top is at -z, the nose at +y
        Check(Wing(3, false, false, Rib(0, 1, 0, "4412"), Rib(1, 1, 0, "4412")).Ready().Point(.5f, .4f, .1f).z < 0 && Wing(3, false, false, Rib(0, 1, 0, "4412"), Rib(1, 1, 0, "4412")).Ready().Point(.5f, 0, 0).y > .49f, "which way is up");
        Check(Wing(3, false, false, Rib(0, 1, 0, "0012", 0, 5), Rib(1, 1, 0, "0012", 0, 5)).Ready().Point(.5f, 0, 0).z < -.01f, "twist lifts the nose");

        // an ellipse through a few ribs, smoothed: area of a quarter ellipse twice
        var ribs = new List<WingStation>();
        foreach (float s in new[] { 0, .25f, .45f, .62f, .76f, .87f, .95f, 1 }) { float c = Math.Max(.12f, 2 * (float)Math.Sqrt(1 - s * s)); ribs.Add(Rib(s, c, 0, s < .5f ? "2213" : "2209.4")); }
        body = Sound(new WingShape { span = 5, smooth = true, stations = ribs }, "ellipse"); Near(body.area, Math.PI / 4 * 5 * 2, .1, "ellipse area");

        // notches: the cut leaves a closed wing and takes its area
        WingShape wing = Wing(4, false, true, Rib(0, 2, 0, "2412"), Rib(.4f, 1.8f, .1f, "2412", .2f), Rib(1, 1, .5f, "2409", .1f, -2));
        double whole = wing.Build().area;
        foreach (WingNotch[] cuts in new[] { new[] { new WingNotch { from = .5f, to = .9f, hinge = .75f, outer = .8f } }, new[] { new WingNotch { from = .1f, to = .5f, hinge = .7f }, new WingNotch { from = .5f, to = 1, hinge = .8f } }, new[] { new WingNotch { from = 0, to = 1, hinge = .6f } } })
        {
            wing.notches = cuts.ToList();
            body = Sound(wing, "notches " + string.Join(";", cuts.Select(c => c.ToString()).ToArray()), false);
            double cut = 0; foreach (WingNotch n in cuts) for (int i = 0; i < 200; i++) { float s = n.from + (n.to - n.from) * (i + .5f) / 200; cut += wing.Rib(s).chord * (1 - wing.HingeAt(n, s)) * (n.to - n.from) * 4 / 200; }
            Near(body.area, whole - cut, .003, "area with notches");
        }
        Check(WingNotch.ParseAll(string.Join(";", wing.notches.Select(n => n.ToString()).ToArray())).Count == 1 && WingNotch.ParseAll("").Count == 0, "notch text");

        // sharp shapes
        var diamond = new Airfoil(); diamond.top.Add(0, 0, true).Add(.5f, .03f, true).Add(1, 0, true); diamond.bottom.Add(0, 0, true).Add(.5f, -.03f, true).Add(1, 0, true);
        body = Sound(Wing(3, false, false, new WingStation { at = 0, chord = 2, foil = diamond, thickness = .06f }, new WingStation { at = 1, chord = 1, foil = diamond, thickness = .06f }), "diamond");
        Near(Volume(new[] { body.skin, body.ends }, out open), .03 * (4 + 2 + 1) / 3 * 3, .003, "volume of the diamond");

        // things on the wing: on the skin before and after a change, and back again
        WingShape one = Wing(4, false, true, Rib(0, 2, 0, "2412"), Rib(1, 1, .5f, "2409", .3f, -3)).Ready(), other = Wing(6, false, true, Rib(0, 1.5f, 0, "0015"), Rib(1, 1.2f, -.2f, "23012", -.3f, 2)).Ready();
        foreach (float s in new[] { .1f, .6f, .95f }) foreach (float x in new[] { .02f, .3f, .9f }) foreach (bool top in new[] { true, false })
        {
            Vector3 p = one.Point(s, x, one.Height(s, x, top)), q = one.Move(p, other);
            Check((q - other.Point(s, x, other.Height(s, x, top))).magnitude < .004f, "moved off the skin at " + s + " " + x + ": " + (q - other.Point(s, x, other.Height(s, x, top))).magnitude);
            Check((other.Move(q, one) - p).magnitude < .006f, "not back where it was at " + s + " " + x);
        }

        // control surfaces: closed, clear of the wing also when deflected a little, hung on their own x axis, and the wing's mirror image on the other side
        foreach (bool smooth in new[] { false, true }) foreach (bool flip in new[] { false, true })
        {
            WingShape bent = Wing(5, smooth, true, Rib(0, 2, 0, "2415"), Rib(.45f, 1.7f, .1f, "2412", .05f, -1), Rib(1, 1, .5f, "2409", .5f, -3));
            foreach (WingNotch n in new[] { new WingNotch { from = .5f, to = .95f, hinge = .75f, outer = .7f }, new WingNotch { from = .05f, to = .4f, hinge = .8f }, new WingNotch { from = .2f, to = 1, hinge = .7f } })
            {
                bent.notches = new List<WingNotch> { n };
                Sound(bent, "wing with a surface", false);
                ControlBody flap = ControlBuilder.Build(bent.Ready(), n, flip);
                string name = "surface " + n + (smooth ? " smooth" : "") + (flip ? " mirrored" : "");
                double volume = Volume(new[] { flap.skin, flap.ends }, out open);
                Check(volume > 0 && open == 0, name + ": open or inside out, " + open + ", " + volume);
                Faces(flap.skin, name); Faces(flap.ends, name);
                double held = 0;
                foreach (MeshData hull in flap.hulls) { double v = Volume(new[] { hull }, out open); held += v; Check(v > 0 && open == 0, name + ": collision shape " + v + ", " + open); }
                Check(held > .9 * volume && held < 1.1 * volume, name + ": collision shapes hold " + held + " of " + volume);
                Check(Math.Abs(flap.skin.vertices.Max(v => v.x) + flap.skin.vertices.Min(v => v.x)) < .12f && Math.Abs(flap.length - 5 * (n.to - n.from)) < .4f, name + ": not centred on its hinge");
                Check(flap.skin.vertices.Min(v => v.y) < -.15f && flap.skin.vertices.Max(v => v.y) < .12f, name + ": hinge not in front");
                Vector3 across = Vector3.Cross(flap.x, flap.y) - flap.z;
                Check(across.magnitude < 1e-4f && flap.z.z > .9f && flap.y.y > .8f, name + ": its frame");
                double cutOut = 0; for (int i = 0; i < 200; i++) { float s = n.from + (n.to - n.from) * (i + .5f) / 200; cutOut += bent.Rib(s).chord * (1 - bent.HingeAt(n, s)) * (n.to - n.from) * 5 / 200; }
                Check(flap.area < cutOut && flap.area > .85 * cutOut, name + ": fills " + flap.area + " of " + cutOut);
                // on the wing: its tail lies on the wing's own trailing edge, and nothing of it reaches in front of the hinge line
                foreach (Vector3 v in flap.skin.vertices)
                {
                    Vector3 on = flap.origin + flap.x * (flip ? -v.x : v.x) + flap.y * v.y + flap.z * v.z; float s = on.x / 5; WingStation rib = bent.Rib(s);
                    Check((rib.Front - on.y) / rib.chord > bent.HingeAt(n, s) - .002f && on.y > rib.Rear - .003f, name + ": out of its room at " + on.ToString("F3"));
                }
            }
        }

        // the rudder of a cambered fin, straight on its fuselage: KSP takes its lift along z, so flying straight ahead (y of the fin) there may be none
        foreach (bool flip in new[] { false, true })
        {
            var fin = new WingShape { span = 1.425f, smooth = true, stations = new List<WingStation> { Rib(0, 3, 0, "2412"), Rib(.21818f, 1.43353f, .79176f, "2412"), Rib(.4386f, .9f, 1.025f, "2412"), Rib(.78947f, .675f, 1.0625f, "2412"), Rib(1, .375f, 1.0875f, "2412") } };
            ControlBody rudder = ControlBuilder.Build(fin.Ready(), new WingNotch { from = .2f, to = .8f, hinge = .65f, outer = .6f }, flip);
            Check(Math.Abs(rudder.z.y) < .002f, "rudder of a cambered fin: turned " + Math.Asin(rudder.z.y) * 180 / Math.PI + " degrees out of the fin");
        }

        // what SAS is told: the two ailerons of a pair, which stand the same way up, must add up (KSP's own sum of them is nothing), and so must two elevators
        {
            Vector3 right = new Vector3(10.87f, -.68f, .5f), left = new Vector3(-10.87f, -.68f, .5f), lift = new Vector3(0, 0, -4), sink = new Vector3(0, 0, 3.6f), all = Vector3.one;
            Vector3 single = ControlBuilder.Authority(right, lift, sink, all), two = single + ControlBuilder.Authority(left, lift, sink, all);
            Near(single.y, 10.87 * 3.8, 1e-3, "roll of one aileron"); Near(two.y, 2 * 10.87 * 3.8, 1e-3, "roll of a pair");
            Near(two.x, 2 * .68 * 3.8, 1e-3, "pitch of a pair"); Near(two.z, 0, 1e-6, "yaw of a level pair");
            Near(Vector3.Cross(right, lift).y + Vector3.Cross(left, lift).y, 0, 1e-3, "the pair in KSP's own sum");
            Check(ControlBuilder.Authority(right, lift, sink, new Vector3(1, 0, 1)).y == 0, "an elevator that says it rolls");
        }

        // random wings
        var random = new System.Random(5);
        Func<double, double, float> any = (a, b) => (float)(a + (b - a) * random.NextDouble());
        string[] names = { "0009", "2412", "4415", "23015", "0021", "6409", "2209.4" };
        for (int i = 0; i < 150; i++)
        {
            int n = random.Next(2, 8); var some = new List<WingStation>();
            for (int k = 0; k < n; k++) some.Add(Rib(k / (n - 1f), any(.3, 3), any(-.5, .5), names[random.Next(names.Length)], any(-.1, .1), any(-4, 4)));
            some[0].back = 0;
            Sound(new WingShape { span = any(3, 12), smooth = i % 2 == 0, roundTip = i % 3 > 0, stations = some }, "random " + i);
        }

        if (args.Length > 0)
        {
            Func<Vector3, string> v3 = v => string.Format(CultureInfo.InvariantCulture, "[{0:R},{1:R},{2:R}]", v.x, v.y, v.z);
            body = Sound(Wing(3, false, true, Rib(0, 1.6f, 0, "2412"), Rib(1, 1, .15f, "2412")), "default");
            Console.WriteLine("default wing: skin {0:0.######} m2, area {1:0.####} m2, taper {2:0.####}, sweep {3:0.###}, {4} + {5} triangles, {6} hull points", body.skinArea, body.area, body.taper, body.sweep, body.skin.triangles.Count / 3, body.ends.triangles.Count / 3, body.hulls[0].vertices.Count);
            Func<MeshData, string> mesh = m => "{\"verts\":[" + string.Join(",", m.vertices.Select(v3).ToArray()) + "],\"normals\":[" + string.Join(",", m.normals.Select(v3).ToArray()) + "],\"tangents\":[" + string.Join(",", m.tangents.Select(t => string.Format(CultureInfo.InvariantCulture, "[{0:R},{1:R},{2:R},{3:R}]", t.x, t.y, t.z, t.w)).ToArray())
                + "],\"uv\":[" + string.Join(",", m.uv.Select(t => string.Format(CultureInfo.InvariantCulture, "[{0:R},{1:R}]", t.x, t.y)).ToArray()) + "],\"tris\":[" + string.Join(",", Enumerable.Range(0, m.triangles.Count / 3).Select(t => "[" + m.triangles[3 * t] + "," + m.triangles[3 * t + 1] + "," + m.triangles[3 * t + 2] + "]").ToArray()) + "]}";
            File.WriteAllText(args[0], "{\"Skin\":" + mesh(body.skin) + ",\"Ends\":" + mesh(body.ends) + ",\"Hull\":" + mesh(body.hulls[0]) + "}");
            if (args.Length > 1)                                        // and the default control surface
            {
                ControlBody flap = ControlBuilder.Build(Wing(3, false, true, Rib(0, 1.6f, 0, "2412"), Rib(1, 1, .15f, "2412")).Ready(), new WingNotch { from = .5f, to = .9f, hinge = .75f }, false);
                Console.WriteLine("default control surface: skin {0:0.######} m2, area {1:0.####} m2, length {2:0.####}, {3} + {4} triangles", flap.skinArea, flap.area, flap.length, flap.skin.triangles.Count / 3, flap.ends.triangles.Count / 3);
                File.WriteAllText(args[1], "{\"Skin\":" + mesh(flap.skin) + ",\"Ends\":" + mesh(flap.ends) + ",\"Hull\":" + mesh(flap.hulls[0]) + "}");
            }
        }
        Console.WriteLine(failed == 0 ? "all wing checks passed" : failed + " wing checks failed");
        return failed == 0 ? 0 : 1;
    }
}
