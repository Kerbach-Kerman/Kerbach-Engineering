// The choices that make up a designed piston engine, and what they come to: power, weight, cost, hit points. No Unity scene, no window: tests run it alone.
// Plan and sources: the formulas were tried on 15 real radials. Finished engines never use them, they keep their real figures.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>EVERY PLACEHOLDER IN ONE PLACE. Costs, weights and power per litre are rough until the research on real engines is in: replace the numbers
    /// here and nothing else. Eras: WWI, Interwar, Early WWII, Late WWII, Postwar.</summary>
    public static class Rough
    {
        // power
        public static readonly float[] HorsepowerPerLitre = { 11, 18, 31, 41.5f, 52 };          // with the era's best supercharger, 2.5 litres a cylinder
        public static readonly float[] SuperchargerPower = { .68f, .88f, 1 };                   // none, one stage, two stages
        public const float TurboPower = .04f, LiquidPower = 1.15f, FanPower = .97f, ShaftLoss = .005f;     // for each turbo; for each metre of shaft
        // up to where the engine keeps its power, km; and what turbos add to that: one, two, for each number of supercharger stages
        public static readonly float[] FullHeight = { .5f, 2.5f, 5.5f }, TurboHeight = { 5, 5.5f, 4 };
        // propeller: horsepower that a blade can use, and needs at least, for each square metre of diameter
        public const float PropellerMost = 75, PropellerLeast = 5, ContraMost = 1.8f;
        public static readonly float[] BladeThrust = { 0, 1.05f, 1.03f, 1.01f, 1, .98f, .96f };    // one blade is the most efficient
        public const float ContraThrust = 1.06f;
        public const float FuelPerHorsepower = .55f;                                            // lb an hour
        public static readonly float[] FuelEra = { 1.15f, 1.05f, 1, .97f, .9f };

        // weight, tonnes
        public const float PerLitre = .0112f, PerHorsepower = .00032f, Mount = .025f, Blade = .0012f, SuperchargerStage = .03f, Turbo = .04f, TurboPerHorsepower = .00003f,
            Shaft = .03f, ShaftMetre = .014f, MiddleMount = .05f, Radiator = .02f, RadiatorPerHorsepower = .00006f;
        // hit points for each kg of engine: one hit in a radiator stops a liquid-cooled one; and for each kg of cowling
        public const float ToughAir = 1.2f, ToughLiquid = .8f, ToughCowl = 1.6f, TurboFrail = .09f, ShaftFrail = .04f;

        // cost, in funds. "times" = times the engine's own price, the rest is added
        public const float Base = 50, CostPerHorsepower = .11f, ExtraBankTimes = .2f, LiquidTimes = 1.2f;
        public static readonly float[] EraTimes = { 1.2f, 1.1f, 1, 1.15f, 1.5f }, SuperchargerTimes = { 1, 1.2f, 1.6f }, TurboTimes = { 1, 1.7f, 2.3f };
        public static readonly Dictionary<string, float> Cooling = new Dictionary<string, float> { { "open", 0 }, { "flaps", 25 }, { "fan", 120 }, { "chin", 60 }, { "ring", 90 }, { "sides", 90 }, { "flat", 40 }, { "pod", 50 }, { "away", 140 } };
        public static readonly Dictionary<string, float> Place = new Dictionary<string, float> { { "front", 0 }, { "rear", 40 }, { "mid", 260 } };
        public const float BladeCost = 6, ContraTimes = 2, ContraGearbox = 350, ShaftCost = 90, ShaftMetreCost = 110, Spinner = 12, CowlCost = 15, CowlKg = 1;
        public const float CowlSquareMetre = 12;                                                // kg of cowling
    }

    /// <summary>A shape to begin with: its name, and the choices it sets.</summary>
    public class Shape { public string name, about, set; }

    public class EngineDesign
    {
        public const string Radial = "Radial";
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };

        // the choices. Names and values are saved in craft files and in presets: never rename one
        public string layout = Radial, cool = "flaps", at = "front";
        public int era = 3, per = 9, banks = 2, sup = 2, turbo, liquid, blades = 4, contra, spin;
        public float lit = 2.6f, shaft, dia = 4, boost = 1, chord = 1;          // boost: harder driven than usual; chord: width of the blades against the usual
        // the cowling: none, a ring round the cylinders, closed. Then its shape, in shares of the engine's own size:
        public int cover = 2;
        public float mouth = .74f, reach = .43f, curve = .55f, round = 2;       // width of the opening; how far the lip is ahead of the cylinders; length of the curve behind it; 1 = a cone, 2 = an ellipse, more = blunter
        public float wide = 1, rear = 1.035f, tail, deep;                       // roominess; width at the joint against that; metres longer than the engine needs; how much deeper below than above
        public int scoop, bumps, stacks, lip;                                   // see the tables below
        public float scoopsize = 1;
        // the radiator of a liquid-cooled engine: size, width against height, length, 2 = oval to 5 = boxy, flaps shut to open, front to rear, picture of the core
        public float radsize = 1, radwide = 1, radlong = 1, radround = 2.8f, radflap = .4f, radplace;
        public int radcore;
        public static readonly string[] Cores = { "Honeycomb", "Fins", "Mesh", "Shutters" };
        // behind a closed cowling: a nacelle with a straight tail (1) or one that rises to the wing (2); its length, height and bluntness. For a propeller in the middle:
        // the fuselage look, width of its turning ring against the cowling's, metres of fuselage behind the propeller, width at the tail's joint against the ring
        public int nacelle, midlook;
        public float naclong = 1, naclift = 1, nacround = 2.3f, midring = .92f, midlong = .9f, midrear = .85f;
        public bool HasNacelle { get { return nacelle > 0 && cover == 2 && at != "mid"; } }
        public bool HasFuselage { get { return midlook > 0 && cover == 2 && at == "mid"; } }
        // the spinner: width against the hub's, length against the hub's, 1 = a cone, 2 = an ellipse
        public float spinwide = 1, spinlong = .66f, spinround = 1.4f;
        public int spincolor;

        public static readonly string[] Scoops = { "None", "On top", "Below", "Top and below", "Both sides" }, Stacks = { "Below", "Rows on the sides", "One each", "Two long pipes" };
        public static readonly string[] Colors = { "Like the cowling", "Bare metal", "Black", "Red", "Orange", "Blue", "Bronze", "Dark metal" }, Looks = { "paint", "alu", "black", "red", "orange", "blue", "copper", "iron" };

        // what every shape sets, so that nothing is left over from the one before
        const string Usual = "cover:2 mouth:.74 reach:.43 curve:.55 round:2 wide:1 rear:1.035 tail:0 deep:0 scoop:0 scoopsize:1 bumps:0 stacks:0 lip:0 ";
        public static readonly Shape[] Shapes = {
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
        // the cowlings and spinners of the first version, which had numbers only
        static readonly string[] Old = { "cover:0", "", "mouth:.57 reach:.52 curve:.72 round:1.9", "mouth:.67 reach:.56 curve:.95 round:1.8 stacks:1", "cover:1 mouth:.87 reach:.34 curve:.4", "mouth:.76 reach:.36 curve:.42 round:2.3 bumps:1", "mouth:.79 reach:.45 curve:.26 round:2.6",
            "mouth:.68 reach:.38 curve:.62 rear:.88", "mouth:.72 reach:.44 scoop:1", "mouth:.62 reach:.52 curve:.78 round:1.9 rear:1.16" };

        /// <summary>Another cowling to begin with. The spinner and all else stay.</summary>
        public void Begin(int shape) { Read(Usual + Shapes[Mathf.Clamp(shape, 0, Shapes.Length - 1)].set); Tidy(); }
        /// <summary>The shape that this cowling is, unchanged; or -1.</summary>
        public int Begun { get { string now = ToString(); for (int i = 0; i < Shapes.Length; i++) { EngineDesign d = Clone(); d.Begin(i); if (d.ToString() == now) return i; } return -1; } }

        public int Cylinders { get { return per * banks; } }
        public float Litres { get { return lit * Cylinders; } }
        /// <summary>Size of a cylinder against the 2.55 litres of an R-2800.</summary>
        public float Size { get { return Mathf.Pow(lit / 2.55f, 1f / 3); } }

        public string Name { get { return Cylinders + "-cylinder " + (banks > 1 ? banks + "-bank " : "") + layout.ToLowerInvariant(); } }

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
            if (layout != Radial) layout = Radial;                      // the others are still to be built
            era = Mathf.Clamp(era, 0, 4); per = Mathf.Clamp(per, 1, 9); banks = per == 1 ? 1 : Mathf.Clamp(banks, 1, 4);
            sup = Mathf.Clamp(sup, 0, 2); turbo = Mathf.Clamp(turbo, 0, 2); liquid = Mathf.Clamp(liquid, 0, 1); blades = Mathf.Clamp(blades, 1, 6);
            contra = Mathf.Clamp(contra, 0, 1); spin = Mathf.Clamp(spin, 0, 1); cover = Mathf.Clamp(cover, 0, 2);
            lit = Mathf.Clamp(Mathf.Round(lit * 10) / 10, .5f, 4); shaft = Mathf.Clamp(Mathf.Round(shaft * 10) / 10, 0, 4); dia = Mathf.Clamp(Mathf.Round(dia * 10) / 10, 1.5f, 6);
            boost = Within(boost, .5f, 2, .01f); chord = Within(chord, .6f, 1.8f, .05f);
            mouth = Within(mouth, .3f, .95f, .01f); reach = Within(reach, .2f, 1.6f, .01f); curve = Within(curve, .1f, 1.8f, .01f); round = Within(round, 1, 4, .1f); wide = Within(wide, 1, 1.5f, .01f);
            rear = Within(rear, .6f, 1.5f, .005f); tail = Within(tail, 0, 2, .05f); deep = Within(deep, 0, .7f, .01f); scoopsize = Within(scoopsize, .5f, 2.5f, .05f);
            radsize = Within(radsize, .5f, 2, .05f); radwide = Within(radwide, .5f, 2, .05f); radlong = Within(radlong, .5f, 2, .05f); radround = Within(radround, 2, 5, .1f); radflap = Within(radflap, 0, 1, .05f); radplace = Within(radplace, 0, 1, .05f); radcore = Mathf.Clamp(radcore, 0, Cores.Length - 1);
            spinwide = Within(spinwide, .8f, 2.6f, .05f); spinlong = Within(spinlong, .2f, 2, .02f); spinround = Within(spinround, 1, 3, .1f);
            scoop = Mathf.Clamp(scoop, 0, Scoops.Length - 1); stacks = Mathf.Clamp(stacks, 0, Stacks.Length - 1); bumps = Mathf.Clamp(bumps, 0, 1); lip = Mathf.Clamp(lip, 0, Colors.Length - 1); spincolor = Mathf.Clamp(spincolor, 0, Colors.Length - 1);
            string[] ways = liquid == 1 ? new[] { "ring", "chin", "sides", "flat", "pod", "away" } : new[] { "open", "flaps", "fan" };
            if (Array.IndexOf(ways, cool) < 0) cool = ways[0];
            if (at != "rear" && at != "mid") at = "front";
            nacelle = Mathf.Clamp(nacelle, 0, 2); midlook = Mathf.Clamp(midlook, 0, 1); naclong = Within(naclong, .4f, 2, .05f); naclift = Within(naclift, -1.5f, 1.5f, .05f); nacround = Within(nacround, 1.3f, 4, .1f);
            midring = Within(midring, .45f, 1.1f, .01f); midlong = Within(midlong, .3f, 3, .05f); midrear = Within(midrear, .4f, 1.3f, .01f);
            if (HasFuselage && (cool == "ring" || cool == "flat")) cool = "chin";      // there is no mouth
        }

        static float Within(float v, float least, float most, float step) { return Mathf.Clamp((float)Math.Round(Mathf.Round(v / step) * (double)step, 3), least, most); }

        // ---- what it comes to

        /// <summary>Air density at a height in km, against sea level; and the height for a density.</summary>
        public static float Thin(float km) { return km < 11 ? Mathf.Pow(1 - .02256f * km, 4.256f) : .297f * Mathf.Exp((11 - km) / 6.34f); }
        public static float Height(float density) { return density >= 1 ? 0 : density > .297f ? (1 - Mathf.Pow(density, 1 / 4.256f)) / .02256f : 11 - 6.34f * Mathf.Log(density / .297f); }

        public EngineFigures Figures()
        {
            var f = new EngineFigures(); float two = contra == 1 ? Rough.ContraMost : 1;
            f.horsepower = Mathf.Max(8, Rough.HorsepowerPerLitre[era] * Rough.SuperchargerPower[sup] / (sup > 0 || era > 1 ? 1 : .68f) * boost * (1 + Rough.TurboPower * turbo) * (liquid == 1 ? Rough.LiquidPower : 1)
                * (cool == "fan" ? Rough.FanPower : 1) * Litres * Mathf.Pow(2.5f / lit, .2f) * (1 - Rough.ShaftLoss * shaft));
            f.most = Rough.PropellerMost * blades * two * dia * dia; f.least = Rough.PropellerLeast * (1 + blades) * two * dia * dia;
            f.used = Mathf.Min(f.horsepower, f.most);
            // a small supercharger leaks more and drives less air: below 300 horsepower it helps less and less
            f.full = Rough.FullHeight[0] + (Rough.FullHeight[sup] - Rough.FullHeight[0] + (turbo > 0 ? Rough.TurboHeight[sup] : 0)) * Mathf.Min(1, Mathf.Pow(f.horsepower / 300, .4f));
            f.thrust = .0645f * Mathf.Pow(f.used * dia, 2f / 3) * Rough.BladeThrust[blades] * (1 - .06f * Mathf.Abs(chord - 1)) * (contra == 1 ? Rough.ContraThrust : 1) * Mathf.Min(1, f.horsepower / f.least);
            float cowlKg = cover == 0 ? 0 : cover == 1 ? 6 + 28 * Size * Size : Rough.CowlSquareMetre * 2 * Mathf.PI * .72f * Size * wide * (1 + .5f * deep) * ((reach + .24f * (banks - 1) + .55f + .2f * sup) * Size + tail) * (1 + .08f * bumps) + (scoop == 0 ? 0 : (scoop > 2 ? 2 : 1) * 5 * scoopsize * Size);
            if (HasNacelle) cowlKg += Rough.CowlSquareMetre * 2 * Mathf.PI * .72f * Size * wide * rear * EngineBuilder.NacelleLong * naclong * Size * .75f;
            if (HasFuselage) cowlKg += Rough.CowlSquareMetre * 2 * Mathf.PI * .72f * Size * wide * midring * (midlong * (1 + midrear) / 2 + shaft * .97f + .4f);
            f.bare = Rough.PerLitre * Litres + Rough.PerHorsepower * f.horsepower + Rough.Mount + blades * (1 + contra) * Rough.Blade * dia * dia * (.5f + .5f * chord) + sup * Rough.SuperchargerStage + turbo * (Rough.Turbo + Rough.TurboPerHorsepower * f.horsepower)
                + (shaft > 0 ? Rough.Shaft + Rough.ShaftMetre * shaft : 0) + (at == "mid" ? Rough.MiddleMount : 0) + (liquid == 1 ? (Rough.Radiator + Rough.RadiatorPerHorsepower * f.horsepower) * (cool == "away" ? 1 : .6f + .4f * radsize) : 0);
            f.tonnes = f.bare + cowlKg / 1000;
            f.hitPoints = 1000 * f.bare * (liquid == 1 ? Rough.ToughLiquid : Rough.ToughAir) * (1 - Rough.TurboFrail * turbo) * (1 - Rough.ShaftFrail * shaft) / Mathf.Sqrt(boost) + Rough.ToughCowl * cowlKg;
            f.cost = (Rough.Base + f.horsepower * Rough.CostPerHorsepower) * Mathf.Max(1, boost) * Rough.EraTimes[era] * (1 + Rough.ExtraBankTimes * (banks - 1)) * Rough.SuperchargerTimes[sup] * Rough.TurboTimes[turbo] * (liquid == 1 ? Rough.LiquidTimes : 1)
                + Rough.Cooling[cool] + blades * Rough.BladeCost * Mathf.Pow(dia, 1.2f) * (contra == 1 ? Rough.ContraTimes : 1) + contra * Rough.ContraGearbox + Rough.Place[at]
                + (shaft > 0 ? Rough.ShaftCost + Rough.ShaftMetreCost * shaft : 0) + (spin > 0 ? Rough.Spinner : 0) + (cover > 0 ? Rough.CowlCost + Rough.CowlKg * cowlKg : 0);
            f.fuel = f.horsepower * Rough.FuelPerHorsepower * Rough.FuelEra[era] * .4536f / 3600;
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
