// A design of any kind, read and worked out: all that the part (../shippart) needs to know before she swims. Each kind has its own; carriers' is here. No calls into the game.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A gun that stands on deck as a part of its own, one of the gun designer's ship mounts (../gundesign/ShipMount.cs), so that it can fire and be shot away. Its weight and price are among the ship's and go over to it.</summary>
    public class DeckGun
    {
        public int place; public string part, design, ammo; public string[] locks;      // place: which of her main guns; design: a whole line of the gun designer's; locks: options that must be researched first
        public Vector3 at; public float way;                    // its foot in the hull's axes (x starboard, y ahead, z down, from the keel amidships); where it looks at rest, degrees to starboard of ahead
        public float port, starboard;                           // how far it may turn to each side from there
        public float tonnes, cost, high; public int rounds;     // high: centre of mass over its foot; rounds: its share of the magazine
    }

    /// <summary>A design read and worked out: what the part needs to know of it before she swims. Metres, tonnes, millimetres.</summary>
    public abstract class ShipPlan
    {
        public string line;                                     // the whole design as it is saved, tidied
        public float weight, keel, cost, horsepower, caliber, length, beam, deck;       // keel: centre of mass over the keel; cost in funds; deck: height over the keel on which other parts stand
        /// <summary>Her shapes, with plain guns on their places. Worked out when asked for.</summary>
        public abstract ShipModel Model();
        /// <summary>The same without the guns of these places: parts of their own stand there.</summary>
        public virtual ShipModel Model(ICollection<int> apart) { return Model(); }
        /// <summary>The guns that can be parts of their own. Empty for kinds whose guns are still only shapes.</summary>
        public virtual List<DeckGun> DeckGuns { get { return None; } }
        static readonly List<DeckGun> None = new List<DeckGun>();
        public float speed;                                     // m/s at full power, for BDArmory's pilot; 0: not told
    }

    public class CarrierPlan : ShipPlan
    {
        public readonly ShipDesign d; public readonly ShipFigures r;
        public CarrierPlan(string design)
        {
            d = ShipDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)Math.Max(d.bc, d.hc); length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt; speed = (float)r.kn * .5144f;
        }
        public override ShipModel Model() { return ShipBuilder.Build(d, r, true); }
    }
}
