// A submarine's design read and worked out, for the part. No calls into the game.
namespace KerbachEngineering.Design
{
    public class SubPlan : ShipPlan
    {
        public readonly SubDesign d; public readonly SubFigures r;
        public SubPlan(string design) : this(SubDesign.Parse(design)) { }
        public SubPlan(SubDesign design)
        {
            d = design; r = d.Figures(); line = d.ToString(); weight = (float)r.w; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.hp; caliber = (float)d.gun; length = (float)d.len; beam = (float)d.beam; deck = (float)r.deck;
        }
        public override ShipModel Model() { return SubBuilder.Build(d, r); }
    }
}
