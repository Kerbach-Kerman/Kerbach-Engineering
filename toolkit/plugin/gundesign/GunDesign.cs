// The choices that make up a designed gun or turret, and what they come to: rate, heat, spread, weight, cost, and for a turret its ring. No Unity scene, no window: tests run it alone.
// The same tables stand in the window's mock-up; where a figure is a guess it says so. Finished guns never use them, they keep their real figures.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    // hot: seconds from the first shot to the one that overheats it; ready: seconds until it fires again; share: of a long fight, how much of it fires
    public class GunFigures { public float rate, hot, ready, share, spread, kg, frame, cost, turn, up, hits; public int rounds; }

    public partial class GunDesign
    {
        // ---- tables
        // real calibers: mm, barrel in calibers, m/s, kg of a solid round, kg of filling, rounds per minute, kg of the gun, kg of a whole round. Between them: Between()
        static readonly float[][] Real = {
            new[] { 7.7f, 79, 762, .0113f, .0003f, 1150, 10, .024f }, new[] { 11, 75, 800, .025f, .0007f, 900, 20, .07f }, new[] { 12.7f, 72, 866, .0459f, .0012f, 800, 29, .117f }, new[] { 13.2f, 72, 790, .051f, .0014f, 800, 31, .125f },
            new[] { 15, 82, 850, .07f, .003f, 700, 40, .165f }, new[] { 20, 80, 860, .13f, .0104f, 650, 48, .21f }, new[] { 23, 72, 905, .2f, .014f, 600, 66, .33f }, new[] { 30, 53, 780, .41f, .04f, 600, 68, .48f },
            new[] { 37, 44, 590, .72f, .045f, 150, 96, .9f }, new[] { 40, 43, 585, 1.25f, .07f, 100, 134, 1.8f },
            // BK 5 and Molins as bare guns; with drum or autoloader, beam and ammunition they are 540 and 816 kg (docs/research/aircraft-gun-and-turret-weights.md)
            new[] { 50, 60, 920, 2.06f, .17f, 45, 350, 4.1f }, new[] { 57, 50, 831, 3.2f, .45f, 55, 487, 5.56f },
            // BK 7,5 and the Ansaldo of the Piaggio P.108A, as our finished ones; 120 mm never flew: a guess that follows on from them
            new[] { 75, 41, 790, 6.8f, .68f, 30, 1000, 11.9f }, new[] { 102, 35, 700, 13.75f, 1.1f, 15, 1500, 24 }, new[] { 120, 35, 690, 22, 1.9f, 10, 2250, 38 } };
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" }, Muzzles = { "plain", "cone", "brake", "boost" }, Coolings = { "bare", "jacket", "fins", "heavy", "water" },
            Rounds = { "Ball", "AP", "API", "INC", "HE", "MINE" }, Feeds = { "belt", "drum", "hand", "auto" }, Mounts = { "fixed", "ring", "sock", "dome", "ball", "ship" }, Drives = { "hand", "elec", "hyd" }, Sides = { "both", "left", "right" };
        static readonly float[] Good = { 8, 10, 13.2f, 23, 45 };                                 // an era's guns are at their best up to this caliber
        // heat it holds, heat it loses a second, extra weight (water: see Extra), extra cost, spread
        static readonly float[][] Cool = { new[] { .6f, 360, 0, 1, 1 }, new[] { 1, 300, .08f, 1.1f, 1 }, new[] { 1.1f, 380, .25f, 1.3f, 1 }, new[] { 2.2f, 200, .35f, 1.4f, .85f }, new[] { 2.6f, 520, .8f, 1.8f, 1 } };
        // spread, heat, fire rate, cost
        static readonly float[][] Muzzle = { new[] { 1, 1, 1, 0f }, new[] { .95f, 1.04f, 1, 8 }, new[] { .82f, 1.08f, 1, 25 }, new[] { 1.15f, 1.05f, 1.12f, 20 } };
        /// <summary>The largest ring and ball, m, and the most that a gunner can swing without a motor, kg. A tank's window brings its own.</summary>
        public const float LargestRing = 3, LargestBall = .6f, ByHand = 120, LargestCaliber = 120, LongestBarrel = 7, LoadedByHand = 57;     // above that caliber a second kerbal puts in each round, or an autoloader (User, 2026-12-31): no belt, no drum. Real 57 mm and smaller aircraft guns fed themselves

        // ---- choices. Lengths in metres, caliber in mm, barrel in calibers
        public int era = 3, nx = 1, ny = 1, drum = 60, trace = 4; public float cal = 12.7f, bar = 72, gx = .2f, gy = .2f, ring = 1, tilt = 80; public bool inside = true;
        public string muz = "cone", cool = "jacket", feed = "belt", mount = "fixed", drive = "elec", belt = "AP,API,INC", side = "both";     // belt: the order of the rounds; trace: every so manieth round glows, 0 = none

        static string N(float f) { return f.ToString("0.###", CultureInfo.InvariantCulture); }
        public override string ToString()
        {
            return "era:" + era + " cal:" + N(cal) + " bar:" + N(bar) + " muz:" + muz + " cool:" + cool + " feed:" + feed + " belt:" + belt + " drum:" + drum + " trace:" + trace + " nx:" + nx + " ny:" + ny + " gx:" + N(gx) + " gy:" + N(gy)
                + " mount:" + mount + " ring:" + N(ring) + " drive:" + drive + " crew:" + (inside ? "in" : "out") + " tilt:" + N(tilt) + " side:" + side + (Ship ? " house:" + house : "");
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
                    case "muz": d.muz = v; break; case "cool": d.cool = v; break; case "feed": d.feed = v; break; case "belt": d.belt = v; break; case "mount": d.mount = v; break; case "drive": d.drive = v; break; case "crew": d.inside = v != "out"; break; case "side": d.side = v; break; case "house": d.house = v; break;
                    default:
                        if (!number) break;
                        switch (k) { case "era": d.era = (int)f; break; case "cal": d.cal = f; break; case "bar": d.bar = f; break; case "drum": d.drum = (int)f; break; case "trace": d.trace = (int)f; break; case "nx": d.nx = (int)f; break; case "ny": d.ny = (int)f; break;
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
            if (Ship) { TidyShip(); return; }
            era = Mathf.Clamp(era, 0, 4); cal = Snap(Mathf.Clamp(cal, 7.5f, LargestCaliber)); if (!Real.Any(r => r[0] == cal)) cal = Snap(cal > 60 ? Mathf.Round(cal) : Mathf.Round(cal * 2) / 2);
            // written with three decimals, so kept with three
            Func<float, float> three = f => Mathf.Round(f * 1000) / 1000; bar = three(bar); gx = three(gx); gy = three(gy); ring = three(ring); tilt = Mathf.Round(tilt);
            bar = Mathf.Clamp(bar, 15, LongestBar); nx = Mathf.Clamp(nx, 1, 6); ny = Mathf.Clamp(ny, 1, 4);
            muz = One(Muzzles, muz, "plain"); cool = One(Coolings, cool, "bare"); mount = One(Mounts, mount, "fixed"); drive = One(Drives, drive, "elec"); side = One(Sides, side, "both");
            // a large gun has a loader, unless nobody can be there with it
            feed = !OneByOne ? feed == "drum" ? "drum" : "belt" : feed == "auto" || Turns && !(Closed && inside) ? "auto" : "hand";
            // explosive rounds need a caliber of 12.5 mm, thin-walled mine shells 20
            var order = belt.Split(',').Where(Rounds.Contains).Select(b => b == "MINE" && cal < 20 ? "HE" : b).Select(b => b == "HE" && cal < 12.5f ? "INC" : b).Take(10).ToArray(); belt = order.Length > 0 ? string.Join(",", order) : "Ball";
            drum = Mathf.Clamp(drum, 10, DrumMost); trace = trace <= 0 ? 0 : Mathf.Clamp(trace, 1, 10); gx = Mathf.Clamp(gx, Gap, Gap + .6f); gy = Mathf.Clamp(gy, Rise, Rise + .6f);
            if (Closed && !inside && drive == "hand") drive = "elec";
            if (Ringed) ring = Mathf.Clamp(ring, Mathf.Min(Need(mount), LargestRing), LargestRing);
            tilt = Mathf.Clamp(tilt, 10, Steepest);
        }

        // ---- sizes
        float Between(int i)
        {
            float[][] real = Table; int j = 1; while (j < real.Length - 1 && real[j][0] < cal) j++;
            float[] a = real[j - 1], b = real[j]; float t = Mathf.Log(Mathf.Max(cal, 7) / a[0]) / Mathf.Log(b[0] / a[0]);
            return a[i] * Mathf.Pow(b[i] / a[i], t);
        }
        public GunBody Body { get { return GunBody.For(cal); } }
        public float Scale { get { return Mathf.Pow(cal / Body.caliber, .6f) * Mathf.Pow(Mathf.Clamp(cal / 40, 1, 57f / 40), .6f); } }
        /// <summary>The longest barrel, in calibers.</summary>
        public int LongestBar { get { return Mathf.Min(110, Mathf.FloorToInt(LongestBarrel * 1000 / cal)); } }
        /// <summary>From here on a gun is built like artillery: cradle, breech block, recoil cylinders, no machine gun's jacket (User, 2026-12-31).</summary>
        public const float Artillery = 34;
        public bool Big { get { return cal >= Artillery; } }
        /// <summary>How far the barrel slides back at a shot, m.</summary>
        public float Recoil { get { return Big ? Mathf.Min(.24f * (Body.rear - Body.front) * Scale, .0035f * cal) : 0; } }
        public bool OneByOne { get { return cal > LoadedByHand; } }
        public float HalfWidth { get { return Body.wide * Scale; } }
        public float Barrel { get { return bar * cal / 1000; } }
        /// <summary>From the muzzle to the front of the receiver: the barrel's last part is inside.</summary>
        public float Front { get { return Barrel * .85f; } }
        public float Length { get { return Front + (Body.rear - Body.front) * Scale; } }
        public int DrumMost { get { return Mathf.Max(10, Mathf.RoundToInt(235 * Mathf.Pow(7.7f / Mathf.Min(cal, 57), .9f) * Mathf.Pow(Mathf.Min(1, 57 / cal), 4) / 5) * 5); } }        // the BK 7,5 had 12
        /// <summary>A drum lies round the gun's line, so it is as wide as it is high.</summary>
        public float DrumWide { get { return 2 * Mathf.Sqrt(drum * Mathf.Pow(.002f * cal, 2) / 2.5f); } }
        public float DrumHigh { get { return cal < 10 ? .035f + .0002f * drum : DrumWide * .9f; } }
        /// <summary>What stands on top of a gun: its drum, or the rounds waiting in the autoloader.</summary>
        public float Atop { get { return feed == "drum" ? DrumHigh : feed == "auto" ? .0032f * cal : 0; } }
        /// <summary>Least distance between two guns side by side, and one above the other.</summary>
        public float Gap { get { return Mathf.Ceil((Mathf.Max(2 * HalfWidth + .012f, feed == "drum" ? DrumWide + .01f : 0)) * 100) / 100; } }
        public float Rise { get { return Mathf.Ceil(((Body.top - Body.under) * Scale + .04f + Atop) * 100) / 100; } }
        public float Wide { get { return 2 * Place(nx - 1, mount) + 2 * HalfWidth; } }
        /// <summary>Guns on both sides of the gunner, who sits in the middle and aims between them (User, 2026-12-31: beside the aiming port, on one side or evenly on both). An odd number stays on one side.</summary>
        bool Parted(string on) { return (on == "dome" || on == "ball") && inside && nx % 2 == 0 && side == "both"; }
        /// <summary>A gun's or its drum's half width.</summary>
        float Bulky { get { return Mathf.Max(HalfWidth, feed == "drum" ? DrumWide / 2 : 0); } }
        /// <summary>How far gun number i of a row stands sideways from the middle of all, m.</summary>
        public float Place(int i) { return Place(i, mount); }
        float Place(int i, string on) { float x = (i - (nx - 1) / 2f) * gx; return Parted(on) ? x + (i < nx / 2 ? -1 : 1) * Mathf.Max(0, Person / 2 + Bulky - gx / 2) : x; }
        /// <summary>Which side the guns are really on: both, left or right of the gunner.</summary>
        public string Sits { get { return Astride ? "both" : side == "right" ? "right" : "left"; } }
        /// <summary>Half the width with the drums, which are wider than some guns.</summary>
        public float Reach { get { return ReachOn(mount); } }
        float ReachOn(string on) { return Place(nx - 1, on) + Bulky; }
        public int Guns { get { return nx * ny; } }

        // ---- turrets
        public bool Turns { get { return mount != "fixed"; } }
        public bool Closed { get { return mount == "dome" || mount == "ball"; } }
        public bool Ringed { get { return Closed || mount == "ring"; } }
        /// <summary>A kerbal turns with the guns. Remote turrets, ball mounts and an empty ring have none.</summary>
        public bool Crewed { get { return Ringed && inside; } }
        /// <summary>A second kerbal hands in the rounds: beside a fixed gun he is inside the aircraft, in a turret he sits across the guns from the gunner, or behind him when that one sits between them.</summary>
        public bool Loader { get { return !Ship && OneByOne && feed == "hand" && (!Turns || Closed && inside); } }
        public const float Person = .44f;
        /// <summary>The gunner sits between the guns.</summary>
        public bool Astride { get { return Parted(mount); } }
        /// <summary>The barrel with its cooling, as GunBuilder makes it.</summary>
        public float JacketRadius { get { float r = .0090f * Mathf.Pow(cal / 7.7f, .78f); if (Big) return r * (cool == "heavy" ? 1.97f : cool == "jacket" ? 1.9f : cool == "fins" ? 2.05f : cool == "water" ? 2.45f : 1.7f); return r * (cool == "bare" ? 1.35f : cool == "heavy" ? 1.86f : cool == "jacket" ? 2.05f : cool == "fins" ? 2.2f : 2.95f); } }
        static float Up(float f) { return Mathf.Ceil(f * 100 - .001f) / 100; }
        /// <summary>The smallest ring or ball these guns fit in, m: their rear halves turn inside it, beside the gunner unless there is room between the guns. All nine finished turrets pass.</summary>
        public float Need(string on)
        {
            if (on == "fixed") return 0;
            if (on == "sock") return Up(Mathf.Max((nx - 1) * gx + 2 * HalfWidth + .1f, (ny - 1) * gy + (Body.top - Body.under) * Scale + .1f));
            if (on == "ring") return Up(Mathf.Max(inside ? .8f : .7f, (nx - 1) * gx + 2 * HalfWidth + .16f, inside ? 2 * ((Body.rear - Body.front) * Scale * .42f + .47f) / 1.62f : 0));        // with a gunner: he sits behind the guns, all of him inside the ring
            bool two = inside && OneByOne && feed != "auto"; bool parted = Parted(on); float w = ReachOn(on) * 2 + (inside && !parted ? two ? 2 * Person : Person : 0), deep = 1.1f * .4f * Mathf.Pow(cal / 7.7f, .6f);
            // in a ball the upper corners of the top row, or its drums, must lie inside too
            float high = on == "ball" ? (ny - 1) * gy + 2 * Mathf.Max(Body.top * Scale + Atop, -Body.under * Scale) : 0;
            return Up(Mathf.Max(two && parted ? 1.7f : inside ? on == "ball" ? .96f : .84f : .45f, Mathf.Sqrt(w * w + deep * deep) * (1 + .08f * (ny - 1)), Mathf.Sqrt(w * w + high * high) * 1.02f) * (on == "ball" ? 1.04f : 1));
        }
        public float Room { get { return Ringed ? Mathf.Max(0, ring / Need(mount) - 1) : 0; } }
        /// <summary>How far the guns can leave the level, degrees: in a tight ring their rear ends meet it sooner.</summary>
        public float Steepest { get { return mount == "sock" ? 45 : mount == "ring" ? 70 : Mathf.Round(Mathf.Min(mount == "ball" ? 90 : 85, 70 + 100 * Room)); } }
        GunDesign With(Action<GunDesign> change)
        {
            var d = (GunDesign)MemberwiseClone(); change(d); d.cal = Snap(d.cal); d.gx = Mathf.Max(d.gx, d.Gap); d.gy = Mathf.Max(d.gy, d.Rise); return d;
        }
        // a ship gun as what it would become on another mount
        GunDesign Ashore(string on) { return Parse(this + " mount:" + on); }
        static bool Handheld(string on) { return on == "ring" || on == "sock"; }
        static float Largest(string on) { return on == "sock" ? LargestBall : LargestRing; }
        bool Heavy(string on) { return Handheld(on) && GunWeight * Guns > ByHand; }
        bool Fits(string on) { return OnShip(on) || Ship ? OnShip(on) || Ashore(on).Fits(on) : !Heavy(on) && Need(on) <= Largest(on) + 1e-4f; }
        /// <summary>For the button of a mount that these guns can't go on, or null.</summary>
        public string Stuck(string on) { return Ship && !OnShip(on) ? Ashore(on).Stuck(on) : Fits(on) ? null : Heavy(on) ? "too heavy, why?" : "too big, why?"; }

        /// <summary>By how much the guns fail on that mount, and each single change that would let them pass (User, 2026-12-30), or null.</summary>
        public string Why(string on)
        {
            if (Ship && !OnShip(on)) return Ashore(on).Why(on);
            if (Fits(on)) return null;
            string text = ""; Func<float, string> cm = f => Mathf.RoundToInt(f * 100) + " cm"; float kg = GunWeight * Guns, need = Need(on), most = Largest(on);
            if (Heavy(on)) text += "The guns weigh " + Mathf.RoundToInt(kg) + " kg, a gunner can swing " + ByHand + " kg: " + Mathf.CeilToInt(kg - ByHand) + " kg too heavy. ";
            if (need > most + 1e-4f) text += "They need a " + (on == "sock" ? "ball" : "ring") + " of " + cm(need) + ", the largest is " + cm(most) + ": " + cm(need - most) + " too wide. ";
            var fix = new List<string>(); GunDesign d;
            if ((on == "dome" || on == "ball") && inside && With(x => x.inside = false).Fits(on)) fix.Add("remote control");
            if ((on == "dome" || on == "ball") && inside && OneByOne && feed != "auto" && With(x => x.feed = "auto").Fits(on)) fix.Add("an autoloader");
            for (int c = Mathf.RoundToInt(gx * 100) - 1; nx > 1 && c >= Mathf.RoundToInt(Gap * 100); c--) if (With(x => x.gx = c / 100f).Fits(on)) { fix.Add("spacing of " + c + " cm"); break; }
            for (int n = nx - 1; n > 0; n--) if (With(x => x.nx = n).Fits(on)) { fix.Add(n + " side by side"); break; }
            for (int n = ny - 1; n > 0; n--) if (With(x => x.ny = n).Fits(on)) { fix.Add(n == 1 ? "one row" : n + " rows"); break; }
            if (Heavy(on) && cool != "bare" && With(x => x.cool = "bare").Fits(on)) fix.Add("bare barrels");
            for (float c = Mathf.Ceil(cal * 2) / 2 - .5f; c >= 7.5f; c -= .5f) { if (c > 60 && c % 1 != 0) continue; d = With(x => x.cal = c); if (d.cal < cal && d.Fits(on)) { fix.Add(N(d.cal) + " mm caliber"); break; } }
            return text + (fix.Count == 0 ? "No single change is enough." : (fix.Count > 1 ? "Any one of these would" : "This would") + " make them fit: " + string.Join(", ", fix.ToArray()) + ".");
        }

        // ---- figures
        // how far the caliber is beyond what its time did well. The real big guns in the table are late WWII ones, so only earlier technology does worse than they did
        float Large { get { return Ship ? 0 : Mathf.Max(0, Mathf.Log(cal / Good[era])) - Mathf.Max(0, Mathf.Log(cal / Mathf.Max(Good[era], Good[3]))); } }
        float[] C { get { return Cool[Array.IndexOf(Coolings, cool)]; } }
        float[] Z { get { return Muzzle[Array.IndexOf(Muzzles, muz)]; } }
        float Longer { get { return bar / Between(1); } }
        // a filled water jacket is 80 % of a rifle-caliber gun, but only 18 % of a 40 mm
        float Extra { get { return cool == "water" ? Mathf.Lerp(C[2], .18f, (cal - 15) / 25) : C[2]; } }
        float Plain { get { return Between(6) * Mathf.Exp(.3f * Large) * (.6f + .4f * Longer); } }
        /// <summary>kg of one bare gun with its cooling and muzzle.</summary>
        public float GunWeight { get { return Plain * (1 + Extra) + (muz == "brake" ? 2.1f * Mathf.Pow(cal / 20, 2.6f) : 0); } }
        /// <summary>kg that a gun needs beside itself to work reliably in an aircraft: feed, mount, recoil gear, beams, stronger frames, counted with the gun (User, 2026-12-30: one simple weight for it).
        /// From real installations that worked (docs/research/gun-reinforcement-20-to-105-mm.md): it follows the gun's weight, not its recoil. A fixed gun adds 40 %, 25 % beside a drum, which is weighed apart.
        /// From 75 mm up only 10 %, because those guns' own weights hold the recoil gear already; between 57 and 75 mm it goes over evenly. A brake saves 22 % of it. Above 75 mm it is an extrapolation.
        /// guns: kg of all guns, mounting: kg of what the design already has for holding them.</summary>
        float Frame(float guns, float mounting)
        {
            float share = Mathf.Lerp(feed == "drum" ? .25f : .4f, .1f, (cal - LoadedByHand) / (75 - LoadedByHand));
            // a closed turret's own weight holds cradle and feed, so a tenth of it all for the ring's frames; a simple pivot weighs about as much as its guns
            float kg = Closed ? .1f * (guns + mounting) : (Turns ? guns : share * GunWeight * Guns) - mounting;
            return Mathf.Max(0, kg * (muz == "brake" ? .78f : 1));
        }
        public float Speed { get { return Ship ? NavalSpeed : Between(2) * Mathf.Exp(-.4f * Large) * Mathf.Pow(Longer, .22f); } }
        /// <summary>BDArmory's maxDeviation, degrees.</summary>
        public float Deviation { get { return Ship ? .2f : .18f * Mathf.Pow(Longer, -.5f) * Z[0] * C[4] * (cal > 28 ? 1.3f : 1); } }

        // compared with the finished 45 to 75 mm cannons
        static float Price(float kg) { return kg < 100 ? 5 * kg : 500 * Mathf.Pow(kg / 100, .53f); }

        /// <summary>Rounds a minute of all barrels. The 75 mm of the table had an autoloader, the 102 mm was loaded by hand.</summary>
        public float Rate { get { return Ship ? NavalRate * Guns : Between(5) * Mathf.Exp(-.6f * Large) * Z[2] * Guns * (feed == "auto" ? Mathf.Lerp(1, 1.5f, (cal - 75) / 27) : feed == "hand" ? Mathf.Lerp(.6f, 1, (cal - 75) / 27) : 1); } }

        public GunFigures Figures()
        {
            if (Ship) return NavalFigures();
            var f = new GunFigures { rate = Rate };
            Times(f);
            f.spread = Mathf.Tan(Deviation * Mathf.Deg2Rad) * 1.285f * 300;
            float guns = (GunWeight + (feed == "auto" ? .3f * Plain : 0)) * Guns, load = feed == "drum" ? drum * Between(7) * 1.65f : 0; f.up = Turns ? tilt : 0;
            f.frame = Turns ? 0 : Frame(guns, 4 + Guns); f.kg = guns + load * Guns + 4 + Guns + f.frame + (Loader && !Turns ? 40 : 0); f.cost = Guns * (Price(Plain) * C[3] * (feed == "auto" ? 1.35f : 1) + Z[3] + (feed == "drum" ? 10 + drum * cal * .02f : 0)) + 40;
            // a guess: a finished gun has 100, a heavier one more
            f.hits = Guns * 100 * Mathf.Clamp(Mathf.Pow(GunWeight / 29, .4f), .8f, 4);
            if (!Turns) return f;
            // hand-aimed: carriage and cradle by the guns' weight. How fast a gunner swings it is a guess
            if (!Closed) { float m = mount == "ring" ? 8 * ring + .6f * guns + (inside ? 20 : 0) : 2 + .3f * guns; f.frame = Frame(guns, m); f.kg += m + f.frame; f.cost += 40 + m * 3; f.turn = Mathf.Min(100, 90 * Mathf.Pow(50 / (guns + m), .35f)); return f; }
            f.rounds = feed == "drum" ? 0 : Mathf.RoundToInt(60 * ring * ring * (1 + Room) / Between(7) / 10) * 10;
            // from 15 real turrets of .8 to 1.2 m, a fifth off at most times; above that size it is an extrapolation. A ball's seat and panels are armor plate
            float shell = 70 * ring * ring + 1.5f * guns + (inside ? 70 : 0) + (Loader ? 40 : 0) + (mount == "ball" ? 90 * ring * ring : 0);
            f.frame = Frame(guns, shell); f.kg += f.frame;
            float turning = shell + guns + load * Guns + f.rounds * Between(7) * 1.1f + (inside ? 90 : 0) + (Loader ? 90 : 0), watts = drive == "hand" ? 100 : Mathf.Clamp(turning, 1000, LargestMotor);
            shell += drive == "hand" ? -34 : drive == "hyd" ? 36 + 16 * (watts / 1000 - 1) : 45 * (watts / 1000 - 1);        // the figures above hold a motor of 1 kW
            f.kg += shell; f.cost += shell * 2.4f * (inside ? 1 : 1.4f); f.turn = Turning(turning, watts);
            // pipes full of oil from the engines' pumps: seven to thirteen times as often damaged as a turret with its own pump (User, 2026-12-30: fewer hit points)
            f.hits = (f.hits + 10 * Mathf.Pow(shell, .6f)) * (drive == "hyd" ? .7f : 1); return f;
        }

        const float LargestMotor = 2000;            // W, about what the largest real aircraft turrets had for turning. Two 60 mm guns turn about 10 degrees a second
        /// <summary>Degrees a second: what the motor manages within a second against a wind of 300 mph on the barrels, at most what real makers allowed.</summary>
        float Turning(float kg, float watts)
        {
            float inertia = kg * Mathf.Pow(.45f * ring, 2), outside = Mathf.Max(.1f, Length - ring), wind = Guns * .43f * 134 * 134 * 1.6f * cal / 1000 * outside * (ring + outside) / 2;
            float w = (Mathf.Sqrt(wind * wind + 2.8f * inertia * watts) - wind) / (2 * inertia);
            return Mathf.Clamp(w * Mathf.Rad2Deg, 1, drive == "hand" ? 20 : drive == "hyd" ? 70 : 45);
        }
    }
}
