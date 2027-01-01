// The marks of one part, and the queue that lays them. Part, materials, paints and saved craft stay as they are: each struck piece of a part gets one extra mesh, all with one picture.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace KerbachEngineering.Marks
{
    public class HitMarks : MonoBehaviour
    {
        class One { public Mark kind; public Vector3 at; public float size; public Patch patch; }
        class Sheet { public Transform on; public Mesh mesh; public MeshRenderer look; public readonly List<One> marks = new List<One>(); public bool dirty; }

        readonly List<Sheet> sheets = new List<Sheet>(); readonly List<KeyValuePair<Sheet, One>> order = new List<KeyValuePair<Sheet, One>>();
        /// <summary>How many marks of each kind the part wears, by the enum's numbers. For the test plugin.</summary>
        public int[] Count { get { var c = new int[MarkStyle.Kinds]; foreach (var o in order) c[(int)o.Value.kind]++; return c; } }

        /// <summary>back: from the world into the axes of on.</summary>
        public void Lay(Transform on, Mark kind, Vector3 at, float size, Func<Patch> make)
        {
            Vector3 here = on.InverseTransformPoint(at); Sheet sheet = sheets.Find(s => s.on == on);
            if (sheet != null) foreach (One o in sheet.marks) if (MarkStyle.Hidden(o.kind, o.size, kind, size, (on.TransformPoint(o.at) - at).magnitude)) return;
            Patch patch = make(); if (patch == null) return;
            if (sheet == null)
            {
                var go = new GameObject("KerbachHitMarks") { layer = on.gameObject.layer }; go.transform.SetParent(on, false); sheet = new Sheet { on = on, mesh = new Mesh() }; sheet.mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = sheet.mesh;
                var r = go.AddComponent<MeshRenderer>(); sheet.look = r; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; sheets.Add(sheet);
            }
            var one = new One { kind = kind, at = here, size = size, patch = patch }; sheet.marks.Add(one); sheet.dirty = true; order.Add(new KeyValuePair<Sheet, One>(sheet, one));
            for (int i; (i = MarkStyle.Spare(Places(sheet), Sizes(sheet))) >= 0;) { One o = sheet.marks[i]; sheet.marks.RemoveAt(i); order.RemoveAll(x => x.Value == o); }
            // too many: the oldest goes that is no bigger than the new one, so a burst of rifle fire does not wipe out a big hole
            if (order.Count > MarkQueue.PerPart) { int i = order.FindIndex(o => o.Value.size <= size && o.Value != one); if (i < 0) i = order.Count - 1; order[i].Key.marks.Remove(order[i].Value); order[i].Key.dirty = true; order.RemoveAt(i); }
        }

        static Vector3[] Places(Sheet s) { Vector3 m = s.on.lossyScale; return s.marks.ConvertAll(o => Vector3.Scale(o.at, m)).ToArray(); }
        static float[] Sizes(Sheet s) { return s.marks.ConvertAll(o => o.size).ToArray(); }

        public void Draw()
        {
            foreach (Sheet s in sheets)
            {
                if (!s.dirty) continue; s.dirty = false; v.Clear(); n.Clear(); uv.Clear(); foreach (List<int> one in t) one.Clear();
                int[] layer = MarkStyle.Layers(Places(s), Sizes(s)); int at = 0, layers = 1; foreach (int i in layer) layers = Mathf.Max(layers, i + 1); layers = Mathf.Min(layers, t.Length);
                foreach (One o in s.marks) { int first = v.Count, high = Mathf.Min(layer[at++], t.Length - 1); float lift = MarkStyle.Step * high; for (int i = 0; i < o.patch.v.Count; i++) v.Add(o.patch.v[i] + o.patch.up[i] * lift); n.AddRange(o.patch.n); uv.AddRange(o.patch.uv); foreach (int i in o.patch.t) t[high].Add(first + i); }
                s.mesh.Clear(); if (v.Count > 65000) s.mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; s.mesh.SetVertices(v); s.mesh.SetNormals(n); s.mesh.SetUVs(0, uv); s.mesh.subMeshCount = layers; for (int i = 0; i < layers; i++) s.mesh.SetTriangles(t[i], i); s.mesh.RecalculateBounds();
                // one draw for each layer, lowest first: the paint lays down the depth of a whole mesh before it colors it, so in one draw the top mark would wipe out those under it even where it is clear
                if (s.look.sharedMaterial == null || s.look.sharedMaterials.Length != layers) { var p = new Material[layers]; Array.Copy(MarkQueue.Paint, p, layers); s.look.sharedMaterials = p; }
            }
        }
        static readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); static readonly List<Vector2> uv = new List<Vector2>(); static readonly List<int>[] t = NewLists(); static List<int>[] NewLists() { var all = new List<int>[MarkStyle.Top + 1]; for (int i = 0; i < all.Length; i++) all[i] = new List<int>(); return all; }

        void OnDestroy() { foreach (Sheet s in sheets) if (s.mesh != null) Destroy(s.mesh); }
    }

    /// <summary>Hits wait here and are laid in the picture's own time, at most a millisecond or two per picture.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class MarkQueue : MonoBehaviour
    {
        struct Hit { public Part part; public Transform on; public Vector3 at, way, normal; public Mark kind; public float size; }

        const int Longest = 300; const double Budget = 1.5; const float Far = .4f;     // ms a picture; m between collision shape and skin
        public static int PerPart = 60; public static float Plate = 12; public static bool On = true;
        /// <summary>One for each layer, all alike but for their turn.</summary>
        public static Material[] Paint; static readonly Queue<Hit> waiting = new Queue<Hit>(); static readonly Dictionary<int, SkinMesh> skins = new Dictionary<int, SkinMesh>(); static bool told;
        /// <summary>For the test plugin: marks laid on the skin, laid flat because no skin was found, dropped; the slowest picture in ms.</summary>
        public static int Laid, Flat, Dropped; public static double Slowest;

        void Awake()
        {
            waiting.Clear(); skins.Clear(); Laid = Flat = Dropped = 0; Slowest = 0; if (Paint != null) return;
            string shader = "KSP/Alpha/Translucent"; foreach (ConfigNode n in GameDatabase.Instance.GetConfigNodes("KERBACH_HITMARKS")) { n.TryGetValue("on", ref On); n.TryGetValue("perPart", ref PerPart); n.TryGetValue("plate", ref Plate); n.TryGetValue("shader", ref shader); }
            Texture picture = GameDatabase.Instance.GetTexture("KerbachEngineering/Damage/hitmarks", false); Shader s = Shader.Find(shader);
            if (picture == null || s == null) { On = false; Debug.LogWarning("[KerbachMarks] no " + (s == null ? "shader " + shader : "picture") + ": BDArmory's own marks stay"); return; }
            Paint = new Material[MarkStyle.Top + 1]; for (int i = 0; i < Paint.Length; i++) Paint[i] = new Material(s) { name = "kerbach_hitmarks" + i, mainTexture = picture, renderQueue = 3010 + i };      // after the glass of a canopy, or a hole in it would be drawn under it
        }

        void OnDestroy() { waiting.Clear(); skins.Clear(); }

        /// <summary>way: where the shot flies, in the world. normal: out of the part. Told in the axes of the collision shape, because the craft moves on before the mark is laid.</summary>
        public static bool Add(Part part, Transform on, Vector3 at, Vector3 way, Vector3 normal, Mark kind, float caliber)
        {
            if (!On || Paint == null || part == null || on == null) return false; if (waiting.Count >= Longest) { Dropped++; return true; }
            waiting.Enqueue(new Hit { part = part, on = on, at = on.InverseTransformPoint(at), way = on.InverseTransformDirection(way.normalized), normal = on.InverseTransformDirection(normal.normalized), kind = kind, size = MarkStyle.Size(kind, caliber) }); return true;
        }

        readonly HashSet<HitMarks> changed = new HashSet<HitMarks>(); readonly Stopwatch clock = new Stopwatch();
        void LateUpdate()
        {
            if (waiting.Count == 0) return; clock.Reset(); clock.Start();
            while (waiting.Count > 0 && clock.Elapsed.TotalMilliseconds < Budget)
            {
                Hit h = waiting.Dequeue(); if (h.part == null || h.on == null) continue;
                try { Lay(h); } catch (Exception e) { Dropped++; if (!told) { told = true; Debug.LogWarning("[KerbachMarks] a mark could not be laid on " + h.part.name + ": " + e); } }
            }
            foreach (HitMarks m in changed) if (m != null) m.Draw(); changed.Clear(); Slowest = Math.Max(Slowest, clock.Elapsed.TotalMilliseconds);
        }

        void Lay(Hit h)
        {
            Vector3 at = h.on.TransformPoint(h.at), way = h.on.TransformDirection(h.way), normal = h.on.TransformDirection(h.normal), spot = at, face = normal; float off = Far; Transform on = null; SkinMesh skin = null;
            List<MeshFilter> all = h.part.FindModelComponents<MeshFilter>();
            foreach (Vector3 along in new[] { way, -normal })
            {
                foreach (MeshFilter f in all)
                {
                    if (f == null || f.sharedMesh == null || !f.gameObject.activeInHierarchy || f.gameObject.name == "KerbachHitMarks") continue; var r = f.GetComponent<MeshRenderer>(); if (r == null || !r.enabled) continue;
                    Bounds b = r.bounds; b.Expand(2 * off); if (!b.Contains(at) || !f.sharedMesh.isReadable) continue;
                    SkinMesh s = Skin(f.sharedMesh); Vector3 p, n; if (s.Meet(f.transform.localToWorldMatrix, f.transform.worldToLocalMatrix, at, along, ref off, out p, out n)) { spot = p; face = n; on = f.transform; skin = s; }
                }
                if (skin != null) break;
            }
            // a scrape runs the way the shot flew; the others are turned at random
            Vector3 top = Vector3.ProjectOnPlane(way, face); if (h.kind != Mark.Scrape || top.sqrMagnitude < 1e-4f) { top = Vector3.Cross(face, Mathf.Abs(face.y) > .9f ? Vector3.right : Vector3.up); top = Quaternion.AngleAxis(UnityEngine.Random.Range(0, 360f), face) * top; }
            Rect uv = MarkStyle.Place(h.kind, UnityEngine.Random.Range(0, MarkStyle.Looks)); HitMarks marks = h.part.gameObject.GetComponent<HitMarks>(); if (marks == null) marks = h.part.gameObject.AddComponent<HitMarks>();
            bool flat = skin == null; if (flat) on = h.on; Matrix4x4 world = on.localToWorldMatrix, back = on.worldToLocalMatrix;
            marks.Lay(on, h.kind, spot, h.size, () => { Patch p = flat ? null : skin.Cut(world, back, spot, face, top, h.size, uv); if (p == null) { Flat++; p = SkinMesh.Flat(back, world, spot, face, top, h.size, uv); } else Laid++; return p; });
            changed.Add(marks);
        }

        static SkinMesh Skin(Mesh m)
        {
            SkinMesh s; int id = m.GetInstanceID(); if (skins.TryGetValue(id, out s) && s.Vertices == m.vertexCount) return s; return skins[id] = new SkinMesh(m.vertices, m.normals, m.triangles);
        }
    }
}
