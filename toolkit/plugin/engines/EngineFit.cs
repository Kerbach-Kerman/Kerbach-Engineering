// Lets a designed engine run into the shape of the part it is attached to: the cowling's rear edge takes that part's outline, without a cowling the feet of the mount
// reach out to it, and an engine with its propeller in the middle does so at both ends. The outline (Radii, ../shapes/CowlFit.cs) is saved with the craft, not with the design.
using System;
using System.Collections.Generic;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>Moves points of a mesh from or to the axis, and turns the normals with them.</summary>
    abstract class SkinBend
    {
        public abstract Vector3 Move(Vector3 p);
        protected abstract bool Touches(Vector3 p);
        protected virtual Vector3 Probe(Vector3 p, float h) { return p; }        // where to measure the slope: not beyond an end

        public void Bend(PartMesh mesh)
        {
            const float h = .003f;
            for (int i = 0; i < mesh.vertices.Count; i++)
            {
                Vector3 p = mesh.vertices[i]; if (!Touches(p)) continue;
                if (i < mesh.normals.Count)
                {
                    // as CowlFit.Turn; the end itself counts as a little further in
                    Vector3 q = Probe(p, h), n = mesh.normals[i];
                    Vector3 a = Move(q + new Vector3(h, 0, 0)) - Move(q - new Vector3(h, 0, 0)), b = Move(q + new Vector3(0, h, 0)) - Move(q - new Vector3(0, h, 0)), c = Move(q + new Vector3(0, 0, h)) - Move(q - new Vector3(0, 0, h));
                    Vector3 now = n.x * Vector3.Cross(b, c) + n.y * Vector3.Cross(c, a) + n.z * Vector3.Cross(a, b); if (now.sqrMagnitude > 1e-20f && p.x * p.x + p.z * p.z > 1e-4f) mesh.normals[i] = now / now.magnitude;
                }
                mesh.vertices[i] = Move(p);
            }
        }
    }

    /// <summary>The skin of an engine inside the fuselage: runs from the outline at one end to that at the other, and stands out only where the engine needs the room.
    /// y0, y1: the ends, y0 at the propeller's side. built: place along the part (0 at y0, 1 at y1) and angle in x and z -> the skin's radius as built.</summary>
    class Fairing : SkinBend
    {
        public float y0, y1, free0, free1; public Func<float, float> from, to; public Func<float, float, float> built; public bool round;      // free: shares of the length at either end that may be narrower than the engine's own skin; round: full soon, as a tail cone

        protected override bool Touches(Vector3 p) { float t = (p.y - y0) / (y1 - y0), r2 = p.x * p.x + p.z * p.z; if (t < -.002f || t > 1.002f || r2 < 1e-6f) return false; return Mathf.Sqrt(r2) > .80f * built(Mathf.Clamp01(t), Mathf.Atan2(p.z, p.x)); }
        protected override Vector3 Probe(Vector3 p, float h) { p.y = Mathf.Clamp(p.y, Mathf.Min(y0, y1) + 2 * h, Mathf.Max(y0, y1) - 2 * h); return p; }
        public override Vector3 Move(Vector3 p)
        {
            float t = Mathf.Clamp01((p.y - y0) / (y1 - y0)), a = Mathf.Atan2(p.z, p.x), r = Mathf.Sqrt(p.x * p.x + p.z * p.z); if (r < 1e-3f) return p;
            float was = built(t, a), line = Mathf.Lerp(from(a), to(a), round ? Mathf.Sin(Mathf.PI / 2 * t) : t), needs = Mathf.SmoothStep(0, 1, t / free0) * Mathf.SmoothStep(0, 1, (1 - t) / free1);
            // what lies on the skin moves with it, what is deep inside stays
            float now = r + (line + Mathf.Max(0, was - line) * needs - was) * Mathf.SmoothStep(0, 1, (r / was - .80f) / .15f), k = Mathf.Max(.002f, now) / r;
            return new Vector3(p.x * k, p.y, p.z * k);
        }
    }

    /// <summary>Bends whatever lies near one flat end. In the part's own axes: y along it; the end is at y = at and the engine lies on the side "way" (1 or -1).</summary>
    class EndBend : SkinBend
    {
        public float at, way, reach; public Radii target; public Func<float, float, float> own;      // own: distance from the end, angle in x and z -> the skin's radius as built

        public override Vector3 Move(Vector3 p)
        {
            float d = (p.y - at) * way; if (d >= reach || d < -.05f) return p;
            d = Mathf.Max(0, d); float a = Mathf.Atan2(p.z, p.x), skin = own(d, a), k = (skin + (target.At(a) - own(0, a)) * Mathf.SmoothStep(0, 1, 1 - d / reach)) / skin;
            return new Vector3(p.x * k, p.y, p.z * k);
        }

        protected override bool Touches(Vector3 p) { float d = (p.y - at) * way; return d < reach && d >= -.05f; }
        protected override Vector3 Probe(Vector3 p, float h) { if ((p.y - at) * way < 2 * h) p.y = at + way * 2 * h; return p; }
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
            if (Fuse)
            {
                if (fit == null && (fitTail == null || !InNose)) return;
                float x0 = Lip, long_ = joint - x0, ring = RingRadius; Radii front = InNose ? fitTail : null;
                var skin = new Fairing { y0 = Part(x0, 0, 0).y, y1 = 0, round = !InNose, free0 = Mathf.Clamp((-.20f * k - x0) / long_, .05f, .6f), free1 = Mathf.Clamp((joint - FlapStart) / long_, .05f, .6f),
                    from = a => front == null ? ring : front.At(a), to = a => fit == null ? SkinAt(joint, Drawn(a)) : fit.At(a), built = (t, a) => SkinAt(x0 + t * long_, Drawn(a)) };
                foreach (string name in new[] { "Cowl", "Core", "Cylinders" }) skin.Bend(m.meshes[name]); foreach (PartMesh hull in m.hulls) if (hull != tailHull) skin.Bend(hull);
                return;
            }
            if (fit != null && d.cover == 2 && Fits(d))
            {
                // the change begins behind flaps and exhausts, unless that leaves too little room for it
                float room = joint - FlapStart, reach = Mathf.Max(Mathf.Min(room, .30f), room - (Gills ? .22f : .06f) * k);
                var bend = new EndBend { at = 0, way = turned ? -1 : 1, reach = reach, target = fit, own = (x, a) => SkinAt(joint - x, Drawn(a)) };
                foreach (string name in new[] { "Cowl", "Core", "Cylinders" }) bend.Bend(m.meshes[name]); foreach (PartMesh hull in m.hulls) bend.Bend(hull);
            }
        }

        PartMesh tailHull;

        /// <summary>How far ahead of the front joint a propeller in the nose must stand, and how high, so that the back of its spinner closes the nose. points: triangles of
        /// the parts in front, in the engine's axes. Follows the nose from its tip back to where it is as wide as the spinner. False if nothing is there.</summary>
        public static bool Reach(EngineDesign d, List<Vector3> triangles, out float shaft, out float up)
        {
            var b = new EngineBuilder(d); float joint = b.Part(b.FrontJoint, 0, 0).y, wide = d.spin > 0 ? b.spinRadius : .15f * b.hubSize, tip = -1e9f, low = 1e9f, high = -1e9f; const float step = .01f; shaft = d.shaft; up = d.propup;
            foreach (Vector3 p in triangles) if (Mathf.Abs(p.x) < .5f) tip = Mathf.Max(tip, p.y); if (tip < joint + .1f) return false;
            var most = new float[Mathf.Min(300, Mathf.CeilToInt((tip - joint) / step) + 1)]; Action<Action<Vector3>> all = see => {
                for (int i = 0; i < triangles.Count; i++)
                {
                    Vector3 p = triangles[i], q = triangles[i % 3 == 2 ? i - 2 : i + 1]; if (Mathf.Max(p.y, q.y) < tip - most.Length * step) continue;
                    int n = Mathf.Clamp(Mathf.CeilToInt((q - p).magnitude / step), 1, 200); for (int j = 0; j < n; j++) see(Vector3.Lerp(p, q, (float)j / n));
                } };
            all(p => { if (p.y > tip - .02f) { low = Mathf.Min(low, p.z); high = Mathf.Max(high, p.z); } }); float mid = (low + high) / 2;      // z towards the belly
            all(p => { int at = (int)((tip - p.y) / step); if (at >= 0 && at < most.Length) most[at] = Mathf.Max(most[at], new Vector2(p.x, p.z - mid).magnitude); });
            float back = tip, seen = 0; for (int i = 0; i < most.Length; i++) { seen = Mathf.Max(seen, most[i]); if (seen >= wide * .98f) { back = tip - i * step; break; } }
            shaft = back - joint + .15f * b.hubSize; up = -mid; return true;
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
