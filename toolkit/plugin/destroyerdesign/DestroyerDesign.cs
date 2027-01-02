// A destroyer as a set of choices, with all rules and figures: weight, speed, stability, what fits along her deck. No calls into the game or Unity; tests/RuleTests.cs compares twelve real ships.
// Written so that cruisers can follow: nothing below counts on a ship being small, except the limits in Tidy(). Metres, tonnes, mm, knots, shaft horsepower. ESTIMATE and GUESS mark what has no source; sources: docs/research/destroyer-figures.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using Sea = KerbachEngineering.Water.ShipFigures;
using Shape = KerbachEngineering.Water.ShipShape;

namespace KerbachEngineering.Design
{
    /// <summary>A thing that stands on her. z: metres ahead of her middle; x: to starboard; foot: height of its floor over the keel; l, w, h: its size. way: degrees from ahead, for guns. n: its number, from the bow.</summary>
    public class DeckItem { public string kind; public double z, x, foot, l, w, h, t; public int way, n; public bool raised; public double Fore { get { return z + l / 2; } } public double Aft { get { return z - l / 2; } } }

    public class DestroyerFigures
    {
        // tonnes at full load
        public double t, light, hull, plates, machinery, guns, torpedoes, antisub, sensors, fuel, people, ballast;
        // draft; deck over the water amidships and at the bow; centre of mass over the keel; metacentric height full and with a fifth of the fuel; metres about, lean in a hard turn
        public double T, free, bowFree, kg, gm, gmLight, turn, lean, kn, trial, range, plant, room, need, hp, cost, broad, salvo, flak, chance, warn, space, ease, eff;
        /// <summary>kg of TNT under her middle that break her in two.</summary>
        public double holds; public int crew, mounts, barrels, tubes, shots, pattern, attacks, parts, bat; public List<KeyValuePair<string, double>> worst; public DestroyerPlan plan;
    }

    public class DestroyerFault { public string tab, text; public List<string[]> cures = new List<string[]>(); public DestroyerFault Cure(bool when, string title, string key, object value) { if (when) cures.Add(new[] { title, key, Convert.ToString(value, CultureInfo.InvariantCulture) }); return this; } }

    public partial class DestroyerDesign
    {
        // ---- the choices, in the order in which they are saved
        public double lwl = 112.5, bwl = 12.04, cb = .51, hgt = 7.1, ball = 0;
        /// <summary>flush: one deck from bow to stern; fore: a forecastle as far as the bridge; long: a forecastle past the funnels. fcl: its length as a share of hers.</summary>
        public string deck = "flush"; public double fcl = .35; public string stern = "flat";
        /// <summary>plumb: nearly upright, as in the First World War; raked: straight and leaning; clipper: curved, and broad on top to throw the spray aside.</summary>
        public string bow = "raked";
        /// <summary>0: light plates, welded to save weight; 1: usual; 2: strong, for bad weather.</summary>
        public int hul = 1;
        public string sty = "us";
        public string eng = "high"; public double shp = 60000, fuel = 492; public int shafts = 2, units = 1, rud = 1, fun = 2;
        /// <summary>Main guns: caliber, barrels in a mount, closed gun house, able to fire at aircraft; mounts ahead of the bridge, in the middle, aft; gmp: those in the middle stand on the middle line or at the sides.</summary>
        public double mc = 127; public int mk = 1, enc = 1, dp = 1, gf = 2, gm = 1, ga = 2; public string gmp = "line"; public int rnd = 300;
        public int mb = 10, lb = 7;
        public double ts = 533; public int tn = 5, tm = 2, rl = 0; public string tp = "mid";
        public string dct = "m6"; public int dc = 50, rack = 2, thr = 6, hh = 0, son = 2, mine = 0;
        public int dir = 2, radar = 2;
        public double spl = 13; public int bulk = 14, pump = 1, skill = 2;

        static readonly FieldInfo[] Fields = typeof(DestroyerDesign).GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => f.FieldType == typeof(string) || f.FieldType == typeof(double) || f.FieldType == typeof(int)).ToArray();
        static readonly Dictionary<string, FieldInfo> Named = Fields.ToDictionary(f => f.Name);
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        /// <summary>The first word of a saved destroyer; a line without "kind:" is a carrier.</summary>
        public const string Kind = "kind:dd";
        public static bool Is(string text) { return text != null && (text == Kind || text.StartsWith(Kind + " ", StringComparison.Ordinal)); }

        public static bool Knows(string key) { return Named.ContainsKey(key); }
        public string Get(string key) { FieldInfo f; if (!Named.TryGetValue(key, out f)) return ""; object v = f.GetValue(this); return v is double ? ((double)v).ToString("0.###", Plain) : Convert.ToString(v, Plain); }
        public void Put(string key, string value)
        {
            FieldInfo f; if (!Named.TryGetValue(key, out f)) return; double n;
            if (f.FieldType == typeof(string)) { f.SetValue(this, value ?? ""); return; }
            if (!double.TryParse(value, NumberStyles.Float, Plain, out n) || double.IsNaN(n) || double.IsInfinity(n)) return;
            if (f.FieldType == typeof(int)) f.SetValue(this, (int)Math.Round(Clamp(n, -1e6, 1e6))); else f.SetValue(this, n);
        }
        public static DestroyerDesign Parse(string text)
        {
            var d = new DestroyerDesign();
            foreach (string word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int i = word.IndexOf(':'); if (i > 0) d.Put(word.Substring(0, i), word.Substring(i + 1)); }
            d.Tidy(); return d;
        }
        public override string ToString() { var s = new StringBuilder(Kind); foreach (FieldInfo f in Fields) s.Append(' ').Append(f.Name).Append(':').Append(Get(f.Name)); return s.ToString(); }
        public DestroyerDesign Copy(Action<DestroyerDesign> with = null) { var d = (DestroyerDesign)MemberwiseClone(); if (with != null) { with(d); d.Tidy(); } return d; }

        /// <summary>Makes any set of choices possible: no broken measure, and nothing that needs something which isn't there.</summary>
        public void Tidy()
        {
            lwl = Clamp(lwl, 60, 160); bwl = Clamp(bwl, 6, 18); bwl = Math.Min(bwl, lwl / 7.6); cb = Clamp(cb, .46, .66); hgt = Clamp(hgt, 4, 12); ball = Clamp(ball, 0, 12); fcl = Clamp(fcl, .22, .8); shp = Clamp(shp, 3000, 110000); fuel = Clamp(fuel, 50, 1500); mc = Clamp(mc, 76, 152); spl = Clamp(spl, 0, 25);
            deck = One(deck, "flush", "fore", "long"); stern = One(stern, "round", "flat"); bow = One(bow, "raked", "plumb", "clipper"); sty = One(sty, Styles.Select(x => x.key).ToArray()); eng = One(eng, "turb", "old", "high"); gmp = One(gmp, "line", "side"); tp = One(tp, "mid", "aft", "side"); dct = Antisub.Of(dct).key;
            if (deck == "fore") fcl = Math.Min(fcl, .46); else if (deck == "long") fcl = Math.Max(fcl, .48);
            shafts = In(shafts, 1, 4); units = In(units, 0, 1); rud = In(rud, 1, 2); fun = In(fun, 1, 4); mk = In(mk, 1, 2); enc = In(enc, 0, 1); dp = In(dp, 0, 1); gf = In(gf, 0, 2); gm = In(gm, 0, 2); ga = In(ga, 0, 3); rnd = In(rnd, 50, 600); mb = In(mb, 0, 24); lb = In(lb, 0, 40);
            ts = ts < 490 ? 450 : ts < 541 ? 533 : ts < 580 ? 550 : 610; tn = In(tn, 1, 5); tm = In(tm, 0, 4); rl = In(rl, 0, 1); dc = In(dc, 0, 200); rack = In(rack, 0, 3); thr = In(thr, 0, 8); hh = In(hh, 0, 2); son = In(son, 0, 3); mine = In(mine, 0, 100); dir = In(dir, 0, 2); radar = In(radar, 0, 2); bulk = In(bulk, 6, 20); pump = In(pump, 0, 2); hul = In(hul, 0, 2); skill = In(skill, 1, 3);
            if (tm == 0) rl = 0; if (tp == "side" && tm % 2 == 1) tm++; if (gmp == "side" && gm == 1) gm = 2; if (rack + thr == 0) dc = 0; if (gf + gm + ga == 0) gf = 1;
        }
        static int In(int v, int least, int most) { return Math.Min(most, Math.Max(least, v)); }
        static double Clamp(double v, double least, double most) { return Math.Min(most, Math.Max(least, v)); }
        static string One(string v, params string[] of) { return Array.IndexOf(of, v) < 0 ? of[0] : v; }
        static double Nearest(double v) { return Math.Floor(v + .5); }

        // ---- tables
        /// <summary>Bridge, funnels and gun houses in the manner of a country; after: the ships they follow.</summary>
        public class Style { public string key, title, country, after; }
        static Style L(string key, string title, string country, string after) { return new Style { key = key, title = title, country = country, after = after }; }
        public static readonly Style[] Styles = { L("us", "American", "USA", "Fletcher, 1942"), L("us1", "American, old", "USA", "the flush-deckers of 1917 to 1921"), L("uk", "British", "UK", "Tribal, 1938"), L("uk1", "British, old", "UK", "the V and W classes, 1917"), L("jp", "Japanese", "Japan", "Fubuki, 1928"), L("de", "German", "Germany", "Type 1936A, 1940"), L("fr", "French", "France", "Le Fantasque, 1935"), L("ru", "Russian", "USSR", "Gnevny, 1938"), L("it", "Italian", "Italy", "the Soldati class, 1938") };
        public static Style StyleOf(string key) { return Styles.FirstOrDefault(s => s.key == key) ?? Styles[0]; }

        /// <summary>t for each horsepower, with water in the boilers; kg of oil for each horsepower and hour when she cruises; m2 of floor for each horsepower. Fletcher: 60,000 hp in rooms about 40 m long. Weights ESTIMATE, oil fitted to the ranges of the twelve.</summary>
        public static double[] EngineOf(string id) { return id == "old" ? new[] { .0146, .58, .0084 } : id == "high" ? new[] { .0143, .44, .0074 } : new[] { .0150, .52, .0078 }; }

        /// <summary>One gun mount in t. Nine mounts with a known weight lie within 16 % (tests/RuleTests.cs): 9.5 t for an open single 120 mm, by the cube of the caliber; 1.25 for a mount that can aim at aircraft; 1.3 for a closed house; 2.35 for two barrels.</summary>
        public static double Mount(double c, int barrels, bool closed, bool high) { return 9.5 * Math.Pow(c / 120, 3) * (high ? 1.25 : 1) * (closed ? 1.3 : 1) * (barrels > 1 ? 2.35 : 1); }
        public static double Shell(double c) { return 25 * Math.Pow(c / 127, 3); }                       // kg
        /// <summary>Shells a minute from one barrel, as kept up: 15 to 20 for the American 127 mm, 5 to 10 for the Japanese one, 7 to 10 for the British 120 mm.</summary>
        public static double Rate(double c, bool closed, bool high) { return (high ? closed ? 17 : 14 : 8.5) * Math.Pow(127 / c, .6); }
        /// <summary>t of one torpedo, its length, kg of TNT. 533: the American Mark 15; 610: the Japanese Type 93; the others ESTIMATE.</summary>
        public static double[] Torpedo(double size) { return size < 500 ? new[] { .9, 5.5, 130.0 } : size < 541 ? new[] { 1.74, 7.3, 374.0 } : size < 600 ? new[] { 2.1, 8.3, 380.0 } : new[] { 2.7, 9.0, 490.0 }; }

        public class Ready { public string title, name, country, set; public int year, era; public double t, draft, kn, range, at, full; public int crew; }
        static Ready S(string title, string name, string country, int year, int era, double t, double draft, double kn, int crew, double range, double at, string set) { return new Ready { title = title, name = name, country = country, year = year, era = era, t = t, draft = draft, kn = kn, crew = crew, range = range, at = at, set = set }; }
        /// <summary>Real destroyers. Weight at full load, draft, knots, crew, range and the speed for it: docs/research/destroyer-figures.md. Bulkheads, deck heights and the number of light guns are partly ESTIMATES.</summary>
        public static readonly Ready[] Ships = {
            S("V class", "V class, 1917", "UK", 1917, 0, 1490, 3.0, 34, 134, 3500, 15, "sty:uk1 bow:plumb deck:fore fcl:0.34 stern:round lwl:93 bwl:9 cb:0.52 hgt:5.3 eng:old shp:27000 fuel:367 units:0 rud:1 fun:2 mc:102 mk:1 enc:0 dp:0 gf:2 gm:0 ga:2 rnd:120 mb:1 lb:0 ts:533 tn:2 tm:2 tp:aft dct:d dc:20 rack:2 thr:0 son:1 dir:0 radar:0 spl:0 bulk:10 pump:0 skill:2"),
            S("Clemson", "Clemson, 1919", "USA", 1919, 1, 1329, 2.84, 35.5, 122, 4900, 15, "sty:us1 bow:plumb hul:0 deck:flush stern:round lwl:94.5 bwl:9.43 cb:0.51 hgt:5.4 eng:old shp:27000 fuel:375 units:1 rud:1 fun:4 mc:102 mk:1 enc:0 dp:0 gf:1 gm:2 gmp:side ga:1 rnd:100 mb:0 lb:1 ts:533 tn:3 tm:4 tp:side dct:d dc:26 rack:2 thr:0 son:1 dir:0 radar:0 spl:0 bulk:11 pump:0 skill:2"),
            S("Fubuki", "Fubuki, 1928", "Japan", 1928, 1, 2097, 3.2, 38, 219, 4700, 15, "sty:jp bow:clipper hul:0 deck:fore fcl:0.38 stern:round lwl:115.3 bwl:10.4 cb:0.533 hgt:6.2 eng:turb shp:50000 fuel:500 units:1 rud:1 fun:2 mc:127 mk:2 enc:1 dp:0 gf:1 gm:0 ga:2 rnd:150 mb:0 lb:2 ts:610 tn:3 tm:3 rl:1 tp:mid dct:d dc:18 rack:0 thr:2 son:1 dir:1 radar:0 spl:0 bulk:13 pump:0 skill:3"),
            S("Le Fantasque", "Le Fantasque, 1935", "France", 1935, 1, 3417, 4.5, 37, 265, 3000, 14, "sty:fr bow:clipper deck:fore fcl:0.4 stern:round lwl:128 bwl:12.2 cb:0.475 hgt:7.4 eng:turb shp:74000 fuel:580 units:1 rud:1 fun:2 mc:139 mk:1 enc:0 dp:0 gf:2 gm:1 ga:2 rnd:200 mb:2 lb:4 ts:550 tn:3 tm:3 tp:mid dct:d dc:28 rack:2 thr:0 son:1 dir:1 radar:0 spl:0 bulk:13 pump:1 skill:2"),
            S("Gnevny", "Gnevny, 1938", "USSR", 1938, 2, 2039, 3.8, 37, 236, 2720, 20, "sty:ru bow:clipper hul:0 deck:fore fcl:0.34 stern:round lwl:110 bwl:10.2 cb:0.46 hgt:6.3 eng:turb shp:48000 fuel:535 units:0 rud:1 fun:2 mc:130 mk:1 enc:0 dp:0 gf:2 gm:0 ga:2 rnd:150 mb:2 lb:2 ts:533 tn:3 tm:2 tp:mid dct:d dc:25 rack:2 thr:0 son:1 dir:1 radar:0 spl:0 bulk:13 pump:0 skill:2"),
            S("Soldati", "Soldati class, 1938", "Italy", 1938, 2, 2460, 4.3, 35, 206, 2200, 20, "sty:it bow:clipper hul:2 deck:fore fcl:0.36 stern:round lwl:103.5 bwl:10.15 cb:0.53 hgt:6.6 eng:turb shp:48000 fuel:517 units:0 rud:1 fun:1 mc:120 mk:2 enc:0 dp:0 gf:1 gm:0 ga:1 rnd:200 mb:0 lb:12 ts:533 tn:3 tm:2 tp:aft dct:d dc:34 rack:0 thr:2 son:1 dir:1 radar:0 spl:0 bulk:12 pump:1 skill:2"),
            S("Tribal", "Tribal, 1938", "UK", 1938, 2, 2560, 3.96, 36, 190, 5700, 15, "sty:uk bow:clipper deck:fore fcl:0.38 stern:round lwl:111.3 bwl:11.1 cb:0.51 hgt:6.6 eng:turb shp:44000 fuel:512 units:0 rud:1 fun:2 mc:120 mk:2 enc:0 dp:0 gf:2 gm:0 ga:2 rnd:250 mb:4 lb:4 ts:533 tn:4 tm:1 tp:aft dct:d dc:20 rack:1 thr:2 son:2 dir:1 radar:0 spl:0 bulk:12 pump:1 skill:2"),
            S("Hunt II", "Hunt, type II, 1940", "UK", 1940, 2, 1605, 3.4, 27, 168, 2100, 20, "sty:uk bow:raked hul:2 deck:long fcl:0.66 stern:flat lwl:83 bwl:9.6 cb:0.55 hgt:5.8 eng:turb shp:19000 fuel:265 units:0 rud:1 fun:1 mc:102 mk:2 enc:0 dp:1 gf:1 gm:0 ga:2 rnd:250 mb:4 lb:2 tm:0 dct:d dc:110 rack:3 thr:2 son:2 dir:1 radar:1 spl:0 bulk:10 pump:1 skill:2"),
            S("Z23", "Type 1936A, 1940", "Germany", 1940, 2, 3605, 4.62, 36, 325, 2600, 19, "sty:de bow:clipper deck:fore fcl:0.37 stern:round lwl:121.9 bwl:12 cb:0.52 hgt:7.5 eng:turb shp:70000 fuel:791 units:1 rud:1 fun:2 mc:150 mk:1 enc:0 dp:0 gf:1 gm:0 ga:3 rnd:120 mb:4 lb:5 ts:533 tn:4 tm:2 tp:mid dct:d dc:30 rack:0 thr:4 son:2 mine:30 dir:1 radar:1 spl:0 bulk:15 pump:1 skill:2"),
            S("Fletcher", "Fletcher, 1942", "USA", 1942, 3, 2965, 4.19, 36.5, 329, 6500, 15, "sty:us deck:flush stern:flat lwl:112.5 bwl:12.04 cb:0.51 hgt:7.1 eng:high shp:60000 fuel:492 units:1 rud:1 fun:2 mc:127 mk:1 enc:1 dp:1 gf:2 gm:1 ga:2 rnd:425 mb:4 lb:6 ts:533 tn:5 tm:2 tp:mid dct:m6 dc:56 rack:2 thr:6 son:2 dir:2 radar:2 spl:13 bulk:14 pump:2 skill:2"),
            S("Akizuki", "Akizuki, 1942", "Japan", 1942, 3, 3700, 4.15, 33, 300, 8300, 18, "sty:jp bow:clipper deck:fore fcl:0.36 stern:round lwl:132 bwl:11.6 cb:0.568 hgt:7.2 eng:turb shp:52000 fuel:1097 units:1 rud:1 fun:1 mc:100 mk:2 enc:1 dp:1 gf:2 gm:0 ga:2 rnd:250 mb:0 lb:4 ts:610 tn:4 tm:1 rl:1 tp:aft dct:d dc:54 rack:2 thr:2 son:2 dir:2 radar:0 spl:0 bulk:15 pump:1 skill:3"),
            S("Gearing", "Gearing, 1945", "USA", 1945, 3, 3520, 4.4, 36.8, 336, 4500, 20, "sty:us deck:flush stern:flat lwl:116.7 bwl:12.5 cb:0.535 hgt:7.4 eng:high shp:60000 fuel:740 units:1 rud:2 fun:2 mc:127 mk:2 enc:1 dp:1 gf:2 gm:0 ga:1 rnd:360 mb:12 lb:11 ts:533 tn:5 tm:2 tp:mid dct:m9 dc:56 rack:2 thr:6 son:3 dir:2 radar:2 spl:13 bulk:15 pump:2 skill:2"),
        };
        public static DestroyerDesign Of(string title) { return Parse(Ships.First(s => s.title == title).set); }

        // ---- speed: the water's own rules (../water/ShipFigures.cs), so that the window and the game agree

        public Shape Under(double t, double T) { var s = new Shape { length = lwl, beam = bwl, draft = T, volume = t / 1.025, middle = .84 + .1 * (cb - .45) / .15, centre = -1 }; s.prismatic = cb * (t / (1.025 * lwl * bwl * T * cb)) / s.middle; s.plane = .18 + .86 * s.prismatic; return s; }
        double Drag(Shape s, double v)
        {
            double wet = 1.7 * s.length * s.draft + s.volume / s.draft, log = Math.Log10(v * s.length / 1.19e-6) - 2, rub = .075 / (log * log);
            return .5 * 1.025 * v * v * wet * (rub * (Sea.Form(s) + Sea.Fittings) + .0006) + s.volume * 1.025 * 9.81 * Sea.Waves(s, v / Math.Sqrt(9.81 * s.length));
        }
        /// <summary>Metres across one propeller. Real ones: 3.25 m on the German boats, about 3.5 on Fletcher.</summary>
        public double Screw(double T) { return Math.Max(1.5, Math.Min(T * .85, .86 * Math.Pow(shp / shafts, .135))); }
        /// <summary>Small, fast propellers tear the water at full power: of their push this share is left. Fitted so that the twelve ships lie as much above as below their real speeds.</summary>
        public const double Grip = .86;
        public double Speed(double t, double T, double horsepower)
        {
            double a = 1, b = 60, wide = Screw(T), disc = shafts * Math.PI / 4 * wide * wide; Shape s = Under(t, T);
            for (int i = 0; i < 30; i++) { double m = (a + b) / 2, v = m * .51444; if (Sea.Thrust(horsepower * .7457 * Grip, v, disc, 1.025) > Drag(s, v)) a = m; else b = m; } return a;
        }
        /// <summary>Horsepower for this speed.</summary>
        public double Power(double t, double T, double knots) { double a = 0, b = 400000; for (int i = 0; i < 30; i++) { double m = (a + b) / 2; if (Speed(t, T, m) < knots) a = m; else b = m; } return b; }

        /// <summary>Sea miles at this speed with 92 % of her oil, half of it gone on average; what runs beside the screws takes 1.4 % of the full power.</summary>
        public double Range(DestroyerFigures r, double knots) { double half = fuel / 2; return knots * 1000 * fuel * .92 / (EngineOf(eng)[1] * (Power(r.t - half, r.T - half / (1.025 * lwl * bwl * .75), knots) + .014 * shp)); }

        class Mass { public string what; public double t, up; public bool high; public Mass(string what, double t, double up, bool high = false) { this.what = what; this.t = t; this.up = up; this.high = high; } }

        public DestroyerFigures Figures()
        {
            var r = new DestroyerFigures(); double[] E = EngineOf(eng), tor = Torpedo(ts); DestroyerPlan p = r.plan = new DestroyerPlan(this); double D = hgt; var all = new List<Mass>();
            int mounts = gf + gm + ga, tubes = tn * tm, shots = tubes * (1 + rl); double one = Mount(mc, mk, enc > 0, dp > 0);
            // the hull: fitted to the twelve, see tests/RuleTests.cs. A forecastle is a deck more over part of her
            double step = deck == "flush" ? 0 : DestroyerPlan.Step * fcl, steel = .104 * new[] { .86, 1, 1.16 }[hul] * Math.Pow(lwl * bwl * (D + step * .8), 1) * (1 + (bulk - 13) * .006) * (.55 + .45 * Math.Pow(lwl / D / 15.5, .8)), house = p.houses * .11; r.hull = steel + house;
            all.Add(new Mass("the hull", steel, .6 * (D + step * .5))); all.Add(new Mass("bridge and deckhouses", house, p.housesUp, true));
            r.machinery = shp * E[0] * Math.Pow(shp / 50000, -.1) * (units > 0 ? 1.04 : 1); double pipes = .035 * r.machinery; all.Add(new Mass("the machinery", r.machinery - pipes, .53 * D)); all.Add(new Mass("the funnels", pipes, D + 4.5, true));
            foreach (DeckItem g in p.items.Where(i => i.kind == "gun")) { all.Add(new Mass(g.raised ? "the guns that stand raised" : "the main guns", one, g.foot + 1.5 * mc / 127, true)); r.guns += one; }
            double rounds = mounts * mk * rnd * Shell(mc) * 1.55 / 1000, lights = mb * 2.6 + lb * .8, shells = mb * .9 + lb * .25; all.Add(new Mass("the shells", rounds + shells, .33 * D)); all.Add(new Mass("the light guns", lights, D + 3.8, true)); r.guns += rounds + lights + shells;
            double mount = tm * (2.2 + 1.35 * tn * ts / 533), fish = shots * tor[0]; all.Add(new Mass("the torpedoes", mount + fish + (rl > 0 ? 2.5 * tm : 0), D + (rl > 0 ? 1.1 : 1.2), true)); r.torpedoes = mount + fish + (rl > 0 ? 2.5 * tm : 0);
            DepthCharge dcs = Antisub.Of(dct); double asw = dc * dcs.t * .55 + rack * Antisub.RackT + thr * Antisub.ThrowerT + mine * 1.0; all.Add(new Mass(mine > 20 ? "mines and depth charges" : "the depth charges", asw, D + .8, true)); all.Add(new Mass("depth charges below", dc * dcs.t * .45, .5 * D)); all.Add(new Mass("the hedgehogs", hh * Antisub.HedgehogT, D + 2.6, true)); all.Add(new Mass("the sonar", Antisub.Sonars[son].t, .25 * D));
            r.antisub = asw + dc * dcs.t * .45 + hh * Antisub.HedgehogT + Antisub.Sonars[son].t; r.sensors = new[] { .6, 4, 15 }[dir] + new[] { 0, 1.6, 3.4 }[radar] + 3; all.Add(new Mass("directors and radar", r.sensors, p.bridgeTop + 1.5, true));
            double st = 7.85e-3; r.plates = st * spl * (.38 * lwl * (2 * 3 + .9 * bwl) + 90); all.Add(new Mass("the splinter plates", r.plates, D * .92 + .3, true));
            // people: from what they serve
            r.crew = (int)Nearest(1.15 * (22 + .024 * Math.Pow(lwl * bwl * D, .95) * .45 + mounts * (enc > 0 && dp > 0 ? 9 : 7) * (mk > 1 ? 1.45 : 1) + 3.2 * mb + 2 * lb + 3 * tm + .0008 * shp + .1 * dc + 4 * thr * .5 + 5 * son + 8 * radar + 5 * dir)); r.people = r.crew * .22 + 18 + shp * .0005; all.Add(new Mass("people and stores", r.people, .75 * D)); all.Add(new Mass("the fuel", fuel, .27 * D)); r.fuel = fuel;
            double dry = all.Sum(m => m.t); r.ballast = dry * ball / 100; all.Add(new Mass("ballast", r.ballast, .25)); double t = r.t = dry + r.ballast; r.T = t / (1.025 * lwl * bwl * cb); r.light = t - .8 * fuel - .5 * rounds;
            r.kg = all.Sum(m => m.t * m.up) / t; double bm = .052 * bwl * bwl / (r.T * cb); r.gm = .53 * r.T + bm - r.kg; r.worst = all.Where(m => m.high).GroupBy(m => m.what).Select(g => new KeyValuePair<string, double>(g.Key, g.Sum(m => m.t * (m.up - r.kg)) / t)).OrderByDescending(g => g.Value).Take(2).ToList();
            // with the oil burnt she floats higher and the low weight is gone
            double kgL = (r.kg * t - .8 * fuel * .27 * D - .5 * rounds * .33 * D) / r.light, TL = r.T * (.25 + .75 * r.light / t); r.gmLight = .53 * TL + .052 * bwl * bwl / (TL * cb * (r.light / t) * (r.T / TL)) - kgL;
            r.free = D - r.T; r.bowFree = p.Deck(lwl / 2 - 1) - r.T;
            r.kn = Speed(t, r.T, shp); r.trial = Speed(r.light, TL, shp); r.range = Range(r, 15);
            r.turn = Nearest(lwl * (rud > 1 ? 4.6 : 5.6) * (1 + (lwl / bwl - 9.4) * .05) / 10) * 10; double v0 = r.kn * .5144 * .62; r.lean = Lean(v0 * v0 / (9.81 * r.turn / 2) * Math.Max(.3, r.kg - .53 * r.T), r.gm, bm);
            r.plant = shp * E[2] * (units > 0 ? 1.1 : 1) / (bwl * .92); r.room = p.room; r.need = p.need;
            r.space = Math.Max(.5, (lwl * bwl * .74 * (D / 2.5) - r.plant * bwl * 2.3 - mounts * mk * rnd * .016 - fuel * .45 + (deck == "flush" ? 0 : lwl * bwl * .6 * fcl) + p.houses * .25 - 120) / r.crew); r.ease = Clamp(.55 + .45 * r.space / 5.5, .6, 1.1); r.eff = new[] { 0, .8, 1, 1.15 }[skill] * r.ease;
            r.mounts = mounts; r.barrels = mounts * mk; r.tubes = tubes; r.shots = shots; double rate = Rate(mc, enc > 0, dp > 0) * new[] { .7, .9, 1 }[dir] * r.eff; int broadside = (gmp == "side" ? mounts - 1 : mounts) * mk;
            r.broad = broadside * Shell(mc) * rate; r.salvo = (tp == "side" ? tubes / 2 : tubes) * tor[2]; r.flak = (dp > 0 ? r.barrels * Shell(mc) * rate * new[] { .25, .5, 1 }[dir] : 0) + (mb * 110 + lb * 50) * r.eff;
            r.pattern = dc == 0 ? 0 : Math.Min(dc, rack * 3 + thr + (rack > 0 ? 1 : 0)); r.attacks = r.pattern > 0 ? dc / r.pattern : 0; r.chance = Antisub.Chance(r.pattern, dcs, hh, son); r.warn = new[] { 4, 16, 20 }[radar];
            r.bat = mb + lb > 0 ? (int)Clamp(Nearest((mb + lb / 2.0) / 5) + 1, 2, 8) : 0; r.parts = 1 + mounts + tm + r.bat + (rack > 0 ? 1 : 0) + (thr > 0 ? 1 : 0) + hh;
            r.holds = Nearest(bwl * D * D * new[] { .86, 1, 1.16 }[hul] * 1.1 / 10) * 10;
            r.hp = Nearest((3.2 * r.hull + 1.5 * r.plates) / 50) * 50;
            r.cost = Nearest((r.hull * 3.4 + r.plates * 7 + r.machinery * 22 * (units > 0 ? 1.2 : 1) * (eng == "high" ? 1.15 : 1) + (r.guns + r.torpedoes + r.antisub) * 18 + r.sensors * 90 + r.crew * new[] { 0, .5, 1, 3 }[skill]) / 100) * 1e3; return r;
        }

        /// <summary>Most degrees of lean in a hard turn, as in ShipDesign.cs. 60: she rolls over.</summary>
        static double Lean(double pull, double gm, double bm) { if (gm <= 0) return 60; double a = 0, b = Math.Tan(Math.PI / 3); for (int i = 0; i < 40; i++) { double t = (a + b) / 2; if (t * gm + .5 * bm * t * t * t < pull) a = t; else b = t; } return Math.Atan(a) * 180 / Math.PI; }

        double Pair(DestroyerFigures r) { DeckItem g = r.plan.items.FirstOrDefault(i => i.kind == "gun" && i.x != 0); return g == null ? 0 : g.w + Math.Max(g.w, g.l) + 1; }
        static double Up(double v) { return Math.Ceiling(v * 10) / 10; }
        static string S(double v) { return v.ToString("0.#", Plain); }
        static string M1(double v) { return v.ToString("0.0", Plain) + " m"; }

        /// <summary>Everything that is wrong with her, each with ways to put it right.</summary>
        public List<DestroyerFault> Faults(DestroyerFigures r)
        {
            var o = new List<DestroyerFault>(); Func<string, string, DestroyerFault> bad = (tab, text) => { var f = new DestroyerFault { tab = tab, text = text }; o.Add(f); return f; };
            if (r.need > r.room + .01)
            {
                double l = Math.Ceiling(lwl * (1 + (r.need - r.room) / lwl * 1.45)); bad("hull", "No room along the deck: funnels, torpedo tubes and guns need " + M1(r.need - r.room) + " more").Cure(l <= 160, "Hull " + S(l) + " m long", "lwl", l).Cure(tm > 1, "One set of tubes less", "tm", tp == "side" ? tm - 2 : tm - 1).Cure(fun > 1, "One funnel less", "fun", fun - 1).Cure(gm > 0 && gmp == "line", "No gun in the middle", "gm", 0).Cure(ga > 1, "One gun less aft", "ga", ga - 1).Cure(gf > 1, "One gun less ahead", "gf", 1);
            }
            double least = Math.Min(r.gm, r.gmLight);
            if (least < .45)
            {
                double b = Math.Min(18, Up(bwl * Math.Sqrt(1 + (.6 - least) * .95 / (.052 * bwl * bwl / (r.T * cb))))); bad("hull", "Top-heavy" + (r.gm < .45 ? ": she would roll over in a turn" : ": with her oil burnt she could roll over") + ". Most of it comes from " + r.worst[0].Key).Cure(b > bwl, "Beam " + S(b) + " m", "bwl", b).Cure(ball < 6, "6 % ballast", "ball", 6).Cure(rl > 0, "No spare torpedoes", "rl", 0).Cure(ga > 1, "One gun less aft", "ga", ga - 1).Cure(gf > 1, "One gun less ahead", "gf", 1).Cure(dir > 1, "A simple director", "dir", 1).Cure(hgt - r.T > 2.6, "Half a metre less height", "hgt", Nearest(hgt * 10 - 5) / 10);
            }
            if (r.free < 1.6) bad("hull", "The deck is " + (r.free < 0 ? "under water" : "only " + M1(r.free) + " above the water")).Cure(true, S(Up(hgt + 1.9 - r.free)) + " m high", "hgt", Up(hgt + 1.9 - r.free)).Cure(fuel > 300, "A third less oil", "fuel", Nearest(fuel / 15) * 10).Cure(cb < .58, "A fuller hull", "cb", Nearest(cb * 100 + 4) / 100).Cure(ball > 0, "No ballast", "ball", 0);
            if (r.T > 6) bad("hull", "Too heavy: she lies " + M1(r.T) + " deep, 6 at most").Cure(lwl < 155, "Hull " + S(Math.Min(160, Math.Ceiling(lwl * r.T / 5.6))) + " m long", "lwl", Math.Min(160, Math.Ceiling(lwl * r.T / 5.6))).Cure(fuel > 300, "A third less oil", "fuel", Nearest(fuel / 15) * 10).Cure(shp > 30000, "Two thirds of the power", "shp", Nearest(shp / 1500) * 1000);
            if (gmp == "side" && gm > 0 && Pair(r) > bwl) bad("guns", "Two mounts side by side are wider than her deck").Cure(true, "On the middle line", "gmp", "line").Cure(mk > 1, "One barrel in each", "mk", 1);
            DeckItem boxed = r.need > r.room + .01 ? null : r.plan.Boxed; if (boxed != null)
            {
                DestroyerFault f = bad("guns", "Main gun " + (boxed.n + 1) + " can't turn: too much stands around it"); Action<bool, string, string, object> offer = (when, title, key, value) => { if (when && Copy(x => x.Put(key, Convert.ToString(value, CultureInfo.InvariantCulture))).Figures().plan.Boxed == null) f.Cure(true, title, key, value); };      // only what really helps
                offer(deck == "fore", "A longer forecastle", "fcl", Math.Min(.46, Nearest(fcl * 100 + 8) / 100)); offer(deck != "flush", "One deck from bow to stern", "deck", "flush"); offer(gm > 0, "No gun in the middle", "gm", 0); offer(ga > 1, "One gun less aft", "ga", ga - 1); offer(gf > 1, "One gun less ahead", "gf", gf - 1);
                offer(fun > 1, "One funnel less", "fun", fun - 1); offer(mk > 1, "One barrel in each", "mk", 1); if (f.cures.Count == 0) f.Cure(mc > 100, "100 mm guns", "mc", 100).Cure(ga > 0, "No guns aft", "ga", 0).Cure(gm > 0, "No gun in the middle", "gm", 0).Cure(true, "Hull " + S(Math.Min(160, Math.Ceiling(lwl * 1.1))) + " m long", "lwl", Math.Min(160, Math.Ceiling(lwl * 1.1)));
            }
            double most = .46 * lwl, hp = Math.Floor(shp * most / r.plant / 1000) * 1000; if (r.plant > most) bad("mach", "The machinery takes " + S(r.plant) + " m of the hull, " + S(most) + " at most").Cure(hp >= 3000, hp.ToString("#,0", Plain) + " horsepower", "shp", hp).Cure(units > 0, "Boilers together", "units", 0).Cure(eng != "high", "High-pressure turbines", "eng", "high");
            double oil = .62 * lwl * bwl * cb * r.T * .52; if (fuel > oil) bad("mach", "Too much oil: her tanks hold " + S(Math.Floor(oil)) + " t").Cure(true, S(Math.Floor(oil / 10) * 10) + " t", "fuel", Math.Floor(oil / 10) * 10);
            if (lwl / bwl > 12.5) bad("hull", "Too slender: a hull this long would break in a sea").Cure(true, "Beam " + S(Up(lwl / 12)) + " m", "bwl", Up(lwl / 12)); if (lwl / hgt > 19.5) bad("hull", "Too shallow: a hull this long would break in a sea").Cure(true, S(Up(lwl / 19)) + " m high", "hgt", Up(lwl / 19));
            double wide = r.plan.tubeWide; if (tm > 0 && wide > bwl * .96) bad("torp", "The torpedo tubes are wider than her deck").Cure(tn > 2, tn - 1 + " in each set", "tn", tn - 1);
            if (r.space < 2.2) bad("prot", "Her crew of " + r.crew + " has no room to live").Cure(true, "Half a metre more height", "hgt", Nearest(hgt * 10 + 5) / 10).Cure(mb + lb > 4, "Half the light guns", "lb", lb / 2).Cure(shp > 20000, "Less power", "shp", Nearest(shp / 1250) * 1000);
            double charges = 30 * rack + 12 * thr + 10; if (dc > charges) bad("sub", "No place for " + dc + " depth charges: racks, throwers and the store below hold " + charges).Cure(true, charges + " depth charges", "dc", charges).Cure(rack < 3, "One rack more", "rack", rack + 1);
            return o;
        }
    }
}
