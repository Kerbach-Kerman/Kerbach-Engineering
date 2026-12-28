// The inside of the procedural fuselage: hollow, with a wall of the player's thickness and open or closed ends, and a fuel tank whose fuels share the
// room there is (the idea of the tanks in Realism Overhaul, none of its code). The tank holds KSP's own resources, at the weight the real fuel has per
// litre: KSP counts 5 litres to a unit, which would make petrol as heavy as water. The amounts follow the shape while it is being changed.
using System.Collections.Generic;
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
            bool wasRear = IsOpen(false), wasFront = IsOpen(true);
            rearJoined = rearNow; frontJoined = frontNow;
            if ((hollow || Bay != null) && (wasRear != IsOpen(false) || wasFront != IsOpen(true)) && isActiveAndEnabled) Changed(false);
        }
        [KSPField(isPersistant = true)] public bool tank;
        [KSPField(isPersistant = true)] public string fuels = "LiquidFuel:1";          // the share of the tank that each fuel gets

        // set in the .cfg
        [KSPField] public float tankUse = .85f;             // the share of the inside that a tank can fill, between frames and pipes
        [KSPField] public float tankMass = .08f;            // t per m3 a tank holds: kg per litre
        [KSPField] public float tankCost = 60;              // funds per m3

        /// <summary>A fuel a tank can hold: KSP's name for it, the name in the window, and the real one's weight in kg per litre.</summary>
        public class Fuel
        {
            public string name, title, hint; public float weight;
            public PartResourceDefinition Definition { get { return PartResourceLibrary.Instance == null ? null : PartResourceLibrary.Instance.GetDefinition(name); } }
        }

        public static readonly Fuel[] Fuels =
        {
            new Fuel { name = "LiquidFuel", title = "Gasoline", weight = .72f, hint = "KSP's Liquid Fuel, for piston engines and jets. Weighs 0.72 kg per litre, as gasoline does" },
            new Fuel { name = "Oxidizer", title = "Oxidizer", weight = 1.36f, hint = "KSP's Oxidizer, for rocket engines. Weighs 1.36 kg per litre, as the Me 163's T-Stoff did" },
            new Fuel { name = "MonoPropellant", title = "Monoprop", weight = 1.01f, hint = "KSP's Monopropellant, for thrusters. Weighs 1.01 kg per litre, as hydrazine does" },
        };

        float inside;                                       // m3 within the skin, or within the walls if hollow
        int mixed;                                          // which of the craft's engines the tank was last filled for

        /// <summary>What a tank in here holds, in m3.</summary>
        public float TankVolume { get { MeasureOnce(); return inside * tankUse; } }

        public float Share(string fuel)
        {
            foreach (string part in fuels.Split(','))
            {
                string[] f = part.Split(':');
                float share;
                if (f.Length == 2 && f[0] == fuel && float.TryParse(f[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out share) && share >= 0) return Mathf.Clamp01(share);
            }
            return 0;
        }

        /// <summary>Gives one fuel a share of the tank, as far as the others leave room.</summary>
        public void SetShare(string fuel, float share)
        {
            float room = 1;
            foreach (Fuel other in Fuels) if (other.name != fuel) room -= Share(other.name);
            var shares = new Dictionary<string, float>();
            foreach (Fuel each in Fuels) shares[each.name] = each.name == fuel ? Mathf.Clamp(share, 0, Mathf.Max(0, room)) : Share(each.name);
            SetShares(shares);
        }

        void SetShares(Dictionary<string, float> shares)
        {
            var text = new List<string>();
            foreach (KeyValuePair<string, float> each in shares) if (each.Value > .0005f) text.Add(each.Key + ":" + each.Value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture));
            fuels = string.Join(",", text.ToArray());
            Edited();
        }

        /// <summary>Fills the tank with what the craft's engines burn, in the proportion in which they burn it. Pressed again: for the next kind of engine.
        /// Returns what to tell the player.</summary>
        public string FillForEngines()
        {
            var mixes = new List<Dictionary<string, float>>(); var seen = new List<string>(); var names = new List<string>();
            foreach (Part p in EditorLogic.fetch.ship.parts)
                foreach (ModuleEngines engine in p.Modules.GetModules<ModuleEngines>())
                {
                    var mix = new Dictionary<string, float>(); float all = 0;
                    foreach (Propellant burnt in engine.propellants)
                    {
                        Fuel fuel = System.Array.Find(Fuels, f => f.name == burnt.name);
                        if (fuel == null || fuel.Definition == null) continue;
                        float litres = burnt.ratio * fuel.Definition.density / fuel.weight;            // in proportion: the ratio counts units
                        mix[fuel.name] = litres; all += litres;
                    }
                    if (all <= 0) continue;
                    var key = new List<string>();
                    foreach (Fuel fuel in Fuels) if (mix.ContainsKey(fuel.name)) { mix[fuel.name] /= all; key.Add(fuel.name + mix[fuel.name].ToString("0.000")); }
                    string text = string.Join(",", key.ToArray());
                    if (seen.Contains(text)) continue;
                    seen.Add(text); mixes.Add(mix); names.Add(p.partInfo.title);
                }
            if (mixes.Count == 0) return "There is no engine on the craft that burns any of these.";
            int which = mixed++ % mixes.Count;
            SetShares(mixes[which]);
            return "Filled for " + names[which] + "." + (mixes.Count > 1 ? " Press again for the next engine." : "");
        }

        // the part's resources as the tank wants them: a new one full, one that was there as full as before. Only in the editor; a flight has its own amounts
        void FillTank()
        {
            if (!HighLogic.LoadedSceneIsEditor || PartResourceLibrary.Instance == null) return;
            bool other = false;
            foreach (Fuel fuel in Fuels)
            {
                PartResourceDefinition definition = fuel.Definition;
                if (definition == null || definition.density <= 0) continue;
                double most = tank ? TankVolume * Share(fuel.name) * fuel.weight / definition.density : 0;          // m3 * t per m3 / t per unit
                PartResource there = part.Resources.Get(fuel.name);
                if (most < .01)
                {
                    if (there != null) { part.RemoveResource(fuel.name); other = true; }
                }
                else if (there == null)
                {
                    var node = new ConfigNode("RESOURCE");
                    node.AddValue("name", fuel.name); node.AddValue("amount", most); node.AddValue("maxAmount", most);
                    part.AddResource(node);
                    other = true;
                }
                else if (System.Math.Abs(there.maxAmount - most) > 1e-4)
                {
                    double full = there.maxAmount > 0 ? there.amount / there.maxAmount : 1;
                    there.maxAmount = most; there.amount = most * full;
                }
            }
            if (!other) return;
            part.ResetSimulationResources();
            MonoUtilities.RefreshPartContextWindow(part);
        }

        // KSP takes the price of a full tank out of a part's price to show the fuel apart, so it has to be in there
        float FuelCost
        {
            get
            {
                float cost = 0;
                foreach (Fuel fuel in Fuels)
                {
                    PartResource there = part.Resources.Get(fuel.name);
                    if (there != null) cost += (float)there.maxAmount * there.info.unitCost;
                }
                return cost;
            }
        }

        float FuelMass
        {
            get
            {
                float mass = 0;
                foreach (PartResource there in part.Resources) mass += (float)there.amount * there.info.density;
                return mass;
            }
        }
    }
}
