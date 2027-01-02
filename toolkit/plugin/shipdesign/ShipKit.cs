// The tools that ship builders draw with: faces, bodies over an outline, bars, and the small things every warship carries (railings, doors, portholes, ladders, rafts, lamps, masts, directors, stand-in guns).
// A builder of a kind of ship inherits them. Metres; x to starboard, y over the keel, z ahead of her middle; Ready() gives a place in the part's axes. No calls into the game.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A place for a gun part: kind "big", "single", "twin", "forty" or "twenty"; way: degrees from ahead, to starboard.</summary>
    /// <summary>port, starboard: degrees it may turn to each side from way without aiming at its own ship. Worked out for heavy guns only (single, twin).</summary>
    public class GunPlace { public string kind; public Vector3 at; public float way, port = 180, starboard = 180; public int barrels, count = 1; public bool Heavy { get { return kind == "single" || kind == "twin"; } } }

    public class ShipModel
    {
        /// <summary>bottom, band, side, house (superstructure), deck (wood or steel of the flight deck), dark (openings, funnel tops), steel (bare decks, masts), line (markings), bronze.</summary>
        public Dictionary<string, PartMesh> skins = new Dictionary<string, PartMesh>(); public List<GunPlace> guns = new List<GunPlace>(); public List<Vector3[]> solids = new List<Vector3[]>();
        public HullForm form; public List<Vector3> isle;              // isle: corners of island and funnels, only while they are drawn for a test
        public float deck; public Vector3[] flat; public Vector3 island; public List<Vector3> screws = new List<Vector3>(), lifts = new List<Vector3>();
        public int Triangles { get { return skins.Values.Sum(m => m.triangles.Count / 3); } }
    }

    public abstract class ShipKit
    {
        protected readonly ShipModel m = new ShipModel(); protected readonly Dictionary<string, MeshKit> kits = new Dictionary<string, MeshKit>();
        protected static float F(double v) { return (float)v; }
        protected static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        /// <summary>A place in these axes as the part has it: x starboard, y ahead, z down.</summary>
        public static Vector3 Ready(Vector3 p) { return new Vector3(p.x, p.z, -p.y); }
        /// <summary>Turns what was drawn into the model's surfaces; the last thing a builder does.</summary>
        protected ShipModel Done() { foreach (var k in kits) { PartMesh q = k.Value.Ready(0, false, 32).paint; if (q != null && q.triangles.Count > 0) m.skins[k.Key] = q; } return m; }

        // what differs between kinds of ships and countries
        /// <summary>Whether life rafts hang on a wall that faces this way: here on both sides; on a carrier's island only away from the deck.</summary>
        protected virtual bool RaftsOn(Vector3 way) { return Mathf.Abs(way.x) > .7f; }
        /// <summary>Whether gun directors carry a radar on the roof.</summary>
        protected virtual bool RadarOnDirectors { get { return false; } }

        protected class Spot { public Vector3 at, way; }
        protected MeshKit Kit(string skin) { MeshKit k; if (!kits.TryGetValue(skin, out k)) kits[skin] = k = new MeshKit(); return k; }
        /// <summary>One flat face; out: any direction that points away from the solid. Its picture lies flat on it, in metres.</summary>
        protected void Face(string skin, Vector3 outside, params Vector3[] p)
        {
            Vector3 n = Vector3.zero; for (int i = 1; i + 1 < p.Length; i++) n += Vector3.Cross(p[i] - p[0], p[i + 1] - p[0]); if (n.sqrMagnitude < 1e-10f) return;
            var q = new Vector3[p.Length]; var t = new Vector2[p.Length]; float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z); bool turn = Vector3.Dot(n, outside) > 0;            // x is mirrored below, and with it the way round
            for (int i = 0; i < p.Length; i++) { Vector3 v = p[turn ? p.Length - 1 - i : i]; t[i] = ay >= ax && ay >= az ? new Vector2(v.x, v.z) : ax >= az ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y); q[i] = V(-v.x, v.y, v.z); }
            Kit(skin).Lay(q, t); if (m.isle != null) m.isle.AddRange(p);
        }
        protected void Box(string skin, float x0, float x1, float y0, float y1, float z0, float z1, string roof = null, bool under = true)
        {
            Prism(skin, new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) }, y0, y1, roof, under);
        }
        /// <summary>An upright body over an outline (x, z) that bulges nowhere inwards more than a little; its roof and floor are cut into triangles from the middle.</summary>
        protected void Prism(string skin, Vector2[] o, float y0, float y1, string roof = null, bool under = true, float shrink = 1, string foot = null)
        {
            int n = o.Length; Vector2 c = Vector2.zero; foreach (Vector2 p in o) c += p / n; Func<int, float, Vector3> at = (i, y) => { Vector2 p = y == y1 ? c + (o[i % n] - c) * shrink : o[i % n]; return V(p.x, y, p.y); };
            for (int i = 0; i < n; i++) { Vector2 a = o[i], b = o[(i + 1) % n], e = b - a; if (e.sqrMagnitude < 1e-8f) continue; var outward = new Vector2(e.y, -e.x); if (Area(o) < 0) outward = -outward; Face(skin, V(outward.x, 0, outward.y), at(i, y0), at(i + 1, y0), at(i + 1, y1), at(i, y1)); }
            for (int i = 0; i < n; i++) { Face(roof ?? skin, Vector3.up, V(c.x, y1, c.y), at(i, y1), at(i + 1, y1)); if (under) Face(foot ?? skin, -Vector3.up, V(c.x, y0, c.y), at(i, y0), at(i + 1, y0)); }
        }
        protected static float Area(Vector2[] o) { float s = 0; for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length]; s += a.x * b.y - b.x * a.y; } return s; }
        // a bar between two places
        protected void Bar(string skin, Vector3 a, Vector3 b, float thick, int around = 6, float end = -1)
        {
            if (end < 0) end = thick; Vector3 w = (b - a).normalized, s = Vector3.Cross(w, Mathf.Abs(w.y) < .8f ? Vector3.up : Vector3.right).normalized, u = Vector3.Cross(w, s);
            for (int i = 0; i < around; i++)
            {
                float p = 2 * Mathf.PI * i / around, q = 2 * Mathf.PI * (i + 1) / around; Vector3 e = s * Mathf.Cos(p) + u * Mathf.Sin(p), g = s * Mathf.Cos(q) + u * Mathf.Sin(q);
                Face(skin, e + g, a + e * thick / 2, a + g * thick / 2, b + g * end / 2, b + e * end / 2); Face(skin, w, b, b + e * end / 2, b + g * end / 2); Face(skin, -w, a, a + e * thick / 2, a + g * thick / 2);
            }
        }
        protected static Vector2[] Oval(float x, float z, float w, float l, int n = 16, float power = 3) { var o = new Vector2[n]; for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * (i + .5f) / n, c = Mathf.Cos(a), s = Mathf.Sin(a); o[i] = new Vector2(x + w / 2 * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 2 / power), z + l / 2 * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 2 / power)); } return o; }
        // one or more floors over each other: a wall, a dark row of windows and a walk with a low wall round it, rim times as wide
        protected void Rooms(float x, float z, float w, float l, float y, int floors, float high, float rim, float power = 2.7f) { for (int i = 0; i < floors; i++) { float k = 1 - .12f * i; Floor(x, z, w * k, l * k, y + i * high, high, true, power, rim); } }
        protected void Floor(float x, float z, float w, float l, float y, float high, bool windows, float power, float rim)
        {
            float a = y + high * .42f, b = y + high * .74f; if (windows) { Prism("house", Oval(x, z, w, l, 20, power), y, a, null, false); Prism("dark", Oval(x, z, w * .97f, l * .97f, 20, power), a, b, null, false); Panes(Oval(x, z, w, l, 20, power), a, b); } else { Prism("house", Oval(x, z, w, l, 20, power), y, b, null, false); Openings(Oval(x, z, w, l, 20, power), y, high * .5f, false); } Prism("house", Oval(x, z, w * rim, l * rim, 20, power), b, y + high, "steel"); if (rim > 1.09f) Rail(Oval(x, z, w * rim * .97f, l * rim * .97f, 20, power), y + high);
        }
        protected void Yard(float x, float y, float z, float half) { Bar("house", V(x - half, y, z), V(x + half, y, z), .22f, 4); foreach (int s in new[] { -1, 1 }) { Wire("steel", V(x + s * half, y, z), V(x + s * half, y + 1.7f, z), .07f); Box("steel", x + s * half * .6f - .14f, x + s * half * .6f + .14f, y + .1f, y + .5f, z - .14f, z + .14f); } }
        // three legs, or one when narrow, and a pole on top; the two rear legs stand lower
        protected void Mast(float x, float z, float foot, float top, float tip, float low, float spread = 1)
        {
            foreach (float[] leg in new[] { new[] { 0f, 0f }, new[] { -1.5f, -2.6f }, new[] { 1.5f, -2.6f } }) Bar("house", V(x + leg[0] * spread, leg[1] < 0 ? low : foot, z + leg[1] * spread), V(x, top, z), .7f, 6, .5f); Bar("house", V(x, top - 1, z), V(x, tip, z), .5f, 6, .2f); Yard(x, top - 3, z, 3.4f); Yard(x, top, z, 2.95f); Prism("house", Oval(x, z, 2.6f, 2.6f, 8, 2), top - .4f, top, "steel"); Rail(Oval(x, z, 2.5f, 2.5f, 8, 2), top);
            Func<float, float, Vector3> leg_ = (side, k) => Vector3.Lerp(V(x + side * 1.5f * spread, low, z - 2.6f * spread), V(x, top, z), k); for (int i = 0; i < 3; i++) { float k = .12f + .24f * i; Wire("house", leg_(-1, k), leg_(1, k), .16f); Wire("house", leg_(-1, k), leg_(1, k + .24f), .12f); Wire("house", leg_(1, k), leg_(-1, k + .24f), .12f); }
        }
        protected void Director(float x, float z, float y, float foot, float size = 1)
        {
            float a = y + foot, b = a + 1.5f * size, r = 2.3f * size; Bar("house", V(x, y, z), V(x, a, z), 2.4f * size, 12); Prism("house", Oval(x, z, 3.2f * size, 2.3f * size, 16, 4), a, b, null, true, .93f); Bar("house", V(x - r, a + .85f * size, z), V(x + r, a + .85f * size, z), .5f * size, 8); Ends(x, a + .85f * size, z, r, .36f * size);
            foreach (int s in new[] { -1, 1 }) Face("dark", Vector3.forward, V(x + s * .9f * size - .3f, a + .7f * size, z + 1.17f * size), V(x + s * .9f * size + .3f, a + .7f * size, z + 1.17f * size), V(x + s * .9f * size + .3f, a + 1.1f * size, z + 1.17f * size), V(x + s * .9f * size - .3f, a + 1.1f * size, z + 1.17f * size)); Bar("steel", V(x, b, z - .5f * size), V(x, b + .15f, z - .5f * size), .8f * size, 10);
            if (RadarOnDirectors) { Bar("steel", V(x, b, z), V(x, b + .5f, z), .3f, 6); foreach (int s in new[] { 0, 1 }) { float h = b + .45f + .75f * s; for (int i = 0; i < 4; i++) { float p = (-60 + 30 * i) * Mathf.Deg2Rad, q = p + 30 * Mathf.Deg2Rad; Vector3 e = V(0, h + .36f * Mathf.Sin(p), z + .4f - .36f * Mathf.Cos(p)), g = V(0, h + .36f * Mathf.Sin(q), z + .4f - .36f * Mathf.Cos(q)), half_ = V(1.2f, 0, 0); foreach (int t in new[] { -1, 1 }) Face("steel", V(0, 0, t), V(x, 0, 0) + e - half_, V(x, 0, 0) + e + half_, V(x, 0, 0) + g + half_, V(x, 0, 0) + g - half_); } } }      // two troughs over each other
        }
        // a wall breast high round a platform
        protected void Parapet(Vector2[] o, float y, float high)
        {
            Vector2 c = Vector2.zero; foreach (Vector2 p in o) c += p / o.Length; Func<Vector2, Vector2> inner = p => p - (p - c).normalized * .08f;      // both faces in one place would share their shading and turn black
            for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], b = o[(i + 1) % o.Length], g = new Vector2(b.y - a.y, a.x - b.x), p = inner(a), q = inner(b); if (Area(o) < 0) g = -g; var way = V(g.x, 0, g.y); Face("house", way, V(a.x, y, a.y), V(b.x, y, b.y), V(b.x, y + high, b.y), V(a.x, y + high, a.y)); Face("house", -way, V(p.x, y, p.y), V(q.x, y, q.y), V(q.x, y + high, q.y), V(p.x, y + high, p.y)); Face("house", Vector3.up, V(a.x, y + high, a.y), V(b.x, y + high, b.y), V(q.x, y + high, q.y), V(p.x, y + high, p.y)); }
        }
        /// <summary>Places along an outline, step apart, each with the way it faces.</summary>
        protected List<Spot> Walk(Vector2[] o, float y, float step)
        {
            float all = 0, gone = 0; for (int i = 0; i < o.Length; i++) all += (o[(i + 1) % o.Length] - o[i]).magnitude; int n = Mathf.Max(3, (int)(all / step + .5f)); float next = all / n / 2; bool turn = Area(o) < 0; var s = new List<Spot>();
            for (int i = 0; i < o.Length; i++) { Vector2 a = o[i], e = o[(i + 1) % o.Length] - a; float k = e.magnitude; if (k < 1e-4f) continue; var g = new Vector2(e.y, -e.x) / k; if (turn) g = -g; while (next <= gone + k && s.Count < n) { Vector2 p = a + e * ((next - gone) / k); s.Add(new Spot { at = V(p.x, y, p.y), way = V(g.x, 0, g.y) }); next += all / n; } gone += k; } return s;
        }
        protected Spot Aft(Vector2[] o) { return Walk(o, 0, .5f).OrderBy(s => s.at.z + Mathf.Abs(s.way.x)).First(); }
        // a flat plate on a wall, off in front of it
        protected void Plate(string skin, Spot s, float y, float w, float h, float off) { Vector3 c = s.at + s.way * off, u = Vector3.Cross(Vector3.up, s.way) * w / 2; c.y = y; Vector3 v = Vector3.up * h / 2; Face(skin, s.way, c - u - v, c + u - v, c + u + v, c - u + v); }
        protected void Port(Spot s, float y, float r) { Vector3 c = s.at + s.way * .04f, u = Vector3.Cross(Vector3.up, s.way); c.y = y; Face("dark", s.way, Enumerable.Range(0, 8).Select(i => c + u * r * Mathf.Cos(i * Mathf.PI / 4) + Vector3.up * r * Mathf.Sin(i * Mathf.PI / 4)).ToArray()); }
        protected void Ports(Vector2[] o, float y, float step) { foreach (Spot s in Walk(o, y, step)) Port(s, y, .2f); }
        /// <summary>Portholes eye high over the floor y, a steel door at every sixth place, and life rafts where RaftsOn says.</summary>
        protected void Openings(Vector2[] o, float y, float eye, bool rafts = true)
        {
            int i = 0; foreach (Spot s in Walk(o, y, 1.7f)) { int k = i++ % 6; if (k == 2) { Plate("dark", s, y + 1.05f, .98f, 2, .03f); Plate("house", s, y + 1.05f, .8f, 1.82f, .06f); } else if (rafts && k == 4 && RaftsOn(s.way)) { Raft(s, y + .75f); Raft(s, y + 2.05f); } else Port(s, y + eye, .2f); }
        }
        // an oval float with a net in it, hung on a wall
        protected void Raft(Spot s, float y)
        {
            Vector3 c = s.at, u = Vector3.Cross(Vector3.up, s.way); c.y = y; Func<int, float, float, Vector3> at = (i, k, off) => c + s.way * off + u * (Mathf.Cos(i * Mathf.PI / 5) * 1.15f * k) + Vector3.up * (Mathf.Sin(i * Mathf.PI / 5) * .6f * k);
            for (int i = 0; i < 10; i++) { Vector3 e = (at(i, 1, 0) + at(i + 1, 1, 0)) / 2 - c; Face("house", e, at(i, 1, .02f), at(i + 1, 1, .02f), at(i + 1, 1, .26f), at(i, 1, .26f)); Face("house", -e, at(i, .76f, .02f), at(i + 1, .76f, .02f), at(i + 1, .76f, .26f), at(i, .76f, .26f)); Face("house", s.way, at(i, 1, .26f), at(i + 1, 1, .26f), at(i + 1, .76f, .26f), at(i, .76f, .26f)); } Face("steel", s.way, Enumerable.Range(0, 10).Select(i => at(i, .78f, .08f)).ToArray());
        }
        // posts between the panes of a row of windows
        protected void Panes(Vector2[] o, float y0, float y1) { foreach (Spot s in Walk(o, y0, 1)) Plate("house", s, (y0 + y1) / 2, .2f, y1 - y0, .01f); }
        // three-sided, without ends
        protected void Wire(string skin, Vector3 a, Vector3 b, float thick)
        {
            Vector3 w = (b - a).normalized, s = Vector3.Cross(w, Mathf.Abs(w.y) < .8f ? Vector3.up : Vector3.right).normalized * thick / 2, u = Vector3.Cross(w, s); Func<int, Vector3> e = i => s * Mathf.Cos(i * 2 * Mathf.PI / 3) + u * Mathf.Sin(i * 2 * Mathf.PI / 3); for (int i = 0; i < 3; i++) Face(skin, e(i) + e(i + 1), a + e(i), a + e(i + 1), b + e(i + 1), b + e(i));
        }
        protected void Rail(Vector2[] o, float y) { List<Spot> s = Walk(o, y, 1.8f); for (int i = 0; i < s.Count; i++) { Vector3 a = s[i].at, b = s[(i + 1) % s.Count].at; Wire("steel", a, a + Vector3.up * 1.05f, .07f); foreach (float h in new[] { .55f, 1.05f }) Wire("steel", a + Vector3.up * h, b + Vector3.up * h, .05f); } }
        protected void Ladder(Spot s, float y0, float y1)
        {
            Vector3 c = s.at + s.way * .18f, u = Vector3.Cross(Vector3.up, s.way) * .25f; foreach (int k in new[] { -1, 1 }) Wire("steel", V(c.x, y0, c.z) + u * k, V(c.x, y1, c.z) + u * k, .07f); for (float h = y0 + .35f; h < y1; h += .35f) Wire("steel", V(c.x, h, c.z) - u, V(c.x, h, c.z) + u, .05f);
        }
        // triangular plates under a platform that stands out by far
        protected void Gussets(Vector2[] o, float y, float far) { foreach (Spot s in Walk(o, y, 2.2f)) { Vector3 u = Vector3.Cross(Vector3.up, s.way); foreach (int k in new[] { -1, 1 }) Face("house", u * k, s.at, s.at + s.way * far, s.at - Vector3.up * .9f); } }
        // a searchlight on its pedestal
        protected void Light(float x, float z, float y, Vector3 way) { way = way.normalized; Vector3 c = V(x, y + 1.35f, z); Bar("steel", V(x, y, z), V(x, y + .9f, z), .4f, 8); Bar("house", c - way * .4f, c + way * .45f, 1.15f, 12); Bar("line", c + way * .45f, c + way * .48f, .95f, 12); }
        // signal lines from a yard down to the signal deck
        protected void Halyards(float x, float y, float z, float low, float back) { for (int i = -1; i < 2; i++) Wire("steel", V(x + i * .45f, y, z), V(x + i * .25f, low, z + back), .035f); }
        // the glass at both ends of a range finder
        protected void Ends(float x, float y, float z, float half, float r) { foreach (int s in new[] { -1, 1 }) Face("dark", Vector3.forward, V(x + s * (half - .35f) - r / 2, y - r / 2, z + r * .8f), V(x + s * (half - .35f) + r / 2, y - r / 2, z + r * .8f), V(x + s * (half - .35f) + r / 2, y + r / 2, z + r * .8f), V(x + s * (half - .35f) - r / 2, y + r / 2, z + r * .8f)); }
        // men's range glasses on posts along a parapet
        protected void Posts(Vector2[] o, float y) { foreach (Spot s in Walk(o, y, 2)) { Bar("steel", s.at, s.at + Vector3.up * 1.2f, .22f, 6); Bar("dark", s.at + Vector3.up * 1.3f - s.way * .3f, s.at + Vector3.up * 1.3f + s.way * .3f, .32f, 6); } }
        // a director under a round hood
        protected void Hood(float x, float z, float y, float r, bool arms)
        {
            Bar("house", V(x, y, z), V(x, y + r * .8f, z), r * 1.3f, 12); float c = y + r * 1.5f; if (arms) { Bar("house", V(x - r * 1.55f, c, z), V(x + r * 1.55f, c, z), r * .34f, 8); Ends(x, c, z, r * 1.55f, r * .24f); } for (int i = 0; i < 5; i++) { float a = (-60 + 30 * i) * Mathf.Deg2Rad, b = a + 30 * Mathf.Deg2Rad; Slant("house", Oval(x, z, 2 * r * Mathf.Cos(a), 2 * r * Mathf.Cos(a), 14, 2), c + r * Mathf.Sin(a), Oval(x, z, Mathf.Max(.02f, 2 * r * Mathf.Cos(b)), Mathf.Max(.02f, 2 * r * Mathf.Cos(b)), 14, 2), c + r * Mathf.Sin(b), false); }
        }
        // the skin between two outlines at two heights, with or without the upper one filled
        protected void Slant(string skin, Vector2[] a, float y0, Vector2[] b, float y1, bool roof, string top = null)
        {
            int n = a.Length; Vector2 c = Vector2.zero, e = Vector2.zero; for (int i = 0; i < n; i++) { c += a[i] / n; e += b[i] / n; }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; Vector2 o = (a[i] + a[j]) / 2 - c, u = (b[i] + b[j]) / 2 - e; var way = V(o.x + u.x, 0, o.y + u.y); Vector3 p = V(a[i].x, y0, a[i].y), q = V(a[j].x, y0, a[j].y), s = V(b[j].x, y1, b[j].y), t = V(b[i].x, y1, b[i].y); Face(skin, way, p, q, s); Face(skin, way, p, s, t); if (roof) Face(top ?? skin, Vector3.up, V(e.x, y1, e.y), t, s);
            }
        }
        // a radar's net: a frame with bars
        protected void Net(float x, float y, float z, float w, float h, float foot)
        {
            Bar("house", V(x, foot, z), V(x, y, z), .4f); int r = Mathf.Max(3, (int)(h / .5f)), c = Mathf.Max(4, (int)(w / .6f)); for (int i = 0; i <= r; i++) { float e = y - h / 2 + h * i / r; Wire("steel", V(x - w / 2, e, z + .3f), V(x + w / 2, e, z + .3f), i % r == 0 ? .16f : .07f); } for (int i = 0; i <= c; i++) { float e = x - w / 2 + w * i / c; Wire("steel", V(e, y - h / 2, z + .3f), V(e, y + h / 2, z + .3f), i % c == 0 ? .16f : .07f); }
            foreach (int s in new[] { -1, 1 }) { Bar("steel", V(x, y, z), V(x + s * w * .3f, y + h * .3f, z + .3f), .14f, 4); Bar("steel", V(x, y, z), V(x + s * w * .3f, y - h * .3f, z + .3f), .14f, 4); }
        }
        // a stand-in of a gun: ahead, to its right and up of one that looks its own way; heavy and big: calibers in mm
        protected void Gun(GunPlace g, float heavy, float big)
        {
            float w = g.way * Mathf.Deg2Rad, s = Mathf.Sin(w), c = Mathf.Cos(w), q = heavy / 127; Func<float, float, float, Vector3> p = (a, b, up) => V(g.at.x + s * a + c * b, g.at.y + up, g.at.z + c * a - s * b);
            Action<string, float, float, float, float, float, float> box = (skin, a0, a1, b0, b1, y0, y1) => Prism(skin, new[] { p(a0, b0, 0), p(a0, b1, 0), p(a1, b1, 0), p(a1, b0, 0) }.Select(v => new Vector2(v.x, v.z)).ToArray(), g.at.y + y0, g.at.y + y1);
            Action<float, float, float> post = (r, y0, y1) => Prism("house", Oval(g.at.x, g.at.z, r * 2, r * 2, 14, 2), g.at.y + y0, g.at.y + y1);
            if (g.kind == "twin") { post(2 * q, 0, .4f); box("house", -2.4f * q, 2.3f * q, -2.1f * q, 2.1f * q, .3f, 3 * q); foreach (float b in new[] { -.45f, .45f }) Bar("steel", p(2 * q, b * q, 1.9f * q), p(6 * q, b * q, 2.4f * q), .26f * q, 8); }
            else if (g.kind == "single") { post(.9f * q, 0, 1.2f * q); box("steel", -q, .9f * q, -q, q, 1.1f * q, 2 * q); Bar("steel", p(-q, 0, 1.7f * q), p(4.2f * q, 0, 2.3f * q), .3f * q, 8); }
            else if (g.kind == "big")
            {
                q = big / 203; float wide = new[] { 0, 2.1f, 3.1f, 4.1f }[g.barrels]; post(2.5f * q, 0, .5f * q); box("house", -5 * q, 3.6f * q, -wide * q, wide * q, .4f * q, 3.6f * q);
                for (int i = 0; i < g.barrels; i++) { float b = (i - (g.barrels - 1) / 2f) * (g.barrels == 2 ? 2 : 1.6f) * q; Bar("steel", p(3 * q, b, 2.3f * q), p(13.5f * q, b, 3 * q), .55f * q, 10, .36f * q); }
            }
            else
            {
                bool four = g.kind == "forty"; for (int i = 0; i < g.count; i++)
                {
                    float b = (i - (g.count - 1) / 2f) * (four ? 2.9f : 1.5f); if (!four) { Bar("house", p(0, b, 0), p(0, b, 1.1f), .3f, 4); Bar("steel", p(-.4f, b, 1.1f), p(1.3f, b, 1.5f), .1f, 4); continue; }
                    Bar("house", p(0, b, 0), p(0, b, .9f), 1.6f, 8); box("steel", -.7f, .5f, b - 1, b + 1, .9f, 1.5f); foreach (float e in new[] { -.7f, -.45f, .45f, .7f }) Bar("steel", p(.4f, b + e, 1.3f), p(2.6f, b + e, 1.9f), .1f, 4);
                }
            }
        }
        protected void Blade(Vector3 p, float angle, float R, int turn)
        {
            float[][] st = { new[] { .16f, .22f, 55 }, new[] { .45f, .42f, 38 }, new[] { .75f, .46f, 28 }, new[] { .95f, .26f, 23 }, new[] { 1, .08f, 22 } }; var a = new List<Vector3>(); var b = new List<Vector3>(); float t = angle * Mathf.Deg2Rad; Vector3 away = V(Mathf.Cos(t), Mathf.Sin(t), 0), across = V(-Mathf.Sin(t), Mathf.Cos(t), 0) * turn;
            foreach (float[] s in st) { float w = s[2] * Mathf.Deg2Rad; Vector3 e = across * Mathf.Cos(w) + V(0, 0, Mathf.Sin(w)), c = p + away * s[0] * R; a.Add(c - e * s[1] * R / 2); b.Add(c + e * s[1] * R / 2); }
            for (int i = 0; i + 1 < a.Count; i++) { Vector3 n = Vector3.Cross(b[i] - a[i], a[i + 1] - a[i]).normalized * .05f; foreach (int s in new[] { -1, 1 }) Face("bronze", n * s, a[i] + n * s, b[i] + n * s, b[i + 1] + n * s, a[i + 1] + n * s); }
        }

        /// <summary>What hangs on a funnel: two steam pipes with a whistle ahead, a ladder aft, hoops, a walk with a railing at the share walk of its height, and a grating over the smoke.
        /// at(k, size): the funnel's outline at the share k of its height; x, z, w, l: its foot; lean and rake: how far its top stands to starboard and ahead of it; grow: the length above for a length of 1 below.</summary>
        protected void Trim(Func<float, float, Vector2[]> at, float x, float z, float w, float l, float foot, float high, float lean, float rake, float grow, float walk, bool hoops, bool grating)
        {
            Func<float, float, float, Vector3> skin_ = (k, side, e) => V(x + lean * k + side * w * .18f, Mathf.Lerp(foot, high, k), z + rake * k + e * (l * .5f * Mathf.Lerp(1, grow, k) + .16f)); foreach (int s in new[] { -1, 1 }) Bar("steel", skin_(.01f, s, 1), skin_(.985f, s, 1), .24f, 6); Bar("steel", skin_(.8f, 0, 1), skin_(.8f, 0, 1) + V(0, .9f, .35f), .4f, 8);
            for (float h = .03f; h < .97f; h += .4f / (high - foot)) Wire("steel", skin_(h, -.5f, -1), skin_(h, .5f, -1), .06f); foreach (float s in new[] { -.5f, .5f }) Wire("steel", skin_(.02f, s, -1), skin_(.98f, s, -1), .07f);
            if (hoops) foreach (float h in new[] { .25f, .5f }) Prism("house", at(h, 1.015f), Mathf.Lerp(foot, high, h), Mathf.Lerp(foot, high, h) + .12f); float wy = Mathf.Lerp(foot, high, walk); Vector2[] ring = at(walk, 1.12f); Prism("steel", ring, wy, wy + .12f); Rail(ring, wy + .12f);
            if (grating) { float gx = x + lean, gz = z + rake, gw = w * .36f * (grow < 1 ? .92f : 1), gl = l * grow * .36f; for (float e = -gl; e <= gl; e += .8f) Wire("steel", V(gx - gw, high + .16f, gz + e), V(gx + gw, high + .16f, gz + e), .12f); Wire("steel", V(gx, high + .2f, gz - gl), V(gx, high + .2f, gz + gl), .16f); }
        }
    }
}
