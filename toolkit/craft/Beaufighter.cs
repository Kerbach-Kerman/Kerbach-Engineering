// The Beaufighter TF Mk X with torpedo, rockets and cannons: our cockpit, engines and weapons, everything else procedural. Sizes measured on a scale drawing (17.63 m span).
// Usage: mono beaufighter.exe COCKPIT.txt OUT.json
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class Beaufighter
{
    static void Main(string[] args)
    {
        List<Vector3> faces = Craft.Faces(args[0]);
        const float Rear = -1.4f, Axis = -.347f, Stern = -9.85f;                        // the cockpit's rear attach point; the end of the fuselage
        Craft.Add("cockpit", "kerbachCockpit_beaufighter", null, Frame.Level(0, 0, 0));

        // fuselage: matches the cockpit in front, narrows to the rudder's hinge
        float wide, high; Outline o = Craft.Match(faces, Rear, 1, Axis, out wide, out high);
        float length = Rear - Stern;
        var body = new SectionSize { length = length, smooth = true, openRear = true, openFront = true, stations = new List<Station>() };
        foreach (var s in new[] { new[] { Stern, -.5f, .2f, .05f }, new[] { -9f, -.66f, .335f, .19f }, new[] { -8f, -.71f, .43f, .33f }, new[] { -7f, -.82f, .5f, .45f }, new[] { -6f, -.94f, .565f, .57f }, new[] { -4.9f, -1.08f, .635f, .635f }, new[] { -3.9f, -1.19f, .68f, .685f }, new[] { -2.6f, -1.3f, .68f, .71f } })
            body.stations.Add(Craft.Section(o, (s[0] - Stern) / length, s[1], s[2], s[3], Axis));
        body.stations.Add(new Station { at = 1, width = wide, height = high, outline = o });
        Craft.Fuselage("fuselage", "cockpit", Frame.Level(0, (Rear + Stern) / 2, Axis), body).node = "top,bottom";

        // wing: root rib inside the fuselage, flat to the engines, then 7 degrees up. In one piece, so that it bends little
        const float Root = .4f, Bend = 3.4f, Tip = 8.8f, Mid = -1.85f, High = -.09f;
        float nose = 1.5f * Mathf.Deg2Rad;
        Func<float, float> rise = x => x <= Bend ? 0 : (x - Bend) * .127f;
        var wing = new WingShape { span = Tip - Root, smooth = false, roundTip = true };
        foreach (var r in new[] { new[] { Root, -.18f, -3.54f, .175f }, new[] { 2, -.18f, -3.46f, .175f }, new[] { Bend, -.2f, -3.38f, .17f }, new[] { 5.6f, -.5f, -2.96f, .15f }, new[] { 8, -.85f, -2.52f, .11f }, new[] { 8.4f, -.97f, -2.4f, .1f }, new[] { 8.65f, -1.16f, -2.15f, .09f }, new[] { Tip, -1.42f, -1.85f, .09f } })
            wing.stations.Add(Craft.Rib((r[0] - Root) / (Tip - Root), r[1], r[2], Mid, -2 * Mathf.Max(0, r[0] - Bend) / (Tip - Bend), r[3], "2417", rise(r[0])));
        Func<float, float> share = x => (x - Root) / (Tip - Root);
        Craft.Wing("wing", "fuselage", new Frame(new Vector3(Root, Mid, High), new Vector3(0, Mathf.Cos(nose), -Mathf.Sin(nose)), new Vector3(0, Mathf.Sin(nose), Mathf.Cos(nose))), wing, true, .2f, .6f,
            new Craft.Control { id = "flap", from = share(.95f), to = share(3.33f), inner = .82f, outer = .82f, travel = 40, flap = true },
            new Craft.Control { id = "outer flap", from = share(3.48f), to = share(5.5f), inner = .82f, outer = .82f, travel = 40, flap = true },
            new Craft.Control { id = "aileron", from = share(5.6f), to = share(8), inner = .8f, outer = .75f, travel = 18, roll = true });
        foreach (string side in new[] { " right", " left" }) Craft.All.First(p => p.id == "wing" + side).Set("part", "autostrut", "Root");

        // engines on the wing, in the nacelle that droops behind to take the wheel
        Piece engine = Craft.Own("engine", "kerbach_hercules", "wing", Frame.Level(2.63f, .78f, -.02f), true, 1.2f, "Nacelle");
        foreach (Piece p in Craft.All.Where(p => p.id.StartsWith("engine "))) p.Set("part", "autostrut", "Grandparent");

        // tailplane: 11 degrees up, 1.5 nose down, which holds the wing at about 3 degrees hands off
        float up = 10.9f * Mathf.Deg2Rad;
        var tail = new WingShape { span = 3.09f, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { .1f, -8.57f, -10.1f }, new[] { .35f, -8.57f, -10.24f }, new[] { 1.2f, -8.57f, -10.19f }, new[] { 2, -8.58f, -10.09f }, new[] { 2.45f, -8.61f, -9.97f }, new[] { 2.75f, -8.72f, -9.82f }, new[] { 3, -8.92f, -9.6f }, new[] { 3.13f, -9.18f, -9.34f } })
            tail.stations.Add(Craft.Rib((r[0] - .1f) / 3.03f, r[1], r[2], -9.4f, 0, .1f, "0010"));
        Craft.Wing("tailplane", "fuselage", new Frame(new Vector3(.1f, -9.4f, -.72f), new Vector3(0, 1, .026f), new Vector3(Mathf.Sin(up), 0, Mathf.Cos(up))), tail, true, new Craft.Control { id = "elevator", from = .13f, to = .83f, inner = .56f, outer = .62f, travel = 28, pitch = true });

        // fin: starts at the bottom of the rudder, its lower front inside the fuselage
        var fin = new WingShape { span = 2.39f, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { .15f, -8.6f, -10.6f }, new[] { 0, -8.45f, -10.88f }, new[] { -.5f, -8.35f, -10.95f }, new[] { -1, -8.6f, -10.82f }, new[] { -1.5f, -9.03f, -10.6f }, new[] { -1.9f, -9.47f, -10.42f }, new[] { -2.1f, -9.73f, -10.28f }, new[] { -2.24f, -9.95f, -10.12f } })
            fin.stations.Add(Craft.Rib((.15f - r[0]) / 2.39f, r[1], r[2], -9.6f, 0, .09f, "0010"));
        Craft.Wing("fin", "fuselage", new Frame(new Vector3(0, -9.6f, .15f), new Vector3(0, 1, 0), new Vector3(1, 0, 0)), fin, false, new Craft.Control { id = "rudder", from = .02f, to = .82f, inner = .635f, outer = .3f, travel = 25, yaw = true });

        // wheels, set into the nacelle's underside, which rises to the rear; the leg leans forward again. The ground lies 2.34 m below the cockpit's middle under the main wheels and .8 m under the tail wheel, 10.7 degrees nose up
        GearSize main = GearPreset.All.First(p => p.name == "Bomber").size.Clone();
        main.tire = 1; main.width = .34f; main.rating = 5; main.lean = 4.5f; main.height = 1.8f;
        Craft.Gear("gear", "wing", "Bomber", main, new Vector3(2.63f, -.35f, .62f), new Vector3(0, .1f, -1), true, 25, false);
        GearSize small = GearPreset.All.First(p => p.name == "Tail wheel" && p.size.folds).size.Clone();
        small.tire = .45f; small.width = .16f; small.rating = 1.6f; small.height = .5f;
        Craft.Gear("tail wheel", "fuselage", "Tail wheel", small, new Vector3(0, -8.4f, .39f), new Vector3(0, -.09f, -1), false, 0, true);

        // weapons. A gun's own axes: z back, y up. Rockets and torpedo: z forward, y up
        Vector3 skyward = new Vector3(0, 0, -1), ahead = new Vector3(0, 1, 0);
        Craft.Own("inner cannon", "kerbach_hispano", "cockpit", new Frame(new Vector3(.2f, -.1f, .42f), skyward, -ahead), true, .058f, "GunPort");
        Craft.Own("outer cannon", "kerbach_hispano", "cockpit", new Frame(new Vector3(.45f, -.5f, .42f), skyward, -ahead), true, .058f, "GunPort");
        for (int i = 0; i < 6; i++) Craft.Own("shells " + (i + 1), "kerbachAmmo_20mm", "fuselage", new Frame(new Vector3(0, -3.2f - .45f * i, .56f), skyward, ahead), false);
        Craft.Own("torpedo", "kerbachTorpedo_mark12", "cockpit", new Frame(new Vector3(0, -1.35f, .65f + .235f), skyward, ahead), false);
        int n = 0;
        foreach (float x in new[] { 4.72f, 5.12f, 5.52f, 5.92f })
            Craft.Own("rocket " + ++n, "kerbachRocket_rp3", "wing", new Frame(new Vector3(x, -.75f, High - rise(x) + .345f - .039f * (x - 4.72f)), new Vector3(.126f, 0, -1), ahead), true);
        Craft.Write(args[1]);
    }
}
