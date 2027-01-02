// A gun for a ship's deck: one or two barrels of 100 to 150 mm on a mount that stands on the deck, behind a shield or in a closed house. Its rules (the other half of GunDesign) and its shape.
// Ship guns have a table of their own, because a ship carries guns that are far longer and heavier than an aircraft's: docs/research/ship-gun-figures.md has every real figure and its source.
// Axes of the shape: y up from the deck, z along the guns, x to the right; the plugin turns it into the part's. Metres. No Unity scene: tests run it alone.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public partial class GunDesign
    {
        // columns as in Real. Filling of 102 and 120 mm: ESTIMATE, the source gives none. Whole round of 120, 127 and 150 mm: shell and cartridge added up
        static readonly float[][] Naval = { new[] { 102, 45, 811, 15.88f, 1.6f, 16, 2040, 28.8f }, new[] { 120, 45, 808, 22.68f, 2.3f, 12, 3100, 36.5f }, new[] { 127, 38, 792, 25, 3.3f, 17, 1810, 37.7f }, new[] { 150, 48, 835, 45.3f, 4.0f, 8, 7200, 68.8f } };
        /// <summary>box: American closed house; slope: Japanese; round: other closed ones; shield: open at the back; bare: a small shield, as until 1920.</summary>
        public static readonly string[] Houses = { "box", "slope", "round", "shield", "bare" };
        public const float SmallestNaval = 100, LargestNaval = 150, LargestLight = 120, Skyward = 80;    // above LargestLight a ship gun is an option of its own to research; from Skyward up the mount is made against aircraft

        public string house = "shield";
        public static bool OnShip(string on) { return on == "ship"; }
        public bool Ship { get { return OnShip(mount); } }
        public bool Housed { get { return house == "box" || house == "slope" || house == "round"; } }
        /// <summary>Made to fire at aircraft too: it aims steeply, turns faster and is loaded at every angle.</summary>
        public bool High { get { return tilt >= Skyward; } }
        /// <summary>Everything on the mount grows with the caliber; 1 at 127 mm.</summary>
        public float Size { get { return cal / 127; } }

        void TidyShip()
        {
            era = Mathf.Clamp(era, 0, 4); cal = Mathf.Round(Mathf.Clamp(cal, SmallestNaval, LargestNaval)); bar = Mathf.Clamp(Mathf.Round(bar * 10) / 10, 30, 60); nx = Mathf.Clamp(nx, 1, 2); ny = 1; gx = Mathf.Round(Size * 1000) / 1000; gy = .2f;
            muz = "plain"; cool = "bare"; feed = "hand"; side = "both"; ring = 1; drum = 10; trace = trace <= 0 ? 0 : Mathf.Clamp(trace, 1, 10); drive = One(Drives, drive, "elec"); house = One(Houses, house, "shield"); tilt = Mathf.Clamp(Mathf.Round(tilt), 20, 85);
            var order = belt.Split(',').Where(r => r == "HE" || r == "AP").Take(10).ToArray(); belt = order.Length > 0 ? string.Join(",", order) : "HE";
        }

        float[][] Table { get { return Ship ? Naval : Real; } }
        // a longer barrel gains more here than with the light guns: 792 m/s at 38 calibers and 915 at 50 (127 mm, American and Japanese)
        float NavalSpeed { get { return Between(2) * Mathf.Sqrt(Longer); } }
        /// <summary>Rounds a minute of one barrel. The same rule as in the destroyer designer (DestroyerDesign.Rate).</summary>
        float NavalRate { get { return (High ? Housed ? 17 : 14 : 8.5f) * Mathf.Pow(127 / cal, .6f); } }
        /// <summary>Tonnes of the whole mount with its guns. The same rule as in the destroyer designer (DestroyerDesign.Mount), which gives this weight up when the mount is put on deck.</summary>
        public float MountTonnes { get { return 9.5f * Mathf.Pow(cal / 120, 3) * (High ? 1.25f : 1) * (Housed ? 1.3f : 1) * (nx > 1 ? 2.35f : 1); } }
        /// <summary>Degrees a second, to the side and up. Real ones: American 127 mm 29 to 34 and 15 to 18, British twin 102 mm 15 to 20, twin 120 mm 10, German 150 mm 8, Japanese twin 127 mm 4 to 6.</summary>
        public Vector2 Swing
        {
            get
            {
                int i = Mathf.Max(0, Array.IndexOf(Drives, drive)); float more = High && i < 2 ? 1.7f : 1, heavy = Mathf.Sqrt(127 / cal);
                return new Vector2(new[] { 6f, 10, 30 }[i] * more * (nx > 1 ? .85f : 1) * heavy, new[] { 7f, 9, 16 }[i] * (High && i < 2 ? 1.5f : 1) * heavy);
            }
        }
        /// <summary>For BDArmory, m: how far it looks for a target (its shells live until they have flown about that far, and lose much of their speed on the way), and how far it opens fire.</summary>
        public const float NavalSight = 16000, NavalReach = 9000;

        GunFigures NavalFigures()
        {
            float kg = MountTonnes * 1000; Vector2 swing = Swing;
            return new GunFigures { rate = Rate, hot = 0, ready = 0, share = 1, spread = Mathf.Tan(Deviation * Mathf.Deg2Rad) * 1.285f * 300, kg = kg, cost = 180 * MountTonnes, turn = swing.x, up = tilt,
                hits = 20 * Mathf.Sqrt(kg) * (Housed ? 1 : .7f) };       // hit points: a guess. Small bombs beside it and machine guns don't finish it, a bomb on it does
        }
    }

    /// <summary>Meshes in the part's own places. stand doesn't move; house, steel, dark turn; cradle tilts round the pivot; guns, bores tilt and run back. Those that tilt are measured from the pivot.</summary>
    public class ShipMountModel
    {
        public PartMesh stand = new PartMesh(), house = new PartMesh(), steel = new PartMesh(), dark = new PartMesh(), cradle = new PartMesh(), guns = new PartMesh(), bores = new PartMesh();
        public Vector3 pivot; public float least, recoil, across; public List<Vector3> muzzles = new List<Vector3>(), ejects = new List<Vector3>(); public Vector3[] body, barrels;      // body, barrels: corners of the collision shapes; across: the circle that the mount needs to turn, m
        public IEnumerable<PartMesh> All { get { return new[] { stand, house, steel, dark, cradle, guns, bores }; } }
        public int Triangles { get { return All.Sum(m => m.triangles.Count) / 3; } }
    }

    public static class ShipMountBuilder
    {
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }

        // flat face, whichever way its corners were listed; its place on the picture in metres, as on the ships' own surfaces
        static void Face(PartMesh m, Vector3 way, params Vector3[] p)
        {
            Vector3 n = Vector3.zero; for (int i = 1; i < p.Length - 1; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); if (n.magnitude < 1e-4f) return; n = n.normalized; if (Vector3.Dot(n, way) < 0) { Array.Reverse(p); n = n * -1; }
            Vector3 up = Mathf.Abs(n.y) < .8f ? Vector3.up : Vector3.forward; up = (up - n * Vector3.Dot(up, n)).normalized; Vector3 aside = Vector3.Cross(up, n); int at = m.vertices.Count;
            foreach (Vector3 c in p) { m.vertices.Add(c); m.normals.Add(n); m.uv.Add(new Vector2(Vector3.Dot(c, aside), Vector3.Dot(c, up))); }
            for (int i = 1; i < p.Length - 1; i++) { m.triangles.Add(at); m.triangles.Add(at + i); m.triangles.Add(at + i + 1); }
        }

        // a round bar from a to b, closed at both ends; w, e: how thick it is at its start and end
        static void Bar(PartMesh m, Vector3 a, Vector3 b, float w, float e, int around = 12)
        {
            Vector3 way = (b - a).normalized, s = Vector3.Cross(Mathf.Abs(way.y) < .8f ? Vector3.up : Vector3.forward, way).normalized, t = Vector3.Cross(way, s); var ca = new Vector3[around]; var cb = new Vector3[around]; int at = m.vertices.Count; float long_ = (b - a).magnitude;
            for (int i = 0; i <= around; i++)
            {
                float q = 2 * Mathf.PI * i / around; Vector3 o = s * Mathf.Cos(q) + t * Mathf.Sin(q); if (i < around) { ca[i] = a + o * (w / 2); cb[i] = b + o * (e / 2); }
                foreach (int k in new[] { 0, 1 }) { m.vertices.Add((k == 0 ? a : b) + o * ((k == 0 ? w : e) / 2)); m.normals.Add(o); m.uv.Add(new Vector2(q * w / 2, k * long_)); }
            }
            for (int i = 0; i < around; i++) { int j = at + 2 * i; foreach (int k in new[] { j, j + 1, j + 3, j, j + 3, j + 2 }) m.triangles.Add(k); }
            // the order of the first face decides for all: turned round if it looks inwards
            Vector3 look = Vector3.Cross(m.vertices[at + 1] - m.vertices[at], m.vertices[at + 3] - m.vertices[at]); if (Vector3.Dot(look, m.normals[at]) < 0) for (int i = m.triangles.Count - 6 * around; i < m.triangles.Count; i += 3) { int k = m.triangles[i + 1]; m.triangles[i + 1] = m.triangles[i + 2]; m.triangles[i + 2] = k; }
            Face(m, way * -1, ca); Face(m, way, cb);
        }

        static void Box(PartMesh m, Vector3 low, Vector3 high)
        {
            foreach (int k in new[] { 0, 1, 2 }) foreach (bool far in new[] { false, true })
            {
                Func<bool, bool, Vector3> c = (p, q) => k == 0 ? V(far ? high.x : low.x, p ? high.y : low.y, q ? high.z : low.z) : k == 1 ? V(p ? high.x : low.x, far ? high.y : low.y, q ? high.z : low.z) : V(p ? high.x : low.x, q ? high.y : low.y, far ? high.z : low.z);
                Face(m, V(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0) * (far ? 1 : -1), c(false, false), c(true, false), c(true, true), c(false, true));
            }
        }

        /// <summary>A closed house: outline from the side as places (along, height, half width), from the foot of the back wall over the roof to the foot of the front.</summary>
        static void House(ShipMountModel m, float q, Vector3[] o)
        {
            Vector3 middle = V(0, 1.4f * q, 0); var body = new List<Vector3>();
            for (int i = 0; i < o.Length - 1; i++) { Vector3 a = V(o[i].z, o[i].y, o[i].x) * q, b = V(o[i + 1].z, o[i + 1].y, o[i + 1].x) * q; Vector3 n = Vector3.Cross(b - a, Vector3.right); if (Vector3.Dot(n, (a + b) / 2 - V((a.x + b.x) / 2, middle.y, middle.z)) < 0) n = n * -1; Face(m.house, n, a, b, V(-b.x, b.y, b.z), V(-a.x, a.y, a.z)); }
            // the sides in level strips, so that they have no creases where they get narrower
            float[] levels = o.Select(c => c.y).Distinct().OrderBy(y => y).ToArray(); var rear = new Vector3[levels.Length]; var front = new Vector3[levels.Length];
            for (int k = 0; k < levels.Length; k++)
            {
                rear[k] = V(99, 0, 0); front[k] = V(-99, 0, 0);
                for (int i = 0; i < o.Length; i++) { Vector3 a = o[i], b = o[(i + 1) % o.Length]; if (levels[k] < Mathf.Min(a.y, b.y) - 1e-4f || levels[k] > Mathf.Max(a.y, b.y) + 1e-4f) continue; foreach (Vector3 c in Mathf.Abs(a.y - b.y) < 1e-4f ? new[] { a, b } : new[] { Vector3.Lerp(a, b, (levels[k] - a.y) / (b.y - a.y)) }) { if (c.x < rear[k].x) rear[k] = c; if (c.x > front[k].x) front[k] = c; } }
            }
            foreach (int s in new[] { -1, 1 })
            {
                Func<Vector3, Vector3> at = c => V(s * c.z, c.y, c.x) * q; foreach (Vector3 c in o) body.Add(at(c)); for (int k = 0; k < levels.Length - 1; k++) { Face(m.house, V(s, 0, 0), at(rear[k]), at(front[k]), at(front[k + 1])); Face(m.house, V(s, 0, 0), at(rear[k]), at(front[k + 1]), at(rear[k + 1])); }
            }
            m.body = body.ToArray();
        }

        // where a line from the pivot, looking up by so many degrees, leaves the outline; the part of the outline it goes through
        static bool Leaves(Vector3[] o, float q, float lift, float degrees, out Vector3 at, out Vector3 n)
        {
            at = n = Vector3.zero; float best = -1, c = Mathf.Cos(degrees * Mathf.Deg2Rad), s = Mathf.Sin(degrees * Mathf.Deg2Rad);
            for (int i = 0; i < o.Length - 1; i++)
            {
                float az = o[i].x * q, ay = o[i].y * q - lift, bz = o[i + 1].x * q, by = o[i + 1].y * q - lift, dz = bz - az, dy = by - ay, k = c * dy - s * dz; if (Mathf.Abs(k) < 1e-7f) continue;
                float far = (az * dy - ay * dz) / k, along = (az * s - ay * c) / k; if (along < -1e-4f || along > 1.0001f || far <= best) continue; best = far; at = V(0, lift + far * s, far * c); n = V(0, dz, -dy).normalized; if (n.y * s + n.z * c < 0) n = n * -1;
            }
            return best > 0;
        }

        /// <summary>A closed house from the side, at 127 mm: along, height, half width. Null for an open mount. from: where the barrels come out.</summary>
        public static Vector3[] Outline(GunDesign d, out float from)
        {
            bool two = d.nx > 1; float w = two ? 2.25f : 1.55f, b = two ? 2.7f : 2.25f, k = two ? 1 : .72f; from = 1;
            if (d.house == "box") { from = b - .35f; return new[] { V(-b, .28f, w), V(-b, 2.35f, w), V(-b + .45f, 2.85f, w - .3f), V(1.1f, 2.85f, w - .3f), V(b - .45f, 2.3f, w - .08f), V(b - .1f, 1, w), V(b - .1f, .28f, w) }; }
            if (d.house == "slope") { from = 2.1f; return new[] { V(-2.7f, .28f, 1.75f * k), V(-2.8f, 2, 1.8f * k), V(-2.3f, 2.6f, 1.5f * k), V(.9f, 2.75f, 1.5f * k), V(2, 2.2f, 1.7f * k), V(2.5f, 1.1f, 1.85f * k), V(2.4f, .28f, 1.85f * k) }; }
            if (d.house == "round") { from = 1.75f; return new[] { V(-b, .28f, w * .8f), V(-b - .1f, 2.2f, w * .8f), V(-b + .6f, 2.7f, w * .7f), V(.7f, 2.75f, w * .8f), V(1.9f, 2, w), V(2.1f, .28f, w) }; }
            return null;
        }

        public static ShipMountModel Build(GunDesign d)
        {
            var m = new ShipMountModel(); float q = d.Size, bore = d.cal / 1000, len = d.Barrel, lift = 1.55f * q; bool two = d.nx > 1, high = d.High; float[] bs = two ? new[] { -.5f * q, .5f * q } : new[] { 0f }; float w = two ? 2.25f : 1.55f, b = two ? 2.7f : 2.25f, wide = (two ? 4.1f : 3.1f) * q;
            m.pivot = V(0, lift, 0); m.recoil = .0033f * d.cal;  Bar(m.stand, V(0, -.05f, 0), V(0, .28f * q, 0), wide, wide, 24);
            float from; Vector3[] o = Outline(d, out from); if (d.house == "slope") for (int i = 0; i < bs.Length; i++) bs[i] *= 1.05f;
            from *= q; float end = from + len * .8f, start = (o == null ? -1.2f : .35f) * q;
            foreach (float x in bs)
            {
                float knee = Mathf.Lerp(from, end, .42f); Bar(m.guns, V(x, 0, start), V(x, 0, knee), bore * 2.3f, bore * 1.9f, 14); Bar(m.guns, V(x, 0, knee), V(x, 0, end), bore * 1.75f, bore * 1.45f, 14); Bar(m.bores, V(x, 0, end), V(x, 0, end + .015f), bore * .95f, bore * .95f, 10);
                Bar(m.bores, V(x, 0, from - .25f * q), V(x, 0, from + .28f * q), bore * 3.0f, bore * 2.5f, 12); m.muzzles.Add(V(x, 0, end + .02f)); m.ejects.Add(V(x, .1f * q, o == null ? -1.5f * q : -.6f * q));
            }
            m.least = -Mathf.Floor(Mathf.Min(d.Housed ? 10 : 7, Mathf.Asin((lift - bore - .05f) / end) * Mathf.Rad2Deg)); float half = bs.Max() + bore * 1.5f; m.barrels = new[] { -half, half }.SelectMany(x => new[] { -bore, bore }.SelectMany(y => new[] { o == null ? start : from, end }.Select(z => V(x, y, z)))).ToArray(); m.across = Mathf.Max(end, 2.9f * q);
            if (o != null)
            {
                House(m, q, o);
                // dark slots in front and roof, as far up as the guns aim
                foreach (float x in bs)
                {
                    Vector3 a = Vector3.zero, na = Vector3.zero; bool on = false; for (float g = m.least; ; g = Mathf.Min(g + 2.5f, d.tilt))
                    {
                        Vector3 c, n; if (Leaves(o, q, lift, g, out c, out n)) { if (on) { float r = bore * 1.9f; Vector3 p = a + n * .02f, e = c + n * .02f; Face(m.dark, n, V(x - r, p.y, p.z), V(x + r, p.y, p.z), V(x + r, e.y, e.z), V(x - r, e.y, e.z)); } a = c; on = true; } if (g >= d.tilt) break;
                    }
                }
                // a door in the back, sight hoods on the roof
                float back = (d.house == "box" ? -b : d.house == "slope" ? -2.8f : -b - .1f) * q; Action<PartMesh, float, float, float> plate = (k, pw, ph, off) => Face(k, V(0, 0, -1), V(-pw / 2, 1.25f * q - ph / 2, back - off), V(pw / 2, 1.25f * q - ph / 2, back - off), V(pw / 2, 1.25f * q + ph / 2, back - off), V(-pw / 2, 1.25f * q + ph / 2, back - off)); plate(m.dark, .85f * q, 1.55f * q, .03f + .06f * q); plate(m.house, .7f * q, 1.4f * q, .06f + .06f * q);
                float aside = two ? .5f * w : .72f * w - .3f; if (two) aside = Mathf.Max(aside, .5f + .3f + 1.9f * bore / q + .02f); foreach (int s in new[] { -1, 1 }) Bar(m.house, V(s * aside * q, 2.6f * q, .3f * q), V(s * aside * q, 3.0f * q, .3f * q), .5f * q, .4f * q, 10); return m;
            }
            // open: pedestal, cradle and breech, a shield in front, its wings and roof
            float u = two ? 1.85f : 1.2f; Bar(m.steel, V(0, .2f * q, 0), V(0, 1.2f * q, 0), (two ? 1.9f : 1.15f) * q, .9f * q, 14);
            foreach (float x in bs) { Bar(m.cradle, V(x, -.05f * q, -.9f * q), V(x, 0, .9f * q), .46f * q, .46f * q, 10); Bar(m.bores, V(x, -.03f * q, -1.45f * q), V(x, -.03f * q, -1.1f * q), .56f * q, .56f * q, 10); }
            bool bare = d.house == "bare"; float deep = bare ? -.1f : -.95f, tall = bare ? 2.0f : 2.45f; Action<Vector3, Vector3[]> both = (way, c) => { Face(m.house, way, c.Select(k => k + V(k.x < 0 ? -.04f : .04f, k.y > 1.5f * q ? .04f : 0, k.z > .9f * q ? .04f : 0)).ToArray()); Face(m.steel, way * -1, c.ToArray()); };      // 4 cm thick: outer corners stay together
            Vector3 lean = V(0, .25f, 1); both(lean, new[] { V(-u, .45f, 1.35f) * q, V(u, .45f, 1.35f) * q, V(u * .92f, tall, .95f) * q, V(-u * .92f, tall, .95f) * q });
            foreach (int s in new[] { -1, 1 }) both(V(s, 0, 0), bare ? new[] { V(s * u, .45f, 1.35f) * q, V(s * u * .92f, tall, .95f) * q, V(s * u * 1.05f, tall * .9f, .3f) * q, V(s * u * 1.1f, .5f, .5f) * q } : new[] { V(s * u, .45f, 1.35f) * q, V(s * u * .92f, tall, .95f) * q, V(s * u, tall * .96f, deep) * q, V(s * u * 1.06f, .5f, deep * .55f) * q });
            // steeply aiming guns have no roof over the breech: the barrels would go through it
            if (!bare && !high) both(Vector3.up, new[] { V(-u * .92f, tall, .95f) * q, V(u * .92f, tall, .95f) * q, V(u, tall * .96f, deep) * q, V(-u, tall * .96f, deep) * q });
            Vector3 front = lean.normalized * .07f; foreach (float x in bs) { float r = bore * 1.9f / q, x0 = x / q, y1 = Mathf.Min(tall, 1.55f + Mathf.Tan(Mathf.Min(60, d.tilt) * Mathf.Deg2Rad) * 1.05f); Func<float, float, Vector3> p = (a, y) => V(a, y, Mathf.Lerp(1.35f, .95f, (y - .45f) / (tall - .45f))) * q + front; Face(m.dark, lean, p(x0 - r, 1.3f), p(x0 + r, 1.3f), p(x0 + r, y1), p(x0 - r, y1)); }
            foreach (int s in new[] { -1, 1 }) { float e = (two ? 1.3f : .75f) * s; Func<float, float, Vector3> p = (a, y) => V(a, y, Mathf.Lerp(1.35f, .95f, (y - .45f) / (tall - .45f))) * q + front; Face(m.dark, lean, p(e - .16f, 1.55f), p(e + .16f, 1.55f), p(e + .16f, 1.87f), p(e - .16f, 1.87f)); Bar(m.steel, V(s * u * .62f, .28f, -.3f) * q, V(s * u * .62f, 1.1f, -.3f) * q, .25f * q, .25f * q, 8); }
            m.body = new[] { -1, 1 }.SelectMany(s => new[] { V(s * u, .28f, 1.35f), V(s * u * .92f, tall, .95f), V(s * u, tall * .9f, bare ? 0 : deep), V(s * u, .28f, -.9f) }.Select(c => c * q)).ToArray(); return m;
        }
    }
}
