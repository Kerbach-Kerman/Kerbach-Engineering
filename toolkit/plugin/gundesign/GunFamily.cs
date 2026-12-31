// What the designer window (../designer/DesignerWindow.cs) must know about guns: tabs and choices, the drawing, the dials. The figures are GunDesign's.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A real gun to start from.</summary>
    public class GunPreset
    {
        public string name, design; public int era; public string country;
        GunPreset(string name, int era, string country, string design) { this.name = name; this.era = era; this.country = country; this.design = GunDesign.Parse("era:" + era + " " + design).ToString(); }
        const string Fast = "cal:12.7 bar:72 muz:cone cool:jacket belt:AP,API,INC ";
        public static readonly GunPreset[] All = {
            new GunPreset("AN/M2 .50", 3, "USA", Fast), new GunPreset("AN/M2 .50, three in a wing", 3, "USA", Fast + "nx:3 gx:.2"), new GunPreset("AN/M2 .50, two by two", 3, "USA", Fast + "nx:2 ny:2 gx:.24 gy:.28"),
            new GunPreset("Browning .303, four in a wing", 2, "Britain", "cal:7.7 bar:79 muz:cone cool:jacket belt:AP,INC nx:4 gx:.16"), new GunPreset("Hispano Mk II pair", 2, "Britain", "cal:20 bar:80 muz:plain cool:bare belt:HE,API nx:2 gx:.3"),
            new GunPreset("Vickers pair", 0, "Britain", "cal:7.7 bar:94 muz:boost cool:water belt:Ball,Ball,INC nx:2 gx:.24"), new GunPreset("Becker", 0, "Germany", "cal:20 bar:40 muz:plain cool:bare belt:HE,Ball feed:drum drum:15 trace:0"),
            new GunPreset("MK 108", 3, "Germany", "cal:30 bar:19 muz:plain cool:bare belt:MINE"), new GunPreset("BK 5", 3, "Germany", "cal:50 bar:60 muz:brake cool:bare belt:HE"), new GunPreset("Molins", 3, "Britain", "cal:57 bar:50 muz:plain cool:bare belt:AP"),
            new GunPreset("BK 7,5", 3, "Germany", "cal:75 bar:41 muz:brake cool:bare belt:AP"), new GunPreset("Ansaldo 102 mm", 3, "Italy", "cal:102 bar:35 muz:plain cool:bare belt:HE") };
    }

    public class GunFamily : DesignFamily
    {
        public static readonly GunFamily One = new GunFamily();
        /// <summary>The player's own presets, name and design; set by the plugin.</summary>
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();

        public override string Header { get { return "GUN DESIGNER"; } }
        public override string FirstTab { get { return "cal"; } }
        public static string PartName(int era) { return "kerbachDesign_gun_" + new[] { "ww1", "interwar", "ww2early", "ww2late", "postwar" }[era]; }

        static string N(float f, string form = "0.###") { return f.ToString(form, CultureInfo.InvariantCulture); }
        static string Cm(float metres) { return N(Mathf.Round(metres * 100)) + " cm"; }
        static string Kg(float kg) { return N(kg, kg < 10 ? "0.0" : "#,0") + " kg"; }

        public override string Name(string design)
        {
            string plain = GunDesign.Parse(design).ToString(); GunPreset like = GunPreset.All.FirstOrDefault(p => p.design == plain); return like != null ? like.name : GunDesign.Parse(design).Name;
        }

        public override string Get(string design, string key)
        {
            GunDesign d = GunDesign.Parse(design);
            switch (key)
            {
                case "gx": case "gy": case "drum": return key == "gx" ? N(d.gx * 100) : key == "gy" ? N(d.gy * 100) : d.drum.ToString();
                case "add": case "cut": return "";
                case "preset": string plain = d.ToString(); return GunPreset.All.Select(p => p.design).Concat(Own().Select(p => GunDesign.Parse(p.Value).ToString())).FirstOrDefault(p => p == plain) ?? "";
            }
            foreach (string word in d.ToString().Split(' ')) if (word.StartsWith(key + ":")) return word.Substring(key.Length + 1);
            return "";
        }

        public override string Set(string design, string key, string value)
        {
            GunDesign d = GunDesign.Parse(design); string[] order = d.Order; int at;
            switch (key)
            {
                case "preset": return GunDesign.Parse(value).ToString();
                case "add": if (order.Length < 10) d.belt += "," + value; break;
                case "cut": if (order.Length > 1 && int.TryParse(value, out at) && at < order.Length) d.belt = string.Join(",", order.Where((r, i) => i != at).ToArray()); break;
                case "gx": case "gy": return GunDesign.Parse(design + " " + key + ":" + N(float.Parse(value, CultureInfo.InvariantCulture) / 100)).ToString();
                default: return GunDesign.Parse(design + " " + key + ":" + value).ToString();           // the last word wins
            }
            d.Tidy(); return d.ToString();
        }

        const string Research = "kerbachOption_gun";
        static readonly Dictionary<string, string> Locks = new Dictionary<string, string> { { "cone", "FlashCone" }, { "brake", "Brake" }, { "heavy", "HeavyBarrel" }, { "AP", "RoundsAP" }, { "API", "RoundsAPI" }, { "MINE", "RoundsMine" } };
        static string Lock(string value) { string name; return Locks.TryGetValue(value, out name) ? Research + name : null; }
        static Row Pick(string key, string title, params Option[] options) { return new Row { key = key, title = title, options = options.ToList() }; }
        static Row Slide(string key, string title, float least, float most, float step, string text) { return new Row { key = key, title = title, least = least, most = most, step = step, text = text }; }
        static Row Say(string title, string text) { return new Row { title = title, text = text }; }

        /// <summary>The parts that unlock what this design uses, for strategy mods.</summary>
        public List<string> Used(string design)
        {
            GunDesign d = GunDesign.Parse(design); return new[] { d.muz, d.cool }.Concat(d.Order).Select(Lock).Where(l => l != null).Distinct().ToList();
        }

        /// <summary>Rounds that aren't researched become plain ones, because a preset may bring them. said: what was changed, or null.</summary>
        public string Allowed(string design, Func<string, string> locked, out string said)
        {
            GunDesign d = GunDesign.Parse(design); string[] order = d.Order, may = order.Select(r => Lock(r) != null && locked(Lock(r)) != null ? r == "MINE" ? "HE" : "Ball" : r).ToArray();
            string[] gone = order.Where((r, i) => may[i] != r).Distinct().Select(r => GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)]).ToArray();
            said = gone.Length == 0 ? null : string.Join(", ", gone) + " rounds not researched yet, replaced"; d.belt = string.Join(",", may); d.Tidy(); return d.ToString();
        }

        public override List<DesignTab> Tabs(string design)
        {
            GunDesign d = GunDesign.Parse(design); GunFigures f = d.Figures(); var tabs = new List<DesignTab>(); float[] worse = d.Strain;
            Func<string, string, DesignTab> tab = (id, title) => { var t = new DesignTab { id = id, title = title }; tabs.Add(t); return t; };
            Func<Action<GunDesign>, GunDesign> with = change => { GunDesign o = GunDesign.Parse(design); change(o); o.Tidy(); return o; };

            DesignTab one = tab("real", "Real guns");
            one.rows.Add(new Row { key = "preset", search = true, options = GunPreset.All.Select(p => new Option(p.design, p.name, GunDesign.CaliberName(GunDesign.Parse(p.design).cal), PartName(p.era)) { era = p.era, country = p.country })
                .Concat(Own().Select(p => { GunDesign o = GunDesign.Parse(p.Value); return new Option(o.ToString(), p.Key, GunDesign.CaliberName(o.cal), PartName(o.era)) { era = o.era, country = "Yours" }; })).ToList() });

            one = tab("cal", "Caliber");
            one.rows.Add(Pick("era", "Technology", GunDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(i))).ToArray()));
            one.rows.Add(Slide("cal", "Caliber", 7.5f, GunDesign.LargestCaliber, .1f, "<b>" + N(d.cal, "0.0") + " mm</b>"));
            one.rows.Add(Pick("cal", "Presets", GunDesign.RealCalibers.Select(c => new Option(N(c), GunDesign.CaliberName(c))).ToArray()));
            one.rows.Add(Say("Size", worse[1] < .01f ? GunDesign.Eras[d.era] + " guns are at their best up to " + N(d.BestCaliber) + " mm"
                : "Large for " + GunDesign.Eras[d.era] + " guns: " + (worse[0] < .01f ? "" : N(worse[0] * 100, "0") + "% heavier, ") + "shells " + N(worse[1] * 100, "0") + "% slower, fires " + N(worse[2] * 100, "0") + "% slower, hotter"));
            one.rows.Add(Say("Ammo box", d.feed == "drum" ? "None needed, the drum holds the rounds" : "A self-filling box holds " + GunDesign.CaliberName(d.cal) + " rounds, " + Kg(d.RoundWeight * 100) + " for 100"));

            one = tab("bar", "Barrel");
            one.rows.Add(Slide("bar", "Length", 15, d.LongestBar, 1, "<b>" + N(d.Barrel, "0.00") + " m</b>, " + N(d.Speed, "0") + " m/s"));
            string[] titles = { "Plain", "Flash cone", "Brake", "Booster" }, hints = { null, "hides the flash", "less recoil, tighter", "faster, wider" };
            one.rows.Add(Pick("muz", "Muzzle", GunDesign.Muzzles.Select((m, i) => new Option(m, titles[i], hints[i], Lock(m))).ToArray()));
            one.rows.Add(Say("Spread", "8 of 10 shots land within <b>" + N(f.spread, "0.0") + " m</b> at 300 m"));

            one = tab("cool", "Cooling");
            titles = new[] { "Bare barrel", "Perforated jacket", "Fins and air shroud", "Heavy barrel", "Water jacket" };
            one.rows.Add(Pick("cool", "Cooling", GunDesign.Coolings.Select((c, i) => { GunFigures o = with(x => x.cool = c).Figures(); return new Option(c, titles[i], N(o.hot, "0") + " s / " + N(o.ready, "0") + " s, " + Kg(o.kg), Lock(c)); }).ToArray()));
            one.rows.Add(Say("", "On the buttons: fires until it overheats / cools down again, weight of the part"));
            one.rows.Add(Say("Long fight", (f.hot == 0 ? "Each shot overheats it. It" : "This one") + " can fire <b>" + N(100 * f.share, "0") + "%</b> of the time"));

            one = tab("belt", "Belt"); string[] order = d.Order;
            one.rows.Add(new Row { key = "cut", title = "Order", tight = true, options = order.Select((r, i) => new Option(i, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)])).ToList() });
            one.rows.Add(new Row { key = "add", title = "Add a round", tall = true, options = GunDesign.Rounds.Where(d.Loads).Select(r => { GunRound g = d.Round(r); return new Option(r, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)], N(g.damage, g.damage < 20 ? "0.0" : "0") + " / " + N(g.steel, "0"), Lock(r), order.Length > 9 ? "the belt holds 10 rounds" : null); }).ToList() });
            one.rows.Add(Say("", "Damage a hit / mm of steel. Click a round in the order to take it out"));
            one.rows.Add(Pick("feed", "Feed", new Option("belt", d.OneByOne ? "By hand from an ammo box" : "Belt from an ammo box"), new Option("drum", "Drum, no box needed", null, null, d.OneByOne ? "up to " + N(GunDesign.LoadedByHand) + " mm" : null)));
            if (d.feed == "drum") one.rows.Add(Slide("drum", "Drum size", 10, d.DrumMost, 1, "<b>" + d.drum + " rounds</b>, " + Cm(d.DrumWide) + " wide, " + N(d.drum / (f.rate / d.Guns) * 60, "0.0") + " s"));
            one.rows.Add(Pick("trace", "Tracers", new Option(0, "None"), new Option(3, "Every 3rd"), new Option(4, "Every 4th"), new Option(5, "Every 5th")));

            one = tab("arr", "Array");
            Func<float, float> most = gap => Mathf.Max(60, Mathf.Round(gap * 100) + 30);
            one.rows.Add(Slide("nx", "Side by side", 1, 6, 1, "<b>" + d.nx + "</b>")); one.rows.Add(Slide("gx", "Spacing", Mathf.Round(d.Gap * 100), most(d.Gap), 1, "<b>" + Cm(d.gx) + "</b>"));
            one.rows.Add(Slide("ny", "Stacked", 1, 4, 1, "<b>" + d.ny + "</b>" + (d.Guns > 1 ? ", " + d.Guns + " guns in all" : ""))); one.rows.Add(Slide("gy", "Spacing", Mathf.Round(d.Rise * 100), most(d.Rise), 1, "<b>" + Cm(d.gy) + "</b>"));

            one = tab("mnt", "Mount");
            titles = new[] { "Fixed", "Gun ring", "Ball mount", "Dome turret", "Ball turret" };
            // a mount that the guns don't fit stays a button: it says by how much (User, 2026-12-30). The others aren't modeled yet
            one.rows.Add(Pick("mount", "Mount", GunDesign.Mounts.Select((m, i) => { string why = i == 0 ? null : d.Why(m); return new Option(m, titles[i], i == 0 ? "wing or nose" : why != null ? d.Stuck(m) : null, null, i == 0 || why != null ? null : "not built yet") { why = why }; }).ToArray()));
            one.rows.Add(Say("Aim", "The guns point straight ahead, the pilot aims the aircraft")); one.rows.Add(Say("Strength", "<b>" + N(f.hits, "#,0") + "</b> hit points"));
            if (f.frame >= 1) one.rows.Add(Say("Airframe", "<b>" + Kg(f.frame) + "</b> of the weight is structure to stand the recoil" + (d.Turns ? " from every side" : "") + (d.muz == "brake" ? "" : ", a muzzle brake cuts it")));
            return tabs;
        }

        public override List<Dial> Figures(string design)
        {
            GunDesign d = GunDesign.Parse(design); GunFigures f = d.Figures(); var rounds = d.Order.Select(d.Round).ToList();
            return new List<Dial> { new Dial("Overheats", f.hot, " s"), new Dial("Cools in", f.ready, " s"), new Dial("Spread", f.spread, " m", 1), new Dial("Shots/min", Mathf.Round(f.rate / (f.rate < 100 ? 1 : 10)) * (f.rate < 100 ? 1 : 10)), new Dial("Damage/s", rounds.Average(r => r.damage) * f.rate / 60),
                new Dial("Pierces", rounds.Max(r => r.steel), " mm"), new Dial("Weight", f.kg, " kg"), new Dial("Cost", f.cost) };
        }

        public override string Note(string design) { int n = GunDesign.Parse(design).Guns; return n > 1 ? "One part instead of " + n : "One gun"; }
        public override string Warning(string design) { return null; }

        // ---- the drawing, in centimetres: the muzzle at 0, the guns point to the left, y down
        public override Sketch Draw(string design)
        {
            GunDesign d = GunDesign.Parse(design); var s = new Sketch { most = 4 }; SketchView v = s.side, w = s.front; const int Node = 0x7ed957;
            float k = d.Scale * 100, c = d.cal / 10, hu = d.Body.top * k, hd = -d.Body.under * k, h = d.HalfWidth * 100, B = d.Front * 100, RL = (d.Body.rear - d.Body.front) * k, br = Mathf.Max(c * .85f, 1), drop = (d.ny - 1) * d.gy * 50, dw = d.DrumWide * 100, dh = d.DrumHigh * 100;
            float J = br * new[] { 1, 1.9f, 2.3f, 1.55f, 2.9f }[Array.IndexOf(GunDesign.Coolings, d.cool)], ball = Mathf.Max(2.1f, (B + RL) / 75), l = c * 5.5f; string[] order = d.Order; Color32 rim = SketchView.Rgb(0x8d9a84);
            if (d.ny > 1) v.Box("arr", 0x6f7b70, B + RL * .35f, -drop, RL * .12f, drop * 2 + hd + 2);
            for (int j = 0; j < d.ny; j++)
            {
                float y = -drop + j * d.gy * 100, x1 = d.cool == "heavy" ? B * .04f : B * .12f;
                if (d.muz == "cone") v.Shape("bar", 0x55594f, 2, y - br, -c * 3.2f, y - br * 2.1f, -c * 3.2f, y + br * 2.1f, 2, y + br);
                if (d.muz == "brake") { v.Box("bar", 0x55594f, -c * 3.6f, y - br * 1.7f, c * 3.9f, br * 3.4f); foreach (float q in new[] { .7f, 2.1f }) v.Box("bar", 0x191b18, -c * 3.6f + c * q, y - br * 1.7f, c * .7f, br * 3.4f); }
                if (d.muz == "boost") { v.Box("bar", 0x55594f, -c * 2.6f, y - br * 2.3f, c * 4, br * 4.6f); v.Box("bar", 0x777d74, -c * 3.4f, y - br * 1.4f, c * .9f, br * 2.8f); }
                v.Box("bar", 0x777d74, 0, y - br, B, br * 2);
                if (d.cool == "jacket") { v.Box("cool", 0x8a8f88, x1, y - J, B - x1, J * 2); for (float x = x1 + J * 1.6f; x < B - J; x += J * 2.2f) v.Round("cool", 0x191b18, x, y, J * .55f, J * .42f); }
                if (d.cool == "heavy") v.Box("cool", 0x8a8f88, x1, y - J, B - x1, J * 2);
                if (d.cool == "fins") { v.Box("cool", 0x9aa197, x1, y - J, B - x1, J * 2); for (float x = x1 + 1.5f; x < B - 1; x += Mathf.Max(2, B / 34)) v.Box("cool", 0x4b504a, x, y - J * .86f, .7f, J * 1.72f); }
                if (d.cool == "water") { v.Box("cool", 0x6b8a94, x1, y - J, B - x1, J * 2); v.Box("cool", 0x8fb0ba, x1, y - J * .45f, B - x1, J * .35f); v.Box("cool", 0x4c646c, x1 + 3, y - J - 1.6f, 3, 1.8f); }
                v.Box("cal", 0xa3a99d, B, y - hu, RL, hu + hd); v.Box("cal", 0x7b8276, B + RL * .1f, y - hu, RL * .5f, (hu + hd) * .18f);
                if (d.OneByOne) { v.Box("belt", 0xc9a55a, B + RL * .3f, y - hu - c * 1.5f, l, c * 1.3f); v.Shape("belt", GunDesign.RoundColor(order[0]), B + RL * .3f, y - hu - c * 1.5f, B + RL * .3f - c * 1.7f, y - hu - c * .85f, B + RL * .3f, y - hu - c * .2f).line = rim; continue; }      // one round lying ready
                if (j > 0 && d.gy * 100 <= hu + hd + (d.feed == "drum" ? dh : c * 9)) continue;       // no room to see the belt between the rows
                if (d.feed == "drum")
                {
                    float m = B + RL * .3f, wide = d.cal < 10 ? dw : l * 1.05f; v.Box("belt", 0x8a8f88, m - wide / 2, y - hu - dh, wide, dh); foreach (float q in new[] { .3f, .7f }) v.Box("belt", 0x5d6658, m - wide / 2, y - hu - dh * q - .5f, wide, 1); continue;
                }
                float step = c * 1.7f; for (int i = 0; i < 8; i++)
                {
                    float x = B + RL * .12f + i * step, top = y - hu - l - 1 - Mathf.Sin(i / 7f * Mathf.PI) * l * .7f, r = c * 1.35f;
                    v.Box("belt", 0xc9a55a, x, top, r, l); v.Shape("belt", GunDesign.RoundColor(order[i % order.Length]), x, top, x + r / 2, top - r * 1.7f, x + r, top).line = rim;
                }
                v.Box("belt", 0x5d6658, B + RL * .08f, y - hu - 1.6f, step * 8.8f, 2);
            }
            v.Box("arr", 0x6f7b70, B + RL * .1f, drop + hd, RL * .8f, 2.4f); v.Round("arr", Node, B + RL * .5f, drop + hd + 4, ball).line = SketchView.Rgb(0x14361a);
            float gu = drop + hu + (d.feed == "belt" ? l * 2.4f : dh) + 2, dn = drop + hd + 5 + ball, left = -c * 3.6f - 2; v.frame = Rect.MinMaxRect(left, -gu, Mathf.Max(B + RL, B + RL * .12f + c * 15) + 2, dn);

            float W = (d.nx - 1) * d.gx * 100, narrow = Mathf.Min(h, d.gx * 46); w.Box("arr", 0x6f7b70, -W / 2 - h - 2, drop + hd, W + h * 2 + 4, 2.4f);
            for (int i = 0; i < d.nx; i++) for (int j = 0; j < d.ny; j++)
            {
                float x = -W / 2 + i * d.gx * 100, y = -drop + j * d.gy * 100; if (j == 0 && d.ny > 1) w.Box("arr", 0x6f7b70, x - 1, -drop, 2, drop * 2 + hd);
                if (d.feed == "drum") { if (d.cal < 10) w.Box("belt", 0x8a8f88, x - dw / 2, y - hu - dh, dw, dh); else { w.Round("belt", 0x8a8f88, x, y - hu - dh / 2, dw / 2, dh / 2); w.Round("belt", 0x5d6658, x, y - hu - dh / 2, dw * .14f); } }
                w.Box("cal", 0xa3a99d, x - narrow * .8f, y - hu, narrow * 1.6f, hu + hd); w.Round("cool", d.cool == "water" ? 0x6b8a94 : 0x8a8f88, x, y, Mathf.Min(J, Mathf.Max(narrow, br * 1.05f))); w.Round("bar", 0x55594f, x, y, br); w.Round("bar", 0x0d0f0c, x, y, c / 2);
            }
            w.Round("arr", Node, 0, drop + hd + 4, 2.1f).line = SketchView.Rgb(0x14361a); float across = W / 2 + Mathf.Max(h, d.feed == "drum" ? dw / 2 : 0) + 3; w.frame = Rect.MinMaxRect(-across, -drop - hu - (d.feed == "drum" ? dh : 0) - 1, across, drop + hd + 8);

            float on = B + RL * .12f + c * 5; s.labels.Add(new SketchLabel("real", "Guns", B + RL * .5f, -drop - hu)); s.labels.Add(new SketchLabel("cal", "Caliber", B + RL * .8f, -drop - hu)); s.labels.Add(new SketchLabel("bar", "Barrel", B * .05f, -drop - br)); s.labels.Add(new SketchLabel("cool", "Cooling", B * .45f, -drop - J));
            s.labels.Add(new SketchLabel("belt", d.feed == "drum" ? "Drum" : "Belt", on, -drop - hu - (d.feed == "drum" ? dh : c * 6))); foreach (string t in new[] { "arr", "mnt" }) s.labels.Add(new SketchLabel(t, "Attachment point", B + RL * .5f, drop + hd + 4));
            return s;
        }
    }
}
