// The Lancaster B.I with a cookie and seven 500 lb bombs: our cockpit, engines, turrets and bombs, everything else procedural. Sizes measured on a 1:72 scale drawing.
// Usage: mono lancaster.exe COCKPIT.txt COWL.txt OUT.json    (faces.py kerbachCockpit_lancaster Skin, faces.py kerbach_merlin Cowl)
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class Lancaster
{
    // the cockpit's rear attach point; the bomb bay's rear end; the end of the fuselage; the floor above the bombs
    const float Rear = -3.167f, Aft = -9.3f, Stern = -17.07f, Axis = -.21f, Floor = .1f;

    static float[][] hull = { new[] { Stern, -1.19f, .4f, .56f }, new[] { -16.5f, -1.2f, .47f, .57f }, new[] { -14.5f, -1.29f, .67f, .7f }, new[] { -13, -1.37f, .8f, .78f }, new[] { -11.6f, -1.42f, .91f, .85f }, new[] { Aft, -1.46f, 1.05f, .885f },
        new[] { -7.5f, -1.5f, 1.12f, .885f }, new[] { -6, -1.52f, 1.16f, .885f }, new[] { -4.5f, -1.54f, 1.16f, .885f } };

    static void Main(string[] args)
    {
        List<Vector3> faces = Craft.Faces(args[0]), cowl = Craft.Faces(args[1]);
        Craft.Add("cockpit", "kerbachCockpit_lancaster", null, Frame.Level(0, 0, 0));

        // fuselage: a deck over the bomb bay, which hangs under it, and the rear. The real one has its floor there too, so the bombs hang just above the doors
        float wide, high; Outline o = Craft.Match(faces, Rear, 1, Axis, out wide, out high);
        Console.WriteLine("cockpit's rear end {0:0.000} wide, {1:0.000} high; outline {2}", wide, high, o);
        float top = Axis - high / 2, belly = Axis + high / 2, length = Rear - Aft;
        var over = new SectionSize { length = length, smooth = true, stations = new List<Station>() };
        var bay = new SectionSize { length = length, smooth = true, wall = .06f, bay = new Bay { place = 0, width = .36f, from = .025f, to = .975f, kind = Bay.Pair, rows = 1, thick = .045f }, stations = new List<Station>() };
        foreach (float[] s in hull.Where(s => s[0] >= Aft).Concat(new[] { new[] { Rear, top, belly, wide / 2 } }))
        {
            over.stations.Add(Craft.Split(o, (s[0] - Aft) / length, s[1], s[2], s[3], Axis, Floor, true));
            bay.stations.Add(Craft.Split(o, (s[0] - Aft) / length, s[1], s[2], s[3], .6f, Floor, false));
        }
        Craft.Fuselage("deck", "cockpit", Frame.Level(0, (Rear + Aft) / 2, Axis), over).Set("part", "autostrut", "Off").node = "top,bottom";
        Craft.Hung("bomb bay", "deck", Frame.Level(0, (Rear + Aft) / 2, .6f), bay, false).Set("ModuleAnimateGeneric", "group", "Custom02").Set("part", "autostrut", "Root");
        length = Aft - Stern;
        var tail = new SectionSize { length = length, smooth = true, stations = hull.Where(s => s[0] <= Aft).Select(s => Craft.Section(o, (s[0] - Stern) / length, s[1], s[2], s[3], Axis)).ToList() };
        Craft.Fuselage("rear fuselage", "deck", Frame.Level(0, (Aft + Stern) / 2, Axis), tail).Set("part", "autostrut", "Root").node = "top,bottom";
        // the shelf that carries the tail turret
        var shelf = new SectionSize { length = 1.1f, smooth = true, stations = new[] { new[] { 0, -.3f, .06f, .3f }, new[] { .2f, -.3f, .24f, .52f }, new[] { .5f, -.3f, .34f, .57f }, new[] { 1, -.3f, .4f, .56f } }.Select(s => Craft.Section(Outline.Box(.5f), s[0], s[1], s[2], s[3], .05f)).ToList() };
        Craft.Hung("turret shelf", "rear fuselage", Frame.Level(0, Stern - .55f, .05f), shelf, false);

        // wing: root rib inside the fuselage, flat to outside the inner engines, then 7 degrees up
        const float Side = .83f, Root = .5f, Bend = 4.4f, Tip = 15.55f, Lead = -2.53f, Mid = -4.98f, High = -.23f;
        float nose = 4.5f * Mathf.Deg2Rad;
        Func<float, float> rise = x => x <= Bend ? 0 : (x - Bend) * .125f, share = x => (x - Root) / (Tip - Root);
        var wing = new WingShape { span = Tip - Root, smooth = false, roundTip = true };
        foreach (var r in new[] { new[] { Root - Side, 0, 4.9f, .19f }, new[] { 2, 0, 4.92f, .19f }, new[] { Bend - Side, .02f, 4.9f, .185f }, new[] { 7, .52f, 4.6f, .165f }, new[] { 10.58f, 1.02f, 4.35f, .14f }, new[] { 12.3f, 1.27f, 4.15f, .13f }, new[] { 13.4f, 1.57f, 3.98f, .12f }, new[] { 14, 1.88f, 3.75f, .11f }, new[] { 14.45f, 2.2f, 3.42f, .1f }, new[] { Tip - Side, 2.72f, 2.95f, .1f } })
            wing.stations.Add(Craft.Rib(share(r[0] + Side), Lead - r[1], Lead - r[2], Mid, -2 * Mathf.Max(0, r[0] + Side - Bend) / (Tip - Bend), r[3], "23018", rise(r[0] + Side)));
        Craft.Wing("wing", "deck", new Frame(new Vector3(Root, Mid, High), new Vector3(0, Mathf.Cos(nose), -Mathf.Sin(nose)), new Vector3(0, Mathf.Sin(nose), Mathf.Cos(nose))), wing, true, .43f, .3f,
            new Craft.Control { id = "flap", from = share(.95f), to = share(3.02f), inner = .8f, outer = .8f, travel = 45, flap = true },
            new Craft.Control { id = "outer flap", from = share(Bend + .08f), to = share(7.2f), inner = .8f, outer = .84f, travel = 45, flap = true },
            new Craft.Control { id = "aileron", from = share(8.2f), to = share(13.1f), inner = .85f, outer = .79f, travel = 18, roll = true });
        foreach (string side in new[] { " right", " left" }) Craft.All.First(p => p.id == "wing" + side).Set("part", "autostrut", "Root");

        // nacelles and the engines on them, whose cowls bend to the nacelle
        var joint = new Vector3(0, -1.475f, .12f);
        Nacelle("inner", cowl, joint, new Vector3(3.64f, -.885f, -.18f), new[] { new[] { -7.38f, -.02f, .09f, .06f }, new[] { -7, .0f, .46f, .3f }, new[] { -6.3f, -.1f, .8f, .5f }, new[] { -5.4f, -.25f, .99f, .59f }, new[] { -4.4f, -.45f, 1.07f, .6f }, new[] { -3.5f, -.55f, 1.03f, .58f }, new[] { -2.9f, -.64f, .93f, .57f }, new[] { -2.36f, -.7f, .8f, .54f } });
        Nacelle("outer", cowl, joint, new Vector3(7.69f, -1.505f, -.5f), new[] { new[] { -5.6f, -.62f, -.38f, .1f }, new[] { -5.2f, -.75f, -.05f, .28f }, new[] { -4.5f, -.88f, .3f, .46f }, new[] { -3.7f, -.94f, .46f, .54f }, new[] { -2.98f, -1f, .53f, .54f } });

        // tailplane, with a fin on either end
        const float End = 5.05f, Hinge = -15.78f;
        var plane = new WingShape { span = End - .3f, smooth = false };
        plane.stations.Add(Craft.Rib(0, -14.45f, -17.05f, Hinge, 0, .15f, "0010")); plane.stations.Add(Craft.Rib(1, -14.76f, -16.5f, Hinge, 0, .12f, "0010"));
        Craft.Wing("tailplane", "rear fuselage", Frame.Level(.3f, Hinge, -.17f), plane, true, new Craft.Control { id = "elevator", from = .1f, to = .95f, inner = .512f, outer = .586f, travel = 25, pitch = true });
        // ten ribs, the most the plugin reads
        var fin = new WingShape { span = 3.68f, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { .67f, -15.42f, -15.85f }, new[] { .5f, -15.12f, -16.15f }, new[] { .25f, -14.92f, -16.32f }, new[] { 0, -14.8f, -16.41f }, new[] { -.5f, -14.72f, -16.47f }, new[] { -1, -14.73f, -16.42f }, new[] { -2, -14.93f, -16.23f }, new[] { -2.5f, -15.07f, -16.1f }, new[] { -2.8f, -15.24f, -15.95f }, new[] { -3.01f, -15.5f, -15.7f } })
            fin.stations.Add(Craft.Rib((.67f - r[0]) / 3.68f, r[1], r[2], -15.6f, 0, .09f, "0010"));
        Craft.Wing("fin", "tailplane", new Frame(new Vector3(End, -15.6f, .67f), new Vector3(0, 1, 0), new Vector3(1, 0, 0)), fin, true, new Craft.Control { id = "rudder", from = .2f, to = .9f, inner = .62f, outer = .7f, travel = 25, yaw = true });

        // wheels: one big one under each inner nacelle, folding back into it. The ground lies 3.1 m below the cockpit's middle under them and 1.55 m under the tail wheel
        GearSize main = GearPreset.All.First(p => p.name == "Bomber").size.Clone();
        main.tire = 1.55f; main.width = .5f; main.rating = 14; main.lean = 0; main.height = 2.25f;
        Craft.Gear("gear", "inner nacelle", "Bomber", main, new Vector3(3.64f, -2.95f, .92f), new Vector3(0, 0, -1), true, 25, false);
        GearSize small = GearPreset.All.First(p => p.name == "Tail wheel" && !p.size.folds).size.Clone();
        small.tire = .72f; small.width = .25f; small.rating = 4; small.height = .95f;
        Craft.Gear("tail wheel", "rear fuselage", "Tail wheel", small, new Vector3(0, -15.05f, .62f), new Vector3(0, -.09f, -1), false, 0, true);

        // turrets: y up, guns along -z
        Vector3 skyward = new Vector3(0, 0, -1), ahead = new Vector3(0, 1, 0);
        Craft.Own("nose turret", "kerbach_defiant_turret", "cockpit", new Frame(new Vector3(0, 2.202f, -.6f), skyward, -ahead), false, 0, "defiant").node = "bottom,turret";
        Craft.Own("upper turret", "kerbach_defiant_turret", "rear fuselage", new Frame(new Vector3(0, -10.75f, -1.43f), skyward, ahead), false, 0, "defiant");
        Craft.Own("tail turret", "kerbach_defiant_turret", "turret shelf", new Frame(new Vector3(0, -17.64f, -.3f), skyward, ahead), false, 0, "lancastertail");

        // bombs: z forward, y up, hung on the bay's ceiling
        float roof = Floor + .06f;
        Craft.Own("cookie", "kerbachBomb_hc4000", "bomb bay", new Frame(new Vector3(0, -4.9f, roof + .432f), skyward, ahead), false);
        int n = 0;
        foreach (float y in new[] { -3.95f, -5.85f, -7.75f }) Craft.Own("bomb " + ++n, "kerbachBomb_gp500", "bomb bay", new Frame(new Vector3(.58f, y, roof + .199f), skyward, ahead), true);
        Craft.Own("bomb 4", "kerbachBomb_gp500", "bomb bay", new Frame(new Vector3(0, -7.5f, roof + .199f), skyward, ahead), false);
        Craft.Write(args[2]);
    }

    /// <summary>engine: its own middle, on the propeller's line. The last section is the joint with the engine.</summary>
    static void Nacelle(string id, List<Vector3> cowl, Vector3 joint, Vector3 engine, float[][] sections)
    {
        float front = engine.y + joint.y, axis = engine.z + joint.z, stern = sections[0][0], length = front - stern;
        var s = new SectionSize { length = length, smooth = true, stations = sections.Select(q => Craft.Section(Outline.Box(.9f), (q[0] - stern) / length, q[1], q[2], q[3], axis)).ToList() };
        s.stations.Last().at = 1;
        Frame middle = Frame.Level(engine.x, (front + stern) / 2, axis);
        Craft.Hung(id + " nacelle", "wing", middle, s, true);
        Craft.Own(id + " engine", "kerbach_merlin", id + " nacelle", Frame.Level(engine.x, engine.y, engine.z), true, 1.03f, "Standard");
        foreach (Piece p in Craft.All.Where(p => p.id.StartsWith(id + " ")))
        {
            p.Set("part", "autostrut", "Grandparent"); if (p.part != "kerbach_merlin") continue;
            p.node = "bottom,top"; Craft.Fit(p, cowl, joint, Craft.Skins(p.id.EndsWith("left") ? middle.Mirror(false) : middle, s), .77f, .77f);
        }
    }
}
