// A bomb fuze that arms a set time after release. BDArmory itself arms a bomb only once it is 1.25 blast radii away from the aircraft that dropped
// it (96 m for the AN-M64), so a low drop just breaks up on the ground. This module decides instead: safe until the delay is over, live after it.
// It finds BDArmory's modules by name, so the mod still loads without BDArmory.
// Build: see the toolkit README.
using System.Reflection;
using UnityEngine;

[assembly: AssemblyTitle("KerbachFuze")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    public class KerbachFuze : PartModule
    {
        [KSPField(isPersistant = true, guiActive = true, guiActiveEditor = true, guiName = "Fuze arms after (s)"),
         UI_FloatRange(minValue = 0.5f, maxValue = 15f, stepIncrement = 0.5f, scene = UI_Scene.All)]
        public float armDelay = 1f;

        PartModule launcher, warhead;
        PropertyInfo hasFired;
        FieldInfo armed;
        float fallTime;

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            foreach (PartModule m in part.Modules)
            {
                if (m.moduleName == "MissileLauncher") launcher = m;
                if (m.moduleName == "BDExplosivePart") warhead = m;
            }
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public;
            if (launcher != null) hasFired = launcher.GetType().GetProperty("HasFired", any);
            if (warhead != null) armed = warhead.GetType().GetField("Armed", any);
            if (hasFired == null || armed == null)
                Debug.LogWarning("[KerbachFuze] this version of BDArmory is not the one the fuze was made for: BDArmory's own safety distance applies");
        }

        void FixedUpdate()
        {
            if (hasFired == null || armed == null || launcher == null || warhead == null || !HighLogic.LoadedSceneIsFlight) return;
            if (!(bool)hasFired.GetValue(launcher, null)) return;
            bool wasLive = fallTime >= armDelay;
            fallTime += Time.fixedDeltaTime;
            bool live = fallTime >= armDelay;
            armed.SetValue(warhead, live);                  // every step, because BDArmory arms the warhead itself at its own distance
            if (live && !wasLive) Debug.Log("[KerbachFuze] " + part.partInfo.title + " armed after " + armDelay + " s");
        }
    }
}
