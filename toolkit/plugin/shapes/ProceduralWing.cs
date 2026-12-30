// A wing drawn in the editor: ribs from root to tip, each with its own chord, place, height, twist and airfoil. Rebuilds its mesh, keeps attached parts on
// its skin, and gives the flight models their numbers: Ferram Aerospace's wing module (found by name only, so the mod loads without it) or KSP's own.
// The shape itself is in WingBuilder.cs and Airfoil.cs, the window in WingEditor.cs.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachProceduralWing : PartModule, IPartMassModifier, IPartCostModifier
    {
        const string Group = "kerbachShape", GroupTitle = "Shape";
        public const int MaxCuts = 8;
        public const float MostSpan = 40, MostChord = 20, MostOffset = 30, MostTwist = 30;

        [KSPField(isPersistant = true)] public float span = 3;              // root to tip, metres
        [KSPField(isPersistant = true)] public string ribs = "";            // WingStation.ToString of each, from the root, with ; between
        [KSPField(isPersistant = true)] public string notches = "";         // room for control surfaces: WingNotch.ToString of each, with ; between
        [KSPField(isPersistant = true)] public bool smooth;                 // curves through the ribs instead of straight stretches
        [KSPField(isPersistant = true)] public bool roundTip = true;
        [KSPField(isPersistant = true)] public bool oneFoil = true;         // every rib has the same airfoil (but its own thickness)
        [KSPField(isPersistant = true)] public float strength = 1;          // times the weight; Ferram lets a heavier wing bear more

        [KSPField(isPersistant = true)] public bool tank;                   // fuel between the spars
        [KSPField(isPersistant = true)] public float tankReach = .6f;       // from the root out to this share of the span
        [KSPField(isPersistant = true)] public string fuels = "LiquidFuel:1";       // the share of the tank that each fuel gets (FuelMix.cs)

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // set in the .cfg
        [KSPField] public float skinMass = .0135f;                          // t per m2 of skin (top and bottom), spars and ribs included
        [KSPField] public float skinCost = 45f;                             // funds per m2 of skin

        [KSPField] public float tankUse = .85f;                             // the share of the room between the spars that a tank can fill
        [KSPField] public float tankMass = .08f;                            // t per m3 a tank holds: kg per litre
        [KSPField] public float tankCost = 60;                              // funds per m3

        List<WingStation> stations;
        // where on the craft the part is, for a camouflage that runs on from part to part (SkinPaint.cs)
        [KSPField(isPersistant = true)] public string paintPlace = "";
        SkinPaint camouflage;
        SkinPaint Camouflage { get { return camouflage ?? (camouflage = new SkinPaint(part, true)); } }

        Mesh skinMesh, endsMesh;
        readonly List<MeshCollider> colliders = new List<MeshCollider>();   // one for each stretch
        readonly List<Mesh> hullMeshes = new List<Mesh>();
        WingShape built;                                                    // what the meshes show now
        WingBody body;
        float skinArea, settleTime, room;                                   // room: m3 between the spars, as far as the tank reaches
        Vector3 roomCentre;
        int mixed;                                                          // which of the craft's engines the tank was last filled for
        bool settling, leads;

        List<WingStation> Stations
        {
            get
            {
                if (stations != null) return stations;
                stations = new List<WingStation>();
                foreach (string text in ribs.Split(';'))
                {
                    WingStation rib = WingStation.Parse(text);
                    if (rib != null && stations.Count < MaxCuts + 2) stations.Add(rib);
                }
                if (stations.Count < 2) stations = Plain();
                Tidy();
                return stations;
            }
        }

        // the shape of a new part, as in tests/WingTests.cs
        internal static List<WingStation> Plain()
        {
            Airfoil foil = Airfoil.Naca("2412");
            return new List<WingStation> { new WingStation { at = 0, chord = 1.6f, foil = foil, thickness = .12f }, new WingStation { at = 1, chord = 1, back = .15f, foil = foil.Clone(), thickness = .12f } };
        }

        // sizes within bounds, the root's middle on the attachment point, and every cut between its neighbours with a little room
        void Tidy()
        {
            span = Mathf.Clamp(span, .1f, MostSpan); strength = Mathf.Clamp(strength, .1f, 5); tankReach = Mathf.Clamp(tankReach, .05f, 1);
            int n = stations.Count;
            stations[0].at = 0; stations[n - 1].at = 1;
            float room = Mathf.Min(Mathf.Max(.01f, .03f / span), .5f / n), back = stations[0].back, up = stations[0].up;
            for (int i = 0; i < n; i++)
            {
                WingStation s = stations[i];
                s.chord = Mathf.Clamp(s.chord, WingShape.LeastChord, MostChord); s.thickness = Mathf.Clamp(s.thickness, WingShape.LeastThickness, .5f);
                s.back = Mathf.Clamp(s.back - back, -MostOffset, MostOffset); s.up = Mathf.Clamp(s.up - up, -MostOffset, MostOffset); s.twist = Mathf.Clamp(s.twist, -MostTwist, MostTwist);
                if (i > 0 && i < n - 1) s.at = Mathf.Clamp(s.at, stations[i - 1].at + room, 1 - room * (n - 1 - i));
            }
        }

        void Store()
        {
            var text = new List<string>();
            foreach (WingStation s in stations) text.Add(s.ToString());
            ribs = string.Join(";", text.ToArray());
        }

        WingShape Wanted
        {
            get
            {
                var shape = new WingShape { span = span, smooth = smooth, roundTip = roundTip, notches = WingNotch.ParseAll(notches), fit = RootFit.Parse(rootFit) };
                foreach (WingStation s in Stations) shape.stations.Add(s.Clone());
                return shape;
            }
        }

        public override void OnStart(StartState state)
        {
            Rebuild();
            StartCoroutine(Started());
        }

        // when every module is up: Ferram works out its own numbers from the ones set in Rebuild; in flight KSP gets a drag cube of this shape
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
            WingEditor.Lost(this);
            if (camouflage != null) camouflage.Destroy();
            Destroy(skinMesh); Destroy(endsMesh);
            foreach (Mesh mesh in hullMeshes) Destroy(mesh);
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Shape...", groupName = Group, groupDisplayName = GroupTitle)]
        public void EditShape() { WingEditor.Open(this); }

        // ---- for the window

        /// <summary>With the fuel in it.</summary>
        public string WeightText { get { return (Mass + (tank ? FuelMix.Mass(part) : 0)).ToString("F3") + " t"; } }
        public int StationCount { get { return Stations.Count; } }
        public WingStation GetStation(int index) { return Stations[Mathf.Clamp(index, 0, Stations.Count - 1)].Clone(); }
        /// <summary>The shape as it stands on the craft now.</summary>
        public WingShape Shape { get { return built; } }
        public WingBody Body { get { return body; } }
        public bool IsShown { get { return built != null && part != null && Frame != null; } }
        /// <summary>The frame of the mesh. On a mirrored copy KSP turns this one upside down, so that the airfoil's top stays on top.</summary>
        public Transform Frame { get { return part.FindModelTransform("Skin"); } }

        public void SetStation(int index, WingStation station)
        {
            List<WingStation> all = Stations;
            all[index] = station.Clone();
            if (oneFoil) foreach (WingStation s in all) s.foil = station.foil.Clone();
            float shift = index == 0 ? station.back : 0;                    // a root that was pulled at one edge: its middle is the attachment point
            Edited(true, shift);
        }

        /// <summary>A new rib at this share of the span, shaped as the wing is there. Returns its number, or -1 if there are as many as allowed.</summary>
        public int AddCut(float at)
        {
            if (Stations.Count - 2 >= MaxCuts || at <= 0 || at >= 1) return -1;
            WingShape shape = Wanted.Ready();
            WingStation rib = shape.Rib(at);
            int next = stations.FindIndex(s => s.at > at);
            WingStation before = stations[next - 1], after = stations[next];
            rib.foil = (at - before.at < after.at - at ? before : after).foil.Clone();
            rib.thickness = before.thickness + (after.thickness - before.thickness) * (at - before.at) / (after.at - before.at);
            stations.Insert(next, rib);
            Edited();
            return next;
        }

        public void RemoveCut(int index)
        {
            if (index <= 0 || index >= Stations.Count - 1) return;
            stations.RemoveAt(index);
            Edited();
        }

        /// <summary>A whole new row of ribs, as from a ready-made outline.</summary>
        public void SetStations(List<WingStation> all) { stations = all; Edited(); }

        /// <summary>The whole shape of a ready-made one. Tank, strength and control surfaces stay, and so does "Conform to fuselage".</summary>
        public void Take(ReadyShape shape)
        {
            if (!conform && HasFit) FlatRoot();                             // that fit belonged to the old root
            span = shape.size; smooth = shape.smooth; roundTip = shape.roundTip;
            oneFoil = shape.ribs.TrueForAll(rib => rib.foil.ToString() == shape.ribs[0].foil.ToString());
            SetStations(shape.ribs.ConvertAll(rib => rib.Clone()));
        }

        /// <summary>The same with a new span too. The root may have moved back: returns how far, and the part goes along, so that the wing stays in its place.</summary>
        public float SetStations(List<WingStation> all, float newSpan)
        {
            float shift = all[0].back;
            stations = all; span = newSpan;
            Edited(true, shift);
            return shift;
        }

        UndoStep undoStep;
        /// <summary>Keeps the craft for Ctrl+Z when the window changes something.</summary>
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        /// <summary>After the window changed something: rebuild, and the part's copies in symmetry follow. shift: how far the root's middle moved back
        /// along the part; the part goes there, so that the rest of the wing stays in its place on the craft.</summary>
        public void Edited(bool copies = true, float shift = 0)
        {
            if (copies) Undo.Begin();
            List<WingStation> all = Stations;
            Tidy();
            Store();
            WingShape old = built, plain = Wanted.Ready();
            List<KerbachProceduralControl> fitted = Controls();
            foreach (KerbachProceduralControl control in fitted) control.Follow(plain);
            notches = Notches(fitted);
            Rebuild();
            if (shift != 0)
            {
                part.transform.position -= part.transform.up * shift;
                part.attPos0 = part.transform.localPosition;
            }
            if (old != null) MoveAttached(old, built);
            foreach (KerbachProceduralControl control in fitted) control.Refit();
            settleTime = .3f;                                               // wait until the hand rests: measuring the shape for the drag is slow
            leads |= copies;
            if (!settling) StartCoroutine(Settle());
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachProceduralWing>();
                if (module == null) continue;
                module.span = span; module.ribs = ribs; module.smooth = smooth; module.roundTip = roundTip; module.oneFoil = oneFoil; module.strength = strength;
                module.tank = tank; module.tankReach = tankReach; module.fuels = fuels; module.conform = conform;
                module.stations = null;
                module.Edited(false, shift);
            }
        }

        // ---- control surfaces in its trailing edge (ProceduralControl.cs). They tell the wing which room they need; the wing leaves it free

        internal List<KerbachProceduralControl> Controls()
        {
            var fitted = new List<KerbachProceduralControl>();
            foreach (Part child in part.children)
            {
                var control = child == null ? null : child.Modules.GetModule<KerbachProceduralControl>();
                if (control != null && control.onWing) fitted.Add(control);
            }
            fitted.Sort((a, b) => a.from.CompareTo(b.from));
            return fitted;
        }

        static string Notches(List<KerbachProceduralControl> fitted)
        {
            var text = new List<string>();
            foreach (KerbachProceduralControl control in fitted) text.Add(control.Notch.ToString());
            return string.Join(";", text.ToArray());
        }

        /// <summary>Opens and closes room in the trailing edge as control surfaces come, change and go.</summary>
        internal void MakeRoom()
        {
            string wanted = Notches(Controls());
            if (wanted == notches || built == null) return;
            notches = wanted;
            Rebuild();
            settleTime = .3f;
            if (!settling) StartCoroutine(Settle());
        }

        void LateUpdate() { if (body != null) Camouflage.Tend(!settling, asked => asked, ref paintPlace); }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsEditor) return;
            MakeRoom();
            WatchRoot();
            Balance();                                                      // the player may move the fuel slider in the right-click menu
        }

        void FixedUpdate() { if (HighLogic.LoadedSceneIsFlight && tank) Balance(); }

        // ---- the fuel tank

        /// <summary>What a tank in here holds, in m3.</summary>
        public float TankVolume { get { return room * tankUse; } }
        public float Share(string fuel) { return FuelMix.Share(fuels, fuel); }
        public void SetShare(string fuel, float share) { fuels = FuelMix.With(fuels, fuel, share); Edited(); }

        /// <summary>Fills the tank with what the craft's engines burn. Pressed again: for the next kind of engine. Returns what to tell the player.</summary>
        public string FillForEngines()
        {
            string before = fuels, said = FuelMix.ForEngines(ref fuels, ref mixed);
            if (fuels != before) Edited();
            return said;
        }

        float SkinMass { get { return SkinArea * skinMass * strength; } }

        // the centre of mass lies between skin and tank, and moves as the fuel is burnt
        void Balance()
        {
            if (body == null) return;
            float skin = SkinMass, full = tank ? TankVolume * tankMass + FuelMix.Mass(part) : 0;
            // these belong to the part, not to its model
            part.CoMOffset = Vector3.Scale((body.skinCentre * skin + roomCentre * full) / (skin + full), part.mirrorVector);
        }

        void Rebuild()
        {
            version++;
            built = Wanted;
            body = built.Build();
            skinArea = body.skinArea;
            Show("Skin", body.skin, ref skinMesh);
            Show("Ends", body.ends, ref endsMesh);
            Camouflage.Begin(); Camouflage.AddSkin(skinMesh, body.skin); Camouflage.Done();
            Collide();

            room = built.Tank(tankReach, out roomCentre);
            FuelMix.Fill(part, tank ? TankVolume : 0, fuels);
            Balance();
            Vector3 hand = part.mirrorVector;                               // these belong to the part, not to its model
            part.CoLOffset = part.CoPOffset = Vector3.Scale(body.quarter, hand);
            part.breakingForce = part.breakingTorque = Mathf.Max(100, 150 * body.area * strength);
            var lifting = part.Modules.GetModule<ModuleLiftingSurface>();
            if (lifting != null) lifting.deflectionLiftCoeff = body.area / 3.52f;       // KSP's own wings: 1 for 3.52 m2
            TellFerram(false);
            weightText = Mass.ToString("F3") + (tank ? " + " + FuelMix.Mass(part).ToString("F3") : "") + " t";
            part.UpdateMass();
            Undo.Remember();
        }

        void Collide() { Collide(part, body.hulls, colliders, hullMeshes); }

        internal static void Collide(Part part, List<MeshData> hulls, List<MeshCollider> colliders, List<Mesh> hullMeshes)
        {
            // a copy of the part (symmetry, Alt-drag) arrives with the shapes its original had
            if (colliders.Count == 0)
                foreach (Transform t in part.FindModelTransforms("Hull"))
                    if (t.GetComponent<MeshCollider>() != null) colliders.Add(t.GetComponent<MeshCollider>());
            while (colliders.Count > 0 && colliders.Count < hulls.Count)
            {
                GameObject copy = Instantiate(colliders[0].gameObject, colliders[0].transform.parent, false);
                copy.name = "Hull";
                colliders.Add(copy.GetComponent<MeshCollider>());
                colliders[colliders.Count - 1].isTrigger = false;       // KSP makes a part's first collider a trigger until its modules have started; a copy would stay one, and let everything through
            }
            while (colliders.Count > Mathf.Max(1, hulls.Count))
            {
                Destroy(colliders[colliders.Count - 1].gameObject);
                colliders.RemoveAt(colliders.Count - 1);
            }
            for (int i = 0; i < colliders.Count && i < hulls.Count; i++)
            {
                if (hullMeshes.Count <= i) hullMeshes.Add(new Mesh { name = "KerbachHull" });
                Mesh mesh = hullMeshes[i];
                mesh.Clear();
                mesh.SetVertices(hulls[i].vertices);
                mesh.SetTriangles(hulls[i].triangles, 0);
                mesh.RecalculateBounds();
                colliders[i].sharedMesh = null;
                colliders[i].convex = true;
                colliders[i].sharedMesh = mesh;
            }
        }

        void Show(string name, MeshData data, ref Mesh mesh) { Show(part, name, data, ref mesh); }

        internal static void Show(Part part, string name, MeshData data, ref Mesh mesh)
        {
            Transform t = part.FindModelTransform(name);
            MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>();
            if (filter == null) { Debug.LogError("[KerbachShapes] " + part.name + " has no mesh called " + name); return; }
            if (mesh == null) mesh = new Mesh { name = "Kerbach" + name };          // one per part: the model's own mesh is shared by all copies
            Fill(mesh, data);
            filter.sharedMesh = mesh;
        }

        internal static void Fill(Mesh mesh, MeshData data)
        {
            mesh.Clear();
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTangents(data.tangents);
            mesh.SetUVs(0, data.uv);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
        }

        // parts on the wing keep their share of its span and chord, and stay on its skin
        void MoveAttached(WingShape old, WingShape now)
        {
            Transform frame = Frame;
            foreach (Part child in part.children)
            {
                var control = child.Modules.GetModule<KerbachProceduralControl>();
                if (control != null && control.onWing) continue;                    // it fits itself
                AttachNode node = child.FindAttachNodeByPart(part) ?? child.srfAttachNode;
                if (node == null) continue;
                Vector3 at = frame.InverseTransformPoint(child.transform.TransformPoint(node.position));
                child.transform.position += frame.TransformVector(old.Move(at, now) - at);
                child.attPos0 = child.transform.localPosition;
            }
        }

        // ---- Ferram Aerospace. Its wing is a plain tapered one: it gets the numbers of the one with this wing's span, area and centre

        void TellFerram(bool workOut)
        {
            if (body == null) return;
            PartModule wing = Ferram(part);
            if (wing == null) return;
            double chord = body.MeanChord(span);
            Set(wing, "b_2", (double)span); Set(wing, "b_2_actual", (double)span);
            Set(wing, "MAC", chord); Set(wing, "MAC_actual", chord);
            Set(wing, "TaperRatio", (double)body.taper); Set(wing, "MidChordSweep", (double)body.sweep);
            Set(wing, "massMultiplier", strength);                          // only for what it bears: the weight is this module's (massOverride = 0)
            if (workOut) Call(wing, "StartInitialization");
        }

        internal static PartModule Ferram(Part part)
        {
            foreach (string name in new[] { "FARControllableSurface", "FARWingAerodynamicModel" }) if (part.Modules.Contains(name)) return part.Modules[name];
            return null;
        }

        internal static void Set(PartModule module, string field, object value)
        {
            FieldInfo info = module.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.FlattenHierarchy);
            if (info == null) Debug.LogWarning("[KerbachShapes] this Ferram has no " + field);
            else info.SetValue(module, value);
        }

        internal static void Call(PartModule module, string method)
        {
            MethodInfo info = module.GetType().GetMethod(method, System.Type.EmptyTypes);
            if (info == null) { Debug.LogWarning("[KerbachShapes] this Ferram has no " + method); return; }
            try { info.Invoke(module, null); }
            catch (System.Exception e) { Debug.LogException(e.InnerException ?? e); }
        }

        // once the hand rests: Ferram measures the shape again, and everything that listens hears that the craft changed
        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || leads && (Input.GetMouseButton(0) || WingEditor.IsMoving))      // one drag, however long, is one step to undo
            {
                settleTime -= Time.unscaledDeltaTime;
                yield return null;
            }
            settling = false;
            if (EditorLogic.RootPart != null)
            {
                TellFerram(true);
                part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            }
            bool lead = leads;
            leads = false;
            if (!lead || EditorLogic.fetch == null) yield break;            // the part that was changed speaks for its symmetry copies
            Undo.End();                                                         // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        float SkinArea { get { return skinArea > 0 ? skinArea : skinArea = Wanted.Build().skinArea; } }
        float Mass { get { return SkinMass + (tank ? TankVolume * tankMass : 0); } }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return SkinArea * skinCost + (tank ? TankVolume * tankCost + FuelMix.Cost(part) : 0) - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
