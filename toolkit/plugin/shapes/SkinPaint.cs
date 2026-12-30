// Puts camouflage that does not repeat on a procedural part (the mathematics: Camouflage.cs, the painting: CamouflagePicture.cs). Textures Unlimited gives the
// skin a material whose pictures repeat every 4 m. When that is a camouflage, the part gets a color picture of its own, painted in the background while the
// repeating one still shows. The panels' relief keeps its repeating picture, at full sharpness. All other paints are left as they are.
// The part stays in one piece with one material, and the material uses KSP's own shader. The first try cut the skin into a piece for each picture and used
// Textures Unlimited's shader: in the hangar it shone pure white, in flight it was one plain brown (2026-12-29). Don't go back to that.
// The place on the craft is saved with the part (paintPlace), so the patches stay where they are in flight, after staging and docking.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Threading;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering
{
    public class SkinPaint
    {
        readonly Part part;
        readonly bool flat;
        readonly List<MeshData> skins = new List<MeshData>();               // the skin, then the doors
        Renderer renderer;
        Mesh mesh;

        const string Own = "KerbachCamouflage", Folder = "KerbachEngineering/Shapes/", Shiny = "KSP/Bumped Specular";
        const float Asked = .25f;                                           // the camouflages' textureScale: 4 m pictures
        int kind;
        bool isRecolorable, stale, isFailed;
        float scale;
        Material seen, mine;                                                // what Textures Unlimited put on last, and ours
        Texture2D picture;
        CamouflagePicture painted;                                          // what the picture shows
        string shownPlace, lastPlace, shownColors;
        int nextLook;
        PartModule chooser;

        /// <summary>flat: a wing or control surface, whose two sides share their place on the picture.</summary>
        public SkinPaint(Part part, bool flat) { this.part = part; this.flat = flat; }

        bool IsWorn { get { return mine != null && picture != null && renderer != null && renderer.sharedMaterial == mine; } }

        /// <summary>A new shape: the skin first, then what else wears its paint. The skin's mesh is filled already.</summary>
        public void Begin() { skins.Clear(); }
        public void Add(MeshData data) { if (data != null) skins.Add(data); }
        public void AddSkin(Mesh mesh, MeshData data)
        {
            Transform t = part.FindModelTransform("Skin");
            renderer = t == null ? null : t.GetComponent<Renderer>(); this.mesh = mesh;
            Add(data);
        }
        public void Done() { stale = true; isFailed = false; if (IsWorn) Fit(); }

        /// <summary>Every frame. isResting: nothing is being changed, so that painting is worth it. fit: the scale at which the pictures fit the part, given the one
        /// the texture set asks for. place: where the part is on the craft, as saved. Returns whether the skin wears a camouflage.</summary>
        public bool Tend(bool isResting, Func<float, float> fit, ref string place)
        {
            if (skins.Count == 0 || renderer == null) return false;
            Material now = renderer.sharedMaterial;
            if (now == null || kind == Camouflage.None && now == seen) return false;
            if (now != mine && now != seen && !Adopt(now)) Meet(now);       // another paint was chosen, or this part is a copy of a painted one
            if (kind == Camouflage.None) return false;

            float wanted = fit(Asked);
            if (wanted != scale) { scale = wanted; stale = true; Fit(); }
            if (HighLogic.LoadedSceneIsEditor)
            {
                if (--nextLook <= 0)
                {
                    nextLook = 10;
                    string at = PlaceNow();
                    if (at != null && at == lastPlace) place = at;          // it lay still since the last look
                    lastPlace = at;
                    if (isRecolorable && Chosen("persistentData") != shownColors) stale = true;
                }
            }
            else if (string.IsNullOrEmpty(place)) place = Write(part.orgPos, part.orgRot);      // a craft saved before this was kept
            if (place != shownPlace) stale = true;
            if (job != null && job.isDone) PutOn();
            if (stale && isResting && job == null && !isFailed && working < Most) Paint(place);
            return true;
        }

        public void Destroy()
        {
            job = null;                                                     // what is still being painted is thrown away
            if (mine != null) UnityEngine.Object.Destroy(mine);
            if (picture != null) UnityEngine.Object.Destroy(picture);
            mine = null; picture = null; painted = null;
        }

        // ---- which paint it is

        void Meet(Material now)
        {
            bool wasWorn = picture != null;
            seen = now; job = null;
            string set = Chosen("currentTextureSet") ?? "";
            kind = set.StartsWith("Kerbach_Skin_Disruptive") ? Camouflage.Disruptive : set.StartsWith("Kerbach_Skin_Mottle") ? Camouflage.Mottle : Camouflage.None;
            isRecolorable = set.EndsWith("_Paint");
            // the set is chosen but not put on yet: that is the model's own material, which all parts share. Leave it alone
            if (kind != Camouflage.None && !now.name.StartsWith(Own) && now.mainTexture != Shown(isRecolorable ? "worn" : kind == Camouflage.Mottle ? "mottle" : "disruptive")) kind = Camouflage.None;
            Destroy();
            if (wasWorn && painted == null && flat) Fill(skins[0]);         // the skin's coordinates as they were
            scale = 0; stale = true; isFailed = false;                      // Tend goes on from here
        }

        static Texture Shown(string name) { return GameDatabase.Instance.GetTexture(Folder + "kerbach_skin_" + name, false); }

        // something in the game asked for the skin's material, and Unity gave it a copy of ours
        bool Adopt(Material copy)
        {
            if (mine == null || picture == null || !copy.name.StartsWith(Own) || copy.mainTexture != picture) return false;
            UnityEngine.Object.Destroy(mine); mine = copy;
            return true;
        }

        // Textures Unlimited's choices for this part. Its plugin may be missing, so by name
        string Chosen(string field)
        {
            if (chooser == null)
                foreach (PartModule m in part.Modules)
                    if (m.moduleName == "KSPTextureSwitch") { chooser = m; if ((m.Fields.GetValue("currentTextureSet") as string ?? "").StartsWith("Kerbach_Skin_")) break; }
            return chooser == null ? null : chooser.Fields.GetValue(field) as string;
        }

        // ---- the material

        static readonly string[] Slots = { "_MainTex", "_BumpMap", "_MetallicGlossMap", "_MaskTex" };

        void Fit()
        {
            if (scale <= 0) return;
            if (seen != null && !seen.name.StartsWith(Own)) foreach (string slot in Slots) if (seen.HasProperty(slot)) seen.SetTextureScale(slot, Vector2.one * scale);     // while painting, and on the end plates
            if (!IsWorn) return;
            if (painted.shift != null) Fill(CamouflagePicture.Unwrap(skins[0], painted.shift));
            // while a handle is pulled, the last picture stays where it was
            mine.SetTextureScale("_MainTex", new Vector2(painted.scale / painted.size.x, painted.scale / painted.size.y));
            mine.SetTextureOffset("_MainTex", new Vector2(-painted.from.x / painted.size.x, -painted.from.y / painted.size.y));
            mine.SetTextureScale("_BumpMap", Vector2.one * scale);
        }

        void Fill(MeshData data)
        {
            if (mesh == null) return;
            mesh.Clear();
            mesh.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(data.vertices); mesh.SetNormals(data.normals); mesh.SetTangents(data.tangents); mesh.SetUVs(0, data.uv);
            mesh.SetTriangles(data.triangles, 0);
            mesh.RecalculateBounds();
        }

        // KSP's own shader for painted metal, set as in the plain camouflages' texture sets
        Material New()
        {
            Shader shader = seen.shader.name == Shiny ? seen.shader : Shader.Find(Shiny);
            Texture bumps = GameDatabase.Instance.GetTexture(Folder + "kerbach_skin_bare_NRM", false);      // false, as Textures Unlimited asks for it
            if (shader == null || bumps == null) return null;
            var m = new Material(shader) { name = Own };
            m.SetTexture("_BumpMap", bumps); m.SetFloat("_Shininess", .35f); m.SetColor("_SpecColor", new Color(.5f, .5f, .5f, 1));
            return m;
        }

        // ---- painting, in the background

        class Job { public volatile bool isDone; public CamouflagePicture result; public Exception fault; }
        Job job;
        static int working;                                                 // only the game's own thread counts up
        static readonly int Most = Mathf.Clamp(Environment.ProcessorCount / 2 - 1, 1, 3);

        void Paint(string place)
        {
            byte[] raw = null, chipped = null; int side = 0;
            if (worn == null && !ReadPictures(out raw, out side, out chipped)) { isFailed = true; return; }
            stale = false; shownPlace = place; shownColors = isRecolorable ? Chosen("persistentData") : null;
            Vector3 at; Quaternion turned;
            Read(place, out at, out turned);
            Matrix4x4 toCraft = Matrix4x4.TRS(at, turned, Vector3.one) * part.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;      // the doors' shapes are kept shut, in the same measure as the skin's
            var mine = new Job(); int what = kind; bool isFlat = flat; float size = scale; var meshes = skins.ToArray(); Paints paints = Colors(shownColors);
            job = mine; Interlocked.Increment(ref working);
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    lock (reading) if (worn == null) { chips = Chips(chipped); worn = new WornSkin(raw.Length == side * side * 4 ? raw : WornSkin.Unpack(raw, side), side); }
                    mine.result = CamouflagePicture.Make(what, meshes, isFlat, size, toCraft, paints, worn, chips);
                }
                catch (Exception e) { mine.fault = e; }
                Interlocked.Decrement(ref working);
                mine.isDone = true;
            });
        }

        void PutOn()
        {
            Job done = job; job = null;
            if (done.fault != null) { isFailed = true; Debug.LogError("[KerbachShapes] camouflage of " + part.name + ", it stays the repeating one: " + done.fault); return; }
            if (done.result == null) { isFailed = true; return; }
            if (mine == null) mine = New();
            if (mine == null) { isFailed = true; Debug.LogWarning("[KerbachShapes] camouflage: KSP's shader or the relief picture was not found, it will repeat"); return; }
            var fresh = new Texture2D(done.result.width, done.result.height, TextureFormat.DXT5, true) { name = Own, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            fresh.LoadRawTextureData(done.result.data);
            fresh.Apply(false, true);                                       // out of the computer's memory, it stays on the graphics card
            done.result.data = null;
            mine.SetTexture("_MainTex", fresh);
            if (picture != null) UnityEngine.Object.Destroy(picture);
            picture = fresh; painted = done.result;
            renderer.sharedMaterial = mine;                                 // the doors follow (BayDoors.Paint)
            Fit();
        }

        // the plain camouflages: colors as in skin_paint.py (zones_of), lines as dark as there. The recolorable ones: as picked in Textures Unlimited's window
        Paints Colors(string picked)
        {
            bool mottle = kind == Camouflage.Mottle;
            var p = new Paints { main = mottle ? Rgb(150, 161, 163) : Rgb(126, 106, 80), second = mottle ? Rgb(88, 95, 90) : Rgb(76, 84, 66), detail = Rgb(112, 114, 114), lines = Vector3.one * 1.14f };
            string[] each = (picked ?? "").Split(';');
            if (each.Length < 3) return p;
            float a, b, c;
            if (Pick(each[0], ref p.main, out a) && Pick(each[1], ref p.second, out b) && Pick(each[2], ref p.detail, out c)) p.lines = new Vector3(a, b, c);
            return p;
        }
        static Vector4 Rgb(int r, int g, int b) { return new Vector4(r / 255f, g / 255f, b / 255f, .16f); }
        static bool Pick(string text, ref Vector4 paint, out float lines)       // red, green, blue, shine, metal, lines. Metal is left out: paint has none
        {
            lines = 1; string[] parts = text.Split(','); var f = new float[6]; f[5] = 1;
            if (parts.Length < 4) return false;
            for (int i = 0; i < parts.Length && i < 6; i++) if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out f[i])) return false;
            paint = new Vector4(f[0], f[1], f[2], f[3]); lines = f[5];
            return true;
        }

        // ---- the worn skin and its chips, the same for every part: read once

        static readonly object reading = new object();
        static volatile WornSkin worn;
        static byte[] chips;

        static bool ReadPictures(out byte[] raw, out int side, out byte[] chipped)
        {
            raw = chipped = null; side = 0;
            Texture2D had = GameDatabase.Instance.GetTexture(Folder + "kerbach_skin_worn", false);
            if (had != null && had.isReadable && had.format == TextureFormat.DXT5 && had.width == had.height) { raw = had.GetRawTextureData(); side = had.width; }      // quick: it needn't be unpacked here
            else raw = FromFile("kerbach_skin_worn", out side);
            int chipSide; byte[] mask = FromFile("kerbach_skin_olive_MASK", out chipSide);
            if (mask != null && chipSide % Camouflage.Size == 0) chipped = mask;
            if (raw != null) return true;
            Debug.LogWarning("[KerbachShapes] camouflage: the worn skin's picture was not found, it will repeat");
            return false;
        }

        static byte[] FromFile(string name, out int side)
        {
            side = 0;
            string file = Path.Combine(KSPUtil.ApplicationRootPath, "GameData/" + Folder + name + ".png");
            var read = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!File.Exists(file) || !read.LoadImage(File.ReadAllBytes(file)) || read.width != read.height) return null;
                side = read.width; Color32[] from = read.GetPixels32(); var to = new byte[from.Length * 4];
                for (int i = 0, o = 0; i < from.Length; i++) { to[o++] = from[i].r; to[o++] = from[i].g; to[o++] = from[i].b; to[o++] = from[i].a; }
                return to;
            }
            catch (IOException) { return null; }
            finally { UnityEngine.Object.Destroy(read); }
        }

        // where paint has chipped off, from the olive paint's mask, which is nothing else
        static byte[] Chips(byte[] from)
        {
            if (from == null) return null;
            int side = (int)Math.Sqrt(from.Length / 4), each = side / Camouflage.Size; var to = new byte[Camouflage.Size * Camouflage.Size];
            for (int y = 0; y < Camouflage.Size; y++)
                for (int x = 0; x < Camouflage.Size; x++)
                {
                    int sum = 0;
                    for (int j = 0; j < each; j++) for (int i = 0; i < each; i++) sum += from[((y * each + j) * side + x * each + i) * 4];
                    to[y * Camouflage.Size + x] = (byte)(sum / (each * each));
                }
            return to;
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
