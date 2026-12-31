// Engines for the designer window: tabs, choices, drawing and figures of a design. No Unity scene, so tests draw it outside KSP.
// Drawing: centimetres, x backwards from the middle of the front bank of cylinders, as in EngineBuilder.cs, whose measures it uses; a pusher is that
// drawing turned round, as its model is.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class EngineFamily : DesignFamily
    {
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        static readonly string[] EraWords = { "ww1", "interwar", "ww2early", "ww2late", "postwar" };
        const string Marker = "kerbachOption_";                 // toolkit/designer_parts.py makes these parts

        public static readonly EngineFamily One = new EngineFamily();

        /// <summary>The part for a layout and era.</summary>
        public static string PartName(string layout, int era) { return "kerbachDesign_" + layout.ToLowerInvariant() + "_" + EraWords[era]; }

        public override string Header { get { return "Engine designer"; } }
        public override string FirstTab { get { return "cyl"; } }
        public override string Name(string design) { int real = EnginePreset.Of(design); return real >= 0 ? EnginePreset.All[real].name : EngineDesign.Parse(design).Name; }
        public override string Get(string design, string key)
        {
            if (key == "real") return EnginePreset.Of(design).ToString(Plain);
            EngineDesign d = EngineDesign.Parse(design);
            return key == "shape" ? d.Begun.ToString(Plain) : d.Get(key);
        }

        public override string Set(string design, string key, string value)
        {
            if (key == "real") return EnginePreset.All[int.Parse(value, Plain)].design;
            EngineDesign d = EngineDesign.Parse(design);
            if (key == "shape") d.Begin(int.Parse(value, Plain)); else if (key == "layout") d.Lay(value); else if (key == "at" && value == "mid" && d.at != "mid" || key == "midlook" && value == "2" && !d.HasRing) d.Middle(); else d.Set(key, value);
            d.Tidy();
            return d.ToString();
        }

        static Row Pick(string key, string title, params Option[] options) { return new Row { key = key, title = title, options = options.ToList() }; }
        static Row Slide(string key, string title, float least, float most, float step, string text) { return new Row { key = key, title = title, least = least, most = most, step = step, text = text }; }
        static string N(float number, int decimals = 0) { return number.ToString("N" + decimals, Plain); }

        public override List<DesignTab> Tabs(string design)
        {
            EngineDesign d = EngineDesign.Parse(design);
            Func<string, string, Row[], DesignTab> tab = (id, title, rows) => new DesignTab { id = id, title = title, rows = rows.ToList() };
            const string Later = "Not built yet", Closed = "The turning ring closes the front";
            var cooling = d.liquid == 0
                ? Pick("cool", "Air flow", new Option("open", "Open front"), new Option("flaps", "Cooling flaps", null, Marker + "coolingFlaps"), new Option("fan", "Cooling fan", null, Marker + "coolingFan"))
                : Pick("cool", "Radiator", new Option("ring", "Ring in front", null, Marker + "radiatorRing", d.HasFuselage ? Closed : null), new Option("chin", "Under the chin", null, Marker + "radiatorChin"), new Option("sides", "Both sides", null, Marker + "radiatorChin"), new Option("flat", "Flat front", "like a car's", null, d.HasFuselage ? Closed : null), new Option("pod", "Hanging pod", null, Marker + "radiatorChin"), new Option("away", "Elsewhere", "in a wing or the belly", Marker + "radiatorAway"));
            Func<string, string, string[], Row> list = (key, title, names) => Pick(key, title, names.Select((n, i) => new Option(i, n)).ToArray());
            Func<string, string, float, float, float, string, Row> share = (key, title, least, most, step, text) => Slide(key, title, least, most, step, text);
            Func<float, string> percent = v => "<b>" + N(v * 100) + " %</b>";
            const string Without = "Needs a cowling"; float k = d.Size;
            Row bare = new Row { key = "none", title = "", text = "No cowling: choose one in the tab Cowling" };
            var cowl = new List<Row> { Pick("cover", "Cowling", new Option(0, "None", "all to be seen"), d.Vee ? new Option(1, "Open top", "cylinders show", PartName(d.layout, 1)) : new Option(1, "Ring", "open behind", PartName(d.layout, 1)), new Option(2, "Closed", "down to the joint", PartName(d.layout, 1))),
                Pick("shape", "Start from", d.Shapes.Select((c, i) => new Option(i, c.name)).ToArray()) };
            if (d.cover > 0) cowl.Add(list("lip", "Front color", EngineDesign.Colors));
            var shape = d.cover == 0 ? new[] { bare } : new[] {
                share("mouth", "Opening", .3f, .95f, .01f, percent(d.mouth) + " of the width"), share("reach", "Nose", .2f, 1.6f, .02f, "<b>" + N(d.reach * k, 2) + " m</b> ahead of the cylinders"),
                share("curve", "Curve", .1f, 1.8f, .02f, "<b>" + N(d.curve * k, 2) + " m</b> long"), share("round", "Bluntness", 1, 4, .1f, "<b>" + (d.round < 1.4f ? "Cone" : d.round < 2.3f ? "Round" : d.round < 3 ? "Blunt" : "Boxy") + "</b>"),
                share("wide", "Width", 1, 1.5f, .01f, percent(d.wide) + " of the tightest fit"), share("deep", "Belly", 0, .7f, .01f, d.deep > 0 ? "<b>" + N(d.deep * 100) + " %</b> deeper below" : "<b>None</b>"),
                share("square", "Outline", 2, 6, .1f, "<b>" + (d.square < 2.3f ? "Oval" : d.square < 3 ? "Rounded" : "Boxy") + "</b>"), share("rear", "Rear width", .6f, 1.5f, .01f, percent(d.rear) + " of the front"), share("tail", "Extra length", 0, 2, .05f, d.tail > 0 ? "<b>" + N(d.tail, 2) + " m</b>" : "<b>As short as it can be</b>") }.Where(r => (d.cover == 2 || r.key != "rear" && r.key != "tail") && (d.Vee || r.key != "square")).ToArray();
            var more = new List<Row> { list("stacks", "Exhausts", d.Vee ? EngineDesign.VStacks : EngineDesign.Stacks) };
            if (d.cover > 0) { more.Add(list("scoop", "Air scoops", EngineDesign.Scoops)); if (d.scoop > 0) more.Add(share("scoopsize", "Scoop size", .5f, 2.5f, .05f, percent(d.scoopsize))); more.Add(Pick("bumps", "Bumps", new Option(0, "None"), new Option(1, d.Vee ? "Over each bank" : "Over each cylinder"))); }
            else more.Add(new Row { key = "none", title = "Scoops, bumps", text = Without });
            var core = new List<Row>();
            if (d.liquid == 0 || d.cool == "away") core.Add(new Row { key = "none", title = "", text = d.liquid == 0 ? "Cooled by air: choose Liquid in the tab Cooling" : "The radiator is elsewhere on the aircraft" });
            else
            {
                bool ring = d.cool == "ring", flat = d.cool == "flat"; core.Add(list("radcore", "Core", EngineDesign.Cores)); core.Add(share("radsize", "Size", .5f, 2, .05f, percent(d.radsize)));
                if (!ring) { core.Add(share("radwide", "Width", .5f, 2, .05f, percent(d.radwide) + " against height")); core.Add(share("radround", "Outline", 2, 5, .1f, "<b>" + (d.radround < 2.4f ? "Oval" : d.radround < 3.4f ? "Rounded" : "Boxy") + "</b>")); }
                core.Add(share("radlong", ring ? "Depth" : "Length", .5f, 2, .05f, percent(d.radlong)));
                if (!ring && !flat) core.Add(share("radplace", "Place", 0, 1, .05f, d.radplace < .05f ? "<b>As far forward as it can be</b>" : percent(d.radplace) + " of the way back"));
                if (d.cover == 2 || !ring && !flat || d.radcore == 3) core.Add(share("radflap", d.radcore == 3 ? "Flaps, shutters" : "Flaps", 0, 1, .05f, d.radflap < .05f ? "<b>Shut</b>" : percent(d.radflap) + " open"));
            }
            // behind the cowling: a nacelle, or the fuselage look for a propeller in the middle
            string closed = d.cover == 2 ? null : "Needs a closed cowling"; var body = new List<Row>();
            if (d.at == "mid")
            {
                // the two older looks stay on engines that have them, and can't be chosen any more
                if (!d.HasRing) body.Add(Pick("midlook", "Look", new Option(d.midlook, "As it was built", "an older look"), new Option(2, "Spinner ring", "between two parts")));
                else body.AddRange(new[] { Pick("inside", "Engine", new Option(0, "Behind the ring", "out of sight in that part"), new Option(1, "Ahead of the ring", "out of sight in that part")), share("midring", "Ring width", .7f, 1.3f, .01f, percent(d.midring) + " of the parts beside it"), share("midlong", "Blend", .05f, 1, .05f, "<b>" + N(d.midlong, 2) + " m</b> on either side"),
                    new Row { key = "none", title = "Ends", text = "Take the shape of the attached parts by themselves" } });
                if (d.HasFuselage) body.AddRange(new[] { share("midring", "Ring width", .45f, 1.1f, .01f, percent(d.midring) + " of the cowling"), share("midlong", "Length", .3f, 3, .05f, "<b>" + N(d.midlong, 2) + " m</b>"), share("midrear", "Rear width", .4f, 1.3f, .01f, percent(d.midrear) + " of the ring") });
            }
            else
            {
                body.Add(Pick("nacelle", "Tail", new Option(0, "Stubby", "flat end"), new Option(1, "Stretcher", "straight nacelle", PartName(d.layout, 1), closed), new Option(2, "Sloucher", "tail rises to the wing", PartName(d.layout, 1), closed)));
                if (d.HasNacelle) { body.Add(share("naclong", "Length", .4f, 2, .05f, "<b>" + N(EngineBuilder.NacelleLong * d.naclong * k, 2) + " m</b>")); if (d.nacelle == 2) body.Add(share("naclift", "Tail height", -1.5f, 1.5f, .05f, percent(d.naclift))); body.Add(share("nacround", "Bluntness", 1.3f, 4, .1f, "<b>" + (d.nacround < 1.8f ? "Pointed" : d.nacround < 2.8f ? "Round" : "Blunt") + "</b>")); }
            }
            var spinner = new List<Row> { Pick("spin", "Spinner", new Option(0, "Hub only"), new Option(1, "Spinner")) };
            if (d.spin == 1) spinner.AddRange(new[] { share("spinwide", "Width", .8f, 2.6f, .05f, percent(d.spinwide)), share("spinlong", "Length", .2f, 2, .02f, percent(d.spinlong)), share("spinround", "Bluntness", 1, 3, .1f, "<b>" + (d.spinround < 1.3f ? "Cone" : d.spinround < 2.2f ? "Round" : "Blunt") + "</b>"),
                list("spincolor", "Color", EngineDesign.Colors) });
            if (d.HasRing)
            {
                Row unseen = new Row { key = "none", title = "", text = "Out of sight: only the ring between your two parts is built" };
                cowl = new List<Row> { unseen }; shape = new[] { unseen }; core = new List<Row> { unseen }; more = new List<Row> { unseen }; cooling = unseen;
                spinner = new List<Row> { Pick("spin", "Ring", new Option(0, "Like the aircraft"), new Option(1, "Its own color")) }; if (d.spin == 1) spinner.Add(list("spincolor", "Color", EngineDesign.Colors));
            }
            return new List<DesignTab> {
                tab("real", "Real engines", new[] { new Row { key = "real", title = "Real engines", search = true, options = EnginePreset.All.Select((p, i) => new Option(i, p.name, p.about) { era = EngineDesign.Parse(p.design).era, country = p.country }).ToList() } }),
                tab("layout", "Layout", new[] {
                    Pick("layout", "Layout", new Option("Radial", "Radial", "cylinders in a circle", PartName(EngineDesign.Radial, d.era)), new Option("Rotary", "Rotary", "the whole engine spins", null, Later), new Option("Inline", "Inline", "one bank", null, Later), new Option("V", "V", "two banks", PartName(EngineDesign.V, d.era)),
                        new Option("InvV", "Upside-down V", "cylinders hang below", PartName(EngineDesign.InvertedV, d.era)), new Option("Flat", "Flat", "low and wide", null, Later), new Option("W", "W", "three banks", null, Later), new Option("X", "X", "four banks", null, Later),
                        new Option("H", "H", "two flat engines", null, Later), new Option("Opp", "Opposed piston", "diesel", null, Later)),
                    Pick("era", "Era", EngineDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(d.layout, i))).ToArray()) }),
                tab("cyl", "Cylinders", new[] {
                    Slide("per", "Per bank", 1, 9, 1, "<b>" + d.per + "</b> × " + d.banks + " = " + d.Cylinders + " in all"),
                    d.Vee ? Slide("vee", "V angle", 40, 90, 5, "<b>" + N(d.vee) + "°</b> between the banks") : Pick("banks", "Banks", Enumerable.Range(1, 4).Select(n => new Option(n, n.ToString(), null, null, n > 1 && d.per == 1 ? "One cylinder has one bank" : null)).ToArray()),
                    Slide("lit", "Displacement", .5f, 4, .1f, "<b>" + N(d.lit, 1) + " litres</b> each, " + N(d.Litres, 1) + " in all"),
                    Slide("boost", "Tuning", .5f, 2, .01f, "<b>" + N(d.boost * 100) + " %</b> of the usual power") }.Concat(d.Vee ? new[] { list("tint", "Covers", EngineDesign.Colors.Select((c, i) => i == 0 ? "White" : c).ToArray()) } : new Row[0]).ToArray()),
                tab("sup", "Supercharger, turbo", new[] {
                    Pick("sup", "Supercharger", new Option(0, "None"), new Option(1, "One stage", "good at medium height", Marker + "supercharger1"), new Option(2, "Two stages", "good up high", Marker + "supercharger2")),
                    Pick("speeds", "Speeds", new Option(1, "One"), new Option(2, "Two", "a second gear for thin air", null, d.sup == 1 ? null : d.sup == 2 ? "Two stages have it built in" : "Needs a supercharger")),
                    Pick("turbo", "Turbocharger", new Option(0, "None"), new Option(1, "One", "driven by the exhaust", Marker + "turbo1"), new Option(2, "Two", "above " + N(Numbers.TurboHorsepower) + " horsepower", Marker + "turbo2")) }),
                tab("cool", "Cooling", new[] { Pick("liquid", "Cooled by", new Option(0, "Air", "more hit points"), new Option(1, "Liquid", "more power per litre")), cooling }),
                tab("drive", "Drivetrain", new[] {
                    Pick("at", "Propeller", new Option("front", "In front", "tractor"), new Option("rear", "Behind", "pusher"), new Option("mid", "In the middle", "a ring between two parts", Marker + "propellerMiddle")),
                    d.HasRing ? new Row { key = "none", title = "Shaft length", text = "The engine sits next to the ring" } : Slide("shaft", "Shaft length", 0, 4, .1f, d.shaft > 0 ? "<b>" + N(d.shaft, 1) + " m</b>" : "<b>None</b>") }.Concat(d.Vee ? new[] { share("gearup", "Gear height", 0, .3f, .01f, d.gearup > 0 ? "<b>" + N(d.gearup * k * 100) + " cm</b> " + (d.layout == EngineDesign.V ? "above" : "below") + " the crankshaft" : "<b>On the crankshaft</b>, no gear") } : new Row[0]).ToArray()),
                tab("prop", "Propeller", new[] {
                    Slide("dia", "Diameter", 1.5f, 6, .1f, "<b>" + N(d.dia, 1) + " m</b>"),
                    Pick("blades", "Blades", Enumerable.Range(1, 6).Select(n => new Option(n, n.ToString(), null, n == 2 ? null : Marker + "blades" + n)).ToArray()),
                    Pick("contra", "Propellers", new Option(0, "One"), new Option(1, "Two, contra-rotating", null, Marker + "contra")),
                    Slide("chord", "Blade width", .6f, 1.8f, .05f, percent(d.chord)) }),
                tab("spin", "Spinner", spinner.ToArray()), tab("cowl", "Cowling", cowl.ToArray()), tab("shape", "Cowling shape", shape), tab("rad", "Radiator", core.ToArray()), tab("body", d.at == "mid" ? "Spinner ring" : "Nacelle", body.ToArray()), tab("more", "Exhausts, scoops", more.ToArray()) };
        }

        /// <summary>The parts that unlock what a design uses; for strategy mods, and saved with the craft.</summary>
        public List<string> Used(string design)
        {
            var used = new List<string>();
            foreach (DesignTab tab in Tabs(design)) foreach (Row row in tab.rows) if (row.options != null)
            {
                string now = Get(design, row.key); Option option = row.options.Find(o => o.value == now);
                if (option != null && option.part != null && !used.Contains(option.part)) used.Add(option.part);
            }
            return used;
        }

        public override List<Dial> Figures(string design)
        {
            EngineDesign d = EngineDesign.Parse(design); EngineFigures f = d.Figures(); EngineMeasures m = EngineBuilder.Measure(d);
            return new List<Dial> { new Dial("Horsepower", Mathf.Round(f.horsepower / 5) * 5), new Dial("Hit points", Mathf.Round(f.hitPoints / 10) * 10), new Dial("Thrust", f.thrust, " kN", 1), new Dial("Weight", f.tonnes, " t", 2),
                new Dial("Best height", f.best, " km", 1), new Dial("Top height", f.top, " km", 1), new Dial("Length", (m.nacelle.Count > 0 ? m.nacelle[m.nacelle.Count - 1].x : d.HasRing ? m.seam : m.joint) - Mathf.Min(m.front, m.tail == m.joint ? m.front : m.tail), " m", 2), new Dial("Cost", f.cost) };
        }

        public override string Note(string design) { return "Top height is for an average aircraft"; }

        public override string Warning(string design)
        {
            EngineFigures f = EngineDesign.Parse(design).Figures();
            if (f.horsepower < f.least - 1) return "Too little for this propeller, it needs " + N(Mathf.Ceil(f.least / 10) * 10) + " horsepower";
            return f.used < f.horsepower - 5 ? "Propeller can use only " + N(Mathf.Round(f.used / 10) * 10) + " horsepower" : null;
        }

        // ---- the drawing

        const int Metal = 0x8a8f88, Jacket = 0x7f8b93, Case = 0xb7bcb0, Copper = 0xa98348, Rust = 0xa4533a, Pipe = 0x7d97a3, Paint = 0xe9e9e1, Shade = 0xcfcfc6, Blade = 0x30342f, Tip = 0xd9a92a, Red = 0xb8442f, Steel = 0xa9afa4, Node = 0x7ed957;
        static readonly int[] Tints = { Paint, 0xb9bdb6, 0x24272a, 0xb8442f, 0xd8752a, 0x37598c, 0xa9713f, 0x62676a };       // as EngineDesign.Colors

        public override Sketch Draw(string design)
        {
            EngineDesign d = EngineDesign.Parse(design); EngineMeasures m = EngineBuilder.Measure(d); var s = new Sketch(); SketchView v = s.side, w = s.front; bool ring = d.HasRing; if (ring) { d.cover = 0; d.cool = "away"; m.ducts.Clear(); }
            float k = m.size, r0 = m.crankcase * 100, R = m.head * 100, pitch = m.pitch * 100, last = m.last * 100, joint = m.joint * 100, nose = m.nose * 100, hub = m.hub * 100, hub2 = m.hub2 * 100, H = m.cowl * 100, tail = m.tail * 100, hs = m.hubSize; var line = new List<Vector2>(); for (int i = 0; i < m.skin.Count; i += 2) line.Add(new Vector2(m.skin[i], m.skin[i + 1]) * 100);
            bool vee = d.Vee; float ju = m.jointUp * 100, up1 = d.layout == EngineDesign.InvertedV ? -1 : 1, cr = -m.crank * 100; Func<float, float> deeper = x => m.deeper(x / 100), at = x => { for (int i = 1; i < line.Count; i++) if (x <= line[i].x) return Mathf.Lerp(line[i - 1].y, line[i].y, Mathf.InverseLerp(line[i - 1].x, line[i].x, x)); return line.Count > 0 ? line[line.Count - 1].y : R; };
            float rear = last + 14 * k; bool air = d.liquid == 0, mid = d.at == "mid"; int metal = air ? Metal : Jacket; float pr = d.dia * 50;

            // ---- from the side. Shaft and tail cone
            if (d.shaft > 0)
            {
                v.Box("drive", 0xc4c9bb, nose - d.shaft * 100, -4, d.shaft * 100 + 6, 8);
                for (float x = nose - 40; x > nose - d.shaft * 100 + 25; x -= 70) v.Box("drive", 0x6f7b70, x, -9, 9, 18);
                float g = nose - d.shaft * 100; v.Shape("drive", 0x8f9b90, g - 2, -10, g + 6, -18, g + 24, -18, g + 32, -8, g + 32, 8, g + 24, 18, g + 6, 18, g - 2, 10);
            }
            if (d.HasFuselage) { float x = m.tailFrom * 100, a = m.ring * 100, z = m.tailWide * 100; v.Shape("body", Paint, x, -a, Mathf.Lerp(x, tail, .5f), -Mathf.Lerp(z, a, .71f), tail, -z, tail, z, Mathf.Lerp(x, tail, .5f), Mathf.Lerp(z, a, .71f), x, a); }
            else if (ring)
            {
                // your own two parts, then the skin that runs into them
                float x = m.tailFrom * 100, a = m.ring * 100, z = m.seam * 100, y = (m.hub2 + m.ringHalf) * 100, far = joint + 45; const int Yours = 0x3d4a42, Edge = 0x7b8c80;
                v.Shape("body", Yours, z, -a, far, -a * 1.04f, far, a * 1.04f, z, a).line = SketchView.Rgb(Edge); v.Shape("body", Yours, tail, -a, tail - 170, -a * .86f, tail - 170, a * .86f, tail, a).line = SketchView.Rgb(Edge);
                v.Box("body", Paint, tail, -a, x - tail, 2 * a); v.Box("body", Paint, y, -a, z - y, 2 * a);
                v.Box("drive", 0xc4c9bb, z, -4, nose - z + 6, 8);
            }
            else if (mid) { float x = hub - 17 * hs; v.Shape("drive", 0x8f9b90, x, -28 * hs, tail + 12, -36, tail, -36, tail, 36, tail + 12, 36, x, 28 * hs); }
            // turbo: rust-red exhaust into the turbine, grey-blue air pipe back to the engine
            float tx = m.turbo * 100, ts = m.turboSize * 100, ty = R * .62f, tz = tx + ts * .5f;
            Action turbos = null;
            if (d.turbo > 0)
            {
                v.Shape("sup", Rust, last + 4, R * .5f, last + 12, R * .5f, last + 16, ty + 2, tx, ty + 2, tx, ty + 10, last + 8, ty + 10);
                v.Shape("sup", Pipe, tz, ty, tz + 7, ty, tz + 7, -12, rear + 4, -12, rear + 4, -4, tz, -4);
                turbos = () => { v.Round("sup", Rust, tx, ty + 4, ts * .8f); v.Round("sup", 0x2b1a14, tx, ty + 4, ts * .62f); for (int i = 0; i < 8; i++) v.Spoke("sup", 0xdfe7ea, tx, ty + 4, ts * .2f, ts * .56f, i * 45, 1.4f, .9f); };
            }
            float close0 = m.end * 100;
            // supercharger housings with their wheels
            for (int i = 0; i < d.sup; i++)
            {
                float x = rear + 2 + i * 17 * k, r = (i == 1 ? .84f : 1) * (vee ? 27 * k : Mathf.Min(R * .66f, 36 * k)), t = 15 * k, c = vee ? cr - up1 * 6 * k : 0;
                v.Shape("sup", 0x6fa39a, x, c - r + 4, x + t * .3f, c - r, x + t * .75f, c - r, x + t, c - r + 5, x + t, c + r - 5, x + t * .75f, c + r, x + t * .3f, c + r, x, c + r - 4); v.Round("sup", 0x3f6a63, x + t / 2, c, t * .33f, r * .66f);
                foreach (float y in new[] { -.4f, -.2f, 0, .2f, .4f }) v.Box("sup", 0xcfe3df, x + t * .25f, c + y * r - 1, t * .5f, 2);
            }
            if (turbos != null) turbos();
            if (vee)
            {
                float foot0 = -m.port[0].y * 100, head0 = -m.port[1].y * 100, top0 = -m.port[2].y * 100, x0 = -9 * k, wide = last + 18 * k; Action<string, int, float, float, float, float> bar = (id, color, x, y0, y1, w0) => v.Box(id, color, x, Mathf.Min(y0, y1), w0, Mathf.Abs(y1 - y0));
                v.Shape("layout", 0x5f665c, joint - 6, -ju - close0 * .7f, joint + 1, -ju - close0 * .7f, joint + 1, -ju + close0 * .7f, joint - 6, -ju + close0 * .7f);
                foreach (int q in new[] { -1, 1 }) v.Line("layout", 0x5f665c, last - 10 * k, cr, joint, -ju + q * close0 * .6f);
                bar("cyl", 0x5f6a72, x0 + 4 * k, foot0, head0, wide);                 // the far bank
                v.Shape("layout", Case, nose, -9 * k, x0 - 12 * k, Mathf.Min(-19 * k, cr - 20 * k), x0, cr - 23 * k, x0 + wide, cr - 23 * k, x0 + wide + 6 * k, cr - 16 * k, x0 + wide + 6 * k, cr + 16 * k, x0 + wide, cr + 23 * k, x0, cr + 23 * k, x0 - 12 * k, Mathf.Max(19 * k, cr + 20 * k), nose, 9 * k);
                for (int i = 0; i < d.per; i++)
                {
                    float x = i * pitch - 6.6f * k; bar("cyl", metal, x, foot0, head0, 13.2f * k);
                    if (air) for (int f = 1; f < 7; f++) v.Line("cyl", 0x4b504a, x, Mathf.Lerp(foot0, head0, f / 7f), x + 13.2f * k, Mathf.Lerp(foot0, head0, f / 7f)); else v.Round("cyl", 0x9aa5ac, x + 6.6f * k, Mathf.Lerp(foot0, head0, .5f), 3.4f * k);
                }
                bar("cyl", 0xc2c6ba, x0, head0, Mathf.Lerp(head0, top0, .55f), wide); bar("cyl", d.tint == 0 ? Paint : Tints[d.tint], x0 - k, Mathf.Lerp(head0, top0, .5f), top0, wide + 2 * k);
            }
            else
            {
                v.Shape("layout", 0x5f665c, joint - 8, -r0 * .5f, joint, -r0 * 1.3f, joint + 1, -r0 * 1.3f, joint + 1, r0 * 1.3f, joint, r0 * 1.3f, joint - 8, r0 * .5f);
                foreach (int q in new[] { -1, 1 }) v.Line("layout", 0x5f665c, rear, q * r0 * .8f, joint, q * r0 * 1.25f);
                v.Shape("layout", Case, nose, -8, nose + 14 * k, -r0 * .72f, -13 * k, -r0, rear, -r0, rear, r0, -13 * k, r0, nose + 14 * k, r0 * .72f, nose, 8);
                // cylinders, those further away first
                for (int b = d.banks - 1; b >= 0; b--)
                {
                    float x = b * pitch - 10.5f * k, wide = 21 * k; var angles = new List<float>();
                    for (int i = 0; i < d.per; i++) { float a = 360f / d.per * (i + (float)(d.banks - 1 - b) / d.banks); if (Mathf.Sin(a * Mathf.Deg2Rad) > -.15f) angles.Add(a); }
                    foreach (float a in angles.OrderBy(a => Mathf.Sin(a * Mathf.Deg2Rad)))
                    {
                        float up = Mathf.Cos(a * Mathf.Deg2Rad), half = wide * .48f * Mathf.Abs(Mathf.Sin(a * Mathf.Deg2Rad)), y1 = -up * r0 * .95f, y2 = -up * R, top = Mathf.Min(y1, y2) - half, low = Mathf.Max(y1, y2) + half;
                        v.Box("cyl", metal, x, top, wide, low - top);
                        int fins = air ? Mathf.Clamp(Mathf.RoundToInt((low - top) / 4), 4, 14) : 0; for (int i = 1; i < fins; i++) v.Line("cyl", 0x4b504a, x, top + (low - top) * i / fins, x + wide, top + (low - top) * i / fins);
                        if (half > wide * .26f) v.Box("cyl", 0xc2c6ba, x + wide * .22f, y2 - 4, wide * .56f, 8); else v.Box("cyl", 0xc2c6ba, x + wide * .1f, up > 0 ? y2 - 2 : y2 - 4, wide * .8f, 6);
                    }
                }
            }
            // cooling
            float close = close0; var sides = new List<Action>();
            foreach (Duct u in m.ducts)
            {
                float q = d.cool == "sides" ? 0 : 1, x0 = u.x0 * 100, x1 = u.x1 * 100, y0 = (u.far * 100 - (u.half * 50)), y1 = u.far * 100, fl = u.flap * 100, turn = d.at == "front" ? 1 : -1; if (turn < 0) { float t = x0; x0 = x1; x1 = t; }
                if (q == 0) { float h = u.half * 100, y = -h * .6f; sides.Add(() => { v.Shape("rad", Paint, x0, y - h * .9f, Mathf.Lerp(x0, x1, .3f), y - h, x1, y - h * .8f, x1, y + h * .8f, Mathf.Lerp(x0, x1, .3f), y + h, x0, y + h * .9f); v.Box("rad", Copper, Mathf.Min(x0, x0 + turn * 5), y - h * .8f, 5, h * 1.6f); v.Shape("rad", Shade, x1, y - h * .8f, x1 + turn * fl, y - h * .8f, x1 + turn * fl, y + h * .8f, x1, y + h * .8f); }); continue; }
                bool pod = d.cool == "pod"; y0 = pod ? (m.cowl + u.gap) * 100 : at((x0 + x1) / 2) - 2; if (d.cover == 0) y0 = R + u.gap * 100; if (vee) y1 = y0 + (u.far - (pod ? m.round + u.gap : m.round)) * 100; float deep = deeper((x0 + x1) / 2), size = y1 - y0, xc = Mathf.Lerp(x0, x1, .27f); if (vee) { y0 += (at((x0 + x1) / 2)) * (deep - 1); if (d.cover == 0) y0 = -m.section[96] * -100 + u.gap * 100; deep = 1; } else y0 *= deep; y1 = y0 + size * deep;
                if (pod) v.Shape("rad", Shade, Mathf.Lerp(x0, x1, .3f), y0 + size * .3f, Mathf.Lerp(x0, x1, .35f), y0 - u.gap * 130, Mathf.Lerp(x0, x1, .65f), y0 - u.gap * 130, Mathf.Lerp(x0, x1, .7f), y0 + size * .3f);
                float end = pod ? y0 + size * .25f : y0; v.Shape("rad", Paint, x0, y0 + size * .05f, Mathf.Lerp(x0, x1, .3f), y0, x1, end, x1, y0 + size * (pod ? .75f : .55f), Mathf.Lerp(x0, x1, .3f), y1, x0, y0 + size * .92f);
                v.Box("rad", Copper, Mathf.Min(xc, xc + turn * 8 * k), y0 + size * .06f, 8 * k, size * .88f); for (int i = 1; i < 6; i++) v.Line("rad", 0x4b504a, xc, y0 + size * (.06f + .88f * i / 6), xc + turn * 8 * k, y0 + size * (.06f + .88f * i / 6));
                float open = Mathf.Lerp(-.1f, .6f, d.radflap) * fl, foot2 = y0 + size * (pod ? .75f : .55f); v.Shape("rad", 0xc9b27a, x1, foot2 - 2, x1 + turn * fl, foot2 - 2 + open, x1 + turn * fl, foot2 + 2 + open, x1, foot2 + 2);
            }
            if (!air && d.cool == "ring") { float rx = d.cover == 0 ? -36 * k : line[0].x + 4 * k, ro = d.cover == 0 ? R : m.mouth * 100; foreach (int q in new[] { -1, 1 }) { v.Shape("rad", Copper, rx, q * ro, rx + 10 * k, q * ro, rx + 10 * k, q * m.ringInner * 100, rx, q * m.ringInner * 100); for (int i = 1; i < 6; i++) { float y = q * Mathf.Lerp(m.ringInner * 100, ro, i / 6f); v.Line("rad", 0x4b504a, rx, y, rx + 10 * k, y); } } }
            if (!air && d.cool == "flat") { float rx = d.cover == 0 ? -44 * k : line[0].x - m.flat * 100, ry = m.flatHalf.y * 100, fu = -m.flatUp * 100; v.Box("rad", 0xb8963e, rx, fu - ry, 12 * k, 2 * ry); v.Box("rad", Copper, rx + 2, fu - ry * .62f, 8 * k, ry * 1.55f); for (int i = 1; i < 14; i++) v.Line("rad", 0x4b504a, rx + 2, fu - ry * .62f + ry * 1.55f * i / 14, rx + 2 + 8 * k, fu - ry * .62f + ry * 1.55f * i / 14);
                if (d.cover > 0) foreach (int q in new[] { -1, 1 }) v.Shape("rad", q < 0 ? Paint : Shade, rx + 12 * k, fu + q * ry, rx + 12 * k, fu + q * (ry - 5), line[Mathf.Min(6, line.Count - 1)].x, q * line[Mathf.Min(6, line.Count - 1)].y * .98f * (q > 0 ? deeper(line[Mathf.Min(6, line.Count - 1)].x) : 1), line[Mathf.Min(6, line.Count - 1)].x, q * line[Mathf.Min(6, line.Count - 1)].y * (q > 0 ? deeper(line[Mathf.Min(6, line.Count - 1)].x) : 1)); }
            if (d.cool == "flaps") foreach (int q in new[] { -1, 1 }) v.Shape("cool", 0xc9b27a, rear, q * (H - 4), rear, q * H, rear + 22 * k, q * (H + 11), rear + 22 * k, q * (H + 7));
            if (d.cool == "open") v.Box("cool", Copper, -14 * k, -H * .7f, 3, H * 1.4f);
            if (d.cool == "fan") for (int i = -4; i <= 4; i++) v.Shape("cool", 0xd9c48c, -28 * k, i * H * .17f - 3, -18 * k, i * H * .17f + 1, -18 * k, i * H * .17f + 4, -28 * k, i * H * .17f);
            // cowling, cut open towards the viewer
            if (d.cover > 0)
            {
                foreach (int q in new[] { -1, 1 })
                {
                    Func<Vector2, float, Vector2> on = (p, off) => new Vector2(p.x, q * (p.y - off) * (q > 0 ? deeper(p.x) : 1));
                    v.Add("shape", q < 0 ? Paint : Shade, line.Select(p => on(p, 0)).Concat(Enumerable.Reverse(line).Select(p => on(p, 5))).ToArray());
                    if (d.lip > 0) v.Add("cowl", Tints[d.lip], line.Take(6).Select(p => on(p, 0)).Concat(Enumerable.Reverse(line.Take(6)).Select(p => on(p, 5))).ToArray());
                    if (d.scoop > 0 && (d.scoop == 3 || d.scoop == (q < 0 ? 1 : 2)) && !(q > 0 && (d.cool == "chin" || d.cool == "pod")))
                    {
                        float x0 = Mathf.Max(line[0].x + 10 * k, -36 * k), x1 = Mathf.Lerp(rear, d.cover == 1 ? rear : joint, Mathf.Clamp01(d.scoopsize - .7f)), tall = 8.5f * k * d.scoopsize;
                        Func<float, float> on2 = x => at(x) * (q > 0 ? deeper(x) : 1); v.Shape("more", Paint, x0, q * on2(x0), x0 - 3, q * (on2(x0) + tall), Mathf.Lerp(x0, x1, .4f), q * (on2(Mathf.Lerp(x0, x1, .4f)) + tall * .9f), x1, q * on2(x1));
                    }
                    if (d.bumps == 1 && vee) { if (q == -up1) v.Shape("more", q < 0 ? Paint : Shade, -20 * k, q * at(-20 * k) * (q > 0 ? deeper(-20 * k) : 1), -5 * k, q * (at(0) * (q > 0 ? deeper(0) : 1) + 5 * k), last, q * (at(last) * (q > 0 ? deeper(last) : 1) + 5 * k), last + 25 * k, q * at(last + 25 * k) * (q > 0 ? deeper(last + 25 * k) : 1)); }
                    else if (d.bumps == 1) for (int b = 0; b < d.banks; b++) { float x = b * pitch; v.Shape("more", q < 0 ? Paint : Shade, x - 19 * k, q * at(x - 19 * k), x - 6 * k, q * (at(x) + 8 * k), x + 6 * k, q * (at(x) + 8 * k), x + 28 * k, q * at(x + 28 * k)); }
                }
                if (d.scoop == 4) v.Box("more", 0xd5d5cc, -30 * k, -6 * d.scoopsize, 50 * k, 12 * d.scoopsize);
                if (d.cover == 2) { float cut = Mathf.Max(rear, joint - 14 * k); v.Shape("shape", 0xdcdcd3, cut, -at(cut), joint, -close - ju, joint, close - ju, cut, at(cut) * deeper(cut)); }
            }
            foreach (Action side in sides) side();
            // a nacelle's tail
            if (m.nacelle.Count > 0) v.Add("body", Paint, m.nacelle.Select(p => new Vector2(p.x * 100, -(p.y + p.z) * 100)).Concat(Enumerable.Reverse(m.nacelle).Select(p => new Vector2(p.x * 100, (p.y - p.z) * 100))).ToArray());
            // exhausts
            if (vee)
            {
                float y = -m.port[3].y * 100, h = 3.4f * k; const int Iron = 0x6b6f68;
                if (d.turbo > 0 || d.stacks == 2) { for (int i = 0; i < d.per; i++) v.Box("more", Iron, i * pitch - 2 * k, y - h, 7 * k, 2 * h); v.Shape("more", Iron, -6 * k, y - h * .7f, 4 * k, y - h * 1.2f, d.turbo > 0 ? tx : joint * .8f, y - h * 1.2f, d.turbo > 0 ? tx : joint * .8f, y + h * 1.2f, 4 * k, y + h * 1.2f, -6 * k, y + h * .7f); }
                else for (int i = 0; i < d.per; i += d.stacks == 1 ? 2 : 1)
                    if (d.stacks == 1) { bool alone = i == d.per - 1; float x = i * pitch; v.Shape("more", Iron, x - 4 * k, y - h, x + (alone ? 0 : pitch), y - h * 1.2f, x + (alone ? 0 : pitch) + 12 * k, y - h * 1.3f, x + (alone ? 0 : pitch) + 12 * k, y + h * 1.3f, x + (alone ? 0 : pitch), y + h * 1.2f, x - 4 * k, y + h); }
                    else { float x = i * pitch, e = d.stacks == 3 ? 1.9f : 1; v.Shape("more", Iron, x - 4 * k, y - h, x + 3 * k, y - h, x + 9 * k, y - h * e, x + 9 * k, y + h * e, x + 3 * k, y + h, x - 4 * k, y + h); }
            }
            else if (d.turbo == 0)
            {
                float x = d.cover == 2 && d.cool == "flaps" ? rear + 24 * k : rear + 10 * k;
                if (d.stacks == 3) v.Shape("more", 0x6b6f68, x - 6, at(x) * .55f, joint, at(joint) * .55f, joint, at(joint) * .55f + 11 * k, x - 6, at(x) * .55f + 11 * k);
                else if (d.stacks == 1) for (int i = 0; i < 3; i++) v.Box("more", 0x6b6f68, x, 8 * k + i * 9 * k, 24 * k, 7 * k);
                else if (d.stacks == 2) for (int i = -3; i <= 3; i++) v.Box("more", 0x6b6f68, x, i * at(x) * .27f - 3 * k, 15 * k, 6 * k);
                else v.Shape("more", 0x6b6f68, x, at(x) * deeper(x) - 6 * k, x + 22 * k, at(x + 22 * k) * deeper(x + 22 * k) - 1, x + 22 * k, at(x + 22 * k) * deeper(x + 22 * k) + 5 * k, x, at(x) * deeper(x));
            }
            // propeller; its blades run off the edge
            float bw = Mathf.Min(9, 3 + d.dia * 1.3f) * .9f;
            for (int n = 1 - d.contra; n <= 1; n++)
            {
                float x = n == 1 ? hub2 : hub;
                for (int i = 0; i < d.blades; i++)
                {
                    float a = i * 360f / d.blades + (n == 0 && d.contra == 1 ? 30 : 0), y = -Mathf.Cos(a * Mathf.Deg2Rad) * pr;
                    if (Mathf.Abs(y) <= 10 || Mathf.Sin(a * Mathf.Deg2Rad) < -.3f) continue;
                    v.Shape("prop", Blade, x - 4, 0, x - bw, y * .35f, x - bw * .8f, y * .8f, x - 2, y, x + 2, y, x + bw * .7f, y * .75f, x + bw * .8f, y * .35f, x + 4, 0).line = SketchView.Rgb(0x7b8475);
                    v.Shape("prop", Tip, x - bw * .6f, y * .9f, x - 2, y, x + 2, y, x + bw * .5f, y * .9f);
                }
                if (d.blades == 1) v.Box("prop", 0x8f9b90, x - 6, 14 * hs, 12, 22 * hs);
            }
            int metalHub = d.spin > 0 ? Tints[d.spincolor] : Steel; string hubTab = d.spin > 0 ? "spin" : "prop"; float tip = m.front * 100, foot = hub2 + 13 * hs, sr = m.spinner.Count > 0 ? m.spinner[m.spinner.Count - 1] * 100 : 27 * hs;
            if (d.HasFuselage || ring) for (int n = 0; n <= d.contra; n++) { float a = m.ring * 100, h = m.ringHalf * 100, x = (n == 0 ? hub : hub2) - h; int tint = d.spin > 0 ? Tints[d.spincolor] : Shade; v.Box("body", tint, x + .5f, -a, 2 * h - 1, 2 * a); foreach (float y in new[] { -.75f, -.3f, .3f, .75f }) v.Line("body", 0x3a3f38, x, y * a, x + 2 * h, y * a); }
            else if (mid) v.Box(hubTab, metalHub, hub - 15 * hs, -30 * hs, hub2 - hub + 30 * hs, 60 * hs);
            else if (d.spin == 1)
            {
                var nosed = new List<Vector2>(); for (int i = 0; i < m.spinner.Count; i += 2) nosed.Add(new Vector2(hub + m.spinner[i] * 100, m.spinner[i + 1] * 100)); nosed.Add(new Vector2(foot, sr));
                v.Add("spin", metalHub, nosed.Select(p => new Vector2(p.x, -p.y)).Concat(Enumerable.Reverse(nosed)).ToArray());
            }
            else v.Shape("prop", Steel, foot, -13 * hs, hub - 12 * hs, -13 * hs, hub - 16 * hs, -10 * hs, tip + 6 * hs, -9 * hs, tip, -4 * hs, tip, 4 * hs, tip + 6 * hs, 9 * hs, hub - 16 * hs, 10 * hs, hub - 12 * hs, 13 * hs, foot, 13 * hs);
            // the joints other parts attach to
            float ball = Mathf.Max(5, (joint - tip) * .022f); float bolt = d.HasNacelle ? m.nacelle[m.nacelle.Count - 1].x * 100 : joint, rise0 = d.HasNacelle ? -m.nacelle[m.nacelle.Count - 1].z * 100 : ring ? 0 : -ju; if (ring) bolt = m.seam * 100; var joints = mid ? new[] { bolt, tail } : new[] { bolt };
            foreach (float x in joints) { float rise = x == bolt ? rise0 : 0; Piece p = v.Round("drive", Node, x + (x == bolt ? 3 : -3), rise, ball); p.line = SketchView.Rgb(0x14361a); s.labels.Add(new SketchLabel("drive", "Attachment point", x + (x == bolt ? 3 : -3), rise - ball)); }

            if (d.shaft > 0) s.labels.Add(new SketchLabel("drive", "Shaft", nose - d.shaft * 50, -4));
            if (d.sup > 0) s.labels.Add(new SketchLabel("sup", "Supercharger", rear + 9 * k, -Mathf.Min(R * .5f, 26 * k)));
            if (d.turbo > 0) s.labels.Add(new SketchLabel("sup", "Turbo", tx, ty - ts * .6f));
            s.labels.Add(new SketchLabel("layout", "Layout", -20 * k, -r0 * .8f)); s.labels.Add(new SketchLabel("cyl", "Cylinders", 0, -R * .8f)); s.labels.Add(new SketchLabel("prop", "Propeller", hub, -Mathf.Min(pr, H) * .8f));
            if (d.cool == "flaps") s.labels.Add(new SketchLabel("cool", "Cooling flaps", rear + 18 * k, -H - 8)); else if (air) s.labels.Add(new SketchLabel("cool", d.cool == "fan" ? "Cooling fan" : "Air flow", d.cool == "open" ? -13 * k : -23 * k, -H * .55f));
            else if (d.cool != "away") s.labels.Add(m.ducts.Count > 0 ? new SketchLabel("rad", "Radiator", (m.ducts[0].x0 + m.ducts[0].x1) * 50, d.cool == "sides" ? -m.ducts[0].half * 60 : m.ducts[0].far * 92) : new SketchLabel("rad", "Radiator", d.cover == 0 ? -34 * k : line[0].x + 6 * k, -H * .55f));
            if (d.HasNacelle) s.labels.Add(new SketchLabel("body", "Nacelle", joint + EngineBuilder.NacelleLong * d.naclong * k * 45, -close * .5f)); if (d.HasFuselage || ring) s.labels.Add(new SketchLabel("body", "Turning ring", hub, -m.ring * 100));
            if (d.cover > 0) { s.labels.Add(new SketchLabel("cowl", "Cowling", last * .5f, -H + 2)); s.labels.Add(new SketchLabel("shape", "Shape", line[3].x, -line[3].y + 2)); }
            if (d.spin > 0 && !d.HasFuselage && !ring) s.labels.Add(new SketchLabel("spin", "Spinner", mid ? hub : hub - 14 * hs, -sr * .7f)); if (d.turbo == 0) s.labels.Add(new SketchLabel("more", "Exhausts", rear + 30 * k, d.stacks == 0 ? H : 10 * k)); if (d.scoop % 2 == 1 && d.cover > 0) s.labels.Add(new SketchLabel("more", "Scoop", -20 * k, -H - 6 * k));
            if (vee) { s.labels.RemoveAll(l => l.text == "Cylinders" || l.text == "Exhausts" || l.text == "Layout"); s.labels.Add(new SketchLabel("layout", "Layout", last * .5f, cr)); s.labels.Add(new SketchLabel("cyl", "Cylinders", last * .5f, -m.port[1].y * 100)); s.labels.Add(new SketchLabel("more", "Exhausts", last, -m.port[3].y * 100)); }
            float left = mid ? tail - 12 : tip - 6, high = Mathf.Max(vee ? Mathf.Max(m.section[32], m.section[96]) * 100 : H * (1 + d.deep), close + Mathf.Abs(ju)) + 16 + (d.scoop > 0 ? 6 * k * d.scoopsize : 0); foreach (Duct u in m.ducts) if (d.cool != "sides") high = Mathf.Max(high, vee ? (m.section[96] + u.far - m.round) * 100 + 10 : u.far * 100 * (1 + d.deep) + 10); foreach (Vector3 p in m.nacelle) high = Mathf.Max(high, (Mathf.Abs(p.z) + p.y) * 100 + 10); v.frame = Rect.MinMaxRect(left, -high, (d.HasNacelle ? m.nacelle[m.nacelle.Count - 1].x * 100 : joint) + ball + 6, high);

            if (ring)
            {
                float half = Mathf.Max(high, m.ring * 104 + 16); v.frame = Rect.MinMaxRect(tail - 182, -half, joint + 57, half); s.labels.RemoveAll(l => l.tab == "more" || l.tab == "rad" || l.tab == "cool");
                s.labels.Add(new SketchLabel("body", "Your part", tail - 110, -m.ring * 88));
            }
            if (d.at != "front" && !(ring && d.inside == 0))    // the engine is built turned round: propeller behind, so to the right
            {
                foreach (Piece p in v.pieces) foreach (Vector2[] path in p.outlines) for (int i = 0; i < path.Length; i++) path[i].x *= -1;
                s.labels = s.labels.ConvertAll(l => new SketchLabel(l.tab, l.text, -l.at.x, l.at.y)); v.frame = Rect.MinMaxRect(-v.frame.xMax, v.frame.yMin, -v.frame.xMin, v.frame.yMax);
            }

            // ---- from the front
            float bottom = vee ? m.section[96] * 100 : H * (1 + d.deep), broad = vee ? m.section[0] * 100 : H;
            if (d.turbo > 0) foreach (int q in d.turbo == 2 ? new[] { -1, 1 } : new[] { 0 }) { w.Round("sup", Rust, q * R * .8f, H * .85f, 14); w.Round("sup", 0x2b1a14, q * R * .8f, H * .85f, 5); }
            if (vee)
            {
                float turn = up1 > 0 ? 0 : 180; foreach (int q in new[] { -1, 1 }) { w.Spoke("cyl", metal, 0, cr, 22 * k, 47 * k, turn + q * d.vee / 2, 8.5f * k, 8.5f * k); w.Spoke("cyl", 0xc2c6ba, 0, cr, 46 * k, 54 * k, turn + q * d.vee / 2, 10.5f * k, 10.5f * k); w.Spoke("cyl", d.tint == 0 ? Paint : Tints[d.tint], 0, cr, 53 * k, 60 * k, turn + q * d.vee / 2, 10.5f * k, 7 * k); }
                w.Shape("layout", Case, -11 * k, cr - up1 * 24 * k, 11 * k, cr - up1 * 24 * k, 22 * k, cr - up1 * 12 * k, 20 * k, cr + up1 * 6 * k, 8 * k, cr + up1 * 26 * k, -8 * k, cr + up1 * 26 * k, -20 * k, cr + up1 * 6 * k, -22 * k, cr - up1 * 12 * k);
            }
            else
            {
                for (int b = d.banks - 1; b >= 0; b--) for (int i = 0; i < d.per; i++) w.Spoke("cyl", air ? b > 0 ? 0x5f645e : Metal : b > 0 ? 0x56616a : Jacket, 0, 0, r0 * .6f, R, 360f / d.per * (i + (float)(d.banks - 1 - b) / d.banks), 8 * k, 10.5f * k);
                w.Round("layout", Case, 0, 0, r0 * .85f);
            }
            if (!air && d.cool == "ring") w.Add("rad", Copper, SketchView.Circle(0, 0, m.mouth > 0 ? m.mouth * 100 : R, m.mouth > 0 ? m.mouth * 100 : R), SketchView.Circle(0, 0, m.ringInner * 100, m.ringInner * 100));
            if (d.cool == "fan") for (int i = 0; i < 12; i++) w.Spoke("cool", 0xd9c48c, 0, 0, r0 * .8f, R * .72f, i * 30 + 8, 2, 4);
            if (d.cover > 0)
            {
                Func<float, Vector2[]> round = r => { if (vee) return Enumerable.Range(0, 64).Select(i => { float a = 2 * Mathf.PI * i / 64, e = Mathf.LerpUnclamped(m.mouth * 100, m.section[2 * i] * 100, Mathf.InverseLerp(m.mouth * 100, H, r)); return new Vector2(Mathf.Cos(a) * e, -Mathf.Sin(a) * e); }).ToArray(); Vector2[] c = SketchView.Circle(0, 0, r, r); for (int i = 0; i < c.Length; i++) if (c[i].y > 0) c[i].y *= 1 + d.deep; return c; };
                w.Add("shape", Paint, round(H), round(m.mouth * 100)).fill.a = 237; if (d.lip > 0) w.Add("cowl", Tints[d.lip], round(Mathf.Lerp(m.mouth * 100, H, .55f)), round(m.mouth * 100));
                foreach (int q in new[] { -1, 1 }) if ((d.scoop == 3 || d.scoop == (q < 0 ? 1 : 2)) && !(q > 0 && (d.cool == "chin" || d.cool == "pod"))) w.Box("more", Shade, -12 * k * Mathf.Sqrt(d.scoopsize), q < 0 ? -H - 7 * k * d.scoopsize : bottom - 2, 24 * k * Mathf.Sqrt(d.scoopsize), 7 * k * d.scoopsize + 2);
                if (d.scoop == 4) foreach (int q in new[] { -1, 1 }) w.Box("more", Shade, q < 0 ? -broad - 7 * k * d.scoopsize : broad - 2, -12 * k, 7 * k * d.scoopsize + 2, 24 * k);
            }
            if (!air && d.cool == "flat") { Func<float, Vector2[]> plate = g => Enumerable.Range(0, 40).Select(i => { float a = Mathf.PI * i / 20, c = Mathf.Cos(a), e = Mathf.Sin(a); return new Vector2(m.flatHalf.x * 100 * g * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / d.radround), m.flatHalf.y * 100 * g * Mathf.Sign(e) * Mathf.Pow(Mathf.Abs(e), 2 / d.radround) - m.flatUp * 100); }).ToArray(); w.Add("rad", 0xb8963e, plate(1)); w.Add("rad", Copper, plate(.9f)); }
            foreach (Duct u in m.ducts)
            {
                float deep = 1 + d.deep, y0 = (d.cover == 0 ? R : H) + (d.cool == "pod" ? u.gap * 100 : -6), y1 = u.far * 100, h = u.half * 100;
                if (vee) { deep = 1; float r1 = d.cool == "sides" ? broad : bottom; y0 = r1 + (d.cool == "pod" ? u.gap * 100 : d.cover == 0 ? 0 : -3); y1 = r1 + (u.far - m.round) * 100; }
                if (d.cool == "sides") { float x = u.a < 90 ? 1 : -1; w.Box("rad", Paint, x > 0 ? y0 : -y1, -h * 1.6f, y1 - y0, 2 * h); w.Box("rad", Copper, x > 0 ? y0 + 5 : -y1 + 3, -h * 1.6f + 3, y1 - y0 - 8, 2 * h - 6); }
                else { if (d.cool == "pod") w.Box("rad", Shade, -4, y0 * deep - u.gap * 130, 8, u.gap * 150); w.Box("rad", Paint, -h, y0 * deep, 2 * h, (y1 - y0) * deep); w.Box("rad", Copper, -h + 3, y0 * deep + 5, 2 * h - 6, (y1 - y0) * deep - 8); }
            }
            for (int n = d.contra; n >= 0; n--)
            {
                for (int i = 0; i < d.blades; i++)
                {
                    float a = i * 360f / d.blades + (n == 1 ? 180f / d.blades : 0);
                    w.Spoke("prop", n == 1 ? 0x4a5048 : Blade, 0, 0, 8, pr, a, 4, bw * .75f).line = SketchView.Rgb(0x7b8475); w.Spoke("prop", Tip, 0, 0, pr * .9f, pr, a, bw * .75f, bw * .75f);
                }
                if (d.blades == 1) w.Spoke("prop", 0x8f9b90, 0, 0, 8, 38 * hs, 180, 6, 8);
            }
            if (d.HasFuselage || ring) { w.Round("body", d.spin > 0 ? metalHub : Shade, 0, 0, m.ring * 100); w.Round("body", Paint, 0, 0, Mathf.Min(m.ring, m.tailWide) * 100 - 2); } else w.Round(hubTab, metalHub, 0, 0, d.spin > 0 ? sr : 14 * hs);
            float reach = Mathf.Max(pr, Mathf.Max(H, bottom) + 16) + 2; w.frame = new Rect(-reach, -reach, 2 * reach, 2 * reach);
            return s;
        }
    }
}
