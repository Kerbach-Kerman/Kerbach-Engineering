// A submarine as a set of choices, with the rules that turn them into figures. Metres, tonnes, knots, horsepower at the shafts, mm of steel and of caliber, kN and MPa where it says so.
// Real boats, and where every number comes from: docs/research/submarine-figures.md. ESTIMATE marks what no source gave us; FIT what was chosen so that the real boats come out right.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace KerbachEngineering.Design
{
    public class SubFigures
    {
        // t on the surface and dived; m3 of the watertight body; t of water in full tanks
        public double w, sub, body, tanks;
        // what she carries, t
        public double shell, outer, diesels, motors, battery, outfit, fuel, oilOut, torps, guns, hangar, crewT, lead;
        // heights and steadiness: draft, body, deck, top of the tower; metacentric height afloat, and how far the weight lies under the buoyancy dived
        public double T, high, deck, tower, peri, gm, bg, kg, kgd;
        // knots: surface, dived, on the quiet motors; nm at 10 knots
        public double kn, knd, kns, range, quiet;
        public double breath, kwh, hotel, drag, charge, collapse, safe, dive, air, turn, hp, cost, reload, room, rooms, heard, sees, eff, snort;
        public int crew, tubes, most, parts; public SubForm form;
        public List<KeyValuePair<string, double>> takes;         // m of the pressure hull, room by room
    }

    public partial class SubDesign
    {
        // ---- the choices, in the order in which they are saved
        public double len = 67.1, beam = 6.2, ph = 4.7, pl = 50.5; public string form = "one", hull = "saddle", skin = "ship"; public double res = 13.3;
        public double mm = 18.5; public string steel = "tensile", join = "weld"; public int bulk = 7;
        public double hp = 2800; public int shafts = 2; public double range = 8500; public int snork = 0; public double ehp = 750, creep = 0, bat = 62; public string cell = "std";
        public int bow = 4, aft = 1, ext = 0; public double cal = 533; public string torp = "g7a"; public int load = 14;
        public double gun = 88; public int guns = 1, mb = 0, lb = 1;
        public string sty = "de"; public int planes = 0, radar = 0, ears = 1, skill = 2;

        static readonly FieldInfo[] Fields = typeof(SubDesign).GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => f.FieldType == typeof(string) || f.FieldType == typeof(double) || f.FieldType == typeof(int)).ToArray();
        static readonly Dictionary<string, FieldInfo> Named = Fields.ToDictionary(f => f.Name);
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public static bool Knows(string key) { return Named.ContainsKey(key); }
        public string Get(string key) { FieldInfo f; if (!Named.TryGetValue(key, out f)) return ""; object v = f.GetValue(this); return v is double ? ((double)v).ToString("0.###", Plain) : Convert.ToString(v, Plain); }
        public void Put(string key, string value)
        {
            FieldInfo f; if (!Named.TryGetValue(key, out f)) return; double n; if (f.FieldType == typeof(string)) { f.SetValue(this, value ?? ""); return; }
            if (!double.TryParse(value, NumberStyles.Float, Plain, out n) || double.IsNaN(n) || double.IsInfinity(n)) return; if (f.FieldType == typeof(int)) f.SetValue(this, (int)Math.Round(Clamp(n, -1e6, 1e6))); else f.SetValue(this, n);
        }
        public static SubDesign Parse(string text)
        {
            var d = new SubDesign(); foreach (string word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int i = word.IndexOf(':'); if (i > 0) d.Put(word.Substring(0, i), word.Substring(i + 1).Replace('_', ' ')); } d.Tidy(); return d;
        }
        public override string ToString() { var s = new StringBuilder("kind:sub"); foreach (FieldInfo f in Fields) s.Append(' ').Append(f.Name).Append(':').Append(Get(f.Name).Replace(' ', '_')); return s.ToString(); }
        public SubDesign Copy(Action<SubDesign> with = null) { var d = (SubDesign)MemberwiseClone(); if (with != null) { with(d); d.Tidy(); } return d; }

        /// <summary>Makes any set of choices possible: no broken measure, and nothing that needs something which isn't there.</summary>
        public void Tidy()
        {
            len = Clamp(len, 20, 130); beam = Clamp(beam, 2.5, 14); ph = Clamp(ph, 2.2, 8); pl = Clamp(pl, 12, 125); res = Clamp(res, 5, 60); mm = Clamp(mm, 5, 60); hp = Clamp(hp, 100, 20000); range = Clamp(range, 500, 45000); ehp = Clamp(ehp, 50, 12000); creep = Clamp(creep, 0, 800); bat = Clamp(bat, 5, 600);
            if (gun != 0) gun = Clamp(gun, 76, 203);
            form = One(form, "one", "eight", "two"); hull = One(hull, "saddle", "single", "double"); skin = One(skin, "ship", "fair"); steel = One(steel, "tensile", "mild", "special"); join = One(join, "weld", "rivet"); cell = One(cell, "std", "old", "high"); sty = One(sty, Styles.Select(s => s.key).ToArray());
            shafts = In(shafts, 1, 4); bulk = In(bulk, 1, 14); snork = In(snork, 0, 1); bow = In(bow, 0, 8); aft = In(aft, 0, 4); ext = In(ext, 0, 6); load = In(load, 0, 40); guns = In(guns, 0, 2); mb = In(mb, 0, 10); lb = In(lb, 0, 8); planes = In(planes, 0, 3); radar = In(radar, 0, 1); ears = In(ears, 0, 2); skill = In(skill, 1, 3);
            double c = Calibers.OrderBy(x => Math.Abs(x - cal)).First(); cal = c; Torpedo t = Torpedoes.Of(torp); if (Math.Abs(t.caliber - cal) > 1) torp = Torpedoes.For(cal).First().key;
            if (gun == 0) guns = 0; else if (guns == 0) gun = 0; if (bow + aft + ext == 0) load = 0;
        }
        static int In(int v, int least, int most) { return Math.Min(most, Math.Max(least, v)); }
        static double Clamp(double v, double least, double most) { return Math.Min(most, Math.Max(least, v)); }
        static string One(string v, params string[] of) { return Array.IndexOf(of, v) < 0 ? of[0] : v; }
        static double Nearest(double v) { return Math.Floor(v + .5); }

        // ---- tables
        public static readonly double[] Calibers = { 450, 500, 533, 550 };
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };
        /// <summary>The tower's and casing's look by country; figures don't depend on it.</summary>
        public class Style { public string key, title, after; }
        static Style L(string key, string title, string after) { return new Style { key = key, title = title, after = after }; }
        public static readonly Style[] Styles = { L("de", "German", "Type VIIC, 1941"), L("us", "American", "Balao, 1943"), L("uk", "British", "T class, 1941"), L("jp", "Japanese", "B1 type, 1940"), L("fr", "French", "Surcouf, 1934"), L("ru", "Russian", "S class, 1940"), L("old", "German, 1917", "Type UB III, 1917"), L("e14", "British, 1914", "E class, 1914") };
        public static Style StyleOf(string key) { return Styles.FirstOrDefault(s => s.key == key) ?? Styles[0]; }

        public class Ready { public string title, country, set, note = ""; public int year, era; public double[] real; }
        static Ready S(string title, string country, int year, int era, string set, params double[] real) { return new Ready { title = title, country = country, year = year, era = era, set = set, real = real }; }
        /// <summary>Real boats. real: t on the surface, t dived, draft, knots, knots dived, nm at 10 knots, nm dived, at so many knots, crew; 0: not known. Sources in docs/research/submarine-figures.md.</summary>
        public static readonly Ready[] Boats = {
            S("Type UB III", "Germany", 1917, 0, "len:55.5 beam:5.8 ph:3.9 pl:42 form:one hull:double skin:ship res:26.2 mm:12 steel:mild join:rivet bulk:5 hp:1085 shafts:2 range:5500 snork:0 ehp:777 creep:0 bat:51 cell:old bow:4 aft:1 ext:0 cal:500 torp:g6 load:10 gun:88 guns:1 mb:0 lb:0 sty:old radar:0 ears:0 skill:2", 516, 651, 3.7, 13.6, 7.8, 0, 52, 4, 34),
            S("E class", "UK", 1914, 0, "len:55.2 beam:6.9 ph:4.6 pl:47 form:one hull:saddle skin:ship res:21 mm:12.7 steel:mild join:rivet bulk:3 hp:1600 shafts:2 range:3000 snork:0 ehp:1120 creep:0 bat:90 cell:old bow:2 aft:1 ext:2 cal:450 torp:mk8s load:10 gun:76 guns:1 mb:0 lb:0 sty:e14 radar:0 ears:0 skill:2", 678, 820, 3.8, 15.25, 9.5, 3000, 65, 5, 30),
            S("Surcouf", "France", 1934, 1, "len:110 beam:9 ph:7.4 pl:78 form:one hull:double skin:ship res:32.4 mm:19 steel:tensile join:rivet bulk:9 hp:7600 shafts:2 range:10000 snork:0 ehp:3400 creep:0 bat:232 cell:std bow:4 aft:0 ext:4 cal:550 torp:f24 load:14 gun:203 guns:1 mb:2 lb:0 sty:fr planes:1 radar:0 ears:1 skill:2", 3302, 4373, 7.25, 18.5, 9.3, 10000, 65, 5, 118),
            S("T class", "UK", 1938, 2, "len:84.3 beam:7.8 ph:4.9 pl:78 form:one hull:saddle skin:ship res:20.9 mm:15.9 steel:tensile join:rivet bulk:7 hp:2500 shafts:2 range:8000 snork:0 ehp:1450 creep:0 bat:140 cell:std bow:6 aft:0 ext:4 cal:533 torp:mk8 load:16 gun:102 guns:1 mb:0 lb:1 sty:uk radar:1 ears:1 skill:2", 1311, 1585, 4.5, 15.5, 9, 8000, 0, 0, 48),
            S("Type VIIC", "Germany", 1941, 2, "len:67.1 beam:6.2 ph:4.7 pl:50.5 form:one hull:saddle skin:ship res:13.3 mm:18.5 steel:tensile join:weld bulk:7 hp:2800 shafts:2 range:8500 snork:0 ehp:740 creep:0 bat:62 cell:std bow:4 aft:1 ext:0 cal:533 torp:g7a load:14 gun:88 guns:1 mb:0 lb:1 sty:de radar:0 ears:1 skill:2", 769, 871, 4.74, 17.7, 7.6, 8500, 80, 4, 47),
            S("Type IXC", "Germany", 1941, 2, "len:76.8 beam:6.76 ph:4.4 pl:64.5 form:one hull:double skin:ship res:10 mm:18.5 steel:tensile join:weld bulk:7 hp:4340 shafts:2 range:13450 snork:0 ehp:986 creep:0 bat:74 cell:std bow:4 aft:2 ext:0 cal:533 torp:g7e load:22 gun:105 guns:1 mb:1 lb:2 sty:de radar:0 ears:2 skill:2", 1120, 1232, 4.7, 18.2, 7.3, 13450, 64, 4, 50),
            S("S class", "USSR", 1940, 2, "len:77.8 beam:6.4 ph:4.7 pl:52.5 form:one hull:saddle skin:ship res:27.4 mm:17.5 steel:tensile join:rivet bulk:7 hp:4000 shafts:2 range:9800 snork:0 ehp:1100 creep:0 bat:70 cell:std bow:4 aft:2 ext:0 cal:533 torp:k38 load:12 gun:100 guns:1 mb:0 lb:1 sty:ru radar:0 ears:1 skill:2", 840, 1070, 4.4, 19.5, 9, 9800, 148, 3, 45),
            S("B1 type", "Japan", 1940, 2, "len:108.7 beam:9.3 ph:5.8 pl:89 form:one hull:double skin:ship res:41 mm:20 steel:tensile join:rivet bulk:9 hp:12400 shafts:2 range:22000 snork:0 ehp:2000 creep:0 bat:144 cell:std bow:6 aft:0 ext:0 cal:533 torp:t95 load:17 gun:140 guns:1 mb:0 lb:2 sty:jp planes:1 radar:0 ears:1 skill:2", 2631, 3713, 5.1, 23.5, 8, 0, 96, 3, 94),
            S("Balao class", "USA", 1943, 3, "len:95 beam:8.3 ph:5 pl:88 form:one hull:double skin:ship res:33.4 mm:22.2 steel:tensile join:weld bulk:8 hp:5400 shafts:2 range:11000 snork:0 ehp:2740 creep:0 bat:189 cell:std bow:6 aft:4 ext:0 cal:533 torp:mk14 load:24 gun:127 guns:1 mb:1 lb:1 sty:us radar:1 ears:2 skill:2", 1839, 2454, 5.13, 20.25, 8.75, 11000, 96, 2, 80),
            S("I-400 type", "Japan", 1944, 3, "len:122 beam:12 ph:5.8 pl:86 form:two hull:double skin:ship res:25.6 mm:22 steel:tensile join:weld bulk:9 hp:9000 shafts:2 range:45000 snork:1 ehp:2400 creep:0 bat:210 cell:std bow:8 aft:0 ext:0 cal:533 torp:t95 load:20 gun:140 guns:1 mb:0 lb:4 sty:jp planes:3 radar:1 ears:1 skill:2", 5307, 6665, 7, 18.7, 6.5, 0, 60, 3, 144),
            S("Type XXI", "Germany", 1944, 3, "len:76.7 beam:8 ph:5.3 pl:60.5 form:eight hull:single skin:fair res:12.2 mm:26 steel:tensile join:weld bulk:7 hp:3945 shafts:2 range:15500 snork:1 ehp:4930 creep:446 bat:236 cell:high bow:6 aft:0 ext:0 cal:533 torp:g7e load:23 gun:0 guns:0 mb:0 lb:2 sty:de radar:1 ears:2 skill:2", 1621, 1819, 6.32, 15.6, 17.2, 15500, 340, 5, 57),
            S("Type XXIII", "Germany", 1944, 3, "len:34.7 beam:3.02 ph:3 pl:27 form:eight hull:single skin:fair res:10.3 mm:11.5 steel:tensile join:weld bulk:2 hp:600 shafts:1 range:2000 snork:1 ehp:572 creep:35 bat:35 cell:high bow:2 aft:0 ext:0 cal:533 torp:g7e load:2 gun:0 guns:0 mb:0 lb:0 sty:de radar:0 ears:2 skill:2", 234, 258, 3.66, 9.7, 12.5, 0, 194, 4, 16),
            S("Tang class", "USA", 1951, 4, "len:81.7 beam:8.2 ph:5.5 pl:73 form:one hull:double skin:fair res:24.1 mm:22.2 steel:tensile join:weld bulk:7 hp:4000 shafts:2 range:11500 snork:1 ehp:4700 creep:0 bat:230 cell:high bow:6 aft:2 ext:0 cal:533 torp:mk16 load:26 gun:0 guns:0 mb:0 lb:0 sty:us radar:1 ears:2 skill:2", 1850, 2296, 5.2, 15.5, 18.3, 11500, 17.5, 17.5, 83),
        };
        public static SubDesign Of(string title) { return Parse(Boats.First(s => s.title == title).set); }

        // ---- how the parts of her work
        /// <summary>MPa at which the steel gives way.</summary>
        public double Strength { get { return steel == "mild" ? 240 : steel == "special" ? 550 : 345; } }
        /// <summary>How many times the room of one tube of this diameter; height and width of the tubes in diameters. An eight lying on its side is I-400's, a standing one with a smaller lower tube Type XXI's.</summary>
        public double Times { get { return form == "eight" ? 1.45 : form == "two" ? 1.9 : 1; } }
        public double Tall { get { return form == "eight" ? 1.33 : form == "two" ? 1.2 : 1; } } public double Broad { get { return form == "two" ? 1.85 : 1; } }
        /// <summary>m from the keel to the top of the watertight body, and its length.</summary>
        public double High { get { return .25 + ph * (Tall + .04) + (hull == "double" ? 1 : hull == "saddle" ? .25 : .1); } } public double Body { get { return len * .975; } }
        static double Root(double w) { return Math.Sqrt(w); }

        /// <summary>Hours that the battery lasts at so many kW: slower is far more than twice as long at half the power, because a hard-driven battery gives less.</summary>
        public double Hours(SubFigures r, double kw) { double e = cell == "high" ? .15 : cell == "old" ? .22 : .2; return Math.Pow(r.kwh / (Math.Pow(20, e) * Math.Max(1, kw)), 1 / (1 - e)); }
        /// <summary>kW from the battery at so many knots dived.</summary>
        public double Draws(SubFigures r, double knots) { double k = knots / r.knd; return r.hotel + ehp * .7457 / .87 * k * k * k; }
        /// <summary>nm that she can go dived at so many knots.</summary>
        public double Far(SubFigures r, double knots) { return knots * Math.Min(r.breath, Hours(r, Draws(r, knots))); }
        /// <summary>Knots for so many horsepower on the surface, by the admiralty coefficient. FIT: a longer, heavier boat does better; a streamlined one digs in and makes worse waves, a small one most.</summary>
        double Coefficient(double w) { double t = w / 1.016; return 50 * Math.Pow(t, .175) * (skin == "fair" ? .73 * Math.Pow(Math.Min(1, w / 1700), .25) : 1); }

        /// <summary>Does this charge break her open, this far away? 1 and more: a hole in the pressure hull; from a half on: leaks, broken batteries, jammed planes. ESTIMATE: 130 kg at 6 m for 22 mm of high-tensile steel, and root of the charge over the distance, as the shock of an explosion is measured.</summary>
        public double Shock(double tnt, double away) { return Math.Sqrt(Math.Max(0, tnt) / 130) * 6.1 / Math.Max(.5, away) * Math.Pow(22 * 345 / (mm * Strength), .5); }

        public SubFigures Figures()
        {
            var r = new SubFigures(); Torpedo tp = Torpedoes.Of(torp); double area = Math.PI / 4 * ph * ph * Times;
            // ---- fuel for the range at 10 knots and weight depend on each other
            double inside = .78 * area * pl, more = hull == "single" ? .03 : hull == "saddle" ? .05 : .14, share = hull == "single" ? .1 : hull == "saddle" ? .55 : .85; r.w = inside * 1.1;
            for (int i = 0; i < 40; i++)
            {
                double power = Math.Pow(r.w / 1.016, 2 / 3.0) * 1000 / (.85 * Coefficient(r.w) / (skin == "fair" ? .8 : 1)); r.fuel = power * range / 10 * .19 / 1000; r.oilOut = r.fuel * share; r.w = 1.025 * (inside * (1 + more) + r.oilOut / .85);
            }
            r.sub = r.w * (1 + res / 100); r.body = r.sub / 1.025; r.tanks = r.sub - r.w;
            // ---- what she weighs. Steel of the tube with frames and ends FIT; the rest ESTIMATE
            double round = Math.PI * ph * pl * .85 * (form == "one" ? 1 : form == "eight" ? 1.35 : 1.7); r.shell = round * mm * 7.85e-3 * 1.45 * (join == "rivet" ? 1.08 : 1) + bulk * area * .11; r.outer = r.sub * (hull == "single" ? .10 : hull == "saddle" ? .15 : .18);
            r.diesels = .022 * hp + 2 * shafts; r.motors = .012 * ehp + .03 * creep; r.battery = bat; r.outfit = .155 * r.w + (snork > 0 ? 4 : 0) + radar * 2 + ears * 1.5; r.tubes = bow + aft + ext; r.torps = load * tp.weight / 1000 + r.tubes * 3.4 * Math.Pow(cal / 533, 2);
            r.guns = guns * Gun(gun) + mb * 3.5 + lb * 1.2; r.hangar = planes > 0 ? 22 + 20 * planes : 0; r.crew = (int)Nearest(Math.Min(.062 * r.w, 1.65 * Root(r.w)) + guns * (gun > 150 ? 12 : 3) + (mb + lb) + planes * 6); r.crewT = r.crew * .35; r.breath = 6 * .03 * .6 * inside / (r.crew * .025);      // hours until the air holds 3 % carbon dioxide, six times as long with soda lime and oxygen. ESTIMATE
            double sum = r.shell + r.outer + r.diesels + r.motors + r.battery + r.outfit + r.fuel + r.torps + r.guns + r.hangar + r.crewT; r.lead = r.w - sum;
            // ---- shape, draft and steadiness
            r.high = High; var f = r.form = new SubForm((float)Body, (float)beam, (float)r.high, (float)r.body, (float)(r.w / 1.025), hull == "single" ? 2.1f : 2.35f); r.T = f.T; r.deck = r.high + (skin == "fair" ? .35 : .75);
            r.tower = r.deck + Math.Min(5.4, 1.9 + .028 * len) * (skin == "fair" ? .95 : 1); r.peri = r.tower + Math.Min(7, 2.6 + .03 * len); double c = .25 + ph * Tall / 2, lead = Math.Max(0, r.lead);
            r.kg = (r.shell * c + r.outer * (c + .1 * ph) + r.diesels * (c - .12 * ph) + r.motors * (c - .12 * ph) + r.battery * (.25 + .2 * ph) + r.outfit * (c + .05 * ph) + r.fuel * (c - .12 * ph) + r.torps * c + r.guns * (r.deck + 1.6) + r.hangar * (r.deck + 2) + r.crewT * c + lead * .2) / (sum + lead);
            r.kgd = (r.w * r.kg + r.tanks * f.kb) / r.sub; r.gm = f.kbUp + f.bm - r.kg; r.bg = f.kb - r.kgd;
            // ---- speed. dived: half rho Cd S v3, with .65 of the motors' power doing work
            double lt = r.w / 1.016; r.kn = Math.Pow(hp * Coefficient(r.w) / Math.Pow(lt, 2 / 3.0), 1 / 3.0); double S = 2.6 * Math.Sqrt(r.body * len);
            r.drag = skin == "fair" ? .0064 + .0006 * (guns + mb) + .0002 * lb + .0015 * planes : .0155 + .0016 * guns * (gun > 150 ? 1.5 : 1) + .0005 * mb + .0004 * lb + .0012 * planes + .0003 * ext; if (hull == "double" && skin == "ship") r.drag *= 1.06;      // FIT, +- 25 %
            r.knd = Math.Pow(ehp * .7457 * .65 / (.5 * 1.025 * r.drag * S), 1 / 3.0) / .5144; double mute = creep > 0 ? Math.Pow(creep * .95 / ehp, 1 / 3.0) * r.knd : 0; r.kns = mute; r.quiet = Math.Max(mute, skin == "fair" ? 4 : 2.5);
            r.hotel = .02 * r.sub; r.kwh = bat * 34.5 * (cell == "old" ? .8 : 1); r.charge = r.kwh / .8 / Math.Max(1, .45 * hp * .7457); r.range = range;
            // ---- depth: the tube yields when pressure x radius = stress x plate
            r.collapse = Strength * mm / (ph * 500) * (join == "rivet" ? .8 : 1) / .01005; r.safe = .6 * r.collapse;
            r.dive = (10 + 15 * Math.Pow(r.w / 1000, 1 / 3.0) * (1 + 2 * res / 100)) * (skin == "fair" ? .85 : 1) * new[] { 0, 1.15, 1, .9 }[skill]; r.air = 11 * r.tanks;
            r.turn = Nearest(len * (shafts > 1 ? 4.2 : 4.8) / 5) * 5; r.reload = Math.Round(15 * new[] { 0, 1.3, 1, .8 }[skill]); r.eff = new[] { 0, .85, 1, 1.12 }[skill];
            r.heard = (skin == "fair" ? .6 : 1) * (creep > 0 ? .5 : 1) * 2200 * Math.Pow(r.sub / 870, .33); r.sees = ears == 2 ? 20 : ears == 1 ? 9 : 0; r.snort = snork > 0 ? Math.Min(r.kn * .55, 10) : 0;
            // ---- room in the pressure hull, in metres of its length. ESTIMATE
            double per = 17.3 / area, each = hp / shafts; var t = r.takes = new List<KeyValuePair<string, double>>(); Action<string, double> take = (what, m) => { if (m > .05) t.Add(new KeyValuePair<string, double>(what, m)); };
            take("Torpedoes", (bow > 0 ? tp.length + (load > r.tubes ? 2 : .4) : 0) + (aft > 0 ? tp.length * .6 : 0) + Math.Max(0, load - r.tubes - (bow > 0 ? bow : 0) - 4) * .35 * per); take("Diesels", (1.8 + .0034 * each) * Math.Max(.6, Math.Sqrt(per)) * (shafts > 2 && ph < 6 ? 1.4 : 1)); take("Motors", 1.3 + .0021 * ehp * Math.Sqrt(per));
            take("Control room", 4.5); take("Crew", r.crew * .28 * per); r.room = pl; r.rooms = t.Sum(x => x.Value); double floor = pl * Math.Min(1, ph / 4) * .62;      // batteries lie under the floor
            if (bat * .25 > floor) { take("Batteries", (bat * .25 - floor) * 1.0 * per); r.rooms = t.Sum(x => x.Value); }
            r.most = r.tubes + 2 * bow + (int)(1.5 * aft) + (skin == "fair" ? bow / 2 + 2 * (bow > 2 ? 1 : 0) + aft * 2 : bow + aft > 3 ? (int)(len / 14) : 0);
            r.hp = Nearest(.9 * r.w + 2.2 * r.shell); r.parts = 1 + guns + (mb + lb > 0 ? Math.Min(4, mb + lb) : 0) + 2 + (planes > 0 ? 1 : 0);
            r.cost = Nearest((r.shell * (steel == "special" ? 14 : steel == "mild" ? 4 : 7) + r.outer * 4 + r.diesels * 22 + (r.motors + .2 * creep) * 25 + r.battery * (cell == "high" ? 12 : 8) + r.outfit * 9 + r.torps * 20 + r.guns * 18 + r.hangar * 8 + r.crew * new[] { 0, .5, 1, 3 }[skill] + 200 * radar + 60 * ears) / 100) * 1000;
            return r;
        }
        /// <summary>t of a deck gun with its mount and shells: 6 t for 88 mm, 20 t for 140 mm; 203 mm stands in a turret that keeps the water out, with two barrels. ESTIMATE</summary>
        public static double Gun(double mm) { return mm <= 0 ? 0 : 6 * Math.Pow(mm / 88, 2.6) * (mm > 150 ? 3.4 : 1); }

        /// <summary>m across one screw. ESTIMATE</summary>
        public static double Screw(SubDesign d) { return Clamp(.30 * Math.Pow(d.hp / d.shafts, .235), .9, d.ph * .55); }

        // ---- what is wrong with her
        public List<ShipFault> Faults(SubFigures r)
        {
            var all = new List<ShipFault>(); Func<string, string, ShipFault> bad = (tab, text) => { var f = new ShipFault { tab = tab, text = text }; all.Add(f); return f; }; Func<Action<SubDesign>, Func<SubDesign, SubFigures, bool>, bool> helps = (with, good) => { SubDesign d = Copy(with); return good(d, d.Figures()); };
            Func<string, double, double, double, Func<SubDesign, SubFigures, bool>, double> reach = (key, from, to, step, good) => { double wide = step * 8, last = from - step; Func<double, bool> ok = v => { double x = Math.Round(v, 3); return helps(d => d.Put(key, x.ToString(Plain)), good); }, past = v => step > 0 ? v > to : v < to; if (past(from)) return 0;
                // in wide steps first, then back to the smallest change that does it
                for (double v = from; ; v += wide) { double x = past(v) ? to : v; if (ok(x)) { for (double w = last + step; step > 0 ? w < x : w > x; w += step) if (ok(w)) return Math.Round(w, 3); return Math.Round(x, 3); } if (past(v)) return 0; last = x; } };
            Action<ShipFault, string, string, double, double, double, Func<SubDesign, SubFigures, bool>> cure = (f, title, key, to, step, n_, good) => { double v = reach(key, double.Parse(Get(key), Plain) + step, to, step, good); if (v != 0) f.Cure(true, string.Format(Plain, title, Math.Round(v, 1)), key, v); };
            Func<SubDesign, SubFigures, bool> floats = (d, x) => x.lead >= .01 * x.w, steady = (d, x) => x.gm >= .15, upright = (d, x) => x.bg >= .05, fits = (d, x) => x.rooms <= x.room * 1.005, holds = (d, x) => !x.form.tight, deep = (d, x) => x.safe >= 50, carries = (d, x) => d.load <= x.most;
            if (pl > Body - .5 * ph) bad("hull", "The pressure hull is longer than the boat: it must end " + (.5 * ph).ToString("0.0", Plain) + " m before bow and stern").Cure(true, "Shorten it to " + (Body - .5 * ph - .2).ToString("0", Plain) + " m", "pl", Math.Floor(Body - .5 * ph - .2)).Cure(pl + .5 * ph < 126, "Lengthen the boat to " + Math.Ceiling((pl + .5 * ph + .2) / .975).ToString(Plain) + " m", "len", Math.Ceiling((pl + .5 * ph + .2) / .975));
            double need = ph * Broad + (hull == "single" ? 0 : .5); if (beam < need - .005) bad("hull", "The pressure hull is wider than the boat: with its tanks it needs " + need.ToString("0.0", Plain) + " m").Cure(need <= 14, "Widen her to " + (Math.Ceiling(need * 10) / 10).ToString("0.0", Plain) + " m", "beam", Math.Ceiling(need * 10) / 10).Cure(form == "two" && beam >= ph + (hull == "single" ? 0 : .5), "One round tube", "form", "one").Cure((beam - (hull == "single" ? 0 : .5)) / Broad >= 2.25, "Narrower pressure hull, " + (Math.Floor((beam - (hull == "single" ? 0 : .5)) / Broad * 10) / 10).ToString("0.0", Plain) + " m", "ph", Math.Floor((beam - (hull == "single" ? 0 : .5)) / Broad * 10) / 10);
            if (!holds(this, r)) { var f = bad("tanks", "There is no room for her tanks: hull and tanks need " + r.body.ToString("#,0", Plain) + " m³, her shape holds " + r.form.volume.ToString("#,0", Plain)); cure(f, "Widen her to {0} m", "beam", 14, .2, 0, holds); cure(f, "Lengthen her to {0} m", "len", 130, 2, 0, holds); cure(f, "Less reserve buoyancy, {0} %", "res", 8, -1, 0, holds); }
            if (!floats(this, r)) { var f = bad("hull", "She is too heavy to float: " + Math.Max(1, Nearest(.01 * r.w - r.lead)).ToString("#,0", Plain) + " t too much for the room inside her pressure hull"); cure(f, "Longer pressure hull, {0} m", "pl", Math.Min(125, Body - .5 * ph), 1, 0, floats); cure(f, "Thinner plates, {0} mm", "mm", 8, -.5, 0, floats); cure(f, "Smaller battery, {0} t", "bat", 10, -4, 0, floats); cure(f, "Less diesel power, {0} hp", "hp", 300, -100, 0, floats); }
            if (floats(this, r) && !steady(this, r)) { var f = bad("hull", "On the surface she would roll over: her metacentric height is " + r.gm.ToString("0.00", Plain) + " m, .15 is the least"); cure(f, "Widen her to {0} m", "beam", 14, .1, 0, steady); cure(f, "Shorter range, {0} nm", "range", 1000, -500, 0, steady); if (guns > 0) f.Cure(helps(d => { d.gun = 0; d.guns = 0; }, steady), "No deck gun", "guns", 0); }
            if (floats(this, r) && !upright(this, r)) { var f = bad("tanks", "Dived she would not stay upright: her weight must lie lower than the middle of her hull"); cure(f, "Shorter range, {0} nm", "range", 1000, -500, 0, upright); cure(f, "Thinner plates, {0} mm", "mm", 8, -.5, 0, upright); cure(f, "Smaller battery, {0} t", "bat", 10, -4, 0, upright); if (guns > 0) f.Cure(helps(d => { d.gun = 0; d.guns = 0; }, upright), "No deck gun", "guns", 0); if (planes > 0) f.Cure(helps(d => d.planes = 0, upright), "No aircraft", "planes", 0); }
            if (!fits(this, r)) { var f = bad("rooms", "The rooms don't fit: they need " + r.rooms.ToString("0", Plain) + " m of a pressure hull " + pl.ToString("0", Plain) + " m long"); cure(f, "Longer pressure hull, {0} m", "pl", Math.Min(125, Body - .5 * ph), 1, 0, fits); cure(f, "Wider pressure hull, {0} m", "ph", Math.Min(8, (beam - (hull == "single" ? 0 : .5)) / Broad), .1, 0, fits); cure(f, "Less diesel power, {0} hp", "hp", 300, -100, 0, fits); cure(f, "Fewer torpedoes, {0}", "load", 0, -1, 0, fits); }
            if (!carries(this, r)) bad("torps", "There is no place for " + load + " torpedoes: her tubes and racks hold " + r.most).Cure(true, "Carry " + r.most, "load", r.most).Cure(bow < 8 && helps(d => d.bow = Math.Min(8, bow + 2), carries), "More bow tubes, " + Math.Min(8, bow + 2), "bow", Math.Min(8, bow + 2));
            if (!deep(this, r)) { var f = bad("press", "She can't go deep enough to hide: " + r.safe.ToString("0", Plain) + " m are safe, 50 is the least"); cure(f, "Thicker plates, {0} mm", "mm", 60, .5, 0, deep); f.Cure(steel == "mild" && helps(d => d.steel = "tensile", deep), "High-tensile steel", "steel", "tensile").Cure(join == "rivet" && helps(d => d.join = "weld", deep), "Welded", "join", "weld"); }
            if (bow > 0 && ph * Broad * (form == "eight" ? 1.05 : 1) < Math.Ceiling(bow / 2.0) * .62 + .9) bad("torps", bow + " tubes don't fit into the bow of a pressure hull " + ph.ToString("0.0", Plain) + " m wide").Cure(bow > 2, "Fewer, " + Math.Max(2, bow - 2), "bow", Math.Max(2, bow - 2));
            if (planes > 0 && len < 70 + 12 * planes) bad("arms", "The hangar is too long for her: " + planes + (planes == 1 ? " aircraft needs" : " aircraft need") + " a boat of " + (70 + 12 * planes) + " m").Cure(true, "Lengthen her to " + (70 + 12 * planes) + " m", "len", 70 + 12 * planes).Cure(true, len >= 82 ? "Fewer aircraft" : "No aircraft", "planes", len >= 94 ? 2 : len >= 82 ? 1 : 0);
            if (all.Any(f => f.cures.Count == 0)) { Ready near = Boats.OrderBy(b => Math.Abs(Math.Log(b.real[0] / r.w))).First(); foreach (ShipFault f in all.Where(f => f.cures.Count == 0)) f.Cure(true, "Begin again from " + near.title, "preset", near.set); }      // no single change is enough
            return all;
        }
    }
}
