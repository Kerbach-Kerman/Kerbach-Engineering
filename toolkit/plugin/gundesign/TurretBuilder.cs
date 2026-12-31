// The mounts of a designed gun: open ring, ball mount, dome turret, ball turret, built round the guns (GunBuilder.Loose) from the design's ring size.
// Axes are the turret's own, as BDArmory turns it: X = right, Y = away from the aircraft, Z = straight ahead. "Left" is where the guns move to when the gunner sits beside them.
// The shells wear the finished domes' picture kerbach_domes.png (places: RECT_D in dome_turrets.py), so every paint of those turrets fits. Windows and slots are real openings:
// a shell is a grid whose lines follow the windows, the slots' edges are cut into it with planes, and Kind() says of every place whether it is skin, glass or open.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>What a mount is made of. Shell and Glass turn, and tilt too where shellTilts; Ring only turns; Guns turn and tilt about Pivot.</summary>
    public class TurretModel
    {
        public PartMesh ring, shell, glass, guns; public bool shellTilts, sideways;            // sideways: it aims out of its foot (ball mount)
        public int slides, slid;        // guns: these corners are the barrels, which run back at a shot
        public Vector3 pivot, eyes, mate; public float spot, least, most, yaw;                    // spot: radius that a fairing must end at, 0 = none; aim in degrees; eyes: the gunner's, from the ring's middle (dome) or the pivot (ball); mate: the loader's, zero = none
        public List<Vector3> muzzles, ejects;
        /// <summary>Corners of the closed shapes for collisions; which = 0 ring, 1 shell, 2 guns.</summary>
        public List<KeyValuePair<int, Vector3[]>> hulls = new List<KeyValuePair<int, Vector3[]>>();
        /// <summary>For KerbachCrew.dll: transform, side (+ left), up, ahead | up, ahead on top of an aircraft | side, up, ahead, lean, legs under a belly. Empty = nobody inside; after a ; the loader's.</summary>
        public string crew = "";
        /// <summary>An open ring's gunner sits upright however the ring is mounted: how his seat is turned, against the frame that turns with the guns or, in a ring on the aircraft's side, against its foot (seatStands), because there it doesn't turn with them.</summary>
        public Quaternion seat = Quaternion.identity; public bool seatStands;
    }

    /// <summary>How a gun ring is mounted, seen from its aircraft.</summary>
    public enum RingOn { Top, Side, Belly }

    /// <summary>The measures of a mount, m. The drawing in the window and the model both use them.</summary>
    public class TurretShape
    {
        public float R, H, roof, left, back, P, slot, half, ahead, above, low, stack, cheek, wall, seat, port; public float fit = 1, look; public Vector3 eyes, hung, mate; public bool glazed, bulky; public float bore;       // fit: how much shorter than real the receivers are drawn, so that they stay inside a tight ball or dome (User, 2026-12-31: no big gun mounts on the skin); seat: how far the gunner sits to the right of the middle; port: radius of a ball's round window, before his face; eyes: the gunner's, from the middle of the ring; hung: the same under a belly, where his head points towards the aircraft; mate: the loader's
        public TurretShape(GunDesign d) : this(d, RingOn.Top) { }        // the test plugin makes one with the design alone
        public TurretShape(GunDesign d, RingOn on)
        {
            float k = d.Scale, top0 = d.Body.top * k, top = top0 + (d.feed == "drum" ? d.DrumHigh * .92f : d.Atop), under = -d.Body.under * k, wide = d.HalfWidth, body = (d.Body.rear - d.Body.front) * k, half = d.Reach;
            stack = (d.ny - 1) * d.gy / 2; above = stack + top; low = stack + under; bool between = d.Astride; glazed = d.Closed && d.inside;
            R = d.mount == "sock" ? d.Need("sock") / 2 : d.ring / 2; float way = d.Sits == "right" ? -1 : 1; left = d.Closed && d.inside && !between && !d.Loader ? way * GunDesign.Person / 2 : 0; seat = d.Closed && d.inside && !between ? way * (GunDesign.Person + d.Wide) / 2 - left : 0;
            float barrel = d.JacketRadius;
            if (d.mount == "sock") { H = .36f * R; P = d.Front + .25f * R; slot = barrel; return; }
            if (d.mount == "ring") { back = body * .42f; P = d.Length - back; ahead = R * .62f; H = .20f + low; half = d.Wide / 2;
                // the whole kerbal sits above the aircraft's skin, his legs behind a low wall (User, 2026-12-31): eyes 57 cm above his feet
                if (d.inside) { wall = .26f; H = Mathf.Max(.50f, wall + .05f + low); eyes = new Vector3(0, Sits, Mathf.Clamp(ahead - back - .24f, -(R - .25f), 0)); }
                // under a belly his seat hangs from the ring, his head just below the wall
                if (d.inside && on == RingOn.Belly) eyes.y = .30f;
                // on a side he sits in the middle with his back to the aircraft, and the guns go round him: they stand further out, their arms near the rim
                if (d.inside && on == RingOn.Side) { eyes = new Vector3(0, .31f, 0); H = Mathf.Max(H, .58f + low); ahead = R - .07f; }
                return; }
            // the loader: across the guns from the gunner, or behind him
            if (d.Loader) mate = between ? new Vector3(0, 0, -Mathf.Min(.56f, R - .27f)) : new Vector3(-seat, 0, 0);
            float far = Mathf.Abs(left) + half, reach = d.mount == "ball" ? .90f : .86f;
            float thin = d.Big ? 0 : (d.Body.neck - d.Body.front) * k, across = far * far + (d.mount == "ball" ? Mathf.Pow(Mathf.Max(above, low), 2) : 0), deep = Mathf.Sqrt(Mathf.Max(.0004f, reach * reach * R * R - across)), whole = body, front = 0;
            // the receivers' wide part must end below the skin, "most" ahead of the pivot; what is too long for that is drawn shorter
            Action<float> place = most =>
            {
                fit = Mathf.Clamp((deep + most) / (whole - thin), Shortest, 1); body = whole * fit;
                back = Mathf.Clamp(Mathf.Max(body * .5f, body - thin * fit - most), .02f, Mathf.Max(.02f, deep)); P = d.Front + body - back;
                // short guns in a wide turret stand further forward, so that they never fire inside it
                if (P < R + .10f) { P = R + .10f; back = d.Front + body - P; }
                front = body - back - thin * fit;               // the front end of that wide part, ahead of the pivot
            };
            // a drum stands further back than that front end, so only the receiver itself counts there
            float edge = Mathf.Abs(left) + d.Place(d.nx - 1) + wide, under0 = Mathf.Sqrt(Mathf.Max(.0004f, Mathf.Pow(R - .025f, 2) - edge * edge - (d.mount == "ball" ? Mathf.Pow(stack + Mathf.Max(top0, under), 2) : 0))); place(under0);
            if (d.mount == "dome")
            {
                float corner = Mathf.Sqrt(back * back + far * far) / R; H = .06f + R * .09f + stack + Mathf.Max(barrel + .015f, front > Mathf.Sqrt(Mathf.Max(0, R * R - far * far)) - .03f ? under + .01f : 0);
                roof = Mathf.Max(H + above + .05f, (H + above + back * .1f + .03f) / Bow(Mathf.Min(corner, .96f)), d.inside ? Mathf.Max(H + .30f, Mathf.Min(.75f, .37f / (Mathf.Max(.5f, Bow(Mathf.Min(.95f, (Mathf.Abs(seat) + .10f) / R))) - Sill))) : 0);        // the gunner looks out over the sill (User, 2026-12-31: he needs to be able to aim)
                // aimed up they pass under the roof
                float inside = Mathf.Min(roof - H - stack, Mathf.Sqrt(Mathf.Max(0, R * R - far * far))) - .02f, upright = Mathf.Sqrt(Mathf.Max(0, inside * inside - Mathf.Pow(above - stack, 2))); if (front > upright) place(upright);
                bool thick = front > upright + .001f; if (front + thin * fit > inside) barrel = Mathf.Max(barrel, d.Big ? 0 : d.Body.slim * k);
                slot = (thick ? d.feed == "drum" ? Mathf.Max(wide, d.DrumWide / 2) : wide : barrel) + .012f;
            }
            else
            {
                float surface = Mathf.Sqrt(Mathf.Max(.01f, R * R - far * far)); if (front + thin * fit > surface - .03f) barrel = Mathf.Max(barrel, d.Big ? 0 : d.Body.slim * k); bulky = front > under0 + .001f; cheek = bulky ? new Vector2(wide, Mathf.Max(top0, under)).magnitude + .008f : barrel + .014f; bore = barrel;
                this.half = Mathf.Clamp(Mathf.Max(far + .015f, .733f * R, d.Loader && !between ? half + GunDesign.Person * .9f : 0), .3f * R, .96f * R); H = Mathf.Max(.215f * R, stack + cheek + .05f); ahead = Mathf.Max(surface, front) + .035f;
                // with a gunner it stands so high that all of him is above the aircraft's skin
                if (d.inside) { H = Mathf.Max(H, .36f); eyes = new Vector3(seat, H + Mathf.Clamp(Sits - H, 0, .97f * R - .25f), -.05f); hung = new Vector3(seat, H - Mathf.Clamp(H - .25f, .03f, .15f), -.05f); mate.y = eyes.y; mate.z -= .05f;
                    // the window stands before his eyes, as large as the guns beside it leave room for
                    float up = on == RingOn.Belly ? hung.y - H : eyes.y - H, near = 9; for (int i = 0; i < d.nx; i++) for (int j = 0; j < d.ny; j++) near = Mathf.Min(near, new Vector2(-left + d.Place(i) - seat, -stack + j * d.gy - up).magnitude);
                    port = Mathf.Max(.10f, Mathf.Min(Mathf.Min(.36f * R, .94f * R - new Vector2(seat, up).magnitude), Mathf.Min((this.half - Mathf.Abs(seat)) / .9f - .02f, near - cheek - .050f))); look = up; }
            }
        }
        /// <summary>How high above the pivot the eyes of a kerbal in a dome are, at a place beside or behind the guns: as high as the roof lets him, at most 10 cm or 7 cm over the windows' sill.</summary>
        public float Under(float x, float z) { return Mathf.Max(.03f, Mathf.Min(Mathf.Max(H + .10f, Sill * roof + .07f), roof * Bow(Mathf.Min(.95f, (new Vector2(x, z).magnitude + .10f) / R)) - .30f)); }
        /// <summary>No receiver is drawn shorter than this share of its real length.</summary>
        public const float Shortest = .6f;
        /// <summary>From a seated kerbal's feet to his eyes, and a finger's width.</summary>
        public const float Sits = .58f;
        /// <summary>Lower edge of a dome's windows, as a share of its height.</summary>
        public const float Sill = .36f;
        /// <summary>Height of the dome, as a share of its roof's, at a share of its radius.</summary>
        public static float Bow(float r) { return Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Clamp01(r), 3.3f)), 1 / 3.3f); }
    }

    public class TurretBuilder
    {
        const float Deep = .016f, Set = .005f, Rim = .030f, Cup = .170f;            // as the finished turrets: thickness of the skin, glass below it, ring wider than the dome, cup under it
        const float Wide = 4096, High = 2048;
        static readonly Dictionary<string, float[]> Places = new Dictionary<string, float[]> { { "collar", new[] { 12f, 1892, 1800, 140 } }, { "plain", new[] { 1840f, 1892, 140, 140 } }, { "metal", new[] { 2000f, 1892, 140, 140 } }, { "dark", new[] { 2160f, 1892, 140, 140 } },
            { "trim", new[] { 2320f, 1892, 140, 140 } }, { "deck", new[] { 2492f, 1880, 160, 160 } }, { "lining", new[] { 2496f, 12, 60, 60 } } };
        readonly GunDesign d; readonly TurretShape s; readonly TurretModel m = new TurretModel();
        readonly MeshKit ring = new MeshKit(), shell = new MeshKit(), glass = new MeshKit();

        readonly RingOn on; readonly float lean;
        TurretBuilder(GunDesign d, RingOn on, float lean) { this.d = d; this.on = on; this.lean = lean; s = new TurretShape(d, on); }

        // ---- faces
        static Vector2 At(string place, float u, float v) { if (place == "iron2") { float[] g = GunArt.At["iron"]; return new Vector2((g[0] + (.08f + .84f * u) * g[2]) / GunArt.Size, 1 - (g[1] + (.08f + .84f * v) * g[3]) / GunArt.Size); } float[] r = Places[place]; return new Vector2((r[0] + Mathf.Clamp01(u) * r[2]) / Wide, 1 - (r[1] + Mathf.Clamp01(v) * r[3]) / High); }
        static float Fold(float f) { f = Mathf.Repeat(f, 2); return f > 1 ? 2 - f : f; }

        static void Put(MeshKit kit, Vector3[] p, Vector2[] t, Vector3 outwards)
        {
            var q = p.Select(v => new Vector3(-v.x, v.y, v.z)).ToArray(); t = (Vector2[])t.Clone(); Vector3 n = Vector3.zero; for (int i = 1; i < q.Length - 1; i++) n += Vector3.Cross(q[i] - q[0], q[i + 1] - q[0]);
            if (n.sqrMagnitude < 1e-16f) return;
            if (Vector3.Dot(n, new Vector3(-outwards.x, outwards.y, outwards.z)) < 0) { Array.Reverse(q); Array.Reverse(t); }
            kit.Face(q, t);
        }
        /// <summary>On a plain color. The corners get places round the middle of it, so that no face is without an area on the picture.</summary>
        static void Plain(MeshKit kit, string color, Vector3 outwards, params Vector3[] p)
        {
            var t = new Vector2[p.Length]; for (int i = 0; i < p.Length; i++) { float a = 2 * Mathf.PI * (i + .5f) / p.Length; t[i] = At(color, .5f + .08f * Mathf.Cos(a), .5f + .08f * Mathf.Sin(a)); }
            Put(kit, p, t, outwards);
        }
        static PartMesh Ready(MeshKit kit)
        {
            PartMesh r = kit.Ready(0, false, 38); Func<Vector3, Vector3> f = v => new Vector3(v.x, -v.z, v.y);
            for (int i = 0; i < r.vertices.Count; i++) { r.vertices[i] = f(r.vertices[i]); r.normals[i] = f(r.normals[i]); }
            return r;
        }
        static void Box(MeshKit kit, string color, Vector3 a, Vector3 b)
        {
            for (int k = 0; k < 3; k++) for (int e = 0; e < 2; e++)
                {
                    int i = (k + 1) % 3, j = (k + 2) % 3; var p = new Vector3[4];
                    for (int c = 0; c < 4; c++) { Vector3 v = Vector3.zero; v[k] = e == 0 ? a[k] : b[k]; v[i] = c == 0 || c == 3 ? a[i] : b[i]; v[j] = c < 2 ? a[j] : b[j]; p[c] = v; }
                    Vector3 o = Vector3.zero; o[k] = e == 0 ? Mathf.Sign(a[k] - b[k]) : Mathf.Sign(b[k] - a[k]); Plain(kit, color, o, p);
                }
        }
        /// <summary>A flat bar between two places. across: its wide side.</summary>
        static void Strut(MeshKit kit, string color, Vector3 a, Vector3 b, Vector3 across, float w, float h)
        {
            Vector3 way = (b - a).normalized, x = across.normalized, y = Vector3.Cross(way, x).normalized; var c = new[] { x * w + y * h, y * h - x * w, x * -w - y * h, x * w - y * h };
            for (int i = 0; i < 4; i++) Plain(kit, color, c[i] + c[(i + 1) % 4], a + c[i], b + c[i], b + c[(i + 1) % 4], a + c[(i + 1) % 4]);
            Plain(kit, color, -way, c.Select(v => a + v).ToArray()); Plain(kit, color, way, c.Select(v => b + v).ToArray());
        }
        /// <summary>Round an axis through "at" along Y, or along Z: place along the axis, radius, again and again; each step's outside is told by "sign" (1 = away from the axis).</summary>
        static void Lathe(MeshKit kit, string color, Vector3 at, bool ahead, int around, bool band, params float[] path)
        {
            for (int i = 0; i + 3 < path.Length; i += 2)
            {
                float h0 = path[i], r0 = path[i + 1], h1 = path[i + 2], r1 = path[i + 3];
                for (int j = 0; j < around; j++)
                {
                    float a0 = 2 * Mathf.PI * j / around, a1 = 2 * Mathf.PI * (j + 1) / around, mid = (a0 + a1) / 2;
                    Func<float, float, float, Vector3> p = (h, r, a) => at + (ahead ? new Vector3(r * Mathf.Sin(a), r * Mathf.Cos(a), h) : new Vector3(r * Mathf.Sin(a), h, r * Mathf.Cos(a)));
                    // walking along the path the outside is on the left: up the axis with the metal inside
                    float along = r0 - r1, off = h1 - h0; Vector3 o = ahead ? new Vector3(off * Mathf.Sin(mid), off * Mathf.Cos(mid), along) : new Vector3(off * Mathf.Sin(mid), along, off * Mathf.Cos(mid));
                    var q = new List<Vector3> { p(h0, r0, a0), p(h1, r1, a0), p(h1, r1, a1), p(h0, r0, a1) }; if (r0 < 1e-5f) q.RemoveAt(3); else if (r1 < 1e-5f) q.RemoveAt(2);
                    if (!band) { Plain(kit, color, o, q.ToArray()); continue; }
                    int turn = Mathf.Max(1, around / 4); float u0 = (j % turn) / (float)turn, u1 = u0 + 1f / turn, n = path.Length / 2 - 1, v0 = 1 - (i / 2) / n, v1 = 1 - (i / 2 + 1) / n; if (q.Count < 4) { Plain(kit, "plain", o, q.ToArray()); continue; }
                    Put(kit, q.ToArray(), new[] { At(color, u0, v0), At(color, u0, v1), At(color, u1, v1), At(color, u1, v0) }, o);
                }
            }
        }

        // ---- shells with openings
        enum Stuff { Skin, Glass, Open }
        /// <summary>A closed space between planes: n . p at most w for all of them.</summary>
        class Prism
        {
            public List<Vector4> planes = new List<Vector4>();
            public Prism Add(float x, float y, float z, float w) { planes.Add(new Vector4(x, y, z, w)); return this; }
            public static float Side(Vector4 a, Vector3 p) { return a.x * p.x + a.y * p.y + a.z * p.z - a.w; }
            public bool Has(Vector3 p) { foreach (Vector4 a in planes) if (Side(a, p) > 0) return false; return true; }
        }
        static Prism Slot(float x, float half, float low, float behind) { return new Prism().Add(1, 0, 0, x + half).Add(-1, 0, 0, half - x).Add(0, -1, 0, -low).Add(0, 0, -1, -behind); }
        static Prism Tunnel(float x, float y, float r, int around)
        {
            var q = new Prism().Add(0, 0, -1, 0); for (int i = 0; i < around; i++) { float a = 2 * Mathf.PI * (i + .5f) / around, c = Mathf.Cos(a), e = Mathf.Sin(a); q.Add(c, e, 0, c * x + e * y + r); }
            return q;
        }

        // the part of a polygon on one side of a plane
        static List<Vector3> Half(List<Vector3> p, Vector4 a, bool inside)
        {
            var o = new List<Vector3>(); int n = p.Count;
            for (int i = 0; i < n; i++)
            {
                Vector3 u = p[i], v = p[(i + 1) % n]; float x = Prism.Side(a, u), y = Prism.Side(a, v); if (Mathf.Abs(x) < 1e-5f) x = 0; if (Mathf.Abs(y) < 1e-5f) y = 0; if (inside) { x = -x; y = -y; }
                if (x >= 0) o.Add(u);
                if (x > 0 && y < 0 || x < 0 && y > 0) o.Add(Vector3.Lerp(u, v, x / (x - y)));
            }
            return o;
        }
        static bool Real(List<Vector3> p) { Vector3 n = Vector3.zero; for (int i = 1; i < p.Count - 1; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); return p.Count > 2 && n.magnitude > 2e-7f; }

        /// <summary>One face of the grid, cut along the edges of the prisms, sorted into skin, lining, glass and the edges of the openings.</summary>
        void Cell(Vector3[] corners, List<Prism> cuts, Func<Vector3, Stuff> kind, Func<Vector3, Vector3> normal, Func<Vector3, Vector2> place)
        {
            var all = new List<List<Vector3>> { corners.ToList() };
            foreach (Prism q in cuts)
            {
                var next = new List<List<Vector3>>();
                foreach (List<Vector3> one in all)
                {
                    var rest = one; var pieces = new List<List<Vector3>>();
                    foreach (Vector4 a in q.planes) { var off = Half(rest, a, false); rest = Half(rest, a, true); if (Real(off)) pieces.Add(off); if (!Real(rest)) break; }
                    if (Real(rest)) { next.AddRange(pieces); next.Add(rest); } else next.Add(one);
                }
                all = next;
            }
            foreach (List<Vector3> p in all)
            {
                Vector3 mid = Vector3.zero; foreach (Vector3 v in p) mid += v / p.Count; Stuff what = kind(mid); if (what == Stuff.Open) continue;
                Vector3 n = normal(mid);
                if (what == Stuff.Glass) { Put(glass, p.Select(v => v - normal(v) * Set).ToArray(), p.Select(v => new Vector2(.5f + v.x * .4f, .5f + (v.z + v.y * .37f) * .4f)).ToArray(), n); continue; }
                Put(shell, p.ToArray(), p.Select(place).ToArray(), n); if (!s.glazed && d.mount == "ball") continue;
                var inner = p.Select(v => v - normal(v) * Deep).ToArray(); Plain(shell, "lining", -n, inner);
                for (int i = 0; i < p.Count; i++)
                {
                    Vector3 a = p[i], b = p[(i + 1) % p.Count], c = (a + b) / 2, off = Vector3.Cross(b - a, n); if (off.magnitude < 1e-6f) continue;
                    off.Normalize(); if (Vector3.Dot(off, c - mid) < 0) off = -off;
                    if (kind(c + off * .0025f) != Stuff.Skin) Plain(shell, "trim", off, a, b, inner[(i + 1) % p.Count], inner[i]);
                }
            }
        }

        // ---- dome
        void Dome()
        {
            float R = s.R, top = s.roof; Ring(R);
            // how far each gun's slot reaches back over the roof at the highest aim
            float hi = (d.tilt + 4) * Mathf.Deg2Rad; var slots = new List<Prism>(); var guards = new List<Prism>();
            for (int i = 0; i < d.nx; i++)
            {
                float x = -s.left + d.Place(i), low = Mathf.Max(.05f, s.H - s.stack - Mathf.Tan(8 * Mathf.Deg2Rad) * R - (s.slot > d.HalfWidth ? Mathf.Max(s.low - s.stack, d.JacketRadius) : d.JacketRadius) - .01f), behind = Mathf.Max(-R * .45f, (top - s.H) / Mathf.Tan(hi) - (s.above + .012f) / Mathf.Sin(hi));
                slots.Add(Slot(x, s.slot, low, behind)); guards.Add(Slot(x, s.slot + .024f, low - .024f, behind - .024f));
            }
            // windows: sectors with a post between two of them, one row on the wall and a round one in the roof
            int count = R < .36f ? 6 : R < .62f ? 8 : R < .85f ? 10 : 12; float sector = 360f / count, post = Mathf.Rad2Deg * .017f / R, sill = Mathf.Max(TurretShape.Sill, (Rim + .055f) / top); bool two = R > .62f;
            var rows = new List<Vector2>(); foreach (float r in new[] { 0, .10f, .26f, .42f, .50f, .62f, .74f, .84f, .91f, .955f }) rows.Add(new Vector2(r * R, TurretShape.Bow(r) * top));
            Func<float, float> at = h => R * Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(h, 3.3f)), 1 / 3.3f);
            foreach (float h in new[] { .5f, sill }.Where(h => h >= sill).Distinct()) rows.Add(new Vector2(at(h), h * top)); foreach (float h in new[] { .5f, 0 }) rows.Add(new Vector2(at(Mathf.Lerp(.03f / top, sill, h)), Mathf.Lerp(.03f, sill * top, h)));
            var turns = new List<float>(); int fine = Mathf.CeilToInt((sector - 2 * post) / 11);
            for (int i = 0; i < count; i++) { float a = (i - .5f) * sector; for (int j = 0; j <= fine; j++) turns.Add(a + post + (sector - 2 * post) * j / fine); }
            float r0 = .10f * R, r1 = .42f * R, r2 = .50f * R, low0 = sill * top;
            Func<Vector3, Stuff> kind = p =>
            {
                foreach (Prism q in slots) if (q.Has(p)) return Stuff.Open;
                if (!s.glazed) return Stuff.Skin; foreach (Prism q in guards) if (q.Has(p)) return Stuff.Skin;
                float r = new Vector2(p.x, p.z).magnitude, a = Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg / sector + .5f, 1); int which = Mathf.FloorToInt(Mathf.Repeat(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg / sector + .5f, count)); bool post0 = a < post / sector, post1 = a > 1 - post / sector;
                // chords of the grid lie a little inside the true circle
                float slack = 1 - Mathf.Cos(Mathf.PI * (sector - 2 * post) / fine / 360); if (r > r0 * (1 - slack * .5f) && r < r1 * (1 - slack * .5f)) return post0 && which % 2 == 0 || post1 && which % 2 == 1 ? Stuff.Skin : Stuff.Glass;
                if (post0 || post1 || r < r2 * (1 - slack * .5f) || p.y < low0) return Stuff.Skin;
                return two && Mathf.Abs(p.y - TurretShape.Bow(.84f) * top) < .0f ? Stuff.Skin : Stuff.Glass;
            };
            Func<Vector3, Vector3> normal = p => { float r = new Vector2(p.x, p.z).magnitude, a = Mathf.Pow(Mathf.Clamp01(r / R), 2.3f) / R, b = Mathf.Pow(Mathf.Clamp01(p.y / top), 2.3f) / top; return r < 1e-5f ? Vector3.up : new Vector3(p.x / r * a, b, p.z / r * a).normalized; };
            Func<Vector3, Vector2> plain = p => { float r = new Vector2(p.x, p.z).magnitude, f = .47f * (r + top - p.y) / (R + top); return r < 1e-5f ? At("plain", .5f, .5f) : At("plain", .5f + f * p.x / r, .5f - f * p.z / r); };
            Func<Vector3, Vector2> band = p => At("collar", .5f * Fold(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg / 45) + .002f, 1 - .87f * Mathf.InverseLerp(.03f, low0, p.y));
            var both = slots.Concat(s.glazed ? guards : new List<Prism>()).ToList();
            for (int i = 0; i < rows.Count - 1; i++) for (int j = 0; j < turns.Count; j++)
                {
                    float a = turns[j] * Mathf.Deg2Rad, b = (j + 1 < turns.Count ? turns[j + 1] : turns[0] + 360) * Mathf.Deg2Rad; Func<Vector2, float, Vector3> p = (q, t) => new Vector3(q.x * Mathf.Sin(t), q.y, q.x * Mathf.Cos(t));
                    Cell(i == 0 ? new[] { p(rows[0], a), p(rows[1], a), p(rows[1], b) } : new[] { p(rows[i], a), p(rows[i + 1], a), p(rows[i + 1], b), p(rows[i], b) }, both, kind, normal, rows[i].y <= low0 + 1e-4f ? band : plain);
                }
            m.hulls.Add(new KeyValuePair<int, Vector3[]>(1, new[] { new Vector2(R, .03f), new Vector2(at(.5f), top * .5f), new Vector2(.74f * R, TurretShape.Bow(.74f) * top), new Vector2(.3f * R, top * .99f) }.SelectMany(q => Circle(q.x, q.y)).ToArray()));
        }
        static IEnumerable<Vector3> Circle(float r, float y) { return Enumerable.Range(0, 12).Select(i => new Vector3(r * Mathf.Sin(i * Mathf.PI / 6), y, r * Mathf.Cos(i * Mathf.PI / 6))); }

        /// <summary>A low ring in the aircraft's skin, under it a cup that draws in, a floor, and the two posts that carry the guns.</summary>
        void Ring(float R)
        {
            float E = R + Rim; Lathe(ring, "metal", Vector3.zero, false, 40, false, -.012f, E, .012f, E, .034f, E - .015f, .034f, R - .004f); Lathe(ring, "collar", Vector3.zero, false, 40, true, -Cup, .72f * R, -.016f, R - .004f); Lathe(ring, "dark", Vector3.zero, false, 40, false, -Cup, 0, -Cup, .72f * R);
            Lathe(ring, "metal", Vector3.zero, false, 40, false, -.016f, R - .004f, -.012f, E);
            float hole = Mathf.Min(.27f, R * .55f); Lathe(ring, "deck", Vector3.zero, false, 40, false, .022f, R + .002f, .022f, hole); Lathe(ring, "dark", Vector3.zero, false, 40, false, .0215f, hole, .0215f, 0);
            Posts(0); m.hulls.Add(new KeyValuePair<int, Vector3[]>(0, Circle(.8f * R, -.10f).Concat(Circle(E, -.012f)).Concat(Circle(E, .02f)).ToArray())); m.spot = E;
        }

        void Posts(float z)
        {
            float w = d.Wide / 2 + .012f, k = Mathf.Clamp(d.Scale, .8f, 2.2f), t = .007f * k; 
            foreach (int q in new[] { -1, 1 })
            {
                float x = -s.left + q * (w + t); float flat = Mathf.Sqrt(Mathf.Max(0, s.R * s.R - x * x)) - .03f, foot = Mathf.Min(.16f * k, flat); if (flat < .03f) continue;
                Strut(ring, "metal", new Vector3(x, .024f, z + foot), new Vector3(x, s.H, z + .012f), Vector3.right, t, .016f * k); Strut(ring, "metal", new Vector3(x, .024f, z - foot), new Vector3(x, s.H, z - .012f), Vector3.right, t, .016f * k);
                Hub(ring, "metal", new Vector3(x, s.H, z), .030f * k, t * 1.4f);
            }
        }
        static void Hub(MeshKit kit, string color, Vector3 at, float r, float half)
        {
            const int n = 12; Func<int, float, Vector3> p = (i, x) => at + new Vector3(x, r * Mathf.Sin(2 * Mathf.PI * i / n), r * Mathf.Cos(2 * Mathf.PI * i / n));
            for (int i = 0; i < n; i++) Plain(kit, color, p(i, 0) + p(i + 1, 0) - at * 2, p(i, -half), p(i + 1, -half), p(i + 1, half), p(i, half));
            foreach (int q in new[] { -1, 1 }) Plain(kit, color, new Vector3(q, 0, 0), Enumerable.Range(0, n).Select(i => p(i, q * half)).ToArray());
        }

        /// <summary>The cradle: a bar through the pivot, two rails under the lowest guns. It tilts with them.</summary>
        void Cradle(PartMesh guns)
        {
            var kit = new MeshKit(); float w = d.Wide / 2 + .012f, y = -s.low, k = Mathf.Clamp(d.Scale, .8f, 2.2f), length = Mathf.Min(.22f * k, Mathf.Max(.03f, s.back + .02f)), far = Mathf.Max(length, .15f * k - s.back); Func<float, float, float, Vector3> at = (x, h, z) => new Vector3(x - s.left, h, z);
            float gap = d.Astride ? d.Place(d.nx / 2) - d.HalfWidth - .012f : 0;       // no bar through the gunner between them
            Action<float, float, float> bar = (h0, h1, deep) => { if (gap <= 0) { Box(kit, "iron2", at(-w, h0, -deep), at(w, h1, deep)); return; } foreach (int q in new[] { -1, 1 }) Box(kit, "iron2", at(Mathf.Min(q * gap, q * w), h0, -deep), at(Mathf.Max(q * gap, q * w), h1, deep)); };
            bar(y - .014f, y - .001f, .022f * k);
            foreach (int q in new[] { -1, 1 }) { float x = q * (w - .004f); Box(kit, "iron2", at(x - .004f, y - .014f, -.022f * k), at(x + .004f, .018f * k, .022f * k)); }
            for (int i = 0; i < d.nx; i++) { float x = d.Place(i), h = d.HalfWidth * .5f; foreach (int q in new[] { -1, 1 }) Box(kit, "iron2", at(x + q * h - .006f, y - .008f, -length), at(x + q * h + .006f, y + .002f, far)); }
            if (d.ny > 1) foreach (int q in new[] { -1, 1 }) Box(kit, "iron2", at(q * w - .004f, -s.stack, -.016f * k), at(q * w + .004f, s.stack + .02f, .016f * k));
            if (d.ny > 1) for (int j = 1; j < d.ny; j++) { float h = -s.low + j * d.gy; bar(h - .012f, h - .002f, .016f * k); }
            // a sight in front of the gunner, or grips behind the guns of an open ring
            if (s.glazed) { float x = s.seat, z = Mathf.Min(.26f, s.R * .5f), h = d.mount == "ball" ? s.look - .02f : .07f; Box(kit, "iron2", new Vector3(x - .045f, h - .09f, z - .03f), new Vector3(x + .045f, h - .02f, z + .03f)); foreach (int q in new[] { -1, 1 }) Box(kit, "iron2", new Vector3(x + q * .045f - .004f, h - .02f, z - .004f), new Vector3(x + q * .045f + .004f, h + .06f, z + .004f)); Box(kit, "iron2", new Vector3(x - .049f, h + .06f, z - .004f), new Vector3(x + .049f, h + .068f, z + .004f)); }
            if (d.mount == "ring") { Box(kit, "iron2", at(-w * .7f, -s.stack - .02f, -s.back - .030f), at(w * .7f, -s.stack + .01f, -s.back)); foreach (int q in new[] { -1, 1 }) Box(kit, "iron2", at(q * w * .6f - .013f, -s.stack - .09f, -s.back - .055f), at(q * w * .6f + .013f, -s.stack + .05f, -s.back - .028f)); }
            PartMesh more = Ready(kit); int first = guns.vertices.Count; guns.vertices.AddRange(more.vertices); guns.normals.AddRange(more.normals); guns.uv.AddRange(more.uv); guns.triangles.AddRange(more.triangles.Select(i => i + first));
        }

        // ---- ball
        void Ball()
        {
            float R = s.R, half = s.half, lat = Mathf.Asin(half / R), eye = s.seat, look = s.look, r = s.port; var guards = new List<Prism>(); var cuts = new List<Prism>();
            Prism front = Tunnel(eye, look, r, 16);
            foreach (float x in Rows()) for (int j = 0; j < d.ny; j++) guards.Add(Tunnel(x, -s.stack + j * d.gy, s.cheek + .014f, 12));
            if (s.glazed) { cuts.Add(front); cuts.AddRange(guards); }
            // windows, two by two, as in the Sperry but larger, so that the gunner shows (User, 2026-12-31): from and to in degrees round the ball (0 = ahead, 90 = away from the aircraft), and sideways as shares of the way to the flat side
            float over = Mathf.Asin(Mathf.Clamp((look + r + .03f) / Mathf.Sqrt(R * R - eye * eye), -1, 1)) * Mathf.Rad2Deg + 2, row = Mathf.Clamp(over, 30, 56);        // the lowest row starts above the round window
            var panes = new[] { new[] { row > 50 ? 200 : row, row > 50 ? 201 : 56, .08f, .57f }, new[] { Mathf.Max(62, over), 100, .08f, .57f }, new[] { 106, 142, .08f, .57f }, new[] { row > 50 ? 200 : row, row > 50 ? 201 : 56, .63f, .90f }, new[] { Mathf.Max(62, over), 100, .63f, .90f }, new[] { 106, 142, .63f, .90f }, new[] { -32, 14, .63f, .90f } };
            // no window that a gun would cut in two
            panes = panes.Where(q => q[0] >= 0 || !Rows().Any(x => Enumerable.Range(0, d.ny).Any(j => { float u = Mathf.Abs(x), w = -s.stack + j * d.gy, z = Mathf.Sqrt(Mathf.Max(0, R * R - u * u - w * w)), a = Mathf.Asin(Mathf.Clamp(u / R, 0, 1)) / lat, e = Mathf.Atan2(w, z) * Mathf.Rad2Deg, m = (s.cheek + .03f) / R; return a + m / lat > q[2] && a - m / lat < q[3] && e + m * Mathf.Rad2Deg / Mathf.Max(.3f, Mathf.Cos(a * lat)) > q[0] && e - m * Mathf.Rad2Deg / Mathf.Max(.3f, Mathf.Cos(a * lat)) < q[1]; }))).ToArray();
            var turns = new SortedList<float, bool>(); foreach (float[] q in panes.Where(q => q[0] < 180)) { turns[q[0]] = true; turns[q[1]] = true; } turns[-180] = true; turns[180] = true;
            List<float> T = Fine(turns.Keys.ToList(), 9), A = Fine(new List<float> { -1, -.9f, -.63f, -.57f, -.08f, .08f, .57f, .63f, .9f, 1 }, 9 / (lat * Mathf.Rad2Deg));
            Func<Vector3, Stuff> kind = p =>
            {
                if (!s.glazed) return Stuff.Skin; foreach (Prism q in guards) if (q.Has(p)) return Stuff.Skin; if (front.Has(p)) return Stuff.Glass; if (new Prism { planes = front.planes.Select(a => new Vector4(a.x, a.y, a.z, a.w + (a.z == 0 ? .022f : 0))).ToList() }.Has(p)) return Stuff.Skin;
                float t = Mathf.Atan2(p.y, p.z) * Mathf.Rad2Deg, a0 = Mathf.Abs(Mathf.Asin(Mathf.Clamp(p.x / p.magnitude, -1, 1)) / lat); foreach (float[] q in panes) if (t > q[0] && t < q[1] && a0 > q[2] && a0 < q[3]) return Stuff.Glass; return Stuff.Skin;
            };
            if (s.glazed) cuts.Add(new Prism { planes = front.planes.Select(a => new Vector4(a.x, a.y, a.z, a.w + (a.z == 0 ? .022f : 0))).ToList() });
            Func<Vector3, Vector2> place = p => At("plain", .03f + .94f * Fold(Mathf.Atan2(p.y, p.z) / Mathf.PI * 2), .03f + .94f * (.5f + p.x / (2 * R)));
            Func<Vector3, Vector2> rivets = p => At("collar", .5f * Fold(Mathf.Atan2(p.y, p.z) * Mathf.Rad2Deg / 45), 1 - .87f * Mathf.InverseLerp(.9f, 1, Mathf.Abs(Mathf.Asin(Mathf.Clamp(p.x / p.magnitude, -1, 1)) / lat)));
            Func<float, float, Vector3> at = (t, a) => { t *= Mathf.Deg2Rad; a *= lat; return new Vector3(R * Mathf.Sin(a), R * Mathf.Cos(a) * Mathf.Sin(t), R * Mathf.Cos(a) * Mathf.Cos(t)); };
            for (int i = 0; i < T.Count - 1; i++) for (int j = 0; j < A.Count - 1; j++) Cell(new[] { at(T[i], A[j]), at(T[i + 1], A[j]), at(T[i + 1], A[j + 1]), at(T[i], A[j + 1]) }, cuts, kind, p => p.normalized, Mathf.Min(Mathf.Abs(A[j]), Mathf.Abs(A[j + 1])) > .899f ? rivets : place);
            float disc = R * Mathf.Cos(lat);                    // the flat sides
            foreach (int q in new[] { -1, 1 })
            {
                var edge = Enumerable.Range(0, T.Count - 1).Select(i => at(T[i], q)).ToArray(); Put(shell, edge, edge.Select(p => At("plain", .5f + .47f * p.z / disc, .5f + .47f * p.y / disc)).ToArray(), new Vector3(q, 0, 0));
                if (s.glazed) Plain(shell, "lining", new Vector3(-q, 0, 0), edge.Select(p => p * .985f - new Vector3(q * Deep, 0, 0)).ToArray());
            }
            if (s.glazed)                                       // the frame of the round window, standing a little proud
            {
                const int n = 32; Func<int, float, float, Vector3> f = (i, k, proud) => { float a = 2 * Mathf.PI * i / n, x = eye + k * Mathf.Cos(a), y = look + k * Mathf.Sin(a); return new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0, R * R - x * x - y * y)) + proud); };
                float[] k0 = { r + .024f, r + .021f, r + .001f, r - .002f }, u0 = { -.004f, .008f, .008f, -Deep };
                for (int i = 0; i < n; i++)
                {
                    if (guards.Any(g => g.Has(f(i, r + .01f, 0)) || g.Has(f(i + 1, r + .01f, 0)))) continue;
                    for (int j = 0; j < 3; j++) { Vector3 c = f(i, k0[j], 0) - new Vector3(eye, look, 0); c.z = 0; Plain(shell, "metal", j == 0 ? c : j == 1 ? Vector3.forward : -c, f(i, k0[j], u0[j]), f(i, k0[j + 1], u0[j + 1]), f(i + 1, k0[j + 1], u0[j + 1]), f(i + 1, k0[j], u0[j])); }
                }
            }
            float bore = s.bore, c0 = s.cheek;
            foreach (float x in Rows()) for (int j = 0; j < d.ny; j++)
                {
                    // a low boss that grows out of the skin round the barrel, only so long that it stands clear of the ball there
                    float y = -s.stack + j * d.gy, foot = c0 + Mathf.Min(.022f, c0 * .3f); Func<float, float, float> depth = (u, w) => Mathf.Sqrt(Mathf.Max(.0001f, R * R - u * u - w * w));
                    float skin = depth(Mathf.Max(0, Mathf.Abs(x) - c0), Mathf.Max(0, Mathf.Abs(y) - c0)), end = s.bulky ? Mathf.Max(s.ahead, skin + .02f) : skin + .02f, bend = Mathf.Min(.012f, c0 * .15f); const int n = 20;
                    // its foot follows the ball, just under the skin, so that nothing of it shows inside behind the windows
                    Func<int, float, Vector3> at0 = (i, f) => { float a = 2 * Mathf.PI * i / n, q = f == 0 ? foot : f == 1 ? c0 + (foot - c0) * .3f : c0, u = Mathf.Clamp(x + q * Mathf.Sin(a), -half, half), w = y + q * Mathf.Cos(a), z = depth(u, w) - .008f; return new Vector3(u, w, f == 0 ? z : f == 1 ? Mathf.Lerp(z, end - bend, .35f) : end - bend); };
                    for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * (i + .5f) / n; var o = new Vector3(Mathf.Sin(a), Mathf.Cos(a), .3f); for (int f = 0; f < 2; f++) Plain(shell, "plain", o, at0(i, f), at0(i, f + 1), at0(i + 1, f + 1), at0(i + 1, f)); }
                    Lathe(shell, "plain", new Vector3(x, y, 0), true, n, false, end - bend, c0, end, c0 - bend); Lathe(shell, "metal", new Vector3(x, y, 0), true, 20, false, end, c0 - bend, end - .004f, bore + .002f); Lathe(shell, "dark", new Vector3(x, y, 0), true, 20, false, end - .004f, bore + .002f, end - .005f, bore * .5f);
                }
            m.hulls.Add(new KeyValuePair<int, Vector3[]>(1, (from t in Enumerable.Range(0, 12) from a in new[] { -1, -.45f, .45f, 1 } select at(t * 30, a)).ToArray()));
            Skirt(R, half); m.shellTilts = true;
        }
        IEnumerable<float> Rows() { return Enumerable.Range(0, d.nx).Select(i => -s.left + d.Place(i)); }
        static List<float> Fine(List<float> f, float step) { var o = new List<float>(); for (int i = 0; i < f.Count - 1; i++) { int n = Mathf.Max(1, Mathf.CeilToInt((f[i + 1] - f[i]) / step - .01f)); for (int j = 0; j < n; j++) o.Add(Mathf.Lerp(f[i], f[i + 1], j / (float)n)); } o.Add(f[f.Count - 1]); return o; }

        /// <summary>Round the ball a low collar on the aircraft's skin, and over each pivot the closed cover of the finished ball turret. Both turn, but don't tilt.</summary>
        void Skirt(float R, float half)
        {
            const int n = 48; float k = R / .559f, neck = Mathf.Min(R + .008f, Mathf.Sqrt(Mathf.Max(.01f, R * R - Mathf.Pow(Mathf.Max(0, s.H - .032f), 2))) + .012f), spot = Mathf.Max(neck + .047f, neck > R - .02f ? 0 : half + .10f * k);      // neck: the ball where it passes the collar
            float[] far = { 0, .25f, .6f, 1 }, up = { -.012f, .014f, .030f, .032f };
            Func<int, int, Vector3> p = (i, j) => { float a = 2 * Mathf.PI * j / n, x = Mathf.Abs(Mathf.Sin(a)), inner = Mathf.Min(neck, (half + .02f) / Mathf.Max(x, 1e-4f)), r = Mathf.Lerp(spot, inner, far[i]); return new Vector3(r * Mathf.Sin(a), up[i], r * Mathf.Cos(a)); };
            for (int j = 0; j < n; j++)
            {
                float a = 2 * Mathf.PI * (j + .5f) / n; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                for (int i = 0; i < 3; i++) Put(ring, new[] { p(i, j), p(i, j + 1), p(i + 1, j + 1), p(i + 1, j) }, new[] { At("collar", (j % 12) / 12f, .95f - .28f * i), At("collar", (j % 12 + 1) / 12f, .95f - .28f * i), At("collar", (j % 12 + 1) / 12f, .67f - .28f * i), At("collar", (j % 12) / 12f, .67f - .28f * i) }, i == 0 ? o + Vector3.up * .5f : Vector3.up);
                Plain(ring, "dark", -o, p(3, j), p(3, j + 1), p(3, j + 1) - Vector3.up * .05f, p(3, j) - Vector3.up * .05f);
                Plain(ring, "dark", Vector3.down, p(0, j), p(0, j + 1), p(3, j + 1) - Vector3.up * .05f, p(3, j) - Vector3.up * .05f);
            }
            // the cover's outline: a round end over the pivot, wider towards the aircraft
            float w = .165f * k, foot = -.008f; int m0 = 8, m1 = 16;
            Func<float, List<Vector2>> outline = inset => { var o = new List<Vector2>(); for (int i = 0; i <= m0; i++) { float z = 1 - i / (float)m0; o.Add(new Vector2(-(w - inset + .085f * k * z * z * (3 - 2 * z)), Mathf.Lerp(s.H, foot, z))); } for (int i = 1; i < m1; i++) { float a = Mathf.PI * i / m1; o.Add(new Vector2(-(w - inset) * Mathf.Cos(a), s.H + (w - inset) * Mathf.Sin(a))); } for (int i = 0; i <= m0; i++) { float z = i / (float)m0; o.Add(new Vector2(w - inset + .085f * k * z * z * (3 - 2 * z), Mathf.Lerp(s.H, foot, z))); } return o; };
            float[] cut = { 0, 0, .006f, .030f, .060f, .100f }, side = { .006f, .024f, .040f, .063f, .077f, .084f };
            foreach (int q in new[] { -1, 1 })
            {
                for (int l = 0; l < 5; l++)
                {
                    List<Vector2> a = outline(cut[l] * k), b = outline(cut[l + 1] * k); float xa = q * (half + side[l] * k), xb = q * (half + side[l + 1] * k); float run = 0, whole = 0; for (int i = 1; i < a.Count; i++) whole += (a[i] - a[i - 1]).magnitude;
                    for (int i = 0; i < a.Count - 1; i++)
                    {
                        float step = (a[i + 1] - a[i]).magnitude; Vector2 mid = (a[i] + a[i + 1]) / 2 - new Vector2(0, i < m0 || i >= a.Count - 1 - m0 ? (a[i].y + a[i + 1].y) / 2 : s.H); string art = l < 2 ? "collar" : "plain"; float v0 = l < 2 ? .95f - .35f * l : .1f + .16f * l, v1 = l < 2 ? .60f - .35f * l : .26f + .16f * l;
                        Put(ring, new[] { new Vector3(xa, a[i].y, a[i].x), new Vector3(xa, a[i + 1].y, a[i + 1].x), new Vector3(xb, b[i + 1].y, b[i + 1].x), new Vector3(xb, b[i].y, b[i].x) }, new[] { At(art, run / whole * .5f, v0), At(art, (run + step) / whole * .5f, v0), At(art, (run + step) / whole * .5f, v1), At(art, run / whole * .5f, v1) }, new Vector3(q * (cut[l + 1] - cut[l] + 1e-4f) * 30, mid.y, mid.x)); run += step;
                    }
                }
                var face = outline(cut[5] * k).Select(v => new Vector3(q * (half + side[5] * k), v.y, v.x)).ToArray(); Put(ring, face, face.Select(v => At("plain", .5f + v.z / k, .5f + (v.y - s.H) / k)).ToArray(), new Vector3(q, 0, 0));
                m.hulls.Add(new KeyValuePair<int, Vector3[]>(0, outline(0).SelectMany(v => new[] { new Vector3(q * half, Mathf.Max(v.y, 0), v.x), new Vector3(q * (half + side[4] * k), Mathf.Max(v.y, 0), v.x) }).ToArray()));
            }
            m.spot = spot;
        }

        // ---- open ring
        void Open()
        {
            float R = s.R; Lathe(ring, "collar", Vector3.zero, false, 40, true, -.012f, R, .050f, R); Lathe(ring, "metal", Vector3.zero, false, 40, false, .050f, R, .062f, R - .012f, .062f, R - .045f, .052f, R - .055f, .010f, R - .055f); Lathe(ring, "dark", Vector3.zero, false, 40, false, .010f, R - .055f, .010f, 0);
            // the bridge that carries the guns: a beam across the front of the ring, arms up to the pivot, stays back to the ring
            float w = d.Wide / 2 + .012f, k = Mathf.Clamp(d.Scale, .8f, 2.2f), t = .008f * k, z = s.ahead, reach = Mathf.Sqrt(Mathf.Max(.01f, R * R - z * z)) - .02f;
            Box(ring, "metal", new Vector3(-reach, .055f, z - .024f * k), new Vector3(reach, .055f + .03f * k, z + .024f * k));
            foreach (int q in new[] { -1, 1 })
            {
                float x = q * (w + t); Strut(ring, "metal", new Vector3(x, .06f, z), new Vector3(x, s.H, z), Vector3.right, t, .022f * k); Hub(ring, "metal", new Vector3(x, s.H, z), .032f * k, t * 1.4f);
                float back = (on == RingOn.Side && d.inside ? .45f : -.35f) * R, side = Mathf.Sqrt(R * R - back * back) - .025f; Strut(ring, "metal", new Vector3(q * side, .058f, back), new Vector3(x, s.H - .01f, z), Vector3.up, .008f * k, .008f * k);
            }
            if (d.inside)
            {
                // the wall, lower at the back where he climbs in
                const int n = 40; float r = R - .016f; Func<float, float, float, Vector3> at = (h, q, a) => new Vector3(q * Mathf.Sin(a), h, q * Mathf.Cos(a)); Func<float, float> high = a => s.wall - .10f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .9f, -Mathf.Cos(a)));
                for (int j = 0; j < n; j++)
                {
                    float a = 2 * Mathf.PI * j / n, b = 2 * Mathf.PI * (j + 1) / n, u0 = (j % 10) / 10f, u1 = u0 + .1f; Vector3 o = at(0, 1, (a + b) / 2);
                    Put(ring, new[] { at(.05f, r, a), at(.05f, r, b), at(high(b), r, b), at(high(a), r, a) }, new[] { At("collar", u0, 1), At("collar", u1, 1), At("collar", u1, .06f), At("collar", u0, .06f) }, o);
                    Plain(ring, "lining", -o, at(.012f, r - .016f, a), at(.012f, r - .016f, b), at(high(b), r - .016f, b), at(high(a), r - .016f, a));
                    foreach (float[] e in new[] { new[] { .004f, -.006f, .006f, .012f }, new[] { .006f, .012f, -.022f, .012f }, new[] { -.022f, .012f, -.022f, -.006f } }) Plain(ring, "metal", e[0] == e[2] || e[1] < 0 && e[0] > 0 ? (e[0] < 0 ? -o : o) : Vector3.up, at(high(a) + e[1], r + e[0], a), at(high(b) + e[1], r + e[0], b), at(high(b) + e[3], r + e[2], b), at(high(a) + e[3], r + e[2], a));
                }
                Chair();
            }
            m.hulls.Add(new KeyValuePair<int, Vector3[]>(0, Circle(R, -.012f).Concat(Circle(R, Mathf.Max(.06f, s.wall))).ToArray())); m.spot = R;
        }

        // the gunner's seat, drawn from his eyes (X right, Y up, Z where he faces), with what holds it; then turned and put in its place
        void Chair()
        {
            Box(shell, "deck", new Vector3(-.14f, -.46f, -.16f), new Vector3(.14f, -.43f, .06f)); Box(shell, "deck", new Vector3(-.13f, -.43f, -.185f), new Vector3(.13f, -.27f, -.16f));
            if (on == RingOn.Top) { Box(shell, "metal", new Vector3(-.03f, .012f - s.eyes.y, -.09f), new Vector3(.03f, -.46f, -.03f)); return; }
            if (on == RingOn.Belly)
            {
                // two tubes from the ring past his shoulders, a bar under the seat, and a rest for his feet
                float top = s.eyes.y - .03f; Box(shell, "metal", new Vector3(-.225f, -.475f, -.115f), new Vector3(.225f, -.455f, -.085f)); Box(shell, "metal", new Vector3(-.13f, -.60f, .10f), new Vector3(.13f, -.585f, .24f));
                foreach (int q in new[] { -1, 1 }) { Strut(shell, "metal", new Vector3(q * .215f, -.47f, -.10f), new Vector3(q * .215f, top, -.10f), Vector3.right, .010f, .014f); Strut(shell, "metal", new Vector3(q * .12f, -.45f, .05f), new Vector3(q * .12f, -.59f, .12f), Vector3.right, .006f, .008f); }
                return;
            }
            // on a side: two arms out of the ring's floor carry it, with a stay below each
            float floor = .012f - s.eyes.y;
            foreach (int q in new[] { -1, 1 }) { Strut(shell, "metal", new Vector3(q * .10f, -.455f, floor), new Vector3(q * .10f, -.455f, .05f), Vector3.right, .010f, .014f); Strut(shell, "metal", new Vector3(q * .10f, -.30f, floor), new Vector3(q * .10f, -.30f, -.165f), Vector3.right, .008f, .010f); }
        }

        /// <summary>Turns the finished seat upright and says where the gunner's eyes are.</summary>
        Vector3 Seated(PartMesh chair)
        {
            Vector3 eyes = s.eyes; Vector3 top = new Vector3(Mathf.Sin(lean * Mathf.Deg2Rad), 0, Mathf.Cos(lean * Mathf.Deg2Rad)); m.seatStands = on == RingOn.Side;
            // Quaternion's own functions are Unity's native code, which the tests don't have
            if (on == RingOn.Belly) m.seat = new Quaternion(0, 0, 1, 0); else if (on == RingOn.Side) { m.seat = Facing(lean); eyes += top * Mathf.Min(.165f, s.R - .29f); }
            for (int i = 0; i < chair.vertices.Count; i++) { chair.vertices[i] = m.seat * chair.vertices[i] + eyes; chair.normals[i] = m.seat * chair.normals[i]; }
            return eyes;
        }

        // Z to the ring's axis, Y to the aircraft's top: a quarter turn about X takes Z up and Y back, then a turn about the axis
        static Quaternion Facing(float lean)
        {
            float h = Mathf.Sqrt(.5f), a = (lean + 180) * Mathf.Deg2Rad / 2; return new Quaternion(0, Mathf.Sin(a), 0, Mathf.Cos(a)) * new Quaternion(-h, 0, 0, h);
        }

        // ---- ball mount: ball, socket, and the whole gun behind them, which reaches into the aircraft (User, 2026-12-31); it aims straight out of its foot
        void Sock()
        {
            float R = s.R, lip = .52f * R, open = 1.03f * Mathf.Sqrt(R * R - lip * lip), foot = -s.H;
            // the socket stands still, the ball turns and tilts in it
            Lathe(ring, "plain", Vector3.zero, true, 28, false, foot, 1.12f * R + .012f, .10f * R, 1.07f * R + .008f, .34f * R, 1.02f * R + .007f, lip - .004f, open + .008f, lip, open, lip * .8f, open - .004f);
            var path = new List<float>(); for (int i = 0; i <= 9; i++) { float a = Mathf.Lerp(105, 0, i / 9f) * Mathf.Deg2Rad; path.Add(R * Mathf.Cos(a)); path.Add(i == 9 ? 0 : R * Mathf.Sin(a)); }
            Lathe(shell, "metal", Vector3.zero, true, 28, false, path.ToArray());
            float bore = d.JacketRadius; foreach (float x in Rows()) for (int j = 0; j < d.ny; j++) { float y = -s.stack + j * d.gy, z = Mathf.Sqrt(Mathf.Max(.0001f, R * R - x * x - y * y)); Lathe(shell, "dark", new Vector3(x, y, 0), true, 14, false, z - .03f, bore * 1.25f + .006f, z + .010f, bore * 1.25f + .004f, z + .014f, bore * 1.1f); }
            m.hulls.Add(new KeyValuePair<int, Vector3[]>(0, Turned(Circle(1.12f * R, foot).Concat(Circle(open, lip))).ToArray())); m.hulls.Add(new KeyValuePair<int, Vector3[]>(1, Turned(Circle(R * .95f, .1f * R).Concat(Circle(R * .45f, R * .9f))).ToArray())); m.shellTilts = true; m.sideways = true;
        }
        static IEnumerable<Vector3> Turned(IEnumerable<Vector3> p) { return p.Select(v => new Vector3(v.x, v.z, v.y)); }

        /// <summary>on and topAt are for an open ring with a gunner: where it sits, and on a side the direction of the aircraft's top, degrees from ahead towards the right.</summary>
        public static TurretModel Build(GunDesign d, RingOn on = RingOn.Top, float topAt = 0)
        {
            var b = new TurretBuilder(d, on, topAt); TurretShape s = b.s; TurretModel m = b.m; float middle = d.Front + ((d.Body.feedFrom + d.Body.feedTo) / 2 - d.Body.front) * d.Scale * s.fit, z = s.P - middle;
            float room = !d.Closed ? 1 : Mathf.Sqrt(Mathf.Max(0, Mathf.Pow(.93f * s.R, 2) - z * z)) - Mathf.Abs(s.left) - d.Wide / 2 - .02f; if (d.mount == "ball") room = Mathf.Min(room, s.half - Mathf.Abs(s.left) - d.Wide / 2 - .02f);
            GunModel guns = GunBuilder.Loose(d, s.P, s.left, room, true, s.fit); m.guns = guns.mesh; m.slides = guns.slides; m.slid = guns.slid; m.muzzles = guns.muzzles; m.ejects = guns.ejects; m.pivot = d.mount == "sock" ? Vector3.zero : new Vector3(0, s.H, d.mount == "ring" ? s.ahead : 0);
            if (d.mount == "dome") b.Dome(); else if (d.mount == "ball") b.Ball(); else if (d.mount == "ring") b.Open(); else b.Sock();
            if (d.mount != "sock") b.Cradle(m.guns);
            m.ring = Ready(b.ring); m.shell = Ready(b.shell); m.glass = Ready(b.glass);
            m.least = d.mount == "ball" ? 0 : d.mount == "ring" ? -10 : d.mount == "sock" ? -d.tilt : -5; m.most = d.tilt; m.yaw = d.mount == "sock" ? 2 * d.tilt : 360;
            float j = d.JacketRadius * 1.1f; Vector3 c = new Vector3(-s.left, 0, 0), wide = new Vector3(d.Place(d.nx - 1) + j, s.stack + j, 0); float from = d.mount == "ring" ? s.P - d.Front : s.R * .8f;
            m.hulls.Add(new KeyValuePair<int, Vector3[]>(2, Corners(c, wide, Mathf.Min(from, s.P - .05f), s.P))); if (d.mount == "ring") m.hulls.Add(new KeyValuePair<int, Vector3[]>(2, Corners(c, new Vector3(d.Wide / 2, s.low, 0), -s.back, from)));
            if (d.Crewed)
            {
                Func<float, string> n = f => f.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);        // the crew plugin counts + to the left, a mesh to the right
                if (d.mount == "ball")
                {
                    float up = s.eyes.y - s.H, hung = s.H - s.hung.y; m.eyes = new Vector3(s.eyes.x, up, s.eyes.z); m.crew = "GunnerSeat, 0, " + n(hung) + ", " + n(s.eyes.z) + "|" + n(up - hung) + ", 0";
                    // the seat turns over on top of an aircraft, so there the loader's side changes too
                    if (d.Loader) { float off = s.mate.x - s.eyes.x; m.mate = new Vector3(s.mate.x, up, s.mate.z); m.crew += ";GunnerSeat, " + n(off) + ", " + n(hung) + ", " + n(s.mate.z) + "|" + n(up - hung) + ", 0, " + n(2 * off); }
                }
                else if (d.mount == "ring") { m.eyes = b.Seated(m.shell); m.crew = "RingSeat, 0, 0, 0"; }          // a point that stands and turns with his seat
                else
                {
                    float side = -s.seat, up = s.Under(side, 0), lean = Mathf.Clamp((.78f - s.roof) / .26f, 0, 1) * 45; m.eyes = new Vector3(-side, up, 0);
                    m.crew = "yawTransform, " + n(side) + ", " + n(up) + ", 0.000||" + n(side) + ", 0.180, 0.050, " + n(lean) + ", -70";
                    if (d.Loader) { m.mate = new Vector3(s.mate.x, s.Under(s.mate.x, s.mate.z), s.mate.z); m.crew += ";yawTransform, " + n(-s.mate.x) + ", " + n(m.mate.y) + ", " + n(s.mate.z) + "||" + n(-s.mate.x) + ", 0.180, " + n(s.mate.z + .05f) + ", " + n(lean) + ", -70"; }
                }
            }
            return m;
        }
        static Vector3[] Corners(Vector3 c, Vector3 h, float z0, float z1) { return Enumerable.Range(0, 8).Select(i => new Vector3(c.x + ((i & 1) == 0 ? -h.x : h.x), c.y + ((i & 2) == 0 ? -h.y : h.y), (i & 4) == 0 ? z0 : z1)).ToArray(); }
    }
}
