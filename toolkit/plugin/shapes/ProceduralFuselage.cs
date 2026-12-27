// A fuselage section whose size and outline are set in the editor. Rebuilds its mesh from the sliders, keeps attached parts on its surface, and tells
// Ferram Aerospace (or KSP's own drag system) about the new shape. Finds Ferram by message only, so the mod still loads without it.
// Build: see the toolkit README.
using System.Collections;
using System.Reflection;
using KerbachEngineering.Shapes;
using UnityEngine;

[assembly: AssemblyTitle("KerbachShapes")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    public class KerbachProceduralFuselage : PartModule, IPartMassModifier, IPartCostModifier
    {
        const string Group = "kerbachShape", GroupTitle = "Shape";

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Length", guiFormat = "F3", guiUnits = "m", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatEdit(scene = UI_Scene.Editor, minValue = .1f, maxValue = 15f, incrementLarge = .625f, incrementSmall = .125f, incrementSlide = .005f, sigFigs = 3, unit = "m")]
        public float length = 1.875f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Front width", guiFormat = "F3", guiUnits = "m", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatEdit(scene = UI_Scene.Editor, minValue = .1f, maxValue = 10f, incrementLarge = .625f, incrementSmall = .125f, incrementSlide = .005f, sigFigs = 3, unit = "m")]
        public float frontWidth = 1.25f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Front height", guiFormat = "F3", guiUnits = "m", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatEdit(scene = UI_Scene.Editor, minValue = .1f, maxValue = 10f, incrementLarge = .625f, incrementSmall = .125f, incrementSlide = .005f, sigFigs = 3, unit = "m")]
        public float frontHeight = 1.25f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Front roundness", guiFormat = "F0", guiUnits = "%", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatRange(scene = UI_Scene.Editor, minValue = 0f, maxValue = 100f, stepIncrement = 5f)]
        public float frontRoundness = 100f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Rear width", guiFormat = "F3", guiUnits = "m", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatEdit(scene = UI_Scene.Editor, minValue = .1f, maxValue = 10f, incrementLarge = .625f, incrementSmall = .125f, incrementSlide = .005f, sigFigs = 3, unit = "m")]
        public float rearWidth = 1.25f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Rear height", guiFormat = "F3", guiUnits = "m", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatEdit(scene = UI_Scene.Editor, minValue = .1f, maxValue = 10f, incrementLarge = .625f, incrementSmall = .125f, incrementSlide = .005f, sigFigs = 3, unit = "m")]
        public float rearHeight = 1.25f;

        [KSPField(isPersistant = true, guiActiveEditor = true, guiName = "Rear roundness", guiFormat = "F0", guiUnits = "%", groupName = Group, groupDisplayName = GroupTitle),
         UI_FloatRange(scene = UI_Scene.Editor, minValue = 0f, maxValue = 100f, stepIncrement = 5f)]
        public float rearRoundness = 100f;

        // the outline of each end as drawn in the profile window (Outline.ToString); empty = a box rounded by the slider
        [KSPField(isPersistant = true)] public string frontProfile = "";
        [KSPField(isPersistant = true)] public string rearProfile = "";

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // set in the .cfg
        [KSPField] public float skinMass = .0135f;          // t per m2 of skin, frames and stringers included
        [KSPField] public float skinCost = 45f;             // funds per m2 of skin

        static readonly string[] Sliders = { "length", "frontWidth", "frontHeight", "frontRoundness", "rearWidth", "rearHeight", "rearRoundness" };

        Outline front, rear;
        Mesh skinMesh, endsMesh, hullMesh;
        SectionSize built;                                  // what the meshes show now
        bool isBuilt;
        float skinArea;                                     // 0 until measured
        float settleTime;
        bool settling;

        SectionSize Wanted
        {
            get
            {
                if (front == null) front = Outline.Parse(frontProfile) ?? Outline.Box(frontRoundness / 100);
                if (rear == null) rear = Outline.Parse(rearProfile) ?? Outline.Box(rearRoundness / 100);
                return new SectionSize { length = length, frontWidth = frontWidth, frontHeight = frontHeight, front = front.Clone(),
                                         rearWidth = rearWidth, rearHeight = rearHeight, rear = rear.Clone() };
            }
        }

        public override void OnStart(StartState state)
        {
            foreach (string name in Sliders)
            {
                UI_Control control = Fields[name].uiControlEditor;
                control.onFieldChanged = OnSlider;
                control.onSymmetryFieldChanged = OnSlider;
            }
            Rebuild();
            if (HighLogic.LoadedSceneIsFlight) StartCoroutine(DragCube());
        }

        void OnDestroy()
        {
            ProfileEditor.Close(this);
            Destroy(skinMesh); Destroy(endsMesh); Destroy(hullMesh);
        }

        void OnSlider(BaseField field, object before)
        {
            if (!isBuilt) return;
            // the roundness slider rounds every corner of that end's outline alike
            if (field.name == "frontRoundness") { front.RoundAll(frontRoundness / 100); frontProfile = front.ToString(); }
            if (field.name == "rearRoundness") { rear.RoundAll(rearRoundness / 100); rearProfile = rear.ToString(); }
            Changed();
        }

        void Changed()
        {
            SectionSize old = built, now = Wanted;
            MoveAttached(old, now);
            Rebuild();
            settleTime = .3f;                               // wait until the slider rests: measuring the shape for the drag is slow
            if (!settling) StartCoroutine(Settle());
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Draw front profile", groupName = Group, groupDisplayName = GroupTitle)]
        public void DrawFront() { ProfileEditor.Open(this, true); }

        [KSPEvent(guiActiveEditor = true, guiName = "Draw rear profile", groupName = Group, groupDisplayName = GroupTitle)]
        public void DrawRear() { ProfileEditor.Open(this, false); }

        void OnGUI() { ProfileEditor.Draw(this); }

        public Outline GetOutline(bool atFront) { SectionSize size = Wanted; return atFront ? size.front : size.rear; }
        public Vector2 EndSize(bool atFront) { return atFront ? new Vector2(frontWidth, frontHeight) : new Vector2(rearWidth, rearHeight); }

        /// <summary>A new outline for one end, from the profile window; the part's copies in symmetry follow.</summary>
        public void SetOutline(bool atFront, Outline outline, bool copies = true)
        {
            if (atFront) { front = outline.Clone(); frontProfile = outline.ToString(); }
            else { rear = outline.Clone(); rearProfile = outline.ToString(); }
            if (isBuilt) Changed();
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachProceduralFuselage>();
                if (module != null) module.SetOutline(atFront, outline, false);
            }
        }

        void Rebuild()
        {
            Body body = Wanted.Build();
            skinArea = body.skinArea;
            Show("Skin", body.skin, ref skinMesh);
            Show("Ends", body.ends, ref endsMesh);

            Transform hull = part.FindModelTransform("Hull");
            MeshCollider collider = hull == null ? null : hull.GetComponent<MeshCollider>();
            if (collider != null)
            {
                if (hullMesh == null) hullMesh = new Mesh { name = "KerbachHull" };
                hullMesh.Clear();
                hullMesh.SetVertices(body.hull.vertices);
                hullMesh.SetTriangles(body.hull.triangles, 0);
                hullMesh.RecalculateBounds();
                collider.sharedMesh = null;
                collider.convex = true;
                collider.sharedMesh = hullMesh;
            }

            SetNode(part.FindAttachNode("top"), new Vector3(0, length / 2, 0), Mathf.Min(frontWidth, frontHeight));
            SetNode(part.FindAttachNode("bottom"), new Vector3(0, -length / 2, 0), Mathf.Min(rearWidth, rearHeight));
            if (part.srfAttachNode != null)
                part.srfAttachNode.position = part.srfAttachNode.originalPosition = Wanted.Belly;
            part.CoMOffset = body.skinCentre;
            weightText = Mass.ToString("F3") + " t";
            part.UpdateMass();
            built = Wanted;
            isBuilt = true;
        }

        void Show(string name, MeshData data, ref Mesh mesh)
        {
            Transform t = part.FindModelTransform(name);
            MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>();
            if (filter == null) { Debug.LogError("[KerbachShapes] " + part.name + " has no mesh called " + name); return; }
            if (mesh == null) mesh = new Mesh { name = "Kerbach" + name };          // one per part: the model's own mesh is shared by all copies
            mesh.Clear();
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTangents(data.tangents);
            mesh.SetUVs(0, data.uv);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        static void SetNode(AttachNode node, Vector3 position, float diameter)
        {
            if (node == null) return;
            node.position = node.originalPosition = position;
            node.size = Mathf.Clamp(Mathf.RoundToInt(diameter / 1.25f), 0, 4);
        }

        // parts on the ends follow the ends, parts on the skin keep their share of the length and their side
        void MoveAttached(SectionSize old, SectionSize now)
        {
            float half = (now.length - old.length) / 2;
            foreach (AttachNode node in part.attachNodes)
                if (node.id == "top") Push(node.attachedPart, new Vector3(0, half, 0));
                else if (node.id == "bottom") Push(node.attachedPart, new Vector3(0, -half, 0));
            if (part.srfAttachNode != null && part.parent != null && part.srfAttachNode.attachedPart == part.parent)
                Push(part.parent, now.Belly - old.Belly);
            foreach (Part child in part.children)
            {
                if (part.attachNodes.Exists(n => n.attachedPart == child)) continue;       // on one of the ends: moved above
                AttachNode node = child.FindAttachNodeByPart(part) ?? child.srfAttachNode;
                if (node == null) continue;
                Vector3 at = part.transform.InverseTransformPoint(child.transform.TransformPoint(node.position));
                Push(child, old.Move(at, now) - at);
            }
        }

        void Push(Part other, Vector3 move)
        {
            if (other == null) return;
            Vector3 world = part.transform.TransformVector(move);
            if (other == part.parent) part.transform.position -= world;            // the parent stays, this part and everything on it moves
            else if (other.parent == part) other.transform.position += world;
        }

        // once the slider rests: tell Ferram Aerospace to measure the shape again, and everything that listens that the craft changed
        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0)
            {
                settleTime -= Time.unscaledDeltaTime;
                yield return null;
            }
            settling = false;
            if (EditorLogic.RootPart != null)
                part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            if (EditorLogic.fetch != null) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        // KSP's own drag and floating work from a "drag cube", made from the model as it was when the game loaded: make it again for this shape.
        // Not needed in the editor. Ferram Aerospace measures the meshes by itself when a flight starts, after this module has built them.
        IEnumerator DragCube()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }

        float SkinArea { get { return skinArea > 0 ? skinArea : skinArea = Wanted.Build().skinArea; } }
        float Mass { get { return SkinArea * skinMass; } }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return SkinArea * skinCost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
