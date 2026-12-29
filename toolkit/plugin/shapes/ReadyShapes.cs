// Ready-made shapes of real aircraft: whole wings, tails and fuselage sections, read from Shapes/ready_shapes.cfg (written by toolkit/craft/ready_shapes.py).
// Here: what one is, how it is searched, and its little picture. The window that lists them is in ReadyWindow.cs.
using System;
using System.Collections.Generic;
using System.Globalization;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class ReadyShape
    {
        // what each window offers, in the order of its buttons. A new kind goes at the end of its row
        public static readonly string[] WingKinds = { "Wing", "Tailplane", "Fin" }, BodyKinds = { "Rear fuselage", "Middle", "Nacelle", "Radiator" };

        public string title, note, figures;
        public bool isWing, smooth, roundTip;
        public float size, wall;                                // size: the wing's span or the fuselage's length; wall: 0 = says nothing about hollow
        public List<WingStation> ribs;                          // of a wing
        public List<Station> stations;                          // of a fuselage
        public Entry entry;                                     // era and country as for the parts; type is the place in Kinds
        string search;

        public string[] Kinds { get { return isWing ? WingKinds : BodyKinds; } }
        public string Kind { get { return Kinds[entry.type]; } }

        static float F(string text, float missing = 0)
        {
            float f;
            return float.TryParse(text ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out f) && !float.IsNaN(f) && !float.IsInfinity(f) ? f : missing;
        }

        /// <summary>From the values of one KERBACH_READY_SHAPE; null if something in it can't be read.</summary>
        public static ReadyShape Read(Func<string, string> value, string[] cuts)
        {
            var r = new ReadyShape { title = value("title") ?? "", note = value("note") ?? "", smooth = value("smooth") == "True", roundTip = value("roundTip") != "False", wall = F(value("wall")) };
            string kind = value("kind") ?? "", ribs = value("ribs");
            r.isWing = ribs != null;
            r.size = F(value(r.isWing ? "span" : "length"));
            r.entry = Catalog.Sort("", value("tags"));
            r.entry.type = Array.IndexOf(r.Kinds, kind);
            if (r.title == "" || r.entry.type < 0 || r.size <= 0) return null;
            if (r.isWing)
            {
                r.ribs = new List<WingStation>();
                float deep = 0;
                foreach (string text in ribs.Split(';')) { WingStation rib = WingStation.Parse(text); if (rib == null) return null; r.ribs.Add(rib); deep = Mathf.Max(deep, rib.chord); }
                if (r.ribs.Count < 2) return null;
                r.figures = "Span " + Metres(r.size) + " · chord up to " + Metres(deep);
            }
            else
            {
                r.stations = new List<Station>();
                float wide = 0, high = 0;
                foreach (string text in cuts) { Station cut = Station.Parse(text); if (cut == null) return null; r.stations.Add(cut); wide = Mathf.Max(wide, cut.width); high = Mathf.Max(high, cut.height); }
                if (r.stations.Count < 2) return null;
                r.figures = "Length " + Metres(r.size) + " · up to " + Metres(wide) + " wide, " + Metres(high) + " high";
            }
            string all = r.title + " " + value("aircraft") + " " + kind + " " + value("words") + " " + r.Origin;
            r.search = all.ToLowerInvariant();
            return r;
        }

        static string Metres(float f) { return f.ToString("0.0#", CultureInfo.InvariantCulture) + " m"; }

        /// <summary>Country and era in words.</summary>
        public string Origin
        {
            get
            {
                var words = entry.countries.ConvertAll(c => Catalog.Countries[c].title);
                if (entry.era >= 0) words.Add(Catalog.Eras[entry.era].title);
                return string.Join(" · ", words.ToArray());
            }
        }

        /// <summary>Whether every word that was typed stands somewhere in its title, aircraft, kind, country, era or search words.</summary>
        public bool Has(string typed)
        {
            foreach (string word in (typed ?? "").ToLowerInvariant().Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries)) if (search.IndexOf(word, StringComparison.Ordinal) < 0) return false;
            return true;
        }

        /// <summary>The shape filled in, 0 to 1 for each pixel, rows from the top: a wing from above with its root on the left, a fin from the side with its
        /// front on the left, a fuselage from the side with its front on the right.</summary>
        public float[] Paint(int wide, int high)
        {
            bool fin = isWing && Kind == "Fin";
            const int Steps = 160;
            var low = new float[Steps + 1]; var top = new float[Steps + 1];         // across the shape, at even steps along it
            if (isWing)
            {
                var shape = new WingShape { span = size, smooth = smooth, roundTip = roundTip, stations = ribs.ConvertAll(s => s.Clone()) }.Ready();
                for (int i = 0; i <= Steps; i++) { WingStation rib = shape.Rib(i / (float)Steps); low[i] = rib.Rear; top[i] = rib.Front; }
            }
            else
            {
                List<Vector2[]> side = new SectionSize { length = size, smooth = smooth, stations = stations.ConvertAll(s => s.Clone()) }.Build(true).side;
                for (int i = 0, k = 0; i <= Steps; i++)
                {
                    float x = (i / (float)Steps - .5f) * size;
                    while (k < side.Count - 2 && side[k + 1][0].x < x) k++;
                    float t = Mathf.Clamp01((x - side[k][0].x) / Mathf.Max(1e-5f, side[k + 1][0].x - side[k][0].x));
                    top[i] = -Mathf.Lerp(side[k][0].y, side[k + 1][0].y, t); low[i] = -Mathf.Lerp(side[k][1].y, side[k + 1][1].y, t);
                }
            }
            float least = float.MaxValue, most = float.MinValue;
            for (int i = 0; i <= Steps; i++) { least = Mathf.Min(least, low[i]); most = Mathf.Max(most, top[i]); }
            float along = fin ? high : wide, across = fin ? wide : high, scale = Mathf.Min((along - 2) / size, (across - 2) / (most - least));
            var made = new float[wide * high];
            const int Fine = 3;                                 // looks at this many places in a pixel, each way
            for (int y = 0; y < high; y++) for (int x = 0; x < wide; x++)
            {
                int hits = 0;
                for (int j = 0; j < Fine * Fine; j++)
                {
                    float px = x + (j % Fine + .5f) / Fine, py = y + (j / Fine + .5f) / Fine;
                    float a = fin ? high - py : px, b = fin ? wide - px : high - py;           // along the shape, and across it: front or top is up, for a fin to the left
                    float s = ((a - along / 2) / scale / size + .5f) * Steps, c = (b - across / 2) / scale + (least + most) / 2;
                    if (s < 0 || s > Steps) continue;
                    int i = Mathf.Min((int)s, Steps - 1); float t = s - i;
                    if (c <= Mathf.Lerp(top[i], top[i + 1], t) && c >= Mathf.Lerp(low[i], low[i + 1], t)) hits++;
                }
                made[y * wide + x] = hits / (float)(Fine * Fine);
            }
            return made;
        }
    }
}
