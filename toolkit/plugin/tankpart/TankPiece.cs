// The parts of a designed tank in KSP: hull, turret or casemate, and two tracks. The hull owns the design; the others carry a copy of it, so that each can build itself when a craft is loaded.
// Rules: ../tankdesign/TankDesign.cs, shapes: ../tankdesign/TankBuilder.cs, the parts: toolkit/tank_designer_parts.py. This file holds what all pieces share.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Damage;
using KerbachEngineering.Design;
using UnityEngine;

[assembly: AssemblyTitle("KerbachTanks")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]             // without BDArmory KSP doesn't load this plugin, and Module Manager drops the parts

namespace KerbachEngineering
{
    public abstract class TankPiece : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public string design = "";          // TankDesign.ToString
        [KSPField(isPersistant = true)] public string paint = "White";
        [KSPField(isPersistant = true)] public string plateLeft = "";       // mm left of every plate, once one was hit
        [KSPField(guiActive = false, guiName = "Last hit")] public string struck = "";

        protected const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        protected TankDesign made; protected TankFigures figures;
        readonly Dictionary<string, Mesh> filled = new Dictionary<string, Mesh>();
        internal PlateSet Plates;
        HitpointTracker tracker; bool looked;
        protected HitpointTracker Tracker { get { if (!looked) { looked = true; tracker = part.FindModuleImplementing<HitpointTracker>(); } return tracker; } }

        /// <summary>The Sherman, until the player chooses something else.</summary>
        public static string First { get { return TankPreset.All[2].design; } }

        // ---- what differs between the pieces
        protected abstract void Build();                                    // shape, joints and collision for "made"
        protected virtual void Load() { }                                   // fuel or rounds, in the hangar
        protected abstract float Tonnes { get; }                            // without what it holds
        protected abstract float Cost { get; }
        protected abstract float Hits { get; }
        /// <summary>The design has come to rest after a change in the hangar.</summary>
        internal virtual void Settled() { Load(); part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver); }

        /// <summary>Corners that may reach lowest, in the part's axes; null leaves it to what KSP measured.</summary>
        protected virtual IEnumerable<Vector3> Underside(TankDesign d) { return null; }

        // Before a launch KSP asks how low every part reaches. It has measured the shapes from the parts list, before this design was built: a Sherman's hull and no tracks at all,
        // so that every tank was set into the runway and lifted out again. KSP calls this by its name (as in LandingGear.cs)
        public void OnPutToGround(PartHeightQuery query)
        {
            IEnumerable<Vector3> corners = Underside(TankDesign.Parse(design == "" ? First : design)); if (corners == null) return;
            query.lowestOnParts[part] = corners.Min(c => part.transform.TransformPoint(c).y); query.lowestPoint = query.lowestOnParts.Values.Min();
        }

        // while the game loads: the copy in the parts list gets its shape too, for its picture
        public override void OnLoad(ConfigNode node)
        {
            if (HighLogic.LoadedScene != GameScenes.LOADING) return;
            try { Rebuild(); } catch (Exception e) { Debug.LogError("[KerbachTanks] " + part.name + ": " + e); }
        }

        public override void OnStart(StartState state)
        {
            Rebuild(); if (HighLogic.LoadedSceneIsEditor) Load();
            Fields["struck"].guiActive = Plates != null;
            if (HighLogic.LoadedSceneIsFlight) StartCoroutine(DragCube());
            StartCoroutine(Toughen());
        }

        public override void OnSave(ConfigNode node) { if (Plates != null && Plates.Hurt) node.SetValue("plateLeft", Plates.ToString(), true); }

        protected virtual void OnDestroy() { foreach (Mesh one in filled.Values) if (one != null) Destroy(one); foreach (Material one in coats) if (one != null) Destroy(one); }

        /// <summary>Another design, or the same one again.</summary>
        internal void Put(string wanted, string color) { design = wanted; paint = color; Rebuild(); }

        void Rebuild()
        {
            made = TankDesign.Parse(design == "" ? First : design); design = made.ToString(); figures = made.Run();
            Plates = null; Build(); Dress(); part.ResetModelRenderersCache();
            if (HighLogic.LoadedScene != GameScenes.LOADING) part.UpdateMass();
        }

        // ---- the model

        protected Transform One(string name) { Transform t = part.FindModelTransform(name); if (t == null) throw new Exception(part.name + " has nothing called " + name); return t; }
        protected static Transform In(Transform on, string name) { Transform t = on.Find(name); if (t == null) throw new Exception(on.name + " has nothing called " + name); return t; }
        protected static void Hang(Transform one, Transform on) { if (one.parent != on) one.SetParent(on, false); one.localPosition = Vector3.zero; one.localRotation = Quaternion.identity; }
        protected static Quaternion Upright { get { return Quaternion.LookRotation(Vector3.up, Vector3.back); } }      // ahead to the part's nose, up to its roof

        // one mesh for each part and object: the model's own is shared by all copies
        protected Mesh Shape(string key, PartMesh data)
        {
            Mesh to; if (!filled.TryGetValue(key, out to) || to == null) filled[key] = to = new Mesh { name = "Kerbach" + key };
            to.Clear(); if (data == null || data.triangles.Count == 0) return to;
            to.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            to.SetVertices(data.vertices); to.SetNormals(data.normals); to.SetUVs(0, data.uv); to.SetTriangles(data.triangles, 0); to.RecalculateTangents(); to.RecalculateBounds(); return to;
        }

        protected static void Wear(Transform t, Mesh mesh) { t.GetComponent<MeshFilter>().sharedMesh = mesh; t.gameObject.SetActive(mesh.vertexCount > 0); }      // not only its picture: Ferram and the drag cube would still see it

        // copies of the first object of that name, or fewer
        protected List<Transform> Copies(string name, int count)
        {
            List<Transform> all = part.FindModelTransforms(name).ToList(); if (all.Count == 0) throw new Exception(part.name + " has nothing called " + name);
            while (all.Count < Mathf.Max(1, count)) { GameObject copy = Instantiate(all[0].gameObject, all[0].parent, false); copy.name = name; all.Add(copy.transform); }
            while (all.Count > Mathf.Max(1, count)) { Transform last = all[all.Count - 1]; all.RemoveAt(all.Count - 1); last.name = "gone"; last.SetParent(null, false); last.gameObject.SetActive(false); Destroy(last.gameObject); }
            all[0].gameObject.SetActive(count > 0); return all;
        }

        protected void Solid(Transform t, string key, Vector3[] corners, bool copy = false)
        {
            var c = t.GetComponent<MeshCollider>(); if (c == null) throw new Exception(t.name + " has no collision shape");
            Mesh to; if (!filled.TryGetValue(key, out to) || to == null) filled[key] = to = new Mesh { name = "Kerbach" + key };
            to.Clear(); to.vertices = corners; to.triangles = Enumerable.Range(0, corners.Length - 2).SelectMany(i => new[] { i, i + 1, i + 2 }).ToArray(); to.RecalculateBounds();     // Unity makes the convex shape from the corners alone
            if (copy) c.isTrigger = false;                                  // KSP makes a part's first one a trigger until its modules have started; a copy would stay one
            c.sharedMesh = null; c.convex = true; c.sharedMesh = to;
        }

        protected void SetNode(string id, Vector3 at, Vector3 way)
        {
            AttachNode node = part.FindAttachNode(id); if (node == null) return;
            node.position = node.originalPosition = at; node.orientation = node.originalOrientation = way; node.size = 3;
        }

        // ---- paint: one for the whole tank, chosen on the hull
        public static readonly string[] Paints = { "White", "Olive drab", "Dark green", "Sand", "Three colors" };
        static readonly string[] Pictures = { "", "_olive", "_green", "_sand", "_camo" };
        readonly Material[] coats = new Material[2];                       // plates, castings
        /// <summary>Whether this object is a casting, with a rougher skin.</summary>
        protected virtual bool Rough(Transform skin) { return false; }

        void Dress()
        {
            string tail = Pictures[Mathf.Max(0, Array.IndexOf(Paints, paint))]; Texture2D picture = GameDatabase.Instance.GetTexture("KerbachEngineering/Parts/kerbach_tank" + tail, false);
            foreach (Transform t in part.FindModelTransforms("Skin"))
            {
                Renderer look = t.GetComponent<Renderer>(); if (look == null || picture == null) continue;
                int i = Rough(t) ? 1 : 0; Material coat = coats[i];
                if (coat == null)
                {
                    coats[i] = coat = new Material(look.sharedMaterial) { name = "KerbachTankPaint" + i };
                    Texture2D relief = GameDatabase.Instance.GetTexture("KerbachEngineering/Parts/kerbach_tank" + (i == 1 ? "_cast" : "") + "_NRM", true); if (relief != null) coat.SetTexture("_BumpMap", relief);
                }
                coat.mainTexture = picture; look.sharedMaterial = coat;
            }
        }

        // ---- hit points and plates

        IEnumerator Toughen()
        {
            for (int i = 0; i < 4; i++)
            {
                yield return i == 0 ? null : new WaitForSeconds(i == 1 ? .5f : 2);
                SetHits();
            }
        }

        protected void SetHits()
        {
            HitpointTracker t = Tracker; if (t == null || figures == null) return;
            // the plates are set in our window
            foreach (string name in new[] { "Armor", "ArmorTypeNum", "HullTypeNum", "guiArmorTypeString", "guiHullTypeString", "armorMass", "armorCost" }) { BaseField f = t.Fields[name]; if (f != null) f.guiActive = f.guiActiveEditor = false; }
            if (!HighLogic.LoadedSceneIsFlight) return;
            try
            {
                float wanted = Mathf.Max(25, Mathf.Round(Hits));
                if (!Mathf.Approximately(t.maxHitPoints, wanted))
                {
                    t.maxHitPoints = wanted; MethodInfo setup = typeof(HitpointTracker).GetMethod("SetupPrefab", Any, null, Type.EmptyTypes, null); if (setup != null) setup.Invoke(t, null);
                }
                if (Plates != null) Plates.Rest();
            }
            catch (Exception e) { Debug.LogWarning("[KerbachTanks] BDArmory's hit points could not be set: " + e.Message); }
        }

        IEnumerator DragCube()
        {
            yield return null; while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes(); part.DragCubes.Cubes.Add(cube); part.DragCubes.ResetCubeWeights();
        }

        // ---- weight and price. The design counts the plates itself, so what BDArmory adds for them is taken off again

        float Extra(bool cost) { HitpointTracker t = Tracker; return t == null ? 0 : cost ? t.armorCost + t.HullCostAdjust : t.armorMass + t.HullMassAdjust; }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return figures == null ? 0 : Tonnes - defaultMass - Extra(false); }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return figures == null ? 0 : Cost - defaultCost - Extra(true); }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }

        /// <summary>Exactly these kinds and amounts in the part. What the player took out stays out, as long as the design holds the same.</summary>
        protected void Fill(Dictionary<string, float> kinds)
        {
            if (kinds.Count == part.Resources.Count && kinds.All(k => { PartResource now = part.Resources.Get(k.Key); return now != null && Mathf.Abs((float)now.maxAmount - k.Value) < .01f; })) return;
            part.Resources.dict.Clear(); if (part.SimulationResources != null) part.SimulationResources.dict.Clear();
            foreach (var kind in kinds)
            {
                if (PartResourceLibrary.Instance.GetDefinition(kind.Key) == null) { Debug.LogError("[KerbachTanks] KSP knows no resource called " + kind.Key); continue; }
                var node = new ConfigNode("RESOURCE"); node.AddValue("name", kind.Key); node.AddValue("amount", kind.Value); node.AddValue("maxAmount", kind.Value); part.AddResource(node);
            }
            GameEvents.onPartResourceListChange.Fire(part); MonoUtilities.RefreshPartContextWindow(part);
        }

        protected static float Weighs(string resource, float amount) { PartResourceDefinition d = PartResourceLibrary.Instance == null ? null : PartResourceLibrary.Instance.GetDefinition(resource); return d == null ? 0 : d.density * amount; }

        // ---- how the tank's weight and price are shared among its parts
        public const float FuelUnits = .17f;                                // units of KSP's LiquidFuel (5 kg) in a litre of petrol
        protected static float Litres(TankDesign d) { return (float)d.lit; }
        protected static float TowerTonnes(TankFigures r) { return (float)(r.body + r.gun + r.mount) * 1.16f; }
        protected static float AmmoTonnes(TankDesign d) { return Weighs(TankShells.Ammo(d.cal), (float)d.Total); }
    }
}
