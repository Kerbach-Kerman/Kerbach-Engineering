// Depth charges for the window: what a boat does after hits at some depth, with the same numbers as at sea (../subpart/SubBody.cs, Diving.cs), only without waves, planes and engines.
// Her captain comes up as soon as water gains. ESTIMATE: everything about leaks, bulkheads and the crew, as there.
using System;
using System.Collections.Generic;
using System.Linq;

namespace KerbachEngineering.Design
{
    /// <summary>x: m ahead of her middle; y: m over the keel; away: m from her pressure hull; tnt: kg.</summary>
    public class SubHit { public double x, y, away, tnt; public string title; }
    /// <summary>A change that would have helped. at: s until she is lost even so, 0: it saves her.</summary>
    public class SubLesson { public string key, value, text; public double at; }
    /// <summary>One moment. water: t in her rooms; fill: of each room, from astern; air: share of her compressed air.</summary>
    public class SubMoment { public double second, depth, water, air, battery, hull; public double[] fill; }

    public class SubTrial
    {
        public readonly List<SubMoment> moments = new List<SubMoment>(); public double lost, up; public string how = ""; public readonly List<string> told = new List<string>(); public double[] rooms;      // rooms: m ahead of the middle, the bounds between them
        public const double End = 1200; const double Step = .5;

        /// <summary>A charge can go off anywhere round her: how far is that from the pressure hull?</summary>
        public static double Away(SubDesign d, double x, double y) { double mid = .25 + d.ph * d.Tall / 2, along = Math.Max(0, Math.Abs(x) - d.pl / 2), up = Math.Max(0, Math.Abs(y - mid) - d.ph * d.Tall / 2); return Math.Max(.3, Math.Sqrt(along * along + up * up)); }

        public SubTrial(SubDesign d, SubFigures r, double depth, IList<SubHit> hits)
        {
            int n = d.bulk + 1; double one = .62 * .78 * Math.PI / 4 * d.ph * d.ph * d.Times * d.pl / n, mid = .25 + d.ph * d.Tall / 2, strength = 1, battery = 1, air = r.air; rooms = Enumerable.Range(0, n + 1).Select(i => d.pl * (i / (double)n - .5)).ToArray();
            double[] hole = new double[n], leak = new double[n], water = new double[n];
            foreach (SubHit h in hits)
            {
                int c = Math.Max(0, Math.Min(n - 1, (int)((h.x / d.pl + .5) * n))); double shock = d.Shock(h.tnt, h.away) / Math.Max(.5, strength); string where = Room(d, r, h.x);
                if (shock >= 1) { double open = Math.Min(12, .25 * shock * shock); hole[c] += open; if (shock > 2) foreach (int k in new[] { c - 1, c + 1 }) if (k >= 0 && k < n && Math.Abs(h.x - (rooms[k] + rooms[k + 1]) / 2) < d.pl / n * 1.1) hole[k] += open * .4; strength *= .7; told.Add(h.title + ", " + h.away.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m off, tears her open at the " + where + "."); }
                else if (shock > .5) { leak[c] += .002 * (shock - .5); strength *= 1 - .3 * (shock - .5); battery *= 1 - .3 * (shock - .5); told.Add(h.title + ", " + h.away.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m off, makes leaks at the " + where + " and breaks battery cells."); }
                else told.Add(h.title + ", " + h.away.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m off, only shakes her.");
            }
            double z = depth, v = 0, main = r.tanks / 1.025, held = main, blown = 0, pump = .017 * r.sub / 870 * (.7 + .15 * d.skill) * 2.5; bool crushed = false, rise = hole.Any(x => x > 0); const double P0 = 101.3;      // held: m3 of water in the main tanks; blown: m3 of air in them, at the surface
            for (int i = 0; i * Step <= End; i++)
            {
                double p = 1 + Math.Max(0, z - mid) * 1.025 * 9.81 / P0, sum = water.Sum(); if (i % 4 == 0) moments.Add(new SubMoment { second = i * Step, depth = z, water = sum * 1.025, air = air / r.air, battery = battery, hull = strength, fill = water.Select(w => w / one).ToArray() });
                if (lost > 0) { if (z > r.collapse * 1.15 || i * Step > lost + 60) break; } else if (up > 0 && i * Step > up + 120) break;
                double collapse = r.collapse * strength, gone = z - mid; if (gone >= collapse && !crushed) { crushed = true; for (int k = 0; k < n; k++) hole[k] += k == n / 2 ? 3 : Math.Abs(k - n / 2) == 1 ? 1 : .1; lost = i * Step + 1e-6; how = "is crushed at " + gone.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m"; }
                double strain = Math.Max(0, Math.Min(1, (gone - r.safe * strength) / Math.Max(1, collapse - r.safe * strength))); int wet = Math.Max(1, water.Count(w => w > 0));
                for (int k = 0; k < n; k++)
                {
                    double open = hole[k] + leak[k] + strain * strain * 1.5e-4, inside = one / Math.Max(.02 * one, one - water[k]); if (open > 0 && p > inside) water[k] = Math.Min(one * .98, water[k] + Math.Min(.6 * open * Math.Sqrt(2 * (p - inside) * P0 / 1.025) * Step, .2 * one)); leak[k] *= Math.Exp(-Step / 900);
                    if (water[k] > 0) water[k] = Math.Max(0, water[k] - pump * Step / p / wet / 1.025 * (hole[k] > .004 ? .1 : 1));
                    if (k + 1 < n) { int a = water[k] > water[k + 1] ? k : k + 1, b = a == k ? k + 1 : k; if (water[a] / one > .6 && water[b] / one < .5 && gone > 60 && hole[a] > .05) hole[b] = Math.Max(hole[b], hole[a] * .3); }
                }
                // her captain blows the tanks when she grows too heavy to hold; air swells as she rises
                if (water.Sum() * 1.025 > .012 * r.sub) rise = true; if (rise && !crushed) { double give = Math.Min(air, Math.Min(Math.Max(0, main * p * 1.02 - blown), main * 4.5 / 60 * Step)); blown += give; air -= give; } blown = Math.Min(blown, main * p); held = main - blown / p;
                double lift = (main - held) * 1.025 - water.Sum() * 1.025, drag = .5 * 1.025 * 1.0 * d.len * d.beam * .8; if (!rise) lift = 0; double top = r.T; if (z <= top && lift >= 0) { z = top; v = 0; if (up == 0 && lost == 0) up = Math.Max(.01, i * Step); continue; }
                v += (-lift * 9.81 - drag * v * Math.Abs(v)) / (r.sub * 1.9) * Step; z = Math.Max(top, z + v * Step); if (z <= top && v < 0) v = 0;
                if (up > 0 && lost == 0 && water.Sum() * 1.025 > r.tanks * .95) { lost = i * Step; how = "sinks for good, full of water"; } if (up > 0 && lost > 0) up = 0;
            }
            if (lost == 0 && up == 0 && rise) { var e = moments.Last(); if (e.depth > r.deck + 1) { lost = End; how = "lies at " + e.depth.ToString("0", System.Globalization.CultureInfo.InvariantCulture) + " m and can't come up"; } } if (lost > 0) up = 0;
        }
        static string Room(SubDesign d, SubFigures r, double x) { foreach (var p in Plan(d, r)) if (x >= p.Value[0] && x < p.Value[1]) return p.Key.ToLowerInvariant(); return x > 0 ? "bow" : "stern"; }

        /// <summary>The rooms from stern to bow with their bounds, m ahead of her middle. What is left over goes to the crew.</summary>
        public static List<KeyValuePair<string, double[]>> Plan(SubDesign d, SubFigures r)
        {
            Func<string, double> m = key => r.takes.Where(t => t.Key == key).Sum(t => t.Value); double all = Math.Max(1, r.rooms), fit = d.pl / Math.Max(all, d.pl), crew = Math.Max(0, d.pl / fit - all) + m("Crew") + m("Batteries"), tubes = m("Torpedoes"), back = d.aft > 0 ? tubes * (d.bow > 0 ? .36 : 1) : 0, x = -d.pl / 2;
            var o = new List<KeyValuePair<string, double[]>>(); Action<string, double> add = (key, wide) => { if (wide * fit < .2) return; o.Add(new KeyValuePair<string, double[]>(key, new[] { x, x + wide * fit })); x += wide * fit; };
            add("Stern tubes", back); add("Motors", m("Motors")); add("Diesels", m("Diesels")); add("Crew, aft", crew * .4); add("Control room", m("Control room")); add("Crew, forward", crew * .6); add("Bow tubes", tubes - back); return o;
        }

        /// <summary>One change at a time, each tried against the same hits at the same depth.</summary>
        public static List<SubLesson> Lessons(SubDesign d, double depth, IList<SubHit> hits, SubTrial was, out bool saved)
        {
            var all = new List<SubLesson>(); bool sunk = was.lost > 0; Action<string, double, string, bool> num = null; Action<string, string, string> say = (key, value, text) =>
            {
                SubDesign o = d.Copy(x => x.Put(key, value)); if (o.Get(key) == d.Get(key)) return; SubFigures q = o.Figures(); if (sunk && o.Faults(q).Count > 0) return; var t = new SubTrial(o, q, depth, hits.Select(h => new SubHit { x = h.x, y = h.y, tnt = h.tnt, title = h.title, away = h.away }).ToList());
                if (sunk) { if (t.lost == 0) all.Add(new SubLesson { key = key, value = value, text = text }); else if (t.lost > was.lost * 1.25) all.Add(new SubLesson { key = key, value = value, text = text, at = t.lost }); } else if (t.lost > 0) all.Add(new SubLesson { key = key, value = value, text = text });
            };
            num = (key, v, text, more) => { double old = double.Parse(d.Get(key), System.Globalization.CultureInfo.InvariantCulture); if (more ? v > old : v < old) say(key, v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture), text); };
            if (sunk) { num("mm", Math.Round(d.mm * 1.15 * 2) / 2, "plates of " + (Math.Round(d.mm * 1.15 * 2) / 2).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " mm", true); if (d.steel != "special") say("steel", d.steel == "mild" ? "tensile" : "special", d.steel == "mild" ? "high-tensile steel" : "special steel"); if (d.join == "rivet") say("join", "weld", "welded plates"); num("bulk", Math.Min(14, d.bulk + 3), Math.Min(14, d.bulk + 3) + " bulkheads", true); num("res", Math.Min(60, Math.Round(d.res * 1.5)), Math.Min(60, Math.Round(d.res * 1.5)) + " % reserve buoyancy", true); num("skill", 3, "a veteran crew", true); }
            else { num("mm", Math.Max(5, Math.Round(d.mm * .8 * 2) / 2), "her thick plates", false); if (d.steel != "mild") say("steel", d.steel == "special" ? "tensile" : "mild", "her strong steel"); num("bulk", Math.Max(1, d.bulk - 3), "her bulkheads", false); num("res", Math.Max(5, Math.Round(d.res * .6)), "her reserve buoyancy", false); if (d.join == "weld") say("join", "rivet", "her welded plates"); }
            saved = all.Any(l => l.at == 0); if (saved && sunk) all.RemoveAll(l => l.at > 0); return all.OrderByDescending(l => l.at).Take(4).ToList();
        }
    }
}
