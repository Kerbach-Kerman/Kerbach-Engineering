// A TRIAL for the gun designer, not part of the mod: one part with several guns whose caliber is chosen in the hangar.
// BDArmory fires one ModuleWeapon from every fireTransform of the part, so three gun models in one part are three guns.
// This module stands BEFORE ModuleWeapon in the .cfg and hands it the chosen gun's figures; see README.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Weapons;
using UnityEngine;

namespace KerbachGunTest
{
    public class KerbachGunArrayTest : PartModule
    {
        // saved with the craft: the name of one GUN node of this module's .cfg
        [KSPField(isPersistant = true, guiActiveEditor = true, guiActive = true, guiName = "Caliber (test)"),
         UI_ChooseOption(scene = UI_Scene.Editor, affectSymCounterparts = UI_Scene.All)]
        public string caliber = "";

        // meshes of the gun model that this part doesn't show
        [KSPField] public string hide = "";

        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

        ConfigNode[] guns;

        // The prefab too, so that its icon and its drag are those of the bare guns.
        public override void OnLoad(ConfigNode node) { HideMeshes(); }

        // KSP starts the modules in the order of the .cfg, so this runs before ModuleWeapon reads its fields.
        public override void OnStart(StartState state)
        {
            HideMeshes();
            // a saved craft gives a module only its saved fields; the GUN nodes are in the part's .cfg
            guns = part.partInfo.partConfig.GetNodes("MODULE").First(m => m.GetValue("name") == moduleName).GetNodes("GUN");
            string[] names = guns.Select(g => g.GetValue("name")).ToArray();
            if (!names.Contains(caliber)) caliber = names[0];
            var choice = (UI_ChooseOption)Fields["caliber"].uiControlEditor;
            choice.options = choice.display = names;
            choice.onFieldChanged = Changed;
            Before(Weapon);
        }

        // ModuleWeapon takes its rate of fire from the .cfg in its own OnStart, so ours has to come after it.
        public override void OnStartFinished(StartState state) { After(Weapon); }

        ModuleWeapon Weapon { get { return part.FindModuleImplementing<ModuleWeapon>(); } }
        ConfigNode Gun { get { return guns.First(g => g.GetValue("name") == caliber); } }
        int Barrels { get { return Mathf.Max(1, part.FindModelTransforms(Weapon.fireTransformName).Length); } }

        void Before(ModuleWeapon weapon)
        {
            ConfigNode gun = Gun;
            weapon.bulletType = gun.GetValue("bulletType");
            weapon.ammoName = gun.GetValue("ammoName");
            weapon.fireSoundPath = gun.GetValue("fireSoundPath");
            weapon.overheatSoundPath = gun.GetValue("overheatSoundPath");
            weapon.maxDeviation = Number(gun, "maxDeviation");
            weapon.shellScale = Number(gun, "shellScale");
            // each barrel's shot adds this much, so several barrels would overheat that much sooner
            weapon.heatPerShot = Number(gun, "heatPerShot") / Barrels;
            // the group's name follows the gun, unless the player gave it a name of their own
            if (string.IsNullOrEmpty(weapon.shortName) || weapon.shortName == part.partInfo.title || guns.Any(g => g.GetValue("shortName") == weapon.shortName))
                weapon.shortName = gun.GetValue("shortName");
        }

        void After(ModuleWeapon weapon)
        {
            // BDArmory divides the rate among the barrels, so it is the sum of all
            weapon.baseRPM = weapon.roundsPerMinute = Number(Gun, "roundsPerMinute") * Barrels;
            // below 1500 a minute BDArmory would leave "barrage" on, and then only the first barrel of a part without fire animations shoots
            weapon.useRippleFire = weapon.canRippleFire = false;
            weapon.Fields["useRippleFire"].guiActive = weapon.Fields["useRippleFire"].guiActiveEditor = false;
            weapon.Events["ToggleRipple"].guiActive = weapon.Events["ToggleRipple"].guiActiveEditor = false;
        }

        // In the hangar ModuleWeapon has already started with the old gun, so what it worked out then is replaced.
        void Changed(BaseField field, object old)
        {
            ModuleWeapon weapon = Weapon;
            Before(weapon);
            After(weapon);
            weapon.baseDeviation = weapon.maxDeviation;
            weapon.WeaponDisplayName = weapon.shortName;
            weapon.useCustomBelt = false;       // the old caliber's belt
            weapon.ammoBelt = "def";
            weapon.AmmoTypeNum = 1;
            List<string> types = weapon.bulletType.Split(';').Select(t => t.Trim()).ToList();
            FieldInfo list = typeof(ModuleWeapon).GetField("bulletInfoList", Hidden);
            list.SetValue(weapon, types.Select(t => BulletInfo.bullets[t]).ToArray());
            ((UI_FloatRange)weapon.Fields["AmmoTypeNum"].uiControlEditor).maxValue = types.Count;
            weapon.SetupAmmo(null, null, false);
            MonoUtilities.RefreshPartContextWindow(part);
        }

        void HideMeshes()
        {
            foreach (string name in hide.Split(',').Select(n => n.Trim()).Where(n => n != ""))
                foreach (Transform t in part.FindModelTransforms(name)) t.gameObject.SetActive(false);
        }

        static float Number(ConfigNode node, string name)
        {
            return float.Parse(node.GetValue(name), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
