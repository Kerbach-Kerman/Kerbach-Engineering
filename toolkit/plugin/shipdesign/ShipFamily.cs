// The ship designer for the window (../designer/DesignerWindow.cs): its tabs, choices, drawing, figures and the damage test, after the mock-up (mockup/ship-window.js).
// The rules are in ShipDesign.cs, the shapes in ShipBuilder.cs. Nothing here knows KSP: the host gives the player's presets and saved craft.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class ShipFamily : DesignFamily
    {
        public static readonly ShipFamily One = new ShipFamily();
        /// <summary>The player's presets: name, design. The saved craft that can come aboard: sizes and weight.</summary>
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();
        public Func<List<Plane>> Hangared = () => new List<Plane>();
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        static readonly string[] Real = ShipDesign.Ships.Select(s => ShipDesign.Parse(s.set).ToString()).ToArray();
        static readonly int[] Big = { 0, 152, 203, 234, 254, 283, 305, 356, 381, 406, 457 }, Flak = { 76, 88, 100, 105, 114, 120, 127, 133 };
        static readonly string[][] Mixes = { new[] { "No big guns", "0", "2", "0", "0", "0" }, new[] { "Lexington, 1927", "203", "2", "4", "0", "0" }, new[] { "Akagi, 1927", "203", "2", "0", "2", "6" }, new[] { "Cruiser study, 1930", "152", "3", "0", "3", "0" } };

        public override string Header { get { return "SHIP DESIGNER"; } }
        public override string FirstTab { get { return "real"; } }
        public override float High { get { return 244; } }
        public override float NameWide { get { return 124; } }
        public override float SlideWide { get { return 200; } }

        string textOf; ShipDesign last; ShipFigures ran; List<ShipFault> wrong;
        ShipDesign D(string design) { if (last == null || textOf != design) { last = ShipDesign.Parse(design); ran = last.Figures(); wrong = last.Faults(ran); textOf = design; } return last; }

        public override string Name(string design)
        {
            string plain = D(design).ToString(); int i = Array.IndexOf(Real, plain); if (i >= 0) return ShipDesign.Ships[i].title;
            foreach (var p in Own()) if (ShipDesign.Parse(p.Value).ToString() == plain) return p.Key;
            return "Carrier, " + Many(Math.Round(ran.t / 1000) * 1000) + " t";
        }

        // ---- choices

        static int Near(int[] list, double v) { int best = 0; for (int i = 1; i < list.Length; i++) if (Math.Abs(list[i] - v) < Math.Abs(list[best] - v)) best = i; return best; }
        static bool Aboard(string key, out int i) { i = -1; return key.StartsWith("own", StringComparison.Ordinal) && int.TryParse(key.Substring(3), out i); }

        public override string Get(string design, string key)
        {
            ShipDesign d = D(design); int i;
            switch (key)
            {
                case "preset": return d.ToString();
                case "isle": return d.side == "none" ? "none" : d.sty;
                case "bcat": return Near(Big, d.bc).ToString(Plain);
                case "hcat": return Near(Flak, d.hc).ToString(Plain);
                case "mix": return (Array.FindIndex(Mixes, m => Num(m[1]) == d.bc && (d.bc == 0 || Num(m[2]) == d.bt) && Num(m[3]) == d.bi && Num(m[4]) == d.bo && Num(m[5]) == d.bs)).ToString(Plain);
                case "kind": return kind; case "minute": return (at / end * 1000).ToString("0", Plain); case "hit": case "lesson": case "craftin": case "time": return "";
            }
            if (Aboard(key, out i)) { var all = d.Saved(); return i < all.Count ? all[i].Value.ToString(Plain) : "0"; }
            return d.Get(key);
        }

        static double Num(string v) { double n; return double.TryParse(v, NumberStyles.Float, Plain, out n) ? n : 0; }

        public override string Set(string design, string key, string value)
        {
            int i;
            switch (key)
            {
                case "preset": Mend(); return ShipDesign.Parse(value).ToString();
                case "kind": if (kind != value) { kind = value; seen++; } return design;
                case "hit": Struck(value); return design;
                case "time": if (value == "play") { if (at >= end) at = 0; Run(true); } else Run(false); seen++; return design;
                case "minute": Run(false); at = Num(value) / 1000 * end; seen++; return design;
                case "lesson": int cut = value.IndexOf(':'); if (cut < 0) return design; at = 0; Run(true); return Set(design, value.Substring(0, cut), value.Substring(cut + 1));
            }
            ShipDesign d = ShipDesign.Parse(design);
            if (Aboard(key, out i)) { var all = d.Saved(); if (i >= all.Count) return design; int n = (int)Num(value); if (n > 0) all[i] = new KeyValuePair<Plane, int>(all[i].Key, n); else all.RemoveAt(i); d.Saved(all); }
            else if (key == "craftin")
            {
                Plane p = Hangared().FirstOrDefault(c => c.key == value); if (p == null) return design; var all = d.Saved(); string title = Clean(p.title); int old = all.FindIndex(c => c.Key.title == title);
                if (old >= 0) all[old] = new KeyValuePair<Plane, int>(p, all[old].Value + 1); else all.Add(new KeyValuePair<Plane, int>(p, 1)); d.Saved(all);
            }
            else if (key == "isle") { if (value == "none") { if (d.side != "none") d.sty = "jp"; d.side = "none"; } else { if (d.side == "none") { d.side = "star"; d.fun = "island"; } d.sty = value; } }
            else if (key == "mix") { i = (int)Num(value); if (i < 0 || i >= Mixes.Length) return design; string[] m = Mixes[i]; d.bc = Num(m[1]); d.bt = (int)Num(m[2]); d.bi = (int)Num(m[3]); d.bo = (int)Num(m[4]); d.bs = (int)Num(m[5]); if (d.bi > 0 && d.side == "none") d.side = "star"; }
            else if (key == "bcat" || key == "hcat") { int[] list = key == "bcat" ? Big : Flak; i = Math.Max(0, Math.Min(list.Length - 1, (int)Num(value))); if (key == "hcat") d.hc = list[i]; else { d.bc = list[i]; if (d.bc > 0 && d.bi + d.bo + d.bs == 0) { if (d.side == "none") d.bo = 1; else d.bi = 1; } } }
            else
            {
                // a wider hull has a wider hangar
                if (key == "bwl" && Num(value) > 0) d.hw = Math.Min(38, Math.Round(d.hw * Num(value) / d.bwl * 100) / 100);
                d.Put(key, value);
            }
            d.Tidy(); return d.ToString();
        }
        static string Clean(string name) { return new string(name.Where(x => ";,:=_{}".IndexOf(x) < 0).ToArray()); }

        // ---- the damage test: what has hit her, the minute that is looked at. Belongs to the window, not to the design

        readonly List<ShipHit> hits = new List<ShipHit>(); string kind = "torpedo", open = "real"; double at, end = 240; bool play; float clock; int seen;
        public override int Seen
        {
            get
            {
                // the test runs for about seven seconds, whatever time it covers; twelve pictures a second are enough
                if (play) { float now = Time.realtimeSinceStartup; if (now - clock >= .08f) { at = Math.Min(end, at + end * Math.Min(.25f, now - clock) / 7); clock = now; seen++; if (at >= end) play = false; } }
                return seen;
            }
        }
        void Run(bool on) { play = on; if (on) clock = Time.realtimeSinceStartup; }
        void Mend() { hits.Clear(); at = 0; play = false; seen++; }
        void Struck(string where)
        {
            if (where == "mend") { Mend(); return; } string[] w = where.Split(';'); if (w.Length != 2 || hits.Count >= 20) return;
            double x = w[0] == "next" ? new[] { 0, .35, -.35, .6, -.6 }[hits.Count % 5] : Num(w[0]);
            hits.Add(new ShipHit { at = Math.Max(-.98, Math.Min(.98, x)), side = w[1] == "-1" ? -1 : 1, bomb = kind != "torpedo", pierces = kind == "ap" }); at = 0; Run(true); seen++;
        }
        public override void Show(string tab) { if (tab != "dmg") play = false; open = tab; }

        // what the hits lead to, worked out once for each design and set of hits
        string testOf; double lostAt; bool saved; List<ShipLesson> lessons; ShipState final; List<Curve> curves;
        void Test(ShipDesign d, ShipFigures r)
        {
            string of = d + "|" + string.Join(" ", hits.Select(h => h.at.ToString("0.###", Plain) + h.side + h.bomb + h.pierces).ToArray()); if (of == testOf) return;
            testOf = of; lessons = d.Lessons(hits, out lostAt, out saved); end = lostAt > 0 ? Math.Max(20, lostAt * 1.25) : 240; at = Math.Min(at, end); final = d.Afloat(r, hits, lostAt > 0 ? lostAt : double.PositiveInfinity);
            const int N = 48; var all = Enumerable.Range(0, N).Select(i => d.Afloat(r, hits, (i + .5) / N * end)).ToList(); double most = Math.Max(1, final.w) * 1.15; Func<string, int, Func<ShipState, double>, Curve> curve = (title, color, f) => new Curve { title = title, color = color, values = all.Select(s => (float)f(s)).ToArray() };
            curves = new List<Curve> { curve("Water", 0x4aa3c9, s => s.w / most), curve("List", 0xf2c230, s => Math.Abs(s.list) / 35) };
            if (hits.Any(h => h.bomb)) { curves.Add(curve("Fire", 0xff8f3a, s => s.fire / 1.5)); curves.Add(curve("Hit points", 0x9fd08c, s => s.hp / r.hp)); }
        }

        /// <summary>The ship at this moment of the test. Once lost, she goes on leaning or sinking until the end.</summary>
        ShipState Now(ShipDesign d, ShipFigures r, out bool gone)
        {
            Test(d, r); ShipState a = d.Afloat(r, hits, at); gone = lostAt > 0 && at >= lostAt; if (!gone) return a;
            double e = Math.Min(1, (at - lostAt) / Math.Max(1, end - lostAt)), side = a.list < 0 ? -1 : 1; if (final.lost == "capsizes") { a.list += side * e * (165 - Math.Abs(a.list)); a.sink += e * 6; } else a.sink += e * 24; a.kn = 0; return a;
        }

        // ---- rows

        static string N(double v, string how = "0.##") { return v.ToString(how, Plain); }
        static string Many(double v) { return Math.Round(v).ToString("#,0", Plain); }
        static string M(double v) { return v.ToString("0.0", Plain) + " m"; }
        static string B(string t) { return "<b>" + t + "</b>"; }
        static string Span(double m) { return m < 1 ? "at once" : m < 90 ? N(m, "0") + " min" : N(Math.Floor(m / 60)) + " h " + N(Math.Floor(m % 60), "0") + " min"; }
        static string Pays(string gain, string pay) { return "+ " + gain + "   − " + pay; }
        static Row Pick(string key, string title, string below, params Option[] options) { return new Row { key = key, title = title, options = options.ToList(), below = below }; }
        static Row Slide(string key, string title, double least, double most, double step, string text, string below) { return new Row { key = key, title = title, least = (float)least, most = (float)most, step = (float)step, text = text, below = below }; }
        static Row Say(string text) { return new Row { note = true, text = text }; }
        static Option O(object value, string title) { return new Option(value, title); }
        static Option[] Numbers(int from, int to) { return Enumerable.Range(from, to - from + 1).Select(i => O(i, N(i))).ToArray(); }
        static string Turrets(int n) { return B(N(n)) + (n == 1 ? " turret" : " turrets"); }
        static string Most(params string[] parts) { return string.Join(", ", parts.Where(p => p != null).ToArray()); }

        public override List<DesignTab> Tabs(string design)
        {
            ShipDesign d = D(design); ShipFigures r = ran; var tabs = new List<DesignTab>(); List<Row> t = null; Action<string, string> tab = (id, title) => { var n = new DesignTab { id = id, title = title }; tabs.Add(n); t = n.rows; };

            tab("real", "Real carriers");
            t.Add(new Row { key = "preset", search = true, options = ShipDesign.Ships.Select((s, i) => new Option(Real[i], s.title, "Really " + Many(s.real[0]) + " t, " + N(s.real[2]) + " knots, " + s.year) { era = s.era, country = s.country }).Concat(Own().Select(p => Mine(p))).ToList() });

            tab("hull", "Hull");
            t.Add(Slide("lwl", "Length", 120, 330, 1, B(N(d.lwl, "0") + " m"), Pays("room for flight deck, hangar and machinery", "weight, cost, wider turns")));
            t.Add(Slide("bwl", "Beam", 16, 45, .1, B(M(d.bwl)), Pays("stability, deeper torpedo protection, tighter turns", "weight, cost")));
            t.Add(Slide("hgt", "Height", 12, 36, .1, B(M(d.hgt)) + " from keel to deck", Pays("hangar and deck stay clear of the water", "stability, weight")));
            t.Add(new Row { title = "Draft", text = B(M(r.T)) + ", at most 12.5. The deck is " + M(r.free) + " above the water", below = "Moves by itself with her weight and size" });
            t.Add(Slide("ball", "Ballast", 0, 10, .5, d.ball > 0 ? B(N(d.ball) + " %") + " of her weight, " + Many(r.ballast) + " t" : "None", Pays("stability, without a wider hull", "weight, speed")));
            t.Add(Pick("bow", "Bow", Pays("looks, as KSP has no waves", "closed: a little weight"), O("open", "Open"), O("closed", "Closed up to the deck")));
            t.Add(Say((r.worst.Count > 0 ? "What sits high and works against her stability: " + string.Join(" and ", r.worst.Select(w => w.Key).ToArray()) + ". " : "Nothing heavy sits high up. ") + "At full speed and full rudder she leans " + N(r.lean, "0") + "°."));

            tab("deck", "Flight deck");
            t.Add(Slide("fl", "Length", 100, 350, 1, B(N(d.fl, "0") + " m") + (r.cut > 1 ? ", " + N(r.fl, "0") + " m behind the bow guns" : ""), Pays("heavier aircraft roll off without a catapult, more stand on deck", "weight high up")));
            t.Add(Slide("fw", "Width", 18, 80, .5, B(N(d.fw) + " m"), Pays("larger wingspans, more take off side by side and stand on deck", "weight high up")));
            t.Add(Pick("ang", "Landing deck", Pays("angled: aircraft land faster and without a barrier", "angled: a much wider deck"), O(0, "Straight"), O(8, "Angled 8°"), O(10.5, "Angled 10.5°")));
            string abreast = string.Join(", ", r.group.Where(g => g.wide > 0).Select(g => g.wide + " × " + g.t.title).ToArray());
            t.Add(Say(M(r.clear) + " are free" + (d.side == "none" ? "" : " beside the island") + ". That is the widest wing that can take off" + (abreast == "" ? "" : ", and so many at once: " + abreast) + ". Aircraft have " + N(r.run, "0") + " m to roll off."));

            tab("hangar", "Hangar and lifts");
            t.Add(Pick("lev", "Hangars", Pays("two: nearly twice the aircraft under cover", "two: the lower floor is close to the water"), O(1, "One"), O(2, "Two, one above the other")));
            t.Add(Slide("hl", "Hangar length", 40, 260, 1, B(N(d.hl, "0") + " m") + (d.hl - r.hl > 1 ? ", " + N(r.hl, "0") + " m left by the big guns" : ""), Pays("aircraft under cover, out of the way of the flying", "weight")));
            t.Add(Slide("hh", "Hangar height", 4.4, 8, .1, B(M(d.hh)), Pays("taller aircraft fit", "the floor comes closer to the water")));
            t.Add(Pick("sides", "Hangar sides", Pays("open: engines warm up below, blast and heat escape", "closed: weigh more, but keep water out when she leans"), O("open", "Open, rolling doors"), O("closed", "Closed")));
            t.Add(Pick("lc", "Lifts, middle", Pays("faster launch and landing", "weight"), Numbers(0, 3))); t.Add(Pick("le", "Lifts, deck edge", Pays("faster still, as they don't stop the flying", "weight, room for guns along the edge"), Numbers(0, 4)));
            if (d.le > 0) t.Add(Pick("lf", "Edge lifts are", Pays("sticking out: clear of the flying, quickest", "sticking out: no guns at the edge beside them"), O(0, "Sticking out"), O(1, "Within the deck, flush with its edge")));
            t.Add(Slide("lsz", "Size of lifts", 8, 24, .1, B(M(d.lsz) + " by " + M(d.lsz * .9)) + ", carry " + N(r.liftCap, "0") + " t", Pays("larger and heavier aircraft fit", "weight")));
            t.Add(Say("The hangar floor is " + M(r.floor) + " above the water. " + r.below + " aircraft stand below and " + r.deck + " on deck."));

            tab("planes", "Aircraft"); int n_ = 0;
            foreach (var c in d.Saved()) t.Add(Fleet(d, r, c.Key, "own" + n_++, c.Value)); foreach (Plane p in ShipDesign.Types) t.Add(Fleet(d, r, p, p.key, (int)d.N(p.key)));
            t.Add(Slide("str", "Fuel and bombs", 2, 20, 1, "For " + B(N(d.str)) + " strikes, " + Many(r.stores) + " t", Pays("she fights longer before she has to restock", "weight, room for the crew, feeds a fire")));
            t.Add(Say("She is always weighed with every aircraft aboard, fueled and armed: " + Many(r.planes) + " t. Folded wings count where the real ones had them. Used: " + Many(r.usedH) + " of " + Many(r.roomH) + " m² in the hangar, " + Many(r.usedD) + " of " + Many(r.roomD) + " on deck."));

            tab("craft", "Saved craft");
            t.Add(new Row { key = "craftin", search = true, options = Hangared().Select(p => { var g = new PlaneFit { t = p, n = 1 }; d.Fits(r, g); return new Option(p.key, p.title, M(p.span) + " by " + M(p.len) + ", " + M(p.high) + " high, " + N(p.t, "0.0") + " t" + (g.hangar != "" && g.deck != "" ? ". Has no place aboard" : (g.hangar != "" ? ". Only on deck" : "") + (g.fly != "" ? ". Can't take off" : ""))); }).ToList() });

            tab("isl", "Island");
            t.Add(Pick("isle", "Island", Pays("directs the flying, carries radar and turrets", "width and room on deck"), new[] { O("none", "No island") }.Concat(ShipDesign.Styles.Select(s => O(s.key, s.title))).ToArray()));
            if (d.side != "none") { ShipDesign.Style now = ShipDesign.StyleOf(d.sty); t.Add(Say("After " + now.after + "." + (now.ours == "" ? "" : " Our own guess: " + now.ours + ".") + " The country is only looks.")); t.Add(Pick("side", "Stands on", null, O("star", "Starboard"), O("port", "Port"))); }
            if (d.side != "none") t.Add(Slide("il", "Island size", 8, 50, 1, B(N(d.il, "0") + " m") + " long", Pays("quicker launch and landing, radar sees further", "width and room on deck, weight high up")));
            if (d.side != "none") t.Add(Pick("fun", "Funnel", Pays("in the island: clears the deck edge", "in the island: room for parked aircraft"), O("island", "In the island"), O("side", "Bent over the side"), O("apart", "By itself"))); if (d.side != "none" && d.fun == "apart") t.Add(Say("The funnel stands by itself behind a short island, as on the Lexington of 1927. Both share the island's length."));
            if (d.side == "none") t.Add(Pick("sty", "Funnels like", null, ShipDesign.Styles.Select(s => O(s.key, s.title)).ToArray()));
            if (d.side != "none") t.Add(Pick("radar", "Radar", Pays("attackers are seen earlier", "needs an island, research"), O(0, "None"), O(1, "Air search"), O(2, "Air search and height")));
            if (d.side == "none") t.Add(Say("As on Ryūjō and Zuihō: " + (d.bow == "closed" ? "the bridge and the flying officer are on a platform at the deck's edge" : "the bridge sits under the front of the flight deck, and the flying is directed from a platform at its edge") + ". That is slower. There is no radar, and the funnel is bent over the side."));

            tab("arm", "Armor");
            t.Add(Slide("belt", "Belt", 0, 410, 1, Plate(d.belt), Pays("stops shells at the waterline, hit points", "weight, cost"))); t.Add(Slide("fd", "Flight deck", 0, 90, 1, d.fd < 15 ? "None, wooden" : Plate(d.fd), Pays("bombs bounce off, flying goes on", "stability, fewer aircraft for the weight")));
            t.Add(Slide("hdk", "Hangar deck", 0, 90, 1, Plate(d.hdk), Pays("bombs burst in the hangar, not below it", "stability, weight"))); t.Add(Slide("mdk", "Armor deck", 0, 200, 1, Plate(d.mdk), Pays("the machinery survives bombs", "weight")));
            t.Add(Slide("tb", "Torpedo bulkhead", 0, 90, 1, Plate(d.tb), Pays("torpedo holes open fewer rooms", "weight"))); t.Add(Say("Belt and decks cover the middle 60 % of the ship: machinery, magazines and aviation fuel. The tab Test damage shows what stops a bomb."));

            tab("comp", "Compartments");
            t.Add(Slide("bulk", "Bulkheads", 6, 30, 1, B(N(d.bulk)) + ", rooms " + N(d.lwl / (d.bulk + 1), "0") + " m long", Pays("a hole floods less of her", "a little weight")));
            t.Add(Slide("lay", "Side layers", 0, 5, 1, d.lay == 0 ? "The plating only" : B(N(d.lay)) + (d.lay > 2 ? ", stop a torpedo" : ""), Pays("three or more keep a torpedo out of the machinery", "less room for the crew")));
            t.Add(Pick("pump", "Pumps", Pays("throw water out and level her, while she has power", "research"), O(0, "Few"), O(1, "Normal"), O(2, "Many, with counterflooding"))); t.Add(Pick("skill", "Crew", Pays("stops leaks, launches faster", "cost"), O(1, "Green"), O(2, "Trained"), O(3, "Veteran")));
            t.Add(Say("She takes " + r.torps + (r.torps == 1 ? " torpedo" : " torpedoes") + " on one side before she is lost. Her crew works at " + N(r.eff * 100, "0") + " %: " + (r.ease < .8 ? "they live crowded, and a bigger ship or fewer guns and aircraft would help." : r.ease < 1 ? "their quarters are tight, as on most warships." : "they have room to live.")));

            tab("mach", "Machinery");
            t.Add(Pick("eng", "Engine", Pays("better ones are lighter and burn less", "cost, research"), O("recip", "Steam pistons"), O("turb", "Geared turbines"), O("high", "High-pressure turbines")));
            t.Add(Slide("shp", "Power", 5000, 300000, 1000, B(Many(d.shp)) + " horsepower", Pays("speed", "weight, fuel, cost, length of the hull"))); t.Add(Pick("shafts", "Propellers", Pays("a hit at the stern takes less of her speed, tighter turns", "a little weight"), Numbers(1, 4)));
            t.Add(Pick("units", "Layout", Pays("separate: one hit can't take all power from engines and pumps", "separate: cost, and 15 % more length"), O(0, "Boilers together"), O(1, "In separate units")));
            t.Add(Slide("range", "Range", 4000, 20000, 100, B(Many(d.range) + " nm") + (r.range < d.range * .995 ? ", " + Many(r.range) + " left by magazines" : ""), Pays("longer voyages without a tanker", "weight"))); t.Add(Say("The machinery takes " + N(r.plant, "0") + " m of the hull, " + N(.44 * d.lwl, "0") + " m at most."));

            tab("guns", "Guns");
            t.Add(Pick("mix", "Big guns like", null, Mixes.Select((m, i) => O(i, m[0])).ToArray()));
            t.Add(Slide("bcat", "Big guns", 0, Big.Length - 1, 1, d.bc > 0 ? B(N(d.bc) + " mm") : "None", Pays("she can fight ships herself", "stability, hangar, flight deck, crew, range, cost")));
            if (d.bc > 0)
            {
                t.Add(Pick("bt", "In each turret", Pays("broadside", "weight high up, a wider ring"), O(1, "One"), O(2, "Two"), O(3, "Three"))); t.Add(Slide("bi", "Beside the island", 0, 4, 1, Turrets(d.bi), Pays("fire ahead, astern and to her own side", "stability, hangar length, deck space")));
                t.Add(Slide("bo", "On the bow", 0, 3, 1, Turrets(d.bo), Pays("free field of fire ahead", "each shortens flight deck and hangar"))); t.Add(Slide("bs", "In the hull's side", 0, 10, 1, B(N(d.bs)) + " single", Pays("flight deck stays free", "half of them fire to each side, narrow hangar, openings near the water")));
                if (r.turrets > 0) Against(t, d, r);
            }
            t.Add(Slide("hcat", "Anti-aircraft guns", 0, Flak.Length - 1, 1, B(N(d.hc) + " mm"), Pays("reach higher and hit harder", "weight, slower to load")));
            t.Add(Slide("h1", "Single mounts", 0, 20, 1, B(N(d.h1)) + " at the deck edge", Pays("defense against aircraft", "deck edge, crew, one part each"))); t.Add(Slide("h2", "Twin mounts", 0, 12, 1, B(N(d.h2)), Pays("twice the guns for one part", "weight high up")));
            if (d.side != "none") t.Add(Pick("h2p", "Twins stand", Pays("island: free deck edge, fire over the deck", "island: deck space, stability"), O("edge", "At the deck edge"), O("isl", "Beside the island")));
            if (d.h1 > 0) t.Add(Pick("e1", "Single mounts are", Pays("closed: load faster, protect their crew", "closed: heavier, so fewer shells"), O(0, "Open"), O(1, "In a closed house"))); if (d.h2 > 0) t.Add(Pick("e2", "Twin mounts are", Pays("closed: load faster, protect their crew", "closed: heavier, so fewer shells"), O(0, "Open"), O(1, "In a closed house")));
            if (d.h1 + d.h2 > 0) t.Add(Say(d.Fires ? "Each of these mounts is a part of its own that turns and fires. Her other guns are only shapes so far." : "Mounts of less than 100 mm are only shapes: they don't fire."));
            t.Add(Slide("mb", "37 to 40 mm", 0, 100, 2, B(N(d.mb)) + " barrels", Pays("defense at middle range", "weight, crew"))); t.Add(Slide("lb", "20 to 25 mm", 0, 140, 2, B(N(d.lb)) + " barrels", Pays("last defense, cheap", "crew")));
            t.Add(Say("All guns against aircraft fire " + Many(r.flak / 1000) + " t of shells a minute. The light ones are " + r.bat + " parts, set by the window."));

            tab("air", "Flight gear");
            t.Add(Pick("cat", "Catapults", Pays("heavy aircraft and jets take off from a short deck", "weight, research"), O("none", "None"), O("hyd", "Hydraulic"), O("steam", "Steam"))); if (d.cat != "none") t.Add(Pick("nc", "Number", Pays("faster launch", "weight"), Numbers(1, 4)));
            t.Add(Slide("wires", "Arrestor wires", 0, 16, 1, B(N(d.wires)), Pays("landings go faster, as fewer have to try again", "each takes deck from the parked ones"))); t.Add(Pick("barr", "Barrier", Pays("straight deck: landings go on while aircraft stand ahead", "damages the one that lands in it"), O(0, "None"), O(1, "Yes")));
            t.Add(Pick("park", "Parked aircraft", Pays("on deck: many more aircraft, launched sooner", "on deck: a bomb finds them"), O(0, "Hangar only"), O(1, "Also on deck")));
            t.Add(Say("First strike: " + (double.IsInfinity(r.launch) ? "these aircraft can't take off." : r.strike + " aircraft in the air after " + Span(r.launch) + ".") + " Landing aircraft need a small hook part."));

            tab("dmg", "Test damage"); Damage(t, d, r);
            return tabs;
        }

        static string Big1(string t) { return t == "" ? t : char.ToUpperInvariant(t[0]) + t.Substring(1); }
        static string Plate(double mm) { return mm < .5 ? "None" : B(N(mm, "0") + " mm"); }
        Option Mine(KeyValuePair<string, string> p) { ShipDesign o = ShipDesign.Parse(p.Value); ShipFigures f = o.Figures(); return new Option(o.ToString(), p.Key, Many(f.t) + " t, " + N(f.kn, "0.0") + " knots, " + f.air + " aircraft") { era = Math.Max(0, Need(o)), country = "Yours" }; }
        // the era of its latest option
        static int Need(ShipDesign d) { return d.cat == "steam" || d.ang > 0 || d.eng == "high" || d.radar > 1 ? 4 : d.pump > 1 ? 3 : d.radar > 0 || d.le > 0 ? 2 : 1; }

        static Row Fleet(ShipDesign d, ShipFigures r, Plane p, string key, int n)
        {
            PlaneFit g = r.group.FirstOrDefault(x => x.n > 0 && (p.saved ? x.t.saved && x.t.title == p.title : x.t.key == p.key)); if (g == null) { g = new PlaneFit { t = p }; d.Fits(r, g); }
            string where = Most(g.below > 0 ? g.below + " below" : null, g.on > 0 ? g.on + " on deck" : null, g.over > 0 ? g.over + " too many" : null);
            string not = Most(g.hangar != "" ? "not in the hangar: " + g.hangar : null, g.deck != "" && g.hangar != "" ? "not on deck: " + g.deck : null, g.fly != "" && (g.hangar == "" || g.deck == "") ? "can't take off: " + g.fly : null);
            return Slide(key, p.title.Length > 17 ? p.title.Replace("Biplane torpedo bomber", "Biplane bomber").Replace("Twin-engined fighter", "Twin-eng. fighter") : p.title, 0, 120, 1, B(N(n)) + (n == 0 ? "" : ": " + where), M(p.span) + " wide" + (p.fold < p.span ? " (" + M(p.fold) + " folded)" : "") + ", " + M(p.len) + " long, " + M(p.high) + " high, " + N(p.t, "0.0") + " t" + (not == "" ? "" : ". " + Big1(not)));
        }

        // what the big guns cost her: the same ship without them
        static void Against(List<Row> t, ShipDesign d, ShipFigures r)
        {
            ShipDesign b = d.Copy(x => x.bc = 0); ShipFigures q = b.Figures(); double wide = d.Widened();
            t.Add(Say("The big guns weigh " + Many(r.big) + " t with armor, magazines and hoists. Each turret turns on a ring of " + M(r.ring) + ". Broadside " + Many(r.broad) + " kg. Without them she is " + Many(r.t - q.t) + " t lighter, " + N(q.kn - r.kn, "0.0") + " knots faster, has " + N(q.hl - r.hl, "0") + " m more hangar" + (q.fl - r.fl >= 1 ? ", " + N(q.fl - r.fl, "0") + " m more flight deck" : "")
                + " and room for " + (q.room - r.room) + " more aircraft, leans " + N(q.lean, "0") + "° instead of " + N(r.lean, "0") + "° in a turn and takes " + q.torps + " torpedoes instead of " + r.torps + "."));
            if (wide > d.bwl) t.Add(Pick("bwl", "As steady again", null, O(wide, "Widen her to " + M(wide)))); else if (wide == 0) t.Add(Say("No beam up to 45 m would make her as steady as without them."));
        }

        void Damage(List<Row> t, ShipDesign d, ShipFigures r)
        {
            bool bomb = kind != "torpedo"; t.Add(Pick("kind", "Hit her with a", null, O("torpedo", "Torpedo"), O("ap", "Armor-piercing bomb"), O("he", "High-explosive bomb")));
            t.Add(Pick("hit", "Where", null, bomb ? new[] { O("-.08;1", "Amidships"), O(".35;1", "Forward") } : new[] { O("next;-1", "To port"), O("next;1", "To starboard") })); if (hits.Count > 0) t.Last().options.Add(O("mend", "Mend her"));
            if (hits.Count == 0) { t.Add(Say("Nothing has hit her yet. Click the drawing where the " + (bomb ? "bomb" : "torpedo") + " should strike. Water then runs in, the crew stops leaks, the pumps throw water out. Bombs start fires, which burn hit points and keep the crew from the leaks. You see whether she lives, and which choice decided it.")); return; }
            bool gone; ShipState a = Now(d, r, out gone); bool torp = hits.Any(h => !h.bomb);
            string word = lostAt > 0 ? gone ? "She " + final.lost + " after " + Span(lostAt) + ": " + (final.why == "" ? "she could carry no more" : final.why) + (final.fire > .1 && final.lost != "burns out" ? ", while a fire kept the crew from the leaks" : "") + "." : (final.lost == "burns out" ? "The fire is winning, " : Math.Abs(a.list) > 12 ? "She leans hard, " : "Water is gaining, ") + "and she will be lost after " + Span(lostAt) + "."
                : at < 20 ? torp ? "Water is running in." : a.fire > .02 ? "She is on fire." : "She shrugs it off." : (a.fire > .02 ? "She burns, but the crew is winning. " : "") + "She stays afloat, leaning " + N(Math.Abs(final.list), "0") + "°" + (final.kn < 1 ? ", but lies dead in the water." : " and making " + N(final.kn, "0") + " knots.");
            t.Add(Slide("minute", "Time", 0, 1000, 1, B(Span(at)), null)); t.Add(Pick("time", "", null, play ? O("stop", "Stop") : O("play", "Play again"))); t.Last().text = word; if (word.Length > 52) { t.Last().text = null; t.Add(Say(word)); }
            foreach (Curve c in curves) c.marks = lostAt > 0 ? new[] { (float)(at / end), (float)(lostAt / end) } : new[] { (float)(at / end) };
            curves[0].title = "Water: " + Many(a.w) + " t"; curves[1].title = "List: " + N(Math.Abs(a.list), "0") + "°" + (Math.Abs(a.list) < .5 ? "" : a.list > 0 ? " to starboard" : " to port"); if (curves.Count > 2) { curves[2].title = "Fire: " + (a.fire < .02 ? "out" : a.fire < .3 ? "small" : a.fire < .8 ? "spreading" : "whole hangar"); curves[3].title = "Hit points: " + Many(a.hp); }
            t.Add(new Row { curves = curves });
            t.Add(Say((gone ? "" : "She makes " + N(a.kn, "0") + " of " + N(r.kn, "0") + " knots" + (a.power >= 1 ? ". " : a.power > 0 ? ", with half her machinery. " : ", all machinery is dead. ")) + Many(a.hp) + " of " + Many(r.hp) + " hit points left." + (a.burnt > 0 ? " " + a.burnt + " aircraft burnt." : "") + (torp ? " Through the hole came " + Many(a.through) + " t, through torn walls " + Many(a.leak) + ". The crew stopped " + Many(a.stopped) + ", the pumps threw out " + Many(a.pumped) + "." : "")));
            foreach (string b in a.bombs.Distinct()) t.Add(Say(b));
            if (lostAt > 0)
            {
                if (lessons.Count == 0) { t.Add(Say("No single change would have helped much against so many hits.")); return; }
                t.Add(Say(saved ? "Any one of these would have saved her:" : "Nothing single would have saved her. These keep her up longer:")); t.Add(Pick("lesson", "Give her", null, lessons.Select(c => O(c.key + ":" + c.value, Big1(c.text) + (c.at > 0 ? ", " + Span(c.at) : ""))).ToArray()));
            }
            else t.Add(Say(lessons.Count > 0 ? "What saved her: " + string.Join(", ", lessons.Select(c => c.text).ToArray()) + ". Without " + (lessons.Count > 1 ? "any one of them" : "that") + " she would have been lost." : "She would have lived through this with weaker protection too. Hit her again."));
        }

        // ---- dials, bars, faults

        public override List<Dial> Figures(string design)
        {
            D(design); ShipFigures r = ran; Func<string, double, string, int, int, Dial> dial = (title, v, unit, places, better) => new Dial(title, (float)v, unit, places) { better = better };
            Func<string, double, Dial> wait = (title, v) => { Dial o = dial(title, v, " min", 0, -1); o.text = double.IsInfinity(v) ? "never" : Span(v); return o; };
            return new List<Dial> { dial("Weight", r.t, " t", 0, -1), dial("Speed", r.kn, " kn", 1, 1), dial("Turning circle", r.turn, " m", 0, -1), dial("Aircraft", r.air, "", 0, 1), wait("Launch strike", r.launch), wait("Land it again", r.land),
                dial("Hit points", r.hp, "", 0, 1), dial("Torpedoes", r.torps, "", 0, 1), dial("Crew works at", r.eff * 100, " %", 0, 1), dial("Attack warning", r.warn, " min", 0, 1), dial("Parts", r.parts, "", 0, -1), dial("Cost", r.cost / 1e6, " M", 2, -1) };
        }

        static readonly string[] Loads = { "Hull", "Armor", "Engines", "Fuel", "Guns", "Aircraft", "Ballast" };
        static readonly int[] LoadColors = { 0xa9b5a0, 0xc9d0da, 0xa8533c, 0xd08a3a, 0xc9b84a, 0x6fb35a, 0x6b7fa0 };
        public override List<RoomBar> Bars(string design)
        {
            ShipDesign d = D(design); ShipFigures r = ran; double can = 1.025 * d.lwl * d.bwl * d.cb * 12.5;
            string steady = r.gm < .8 ? "would roll over" : r.gm < 1.1 ? "tender" : r.gm < 3.5 ? "steady" : "very steady";
            return new List<RoomBar> {
                new RoomBar { title = "Weight", room = can, uses = Loads, use = new[] { r.hull, r.armor, r.machinery, r.fuel, r.guns, r.aircraft, r.ballast }, colors = LoadColors, form = "#,0", say = r.t > can ? "<color=#ff9955>" + Many(r.t - can) + " t too much</color>" : Many(can - r.t) + " t spare" },
                new RoomBar { title = "Hangar", room = Math.Max(1, r.roomH), uses = new[] { "Used" }, use = new[] { r.usedH }, colors = new[] { 0x6fb35a }, say = r.over > 0 ? "<color=#ff9955>" + r.over + " too many</color>" : r.below + " below, " + r.deck + " on deck" },
                new RoomBar { title = "Steady", room = 1, uses = new[] { "", "", "" }, use = new[] { .16, .06, .78 }, colors = new[] { 0xa8533c, 0xc9a23c, 0x5f8f50 }, mark = Math.Max(0, Math.Min(1, r.gm / 5)), say = steady + (r.gm < .8 ? "" : ", leans " + N(r.lean, "0") + "°") } };
        }

        public override string Note(string design) { return "Everything fits"; }
        public override string Warning(string design) { return null; }
        public override List<Trouble> Troubles(string design)
        {
            D(design); return wrong.ConvertAll(f => { int cut = f.text.IndexOf(": ", StringComparison.Ordinal); return new Trouble { tab = f.tab, title = cut > 0 ? f.text.Substring(0, cut) : f.text, text = cut > 0 ? Big1(f.text.Substring(cut + 2)) : "Any one of these puts it right:", cures = f.cures }; });
        }

        public override Sketch Draw(string design) { ShipDesign d = D(design); bool gone; bool test = open == "dmg"; return ShipSketch.Draw(d, ran, open, test ? hits : null, test && hits.Count > 0 ? Now(d, ran, out gone) : null); }
    }
}
