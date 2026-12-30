// Puts camouflage that does not repeat on a procedural part (the mathematics: Camouflage.cs). Textures Unlimited gives the skin one material whose pictures
// repeat every 4 m. When that is a camouflage, this cuts the skin into one stretch for each picture and gives every stretch a copy of that material with a
// mask of its own. Panels, rivets and dirt keep their repeating picture, at full sharpness. All other paints are left as they are.
// The place on the craft is saved with the part (paintPlace), so the patches stay where they are in flight, after staging and docking.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class SkinPaint
    {
        class Wearer { public Renderer renderer; public Mesh mesh; public MeshData data; public Vector3 pivot; public bool isCut; }

        readonly Part part;
        readonly bool flat;
        readonly List<Wearer> wearers = new List<Wearer>();             // the skin, then the doors
        readonly Dictionary<Tile, Material> materials = new Dictionary<Tile, Material>();
        readonly List<Object> made = new List<Object>();                // masks
        const string Own = "KerbachCamouflageMask";
        Tile firstTile;
        Material given, template, first;                                // what Textures Unlimited put on, what the stretches are copies of, the skin's first stretch
        Renderer ends;
        int kind;
        float scale;
        bool stale;
        string shownPlace, lastPlace;
        int nextLook;
        static int paintedAt = -1;

        /// <summary>flat: a wing or control surface, whose two sides share their place on the picture.</summary>
        public SkinPaint(Part part, bool flat) { this.part = part; this.flat = flat; }

        public bool IsOn { get { return kind != Camouflage.None; } }

        /// <summary>New shapes: the skin first, then what else wears its paint. Their meshes are filled already.</summary>
        public void Begin() { wearers.Clear(); }
        public void Add(Renderer renderer, Mesh mesh, MeshData data, Vector3 pivot) { if (renderer != null && mesh != null) wearers.Add(new Wearer { renderer = renderer, mesh = mesh, data = data, pivot = pivot }); }
        public void AddSkin(Mesh mesh, MeshData data)
        {
            Transform t = part.FindModelTransform("Skin"), e = part.FindModelTransform("Ends");
            ends = e == null ? null : e.GetComponent<Renderer>();
            Add(t == null ? null : t.GetComponent<Renderer>(), mesh, data, Vector3.zero);
        }
        public void Done() { stale = true; if (IsOn) Dress(); }

        /// <summary>Every frame. isResting: nothing is being changed, so that there is time to paint. fit: the scale at which the pictures fit the part, given the one
        /// the texture set asks for. place: where the part is on the craft, as saved. Returns whether the skin wears a camouflage.</summary>
        public bool Tend(bool isResting, System.Func<float, float> fit, ref string place)
        {
            if (wearers.Count == 0 || wearers[0].renderer == null) return false;
            Material now = wearers[0].renderer.sharedMaterial;
            if (now == null || now == given && kind == Camouflage.None) return false;
            if (kind != Camouflage.None && now != first && Name(now, "_MaskTex") == Own) Adopt(now);
            if (kind == Camouflage.None || now != first) TakeOver(now);
            if (kind == Camouflage.None) return false;

            float wanted = fit(asked);
            if (wanted != scale) { scale = wanted; stale = true; Dress(); }
            if (first != null && Recolored()) foreach (Material m in Others()) CopyColors(first, m);
            if (HighLogic.LoadedSceneIsEditor)
            {
                if (--nextLook <= 0)
                {
                    nextLook = 10;
                    string at = PlaceNow();
                    if (at != null && at == lastPlace) place = at;          // it lay still since the last look
                    lastPlace = at;
                }
            }
            else if (string.IsNullOrEmpty(place)) place = Write(part.orgPos, part.orgRot);      // a craft saved before this was kept
            if (place != shownPlace) stale = true;
            if (stale && isResting && paintedAt != Time.frameCount) { paintedAt = Time.frameCount; Paint(place); }     // one part a frame: it takes some 20 ms for each mask
            return true;
        }

        public void Destroy()
        {
            foreach (Material m in materials.Values) Object.Destroy(m);
            foreach (Object o in made) Object.Destroy(o);
            if (template != null) Object.Destroy(template);
            materials.Clear(); made.Clear();
        }

        // something in the game asked for the skin's material, and Unity gave it a copy of the first stretch's
        void Adopt(Material copy) { Material old; if (materials.TryGetValue(firstTile, out old)) { Object.Destroy(old); materials[firstTile] = copy; first = copy; } }

        // ---- which paint it is

        const string Folder = "KerbachEngineering/Shapes/";
        float asked = 1;

        void TakeOver(Material now)
        {
            bool wasOn = IsOn;
            if (template != null) Object.Destroy(template);
            template = null; given = now; first = null;
            kind = KindOf(now);
            if (kind != Camouflage.None) template = Template(now, kind);
            if (template == null) kind = Camouflage.None;
            if (kind == Camouflage.None) { if (wasOn || wearers[0].renderer.sharedMaterials.Length > 1) Undress(now); return; }     // more than one: this part is a copy of one in camouflage
            asked = template.mainTextureScale.x; scale = 0;                 // Tend dresses it
            foreach (Material m in materials.Values) Object.Destroy(m);
            materials.Clear();
            if (ends != null && !IsRecolorable(now)) ends.sharedMaterial = template;      // the same shine as the skin
        }

        static int KindOf(Material m)
        {
            string slot = IsRecolorable(m) ? "_MaskTex" : "_MainTex", end = IsRecolorable(m) ? "_MASK" : "";
            Texture t = m.HasProperty(slot) ? m.GetTexture(slot) : null;
            return t == null ? Camouflage.None : t == Picture("kerbach_skin_disruptive" + end, false) ? Camouflage.Disruptive : t == Picture("kerbach_skin_mottle" + end, false) ? Camouflage.Mottle : Camouflage.None;
        }
        static bool IsRecolorable(Material m) { return m.IsKeywordEnabled("TU_RECOLOR"); }
        static string Name(Material m, string slot) { Texture t = m.HasProperty(slot) ? m.GetTexture(slot) : null; return t == null ? null : t.name; }

        static Shader metallic;
        static Material Template(Material now, int kind)
        {
            if (IsRecolorable(now)) return new Material(now);
            // The plain set has its colors in the picture. The same as neutral paint, a mask and fixed colors instead
            if (metallic == null) foreach (Shader s in Resources.FindObjectsOfTypeAll<Shader>()) if (s.name == "TU/Metallic") metallic = s;
            Texture2D paint = Picture("kerbach_skin_worn", false), bumps = Picture("kerbach_skin_bare_NRM", true), metal = Picture("kerbach_skin_worn_MET", false);
            Texture2D mask = Picture(kind == Camouflage.Mottle ? "kerbach_skin_mottle_MASK" : "kerbach_skin_disruptive_MASK", false);
            if (metallic == null || paint == null || bumps == null || metal == null || mask == null) { Debug.LogWarning("[KerbachShapes] camouflage: pictures or Textures Unlimited's shader not found, it will repeat"); return null; }
            var m = new Material(metallic) { name = now.name, renderQueue = now.renderQueue };
            m.EnableKeyword("TU_RECOLOR");
            m.SetTexture("_MainTex", paint); m.SetTexture("_BumpMap", bumps); m.SetTexture("_MetallicGlossMap", metal); m.SetTexture("_MaskTex", mask);
            bool mottle = kind == Camouflage.Mottle;                            // colors as in skin_paint.py (zones_of), the rest as in the recolorable sets
            m.SetVector("_DiffuseNorm", mottle ? new Vector4(.867f, .934f, .913f) : new Vector4(.878f, .897f, .887f));
            m.SetVector("_MetalNorm", Vector4.zero);
            m.SetVector("_SmoothnessNorm", mottle ? new Vector4(.153f, .188f, .149f) : new Vector4(.157f, .16f, .159f));
            m.SetVector("_DetailMult", new Vector4(1.14f, 1.14f, 1.14f));       // lines and dirt as dark as in the colored picture
            m.SetColor("_MaskColor1", mottle ? Rgb(150, 161, 163) : Rgb(126, 106, 80)); m.SetColor("_MaskColor2", mottle ? Rgb(88, 95, 90) : Rgb(76, 84, 66)); m.SetColor("_MaskColor3", Rgb(112, 114, 114));
            m.SetVector("_MaskMetallic", Vector4.zero);
            foreach (string slot in Slots) m.SetTextureScale(slot, now.mainTextureScale);
            return m;
        }
        static Color Rgb(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, .16f); }     // alpha: how shiny
        static Texture2D Picture(string name, bool isNormal) { return GameDatabase.Instance.GetTexture(Folder + name, isNormal); }

        // ---- colors picked in Textures Unlimited's window arrive on the skin's first stretch only

        static readonly string[] Colors = { "_MaskColor1", "_MaskColor2", "_MaskColor3", "_MaskMetallic", "_DetailMult" };
        readonly Vector4[] colors = new Vector4[Colors.Length];

        bool Recolored()
        {
            bool changed = false;
            for (int i = 0; i < Colors.Length; i++) { Vector4 c = first.GetVector(Colors[i]); if (c != colors[i]) { colors[i] = c; changed = true; } }
            return changed;
        }
        static void CopyColors(Material from, Material to) { foreach (string name in Colors) to.SetVector(name, from.GetVector(name)); }
        IEnumerable<Material> Others() { yield return template; foreach (Material m in materials.Values) if (m != first) yield return m; }

        // ---- the stretches

        static readonly string[] Slots = { "_MainTex", "_BumpMap", "_MetallicGlossMap", "_MaskTex" };

        void Dress()
        {
            if (scale <= 0) return;
            var tiles = new Dictionary<Tile, List<int>>();
            bool other = false;
            foreach (Material m in new[] { template, given }) if (m != null) foreach (string slot in Slots) if (m.HasProperty(slot)) m.SetTextureScale(slot, Vector2.one * scale);     // the end plates wear one of these
            for (int w = 0; w < wearers.Count; w++)
            {
                Wearer wearer = wearers[w];
                if (wearer.renderer == null) continue;
                MeshData cut = Camouflage.Cut(wearer.data, scale, flat, tiles);
                if (tiles.Count == 0) continue;
                Fill(wearer, cut, tiles);
                var worn = new Material[tiles.Count]; int i = 0; Tile leading = new Tile();
                foreach (Tile tile in tiles.Keys)
                {
                    Material m;
                    if (!materials.TryGetValue(tile, out m) || m == null) materials[tile] = m = new Material(template) { name = "KerbachCamouflage" };
                    foreach (string slot in Slots) { m.SetTextureScale(slot, Vector2.one * scale); m.SetTextureOffset(slot, new Vector2(-tile.u, -tile.v)); }
                    if (i == 0) leading = tile;
                    worn[i++] = m;
                }
                other |= wearer.renderer.sharedMaterials.Length != worn.Length;
                wearer.renderer.sharedMaterials = worn;
                if (w > 0) continue;
                first = worn[0]; firstTile = leading; Recolored();
            }
            if (other) part.RefreshHighlighter();                           // KSP keeps a list of what lights up, stretch by stretch
        }

        static void Fill(Wearer wearer, MeshData data, Dictionary<Tile, List<int>> tiles)
        {
            Mesh mesh = wearer.mesh;
            mesh.Clear();
            mesh.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(wearer.pivot == Vector3.zero ? data.vertices : data.vertices.ConvertAll(v => v - wearer.pivot));
            mesh.SetNormals(data.normals); mesh.SetTangents(data.tangents); mesh.SetUVs(0, data.uv);
            if (tiles == null) mesh.SetTriangles(data.triangles, 0);
            else
            {
                mesh.subMeshCount = tiles.Count; int i = 0;
                foreach (List<int> triangles in tiles.Values) mesh.SetTriangles(triangles, i++);
            }
            mesh.RecalculateBounds();
            wearer.isCut = tiles != null;
        }

        // another paint: the whole skin in one piece again
        void Undress(Material now)
        {
            foreach (Wearer wearer in wearers)
            {
                if (wearer.renderer == null) continue;
                if (wearer.isCut) Fill(wearer, wearer.data, null);
                wearer.renderer.sharedMaterials = new[] { now };
            }
            foreach (Material m in materials.Values) Object.Destroy(m);
            foreach (Object o in made) Object.Destroy(o);
            materials.Clear(); made.Clear();
            part.RefreshHighlighter();
        }

        void Paint(string place)
        {
            stale = false; shownPlace = place;
            Vector3 at; Quaternion turned;
            Read(place, out at, out turned);
            Matrix4x4 part2 = Matrix4x4.TRS(at, turned, Vector3.one) * part.transform.worldToLocalMatrix;
            Matrix4x4 toCraft = part2 * wearers[0].renderer.transform.localToWorldMatrix;           // the doors' shapes are kept shut, in the same measure as the skin's

            var all = new Dictionary<Tile, Camouflage.Places>();
            var tiles = new Dictionary<Tile, List<int>>();
            foreach (Wearer wearer in wearers)
            {
                MeshData cut = Camouflage.Cut(wearer.data, scale, flat, tiles);
                foreach (var pair in tiles)
                {
                    Camouflage.Places places;
                    if (!all.TryGetValue(pair.Key, out places)) all[pair.Key] = places = new Camouflage.Places();
                    places.Add(cut, pair.Value, pair.Key, scale, toCraft);
                }
            }
            var old = new List<Object>(made);
            made.Clear();
            foreach (var pair in all)
            {
                Material m;
                byte[] mask = !materials.TryGetValue(pair.Key, out m) ? null : Camouflage.Mask(kind, pair.Key, pair.Value, Chips());
                if (mask == null) continue;
                var picture = new Texture2D(Camouflage.Size, Camouflage.Size, TextureFormat.RGB24, true) { name = Own, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
                picture.LoadRawTextureData(WithMips(mask, picture.GetRawTextureData().Length));
                picture.Apply(false, false);
                picture.Compress(false);
                picture.Apply(false, true);                                 // out of the computer's memory, it stays on the graphics card
                m.SetTexture("_MaskTex", picture);
                made.Add(picture);
            }
            foreach (Object o in old) Object.Destroy(o);
            var unused = new List<Tile>();                                  // stretches the part no longer has
            foreach (var pair in materials) if (!all.ContainsKey(pair.Key)) unused.Add(pair.Key);
            foreach (Tile tile in unused) { Object.Destroy(materials[tile]); materials.Remove(tile); }
        }

        // the smaller copies that a texture needs for the distance, each half the one before
        static byte[] WithMips(byte[] mask, int length)
        {
            var all = new byte[length];
            System.Buffer.BlockCopy(mask, 0, all, 0, mask.Length);
            int from = 0, size = Camouflage.Size;
            while (size > 1)
            {
                int to = from + size * size * 3, half = size / 2;
                if (to + half * half * 3 > length) break;
                for (int y = 0; y < half; y++)
                    for (int x = 0; x < half; x++)
                        for (int c = 0; c < 3; c++)
                        {
                            int a = from + (y * 2 * size + x * 2) * 3 + c, b = a + size * 3;
                            all[to + (y * half + x) * 3 + c] = (byte)((all[a] + all[a + 3] + all[b] + all[b + 3] + 2) / 4);
                        }
                from = to; size = half;
            }
            return all;
        }

        // where paint has chipped off, the same for every part: read once from the olive paint's mask, which is nothing else. KSP keeps its own copy on the graphics card only
        static byte[] chips;
        static bool haveLooked;
        static byte[] Chips()
        {
            if (haveLooked) return chips;
            haveLooked = true;
            string file = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/" + Folder + "kerbach_skin_olive_MASK.png");
            var picture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                if (File.Exists(file) && picture.LoadImage(File.ReadAllBytes(file)) && picture.width % Camouflage.Size == 0 && picture.width == picture.height)
                {
                    int each = picture.width / Camouflage.Size; Color32[] from = picture.GetPixels32();
                    var to = new byte[Camouflage.Size * Camouflage.Size];
                    for (int y = 0; y < Camouflage.Size; y++)
                        for (int x = 0; x < Camouflage.Size; x++)
                        {
                            int sum = 0;
                            for (int j = 0; j < each; j++) for (int i = 0; i < each; i++) sum += from[(y * each + j) * picture.width + x * each + i].r;
                            to[y * Camouflage.Size + x] = (byte)(sum / (each * each));
                        }
                    chips = to;
                }
            }
            catch (IOException e) { Debug.LogWarning("[KerbachShapes] camouflage without chips: " + e.Message); }
            Object.Destroy(picture);
            return chips;
        }

        // ---- the place on the craft, seen from its root part

        string PlaceNow()
        {
            Part root = EditorLogic.RootPart;
            if (root == null || part != root && part.parent == null) return null;       // in the hand
            Transform r = root.transform, t = part.transform;
            return Write(r.InverseTransformPoint(t.position), Quaternion.Inverse(r.rotation) * t.rotation);
        }

        static string Write(Vector3 at, Quaternion q)
        {
            if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            var text = new List<string>();
            foreach (float f in new[] { at.x, at.y, at.z }) text.Add((Mathf.Round(f * 100) / 100 + 0f).ToString("0.##", CultureInfo.InvariantCulture));
            foreach (float f in new[] { q.x, q.y, q.z, q.w }) text.Add(f.ToString("0.###", CultureInfo.InvariantCulture));
            return string.Join(",", text.ToArray()).Replace("-0,", "0,");
        }

        static void Read(string place, out Vector3 at, out Quaternion turned)
        {
            at = Vector3.zero; turned = Quaternion.identity;
            string[] text = (place ?? "").Split(',');
            if (text.Length != 7) return;
            var f = new float[7];
            for (int i = 0; i < 7; i++) if (!float.TryParse(text[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i])) return;
            float size = Mathf.Sqrt(f[3] * f[3] + f[4] * f[4] + f[5] * f[5] + f[6] * f[6]);
            if (size < .5f) return;
            at = new Vector3(f[0], f[1], f[2]); turned = new Quaternion(f[3] / size, f[4] / size, f[5] / size, f[6] / size);
        }
    }
}
