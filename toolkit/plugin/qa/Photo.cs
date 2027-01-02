// A picture of one part with a camera of its own, and what can be measured in it.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class Photo
    {
        public class Look
        {
            public float Share;        // how much of the picture the part fills
            public float Brightness;   // mean of the part's own pixels, 0 to 1
            public List<string> Problems = new List<string>();
        }

        // All looks and paints of one part in one file, a row per look and a column per paint.
        public class Sheet
        {
            readonly int rows, width, height;
            readonly Texture2D all;

            public Sheet(int columns, int rows)
            {
                this.rows = rows;
                width = columns * rows == 1 ? 960 : 320;
                height = width * 5 / 8;
                all = new Texture2D(columns * width, rows * height, TextureFormat.RGB24, false);
            }

            public Look Take(Part part, int column, int row)
            {
                return Photo.Take(part, all, column * width, (rows - 1 - row) * height, width, height);
            }

            public void Save(string file)
            {
                all.Apply();
                File.WriteAllBytes(file, ImageConversion.EncodeToJPG(all, 80));
                Object.Destroy(all);
            }
        }

        // Where a picture is taken from. Everything is in the first part's own directions: nose +y, roof -z, right +x.
        public class View
        {
            public Vector3 From;
            public Vector3? At;             // null: the middle, from as far away as it takes to see everything
            public float Distance = 2;      // metres, if At is given
        }

        // What Views noticed by itself; the runner writes it into the notes of the test that took the pictures.
        public static readonly List<string> Noticed = new List<string>();

        // Several views of joined parts in one file, three beside each other.
        public static void Views(List<Part> parts, string file, List<View> views)
        {
            const int width = 800, height = 500;
            int columns = Mathf.Min(3, views.Count), rows = (views.Count + 2) / 3;
            var all = new Texture2D(width * columns, height * rows, TextureFormat.RGB24, false);
            Transform root = parts[0].transform;
            List<Renderer> renderers = parts.SelectMany(p => Visible(p)).ToList();
            for (int i = 0; i < views.Count; i++)
            {
                View v = views[i];
                Vector3 up = Mathf.Abs(v.From.normalized.z) > 0.9f ? Vector3.up : Vector3.back;
                Vector3? at = v.At == null ? (Vector3?)null : root.TransformPoint(v.At.Value);
                Texture2D picture = Shoot(renderers, width, height, root.TransformDirection(v.From).normalized, root.TransformDirection(up), 0.5f, at, v.Distance);
                all.SetPixels32(i % 3 * width, (rows - 1 - i / 3) * height, width, height, picture.GetPixels32());
                Object.Destroy(picture);
                float flicker = Flicker(renderers, width, height, root.TransformDirection(v.From).normalized, root.TransformDirection(up), at, v.Distance);
                if (flicker > 0.002f)
                    Noticed.Add(string.Format("FLICKER in {0}, view {1}: {2:0.0} % of the part's pixels change with the camera's near limit alone, so surfaces lie too close together there", Path.GetFileName(file), i + 1, flicker * 100));
            }
            all.Apply();
            File.WriteAllBytes(file, ImageConversion.EncodeToJPG(all, 80));
            Object.Destroy(all);
        }

        // White specks on a deck come from markings so close above the planks that the graphics card can't tell which is in front.
        // The same view twice, with near limits like the game's: what differs is exactly that. Shadows depend on the limits too, so they are off.
        static float Flicker(List<Renderer> renderers, int width, int height, Vector3 from, Vector3 up, Vector3? at, float away)
        {
            ShadowQuality shadows = QualitySettings.shadows;
            Color32[] a, b;
            try
            {
                QualitySettings.shadows = ShadowQuality.Disable;
                a = Pixels(Shoot(renderers, width, height, from, up, 0.5f, at, away, 0.21f));
                b = Pixels(Shoot(renderers, width, height, from, up, 0.5f, at, away, 0.27f));
            }
            finally { QualitySettings.shadows = shadows; }
            int part = 0, differ = 0;
            for (int i = 0; i < a.Length; i++)
            {
                if (Apart(a[i], Back) >= 12) part++;
                if (Apart(a[i], b[i]) > 45) differ++;
            }
            return part == 0 ? 0 : differ / (float)part;
        }

        static int Apart(Color32 a, Color32 b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b); }

        static Color32[] Pixels(Texture2D picture)
        {
            Color32[] pixels = picture.GetPixels32();
            Object.Destroy(picture);
            return pixels;
        }

        static List<Renderer> Visible(Part part)
        {
            return part.FindModelComponents<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToList();
        }

        static readonly Color32 Back = new Color32(96, 120, 150, 255);

        // What the game shows. Call it after WaitForEndOfFrame.
        public static void Screen(string file)
        {
            var picture = new Texture2D(UnityEngine.Screen.width, UnityEngine.Screen.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0);
            File.WriteAllBytes(file, ImageConversion.EncodeToJPG(picture, 75));
            Object.Destroy(picture);
        }

        static Look Take(Part part, Texture2D sheet, int left, int bottom, int Width, int Height)
        {
            var look = new Look();
            List<Renderer> renderers = Visible(part);
            if (renderers.Count == 0) { look.Problems.Add("no visible mesh"); return look; }

            foreach (Renderer r in renderers)
                foreach (Material m in r.sharedMaterials)
                    if (m == null) look.Problems.Add("mesh " + r.name + " has no material");
                    else if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") == null)
                        look.Problems.Add("mesh " + r.name + " has no texture (" + m.shader.name + ")");
            look.Problems = look.Problems.Distinct().ToList();

            Texture2D picture = Shoot(renderers, Width, Height, new Vector3(1, 0.5f, 0.8f).normalized, Vector3.up, 0.25f);

            int count = 0;
            double sum = 0;
            Color32[] pixels = picture.GetPixels32();
            sheet.SetPixels32(left, bottom, Width, Height, pixels);
            foreach (Color32 c in pixels)
            {
                if (Mathf.Abs(c.r - Back.r) + Mathf.Abs(c.g - Back.g) + Mathf.Abs(c.b - Back.b) < 12) continue;
                count++;
                sum += (c.r + c.g + c.b) / 765.0;
            }
            look.Share = count / (float)(Width * Height);
            look.Brightness = count == 0 ? 0 : (float)(sum / count);
            Object.Destroy(picture);
            return look;
        }

        static Texture2D Shoot(List<Renderer> renderers, int Width, int Height, Vector3 from, Vector3 up, float light, Vector3? at = null, float away = 0, float near = 0)
        {
            Bounds box = renderers[0].bounds;
            foreach (Renderer r in renderers) box.Encapsulate(r.bounds);

            var holder = new GameObject("KerbachQA camera");
            var target = new RenderTexture(Width, Height, 24) { antiAliasing = 4 };
            var picture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            try
            {
                Camera camera = holder.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Back;
                camera.cullingMask = 1 << renderers[0].gameObject.layer;   // the part, not the hangar
                camera.fieldOfView = 30;
                float distance = at != null ? away : Mathf.Max(box.extents.magnitude, 0.05f) / Mathf.Sin(15 * Mathf.Deg2Rad);
                camera.nearClipPlane = near > 0 ? Mathf.Min(near, distance * 0.1f) : distance * 0.02f;
                camera.farClipPlane = distance * 4 + box.size.magnitude;
                Vector3 middle = at ?? box.center;
                holder.transform.position = middle + from * distance;
                holder.transform.LookAt(middle, up);
                Light lamp = holder.AddComponent<Light>();
                lamp.type = LightType.Directional;
                lamp.intensity = light;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                camera.targetTexture = null;
            }
            finally
            {
                RenderTexture.active = before;
                Object.DestroyImmediate(holder);
                Object.Destroy(target);
            }
            return picture;
        }
    }
}
