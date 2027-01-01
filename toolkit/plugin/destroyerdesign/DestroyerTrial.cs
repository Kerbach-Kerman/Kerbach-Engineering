// What torpedoes and bombs do to a designed destroyer, for the window. Her rooms, pumps and fire are the same ones as in the game (../shippart/Flooding.cs, Fire.cs); only how she lies in the water is worked out
// more simply here: list, trim and depth from the weight of the water in her, without waves or swing. ../destroyerpart/tests compares both.   No calls into the game.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>at: -1 stern to 1 bow; side: 1 starboard; kind: torpedo, large or bomb.</summary>
    public class DestroyerHit { public double at; public int side = 1; public string kind = "torpedo"; }
    /// <summary>The ship at one moment. fill: of her rooms from the stern, 0 to 1, for the drawing.</summary>
    public class DestroyerState { public double minute, water, list, trim, sink, edge, power, hp, fire, kn; public float[] fill; }
    public class DestroyerLesson { public string key, value, text; public double at, water; public bool broke; }

    public class DestroyerTrial
    {
        public readonly List<DestroyerState> states = new List<DestroyerState>(); public readonly List<string> told = new List<string>();
        /// <summary>Minute of her loss, 0: she lives. how: "sinks", "capsizes" or "burns out".</summary>
        public double lost; public string how = ""; public bool broke;
        public const double Hours = 4;

        // ---- shared with the ship in the game (../destroyerpart/DestroyerBody.cs)
        public static float Tnt(string kind) { return kind == "large" ? 490 : kind == "bomb" ? 110 : 300; }
        /// <summary>Where the machinery lies, metres ahead of her middle.</summary>
        public static void Engines(DestroyerDesign d, DestroyerFigures r, out float aft, out float fore) { List<DeckItem> f = r.plan.Funnels; float mid = (float)(f.Average(x => x.z) - .02 * d.lwl), l = (float)r.plant / 2; aft = mid - l; fore = mid + l; }
        /// <summary>A destroyer has no room for torpedo bulkheads: rooms go right across, with fuel in narrow tanks at her sides. What torn plates let through: light ones more. Pumps a quarter of a carrier's. ESTIMATE</summary>
        public static Flooding Rooms(DestroyerDesign d, DestroyerFigures r, HullForm form)
        {
            float aft, fore, ease = Mathf.Clamp((float)r.ease, .7f, 1.05f), leak = .0011f * (1 - new[] { 0, .15f, .42f, .6f }[d.skill] * ease) / .58f; Engines(d, r, out aft, out fore);
            return new Flooding(form, d.bulk + 1, .9f, false, (form.T + form.top) / 2, leak, leak * 2, aft, fore, d.units > 0 ? 2 : 1) { ship = (float)r.t, pumps = new[] { .03f, .08f, .16f }[d.pump], through = .6f, stopping = new[] { 0, 6000, 3600, 2400 }[d.skill] / ease };
        }
        public static Blaze Fire(DestroyerDesign d, DestroyerFigures r) { return new Blaze { full = (float)r.hp, left = (float)r.hp, pumps = new[] { .5f, 1, 1.5f }[d.pump], fight = .046f * (float)r.eff, feed = .026f + (d.tm > 0 ? .004f : 0) + (d.rl > 0 ? .004f : 0) }; }
        /// <summary>A charge under her middle bends her like a beam. Once the charges there are more than her hull holds (a small ship's with one torpedo), her back breaks: in the game and here every room near it is open and the bulkheads give way. ESTIMATE</summary>
        public static bool Breaks(DestroyerFigures r, double tntThere) { return tntThere > r.holds; }
        public static void Break(Flooding q, HullForm f, float y) { q.ship = f.L * f.B * f.T * .5f * .5f; foreach (int s in new[] { 0, 1 }) q.Hit(s > 0, y, f.top * .5f, f.L * .04f, f.top, 1); foreach (Room o in q.Rooms) if (Mathf.Abs((o.low.y + o.high.y) / 2 - y) < f.L * .22f) o.leak += .05f; }
        public const float Blow = 600;                                       // hit points that a torpedo of 300 kg costs her
        /// <summary>A hole is wider in light plates and smaller in strong ones.</summary>
        public static float Torn(DestroyerDesign d) { return new[] { 1.12f, 1, .9f }[d.hul]; }
        public static float Plates(DestroyerDesign d) { return Mathf.Clamp01((float)d.spl / 25); }
        /// <summary>What a bomb does to her: no deck of hers stops one. Splinter plates keep the fragments in one room.</summary>
        public static BombHit Bombed(DestroyerDesign d, DestroyerFigures r, BombKind kind, float pierces, float tnt, float y)
        {
            float aft, fore; Engines(d, r, out aft, out fore); bool engines = y > aft && y < fore; BombHit h = Bomb.Strike(kind, pierces, tnt, 0, 0, 0, false, engines, engines, false, false); if (kind == BombKind.HighExplosive && engines) { h.where = "machinery"; h.hitPoints *= 1.25f; } h.hitPoints *= 1 - .35f * Plates(d); h.fire *= 1 - .45f * Plates(d); h.burnt = 0; return h;
        }

        public DestroyerTrial(DestroyerDesign d, DestroyerFigures r, IList<DestroyerHit> hits, bool brief = false)
        {
            HullForm f = new HullForm((float)d.lwl, (float)d.bwl, (float)r.T, (float)d.cb, (float)d.hgt, DestroyerBuilder.End(d)); Flooding q = Rooms(d, r, f); Blaze b = Fire(d, r); double L = d.lwl, B = d.bwl, share = 1, there = 0; int units = d.units > 0 ? 2 : 1, screws = d.shafts; float aft, fore; Engines(d, r, out aft, out fore);
            foreach (DestroyerHit h in hits)
            {
                float y = (float)(h.at * L / 2), tnt = Tnt(h.kind); if (h.kind == "bomb") { BombHit s = Bombed(d, r, BombKind.HighExplosive, 0, tnt, y); b.Hit(s); if (s.where == "machinery") { share = Math.Max(0, share - 1.0 / units); told.Add("The bomb bursts in the machinery." + (units > 1 ? " The other unit keeps running." : " All power is gone, for the pumps too.")); } else told.Add("The bomb bursts in the " + (y > fore ? "forward" : "after") + " rooms."); continue; }
                float wide, tall; int inward; Hole.Size(tnt, true, out wide, out tall, out inward); q.Hit(h.side > 0, y, f.T * .5f, wide * Torn(d), tall * Torn(d), inward); b.Hit(Blow * Bomb.Size(tnt, 300)); if (Math.Abs(h.at) < .4 && !broke && Breaks(r, there += tnt)) { broke = true; Break(q, f, y); told.Add("Her back is broken."); } if (h.at < -.75 && screws > 0) screws--;
            }
            float second = 0, end = (float)Hours * 3600; double list = 0, trim = 0, sink = 0, next = 0; float pumps = q.pumps; while (true)
            {
                Vector3 m; double w = q.Weigh(out m), t = r.t + w, T = r.T + sink; if (second >= next) { Note(d, r, q, b, second, w, list, trim, sink, share, screws); next = second < 600 ? second + 10 : second < 3600 ? second + 60 : second + 300; }
                if (b.BurntOut) { Lose(second, "burns out"); break; } if (Math.Abs(list) > 50) { Lose(second, "capsizes"); break; }
                double ends = Math.Abs(Math.Tan(trim * Math.PI / 180)) * L / 2; if (sink > r.free * .97 || sink + ends * .8 > r.free + 3.2 || w > .62 * r.t) { Lose(second, Math.Abs(list) > 25 ? "capsizes" : "sinks"); break; } if (second >= end) break; if (brief && second > 5400 && w < .2 * r.t && b.fire <= 0) break;
                float step = second < 120 ? 2 : second < 900 ? 6 : second < 3600 ? 15 : 30; double a = list * Math.PI / 180, e = trim * Math.PI / 180; var up = new Vector3((float)-Math.Sin(a), (float)(-Math.Sin(e) * Math.Cos(a)), (float)(-Math.Cos(a) * Math.Cos(e))); q.pumps = pumps * (float)share; q.Step(up, (float)(-(T) * Math.Cos(a) * Math.Cos(e)), step); b.Step(step / 60, (float)(q.Power * share)); second += step;
                // where she comes to rest with this water in her
                w = q.Weigh(out m); t = r.t + w; double kg = (r.kg * r.t - m.z) / t, aim = w / (1.025 * L * B * .77); sink += (aim - sink) * .6; T = r.T + sink; double full = t / (1.025 * L * B * T), bm = .052 * B * B / (T * full) * .95, gm = .53 * T + bm - kg, pull = m.x / t, lo = 0, hi = 60; int side = pull < 0 ? -1 : 1; pull = Math.Abs(pull) + .0005;
                // the deck's edge goes under: what rights her stops growing
                double wet = Math.Atan(Math.Max(.05, d.hgt - T) / (B / 2)); for (int i = 0; i < 18; i++) { double g = (lo + hi) / 2 * Math.PI / 180, x = Math.Min(g, wet), arm = gm * Math.Sin(g) + .5 * bm * Math.Pow(Math.Tan(x), 2) * Math.Sin(x) - (g > x ? .5 * bm * .6 * Math.Pow(g - x, 1) : 0) - pull * Math.Cos(g); if (arm < 0) lo = (lo + hi) / 2; else hi = (lo + hi) / 2; }
                list += (side * hi - list) * .5; double lever = Math.Atan(m.y / (1.025 * .040 * L * L * L * B)) * 180 / Math.PI; trim += (lever - trim) * .6;
            }
        }
        void Lose(float second, string how) { lost = Math.Max(.2, second / 60); this.how = broke && how != "burns out" ? "breaks in two and sinks" : how; }
        void Note(DestroyerDesign d, DestroyerFigures r, Flooding q, Blaze b, float second, double w, double list, double trim, double sink, double share, int screws)
        {
            double power = Math.Min(q.Power, share), p = power * screws / d.shafts; var fill = new float[d.bulk + 1]; var all = new float[d.bulk + 1]; foreach (Room o in q.Rooms) { fill[o.bay] += o.water; all[o.bay] += o.volume; } for (int i = 0; i < fill.Length; i++) fill[i] /= Mathf.Max(.01f, all[i]);
            states.Add(new DestroyerState { minute = second / 60, water = w, list = list, trim = trim, sink = sink, power = power, hp = b.left, fire = b.fire, edge = r.free - sink - Math.Tan(Math.Abs(list) * Math.PI / 180) * d.bwl / 2, fill = fill, kn = p > 0 && b.left > 0 ? r.kn * Math.Pow(p, .36) * (1 - Math.Min(.6, w / r.t * .9)) * (1 - Math.Min(.5, Math.Abs(list) / 40)) : 0 });
        }
        public DestroyerState At(double minute)
        {
            int i = states.FindLastIndex(s => s.minute <= minute); if (i < 0) i = 0; DestroyerState a = states[i], z = states[Math.Min(states.Count - 1, i + 1)]; double u = z.minute > a.minute ? Math.Min(1, (minute - a.minute) / (z.minute - a.minute)) : 0; Func<double, double, double> mix = (x, y) => x + (y - x) * u;
            return new DestroyerState { minute = minute, water = mix(a.water, z.water), list = mix(a.list, z.list), trim = mix(a.trim, z.trim), sink = mix(a.sink, z.sink), edge = mix(a.edge, z.edge), power = a.power, hp = mix(a.hp, z.hp), fire = mix(a.fire, z.fire), kn = mix(a.kn, z.kn), fill = a.fill.Select((v, k) => v + (z.fill[k] - v) * (float)u).ToArray() };
        }

        static readonly double[] Places = { -.05, .45, -.5, .2 };
        /// <summary>Torpedoes of 300 kg she lives through, all on one side.</summary>
        public static int Survives(DestroyerDesign d, DestroyerFigures r) { var h = new List<DestroyerHit>(); foreach (double at in Places) { h.Add(new DestroyerHit { at = at }); if (new DestroyerTrial(d, r, h, true).lost > 0) return h.Count - 1; } return Places.Length; }

        /// <summary>Lost: which single change would have saved her (saved), or else kept her up longest. Afloat: which single thing saved her.</summary>
        public static List<DestroyerLesson> Lessons(DestroyerDesign d, IList<DestroyerHit> hits, double lost, out bool saved)
        {
            var o = new List<DestroyerLesson>(); Action<bool, string, object, string> add = (when, key, v, text) => { if (when) o.Add(new DestroyerLesson { key = key, value = Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), text = text }); }; bool bombs = hits.Any(h => h.kind == "bomb"); saved = false;
            Action<DestroyerLesson> go = c => { DestroyerDesign x = d.Copy(y => y.Put(c.key, c.value)); var t = new DestroyerTrial(x, x.Figures(), hits, true); c.at = t.lost; c.water = t.states.Last().water; };
            if (lost > 0)
            {
                add(d.bulk < 20, "bulk", Math.Min(20, d.bulk + 4), Math.Min(20, d.bulk + 4) + " bulkheads"); add(d.pump < 2, "pump", d.pump + 1, d.pump > 0 ? "many pumps" : "normal pumps"); add(d.skill < 3, "skill", d.skill + 1, d.skill > 1 ? "a veteran crew" : "a trained crew"); add(d.units == 0, "units", 1, "machinery in separate units"); add(d.hul < 2, "hul", d.hul + 1, d.hul > 0 ? "strong plates" : "usual plates"); add(true, "hgt", Math.Round(d.hgt * 10 + 8) / 10, "a deck .8 m higher"); add(true, "bwl", Math.Round(d.bwl * 10 + 10) / 10, "1 m more beam"); add(bombs && d.spl < 13, "spl", 13, "splinter plates of 13 mm");
                foreach (DestroyerLesson c in o) go(c); List<DestroyerLesson> yes = o.Where(c => c.at == 0).OrderBy(c => c.water).ToList(); saved = yes.Count > 0; return (saved ? yes : o.Where(c => c.at > lost * 1.15).OrderByDescending(c => c.at).ToList()).Take(3).ToList();
            }
            add(d.bulk > 10, "bulk", 8, "her many bulkheads"); add(d.pump > 0, "pump", 0, "her pumps"); add(d.skill > 1, "skill", 1, "her trained crew"); add(d.units > 0, "units", 0, "her separate machinery units"); add(d.hul > 0, "hul", 0, "her stout plates"); add(bombs && d.spl > 0, "spl", 0, "her splinter plates"); foreach (DestroyerLesson c in o) go(c); return o.Where(c => c.at > 0).ToList();
        }
    }
}
