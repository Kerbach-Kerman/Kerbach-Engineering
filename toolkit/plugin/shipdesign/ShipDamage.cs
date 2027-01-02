// What torpedoes and bombs do to a designed ship, and what is wrong with a design: the mock-up's rules (mockup/ship-rules.js), carried over like ShipDesign.cs.
// This is the window's quick estimate, which has to show how the choices pull. In the game the water is worked out room by room (../shiptest/Flooding.cs).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KerbachEngineering.Design
{
    /// <summary>The ship so many minutes after the hits. lost: "", "capsizes", "sinks" or "burns out"; text: what each bomb did.</summary>
    public class ShipState { public double w, list, trim, sink, edge, through, leak, stopped, pumped, power, fill, hp, fire, kn; public int hitM, hitS, burnt; public string lost = "", why = ""; public List<string> bombs = new List<string>(); }

    /// <summary>One change that would have saved her, or one thing that did. at: minutes until she is lost with it, 0 if never.</summary>
    public class ShipLesson { public string key, value, text; public double at, w; }

    public partial class ShipDesign
    {
        class Blow { public string where, text; public double hp, fire; public int burnt; }
        class Struck { public double v0, m, x, fire, power; public int hitM, hitS, torps; public List<Blow> B; }
        class Minute { public double f, leak, stopped, pumped, hp, burnt; }

        // one torpedo of 300 kg: which rooms it opens
        void Hole(ShipFigures r, double at, out double x0, out double x1, out double z0, out double z1, out double v)
        {
            double l = lwl / (bulk + 1), n = Math.Ceiling(9 / l) + (bulk < 12 ? 1 : 0), half = bwl / 2 * (1 - .75 * Math.Pow(Math.Abs(at), 2.4)), stop = lay >= 3 ? 1.1 * lay : lay * .6, deep = Math.Min(half, (stop + (lay >= 3 ? half * .12 : half * .75)) * (1 - tb / 300));
            x0 = at * lwl / 2 - n * l / 2; x1 = at * lwl / 2 + n * l / 2; z0 = half - deep; z1 = half; v = n * l * deep * Math.Min(r.T + 1.5, 11) * .72 * 1.025;
        }

        /// <summary>The rooms one torpedo opens, for the drawing: along the ship and out from the middle line.</summary>
        public void Opened(ShipFigures r, double at, out double x0, out double x1, out double z0, out double z1) { double v; Hole(r, at, out x0, out x1, out z0, out z1, out v); }

        Struck Hit(ShipFigures r, IList<ShipHit> hits)
        {
            var s = new Struck(); var seen = new Dictionary<double, int>();
            foreach (ShipHit h in hits)
            {
                if (h.bomb) continue; double x0, x1, z0, z1, q; Hole(r, h.at, out x0, out x1, out z0, out z1, out q); double k = h.side + Nearest(h.at * 8), c = h.at * lwl / 2; int n; seen.TryGetValue(k, out n); seen[k] = ++n;
                if (Math.Abs(c + .1 * lwl) < r.plant / 2 && (lay < 3 || n > 1)) s.hitM++; if (h.at < -.75) s.hitS++;
                double v = q / Math.Pow(n, .6) * (1 - .008 * (bulk - 16)); s.v0 += v; s.m += h.side * v * (z0 + z1) / 2; s.x += v * (x0 + x1) / 2; s.torps++;
            }
            s.B = hits.Where(h => h.bomb).Select(h => Bomb(r, h)).ToList(); s.hitM += s.B.Count(b => b.where == "machinery"); s.fire = Math.Min(1.2, s.B.Sum(b => b.fire)); s.power = s.hitM > 0 ? (units > 0 ? Math.Max(0, 1 - .5 * s.hitM) : 0) : 1; return s;
        }

        // a fire minute by minute, one step for two: aviation fuel, loaded aircraft and closed sides feed it, crew and pumps fight it. 1 is a burning hangar
        List<Minute> Track(ShipFigures r, Struck S)
        {
            double feed = .030 * (sides == "closed" ? 1.35 : 1) * (.6 + .4 * Math.Min(2.5, (r.planes + .6 * r.stores) / 900)), fight = .046 * r.eff * (.6 + .4 * new[] { .5, 1, 1.5 }[pump] * S.power);
            double f = S.fire, leak = 0, stopped = 0, pumped = 0, hp = Math.Max(0, r.hp - S.torps * 1500 - S.B.Sum(b => b.hp)), burnt = 0, a0 = new[] { 0, .15, .42, .6 }[skill] * Clamp(r.ease, .7, 1.05), b0 = new[] { .05, .2, .4 }[pump] * S.power; var all = new List<Minute>(1001);
            for (int i = 0; i <= 1000; i++)
            {
                double busy = Math.Min(1, f); all.Add(new Minute { f = f, leak = leak, stopped = stopped, pumped = pumped, hp = hp, burnt = burnt }); double d = 2.2 * S.v0 * (Math.Exp(-i * 2 / 60.0) - Math.Exp(-(i + 1) * 2 / 60.0)), a = a0 * (1 - .6 * busy), b = b0 * (1 - .4 * busy); leak += d; stopped += d * a; pumped += d * (1 - a) * b;
                hp = Math.Max(0, hp - f * r.hp * .0045 * 2); burnt += f * r.below * .004 * 2; f = f < .02 ? 0 : Clamp(f * (1 + 2 * (feed * (1 - f / 3) - fight * (1 + .5 * Math.Max(0, .5 - f)))), 0, 2);
            }
            return all;
        }

        public ShipState Afloat(ShipFigures r, IList<ShipHit> hits, double min = double.PositiveInfinity) { Struck S = Hit(r, hits); return At(r, S, S.B.Count > 0 ? Track(r, S) : null, min); }

        // water comes through the holes at once, then leaks on through torn walls; the crew stops leaks, pumps throw water out, and with power she is also leveled
        ShipState At(ShipFigures r, Struck S, List<Minute> track, double min)
        {
            bool end = double.IsInfinity(min); Func<double, double> f = T => end ? 1 : 1 - Math.Exp(-min / T); double L = lwl; var o = new ShipState { power = S.power, hitM = S.hitM, hitS = S.hitS };
            o.leak = 2.2 * S.v0 * f(60); o.stopped = o.leak * new[] { 0, .15, .42, .6 }[skill] * Clamp(r.ease, .7, 1.05); o.pumped = (o.leak - o.stopped) * new[] { .05, .2, .4 }[pump] * S.power; o.hp = Math.Max(0, r.hp - S.torps * 1500);
            if (S.B.Count > 0)
            {
                double i = Math.Min(1000, end ? 1000 : min / 2); int j = (int)Math.Floor(i); double u = i - j; Minute A = track[j], Z = track[Math.Min(1000, j + 1)];
                o.leak = A.leak + (Z.leak - A.leak) * u; o.stopped = A.stopped + (Z.stopped - A.stopped) * u; o.pumped = A.pumped + (Z.pumped - A.pumped) * u; o.hp = A.hp + (Z.hp - A.hp) * u; o.fire = A.f + (Z.f - A.f) * u;
                o.burnt = (int)Math.Min(r.air, Nearest(A.burnt + (Z.burnt - A.burnt) * u + S.B.Sum(b => b.burnt)));
            }
            o.fill = f(4); o.through = S.v0 * o.fill; o.w = o.through + o.leak - o.stopped - o.pumped; double share = S.v0 > 0 ? o.w / S.v0 : 0;
            double keep = 1 - (new[] { 0, .2, .38 }[pump] * S.power + (skill > 2 ? .1 : 0)) * (1 - .5 * Math.Min(1, o.fire)) * f(25), gm = Math.Max(.15, .9 + .6 * r.gm), deg = 180 / Math.PI;
            o.list = Math.Atan(S.m * share * keep / ((r.t + o.w) * gm)) * deg; o.trim = Math.Atan(S.x * share / ((r.t + o.w) * L * .95)) * deg; o.sink = o.w / (1.025 * L * bwl * .78);
            o.edge = Math.Max(.5, r.floor) + (sides == "closed" ? 2.5 : 0) - (bs > 0 ? 1 : 0) - o.sink - Math.Tan(Math.Abs(o.list) / deg) * bwl / 2 - Math.Tan(Math.Abs(o.trim) / deg) * L * .45;
            bool over = Math.Abs(o.list) > 28, full = o.w > .36 * r.t, wet = o.edge < -1 || over || full;
            o.lost = wet ? (Math.Abs(o.list) > 16 ? "capsizes" : "sinks") : o.hp <= 0 ? "burns out" : ""; o.why = over ? "the water lay on one side and pulled her over" : full ? "there was more water than she can carry" : o.edge < -1 ? "the water reached the hangar" : o.hp <= 0 ? "the fire ate all her hit points" : "";
            double screws = Math.Max(0, 1 - S.hitS / (double)shafts); o.bombs = S.B.Select(b => b.text).ToList(); o.kn = S.power * screws > 0 && o.hp > 0 ? Speed(r.t + o.w, shp * S.power * screws) * (1 - Math.Min(.5, Math.Abs(o.list) / 40)) : 0; return o;
        }

        // a 500 kg bomb. Armor-piercing: goes through 100 mm in all, little explosive. High-explosive: 45 mm, and it sets things alight. GUESS
        Blow Bomb(ShipFigures r, ShipHit h)
        {
            bool ap = h.pierces, mid = Math.Abs(h.at) < .6, hangar = Math.Abs(h.at * lwl / 2 + lwl * .03) < r.hl / 2; double p = (ap ? 100 : 45) - fd, hot = ap ? .12 : .42, mend = Nearest(60 / r.eff); int below = Math.Min(r.air, r.below); string name = ap ? "The armor-piercing bomb" : "The high-explosive bomb", lower = ap ? "the armor-piercing bomb" : "the high-explosive bomb";
            if (p <= 0) return new Blow { where = "deck", hp = ap ? 100 : 400, fire = r.deck > 0 && !ap ? .15 : 0, text = "Flight deck armor of " + fd.ToString("0", Plain) + " mm stops " + lower + "." + (r.deck > 0 && !ap ? " Parked aircraft catch fire." : " Flying goes on.") };
            if (hangar && (!ap || (p -= mid ? hdk : 0) <= 0)) return new Blow { where = "hangar", hp = ap ? 600 : 1000, burnt = (int)Nearest(below * (ap ? .08 : .2)), fire = hot * (sides == "closed" ? 1.2 : 1), text = name + " bursts in the hangar. " + (sides == "closed" ? "Closed sides hold blast and heat in." : "Open sides let the blast out.") + " The deck is mended after " + mend + " minutes." };
            if (!hangar && !ap || (p -= mid ? mdk : 0) <= 0 || !mid || Math.Abs(h.at * lwl / 2 + .1 * lwl) >= r.plant / 2) return new Blow { where = "hull", hp = 1300, burnt = hangar ? (int)Nearest(below * .05) : 0, fire = hot * .6, text = name + " bursts " + (p <= 0 ? "on the armor deck, which saves the machinery" : hangar ? "below the hangar" : "in the crew's quarters") + ". The deck is mended after " + mend + " minutes." };
            return new Blow { where = "machinery", hp = 1800, burnt = (int)Nearest(below * .05), fire = hot, text = "No deck stops " + lower + ": it bursts in the machinery. " + (units > 0 ? "The other unit keeps running." : "All power is gone, for the pumps too.") };
        }
        /// <summary>Where a bomb bursts: deck, hangar, hull or machinery.</summary>
        public string Bursts(ShipFigures r, ShipHit h) { return Bomb(r, h).where; }

        /// <summary>Minutes until she is lost, or 0.</summary>
        public double LostAt(ShipFigures r, IList<ShipHit> hits)
        {
            Struck S = Hit(r, hits); if (S.B.Count > 0) { List<Minute> t = Track(r, S); for (int m = 0; m <= 1990; m += 2) if (At(r, S, t, m).lost != "") return Math.Max(1, m); return 0; }
            if (At(r, S, null, double.PositiveInfinity).lost == "") return 0; double a = 0, b = 2000; for (int i = 0; i < 24; i++) { double m = (a + b) / 2; if (At(r, S, null, m).lost != "") b = m; else a = m; } return b;
        }

        static readonly double[] Places = { 0, .35, -.35, .6, -.6, .15, -.15, .45, -.45, .25, -.25, .7 };
        int Survives(ShipFigures r) { var h = new List<ShipHit>(); foreach (double at in Places) { h.Add(new ShipHit { at = at }); if (Afloat(r, h).lost != "") return h.Count - 1; } return Places.Length; }

        /// <summary>Lost: which single change would have saved her (saved), or else kept her up longest. Afloat: which single thing saved her. Every line is tried with the same hits. may: may this option be used?</summary>
        public List<ShipLesson> Lessons(IList<ShipHit> hits, out double lost, out bool saved, Func<string, string, bool> may = null)
        {
            ShipFigures r = Run(); lost = LostAt(r, hits); saved = false; bool bombs = hits.Any(h => h.bomb); double was = lost; var o = new List<ShipLesson>();
            Action<bool, string, double, string> add = (when, key, value, text) => { if (when) o.Add(new ShipLesson { key = key, value = value.ToString(Plain), text = text }); }; Action<string, string, string> say = (key, value, text) => o.Add(new ShipLesson { key = key, value = value, text = text });
            Action<ShipLesson> go = c => { ShipDesign d = Copy(x => x.Put(c.key, c.value)); ShipFigures q = d.Run(); c.at = d.LostAt(q, hits); c.w = d.Afloat(q, hits).w; };
            if (lost > 0)
            {
                add(lay < 5, "lay", Math.Max(3, lay + 1), Math.Max(3, lay + 1) + " side layers"); add(bulk < 30, "bulk", Math.Min(30, bulk + 6), Math.Min(30, bulk + 6) + " bulkheads"); add(pump < 2, "pump", pump + 1, pump > 0 ? "many pumps" : "normal pumps"); add(skill < 3, "skill", skill + 1, skill > 1 ? "a veteran crew" : "a trained crew");
                add(units == 0, "units", 1, "machinery in separate units"); add(bwl < 43, "bwl", Nearest(bwl * 10 + 20) / 10, "2 m more beam"); add(hgt < 33, "hgt", Nearest(hgt * 10 + 20) / 10, "2 m more height");
                if (bombs) { add(fd < 50, "fd", 50, "50 mm on the flight deck"); add(fd < 80, "fd", 80, "80 mm on the flight deck"); add(hdk < 60, "hdk", 60, "60 mm on the hangar deck"); if (sides == "closed") say("sides", "open", "open hangar sides"); add(str > 4, "str", 4, "less fuel and bombs aboard"); }
                if (sides == "open") say("sides", "closed", "closed hangar sides"); add(tb < 50, "tb", 50, "a torpedo bulkhead of 50 mm");
                if (may != null) o.RemoveAll(c => !may(c.key, c.value)); foreach (ShipLesson c in o) go(c); List<ShipLesson> yes = o.Where(c => c.at == 0).OrderBy(c => c.w).ToList(); saved = yes.Count > 0;
                return (saved ? yes : o.Where(c => c.at > was * 1.1).OrderByDescending(c => c.at).ToList()).Take(3).ToList();
            }
            add(lay > 0, "lay", Math.Min(1, lay - 1), "her side layers"); add(bulk > 10, "bulk", 8, "her many bulkheads"); add(pump > 0, "pump", 0, "her pumps"); add(skill > 1, "skill", 1, "her trained crew"); add(units > 0, "units", 0, "her separate machinery units");
            if (bombs) { add(fd >= 15, "fd", 0, "her armored flight deck"); add(hdk > 0, "hdk", 0, "her hangar deck armor"); if (sides == "open") say("sides", "closed", "her open hangar sides"); }
            foreach (ShipLesson c in o) go(c); return o.Where(c => c.at > 0).ToList();
        }

        static double Up(double v) { return Math.Ceiling(v * 10) / 10; }
        static string S(double v) { return v.ToString("0.#", Plain); }
        /// <summary>Everything that is wrong with her, each with ways to put it right.</summary>
        public List<ShipFault> Faults(ShipFigures r)
        {
            var o = new List<ShipFault>(); Func<string, string, ShipFault> bad = (tab, text) => { var f = new ShipFault { tab = tab, text = text }; o.Add(f); return f; }; double lower = Nearest(hgt * 10 - 20) / 10;
            if (r.floor < 1.95) bad("hangar", "The hangar floor is " + (r.floor < 0 ? "under water" : "only " + M1(r.floor) + " above the water")).Cure(true, S(Up(hgt + 2.2 - r.floor)) + " m high", "hgt", Up(hgt + 2.2 - r.floor)).Cure(lev > 1, "One hangar level", "lev", 1);
            if (r.gm < .8) { double b = Math.Min(45, Up(bwl * Math.Sqrt(1 + (1 - r.gm) * .9 / (.052 * bwl * bwl / (r.T * cb))))); bad("hull", "Top-heavy: she would roll over" + (r.worst.Count > 0 ? ". Most of it comes from " + r.worst[0].Key : "")).Cure(true, "Beam " + S(b) + " m", "bwl", b).Cure(bi > 0, "No turrets beside the island", "bi", 0).Cure(fd > 0, "No armor on the flight deck", "fd", 0).Cure(ball < 10 && r.T < 11.5, "10 % ballast", "ball", 10).Cure(bc > 0, "No big guns", "bc", 0).Cure(r.floor > 4, "2 m less height", "hgt", lower); }
            if (r.T > 12.5)
            {
                double l = Math.Min(330, Math.Ceiling(lwl * r.T / 11.8)), b = Math.Min(45, Up(bwl * r.T / 11.8 + .5)); bad("hull", "Too heavy: she lies " + M1(r.T) + " deep, 12.5 at most").Cure(l > lwl, "Hull " + S(l) + " m long", "lwl", l).Cure(b > bwl, "Beam " + S(b) + " m", "bwl", b).Cure(ball > 0, "No ballast", "ball", 0).Cure(bc > 0, "No big guns", "bc", 0)
                    .Cure(belt > 20, "Half the belt armor", "belt", Nearest(belt / 2)).Cure(range > 6000, "Less fuel: 6,000 nm", "range", 6000).Cure(shp > 20000, "Two thirds of the power", "shp", Nearest(shp / 1500) * 1000).Cure(hgt > 20, "2 m less height", "hgt", lower);
            }
            if (r.over > 0)
            {
                PlaneFit g = r.group.First(x => x.over > 0); bool none = g.hangar != "" && g.deck != ""; ShipFault f = bad("planes", none ? g.t.title + ": " + g.hangar + ", and " + g.deck : "No room for " + r.over + " of " + r.air + " aircraft");
                if (none) Ashore(f, g.t); else f.Cure(true, "Carry " + Math.Min(r.room, r.air - 1), "group", Math.Min(.97, (r.air - r.over) / (double)r.air)).Cure(park == 0, "Park on deck too", "park", 1);
            }
            PlaneFit no = r.group.FirstOrDefault(g => g.fly != "" && g.over == 0 && !g.t.saved);
            if (no != null) { bool steam = no.t.t > 13 || no.t.run == 0; ShipFault f = bad("planes", no.t.title + " can't take off: " + no.fly).Cure(no.t.span <= r.clear && no.t.t <= 32 && cat != "steam", steam ? "Steam catapult" : "Hydraulic catapult", "cat", steam ? "steam" : "hyd").Cure(bo > 0, "One turret less on the bow", "bo", bo - 1); Ashore(f, no.t); }
            if (bi > 0 && side == "none") bad("guns", "No island for the turrets to stand beside").Cure(true, "None there", "bi", 0).Cure(true, "Island to starboard", "side", "star");
            if (r.fl < 80) bad("guns", "The bow guns leave only " + Nearest(r.fl) + " m of flight deck").Cure(true, bo - 1 + " on the bow", "bo", Math.Max(0, bo - 1));
            if (hl > .82 * lwl) bad("hangar", "The hangar is too long for the hull").Cure(true, Math.Floor(.82 * lwl) + " m long", "hl", Math.Floor(.82 * lwl));
            if (hw > .96 * bwl) bad("hangar", "The hangar is wider than the hull").Cure(true, Math.Floor(.96 * bwl) + " m wide", "hw", Math.Floor(.96 * bwl));
            if (fl > 1.12 * lwl) bad("deck", "The flight deck hangs too far over bow and stern").Cure(true, Math.Floor(1.12 * lwl) + " m long", "fl", Math.Floor(1.12 * lwl));
            if (fw > bwl * 1.35 && ang == 0) bad("deck", "A straight deck this wide needs more beam").Cure(true, Math.Floor(bwl * 1.35) + " m wide", "fw", Math.Floor(bwl * 1.35));
            if (ang > 0 && fw < bwl * 1.45) bad("deck", "An angled deck must reach out to port").Cure(true, Math.Ceiling(bwl * 1.45) + " m wide", "fw", Math.Ceiling(bwl * 1.45)).Cure(true, "Straight deck", "ang", 0);
            if (fw < hw + 1) bad("deck", "The flight deck is narrower than the hangar").Cure(true, Math.Ceiling(hw + 1) + " m wide", "fw", Math.Ceiling(hw + 1));
            double most = Math.Min(.44 * lwl, .58 * lwl - r.mags), hp = Math.Floor(shp * most / r.plant / 1000) * 1000;
            if (r.plant > most) bad("mach", "Machinery" + (r.mags > 1 ? " and big-gun magazines take " : " takes ") + Nearest(r.plant + r.mags) + " m of the hull, " + Nearest(most + r.mags) + " at most").Cure(hp >= 5000, hp.ToString("#,0", Plain) + " horsepower", "shp", hp).Cure(r.mags > 1, "No big guns", "bc", 0);
            double edge = (h1 + (h2p == "isl" ? 0 : h2)) * 9 + r.bat * 8 + (lf > 0 ? 0 : le * 21); int out_ = lf > 0 ? SideLifts(r).Count(q => !q.within) : 0;
            if (out_ > 0) bad("hangar", "No room within the deck for " + (out_ == le ? le > 1 ? "the side lifts" : "the side lift" : out_ + " of the " + le + " side lifts")).Cure(true, "Let them stick out", "lf", 0).Cure(lc + le > 1, "One side lift less", "le", le - 1).Cure(lsz > 15, "Smaller lifts", "lsz", Math.Floor(lsz * .85));
            if (edge > 1.55 * r.fl) bad("guns", "Not enough deck edge for these guns and lifts").Cure(h1 > 0, "Fewer single mounts", "h1", Math.Max(0, Math.Floor(h1 - (edge - 1.55 * r.fl) / 9))).Cure(h2 > 0 && h2p == "edge" && side != "none", "Twins beside the island", "h2p", "isl").Cure(le > 0 && lf == 0, "Side lifts within the deck", "lf", 1).Cure(le > 0 && lf == 0, "One edge lift less", "le", le - 1).Cure(h2 > 0, "Fewer twins", "h2", h2 - 1).Cure(mb + lb > 0, "Half the light guns", "mb", mb > 1 ? mb / 4 * 2 : 0);
            return o;
        }
        // a saved craft has no number of its own: the whole line of craft is written anew without it
        void Ashore(ShipFault f, Plane p)
        {
            if (!p.saved) { f.Cure(true, "Leave them ashore", p.key, 0); return; }
            ShipDesign d = (ShipDesign)MemberwiseClone(); d.Saved(Saved().Where(c => c.Key.title != p.title)); f.Cure(true, "Leave them ashore", "craft", d.craft);
        }
    }
}
