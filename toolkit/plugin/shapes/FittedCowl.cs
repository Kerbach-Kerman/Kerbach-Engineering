// Lets an engine's cowling end in the shape of the part behind it (a cockpit's firewall, a procedural fuselage) instead of a circle.
// A button in the editor reads that part's outline and bends the cowling and its collision shapes; the outline is saved with the craft.
// The attachment node never moves, and without the button the cowling is as it was built. The bending itself is in CowlFit.cs.
using System.Collections;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    static class Neighbour
    {
        /// <summary>The faces of all meshes a part shows, three corners each, moved by a matrix from world space.</summary>
        public static List<Vector3> Triangles(Part from, Part other, Matrix4x4 fromWorld)
        {
            var triangles = new List<Vector3>();
            foreach (MeshFilter filter in other.GetComponentsInChildren<MeshFilter>(false))
            {
                Mesh mesh = filter.sharedMesh;
                Renderer renderer = filter.GetComponent<Renderer>();
                if (mesh == null || !mesh.isReadable || renderer == null || !renderer.enabled) continue;
                if (filter.GetComponentInParent<Part>() != other) continue;                 // a part attached to it in turn
                Matrix4x4 m = fromWorld * filter.transform.localToWorldMatrix;
                Vector3[] vertices = mesh.vertices;
                foreach (int index in mesh.triangles) triangles.Add(m.MultiplyPoint3x4(vertices[index]));
            }
            return triangles;
        }
    }

    public class KerbachFittedCowl : PartModule
    {
        // set in the .cfg
        [KSPField] public string cowl = "Cowl";                     // the mesh that bends
        [KSPField] public string hulls = "CowlHull1,CowlHull2";     // its collision shapes
        [KSPField] public string node = "bottom";                   // the attachment node at its flat end
        [KSPField] public Vector3 joint = Vector3.zero;             // where that node is
        [KSPField] public Vector3 belly = new Vector3(0, 0, -1);
        [KSPField] public float sides = .85f;                       // m from the joint to where the change begins: the sides and top
        [KSPField] public float under = 1.6f;                       // and the belly
        [KSPField] public float chin = 1;                           // 1 = the belly slopes evenly, 3 = most of its depth comes early

        [KSPField(isPersistant = true)] public string outline = ""; // Radii.ToString of the part it was matched to; empty = round, as built

        readonly List<Mesh> made = new List<Mesh>();
        CowlFit fit;

        public override void OnStart(StartState state)
        {
            if (outline != "") Rebuild();
            Buttons();
            if (HighLogic.LoadedSceneIsFlight && outline != "") StartCoroutine(DragCube());
            if (HighLogic.LoadedSceneIsEditor) GameEvents.onEditorVariantApplied.Add(OnVariant);
        }

        void OnDestroy()
        {
            GameEvents.onEditorVariantApplied.Remove(OnVariant);
            foreach (Mesh mesh in made) Destroy(mesh);
        }

        void OnVariant(Part changed, PartVariant variant) { if (changed == part) Buttons(); }

        bool Shown { get { Transform t = part.FindModelTransform(cowl); return t != null && t.gameObject.activeSelf; } }

        void Buttons()
        {
            bool shown = Shown;
            Events["MatchCowl"].guiActiveEditor = shown;
            Events["RoundCowl"].guiActiveEditor = shown && outline != "";
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Match cowl to the part behind")]
        public void MatchCowl()
        {
            AttachNode end = part.FindAttachNode(node);
            Part other = end == null ? null : end.attachedPart;
            Transform mine = part.FindModelTransform(cowl), original = Original(cowl);
            if (other == null) { Tell("Attach a cockpit or fuselage behind the engine first."); return; }
            if (mine == null || original == null) return;
            // from the world to the engine as it was loaded: whatever has scaled this copy is taken out again
            Matrix4x4 toMe = ToPart(original) * mine.worldToLocalMatrix;
            List<Vector2> cloud = Outline.AtJoint(Neighbour.Triangles(part, other, toMe), joint.y, -1);
            Radii found = null;
            if (cloud != null)
            {
                for (int i = 0; i < cloud.Count; i++) cloud[i] -= new Vector2(joint.x, joint.z);
                found = Radii.Of(cloud);
            }
            if (found == null) { Tell("Could not read the shape of " + other.partInfo.title + "."); return; }
            Set(found.ToString());
            Tell("Cowl matched to " + other.partInfo.title + ".");
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Make cowl round again")]
        public void RoundCowl() { Set(""); }

        static void Tell(string text) { ScreenMessages.PostScreenMessage(text, 4, ScreenMessageStyle.UPPER_CENTER); }

        void Set(string wanted)
        {
            Apply(wanted);
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachFittedCowl>();
                if (module != null) module.Apply(wanted);
            }
            if (EditorLogic.fetch != null) GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        void Apply(string wanted)
        {
            Radii before = Radii.Parse(outline);
            outline = wanted;
            Rebuild();
            MoveAttached(before);
            Buttons();
            part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);     // Ferram Aerospace measures it again
        }

        // the untouched model. This copy's meshes may be bent already: symmetry and Alt-drag copy a part as it is
        Transform Original(string name) { return part.partInfo == null || part.partInfo.partPrefab == null ? null : part.partInfo.partPrefab.FindModelTransform(name); }
        Matrix4x4 ToPart(Transform original) { return part.partInfo.partPrefab.transform.worldToLocalMatrix * original.localToWorldMatrix; }

        void Rebuild()
        {
            Transform original = Original(cowl), mine = part.FindModelTransform(cowl);
            MeshFilter source = original == null ? null : original.GetComponent<MeshFilter>(), shown = mine == null ? null : mine.GetComponent<MeshFilter>();
            if (source == null || shown == null) { Debug.LogError("[KerbachShapes] " + part.name + " has no mesh called " + cowl); return; }
            Matrix4x4 m = ToPart(original);
            if (fit == null)
            {
                fit = new CowlFit { joint = joint, belly = new Vector2(belly.x, belly.z).normalized, sides = sides, under = under, chin = chin };
                var triangles = new List<Vector3>();
                Vector3[] vertices = source.sharedMesh.vertices;
                foreach (int index in source.sharedMesh.triangles) triangles.Add(m.MultiplyPoint3x4(vertices[index]));
                fit.Read(triangles);
                if (!fit.Ready) Debug.LogError("[KerbachShapes] could not read the cowling of " + part.name);
            }
            fit.target = Radii.Parse(outline);
            foreach (Mesh mesh in made) Destroy(mesh);
            made.Clear();
            shown.sharedMesh = Bent(source.sharedMesh, m);
            foreach (string name in hulls.Split(','))
            {
                Transform from = Original(name.Trim()), to = part.FindModelTransform(name.Trim());
                MeshCollider a = from == null ? null : from.GetComponent<MeshCollider>(), b = to == null ? null : to.GetComponent<MeshCollider>();
                if (a == null || b == null) continue;
                Mesh mesh = Bent(a.sharedMesh, ToPart(from));
                b.sharedMesh = null;
                b.convex = true;
                b.sharedMesh = mesh;
            }
        }

        Mesh Bent(Mesh source, Matrix4x4 toPart)
        {
            if (fit.target == null) return source;
            Matrix4x4 back = toPart.inverse;
            Mesh mesh = Instantiate(source);
            made.Add(mesh);
            Vector3[] vertices = source.vertices, normals = source.normals;
            Vector4[] tangents = source.tangents;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = toPart.MultiplyPoint3x4(vertices[i]);
                if (normals.Length > 0)
                {
                    Vector3 n = toPart.MultiplyVector(normals[i]).normalized, t = tangents.Length > 0 ? toPart.MultiplyVector(tangents[i]).normalized : Vector3.up;
                    fit.Turn(p, ref n, ref t);
                    normals[i] = back.MultiplyVector(n).normalized;
                    if (tangents.Length > 0) { t = back.MultiplyVector(t).normalized; tangents[i] = new Vector4(t.x, t.y, t.z, tangents[i].w); }
                }
                vertices[i] = back.MultiplyPoint3x4(fit.Move(p));
            }
            mesh.vertices = vertices;
            if (normals.Length > 0) mesh.normals = normals;
            if (tangents.Length > 0) mesh.tangents = tangents;
            mesh.RecalculateBounds();
            return mesh;
        }

        // parts on the skin of the cowling go in or out with it
        void MoveAttached(Radii before)
        {
            Transform mine = part.FindModelTransform(cowl), original = Original(cowl);
            if (!Shown || original == null || !fit.Ready) return;
            Matrix4x4 toMe = ToPart(original) * mine.worldToLocalMatrix, toWorld = toMe.inverse;
            Radii now = fit.target;
            foreach (Part child in part.children)
            {
                if (part.attachNodes.Exists(n => n.attachedPart == child) || child.srfAttachNode == null) continue;
                Vector3 p = toMe.MultiplyPoint3x4(child.transform.TransformPoint(child.srfAttachNode.position)), out_ = new Vector3(p.x - joint.x, 0, p.z - joint.z);
                if (out_.magnitude < .01f) continue;
                float angle = Mathf.Atan2(out_.z, out_.x);
                fit.target = before; float was = fit.Shift(p.y - joint.y, angle);
                fit.target = now; float isNow = fit.Shift(p.y - joint.y, angle);
                child.transform.position += toWorld.MultiplyVector(out_.normalized * (isNow - was));
            }
        }

        // KSP's own drag works from a picture of the model taken when the game loaded: take it again for this shape. Ferram measures the meshes itself
        IEnumerator DragCube()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }
    }
}
