// Lets a designed engine run into the shape of the part it is attached to: the cowling's rear edge takes that part's outline, without a cowling the feet of the mount
// reach out to it, and an engine with its propeller in the middle does so at both ends. The outline (Radii, ../shapes/CowlFit.cs) is saved with the craft, not with the design.
using System;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>Bends whatever lies near one flat end. In the part's own axes: y along it; the end is at y = at and the engine lies on the side "way" (1 or -1).</summary>
    class EndBend
    {
        public float at, way, reach; public Radii target; public Func<float, float, float> own;      // own: distance from the end, angle in x and z -> the skin's radius as built

        public Vector3 Move(Vector3 p)
        {
            float d = (p.y - at) * way; if (d >= reach || d < -.05f) return p;
            d = Mathf.Max(0, d); float a = Mathf.Atan2(p.z, p.x), skin = own(d, a), k = (skin + (target.At(a) - own(0, a)) * Mathf.SmoothStep(0, 1, 1 - d / reach)) / skin;
            return new Vector3(p.x * k, p.y, p.z * k);
        }

        public void Bend(PartMesh mesh)
        {
            if (mesh.paint != null) Bend(mesh.paint);
            const float h = .003f;
            for (int i = 0; i < mesh.vertices.Count; i++)
            {
                Vector3 p = mesh.vertices[i]; float d = (p.y - at) * way; if (d >= reach || d < -.05f) continue;
                if (i < mesh.normals.Count)
                {
                    // as CowlFit.Turn; the end itself counts as a little further in
                    Vector3 q = p, n = mesh.normals[i]; if (d < 2 * h) q.y = at + way * 2 * h;
                    Vector3 a = Move(q + new Vector3(h, 0, 0)) - Move(q - new Vector3(h, 0, 0)), b = Move(q + new Vector3(0, h, 0)) - Move(q - new Vector3(0, h, 0)), c = Move(q + new Vector3(0, 0, h)) - Move(q - new Vector3(0, 0, h));
                    Vector3 now = n.x * Vector3.Cross(b, c) + n.y * Vector3.Cross(c, a) + n.z * Vector3.Cross(a, b); if (now.sqrMagnitude > 1e-20f && p.x * p.x + p.z * p.z > 1e-4f) mesh.normals[i] = now / now.magnitude;
                }
                mesh.vertices[i] = Move(p);
            }
        }
    }

    public partial class EngineBuilder
    {
        readonly Radii fit, fitTail;                                        // outlines of the parts at the main joint and at the tail of an engine with its propeller in the middle

        /// <summary>Whether the main joint has an end that can take another part's shape: a nacelle's tip can't.</summary>
        public static bool Fits(EngineDesign d) { return !d.HasNacelle; }

        // the angle in the part's x and z, as an angle of the drawing
        float Drawn(float a) { float x = Mathf.Cos(a), z = Mathf.Sin(a); return Mathf.Atan2(-z, turned ? x : -x) * Mathf.Rad2Deg; }
        float Aimed(float drawn) { Vector3 p = MeshKit.Way(MeshKit.At(0, 1, drawn), turned); return Mathf.Atan2(p.z, p.x); }

        /// <summary>Distance from the centre line of a foot of the mount: near the edge of the part behind it, if that is known.</summary>
        float FootAt(float drawn) { return fit == null || d.cover == 2 ? Foot : Mathf.Max(.10f, fit.At(Aimed(drawn)) - .075f * k - .01f); }

        void FitEnds(EngineModel m)
        {
            if (fit != null && d.cover == 2 && Fits(d))
            {
                // the change begins behind flaps and exhausts, unless that leaves too little room for it
                float room = joint - FlapStart, reach = Mathf.Max(Mathf.Min(room, .30f), room - (Gills ? .22f : .06f) * k);
                var bend = new EndBend { at = 0, way = turned ? -1 : 1, reach = reach, target = fit, own = (x, a) => SkinAt(joint - x, Drawn(a)) };
                foreach (string name in new[] { "Cowl", "Core", "Cylinders" }) bend.Bend(m.meshes[name]); foreach (PartMesh hull in m.hulls) bend.Bend(hull);
            }
        }

        // the fixed piece behind a propeller in the middle
        PartMesh FitTail(PartMesh tail)
        {
            if (fitTail == null) return tail;
            float from = TailEnd, length = TailFrom - from, wide = TailWide, ring = RingRadius; Func<float, float, float> own = (x, a) => Fuse ? Mathf.Lerp(wide, ring, Mathf.Sin(Mathf.PI / 2 * Mathf.Clamp01(x / length))) : wide;
            // its rear joint lies towards -y, so the engine is on the side of +y
            new EndBend { at = Part(from, 0, 0).y, way = 1, reach = length * (Fuse ? .92f : .25f), target = fitTail, own = own }.Bend(tail); return tail;
        }
    }
}
