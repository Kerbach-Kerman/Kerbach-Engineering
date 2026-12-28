// Exchanges the gun on a mount: every gun is a part of its own, and this turns one part of a saved craft into another in the same place.
// Works on the craft's ConfigNode alone, so tests/SwapTests.cs can run it without the game.
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace KerbachEngineering
{
    public static class GunSwap
    {
        // What the player set on the old gun that the new one understands as well: shield or bare, paint, size.
        static readonly HashSet<string> Kept = new HashSet<string> { "ModulePartVariants", "KSPTextureSwitch", "TweakScale" };

        /// <summary>Turns the parts at these places in the craft into another part. partConfig is the new part's own .cfg, for what it is loaded with.</summary>
        public static void Exchange(ConfigNode craft, ICollection<int> places, string newName, ConfigNode partConfig)
        {
            ConfigNode[] parts = craft.GetNodes("PART");
            var names = new Dictionary<string, string>();                               // "old name_id" to "new name_id"
            foreach (int place in places)
            {
                string old = parts[place].GetValue("part"), id = old.Substring(old.LastIndexOf('_') + 1);
                names[old] = newName + "_" + id;
                Refit(parts[place], names[old], partConfig);
            }
            // the rest of the craft names its neighbors with these words too
            foreach (ConfigNode part in parts)
                foreach (ConfigNode.Value value in part.values)
                    if (value.name == "link" || value.name == "sym" || value.name == "srfN" || value.name == "attN")
                        foreach (var name in names)
                            value.value = Regex.Replace(value.value, "(?<=^|,)" + Regex.Escape(name.Key) + "(?=$|,|_)", name.Value.Replace("$", "$$"));
        }

        static void Refit(ConfigNode part, string name, ConfigNode partConfig)
        {
            part.SetValue("part", name);
            foreach (string old in new[] { "modCost", "modMass", "modSize" }) part.RemoveValues(old);       // the game works them out again
            var modules = new List<ConfigNode>();
            foreach (ConfigNode module in part.GetNodes("MODULE"))
            {
                string kind = module.GetValue("name");
                if (Kept.Contains(kind)) { modules.Add(module); continue; }
                // of the weapon and its turret only the action groups: everything else is the old gun's
                if ((kind != "ModuleWeapon" && kind != "ModuleTurret") || !module.HasNode("ACTIONS")) continue;
                var groups = new ConfigNode("MODULE");
                groups.AddValue("name", kind);
                groups.AddNode(module.GetNode("ACTIONS"));
                modules.Add(groups);
            }
            part.RemoveNodes("MODULE");
            part.RemoveNodes("RESOURCE");
            foreach (ConfigNode module in modules) part.AddNode(module);
            foreach (ConfigNode resource in partConfig.GetNodes("RESOURCE")) part.AddNode(resource.CreateCopy());
        }
    }
}
