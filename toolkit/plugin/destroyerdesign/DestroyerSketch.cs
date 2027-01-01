// The drawing of a designed destroyer for the window: from the side with the bow to the right, from above, and cut across amidships; and how she lies after hits.
// Every place comes from DestroyerPlan, as in the shapes. Metres here, centimetres in the Sketch, the water at 0 and up is minus there.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public static class DestroyerSketch
    {
        const int Steel = 0x6c766a, House = 0x88937f, Smoke = 0x4a5146, Gold = 0xc98a3c, Pale = 0xc9b84a, Plate = 0xc9d0da, Light = 0xa9b5a0, White = 0xf2f2ea, Water = 0x4aa3c9, Red = 0xff8f5a, Engine = 0xa8533c, Fish = 0x6fa3b0, Yellow = 0xf2c230, Green = 0x7fae6a, Seam = 0x454d43;
        class Pen
        {
            public SketchView view; public float down;
            public Vector2 P(double x, double y) { return new Vector2((float)x * 100, (float)(down - y) * 100); }
            public Piece Shape(string tab, int color, params double[] xy) { var p = new Vector2[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = P(xy[2 * i], xy[2 * i + 1]); return view.Add(tab, color, p); }
            public Piece Box(string tab, int color, double x0, double x1, double y0, double y1) { return Shape(tab, color, x0, y0, x1, y0, x1, y1, x0, y1); }
            public void Line(string tab, int color, double x0, double y0, double x1, double y1, float width = 1) { Vector2 a = P(x0, y0), b = P(x1, y1); view.Line(tab, color, a.x, a.y, b.x, b.y); view.pieces[view.pieces.Count - 1].width = width; }
            public Piece Round(string tab, int color, double x, double y, double r) { Vector2 c = P(x, y); return view.Round(tab, color, c.x, c.y, (float)r * 100); }
            public void Turn(int from, double degrees, double sink)
            {
                float s = Mathf.Sin((float)degrees * Mathf.Deg2Rad), c = Mathf.Cos((float)degrees * Mathf.Deg2Rad); Vector2 o = P(0, 0), by = new Vector2(0, (float)sink * 100);
                for (int i = from; i < view.pieces.Count; i++) foreach (Vector2[] line in view.pieces[i].outlines) for (int k = 0; k < line.Length; k++) { Vector2 v = line[k] - o; line[k] = o + by + new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
            }
        }
        static Piece See(Piece p, float fill, float line = 1) { p.fill.a = (byte)(255 * fill); p.line.a = (byte)(255 * line); return p; }
        static string N(double v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }

        public static Sketch Draw(DestroyerDesign d, DestroyerFigures r, string open, IList<DestroyerHit> hits, DestroyerState a)
        {
            var o = new Sketch { most = .12f }; o.side.title = "Side"; o.front.title = "Cut"; var v = new Pen { view = o.side }; DestroyerPlan p = r.plan; double L = d.lwl / 2, T = r.T, b2 = d.bwl / 2; bool test = hits != null; Func<double, double> deck = z => p.Deck(z) - T; float aft, fore; DestroyerTrial.Engines(d, r, out aft, out fore);

            // ---- from the side
            See(v.Box("sea", 0x1f3a45, -L * 1.1, L * 1.1, 0, -T - 1.5), .8f, 0); int first = v.view.pieces.Count; var hull = new List<double>(); hull.AddRange(new[] { -L * .99, -T * .25, -L * .82, -T, L * .93, -T, L * .985, -T * .5, L, 0, L * 1.04, deck(L) }); var line = new List<double>(); for (int i = 0; i <= 40; i++) { double z = L * (1 - i / 20.0); if (z < p.step && z + L / 20 >= p.step) { line.AddRange(new[] { p.step, deck(p.step + .01), p.step, deck(p.step - .01) }); } line.AddRange(new[] { z, deck(z) }); } hull.AddRange(line); v.Shape("hull", Steel, hull.ToArray());
            v.Box("mach", a != null && a.power <= 0 ? 0x3a2a26 : Engine, aft, fore, -T + .7, Math.Min(r.free - .6, .9)); if (d.units > 0) v.Line("mach", Seam, (aft + fore) / 2, -T + .7, (aft + fore) / 2, .9, 2);
            if (d.spl > 0) v.Line("prot", Plate, aft - 3, r.free - .3, fore + 3, r.free - .3, 1 + (float)d.spl / 8);
            if (a != null) for (int i = 0; i < a.fill.Length; i++) if (a.fill[i] > .01) { double x0 = -L + d.lwl * i / a.fill.Length, x1 = -L + d.lwl * (i + 1) / a.fill.Length; See(v.Box("hit", Water, Math.Max(x0, -L * .9), Math.Min(x1, L * .95), -T, -T + (T + r.free) * Math.Min(1, a.fill[i])), .8f, 0); }
            if (open == "prot" || open == "hull" || test) for (int i = 1; i <= d.bulk; i++) { double x = -L + d.lwl * i / (d.bulk + 1); v.Line("prot", open == "prot" ? Yellow : Seam, x, deck(x) - .2, x, Math.Abs(x) > L * .84 ? -T * .5 : -T); }
            double screw = d.Screw(T); v.Line("mach", 0xd9b45a, -L * .83, -T * .55 - screw / 2, -L * .83, -T * .55 + screw / 2, 2.6f); v.Box("hull", 0x565f54, -L * .97, -L * .9, -T * .85, -T * .2); if (d.son > 0) v.Round("sub", Green, L * .64, -T, .9);
            foreach (DeckItem i in p.Houses) v.Box(i.n == 1 ? "mach" : i.n == 3 ? "guns" : "hull", i.n == 1 ? 0x77816f : House, i.Aft, i.Fore, i.foot - T - .2, i.foot + i.h - T);
            DeckItem b = p.bridge; double by = b.foot - T; for (int i = 0; i < b.n; i++) { double k = 1 - .1 * i, c = b.z + b.l * .03 * i; v.Box("bridge", i == b.n - 1 ? 0x6f7a69 : House, c - b.l * k / 2, c + b.l * k / 2, by + i * 2.4, by + (i + 1) * 2.4); } double ty = by + b.h; if (d.dir > 0) v.Box("bridge", Light, b.z - 1.5, b.z + 1.5, ty + .6, ty + (d.dir > 1 ? 3 : 2.3)); else v.Line("bridge", Light, b.z - 1, ty + 1, b.z + 1, ty + 1, 2);
            double mx = b.Aft + .3, my = ty + (d.sty == "us" ? 11 : 9); v.Line("bridge", Light, mx, by, mx - .6, my, 1.6f); v.Line("bridge", Light, mx - 1.6, my - 3, mx + .9, my - 3); if (d.radar > 1) v.Box("bridge", Yellow, mx - 2, mx + .8, my, my + 1.5); if (d.radar > 0) v.Box("bridge", Yellow, mx - .1, mx + 1.1, my - 4.6, my - 3.7);
            double rake = d.sty == "jp" ? .24 : d.sty == "us" || d.sty == "us1" || d.sty == "uk1" ? .03 : .12; foreach (DeckItem i in p.Funnels) { double y0 = i.foot - T, y1 = p.bridgeTop - T + .8, x = (y1 - y0) * rake; v.Shape("mach", Smoke, i.Aft, y0, i.Fore, y0, i.Fore - x - .2, y1, i.Aft - x + .2, y1); }
            foreach (DeckItem i in p.Guns) { double y = i.foot - T, l = Math.Abs(i.way) == 90 ? i.w : i.l; int way = i.way == 0 ? 1 : i.way == 180 ? -1 : 0; if (i.x < 0) continue; double q = d.mc / 127; v.Box("guns", Gold, i.z - l / 2, i.z + l / 2, y + .3, y + i.h); if (way != 0) v.Line("guns", Gold, i.z + way * l / 2, y + 1.6 * q, i.z + way * (l / 2 + 4 * q), y + 1.9 * q, d.mk > 1 ? 2.4f : 1.6f); }
            foreach (DeckItem i in p.Tubes) if (i.x >= 0) { double y = i.foot - T + .5; v.Box("torp", Fish, i.Aft, i.Fore, y, y + .8); v.Box("torp", House, i.z - .8, i.z + .8, i.foot - T, y); }
            foreach (DeckItem i in p.items.Where(i => i.kind == "mb" || i.kind == "lb")) if (i.x >= 0) { double y = i.foot - T, s = i.kind == "mb" ? 1 : .6; v.Box("guns", Pale, i.z - s, i.z + s, y, y + 1.1 * s); v.Line("guns", Pale, i.z, y + s, i.z + (i.z > 0 ? 2 : -2) * s, y + 1.8 * s, 1.2f); }
            double stern = deck(-L) ; for (int i = 0; i < Math.Min(d.rack > 0 ? 7 : 0, d.dc); i++) v.Round("sub", Green, -L + 1 + i * .75, stern + .6, .38); int pairs = (d.thr + 1) / 2; for (int i = 0; i < pairs; i++) { double x = p.aft.Aft + 1.5 + i * Math.Min(5, (p.aft.l + 4) / pairs); v.Line("sub", Green, x, deck(x), x, deck(x) + 1.3, 2.4f); } if (d.hh > 0) v.Box("sub", Green, b.Fore + .4, b.Fore + 2, deck(b.Fore + 1), deck(b.Fore + 1) + 1.2); if (d.mine > 0) for (int i = 0; i < Math.Min(12, d.mine / 2); i++) v.Round("sub", 0x556b4a, -L + 6.5 + i * 1.25, stern + .55, .45);
            if (a != null) { foreach (DestroyerHit h in hits) if (h.kind != "bomb") { double w = 11 * Math.Sqrt(DestroyerTrial.Tnt(h.kind) / 300); See(v.Round("hit", Red, h.at * L, -T * .5, 1.3), .9f); v.Line("hit", Red, h.at * L - w / 2, -T * .5, h.at * L + w / 2, -T * .5, 1.5f); } else See(v.Round("hit", Red, h.at * L, deck(h.at * L) + .5, 1.6), .9f); v.Turn(first, Math.Max(-60, Math.Min(60, a.trim * 1)), Math.Min(a.sink, 22)); }

            // ---- from above, starboard below
            double high = my + 2; var t = new Pen { view = o.side, down = (float)(T + 3.5 + b2) }; var rim = new List<double>(); for (int s = 1; s >= -1; s -= 2) for (int i = 0; i <= 30; i++) { double z = L * (s > 0 ? 1 - i / 15.0 : -1 + i / 15.0), w = p.Half(z); if (z > L * .97) w = Math.Min(w, .6); rim.AddRange(new[] { z, -s * w }); } t.Shape("hull", 0x7d877a, rim.ToArray()); if (p.step < L) t.Line("hull", Seam, p.step, -p.Half(p.step), p.step, p.Half(p.step), 1.4f);
            foreach (DeckItem i in p.Houses) t.Box(i.n == 1 ? "mach" : i.n == 3 ? "guns" : "hull", House, i.Aft, i.Fore, -i.w / 2, i.w / 2); t.Box("bridge", Light, b.Aft, b.Fore, -b.w / 2, b.w / 2); if (d.dir > 0) t.Round("bridge", White, b.z, 0, 1.3); foreach (DeckItem i in p.Funnels) { Piece q = t.Round("mach", Smoke, i.z, 0, i.w / 2); q.outlines[0] = q.outlines[0].Select(c => new Vector2((c.x - (float)i.z * 100) * (float)(i.l / i.w) + (float)i.z * 100, c.y)).ToArray(); }
            foreach (DeckItem i in p.Guns) { bool across = Math.Abs(i.way) == 90; double l = across ? i.w : i.l, w = across ? i.l : i.w, q = d.mc / 127; t.Box("guns", Gold, i.z - l / 2, i.z + l / 2, -i.x - w / 2, -i.x + w / 2); foreach (double e in d.mk > 1 ? new[] { -.5 * q, .5 * q } : new double[] { 0 }) if (!across) { int way = i.way == 0 ? 1 : -1; t.Line("guns", Gold, i.z + way * l / 2, -i.x + e, i.z + way * (l / 2 + 4 * q), -i.x + e, 1.5f); } else t.Line("guns", Gold, i.z, -i.x - Math.Sign(i.x) * w / 2, i.z, -i.x - Math.Sign(i.x) * (w / 2 + 3 * q), 1.5f); }
            foreach (DeckItem i in p.Tubes) { double one = i.w / d.tn; for (int k = 0; k < d.tn; k++) { double y = -i.x + (k - (d.tn - 1) / 2.0) * one; t.Box("torp", Fish, i.Aft, i.Fore, y - one * .4, y + one * .4); } } foreach (DeckItem i in p.items.Where(i => i.kind == "mb" || i.kind == "lb")) t.Round("guns", Pale, i.z, -i.x, i.kind == "mb" ? 1.3 : .6);
            for (int i = 0; i < d.rack; i++) { double y = d.rack == 1 ? 0 : d.rack == 2 ? (i * 2 - 1) * 1.7 : (i - 1) * 1.7; t.Box("sub", Green, -L + .4, -L + 5.8, y - .45, y + .45); } for (int i = 0; i < d.thr; i++) { double x = p.aft.Aft + 1.5 + i / 2 * Math.Min(5, (p.aft.l + 4) / Math.Max(1, pairs)); t.Round("sub", Green, x, (i % 2 * 2 - 1) * -(p.Half(x) - 1), .55); } for (int i = 0; i < d.hh; i++) t.Box("sub", Green, b.Fore + .6, b.Fore + 2.2, (i == 0 ? 2.4 : -2.4) - .9, (i == 0 ? 2.4 : -2.4) + .9);
            if (a != null) foreach (DestroyerHit h in hits) t.Round("hit", Red, h.at * L, h.kind == "bomb" ? 0 : -h.side * (p.Half(h.at * L) + .6), 1.2);

            // ---- across, seen from astern: starboard on the right
            var c_ = new Pen { view = o.front }; double most = b2 + 2.5, free = r.free, top = Math.Max(free + 9.5, by + b.h + 1); See(c_.Box("sea", 0x1f3a45, -most, most, 0, -T - 1.5), .8f, 0); first = c_.view.pieces.Count; double vee = 1 - Math.Max(0, Math.Min(.5, (.60 - d.cb) * 3));
            c_.Shape("hull", Steel, -b2 * .55 * vee, -T, b2 * .55 * vee, -T, b2 * .93, -T * .5, b2, 0, b2, free, -b2, free, -b2, 0, -b2 * .93, -T * .5); c_.Box("mach", Engine, -b2 * .5, b2 * .5, -T + .8, Math.Min(free - .7, .8)); if (d.spl > 0) { c_.Line("prot", Plate, -b2 + .2, free - .2, b2 - .2, free - .2, 1 + (float)d.spl / 8); foreach (int s in new[] { -1, 1 }) c_.Line("prot", Plate, s * (b2 - .15), free - .2, s * (b2 - .15), free - 2.6, 1 + (float)d.spl / 8); }
            if (d.deck != "flush") c_.Box("hull", 0x778173, -b2 * .97, b2 * .97, free, free + DestroyerPlan.Step); double bf = free + (d.deck == "flush" ? .6 : DestroyerPlan.Step); c_.Box("bridge", House, -b.w / 2, b.w / 2, bf, bf + b.h - 2.4); c_.Box("bridge", 0x6f7a69, -b.w * .42, b.w * .42, bf + b.h - 2.4, bf + b.h); if (d.dir > 0) { c_.Box("bridge", Light, -1.4, 1.4, bf + b.h + .5, bf + b.h + 2.2); c_.Line("bridge", Light, -2.2, bf + b.h + 1.5, 2.2, bf + b.h + 1.5, 2); }
            if (a != null) { double all = a.water / 1.025 / Math.Max(1, .7 * d.lwl * d.bwl * .75) ; See(c_.Shape("hit", Water, -b2 * .55 * vee, -T, b2 * .55 * vee, -T, b2 * .9, -T + Math.Min(T + free, all * 1.3), -b2 * .9, -T + Math.Min(T + free, all * 1.3)), .7f, 0); c_.Turn(first, Math.Max(-170, Math.Min(170, a.list)), Math.Min(a.sink, 14)); o.front.title = "List"; }

            double foot = T + 2; if (test)
            {
                const int M = 48; for (int i = 0; i < M; i++) { double x0 = -L + d.lwl * i / M, x1 = x0 + d.lwl / M, at = (i + .5) / M * 2 - 1; Func<int, string> go = s => "dmg:hit:" + N(at) + ";" + s; See(v.Box(go(1), 0, x0, x1, high, -foot), 0, 0); See(t.Box(go(-1), 0, x0, x1, 0, b2 + 2), 0, 0); See(t.Box(go(1), 0, x0, x1, 0, -b2 - 2), 0, 0); }
                See(c_.Box("dmg:hit:0;-1", 0, -most, 0, top, -foot), 0, 0); See(c_.Box("dmg:hit:0;1", 0, 0, most, top, -foot), 0, 0);
            }
            o.side.frame = Rect.MinMaxRect((float)-L * 107, (float)-high * 100, (float)L * 107, (t.down + (float)b2 + 1) * 100); o.front.frame = Rect.MinMaxRect((float)-most * 100, (float)-(bf + b.h + 3) * 100, (float)most * 100, (float)foot * 100);
            Action<string, string, double, double> name = (tab, text, x, y) => { Vector2 q = v.P(x, y); o.labels.Add(new SketchLabel(tab, text, q.x, q.y)); }; name("hull", "Hull", L * .55, .6); if (p.step < L) name("hull", "Forecastle", (p.step + L) / 2, deck(L * .6)); name("mach", "Engines and boilers", (aft + fore) / 2, -T * .5); name("mach", "Propellers", -L * .83, -T * .6); name("bridge", "Bridge", b.z, by + 3); if (d.radar > 0) name("bridge", "Radar", mx, my); if (p.Guns.Count > 0) name("guns", "Main guns", p.Guns[0].z, p.Guns[0].foot - T + 1.5); if (d.tm > 0) name("torp", "Torpedo tubes", p.Tubes[0].z, p.Tubes[0].foot - T + .8); if (d.rack > 0) name("sub", "Depth charges", -L + 4, stern + .8); if (d.son > 1) name("sub", "Asdic", L * .64, -T); name("prot", "Bulkheads", -L + d.lwl * (d.bulk / 4) / (d.bulk + 1), 0);
            return o;
        }
    }
}
