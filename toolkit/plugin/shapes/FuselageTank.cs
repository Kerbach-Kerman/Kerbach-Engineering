// The inside of the procedural fuselage: hollow, with a wall of the player's thickness and open or closed ends, and a fuel tank whose fuels share the
// room there is (the idea of the tanks in Realism Overhaul, none of its code). The amounts follow the shape while it is being changed. The fuels: FuelMix.cs.
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachProceduralFuselage
    {
        [KSPField(isPersistant = true)] public bool hollow;
        [KSPField(isPersistant = true)] public float wall = .05f;       // metres
        [KSPField(isPersistant = true)] public bool openRear = true;
        [KSPField(isPersistant = true)] public bool openFront = true;
        // the cap of an end comes off by itself while a part is attached there, unless the player put it back
        [KSPField(isPersistant = true)] public bool keepRearCap, keepFrontCap;
        // something is attached there. Kept as it was at launch: no cap appears when a part comes off in flight
        [KSPField(isPersistant = true)] public bool rearJoined, frontJoined;

        public bool IsOpen(bool front) { return front ? openFront || frontJoined && !keepFrontCap : openRear || rearJoined && !keepRearCap; }

        /// <summary>Opens or closes an end by hand. With a part attached, opening it only takes back that the cap was to stay.</summary>
        public void OpenEnd(bool front, bool open)
        {
            bool joined = front ? frontJoined : rearJoined, always = open && !joined, keep = !open && joined;
            if (front) { openFront = always; keepFrontCap = keep; } else { openRear = always; keepRearCap = keep; }
            Edited();
        }

        // in the editor: did a part come or go at an end?
        void WatchEnds()
        {
            AttachNode rear = part.FindAttachNode("bottom"), front = part.FindAttachNode("top");
            bool rearNow = rear != null && rear.attachedPart != null, frontNow = front != null && front.attachedPart != null;
            if (rearNow == rearJoined && frontNow == frontJoined) return;
            bool wasRear = IsOpen(false), wasFront = IsOpen(true), fits = Fitted.Exists(f => f.end == 1 && rearNow != rearJoined || f.end == 2 && frontNow != frontJoined);
            rearJoined = rearNow; frontJoined = frontNow;
            if ((fits || (hollow || Bay != null) && (wasRear != IsOpen(false) || wasFront != IsOpen(true))) && isActiveAndEnabled) Changed(false);
        }
        [KSPField(isPersistant = true)] public bool tank;
        [KSPField(isPersistant = true)] public string fuels = "LiquidFuel:1";          // the share of the tank that each fuel gets

        // set in the .cfg
        [KSPField] public float tankUse = .85f;             // the share of the inside that a tank can fill, between frames and pipes
        [KSPField] public float tankMass = .08f;            // t per m3 a tank holds: kg per litre
        [KSPField] public float tankCost = 60;              // funds per m3

        float inside;                                       // m3 within the skin, or within the walls if hollow
        int mixed;                                          // which of the craft's engines the tank was last filled for

        /// <summary>What a tank in here holds, in m3.</summary>
        public float TankVolume { get { MeasureOnce(); return inside * tankUse; } }

        public float Share(string fuel) { return FuelMix.Share(fuels, fuel); }

        /// <summary>Gives one fuel a share of the tank, as far as the others leave room.</summary>
        public void SetShare(string fuel, float share) { fuels = FuelMix.With(fuels, fuel, share); Edited(); }

        /// <summary>Fills the tank with what the craft's engines burn. Pressed again: for the next kind of engine. Returns what to tell the player.</summary>
        public string FillForEngines()
        {
            string before = fuels, said = FuelMix.ForEngines(ref fuels, ref mixed);
            if (fuels != before) Edited();
            return said;
        }

        void FillTank() { FuelMix.Fill(part, tank ? TankVolume : 0, fuels); }
        float FuelCost { get { return FuelMix.Cost(part); } }
        float FuelMass { get { return FuelMix.Mass(part); } }
    }
}
