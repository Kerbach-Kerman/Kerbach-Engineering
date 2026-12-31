// A tank as a set of choices: the rules and figures of the mock-up (mockup/tank-family.js), carried over. tests/rules.sh compares the two, number for number.
// The first version in KSP leaves out what the mock-up has beyond one turret or casemate with one gun: more turrets, hull guns, several barrels, open platforms, drums and autoloaders, water.
// Metres, degrees, mm of plate; places on the tank in cm from the nose. z above 0 = the tank's own left.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

namespace KerbachEngineering.Design
{
    public class Shell { public int slot, count; public string kind; public double shellLong, caseLong, shot, powder, kg, speed, filler, price, drop; public bool two, must; public double pen; public Func<double, double> At; }

    public class Seat { public char who; public double x, z; }

    /// <summary>Who and what stands where, cm from the nose.</summary>
    public class TankLayout { public double L, W, vol, run, low, H, pk, IW, ex, el, end, high, engineLeft, engineRight, half, x0, x1, xc, from, to, D, z, z1, front, rear, missing; public bool blend, canFront, canRear; public int beside; public List<Seat> seats; }

    public class Fault { public string tab, title, text; public List<string[]> cures = new List<string[]>(); public Fault Cure(bool when, string title, string key, object value) { if (when) cures.Add(new[] { title, key, Convert.ToString(value, CultureInfo.InvariantCulture) }); return this; } }

    public class TankFigures
    {
        public TankLayout lay; public List<Shell> shells; public Shell best;
        public double t, hull, body, gun, mount, trk, ammo, room, room2, used, used2, top, push, geared, range, climb, hits, loss, cost, turn, reload, force, need, tight, rock, oversize, swingWeight, perShotRound;
        public double[] use, use2; public List<KeyValuePair<string, double>> why = new List<KeyValuePair<string, double>>(); public string extra = "";
        public int men, hullMen; public bool tur;
    }

    public partial class TankDesign
    {
        // ---- the choices, in the order in which they are saved
        public string era = "Late WWII"; public double len = 5.9, wl = 1.9, wu = 2.7, hl = .6, hu = .5, hsl = 10, lsl = 30, sa = 0; public string nose = "flat"; public double pk = 30; public string spon = "over";
        public double hf = 50, hn = 50, hs = 30, hd = 30, hr = 30, ht = 15, hb = 15, tf = 50, ts = 30, tr = 30, tt = 15; public string armk = "welded", armt = "welded"; public int hard; public string amode = "own"; public double af, @as = 60, ar = 40, at = 30, am = 125; public int aby;
        public string mount = "turret", cform = "step"; public int roof = 1; public string shape = "hex"; public double th = .56, tfs = 20, tss = 20, tfw = 62, tb = 25, rnd = 0, ring = 150, tx = 50, tz = 0; public string power = "hand"; public double trv = 10;
        public double cal = 75, bar = 40, rec = 4.3; public int brake; public string load = "hand"; public double dep = 8; public int stab, two; public string loads = "all";
        public string a0k = "ap"; public double a0l = 3.5, a0c = 100, a0f = 0, a0n = 40; public string a1k = "he"; public double a1l = 4, a1c = 85, a1f = 12, a1n = 40; public string a2k = "ap"; public double a2l = 3.5, a2c = 100, a2f = 0, a2n = 0; public string a3k = "ap"; public double a3l = 3.5, a3c = 100, a3f = 0, a3n = 0;
        public string rack = "sides"; public int cC = 1, cG = 1, cL = 1, cD = 1, cR = 1, cM = 0, cE = 0;
        public string et = "vee"; public double hp = 300; public string eng = "rear", box = "synchro", drive = "front"; public double gear = 38, lit = 400;
        public string sus = "torsion"; public int wheels = 6, lap = 0; public double tw = 40; public int roll = 0; public double ride = 40;
        // looks of the turret that the mock-up doesn't have; no rule counts them. plan: its outline from above; tlo: how far the lower part leans in under the sides, degrees; cup: the commander's hatch; mant: the gun's shield; bin: a box at the rear; like: the real turret it was taken from
        public string plan = "hex"; public double tlo = 0; public string cup = "auto", mant = "auto"; public int bin = 0; public string like = "";

        static readonly FieldInfo[] Fields = typeof(TankDesign).GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => f.FieldType == typeof(string) || f.FieldType == typeof(double) || f.FieldType == typeof(int)).ToArray();
        static readonly Dictionary<string, FieldInfo> Named = Fields.ToDictionary(f => f.Name);
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public static bool Knows(string key) { return Named.ContainsKey(key); }
        public string Get(string key) { FieldInfo f; if (!Named.TryGetValue(key, out f)) return ""; object v = f.GetValue(this); return v is double ? ((double)v).ToString("0.###", Plain) : Convert.ToString(v, Plain); }
        public double N(string key) { return Convert.ToDouble(Named[key].GetValue(this), Plain); }
        public void Put(string key, string value)
        {
            FieldInfo f; if (!Named.TryGetValue(key, out f)) return; double n;
            if (f.FieldType == typeof(string)) { f.SetValue(this, value); return; }
            if (!double.TryParse(value, NumberStyles.Float, Plain, out n) || double.IsNaN(n) || double.IsInfinity(n)) return;
            if (f.FieldType == typeof(int)) f.SetValue(this, (int)Math.Round(n)); else f.SetValue(this, n);
        }
        void Put(string key, double value) { FieldInfo f = Named[key]; if (f.FieldType == typeof(int)) f.SetValue(this, (int)Math.Round(value)); else f.SetValue(this, value); }

        public static TankDesign Parse(string text)
        {
            var d = new TankDesign(); bool own = false;
            foreach (string word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int i = word.IndexOf(':'); if (i > 0) { d.Put(word.Substring(0, i), word.Substring(i + 1).Replace('_', ' ')); own |= word.StartsWith("armt:"); } }
            if (!own) d.armt = d.armk; d.Tidy(); return d;
        }
        public override string ToString() { var s = new StringBuilder(); foreach (FieldInfo f in Fields) { if (s.Length > 0) s.Append(' '); s.Append(f.Name).Append(':').Append(Get(f.Name).Replace(' ', '_')); } return s.ToString(); }
        public TankDesign Copy(Action<TankDesign> with = null) { var d = (TankDesign)MemberwiseClone(); if (with != null) with(d); return d; }

        // ---- tables, as in the mock-up
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };
        public int Era { get { return Math.Max(0, Array.IndexOf(Eras, era)); } }
        public class Kind { public string id, title, hint; public double[] n; public Kind(string id, string title, string hint, params double[] n) { this.id = id; this.title = title; this.hint = hint == "" ? null : hint; this.n = n; } }
        public static double[] Of(Kind[] table, string id) { foreach (Kind k in table) if (k.id == id) return k.n; return table[0].n; }
        public static Kind The(Kind[] table, string id) { foreach (Kind k in table) if (k.id == id) return k; return table[0]; }
        // strength, price
        public static readonly Kind[] Joints = { new Kind("riveted", "Riveted", "cheap, 10 % weaker", .9, .8), new Kind("cast", "Cast", "rounded, 5 % weaker", .95, .9), new Kind("welded", "Welded", "full strength", 1, 1) };
        // cubic metres and tons for each horsepower, litres for each ton and km, top speed against its gearing, price
        public static readonly Kind[] Engines = { new Kind("line", "Inline petrol", "cheap, long", .0095, .0040, .125, .9, .8), new Kind("vee", "V petrol", "fast, thirsty", .0062, .0022, .135, 1.1, 1), new Kind("radial", "Radial petrol", "light, needs a tall hull", .0066, .0017, .15, 1.05, .9), new Kind("diesel", "V diesel", "long range, lower speed", .0072, .0027, .062, .92, 1.2), new Kind("twin", "Twin engines", "powerful, heavy, expensive", .0068, .0030, .15, 1, 1.3) };
        public static readonly Kind[] Boxes = { new Kind("crash", "Crash gearbox", "cheap, wastes power", .6, .9, 1), new Kind("synchro", "Synchromesh", "", .7, 1, 1.3), new Kind("regen", "Regenerative", "turns on the spot", .74, 1.05, 2), new Kind("auto", "Automatic", "fastest, expensive", .7, 1.18, 2.4) };
        // height, front slope, side slope, width of the front, bustle, rounding
        public static readonly Kind[] Shapes = { new Kind("box", "Box", "", .6, 10, 10, 95, 10, 0), new Kind("hex", "Six-sided", "", .56, 20, 20, 62, 25, 0), new Kind("round", "Round", "", .66, 10, 5, 78, 0, 90), new Kind("wedge", "Narrow front", "", .74, 12, 25, 50, 65, 5), new Kind("cast", "Rounded bustle", "", .72, 20, 8, 72, 60, 55), new Kind("dome", "Dome", "", .66, 38, 42, 66, 10, 100),
            new Kind("shoe", "Horseshoe", "", .62, 5, 0, 92, 10, 0), new Kind("pan", "Flat dome", "", .56, 42, 48, 70, 15, 100), new Kind("diamond", "Diamond", "", .6, 30, 42, 48, 35, 0) };
        /// <summary>The outline that goes with a shape, and how far its lower part leans in.</summary>
        static string PlanOf(string shape, out double low) { low = shape == "diamond" ? 32 : shape == "pan" ? 12 : 0; return shape == "box" || shape == "shoe" ? shape : shape == "round" || shape == "dome" ? "round" : shape == "cast" || shape == "pan" ? "oval" : "hex"; }
        public static readonly Kind[] Plans = { new Kind("hex", "Six-sided", ""), new Kind("box", "Box", ""), new Kind("shoe", "Horseshoe", ""), new Kind("round", "Round", ""), new Kind("oval", "Egg", "") };
        public static readonly Kind[] Hatches = { new Kind("auto", "Usual", ""), new Kind("flat", "Flat hatch", ""), new Kind("split", "Two doors", ""), new Kind("big", "One wide hatch", ""), new Kind("drum", "Drum", ""), new Kind("dome", "Vision dome", "") };
        public static readonly Kind[] Shields = { new Kind("auto", "Usual", ""), new Kind("drum", "Drum", ""), new Kind("shield", "Bowed", ""), new Kind("plate", "Wide plate", ""), new Kind("bell", "Bell", "") };

        /// <summary>The shape of a real turret, in proportion to its ring, so that it fits any hull.</summary>
        public class RealTurret { public string id, title, hint, country, joint, plan, cup, mant; public int era, bin; public double[] n; }
        static RealTurret T(string id, string title, int era, string country, string joint, string hint, string plan, string cup, string mant, int bin, params double[] n) { return new RealTurret { id = id, title = title, era = era, country = country, joint = joint, hint = hint, plan = plan, cup = cup, mant = mant, bin = bin, n = n }; }
        // height and bustle as shares of the ring, front slope, side slope, width of the front, rounding, lower lean. By eye from what is known of each, not measured on drawings
        public static readonly RealTurret[] RealTurrets = {
            T("ft", "Renault FT", 0, "France", "riveted", "Small riveted turret with a dome", "hex", "dome", "shield", 0, .72, .02, 8, 8, 60, 0, 0),
            T("t26", "T-26", 1, "USSR", "riveted", "Riveted cylinder with a bustle", "round", "big", "shield", 0, .51, .34, 5, 0, 80, 0, 0),
            T("s35", "Somua S35", 1, "France", "cast", "Small casting with a dome", "oval", "dome", "shield", 0, .62, .10, 18, 22, 72, 45, 0),
            T("m13", "M13/40", 1, "Italy", "riveted", "Riveted horseshoe", "shoe", "big", "shield", 0, .52, .10, 12, 14, 80, 0, 0),
            T("chiha", "Chi-Ha", 1, "Japan", "riveted", "Riveted cone with a bustle", "round", "drum", "shield", 0, .50, .28, 10, 12, 76, 0, 0),
            T("matilda", "Matilda II", 2, "UK", "cast", "Thick round casting", "round", "drum", "shield", 0, .50, .06, 12, 14, 78, 35, 0),
            T("crusader", "Crusader", 2, "UK", "welded", "Diamond, leans in below", "hex", "flat", "shield", 0, .46, .32, 30, 42, 46, 0, 32),
            T("pz3", "Panzer III", 2, "Germany", "welded", "Six-sided, with a drum and a box", "hex", "drum", "plate", 1, .45, .06, 15, 25, 66, 0, 0),
            T("pz4", "Panzer IV", 2, "Germany", "welded", "Six-sided, with a drum and a box", "hex", "drum", "drum", 1, .43, .10, 11, 25, 68, 0, 0),
            T("t34", "T-34 (1941)", 2, "USSR", "welded", "Narrow, with one wide hatch", "hex", "big", "drum", 0, .42, .14, 28, 30, 56, 0, 0),
            T("t34nut", "T-34 (1942)", 2, "USSR", "cast", "Cast hexagon with two hatches", "hex", "split", "drum", 0, .47, .08, 20, 20, 64, 10, 0),
            T("kv1", "KV-1", 2, "USSR", "welded", "Tall sides, long bustle", "box", "flat", "shield", 0, .47, .32, 18, 15, 62, 8, 0),
            T("kv2", "KV-2", 2, "USSR", "welded", "Huge box for a howitzer", "box", "flat", "shield", 0, .78, .25, 14, 10, 78, 0, 0),
            T("stuart", "M5 Stuart", 2, "USA", "welded", "Upright, with a bustle", "box", "split", "plate", 0, .48, .30, 10, 0, 66, 0, 0),
            T("cromwell", "Cromwell", 3, "UK", "riveted", "Bolted box", "box", "split", "shield", 0, .45, .18, 0, 0, 84, 0, 0),
            T("churchill", "Churchill VII", 3, "UK", "cast", "Heavy box with a vision dome", "box", "dome", "shield", 0, .45, .28, 3, 3, 74, 12, 0),
            T("tiger", "Tiger I", 3, "Germany", "welded", "Bent horseshoe, upright all round", "shoe", "drum", "plate", 1, .43, .06, 5, 0, 94, 0, 0),
            T("tiger2", "Tiger II", 3, "Germany", "welded", "Narrow front, long bustle", "hex", "dome", "bell", 0, .42, .48, 9, 21, 46, 0, 0),
            T("panther", "Panther", 3, "Germany", "welded", "Narrow front, rolled drum", "hex", "dome", "drum", 0, .46, .24, 12, 25, 54, 0, 0),
            T("sherman", "Sherman, 75 mm", 3, "USA", "cast", "Round casting, short bustle", "oval", "split", "plate", 0, .42, .24, 25, 5, 76, 48, 8),
            T("sherman76", "Sherman, 76 mm", 3, "USA", "cast", "Long casting, vision dome", "oval", "dome", "shield", 0, .45, .48, 25, 8, 66, 42, 12),
            T("t3485", "T-34-85", 3, "USSR", "cast", "Long casting, drum", "oval", "drum", "shield", 0, .47, .30, 18, 20, 58, 40, 6),
            T("is2", "IS-2", 3, "USSR", "cast", "Pear, drum on the left", "oval", "drum", "shield", 0, .44, .38, 22, 20, 60, 45, 0),
            T("is3", "IS-3", 4, "USSR", "cast", "Flat dome, a frying pan", "oval", "flat", "shield", 0, .38, .12, 44, 50, 72, 100, 0),
            T("t54", "T-54", 4, "USSR", "cast", "Half an egg", "oval", "drum", "bell", 0, .42, .08, 34, 36, 66, 100, 0),
            T("pershing", "M26 Pershing", 3, "USA", "cast", "Long casting, vision dome", "oval", "dome", "plate", 0, .44, .52, 15, 8, 68, 38, 12),
            T("centurion", "Centurion", 4, "UK", "cast", "Narrow front, long bustle", "hex", "dome", "plate", 1, .46, .42, 14, 10, 54, 14, 0),
            T("m48", "M48 Patton", 4, "USA", "cast", "Long low egg", "oval", "dome", "bell", 1, .40, .42, 42, 38, 60, 90, 22)
        };
        void Take(RealTurret q)
        {
            plan = q.plan; cup = q.cup; mant = q.mant; bin = q.bin; armt = q.joint; tfs = q.n[2]; tss = q.n[3]; tfw = q.n[4]; rnd = q.n[5]; tlo = q.n[6]; tb = Math.Min(150, Round(q.n[1] * ring / 5) * 5);
            // never too low for the gun's aim down
            th = Math.Min(1.2, Math.Max(.3, Math.Max(Round(q.n[0] * ring / 2) / 50, Math.Ceiling(Deep(dep) * 50) / 50))); shape = "";
        }

        public static readonly string[] ShapeKeys = { "th", "tfs", "tss", "tfw", "tb", "rnd" };
        public static readonly Kind[] Drives = { new Kind("hand", "Hand crank", "light, slow", 1, 0, .8), new Kind("electric", "Electric", "", 2.2, 1, 1.1), new Kind("hydraulic", "Hydraulic", "fast, burns when hit", 3, 2, 1.2) };
        public static readonly Kind[] Loading = { new Kind("hand", "By hand", ""), new Kind("ram", "Power rammer", "speeds up heavy shells"), new Kind("belt", "Belt or clips", "up to 57 mm") };
        public static readonly string[] Plates = { "hf", "hn", "hs", "hd", "hr", "ht", "hb", "tf", "ts", "tr", "tt" }, PlateNames = { "Upper front", "Lower front", "Upper sides", "Lower sides", "Rear", "Roof", "Floor", "Front", "Sides", "Rear", "Roof" };
        public static readonly Kind[] Ratios = { new Kind("own", "By hand", "plate by plate"), new Kind("even", "Even", "same all round", 100, 100, 100), new Kind("bal", "50 / 40 / 30", "balanced", 80, 60, 35), new Kind("fro", "50 / 30 / 10", "frontal", 60, 20, 20), new Kind("all", "50 / 15 / 10", "front only", 30, 20, 15), new Kind("set", "Own ratio", "") };
        // weight, penetration, least and most filler in %; then what a click sets: length in calibers, powder %, filler %; price
        public static readonly Kind[] Shells = { new Kind("ap", "AP", "Solid steel shot", 1, 1, 0, 0, 3.5, 100, 0, 1), new Kind("aphe", "APHE", "Steel shot with a bursting charge", .97, .95, 1, 5, 3.6, 100, 2, 1.15), new Kind("capped", "APCBC", "Capped shot, holds up on sloped armor", 1.03, 1.1, 0, 3, 3.7, 100, .5, 1.2),
            new Kind("core", "APCR", "Light shot with a tungsten core", .62, 1.42, 0, 0, 3, 110, 0, 2.6), new Kind("sabot", "APDS", "Tungsten dart that drops its sabot", .5, 1.75, 0, 0, 3.2, 120, 0, 3.2), new Kind("heat", "HEAT", "Shaped charge, same penetration at any range", .75, 0, 10, 22, 3.8, 70, 15, 1.6), new Kind("he", "HE", "High explosive for infantry, guns and buildings", .92, .12, 6, 25, 4, 85, 12, 1) };
        public class Mix { public string id, title; public string[] kinds; public double[] share; }
        public static readonly Mix[] Mixes = { new Mix { id = "all", title = "Standard", kinds = new[] { "ap", "he" }, share = new[] { .5, .5 } }, new Mix { id = "hunt", title = "Anti-tank", kinds = new[] { "capped", "core", "he" }, share = new[] { .7, .1, .2 } }, new Mix { id = "sup", title = "Infantry support", kinds = new[] { "he", "heat" }, share = new[] { .8, .2 } }, new Mix { id = "one", title = "AP only", kinds = new[] { "ap" }, share = new[] { 1.0 } } };
        // most of them, 1 = at the gun
        public static readonly Kind[] Roles = { new Kind("cC", "Commander", "spots targets sooner", 1, 1), new Kind("cG", "Gunner", "without one the commander aims", 2, 1), new Kind("cL", "Loader", "more of them reload faster", 5, 1), new Kind("cD", "Driver", "a second one is a backup", 2, 0), new Kind("cR", "Radio operator", "shares targets with other tanks", 1, 0), new Kind("cM", "Machine gunner", "one hull machine gun each", 4, 0), new Kind("cE", "Mechanic", "repairs tracks and engine", 1, 0) };
        // loading time, loss of hit points with a full load, room
        public static readonly Kind[] Racks = { new Kind("sides", "Hull sides", "normal reload, burns easily", 1, .25, 1), new Kind("floor", "Hull floor", "slow to reach, safer", 1.25, .12, 1.1), new Kind("turret", "Ready racks", "fast reload, most exposed", .85, .32, 1), new Kind("wet", "Wet racks", "slow, bulky, hardly burn", 1.15, .05, 1.3) };
        // weight of the tracks, price
        public static readonly Kind[] Springs = { new Kind("fixed", "None", "", .75, 1), new Kind("leaf", "Leaf springs", "", .85, 1), new Kind("volute", "Coil bogies", "", 1, 1), new Kind("christie", "Christie", "", 1.05, 1.2), new Kind("torsion", "Torsion bars", "", 1.15, 1.4) };
        static readonly double[] Usual = { 57, 76, 88, 122, 130 }; public static readonly double[] Calibers = { 8, 20, 37, 45, 50, 57, 75, 85, 88, 100, 122, 152 };

        static double Rad(double a) { return a * Math.PI / 180; }
        internal static double Cs(double a) { return Math.Cos(Rad(a)); }
        internal static double Tn(double a) { return Math.Tan(Rad(a)); }
        static double Prism(double L, double W, double h, double a, double b) { double v = 0; for (int i = 0; i < 12; i++) { double y = h * (i + .5) / 12; v += Math.Max(0, L - y * a) * Math.Max(0, W - 2 * y * b) * h / 12; } return h > 0 ? v : 0; }
        // rounds half up, as the mock-up does
        static double Round(double x) { return Math.Floor(x + .5); }

        public bool Turret { get { return mount == "turret"; } }
        public bool Blend { get { return !Turret && cform == "blend"; } }

        // ---- shells: cm and kg. The case holds the powder; a longer barrel uses more of it
        public Shell Round(int i)
        {
            string a = "a" + i, kind = Get(a + "k"); double[] k = Of(Shells, kind); double l = N(a + "l"), c = N(a + "c") / 100, f = N(a + "f"), x = Math.Max(0, cal / Usual[Era] - 1), sl = cal * l / 10, cl = cal * Math.Max(.8, .16 * bar - .9) * (.35 + .65 * c) / 10, sw = 4.2e-6 * cal * cal * cal * l * k[0], pw = 9 * Math.Pow(cal / 75, 3) * Math.Max(.06, .0125 * bar - .19) * c;
            double v = 1340 * (1 - Math.Exp(-bar / 57)) * (Era == 0 ? .9 : Era == 4 ? 1.1 : 1) * (1 - .35 * Math.Min(1, x)) * Math.Sqrt(c * 3.5 / (l * k[0])), drag = 1.5e-4 * Math.Pow(75 / cal, .8) * 3.5 / (l * k[0]); bool must = cal >= 120 || sl + cl > 125; double mm = cal;
            Func<double, double> at_ = d => kind == "heat" ? mm * (.55 + .05 * f) : 2.45 * mm * Math.Pow(v * Math.Exp(-drag * d) / 1000, 1.43) * Math.Pow(l * k[0] / 3.5, .71) * k[1] * (1 - f * .012);
            return new Shell { slot = i, kind = kind, count = (int)N(a + "n"), shellLong = sl, caseLong = cl, shot = sw, powder = pw, kg = sw + pw, speed = v, filler = sw * f / 100, must = must, two = two == 1 || must, drop = drag, At = at_, pen = at_(0), price = sw * .09 * k[7] };
        }
        public List<Shell> Carried { get { var all = new List<Shell>(); for (int i = 0; i < 4; i++) if (N("a" + i + "n") > 0) all.Add(Round(i)); return all; } }
        public double Total { get { return a0n + a1n + a2n + a3n; } }
        public double Many { get { return cal <= 20 ? 4000 : 300; } }

        public int Men { get { return cC + cG + cL; } }
        public int HullMen { get { return cD + cR + cM + cE; } }
        public int Crew { get { return Men + HullMen; } }
        static double Beside(int m) { return m < 1 ? 0 : m == 1 ? 55 : m == 2 ? 90 : 100 + (m - 3) * 17; }
        public double Recoil { get { return rec * cal / 10; } }                                         // cm
        double Piece { get { return Carried.Select(q => q.two ? Math.Max(q.shellLong, q.caseLong) : q.shellLong + q.caseLong).DefaultIfEmpty(0).Max(); } }
        double Swing { get { return 2 * Tn(trv) * (cal * .4 + rec * cal / 10); } }
        /// <summary>cm of ring, or of width in a casemate, that gun and crew ask for.</summary>
        public double Need(int men = -1) { return Math.Ceiling(Math.Max(Beside(men < 0 ? Men : men) + .32 * cal + (Turret ? 0 : Swing), Math.Max(cal <= 40 ? 0 : Piece + 60, cal * .035 + rec * cal / 10 + (cal <= 15 ? 45 : 62)))); }

        double Inward { get { return wu - 2 * hs / 1000 / Cs(sa) - hu * Tn(sa); } }
        public double RoofWide { get { return wu - 2 * hu * Tn(sa); } }
        double Broad { get { return Math.Min(wl * 130, RoofWide * 100 - 16); } }
        public double Most { get { return Turret ? Math.Floor(Broad) : Math.Floor((RoofWide - 2 * ts / 1000 - th * Tn(sa) * .7) * 100); } }
        public double Least { get { double slope = 2 * hu * Tn(sa), w = Turret ? ring + 16 : Need(); return Math.Min(4.6, Math.Max(.8, Math.Ceiling((w / 100 + slope) * 20) / 20)); } }
        public double Have { get { return Turret ? Math.Min(ring, Math.Floor(ring * 1.15 - ts / 5 / Cs(tss))) : Most; } }
        public double RingFor(double n) { return Math.Max(n, Math.Ceiling((n + 1 + ts / 5 / Cs(tss)) / 1.15)); }

        // ---- who stands where
        void Base(TankLayout y, string engine)
        {
            double L = y.L, W = y.W; var who = new Queue<char>(new string('D', cD) + new string('R', cR) + new string('M', cM) + new string('E', cE)); y.seats = new List<Seat>(); double n0 = Math.Max(y.run * .55, y.low * .5) + y.pk * .45 + (drive == "front" ? 14 : 4) + hf / 10;
            int cols = engine != "front" ? 0 : Math.Min(who.Count, W >= 205 ? 2 : W >= 142 ? 1 : 0); double el = y.vol / ((W - cols * 58) / 100 * y.H * .92) * 100;
            Func<double, double> rows = x =>
            {
                for (int g = 0; who.Count > 0 && g < 80; g++)
                {
                    double a = -W / 2 + 1, c = W / 2 - 1; if (W < 57) { a = -28; c = 28; }
                    int n = (int)Math.Floor((c - a + .5) / 55), k = Math.Min(n, who.Count);
                    for (int i = 0; i < k; i++) y.seats.Add(new Seat { who = who.Dequeue(), x = x + 38, z = n == 1 ? (a + c) / 2 : k == 1 ? (a + c) / 2 + (c - a) / 4 : c - 28 - (c - a - 56) * i / (k - 1) });
                    x += k > 0 ? 75 : 15;
                }
                return x;
            };
            if (engine == "rear") { y.ex = L - el - 6 - hr / 10; y.end = rows(n0); }
            else if (engine == "mid") { y.end = rows(n0); y.ex = Math.Max(y.end, 0) + 4; y.end = y.ex + el + 8; }
            else
            {
                y.ex = Math.Max(n0, 0); int one = Math.Max(1, (int)Math.Floor((el + 20) / 75));
                for (int q = 0; q < one; q++) for (int c = 0; c < cols; c++) if (who.Count > 0) y.seats.Add(new Seat { who = who.Dequeue(), x = y.ex + 38 + q * 75, z = (c > 0 ? -1 : 1) * (W / 2 - 28) });
                y.end = rows(Math.Max(y.ex + el + 8, y.seats.Count > 0 ? y.seats.Max(q => q.x) + 37 : 0));
            }
            y.el = el; y.beside = cols; y.high = engine == "rear" ? y.ex - 4 : L - 8 - hr / 10; y.engineLeft = -W / 2 + (cols > 1 ? 58 : 0); y.engineRight = W / 2 - (cols > 0 ? 58 : 0);
        }

        public TankLayout Lay()
        {
            Func<TankLayout> fresh = () => { var q = new TankLayout { L = len * 100, W = wl * 100 - hd / 5, run = hu * 100 * Tn(hsl), low = hl * 100 * Tn(lsl), H = hl + hu, blend = Blend, D = ring, IW = Inward * 50 - 2 }; q.pk = nose == "pike" ? Math.Min(q.L * .4, wu * 50 * Tn(pk)) : 0; q.vol = .8 + hp * Of(Engines, et)[0] * new[] { 1.25, 1.1, 1, .92, .85 }[Era]; q.z1 = Turret ? Math.Max(0, (Broad - ring) / 2) : Math.Max(0, (Most - Need()) / 2); q.z = tz / 100 * q.z1; return q; };
            TankLayout y = fresh(); double run = y.run, L = y.L;
            if (!Turret)
            {
                // front = room with the engine behind, rear = room with the engine ahead of the casemate
                double half = 30 + Math.Ceiling(Men / 2.0) * 24, tail = tb + 6, body = 2 * half + 8 + tail, last = L - y.H * 12 * hu / y.H - hr / 10 - 2;
                TankLayout A = fresh(), B = fresh(); Base(A, "rear"); Base(B, eng == "front" ? "front" : "mid");
                double loA = run + 2, a = Math.Max(loA + 8, A.end) + 2 * half + tail <= A.high ? Math.Max(0, A.high - body - loA) : -1, b0 = Math.Max(run + 2, B.end), b = b0 + body <= last ? last - body - b0 : -1; bool rear = eng == "rear", ok = rear ? a >= 0 : b >= 0; y = rear ? A : B;
                double pa = Math.Max(0, a), pb = Math.Max(0, b), p = (y.blend ? 0 : tx / 100) * (pa + pb), x0 = rear ? loA + Math.Min(p, pa) : b0 + Math.Max(0, Math.Min(p - pa, pb)), xs = Math.Max(x0 + 8, rear ? A.end : 0);
                y.half = half; y.x0 = x0; y.xc = xs + half; y.x1 = y.xc + half + tail; y.front = pa; y.rear = pb; y.canFront = a >= 0; y.canRear = b >= 0; y.from = rear ? loA : b0; y.to = rear ? loA + pa : b0 + pb;
                y.missing = ok ? 0 : rear ? Math.Max(loA + 8, A.end) + 2 * half + tail - A.high : b0 + body - last; return y;
            }
            Base(y, eng); y.half = ring / 2 + 4; double lo = Math.Max(y.end, run + y.pk * .3 + 3), free = y.high - lo - 2 * y.half, f = Math.Max(0, free);
            y.xc = lo + y.half + f * tx / 100; y.x0 = y.xc - y.half; y.x1 = y.xc + y.half; y.from = lo + y.half; y.to = y.from + f; y.missing = Math.Max(0, Math.Max(-free, eng == "rear" ? -y.ex : 0)); return y;
        }

        // ---- armor
        void Ratio()
        {
            if (amode == "own") return; double[] q = amode == "set" ? new[] { @as, ar, at } : Of(Ratios, amode); @as = q[0]; ar = q[1]; at = q[2];
            foreach (string f in Plates) { double part = f[1] == 'f' || f[1] == 'n' ? 100 : f[1] == 's' || f[1] == 'd' ? q[0] : f[1] == 'r' ? q[1] : q[2], thick = af * (f[0] == 't' ? am / 100 : 1) * part / 100; Put(f, Math.Max(5, Math.Min(250, Round(aby == 1 ? thick * Cs(Lean(f)) : thick)))); }
        }
        public string JointOf(string f) { return f[0] == 't' ? armt : armk; }
        /// <summary>How much more or less a plate stops than plain steel of its thickness.</summary>
        public double Strength(string f) { return Of(Joints, JointOf(f))[0] * (hard == 1 && N(f) <= 80 ? 1.1 : 1); }
        public double Lean(string f)
        {
            switch (f) { case "hf": return Math.Acos(Cs(hsl) * Cs(nose == "pike" ? pk : 0)) * 180 / Math.PI; case "hn": return lsl; case "hs": return sa; case "hr": return 10; case "tf": return Blend ? hsl : Math.Min(65, tfs + rnd * .12); case "ts": return Turret ? tss : sa; case "tr": return 5; default: return 0; }
        }
        public double Protects(string f) { return N(f) * Strength(f) / Cs(Lean(f)); }
        public bool Has(string f) { return f[0] == 'h' || f != "tt" || roof == 1; }

        // ---- the room inside the plates, cubic metres
        void Inside(TankLayout y, out double hull, out double tower)
        {
            double mid = spon == "mid" && wu > wl ? .6 : 1, wm = wl + (wu - wl) * mid, p = y.pk / 100, m = 1000;
            double up = Math.Max(0, Prism(len - (hf / m / Cs(hsl) + hr / m), wm - 2 * hs / m / Cs(sa), hu - ht / m, Tn(hsl) + .12, Tn(sa)) - p * wm / 2 * hu * .8), dn = Math.Max(0, Prism(len - (hn / m / Cs(lsl) + hr / m), wl - 2 * hd / m, hl - hb / m, Tn(lsl) + .2, 0) - p * wl / 2 * hl * .4), D = ring / 100, over = roof == 1 ? tt / m : 0;
            double cas = Turret ? 0 : Prism((y.x1 - y.x0) / 100 - tf / m - tr / m, RoofWide - 2 * ts / m, th - over, Tn(y.blend ? hsl : tfs) + .12, Tn(sa)) * .85;
            tower = !Turret ? 0 : Prism(D * 1.16 + tb / 125 - tf / m / Cs(tfs) - tr / m, D * 1.08 * (.8 + tfw / 500) - 2 * ts / m / Cs(tss), th - over, Tn(tfs) + .08, Tn(tss)) * (1 - .12 * rnd / 100); hull = (up + dn) * .9 + cas;
        }
        public double RoomWithoutSlopes { get { double h, t; Copy(d => { d.hsl = d.lsl = d.sa = 0; }).Inside(Lay(), out h, out t); return h; } }

        // ---- the gun: weight, recoil, reload
        void Fire(TankFigures r, double lack, double roomy)
        {
            double x = r.oversize = Math.Max(0, cal / Usual[Era] - 1), big = 0; var L = r.shells = Carried; bool two_ = L.Any(q => q.two); foreach (Shell q in L) big = Math.Max(big, q.kg); r.perShotRound = big;
            r.ammo = L.Sum(q => q.count * q.kg * 1.15); r.gun = 3e-8 * cal * cal * cal * bar * (1 + x) + (cal < 20 ? .01 : 0);
            double tops = L.Select(q => q.shot * q.speed + 1400 * (q.kg - q.shot) * .6).DefaultIfEmpty(0).Max() * (brake == 1 ? .68 : 1); r.force = tops * tops / (2 * (r.gun * 1000 * 1.15 + 30) * Recoil / 100) / 1000; r.swingWeight = tops;
            r.best = new Shell(); foreach (Shell q in L) if (q.pen > r.best.pen) r.best = q;
            Action<string, double> why = (t, s) => r.why.Add(new KeyValuePair<string, double>(t, s)); double[] R = Of(Racks, rack);
            if (cal <= 57 && load == "belt") { double rate = Math.Min(900, 600 * Math.Pow(20 / cal, 1.35)); r.reload = 60 / rate; r.extra = Round(rate) + " rounds a minute" + (cL > 0 ? "" : ". Without a loader, clip changes take longer"); why("Automatic fire", r.reload); return; }
            double h = (2 + .3 * big + Math.Max(0, big - 22) * .12 + (two_ ? 4 : 0)) * (load == "ram" ? big > 10 ? .68 : .92 : 1); why((big < 10 ? big.ToString("0.0", Plain) : Round(big).ToString(Plain)) + " kg round" + (two_ ? ", two-piece" : "") + (load == "ram" ? ", with rammer" : ""), h);
            if (cL == 0) why(Men > 1 ? "No loader, the gunner loads" : "One man does everything", h * (Men > 1 ? .4 : 1.1)); else if (cL > 1) why(cL + " loaders", -h * Math.Min(.45, .32 * (1 - 1.0 / cL) * (1 + Math.Min(1, big / 30))));
            if (R[0] != 1) why("Ammo in the " + The(Racks, rack).title.ToLowerInvariant(), h * (R[0] - 1));
            if (lack > 0) why(Turret ? "Ring too small" : "Casemate too narrow", h * Math.Min(1, lack / 20)); else if (roomy > 15) why("Roomy mount", -h * Math.Min(.2, (roomy - 15) / 150) * Math.Min(1, 75 / cal));
            if (x > 0) why("Oversized gun for its era", h * x * .6);
            r.reload = r.why.Sum(q => q.Value); if (r.reload < h * .22) { why("No crew is faster", h * .22 - r.reload); r.reload = h * .22; }
        }

        TankFigures known; string knownFor;
        public TankFigures Run() { string now = ToString(); if (known == null || knownFor != now) { known = Work(); knownFor = now; } return known; }

        public static readonly string[] Uses = { "Engine", "Gearbox", "Fuel", "Ammo", "Crew", "Gun mount", "Loading" }, TowerUses = { "Crew", "Gun", "Ammo" };

        TankFigures Work()
        {
            int e = Era; var r = new TankFigures { tur = Turret, men = Men, hullMen = HullMen, lay = Lay(), need = Need() }; bool tur = r.tur; r.tight = Math.Max(0, r.need - Have); Fire(r, r.tight, Have - r.need); TankLayout y = r.lay; Inside(y, out r.room, out r.room2);
            double[] E = Of(Engines, et), B = Of(Boxes, box), R = Of(Racks, rack); double m = 1000, t_w = tw / 100, D = ring / 100, run = y.run / 100, low = y.low / 100, over = (wu - wl) * (spon == "mid" && wu > wl ? .6 : 1), dia = Math.Pow(cal * 1.25 / 1000, 2), vol = r.shells.Sum(q => q.count * Math.PI / 4 * dia * (q.shellLong + q.caseLong) / 100 * 2.4); bool ready = rack == "turret" && tur;
            double basket = tur ? Math.PI / 4 * D * D * (hl + hu) * .92 : .72 * r.men + Math.Pow(cal / 75, 2) * .45, mech = (load == "ram" ? .25 : load == "belt" ? .1 : 0) * (.5 + cal / 100);
            r.use = new[] { y.vol, .35 + hp * .0009 + (drive == "front" ? .35 : 0), lit / 1000 * 1.12, ready ? 0 : vol * R[2], .75 * r.hullMen, basket, mech }; r.used = r.use.Sum();
            if (tur) { r.use2 = new[] { (roof == 1 ? .2 : .13) * r.men, .12 * Math.Pow(cal / 75, 1.5), ready ? vol * .5 : 0 }; r.used2 = r.use2.Sum(); }
            const double S = 7.85; double wm = wl + over;
            r.hull = S * (hf / m * hu / Cs(hsl) * wm / Cs(nose == "pike" ? pk : 0) + hn / m * hl / Cs(lsl) * wl + 2 * hs / m * hu * (len - run / 2) / Cs(sa) + 2 * hd / m * hl * (len - low / 2) + hr / m * (wl * hl + wm * hu) + ht / m * Math.Max(1, (wm - 2 * hu * Tn(sa)) * (len - run) - (tur ? .785 * D * D : 0)) + hb / m * (len * wl + Math.Abs(over) * (len - run)));
            double wd = tur ? D * 1.1 : RoofWide, lg = tur ? D * 1.15 + tb / 100 : (y.x1 - y.x0) / 100, fs = y.blend ? hsl : tfs, side = tur ? tss : sa;
            r.body = S * (1 - .12 * rnd / 100) * (tf / m * wd * (tur ? .5 + tfw / 200 : 1) * th / Cs(fs) + 2 * ts / m * lg * th / Cs(side) + tr / m * wd * .8 * th + (roof == 1 ? tt / m * lg * (wd - th * Tn(side)) * .85 : 0));
            r.mount = r.gun * .55 + r.force * .0022;
            r.trk = (2 * len * 2.25 * t_w * .19 + wheels * 2 * (.05 + t_w * .16)) * Of(Springs, sus)[0] * (lap == 1 ? 1.25 : 1);
            double dry = r.hull + r.body + r.gun + r.mount + hp * E[1] * new[] { 1.5, 1.25, 1, .9, .85 }[e] + .5 + hp * .0016 * Math.Sqrt(B[2]) + (drive == "front" ? .2 + hp * .0012 : 0) + r.ammo / 1000 + lit * .00085 + Crew * .1 + mech * .7 + (tur ? D * D * .2 * Of(Drives, power)[2] : 0);
            double t = r.t = dry * 1.16 + r.trk + .12 * len * wl; r.geared = gear * E[3] * B[1]; r.push = hp * .7457 * B[0] / (t * 9.81 * .034) * 3.6; r.top = Math.Min(r.geared, r.push); r.range = lit / (t * E[2]);
            r.climb = Math.Asin(Math.Max(0, Math.Min(.62, hp * 745.7 * B[0] / (gear / 3.6 / Math.Pow(new[] { 3.0, 4, 5, 6, 6 }[e], 1.15)) / (t * 9810) - .05))) * 180 / Math.PI;
            r.rock = Math.Min(9, r.force * (ride / 100 + hl + hu * .6 + hu * .4 + th * .5) / (t * 9.81 * len * .42) * 5.5); r.turn = tur ? Math.Min(40, Of(Drives, power)[0] * 26 / (1 + (r.body + r.gun + r.mount) / 3.2) / 2.2) : 0;
            double burn = r.shells.Sum(q => q.count * (q.powder + q.filler)), h0 = 1000 * Math.Pow(t / 30, .7) * (1 + .015 * (Crew - 5)) * (et == "diesel" ? 1 : .95) * (tur && power == "hydraulic" ? .96 : 1); r.loss = h0 * R[1] * burn / (burn + 4 * t); r.hits = h0 - r.loss;
            double gunPrice = 50 * Math.Sqrt(r.gun * 1000) * .45 + r.shells.Sum(q => q.count * q.price) + (load == "ram" ? 60 : 0) + stab * 180;
            r.cost = (60 * Of(Joints, armk)[1] + r.hull * 22 * Of(Joints, armk)[1] + r.body * 22 * Of(Joints, armt)[1]) * (hard == 1 ? 1.35 : 1) * (nose == "pike" ? 1.08 : 1) * (1 + .1 * rnd / 100) + hp * .5 * E[4] * new[] { 1.3, 1.15, 1, 1, 1.1 }[e] + 60 * B[2] + gunPrice + r.trk * 28 * Of(Springs, sus)[1] + (tur ? Of(Drives, power)[1] * 60 : 0) + (rack == "wet" ? 80 : 0) + Crew * 25;
            return r;
        }

        public int Seats(out int atGun, out int inHull) { TankFigures r = Run(); int m = 0; while (m < 8 && Beside(m + 1) + .32 * cal <= Have + 10) m++; atGun = m; inHull = r.hullMen + Math.Max(0, (int)Math.Floor((r.room - r.used) / .75 + .001)); return Math.Min(14, atGun + inHull); }

        /// <summary>How high a roof the breech needs to aim that far down, m; and how far down this roof allows.</summary>
        public double Deep(double down) { return (cal < 20 ? .2 : .3) + cal * .0022 + Math.Sin(Rad(down)) * (cal * .006 + Recoil / 100 + .15); }
        public int AimsDown(double most) { int d = (int)most; while (d > 0 && Deep(d) > th) d--; return d; }

        // ---- a change, and what goes with it
        static readonly System.Text.RegularExpressions.Regex ShellKind = new System.Text.RegularExpressions.Regex(@"^a(\d)k$"), ShellAny = new System.Text.RegularExpressions.Regex(@"^a\d");
        void Fit(int i) { double[] h = Of(Shells, Get("a" + i + "k")); Put("a" + i + "l", h[4]); Put("a" + i + "c", h[5]); Put("a" + i + "f", h[6]); if (N("a" + i + "n") == 0) Put("a" + i + "n", 20); }

        void Tidy() { for (int i = 0; i < 4; i++) { double[] h = Of(Shells, Get("a" + i + "k")); Put("a" + i + "n", Math.Min(Many, Math.Max(0, N("a" + i + "n")))); Put("a" + i + "f", Math.Min(h[3], Math.Max(h[2], N("a" + i + "f")))); } }

        public void Set(string key, string value)
        {
            Put(key, value);
            if (key == "cal") { double n = Calibers[0]; foreach (double c in Calibers) if (Math.Abs(c - cal) < Math.Abs(n - cal)) n = c; cal = Math.Abs(n - cal) <= 1 ? n : Round(cal); }
            var kind = ShellKind.Match(key); if (kind.Success) Fit(key[1] - '0');
            Mix mix = Mixes.FirstOrDefault(q => q.id == loads);
            if (key == "loads" && mix != null) { double n = Math.Max(10, Total); for (int i = 0; i < 4; i++) if (i < mix.kinds.Length) { Put("a" + i + "k", mix.kinds[i]); Fit(i); Put("a" + i + "n", Math.Min(Many, Round(n * mix.share[i]))); } else Put("a" + i + "n", 0); }
            else if (ShellAny.IsMatch(key)) loads = "";
            Tidy(); if (key == "load" && cL == 0 && load != "belt") cL = 1;
            if (key == "shape" && Shapes.Any(q => q.id == shape)) { double[] v = Of(Shapes, shape); for (int i = 0; i < 6; i++) Put(ShapeKeys[i], v[i]); } else if (ShapeKeys.Contains(key)) shape = "";
            if (key == "shape") { double low; plan = PlanOf(shape, out low); tlo = low; cup = mant = "auto"; bin = 0; like = ""; }
            if (key == "like") { RealTurret real = RealTurrets.FirstOrDefault(q => q.id == like); if (real != null) Take(real); else like = ""; } else if (key == "plan" || key == "tlo" || key == "cup" || key == "mant" || key == "bin" || ShapeKeys.Contains(key)) { like = ""; if (key == "plan" || key == "tlo") shape = ""; }
            if (key == "wu") wu = Math.Max(wu, Least);
            if (!Turret && cform == "blend") { if (key == "eng" && eng != "rear" || key == "tx" && tx > 1) cform = "step"; else { eng = "rear"; tx = 0; } }
            if (!Turret && cform != "blend")
            {
                // the slider runs over the room behind the crew and the room behind the engine; the engine goes where the casemate is not
                TankLayout l = Lay(); double all = l.front + l.rear, edge = all > 0 ? l.front / all * 100 : 0;
                if (key == "tx") { if (l.canFront && l.canRear) eng = tx <= edge ? "rear" : eng == "rear" ? "mid" : eng; else if (l.canFront) eng = "rear"; else if (l.canRear && eng == "rear") eng = "mid"; }
                else if (key == "eng" && all > 0) { if (eng == "rear") tx = Math.Min(tx, Math.Floor(edge)); else if (tx <= edge) tx = 100; }
                else if (all > 0 && l.canFront && l.canRear) { if (eng == "rear") tx = Math.Min(tx, Math.Floor(edge)); else tx = Math.Max(tx, Math.Min(100, Math.Ceiling(edge + .01))); }
            }
            if (Plates.Contains(key)) amode = "own"; else if (key == "amode" && amode != "own" && af == 0) af = hf; Ratio();
        }

        // ---- what is wrong, each with ways out
        static string Cm(double x) { return Round(x).ToString(Plain) + " cm"; }
        static double Up(double v) { return Math.Round(Math.Ceiling(v * 20) / 20, 2); }
        static string One(double v) { return v.ToString("0.0", Plain); }

        public List<Fault> Faults()
        {
            TankFigures r = Run(); var o = new List<Fault>(); double most = Most, have = Have, need = r.need; string mounted = Turret ? "Turret" : "Casemate"; TankLayout l = r.lay; Func<Action<TankDesign>, bool> fits = with => { TankDesign d = Copy(with); return d.Need() <= have + 10; };
            if (r.tight > 10)
            {
                int shorter = 0; for (int b = (int)bar - 1; b >= 15 && shorter == 0; b--) if (Copy(d => d.bar = b).Need() <= have) shorter = b;
                o.Add(new Fault { tab = "mnt", title = (Turret ? "Ring " : "Hull ") + r.tight + (Turret ? " cm too small for this gun" : " cm too narrow for this gun"), text = Round(cal) + " mm L/" + bar + " with " + r.men + " men needs " + (Turret ? "a ring" : "an inside width") + " of " + need + " cm. " + (Turret && have < ring ? "Your ring is " + ring + ", but the thick sides leave " : "You have ") + have + "." }
                    .Cure(Turret, "Set the ring to " + RingFor(need) + " cm", "ring", RingFor(need)).Cure(!Turret && wu + r.tight / 100 <= 4.6, "Wider upper hull", "wu", Up(wu + r.tight / 100)).Cure(!Turret && trv > 8, "Less traverse", "trv", Math.Max(5, trv - 8)).Cure(two == 0 && fits(d => d.two = 1), "Two-piece ammo", "two", 1)
                    .Cure(cL > 1 && Need(r.men - 1) <= have + 10, "One loader fewer", "cL", cL - 1).Cure(shorter > 0, "Barrel L/" + shorter, "bar", shorter).Cure(rec > 2.5 && fits(d => d.rec = 2.5), "Shorter recoil", "rec", 2.5));
            }
            if (Turret && ring > most)
                o.Add(new Fault { tab = "mnt", title = "Ring " + (ring - most) + " cm wider than the hull allows", text = "This hull has room for a ring of " + most + " cm. Yours is " + ring + "." }
                    .Cure(RoofWide * 100 - 16 < ring && wu + (ring + 16) / 100 - RoofWide <= 4.6, "Widen the upper hull", "wu", Up(wu + (ring + 16) / 100 - RoofWide)).Cure(wl * 130 < ring && ring / 130 <= 2.6, "Widen the lower hull", "wl", Up(ring / 130)).Cure(need <= most && most >= 60, "Ring " + most + " cm", "ring", most));
            if (r.used2 > r.room2 * 1.001)
                o.Add(new Fault { tab = "mnt", title = "Turret " + One(r.used2 - r.room2) + " m³ too cramped", text = "Inside its plates the turret has " + One(r.room2) + " m³, crew and gun need " + One(r.used2) + ". Slopes and thick plates take room." }
                    .Cure(th <= 1.1, "10 cm higher", "th", Math.Round(th + .1, 2)).Cure(tb <= 110, "Longer bustle", "tb", tb + 40).Cure(tss >= 15, "Steeper sides", "tss", tss - 15).Cure(rack == "turret", "Ammo in the hull sides", "rack", "sides").Cure(ring + 15 <= most, "Bigger ring", "ring", ring + 15));
            if (l.missing > .5)
            {
                double wants = len + l.missing / 100, n = Math.Ceiling(wants * 10 + .5) / 10;
                o.Add(new Fault { tab = "hull", title = "Hull " + Math.Ceiling(l.missing) + " cm too short", text = "Crew, engine and " + mounted.ToLowerInvariant() + " can't share a spot. In a row they need " + wants.ToString("0.00", Plain) + " m." }
                    .Cure(n <= 10, "Lengthen the hull", "len", n).Cure(hsl >= 25, "Steeper front plate", "hsl", hsl - 15).Cure(eng != "rear", "Engine in the rear", "eng", "rear").Cure(!Turret && tb > 20, "Shorter casemate", "tb", 10).Cure(hp >= 200, "Smaller engine", "hp", Round(hp * .07) * 10));
            }
            if (r.used > r.room * 1.001)
            {
                double v = r.used - r.room, big = Math.Ceiling((len + v / Math.Max(.5, (wl * hl + Inward * hu) * .85)) * 10) / 10;
                o.Add(new Fault { tab = "hull", title = One(v) + " m³ too much inside", text = "The hull holds " + One(r.room) + " m³, the design needs " + One(r.used) + " m³. Slopes and thick plates take room." }
                    .Cure(big <= 10, "Lengthen the hull", "len", big).Cure(hu <= 1.2, "Raise the upper hull", "hu", Math.Round(hu + .2, 2)).Cure(wu <= 4.2, "Widen the upper hull", "wu", Math.Round(wu + .4, 2)).Cure(lit > 400, "Less fuel", "lit", Round(lit * .06) * 10));
            }
            double deep = Deep(dep);
            if (r.men > 0 && roof == 1 && th < deep - .001)
                o.Add(new Fault { tab = "gun", title = mounted + " " + Math.Ceiling((deep - th) * 100) + " cm too low to aim down " + dep + "°", text = "Aiming down lifts the breech. For " + dep + "° the roof must be " + Cm(deep * 100) + " high, it is " + Cm(th * 100) + "." }
                    .Cure(deep <= 1.2, "Raise the roof", "th", Math.Round(Math.Ceiling(deep * 50) / 50, 2)).Cure(true, "Aim down less", "dep", AimsDown(dep)));
            if (et == "radial" && hl + hu < 1.15) o.Add(new Fault { tab = "eng", title = "Hull too low for a radial engine", text = "A radial engine is 115 cm tall, the hull is " + Cm((hl + hu) * 100) + "." }.Cure(true, "Raise the upper hull", "hu", Up(1.15 - hl)).Cure(true, "V petrol engine", "et", "vee"));
            if (r.men == 0 || cD == 0) o.Add(new Fault { tab = "crew", title = r.men == 0 ? "Nobody at the gun" : "No driver", text = r.men == 0 ? "The gun needs at least one man." : "The tank needs a driver." }.Cure(r.men == 0, "Add a gunner", "cG", 1).Cure(r.men > 0, "Add a driver", "cD", 1));
            if (Crew > 14) o.Add(new Fault { tab = "crew", title = "More than 14 crew", text = "A tank carries at most 14." }.Cure(cL > 0, "One loader fewer", "cL", cL - 1).Cure(cM > 0, "No machine gunners", "cM", 0));
            if (load == "belt" && cal > 57) o.Add(new Fault { tab = "gun", title = "Main gun too large for belts or clips", text = "They work up to 57 mm." }.Cure(true, "Load by hand", "load", "hand"));
            if (Total == 0) o.Add(new Fault { tab = "ammo", title = "No ammo for the main gun", text = "Load some shells." }.Cure(true, "30 shells", "a0n", 30));
            return o;
        }

        /// <summary>Nothing wrong, but worth knowing; or null.</summary>
        public string Advice()
        {
            TankFigures r = Run();
            return r.tight > 0 ? "Cramped: reloads " + Round(100 * Math.Min(1, r.tight / 20)) + " % slower" : r.push < r.geared * .98 ? "Engine too weak for its gearing: " + Round(r.push) + " of " + Round(r.geared) + " km/h" : r.rock > Math.Max(2.5, r.reload) ? "Rocks for " + One(r.rock) + " s after a shot, longer than the reload" : null;
        }
    }
}
