// A fuselage section whose size and outline are set in the editor. Rebuilds its mesh from the sliders, keeps attached parts on its surface, and tells
// Ferram Aerospace (or KSP's own drag system) about the new shape. Finds Ferram by message only, so the mod still loads without it.
// Build: see the toolkit README.
using System.Collections;
using System.Collections.Generic;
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

        [KSPField(isPersistant = true)]
        public float length = 1.875f;                       // these are set in the shape window (ProfileEditor)

        [KSPField(isPersistant = true)]
        public float frontWidth = 1.25f;

        [KSPField(isPersistant = true)]
        public float frontHeight = 1.25f;

        [KSPField(isPersistant = true)]
        public float frontRoundness = 100f;

        [KSPField(isPersistant = true)]
        public float rearWidth = 1.25f;

        [KSPField(isPersistant = true)]
        public float rearHeight = 1.25f;

        [KSPField(isPersistant = true)]
        public float rearRoundness = 100f;

        // the outline of each end as drawn in the profile window (Outline.ToString); empty = a box rounded by the slider
        [KSPField(isPersistant = true)] public string frontProfile = "";
        [KSPField(isPersistant = true)] public string rearProfile = "";

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // set in the .cfg
        [KSPField] public float skinMass = .0135f;          // t per m2 of skin, frames and stringers included
        [KSPField] public float skinCost = 45f;             // funds per m2 of skin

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
            Rebuild();
            if (HighLogic.LoadedSceneIsFlight) StartCoroutine(DragCube());
        }

        void OnDestroy()
        {
            ProfileEditor.Close(this);
            Destroy(skinMesh); Destroy(endsMesh); Destroy(hullMesh);
        }

        void Changed()
        {
            SectionSize old = built, now = Wanted;
            MoveAttached(old, now);
            Rebuild();
            settleTime = .3f;                               // wait until the slider rests: measuring the shape for the drag is slow
            if (!settling) StartCoroutine(Settle());
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Shape...", groupName = Group, groupDisplayName = GroupTitle)]
        public void EditShape() { ProfileEditor.Open(this); }

        void OnGUI() { ProfileEditor.Draw(this); }

        public Vector2 EndSize(bool atFront) { return atFront ? new Vector2(frontWidth, frontHeight) : new Vector2(rearWidth, rearHeight); }
        public string WeightText { get { return weightText; } }
        public Outline GetOutline(bool atFront) { SectionSize size = Wanted; return atFront ? size.front : size.rear; }

        /// <summary>A new outline for one end, from the shape window.</summary>
        public void SetOutline(bool atFront, Outline outline)
        {
            if (atFront) { front = outline.Clone(); frontProfile = outline.ToString(); }
            else { rear = outline.Clone(); rearProfile = outline.ToString(); }
            Edited();
        }

        /// <summary>After the shape window changed a size or an outline: rebuild, and the part's copies in symmetry follow.</summary>
        public void Edited(bool copies = true)
        {
            length = Mathf.Clamp(length, .1f, 30); frontWidth = Mathf.Clamp(frontWidth, .05f, 15); frontHeight = Mathf.Clamp(frontHeight, .05f, 15);
            rearWidth = Mathf.Clamp(rearWidth, .05f, 15); rearHeight = Mathf.Clamp(rearHeight, .05f, 15);
            if (isBuilt) Changed();
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachProceduralFuselage>();
                if (module == null) continue;
                module.length = length; module.frontWidth = frontWidth; module.frontHeight = frontHeight; module.rearWidth = rearWidth; module.rearHeight = rearHeight;
                module.frontProfile = frontProfile; module.rearProfile = rearProfile; module.front = null; module.rear = null;
                module.Edited(false);
            }
        }

        /// <summary>Gives one end the outline and size of the part attached there, read from that part's skin where the two meet.
        /// Returns what to tell the player.</summary>
        public string Match(bool atFront)
        {
            AttachNode node = part.FindAttachNode(atFront ? "top" : "bottom");
            Part other = node == null ? null : node.attachedPart;
            if (other == null) return "Nothing is attached to this end.";
            float plane = atFront ? length / 2 : -length / 2, side = atFront ? 1 : -1;
            Matrix4x4 toMe = part.transform.worldToLocalMatrix;
            Outline found = null; float width = 0, height = 0;
            // the other part's skin within a slice beyond the joint; a thicker slice if the first holds too little
            for (float slice = .12f; found == null && slice < 1.1f; slice *= 2)
            {
                var cloud = new List<Vector2>();
                foreach (MeshFilter filter in other.GetComponentsInChildren<MeshFilter>(false))
                {
                    Mesh mesh = filter.sharedMesh;
                    Renderer renderer = filter.GetComponent<Renderer>();
                    if (mesh == null || !mesh.isReadable || renderer == null || !renderer.enabled) continue;
                    if (filter.GetComponentInParent<Part>() != other) continue;                 // a part attached to it in turn
                    Matrix4x4 m = toMe * filter.transform.localToWorldMatrix;
                    foreach (Vector3 vertex in mesh.vertices)
                    {
                        Vector3 p = m.MultiplyPoint3x4(vertex);
                        float beyond = (p.y - plane) * side;
                        if (beyond > -.03f && beyond < slice) cloud.Add(new Vector2(p.x, p.z));
                    }
                }
                if (cloud.Count >= 6) found = Outline.Fit(cloud, out width, out height);
            }
            if (found == null) return "Could not read the shape of " + other.partInfo.title + ".";
            if (atFront) { frontWidth = width; frontHeight = height; } else { rearWidth = width; rearHeight = height; }
            SetOutline(atFront, found);
            return "Matched " + other.partInfo.title + ": " + width.ToString("0.###") + " m wide, " + height.ToString("0.###") + " m high.";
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
