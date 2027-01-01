// A seaplane's float whose size, bottom and struts are set in the editor (window: FloatEditor.cs; shape: FloatShape.cs). What the water does to it is not here:
// KerbachWater (../water) takes its hull from this module. On the craft it is held by the top of its struts, and hangs level however the surface slopes.
using System.Collections;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using KerbachEngineering.Water;
using UnityEngine;

[assembly: KSPAssemblyDependency("KerbachWater", 1, 0)]       // KSP loads that plugin first

namespace KerbachEngineering
{
    public class KerbachProceduralFloat : PartModule, IPartMassModifier, IPartCostModifier, IWaterHull
    {
        const string Group = "kerbachShape", GroupTitle = "Shape";
        const float RudderMost = 30, RudderSpeed = 60;                      // degrees; degrees per second

        // what the player sets, see FloatSize. A new part is "Light, pair"
        [KSPField(isPersistant = true)] public string preset = "Light, pair";
        [KSPField(isPersistant = true)] public float length = 5.2f, beam = .7f, height = .55f;
        [KSPField(isPersistant = true)] public float step = .53f, stepHeight = .06f, dead = 22, bowDead = 48;
        [KSPField(isPersistant = true)] public float bowRise = .72f, bluntness = .5f, tail = 6, tailWidth = .12f, deck = .8f;
        [KSPField(isPersistant = true)] public int mount = FloatSize.Struts;
        [KSPField(isPersistant = true)] public float stand = .8f, sunk, spread, gap = 1.3f, place = .06f;
        [KSPField(isPersistant = true)] public bool bars, rudder = true;
        [KSPField(isPersistant = true)] public int fold;
        [KSPField(isPersistant = true)] public float turn = 90, seconds = 8;        // degrees it swings; to fold
        [KSPField(isPersistant = true)] public bool folded;                 // or on its way there
        [KSPField(isPersistant = true)] public float far;                   // 0 down, 1 folded
        [KSPField(isPersistant = true)] public bool level = true;           // it hangs straight on the craft, however the surface slopes

        // worked out in the editor from where the part is on the craft
        [KSPField(isPersistant = true)] public float hand = 1, reach;
        [KSPField(isPersistant = true)] public string paintPlace = "";

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)] public string weightText = "";
        [KSPField(guiActiveEditor = true, guiName = "Pushes aside", groupName = Group, groupDisplayName = GroupTitle)] public string volumeText = "";

        // set in the .cfg: t and funds for a square metre of hull and struts
        [KSPField] public float skinMass = .009f, skinCost = 45;

        FloatShape shape;
        SkinPaint camouflage;
        SkinPaint Camouflage { get { return camouflage ?? (camouflage = new SkinPaint(part, false)); } }
        System.Func<float, float> fit;
        Mesh skinMesh, endsMesh, bladeMesh;
        readonly List<MeshCollider> colliders = new List<MeshCollider>();
        readonly List<Mesh> hullMeshes = new List<Mesh>();
        Transform blade;
        float settleTime, turned;
        bool settling, leads;

        public FloatShape Shape { get { return shape; } }
        public WaterHull Hull { get { return shape == null ? null : shape.water; } }
        public float RudderArea { get { return shape == null || !rudder ? 0 : shape.bladeArea; } }
        public Vector3 RudderAt { get { return shape == null ? Vector3.zero : shape.hinge + shape.bladeMiddle; } }
        public float RudderAngle { get { return turned; } }

        public FloatSize GetSize()
        {
            return new FloatSize { length = length, beam = beam, height = height, step = step, stepHeight = stepHeight, dead = dead, bowDead = bowDead, bowRise = bowRise, bluntness = bluntness,
                tail = tail, tailWidth = tailWidth, deck = deck, mount = mount, stand = stand, sunk = sunk, fold = fold, turn = turn, spread = spread, gap = gap, place = place, bars = bars, reach = reach, rudder = rudder, hand = hand };
        }

        void Store(FloatSize s)
        {
            s.Tidy();
            length = s.length; beam = s.beam; height = s.height; step = s.step; stepHeight = s.stepHeight; dead = s.dead; bowDead = s.bowDead; bowRise = s.bowRise; bluntness = s.bluntness;
            tail = s.tail; tailWidth = s.tailWidth; deck = s.deck; mount = s.mount; stand = s.stand; sunk = s.sunk; fold = s.fold; turn = s.turn; spread = s.spread; gap = s.gap; place = s.place; bars = s.bars; rudder = s.rudder;
        }

        /// <summary>From the window: this size from now on, on its copies in symmetry too.</summary>
        public void SetSize(FloatSize size) { Store(size); Edited(); }
        public void SetPreset(FloatPreset ready) { preset = ready.name; SetSize(ready.size.Clone()); }

        // ---- start

        // one of a saved craft must have its shape before KSP puts the craft on the runway, which is before OnStart
        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            if (part == null || part.partInfo == null || part.partInfo.partPrefab == null || part.partInfo.partPrefab == part) return;
            Rebuild();
        }

        public override void OnStart(StartState state)
        {
            Rebuild();
            if (HighLogic.LoadedSceneIsEditor) GameEvents.onEditorPartEvent.Add(Moved);
            if (!HighLogic.LoadedSceneIsFlight) return;
            StartCoroutine(SizeDragCubes());
            if (fold != FloatSize.Stays && !folded && vessel != null) vessel.ActionGroups[KSPActionGroup.Gear] = true;        // as KSP's own gear does: the first press folds
        }

        IEnumerator SizeDragCubes()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }

        void OnDestroy()
        {
            GameEvents.onEditorPartEvent.Remove(Moved);
            FloatEditor.Lost(this);
            if (camouflage != null) camouflage.Destroy();
            Destroy(skinMesh); Destroy(endsMesh); Destroy(bladeMesh);
            foreach (Mesh mesh in hullMeshes) Destroy(mesh);
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Shape...", groupName = Group, groupDisplayName = GroupTitle)]
        public void EditShape() { FloatEditor.Open(this); }

        public override string GetInfo() { return "Length, beam, bottom, step, struts and water rudder are set in the editor. It floats and planes by its real shape."; }
        public override string GetModuleDisplayName() { return "Adjustable float"; }

        // ---- the shape

        void Rebuild()
        {
            shape = new FloatShape(GetSize());
            KerbachProceduralWing.Show(part, "Skin", shape.skin, ref skinMesh);
            KerbachProceduralWing.Show(part, "Ends", shape.ends, ref endsMesh);
            if (blade == null) blade = part.FindModelTransform("Rudder");
            if (blade != null)
            {
                blade.gameObject.SetActive(rudder);
                blade.localPosition = shape.hinge;
                if (rudder)
                {
                    if (bladeMesh == null) bladeMesh = new Mesh { name = "KerbachRudder" };
                    KerbachProceduralWing.Fill(bladeMesh, shape.blade);
                    blade.GetComponent<MeshFilter>().sharedMesh = bladeMesh;
                }
            }
            Camouflage.Begin(); Camouflage.AddSkin(skinMesh, shape.skin); Camouflage.Done();
            KerbachProceduralWing.Collide(part, shape.hulls, colliders, hullMeshes);
            part.CoMOffset = shape.centre;
            part.breakingForce = part.breakingTorque = Mathf.Max(100, 200 * shape.water.volume + 100);
            AttachNode node = part.srfAttachNode;
            if (node != null) { node.position = node.originalPosition = shape.node; node.orientation = node.originalOrientation = shape.nodeWay; }
            Pose();
            weightText = Mass.ToString("F3") + " t";
            volumeText = shape.water.volume.ToString("0.0##") + " t of water";
            part.UpdateMass();
            Undo.Remember();
        }

        // where the part hangs on the craft: the top of its struts stays there, whatever changes. from: that point in its axes before the change
        void Hang(Vector3 from)
        {
            if (!HighLogic.LoadedSceneIsEditor || part.parent == null) return;
            Transform t = part.transform;
            Vector3 held = t.TransformPoint(from);
            if (level) t.rotation = Quaternion.LookRotation(-KerbachLandingGear.CraftUp, KerbachLandingGear.CraftForward);
            t.position += held - t.TransformPoint(shape.node);
            part.attPos0 = t.localPosition; part.attRotation0 = t.localRotation;
        }

        // on which side of the craft it is, and how far from its middle
        void Side()
        {
            Part root = EditorLogic.RootPart;
            if (root == null || root == part || part.parent == null || shape == null) return;
            float top = part.transform.TransformPoint(shape.node).x - root.transform.position.x;
            if (Mathf.Abs(top) > .03f) hand = Mathf.Sign(top);
            reach = Mathf.Clamp(Mathf.Abs(top - shape.node.x), 0, 10);          // the hull's middle, seen from where it is held
            if (Mathf.Abs(top) <= .03f) reach = 0;          // under the belly: nothing to reach for
        }

        void Moved(ConstructionEventType what, Part which)
        {
            if (which != part) return;
            if (what == ConstructionEventType.PartRotated) level = false;                   // KSP's own rotate tool has the say
            if (what != ConstructionEventType.PartRotated && what != ConstructionEventType.PartOffset) return;
            UndoStep.Joined = true;
            try { Edited(); } finally { UndoStep.Joined = false; }
        }

        /// <summary>It was just put on a craft.</summary>
        internal void Landed() { Edited(); }

        UndoStep undoStep;
        /// <summary>Keeps the craft for Ctrl+Z when the window changes something.</summary>
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        public void Edited(bool copies = true)
        {
            if (copies) Undo.Begin();
            Vector3 from = shape == null ? part.srfAttachNode.position : shape.node;
            Side();
            Rebuild();
            Hang(from);
            Later(copies);
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin == null ? null : twin.Modules.GetModule<KerbachProceduralFloat>();
                if (module == null) continue;
                module.preset = preset; module.level = level; module.seconds = seconds; module.folded = folded; module.far = far;
                module.Store(GetSize());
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
            while (settleTime > 0 || leads && Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }
            settling = false;
            if (EditorLogic.RootPart != null) part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            bool lead = leads;
            leads = false;
            if (!lead || EditorLogic.fetch == null) yield break;
            Undo.End();                                                         // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        void LateUpdate()
        {
            if (shape != null) Camouflage.Tend(!settling, fit ?? (fit = asked => asked < 1 ? ShapeBuilder.PictureScale(shape.across, asked) : asked), ref paintPlace);
        }

        // ---- folding: the whole model turns about the place it is held at, and its water shape with it

        Transform swing;
        /// <summary>The model, which all pieces hang on.</summary>
        public Transform HullFrame { get { if (swing == null) { Transform skin = part.FindModelTransform("Skin"); swing = skin == null ? part.transform : skin.parent; } return swing; } }

        void Pose()
        {
            Vector3 at; Quaternion way;
            float x = fold == FloatSize.Stays ? 0 : far;
            shape.Fold(x * x * (3 - 2 * x), out at, out way);
            HullFrame.position = part.transform.TransformPoint(at); HullFrame.rotation = part.transform.rotation * way;
            part.CoMOffset = at + way * shape.centre;
            Events["FoldEvent"].active = Actions["FoldAction"].active = fold != FloatSize.Stays;
            Events["FoldEvent"].guiName = folded ? "Lower the float" : "Fold the float";
        }

        [KSPEvent(guiActive = true, guiActiveEditor = true, guiName = "Fold the float")]
        public void FoldEvent()
        {
            bool to = !folded;
            Go(to);
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin == null ? null : twin.Modules.GetModule<KerbachProceduralFloat>();
                if (module != null) module.Go(to);
            }
        }

        // with the landing gear key: gear up folds it, gear down lowers it
        [KSPAction("Fold or lower the float", KSPActionGroup.Gear)]
        public void FoldAction(KSPActionParam how) { Go(how.type == KSPActionType.Toggle ? !folded : how.type == KSPActionType.Deactivate); }

        void Go(bool to)
        {
            if (fold == FloatSize.Stays || to == folded || shape == null) return;
            var water = part.Modules.GetModule<KerbachWater>();
            if (to && HighLogic.LoadedSceneIsFlight && water != null && water.Push.volume > .02f * Hull.volume)
            {
                ScreenMessages.PostScreenMessage("The float is in the water and stays down", 4, ScreenMessageStyle.UPPER_CENTER);
                return;
            }
            folded = to;
            Pose();
        }

        void Move(float time)
        {
            float to = folded && fold != FloatSize.Stays ? 1 : 0;
            if (shape == null || far == to) return;
            far = Mathf.MoveTowards(far, to, time / Mathf.Clamp(seconds, 1, 60));
            Pose();
            if (far != to) return;
            // the air meets another shape now
            if (HighLogic.LoadedSceneIsFlight) StartCoroutine(SizeDragCubes()); else Later(true);
            part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
        }

        void Update() { if (HighLogic.LoadedSceneIsEditor) Move(Time.deltaTime); }

        // ---- in flight

        // the rudder goes with the yaw keys, SAS and autopilots
        void FixedUpdate()
        {
            if (HighLogic.LoadedSceneIsFlight) Move(TimeWarp.fixedDeltaTime);
            if (!HighLogic.LoadedSceneIsFlight || !rudder || blade == null || vessel == null || vessel.ctrlState == null) return;
            // turned round on the craft, it steers the other way
            float way = Vector3.Dot(part.transform.up, vessel.ReferenceTransform.up) < 0 ? -1 : 1;
            turned = Mathf.MoveTowards(turned, way * RudderMost * Mathf.Clamp(vessel.ctrlState.yaw, -1, 1), RudderSpeed * TimeWarp.fixedDeltaTime);
            blade.localRotation = Quaternion.AngleAxis(turned, Vector3.forward);
        }

        // what folds has hinges and a drive: a quarter more. ESTIMATE
        float Skin { get { return (shape.hullArea + shape.strutArea) * (fold == FloatSize.Stays ? 1 : 1.25f); } }
        public float Mass { get { return shape == null ? 0 : Skin * skinMass; } }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return shape == null ? 0 : Mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return shape == null ? 0 : Skin * skinCost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
