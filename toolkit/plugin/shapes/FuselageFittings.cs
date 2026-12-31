// The windows, blisters and turret spots of a procedural fuselage: what is saved with the craft, and the attachment points for the guns and turrets on
// them. Their shapes are in Fittings.cs, their part of the Shape window in FittingEditor.cs. Not on a part with bay doors.
// The attachment points mount1 to mount8 stand in the part's .cfg, because KSP finds what hangs on them by their names; those not in use are hidden.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachProceduralFuselage
    {
        [KSPField(isPersistant = true)] public string fittings = "";      // Fitting.Join; empty = none

        List<Fitting> fittingList;                          // read from the field above when first needed
        List<Fitting> Fitted { get { return fittingList ?? (fittingList = Fitting.ParseAll(fittings)); } }
        List<Spot> spots = new List<Spot>();
        ShapeBuilder.Grid plain;                            // the skin without them, to find the place under the pointer
        Mesh glassMesh, insideMesh;

        public bool CanFit { get { return Bay == null && part.FindAttachNode("mount1") != null; } }
        public int FittingCount { get { return Fitted.Count; } }
        public Fitting GetFitting(int index) { return Fitted[index].Clone(); }
        /// <summary>Where they came to stand, copies too.</summary>
        public List<Spot> Spots { get { return spots; } }

        /// <summary>False if there is no attachment point left for a gun or turret on it.</summary>
        public bool SetFitting(int index, Fitting fitting) { Fitted[index] = fitting.Clone(); return StoreFittings(); }

        /// <summary>A new one near a share of the length, where there is room for it. Returns its number, or -1 if there are as many as allowed.</summary>
        public int AddFitting(Fitting fitting)
        {
            if (Fitted.Count >= Fitting.Most) return -1;
            fitting = fitting.Clone(); fitting.Tidy();
            Fitted.Add(fitting);
            if (fitting.end > 0) { StoreFittings(); return Fitted.Count - 1; }
            float wanted = fitting.at; int added = Fitted.Count - 1;
            // a little further forward, a little further back, and so on
            foreach (float by in new[] { 0, .12f, -.12f, .24f, -.24f, .36f, -.36f })
            {
                fitting.at = wanted + by;
                if (fitting.at > .05f && fitting.at < .95f && !Wanted.Build(true).spots.Exists(s => s.fitting == added && !s.fits)) break;
                fitting.at = wanted;
            }
            StoreFittings();
            return added;
        }

        public void RemoveFitting(int index) { Fitted.RemoveAt(index); StoreFittings(); }

        bool StoreFittings()
        {
            foreach (Fitting f in Fitted) f.Tidy();
            bool enough = Fitting.Number(Fitted);
            FitTurrets();
            fittings = Fitting.Join(Fitted);
            Edited();
            return enough;
        }

        // ---- a turret spot takes the width of the turret on it: too narrow and the turret's collar comes through the fairing, too wide and a gap shows round it

        // the collar of our turrets by the name of its mesh, and what was found on a part
        static readonly string[] Collars = { "TurretRing", "SperryRing", "Core" };
        static readonly Dictionary<Part, MeshFilter> collars = new Dictionary<Part, MeshFilter>();

        // 0 for whatever has no collar of a turret's size, such as an open gun mount
        internal static float CollarOf(Part turret, Transform measure)
        {
            if (turret == null || turret.partInfo == null || !turret.partInfo.name.EndsWith("turret")) return 0;
            Transform told = turret.FindModelTransform("SpotRing");      // a turret without a ring says how wide its spot must be, by how far this stands from the middle
            if (told != null) return told.localPosition.magnitude * Mathf.Abs(told.parent.lossyScale.x / measure.lossyScale.x);
            MeshFilter found;
            if (!collars.TryGetValue(turret, out found) || found == null)
            {
                found = null;
                foreach (string name in Collars)
                {
                    Transform t = found == null ? turret.FindModelTransform(name) : null;
                    if (t != null) found = t.GetComponent<MeshFilter>();
                }
                if (found == null || found.sharedMesh == null) return 0;
                if (collars.Count > 300) collars.Clear();       // parts that are gone
                collars[turret] = found;
            }
            Vector3 size = found.sharedMesh.bounds.extents;
            float radius = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * Mathf.Abs(found.transform.lossyScale.x / measure.lossyScale.x);       // TweakScale's size too
            return radius < .3f ? 0 : radius;
        }

        // the widest on this part and its copies in symmetry, so that all agree
        float CollarOn(int index)
        {
            float widest = 0;
            var all = new List<Part> { part }; all.AddRange(part.symmetryCounterparts);
            foreach (Part p in all)
            {
                var module = p == null ? null : p.Modules.GetModule<KerbachProceduralFuselage>();
                if (module == null || index >= module.Fitted.Count) continue;
                Fitting f = module.Fitted[index];
                foreach (int mount in new[] { f.mount, f.mirrorMount })
                {
                    AttachNode node = mount > 0 ? p.FindAttachNode("mount" + mount) : null;
                    if (node != null) widest = Mathf.Max(widest, CollarOf(node.attachedPart, part.transform));
                }
            }
            return widest;
        }

        bool FitTurrets()
        {
            bool changed = false;
            for (int i = 0; i < Fitted.Count; i++)
            {
                if (Fitted[i].kind != Fitting.Turret) continue;
                float collar = CollarOn(i); if (collar == 0) continue;
                float wide = ShapeBuilder.SpotFor(collar);
                if (Mathf.Abs(Fitted[i].length - wide) < .002f) continue;
                Fitted[i].length = wide; Fitted[i].Tidy(); changed = true;
            }
            return changed;
        }

        // in the editor: did a turret come, or change its size? No undo step of its own: undoing it would only bring it back
        void WatchTurrets()
        {
            if (!FitTurrets()) return;
            fittings = Fitting.Join(Fitted);
            Edited(false);
        }

        // on the other side of the craft, left and right change places
        static string Mirrored(List<Fitting> all)
        {
            return Fitting.Join(all.ConvertAll(f => { f = f.Clone(); f.place = f.end > 0 ? 1 - f.place : Mathf.Repeat(1 - f.place, 1); return f; }));
        }

        /// <summary>The place on the part that a line of sight meets, in the part's own coordinates: shares as in Fitting, and the end, 0 for the skin. held: see Aim.</summary>
        public bool AimAt(Vector3 eye, Vector3 way, int held, out float place, out float at, out int end)
        {
            place = at = 0; end = 0;
            return plain != null && ShapeBuilder.Aim(plain, eye, way, held, out place, out at, out end);
        }

        /// <summary>Width and height of an end's outline, 1 the rear and 2 the front.</summary>
        public Vector2 EndSize(int end) { return plain == null ? Vector2.one : plain.ends[end - 1].box.size; }

        /// <summary>Makes an end ready for a window or turret spot: puts its cap on. False if another part is attached there.</summary>
        public bool CloseEnd(int end)
        {
            if (end == 1 ? rearJoined : frontJoined) return false;
            if (hollow && IsOpen(end == 2)) OpenEnd(end == 2, false);
            return true;
        }

        // A gun's or turret's point on an end stands close to the end's own node. What was meant for the first would snap to the second, and as an attached
        // part it would take the cap off, gun and all. So the end's node hides as long as there is such a point and nothing on the node.
        void HideEndNode(AttachNode node, int end)
        {
            if (node == null) return;
            bool hides = node.attachedPart == null && spots.Exists(s => s.mount > 0 && Fitted[s.fitting].end == end);
            node.nodeType = hides ? AttachNode.NodeType.Dock : AttachNode.NodeType.Stack; node.radius = hides ? .001f : .4f;
        }

        void ShowFittings(Body body)
        {
            spots = body.spots; plain = body.plain;
            ShowIfAny("Glass", body.glass, ref glassMesh);
            ShowIfAny("Inside", body.inner, ref insideMesh);
            for (int i = 1; i <= Fitting.Mounts; i++) SetMount(part.FindAttachNode("mount" + i), spots.Find(s => s.mount == i));
            HideEndNode(part.FindAttachNode("bottom"), 1); HideEndNode(part.FindAttachNode("top"), 2);
        }

        // the model of a part without fittings has nothing to show them with
        void ShowIfAny(string name, MeshData data, ref Mesh mesh)
        {
            Transform t = part.FindModelTransform(name);
            if (t == null) return;
            bool any = data != null && data.triangles.Count > 0;
            if (any) Show(name, data, ref mesh);
            t.GetComponent<Renderer>().enabled = any;
        }

        void SetMount(AttachNode node, Spot spot)
        {
            if (node == null) return;
            if (spot == null)
            {
                if (node.attachedPart != null) return;      // something still hangs there: it stays where it is
                node.nodeType = AttachNode.NodeType.Dock; node.radius = .001f;      // no ball is drawn, and nothing snaps to it
                return;
            }
            // what hangs there goes along. Not when the part has just been loaded or copied: then it is in its place already
            if (isBuilt && node.attachedPart != null) Swing(node.attachedPart, node.position, node.orientation, spot.mountAt, spot.mountWay);
            node.nodeType = AttachNode.NodeType.Stack; node.radius = .4f;
            node.position = node.originalPosition = spot.mountAt;
            node.orientation = node.originalOrientation = spot.mountWay;
            node.size = Fitted[spot.fitting].kind == Fitting.Turret ? 1 : 0;
        }

        void Swing(Part other, Vector3 from, Vector3 way, Vector3 to, Vector3 newWay)
        {
            if (other.parent != part) { Push(other, to - from); return; }           // this part hangs on it: only moved
            if ((to - from).sqrMagnitude < 1e-10f && (newWay - way).sqrMagnitude < 1e-10f) return;
            Transform body = part.transform;
            Quaternion turn = Quaternion.FromToRotation(way, newWay);
            Vector3 at = body.InverseTransformPoint(other.transform.position);
            other.transform.rotation = body.rotation * turn * Quaternion.Inverse(body.rotation) * other.transform.rotation;
            other.transform.position = body.TransformPoint(to + turn * (at - from));
        }
    }
}
