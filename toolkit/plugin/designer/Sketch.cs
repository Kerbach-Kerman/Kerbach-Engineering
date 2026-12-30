// The drawing in a designer window: flat pieces that belong to a tab, painted into one picture and found again under the pointer. Knows no family of parts.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>One flat piece, in centimetres, x to the right and y down. More than one outline: the second is a hole in the first.</summary>
    public class Piece
    {
        public string tab;
        public Vector2[][] outlines;
        public Color32 fill, line = new Color32(13, 15, 12, 255);
        public float width = 1;                                 // of the line, in window units
        public bool open;                                       // only a line, not closed and without a filling
    }

    /// <summary>One view of the part, its pieces from back to front. frame: what must be seen of it.</summary>
    public class SketchView
    {
        public string title;
        public Rect frame;
        public List<Piece> pieces = new List<Piece>();

        public Piece Add(string tab, int color, params Vector2[][] outlines) { var p = new Piece { tab = tab, fill = Rgb(color), outlines = outlines }; pieces.Add(p); return p; }
        public Piece Box(string tab, int color, float x, float y, float wide, float high) { return Add(tab, color, new[] { new Vector2(x, y), new Vector2(x + wide, y), new Vector2(x + wide, y + high), new Vector2(x, y + high) }); }
        public Piece Shape(string tab, int color, params float[] xy) { return Add(tab, color, Points(xy)); }
        public Piece Round(string tab, int color, float x, float y, float rx, float ry = 0) { return Add(tab, color, Circle(x, y, rx, ry == 0 ? rx : ry)); }
        public void Line(string tab, int color, params float[] xy) { pieces.Add(new Piece { tab = tab, line = Rgb(color), outlines = new[] { Points(xy) }, open = true }); }
        /// <summary>A bar from radius a to b at an angle (0 = up, clockwise), with its half width at each end.</summary>
        public Piece Spoke(string tab, int color, float x, float y, float a, float b, float angle, float wa, float wb)
        {
            float s = Mathf.Sin(angle * Mathf.Deg2Rad), c = -Mathf.Cos(angle * Mathf.Deg2Rad);
            Func<float, float, Vector2> at = (r, t) => new Vector2(x + s * r - c * t, y + c * r + s * t);
            return Add(tab, color, new[] { at(a, -wa), at(b, -wb), at(b, wb), at(a, wa) });
        }

        public static Vector2[] Points(params float[] xy) { var p = new Vector2[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[2 * i], xy[2 * i + 1]); return p; }
        public static Vector2[] Circle(float x, float y, float rx, float ry) { var p = new Vector2[32]; for (int i = 0; i < 32; i++) p[i] = new Vector2(x + rx * Mathf.Cos(i * Mathf.PI / 16), y + ry * Mathf.Sin(i * Mathf.PI / 16)); return p; }
        public static Color32 Rgb(int c) { return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
    }

    /// <summary>A name in the drawing, shown while its tab is open. at: in the first view.</summary>
    public struct SketchLabel { public string tab, text; public Vector2 at; public SketchLabel(string tab, string text, float x, float y) { this.tab = tab; this.text = text; at = new Vector2(x, y); } }

    /// <summary>most: window units for a centimetre, at most.</summary>
    public class Sketch { public float most = 1.4f; public SketchView side = new SketchView { title = "Side" }, front = new SketchView { title = "Front" }; public List<SketchLabel> labels = new List<SketchLabel>(); }

    /// <summary>Where a view stands in the window, and how large.</summary>
    public struct Fit
    {
        public float scale; public Vector2 zero;
        public Fit(Rect frame, Rect place, float most)
        {
            scale = Mathf.Min(most, Mathf.Min(place.width / frame.width, place.height / frame.height));
            zero = place.center - frame.center * scale;
        }
        public Vector2 To(Vector2 p) { return zero + p * scale; }
        public Vector2 Back(Vector2 p) { return (p - zero) / scale; }
    }

    /// <summary>Paints pieces into an array of pixels, with smooth edges. The first pixel is the upper left one.</summary>
    public class Painter
    {
        const int Fine = 4;                                     // lines of samples for each line of pixels
        public readonly int wide, high;
        public readonly Color32[] pixels;
        readonly float size;                                    // pixels for a unit
        readonly float[] cover;
        readonly List<float> cuts = new List<float>();

        public Painter(int wide, int high, float size, Color32 ground)
        {
            this.wide = wide; this.high = high; this.size = size; pixels = new Color32[wide * high]; cover = new float[wide + 1];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = ground;
        }

        /// <summary>One view. open: the tab whose pieces get a bright outline.</summary>
        public void Paint(SketchView view, Fit fit, Rect clip, string open, Color32 bright)
        {
            foreach (Piece piece in view.pieces)
            {
                var o = new Vector2[piece.outlines.Length][];
                for (int i = 0; i < o.Length; i++) { o[i] = new Vector2[piece.outlines[i].Length]; for (int j = 0; j < o[i].Length; j++) o[i][j] = fit.To(piece.outlines[i][j]) * size; }
                if (!piece.open) Fill(o, piece.fill, clip);
                bool lit = piece.tab == open && !piece.open; float w = Mathf.Max(1, (lit ? 2 : piece.width) * size) / 2;
                foreach (Vector2[] line in o)
                    for (int i = 0; i < line.Length - (piece.open ? 1 : 0); i++)
                    {
                        Vector2 a = line[i], b = line[(i + 1) % line.Length], along = b - a; float far = along.magnitude;
                        if (far < 1e-4f) continue;
                        along *= w / far; var across = new Vector2(-along.y, along.x); if (!piece.open) { a -= along * .5f; b += along * .5f; }
                        Fill(new[] { new[] { a - across, b - across, b + across, a + across } }, lit ? bright : piece.line, clip);
                    }
            }
        }

        void Fill(Vector2[][] outlines, Color32 color, Rect clip)
        {
            float top = float.MaxValue, end = float.MinValue, left = clip.xMin * size, right = Mathf.Min(wide, clip.xMax * size);
            foreach (Vector2[] line in outlines) foreach (Vector2 p in line) { top = Mathf.Min(top, p.y); end = Mathf.Max(end, p.y); }
            int from = Mathf.Max(Mathf.CeilToInt(clip.yMin * size), Mathf.FloorToInt(top)), to = Mathf.Min(Mathf.Min(high, Mathf.FloorToInt(clip.yMax * size)) - 1, Mathf.FloorToInt(end));
            for (int y = from; y <= to; y++)
            {
                int first = wide, last = -1;
                for (int s = 0; s < Fine; s++)
                {
                    float at = y + (s + .5f) / Fine; cuts.Clear();
                    foreach (Vector2[] line in outlines)
                        for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                            if (line[i].y > at != line[j].y > at) cuts.Add(line[j].x + (at - line[j].y) / (line[i].y - line[j].y) * (line[i].x - line[j].x));
                    cuts.Sort();
                    for (int i = 0; i + 1 < cuts.Count; i += 2)
                    {
                        float a = Mathf.Max(left, cuts[i]), b = Mathf.Min(right, cuts[i + 1]);
                        if (b <= a) continue;
                        int ia = (int)a, ib = Mathf.Min(wide - 1, (int)b);
                        if (ia == ib) cover[ia] += b - a; else { cover[ia] += ia + 1 - a; for (int x = ia + 1; x < ib; x++) cover[x]++; cover[ib] += b - ib; }
                        first = Mathf.Min(first, ia); last = Mathf.Max(last, ib);
                    }
                }
                for (int x = first; x <= last; x++)
                {
                    float share = Mathf.Min(1, cover[x] / Fine) * color.a / 255; cover[x] = 0;
                    if (share <= 0) continue;
                    Color32 u = pixels[y * wide + x];
                    pixels[y * wide + x] = new Color32((byte)(u.r + (color.r - u.r) * share), (byte)(u.g + (color.g - u.g) * share), (byte)(u.b + (color.b - u.b) * share), 255);
                }
            }
        }

        /// <summary>The tab of the frontmost piece at this place of the view, or null.</summary>
        public static string At(SketchView view, Vector2 p)
        {
            for (int n = view.pieces.Count - 1; n >= 0; n--)
            {
                Piece piece = view.pieces[n]; bool inside = false;
                if (piece.open) continue;
                foreach (Vector2[] line in piece.outlines)
                    for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                        if (line[i].y > p.y != line[j].y > p.y && p.x < line[j].x + (p.y - line[j].y) / (line[i].y - line[j].y) * (line[i].x - line[j].x)) inside = !inside;
                if (inside) return piece.tab;
            }
            return null;
        }
    }
}
