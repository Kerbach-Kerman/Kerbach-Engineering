// The section of a wing: an upper and a lower line drawn through nodes, from the nose (0, 0) to the tail (1, y), in shares of the chord. Plain
// mathematics, free of calls into the running game. The lines run as curves over the square root of the distance from the nose, in which the round
// nose of an airfoil is an ordinary smooth piece, so a few nodes a side are enough. Between two sharp nodes the line is straight.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    public class Airfoil
    {
        public const int MaxNodes = 14;                         // on each side, nose and tail included
        public const float MostHigh = .5f, Apart = .004f;       // how far a node may stand off the chord; how near two nodes of a side may be

        public class Side
        {
            public List<Vector2> nodes = new List<Vector2>();
            public List<bool> sharp = new List<bool>();
            float[] slope;                                      // at each node by the root of the distance; worked out when first needed

            public Side Add(float x, float y, bool corner = false) { nodes.Add(new Vector2(x, y)); sharp.Add(corner); slope = null; return this; }
            public void Changed() { slope = null; }
            public Side Clone() { return new Side { nodes = new List<Vector2>(nodes), sharp = new List<bool>(sharp) }; }

            // the smoothest curve through the nodes (its bend runs on through each); every sharp node ends one curve and starts the next
            float[] Slopes
            {
                get
                {
                    if (slope != null && slope.Length == 2 * nodes.Count) return slope;
                    int n = nodes.Count;
                    slope = new float[2 * n];                   // before and after each node
                    for (int from = 0; from < n - 1; )
                    {
                        int to = from + 1;
                        while (to < n - 1 && !sharp[to]) to++;
                        Curve(from, to);
                        from = to;
                    }
                    return slope;
                }
            }

            void Curve(int from, int to)
            {
                int n = to - from;                              // pieces
                var h = new double[n]; var rise = new double[n];
                for (int i = 0; i < n; i++)
                {
                    h[i] = Mathf.Sqrt(nodes[from + i + 1].x) - Mathf.Sqrt(nodes[from + i].x);
                    rise[i] = (nodes[from + i + 1].y - nodes[from + i].y) / h[i];
                }
                var m = new double[n + 1];
                if (n == 1) { m[0] = m[1] = rise[0]; }
                else
                {
                    // the tail end is left free to bend as the last nodes ask (third derivative runs on), and so is the nose
                    var a = new double[n + 1]; var b = new double[n + 1]; var c = new double[n + 1]; var d = new double[n + 1];
                    b[0] = h[1]; c[0] = h[0] + h[1];
                    d[0] = ((h[0] + 2 * c[0]) * h[1] * rise[0] + h[0] * h[0] * rise[1]) / c[0];
                    for (int i = 1; i < n; i++) { a[i] = h[i]; b[i] = 2 * (h[i - 1] + h[i]); c[i] = h[i - 1]; d[i] = 3 * (h[i] * rise[i - 1] + h[i - 1] * rise[i]); }
                    a[n] = h[n - 1] + h[n - 2]; b[n] = h[n - 2];
                    d[n] = (h[n - 1] * h[n - 1] * rise[n - 2] + (2 * a[n] + h[n - 1]) * h[n - 2] * rise[n - 1]) / a[n];
                    if (n == 2)                                 // two pieces: one parabola through the three nodes
                    {
                        double bend = (rise[1] - rise[0]) / (h[0] + h[1]);
                        m[0] = rise[0] - bend * h[0]; m[1] = rise[0] + bend * h[0]; m[2] = rise[1] + bend * h[1];
                    }
                    else
                    {
                        if (from == 0 && sharp[0]) { b[0] = 1; c[0] = 0; d[0] = 0; }        // a wedge: leaves the nose in a straight line
                        for (int i = 1; i <= n; i++) { double f = a[i] / b[i - 1]; b[i] -= f * c[i - 1]; d[i] -= f * d[i - 1]; }
                        m[n] = d[n] / b[n];
                        for (int i = n - 1; i >= 0; i--) m[i] = (d[i] - c[i] * m[i + 1]) / b[i];
                    }
                }
                for (int i = 0; i <= n; i++)
                {
                    if (i > 0) slope[2 * (from + i)] = (float)m[i];
                    if (i < n) slope[2 * (from + i) + 1] = (float)m[i];
                }
            }

            public float At(float x)
            {
                x = Mathf.Clamp01(x);
                int i = 0;
                while (i < nodes.Count - 2 && x > nodes[i + 1].x) i++;
                Vector2 a = nodes[i], b = nodes[i + 1];
                if (sharp[i] && sharp[i + 1]) return a.y + (b.y - a.y) * (x - a.x) / (b.x - a.x);
                float from = Mathf.Sqrt(a.x), h = Mathf.Sqrt(b.x) - from, t = (Mathf.Sqrt(x) - from) / h, u = 1 - t;
                float[] m = Slopes;
                return a.y * u * u * (1 + 2 * t) + b.y * t * t * (3 - 2 * t) + h * (m[2 * i + 1] * t * u * u - m[2 * i + 2] * t * t * u);
            }
        }

        public string name = "";
        public Side top = new Side(), bottom = new Side();

        public Airfoil Clone() { return new Airfoil { name = name, top = top.Clone(), bottom = bottom.Clone() }; }
        public bool SharpNose { get { return top.sharp[0]; } }

        /// <summary>Upper and lower height at a place along the chord. Where the drawn lines cross, both take the middle.</summary>
        public void At(float x, out float up, out float down)
        {
            up = top.At(x); down = bottom.At(x);
            if (down > up) up = down = (up + down) / 2;
        }

        public float Thickness
        {
            get
            {
                float most = 0, up, down;
                for (int i = 1; i < 60; i++) { At(i / 60f * i / 60f, out up, out down); most = Mathf.Max(most, up - down); }
                foreach (Side side in new[] { top, bottom }) foreach (Vector2 node in side.nodes) { At(node.x, out up, out down); most = Mathf.Max(most, up - down); }
                return most;
            }
        }

        public bool Crosses
        {
            get { for (int i = 1; i < 60; i++) { float x = i / 60f; if (bottom.At(x) > top.At(x) + .0005f) return true; } return false; }
        }

        /// <summary>The same section with some nodes at other places. which: 2 x the node's number, + 1 on the lower side. The nose stays, the tail moves only
        /// up and down, and no node passes the one before or after it.</summary>
        public Airfoil Moved(IList<int> which, IList<Vector2> to)
        {
            Airfoil o = Clone();
            for (int below = 0; below < 2; below++)
            {
                Side side = below == 0 ? o.top : o.bottom;
                int n = side.nodes.Count;
                var moved = new bool[n];
                for (int k = 0; k < which.Count; k++)
                {
                    int i = which[k] / 2;
                    if (which[k] % 2 != below || i <= 0 || i >= n) continue;
                    moved[i] = true;
                    side.nodes[i] = new Vector2(i == n - 1 ? 1 : to[k].x, Mathf.Clamp(to[k].y, -MostHigh, MostHigh));
                }
                for (int i = n - 2; i > 0; i--) if (moved[i]) side.nodes[i] = new Vector2(Mathf.Min(side.nodes[i].x, side.nodes[i + 1].x - 2 * Apart), side.nodes[i].y);
                for (int i = 1; i < n - 1; i++) if (moved[i]) side.nodes[i] = new Vector2(Mathf.Max(side.nodes[i].x, side.nodes[i - 1].x + 2 * Apart), side.nodes[i].y);
                side.Changed();
            }
            // the tail's upper side stays above its lower one: the one that was moved gives way
            int a = o.top.nodes.Count - 1, b = o.bottom.nodes.Count - 1;
            if (o.top.nodes[a].y < o.bottom.nodes[b].y)
            {
                if (which.Contains(2 * a)) o.top.nodes[a] = new Vector2(1, o.bottom.nodes[b].y); else o.bottom.nodes[b] = new Vector2(1, o.top.nodes[a].y);
            }
            return o;
        }

        /// <summary>The same section made thicker or thinner: the middle line stays.</summary>
        public Airfoil Scaled(float thickness)
        {
            float most = Thickness;
            var o = Clone();
            if (most < 1e-4f || Mathf.Abs(thickness - most) < 1e-5f) return o;
            foreach (Side side in new[] { o.top, o.bottom })
                for (int i = 1; i < side.nodes.Count; i++)
                {
                    float up, down, x = side.nodes[i].x;
                    At(x, out up, out down);
                    float line = (up + down) / 2;
                    side.nodes[i] = new Vector2(x, Mathf.Clamp(line + (side.nodes[i].y - line) * thickness / most, -MostHigh, MostHigh));
                }
            foreach (Side side in new[] { o.top, o.bottom }) side.Changed();
            return o;
        }

        /// <summary>The same section upside down, as for a tailplane that has to push down.</summary>
        public Airfoil TurnedOver()
        {
            var o = new Airfoil { name = name.EndsWith(" turned over") ? name.Substring(0, name.Length - 12) : name + " turned over", top = bottom.Clone(), bottom = top.Clone() };
            foreach (Side side in new[] { o.top, o.bottom }) for (int i = 0; i < side.nodes.Count; i++) side.nodes[i] = new Vector2(side.nodes[i].x, -side.nodes[i].y);
            return o;
        }

        // ---- as text: name:x,y,1 x,y ...:x,y ...   (1 = sharp)

        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        static string Text(Side side)
        {
            var parts = new List<string>();
            for (int i = 0; i < side.nodes.Count; i++) parts.Add(side.nodes[i].x.ToString("0.####", Plain) + "," + side.nodes[i].y.ToString("0.#####", Plain) + (side.sharp[i] ? ",1" : ""));
            return string.Join(" ", parts.ToArray());
        }

        public override string ToString() { return Clean(name) + ":" + Text(top) + ":" + Text(bottom); }

        /// <summary>A name without the signs that part the pieces of the saved text.</summary>
        public static string Clean(string name)
        {
            var kept = new System.Text.StringBuilder();
            foreach (char c in name) if (char.IsLetterOrDigit(c) || " .-_()+'".IndexOf(c) >= 0) kept.Append(c);
            string text = kept.ToString().Trim();
            return text.Length > 40 ? text.Substring(0, 40).Trim() : text;
        }

        /// <summary>Null if the text is no airfoil.</summary>
        public static Airfoil Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] parts = text.Split(':');
            if (parts.Length != 3) return null;
            Side top = Read(parts[1]), bottom = Read(parts[2]);
            if (top == null || bottom == null) return null;
            bottom.sharp[0] = top.sharp[0];
            return new Airfoil { name = parts[0], top = top, bottom = bottom };
        }

        static Side Read(string text)
        {
            var side = new Side();
            foreach (string node in text.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                string[] n = node.Split(',');
                float x, y;
                if (n.Length < 2 || !float.TryParse(n[0], NumberStyles.Float, Plain, out x) || !float.TryParse(n[1], NumberStyles.Float, Plain, out y)) return null;
                if (float.IsNaN(x + y) || float.IsInfinity(x + y) || side.nodes.Count >= MaxNodes) return null;
                if (side.nodes.Count > 0 && x < side.nodes[side.nodes.Count - 1].x + Apart * .5f) return null;
                side.Add(x, Mathf.Clamp(y, -MostHigh, MostHigh), n.Length > 2 && n[2] == "1");
            }
            if (side.nodes.Count < 2 || side.nodes[0].x != 0 || Mathf.Abs(side.nodes[side.nodes.Count - 1].x - 1) > 1e-4f) return null;
            side.nodes[0] = Vector2.zero;
            return side;
        }

        // ---- made from numbers

        static readonly float[] Places = { 0, .008f, .035f, .1f, .2f, .33f, .5f, .7f, .87f, 1 };

        // through a line of many points from nose to tail
        static Side Through(List<Vector2> line)
        {
            var side = new Side();
            foreach (float x in Places)
            {
                if (x == 0) { side.Add(0, 0); continue; }
                int i = 0;
                while (i < line.Count - 2 && line[i + 1].x < x) i++;
                // straight over the root of the distance, so that the round nose is not cut off between two points
                float a = Mathf.Sqrt(Mathf.Max(0, line[i].x)), b = Mathf.Sqrt(Mathf.Max(0, line[i + 1].x)), t = b > a ? Mathf.Clamp01((Mathf.Sqrt(x) - a) / (b - a)) : 1;
                side.Add(x, Mathf.Clamp(line[i].y + (line[i + 1].y - line[i].y) * t, -MostHigh, MostHigh));
            }
            return side;
        }

        /// <summary>The airfoil of a NACA number: four digits (2412), or five with a plain camber line (23015). The thickness may have a point (2209.4).
        /// Null if there is no formula for it.</summary>
        public static Airfoil Naca(string number)
        {
            number = number.Trim().ToUpperInvariant().Replace("NACA", "").Trim().Replace(',', '.');
            string whole = number.Split('.')[0];
            float thick;
            if (whole.Length != 4 && whole.Length != 5) return null;
            foreach (char c in whole) if (c < '0' || c > '9') return null;
            if (!float.TryParse(number.Substring(whole.Length - 2), NumberStyles.AllowDecimalPoint, Plain, out thick) || thick < 1 || thick > 40) return null;
            thick /= 100;
            System.Func<float, Vector2> camber;                 // height and slope of the middle line
            if (whole.Length == 4)
            {
                float m = (whole[0] - '0') / 100f, p = (whole[1] - '0') / 10f;
                if (m > 0 && p == 0) return null;
                camber = x => m == 0 ? Vector2.zero : x < p ? new Vector2(m / (p * p) * (2 * p * x - x * x), 2 * m / (p * p) * (p - x))
                    : new Vector2(m / ((1 - p) * (1 - p)) * (1 - 2 * p + 2 * p * x - x * x), 2 * m / ((1 - p) * (1 - p)) * (p - x));
            }
            else
            {
                int which = whole[1] - '1';
                if (whole[2] != '0' || which < 0 || which > 4 || whole[0] == '0') return null;
                float r = new[] { .058f, .126f, .2025f, .29f, .391f }[which], k = new[] { 361.4f, 51.64f, 15.957f, 6.643f, 3.23f }[which] * (whole[0] - '0') / 2f;
                camber = x => x < r ? new Vector2(k / 6 * (x * x * x - 3 * r * x * x + r * r * (3 - r) * x), k / 6 * (3 * x * x - 6 * r * x + r * r * (3 - r)))
                    : new Vector2(k * r * r * r / 6 * (1 - x), -k * r * r * r / 6);
            }
            var up = new List<Vector2>(); var down = new List<Vector2>();
            for (int i = 0; i <= 300; i++)
            {
                float s = i / 300f, x = s * s;
                // the published thickness, with the last figure changed so that the tail closes
                float t = 5 * thick * (.2969f * s - .126f * x - .3516f * x * x + .2843f * x * x * x - .1036f * x * x * x * x);
                Vector2 c = camber(x);
                float lean = Mathf.Atan(c.y);
                up.Add(new Vector2(x - t * Mathf.Sin(lean), c.x + t * Mathf.Cos(lean)));
                down.Add(new Vector2(x + t * Mathf.Sin(lean), c.x - t * Mathf.Cos(lean)));
            }
            return new Airfoil { name = "NACA " + number, top = Through(up), bottom = Through(down) };
        }

        /// <summary>An airfoil from the text of a coordinate file (.dat), in either usual order: once round from the tail, or first the upper and
        /// then the lower line from the nose. Null if it can't be read; the file's first line is its name.</summary>
        public static Airfoil FromFile(string text, string fallback)
        {
            var points = new List<Vector2>();
            string title = "";
            bool counts = false;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string[] n = line.Split(new[] { ' ', '\t', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries);
                float x, y;
                if (n.Length >= 2 && float.TryParse(n[0], NumberStyles.Float, Plain, out x) && float.TryParse(n[1], NumberStyles.Float, Plain, out y) && !float.IsNaN(x + y) && Mathf.Abs(x) < 1e4f && Mathf.Abs(y) < 1e4f)
                {
                    // "17. 17." before the points of the second order: how many there are on each side
                    if (points.Count == 0 && !counts && x > 2 && y > 2 && x == Mathf.Round(x) && y == Mathf.Round(y) && x < 1000) counts = true;
                    else points.Add(new Vector2(x, y));
                }
                else if (points.Count == 0 && title == "") title = line;
            }
            if (points.Count < 7 || points.Count > 5000) return null;
            var a = new List<Vector2>(); var b = new List<Vector2>();
            int nose = 0;
            for (int i = 1; i < points.Count; i++) if (points[i].x < points[nose].x) nose = i;
            float far = float.MinValue;
            foreach (Vector2 p in points) far = Mathf.Max(far, p.x);
            float chord = far - points[nose].x;
            if (chord <= 0) return null;
            int second = -1;                                    // two lines from the nose: where the line jumps back
            if (points[0].x - points[nose].x < .02f * chord)
                for (int i = 1; i < points.Count; i++) if (points[i - 1].x - points[i].x > .5f * chord) { second = i; break; }
            if (second > 0) { a.AddRange(points.GetRange(0, second)); b.AddRange(points.GetRange(second, points.Count - second)); }
            else { a.AddRange(points.GetRange(0, nose + 1)); a.Reverse(); b.AddRange(points.GetRange(nose, points.Count - nose)); }
            if (a.Count < 3 || b.Count < 3) return null;
            Vector2 at = second > 0 ? (a[0].x <= b[0].x ? a[0] : b[0]) : points[nose];
            foreach (List<Vector2> line in new[] { a, b })
            {
                for (int i = 0; i < line.Count; i++) line[i] = (line[i] - at) / chord;
                if (line[0].x > 1e-5f) line.Insert(0, Vector2.zero);
                for (int i = 1; i < line.Count; i++) if (line[i].x < line[i - 1].x - .002f) return null;       // goes back and forth: no airfoil
                if (line[line.Count - 1].x < .97f) return null;
            }
            float high = 0;
            for (int i = 0; i < a.Count; i++) high += a[i].y;
            for (int i = 0; i < b.Count; i++) high -= b[i].y;
            string name = Clean(title);
            var found = new Airfoil { name = name != "" ? name : Clean(fallback), top = Through(high >= 0 ? a : b), bottom = Through(high >= 0 ? b : a) };
            return found.Thickness < .005f ? null : found;
        }
    }
}
