// Any kind of designed ship as the sea, a torpedo and her engines meet her: what the part's module (ShipPart.cs) needs of her while she swims. Each kind of ship inherits this and says how wide she is at any place.
// What a kind leaves alone works as on a carrier: rooms that flood, pumps, fire, propellers, one rudder. No calls into the game.
// Axes of the hull: x starboard, y ahead, z down, origin on the keel amidships. Metres, tonnes, kilonewtons.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public abstract class ShipAfloat
    {
        public WaterHull hull { get; protected set; } public Flooding flooding { get; protected set; } public Drive drive { get; protected set; } public Blaze blaze { get; protected set; }
        public float deck { get; protected set; } public float weight { get; protected set; }       // where parts stand, over the keel; t, dry
        public float mass { get; protected set; }                                                   // centre of mass over the keel, dry

        /// <summary>The ship of a plan, by the kind that the plan belongs to.</summary>
        public static ShipAfloat Of(ShipPlan plan, ShipModel model)
        {
            if (makers == null) { makers = new Dictionary<Type, Type>(); foreach (Type t in typeof(ShipAfloat).Assembly.GetTypes()) if (t.IsSubclassOf(typeof(ShipAfloat)) && !t.IsAbstract) foreach (var c in t.GetConstructors()) { var p = c.GetParameters(); if (p.Length == 2 && p[0].ParameterType.IsSubclassOf(typeof(ShipPlan)) && p[1].ParameterType == typeof(ShipModel)) makers[p[0].ParameterType] = t; } }
            Type of; if (!makers.TryGetValue(plan.GetType(), out of)) throw new Exception("no ship at sea for " + plan.GetType().Name); return (ShipAfloat)Activator.CreateInstance(of, plan, model);
        }
        static Dictionary<Type, Type> makers;

        // ---- her lines
        public abstract float Long { get; }                     // of the water line
        public abstract float Top { get; }                      // of the watertight hull, over the keel
        public abstract float Draft { get; }                    // at full load, by the rules
        /// <summary>Half her width at this place, 0 outside.</summary>
        public abstract float Half(float y, float h);

        /// <summary>Where bow (ahead) or stern ends at this height, metres from the middle.</summary>
        public abstract float End(float h, bool ahead);

        // ---- what differs between kinds
        /// <summary>Has she a flight deck and a hangar? Without one the modules for them keep quiet.</summary>
        public virtual bool FlightDeck { get { return false; } }
        public virtual Vector3 RudderAt { get { return new Vector3(0, -Long * .462f, -Draft * .45f); } }
        public virtual float RudderArea { get { return .0205f * Long * Draft; } }       // 2 % of length x draft is usual for large warships. ESTIMATE
        /// <summary>Is this place over the deck where others may stand, at most so many metres outside its edge?</summary>
        public virtual bool Over(float x, float y, float outside = 0) { return false; }
        public abstract Strike Struck(string kind, Vector3 at, float tnt, float away, float caliber, float pierces, bool under);
        public abstract BombHit Bombed(BombKind kind, float pierces, float tnt, float y, bool parked);
        public virtual void Torpedoed(float tnt) { blaze.Hit(1500 * Bomb.Size(tnt, 300)); }

        // ---- in flight. up, height: as in WaterState; hurry: how many times faster than the game rooms flood and fire burns
        public float Density = 1.025f;                          // of the sea, t/m3
        public virtual void Sea(float density) { Density = density; if (flooding != null) flooding.Density = density; }
        /// <summary>Every .2 s: water in her rooms, pumps, fire.</summary>
        public virtual void Flood(Vector3 up, float height, float seconds, float hurry) { flooding.Step(up, height, seconds * hurry); blaze.Step(seconds * hurry / 60, Power); if (blaze.BurntOut) flooding.Stop(); }     // burnt out: no engines, no pumps, and she drifts as a wreck
        /// <summary>Tonnes of water in her, tanks too, and its moment about the hull's origin.</summary>
        public virtual float Weigh(out Vector3 moment) { return flooding.Weigh(out moment); }
        public virtual float Power { get { return flooding.Power; } }       // share of the machinery that still runs
        public virtual int Holed { get { return flooding.Holed; } }
        /// <summary>Every physics step: engines, and what else pushes her but the water on her hull. ask: -1 to 1; add: place and force in the hull's axes.</summary>
        public virtual void Push(WaterState w, float ask, Action<Vector3, Vector3> add) { drive.Step(ask, Power, w.step); drive.Push(w.up, w.height, w.velocity.y, w.density, (at, kN) => add(at, Vector3.up * kN)); }
        public virtual void Mend() { flooding.Mend(); blaze.left = blaze.full; blaze.fire = blaze.lost = 0; for (int i = 0; i < drive.lost.Length; i++) drive.lost[i] = false; }
        // her rooms and whatever else a kind has to keep, on one line without = { }
        public virtual string Write() { return flooding.Write(); }
        public virtual void Read(string saved) { flooding.Read(saved); }

        // ---- at rest

        // The window's speed follows real ships' power and weight; the water's drag comes from model tests and makes full hulls up to 12 % slower. So that she runs as fast as the window says, the propellers
        // work a little better or worse than usual.
        protected void Tune(float speed)
        {
            var push = new WaterForce(); WaterState w = Still(Floats(1.025f), 0, 1.025f); w.velocity = new Vector3(0, speed, 0); w.mass = weight; hull.Push(w, push); float drag = -push.force.y, a = .6f, b = 1.8f; if (drag <= 0) return; float full = drive.horsepower; drive.now = 1;
            for (int i = 0; i < 20; i++) { drive.horsepower = full * (a + b) / 2; drive.Push(w.up, w.height, speed, w.density, (at, kN) => { }); if (drive.thrust < drag) a = (a + b) / 2; else b = (a + b) / 2; }
            Tuned = (a + b) / 2; drive.now = drive.thrust = 0;
        }
        public float Tuned { get; private set; }

        protected static WaterState Still(float draft, float lean, float density)
        {
            float a = lean * Mathf.Deg2Rad; return new WaterState { up = new Vector3(-Mathf.Sin(a), 0, -Mathf.Cos(a)), height = -draft, gravity = 9.81f, density = density, step = .02f, mass = 1 };
        }
        /// <summary>How deep she lies, upright and dry, in water of this density, t/m3.</summary>
        public float Floats(float density)
        {
            float a = 0, b = Top; var push = new WaterForce(); for (int i = 0; i < 24; i++) { float m = (a + b) / 2; hull.Push(Still(m, 0, density), push); if (push.floating > weight * 9.81f) b = m; else a = m; } return a;
        }
        /// <summary>Metacentric height: leaned by a degree, how long is the arm that rights her?</summary>
        public float Steady(float density)
        {
            var push = new WaterForce(); hull.Push(Still(Floats(density), 1, density), push); return Mathf.Abs(push.torque.y) / (push.floating * Mathf.Sin(Mathf.Deg2Rad)) - mass;
        }

        // ---- where things are

        /// <summary>The point of the hull's side or bottom nearest to this place. A place inside the hull gets the side beside it.</summary>
        public Vector3 Nearest(Vector3 p)
        {
            float side = p.x < 0 ? -1 : 1, x = Mathf.Abs(p.x), long_ = Long / 2 * 1.06f, y = Mathf.Clamp(p.y, -long_, long_), h = Mathf.Clamp(-p.z, 0, Top), best = float.MaxValue; if (Within(p)) return new Vector3(side * Half(p.y, -p.z), p.y, p.z);
            float along = long_, upBy = Top;                      // search ever closer around the best place so far
            for (int round = 0; round < 12; round++)
            {
                float y0 = y, h0 = h;
                for (int i = -6; i <= 6; i++) for (int k = -6; k <= 6; k++)
                {
                    float b = Mathf.Clamp(h0 + upBy * k / 6, 0, Top), a = Mathf.Clamp(y0 + along * i / 6, -End(b, false), End(b, true)), w = Half(a, b); if (b <= 0 || b >= Top) w = Mathf.Min(x, w);
                    float far = (x - w) * (x - w) + (p.y - a) * (p.y - a) + (-p.z - b) * (-p.z - b); if (far < best) { best = far; y = a; h = b; }
                }
                along *= .4f; upBy *= .4f;
            }
            float half = Half(y, h); return new Vector3(side * (h > 0 && h < Top ? half : Mathf.Min(x, half)), y, -h);
        }
        public bool Within(Vector3 p) { return -p.z >= 0 && -p.z <= Top && Mathf.Abs(p.x) < Half(p.y, -p.z); }
        /// <summary>Metres between a charge and the ship.</summary>
        public virtual float Away(Vector3 p) { return Within(p) ? 0 : (Nearest(p) - p).magnitude; }
        /// <summary>The place on deck where a shot or hole test begins: her side at half the draft.</summary>
        public Vector3 Side(bool starboard, float y) { float h = Draft * .5f; return new Vector3((starboard ? 1 : -1) * Half(y, h), y, -h); }

        /// <summary>What a hit did, for the log, the menu and the tests.</summary>
        public class Strike { public string Kind, Told; public float Tnt, Away, Wide, Tall, Along, Height; public bool Starboard, UnderWater; public int Opened; }
    }
}
