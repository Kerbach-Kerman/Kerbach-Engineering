// The choices that make up a designed gun or turret, and what they come to: rate, heat, spread, weight, cost, and for a turret its ring. No Unity scene, no window: tests run it alone.
// The same tables stand in the window's mock-up; where a figure is a guess it says so. Finished guns never use them, they keep their real figures.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class GunFigures { public float rate, hot, ready, spread, kg, cost, turn, up; public int rounds; }

    public class GunDesign
    {
        // ---- tables
        // real calibers: mm, barrel in calibers, m/s, kg of a solid round, kg of filling, rounds per minute, kg of the gun, kg of a whole round. Between them: Between()
        static readonly float[][] Real = {
            new[] { 7.7f, 79, 762, .0113f, .0003f, 1150, 10, .024f }, new[] { 11, 75, 800, .025f, .0007f, 900, 20, .07f }, new[] { 12.7f, 72, 866, .0459f, .0012f, 800, 29, .117f }, new[] { 13.2f, 72, 790, .051f, .0014f, 800, 31, .125f },
            new[] { 15, 82, 850, .07f, .003f, 700, 40, .165f }, new[] { 20, 80, 860, .13f, .0104f, 650, 48, .21f }, new[] { 23, 72, 905, .2f, .014f, 600, 66, .33f }, new[] { 30, 53, 780, .41f, .04f, 600, 68, .48f },
            new[] { 37, 44, 590, .72f, .045f, 150, 96, .9f }, new[] { 40, 43, 585, 1.25f, .07f, 100, 134, 2 } };
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" }, Muzzles = { "plain", "cone", "brake", "boost" }, Coolings = { "bare", "jacket", "fins", "heavy", "water" },
            Feeds = { "belt", "drum" }, Mounts = { "fixed", "ring", "sock", "dome", "ball" }, Drives = { "hand", "elec", "hyd" };
        static readonly float[] Good = { 8, 10, 13.2f, 23, 45 };                                 // an era's guns are at their best up to this caliber
        // heat it holds, heat it loses a second, extra weight, extra cost, spread
        static readonly float[][] Cool = { new[] { .6f, 360, 0, 1, 1 }, new[] { 1, 300, .08f, 1.1f, 1 }, new[] { 1.1f, 380, .25f, 1.3f, 1 }, new[] { 2.2f, 200, .45f, 1.4f, .85f }, new[] { 2.6f, 520, .85f, 1.8f, 1 } };
        // spread, heat, fire rate, cost
        static readonly float[][] Muzzle = { new[] { 1, 1, 1, 0f }, new[] { .95f, 1.04f, 1, 8 }, new[] { .82f, 1.08f, 1, 25 }, new[] { 1.15f, 1.05f, 1.12f, 20 } };
        /// <summary>The largest ring and ball, m, and the most that a gunner can swing without a motor, kg. A tank's window brings its own.</summary>
        public const float LargestRing = 2, LargestBall = .6f, ByHand = 120;

        // ---- choices. Lengths in metres, caliber in mm, barrel in calibers
        public int era = 3, nx = 1, ny = 1, drum = 60; public float cal = 12.7f, bar = 72, gx = .2f, gy = .2f, ring = 1, tilt = 80; public bool inside = true;
        public string muz = "cone", cool = "jacket", feed = "belt", mount = "fixed", drive = "elec";

        static string N(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        public override string ToString()
        {
            return "era:" + era + " cal:" + N(cal) + " bar:" + N(bar) + " muz:" + muz + " cool:" + cool + " feed:" + feed + " drum:" + drum + " nx:" + nx + " ny:" + ny + " gx:" + N(gx) + " gy:" + N(gy)
                + " mount:" + mount + " ring:" + N(ring) + " drive:" + drive + " crew:" + (inside ? "in" : "out") + " tilt:" + N(tilt);
        }

        /// <summary>Reads a design; what is missing or can't be read keeps its usual value.</summary>
        public static GunDesign Parse(string text)
        {
            var d = new GunDesign();
            foreach (string word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int at = word.IndexOf(':'); if (at < 1) continue;
                string k = word.Substring(0, at), v = word.Substring(at + 1); float f; bool number = float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) && !float.IsNaN(f) && !float.IsInfinity(f);
                switch (k)
                {
                    case "muz": d.muz = v; break; case "cool": d.cool = v; break; case "feed": d.feed = v; break; case "mount": d.mount = v; break; case "drive": d.drive = v; break; case "crew": d.inside = v != "out"; break;
                    default:
                        if (!number) break;
                        switch (k) { case "era": d.era = (int)f; break; case "cal": d.cal = f; break; case "bar": d.bar = f; break; case "drum": d.drum = (int)f; break; case "nx": d.nx = (int)f; break; case "ny": d.ny = (int)f; break;
                            case "gx": d.gx = f; break; case "gy": d.gy = f; break; case "ring": d.ring = f; break; case "tilt": d.tilt = f; break; }
                        break;
                }
            }
            d.Tidy(); return d;
        }

        /// <summary>Within .4 mm of a real caliber it is that caliber.</summary>
        static float Snap(float f) { float real = Real.OrderBy(r => Mathf.Abs(r[0] - f)).First()[0]; return Mathf.Abs(real - f) <= .4f ? real : f; }
        static string One(string[] of, string v, string usual) { return of.Contains(v) ? v : usual; }

        /// <summary>Keeps the choices possible: guns never overlap, a turret's ring is never too small for them.</summary>
        public void Tidy()
        {
            era = Mathf.Clamp(era, 0, 4); cal = Snap(Mathf.Clamp(cal, 7.5f, 40)); cal = Snap(Mathf.Round(cal * 2) / 2 == cal || Real.Any(r => r[0] == cal) ? cal : Mathf.Round(cal * 2) / 2);
            // written with three decimals, so kept with three
            Func<float, float> three = f => Mathf.Round(f * 1000) / 1000; bar = three(bar); gx = three(gx); gy = three(gy); ring = three(ring); tilt = Mathf.Round(tilt);
            bar = Mathf.Clamp(bar, 15, 110); nx = Mathf.Clamp(nx, 1, 6); ny = Mathf.Clamp(ny, 1, 4);
            muz = One(Muzzles, muz, "plain"); cool = One(Coolings, cool, "bare"); feed = One(Feeds, feed, "belt"); mount = One(Mounts, mount, "fixed"); drive = One(Drives, drive, "elec");
            drum = Mathf.Clamp(drum, 10, DrumMost); gx = Mathf.Clamp(gx, Gap, Gap + .6f); gy = Mathf.Clamp(gy, Rise, Rise + .6f);
            if (Closed && !inside && drive == "hand") drive = "elec";
            if (Ringed) ring = Mathf.Clamp(ring, Mathf.Min(Need(mount), LargestRing), LargestRing);
            tilt = Mathf.Clamp(tilt, 10, Steepest);
        }

        // ---- sizes
        float Between(int i)
        {
            int j = 1; while (j < Real.Length - 1 && Real[j][0] < cal) j++;
            float[] a = Real[j - 1], b = Real[j]; float t = Mathf.Log(Mathf.Max(cal, 7) / a[0]) / Mathf.Log(b[0] / a[0]);
            return a[i] * Mathf.Pow(b[i] / a[i], t);
        }
        public GunBody Body { get { return GunBody.For(cal); } }
        public float Scale { get { return Mathf.Pow(cal / Body.caliber, .6f); } }
        public float HalfWidth { get { return Body.wide * Scale; } }
        public float Barrel { get { return bar * cal / 1000; } }
        /// <summary>From the muzzle to the front of the receiver: the barrel's last part is inside.</summary>
        public float Front { get { return Barrel * .85f; } }
        public float Length { get { return Front + (Body.rear - Body.front) * Scale; } }
        public int DrumMost { get { return Mathf.RoundToInt(235 * Mathf.Pow(7.7f / cal, .9f) / 5) * 5; } }
        /// <summary>A drum lies round the gun's line, so it is as wide as it is high.</summary>
        public float DrumWide { get { return 2 * Mathf.Sqrt(drum * Mathf.Pow(.002f * cal, 2) / 2.5f); } }
        public float DrumHigh { get { return cal < 10 ? .035f + .0002f * drum : DrumWide * .9f; } }
        /// <summary>Least distance between two guns side by side, and one above the other.</summary>
        public float Gap { get { return Mathf.Ceil((Mathf.Max(2 * HalfWidth + .012f, feed == "drum" ? DrumWide + .01f : 0)) * 100) / 100; } }
        public float Rise { get { return Mathf.Ceil(((Body.top - Body.under) * Scale + .04f + (feed == "drum" ? DrumHigh : 0)) * 100) / 100; } }
        public float Wide { get { return (nx - 1) * gx + 2 * HalfWidth; } }
        public int Guns { get { return nx * ny; } }

        // ---- turrets
        public bool Turns { get { return mount != "fixed"; } }
        public bool Closed { get { return mount == "dome" || mount == "ball"; } }
        public bool Ringed { get { return Closed || mount == "ring"; } }
        const float Person = .44f;
        static float Up(float f) { return Mathf.Ceil(f * 100 - .001f) / 100; }
        /// <summary>The smallest ring or ball these guns fit in, m: their rear halves turn inside it, beside the gunner unless there is room between the guns. All nine finished turrets pass.</summary>
        public float Need(string on)
        {
            if (on == "fixed") return 0;
            if (on == "sock") return Up(Mathf.Max(Wide + .1f, (ny - 1) * gy + (Body.top - Body.under) * Scale + .1f));
            if (on == "ring") return Up(Mathf.Max(.7f, Wide + .16f));
            bool between = nx % 2 == 0 && gx - 2 * HalfWidth >= Person; float w = Wide + (inside && !between ? Person : 0), deep = 1.1f * .4f * Mathf.Pow(cal / 7.7f, .6f);
            return Up(Mathf.Max(inside ? .84f : .45f, Mathf.Sqrt(w * w + deep * deep) * (1 + .08f * (ny - 1))) * (on == "ball" ? 1.04f : 1));
        }
        public float Room { get { return Ringed ? Mathf.Max(0, ring / Need(mount) - 1) : 0; } }
        /// <summary>How far the guns can leave the level, degrees: in a tight ring their rear ends meet it sooner.</summary>
        public float Steepest { get { return mount == "sock" ? 45 : mount == "ring" ? 70 : Mathf.Round(Mathf.Min(mount == "ball" ? 90 : 85, 70 + 100 * Room)); } }
        /// <summary>Why these guns can't go on that mount, or null.</summary>
        public string Stuck(string on)
        {
            if ((on == "ring" || on == "sock") && GunWeight * Guns > ByHand) return "guns too heavy";
            return Need(on) > (on == "sock" ? LargestBall : LargestRing) ? on == "sock" ? "guns too wide" : "guns too big" : null;
        }

        // ---- figures
        float Large { get { return Mathf.Max(0, Mathf.Log(cal / Good[era])); } }
        float[] C { get { return Cool[Array.IndexOf(Coolings, cool)]; } }
        float[] Z { get { return Muzzle[Array.IndexOf(Muzzles, muz)]; } }
        float Longer { get { return bar / Between(1); } }
        public float GunWeight { get { return Between(6) * Mathf.Exp(.3f * Large) * (.6f + .4f * Longer) * (1 + C[2]); } }
        public float Speed { get { return Between(2) * Mathf.Exp(-.4f * Large) * Mathf.Pow(Longer, .22f); } }
        /// <summary>BDArmory's maxDeviation, degrees.</summary>
        public float Deviation { get { return .18f * Mathf.Pow(Longer, -.5f) * Z[0] * C[4] * (cal > 28 ? 1.3f : 1); } }

        public GunFigures Figures()
        {
            float hold = (.6f + .4f * Longer) * Mathf.Exp(-.35f * Large), gain = Mathf.Max(30, 675 * Z[1] * Z[2] - C[1]);
            var f = new GunFigures { rate = Between(5) * Mathf.Exp(-.6f * Large) * Z[2] * Guns, hot = 3600 * C[0] * hold / gain, ready = 2400 * C[0] * (.6f + .4f * Longer) * Mathf.Exp(.35f * Large) / C[1] };
            f.spread = Mathf.Tan(Deviation * Mathf.Deg2Rad) * 1.285f * 300;
            float guns = GunWeight * Guns, load = feed == "drum" ? drum * Between(7) * 1.2f : 0; f.up = Turns ? tilt : 0;
            f.kg = guns + load * Guns + 4 + Guns; f.cost = Guns * (GunWeight / (1 + C[2]) * 5 * C[3] + Z[3] + (feed == "drum" ? 10 + drum * cal * .02f : 0)) + 40;
            if (!Turns) return f;
            if (!Closed) { float m = (mount == "ring" ? 18 * ring : 9) + guns * .35f; f.kg += m; f.cost += 40 + m * 3; f.turn = Mathf.Min(100, 90 * Mathf.Pow(50 / (guns + m), .35f)); return f; }
            // checked against the finished turrets: weight, cost and turning speed within a fifth of five of them
            float shell = (130 * Mathf.Pow(ring, 2.5f) * (inside ? 1 : .7f) + 1.6f * guns) * (drive == "hand" ? .65f : drive == "hyd" ? 1.08f : 1), inertia = (shell + guns) * ring * ring / 240;
            f.kg += shell; f.cost += shell * 2.4f * (inside ? 1 : 1.4f); f.turn = drive == "hand" ? 46 * Mathf.Pow(inertia, -.35f) : drive == "hyd" ? 62 * Mathf.Pow(inertia, -.07f) : 64 * Mathf.Pow(inertia, -.17f);
            f.rounds = feed == "drum" ? 0 : Mathf.RoundToInt(60 * ring * ring * (1 + Room) / Between(7) / 10) * 10; return f;
        }
    }
}
