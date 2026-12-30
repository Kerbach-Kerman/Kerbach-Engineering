// Turns a radar's aerial round while it searches and stops it when it locks a target. BDArmory does one or the other: a radar with a turret points
// at the locked target but faces its front while it searches; one with a rotationTransform turns, but jumps to the target in an instant.
// Here the .mu has a sweepTransform above the turret's yawTransform. This module turns the first; BDArmory's ModuleTurret aims the second as before.
// It finds BDArmory's radar by name, so the mod still loads without BDArmory.
using System.Reflection;
using UnityEngine;

[assembly: AssemblyTitle("KerbachRadar")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    public class KerbachRadarSweep : PartModule
    {
        [KSPField] public string sweepTransformName = "sweepTransform";
        [KSPField] public float speed = 24;                 // degrees a second
        [KSPField(isPersistant = true)] public float heading;

        PartModule radar;
        FieldInfo enabledField, angleField;
        PropertyInfo lockedProperty;
        Transform sweep;
        float rate;

        public override void OnStart(StartState state)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            sweep = part.FindModelTransform(sweepTransformName);
            foreach (PartModule m in part.Modules) if (m.moduleName == "ModuleRadar") { radar = m; break; }
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public;
            if (radar != null)
            {
                enabledField = radar.GetType().GetField("radarEnabled", any);
                angleField = radar.GetType().GetField("currentAngle", any);
                lockedProperty = radar.GetType().GetProperty("locked", any);
            }
            if (sweep == null || enabledField == null || angleField == null || lockedProperty == null)
            {
                Debug.LogWarning("[KerbachRadar] " + part.partInfo.title + ": no " + sweepTransformName + " or no radar of the BDArmory version this was made for; the aerial will not turn");
                sweep = null;
                return;
            }
            sweep.localRotation = Quaternion.AngleAxis(heading, Vector3.up);
        }

        void FixedUpdate()
        {
            if (sweep == null || radar == null || vessel == null || vessel.packed || !HighLogic.LoadedSceneIsFlight) return;
            bool searching = (bool)enabledField.GetValue(radar) && !(bool)lockedProperty.GetValue(radar, null);
            if (!searching && rate == 0) return;
            // currentAngle = bearing of the line on the radar's screen, clockwise from north
            Vector3 up = vessel.upAxis, north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up);
            Vector3 line = sweep.parent.InverseTransformDirection(Quaternion.AngleAxis((float)angleField.GetValue(radar), up) * north);
            float at = Mathf.Atan2(line.x, line.z) * Mathf.Rad2Deg;
            rate = Sweep.Next(rate, searching, speed, Sweep.Between(heading, at), Time.fixedDeltaTime);
            heading = Mathf.Repeat(heading + rate * Time.fixedDeltaTime, 360);
            sweep.localRotation = Quaternion.AngleAxis(heading, Vector3.up);
        }
    }
}
