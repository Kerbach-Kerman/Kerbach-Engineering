// The submarine as one of the kinds of ship behind the one window and the one part (../shipdesign/Kinds.cs). No calls into the game.
using System;
using System.Collections.Generic;

namespace KerbachEngineering.Design
{
    public class SubKind : ShipKind
    {
        public override string Key { get { return "sub"; } }
        public override string Title { get { return "Submarine"; } }
        public override int Place { get { return 2; } }
        public override DesignFamily Family { get { return SubFamily.One; } }
        public override string First { get { return SubDesign.Of("Type VIIC").ToString(); } }
        public override ShipPlan Plan(string design) { return new SubPlan(design); }
        public override void Lists(Func<List<KeyValuePair<string, string>>> own, Func<List<Plane>> craft) { SubFamily.One.Own = own; }
    }
}
