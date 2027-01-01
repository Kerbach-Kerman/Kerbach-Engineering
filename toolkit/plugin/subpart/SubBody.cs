// A designed submarine as the sea, a depth charge and her own engines meet her. Made from the same lines and figures as her drawing. No calls into the game; tests/DiveTests.cs sails and dives her without KSP.
// Axes of the hull: x starboard, y ahead, z down, origin on the keel. Metres and tonnes. ESTIMATE marks figures without a source.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public class SubBody : ShipAfloat
    {
        public readonly SubDesign d; public readonly SubFigures r; public readonly SubForm form; public readonly Diving dive = new Diving();
        public float Pace = 10;                                 // how many times faster than the game batteries empty and fill, and bottles fill
        readonly float diesel, motor, brake, rough; float shaft, speed, rate; bool seen;      // horsepower of each engine as the water wants it; kN for each (m/s)2 that guns, tower and holes cost her dived, and what the model ships' drag leaves out on the surface

        public override float Long { get { return form.L * .99f; } } public override float Top { get { return form.top; } } public override float Draft { get { return form.T; } }
        public override float Half(float y, float h) { return form.Half(y, h); } public override float End(float h, bool ahead) { return ahead ? form.Bow : -form.Stern; }
        public override Vector3 RudderAt { get { return new Vector3(0, form.Stern * .93f, -form.T * .5f); } }
        public override float RudderArea { get { return .022f * form.L * form.T; } }      // ESTIMATE, as large warships

        public SubBody(SubPlan plan, ShipModel model)
        {
            d = plan.d; r = plan.r; form = r.form; deck = plan.deck; weight = plan.weight; mass = plan.keel; var v = new List<Vector3>(); var t = new List<int>(); form.Closed(40, 14, v, t); hull = WaterHull.From(v, t, 26); hull.ship = hull.dives = true;
            drive = new Drive { horsepower = (float)d.hp, wide = Screw(d, r), screws = model.screws.Select(ShipKit.Ready).ToArray(), lost = new bool[model.screws.Count], astern = .6f, change = 25 }; Tune((float)r.kn * .5144f); diesel = drive.horsepower;
            if (Tuned < 1) { float v_ = (float)r.kn * .5144f; var p0 = new WaterForce(); WaterState w0 = Still(Floats(1.025f), 0, 1.025f); w0.velocity = new Vector3(0, v_, 0); w0.mass = weight; hull.Push(w0, p0); drive.horsepower = diesel = (float)d.hp; drive.now = 1; drive.Push(w0.up, w0.height, v_, 1.025f, (at, kN) => { }); rough = Mathf.Max(0, drive.thrust + p0.force.y) / (v_ * v_); drive.now = drive.thrust = 0; }
            // dived: the window's top speed. What the smooth body alone doesn't cost is the drag of everything that sticks out
            float top = (float)r.knd * .5144f, want = (float)d.ehp * .7457f * .65f / top; var push = new WaterForce(); WaterState w = Still(40, 0, 1.025f); w.velocity = new Vector3(0, top, 0); w.mass = (float)r.sub; hull.Push(w, push); float bare = -push.force.y; brake = Mathf.Max(0, want - bare) / (top * top); want = Mathf.Max(want, bare);
            float a = .2f, b = 4; drive.now = 1; for (int i = 0; i < 24; i++) { drive.horsepower = (float)d.ehp * (a + b) / 2; drive.Push(w.up, w.height, top, w.density, (at, kN) => { }); if (drive.thrust < want) a = (a + b) / 2; else b = (a + b) / 2; } motor = (float)d.ehp * (a + b) / 2; drive.now = drive.thrust = 0; drive.horsepower = diesel;
            blaze = new Blaze { full = (float)r.hp, left = (float)r.hp, pumps = .6f, fight = .05f * (float)r.eff, feed = .02f };
            var q = dive; q.weight = weight; q.body = hull.volume; q.vent = (float)r.dive * .45f; q.clear = (float)r.dive * .35f; q.bottles = q.bottlesFull = (float)r.air; q.quickFull = .005f * (float)r.sub; q.length = form.L; q.draft = form.T; q.deck = (float)r.tower; q.peri = (float)r.peri; q.middle = (float)(.25 + d.ph * d.Tall / 2);
            q.safe = (float)r.safe; q.collapse = (float)r.collapse; q.planeArea = .013f * form.L * (float)d.ph; q.bowAt = form.Bow * .8f; q.sternAt = form.Stern * .93f; q.kwh = q.kwhFull = (float)r.kwh; q.hotel = (float)r.hotel; q.exponent = d.cell == "high" ? .15f : d.cell == "old" ? .22f : .2f;
            q.motorKw = (float)d.ehp * .7457f; q.chargeKw = q.kwhFull / 5; q.snorkel = d.snork > 0; q.snort = (float)(r.snort / r.kn); q.pump = .017f * (float)r.sub / 870 * (.7f + .15f * d.skill); int n = d.bulk + 1; float one = .62f * (float)(.78 * Math.PI / 4 * d.ph * d.ph * d.Times * d.pl) / n;
            for (int i = 0; i < n; i++) q.Cells.Add(new Cell { y = (float)d.pl * ((i + .5f) / n - .5f) - form.shift * .5f, volume = one }); q.engineCell = Mathf.Min(n - 1, n / 4); Sea(1.025f); q.air = q.cap * 1.4f;
        }
        public static float Screw(SubDesign d, SubFigures r) { return Mathf.Clamp(.30f * Mathf.Pow((float)(d.hp / d.shafts), .235f), .9f, (float)d.ph * .55f); }      // m across. ESTIMATE

        /// <summary>In another sea she needs other water in her tanks to hang in it, and it must lie where she then stays level.</summary>
        public override void Sea(float density) { Density = dive.Density = density; dive.cap = Mathf.Max(1, dive.body - weight / density); dive.tankY = hull.centre.y * dive.body / dive.cap; dive.tankUp = form.kb; }

        public override void Flood(Vector3 up, float height, float seconds, float hurry)
        {
            float depth = -height; float ran = Mathf.Abs(drive.now); float free = dive.Breathes ? (dive.Depth > dive.deck - .3f ? .45f : 1) * (float)d.hp * .7457f : 0;
            dive.Step(depth, seen ? rate : 0, seconds, hurry, Pace, shaft, dive.Breathes ? Mathf.Max(0, free * (1 - ran)) : 0, Power); blaze.Step(seconds * hurry / 60, Power);
        }
        public override float Weigh(out Vector3 moment) { return dive.Weigh(out moment); }
        public override int Holed { get { return dive.Cells.Count(c => c.hole > 0); } }
        public override float Power { get { return blaze != null && blaze.BurntOut || dive.Cells.Count > 0 && dive.Cells[dive.engineCell].Fill > .45f || !dive.Breathes && dive.kwh <= 0 ? 0 : 1; } }
        /// <summary>Knots she can make now, dived on what the battery still gives.</summary>
        public bool Electric { get { return !dive.Breathes; } }

        public override void Push(WaterState w, float ask, Action<Vector3, Vector3> add)
        {
            rate = -Vector3.Dot(w.velocity, w.up); seen = true; speed = w.velocity.y; float climb = Mathf.Asin(Mathf.Clamp(w.up.y, -1, 1)), depth = -w.height;
            bool air = dive.Breathes; drive.horsepower = air ? diesel : motor; if (air && depth > dive.deck - .3f) ask = Mathf.Clamp(ask, -.17f, .17f);      // the snorkel gives the diesels air for a slow run only
            drive.Step(ask, Power, w.step); shaft = air ? 0 : Mathf.Abs(drive.now) * dive.motorKw; drive.Push(w.up, w.height, w.velocity.y, w.density, (at, kN) => add(at, Vector3.up * kN));
            float wet = Mathf.Clamp01((depth - form.T) / Mathf.Max(.5f, dive.deck - form.T)); add(new Vector3(0, 0, -(float)r.kg), new Vector3(0, -(rough + (brake - rough) * wet) * w.velocity.y * Mathf.Abs(w.velocity.y) * w.density / 1.025f, 0));
            dive.Push(depth, rate, climb, -w.spin.x, w.velocity.y, -w.velocity.z, wet, w.step, add, twist => { const float arm = 10; add(new Vector3(0, arm, 0), new Vector3(0, 0, twist.x / (2 * arm))); add(new Vector3(0, -arm, 0), new Vector3(0, 0, -twist.x / (2 * arm))); });
        }

        // ---- hits
        Cell At(float y) { return dive.Cells.OrderBy(c => Mathf.Abs(c.y - y)).First(); }
        /// <summary>An explosion or a shot at this place. Under water the shock of the charge counts, by its weight and how far it is from the pressure hull (SubDesign.Shock).</summary>
        public override Strike Struck(string kind, Vector3 at, float tnt, float away, float caliber, float pierces, bool under)
        {
            float up = Mathf.Clamp(-at.z, 0, form.top), bare = Mathf.Max(0, form.Widest(at.y) - (float)(d.ph * d.Broad / 2)); var s = new Strike { Kind = kind, Tnt = tnt, Away = away, Along = at.y, Height = -at.z, Starboard = at.x >= 0, UnderWater = under }; Cell c = At(at.y); string what;
            if (caliber > 0)
            {
                bool through = -at.z < .3f + d.ph * d.Tall && pierces > d.mm + 8; if (through) { float hole = caliber * caliber * 7.9e-7f * 2.5f; c.hole += hole; c.holeUp = up; s.Wide = s.Tall = caliber / 1000; s.Opened = 1; dive.strength *= .93f; } what = through ? "a hole in the pressure hull" : "nothing vital";
            }
            else
            {
                float shock = (float)d.Shock(tnt, away + bare + .3f) * (under ? 1 : .35f) / Mathf.Max(.5f, dive.strength);
                if (shock >= 1) { float hole = .25f * shock * shock; c.hole += Mathf.Min(hole, 12); c.holeUp = up; s.Wide = s.Tall = Mathf.Sqrt(Mathf.Min(hole, 12)); s.Opened = 1; foreach (Cell n in dive.Cells) if (n != c && shock > 2 && Mathf.Abs(n.y - at.y) < c.volume / (float)(d.ph * d.ph * .6) * 1.1f) { n.hole += Mathf.Min(hole, 12) * .4f; n.holeUp = up; s.Opened++; } dive.strength *= .7f; }
                else if (shock > .5f) { c.leak += .002f * (shock - .5f); c.holeUp = up; dive.strength *= 1 - .3f * (shock - .5f); dive.kwh *= 1 - .3f * (shock - .5f); }
                blaze.Hit(blaze.full * .22f * shock * shock); if (shock > 1 && at.y < .8f * form.Stern) drive.Lose(at); what = shock >= 1 ? "the pressure hull is torn open" : shock > .5f ? "leaks, broken battery cells" : "shaken, nothing worse";
            }
            s.Told = string.Format("{0}, {1} {2:0} m {3} of the middle: {4}", kind, s.Starboard ? "starboard" : "port", Mathf.Abs(at.y), at.y >= 0 ? "ahead" : "astern", what); return s;
        }
        public override BombHit Bombed(BombKind kind, float pierces, float tnt, float y, bool parked) { return new BombHit { kind = kind, where = "casing" }; }      // the shock has been counted by Struck
        public override void Torpedoed(float tnt) { }
        public override void Mend() { dive.Mend(); blaze.left = blaze.full; blaze.fire = blaze.lost = 0; for (int i = 0; i < drive.lost.Length; i++) drive.lost[i] = false; }
        public override string Write() { return dive.Write(); }
        public override void Read(string saved) { dive.Read(saved); }
    }
}
