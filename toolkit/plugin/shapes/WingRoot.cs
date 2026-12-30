// "Conform to fuselage": keeps the wing's root cut to the shape of the part it is attached to, for as long as the switch is on. This file finds the surfaces and
// notices when something changed; the fitting itself is in RootFit.cs. Every wing looks at its own part, so mirrored ones need nothing special.
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachProceduralWing
    {
        [KSPField(isPersistant = true)] public bool conform;                // the root follows the part it is on; off: it stays as it is
        [KSPField(isPersistant = true)] public string rootFit = "";         // RootFit.ToString; empty = a plain root. Flight uses this and measures nothing

        const float Pause = .2f;                                            // seconds between two looks, also while something is dragged
        internal int version;                                               // counts the rebuilds, for a wing that sits on this one
        float nextLook = -1;
        int seen;

        public bool HasFit { get { return rootFit != ""; } }

        public void Conform(bool on)
        {
            conform = on;
            LookAgain();
            foreach (Part twin in part.symmetryCounterparts) { var module = Of(twin); if (module != null) module.LookAgain(); }
            Edited();
        }

        /// <summary>Back to a plain root, on the copies too.</summary>
        public void FlatRoot()
        {
            Undo.Begin();                                                   // before the copies change too
            conform = false; rootFit = "";
            foreach (Part twin in part.symmetryCounterparts) { var module = Of(twin); if (module != null) module.rootFit = ""; }
            Edited();
        }

        void LookAgain() { seen = 0; nextLook = 0; }

        static KerbachProceduralWing Of(Part some) { return some == null ? null : some.Modules.GetModule<KerbachProceduralWing>(); }

        void WatchRoot()
        {
            if (nextLook < 0) nextLook = Time.unscaledTime + .5f;           // a craft was loaded: the other parts take their shapes first
            if (!conform || built == null || part.parent == null || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + Pause;
            List<Part> body = Neighbours();
            int now = State(body);
            if (now == seen) return;
            seen = now;

            WingShape plain = Wanted;
            plain.fit = null;
            bool onWing = Of(part.parent) != null;
            var skin = new RootSkin();
            float reach = 0;
            foreach (Part one in body)
            {
                Gather(one, skin, Frame, null);
                if (one != part.parent || skin.Count == 0) continue;
                // the part's middle, or not far into another wing
                reach = onWing ? .5f * Stations[0].chord : Mathf.Max(.02f, -(skin.least.x + skin.most.x) / 2);
            }
            RootFit fit = skin.Count == 0 ? null : RootFit.To(plain, skin, -reach, !onWing);
            RootFit old = RootFit.Parse(rootFit);
            if (fit == null ? old == null : fit.Like(old)) return;
            rootFit = fit == null ? "" : fit.ToString();
            Rebuild();
            settleTime = .3f;
            if (!settling) StartCoroutine(Settle());
        }

        // the part the wing is on, and those joined to its ends: a long root may run on over them
        List<Part> Neighbours()
        {
            var all = new List<Part> { part.parent };
            for (int i = 0; i < all.Count && all.Count < 12; i++)
                foreach (AttachNode node in all[i].attachNodes)
                {
                    Part next = node.attachedPart;
                    if (next == null || next == part || node.id.StartsWith("mount") || all.Contains(next) || Of(next) != null || Of(part.parent) != null) continue;
                    if (Near(next)) all.Add(next);
                }
            return all;
        }

        static IEnumerable<MeshFilter> Shown(Part some)
        {
            foreach (MeshFilter filter in some.FindModelComponents<MeshFilter>())
            {
                if (filter == null || filter.sharedMesh == null || !filter.gameObject.activeInHierarchy) continue;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.enabled) yield return filter;
            }
        }

        // does it reach beside the root's chord?
        bool Near(Part some)
        {
            WingStation root = Stations[0];
            Transform frame = Frame;
            foreach (MeshFilter filter in Shown(some))
            {
                Bounds box = filter.sharedMesh.bounds;
                float least = float.MaxValue, most = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    float y = frame.InverseTransformPoint(filter.transform.TransformPoint(corner)).y;
                    least = Mathf.Min(least, y); most = Mathf.Max(most, y);
                }
                if (most > root.Rear - .05f && least < root.Front + .05f) return true;
            }
            return false;
        }

        // one number for everything the fit depends on: the wing, its place, and the shapes of the parts beside it
        int State(List<Part> body)
        {
            unchecked { return Surroundings(body, Frame, ((17 * 31 + ribs.GetHashCode()) * 31 + notches.GetHashCode()) * 31 + (smooth ? 1 : 0) + Mathf.RoundToInt(span * 2000) * 961); }
        }

        /// <summary>One number for the shapes of these parts and their places as seen from a transform; it changes when one of them does. Never 0. Turrets use it too.</summary>
        internal static int Surroundings(List<Part> body, Transform frame, int start)
        {
            unchecked
            {
                int all = start;
                System.Action<float> put = f => all = all * 31 + Mathf.RoundToInt(f * 2000);
                System.Action<Vector3> put3 = v => { put(v.x); put(v.y); put(v.z); };
                foreach (Part one in body)
                {
                    var fuselage = one.Modules.GetModule<KerbachProceduralFuselage>(); var wing = Of(one);
                    all = all * 31 + one.GetInstanceID(); all = all * 31 + (fuselage != null ? fuselage.version : wing != null ? wing.version : 0);
                    foreach (MeshFilter filter in Shown(one))
                    {
                        Mesh mesh = filter.sharedMesh;
                        all = all * 31 + mesh.GetInstanceID(); all = all * 31 + mesh.vertexCount;
                        put3(mesh.bounds.size);
                        foreach (Vector3 p in new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.forward }) put3(frame.InverseTransformPoint(filter.transform.TransformPoint(p)));
                    }
                }
                return all == 0 ? 1 : all;
            }
        }

        static readonly List<Vector3> points = new List<Vector3>();

        /// <summary>Adds a part's faces as seen from a transform, or only those that reach into a box there.</summary>
        internal static void Gather(Part some, RootSkin skin, Transform frame, Bounds? room)
        {
            foreach (MeshFilter filter in Shown(some))
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh.isReadable) continue;
                Matrix4x4 to = frame.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                bool mirrored = to.determinant < 0;
                mesh.GetVertices(points);
                for (int i = 0; i < points.Count; i++) points[i] = to.MultiplyPoint3x4(points[i]);
                for (int sub = 0; sub < mesh.subMeshCount; sub++)
                {
                    if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                    int[] corners = mesh.GetTriangles(sub);
                    for (int i = 0; i + 2 < corners.Length; i += 3)
                    {
                        Vector3 a = points[corners[i]], b = points[corners[i + (mirrored ? 2 : 1)]], c = points[corners[i + (mirrored ? 1 : 2)]];
                        if (room != null)
                        {
                            Vector3 least = Vector3.Min(a, Vector3.Min(b, c)), most = Vector3.Max(a, Vector3.Max(b, c)), low = room.Value.min, high = room.Value.max;
                            if (most.x < low.x || least.x > high.x || most.y < low.y || least.y > high.y || most.z < low.z || least.z > high.z) continue;
                        }
                        skin.Add(a, b, c);
                    }
                }
            }
        }
    }
}
