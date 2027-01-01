// Submarines in the ship designer window (../designer/DesignerWindow.cs): tabs, choices, figures and the depth charge test. The rules are in SubDesign.cs, the shapes in SubBuilder.cs, the drawing in SubSketch.cs.
// Nothing here knows KSP: the host gives the player's presets.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class SubFamily : DesignFamily
    {
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;
        static readonly string[] Real = SubDesign.Boats.Select(s => SubDesign.Parse(s.set).ToString()).ToArray();
        static readonly int[] Guns = { 0, 76, 88, 100, 102, 105, 120, 127, 140, 203 };
        /// <summary>What can hurt her, with kg of TNT. Those that burst only when they touch her: touch. Charges from navweaps.com, in TNT as far as the filling is known: ESTIMATE for the last two.</summary>
        public class Weapon { public string key, title, name; public double tnt; public bool touch; }
        public static readonly Weapon[] Weapons = { new Weapon { key = "heavy", title = "Charge, 136 kg", name = "A depth charge", tnt = 136 }, new Weapon { key = "light", title = "Charge, 86 kg", name = "A depth charge", tnt = 86 }, new Weapon { key = "hedge", title = "Hedgehog", name = "A Hedgehog bomb", tnt = 21, touch = true }, new Weapon { key = "fido", title = "Homing torpedo", name = "A homing torpedo", tnt = 54, touch = true } };

        public static readonly SubFamily One = new SubFamily();      // after the lists above, which it uses

        public override string Header { get { return "SHIP DESIGNER"; } }
        public override string FirstTab { get { return "real"; } }
        public override float High { get { return 244; } }
        public override float NameWide { get { return 124; } }
        public override float SlideWide { get { return 200; } }

        string textOf; SubDesign last; SubFigures ran; List<ShipFault> wrong;
        SubDesign D(string design) { if (last == null || textOf != design) { last = SubDesign.Parse(design); ran = last.Figures(); wrong = last.Faults(ran); textOf = design; } return last; }

        public override string Name(string design)
        {
            string plain = D(design).ToString(); int i = Array.IndexOf(Real, plain); if (i >= 0) return SubDesign.Boats[i].title;
            foreach (var p in Own()) if (SubDesign.Parse(p.Value).ToString() == plain) return p.Key;
            return "Submarine, " + Many(Math.Round(ran.w / 10) * 10) + " t";
        }

        // ---- choices
        static int Near(int[] list, double v) { int best = 0; for (int i = 1; i < list.Length; i++) if (Math.Abs(list[i] - v) < Math.Abs(list[best] - v)) best = i; return best; }
        static double Num(string v) { double n; return double.TryParse(v, NumberStyles.Float, Plain, out n) ? n : 0; }

        public override string Get(string design, string key)
        {
            SubDesign d = D(design); switch (key)
            {
                case "preset": return d.ToString(); case "guncal": return Near(Guns, d.gun).ToString(Plain); case "hitby": return weapon.key; case "deep": return Deep(d, ran).ToString("0", Plain); case "off": return off.ToString("0", Plain); case "minute": return (at / Math.Max(1, end) * 1000).ToString("0", Plain); case "hit": case "lesson": case "time": return "";
            }
            return d.Get(key);
        }

        public override string Set(string design, string key, string value)
        {
            switch (key)
            {
                case "preset": Mend(); return SubDesign.Parse(value).ToString();
                case "hitby": weapon = Weapons.FirstOrDefault(w => w.key == value) ?? weapon; seen++; return design;
                case "deep": deep = Num(value); at = 0; seen++; return design; case "off": off = Num(value); seen++; return design;
                case "hit": Struck(D(design), value); return design;
                case "time": if (value == "play") { if (at >= end) at = 0; Run(true); } else Run(false); seen++; return design;
                case "minute": Run(false); at = Num(value) / 1000 * end; seen++; return design;
                case "lesson": int cut = value.IndexOf(':'); if (cut < 0) return design; at = 0; Run(true); return Set(design, value.Substring(0, cut), value.Substring(cut + 1));
            }
            SubDesign d = SubDesign.Parse(design); if (key == "guncal") { d.gun = Guns[Math.Max(0, Math.Min(Guns.Length - 1, (int)Num(value)))]; if (d.gun > 0 && d.guns == 0) d.guns = 1; }
            else if (key == "len" && Num(value) > 0) { double was = d.len; d.Put(key, value); d.pl = Math.Round(d.pl * d.len / was * 2) / 2; }      // a longer boat has a longer pressure hull
            else if (key == "ph" && Num(value) > 0) { double more = d.beam - d.ph * d.Broad; d.Put(key, value); d.beam = Math.Round((d.ph * d.Broad + more) * 10) / 10; }
            else if (key == "form") { double more = d.beam - d.ph * d.Broad; d.Put(key, value); d.beam = Math.Round((d.ph * d.Broad + more) * 10) / 10; }
            else d.Put(key, value);
            d.Tidy(); return d.ToString();
        }

        // ---- the depth charge test: belongs to the window, not to the design
        readonly List<SubHit> hits = new List<SubHit>(); Weapon weapon = Weapons[0]; string open = "real"; double at, end = 240, deep = -1, off = 6; bool play; float clock; int seen;
        double Deep(SubDesign d, SubFigures r) { return Math.Max(Math.Ceiling(r.peri), Math.Min(Math.Floor(r.collapse), deep < 0 ? Math.Round(r.safe * .8 / 5) * 5 : deep)); }
        public override int Seen { get { if (play) { float now = Time.realtimeSinceStartup; if (now - clock >= .08f) { at = Math.Min(end, at + end * Math.Min(.25f, now - clock) / 7); clock = now; seen++; if (at >= end) play = false; } } return seen; } }
        void Run(bool on) { play = on; if (on) clock = Time.realtimeSinceStartup; }
        void Mend() { hits.Clear(); at = 0; play = false; seen++; }
        void Struck(SubDesign d, string where)
        {
            if (where == "mend") { Mend(); return; } string[] w = where.Split(';'); if (w.Length != 2 || hits.Count >= 12) return; double mid = .25 + d.ph * d.Tall / 2, x, y;
            if (w[0] == "next") { x = new[] { .05, -.25, .3, -.38, .18 }[hits.Count % 5] * d.len; y = w[1] == "over" ? mid + d.ph * d.Tall / 2 + off : mid - d.ph * d.Tall / 2 - off; } else { x = Num(w[0]) * d.len; y = Num(w[1]); }
            x = Math.Max(-.7 * d.len, Math.Min(.7 * d.len, x)); if (weapon.touch) { x = Math.Max(-.48 * d.pl, Math.Min(.48 * d.pl, x)); y = mid + Math.Sign(y - mid) * (d.ph * d.Tall / 2 + 1); }
            hits.Add(new SubHit { x = x, y = y, away = weapon.touch ? 1 : SubTrial.Away(d, x, y), tnt = weapon.tnt, title = weapon.name }); at = 0; Run(true); seen++;
        }
        public override void Show(string tab) { if (tab != "dmg") play = false; open = tab; }

        string testOf; SubTrial trial; List<SubLesson> lessons; bool saved; List<Curve> curves;
        void Test(SubDesign d, SubFigures r)
        {
            string of = d + "|" + Deep(d, r) + "|" + string.Join(" ", hits.Select(h => h.x.ToString("0.##", Plain) + ";" + h.y.ToString("0.##", Plain) + ";" + h.tnt).ToArray()); if (of == testOf) return; testOf = of;
            trial = new SubTrial(d, r, Deep(d, r), hits); lessons = SubTrial.Lessons(d, Deep(d, r), hits, trial, out saved); end = Math.Max(30, trial.moments.Last().second); at = Math.Min(at, end);
            const int N = 48; var all = Enumerable.Range(0, N).Select(i => At((i + .5) / N * end)).ToList(); double down = Math.Max(r.collapse, all.Max(m => m.depth)), wet = Math.Max(1, all.Max(m => m.water)) * 1.1; Func<int, Func<SubMoment, double>, Curve> curve = (color, f) => new Curve { color = color, values = all.Select(s => (float)Math.Max(0, Math.Min(1, f(s)))).ToArray() };
            curves = new List<Curve> { curve(0xf2c230, s => 1 - s.depth / down), curve(0x4aa3c9, s => s.water / wet), curve(0xa9c0d0, s => s.air) };
        }
        SubMoment At(double second) { var m = trial.moments; int i = m.FindIndex(x => x.second >= second); return i < 0 ? m[m.Count - 1] : m[i]; }

        // ---- rows
        static string N(double v, string how = "0.##") { return v.ToString(how, Plain); }
        static string Many(double v) { return Math.Round(v).ToString("#,0", Plain); }
        static string M(double v) { return v.ToString("0.0", Plain) + " m"; }
        static string B(string t) { return "<b>" + t + "</b>"; }
        static string Hours(double h) { return h >= 100 ? N(h / 24, "0") + " days" : h >= 10 ? N(h, "0") + " hours" : h >= 1.5 ? N(h, "0.0") + " hours" : N(h * 60, "0") + " minutes"; }
        static string Clock(double s) { return s < 100 ? N(s, "0") + " s" : N(Math.Floor(s / 60)) + " min " + N(Math.Floor(s % 60), "0") + " s"; }
        static string Pays(string gain, string pay) { return "+ " + gain + "   − " + pay; }
        static Row Pick(string key, string title, string below, params Option[] options) { return new Row { key = key, title = title, options = options.ToList(), below = below }; }
        static Row Slide(string key, string title, double least, double most, double step, string text, string below) { return new Row { key = key, title = title, least = (float)least, most = (float)most, step = (float)step, text = text, below = below }; }
        static Row Say(string text) { return new Row { note = true, text = text }; }
        static Option O(object value, string title) { return new Option(value, title); }
        static Option[] Numbers(params int[] n) { return n.Select(i => O(i, N(i))).ToArray(); }
        static string Count(int n, string what) { return B(N(n)) + " " + what + (n == 1 ? "" : "s"); }
        static string Big(string t) { return t == "" ? t : char.ToUpperInvariant(t[0]) + t.Substring(1); }

        public override List<DesignTab> Tabs(string design)
        {
            SubDesign d = D(design); SubFigures r = ran; var tabs = new List<DesignTab>(); List<Row> t = null; Action<string, string> tab = (id, title) => { var n = new DesignTab { id = id, title = title }; tabs.Add(n); t = n.rows; }; Torpedo tp = Torpedoes.Of(d.torp);

            tab("real", "Real submarines");
            t.Add(new Row { key = "preset", search = true, options = SubDesign.Boats.Select((s, i) => new Option(Real[i], s.title, "Really " + Many(s.real[0]) + " t, " + N(s.real[3]) + " knots, " + N(s.real[4]) + " dived, " + s.year) { era = s.era, country = s.country }).Concat(Own().Select(p => Mine(p))).ToList() });

            tab("hull", "Hull");
            t.Add(Slide("len", "Length", 20, 130, .1, B(M(d.len)), Pays("room, speed on the surface", "weight, wider turns, slower to dive, heard further")));
            t.Add(Slide("beam", "Beam", 2.5, 14, .1, B(M(d.beam)), Pays("steady on the surface, room for tanks", "drag")));
            t.Add(Pick("hull", "Tanks lie", Pays("outside: more fuel and reserve buoyancy", "outside: weight, drag, one more skin to build"), O("single", "Inside"), O("saddle", "On the sides"), O("double", "All round her")));
            t.Add(Pick("skin", "Outside", Pays("streamlined: twice as fast dived, heard less", "streamlined: slower on the surface, no deck guns to speak of"), O("ship", "Decks, rails and guns"), O("fair", "Streamlined")));
            t.Add(new Row { title = "Draft", text = B(M(r.T)) + ". Top of the tower " + M(r.tower - r.T) + " above the water", below = "Moves by itself with her weight and shape" });
            t.Add(Say("She weighs " + Many(r.w) + " t on the surface and " + Many(r.sub) + " t dived, with her tanks full. Her deck stands " + M(r.deck - r.T) + " above the water."));

            tab("press", "Pressure hull");
            t.Add(Pick("form", "Shape", Pays("two tubes: more room without going deeper", "two tubes: weight, cost"), O("one", "One round tube"), O("eight", "Upright eight"), O("two", "Two side by side")));
            t.Add(Slide("ph", "Width", 2.2, 8, .1, B(M(d.ph)), Pays("room", "weight, and she can't go as deep"))); t.Add(Slide("pl", "Length", 12, 125, .5, B(M(d.pl)), Pays("room, and buoyancy to carry more", "weight")));
            t.Add(Slide("mm", "Plates", 5, 60, .5, B(N(d.mm) + " mm"), Pays("depth, and charges must burst closer", "weight, cost"))); t.Add(Pick("steel", "Steel", Pays("stronger: deeper for the same weight", "stronger: cost, research"), O("mild", "Mild"), O("tensile", "High-tensile"), O("special", "Special, 1950")));
            t.Add(Pick("join", "Plates are", Pays("welded: a quarter deeper, lighter", "welded: research"), O("rivet", "Riveted"), O("weld", "Welded")));
            t.Add(Say("Safe down to " + B(Many(r.safe) + " m") + ". Below that she leaks, and at about " + Many(r.collapse) + " m she is crushed. A depth charge of 136 kg tears her open within " + M(d.Shock(136, 1)) + ", and makes leaks within " + M(d.Shock(136, 1) * 2) + "."));

            tab("tanks", "Diving tanks");
            t.Add(Slide("res", "Reserve buoyancy", 5, 60, .1, B(N(d.res) + " %") + ", " + Many(r.tanks) + " t of water", Pays("rides higher, comes up with water inside", "slower to dive, drag")));
            t.Add(Pick("skill", "Crew", Pays("dives and loads faster, stops leaks", "cost"), O(1, "Green"), O(2, "Trained"), O(3, "Veteran")));
            t.Add(Say("From the alarm until her tower is under: " + B(N(r.dive, "0") + " seconds") + ". Of those, " + N(r.dive * .35, "0") + " pass until the hatch is shut, then the vents open. She carries " + Many(r.air) + " m³ of compressed air, enough to empty her tanks about " + N(r.air / (r.tanks / 1.025 * (1 + r.safe * .5 / 10)), "0.#") + " times at half her safe depth."));
            t.Add(Say("Afloat " + (r.gm < .15 ? "she would roll over" : r.gm < .3 ? "she is tender" : "she is steady") + ", dived " + (r.bg < .05 ? "she would not stay upright" : "her weight hangs " + N(r.bg * 100, "0") + " cm under the middle of her hull and keeps her upright") + ". Her periscope sees from " + M(r.peri) + " depth of the keel."));

            tab("mach", "Diesels");
            t.Add(Slide("hp", "Power", 100, 20000, 20, B(Many(d.hp)) + " horsepower, " + N(r.kn, "0.0") + " knots", Pays("speed on the surface, charges faster", "weight, length, cost"))); t.Add(Pick("shafts", "Propellers", Pays("two: turns tighter, one may be lost", "one: simpler, quieter"), Numbers(1, 2, 3, 4)));
            t.Add(Slide("range", "Range", 500, 45000, 100, B(Many(d.range) + " nm") + " at 10 knots", Pays("longer patrols", "weight of fuel, " + Many(r.fuel) + " t now"))); t.Add(Pick("snork", "Snorkel", Pays("runs her diesels at periscope depth, up to " + N(Math.Min(r.kn * .55, 10), "0") + " knots", "a mast that radar can find, research"), O(0, "None"), O(1, "Yes")));
            t.Add(Say("Diesels need air, so dived she lives on her battery. Charging an empty battery takes " + Hours(r.charge) + " with nearly half the power of her diesels."));

            tab("batt", "Battery and motors");
            double quiet = Math.Min(r.quiet, r.knd), top = r.knd; const int K = 40; Func<Func<double, double>, int, string, Curve> curve = (f, color, title) => { var v = Enumerable.Range(0, K).Select(i => f(.6 + (top - .6) * i / (K - 1))).ToArray(); double max = Math.Max(1e-6, v.Max()) * 1.05; return new Curve { title = title, color = color, values = v.Select(x => (float)(x / max)).ToArray(), marks = new[] { (float)((quiet - .6) / Math.Max(.1, top - .6)) } }; };
            t.Add(new Row { curves = new List<Curve> { curve(v => d.Far(r, v), 0xf2c230, "How far, to " + N(top, "0.0") + " knots"), curve(v => Math.Min(r.breath, d.Hours(r, d.Draws(r, v))), 0x4aa3c9, "How long") } });
            t.Add(Say("At " + N(quiet, "0.0") + " knots she goes " + B(Many(d.Far(r, quiet)) + " nm") + " dived in " + Hours(d.Far(r, quiet) / quiet) + ", at full speed " + N(d.Far(r, top), d.Far(r, top) < 10 ? "0.0" : "0") + " nm in " + Hours(d.Far(r, top) / top) + ". The air lasts " + Hours(r.breath) + "."));
            t.Add(Slide("ehp", "Motors", 50, 12000, 10, B(Many(d.ehp)) + " horsepower, " + N(r.knd, "0.0") + " knots", Pays("speed dived", "weight, length, empties the battery"))); t.Add(Slide("creep", "Quiet motors", 0, 800, 1, d.creep < 1 ? "None" : B(N(d.creep, "0")) + " horsepower, " + N(r.kns, "0.0") + " knots", Pays("she is heard only half as far", "weight, cost")));
            t.Add(Slide("bat", "Battery", 5, 600, 1, B(N(d.bat, "0") + " t") + ", " + Many(r.kwh) + " kWh", Pays("longer and further dived", "weight, length, cost"))); t.Add(Pick("cell", "Cells", Pays("newer: more at high speed", "newer: cost, research"), O("old", "Of 1917"), O("std", "Standard"), O("high", "High capacity")));

            tab("torps", "Torpedoes");
            t.Add(Pick("cal", "Tubes of", Pays("larger: more explosive, more range", "larger: weight, room"), SubDesign.Calibers.Select(c => O(c, N(c) + " mm")).ToArray())); t.Add(Pick("torp", "Type", null, Torpedoes.For(d.cal).Select(x => O(x.key, x.title.Split(',')[0])).ToArray()));
            t.Add(Say(tp.title + ", " + tp.country + " " + tp.year + ": " + N(tp.charge, "0") + " kg of explosive, " + Many(tp.range) + " m at " + N(tp.knots) + " knots" + (tp.far > 0 ? " or " + Many(tp.far) + " m at " + N(tp.slow) : "") + "." + (tp.electric ? " Leaves no track of bubbles." : " Its track of bubbles can be seen by day.") + (tp.homing ? " Turns towards the noise of propellers." : "") + (tp.guess == "" ? "" : " Our guess: " + tp.guess + ".")));
            t.Add(Pick("bow", "Tubes at the bow", Pays("a wider spread", "weight, length"), Numbers(0, 2, 4, 6, 8))); t.Add(Pick("aft", "At the stern", Pays("fires while she runs away", "weight, length"), Numbers(0, 1, 2, 4))); t.Add(Pick("ext", "In the casing", Pays("more in the first spread, takes no room inside", "can't be loaded at sea, drag"), Numbers(0, 2, 4, 6)));
            t.Add(Slide("load", "Torpedoes carried", 0, 40, 1, B(N(d.load)) + (r.tubes == 0 ? "" : ", room for " + r.most), Pays("more attacks", "weight, room"))); t.Add(Say("Loading a tube again takes " + N(r.reload) + " minutes. The torpedoes are shapes only for now."));

            tab("arms", "Guns and aircraft");
            t.Add(Slide("guncal", "Deck gun", 0, Guns.Length - 1, 1, d.guns == 0 ? "None" : B(N(d.gun) + " mm") + (d.gun > 150 ? ", two in a turret" : ""), Pays("sinks small ships without a torpedo", "weight high up, drag, " + (d.gun > 0 ? N(SubDesign.Gun(d.gun), "0.0") + " t each" : "slower dived")))); if (d.guns > 0 && d.gun <= 150) t.Add(Pick("guns", "Number", null, Numbers(1, 2)));
            t.Add(Slide("mb", "37 to 40 mm", 0, 10, 1, d.mb == 0 ? "None" : Count(d.mb, "barrel"), Pays("keeps small aircraft off", "drag, more men on deck when she must dive"))); t.Add(Slide("lb", "20 to 25 mm", 0, 8, 1, d.lb == 0 ? "None" : Count(d.lb, "barrel"), Pays("cheap defense", "drag")));
            t.Add(Pick("planes", "Seaplanes", Pays("finds targets far beyond the horizon", "weight high up, drag, slow to dive"), O(0, "None"), O(1, "1"), O(2, "2"), O(3, "3, large"))); t.Add(Say("Guns and hangar cost her " + N(Without(d, r) - r.knd, "0.0") + " knots dived." + (d.skin == "fair" ? " On a streamlined boat the light guns sit in the tower." : "") + " They are shapes only for now."));

            tab("tower", "Tower");
            t.Add(Pick("sty", "Looks", null, SubDesign.Styles.Select(s => O(s.key, s.title)).ToArray())); t.Add(Say("After " + SubDesign.StyleOf(d.sty).after + ", drawn freely. The country is only looks." + (d.skin == "fair" ? " A streamlined boat has a closed sail instead." : "")));
            t.Add(Pick("radar", "Radar", Pays("finds aircraft in time to dive", "research"), O(0, "None"), O(1, "Yes"))); t.Add(Pick("ears", "Hydrophones", Pays("hears ships further away, also dived", "cost, research"), O(0, "None"), O(1, "Simple"), O(2, "Large array")));
            t.Add(Say((r.sees > 0 ? "Dived and slow she hears a convoy " + N(r.sees) + " km away. " : "Dived she hears nothing. ") + "She is heard herself at about " + Many(Math.Round(r.heard / 50) * 50) + " m when she creeps" + (d.creep > 0 ? " on her quiet motors." : ".")));

            tab("rooms", "Compartments");
            t.Add(Slide("bulk", "Bulkheads", 1, 14, 1, B(N(d.bulk)) + ", rooms " + N(d.pl / (d.bulk + 1), "0.0") + " m long", Pays("a hole drowns less of her", "weight")));
            t.Add(Say("Needed of her " + M(d.pl) + " of pressure hull: " + string.Join(", ", r.takes.Select(x => x.Key.ToLowerInvariant() + " " + M(x.Value)).ToArray()) + ". " + (r.room >= r.rooms ? M(r.room - r.rooms) + " are left for the crew." : "")));
            t.Add(Say("With one room drowned she " + (Lifts(d, r) >= 1 ? "can still come up: her tanks lift " + N(Lifts(d, r), "0.0") + " times the water in it." : "can't come up any more: her tanks lift only " + N(Lifts(d, r) * 100, "0") + " % of the water in it.") + " Her crew of " + r.crew + " stops small leaks, never a hole."));

            tab("dmg", "Depth charges"); Damage(t, d, r); return tabs;
        }
        static double Without(SubDesign d, SubFigures r) { return d.guns + d.mb + d.lb + d.planes == 0 ? r.knd : d.Copy(x => { x.gun = 0; x.mb = x.lb = x.planes = 0; }).Figures().knd; }
        static double Lifts(SubDesign d, SubFigures r) { return r.tanks / (.62 * .78 * Math.PI / 4 * d.ph * d.ph * d.Times * d.pl / (d.bulk + 1) * 1.025); }
        Option Mine(KeyValuePair<string, string> p) { SubDesign o = SubDesign.Parse(p.Value); SubFigures f = o.Figures(); return new Option(o.ToString(), p.Key, Many(f.w) + " t, " + N(f.kn, "0.0") + " knots, " + N(f.knd, "0.0") + " dived") { era = Need(o), country = "Yours" }; }
        // the era of its latest option
        static int Need(SubDesign d) { return d.steel == "special" ? 4 : d.cell == "high" || d.snork > 0 ? 3 : d.radar > 0 || d.join == "weld" ? 2 : d.ears > 0 || d.cell == "std" || d.steel == "tensile" ? 1 : 0; }

        void Damage(List<Row> t, SubDesign d, SubFigures r)
        {
            t.Add(Pick("hitby", "Hit her with", null, Weapons.Select(w => O(w.key, w.title)).ToArray())); t.Add(Slide("deep", "Her depth", Math.Ceiling(r.peri), Math.Floor(r.collapse), 1, B(Many(Deep(d, r)) + " m") + (Deep(d, r) > r.safe ? ", below her safe " + Many(r.safe) : ", safe to " + Many(r.safe)), null));
            if (!weapon.touch) t.Add(Slide("off", "It bursts", 1, 25, 1, B(N(off, "0") + " m") + " from her pressure hull", null)); t.Add(Pick("hit", "Where", null, O("next;over", "Above her"), O("next;under", "Below her"))); if (hits.Count > 0) t.Last().options.Add(O("mend", "Mend her"));
            if (hits.Count == 0) { t.Add(Say("Nothing has hit her yet. Click the water round her in the drawing where " + weapon.name.ToLowerInvariant() + (weapon.touch ? " should strike" : " should burst") + ". Water then presses in, the harder the deeper she is, and she tries to come up. You see whether she gets there, and which choice decided it.")); return; }
            Test(d, r); SubMoment a = At(at); bool gone = trial.lost > 0 && at >= trial.lost; double left = trial.lost > 0 ? trial.lost : trial.up;
            string word = trial.lost > 0 ? gone ? "She " + trial.how + " after " + Clock(trial.lost) + "." : "Water is gaining. She will be lost after " + Clock(trial.lost) + "." : trial.up > 0 ? at >= trial.up ? "She reached the surface after " + Clock(trial.up) + "." : "She blows her tanks and rises." : a.water > .5 ? "She leaks, but her pumps are winning." : "She stays down and creeps away.";
            t.Add(Say(B(word))); foreach (Curve c in curves) c.marks = trial.lost > 0 ? new[] { (float)(at / end), (float)Math.Min(1, trial.lost / end) } : new[] { (float)(at / end) };
            curves[0].title = "Depth: " + N(a.depth, "0") + " m"; curves[1].title = "Water: " + Many(a.water) + " t"; curves[2].title = "Air: " + N(a.air * 100, "0") + " %"; t.Add(new Row { curves = curves }); t.Add(Slide("minute", "Time", 0, 1000, 1, B(Clock(at)), null)); t.Add(Pick("time", "", null, play ? O("stop", "Stop") : O("play", "Play again"))); t.Add(Say(string.Join(" ", trial.told.Distinct().ToArray()) + " Her pressure hull holds " + N(a.hull * 100, "0") + " % of what it did, her battery " + N(a.battery * 100, "0") + " %."));
            if (trial.lost > 0) { if (lessons.Count == 0) { t.Add(Say("No single change would have helped much against this. Charges further off, or less depth, would.")); return; } t.Add(Say(saved ? "Any one of these would have saved her:" : "Nothing single would have saved her. These keep her longer:")); t.Add(Pick("lesson", "Give her", null, lessons.Select(c => O(c.key + ":" + c.value, Big(c.text) + (c.at > 0 ? ", " + Clock(c.at) : ""))).ToArray())); }
            else t.Add(Say(lessons.Count > 0 ? "What saved her: " + string.Join(", ", lessons.Select(c => c.text).ToArray()) + ". Without " + (lessons.Count > 1 ? "any one of them" : "that") + " she would have been lost." : "A weaker boat would have lived through this too. Hit her again, or take her deeper."));
        }

        // ---- dials, bars, faults
        public override List<Dial> Figures(string design)
        {
            SubDesign d = D(design); SubFigures r = ran; double quiet = Math.Min(r.quiet, r.knd); Func<string, double, string, int, int, Dial> dial = (title, v, unit, places, better) => new Dial(title, (float)v, unit, places) { better = better };
            return new List<Dial> { dial("Weight", r.w, " t", 0, -1), dial("Speed", r.kn, " kn", 1, 1), dial("Speed dived", r.knd, " kn", 1, 1), dial("Range dived", d.Far(r, quiet), " nm", 0, 1), dial("Dives in", r.dive, " s", 0, -1), dial("Safe depth", r.safe, " m", 0, 1),
                dial("Torpedoes", d.load, "", 0, 1), dial("Heard from", Math.Round(r.heard / 50) * 50, " m", 0, -1), dial("Turning circle", r.turn, " m", 0, -1), dial("Hit points", r.hp, "", 0, 1), dial("Parts", r.parts, "", 0, -1), dial("Cost", r.cost / 1e6, " M", 2, -1) };
        }
        static readonly string[] Loads = { "Hull", "Engines", "Battery", "Fuel", "Arms", "Crew", "Ballast" }; static readonly int[] LoadColors = { 0xa9b5a0, 0xa8533c, 0x4f86b0, 0xd08a3a, 0xc9b84a, 0x9a8fb0, 0x6b7fa0 };
        public override List<RoomBar> Bars(string design)
        {
            SubDesign d = D(design); SubFigures r = ran; double spare = r.lead - .01 * r.w, free = r.room - r.rooms, mark = Math.Min(r.gm < .15 ? r.gm / .15 * .18 : .18 + (r.gm - .15) / .6 * .5, r.bg < .05 ? r.bg / .05 * .18 : .18 + (r.bg - .05) / .5 * .6); string steady = r.gm < .15 ? "would roll over" : r.bg < .05 ? "turns over dived" : mark < .3 ? "tender" : "steady";
            return new List<RoomBar> {
                new RoomBar { title = "Weight", room = r.w, uses = Loads, use = new[] { r.shell + r.outer, r.diesels + r.motors, r.battery, r.fuel, r.torps + r.guns + r.hangar, r.outfit + r.crewT, Math.Max(0, r.lead) }, colors = LoadColors, form = "#,0", say = spare < 0 ? "<color=#ff9955>" + Many(Math.Max(1, -spare)) + " t too much</color>" : Many(spare) + " t spare" },
                new RoomBar { title = "Rooms", room = Math.Max(1, r.room), uses = new[] { "Used" }, use = new[] { r.rooms }, colors = new[] { 0x6fb35a }, say = r.rooms > r.room * 1.005 ? "<color=#ff9955>" + M(r.rooms - r.room) + " too short</color>" : M(Math.Max(0, free)) + " free" },
                new RoomBar { title = "Steady", room = 1, uses = new[] { "", "", "" }, use = new[] { .18, .12, .70 }, colors = new[] { 0xa8533c, 0xc9a23c, 0x5f8f50 }, mark = Math.Max(0, Math.Min(1, mark)), say = steady } };
        }
        public override string Note(string design) { return "Everything fits"; }
        public override string Warning(string design) { return null; }
        public override List<Trouble> Troubles(string design) { D(design); return wrong.ConvertAll(f => { int cut = f.text.IndexOf(": ", StringComparison.Ordinal); return new Trouble { tab = f.tab, title = cut > 0 ? f.text.Substring(0, cut) : f.text, text = cut > 0 ? Big(f.text.Substring(cut + 2)) : "Any one of these puts it right:", cures = f.cures }; }); }
        public override Sketch Draw(string design) { SubDesign d = D(design); bool test = open == "dmg"; if (test && hits.Count > 0) Test(d, ran); return SubSketch.Draw(d, ran, open, test ? hits : null, test && hits.Count > 0 ? trial : null, test && hits.Count > 0 ? At(at) : null, Deep(d, ran)); }
    }
}
