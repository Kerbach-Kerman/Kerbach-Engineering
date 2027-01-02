// Where everything stands along a destroyer's deck. The drawing, the shapes, the weights and the faults all take their places from here, so they can't disagree. No calls into the game.
// From the bow: forward guns, bridge, then funnels, torpedo tubes and a gun in the middle in turn, the after deckhouse with its guns, depth charges. What has room to spare gets it in equal gaps.
using System;
using System.Collections.Generic;
using System.Linq;

namespace KerbachEngineering.Design
{
    public class DestroyerPlan
    {
        public const double Step = 2.3, Level = 2.4;             // metres a forecastle lies over the main deck; height of one deckhouse
        public readonly List<DeckItem> items = new List<DeckItem>(); readonly DestroyerDesign d; public readonly double L, rise;
        public double room, need, pitch, houses, housesUp, bridgeTop, tubeWide, step; public DeckItem bridge, aft; public double funnelL, funnelW, tubeL;

        IEnumerable<DeckItem> Of(string kind) { return items.Where(i => i.kind == kind); }
        public List<DeckItem> Guns { get { return Of("gun").ToList(); } } public List<DeckItem> Funnels { get { return Of("funnel").ToList(); } } public List<DeckItem> Tubes { get { return Of("tubes").ToList(); } } public List<DeckItem> Houses { get { return Of("house").ToList(); } }

        /// <summary>Height of the open deck over the keel. The line rises towards the bow; a forecastle lies one deck higher.</summary>
        public double Deck(double z)
        {
            double t = Math.Max(0, Math.Min(1.04, (z + .08 * L) / (.58 * L))), s = Math.Max(0, Math.Min(1, (-z - .2 * L) / (.3 * L))); return d.hgt + rise * Math.Pow(t, 2.3) + .25 * s * s + (z > step ? Step : 0);
        }
        /// <summary>Half the width of the deck here, roughly: for what has to fit on it. The real lines are in HullForm.</summary>
        public double Half(double z) { double v = Math.Min(1, Math.Abs(z) / (L / 2)); return d.bwl / 2 * (1 - Math.Pow(v, z > 0 ? 2.7 : 4) * (z > 0 ? 1 : .55)); }

        public DestroyerPlan(DestroyerDesign d)
        {
            this.d = d; L = d.lwl; double q = d.mc / 127; step = d.deck == "flush" ? 1e9 : L / 2 - d.fcl * L; rise = (d.deck == "flush" ? .034 : .021) * L;
            pitch = (d.mk > 1 ? 9.6 : 8.0) * Math.Pow(q, .8) * (d.enc > 0 ? 1 : .95); double glen = (d.mk > 1 ? 5.6 : 4.8) * q, gw = (d.mk > 1 ? 4.6 : 3.2) * q;
            // ahead: the first gun, a second over it, the bridge behind
            double z = L / 2 - .165 * L; int n = 0; Action<double, double, int, bool> gun = (at, up, way, high) => items.Add(new DeckItem { kind = "gun", z = at, foot = Deck(at) + up, l = glen, w = gw, h = 2.6 * q, way = way, n = n++, raised = high });
            for (int i = 0; i < d.gf; i++) { gun(z, i * Level, 0, i > 0); if (i + 1 < d.gf) z -= pitch; }
            double blen = Math.Max(6.5, Math.Min(13, .088 * L)), front = z - (d.gf > 0 ? pitch * .55 : 0); if (d.gf > 1) House(front + .2, z + glen * .62, gw + 2.2, Level, "gun"); bridge = new DeckItem { kind = "bridge", z = front - blen / 2, l = blen, w = Broad, foot = Deck(front - blen / 2) };
            if (d.deck != "flush" && step > bridge.Aft - 1 && d.deck == "fore") step = bridge.Aft - 1.2;                         // a forecastle carries the whole bridge
            bridge.foot = Deck(bridge.z); int floors = Old ? 1 : d.gf > 1 || d.dir > 1 ? 3 : 2; bridge.n = floors; bridge.h = floors * Level; bridgeTop = bridge.foot + bridge.h; items.Add(bridge); Count(bridge.l * bridge.w * bridge.h * (Old ? .6 : .8), bridge.foot + bridge.h / 2);
            // aft: depth charges, the last gun on the main deck, the others on the house ahead of it
            double tail = -L / 2 + (d.rack > 0 || d.mine > 0 ? 9.5 : 6), last = Math.Max(-L / 2 + .185 * L, tail + glen * .6); double za = last; var after = new List<double[]>();
            for (int i = 0; i < d.ga; i++) { after.Add(new[] { za, i > 0 ? Level : 0 }); if (i + 1 < d.ga) za += i == 0 ? pitch : pitch * 1.02; }
            double head = d.ga > 0 ? za + (d.ga > 1 ? glen * .62 + 1.0 : pitch * .5 + 4.5) : tail + 8, foot = d.ga > 0 ? last + pitch * .5 : tail + 2; aft = new DeckItem { z = (head + foot) / 2 };
            // the middle
            double torp = DestroyerDesign.Torpedo(d.ts)[1], area = d.shp * .00027 / d.fun, ratio = d.sty == "us1" || d.sty == "uk1" ? 1.15 : d.sty == "it" ? 1.9 : 1.75; if (d.sty == "ru") area *= 1.35; funnelL = Math.Sqrt(area * ratio * 4 / Math.PI); funnelW = funnelL / ratio; tubeL = torp + .6; double one = d.ts / 1000 * 1.35; tubeWide = d.tp == "side" ? 2 * (d.tn * one + .9) : d.tn * one + .6;
            var order = new List<string>(); int tubes = d.tp == "side" ? d.tm / 2 : d.tm, mids = d.gmp == "side" ? (d.gm + 1) / 2 : d.gm, t0 = 0, m0 = 0;
            if (d.gmp == "side") for (; m0 < mids; m0++) order.Add("gun"); for (int f = 0; f < d.fun; f++) { order.Add("funnel"); if (d.tp == "mid" && t0 < tubes && d.fun > 1 && (f < d.fun - 1)) { order.Add("tubes"); t0++; } }
            if (d.tp != "mid" || d.ts > 600) { for (; t0 < tubes; t0++) order.Add("tubes"); for (; m0 < mids; m0++) order.Add("gun"); }
            else { if (t0 < tubes) { order.Add("tubes"); t0++; } for (; m0 < mids; m0++) order.Add("gun"); for (; t0 < tubes; t0++) order.Add("tubes"); }
            Func<string, double> size = k => k == "funnel" ? funnelL + .9 : k == "tubes" ? tubeL + .4 : pitch * .84; double from = bridge.Aft - .3; room = from - head; need = order.Sum(size); double gap = (room - need) / (order.Count + 1), at_ = from; if (d.ga == 0 && gap > 4) gap = 4;
            int tube = 0; foreach (string k in order)
            {
                double l = size(k); at_ -= gap; double c = at_ - l / 2; at_ -= l;
                if (k == "funnel") items.Add(new DeckItem { kind = "funnel", z = c, l = funnelL, w = funnelW, foot = Deck(c), n = Funnels.Count });
                else if (k == "tubes") foreach (int s in d.tp == "side" ? new[] { 1, -1 } : new[] { 0 }) items.Add(new DeckItem { kind = "tubes", z = c, x = s * (d.bwl / 2 - d.tn * one / 2 - .75), l = tubeL, w = d.tn * one, h = 1.4, foot = Deck(c) + (d.tp == "side" ? 0 : .5), n = tube++ });
                else { foreach (int s in d.gmp == "side" ? new[] { 1, -1 } : new[] { 0 }) { items.Add(new DeckItem { kind = "gun", z = c, x = s * (d.bwl / 2 - gw / 2 - .5), foot = Deck(c) + Level, l = glen, w = gw, h = 2.6 * q, way = s == 0 ? (d.ga > 1 ? 180 : 180) : s > 0 ? 90 : -90, n = n++, raised = true }); } House(c - glen * .62, c + glen * .62, d.gmp == "side" ? d.bwl * .86 : gw + 1.6, Level, "mid"); }
            }
            // a low casing over the boiler rooms carries the funnels
            List<DeckItem> fs = Funnels; foreach (DeckItem f in fs) House(f.z - f.l / 2 - 1.3, f.z + f.l / 2 + 1.3, Math.Min(d.bwl * .6, f.w + 2.6), Level * .9, "casing"); foreach (DeckItem f in fs) f.foot = Deck(f.z) + Level * .9;
            if (head - foot > 2) { House(foot, head, Math.Min(d.bwl * .62, gw + 2.6), Level, "after"); aft = Houses.Last(); }
            n = d.gf + (d.gmp == "side" ? 2 * mids : mids); for (int i = after.Count - 1; i >= 0; i--) gun(after[i][0], after[i][1], i == 2 ? 180 : 180, i > 0);
            // a gun amidships whose barrels would rest against the gun abaft it on the same level looks ahead instead: it turns evenly to both sides from there
            foreach (DeckItem g in Guns) if (g.way == 180) { List<DeckItem> high = High(g); if (Near(g, high, 180) <= Muzzle + .2 && Near(g, high, 0) > Muzzle + .2) g.way = 0; }
            Light();
            housesUp = houses > 0 ? housesUp / houses : d.hgt;
        }
        /// <summary>Light guns go where there is room: heavy ones amidships beside the funnels and on the after deckhouse, small ones beside the bridge and along the deck. They take no length from the rest.</summary>
        void Light()
        {
            List<DeckItem> f = Funnels, t = Tubes; double side = d.bwl / 2 - 1.7; var big = new List<double[]>(); var small = new List<double[]>(); Action<List<double[]>, double, double, double> pair = (to, z, x, up) => { if (x <= 0) return; to.Add(new[] { z, x, up }); to.Add(new[] { z, -x, up }); };
            Func<double, double, bool> free = (z, r) => !items.Any(i => (i.kind == "tubes" || i.kind == "gun") && Math.Abs(i.x) > 1 && Math.Abs(i.z - z) < i.l / 2 + r);
            if (f.Count > 1 && free(f[f.Count - 1].z, 2)) pair(big, f[f.Count - 1].z, side, Level); if (aft.l > 6) big.Add(new[] { aft.Fore - 1.9, 0, Level }); if (free(f[0].z, 2)) pair(big, f[0].z - 1, side, Level); if (d.gf > 1) pair(big, bridge.Fore + 1.2, Math.Min(side, Half(bridge.Fore) - 1.8), 0); big.Add(new[] { f[f.Count - 1].Aft - 2.6, 0, Level * 1.6 });
            pair(small, bridge.z - bridge.l * .15, bridge.w / 2 + .5, Level * (bridge.n - 1)); pair(small, aft.z - 1, side + .4, 0); if (free(bridge.Aft - 1.5, 1)) pair(small, bridge.Aft - 1.5, side + .5, 0); pair(small, aft.z + 3.5, side + .4, 0); pair(small, -L / 2 + 11, 2.6, 0); pair(small, bridge.Fore + 2, Half(bridge.Fore + 2) - 1.2, 0); pair(small, aft.Fore + 1, side + .4, 0); pair(small, bridge.z + 2, Half(bridge.z) - 1, 0);
            big.RemoveAll(b => InWay(b, d.mb >= 16 || d.sty == "uk" && d.mb >= 4 || d.mb > 8 ? 1.9 : 1.55)); small.RemoveAll(b => InWay(b, .9));
            int left = d.mb, each = d.mb > 8 && big.Count * 2 < d.mb ? 4 : d.sty == "uk" && d.mb >= 4 || d.mb >= 16 ? 4 : d.mb == 1 ? 1 : 2, k = 0; if (each == 4 || d.mb < 5) big = big.OrderBy(b => b[1] == 0 ? 0 : 1).ToList(); big = Even(big, (left + each - 1) / each); for (; left > 0 && k < big.Count; k++) { int b = Math.Min(left, k == 0 && left % 2 == 1 ? left % each == 0 ? each : left % each : each); Put("mb", big[k], b, 1.5); left -= b; }
            left = d.lb; each = d.lb > small.Count ? 2 : 1; k = 0; for (; left > 0 && k < small.Count; k++) { int b = Math.Min(left, each); Put("lb", small[k], b, .7); left -= b; }
        }
        /// <summary>The first so many places, without leaving one of a pair empty: a place on the middle line makes up the number or gives way.</summary>
        static List<double[]> Even(List<double[]> from, int count)
        {
            if (count < 1 || count >= from.Count) return from; double[] last = from[count - 1]; if (last[1] == 0 || Math.Abs(from[count][1] + last[1]) > 1e-6 || from[count][0] != last[0]) return from;      // the last one taken isn't the first of a pair
            int spare = from.FindIndex(count, b => b[1] == 0), taken = from.FindLastIndex(count - 1, b => b[1] == 0); var to = from.ToList(); if (spare >= 0) { double[] m = to[spare]; to.RemoveAt(spare); to.Insert(count - 1, m); } else if (taken >= 0) { double[] m = to[taken]; to.RemoveAt(taken); to.Add(m); } return to;
        }

        // ---- the main guns turn
        /// <summary>Length of a main gun's barrel in calibers: what the real guns of a country mostly had.</summary>
        public static double Calibers(DestroyerDesign d) { return American(d) ? 38 : d.sty == "jp" && d.mc < 105 ? 65 : d.mc < 110 ? 45 : 50; }
        public static bool American(DestroyerDesign d) { return d.sty == "us" || d.dp > 0 && d.sty != "jp" && d.sty != "uk"; }
        /// <summary>Height of the barrels over the mount's foot; how far its house or shield, and its muzzles, reach from the middle it turns about, m.</summary>
        public double Lift { get { return 1.55 * d.mc / 127; } }
        public double Swing { get { double q = d.mc / 127; return q * (d.enc > 0 ? d.mk > 1 ? 3.52 : 2.9 : d.mk > 1 ? 2.6 : 2.2); } }
        public double Muzzle { get { double q = d.mc / 127, b = d.mk > 1 ? 2.7 : 2.25; return q * (d.enc == 0 ? 1.0 : American(d) ? b - .35 : d.sty == "jp" ? 2.1 : 1.75) + .8 * Calibers(d) * d.mc / 1000; } }

        /// <summary>Would a light gun here, r metres to its edge, touch a main gun that turns, or the barrels of one at rest? Places lower than the mount's floor or higher than its roof are free.</summary>
        bool InWay(double[] b, double r)
        {
            double foot = Deck(b[0]) + b[2]; return Guns.Any(g =>
            {
                double far = Math.Sqrt((b[0] - g.z) * (b[0] - g.z) + (b[1] - g.x) * (b[1] - g.x)); if (foot + 1.8 < g.foot + .2 || foot > g.foot + g.h + .3) return false; if (far < Swing + r + .1) return true;
                double a = g.way * Math.PI / 180, s = Math.Sin(a), c = Math.Cos(a), on = (b[0] - g.z) * c + (b[1] - g.x) * s, off = Math.Abs((b[1] - g.x) * c - (b[0] - g.z) * s); return foot + 1.8 > g.foot + Lift - .2 && on > 0 && on < Muzzle + r + .2 && off < r + g.w * .25 + .2;
            });
        }

        /// <summary>Where a main gun can point with level barrels, by whole degrees from ahead over starboard. turns: nothing of the ship stands where its barrels would swing; fires: nor in the line of fire, however far away.</summary>
        public class Arc
        {
            public DeckItem gun; public readonly bool[] turns = new bool[360], fires = new bool[360];
            /// <summary>Degrees it can turn from rest to port and to starboard, at most 180 each way.</summary>
            public int Port { get { return From(-1); } } public int Starboard { get { return From(1); } }
            int From(int way) { int n = 0; while (n < 180 && turns[((gun.way + way * (n + 1)) % 360 + 360) % 360]) n++; return n; }
            public bool Fires(double degrees) { return fires[((int)Math.Round(degrees) % 360 + 360) % 360]; }
            public int Free { get { return fires.Count(x => x); } }
        }
        public List<Arc> Arcs() { return Guns.Select(g => { var arc = new Arc { gun = g }; List<DeckItem> high = High(g); for (int i = 0; i < 360; i++) { double near = Near(g, high, i); arc.turns[i] = near > Muzzle + .2; arc.fires[i] = near > 2 * L; } return arc; }).ToList(); }
        /// <summary>A main gun that can't turn well to both sides or can't fire abeam, or null.</summary>
        public DeckItem Boxed { get { Arc a = Arcs().FirstOrDefault(x => x.Port < 60 || x.Starboard < 60 || !(x.gun.x > -1 && x.Fires(90)) && !(x.gun.x < 1 && x.Fires(270))); return a == null ? null : a.gun; } }
        /// <summary>What reaches as high as a gun's barrels. The house that its mount stands on lies below them.</summary>
        List<DeckItem> High(DeckItem g) { double bore = g.foot + Lift - .25 * d.mc / 127; return items.Where(o => o != g && o.foot < g.foot + g.h + 2 && Top(o) > bore).ToList(); }
        /// <summary>Metres to the first of them this way, or 1e9.</summary>
        double Near(DeckItem g, List<DeckItem> high, int degrees)
        {
            double a = degrees * Math.PI / 180, x = Math.Sin(a), z = Math.Cos(a), lane = (d.mk > 1 ? .5 * d.mc / 127 : 0) + .35, near = 1e9; foreach (DeckItem o in high) near = Math.Min(near, Meets(g, x, z, o, lane)); return near;      // lane: half the width that barrels and shells need
        }
        double Top(DeckItem o) { return o.kind == "funnel" ? o.foot + 8 : o.kind == "bridge" ? bridgeTop + 3 : o.foot + o.h; }
        /// <summary>How far along this way something begins that is wider than the lane beside it, or 1e9.</summary>
        static double Meets(DeckItem g, double x, double z, DeckItem o, double lane)
        {
            double from = 0, to = 1e9; return Between(o.x - g.x, x, o.w / 2 + lane, ref from, ref to) && Between(o.z - g.z, z, o.l / 2 + lane, ref from, ref to) && to > from && to > 0 ? from : 1e9;
        }
        static bool Between(double at, double step, double half, ref double from, ref double to)
        {
            if (Math.Abs(step) < 1e-9) return Math.Abs(at) <= half; double a = (at - half) / step, b = (at + half) / step; from = Math.Max(from, Math.Min(a, b)); to = Math.Min(to, Math.Max(a, b)); return true;
        }
        void Put(string kind, double[] at, int barrels, double r) { double z = at[0]; items.Add(new DeckItem { kind = kind, z = z, x = at[1], foot = Deck(z) + at[2], l = 2 * r, w = 2 * r, h = 1.8, n = barrels, way = at[1] > .1 ? 90 : at[1] < -.1 ? -90 : z > 0 ? 0 : 180, raised = at[2] > .1 }); }
        /// <summary>Width of the bridge: the round ones of some countries are narrow towers.</summary>
        double Broad { get { return d.sty == "us" || d.sty == "uk" ? Math.Min(d.bwl * .7, 8.2) : d.sty == "de" || d.sty == "fr" ? Math.Min(d.bwl * .6, 7.2) : Math.Min(d.bwl * .58, 6.6); } }
        bool Old { get { return d.sty == "us1" || d.sty == "uk1"; } }
        void House(double a, double b, double w, double h, string what) { double z = (a + b) / 2; var i = new DeckItem { kind = "house", z = z, l = b - a, w = Math.Min(w, 2 * Half(z) - 1), h = h, foot = Deck(z), t = 0, n = what == "casing" ? 1 : what == "after" ? 2 : what == "mid" ? 3 : 0 }; items.Add(i); Count(i.l * i.w * i.h, i.foot + h / 2); }
        void Count(double volume, double up) { houses += volume; housesUp += volume * up; }
    }
}
