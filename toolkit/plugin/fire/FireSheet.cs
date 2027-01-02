// Turns the pictures of a fire (OpenFire.cs) into triangles for one mesh with one material, kerbach_fire.png: 8 x 8 pictures, the upper half flames, the lower half smoke, the first at the top left. Plain C#, no calls into Unity or KSP.
// A half-clear picture that changes into the next: both are drawn, and at no moment are both thin, or the fire would pulse.
using System;
using System.Collections.Generic;

namespace KerbachEngineering.Fires
{
    public struct Corner { public float x, y, z, u, v, r, g, b, a; }

    public static class FireSheet
    {
        const int Across = 8; const float Cell = 1f / Across, Rim = Cell / 256;

        /// <summary>Four corners for each picture, in the order 0 1 2, 0 2 3. from: the point that the corners are counted from. right, rise: the eye's own, length 1. Draw with both sides visible.</summary>
        public static void Build(List<Puff> puffs, Spot from, Spot eye, Spot up, Spot right, Spot rise, List<Corner> into)
        {
            into.Clear();
            foreach (Puff p in puffs)
            {
                double sx, sy, sz, hx, hy, hz, x = p.x - from.x, y = p.y - from.y, z = p.z - from.z;        // s: half the width; h: half the height
                if (p.flame)
                {
                    double ex = eye.x - p.x, ey = eye.y - p.y, ez = eye.z - p.z, far = Math.Max(.01, Math.Sqrt(ex * ex + ey * ey + ez * ez)), over = (ex * up.x + ey * up.y + ez * up.z) / far;
                    hx = up.x * p.high + p.leanX; hy = up.y * p.high + p.leanY; hz = up.z * p.high + p.leanZ; sx = up.y * ez - up.z * ey; sy = up.z * ex - up.x * ez; sz = up.x * ey - up.y * ex; double n = Math.Sqrt(sx * sx + sy * sy + sz * sz), k = .6 * over * over * p.high;
                    if (n < far * .05) { sx = right.x; sy = right.y; sz = right.z; n = 1; } n = p.wide / 2 / n; sx *= n; sy *= n; sz *= n;
                    hx += rise.x * k; hy += rise.y * k; hz += rise.z * k; x += hx / 2 - rise.x * k * .7; y += hy / 2 - rise.y * k * .7; z += hz / 2 - rise.z * k * .7; hx /= 2; hy /= 2; hz /= 2;      // from above an upright picture would be a line: it leans over to the eye
                }
                else
                {
                    double c = Math.Cos(p.turn * Math.PI / 180), s = Math.Sin(p.turn * Math.PI / 180), w = p.wide / 2, h = p.high / 2; sx = (right.x * c + rise.x * s) * w; sy = (right.y * c + rise.y * s) * w; sz = (right.z * c + rise.z * s) * w; hx = (rise.x * c - right.x * s) * h; hy = (rise.y * c - right.y * s) * h; hz = (rise.z * c - right.z * s) * h;
                }
                for (int pic = 0; pic < 2; pic++)
                {
                    float a = p.a * Math.Min(1, 2 * (pic == 0 ? 1 - p.mix : p.mix)); int f = pic == 0 ? p.frame : p.next; if (a < .004f || (pic == 1 && p.next == p.frame)) continue; if (!p.flame) f += OpenFire.FlameFrames;
                    float u0 = f % Across * Cell + Rim, u1 = u0 + Cell - 2 * Rim, v1 = 1 - f / Across * Cell - Rim, v0 = v1 - Cell + 2 * Rim;
                    for (int i = 0; i < 4; i++)
                    {
                        int l = i == 1 || i == 2 ? 1 : -1, t = i > 1 ? 1 : -1; into.Add(new Corner { x = (float)(x + sx * l + hx * t), y = (float)(y + sy * l + hy * t), z = (float)(z + sz * l + hz * t), u = l > 0 ? u1 : u0, v = t > 0 ? v1 : v0, r = p.r, g = p.g, b = p.b, a = a });
                    }
                }
            }
        }
    }
}
