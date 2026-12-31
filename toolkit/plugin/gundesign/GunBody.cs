// The rear halves of five finished guns, as ww2_guns.py builds them: a designed gun takes the one nearest in caliber and scales it, so it wears the same painted details.
// Measures are the finished gun's own: x = metres behind its muzzle, y = up from the bore, w = half width.
using System.Linq;

namespace KerbachEngineering.Design
{
    public class GunBody
    {
        /// <summary>A side outline pulled out to both sides. art: "" = the gun's own side and top views, else one plain swatch. skip: faces that nobody sees (l r sides, t b top and bottom, f k front and back).</summary>
        public class Slab { public float[] at; public float w, top, side; public string art = "", end = "black", skip = ""; }
        /// <summary>A round piece: x, r, x, r ... from front to rear.</summary>
        public class Round { public float[] at; public float up, side; public string art; public bool closed; public int around = 10; }

        public string art; public float caliber, upTo, front, rear, under, top, wide, feedFrom, feedTo, feedUp, feedSide, neck, slim;       // neck: up to here the front is no wider than a barrel, slim: its radius there
        public float[] view;                                    // the painted side view: x from, x to, bottom, top, half width (gun_bands.py)
        public Slab[] slabs; public Round[] rounds;

        static Slab B(float x0, float x1, float y0, float y1, float w, string skip = "", string end = "black", string art = "", float side = 0) { return new Slab { at = new[] { x0, y0, x1, y0, x1, y1, x0, y1 }, w = w, top = w, skip = skip, end = end, art = art, side = side }; }
        static Slab P(float w, float top, string skip, string end, params float[] at) { return new Slab { at = at, w = w, top = top, skip = skip, end = end }; }
        static Round R(string art, float up, float side, bool closed, params float[] at) { return new Round { art = art, up = up, side = side, closed = closed, at = at }; }

        public static GunBody For(float caliber) { return All.First(b => caliber <= b.upTo); }

        public static readonly GunBody[] All = {
            new GunBody { art = "browning303", caliber = 7.7f, upTo = 10, front = .505f, rear = 1.135f, under = -.080f, top = .062f, wide = .034f, feedFrom = .635f, feedTo = .755f, feedUp = 0.018f, feedSide = 0.031f, neck = .590f, slim = .030f, view = new[] { .590f, 1.045f, -.081f, .064f, .034f },
                slabs = new[] { B(.590f, 1.043f, -.077f, .052f, .031f, "", "plate"), P(.026f, .021f, "b", "iron", .632f, .052f, .765f, .052f, .754f, .062f, .640f, .062f), B(.770f, 1.020f, .052f, .058f, .020f, "bf"),
                    B(1.020f, 1.043f, -.080f, .055f, .0335f, "", "plate"), B(.882f, .898f, -.007f, .005f, .013f, "l", "iron", "iron", .043f) },
                rounds = new[] { R("t_steel", 0, 0, false, .505f, .018f, .507f, .0255f, .532f, .030f, .592f, .030f), R("t_steel", 0, 0, true, 1.043f, .0185f, 1.135f, .0185f) } },
            new GunBody { art = "anm2", caliber = 12.7f, upTo = 16, front = .632f, rear = 1.430f, under = -.064f, top = .097f, wide = .042f, feedFrom = .862f, feedTo = .968f, feedUp = 0.045f, feedSide = 0.034f, neck = .774f, slim = .040f, view = new[] { .772f, 1.378f, -.066f, .099f, .042f },
                slabs = new[] { B(.774f, 1.362f, -.064f, .076f, .034f, "", "plate"), B(.775f, .825f, -.050f, .049f, .040f, "", "plate"), P(.038f, .033f, "b", "black", .820f, .076f, 1.090f, .076f, 1.080f, .089f, .826f, .089f),
                    B(1.094f, 1.356f, .076f, .084f, .030f, "b"), B(1.060f, 1.090f, .086f, .097f, .015f, "b", "iron"), B(1.360f, 1.376f, -.064f, .072f, .036f, "", "plate"), B(1.142f, 1.158f, .002f, .018f, .024f, "l", "iron", "iron", .058f) },
                rounds = new[] { R("t_cast", 0, 0, false, .632f, .028f, .635f, .039f, .778f, .040f), R("t_steel", .025f, 0, true, 1.376f, .0205f, 1.430f, .0205f) } },
            new GunBody { art = "mg151", caliber = 20, upTo = 25, front = .739f, rear = 1.766f, under = -.100f, top = .106f, wide = .094f, feedFrom = 1.025f, feedTo = 1.185f, feedUp = 0.026f, feedSide = 0.092f, neck = .835f, slim = .040f, view = new[] { .978f, 1.738f, -.102f, .110f, .094f },
                slabs = new[] { P(.056f, .056f, "t", "black", .980f, -.100f, 1.400f, -.100f, 1.480f, -.066f, 1.720f, -.066f, 1.720f, .040f, .980f, .040f), B(.980f, 1.720f, .040f, .041f, .056f, "lrbfk"),
                    P(.040f, .040f, "b", "plate", .980f, .041f, 1.735f, .041f, 1.735f, .076f, 1.700f, .092f, .980f, .092f), P(.032f, .026f, "b", "iron", 1.020f, .092f, 1.200f, .092f, 1.180f, .106f, 1.030f, .106f),
                    B(1.005f, 1.205f, -.016f, .068f, .092f, "", "cast"), B(1.710f, 1.728f, -.070f, .040f, .058f, "", "plate"), B(1.300f, 1.450f, -.052f, -.018f, .010f, "l", "cast", "cast", .066f) },
                rounds = new[] { R("t_steel", 0, 0, false, .739f, .0205f, .741f, .036f, .775f, .038f, .836f, .040f), R("t_cast", -.005f, 0, false, .835f, .036f, .838f, .079f, .955f, .079f, .985f, .084f), R("t_steel", -.010f, 0, true, 1.728f, .033f, 1.766f, .033f),
                    R("t_steel", -.035f, .066f, true, 1.450f, .008f, 1.560f, .008f) } },
            new GunBody { art = "mk108", caliber = 30, upTo = 34, front = .404f, rear = 1.057f, under = -.088f, top = .122f, wide = .100f, feedFrom = .650f, feedTo = .830f, feedUp = -0.009f, feedSide = 0.098f, neck = .440f, slim = .047f, view = new[] { .568f, 1.052f, -.090f, .124f, .100f },
                slabs = new[] { P(.098f, .098f, "", "plate", .570f, -.088f, 1.030f, -.088f, 1.030f, .066f, .990f, .078f, .570f, .082f), P(.082f, .076f, "b", "cast", .588f, .081f, .868f, .078f, .836f, .122f, .616f, .122f, .604f, .114f),
                    P(.045f, .045f, "b", "iron", .905f, .080f, 1.000f, .076f, .990f, .106f, .915f, .106f), B(1.028f, 1.050f, -.066f, .054f, .074f, "f", "castplate") },
                rounds = new[] { R("t_steel", 0, 0, false, .404f, .033f, .406f, .046f, .441f, .047f), R("t_cast", 0, 0, false, .440f, .047f, .443f, .098f, .487f, .100f, .522f, .094f, .525f, .101f, .577f, .101f),
                    R("t_steel", 0, -.034f, true, 1.050f, .030f, 1.057f, .030f), R("t_steel", 0, .034f, true, 1.050f, .030f, 1.057f, .030f) } },
            new GunBody { art = "m4", caliber = 37, upTo = 999, front = 1.359f, rear = 2.273f, under = -.106f, top = .046f, wide = .054f, feedFrom = 1.600f, feedTo = 1.850f, feedUp = -0.022f, feedSide = 0.052f, neck = 1.359f, slim = .045f, view = new[] { 1.448f, 2.252f, -.107f, .048f, .054f },
                slabs = new[] { P(.052f, .052f, "", "plate", 1.450f, -.105f, 2.250f, -.105f, 2.250f, .030f, 2.200f, .046f, 1.450f, .046f), B(2.120f, 2.150f, -.040f, -.018f, .018f, "l", "iron", "iron", .068f) },
                rounds = new[] { R("t_steel", 0, 0, false, 1.359f, .0330f, 1.362f, .0450f, 1.455f, .0460f), R("t_steel", -.030f, 0, true, 2.250f, .0260f, 2.273f, .0260f) } } };
    }
}
