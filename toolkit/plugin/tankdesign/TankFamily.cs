// The tank designer for the window: its tabs, choices, drawing and figures. The rules are in TankDesign.cs, the shapes in TankBuilder.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A real tank as a starting point. Sizes and plates are rounded; "really" is what the real one weighed and drove.</summary>
    public class TankPreset
    {
        public string name, really, country, design; public int era;
        public TankPreset(string name, string really, int era, string country, string design) { this.name = name; this.really = really; this.era = era; this.country = country; this.design = TankDesign.Parse(design).ToString(); }

        const string None = " a2k:ap a2l:3.5 a2c:100 a2f:0 a2n:0 a3k:ap a3l:3.5 a3c:100 a3f:0 a3n:0", He = " a1k:he a1l:4 a1c:85 a1f:12";
        // the same as in mockup/tank-family.js, checked when they were taken over. armt: how the turret is made, which the mock-up doesn't have
        public static readonly TankPreset[] All = {
            new TankPreset("T-26", "Really 9.6 t, 31 km/h", 1, "USSR", "era:Interwar len:4.6 wl:1.9 wu:1.9 hl:0.55 hu:0.6 hsl:25 lsl:20 sa:0 nose:flat pk:30 spon:over hf:15 hn:15 hs:15 hd:15 hr:15 ht:10 hb:6 tf:15 ts:15 tr:15 tt:10 armk:riveted hard:0 amode:own af:0 as:60 ar:40 at:30 am:125 aby:0 mount:turret cform:step roof:1 shape:round th:0.6 tfs:5 tss:0 tfw:78 tb:40 rnd:0 ring:118 tx:40 tz:60 power:hand trv:10 cal:45 bar:46 rec:4.3 brake:0 load:hand dep:6 stab:0 two:0 loads: a0k:ap a0l:3.5 a0c:100 a0f:0 a0n:82" + He + " a1n:40" + None + " rack:sides cC:1 cG:0 cL:1 cD:1 cR:0 cM:0 cE:0 et:line hp:90 eng:rear box:crash drive:front gear:38 lit:290 sus:leaf wheels:8 lap:0 tw:26 roll:1 ride:40 plan:round cup:big mant:shield"),
            new TankPreset("T-34 (1941)", "Really 26.5 t, 53 km/h", 2, "USSR", "era:Early_WWII len:5.9 wl:2 wu:3 hl:0.6 hu:0.6 hsl:60 lsl:50 sa:40 nose:flat pk:30 spon:over hf:45 hn:45 hs:40 hd:45 hr:40 ht:20 hb:15 tf:45 ts:45 tr:45 tt:20 armk:welded hard:0 amode:own af:0 as:60 ar:40 at:30 am:125 aby:0 mount:turret cform:step roof:1 shape:hex th:0.6 tfs:20 tss:30 tfw:62 tb:20 rnd:0 ring:142 tx:0 tz:0 power:electric trv:10 cal:76 bar:41 rec:4.3 brake:0 load:hand dep:5 stab:0 two:0 loads: a0k:aphe a0l:3.6 a0c:100 a0f:2 a0n:37" + He + " a1n:40" + None + " rack:floor cC:1 cG:0 cL:1 cD:1 cR:1 cM:0 cE:0 et:diesel hp:500 eng:rear box:crash drive:rear gear:64 lit:460 sus:christie wheels:5 lap:0 tw:50 roll:0 ride:40 cup:big mant:drum"),
            new TankPreset("Sherman M4A1", "Really 30 t, 39 km/h", 3, "USA", "era:Late_WWII len:5.8 wl:1.8 wu:2.6 hl:0.75 hu:0.7 hsl:50 lsl:35 sa:0 nose:flat pk:30 spon:over hf:50 hn:60 hs:38 hd:40 hr:38 ht:20 hb:20 tf:76 ts:50 tr:50 tt:25 armk:cast hard:0 amode:own af:0 as:60 ar:40 at:30 am:125 aby:0 mount:turret cform:step roof:1 shape:cast th:0.74 tfs:20 tss:8 tfw:72 tb:60 rnd:55 ring:175 tx:35 tz:0 power:hydraulic trv:10 cal:75 bar:40 rec:4.3 brake:0 load:hand dep:10 stab:1 two:0 loads: a0k:capped a0l:3.7 a0c:100 a0f:0.5 a0n:50" + He + " a1n:40" + None + " rack:sides cC:1 cG:1 cL:1 cD:1 cR:1 cM:0 cE:0 et:radial hp:400 eng:rear box:synchro drive:front gear:37 lit:660 sus:volute wheels:6 lap:0 tw:42 roll:1 ride:43 plan:oval tlo:8 cup:split mant:plate"),
            new TankPreset("Panther G", "Really 44.8 t, 46 km/h", 3, "Germany", "era:Late_WWII len:6.9 wl:2 wu:3.25 hl:0.7 hu:0.7 hsl:55 lsl:55 sa:30 nose:flat pk:30 spon:over hf:80 hn:50 hs:50 hd:40 hr:40 ht:16 hb:17 tf:110 ts:45 tr:45 tt:16 armk:welded hard:0 amode:own af:0 as:60 ar:40 at:30 am:125 aby:0 mount:turret cform:step roof:1 shape:wedge th:0.8 tfs:12 tss:25 tfw:50 tb:65 rnd:5 ring:165 tx:45 tz:0 power:hydraulic trv:10 cal:75 bar:70 rec:5.3 brake:1 load:hand dep:8 stab:0 two:0 loads: a0k:capped a0l:3.7 a0c:100 a0f:0.5 a0n:42" + He + " a1n:40" + None + " rack:sides cC:1 cG:1 cL:1 cD:1 cR:1 cM:0 cE:0 et:vee hp:700 eng:rear box:regen drive:front gear:40 lit:730 sus:torsion wheels:8 lap:1 tw:66 roll:0 ride:54 cup:dome mant:drum"),
            new TankPreset("StuG III G", "Really 24 t, 40 km/h", 3, "Germany", "era:Late_WWII len:5.5 wl:2.05 wu:2.75 hl:0.65 hu:0.35 hsl:10 lsl:25 sa:0 nose:flat pk:30 spon:over hf:80 hn:80 hs:30 hd:30 hr:50 ht:15 hb:15 tf:80 ts:30 tr:30 tt:12 armk:welded hard:0 amode:own af:0 as:60 ar:40 at:30 am:125 aby:0 mount:sup cform:step roof:1 shape:box th:0.6 tfs:12 tss:10 tfw:95 tb:10 rnd:0 ring:150 tx:0 tz:-20 power:hand trv:10 cal:75 bar:48 rec:4.3 brake:1 load:hand dep:6 stab:0 two:0 loads: a0k:capped a0l:3.7 a0c:100 a0f:0.5 a0n:32" + He + " a1n:22" + None + " rack:sides cC:1 cG:1 cL:1 cD:1 cR:0 cM:0 cE:0 et:vee hp:300 eng:rear box:synchro drive:front gear:36 lit:310 sus:torsion wheels:6 lap:0 tw:40 roll:1 ride:40"),
        };
    }

    public class TankFamily : DesignFamily
    {
        public static readonly TankFamily One = new TankFamily();
        public Func<List<KeyValuePair<string, string>>> Own = () => new List<KeyValuePair<string, string>>();
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public override string Header { get { return "TANK DESIGNER"; } }
        public override string FirstTab { get { return "real"; } }
        public override float High { get { return 264; } }
        public override float NameWide { get { return 112; } }
        public override float SlideWide { get { return 210; } }

        // what is looked at: a plate, a shell. Not part of the design
        string face = "hf"; int slot, seen; string textOf; TankDesign last;
        public override int Seen { get { return seen; } }
        TankDesign D(string design) { if (last == null || textOf != design) { last = TankDesign.Parse(design); textOf = design; } return last; }

        public override string Name(string design)
        {
            string plain = D(design).ToString(); TankPreset like = TankPreset.All.FirstOrDefault(p => p.design == plain); if (like != null) return like.name;
            TankDesign d = D(design); return N(d.Run().t, "0") + " t " + (d.Turret ? "tank" : "casemate tank") + ", " + N(d.cal) + " mm";
        }

        public override string Get(string design, string key)
        {
            TankDesign d = D(design);
            switch (key)
            {
                case "face": return d.Has(face) ? face : "hf";
                case "slot": return Slot(d).ToString(Plain);
                case "preset": string plain = d.ToString(); return TankPreset.All.Select(p => p.design).Concat(Own().Select(p => TankDesign.Parse(p.Value).ToString())).FirstOrDefault(p => p == plain) ?? "";
            }
            return d.Get(key);
        }

        int Slot(TankDesign d) { return d.N("a" + slot + "n") > 0 || d.Total == 0 ? slot : Enumerable.Range(0, 4).First(i => d.N("a" + i + "n") > 0); }

        public override string Set(string design, string key, string value)
        {
            if (key == "face") { if (face != value) { face = value; seen++; } return design; }
            if (key == "slot")
            {
                int to; if (int.TryParse(value, out to) && to >= 0 && to < 4) { if (slot != to) { slot = to; seen++; } }
                if (D(design).N("a" + slot + "n") > 0) return design; key = "a" + slot + "n"; value = "10"; seen++;       // a new kind of shell
            }
            if (key == "preset") return TankDesign.Parse(value).ToString();
            TankDesign d = TankDesign.Parse(design); d.Set(key, value); return d.ToString();
        }

        // ---- rows
        static string N(double v, string how = "0.##") { return v.ToString(how, Plain); }
        static string B(string t) { return "<b>" + t + "</b>"; }
        static string Cm(double v) { return N(v, "0") + " cm"; }
        static string Kg(double v) { return v < 1 ? N(v * 1000, "0") + " g" : N(v, "0.0") + " kg"; }
        static string Seconds(double s) { return N(s, s < .95 ? "0.00" : "0.0") + " s"; }
        static Row Pick(string key, string title, IEnumerable<Option> options, bool tall = false) { return new Row { key = key, title = title, options = options.ToList(), tall = tall }; }
        static Row Slide(string key, string title, double least, double most, double step, string text) { return new Row { key = key, title = title, least = (float)least, most = (float)most, step = (float)step, text = text }; }
        static Row Say(string title, string text) { return new Row { title = title, text = text }; }
        static IEnumerable<Option> From(TankDesign.Kind[] table) { return table.Select(k => new Option(k.id, k.title, k.hint)); }

        public override List<DesignTab> Tabs(string design)
        {
            TankDesign d = D(design); TankFigures r = d.Run(); TankLayout l = r.lay; var tabs = new List<DesignTab>(); List<Row> t = null; Action<string, string> tab = (id, title) => { var n = new DesignTab { id = id, title = title }; tabs.Add(n); t = n.rows; };

            tab("real", "Real tanks");
            t.Add(new Row { key = "preset", search = true, options = TankPreset.All.Select(p => new Option(p.design, p.name, p.really) { era = p.era, country = p.country })
                .Concat(Own().Select(p => { TankDesign o = TankDesign.Parse(p.Value); return new Option(o.ToString(), p.Key, N(o.Run().t, "0.0") + " t, " + N(o.Run().top, "0") + " km/h") { era = o.Era, country = "Yours" }; })).ToList() });

            tab("hull", "Hull");
            t.Add(Slide("len", "Length", 3.5, 10, .1, B(N(d.len, "0.0") + " m")));
            t.Add(Slide("wu", "Upper width", Math.Min(d.wu, d.Least), 4.6, .05, B(N(d.wu, "0.00") + " m") + ", at least " + N(d.Least, "0.00") + " for this " + (d.Turret ? "turret" : "gun")));
            t.Add(Slide("wl", "Lower width", .8, 2.6, .05, B(N(d.wl, "0.00") + " m") + ", " + N(d.wl + d.tw / 50, "0.00") + " with tracks"));
            if (d.wu > d.wl + .02) t.Add(Pick("spon", "Sponsons", new[] { new Option("over", "Full length"), new Option("mid", "Middle only", "lighter, less room") }));
            t.Add(Slide("hu", "Upper height", .2, 1.4, .05, B(N(d.hu, "0.00") + " m"))); t.Add(Slide("hl", "Lower height", .3, 1.4, .05, B(N(d.hl, "0.00") + " m") + ", hull " + N(d.hu + d.hl, "0.00") + " in total"));
            t.Add(Pick("nose", "Nose", new[] { new Option("flat", "Flat"), new Option("pike", "Pike nose", "two plates that meet in a point") })); if (d.nose == "pike") t.Add(Slide("pk", "Swept back", 10, 45, 1, B(N(d.pk) + "°") + ", weaker when turned"));
            t.Add(Slide("hsl", "Upper front slope", 0, 75, 1, B(N(d.hsl) + "°") + ", takes " + Cm(l.run) + " of length")); t.Add(Slide("lsl", "Lower front slope", 0, 75, 1, B(N(d.lsl) + "°") + ", takes " + Cm(l.low))); t.Add(Slide("sa", "Side slope", 0, 45, 1, B(N(d.sa) + "°")));
            t.Add(Say("Inside", B(N(r.room, "0.0") + " m³") + ". Without slopes it would be " + N(d.RoomWithoutSlopes, "0.0"))); t.Add(Pick("era", "Technology", TankDesign.Eras.Select(e => new Option(e, e))));

            tab("arm", "Armor"); string f = d.Has(face) ? face : "hf";
            t.Add(Pick("amode", "Thickness", From(TankDesign.Ratios), true));
            if (d.amode != "own")
            {
                t.Add(Slide("af", "Front", 5, 250, 1, B(N(d.af) + " mm")));
                if (d.amode == "set") { t.Add(Slide("as", "Sides", 5, 150, 1, B(N(d.@as) + " %") + " of the front, " + N(d.af * d.@as / 100, "0") + " mm")); t.Add(Slide("ar", "Rear", 5, 150, 1, B(N(d.ar) + " %") + ", " + N(d.af * d.ar / 100, "0") + " mm")); t.Add(Slide("at", "Roof and floor", 5, 100, 1, B(N(d.at) + " %") + ", " + N(d.af * d.at / 100, "0") + " mm")); }
                t.Add(Slide("am", d.Turret ? "Turret" : "Casemate", 50, 200, 5, B(N(d.am) + " %") + " of the hull's thickness")); t.Add(Pick("aby", "Applies to", new[] { new Option(0, "Plate thickness"), new Option(1, "Protection", "sloped plates get thinner") }));
            }
            Func<char, IEnumerable<Option>> plates = c => TankDesign.Plates.Select((p, i) => new { p, i }).Where(q => q.p[0] == c && d.Has(q.p)).Select(q => new Option(q.p, TankDesign.PlateNames[q.i], N(d.N(q.p)) + " mm"));
            t.Add(new Row { key = "face", title = "Hull", options = plates('h').ToList(), tall = true, tight = true }); t.Add(new Row { key = "face", title = d.Turret ? "Turret" : "Casemate", options = plates('t').ToList(), tall = true, tight = true });
            t.Add(Slide(f, TankDesign.PlateNames[Array.IndexOf(TankDesign.Plates, f)], 5, 250, 1, B(N(d.N(f)) + " mm") + (d.Lean(f) > .5 ? " at " + N(d.Lean(f), "0") + "°" : "") + ", as good as " + B(N(d.Protects(f), "0") + " mm")));
            t.Add(Pick("armk", "Hull is", From(TankDesign.Joints))); t.Add(Pick("armt", (d.Turret ? "Turret" : "Casemate") + " is", From(TankDesign.Joints))); t.Add(Pick("hard", "Hardened", new[] { new Option(0, "No"), new Option(1, "Face-hardened", "up to 80 mm: 10 % stronger, a third dearer") }));

            tab("mnt", "Gun mount / turret"); bool b = l.blend;
            t.Add(Pick("mount", "Mount", new[] { new Option("turret", "Turret", "turns all round"), new Option("sup", "Casemate", "low, bigger gun, turns little") }));
            if (!d.Turret) t.Add(Pick("cform", "Front", new[] { new Option("step", "Upright box", "StuG, Ferdinand"), new Option("blend", "One plate with the hull", "Jagdpanther, SU-100") }));
            t.Add(Pick("roof", "Roof", new[] { new Option(1, "Closed"), new Option(0, "Open", "lighter, better view, no cover") }));
            if (d.Turret) t.Add(Slide("ring", "Ring", 60, 240, 1, B(Cm(d.ring)) + ", needs " + N(d.RingFor(r.need)) + ", hull allows " + N(d.Most))); else t.Add(Say("Width inside", B(Cm(d.Have)) + ", the gun needs " + N(r.need)));
            t.Add(Slide("tx", "Front to rear", 0, 100, 1, l.to - l.from < 3 && d.Turret ? "No room to move" : B(N((d.Turret ? l.xc : l.x0) / 100, "0.00") + " m") + " from the nose"));
            t.Add(Slide("tz", "Side to side", -100, 100, 2, l.z1 < 1.5 ? "Centered, no room to the sides" : Math.Abs(l.z) < .8 ? B("Centered") + ", up to " + Cm(l.z1) + " each way" : B(Cm(Math.Abs(l.z)) + (l.z > 0 ? " left" : " right")) + " of center"));
            if (d.Turret) { t.Add(Pick("shape", "Shape", From(TankDesign.Shapes))); t.Add(Pick("plan", "From above", From(TankDesign.Plans))); }
            t.Add(Slide("th", "Height", .3, 1.2, .02, B(Cm(d.th * 100)) + ", gun aims down to " + d.AimsDown(20) + "°")); if (b) t.Add(Say("Front slope", B(N(d.hsl) + "°") + ", the same as the hull's upper front")); else t.Add(Slide("tfs", "Front slope", 0, 60, 1, B(N(d.tfs) + "°")));
            if (d.Turret)
            {
                t.Add(Slide("tss", "Side slope", 0, 50, 1, B(N(d.tss) + "°"))); t.Add(Slide("tfw", "Front width", 45, 110, 1, B(N(d.tfw) + " %") + " of the ring")); t.Add(Slide("tb", "Bustle", 0, 150, 5, B(Cm(d.tb)) + (d.tb >= 40 ? ", balances the gun" : ""))); t.Add(Slide("rnd", "Rounding", 0, 100, 5, B(N(d.rnd) + " %"))); t.Add(Slide("tlo", "Lower part", 0, 40, 1, d.tlo < .5 ? "Straight down" : B(N(d.tlo) + "°") + ", leans in under the sides"));
                t.Add(Pick("cup", "Hatch", From(TankDesign.Hatches))); t.Add(Pick("mant", "Gun shield", From(TankDesign.Shields))); t.Add(Pick("bin", "Stowage box", new[] { new Option(0, "None"), new Option(1, "At the rear") }));
                t.Add(Pick("power", "Traverse", From(TankDesign.Drives))); t.Add(Say("Speed", B(N(r.turn, "0") + "°") + " a second, full circle in " + N(360 / r.turn, "0") + " s"));
            }
            else { t.Add(Slide("tb", "Extra length", 0, 150, 5, B(Cm(d.tb)) + " behind the gun crew")); t.Add(Slide("trv", "Traverse", 5, 25, 1, B(N(d.trv) + "°") + " to each side")); }

            if (d.Turret)
            {
                tab("tur", "Real turrets");
                t.Add(new Row { key = "like", search = true, options = TankDesign.RealTurrets.Select(q => new Option(q.id, q.title, q.hint.ToLowerInvariant().Contains(q.joint) ? q.hint : q.hint + ", " + q.joint) { era = q.era, country = q.country }).ToList() });
            }

            tab("gun", "Gun");
            t.Add(Slide("cal", "Caliber", 8, 152, 1, B(N(d.cal, "0") + " mm")));
            t.Add(new Row { key = "cal", title = "Common calibers", tight = true, options = TankDesign.Calibers.Select(c => { TankDesign o = d.Copy(q => q.Set("cal", N(c))); double needs = o.Need(), has = o.Have; bool fits = needs <= has + 10; double ring = o.RingFor(needs); return new Option(N(c), N(c) + " mm") { why = fits ? null : "needs " + (d.Turret ? "a ring of " + N(ring) + " cm, you have " + N(d.ring) : "a width of " + N(needs) + " cm, you have " + N(has)) }; }).ToList() });
            t.Add(Slide("bar", "Barrel length", 15, 70, 1, B("L/" + N(d.bar)) + ", " + N(d.cal * d.bar / 1000, "0.00") + " m")); if (r.oversize > 0) t.Add(Say("Oversized", "Bigger than " + d.era + " guns: " + B(N(r.oversize * 100, "0") + " %") + " heavier, shells " + B(N(35 * Math.Min(1, r.oversize), "0") + " %") + " slower"));
            t.Add(Slide("rec", "Recoil length", 1.5, 9, .1, B(Cm(d.Recoil)) + (d.rec < 3 ? ", saves room, kicks hard" : d.rec > 6 ? ", gentle, needs room" : ""))); t.Add(Say("Recoil", B(N(r.force, "0") + " kN") + ", the tank rocks for " + B(N(r.rock, "0.0") + " s")));
            t.Add(Pick("brake", "Muzzle", new[] { new Option(0, "Plain"), new Option(1, "Muzzle brake", "a third less recoil, kicks up dust") })); t.Add(Pick("load", "Loading", TankDesign.Loading.Select(k => new Option(k.id, k.title, k.hint, null, k.id == "belt" && d.cal > 57 ? "up to 57 mm" : null))));
            t.Add(Slide("dep", "Gun depression", 0, 20, 1, B(N(d.dep) + "°") + " down")); t.Add(Pick("stab", "Stabilizer", new[] { new Option(0, "None"), new Option(1, "Vertical"), new Option(2, "Two-axis") }));

            tab("ammo", "Ammo"); int s = Slot(d); string a = "a" + s; Shell round = d.Round(s); double[] h = TankDesign.Of(TankDesign.Shells, round.kind); var kinds = Enumerable.Range(0, 4).Where(i => d.N("a" + i + "n") > 0 || i == s).ToList(); int next = Enumerable.Range(0, 4).FirstOrDefault(i => !kinds.Contains(i));
            t.Add(new Row { key = "loads", title = "Loadout", options = TankDesign.Mixes.Select(m => new Option(m.id, m.title)).ToList() });
            t.Add(Pick("slot", "Shells", kinds.Select(i => new Option(i, TankDesign.The(TankDesign.Shells, d.Get(a.Substring(0, 1) + i + "k")).title, N(d.N("a" + i + "n")) + " carried")).Concat(kinds.Count < 4 ? new[] { new Option(next, "Add", "another shell") } : new Option[0]), true));
            t.Add(Say("Penetration", B(N(round.At(100), "0") + " mm") + " at 100 m, " + B(N(round.At(500), "0")) + " at 500 m, " + B(N(round.At(1000), "0")) + " at 1000 m. Speed " + B(N(round.speed, "0") + " m/s")));
            t.Add(Pick(a + "k", "Type", TankDesign.Shells.Select(k => new Option(k.id, k.title)))); t.Add(Say("", TankDesign.The(TankDesign.Shells, round.kind).hint + ". Shell " + Kg(round.shot) + ", whole round " + Kg(round.kg)));
            t.Add(Slide(a + "n", "Carried", 0, d.Many, d.cal <= 20 ? 10 : 1, B(N(d.N(a + "n"))) + " of " + N(d.Total) + " rounds")); t.Add(Slide(a + "l", "Shell length", 2, 6, .1, B(Cm(round.shellLong)) + ". Longer is heavier")); t.Add(Slide(a + "c", "Propellant", 50, 140, 5, B(Kg(round.powder)) + ". More kicks harder"));
            if (h[3] > 0) t.Add(Slide(a + "f", "Explosive filler", h[2], h[3], .5, B(Kg(round.filler)) + (round.kind == "aphe" || round.kind == "capped" ? ". Less penetration" : "")));
            if (round.must) t.Add(Say("Ammo", "Two-piece: this round is too big to load in one")); else t.Add(Pick("two", "Ammo", new[] { new Option(0, "One-piece", "faster to load"), new Option(1, "Two-piece", "fits a smaller ring") }));
            t.Add(Pick("rack", "Stowage", TankDesign.Racks.Select(k => new Option(k.id, k.id == "turret" && d.Turret ? "Turret bustle" : k.title, k.hint)), true)); t.Add(Say("", "Reload " + B(Seconds(r.reload)) + ", tank " + B(N(r.hits, "0")) + " hit points. This ammo costs it " + N(r.loss, "0")));

            tab("crew", "Crew"); int atGun, inHull, seats = d.Seats(out atGun, out inHull); t.Add(Say("Crew", B(N(d.Crew)) + " of " + seats + " seats: " + atGun + " at the gun, " + inHull + " in the hull"));
            foreach (TankDesign.Kind k in TankDesign.Roles) { int now = (int)d.N(k.id), most = (int)k.n[0]; bool gun = k.n[1] > 0; int free = Math.Min(14 - d.Crew, gun ? atGun - r.men : inHull - r.hullMen); t.Add(new Row { key = k.id, title = k.title, tight = true, options = Enumerable.Range(0, most + 1).Select(i => new Option(i, N(i), null, null, i > now + Math.Max(0, free) ? "no seat" : null)).ToList(), text = k.hint }); }
            t.Add(Say("Reload", B(Seconds(r.reload)) + (r.extra == "" ? "" : ", " + r.extra))); foreach (var w in r.why) t.Add(Say("", w.Key + ": " + (w.Value < 0 ? "−" : "+") + N(Math.Abs(w.Value), "0.0") + " s"));

            tab("eng", "Engine"); string no = b ? "needs an upright casemate" : null;
            t.Add(Pick("et", "Type", From(TankDesign.Engines))); t.Add(Slide("hp", "Power", 30, 1000, 10, B(N(d.hp) + " hp") + ", " + N(d.hp / r.t, "0.0") + " hp per ton")); t.Add(Pick("eng", "Position", new[] { new Option("rear", "Rear"), new Option("mid", "Middle", "gun at the back", null, no), new Option("front", "Front", "shields the crew", null, no) }));
            t.Add(Pick("box", "Transmission", From(TankDesign.Boxes))); t.Add(Pick("drive", "Drive wheels", new[] { new Option("front", "Front", "heavier, shields the driver"), new Option("rear", "Rear", "saves room") }));
            t.Add(Slide("gear", "Gearing", 5, 75, 1, (d.gear < 20 ? "Low" : d.gear < 45 ? "Medium" : "High") + ", climbs " + N(r.climb, "0") + "°")); t.Add(Say("Top speed", B(N(r.top, "0") + " km/h") + ". " + (r.push < r.geared * .98 ? "Geared for " + N(r.geared, "0") + ", but the engine is too weak" : "Limited by the gearing, the engine has power for " + N(Math.Min(120, r.push), "0"))));
            t.Add(Slide("lit", "Fuel", 50, 1500, 10, B(N(d.lit) + " litres") + ", " + N(Math.Round(r.range / 10) * 10) + " km of range"));

            tab("trk", "Tracks");
            t.Add(Pick("sus", "Suspension", TankDesign.Springs.Select(k => new Option(k.id, k.title)))); t.Add(Say("", "All five look the same for now, with a swing arm on each wheel")); t.Add(Slide("wheels", "Wheels per side", 3, 10, 1, B(N(d.wheels)))); t.Add(Pick("lap", "Layout", new[] { new Option(0, "In a row"), new Option(1, "Overlapping") }));
            t.Add(Slide("tw", "Track width", 20, 80, 1, B(Cm(d.tw)))); t.Add(Pick("roll", "Return rollers", new[] { new Option(0, "No"), new Option(1, "Yes") })); t.Add(Slide("ride", "Ground clearance", 25, 60, 1, B(Cm(d.ride)))); t.Add(Say("Weight", B(N(r.trk, "0.0") + " t") + " for both tracks"));
            return tabs;
        }

        public override List<Dial> Figures(string design)
        {
            TankDesign d = D(design); TankFigures r = d.Run(); return new List<Dial> { new Dial("Weight", (float)r.t, " t", 1), new Dial("Speed", (float)r.top, " km/h"), new Dial("Range", (float)Math.Round(r.range / 10) * 10, " km"), new Dial("Hit points", (float)r.hits), new Dial("Reload", (float)r.reload, " s", r.reload < .95 ? 2 : 1),
                new Dial("Pierces", (float)r.best.pen, " mm"), new Dial("Front", (float)Math.Min(d.Protects("hf"), d.Protects("tf")), " mm"), new Dial("Crew", d.Crew), new Dial("Cost", (float)r.cost) };
        }

        public override string Note(string design) { return D(design).Advice() ?? "Everything fits"; }
        public override string Warning(string design) { return null; }
        public override List<Trouble> Troubles(string design) { return D(design).Faults().ConvertAll(f => new Trouble { tab = f.tab, title = f.title, text = f.text, cures = f.cures }); }
        public override string Lit(string design, string tab) { return tab == "arm" ? "arm:face:" + Get(design, "face") : tab; }

        static readonly int[] Colors = { 0xa4533a, 0x8f9b90, 0xc98a3c, 0xd9c48c, 0x6fae5a, 0x4f7f86, 0x9a86b8 }, TowerColors = { 0x6fae5a, 0xb7bcb0, 0xd9c48c };
        public override List<RoomBar> Bars(string design)
        {
            TankFigures r = D(design).Run(); var o = new List<RoomBar> { new RoomBar { title = "Hull", room = r.room, uses = TankDesign.Uses, use = r.use, colors = Colors } }; if (r.use2 != null) o.Add(new RoomBar { title = "Turret", room = r.room2, uses = TankDesign.TowerUses, use = r.use2, colors = TowerColors }); return o;
        }

        // ---- the drawing: cut open from the side; the second view has the front above and the plan below. x from the nose to the rear, the ground at 0, up is minus
        static readonly KeyValuePair<double, int>[] Heat = { new KeyValuePair<double, int>(15, 0x5a3a38), new KeyValuePair<double, int>(25, 0x7d4034), new KeyValuePair<double, int>(45, 0xa4533a), new KeyValuePair<double, int>(70, 0xc98a3c), new KeyValuePair<double, int>(110, 0xc9b84a), new KeyValuePair<double, int>(160, 0x7fa95a), new KeyValuePair<double, int>(230, 0x4f9a86), new KeyValuePair<double, int>(1e9, 0x5b8fc0) };
        static Vector2 P(double x, double y) { return new Vector2((float)x, (float)y); }
        // the smallest convex outline, clockwise on the screen, without its shortest edges
        static Vector2[] Outline(IEnumerable<Vector2> all)
        {
            var p = all.OrderBy(q => q.x).ThenBy(q => q.y).ToList(); var o = new List<Vector2>(); Func<Vector2, Vector2, Vector2, float> turn = (a, b, c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            for (int pass = 0; pass < 2; pass++) { int from = o.Count; foreach (Vector2 v in pass == 0 ? p : Enumerable.Reverse(p)) { while (o.Count >= from + 2 && turn(o[o.Count - 2], o[o.Count - 1], v) <= 1e-3f) o.RemoveAt(o.Count - 1); o.Add(v); } o.RemoveAt(o.Count - 1); }
            for (int i = o.Count - 1; i >= 0 && o.Count > 4; i--) if ((o[i] - o[(i + 1) % o.Count]).magnitude < 3) o.RemoveAt(i); return o.ToArray();
        }
        static void See(Piece p, float share) { p.fill.a = (byte)(255 * share); }

        // each edge of an outline (clockwise on the screen) as a plate of its thickness; tag null: no plate
        static IEnumerable<KeyValuePair<string, Vector2[]>> Steel(Vector2[] p, string[] tags, Func<string, double> thick)
        {
            int n = p.Length; var a = new Vector2[n]; var way = new Vector2[n]; for (int i = 0; i < n; i++) { way[i] = (p[(i + 1) % n] - p[i]).normalized; a[i] = p[i] + new Vector2(-way[i].y, way[i].x) * (tags[i] == null ? 0 : (float)Math.Max(1.2, thick(tags[i]))); }
            Func<int, Vector2> inner = i => { int o = (i + n - 1) % n; float cross = way[o].x * way[i].y - way[o].y * way[i].x; if (Mathf.Abs(cross) < .02f) return a[i]; Vector2 q = a[i] - a[o]; return a[o] + way[o] * ((q.x * way[i].y - q.y * way[i].x) / cross); };
            for (int i = 0; i < n; i++) if (tags[i] != null) yield return new KeyValuePair<string, Vector2[]>(tags[i], new[] { p[i], p[(i + 1) % n], inner((i + 1) % n), inner(i) });
        }

        public override Sketch Draw(string design)
        {
            TankDesign d = D(design); TankFigures r = d.Run(); TankLayout l = r.lay; var o = new Sketch { most = 1.2f }; SketchView v = o.side, w = o.front; w.title = "Front"; bool tur = d.Turret; Func<string, string> F = f => "arm:face:" + f; Func<string, int> Q = f => Heat.First(k => d.N(f) <= k.Key).Value; Func<string, double> thick = f => d.N(f) / 10;
            double L = l.L, HL = d.hl * 100, HU = d.hu * 100, T = d.tw, WL = d.wl * 100, WU = d.wu * 100, yb = -d.ride, yn = yb - HL, yt = yn - HU, H = HL + HU, run = l.run, low = Math.Min(l.low, L * .6), h = d.th * 100, c = d.cal / 10, ring = d.ring, xc = l.xc, floor = yb - 3 - d.hb / 10;
            // inside the hull
            v.Shape("hull", 0x66705f, new[] { 0, yn, run, yt, L - HU * .12, yt, L, yn }.Select(q => (float)q).ToArray()); v.Shape("hull", 0x525a4d, new[] { 0, yn, L, yn, L - HL * .2, yb, low, yb }.Select(q => (float)q).ToArray());
            Action<double, double> kerb = (x, y) => { float a = (float)x, b = (float)y; v.Shape("crew", 0x8a8f72, a - 13, b, a - 11, b - 26, a + 11, b - 26, a + 13, b); v.Round("crew", 0x7fbf5f, a, b - 38, 15, 14); v.Round("crew", 0xf2f2ea, a - 6, b - 40, 3.6f, 4.2f); v.Round("crew", 0x14170f, a - 7, b - 40, 1.6f, 1.8f); };
            Action<string, int, double, double, double, double> box = (t, color, x, y, across, tall) => v.Box(t, color, (float)x, (float)y, (float)across, (float)tall);
            double eh = H * .72, ew = Math.Max(8, l.el - 15); box("eng", 0x8f5a45, l.ex, floor - eh * .7, ew, eh * .7); for (int i = 0; i < 6; i++) box("eng", d.et == "diesel" ? 0x8d8f6a : 0xa98348, l.ex + 4 + i * (ew - 8) / 6, floor - eh, Math.Max(2, (ew - 8) / 6 - 3), eh * .45); double fh = Math.Min(H * .75, 8 + d.lit / 1500 * H * .8); box("eng", 0xc98a3c, l.ex + l.el - 12, floor - fh, 10, fh);
            double gx = d.drive == "front" ? Math.Max(6, low * .5 + 4) : L - HL * .2 - 36; box("eng", 0x8f9b90, gx, floor - 24, 28, 24); double s0 = d.drive == "front" ? gx + 28 : l.ex + l.el - 2, s1 = d.drive == "front" ? l.ex : gx; if (s1 - s0 > 4) box("eng", 0xc4c9bb, s0, floor - 8, s1 - s0, 4);
            if (tur) { box("mnt", 0x6f7b70, xc - ring / 2 + 4, floor - 5, ring - 8, 3); foreach (int q in new[] { -1, 1 }) box("mnt", 0x6f7b70, xc + q * (ring / 2 - 5) - 1, yt, 2.4, H - 9); }
            foreach (Seat q in l.seats) kerb(q.x, floor - 4);
            Shell big = r.shells.OrderByDescending(q => q.kg).FirstOrDefault(); double rw = Math.Max(2.2, d.cal * .05), rl = big == null ? 40 : Math.Min(H * .9, big.shellLong + big.caseLong); int rounds = (int)Math.Min(14, Math.Ceiling(d.Total / 8));
            Action<double, double> shell = (x, y) => { box("ammo", 0xc9a24a, x - rw, y - rl * .6, rw * 2, rl * .6); v.Shape("ammo", 0x5d6658, new[] { x - rw * .85, y - rl * .6, x - rw * .5, y - rl * .85, x, y - rl, x + rw * .5, y - rl * .85, x + rw * .85, y - rl * .6 }.Select(q => (float)q).ToArray()); };
            if (d.rack == "floor" || d.rack == "wet") for (int i = 0; i < rounds; i++) { double x = xc - l.half + rl * .3 + i % 2 * Math.Min(rl * 1.05, l.half), y = floor - 7 - i / 2 * (rw * 2 + 1); box("ammo", 0xc9a24a, x, y - rw, rl * .6, rw * 2); v.Shape("ammo", 0x5d6658, new[] { x, y - rw * .85, x - rl * .3, y, x, y + rw * .85 }.Select(q => (float)q).ToArray()); }
            else if (d.rack == "sides" || !tur) for (int i = 0; i < rounds; i++) shell(xc - l.half + 8 + i * Math.Min(rw * 2 + 2, (l.half * 2 - 10) / Math.Max(1, rounds)), floor - 6);
            // the gun crew, then the gun, turret or casemate
            double y0 = yt - (tur ? 4 : 0), Fx = tur ? xc - ring * .6 : l.blend ? run : l.x0, Rx = tur ? xc + ring * .56 : l.x1 - 2, slope = l.blend ? d.hsl : d.tfs, ft = Math.Min(h * Math.Tan(slope * Math.PI / 180), (Rx - Fx) * .6), tb = tur ? d.tb : 0, gy = y0 - h * (tur ? .5 : l.blend ? .3 : .4), px = Fx + (y0 - gy) * Math.Tan(slope * Math.PI / 180) + 8;
            Vector2[] body = tur ? new[] { P(Fx, y0), P(Fx + ft, y0 - h), P(Rx + tb - h * .08, y0 - h), P(Rx + tb, y0 - Math.Max(tb > 5 ? h * .22 : 0, h * .1)), P(Rx, y0) } : new[] { P(Fx, y0), P(Fx + ft, y0 - h), P(Rx - h * .12, y0 - h), P(Rx, y0) }; string[] names = tur ? new[] { "tf", "tt", "tr", "tr", null } : new[] { "tf", "tt", "tr", null };
            // other outlines are taken from the body itself
            Vector2[] above = null, ahead = null; if (tur && (d.plan != "hex" || d.tlo > 0))
            {
                List<Vector3> real = TankBuilder.Tower(d).Corners(); double foot = yt; body = Outline(real.Select(q => P(xc - q.z * 100, foot - q.y * 100))); above = Outline(real.Select(q => P(xc - q.z * 100, l.z - q.x * 100))); ahead = Outline(real.Select(q => P(l.z - q.x * 100, foot - q.y * 100)));
                names = body.Select((q, i) => { Vector2 way = (body[(i + 1) % body.Length] - q).normalized; return way.x > .9f ? "tt" : way.x < -.7f ? null : way.y < 0 ? "tf" : "tr"; }).ToArray();
            }
            v.Add("mnt", 0x6a7564, body); int men = Math.Min(8, r.men); double room = tur ? Rx - Fx - 30 : l.half * 2 - 20, gap = Math.Min(36, room / Math.Max(1, men)); for (int i = men - 1; i >= 0; i--) kerb((tur ? Rx - 20 : xc + l.half - 10) - i * gap, y0 + Math.Max(6, 56 - h * .86));
            if (d.rack == "turret" && tur) for (int i = 0; i < 4; i++) v.Round("ammo", 0xc9a24a, (float)(Rx + tb - 16), (float)(y0 - h * .3 - i * c * 1.7), (float)(c * .75));
            double len = Math.Max(c * d.bar, d.cal < 20 ? 60 : 0), muzzle = px - len + c * 4; box("gun", 0x7d837a, px, gy - c * .95, c * 2, c * 1.9); box("gun", 0xa3a99d, px + c * 2, gy - c * 1.3, c * 2, c * 2.6); v.Shape("gun", 0x8a8f88, new[] { muzzle, gy - c * .72, px - len * .35, gy - c * .86, px, gy - c * 1.15, px, gy + c * 1.15, px - len * .35, gy + c * .86, muzzle, gy + c * .72 }.Select(q => (float)q).ToArray()); if (d.brake == 1) box("gun", 0x6f7b70, muzzle - c * 2.4, gy - c * 1.15, c * 2.4, c * 2.3);
            Vector2[] hull = { P(0, yn), P(run, yt), P(L - HU * .12, yt), P(L, yn), P(L - HL * .2, yb), P(low, yb) }; string[] tags = { "hf", "ht", "hr", "hr", "hb", "hn" };
            See(v.Box(F("hs"), Q("hs"), (float)(L * .42), (float)(yt + HU * .3), (float)(L * .16), (float)(HU * .4)), .85f); See(v.Box(F("hd"), Q("hd"), (float)(L * .42), (float)(yn + HL * .15), (float)(L * .16), (float)(HL * .3)), .85f); See(v.Box(F("ts"), Q("ts"), (float)(xc - 14), (float)(y0 - h * .75), 28, (float)(h * .4)), .85f);
            foreach (var p in Steel(hull, tags, thick)) v.Add(F(p.Key), Q(p.Key), p.Value); foreach (var p in Steel(body, names, f => d.Has(f) ? thick(f) : 0)) if (d.Has(p.Key)) v.Add(F(p.Key), Q(p.Key), p.Value);
            double mh = c * 1.8 + 5; v.Shape("gun", 0xb7bcb0, new[] { px - 12, gy - mh + 3, px, gy - mh, px, gy + mh, px - 12, gy + mh - 3 }.Select(q => (float)q).ToArray()); if (tur) box("mnt", 0xf2c230, xc - ring / 2, y0 - 1, ring, 5);
            // tracks, see-through, so that the crew behind them can be seen
            double top = Math.Min(d.ride + HL - 4, (d.ride + HL) * (d.wu <= d.wl + .02 ? .92 : 1) - 4), er = Math.Min(Math.Max(15, Math.Min(27, (d.ride + HL) * .24)), (top - 10) / 2), ey = -(top - er - 4), f0 = er * .8 + Math.Max(0, l.low * .12), rt = L - er * .75, x1 = f0 - ey * .8 + 4, x2 = rt + ey * .72 - 4, sp = (x2 - x1) / d.wheels, R = Math.Min((d.lap == 1 ? 1.6 : .95) * sp / 2, (top - 9) / (d.roll == 1 ? 2.5 : 2)) * (d.sus == "volute" || d.sus == "leaf" ? .82 : 1);
            Func<double, Vector2[]> belt = q => new[] { P(x1, -q), P(x2, -q), P(rt + er * .8 - q, ey + er * .7), P(rt + er + 2 - q, ey), P(rt + er * .6, ey - er * .8 + q * .5), P(rt, -top + q), P(f0, -top + q), P(f0 - er * .6, ey - er * .8 + q * .5), P(f0 - er - 2 + q, ey), P(f0 - er * .8 + q, ey + er * .7) }; v.Add("trk", 0x7a7466, belt(0), belt(5));
            for (int i = 0; i < d.wheels; i++) { float x = (float)(x1 + (i + .5) * sp), y = (float)(-5 - R); See(v.Round("trk", 0x4d564a, x, y, (float)R), .6f); v.Round("trk", 0x8f9b90, x, y, (float)(R * .24)); } if (d.roll == 1) for (int i = 1; i < 4; i++) v.Round("trk", 0x8f9b90, (float)(f0 + (rt - f0) * i / 4), (float)(-top + 10), 5);
            foreach (double q in new[] { f0, rt }) See(v.Round("trk", q == f0 == (d.drive == "front") ? 0xa98348 : 0x4d564a, (float)q, (float)ey, (float)er), .8f);
            // from the front, the tank's left on the right
            double fw = WU / 2, rf = Math.Max(12, fw - HU * Math.Tan(d.sa * Math.PI / 180)), z = l.z, all = Math.Max(fw, WL / 2 + T); Action<string, int, double[]> put = (t, color, xy) => w.Shape(t, color, xy.Select(q => (float)q).ToArray());
            foreach (int q in new[] { -1, 1 }) w.Box("trk", 0x7a7466, (float)(q > 0 ? WL / 2 : -WL / 2 - T), (float)-top, (float)T, (float)top);
            put(F("hn"), Q("hn"), new[] { -WL / 2, yb, WL / 2, yb, WL / 2, yn, -WL / 2, yn }); put(F("hf"), Q("hf"), new[] { -fw, yn, fw, yn, rf, yt, -rf, yt }); double wide = tur ? ring * .56 : rf, roof = tur ? Math.Max(wide * .3, wide - h * Math.Tan(d.tss * Math.PI / 180)) : Math.Max(rf * .5, rf - h * Math.Tan(d.sa * Math.PI / 180)), at = tur ? z : 0, fr = tur ? Math.Min(ring / 2 * d.tfw / 100, wide) : wide;
            if (ahead != null) w.Add(F("ts"), Q("ts"), ahead); else if (tur) put(F("ts"), Q("ts"), new[] { at - wide, y0, at - roof, y0 - h, at + roof, y0 - h, at + wide, y0 }); put(F("tf"), Q("tf"), new[] { at - fr, y0, at - Math.Min(fr, roof), y0 - h, at + Math.Min(fr, roof), y0 - h, at + fr, y0 }); if (tur) w.Box("mnt", 0xf2c230, (float)(z - ring / 2), (float)(y0 - 1), (float)ring, 5);
            w.Round("gun", 0xb7bcb0, (float)z, (float)gy, (float)(c * 1.6 + 6)); w.Round("gun", 0x8a8f88, (float)z, (float)gy, (float)c); w.Round("gun", 0x0d0f0c, (float)z, (float)gy, (float)(c * .5));
            // from above, nose to the left
            double over = Math.Max(0, -muzzle + (d.brake == 1 ? c * 2.4 : 0)), back = Math.Max(0, Rx + tb - L), yo = all + 22, mid = (L + back - over) / 2; Func<double, double> X = x => x - mid; foreach (int q in new[] { -1, 1 }) w.Box("trk", 0x7a7466, (float)X(f0 - er), (float)(yo + (q > 0 ? WL / 2 : -WL / 2 - T)), (float)(rt - f0 + 2 * er), (float)T);
            double pw = d.spon == "mid" ? WL / 2 : fw, pk = l.pk; put("hull", 0x59634f, new[] { X(0), yo, X(pk), yo - pw, X(L), yo - pw, X(L), yo + pw, X(pk), yo + pw }); if (d.spon == "mid") put("hull", 0x59634f, new[] { X(L * .2), yo - fw, X(L * .8), yo - fw, X(L * .8), yo + fw, X(L * .2), yo + fw }); put(F("ht"), Q("ht"), new[] { X(run), yo, X(run + pk * rf / fw), yo - Math.Min(rf, pw), X(L - 3), yo - Math.Min(rf, pw), X(L - 3), yo + Math.Min(rf, pw), X(run + pk * rf / fw), yo + Math.Min(rf, pw) });
            put("eng", 0x8f5a45, new[] { X(l.ex), yo + l.engineLeft, X(l.ex + l.el), yo + l.engineLeft, X(l.ex + l.el), yo + l.engineRight, X(l.ex), yo + l.engineRight }); foreach (Seat q in l.seats) w.Round("crew", 0x7fbf5f, (float)X(q.x), (float)(yo + q.z), 15);
            if (above != null) w.Add(F("tt"), d.Has("tt") ? Q("tt") : 0x2b302a, above.Select(q => P(X(q.x), yo + q.y)).ToArray()); else if (tur) { double a = ring / 2 * d.tfw / 100 * .96; put(F("tt"), d.Has("tt") ? Q("tt") : 0x2b302a, new[] { X(Fx), yo + z - a, X(xc - ring * .12), yo + z - wide, X(xc + ring * .42), yo + z - wide, X(Rx + tb), yo + z - wide * .66, X(Rx + tb), yo + z + wide * .66, X(xc + ring * .42), yo + z + wide, X(xc - ring * .12), yo + z + wide, X(Fx), yo + z + a }); } else { put(F("ts"), Q("ts"), new[] { X(Fx), yo - rf, X(Rx), yo - rf, X(Rx), yo + rf, X(Fx), yo + rf }); put(F("tt"), d.Has("tt") ? Q("tt") : 0x2b302a, new[] { X(Fx + ft), yo - roof, X(Rx - h * .12), yo - roof, X(Rx - h * .12), yo + roof, X(Fx + ft), yo + roof }); }
            double size = tur ? ring : l.half * 1.9; for (int i = 0; i < men; i++) { double a = men == 1 ? 0 : -1.9 + 3.8 * i / (men - 1), q = men == 1 ? 0 : size * .29; w.Round("crew", 0x7fbf5f, (float)X(xc + Math.Cos(a) * q), (float)(yo + (tur ? z : 0) + Math.Sin(a) * q), 12); } w.Box("gun", 0x8a8f88, (float)X(muzzle), (float)(yo + z - c * .8), (float)(px - muzzle), (float)(c * 1.6)); if (d.brake == 1) w.Box("gun", 0x6f7b70, (float)X(muzzle - c * 2.4), (float)(yo + z - c * 1.2), (float)(c * 2.4), (float)(c * 2.4));
            foreach (SketchView q in new[] { v, w }) { float a = float.MaxValue, b = a, e = float.MinValue, g = e; foreach (Piece p in q.pieces) foreach (Vector2[] line in p.outlines) foreach (Vector2 u in line) { a = Mathf.Min(a, u.x); e = Mathf.Max(e, u.x); b = Mathf.Min(b, u.y); g = Mathf.Max(g, u.y); } q.frame = Rect.MinMaxRect(a - 2, b - 2, e + 2, g + 2); }
            Action<string, string, double, double> name = (t, text, x, y) => o.labels.Add(new SketchLabel(t, text, (float)x, (float)y)); name("hull", "Upper hull", run * .6 + 10, yn - HU * .5); name("hull", "Lower hull", L * .8, yn + HL * .3); if (tur) { name("mnt", "Ring", xc - ring * .44, yt - 2); name("mnt", "Turret", xc + ring * .4, y0 - h * .7); } else name("mnt", "Casemate", xc, y0 - h * .8); name("gun", "Gun", px - len * .45, gy); name("gun", "Breech", px + c * 3, gy); name("eng", "Engine", l.ex + l.el * .5, floor - eh * .6); name("eng", "Gearbox", gx + 14, floor - 14); name("trk", "Drive wheel", d.drive == "front" ? f0 : rt, ey);
            Seat driver = l.seats.FirstOrDefault(q => q.who == 'D'); if (driver != null) name("crew", "Driver", driver.x, floor - 45); string f_ = Get(design, "face"); int m_ = Array.IndexOf(tags, f_), n_ = Array.IndexOf(names, f_); Vector2 spot = m_ >= 0 ? (hull[m_] + hull[(m_ + 1) % 6]) / 2 : n_ >= 0 ? (body[n_] + body[(n_ + 1) % body.Length]) / 2 : f_ == "ts" ? P(xc, y0 - h * .5) : P(L * .5, f_ == "hs" ? yn - HU * .5 : yn + HL * .3);
            name("arm", (f_[0] == 'h' ? "Hull " : tur ? "Turret " : "Casemate ") + TankDesign.PlateNames[Array.IndexOf(TankDesign.Plates, f_)].ToLowerInvariant(), spot.x, spot.y); return o;
        }
    }
}
