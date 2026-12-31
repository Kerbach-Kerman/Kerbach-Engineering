// What carries on where the cowling ends: a nacelle with its long tail, and for a propeller in the middle the fuselage look, with a turning ring of skin panels between two fixed halves.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public partial class EngineBuilder
    {
        // ---- the nacelle: behind the joint, as on the finished engines (toolkit/r1830.py)

        public const float NacelleLong = 1.75f;
        bool Nacelle { get { return d.HasNacelle; } }
        float NacelleEnd { get { return joint + (Nacelle ? NacelleLong * d.naclong * k : 0); } }

        /// <summary>Radius of the nacelle at a place behind the joint, and how far its middle lies above the centre line.</summary>
        Vector2 NacelleAt(float x)
        {
            float t = Mathf.Clamp01(Mathf.InverseLerp(joint, NacelleEnd, x)), lift = d.nacelle == 2 ? .46f * end * d.naclift : 0;
            return new Vector2(end * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(t, d.nacround))) * (1 - .12f * t), jointUp + lift * Mathf.Pow(t, 1.6f));
        }

        static readonly float[] NacelleRows = { 0, .04f, .10f, .19f, .29f, .40f, .51f, .62f, .72f, .80f, .87f, .925f, .965f, .99f, 1 };

        void NacelleTail()
        {
            float to = NacelleEnd; var path = new List<float>(); foreach (float t in NacelleRows) { float x = Mathf.Lerp(joint, to, t); path.Add(x); path.Add(NacelleAt(x).x); }
            var tail = new MeshKit(); int cut = 2 * 9;
            tail.Lathe("paint", path.Take(cut).ToArray(), 56, null, 0, 1, .3f); tail.Lathe("paint", path.Skip(cut - 2).ToArray(), 56, null, .72f, .97f, .3f);
            tail.Change(p => { p.y += NacelleAt(-p.z).y; return p; }); extra.Add(tail);
        }

        // ---- the fuselage look

        bool Fuse { get { return d.HasFuselage; } }
        bool OnlyRing { get { return d.HasRing; } }
        float ringRadius;
        float RingRadius { get { if (ringRadius <= 0) ringRadius = OnlyRing ? Between() : Mathf.Max(RC * d.midring, .22f * hubSize); return ringRadius; } }

        // as wide as the parts on either side are on average, or as the engine without any; the blades must still reach out of it
        float Between()
        {
            float wide = fit == null && fitTail == null ? RC : fit == null ? Mean(fitTail) : fitTail == null ? Mean(fit) : (Mean(fit) + Mean(fitTail)) / 2;
            return Mathf.Clamp(wide * d.midring, .22f * hubSize, .42f * d.dia);
        }
        static float Mean(Radii r) { float sum = 0; for (int i = 0; i < 24; i++) sum += r.At(i * Mathf.PI / 12); return sum / 24; }
        float RingHalf { get { return (d.contra == 1 ? .145f : .16f) * hubSize; } }
        float FuseLip { get { return plane2 + RingHalf + .012f; } }

        /// <summary>The fixed piece behind the propeller, for every propeller in the middle: from where to where, width at the tail's joint.</summary>
        float TailFrom { get { return plane - (d.contra == 1 && !Fuse && !OnlyRing ? .15f * hubSize : RingHalf) - (Fuse || OnlyRing ? .012f : .015f); } }
        float TailEnd { get { return TailFrom - (Fuse || OnlyRing ? d.midlong : .42f + .1f * k); } }
        float TailWide { get { return OnlyRing ? RingRadius : Fuse ? RingRadius * d.midrear : Mathf.Max(.3125f, .55f * (d.cover < 2 ? Foot * 1.1f : end)); } }

        PartMesh Tail()
        {
            float x = TailFrom, tail = TailEnd, w = TailWide, r = .10f * hubSize; var t = new MeshKit(); t.Lathe("steel", new[] { x - .02f, r, plane2 + .2f * hubSize, r }, 20);
            if (!Fuse)
            {
                t.Lathe("paint", new[] { tail, w, Mathf.Lerp(tail, x, .25f), w * .985f, Mathf.Lerp(tail, x, .55f), Mathf.Lerp(w, .30f * hubSize, .35f), Mathf.Lerp(tail, x, .85f), Mathf.Lerp(w, .30f * hubSize, .85f), x, .29f * hubSize }, 48, null, .1f, .8f);
                t.Lathe("steel", new[] { x, .29f * hubSize, x + .001f, .05f }, 48);
            }
            else
            {
                float q = RingRadius; var path = new List<float>(); const int n = 10;
                for (int i = 0; i <= n; i++) { float f = (float)i / n; path.Add(Mathf.Lerp(tail, x, f)); path.Add(Mathf.Lerp(w, q, Mathf.Sin(Mathf.PI / 2 * f))); }
                t.Lathe("paint", path.ToArray(), 56, null, .02f, .98f, .3f);
                t.Lathe("dark", new[] { x, q, x + .001f, q - .02f, x - .03f, q - .024f, x - .031f, r }, 56);
            }
            t.Lathe("steel", new[] { tail, 0, tail - .001f, w }, 56); return t.Ready(joint, turned);
        }

        // ---- the ring between two parts of the aircraft: all that is built of an engine that sits inside one of them

        EngineModel MakeRing()
        {
            var m = new EngineModel(); foreach (string name in new[] { "Core", "Cylinders", "Bare", "Cowl" }) m.meshes[name] = new PartMesh();
            Propellers(m);
            float r = RingRadius, spindle = .10f * hubSize, front = plane2 + RingHalf + .012f, tail = TailEnd;
            var tube = new MeshKit(); tube.Lathe("steel", new[] { TailFrom - .02f, spindle, front + .02f, spindle }, 20); m.meshes["Core"] = tube.Ready(joint, turned);
            Sleeve(m, front, joint, fit); Sleeve(m, TailFrom, tail, fitTail);
            m.hasTop = m.hasBottom = true; m.top = Part(joint, 0, 0); m.bottom = Part(tail, 0, 0); m.topWide = 2 * (fit == null ? r : Mean(fit)); m.bottomWide = 2 * (fitTail == null ? r : Mean(fitTail));
            m.radius = r; m.length = joint - tail; m.mount = Part((front + joint) / 2, r, 90); m.exhaust = Part(tail, r, 270);
            // the weight lies where the engine is, inside the part next to the ring
            float engine = Mathf.Lerp(0, back, .30f) - plane2; m.middle = Part(d.inside == 1 ? plane2 + engine : plane - engine, 0, 0);
            return m;
        }

        // the fixed skin on one side: round at the ring, with the outline of the part next to it at the joint, and flat ends
        void Sleeve(EngineModel m, float ring, float end, Radii to)
        {
            float r = RingRadius, way = Mathf.Sign(end - ring), long_ = Mathf.Abs(end - ring); const int rows = 10; Func<int, float> at = i => Mathf.Lerp(ring, end, (float)i / rows);
            var skin = new List<float>(); for (int i = 0; i <= rows; i++) { int j = way > 0 ? i : rows - i; skin.Add(at(j)); skin.Add(r); }
            var kit = new MeshKit(); kit.Lathe("paint", skin.ToArray(), 64, null, .02f, .98f, .3f);
            if (way > 0) { kit.Lathe("steel", new[] { end, r, end + .001f, 0 }, 64); kit.Lathe("dark", new[] { ring + .031f, .10f * hubSize, ring + .03f, r - .024f, ring - .001f, r - .02f, ring, r }, 64); }
            else { kit.Lathe("steel", new[] { end - .001f, 0, end, r }, 64); kit.Lathe("dark", new[] { ring, r, ring + .001f, r - .02f, ring - .03f, r - .024f, ring - .031f, .10f * hubSize }, 64); }
            PartMesh mesh = kit.Ready(joint, turned), hull = Hull(way > 0 ? new[] { ring - RingHalf, r, Mathf.Lerp(ring, end, .5f), r, end, r } : new[] { end, r, Mathf.Lerp(ring, end, .5f), r, ring + RingHalf, r });
            if (to != null)
            {
                float y = Part(end, 0, 0).y; var bend = new EndBend { at = y, way = Mathf.Sign(Part(ring, 0, 0).y - y), reach = long_, target = to, own = (x, a) => r }; bend.Bend(mesh); bend.Bend(hull);
            }
            Add(m.meshes["Cowl"], mesh); m.hulls.Add(hull);
        }

        // skin panels that turn with the propeller; a round plate where each blade comes through
        void PanelRing(MeshKit h, float a0)
        {
            float r = RingRadius, w = RingHalf - .004f, s = hubSize; int panels = Mathf.Max(d.blades * 2, 8); string look = d.spin > 0 ? EngineDesign.Looks[d.spincolor] : "paint";
            h.Lathe("dark", new[] { -w + .004f, .10f * s, -w + .004f, r - .010f, w - .004f, r - .010f, w - .004f, .10f * s }, 56);
            float first = a0 * -1 + 180 - 180f / d.blades, each = 360f / panels, gap = .007f / r * Mathf.Rad2Deg;
            for (int i = 0; i < panels; i++)
            {
                float a = first + each * (i + (d.blades * 2 == panels ? .5f : 0));      // blades come through the middle of a panel
                float[] face = { -w, r - .009f, -w + .003f, r - .002f, -w + .008f, r, w - .008f, r, w - .003f, r - .002f, w, r - .009f }; h.Strip(look, face, a - each / 2 + gap, a + each / 2 - gap, Mathf.Max(3, 56 / panels), false, .60f, .92f);
                foreach (float x in new[] { -w + .022f, w - .022f }) for (int j = 0; j < 5; j++) h.Bar("iron", MeshKit.On(x, r + .0005f, a + each * (-.40f + .2f * j)).Standing(), .0055f * s, .004f, 6, .001f);
            }
            for (int i = 0; i < d.blades; i++)
            {
                float a = a0 * -1 + 180 - 360f / d.blades * i, plate = Mathf.Min(w * .86f, .13f * s);
                h.Bar("iron", MeshKit.On(0, r - .003f, a).Standing(), plate, .022f, 24, .004f); h.Bar("black", MeshKit.On(0, r + .002f, a).Standing(), plate * .84f, .020f, 24, .003f);
            }
        }

        IEnumerable<PartMesh> BodyHulls()
        {
            if (Nacelle)
                foreach (float[] part in new[] { new[] { 0, .3f, .55f }, new[] { .55f, .75f, .9f, 1 } })
                {
                    var kit = new MeshKit(); var path = new List<float>(); foreach (float t in part) { float x = Mathf.Lerp(joint, NacelleEnd, t); path.Add(x); path.Add(Mathf.Max(.02f, NacelleAt(x).x)); }
                    path.Insert(0, 0); path.Insert(0, path[1]); path.Add(path[path.Count - 2] + 1e-4f); path.Add(0); kit.Lathe("steel", path.ToArray(), 16); kit.Change(p => { p.y += NacelleAt(-p.z).y; return p; }); yield return kit.Ready(joint, turned, 1);
                }
        }
    }
}
