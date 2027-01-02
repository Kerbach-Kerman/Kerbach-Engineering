// A designed destroyer as the sea, torpedoes, bombs and shells meet her. Made from the same design, lines and figures as her drawing; her rooms, fire and how her back breaks come from the window's own damage test
// (../destroyerdesign/DestroyerTrial.cs), so both tell the same. No calls into the game; tests/run.sh sails and sinks her without KSP.
// Axes of the hull: x starboard, y ahead, z down, origin on the keel amidships. Metres and tonnes. ESTIMATE marks figures without a source.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public class DestroyerBody : ShipAfloat
    {
        public readonly DestroyerDesign d; public readonly DestroyerFigures r; public readonly HullForm form;
        readonly float pumps, aft, fore; readonly int units;
        float share = 1, there; public bool Broke { get; private set; }         // share of the machinery that bombs have left; kg of TNT that burst under her middle

        public override float Long { get { return form.L; } } public override float Top { get { return form.top; } } public override float Draft { get { return form.T; } }
        public override float Half(float y, float h) { return form.Half(y, h); } public override float End(float h, bool ahead) { return form.End(h, ahead); }
        public override Vector3 RudderAt { get { return new Vector3(0, -Long * .465f, -Draft * .5f); } }
        /// <summary>What the rudder does, not its size: so that she turns in the circle that the window gives. A real one is about twice as large; the water's model, made for full hulls, lets a slender one swing too easily. ESTIMATE</summary>
        public override float RudderArea { get { return (d.rud > 1 ? .0125f : .010f) * Long * Draft; } }

        public DestroyerBody(DestroyerShipPlan plan, ShipModel model)
        {
            d = plan.d; r = plan.r; form = model.form; deck = model.deck; weight = (float)r.t; mass = (float)r.kg;
            var v = new List<Vector3>(); var t = new List<int>(); ShipBody.Closed(form, 48, v, t); hull = WaterHull.From(v, t, 24); hull.ship = true; mass += Mathf.Clamp(Steady(1.025f) - (float)r.gm, -.3f, .3f);      // by decimetres, so that she is as steady as the window says
            drive = new Drive { horsepower = (float)d.shp, wide = (float)d.Screw(r.T), screws = model.screws.Select(ShipKit.Ready).ToArray(), lost = new bool[model.screws.Count], change = 30 }; Tune((float)r.kn * .5144f);
            flooding = DestroyerTrial.Rooms(d, r, form); pumps = flooding.pumps; blaze = DestroyerTrial.Fire(d, r); units = d.units > 0 ? 2 : 1; DestroyerTrial.Engines(d, r, out aft, out fore);
        }

        public override float Power { get { return Mathf.Min(flooding.Power, share); } }
        public override void Flood(Vector3 up, float height, float seconds, float hurry) { flooding.pumps = pumps * share; base.Flood(up, height, seconds, hurry); }

        /// <summary>An explosion or a shot at this place of the hull. away: metres between the charge and the hull; tnt: kg. caliber, pierces: mm, for a shot that only makes a small hole. Nothing on a destroyer's side stops one.</summary>
        public override Strike Struck(string kind, Vector3 at, float tnt, float away, float caliber, float pierces, bool under)
        {
            float wide, tall; int inward; if (caliber > 0) { wide = tall = caliber / 1000; inward = 0; } else { Hole.Size(tnt, under, out wide, out tall, out inward); float weaker = Mathf.Clamp01(1 - away / Mathf.Max(1, wide)) * DestroyerTrial.Torn(d); wide *= weaker; tall *= weaker; }
            if (caliber <= 0 && Mathf.Min(wide, tall) < .05f) wide = tall = 0;      // the plates only dent. KSP, 2027-01-02: a bomb 1.3 m off gave a "hole of 0.0 x 0.0 m"
            var s = new Strike { Kind = kind, Tnt = tnt, Away = away, Wide = wide, Tall = tall, Along = at.y, Height = -at.z, Starboard = at.x >= 0, UnderWater = under };
            if (wide > 0 && -at.z < form.top) s.Opened = flooding.Hit(s.Starboard, at.y, Mathf.Clamp(-at.z, 0, form.top), wide, tall, inward);
            bool near = under && caliber <= 0 && tnt > 100 && away < 3, now = false; if (near && at.y < -.375f * form.L) drive.Lose(at);
            if (near && Mathf.Abs(at.y) < .2f * form.L) { there += tnt; if (!Broke && DestroyerTrial.Breaks(r, there)) { now = Broke = true; DestroyerTrial.Break(flooding, form, at.y); } }
            s.Told = string.Format(CultureInfo.InvariantCulture, "{0}, {1} {2:0} m {3} of the middle, {4:0} m over the keel: {5}{6}", kind, s.Starboard ? "starboard" : "port", Mathf.Abs(at.y), at.y >= 0 ? "ahead" : "astern", -at.z, s.Opened == 0 ? "no compartment opened" : string.Format(CultureInfo.InvariantCulture, "hole of {0:0.0} x {1:0.0} m, {2} compartments", wide, tall, s.Opened), now ? ". Her back is broken" : ""); return s;
        }
        public override void Torpedoed(float tnt) { blaze.Hit(DestroyerTrial.Blow * Bomb.Size(tnt, 300)); }
        public override BombHit Bombed(BombKind kind, float pierces, float tnt, float y, bool parked)
        {
            BombHit h = DestroyerTrial.Bombed(d, r, kind, pierces, tnt, y); blaze.Hit(h); if (h.where == "machinery" && tnt > 20) share = Mathf.Max(0, share - 1f / units); return h;
        }

        public override void Mend() { base.Mend(); share = 1; there = 0; Broke = false; }
        // her rooms, then ~ and what bombs and torpedoes did to engines and keel
        public override string Write() { return flooding.Write() + "~" + string.Format(CultureInfo.InvariantCulture, "{0:0.##};{1:0};{2}", share, there, Broke ? 1 : 0); }
        public override void Read(string saved)
        {
            string[] half = (saved ?? "").Split('~'); share = 1; there = 0; Broke = false; float a, b; if (half.Length > 1) { string[] w = half[1].Split(';'); if (w.Length == 3 && float.TryParse(w[0], NumberStyles.Float, CultureInfo.InvariantCulture, out a) && float.TryParse(w[1], NumberStyles.Float, CultureInfo.InvariantCulture, out b)) { share = Mathf.Clamp01(a); there = Mathf.Max(0, b); if (w[2] == "1") { Broke = true; DestroyerTrial.Break(flooding, form, 0); } } }
            foreach (Room o in flooding.Rooms) o.hole = o.leak = o.water = 0; flooding.Read(half[0]);      // the break's own holes are among the saved ones
        }
    }
}
