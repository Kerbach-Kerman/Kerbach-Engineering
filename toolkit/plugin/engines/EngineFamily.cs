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
            if (key == "shape") d.Begin(int.Parse(value, Plain)); else d.Set(key, value);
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
            const string Later = "Not built yet";
            var cooling = d.liquid == 0
                ? Pick("cool", "Air flow", new Option("open", "Open front"), new Option("flaps", "Cooling flaps", null, Marker + "coolingFlaps"), new Option("fan", "Cooling fan", null, Marker + "coolingFan"))
                : Pick("cool", "Radiator", new Option("ring", "Ring in front", null, Marker + "radiatorRing"), new Option("chin", "Under the chin", null, Marker + "radiatorChin"), new Option("away", "Elsewhere", "in a wing or the belly", Marker + "radiatorAway"));
            Func<string, string, string[], Row> list = (key, title, names) => Pick(key, title, names.Select((n, i) => new Option(i, n)).ToArray());
            Func<string, string, float, float, float, string, Row> share = (key, title, least, most, step, text) => Slide(key, title, least, most, step, text);
            Func<float, string> percent = v => "<b>" + N(v * 100) + " %</b>";
            const string Without = "Needs a cowling"; float k = d.Size;
            Row bare = new Row { key = "none", title = "", text = "No cowling: choose one in the tab Cowling" };
            var cowl = new List<Row> { Pick("cover", "Cowling", new Option(0, "None", "all to be seen"), new Option(1, "Ring", "open behind", PartName(d.layout, 1)), new Option(2, "Closed", "down to the joint", PartName(d.layout, 1))),
                Pick("shape", "Start from", EngineDesign.Shapes.Select((c, i) => new Option(i, c.name)).ToArray()) };
            if (d.cover > 0) cowl.Add(list("lip", "Front color", EngineDesign.Colors));
            var shape = d.cover == 0 ? new[] { bare } : new[] {
                share("mouth", "Opening", .3f, .95f, .01f, percent(d.mouth) + " of the width"), share("reach", "Nose", .2f, 1.6f, .02f, "<b>" + N(d.reach * k, 2) + " m</b> ahead of the cylinders"),
                share("curve", "Curve", .1f, 1.8f, .02f, "<b>" + N(d.curve * k, 2) + " m</b> long"), share("round", "Bluntness", 1, 4, .1f, "<b>" + (d.round < 1.4f ? "Cone" : d.round < 2.3f ? "Round" : d.round < 3 ? "Blunt" : "Boxy") + "</b>"),
                share("wide", "Width", 1, 1.5f, .01f, percent(d.wide) + " of the tightest fit"), share("deep", "Belly", 0, .7f, .01f, d.deep > 0 ? "<b>" + N(d.deep * 100) + " %</b> deeper below" : "<b>None</b>"),
                share("rear", "Rear width", .6f, 1.5f, .01f, percent(d.rear) + " of the front"), share("tail", "Extra length", 0, 2, .05f, d.tail > 0 ? "<b>" + N(d.tail, 2) + " m</b>" : "<b>As short as it can be</b>") }.Where(r => d.cover == 2 || r.key != "rear" && r.key != "tail").ToArray();
            var more = new List<Row> { list("stacks", "Exhausts", EngineDesign.Stacks) };
            if (d.cover > 0) { more.Add(list("scoop", "Air scoops", EngineDesign.Scoops)); if (d.scoop > 0) more.Add(share("scoopsize", "Scoop size", .5f, 2.5f, .05f, percent(d.scoopsize))); more.Add(Pick("bumps", "Bumps", new Option(0, "None"), new Option(1, "Over each cylinder"))); }
            else more.Add(new Row { key = "none", title = "Scoops, bumps", text = Without });
            var spinner = new List<Row> { Pick("spin", "Spinner", new Option(0, "Hub only"), new Option(1, "Spinner")) };
            if (d.spin == 1) spinner.AddRange(new[] { share("spinwide", "Width", .8f, 2.6f, .05f, percent(d.spinwide)), share("spinlong", "Length", .2f, 2, .02f, percent(d.spinlong)), share("spinround", "Bluntness", 1, 3, .1f, "<b>" + (d.spinround < 1.3f ? "Cone" : d.spinround < 2.2f ? "Round" : "Blunt") + "</b>"),
                list("spincolor", "Color", EngineDesign.Colors) });
            return new List<DesignTab> {
                tab("real", "Real engines", new[] { new Row { key = "real", title = "Real engines", search = true, options = EnginePreset.All.Select((p, i) => new Option(i, p.name, p.about) { era = EngineDesign.Parse(p.design).era, country = p.country }).ToList() } }),
                tab("layout", "Layout", new[] {
                    Pick("layout", "Layout", new Option("Radial", "Radial", "cylinders in a circle"), new Option("Rotary", "Rotary", "the whole engine spins", null, Later), new Option("Inline", "Inline", "one bank", null, Later), new Option("V", "V", "two banks", null, Later),
                        new Option("InvV", "Upside-down V", "low thrust line", null, Later), new Option("Flat", "Flat", "low and wide", null, Later), new Option("W", "W", "three banks", null, Later), new Option("X", "X", "four banks", null, Later),
                        new Option("H", "H", "two flat engines", null, Later), new Option("Opp", "Opposed piston", "diesel", null, Later)),
                    Pick("era", "Era", EngineDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(d.layout, i))).ToArray()) }),
                tab("cyl", "Cylinders", new[] {
                    Slide("per", "Per bank", 1, 9, 1, "<b>" + d.per + "</b> × " + d.banks + " = " + d.Cylinders + " in all"),
                    Pick("banks", "Banks", Enumerable.Range(1, 4).Select(n => new Option(n, n.ToString(), null, null, n > 1 && d.per == 1 ? "One cylinder has one bank" : null)).ToArray()),
                    Slide("lit", "Displacement", .5f, 4, .1f, "<b>" + N(d.lit, 1) + " litres</b> each, " + N(d.Litres, 1) + " in all"),
                    Slide("boost", "Tuning", .5f, 2, .01f, "<b>" + N(d.boost * 100) + " %</b> of the usual power") }),
                tab("sup", "Supercharger, turbo", new[] {
                    Pick("sup", "Supercharger", new Option(0, "None"), new Option(1, "One stage", "good at medium height", Marker + "supercharger1"), new Option(2, "Two stages", "good up high", Marker + "supercharger2")),
                    Pick("turbo", "Turbocharger", new Option(0, "None"), new Option(1, "One", "driven by the exhaust", Marker + "turbo1"), new Option(2, "Two", "one on each side", Marker + "turbo2")) }),
                tab("cool", "Cooling", new[] { Pick("liquid", "Cooled by", new Option(0, "Air", "more hit points"), new Option(1, "Liquid", "more power per litre")), cooling }),
                tab("drive", "Drivetrain", new[] {
                    Pick("at", "Propeller", new Option("front", "In front", "tractor"), new Option("rear", "Behind", "pusher"), new Option("mid", "In the middle", "joint on each end", Marker + "propellerMiddle")),
                    Slide("shaft", "Shaft length", 0, 4, .1f, d.shaft > 0 ? "<b>" + N(d.shaft, 1) + " m</b>" : "<b>None</b>") }),
                tab("prop", "Propeller", new[] {
                    Slide("dia", "Diameter", 1.5f, 6, .1f, "<b>" + N(d.dia, 1) + " m</b>"),
                    Pick("blades", "Blades", Enumerable.Range(1, 6).Select(n => new Option(n, n.ToString(), null, n == 2 ? null : Marker + "blades" + n)).ToArray()),
                    Pick("contra", "Propellers", new Option(0, "One"), new Option(1, "Two, contra-rotating", null, Marker + "contra")),
                    Slide("chord", "Blade width", .6f, 1.8f, .05f, percent(d.chord)) }),
                tab("spin", "Spinner", spinner.ToArray()), tab("cowl", "Cowling", cowl.ToArray()), tab("shape", "Cowling shape", shape), tab("more", "Exhausts, scoops", more.ToArray()) };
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
                new Dial("Best height", f.best, " km", 1), new Dial("Top height", f.top, " km", 1), new Dial("Length", m.joint - Mathf.Min(m.front, m.tail == m.joint ? m.front : m.tail), " m", 2), new Dial("Cost", f.cost) };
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
            EngineDesign d = EngineDesign.Parse(design); EngineMeasures m = EngineBuilder.Measure(d); var s = new Sketch(); SketchView v = s.side, w = s.front;
            float k = m.size, r0 = m.crankcase * 100, R = m.head * 100, pitch = m.pitch * 100, last = m.last * 100, joint = m.joint * 100, nose = m.nose * 100, hub = m.hub * 100, hub2 = m.hub2 * 100, H = m.cowl * 100, tail = m.tail * 100, hs = m.hubSize; var line = new List<Vector2>(); for (int i = 0; i < m.skin.Count; i += 2) line.Add(new Vector2(m.skin[i], m.skin[i + 1]) * 100);
            Func<float, float> deeper = x => m.deeper(x / 100), at = x => { for (int i = 1; i < line.Count; i++) if (x <= line[i].x) return Mathf.Lerp(line[i - 1].y, line[i].y, Mathf.InverseLerp(line[i - 1].x, line[i].x, x)); return line.Count > 0 ? line[line.Count - 1].y : R; };
            float rear = last + 14 * k; bool air = d.liquid == 0, mid = d.at == "mid"; int metal = air ? Metal : Jacket; float pr = d.dia * 50;

            // ---- from the side. Shaft and tail cone
            if (d.shaft > 0)
            {
                v.Box("drive", 0xc4c9bb, nose - d.shaft * 100, -4, d.shaft * 100 + 6, 8);
                for (float x = nose - 40; x > nose - d.shaft * 100 + 25; x -= 70) v.Box("drive", 0x6f7b70, x, -9, 9, 18);
                float g = nose - d.shaft * 100; v.Shape("drive", 0x8f9b90, g - 2, -10, g + 6, -18, g + 24, -18, g + 32, -8, g + 32, 8, g + 24, 18, g + 6, 18, g - 2, 10);
            }
            if (mid) { float x = hub - 17 * hs; v.Shape("drive", 0x8f9b90, x, -28 * hs, tail + 12, -36, tail, -36, tail, 36, tail + 12, 36, x, 28 * hs); }
            // turbo: rust-red exhaust into the turbine, grey-blue air pipe back to the engine
            float tx = m.turbo * 100, ts = m.turboSize * 100, ty = R * .62f, tz = tx + ts * .5f;
            Action turbos = null;
            if (d.turbo > 0)
            {
                v.Shape("sup", Rust, last + 4, R * .5f, last + 12, R * .5f, last + 16, ty + 2, tx, ty + 2, tx, ty + 10, last + 8, ty + 10);
                v.Shape("sup", Pipe, tz, ty, tz + 7, ty, tz + 7, -12, rear + 4, -12, rear + 4, -4, tz, -4);
                turbos = () => { v.Round("sup", Rust, tx, ty + 4, ts * .8f); v.Round("sup", 0x2b1a14, tx, ty + 4, ts * .62f); for (int i = 0; i < 8; i++) v.Spoke("sup", 0xdfe7ea, tx, ty + 4, ts * .2f, ts * .56f, i * 45, 1.4f, .9f); };
            }
            // supercharger housings with their wheels
            for (int i = 0; i < d.sup; i++)
            {
                float x = rear + 2 + i * 17 * k, r = (i == 1 ? .84f : 1) * Mathf.Min(R * .66f, 36 * k), t = 15 * k;
                v.Shape("sup", 0x6fa39a, x, -r + 4, x + t * .3f, -r, x + t * .75f, -r, x + t, -r + 5, x + t, r - 5, x + t * .75f, r, x + t * .3f, r, x, r - 4); v.Round("sup", 0x3f6a63, x + t / 2, 0, t * .33f, r * .66f);
                foreach (float y in new[] { -.4f, -.2f, 0, .2f, .4f }) v.Box("sup", 0xcfe3df, x + t * .25f, y * r - 1, t * .5f, 2);
            }
            if (turbos != null) turbos();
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
            // cooling
            float close = m.end * 100;
            if (!air && d.cool == "chin") { v.Box("cool", Copper, -30 * k, R * .7f, 40 * k, R * .45f); for (int i = 1; i < 6; i++) v.Line("cool", 0x4b504a, -30 * k, R * (.7f + .45f * i / 6), 10 * k, R * (.7f + .45f * i / 6)); }
            if (!air && d.cool == "ring") { v.Box("cool", Copper, -28 * k, -H + 4, 10 * k, 2 * H - 8); for (int i = 1; i < 16; i++) v.Line("cool", 0x4b504a, -28 * k, -H + 4 + (2 * H - 8) * i / 16, -18 * k, -H + 4 + (2 * H - 8) * i / 16); }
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
                    if (d.scoop > 0 && (d.scoop == 3 || d.scoop == (q < 0 ? 1 : 2)) && !(q > 0 && d.cool == "chin"))
                    {
                        float x0 = Mathf.Max(line[0].x + 10 * k, -36 * k), x1 = Mathf.Lerp(rear, d.cover == 1 ? rear : joint, Mathf.Clamp01(d.scoopsize - .7f)), tall = 8.5f * k * d.scoopsize;
                        v.Shape("more", Paint, x0, q * at(x0), x0 - 3, q * (at(x0) + tall), Mathf.Lerp(x0, x1, .4f), q * (at(Mathf.Lerp(x0, x1, .4f)) + tall * .9f), x1, q * at(x1));
                    }
                    if (d.bumps == 1) for (int b = 0; b < d.banks; b++) { float x = b * pitch; v.Shape("more", q < 0 ? Paint : Shade, x - 19 * k, q * at(x - 19 * k), x - 6 * k, q * (at(x) + 8 * k), x + 6 * k, q * (at(x) + 8 * k), x + 28 * k, q * at(x + 28 * k)); }
                }
                if (d.scoop == 4) v.Box("more", 0xd5d5cc, -30 * k, -6 * d.scoopsize, 50 * k, 12 * d.scoopsize);
                if (d.cover == 2) { float cut = Mathf.Max(rear, joint - 14 * k); v.Shape("shape", 0xdcdcd3, cut, -at(cut), joint, -close, joint, close, cut, at(cut) * deeper(cut)); }
            }
            // exhausts
            if (d.turbo == 0)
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
            if (mid) v.Box(hubTab, metalHub, hub - 15 * hs, -30 * hs, hub2 - hub + 30 * hs, 60 * hs);
            else if (d.spin == 1)
            {
                var nosed = new List<Vector2>(); for (int i = 0; i < m.spinner.Count; i += 2) nosed.Add(new Vector2(hub + m.spinner[i] * 100, m.spinner[i + 1] * 100)); nosed.Add(new Vector2(foot, sr));
                v.Add("spin", metalHub, nosed.Select(p => new Vector2(p.x, -p.y)).Concat(Enumerable.Reverse(nosed)).ToArray());
            }
            else v.Shape("prop", Steel, foot, -13 * hs, hub - 12 * hs, -13 * hs, hub - 16 * hs, -10 * hs, tip + 6 * hs, -9 * hs, tip, -4 * hs, tip, 4 * hs, tip + 6 * hs, 9 * hs, hub - 16 * hs, 10 * hs, hub - 12 * hs, 13 * hs, foot, 13 * hs);
            // the joints other parts attach to
            float ball = Mathf.Max(5, (joint - tip) * .022f); var joints = mid ? new[] { joint, tail } : new[] { joint };
            foreach (float x in joints) { Piece p = v.Round("drive", Node, x + (x == joint ? 3 : -3), 0, ball); p.line = SketchView.Rgb(0x14361a); s.labels.Add(new SketchLabel("drive", "Attachment point", x + (x == joint ? 3 : -3), -ball)); }

            if (d.shaft > 0) s.labels.Add(new SketchLabel("drive", "Shaft", nose - d.shaft * 50, -4));
            if (d.sup > 0) s.labels.Add(new SketchLabel("sup", "Supercharger", rear + 9 * k, -Mathf.Min(R * .5f, 26 * k)));
            if (d.turbo > 0) s.labels.Add(new SketchLabel("sup", "Turbo", tx, ty - ts * .6f));
            s.labels.Add(new SketchLabel("layout", "Layout", -20 * k, -r0 * .8f)); s.labels.Add(new SketchLabel("cyl", "Cylinders", 0, -R * .8f)); s.labels.Add(new SketchLabel("prop", "Propeller", hub, -Mathf.Min(pr, H) * .8f));
            if (d.cool == "flaps") s.labels.Add(new SketchLabel("cool", "Cooling flaps", rear + 18 * k, -H - 8)); else if (d.cool != "away") s.labels.Add(new SketchLabel("cool", d.cool == "fan" ? "Cooling fan" : d.cool == "open" ? "Air flow" : "Radiator", d.cool == "open" ? -13 * k : -23 * k, d.cool == "chin" ? R * .8f : -H * .55f));
            if (d.cover > 0) { s.labels.Add(new SketchLabel("cowl", "Cowling", last * .5f, -H + 2)); s.labels.Add(new SketchLabel("shape", "Shape", line[3].x, -line[3].y + 2)); }
            if (d.spin > 0) s.labels.Add(new SketchLabel("spin", "Spinner", mid ? hub : hub - 14 * hs, -sr * .7f)); if (d.turbo == 0) s.labels.Add(new SketchLabel("more", "Exhausts", rear + 30 * k, d.stacks == 0 ? H : 10 * k)); if (d.scoop % 2 == 1 && d.cover > 0) s.labels.Add(new SketchLabel("more", "Scoop", -20 * k, -H - 6 * k));
            float left = mid ? tail - 12 : tip - 6, high = Mathf.Max(H * (1 + d.deep), close) + 16 + (d.scoop > 0 ? 6 * k * d.scoopsize : 0); v.frame = Rect.MinMaxRect(left, -high, joint + ball + 6, high);

            if (d.at != "front")                                // the engine is built turned round: propeller behind, so to the right
            {
                foreach (Piece p in v.pieces) foreach (Vector2[] path in p.outlines) for (int i = 0; i < path.Length; i++) path[i].x *= -1;
                s.labels = s.labels.ConvertAll(l => new SketchLabel(l.tab, l.text, -l.at.x, l.at.y)); v.frame = Rect.MinMaxRect(-v.frame.xMax, v.frame.yMin, -v.frame.xMin, v.frame.yMax);
            }

            // ---- from the front
            if (d.turbo > 0) foreach (int q in d.turbo == 2 ? new[] { -1, 1 } : new[] { 0 }) { w.Round("sup", Rust, q * R * .8f, H * .85f, 14); w.Round("sup", 0x2b1a14, q * R * .8f, H * .85f, 5); }
            for (int b = d.banks - 1; b >= 0; b--) for (int i = 0; i < d.per; i++) w.Spoke("cyl", air ? b > 0 ? 0x5f645e : Metal : b > 0 ? 0x56616a : Jacket, 0, 0, r0 * .6f, R, 360f / d.per * (i + (float)(d.banks - 1 - b) / d.banks), 8 * k, 10.5f * k);
            w.Round("layout", Case, 0, 0, r0 * .85f);
            if (!air && d.cool == "chin") w.Box("cool", Copper, -22 * k, R * .7f, 44 * k, R * .45f);
            if (!air && d.cool == "ring") w.Add("cool", Copper, SketchView.Circle(0, 0, H - 4, H - 4), SketchView.Circle(0, 0, H * .6f, H * .6f));
            if (d.cool == "fan") for (int i = 0; i < 12; i++) w.Spoke("cool", 0xd9c48c, 0, 0, r0 * .8f, R * .72f, i * 30 + 8, 2, 4);
            if (d.cover > 0)
            {
                Func<float, Vector2[]> round = r => { Vector2[] c = SketchView.Circle(0, 0, r, r); for (int i = 0; i < c.Length; i++) if (c[i].y > 0) c[i].y *= 1 + d.deep; return c; };
                w.Add("shape", Paint, round(H), round(m.mouth * 100)).fill.a = 237; if (d.lip > 0) w.Add("cowl", Tints[d.lip], round(Mathf.Lerp(m.mouth * 100, H, .55f)), round(m.mouth * 100));
                foreach (int q in new[] { -1, 1 }) if (d.scoop == 3 || d.scoop == (q < 0 ? 1 : 2)) w.Box("more", Shade, -12 * k * Mathf.Sqrt(d.scoopsize), q < 0 ? -H - 7 * k * d.scoopsize : H * (1 + d.deep) - 2, 24 * k * Mathf.Sqrt(d.scoopsize), 7 * k * d.scoopsize + 2);
                if (d.scoop == 4) foreach (int q in new[] { -1, 1 }) w.Box("more", Shade, q < 0 ? -H - 7 * k * d.scoopsize : H - 2, -12 * k, 7 * k * d.scoopsize + 2, 24 * k);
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
            w.Round(hubTab, metalHub, 0, 0, d.spin > 0 ? sr : 14 * hs);
            float reach = Mathf.Max(pr, H * (1 + d.deep) + 16) + 2; w.frame = new Rect(-reach, -reach, 2 * reach, 2 * reach);
            return s;
        }
    }
}
