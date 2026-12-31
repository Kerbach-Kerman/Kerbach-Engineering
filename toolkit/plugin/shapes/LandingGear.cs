// A landing gear whose size, wheels, leg and folding are set in the editor (window: GearEditor.cs; shape and movement: GearShape.cs). KSP's own wheel
// modules do the rolling, braking, steering, damage and the folding's timing; this one gives them their numbers, does the springing, and moves every
// piece to where the shape says. The model holds empties for KSP's modules: SuspensionPivot, SteeringPivot and WheelPivot are moved by them and read here,
// deployTgt tells them where the wheel is while it folds, and Clock runs the folding's animation, of which only the time counts.
using System.Collections;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using ModuleWheels;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachLandingGear : ModuleWheelSubmodule, IPartMassModifier, IPartCostModifier
    {
        const float ClipSeconds = 5;                        // how long the clock in the model runs (gear_part.py)

        [KSPField] public bool folds = true;                // set in the .cfg: retracting or fixed

        // what the player sets, see GearSize
        [KSPField(isPersistant = true)] public string preset = "";
        [KSPField(isPersistant = true)] public float height = 1.55f;
        [KSPField(isPersistant = true)] public float lean;
        [KSPField(isPersistant = true)] public float splay;
        [KSPField(isPersistant = true)] public float tire = .66f;
        [KSPField(isPersistant = true)] public float width = .18f;
        [KSPField(isPersistant = true)] public int abreast = 1;
        [KSPField(isPersistant = true)] public int axles = 1;
        [KSPField(isPersistant = true)] public int style;
        [KSPField(isPersistant = true)] public int fold = GearSize.Out;
        [KSPField(isPersistant = true)] public int cover = 2;
        [KSPField(isPersistant = true)] public bool flat;
        [KSPField(isPersistant = true)] public float turn;                  // degrees the truck of several axles turns while folding
        [KSPField(isPersistant = true)] public bool old;
        [KSPField(isPersistant = true)] public float rating = 2;
        [KSPField(isPersistant = true)] public float axle;
        [KSPField(isPersistant = true)] public bool meet = true;            // two struts: the axle runs to the middle of the craft
        [KSPField(isPersistant = true)] public bool upright = true;         // the leg and wheel stand straight on the craft, however the surface slopes
        [KSPField(isPersistant = true)] public float softness = 1;          // 1 = the rated weight presses the spring in by a third
        [KSPField(isPersistant = true)] public float seconds = 6;           // to fold

        // worked out in the editor from where the part is on the craft
        [KSPField(isPersistant = true)] public float hand = 1;
        [KSPField(isPersistant = true)] public Vector3 craftUp = Vector3.up;
        [KSPField(isPersistant = true)] public Vector3 craftForward = Vector3.forward;

        [KSPField(isPersistant = true)] public float squeeze;               // metres the spring is pressed in now: kept, so that a parked craft loads as it stood

        [KSPField(guiActiveEditor = true, guiName = "Weight")] public string weightText = "";
        [KSPField(guiActiveEditor = true, guiName = "Rated for")] public string ratingText = "";

        GearShape shape;
        readonly Dictionary<string, Transform> pieces = new Dictionary<string, Transform>();
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        Transform rig, suspension, caliper, spinning, target, contact, legHull;
        ModuleWheelDeployment deployment;
        bool built, settling, leads, wasMoving, wheelPlaced;
        float settleTime, looked, preview = -1, steer, roll;
        float posedFold = -1, posedSqueeze, posedSteer, posedRoll;

        public GearShape Shape { get { return shape ?? (shape = new GearShape(Wanted)); } }
        public bool IsShown { get { return built && part != null; } }
        public ModuleWheelSteering Steering { get { return part.Modules.GetModule<ModuleWheelSteering>(); } }
        public ModuleWheelBrakes Brakes { get { return part.Modules.GetModule<ModuleWheelBrakes>(); } }

        /// <summary>Shows it partly folded in the editor, 0 out to 1 in; -1 = as it is.</summary>
        public float Preview
        {
            get { return preview; }
            set
            {
                preview = value; playing = -1;
                foreach (Part twin in part.symmetryCounterparts)
                {
                    var module = twin.Modules.GetModule<KerbachLandingGear>();
                    if (module != null) { module.preview = value; module.playing = -1; }
                }
            }
        }

        // ---- folding in the editor: KSP jumps from out to in there, so the way between is played here
        float playing = -1, playTo, wasFold = -1, started;

        /// <summary>What KSP has it at, which is how a launch starts: 0 out, 1 in.</summary>
        float SetFold
        {
            get
            {
                if (!folds) return 0;
                if (deployment == null) deployment = part.Modules.GetModule<ModuleWheelDeployment>();
                if (deployment == null || string.IsNullOrEmpty(deployment.stateString)) return 0;
                float x = Mathf.Clamp01(1 - deployment.Position);
                return x < .011f ? 0 : x > .989f ? 1 : x * x * (3 - 2 * x);         // KSP calls it done within a hundredth
            }
        }

        /// <summary>It is folded, or on its way there.</summary>
        public bool GoingIn { get { return playing >= 0 ? playTo > .5f : Folded > .5f; } }

        /// <summary>The window's button: plays the whole movement, on the copies in symmetry too. Only shown here; a gear that was folded with the part's own
        /// button is really put out again, so that what one sees is what is launched.</summary>
        public void PlayFold()
        {
            float to = GoingIn ? 0 : 1;
            bool set = to == 0 && SetFold > .5f && deployment != null;
            Play(Folded, to);
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachLandingGear>();
                if (module != null) module.Play(module.Folded, to);
            }
            if (set) deployment.EventToggle();
        }

        public void StopPlaying() { playing = -1; Preview = -1; }

        void Play(float from, float to)
        {
            // the place on the clock at which the smooth movement is as far as now
            float low = 0, high = 1;
            for (int i = 0; i < 20; i++) { float mid = (low + high) / 2; if (mid * mid * (3 - 2 * mid) < from) low = mid; else high = mid; }
            playing = (low + high) / 2; playTo = to; preview = from;
        }

        void PlayOn()
        {
            float now = SetFold;
            if (Time.unscaledTime - started < 1) wasFold = now;                 // a craft that is being loaded
            else if (wasFold >= 0 && Mathf.Abs(now - wasFold) > .5f)
            {
                // folded with the part's own button or an action group
                float from = Folded == now && preview < 0 ? wasFold : Folded, to = now > .5f ? 1 : 0;
                if (playing < 0 || playTo != to) Play(from, to);
                wasFold = now;
            }
            if (playing < 0) return;
            playing = Mathf.MoveTowards(playing, playTo, Mathf.Min(Time.unscaledDeltaTime, .1f) / Mathf.Clamp(seconds, .5f, 60));
            preview = playing * playing * (3 - 2 * playing);
            if (playing != playTo) return;
            playing = -1; preview = SetFold == playTo ? -1 : playTo;
            if (preview < 0) Later(false);                                      // Ferram measures it anew
        }

        /// <summary>How thick what it hangs on is where the wheels lie when folded, straight in; -1 if there is nothing to measure.</summary>
        public float Room()
        {
            if (!folds || part.parent == null) return -1;
            float room = -1;
            Vector3 up = part.transform.up;
            foreach (GearShape.Place place in Shape.Pose(1, 0, 0, 0))
            {
                if (!place.name.StartsWith("Wheel")) continue;
                Vector3 at = part.transform.TransformPoint(new Vector3(place.at.x, 0, place.at.z));
                float here = 0;
                RaycastHit hit;
                foreach (Collider c in part.parent.FindModelComponents<Collider>())
                    if (c.enabled && !c.isTrigger && c.Raycast(new Ray(at + up * 6, -up), out hit, 6)) here = Mathf.Max(here, 6 - hit.distance);
                room = room < 0 ? here : Mathf.Min(room, here);
            }
            return room;
        }

        GearSize Wanted
        {
            get
            {
                var size = new GearSize
                {
                    folds = folds, height = height, lean = lean, splay = splay, tire = tire, width = width, abreast = abreast, axles = axles, style = style, fold = fold,
                    cover = cover, flat = flat, turn = turn, old = old, rating = rating, axle = axle, hand = hand, up = craftUp, forward = craftForward
                };
                size.Tidy();
                return size;
            }
        }

        /// <summary>A copy of what is set, for the window to change and hand back.</summary>
        public GearSize GetSize() { return Wanted; }

        public void SetSize(GearSize size)
        {
            Store(size);
            Edited();
        }

        void Store(GearSize size)
        {
            size.folds = folds;
            size.Tidy();
            height = size.height; lean = size.lean; splay = size.splay; tire = size.tire; width = size.width; abreast = size.abreast; axles = size.axles; style = size.style;
            fold = size.fold; cover = size.cover; flat = size.flat; turn = size.turn; old = size.old; rating = size.rating; axle = size.axle;
        }

        /// <summary>Takes a ready-made gear, with its steering and brakes.</summary>
        public void SetPreset(GearPreset ready)
        {
            preset = ready.name;
            if (Steering != null) Steering.steeringEnabled = ready.steers;
            if (Brakes != null) Brakes.brakeTweakable = ready.brakes ? 50 : 0;
            SetSize(ready.size.Clone());
        }

        // ---- start

        // a new part comes with the default .cfg; one of a saved craft must have its size before KSP puts the craft on the runway, which is before OnStart
        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            if (part == null || part.partInfo == null || part.partInfo.partPrefab == null || part.partInfo.partPrefab == part) return;
            shape = null;
            Rebuild();
        }

        public override void OnStart(StartState state)
        {
            base.OnStart(state);
            started = Time.unscaledTime;
            shape = null;
            if (HighLogic.LoadedSceneIsEditor) Orient();
            Rebuild();
            if (HighLogic.LoadedSceneIsFlight) SizeDragCubes();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            GearEditor.Lost(this);
            foreach (Mesh mesh in meshes.Values) Destroy(mesh);
        }

        public override string OnGatherInfo() { return ""; }
        public override string GetInfo() { return "Number of wheels, height, tires, leg, folding and weight rating are set in the editor."; }
        public override string GetModuleDisplayName() { return "Adjustable gear"; }

        /// <summary>Before a launch, KSP asks how low every part reaches. It has measured this one's collision shapes as they were in the .cfg.</summary>
        public void OnPutToGround(PartHeightQuery query)
        {
            bool isIn = Folded > .5f;
            float low = part.transform.position.y - .03f;
            if (!isIn)
            {
                GearShape g = Shape;
                foreach (Vector3 wheel in g.wheels) low = Mathf.Min(low, part.transform.TransformPoint(wheel).y - g.size.tire / 2);
            }
            query.lowestOnParts[part] = low;
            query.lowestPoint = float.MaxValue;
            foreach (float each in query.lowestOnParts.Values) query.lowestPoint = Mathf.Min(query.lowestPoint, each);
        }

        // ---- the shape

        void Find()
        {
            if (rig != null) return;
            foreach (string name in new[] { "Leg", "LegSkin", "Base", "Lower", "LowerSkin", "Bogie", "LinkA", "LinkB", "BraceA", "BraceB", "Tucked", "Wheel0", "Wheel1", "Wheel2", "Wheel3", "Wheel4", "Wheel5" })
            {
                Transform t = part.FindModelTransform(name);
                if (t == null) Debug.LogError("[KerbachShapes] " + part.name + " has no mesh called " + name); else pieces[name] = t;
            }
            rig = part.FindModelTransform("WheelRig");
            suspension = part.FindModelTransform("SuspensionPivot"); caliper = part.FindModelTransform("SteeringPivot"); spinning = part.FindModelTransform("WheelPivot");
            target = part.FindModelTransform("deployTgt"); contact = part.FindModelTransform("WheelCollider");
            deployment = part.Modules.GetModule<ModuleWheelDeployment>();
        }

        void Rebuild()
        {
            Find();
            shape = new GearShape(Wanted);
            var there = new HashSet<string>();
            foreach (GearShape.Piece piece in shape.pieces)
            {
                bool shown = piece.mesh.vertices.Count > 0;
                if (shown) there.Add(piece.name);
                if (shown && pieces.ContainsKey(piece.name)) Show(pieces[piece.name], piece.name.StartsWith("Wheel") ? "Wheel" : piece.name, piece.mesh);
            }
            foreach (KeyValuePair<string, Transform> piece in pieces) piece.Value.gameObject.SetActive(there.Contains(piece.Key));
            Hull("BaseHull", shape.baseHull); Hull("LegHull", shape.legHull);
            built = true;

            // KSP's wheel modules read these when the flight starts
            GearSize size = shape.size;
            var wheelModule = part.Modules.GetModule<ModuleWheelBase>();
            wheelModule.radius = size.tire / 2; wheelModule.center = Vector3.zero; wheelModule.mass = shape.SpinMass; wheelModule.groundHeightOffset = shape.peak;
            if (Brakes != null) Brakes.maxBrakeTorque = size.rating * 9.81f * .8f * size.tire / 2;        // at 100 %, it slows the rated weight by 0.8 g
            var damage = part.Modules.GetModule<ModuleWheelDamage>();
            if (damage != null) { damage.stressTolerance = 2.4f * size.rating; damage.impactTolerance = 40 * 9.81f * size.rating; }
            if (deployment != null) deployment.extendDurationFactor = deployment.retractDurationFactor = ClipSeconds / Mathf.Clamp(seconds, .5f, 60);
            part.breakingForce = part.breakingTorque = Mathf.Max(50, 30 * size.rating);
            part.CoMOffset = shape.centre;
            weightText = shape.mass.ToString("F3") + " t";
            ratingText = size.rating.ToString("0.##") + " t";
            part.UpdateMass();
            wheelPlaced = false; posedFold = -1;
            Pose();
            Undo.Remember();
        }

        void Show(Transform piece, string name, MeshData data)
        {
            MeshFilter filter = piece.GetComponent<MeshFilter>();
            if (filter == null) return;
            Mesh mesh;
            if (!meshes.TryGetValue(name, out mesh)) meshes[name] = mesh = new Mesh { name = "Kerbach" + name };
            if (filter.sharedMesh != mesh) filter.sharedMesh = mesh;
            if (name == "Wheel" && !piece.name.EndsWith("0")) return;           // all wheels share one mesh, filled by the first
            mesh.Clear();
            mesh.SetVertices(data.vertices); mesh.SetNormals(data.normals); mesh.SetTangents(data.tangents); mesh.SetUVs(0, data.uv); mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
        }

        void Hull(string name, MeshData data)
        {
            Transform t = part.FindModelTransform(name);
            MeshCollider collider = t == null ? null : t.GetComponent<MeshCollider>();
            if (collider == null) return;
            Mesh mesh;
            if (!meshes.TryGetValue(name, out mesh)) meshes[name] = mesh = new Mesh { name = "Kerbach" + name };
            mesh.Clear();
            mesh.SetVertices(data.vertices); mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
            collider.sharedMesh = null; collider.convex = true; collider.sharedMesh = mesh;
            if (name == "LegHull") legHull = t;
        }

        // ---- movement

        /// <summary>How far it is folded: 0 out, 1 in.</summary>
        public float Folded
        {
            get
            {
                if (!folds) return 0;
                if (HighLogic.LoadedSceneIsEditor && preview >= 0) return preview;
                return SetFold;
            }
        }

        void LateUpdate()
        {
            if (!built) return;
            if (HighLogic.LoadedSceneIsFlight) Read(); else { squeeze = 0; if (HighLogic.LoadedSceneIsEditor && folds) PlayOn(); }
            Pose();
        }

        // what KSP's wheel did with its empties
        void Read()
        {
            if (Folded > 0 || wheelBase == null || wheelBase.Wheel == null || suspension == null) { if (Folded > 0) squeeze = 0; steer = 0; return; }
            if (part.packed || contact == null || !contact.gameObject.activeInHierarchy) return;       // parked: as it was
            squeeze = Mathf.Clamp(suspension.localPosition.y, 0, shape.travel);
            steer = Mathf.DeltaAngle(0, caliper.localEulerAngles.y);
            Quaternion spin = spinning.localRotation;
            roll = 2 * Mathf.Rad2Deg * Mathf.Atan2(spin.x, spin.w);
        }

        void Pose()
        {
            float now = Folded;
            if (now == posedFold && Mathf.Abs(squeeze - posedSqueeze) < 2e-4f && Mathf.Abs(steer - posedSteer) < .02f && Mathf.Abs(roll - posedRoll) < .05f) return;
            bool foldChanged = now != posedFold;
            posedFold = now; posedSqueeze = squeeze; posedSteer = steer; posedRoll = roll;
            foreach (GearShape.Place place in shape.Pose(now, squeeze, steer, roll))
            {
                Transform piece;
                if (pieces.TryGetValue(place.name, out piece)) { Put(piece, place); if (place.name == "Tucked") piece.gameObject.SetActive(GearShape.Tucks(now) && piece.GetComponent<MeshFilter>().sharedMesh.vertexCount > 3); }
                if (place.name == "Leg" && legHull != null) Put(legHull, place);
                if (place.name == "Ground") Mark(place.at, now > .5f);
            }
            if (!foldChanged) return;
            // the empties: where the wheel would be with nothing on it
            foreach (GearShape.Place place in shape.Pose(now, 0, 0, 0))
            {
                if (place.name != "Ground") continue;
                if (rig != null) Put(rig, place);
                if (target != null) Put(target, place);
                if (suspension != null && now > 0) suspension.localPosition = Vector3.zero;
                if (contact != null && (wheelBase == null || wheelBase.Wheel == null)) Put(contact, place);
            }
            if (now != 0) wheelPlaced = false;
            if (HighLogic.LoadedSceneIsEditor && preview < 0) Later(false);         // folded from the part's menu: Ferram measures it anew
        }

        // When a craft is loaded, KSP measures how low its collision shapes reach and moves it so that the lowest just meets the ground. A gear of ours has none
        // at its tires, so KSP pushed the craft into the runway up to the leg's end, and the springs threw it out again. This ball, as big as the tire, is only
        // there to be measured: it stays switched off, and KSP switches the ones on this layer on while it measures. It is no part of the model, so nothing else sees it.
        SphereCollider mark;

        void Mark(Vector3 middle, bool isIn)
        {
            if (!HighLogic.LoadedSceneIsFlight) return;
            if (mark == null)
            {
                var ball = new GameObject("KerbachTireBottom") { layer = 26 };
                ball.transform.SetParent(part.transform, false);
                mark = ball.AddComponent<SphereCollider>();
                mark.enabled = false;
            }
            mark.radius = isIn ? .03f : shape.size.tire / 2;                    // folded in, only the surface it lies in
            mark.transform.localPosition = isIn ? Vector3.zero : rig != null ? part.transform.InverseTransformPoint(rig.parent.TransformPoint(middle)) : middle;
        }

        static void Put(Transform t, GearShape.Place place)
        {
            t.localPosition = place.at;
            t.localRotation = Quaternion.LookRotation(place.turn.z, place.turn.y);
        }

        // ---- flight

        protected override void OnWheelSetup() { Spring(); }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || !built || !baseSetup || part.packed) return;
            bool moving = posedFold > 0 && posedFold < 1;
            if (wasMoving && !moving) part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            wasMoving = moving;
            Spring();
        }

        void Spring()
        {
            KSPWheelController wheel = wheelBase == null ? null : wheelBase.Wheel;
            if (wheel == null || wheel.wheelCollider == null) return;
            GearSize size = shape.size;
            float rate, damper;
            shape.Spring(softness, vessel == null ? size.rating : (float)vessel.totalMass, Time.fixedDeltaTime, out rate, out damper);
            var spring = wheel.wheelCollider;
            spring.suspensionTransform = suspension; spring.updateSuspension = true;
            spring.suspensionDistance = shape.travel; spring.suspensionAnchor = 0; spring.suspensionOffset = 0;
            spring.groundPenetration = Mathf.Min(.02f, .03f * size.tire);
            spring.springRate = rate;
            spring.damperRate = damper;
            if (posedFold == 0 && !wheelPlaced && target != null)
            {
                wheel.SetWheelTransform(target.position, target.rotation);          // exactly folded out: KSP stops a hundredth before
                wheelPlaced = true;
            }
        }

        // KSP's own drag works from "drag cubes", made when the game loaded for the size in the .cfg: made larger or smaller with the gear.
        // Ferram Aerospace doesn't use them, it measures the meshes.
        void SizeDragCubes()
        {
            Part prefab = part.partInfo == null ? null : part.partInfo.partPrefab;
            if (prefab == null || prefab == part) return;
            GearShape first = prefab.Modules.GetModule<KerbachLandingGear>().Shape, now = Shape;
            float area = Front(now) / Front(first), length = now.size.height / first.size.height;
            foreach (DragCube cube in part.DragCubes.Cubes)
            {
                DragCube from = prefab.DragCubes.GetCube(cube.Name);
                if (from == null) continue;
                for (int i = 0; i < 6; i++) { cube.Area[i] = from.Area[i] * area; cube.Depth[i] = from.Depth[i] * length; }
                cube.Center = from.Center * length; cube.Size = from.Size * length;
            }
            part.DragCubes.ForceUpdate(true, true);
        }

        static float Front(GearShape g) { return g.size.tire * g.size.width * g.size.abreast + g.leg * g.radius * 2; }

        // ---- editor

        [KSPEvent(guiActiveEditor = true, guiName = "Landing gear...")]
        public void EditGear() { GearEditor.Open(this); }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsEditor || !built || Time.unscaledTime - looked < .15f) return;
            looked = Time.unscaledTime;
            if (Orient()) { Rebuild(); Later(false); }
        }

        /// <summary>The craft's directions in the editor: forward is up in the VAB, and an aircraft's back is then towards the door.</summary>
        public static Vector3 CraftForward { get { return EditorDriver.editorFacility == EditorFacility.SPH ? Vector3.forward : Vector3.up; } }
        public static Vector3 CraftUp { get { return EditorDriver.editorFacility == EditorFacility.SPH ? Vector3.up : Vector3.back; } }

        // which way the craft's up and forward are for this part, and on which side of the craft it is. True if that changed
        bool Orient()
        {
            Vector3 up = Vector3.up, ahead = part.transform.InverseTransformDirection(CraftForward);
            if (upright) up = part.transform.InverseTransformDirection(CraftUp);
            else ahead = Mathf.Abs(ahead.z) > .1f ? Vector3.forward * Mathf.Sign(ahead.z) : Vector3.forward;
            Part root = EditorLogic.RootPart;
            float across = root == null || root == part ? 0 : part.transform.position.x - root.transform.position.x;
            float side = across < -.03f ? -1 : 1, reach = axle;
            if (style == GearSize.Struts && meet && Mathf.Abs(across) > .03f) reach = Mathf.Clamp(Mathf.Abs(across) + (height - tire / 2) * Mathf.Tan(splay * Mathf.Deg2Rad), 0, 5);
            if (side == hand && Mathf.Abs(reach - axle) < .004f && (up - craftUp).sqrMagnitude < 1e-5f && (ahead - craftForward).sqrMagnitude < 1e-5f) return false;
            hand = side; craftUp = up; craftForward = ahead; axle = reach;
            return true;
        }

        UndoStep undoStep;
        /// <summary>Keeps the craft for Ctrl+Z when the window changes something.</summary>
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        /// <summary>After the window changed something: rebuild, and the part's copies in symmetry follow.</summary>
        public void Edited(bool copies = true)
        {
            if (copies) Undo.Begin();
            Orient();
            Rebuild();
            Later(copies);
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachLandingGear>();
                if (module == null) continue;
                module.preset = preset; module.meet = meet; module.upright = upright; module.softness = softness; module.seconds = seconds;
                module.Store(Wanted);
                if (Steering != null && module.Steering != null) module.Steering.steeringEnabled = Steering.steeringEnabled;
                if (Brakes != null && module.Brakes != null) module.Brakes.brakeTweakable = Brakes.brakeTweakable;
                module.Edited(false);
            }
        }

        void Later(bool lead)
        {
            settleTime = .3f; leads |= lead;
            if (!settling && isActiveAndEnabled) StartCoroutine(Settle());
        }

        // once the slider rests: tell Ferram Aerospace to measure the shape again, and keep the craft as it is now for Ctrl+Z
        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || leads && Input.GetMouseButton(0))
            {
                settleTime -= Time.unscaledDeltaTime;
                yield return null;
            }
            settling = false;
            if (EditorLogic.RootPart != null) part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            bool lead = leads;
            leads = false;
            if (!lead || EditorLogic.fetch == null) yield break;
            Undo.End();                                                         // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Shape.mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return Shape.cost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
