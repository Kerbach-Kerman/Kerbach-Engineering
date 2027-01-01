// One track. A ray for each road wheel finds the ground; spring, damper and friction act there on the part (TrackDrive.cs holds the sums). It listens to the wheel throttle and
// wheel steering (keys W, S, A, D and BDArmory's ground pilot) and to the brakes. KSP has no wheel to ask here, so the track tells KSP itself that the craft stands on the ground:
// BDArmory's ground pilot drives nothing else. Tried out in ../tanktest, whose README says what KSP needs.
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachTankTrack : TankPiece
    {
        [KSPField(isPersistant = true)] public int side = 1;                // 1 on the right, -1 on the left

        const float Travel = .10f;                                          // m the springs give under the tank's weight, and drop again off the ground
        TrackModel model; string drawn; readonly TrackDrive drive = new TrackDrive(); TrackDrive.Wheel[] own; Transform[] ground; Vector3[] spot; Mesh[] belts; MeshFilter belt;
        List<Transform> wheels, rollers; Transform sprocket, idler; TrackFlex flex; Mesh arms; float[] up, shown; float run;      // m the belt has run
        static readonly RaycastHit[] found = new RaycastHit[16];

        public int Wheels { get { return own == null ? 0 : own.Length; } }

        protected override void Build()
        {
            // a track takes longest to draw, and most changes of a design leave it alone
            string now = string.Join(" ", new[] { "tw", "len", "hl", "wheels", "lap", "roll", "ride", "sus", "drive", "era" }.Select(k => made.Get(k)).ToArray()) + " " + TankBuilder.TrackRest(made) + " " + made.Lay().low + " " + side; if (now == drawn && model != null) return; drawn = now;
            model = TankBuilder.Track(made, side < 0 ? -1 : 1); One("TrackBase").localRotation = Quaternion.identity;      // all shapes and places of a track come in the part's own axes; the .mu has this one upright
            belts = Enumerable.Range(0, model.belts.Length).Select(i => Shape("Belt" + i, model.belts[i])).ToArray(); Transform t = One("Belt"); Wear(t, belts[0]); belt = t.GetComponent<MeshFilter>();
            flex = null; arms = Shape("Arms", model.arms); Wear(One("Arms"), arms);
            wheels = Wheel("Wheel", model.wheels, model.wheelMetal, model.wheelSkin); sprocket = Wheel("Drive", new List<Vector3> { model.drive }, model.driveMetal, model.driveSkin)[0]; idler = Wheel("Idler", new List<Vector3> { model.idler }, model.idlerMetal, model.idlerSkin)[0];
            rollers = Copies("Roller", model.rollers.Count); Mesh small = Shape("Roller", model.roller); for (int i = 0; i < model.rollers.Count; i++) { rollers[i].GetComponent<MeshFilter>().sharedMesh = small; rollers[i].localPosition = model.rollers[i]; }
            Solid(One("Hull"), "Hull", model.solid);
            SetNode("side", new Vector3(-side * (float)made.tw / 200, 0, 0), new Vector3(-side, 0, 0));
        }

        List<Transform> Wheel(string name, List<Vector3> places, PartMesh metal, PartMesh skin)
        {
            List<Transform> all = Copies(name, places.Count); Mesh a = Shape(name + "Metal", metal), b = Shape(name + "Skin", skin);
            for (int i = 0; i < all.Count; i++) { all[i].localPosition = places[i]; Wear(In(all[i], name + "Metal"), a); Wear(In(all[i], "Skin"), b); }
            return all;
        }

        protected override float Tonnes { get { return Mathf.Max(.05f, (float)figures.trk / 2); } }
        protected override float Cost { get { return (float)figures.cost * .075f; } }
        protected override float Hits { get { return (float)figures.hits * .2f; } }

        protected override IEnumerable<Vector3> Underside(TankDesign d) { TrackModel m = TankBuilder.Track(d, side < 0 ? -1 : 1); return m.solid.Concat(m.wheels.Select(w => new Vector3(0, w.y, m.rest))); }

        public override void OnStart(StartState state)
        {
            base.OnStart(state); int n = model.wheels.Count; own = Enumerable.Range(0, n).Select(i => new TrackDrive.Wheel()).ToArray(); ground = new Transform[n]; spot = new Vector3[n]; up = new float[n]; shown = new float[n];
            if (!HighLogic.LoadedSceneIsFlight) return;
            drive.maxSpeed = (float)figures.top / 3.6f; drive.sink = Travel; drive.pull = Mathf.Sin((float)figures.climb * Mathf.Deg2Rad) + .05f;
            drive.kilowatts = (float)(made.hp * .7457 * TankDesign.Of(TankDesign.Boxes, made.box)[0]);
            // KSP measures how low a craft reaches by its collision shapes. This one is switched off and only there to be measured (as in LandingGear.cs)
            var ball = new GameObject("KerbachTrackBottom") { layer = 26 }; ball.transform.SetParent(part.transform, false); ball.transform.localPosition = new Vector3(0, 0, model.rest - .05f);
            var c = ball.AddComponent<SphereCollider>(); c.radius = .05f; c.enabled = false;
        }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || own == null || vessel == null || part.packed || part.rb == null) return;
            // KSP ties a craft that stands still to the ground, except on its own wheels; every new vessel makes this list anew
            if (!Vessel.VesselAnchorExceptions.Contains("KerbachTankTrack")) Vessel.VesselAnchorExceptions.Add("KerbachTankTrack");
            Transform look = vessel.ReferenceTransform; Vector3 forward = part.transform.up, up = -part.transform.forward, right = part.transform.right, frame = Krakensbane.GetFrameVelocityV3f(), middle = part.transform.position;
            // this.up: how far each wheel is up; up alone is the way up here
            float start = model.rest * .5f, reach = model.rest + Travel; Collider on = null;       // the ray starts inside the track
            for (int i = 0; i < own.Length; i++)
            {
                TrackDrive.Wheel w = own[i]; RaycastHit hit; w.grounded = Ground(middle + forward * model.wheels[i].y + up * start, -up, start + reach, out hit);
                if (!w.grounded) { w.held = false; w.squeeze = 0; this.up[i] = -Travel; continue; }
                on = hit.collider; w.squeeze = start + reach - hit.distance; this.up[i] = w.squeeze - Travel; w.normal = hit.normal; w.speed = part.rb.GetPointVelocity(hit.point) + frame;
                if (!w.held || ground[i] != hit.collider.transform) { ground[i] = hit.collider.transform; spot[i] = ground[i].InverseTransformPoint(hit.point); }
                w.off = hit.point - ground[i].TransformPoint(spot[i]);
            }
            Tell(on);
            int all = 0; foreach (KerbachTankTrack t in vessel.FindPartModulesImplementing<KerbachTankTrack>()) all += t.Wheels;
            var hull = part.parent == null ? null : part.parent.FindModuleImplementing<KerbachTankHull>(); bool runs = hull != null && hull.Running;
            // driven from a cockpit that looks the other way, ahead is behind
            float gas = runs ? Mathf.Clamp(vessel.ctrlState.wheelThrottle, -1, 1) * (Vector3.Dot(forward, look.up) < -.5f ? -1 : 1) : 0, steer = runs ? Mathf.Clamp(vessel.ctrlState.wheelSteer, -1, 1) : 0;
            drive.Work(own, Mathf.Max(all, own.Length), (float)vessel.totalMass, (float)(vessel.graviticAcceleration.magnitude * vessel.gravityMultiplier), Time.fixedDeltaTime, forward, up, Vector3.Dot(middle - vessel.CoM, right), Vector3.Dot((Vector3)vessel.srf_velocity, forward), gas, steer, vessel.ActionGroups[KSPActionGroup.Brakes]);
            for (int i = 0; i < own.Length; i++) if (own[i].load > 0) part.rb.AddForceAtPosition(own[i].force, middle + forward * model.wheels[i].y - up * (reach - own[i].squeeze));
            run += drive.belt * Time.fixedDeltaTime;
        }

        // belt and wheels turn with the ground under them. The belt is drawn in a few positions between one link and the next
        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || model == null || belt == null || wheels == null) return;
            int phase = Mathf.FloorToInt(Mathf.Repeat(-run / model.pitch, 1) * belts.Length) % belts.Length; belt.sharedMesh = belts[phase]; Follow(phase);
            foreach (Transform w in wheels) Turn(w, model.wheelRadius); Turn(sprocket, model.driveRadius); Turn(idler, model.idlerRadius); if (model.rollers.Count > 0) foreach (Transform r in rollers) Turn(r, model.rollerRadius, -1);
        }

        // every road wheel, its arm and the belt go up and down with the ground under it. Belt and arms only where somebody can see it
        const float Seen = 150;                                             // m from the camera
        void Follow(int phase)
        {
            if (up == null || part.packed) return;
            if (flex == null) { flex = new TrackFlex(model); foreach (Mesh m in belts) m.MarkDynamic(); arms.MarkDynamic(); } float share = 1 - Mathf.Exp(-25 * Time.deltaTime);
            for (int i = 0; i < wheels.Count && i < up.Length; i++) { shown[i] = Mathf.Lerp(shown[i], Mathf.Clamp(up[i], -Travel, flex.Most), share); wheels[i].localPosition = model.wheels[i] - Vector3.forward * shown[i]; }
            Camera eye = FlightCamera.fetch == null ? null : FlightCamera.fetch.mainCamera; if (eye == null || (eye.transform.position - part.transform.position).sqrMagnitude > Seen * Seen) return;
            flex.Set(shown); Vector3[] now = flex.BeltShape(phase); if (now != null) belts[phase].vertices = now; now = flex.ArmShape(); if (now != null) arms.vertices = now;
        }

        void Turn(Transform t, float radius, int way = 1) { if (t != null) t.localRotation = Quaternion.Euler(way * (run / radius * Mathf.Rad2Deg % 360), 0, 0); }

        // The nearest ground, building or other craft below; never the craft's own parts.
        bool Ground(Vector3 from, Vector3 way, float far, out RaycastHit best)
        {
            best = new RaycastHit(); int count = Physics.RaycastNonAlloc(from, way, found, far, 1 << 15 | 1 << 0, QueryTriggerInteraction.Ignore); bool any = false;
            for (int i = 0; i < count; i++)
            {
                if (any && found[i].distance >= best.distance) continue;
                Part p = found[i].collider.gameObject.layer == 15 ? null : FlightGlobals.GetPartUpwardsCached(found[i].collider.gameObject); if (p != null && p.vessel == vessel) continue;
                best = found[i]; any = true;
            }
            return any;
        }

        // As KSP's own wheel module does it. The hull may touch and leave the ground too, which clears KSP's note, so it is looked at every time.
        void Tell(Collider on)
        {
            bool stands = on != null; if (part.GroundContact == stands && vessel.GroundContacts.Contains(part) == stands && (!stands || vessel.Landed)) return;
            part.GroundContact = stands;
            if (stands) { if (!vessel.GroundContacts.Contains(part)) vessel.GroundContacts.Add(part); vessel.SetLandedAt(on.gameObject.layer == 15 && !on.gameObject.CompareTag("Untagged") ? on.gameObject.tag : ""); }
            else vessel.GroundContacts.Remove(part);
            vessel.checkLanded();
        }
    }
}
