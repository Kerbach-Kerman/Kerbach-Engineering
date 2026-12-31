// An ammo box that fills itself with whatever the guns on the craft fire: each caliber gets rounds for the same time of firing.
using System.Collections.Generic;
using System.Linq;
using BDArmory.Weapons;
using UnityEngine;

namespace KerbachEngineering
{
    public static class AmmoStore
    {
        /// <summary>Takes out what is in the part and puts in so many rounds of each kind.</summary>
        public static void Fill(Part part, Dictionary<string, float> rounds)
        {
            part.Resources.dict.Clear(); if (part.SimulationResources != null) part.SimulationResources.dict.Clear();
            foreach (var kind in rounds)
            {
                if (PartResourceLibrary.Instance.GetDefinition(kind.Key) == null) { Debug.LogError("[KerbachGunDesigner] no ammunition called " + kind.Key); continue; }
                var node = new ConfigNode("RESOURCE"); node.AddValue("name", kind.Key); node.AddValue("amount", kind.Value); node.AddValue("maxAmount", kind.Value); part.AddResource(node);
            }
            GameEvents.onPartResourceListChange.Fire(part);
            MonoUtilities.RefreshPartContextWindow(part);
        }

        /// <summary>Ammunition by name, and how many rounds a second the guns on the craft fire of it. Guns that hold their own rounds don't count.</summary>
        public static SortedDictionary<string, float> Wanted(IEnumerable<Part> craft)
        {
            var all = new SortedDictionary<string, float>(System.StringComparer.Ordinal);
            foreach (Part one in craft) foreach (ModuleWeapon weapon in one.FindModulesImplementing<ModuleWeapon>())
            {
                var designed = one.Modules.GetModule<KerbachDesignedGun>();       // its weapon module learns the rate later than the box may ask
                float shots = designed != null ? designed.Rate : weapon.roundsPerMinute;
                PartResourceDefinition ammo = string.IsNullOrEmpty(weapon.ammoName) ? null : PartResourceLibrary.Instance.GetDefinition(weapon.ammoName);
                if (weapon.weaponType != "ballistic" || ammo == null || ammo.density <= 0 || one.Resources.Contains(weapon.ammoName)) continue;
                float rate; all.TryGetValue(weapon.ammoName, out rate); all[weapon.ammoName] = rate + Mathf.Max(1, shots) / 60;
            }
            return all;
        }
    }

    public class KerbachAmmoBox : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Ammunition", guiUnits = " kg"),
         UI_FloatRange(minValue = 10, maxValue = 500, stepIncrement = 10, scene = UI_Scene.Editor, affectSymCounterparts = UI_Scene.All)]
        public float load = 50;
        [KSPField(isPersistant = true)] public string holds = "";           // what it was filled for: it is filled anew only when that changes, so a box that the player emptied a little stays so
        [KSPField(guiActiveEditor = true, guiName = "Filled for")] public string shown = "no guns yet";
        [KSPField] public float usual = 50;                                 // kg for the model's own size

        public override void OnStart(StartState state)
        {
            Resize(); Strip();
            if (!HighLogic.LoadedSceneIsEditor) return;
            Fields["load"].uiControlEditor.onFieldChanged = (field, old) => Changed(); Fields["load"].uiControlEditor.onSymmetryFieldChanged = (field, old) => Changed();
            GameEvents.onEditorShipModified.Add(Look);
        }

        /// <summary>KSP adds what a craft file holds to what the .cfg gave the part, so a box saved while its .cfg still had rounds of its own comes back with those too. Out goes all it wasn't filled for.</summary>
        void Strip()
        {
            if (holds == "") return;
            var kinds = new HashSet<string>(holds.Split(' ').Skip(1).Select(k => k.Split(':')[0]));
            List<string> extra = part.Resources.Select(r => r.resourceName).Where(r => !kinds.Contains(r)).ToList();
            foreach (string one in extra) part.RemoveResource(one);
            if (extra.Count > 0) GameEvents.onPartResourceListChange.Fire(part);
        }

        void OnDestroy() { GameEvents.onEditorShipModified.Remove(Look); }
        void Changed() { Resize(); if (EditorLogic.fetch != null) Look(EditorLogic.fetch.ship); }

        void Resize() { Transform model = part.transform.Find("model"); if (model != null) model.localScale = Vector3.one * Mathf.Pow(load / usual, 1 / 3f); }

        void Look(ShipConstruct craft)
        {
            if (craft == null || !craft.parts.Contains(part)) return;
            SortedDictionary<string, float> guns = AmmoStore.Wanted(craft.parts);
            if (guns.Count == 0) return;                    // keeps what it has
            string now = load + " " + string.Join(" ", guns.Select(g => g.Key + ":" + Mathf.RoundToInt(g.Value * 60)).ToArray());
            shown = string.Join(", ", guns.Keys.Select(Title).ToArray());
            if (now == holds && guns.Keys.All(k => part.Resources.Contains(k))) return;
            holds = now;
            float each = guns.Sum(g => g.Value * PartResourceLibrary.Instance.GetDefinition(g.Key).density * 1000);        // kg that all guns fire in a second
            AmmoStore.Fill(part, guns.ToDictionary(g => g.Key, g => Mathf.Max(1, Mathf.Floor(load / each * g.Value))));
        }

        static string Title(string ammo) { string title = PartResourceLibrary.Instance.GetDefinition(ammo).displayName; return string.IsNullOrEmpty(title) ? ammo : title; }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return (2 + .06f * load) / 1000 - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return 30 + 2 * load - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
