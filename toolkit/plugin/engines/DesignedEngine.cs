// An engine drawn in the designer window: takes the choices (EngineDesign.cs), builds the model (EngineBuilder.cs) and gives KSP the thrust, fuel use, weight,
// cost, joints and collision shapes that go with it. The part comes from toolkit/designer_parts.py: one for each layout and era, so another era is another part.
// Ferram Aerospace is told by message and BDArmory by reflection, so the plugin loads without them.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachDesignedEngine : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public string design = "";          // EngineDesign.ToString
        // plain figures for strategy mods, which read them from the craft file: the parts that unlock the options in use, and the takeoff power
        [KSPField(isPersistant = true)] public string options = "";
        [KSPField(isPersistant = true)] public float horsepower;

        [KSPField] public string layout = EngineDesign.Radial;              // these two are the part's own: see EngineFamily.PartName
        [KSPField] public int era = 3;

        [KSPField(guiActiveEditor = true, guiName = "Design")] public string shown = "";

        EngineDesign made;                                  // what the meshes show now
        EngineModel model;
        EngineFigures figures;
        bool settling, leads;
        float settleTime;
        readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        readonly List<MeshCollider> colliders = new List<MeshCollider>();
        readonly List<Mesh> hulls = new List<Mesh>();

        UndoStep undoStep;
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        public EngineDesign Wanted
        {
            get { EngineDesign d = EngineDesign.Parse(design); d.layout = layout; d.era = era; d.Tidy(); return d; }
        }

        EngineFigures Figures { get { return figures ?? (figures = Wanted.Figures()); } }

        public override void OnStart(StartState state)
        {
            Rebuild();
            if (HighLogic.LoadedSceneIsFlight) { StartCoroutine(DragCube()); StartCoroutine(Toughen()); }
        }

        void OnDestroy()
        {
            foreach (Mesh mesh in meshes.Values) Destroy(mesh);
            foreach (Mesh mesh in hulls) Destroy(mesh);
        }

        /// <summary>From the window: another design of the same layout and era. Symmetry copies follow.</summary>
        public void Take(string wanted, bool lead = true)
        {
            design = wanted;
            if (lead) Undo.Begin();
            EngineModel old = model; EngineDesign was = made;
            Rebuild();
            if (old != null) MoveAttached(old, was);
            settleTime = .3f; leads |= lead;                // measuring the shape for the drag is slow: wait until the slider rests
            if (!settling) StartCoroutine(Settle());
            if (!lead) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachDesignedEngine>();
                if (module != null) module.Take(wanted, false);
            }
        }

        void Rebuild()
        {
            EngineDesign d = Wanted;
            design = d.ToString();
            figures = d.Figures(); horsepower = Mathf.Round(figures.horsepower); options = string.Join(" ", EngineFamily.One.Used(design).ToArray());
            shown = d.Name + ", " + figures.horsepower.ToString("#,0", CultureInfo.InvariantCulture) + " horsepower";
            model = EngineBuilder.Build(d);
            foreach (string name in new[] { "Core", "Cylinders", "Bare", "Cowl", "Hub", "Blades", "Blur", "Hub2", "Blades2", "Blur2" })
            {
                PartMesh data; model.meshes.TryGetValue(name, out data);
                Show(name, name == "Bare" && !(d.cowl == 0 || d.Cowling.ring) ? null : data);       // the engine's mount is inside a long cowl
            }
            Put("PropSpin", model.hub); Put("PropSpin2", d.contra == 1 ? model.hub2 : model.hub);
            Put("thrustTransform", model.hub); Put("Intake", model.hub); Put("exhaustTransform", model.exhaust);
            Hulls();
            SetNode("top", model.hasTop, model.top, model.topWide); SetNode("bottom", model.hasBottom, model.bottom, model.bottomWide);
            if (part.srfAttachNode != null) part.srfAttachNode.position = part.srfAttachNode.originalPosition = model.mount;
            part.CoMOffset = model.middle;
            Drive(d);
            part.UpdateMass();
            made = d;
            Undo.Remember();
        }

        // ---- the model

        void Put(string name, Vector3 place) { Transform t = part.FindModelTransform(name); if (t != null) t.localPosition = place; }

        void Show(string name, PartMesh data)
        {
            Transform t = part.FindModelTransform(name);
            MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>();
            if (filter == null) { Debug.LogError("[KerbachEngines] " + part.name + " has no mesh called " + name); return; }
            bool any = data != null && data.triangles.Count > 0;
            t.gameObject.SetActive(any);                    // not only its picture: Ferram and the drag cube would still see it
            Mesh mesh;
            if (!meshes.TryGetValue(name, out mesh)) meshes[name] = mesh = new Mesh { name = "Kerbach" + name };     // one for each part: the model's own is shared by all copies
            mesh.Clear();
            if (any)
            {
                mesh.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(data.vertices); mesh.SetNormals(data.normals); mesh.SetUVs(0, data.uv); mesh.SetTriangles(data.triangles, 0);
                mesh.RecalculateTangents(); mesh.RecalculateBounds();
            }
            filter.sharedMesh = mesh;
        }

        void Hulls()
        {
            if (colliders.Count == 0)
                foreach (Transform t in part.FindModelTransforms("Hull")) { var c = t.GetComponent<MeshCollider>(); if (c != null) colliders.Add(c); }
            if (colliders.Count == 0) { Debug.LogError("[KerbachEngines] " + part.name + " has no collision shape"); return; }
            while (colliders.Count < model.hulls.Count)
            {
                GameObject copy = Instantiate(colliders[0].gameObject, colliders[0].transform.parent, false);
                copy.name = "Hull";
                colliders.Add(copy.GetComponent<MeshCollider>());
                colliders[colliders.Count - 1].isTrigger = false;       // KSP makes a part's first one a trigger until its modules have started; a copy would stay one
            }
            while (colliders.Count > Mathf.Max(1, model.hulls.Count)) { Destroy(colliders[colliders.Count - 1].gameObject); colliders.RemoveAt(colliders.Count - 1); }
            for (int i = 0; i < model.hulls.Count; i++)
            {
                if (hulls.Count <= i) hulls.Add(new Mesh { name = "KerbachHull" });
                hulls[i].Clear();
                hulls[i].SetVertices(model.hulls[i].vertices); hulls[i].SetTriangles(model.hulls[i].triangles, 0); hulls[i].RecalculateBounds();
                colliders[i].sharedMesh = null; colliders[i].convex = true; colliders[i].sharedMesh = hulls[i];
            }
        }

        // ---- joints, and what is attached to them

        void SetNode(string id, bool used, Vector3 place, float wide)
        {
            AttachNode node = part.FindAttachNode(id);
            if (node == null) return;
            if (!used && node.attachedPart == null) { node.nodeType = AttachNode.NodeType.Dock; node.radius = .001f; return; }      // no ball is drawn, and nothing snaps to it
            node.nodeType = AttachNode.NodeType.Stack; node.radius = .4f;
            node.position = node.originalPosition = place;
            node.size = Mathf.Clamp(Mathf.RoundToInt(wide / 1.25f), 0, 4);
        }

        /// <summary>Why the propeller can't go to that place now, or null: its joint is at the other end, and something is attached there.</summary>
        public string Stuck(string at)
        {
            AttachNode top = part.FindAttachNode("top"), bottom = part.FindAttachNode("bottom");
            bool isTop = top != null && top.attachedPart != null, isBottom = bottom != null && bottom.attachedPart != null, tail = made != null && made.at == "mid";
            if (at == (made == null ? "front" : made.at)) return null;
            if (at == "front" ? isTop || isBottom : isBottom) return tail && at == "rear" ? "Take off the tail first" : "Detach the engine first";
            return null;
        }

        void MoveAttached(EngineModel old, EngineDesign was)
        {
            foreach (AttachNode node in part.attachNodes)
            {
                if (node.attachedPart == null) continue;
                if (node.id == "top" && old.hasTop && model.hasTop) Push(node.attachedPart, model.top - old.top);
                else if (node.id == "bottom" && old.hasBottom && model.hasBottom) Push(node.attachedPart, model.bottom - old.bottom);
            }
            if (part.srfAttachNode != null && part.parent != null && part.srfAttachNode.attachedPart == part.parent) Push(part.parent, model.mount - old.mount);
            // parts on the skin keep their share of the length and their distance from it
            bool turned = was != null && (was.at == "front") != (made.at == "front");
            foreach (Part child in part.children)
            {
                if (part.attachNodes.Exists(n => n.attachedPart == child)) continue;
                AttachNode node = child.FindAttachNodeByPart(part) ?? child.srfAttachNode;
                if (node == null) continue;
                Vector3 at = part.transform.InverseTransformPoint(child.transform.TransformPoint(node.position));
                float wide = model.radius / old.radius, y = at.y * model.length / old.length * (turned ? -1 : 1);
                Push(child, new Vector3(at.x * wide, y, at.z * wide) - at);
            }
        }

        void Push(Part other, Vector3 move)
        {
            if (other == null || move == Vector3.zero) return;
            Vector3 world = part.transform.TransformVector(move);
            if (other == part.parent) part.transform.position -= world;            // the parent stays, this part and everything on it moves
            else if (other.parent == part) other.transform.position += world;
        }

        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || leads && Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }     // one drag is one step to undo
            settling = false;
            part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            bool lead = leads;
            leads = false;
            if (lead) Undo.End();                           // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        // ---- power

        void Drive(EngineDesign d)
        {
            var engine = part.Modules.GetModule<ModuleEnginesFX>();
            if (engine != null)
            {
                float impulse = figures.thrust * 1000 / (figures.fuel * 9.80665f);
                engine.maxThrust = figures.thrust;
                engine.atmosphereCurve = Curve(EnginePower.Impulse(impulse)); engine.atmCurve = Curve(EnginePower.Air(figures)); engine.velCurveIsp = Curve(EnginePower.Speed(figures));
                engine.maxFuelFlow = figures.thrust / (engine.atmosphereCurve.Evaluate(0) * engine.g);          // as KSP works it out while loading
                engine.minFuelFlow = 0;
            }
            var intake = part.Modules.GetModule<ModuleResourceIntake>();
            if (intake != null) intake.area = EnginePower.Intake(figures);
        }

        static FloatCurve Curve(float[][] keys)
        {
            var curve = new FloatCurve();
            foreach (float[] k in keys) curve.Add(k[0], k[1], k[2], k[3]);
            return curve;
        }

        // ---- BDArmory's hit points. It keeps the number it finds in maxHitPoints, but may go back to the .cfg's when a flight starts: so ours is set again

        IEnumerator Toughen()
        {
            for (int i = 0; i < 4; i++)
            {
                SetHitPoints();
                yield return new WaitForSeconds(i == 0 ? .5f : 2);
            }
        }

        void SetHitPoints()
        {
            PartModule tracker = null;
            foreach (PartModule module in part.Modules) if (module.moduleName == "HitpointTracker") tracker = module;
            if (tracker == null) return;
            try
            {
                const BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                FieldInfo most = tracker.GetType().GetField("maxHitPoints", any);
                float wanted = Mathf.Round(figures.hitPoints);
                if (most == null || Mathf.Approximately((float)most.GetValue(tracker), wanted)) return;
                most.SetValue(tracker, wanted);
                MethodInfo setup = tracker.GetType().GetMethod("SetupPrefab", any, null, Type.EmptyTypes, null);
                if (setup != null) setup.Invoke(tracker, null);
            }
            catch (Exception e) { Debug.LogWarning("[KerbachEngines] BDArmory's hit points could not be set: " + e.Message); }
        }

        // KSP's own drag works from a picture of the model as it was when the game loaded: take it again. Ferram measures the meshes by itself
        IEnumerator DragCube()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Figures.tonnes - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return Figures.cost - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
