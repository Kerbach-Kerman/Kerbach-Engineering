// The destroyer designer for the ship window (../designer/DesignerWindow.cs, ../shipdesign/Kinds.cs): tabs, choices, drawing, figures and the damage test. The rules are in DestroyerDesign.cs. Nothing here knows KSP.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class DestroyerKind : ShipKind
    {
        public override string Key { get { return "dd"; } }
        public override string Title { get { return "Destroyer"; } }
        public override int Place { get { return 2; } }
        public override DesignFamily Family { get { return DestroyerFamily.One; } }
        public override string First { get { return DestroyerDesign.Of("Fletcher").ToString(); } }
        public override ShipPlan Plan(string design) { return new DestroyerShipPlan(design); }
        public override void Lists(Func<List<KeyValuePair<string, string>>> own, Func<List<Plane>> craft) { DestroyerFamily.One.Own = own; }
    }

    public class DestroyerShipPlan : ShipPlan
    {
        public readonly DestroyerDesign d; public readonly DestroyerFigures r;
        public DestroyerShipPlan(string design) { d = DestroyerDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)d.mc; length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt; }
        public override ShipModel Model() { return DestroyerBuilder.Build(d, r); }
    }

    public class DestroyerFamily : DesignFamily
    {
        public static readonly DestroyerFamily One = new DestroyerFamily();
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture; static readonly string[] Real = DestroyerDesign.Ships.Select(s => DestroyerDesign.Parse(s.set).ToString()).ToArray();
        static readonly int[] Guns = { 76, 88, 100, 102, 114, 120, 127, 130, 139, 150 }; static readonly string[] Armed = { "mc", "mk", "enc", "dp", "gf", "gm", "gmp", "ga", "rnd" };
        public override string Header { get { return "SHIP DESIGNER"; } }
        public override string FirstTab { get { return "real"; } }
        public override float High { get { return 244; } }
        public override float NameWide { get { return 124; } }
        public override float SlideWide { get { return 200; } }

        string textOf; DestroyerDesign last; DestroyerFigures ran; List<DestroyerFault> wrong; int takes = -1; string takesOf;
        DestroyerDesign D(string design) { if (last == null || textOf != design) { last = DestroyerDesign.Parse(design); ran = last.Figures(); wrong = last.Faults(ran); textOf = design; } return last; }
        // Lengthy to work out, so only when it is looked at
        int Takes(string design) { D(design); if (takesOf != design) { takes = DestroyerTrial.Survives(last, ran); takesOf = design; } return takes; }

        public override string Name(string design)
        {
            string plain = D(design).ToString(); int i = Array.IndexOf(Real, plain); if (i >= 0) return DestroyerDesign.Ships[i].title; foreach (var p in Own()) if (DestroyerDesign.Is(p.Value) && DestroyerDesign.Parse(p.Value).ToString() == plain) return p.Key; return "Destroyer, " + Many(Math.Round(ran.t / 100) * 100) + " t";
        }
        static int Near(int[] list, double v) { int best = 0; for (int i = 1; i < list.Length; i++) if (Math.Abs(list[i] - v) < Math.Abs(list[best] - v)) best = i; return best; }
        static double Num(string v) { double n; return double.TryParse(v, NumberStyles.Float, Plain, out n) ? n : 0; }
        public override string Get(string design, string key)
        {
            DestroyerDesign d = D(design); switch (key)
            {
                case "preset": return d.ToString(); case "gun": return Near(Guns, d.mc).ToString(Plain); case "hitby": return kind; case "minute": return (at / end * 1000).ToString("0", Plain); case "hit": case "lesson": case "time": return "";
                case "like": for (int i = 0; i < DestroyerDesign.Ships.Length; i++) { DestroyerDesign s = DestroyerDesign.Parse(Real[i]); if (Armed.All(k => s.Get(k) == d.Get(k))) return i.ToString(Plain); } return "-1";
            }
            return d.Get(key);
        }
        public override string Set(string design, string key, string value)
        {
            switch (key)
            {
                case "preset": Mend(); return DestroyerDesign.Parse(value).ToString(); case "hitby": if (kind != value) { kind = value; seen++; } return design; case "hit": Struck(value); return design;
                case "time": if (value == "play") { if (at >= end) at = 0; Run(true); } else Run(false); seen++; return design; case "minute": Run(false); at = Num(value) / 1000 * end; seen++; return design;
                case "lesson": int cut = value.IndexOf(':'); if (cut < 0) return design; at = 0; Run(true); return Set(design, value.Substring(0, cut), value.Substring(cut + 1));
            }
            DestroyerDesign d = DestroyerDesign.Parse(design); if (key == "gun") d.mc = Guns[Math.Max(0, Math.Min(Guns.Length - 1, (int)Num(value)))]; else if (key == "like") { int i = (int)Num(value); if (i < 0 || i >= Real.Length) return design; DestroyerDesign s = DestroyerDesign.Parse(Real[i]); foreach (string k in Armed) d.Put(k, s.Get(k)); } else d.Put(key, value);
            // a new choice that asks for another
            if (key == "deck" && value == "fore" && d.fcl > .46) d.fcl = .36; if (key == "deck" && value == "long") d.fcl = Math.Max(d.fcl, .62); if ((key == "rack" || key == "thr") && d.dc == 0 && Num(value) > 0) d.dc = 20; d.Tidy(); return d.ToString();
        }

        // ---- the damage test: belongs to the window, not to the design
        readonly List<DestroyerHit> hits = new List<DestroyerHit>(); string kind = "torpedo", open = "real"; double at, end = 240; bool play; float clock; int seen; string testOf; DestroyerTrial trial; List<DestroyerLesson> lessons; bool saved; List<Curve> curves;
        public override int Seen { get { if (play) { float now = Time.realtimeSinceStartup; if (now - clock >= .08f) { at = Math.Min(end, at + end * Math.Min(.25f, now - clock) / 7); clock = now; seen++; if (at >= end) play = false; } } return seen; } }
        void Run(bool on) { play = on; if (on) clock = Time.realtimeSinceStartup; }
        void Mend() { hits.Clear(); at = 0; play = false; seen++; }
        void Struck(string where)
        {
            if (where == "mend") { Mend(); return; } string[] w = where.Split(';'); if (w.Length != 2 || hits.Count >= 12) return; double x = w[0] == "next" ? new[] { -.05, .45, -.5, .2 }[hits.Count % 4] : Num(w[0]); hits.Add(new DestroyerHit { at = Math.Max(-.97, Math.Min(.97, x)), side = w[1] == "-1" ? -1 : 1, kind = kind }); at = 0; Run(true); seen++;
        }
        public override void Show(string tab) { if (tab != "dmg") play = false; open = tab; }
        void Test(DestroyerDesign d, DestroyerFigures r)
        {
            string of = d + "|" + string.Join(" ", hits.Select(h => h.at.ToString("0.###", Plain) + h.side + h.kind).ToArray()); if (of == testOf) return; testOf = of; trial = new DestroyerTrial(d, r, hits); lessons = DestroyerTrial.Lessons(d, hits, trial.lost, out saved); end = trial.lost > 0 ? Math.Max(4, trial.lost * 1.2) : DestroyerTrial.Hours * 60; at = Math.Min(at, end);
            const int N = 48; var all = Enumerable.Range(0, N).Select(i => trial.At((i + .5) / N * end)).ToList(); double most = Math.Max(1, all.Max(s => s.water)) * 1.15; Func<string, int, Func<DestroyerState, double>, Curve> curve = (title, color, f) => new Curve { title = title, color = color, values = all.Select(s => (float)Math.Max(0, Math.Min(1, f(s)))).ToArray() };
            curves = new List<Curve> { curve("Water", 0x4aa3c9, s => s.water / most), curve("List", 0xf2c230, s => Math.Abs(s.list) / 50) }; if (hits.Any(h => h.kind == "bomb")) { curves.Add(curve("Fire", 0xff8f3a, s => s.fire / 1.5)); curves.Add(curve("Hit points", 0x9fd08c, s => s.hp / r.hp)); }
        }
        DestroyerState Now(DestroyerDesign d, DestroyerFigures r)
        {
            Test(d, r); DestroyerState a = trial.At(at); if (trial.lost > 0 && at >= trial.lost) { double e = Math.Min(1, (at - trial.lost) / Math.Max(.5, end - trial.lost)); if (trial.how == "capsizes") a.list += (a.list < 0 ? -1 : 1) * e * (160 - Math.Abs(a.list)); if (trial.how != "burns out") { a.sink += e * 16; a.trim += (a.trim < 0 ? -1 : 1) * e * 28; } a.kn = 0; } return a;
        }

        // ---- rows
        static string N(double v, string how = "0.##") { return v.ToString(how, Plain); }
        static string Many(double v) { return Math.Round(v).ToString("#,0", Plain); }
        static string M(double v) { return v.ToString("0.0", Plain) + " m"; }
        static string B(string t) { return "<b>" + t + "</b>"; }
        static string Pays(string gain, string pay) { return "+ " + gain + "   − " + pay; }
        static string Span(double m) { return m < 1 ? "under a minute" : m < 90 ? N(m, "0") + " min" : N(Math.Floor(m / 60)) + " h " + N(Math.Floor(m % 60), "0") + " min"; }
        static string Big(string t) { return t == "" ? t : char.ToUpperInvariant(t[0]) + t.Substring(1); }
        static Row Pick(string key, string title, string below, params Option[] options) { return new Row { key = key, title = title, options = options.ToList(), below = below }; }
        static Row Slide(string key, string title, double least, double most, double step, string text, string below) { return new Row { key = key, title = title, least = (float)least, most = (float)most, step = (float)step, text = text, below = below }; }
        static Row Say(string text) { return new Row { note = true, text = text }; }
        static Option O(object value, string title) { return new Option(value, title); }
        static Option[] Numbers(int from, int to) { return Enumerable.Range(from, to - from + 1).Select(i => O(i, N(i))).ToArray(); }
        static string Count(int n, string one) { return B(N(n)) + " " + one + (n == 1 ? "" : "s"); }
        Option Mine(KeyValuePair<string, string> p) { DestroyerDesign o = DestroyerDesign.Parse(p.Value); DestroyerFigures f = o.Figures(); return new Option(o.ToString(), p.Key, Many(f.t) + " t, " + N(f.kn, "0.0") + " knots, " + f.barrels + " guns, " + f.tubes + " tubes") { era = o.radar > 1 || o.hh > 0 || o.son > 2 ? 3 : o.radar > 0 || o.son > 1 ? 2 : 1, country = "Yours" }; }

        public override List<DesignTab> Tabs(string design)
        {
            DestroyerDesign d = D(design); DestroyerFigures r = ran; var tabs = new List<DesignTab>(); List<Row> t = null; Action<string, string> tab = (id, title) => { var n = new DesignTab { id = id, title = title }; tabs.Add(n); t = n.rows; };
            tab("real", "Real destroyers");
            t.Add(new Row { key = "preset", search = true, options = DestroyerDesign.Ships.Select((s, i) => new Option(Real[i], s.title, "Really " + Many(s.t) + " t, " + N(s.kn) + " knots, " + s.year) { era = s.era, country = s.country }).Concat(Own().Where(p => DestroyerDesign.Is(p.Value)).Select(p => Mine(p))).ToList() });

            tab("hull", "Hull");
            t.Add(Slide("lwl", "Length", 60, 160, .5, B(N(d.lwl, "0.0") + " m"), Pays("speed, room along the deck", "weight, cost, wider turns")));
            t.Add(Slide("bwl", "Beam", 6, 18, .1, B(M(d.bwl)), Pays("stability, room for the crew", "speed, weight")));
            t.Add(Slide("hgt", "Height", 4, 12, .1, B(M(d.hgt)) + " from keel to deck", Pays("more water before she sinks, room for the crew", "stability, weight")));
            t.Add(Slide("cb", "Fullness", .46, .66, .005, B(N(d.cb * 100, "0.0") + " %") + " of a box", Pays("carries more for her draft", "speed")));
            t.Add(Pick("deck", "Deck", Pays("forecastle: a dry bow, rooms for the crew", "forecastle: weight high up"), O("flush", "Flush"), O("fore", "Short forecastle"), O("long", "Long forecastle")));
            if (d.deck != "flush") t.Add(d.deck == "fore" ? Slide("fcl", "Forecastle", .22, .46, .01, B(N(d.fcl * d.lwl, "0") + " m") + " long", null) : Slide("fcl", "Forecastle", .48, .8, .01, B(N(d.fcl * d.lwl, "0") + " m") + " long", null));
            t.Add(Pick("stern", "Stern", "Only looks", O("round", "Narrow"), O("flat", "Broad and flat"))); t.Add(Pick("bow", "Bow", "Only looks, as KSP has no waves", O("plumb", "Upright"), O("raked", "Raked"), O("clipper", "Clipper"))); t.Add(Pick("hul", "Plating", Pays("strong: her back breaks later, smaller holes", "strong: weight"), O(0, "Light, welded"), O(1, "Usual"), O(2, "Strong")));
            t.Add(Slide("ball", "Ballast", 0, 12, .5, d.ball > 0 ? B(N(d.ball) + " %") + " of her weight, " + Many(r.ballast) + " t" : "None", Pays("stability, without a wider hull", "weight, speed")));
            t.Add(new Row { title = "Draft", text = B(M(r.T)) + ". The deck is " + M(r.free) + " above the water", below = "Moves by itself with her weight and size" });
            t.Add(Say("What sits high and works against her stability: " + string.Join(" and ", r.worst.Select(w => w.Key).ToArray()) + ". With her oil burnt she is " + (r.gmLight < r.gm - .05 ? "less steady, as the oil lies low" : "about as steady") + ". At full speed and full rudder she leans " + N(r.lean, "0") + "°."));

            tab("mach", "Machinery");
            t.Add(Slide("shp", "Power", 3000, 110000, 500, B(Many(d.shp)) + " horsepower", Pays("speed", "weight, oil, cost, length of the hull"))); t.Add(Pick("eng", "Engine", Pays("better ones are lighter and burn less", "cost, research"), O("old", "Early turbines"), O("turb", "Geared turbines"), O("high", "High-pressure turbines")));
            t.Add(Slide("fuel", "Oil", 50, 1500, 5, B(Many(d.fuel) + " t"), Pays("range, and weight low in the hull", "weight, feeds no gun")));
            t.Add(Pick("units", "Layout", Pays("separate: one hit can't take all power from engines and pumps", "separate: cost, and 10 % more length"), O(0, "Boilers together"), O(1, "In separate units"))); t.Add(Pick("shafts", "Propellers", Pays("more: a hit at the stern takes less of her speed", "a little drag"), Numbers(1, 4))); t.Add(Pick("rud", "Rudders", Pays("two: turns in less room", "two: leans harder"), Numbers(1, 2)));
            t.Add(Pick("fun", "Funnels", Pays("fewer: room for tubes and guns, guns see more sky", "fewer: none in this designer"), Numbers(1, 4)));
            t.Add(Say("She makes " + B(N(r.kn, "0.0") + " knots") + " loaded, " + N(r.trial, "0.0") + " on trials with little oil. With all her oil she goes " + Many(Math.Round(r.range / 50) * 50) + " nm at 15 knots, " + Many(Math.Round(d.Range(r, 25) / 50) * 50) + " at 25. Her engines take " + N(r.plant, "0") + " m of the hull, " + N(.46 * d.lwl, "0") + " at most."));

            tab("guns", "Guns");
            t.Add(Pick("like", "Main guns like", null, DestroyerDesign.Ships.Select((s, i) => O(i, s.title)).ToArray())); t.Add(Slide("gun", "Caliber", 0, Guns.Length - 1, 1, B(N(d.mc) + " mm") + ", shells of " + N(DestroyerDesign.Shell(d.mc), "0") + " kg", Pays("hits harder", "weight high up, slower to load")));
            t.Add(Pick("mk", "In each mount", Pays("two: twice the fire for little deck", "two: weight high up"), O(1, "One"), O(2, "Two"))); t.Add(Pick("enc", "Cover", Pays("closed: fires on in spray and splinters", "closed: weight high up"), O(0, "Open shield"), O(1, "Closed house"))); t.Add(Pick("dp", "Aimed at", Pays("aircraft too: her best defense against them", "aircraft too: weight, cost"), O(0, "Ships only"), O(1, "Ships and aircraft")));
            t.Add(Pick("gf", "Ahead of the bridge", Pays("fires ahead while she attacks", "weight high up, a taller bridge"), Numbers(0, 2))); t.Add(Pick("gm", "In the middle", Pays("one more gun", "takes the place of torpedo tubes"), Numbers(0, 2))); if (d.gm > 0) t.Add(Pick("gmp", "These stand", Pays("middle line: fires to both sides", "at the sides: only half of them fire"), O("line", "On the middle line"), O("side", "At the sides"))); t.Add(Pick("ga", "Aft", Pays("fires astern while she runs", "deck length"), Numbers(0, 3)));
            t.Add(Slide("rnd", "Shells", 50, 600, 10, B(N(d.rnd)) + " for each gun", Pays("fights longer", "weight"))); t.Add(Slide("mb", "37 to 40 mm", 0, 24, 1, d.mb == 0 ? "None" : Count(d.mb, "barrel"), Pays("defense at middle range", "weight high up, crew"))); t.Add(Slide("lb", "20 to 25 mm", 0, 40, 1, d.lb == 0 ? "None" : Count(d.lb, "barrel"), Pays("last defense, cheap", "crew")));
            t.Add(Say("Each mount weighs " + N(DestroyerDesign.Mount(d.mc, d.mk, d.enc > 0, d.dp > 0), "0.0") + " t. Broadside: " + Many(r.broad / 1000 * 1000) + " kg of shells a minute. Against aircraft: " + Many(r.flak) + " kg a minute. The guns are shapes only for now; they don't fire yet."));

            tab("torp", "Torpedoes");
            t.Add(Pick("tm", "Sets of tubes", Pays("each set can sink a ship many times her size", "deck length, weight, they burn"), d.tp == "side" ? new[] { O(0, "0"), O(2, "2"), O(4, "4") } : Numbers(0, 4))); if (d.tm > 0)
            {
                t.Add(Pick("tn", "Tubes in each", Pays("more torpedoes in one spread", "a wider, heavier mount"), Numbers(1, 5))); t.Add(Pick("ts", "Size", Pays("larger: runs further, more explosive", "larger: weight and length"), O(450, "450 mm"), O(533, "533 mm"), O(550, "550 mm"), O(610, "610 mm")));
                t.Add(Pick("tp", "They stand", Pays("middle line: all of them fire to either side", "at the sides: half of them"), O("mid", "Between the funnels"), O("aft", "Behind the funnels"), O("side", "At the sides"))); t.Add(Pick("rl", "Spare torpedoes", Pays("a second attack", "weight high up, they burn"), O(0, "None"), O(1, "One for each tube")));
                double[] q = DestroyerDesign.Torpedo(d.ts); t.Add(Say("One torpedo weighs " + N(q[0], "0.0") + " t and carries the weight of " + N(q[2], "0") + " kg of TNT. She fires " + N(d.tp == "side" ? r.tubes / 2 : r.tubes) + " to one side, " + N(r.shots) + " in all. The tubes are shapes only for now."));
            }

            tab("sub", "Submarine hunting");
            t.Add(Pick("son", "Listening gear", Pays("finds submarines further off and at higher speed", "weight, research"), O(0, "None"), O(1, "Hydrophones"), O(2, "Asdic"), O(3, "Late asdic"))); t.Add(Pick("dct", "Depth charge", Pays("faster ones leave less time to turn away", "research"), Antisub.Charges.Select(c => O(c.key, c.title)).ToArray()));
            t.Add(Slide("dc", "Depth charges", 0, 130, 2, d.dc == 0 ? "None" : B(N(d.dc)) + (r.attacks > 0 ? ", " + Count(r.attacks, "attack") + " of " + r.pattern : ""), Pays("more attacks before she runs out", "weight on the stern"))); t.Add(Pick("rack", "Racks at the stern", Pays("a longer line of charges", "a little weight"), Numbers(0, 3))); t.Add(Slide("thr", "Throwers", 0, 8, 1, d.thr == 0 ? "None" : B(N(d.thr)) + ", reach " + N(Antisub.Throws) + " m", Pays("a broad pattern, harder to slip out of", "deck space, crew"))); t.Add(Pick("hh", "Hedgehog", Pays("throws 24 bombs ahead, while she still hears her prey", "weight high up, research"), Numbers(0, 2)));
            t.Add(Slide("mine", "Mines", 0, 100, 2, d.mine == 0 ? "None" : B(N(d.mine)) + " on rails", Pays("closes a strait behind her", "weight on deck"))); t.Add(Say("One attack sinks a submarine she has found in about " + N(r.chance * 100, r.chance < .1 ? "0.0" : "0") + " % of the cases. In the war most attacks missed: a depth charge has to burst within some " + N(Antisub.Kills(Antisub.Of(d.dct).tnt), "0") + " m. " + (d.son > 0 ? "She hears nothing above " + N(Antisub.Sonars[d.son].fast) + " knots." : "Without listening gear she attacks by chance.")));

            tab("bridge", "Bridge");
            t.Add(Pick("sty", "Bridge and funnels", "Only looks", DestroyerDesign.Styles.Select(s => O(s.key, s.title)).ToArray())); t.Add(Say("After " + DestroyerDesign.StyleOf(d.sty).after + ".")); t.Add(Pick("dir", "Gun director", Pays("more hits, above all on aircraft", "weight on the highest place"), O(0, "Range finder"), O(1, "Simple"), O(2, "Large, for aircraft too"))); t.Add(Pick("radar", "Radar", Pays("attackers are seen earlier", "weight high up, research"), O(0, "None"), O(1, "Surface search"), O(2, "Surface and air")));

            tab("prot", "Protection");
            t.Add(Slide("bulk", "Bulkheads", 6, 20, 1, B(N(d.bulk)) + ", rooms " + N(d.lwl / (d.bulk + 1), "0.0") + " m long", Pays("a hole floods less of her", "a little weight"))); t.Add(Slide("spl", "Splinter plates", 0, 25, 1, d.spl < .5 ? "None" : B(N(d.spl, "0") + " mm") + ", " + N(r.plates, "0") + " t", Pays("bombs and shells hurt less, over the engines", "weight high up"))); t.Add(Pick("pump", "Pumps", Pays("throw water out, while she has power", "research"), O(0, "Few"), O(1, "Normal"), O(2, "Many"))); t.Add(Pick("skill", "Crew", Pays("stops leaks, loads faster", "cost"), O(1, "Green"), O(2, "Trained"), O(3, "Veteran")));
            int n_ = open == "prot" ? Takes(design) : 0; t.Add(Say((open != "prot" ? "" : n_ == 0 ? "One torpedo sinks her, as it did most destroyers. " : "She lives through " + Count(n_, "torpedo").Replace("torpedos", "torpedoes") + " on one side. ") + "Nothing she could carry stops a torpedo: rooms, pumps and height over the water decide. Under her middle " + Many(r.holds) + " kg of explosive break her back. Her crew of " + r.crew + " works at " + N(r.eff * 100, "0") + " %" + (r.ease < .85 ? ", as they live crowded." : ".")));

            tab("dmg", "Test damage"); Damage(t, d, r); return tabs;
        }

        void Damage(List<Row> t, DestroyerDesign d, DestroyerFigures r)
        {
            bool bomb = kind == "bomb"; t.Add(Pick("hitby", "Hit her with a", null, O("torpedo", "Torpedo, 300 kg"), O("large", "Torpedo, 490 kg"), O("bomb", "Bomb, 250 kg"))); t.Add(Pick("hit", "Where", null, bomb ? new[] { O("-.05;1", "Amidships"), O(".5;1", "Forward") } : new[] { O("next;-1", "To port"), O("next;1", "To starboard") })); if (hits.Count > 0) t.Last().options.Add(O("mend", "Mend her"));
            if (hits.Count == 0) { t.Add(Say("Nothing has hit her yet. Click the drawing where the " + (bomb ? "bomb" : "torpedo") + " should strike. Water then runs from room to room, as it does in the game; the crew stops leaks and the pumps throw water out. You see whether she lives, and which choice decided it.")); return; }
            DestroyerState a = Now(d, r); bool gone = trial.lost > 0 && at >= trial.lost; DestroyerState z = trial.states.Last(); string word = trial.lost > 0 ? (gone ? "She " + trial.how + " after " + Span(trial.lost) + "." : trial.how == "burns out" ? "The fire is winning. She will be lost after " + Span(trial.lost) + "." : "Water is gaining. She will be lost after " + Span(trial.lost) + ".") : a.minute < 20 ? "Water is running in." : "She stays afloat, leaning " + N(Math.Abs(z.list), "0") + "°" + (z.kn < 1 ? ", but lies dead in the water." : " and making " + N(z.kn, "0") + " knots."); if (trial.lost == 0 && hits.All(h => h.kind == "bomb") && a.minute < 20) word = a.fire > .02 ? "She is on fire." : "She shrugs it off.";
            t.Add(Slide("minute", "Time", 0, 1000, 1, B(Span(at)), null)); t.Add(Pick("time", "", null, play ? O("stop", "Stop") : O("play", "Play again"))); t.Add(Say(word)); foreach (Curve c in curves) c.marks = trial.lost > 0 ? new[] { (float)(at / end), (float)(trial.lost / end) } : new[] { (float)(at / end) };
            curves[0].title = "Water: " + Many(a.water) + " t"; curves[1].title = "List: " + N(Math.Abs(a.list), "0") + "°" + (Math.Abs(a.list) < .5 ? "" : a.list > 0 ? " to starboard" : " to port"); if (curves.Count > 2) { curves[2].title = "Fire: " + (a.fire < .02 ? "out" : a.fire < .3 ? "small" : a.fire < .8 ? "spreading" : "everywhere"); curves[3].title = "Hit points: " + Many(a.hp); } t.Add(new Row { curves = curves });
            t.Add(Say((gone ? "" : "She makes " + N(a.kn, "0") + " of " + N(r.kn, "0") + " knots" + (a.power >= 1 ? ". " : a.power > 0 ? ", with half her machinery. " : ", all machinery is dead. ")) + Many(a.hp) + " of " + Many(r.hp) + " hit points left. " + (a.edge > 0 ? "The deck's edge is " + M(a.edge) + " above the water." : "The deck's edge is under water.") + string.Join("", trial.told.Distinct().Select(s => " " + s).ToArray())));
            if (trial.lost > 0) { if (lessons.Count == 0) { t.Add(Say("No single change would have helped much against this.")); return; } t.Add(Say(saved ? "Any one of these would have saved her:" : "Nothing single would have saved her. These keep her up longer:")); t.Add(Pick("lesson", "Give her", null, lessons.Select(c => O(c.key + ":" + c.value, Big(c.text) + (c.at > 0 ? ", " + Span(c.at) : ""))).ToArray())); }
            else t.Add(Say(lessons.Count > 0 ? "What saved her: " + string.Join(", ", lessons.Select(c => c.text).ToArray()) + ". Without " + (lessons.Count > 1 ? "any one of them" : "that") + " she would have been lost." : "She would have lived through this with weaker protection too. Hit her again."));
        }

        // ---- dials, bars, faults
        public override List<Dial> Figures(string design)
        {
            D(design); DestroyerFigures r = ran; Func<string, double, string, int, int, Dial> dial = (title, v, unit, places, better) => new Dial(title, (float)v, unit, places) { better = better };
            return new List<Dial> { dial("Weight", r.t, " t", 0, -1), dial("Speed", r.kn, " kn", 1, 1), dial("Range", Math.Round(r.range / 50) * 50, " nm", 0, 1), dial("Turning circle", r.turn, " m", 0, -1), dial("Broadside", r.broad, " kg/min", 0, 1), dial("Torpedoes", last.tp == "side" ? r.tubes / 2 : r.tubes, "", 0, 1),
                dial("Anti-aircraft", r.flak, " kg/min", 0, 1), dial("Submarine hit", r.chance * 100, " %", 1, 1), dial("Hit points", r.hp, "", 0, 1), dial("Crew works at", r.eff * 100, " %", 0, 1), dial("Parts", r.parts, "", 0, -1), dial("Cost", r.cost / 1e6, " M", 2, -1) };
        }
        static readonly string[] Loads = { "Hull", "Plates", "Machinery", "Oil", "Weapons", "Crew", "Ballast" }; static readonly int[] LoadColors = { 0xa9b5a0, 0xc9d0da, 0xa8533c, 0xd08a3a, 0xc9b84a, 0x9a8fb0, 0x6b7fa0 };
        public override List<RoomBar> Bars(string design)
        {
            DestroyerDesign d = D(design); DestroyerFigures r = ran; double can = 1.025 * d.lwl * d.bwl * d.cb * Math.Min(6, d.hgt - 1.6), least = Math.Min(r.gm, r.gmLight), spare = r.room - r.need; string steady = least < .45 ? "would roll over" : least < .7 ? "tender" : least < 1.6 ? "steady" : "stiff";
            return new List<RoomBar> {
                new RoomBar { title = "Weight", room = can, uses = Loads, use = new[] { r.hull, r.plates, r.machinery, r.fuel, r.guns + r.torpedoes + r.antisub, r.people + r.sensors, r.ballast }, colors = LoadColors, form = "#,0", say = r.t > can ? "<color=#ff9955>" + Many(r.t - can) + " t too much</color>" : Many(can - r.t) + " t spare" },
                new RoomBar { title = "Deck", room = Math.Max(1, r.room), uses = new[] { "Used" }, use = new[] { r.need }, colors = new[] { 0x6fb35a }, say = spare < 0 ? "<color=#ff9955>" + M(-spare) + " too short</color>" : M(spare) + " free" },
                new RoomBar { title = "Steady", room = 1, uses = new[] { "", "", "" }, use = new[] { .18, .10, .72 }, colors = new[] { 0xa8533c, 0xc9a23c, 0x5f8f50 }, mark = Math.Max(0, Math.Min(1, least / 2.5)), say = steady + (least < .45 ? "" : ", leans " + N(r.lean, "0") + "°") } };
        }
        public override string Note(string design) { return "Everything fits"; }
        public override string Warning(string design) { return null; }
        public override List<Trouble> Troubles(string design) { D(design); return wrong.ConvertAll(f => { int cut = f.text.IndexOf(": ", StringComparison.Ordinal); return new Trouble { tab = f.tab, title = cut > 0 ? f.text.Substring(0, cut) : f.text, text = cut > 0 ? Big(f.text.Substring(cut + 2)) : "Any one of these puts it right:", cures = f.cures }; }); }
        public override Sketch Draw(string design) { DestroyerDesign d = D(design); bool test = open == "dmg"; return DestroyerSketch.Draw(d, ran, open, test ? hits : null, test && hits.Count > 0 ? Now(d, ran) : null); }
    }
}
