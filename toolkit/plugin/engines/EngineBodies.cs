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
        bool InRing { get { return Fuse && d.at == "mid"; } }
        bool InNose { get { return Fuse && d.at == "front"; } }              // the propeller is in the aircraft's nose, the cockpit between it and the engine
        float RingRadius { get { if (ringRadius <= 0) ringRadius = FollowedRing(); return ringRadius; } }
        float ringRadius;
        // a propeller round the fuselage that follows its neighbours is as wide as the line between them, so the fuselage has no waist there
        float FollowedRing()
        {
            float own = Mathf.Max(RC * d.midring, .22f * hubSize); if (!InRing || d.follow == 0 || fit == null && fitTail == null) return own;
            float front = fit == null ? own : Mean(fit), rear = fitTail == null ? own : Mean(fitTail), t = (joint - plane) / Mathf.Max(.1f, joint - TailEnd);
            return Mathf.Clamp(Mathf.Lerp(front, rear, t), .22f * hubSize, Mathf.Max(own, .30f * d.dia));      // the blades must still be long enough outside
        }
        static float Mean(Radii r) { float sum = 0; for (int i = 0; i < 24; i++) sum += r.At(i * Mathf.PI / 12); return sum / 24; }
        float RingHalf { get { return (d.contra == 1 ? .145f : .16f) * hubSize; } }
        float FuseLip { get { return InNose ? FrontJoint : InRing ? plane2 + RingHalf + .012f : plane2 + .15f * hubSize + .012f; } }
        /// <summary>Where the part in front is bolted on, if the propeller is ahead of it.</summary>
        float FrontJoint { get { return gear - .03f; } }

        /// <summary>The fixed piece behind the propeller, for every propeller in the middle: from where to where, width at the tail's joint.</summary>
        float TailFrom { get { return plane - (d.contra == 1 && !Fuse ? .15f * hubSize : RingHalf) - (Fuse ? .012f : .015f); } }
        float TailEnd { get { return TailFrom - (Fuse ? d.midlong : .42f + .1f * k); } }
        float TailWide { get { return Fuse ? RingRadius * d.midrear : Mathf.Max(.3125f, .55f * (d.cover < 2 ? Foot * 1.1f : end)); } }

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
