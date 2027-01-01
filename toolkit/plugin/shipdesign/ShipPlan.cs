// A design of any kind, read and worked out: all that the part (../shippart) needs to know before she swims. Each kind has its own; carriers' is here. No calls into the game.
using System;

namespace KerbachEngineering.Design
{
    /// <summary>A design read and worked out: what the part needs to know of it before she swims. Metres, tonnes, millimetres.</summary>
    public abstract class ShipPlan
    {
        public string line;                                     // the whole design as it is saved, tidied
        public float weight, keel, cost, horsepower, caliber, length, beam, deck;       // keel: centre of mass over the keel; cost in funds; deck: height over the keel on which other parts stand
        /// <summary>Her shapes, with plain guns on their places. Worked out when asked for.</summary>
        public abstract ShipModel Model();
    }

    public class CarrierPlan : ShipPlan
    {
        public readonly ShipDesign d; public readonly ShipFigures r;
        public CarrierPlan(string design)
        {
            d = ShipDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)Math.Max(d.bc, d.hc); length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt;
        }
        public override ShipModel Model() { return ShipBuilder.Build(d, r, true); }
    }
}
