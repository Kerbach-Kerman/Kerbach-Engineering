// The 3D model of a designed engine, from its choices (EngineDesign.cs) with the tools of ../designer/MeshKit.cs. The yardstick is toolkit/r2800.py: an
// 18-cylinder two-bank design of 2.55 litres a cylinder has that model's measures, and r() and the scale k turn them into those of any other engine.
// x = 0 is the middle of the front bank, x runs backwards; the engine's end that bolts to the aircraft is at x = joint.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Shapes;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>What the part needs to show and to fit an engine; everything in the part's own axes (y forward, z towards the belly).</summary>
    public class EngineModel
    {
        /// <summary>By object: Core, Bare, Cowl, Cylinders, Hub, Blades, Blur, Hub2, Blades2, Blur2. Those of the propeller are measured from their own hub.</summary>
        public Dictionary<string, PartMesh> meshes = new Dictionary<string, PartMesh>();
        public Vector3 hub, hub2, top, bottom, mount, middle, exhaust;      // propellers; joints in front and behind; where it hangs on a wing; where it balances
        public bool hasTop, hasBottom;
        public float length, radius, topWide, bottomWide;
        public List<PartMesh> hulls = new List<PartMesh>();                 // collision shapes, each without hollows
    }

    /// <summary>In metres along the engine from the middle of the front bank, backwards: last bank, joint, nose of the crankcase, propellers, front (tip of the hub),
    /// tail (the second joint of a propeller in the middle). The others are radii; size is that of a cylinder against the R-2800's.</summary>
    public struct EngineMeasures { public float size, crankcase, head, pitch, last, joint, cowl, end, nose, seam, hub, hub2, hubSize, front, tail, mouth, turbo, turboSize; public List<float> skin, spinner; public List<Duct> ducts; public float flat, ringInner; public Vector2 flatHalf; public List<Vector3> nacelle; /* a V engine: crankshaft, middle of the joint, its cross-section (distance for each angle), points of the left bank: foot, head, top, exhaust */ public float crank, jointUp, round, flatUp; public float[] section; public Vector2[] port; public float ring, ringHalf, tailWide, tailFrom; public Func<float, float> deeper; }

    public partial class EngineBuilder
    {
        readonly EngineDesign d;
        readonly float back, k, r0, head, gap, last, joint, RC, end, gear, hubSize, plane, plane2, turbo, turboSize, spinRadius, spinTip;
        readonly bool turned, bare;
        readonly List<float> skin;                                          // the cowling's outside, see Skin()
        readonly MeshKit core = new MeshKit(), cylinders = new MeshKit(), mount = new MeshKit(), cowl = new MeshKit();
        readonly List<MeshKit> extra = new List<MeshKit>();
        readonly List<float[]> places = new List<float[]>();                // x, angle, bank of every cylinder

        const float Pitch = .24f;                                           // from bank to bank, for k = 1

        EngineBuilder(EngineDesign design, Radii fit = null, Radii fitTail = null)
        {
            this.fit = fit; this.fitTail = fitTail; d = design; bare = d.cover == 0 || d.HasRing; turned = d.at != "front";
            k = d.Size;
            // the crankcase: as on the R-2800 for nine to a bank, slimmer for fewer, but the cylinders' feet must have room side by side
            r0 = Mathf.Max(.30f * k * (.5f + .5f * d.per / 9), d.per > 2 ? .088f * k / Mathf.Sin(Mathf.PI / d.per) : 0);
            if (Vee)
            {
                r0 = .20f * k; gap = VPitch * k; last = (d.per - 1) * gap; Section();
                float top = Body(90), low = Body(270), side = Mathf.Max(Body(0), Body(20)); RC = (side + (top + low) / 2) / 2; head = d.cool == "sides" ? Body(SideAngle) : low; end = RC * d.rear; jointUp = Mathf.Clamp((top - low) * .42f, -.6f * end, .6f * end);
                joint = last + new[] { .52f, .74f, .92f }[d.sup] * k;
            }
            else
            {
                head = R(.645f); gap = Pitch * k; last = (d.banks - 1) * gap;
                RC = (head + (d.bumps == 1 ? .035f : .072f) * k) * d.wide; end = RC * d.rear;
                joint = last + new[] { .62f, .80f, 1.04f }[d.sup] * k;
            }
            if (d.turbo > 0) { turboSize = TurboSize; turbo = B(1.68f) + turboSize + .02f; joint = Mathf.Max(joint, turbo + turboSize + .05f); }      // beside the superchargers, close behind the cylinders
            if (d.cover == 2 && !d.HasRing) joint += d.tail;
            gear = bare || d.HasFuselage ? -.49f * k : Snug ? Lip - .02f * k : Mathf.Min(-.49f * k, Lip - FlatNose - .02f * k); // front of the nose case; a long cowling needs a longer one, or the propeller would cut into it
            hubSize = Mathf.Clamp(.45f * k + .55f * d.dia / 4.06f, .4f, 1.35f);
            float apart = .30f * hubSize;                                   // between two propellers
            float reach = d.HasRing ? RingHalf + d.midlong + .06f : d.at == "mid" ? .20f * hubSize + .06f : .15f * hubSize;
            plane2 = gear - d.shaft - reach; plane = d.contra == 1 ? plane2 - apart : plane2;
            skin = Skin(); spinRadius = .27f * hubSize * d.spinwide; if (Snug && !Fuse) spinRadius = (Mouth - .004f) * Mathf.Clamp(d.spinwide, .8f, 1); else if (!bare) spinRadius = Mathf.Min(spinRadius, Mathf.Max(.27f * hubSize, Mouth - .035f * k));
            spinTip = d.spin == 0 ? .44f * hubSize : Mathf.Max(.12f * hubSize, d.spinlong * hubSize * Mathf.Sqrt(d.spinwide));
            back = joint; if (d.HasRing) joint = plane2 + RingHalf + .012f + d.midlong;      // the ring is all there is to see; the engine is somewhere in the parts beside it
        }

        /// <summary>fit, fitTail: outlines of the parts at the joints, or null; see EngineFit.cs.</summary>
        public static EngineModel Build(EngineDesign design, Radii fit = null, Radii fitTail = null) { return new EngineBuilder(design, fit, fitTail).Make(); }

        /// <summary>The main measures without the model, for the drawing in the window.</summary>
        public static EngineMeasures Measure(EngineDesign design)
        {
            var b = new EngineBuilder(design);
            var m = new EngineMeasures { size = b.k, crankcase = b.r0, head = b.head, pitch = b.gap, last = b.last, joint = b.back, seam = b.joint, cowl = b.RC, end = b.end, nose = b.gear, hub = b.plane, hub2 = b.plane2, hubSize = b.hubSize, tail = b.joint,
                skin = b.skin, mouth = b.bare ? 0 : b.Mouth, turbo = b.turbo, turboSize = b.turboSize, spinner = b.Spinner(), deeper = b.Deeper, ducts = b.Ducts(), flat = b.FlatNose, ringInner = b.RingInner, flatHalf = b.bare || design.cool == "flat" ? b.FlatHalf : Vector2.zero };
            m.front = b.plane - (design.at == "mid" ? .16f * b.hubSize : b.spinTip);
            if (design.at == "mid") m.tail = b.TailEnd;
            if (b.Vee && !b.bare) { m.skin = new List<float>(); for (int i = 0; i < b.skin.Count; i += 2) { m.skin.Add(b.skin[i]); m.skin.Add(b.VSkin(b.skin[i], 90)); } m.cowl = b.Body(90); }
            if (b.Vee) { m.deeper = x => b.VSkin(x, 270) / b.VSkin(x, 90); m.crank = b.crank; m.jointUp = b.jointUp; m.flatUp = b.FlatUp; m.round = b.bare ? b.head : b.RC; m.section = b.body; m.port = new[] { b.Bank(1, 0, Deck), b.Bank(1, 0, HeadLow), b.Bank(1, 0, CoverTop), b.Bank(1, HeadWide, Port) }; }
            m.nacelle = new List<Vector3>(); if (b.Nacelle) foreach (float t in NacelleRows) { float x = Mathf.Lerp(b.joint, b.NacelleEnd, t); Vector2 q = b.NacelleAt(x); m.nacelle.Add(new Vector3(x, q.x, q.y)); }
            if (b.Fuse || b.OnlyRing) { m.ring = b.RingRadius; m.ringHalf = b.RingHalf; } m.tailWide = b.TailWide; m.tailFrom = b.TailFrom;
            return m;
        }

        // a radius of the R-2800 on this engine; past .45 its heads are drawn in, so that the real cowl covers them
        float R(float r) { if (r > .45f) r = .45f + (r - .45f) * .8f; return r <= .30f ? r / .30f * r0 : r0 + (r - .30f) * k; }
        float F(float x) { return (x - 1.17f) * k; }                        // a place in front of the first bank's middle
        float B(float x) { return last + (x - 1.41f) * k; }                 // and one behind the last bank's

        float Q(float r) { return r / .30f * r0; }                          // a radius of the housings behind the engine: slim ones for few cylinders

        static Spot S(float x, float r, float a) { return new Spot(x, r, a); }

        // pairs of x and r of the R-2800, in front or behind (housings)
        float[] Front(params float[] p) { var q = new float[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = F(p[i]); q[i + 1] = R(p[i + 1]); } return q; }
        float[] Rear(params float[] p) { var q = new float[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = B(p[i]); q[i + 1] = Q(p[i + 1]); } return q; }

        EngineModel Make()
        {
            if (OnlyRing) return MakeRing();
            if (!Vee) for (int b = 0; b < d.banks; b++) for (int i = 0; i < d.per; i++) places.Add(new[] { b * gap, 90 + 360f / d.per * (i + (float)(d.banks - 1 - b) / d.banks), b });
            if (Vee) { if (!Snug || d.cover < 2) VEngine(); else VNose(Case); for (int i = 0; i < d.turbo; i++) TurboAt(VTurbo(i)); if (d.cover < 2) VMount(); }      // nobody sees into a snug cowling
            else { Cylinders(); Crankcase(); Back(); if (d.cover < 2) Mount(); }              // a closed cowling hides the frame
            if (d.liquid == 1) Radiator();
            if (d.shaft > 0) Shaft();
            if (!Vee && gear < -.50f * k) core.Lathe(Case, new[] { gear, .058f * k, gear, .115f * k, gear + .03f * k, .125f * k, F(.68f) + .05f * k, .135f * k }, 28);      // the nose case drawn out
            if (d.cool == "fan" && !(d.shaft == 0 && d.contra == 0 && d.at != "mid")) Fan(core, 0);
            if (!bare) { if (Vee) VCowling(); else Cowling(); }
            if ((Vee || d.deep > 0) && !bare) { cowl.Change(Deep); inside.Change(Deep); comb.Change(Deep); }
            var m = new EngineModel();
            m.meshes["Core"] = core.Ready(joint, turned); m.meshes["Cylinders"] = cylinders.Ready(joint, turned); m.meshes["Bare"] = mount.Ready(joint, turned); m.meshes["Cowl"] = cowl.Ready(joint, turned);
            foreach (MeshKit more in extra) Add(m.meshes["Cowl"], more.Ready(joint, turned));
            if (d.liquid == 1) { Add(m.meshes["Core"], inside.Ready(joint, turned)); Add(m.meshes["Cylinders"], comb.Ready(joint, turned)); }
            Propellers(m);
            Places(m); FitEnds(m); Painted(m);
            return m;
        }

        /// <summary>Everything painted moves into objects of its own, which wear the skins of the procedural parts at their real size (see MeshKit.Paint).</summary>
        static void Painted(EngineModel m)
        {
            foreach (string[] to in new[] { new[] { "Skin", "Core", "Cylinders", "Bare", "Cowl" }, new[] { "SpinSkin", "Hub" }, new[] { "SpinSkin2", "Hub2" } })
            {
                var skin = new PartMesh(); foreach (string name in to.Skip(1)) { PartMesh from; if (m.meshes.TryGetValue(name, out from) && from.paint != null) { skin.Add(from.paint); from.paint = null; } }
                m.meshes[to[0]] = skin;
            }
        }

        Vector3 Part(float x, float r, float a) { Vector3 p = MeshKit.At(x, r, a); p.z += joint; return MeshKit.Way(p, turned); }

        // ---- the engine

        void Cylinders()
        {
            foreach (float[] c in places)
            {
                Frame f = MeshKit.On(c[0], 0, c[1]);
                if (d.liquid == 1)
                {
                    // smooth water jackets with a flat head
                    float w = .088f * k;
                    cylinders.Ribbed(f, new[] { r0 - .01f, .070f * k, R(.36f), .070f * k, R(.375f), w, R(.60f), w, R(.62f), w * .93f, R(.622f), 0 }, 392, 500, 14, 1, 2);
                    foreach (int o in new[] { -1, 1 }) cylinders.Rocker(MeshKit.On(c[0], R(.632f), c[1]), o * .048f * k, .070f * k, .050f * k, .15f * k);
                    continue;
                }
                cylinders.Ribbed(f, new[] { r0 - .01f, .080f * k, R(.475f), .080f * k }, 0, 128, 12);
                cylinders.Ribbed(f, new[] { R(.475f), .080f * k, R(.48f), .106f * k, R(.605f), .106f * k, R(.640f), .076f * k, R(.645f), 0 }, 128, 256, 12, 1.05f);
                foreach (int o in new[] { -1, 1 }) cylinders.Rocker(MeshKit.On(c[0], R(.628f), c[1]), o * .066f * k, .062f * k, .080f * k, .135f * k);
            }
        }

        string Case { get { return new[] { "alu", "cast", "iron", "blue", "iron" }[d.era]; } }

        void Crankcase()
        {
            string nose = Case; float s = Mathf.Min(1, r0 / .30f);
            core.Lathe("steel", new[] { gear - .14f * hubSize, 0, gear - .14f * hubSize, .060f * hubSize, gear + .05f * k, .060f * hubSize }, 16);
            if (d.era == 0)                                     // a short flat cover with the cam's housing
            {
                core.Lathe(nose, Front(.68f, .05f, .68f, .10f, .74f, .115f, .86f, .125f, .90f, .20f, .925f, .270f, .955f, .285f), 32);
                core.Bolts("brass", F(.918f), R(.255f), 16, .010f * k);
            }
            else core.Lathe(nose, Front(.68f, .058f, .68f, .118f, .70f, .130f, .725f, .134f, .74f, .185f, .785f, .232f, .85f, .264f, .93f, .282f, .955f, .285f), 32);
            core.Lathe("black", Front(.955f, .285f, .955f, .318f, .985f, .318f, .99f, .30f), 32);
            core.Lathe("steel", new[] { F(.99f), R(.30f), F(1.08f), R(.305f), last * .5f, R(.312f), B(1.52f), R(.305f) }, 32);
            core.Bolts("brass", F(.953f), R(.302f), 3 * d.per, .011f * k); if (d.era > 0) core.Bolts("brass", F(.678f), R(.108f), 10, .009f * k);
            if (d.era > 0 && !Liquid("ring") && !Liquid("flat"))      // a radiator in front has no room for them
            {
                foreach (int a in new[] { 52, 128 })            // domed magnetos on the nose
                {
                    Frame f = MeshKit.On(F(.86f), R(.30f) + .035f * k, a).Tilt(-14);
                    core.Lathe("black", Scaled(k * Mathf.Lerp(.75f, 1, s), -.10f, 0, -.095f, .045f, -.07f, .078f, -.03f, .094f, .05f, .094f, .09f, .08f), 14, f);
                    core.Bar("black", MeshKit.On(F(.92f), R(.29f), a).Standing(), .07f * k * s, .10f * k, 12);
                }
                core.Box("black", MeshKit.On(F(.80f), R(.29f), 90), .10f * k, .15f * k, .12f * k, .016f); core.Bar("black", MeshKit.On(F(.80f), R(.29f) + .095f * k, 90).Standing(), .034f * k, .06f * k, 10);       // propeller governor
                core.Box(nose == "alu" ? "steel" : nose, MeshKit.On(F(.87f), R(.30f), 270), .17f * k * s, .13f * k, .20f * k, .024f); core.Bar("brass", MeshKit.On(F(.87f), R(.30f) + .07f * k, 270).Standing(), .024f * k, .02f * k, 8);   // oil sump
            }
            // the ring that holds the plug leads
            var ring = new List<Vector3>(); for (int a = 0; a <= 360; a += 15) ring.Add(MeshKit.At(F(1.005f), R(.30f) + .04f * k, a));
            core.Pipe("black", .016f * k, 6, 1, ring);
            float wide = 9f / d.per, spread = Mathf.Min(1.6f, wide);     // fewer cylinders stand further apart, but their pipes stay beside them
            foreach (float[] c in places)
            {
                float x = c[0], a = c[1]; bool front = c[2] == 0; float top = x - (front ? .112f : .10f) * k, side = spread * (d.banks > 2 && !front ? .7f : 1);
                foreach (int o in new[] { -1, 1 })
                {
                    core.Pipe("copper", .0075f * k, 4, 1, S(F(1.005f), R(.34f), a + o * 2.2f), S(F(1.02f), R(.42f), a + o * 2.6f), S(front ? top : x - .18f * k, R(.545f), a + o * (front ? 4.5f : 1.2f) * side), S(x - .06f * k, R(.59f), a + o * (front ? 4.5f : 2) * side));
                    if (d.liquid == 0) core.Pipe("black", .014f * k, 6, 1, S(front ? F(1.015f) : x - .13f * k, R(.30f), a + o * (front ? 3.6f : 4.6f) * side), S(front ? top + .03f * k : x - .11f * k, R(.605f), a + o * 6 * side));
                }
                // intake pipes from the drum behind the last bank; they run between the cylinders
                float beside = 360f / d.per * (d.banks > 1 ? .5f / d.banks : .16f);
                core.Pipe("black", .031f * k, 6, 1, S(B(1.59f), Q(.41f), a + beside * .7f), S(B(1.60f), Q(.41f) + .08f * k, a + beside * .7f), S(x + .14f * k, R(.575f), a + 6 * side), S(x + .065f * k, R(.555f), a + 5 * side));
            }
            if (d.liquid == 1)                                   // coolant pipes from head to head
                for (int b = 0; b < d.banks; b++)
                {
                    var loop = new List<Vector3>(); for (int a = 0; a <= 360; a += 15) loop.Add(MeshKit.At(b * gap - .115f * k, R(.56f), a));
                    core.Pipe("iron", .024f * k, 7, 1, loop);
                    for (int i = 0; i < d.per; i++) core.Pipe("iron", .018f * k, 6, 1, S(b * gap - .115f * k, R(.56f), places[b * d.per + i][1]), S(b * gap - .04f * k, R(.56f), places[b * d.per + i][1]));
                }
        }

        static float[] Scaled(float by, params float[] p) { var q = new float[p.Length]; for (int i = 0; i < p.Length; i++) q[i] = p[i] * by; return q; }

        // the drum that feeds the cylinders, one housing for each supercharger stage, turbos, accessories
        void Back()
        {
            core.Lathe("alu", Rear(1.52f, .305f, 1.53f, .42f, 1.58f, .440f, 1.66f, .425f, 1.70f, .36f), 32);
            core.Lathe("cast", Rear(1.70f, .36f, 1.74f, .33f, 1.78f, .27f, 1.80f, .20f, 1.801f, 0), 32);
            float x = B(1.72f);
            for (int i = 0; i < d.sup; i++)
            {
                float r = Q(i == 0 ? .395f : .36f), w = .20f * k;
                core.Lathe("cast", new[] { x, r * .82f, x + .04f * k, r * .97f, x + .07f * k, r, x + w - .03f * k, r, x + w, r * .9f, x + w + .03f * k, r * .70f }, 32);
                core.Lathe("cast", new[] { x + w + .03f * k, r * .70f, x + w + .031f * k, 0 }, 32); core.Bolts("iron", x + .055f * k, r * .955f, 18, .010f * k);
                if (i == 1)                                      // ducts and coolers between the stages
                    foreach (int s in new[] { 0, 180 })
                    {
                        int o = s == 0 ? 1 : -1;
                        core.Box("cast", MeshKit.On(x + .06f * k, r + .02f * k, s), .24f * k, .16f * k, .17f * k, .024f);
                        core.Pipe("iron", .055f * k, 8, 2, S(x + .06f * k, Q(.45f), s), S(x + .06f * k, Q(.50f), s + 12 * o), S(x - .10f * k, Q(.46f), s + 22 * o), S(x - .19f * k, Q(.41f), s + 24 * o));
                    }
                x += w + .035f * k;
            }
            // carburettor on top, accessories at the back
            float cx = B(1.72f) + .11f * k;
            core.Box("cast", MeshKit.On(cx, Q(d.sup > 0 ? .43f : .33f), 90), .26f * k, .16f * k, .18f * k, .02f); core.Box("dark", MeshKit.On(cx, Q(d.sup > 0 ? .43f : .33f) + .082f * k, 90), .21f * k, .012f * k, .13f * k, .003f);
            float e = x + (d.sup == 0 ? .08f * k : 0);
            core.Lathe("cast", new[] { e - .06f * k, .27f * k, e + .06f * k, .25f * k, e + .08f * k, .18f * k, e + .14f * k, .16f * k, e + .141f * k, 0 }, 24);
            core.Bar("steel", MeshKit.On(e + .18f * k, .10f * k, 90), .070f * k, .17f * k, 12); core.Bar("black", MeshKit.On(e + .16f * k, .12f * k, 200), .055f * k, .15f * k, 12);
            core.Bar("red", MeshKit.On(e + .15f * k, .12f * k, 340), .045f * k, .12f * k, 10); core.Bar("brass", MeshKit.On(e + .15f * k, .13f * k, 270), .036f * k, .12f * k, 10);
            core.Pipe("copper", .014f * k, 5, 2, S(B(1.80f), Q(.39f), 245), S(B(1.92f), Q(.42f), 235), S(e, .30f * k, 222), S(e + .12f * k, .15f * k, 212));
            for (int i = 0; i < d.turbo; i++) TurboAt(d.turbo == 1 ? Liquid("chin") || Liquid("pod") ? 215 : 270 : i == 0 ? 215 : 325);
        }

        // on top if a radiator hangs below
        float VTurbo(int i) { bool below = Liquid("chin") || Liquid("pod"); return d.turbo == 1 ? below ? 90 : 270 : below ? i == 0 ? 125 : 55 : i == 0 ? 220 : 320; }

        float TurboSize { get { return Mathf.Clamp(.18f * Mathf.Sqrt(d.Figures().horsepower / d.turbo / 1000), .07f, .22f); } }

        // as under the B-17's R-1820: the turbine's open face looks out of the skin, the compressor sits above it
        void TurboAt(float a)
        {
            float t = turboSize, x = turbo, r = SkinAt(x, a) - (d.cover == 1 ? .06f : .02f);
            core.Bar("iron", MeshKit.On(x, r - .055f, a).Standing(), t, .10f, 24, .022f); core.Bar("steel", MeshKit.On(x, r - .002f, a).Standing(), t * .84f, .012f, 24, .003f); core.Bar("dark", MeshKit.On(x, r + .002f, a).Standing(), t * .76f, .012f, 24, .002f);
            Frame f = MeshKit.On(x, r + .012f, a);
            for (int i = 0; i < 20; i++)
            {
                float t0 = 2 * Mathf.PI * i / 20, t1 = 2 * Mathf.PI * (i + .62f) / 20, n = t * .44f, w = t * .73f;
                var p = new[] { f.On(n * Mathf.Cos(t0), 0, -n * Mathf.Sin(t0)), f.On(w * Mathf.Cos(t0), 0, -w * Mathf.Sin(t0)), f.On(w * Mathf.Cos(t1), .010f, -w * Mathf.Sin(t1)), f.On(n * Mathf.Cos(t1), .010f, -n * Mathf.Sin(t1)) };
                core.Face(p, new[] { MeshKit.Color("iron", .3f, .3f), MeshKit.Color("iron", .7f, .3f), MeshKit.Color("iron", .7f, .7f), MeshKit.Color("iron", .3f, .7f) });
            }
            core.Bar("alu", MeshKit.On(x, r + .018f, a).Standing(), t * .44f, .030f, 16); core.Bar("iron", MeshKit.On(x, r + .036f, a).Standing(), t * .16f, .012f, 8);
            core.Bar("alu", MeshKit.On(x, r - .15f, a).Standing(), t * .82f, .08f, 20, .025f);
            if (Vee)
            {
                foreach (int s in new[] { 1, -1 }) { Vector2 port = Bank(s, .125f, Port); core.Pipe("iron", t * .30f, 9, 3, S(last + .10f * k, port.magnitude, Angle(port)), S(BlockRear + .10f * k, Mathf.Min(port.magnitude, SkinAt(BlockRear, Angle(port)) - t * .4f), Angle(port)), S(x - t * .7f, r - .07f, a + s * (Mathf.Sin(a * Mathf.Deg2Rad) < 0 ? 1 : -1) * 14)); }
                core.Pipe("white", t * .30f, 8, 3, new List<Vector3> { MeshKit.At(x, r - .16f, a), MeshKit.At(x - .02f * k, .20f * k, a), To(BlockRear + .16f * k, Low(0, .10f)) }); return;
            }
            core.Pipe("iron", t * .36f, 10, 2, S(B(1.54f), R(.50f), a + 16), S(B(1.60f), Mathf.Min(R(.50f), r - .09f), a + 8), S(x - t * .6f, r - .065f, a));                                        // exhaust in
            core.Pipe("white", t * .28f, 8, 3, S(x, r - .16f, a), S(x + .02f, Mathf.Max(Q(.45f), r - .20f), a > 270 || a == 270 ? a + 20 : a - 20), S(x, Q(.47f), a > 270 || a == 270 ? a + 60 : a - 55), S(B(1.83f), Q(.47f), a > 270 || a == 270 ? 435 : 105));         // squeezed air to the carburettor
        }

        // ---- what shows without a cowl: exhaust collector and the frame that holds the engine

        int Stacks { get { return Mathf.Clamp((d.Cylinders + 5) / 6, 1, 4); } }

        IEnumerable<float> StackAngles()
        {
            if (d.turbo > 0) yield break;
            if (d.stacks == 2) { foreach (float[] p in places) yield return p[1] + 180f / d.Cylinders; yield break; }
            if (d.stacks == 3) { yield return 222; yield return 318; yield break; }
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < Stacks; i++) yield return 270 + s * (d.stacks == 1 ? 62 + 9f * i / Mathf.Max(.6f, k) : (BelowAngle > 0 ? BelowAngle + 9 : 17) + 10f * i / Mathf.Max(.6f, k * .8f + .2f));
        }

        void Mount()
        {
            float ex = B(1.68f), er = R(.535f); var ring = new List<Vector3>();
            for (int a = 0; a <= 360; a += 10) ring.Add(MeshKit.At(ex, er, a));
            mount.Pipe("iron", .047f * k, 8, 1, ring);
            float w = turned ? -1 : 1, up = turned ? head - R(.60f) + .05f * k : 0;              // exhausts blow backwards, on a pusher past the heads
            foreach (float e in StackAngles()) { mount.Pipe("iron", .046f * k, 8, 2, S(ex, er, e), S(ex + w * .08f * k, R(.57f) + up, e), S(ex + w * .24f * k, R(.60f) + up, e), S(ex + w * .36f * k, R(.61f) + up, e)); mount.Bar("dark", MeshKit.On(ex + w * .358f * k, R(.61f) + up, e), .038f * k, .012f, 10); }
            foreach (float[] p in places) mount.Pipe("iron", .032f * k, 6, 1, S(p[0] + .09f * k, R(.555f), p[1] - 5), S(Mathf.Max(p[0] + .12f * k, ex - .06f * k), R(.56f), p[1] - 5), S(ex, R(.54f), p[1] - 3));
            float mx = B(1.76f), mr = Q(.455f), rod = .019f * Mathf.Lerp(.7f, 1, k); ring.Clear();
            for (int a = 0; a <= 360; a += 20) ring.Add(MeshKit.At(mx, mr, a));
            mount.Pipe("iron", rod * 1.15f, 6, 1, ring);
            for (int i = 0; i < 4; i++)
            {
                float e = 45 + 90 * i, foot = FootAt(e);
                foreach (int o in new[] { -26, 26 }) mount.Pipe("iron", rod, 6, 1, S(mx, mr, e + o), S(joint - .02f, foot, e));
                mount.Box("iron", MeshKit.On(joint - .025f, foot, e), .11f * k, .11f * k, .05f, .008f); mount.Bar("iron", MeshKit.On(mx - .015f * k, mr, e), .033f * k, .065f * k, 8);
            }
        }

        float Foot { get { return R(.60f); } }

        // ---- cooling

        // twelve blades just behind the lip that push air through a tight cowling
        void Fan(MeshKit m, float from)
        {
            float x = F(.735f), inner = R(.16f), outer = (bare ? head : Mouth) - .055f * k;
            m.Lathe("steel", new[] { x - .05f * k - from, R(.10f), x - .045f * k - from, inner, x + .045f * k - from, inner * 1.02f }, 24);
            for (int i = 0; i < 12; i++)
            {
                Frame f = MeshKit.On(x - from, (inner + outer) / 2, 30 * i + 8); Vector3 a = f.across, b = f.ahead; const float c = .79f, s = .61f;
                f.across = a * c + b * s; f.ahead = b * c - a * s; m.Box("alu", f, .125f * k, outer - inner + .01f, .009f, .003f);
            }
        }

        void Shaft()
        {
            float front = gear - d.shaft, s = hubSize;
            core.Lathe("steel", new[] { front, .050f * s, gear + .02f, .050f * s }, 16);
            for (float x = front + .55f; x < gear - .25f; x += .70f) { core.Lathe("cast", new[] { x, .050f * s, x, .095f * s, x + .10f, .095f * s, x + .10f, .050f * s }, 16); core.Bolts("iron", x, .078f * s, 6, .009f); }
            float g = .20f * s + .10f * k;                       // gearbox behind the propeller
            core.Lathe(Case, new[] { front - .02f, .058f * s, front - .02f, .11f * s, front + .02f, g * .62f, front + .07f, g * .95f, front + .11f, g, front + .20f, g, front + .24f, g * .80f, front + .34f, .10f * s, front + .36f, .050f * s }, 28);
            core.Bolts("brass", front + .045f, g * .80f, 14, .010f);
            core.Lathe("black", new[] { front + .145f, g, front + .145f, g * 1.06f, front + .165f, g * 1.06f, front + .165f, g }, 28);
        }

        // ---- the cowling

        // the outside from the lip to the joint: pairs of x and r. Nothing of the engine may stick out, so a long pointed nose is made shorter until it fits
        List<float> Skin()
        {
            var p = new List<float>(); if (bare) return p;
            if (Fuse)                                           // from the turning ring to the full width, without a mouth
            {
                float x0 = FuseLip, x1 = Mathf.Max(x0 + .05f, -.20f * k); for (int i = 0; i <= 9; i++) { float t = i / 9f; p.Add(Mathf.Lerp(x0, x1, t)); p.Add(Mathf.Lerp(RingRadius, RC, Mathf.Sin(Mathf.PI / 2 * t))); }
            }
            float power = 2 / d.round, long_ = Mathf.Min(d.curve * k, FlapStart - Lip - .06f * k), front = -.125f * k; const int n = 9;
            for (int tries = 0; tries < 30 && !Fuse; tries++)
            {
                p.Clear();
                for (int i = 0; i <= n; i++) { float w = Mathf.PI / 2 * i / n; p.Add(Lip + long_ * (1 - Mathf.Pow(Mathf.Cos(w), power))); p.Add(Mouth + (RC - Mouth) * Mathf.Pow(Mathf.Sin(w), power)); }
                p[p.Count - 2] = Lip + long_;
                noseLong = long_; if (Vee ? Grown(BlockFront - .01f * k) > .95f : Along(p, front) >= Mathf.Min(RC, head + .012f * k)) break;
                long_ *= .93f;
            }
            if (d.cover == 1 && Vee) { p.Add(FlapStart); p.Add(RC); return p; }
            if (d.cover == 1) { float back = Mathf.Max(Lip + long_ + .05f, last + .20f * k); p.Add(back); p.Add(RC * .985f); return p; }
            float start = FlapStart;
            p.Add(start); p.Add(RC);
            const int rings = 8;                                // short ones, so that Match can bend them
            for (int i = 1; i <= rings; i++) { float t = (float)i / rings; p.Add(Mathf.Lerp(start, joint, t)); p.Add(Mathf.Lerp(RC, end, Mathf.SmoothStep(0, 1, t))); }
            return p;
        }

        float FlapStart { get { return B(1.62f); } }
        float Lip { get { return Fuse ? FuseLip : -(Vee ? Mathf.Max(.3f, d.reach) : d.reach) * k; } }
        float Mouth                                             // room for the engine's nose
        {
            get { if (Fuse) return RingRadius; if (Vee && Liquid("flat")) { Vector2 h = FlatHalf; return Mathf.Max(.12f * k, .97f * Mathf.Min(Mathf.Min(h.x, h.y - Mathf.Abs(FlatUp)), RC)); } if (Vee) return Mathf.Clamp(1.15f * RC * d.mouth, Snug ? Mathf.Max(.10f * k, d.spin > 0 ? .26f * hubSize : 0) : .24f * k, Snug ? 1.1f * RC : Mathf.Max(.25f * k, 1.02f * body.Min())); float x = Lip, core = x > -.25f * k ? R(.345f) : x > -.40f * k ? R(.30f) : x > -.50f * k ? R(.17f) : .09f * k; return Mathf.Clamp(RC * d.mouth, core + .04f * k, RC * .96f); }
        }

        static float Along(List<float> p, float x) { if (x <= p[0]) return p[1]; for (int i = 2; i < p.Count; i += 2) if (x <= p[i]) return Mathf.Lerp(p[i - 1], p[i + 1], Mathf.InverseLerp(p[i - 2], p[i], x)); return p[p.Count - 1]; }

        // a deep cowling: how much further from the axis it is below; back to round at the joint
        float Deeper(float x) { return bare ? 1 : 1 + d.deep * (d.cover == 1 ? 1 : 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FlapStart, joint, x))); }
        Vector3 Deep(Vector3 p) { if (Vee) return bare ? p : Mold(p); if (p.y < 0) p.y *= Deeper(-p.z); return p; }

        /// <summary>Distance of the skin from the axis at a place and angle.</summary>
        float SkinAt(float x, float a)
        {
            if (Vee) return VSkin(x, a);
            if (bare) return head;
            float r = Along(skin, x), c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad); if (s < 0) s /= Deeper(x);
            return r / Mathf.Sqrt(c * c + s * s);
        }

        readonly MeshKit.Girth girth = new MeshKit.Girth();                 // cowling and nacelle share the picture

        void Cowling()
        {
            float lip = Lip, mouth = Mouth, roll = (Fuse ? .010f : .036f) * k, full = skin[18]; const int around = 56;
            string edge = EngineDesign.Looks[d.lip];
            // the rolled lip, in its own color with the first part of the curve
            var front = new List<float> { lip + .058f * k, mouth - roll * 1.05f, lip + .018f * k, mouth - roll * .75f, lip + .002f * k, mouth - roll * .30f }; int cut = d.lip == 0 ? 0 : 5;
            front.AddRange(skin.Take(2 * cut + 2));
            if (cut > 0) cowl.Lathe(edge, front.ToArray(), around);
            var body = new List<float>(); if (cut == 0) { body.AddRange(front); body.AddRange(skin.Skip(2).Take(18)); } else body.AddRange(skin.Skip(2 * cut).Take(20 - 2 * cut));
            Func<float, float> under = x => Along(skin, x);
            float middle = (full + lip) / 2;
            if (d.cover == 1)
            {
                // Townend ring: a curved ring round the heads, open behind, the engine shows
                float back = skin[skin.Count - 2];
                body.AddRange(new[] { Mathf.Max(full + .02f, back - .10f * k), RC, back, RC * .985f }); cowl.Lathe("paint", body.ToArray(), around);
                cowl.Lathe("dark", new[] { back, RC * .985f, back, RC * .985f - .008f, Mathf.Max(full, back - .12f * k), RC - .012f, middle, under(middle) - .014f, lip + .058f * k, mouth - roll * 1.05f }, around);
                foreach (float[] p in places) if (p[2] == 0 || p[2] == d.banks - 1) cowl.Bar("iron", MeshKit.On(p[0], (head + RC) / 2, p[1]).Standing(), .010f * k, RC - head + .03f * k, 6);
            }
            else
            {
                bool flaps = Gills;
                float flapStart = FlapStart, flapEnd = flapStart + .22f * k;
                if (flapStart > full + .06f) body.AddRange(new[] { Mathf.Lerp(full, flapStart, .5f), RC }); body.Add(flapStart); body.Add(RC);
                cowl.Lathe("paint", body.ToArray(), around, like: girth);
                cowl.Lathe("dark", new[] { flapStart, RC - .008f, middle + .02f, under(middle) - .016f, lip + .058f * k, mouth - roll * 1.05f }, around);

                // behind the flaps: down to the flat end that bolts to the aircraft
                float start = flaps ? flapEnd - .02f * k : flapStart; var rest = new List<float>();
                Func<float, float> low = x => under(x) - (flaps && !turned ? .042f * k * Mathf.Clamp01((joint - x) / (joint - start) * 1.6f) : 0);
                const int rings = 8; for (int i = 0; i <= rings; i++) { float x = Mathf.Lerp(start, joint, (float)i / rings); rest.Add(x); rest.Add(i == rings ? end : low(x)); }
                cowl.Lathe("paint", rest.ToArray(), around, like: girth);
                if (Fuse) cowl.Lathe("dark", new[] { lip + .02f, .10f * hubSize, lip + .019f, mouth - roll }, around);
                if (Nacelle) NacelleTail(around); else cowl.Lathe("steel", new[] { joint, end, joint + .001f, 0 }, around);
                if (!flaps && d.cool != "fan") cowl.Lathe("dark", new[] { flapStart + .06f * k, under(flapStart + .06f * k) + .0015f, flapStart + .075f * k, under(flapStart + .075f * k) + .0015f }, around);     // the gap where the air leaves

                if (flaps)
                {
                    int each = Mathf.Clamp(Mathf.RoundToInt(8 * RC / .68f), 5, 11); float open = (d.liquid == 1 ? .085f * d.radflap : .036f) * k; float part = 116f / each;
                    Action<float, float, float, int> plate = (a0, a1, o, n) =>
                    {
                        float x0 = flapStart + .005f, x1 = flapEnd, q0 = RC - .003f, q1 = Mathf.Max(q0 * .97f, under(x1)), t = .008f; if (turned) q0 += o; else q1 += o;      // they open backwards
                        cowl.Strip("paint", new[] { x0, q0, x1, q1 }, a0, a1, n, false, .70f, .99f); cowl.Strip("dark", new[] { x0, q0 - t, x1, q1 - t }, a0, a1, n, true);
                        if (turned) cowl.Strip("iron", new[] { x0 - .0001f, q0 - t, x0, q0 }, a0, a1, n); else cowl.Strip("iron", new[] { x1, q1, x1 + .0001f, q1 - t }, a0, a1, n);
                    };
                    for (int i = 0; i < each; i++) { float a = -50 + i * part; plate(a + .6f, a + part - .6f, open, 2); plate(180 - a - part + .6f, 180 - a - .6f, open, 2); }
                    plate(66.6f, 113.4f, -.005f, 6); plate(230.6f, 309.4f, -.005f, 10);
                    cowl.Lathe("dark", new[] { flapStart + .04f * k, R(.50f), flapStart + .14f * k, R(.58f), flapEnd, Mathf.Min(RC, under(flapEnd)) - .02f * k }, 48);
                }

                // exhausts through the skin
                float ex = flaps ? flapEnd - (d.stacks == 0 ? .10f : -.02f) * k : flapStart + .10f * k, w = turned ? -k : k, thick = (d.stacks == 3 ? .062f : d.stacks == 2 ? .034f : .047f) * k;
                ex = Mathf.Min(ex, joint - .30f * k);
                foreach (float e in StackAngles())
                {
                    Func<float, float, Spot> on = (x, off) => S(x, under(x) + off * k, e);
                    float stop = ex + .28f * w;
                    if (d.stacks == 3)                          // a pipe along the side, standing off the skin
                    {
                        float x0 = flapStart + .04f * k, x1 = turned ? Mathf.Max(lip + .2f * k, x0 - .9f * k) : joint - .02f; if (turned) x0 += .1f * k; stop = x1;
                        cowl.Pipe("iron", thick, 12, 2, on(x0, -.06f), on(Mathf.Lerp(x0, x1, .2f), .045f), on(Mathf.Lerp(x0, x1, .5f), .075f), on(Mathf.Lerp(x0, x1, .8f), .075f), on(x1, .080f)); cowl.Bar("dark", MeshKit.On(x1 - Mathf.Sign(x1 - x0) * .002f, under(x1) + .080f * k, e), thick * .8f, .012f, 12);
                        continue;
                    }
                    if (d.stacks == 2) stop = ex + .17f * w;
                    cowl.Pipe("iron", thick, 10, 2, on(ex - .06f * w, -.07f), on(ex + .05f * w, 0), on(Mathf.Lerp(ex, stop, .6f), .036f), on(stop, .046f));
                    cowl.Bar("dark", MeshKit.On(stop - .002f * w, under(stop) + .046f * k, e), thick * .79f, .012f, 10);
                }
            }

            if (d.bumps == 1)                                   // a teardrop over the head of every cylinder
                foreach (float[] p in places) Bump(p[0] - .19f * k, Mathf.Min(p[0] + .30f * k, skin[skin.Count - 2] - .01f), p[1], .125f * k, .085f * k, under);
            if (d.scoop > 0)
            {
                float big = d.scoopsize; var at = new List<float>();
                if (d.scoop == 1 || d.scoop == 3) at.Add(90); if ((d.scoop == 2 || d.scoop == 3) && !Liquid("chin") && !Liquid("pod")) at.Add(270); if (d.scoop == 4 && !Liquid("sides")) { at.Add(0); at.Add(180); }
                float from = Mathf.Max(lip + .10f * k, -.36f * k), to = d.cover == 1 ? skin[skin.Count - 2] : Mathf.Lerp(FlapStart, joint, Mathf.Clamp01(big - .7f));
                foreach (float a in at) Scoop(a, .13f * k * Mathf.Sqrt(big), .085f * k * big, turned ? to - .02f * k : from, turned ? from : to - .02f * k, under);
            }
            
        }

        void Bump(float x0, float x1, float a, float half, float high, Func<float, float> under)
        {
            const int n = 8, m = 8; Func<int, int, Vector3> p = (i, j) =>
            {
                float t = (float)i / n, s = 2f * j / m - 1, x = Mathf.Lerp(x0, x1, t), w = half * Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(t, .72f)), .6f) + .001f, h = high * Mathf.Pow(Mathf.Max(0, Mathf.Sin(Mathf.PI * Mathf.Pow(t, .72f))), .8f) * Mathf.Sqrt(Mathf.Max(0, 1 - s * s));
                float r = under(x); return MeshKit.At(x, r - .002f + h, a + s * w / r * Mathf.Rad2Deg);
            };
            int sheet = cowl.Sheet();
            for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) cowl.Paint(sheet, new[] { p(i, j), p(i + 1, j), p(i + 1, j + 1), p(i, j + 1) }, new[] { new Vector2(i, j), new Vector2(i + 1, j), new Vector2(i + 1, j + 1), new Vector2(i, j + 1) });
        }

        /// <summary>An air intake that stands on the skin: open in front, fading into the skin behind.</summary>
        void Scoop(float a, float half, float high, float x0, float x1, Func<float, float> under)
        {
            Action<Vector3[], Vector2[]> put = (q, t) => { if (turned) { Array.Reverse(q); Array.Reverse(t); } cowl.Face(q, t); };
            const int m = 14, n = 7; const float thick = .012f;
            Func<float, int, float, Vector3> p = (t, j, inside) =>
            {
                float s = 2f * j / m - 1, x = Mathf.Lerp(x0, x1, t) - (t == 0 ? inside * -.4f : 0), rise = Mathf.Pow(Mathf.Cos(Mathf.PI / 2 * Mathf.Pow(t, 1.4f)), .9f);
                float h = Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(s), 3.2f)), .5f) * Mathf.Max(0, high * rise - inside), r = under(Mathf.Lerp(x0, x1, t));
                return MeshKit.At(x, r - .003f + h, a + s * (half - inside) / r * Mathf.Rad2Deg);
            };
            Func<float, int, string, Vector2> uv = (t, j, look) => new Vector2(a / 360 + .10f * j / m, MeshKit.V(look, .1f + .8f * t));
            int sheet = cowl.Sheet(); Action<Vector3[], Vector2[]> skin = (q, t) => { if (turned) { Array.Reverse(q); Array.Reverse(t); } cowl.Paint(sheet, q, t); };
            for (int j = 0; j < m; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    float t0 = (float)i / n, t1 = (float)(i + 1) / n;
                    skin(new[] { p(t0, j, 0), p(t1, j, 0), p(t1, j + 1, 0), p(t0, j + 1, 0) }, new[] { new Vector2(i + 1, j), new Vector2(i + 2, j), new Vector2(i + 2, j + 1), new Vector2(i + 1, j + 1) });
                    if (i < 3) put(new[] { p(t0, j + 1, thick), p(t1, j + 1, thick), p(t1, j, thick), p(t0, j, thick) }, new[] { uv(t0, j + 1, "dark"), uv(t1, j + 1, "dark"), uv(t1, j, "dark"), uv(t0, j, "dark") });
                }
                skin(new[] { p(0, j, thick), p(0, j, 0), p(0, j + 1, 0), p(0, j + 1, thick) }, new[] { new Vector2(0, j), new Vector2(1, j), new Vector2(1, j + 1), new Vector2(0, j + 1) });
            }
            for (int j = 0; j < m; j++)              // the dark end of the duct
                { float r = under(Mathf.Lerp(x0, x1, .40f)); Vector3 q0 = p(.40f, j, thick), q1 = p(.40f, j + 1, thick), b0 = MeshKit.At(-q0.z, r - .02f, Mathf.Atan2(q0.y, q0.x) * Mathf.Rad2Deg), b1 = MeshKit.At(-q1.z, r - .02f, Mathf.Atan2(q1.y, q1.x) * Mathf.Rad2Deg); put(new[] { b0, q0, q1, b1 }, new[] { uv(0, j, "dark"), uv(1, j, "dark"), uv(1, j + 1, "dark"), uv(0, j + 1, "dark") }); }
        }

        // ---- the propeller. Built round x = 0, its own hub; it always pulls the aircraft forwards, so a pusher's blades are not turned with the engine

        float[] BladeShape()
        {
            float R = d.dia / 2; // radius, chord and thickness as shares of the radius: slender wood, narrow metal, the R-2800's, and paddles
            float[] s = d.era == 0 ? new[] { .10f, .070f, .062f, .18f, .092f, .050f, .32f, .122f, .034f, .50f, .140f, .023f, .68f, .134f, .016f, .84f, .108f, .011f, .95f, .070f, .007f, 1, .026f, .003f }
                : d.era < 3 ? new[] { .128f, .063f, .063f, .20f, .070f, .056f, .30f, .102f, .038f, .42f, .128f, .026f, .57f, .136f, .018f, .71f, .126f, .013f, .85f, .102f, .009f, .94f, .072f, .006f, .98f, .046f, .005f, 1, .018f, .003f }
                : d.era == 3 ? new[] { .128f, .063f, .063f, .197f, .071f, .057f, .295f, .111f, .039f, .418f, .144f, .027f, .566f, .154f, .019f, .714f, .144f, .013f, .846f, .118f, .009f, .935f, .084f, .006f, .98f, .052f, .005f, 1, .020f, .003f }
                : new[] { .130f, .064f, .064f, .199f, .077f, .056f, .299f, .122f, .040f, .424f, .162f, .028f, .573f, .180f, .020f, .722f, .180f, .014f, .847f, .170f, .010f, .927f, .150f, .007f, .977f, .115f, .005f, 1, .060f, .003f };
            var st = new List<float>(); float slim = (d.blades > 4 ? .88f : d.blades == 1 ? 1.15f : 1) * d.chord;
            for (int i = 0; i < s.Length; i += 3) { float r = s[i] * R; st.Add(r); st.Add(s[i + 1] * R * slim); st.Add(s[i + 2] * R); st.Add(Mathf.Min(62, Mathf.Atan(.75f * R * Mathf.Tan(26 * Mathf.Deg2Rad) / r) * Mathf.Rad2Deg)); }
            return st.ToArray();
        }

        void Propellers(EngineModel m)
        {
            // rows of kerbach_radial.png: black with a yellow tip; the bare metal one with red bands; its brown back, for wood
            var black = new MeshKit.BladeLook { root = 0, tip = 1, front = 258, back = 258, high = 124 }; var metal = new MeshKit.BladeLook { root = .505f, tip = .995f, front = 514, back = 578, high = 60 }; var wood = new MeshKit.BladeLook { root = .505f, tip = .90f, front = 578, back = 578, high = 60 };
            MeshKit.BladeLook look = d.era == 0 ? wood : d.era == 1 ? metal : black;
            bool pusher = turned; float s = hubSize, R = d.dia / 2, room = .30f * s;
            for (int n = 0; n <= d.contra; n++)
            {
                MeshKit h = new MeshKit(), p = new MeshKit(), q = new MeshKit(); bool outer = n == 0, other = n == 1; string t = n == 0 ? "" : "2"; float a0 = (d.blades == 2 ? 90 : d.blades == 4 ? 45 : 90) + n * 180f / d.blades;
                Hub(h, outer, room, a0);
                if (d.cool == "fan" && d.shaft == 0 && d.contra == 0 && d.at != "mid") Fan(h, plane);       // turns with the propeller
                p.Blades(0, d.blades, BladeShape(), a0, look, other);
                if (d.blades == 1) p.Bar("black", MeshKit.On(0, .30f * s, a0 + 180).Standing(), .001f, .001f, 3);
                if (d.era == 0 || d.era > 1) q.Disc(0, R, 256, 768, 249.856f); else q.Disc(0, R, 704, 832, 187);
                // the hub turns round with the engine, its blades and the disc don't
                m.meshes["Hub" + t] = h.Ready(0, pusher); m.meshes["Blades" + t] = p.Ready(0, false); m.meshes["Blur" + t] = q.Ready(0, false);
            }
            m.hub = Part(plane, 0, 0); m.hub2 = Part(plane2, 0, 0);
        }

        // the spinner's curve from its tip to its full width, measured from the propeller's middle: x, r
        List<float> Spinner()
        {
            var p = new List<float>(); if (d.spin == 0) return p;
            float from = -.10f * hubSize, tip = -spinTip; const int n = 11;
            for (int i = 0; i <= n; i++) { float w = Mathf.PI / 2 * i / n, power = 2 / d.spinround; p.Add(tip + (from - tip) * (1 - Mathf.Pow(Mathf.Cos(w), power))); p.Add(spinRadius * Mathf.Pow(Mathf.Sin(w), power)); }
            p[0] = tip; p[1] = 0; p[2 * n] = from; p[2 * n + 1] = spinRadius;
            return p;
        }

        // x forwards is minus. outer: the propeller at the end of the shaft, which carries the dome or spinner
        void Hub(MeshKit h, bool outer, float room, float a0)
        {
            float s = hubSize;
            if (Fuse || OnlyRing) { PanelRing(h, a0); return; }
            if (d.at == "mid")                                  // a drum round the fixed tube that carries the tail
            {
                float r = .30f * s, w = outer && d.contra == 1 ? room / 2 - .005f : .16f * s;
                h.Lathe(d.spin > 0 ? EngineDesign.Looks[d.spincolor] : "steel", new[] { -w, r * .86f, -w + .02f, r, w - .02f, r, w, r * .86f }, 36, null, .2f, .5f); h.Lathe("steel", new[] { -w, .10f * s, -w, r * .86f }, 36); h.Lathe("steel", new[] { w, r * .86f, w, .10f * s }, 36);
                h.Bolts("iron", -w, r * .70f, 12, .010f);
                for (int i = 0; i < d.blades; i++) h.Bar("steel", MeshKit.On(0, r, a0 * -1 + 180 - 360f / d.blades * i).Standing(), .080f * s, .05f * s, 14);
                return;
            }
            // the blades' feet. On a pusher the hub is turned round, and so are the angles
            for (int i = 0; i < d.blades; i++)
            {
                float a = a0 + 360f / d.blades * i; if (turned) a = 180 - a;
                h.Bar("steel", MeshKit.On(0, .165f * s, a).Standing(), .082f * s, .17f * s + .02f, 14); h.Bar("iron", MeshKit.On(0, .25f * s, a).Standing(), .092f * s, .028f * s, 14);
                if (d.blades == 1) { h.Bar("steel", MeshKit.On(0, .22f * s, a + 180).Standing(), .055f * s, .30f * s, 14); h.Bar("iron", MeshKit.On(0, .40f * s, a + 180).Standing(), .115f * s, .15f * s, 18); }      // counterweight
            }
            if (d.spin > 0)
            {
                float r = spinRadius, tail = .15f * s, from = outer ? -.10f * s : -room + .10f * s; string look = EngineDesign.Looks[d.spincolor];
                var skin = new List<float>();
                if (outer) skin.AddRange(Spinner());
                else { skin.Add(from); skin.Add(r * .98f); skin.Add(from + .01f); skin.Add(r); }
                skin.Add(tail - .012f); skin.Add(r * 1.03f); skin.Add(tail); skin.Add(r);
                h.Lathe(look, skin.ToArray(), 36, null, .55f, .95f, .1f, .8f, null, null, new Vector2(1, turned ? -3.12f : 2.42f)); h.Lathe("steel", new[] { tail, r, tail + .001f, .05f * s }, 32);      // the painted spinner takes a place of the picture without hatches
                return;
            }
            if (!outer) { h.Lathe("alu", new[] { -room + .13f * s, .06f * s, -room + .13f * s, .115f * s, -.09f * s, .13f * s, -.07f * s, .148f * s, .09f * s, .148f * s, .115f * s, .12f * s, .12f * s, .06f * s }, 24); return; }
            if (d.era < 2)                                       // a plain nut on a bolted plate
            {
                h.Lathe("steel", new[] { -.17f * s, 0, -.165f * s, .035f * s, -.12f * s, .045f * s, -.115f * s, .12f * s, -.09f * s, .13f * s, .09f * s, .13f * s, .11f * s, .06f * s }, 20); h.Bolts("iron", -.115f * s, .092f * s, 8, .012f * s, 22);
                return;
            }
            float[] dome = { -.44f, 0, -.436f, .040f, -.42f, .072f, -.385f, .094f, -.34f, .102f, -.205f, .106f, -.19f, .122f, -.14f, .124f, -.12f, .138f, -.10f, .148f, .08f, .148f, .105f, .13f, .115f, .065f };      // the R-2800's
            for (int i = 0; i < dome.Length; i++) dome[i] *= s;
            h.Lathe("alu", dome, 24); h.Bolts("steel", -.082f * s - .02f * s, .112f * s, 12, .009f * s);
        }

        // ---- joints, balance, collision shapes

        void Places(EngineModel m)
        {
            float front = plane - (d.at == "mid" ? .16f * hubSize : spinTip), tail = 0;
            m.radius = bare ? head : Mathf.Max(RC, end);
            float wide = Vee ? end : d.cover < 2 ? Foot * 1.1f : end;
            if (d.at == "mid")
            {
                // the fixed tube through the propeller, and the cone the tail is bolted to
                Add(m.meshes["Core"], FitTail(Tail())); tail = TailEnd; float w = TailWide, x = TailFrom, near = Fuse ? RingRadius : .3f * hubSize;
                m.hulls.Add(Hull(new[] { tail, w, Mathf.Lerp(tail, x, .4f), Fuse ? Mathf.Lerp(w, near, .59f) : w, x, near })); FitTail(m.hulls[m.hulls.Count - 1]); front = tail; m.bottom = Part(tail, 0, 0); m.hasBottom = true; m.bottomWide = 2 * w;
            }
            if (turned) { m.hasTop = true; m.top = Part(joint, jointUp, 90); m.topWide = 2 * wide; } else { m.hasBottom = true; m.bottom = Part(joint, jointUp, 90); m.bottomWide = 2 * wide; }
            if (Nacelle) { float q = NacelleEnd; Vector3 tip = Part(q, NacelleAt(q).y, 90); if (turned) { m.top = tip; m.topWide = 0; } else { m.bottom = tip; m.bottomWide = 0; } }
            m.length = NacelleEnd - front;
            m.middle = Part(Mathf.Lerp(0, joint, .30f) - d.shaft * .08f, 0, 0); m.mount = Part(joint * .55f, d.cover < 2 && !Vee ? head : SkinAt(joint * .55f, 90), 90); m.exhaust = Part(B(2.04f), SkinAt(B(2.04f), 270), 270);
            // the propeller has none, so it can't hit anything
            float rear = B(1.62f);
            if (Vee) m.hulls.AddRange(VHulls());
            else if (d.cover < 2) { m.hulls.Add(Hull(new[] { -.13f * k, m.radius, rear - .1f * k, m.radius })); m.hulls.Add(Hull(new[] { rear, R(.52f), joint, Foot * 1.05f })); }
            else { m.hulls.Add(Hull(new[] { skin[0], skin[1], skin[6], skin[7], skin[12], skin[13], skin[18], RC, rear + .001f, RC }, true)); m.hulls.Add(Hull(new[] { rear, RC, Mathf.Lerp(rear, joint, .5f), (RC + end) / 2, joint, end }, true)); }
            m.hulls.AddRange(RadiatorHulls()); m.hulls.AddRange(BodyHulls());
            m.hulls.Add(Hull(Vee ? new[] { gear, .10f * k, gear + .10f * k, .16f * k, BlockFront, .20f * k } : new[] { gear, R(.12f), F(.785f), R(.24f), F(.985f), R(.318f) }));
            if (d.shaft > 0) m.hulls.Add(Hull(new[] { gear - d.shaft, .16f * hubSize, gear - d.shaft + .2f, .20f * hubSize, gear, .06f }));
        }

        static void Add(PartMesh to, PartMesh more)
        {
            to.Add(more);
        }

        // a turned shape closed at both ends; Unity allows 255 faces
        PartMesh Hull(float[] path, bool deep = false)
        {
            var kit = new MeshKit(); var closed = new List<float> { path[0], 0 }; closed.AddRange(path); closed.Add(path[path.Length - 2] + 1e-4f); closed.Add(0);
            kit.Lathe("steel", closed.ToArray(), 20); if (deep) kit.Change(Deep); return kit.Ready(joint, turned, 1);
        }
    }
}
