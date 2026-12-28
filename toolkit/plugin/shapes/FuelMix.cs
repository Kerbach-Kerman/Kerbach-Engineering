// What the tanks of the procedural fuselage and wing have in common: the fuels, the shares they get of a tank, and the part's resources. A tank holds
// KSP's own resources, at the weight the real fuel has per litre: KSP counts 5 litres to a unit, which would make petrol as heavy as water.
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>A fuel a tank can hold: KSP's name for it, the name in the window, and the real one's weight in kg per litre.</summary>
    public class Fuel
    {
        public string name, title, hint; public float weight;
        public PartResourceDefinition Definition { get { return PartResourceLibrary.Instance == null ? null : PartResourceLibrary.Instance.GetDefinition(name); } }

        public static readonly Fuel[] All =
        {
            new Fuel { name = "LiquidFuel", title = "Gasoline", weight = .72f, hint = "KSP's Liquid Fuel, for piston engines and jets. Weighs 0.72 kg per litre, as gasoline does" },
            new Fuel { name = "Oxidizer", title = "Oxidizer", weight = 1.36f, hint = "KSP's Oxidizer, for rocket engines. Weighs 1.36 kg per litre, as the Me 163's T-Stoff did" },
            new Fuel { name = "MonoPropellant", title = "Monoprop", weight = 1.01f, hint = "KSP's Monopropellant, for thrusters. Weighs 1.01 kg per litre, as hydrazine does" },
        };
    }

    /// <summary>The shares that fuels get of a tank, as a part saves them: "LiquidFuel:0.4,Oxidizer:0.6".</summary>
    public static class FuelMix
    {
        public static float Share(string mix, string fuel)
        {
            foreach (string part in mix.Split(','))
            {
                string[] f = part.Split(':');
                float share;
                if (f.Length == 2 && f[0] == fuel && float.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out share) && share >= 0) return Mathf.Clamp01(share);
            }
            return 0;
        }

        /// <summary>The mix with another share for one fuel, as far as the others leave room.</summary>
        public static string With(string mix, string fuel, float share)
        {
            float room = 1;
            foreach (Fuel other in Fuel.All) if (other.name != fuel) room -= Share(mix, other.name);
            var shares = new Dictionary<string, float>();
            foreach (Fuel each in Fuel.All) shares[each.name] = each.name == fuel ? Mathf.Clamp(share, 0, Mathf.Max(0, room)) : Share(mix, each.name);
            return Text(shares);
        }

        static string Text(Dictionary<string, float> shares)
        {
            var text = new List<string>();
            foreach (KeyValuePair<string, float> each in shares) if (each.Value > .0005f) text.Add(each.Key + ":" + each.Value.ToString("0.####", CultureInfo.InvariantCulture));
            return string.Join(",", text.ToArray());
        }

        /// <summary>What the craft's engines burn, in the proportion in which they burn it; turn: which kind of engine, counted up at every call.
        /// Returns what to tell the player.</summary>
        public static string ForEngines(ref string mix, ref int turn)
        {
            var mixes = new List<Dictionary<string, float>>(); var seen = new List<string>(); var names = new List<string>();
            foreach (Part p in EditorLogic.fetch.ship.parts)
                foreach (ModuleEngines engine in p.Modules.GetModules<ModuleEngines>())
                {
                    var burns = new Dictionary<string, float>(); float all = 0;
                    foreach (Propellant burnt in engine.propellants)
                    {
                        Fuel fuel = System.Array.Find(Fuel.All, f => f.name == burnt.name);
                        if (fuel == null || fuel.Definition == null) continue;
                        float litres = burnt.ratio * fuel.Definition.density / fuel.weight;            // in proportion: the ratio counts units
                        burns[fuel.name] = litres; all += litres;
                    }
                    if (all <= 0) continue;
                    var key = new List<string>();
                    foreach (Fuel fuel in Fuel.All) if (burns.ContainsKey(fuel.name)) { burns[fuel.name] /= all; key.Add(fuel.name + burns[fuel.name].ToString("0.000")); }
                    string text = string.Join(",", key.ToArray());
                    if (seen.Contains(text)) continue;
                    seen.Add(text); mixes.Add(burns); names.Add(p.partInfo.title);
                }
            if (mixes.Count == 0) return "There is no engine on the craft that burns any of these.";
            int which = turn++ % mixes.Count;
            mix = Text(mixes[which]);
            return "Filled for " + names[which] + "." + (mixes.Count > 1 ? " Press again for the next engine." : "");
        }

        /// <summary>The part's resources as its tank wants them: a new one full, one that was there as full as before. volume: m3, 0 for no tank. Only in the
        /// editor; a flight has its own amounts.</summary>
        public static void Fill(Part part, float volume, string mix)
        {
            if (!HighLogic.LoadedSceneIsEditor || PartResourceLibrary.Instance == null) return;
            bool other = false;
            foreach (Fuel fuel in Fuel.All)
            {
                PartResourceDefinition definition = fuel.Definition;
                if (definition == null || definition.density <= 0) continue;
                double most = volume * Share(mix, fuel.name) * fuel.weight / definition.density;          // m3 * t per m3 / t per unit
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

        /// <summary>The price of a full tank. KSP takes it out of a part's price to show the fuel apart, so it has to be in there.</summary>
        public static float Cost(Part part)
        {
            float cost = 0;
            foreach (Fuel fuel in Fuel.All)
            {
                PartResource there = part.Resources.Get(fuel.name);
                if (there != null) cost += (float)there.maxAmount * there.info.unitCost;
            }
            return cost;
        }

        /// <summary>The weight of what is in the part's tank now, in t.</summary>
        public static float Mass(Part part)
        {
            float mass = 0;
            foreach (PartResource there in part.Resources) mass += (float)there.amount * there.info.density;
            return mass;
        }
    }
}
