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
            new GunPreset("BK 7,5", 3, "Germany", "cal:75 bar:41 muz:brake cool:bare belt:AP feed:auto"), new GunPreset("Ansaldo 102 mm", 3, "Italy", "cal:102 bar:35 muz:plain cool:bare belt:HE"),
            // turrets: ring sizes and spacing are near the real ones, no copies of them
            new GunPreset("Scarff ring, two Lewis", 0, "Britain", "cal:7.7 bar:79 muz:plain cool:bare belt:Ball,Ball,INC feed:drum drum:95 nx:2 gx:.2 mount:ring ring:.95 drive:hand"), new GunPreset("Nose ball mount, .50", 2, "USA", Fast + "mount:sock tilt:40"),
            new GunPreset("Boulton Paul, four .303", 2, "Britain", "cal:7.7 bar:79 muz:cone cool:jacket belt:AP,INC nx:2 ny:2 gx:.6 gy:.14 mount:dome ring:1.1"), new GunPreset("Martin dome, two .50", 2, "USA", Fast + "nx:2 gx:.6 mount:dome ring:1.12"),
            new GunPreset("Sperry ball, two .50", 2, "USA", Fast + "nx:2 gx:.6 mount:ball ring:1.12"), new GunPreset("HDL 151, one 20 mm", 2, "Germany", "cal:20 bar:80 muz:plain cool:bare belt:HE,API mount:dome ring:1 drive:hyd"),
            new GunPreset("Remote dome, two .50", 3, "USA", Fast + "nx:2 gx:.25 mount:dome crew:out ring:.9"),
            // ships' guns: docs/research/ship-gun-figures.md
            new GunPreset("5 inch Mk 30, one 127 mm", 3, "USA", "cal:127 bar:38 mount:ship house:box drive:hyd tilt:85 belt:HE"), new GunPreset("5 inch Mk 38, two 127 mm", 3, "USA", "cal:127 bar:38 nx:2 mount:ship house:box drive:hyd tilt:85 belt:HE"),
            new GunPreset("Type C, two 127 mm", 2, "Japan", "cal:127 bar:50 nx:2 mount:ship house:slope drive:hand tilt:55 belt:HE"), new GunPreset("CP Mk XIX, two 120 mm", 2, "Britain", "cal:120 bar:45 nx:2 mount:ship house:shield drive:elec tilt:40 belt:HE"),
            new GunPreset("Mk XIX, two 102 mm", 2, "Britain", "cal:102 bar:45 nx:2 mount:ship house:shield drive:elec tilt:80 belt:HE"), new GunPreset("15 cm Tbts C/36", 3, "Germany", "cal:150 bar:48 mount:ship house:shield drive:elec tilt:30 belt:HE") };
    }

    public class GunFamily : DesignFamily
    {
        public static readonly GunFamily One = new GunFamily();
        /// <summary>The player's own presets, name and design; set by the plugin.</summary>
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();

        public override string Header { get { return "GUN DESIGNER"; } }
        public override string FirstTab { get { return "cal"; } }
        public static string PartName(int era) { return "kerbachDesign_gun_" + new[] { "ww1", "interwar", "ww2early", "ww2late", "postwar" }[era]; }

        /// <summary>Which of an era's five parts a design needs: 0 fixed guns, 1 a mount without a gunner in it, 2 a turret with one, 3 fixed guns with a loader, 4 a turret with gunner and loader, 5 a ship's mount. A part has its crew from its .cfg, so these are parts of their own.</summary>
        public static int Kind(GunDesign d) { return d.Ship ? 5 : !d.Turns ? d.Loader ? 3 : 0 : d.Loader ? 4 : d.Crewed ? 2 : 1; }
        public static string PartName(int era, int kind) { string e = PartName(era).Substring(18); return kind == 5 ? "kerbachShipGun_" + e : kind == 0 ? PartName(era) : kind == 3 ? PartName(era) + "_loader" : "kerbachDesign_" + e + (kind == 1 ? "_remote_turret" : kind == 2 ? "_turret" : "_loader_turret"); }
        public static string PartName(GunDesign d) { return PartName(d.era, Kind(d)); }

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
                case "ring": return N(d.ring * 100);
                case "gx": case "gy": case "drum": return key == "gx" ? N(d.gx * 100) : key == "gy" ? N(d.gy * 100) : d.drum.ToString();
                case "add": case "cut": return "";
                case "side": return d.Sits;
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
                case "gx": case "gy": case "ring": return GunDesign.Parse(design + " " + key + ":" + N(float.Parse(value, CultureInfo.InvariantCulture) / 100)).ToString();
                default: return GunDesign.Parse(design + " " + key + ":" + value).ToString();           // the last word wins
            }
            d.Tidy(); return d.ToString();
        }

        const string Research = "kerbachOption_gun";
        static readonly Dictionary<string, string> Locks = new Dictionary<string, string> { { "cone", "FlashCone" }, { "brake", "Brake" }, { "heavy", "HeavyBarrel" }, { "AP", "RoundsAP" }, { "API", "RoundsAPI" }, { "MINE", "RoundsMine" },
            { "dome", "Dome" }, { "ball", "Ball" }, { "elec", "Electric" }, { "hyd", "Hydraulic" }, { "out", "Remote" }, { "auto", "Autoloader" }, { "ship", "ShipMount" }, { "large", "ShipLarge" } };
        static string Lock(string value) { string name; return Locks.TryGetValue(value, out name) ? Research + name : null; }
        static Row Pick(string key, string title, params Option[] options) { return new Row { key = key, title = title, options = options.ToList() }; }
        static Row Slide(string key, string title, float least, float most, float step, string text) { return new Row { key = key, title = title, least = least, most = most, step = step, text = text }; }
        static Row Say(string title, string text) { return new Row { title = title, text = text }; }

        /// <summary>The parts that unlock what this design uses, for strategy mods.</summary>
        public List<string> Used(string design)
        {
            GunDesign d = GunDesign.Parse(design); return new[] { d.muz, d.cool, d.mount, d.feed }.Concat(d.Closed ? new[] { d.drive, d.inside ? "in" : "out" } : d.Ship ? new[] { d.drive, d.cal > GunDesign.LargestLight ? "large" : "" } : new string[0]).Concat(d.Order).Select(Lock).Where(l => l != null).Distinct().ToList();
        }

        /// <summary>Rounds that aren't researched become plain ones, because a preset may bring them. said: what was changed, or null.</summary>
        public string Allowed(string design, Func<string, string> locked, out string said)
        {
            GunDesign d = GunDesign.Parse(design); string[] order = d.Order, may = order.Select(r => Lock(r) != null && locked(Lock(r)) != null ? r == "MINE" ? "HE" : "Ball" : r).ToArray();
            string[] gone = order.Where((r, i) => may[i] != r).Distinct().Select(r => GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)]).ToArray();
            said = gone.Length == 0 ? null : string.Join(", ", gone) + " rounds not researched yet, replaced"; d.belt = string.Join(",", may);
            // a turret takes the best motor there is, or the gunner's own arms
            if ((d.Closed || d.Ship) && Lock(d.drive) != null && locked(Lock(d.drive)) != null) { string[] motors = { "elec", "hyd", "hand" }; string other = motors.First(m => Lock(m) == null || locked(Lock(m)) == null); if (other != "hand" || d.inside || d.Ship) d.drive = other; }
            // no autoloader yet: a loader, and where nobody can be, a gunner has to come first
            if (d.feed == "auto" && locked(Lock("auto")) != null)
            {
                bool alone = d.Closed && !d.inside; d.inside |= d.Closed; d.feed = "hand"; d.Tidy(); said = (said == null ? "" : said + ". ") + "Autoloader not researched yet, a kerbal loads" + (alone ? " and a gunner sits inside" : "");
                if (d.Turns && d.Stuck(d.mount) != null) { d.mount = "fixed"; d.feed = "hand"; said = "Autoloader not researched yet, and there is no room for a loader: fixed guns"; }
            }
            // remote control must be researched, whatever a preset says (User, 2026-12-31)
            if (d.Closed && !d.inside && locked(Lock("out")) != null) { d.inside = true; said = (said == null ? "" : said + ". ") + "Remote control not researched yet, a gunner sits inside"; if (d.Stuck(d.mount) != null) { d.mount = "fixed"; said = "Remote control not researched yet, and there is no room for a gunner: fixed guns"; } }
            if (d.Ship && locked(Lock("ship")) != null) { d.mount = "fixed"; d.inside = true; said = (said == null ? "" : said + ". ") + "Ship mounts not researched yet: fixed guns"; }
            if (d.Ship && d.cal > GunDesign.LargestLight && locked(Lock("large")) != null) { d.cal = GunDesign.LargestLight; d.bar = Mathf.Max(d.bar, 45); said = (said == null ? "" : said + ". ") + "Ship guns above " + N(GunDesign.LargestLight) + " mm not researched yet: " + N(GunDesign.LargestLight) + " mm"; }
            d.Tidy(); return d.ToString();
        }

        /// <summary>Why a change can't be made, or null: a turret takes no guns that don't fit it. A design that is already so may be changed.</summary>
        public string Refuse(string now, string design)
        {
            GunDesign d = GunDesign.Parse(design), old = GunDesign.Parse(now); string why = d.Turns ? d.Why(d.mount) : null; return why == null || old.mount == d.mount && old.Why(old.mount) != null ? null : "They don't fit this mount any more. " + why;
        }

        public override List<DesignTab> Tabs(string design)
        {
            GunDesign d = GunDesign.Parse(design); GunFigures f = d.Figures(); var tabs = new List<DesignTab>(); float[] worse = d.Strain;
            Func<string, string, DesignTab> tab = (id, title) => { var t = new DesignTab { id = id, title = title }; tabs.Add(t); return t; };
            Func<Action<GunDesign>, GunDesign> with = change => { GunDesign o = GunDesign.Parse(design); change(o); o.Tidy(); return o; };

            DesignTab one = tab("real", "Real guns");
            one.rows.Add(new Row { key = "preset", search = true, options = GunPreset.All.Select(p => new Option(p.design, p.name, GunDesign.CaliberName(GunDesign.Parse(p.design).cal), PartName(GunDesign.Parse(p.design))) { era = p.era, country = p.country })
                .Concat(Own().Select(p => { GunDesign o = GunDesign.Parse(p.Value); return new Option(o.ToString(), p.Key, GunDesign.CaliberName(o.cal), PartName(o)) { era = o.era, country = "Yours" }; })).ToList() });

            if (d.Ship) { ShipTabs(d, f, tab, with); return tabs; }
            one = tab("cal", "Caliber");
            one.rows.Add(Pick("era", "Technology", GunDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(i, Kind(d)))).ToArray()));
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
            titles = d.Big ? new[] { "Bare barrel", "Barrel sleeve", "Cooling ribs", "Heavy barrel", "Water jacket" } : new[] { "Bare barrel", "Perforated jacket", "Fins and air shroud", "Heavy barrel", "Water jacket" };
            one.rows.Add(Pick("cool", "Cooling", GunDesign.Coolings.Select((c, i) => { GunFigures o = with(x => x.cool = c).Figures(); return new Option(c, titles[i], N(o.hot, "0") + " s / " + N(o.ready, "0") + " s, " + Kg(o.kg), Lock(c)); }).ToArray()));
            one.rows.Add(Say("", "On the buttons: fires until it overheats / cools down again, weight of the part"));
            one.rows.Add(Say("Long fight", (f.hot == 0 ? "Each shot overheats it. It" : "This one") + " can fire <b>" + N(100 * f.share, "0") + "%</b> of the time"));

            one = tab("belt", "Belt"); string[] order = d.Order;
            one.rows.Add(new Row { key = "cut", title = "Order", tight = true, options = order.Select((r, i) => new Option(i, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)])).ToList() });
            one.rows.Add(new Row { key = "add", title = "Add a round", tall = true, options = GunDesign.Rounds.Where(d.Loads).Select(r => { GunRound g = d.Round(r); return new Option(r, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)], N(g.damage, g.damage < 20 ? "0.0" : "0") + " / " + N(g.steel, "0"), Lock(r), order.Length > 9 ? "the belt holds 10 rounds" : null); }).ToList() });
            one.rows.Add(Say("", "Damage a hit / mm of steel. Click a round in the order to take it out"));
            // above 57 mm a second kerbal loads, unless an autoloader does (User, 2026-12-31)
            if (d.OneByOne) { bool alone = d.Turns && !(d.Closed && d.inside); Func<string, string> speed = q => N(with(x => x.feed = q).Figures().rate, "0") + " shots a minute"; one.rows.Add(Pick("feed", "Loading", new Option("hand", "A kerbal loads", alone ? "nobody is inside" : speed("hand"), null, alone ? "nobody is inside" : null), new Option("auto", "Autoloader", speed("auto"), Lock("auto")))); }
            else one.rows.Add(Pick("feed", "Feed", new Option("belt", "Belt from an ammo box"), new Option("drum", "Drum, no box needed")));
            if (d.feed == "drum") one.rows.Add(Slide("drum", "Drum size", 10, d.DrumMost, 1, "<b>" + d.drum + " rounds</b>, " + Cm(d.DrumWide) + " wide, " + N(d.drum / (f.rate / d.Guns) * 60, "0.0") + " s"));
            one.rows.Add(Pick("trace", "Tracers", new Option(0, "None"), new Option(3, "Every 3rd"), new Option(4, "Every 4th"), new Option(5, "Every 5th")));

            one = tab("arr", "Array");
            Func<float, float> most = gap => Mathf.Max(60, Mathf.Round(gap * 100) + 30);
            one.rows.Add(Slide("nx", "Side by side", 1, 6, 1, "<b>" + d.nx + "</b>")); one.rows.Add(Slide("gx", "Spacing", Mathf.Round(d.Gap * 100), most(d.Gap), 1, "<b>" + Cm(d.gx) + "</b>"));
            one.rows.Add(Slide("ny", "Stacked", 1, 4, 1, "<b>" + d.ny + "</b>" + (d.Guns > 1 ? ", " + d.Guns + " guns in all" : ""))); one.rows.Add(Slide("gy", "Spacing", Mathf.Round(d.Rise * 100), most(d.Rise), 1, "<b>" + Cm(d.gy) + "</b>"));

            one = tab("mnt", "Mount");
            one.rows.Add(MountRow(d));
            if (!d.Turns) { one.rows.Add(Say("Aim", "The guns point straight ahead, the pilot aims the aircraft")); one.rows.Add(Say("Strength", "<b>" + N(f.hits, "#,0") + "</b> hit points"));
                if (f.frame >= 1) one.rows.Add(Say("Airframe", "<b>" + Kg(f.frame) + "</b> of the weight is mount and stronger airframe" + (d.muz == "brake" ? "" : ", a muzzle brake cuts it"))); return tabs; }
            float least = Mathf.Round(d.Need(d.mount) * 100), largest = GunDesign.LargestRing * 100; string size = d.mount == "ball" ? "Ball size" : "Ring size";
            if (!d.Ringed) one.rows.Add(Say("Ball size", "<b>" + Cm(d.Need("sock")) + "</b>, just around the guns"));
            else if (least >= largest) one.rows.Add(Say(size, "<b>" + Cm(d.ring) + "</b>, the largest there is, and these guns need all of it"));
            else one.rows.Add(Slide("ring", size, least, largest, 1, "<b>" + Cm(d.ring) + "</b>, " + (d.ring * 100 - least < .5f ? "the smallest for these guns" : Cm(d.ring - d.Need(d.mount)) + " to spare")));
            one.rows.Add(Slide("tilt", d.mount == "sock" ? "Swing" : "Highest aim", 10, d.Steepest, 1, "<b>" + N(d.tilt) + "\u00b0</b>" + (d.mount == "sock" ? " to every side" : d.Closed && d.Steepest < (d.mount == "ball" ? 90 : 85) ? ", a larger one aims higher" : "")));
            if (d.Closed)
            {
                Func<Action<GunDesign>, string> turning = c => N(with(c).Figures().turn, "0") + "\u00b0 a second"; string[] motors = { "By hand", "Electric", "Hydraulic" };
                one.rows.Add(Pick("drive", "Drive", GunDesign.Drives.Select((m, i) => new Option(m, motors[i], !d.inside && m == "hand" ? "needs a gunner" : turning(x => x.drive = m), Lock(m), !d.inside && m == "hand" ? "needs a gunner inside" : null)).ToArray()));
                one.rows.Add(Pick("crew", "Gunner", new Option("in", "Inside"), new Option("out", "Remote control", null, Lock("out"))));
                string odd = d.nx % 2 == 0 ? null : d.nx == 1 ? "a single gun sits on one side" : "an odd number sits on one side";
                if (d.inside) one.rows.Add(Pick("side", "Guns sit", new Option("both", "On both sides", odd == null ? "of the gunner" : "needs an even number", null, odd), new Option("left", "Left of the gunner"), new Option("right", "Right of the gunner")));
            }
            if (d.mount == "ring") one.rows.Add(Pick("crew", "Gunner", new Option("in", "In the ring"), new Option("out", "Nobody")));
            if (!d.Closed) one.rows.Add(Say("Turning", "<b>" + N(f.turn, "0") + "\u00b0</b> a second, swung by the gunner's arms"));
            one.rows.Add(Say("Strength", "<b>" + N(f.hits, "#,0") + "</b> hit points" + (d.Closed && d.drive == "hyd" ? ", 30% fewer for the oil pipes" : "") + (f.rounds > 0 ? ". Holds <b>" + N(f.rounds, "#,0") + "</b> rounds" : "")));
            return tabs;
        }

        // a mount that the guns don't fit stays a button: it says by how much (User, 2026-12-30)
        static Row MountRow(GunDesign d)
        {
            string[] titles = { "Fixed", "Gun ring", "Ball mount", "Dome turret", "Ball turret", "Ship mount" }, says = { "forward", "by hand", "by hand", null, null, "on a deck" };
            return Pick("mount", "Mount", GunDesign.Mounts.Select((m, i) => { string why = d.Why(m); return new Option(m, titles[i], why != null ? d.Stuck(m) : says[i] ?? "from " + Cm(d.Ship ? GunDesign.Parse(d + " mount:" + m).Need(m) : d.Need(m)), Lock(m)) { why = why }; }).ToArray());
        }

        // a ship's gun: fewer choices, and its own figures (ShipMount.cs)
        static void ShipTabs(GunDesign d, GunFigures f, Func<string, string, DesignTab> tab, Func<Action<GunDesign>, GunDesign> with)
        {
            DesignTab one = tab("cal", "Caliber"); Func<float, string> large = c => c > GunDesign.LargestLight ? Lock("large") : null;
            one.rows.Add(Pick("era", "Technology", GunDesign.Eras.Select((e, i) => new Option(i, e, null, PartName(i, 5))).ToArray()));
            one.rows.Add(Slide("cal", "Caliber", GunDesign.SmallestNaval, GunDesign.LargestNaval, 1, "<b>" + N(d.cal) + " mm</b>"));
            one.rows.Add(Pick("cal", "Presets", GunDesign.NavalCalibers.Select(c => new Option(N(c), N(c) + " mm", null, large(c))).ToArray()));
            one.rows.Add(Say("Shells", Kg(d.Round("HE").kg) + " each, a whole round " + Kg(d.RoundWeight) + ", from the ship or an ammo box"));
            one = tab("bar", "Barrel"); one.rows.Add(Slide("bar", "Length", 30, 65, 1, "<b>" + N(d.bar) + " calibers</b>, " + N(d.Barrel, "0.00") + " m, " + N(d.Speed, "0") + " m/s")); one.rows.Add(Say("Spread", "8 of 10 shots land within <b>" + N(f.spread / .3f * 5, "0") + " m</b> at 5 km"));
            one = tab("belt", "Shells"); string[] order = d.Order;
            one.rows.Add(new Row { key = "cut", title = "Order", tight = true, options = order.Select((r, i) => new Option(i, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)])).ToList() });
            one.rows.Add(new Row { key = "add", title = "Add a shell", tall = true, options = new[] { "HE", "AP" }.Select(r => { GunRound g = d.Round(r); return new Option(r, GunDesign.RoundWords[Array.IndexOf(GunDesign.Rounds, r)], N(g.damage, "0") + " / " + N(g.steel, "0"), Lock(r), order.Length > 9 ? "ten shells are enough" : null); }).ToList() }); one.rows.Add(Say("", "Damage a hit / mm of steel. Click a shell in the order to take it out"));
            one = tab("arr", "Array"); one.rows.Add(Pick("nx", "Barrels", new Option(1, "One"), new Option(2, "Two", "side by side"))); one.rows.Add(Say("Rate", "<b>" + N(f.rate, "0") + "</b> shots a minute" + (d.nx > 1 ? " in all" : "")));
            one = tab("mnt", "Mount"); one.rows.Add(MountRow(d)); string[] titles = { "American house", "Japanese house", "Rounded house", "Shield", "Small shield" };
            one.rows.Add(Pick("house", "Cover", GunDesign.Houses.Select((h, i) => new Option(h, titles[i], N(with(x => x.house = h).MountTonnes, "0.0") + " t")).ToArray()));
            one.rows.Add(Slide("tilt", "Highest aim", 20, 85, 1, "<b>" + N(d.tilt) + "\u00b0</b>" + (d.High ? ", made against aircraft too" : ", from " + N(GunDesign.Skyward) + "\u00b0 up it is made against aircraft: faster and heavier")));
            string[] motors = { "By hand", "Electric", "Hydraulic" }; one.rows.Add(Pick("drive", "Drive", GunDesign.Drives.Select((m, i) => new Option(m, motors[i], N(with(x => x.drive = m).Swing.x, "0") + "\u00b0 a second", Lock(m))).ToArray()));
            one.rows.Add(Say("Strength", "<b>" + N(f.hits, "#,0") + "</b> hit points"));
        }

        public override List<Dial> Figures(string design)
        {
            GunDesign d = GunDesign.Parse(design); GunFigures f = d.Figures(); var rounds = d.Order.Select(d.Round).ToList();
            if (d.Ship) return new List<Dial> { new Dial("Shell", rounds.Max(r => r.speed), " m/s"), new Dial("Turns", f.turn, "\u00b0/s"), new Dial("Rises", d.Swing.y, "\u00b0/s"), new Dial("Shots/min", Mathf.Round(f.rate)), new Dial("Damage/s", rounds.Average(r => r.damage) * f.rate / 60), new Dial("Pierces", rounds.Max(r => r.steel), " mm"), new Dial("Weight", f.kg, " kg"), new Dial("Cost", f.cost) };
            return new List<Dial> { new Dial("Overheats", f.hot, " s"), d.Turns ? new Dial("Turns", f.turn, "\u00b0/s") : new Dial("Cools in", f.ready, " s"), new Dial("Spread", f.spread, " m", 1), new Dial("Shots/min", Mathf.Round(f.rate / (f.rate < 100 ? 1 : 10)) * (f.rate < 100 ? 1 : 10)), new Dial("Damage/s", rounds.Average(r => r.damage) * f.rate / 60),
                new Dial("Pierces", rounds.Max(r => r.steel), " mm"), new Dial("Weight", f.kg, " kg"), new Dial("Cost", f.cost) };
        }

        public override string Note(string design) { GunDesign d = GunDesign.Parse(design); int n = d.Guns; if (d.Ship) return "Stands on a deck. The crew is the ship's"; if (d.Turns) return (n > 1 ? "One part instead of " + n + ". " : "") + (d.mount == "sock" ? "Aims straight out of the skin it sits on" : d.Loader ? "Seats a gunner and a loader" : d.Crewed ? "Seats one kerbal" : d.Closed ? "Nobody sits in it" : "Aimed by hand") + (d.Figures().frame >= 1 ? ". " + Kg(d.Figures().frame) + " of it braces the airframe" : ""); return (n > 1 ? "One part instead of " + n : "One gun") + (d.Loader ? ". Seats a loader, inside the aircraft" : ""); }
        public override string Warning(string design) { return null; }

        // ---- the drawing, in centimetres: the muzzle at 0, the guns point to the left, y down
        public override Sketch Draw(string design)
        {
            GunDesign d = GunDesign.Parse(design); if (d.Ship) return DrawShip(d); var s = new Sketch { most = 4 }; SketchView v = s.side, w = s.front; const int Node = 0x7ed957;
            TurretShape u = d.Turns ? new TurretShape(d) : null; float k = d.Scale * 100, c = d.cal / 10, hu = d.Body.top * k, hd = -d.Body.under * k, h = d.HalfWidth * 100, B = d.Front * 100, RL = (d.Body.rear - d.Body.front) * k * (u == null ? 1 : u.fit), br = Mathf.Max(c * .85f, 1), drop = (d.ny - 1) * d.gy * 50, dw = d.DrumWide * 100, dh = d.DrumHigh * 100;
            float J = br * new[] { 1, 1.9f, 2.3f, 1.55f, 2.9f }[Array.IndexOf(GunDesign.Coolings, d.cool)], ball = Mathf.Max(2.1f, (B + RL) / 75), l = c * 5.5f; string[] order = d.Order; Color32 rim = SketchView.Rgb(0x8d9a84);
            if (u != null) Behind(d, u, v, w);
            if (d.ny > 1) v.Box("arr", 0x6f7b70, B + RL * .35f, -drop, RL * .12f, drop * 2 + hd + 2);
            for (int j = 0; j < d.ny; j++)
            {
                float y = -drop + j * d.gy * 100, x1 = d.cool == "heavy" ? B * .04f : B * .12f;
                if (d.muz == "cone") v.Shape("bar", 0x55594f, 2, y - br, -c * 3.2f, y - br * 2.1f, -c * 3.2f, y + br * 2.1f, 2, y + br);
                if (d.muz == "brake") { v.Box("bar", 0x55594f, -c * 3.6f, y - br * 1.7f, c * 3.9f, br * 3.4f); foreach (float q in new[] { .7f, 2.1f }) v.Box("bar", 0x191b18, -c * 3.6f + c * q, y - br * 1.7f, c * .7f, br * 3.4f); }
                if (d.muz == "boost") { v.Box("bar", 0x55594f, -c * 2.6f, y - br * 2.3f, c * 4, br * 4.6f); v.Box("bar", 0x777d74, -c * 3.4f, y - br * 1.4f, c * .9f, br * 2.8f); }
                v.Box("bar", 0x777d74, 0, y - br, B, br * 2);
                if (d.Big) { Artillery(v, d, y, br, B, RL, hu, hd); }
                else if (d.cool == "jacket") { v.Box("cool", 0x8a8f88, x1, y - J, B - x1, J * 2); for (float x = x1 + J * 1.6f; x < B - J; x += J * 2.2f) v.Round("cool", 0x191b18, x, y, J * .55f, J * .42f); }
                if (d.cool == "heavy" && !d.Big) v.Box("cool", 0x8a8f88, x1, y - J, B - x1, J * 2);
                if (d.cool == "fins" && !d.Big) { v.Box("cool", 0x9aa197, x1, y - J, B - x1, J * 2); for (float x = x1 + 1.5f; x < B - 1; x += Mathf.Max(2, B / 34)) v.Box("cool", 0x4b504a, x, y - J * .86f, .7f, J * 1.72f); }
                if (d.cool == "water" && !d.Big) { v.Box("cool", 0x6b8a94, x1, y - J, B - x1, J * 2); v.Box("cool", 0x8fb0ba, x1, y - J * .45f, B - x1, J * .35f); v.Box("cool", 0x4c646c, x1 + 3, y - J - 1.6f, 3, 1.8f); }
                if (!d.Big) { v.Box("cal", 0xa3a99d, B, y - hu, RL, hu + hd); v.Box("cal", 0x7b8276, B + RL * .1f, y - hu, RL * .5f, (hu + hd) * .18f); }
                if (d.feed == "auto")
                {
                    float ah = d.Atop * 100, r = c * .72f; for (int i = 0; i < 2; i++) { float q = y - hu - ah * .1f - r * (2.04f + 2.02f * i); v.Box("belt", 0xc9a55a, B + RL * .25f, q, l, r * 2); v.Shape("belt", GunDesign.RoundColor(order[i % order.Length]), B + RL * .25f, q, B + RL * .25f - c * 1.5f, q + r, B + RL * .25f, q + r * 2).line = rim; }
                    v.Box("belt", 0x5d6658, B + RL * .22f, y - hu - ah * .1f, l * 1.08f, ah * .1f); foreach (float q in new[] { .08f, .86f }) v.Box("belt", 0x8a8f88, B + RL * .25f + l * q, y - hu - ah, l * .1f, ah); continue;
                }
                if (d.OneByOne) { v.Box("belt", 0xc9a55a, B + RL * .3f, y - hu - c * 1.5f, l, c * 1.3f); v.Shape("belt", GunDesign.RoundColor(order[0]), B + RL * .3f, y - hu - c * 1.5f, B + RL * .3f - c * 1.7f, y - hu - c * .85f, B + RL * .3f, y - hu - c * .2f).line = rim; continue; }      // one round lying ready
                if (j > 0 && d.gy * 100 <= hu + hd + (d.feed == "drum" ? dh : c * 9)) continue;       // no room to see the belt between the rows
                if (d.feed == "drum")
                {
                    float m = B + RL * .3f, wide = d.cal < 10 ? dw : l * 1.05f; v.Box("belt", 0x8a8f88, m - wide / 2, y - hu - dh, wide, dh); foreach (float q in new[] { .3f, .7f }) v.Box("belt", 0x5d6658, m - wide / 2, y - hu - dh * q - .5f, wide, 1); continue;
                }
                float step = c * 1.7f; for (int i = 0; i < 8; i++)
                {
                    float x = B + RL * .12f + i * step, top = y - hu - l - 1 - (d.Closed ? -.35f * l : Mathf.Sin(i / 7f * Mathf.PI) * l * .7f), r = c * 1.35f; if (d.mount == "dome") top = Mathf.Max(top, (u.H - u.roof * .9f) * 100 + r * 1.7f);
                    v.Box("belt", 0xc9a55a, x, top, r, l); v.Shape("belt", GunDesign.RoundColor(order[i % order.Length]), x, top, x + r / 2, top - r * 1.7f, x + r, top).line = rim;
                }
                v.Box("belt", 0x5d6658, B + RL * .08f, y - hu - 1.6f, step * 8.8f, 2);
            }
            v.Box("arr", 0x6f7b70, B + RL * .1f, drop + hd, RL * .8f, u == null ? 2.4f : 1.4f); if (u == null) v.Round("arr", Node, B + RL * .5f, drop + hd + 4, ball).line = SketchView.Rgb(0x14361a);
            float gu = drop + hu + (d.feed == "drum" ? dh : Mathf.Max(l * (d.OneByOne ? .5f : 2.4f), d.Atop * 100)) + 2, dn = drop + hd + 5 + ball, left = -c * 3.6f - 2; v.frame = Rect.MinMaxRect(left, -gu, Mathf.Max(B + RL, B + RL * .12f + c * 15) + 2, dn);

            float W = d.Place(d.nx - 1) * 200, narrow = Mathf.Min(h, d.gx * 46), aside = u == null ? 0 : u.left * 100; w.Box("arr", 0x6f7b70, aside - W / 2 - h - 2, drop + hd, W + h * 2 + 4, u == null ? 2.4f : 1.4f);
            for (int i = 0; i < d.nx; i++) for (int j = 0; j < d.ny; j++)
            {
                float x = aside + d.Place(i) * 100, y = -drop + j * d.gy * 100; if (j == 0 && d.ny > 1) w.Box("arr", 0x6f7b70, x - 1, -drop, 2, drop * 2 + hd);
                if (d.feed == "drum") { if (d.cal < 10) w.Box("belt", 0x8a8f88, x - dw / 2, y - hu - dh, dw, dh); else { w.Round("belt", 0x8a8f88, x, y - hu - dh / 2, dw / 2, dh / 2); w.Round("belt", 0x5d6658, x, y - hu - dh / 2, dw * .14f); } }
                w.Box("cal", 0xa3a99d, x - narrow * .8f, y - hu, narrow * 1.6f, hu + hd); w.Round("cool", d.cool == "water" ? 0x6b8a94 : 0x8a8f88, x, y, Mathf.Min(J, Mathf.Max(narrow, br * 1.05f))); w.Round("bar", 0x55594f, x, y, br); w.Round("bar", 0x0d0f0c, x, y, c / 2);
            }
            if (u == null) w.Round("arr", Node, 0, drop + hd + 4, 2.1f).line = SketchView.Rgb(0x14361a); float across = W / 2 + Mathf.Max(h, d.feed == "drum" ? dw / 2 : 0) + 3; w.frame = Rect.MinMaxRect(-across, -drop - hu - (d.feed == "drum" ? dh : 0) - 1, across, drop + hd + 8);

            float on = B + RL * .12f + c * 5; s.labels.Add(new SketchLabel("real", "Guns", B + RL * .5f, -drop - hu)); s.labels.Add(new SketchLabel("cal", "Caliber", B + RL * .8f, -drop - hu)); s.labels.Add(new SketchLabel("bar", "Barrel", B * .05f, -drop - br)); s.labels.Add(new SketchLabel("cool", "Cooling", B * .45f, -drop - J));
            s.labels.Add(new SketchLabel("belt", d.feed == "drum" ? "Drum" : d.feed == "auto" ? "Autoloader" : d.OneByOne ? "Round" : "Belt", on, -drop - hu - (d.feed == "drum" ? dh : c * 6))); if (u != null) { s.labels.Add(new SketchLabel("arr", "Guns", B + RL * .5f, -drop - hu)); InFront(d, u, s); return s; }
            foreach (string t in new[] { "arr", "mnt" }) s.labels.Add(new SketchLabel(t, "Attachment point", B + RL * .5f, drop + hd + 4));
            return s;
        }

        static Sketch DrawShip(GunDesign d)
        {
            var s = new Sketch { most = 4 }; SketchView v = s.side, w = s.front; ShipMountModel m = ShipMountBuilder.Build(d); float from, q = d.Size * 100, end = m.muzzles[0].z * 100, lift = m.pivot.y * 100, c = d.cal / 10; Vector3[] o = ShipMountBuilder.Outline(d, out from); from *= q; const int House = 0x8a949b, Steel = 0x6f777c, Dark = 0x2a2e30;
            // x: from the muzzle backwards; y: from the deck down
            Func<float, float> x = z => end - z; float wide = (d.nx > 1 ? 4.1f : 3.1f) * q; float knee = Mathf.Lerp(from, end, .42f);
            if (o == null) { v.Shape("mnt", Steel, x(.45f * q), -1.2f * q, x(-.45f * q), -1.2f * q, x(-.58f * q), -.28f * q, x(.58f * q), -.28f * q); v.Box("belt", Dark, x(-1.1f * q), -lift - .25f * q, .35f * q, .56f * q); v.Box("cal", Steel, x(.9f * q), -lift - .2f * q, 1.8f * q, .46f * q); }
            v.Box("bar", 0x777d74, x(knee), -lift - c * 1.05f, knee - (o == null ? -.9f * q : from - .25f * q), c * 2.1f); v.Box("bar", 0x777d74, 0, -lift - c * .8f, end - knee, c * 1.6f); v.Box("cal", Dark, x(from + .28f * q), -lift - c * 1.4f, .5f * q, c * 2.8f);
            if (o != null) { var p = new List<float>(); foreach (Vector3 k in o) { p.Add(x(k.x * q)); p.Add(-k.y * q); } v.Shape("mnt", House, p.ToArray()); }
            else { float deep = d.house == "bare" ? -.1f : -.95f, tall = d.house == "bare" ? 2f : 2.45f; v.Shape("mnt", House, x(1.35f * q), -.45f * q, x(.95f * q), -tall * q, x((d.house == "bare" ? .3f : deep) * q), -tall * .94f * q, x((d.house == "bare" ? .5f : deep * .55f) * q), -.5f * q); }
            v.Box("mnt", Steel, x(wide / 2), -.28f * q, wide, .28f * q); float back = 3 * q; v.frame = Rect.MinMaxRect(-4, -3.2f * q, end + back, 8); v.Box("real", 0x4a5358, 0, 0, end + back - 4, 5);
            float half = d.nx > 1 ? 2.25f * q : 1.55f * q, high = (o != null ? 2.8f : d.house == "bare" ? 2 : 2.45f) * q; if (o == null) half *= .8f; w.Box("mnt", House, -half, -high, half * 2, high - .28f * q); w.Box("mnt", Steel, -wide / 2, -.28f * q, wide, .28f * q); foreach (Vector3 k in m.muzzles) { float a = k.x * 100; w.Box("arr", Dark, a - c * 1.9f, -Mathf.Min(high, lift + .9f * q), c * 3.8f, Mathf.Min(high, lift + .9f * q) - lift + c * 2); w.Round("bar", 0x777d74, a, -lift, c * 1.1f); w.Round("bar", 0x0d0f0c, a, -lift, c / 2); } float across = Mathf.Max(half, wide / 2) + 5; w.frame = Rect.MinMaxRect(-across, -high - 5, across, 8);
            s.labels.Add(new SketchLabel("cal", "Caliber", x(from), -lift - c)); s.labels.Add(new SketchLabel("bar", "Barrel", end * .3f, -lift - c)); s.labels.Add(new SketchLabel("mnt", "Mount", x(-.3f * q), -2.3f * q)); s.labels.Add(new SketchLabel("arr", "Barrels", x(from) * .8f, -lift + c)); return s;
        }

        // from the side, as GunBuilder.Cannon and Breech build it
        static void Artillery(SketchView v, GunDesign d, float y, float br, float B, float RL, float hu, float hd)
        {
            Action<string, int, float, float, float> tube = (key, color, x0, x1, r) => v.Box(key, color, x0, y - r, x1 - x0, r * 2);
            tube("bar", 0x777d74, B * .5f, B + RL * .55f, br * 1.35f); tube("bar", 0x6b7168, B * .8f, B + RL * .55f, br * 1.55f);
            if (d.cool == "heavy") { tube("cool", 0x8a8f88, B * .12f, B * .55f, br * 1.65f); tube("cool", 0x7e837c, B * .55f, B, br * 1.95f); }
            if (d.cool == "jacket") { tube("cool", 0x9aa197, B * .52f, B, br * 1.75f); foreach (float q in new[] { .55f, .74f, .93f }) tube("cool", 0x55594f, B * q, B * q + br, br * 1.9f); }
            if (d.cool == "fins") for (int i = 0; i < 9; i++) tube("cool", 0x9aa197, B * (.58f + .042f * i), B * (.58f + .042f * i) + B * .02f, br * 2.05f);
            if (d.cool == "water") { tube("cool", 0x6b8a94, B * .42f, B, br * 2.4f); v.Box("cool", 0x8fb0ba, B * .42f, y - br, B * .58f, br * .8f); }
            float low = br * (d.cool == "water" ? 2.5f : 2) + br * .6f; v.Box("cal", 0x8a8f88, B * .72f, y + low - br * .55f, B * .28f, br * 1.1f); v.Box("cal", 0xc9cec4, B * .64f, y + low - br * .2f, B * .08f, br * .4f); v.Box("cal", 0x55594f, B * .63f, y, br * .9f, low + br * .4f);
            v.Box("cal", 0xa3a99d, B, y + br * .4f, RL * .58f, hd - br * .4f); v.Box("cal", 0x6f7b70, B + RL * .55f, y - hu, RL * .25f, hu + hd); v.Box("cal", 0xc9cec4, B + RL * .61f, y - br * 1.1f, RL * .12f, br * 2.2f); v.Box("cal", 0x8a8f88, B + RL * .8f, y, RL * .2f, hd * .5f);
        }

        const int Skin = 0xc9cec4, Pane = 0x3d545e, Iron = 0x8a8f88;
        static float[] Arch(float x, float y, float wide, float high, float from = -1, float to = 1)
        {
            var p = new List<float>(); for (int i = 0; i <= 28; i++) { float a = Mathf.Lerp(from, to, i / 28f), r = Mathf.Sin(a * Mathf.PI / 2); p.Add(x + r * wide); p.Add(y - high * TurretShape.Bow(Mathf.Abs(r))); } return p.ToArray();
        }

        // what stands behind the guns: the turret's far side, and the gunner
        static void Behind(GunDesign d, TurretShape u, SketchView v, SketchView w)
        {
            float R = u.R * 100, P = u.P * 100, H = u.H * 100, top = u.roof * 100;
            if (d.mount == "dome") foreach (var o in new[] { new { q = v, x = P }, new { q = w, x = 0f } }) o.q.Shape("mnt", u.glazed ? Pane : 0x4a5148, Arch(o.x, H, R, top));
            if (d.mount == "ball") { v.Round("mnt", u.glazed ? Pane : 0x4a5148, P, 0, R); w.Shape("mnt", Skin, Cut(R, u.half * 100)); }
            if (d.mount == "sock") { v.Round("mnt", Iron, P, 0, R); w.Round("mnt", Skin, 0, 0, R * 1.12f); w.Round("mnt", Iron, 0, 0, R * .88f); }
            if (d.mount == "ring" && d.inside) { float at = P + (u.ahead - u.eyes.z) * 100; Kerbal(v, at, -(u.eyes.y * 100 - H), 15, true); Kerbal(w, 0, -(u.eyes.y * 100 - H), 15, false); return; }
            if (!d.Closed || !d.inside) return;
            float side = -u.seat * 100, up = u.eyes.y * 100 - H;
            if (d.mount == "dome") up = u.Under(u.seat, 0) * 100 - H;
            if (d.mount == "ball") w.Round("mnt", Pane, side, -u.look * 100, u.port * 100);
            if (d.mount == "dome" && d.Loader) { float hers = u.Under(u.mate.x, u.mate.z) * 100 - H; v.Round("mnt", 0x55803a, P + 9 - u.mate.z * 100, -hers, 15, 20); w.Round("mnt", 0x55803a, -u.mate.x * 100, -hers, 15, 20); }
            if (d.mount == "ball" && d.Loader) { Kerbal(v, P + 5 - u.mate.z * 100, -up, 13, true); if (!d.Astride) Kerbal(w, -u.mate.x * 100, -up, 13, false); }
            if (d.mount == "dome") { v.Round("mnt", 0x6f9a4a, P + 9, -up, 15, 20); w.Round("mnt", 0x6f9a4a, side, -up, 15, 20); return; }        // the rest of him is in the aircraft
            float wide = Mathf.Min(13, .3f * R); Kerbal(v, P + 5, -up, 15, true); Kerbal(w, side, -up, wide, false);
        }
        // seated: head round his eyes, body, legs
        static void Kerbal(SketchView v, float x, float eyes, float wide, bool aside)
        {
            const int Suit = 0x8a7350; v.Round("mnt", Suit, x + (aside ? 3 : 0), eyes + 34, wide * .85f, 15); if (aside) v.Shape("mnt", Suit, x + 6, eyes + 42, x - 20, eyes + 42, x - 20, eyes + 56, x - 28, eyes + 56, x - 28, eyes + 50, x - 27, eyes + 34, x + 6, eyes + 34);
            v.Round("mnt", 0x6f9a4a, x + (aside ? 4 : 0), eyes + 1, wide, 21);
        }
        static float[] Cut(float R, float half) { var p = new List<float>(); for (int i = 0; i < 48; i++) { float a = i * Mathf.PI / 24; p.Add(Mathf.Clamp(R * Mathf.Cos(a), -half, half)); p.Add(R * Mathf.Sin(a)); } return p.ToArray(); }

        // what stands before them: ring, frames, or a closed shell; then the frames of the views
        static void InFront(GunDesign d, TurretShape u, Sketch s)
        {
            const int Node = 0x7ed957; SketchView v = s.side, w = s.front; float R = u.R * 100, P = u.P * 100, H = u.H * 100, top = u.roof * 100, low = H + 9, wide = R + 3, middle = d.mount == "ring" ? P + u.ahead * 100 : P, node = Mathf.Max(2.1f, (P + R) / 75); Color32 dark = SketchView.Rgb(0x14361a);
            if (d.mount == "sock")
            {
                float foot = P + H; v.Shape("mnt", Skin, foot, -1.12f * R - 1, P - .34f * R, -1.02f * R - 1, P - .52f * R, -.88f * R, P - .52f * R, .88f * R, P - .34f * R, 1.02f * R + 1, foot, 1.12f * R + 1); v.Box("mnt", 0x6f7b70, foot, -1.5f * R, 1.5f, 3 * R); v.Round("mnt", Node, foot + 2, 0, node).line = dark;
                Rect a = v.frame; v.frame = Rect.MinMaxRect(Mathf.Min(a.xMin, P - R), Mathf.Min(a.yMin, -1.5f * R - 1), Mathf.Max(a.xMax, Mathf.Max(P + R, foot + 3 + node)), Mathf.Max(a.yMax, 1.5f * R + 1)); a = w.frame; float o = 1.12f * R + 2; w.frame = Rect.MinMaxRect(Mathf.Min(a.xMin, -o), Mathf.Min(a.yMin, -o), Mathf.Max(a.xMax, o), Mathf.Max(a.yMax, o));
                s.labels.Add(new SketchLabel("mnt", "Ball mount", P, -R)); return;
            }
            if (d.mount == "ring")
            {
                v.Shape("mnt", Iron, P - 2, 0, P + 2, 0, P + 5, H, P - 5, H); v.Round("mnt", Skin, P, 0, 2.6f); foreach (int q in new[] { -1, 1 }) w.Box("mnt", Iron, q * (d.Wide * 50 + 2) - 1, 0, 2, H); wide = R; low = H + 6; if (d.inside) foreach (var o in new[] { new { q = v, x = P + u.ahead * 100 }, new { q = w, x = 0f } }) o.q.Box("mnt", Skin, o.x - R, H - u.wall * 100, R * 2, u.wall * 100);
            }
            if (d.mount == "dome" && !u.glazed) { float slot = Mathf.Asin(.62f) / Mathf.PI * 2; v.Shape("mnt", Skin, Arch(P, H, R, top, -slot, 1).Concat(new[] { P + R, H, P - .62f * R, H }).ToArray()); }
            if (u.glazed && d.mount == "dome")
                foreach (var o in new[] { new { q = v, x = P }, new { q = w, x = 0f } })
                {
                    float sill = Mathf.Max(.36f, .1f) * top; o.q.Box("mnt", Skin, o.x - R, H - sill, R * 2, sill);
                    int count = R < 36 ? 6 : R < 62 ? 8 : R < 85 ? 10 : 12; for (int i = 0; i < count; i++) { float a = Mathf.Cos((i + .5f) * 2 * Mathf.PI / count); if (i >= count / 2) break; var line = new List<float>(); for (int j = 0; j <= 10; j++) { float r = Mathf.Lerp(.46f, .985f, j / 10f), y = TurretShape.Bow(r) * top; if (y < sill) break; line.Add(o.x + a * r * R); line.Add(H - y); } if (line.Count > 3) { o.q.Line("mnt", Skin, line.ToArray()); o.q.pieces[o.q.pieces.Count - 1].width = 3; } }
                    float ring = TurretShape.Bow(.46f) * top; o.q.Box("mnt", Skin, o.x - .46f * R, H - ring - .6f, .92f * R, 1.6f);
                }
            if (d.mount == "ball")
            {
                float ears = .45f * R; v.Shape("mnt", Skin, Round(P, 0, R, 62, 325).Concat(new[] { P + .1f * R, 0 }).ToArray()); foreach (int[] q in new[] { new[] { 68, 98 }, new[] { 106, 132 } }) if (u.glazed) v.Shape("mnt", Pane, Round(P, 0, R * .96f, q[0], q[1]).Concat(Round(P, 0, R * .66f, q[1], q[0])).ToArray());
                v.Shape("mnt", 0xb4baae, Round(P, 0, ears * .7f, 0, 180).Concat(new[] { P - ears, H, P + ears, H }).ToArray()); wide = u.H > .3f ? Mathf.Max(Mathf.Sqrt(Mathf.Max(1, R * R - H * H)) + 5, u.half * 100 + R * .18f) : R + 5.5f;
            }
            foreach (var o in new[] { new { q = v, x = middle }, new { q = w, x = 0f } }) { o.q.Box("mnt", 0xaab0a4, o.x - wide, H - 2, wide * 2, 4); if (d.Closed) o.q.Shape("mnt", 0x6f7b70, o.x - R, H + 2, o.x + R, H + 2, o.x + .72f * R, low, o.x - .72f * R, low); o.q.Round("mnt", Node, o.x, low + 1, o.q == v ? node : 2.1f).line = dark; }
            float high = d.mount == "dome" ? top - H : d.mount == "ball" ? R : d.inside ? u.eyes.y * 100 - H + 22 : 0, floor = Mathf.Max(low + node + 2, d.mount == "ball" ? R + 1 : 0); wide = Mathf.Max(wide, R + 1); Rect f = v.frame; v.frame = Rect.MinMaxRect(Mathf.Min(f.xMin, middle - wide - 1), Mathf.Min(f.yMin, -high - 1), Mathf.Max(f.xMax, middle + wide + 1), Mathf.Max(f.yMax, floor)); f = w.frame;
            float to = Mathf.Max(wide, Mathf.Abs(u.left) * 100 + d.Reach * 100, d.Loader ? 16 - u.mate.x * 100 : 0) + 1; w.frame = Rect.MinMaxRect(Mathf.Min(f.xMin, -to), Mathf.Min(f.yMin, -high - 1), Mathf.Max(f.xMax, to), Mathf.Max(f.yMax, floor));
            s.labels.Add(new SketchLabel("mnt", d.mount == "dome" ? "Dome" : d.mount == "ball" ? "Ball" : "Ring", middle + R * .3f, d.mount == "ring" ? H - 2 : -high * .9f));
        }
        /// <summary>Along a circle; angles in degrees, 0 = to the right, 90 = up.</summary>
        static float[] Round(float x, float y, float r, float from, float to) { var p = new List<float>(); for (int i = 0; i <= 24; i++) { float a = Mathf.Lerp(from, to, i / 24f) * Mathf.Deg2Rad; p.Add(x + r * Mathf.Cos(a)); p.Add(y - r * Mathf.Sin(a)); } return p.ToArray(); }
    }
}
