// Lays out a complete aircraft from our parts with the plugin's own code, and writes everything craft.py needs for the .craft file, the pictures and the
// weight and balance: every part's place and axes, saved fields, weight, wing area and meshes. One aircraft = one class like Spitfire.cs.
// Craft axes are those of the cockpit part, which is the root: x to the right, y forward, z towards the belly, metres. Right-hand rule: x = y cross z.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using KerbachEngineering.Shapes;
using UnityEngine;

/// <summary>Where a part is: its origin and its own axes, in craft axes.</summary>
struct Frame
{
    public Vector3 at, x, y, z;
    public Frame(Vector3 at, Vector3 y, Vector3 z) { this.at = at; this.y = y.normalized; this.z = (z - this.y * Vector3.Dot(z, this.y)).normalized; x = Vector3.Cross(this.y, this.z); }
    public static Frame Level(float x, float y, float z) { return new Frame(new Vector3(x, y, z), new Vector3(0, 1, 0), new Vector3(0, 0, 1)); }
    public Vector3 On(Vector3 v) { return at + x * v.x + y * v.y + z * v.z; }
    public Vector3 Way(Vector3 v) { return x * v.x + y * v.y + z * v.z; }
    static Vector3 M(Vector3 v) { return new Vector3(-v.x, v.y, v.z); }
    /// <summary>As KSP places the other one of a mirrored pair. keepX: a wing, whose model KSP then turns inside out (mirrorRefAxis 0,0,-1).</summary>
    public Frame Mirror(bool keepX) { return keepX ? new Frame { at = M(at), x = M(x), y = M(y), z = M(z) * -1 } : new Frame { at = M(at), x = M(x) * -1, y = M(y), z = M(z) }; }
}

class Piece
{
    public string id, part, parent, sym = "", node = "";                // node: "" = on the skin, else child's node,parent's node
    public Frame frame; public bool insideOut;                          // insideOut: KSP's mir = 1,1,-1
    public float mass, area; public Vector3 com, lift, normal;          // t, m2, craft axes
    public readonly SortedDictionary<string, SortedDictionary<string, string>> modules = new SortedDictionary<string, SortedDictionary<string, string>>();
    public readonly List<string> meshes = new List<string>();
    public Piece Set(string module, string field, object value)
    {
        if (!modules.ContainsKey(module)) modules[module] = new SortedDictionary<string, string>();
        modules[module][field] = value is float ? ((float)value).ToString("0.#####", CultureInfo.InvariantCulture) : value is Vector3 ? Craft.Text((Vector3)value) : value.ToString();
        return this;
    }
}

static class Craft
{
    public const float Skin = .0135f;                                   // t per m2, skinMass in the .cfg files
    public static readonly List<Piece> All = new List<Piece>();
    static string N(float f) { return f.ToString("0.######", CultureInfo.InvariantCulture); }
    public static string Text(Vector3 v) { return N(v.x) + "," + N(v.y) + "," + N(v.z); }
    static string Q(string s) { return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\""; }

    public static Piece Add(string id, string part, string parent, Frame frame) { var p = new Piece { id = id, part = part, parent = parent, frame = frame, com = frame.at }; All.Add(p); return p; }

    static void Mesh(Piece p, string look, MeshData m, Func<Vector3, Vector3> way, bool turned)
    {
        if (m.vertices.Count == 0) return;
        Vector3 zero = way(Vector3.zero);
        var t = new StringBuilder("{\"group\":" + Q(p.id) + ",\"look\":" + Q(look));
        t.Append(",\"verts\":[" + string.Join(",", m.vertices.Select(v => "[" + Text(way(v)) + "]").ToArray()) + "],\"normals\":[" + string.Join(",", m.normals.Select(v => "[" + Text(way(v) - zero) + "]").ToArray()) + "]");
        t.Append(",\"uv\":[" + string.Join(",", m.uv.Select(v => "[" + N(v.x) + "," + N(v.y) + "]").ToArray()) + "],\"tris\":[");
        for (int i = 0; i < m.triangles.Count; i += 3) t.Append((i > 0 ? ",[" : "[") + m.triangles[i] + "," + m.triangles[i + (turned ? 2 : 1)] + "," + m.triangles[i + (turned ? 1 : 2)] + "]");
        p.meshes.Add(t.Append("]}").ToString());
    }

    // ---- fuselage

    /// <summary>An outline from its top, belly and half its width, in craft axes, with the corners of a known outline stretched to fit.</summary>
    public static Station Section(Outline like, float at, float top, float belly, float half, float axis)
    {
        float high = like.points.Min(p => p.y), low = like.points.Max(p => p.y), wide = like.points.Max(p => p.x);
        var o = new Outline();
        for (int i = 0; i < like.points.Count; i++) o.Add(like.points[i].x / wide, (like.points[i].y - high) / (low - high) * 2 - 1, like.rounding[i]);
        return new Station { at = at, width = 2 * half, height = belly - top, up = -((top + belly) / 2 - axis), outline = o };
    }

    /// <summary>size.bay set: a bomb bay, whose doors layouts hold shut and open. Hung on another part's skin instead of a node: call Level on it.</summary>
    public static Piece Fuselage(string id, string parent, Frame frame, SectionSize size)
    {
        Body body = size.Build(); Bay bay = size.bay;
        Piece p = Add(id, bay != null ? "kerbachShape_procedural_bomb_bay" : "kerbachShape_procedural_fuselage", parent, frame);
        p.mass = (body.skinArea + 1.5f * body.doors.Sum(d => d.area)) * Skin; p.com = frame.On(body.skinCentre);
        Station rear = size.stations[0], front = size.stations[size.stations.Count - 1];
        const string M = "KerbachProceduralFuselage";
        p.Set(M, "length", size.length).Set(M, "smooth", size.smooth).Set(M, "shaped", 3).Set(M, "cuts", string.Join("|", size.stations.Skip(1).Take(size.stations.Count - 2).Select(s => s.ToString()).ToArray()));
        p.Set(M, "rearWidth", rear.width).Set(M, "rearHeight", rear.height).Set(M, "rearProfile", rear.outline).Set(M, "rearRake", rear.rake).Set(M, "rearSide", rear.side).Set(M, "rearUp", rear.up);
        p.Set(M, "frontWidth", front.width).Set(M, "frontHeight", front.height).Set(M, "frontProfile", front.outline).Set(M, "frontRake", front.rake).Set(M, "frontSide", front.side).Set(M, "frontUp", front.up);
        if (size.wall > 0) p.Set(M, "hollow", true).Set(M, "wall", size.wall).Set(M, "openRear", size.openRear).Set(M, "openFront", size.openFront);
        Mesh(p, "skin", body.skin, frame.On, false); Mesh(p, "skin", body.ends, frame.On, false);
        if (bay != null)
        {
            const string B = "KerbachBayDoors";
            p.Set(M, "keepRearCap", !size.openRear).Set(M, "keepFrontCap", !size.openFront);            // else a cap goes when something is joined there, and bombs roll out
            p.Set(B, "place", bay.place).Set(B, "width", bay.width).Set(B, "rear", bay.from).Set(B, "front", 1 - bay.to).Set(B, "kind", bay.kind).Set(B, "rows", bay.rows);
            foreach (Door door in body.doors) { Door d = door; Mesh(p, "skin shut", d.mesh, frame.On, false); Mesh(p, "skin open", d.mesh, v => frame.On(d.Moved(v, 1, 95)), false); }
        }
        return p;
    }

    /// <summary>A fuselage part that hangs on its parent's skin as it stands, not turned over; pair: and its mirror image on the left.</summary>
    public static Piece Hung(string id, string parent, Frame frame, SectionSize size, bool pair)
    {
        Piece first = null;
        foreach (bool left in pair ? new[] { false, true } : new[] { false })
        {
            string side = !pair ? "" : left ? " left" : " right";
            Piece p = Fuselage(id + side, All.Any(q => q.id == parent + side) ? parent + side : parent, left ? frame.Mirror(false) : frame, size).Set("part", "upright", true);
            if (pair) p.sym = id + (left ? " right" : " left");
            if (first == null) first = p;
        }
        return first;
    }

    /// <summary>The part of a section above or below a level: where the deck of a bomber meets its bomb bay.</summary>
    public static Station Split(Outline like, float at, float top, float belly, float half, float axis, float level, bool above)
    {
        float high = like.points.Min(p => p.y), low = like.points.Max(p => p.y), wide = like.points.Max(p => p.x), cut = high + (level - top) / (belly - top) * (low - high);
        var o = new Outline(); bool inside = above;
        if (!above) o.Add(0, cut, 0);
        for (int i = 0; i < like.points.Count; i++)
        {
            Vector2 p = like.points[i];
            if ((p.y <= cut) != above == inside)
            {
                Vector2 q = like.points[i - 1]; o.Add(q.x + (p.x - q.x) * (cut - q.y) / (p.y - q.y), cut, 0); inside = !inside;
            }
            if ((p.y <= cut) == above) o.Add(p.x, p.y, like.rounding[i]);
        }
        if (above) o.Add(0, cut, 0);
        return Section(o, at, above ? top : level, above ? level : belly, half * o.points.Max(p => p.x) / wide, axis);
    }

    // ---- parts with a model of their own

    /// <summary>A gun, rocket, box or engine as its .cfg has it. mass 0: balance.py reads the .cfg. pair: and its mirror image on the left; the parent's name then gets " right" and " left" if there are two of it.</summary>
    public static Piece Own(string id, string part, string parent, Frame frame, bool pair, float mass = 0, string look = "")
    {
        Piece first = null;
        foreach (bool left in pair ? new[] { false, true } : new[] { false })
        {
            string side = !pair ? "" : left ? " left" : " right";
            Piece p = Add(id + side, part, All.Any(q => q.id == parent + side) ? parent + side : parent, left ? frame.Mirror(false) : frame);
            if (pair) p.sym = id + (left ? " right" : " left");
            p.mass = mass; if (look != "") p.Set("ModulePartVariants", "selectedVariant", look);
            if (first == null) first = p;
        }
        return first;
    }

    // ---- wings

    public static WingStation Rib(float at, float front, float rear, float middle, float twist, float thick, string naca, float up = 0)
    {
        return new WingStation { at = at, chord = front - rear, back = middle - (front + rear) / 2, twist = twist, thickness = thick, foil = Airfoil.Naca(naca), up = up };
    }

    public class Control { public string id; public float from, to, inner, outer, travel; public bool pitch, yaw, roll, flap; }

    /// <summary>A wing, tailplane or fin with its control surfaces; pair: and its mirror image on the left.</summary>
    public static void Wing(string id, string parent, Frame frame, WingShape wing, bool pair, params Control[] controls) { Wing(id, parent, frame, wing, pair, 0, 1, controls); }

    /// <summary>tank: gasoline between the spars from the root to this share of the span, 0 for none; full: how full it is.</summary>
    public static void Wing(string id, string parent, Frame frame, WingShape wing, bool pair, float tank, float full, params Control[] controls)
    {
        foreach (Control c in controls) wing.notches.Add(new WingNotch { from = c.from, to = c.to, hinge = c.inner, outer = c.outer });
        wing.Ready();
        // KSP reads the shape back from the craft file, so work with exactly that
        string ribs = string.Join(";", wing.stations.Select(s => s.ToString()).ToArray());
        var read = new WingShape { span = wing.span, smooth = wing.smooth, roundTip = wing.roundTip, notches = wing.notches };
        foreach (string text in ribs.Split(';')) read.stations.Add(WingStation.Parse(text));
        read.Ready();
        WingBody body = read.Build();
        foreach (bool left in pair ? new[] { false, true } : new[] { false })
        {
            string side = !pair ? "" : left ? " left" : " right", twin = !pair ? "" : left ? " right" : " left";
            Func<Vector3, Vector3> way = v => { Vector3 q = frame.On(v); return left ? new Vector3(-q.x, q.y, q.z) : q; };
            Vector3 zero = way(Vector3.zero);
            Piece p = Add(id + side, "kerbachShape_procedural_wing", All.Any(q => q.id == parent + side) ? parent + side : parent, left ? frame.Mirror(true) : frame);
            p.insideOut = left; p.sym = pair ? id + twin : "";
            p.mass = body.skinArea * Skin; p.com = way(body.skinCentre); p.area = body.area; p.lift = way(body.quarter); p.normal = way(new Vector3(0, 0, -1)) - zero;
            const string M = "KerbachProceduralWing";
            p.Set(M, "span", wing.span).Set(M, "ribs", ribs).Set(M, "smooth", wing.smooth).Set(M, "roundTip", wing.roundTip).Set(M, "oneFoil", true).Set(M, "notches", string.Join(";", read.notches.Select(n => n.ToString()).ToArray()));
            if (tank > 0)
            {
                Vector3 centre; float room = read.Tank(tank, out centre) * .85f, most = room * .72f / .005f;       // tankUse, and FuelMix's weight per litre over KSP's per unit
                p.Set(M, "tank", true).Set(M, "tankReach", tank).Set("resource LiquidFuel", "amount", most * full).Set("resource LiquidFuel", "maxAmount", most);
                p.mass += room * .08f;
                p.Set("fuel", "at", way(centre));
                if (!left) Console.WriteLine("{0}: tank for {1:0} litres, {2:0} kg of fuel in it", id, room * 1000, most * full * 5);
            }
            Mesh(p, "skin", body.skin, way, left); Mesh(p, "skin", body.ends, way, left);
            for (int i = 0; i < controls.Length; i++)
            {
                Control c = controls[i];
                ControlBody b = ControlBuilder.Build(read, read.notches[i], false);
                var on = new Frame(frame.On(b.origin), frame.Way(b.y), frame.Way(b.z));
                Func<Vector3, Vector3> to = v => { Vector3 q = on.On(v); return left ? new Vector3(-q.x, q.y, q.z) : q; };
                Piece s = Add(c.id + side, "kerbachShape_procedural_control", p.id, left ? on.Mirror(false) : on);
                s.sym = pair ? c.id + twin : "";
                s.mass = b.skinArea * Skin; s.com = to(b.skinCentre); s.area = b.area; s.lift = to(new Vector3(b.middle.x, b.middle.y / 2, b.middle.z / 2)); s.normal = to(new Vector3(0, 0, -1)) - to(Vector3.zero);
                const string K = "KerbachProceduralControl", D = "ModuleControlSurface";
                s.Set(K, "onWing", true).Set(K, "from", c.from).Set(K, "to", c.to).Set(K, "inner", c.inner).Set(K, "outer", c.outer).Set(K, "grows", true).Set(K, "travel", c.travel);
                s.Set(K, "length", (c.to - c.from) * wing.span).Set(K, "innerDepth", (1 - c.inner) * read.Rib(c.from).chord).Set(K, "outerDepth", (1 - c.outer) * read.Rib(c.to).chord);
                s.Set(K, "wingSpan", wing.span).Set(K, "wingRibs", ribs).Set(K, "wingSmooth", wing.smooth).Set(K, "flipped", left);
                s.Set(D, "ignorePitch", !c.pitch).Set(D, "ignoreYaw", !c.yaw).Set(D, "ignoreRoll", !c.roll);
                if (c.flap) s.Set("flap", "is", true);
                Mesh(s, "skin", b.skin, to, left); Mesh(s, "skin", b.ends, to, left);
            }
        }
    }

    // ---- landing gear

    /// <summary>at: on the skin; up: square to it, into the aircraft.</summary>
    public static GearShape Gear(string id, string parent, string preset, GearSize wanted, Vector3 at, Vector3 up, bool pair, float brakes, bool steers)
    {
        GearShape first = null;
        foreach (bool left in pair ? new[] { false, true } : new[] { false })
        {
            Frame f = new Frame(at, up, new Vector3(0, 1, 0)); if (left) f = f.Mirror(false);
            GearSize size = wanted.Clone(); size.hand = left ? -1 : 1;
            size.up = new Vector3(-f.x.z, -f.y.z, -f.z.z); size.forward = new Vector3(f.x.y, f.y.y, f.z.y);     // the craft's up and forward, seen from the part
            var g = new GearShape(size); size = g.size;
            string side = !pair ? "" : left ? " left" : " right", twin = !pair ? "" : left ? " right" : " left";
            Piece p = Add(id + side, size.folds ? "kerbachGear_procedural_retract" : "kerbachGear_procedural_fixed", parent + side, f);
            p.sym = pair ? id + twin : ""; p.mass = g.mass; p.com = f.On(g.centre);
            const string M = "KerbachLandingGear";
            p.Set(M, "preset", preset).Set(M, "height", size.height).Set(M, "lean", size.lean).Set(M, "splay", size.splay).Set(M, "tire", size.tire).Set(M, "width", size.width).Set(M, "abreast", size.abreast).Set(M, "axles", size.axles);
            p.Set(M, "style", size.style).Set(M, "fold", size.fold).Set(M, "cover", size.cover).Set(M, "flat", size.flat).Set(M, "turn", size.turn).Set(M, "old", size.old).Set(M, "rating", size.rating).Set(M, "axle", size.axle);
            p.Set(M, "meet", true).Set(M, "upright", true).Set(M, "softness", 1f).Set(M, "seconds", 6f).Set(M, "hand", size.hand).Set(M, "craftUp", size.up).Set(M, "craftForward", size.forward);
            p.Set("ModuleWheelBrakes", "brakeTweakable", brakes).Set("ModuleWheelSteering", "steeringEnabled", steers);
            foreach (float fold in size.folds ? new[] { 0f, 1f } : new[] { 0f })
                foreach (GearShape.Place place in g.Pose(fold, fold > 0 ? 0 : GearShape.Sag * g.travel, 0, 0))
                {
                    GearShape.Place q = place; GearShape.Piece piece = g.pieces.Find(o => o.name == q.name);
                    if (piece != null) Mesh(p, (piece.name.EndsWith("Skin") ? "skin" : "gear") + (fold > 0 ? " folded" : ""), piece.mesh, v => f.On(q.at + q.turn.On(v)), false);
                }
            Vector3 wheel = f.On(g.wheels[0]);
            Console.WriteLine("{0}{1}: wheel's middle at {2:0.000} {3:0.000} {4:0.000}, ground unloaded {5:0.000}, spring {6:0.000}, reaches {7:0.000} into the surface when folded, {8:0} kg", id, side, wheel.x, wheel.y, wheel.z, wheel.z + size.tire / 2, g.travel, g.inside, g.mass * 1000);
            if (first == null) first = g;
        }
        return first;
    }

    // ---- what the cockpit gives

    public static List<Vector3> Faces(string file)
    {
        return File.ReadAllLines(file).Select(l => { float[] f = l.Split(' ').Select(s => float.Parse(s, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }).ToList();
    }

    /// <summary>The outline of the cockpit's end, as the fuselage's Match button reads it.</summary>
    public static Outline Match(List<Vector3> faces, float y, float way, float axis, out float wide, out float high)
    {
        return Outline.Fit(Outline.AtJoint(faces, y, way).Select(p => new Vector2(p.x, p.y - axis)).ToList(), out wide, out high, true);
    }

    /// <summary>The engine's cowl, as its Match button bends it. joint: as in the engine's .cfg.</summary>
    public static string Cowl(List<Vector3> faces, Vector3 engine, Vector3 joint)
    {
        List<Vector2> cloud = Outline.AtJoint(faces.Select(v => v - engine).ToList(), joint.y, -1).Select(p => new Vector2(p.x - joint.x, p.y - joint.z)).ToList();
        return Radii.Of(cloud).ToString();
    }

    /// <summary>Bends an engine's cowl to the nacelle or fuselage behind it, as its Match button would, and hands look.py the bent one. cowl: faces of its Cowl mesh; sides, under: as in the .cfg.</summary>
    public static void Fit(Piece engine, List<Vector3> cowl, Vector3 joint, List<Vector3> behind, float sides, float under)
    {
        string outline = Cowl(behind, engine.frame.at, joint); engine.Set("KerbachFittedCowl", "outline", outline);
        var fit = new CowlFit { joint = joint, belly = new Vector2(0, 1), sides = sides, under = under, chin = 1 };
        fit.Read(cowl); fit.target = Radii.Parse(outline);
        var m = new MeshData(); foreach (Vector3 v in cowl) { m.triangles.Add(m.vertices.Count); m.vertices.Add(fit.Move(v)); m.normals.Add(new Vector3(0, 0, 1)); m.uv.Add(new Vector2(0, 0)); }
        Mesh(engine, "cowl", m, engine.frame.On, false);
    }

    /// <summary>The skin of a fuselage part, every triangle corner in craft axes.</summary>
    public static List<Vector3> Skins(Frame frame, SectionSize size) { MeshData m = size.Build().skin; return m.triangles.Select(i => frame.On(m.vertices[i])).ToList(); }

    public static void Write(string file)
    {
        var t = new StringBuilder("[");
        foreach (Piece p in All)
        {
            if (t.Length > 1) t.Append(",\n");
            t.Append("{\"id\":" + Q(p.id) + ",\"part\":" + Q(p.part) + ",\"parent\":" + Q(p.parent ?? "") + ",\"sym\":" + Q(p.sym) + ",\"node\":" + Q(p.node) + ",\"insideOut\":" + (p.insideOut ? "true" : "false"));
            foreach (var v in new Dictionary<string, Vector3> { { "at", p.frame.at }, { "x", p.frame.x }, { "y", p.frame.y }, { "z", p.frame.z }, { "com", p.com }, { "lift", p.lift }, { "normal", p.normal } }) t.Append(",\"" + v.Key + "\":[" + Text(v.Value) + "]");
            t.Append(",\"mass\":" + N(p.mass) + ",\"area\":" + N(p.area) + ",\"modules\":{" + string.Join(",", p.modules.Select(m => Q(m.Key) + ":{" + string.Join(",", m.Value.Select(f => Q(f.Key) + ":" + Q(f.Value)).ToArray()) + "}").ToArray()) + "}");
            t.Append(",\"meshes\":[" + string.Join(",\n", p.meshes.ToArray()) + "]}");
        }
        File.WriteAllText(file, t.Append("]").ToString());
    }
}
