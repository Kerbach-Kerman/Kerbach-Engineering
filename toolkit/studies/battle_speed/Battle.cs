// Faster big battles. In a fight BDArmory lets every craft look for every other one, and every gun look for friends and for its own craft in the way,
// in each physics step, 50 times a second. With 30 craft these three checks took 14 of 37 ms a step. Here they are made 10 times a second, each craft and
// gun in another step, and BDArmory gets the last answer in between.
// Always at full rate: the craft the player flies, a craft that a missile is coming for, a turning turret's look at its own craft, and time warp.
// To switch it off: KSP's settings of the running game, "Difficulty Options", tab "Kerbach".
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Control;
using BDArmory.Radar;
using BDArmory.Weapons;
using UnityEngine;

[assembly: AssemblyTitle("KerbachBattle")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]     // without BDArmory KSP leaves this plugin out

namespace KerbachEngineering
{
    public class BattleSettings : GameParameters.CustomParameterNode
    {
        [GameParameters.CustomParameterUI("Faster big battles", toolTip = "BDArmory's craft look for enemies, and its guns for friends in the way, less often. More speed with many craft; the AI reacts up to 0.1 seconds later.")]
        public bool fasterBattles = true;

        [GameParameters.CustomIntParameterUI("Look every ... physics steps", minValue = 2, maxValue = 10, toolTip = "5 = ten times a second. BDArmory alone looks in every step, 50 times a second.")]
        public int every = 5;

        public override string Title { get { return "Battles"; } }
        public override string Section { get { return "Kerbach"; } }
        public override string DisplaySection { get { return "Kerbach"; } }
        public override int SectionOrder { get { return 1; } }
        public override GameParameters.GameMode GameMode { get { return GameParameters.GameMode.ANY; } }
        public override bool HasPresets { get { return false; } }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class Battle : MonoBehaviour
    {
        struct Seen { public ViewScanResults Results; public Vector3 Beside; }        // Beside = from the attacker to the gun that fires
        struct Clear { public Vector3 Barrel; }

        public static int Force = -1;       // for tests: 0 = off, 1 = on, whatever the settings say

        static readonly Answers<MissileFire, Seen> looks = new Answers<MissileFire, Seen>();
        static readonly Answers<ModuleWeapon, bool> friends = new Answers<ModuleWeapon, bool>();
        static readonly Answers<ModuleWeapon, Clear> own = new Answers<ModuleWeapon, Clear>();
        static bool patched, failed;
        static int every = 1;
        static long step, idle;

        public static string Told()
        {
            return string.Format("patched {0}, every {1} steps; asked again / answered from before: looking {2} / {3}, friends {4} / {5} and not asked {8} (gun not on target), own craft {6} / {7}",
                patched, every, looks.Anew, looks.Again, friends.Anew, friends.Again, own.Anew, own.Again, idle);
        }

        void Start()
        {
            Forget();
            if (!patched && !failed) Patch();
            GameEvents.OnGameSettingsApplied.Add(Applied);
        }

        void OnDestroy()
        {
            GameEvents.OnGameSettingsApplied.Remove(Applied);
            Forget();
        }

        // not static: KSP's events fail with a method that belongs to no object
        void Applied() { Forget(); }

        static void Forget()
        {
            looks.Clear(); friends.Clear(); own.Clear(); idle = 0;
            every = Wanted();
        }

        static int Wanted()
        {
            BattleSettings set = HighLogic.CurrentGame == null ? null : HighLogic.CurrentGame.Parameters.CustomParams<BattleSettings>();
            bool on = Force >= 0 ? Force == 1 : set != null && set.fasterBattles;
            return !on ? 1 : set == null ? 5 : Mathf.Clamp(set.every, 2, 10);
        }

        void FixedUpdate()
        {
            step++;
            // physical time warp makes the steps longer
            every = Time.fixedDeltaTime > .03f ? 1 : Wanted();
        }

        // Harmony comes with KSP's mods (BDArmory's users nearly all have it) and is found by name, so that this plugin loads without it and does nothing.
        static void Patch()
        {
            try
            {
                Assembly harmony = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "0Harmony");
                if (harmony == null) throw new Exception("Harmony is not installed");
                Type of = harmony.GetType("HarmonyLib.Harmony"), method = harmony.GetType("HarmonyLib.HarmonyMethod");
                object ours = Activator.CreateInstance(of, "KerbachEngineering.Battle");
                MethodInfo patch = of.GetMethods().First(m => m.Name == "Patch" && m.GetParameters().Any(p => p.Name == "finalizer"));
                // all three must be there before the first is changed
                MethodInfo look = Find(typeof(RadarUtils), "GuardScanInDirection"), friend = Find(typeof(ModuleWeapon), "CheckForFriendlies"), self = Find(typeof(ModuleWeapon), "CheckWeaponSafety");
                if (look.ReturnType != typeof(ViewScanResults) || look.GetParameters()[0].ParameterType != typeof(MissileFire) || friend.ReturnType != typeof(bool)) throw new Exception("BDArmory's checks have changed");
                Put(patch, ours, method, look, "BeforeLook", "AfterLook");
                Put(patch, ours, method, friend, "BeforeFriends", "AfterFriends");
                Put(patch, ours, method, self, "BeforeOwn", "AfterOwn");
                patched = true;
                Debug.Log("[KerbachBattle] BDArmory's checks in big battles are spread over several steps");
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogWarning("[KerbachBattle] battles stay as BDArmory makes them: " + (e.InnerException ?? e).Message);
            }
        }

        static MethodInfo Find(Type type, string name)
        {
            MethodInfo found = type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            if (found == null) throw new Exception("this BDArmory has no " + type.Name + "." + name);
            return found;
        }

        static void Put(MethodInfo patch, object harmony, Type method, MethodInfo original, string before, string after)
        {
            const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Static;
            object first = Activator.CreateInstance(method, typeof(Battle).GetMethod(before, any)), last = Activator.CreateInstance(method, typeof(Battle).GetMethod(after, any));
            patch.Invoke(harmony, patch.GetParameters().Select(p => p.Name == "original" ? original : p.Name == "prefix" ? first : p.Name == "postfix" ? last : null).ToArray());
        }

        static bool Flown(PartModule module) { return module.vessel == null || module.vessel == FlightGlobals.ActiveVessel; }

        // "Before" returns false to skip BDArmory's own check; __state says whether it ran.

        static bool BeforeLook(MissileFire __0, ref ViewScanResults __result, out bool __state)
        {
            __state = true;
            Seen seen;
            if (every <= 1 || !looks.Find(__0, step, every, out seen)) return true;
            ViewScanResults last = seen.Results;
            // the attacker is gone, or the player has taken over this craft
            if (Flown(__0) || last.firingAtMe && (last.threatVessel == null || last.threatWeaponManager == null)) return true;
            if (last.firingAtMe) last.threatPosition = (Vector3)last.threatVessel.CoM + seen.Beside;
            __result = last;
            __state = false;
            looks.Again++;
            return false;
        }

        static void AfterLook(MissileFire __0, ref ViewScanResults __result, bool __state)
        {
            if (!__state || every <= 1) return;
            looks.Anew++;
            // a missile must be watched in every step
            if (__result.foundMissile || __result.incomingMissiles != null && __result.incomingMissiles.Count > 0) { looks.Drop(__0); return; }
            var seen = new Seen { Results = __result };
            if (__result.firingAtMe && __result.threatVessel != null) seen.Beside = __result.threatPosition - (Vector3)__result.threatVessel.CoM;
            looks.Keep(__0, step, every, seen);
        }

        static bool BeforeFriends(ModuleWeapon __instance, ref bool __result, out bool __state)
        {
            __state = true;
            bool last;
            // BDArmory asks for friends first and for the aim afterwards. A gun that isn't on its target won't fire, whoever is in the way.
            if (every > 1 && __instance.targetCosAngle < __instance.targetAdjustedMaxCosAngle) { __result = true; __state = false; idle++; return false; }
            if (every <= 1 || !friends.Find(__instance, step, every, out last) || Flown(__instance)) return true;
            __result = last;
            __state = false;
            friends.Again++;
            return false;
        }

        static void AfterFriends(ModuleWeapon __instance, bool __result, bool __state)
        {
            if (!__state || every <= 1) return;
            friends.Anew++;
            friends.Keep(__instance, step, every, __result);
        }

        // BDArmory keeps this answer in the gun itself, so skipping is enough. A barrel that has turned by a degree against its craft is checked anew.
        static bool BeforeOwn(ModuleWeapon __instance, out bool __state)
        {
            __state = true;
            Clear last;
            if (every <= 1 || !own.Find(__instance, step, every, out last) || Flown(__instance)) return true;
            if (Vector3.Dot(last.Barrel, Barrel(__instance)) < .99985f) return true;
            __state = false;
            own.Again++;
            return false;
        }

        static void AfterOwn(ModuleWeapon __instance, bool __state)
        {
            if (!__state || every <= 1) return;
            own.Anew++;
            own.Keep(__instance, step, every, new Clear { Barrel = Barrel(__instance) });
        }

        static Vector3 Barrel(ModuleWeapon gun)
        {
            Transform[] barrels = gun.fireTransforms;
            return barrels == null || barrels.Length == 0 || gun.vessel == null ? Vector3.zero : gun.vessel.transform.InverseTransformDirection(barrels[0].forward);
        }
    }
}
