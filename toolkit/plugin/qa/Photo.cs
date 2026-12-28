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

        const int Width = 640, Height = 400;
        static readonly Color32 Back = new Color32(96, 120, 150, 255);

        public static Look Take(Part part, string file)
        {
            var look = new Look();
            List<Renderer> renderers = part.FindModelComponents<Renderer>()
                .Where(r => r.enabled && r.gameObject.activeInHierarchy && (r is MeshRenderer || r is SkinnedMeshRenderer)).ToList();
            if (renderers.Count == 0) { look.Problems.Add("no visible mesh"); return look; }

            foreach (Renderer r in renderers)
                foreach (Material m in r.sharedMaterials)
                    if (m == null) look.Problems.Add("mesh " + r.name + " has no material");
                    else if (m.HasProperty("_MainTex") && m.GetTexture("_MainTex") == null)
                        look.Problems.Add("mesh " + r.name + " has no texture (" + m.shader.name + ")");
            look.Problems = look.Problems.Distinct().ToList();

            Bounds box = renderers[0].bounds;
            foreach (Renderer r in renderers) box.Encapsulate(r.bounds);

            var holder = new GameObject("KerbachQA camera");
            var target = new RenderTexture(Width, Height, 24);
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
                float distance = Mathf.Max(box.extents.magnitude, 0.05f) / Mathf.Sin(15 * Mathf.Deg2Rad);
                camera.nearClipPlane = distance * 0.02f;
                camera.farClipPlane = distance * 4;
                Vector3 from = new Vector3(1, 0.5f, 0.8f).normalized;
                holder.transform.position = box.center + from * distance;
                holder.transform.LookAt(box.center);
                Light lamp = holder.AddComponent<Light>();
                lamp.type = LightType.Directional;
                lamp.intensity = 0.6f;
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

            int count = 0;
            double sum = 0;
            foreach (Color32 c in picture.GetPixels32())
            {
                if (Mathf.Abs(c.r - Back.r) + Mathf.Abs(c.g - Back.g) + Mathf.Abs(c.b - Back.b) < 12) continue;
                count++;
                sum += (c.r + c.g + c.b) / 765.0;
            }
            look.Share = count / (float)(Width * Height);
            look.Brightness = count == 0 ? 0 : (float)(sum / count);
            File.WriteAllBytes(file, ImageConversion.EncodeToJPG(picture, 80));
            Object.Destroy(picture);
            return look;
        }
    }
}
