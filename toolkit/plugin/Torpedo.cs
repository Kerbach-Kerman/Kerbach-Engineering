// Runs a straight-running torpedo: BDArmory drops it, turns the propellers on under water and explodes it, but has no gyro and no depth keeping
// for a torpedo without a homing head. This module gives BDArmory's MissileLauncher a point to steer for, straight ahead at the running depth,
// and works its throttle to hold the speed. It finds the launcher by name, so the mod still loads without BDArmory.
// Build: see the toolkit README.
using System;
using System.Reflection;
using UnityEngine;

[assembly: AssemblyTitle("KerbachTorpedo")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    public class KerbachTorpedo : PartModule
    {
        [KSPField(isPersistant = true, guiActive = false, guiActiveEditor = true, guiName = "Running depth (m)"),
         UI_FloatRange(minValue = 1f, maxValue = 15f, stepIncrement = 0.5f, scene = UI_Scene.Editor)]
        public float runDepth = 2f;

        [KSPField] public float runSpeed = 17.2f;           // m/s
        [KSPField] public float runRange = 5760f;           // m
        [KSPField] public float armingRun = 183f;           // m through the water before the exploder is armed
        [KSPField] public string propeller1 = "Prop1";      // the two turn opposite ways
        [KSPField] public string propeller2 = "Prop2";
        [KSPField] public float propellerSpeed = 1100f;     // turns per minute

        const float AimAhead = 200f;                        // m; BDArmory only uses the direction
        const float DegreesPerMetre = 2.5f, DegreesPerSink = 4f, TrimRate = 0.6f, MaxTrim = 20f, MaxClimb = 25f;

        PartModule launcher;
        PropertyInfo hasFired, targetPosition, targetAcquired, throttle;
        FieldInfo guidanceActive, armingDelay;
        Transform prop1, prop2;
        Vector3 course;
        float trim, push, lastDepth, run;
        bool dropped, wet, armed, finished;

        public override void OnStart(StartState state)
        {
            prop1 = part.FindModelTransform(propeller1);
            prop2 = part.FindModelTransform(propeller2);
            if (!HighLogic.LoadedSceneIsFlight) return;
            foreach (PartModule m in part.Modules)
                if (m.moduleName == "MissileLauncher") launcher = m;
            if (launcher == null) return;
            const BindingFlags any = BindingFlags.Instance | BindingFlags.Public;
            Type t = launcher.GetType();
            hasFired = t.GetProperty("HasFired", any);
            targetPosition = t.GetProperty("TargetPosition", any);
            targetAcquired = t.GetProperty("TargetAcquired", any);
            throttle = t.GetProperty("Throttle", any);
            guidanceActive = t.GetField("guidanceActive", any);
            armingDelay = t.GetField("fuzeArmingDelay", any);
            if (hasFired == null || targetPosition == null || targetAcquired == null || throttle == null || guidanceActive == null || armingDelay == null)
            {
                Debug.LogWarning("[KerbachTorpedo] this version of BDArmory is not the one the torpedo was made for: it will not keep its depth");
                launcher = null;
            }
        }

        void FixedUpdate()
        {
            if (launcher == null || finished || !HighLogic.LoadedSceneIsFlight || vessel == null || part.rb == null) return;
            if (!(bool)hasFired.GetValue(launcher, null)) return;
            Vector3 here = part.transform.position;
            Vector3 up = (vessel.CoMD - vessel.mainBody.position).normalized;
            if (!dropped)
            {
                dropped = true;
                course = part.transform.forward;            // the gyro remembers where the torpedo pointed when it was let go
                if (Vector3.ProjectOnPlane(course, up).magnitude < 0.2f) course = vessel.GetSrfVelocity();
                guidanceActive.SetValue(launcher, false);   // falls like a dart until it reaches the water
                armingDelay.SetValue(launcher, float.MaxValue);
            }
            course = Vector3.ProjectOnPlane(course, up).normalized;
            float depth = -(float)FlightGlobals.getAltitudeAtPos(here), climb = 0f, dt = Time.fixedDeltaTime;
            if (!wet && depth > 0f)
            {
                wet = true;
                lastDepth = depth;
                guidanceActive.SetValue(launcher, true);
            }
            if (wet)
            {
                float error = depth - runDepth, sink = (depth - lastDepth) / dt, speed = (float)vessel.srfSpeed;
                lastDepth = depth;
                if (Mathf.Abs(error) < 8f) trim = Mathf.Clamp(trim + error * TrimRate * dt, -MaxTrim, MaxTrim);
                climb = Mathf.Clamp(error * DegreesPerMetre + sink * DegreesPerSink + trim, -MaxClimb, MaxClimb);
                float slow = runSpeed - speed;
                push = Mathf.Clamp01(push + slow * 0.05f * dt);
                throttle.SetValue(launcher, Mathf.Clamp(push + slow * 0.15f, 0.02f, 1f), null);
                run += speed * dt;
                if (!armed && run > armingRun)
                {
                    armed = true;
                    armingDelay.SetValue(launcher, 0f);
                }
                if (run > runRange)                         // out of fuel: the real one sank. With no target left, BDArmory clears it away as a miss
                {
                    finished = true;
                    foreach (PartModule m in part.Modules)
                    {
                        FieldInfo live = m.moduleName == "BDExplosivePart" ? m.GetType().GetField("Armed") : null;
                        if (live != null) live.SetValue(m, false);
                    }
                    throttle.SetValue(launcher, 0f, null);
                    targetAcquired.SetValue(launcher, false, null);
                    return;
                }
            }
            targetAcquired.SetValue(launcher, true, null);  // otherwise BDArmory counts it as a miss at once
            float a = climb * Mathf.Deg2Rad;
            targetPosition.SetValue(launcher, here + (course * Mathf.Cos(a) + up * Mathf.Sin(a)) * AimAhead, null);
        }

        void Update()
        {
            if (!wet || finished) return;
            float turn = propellerSpeed * 6f * Time.deltaTime;
            if (prop1 != null) prop1.Rotate(0f, 0f, turn, Space.Self);
            if (prop2 != null) prop2.Rotate(0f, 0f, -turn, Space.Self);
        }
    }
}
