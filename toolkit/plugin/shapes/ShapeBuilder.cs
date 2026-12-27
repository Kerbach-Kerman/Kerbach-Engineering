// The shape builder of the procedural parts: blends outlines (profiles) along an axis into a skin, end plates and a collision shape, and measures
// them. Plain mathematics without calls into the running game, so tests/ShapeTests.cs can check it outside KSP.
// Axes are the part's: +Y forward, X sideways, +Z towards the belly in the spaceplane hangar. Lengths in metres.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>A closed outline seen along the axis. x = sideways, y = the part's Z. The last point repeats the first; a sharp corner is two or more
    /// points in one place with different normals. All profiles blended together need the same number of points.</summary>
    public class Profile
    {
        public const int CornerSteps = 8;
        public Vector2[] points, normals;
        public float[] along;               // share of the way round, 0 to 1
        public float perimeter;

        /// <summary>A rectangle whose corners are quarter ellipses. roundness 0 = box, 1 = ellipse (a circle if width = height).</summary>
        public static Profile Rounded(float width, float height, float roundness)
        {
            float hw = width / 2, hh = height / 2, r = Mathf.Clamp01(roundness);
            var p = new List<Vector2>();
            var n = new List<Vector2>();
            p.Add(new Vector2(0, hh)); n.Add(new Vector2(0, 1));
            for (int quarter = 0; quarter < 4; quarter++)
            {
                float sx = quarter < 2 ? 1 : -1, sy = quarter == 0 || quarter == 3 ? 1 : -1;
                var centre = new Vector2(sx * hw * (1 - r), sy * hh * (1 - r));
                for (int i = 0; i <= CornerSteps; i++)
                {
                    float a = (quarter + (float)i / CornerSteps) * Mathf.PI / 2, s = Mathf.Sin(a), c = Mathf.Cos(a);
                    p.Add(centre + new Vector2(r * hw * s, r * hh * c));
                    n.Add(new Vector2(s / hw, c / hh).normalized);
                }
            }
            p[p.Count - 1] = p[0]; n[n.Count - 1] = n[0];        // closed exactly
            return new Profile(p.ToArray(), n.ToArray());
        }

        public Profile(Vector2[] points, Vector2[] normals)
        {
            this.points = points;
            this.normals = normals;
            along = new float[points.Length];
            for (int i = 1; i < points.Length; i++) along[i] = along[i - 1] + (points[i] - points[i - 1]).magnitude;
            perimeter = along[points.Length - 1];
            for (int i = 0; i < points.Length; i++) along[i] /= perimeter;
        }
    }

    /// <summary>A mesh as plain arrays. Triangles are wound so that cross(b - a, c - a) points outwards, as Unity wants.</summary>
    public class MeshData
    {
        public List<Vector3> vertices = new List<Vector3>(), normals = new List<Vector3>();
        public List<Vector4> tangents = new List<Vector4>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int> triangles = new List<int>();

        public void Triangle(int a, int b, int c)
        {
            Vector3 p = vertices[a], q = vertices[b], r = vertices[c];
            if (!p.Equals(q) && !q.Equals(r) && !r.Equals(p))       // skips the points stacked in a sharp corner; Equals is exact, == is not
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
            }
        }

        public void Vertex(Vector3 position, Vector3 normal, Vector3 uDirection, Vector3 vDirection, Vector2 texture)
        {
            Vector3 t = (uDirection - normal * Vector3.Dot(normal, uDirection)).normalized;
            float hand = Vector3.Dot(Vector3.Cross(normal, t), vDirection) < 0 ? -1 : 1;
            vertices.Add(position); normals.Add(normal); tangents.Add(new Vector4(t.x, t.y, t.z, hand)); uv.Add(texture);
        }
    }

    public class Body
    {
        public MeshData skin = new MeshData(), ends = new MeshData();
        public MeshData hull = new MeshData();                  // the collision shape: positions and faces only, the two end outlines joined.
                                                                // Closed and outward facing, because Ferram Aerospace may measure it in place of the skin
        public float skinArea, volume;                          // m2 without the end plates, m3
        public Vector3 skinCentre;                              // centre of the skin's area: the centre of mass of an empty shell
    }

    public static class ShapeBuilder
    {
        const int Rings = 4;
        const float PanelSize = 1f;                             // metres one picture of the skin covers, before rounding to whole panels

        /// <summary>A straight blend between two outlines, the first at y = -length/2 and the second at +length/2.</summary>
        public static Body Section(float length, Profile rear, Profile front)
        {
            var body = new Body();
            int count = rear.points.Length;
            float across = Mathf.Max(1, Mathf.Round((rear.perimeter + front.perimeter) / 2 / PanelSize)), lengthwise = Mathf.Max(1, Mathf.Round(length / PanelSize));
            for (int ring = 0; ring <= Rings; ring++)
            {
                float t = (float)ring / Rings;
                for (int i = 0; i < count; i++)
                {
                    Vector2 p = ring == 0 ? rear.points[i] : ring == Rings ? front.points[i] : Vector2.Lerp(rear.points[i], front.points[i], t);     // the ends exactly, to meet the end plates
                    Vector2 n = Vector2.Lerp(rear.normals[i], front.normals[i], t).normalized;
                    // two very different outlines: their blended normals can point well away from the skin between them, so measure it there
                    int before = i == 0 ? count - 2 : i - 1, after = i == count - 1 ? 1 : i + 1;
                    Vector2 round = Vector2.Lerp(rear.points[after], front.points[after], t) - Vector2.Lerp(rear.points[before], front.points[before], t);
                    var measured = new Vector2(-round.y, round.x).normalized;
                    if (round.sqrMagnitude > 1e-10f && Vector2.Dot(n, measured) < .8f) n = measured;
                    Vector2 slope = (front.points[i] - rear.points[i]) / length;
                    var normal = new Vector3(n.x, -Vector2.Dot(slope, n), n.y).normalized;
                    float u = (rear.along[i] + front.along[i]) / 2;
                    body.skin.Vertex(new Vector3(p.x, (t - .5f) * length, p.y), normal, new Vector3(n.y, 0, -n.x), Vector3.up, new Vector2(u * across, t * lengthwise));
                }
            }
            for (int ring = 0; ring < Rings; ring++)
                for (int i = 0; i < count - 1; i++)
                {
                    int a = ring * count + i, b = a + 1, c = a + count, d = c + 1;
                    body.skin.Triangle(a, b, d);
                    body.skin.Triangle(a, d, c);
                }
            End(body.ends, rear, -length / 2, -1);
            End(body.ends, front, length / 2, 1);
            MeshData hull = body.hull;
            for (int i = 0; i < count; i++)
            {
                hull.vertices.Add(new Vector3(rear.points[i].x, -length / 2, rear.points[i].y));
                hull.vertices.Add(new Vector3(front.points[i].x, length / 2, front.points[i].y));
            }
            hull.vertices.Add(new Vector3(0, -length / 2, 0));
            hull.vertices.Add(new Vector3(0, length / 2, 0));
            for (int i = 0; i < count - 1; i++)
            {
                int a = 2 * i, b = a + 2, c = a + 1, d = a + 3;
                hull.Triangle(a, b, d);
                hull.Triangle(a, d, c);
                hull.Triangle(2 * count, b, a);
                hull.Triangle(2 * count + 1, c, d);
            }
            Measure(body);
            return body;
        }

        // a flat plate, a fan round its middle; the picture lies flat on it at its real size, a panel line half a metre either side of the middle
        static void End(MeshData mesh, Profile profile, float y, int side)
        {
            int first = mesh.vertices.Count, count = profile.points.Length;
            var normal = new Vector3(0, side, 0);
            mesh.Vertex(new Vector3(0, y, 0), normal, Vector3.right, Vector3.forward, new Vector2(.5f, .5f) / PanelSize);
            foreach (Vector2 p in profile.points)
                mesh.Vertex(new Vector3(p.x, y, p.y), normal, Vector3.right, Vector3.forward, (p + new Vector2(.5f, .5f)) / PanelSize);
            for (int i = 1; i < count; i++)
                if (side > 0) mesh.Triangle(first, first + i, first + i + 1); else mesh.Triangle(first, first + i + 1, first + i);
        }

        static void Measure(Body body)
        {
            foreach (MeshData mesh in new[] { body.skin, body.ends })
                for (int i = 0; i < mesh.triangles.Count; i += 3)
                {
                    Vector3 a = mesh.vertices[mesh.triangles[i]], b = mesh.vertices[mesh.triangles[i + 1]], c = mesh.vertices[mesh.triangles[i + 2]];
                    body.volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6;
                    if (mesh != body.skin) continue;
                    float area = Vector3.Cross(b - a, c - a).magnitude / 2;
                    body.skinArea += area;
                    body.skinCentre += (a + b + c) / 3 * area;
                }
            body.skinCentre /= body.skinArea;
        }
    }

    /// <summary>The sizes of a fuselage section, and where things attached to it belong.</summary>
    public struct SectionSize
    {
        public float length, frontWidth, frontHeight, frontRoundness, rearWidth, rearHeight, rearRoundness;

        public Body Build()
        {
            return ShapeBuilder.Section(length, Profile.Rounded(rearWidth, rearHeight, rearRoundness), Profile.Rounded(frontWidth, frontHeight, frontRoundness));
        }

        /// <summary>Where a point on this section goes when the section becomes the other one: same share of the length, same side.</summary>
        public Vector3 Move(Vector3 point, SectionSize to)
        {
            float t = Mathf.Clamp01(point.y / length + .5f);
            return new Vector3(point.x * Mathf.Lerp(to.rearWidth, to.frontWidth, t) / Mathf.Lerp(rearWidth, frontWidth, t), point.y * to.length / length,
                               point.z * Mathf.Lerp(to.rearHeight, to.frontHeight, t) / Mathf.Lerp(rearHeight, frontHeight, t));
        }
    }
}
