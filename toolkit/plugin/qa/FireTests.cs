// Fires every gun of a craft on the runway for a moment: does it start, and does it use its rounds?
// BDArmory is reached by name, so this builds without it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class FireTests
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        // on and mount as in the mount test
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            AvailablePart root;
            List<Tests.Mount> mounts;
            string file = Path.Combine(report.Folder, "fire.craft");
            ConfigNode craft = MountTests.Craft(node, out root, out mounts);
            // our cockpits bring their own weapon manager
            bool own = root.partPrefab.Modules.Cast<PartModule>().Any(m => m.moduleName == "MissileFire");
            if (!own) Tests.AddWeaponManager(craft, root);
            result.Notes.Add(own ? "weapon manager: the one in " + root.name : "weapon manager: a separate one");
            craft.Save(file);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 1);
            alive();
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != mounts.Count + (own ? 1 : 2)) { result.Fail("only " + vessel.parts.Count + " of the parts are there"); yield break; }
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);
            List<PartModule> guns = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).Where(m => m.moduleName == "ModuleWeapon").ToList();
            if (guns.Count == 0) result.Fail("no guns on the craft");
            foreach (PartModule gun in guns) yield return One(gun, true, null, report, result, alive);
            Tests.LogProblems(report, errors, result);
        }

        // each: done in every frame meanwhile, such as holding the turret in a direction
        public static IEnumerator One(PartModule gun, bool picture, Action each, Report report, Report.Result result, Action alive, float seconds = 2)
        {
            alive();
            string name = gun.part.partInfo.name + ": ";
            Type type = gun.GetType();
            type.GetMethod("EnableWeapon", Any).Invoke(gun, new object[] { false });
            for (float from = Time.time; Time.time - from < 6 && State(gun) != "Enabled";) { if (each != null) each(); yield return null; }
            if (State(gun) != "Enabled") { result.Fail(name + "can't be switched on (" + State(gun) + ")"); yield break; }
            // the turret would follow the mouse, wherever that is; without it the gun fires the way it points
            type.GetField("turret", Any).SetValue(gun, null);
            PartResource rounds = gun.part.Resources[(string)type.GetField("ammoName", Any).GetValue(gun)];
            double before = rounds == null ? 0 : rounds.amount;
            MethodInfo fire = type.GetMethod("AGFireToggle", Any);
            fire.Invoke(gun, new object[] { new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate) });
            for (float from = Time.time; Time.time - from < seconds;) { if (each != null) each(); yield return null; }
            if ((bool)type.GetField("pointingAtSelf", Any).GetValue(gun)) result.Fail(name + "points at its own craft");
            if (picture) yield return FlightTests.Screen(report, result, "fire_" + gun.part.partInfo.name);
            fire.Invoke(gun, new object[] { new KSPActionParam(KSPActionGroup.None, KSPActionType.Deactivate) });
            double used = before - (rounds == null ? 0 : rounds.amount);
            result.Notes.Add(name + string.Format("fired {0:0} of {1:0} rounds", used, before));
            if (rounds == null) result.Fail(name + "carries no rounds");
            else if (used < 1) result.Fail(name + "did not fire");
            type.GetMethod("DisableWeapon", Any).Invoke(gun, null);
            if (picture) yield return new WaitForSeconds(1);
        }

        static string State(PartModule gun)
        {
            FieldInfo field = gun.GetType().GetField("weaponState", Any);
            return (field != null ? field.GetValue(gun) : gun.GetType().GetProperty("weaponState", Any).GetValue(gun, null)).ToString();
        }
    }
}
