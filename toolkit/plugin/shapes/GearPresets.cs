// Ready-made landing gears: basic sizes, and gears close to those of real aircraft. Tire sizes are the real ones where known; heights, leans and
// weights are estimates. Plain data, so tests/GearTests.cs can build every one.
using System.Collections.Generic;

namespace KerbachEngineering.Shapes
{
    public class GearPreset
    {
        public string name, note;
        public bool real;                   // of a real aircraft, not a basic size
        public bool steers, brakes = true;
        public GearSize size;

        static GearSize Size(bool folds, int style, float tonnes, float tire, float width, float height, float lean, float splay, int fold, bool flat, int cover)
        {
            return new GearSize { folds = folds, style = style, rating = tonnes, tire = tire, width = width, height = height, lean = lean, splay = splay, fold = fold, flat = flat, cover = cover };
        }

        static GearPreset Basic(string name, string note, GearSize size) { return new GearPreset { name = name, note = note, size = size, brakes = !size.old }; }
        static GearPreset Steered(string name, string note, GearSize size) { return new GearPreset { name = name, note = note, size = size, steers = true, brakes = false }; }
        static GearPreset Real(string name, string note, GearSize size) { return new GearPreset { name = name, note = note, size = size, real = true, brakes = !size.old }; }
        static GearSize With(GearSize size, int abreast, int axles) { size.abreast = abreast; size.axles = axles; return size; }
        static GearSize Turned(GearSize size, float turn) { size.turn = turn; return size; }
        static GearSize Old(GearSize size, float axle) { size.old = true; size.axle = axle; return size; }

        const int In = GearSize.In, Out = GearSize.Out, Ahead = GearSize.Forward, Back = GearSize.Backward, Strut = GearSize.Strut, Fork = GearSize.Fork, Struts = GearSize.Struts;

        public static readonly List<GearPreset> All = new List<GearPreset>
        {
            // retracting: basic sizes
            Basic("Light", "Trainers and small fighters", Size(true, Strut, 1, .55f, .15f, 1.25f, 5, 3, In, false, 2)),
            Basic("Fighter", "Single-engine fighters", Size(true, Strut, 2.5f, .70f, .19f, 1.6f, 6, 3, In, false, 2)),
            Basic("Heavy fighter", "Big fighters and light bombers", Size(true, Strut, 6, .90f, .27f, 1.9f, 4, 0, Back, true, 2)),
            Basic("Bomber", "One big wheel, folds into the engine nacelle", Size(true, Fork, 13, 1.35f, .42f, 2.4f, 3, 0, Back, false, 0)),
            Basic("Heavy, twin wheels", "Big bombers", With(Size(true, Strut, 28, 1.40f, .42f, 2.7f, 0, 0, Ahead, false, 1), 2, 1)),
            Basic("Heavy, four wheels", "The biggest aircraft", With(Size(true, Strut, 80, 1.50f, .50f, 3.4f, 0, 0, Back, false, 1), 2, 2)),
            Basic("Airliner, four wheels", "Folds inward, the truck turns to fit beside the leg", Turned(With(Size(true, Strut, 55, 1.17f, .41f, 2.9f, 0, 0, In, false, 1), 2, 2), 60)),
            Basic("Airliner, six wheels", "Folds back into a pod, the truck turns over", Turned(With(Size(true, Strut, 45, .93f, .30f, 2.7f, 0, 0, Back, false, 1), 2, 3), 180)),
            Steered("Nose wheel", "Steers, without brakes", Size(true, Fork, 1.2f, .55f, .17f, 1.4f, 0, 0, Back, false, 1)),
            Steered("Tail wheel", "Steers, without brakes", Size(true, Fork, .4f, .32f, .11f, .5f, -25, 0, Back, false, 0)),
            // retracting: real
            Real("Spitfire IX", "Folds outward, narrow track", Size(true, Strut, 1.9f, .61f, .19f, 1.55f, 8, 4, Out, false, 2)),
            Real("Bf 109 G", "660 x 160 mm tires, splayed legs, folds outward", Size(true, Strut, 1.7f, .66f, .16f, 1.6f, 10, 14, Out, false, 2)),
            Real("Fw 190 A", "700 x 175 mm tires, folds inward", Size(true, Strut, 2.2f, .70f, .175f, 1.8f, 8, -5, In, false, 2)),
            Real("P-40E", "Folds back, the wheel turns flat", Size(true, Strut, 2, .69f, .22f, 1.6f, 5, 0, Back, true, 1)),
            Real("P-51D", "27 inch tires, folds inward", Size(true, Strut, 2.6f, .69f, .22f, 1.65f, 4, 2, In, false, 2)),
            Real("F4U Corsair", "32 inch tires, folds back, the wheel turns flat", Size(true, Strut, 3, .81f, .20f, 1.75f, 3, 0, Back, true, 1)),
            Real("A6M2 Zero", "600 x 175 mm tires, folds inward", Size(true, Strut, 1.3f, .60f, .175f, 1.55f, 6, 2, In, false, 2)),
            Real("La-5FN", "650 x 200 mm tires, folds inward", Size(true, Strut, 1.7f, .65f, .20f, 1.5f, 8, 2, In, false, 2)),
            Real("Yak-9", "600 x 180 mm tires, folds inward", Size(true, Strut, 1.6f, .60f, .18f, 1.45f, 8, 2, In, false, 2)),
            Real("Me 262 A", "840 x 300 mm tires, folds inward", Size(true, Strut, 3.5f, .84f, .30f, 1.5f, 2, 0, In, false, 2)),
            Real("B-17G", "56 inch tire, folds forward", Size(true, Strut, 14, 1.42f, .48f, 2.4f, 0, 0, Ahead, false, 0)),
            Real("Tu-95", "Four 1.5 m wheels, folds back", With(Size(true, Strut, 85, 1.50f, .50f, 3.5f, 0, 0, Back, false, 1), 2, 2)),
            // fixed: basic sizes
            Basic("Light", "A bare leg", Size(false, Strut, .8f, .50f, .13f, 1.1f, 5, 8, Out, false, 0)),
            Basic("Fighter with spats", "A streamlined leg and wheel cover", Size(false, Strut, 1.5f, .65f, .17f, 1.4f, 5, 8, Out, false, 2)),
            Basic("Dive bomber with spats", "Heavy trousers and spats", Size(false, Strut, 3.5f, .84f, .30f, 1.7f, 4, 0, Out, false, 2)),
            Basic("First war axle", "Struts and half an axle: place it with mirror symmetry", Old(Size(false, Struts, .5f, .70f, .08f, 1.15f, 8, 14, Out, false, 0), .5f)),
            Basic("Transport", "One big wheel on a strong leg", Size(false, Strut, 7, 1.15f, .38f, 1.9f, 0, 3, Out, false, 0)),
            Steered("Nose wheel", "Steers, without brakes", Size(false, Fork, .8f, .45f, .14f, 1.1f, 0, 0, Back, false, 0)),
            Steered("Tail wheel", "Steers, without brakes", Size(false, Fork, .3f, .26f, .09f, .42f, -25, 0, Back, false, 0)),
            // fixed: real
            Real("Sopwith Camel", "700 x 75 mm tires", Old(Size(false, Struts, .45f, .70f, .075f, 1.1f, 6, 16, Out, false, 0), .55f)),
            Real("Fokker Dr.I", "A small wing round the axle", Old(Size(false, Struts, .4f, .70f, .085f, 1.1f, 4, 18, Out, false, 1), .6f)),
            Real("SPAD S.XIII", "Wooden struts", Old(Size(false, Struts, .55f, .70f, .09f, 1.15f, 6, 14, Out, false, 0), .5f)),
            Real("CR.42 Falco", "Trousers and spats", Size(false, Strut, 1.4f, .65f, .17f, 1.3f, 4, 10, Out, false, 2)),
        };
    }
}
