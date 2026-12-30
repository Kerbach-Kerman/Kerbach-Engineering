// A trial for the tank designer: one track. A ray for each road wheel finds the ground; spring, damper and friction act there on the part.
// It listens to the wheel throttle and wheel steering (keys W, S, A, D and BDArmory's ground pilot) and to the brakes.
// KSP has no wheel to ask here, so the track tells KSP itself that the craft stands on the ground: BDArmory's ground pilot drives nothing else.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachTankTest
{
    public class KerbachTestTrack : PartModule
    {
        [KSPField] public int wheels = 6;
        [KSPField] public float length = 3.8f;              // m from the first road wheel's axle to the last one's
        [KSPField] public float rest = .45f;                // m from the part's middle down to the ground when it stands
        [KSPField] public float travel = .15f;              // m the wheels can drop below that
        [KSPField] public float maxSpeed = 12;              // m/s
        [KSPField] public float power = 12;                 // kW per tonne of craft

        [KSPField(guiActive = true, guiName = "Track")] public string state = "";

        readonly TrackDrive drive = new TrackDrive();
        TrackDrive.Wheel[] own;
        Transform[] ground;                                 // what each wheel stood on when it was parked, and where on it
        Vector3[] spot;
        static readonly RaycastHit[] found = new RaycastHit[16];

        public int Grounded { get { return own == null ? 0 : own.Count(w => w.grounded); } }

        public override void OnStart(StartState start)
        {
            own = Enumerable.Range(0, wheels).Select(i => new TrackDrive.Wheel()).ToArray();
            ground = new Transform[wheels]; spot = new Vector3[wheels];
            drive.maxSpeed = maxSpeed; drive.power = power;
            if (!HighLogic.LoadedSceneIsFlight) return;
            // KSP measures how low a craft reaches by its collision shapes. This one is switched off and only there to be measured (as in LandingGear.cs);
            // one above and one below, because a mirrored track may lie on its back
            foreach (float z in new[] { -1f, 1f })
            {
                var ball = new GameObject("KerbachTrackBottom") { layer = 26 };
                ball.transform.SetParent(part.transform, false);
                ball.transform.localPosition = new Vector3(0, 0, z * (rest - .05f));
                var c = ball.AddComponent<SphereCollider>(); c.radius = .05f; c.enabled = false;
            }
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || own == null || vessel == null || part.packed || part.rb == null) return;
            // KSP ties a craft that stands still to the ground, except on its own wheels; every new vessel makes this list anew
            if (!Vessel.VesselAnchorExceptions.Contains("KerbachTestTrack")) Vessel.VesselAnchorExceptions.Add("KerbachTestTrack");

            Transform look = vessel.ReferenceTransform;
            Vector3 forward = part.transform.up, up = part.transform.forward;
            if (Vector3.Dot(forward, look.up) < 0) forward = -forward;
            if (Vector3.Dot(up, -look.forward) < 0) up = -up;
            Vector3 right = Vector3.Cross(up, forward), frame = Krakensbane.GetFrameVelocityV3f();
            Vector3 middle = part.transform.position;
            float start = .3f, reach = rest + travel;       // the ray starts above the axles, inside the track
            Collider on = null;
            for (int i = 0; i < wheels; i++)
            {
                TrackDrive.Wheel w = own[i];
                Vector3 from = middle + forward * (length * (i / (wheels - 1f) - .5f)) + up * start;
                RaycastHit hit;
                w.grounded = Ground(from, -up, start + reach, out hit);
                if (!w.grounded) { w.held = false; w.squeeze = 0; continue; }
                on = hit.collider;
                w.squeeze = start + reach - hit.distance;
                w.normal = hit.normal;
                w.speed = part.rb.GetPointVelocity(hit.point) + frame;
                if (!w.held || ground[i] != hit.collider.transform) { ground[i] = hit.collider.transform; spot[i] = ground[i].InverseTransformPoint(hit.point); }
                w.off = hit.point - ground[i].TransformPoint(spot[i]);
            }
            Tell(on);

            List<KerbachTestTrack> all = vessel.FindPartModulesImplementing<KerbachTestTrack>();
            float gravity = (float)(vessel.graviticAcceleration.magnitude * vessel.gravityMultiplier);
            Vector3 travels = vessel.rootPart.rb == null ? Vector3.zero : (Vector3)vessel.srf_velocity;
            drive.sink = travel;                            // so that it stands at "rest"
            drive.Work(own, all.Sum(t => t.wheels), (float)vessel.totalMass, gravity, Time.fixedDeltaTime, forward, up, Vector3.Dot(middle - vessel.CoM, right), Vector3.Dot(travels, forward),
                Mathf.Clamp(vessel.ctrlState.wheelThrottle, -1, 1), Mathf.Clamp(vessel.ctrlState.wheelSteer, -1, 1), vessel.ActionGroups[KSPActionGroup.Brakes]);
            for (int i = 0; i < wheels; i++)
                if (own[i].load > 0) part.rb.AddForceAtPosition(own[i].force, middle + forward * (length * (i / (wheels - 1f) - .5f)) - up * (reach - own[i].squeeze));
            state = string.Format("{0} of {1} wheels on the ground, {2:0} kN", Grounded, wheels, own.Sum(w => w.load));
        }

        // The nearest ground, building or other craft below; never the craft's own parts.
        bool Ground(Vector3 from, Vector3 way, float far, out RaycastHit best)
        {
            best = new RaycastHit();
            int count = Physics.RaycastNonAlloc(from, way, found, far, 1 << 15 | 1 << 0, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < count; i++)
            {
                if (any && found[i].distance >= best.distance) continue;
                Part p = found[i].collider.gameObject.layer == 15 ? null : FlightGlobals.GetPartUpwardsCached(found[i].collider.gameObject);
                if (p != null && p.vessel == vessel) continue;
                best = found[i]; any = true;
            }
            return any;
        }

        // As KSP's own wheel module does it. The hull may touch and leave the ground too, which clears KSP's note, so it is looked at every time.
        void Tell(Collider on)
        {
            bool stands = on != null;
            if (part.GroundContact == stands && vessel.GroundContacts.Contains(part) == stands && (!stands || vessel.Landed)) return;
            part.GroundContact = stands;
            if (stands)
            {
                if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part);
                vessel.SetLandedAt(on.gameObject.layer == 15 && !on.gameObject.CompareTag("Untagged") ? on.gameObject.tag : "");
            }
            else vessel.GroundContacts.Remove(part);
            vessel.checkLanded();
        }
    }
}
