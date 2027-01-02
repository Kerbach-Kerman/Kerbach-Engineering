// Trial, not part of the mod: can ONE rigid hull with compartments that exist only as numbers flood, list, capsize and sink like a real ship?
// The water's push comes from the mod's own WaterHull.cs, unchanged. New here: Flooding. Hull axes: x starboard, y forward, z down, origin on the keel amidships.
// run.sh REPO. Units: metres, seconds, tonnes, kilonewtons. ESTIMATE marks figures without a source.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using KerbachEngineering.Water;
using UnityEngine;

public class Ship
{
    public string name; public float L, B, T, D, mass, GM, armorDeck;          // D: keel to the hangar deck, where the watertight hull ends
    public float[] lanes; public int bays; public float doors, flat, pumps;     // doors: leak of a bulkhead in m2. flat: leak between lanes above the armor deck. pumps: t/s
    public float full;                                                          // found so that the hull carries the ship's weight at its draft
    public float Half(float y, float h)                                         // half width at height h over the keel
    {
        float u = Mathf.Min(1, Mathf.Abs(y) / (L / 2)); if (h < 0 || h > D) return 0;
        float plan = 1 - Mathf.Pow(u, full), fine = .10f + .8f * u * u * u; return B / 2 * plan * Mathf.Pow(Mathf.Clamp(h / (T * .9f), 0.0001f, 1), fine);
    }
    public WaterHull Hull(int strips)
    {
        const int N = 48, M = 12; var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= N; i++) { float y = L / 2 - L * i / N; for (int k = 0; k <= M; k++) { float h = D * Mathf.Pow((float)k / M, 1.6f); v.Add(new Vector3(Mathf.Max(.01f, Half(y, h)), y, -h)); } for (int k = M; k >= 0; k--) { Vector3 p = v[v.Count - 1 - 2 * (M - k)]; v.Add(new Vector3(-p.x, p.y, p.z)); } }
        int R = 2 * (M + 1);
        for (int i = 0; i < N; i++) for (int k = 0; k < R; k++) { int a = i * R + k, b = i * R + (k + 1) % R, c = a + R, d = b + R; t.AddRange(new[] { a, b, c, b, d, c }); }
        for (int k = 1; k + 1 < R; k++) { t.AddRange(new[] { 0, k + 1, k }); t.AddRange(new[] { N * R, N * R + k, N * R + k + 1 }); }
        // wound outwards
        double six = 0; for (int i = 0; i < t.Count; i += 3) six += Vector3.Dot(v[t[i]], Vector3.Cross(v[t[i + 1]], v[t[i + 2]]));
        if (six < 0) for (int i = 0; i < t.Count; i += 3) { int s = t[i]; t[i] = t[i + 1]; t[i + 1] = s; }
        return WaterHull.From(v, t, strips);
    }
}

public class Room
{
    public int bay, lane, deck; public Vector3 lo, hi; public Vector3[] points; public float volume, water, hole, open, head, level; public Vector3 holeAt, openAt, centre; public float[] high;
    public float Fill { get { return volume > 0 ? water / volume : 0; } }
}
public class Link { public Room a, b; public float area; public Vector3 at; }

public class Flooding
{
    public static float Permeable = .7f; const float Cd = .6f;                               // ESTIMATE: share of a room that water can fill (.85 is usual for an empty engine room; tanks are often full already); the usual sharp-edged hole
    public readonly List<Room> rooms = new List<Room>(); public readonly List<Link> links = new List<Link>(); readonly Ship s; public bool power = true;
    public Flooding(Ship s)
    {
        this.s = s; var at = new Dictionary<string, Room>(); int lanes = s.lanes.Length - 1;
        for (int b = 0; b < s.bays; b++) for (int l = 0; l < lanes; l++) for (int d = 0; d < 2; d++)
        {
            float y0 = -s.L / 2 + s.L * b / s.bays, y1 = y0 + s.L / s.bays, h0 = d == 0 ? 0 : s.armorDeck, h1 = d == 0 ? s.armorDeck : s.D;
            var r = new Room { bay = b, lane = l, deck = d, lo = new Vector3(s.lanes[l] * s.B / 2, y0, h0), hi = new Vector3(s.lanes[l + 1] * s.B / 2, y1, h1) }; var p = new List<Vector3>();
            const int X = 4, Y = 3, Z = 6;
            for (int i = 0; i < X; i++) for (int j = 0; j < Y; j++) for (int k = 0; k < Z; k++)
            { var q = new Vector3(Mathf.Lerp(r.lo.x, r.hi.x, (i + .5f) / X), Mathf.Lerp(y0, y1, (j + .5f) / Y), Mathf.Lerp(h0, h1, (k + .5f) / Z)); if (Mathf.Abs(q.x) < s.Half(q.y, q.z)) p.Add(new Vector3(q.x, q.y, -q.z)); }
            if (p.Count == 0) continue;
            r.points = p.ToArray(); r.high = new float[p.Count]; r.volume = (r.hi.x - r.lo.x) * (y1 - y0) * (h1 - h0) * p.Count / (X * Y * Z) * Permeable;
            if (d == 1) { r.open = 1.5f; r.openAt = new Vector3((r.lo.x + r.hi.x) / 2, (y0 + y1) / 2, -s.D); }          // hatches and lifts in the hangar deck. ESTIMATE
            rooms.Add(r); at[b + "," + l + "," + d] = r;
        }
        Action<Room, int, int, int, float> join = (r, b, l, d, area) => { Room o; if (area > 0 && at.TryGetValue(b + "," + l + "," + d, out o)) links.Add(new Link { a = r, b = o, area = area, at = (Mid(r) + Mid(o)) / 2 }); };
        foreach (Room r in rooms.ToArray()) { join(r, r.bay + 1, r.lane, r.deck, s.doors); join(r, r.bay, r.lane + 1, r.deck, r.deck == 1 ? s.flat : s.doors); if (r.deck == 0) join(r, r.bay, r.lane, 1, s.doors * 3); }
    }
    static Vector3 Mid(Room r) { Vector3 m = Vector3.zero; foreach (Vector3 p in r.points) m += p; return m / r.points.Length; }

    /// <summary>A hole in the side or bottom: every outer room it touches is open to the sea.</summary>
    public void Hit(bool starboard, float y, float h, float length, float height, int inward)
    {
        foreach (Room r in rooms)
        {
            int lanes = s.lanes.Length - 1, deep = starboard ? lanes - 1 - r.lane : r.lane; if (deep > inward) continue;
            float along = Mathf.Min(r.hi.y, y + length / 2) - Mathf.Max(r.lo.y, y - length / 2), tall = Mathf.Min(r.hi.z, h + height / 2) - Mathf.Max(r.lo.z, h - height / 2); if (along <= 0 || tall <= 0) continue;
            r.hole += along * tall * (deep == 0 ? 1 : .05f); r.holeAt = new Vector3((starboard ? 1 : -1) * s.Half(y, h), Mathf.Clamp(y, r.lo.y, r.hi.y), -Mathf.Clamp(h, r.lo.z, r.hi.z));
        }
    }

    // up in hull axes, height of the hull's origin over the sea
    public void Step(Vector3 up, float height, float dt)
    {
        foreach (Room r in rooms)
        {
            float top = float.MinValue, low = float.MaxValue; int n = r.points.Length;
            bool touched = r.water > 0 || r.hole > 0 || r.open > 0;
            if (!touched) { r.head = float.MinValue; continue; }
            for (int i = 0; i < n; i++) { float q = Vector3.Dot(r.points[i], up) + height; r.high[i] = q; if (q > top) top = q; if (q < low) low = q; }
            if (r.water <= 0) { r.level = r.head = low; r.centre = r.points[0]; continue; }
            // the level under which this much of the room lies: free surface at any angle, without sorting
            float from = low, to = top, want = r.Fill * n;
            for (int k = 0; k < 10; k++) { float m = (from + to) / 2, c = 0, soft = Mathf.Max(.05f, (top - low) / 12); for (int i = 0; i < n; i++) c += Mathf.Clamp01((m - r.high[i]) / soft + .5f); if (c < want) from = m; else to = m; }
            r.level = (from + to) / 2; float sum = 0; Vector3 at = Vector3.zero; float edge = Mathf.Max(.05f, (top - low) / 12);
            for (int i = 0; i < n; i++) { float w = Mathf.Clamp01((r.level - r.high[i]) / edge + .5f); at += r.points[i] * w; sum += w; }
            r.centre = sum > 0 ? at / sum : r.points[0];
            r.head = r.Fill > .985f ? Mathf.Max(r.level, Mathf.Min(0, r.hole > 0 ? 0 : r.head - .02f)) : r.level;
        }
        foreach (Room r in rooms) { Sea(r, r.hole, r.holeAt, up, height, dt); Sea(r, r.open, r.openAt, up, height, dt); }
        foreach (Link l in links)
        {
            if (l.a.water <= 0 && l.b.water <= 0) continue;
            float sill = Vector3.Dot(l.at, up) + height, ha = l.a.water > 0 ? Mathf.Max(sill, l.a.head) : sill, hb = l.b.water > 0 ? Mathf.Max(sill, l.b.head) : sill, d = ha - hb; if (Mathf.Abs(d) < .01f) continue;
            Room giver = d > 0 ? l.a : l.b, taker = d > 0 ? l.b : l.a; d = Mathf.Abs(d);
            float flow = Mathf.Min(Cd * l.area * Mathf.Sqrt(2 * 9.81f * d) * dt, .05f * Mathf.Min(giver.volume, taker.volume));
            flow = Mathf.Min(flow, Mathf.Min(giver.water, taker.volume - taker.water)); giver.water -= flow; taker.water += flow;
            if (taker.Fill > .985f) taker.head = Mathf.Max(taker.head, giver.head);
        }
        if (power && s.pumps > 0)
        {
            var wet = rooms.Where(r => r.water > 0 && r.hole == 0).ToList(); float left = s.pumps * dt; foreach (Room r in wet) { float o = Mathf.Min(r.water, left / wet.Count); r.water -= o; }
            float machinery = 0, drowned = 0; foreach (Room r in rooms) if (r.deck == 0 && r.bay >= s.bays * .35f && r.bay < s.bays * .7f && r.lane > 0 && r.lane < s.lanes.Length - 2) { machinery += r.volume; drowned += r.water; }
            if (drowned > .45f * machinery) power = false;                                                             // ESTIMATE
        }
    }
    void Sea(Room r, float area, Vector3 at, Vector3 up, float height, float dt)
    {
        if (area <= 0) return; float sill = Vector3.Dot(at, up) + height, inside = r.water > 0 ? Mathf.Max(sill, r.level) : sill, outside = Mathf.Max(sill, 0), d = outside - inside; if (r.Fill > .985f && outside >= inside) { r.water = Mathf.Min(r.volume, r.water + area * dt); return; }
        if (Mathf.Abs(d) < .01f) return; float flow = Cd * area * Mathf.Sqrt(2 * 9.81f * Mathf.Abs(d)) * dt; flow = Mathf.Min(flow, .05f * r.volume);
        r.water = Mathf.Clamp(r.water + (d > 0 ? flow : -flow), 0, r.volume);
    }
    public float Water { get { return rooms.Sum(r => r.water) * 1.025f; } }
}

public static class Trial
{
    static Vector3 Turn(Vector3[] R, Vector3 v) { return new Vector3(Vector3.Dot(R[0], v), Vector3.Dot(R[1], v), Vector3.Dot(R[2], v)); }        // hull to world; rows
    static Vector3 Back(Vector3[] R, Vector3 v) { return R[0] * v.x + R[1] * v.y + R[2] * v.z; }

    public class Log { public List<float[]> rows = new List<float[]>(); public string end = "afloat"; public float endAt; public double hullMs, floodMs; public int steps; }

    // speed: seconds of flooding in each second of the game
    public static Log Run(Ship s, Action<Flooding, float> orders, float hours, float speed, int strips = 24, float dt = .02f)
    {
        // fineness from the weight, height of the centre of mass from the metacentric height
        float lo = 1.2f, hi = 12; WaterHull hull = null; var f = new WaterForce();
        for (int k = 0; k < 14; k++) { s.full = (lo + hi) / 2; hull = s.Hull(strips); hull.Push(Still(s.T, 0), f); if (f.volume * 1.025f < s.mass) lo = s.full; else hi = s.full; }
        hull.Push(Still(s.T, 1), f); float weight = s.mass * 9.81f;
        // moment of buoyancy about the keel at 1 degree = weight x KM x sin
        float KM = f.torque.y / (weight * Mathf.Sin(Mathf.Deg2Rad)); KM = Mathf.Abs(KM); float KG = KM - s.GM; var G = new Vector3(0, f.torque.x * 0, -KG);
        hull.Push(Still(s.T, 0), f); G.y = -f.torque.x / (f.force.z == 0 ? 1 : f.force.z) * -1; G.y = Mathf.Clamp(G.y, -s.L / 10, s.L / 10);
        Console.WriteLine(string.Format("# {0}: block coefficient {1:0.00}, KM {2:0.0} m, centre of mass {3:0.0} m over the keel (GM {4:0.0})", s.name, s.mass / 1.025f / (s.L * s.B * s.T), KM, KG, s.GM));
        var flood = new Flooding(s); var R = new[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, 1) };      // world: x, y, z down as the hull
        Vector3 pos = new Vector3(0, 0, s.T - KG), vel = Vector3.zero, spin = Vector3.zero;                              // of the centre of mass; world z down, sea at 0
        float time = 0; var log = new Log(); var watchH = new Stopwatch(); var watchF = new Stopwatch(); float kx = s.L * .25f, ky = s.B * .4f; float next = 0;
        int total = (int)(hours * 3600 / speed / dt);
        for (int n = 0; n < total; n++)
        {
            time = n * dt * speed; orders(flood, time);
            Vector3 up = Back(R, new Vector3(0, 0, -1)); Vector3 origin = pos - Turn(R, G); float height = -origin.z;
            if (n % 10 == 0) { watchF.Start(); flood.Step(up, height, dt * 10 * speed); watchF.Stop(); }
            Vector3 v = Back(R, vel), w = spin; float water = 0; Vector3 moment = Vector3.zero;
            foreach (Room r in flood.rooms) if (r.water > 0) { float m = r.water * 1.025f; water += m; moment += Vector3.Cross(r.centre - G, up * (-m * 9.81f)); }
            float mass = s.mass + water;
            watchH.Start(); hull.Push(new WaterState { up = up, height = height, velocity = v + Vector3.Cross(w, -G), spin = w, gravity = 9.81f, density = 1.025f, step = dt, mass = mass }, f); watchH.Stop();
            Vector3 force = f.force + up * (-mass * 9.81f), torque = f.torque - Vector3.Cross(G, f.force) + moment;
            vel += Turn(R, force) * (dt / mass); pos += vel * dt;
            var I = new Vector3(kx * kx * mass, ky * ky * 1.2f * mass, kx * kx * mass); var Lm = new Vector3(w.x * I.x, w.y * I.y, w.z * I.z); torque -= Vector3.Cross(w, Lm);
            spin += new Vector3(torque.x / I.x, torque.y / I.y, torque.z / I.z) * dt;
            Vector3 ax = new Vector3(R[0].x, R[1].x, R[2].x), ay = new Vector3(R[0].y, R[1].y, R[2].y); Vector3 ws = Turn(R, spin); ax += Vector3.Cross(ws, ax) * dt; ay += Vector3.Cross(ws, ay) * dt; ay.Normalize(); ax = (ax - ay * Vector3.Dot(ax, ay)).normalized; Vector3 az = Vector3.Cross(ax, ay);
            R[0] = new Vector3(ax.x, ay.x, az.x); R[1] = new Vector3(ax.y, ay.y, az.y); R[2] = new Vector3(ax.z, ay.z, az.z);
            float list = Mathf.Atan2(ax.z, az.z) * Mathf.Rad2Deg, trim = Mathf.Asin(Mathf.Clamp(ay.z, -1, 1)) * Mathf.Rad2Deg;     // plus: to starboard, by the bow
            if (time >= next) { log.rows.Add(new[] { time / 60, list, trim, pos.z, water, flood.power ? 1 : 0 }); next += Mathf.Max(60, hours * 3600 / 400); }
            log.steps = n + 1;
            if (float.IsNaN(list)) { log.end = "BROKEN"; log.endAt = time; break; }
            if (log.end == "afloat" && Mathf.Abs(list) > 80) { log.end = "capsized"; log.endAt = time; }
            if (pos.z > s.D + 15) { log.rows.Add(new[] { time / 60, list, trim, pos.z, water, flood.power ? 1 : 0 }); log.end = log.end == "capsized" ? "capsized, then sank" : "sank " + (Mathf.Abs(trim) > 15 ? trim > 0 ? "bow first" : "stern first" : "on a level keel"); if (log.endAt == 0) log.endAt = time; break; }
        }
        log.hullMs = watchH.Elapsed.TotalMilliseconds / log.steps; log.floodMs = watchF.Elapsed.TotalMilliseconds / (log.steps / 10 + 1); return log;
    }
    static WaterState Still(float draft, float heel) { float a = heel * Mathf.Deg2Rad; return new WaterState { up = new Vector3(Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = 1.025f, step = .02f, mass = 1 }; }

    // dimensions and weights: see README. GM, D, armorDeck, doors, flat and pumps: ESTIMATE
    public static Ship Ark() { return new Ship { name = "Ark Royal", L = 219.9f, B = 28.9f, T = 8.5f, D = 20f, mass = 28164, GM = 2.2f, armorDeck = 9.8f, lanes = new[] { -1f, -.72f, -.26f, .26f, .72f, 1f }, bays = 12, doors = .003f, flat = .1f, pumps = .1f }; }
    public static Ship Shinano() { return new Ship { name = "Shinano", L = 256f, B = 36.3f, T = 10.3f, D = 22f, mass = 69151, GM = 3.4f, armorDeck = 11.5f, lanes = new[] { -1f, -.72f, -.36f, 0, .36f, .72f, 1f }, bays = 14, doors = .003f, flat = .1f, pumps = .1f }; }
    public static Ship Essex() { return new Ship { name = "Essex", L = 250f, B = 28.3f, T = 8.4f, D = 16.6f, mass = 36960, GM = 2.6f, armorDeck = 9.8f, lanes = new[] { -1f, -.72f, .72f, 1f }, bays = 16, doors = .004f, flat = .01f, pumps = .3f }; }

    /// <summary>Figures tried instead of the ship's own, from the command line: doors .01 flat .1 ...</summary>
    static readonly Dictionary<string, float> Try = new Dictionary<string, float>();
    static Ship Tried(Ship s) { foreach (var t in Try) { var f = typeof(Ship).GetField(t.Key); if (f != null) f.SetValue(s, t.Value); } return s; }

    static void Print(string title, Log l, params float[] minutes)
    {
        Console.WriteLine("== " + title + ": " + l.end + (l.endAt > 0 ? " after " + (l.endAt / 3600).ToString("0.0") + " h" : ""));
        foreach (float m in minutes) { float[] r = l.rows.LastOrDefault(x => x[0] <= m); if (r != null && (l.endAt == 0 || m * 60 <= l.endAt + 600)) Console.WriteLine(string.Format("   {0,5:0} min  list {1,6:0.0}  trim {2,5:0.0}  water {3,6:0} t  {4}", m, r[1], r[2], r[4], r[5] > 0 ? "" : "no power")); }
        Console.WriteLine(string.Format("   per physics step: hull {0:0.000} ms, flooding {1:0.000} ms (each tenth step)", l.hullMs, l.floodMs));
    }

    static void Save(string file, Log l) { System.IO.File.WriteAllLines(file, new[] { "minutes,list,trim,depth,water,power" }.Concat(l.rows.Select(r => string.Join(",", r.Select(x => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray()))).ToArray()); }

    public static void Main(string[] a)
    {
        string which = a[0], outDir = a[1]; for (int i = 2; i + 1 < a.Length; i += 2) Try[a[i]] = float.Parse(a[i + 1], System.Globalization.CultureInfo.InvariantCulture); bool done = false; Log l;
        Action<Flooding, float> none = (f, t) => { };
        switch (which)
        {
            case "power":       // does the mod's water let a ship reach its real speed at its real power? Half to two thirds of shaft power reaches the water as thrust (.6 taken, ESTIMATE)
                foreach (var p in new[] { new { s = Ark(), knots = 31.2f, shp = 103012f }, new { s = Essex(), knots = 33f, shp = 150000f }, new { s = new Ship { name = "Midway", L = 275, B = 34.4f, T = 10, D = 20, mass = 60963 }, knots = 33f, shp = 212000f }, new { s = new Ship { name = "Forrestal", L = 301.7f, B = 39.4f, T = 10.9f, D = 22, mass = 82000 }, knots = 34f, shp = 280000f } })
                {
                    float lo = 1.1f, hi = 12; WaterHull h = null; var w = new WaterForce(); for (int k = 0; k < 14; k++) { p.s.full = (lo + hi) / 2; h = p.s.Hull(40); h.Push(Still(p.s.T, 0), w); if (w.volume * 1.025f < p.s.mass) lo = p.s.full; else hi = p.s.full; }
                    WaterState st = Still(p.s.T, 0); st.velocity = new Vector3(0, p.knots * .5144f, 0); st.mass = p.s.mass; h.Push(st, w); float kw = -w.force.y * p.knots * .5144f / .6f;
                    Console.WriteLine(string.Format("   {0,-10} {1} knots: drag {2:0} kN (friction {3:0}, waves {4:0}, stern {5:0}), needs {6:0} shp, really had {7:0}", p.s.name, p.knots, -w.force.y, w.friction, w.waves, w.form, kw / .7457f, p.shp));
                } break;
            case "still": foreach (Ship s in new[] { Ark(), Shinano(), Essex() }) { l = Run(s, none, 2, 20); Print(s.name + " undamaged", l, 10, 60, 119); } break;
            case "ark": case "ark-slow":
                l = Run(Tried(Ark()), (f, t) => { if (t > 60 && !done) { done = true; f.Hit(true, 0, 3, 40, 9, 1); } }, 18, which == "ark" ? 30 : 15, 24, .04f);
                Print("Ark Royal, one torpedo" + (which == "ark" ? "" : " (flooding sped up 15 times, not 30)"), l, 5, 20, 60, 240, 480, 625, 740, 850); Save(outDir + "/" + which + ".csv", l); break;
            case "shinano":
                bool counter = false; l = Run(Tried(Shinano()), (f, t) =>
                {
                    if (t > 60 && !done) { done = true; /* stores and a tank; shaft room and engine room; boiler room; stores and an oil tank */ f.Hit(true, -95, 5, 12, 9, 0); f.Hit(true, -55, 5, 12, 9, 1); f.Hit(true, -15, 5, 12, 9, 1); f.Hit(true, 20, 5, 12, 9, 0); }
                    if (t > 3000 && !counter) { counter = true; float left = 2000; foreach (Room r in f.rooms) if (r.lane == 0 && r.deck == 0 && r.bay > 3 && r.bay < 11) { float w = Mathf.Min(left, r.volume - r.water); r.water += w; left -= w; } }
                }, 12, Try.ContainsKey("speed") ? Try["speed"] : 15, 24, .04f); Print("Shinano, four torpedoes", l, 5, 15, 65, 165, 345, 420, 460); Save(outDir + "/shinano.csv", l); break;
            case "essex1": l = Run(Essex(), (f, t) => { if (t > 60 && !done) { done = true; f.Hit(true, -30, 4, 12, 9, 0); } }, 12, 60); Print("Essex, one torpedo", l, 5, 60, 360, 700); Save(outDir + "/essex1.csv", l); break;
            case "essex-side": l = Run(Essex(), (f, t) => { if (t > 60 && !done) { done = true; foreach (float y in new[] { -60f, -25f, 10f, 45f, 75f }) f.Hit(false, y, 4, 14, 9, 1); } }, 12, 60); Print("Essex, five torpedoes to port", l, 5, 30, 60, 180, 360); Save(outDir + "/essex-side.csv", l); break;
            case "essex-both": l = Run(Essex(), (f, t) => { if (t > 60 && !done) { done = true; foreach (float y in new[] { -60f, -10f, 40f }) { f.Hit(false, y, 4, 14, 9, 1); f.Hit(true, y, 4, 14, 9, 1); } } }, 24, 60); Print("Essex, three torpedoes to each side", l, 5, 60, 180, 360, 700); Save(outDir + "/essex-both.csv", l); break;
            case "essex-bow": l = Run(Essex(), (f, t) => { if (t > 60 && !done) { done = true; foreach (float y in new[] { 110f, 90f, 70f, 50f }) { f.Hit(false, y, 4, 16, 9, 1); f.Hit(true, y, 4, 16, 9, 1); } } }, 24, 60); Print("Essex, bow torn open", l, 5, 60, 180, 360, 700); Save(outDir + "/essex-bow.csv", l); break;
        }
    }
}
