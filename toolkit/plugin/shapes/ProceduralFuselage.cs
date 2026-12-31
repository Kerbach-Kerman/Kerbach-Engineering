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
    public partial class KerbachProceduralFuselage : PartModule, IPartMassModifier, IPartCostModifier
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
        [KSPField(isPersistant = true)] public float frontSide;   // metres the end's middle stands off the part's axis, sideways and up
        [KSPField(isPersistant = true)] public float frontUp;
        [KSPField(isPersistant = true)] public float rearSide;
        [KSPField(isPersistant = true)] public float rearUp;
        // the loop cuts between the ends, from the rear: Station.ToString of each, with | between
        [KSPField(isPersistant = true)] public string cuts = "";
        [KSPField(isPersistant = true)] public bool smooth;      // a curve through the cuts instead of straight stretches

        // which ends the player shaped: 1 = rear, 2 = front, 3 = both. Those are left alone when the part is attached to another. -1 = a new part, or one
        // saved before this was kept
        [KSPField(isPersistant = true)] public int shaped = -1;

        [KSPField(guiActiveEditor = true, guiName = "Weight", groupName = Group, groupDisplayName = GroupTitle)]
        public string weightText = "";

        // where on the craft the part is, for a camouflage that runs on from part to part (SkinPaint.cs)
        [KSPField(isPersistant = true)] public string paintPlace = "";
        SkinPaint camouflage;
        System.Func<float, float> fit;
        internal SkinPaint Camouflage { get { return camouflage ?? (camouflage = new SkinPaint(part, false)); } }

        // set in the .cfg
        [KSPField] public float skinMass = .0135f;          // t per m2 of skin, frames and stringers included
        [KSPField] public float skinCost = 45f;             // funds per m2 of skin

        List<Station> stations;                             // rear end, cuts, front end: read from the fields above when first needed
        Mesh skinMesh, endsMesh;
        readonly List<MeshCollider> colliders = new List<MeshCollider>();       // one for each stretch between two stations, more where it is hollow
        readonly List<Mesh> hullMeshes = new List<Mesh>();
        SectionSize built;                                  // what the meshes show now
        bool isBuilt;
        List<Vector2[]> side = new List<Vector2[]>();
        float skinArea;                                     // 0 until measured
        float around;                                       // metres round the part, the mean of its outlines
        public float Around { get { MeasureOnce(); return around; } }
        float settleTime;
        bool settling, leads;

        List<Station> Stations
        {
            get
            {
                if (stations != null) return stations;
                if (shaped < 0) shaped = string.IsNullOrEmpty(frontProfile) && string.IsNullOrEmpty(rearProfile) && string.IsNullOrEmpty(cuts) ? 0 : 3;
                stations = new List<Station> { new Station { at = 0, width = rearWidth, height = rearHeight, rake = rearRake, side = rearSide, up = rearUp, outline = Outline.Parse(rearProfile) ?? Outline.Box(rearRoundness / 100) } };
                foreach (string text in cuts.Split('|'))
                {
                    Station cut = Station.Parse(text);
                    if (cut != null && stations.Count <= MaxCuts) stations.Add(cut);
                }
                stations.Add(new Station { at = 1, width = frontWidth, height = frontHeight, rake = frontRake, side = frontSide, up = frontUp, outline = Outline.Parse(frontProfile) ?? Outline.Box(frontRoundness / 100) });
                Tidy();
                return stations;
            }
        }

        public const int MaxCuts = 8;
        public const float MaxOffset = 10;

        // sizes within bounds, and every cut between its neighbours with a little room
        void Tidy()
        {
            length = Mathf.Clamp(length, .1f, 30);
            stations[0].at = 0; stations[stations.Count - 1].at = 1;
            float room = Mathf.Min(.02f, .5f / stations.Count);
            for (int i = 0; i < stations.Count; i++)
            {
                Station s = stations[i];
                s.LimitSize();
                s.side = Mathf.Clamp(s.side, -MaxOffset, MaxOffset); s.up = Mathf.Clamp(s.up, -MaxOffset, MaxOffset);
                if (i > 0 && i < stations.Count - 1) s.at = Mathf.Clamp(s.at, stations[i - 1].at + room, 1 - room * (stations.Count - 1 - i));
            }
        }

        // the stations back into the fields that are saved with the craft
        void Store()
        {
            Station rear = stations[0], front = stations[stations.Count - 1];
            rearRake = rear.rake; frontRake = front.rake;
            rearSide = rear.side; rearUp = rear.up; frontSide = front.side; frontUp = front.up;
            rearWidth = rear.width; rearHeight = rear.height; rearProfile = rear.outline.ToString();
            frontWidth = front.width; frontHeight = front.height; frontProfile = front.outline.ToString();
            var text = new List<string>();
            for (int i = 1; i < stations.Count - 1; i++) text.Add(stations[i].ToString());
            cuts = string.Join("|", text.ToArray());
        }

        KerbachBayDoors bay;
        /// <summary>The doors of a cargo or bomb bay, or null on a plain fuselage.</summary>
        public KerbachBayDoors Bay { get { return bay ?? (bay = part.Modules.GetModule<KerbachBayDoors>()); } }

        SectionSize Wanted
        {
            get
            {
                bool isOpen = hollow || Bay != null;          // a bay is always hollow
                var copy = new List<Station>();
                foreach (Station s in Stations) copy.Add(s.Clone());
                var size = new SectionSize { length = length, smooth = smooth, stations = copy, wall = isOpen ? Mathf.Clamp(wall, .005f, 2) : 0, openRear = IsOpen(false), openFront = IsOpen(true) };
                if (Bay != null) size.bay = Bay.Wanted(size.wall); else if (Fitted.Count > 0) size.fittings = Fitted.ConvertAll(f => f.Clone());
                size.joinedRear = rearJoined; size.joinedFront = frontJoined;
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
            if (camouflage != null) camouflage.Destroy();
            Destroy(skinMesh); Destroy(endsMesh); Destroy(glassMesh); Destroy(insideMesh);
            foreach (Mesh mesh in hullMeshes) Destroy(mesh);
        }

        void Changed(bool lead)
        {
            SectionSize old = built, now = Wanted;
            MoveAttached(old, now);
            Rebuild(true);
            settleTime = .3f;                               // wait until the slider rests: measuring the shape for the drag is slow
            leads |= lead;
            if (!settling) StartCoroutine(Settle());
        }

        [KSPEvent(guiActiveEditor = true, guiName = "Shape...", groupName = Group, groupDisplayName = GroupTitle)]
        public void EditShape() { ProfileEditor.Open(this); }

        public bool IsSideways { get { return Stations.Exists(s => s.side != 0) || Bay != null && Bay.IsSideways; } }
        public string WeightText { get { return weightText; } }
        public int StationCount { get { return Stations.Count; } }
        /// <summary>A copy of an end or cut, with the rake it really has: less than was set if the part has become too short for that.</summary>
        public Station GetStation(int index) { return Wanted.stations[Mathf.Clamp(index, 0, Stations.Count - 1)]; }

        /// <summary>The part from the side: the top and the belly at every ring, from the rear (see Body.side).</summary>
        public List<Vector2[]> Side { get { return side; } }

        /// <summary>A changed end or cut, from the shape window. Its rake stops where it would touch the outline before or after it.</summary>
        public void SetStation(int index, Station station, bool byHand = true)
        {
            if (index == 0 || index == Stations.Count - 1)
            {
                int end = index == 0 ? 1 : 2;
                shaped = byHand ? shaped | end : shaped & ~end;
            }
            station = station.Clone();
            float room = float.MaxValue;
            foreach (int n in new[] { index - 1, index + 1 })
                if (n >= 0 && n < Stations.Count)
                    room = Mathf.Min(room, Mathf.Abs(stations[n].at - station.at) * length - SectionSize.Apart - Mathf.Abs(Mathf.Tan(stations[n].rake * Mathf.Deg2Rad)) * stations[n].Tall);
            float most = Mathf.Min(SectionSize.MaxRake, Mathf.Atan(Mathf.Max(0, room) / station.Tall) * Mathf.Rad2Deg);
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
            stations.Insert(before + 1, new Station { at = (a.at + b.at) / 2, width = (a.width + b.width) / 2, height = (a.height + b.height) / 2, rake = (a.rake + b.rake) / 2, side = (a.side + b.side) / 2, up = (a.up + b.up) / 2, outline = a.outline.Clone() });
            Edited();
            return before + 1;
        }

        public void RemoveCut(int index)
        {
            if (index <= 0 || index >= Stations.Count - 1) return;
            stations.RemoveAt(index);
            Edited();
        }

        UndoStep undoStep;
        /// <summary>Keeps the craft for Ctrl+Z when the window changes something.</summary>
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        /// <summary>After the shape window changed something: rebuild, and the part's copies in symmetry follow.</summary>
        public void Edited(bool copies = true)
        {
            if (copies) Undo.Begin();
            List<Station> all = Stations;           // read from the fields first, if they were not yet
            Tidy();
            Store();
            if (isBuilt) Changed(copies);
            if (!copies) return;
            foreach (Part twin in part.symmetryCounterparts)
            {
                var module = twin.Modules.GetModule<KerbachProceduralFuselage>();
                if (module == null) continue;
                module.length = length; module.frontRake = frontRake; module.rearRake = rearRake; module.frontWidth = frontWidth; module.frontHeight = frontHeight; module.rearWidth = rearWidth; module.rearHeight = rearHeight;
                module.frontProfile = frontProfile; module.rearProfile = rearProfile; module.cuts = cuts; module.smooth = smooth; module.shaped = shaped;
                module.hollow = hollow; module.wall = wall; module.openRear = openRear; module.openFront = openFront; module.keepRearCap = keepRearCap; module.keepFrontCap = keepFrontCap; module.tank = tank; module.fuels = fuels; module.stations = null;
                module.fittings = part.symMethod == SymmetryMethod.Mirror ? Mirrored(Fitted) : fittings; module.fittingList = null;
                if (Bay != null && module.Bay != null) module.Bay.Copy(Bay, part.symMethod == SymmetryMethod.Mirror);
                module.frontUp = frontUp; module.rearUp = rearUp;
                float hand = part.symMethod == SymmetryMethod.Mirror ? -1 : 1;             // on the other side of the craft, sideways is the other way
                module.frontSide = hand * frontSide; module.rearSide = hand * rearSide;
                if (hand < 0)
                {
                    foreach (Station s in module.Stations) if (s.at > 0 && s.at < 1) s.side = -s.side;
                    module.Store();
                }
                module.Edited(false);
            }
        }

        /// <summary>The whole shape of a ready-made one. Fuel, windows and doors stay, and so does hollow, unless the shape is a duct. Its ends then count as
        /// shaped by hand, so that no neighbour changes them.</summary>
        public void Take(ReadyShape shape)
        {
            length = shape.size; smooth = shape.smooth; shaped = 3;
            if (shape.wall > 0) { hollow = true; wall = shape.wall; }
            stations = shape.stations.ConvertAll(s => s.Clone());
            Edited();
        }

        /// <summary>Not lying about unbuilt or on its way out: there is something to put handles on.</summary>
        public bool IsShown { get { return isBuilt && part != null; } }

        /// <summary>A new length, with one end staying where it is: the rear if the front is pulled. If the part hangs on another, that one stays.</summary>
        public void Stretch(float to, bool front)
        {
            float was = length;
            length = to;
            Edited();
            if (part.parent == null) part.transform.position += part.transform.TransformVector(new Vector3(0, (front ? 1 : -1) * (length - was) / 2, 0));
        }

        /// <summary>Matches every end that something is attached to and that the player has not shaped. Returns what to tell the player, or "".</summary>
        public string AutoMatch()
        {
            string said = "";
            int kept = Stations == null ? 0 : shaped;
            foreach (bool front in new[] { false, true })
            {
                AttachNode node = part.FindAttachNode(front ? "top" : "bottom");
                if (node != null && node.attachedPart != null && (kept & (front ? 2 : 1)) == 0) said = Match(front);
            }
            return said;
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

            // any other part: read from its skin
            if (found == null)
            {
                List<Vector2> cloud = Outline.AtJoint(Neighbour.Triangles(part, other, part.transform.worldToLocalMatrix), plane, side);
                if (cloud != null)
                {
                    Vector2 middle = GetStation(atFront ? Stations.Count - 1 : 0).Offset;       // where this end's node stands
                    for (int i = 0; i < cloud.Count; i++) cloud[i] -= middle;
                    found = Outline.Fit(cloud, out width, out height, true);
                }
            }
            if (found == null) return "Could not read the shape of " + other.partInfo.title + ".";
            Station was = GetStation(atFront ? Stations.Count - 1 : 0);
            SetStation(atFront ? Stations.Count - 1 : 0, new Station { at = atFront ? 1 : 0, side = was.side, up = was.up, width = width, height = height, rake = rake, outline = found }, false);
            return "Matched " + other.partInfo.title + ": " + width.ToString("0.###") + " m wide, " + height.ToString("0.###") + " m high.";
        }

        // coarse: its collision shapes run straight over hollows. For while it is being changed: following the hollows takes longer
        internal int version;                                   // counts the rebuilds, so that a wing fitted to this part sees a change (WingRoot.cs)

        void Rebuild(bool coarse = false)
        {
            version++;
            Body body = Wanted.Build(coarse);
            Weigh(body);
            side = body.side; across = body.across;
            Show("Skin", body.skin, ref skinMesh);
            Show("Ends", body.ends, ref endsMesh);
            Camouflage.Begin(); Camouflage.AddSkin(skinMesh, body.skin);        // the doors add themselves in Bay.Show

            // its collision shapes: one for each stretch, more where that is hollow. A copy of the part (symmetry, Alt-drag) arrives with the shapes its original had
            if (colliders.Count == 0)
                foreach (Transform t in part.FindModelTransforms("Hull"))
                    if (t.GetComponent<MeshCollider>() != null) colliders.Add(t.GetComponent<MeshCollider>());
            while (colliders.Count > 0 && colliders.Count < body.hulls.Count)
            {
                GameObject copy = Instantiate(colliders[0].gameObject, colliders[0].transform.parent, false);
                copy.name = "Hull";
                colliders.Add(copy.GetComponent<MeshCollider>());
                colliders[colliders.Count - 1].isTrigger = false;       // KSP makes a part's first collider a trigger until its modules have started; a copy would stay one, and let everything through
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
            if (Bay != null) Bay.Show(body.doors, now.Middle((Bay.rear + 1 - Bay.front) / 2), now.Reach);
            SetNode(part.FindAttachNode("top"), End(now, true), Mathf.Min(now.Front.width, now.Front.height));
            SetNode(part.FindAttachNode("bottom"), End(now, false), Mathf.Min(now.Rear.width, now.Rear.height));
            ShowFittings(body);
            Camouflage.Done();
            if (part.srfAttachNode != null)
                part.srfAttachNode.position = part.srfAttachNode.originalPosition = now.Belly;
            part.CoMOffset = body.skinCentre;
            FillTank();
            weightText = Mass.ToString("F3") + (tank ? " + " + FuelMass.ToString("F3") : "") + " t";
            part.UpdateMass();
            built = now;
            isBuilt = true;
            Undo.Remember();
        }

        // A skin whose picture covers more than a metre (its texture set says so with textureScale, 0.25 for 4 m) must go a whole number of times round
        // the part, or it breaks off at the seam. The same scale along the part, so nothing is squashed
        static readonly string[] Pictures = { "_MainTex", "_BumpMap", "_MetallicGlossMap", "_MaskTex" };
        float across, fittedAcross, asked = 1;
        Material fitted;
        Renderer skinRenderer;
        Vector2 fittedScale;

        void LateUpdate()
        {
            if (!isBuilt) return;
            if (HighLogic.LoadedSceneIsEditor) { WatchEnds(); WatchTurrets(); }
            if (Camouflage.Tend(!settling, fit ?? (fit = asked => asked < 1 ? ShapeBuilder.PictureScale(across, asked) : asked), ref paintPlace)) { fitted = null; return; }
            if (skinRenderer == null) { Transform t = part.FindModelTransform("Skin"); skinRenderer = t == null ? null : t.GetComponent<Renderer>(); }
            Material paint = skinRenderer == null ? null : skinRenderer.sharedMaterial;
            if (paint == null) return;
            Vector2 now = paint.mainTextureScale;
            if (paint == fitted && now == fittedScale && across == fittedAcross) return;
            if (paint != fitted || now != fittedScale) asked = now.x;           // another skin was put on
            fitted = paint; fittedAcross = across;
            fittedScale = asked < 1 ? Vector2.one * ShapeBuilder.PictureScale(across, asked) : now;
            if (fittedScale == now) return;
            foreach (string picture in Pictures) if (paint.HasProperty(picture)) paint.SetTextureScale(picture, fittedScale);
        }

        void Show(string name, MeshData data, ref Mesh mesh)
        {
            Transform t = part.FindModelTransform(name);
            MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>();
            if (filter == null) { Debug.LogError("[KerbachShapes] " + part.name + " has no mesh called " + name); return; }
            if (mesh == null) mesh = new Mesh { name = "Kerbach" + name };          // one per part: the model's own mesh is shared by all copies
            mesh.Clear();
            mesh.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(data.vertices);
            mesh.SetNormals(data.normals);
            mesh.SetTangents(data.tangents);
            mesh.SetUVs(0, data.uv);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
            filter.sharedMesh = mesh;
        }

        // the middle of an end: where its attachment node belongs
        static Vector3 End(SectionSize size, bool front)
        {
            Vector2 middle = (front ? size.Front : size.Rear).Offset;
            return new Vector3(middle.x, front ? size.length / 2 : -size.length / 2, middle.y);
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
            foreach (AttachNode node in part.attachNodes)
                if (node.id == "top") Push(node.attachedPart, End(now, true) - End(old, true));
                else if (node.id == "bottom") Push(node.attachedPart, End(now, false) - End(old, false));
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
            while (settleTime > 0 || leads && (Input.GetMouseButton(0) || ProfileEditor.IsMoving))         // one drag, however long, is one step to undo
            {
                settleTime -= Time.unscaledDeltaTime;
                yield return null;
            }
            settling = false;
            Rebuild();
            if (EditorLogic.RootPart != null)
                part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver);
            bool lead = leads;
            leads = false;
            if (!lead || EditorLogic.fetch == null) yield break;                // the part that was changed speaks for its symmetry copies
            Undo.End();                                                         // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        // KSP's own drag and floating work from a "drag cube", made from the model as it was when the game loaded: make it again for this shape.
        // Not needed in the editor. Ferram Aerospace measures the meshes by itself when a flight starts, after this module has built them.
        public void MeasureDrag() { StartCoroutine(DragCube()); }

        IEnumerator DragCube()
        {
            yield return null;
            while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part);
            part.DragCubes.ClearCubes();
            part.DragCubes.Cubes.Add(cube);
            part.DragCubes.ResetCubeWeights();
        }

        void MeasureOnce()
        {
            if (skinArea > 0) return;
            Body body = Wanted.Build(true);
            Weigh(body);
        }

        // doors are heavier and dearer than the skin they take the place of
        void Weigh(Body body)
        {
            skinArea = body.skinArea; inside = body.inside;
            around = body.Around;
            if (Bay != null) foreach (Door door in body.doors) skinArea += door.area * Bay.doorWeight;
        }

        float SkinArea { get { MeasureOnce(); return skinArea; } }
        float Mass { get { return SkinArea * skinMass + (tank ? TankVolume * tankMass : 0); } }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return Mass - defaultMass; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return HighLogic.LoadedSceneIsEditor ? ModifierChangeWhen.CONSTANTLY : ModifierChangeWhen.FIXED; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return SkinArea * skinCost + (tank ? TankVolume * tankCost + FuelCost : 0) - defaultCost; }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return GetModuleMassChangeWhen(); }
    }
}
