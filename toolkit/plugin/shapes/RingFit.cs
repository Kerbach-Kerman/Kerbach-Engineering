// The fairing under a turret's ring: from the ring's edge down to the skin of whatever part the turret sits on. Plain mathematics, testable without KSP;
// TurretFairing.cs brings the part's meshes. Axes are the turret's: +Y away from the aircraft, the ring's middle at the origin, places round it from +Z over +X.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>Where the fairing meets the skin, at even steps round the ring: metres from the middle, and height (below 0: under the ring).</summary>
    public class RingFit
    {
        public const int Round = 64;
        public const float Above = .25f, Deepest = 1.2f;        // how far over and under the ring to look for the skin
        const float Inside = .004f, Sink = .01f, Steep = 2.2f, Notch = .012f, Seam = .004f;  // the fairing ends this far within the ring's edge; its foot goes this far under the skin; a skin steeper than this is a side, not a place to stand on; how far a place may stand up over the line between its neighbours; how far beside a place to look too, if a look falls between two panes or plates
        public readonly float[] reach = new float[Round], foot = new float[Round];

        static Vector3 Way(float step) { float a = step * 2 * Mathf.PI / Round; return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }

        public override string ToString()
        {
            var text = new List<string>();
            for (int i = 0; i < Round; i++) text.Add(string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###}", reach[i], foot[i]));
            return string.Join(";", text.ToArray());
        }

        /// <summary>Null for no fairing, and for text that makes no sense.</summary>
        public static RingFit Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string[] all = text.Split(';');
            if (all.Length != Round) return null;
            var fit = new RingFit();
            for (int i = 0; i < Round; i++)
            {
                string[] n = all[i].Split(',');
                if (n.Length != 2 || !float.TryParse(n[0], NumberStyles.Float, CultureInfo.InvariantCulture, out fit.reach[i]) || !float.TryParse(n[1], NumberStyles.Float, CultureInfo.InvariantCulture, out fit.foot[i])
                    || !(fit.reach[i] > 0 && fit.reach[i] < 100) || !(Mathf.Abs(fit.foot[i]) < 100)) return null;
            }
            return fit;
        }

        /// <summary>The same as the other one, to within two millimetres?</summary>
        public bool Like(RingFit other)
        {
            if (other == null) return false;
            for (int i = 0; i < Round; i++) if (Mathf.Abs(reach[i] - other.reach[i]) > .002f || Mathf.Abs(foot[i] - other.foot[i]) > .002f) return false;
            return true;
        }

        /// <summary>Fits a ring of this radius to these surfaces. Null if there is no skin under most of it.</summary>
        public static RingFit To(RootSkin skin, float ring)
        {
            if (skin.Count == 0) return null;
            float edge = ring - Inside, step = edge / 24;
            var fit = new RingFit(); var found = new bool[Round]; int many = 0;
            for (int i = 0; i < Round; i++)
            {
                Vector3 way = Way(i); float r = edge, y, inner;
                bool here = Height(skin, way * r, out y);
                for (; r > .3f * edge; r -= step, here = Height(skin, way * r, out y))
                {
                    if (!here) continue;
                    // the outermost place where the skin is no steep side
                    if (y < 0 && (!Height(skin, way * (r - step), out inner) || inner - y > Steep * step)) continue;
                    found[i] = true; fit.reach[i] = r; many++; break;
                }
            }
            if (many < Round * .6f) return null;
            for (int i = 0; i < Round; i++)
                for (int far = 1; !found[i] && far < Round; far++)
                {
                    int a = (i + far) % Round, b = (i + Round - far) % Round;
                    if (found[a] || found[b]) { fit.reach[i] = Mathf.Min(found[a] ? fit.reach[a] : edge, found[b] ? fit.reach[b] : edge); break; }
                }
            // an even line, nowhere further out than what was found there: the least of the neighbours first, then their mean
            const int wide = 3; var least = new float[Round];
            for (int i = 0; i < Round; i++) { least[i] = edge; for (int k = -wide; k <= wide; k++) least[i] = Mathf.Min(least[i], fit.reach[(i + k + Round) % Round]); }
            for (int i = 0; i < Round; i++) { float sum = 0; for (int k = -wide; k <= wide; k++) sum += least[(i + k + Round) % Round]; fit.reach[i] = sum / (2 * wide + 1); }

            var high = new float[Round];
            float last = 0;
            for (int turn = 0; turn < 2; turn++)                // twice round, so that the first ones know their neighbour too
                for (int i = 0; i < Round; i++) { float y; if (Height(skin, Way(i) * fit.reach[i], out y)) last = y; high[i] = last; }
            for (int i = 0; i < Round; i++) fit.foot[i] = high[i];
            for (int i = 0; i < Round; i++)                     // the foot runs straight from point to point: where the skin lies deeper in between, both go further down
            {
                int j = (i + 1) % Round; float y;
                if (!Height(skin, (Way(i) * fit.reach[i] + Way(j) * fit.reach[j]) / 2, out y)) continue;
                float lack = (high[i] + high[j]) / 2 - y, jump = Mathf.Abs(high[i] - high[j]); if (lack <= 0) continue;
                // across the edge of a part the higher one comes down to the other; only what is still missing then lowers both. Lowering both by all of it made spikes on the B-17's nose
                float one = Mathf.Min(2 * lack, jump), both = lack - one / 2;
                fit.foot[i] = Mathf.Min(fit.foot[i], high[i] - both - (high[i] > high[j] ? one : 0)); fit.foot[j] = Mathf.Min(fit.foot[j], high[j] - both - (high[j] > high[i] ? one : 0));
            }
            // no notch: where the foot jumps up for a place or two, it stays down with its neighbours
            for (int turn = 0; turn < Round; turn++)
            {
                bool still = true;
                for (int i = 0; i < Round; i++) { float most = (fit.foot[(i + Round - 1) % Round] + fit.foot[(i + 1) % Round]) / 2 + Notch; if (fit.foot[i] > most + 1e-4f) { fit.foot[i] = most; still = false; } }
                if (still) break;
            }
            for (int i = 0; i < Round; i++) fit.foot[i] = Mathf.Min(0, fit.foot[i] - Sink);
            return fit;
        }

        // the skin's height at a place under (or a little over) the ring
        static bool Height(RootSkin skin, Vector3 at, out float y)
        {
            float share; bool outside;
            y = 0;
            bool met = skin.Meets(at + Vector3.up * Above, at - Vector3.up * Deepest, out share, out outside);
            // the B-17's nose has a seam in its glass exactly in the middle, and a look through it found nothing
            for (int i = 0; i < 4 && !met; i++) { Vector3 p = at + new Vector3(i == 0 ? Seam : i == 1 ? -Seam : 0, 0, i == 2 ? Seam : i == 3 ? -Seam : 0); met = skin.Meets(p + Vector3.up * Above, p - Vector3.up * Deepest, out share, out outside); }
            if (!met) return false;
            y = outside ? Mathf.Lerp(Above, -Deepest, share) : Above;       // from inside: the ring is sunk into the part there
            return true;
        }

        /// <summary>The fairing's outside. strip: where a band of panels lies on the turret's picture (left, lower, right, upper edge); it goes four times round.
        /// Never wider than the ring (User 2026-12-29): straight down where the skin is right below, and a quarter of an ellipse to a narrower foot, which leaves room for the cup under the ring.
        /// floor: closes it at the ring's height, for a turret that has no ring of its own, up to this share of the radius.</summary>
        public MeshData Build(float ring, Vector4 strip, float floor)
        {
            const int rows = 6, quarter = Round / 4;
            float edge = ring - Inside;
            var at = new Vector3[rows + 1, Round]; var far = new float[rows + 1, Round]; float longest = .17f;
            for (int i = 0; i < Round; i++)
            {
                Vector3 way = Way(i), low = way * reach[i] + Vector3.up * foot[i];
                float wide = edge - reach[i], tall = -foot[i];
                for (int s = 0; s <= rows; s++)                 // from the ring down
                {
                    float t = (rows - s) * Mathf.PI / 2 / rows;
                    at[s, i] = s == rows ? low : low + way * (wide * Mathf.Sin(t)) + Vector3.up * (tall * (1 - Mathf.Cos(t)));
                    if (s > 0) far[s, i] = far[s - 1, i] + (at[s, i] - at[s - 1, i]).magnitude;
                }
                longest = Mathf.Max(longest, far[rows, i]);
            }
            var mesh = new MeshData();
            Sheet(mesh, (s, i) => at[s, i], rows, (s, i, k) => new Vector2(Mathf.Lerp(strip.x, strip.z, k / (float)quarter), Mathf.Lerp(strip.w, strip.y, far[s, i] / longest)));
            if (floor <= 0) return mesh;
            // a rim one centimetre high and the floor within it
            var line = new[] { new Vector2(edge, 0), new Vector2(edge - .003f, .006f), new Vector2(edge - .010f, .006f), new Vector2(edge - .010f, 0), new Vector2(edge * floor, 0) };
            float middle = Mathf.Lerp(strip.w, strip.y, .5f), band = (strip.w - strip.y) * .15f;
            for (int e = 0; e + 1 < line.Length; e++)
            {
                Vector2 a = line[e], b = line[e + 1];
                Sheet(mesh, (s, i) => Way(i) * (s == 0 ? b : a).x + Vector3.up * (s == 0 ? b : a).y, 1, (s, i, k) => new Vector2(Mathf.Lerp(strip.x, strip.z, k / (float)quarter), middle + (s == 0 ? band : -band)));
            }
            return mesh;
        }

        /// <summary>The Sperry ball's skirt: it lies on the fairing's floor, turns with the turret and rises to the ball, so that no gap stands open round it. Its inner edge goes
        /// round everything that swings through there: the ball between its flat sides, and ahead the frame of the round window. Axes of the yaw transform, +Z ahead.</summary>
        public static MeshData Skirt(Vector4 strip)
        {
            const int rows = 5, quarter = Round / 4, n = Round * 2;
            const float outer = .622f, low = .012f, high = .040f, ball = .563f, flat = .430f, frame = .228f, furthest = .616f;      // the guns' cheeks pass at .05
            System.Func<int, float> inner = i =>
            {
                float a = i * 2 * Mathf.PI / n, x = Mathf.Abs(Mathf.Sin(a)), z = Mathf.Cos(a);
                float r = Mathf.Min(ball, flat / Mathf.Max(x, 1e-4f));
                if (z > 0) r = Mathf.Max(r, Mathf.Min(furthest, frame / Mathf.Max(x, 1e-4f)));
                return r;
            };
            var mesh = new MeshData();
            System.Func<int, int, Vector3> at = (s, i) =>
            {
                float t = (rows - s) / (float)rows, r = inner(i % n), a = i * 2 * Mathf.PI / n, close = Mathf.Clamp01((outer - r) / .05f);
                // up quickly from the edge, then level
                float y = low + (high - low) * close * Mathf.Sin(Mathf.Min(1, t * (outer - r) / .055f) * Mathf.PI / 2);
                return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Mathf.Lerp(outer, r, t) + Vector3.up * y;
            };
            Sheet(mesh, at, rows, (s, i, k) => new Vector2(Mathf.Lerp(strip.x, strip.z, k / (float)(quarter * 2)), Mathf.Lerp(strip.y, strip.w, .15f + .7f * (rows - s) / rows)), n);
            // edges: down to the floor outside and inside
            float v = Mathf.Lerp(strip.y, strip.w, .5f);
            System.Func<int, int, int, Vector2> plain = (s, i, k) => new Vector2(Mathf.Lerp(strip.x, strip.z, k / (float)(quarter * 2)), v + s * .004f);
            Sheet(mesh, (s, i) => s == 0 ? at(rows, i) : new Vector3(at(rows, i).x, .001f, at(rows, i).z), 1, plain, n);
            Sheet(mesh, (s, i) => s == 1 ? at(0, i) : new Vector3(at(0, i).x, .001f, at(0, i).z), 1, plain, n);
            return mesh;
        }

        // a sheet of rows round the ring; row 0 is the upper or inner one. Its outside is where the rows run down or out. Four separate quarters, because the picture starts anew at each: uv gets the row, the place round and the place in the quarter
        static void Sheet(MeshData mesh, System.Func<int, int, Vector3> at, int rows, System.Func<int, int, int, Vector2> uv, int round = Round)
        {
            int quarter = round / 4;
            var normal = new Vector3[rows + 1, round];
            for (int s = 0; s < rows; s++)
                for (int i = 0; i < round; i++)
                {
                    int j = (i + 1) % round;
                    Vector3 a = at(s, i), b = at(s, j), c = at(s + 1, j), d = at(s + 1, i), n = Vector3.Cross(c - a, b - a) + Vector3.Cross(d - a, c - a);
                    normal[s, i] += n; normal[s, j] += n; normal[s + 1, i] += n; normal[s + 1, j] += n;
                }
            for (int q = 0; q < 4; q++)
            {
                int first = mesh.vertices.Count;
                for (int s = 0; s <= rows; s++)
                    for (int k = 0; k <= quarter; k++)
                    {
                        int i = (q * quarter + k) % round; float a = i * 2 * Mathf.PI / round;
                        Vector3 out_ = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)), n = normal[s, i].sqrMagnitude > 1e-9f ? normal[s, i].normalized : out_;
                        mesh.Vertex(at(s, i), n, new Vector3(out_.z, 0, -out_.x), Vector3.Cross(n, new Vector3(out_.z, 0, -out_.x)), uv(s, i, k));
                    }
                for (int s = 0; s < rows; s++)
                    for (int k = 0; k < quarter; k++)
                    {
                        int a = first + s * (quarter + 1) + k, d = a + quarter + 1;
                        mesh.Triangle(a, d + 1, a + 1); mesh.Triangle(a, d, d + 1);
                    }
            }
        }
    }
}
