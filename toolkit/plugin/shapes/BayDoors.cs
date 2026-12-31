// The doors of a procedural cargo or bomb bay: their settings, and the moving of them. The opening and the doors' shapes come from BayBuilder.cs through
// KerbachProceduralFuselage, on the same part. KSP's own modules do the rest: ModuleAnimateGeneric opens and closes (button, action groups; BDArmory
// knows it too and opens the bay before it drops something out of it), ModuleCargoBay shields what is inside from the air. KSP's animation moves nothing
// but its own clock here; this module turns the doors by it.
// In the .cfg the order is: this module, the fuselage, ModuleAnimateGeneric (animationName = kerbachBay), ModuleCargoBay (DeployModuleIndex = its place).
using System.Collections;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachBayDoors : PartModule
    {
        const string Clip = "kerbachBay";

        [KSPField(isPersistant = true)] public float place;             // the opening's middle, as a share of the way round: 0 = belly, .5 = top
        [KSPField(isPersistant = true)] public float width = .3f;       // the opening, as a share of the way round
        [KSPField(isPersistant = true)] public float rear = .06f;       // shares of the length that stay closed behind and in front of it
        [KSPField(isPersistant = true)] public float front = .06f;
        [KSPField(isPersistant = true)] public int kind;                // Bay.Pair and so on
        [KSPField(isPersistant = true)] public int rows = 1;
        [KSPField(isPersistant = true)] public float opens = 95;        // degrees
        [KSPField(isPersistant = true)] public float seconds = 1.8f;    // to open. BDArmory gives a bay 2 seconds before it lets go

        [KSPField(isPersistant = true)] public float split = .6f;       // doors at the end, a ramp with a door above it: how much of the opening's height the ramp is
        [KSPField(isPersistant = true)] public float opensTop = 95;     // degrees, for that upper door

        [KSPField] public bool atEnd;                                   // the doors close the rear end (EndDoorBuilder.cs): kind is an EndKind, width the share of its height that opens
        [KSPField] public float doorWeight = 1.5f;                      // how much heavier and dearer than plain skin: two skins, ribs, hinges, jacks

        KerbachProceduralFuselage fuselage;
        ModuleAnimateGeneric mover;
        readonly List<Transform> panels = new List<Transform>();
        readonly List<Mesh> meshes = new List<Mesh>();
        List<Door> doors = new List<Door>();
        MeshRenderer skin;
        float shown = -1;                                               // how far open the doors stand now, 0 to 1

        public Bay Wanted(float wall) { return new Bay { place = place, width = width, from = rear, to = 1 - front, kind = kind, rows = rows, thick = wall * .75f, atEnd = atEnd, split = split }; }

        /// <summary>Whether its mirror image is another bay than itself.</summary>
        public bool IsSideways { get { return atEnd ? kind == EndKind.HingeLeft || kind == EndKind.HingeRight : kind == Bay.HingeLeft || kind == Bay.HingeRight || Mathf.Abs(Mathf.Repeat(place * 2 + .5f, 1) - .5f) > .001f; } }

        /// <summary>Takes over another bay's settings, mirrored if that one is on the other side of the craft.</summary>
        public void Copy(KerbachBayDoors from, bool mirrored)
        {
            place = mirrored ? Mathf.Repeat(1 - from.place, 1) : from.place;
            int left = atEnd ? EndKind.HingeLeft : Bay.HingeLeft, right = atEnd ? EndKind.HingeRight : Bay.HingeRight;
            kind = mirrored && from.kind == left ? right : mirrored && from.kind == right ? left : from.kind;
            split = from.split; opensTop = from.opensTop;
            width = from.width; rear = from.rear; front = from.front; rows = from.rows; opens = from.opens;
            if (seconds != from.seconds) { seconds = from.seconds; MakeClip(); }
            shown = -1;
        }

        public override void OnStart(StartState state)
        {
            fuselage = part.Modules.GetModule<KerbachProceduralFuselage>();
            mover = part.Modules.GetModule<ModuleAnimateGeneric>();
            MakeClip();                                                 // before KSP's module looks for it
            if (mover != null) mover.OnStop.Add(Stopped);
            // an end that is open must have something on it, or the bay is not closed
            var cargo = part.Modules.GetModule<ModuleCargoBay>();
            if (cargo != null && fuselage != null) { cargo.nodeOuterForeID = fuselage.IsOpen(true) ? "top" : ""; cargo.nodeOuterAftID = fuselage.IsOpen(false) && !atEnd ? "bottom" : ""; }
            if (HighLogic.LoadedSceneIsFlight && cargo != null) StartCoroutine(TellWeapons(cargo));
        }

        // BDArmory opens a bay only for a bomb or missile whose own switch "In cargo bay" is on. It turns that on when a flight starts, but only for what is
        // shielded by then, and KSP shields what is in a bay half a second later. So the bay does it. Once for each: the player may switch it off again.
        // The switch is found by name, so that this works without BDArmory too.
        IEnumerator TellWeapons(ModuleCargoBay cargo)
        {
            var told = new HashSet<Part>();
            var pause = new WaitForSeconds(.5f);
            while (true)
            {
                yield return pause;
                if (vessel == null || !vessel.loaded || vessel.packed) continue;
                foreach (Part one in vessel.parts)
                {
                    if (!one.airstreamShields.Contains(cargo) || !told.Add(one)) continue;
                    foreach (PartModule module in one.Modules)
                    {
                        BaseField inside = module.Fields["inCargoBay"];
                        if (inside != null && inside.FieldInfo.FieldType == typeof(bool)) inside.SetValue(true, module);
                    }
                }
            }
        }

        void OnDestroy()
        {
            if (mover != null && mover.OnStop != null) mover.OnStop.Remove(Stopped);
            foreach (Mesh mesh in meshes) Destroy(mesh);
        }

        // an animation that takes as long as the doors do and moves nothing anyone sees
        void MakeClip()
        {
            Transform model = part.partTransform.Find("model");
            if (model == null) return;
            Transform clock = model.Find("BayClock");
            if (clock == null) { clock = new GameObject("BayClock").transform; clock.SetParent(model, false); }
            Animation player = clock.GetComponent<Animation>();
            if (player == null) player = clock.gameObject.AddComponent<Animation>();
            float time = Mathf.Clamp(seconds, .2f, 30);
            AnimationState old = player[Clip];
            if (old != null)
            {
                if (Mathf.Abs(old.length - time) < .001f) return;
                player.Stop(); player.RemoveClip(Clip);
            }
            var clip = new AnimationClip { name = Clip, legacy = true, wrapMode = WrapMode.Once };
            clip.SetCurve("", typeof(Transform), "localPosition.x", AnimationCurve.Linear(0, 0, time, .001f));
            player.playAutomatically = false; player.cullingType = AnimationCullingType.AlwaysAnimate;
            player.AddClip(clip, Clip);
            AnimationState now = player[Clip];
            now.speed = 0; now.enabled = true; now.weight = 1;
            if (mover != null) { now.layer = mover.layer; now.normalizedTime = mover.animTime; }
        }

        public void SetSeconds(float to) { seconds = to; MakeClip(); }

        public bool IsMoving { get { return mover != null && mover.GetAnimation() != null && mover.IsMoving(); } }
        public bool IsOpen { get { return mover != null && !mover.animSwitch; } }

        /// <summary>Opens or closes, together with the part's copies in symmetry.</summary>
        public void Toggle()
        {
            if (mover == null || IsMoving) return;
            bool open = !IsOpen;
            mover.Toggle();
            foreach (Part twin in part.symmetryCounterparts)
            {
                var other = twin.Modules.GetModule<KerbachBayDoors>();
                if (other != null && other.IsOpen != open && !other.IsMoving) other.mover.Toggle();
            }
        }

        /// <summary>New doors from the shape builder. They keep standing as far open as they were.</summary>
        internal void Show(List<Door> made, Vector3 middle, float reach)
        {
            doors = made;
            if (fuselage == null) fuselage = part.Modules.GetModule<KerbachProceduralFuselage>();
            Transform[] skins = part.FindModelTransforms("Skin");
            if (skins.Length == 0) return;
            skin = skins[0].GetComponent<MeshRenderer>();

            // the model, or the part this is a copy of, came with doors: take those first
            if (panels.Count == 0) panels.AddRange(part.FindModelTransforms("BayDoor"));
            bool fresh = panels.Count != made.Count;
            while (panels.Count > made.Count) { Remove(panels[panels.Count - 1]); panels.RemoveAt(panels.Count - 1); }
            while (panels.Count < made.Count)
            {
                var panel = new GameObject("BayDoor", typeof(MeshFilter), typeof(MeshRenderer));
                panel.layer = skin.gameObject.layer;
                panel.transform.SetParent(skins[0].parent, false);
                panels.Add(panel.transform);
            }
            int used = 0;
            for (int i = 0; i < made.Count; i++)
            {
                Door door = made[i]; Transform panel = panels[i];
                Mesh mesh = NextMesh(ref used);
                mesh.SetVertices(door.mesh.vertices.ConvertAll(v => v - door.pivot));
                mesh.SetNormals(door.mesh.normals); mesh.SetTangents(door.mesh.tangents); mesh.SetUVs(0, door.mesh.uv); mesh.SetTriangles(door.mesh.triangles, 0);
                mesh.RecalculateBounds();
                panel.GetComponent<MeshFilter>().sharedMesh = mesh;
                fuselage.Camouflage.Add(door.mesh);

                var shapes = new List<MeshCollider>(panel.GetComponentsInChildren<MeshCollider>(true));
                fresh |= shapes.Count != door.hulls.Count;
                while (shapes.Count > door.hulls.Count) { Remove(shapes[shapes.Count - 1].transform); shapes.RemoveAt(shapes.Count - 1); }
                while (shapes.Count < door.hulls.Count)
                {
                    var shape = new GameObject("DoorHull");
                    shape.layer = skin.gameObject.layer;
                    shape.transform.SetParent(panel, false);
                    shapes.Add(shape.AddComponent<MeshCollider>());
                }
                for (int k = 0; k < shapes.Count; k++)
                {
                    Mesh hull = NextMesh(ref used);
                    hull.SetVertices(door.hulls[k].vertices.ConvertAll(v => v - door.pivot)); hull.SetTriangles(door.hulls[k].triangles, 0);
                    hull.RecalculateBounds();
                    shapes[k].transform.localPosition = Vector3.zero; shapes[k].transform.localRotation = Quaternion.identity;
                    shapes[k].sharedMesh = null; shapes[k].convex = true; shapes[k].sharedMesh = hull;
                }
            }
            for (int i = meshes.Count - 1; i >= used; i--) { Destroy(meshes[i]); meshes.RemoveAt(i); }
            Pose(shown < 0 ? mover == null ? 0 : mover.animTime : shown);
            Paint();
            if (fresh) part.RefreshHighlighter();                       // KSP keeps a list of what lights up
            if (fresh && HighLogic.LoadedSceneIsFlight) part.ScheduleSetCollisionIgnores();

            // where KSP looks for things in the bay
            var cargo = part.Modules.GetModule<ModuleCargoBay>();
            if (cargo != null) { cargo.SetLookupCenter(middle); cargo.SetLookupRadius(reach); }
        }

        Mesh NextMesh(ref int used)
        {
            if (used == meshes.Count) meshes.Add(new Mesh { name = "KerbachDoor" });
            Mesh mesh = meshes[used++];
            mesh.Clear();
            return mesh;
        }

        // Destroy waits until the end of the frame: until then it must not be found or hit
        static void Remove(Transform old) { old.name = "Gone"; old.gameObject.SetActive(false); old.SetParent(null, false); Destroy(old.gameObject); }

        void Pose(float open)
        {
            shown = open;
            for (int i = 0; i < panels.Count && i < doors.Count; i++)
            {
                Door door = doors[i];
                float to = door.second ? opensTop : opens;
                Quaternion turned = Quaternion.AngleAxis(door.Angle(open, to), door.axis);
                Vector3 at = door.pivot;
                if (door.on != null)                                    // the lower half of a folding door goes along with the upper one
                {
                    Quaternion with = Quaternion.AngleAxis(door.on.Angle(open, to), door.on.axis);
                    turned = with * turned; at = door.on.pivot + with * (at - door.on.pivot);
                }
                panels[i].localPosition = at;
                panels[i].localRotation = turned;
                panels[i].localScale = Vector3.one;
            }
        }

        /// <summary>Where a door's mesh stands when the doors are shut. False if this is none of the doors.</summary>
        internal bool ShutPlace(Transform panel, out Matrix4x4 place)
        {
            int i = panels.IndexOf(panel);
            bool known = i >= 0 && i < doors.Count;
            place = known ? panel.parent.localToWorldMatrix * Matrix4x4.Translate(doors[i].pivot) : Matrix4x4.identity;
            return known;
        }

        // the doors wear what the skin wears, also after a change of paint
        void Paint()
        {
            if (skin == null) return;
            foreach (Transform panel in panels)
            {
                var renderer = panel.GetComponent<MeshRenderer>();
                if (renderer.sharedMaterial != skin.sharedMaterial) renderer.sharedMaterial = skin.sharedMaterial;
            }
        }

        void LateUpdate()
        {
            if (mover == null || panels.Count == 0 || mover.GetAnimation() == null) return;
            float open = Mathf.Clamp01(IsMoving ? mover.GetState().normalizedTime : mover.animTime);
            if (open != shown) Pose(open);
            Paint();
        }

        // the doors stand still again: the shape in the wind is another now. Only a frame later, when they are where they belong
        void Stopped(float at) { if (isActiveAndEnabled) StartCoroutine(Measure()); }

        IEnumerator Measure()
        {
            yield return null;
            yield return null;
            part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);         // Ferram Aerospace
            if (HighLogic.LoadedSceneIsFlight && fuselage != null) fuselage.MeasureDrag();
        }
    }
}
