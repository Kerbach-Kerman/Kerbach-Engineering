// Water in the game for any hull of ours: takes the hull's shape from whichever module of the part has one (IWaterHull), asks WaterHull.cs every physics
// step what the water does to it, and puts that force on the part. Floats use it; boats, submarines and swimming tanks only need to be an IWaterHull.
// KSP's own water (PartBuoyancy) stays on, because it tells the vessel that it is splashed, makes the splash and breaks what hits too hard. But its lift is
// set to nothing (buoyancy = 0), and its drag and what KSP's aerodynamics make of a part under water are taken back each step, before they are used.
using KerbachEngineering.Water;
using System.Reflection;
using UnityEngine;

[assembly: AssemblyTitle("KerbachWater")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssembly("KerbachWater", 1, 0)]                // a plugin of its own: what uses it names it in a KSPAssemblyDependency, so that KSP loads it first

namespace KerbachEngineering
{
    public interface IWaterHull
    {
        /// <summary>The hull: y forward. Null = none yet.</summary>
        WaterHull Hull { get; }
        /// <summary>What the hull's axes hang on, scale 1: the part itself, or a piece of it that moves.</summary>
        Transform HullFrame { get; }
        /// <summary>A rudder in the water: its middle, and m2. 0 = none.</summary>
        Vector3 RudderAt { get; }
        float RudderArea { get; }
        /// <summary>Degrees it is turned now, plus = trailing edge to +x.</summary>
        float RudderAngle { get; }
    }

    public class KerbachWater : PartModule
    {
        [KSPField(guiActive = false, guiName = "Water carries")] public string carriesText = "";
        [KSPField(guiActive = false, guiName = "Water drag")] public string dragText = "";

        IWaterHull source;
        readonly WaterForce push = new WaterForce();
        bool listening; float shown;

        public WaterForce Push { get { return push; } }

        public override void OnStart(StartState state)
        {
            foreach (PartModule module in part.Modules) if (module is IWaterHull) source = (IWaterHull)module;
            part.buoyancy = 0;
            if (source == null) { Debug.LogError("[KerbachWater] " + part.name + " has water physics but no hull"); return; }
            if (!HighLogic.LoadedSceneIsFlight) return;
            // before KSP's FlightIntegrator, which uses what is set here
            TimingManager.FixedUpdateAdd(TimingManager.TimingStage.FashionablyLate, Swim);
            listening = true;
        }

        void OnDestroy() { if (listening) TimingManager.FixedUpdateRemove(TimingManager.TimingStage.FashionablyLate, Swim); }

        void Swim()
        {
            push.Clear();
            if (part == null || part.rb == null || vessel == null || vessel.packed || !vessel.loaded || source.Hull == null) return;
            CelestialBody body = vessel.mainBody;
            if (body == null || !body.ocean) return;
            Transform t = source.HullFrame;
            float height = (float)(FlightGlobals.getAltitudeAtPos((Vector3d)t.position, body) - vessel.waterOffset);
            if (height > source.Hull.length + 5) return;

            // what KSP's own water did to it
            part.buoyancy = 0;
            part.rb.drag = 0; part.rb.angularDrag = 0; part.angularDragByFI = true;
            part.submergedPortion = 0;
            if (part.ShieldedFromAirstream) return;            // stowed away in a bay

            Vector3 up = FlightGlobals.getUpAxis(body, t.position);
            // rb.velocity is that of the centre of mass
            Vector3 speed = part.rb.GetPointVelocity(t.position) + Krakensbane.GetFrameVelocityV3f();
            source.Hull.Push(new WaterState
            {
                up = t.InverseTransformDirection(up), height = height, velocity = t.InverseTransformDirection(speed), spin = t.InverseTransformDirection(part.rb.angularVelocity),
                gravity = Gravity(t.position, body), density = (float)body.oceanDensity, step = TimeWarp.fixedDeltaTime, mass = vessel.GetTotalMass(),
            }, push);
            if (push.depth <= 0) return;
            Rudder(t, body);
            if (float.IsNaN(push.force.sqrMagnitude + push.torque.sqrMagnitude) || float.IsInfinity(push.force.sqrMagnitude + push.torque.sqrMagnitude)) { push.Clear(); return; }
            part.AddForceAtPosition(t.TransformDirection(push.force), t.position);
            part.AddTorque(t.TransformDirection(push.torque));
        }

        /// <summary>What a tonne weighs here, in kN. KSP takes the planet's turning off every craft's weight, .051 of 9.81 at Kerbin's equator, and getGeeForceAtPosition leaves that out: with it alone the water lifts half a percent too much, which a submarine feels.</summary>
        public static float Gravity(Vector3d at, CelestialBody body) { return (float)(FlightGlobals.getGeeForceAtPosition(at) + FlightGlobals.getCentrifugalAcc(at, body)).magnitude; }

        void Rudder(Transform t, CelestialBody body)
        {
            if (source.RudderArea <= 0) return;
            Vector3 at = source.RudderAt;
            if (FlightGlobals.getAltitudeAtPos((Vector3d)t.TransformPoint(at), body) > vessel.waterOffset) return;
            Vector3 flow = t.InverseTransformDirection(part.rb.GetPointVelocity(t.TransformPoint(at)) + Krakensbane.GetFrameVelocityV3f());
            if (source.Hull.ship) flow.x *= (float)ShipFigures.Straight;
            push.Add(WaterFigures.Rudder(flow, source.RudderAngle, source.RudderArea, (float)body.oceanDensity, source.Hull.ship ? (float)ShipFigures.RudderMost : 0), at);
        }

        void Update()
        {
            if (!listening || Time.unscaledTime - shown < .25f && Time.unscaledTime >= shown) return;
            shown = Time.unscaledTime;
            bool wet = push.depth > 0;
            Fields["carriesText"].guiActive = Fields["dragText"].guiActive = wet;
            if (!wet) return;
            Vector3 up = part.transform.InverseTransformDirection(FlightGlobals.getUpAxis(vessel.mainBody, part.transform.position));
            Vector3 ahead = part.transform.InverseTransformDirection((Vector3)vessel.srf_velocity); ahead -= up * Vector3.Dot(ahead, up);
            carriesText = (Vector3.Dot(push.force, up) / 9.81f).ToString("0.00") + " t" + (push.planing > push.floating ? ", planing" : "");
            dragText = (ahead.magnitude < .1f ? 0 : -Vector3.Dot(push.force, ahead.normalized)).ToString("0.0") + " kN";
        }
    }
}
