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
        public const float PerLitre = .0125f, PerHorsepower = .00035f, Mount = .04f, Blade = .0012f, SuperchargerStage = .03f, Turbo = .04f, TurboPerHorsepower = .00003f,
            Shaft = .03f, ShaftMetre = .014f, MiddleMount = .05f, Radiator = .02f, RadiatorPerHorsepower = .00006f;
        // hit points for each kg of engine: one hit in a radiator stops a liquid-cooled one; and for each kg of cowling
        public const float ToughAir = 1.2f, ToughLiquid = .8f, ToughCowl = 1.6f, TurboFrail = .09f, ShaftFrail = .04f;

        // cost, in funds. "times" = times the engine's own price, the rest is added
        public const float Base = 50, CostPerHorsepower = .11f, ExtraBankTimes = .2f, LiquidTimes = 1.2f;
        public static readonly float[] EraTimes = { 1.2f, 1.1f, 1, 1.15f, 1.5f }, SuperchargerTimes = { 1, 1.2f, 1.6f }, TurboTimes = { 1, 1.7f, 2.3f };
        public static readonly Dictionary<string, float> Cooling = new Dictionary<string, float> { { "open", 0 }, { "flaps", 25 }, { "fan", 120 }, { "chin", 60 }, { "ring", 90 }, { "away", 140 } };
        public static readonly Dictionary<string, float> Place = new Dictionary<string, float> { { "front", 0 }, { "rear", 40 }, { "mid", 260 } };
        public const float BladeCost = 6, ContraTimes = 2, ContraGearbox = 350, ShaftCost = 90, ShaftMetreCost = 110, Spinner = 12, CowlCost = 15, CowlKg = 1;
    }

    /// <summary>One shape of cowling. Measures are shares of the engine's own size; see EngineBuilder.Cowling.</summary>
    public class Cowl
    {
        public string name, about, era, country;
        public float kg;                                    // for an 18-cylinder engine of 46 litres
        public float mouth = .74f, ahead = .43f, nose = .55f, round = 2, rear = 1.035f;      // width of the opening; how far it reaches ahead of the cylinders; length of the curve; 2 = an ellipse, more = blunter; width at the joint
        public bool ring, bumps, scoop, plain, tight;       // a short ring only; a bump over each cylinder; a scoop on top; no flaps and exhausts behind; close round the cylinders
    }

    public class EngineDesign
    {
        public const string Radial = "Radial";
        public static readonly string[] Eras = { "WWI", "Interwar", "Early WWII", "Late WWII", "Postwar" };

        // the choices. Names and values are saved in craft files and in presets: never rename one
        public string layout = Radial, cool = "flaps", at = "front";
        public int era = 3, per = 9, banks = 2, sup = 2, turbo, liquid, blades = 4, contra, spin, cowl = 1;
        public float lit = 2.6f, shaft, dia = 4;

        public static readonly Cowl[] Cowls = {
            new Cowl { name = "Bare", about = "No cowling" },
            new Cowl { name = "Gulper", about = "Round and open, big mouth", era = "Late WWII", country = "USA", kg = 110 },
            new Cowl { name = "Snacker", about = "Tight, with a small mouth", era = "Late WWII", country = "Germany", kg = 95, mouth = .57f, ahead = .52f, nose = .72f, round = 1.9f },
            new Cowl { name = "Sleeper", about = "Long and smooth, exhausts behind", era = "Late WWII", country = "Britain", kg = 130, mouth = .67f, ahead = .56f, nose = .95f, round = 1.8f, plain = true },
            new Cowl { name = "Teapot", about = "Short ring, cylinders show behind", era = "Interwar", country = "USA", kg = 50, mouth = .87f, ahead = .34f, nose = .40f, ring = true },
            new Cowl { name = "Biscuit", about = "Bumps over each cylinder", era = "Interwar", country = "Britain", kg = 75, mouth = .76f, ahead = .36f, nose = .42f, round = 2.3f, bumps = true, tight = true },
            new Cowl { name = "Barrel", about = "Straight sides, blunt nose", era = "Early WWII", country = "USSR", kg = 90, mouth = .79f, ahead = .45f, nose = .26f, round = 2.6f },
            new Cowl { name = "Thimble", about = "Short and rounded", era = "Early WWII", country = "Japan", kg = 70, mouth = .68f, ahead = .38f, nose = .62f, round = 2, rear = .88f },
            new Cowl { name = "Letterbox", about = "Scoop on top rams air in", era = "Early WWII", country = "Italy", kg = 100, mouth = .72f, ahead = .44f, nose = .55f, scoop = true },
            new Cowl { name = "Trumpet", about = "Flares towards the rear", era = "Postwar", country = "Britain", kg = 115, mouth = .62f, ahead = .52f, nose = .78f, round = 1.9f, rear = 1.16f },
        };

        public int Cylinders { get { return per * banks; } }
        public float Litres { get { return lit * Cylinders; } }
        public Cowl Cowling { get { return Cowls[cowl]; } }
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
            foreach (string pair in (text ?? "").Split(' ')) { int at = pair.IndexOfAny(new[] { ':', '=' }); if (at > 0) design.Set(pair.Substring(0, at), pair.Substring(at + 1)); }
            design.Tidy();
            return design;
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
            contra = Mathf.Clamp(contra, 0, 1); spin = Mathf.Clamp(spin, 0, 2); cowl = Mathf.Clamp(cowl, 0, Cowls.Length - 1);
            lit = Mathf.Clamp(Mathf.Round(lit * 10) / 10, .5f, 4); shaft = Mathf.Clamp(Mathf.Round(shaft * 10) / 10, 0, 4); dia = Mathf.Clamp(Mathf.Round(dia * 10) / 10, 1.5f, 6);
            string[] ways = liquid == 1 ? new[] { "ring", "chin", "away" } : new[] { "open", "flaps", "fan" };
            if (Array.IndexOf(ways, cool) < 0) cool = ways[0];
            if (at != "rear" && at != "mid") at = "front";
        }

        // ---- what it comes to

        /// <summary>Air density at a height in km, against sea level; and the height for a density.</summary>
        public static float Thin(float km) { return km < 11 ? Mathf.Pow(1 - .02256f * km, 4.256f) : .297f * Mathf.Exp((11 - km) / 6.34f); }
        public static float Height(float density) { return density >= 1 ? 0 : density > .297f ? (1 - Mathf.Pow(density, 1 / 4.256f)) / .02256f : 11 - 6.34f * Mathf.Log(density / .297f); }

        public EngineFigures Figures()
        {
            var f = new EngineFigures(); float two = contra == 1 ? Rough.ContraMost : 1;
            f.horsepower = Mathf.Max(8, Rough.HorsepowerPerLitre[era] * Rough.SuperchargerPower[sup] / (sup > 0 || era > 1 ? 1 : .68f) * (1 + Rough.TurboPower * turbo) * (liquid == 1 ? Rough.LiquidPower : 1)
                * (cool == "fan" ? Rough.FanPower : 1) * Litres * Mathf.Pow(2.5f / lit, 1f / 3) * (1 - Rough.ShaftLoss * shaft));
            f.most = Rough.PropellerMost * blades * two * dia * dia; f.least = Rough.PropellerLeast * (1 + blades) * two * dia * dia;
            f.used = Mathf.Min(f.horsepower, f.most);
            f.full = Rough.FullHeight[sup] + (turbo > 0 ? Rough.TurboHeight[sup] : 0);
            f.best = Mathf.Min(f.full, Height(f.horsepower / f.most)); f.top = Mathf.Min(Height(.3f * Thin(f.full)), Height(.3f * f.horsepower / f.most));
            f.thrust = .0645f * Mathf.Pow(f.used * dia, 2f / 3) * Rough.BladeThrust[blades] * (contra == 1 ? Rough.ContraThrust : 1) * Mathf.Min(1, f.horsepower / f.least);
            float cowlKg = Cowling.kg * Mathf.Min(1.6f, .35f + Litres / 70);
            f.bare = Rough.PerLitre * Litres + Rough.PerHorsepower * f.horsepower + Rough.Mount + blades * (1 + contra) * Rough.Blade * dia * dia + sup * Rough.SuperchargerStage + turbo * (Rough.Turbo + Rough.TurboPerHorsepower * f.horsepower)
                + (shaft > 0 ? Rough.Shaft + Rough.ShaftMetre * shaft : 0) + (at == "mid" ? Rough.MiddleMount : 0) + (liquid == 1 ? Rough.Radiator + Rough.RadiatorPerHorsepower * f.horsepower : 0);
            f.tonnes = f.bare + cowlKg / 1000;
            f.hitPoints = 1000 * f.bare * (liquid == 1 ? Rough.ToughLiquid : Rough.ToughAir) * (1 - Rough.TurboFrail * turbo) * (1 - Rough.ShaftFrail * shaft) + Rough.ToughCowl * cowlKg;
            f.cost = (Rough.Base + f.horsepower * Rough.CostPerHorsepower) * Rough.EraTimes[era] * (1 + Rough.ExtraBankTimes * (banks - 1)) * Rough.SuperchargerTimes[sup] * Rough.TurboTimes[turbo] * (liquid == 1 ? Rough.LiquidTimes : 1)
                + Rough.Cooling[cool] + blades * Rough.BladeCost * Mathf.Pow(dia, 1.2f) * (contra == 1 ? Rough.ContraTimes : 1) + contra * Rough.ContraGearbox + Rough.Place[at]
                + (shaft > 0 ? Rough.ShaftCost + Rough.ShaftMetreCost * shaft : 0) + (spin > 0 ? Rough.Spinner : 0) + (cowl > 0 ? Rough.CowlCost + Rough.CowlKg * cowlKg : 0);
            f.fuel = f.horsepower * Rough.FuelPerHorsepower * Rough.FuelEra[era] * .4536f / 3600;
            return f;
        }
    }

    public class EngineFigures
    {
        /// <summary>horsepower; used = what the propeller can take of it, most and least = what it could take and needs; heights in km: full = the engine keeps its
        /// power up to here, best = engine and propeller together, top = 30 % left; thrust in kN standing still; weights in tonnes; fuel in kg a second.</summary>
        public float horsepower, used, most, least, full, best, top, thrust, bare, tonnes, hitPoints, cost, fuel;
    }
}
