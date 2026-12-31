// An ammo box that fills itself with whatever the guns on the craft fire: each caliber gets rounds for the same time of firing, or the share that the
// player gives it in the window (AmmoWindow.cs; the sums are in AmmoMix.cs).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BDArmory.Weapons;
using KerbachEngineering.Design;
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

        /// <summary>Every kind of ammunition that guns on the craft fire. Turrets count although they hold some rounds of their own: the box is their reserve.</summary>
        public static List<AmmoNeed> Needs(IEnumerable<Part> craft)
        {
            var all = new SortedDictionary<string, AmmoNeed>(System.StringComparer.Ordinal);
            foreach (Part one in craft) foreach (ModuleWeapon weapon in one.FindModulesImplementing<ModuleWeapon>())
            {
                // a designed gun is asked for its design: its weapon module learns ammunition and rate later than the box may ask
                var designed = one.Modules.GetModule<KerbachDesignedGun>();
                GunDesign design = designed != null ? designed.Wanted : null; string name = design != null ? design.Ammo : weapon.ammoName;
                PartResourceDefinition ammo = string.IsNullOrEmpty(name) ? null : PartResourceLibrary.Instance.GetDefinition(name);
                if (weapon.weaponType != "ballistic" || !weapon.externalAmmo || ammo == null || ammo.density <= 0) continue;
                AmmoNeed need; if (!all.TryGetValue(name, out need)) all[name] = need = new AmmoNeed { name = name, title = string.IsNullOrEmpty(ammo.displayName) ? name : ammo.displayName, kg = ammo.density * 1000 };
                float shots = Mathf.Max(1, designed != null ? designed.Rate : weapon.roundsPerMinute) / 60;
                need.all += shots; if (design == null || design.feed != "drum") need.rate += shots;
                PartResource own = one.Resources.Get(name); if (own != null) need.own += own.amount;
                need.guns.Add(design != null ? design.Name : one.partInfo.title);
            }
            return all.Values.ToList();
        }

        /// <summary>Ammunition by name, and how many rounds a second the guns fire that count for the box's usual shares. The QA test asks this too.</summary>
        public static SortedDictionary<string, float> Wanted(IEnumerable<Part> craft)
        {
            var all = new SortedDictionary<string, float>(System.StringComparer.Ordinal);
            foreach (AmmoNeed need in Needs(craft)) if (need.rate > 0) all[need.name] = need.rate;
            return all;
        }
    }

    public class KerbachAmmoBox : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Ammunition", guiUnits = " kg"),
         UI_FloatRange(minValue = Least, maxValue = Most, stepIncrement = Step, scene = UI_Scene.Editor, affectSymCounterparts = UI_Scene.All)]
        public float load = 50;
        [KSPField(isPersistant = true)] public string mix = "";             // the player's own shares, AmmoMix; "" = all guns fire equally long
        [KSPField(isPersistant = true)] public string holds = "";           // what it was filled with: it is filled anew only when that changes, so a box that the player emptied a little stays so
        [KSPField(guiActiveEditor = true, guiName = "Filled for")] public string shown = "no guns yet";
        [KSPField] public float usual = 50;                                 // kg for the model's own size
        public const float Least = 10, Most = 500, Step = 10;

        UndoStep undoStep; bool settling; float settleTime;
        UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Choose ammunition")]
        public void ChooseAmmunition() { AmmoWindow.Open(part); }

        public override void OnStart(StartState state)
        {
            Resize(); Strip();
            if (!HighLogic.LoadedSceneIsEditor) return;
            Fields["load"].uiControlEditor.onFieldChanged = (field, old) => Changed(); Fields["load"].uiControlEditor.onSymmetryFieldChanged = (field, old) => Changed();
            GameEvents.onEditorShipModified.Add(Look); Undo.Remember();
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
        void Changed() { Resize(); if (EditorLogic.fetch != null) Look(EditorLogic.fetch.ship); if (!settling) Undo.Remember(); }

        // KSP gives the model its usual size again (Part.SetMirror) after OnStart whenever the hangar loads, and each time the part is mirrored
        void LateUpdate() { if (HighLogic.LoadedSceneIsEditor) Resize(); }

        void Resize()
        {
            Transform model = part.transform.Find("model"); if (model == null) return;
            float size = Mathf.Pow(load / usual, 1 / 3f); Vector3 now = model.localScale;
            var wanted = new Vector3(now.x < 0 ? -size : size, now.y < 0 ? -size : size, now.z < 0 ? -size : size);         // a mirrored part's model is turned inside out
            if ((now - wanted).sqrMagnitude > 1e-8f) model.localScale = wanted;
        }

        /// <summary>From the window: another size or other shares. Symmetry copies follow; one drag is one step to undo.</summary>
        public void Take(float kilograms, string shares)
        {
            load = kilograms; mix = shares; Undo.Begin();   // keeps the craft as it was, so nothing else may have changed yet
            settleTime = .3f; bool first = !settling; settling = true; Changed();
            foreach (Part twin in part.symmetryCounterparts) { var box = twin.Modules.GetModule<KerbachAmmoBox>(); if (box != null) { box.load = kilograms; box.mix = shares; box.Changed(); } }
            if (first) StartCoroutine(Settle());
        }

        IEnumerator Settle()
        {
            while (settleTime > 0 || Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }
            settling = false; Undo.End(); Undo.Remember();
        }

        void Look(ShipConstruct craft)
        {
            if (craft == null || !craft.parts.Contains(part)) return;
            List<AmmoNeed> needs = AmmoStore.Needs(craft.parts); int[] rounds = AmmoMix.Rounds(needs, mix, load);
            shown = needs.Count == 0 ? "no guns yet" : rounds.All(r => r == 0) ? "none, drums need no box" : string.Join(", ", needs.Where((n, i) => rounds[i] > 0).Select(n => n.title).ToArray());
            var fill = new Dictionary<string, float>();
            if (rounds.All(r => r == 0))                    // no guns: it keeps what it has, but in its new size
            {
                float was; if (holds == "" || part.Resources.Count == 0 || !float.TryParse(holds.Split(' ')[0], out was) || was <= 0 || was == load) return;
                foreach (PartResource r in part.Resources) fill[r.resourceName] = Mathf.Max(1, Mathf.Floor((float)r.maxAmount * load / was));
            }
            else for (int i = 0; i < needs.Count; i++) if (rounds[i] > 0) fill[needs[i].name] = rounds[i];
            string now = load + " " + string.Join(" ", fill.Select(f => f.Key + ":" + f.Value).ToArray());
            if (now == holds && fill.Keys.All(k => part.Resources.Contains(k))) return;
            holds = now; AmmoStore.Fill(part, fill); if (!settling) Undo.Remember();
        }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return (2 + .06f * load) / 1000 - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return 30 + 2 * load - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachAmmoWindowHost : MonoBehaviour
    {
        void Update() { AmmoWindow.Update(); }
        void OnGUI() { AmmoWindow.Draw(); }
        void OnDestroy() { AmmoWindow.Forget(); }
    }
}
