// Water inside a designed hull: compartments that exist only as numbers. No calls into the game; tests/SeaTests.cs runs it without KSP. Proven in KSP as part of ../shiptest.
// Each compartment has up to 72 sample points, those outside the hull dropped. Its water level at any angle follows from them, so loose water runs to the low side.
// ESTIMATE marks figures without a source.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public class Room
    {
        public int bay, lane, deck;                     // from the stern, from port, 0 below the armor deck and 1 above
        public Vector3 low, high;                       // x, y, and height over the keel
        public Vector3[] points; public float[] up;     // in the hull's axes; each one's height over the sea now
        public float volume, water;                     // m3
        public float hole, open, leak;                  // m2 to the sea: shot into it; hatches in its top; torn seams behind a torpedo bulkhead, which the crew stops
        public Vector3 holeAt, openAt, centre;          // centre: of the water in it
        public float level, head;                       // of the water, over the sea; head: with the pressure from a fuller neighbour
        public float Fill { get { return water / volume; } }
    }

    public class Flooding
    {
        class Link { public Room a, b; public float area; public Vector3 at; }

        public const float Fillable = .7f;              // share of a compartment that water can fill: machinery and full tanks leave less than all. ESTIMATE
        public float Density = 1.025f;                  // of the sea, t/m3
        const float Edge = .6f, G = 9.81f, FullAt = .985f;      // a sharp-edged hole lets through .6 of the ideal flow

        public readonly List<Room> Rooms = new List<Room>();
        readonly List<Link> links = new List<Link>(); readonly HullForm form; readonly int bays, lanes;
        public float pumps = .3f;                       // m3 a second. ESTIMATE
        public float through = .001f, broken = .4f;     // share of a torpedo's hole that leaks on through the torpedo bulkhead; that goes through once a torpedo has struck there before
        public float ship = 0;                          // t. With half as much water in her the bulkheads and hatches begin to give way; 0: never. ESTIMATE
        public float stopping = 3600;                   // seconds in which the crew stops two thirds of a leak
        /// <summary>Share of the machinery that still runs. Each unit stops for itself once enough of its rooms are drowned.</summary>
        public float Power { get { return dead.Length == 0 ? 0 : dead.Count(x => !x) / (float)dead.Length; } }
        readonly bool[] dead; readonly float aft, fore;

        /// <summary>side: metres from the skin to the torpedo bulkhead, which follows the hull and ends where she gets narrow; split: a bulkhead down the middle line too. doors, upper: m2 that a closed bulkhead leaks below and above the armor deck.
        /// aft, fore: where the machinery lies, metres ahead of her middle; units: into how many it is divided that don't need each other; wall: metres of tight plating above the hangar deck.</summary>
        public Flooding(HullForm form, int bays, float side, bool split, float armorDeck, float doors, float upper, float aft, float fore, int units, float wall = 0)
        {
            this.aft = aft; this.fore = fore; dead = new bool[Mathf.Max(1, units)];
            this.form = form; this.bays = bays; lanes = split ? 4 : 3;
            var at = new Room[bays, lanes, 2]; const int X = 4, Y = 3, Z = 6;
            for (int b = 0; b < bays; b++) for (int l = 0; l < lanes; l++) for (int d = 0; d < 2; d++)
            {
                float rear = form.L * (b / (float)bays - .5f), front = rear + form.L / bays, bottom = d == 0 ? 0 : armorDeck, top = d == 0 ? armorDeck : form.top + wall;
                float half = form.B / 2, inner = form.Half((rear + front) / 2, form.T * .5f) - side; if (inner < .3f * half) inner = half; float[] walls = split ? new[] { -half, -inner, 0, inner, half } : new[] { -half, -inner, inner, half }; if (walls[l + 1] - walls[l] < .01f) continue;
                var r = new Room { bay = b, lane = l, deck = d, low = new Vector3(walls[l], rear, bottom), high = new Vector3(walls[l + 1], front, top) };
                var inside = new List<Vector3>();
                for (int i = 0; i < X; i++) for (int j = 0; j < Y; j++) for (int k = 0; k < Z; k++)
                {
                    float x = Mathf.Lerp(r.low.x, r.high.x, (i + .5f) / X), y = Mathf.Lerp(rear, front, (j + .5f) / Y), h = Mathf.Lerp(bottom, top, (k + .5f) / Z);
                    if (Mathf.Abs(x) < form.Half(y, Mathf.Min(h, form.top))) inside.Add(new Vector3(x, y, -h));
                }
                if (inside.Count == 0) continue;
                r.points = inside.ToArray(); r.up = new float[inside.Count]; r.volume = (r.high.x - r.low.x) * (front - rear) * (top - bottom) * inside.Count / (X * Y * Z) * Fillable;
                if (d == 1) { r.open = 1.5f; r.openAt = new Vector3((r.low.x + r.high.x) / 2, (rear + front) / 2, -form.top - wall * .6f); }      // hatches and lift wells in the hangar deck, or doors in closed sides. ESTIMATE
                Rooms.Add(r); at[b, l, d] = r;
            }
            foreach (Room r in Rooms)
            {
                if (r.bay + 1 < bays) Join(r, at[r.bay + 1, r.lane, r.deck], doors);
                if (r.lane + 1 < lanes) Join(r, at[r.bay, r.lane + 1, r.deck], r.deck == 1 ? upper : doors);
                if (r.deck == 0) Join(r, at[r.bay, r.lane, 1], doors * 3);
            }
        }

        void Join(Room a, Room b, float area) { if (b != null && area > 0) links.Add(new Link { a = a, b = b, area = area, at = (Middle(a) + Middle(b)) / 2 }); }
        static Vector3 Middle(Room r) { Vector3 m = Vector3.zero; foreach (Vector3 p in r.points) m += p; return m / r.points.Length; }

        /// <summary>A hole in the hull's side. inward: 1 = it also goes through the torpedo bulkhead. Returns how many compartments it opened.</summary>
        public int Hit(bool starboard, float y, float h, float wide, float tall, int inward)
        {
            int opened = 0; var torn = new HashSet<int>(Rooms.Where(r => r.deck == 0 && r.hole > 20 && r.lane == (starboard ? lanes - 1 : 0)).Select(r => r.bay));
            foreach (Room r in Rooms)
            {
                float along = Mathf.Min(r.high.y, y + wide / 2) - Mathf.Max(r.low.y, y - wide / 2), up = Mathf.Min(r.high.z, h + tall / 2) - Mathf.Max(r.low.z, h - tall / 2);
                if (along <= 0 || up <= 0) continue;
                float at = Mathf.Clamp(h, r.low.z, r.high.z), place = Mathf.Clamp(y, r.low.y, r.high.y);
                // rooms farther out in the same place; near bow and stern there are none, so there the inner room lies at the skin
                int deep = Rooms.Count(o => o.bay == r.bay && o.deck == r.deck && (starboard ? o.lane > r.lane : o.lane < r.lane)); if (starboard ? r.high.x <= 0 : r.low.x >= 0) continue;
                if (deep > inward) continue; float area = along * up; r.holeAt = new Vector3((starboard ? 1 : -1) * form.Half(place, at), place, -at); opened++;
                if (deep == 0) r.hole += area; else if (through > .1f) r.hole += area * through; else if (torn.Contains(r.bay)) r.hole += area * broken; else r.leak += area * through;
            }
            return opened;
        }

        public void Mend() { foreach (Room r in Rooms) r.hole = r.leak = r.water = 0; for (int i = 0; i < dead.Length; i++) dead[i] = false; }
        public void Stop() { for (int i = 0; i < dead.Length; i++) dead[i] = true; }

        // ---- for a saved game: every room with water or a hole. Points in the figures whatever language Windows speaks, and no = in them
        static string F(float x) { return x.ToString("0.###", CultureInfo.InvariantCulture); }
        public string Write()
        {
            var all = new List<string>(); for (int i = 0; i < Rooms.Count; i++) { Room r = Rooms[i]; if (r.water > 0 || r.hole > 0 || r.leak > 0) all.Add(i + ":" + F(r.water) + ":" + F(r.hole) + ":" + F(r.leak) + ":" + F(r.holeAt.x) + ":" + F(r.holeAt.y) + ":" + F(r.holeAt.z)); }
            return string.Join(";", all.ToArray()) + "|" + string.Join("", dead.Select(x => x ? "1" : "0").ToArray());
        }
        public void Read(string saved)
        {
            string[] half = (saved ?? "").Split('|'); if (half.Length != 2) return;
            foreach (string one in half[0].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] w = one.Split(':'); int i; var f = new float[7]; if (w.Length != 7 || !int.TryParse(w[0], out i) || i < 0 || i >= Rooms.Count) continue; bool good = true; for (int k = 1; k < 7; k++) good &= float.TryParse(w[k], NumberStyles.Float, CultureInfo.InvariantCulture, out f[k]); if (!good) continue;
                Room r = Rooms[i]; r.water = Mathf.Clamp(f[1], 0, r.volume); r.hole = Mathf.Max(0, f[2]); r.leak = Mathf.Max(0, f[3]); r.holeAt = new Vector3(f[4], f[5], f[6]);
            }
            for (int i = 0; i < dead.Length && i < half[1].Length; i++) dead[i] = half[1][i] == '1';
        }

        public float Water { get { float w = 0; foreach (Room r in Rooms) w += r.water; return w; } }
        public int Holed { get { int n = 0; foreach (Room r in Rooms) if (r.hole > 0) n++; return n; } }

        /// <summary>Tonnes of water, and its pull times its distance from the hull's origin (t m).</summary>
        public float Weigh(out Vector3 moment)
        {
            float tonnes = 0; moment = Vector3.zero;
            foreach (Room r in Rooms) if (r.water > 0) { float m = r.water * Density; tonnes += m; moment += r.centre * m; }
            return tonnes;
        }

        /// <summary>up: away from the planet, in the hull's axes. height: of the hull's origin over the sea. seconds: of flooding, which may run faster than the game.</summary>
        public void Step(Vector3 up, float height, float seconds)
        {
            foreach (Room r in Rooms) Level(r, up, height);
            float give = ship <= 0 ? 1 : 1 + 15 * Mathf.Clamp01((Water * Density / ship - .5f) / .25f);
            foreach (Room r in Rooms) { Sea(r, r.hole, r.holeAt, up, height, seconds); if (r.leak > 0) { Sea(r, r.leak * give, r.holeAt, up, height, seconds); r.leak *= Mathf.Exp(-seconds / stopping); if (r.leak < .0005f) r.leak = 0; } Sea(r, r.open * give, r.openAt, up, height, seconds); }
            foreach (Link l in links)
            {
                if (l.a.water <= 0 && l.b.water <= 0) continue;
                float sill = Vector3.Dot(l.at, up) + height, a = l.a.water > 0 ? Mathf.Max(sill, l.a.head) : sill, b = l.b.water > 0 ? Mathf.Max(sill, l.b.head) : sill, fall = Mathf.Abs(a - b);
                if (fall < .01f) continue;
                Room from = a > b ? l.a : l.b, to = a > b ? l.b : l.a;
                float flow = Mathf.Min(Edge * l.area * give * Mathf.Sqrt(2 * G * fall) * seconds, .05f * Mathf.Min(from.volume, to.volume));
                flow = Mathf.Min(flow, Mathf.Min(from.water, to.volume - to.water)); from.water -= flow; to.water += flow;
                if (to.Fill > FullAt) to.head = Mathf.Max(to.head, from.head);
            }
            Pump(seconds);
        }

        static void Level(Room r, Vector3 up, float height)
        {
            if (r.water <= 0) return;                   // a dry one only needs the height of its holes
            float top = float.MinValue, low = float.MaxValue; int n = r.points.Length;
            for (int i = 0; i < n; i++) { float q = Vector3.Dot(r.points[i], up) + height; r.up[i] = q; if (q > top) top = q; if (q < low) low = q; }
            float from = low, to = top, want = r.Fill * n, soft = Mathf.Max(.05f, (top - low) / 12);
            for (int k = 0; k < 10; k++)
            {
                float middle = (from + to) / 2, under = 0;
                for (int i = 0; i < n; i++) under += Mathf.Clamp01((middle - r.up[i]) / soft + .5f);
                if (under < want) from = middle; else to = middle;
            }
            r.level = (from + to) / 2; float sum = 0; Vector3 at = Vector3.zero;
            for (int i = 0; i < n; i++) { float w = Mathf.Clamp01((r.level - r.up[i]) / soft + .5f); at += r.points[i] * w; sum += w; }
            r.centre = sum > 0 ? at / sum : r.points[0];
            r.head = r.Fill > FullAt ? Mathf.Max(r.level, Mathf.Min(0, r.hole > 0 ? 0 : r.head - .02f)) : r.level;
        }

        static void Sea(Room r, float area, Vector3 at, Vector3 up, float height, float seconds)
        {
            if (area <= 0) return;
            float sill = Vector3.Dot(at, up) + height, inside = r.water > 0 ? Mathf.Max(sill, r.level) : sill, outside = Mathf.Max(sill, 0);
            if (r.Fill > FullAt && outside >= inside) { r.water = Mathf.Min(r.volume, r.water + area * seconds); return; }
            float fall = outside - inside; if (Mathf.Abs(fall) < .01f) return;
            float flow = Mathf.Min(Edge * area * Mathf.Sqrt(2 * G * Mathf.Abs(fall)) * seconds, .05f * r.volume);
            r.water = Mathf.Clamp(r.water + (fall > 0 ? flow : -flow), 0, r.volume);
        }

        void Pump(float seconds)
        {
            int wet = 0, n = dead.Length; var machinery = new float[n]; var drowned = new float[n];
            foreach (Room r in Rooms)
            {
                if (r.water > 0 && r.hole <= 0) wet++;
                float y = (r.low.y + r.high.y) / 2; if (r.deck > 0 || y < aft || y > fore || r.lane == 0 || r.lane == lanes - 1) continue;
                int u = Mathf.Min(n - 1, (int)((y - aft) / Mathf.Max(.01f, fore - aft) * n)); machinery[u] += r.volume; drowned[u] += r.water;
            }
            for (int u = 0; u < n; u++) if (machinery[u] > 0 && drowned[u] > .45f * machinery[u]) dead[u] = true;      // ESTIMATE
            if (wet == 0 || pumps * Power <= 0) return;
            float left = pumps * Power * seconds;                          // what a nearly dry room doesn't need goes to the others
            foreach (Room r in Rooms.Where(r => r.water > 0 && r.hole <= 0).OrderBy(r => r.water)) { float take = Mathf.Min(r.water, left / wet--); r.water -= take; left -= take; }
        }
    }

    /// <summary>How large a hole a charge tears into a ship's side.</summary>
    public static class Hole
    {
        // A torpedo's warhead of 270 to 350 kg TNT tears some 12 m by 9 m; grows with the square root. Above water the gas escapes and about a third is left. ESTIMATE
        public static void Size(float tnt, bool underWater, out float wide, out float tall, out int inward)
        {
            float r = Mathf.Sqrt(Mathf.Max(0, tnt)) * (underWater ? 1 : .35f); wide = .68f * r; tall = .5f * r; inward = underWater && tnt > 200 ? 1 : 0;
        }
    }
}
