// The shapes of a designed tank: hull, turret or casemate with its gun, and one track, made while the game runs (MeshKit, ArmorBody). Metres; x to the right, y up, z ahead.
// The hull's middle is half way along it, at the joint between its upper and lower half. A turret's is on the hull's roof in the middle of its ring. A track's is its own middle.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>One plate as BDArmory's hits need it: which one it is, and where it lies.</summary>
    public struct PlatePlace { public string tag; public Vector3 n; public Vector3 mid; public float d, area; }

    public class HullModel { public PartMesh skin, metal; public List<Vector3[]> solids = new List<Vector3[]>(); public List<PlatePlace> plates = new List<PlatePlace>(); public Vector3 turret, trackLeft, trackRight; public float top, bottom; }

    public class TurretModelT
    {
        // body: turns with the turret, or stands still on a casemate; mantlet: tilts with the gun; barrel: tilts, and slides back at a shot
        public PartMesh skin, metal, mantletSkin, mantletMetal, barrelSkin, barrelMetal; public Vector3 pivot, muzzle; public Vector3[] solid, barrelSolid; public List<PlatePlace> plates = new List<PlatePlace>();
        public float least, most, yaw, slide;
    }

    public class TrackModel
    {
        public PartMesh[] belts; public PartMesh arms, wheelSkin, wheelMetal, driveSkin, driveMetal, idlerSkin, idlerMetal, roller; public Vector3[] solid;
        public List<float> armSwing = new List<float>(); public List<int> armWheel = new List<int>();      // for each vertex of the arms: its wheel or -1, and how much of that wheel's way it goes along
        public List<Vector3> wheels = new List<Vector3>(), rollers = new List<Vector3>(); public Vector3 drive, idler; public float wheelRadius, driveRadius, idlerRadius, rollerRadius, pitch, rest, first, last, sag; public int links;
    }

    public static class TankBuilder
    {
        const float Deg = Mathf.Deg2Rad;
        static float Tn(double a) { return Mathf.Tan((float)a * Deg); }
        static float F(double x) { return (float)x; }
        static Vector3 V(float x, float y, float z) { return new Vector3(x, y, z); }
        static readonly Frame World = new Frame { across = Vector3.right, away = Vector3.up, ahead = Vector3.forward };
        static Frame At(Vector3 p) { Frame f = World; f.at = p; return f; }
        static Frame Facing(Vector3 p, Vector3 ahead, Vector3 up) { ahead = ahead.normalized; up = (up - ahead * Vector3.Dot(up, ahead)).normalized; return new Frame { at = p, ahead = ahead, away = up, across = Vector3.Cross(up, ahead) }; }

        // a painted block with cut edges, in a frame of its own
        static void Block(MeshKit kit, Frame f, float w, float h, float l, float cut = .012f)
        {
            ArmorBody b = ArmorBody.Block(V(-w / 2, -h / 2, -l / 2), V(w / 2, h / 2, l / 2)); cut = Mathf.Min(cut, .3f * Mathf.Min(w, Mathf.Min(h, l))); if (cut > .002f) b.Round((p, q) => cut * 2.4f, 1);
            foreach (ArmorBody.Plate q in b.plates) { List<Vector3> p = b.Face(q); if (p.Count > 2) kit.Paint(1, p.Select(v => f.On(v)).ToArray()); }
        }
        static void Draw(MeshKit kit, ArmorBody b) { b.Draw(kit); }

        // the two joints that look different so far: castings are rounded, plates are not
        static bool Cast(string joint) { return joint == "cast"; }

        // ---- the hull

        static ArmorBody Half(TankDesign d, bool upper, float wide, double lean, float front, float rear, bool nose)
        {
            float half = F(d.len) / 2, h = upper ? F(d.hu) : F(d.hl), slope = F(upper ? d.hsl : d.lsl) * Deg, s = upper ? 1 : -1, a = F(lean) * Deg, r = upper ? .12f : .2f; var b = new ArmorBody();
            if (nose) foreach (float p in d.nose == "pike" ? new[] { F(d.pk) * Deg, -F(d.pk) * Deg } : new[] { 0f }) b.Add(upper ? "hf" : "hn", V(Mathf.Sin(p) * Mathf.Cos(slope), s * Mathf.Sin(slope), Mathf.Cos(p) * Mathf.Cos(slope)), V(0, 0, half));
            else b.Add(upper ? "hs" : "hd", Vector3.forward, V(0, 0, front));
            foreach (int q in new[] { 1, -1 }) b.Add(upper ? "hs" : "hd", V(q * Mathf.Cos(a), s * Mathf.Sin(a), 0), V(q * wide / 2, 0, 0));
            if (nose) b.Add("hr", V(0, s * r, -1), V(0, 0, -half)); else b.Add("hs", Vector3.back, V(0, 0, rear));
            b.Add(upper ? "ht" : "hb", V(0, s, 0), V(0, s * h, 0)).Add(upper ? "hb" : "ht", V(0, -s, 0), Vector3.zero, true, !upper); return b;
        }

        /// <summary>The hull's bodies without rounding: lower half, upper half, and a sponson that covers only the middle.</summary>
        public static List<ArmorBody> HullBodies(TankDesign d)
        {
            float L = F(d.len); bool mid = d.spon == "mid" && d.wu > d.wl + .02; var all = new List<ArmorBody> { Half(d, false, F(d.wl), 0, 0, 0, true), Half(d, true, F(mid ? d.wl : d.wu), mid ? 0 : d.sa, 0, 0, true) };
            if (mid) all.Add(Half(d, true, F(d.wu), d.sa, L * .3f, -L * .3f, false)); return all;
        }

        static void Note(List<PlatePlace> to, ArmorBody b, Func<Vector3, Vector3> turn) { foreach (ArmorBody.Plate q in b.plates) if (!q.hidden) { List<Vector3> p = b.Face(q); if (p.Count > 2) to.Add(new PlatePlace { tag = q.tag, n = turn(q.n), d = q.d, area = Area(p), mid = turn(p.Aggregate(Vector3.zero, (sum, v) => sum + v) / p.Count) }); } }
        static float Area(List<Vector3> p) { Vector3 sum = Vector3.zero; for (int i = 2; i < p.Count; i++) sum += Vector3.Cross(p[i - 1] - p[0], p[i] - p[0]); return sum.magnitude / 2; }
        /// <summary>From the drawing's axes to those of a KSP part whose nose is +y and whose roof is -z.</summary>
        public static Vector3 InPart(Vector3 v) { return new Vector3(v.x, v.z, -v.y); }

        public static HullModel Hull(TankDesign d)
        {
            var m = new HullModel(); MeshKit kit = new MeshKit(), iron = new MeshKit(); TankLayout l = d.Lay(); float L = F(d.len), half = L / 2, hu = F(d.hu), hl = F(d.hl), wl = F(d.wl) / 2, wu = F(d.wu) / 2, T = F(d.tw) / 100, roof = Mathf.Max(.15f, F(d.RoofWide) / 2); Func<double, float> ahead = cm => half - F(cm) / 100;
            List<ArmorBody> bodies = HullBodies(d);
            foreach (ArmorBody b in bodies) { m.solids.Add(b.Corners().Select(InPart).ToArray()); Note(m.plates, b, InPart); if (Cast(d.armk)) b.Round((p, q) => p.tag == "hr" || q.tag == "hr" ? .08f : Mathf.Min(.30f, .32f * Mathf.Min(hu, hl))); Draw(kit, b); }
            bool rear = d.eng != "front"; float deck0 = Mathf.Min(ahead(l.ex), half - F(l.run) / 100 - .05f), deck1 = Mathf.Max(ahead(l.ex + l.el), -half + hu * .12f + .08f), wide = Mathf.Min(roof * 1.5f, wl * 1.7f), long_ = deck0 - deck1;
            if (!d.Turret) { float a = ahead(l.x0), b = ahead(l.x1); if (deck1 < a && deck0 > b) { if (rear && d.eng == "rear") deck0 = b - .06f; else if (deck0 - a > b - deck1) deck1 = a + .06f; else deck0 = b - .06f; } long_ = deck0 - deck1; }
            else { float c = ahead(l.xc), R = F(d.ring) / 200 + .06f; if (deck0 > c - R && deck1 < c + R) { if ((deck0 + deck1) / 2 < c) deck0 = c - R; else deck1 = c + R; } long_ = deck0 - deck1; }
            if (long_ > .3f)
            {
                // the engine's deck: a raised panel, with a grille on both sides of a hatch
                float z = (deck0 + deck1) / 2, g = Mathf.Min(long_ * .72f, 1.3f), w = wide * .27f; Block(kit, At(V(0, hu + .006f, z)), wide, .028f, long_ * .94f, .008f); Block(kit, At(V(0, hu + .03f, z)), wide * .34f, .03f, g * .92f, .01f);
                foreach (int q in new[] { -1, 1 })
                {
                    iron.Box("black", At(V(q * wide * .335f, hu + .018f, z)), w, .012f, g, .002f); int n = Mathf.Clamp(Mathf.RoundToInt(g / .085f), 4, 16);
                    for (int i = 0; i < n; i++) { Frame f = Facing(V(q * wide * .335f, hu + .034f, z + g * ((i + .5f) / n - .5f)), V(0, .55f, 1), Vector3.up); Block(kit, f, w, .010f, g / n * .8f, 0); }
                    foreach (int e in new[] { -1, 1 }) { Block(kit, At(V(q * wide * .335f + e * w / 2, hu + .032f, z)), .022f, .036f, g + .03f, .004f); Block(kit, At(V(q * wide * .335f, hu + .032f, z + e * g / 2)), w, .036f, .022f, .004f); }
                }
            }
            // exhausts on the rear plate
            float big = Mathf.Lerp(.05f, .11f, Mathf.InverseLerp(60, 700, F(d.hp)));
            foreach (int q in new[] { -1, 1 })
            {
                Vector3 at = V(q * wl * .55f, hu * .30f, -half - big - .035f); var up = new Frame { at = at, across = Vector3.right, away = Vector3.back, ahead = Vector3.up }; float high = Mathf.Min(hu * .9f, .55f);
                iron.Bar("cast", up, big, high, 16, .02f); iron.Lathe("dark", new[] { -high / 2 - .10f, big * .38f, -high / 2, big * .38f }, 12, up); iron.Lathe("black", new[] { -high / 2 - .099f, 0, -high / 2 - .099f, big * .37f }, 12, up); foreach (float e in new[] { -.3f, .3f }) Block(kit, At(at + V(0, e * high, big * .55f)), big * 2.3f, .03f, big + .05f, .004f);
            }
            // the upper front plate: the driver's visor, or a hatch where it is steep, and the ball of a hull machine gun
            Seat driver = l.seats.FirstOrDefault(s => s.who == 'D'); float side = driver == null ? .4f : -F(driver.z) / 100; side = Mathf.Clamp(side, -roof + .28f, roof - .28f); if (Mathf.Abs(side) < .2f && d.HullMen > 1) side = -.4f; float pike = d.nose == "pike" ? F(d.pk) * Deg : 0;
            Func<float, float, Frame> on = (x, up) => { float p = x < 0 ? -pike : pike, s = F(d.hsl) * Deg; Vector3 n = V(Mathf.Sin(p) * Mathf.Cos(s), Mathf.Sin(s), Mathf.Cos(p) * Mathf.Cos(s)); float z = half - (n.x * x + n.y * up) / n.z; return Facing(V(x, up, z), n, Vector3.up); };
            float front = hu / Mathf.Cos(F(d.hsl) * Deg); Frame visor = on(side, hu * (d.hsl > 45 ? .56f : .60f));
            if (d.hsl > 45 && front > .6f) { Block(kit, visor, .56f, Mathf.Min(.62f, front * .62f), .055f, .02f); foreach (int q in new[] { -1, 1 }) { Frame f = visor; f.at = visor.On(q * .13f, front * .16f, .05f); Block(kit, f, .15f, .10f, .07f, .015f); iron.Box("black", At(Vector3.zero).Of(f, 0, 0, .031f), .11f, .035f, .012f, .002f); } }
            else { float h = Mathf.Min(.26f, hu * .55f); Block(kit, visor, .46f, h, .06f, .018f); Frame f = visor; f.at = visor.On(0, h * .12f, .03f); iron.Box("black", f, .26f, .028f, .012f, .002f); f.at = visor.On(0, h * .5f, .03f); Block(kit, f, .50f, .035f, .09f, .008f); }
            if (d.cM + d.cR > 0 && hu > .28f)
            {
                float x = -Mathf.Sign(side == 0 ? 1 : side) * Mathf.Min(roof - .24f, Mathf.Max(.36f, Mathf.Abs(side))); Frame f = on(x, hu * .5f); float R = Mathf.Min(.17f, hu * .3f); var ring = new List<float>(); for (int i = 0; i <= 8; i++) { float a = Mathf.PI / 2 * i / 8; ring.Add(-R * .78f * Mathf.Cos(a)); ring.Add(R * Mathf.Sin(a)); }
                kit.Lathe("paint", ring.ToArray(), 24, f); Frame level = Facing(f.On(0, 0, R * .55f), Vector3.forward, Vector3.up); iron.Lathe("steel", new[] { -.42f, 0, -.42f, .016f, -.12f, .016f, -.12f, .032f, 0, .032f }, 12, level);
            }
            // hatches of those who sit in front, where the roof is free
            float free = d.Turret ? ahead(l.xc) + F(d.ring) / 200 + .07f : ahead(l.x0) + .05f, edge = half - F(l.run) / 100 - (pike > 0 ? F(l.pk) / 100 : 0);
            if (d.hsl <= 45 && edge - free > .5f) foreach (float x in d.HullMen > 1 ? new[] { side, -side } : new[] { side }) { float z = Mathf.Min(edge - .30f, F(driver == null ? 0 : ahead(driver.x)) ), w = .5f; z = Mathf.Max(z, free + .25f); Block(kit, At(V(x, hu + .02f, z)), w, .035f, .42f, .01f); Block(kit, At(V(x, hu + .05f, z + .12f)), .2f, .05f, .09f, .01f); iron.Box("black", At(V(x, hu + .052f, z + .162f)), .15f, .03f, .012f, .002f); foreach (int q in new[] { -1, 1 }) iron.Bar("iron", Turned(V(x + q * .14f, hu + .038f, z - .215f)), .018f, .09f, 8, .004f); }
            // mudguards over the tracks, as far as the hull doesn't cover them
            float outer = wl + T + .02f, inner = Mathf.Min(wu, wl) - .01f; bool mid = d.spon == "mid" && d.wu > d.wl + .02; if (mid) wu = wl;
            foreach (int q in new[] { -1, 1 })
            {
                if (outer > wu + .03f) { ArmorBody f = ArmorBody.Block(V(q > 0 ? wu - .02f : -outer, .002f, -half + .10f), V(q > 0 ? outer : -wu + .02f, .020f, half - .02f)); Draw(kit, f); if (outer - wu > .16f) { Block(kit, At(V(q * (outer + wu) / 2, .11f, -half * .30f)), (outer - wu) * .8f, .17f, Mathf.Min(.8f, L * .16f), .012f); for (int i = 0; i < 5; i++) Block(kit, Facing(V(q * (wu + (outer - wu) * .3f), -.0f, half * (.8f - .38f * i)), V(0, 0, 1), V(q * -1, 1.2f, 0)), .012f, .001f + .14f, .02f, 0); } }
                // the flap in front, bent down round the track
                Frame bend = Facing(V(q * (inner + outer) / 2, -.075f, half + .055f), V(0, -.9f, 1), V(0, 1, .9f)); Block(kit, bend, outer - inner, .014f, .24f, .004f); Frame back = Facing(V(q * (inner + outer) / 2, -.085f, -half + .03f), V(0, .9f, 1), V(0, 1, -.9f)); Block(kit, back, outer - inner, .014f, .25f, .004f);
            }
            // a headlight, tow hooks
            float lampX = -Mathf.Sign(side == 0 ? 1 : side) * Mathf.Min(wu - .10f, wl + T * .4f); Frame lamp = d.hsl < 40 && outer > wu + .1f ? At(V(Mathf.Sign(lampX) * (wu + (outer - wu) * .5f), .15f, half - .22f)) : At(on(lampX * .92f, hu * .72f).On(0, .02f, .10f));
            iron.Lathe("steel", new[] { .10f, 0, .09f, .04f, .02f, .075f, -.03f, .08f, -.04f, .072f }, 20, lamp); iron.Lathe("white", new[] { -.045f, 0, -.03f, .072f }, 20, lamp); Block(kit, At(lamp.at + V(0, -.09f, .02f)), .03f, .10f, .03f, 0);
            foreach (int q in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { float low = -hl * .42f, z = e > 0 ? half - hl * .42f * Tn(d.lsl) / (pike > 0 ? Mathf.Cos(pike) : 1) - Mathf.Tan(pike) * wl * .6f : -half + hl * .084f; Block(kit, At(V(q * wl * .6f, low, z + e * .03f)), .035f, .14f, .16f, .01f); iron.Pipe("iron", .014f, 8, 3, new List<Vector3> { V(q * wl * .6f - .035f, low, z + e * .07f), V(q * wl * .6f - .035f, low - .13f, z + e * .10f), V(q * wl * .6f + .035f, low - .13f, z + e * .10f), V(q * wl * .6f + .035f, low, z + e * .07f) }); }
            Finish(kit, iron, out m.skin, out m.metal, 0, d.armk);
            m.turret = InPart(V(d.Turret ? -F(l.z) / 100 : 0, hu, ahead(l.xc))); float y = TrackMiddle(d); m.trackLeft = InPart(V(-wl, y, 0)); m.trackRight = InPart(V(wl, y, 0)); m.top = hu; m.bottom = -hl; return m;
        }

        static Frame Turned(Vector3 p) { return new Frame { at = p, across = Vector3.back, away = Vector3.up, ahead = Vector3.right }; }
        static Frame Of(this Frame a, Frame b, float x, float y, float z) { b.at = b.On(x, y, z); return b; }

        // smooth surfaces run on over the small angles between a casting's facets; flat plates keep their edges
        static void Finish(MeshKit kit, MeshKit iron, out PartMesh skin, out PartMesh metal, int turret, string joint)
        {
            PartMesh a = Made(kit, Cast(joint) ? 50 : 30), b = Made(iron, 38); skin = a.paint ?? new PartMesh(); metal = b; if (turret == 0) return; Upright(skin); Upright(metal);
        }
        // the kit gives a mirror image (its x runs to the left); here x is to the right, as for the collision shapes and joints
        static PartMesh Made(MeshKit kit, float sharp) { PartMesh m = kit.Ready(0, false, sharp); Mirror(m); if (m.paint != null) Mirror(m.paint); return m; }
        static void Mirror(PartMesh m) { for (int i = 0; i < m.vertices.Count; i++) { Vector3 v = m.vertices[i], n = m.normals[i]; m.vertices[i] = new Vector3(-v.x, v.y, v.z); m.normals[i] = new Vector3(-n.x, n.y, n.z); } for (int i = 0; i < m.triangles.Count; i += 3) { int t = m.triangles[i + 1]; m.triangles[i + 1] = m.triangles[i + 2]; m.triangles[i + 2] = t; } }
        // from a part's axes back to x right, y up, z ahead: the turret's objects hang under a transform that is turned that way
        static void Upright(PartMesh m) { for (int i = 0; i < m.vertices.Count; i++) { Vector3 v = m.vertices[i], n = m.normals[i]; m.vertices[i] = new Vector3(v.x, -v.z, v.y); m.normals[i] = new Vector3(n.x, -n.z, n.y); } }

        // ---- turret and casemate

        /// <summary>The body behind the plates, without rounding, seen from its place on the hull.</summary>
        public static ArmorBody Tower(TankDesign d)
        {
            var b = new ArmorBody(); float h = F(d.th);
            if (d.Turret)
            {
                const float Lift = .04f; float D = F(d.ring) / 100, tb = F(d.tb) / 100, w = D * .56f, a = D / 2 * F(d.tfw) / 100 * .96f, zf = D * .6f, zs = D * .12f, zr = -D * .42f, zb = -D * .56f - tb, fs = F(d.tfs) * Deg, ss = F(d.tss) * Deg; Vector3 o = V(0, Lift, 0); a = Mathf.Min(a, w * .98f);
                b.Add("tf", V(0, Mathf.Sin(fs), Mathf.Cos(fs)), o + V(0, 0, zf)); float cs = Mathf.Lerp(fs, ss, .6f);
                foreach (int q in new[] { 1, -1 })
                {
                    b.Add("ts", V(q * Mathf.Cos(ss), Mathf.Sin(ss), 0), o + V(q * w, 0, 0)); Vector3 cheek = V(q * (zf - zs), 0, w - a).normalized; b.Add("ts", cheek * Mathf.Cos(cs) + Vector3.up * Mathf.Sin(cs), o + V(q * w, 0, zs));
                    Vector3 rear = V(q * (zr - zb), 0, -(w - w * .66f)).normalized; b.Add("ts", rear * Mathf.Cos(ss * .7f) + Vector3.up * Mathf.Sin(ss * .7f), o + V(q * w, 0, zr));
                }
                b.Add("tr", V(0, .08f, -1), o + V(0, 0, zb)); if (tb > .05f) b.Add("tr", V(0, -tb, -h * .22f), o + V(0, 0, -D * .56f), true); return b.Add("tt", Vector3.up, o + V(0, h, 0)).Add("tb", Vector3.down, o, true);
            }
            TankLayout l = d.Lay(); float front = F(l.xc - (l.blend ? l.run : l.x0)) / 100, back = F(l.x1 - 2 - l.xc) / 100, r = Mathf.Max(.15f, F(d.RoofWide) / 2), slope = F(l.blend ? d.hsl : d.tfs) * Deg, lean = F(d.sa) * Deg;
            b.Add("tf", V(0, Mathf.Sin(slope), Mathf.Cos(slope)), V(0, 0, front)); foreach (int q in new[] { 1, -1 }) b.Add("ts", V(q * Mathf.Cos(lean), Mathf.Sin(lean), 0), V(q * r, 0, 0));
            return b.Add("tr", V(0, .12f, -1), V(0, 0, -back)).Add("tt", Vector3.up, V(0, h, 0)).Add("tb", Vector3.down, Vector3.zero, true, true);
        }

        public static TurretModelT Turret(TankDesign d)
        {
            var m = new TurretModelT(); MeshKit kit = new MeshKit(), iron = new MeshKit(), shield = new MeshKit(), shieldIron = new MeshKit(), tube = new MeshKit(), tubeIron = new MeshKit(); TankLayout l = d.Lay(); bool tur = d.Turret, cast = Cast(d.armt); float h = F(d.th), D = F(d.ring) / 100, c = F(d.cal) / 1000, lift = tur ? .04f : 0, rnd = F(d.rnd) / 100;
            ArmorBody b = Tower(d); m.solid = b.Corners().ToArray(); Note(m.plates, b, v => v); float wall = tur ? Mathf.Max(rnd * .50f * D, cast ? .16f : 0) : cast ? .14f : 0, crown = tur ? Mathf.Max(rnd * rnd * .42f * h, cast ? .10f : 0) : cast ? .10f : 0;
            if (wall > .02f) b.Round((p, q) => p.tag == "tr" && q.tag == "tr" ? 0 : Mathf.Abs(p.n.y) > .95f || Mathf.Abs(q.n.y) > .95f ? crown : wall, rnd > .3f ? 3 : 2);
            Draw(kit, b); if (tur) iron.Lathe("dark", new[] { -lift, D / 2 + .02f, 0f, D / 2 + .02f }, 40, new Frame { at = Vector3.zero, across = Vector3.right, away = Vector3.back, ahead = Vector3.up });
            // where the gun turns up and down: just behind the front plate
            float fs = tur ? F(d.tfs) : F(l.blend ? d.hsl : d.tfs), gy = lift + h * (tur ? .5f : l.blend ? .3f : .4f), zf = tur ? D * .6f : F(l.xc - (l.blend ? l.run : l.x0)) / 100, x = tur ? 0 : -F(l.z) / 100, face = zf - (gy - lift) * Tn(fs); m.pivot = V(x, gy, face - .04f);
            float room = Mathf.Min(h * .42f, .30f), tall = Mathf.Clamp(c * 1.7f + .09f, .10f, room), wide = tur ? Mathf.Clamp(D / 2 * F(d.tfw) / 100 * .80f, tall, Mathf.Max(tall, c * 3 + .24f)) : tall * 1.3f, reach;
            if (tur && !cast && rnd < .5f)
            {
                // a rolled drum across the front
                var f = new Frame { at = Vector3.zero, across = Vector3.back, away = Vector3.up, ahead = Vector3.right }; shield.Lathe("paint", new[] { -wide, 0, -wide, tall * .94f, -wide + .02f, tall, wide - .02f, tall, wide, tall * .94f, wide, 0 }, 28, f); reach = tall;
                shield.Lathe("paint", new[] { -tall - .10f, 0, -tall - .10f, c * .5f + c * .75f + .015f, -tall * .8f, c * 1.5f + .035f }, 24, World);
            }
            else if (tur)
            {
                // a cast shield, bowed in front
                var path = new List<float>(); float deep = tall * .55f + .05f; for (int i = 0; i <= 9; i++) { float a = Mathf.PI / 2 * i / 9; path.Add(-deep * Mathf.Cos(a) - .04f); path.Add(tall * Mathf.Sin(a)); } path.Add(.08f); path.Add(tall * .98f); Frame f = World; f.across *= Mathf.Min(1.7f, wide / tall); shield.Lathe("paint", path.ToArray(), 32, f); reach = deep + .04f;
                shield.Lathe("paint", new[] { -reach - .09f, 0, -reach - .09f, c * 1.15f + .012f, -reach * .75f, c * 1.6f + .03f }, 24, World);
            }
            else
            {
                // a casemate's cone, with a collar that stays on the front plate
                Frame f = Facing(V(x, gy, face + .015f), V(0, Mathf.Sin(fs * Deg), Mathf.Cos(fs * Deg)), Vector3.up); Block(kit, f, tall * 3.1f, tall * 2.5f, .07f, .03f); reach = tall * 1.9f + .06f; shield.Lathe("paint", new[] { -reach - .02f, 0, -reach - .02f, c * 1.15f + .01f, -reach, c * 1.3f + .02f, -reach * .55f, tall * .74f, -tall * .45f, tall * 1.02f, 0, tall * 1.12f, .06f, tall * 1.1f }, 30, World);
            }
            // the barrel: its length counts from the breech, 4 calibers of which are inside
            float length = Mathf.Max(F(d.cal * d.bar) / 1000 - c * 4, reach + c * 6 + .1f), r0 = c * 1.02f + .006f, r1 = c * .72f + .004f, from = reach + .05f, stepAt = Mathf.Lerp(from, length, .42f), end = length; if (d.brake == 1) end = length - c * 2.9f;
            tube.Lathe("paint", new[] { -end, r1, -end + .03f, r1 * 1.04f, -stepAt - .02f, r1 * 1.14f, -stepAt, r0 * .96f, -from + .02f, r0, .1f, r0 }, 24, World);
            if (d.brake == 1)
            {
                float R = c * 1.32f; tube.Lathe("paint", new[] { -length, c * .62f, -length, R * .86f, -length + c * .25f, R * .95f, -length + c * .95f, R * .95f, -length + c * 1.0f, c * .8f }, 24, World); tube.Lathe("paint", new[] { -length + c * 1.55f, c * .8f, -length + c * 1.6f, R, -length + c * 2.6f, R, -length + c * 3.0f, r1 }, 24, World);
                tubeIron.Lathe("black", new[] { -length + c * .9f, c * .82f, -length + c * 1.7f, c * .82f }, 20, World); foreach (int q in new[] { -1, 1 }) Block(tube, At(V(0, q * c * .92f, length - c * 1.3f)), c * 1.1f, c * .5f, c * 1.1f, 0);
            }
            else tube.Lathe("paint", new[] { -length, c * .52f, -length, r1 * 1.08f, -length + c * .5f, r1 * 1.1f, -length + c * .62f, r1 }, 24, World);
            tubeIron.Lathe("black", new[] { -length + c * 1.5f, 0, -length + c * 1.5f, c * .52f }, 16, World); Reverse(tubeIron, c, length); m.muzzle = V(0, 0, length); m.slide = Mathf.Min(F(d.Recoil) / 100, .9f);
            Top(d, kit, iron, b, lift + h, l);
            Finish(kit, iron, out m.skin, out m.metal, 1, cast || rnd > .3f ? "cast" : d.armt); Finish(shield, shieldIron, out m.mantletSkin, out m.mantletMetal, 1, "cast"); Finish(tube, tubeIron, out m.barrelSkin, out m.barrelMetal, 1, "welded");
            m.barrelSolid = ArmorBody.Block(V(-c, -c, reach * .5f), V(c, c, length)).Corners().ToArray();
            m.least = -d.AimsDown(d.dep); m.most = tur ? Mathf.Lerp(20, 32, Mathf.InverseLerp(.45f, .85f, h)) : 18; m.yaw = tur ? 360 : 2 * F(d.trv); return m;
        }

        // the bore's wall, seen from the muzzle
        static void Reverse(MeshKit iron, float c, float length) { iron.Lathe("dark", new[] { -length + c * 1.5f, c * .52f, -length + .001f, c * .52f }, 16, World); }

        // what stands on the roof: the commander's cupola, the loader's hatch, a periscope, hooks to lift it by
        static void Top(TankDesign d, MeshKit kit, MeshKit iron, ArmorBody body, float top, TankLayout l)
        {
            List<Vector3> roof = body.plates.Where(q => q.tag == "tt" && q.n.y > .999f).Select(q => body.Face(q)).OrderByDescending(p => p.Count).FirstOrDefault(); if (roof == null || roof.Count < 3) return; float left = roof.Min(p => p.x), right = roof.Max(p => p.x), back = roof.Min(p => p.z), front = roof.Max(p => p.z), wide = right - left, deep = front - back; Vector3 up = Vector3.up;
            if (d.roof != 1)
            {
                // open on top: a dark floor inside a rim
                iron.Box("black", At(V((left + right) / 2, top - .004f, (front + back) / 2)), wide * .72f, .012f, deep * .72f, .002f); foreach (int q in new[] { -1, 1 }) { Block(kit, At(V((left + right) / 2 + q * wide * .37f, top + .01f, (front + back) / 2)), .03f, .05f, deep * .76f, .006f); Block(kit, At(V((left + right) / 2, top + .01f, (front + back) / 2 + q * deep * .37f)), wide * .76f, .05f, .03f, .006f); }
                return;
            }
            float R = Mathf.Clamp(Mathf.Min(wide * .27f, deep * .26f), .17f, .31f); Func<float, float, bool> inside = (x, z) => { for (int i = 0; i < roof.Count; i++) { Vector3 a = roof[i], e = roof[(i + 1) % roof.Count] - a; if (Vector3.Cross(e, V(x, a.y, z) - a).y < -1e-4f) return false; } return true; };
            Func<float, float, float, bool> fits = (x, z, r) => Enumerable.Range(0, 12).All(i => inside(x + r * Mathf.Cos(i * Mathf.PI / 6), z + r * Mathf.Sin(i * Mathf.PI / 6))); Func<int, float, float, Vector3> spot = (q, r, z0) => { for (float z = z0; z > back; z -= .03f) for (float x = wide / 2; x > -.01f; x -= .03f) if (fits(q * x, z, r)) return V(q * x, top, z); return V(0, top, (front + back) / 2); };
            if (d.cC > 0)
            {
                Vector3 p = spot(-1, R * 1.05f, d.Turret ? Mathf.Lerp(back, front, .46f) : Mathf.Lerp(back, front, .50f)); var f = new Frame { at = p, across = Vector3.right, away = Vector3.back, ahead = up }; float h = d.Era < 2 ? .10f : .17f;
                kit.Lathe("paint", new[] { -h - .012f, 0f, -h - .010f, R * .74f, -h, R * .80f, -h, R * .93f, -h * .62f, R, .02f, R * 1.03f }, 28, f); int n = 7; for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * i / n; Vector3 o = V(Mathf.Sin(a), 0, Mathf.Cos(a)); Frame g = Facing(p + o * (R * 1.0f) + up * h * .55f, o, up); Block(kit, g, R * .42f, h * .42f, .05f, .008f); g.at = g.On(0, 0, .024f); iron.Box("black", g, R * .30f, h * .16f, .012f, .002f); }
                Block(kit, At(p + V(0, h + .022f, -R * .60f)), R * .5f, .03f, R * .22f, .005f); iron.Pipe("iron", .009f, 6, 2, new List<Vector3> { p + V(-.05f, h, R * .3f), p + V(-.05f, h + .05f, R * .3f), p + V(.05f, h + .05f, R * .3f), p + V(.05f, h, R * .3f) });
            }
            if (d.Men > 1 && wide > .8f)
            {
                Vector3 p = spot(1, R * .95f, Mathf.Lerp(back, front, .52f)); if (d.cC == 0 || p.x > .12f) { Block(kit, At(p + V(0, .018f, 0)), R * 1.7f, .034f, R * 1.45f, .012f); foreach (int q in new[] { -1, 1 }) iron.Bar("iron", Turned(p + V(q * R * .5f, .036f, -R * .74f)), .016f, .08f, 8, .004f); iron.Pipe("iron", .009f, 6, 2, new List<Vector3> { p + V(-.05f, .03f, R * .35f), p + V(-.05f, .08f, R * .35f), p + V(.05f, .08f, R * .35f), p + V(.05f, .03f, R * .35f) }); }
            }
            if (fits(wide * .20f, front - .22f, .09f)) { Vector3 p = V(wide * .20f, top, front - .22f); Block(kit, At(p + V(0, .035f, 0)), .12f, .07f, .12f, .012f); iron.Box("black", At(p + V(0, .045f, .058f)), .085f, .028f, .012f, .002f); }
            iron.Pipe("iron", .008f, 6, 2, new List<Vector3> { V(right * .55f, top - .02f, back + .12f), V(right * .55f, top + 1.15f, back + .12f) });
        }

        // ---- one track

        static float TrackMiddle(TankDesign d) { float ground = -F(d.ride) / 100 - F(d.hl), top = BeltTop(d); return ground + top / 2; }
        // how high the belt reaches above the ground: just under the sponson
        static float BeltTop(TankDesign d) { double low = d.ride + d.hl * 100; return F(Math.Min(low - 4, low * (d.wu <= d.wl + .02 ? .92 : 1) - 4)) / 100; }
        /// <summary>From the middle of a track down to the ground, m.</summary>
        public static float TrackRest(TankDesign d) { return BeltTop(d) / 2; }

        public static TrackModel Track(TankDesign d, int side)
        {
            const float Thick = .05f; var m = new TrackModel(); float T = F(d.tw) / 100, L = F(d.len), HL = F(d.hl), top = BeltTop(d), rest = m.rest = top / 2, er = Mathf.Clamp((F(d.ride) / 100 + HL) * .24f, .15f, .27f); TankLayout l = d.Lay(); er = Mathf.Min(er, (top - Thick * 2) / 2 * .98f);
            float low = F(l.low) / 100, ey = top - er - Thick * .8f, f0 = er * .8f + Mathf.Max(0, low * .12f), rt = L - er * .75f, x1 = f0 + ey * .8f + .04f, x2 = rt - ey * .72f - .04f; int n = d.wheels; float sp = (x2 - x1) / n, R = m.wheelRadius = Mathf.Min((d.lap == 1 ? 1.6f : .95f) * sp / 2, (top - .09f - (d.roll == 1 ? 0 : .08f)) / (d.roll == 1 ? 2.5f : 2)) * (d.sus == "volute" || d.sus == "leaf" ? .82f : 1);
            m.driveRadius = m.idlerRadius = er; Func<float, float, float, Vector3> at = (x, y, z) => V(x, y - rest, L / 2 - z); float driveX = d.drive == "front" ? f0 : rt, idleX = d.drive == "front" ? rt : f0; m.drive = at(0, ey, driveX); m.idler = at(0, ey, idleX);
            for (int i = 0; i < n; i++) m.wheels.Add(at(0, Thick + R, x1 + (i + .5f) * sp)); m.first = m.wheels[0].z; m.last = m.wheels[n - 1].z; m.rollerRadius = Mathf.Min(.075f, er * .4f); if (d.roll == 1) { int k = d.len > 5.2 ? 4 : 3; for (int i = 1; i < k; i++) m.rollers.Add(at(0, top - Thick - m.rollerRadius, f0 + (rt - f0) * i / k)); }
            // the belt runs round the outermost wheels like a rubber band; without rollers it sags onto the wheels
            var circles = new List<Vector3> { new Vector3(m.drive.z, m.drive.y, er), new Vector3(m.idler.z, m.idler.y, er), new Vector3(m.wheels[0].z, m.wheels[0].y, R), new Vector3(m.wheels[n - 1].z, m.wheels[n - 1].y, R) }; foreach (Vector3 r in m.rollers) circles.Add(new Vector3(r.z, r.y, m.rollerRadius));
            var points = new List<Vector2>(); foreach (Vector3 q in circles) for (int i = 0; i < 72; i++) { float a = 2 * Mathf.PI * i / 72; points.Add(new Vector2(q.x + (q.z + Thick / 2) * Mathf.Cos(a), q.y + (q.z + Thick / 2) * Mathf.Sin(a))); }
            List<Vector2> loop = Around(points); var fine = new List<Vector2>(); float sag = d.roll == 1 ? .012f : Mathf.Clamp(top - Thick * 1.6f - (Thick + 2 * R), 0, .07f), a0 = Mathf.Min(m.drive.z, m.idler.z), a1 = Mathf.Max(m.drive.z, m.idler.z); m.sag = d.roll == 1 ? 0 : sag;
            for (int i = 0; i < loop.Count; i++) { Vector2 p = loop[i], q = loop[(i + 1) % loop.Count]; int k = Mathf.Max(1, Mathf.CeilToInt((q - p).magnitude / .05f)); for (int j = 0; j < k; j++) { Vector2 v = Vector2.Lerp(p, q, (float)j / k); if (v.y > 0 && v.x > a0 && v.x < a1) { float u = (v.x - a0) / (a1 - a0); v.y -= sag * (d.roll == 1 ? Mathf.Abs(Mathf.Sin(Mathf.PI * u * (m.rollers.Count + 1))) : Mathf.Sin(Mathf.PI * u)); } fine.Add(v); } }
            var along = new float[fine.Count + 1]; for (int i = 0; i < fine.Count; i++) along[i + 1] = along[i] + (fine[(i + 1) % fine.Count] - fine[i]).magnitude; float all = along[fine.Count]; m.links = Mathf.RoundToInt(all / Mathf.Clamp(T * .30f, .10f, .15f)); m.pitch = all / m.links;
            Func<float, Vector2> on = s => { s = Mathf.Repeat(s, all); int i = Array.BinarySearch(along, s); if (i < 0) i = ~i - 1; i = Mathf.Clamp(i, 0, fine.Count - 1); return Vector2.Lerp(fine[i], fine[(i + 1) % fine.Count], (s - along[i]) / Mathf.Max(1e-6f, along[i + 1] - along[i])); };
            const int Phases = 4; m.belts = new PartMesh[Phases];
            for (int phase = 0; phase < Phases; phase++)
            {
                var kit = new MeshKit();
                for (int i = 0; i < m.links; i++)
                {
                    float s = (i + (float)phase / Phases) * m.pitch; Vector2 a = on(s - m.pitch * .47f), b = on(s + m.pitch * .47f), way = (b - a).normalized, mid = (a + b) / 2; var out_ = V(0, -way.x, way.y); /* the loop runs anticlockwise, z to the right: outside is to its right */ var f = new Frame { at = V(0, mid.y, mid.x), ahead = V(0, way.y, way.x), away = out_, across = Vector3.Cross(out_, V(0, way.y, way.x)) }; float g = m.pitch * .94f;
                    Plain(kit, "cast", f, V(0, -.004f, 0), T, .026f, g); Plain(kit, "steel", f, V(0, .017f, 0), T * .94f, .016f, g * .24f); foreach (int q in new[] { -1, 1 }) Plain(kit, "steel", f, V(q * T * .24f, .012f, g * .30f), T * .30f, .008f, g * .16f); Plain(kit, "dark", f, V(0, -.045f, 0), .035f, .06f, g * .42f, .5f);
                }
                m.belts[phase] = Made(kit, 20);
            }
            // wheels turn round x. Two discs each with a gap for the belt's teeth
            m.wheelMetal = Wheel(R, T, d.lap == 1, d.Era, out m.wheelSkin); m.driveMetal = Toothed(er, T, true, out m.driveSkin); m.idlerMetal = Toothed(er, T, false, out m.idlerSkin); var small = new MeshKit(); foreach (int q in new[] { -1, 1 }) small.Bar("steel", Axle(V(q * T * .2f, 0, 0)), m.rollerRadius, T * .22f, 16, .01f); small.Bar("dark", Axle(V(-side * T * .3f, 0, 0)), .03f, T * .7f, 10, .004f); m.roller = Made(small, 38);
            // swing arms from the hull to each axle, and the shafts of the wheels at the ends. The first version has this one look for every suspension
            var arms = new MeshKit(); m.arms = new PartMesh(); float inner = -side * T * .5f; float pivotY = Mathf.Min(m.wheels[0].y + R * .55f, -rest + F(d.ride) / 100 + .10f);
            for (int wheel = 0; wheel < n; wheel++) { Vector3 w = m.wheels[wheel]; arms = new MeshKit(); Vector3 p = V(inner, pivotY, w.z + R * .72f), q = V(inner * .55f, w.y, w.z); arms.Bar("cast", Axle(V(inner - side * .01f, p.y, p.z)), .075f, .10f, 16, .012f); Vector3 way = q - p; arms.Box("cast", Facing((p + q) / 2 + V(side * .02f, 0, 0), way, Vector3.right), .085f, .05f, way.magnitude + .06f, .015f); arms.Bar("steel", Axle(V(inner * .5f, w.y, w.z)), .035f, T * .5f, 12, .004f); Vector3 pivot = InPart(p), axle = InPart(q); AddArm(m, Made(arms, 38), wheel, v => Mathf.Clamp01((v.y - pivot.y) / (axle.y - pivot.y))); }
            arms = new MeshKit();
            foreach (Vector3 w in new[] { m.drive, m.idler }) { arms.Bar("cast", Axle(V(inner - side * -.03f, w.y, w.z)), er * .52f, .10f, 20, .02f); arms.Bar("steel", Axle(V(inner * .5f, w.y, w.z)), .04f, T * .5f, 12, .004f); } AddArm(m, Made(arms, 38), -1, v => 0);
            // the collision shape hangs clear of the ground, which the wheels feel for by themselves
            List<Vector2> hull = Around(loop.Select(v => new Vector2(v.x, Mathf.Max(v.y, -rest + Mathf.Min(.16f, rest * .4f)))).ToList()); /* every third corner of a round, and both ends of a straight: without those the lower half was missing */ Func<int, float> gap = i => (hull[(i + 1) % hull.Count] - hull[i % hull.Count]).magnitude; m.solid = hull.Where((v, i) => i % 3 == 0 || hull.Count < 40 || gap(i) > .1f || gap(i + hull.Count - 1) > .1f).SelectMany(v => new[] { InPart(V(-T / 2, v.y, v.x)), InPart(V(T / 2, v.y, v.x)) }).ToArray();
            m.drive = InPart(m.drive); m.idler = InPart(m.idler); m.wheels = m.wheels.ConvertAll(w => InPart(w)); m.rollers = m.rollers.ConvertAll(w => InPart(w)); return m;
        }

        static void AddArm(TrackModel m, PartMesh one, int wheel, Func<Vector3, float> swing)
        {
            int first = m.arms.vertices.Count; m.arms.vertices.AddRange(one.vertices); m.arms.normals.AddRange(one.normals); m.arms.uv.AddRange(one.uv); m.arms.triangles.AddRange(one.triangles.Select(t => t + first));
            foreach (Vector3 v in one.vertices) { m.armWheel.Add(wheel); m.armSwing.Add(swing(v)); }
        }

        static Frame Axle(Vector3 p) { return Turned(p); }

        // twelve triangles: a belt has hundreds of these
        static void Plain(MeshKit kit, string look, Frame f, Vector3 at, float w, float h, float l, float taper = 1)
        {
            Func<int, int, int, Vector3> p = (x, y, z) => f.On(at + V(x * w / 2, y * h / 2, z * l / 2 * (y < 0 ? taper : 1))); float v0 = MeshKit.V(look, .12f), v1 = MeshKit.V(look, .88f);
            Action<Vector3, Vector3, Vector3, Vector3, float, float> put = (a, b, c, e, u, s) => { var q = new[] { a, b, c, e }; var t = new[] { new Vector2(u, v0), new Vector2(u + s, v0), new Vector2(u + s, v1), new Vector2(u, v1) }; if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c + e) / 4 - f.On(at)) < 0) { Array.Reverse(q); Array.Reverse(t); } kit.Face(q, t); };
            foreach (int s in new[] { -1, 1 }) { put(p(-1, s, -1), p(1, s, -1), p(1, s, 1), p(-1, s, 1), .1f, w * .3f); put(p(s, -1, -1), p(s, 1, -1), p(s, 1, 1), p(s, -1, 1), .3f, .04f); put(p(-1, -1, s), p(1, -1, s), p(1, 1, s), p(-1, 1, s), .5f, w * .3f); }
        }

        static PartMesh Wheel(float R, float T, bool lap, int era, out PartMesh skin)
        {
            MeshKit dish = new MeshKit(), iron = new MeshKit(); float w = lap ? T * .17f : Mathf.Min(T * .34f, .20f), gap = lap ? T * .14f : Mathf.Max(.035f, T * .09f), rubber = Mathf.Min(.045f, R * .16f);
            foreach (int q in new[] { -1, 1 })
            {
                Frame f = q > 0 ? Turned(V(gap, 0, 0)) : new Frame { at = V(-gap, 0, 0), across = Vector3.forward, away = Vector3.up, ahead = Vector3.left }; float o = -w, r = R - rubber;     // out = towards f.ahead: the path runs from the outside inwards
                iron.Lathe("black", new[] { o + .004f, r, o, r + rubber * .5f, o + .006f, R, -.006f, R, 0, r + rubber * .5f, -.004f, r }, 32, f); dish.Lathe("paint", new[] { o + .002f, r, o + .012f, r - .02f, o + w * .45f, r - .035f, o + w * .55f, R * .46f, o + w * .15f, R * .30f, o + .004f, R * .24f, o + .004f, 0 }.Flip(), 32, f); dish.Lathe("paint", new[] { -.004f, 0f, -.004f, r }.Flip(), 32, new Frame { at = f.at, across = -f.across, away = f.away, ahead = -f.ahead });
                iron.Lathe("steel", new[] { o - .02f, 0f, o - .018f, R * .13f, o + .01f, R * .16f }, 16, f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; Frame g = f; g.at = f.On(R * .36f * Mathf.Cos(a), R * .36f * Mathf.Sin(a), w * .72f); iron.Bar("iron", g, R * .035f + .004f, .03f, 6, .004f); }
            }
            iron.Bar("dark", Axle(Vector3.zero), .045f, gap * 2 + .02f, 12, .002f); skin = Made(dish, 38).paint; return Made(iron, 38);
        }

        // the wheel that drives the belt has teeth, the one at the other end is open between its spokes
        static PartMesh Toothed(float R, float T, bool teeth, out PartMesh skin)
        {
            MeshKit dish = new MeshKit(), iron = new MeshKit(); float x = T * .30f;
            foreach (int q in new[] { -1, 1 })
            {
                Frame f = q > 0 ? Turned(V(x - .02f, 0, 0)) : new Frame { at = V(-x + .02f, 0, 0), across = Vector3.forward, away = Vector3.up, ahead = Vector3.left }; float r = teeth ? R * .90f : R;
                dish.Lathe("paint", new[] { -.055f, 0f, -.055f, R * .30f, -.03f, R * .42f, -.022f, r * .80f, -.034f, r * .86f, -.034f, r * .97f, -.028f, r, 0f, r, 0f, 0f }, 36, f); int n = teeth ? 16 : 6;
                for (int i = 0; i < n; i++) { float a = 2 * Mathf.PI * i / n; Vector3 o = f.across * Mathf.Cos(a) + f.away * Mathf.Sin(a); if (teeth) iron.Box("steel", Facing(f.at + f.ahead * .014f + o * R * .96f, o, f.ahead), R * .16f, .024f, R * .22f, .008f); else { Frame g = f; g.at = f.at + o * R * .60f + f.ahead * .024f; iron.Lathe("black", new[] { -.0035f, 0f, -.0035f, R * .135f, 0f, R * .14f }, 14, g); } }
                for (int i = 0; i < 8; i++) { float a = 2 * Mathf.PI * i / 8; Frame g = f; g.at = f.at + (f.across * Mathf.Cos(a) + f.away * Mathf.Sin(a)) * R * .24f + f.ahead * .055f; iron.Bar("iron", g, R * .035f + .003f, .02f, 6, .003f); }
            }
            iron.Bar("dark", Axle(Vector3.zero), R * .4f, x * 2 - .06f, 18, .004f); skin = Made(dish, 38).paint; return Made(iron, 38);
        }

        // the same outline drawn from its other end, which turns its faces round
        static float[] Flip(this float[] path) { var o = new float[path.Length]; for (int i = 0; i < path.Length; i += 2) { o[i] = path[path.Length - 2 - i]; o[i + 1] = path[path.Length - 1 - i]; } return o; }

        // the smallest convex outline, anticlockwise with x to the right
        static List<Vector2> Around(List<Vector2> p)
        {
            p = p.OrderBy(v => v.x).ThenBy(v => v.y).ToList(); var o = new List<Vector2>(); Func<Vector2, Vector2, Vector2, float> turn = (a, b, c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            for (int pass = 0; pass < 2; pass++) { int from = o.Count; foreach (Vector2 v in pass == 0 ? p : Enumerable.Reverse(p)) { while (o.Count >= from + 2 && turn(o[o.Count - 2], o[o.Count - 1], v) <= 1e-9f) o.RemoveAt(o.Count - 1); o.Add(v); } o.RemoveAt(o.Count - 1); }
            return o;
        }
    }
}
