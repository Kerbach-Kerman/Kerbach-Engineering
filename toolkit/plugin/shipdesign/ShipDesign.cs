// A ship as a set of choices: the rules and figures of the mock-up (mockup/ship-rules.js), carried over. tests/rules.sh compares the two, number for number.
// Carriers first. Metres, tonnes, mm of armor, knots, shaft horsepower, millimetres of caliber. What is a guess there is a guess here; docs/research/ship-designer-scope.md lists them.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace KerbachEngineering.Design
{
    /// <summary>A kind of aircraft: span, span when folded, length, height as stowed, loaded weight, deck to roll off (0: only from a catapult). saved: one of the player's own craft.</summary>
    public class Plane { public string key, title; public double span, fold, len, high, t, run; public bool saved; }

    /// <summary>One kind of aircraft on this ship: why it can't be stowed, stand on deck or take off ("" = it can), and how many are where.</summary>
    public class PlaneFit { public Plane t; public int n, below, on, over, wide; public string hangar = "", deck = "", fly = ""; public double spot; }

    /// <summary>A torpedo of 300 kg, or a bomb of 500 kg. at: -1 stern to 1 bow; side: 1 starboard, -1 port.</summary>
    public class ShipHit { public double at; public int side = 1; public bool bomb, pierces; }

    public class ShipFault { public string tab, text; public List<string[]> cures = new List<string[]>(); public ShipFault Cure(bool when, string title, string key, object value) { if (when) cures.Add(new[] { title, key, Convert.ToString(value, CultureInfo.InvariantCulture) }); return this; } }

    public class ShipFigures
    {
        // tonnes at full load
        public double t, hull, armor, machinery, guns, aircraft, fuel, ballast, planes, stores, big;
        // draft, deck over the water, lowest hangar floor over the water, height of the centre of mass over the keel, metacentric height
        public double T, free, floor, kg, gm, kn, turn, lean;
        // flight deck and hangar as left by the big guns; deck beside the island; to roll off
        public double fl, hl, cut, clear, run, liftCap, catCap, area, roomH, roomD, usedH, usedD, plant, mags, range, space, ease, eff, launch, land, warn, hp, cost, broad, flak, ring;
        public int room, air, below, deck, over, able, strike, parts, bat, crew, turrets, torps;
        public List<PlaneFit> group; public List<KeyValuePair<string, double>> worst;
    }

    public partial class ShipDesign
    {
        // ---- the choices, in the order in which they are saved
        public double lwl = 249.9, bwl = 28.3, cb = .607, hgt = 26.2, ball = 0; public string bow = "open";
        public double fl = 262.8, fw = 32.9, ang = 0;
        public int lev = 1; public string sides = "open"; public double hh = 5.3, hl = 199.4, hw = 21.3; public int lc = 2, le = 1; public double lsz = 14.6;
        public string side = "star", fun = "island", sty = "us"; public double il = 30; public int radar = 1;
        public double belt = 102, fd = 0, hdk = 64, mdk = 38, tb = 19; public int lay = 4, bulk = 20, pump = 1, skill = 2;
        public string eng = "turb"; public double shp = 150000; public int shafts = 4, units = 1; public double range = 20000;
        public double hc = 127; public int h1 = 4, h2 = 4; public string h2p = "isl"; public int mb = 32, lb = 46;
        public double bc = 0; public int bt = 2, bi = 0, bo = 0, bs = 0;
        public string cat = "hyd"; public int nc = 1, wires = 12, barr = 1, park = 1;
        public int pbi = 0, psw = 0, psf = 0, pbf = 55, ptb = 36, ptw = 0, pjt = 0, phj = 0; public double str = 10;
        /// <summary>Saved craft: name;span;height;length;tonnes;how many, one after another with a comma between.</summary>
        public string craft = "";
        /// <summary>Heavy guns against aircraft, single and twin mounts: 0 open, 1 in a closed house. No part of the ship's own figures: a house is heavier and leaves less for shells (CarrierPlan).</summary>
        public int e1 = 0, e2 = 1;
        /// <summary>Lifts at the deck's edge: 0 stick out from it on brackets, 1 lie within the deck, their outer side flush with its edge.</summary>
        public int lf = 0;

        // her heavy guns as the gun designer's mounts: CarrierPlan makes them, the builder leaves room for them
        const int Least = 100, Most = 150;                      // mm, the gun designer's limits for ships. Other calibers stay shapes
        public int Mm { get { return (int)Math.Round(hc); } }
        public bool Fires { get { return Mm >= Least && Mm <= Most; } }
        /// <summary>Length of a heavy gun's barrel in calibers, after the guns that such carriers had: American L/38, in closed single mounts L/54 (Midway, Forrestal); British 114 mm L/45; Japanese 127 mm L/40 and 100 mm L/65; the others ESTIMATE.
        /// Lexington's real ones were L/25, shorter than the gun designer makes them: she gets L/38.</summary>
        public int Calibers(bool twin) { return sty == "us" ? twin || e1 == 0 ? 38 : 54 : sty == "jp" ? Mm < 105 ? 65 : 40 : sty == "de" ? 65 : 45; }
        /// <summary>Metres from the middle of a heavy mount to the far corner of its house or shield.</summary>
        public float Swing(bool twin) { return (float)hc / 127 * ((twin ? e2 : e1) > 0 ? twin ? 3.52f : 2.9f : twin ? 2.6f : 2.2f); }

        static readonly FieldInfo[] Fields = typeof(ShipDesign).GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => f.FieldType == typeof(string) || f.FieldType == typeof(double) || f.FieldType == typeof(int)).ToArray();
        static readonly Dictionary<string, FieldInfo> Named = Fields.ToDictionary(f => f.Name);
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public static bool Knows(string key) { return Named.ContainsKey(key); }
        public string Get(string key) { FieldInfo f; if (!Named.TryGetValue(key, out f)) return ""; object v = f.GetValue(this); return v is double ? ((double)v).ToString("0.###", Plain) : Convert.ToString(v, Plain); }
        public double N(string key) { return Convert.ToDouble(Named[key].GetValue(this), Plain); }
        public void Put(string key, string value)
        {
            if (key == "group") { Fewer(value); return; }
            FieldInfo f; if (!Named.TryGetValue(key, out f)) return; double n;
            if (f.FieldType == typeof(string)) { f.SetValue(this, value ?? ""); return; }
            if (!double.TryParse(value, NumberStyles.Float, Plain, out n) || double.IsNaN(n) || double.IsInfinity(n)) return;
            if (f.FieldType == typeof(int)) f.SetValue(this, (int)Math.Round(n)); else f.SetValue(this, n);
        }
        // every kind of aircraft fewer by this share
        void Fewer(string share)
        {
            double v; if (!double.TryParse(share, NumberStyles.Float, Plain, out v)) return;
            foreach (Plane p in Types) Named[p.key].SetValue(this, (int)Math.Floor((int)Named[p.key].GetValue(this) * v));
            Saved(Saved().Select(c => new KeyValuePair<Plane, int>(c.Key, (int)Math.Floor(c.Value * v))));
        }

        public static ShipDesign Parse(string text)
        {
            var d = new ShipDesign();
            foreach (string word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int i = word.IndexOf(':'); if (i > 0) d.Put(word.Substring(0, i), word.Substring(i + 1).Replace('_', ' ')); }
            d.Tidy(); return d;
        }
        public override string ToString() { var s = new StringBuilder(); foreach (FieldInfo f in Fields) { if (s.Length > 0) s.Append(' '); s.Append(f.Name).Append(':').Append(Get(f.Name).Replace(' ', '_')); } return s.ToString(); }
        public ShipDesign Copy(Action<ShipDesign> with = null) { var d = (ShipDesign)MemberwiseClone(); if (with != null) { with(d); d.Tidy(); } return d; }

        /// <summary>Makes any set of choices possible: no broken measure, and nothing that needs something which isn't there.</summary>
        public void Tidy()
        {
            lwl = Clamp(lwl, 60, 330); bwl = Clamp(bwl, 8, 45); cb = Clamp(cb, .4, .75); hgt = Clamp(hgt, 8, 40); ball = Clamp(ball, 0, 20); fl = Clamp(fl, 60, 380); fw = Clamp(fw, 10, 90); ang = Clamp(ang, 0, 12); hh = Clamp(hh, 3, 9); hl = Clamp(hl, 15, 300); hw = Clamp(hw, 6, 44);
            lsz = Clamp(lsz, 6, 26); il = Clamp(il, 4, 60); belt = Clamp(belt, 0, 500); fd = Clamp(fd, 0, 200); hdk = Clamp(hdk, 0, 200); mdk = Clamp(mdk, 0, 300); tb = Clamp(tb, 0, 120); shp = Clamp(shp, 1000, 320000); range = Clamp(range, 1000, 30000); hc = Clamp(hc, 76, 133); str = Clamp(str, 0, 30);
            if (bc != 0) bc = Clamp(bc, 127, 460); lev = In(lev, 1, 2); lc = In(lc, 0, 4); le = In(le, 0, 4); radar = In(radar, 0, 2); lay = In(lay, 0, 5); bulk = In(bulk, 4, 32); pump = In(pump, 0, 2); skill = In(skill, 1, 3); shafts = In(shafts, 1, 4); units = In(units, 0, 1);
            h1 = In(h1, 0, 24); h2 = In(h2, 0, 16); e1 = In(e1, 0, 1); e2 = In(e2, 0, 1); lf = In(lf, 0, 1); mb = In(mb, 0, 200); lb = In(lb, 0, 200); bt = In(bt, 1, 3); bi = In(bi, 0, 4); bo = In(bo, 0, 3); bs = In(bs, 0, 12); nc = In(nc, 0, 4); wires = In(wires, 0, 18); barr = In(barr, 0, 1); park = In(park, 0, 1);
            bow = One(bow, "open", "closed"); sides = One(sides, "open", "closed"); side = One(side, "star", "port", "none"); fun = One(fun, "island", "side", "apart"); sty = One(sty, Styles.Select(x => x.key).ToArray()); eng = One(eng, "turb", "recip", "high"); h2p = One(h2p, "edge", "isl"); cat = One(cat, "none", "hyd", "steam");
            foreach (Plane p in Types) Named[p.key].SetValue(this, In((int)Named[p.key].GetValue(this), 0, 200));
            if (cat == "none") nc = 0; else if (nc == 0) nc = 1;
            if (lc + le < 1) lc = 1;
            if (bc == 0) bi = bo = bs = 0;
            if (side == "none") { h2p = "edge"; radar = 0; fun = "side"; }
        }
        static int In(int v, int least, int most) { return Math.Min(most, Math.Max(least, v)); }
        static double Clamp(double v, double least, double most) { return Math.Min(most, Math.Max(least, v)); }
        static string One(string v, params string[] of) { return Array.IndexOf(of, v) < 0 ? of[0] : v; }
        static double Nearest(double v) { return Math.Floor(v + .5); }                       // as JavaScript rounds

        // ---- tables, as in the mock-up
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };
        // tonnes and m2 of floor for each horsepower, kg of fuel for each horsepower and hour
        public static double[] EngineOf(string id) { return id == "recip" ? new[] { .11, .05, .55 } : id == "high" ? new[] { .021, .011, .36 } : new[] { .026, .0125, .40 }; }
        // sizes rounded from memory after real types, ESTIMATE
        public static readonly Plane[] Types = {
            P("pbi", "Biplane fighter", 9.1, 9.1, 6.2, 2.9, 1.4, 30), P("psw", "Biplane torpedo bomber", 13.9, 5.3, 10.9, 3.8, 3.5, 45), P("psf", "Small fighter", 11.6, 5.5, 8.9, 3.6, 3.3, 55), P("pbf", "Large fighter", 13.1, 4.9, 10.2, 4.1, 5.7, 65),
            P("ptb", "Torpedo bomber", 16.5, 5.8, 12.2, 4.7, 7.7, 75), P("ptw", "Twin-engined fighter", 15.7, 9.8, 13.8, 5.1, 11.7, 100), P("pjt", "Jet fighter", 10.9, 6.9, 16.5, 4.8, 12.3, 0), P("phj", "Heavy jet bomber", 22.1, 15, 22.4, 4.9, 31.7, 0) };
        static Plane P(string key, string title, double span, double fold, double len, double high, double t, double run) { return new Plane { key = key, title = title, span = span, fold = fold, len = len, high = high, t = t, run = run }; }

        /// <summary>The island's look, country by country; after: the ships or designs it follows. "ours" marks what no source shows and we made up.</summary>
        public class Style { public string key, title, country, after, ours; }
        static Style L(string key, string title, string country, string after, string ours) { return new Style { key = key, title = title, country = country, after = after, ours = ours }; }
        public static readonly Style[] Styles = {
            L("us", "American", "USA", "Essex, 1942", ""), L("uk", "British", "UK", "Illustrious, 1940", ""), L("jp", "Japanese", "Japan", "Taiho, 1944", ""), L("de", "German", "Germany", "Graf Zeppelin, launched 1938, never finished", "the sizes of its parts"),
            L("fr", "French", "France", "Béarn, 1927, and the Joffre design", "how the two are put together"), L("ru", "Russian", "USSR", "Chapayev-class cruisers, which the unbuilt Project 71 carrier was to follow", "most of it: no source we found shows that island"), L("it", "Italian", "Italy", "Aquila, never finished", "the walks round the tower and the sizes") };
        public static Style StyleOf(string key) { return Styles.FirstOrDefault(s => s.key == key) ?? Styles[0]; }

        public class Ready { public string title, country, set; public int year, era; public double[] real; }
        static Ready S(string title, string country, int year, int era, string set, params double[] real) { return new Ready { title = title, country = country, year = year, era = era, set = set, real = real }; }
        const string Base = "bow:open fd:0 ang:0 lev:1 sides:open hh:5.3 lc:2 le:0 side:star il:30 fun:island sty:us radar:1 belt:0 hdk:0 mdk:0 tb:0 lay:0 bulk:14 pump:1 skill:2 eng:turb shafts:4 units:0 range:10000 hc:127 h1:0 h2:0 mb:0 lb:0 cat:none nc:0 wires:9 barr:1 park:1 lsz:14 pbf:0 ptb:0 str:10 h2p:edge ";
        /// <summary>Real carriers. real: weight, draft, knots, crew, range at 15 knots; sources in docs/research/carrier-figures.md.</summary>
        public static readonly Ready[] Ships = {
            S("Casablanca", "USA", 1943, 3, Base + "il:12 fun:side bulk:10 eng:recip shafts:2 units:1 range:10240 h1:1 mb:16 lb:20 cat:hyd nc:1 lsz:13 psf:16 ptb:11 lwl:149.4 bwl:19.9 cb:0.576 hgt:18.1 fl:144.5 fw:24.4 hl:78 hw:17.1 shp:9000", 11077, 6.32, 19, 910, 10240),
            S("Independence", "USA", 1943, 3, Base + "il:12 fun:side belt:127 mdk:51 units:1 range:13000 mb:26 lb:16 cat:hyd nc:1 wires:8 lsz:13.4 pbf:24 ptb:9 lwl:182.9 bwl:21.8 cb:0.488 hgt:21.2 fl:169.2 fw:22.3 hl:78.6 hw:16.7 shp:100000", 14751, 7.39, 31.5, 1461, 13000),
            S("Ark Royal", "UK", 1938, 2, Base + "sty:uk bow:closed lev:2 sides:closed hh:4.9 lc:3 belt:114 mdk:89 tb:38 lay:3 bulk:16 skill:1 shafts:3 range:9500 hc:114 h2:8 mb:32 lb:32 cat:hyd nc:2 wires:8 park:0 lsz:13.7 psw:36 psf:24 lwl:219.9 bwl:28.9 cb:0.51 hgt:28.9 fl:243.8 fw:28.9 hl:160 hw:18.3 shp:102000", 28164, 8.47, 31, 1580, 7600),
            S("Yorktown", "USA", 1937, 1, Base + "lc:3 radar:0 belt:102 mdk:38 tb:19 lay:3 bulk:16 range:12500 h1:8 mb:16 lb:24 cat:hyd nc:3 lsz:14.6 psf:67 ptb:23 lwl:234.7 bwl:25.4 cb:0.539 hgt:24.9 fl:244.6 fw:29.9 hl:166.4 hw:19.2 shp:120000", 25900, 7.9, 32.5, 2217, 12500),
            S("Illustrious", "UK", 1940, 2, Base + "sty:uk bow:closed fd:76 sides:closed hh:4.9 belt:114 hdk:51 tb:38 lay:3 bulk:16 shafts:3 range:9000 hc:114 h2:8 mb:48 cat:hyd nc:1 wires:6 park:0 lsz:13.7 psw:24 psf:12 lwl:216.4 bwl:29.2 cb:0.517 hgt:20.9 fl:229.5 fw:29 hl:139 hw:18.9 shp:111000", 29465, 8.8, 30, 1299, 10700),
            S("Shōkaku", "Japan", 1941, 2, Base + "sty:jp lev:2 sides:closed hh:4.8 lc:3 il:14 fun:side radar:0 belt:46 mdk:90 tb:50 lay:3 bulk:18 range:13000 h2:8 lb:36 wires:10 park:0 lsz:13 psf:45 ptb:27 lwl:250 bwl:26 cb:0.543 hgt:23.7 fl:242.2 fw:29 hl:175 hw:20 shp:160000 e2:0", 32105, 8.87, 34.5, 1660, 9700),
            S("Essex", "USA", 1942, 3, Base + "le:1 belt:102 hdk:64 mdk:38 tb:19 lay:4 bulk:20 units:1 range:20000 h1:4 h2:4 mb:32 lb:46 cat:hyd nc:1 wires:12 lsz:14.6 pbf:55 ptb:36 h2p:isl lwl:249.9 bwl:28.3 cb:0.607 hgt:26.2 fl:262.8 fw:32.9 hl:199.4 hw:21.3 shp:150000", 36960, 8.4, 33, 2631, 20000),
            S("Lexington", "USA", 1927, 1, Base + "bow:closed sides:closed hh:6.1 il:50 fun:apart radar:0 belt:150 mdk:51 tb:19 lay:4 bulk:16 range:8000 h1:12 lb:8 cat:hyd nc:1 wires:8 barr:0 lsz:13.7 pbi:42 psw:36 bc:203 bi:4 lwl:259.1 bwl:32.1 cb:0.55 hgt:26.7 fl:264 fw:32.3 hl:181 hw:22.6 shp:180000", 43746, 9.3, 33.25, 2791, 10000),
            S("Shinano", "Japan", 1944, 3, Base + "sty:jp bow:closed fd:75 sides:closed hh:5 belt:300 mdk:190 tb:75 lay:3 bulk:16 pump:0 skill:1 range:14000 h2:8 lb:105 wires:15 park:0 lsz:14.5 psf:20 pbf:27 lwl:256 bwl:36.3 cb:0.709 hgt:24 fl:256 fw:40 hl:163.4 hw:29 shp:150000 e2:0", 73000, 10.8, 28, 2400, 10000),
            S("Midway", "USA", 1945, 3, Base + "fd:89 le:1 belt:185 hdk:51 mdk:51 tb:38 lay:5 bulk:24 units:1 range:15000 h1:18 mb:84 lb:28 cat:hyd nc:2 wires:12 lsz:17 pbf:97 ptb:33 lwl:274.6 bwl:34.4 cb:0.6 hgt:26.3 fl:281.6 fw:34.4 hl:210.9 hw:28.9 shp:212000 e1:1", 60963, 10.5, 33, 4104, 15000),
            S("Forrestal", "USA", 1955, 4, Base + "bow:closed fd:45 ang:10.5 hh:7.6 lc:0 le:4 il:36 radar:2 belt:150 hdk:37 mdk:37 tb:76 lay:5 bulk:28 eng:high units:1 range:12000 h1:8 cat:steam nc:4 wires:6 lsz:19 pjt:76 phj:8 lwl:301.7 bwl:39.4 cb:0.62 hgt:29.6 fl:310.2 fw:73 hl:225.5 hw:30.8 shp:280000 e1:1", 82300, 10.9, 34, 4378, 12000),
        };
        public static ShipDesign Of(string title) { return Parse(Ships.First(s => s.title == title).set); }

        // ---- aircraft
        public static Plane Craft(string name, double span, double high, double len, double t) { return new Plane { key = name, title = name, span = span, fold = span, len = len, high = high, t = t, run = Nearest(35 + 4 * t), saved = true }; }
        /// <summary>A guess from its size; in KSP the parts are added up.</summary>
        public static double Guess(double span, double len) { return Nearest(.0105 * Math.Pow(span * len, 1.25) * 10) / 10; }
        public List<KeyValuePair<Plane, int>> Saved()
        {
            var all = new List<KeyValuePair<Plane, int>>();
            foreach (string one in craft.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] w = one.Split(';'); double span, high, len, t; int n; if (w.Length != 6) continue;
                if (double.TryParse(w[1], NumberStyles.Float, Plain, out span) && double.TryParse(w[2], NumberStyles.Float, Plain, out high) && double.TryParse(w[3], NumberStyles.Float, Plain, out len) && double.TryParse(w[4], NumberStyles.Float, Plain, out t) && int.TryParse(w[5], out n)
                    && span > 0 && high > 0 && len > 0 && t > 0 && span < 200 && high < 200 && len < 200) all.Add(new KeyValuePair<Plane, int>(Craft(w[0], span, high, len, t), In(n, 0, 200)));
            }
            return all;
        }
        public void Saved(IEnumerable<KeyValuePair<Plane, int>> all)
        {
            // what the saved line uses itself can't stand in a name
            craft = string.Join(",", all.Select(c => string.Join(";", new[] { new string(c.Key.title.Where(x => ";,:=_{}".IndexOf(x) < 0).ToArray()), c.Key.span.ToString("0.##", Plain), c.Key.high.ToString("0.##", Plain), c.Key.len.ToString("0.##", Plain), c.Key.t.ToString("0.##", Plain), c.Value.ToString(Plain) })).ToArray());
        }
        List<PlaneFit> Fleet() { return Types.Select(p => new PlaneFit { t = p, n = (int)Named[p.key].GetValue(this) }).Concat(Saved().Select(c => new PlaneFit { t = c.Key, n = c.Value })).Where(g => g.n > 0).ToList(); }

        static string M1(double v) { return (Nearest(v * 10) / 10).ToString("0.0", Plain) + " m"; }
        /// <summary>A lift at the deck's edge: its middle (x to starboard, z ahead of her own middle), its width across the ship, its side (1 starboard), and whether it lies within the deck.</summary>
        public class SideLift { public double x, z, wide; public int s; public bool within; }
        /// <summary>Where the edge lifts are. One within the deck takes the nearest place to the usual one that is clear of the other lifts, the island and the guns beside it, catapults and barrier, and has the hangar beneath it. With no such place on either side it sticks out, and Faults says so.</summary>
        public List<SideLift> SideLifts(ShipFigures r)
        {
            double half = r.fl / 2, mid = -r.cut / 2, w = fw / 2, body = ang > 0 ? Math.Min(bwl * 1.05, fw) : fw, l = lsz; int way = side == "port" ? -1 : 1; var o = new List<SideLift>();
            double[][] usual = ang > 0 ? new[] { new[] { .33, 1 }, new[] { -.1, 1 }, new[] { -.42, 1 }, new[] { .44, -1 } } : new[] { new[] { .05, -1 }, new[] { -.35, 1 }, new[] { .35, 1 }, new[] { -.55, -1 } };
            Func<int, double> edge = s => ang > 0 ? s > 0 ? w - 4 : w + 4 : w; var taken = new List<double[]>(); Action<double, double, double, double> take = (x, z, a, b) => taken.Add(new[] { x - a / 2, x + a / 2, z - b / 2, z + b / 2 });
            if (lf > 0)
            {
                foreach (double a in Middle[lc]) take(0, a * half + mid, l * .9, l);
                if (side != "none")
                {
                    double il_ = Math.Min(il, r.fl * .3), at = Math.Min(lwl * .06, half + mid - il_ / 2 - 4), q = bc > 0 ? r.ring / 6 : 0, e = way * (ang > 0 ? w - 4 * way : w); take(e - way * 4, at, 9, il_ + 3);
                    if (h2p == "isl") for (int i = 0; i < h2; i++) take(e - way * 3.6, at + (i % 2 > 0 ? -1 : 1) * (il_ / 2 + 5 + i / 2 * 9 + (bi > 0 ? 26 * q : 0)), 2 * Swing(true), 2 * Swing(true) + 1);
                    for (int i = 0; i < bi; i++) take(e - way * (r.ring * .6 + 1), at + (i % 2 > 0 ? -1 : 1) * (il_ / 2 + 8 * q + i / 2 * 14 * q), r.ring * 1.6, r.ring * 1.6);
                }
                for (int i = 0; i < nc; i++) { double long_ = cat == "steam" ? 76 : 30, lean = i > 1 ? long_ * Math.Sin(ang * Math.PI / 180) * .9 : 0, x = i < 2 ? (nc < 2 ? -.3 : i > 0 ? .34 : -.34) * Math.Min(w, body / 2) : -(body / 2 + (i - 2) * 9 + 2); take(x + lean / 2, (i < 2 ? half * .96 : half * .4) + mid - long_ / 2, lean + 2, long_); }
                if (ang == 0 && barr > 0) foreach (int s in new[] { -1, 1 }) take(s * w * .8, half * .01 + mid, 1, half * .1 + 1);
            }
            for (int i = 0; i < le; i++)
            {
                int s = (int)usual[i][1] * (ang > 0 ? 1 : way); double z = usual[i][0] * half + mid; SideLift got = null;
                if (lf > 0) foreach (int t in new[] { s, -s })
                    {
                        double b = l * .9, x = t * (edge(t) - b / 2), lo = Math.Max((ang > 0 ? t > 0 ? -.5 : -.45 : -.88) * half + mid, -.5 * hl - .03 * lwl) + l / 2 + 1, hi = Math.Min((ang > 0 ? t > 0 ? .45 : .42 : .82) * half + mid, -.5 * hl - .03 * lwl + r.hl) - l / 2 - 1; if (b > 2 * w - 1) break;
                        for (int k = 0; k < 2 * half && got == null; k++) { double p = z + (k % 2 > 0 ? -1 : 1) * ((k + 1) / 2); if (p >= lo && p <= hi && taken.All(q => x + b / 2 + .8 < q[0] || x - b / 2 - .8 > q[1] || p + l / 2 + .8 < q[2] || p - l / 2 - .8 > q[3])) got = new SideLift { x = x, z = p, wide = b, s = t, within = true }; }
                        if (got != null) break;
                    }
                if (got == null) got = new SideLift { x = s * (edge(s) + l * .4), z = z, wide = l * .8, s = s }; o.Add(got); if (lf > 0) take(got.x, got.z, got.wide, l);
            }
            return o;
        }
        /// <summary>Lifts in the middle, for none to four: shares of half the flight deck ahead of its middle.</summary>
        public static readonly double[][] Middle = { new double[0], new[] { 0.0 }, new[] { .46, -.5 }, new[] { .5, .02, -.52 }, new[] { .6, .22, -.18, -.56 } };
        static bool Through(double w, double l, double W, double L) { return w <= W && l <= L || l <= W && w <= L; }
        /// <summary>Can this aircraft be stowed in the hangar, stand on deck, take off? Folded wings count where the type has them; KSP craft don't fold.</summary>
        public void Fits(ShipFigures r, PlaneFit g)
        {
            Plane p = g.t; double w = p.fold, l = p.len, lw = lsz * .9; g.hangar = g.deck = g.fly = "";
            if (p.high > hh - .05) g.hangar = M1(p.high) + " high, the hangar " + M1(hh);
            else if (!Through(w, l, lw, lsz + (le > 0 ? 3 : .4))) g.hangar = (p.fold == p.span ? "" : "folded to ") + M1(w) + " by " + M1(l) + ", too big for lifts of " + M1(lw) + " by " + M1(lsz);
            else if (p.t > r.liftCap) g.hangar = p.t.ToString("0.0", Plain) + " t, the lifts carry " + Nearest(r.liftCap) + " t";
            else if (!Through(w, l, hw - .6, r.hl - .6)) g.hangar = "too big for the hangar floor";
            if (!Through(w, l, fw - 1, r.fl * .5)) g.deck = "too wide for a deck of " + M1(fw); else if (park == 0) g.deck = "aircraft are parked in the hangar only";
            if (p.span > r.clear) g.fly = "its wings are " + M1(p.span) + " wide, the deck has " + M1(r.clear) + " free" + (side == "none" ? "" : " beside the island");
            else if (cat == "none" || r.catCap == 0 || p.t > r.catCap) { if (p.run == 0) g.fly = cat == "none" ? "needs a catapult" : "too heavy for this catapult, which throws " + r.catCap.ToString(Plain) + " t"; else if (p.run > r.run) g.fly = "needs " + p.run.ToString(Plain) + " m to roll off, she has " + Nearest(r.run).ToString(Plain) + " m"; }
            g.spot = (w + .5) * (l + .5); g.wide = g.fly != "" ? 0 : Math.Max(1, Math.Min(3, (int)Math.Floor(r.clear / (p.span + 1))));
        }

        // ---- speed
        static double Coefficient(double kn, double l, double cb) { double f = kn * .5144 / Math.Sqrt(9.81 * l); return Clamp(640 - 1130 * f, 150, 390) * (1 - .7 * (cb - .56)); }
        /// <summary>Knots from weight^(2/3) x knots^3 / c, the navies' own rule of thumb.</summary>
        public double Speed(double t, double horsepower) { double w = Math.Pow(t / 1.016, 2 / 3.0), a = 1, b = 60; for (int i = 0; i < 40; i++) { double m = (a + b) / 2; if (w * m * m * m / Coefficient(m, lwl, cb) > horsepower) b = m; else a = m; } return a; }

        // ---- one big gun mount: 190 t for a twin 203 mm, 1,730 t for a triple 406 mm; ring, armored shaft and magazine are guesses
        public class Mount
        {
            readonly double c, q; readonly int n; public double turret, ring, wall, ammo, hoist, stiff, mag;
            public Mount(double c, int n) { this.c = c; this.n = n; q = c / 203; turret = 190 * Math.Pow(q, 2.7) * Math.Pow(n / 2.0, .85); ring = 5.2 * Math.Pow(q, .95) * new[] { 0, .8, 1, 1.15 }[n]; wall = .9 * c * Clamp((c - 150) / 250, .1, 1); ammo = 24 * q * q * q * n; hoist = .35 * turret; stiff = .25 * turret; mag = 3.2 * Math.Pow(q, 1.2) * n; }
            public double Shaft(double h) { return Math.PI * ring * h * wall * 7.85e-3; }
            public double Box(double b, double T) { return 3.2 * Math.Pow(q, 1.2) * n * (.6 * b + 1.3 * T) * .38 * c * 7.85e-3; }
        }

        class High { public string what; public double t, up; public High(string what, double t, double up) { this.what = what; this.t = t; this.up = up; } }

        public ShipFigures Figures() { ShipFigures r = Run(); r.torps = Survives(r); return r; }

        ShipFigures Run()
        {
            const double st = 7.85e-3; double[] E = EngineOf(eng); var r = new ShipFigures(); double cit = .6 * lwl; Mount M = bc > 0 ? new Mount(bc, bt) : null, C = bc > 0 ? new Mount(bc, 1) : null;
            // what the big guns take away. On the bow: the flight deck ends behind them. Everywhere: shaft and handling rooms go through the hangar or narrow it, magazines fill the hull below
            double pitch = M != null ? 6 + 3 * M.ring : 0, front = bo > 0 ? .86 * lwl / 2 - bo * pitch : 1e9, cut = Clamp(fl / 2 - front, 0, fl - 30), FL = fl - cut;
            double eat = M != null ? 1.3 * M.ring + 3 + .5 * M.mag : 0, wide = C != null ? C.ring * .9 + 1 : 0, mags = M != null ? (bi + bo) * (M.mag + 1.25 * M.ring) + bs * (C.mag * .5) : 0;
            double HL = Math.Max(15, hl - bi * eat - Math.Max(0, hl / 2 - lwl * .03 - front + 4 + bo * (M != null ? M.mag * .5 : 0))), area = Math.Max(60, HL * hw * lev - bs * wide * (C != null ? C.ring + 4 : 0) * 1.1);
            // aircraft: all aboard, fueled and armed
            List<PlaneFit> F = Fleet(); int air = F.Sum(g => g.n); double planes = F.Sum(g => g.n * g.t.t), liftCap = .0046 * Math.Pow(lsz, 3.1), liftT = (lc + le) * 90 * (lsz / 14) * (lsz / 14);
            double big = M != null ? (bi + bo) * (M.turret + M.hoist + M.stiff + M.ammo) + bs * (C.turret * .45 + C.hoist * .5 + C.stiff + C.ammo) : 0;
            Func<int, int, double> mount = (n, b) => n * Math.Pow(b, .85) * 22 * Math.Pow(hc / 127, 3) * 1.9;
            double w1 = mount(h1, 1), w2 = mount(h2, 2), light = mb * 4.2 + lb * 1.1, gear = nc * (cat == "hyd" ? 60 : cat == "steam" ? 330 : 0) + liftT;
            r.machinery = shp * E[0] * (units > 0 ? 1.05 : 1) * (1 + (shafts - 4) * .01);
            double stores = planes * .13 * str; r.aircraft = planes + stores + 250;
            double bay = hl * hw * lev * .2 + 2 * hl * hh * lev * (sides == "closed" ? .2 : .06), isle = side == "none" ? 0 : 60 + il * 14;
            double bare = .1135 * Math.Sqrt(cb) * Math.Pow(lwl * bwl, 1.4) * (.7 + .3 * hgt / (.088 * lwl + 3)) * (1 + (bulk - 16) * .004 + (lay - 3) * .006) + .25 * Math.Max(0, FL * (fw - bwl)) + (bow == "closed" ? .01 : 0) * lwl * bwl;
            double far = range * (1 - Clamp((mags - 30) / (.6 * lwl), 0, .6)), t = bare * 1.6, T = 8, stems = 0, box = 0;
            for (int i = 0; i < 50; i++)
            {
                T = t / (1.025 * lwl * bwl * cb); r.fuel = Math.Pow(t / 1.016, 2 / 3.0) * 3375 / 385 * far / 15 * E[2] * 1.2 / 1000; r.ballast = t * ball / 100;
                stems = M != null ? bi * M.Shaft(Math.Max(4, hgt - .5 * T)) + bo * M.Shaft(Math.Max(4, hgt - .5 * T - 5)) + bs * C.Shaft(5) * .6 : 0; box = M != null ? (bi + bo) * M.Box(bwl, T) + bs * C.Box(bwl, T) * .25 : 0;
                r.armor = st * (FL * Math.Min(fw, 40) * .4 * fd + 2 * cit * 4.5 * belt + cit * bwl * (.85 * hdk + .8 * mdk)) + st * 2 * cit * 10 * tb;
                r.hull = bare + bay + isle; r.guns = big + stems + box + w1 + w2 + light + gear; t = r.hull + r.armor + r.machinery + r.guns + r.aircraft + r.fuel + r.ballast;
            }
            double dep = hgt, free = hgt - T, kn = Speed(t, shp), floor = free - lev * (hh + .9) - .8;
            // height of each weight over the keel, and the ones a player can move
            double isleGun = M != null ? bi * (M.turret + M.stiff) : 0, bowGun = M != null ? bo * (M.turret + M.stiff) : 0, sideGun = C != null ? bs * (C.turret * .45 + C.stiff) : 0, lift = M != null ? M.ring * .35 : 0;
            var high = new List<High> { new High("the armored flight deck", st * FL * Math.Min(fw, 40) * .4 * fd, dep), new High("the turrets beside the island", isleGun + (M != null ? bi * M.Shaft(Math.Max(4, dep - .5 * T)) : 0), dep * .9 + lift + (bi > 2 ? lift : 0)),
                new High("the guns on the bow", bowGun + (M != null ? bo * M.Shaft(Math.Max(4, dep - .5 * T - 5)) : 0), T + Math.Max(2, floor) + 1 + lift + (bo - 1) * lift * .7), new High("the guns in the side", sideGun + (C != null ? bs * C.Shaft(5) * .6 : 0), T + Math.Max(1, floor)),
                new High("the heavy anti-aircraft guns", w1 + w2, dep * .9 + (h2p == "isl" ? 2 : 0)), new High("the light guns", light, dep * .9), new High("the hangar deck armor", st * cit * bwl * .85 * hdk, T + floor), new High("the hangar", bay, T + floor + hh * .4 * lev), new High("the aircraft", planes, T + floor + 4), new High("the island", isle, dep + 5) };
            double ammo = big > 0 ? big - isleGun - bowGun - sideGun : 0, low = bare * .50 * dep + st * (2 * cit * 4.5 * belt * T + cit * bwl * .8 * mdk * (T + .5) + 2 * cit * 10 * tb * T * .5) + r.machinery * .4 * T + gear * dep * .85 + (stores + 250) * .4 * T + ammo * .45 * T + box * .5 * T + r.fuel * .3 * T + r.ballast * .6;
            double kg = (low + high.Sum(h => h.t * h.up)) / t, bm = .052 * bwl * bwl / (T * cb), gm = .53 * T + bm - kg;
            r.worst = high.Select(h => new KeyValuePair<string, double>(h.what, h.t * (h.up - kg) / t)).Where(h => h.Value > .03).OrderByDescending(h => h.Value).Take(2).ToList();
            double turn = Nearest(lwl * 3 * (1 + (lwl / bwl - 8.8) * .05) * new[] { 0, 1.2, 1.05, 1.05, 1 }[shafts] / 10) * 10, v = kn * .5144 * .56, lean = Lean(v * v / (9.81 * turn / 2) * Math.Max(1, kg - .53 * T), gm, bm);
            // people: from what they have to serve; space for them: the decks below the hangar without machinery and magazines, and the gallery under the flight deck
            int bat = mb + lb > 0 ? (int)Clamp(Nearest((mb + lb / 2.0) / 8) + 2, 2, 10) : 0, parts = 1 + h1 + h2 + bat + bi + bo + bs, barrels = (bi + bo) * bt + bs; double q = bc / 203;
            int crew = (int)(Nearest((150 + .008 * t + F.Sum(g => g.n * (6 + 1.3 * g.t.t)) + 5 * (mb + lb) + 25 * (h1 + 2 * h2) + 35 * barrels * Math.Max(1, q) + 4 * shp / 1000) / 10) * 10); double plant = shp * E[1] * (units > 0 ? 1.15 : 1) / (bwl * .85);
            double space = Math.Max(.5, (lwl * bwl * .78 * (T + Math.Max(0, floor)) / 2.7 + FL * fw * .3 - (plant + mags) * bwl * 3 - lay * lwl * 3 - stores * 1.5 - r.fuel * .35) / crew), ease = Clamp(.55 + .45 * space / 14, .6, 1.1), eff = new[] { 0, .8, 1, 1.15 }[skill] * ease;
            // the deck: width beside the island, sizes of aircraft, room to stand
            double big1 = side == "none" ? 0 : 5 + il * .03, clear = Math.Max(0, fw - big1), run = FL * .5, catCap = cat == "hyd" ? 13 : cat == "steam" ? 32 : 0;
            double standing = FL * Math.Min(fw, 60) * .44 - wires * 30 - (M != null ? bi * (M.ring * 1.5 + 3) * (M.ring * 1.5 + 1) : 0) - (h2p == "isl" ? h2 * 25 : 0) - (side == "none" ? 0 : il * big1 * .7) - (fun != "side" && side != "none" ? 40 : 0);
            r.t = t; r.T = T; r.free = free; r.floor = floor; r.hl = HL; r.fl = FL; r.clear = clear; r.run = run; r.liftCap = liftCap; r.catCap = catCap;
            // stowing: the hangar first, largest aircraft first, then the deck
            double inH = area * .9, inD = Math.Max(0, park > 0 ? standing : 0); r.roomH = inH; r.roomD = inD; foreach (PlaneFit g in F) Fits(r, g); r.group = F.OrderByDescending(g => g.spot).ToList();
            foreach (PlaneFit g in r.group) { g.below = g.hangar != "" ? 0 : Math.Min(g.n, (int)Math.Floor(inH / g.spot)); inH -= g.below * g.spot; g.on = g.deck != "" ? 0 : Math.Min(g.n - g.below, (int)Math.Floor(inD / g.spot)); inD -= g.on * g.spot; g.over = g.n - g.below - g.on; }
            int below = r.group.Sum(g => g.below), deck = r.group.Sum(g => g.on); double spot = air > 0 ? r.group.Sum(g => g.n * g.spot) / air : 60; r.room = (int)Math.Floor((r.roomH + r.roomD) / spot);
            // minutes until two thirds of the aircraft are in the air, and to land them again. GUESS
            int able = r.group.Sum(g => g.fly != "" ? 0 : g.n), strike = (int)Math.Ceiling(able * 2 / 3.0); double ctrl = side == "none" ? 1.3 : 1.14 - .14 * Math.Min(1, Math.Max(0, il - 8) / 25), cats = nc * (cat == "hyd" ? 1 : cat == "steam" ? 1.5 : 0);
            double fly = able == 0 ? 0 : r.group.Sum(g => { if (g.fly != "") return 0; double ro = g.t.run > 0 && g.t.run <= run ? 2 + 1.1 * (g.wide - 1) : 0, ca = g.t.t <= catCap ? cats : 0; return (double)g.n / able * strike / Math.Max(.1, Math.Max(ro, ca) + .3 * Math.Min(ro, ca)); });
            double bring = Math.Max(0, strike - deck * .45), lifts = Math.Max(.1, lc * .62 + le * (lf > 0 ? .85 : 1)), up = bring / lifts * 1.5 + (bring > 0 ? (sides == "closed" ? 7 : 2) : 0);
            r.launch = able > 0 ? (5 + Math.Sqrt(fly * fly + up * up)) * ctrl / eff : air > 0 ? double.PositiveInfinity : 0;
            r.land = strike > 0 ? strike * .75 * ctrl * (wires > 0 ? 1 / (1 - Math.Pow(.72, wires)) : 2.6) * (ang > 0 ? .6 : barr > 0 ? 1 : 1.4) * (.75 + .25 / Math.Max(.5, lifts / 2)) * (clear < 20 ? 1.15 : 1) / eff : 0; r.warn = new[] { 4, 18, 28 }[radar] + (side == "none" ? 0 : 2 + Nearest(il * .1));
            r.hp = Nearest((r.hull + 1.5 * (r.armor + stems)) / 100) * 100; double shell = 118 * q * q * q;
            r.flak = Nearest((h1 + 2 * h2) * 25 * Math.Pow(hc / 127, 3) * 15 * Math.Pow(127 / hc, .7) + mb * 110 + lb * 50);
            r.kn = kn; r.kg = kg; r.gm = gm; r.usedH = r.roomH - inH; r.usedD = r.roomD - inD; r.below = below; r.deck = deck; r.over = air - below - deck; r.air = air; r.planes = planes; r.stores = stores; r.able = able; r.plant = plant; r.mags = mags; r.parts = parts; r.bat = bat; r.area = area; r.cut = cut; r.range = far;
            r.crew = crew; r.ease = ease; r.eff = eff; r.space = space; r.strike = strike; r.turn = turn; r.lean = lean; r.big = big + stems + box; r.ring = M != null ? M.ring : 0; r.turrets = bi + bo + bs; r.broad = (bi + bo) * bt * shell + Math.Ceiling(bs / 2.0) * shell;
            r.cost = Nearest((r.hull * 3 + r.armor * 7 + r.machinery * 22 * (units > 0 ? 1.45 : 1) + r.guns * 18 + r.aircraft * 6 + crew * new[] { 0, .5, 1, 3 }[skill]) / 1000) * 1e4;
            return r;
        }

        /// <summary>Most degrees of lean in a hard turn: on the circle she keeps 56 % of her speed, and the further she leans the harder her sides push back. Within a degree of four hulls measured in KSP. 60: she rolls over.</summary>
        static double Lean(double pull, double gm, double bm) { if (gm <= 0) return 60; double a = 0, b = Math.Tan(Math.PI / 3); for (int i = 0; i < 40; i++) { double t = (a + b) / 2; if (t * gm + .5 * bm * t * t * t < pull) a = t; else b = t; } return Math.Atan(a) * 180 / Math.PI; }

        /// <summary>The beam that makes her as steady as she is without her big guns, or 0 if 45 m don't do it.</summary>
        public double Widened() { double g = Copy(d => d.bc = 0).Run().gm; for (double b = bwl; b <= 45; b = Nearest(b * 10 + 1) / 10) { double w = b; if (Copy(d => d.bwl = w).Run().gm >= g - .01) return b; } return 0; }
    }
}
