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
            fittings = Fitting.Join(Fitted);
            Edited();
            return enough;
        }

        // on the other side of the craft, left and right change places
        static string Mirrored(List<Fitting> all)
        {
            return Fitting.Join(all.ConvertAll(f => { f = f.Clone(); f.place = Mathf.Repeat(1 - f.place, 1); return f; }));
        }

        /// <summary>The place on the skin that a line of sight meets, in the part's own coordinates: shares round and along.</summary>
        public bool AimAt(Vector3 eye, Vector3 way, out float place, out float at)
        {
            place = at = 0;
            return plain != null && ShapeBuilder.Aim(plain, eye, way, out place, out at);
        }

        void ShowFittings(Body body)
        {
            spots = body.spots; plain = body.plain;
            ShowIfAny("Glass", body.glass, ref glassMesh);
            ShowIfAny("Inside", body.inner, ref insideMesh);
            for (int i = 1; i <= Fitting.Mounts; i++) SetMount(part.FindAttachNode("mount" + i), spots.Find(s => s.mount == i));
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
