// Under a turret's ring: a fairing down to the skin of the part it sits on, whatever part that is, for as long as the switch in its right-click menu is on. It is made anew when the
// turret moves or the part under it changes, and saved with the craft; flight only builds what was saved. The mathematics are in RingFit.cs. A turret on a turret spot of a procedural
// fuselage needs none, because that spot has a fairing of its own. The Sperry ball, which has no ring, gets a floor and a skirt that closes the gap round the ball, on turret spots too.
// Looks only: weight, drag, lift and the collision shapes are those of the turret.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachTurretFairing : PartModule
    {
        [KSPField(isPersistant = true, guiName = "Fairing to the skin", guiActiveEditor = true, guiActive = false), UI_Toggle(enabledText = "On", disabledText = "Off", scene = UI_Scene.Editor, affectSymCounterparts = UI_Scene.Editor)]
        public bool follow = true;
        [KSPField(isPersistant = true)] public string fairing = "";         // RingFit.ToString; empty = none

        [KSPField] public Vector4 strip = new Vector4(0, 0, 1, 1);          // a band of panels on the turret's picture: left, lower, right, upper edge
        [KSPField] public string ring = "TurretRing";                       // the mesh whose paint it wears
        [KSPField] public bool skirt = false;                               // the Sperry's

        const float Pause = .2f;                                            // seconds between two looks, also while something is dragged
        float nextLook;
        int seen;
        GameObject body, cover;                                             // the fairing, the skirt
        Mesh bodyMesh, coverMesh;

        public override void OnStart(StartState state)
        {
            nextLook = Time.unscaledTime + (HighLogic.LoadedSceneIsEditor ? .5f : 0);       // a craft was loaded: the other parts take their shapes first
            Show();
        }

        void OnDestroy() { if (bodyMesh != null) Destroy(bodyMesh); if (coverMesh != null) Destroy(coverMesh); }

        void LateUpdate()
        {
            if (!HighLogic.LoadedSceneIsEditor && !HighLogic.LoadedSceneIsFlight || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + (HighLogic.LoadedSceneIsEditor ? Pause : 1);
            if (HighLogic.LoadedSceneIsEditor) Look();
            Dress();
        }

        // on a procedural fuselage's own turret spot?
        bool OnSpot
        {
            get
            {
                if (part.parent == null || part.parent.Modules.GetModule<KerbachProceduralFuselage>() == null) return false;
                AttachNode node = part.parent.FindAttachNodeByPart(part);
                return node != null && node.id.StartsWith("mount");
            }
        }

        void Look()
        {
            int now = 1;
            List<Part> under = null;
            bool spot = OnSpot;
            Fields["follow"].guiActiveEditor = skirt || !spot;             // nothing to switch there but the Sperry's skirt
            if (follow && part.parent != null && !spot)
            {
                under = Neighbours();
                now = KerbachProceduralWing.Surroundings(under, part.transform, Mathf.RoundToInt(Radius * 2000));
            }
            else if (follow && spot) now = 2;
            if (now == seen) return;
            seen = now;
            RingFit fit = null;
            if (under != null)
            {
                var skin = new RootSkin();
                float r = Radius;
                var room = new Bounds(new Vector3(0, (RingFit.Above - RingFit.Deepest) / 2, 0), new Vector3(2 * r, RingFit.Above + RingFit.Deepest, 2 * r));
                foreach (Part one in under) KerbachProceduralWing.Gather(one, skin, part.transform, room);
                fit = RingFit.To(skin, r);
                if (fit != null && fit.Like(RingFit.Parse(fairing))) fit = RingFit.Parse(fairing);
            }
            fairing = fit == null ? "" : fit.ToString();
            Show();
        }

        /// <summary>The ring's radius as it stands, with TweakScale's size.</summary>
        float Radius { get { return KerbachProceduralFuselage.CollarOf(part, part.transform); } }

        // the part the turret is on, and those joined to its ends: a wide ring may reach over them
        List<Part> Neighbours()
        {
            var all = new List<Part> { part.parent };
            foreach (AttachNode node in part.parent.attachNodes)
                if (node.attachedPart != null && node.attachedPart != part && !node.id.StartsWith("mount") && !all.Contains(node.attachedPart)) all.Add(node.attachedPart);
            return all;
        }

        void Show()
        {
            RingFit fit = follow ? RingFit.Parse(fairing) : null;
            float size = Size;
            if (fit != null) Put(ref body, ref bodyMesh, "TurretFairing", Model, fit.Build(Radius, strip, skirt ? .62f : 0), 1 / size);
            else if (body != null) body.SetActive(false);
            if (skirt)
            {
                Transform yaw = part.FindModelTransform("yawTransform");
                if (follow && yaw != null && (fit != null || OnSpot)) { if (cover == null) Put(ref cover, ref coverMesh, "TurretSkirt", yaw, RingFit.Skirt(strip), 1); else cover.SetActive(true); }
                else if (cover != null) cover.SetActive(false);
            }
            Dress();
        }

        Transform Model { get { return part.transform.Find("model") ?? part.transform; } }

        // TweakScale changes the size of "model"; the fit is in real metres, the skirt turns and grows with the turret
        float Size { get { return Mathf.Max(1e-3f, Model.lossyScale.x / part.transform.lossyScale.x); } }

        void Put(ref GameObject shown, ref Mesh mesh, string name, Transform on, MeshData data, float scale)
        {
            bool fresh = shown == null;
            if (fresh)
            {
                Transform old = on.Find(name);                              // a copy of a turret brings the original's along
                if (old != null) { old.gameObject.SetActive(false); old.name = "old"; Destroy(old.gameObject); }
                shown = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = part.gameObject.layer };
                shown.transform.SetParent(on, false);
                mesh = new Mesh { name = "Kerbach" + name };
            }
            if (on == Model) { shown.transform.position = part.transform.position; shown.transform.rotation = part.transform.rotation; }
            shown.transform.localScale = Vector3.one * scale;
            mesh.Clear();
            mesh.SetVertices(data.vertices); mesh.SetNormals(data.normals); mesh.SetTangents(data.tangents); mesh.SetUVs(0, data.uv); mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
            shown.GetComponent<MeshFilter>().sharedMesh = mesh;
            shown.SetActive(true);
            if (!fresh) return;
            part.ResetModelRenderersCache(); part.ResetModelMeshRenderersCache();
            part.RefreshHighlighter();
        }

        // the ring's own material, so that it follows every paint and recoloring at once
        void Dress()
        {
            if (body == null && cover == null) return;
            Transform mine = part.FindModelTransform(ring);
            Renderer worn = mine == null ? null : mine.GetComponent<Renderer>();
            if (worn == null) return;
            foreach (GameObject one in new[] { body, cover })
            {
                Renderer r = one == null ? null : one.GetComponent<Renderer>();
                if (r != null && r.sharedMaterial != worn.sharedMaterial) r.sharedMaterial = worn.sharedMaterial;
            }
        }
    }
}
