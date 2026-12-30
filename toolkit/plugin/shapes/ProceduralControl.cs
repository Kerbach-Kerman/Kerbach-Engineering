// A control surface for the procedural wing that fits itself: put anywhere on the wing, it goes to the trailing edge there, takes the wing's own airfoil
// from its hinge back, and has the wing leave it the room. When the wing changes it is fitted again, as a share of the wing or in its own size.
// Its shape is in ControlBuilder.cs, its window in ControlEditor.cs. It is moved in flight by Ferram Aerospace's control surface module or by KSP's own.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachProceduralControl : PartModule, IPartMassModifier, IPartCostModifier, ITorqueProvider
    {
        const string Group = "kerbachShape", GroupTitle = "Shape";
        public const float LeastDepth = .04f, MostDepth = .65f, LeastLength = .1f;

        [KSPField(isPersistant = true)] public bool onWing;                 // fitted into a procedural wing
        [KSPField(isPersistant = true)] public float from = .5f, to = .9f;  // shares of the wing's span
        [KSPField(isPersistant = true)] public float inner = .75f, outer = .75f;    // shares of the chord where the wing ends in front of it, at from and at to
        [KSPField(isPersistant = true)] public bool grows = true;           // with the wing; off: it keeps its own size
        [KSPField(isPersistant = true)] public float length, innerDepth, outerDepth;        // that size, metres
        [KSPField(isPersistant = true)] public float travel = 20;           // degrees either way
        // the wing it was fitted to last, so that it keeps its shape without one
        [KSPField(isPersistant = true)] public float wingSpan = 3;
        [KSPField(isPersistant = true)] public string wingRibs = "";
        [KSPField(isPersistant = true)] public bool wingSmooth;
        [KSPField(isPersistant = true)] public bool flipped;                // on a wing that KSP turned inside out for the other side

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // set in the .cfg
        [KSPField] public float skinMass = .0135f, skinCost = 45f;          // as the wing's

        ControlBody body;
        // where on the craft the part is, for a camouflage that runs on from part to part (SkinPaint.cs)
        [KSPField(isPersistant = true)] public string paintPlace = "";
        SkinPaint camouflage;
        SkinPaint Camouflage { get { return camouflage ?? (camouflage = new SkinPaint(part, true)); } }

        Mesh skinMesh, endsMesh;
        readonly List<MeshCollider> colliders = new List<MeshCollider>();
        readonly List<Mesh> hullMeshes = new List<Mesh>();
        float settleTime;
        bool settling, leads;

        public WingNotch Notch { get { return new WingNotch { from = from, to = to, hinge = inner, outer = outer }; } }
        public ControlBody Body { get { return body; } }
        public string WeightText { get { return weightText; } }

        /// <summary>The wing it is fitted into, or null.</summary>
        public KerbachProceduralWing Wing { get { return onWing ? Under : null; } }
        KerbachProceduralWing Under
        {
            get
            {
                var wing = part == null || part.parent == null ? null : part.parent.Modules.GetModule<KerbachProceduralWing>();
                return wing != null && wing.IsShown ? wing : null;
            }
        }

        public override void OnStart(StartState state)
        {
            Rebuild();
            Set(travel);
            SameWay();
            StartCoroutine(Started());
            if (HighLogic.LoadedSceneIsEditor) GameEvents.onEditorPartEvent.Add(Moved);
        }

        IEnumerator Started()
        {
            yield return null;
            yield return null;
            TellFerram(true);
            if (!HighLogic.LoadedSceneIsFlight) yield break;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }

        void OnDestroy()
        {
            GameEvents.onEditorPartEvent.Remove(Moved);
            ControlEditor.Lost(this);
            if (camouflage != null) camouflage.Destroy();
            Destroy(skinMesh); Destroy(endsMesh);
            foreach (Mesh mesh in hullMeshes) Destroy(mesh);
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Shape...", groupName = Group, groupDisplayName = GroupTitle)]
        public void EditShape() { ControlEditor.Open(this); }

        // Deployed as a flap: KSP turns one of a mirrored pair the other way (mirrorDeploy), which is right for its own surfaces, half a turn apart. Ours stand
        // the same way up on both sides, so there the pair would open one up, one down. partDeployInvert, which KSP saves but shows no button for, undoes it.
        void SameWay()
        {
            var own = part.Modules.GetModule<ModuleControlSurface>();
            if (own != null) own.partDeployInvert = own.mirrorDeploy;
        }

        void LateUpdate() { if (HighLogic.LoadedSceneIsEditor) SameWay(); if (body != null) Camouflage.Tend(!settling, asked => asked, ref paintPlace); }        // KSP sets mirrorDeploy again and again there

        // ---- on and off the wing

        void Update()
        {
            if (!HighLogic.LoadedSceneIsEditor || body == null) return;
            if (part.parent == null) { onWing = false; return; }            // in the hand: it keeps its shape until it is put down
            KerbachProceduralWing wing = Under;
            if (wing == null) { if (part.parent.Modules.GetModule<KerbachProceduralWing>() == null) onWing = false; return; }
            if (!onWing) { Land(wing); return; }
            // KSP turns and moves copies of the wing as it likes; while its own move and rotate tools are out, they have the say
            if (EditorLogic.fetch == null || EditorLogic.fetch.EditorConstructionMode != ConstructionMode.Place) return;
            Vector3 at; Quaternion turn;
            Pose(wing, out at, out turn);
            if (IsFlipped(wing) != flipped || !Fits(wing) || (part.transform.position - at).sqrMagnitude > 1e-6f || Quaternion.Angle(part.transform.rotation, turn) > .1f) Refit();
        }

        // put on a wing: it goes to the trailing edge at that place, with the length and depth it had
        void Land(KerbachProceduralWing wing)
        {
            KerbachProceduralControl twin = null;
            foreach (Part other in part.symmetryCounterparts)
            {
                var module = other == null ? null : other.Modules.GetModule<KerbachProceduralControl>();
                if (module != null && module.onWing && other.parent != part.parent) twin = module;
            }
            if (twin != null) Take(twin);
            else
            {
                float middle = wing.Frame.InverseTransformPoint(part.transform.position).x / wing.span, half = grows || length <= 0 ? (to - from) / 2 : length / wing.span / 2;
                float least, most;
                Room(wing, middle, out least, out most);
                half = Mathf.Clamp(half, .001f, .5f);
                middle = Mathf.Clamp(middle, Mathf.Min(least + half, (least + most) / 2), Mathf.Max(most - half, (least + most) / 2));
                from = middle - half; to = middle + half;
                Limit(wing.Shape, least, most);
                if (grows || length <= 0) Remember(wing.Shape); else Follow(wing.Shape);
            }
            onWing = true;
            wing.MakeRoom();
            Refit();
            Wait(false);
        }

        /// <summary>The stretch of the trailing edge that the wing's other control surfaces leave free round this place, in shares of the span.</summary>
        public void Room(KerbachProceduralWing wing, float middle, out float least, out float most)
        {
            least = 0; most = 1;
            foreach (KerbachProceduralControl other in wing.Controls())
            {
                if (other == this) continue;
                if ((other.from + other.to) / 2 <= middle) least = Mathf.Max(least, other.to); else most = Mathf.Min(most, other.from);
            }
            if (most < least) most = least;
        }

        void Limit(WingShape wing, float least, float most)
        {
            float room = Mathf.Min(LeastLength / wing.span, 1);
            from = Mathf.Clamp(from, least, Mathf.Max(least, most - room)); to = Mathf.Clamp(to, Mathf.Min(1, from + room), Mathf.Max(Mathf.Min(1, from + room), most));
            if (to - from < .0005f) from = Mathf.Max(0, to - Mathf.Max(.0005f, room));
            inner = Mathf.Clamp(inner, 1 - MostDepth, 1 - LeastDepth); outer = Mathf.Clamp(outer, 1 - MostDepth, 1 - LeastDepth);
            from = Whole(from); to = Whole(to); inner = Whole(inner); outer = Whole(outer);
        }

        static float Whole(float share) { return Mathf.Round(share * 1e5f) / 1e5f; }       // as it is written into the craft file

        // its size in metres, for when it is to keep that
        void Remember(WingShape wing)
        {
            length = (to - from) * wing.span;
            innerDepth = (1 - inner) * wing.Rib(from).chord; outerDepth = (1 - outer) * wing.Rib(to).chord;
        }

        /// <summary>The wing is about to take this shape: works out where this surface will be on it.</summary>
        internal void Follow(WingShape wing)
        {
            if (grows || length <= 0) { Remember(wing); return; }
            float middle = (from + to) / 2, half = Mathf.Min(.5f, length / wing.span / 2), least, most;
            Room(Under, middle, out least, out most);
            from = Mathf.Clamp(middle - half, 0, 1 - 2 * half); to = from + 2 * half;
            Limit(wing, least, most);
            inner = 1 - innerDepth / wing.Rib(from).chord; outer = 1 - outerDepth / wing.Rib(to).chord;
            Limit(wing, least, most);
        }

        bool Fits(KerbachProceduralWing wing) { return wingSpan == wing.span && wingSmooth == wing.smooth && wingRibs == wing.ribs; }

        static bool IsFlipped(KerbachProceduralWing wing)
        {
            Transform f = wing.Frame;
            return Vector3.Dot(Vector3.Cross(f.TransformVector(Vector3.right), f.TransformVector(Vector3.up)), f.TransformVector(Vector3.forward)) < 0;
        }

        void Pose(KerbachProceduralWing wing, out Vector3 at, out Quaternion turn)
        {
            Transform frame = wing.Frame;
            at = frame.TransformPoint(body.origin);
            turn = Quaternion.LookRotation(frame.TransformVector(body.z), frame.TransformVector(body.y));
        }

        /// <summary>Takes the shape of the wing as it is now, and its place on it.</summary>
        internal void Refit()
        {
            KerbachProceduralWing wing = Wing;
            if (wing == null) return;
            bool turned = IsFlipped(wing) != flipped, same = Fits(wing) && !turned;
            flipped ^= turned;
            wingSpan = wing.span; wingRibs = wing.ribs; wingSmooth = wing.smooth;
            Rebuild();
            Vector3 at; Quaternion turn;
            Pose(wing, out at, out turn);
            part.transform.position = at; part.transform.rotation = turn;
            part.attPos0 = part.transform.localPosition; part.attRotation0 = part.transform.localRotation;
            if (!same) Wait(false);
        }

        // KSP's own move tool slides it along the wing; its rotate tool does nothing to it
        void Moved(ConstructionEventType what, Part which)
        {
            if (which != part || what != ConstructionEventType.PartOffset && what != ConstructionEventType.PartRotated) return;
            KerbachProceduralWing wing = Wing;
            if (wing == null || body == null) return;
            if (what == ConstructionEventType.PartOffset) Slide((wing.Frame.InverseTransformPoint(part.transform.position).x - body.origin.x) / wing.span);
            // KSP's own move tool keeps the step for this one
            UndoStep.Joined = true;
            try { Edited(); } finally { UndoStep.Joined = false; }
        }

        // ---- for the window

        /// <summary>Along the wing by this share of its span, as far as there is room.</summary>
        public void Slide(float by)
        {
            float least, most;
            Room(Wing, (from + to) / 2, out least, out most);
            by = Mathf.Clamp(by, Mathf.Min(0, least - from), Mathf.Max(0, most - to));
            from += by; to += by;
        }

        UndoStep undoStep;
        /// <summary>Keeps the craft for Ctrl+Z when the window changes something.</summary>
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        /// <summary>After the window changed something: fitted again, and its copies on the other wings follow.</summary>
        public void Edited()
        {
            Undo.Begin();
            KerbachProceduralWing wing = Wing;
            if (wing != null)
            {
                float least, most;
                Room(wing, (from + to) / 2, out least, out most);
                Limit(wing.Shape, least, most);
                Remember(wing.Shape);
                wing.MakeRoom();
                Refit();
            }
            Wait(true);
            foreach (Part other in part.symmetryCounterparts)
            {
                var twin = other == null ? null : other.Modules.GetModule<KerbachProceduralControl>();
                if (twin == null) continue;
                if (other.parent == part.parent) { twin.travel = travel; twin.grows = grows; twin.Set(travel); continue; }       // both on one wing: each has its own place
                twin.Take(this);
                KerbachProceduralWing its = twin.Wing;
                if (its != null) { its.MakeRoom(); twin.Refit(); }
                twin.Wait(false);
            }
        }

        void Take(KerbachProceduralControl twin)
        {
            from = twin.from; to = twin.to; inner = twin.inner; outer = twin.outer; grows = twin.grows; travel = twin.travel;
            length = twin.length; innerDepth = twin.innerDepth; outerDepth = twin.outerDepth;
            Set(travel);
        }

        // ---- what it does in flight: read from and written to whichever module moves it

        /// <summary>0 pitch, 1 yaw, 2 roll.</summary>
        public bool Steers(int axis)
        {
            PartModule ferram = KerbachProceduralWing.Ferram(part);
            if (ferram != null) return Mathf.Abs((float)(Field(ferram, FerramAxes[axis]) ?? 0f)) > .1f;
            var own = part.Modules.GetModule<ModuleControlSurface>();
            return own != null && !(axis == 0 ? own.ignorePitch : axis == 1 ? own.ignoreYaw : own.ignoreRoll);
        }

        public bool IsFlap { get { PartModule ferram = KerbachProceduralWing.Ferram(part); return ferram != null && (bool)(Field(ferram, "isFlap") ?? false); } }
        public bool HasFerram { get { return KerbachProceduralWing.Ferram(part) != null; } }

        static readonly string[] FerramAxes = { "pitchaxis", "yawaxis", "rollaxis" };

        static object Field(PartModule module, string name) { FieldInfo info = module.GetType().GetField(name); return info == null ? null : info.GetValue(module); }

        public void Steer(int axis, bool on)
        {
            foreach (Part one in All())
            {
                PartModule ferram = KerbachProceduralWing.Ferram(one);
                if (ferram != null) { KerbachProceduralWing.Set(ferram, FerramAxes[axis], on ? 100f : 0f); continue; }
                var own = one.Modules.GetModule<ModuleControlSurface>();
                if (own == null) continue;
                if (axis == 0) own.ignorePitch = !on; else if (axis == 1) own.ignoreYaw = !on; else own.ignoreRoll = !on;
            }
            Wait(true);
        }

        public void Flap(bool on)
        {
            foreach (Part one in All())
            {
                PartModule ferram = KerbachProceduralWing.Ferram(one);
                if (ferram == null) continue;
                KerbachProceduralWing.Set(ferram, "isFlap", on);
                KerbachProceduralWing.Set(ferram, "flapDeflectionLevel", on ? 2 : 0);
            }
            Wait(true);
        }

        public float Travel
        {
            get { PartModule ferram = KerbachProceduralWing.Ferram(part); return ferram == null ? travel : (float)(Field(ferram, "maxdeflect") ?? travel); }
            set
            {
                foreach (Part one in All())
                {
                    one.Modules.GetModule<KerbachProceduralControl>().Set(value);
                    PartModule ferram = KerbachProceduralWing.Ferram(one);
                    if (ferram != null) KerbachProceduralWing.Set(ferram, "maxdeflect", value);
                }
                Wait(true);
            }
        }

        List<Part> All()
        {
            var all = new List<Part> { part };
            foreach (Part other in part.symmetryCounterparts) if (other != null && other.Modules.GetModule<KerbachProceduralControl>() != null) all.Add(other);
            return all;
        }

        void Set(float degrees)
        {
            travel = degrees;
            var own = part.Modules.GetModule<ModuleControlSurface>();
            if (own == null) return;
            own.ctrlSurfaceRange = degrees;
            own.authorityLimiterUI = degrees * own.authorityLimiter / 100;
        }

        // SAS steers harder the less the parts say they can turn the craft, up to ten times. KSP's module gives the torque of "turned the positive way", which
        // adds up over its own mirrored pairs, half a turn apart; ours stand the same way up on both sides, so left and right cancelled out, SAS took the craft
        // for one without ailerons and rocked it. SAS adds up what all modules say: this one says what is missing from KSP's number to the true one.
        public void GetPotentialTorque(out Vector3 pos, out Vector3 neg)
        {
            pos = neg = Vector3.zero;
            var own = part.Modules.GetModule<ModuleControlSurface>();           // none with Ferram, which has its own
            if (own == null || !HighLogic.LoadedSceneIsFlight || vessel == null || part.Rigidbody == null) return;
            Vector3 theirPos, theirNeg;
            own.GetPotentialTorque(out theirPos, out theirNeg);
            Vector3 centre = vessel.CurrentCoM;
            Transform frame = vessel.ReferenceTransform, t = part.partTransform;
            // as in ModuleControlSurface.FixedCtrlSurfaceUpdate: the further out, the more of its travel a surface uses for the same roll
            Vector3 inward = t.InverseTransformPoint(centre); inward.y = 0;
            float across = Mathf.Abs(Vector3.Dot(inward.normalized, t.InverseTransformDirection(frame.up)));
            var share = new Vector3(own.ignorePitch ? 0 : Mathf.Abs(Vector3.Dot(frame.right, t.right)), own.ignoreRoll ? 0 : Mathf.Clamp01(Mathf.Abs(inward.x) * (1 - across) / 2),
                own.ignoreYaw ? 0 : Mathf.Abs(Vector3.Dot(frame.forward, t.right)));
            Vector3 mine = ControlBuilder.Authority(frame.InverseTransformDirection(t.TransformPoint(part.CoLOffset) - centre),
                frame.InverseTransformDirection(own.GetPotentialLift(true)), frame.InverseTransformDirection(own.GetPotentialLift(false)), share);
            pos = mine - theirPos; neg = mine - theirNeg;
        }

        // ---- the part itself

        void Rebuild()
        {
            var wing = new WingShape { span = wingSpan, smooth = wingSmooth };
            foreach (string text in wingRibs.Split(';')) { WingStation rib = WingStation.Parse(text); if (rib != null) wing.stations.Add(rib); }
            if (wing.stations.Count < 2) wing.stations = KerbachProceduralWing.Plain();
            body = ControlBuilder.Build(wing.Ready(), Notch, flipped);
            KerbachProceduralWing.Show(part, "Skin", body.skin, ref skinMesh);
            KerbachProceduralWing.Show(part, "Ends", body.ends, ref endsMesh);
            Camouflage.Begin(); Camouflage.AddSkin(skinMesh, body.skin); Camouflage.Done();
            KerbachProceduralWing.Collide(part, body.hulls, colliders, hullMeshes);
            part.CoMOffset = body.skinCentre;
            part.CoLOffset = part.CoPOffset = new Vector3(body.middle.x, body.middle.y / 2, body.middle.z / 2);
            part.breakingForce = part.breakingTorque = Mathf.Max(100, 150 * body.area);
            var own = part.Modules.GetModule<ModuleControlSurface>();
            if (own != null) own.deflectionLiftCoeff = body.area / 3.52f;
            TellFerram(false);
            weightText = Mass.ToString("F3") + " t";
            part.UpdateMass();
            Undo.Remember();
        }

        void TellFerram(bool workOut)
        {
            PartModule ferram = KerbachProceduralWing.Ferram(part);
            if (ferram == null || body == null) return;
            foreach (string name in new[] { "b_2", "b_2_actual" }) KerbachProceduralWing.Set(ferram, name, (double)body.length);
            foreach (string name in new[] { "MAC", "MAC_actual" }) KerbachProceduralWing.Set(ferram, name, (double)body.Depth);
            if (workOut) KerbachProceduralWing.Call(ferram, "StartInitialization");
        }

        void Wait(bool lead)
        {
            settleTime = .3f; leads |= lead;
            if (!settling && isActiveAndEnabled) StartCoroutine(Settle());
        }

        // once the hand rests, as in ProceduralWing.cs
        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || leads && Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }
            settling = false;
            if (EditorLogic.RootPart != null)
            {
                TellFerram(true);
                part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            }
            bool lead = leads;
            leads = false;
            if (!lead || EditorLogic.fetch == null) yield break;
            Undo.End();                                                         // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        float Mass { get { return body == null ? part.partInfo == null ? 0 : part.partInfo.partPrefab.mass : body.skinArea * skinMass; } }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return body == null ? 0 : Mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return body == null ? 0 : body.skinArea * skinCost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
