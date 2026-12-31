// The choices that make up a designed piston engine, and what they come to: power, weight, cost, hit points. No Unity scene, no window: tests run it alone.
// Plan and sources: the formulas were tried on 15 real radials. Finished engines never use them, they keep their real figures.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>EVERY FIGURE IN ONE PLACE, from research on real engines of 1935 to 1950: sources and what was rejected are in toolkit/guide/engine_figures.md. "(guess)" = nothing
    /// reliable was found. After a change run tests/figures.py. Eras: WWI, Interwar, Early WWII, Late WWII, Postwar. A share of .1 = a tenth of the engine.</summary>
    public static class Numbers
    {
        // power
        public static readonly float[] HorsepowerPerLitre = { 11, 24, 38, 44, 50 };             // at sea level, 2.5 litres a cylinder. WWI is a guess for a radial (rotaries: 8 to 9)
        public static readonly float[] SuperchargerPower = { .68f, 1, 1, 1 };                   // four kinds: none (guess); one stage; two stages; one stage with two speeds. At sea level the last two gain nothing
        public const float LiquidPower = 1.2f, FanPower = .97f, ShaftLoss = .0017f;             // shaft: for each metre
        // up to where the engine keeps its power, km; and what a turbo adds to that for each number of supercharger stages. At 7.6 km that leaves 53 % of the
        // power for one stage, 82 for two stages, 61 for two speeds, 95 for one stage and turbo; real ones: 46 to 62, 79 to 88, 56 to 66, 91 to 97 %. One turbo has air for 2,000 horsepower (General Electric's type C)
        public static readonly float[] FullHeight = { .5f, 3.2f, 6.6f, 4.3f }, TurboHeight = { 5, 4.8f, 2.9f, 3.7f };
        public const float TurboHorsepower = 2000;
        // propeller: horsepower that three blades can use for each square metre of diameter, and how that changes with the number of blades. B-17, P-38, P-47 and P-51 are just
        // within it at their best heights. Least: a game rule. One blade: the most that was ever tried
        public const float PropellerMost = 225, PropellerLeast = 5, ContraMost = 2, OneBladeMost = 150;
        public static readonly float[] BladeGrip = { 0, .4f, .72f, 1, 1.31f, 1.6f, 1.88f };
        public static readonly float[] BladeThrust = { 0, 1.05f, 1, 1, .985f, .98f, .97f };     // one blade being the most efficient is a game choice: no measurement exists, and a test in 2018 says otherwise
        public const float ContraThrust = 1.03f;
        public const float FuelPerHorsepower = .55f;                                            // lb an hour, between cruise (.44) and full power (.7 to .78)
        public static readonly float[] FuelEra = { 1.15f, 1.05f, 1, .97f, .9f }, FuelSupercharger = { 1, 1, 1.03f, 1.02f };
        public const float FuelTurbo = .95f;                                                    // disputed: .93 to 1.05

        // weight. The engine alone, tonnes; then shares of that; then the propeller, kg
        public const float PerLitre = .0135f, PerHorsepower = .00016f, Mount = .025f, MiddleMount = .05f;        // both mounts are guesses
        public static readonly float[] EraWeight = { .75f, 1, 1, 1, 1 }, BankWeight = { 0, 1, 1.1f, 1.1f, 1.1f }, SuperchargerWeight = { .96f, 1, 1.11f, 1.02f }, TurboWeight = { 0, .18f, .28f };
        public const float PerLitreV = .009f, PerHorsepowerV = .00028f;                         // V engines, both banks included: fitted to eleven real dry weights and our finished engines
        public static readonly float[] EraWeightV = { 1.15f, 1, 1, 1, 1 };
        public const float ShaftWeight = .033f, ShaftMetreWeight = .0115f, ContraWeight = .04f;
        public static readonly Dictionary<string, float> CoolingWeight = new Dictionary<string, float> { { "open", 0 }, { "flaps", 0 }, { "fan", .03f }, { "chin", .22f }, { "ring", .3f }, { "sides", .22f }, { "flat", .22f }, { "pod", .22f }, { "away", .24f } };
        public const float BladeKg = 1.4f, ContraBlades = 1.45f;                                // * blades * root of the horsepower * (diameter / 3.5) ^ .7
        public static readonly float[] BladeEra = { .35f, .95f, 1, 1, 1 }, BladeEraCost = { .35f, .88f, 1, 1, 1 };        // wood, two positions, constant speed
        public const float CowlSquareMetre = 12;                                                // kg of cowling
        // hit points for each kg of engine and of cowling: weak evidence says a liquid-cooled engine is lost twice as often. Turbo and shaft are guesses
        public const float ToughAir = 1.2f, ToughLiquid = .6f, ToughCowl = 1.6f, TurboFrail = .09f, ShaftFrail = .04f;

        // COST, in funds; one is about 29 dollars of 1943. Real extras are small (turbo a fifth, second stage a tenth), so each one counts this many times: 1 = as in reality
        public const float Stretch = 3;
        public static float Extra(float share) { return share > 0 ? 1 + Stretch * share : 1 + share; }
        public const float Engine = 3.75f, EnginePower = .6f;                                  // Engine * horsepower ^ EnginePower: fitted to the finished engines. With Stretch 2 Engine must be 4.2, with 1 it must be 5.2
        public static readonly float[] EraCost = { 0, 0, 0, 0, .1f };                           // small numbers after the war (guess)
        public static readonly float[] BankCost = { 0, 0, .1f, .12f, .15f }, SuperchargerCost = { -.1f, 0, .1f, .03f }, TurboCost = { 0, .2f, .35f };
        public const float CostV = 0;                                                           // what a V costs more than one round row; liquid cooling already counts
        // liquid: .13 for the engine, the rest for its radiator (guess)
        public static readonly Dictionary<string, float> CoolingCost = new Dictionary<string, float> { { "open", 0 }, { "flaps", .01f }, { "fan", .04f }, { "chin", .18f }, { "ring", .21f }, { "sides", .19f }, { "flat", .16f }, { "pod", .17f }, { "away", .22f } };
        public static readonly Dictionary<string, float> PlaceCost = new Dictionary<string, float> { { "front", 0 }, { "rear", .03f }, { "mid", .2f } };      // guesses
        public const float ShaftCost = .05f, ShaftMetreCost = .033f, ContraGear = .04f, TuningCost = .5f;
        // a propeller with three blades of 3.4 m for 1,200 horsepower, and what others cost against it; one, two and six blades are guesses
        public const float Propeller = 53, ContraCost = 2.5f, Spinner = 12, CowlCost = 8, CowlKg = .5f;
        public static readonly float[] BladeCost = { 0, .7f, -.3f, 0, .6f, 1.2f, 1.9f };
    }

    /// <summary>A shape to begin with: its name, and the choices it sets.</summary>
    public class Shape { public string name, about, set; }

    public class EngineDesign
    {
        public const string Radial = "Radial", V = "V", InvertedV = "InvV";
        public static readonly string[] Layouts = { Radial, V, InvertedV };             // built so far
        public bool Vee { get { return layout == V || layout == InvertedV; } }
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };

        // the choices. Names and values are saved in craft files and in presets: never rename one
        public string layout = Radial, cool = "flaps", at = "front";
        public int era = 3, per = 9, banks = 2, sup = 2, speeds = 1, turbo, liquid, blades = 4, contra, spin;
        public float lit = 2.6f, shaft, dia = 4, boost = 1, chord = 1;          // boost: harder driven than usual; chord: width of the blades against the usual
        // the cowling: none, a ring round the cylinders, closed. Then its shape, in shares of the engine's own size:
        public int cover = 2;
        public float mouth = .74f, reach = .43f, curve = .55f, round = 2;       // width of the opening; how far the lip is ahead of the cylinders; length of the curve behind it; 1 = a cone, 2 = an ellipse, more = blunter
        public float wide = 1, rear = 1.035f, tail, deep;                       // roominess; width at the joint against that; metres longer than the engine needs; how much deeper below than above
        public int scoop, bumps, stacks, lip;                                   // see the tables below
        public float scoopsize = 1;
        // V engines: degrees between the banks; how far the reduction gear moves the propeller from the crankshaft towards the cylinders, in shares of the engine's size; the cowling's
        // cross-section, 2 = oval to 6 = boxy; color of the covers over the valves
        public float vee = 60, gearup = .2f, square = 2.5f;
        public int tint = 2;
        // the radiator of a liquid-cooled engine: size, width against height, length, 2 = oval to 5 = boxy, flaps shut to open, front to rear, picture of the core
        public float radsize = 1, radwide = 1, radlong = 1, radround = 2.8f, radflap = .4f, radplace;
        public int radcore;
        public static readonly string[] Cores = { "Honeycomb", "Fins", "Mesh", "Shutters" };
        // behind a closed cowling: a nacelle with a straight tail (1) or one that rises to the wing (2); its length, height and bluntness. For a propeller in the middle:
        // the fuselage look, width of its turning ring against the cowling's, metres of fuselage behind the propeller, width at the tail's joint against the ring
        // midlook 2: the engine is inside the fuselage, with its propeller in front in the nose or behind at the tail. midring is then the width at the front joint or at the propeller.
        // propup: metres that the propeller in the nose stands above the joints. follow: shaft and skin are measured from the parts at the joints (DesignedEngine.cs)
        public int nacelle, midlook, follow = 1;
        public float propup;
        public float naclong = 1, naclift = 1, nacround = 2.3f, midring = .92f, midlong = .9f, midrear = .85f;
        public bool HasNacelle { get { return nacelle > 0 && cover == 2 && at != "mid" && !HasFuselage; } }
        /// <summary>The engine's skin is a piece of the fuselage, not a cowling with a mouth.</summary>
        public bool HasFuselage { get { return cover == 2 && midlook == (at == "mid" ? 1 : 2); } }
        /// <summary>Where such an engine has its propeller: nose, tail or ring; none for an ordinary engine.</summary>
        public string Setup { get { return !HasFuselage ? "none" : at == "mid" ? "ring" : at == "front" ? "nose" : "tail"; } }
        public bool HasTop { get { return at != "front" || HasFuselage; } }         // which joints there are
        public bool HasBottom { get { return at != "rear"; } }

        /// <summary>One of the three ways to put the engine inside the fuselage, or back to an ordinary one.</summary>
        public void Arrange(string to)
        {
            if (to == Setup) return;
            if (to == "none") { if (at == "mid") at = "front"; midlook = 0; shaft = 0; midring = .92f; return; }
            at = to == "ring" ? "mid" : to == "nose" ? "front" : "rear"; midlook = to == "ring" ? 1 : 2; cover = 2; nacelle = 0; propup = 0;
            shaft = to == "nose" ? 2.5f : to == "tail" ? 1.5f : .5f; midring = to == "nose" ? 1 : to == "tail" ? .4f : .92f;
            if (to != "ring") spin = 1; if (liquid == 0 && scoop == 0) scoop = 1;      // the front is closed, so the air comes in through a scoop
        }
        // the spinner: width against the hub's, length against the hub's, 1 = a cone, 2 = an ellipse
        public float spinwide = 1, spinlong = .66f, spinround = 1.4f;
        public int spincolor;

        public static readonly string[] Scoops = { "None", "On top", "Below", "Top and below", "Both sides" }, Stacks = { "Below", "Rows on the sides", "One each", "Two long pipes" }, VStacks = { "One each", "In pairs", "Long pipes", "Fishtails" };
        public static readonly string[] Colors = { "Like the cowling", "Bare metal", "Black", "Red", "Orange", "Blue", "Bronze", "Dark metal" }, Looks = { "paint", "alu", "black", "red", "orange", "blue", "copper", "iron" };

        // what every shape sets, so that nothing is left over from the one before
        const string Usual = "cover:2 mouth:.74 reach:.43 curve:.55 round:2 wide:1 rear:1.035 tail:0 deep:0 scoop:0 scoopsize:1 bumps:0 stacks:0 lip:0 ";
        static readonly Shape[] RadialShapes = {
            new Shape { name = "Gulper", about = "round, big mouth", set = "mouth:.8 round:2.2" },
            new Shape { name = "Snacker", about = "tight, small mouth", set = "mouth:.52 reach:.62 curve:.85 round:1.9 stacks:1" },
            new Shape { name = "Sleeper", about = "long and smooth", set = "mouth:.6 reach:.75 curve:1.05 round:1.7 tail:.5 rear:.9 stacks:1" },
            new Shape { name = "Teapot", about = "a short ring", set = "cover:1 mouth:.87 reach:.34 curve:.4" },
            new Shape { name = "Biscuit", about = "bumps over the cylinders", set = "mouth:.8 reach:.3 curve:.36 round:2.4 bumps:1 rear:.85 stacks:2" },
            new Shape { name = "Barrel", about = "straight, blunt nose", set = "mouth:.7 reach:.36 curve:.2 round:3.2 wide:1.08 rear:1" },
            new Shape { name = "Thimble", about = "short, tapers behind", set = "mouth:.64 reach:.4 curve:.6 round:2 wide:1.05 rear:.68 tail:.15 stacks:3" },
            new Shape { name = "Letterbox", about = "large scoop on top", set = "mouth:.68 reach:.46 curve:.6 scoop:1 scoopsize:1.6" },
            new Shape { name = "Trumpet", about = "flares behind", set = "mouth:.66 reach:.55 curve:.8 round:1.7 rear:1.4 tail:.3" },
            new Shape { name = "Pelican", about = "deep belly", set = "mouth:.8 reach:.5 curve:.5 round:2.2 deep:.4 tail:.4" },
            new Shape { name = "Bullet", about = "long, tiny mouth", set = "mouth:.36 reach:1.1 curve:1.4 round:1.6 stacks:2 tail:.2" },
        };
        // the spinner is the tip of a V engine's nose, so here it belongs to the shape
        const string UsualV = "cover:2 mouth:.6 reach:.5 curve:1.8 round:1.8 wide:1 rear:1 tail:0 deep:0 scoop:0 scoopsize:1 bumps:0 stacks:0 lip:0 square:2.5 spinwide:1 spinlong:.7 spinround:1.5 ";
        static readonly Shape[] VShapes = {
            new Shape { name = "Dagger", about = "slim and pointed", set = "mouth:.55 reach:.9 round:1.6 square:2.2 tail:.2 spinlong:1 spinround:1.4" },
            new Shape { name = "Shark", about = "deep jaw", set = "mouth:.66 reach:.55 deep:.6 square:2.3 tail:.15 stacks:1 spinlong:.56 spinround:1.8" },
            new Shape { name = "Toaster", about = "cylinders in the open", set = "cover:1 mouth:.6 reach:.42 square:2.8 stacks:2 spinlong:.5" },
            new Shape { name = "Breadbox", about = "flat front, sharp edges", set = "mouth:.5 reach:.32 curve:.1 round:4 square:6 rear:1.1 spinlong:.34 spinround:2.2" },
            new Shape { name = "Pickle", about = "fat, thin at the end", set = "mouth:.8 reach:.6 round:2.2 wide:1.35 square:2 tail:.6 rear:.6 stacks:3 spinlong:.5 spinround:2" },
            new Shape { name = "Camel", about = "a hump over each bank", set = "mouth:.62 reach:.5 round:2 bumps:1 square:2.6 spinlong:.76" },
            new Shape { name = "Doorstop", about = "a cone that keeps growing", set = "mouth:.42 reach:.8 round:1 square:3.2 rear:1.5 tail:.4 stacks:1 spinlong:.8 spinround:1" },
            new Shape { name = "Snorkel", about = "huge scoop on top", set = "mouth:.7 reach:.5 scoop:1 scoopsize:2.3 square:2.6 stacks:3 spinlong:.6 spinround:1.7" },
            new Shape { name = "Needle", about = "very long nose", set = "mouth:.4 reach:1.6 round:1.5 square:2.2 tail:.4 rear:.8 spinlong:1.5 spinround:1.3" },
            new Shape { name = "Anvil", about = "big, blunt and boxy", set = "mouth:.82 reach:.36 curve:.2 round:3.6 square:4.5 wide:1.1 deep:.3 stacks:2 spinlong:.3 spinround:2.4" },
        };
        /// <summary>The cowlings to begin with for this layout.</summary>
        public Shape[] Shapes { get { return Vee ? VShapes : RadialShapes; } }

        // the cowlings and spinners of the first version, which had numbers only
        static readonly string[] Old = { "cover:0", "", "mouth:.57 reach:.52 curve:.72 round:1.9", "mouth:.67 reach:.56 curve:.95 round:1.8 stacks:1", "cover:1 mouth:.87 reach:.34 curve:.4", "mouth:.76 reach:.36 curve:.42 round:2.3 bumps:1", "mouth:.79 reach:.45 curve:.26 round:2.6",
            "mouth:.68 reach:.38 curve:.62 rear:.88", "mouth:.72 reach:.44 scoop:1", "mouth:.62 reach:.52 curve:.78 round:1.9 rear:1.16" };

        /// <summary>Another cowling to begin with. All else stays, on a radial the spinner too.</summary>
        public void Begin(int shape) { Read((Vee ? UsualV : Usual) + Shapes[Mathf.Clamp(shape, 0, Shapes.Length - 1)].set); Tidy(); }
        /// <summary>The shape that this cowling is, unchanged; or -1.</summary>
        public int Begun { get { string now = ToString(); for (int i = 0; i < Shapes.Length; i++) { EngineDesign d = Clone(); d.Begin(i); if (d.ToString() == now) return i; } return -1; } }

        /// <summary>Another layout. What the two have in common stays; between a round engine and a long one the cowling, cooling and spinner begin anew.</summary>
        public void Lay(string to)
        {
            if (Array.IndexOf(Layouts, to) < 0 || to == layout) return;
            bool was = Vee; layout = to; if (was == Vee) return;
            Read(Vee ? "per:6 banks:2 liquid:1 cool:chin radplace:0 spin:1 spinwide:1.3 spinlong:.9 spinround:1.5 " + (era == 0 ? "gearup:0 " : "gearup:.2 ") : "per:9 banks:" + (era < 2 ? 1 : 2) + " liquid:0 cool:flaps spin:0 spinwide:1 spinlong:.66 spinround:1.4 ");
            bool wasBare = cover == 0; Begin(0); if (wasBare) cover = 0; Tidy();
        }

        /// <summary>The kind of supercharger, as the lists in Numbers count: none, one stage, two stages, one stage with two speeds.</summary>
        public int Blower { get { return sup == 1 && speeds == 2 ? 3 : sup; } }
        public int Cylinders { get { return per * banks; } }
        public float Litres { get { return lit * Cylinders; } }
        /// <summary>Size of a cylinder against the 2.55 litres of an R-2800.</summary>
        public float Size { get { return Mathf.Pow(lit / 2.55f, 1f / 3); } }

        public string Name { get { return Vee ? Cylinders + "-cylinder " + (layout == V ? "V" : "upside-down V") : Cylinders + "-cylinder " + (banks > 1 ? banks + "-bank " : "") + layout.ToLowerInvariant(); } }

        public EngineDesign Clone() { return (EngineDesign)MemberwiseClone(); }

        // ---- as text: one field in the craft file, one line for a preset. Unknown words are skipped, missing ones keep their usual value

        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        public override string ToString()
        {
            return string.Join(" ", typeof(EngineDesign).GetFields().Where(f => !f.IsStatic).OrderBy(f => f.Name, StringComparer.Ordinal).Select(f => f.Name + ":" + Convert.ToString(f.GetValue(this), Plain)).ToArray());
        }

        public static EngineDesign Parse(string text)
        {
            var design = new EngineDesign();
            design.Read(text);
            design.Tidy();
            return design;
        }

        void Read(string text)
        {
            foreach (string pair in (text ?? "").Split(' '))
            {
                int at = pair.IndexOfAny(new[] { ':', '=' }), old; if (at < 1) continue;
                string key = pair.Substring(0, at), value = pair.Substring(at + 1);
                if (key == "cowl") { if (int.TryParse(value, out old)) Read(Usual + Old[Mathf.Clamp(old, 0, Old.Length - 1)]); }
                else if (key == "spin" && value == "2") Read("spin:1 spinlong:.36 spinround:2");
                else Set(key, value);
            }
        }

        public string Get(string key) { return Convert.ToString(typeof(EngineDesign).GetField(key).GetValue(this), Plain); }

        public void Set(string key, string value)
        {
            var field = typeof(EngineDesign).GetField(key);
            if (field == null || field.IsStatic) return;
            float number; bool isNumber = float.TryParse(value, NumberStyles.Float, Plain, out number) && !float.IsNaN(number) && !float.IsInfinity(number);
            if (field.FieldType == typeof(string)) field.SetValue(this, value);
            else if (isNumber && field.FieldType == typeof(int)) field.SetValue(this, Mathf.RoundToInt(Mathf.Clamp(number, -1000, 1000)));
            else if (isNumber) field.SetValue(this, number);
        }

        /// <summary>Everything within bounds, and no choices that shut each other out.</summary>
        public void Tidy()
        {
            if (Array.IndexOf(Layouts, layout) < 0) layout = Radial;    // the others are still to be built
            era = Mathf.Clamp(era, 0, 4); per = Mathf.Clamp(per, 1, 9); banks = Vee ? 2 : per == 1 ? 1 : Mathf.Clamp(banks, 1, 4); vee = Within(vee, 40, 90, 5); gearup = Within(gearup, 0, .3f, .01f); square = Within(square, 2, 6, .1f); tint = Mathf.Clamp(tint, 0, Colors.Length - 1);
            sup = Mathf.Clamp(sup, 0, 2); speeds = sup == 1 ? Mathf.Clamp(speeds, 1, 2) : 1; turbo = Mathf.Clamp(turbo, 0, 2); liquid = Mathf.Clamp(liquid, 0, 1); blades = Mathf.Clamp(blades, 1, 6);
            contra = Mathf.Clamp(contra, 0, 1); spin = Mathf.Clamp(spin, 0, 1); cover = Mathf.Clamp(cover, 0, 2);
            lit = Mathf.Clamp(Mathf.Round(lit * 10) / 10, .5f, 4); shaft = Within(shaft, 0, 8, .01f); dia = Mathf.Clamp(Mathf.Round(dia * 10) / 10, 1.5f, 6);
            boost = Within(boost, .5f, 2, .01f); chord = Within(chord, .6f, 1.8f, .05f);
            mouth = Within(mouth, .3f, .95f, .01f); reach = Within(reach, .2f, 1.6f, .01f); curve = Within(curve, .1f, 1.8f, .01f); round = Within(round, 1, 4, .1f); wide = Within(wide, 1, 1.5f, .01f);
            rear = Within(rear, .6f, 1.5f, .005f); tail = Within(tail, 0, 2, .05f); deep = Within(deep, 0, .7f, .01f); scoopsize = Within(scoopsize, .5f, 2.5f, .05f);
            radsize = Within(radsize, .5f, 2, .05f); radwide = Within(radwide, .5f, 2, .05f); radlong = Within(radlong, .5f, 2, .05f); radround = Within(radround, 2, 5, .1f); radflap = Within(radflap, 0, 1, .05f); radplace = Within(radplace, 0, 1, .05f); radcore = Mathf.Clamp(radcore, 0, Cores.Length - 1);
            spinwide = Within(spinwide, .8f, 2.6f, .05f); spinlong = Within(spinlong, .2f, 2, .02f); spinround = Within(spinround, 1, 3, .1f);
            scoop = Mathf.Clamp(scoop, 0, Scoops.Length - 1); stacks = Mathf.Clamp(stacks, 0, Stacks.Length - 1); bumps = Mathf.Clamp(bumps, 0, 1); lip = Mathf.Clamp(lip, 0, Colors.Length - 1); spincolor = Mathf.Clamp(spincolor, 0, Colors.Length - 1);
            string[] ways = liquid == 1 ? new[] { "ring", "chin", "sides", "flat", "pod", "away" } : new[] { "open", "flaps", "fan" };
            if (Array.IndexOf(ways, cool) < 0) cool = ways[0];
            if (at != "rear" && at != "mid") at = "front";
            nacelle = Mathf.Clamp(nacelle, 0, 2); midlook = Mathf.Clamp(midlook, 0, 2); follow = Mathf.Clamp(follow, 0, 1); propup = Within(propup, -.4f, .4f, .01f); naclong = Within(naclong, .4f, 2, .05f); naclift = Within(naclift, -1.5f, 1.5f, .05f); nacround = Within(nacround, 1.3f, 4, .1f);
            midring = Within(midring, midlook == 2 ? .2f : .45f, 1.1f, .01f); if (Setup != "nose") shaft = Mathf.Min(shaft, 4); midlong = Within(midlong, .3f, 3, .05f); midrear = Within(midrear, .4f, 1.3f, .01f);
            if (HasFuselage && (cool == "ring" || cool == "flat")) cool = "chin";      // there is no mouth
        }

        static float Within(float v, float least, float most, float step) { return Mathf.Clamp((float)Math.Round(Mathf.Round(v / step) * (double)step, 3), least, most); }

        // ---- what it comes to

        /// <summary>Air density at a height in km, against sea level; and the height for a density.</summary>
        public static float Thin(float km) { return km < 11 ? Mathf.Pow(1 - .02256f * km, 4.256f) : .297f * Mathf.Exp((11 - km) / 6.34f); }
        public static float Height(float density) { return density >= 1 ? 0 : density > .297f ? (1 - Mathf.Pow(density, 1 / 4.256f)) / .02256f : 11 - 6.34f * Mathf.Log(density / .297f); }

        /// <summary>A V engine's width and height, and what a cowling round either layout measures: its middle radius and length in metres. Rough: the builder needs these figures first.</summary>
        float CowlRadius { get { float w = vee / 2 * Mathf.Deg2Rad; return (Vee ? (.60f * Mathf.Sin(w) + .10f * Mathf.Cos(w) + .02f + (.60f * Mathf.Cos(w) + .32f) / 2) / 2 : .72f) * Size * wide * (1 + (Vee ? .35f : .5f) * deep); } }
        float CowlLong { get { return (reach + (Vee ? .16f * (per - 1) + .50f : .24f * (banks - 1) + .55f) + .2f * sup) * Size + tail; } }

        public EngineFigures Figures()
        {
            var f = new EngineFigures(); float two = contra == 1 ? Numbers.ContraMost : 1;
            f.horsepower = Mathf.Max(8, Numbers.HorsepowerPerLitre[era] * (sup == 0 && era < 2 ? 1 : Numbers.SuperchargerPower[Blower]) * boost * (liquid == 1 ? Numbers.LiquidPower : 1)
                * (cool == "fan" ? Numbers.FanPower : 1) * Litres * Mathf.Pow(2.5f / lit, .2f) * (1 - Numbers.ShaftLoss * shaft));
            f.most = Numbers.PropellerMost * Numbers.BladeGrip[blades] * two * dia * dia; f.least = Numbers.PropellerLeast * (1 + blades) * two * dia * dia;
            if (blades == 1) { f.most = Mathf.Min(f.most, Numbers.OneBladeMost * two); f.least = Mathf.Min(f.least, f.most / 2); }
            f.used = Mathf.Min(f.horsepower, f.most);
            // a small supercharger leaks more and drives less air: below 300 horsepower it helps less and less. A turbo that is too small for the engine helps less too
            f.full = Numbers.FullHeight[0] + (Numbers.FullHeight[Blower] - Numbers.FullHeight[0] + (turbo > 0 ? Numbers.TurboHeight[Blower] * Mathf.Min(1, turbo * Numbers.TurboHorsepower / f.horsepower) : 0)) * Mathf.Min(1, Mathf.Pow(f.horsepower / 300, .4f));
            f.thrust = .0645f * Mathf.Pow(f.used * dia, 2f / 3) * Numbers.BladeThrust[blades] * (1 - .06f * Mathf.Abs(chord - 1)) * (contra == 1 ? Numbers.ContraThrust : 1) * Mathf.Min(1, f.horsepower / f.least);
            float cowlKg = cover == 0 ? 0 : cover == 1 && !Vee ? 4 + 18 * Size * Size : Numbers.CowlSquareMetre * 2 * Mathf.PI * CowlRadius * CowlLong * (cover == 1 ? .5f : 1) * (1 + .08f * bumps) + (scoop == 0 ? 0 : (scoop > 2 ? 2 : 1) * 5 * scoopsize * Size);
            if (HasNacelle) cowlKg += Numbers.CowlSquareMetre * 2 * Mathf.PI * CowlRadius / (1 + (Vee ? .35f : .5f) * deep) * rear * EngineBuilder.NacelleLong * naclong * Size * .75f;
            if (HasFuselage) cowlKg += Numbers.CowlSquareMetre * 2 * Mathf.PI * CowlRadius / (1 + (Vee ? .35f : .5f) * deep) * (at == "mid" ? midring * (midlong * (1 + midrear) / 2 + shaft * .97f + .4f) : at == "rear" ? (1 + midring) / 2 * shaft : 0);
            // the engine alone, what hangs on it, and the propeller, which must be strong enough for its size even behind a small engine
            float engine = (Vee ? (Numbers.PerLitreV * Litres + Numbers.PerHorsepowerV * f.horsepower) * Numbers.EraWeightV[era] : (Numbers.PerLitre * Litres + Numbers.PerHorsepower * f.horsepower) * Numbers.EraWeight[era] * Numbers.BankWeight[banks]) * Numbers.SuperchargerWeight[Blower], grip = Mathf.Max(f.used, f.least);
            float extras = Numbers.TurboWeight[turbo] + Numbers.CoolingWeight[cool] * (liquid == 1 && cool != "away" ? .6f + .4f * radsize : 1) + (shaft > 0 ? Numbers.ShaftWeight + Numbers.ShaftMetreWeight * shaft : 0) + contra * Numbers.ContraWeight;
            float propeller = Numbers.BladeKg * blades * Mathf.Sqrt(grip) * Mathf.Pow(dia / 3.5f, .7f) * (.5f + .5f * chord) * Numbers.BladeEra[era] * (contra == 1 ? Numbers.ContraBlades : 1);
            f.bare = engine * (1 + extras) + propeller / 1000 + Numbers.Mount + (at == "mid" ? Numbers.MiddleMount : 0);
            f.tonnes = f.bare + cowlKg / 1000;
            f.hitPoints = 1000 * f.bare * (liquid == 1 ? Numbers.ToughLiquid : Numbers.ToughAir) * (1 - Numbers.TurboFrail * turbo) * (1 - Numbers.ShaftFrail * shaft) / Mathf.Sqrt(boost) + Numbers.ToughCowl * cowlKg;
            f.cost = Numbers.Engine * Mathf.Pow(f.horsepower, Numbers.EnginePower) * (1 + Numbers.TuningCost * Mathf.Max(0, boost - 1)) * Numbers.Extra(Numbers.EraCost[era]) * Numbers.Extra(Vee ? Numbers.CostV : Numbers.BankCost[banks]) * Numbers.Extra(Numbers.SuperchargerCost[Blower])
                    * Numbers.Extra(Numbers.TurboCost[turbo]) * Numbers.Extra(Numbers.CoolingCost[cool]) * Numbers.Extra(Numbers.PlaceCost[at] + (shaft > 0 ? Numbers.ShaftCost + Numbers.ShaftMetreCost * shaft : 0) + contra * Numbers.ContraGear)
                + Numbers.Propeller * Mathf.Sqrt(grip / 1200) * dia / 3.4f * Numbers.BladeEraCost[era] * Numbers.Extra(Numbers.BladeCost[blades]) * (contra == 1 ? Numbers.Extra(Numbers.ContraCost) : 1)
                + (spin > 0 ? Numbers.Spinner : 0) + (cover > 0 ? Numbers.CowlCost + Numbers.CowlKg * cowlKg : 0);
            f.fuel = f.horsepower * Numbers.FuelPerHorsepower * Numbers.FuelEra[era] * Numbers.FuelSupercharger[Blower] * (turbo > 0 ? Numbers.FuelTurbo : 1) * .4536f / 3600;
            f.best = Mathf.Min(f.full, Height(f.horsepower / f.most)) * EnginePower.Kerbin; f.top = EnginePower.Ceiling(f);
            return f;
        }
    }

    public class EngineFigures
    {
        /// <summary>horsepower; used = what the propeller can take of it, most and least = what it could take and needs; heights in km: full = the engine keeps its
        /// power up to here on Earth. In the game: best = engine and propeller together do, top = see EnginePower.Ceiling; thrust in kN standing still; weights in tonnes; fuel in kg a second.</summary>
        public float horsepower, used, most, least, full, best, top, thrust, bare, tonnes, hitPoints, cost, fuel;
    }
}
