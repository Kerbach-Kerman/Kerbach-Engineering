// The drawing of a designed submarine for the window: cut open from the side with the bow to the right, from above, and cut across amidships. In the depth charge test: the water round her, where charges burst, and the rooms that fill.
// Metres here, centimetres in the Sketch; heights over the keel, and up is minus there.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public static class SubSketch
    {
        const int Casing = 0x6c766a, Tank = 0x35505c, Shell = 0xc9d0da, Room = 0x454d43, Dark = 0x0d0f0c, Yellow = 0xf2c230, Gold = 0xc98a3c, Light = 0xa9b5a0, Water = 0x4aa3c9, Red = 0xff8f5a, Engine = 0xa8533c, Motor = 0xb5864a, Battery = 0x4f86b0, Torp = 0xc9b84a, Crew = 0x6b6f60, Sea = 0x1f3a45;

        class Pen
        {
            public SketchView view; public float down; public Vector2 P(double x, double y) { return new Vector2((float)x * 100, (float)(down - y) * 100); }
            public Piece Shape(string tab, int color, params double[] xy) { var p = new Vector2[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = P(xy[2 * i], xy[2 * i + 1]); return view.Add(tab, color, p); }
            public Piece Box(string tab, int color, double x0, double x1, double y0, double y1) { return Shape(tab, color, x0, y0, x1, y0, x1, y1, x0, y1); }
            public void Line(string tab, int color, double x0, double y0, double x1, double y1, float width = 1) { Vector2 a = P(x0, y0), b = P(x1, y1); view.Line(tab, color, a.x, a.y, b.x, b.y); view.pieces[view.pieces.Count - 1].width = width; }
            public Piece Round(string tab, int color, double x, double y, double r, double high = 0) { Vector2 c = P(x, y); return view.Round(tab, color, c.x, c.y, (float)r * 100, (float)high * 100); }
        }
        static Piece See(Piece p, float fill, float line = 1) { p.fill.a = (byte)(255 * fill); p.line.a = (byte)(255 * line); return p; }

        /// <summary>hits: null when the test isn't open; trial and now: null before the first hit; depth: of her keel in the test.</summary>
        public static Sketch Draw(SubDesign d, SubFigures r, string open, IList<SubHit> hits, SubTrial trial, SubMoment now, double depth)
        {
            var o = new Sketch { most = .09f }; var f = r.form; bool test = hits != null, fair = d.skin == "fair"; o.side.title = "Side"; o.front.title = "Cut"; var v = new Pen { view = o.side };
            double L = f.L / 2, half = d.len / 2, T = f.T, deck = r.deck, tower = r.tower, mid = .25 + d.ph * d.Tall / 2, tall = d.ph * d.Tall / 2, oa = d.len * .54, tx = d.len * (d.sty == "us" ? .055 : d.sty == "uk" || d.sty == "fr" ? .04 : d.sty == "jp" ? .06 : .025), tl = Math.Max(2.2, Math.Min(8.5, d.len * (fair ? .083 : d.sty == "us" ? .06 : d.sty == "jp" ? .068 : d.sty == "fr" ? .063 : (d.sty == "old" || d.sty == "e14") ? .044 : .054)));
            double over = test ? tower + 9 : tower + 6, under = test ? -13 : -2; if (!test) over = Math.Max(over, tower + 4.5);

            // ---- from the side
            if (test) See(v.Box("sea", Sea, -oa * 1.1, oa * 1.1, under, Math.Min(over, now != null ? now.depth : depth)), .8f, 0); else See(v.Box("sea", Sea, -oa, oa, under, T), .8f, 0);
            var line = new List<double>(); Func<float, double> x_ = q => q * L; var st = SubForm.Stations(30);
            // casing with a little sheer, stem and stern
            v.Shape("hull", Casing, -half, deck - f.top * .15, -half * .6, deck - .1, 0, deck, half * .6, deck + .1, half, deck + (fair ? .1 : .5), L, f.Low(1) + .2, L * .9, f.top * .5, -L * .9, f.top * .5, -L, f.top * .6);
            foreach (float q in st) { line.Add(x_(q)); line.Add(f.Low(q)); } foreach (float q in st.Reverse()) { line.Add(x_(q)); line.Add(f.High(q)); } v.Shape("tanks", Tank, line.ToArray());
            // pressure hull with its rooms
            double p2 = d.pl / 2, e = Math.Min(p2 * .3, d.ph * .45); var plan = SubTrial.Plan(d, r); Func<double, double> at = x => { double c = Math.Max(0, Math.Abs(x) - (p2 - e)) / e; return tall * Math.Sqrt(Math.Max(0, 1 - c * c * .75)); };      // half the height of the tube, which grows narrow at its ends
            foreach (var room in plan)
            {
                string key = room.Key; int color = key.EndsWith("tubes", StringComparison.Ordinal) ? Torp : key == "Diesels" ? Engine : key == "Motors" ? Motor : key == "Control room" ? Light : Crew; string tab = color == Torp ? "torps" : color == Engine ? "mach" : color == Motor ? "batt" : "rooms"; double a = room.Value[0], b = room.Value[1]; var s = new List<double>(); const int N = 8;
                for (int i = 0; i <= N; i++) { double x = a + (b - a) * i / N; s.Add(x); s.Add(mid - at(x)); } for (int i = N; i >= 0; i--) { double x = a + (b - a) * i / N; s.Add(x); s.Add(mid + at(x)); } See(v.Shape(tab, color, s.ToArray()), .75f);
            }
            double floor = mid - tall * .45; var cells = plan.Where(q => q.Key.StartsWith("Crew", StringComparison.Ordinal)).ToList(); foreach (var q in cells) { double w = q.Value[1] - q.Value[0], len = Math.Min(w * .9, d.bat * .25 / .62 / Math.Max(1, cells.Count)); double c = (q.Value[0] + q.Value[1]) / 2; v.Box("batt", Battery, c - len / 2, c + len / 2, mid - tall * .88, floor - .15); }
            foreach (var q in plan.Where(x => x.Key == "Diesels")) for (int i = 0; i < Math.Max(1, (d.shafts + 1) / 2); i++) { double w = (q.Value[1] - q.Value[0]) / Math.Max(1, (d.shafts + 1) / 2); v.Box("mach", 0x7c3a28, q.Value[0] + w * (i + .12), q.Value[0] + w * (i + .88), mid - tall * .6, mid + tall * .1); }
            for (int i = 0; i < 2; i++) { var hull = new List<double>(); const int N = 24; for (int k = 0; k <= N; k++) { double x = -p2 + d.pl * k / N; hull.Add(x); hull.Add(mid + (i == 0 ? 1 : -1) * at(x)); } for (int k = 0; k < N; k++) v.Line("press", Shell, hull[2 * k], hull[2 * k + 1], hull[2 * k + 2], hull[2 * k + 3], (float)Math.Max(1, d.mm / 11)); } foreach (int s in new[] { -1, 1 }) v.Line("press", Shell, s * p2, mid - at(p2), s * p2, mid + at(p2), (float)Math.Max(1, d.mm / 11));
            if (d.form == "eight") v.Line("press", Shell, -p2 * .8, mid - tall * .25, p2 * .6, mid - tall * .25, 1);
            if (open == "rooms" || open == "press" || test) for (int i = 1; i <= d.bulk; i++) { double x = d.pl * (i / (d.bulk + 1.0) - .5); v.Line("rooms", open == "rooms" ? Yellow : Shell, x, mid - at(x), x, mid + at(x), 1.3f); }
            if (now != null) for (int i = 0; i < now.fill.Length; i++) if (now.fill[i] > .005) { double a = trial.rooms[i], b = trial.rooms[i + 1], h = Math.Min(at(a), at(b)); See(v.Box("hit", Water, a + .1, b - .1, mid - h, mid - h + 2 * h * Math.Min(1, now.fill[i])), .8f, 0); }
            // tubes with a torpedo in each row
            double cal = d.cal / 1000; int rows = Math.Min(4, (d.bow + 1) / 2); for (int i = 0; i < rows; i++) { double y = Math.Min(mid, T * .62) + (i - (rows - 1) / 2.0) * cal * 1.6; v.Box("torps", 0x8a7c30, p2 - 1, L * .97, y - cal * .6, y + cal * .6); v.Line("torps", Yellow, p2 - 5, y, p2 + .5, y, 1.6f); }
            for (int i = 0; i < (d.aft + 1) / 2; i++) { double y = mid + (i - .5) * cal * 1.5; v.Box("torps", 0x8a7c30, -L * .97, -p2 + 1, y - cal * .6, y + cal * .6); } for (int i = 0; i < (d.ext + 1) / 2; i++) { double x = i == 0 ? half * .8 : i == 1 ? tx - tl * 2.6 : -half * .8; v.Box("torps", 0x8a7c30, x - 3, x + 3, deck - .7, deck - .1); }
            // tower, periscopes, snorkel, guns, hangar
            if (fair) v.Shape("tower", 0x88937f, tx - tl, deck, tx - tl * .95, tower - .2, tx - tl * .8, tower, tx + tl * .85, tower, tx + tl, tower - .4, tx + tl, deck);
            else { double low = deck + (tower - deck) * .52; v.Shape("tower", 0x88937f, tx - tl, deck, tx - tl, low, tx - tl * .35, low, tx - tl * .35, tower, tx + tl * .65, tower, tx + tl * .7, low, tx + tl * .9, low, tx + tl * .9, deck); }
            v.Line("tower", Light, tx + tl * .1, tower, tx + tl * .1, r.peri + .2, 1.6f); v.Line("tower", Light, tx - tl * .1, tower, tx - tl * .1, r.peri - .4, 1.6f); if (d.snork > 0) { v.Line("mach", Engine, tx - tl * .3, tower - .5, tx - tl * .3, r.peri - 1, 2.4f); v.Box("mach", Engine, tx - tl * .3 - .35, tx - tl * .3 + .35, r.peri - 1.5, r.peri - .8); } if (d.radar > 0) { v.Line("tower", Light, tx - tl * .5, tower - .5, tx - tl * .5, tower + 1.6); v.Line("tower", 0xf2f2ea, tx - tl * .5 - .8, tower + 1.6, tx - tl * .5 + .8, tower + 1.6, 2.4f); }
            Action<double, double, double> gun = (x, mm, way) => { double q = mm / 88; if (mm > 150) { v.Box("arms", Gold, x - 2.6, x + 2.6, deck, deck + 2.2); v.Line("arms", Gold, x + way * 2.6, deck + 1.4, x + way * 9.5, deck + 1.6, 2); } else { v.Box("arms", Gold, x - .4 * q, x + .4 * q, deck, deck + 1 * q); v.Line("arms", Gold, x - way * .6 * q, deck + 1.1 * q, x + way * 3.2 * q, deck + 1.4 * q, 2); } };
            bool back = d.planes > 0 && d.sty == "jp"; if (d.guns > 0) { double first = back ? tx - (d.planes > 1 ? 17 : tl * 1.5 + 4) : tx + tl + 4.5; gun(first, d.gun, back ? -1 : 1); if (d.guns > 1 && d.gun < 150) gun(back ? first - 6 : tx - tl - 4.5, d.gun, -1); } for (int i = 0; i < Math.Min(4, (d.mb + d.lb + 1) / 2); i++) { double x = tx - tl * (.5 + .22 * i), y = fair ? tower : deck + (tower - deck) * .52; v.Line("arms", Torp, x, y, x, y + .9, 1.6f); v.Line("arms", Torp, x - .9, y + 1.3, x + .2, y + .9, 1.4f); }
            if (d.planes > 0) { bool jp = d.sty == "jp"; double w = d.planes > 1 ? 3.6 : 2.6, a = jp ? tx - (d.planes > 1 ? 12 : 1) : tx - tl - 7, b = jp ? tx + (d.planes > 1 ? 16 : 11) : tx - tl; v.Box("arms", 0x77806f, a, b, deck, deck + w); v.Line("arms", Gold, jp ? b + 2 : a - 12, deck + .4, jp ? half * .88 : a, deck + .4, 2); }
            // screws, rudder, planes
            double sy = Math.Max(f.Low(-.93f), .9); v.Line("mach", 0xd9b45a, -L * .95, sy - .9, -L * .95, sy + .9, 2.6f); v.Box("hull", 0x565f54, -L * 1.03, -L * .985, sy - 1, sy + 1.4); v.Box("tanks", Light, half * .76, half * .76 + 1.8, T * (fair || d.sty == "de" || d.sty == "ru" || (d.sty == "old" || d.sty == "e14") ? .5 : .98), T * (fair || d.sty == "de" || d.sty == "ru" || (d.sty == "old" || d.sty == "e14") ? .5 : .98) + .25); v.Box("tanks", Light, -L * .99, -L * .96 + 1.2, sy - .12, sy + .12);

            // ---- from above, starboard below; in the test the water takes its place
            double b2 = d.beam / 2; if (!test)
            {
                var t = new Pen { view = o.side, down = (float)(b2 + 4) }; Func<double, double, double[]> shape = (wide, n) => { var s = new List<double>(); for (int i = 0; i <= 24; i++) { double q = -1 + i / 12.0; s.Add(q * half); s.Add(wide * (1 - Math.Pow(Math.Abs(q), n))); } for (int i = 24; i >= 0; i--) { double q = -1 + i / 12.0; s.Add(q * half); s.Add(-wide * (1 - Math.Pow(Math.Abs(q), n))); } return s.ToArray(); };
                line.Clear(); foreach (float q in st) { line.Add(x_(q)); line.Add(f.Widest(q * (float)L - f.shift)); } foreach (float q in st.Reverse()) { line.Add(x_(q)); line.Add(-f.Widest(q * (float)L - f.shift)); } t.Shape("tanks", Tank, line.ToArray()); t.Shape("hull", (d.sty == "old" || d.sty == "e14") ? Casing : 0x8d7650, shape(d.beam * (fair ? .22 : .32), 2.8));
                double off = d.planes > 1 ? d.beam * .1 : 0, tw = Math.Min(d.beam * .2, 1.75); t.Round("tower", 0x88937f, tx, off, tl, tw); if (!fair) t.Round("tower", Dark, tx + tl * .15, off, tl * .45, tw * .7);
                if (d.planes > 0) { bool jp = d.sty == "jp"; double w = d.planes > 1 ? 1.95 : 1.35, a = jp ? tx - (d.planes > 1 ? 12 : 1) : tx - tl - 7, b = jp ? tx + (d.planes > 1 ? 16 : 11) : tx - tl; t.Box("arms", 0x77806f, a, b, -w - off, w - off); t.Line("arms", Gold, jp ? b + 2 : a - 12, 0, jp ? half * .88 : a, 0, 2); }
                if (d.guns > 0) { double first = back ? tx - (d.planes > 1 ? 17 : tl * 1.5 + 4) : tx + tl + 4.5; int way = back ? -1 : 1; t.Round("arms", Gold, first, 0, d.gun > 150 ? 2.4 : .9); t.Line("arms", Gold, first, 0, first + way * (d.gun > 150 ? 9 : 4 * d.gun / 88), 0, 2); if (d.guns > 1 && d.gun < 150) { double z = back ? first - 6 : tx - tl - 4.5; t.Round("arms", Gold, z, 0, .9); t.Line("arms", Gold, z, 0, z - 4 * d.gun / 88, 0, 2); } }
                foreach (int s in new[] { -1, 1 }) t.Shape("tanks", Light, half * .76, s * f.Widest((float)(half * .76) - f.shift), half * .76 + 1.8, s * f.Widest((float)(half * .76) + 1.8f - f.shift), half * .76 + 1.4, s * (f.Widest((float)(half * .76) - f.shift) + 1.6), half * .76 + .3, s * (f.Widest((float)(half * .76) - f.shift) + 1.6));
                for (int i = 0; i < d.shafts; i++) { int s = i % 2 > 0 ? -1 : 1; double y = d.shafts == 1 ? 0 : s * (i > 1 ? 1.9 : 1) * b2 * .36; t.Line("mach", 0xd9b45a, -L * .95, y - .8, -L * .95, y + .8, 2.6f); }
                under = -(t.down + b2 + 2);
            }

            // ---- across, seen from astern
            var c_ = new Pen { view = o.front }; double most = b2 + 2.2; See(c_.Box("sea", Sea, -most, most, -2, test ? tower + 5 : T), .8f, 0); double deckHalf = d.beam * (fair ? .2 : .3);
            c_.Shape("hull", Casing, -deckHalf, deck, deckHalf, deck, deckHalf * 1.15, f.top * .8, -deckHalf * 1.15, f.top * .8); line.Clear(); for (int i = 0; i <= 28; i++) { double h = f.top * (1 - Math.Cos(Math.PI * i / 28)) / 2; line.Add(f.Half(-f.shift, (float)h)); line.Add(h); } for (int i = 28; i >= 0; i--) { double h = f.top * (1 - Math.Cos(Math.PI * i / 28)) / 2; line.Add(-f.Half(-f.shift, (float)h)); line.Add(h); } c_.Shape("tanks", Tank, line.ToArray());
            double R = d.ph / 2; var tubes = d.form == "two" ? new[] { new[] { -R * .85, mid, R }, new[] { R * .85, mid, R } } : d.form == "eight" ? new[] { new[] { 0, .25 + R * .66, R * .66 }, new[] { 0, .25 + d.ph * d.Tall - R, R } } : new[] { new[] { 0, mid, R } };
            foreach (double[] q in tubes) { Piece p = c_.Round("press", Room, q[0], q[1], q[2]); p.line = SketchView.Rgb(Shell); p.width = (float)Math.Max(1, d.mm / 8); } foreach (double[] q in d.form == "two" ? tubes : tubes.Take(1)) { double w = q[2] * .8; c_.Box("batt", Battery, q[0] - w * .7, q[0] + w * .7, q[1] - q[2] * .78, q[1] - q[2] * .35); } foreach (double[] q in d.form == "two" ? tubes : tubes.Skip(tubes.Length - 1)) c_.Line("rooms", Light, q[0] - q[2] * .93, q[1] - q[2] * .28, q[0] + q[2] * .93, q[1] - q[2] * .28);
            double wall = Math.Min(d.beam * (fair ? .15 : .2), fair ? 1.15 : 1.75), side = d.planes > 1 ? -d.beam * .1 : 0; c_.Shape("tower", 0x88937f, side - wall, deck, side - wall * .9, tower, side + wall * .9, tower, side + wall, deck); c_.Line("tower", Light, side, tower, side, r.peri, 1.6f); if (d.planes > 0) { double w = d.planes > 1 ? 1.95 : 1.35; c_.Round("arms", 0x77806f, d.planes > 1 ? d.beam * .09 : 0, deck + w, w); }
            if (now != null) { double fill = now.fill.Max(); if (fill > .01) foreach (double[] q in tubes) { var s = new List<double>(); double h = -1 + 2 * Math.Min(1, fill); for (int i = 0; i <= 12; i++) { double y = -1 + (h + 1) * i / 12; s.Add(q[0] + q[2] * Math.Sqrt(Math.Max(0, 1 - y * y))); s.Add(q[1] + q[2] * y); } for (int i = 12; i >= 0; i--) { double y = -1 + (h + 1) * i / 12; s.Add(q[0] - q[2] * Math.Sqrt(Math.Max(0, 1 - y * y))); s.Add(q[1] + q[2] * y); } See(c_.Shape("hit", Water, s.ToArray()), .8f, 0); } }

            if (test)
            {
                foreach (SubHit h in hits) { double burst = Math.Max(1, 1.6 * Math.Sqrt(h.tnt / 136)); See(v.Round("hit", Red, h.x, h.y, d.Shock(h.tnt, 1)), .10f, .5f); v.Round("hit", Red, h.x, h.y, burst); v.Round("hit", Yellow, h.x, h.y, burst * .5); }
                // where a click puts the next one: unseen, on top of everything
                const int NX = 36, NY = 20; double w = 2 * oa / NX, tall2 = (over - under) / NY; for (int i = 0; i < NX; i++) for (int k = 0; k < NY; k++) { double x = -oa + w * (i + .5), y = under + tall2 * (k + .5); See(v.Box("dmg:hit:" + (x / d.len).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + ";" + y.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture), 0, x - w / 2, x + w / 2, y - tall2 / 2, y + tall2 / 2), 0, 0); }
            }
            o.side.frame = Rect.MinMaxRect((float)-oa * 100, (float)-over * 100, (float)oa * 100, (float)-under * 100); o.front.frame = Rect.MinMaxRect((float)-most * 100, (float)-(r.peri + .5) * 100, (float)most * 100, 150);

            Action<string, string, double, double> name = (tab, text, x, y) => { Vector2 p = v.P(x, y); o.labels.Add(new SketchLabel(tab, text, p.x, p.y)); };
            name("hull", "Casing", half * .7, deck); name("tower", "Tower", tx, tower); name("press", "Pressure hull", -p2 * .5, mid + tall); name("tanks", d.hull == "single" ? "Tanks at the ends" : "Tanks", half * .45, .3); name("tanks", "Planes", half * .76, T * .5); if (d.snork > 0) name("mach", "Snorkel", tx - tl * .3, r.peri - 1); foreach (var q in plan) { double x = (q.Value[0] + q.Value[1]) / 2; if (q.Key == "Diesels") name("mach", "Diesels", x, mid); else if (q.Key == "Motors") name("batt", "Motors", x, mid); else if (q.Key == "Bow tubes") name("torps", "Bow tubes", x, mid); else if (q.Key == "Stern tubes") name("torps", "Stern tubes", x, mid); else if (q.Key == "Control room") name("rooms", "Control room", x, mid); else name("rooms", q.Key, x, mid); } if (cells.Count > 0) name("batt", "Battery", (cells.Last().Value[0] + cells.Last().Value[1]) / 2, mid - tall * .7); if (d.guns > 0) name("arms", d.gun > 150 ? "Turret" : "Deck gun", back ? tx - (d.planes > 1 ? 17 : tl * 1.5 + 4) : tx + tl + 4.5, deck + 1.5); if (d.planes > 0) name("arms", "Hangar", d.sty == "jp" ? tx + 8 : tx - tl - 4, deck + 2);
            return o;
        }
    }
}
