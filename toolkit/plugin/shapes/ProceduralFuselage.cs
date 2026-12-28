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
        [KSPField(isPersistant = true)] public float frontRake;   // degrees the end leans: its top forward (+) or back (-)
        [KSPField(isPersistant = true)] public float rearRake;
        // the loop cuts between the ends, from the rear: Station.ToString of each, with | between
        [KSPField(isPersistant = true)] public string cuts = "";
        [KSPField(isPersistant = true)] public bool smooth;      // a curve through the cuts instead of straight stretches

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // set in the .cfg
        [KSPField] public float skinMass = .0135f;          // t per m2 of skin, frames and stringers included
        [KSPField] public float skinCost = 45f;             // funds per m2 of skin

        List<Station> stations;                             // rear end, cuts, front end: read from the fields above when first needed
        Mesh skinMesh, endsMesh;
        readonly List<MeshCollider> colliders = new List<MeshCollider>();       // one for each stretch between two stations
        readonly List<Mesh> hullMeshes = new List<Mesh>();
        SectionSize built;                                  // what the meshes show now
        bool isBuilt;
        List<Vector2[]> side = new List<Vector2[]>();
        float skinArea;                                     // 0 until measured
        float settleTime;
        bool settling;

        List<Station> Stations
        {
            get
            {
                if (stations != null) return stations;
                stations = new List<Station> { new Station { at = 0, width = rearWidth, height = rearHeight, rake = rearRake, outline = Outline.Parse(rearProfile) ?? Outline.Box(rearRoundness / 100) } };
                foreach (string text in cuts.Split('|'))
                {
                    Station cut = Station.Parse(text);
                    if (cut != null && stations.Count <= MaxCuts) stations.Add(cut);
                }
                stations.Add(new Station { at = 1, width = frontWidth, height = frontHeight, rake = frontRake, outline = Outline.Parse(frontProfile) ?? Outline.Box(frontRoundness / 100) });
                Tidy();
                return stations;
            }
        }

        public const int MaxCuts = 8;

        // sizes within bounds, and every cut between its neighbours with a little room
        void Tidy()
        {
            length = Mathf.Clamp(length, .1f, 30);
            stations[0].at = 0; stations[stations.Count - 1].at = 1;
            float room = Mathf.Min(.02f, .5f / stations.Count);
            for (int i = 0; i < stations.Count; i++)
            {
                Station s = stations[i];
                s.width = Mathf.Clamp(s.width, .05f, 15); s.height = Mathf.Clamp(s.height, .05f, 15);
                if (i > 0 && i < stations.Count - 1) s.at = Mathf.Clamp(s.at, stations[i - 1].at + room, 1 - room * (stations.Count - 1 - i));
            }
        }

        // the stations back into the fields that are saved with the craft
        void Store()
        {
            Station rear = stations[0], front = stations[stations.Count - 1];
            rearRake = rear.rake; frontRake = front.rake;
            rearWidth = rear.width; rearHeight = rear.height; rearProfile = rear.outline.ToString();
            frontWidth = front.width; frontHeight = front.height; frontProfile = front.outline.ToString();
            var text = new List<string>();
            for (int i = 1; i < stations.Count - 1; i++) text.Add(stations[i].ToString());
            cuts = string.Join("|", text.ToArray());
        }

        SectionSize Wanted
        {
            get
            {
                var copy = new List<Station>();
                foreach (Station s in Stations) copy.Add(s.Clone());
                var size = new SectionSize { length = length, smooth = smooth, stations = copy };
                size.LimitRake();                           // only in the copy: a part made short for a moment gets its rake back
                return size;
            }
        }

        public override void OnStart(StartState state)
        {
            Rebuild();
            if (HighLogic.LoadedSceneIsFlight) StartCoroutine(DragCube());
        }

        void OnDestroy()
        {
            ProfileEditor.Lost(this);
            Destroy(skinMesh); Destroy(endsMesh);
            foreach (Mesh mesh in hullMeshes) Destroy(mesh);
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

        public string WeightText { get { return weightText; } }
        public int StationCount { get { return Stations.Count; } }
        /// <summary>A copy of an end or cut, with the rake it really has: less than was set if the part has become too short for that.</summary>
        public Station GetStation(int index) { return Wanted.stations[Mathf.Clamp(index, 0, Stations.Count - 1)]; }

        /// <summary>The part from the side: the top and the belly at every ring, from the rear (see Body.side).</summary>
        public List<Vector2[]> Side { get { return side; } }

        /// <summary>A changed end or cut, from the shape window. Its rake stops where it would touch the outline before or after it.</summary>
        public void SetStation(int index, Station station)
        {
            station = station.Clone();
            float room = float.MaxValue;
            foreach (int n in new[] { index - 1, index + 1 })
                if (n >= 0 && n < Stations.Count)
                    room = Mathf.Min(room, Mathf.Abs(stations[n].at - station.at) * length - SectionSize.Apart - Mathf.Abs(Mathf.Tan(stations[n].rake * Mathf.Deg2Rad)) * stations[n].height / 2);
            float most = Mathf.Min(SectionSize.MaxRake, Mathf.Atan(Mathf.Max(0, room) / (station.height / 2)) * Mathf.Rad2Deg);
            if (station.rake == GetStation(index).rake) station.rake = stations[index].rake;       // not touched: keep what was set
            else station.rake = Mathf.Clamp(station.rake, -most, most);
            stations[index] = station;
            Edited();
        }

        /// <summary>A new cut halfway between this station and the next (or the one before, at the front end), shaped as the skin is there.
        /// Returns its number, or -1 if there are as many as allowed.</summary>
        public int AddCut(int index)
        {
            if (Stations.Count - 2 >= MaxCuts) return -1;
            int before = Mathf.Clamp(index, 0, stations.Count - 2);
            Station a = stations[before], b = stations[before + 1];
            stations.Insert(before + 1, new Station { at = (a.at + b.at) / 2, width = (a.width + b.width) / 2, height = (a.height + b.height) / 2, rake = (a.rake + b.rake) / 2, outline = a.outline.Clone() });
            Edited();
            return before + 1;
        }

        public void RemoveCut(int index)
        {
            if (index <= 0 || index >= Stations.Count - 1) return;
            stations.RemoveAt(index);
            Edited();
        }

        /// <summary>After the shape window changed something: rebuild, and the part's copies in symmetry follow.</summary>
        public void Edited(bool copies = true)
        {
            List<Station> all = Stations;           // read from the fields first, if they were not yet
            Tidy();
            Store();
            if (isBuilt) Changed();
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachProceduralFuselage>();
                if (module == null) continue;
                module.length = length; module.frontRake = frontRake; module.rearRake = rearRake; module.frontWidth = frontWidth; module.frontHeight = frontHeight; module.rearWidth = rearWidth; module.rearHeight = rearHeight;
                module.frontProfile = frontProfile; module.rearProfile = rearProfile; module.cuts = cuts; module.smooth = smooth; module.stations = null;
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
            Outline found = null; float width = 0, height = 0, rake = 0;

            // another of these parts, in line with this one: its own outline, exactly
            var same = other.Modules.GetModule<KerbachProceduralFuselage>();
            AttachNode theirs = other.FindAttachNodeByPart(part);
            float along = Vector3.Dot(other.transform.up, part.transform.up), across = Vector3.Dot(other.transform.right, part.transform.right);
            if (same != null && theirs != null && (theirs.id == "top" || theirs.id == "bottom") && Mathf.Abs(along) > .999f && Mathf.Abs(across) > .999f)
            {
                Station end = same.GetStation(theirs.id == "top" ? same.StationCount - 1 : 0);
                found = end.outline; width = end.width; height = end.height; rake = end.rake * Mathf.Sign(across);
                if (along * across < 0)                         // turned belly up against this one: the outline upside down
                {
                    found = new Outline();
                    for (int i = end.outline.points.Count - 1; i >= 0; i--) found.Add(end.outline.points[i].x, -end.outline.points[i].y, end.outline.rounding[i]);
                }
            }

            // any other part: the skin that a plane just beyond the joint cuts, followed back to the joint itself, so that a canopy fairing
            // that starts to rise right at the joint, an intake or a fin further along stays out of it. Some parts have a narrow rim at the very
            // end: if the cut is larger all round a little deeper and then stays the same, that is the part's real size; if it grows on one
            // side only, or keeps growing, the first cut is right
            if (found == null)
            {
                var triangles = new List<Vector3>();
                Matrix4x4 toMe = part.transform.worldToLocalMatrix;
                foreach (MeshFilter filter in other.GetComponentsInChildren<MeshFilter>(false))
                {
                    Mesh mesh = filter.sharedMesh;
                    Renderer renderer = filter.GetComponent<Renderer>();
                    if (mesh == null || !mesh.isReadable || renderer == null || !renderer.enabled) continue;
                    if (filter.GetComponentInParent<Part>() != other) continue;                 // a part attached to it in turn
                    Matrix4x4 m = toMe * filter.transform.localToWorldMatrix;
                    Vector3[] vertices = mesh.vertices;
                    foreach (int index in mesh.triangles) triangles.Add(m.MultiplyPoint3x4(vertices[index]));
                }
                var depths = new[] { .01f, .03f, .05f, .1f, .2f, .4f };
                var outlines = new Outline[depths.Length]; var widths = new float[depths.Length]; var heights = new float[depths.Length];
                int first = -1;
                for (int d = 0; d < depths.Length && (first < 0 || d < 3); d++)
                {
                    List<Vector2> cloud = Outline.Cut(triangles, plane + side * depths[d], plane);
                    if (cloud.Count >= 6) outlines[d] = Outline.Fit(cloud, out widths[d], out heights[d]);
                    if (outlines[d] != null && first < 0) first = d;
                }
                if (first >= 0)
                {
                    int use = first;
                    if (first == 0 && outlines[1] != null && outlines[2] != null && widths[1] > widths[0] * 1.005f && heights[1] > heights[0] * 1.005f
                        && Mathf.Abs(widths[2] - widths[1]) < .01f * widths[1] && Mathf.Abs(heights[2] - heights[1]) < .01f * heights[1]) use = 1;
                    found = outlines[use]; width = widths[use]; height = heights[use];
                }
            }
            if (found == null) return "Could not read the shape of " + other.partInfo.title + ".";
            SetStation(atFront ? Stations.Count - 1 : 0, new Station { at = atFront ? 1 : 0, width = width, height = height, rake = rake, outline = found });
            return "Matched " + other.partInfo.title + ": " + width.ToString("0.###") + " m wide, " + height.ToString("0.###") + " m high.";
        }

        void Rebuild()
        {
            Body body = Wanted.Build();
            skinArea = body.skinArea;
            side = body.side;
            Show("Skin", body.skin, ref skinMesh);
            Show("Ends", body.ends, ref endsMesh);

            // a collision shape for each stretch. A copy of the part (symmetry, Alt-drag) arrives with the shapes its original had
            if (colliders.Count == 0)
                foreach (Transform t in part.FindModelTransforms("Hull"))
                    if (t.GetComponent<MeshCollider>() != null) colliders.Add(t.GetComponent<MeshCollider>());
            while (colliders.Count > 0 && colliders.Count < body.hulls.Count)
            {
                GameObject copy = Instantiate(colliders[0].gameObject, colliders[0].transform.parent, false);
                copy.name = "Hull";
                colliders.Add(copy.GetComponent<MeshCollider>());
            }
            while (colliders.Count > Mathf.Max(1, body.hulls.Count))
            {
                Destroy(colliders[colliders.Count - 1].gameObject);
                colliders.RemoveAt(colliders.Count - 1);
            }
            for (int i = 0; i < colliders.Count && i < body.hulls.Count; i++)
            {
                if (hullMeshes.Count <= i) hullMeshes.Add(new Mesh { name = "KerbachHull" });
                Mesh mesh = hullMeshes[i];
                mesh.Clear();
                mesh.SetVertices(body.hulls[i].vertices);
                mesh.SetTriangles(body.hulls[i].triangles, 0);
                mesh.RecalculateBounds();
                colliders[i].sharedMesh = null;
                colliders[i].convex = true;
                colliders[i].sharedMesh = mesh;
            }

            SectionSize now = Wanted;
            SetNode(part.FindAttachNode("top"), new Vector3(0, length / 2, 0), Mathf.Min(now.Front.width, now.Front.height));
            SetNode(part.FindAttachNode("bottom"), new Vector3(0, -length / 2, 0), Mathf.Min(now.Rear.width, now.Rear.height));
            if (part.srfAttachNode != null)
                part.srfAttachNode.position = part.srfAttachNode.originalPosition = now.Belly;
            part.CoMOffset = body.skinCentre;
            weightText = Mass.ToString("F3") + " t";
            part.UpdateMass();
            built = now;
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
