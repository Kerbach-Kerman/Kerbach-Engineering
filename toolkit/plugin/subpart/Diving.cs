// What makes a submarine dive: main tanks with real air in them, a quick-diving tank, trim, planes, batteries, and a pressure hull that leaks and breaks. No calls into the game; tests/DiveTests.cs dives without KSP.
// Axes of the hull as everywhere: x starboard, y ahead, z down, origin on the keel. Depth is that of the keel, in metres, as the German navy counted it. Tonnes, kN, kW.
// ESTIMATE marks figures without a source; docs/research/submarine-figures.md has the others.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    /// <summary>One room of the pressure hull between two bulkheads.</summary>
    public class Cell { public float y, volume, water, hole, leak, holeUp; public float Fill { get { return water / volume; } } }

    public class Diving
    {
        // ---- what the design gives
        public float weight, body, cap, tankY, tankUp;              // t dry; m3 of the watertight body; m3 of the main tanks when she hangs neutral; their place ahead of the origin and over the keel
        public float clear = 9; float alarm;                        // s from the order until the watch is below, the hatch shut and the diesels stopped: only then the vents open
        public float vent = 12, blower = 300, bottles, bottlesFull; // s to fill the tanks with all vents open; s to empty them with the blower; m3 of air at the sea's surface, pressed into bottles
        public float quickFull; public float length, draft, deck, peri; public float safe, collapse; public float planeArea, bowAt, sternAt; public float middle; // heights and depths, m; middle: of the pressure hull over the keel
        public float kwh, kwhFull, hotel, exponent = .2f, motorKw, chargeKw, snort; public bool snorkel; public float pump = .017f;   // pump: t/s near the surface
        public readonly List<Cell> Cells = new List<Cell>(); public int engineCell;
        public float Density = 1.025f;

        // ---- her state
        public float air;                                           // in the main tanks: m3 if it were at the surface
        public float quick, trim, lean;                             // t in the quick-diving tank; t taken in or out to weigh just enough; t m moved ahead
        public float order; public bool crash, blow, lowAir, empty;        // depth ordered, 0: on the surface; blow: every bottle open, until she is up
        public float strength = 1; public bool crushed;             // what depth charges have left of the pressure hull
        public float bowPlane, sternPlane;                          // degrees, plus: lifts that end
        float heldFor, slow, wished;                                        // the depth-keeper's memory

        public float Pressure(float depth) { return 1 + Mathf.Max(0, depth) * Density * 9.81f / 101.3f; }      // in atmospheres
        float TankPressure(float keel) { return Pressure(keel - tankUp); }
        public float Water(float keel) { return Mathf.Clamp(cap - air / TankPressure(keel), 0, cap); }          // m3 in the main tanks
        public float Flooded { get { float w = 0; foreach (Cell c in Cells) w += c.water; return w; } }
        public float Depth { get; private set; }
        public float Tanks { get { return Water(Depth) / Mathf.Max(.01f, cap); } }
        public bool Under { get { return Depth > deck + .3f; } }
        /// <summary>Do the diesels get air: on the surface, or through the snorkel?</summary>
        public bool Breathes { get { return Depth < deck - .3f || snorkel && Depth < peri + 1; } }
        public float Crush { get { return collapse * strength; } }

        /// <summary>t of water aboard, and its moment about the origin.</summary>
        public float Weigh(out Vector3 moment)
        {
            float main = Water(Depth) * Density, t = main + quick + trim; moment = new Vector3(0, main * tankY + lean, -(main * tankUp + (quick + trim) * middle * .6f));
            foreach (Cell c in Cells) if (c.water > 0) { float m = c.water * Density; t += m; moment += new Vector3(0, c.y, -middle * (.35f + .65f * c.Fill)) * m; } return t;
        }

        /// <summary>Air, water and batteries, every .2 s. hurry: how many times faster rooms flood; pace: how many times faster batteries empty and fill. shaftKw: what the motors give now; spare: kW the diesels have left for charging.</summary>
        public void Step(float depth, float rate, float seconds, float hurry, float pace, float shaftKw, float spare, float power)
        {
            Depth = depth; float p = TankPressure(depth), sub = body * Density; bool down = order > 1 && !blow;
            // ---- main tanks: free holes in the bottom, vents on top. Open vents let the air go; blown air pushes the water out, and grows as she rises
            if (!down || depth > deck) alarm = down ? clear : 0; else alarm += seconds; down &= alarm >= clear; bool rising = order <= 1 || blow;
            if (down) { air = Mathf.Max(0, air - cap * p / vent * seconds); }
            else if (rising)
            {
                float missing = cap * p * 1.02f - air; if (missing > 0)
                {
                    bool high = blow || depth > deck + 1 && !(slow > 0), low = depth < deck + 2.5f;      // enough from the bottles to come up, then the blower, as it costs nothing
                    if (high && bottles > 0) { float give = Mathf.Min(missing, Mathf.Min(bottles, cap * (blow ? 4.5f : 1.6f) / 60 * seconds)); if (!blow && air > cap * .22f * p) give = 0; air += give; bottles -= give; }
                    if (low) air += Mathf.Min(missing, cap * p / blower * seconds);
                }
            }
            air = Mathf.Min(air, cap * p); if (blow && depth < draft + 1 && Tanks < .05f) blow = false;
            if (Breathes && depth < deck) bottles = Mathf.Min(bottlesFull, bottles + bottlesFull / 7200 * seconds * pace);
            // ---- the quick-diving tank makes her heavy until she is well under
            bool heavy = down && depth < Mathf.Min(order - 1.5f, deck + 6); quick = Mathf.MoveTowards(quick, heavy ? quickFull : 0, quickFull / (heavy ? 6 : 8) * seconds);
            // ---- trim: a slow pump, in or out, holds the depth when the planes alone must work against a wrong weight
            float stream = pump * 2 * power * seconds / Mathf.Sqrt(Pressure(depth)), most = .012f * sub;
            if (down && depth > deck)
            {
                float off = order - depth, want = Mathf.Clamp(off * .012f - rate * 1.5f, -.8f, .8f) * .01f * sub + heldFor; // what she weighs too much or too little shows in how much slower than wanted she rises or sinks
                heldFor = Mathf.Clamp(heldFor + Mathf.Clamp(wished - rate, -.25f, .25f) * 1.5e-4f * sub * seconds, Mathf.Max(-most, trim - .0015f * sub), Mathf.Min(most, trim + .0015f * sub));      // never far ahead of what the pump has done
                want = Mathf.Clamp(want, -most, most); if (want > trim) stream *= 3; else if (off < -3 && rate > 0 && bottles > 0) { stream *= 10; bottles = Mathf.Max(0, bottles - Mathf.Min(stream, trim - want) * p); }      // the sea runs in by itself; sinking too deep, air presses the water out faster than the pump
                trim = Mathf.MoveTowards(trim, want, stream);
            }
            else if (rising) { trim = Mathf.MoveTowards(trim, 0, stream * 2); heldFor = 0; }
            // ---- rooms of the pressure hull: water presses in until the air left in the room pushes back as hard
            float gone = Mathf.Max(0, depth - middle); float over = gone / Mathf.Max(1, Crush);
            if (over >= 1 && !crushed) { crushed = true; int weak = Cells.Count / 2; for (int i = 0; i < Cells.Count; i++) { Cells[i].hole += i == weak ? 3 : Mathf.Abs(i - weak) == 1 ? 1 : .1f; Cells[i].holeUp = middle; } }
            float strain = Mathf.Clamp01((gone - safe * strength) / Mathf.Max(1, Crush - safe * strength)); int wet = 0;
            for (int i = 0; i < Cells.Count; i++)
            {
                Cell c = Cells[i]; float open = c.hole + c.leak + strain * strain * 1.5e-4f, head = depth - c.holeUp, inside = c.volume / Mathf.Max(.02f * c.volume, c.volume - c.water), outside = Pressure(head); if (c.water > 0) wet++;
                if (open > 0 && head > 0 && outside > inside) c.water = Mathf.Min(c.volume * .98f, c.water + Mathf.Min(.6f * open * Mathf.Sqrt(2 * (outside - inside) * 101.3f / Density) * seconds * hurry, .2f * c.volume));
                c.leak *= Mathf.Exp(-seconds * hurry / 900);                      // the crew stops leaks. ESTIMATE
                // a drowned room's bulkhead holds some 60 m of water, then it goes too. ESTIMATE
                if (i + 1 < Cells.Count) { Cell n = Cells[i + 1], a = c.Fill > n.Fill ? c : n, b = a == c ? n : c; if (a.Fill > .6f && b.Fill < .5f && gone > 60 && a.hole > .05f) { b.hole = Mathf.Max(b.hole, a.hole * .3f); b.holeUp = a.holeUp; } }
            }
            // pumps give the less the deeper she is, and nothing against an open hole
            float work = pump * 2.5f * power * seconds * hurry / Pressure(depth) / Mathf.Max(1, wet); foreach (Cell c in Cells) if (c.water > 0) c.water = Mathf.Max(0, c.water - work / Density * (c.hole > .004f ? .1f : 1));
            // moving water between the ends keeps her level when the planes have to lie against a moment
            // ---- batteries
            if (kwh < .02f * kwhFull && !Breathes && order > 1) { order = 0; empty = true; } else if (Breathes) empty = false;      // no power left for planes and pumps: up, while there is some
            float draw = hotel + shaftKw / .87f; if (spare > 0 && Breathes) { float into = Mathf.Min(spare * .85f, chargeKw); kwh = Mathf.Min(kwhFull, kwh + into * .8f * seconds * pace / 3600); } else if (!Breathes) { kwh = Mathf.Max(0, kwh - kwhFull * seconds * pace / 3600 / Hours(draw)); }
            slow = depth < deck + 1 ? 1 : Mathf.Max(0, slow - seconds * .02f); lowAir = bottles < .25f * bottlesFull;
        }
        public float Hours(float kw) { return Mathf.Pow(kwhFull / (Mathf.Pow(20, exponent) * Mathf.Max(1, kw)), 1 / (1 - exponent)); }

        /// <summary>Planes and the water's lift on a long body, every physics step. climb: bow up, in radians; turn: how fast it rises; speed ahead, rise: in the hull's own axes, m/s; wet: share of her that is under.</summary>
        public void Push(float depth, float rate, float climb, float turn, float speed, float rise, float wet, float seconds, Action<Vector3, Vector3> add, Action<Vector3> twist)
        {
            bool down = order > 1 && !blow; float limit = (crash ? 15 : depth > deck ? 10 : 6) * Mathf.Deg2Rad, u = Mathf.Abs(speed), sign = speed < 0 ? -1 : 1;
            // a long, slow boat answers her planes late: nearing the depth ordered she levels off over 1.3 times the time she takes for her own length; once she leaves it again, the planes pull at full strength. Our own choice, tuned with the I-400
            float goal = down ? order : 0, off = goal - depth, early = Mathf.Clamp(1.3f * length / Mathf.Max(1.5f, u), 9, 40), wish = Mathf.Clamp(off / Mathf.Lerp(9, early, Mathf.Clamp01(rate * Mathf.Sign(off) * 5f)), -u * Mathf.Sin(limit) - .05f, u * Mathf.Sin(limit) + .05f);     // m/s down
            if (!down && depth < deck) wish = 0; wished = wish; float lie = u > .6f ? -Mathf.Asin(Mathf.Clamp(wish / Mathf.Max(u, 1.2f), -Mathf.Sin(limit), Mathf.Sin(limit))) * sign : 0;
            if (down && depth > deck && Mathf.Abs(off) < 6) lie += Mathf.Clamp((rate - wish) * .06f, -.05f, .05f) * sign;
            float ends = Mathf.Clamp((lie - climb) * 4 - turn * 22, -1, 1) * 28, whole = Mathf.Clamp((rate - wish) * .9f / Mathf.Max(.5f, u * .25f), -1, 1) * 24; if (!down && depth < deck) whole = 0;
            bowPlane = Mathf.MoveTowards(bowPlane, Mathf.Clamp(ends * .55f + whole, -28, 28) * sign, 7 * seconds); sternPlane = Mathf.MoveTowards(sternPlane, Mathf.Clamp(-ends + whole * .15f, -28, 28) * sign, 7 * seconds);
            // a plane as a short wing: lift coefficient of about 2.6 for each radian. Out of the water it does nothing
            float q = .5f * Density * u * speed * planeArea * 2.6f * Mathf.Deg2Rad * sign, bow = depth > middle + 1 ? 1 : Mathf.Clamp01(depth / (middle + 1)) * .8f, stern = Mathf.Clamp01(depth / Mathf.Max(1, draft * .6f));
            add(new Vector3(0, bowAt, -middle), new Vector3(0, 0, -q * bowPlane * bow)); add(new Vector3(0, sternAt, -middle * .8f), new Vector3(0, 0, -q * sternPlane * stern));
            // lift and turning moments of the whole body going through the water at a slant, as measured on submarine models; only once she is under
            if (wet < .9f) return; float share = (wet - .9f) * 10, half = .5f * Density * length * length, w = Mathf.Clamp(rise, -u * .5f - .5f, u * .5f + .5f);
            float lift = -half * u * (Lift * w + Spin * length * turn * sign), nose = half * length * u * (Nose * w * sign - Damp * length * turn); add(new Vector3(0, 0, -middle), new Vector3(0, 0, -lift * share)); twist(new Vector3(-nose * share, 0, 0));
        }
        // parts of half the density x length squared x speed squared. Lift, Spin: of the model in arXiv 1107.0622; Nose and Damp: ESTIMATE, in the range of published hulls
        public const float Lift = .020f, Spin = .004f, Nose = .004f, Damp = .004f;

        static string F(float x) { return x.ToString("0.####", CultureInfo.InvariantCulture); }
        public string Write() { return string.Join(";", new[] { air, quick, trim, lean, order, crash ? 1 : 0, blow ? 1 : 0, strength, crushed ? 1 : 0, kwh, bottles, heldFor, Depth }.Select(x => F(x)).ToArray()) + "|" + string.Join(";", Cells.Select(c => F(c.water) + ":" + F(c.hole) + ":" + F(c.leak) + ":" + F(c.holeUp)).ToArray()); }
        public void Read(string saved)
        {
            string[] half = (saved ?? "").Split('|'); if (half.Length != 2) return; float[] n = Numbers(half[0].Split(';')); if (n == null || n.Length != 13) return;
            air = Mathf.Max(0, n[0]); quick = Mathf.Clamp(n[1], 0, quickFull); trim = n[2]; lean = n[3]; order = Mathf.Max(0, n[4]); crash = n[5] > 0; blow = n[6] > 0; strength = Mathf.Clamp01(n[7]); crushed = n[8] > 0; kwh = Mathf.Clamp(n[9], 0, kwhFull); bottles = Mathf.Clamp(n[10], 0, bottlesFull); heldFor = n[11]; Depth = n[12];
            string[] all = half[1].Split(';'); if (all.Length == Cells.Count) for (int i = 0; i < all.Length; i++) { float[] c = Numbers(all[i].Split(':')); if (c == null || c.Length != 4) continue; Cells[i].water = Mathf.Clamp(c[0], 0, Cells[i].volume); Cells[i].hole = Mathf.Max(0, c[1]); Cells[i].leak = Mathf.Max(0, c[2]); Cells[i].holeUp = c[3]; }
        }
        static float[] Numbers(string[] w) { var f = new float[w.Length]; for (int i = 0; i < w.Length; i++) if (!float.TryParse(w[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i]) || float.IsNaN(f[i]) || float.IsInfinity(f[i])) return null; return f; }
        public void Mend() { foreach (Cell c in Cells) c.water = c.hole = c.leak = 0; strength = 1; crushed = false; kwh = kwhFull; bottles = bottlesFull; }
    }
}
