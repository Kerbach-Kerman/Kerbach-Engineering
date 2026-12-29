// Builds the skin, ends and collision shapes of a wing from its stations, and measures what the flight models need. Plain mathematics, free of calls
// into the running game, like ShapeBuilder.cs. The part's frame: x runs out along the span from the root, y forward, and the top is at -z.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>One rib: the root, the tip, or one between them.</summary>
    public class WingStation
    {
        public float at;                                        // share of the span
        public float chord = 1, back, up;                       // metres; back and up: how far its middle lies behind and above the root's middle
        public float twist;                                     // degrees, nose up; turned about a quarter of the chord
        public float thickness = .12f;                          // of the chord; the airfoil is made this thick, its middle line stays
        public Airfoil foil;

        public float Front { get { return -back + chord / 2; } }    // y of the leading and the trailing edge
        public float Rear { get { return -back - chord / 2; } }
        /// <summary>Moves one edge and leaves the other where it is.</summary>
        public void SetEdges(float front, float rear) { chord = front - rear; back = -(front + rear) / 2; }

        public WingStation Clone() { return new WingStation { at = at, chord = chord, back = back, up = up, twist = twist, thickness = thickness, foil = foil.Clone() }; }

        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public override string ToString()
        {
            var n = new List<string>();
            foreach (float f in new[] { at, chord, back, up, twist, thickness }) n.Add(f.ToString("0.#####", Plain));
            return string.Join(",", n.ToArray()) + "|" + foil;
        }

        public static WingStation Parse(string text)
        {
            int cut = text.IndexOf('|');
            if (cut < 0) return null;
            string[] n = text.Substring(0, cut).Split(',');
            var f = new float[6];
            if (n.Length != 6) return null;
            for (int i = 0; i < 6; i++) if (!float.TryParse(n[i], NumberStyles.Float, Plain, out f[i]) || float.IsNaN(f[i]) || float.IsInfinity(f[i])) return null;
            Airfoil foil = Airfoil.Parse(text.Substring(cut + 1));
            return foil == null ? null : new WingStation { at = f[0], chord = f[1], back = f[2], up = f[3], twist = f[4], thickness = f[5], foil = foil };
        }
    }

    /// <summary>A stretch of the trailing edge that is left out, for a control surface to sit in. In front of it the wing ends along a straight line.</summary>
    public struct WingNotch
    {
        public float from, to;                                  // shares of the span
        public float hinge, outer;                              // shares of the chord where the wing ends, at from and at to; outer 0 = as hinge

        public float Outer { get { return outer > 0 ? outer : hinge; } }

        public override string ToString() { return string.Format(CultureInfo.InvariantCulture, "{0:0.#####},{1:0.#####},{2:0.#####},{3:0.#####}", from, to, hinge, Outer); }

        public static List<WingNotch> ParseAll(string text)
        {
            var all = new List<WingNotch>();
            foreach (string one in (text ?? "").Split(';'))
            {
                string[] n = one.Split(',');
                var f = new float[4];
                bool good = n.Length == 4;
                for (int i = 0; good && i < 4; i++) good = float.TryParse(n[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]);
                if (good && f[0] >= 0 && f[1] <= 1 && f[1] > f[0] && f[2] > .05f && f[2] < .99f && f[3] > .05f && f[3] < .99f) all.Add(new WingNotch { from = f[0], to = f[1], hinge = f[2], outer = f[3] });
            }
            return all;
        }
    }

    public class WingBody
    {
        public MeshData skin = new MeshData(), ends = new MeshData();
        public List<MeshData> hulls = new List<MeshData>();     // one for each stretch: closed, outward facing, positions and faces only
        public float skinArea;                                  // m2, top and bottom
        public Vector3 skinCentre;                              // centre of the skin's area
        // the outline seen from above, notches left out
        public float area;                                      // m2
        public Vector2 middle;                                  // x and y of its centre
        public Vector3 quarter;                                 // where the lift acts: a quarter of the chord back, at the area's centre along the span
        // the plain tapered wing with the same span, area and centre: tip chord by root chord, and the sweep of the middle line in degrees
        public float taper, sweep;
        public float MeanChord(float span) { return area / span; }
    }

    public class WingShape
    {
        public const int Columns = 20, SmoothRings = 7;
        public const float LeastChord = .02f, LeastThickness = .01f;

        /// <summary>The ribs after some of the points of their edges were moved. which: 2 x the rib's number, + 1 for its trailing edge; to: metres out
        /// from the root, and forward. A rib's two points always have the same place along the span. Moving the tip changes the span and nothing else:
        /// the other ribs stay as many metres out as they were. No rib passes another.</summary>
        public static List<WingStation> Moved(List<WingStation> before, float span, IList<int> which, IList<Vector2> to, float mostSpan, out float newSpan)
        {
            int n = before.Count;
            var ribs = new List<WingStation>(); var place = new float[n]; var moved = new int[n];
            for (int i = 0; i < n; i++) { ribs.Add(before[i].Clone()); place[i] = before[i].at * span; }
            var front = new float[n]; var rear = new float[n]; var edges = new int[n]; var sum = new float[n];
            for (int i = 0; i < n; i++) { front[i] = before[i].Front; rear[i] = before[i].Rear; }
            for (int k = 0; k < which.Count; k++)
            {
                int i = which[k] / 2;
                if (which[k] % 2 == 0) { front[i] = to[k].y; edges[i] |= 1; } else { rear[i] = to[k].y; edges[i] |= 2; }
                sum[i] += to[k].x; moved[i]++;
            }
            const float least = .05f;
            for (int i = 0; i < n; i++)
            {
                if (moved[i] == 0) continue;
                if (i > 0) place[i] = sum[i] / moved[i];
                if (front[i] - rear[i] < least)
                {
                    float middle = (front[i] + rear[i]) / 2;
                    if (edges[i] == 1) front[i] = rear[i] + least; else if (edges[i] == 2) rear[i] = front[i] - least; else { front[i] = middle + least / 2; rear[i] = middle - least / 2; }
                }
                ribs[i].SetEdges(front[i], rear[i]);
            }
            const float room = .031f;                           // a little more than KerbachProceduralWing.Tidy asks for
            if (moved[n - 1] > 0) place[n - 1] = Mathf.Min(place[n - 1], mostSpan);
            for (int i = n - 2; i > 0; i--) if (moved[i] > 0) place[i] = Mathf.Min(place[i], place[i + 1] - room);
            for (int i = 1; i < n; i++) if (moved[i] > 0) place[i] = Mathf.Max(place[i], place[i - 1] + room);
            newSpan = Mathf.Max(.1f, place[n - 1]);
            for (int i = 1; i < n - 1; i++) ribs[i].at = place[i] / newSpan;
            return ribs;
        }

        public float span = 3;
        public bool smooth, roundTip = true;
        public List<WingStation> stations = new List<WingStation>();
        public List<WingNotch> notches = new List<WingNotch>();
        public RootFit fit;                                     // the root cut to the part it sits on; null = plain. Looks only: area, lift and tank stay those of the plain wing

        float[] at;                                             // of every station
        float[] places;                                         // along the chord, from nose to tail
        bool[] corner;                                          // which of them are sharp, on either side of the wing
        float[][] values;                                       // by station: chord, back, up, twist, then upper and lower heights at every place
        bool sharpNose;

        /// <summary>Works out what the questions below need. Call it after any change to the fields.</summary>
        public WingShape Ready()
        {
            int n = stations.Count;
            at = new float[n];
            for (int i = 0; i < n; i++) at[i] = stations[i].at;
            var spots = new List<float>(); var sharp = new List<float>();
            sharpNose = false;
            foreach (WingStation s in stations)
            {
                sharpNose |= s.foil.SharpNose;
                foreach (Airfoil.Side side in new[] { s.foil.top, s.foil.bottom })
                    for (int i = 1; i < side.nodes.Count - 1; i++) if (side.sharp[i]) Put(sharp, side.nodes[i].x);
            }
            foreach (float x in sharp) Put(spots, x);
            for (int i = 0; i <= Columns; i++)
            {
                float x = (1 - Mathf.Cos(Mathf.PI * i / Columns)) / 2;
                if (i == Columns) x = 1;
                if (!spots.Exists(o => Mathf.Abs(o - x) < (i == 0 || i == Columns ? 0 : .003f + .012f * x))) spots.Add(x);
            }
            spots.Sort();
            places = spots.ToArray();
            corner = new bool[places.Length];
            for (int i = 0; i < places.Length; i++) corner[i] = sharp.Exists(o => Mathf.Abs(o - places[i]) < .0012f);
            values = new float[n][];
            for (int i = 0; i < n; i++)
            {
                WingStation s = stations[i];
                int count = places.Length;
                var v = values[i] = new float[4 + 2 * count];
                v[0] = s.chord; v[1] = s.back; v[2] = s.up; v[3] = s.twist;
                float most = s.foil.Thickness, scale = most > 1e-4f ? s.thickness / most : 1;
                for (int j = 0; j < count; j++)
                {
                    float up, down;
                    s.foil.At(places[j], out up, out down);
                    float line = (up + down) / 2, half = (up - down) / 2 * scale;
                    v[4 + j] = line + half; v[4 + count + j] = line - half;
                }
            }
            return this;
        }

        static void Put(List<float> list, float x) { if (!list.Exists(o => Mathf.Abs(o - x) < .001f)) list.Add(x); }

        int Stretch(float s) { int i = 0; while (i < at.Length - 2 && s > at[i + 1]) i++; return i; }

        // one of the values at a place along the span: straight between the stations, or as a curve that never runs past them
        float Value(int which, float s, int i)
        {
            float a = values[i][which], b = values[i + 1][which], h = at[i + 1] - at[i], t = Mathf.Clamp01((s - at[i]) / h);
            if (!smooth || at.Length < 3) return a + (b - a) * t;
            float u = 1 - t;
            return a * u * u * (1 + 2 * t) + b * t * t * (3 - 2 * t) + h * (Slope(which, i) * t * u * u - Slope(which, i + 1) * t * t * u);
        }

        float Slope(int which, int i)
        {
            int last = at.Length - 1;
            if (i > 0 && i < last)
            {
                float h0 = at[i] - at[i - 1], h1 = at[i + 1] - at[i], d0 = (values[i][which] - values[i - 1][which]) / h0, d1 = (values[i + 1][which] - values[i][which]) / h1;
                if (d0 * d1 <= 0) return 0;
                float w0 = 2 * h1 + h0, w1 = h1 + 2 * h0;
                return (w0 + w1) / (w0 / d0 + w1 / d1);
            }
            int j = i == 0 ? 0 : last - 1, k = i == 0 ? 1 : last - 2;       // the end's own stretch and the next
            float hj = at[j + 1] - at[j], hk = at[k + 1] - at[k], dj = (values[j + 1][which] - values[j][which]) / hj, dk = (values[k + 1][which] - values[k][which]) / hk;
            float d = ((2 * hj + hk) * dj - hj * dk) / (hj + hk);
            if (d * dj <= 0) return 0;
            return dj * dk <= 0 && Mathf.Abs(d) > 3 * Mathf.Abs(dj) ? 3 * dj : d;
        }

        /// <summary>The wing as it is at a share of the span; without the airfoil's nodes, which only the stations have.</summary>
        public WingStation Rib(float s)
        {
            s = Mathf.Clamp01(s);
            int i = Stretch(s);
            return new WingStation { at = s, chord = Value(0, s, i), back = Value(1, s, i), up = Value(2, s, i), twist = Value(3, s, i) };
        }

        /// <summary>Height of the upper or lower skin over the chord line, as a share of the chord.</summary>
        public float Height(float s, float x, bool top)
        {
            int i = Stretch(Mathf.Clamp01(s)), j = 0;
            while (j < places.Length - 2 && x > places[j + 1]) j++;
            float t = Mathf.Clamp01((x - places[j]) / (places[j + 1] - places[j]));
            int first = 4 + (top ? 0 : places.Length);
            return Value(first + j, s, i) * (1 - t) + Value(first + j + 1, s, i) * t;
        }

        static Vector3 Place(WingStation rib, float span, float x, float height)
        {
            float quarter = .25f * rib.chord, along = (.25f - x) * rib.chord, high = height * rib.chord, turn = rib.twist * Mathf.Deg2Rad, c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            return new Vector3(rib.at * span, -rib.back + quarter + along * c - high * s, -(rib.up + along * s + high * c));
        }

        /// <summary>A point of the part: share of the span, share of the chord, height over the chord line as a share of the chord.</summary>
        public Vector3 Point(float s, float x, float height) { return Place(Rib(s), span, x, height); }

        /// <summary>The places along the chord at which the skin has points. Ask after Ready.</summary>
        public float[] Places { get { return places; } }
        /// <summary>How much of the root can be cut away: nearly up to the first rib or control surface.</summary>
        public float MostTrim { get { float s = at[1]; foreach (WingNotch notch in notches) s = Mathf.Min(s, notch.from); return .9f * s * span; } }

        /// <summary>A point of the upper or lower skin. Below 0 the wing goes on inwards from its root as straight as it arrives there.</summary>
        public Vector3 OnSkin(float s, float x, bool upper)
        {
            if (s >= 0) return Point(s, x, Height(s, x, upper));
            float near = Mathf.Min(.01f, at[1] / 2);
            Vector3 a = Point(0, x, Height(0, x, upper)), b = Point(near, x, Height(near, x, upper));
            return a + (b - a) * (s / near);
        }

        // as Ring, for a root that is cut to its part: from there (k = 0) to this share of the span (k = 1). most: how far out it may begin
        Vector3[] FittedRing(float k, float to, int last, float most)
        {
            var ring = new Vector3[2 * last + 1];
            for (int j = 0; j <= last; j++)
                foreach (bool upper in new[] { true, false })
                {
                    float from = Mathf.Min(fit.Depth(places[j], upper || j == 0), most) / span, s = from + (to - from) * k;
                    ring[upper ? last - j : last + j] = j == 0 ? Nose(s) : OnSkin(s, places[j], upper);
                }
            return ring;
        }

        Vector3 Nose(float s)
        {
            if (s >= 0) return Point(s, 0, 0);
            float near = Mathf.Min(.01f, at[1] / 2);
            Vector3 a = Point(0, 0, 0);
            return a + (Point(near, 0, 0) - a) * (s / near);
        }

        // once round a rib: from the tail along the top to the nose and back along the bottom. With a notch the last point is on its hinge line
        Vector3[] Ring(float s, int last, WingNotch? cut)
        {
            WingStation rib = Rib(s);
            s = Mathf.Clamp01(s);
            int i = Stretch(s);
            var ring = new Vector3[2 * last + 1];
            for (int j = 0; j <= last; j++)
            {
                bool end = cut != null && j == last;
                float x = end ? HingeAt(cut.Value, s) : places[j];
                ring[last - j] = Place(rib, span, x, j == 0 ? 0 : end ? Height(s, x, true) : Value(4 + j, s, i));
                if (j > 0) ring[last + j] = Place(rib, span, x, end ? Height(s, x, false) : Value(4 + places.Length + j, s, i));
            }
            return ring;
        }

        /// <summary>Share of the chord at which the wing ends in front of a control surface: on the straight line between the notch's two ends.</summary>
        public float HingeAt(WingNotch notch, float s)
        {
            WingStation a = Rib(notch.from), b = Rib(notch.to), rib = Rib(s);
            float ya = a.Front - a.chord * notch.hinge, yb = b.Front - b.chord * notch.Outer, y = ya + (yb - ya) * (s - notch.from) / (notch.to - notch.from);
            return Mathf.Clamp((rib.Front - y) / rib.chord, .05f, .995f);
        }

        // the notch over this place, if there is one
        WingNotch? Cut(float s)
        {
            foreach (WingNotch notch in notches) if (s > notch.from && s < notch.to) return notch;
            return null;
        }

        // how many places along the chord lie well in front of the hinge line everywhere
        int Last(WingNotch? cut)
        {
            if (cut == null) return places.Length - 1;
            WingNotch notch = cut.Value;
            float least = 1;
            for (int k = 0; k <= 24; k++) least = Mathf.Min(least, HingeAt(notch, notch.from + (notch.to - notch.from) * k / 24));
            foreach (float s in at) if (s > notch.from && s < notch.to) least = Mathf.Min(least, HingeAt(notch, s));
            int last = 1;
            while (last < places.Length - 1 && places[last] < least - .01f) last++;
            return last;
        }

        public float ChordShare(float s) { WingNotch? cut = Cut(s); return cut == null ? 1 : HingeAt(cut.Value, s); }

        // a fuel tank between the spars: shares of the chord
        public const float FrontSpar = .15f, RearSpar = .65f;

        /// <summary>Where a tank ends at the back here: at the rear spar, or in front of a control surface.</summary>
        public float TankRear(float s) { return Mathf.Max(FrontSpar, Mathf.Min(RearSpar, ChordShare(s) - .04f)); }

        /// <summary>The room between the spars from the root out to this share of the span, in m3, and its centre. Ask after Ready.</summary>
        public float Tank(float reach, out Vector3 centre)
        {
            const int along = 60, across = 12;
            double all = 0; Vector3 sum = Vector3.zero;
            for (int i = 0; i < along; i++)
            {
                float s = reach * (i + .5f) / along, rear = TankRear(s), step = (rear - FrontSpar) / across, chord = Rib(s).chord;
                for (int j = 0; j < across; j++)
                {
                    float x = FrontSpar + (j + .5f) * step, top = Height(s, x, true), bottom = Height(s, x, false);
                    float one = Mathf.Max(0, top - bottom) * step * chord * chord * reach * span / along;
                    all += one; sum += Point(s, x, (top + bottom) / 2) * one;
                }
            }
            centre = all > 0 ? sum / (float)all : Vector3.zero;
            return (float)all;
        }

        List<float> Breaks()
        {
            var breaks = new List<float>(at);
            foreach (WingNotch notch in notches) foreach (float s in new[] { notch.from, notch.to }) if (!breaks.Exists(o => Mathf.Abs(o - s) < 1e-4f)) breaks.Add(s);
            breaks.Sort();
            return breaks;
        }

        public WingBody Build()
        {
            Ready();
            var body = new WingBody();
            List<float> breaks = Breaks();
            WingNotch? cutBefore = null;
            for (int b = 0; b + 1 < breaks.Count; b++)
            {
                float from = breaks[b], to = breaks[b + 1];
                WingNotch? cut = Cut((from + to) / 2);
                int last = Last(cut), parts = smooth ? SmoothRings : 3;
                var rings = new List<Vector3[]>();
                bool fitted = b == 0 && fit != null && cut == null;
                for (int k = 0; k <= parts; k++) rings.Add(fitted && k < parts ? FittedRing((float)k / parts, to, last, MostTrim) : Ring(k == parts ? to : from + (to - from) * k / parts, last, cut));
                if (b == 0 && fit != null && cut != null) Stub(body, cut.Value);
                // for the curve of the skin over the end of a stretch: how it goes on there
                Vector3[] before = smooth && b > 0 ? Ring(from - .002f, last, cut) : null, after = smooth && b + 2 < breaks.Count ? Ring(to + .002f, last, cut) : null;
                Skin(body.skin, rings, before, after, j => j == 0 ? sharpNose : corner[j]);
                Tail(body.ends, rings);
                // the ribs that a notch lays bare, and the root
                if (b == 0) { if (fit == null || cut == null) Rib(body.ends, rings[0], 0, last, -1); }
                else Bare(body.ends, from, cutBefore == null ? 1 : HingeAt(cutBefore.Value, from), cut == null ? 1 : HingeAt(cut.Value, from));
                if (b + 2 == breaks.Count) Tip(body, rings[parts], rings[parts - 1], last);
                body.hulls.Add(Hull(from, to, last, cut, fitted));
                cutBefore = cut;
            }
            Measure(body, breaks);
            return body;
        }

        // a control surface begins right at the root: the wing goes on inwards beside it, over the whole chord
        void Stub(WingBody body, WingNotch cut)
        {
            int last = places.Length - 1;
            var rings = new List<Vector3[]> { FittedRing(0, 0, last, -.001f), Ring(0, last, null) };
            Skin(body.skin, rings, null, null, j => j == 0 ? sharpNose : corner[j]);
            Tail(body.ends, rings);
            Rib(body.ends, rings[0], 0, last, -1);
            Bare(body.ends, 0, 1, HingeAt(cut, 0));
            float deep = 0;
            foreach (Vector3 p in rings[0]) deep = Mathf.Max(deep, -p.x);
            if (deep > .05f) body.hulls.Add(Coarse(rings, last));
        }

        // where the wing is longer on one side of a rib than on the other: the piece of that rib in between
        void Bare(MeshData mesh, float s, float before, float after)
        {
            if (Mathf.Abs(before - after) < 1e-4f) return;
            float from = Mathf.Min(before, after), to = Mathf.Max(before, after);
            var xs = new List<float> { from };
            foreach (float x in places) if (x > from + 1e-4f && x < to - 1e-4f) xs.Add(x);
            xs.Add(to);
            for (int j = 0; j + 1 < xs.Count; j++)
                Flat(mesh, Point(s, xs[j], Height(s, xs[j], true)), Point(s, xs[j + 1], Height(s, xs[j + 1], true)), Point(s, xs[j + 1], Height(s, xs[j + 1], false)), Point(s, xs[j], Height(s, xs[j], false)), after > before ? Vector3.left : Vector3.right);
        }

        // the skin over some ribs, smooth except where split says so (counted from the nose, on either side)
        internal static void Skin(MeshData mesh, List<Vector3[]> rings, Vector3[] before, Vector3[] after, System.Predicate<int> sharp)
        {
            int count = rings[0].Length, last = count / 2;
            var lefts = new int[rings.Count, count]; var rights = new int[rings.Count, count];
            for (int k = 0; k < rings.Count; k++)
            {
                Vector3[] ring = rings[k], p = k > 0 ? rings[k - 1] : before, q = k + 1 < rings.Count ? rings[k + 1] : after;
                for (int c = 0; c < count; c++)
                {
                    Vector3 span = (p == null ? Vector3.zero : Way(p[c], ring[c])) + (q == null ? Vector3.zero : Way(ring[c], q[c]));
                    if (span.sqrMagnitude < 1e-6f) span = Vector3.right;
                    Vector3 a = c > 0 ? Way(ring[c - 1], ring[c]) : Vector3.zero, b = c + 1 < count ? Way(ring[c], ring[c + 1]) : Vector3.zero;
                    int j = Mathf.Abs(c - last);
                    bool split = c > 0 && c + 1 < count && sharp(j);
                    lefts[k, c] = Corner(mesh, ring[c], split || b == Vector3.zero ? a : a + b, span);
                    rights[k, c] = split ? Corner(mesh, ring[c], b, span) : lefts[k, c];
                }
            }
            for (int k = 0; k + 1 < rings.Count; k++)
                for (int c = 0; c + 1 < count; c++) Quad(mesh, rights[k, c], lefts[k, c + 1], lefts[k + 1, c + 1], rights[k + 1, c]);
        }

        static Vector3 Way(Vector3 a, Vector3 b) { Vector3 d = b - a; float m = d.magnitude; return m < 1e-7f ? Vector3.zero : d / m; }

        // round: the way round the rib (forward over the top), span: outwards
        static int Corner(MeshData mesh, Vector3 at, Vector3 round, Vector3 span)
        {
            Vector3 normal = Vector3.Cross(round, span);
            normal = normal.sqrMagnitude < 1e-12f ? Vector3.right : Unit(normal);
            Vector3 along = Mathf.Abs(normal.x) > .9f ? Vector3.up : Vector3.right;
            mesh.Vertex(at, normal, along, Mathf.Abs(normal.x) > .9f ? Vector3.forward : Vector3.up, Mathf.Abs(normal.x) > .9f ? new Vector2(at.y, at.z) : new Vector2(at.x, at.y));
            return mesh.vertices.Count - 1;
        }

        static Vector3 Unit(Vector3 v) { return v / v.magnitude; }          // Unity's own gives up on short ones

        // four corners: two on one rib, going round, and the same two on the next rib out. Halved along the shorter diagonal
        static void Quad(MeshData mesh, int a, int b, int c, int d)
        {
            Vector3 p = mesh.vertices[a], q = mesh.vertices[b], r = mesh.vertices[c], s = mesh.vertices[d];
            if ((p - r).sqrMagnitude <= (q - s).sqrMagnitude) { mesh.Triangle(a, b, c); mesh.Triangle(a, c, d); }
            else { mesh.Triangle(a, b, d); mesh.Triangle(b, c, d); }
        }

        // the blunt end behind: a thick trailing edge, or the wall in front of a control surface
        internal static void Tail(MeshData mesh, List<Vector3[]> rings)
        {
            int end = rings[0].Length - 1;
            for (int k = 0; k + 1 < rings.Count; k++)
            {
                Vector3 a = rings[k][end], b = rings[k][0], c = rings[k + 1][0], d = rings[k + 1][end];
                if ((a - b).magnitude < 2e-5f && (c - d).magnitude < 2e-5f) continue;
                Flat(mesh, a, b, c, d, Vector3.down);
            }
        }

        static void Flat(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            normal = normal.sqrMagnitude < 1e-16f ? towards : Unit(normal);
            if (Vector3.Dot(normal, towards) < 0) { normal = -normal; Vector3 swap = b; b = d; d = swap; }
            bool side = Mathf.Abs(normal.x) > .7f;
            int first = mesh.vertices.Count;
            foreach (Vector3 p in new[] { a, b, c, d }) mesh.Vertex(p, normal, side ? Vector3.up : Vector3.right, Vector3.forward, side ? new Vector2(p.y, p.z) : new Vector2(p.x, p.z));
            Quad(mesh, first, first + 1, first + 2, first + 3);
        }

        // a rib as a flat plate, between two places along the chord
        internal static void Rib(MeshData mesh, Vector3[] ring, int from, int to, int hand)
        {
            int nose = ring.Length / 2;
            for (int j = from; j < to; j++) Flat(mesh, ring[nose - j], ring[nose - j - 1], ring[nose + j + 1], ring[nose + j], new Vector3(hand, 0, 0));
        }

        // closes the tip with a flat rib, or with a half round as high as the rib is thick at each place
        void Tip(WingBody body, Vector3[] tip, Vector3[] before, int last)
        {
            if (!roundTip) { Rib(body.ends, tip, 0, last, 1); return; }
            const int parts = 5;
            var rings = new List<Vector3[]>();
            for (int k = 0; k <= parts; k++)
            {
                float turn = Mathf.PI / 2 * k / parts, c = k == parts ? 0 : Mathf.Cos(turn), s = Mathf.Sin(turn);
                var ring = new Vector3[tip.Length];
                for (int j = 0; j <= last; j++)
                {
                    Vector3 a = tip[last - j], b = tip[last + j], middle = (a + b) / 2, half = (a - b) / 2, reach = Vector3.right * half.magnitude * s;
                    ring[last - j] = middle + half * c + reach; ring[last + j] = middle - half * c + reach;
                }
                rings.Add(ring);
            }
            Skin(body.skin, rings, before, null, j => j == 0 ? sharpNose : corner[j]);
            Tail(body.ends, rings);
        }

        // a coarse closed copy of one stretch. KSP wraps it in a shape without hollows
        MeshData Hull(float from, float to, int last, WingNotch? cut, bool fitted)
        {
            int parts = smooth ? 2 : 1;
            var rings = new List<Vector3[]>();
            for (int k = 0; k <= parts; k++) rings.Add(fitted && k < parts ? FittedRing((float)k / parts, to, last, MostTrim) : Ring(from + (to - from) * k / parts, last, cut));
            return Coarse(rings, last);
        }

        static MeshData Coarse(List<Vector3[]> rings, int last)
        {
            var picked = new List<int> { 0 };
            for (int j = 1; j < last; j++) if (j == 2 || j % 3 == 1 && j > 2 && last - j > 1) picked.Add(j);
            picked.Add(last);
            int n = picked.Count - 1;
            var fewer = new List<Vector3[]>();
            foreach (Vector3[] ring in rings)
            {
                var few = new Vector3[2 * n + 1];
                for (int c = 0; c < few.Length; c++) few[c] = ring[c <= n ? last - picked[n - c] : last + picked[c - n]];
                fewer.Add(few);
            }
            return Tube(fewer);
        }

        // closed, positions and faces only
        internal static MeshData Tube(List<Vector3[]> rings)
        {
            var mesh = new MeshData();
            int parts = rings.Count - 1, count = rings[0].Length, n = count / 2;
            foreach (Vector3[] ring in rings) mesh.vertices.AddRange(ring);
            for (int k = 0; k < parts; k++)
                for (int c = 0; c < count; c++)
                {
                    int d = (c + 1) % count, a = k * count;
                    mesh.Triangle(a + c, a + d, a + count + d); mesh.Triangle(a + c, a + count + d, a + count + c);
                }
            for (int j = 0; j < n; j++)
                foreach (int k in new[] { 0, parts })
                {
                    int a = k * count, p = a + n - j, q = a + n - j - 1, r = a + n + j + 1, s = a + n + j;
                    if (k == 0) { mesh.Triangle(p, q, r); mesh.Triangle(p, r, s); }
                    else { mesh.Triangle(p, r, q); mesh.Triangle(p, s, r); }
                }
            return mesh;
        }

        void Measure(WingBody body, List<float> breaks)
        {
            Vector3 centre = Vector3.zero;
            MeshData skin = body.skin;
            for (int i = 0; i < skin.triangles.Count; i += 3)
            {
                Vector3 a = skin.vertices[skin.triangles[i]], b = skin.vertices[skin.triangles[i + 1]], c = skin.vertices[skin.triangles[i + 2]];
                float area = Vector3.Cross(b - a, c - a).magnitude / 2;
                body.skinArea += area; centre += (a + b + c) / 3 * area;
            }
            body.skinCentre = body.skinArea > 0 ? centre / body.skinArea : Vector3.zero;

            double all = 0, x = 0, y = 0, lift = 0, high = 0;
            const int steps = 16;
            for (int b = 0; b + 1 < breaks.Count; b++)
                for (int k = 0; k < steps; k++)
                {
                    float width = (breaks[b + 1] - breaks[b]) / steps, s = breaks[b] + (k + .5f) * width, share = ChordShare(s);
                    WingStation rib = Rib(s);
                    double area = rib.chord * share * width * span;
                    all += area; x += area * s * span;
                    y += area * (rib.Front - rib.chord * share / 2);
                    lift += area * (rib.Front - rib.chord * share / 4); high += area * rib.up;
                }
            body.area = (float)all;
            body.middle = new Vector2((float)(x / all), (float)(y / all));
            body.quarter = new Vector3(body.middle.x, (float)(lift / all), -(float)(high / all));
            // the centre of a tapered wing lies at (1 + 2 taper) / (3 (1 + taper)) of its span
            float where = Mathf.Clamp(body.middle.x / span, .3367f, .65f);
            body.taper = (1 - 3 * where) / (3 * where - 2);
            body.sweep = Mathf.Atan(-body.middle.y / body.middle.x) * Mathf.Rad2Deg;
        }

        /// <summary>Where something that sits at this point of the wing belongs on a changed one: the same shares of span and chord, on the same side, as
        /// far off the skin as before.</summary>
        public Vector3 Move(Vector3 point, WingShape to)
        {
            float s = Mathf.Clamp01(point.x / span), beyond = point.x - s * span;
            WingStation a = Rib(s), b = to.Rib(s);
            // back from the part's frame to shares of the rib's chord
            float turn = a.twist * Mathf.Deg2Rad, c = Mathf.Cos(turn), n = Mathf.Sin(turn), forward = point.y + a.back - .25f * a.chord, high = -point.z - a.up;
            float along = forward * c + high * n, over = -forward * n + high * c;
            float x = .25f - along / a.chord, inside = Mathf.Clamp01(x);
            float top = Height(s, inside, true) * a.chord, bottom = Height(s, inside, false) * a.chord;
            bool upper = over > (top + bottom) / 2;
            float off = over - (upper ? top : bottom), ahead = (x - inside) * a.chord;       // metres off the skin, and behind or in front of the wing
            Vector3 moved = to.Point(s, inside + ahead / b.chord, to.Height(s, inside, upper) + off / b.chord);
            moved.x += beyond;
            return moved;
        }
    }
}
