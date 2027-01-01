// A designed destroyer read and worked out, for the part. No calls into the game.
namespace KerbachEngineering.Design
{
    public class DestroyerShipPlan : ShipPlan
    {
        public readonly DestroyerDesign d; public readonly DestroyerFigures r;
        public DestroyerShipPlan(string design) { d = DestroyerDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)d.mc; length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt; }
        public override ShipModel Model() { return DestroyerBuilder.Build(d, r); }
    }
}
