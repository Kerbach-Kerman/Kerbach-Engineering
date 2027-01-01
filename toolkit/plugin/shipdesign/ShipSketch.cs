// The drawing of a designed ship for the window: from the side with the bow to the right, from above, and cut across amidships. Given: what has hit her, and her state then.
// Follows mockup/ship-window.js. Metres here, centimetres in the Sketch, the water at 0 and up is minus there.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public static class ShipSketch
    {
        const int Steel = 0x6c766a, Dark = 0x0d0f0c, Yellow = 0xf2c230, Gold = 0xc98a3c, Plate = 0xc9d0da, Light = 0xa9b5a0, White = 0xf2f2ea, Water = 0x4aa3c9, Red = 0xff8f5a;

        // one view in metres, x ahead or to starboard, y up; turn and shift are for a ship that lists, trims and sinks
        class Pen
        {
            public SketchView view; public float down;                              // down: metres by which this view stands lower in the picture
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

        public static Sketch Draw(ShipDesign d, ShipFigures r, string open, IList<ShipHit> hits, ShipState a)
        {
            var o = new Sketch { most = .05f }; o.side.title = "Side"; o.front.title = "Cut"; var v = new Pen { view = o.side }; bool test = hits != null;
            double L = d.lwl / 2, T = r.T, fd = r.free, dc = -r.cut / 2, main = Math.Max(1.5, r.floor + .8), D = d.bow == "closed" ? fd - 1 : Math.Max(main, fd - d.lev * (d.hh + .9)), oa = Math.Max(d.lwl * 1.05, d.fl), F = r.fl / 2, w = d.fw / 2, b2 = d.bwl / 2;
            var M = new ShipDesign.Mount(d.bc > 0 ? d.bc : 203, d.bt); double q0 = M.ring / 6, pitch = 6 + 3 * M.ring; bool island = d.side != "none";

            // ---- from the side
            See(v.Box("sea", 0x1f3a45, -oa * .52, oa * .52, 0, -T - 2), .8f, 0); int first = v.view.pieces.Count;
            v.Shape("hull", Steel, -L * 1.02, main, -L, 0, -L * .93, -T * .55, -L * .82, -T, L * .93, -T, L, -T * .35, L * 1.05, D, L * .8, D, L * .78, main);
            if (open == "comp" || open == "hull" || test) for (int i = 1; i <= d.bulk; i++) { double x = -L + d.lwl * i / (d.bulk + 1); v.Line("hull", open == "hull" ? 0x454d43 : Yellow, x, Math.Min(main, 2), x, Math.Abs(x) > L * .85 ? -T * .5 : -T); }
            double h0 = -.5 * d.hl - d.lwl * .03, h1 = h0 + r.hl;
            if (d.belt > 0) v.Box("arm", 0x8b94a0, -.3 * d.lwl, .3 * d.lwl, -2.2, 2.3);
            v.Box("mach", a != null && a.power <= 0 ? 0x3a2a26 : 0xa8533c, -.1 * d.lwl - r.plant / 2, -.1 * d.lwl + r.plant / 2, -T + 1.4, -2.6);
            for (int i = 0; i < Math.Min(2, d.shafts); i++) { double x = -L * .86 - i * 3; v.Line("mach", 0xd9b45a, x, -T * .9, x, -T * .48, 2.4f); } v.Box("hull", 0x565f54, -L * .985, -L * .945, -T * .95, -T * .3);
            v.Box("hangar", d.sides == "open" ? 0x39413a : 0x566055, h0, h1, r.floor + .3, fd - 1); if (d.lev > 1) v.Line("hangar", Light, h0, r.floor + d.hh + 1.2, h1, r.floor + d.hh + 1.2);
            if (d.hdk > 0) v.Line("arm", Plate, -.3 * d.lwl, r.floor + .3, .3 * d.lwl, r.floor + .3, (float)Math.Max(1, d.hdk / 30));
            double il = Math.Min(d.il, r.fl * .3), ix = Math.Min(d.lwl * .06, F + dc - il / 2 - 4), bq = 5.5 * q0;
            // turrets: along the ship, height of their foot
            Action<double, double, double> turret = (x, y, way) => { v.Box("guns", Gold, x - bq, x + bq, y, y + 4.2 * q0); v.Line("guns", Gold, x + way * bq, y + 2.6 * q0, x + way * (bq + 9 * q0), y + 2.6 * q0, 2); };
            var isles = Enumerable.Range(0, d.bi).Select(i => { int way = i % 2 > 0 ? -1 : 1, n = i >> 1; return new[] { ix + way * (il / 2 + 8 * q0 + n * 14 * q0), n > 0 ? 0 : 3.5 * q0, way }; }).ToList(); var bows = Enumerable.Range(0, d.bo).Select(i => new[] { F + dc + pitch * (i + .5), (d.bo - 1 - i) * 2.6 * q0 }).ToList();
            double fore = Math.Max(2, Math.Min(r.floor + 2.5, fd - 3));
            if (!island) { double nose = Math.Min(L * .86, F + dc - 3); if (d.bow == "open") v.Box("isl", 0x88937f, nose - 6, nose, fd - 4.1, fd - 1); v.Box("isl", 0x88937f, ix - 5.7, ix + 5.7, fd - 4, fd); }
            if (island)
            {
                // the style's outline: tower and funnels as shares of the island's length, heights in metres (ShipBuilder.cs, Island)
                const int Wall = 0x88937f, Smoke = 0x4a5146; double back = ix - il / 2, l = il, z = ix; if (d.fun == "apart") { v.Box("isl", Smoke, back, back + il * .58, fd, fd + 16.5); l = Math.Max(6, il * .3); z = ix + il / 2 - l / 2; }
                bool stack = d.fun == "island"; Action<double, double, double, double, double, double> body_ = (at, low, high, y0, y1, rake) => v.Shape("isl", y0 > 2.5 && low < 0 ? Smoke : Wall, z + at * l - Math.Abs(low) * l / 2, fd + y0, z + at * l + Math.Abs(low) * l / 2, fd + y0, z + at * l + high * l / 2 + rake, fd + y1, z + at * l - high * l / 2 + rake, fd + y1);      // low below 0: a funnel
                switch (d.sty)
                {
                    case "uk": body_(0, 1, .88, 0, 5.6, 0); body_(.27, .3, .28, 5.6, 11.6, 0); if (stack) body_(-.09, -.15, .17, 5.6, 17, 0); break;
                    case "jp": body_(0, 1, 1, 0, 2.7, 0); body_(.27, .5, .36, 2.7, 15, 0); if (stack) body_(-.2, -.34, .34, 2.7, 14.4, 0); break;
                    case "de": body_(0, 1, .94, 0, 5.6, 0); body_(.28, .24, .2, 5.6, 14, 0); if (stack) { body_(-.08, -.26, .26, 5.6, 12.8, -.6); body_(-.1, -.26, .18, 12.8, 15.2, -2); } break;
                    case "fr": body_(0, 1, 1, 0, 3.6, 0); body_(.28, .26, .12, 3.6, 15, 0); if (stack) body_(-.12, -.44, .28, 3.6, 14.4, 0); break;
                    case "ru": body_(0, 1, 1, 0, 2.8, 0); body_(.27, .28, .1, 2.8, 19, 0); if (stack) { body_(.03, -.15, .15, 2.8, 14.4, -2.3); body_(-.23, -.15, .15, 2.8, 14.4, -2.3); } break;
                    case "it": body_(0, 1, 1, 0, 2.8, 0); body_(.3, .22, .22, 2.8, 17, 0); if (stack) body_(-.17, -.25, .25, 2.8, 14.8, 0); break;
                    default: body_(0, 1, .97, 0, 6, 0); body_(.12, .4, .26, 6, 15, 0); if (stack) body_(-.27, -.28, .28, 6, 14.4, 0); break;
                }
                v.Line("isl", Light, ix + il * .1, fd + 12, ix + il * .1, fd + 24); if (d.radar > 0) v.Line("isl", White, ix + il * .1 - 4, fd + 22, ix + il * .1 + 4, fd + 22, 2.6f); if (d.radar > 1) v.Line("isl", White, ix + il * .1 + 2, fd + 17, ix + il * .1 + 2, fd + 21, 2);
            }
            if (d.bo > 0) v.Box("hull", Steel, F + dc - 4, L * 1.03, Math.Min(main, fore - 1), fore);
            if (d.bc > 0) foreach (double[] x in bows.Select(q => new[] { q[0], fore + q[1] }).Concat(isles.Select(q => new[] { q[0], fd + q[1] }))) { v.Box("guns", 0x7a5a34, x[0] - M.ring / 2, x[0] + M.ring / 2, -T * .45, x[1]); v.Box("guns", Gold, x[0] - M.mag / 2, x[0] + M.mag / 2, -T + 1, -T * .45); }
            foreach (double[] q in bows) turret(q[0], fore + q[1], 1); foreach (double[] q in isles) turret(q[0], fd + q[1], q[2]); for (int i = 0; i < (d.bs + 1) / 2; i++) turret(-L * .35 - i * 11 * q0, Math.Max(1, r.floor - 1), 1);
            double spread = d.bi > 0 ? 26 * q0 : 0; if (d.h2p == "isl") for (int i = 0; i < d.h2; i++) { double x = ix + (i % 2 > 0 ? -1 : 1) * (il / 2 + 5 + (i >> 1) * 9 + spread); v.Box("guns", 0xc9b84a, x - 3, x + 3, fd, fd + 3); }
            if (d.fun == "side") { v.Box("isl", 0x2a2d28, -d.lwl * .08, -d.lwl * .03, fd - 5, fd - 2); v.Box("isl", 0x2a2d28, -d.lwl * .15, -d.lwl * .1, fd - 5, fd - 2); }
            v.Box("deck", d.fd > 14 ? 0x8b94a0 : 0xa88a5c, dc - F, dc + F, fd - 1, fd + Math.Max(.4, d.fd / 90));
            if (a != null)
            {
                foreach (ShipHit h in hits)
                {
                    double x = h.at * L; if (h.bomb) { string where = d.Bursts(r, h); double y = where == "deck" ? fd : where == "hangar" ? r.floor + 2 : where == "hull" ? -1 : -T * .6; v.Line("hit", Red, x, fd + 14, x, y, 1.6f); v.Round("hit", Red, x, y, oa * .012); continue; }
                    double x0, x1, z0, z1; d.Opened(r, h.at, out x0, out x1, out z0, out z1); See(v.Box("hit", Water, x0, x1, -T, -T + T * a.fill), .7f, 0); Piece p = v.Round("hit", Red, x, -T * .55, oa * .008); if (h.side < 0) See(p, 0); p.line = SketchView.Rgb(Red);
                }
                if (a.fire > .02) { int n = (int)Math.Ceiling(Math.Min(1.5, a.fire) * 12); for (int i = 0; i < n; i++) { double x = h0 + (i + .5) * (h1 - h0) / n, z = 6 + 7 * Math.Min(1, a.fire) * (i % 3 + 1) / 3; See(v.Shape("hit", i % 2 > 0 ? 0xff8f3a : Yellow, x - 3.5, r.floor + 1, x - 1, r.floor + z * .6, x, r.floor + 1 + z, x + 2, r.floor + z * .5, x + 3.5, r.floor + 1), .9f, 0); } }
                v.Turn(first, Math.Max(-9, Math.Min(9, a.trim)), Math.Min(a.sink, 30));
            }

            // ---- from above, starboard below
            double body = Math.Min(d.bwl * 1.05, d.fw), wide = Math.Max(w + (d.le > 0 ? 13 : 3) + (d.ang > 0 ? 4 : 0), b2); var t = new Pen { view = o.side, down = (float)(T + 5 + wide) }; Func<double, double> X = x => x + dc;      // y up is port here
            t.Shape("hull", 0x565f54, -L, b2 * .55, -L * .75, b2, L * .35, b2, L * .8, b2 * .42, L * 1.05, 0, L * .8, -b2 * .42, L * .35, -b2, -L * .75, -b2, -L, -b2 * .55);
            foreach (double[] q in bows) { t.Round("guns", Gold, q[0], 0, 5 * q0); t.Line("guns", Gold, q[0], 0, q[0] + 14 * q0, 0, 2); } for (int i = 0; i < d.bs; i++) { int way = i % 2 > 0 ? -1 : 1; double x = -L * .35 - (i >> 1) * 11 * q0, y = way * (b2 + .5); t.Round("guns", Gold, x, y, 2); t.Line("guns", Gold, x, y, x + 5, y + way * 4, 1.6f); }
            int edged = d.h1 + (d.h2p == "isl" ? 0 : d.h2), all = edged + r.bat; double hi = d.ang > 0 ? body * .5 + 4 : w;
            for (int i = 0; i < all; i++) { bool heavy = i < edged; int way = i % 2 > 0 ? -1 : 1, u = (all + 1) / 2; double x = F * (.9 - 1.8 * (i / 2 + .5) / u), y = way * ((way > 0 && d.ang > 0 && Math.Abs(x) < F * .55 ? w + 4 : hi) + 1.2); t.Round("guns", heavy ? Gold : 0xc9b84a, X(x), y, heavy ? 2.1 : 1.5); if (heavy) t.Line("guns", Gold, X(x), y, X(x) + 4, y, i >= d.h1 ? 2 : 1); }
            double port = d.ang > 0 ? w + 4 : w, star = d.ang > 0 ? w - 4 : w; int deck = d.fd > 14 ? 0x76808a : 0x8d7650;
            if (d.ang > 0) t.Shape("deck", deck, X(-F), body * .42, X(-F * .72), body * .6, X(-F * .45), port, X(F * .42), port, X(F * .58), body * .55, X(F), body * .34, X(F), -body * .34, X(F * .7), -body * .5, X(F * .45), -star, X(-F * .5), -star, X(-F * .72), -body * .5, X(-F), -body * .42);
            else t.Shape("deck", deck, X(-F), w * .78, X(-F * .88), w, X(F * .82), w, X(F), w * .66, X(F), -w * .66, X(F * .82), -w, X(-F * .88), -w, X(-F), -w * .78);
            double an = d.ang * Math.PI / 180, xa = -F * .95; int gear = open == "air" ? Yellow : 0x1c1f1b;
            if (d.ang > 0)
            {
                Action<string, int, double, double, double, double, float> strip = (tab, color, x0, y0, x1, y1, thick) => t.Line(tab, color, X(xa + x0 * Math.Cos(an) - y0 * Math.Sin(an)), -body * .16 + x0 * Math.Sin(an) + y0 * Math.Cos(an), X(xa + x1 * Math.Cos(an) - y1 * Math.Sin(an)), -body * .16 + x1 * Math.Sin(an) + y1 * Math.Cos(an), thick);
                foreach (double y in new[] { -11.0, 0, 11 }) strip("deck", White, 0, y, F * 1.42, y, 1); for (int i = 0; i < d.wires; i++) { double x = F * .25 + i * F * .42 / Math.Max(1, d.wires); strip("air", gear, x, -13, x, 13, 1); }
            }
            else
            {
                for (double x = -F * .97; x < F * .97; x += F * .07) t.Line("deck", White, X(x), 0, X(Math.Min(F * .97, x + F * .045)), 0);
                for (int i = 0; i < d.wires; i++) { double x = X(-F * .86 + i * F * .78 / Math.Max(1, d.wires)); t.Line("air", gear, x, -w * .85, x, w * .85); } for (int i = 0; i < d.barr * 3; i++) { double x = X(F * (-.04 + i * .05)); t.Line("air", 0xa8533c, x, -w * .85, x, w * .85, 1.6f); }
            }
            double half = d.lsz / 2; Action<double, double, int> lift = (x, y, color) => t.Box("hangar", color, X(x) - half, X(x) + half, y - half * .9, y + half * .9);
            foreach (double x in new[] { new double[0], new double[] { 0 }, new[] { .46, -.5 }, new[] { .5, .02, -.52 }, new[] { .5, .02, -.52 } }[d.lc]) lift(x * F, 0, 0x3b4239);
            double[][] edge = d.ang > 0 ? new[] { new[] { .33, -1 }, new[] { -.1, -1 }, new[] { -.42, -1 }, new[] { .44, 1 } } : new[] { new[] { .05, 1 }, new[] { -.35, -1 }, new[] { .35, -1 }, new[] { -.55, 1 } }; for (int i = 0; i < d.le; i++) { double s = edge[i][1] * (d.ang == 0 && d.side == "port" ? -1 : 1); lift(edge[i][0] * F, s * ((s < 0 ? star : port) + half * .7), 0x4b554a); }
            for (int i = 0; i < d.nc; i++) { double y = i < 2 ? (d.nc < 2 ? .3 : i > 0 ? -.34 : .34) * Math.Min(w, body / 2) : body / 2 + (i - 2) * 9 + 2, x = i < 2 ? F * .96 : F * .4, len = d.cat == "steam" ? 76 : 30; t.Line("air", open == "air" ? Yellow : 0xe8ece0, X(x), y, X(x - len), y - (i > 1 ? len * Math.Sin(an) * .9 : 0), 1.8f); }
            if (!island) { t.Box("isl", Light, ix - 5.7, ix + 5.7, -star - 3.5, -star); t.Box("isl", Light, ix + 5, ix + 11, port, port + 2.6); }
            if (island)
            {
                int way = d.side == "star" ? -1 : 1; double y = way * ((way < 0 ? star : port) - 3.5); t.Box("isl", Light, ix - il / 2, ix + il / 2, y - 3.2, y + 3.2);
                foreach (double[] q in isles) { t.Round("guns", Gold, q[0], y, 5 * q0); t.Line("guns", Gold, q[0], y, q[0] + q[2] * 13 * q0, y, 2); } if (d.h2p == "isl") for (int i = 0; i < d.h2; i++) t.Round("guns", 0xc9b84a, ix + (i % 2 > 0 ? -1 : 1) * (il / 2 + 5 + (i >> 1) * 9 + spread), y, 2.4);
            }
            if (a != null) foreach (ShipHit h in hits) t.Round("hit", Red, h.at * L, h.bomb ? 0 : -h.side * (b2 + 2), oa * .01);

            // ---- across, seen from astern: starboard on the right
            var c = new Pen { view = o.front }; double most = Math.Max(port, b2) + 3; See(c.Box("sea", 0x1f3a45, -most, most, 0, -T - 3), .8f, 0); first = c.view.pieces.Count;
            c.Shape("hull", Steel, -b2 * .72, -T, b2 * .72, -T, b2, -T * .72, b2, main, -b2, main, -b2, -T * .72);
            for (int i = 1; i <= d.lay; i++) foreach (int s in new[] { -1, 1 }) { bool inner = i == d.lay; double x = s * (b2 - i * 1.15); c.Line("comp", open == "comp" ? Yellow : inner && d.tb > 0 ? Plate : 0x454d43, x, -T * .8, x, .5, inner ? 1 + (float)d.tb / 40 : .8f); }
            c.Box("mach", 0xa8533c, -b2 * .5, b2 * .5, -T + 1.3, -2.6); if (d.belt > 0) foreach (int s in new[] { -1, 1 }) c.Line("arm", Plate, s * b2, -2.2, s * b2, 2.3, 1 + (float)d.belt / 50); if (d.mdk > 0) c.Line("arm", Plate, -b2 + 1, -.6, b2 - 1, -.6, 1 + (float)d.mdk / 40);
            c.Box("hangar", d.sides == "open" ? 0x39413a : 0x566055, -d.hw / 2, d.hw / 2, r.floor, fd - 1); if (d.lev > 1) c.Line("hangar", Light, -d.hw / 2, r.floor + d.hh + .6, d.hw / 2, r.floor + d.hh + .6); if (d.hdk > 0) c.Line("arm", Plate, -d.hw / 2, r.floor, d.hw / 2, r.floor, 1 + (float)d.hdk / 30);
            c.Box("deck", d.fd > 14 ? Plate : 0xa88a5c, -port, star, fd - 1, fd + .3);
            if (d.bi > 0) { double x = d.side == "port" ? -port + M.ring * .6 + 1 : star - M.ring * .6 - 1; c.Box("guns", 0x7a5a34, x - M.ring / 2, x + M.ring / 2, -T * .45, fd); c.Box("guns", Gold, -b2 * .6, b2 * .6, -T + 1, -T * .45); }
            if (island) { double x = d.side == "star" ? star - 6.5 : -port + .5; c.Box("isl", 0x88937f, x, x + 6, fd, fd + 11); }
            if (a != null)
            {
                foreach (ShipHit h in hits) if (!h.bomb) { double x0, x1, z0, z1; d.Opened(r, h.at, out x0, out x1, out z0, out z1); See(c.Shape("hit", Water, h.side * z0, -T * .9, h.side * z1, -T * .9, h.side * z1, -T * .9 * (1 - a.fill), h.side * z0, -T * .9 * (1 - a.fill)), .75f, 0); }
                c.Turn(first, Math.Max(-170, Math.Min(170, a.list)), Math.Min(a.sink, 26)); o.front.title = "List";
            }

            // ---- where a click hits her: unseen, on top of everything
            double top = fd + 26, foot = T + 3;
            if (test)
            {
                const int N = 48; for (int i = 0; i < N; i++) { double x0 = -L + d.lwl * i / N, x1 = x0 + d.lwl / N, at = (i + .5) / N * 2 - 1; Func<int, string> go = s => "dmg:hit:" + at.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ";" + s; See(v.Box(go(1), 0, x0, x1, top, -foot), 0, 0); See(t.Box(go(-1), 0, x0, x1, 0, wide), 0, 0); See(t.Box(go(1), 0, x0, x1, 0, -wide), 0, 0); }
                See(c.Box("dmg:hit:0;-1", 0, -most, 0, top, -foot), 0, 0); See(c.Box("dmg:hit:0;1", 0, 0, most, top, -foot), 0, 0);
            }
            o.side.frame = Rect.MinMaxRect((float)-oa * 52, (float)-top * 100, (float)oa * 52, (t.down + (float)wide) * 100); o.front.frame = Rect.MinMaxRect((float)-most * 100, (float)-(fd + 13) * 100, (float)most * 100, (float)foot * 100 + 200);

            Action<string, string, double, double> name = (tab, text, x, y) => { Vector2 p = v.P(x, y); o.labels.Add(new SketchLabel(tab, text, p.x, p.y)); };
            name("hull", "Hull", L * .6, main * .4); name("deck", "Flight deck", dc - F * .6, fd); name("hangar", "Hangar", h0 + r.hl * .3, (r.floor + fd) / 2); if (island) name("isl", "Island", ix, fd + 5); if (d.fun == "side") name("isl", "Funnels", -d.lwl * .055, fd - 3.5); if (d.belt > 0) name("arm", "Belt", .25 * d.lwl, 0);
            name("mach", "Engines and boilers", -.1 * d.lwl, -T * .5); name("mach", "Propellers", -L * .86, -T * .7); name("comp", "Bulkheads", -L + d.lwl * (d.bulk / 2) / (d.bulk + 1), 0); if (d.bi > 0) name("guns", "Turrets", isles[0][0], fd + isles[0][1] + 2 * q0); if (d.bo > 0) name("guns", "Bow turret", bows[0][0], fore + bows[0][1] + 2 * q0);
            return o;
        }
    }
}
