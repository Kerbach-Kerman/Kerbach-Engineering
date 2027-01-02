// A gun, or several in one part, drawn in the designer window: builds the model (../gundesign), and gives BDArmory's own weapon module the rounds, rate, heat,
// spread and sound that go with the design. BDArmory fires one ModuleWeapon from every "fireTransform" of a part, so each barrel is a copy of the group "Barrel".
// This module must stand BEFORE ModuleWeapon in the .cfg: KSP starts them in that order. The part comes from toolkit/gun_designer_parts.py, one for each era.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BDArmory.Bullets;
using BDArmory.Weapons;
using KerbachEngineering.Design;
using UnityEngine;

[assembly: AssemblyTitle("KerbachGunDesigner")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]             // without BDArmory KSP doesn't load this plugin, and Module Manager drops the parts

namespace KerbachEngineering
{
    public partial class KerbachDesignedGun : PartModule, IPartMassModifier, IPartCostModifier
    {
        [KSPField(isPersistant = true)] public string design = "";          // GunDesign.ToString
        // plain figures for strategy mods, which read them from the craft file: the parts that unlock the options in use, mm, and how many guns
        [KSPField(isPersistant = true)] public string options = "";
        [KSPField(isPersistant = true)] public float caliber;
        [KSPField(isPersistant = true)] public int guns;
        [KSPField(isPersistant = true)] public bool asked;                  // its window has been opened once
        [KSPField(isPersistant = true)] public string named = "";           // the name we gave the weapon; another one is the player's own
        [KSPField] public int era = 3;                                      // the part's own
        [KSPField(guiActiveEditor = true, guiName = "Design")] public string shown = "";

        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        GunDesign made; GunModel model; GunFigures figures; Mesh mesh;
        readonly List<Mesh> hulls = new List<Mesh>();
        bool settling, leads, hears; float settleTime;
        UndoStep undoStep;
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        public GunDesign Wanted { get { GunDesign d = GunDesign.Parse(design); d.era = era; OfMyKind(d); d.Tidy(); return d; } }
        GunFigures Figures { get { return figures ?? (figures = Wanted.Figures()); } }
        ModuleWeapon Weapon { get { return part.FindModuleImplementing<ModuleWeapon>(); } }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Design gun")]
        public void DesignGun() { GunDesigner.Open(part); }

        // while the game loads: the copy in the parts list gets its shape too, for its picture
        public override void OnLoad(ConfigNode node)
        {
            if (HighLogic.LoadedScene != GameScenes.LOADING) return;
            try { Rebuild(); } catch (Exception e) { Debug.LogError("[KerbachGunDesigner] " + part.name + ": " + e); }
        }

        public override void OnStart(StartState state)
        {
            Rebuild(); Drum(); Before(Weapon); Aim();
            if (place >= 0) Hide(Events["DesignGun"]);           // the ship's window designs it
            if (HighLogic.LoadedSceneIsEditor && kind == 2) { GameEvents.onEditorShipModified.Add(Rehang); hears = true; }
            if (HighLogic.LoadedSceneIsFlight) { StartCoroutine(DragCube()); StartCoroutine(Toughen()); if (OnShip) StartCoroutine(Fasten()); }
        }

        // ModuleWeapon takes its rate of fire from the .cfg in its own OnStart, so this comes after it. In the hangar its Unity Start(), which sets rate and
        // spread once more, runs later still: there everything is given to it again a frame later.
        public override void OnStartFinished(StartState state)
        {
            After(Weapon);
            if (HighLogic.LoadedSceneIsFlight && Weapon != null) blast = new Blast(part, Weapon, made.cal, made.muz == "brake");
            if (HighLogic.LoadedSceneIsEditor) StartCoroutine(Again());
        }

        IEnumerator Again() { yield return null; yield return null; Rehang(EditorLogic.fetch != null ? EditorLogic.fetch.ship : null); Change(Weapon); }

        /// <summary>Rounds a minute of all barrels, as designed.</summary>
        public float Rate { get { return Figures.rate; } }

        void OnDestroy() { if (blast != null) blast.Gone(); if (hears) GameEvents.onEditorShipModified.Remove(Rehang); if (mesh != null) Destroy(mesh); foreach (Mesh one in hulls) Destroy(one); foreach (Mesh one in filled.Values) if (one != null) Destroy(one); foreach (Material one in coats.Values) if (one != null) Destroy(one); }

        // ---- a shot: flash, smoke, and from 34 mm on the barrels run back in their cradles

        Blast blast; float ran = -9; bool away; readonly List<Vector3> moved = new List<Vector3>();

        void LateUpdate()
        {
            if (blast == null) return;
            if (blast.Fired()) ran = Time.time;
            if (made.Ship) { RunBack(); return; }
            float far = made.Recoil; if (far <= 0 || !away && ran < 0) return;
            // back in three hundredths of a second, home again in at most .7, sooner if the next shot is due
            float t = Time.time - ran, home = Mathf.Min(.25f + 4 * made.cal / 1000, 45 * made.Guns / Mathf.Max(1, Figures.rate)), at = t < .03f ? t / .03f : 1 - Mathf.SmoothStep(0, 1, (t - .03f) / home); bool done = t > home + .03f;
            Mesh one = made.Turns ? Filled("Bare") : mesh; PartMesh rest = made.Turns ? turret == null ? null : turret.guns : model.mesh; if (done) ran = -9; if (one == null || rest == null) return;
            int from = made.Turns ? turret.slides : model.slides, to = made.Turns ? turret.slid : model.slid; Vector3 step = new Vector3(0, 0, (made.Turns ? -1 : 1) * (done ? 0 : at * far));
            if (moved.Count != rest.vertices.Count) { moved.Clear(); moved.AddRange(rest.vertices); one.MarkDynamic(); }
            for (int i = from; i < to; i++) moved[i] = rest.vertices[i] + step;
            one.SetVertices(moved); away = !done;
        }

        /// <summary>From the window: another design of the same era. Symmetry copies follow.</summary>
        public void Take(string wanted, bool lead = true)
        {
            design = wanted;
            if (lead) Undo.Begin();
            Rebuild(); Rehang();
            settleTime = .3f; leads |= lead;                // rounds, drag and undo wait until the slider rests
            if (!settling) StartCoroutine(Settle());
            if (!lead) return;
            foreach (Part twin in part.symmetryCounterparts) { var module = twin.Modules.GetModule<KerbachDesignedGun>(); if (module != null) module.Take(wanted, false); }
        }

        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || leads && Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }     // one drag is one step to undo
            settling = false;
            Drum(); Change(Weapon); Aim();
            part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            bool lead = leads; leads = false;
            if (lead) Undo.End();                           // tells everyone that the craft changed (the ammo boxes too), and lets KSP keep it for Ctrl+Z
        }

        void Rebuild()
        {
            GunDesign d = Wanted; design = d.ToString();
            figures = d.Figures(); options = string.Join(" ", GunFamily.One.Used(design).ToArray()); caliber = d.cal; guns = d.Guns; shown = GunFamily.One.Name(design);
            made = d;
            if (d.Ship) { ShowMount(d); if (mount == null) return; Barrels(mount.muzzles, mount.ejects); }
            else if (d.Turns) { ShowTurret(d); if (turret == null) return; Barrels(turret.muzzles, turret.ejects); }
            else
            {
                model = GunBuilder.Build(d); Show(); Barrels(model.muzzles, model.ejects); Hulls();
                part.CoMOffset = model.boxes.Aggregate(Vector3.zero, (sum, b) => sum + b[0] * Bulk(b)) / Mathf.Max(1e-6f, model.boxes.Sum(b => Bulk(b)));
            }
            if (HighLogic.LoadedScene != GameScenes.LOADING) part.UpdateMass();
            Undo.Remember();
        }

        static float Bulk(Vector3[] box) { return box[1].x * box[1].y * box[1].z; }

        // ---- the model

        void Show()
        {
            Transform t = part.FindModelTransform("Bare"); MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>();
            if (filter == null) { Debug.LogError("[KerbachGunDesigner] " + part.name + " has no mesh called Bare"); return; }
            if (mesh == null) mesh = new Mesh { name = "KerbachGun" };       // one for each part: the model's own is shared by all copies
            mesh.Clear(); PartMesh data = model.mesh;
            mesh.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(data.vertices); mesh.SetNormals(data.normals); mesh.SetUVs(0, data.uv); mesh.SetTriangles(data.triangles, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        // copies of the first object of that name, or fewer: what is left over leaves the model at once, because BDArmory looks for every transform by name
        List<Transform> Copies(string name, int count)
        {
            List<Transform> all = part.FindModelTransforms(name).ToList();
            if (all.Count == 0) { Debug.LogError("[KerbachGunDesigner] " + part.name + " has nothing called " + name); return all; }
            while (all.Count < count) { GameObject copy = Instantiate(all[0].gameObject, all[0].parent, false); copy.name = all[0].name; all.Add(copy.transform); }
            while (all.Count > count) { Transform last = all[all.Count - 1]; all.RemoveAt(all.Count - 1); last.name = "gone"; last.SetParent(null, false); last.gameObject.SetActive(false); Destroy(last.gameObject); }
            return all;
        }

        void Barrels(List<Vector3> muzzles, List<Vector3> cases)
        {
            List<Transform> barrels = Copies("Barrel", muzzles.Count), ejects = Copies("shellEject", cases.Count);
            for (int i = 0; i < barrels.Count; i++) barrels[i].localPosition = muzzles[i];
            for (int i = 0; i < ejects.Count; i++) ejects[i].localPosition = cases[i];
            // KSP gives a flash or puff its material only on its second frame. If the pointer lies on the gun before that, the highlighter of
            // KSPCommunityFixes stumbles over the missing one (NullReferenceException, once for each new part)
            foreach (KSPParticleEmitter puff in part.FindModelComponents<KSPParticleEmitter>())
            {
                Renderer look = puff.GetComponent<Renderer>();
                if (look != null && look.sharedMaterial == null) look.sharedMaterial = puff.material;
            }
            part.ResetModelRenderersCache();
        }

        void Hulls()
        {
            List<Transform> all = Copies("Hull", Mathf.Max(1, model.boxes.Count));
            for (int i = 0; i < all.Count && i < model.boxes.Count; i++)
            {
                if (hulls.Count <= i) hulls.Add(new Mesh { name = "KerbachHull" });
                Vector3 m = model.boxes[i][0], h = model.boxes[i][1] / 2; hulls[i].Clear();
                hulls[i].vertices = Enumerable.Range(0, 8).Select(n => m + new Vector3((n & 1) == 0 ? -h.x : h.x, (n & 2) == 0 ? -h.y : h.y, (n & 4) == 0 ? -h.z : h.z)).ToArray();
                hulls[i].triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 }; hulls[i].RecalculateBounds();
                var c = all[i].GetComponent<MeshCollider>(); if (c == null) continue;
                if (i > 0) c.isTrigger = false;             // KSP makes a part's first one a trigger until its modules have started; a copy would stay one
                c.sharedMesh = null; c.convex = true; c.sharedMesh = hulls[i];
            }
        }

        // ---- a drum or a turret holds the rounds in the part itself

        void Drum()
        {
            string name = made.Ammo; float most = made.feed == "drum" ? made.drum * made.Guns : Figures.rounds;
            PartResource now = part.Resources.Get(name);
            if (!HighLogic.LoadedSceneIsEditor || (most == 0 ? part.Resources.Count == 0 : part.Resources.Count == 1 && now != null && Mathf.Approximately((float)now.maxAmount, most))) return;
            AmmoStore.Fill(part, most == 0 ? new Dictionary<string, float>() : new Dictionary<string, float> { { name, most } });
        }

        // ---- the weapon

        void Before(ModuleWeapon weapon)
        {
            Reach(weapon); GunDesign d = made; string[] order = d.Order.Select(k => Shells.Name(d, k)).ToArray();
            weapon.bulletType = string.Join("; ", order.Distinct().ToArray());
            weapon.useCustomBelt = order.Length > 1; weapon.ammoBelt = order.Length > 1 ? string.Join(";", order) : "def"; weapon.AmmoTypeNum = 1;
            weapon.ammoName = d.Ammo; weapon.tracerInterval = d.trace == 0 ? 1000000 : d.trace - 1;
            weapon.maxDeviation = d.Deviation; weapon.shellScale = .463f * Mathf.Pow(d.cal / 12.7f, .78f);
            d.Heat(out weapon.maxHeat, out weapon.heatLoss, out weapon.heatPerShot);
            string shot, end; weapon.oneShotSound = Shells.Sound(d, out shot, out end); weapon.fireSoundPath = shot; weapon.overheatSoundPath = end;
            // the weapon group's name follows the design, unless the player gave it a name of their own
            string name = d.Name; if (string.IsNullOrEmpty(weapon.shortName) || weapon.shortName == part.partInfo.title || weapon.shortName == named || named == "") weapon.shortName = name;
            named = name;
        }

        void After(ModuleWeapon weapon)
        {
            weapon.baseRPM = weapon.roundsPerMinute = Figures.rate;         // of all barrels together: BDArmory shares it among them
            // below 1500 a minute BDArmory would leave "barrage" on, and then only the first barrel shoots
            weapon.useRippleFire = weapon.canRippleFire = false; Hide(weapon.Fields["useRippleFire"]); Hide(weapon.Events["ToggleRipple"]);
            // the belt is made in our window
            foreach (string field in new[] { "AmmoTypeNum", "advancedAmmoOption" }) Hide(weapon.Fields[field]);
            foreach (string button in new[] { "ToggleAmmoConfig", "ConfigAmmo" }) Hide(weapon.Events[button]);
        }

        static void Hide(BaseField field) { if (field != null) field.guiActive = field.guiActiveEditor = false; }
        static void Hide(BaseEvent button) { if (button != null) button.guiActive = button.guiActiveEditor = false; }

        // in the hangar the weapon has already started with the old design, so what it worked out then is replaced
        void Change(ModuleWeapon weapon)
        {
            Before(weapon); After(weapon);
            weapon.fireTransforms = part.FindModelTransforms(weapon.fireTransformName);     // the number of barrels may have changed
            weapon.baseDeviation = weapon.maxDeviation; weapon.WeaponDisplayName = weapon.shortName;
            List<string> kinds = weapon.bulletType.Split(';').Select(t => t.Trim()).ToList(), order = made.Order.Select(k => Shells.Name(made, k)).ToList();
            typeof(ModuleWeapon).GetField("bulletInfoList", Any).SetValue(weapon, kinds.Select(t => BulletInfo.bullets[t]).ToArray());
            weapon.ammoList = kinds; weapon.customAmmoBelt = order; typeof(ModuleWeapon).GetField("customAmmoBeltIndexes", Any).SetValue(weapon, order.Select(t => kinds.IndexOf(t)).ToArray());
            weapon.SetupAmmo(null, null, false);
            MonoUtilities.RefreshPartContextWindow(part);
        }

        // ---- hit points, drag: as in ../engines/DesignedEngine.cs

        IEnumerator Toughen()
        {
            for (int i = 0; i < 4; i++) { SetHitPoints(); yield return new WaitForSeconds(i == 0 ? .5f : 2); }
        }

        void SetHitPoints()
        {
            PartModule tracker = null; foreach (PartModule module in part.Modules) if (module.moduleName == "HitpointTracker") tracker = module;
            if (tracker == null) return;
            try
            {
                FieldInfo most = tracker.GetType().GetField("maxHitPoints", Any); float wanted = Mathf.Round(Figures.hits);
                if (most == null || Mathf.Approximately((float)most.GetValue(tracker), wanted)) return;
                most.SetValue(tracker, wanted);
                MethodInfo setup = tracker.GetType().GetMethod("SetupPrefab", Any, null, Type.EmptyTypes, null); if (setup != null) setup.Invoke(tracker, null);
            }
            catch (Exception e) { Debug.LogWarning("[KerbachGunDesigner] BDArmory's hit points could not be set: " + e.Message); }
        }

        IEnumerator DragCube()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            Rehang();
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes(); part.DragCubes.Cubes.Add(cube); part.DragCubes.ResetCubeWeights();
        }

        // a full drum's rounds are weighed as a resource, so they don't count twice
        float Tonnes { get { GunDesign d = made ?? Wanted; return (Figures.kg - (d.feed == "drum" ? d.drum * d.RoundWeight * d.Guns : 0)) / 1000; } }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Tonnes - defaultMass - Plates(false); }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor || OnShip ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return Figures.cost - defaultCost - Plates(true); }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
