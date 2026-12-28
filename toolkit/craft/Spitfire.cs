// The Spitfire Mk IX: our cockpit and Merlin, everything else procedural. Sizes measured on scale drawings.
// Usage: mono spitfire.exe COCKPIT.txt OUT.json     (craft.sh writes COCKPIT.txt and calls this)
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

static class Spitfire
{
    static void Main(string[] args)
    {
        List<Vector3> faces = Craft.Faces(args[0]);
        const float Front = 1.335f, Rear = -1.335f, Axis = -.084f, Stern = -4.935f;      // the cockpit's attach points; the sternpost
        const float Real = 5.615f / 5.65f;                                              // the drawing's half span is 5.65 m, the aircraft's 5.615

        Craft.Add("cockpit", "kerbachCockpit_spitfire", null, Frame.Level(0, 0, 0));
        Vector3 joint = new Vector3(0, -1.475f, .12f), engine = new Vector3(0, Front, 0) - joint;
        Piece merlin = Craft.Add("engine", "kerbach_merlin", "cockpit", Frame.Level(engine.x, engine.y, engine.z));
        merlin.node = "bottom,top"; merlin.Set("KerbachFittedCowl", "outline", Craft.Cowl(faces, engine, joint));

        // rear fuselage: matches the cockpit in front, ends in the narrow sternpost
        float wide, high; Outline o = Craft.Match(faces, Rear, 1, Axis, out wide, out high);
        float length = Rear - Stern;
        var body = new SectionSize { length = length, smooth = true, openRear = true, openFront = true, stations = new List<Station>() };
        foreach (var s in new[] { new[] { Stern, -.52f, .105f, .03f }, new[] { -4.4f, -.565f, .18f, .095f }, new[] { -3.9f, -.588f, .25f, .2f }, new[] { -3.2f, -.628f, .355f, .259f }, new[] { -2.572f, -.674f, .441f, .308f }, new[] { -1.9f, -.72f, .535f, .356f } })
            body.stations.Add(Craft.Section(o, (s[0] - Stern) / length, s[1], s[2], s[3], Axis));
        body.stations.Add(new Station { at = 1, width = wide, height = high, outline = o });
        Craft.Fuselage("fuselage", "cockpit", Frame.Level(0, (Rear + Stern) / 2, Axis), body).node = "top,bottom";

        // wing: root rib inside the fuselage; 6 degrees up, 2 degrees nose up, and 2.5 degrees less at the tip
        const float Root = .3f, Tip = 5.65f, Mid = .661f;
        float up = 6 * Mathf.Deg2Rad, nose = 2 * Mathf.Deg2Rad;
        var wing = new WingShape { span = (Tip - Root) * Real, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { Root, 1.922f, -.6f }, new[] { 1.2f, 1.912f, -.562f }, new[] { 2.1f, 1.873f, -.495f }, new[] { 2.9f, 1.82f, -.365f }, new[] { 3.7f, 1.752f, -.165f }, new[] { 4.4f, 1.665f, .081f }, new[] { 4.9f, 1.561f, .32f }, new[] { 5.3f, 1.421f, .583f }, new[] { 5.5f, 1.29f, .772f }, new[] { 5.62f, 1.14f, .925f } })
        {
            float s = (r[0] - Root) / (5.62f - Root);
            wing.stations.Add(Craft.Rib(s, r[1], r[2], Mid, -2.5f * s, Mathf.Lerp(.132f, .06f, s), "2213"));
        }
        Vector3 ahead = new Vector3(0, Mathf.Cos(nose), -Mathf.Sin(nose)), belly = new Vector3(Mathf.Sin(up), Mathf.Sin(nose), Mathf.Cos(up));
        var at = new Frame(new Vector3(Root, Mid, .6f), ahead, belly);
        Craft.Wing("wing", "cockpit", at, wing, true,
            new Craft.Control { id = "flap", from = .1f, to = .465f, inner = .82f, outer = .8f, travel = 40, flap = true },
            new Craft.Control { id = "aileron", from = .47f, to = .829f, inner = .787f, outer = .836f, travel = 18, roll = true });

        // tailplane
        var tail = new WingShape { span = 1.57f, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { .04f, -3.985f, -5.234f }, new[] { .5f, -4.023f, -5.234f }, new[] { .9f, -4.121f, -5.203f }, new[] { 1.2f, -4.245f, -5.16f }, new[] { 1.4f, -4.385f, -5.099f }, new[] { 1.5f, -4.488f, -5.026f }, new[] { 1.57f, -4.61f, -4.92f } })
            tail.stations.Add(Craft.Rib((r[0] - .04f) / 1.53f, r[1], r[2], -4.61f, 0, .1f, "0010"));
        Craft.Wing("tailplane", "fuselage", Frame.Level(.04f, -4.61f, -.398f), tail, true, new Craft.Control { id = "elevator", from = .07f, to = .96f, inner = .644f, outer = .6f, travel = 23, pitch = true });

        // fin: starts at the bottom of the rudder, its lower front inside the fuselage
        var fin = new WingShape { span = 1.75f, smooth = true, roundTip = true };
        foreach (var r in new[] { new[] { .1f, -4.2f, -5.1f }, new[] { -.11f, -4.2f, -5.53f }, new[] { -.453f, -4.2f, -5.622f }, new[] { -.796f, -4.323f, -5.579f }, new[] { -1.139f, -4.507f, -5.438f }, new[] { -1.31f, -4.617f, -5.321f }, new[] { -1.482f, -4.752f, -5.193f }, new[] { -1.568f, -4.832f, -5.113f }, new[] { -1.65f, -4.93f, -5.01f } })
            fin.stations.Add(Craft.Rib((.1f - r[0]) / 1.75f, r[1], r[2], -4.65f, 0, .09f, "0010"));
        Craft.Wing("fin", "fuselage", new Frame(new Vector3(0, -4.65f, .1f), new Vector3(0, 1, 0), new Vector3(1, 0, 0)), fin, false, new Craft.Control { id = "rudder", from = 0, to = .9f, inner = .817f, outer = .415f, travel = 25, yaw = true });

        // main gear on the wing's underside, a point given by craft x and y
        wing.Ready();
        Func<float, float, Vector3> under = (x, y) => { float s = 0, c = .3f; for (int i = 0; i < 30; i++) { Vector3 p = at.On(wing.Point(s, c, wing.Height(s, c, false))); s += (x - p.x) / wing.span; c += (p.y - y) / 2.5f; } return at.On(wing.Point(s, c, wing.Height(s, c, false))); };
        Func<float, float, Vector3> square = (x, y) => { Vector3 a = under(x + .05f, y) - under(x - .05f, y), b = under(x, y + .05f) - under(x, y - .05f), n = Vector3.Cross(a, b).normalized; return n.z > 0 ? n * -1 : n; };
        GearSize main = GearPreset.All.First(p => p.name == "Spitfire IX").size.Clone();
        Vector3 foot = under(.68f, 1.28f);
        main.height = 1.88f - foot.z;                                                   // the ground is 1.82 m below the joint line once the springs carry the weight
        Craft.Gear("gear", "wing", "Spitfire IX", main, foot, square(.68f, 1.28f), true, 25, false);
        GearSize small = GearPreset.All.First(p => p.name == "Tail wheel" && !p.size.folds).size.Clone();
        small.height = .35f; small.rating = .4f;
        Craft.Gear("tail wheel", "fuselage", "Tail wheel", small, new Vector3(0, -4.5f, .16f), new Vector3(0, -.12f, -1), false, 0, true);

        // radiators behind the wheel wells
        foreach (bool left in new[] { false, true })
        {
            Vector3 top = under(1.5f, .17f); float x = left ? -1.5f : 1.5f;
            var duct = new SectionSize { length = .66f, wall = .012f, openFront = true, openRear = true, stations = new List<Station> { new Station { at = 0, width = .56f, height = .17f, up = 0, outline = Outline.Box(.3f) }, new Station { at = 1, width = .6f, height = .24f, outline = Outline.Box(.3f) } } };
            var f = new Frame(new Vector3(x, .17f, top.z + .075f), new Vector3(0, 1, -.035f), new Vector3((left ? 1 : -1) * -.105f, 0, 1));
            Craft.Fuselage(left ? "radiator left" : "radiator right", left ? "wing left" : "wing right", f, duct).sym = left ? "radiator right" : "radiator left";
        }
        Craft.Write(args[1]);
    }
}
