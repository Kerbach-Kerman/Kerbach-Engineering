// Builds the fighter of the front page's pictures out of procedural parts, with the plugin's own code: a tail for the Spitfire cockpit, wings, tail surfaces,
// control surfaces and landing gear. Usage: mono aircraft.exe COCKPIT.txt OUT.json     (render.py writes COCKPIT.txt and calls this)
// COCKPIT.txt: the corners of the cockpit's faces, a line "x y z" each. Everything is in the cockpit part's axes: x to the side, y forward, z towards the belly.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using KerbachEngineering.Shapes;
using UnityEngine;

static class Aircraft
{
    static readonly StringBuilder Out = new StringBuilder("[");
    static string Text(params float[] f) { return "[" + string.Join(",", f.Select(x => x.ToString("0.#####", CultureInfo.InvariantCulture)).ToArray()) + "]"; }
    static string List(IEnumerable<string> l) { return "[" + string.Join(",", l.ToArray()) + "]"; }

    // way: from the mesh's own axes to the aircraft's; turned: whether it is a mirror image, so that the faces need turning over
    static void Add(string group, string look, MeshData m, Func<Vector3, Vector3> way, bool turned)
    {
        if (m.vertices.Count == 0) return;
        Vector3 zero = way(Vector3.zero);
        if (Out.Length > 1) Out.Append(",\n");
        Out.Append("{\"group\":\"" + group + "\",\"look\":\"" + look + "\",\"verts\":" + List(m.vertices.Select(v => { Vector3 p = way(v); return Text(p.x, p.y, p.z); }))
            + ",\"normals\":" + List(m.normals.Select(v => { Vector3 p = way(v) - zero; return Text(p.x, p.y, p.z); })) + ",\"uv\":" + List(m.uv.Select(v => Text(v.x, v.y)))
            + ",\"tris\":" + List(Enumerable.Range(0, m.triangles.Count / 3).Select(i => "[" + m.triangles[3 * i] + "," + m.triangles[3 * i + (turned ? 2 : 1)] + "," + m.triangles[3 * i + (turned ? 1 : 2)] + "]")) + "}");
    }

    static WingStation Rib(float at, float chord, float back, float up, float thick, string naca) { return new WingStation { at = at, chord = chord, back = back, up = up, thickness = thick, foil = Airfoil.Naca(naca) }; }

    // a wing with its control surfaces, each turned by so many degrees (tail down is plus)
    static void Wing(string name, WingShape wing, Func<Vector3, Vector3> way, bool turned, string[] names, float[] angles)
    {
        wing.Ready();
        WingBody body = wing.Build();
        Add(name, "skin", body.skin, way, turned); Add(name, "skin", body.ends, way, turned);
        for (int i = 0; i < names.Length; i++)
        {
            ControlBody c = ControlBuilder.Build(wing, wing.notches[i], false);
            float cos = Mathf.Cos(angles[i] * Mathf.Deg2Rad), sin = Mathf.Sin(angles[i] * Mathf.Deg2Rad);
            Func<Vector3, Vector3> on = v => way(c.origin + c.x * v.x + c.y * (v.y * cos + v.z * sin) + c.z * (v.z * cos - v.y * sin));
            Add(names[i], "skin", c.skin, on, turned); Add(names[i], "skin", c.ends, on, turned);
        }
    }

    // up: square to the surface it stands on, in the aircraft's axes (of the right side; the left one is its mirror image)
    static void Gear(string name, GearSize wanted, Vector3 at, Vector3 up, bool left)
    {
        Vector3 ahead = (Vector3.up - up * up.y).normalized, side = Vector3.Cross(up, ahead) * -1;
        if (side.x < 0) side = side * -1;
        GearSize size = wanted.Clone();
        size.up = new Vector3(-side.z, -up.z, -ahead.z); size.forward = new Vector3(side.y, up.y, ahead.y);         // the craft's, so that the wheel stays upright
        var g = new GearShape(size);
        Func<Vector3, Vector3> way = v => { Vector3 p = at + side * v.x + up * v.y + ahead * v.z; return left ? new Vector3(-p.x, p.y, p.z) : p; };
        foreach (GearShape.Place p in g.Pose(0, .3f, 0, 0))
        {
            GearShape.Place q = p;
            GearShape.Piece piece = g.pieces.Find(o => o.name == q.name);
            if (piece != null) Add(name, piece.name.EndsWith("Skin") ? "skin" : "gear", piece.mesh, v => way(q.at + q.turn.On(v)), left);
        }
    }

    static void Main(string[] args)
    {
        var faces = File.ReadAllLines(args[0]).Select(l => { float[] f = l.Split(' ').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }).ToList();
        const float Rear = -1.335f, Axis = -.084f, Long = 3.4f;             // the cockpit's rear attach point, and the length of the tail

        // the tail takes the shape of the cockpit's rear end, as "Match" does in the game
        List<Vector2> cloud = Outline.AtJoint(faces, Rear, 1).Select(p => new Vector2(p.x, p.y - Axis)).ToList();
        float wide, high;
        Outline outline = Outline.Fit(cloud, out wide, out high, true);
        SectionSize tail = SectionSize.Simple(Long, new Station { width = .11f, height = .52f, up = .16f, outline = Outline.Box(1) }, new Station { width = wide, height = high, outline = outline });
        Body body = tail.Build();
        Func<Vector3, Vector3> behind = v => new Vector3(v.x, v.y + Rear - Long / 2, v.z + Axis);
        Add("tail", "skin", body.skin, behind, false); Add("tail", "skin", body.ends, behind, false);
        Console.WriteLine("matched the cockpit: {0:0.000} m wide, {1:0.000} m high", wide, high);

        // the elliptical wing: the line at three tenths of the chord stays straight
        const float Span = 5.32f, Chord = 2.5f;
        Func<WingShape> main = () =>
        {
            var w = new WingShape { span = Span, smooth = true, roundTip = true };
            foreach (float at in new[] { 0, .2f, .4f, .58f, .74f, .87f, .95f, 1 })
            {
                float chord = Mathf.Max(.62f, Chord * Mathf.Sqrt(Mathf.Max(0, 1 - at * at * .97f)));
                w.stations.Add(Rib(at, chord, -.2f * (Chord - chord), Span * at * .105f, Mathf.Lerp(.132f, .07f, at), "2213"));
            }
            w.notches.Add(new WingNotch { from = .06f, to = .55f, hinge = .83f });
            w.notches.Add(new WingNotch { from = .57f, to = .9f, hinge = .79f });
            return w;
        };
        Func<WingShape> small = () =>
        {
            var w = new WingShape { span = 1.6f, smooth = true, roundTip = true };
            foreach (float at in new[] { 0, .35f, .65f, .85f, 1 }) { float chord = 1.22f * Mathf.Sqrt(1 - at * at * .8f); w.stations.Add(Rib(at, chord, -.1f * (1.22f - chord), 0, .1f, "0012")); }
            w.notches.Add(new WingNotch { from = .06f, to = 1, hinge = .6f });
            return w;
        };
        foreach (bool left in new[] { false, true })
        {
            float s = left ? -1 : 1; string side = left ? " left" : " right";
            Wing("wing" + side, main(), v => new Vector3(s * (v.x + .3f), v.y + .42f, v.z + .52f), left, new[] { "flap" + side, "aileron" + side }, new[] { 0, left ? 9f : -9f });
            Wing("tailplane" + side, small(), v => new Vector3(s * (v.x + .03f), v.y - 4.15f, v.z - .3f), left, new[] { "elevator" + side }, new[] { -6f });
            // the leg stands on the wing's underside, a third of the chord back
            WingShape under = main().Ready();
            Func<float, float, Vector3> skin = (a, x) => under.Point(a, x, under.Height(a, x, false)) + new Vector3(.3f, .42f, .52f);
            Vector3 foot = skin(.09f, .3f), normal = Vector3.Cross(skin(.13f, .3f) - foot, skin(.09f, .5f) - foot).normalized;
            Gear("gear" + side, GearPreset.All.First(p => p.name == "Spitfire IX").size, foot, normal.z > 0 ? normal * -1 : normal, left);
        }
        var fin = new WingShape { span = 1.42f, smooth = true, roundTip = true };
        foreach (float at in new[] { 0, .3f, .6f, .85f, 1 }) { float chord = 1.42f * Mathf.Sqrt(1 - at * at * .8f); fin.stations.Add(Rib(at, chord, .12f * (1.42f - chord), 0, .09f, "0010")); }
        fin.notches.Add(new WingNotch { from = .02f, to = 1, hinge = .5f });
        Wing("fin", fin, v => new Vector3(v.z, v.y - 4.76f, .02f - v.x), false, new[] { "rudder" }, new[] { 5f });
        Gear("tail wheel", GearPreset.All.First(p => p.name == "Tail wheel" && !p.size.folds).size, new Vector3(0, -3.95f, -.03f), Vector3.back, false);
        File.WriteAllText(args[1], Out.Append("]").ToString());
    }
}
