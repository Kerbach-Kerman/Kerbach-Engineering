// ShipMarkTests [OUT.json SHIP]: shoots at designed ships without KSP. A shot stops at the collision shape, which on a ship lies up to metres beside the skin: how far off, and does each mark find the skin? With a file, one ship with her marks for a picture.
using System; using System.Collections.Generic; using System.Diagnostics; using System.Globalization; using System.IO; using System.Linq; using KerbachEngineering.Design; using KerbachEngineering.Marks; using UnityEngine;
namespace UnityEngine { public static class Time { public static float time, unscaledTime, realtimeSinceStartup; public static int frameCount; } }
static class ShipMarkTests
{
    static bool bad; static void Say(bool ok, string what) { Console.WriteLine((ok ? "ok     " : "WRONG  ") + what); if (!ok) bad = true; }
    static Matrix4x4 One { get { var m = new Matrix4x4(); m.m00 = m.m11 = m.m22 = m.m33 = 1; return m; } }
    static readonly System.Random dice = new System.Random(4); static float R(float a, float b) { return a + (b - a) * (float)dice.NextDouble(); }

    // the planes of a convex shape: every three corners with all others on one side
    static List<KeyValuePair<Vector3, float>> Planes(Vector3[] p)
    {
        var all = new List<KeyValuePair<Vector3, float>>(); int n = p.Length;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) for (int k = j + 1; k < n; k++)
                {
                    Vector3 m = Vector3.Cross(p[j] - p[i], p[k] - p[i]); if (m.magnitude < 1e-3f) continue; m = m.normalized; float d = Vector3.Dot(m, p[i]), low = 0, high = 0; foreach (Vector3 q in p) { float e = Vector3.Dot(m, q) - d; low = Mathf.Min(low, e); high = Mathf.Max(high, e); }
                    if (low < -.01f && high > .01f) continue; if (high > .01f) { m = -m; d = -d; } if (!all.Any(a => Vector3.Dot(a.Key, m) > .99999f && Mathf.Abs(a.Value - d) < .01f)) all.Add(new KeyValuePair<Vector3, float>(m, d));
                }
        return all;
    }
    static bool Enter(List<KeyValuePair<Vector3, float>> solid, Vector3 from, Vector3 way, out float at, out Vector3 normal)
    {
        float a = -1e9f, b = 1e9f; normal = Vector3.zero; at = 0; foreach (var f in solid) { float k = Vector3.Dot(f.Key, way), d = f.Value - Vector3.Dot(f.Key, from); if (Mathf.Abs(k) < 1e-7f) { if (d < 0) return false; continue; } d /= k; if (k < 0) { if (d > a) { a = d; normal = f.Key; } } else b = Mathf.Min(b, d); }
        at = a; return a < b && a > 0;
    }

    static int Main(string[] a)
    {
        foreach (string line in a.Length > 1 ? new[] { a[1] } : new[] { ShipKind.All[0].First, ShipDesign.Of("Forrestal").ToString(), ShipDesign.Of("Casablanca").ToString(), "kind:dd Fletcher", "kind:sub Type VIIC" })
        {
            string title = line.Substring(line.IndexOf(' ') + 1), design = line.StartsWith("kind:dd") ? DestroyerDesign.Of(title).ToString() : line.StartsWith("kind:sub") ? SubDesign.Of(title).ToString() : line; if (line.StartsWith("kind:") && !design.StartsWith("kind:")) design = line.Substring(0, line.IndexOf(' ') + 1) + design;
            ShipPlan plan = ShipKind.Of(design).Plan(design); ShipModel m = plan.Model(); var solids = m.solids.Select(s => Planes(s.Select(ShipBuilder.Ready).ToArray())).ToList(); var skins = m.skins.Where(s => s.Value.triangles.Count > 0 && !MarkStyle.Over("Ship_" + s.Key)).ToDictionary(s => s.Key, s => new SkinMesh(s.Value.vertices.ToArray(), s.Value.normals.ToArray(), s.Value.triangles.ToArray()));
            var away = new List<float>(); int shots = 0, lost = 0, near = 0; var clock = new Stopwatch(); var worst = 0.0;
            while (shots < 1500)
            {
                // at any place of her, from the side, ahead or above
                float turn = R(0, 6.283f), up = R(-.05f, .9f); var way = -new Vector3(Mathf.Cos(turn) * Mathf.Cos(up), Mathf.Sin(turn) * Mathf.Cos(up), -Mathf.Sin(up)); var aim = new Vector3(R(-.5f, .5f) * plan.beam, R(-.5f, .5f) * plan.length, -R(0, plan.deck + 10)); Vector3 from = aim - way * 600; float first = 1e9f, t; Vector3 n, normal = Vector3.zero;
                foreach (var s in solids) if (Enter(s, from, way, out t, out n) && t < first) { first = t; normal = n; } if (first > 1e8f) continue; shots++; Vector3 at = from + way * first; clock.Reset(); clock.Start(); float off = MarkStyle.FarShip; bool found = false; Vector3 p = at, q = normal;
                foreach (Vector3 along in new[] { way, -normal }) { foreach (SkinMesh s in skins.Values) if (s.Meet(One, One, at, along, ref off, out p, out q)) found = true; if (found) break; }
                worst = Math.Max(worst, clock.Elapsed.TotalMilliseconds); if (found) { away.Add(off); if (off < .4f) near++; } else lost++;
            }
            away.Sort(); Func<double, float> w = x => away[(int)(x * (away.Count - 1))];
            Say(lost < shots * .1, string.Format(CultureInfo.InvariantCulture, "{0}: {1} shots; skin within .4 m {2:0} %, half within {3:0.00} m, nine of ten within {4:0.00}, 99 of 100 {5:0.00}; no skin {6:0.0} %; slowest search {7:0.0} ms", line.Substring(0, Math.Min(24, line.Length)), shots, 100f * near / shots, w(.5), w(.9), w(.99), 100f * lost / shots, worst));
            // the marks themselves, as HitMarks.cs lays them: over the borders of the surfaces
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>(); int laid = 0, over = 0; clock.Reset(); clock.Start();
            Action<Vector3, Vector3, Mark, float> mark = (at, way, kind, size) =>
            {
                float off = MarkStyle.FarShip; Vector3 spot = at, face = -way, p, q; string on = null; foreach (var s in skins) if (s.Value.Meet(One, One, at, way, ref off, out p, out q)) { spot = p; face = q; on = s.Key; } if (on == null) return;
                Vector3 top = Vector3.Cross(face, Mathf.Abs(face.y) > .9f ? Vector3.right : Vector3.up); Rect sheet = MarkStyle.Place(kind, dice.Next(4)); int on_ = 0;
                foreach (var s in skins) { Patch o = s.Value.Cut(One, One, spot, face, top.normalized, size, sheet, s.Key == "deck" ? .07f : SkinMesh.Lift); if (o == null) continue; on_++; int first = v.Count; v.AddRange(o.v); uv.AddRange(o.uv); tri.AddRange(o.t.Select(x => x + first)); } if (on_ > 0) laid++; if (on_ > 1) over++;
            };
            float L = plan.length, D = plan.deck; mark(new Vector3(0, L * .24f, -D - 1), new Vector3(0, 0, 1), Mark.Torn, 6); mark(new Vector3(-3, -L * .2f, -D - 1), new Vector3(0, 0, 1), Mark.PlateHole, 2); mark(new Vector3(plan.beam * .5f, L * .1f, -D * .45f), new Vector3(-1, 0, 0), Mark.Torn, 12);
            for (int i = 0; i < 60; i++) { var at = new Vector3(plan.beam * .5f, R(-.35f, .35f) * L, -R(D * .45f, D * 1.05f)); var kinds = new[] { Mark.Hole, Mark.PlateHole, Mark.Torn, Mark.Burst, Mark.Dent }; Mark kind = kinds[dice.Next(5)]; float mm = new[] { 20f, 40, 127, 203 }[dice.Next(4)]; mark(at, new Vector3(-1, R(-.3f, .3f), 0).normalized, kind, MarkStyle.Size(kind, mm)); }
            Say(laid > 55, string.Format(CultureInfo.InvariantCulture, "  {0} of 63 marks laid, {1} across more than one surface, {2:0.0} ms each", laid, over, clock.Elapsed.TotalMilliseconds / 63));
            if (a.Length > 1) File.WriteAllText(a[0], "{\"v\":[" + string.Join(",", v.Select(x => string.Format(CultureInfo.InvariantCulture, "[{0:0.0000},{1:0.0000},{2:0.0000}]", x.x, x.y, x.z)).ToArray()) + "],\"uv\":[" + string.Join(",", uv.Select(x => string.Format(CultureInfo.InvariantCulture, "[{0:0.00000},{1:0.00000}]", x.x, x.y)).ToArray()) + "],\"t\":[" + string.Join(",", tri.Select(x => x.ToString()).ToArray()) + "]}");
        }
        return bad ? 1 : 0;
    }
}
