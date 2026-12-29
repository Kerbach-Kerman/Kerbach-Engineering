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
        public override string Name(string design) { return EngineDesign.Parse(design).Name; }
        public override string Get(string design, string key) { return EngineDesign.Parse(design).Get(key); }

        public override string Set(string design, string key, string value)
        {
            EngineDesign d = EngineDesign.Parse(design);
            d.Set(key, value); d.Tidy();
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
            return new List<DesignTab> {
                tab("layout", "Layout", new[] {
                    Pick("layout", "Layout", new Option("Radial", "Radial", "cylinders in a circle"), new Option("Rotary", "Rotary", "the whole engine spins", null, Later), new Option("Inline", "Inline", "one bank", null, Later), new Option("V", "V", "two banks", null, Later),
                        new Option("InvV", "Upside-down V", "low thrust line", null, Later), new Option("Flat", "Flat", "low and wide", null, Later), new Option("W", "W", "three banks", null, Later), new Option("X", "X", "four banks", null, Later),
                        new Option("H", "H", "two flat engines", null, Later), new Option("Opp", "Opposed piston", "diesel", null, Later)),
                    Pick("era", "Era", EngineDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(d.layout, i))).ToArray()) }),
                tab("cyl", "Cylinders", new[] {
                    Slide("per", "Per bank", 1, 9, 1, "<b>" + d.per + "</b> × " + d.banks + " = " + d.Cylinders + " in all"),
                    Pick("banks", "Banks", Enumerable.Range(1, 4).Select(n => new Option(n, n.ToString(), null, null, n > 1 && d.per == 1 ? "One cylinder has one bank" : null)).ToArray()),
                    Slide("lit", "Displacement", .5f, 4, .1f, "<b>" + N(d.lit, 1) + " litres</b> each, " + N(d.Litres, 1) + " in all") }),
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
                    Pick("spin", "Spinner", new Option(0, "Hub only"), new Option(1, "Pointed"), new Option(2, "Blunt")) }),
                tab("cowl", "Cowling", new[] { new Row { key = "cowl", title = "Cowling", search = true, options = EngineDesign.Cowls.Select((c, i) => {
                    int era = Array.IndexOf(EngineDesign.Eras, c.era);
                    return new Option(i, c.name, c.about, era < 0 ? null : PartName(d.layout, era)) { era = era, country = c.country };
                }).ToList() } }) };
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

        public override string Note(string design) { return "Era: " + EngineDesign.Eras[EngineDesign.Parse(design).era]; }

        public override string Warning(string design)
        {
            EngineFigures f = EngineDesign.Parse(design).Figures();
            if (f.horsepower < f.least - 1) return "Too little for this propeller, it needs " + N(Mathf.Ceil(f.least / 10) * 10) + " horsepower";
            return f.used < f.horsepower - 5 ? "Propeller can use only " + N(Mathf.Round(f.used / 10) * 10) + " horsepower" : null;
        }

        // ---- the drawing

        const int Metal = 0x8a8f88, Jacket = 0x7f8b93, Case = 0xb7bcb0, Copper = 0xa98348, Rust = 0xa4533a, Pipe = 0x7d97a3, Paint = 0xe9e9e1, Shade = 0xcfcfc6, Blade = 0x30342f, Tip = 0xd9a92a, Red = 0xb8442f, Steel = 0xa9afa4, Node = 0x7ed957;

        public override Sketch Draw(string design)
        {
            EngineDesign d = EngineDesign.Parse(design); EngineMeasures m = EngineBuilder.Measure(d); var s = new Sketch(); SketchView v = s.side, w = s.front;
            float k = m.size, r0 = m.crankcase * 100, R = m.head * 100, pitch = m.pitch * 100, last = m.last * 100, joint = m.joint * 100, nose = m.nose * 100, hub = m.hub * 100, hub2 = m.hub2 * 100, H = m.cowl * 100, tail = m.tail * 100, hs = m.hubSize;
            float rear = last + 14 * k; bool air = d.liquid == 0, mid = d.at == "mid"; Cowl c = d.Cowling; int metal = air ? Metal : Jacket; float pr = d.dia * 50;

            // ---- from the side. Shaft and tail cone
            if (d.shaft > 0)
            {
                v.Box("drive", 0xc4c9bb, nose - d.shaft * 100, -4, d.shaft * 100 + 6, 8);
                for (float x = nose - 40; x > nose - d.shaft * 100 + 25; x -= 70) v.Box("drive", 0x6f7b70, x, -9, 9, 18);
                float g = nose - d.shaft * 100; v.Shape("drive", 0x8f9b90, g - 2, -10, g + 6, -18, g + 24, -18, g + 32, -8, g + 32, 8, g + 24, 18, g + 6, 18, g - 2, 10);
            }
            if (mid) { float x = hub - 17 * hs; v.Shape("drive", 0x8f9b90, x, -28 * hs, tail + 12, -36, tail, -36, tail, 36, tail + 12, 36, x, 28 * hs); }
            // turbo: rust-red exhaust into the turbine, grey-blue air pipe back to the engine
            float tx = joint - 16, ty = R * .62f;
            if (d.turbo > 0)
            {
                v.Shape("sup", Rust, last + 4, R * .5f, last + 12, R * .5f, last + 18, ty + 8, tx, ty + 8, tx, ty + 16, last + 10, ty + 16);
                v.Shape("sup", Pipe, tx + 10, ty, tx + 18, ty, tx + 18, -12, rear + 4, -12, rear + 4, -4, tx + 10, -4);
                v.Round("sup", Rust, tx, ty + 4, 14); v.Round("sup", 0x2b1a14, tx, ty + 4, 5); v.Round("sup", Pipe, tx + 18, ty + 4, 12); for (int i = 0; i < 6; i++) v.Spoke("sup", 0xdfe7ea, tx + 18, ty + 4, 3, 10, i * 60, 1.4f, .9f);
            }
            // supercharger housings with their wheels
            for (int i = 0; i < d.sup; i++)
            {
                float x = rear + 2 + i * 17 * k, r = (i == 1 ? .84f : 1) * Mathf.Min(R * .66f, 36 * k), t = 15 * k;
                v.Shape("sup", 0x6fa39a, x, -r + 4, x + t * .3f, -r, x + t * .75f, -r, x + t, -r + 5, x + t, r - 5, x + t * .75f, r, x + t * .3f, r, x, r - 4); v.Round("sup", 0x3f6a63, x + t / 2, 0, t * .33f, r * .66f);
                foreach (float y in new[] { -.4f, -.2f, 0, .2f, .4f }) v.Box("sup", 0xcfe3df, x + t * .25f, y * r - 1, t * .5f, 2);
            }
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
            float mouth = -c.ahead * 100 * k, close = m.end * 100;
            if (!air && d.cool == "chin") { v.Box("cool", Copper, -30 * k, R * .7f, 40 * k, R * .45f); for (int i = 1; i < 6; i++) v.Line("cool", 0x4b504a, -30 * k, R * (.7f + .45f * i / 6), 10 * k, R * (.7f + .45f * i / 6)); }
            if (!air && d.cool == "ring") { v.Box("cool", Copper, -28 * k, -H + 4, 10 * k, 2 * H - 8); for (int i = 1; i < 16; i++) v.Line("cool", 0x4b504a, -28 * k, -H + 4 + (2 * H - 8) * i / 16, -18 * k, -H + 4 + (2 * H - 8) * i / 16); }
            if (d.cool == "flaps") foreach (int q in new[] { -1, 1 }) v.Shape("cool", 0xc9b27a, rear, q * (H - 4), rear, q * H, rear + 22 * k, q * (H + 11), rear + 22 * k, q * (H + 7));
            if (d.cool == "open") v.Box("cool", Copper, -14 * k, -H * .7f, 3, H * 1.4f);
            if (d.cool == "fan") for (int i = -4; i <= 4; i++) v.Shape("cool", 0xd9c48c, -28 * k, i * H * .17f - 3, -18 * k, i * H * .17f + 1, -18 * k, i * H * .17f + 4, -28 * k, i * H * .17f);
            // cowling, cut open towards the viewer
            if (d.cowl > 0)
            {
                float back = c.ring ? last + 12 * k : joint, len = c.nose * 100 * k; var line = new List<Vector2>();
                for (int i = 0; i <= 6; i++) { float t = i / 6f; line.Add(new Vector2(mouth + len * t, H * (c.mouth + (1 - c.mouth) * Mathf.Pow(1 - Mathf.Pow(1 - t, c.round), 1 / c.round)))); }
                if (c.ring) line.Add(new Vector2(back, H)); else { line.Add(new Vector2(rear, H)); line.Add(new Vector2(back, close)); }
                foreach (int q in new[] { -1, 1 })
                    v.Add("cowl", q < 0 ? Paint : Shade, line.Select(p => new Vector2(p.x, q * p.y)).Concat(Enumerable.Reverse(line).Select(p => new Vector2(p.x, q * (p.y - 5)))).ToArray());
                if (!c.ring) { float cut = Mathf.Max(rear, joint - 14 * k), yc = Mathf.Lerp(H, close, Mathf.InverseLerp(rear, back, cut)); v.Shape("cowl", 0xdcdcd3, cut, -yc, back, -close, back, close, cut, yc); }
                if (c.scoop) v.Shape("cowl", Paint, mouth + len * .7f, -H, mouth + len * .8f, -H - 10, mouth + len + 24, -H - 7, mouth + len + 40, -H);
                if (c.bumps) for (int b = 0; b < d.banks; b++) v.Shape("cowl", Paint, b * pitch - 9 * k, -H, b * pitch - 5 * k, -H - 5, b * pitch + 5 * k, -H - 5, b * pitch + 9 * k, -H);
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
            int metalHub = d.spin > 0 ? Red : Steel; float tip = m.front * 100, foot = hub2 + 13 * hs;
            if (mid) v.Box("prop", metalHub, hub - 15 * hs, -30 * hs, hub2 - hub + 30 * hs, 60 * hs);
            else if (d.spin == 1) v.Shape("prop", Red, foot, -27 * hs, hub - 10 * hs, -26 * hs, hub - 35 * hs, -17 * hs, tip + 5 * hs, -6 * hs, tip, 0, tip + 5 * hs, 6 * hs, hub - 35 * hs, 17 * hs, hub - 10 * hs, 26 * hs, foot, 27 * hs);
            else if (d.spin == 2) v.Shape("prop", Red, foot, -27 * hs, hub - 10 * hs, -26 * hs, hub - 27 * hs, -20 * hs, tip + 2 * hs, -10 * hs, tip, 0, tip + 2 * hs, 10 * hs, hub - 27 * hs, 20 * hs, hub - 10 * hs, 26 * hs, foot, 27 * hs);
            else v.Shape("prop", Steel, foot, -13 * hs, hub - 12 * hs, -13 * hs, hub - 16 * hs, -10 * hs, tip + 6 * hs, -9 * hs, tip, -4 * hs, tip, 4 * hs, tip + 6 * hs, 9 * hs, hub - 16 * hs, 10 * hs, hub - 12 * hs, 13 * hs, foot, 13 * hs);
            // the joints other parts attach to
            float ball = Mathf.Max(5, (joint - tip) * .022f); var joints = mid ? new[] { joint, tail } : new[] { joint };
            foreach (float x in joints) { Piece p = v.Round("drive", Node, x + (x == joint ? 3 : -3), 0, ball); p.line = SketchView.Rgb(0x14361a); s.labels.Add(new SketchLabel("drive", "Attachment point", x + (x == joint ? 3 : -3), -ball)); }

            if (d.shaft > 0) s.labels.Add(new SketchLabel("drive", "Shaft", nose - d.shaft * 50, -4));
            if (d.sup > 0) s.labels.Add(new SketchLabel("sup", "Supercharger", rear + 9 * k, -Mathf.Min(R * .5f, 26 * k)));
            if (d.turbo > 0) s.labels.Add(new SketchLabel("sup", "Turbo", tx, ty - 9));
            s.labels.Add(new SketchLabel("layout", "Layout", -20 * k, -r0 * .8f)); s.labels.Add(new SketchLabel("cyl", "Cylinders", 0, -R * .8f)); s.labels.Add(new SketchLabel("prop", "Propeller", hub, -Mathf.Min(pr, H) * .8f));
            if (d.cool == "flaps") s.labels.Add(new SketchLabel("cool", "Cooling flaps", rear + 18 * k, -H - 8)); else if (d.cool != "away") s.labels.Add(new SketchLabel("cool", d.cool == "fan" ? "Cooling fan" : d.cool == "open" ? "Air flow" : "Radiator", d.cool == "open" ? -13 * k : -23 * k, d.cool == "chin" ? R * .8f : -H * .55f));
            if (d.cowl > 0) s.labels.Add(new SketchLabel("cowl", "Cowling", last * .5f, -H + 2));
            float left = mid ? tail - 12 : tip - 6, high = Mathf.Max(H, close) + 16; v.frame = Rect.MinMaxRect(left, -high, joint + ball + 6, high);

            if (d.at != "front")                                // the engine is built turned round: propeller behind, so to the right
            {
                foreach (Piece p in v.pieces) foreach (Vector2[] line in p.outlines) for (int i = 0; i < line.Length; i++) line[i].x *= -1;
                s.labels = s.labels.ConvertAll(l => new SketchLabel(l.tab, l.text, -l.at.x, l.at.y)); v.frame = Rect.MinMaxRect(-v.frame.xMax, v.frame.yMin, -v.frame.xMin, v.frame.yMax);
            }

            // ---- from the front
            if (d.turbo > 0) foreach (int q in d.turbo == 2 ? new[] { -1, 1 } : new[] { 0 }) { w.Round("sup", Rust, q * R * .8f, H * .85f, 14); w.Round("sup", 0x2b1a14, q * R * .8f, H * .85f, 5); }
            for (int b = d.banks - 1; b >= 0; b--) for (int i = 0; i < d.per; i++) w.Spoke("cyl", air ? b > 0 ? 0x5f645e : Metal : b > 0 ? 0x56616a : Jacket, 0, 0, r0 * .6f, R, 360f / d.per * (i + (float)(d.banks - 1 - b) / d.banks), 8 * k, 10.5f * k);
            w.Round("layout", Case, 0, 0, r0 * .85f);
            if (!air && d.cool == "chin") w.Box("cool", Copper, -22 * k, R * .7f, 44 * k, R * .45f);
            if (!air && d.cool == "ring") w.Add("cool", Copper, SketchView.Circle(0, 0, H - 4, H - 4), SketchView.Circle(0, 0, H * .6f, H * .6f));
            if (d.cool == "fan") for (int i = 0; i < 12; i++) w.Spoke("cool", 0xd9c48c, 0, 0, r0 * .8f, R * .72f, i * 30 + 8, 2, 4);
            if (d.cowl > 0) w.Add("cowl", Paint, SketchView.Circle(0, 0, H, H), SketchView.Circle(0, 0, H * c.mouth, H * c.mouth)).fill.a = 237;
            for (int n = d.contra; n >= 0; n--)
            {
                for (int i = 0; i < d.blades; i++)
                {
                    float a = i * 360f / d.blades + (n == 1 ? 180f / d.blades : 0);
                    w.Spoke("prop", n == 1 ? 0x4a5048 : Blade, 0, 0, 8, pr, a, 4, bw * .75f).line = SketchView.Rgb(0x7b8475); w.Spoke("prop", Tip, 0, 0, pr * .9f, pr, a, bw * .75f, bw * .75f);
                }
                if (d.blades == 1) w.Spoke("prop", 0x8f9b90, 0, 0, 8, 38 * hs, 180, 6, 8);
            }
            w.Round("prop", metalHub, 0, 0, (d.spin > 0 ? 27 : 14) * hs);
            float reach = Mathf.Max(pr, H + 16) + 2; w.frame = new Rect(-reach, -reach, 2 * reach, 2 * reach);
            return s;
        }
    }
}
