// Builds a control surface that fills a notch in the trailing edge of a wing: the same airfoil from the hinge back, a rounded nose, and a frame of its own
// whose x axis is the hinge. Plain mathematics, like WingBuilder.cs.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    public class ControlBody
    {
        // in the frame of the part: x along the hinge, y forward, z down (the wing's top is at -z), the middle of the hinge at the origin
        public MeshData skin = new MeshData(), ends = new MeshData();
        public List<MeshData> hulls = new List<MeshData>();
        public float skinArea, area, length;                    // m2, m2 behind the hinge, metres
        public Vector3 skinCentre, middle;                      // of the skin; of the area behind the hinge
        public Vector3 origin, x, y, z;                         // that frame, seen in the wing's

        public float Depth { get { return area / length; } }
    }

    public static class ControlBuilder
    {
        /// <summary>How strongly a surface can turn the craft: the torque about each axis with the stick all the way over, never negative, in the craft's own
        /// frame (x to the right, y forward). lever: from the centre of mass to where it lifts; up, down: the lift it gains when it turns either way; share:
        /// how much of its travel the full stick gives it, for pitch, roll and yaw.</summary>
        public static Vector3 Authority(Vector3 lever, Vector3 up, Vector3 down, Vector3 share)
        {
            Vector3 a = Vector3.Cross(lever, up), b = Vector3.Cross(lever, down);
            return new Vector3((Mathf.Abs(a.x) + Mathf.Abs(b.x)) / 2 * share.x, (Mathf.Abs(a.y) + Mathf.Abs(b.y)) / 2 * share.y, (Mathf.Abs(a.z) + Mathf.Abs(b.z)) / 2 * share.z);
        }

        public const float Gap = .006f;                         // metres between it and the wing
        const int Nose = 6;                                     // steps round the nose, an even number
        static readonly float[] Back = { 0, .1f, .25f, .45f, .65f, .84f, 1 };       // from the hinge to the tail

        /// <summary>wing: worked out (Ready). flip: for a wing that KSP turned inside out for the other side of the craft; then x runs from tip to root.</summary>
        public static ControlBody Build(WingShape wing, WingNotch notch, bool flip)
        {
            var body = new ControlBody();
            float side = Mathf.Min(Gap / wing.span, (notch.to - notch.from) / 10), from = notch.from + side, to = notch.to >= 1 ? 1 : notch.to - side;
            float ya, yb;                                       // the axis: straight from one end to the other
            Vector3 a = Axis(wing, notch, from, out ya), b = Axis(wing, notch, to, out yb);
            System.Func<float, float> axis = s => { WingStation rib = wing.Rib(s); return (rib.Front - (ya + (yb - ya) * (s - from) / (to - from))) / rib.chord; };

            var breaks = new List<float> { from };
            foreach (WingStation rib in wing.stations) if (rib.at > from + .003f && rib.at < to - .003f) breaks.Add(rib.at);
            breaks.Add(to);
            int parts = wing.smooth ? 5 : 2;
            for (int i = 0; i + 1 < breaks.Count; i++)
            {
                var some = new List<Vector3[]>();
                for (int k = 0; k <= parts; k++) { float s = k == parts ? breaks[i + 1] : breaks[i] + (breaks[i + 1] - breaks[i]) * k / parts; some.Add(Ring(wing, s, axis(s))); }
                Vector3[] before = null, after = null;
                if (wing.smooth && i > 0) before = Ring(wing, breaks[i] - .002f, axis(breaks[i] - .002f));
                if (wing.smooth && i + 2 < breaks.Count) after = Ring(wing, breaks[i + 1] + .002f, axis(breaks[i + 1] + .002f));
                WingShape.Skin(body.skin, some, before, after, j => false);
                WingShape.Tail(body.ends, some);
                if (i == 0) WingShape.Rib(body.ends, some[0], 0, some[0].Length / 2, -1);
                if (i + 2 == breaks.Count) WingShape.Rib(body.ends, some[parts], 0, some[parts].Length / 2, 1);
                body.hulls.Add(WingShape.Tube(new List<Vector3[]> { some[0], some[parts] }));
            }

            body.origin = (a + b) / 2; body.length = (b - a).magnitude; body.x = (b - a) / body.length;
            // KSP takes the lift from the part's own z. It has to be the wing's, not that of the line from hinge to tail: on a cambered
            // airfoil that line points down by some degrees, and the rudder of a cambered fin pushed the craft sideways without being turned
            body.z = Vector3.forward - body.x * body.x.z;
            body.z /= body.z.magnitude; body.y = Vector3.Cross(body.z, body.x);

            // measured where it sits, then moved to its own frame
            const int steps = 40;
            Vector3 centre = Vector3.zero;
            for (int k = 0; k < steps; k++)
            {
                float s = from + (to - from) * (k + .5f) / steps, x = axis(s), one = wing.Rib(s).chord * (1 - x) * (to - from) / steps * wing.span;
                body.area += one; centre += wing.Point(s, (1 + x) / 2, 0) * one;
            }
            System.Func<Vector3, Vector3> way = v => new Vector3(Vector3.Dot(v, body.x) * (flip ? -1 : 1), Vector3.Dot(v, body.y), Vector3.Dot(v, body.z));
            body.middle = way(centre / body.area - body.origin);
            foreach (MeshData mesh in new[] { body.skin, body.ends }) Move(mesh, way, body.origin, flip);
            foreach (MeshData mesh in body.hulls) Move(mesh, way, body.origin, flip);
            centre = Vector3.zero;
            for (int i = 0; i < body.skin.triangles.Count; i += 3)
            {
                Vector3 p = body.skin.vertices[body.skin.triangles[i]], q = body.skin.vertices[body.skin.triangles[i + 1]], r = body.skin.vertices[body.skin.triangles[i + 2]];
                float one = Vector3.Cross(q - p, r - p).magnitude / 2;
                body.skinArea += one; centre += (p + q + r) / 3 * one;
            }
            body.skinCentre = centre / body.skinArea;
            return body;
        }

        // the middle of the nose's round at one end: as far behind the hinge line as the round is high, and the gap. y: before the wing's twist
        static Vector3 Axis(WingShape wing, WingNotch notch, float s, out float y)
        {
            WingStation rib = wing.Rib(s);
            float hinge = wing.HingeAt(notch, s), x = hinge;
            for (int i = 0; i < 4; i++) x = Mathf.Min(hinge + Gap / rib.chord + Half(wing, s, x), hinge + (1 - hinge) * .6f);
            y = rib.Front - x * rib.chord;
            return wing.Point(s, x, (wing.Height(s, x, true) + wing.Height(s, x, false)) / 2);
        }

        static float Half(WingShape wing, float s, float x) { return Mathf.Max(0, wing.Height(s, x, true) - wing.Height(s, x, false)) / 2; }

        // from the tail along the top, round the nose and back along the bottom, as WingShape's rings
        static Vector3[] Ring(WingShape wing, float s, float axis)
        {
            int last = Back.Length - 1, nose = last + Nose / 2;
            var ring = new Vector3[2 * nose + 1];
            for (int j = 0; j <= last; j++)
            {
                float x = axis + (1 - axis) * Back[j];
                ring[last - j] = wing.Point(s, x, wing.Height(s, x, true));
                ring[2 * nose - last + j] = wing.Point(s, x, wing.Height(s, x, false));
            }
            float half = Half(wing, s, axis), middle = wing.Height(s, axis, false) + half;
            for (int k = 1; k < Nose; k++)
            {
                float turn = Mathf.PI * k / Nose;
                ring[last + k] = wing.Point(s, axis - half * Mathf.Sin(turn), middle + half * Mathf.Cos(turn));
            }
            return ring;
        }

        static void Move(MeshData mesh, System.Func<Vector3, Vector3> way, Vector3 origin, bool flip)
        {
            for (int i = 0; i < mesh.vertices.Count; i++) mesh.vertices[i] = way(mesh.vertices[i] - origin);
            for (int i = 0; i < mesh.normals.Count; i++)
            {
                mesh.normals[i] = way(mesh.normals[i]);
                Vector4 t = mesh.tangents[i];
                Vector3 along = way(new Vector3(t.x, t.y, t.z));
                mesh.tangents[i] = new Vector4(along.x, along.y, along.z, flip ? -t.w : t.w);
            }
            if (!flip) return;
            for (int i = 0; i < mesh.triangles.Count; i += 3) { int swap = mesh.triangles[i + 1]; mesh.triangles[i + 1] = mesh.triangles[i + 2]; mesh.triangles[i + 2] = swap; }
        }
    }
}
