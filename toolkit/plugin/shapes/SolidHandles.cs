// Draws handles that look like the arrows of KSP's own move tool, for any editor tool of this mod. Call it from OnGUI's Repaint event: Arrow, Bow and
// Ball collect triangles, Flush draws them over the scene. Knows nothing about fuselages.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering
{
    public static class SolidHandles
    {
        // where a point of the world is on the screen, y downwards as the window counts; false if it is behind the camera
        public static bool OnScreen(Camera camera, Vector3 world, out Vector2 at)
        {
            Vector3 p = camera.WorldToScreenPoint(world);
            at = new Vector2(p.x / Scaled.Factor, Screen.height - p.y / Scaled.Factor);
            return p.z > .05f;
        }

        // metres that one pixel is at a place in the world
        public static float PixelAt(Camera camera, Vector3 world)
        {
            Vector2 here, there;
            OnScreen(camera, world, out here); OnScreen(camera, world + camera.transform.right, out there);
            return 1 / Mathf.Max(1, (there - here).magnitude);
        }

        // ---- solid shapes, lit from above the player's left shoulder and laid flat on the screen as triangles

        public const float Head = 30;                              // pixels an arrow's head is long
        static readonly List<Vector2> corners = new List<Vector2>();
        static readonly List<Color> colors = new List<Color>();
        static Material solid;

        public static void Arrow(Camera camera, Vector3 tail, Vector3 tip, float pixel, Color color)
        {
            Vector3 way = (tip - tail).normalized, neck = tip - way * Head * pixel;
            // the farther piece first
            bool towards = Vector3.Dot(way, camera.transform.position - neck) > 0;
            if (!towards) Cone(camera, neck, tip, 9.5f * pixel, 0, color);
            Cone(camera, tail, neck, .9f * pixel, 2.2f * pixel, color);
            if (towards) Cone(camera, neck, tip, 9.5f * pixel, 0, color);
        }

        // a bow round a middle, through a point (top) and running there in the given direction, with a head at each end
        public static void Bow(Camera camera, Vector3 middle, Vector3 top, Vector3 way, float pixel, Color color)
        {
            Vector3 out0 = top - middle;
            float far = out0.magnitude, turn = Mathf.Min(.6f, 28 * pixel / far);
            out0 /= far;
            Vector3 forward = (way - out0 * Vector3.Dot(way, out0)).normalized;
            System.Func<float, Vector3> on = a => middle + (out0 * Mathf.Cos(a) + forward * Mathf.Sin(a)) * far;
            const int parts = 8;
            for (int i = 0; i < parts; i++) Cone(camera, on(turn * (2f * i / parts - 1)), on(turn * (2f * (i + 1) / parts - 1)), 1.8f * pixel, 1.8f * pixel, color);
            foreach (int end in new[] { 1, -1 })
            {
                Vector3 along = (forward * Mathf.Cos(turn) - out0 * end * Mathf.Sin(turn)) * end;
                Cone(camera, on(turn * end), on(turn * end) + along * 23 * pixel, 8.5f * pixel, 0, color);
            }
        }

        // a round piece that runs from one point to another, with a radius at each; closed at the first
        static void Cone(Camera camera, Vector3 from, Vector3 to, float r0, float r1, Color color)
        {
            const int sides = 14;
            Vector3 eye = camera.transform.position, way = to - from;
            float length = way.magnitude;
            if (length < 1e-6f) return;
            way /= length;
            Vector3 a = Vector3.Cross(way, Mathf.Abs(way.y) < .9f ? Vector3.up : Vector3.right).normalized, b = Vector3.Cross(way, a);
            Vector2 middle;
            if (!OnScreen(camera, from, out middle)) return;
            bool end = Vector3.Dot(way, from - eye) > 0;                // its flat end shows
            for (int i = 0; i < sides; i++)
            {
                float u = 2 * Mathf.PI * i / sides, v = 2 * Mathf.PI * (i + 1) / sides, w = (u + v) / 2;
                Vector3 p = a * Mathf.Cos(u) + b * Mathf.Sin(u), q = a * Mathf.Cos(v) + b * Mathf.Sin(v), n = a * Mathf.Cos(w) + b * Mathf.Sin(w);
                Vector2 p0, q0, p1, q1;
                if (!OnScreen(camera, from + p * r0, out p0) || !OnScreen(camera, from + q * r0, out q0) || !OnScreen(camera, to + p * r1, out p1) || !OnScreen(camera, to + q * r1, out q1)) return;
                n = (n * length + way * (r0 - r1)).normalized;
                if (end) Triangle(middle, p0, q0, Lit(camera, -way, color));
                if (Vector3.Dot(n, eye - (from + (p + q) / 2 * r0)) <= 0) continue;
                Color shade = Lit(camera, n, color);
                Triangle(p0, q0, p1, shade);
                if (r1 > 0) Triangle(q0, q1, p1, shade);
            }
        }

        static Color Lit(Camera camera, Vector3 normal, Color color)
        {
            Vector3 light = (camera.transform.up * .7f - camera.transform.right * .4f - camera.transform.forward * .6f).normalized;
            float bright = .55f + .5f * Mathf.Max(0, Vector3.Dot(normal, light));
            return new Color(Mathf.Min(1, color.r * bright), Mathf.Min(1, color.g * bright), Mathf.Min(1, color.b * bright), 1);
        }

        public static void Ball(Vector2 at, float r, Color color, float alpha)
        {
            Disc(at, r + 1.5f, new Color(0, 0, 0, .7f * alpha));
            Disc(at, r, new Color(color.r * .72f, color.g * .72f, color.b * .72f, alpha));
            Disc(at - new Vector2(.18f, .22f) * r, r * .68f, new Color(color.r, color.g, color.b, alpha));
        }

        static void Disc(Vector2 at, float r, Color color)
        {
            for (int i = 0; i < 16; i++) Triangle(at, at + new Vector2(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8)) * r, at + new Vector2(Mathf.Cos((i + 1) * Mathf.PI / 8), Mathf.Sin((i + 1) * Mathf.PI / 8)) * r, color);
        }

        static void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) { corners.Add(a); corners.Add(b); corners.Add(c); colors.Add(color); }

        // hands the collected triangles to the graphics card, over everything that is there
        public static void Flush()
        {
            if (solid == null)
            {
                solid = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                solid.SetInt("_SrcBlend", 5); solid.SetInt("_DstBlend", 10);                // blend by alpha
                solid.SetInt("_Cull", 0); solid.SetInt("_ZWrite", 0); solid.SetInt("_ZTest", 8);        // both faces, never hidden
            }
            GL.PushMatrix();
            solid.SetPass(0);
            GL.LoadPixelMatrix();
            GL.Begin(GL.TRIANGLES);
            for (int i = 0; i < corners.Count; i++)
            {
                GL.Color(colors[i / 3]);
                GL.Vertex3(corners[i].x * Scaled.Factor, (Screen.height - corners[i].y) * Scaled.Factor, 0);
            }
            GL.End();
            GL.PopMatrix();
            corners.Clear(); colors.Clear();
        }
    }
}
