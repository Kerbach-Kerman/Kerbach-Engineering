// V engines, upright and upside-down: two rows of cylinders behind each other, a crankcase, and a cowling that is not round. EngineBuilder.cs does the rest: propeller, shaft,
// radiators, turbos, joints. Everything that lies on a cowling is built on a round one first; Mold() then presses the round shape into this engine's own cross-section.
// Places here: x backwards from the middle of the first cylinders; side and up from the propeller's line. h is the distance from the crankshaft along a bank, across the way out of the V.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public partial class EngineBuilder
    {
        bool Vee { get { return d.Vee; } }
        /// <summary>1 for an upright engine, -1 for one that hangs upside down.</summary>
        float Up { get { return d.layout == EngineDesign.InvertedV ? -1 : 1; } }

        // measures of a Merlin for k = .96: cylinder feet, outer edge of the block, head, top of the covers
        const float Deck = .27f, Skirt = .085f, HeadLow = .47f, HeadWide = .105f, Port = .505f, CoverTop = .60f, VPitch = .160f;
        const int Around = 128;

        float crank;                                                        // height of the crankshaft; the reduction gear puts the propeller above it (below it if upside down)
        float[] body;                                                       // the cowling's cross-section along the cylinders: distance from the propeller's line, for Around angles
        float noseLong;                                                     // length of the curve behind the lip
        float jointUp;                                                      // height of the joint's middle

        /// <summary>A closed cowling without a mouth: it begins right behind the spinner.</summary>
        bool Snug { get { return Vee && !bare && d.liquid == 1 && d.cool != "ring" && d.cool != "flat"; } }
        bool Separate { get { return d.era == 0 || d.liquid == 0; } }       // cylinders that stand alone, not cast in one block

        /// <summary>A point of a bank: s = 1 or -1; across, h as shares of the engine's size.</summary>
        Vector2 Bank(int s, float across, float h)
        {
            float w = d.vee / 2 * Mathf.Deg2Rad, c = Mathf.Cos(w), n = Mathf.Sin(w);
            return new Vector2(s * (h * n + across * c) * k, crank + Up * (h * c - across * n) * k);
        }
        Vector2 Low(float side, float h) { return new Vector2(side * k, crank + Up * h * k); }     // a point of the crankcase
        static float Angle(Vector2 p) { return Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg; }
        static Vector3 To(float x, Vector2 p) { return new Vector3(p.x, p.y, -x); }

        static readonly float[] CoverLine = { .105f, .545f, .102f, .575f, .072f, .600f, -.072f, .600f, -.102f, .575f, -.105f, .545f }, HeadLine = { .085f, .45f, .105f, .47f, .105f, .545f, -.105f, .545f, -.105f, .47f, -.085f, .45f };
        List<Vector2> Outline(int s, float[] p) { var q = new List<Vector2>(); for (int i = 0; i < p.Length; i += 2) q.Add(Bank(s, p[i], p[i + 1])); return q; }
        float Tall { get { return d.liquid == 0 ? 1.05f : 1; } }            // finned cylinders reach a little further

        /// <summary>The tightest rounded cross-section round the engine; "square" says how boxy, "wide" how roomy, "deep" how much belly.</summary>
        void Section()
        {
            crank = -Up * d.gearup * k;
            var p = new List<Vector2>(); foreach (int s in new[] { 1, -1 }) { p.AddRange(Outline(s, CoverLine)); p.AddRange(Outline(s, HeadLine)); p.Add(Low(s * .21f, .15f)); p.Add(Low(s * .20f, -.06f)); p.Add(Low(s * .12f, -.27f)); p.Add(Low(s * .05f, -.30f)); }
            for (int i = 0; i < 16; i++) { float w = 2 * Mathf.PI * i / 16; p.Add(new Vector2(Mathf.Cos(w), Mathf.Sin(w)) * .20f * k); }
            float side = p.Max(q => q.x), top = p.Max(q => q.y), low = p.Min(q => q.y), n = d.square, best = 1e9f, W = side, C = 0, T = top, L = -low; if (Tall > 1) { top *= Tall; side *= Tall; }
            for (int i = 0; i <= 12; i++) for (int j = 0; j < 12; j++)
                {
                    float c = Mathf.Lerp(low * .5f, top * .7f, i / 12f), w = side * (1.03f + .03f * j), t = .05f, l = .05f;
                    foreach (Vector2 q in p) { float room = Mathf.Pow(Mathf.Max(1e-4f, 1 - Mathf.Pow(Mathf.Abs(q.x) * Tall / w, n)), 1 / n), y = q.y * Tall - c; if (y > 0) t = Mathf.Max(t, y / room); else l = Mathf.Max(l, -y / room); }
                    float size = w * (t + l) + .15f * w * w; if (size < best) { best = size; W = w; C = c; T = t; L = l; }
                }
            float skin = bare ? .004f : .022f * k, more = bare ? 1 : d.wide; W = (W + skin) * more; T = (T + skin) * more; L = (L + skin) * more * (bare ? 1 : 1 + d.deep);
            // the same outline as distances from the propeller's line
            body = new float[Around];
            for (int i = 0; i < Around; i++)
            {
                float a = 2 * Mathf.PI * i / Around, c = Mathf.Cos(a), s = Mathf.Sin(a), r0 = 0, r1 = W + T + L + Mathf.Abs(C);
                for (int z = 0; z < 18; z++) { float r = (r0 + r1) / 2, y = r * s - C, v = Mathf.Pow(Mathf.Abs(r * c) / W, n) + Mathf.Pow(Mathf.Abs(y) / (y > 0 ? T : L), n); if (v < 1) r0 = r; else r1 = r; }
                body[i] = r0;
            }
        }

        float Body(float a) { float t = Mathf.Repeat(a / 360, 1) * Around; int i = (int)t % Around; return Mathf.Lerp(body[i], body[(i + 1) % Around], t - Mathf.Floor(t)); }
        // the round joint, whose middle need not lie on the propeller's line
        float EndAt(float a) { float s = Mathf.Sin(a * Mathf.Deg2Rad) * jointUp; return s + Mathf.Sqrt(Mathf.Max(.0004f, s * s - jointUp * jointUp + end * end)); }

        /// <summary>How far the nose has grown at x from the round lip (0) to the engine's section (1).</summary>
        float Grown(float x)
        {
            if (Fuse) return Mathf.Sin(Mathf.PI / 2 * Mathf.Clamp01(Mathf.InverseLerp(skin[0], skin[18], x)));
            if (x <= Lip) return 0; if (x >= Lip + noseLong) return 1;
            float power = 2 / d.round, w = Mathf.Acos(Mathf.Clamp01(Mathf.Pow(1 - (x - Lip) / noseLong, 1 / power))); return Mathf.Pow(Mathf.Sin(w), power);
        }

        /// <summary>Distance of this engine's skin from the propeller's line.</summary>
        float VSkin(float x, float a)
        {
            if (bare) return Body(a);
            float r = Mathf.Lerp(Mouth, Body(a), Grown(x)); return d.cover == 1 || x <= FlapStart ? r : Mathf.Lerp(r, EndAt(a), Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FlapStart, joint, x)));
        }

        Vector3 Mold(Vector3 p)
        {
            float r = Mathf.Sqrt(p.x * p.x + p.y * p.y); if (r < 1e-5f) return p;
            float was = Along(skin, -p.z), now = VSkin(-p.z, Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg), s = r <= was ? now / was : (now + r - was) / r;
            return new Vector3(p.x * s, p.y * s, p.z);
        }

        // where things sit round the engine
        float PortAngle(int s) { return Angle(Bank(s, HeadWide, Port)); }
        float CoverAngle(int s) { return Angle(Bank(s, 0, CoverTop)); }
        float SideAngle { get { return Up > 0 ? -14 : 16; } }               // clear of the exhausts
        float BlockFront { get { return -(VPitch / 2 + .012f) * k; } }
        float BlockRear { get { return last + (VPitch / 2 + .012f) * k; } }

        // ---- the engine

        // a bar with this cross-section, corners in any order that goes round; its ends are closed
        void Prism(MeshKit m, string look, float x0, float x1, IList<Vector2> p)
        {
            Vector2 c = Vector2.zero; foreach (Vector2 q in p) c += q / p.Count; var rows = new List<Vector3[]>();
            float cut = Mathf.Min(.012f * k, (x1 - x0) * .2f); foreach (float[] e in new[] { new[] { x0, .94f }, new[] { x0 + cut, 1 }, new[] { x1 - cut, 1 }, new[] { x1, .94f } }) rows.Add(p.Select(q => To(e[0], c + (q - c) * e[1])).ToArray());
            Loops(m, look, rows, true, .05f, .12f, .88f, .25f);
            foreach (int e in new[] { 0, 3 }) { var f = (Vector3[])rows[e].Clone(); float area = 0; for (int i = 0; i < f.Length; i++) { Vector3 a = f[i], b = f[(i + 1) % f.Length]; area += a.x * b.y - b.x * a.y; } if (area > 0 != (e == 0)) Array.Reverse(f); m.Face(f, f.Select(q => Array.IndexOf(Bands, look) < 0 ? MeshKit.Color(look, .5f + q.x, .5f + q.y) : new Vector2(q.x * .3f, MeshKit.V(look, Mathf.Clamp01(.5f + q.y)))).ToArray()); }
        }

        // axes that stand on the crankshaft and point along a bank
        Frame Along(int s, float x, float across, float h) { Vector2 p = Bank(s, across, h), o = Bank(s, across, h + 1) - p; var away = new Vector3(o.x, o.y, 0).normalized; var ahead = new Vector3(0, 0, 1); return new Frame { at = To(x, p), across = Vector3.Cross(away, ahead), away = away, ahead = ahead }; }
        Frame Line(float x, float side, float up) { return new Frame { at = new Vector3(side, up, -x), across = Vector3.right, away = Vector3.up, ahead = Vector3.forward }; }

        void VEngine()
        {
            string cast = Case, cover = EngineDesign.Looks[d.tint] == "paint" ? "white" : EngineDesign.Looks[d.tint]; float f0 = BlockFront, f1 = BlockRear, pitch = gap; int each = d.per;
            // crankcase with its oil pan, ribs beside every bearing
            var box = new List<Vector2> { Low(.115f, .245f), Low(.215f, .17f), Low(.220f, .10f), Low(.200f, -.045f), Low(.170f, -.085f), Low(-.170f, -.085f), Low(-.200f, -.045f), Low(-.220f, .10f), Low(-.215f, .17f), Low(-.115f, .245f) };
            Prism(core, cast, f0 - .01f * k, f1 + .01f * k, box);
            Prism(core, d.era == 0 ? cast : "alu", f0 + .02f * k, f1 - .02f * k, new List<Vector2> { Low(.175f, -.08f), Low(.120f, -.215f), Low(.05f, -.26f), Low(-.05f, -.26f), Low(-.120f, -.215f), Low(-.175f, -.08f) });
            foreach (int s in new[] { 1, -1 })
            {
                for (int i = 0; i <= each; i++) core.Box(cast, Line((i - .5f) * pitch, s * .213f * k, crank + Up * .06f * k), .022f * k, .20f * k, .020f * k, .004f);
                core.Box("steel", Line((f0 + f1) / 2, s * .190f * k, crank - Up * .078f * k), .050f * k, .018f * k, f1 - f0 + .02f * k, .004f);
                for (int i = 0; i <= 2 * each; i++) core.Bar("iron", Line((i / 2f - .5f) * pitch, s * .203f * k, crank - Up * .092f * k).Standing(), .009f * k, .016f * k, 6, .001f);
                if (Separate) Singles(s, cover); else Block(s, cover);
                // plug leads: a tube along the bank and two wires to each cylinder
                if (d.liquid == 1 && !Separate)
                {
                    core.Pipe("iron", .013f * k, 7, 1, new List<Vector3> { To(f0 + .02f * k, Bank(s, .108f, .40f)), To(f1 + .03f * k, Bank(s, .108f, .40f)) });
                    for (int i = 0; i < each; i++) core.Pipe("copper", .0065f * k, 5, 2, new List<Vector3> { To(i * pitch - .072f * k, Bank(s, .108f, .40f)), To(i * pitch - .068f * k, Bank(s, .135f, .45f)), To(i * pitch - .050f * k, Bank(s, .100f, .515f)) });
                }
                if (bare || d.cover == 1) Exhausts(s);
            }
            // between the banks: the pipe that feeds the cylinders, coolant rail
            float mid = Mathf.Max(.33f, .30f / Mathf.Cos(d.vee / 2 * Mathf.Deg2Rad)), half = Mathf.Clamp(mid * Mathf.Tan(d.vee / 2 * Mathf.Deg2Rad) - .085f, .03f, .075f);
            Prism(core, "alu", f0 + .02f * k, f1 + .03f * k, new List<Vector2> { Low(half, mid - .04f), Low(half, mid + .05f), Low(half * .6f, mid + .08f), Low(-half * .6f, mid + .08f), Low(-half, mid + .05f), Low(-half, mid - .04f) });
            for (int i = 0; i < each; i++) foreach (int s in new[] { 1, -1 }) core.Pipe("cast", .026f * k, 7, 1, new List<Vector3> { To(i * pitch, Low(s * half * .5f, mid + .02f)), To(i * pitch, Bank(s, -.09f, .50f)) });
            if (d.liquid == 1) foreach (int s in new[] { 1, -1 }) { Func<float, Vector3> rail = x => To(x, Bank(s, -.098f, .56f)); core.Pipe("copper", .014f * k, 7, 1, new List<Vector3> { rail(f0 + .03f * k), rail(f1 + .04f * k) }); }
            VNose(cast); VBack(cast);
        }

        // a block of cylinders cast in one piece, its head and its cover
        void Block(int s, string cover)
        {
            float f0 = BlockFront, f1 = BlockRear; Prism(core, "cast", f0, f1, new List<Vector2> { Bank(s, .085f, .235f), Bank(s, .085f, .455f), Bank(s, -.085f, .455f), Bank(s, -.085f, .235f) });
            Prism(core, d.era < 2 ? "alu" : "cast", f0 - .004f * k, f1 + .004f * k, Outline(s, HeadLine)); Prism(core, cover, f0 - .010f * k, f1 + .010f * k, Outline(s, CoverLine));
            for (int i = 0; i < d.per; i++)
            {
                float x = i * gap; Frame plate = Along(s, x, .086f, .36f); core.Bar("steel", new Frame { at = plate.at, across = plate.ahead, away = plate.away, ahead = plate.across * -1 }, .034f * k, .012f * k, 12, .003f); core.Bar("brass", new Frame { at = plate.at, across = plate.ahead, away = plate.away, ahead = plate.across }, .010f * k, .020f * k, 6, .002f);
                foreach (int o in new[] { -1, 1 }) { core.Box("cast", Along(s, x - gap / 2, o * .088f, .35f), .016f * k, .20f * k, .018f * k, .003f); core.Bar("brass", Along(s, x - gap * .25f, o * .088f, .583f).Standing(), .008f * k, .020f * k, 6, .001f); core.Bar("brass", Along(s, x + gap * .25f, o * .088f, .583f).Standing(), .008f * k, .020f * k, 6, .001f); }
                core.Box(cover, Along(s, x, 0, .602f), .10f * k, .012f * k, .035f * k, .003f);
            }
            core.Bar("black", Along(s, f0 - .03f * k, 0, .53f), .055f * k, .05f * k, 14, .008f * k); core.Bar("alu", Along(s, f1 + .025f * k, 0, .52f), .060f * k, .05f * k, 14, .008f * k);      // drives of the camshafts
        }

        // cylinders that stand alone: steel water jackets with the camshaft in a tube above them, or cooling fins with rockers
        void Singles(int s, string cover)
        {
            for (int i = 0; i < d.per; i++)
            {
                float x = i * gap; Frame f = Along(s, x, 0, 0);
                if (d.liquid == 1)
                {
                    cylinders.Ribbed(f, new[] { .235f * k, .062f * k, .275f * k, .062f * k, .285f * k, .073f * k, .49f * k, .073f * k, .515f * k, .060f * k, .517f * k, 0 }, 392, 500, 14, 1, 2);
                    foreach (int o in new[] { -1, 1 }) { core.Pipe("steel", .017f * k, 7, 1, new List<Vector3> { To(x, Bank(s, o * .045f, .48f)), To(x, Bank(s, o * .050f, .555f)) }); core.Pipe("copper", .006f * k, 5, 1, new List<Vector3> { To(x - .03f * k, Bank(s, o * .074f, .45f)), To(x - .05f * k, Bank(s, o * .10f, .40f)), To(x - .05f * k, Bank(s, .105f, .34f)) }); }
                    core.Box(cover, Along(s, x, 0, .575f), .125f * k, .040f * k, .060f * k, .010f);
                }
                else
                {
                    cylinders.Ribbed(f, new[] { .235f * k, .066f * k, .43f * k, .066f * k }, 0, 128, 12); cylinders.Ribbed(f, new[] { .43f * k, .066f * k, .435f * k, .078f * k, .54f * k, .078f * k, .57f * k, .060f * k, .575f * k, 0 }, 128, 256, 12, 1.05f);
                    foreach (int o in new[] { -1, 1 }) { cylinders.Rocker(Along(s, x, 0, .575f), o * .046f * k, .044f * k, .060f * k, .105f * k); core.Pipe("black", .010f * k, 6, 1, new List<Vector3> { To(x - .055f * k, Bank(s, .070f, .24f)), To(x - .055f * k + o * .012f * k, Bank(s, .070f, .56f)) }); }
                    core.Pipe("copper", .0065f * k, 4, 1, new List<Vector3> { To(x, Bank(s, .10f, .27f)), To(x + .02f * k, Bank(s, .095f, .42f)), To(x + .02f * k, Bank(s, .060f, .50f)) });
                }
            }
            if (d.liquid == 1)
            {
                core.Pipe(cover, .030f * k, 12, 1, new List<Vector3> { To(BlockFront + .01f * k, Bank(s, 0, .580f)), To(BlockRear, Bank(s, 0, .580f)) }); core.Pipe("alu", .022f * k, 9, 1, new List<Vector3> { To(BlockRear + .02f * k, Bank(s, 0, .58f)), To(BlockRear + .02f * k, Bank(s, 0, .22f)) });
                core.Bar("alu", Along(s, BlockRear + .01f * k, 0, .58f), .045f * k, .06f * k, 12, .006f); core.Pipe("copper", .018f * k, 8, 1, new List<Vector3> { To(BlockFront + .02f * k, Bank(s, -.078f, .46f)), To(BlockRear - .02f * k, Bank(s, -.078f, .46f)) });
            }
            else if (d.cover < 2) core.Box("alu", Along(s, last / 2, -.090f, .43f), .006f * k, .23f * k, last + gap, .002f);        // sheet that leads the air through the fins
        }

        // from the propeller to the crankcase: the shaft, the reduction gear in its housing, small things on it
        void VNose(string cast)
        {
            float f0 = BlockFront, s = hubSize, up = crank; Frame low = Line(0, 0, up);
            core.Lathe("steel", new[] { gear - .14f * s, 0, gear - .14f * s, .060f * s, gear + .05f * k, .060f * s }, 16);
            float x0 = Mathf.Max(gear, -.49f * k);
            if (d.gearup < .04f && d.era < 2)                               // no gear: the crankshaft comes straight out of a pointed case
                core.Lathe(cast, new[] { x0 - .001f, .06f * k, x0, .085f * k, x0 + .06f * k, .095f * k, f0 - .16f * k, .125f * k, f0 - .06f * k, .19f * k, f0 + .01f * k, .205f * k }, 28, low);
            else
            {
                core.Lathe(cast, new[] { x0 - .001f, .06f * k, x0, .105f * k, x0 + .04f * k, .125f * k, x0 + .06f * k, .165f * k, x0 + .10f * k, .195f * k, f0 - .06f * k, .205f * k, f0 + .01f * k, .205f * k }, 32);
                core.Lathe(cast, new[] { f0 - .20f * k, 0, f0 - .199f * k, .13f * k, f0 - .17f * k, .175f * k, f0 - .10f * k, .195f * k, f0 + .01f * k, .205f * k }, 32, low);
                core.Bolts("brass", x0 + .085f * k, .180f * k, 16, .010f * k); core.Bolts("iron", x0 + .012f * k, .092f * k, 10, .008f * k);
            }
            core.Bar("cast", Line(f0 - .10f * k, .14f * k, up - Up * .19f * k), .045f * k, .12f * k, 12); core.Bar("black", Line(f0 - .12f * k, -.14f * k, up - Up * .18f * k), .038f * k, .11f * k, 12);        // governor and pump
            if (d.liquid == 1 && !Separate) foreach (int o in new[] { 1, -1 }) core.Pipe("iron", .024f * k, 8, 2, new List<Vector3> { To(f0 + .02f * k, Bank(o, -.05f, .50f)), To(f0 - .05f * k, Bank(o, -.05f, .48f)), To(f0 - .07f * k, Low(o * .04f, .36f)) });
            if (gear < -.50f * k) core.Lathe(cast, new[] { gear, .058f * k, gear, .115f * k, gear + .03f * k, .125f * k, x0 + .05f * k, .135f * k }, 28);
        }

        // superchargers behind the crankcase, the carburettor, magnetos, pumps
        void VBack(string cast)
        {
            float x = BlockRear, up = crank + Up * .06f * k; Frame at = Line(0, 0, up);
            core.Lathe(cast, new[] { x, .20f * k, x + .05f * k, .19f * k, x + .06f * k, .16f * k, x + .061f * k, 0 }, 28, at); x += .05f * k;
            for (int i = 0; i < d.sup; i++)
            {
                float r = (i == 0 ? .275f : .245f) * k, w = .17f * k;
                core.Lathe("cast", new[] { x, r * .62f, x + .03f * k, r * .92f, x + .05f * k, r * .97f, x + .055f * k, r * 1.05f, x + .080f * k, r * 1.05f, x + .085f * k, r * .97f, x + w - .02f * k, r * .90f, x + w, r * .62f, x + w + .001f, 0 }, 32, at);
                for (int b = 0; b < 20; b++) { float q = 2 * Mathf.PI * b / 20; core.Bar("iron", Line(x + .052f * k, r * 1.01f * Mathf.Cos(q), up + r * 1.01f * Mathf.Sin(q)), .008f * k, .012f * k, 6, .001f); }
                x += w + .01f * k;
            }
            float back = x, mid = .37f;
            // squeezed air goes up into the V; it comes in through the carburettor on the engine's far side
            if (d.sup > 0)
            {
                core.Pipe("alu", .058f * k, 12, 3, new List<Vector3> { To(BlockRear + .13f * k, Low(.12f, .16f)), To(BlockRear + .13f * k, Low(.06f, mid)), To(BlockRear - .02f * k, Low(0, mid)) });
                core.Pipe("cast", .070f * k, 12, 3, new List<Vector3> { To(back - .02f * k, Low(0, .06f)), To(back + .08f * k, Low(0, .03f)), To(back + .08f * k, Low(0, -.17f)) }); core.Box("cast", Line(back + .07f * k, 0, crank - Up * .23f * k), .19f * k, .13f * k, .17f * k, .015f);
                if (d.sup == 2) { core.Box("cast", Line(BlockRear + .12f * k, 0, crank + Up * .47f * k), .24f * k, .13f * k, .20f * k, .02f); for (int i = -3; i <= 3; i++) core.Box("dark", Line(BlockRear + .12f * k + i * .024f * k, 0, crank + Up * .47f * k), .245f * k, .10f * k, .006f, .001f); }      // cooler between stages and cylinders
            }
            else core.Box("cast", Line(last / 2, 0, crank + Up * .46f * k), .11f * k, .10f * k, .16f * k, .015f);
            foreach (int o in new[] { 1, -1 })
            {
                core.Bar("black", Line(BlockRear + .05f * k, o * .215f * k, crank + Up * .20f * k), .052f * k, .13f * k, 14); core.Bar("black", Line(BlockRear - .03f * k, o * .225f * k, crank + Up * .20f * k), .036f * k, .06f * k, 12);        // magnetos
                if (d.liquid == 1) core.Pipe("iron", .024f * k, 8, 3, new List<Vector3> { To(BlockRear + .02f * k, Low(o * .07f, -.20f)), To(BlockRear - .10f * k, Low(o * .19f, -.16f)), To(BlockRear - .16f * k, Low(o * .225f, .08f)), To(BlockRear - .18f * k, Bank(o, .080f, .27f)) });
            }
            if (d.liquid == 1) core.Bar("cast", Line(BlockRear + .03f * k, 0, crank - Up * .21f * k), .065f * k, .10f * k, 14);
            core.Bar("blue", Line(last * .28f, .255f * k, crank - Up * .04f * k), .055f * k, .22f * k, 14); core.Bar("steel", Line(last * .28f + .13f * k, .255f * k, crank - Up * .04f * k), .046f * k, .05f * k, 12); core.Bar("steel", Line(last * .75f, -.255f * k, crank - Up * .04f * k), .040f * k, .16f * k, 12);
            core.Pipe("brass", .009f * k, 6, 2, new List<Vector3> { To(last * .75f, Low(-.25f, -.12f)), To(last * .5f, Low(-.22f, -.17f)), To(BlockFront, Low(-.16f, -.18f)) });
        }

        // ---- exhausts

        /// <summary>A flat pipe through places given as x, distance out, turn; half its height and half its thickness at each.</summary>
        void Stub(MeshKit m, Func<float, float, float, Vector3> put, float[][] way)
        {
            const int M = 10; var rows = new List<Vector3[]>();
            for (int i = 0; i < way.Length; i++)
            {
                float[] a = way[Mathf.Max(0, i - 1)], b = way[Mathf.Min(way.Length - 1, i + 1)], c = way[i]; float dx = b[0] - a[0], dr = b[1] - a[1], l = Mathf.Sqrt(dx * dx + dr * dr), nx = -dr / l, nr = dx / l; var p = new Vector3[M];
                for (int j = 0; j < M; j++) { float w = 2 * Mathf.PI * (j + .5f) / M, high = c[3] * Oval(Mathf.Cos(w), 2.8f), thick = c[4] * Oval(Mathf.Sin(w), 2.8f) * (turned ? -1 : 1); p[j] = put(c[0] + nx * thick, c[1] + nr * thick, c[2] + high); }
                rows.Add(p);
            }
            Loops(m, "iron", rows, true, 0, 0, 1);
            // sooty inside
            Vector3[] e = rows[rows.Count - 1]; Vector3 o = Vector3.zero, back = Vector3.zero; foreach (Vector3 p in e) o += p / M; foreach (Vector3 p in rows[rows.Count - 2]) back += p / M; Vector3 to = (o - back).normalized;
            var inner = e.Select(p => o + (p - o) * .84f - to * .012f * k).ToArray(); for (int j = 0; j < M; j++) { int n = (j + 1) % M; Quad(m, "iron", to, e[j], inner[j], inner[n], e[n], 0, 1, 0, 1); }
            var face = (Vector3[])inner.Clone(); if (Vector3.Dot(Vector3.Cross(face[1] - face[0], face[4] - face[0]), to) < 0) Array.Reverse(face); m.Face(face, face.Select(p => MeshKit.Color("black", .4f, .4f)).ToArray());
        }

        /// <summary>The exhausts of one bank. Without a cowling they start at the ports, else at the skin.</summary>
        void Exhausts(int s)
        {
            bool open = bare || d.cover == 1; Vector2 port = Bank(s, HeadWide, Port); float a = Angle(port), flow = turned ? -1 : 1, r0 = port.magnitude, near = Body(a);
            // out, metres from the skin; up, metres round the engine, away from the crankshaft
            MeshKit m = open ? core : cowl; float turn = Mathf.Rad2Deg / (open ? near : RC) * s * Up;
            Func<float, float, float, Vector3> put = (x, o, u) => MeshKit.At(x, open ? (o < 0 ? Mathf.Lerp(near, r0 - .01f, Mathf.Min(1, -o / (.05f * k))) : near + o) : Along(skin, x) + o, a + u * turn);
            float high = .036f * k, thick = .024f * k; bool turbo = d.turbo > 0;
            if (turbo || d.stacks == 2)                                     // one pipe that gathers all of them
            {
                float x0 = turned ? last + gap * .4f : -gap * .4f, x1 = turned ? -gap * .4f : last + gap * .4f, end = turbo ? this.turbo : turned ? BlockFront - .10f * k : Mathf.Min(joint - .04f, FlapStart + .75f * k * Mathf.Max(.2f, (joint - FlapStart) / k)), big = .046f * k;
                if (!turbo || open)
                {
                    for (int i = 0; i < d.per; i++) Stub(m, put, new[] { new[] { i * gap, -.05f * k, 0, high, thick }, new[] { i * gap + flow * .010f * k, .01f * k, 0, high, thick }, new[] { i * gap + flow * .045f * k, .035f * k, 0, high * .9f, thick } });
                    Stub(m, put, new[] { new[] { x0, .030f * k, 0, big * .55f, big * .5f }, new[] { x0 + flow * .04f * k, .042f * k, 0, big * .85f, big * .8f }, new[] { (x0 + x1) / 2, .046f * k, 0, big, big }, new[] { x1, .046f * k, 0, big, big }, new[] { turbo ? x1 + .12f * k : Mathf.Lerp(x1, end, .6f), .046f * k, 0, big, big }, new[] { turbo ? x1 + .2f * k : end, .050f * k, 0, big, big } });
                }
                return;
            }
            for (int i = 0; i < d.per; i++)
            {
                float x = i * gap;
                if (d.stacks == 1)                                          // two cylinders share one
                {
                    if (i % 2 == 1) continue; bool alone = i == d.per - 1; float c = alone ? x : x + gap / 2, w = alone ? 1 : 1.25f;
                    if (!alone) foreach (int o in new[] { 0, 1 }) Stub(m, put, new[] { new[] { x + o * gap, -.05f * k, 0, high * .8f, thick * .9f }, new[] { x + o * gap, .008f * k, 0, high * .8f, thick * .9f }, new[] { Mathf.Lerp(x + o * gap, c + flow * .03f * k, .7f), .030f * k, 0, high * .8f, thick } });
                    Stub(m, put, new[] { new[] { c - flow * .02f * k, alone ? -.05f * k : .010f * k, 0, high * w, thick }, new[] { c + flow * .03f * k, .030f * k, 0, high * w, thick * 1.1f }, new[] { c + flow * .10f * k, .052f * k, -.004f * k, high * w * 1.05f, thick }, new[] { c + flow * .17f * k, .062f * k, -.008f * k, high * w * 1.1f, thick * .9f } });
                }
                else if (d.stacks == 3)                                     // fishtails: narrow and tall at the end
                    Stub(m, put, new[] { new[] { x, -.05f * k, 0, high * .9f, thick }, new[] { x + flow * .012f * k, .006f * k, 0, high * .9f, thick }, new[] { x + flow * .050f * k, .044f * k, .004f * k, high * 1.15f, thick * .75f }, new[] { x + flow * .110f * k, .080f * k, .010f * k, high * 1.75f, thick * .42f } });
                else Stub(m, put, new[] { new[] { x, -.05f * k, 0, high * .9f, thick }, new[] { x + flow * .010f * k, .004f * k, 0, high * .95f, thick }, new[] { x + flow * .045f * k, .032f * k, 0, high, thick * 1.05f }, new[] { x + flow * .115f * k, .050f * k, -.004f * k, high, thick } });
            }
        }

        // the frame that carries the engine: a beam under each side, struts to four feet
        List<Vector2> Feet()
        {
            var feet = new List<Vector2>(); foreach (int s in new[] { 1, -1 }) foreach (float u in new[] { .62f, -.62f }) { var p = new Vector2(s * .78f, u) * Mathf.Min(end, .47f * k + .03f); p.y += jointUp; if (fit != null) p = p.normalized * Mathf.Max(.10f, fit.At(Aimed(Angle(p))) - .075f * k - .01f); feet.Add(p); }
            return feet;
        }

        void VMount()
        {
            float rod = .021f * Mathf.Lerp(.7f, 1, k), beam = crank - Up * .03f * k, to = joint - .02f; List<Vector2> feet = Feet();
            for (int i = 0; i < 2; i++)
            {
                int s = i == 0 ? 1 : -1; Vector2 near = feet[2 * i + (beam > jointUp ? 0 : 1)], far = feet[2 * i + (beam > jointUp ? 1 : 0)]; Vector3 a = new Vector3(s * .262f * k, beam, -BlockFront - .06f * k), b = new Vector3(s * .272f * k, beam, -BlockRear), c = new Vector3(s * .30f * k, beam, -(BlockRear + .12f * k));
                mount.Pipe("iron", rod * 1.1f, 8, 2, new List<Vector3> { a, b, c, To(to, near) }); mount.Pipe("iron", rod, 8, 1, new List<Vector3> { b, To(to, far) }); mount.Pipe("iron", rod * .7f, 6, 1, new List<Vector3> { To(to - .02f, near), To(to - .02f, far) });
                foreach (float x in new[] { BlockFront + .10f * k, BlockRear - .10f * k }) mount.Box("iron", Line(x, s * .245f * k, beam), .06f * k, .07f * k, .09f * k, .008f);
            }
            foreach (Vector2 p in feet) mount.Box("iron", Line(joint - .025f, p.x, p.y), .10f * k, .10f * k, .05f, .008f);
            foreach (int u in new[] { 0, 1 }) mount.Pipe("iron", rod * .7f, 6, 1, new List<Vector3> { To(to - .02f, feet[u]), To(to - .02f, feet[2 + u]) });
        }

        // ---- the cowling

        void VCowling()
        {
            float lip = Lip, mouth = Mouth, roll = (Fuse ? .010f : .030f) * k, full = skin[18], back = joint; const int around = 64; string edge = EngineDesign.Looks[d.lip]; Func<float, float> under = x => Along(skin, x); bool half = d.cover == 1;
            int cut = d.lip == 0 ? 0 : 5; var nose = new List<float>();
            if (!Snug && !Fuse) nose.AddRange(new[] { lip + .058f * k, mouth - roll * 1.05f, lip + .018f * k, mouth - roll * .75f, lip + .002f * k, mouth - roll * .30f }); else nose.AddRange(new[] { lip - .0010f, mouth - .012f, lip - .0005f, mouth - .006f });     // not behind the lip: a blunt nose widens there at once
            nose.AddRange(skin.Take(2 * cut + 2));
            if (Snug) cowl.Lathe(d.spin > 0 ? "dark" : cut > 0 ? edge : "paint", new[] { lip - .0010f, .05f * hubSize, lip - .0011f, mouth - .011f }, around);
            if (cut > 0) cowl.Lathe(edge, nose.ToArray(), around);
            // the part ahead of the cylinders goes all the way round, whatever the rest does
            var front = new List<float>(); if (cut == 0) { front.AddRange(nose); front.AddRange(skin.Skip(2).Take(18)); } else front.AddRange(skin.Skip(2 * cut).Take(20 - 2 * cut));
            cowl.Lathe("paint", front.ToArray(), around, null, 0, .30f);
            float from = Mathf.Max(full, BlockFront - .03f * k), stop = FlapStart; if (from > full + .02f) cowl.Lathe("paint", new[] { full, RC, from, RC }, around, null, .30f, .36f);
            if (!Snug) { float mid = (full + lip) / 2; cowl.Lathe("dark", new[] { from, RC - .008f, mid + .02f, under(mid) - .016f, lip + .058f * k, mouth - roll * 1.05f }, around); }
            if (half)
            {
                // the cylinders stand free: skin on the crankcase's side only, up to just past the lowest edge of the blocks
                float edgeAngle = Angle(Bank(1, .115f, .30f)); float a0 = Up > 0 ? 180 - edgeAngle : edgeAngle, a1 = Up > 0 ? 360 + edgeAngle : 180 - edgeAngle;
                var path = new[] { from, RC, stop, RC }; cowl.Strip("paint", path, a0, a1, 36, false, .36f, .95f); cowl.Strip("dark", path, a0, a1, 36, true, 0, 1, .008f);
                foreach (float a in new[] { a0, a1 }) cowl.Pipe("steel", .010f * k, 6, 1, S(from, RC - .002f, a), S(stop, RC - .002f, a));
                cowl.Lathe("steel", new[] { from, RC, from + .001f, RC - .05f * k }, around);
            }
            else
            {
                cowl.Lathe("paint", new[] { from, RC, (from + stop) / 2, RC, stop, RC }, around, null, .36f, .68f);
                var rest = new List<float>(); const int rings = 10; for (int i = 0; i <= rings; i++) { float x = Mathf.Lerp(stop, back, (float)i / rings); rest.Add(x); rest.Add(i == rings ? end : under(x)); }
                cowl.Lathe("paint", rest.ToArray(), around, null, .68f, 1, .3f);
                if (Fuse) cowl.Lathe("dark", new[] { lip + .02f, .10f * hubSize, lip + .019f, mouth - roll }, around);
                if (Nacelle) NacelleTail(); else cowl.Lathe("steel", new[] { joint, end, joint + .001f, 0 }, around);
                if (Gills) { if (d.cool == "ring" && Lip < -.44f * k && !turned) VGills(-.36f * k, -.16f * k); else VGills(stop + .02f * k, Mathf.Min(stop + .20f * k, joint - .03f)); }
                if (d.cool == "flat" || d.liquid == 0 && d.cool != "flaps") foreach (int s in new[] { 1, -1 }) Louvers(s, 7 + d.per);
                // the slot that the exhausts come out of
                if (d.turbo == 0) foreach (int s in new[] { 1, -1 })
                    {
                        float a = PortAngle(s), w = .050f * k * Mathf.Rad2Deg / RC, x0 = -gap * .5f, x1 = last + gap * .5f + .02f * k; var row = new List<float> { x0, RC + .0025f, x1, RC + .0025f };
                        cowl.Strip("black", row.ToArray(), a - w, a + w, 4); foreach (int o in new[] { -1, 1 }) cowl.Pipe("iron", .007f * k, 5, 1, S(x0, RC + .002f, a + o * w), S(x1, RC + .002f, a + o * w)); foreach (float x in new[] { x0, x1 }) cowl.Pipe("iron", .007f * k, 5, 1, S(x, RC + .002f, a - w), S(x, RC + .002f, a), S(x, RC + .002f, a + w));
                        Exhausts(s);
                    }
                if (d.bumps == 1) foreach (int s in new[] { 1, -1 }) Bump(BlockFront - .16f * k, Mathf.Min(BlockRear + .28f * k, joint - .05f), Mathf.LerpAngle(CoverAngle(s), PortAngle(s), -.10f), .085f * k, .075f * k, under, .31f, .045f);
            }
            if (d.scoop > 0)
            {
                float big = d.scoopsize; var at = new List<float>(); if (d.scoop == 1 || d.scoop == 3) at.Add(90); if ((d.scoop == 2 || d.scoop == 3) && !Liquid("chin") && !Liquid("pod")) at.Add(270); if (d.scoop == 4 && !Liquid("sides")) { at.Add(SideAngle); at.Add(180 - SideAngle); }
                if (half) at.RemoveAll(a => a == (Up > 0 ? 90 : 270));
                float long_ = (.55f + .45f * big) * k, x1 = half ? stop : Mathf.Lerp(stop, joint, .55f), x0 = Mathf.Max(full, x1 - long_); foreach (float a in at) Scoop(a, .11f * k * Mathf.Sqrt(big), .075f * k * big, turned ? x1 : x0, turned ? x0 : x1, under);
            }
        }

        // flaps all the way round, but not where a pipe or a scoop is
        void VGills(float x0, float x1)
        {
            int each = Mathf.Clamp(Mathf.RoundToInt(2 * Mathf.PI * RC / (.16f * k)), 12, 26); float open = (d.liquid == 1 ? .085f * d.radflap : .045f) * k, part = 360f / each; Func<float, float> under = x => Along(skin, x);
            for (int i = 0; i < each; i++)
            {
                float a0 = i * part + .7f, a1 = (i + 1) * part - .7f, q0 = under(x0) + .009f, q1 = under(x1) + .011f, t = .007f; if (turned) q0 += open; else q1 += open;
                cowl.Strip("paint", new[] { x0, q0, x1, q1 }, a0, a1, 5, false, .72f, .98f); cowl.Strip("dark", new[] { x0, q0 - t, x1, q1 - t }, a0, a1, 5, true); if (turned) cowl.Strip("iron", new[] { x0 - .0001f, q0 - t, x0, q0 }, a0, a1, 5); else cowl.Strip("iron", new[] { x1, q1, x1 + .0001f, q1 - t }, a0, a1, 5);
            }
            float dark = turned ? x0 : x1; cowl.Lathe("dark", new[] { x0 + .01f, under(x0 + .01f) + .001f, x1 + (turned ? 0 : .012f * k), under(x1) + .001f }, 64); cowl.Lathe("dark", new[] { dark - .002f, under(dark) + .0015f, dark + .010f * k, under(dark) + .0015f }, 64);
        }

        // slits for the warm air, low on the sides: pressed outwards, open behind
        void Louvers(int s, int count)
        {
            float a = Up > 0 ? s > 0 ? -28 : 208 : s > 0 ? 30 : 150, half = .095f * k * Mathf.Rad2Deg / RC, x0 = -.02f * k, step = Mathf.Min(.085f * k, (last + .06f * k) / count), high = .016f * k, wide = step * .62f, g = turned ? -1 : 1;
            for (int i = 0; i < count; i++)
            {
                float x = x0 + i * step, b = x + wide; if (turned) { float t = x; x = b; b = t; }
                Vector3 p0 = MeshKit.At(x, RC, a - half), p1 = MeshKit.At(x, RC, a + half), q0 = MeshKit.At(b, RC + high, a - half * .92f), q1 = MeshKit.At(b, RC + high, a + half * .92f), r0 = MeshKit.At(b, RC, a - half), r1 = MeshKit.At(b, RC, a + half); Vector3 away = MeshKit.On(0, 1, a).away;
                Quad(cowl, "paint", away, p0, q0, q1, p1, .1f, .12f, .4f, .45f); Quad(cowl, "black", new Vector3(0, 0, -g), q0, r0, r1, q1, 0, 1, 0, 1);
                foreach (int o in new[] { 0, 1 }) { Vector3 e0 = o == 0 ? p0 : p1, e1 = o == 0 ? q0 : q1, e2 = o == 0 ? r0 : r1; var tri = new[] { e0, e1, e2 }; Vector3 outside = e1 - (o == 0 ? q1 : q0); if (Vector3.Dot(Vector3.Cross(tri[1] - tri[0], tri[2] - tri[0]), outside) < 0) Array.Reverse(tri); cowl.Face(tri, tri.Select(q => new Vector2(.1f, MeshKit.V("paint", .42f))).ToArray()); }
            }
        }

        // ---- collision shapes

        IEnumerable<PartMesh> VHulls()
        {
            if (d.cover < 2)
            {
                var kit = new MeshKit(); var rows = new List<Vector3[]>(); foreach (float x in new[] { BlockFront - .02f, FlapStart }) rows.Add(Enumerable.Range(0, 20).Select(i => MeshKit.At(x, Body(18 * i), 18 * i)).ToArray());
                Loops(kit, "steel", rows, true, 0, 0, 1); kit.Face(rows[0], new Vector2[20]); var e = (Vector3[])rows[1].Clone(); Array.Reverse(e); kit.Face(e, new Vector2[20]); yield return kit.Ready(joint, turned, 1);
                kit = new MeshKit(); Vector2[] f = Feet().ToArray(); var a = new[] { f[0], f[2], f[3], f[1] }; var ends = new List<Vector3[]> { a.Select(p => To(FlapStart, new Vector2(Mathf.Sign(p.x) * .26f * k, crank + (p.y > jointUp ? .2f : -.2f) * k))).ToArray(), a.Select(p => To(joint, p)).ToArray() };
                Loops(kit, "steel", ends, true, 0, 0, 1); kit.Face(ends[0], new Vector2[4]); e = (Vector3[])ends[1].Clone(); Array.Reverse(e); kit.Face(e, new Vector2[4]); yield return kit.Ready(joint, turned, 1);
            }
            else
            {
                yield return Hull(new[] { skin[0], skin[1], skin[6], skin[7], skin[12], skin[13], skin[18], RC, FlapStart, RC }, true); yield return Hull(new[] { FlapStart, RC, Mathf.Lerp(FlapStart, joint, .5f), (RC + end) / 2, joint, end }, true);
            }
        }
    }
}
