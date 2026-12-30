// Real radial engines as designs: every choice shows in the designer window and can be changed. Made to look like the engine on an aircraft it flew with, and "boost"
// is set so that the takeoff power is the real one. The finished parts of the same engines (kerbach_...) stay as they are.
using System.Linq;

namespace KerbachEngineering.Design
{
    public class EnginePreset
    {
        public string part, name, about, country, design;       // part: the finished engine
        EnginePreset(string part, string name, string about, string country, string design) { this.part = part; this.name = name; this.about = about; this.country = country; this.design = EngineDesign.Parse(design).ToString(); }

        public static readonly EnginePreset[] All = {
            new EnginePreset("kerbach_jupiter7", "Jupiter VII", "interwar biplane fighters", "Britain", "era:1 per:9 banks:1 lit:3.2 sup:1 cool:open blades:2 dia:2.7 cover:0 boost:0.67"),
            new EnginePreset("kerbach_r1340", "R-1340 Wasp", "with a ring, as on the P-26", "USA", "era:1 per:9 banks:1 lit:2.4 sup:1 cool:open blades:2 dia:2.7 cover:1 mouth:.86 reach:.36 curve:.42 wide:1.04 lip:1 boost:0.96"),
            new EnginePreset("kerbach_mercury", "Mercury", "Gladiator: dark ring, bumps", "Britain", "era:1 per:9 banks:1 lit:2.8 sup:1 cool:open blades:3 dia:3.2 cover:2 mouth:.84 reach:.28 curve:.24 round:2.2 bumps:1 rear:.95 stacks:3 lip:7 spin:1 spinwide:.8 spinlong:.34 spinround:2 boost:1.23"),
            new EnginePreset("kerbach_m62", "M-62", "I-153: blunt, small mouth, spinner", "USSR", "era:2 per:9 banks:1 lit:3.3 sup:1 speeds:2 cool:open blades:3 dia:2.8 cover:2 mouth:.5 reach:.5 curve:.34 round:2.8 rear:.95 stacks:2 spin:1 spinwide:1.15 spinlong:.8 spinround:1.5 boost:0.93"),
            new EnginePreset("kerbach_bmw132", "BMW 132", "short cowling, wide mouth", "Germany", "era:2 per:9 banks:1 lit:3.1 sup:1 cool:open blades:3 dia:3.2 cover:2 mouth:.84 reach:.32 curve:.38 round:2 rear:.85 lip:1 boost:0.84"),
            new EnginePreset("kerbach_r1820", "R-1820 Cyclone", "B-17: round, turbo below", "USA", "era:2 per:9 banks:1 lit:3.3 sup:1 turbo:1 cool:flaps blades:3 dia:3.4 cover:2 mouth:.68 reach:.44 curve:.6 round:2.1 rear:.95 boost:1.13"),
            new EnginePreset("kerbach_a74", "Fiat A.74", "CR.42: bumps, pointed spinner", "Italy", "era:1 per:7 banks:2 lit:2.2 sup:1 cool:flaps blades:3 dia:2.8 cover:2 mouth:.72 reach:.34 curve:.42 round:2.2 bumps:1 rear:.95 stacks:2 spin:1 spinwide:1.1 spinlong:1 spinround:1.3 boost:1.13"),
            new EnginePreset("kerbach_sakae12", "Sakae 12", "A6M: black, smooth, scoop below", "Japan", "era:2 per:7 banks:2 lit:2 sup:1 cool:flaps blades:3 dia:2.9 cover:2 mouth:.66 reach:.48 curve:.75 round:1.9 rear:.92 scoop:2 scoopsize:.8 lip:2 spin:1 spinwide:1.05 spinlong:.72 spinround:1.6 spincolor:1 boost:0.85"),
            new EnginePreset("kerbach_r1830", "R-1830 Twin Wasp", "C-47: plain and round", "USA", "era:2 per:7 banks:2 lit:2.1 sup:1 cool:flaps blades:3 dia:3 cover:2 mouth:.78 reach:.42 curve:.5 round:2.1 rear:1 scoop:1 scoopsize:.8 boost:1.03"),
            new EnginePreset("kerbach_hercules", "Hercules", "bronze ring, long pipes", "Britain", "era:3 per:7 banks:2 lit:2.8 sup:1 speeds:2 cool:flaps blades:4 dia:3.9 cover:2 mouth:.8 reach:.5 curve:.4 round:2.2 rear:.95 stacks:3 lip:6 scoop:1 scoopsize:1.1 spin:1 spinwide:1.1 spinlong:.8 boost:1.03"),
            new EnginePreset("kerbach_bmw801", "BMW 801", "Fw 190: fan, side scoops, side exhausts", "Germany", "era:2 per:7 banks:2 lit:3 sup:1 speeds:2 cool:fan blades:3 dia:3.3 cover:2 mouth:.66 reach:.56 curve:.6 round:2.1 rear:.97 tail:0.25 stacks:1 scoop:4 scoopsize:.9 spin:1 spinwide:1.2 spinlong:.56 spinround:2 spincolor:2 chord:1.3 boost:1.13"),
            new EnginePreset("kerbach_ash82", "ASh-82FN", "La-5: scoop on top, side pipes", "USSR", "era:3 per:7 banks:2 lit:2.9 sup:1 speeds:2 cool:open blades:3 dia:3.1 cover:2 mouth:.6 reach:.6 curve:.55 round:2.2 rear:1 tail:0.25 stacks:3 scoop:1 scoopsize:1.3 spin:1 spinwide:1.3 spinlong:.76 spinround:1.8 spincolor:3 chord:1.2 boost:1.07"),
            new EnginePreset("kerbach_r2800", "R-2800 Double Wasp", "Corsair: big round mouth", "USA", "era:3 per:9 banks:2 lit:2.6 sup:2 cool:flaps blades:3 dia:4.1 cover:2 mouth:.78 reach:.43 curve:.55 round:2.1 rear:1.04 stacks:0 boost:0.98"),
            new EnginePreset("kerbach_r2800_four", "R-2800, 4 blades", "Thunderbolt: deep oval cowling", "USA", "era:3 per:9 banks:2 lit:2.6 sup:2 cool:flaps blades:4 dia:4 cover:2 mouth:.7 reach:.46 curve:.55 round:2.1 rear:1.02 deep:.3 tail:.3 chord:1.2 boost:1.03"),
            new EnginePreset("kerbach_centaurus", "Centaurus", "Tempest II: tight, large spinner", "Britain", "era:3 per:9 banks:2 lit:3 sup:1 speeds:2 cool:open blades:4 dia:3.9 cover:2 mouth:.6 reach:.66 curve:.85 round:1.9 rear:.94 tail:0.5 stacks:1 spin:1 spinwide:1.45 spinlong:.95 spinround:1.8 boost:1.08"),
            new EnginePreset("kerbach_r3350", "R-3350 Turbo Compound", "Skyraider: short, wide, blunt", "USA", "era:4 per:9 banks:2 lit:3 sup:1 speeds:2 turbo:0 cool:flaps blades:4 dia:4.1 cover:2 mouth:.76 reach:.38 curve:.32 round:2.7 wide:1.08 rear:1.06 tail:0.25 stacks:2 scoop:1 scoopsize:1.3 chord:1.4 boost:1.31"),
        };

        /// <summary>Its place in the list if the design is one of these, unchanged; or -1.</summary>
        public static int Of(string design) { return System.Array.FindIndex(All, p => p.design == design); }
    }
}
