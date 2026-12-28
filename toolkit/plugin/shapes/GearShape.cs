// The shape and movement of the procedural landing gear: where the leg, wheels, doors and braces are at any moment of folding, and their meshes.
// Plain mathematics without calls into the running game, so tests/GearTests.cs can check it outside KSP.
// Axes are the part's: +Y into the surface the gear hangs from, -Y down, +Z forward, X sideways. Lengths in metres, weights in tonnes.
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    /// <summary>A turn, kept as where the three axes go. (Unity's own Quaternion needs the running game.)</summary>
    public struct Turn
    {
        public Vector3 x, y, z;
        public static readonly Turn None = new Turn { x = Vector3.right, y = Vector3.up, z = Vector3.forward };

        /// <summary>Turns by an angle in radians round an axis; the direction is such that a quarter turn round +X takes +Y to +Z.</summary>
        public static Turn Round(Vector3 axis, float angle)
        {
            axis = axis.normalized;
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
            System.Func<Vector3, Vector3> turn = v => v * c + Vector3.Cross(axis, v) * s + axis * Vector3.Dot(axis, v) * (1 - c);
            return new Turn { x = turn(Vector3.right), y = turn(Vector3.up), z = turn(Vector3.forward) };
        }

        /// <summary>+Z to one direction and +Y as near as it gets to another.</summary>
        public static Turn Look(Vector3 forward, Vector3 up)
        {
            Vector3 f = forward.normalized, r = Vector3.Cross(up, f);
            r = r.sqrMagnitude < 1e-10f ? Vector3.Cross(Mathf.Abs(f.y) < .9f ? Vector3.up : Vector3.right, f).normalized : r.normalized;
            return new Turn { x = r, y = Vector3.Cross(f, r), z = f };
        }

        public Vector3 On(Vector3 v) { return x * v.x + y * v.y + z * v.z; }
        public Vector3 Back(Vector3 v) { return new Vector3(Vector3.Dot(x, v), Vector3.Dot(y, v), Vector3.Dot(z, v)); }
        /// <summary>First the other turn, then this one.</summary>
        public Turn After(Turn first) { return new Turn { x = On(first.x), y = On(first.y), z = On(first.z) }; }
    }

    /// <summary>What the player sets.</summary>
    public class GearSize
    {
        public const int In = 0, Out = 1, Forward = 2, Backward = 3;        // fold
        public const int Strut = 0, Fork = 1, Struts = 2;                   // style: a leg beside the wheel (or between two), a fork round it, two struts in a V
        public bool folds = true;
        public float height = 1.55f, lean, splay;       // from the surface to the bottom of the tire; degrees the leg leans forward and outward
        public float tire = .66f, width = .18f;
        public int abreast = 1, axles = 1;
        public int style, fold = Out, cover = 2;        // cover: 0 none, 1 the leg, 2 leg and wheel
        public bool flat;                               // folding forward or back, the wheel turns to lie flat
        public float turn;                              // several axles: degrees the truck turns while folding, its front end up. Folded upright it is levelled anyway, and 180 turns it over on the way
        public bool old;                                // a wheel with a covered spoke disc and a thin tire, as in the first war
        public float rating = 2;                        // tonnes it is made to carry
        public float axle;                              // struts: how far the axle runs on inwards, to meet that of the other side
        public float hand = 1;                          // the side of the craft it is on: 1 right, -1 left
        public Vector3 up = Vector3.up, forward = Vector3.forward;          // the craft's, so that the wheel stands upright and points ahead

        /// <summary>The folded wheels lie flat in the surface.</summary>
        public bool Lies { get { return fold < 2 || flat; } }
        public int Wheels { get { return abreast * axles; } }

        /// <summary>A tire for this weight: 0.70 m by 0.19 m at 1.7 t.</summary>
        public static float TireFor(float tonnes, int wheels) { return Mathf.Clamp(.58f * Mathf.Pow(Mathf.Max(.02f, tonnes / wheels), .35f), .15f, 2.5f); }

        public void Tidy()
        {
            abreast = Mathf.Clamp(abreast, 1, 2); axles = Mathf.Clamp(axles, 1, 3);
            if (axles == 3) abreast = 2;
            if (axles == 2 && abreast == 1) flat = true;        // the leg stands between the two wheels: folded ahead or back they can only lie flat
            style = Mathf.Clamp(style, 0, 2); fold = Mathf.Clamp(fold, 0, 3); cover = Mathf.Clamp(cover, 0, 2);
            if (folds && style == Struts || Wheels > 1 && style != Strut) style = Strut;
            turn = axles == 1 ? 0 : Mathf.Clamp(turn, -180, 180);
            if (!Lies) turn = Mathf.Abs(turn) > 90 ? 180 : 0;
            tire = Mathf.Clamp(tire, .1f, 3); width = Mathf.Clamp(width, .03f, tire * .8f);
            height = Mathf.Clamp(height, tire * 1.05f + .05f, 8);
            lean = Mathf.Clamp(lean, -40, 40); splay = Mathf.Clamp(splay, -40, 40);
            rating = Mathf.Clamp(rating, .05f, 150);
            axle = Mathf.Clamp(axle, 0, 5);
            hand = hand < 0 ? -1 : 1;
            up = up.normalized; if (up.y < .5f) up = Vector3.up;
            forward = forward - up * Vector3.Dot(forward, up);
            forward = forward.sqrMagnitude < .01f ? Vector3.forward - up * up.z : forward; forward = forward.normalized;
        }

        public GearSize Clone() { return (GearSize)MemberwiseClone(); }
    }

    public class GearShape
    {
        public class Piece { public string name; public MeshData mesh; }
        public struct Place { public string name; public Vector3 at; public Turn turn; }

        public const float Sag = .35f;                  // share of the spring's way that the rated weight uses up
        const float DoorFace = -.02f;                   // the outside of a closed door, from the surface
        float door, proud = -.015f;                     // thickness of the door; how deep the lowest of a folded tire lies: a little out of the surface, or behind the door

        public readonly GearSize size;
        public readonly List<Piece> pieces = new List<Piece>();
        public readonly List<Vector3> wheels = new List<Vector3>();             // their middles, folded out and unloaded
        public MeshData baseHull = new MeshData(), legHull = new MeshData();    // collision shapes: part's axes; the leg's, from the pivot
        public Vector3 pivot, way, middle;              // where the leg turns, its direction folded out, and the middle of all wheels
        public float leg, radius, travel, slide;        // length to the axle, thickness, the wheel's way up, the same along the leg
        public float wheelMass, mass, cost, inside;     // tonnes, of all wheels; tonnes; funds; metres it reaches into the surface when folded
        public Vector3 centre;                          // of mass
        public float peak { get { return -Vector3.Dot(middle, size.up) + size.tire / 2; } }     // straight down from the part's middle to the ground

        readonly Vector3 up, forward, side, outward;    // side is to the right of forward
        Vector3 hinge, along, across, foot;             // folding axis; the folded leg on the surface, and what is square to it; where the wheels' leg ends
        float swing, twist, hub, gap, spacing, upper, offset, brace, link, tilt, rock;                 // rock: how far a beam with wheels turns against the leg, to lie along the surface
        Vector3 cantAxis = Vector3.right, stowed;       // a wheel that lies flat turns level on the end of its leg over the last part of the way, whatever the leg's lean,
        float cant;                                     // and one beside its leg slides along the axle until it lies just inside the skin
        Vector3 braceHigh, linkUp, linkDown, elbow;
        float braceLow;
        readonly bool links, braces;

        public GearShape(GearSize wanted)
        {
            size = wanted.Clone(); size.Tidy();
            up = size.up; forward = size.forward; side = Vector3.Cross(up, forward); outward = side * size.hand;
            float d = size.tire, w = size.width;
            radius = Mathf.Clamp(.042f * Mathf.Pow(size.rating, .4f), .012f, .45f * w + .1f);
            travel = Mathf.Clamp(.28f * d, .04f, .5f);
            spacing = d * 1.1f + (size.abreast == 1 ? 2.6f * radius : 0);
            hub = size.old ? Mathf.Min(.75f, .09f * d / w + .35f) * w : w / 2;
            gap = Mathf.Max(hub, w / 2) + radius + .02f;
            bool lying = size.Lies;

            // the way the leg points, then its length from the height asked for
            way = (forward * Mathf.Tan(size.lean * Mathf.Deg2Rad) + outward * Mathf.Tan(size.splay * Mathf.Deg2Rad) - up).normalized;
            Vector3 fold = size.fold == GearSize.In || size.fold == GearSize.Out ? Vector3.right * Mathf.Sign(outward.x) * (size.fold == GearSize.Out ? 1 : -1) : Vector3.forward * Mathf.Sign(forward.z) * (size.fold == GearSize.Forward ? 1 : -1);
            bool beside = size.Wheels == 1 && size.style == GearSize.Strut;
            door = Mathf.Clamp(.02f + .025f * d, .022f, .06f);
            if (size.cover == 2) proud = DoorFace + door + .008f;
            float depth = (size.cover > 0 ? 1.3f : 1.15f) * radius + .01f + (size.cover > 0 ? Mathf.Max(0, DoorFace + door) : 0);
            if (size.folds && lying && !beside) depth = Mathf.Max(depth, (size.abreast == 2 ? gap + hub : hub + (size.axles > 1 ? 2 * radius : .03f + .7f * radius)) + proud);
            if (!size.folds) depth = 0;
            offset = 0;
            for (int round = 0; ; round++)
            {
                pivot = new Vector3(0, depth, 0);
                leg = (Vector3.Dot(pivot, up) + size.height - d / 2) / -Vector3.Dot(way, up);
                foot = pivot + way * leg;
                if (!size.folds) { if (beside) offset = size.hand * gap; if (size.style == GearSize.Struts) offset = size.hand * (hub + .03f); break; }
                float over = Folding(fold, lying, beside);
                if (over <= .001f || round == 25) break;
                depth += over + .002f;                          // still sticks out after leaning as far in as it may: hang it deeper
            }
            Wheels();
            slide = travel / -Vector3.Dot(way, up);
            float least = size.style == GearSize.Fork ? d / 2 * 1.1f + .03f + radius : size.axles > 1 ? 2.2f * radius : 1.6f * radius;
            upper = Mathf.Max(.2f * leg, leg - least - slide - .02f);

            links = size.style != GearSize.Struts;
            elbow = size.folds && size.fold == GearSize.Forward && !size.flat ? forward : -forward;         // the side that is deeper in the surface when folded
            linkUp = way * (upper - 1.2f * radius) + elbow * radius * 1.2f;
            linkDown = way * (leg - least + (size.style == GearSize.Fork ? 0 : .5f * radius)) + elbow * radius * 1.2f;
            link = (linkDown - linkUp).magnitude * .54f;
            braces = size.folds;
            if (braces)
            {
                along = new Vector3(Folded(1).On(way).x, 0, Folded(1).On(way).z).normalized; across = Vector3.Cross(Vector3.up, along);
                braceLow = Mathf.Min(.45f * leg, upper * .85f);
                braceHigh = pivot + along * braceLow * .95f;
                brace = (braceHigh - pivot - way * braceLow).magnitude * .507f;
            }
            Meshes(lying);
            Weigh();
        }

        // finds the folding movement: the hinge, the turn of the leg round itself, and how far beyond level it goes so that the wheel gets in.
        // Returns how far the wheel still sticks out
        float Folding(Vector3 fold, bool lying, bool beside)
        {
            for (tilt = 0; ; tilt += .5f)
            {
                float t = tilt * Mathf.Deg2Rad;
                Vector3 end = fold * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t);
                hinge = Vector3.Cross(way, end).normalized;
                swing = Mathf.Acos(Mathf.Clamp(Vector3.Dot(way, end), -1, 1));
                twist = 0;
                Vector3 axle = Turn.Round(hinge, swing).On(side);
                Vector3 a = (axle - end * Vector3.Dot(axle, end)).normalized, high = (Vector3.up - end * end.y).normalized, level = Vector3.Cross(end, high);
                // the angle that brings the axle upright (lying wheel) or level, whichever way round is nearer
                float now = Mathf.Atan2(Vector3.Dot(a, level), Vector3.Dot(a, high)), aim = lying ? 0 : Mathf.PI / 2;
                float turn = Mathf.Repeat(aim - now + Mathf.PI / 2, Mathf.PI) - Mathf.PI / 2;
                twist = turn;
                if (beside)
                {
                    // the wheel goes on the side of the leg that ends up deeper; folding ahead or back without a turn, on the outside
                    bool flips = lying && size.fold >= 2;
                    offset = size.hand * gap;
                    float deep = Vector3.Dot(Folded(1).On(side) * offset, Vector3.up);
                    if (flips && deep < 0) twist += twist > 0 ? -Mathf.PI : Mathf.PI;
                    else if (!flips && lying && deep < 0) offset = -offset;
                }
                rock = -size.turn * Mathf.Deg2Rad;
                cant = 0; stowed = Vector3.zero;
                if (lying)
                {
                    Turn lies = Folded(1);
                    Vector3 axle2 = lies.On(side), plumb = Vector3.up * (axle2.y < 0 ? -1 : 1), round = Vector3.Cross(axle2, plumb);
                    if (round.sqrMagnitude > 1e-8f) { cantAxis = lies.Back(round.normalized); cant = Mathf.Acos(Mathf.Clamp(Mathf.Abs(axle2.y), 0, 1)); }
                    if (beside)
                    {
                        Vector3 at = pivot + lies.On(foot + Cant(1).On(side * offset) - pivot);
                        stowed = lies.Back(Vector3.up * (proud + Mathf.Max(hub, size.width / 2) - at.y));
                    }
                }
                if (size.axles > 1 && !lying)
                {
                    Vector3 beam = Folded(1).On(forward), level2 = new Vector3(beam.x, 0, beam.z);
                    // turned round the axles until the beam is level, its front end following the leg
                    level2 = level2.sqrMagnitude < 1e-4f || Mathf.Abs(beam.y) > .5f ? -new Vector3(end.x, 0, end.z) * (size.fold == GearSize.Forward ? -1 : 1) : level2;
                    Vector3 aim2 = Folded(1).Back(level2.normalized);
                    rock = Mathf.Atan2(-Vector3.Dot(aim2, up), Vector3.Dot(aim2, forward));
                    if (size.turn > 90) rock += rock > 0 ? -Mathf.PI : Mathf.PI;
                }
                Wheels();
                float lowest = float.MaxValue;
                Turn all = Folded(1);
                Vector3 pin = all.On(Cant(1).On(side));
                foreach (Vector3 c in wheels)
                    lowest = Mathf.Min(lowest, (pivot + all.On(Rocked(c, 1) - pivot)).y - size.tire / 2 * Mathf.Sqrt(Mathf.Max(0, 1 - pin.y * pin.y)) - Mathf.Max(hub, size.width / 2) * Mathf.Abs(pin.y));
                if (size.axles > 1)                         // and the truck between or beside them
                {
                    float wide = size.abreast == 2 ? 0 : size.width / 2 + .02f + radius;
                    foreach (int e in new[] { 1, -1 })
                        foreach (int b in new[] { 1, -1 })
                            lowest = Mathf.Min(lowest, (pivot + all.On(Rocked(foot + forward * e * spacing * (size.axles - 1) / 2 + side * b * wide, 1) - pivot)).y - radius);
                }
                if (lowest >= proud - .001f) return 0;
                if (tilt >= 15 || lying && Mathf.Abs(pin.y) < .87f) return proud - lowest;           // no further, or the wheel would stand on edge: deeper instead
            }
        }

        void Wheels()
        {
            wheels.Clear();
            middle = foot + side * offset;
            for (int i = 0; i < size.axles; i++)
                for (int k = 0; k < size.abreast; k++)
                    wheels.Add(middle + forward * spacing * ((size.axles - 1) / 2f - i) + side * (size.abreast == 1 ? 0 : k == 0 ? gap : -gap));
        }

        // a wheel's place on the unfolded leg after the beam that holds it has rocked
        Vector3 Rocked(Vector3 wheel, float folded) { return foot + stowed * Late(folded) + Cant(folded).After(Turn.Round(side, rock * folded)).On(wheel - foot); }

        Turn Cant(float folded) { return cant == 0 || folded <= 0 ? Turn.None : Turn.Round(cantAxis, cant * Late(folded)); }

        // the last part of the folding, when the wheel is on its way into the surface
        static float Late(float folded) { float x = Mathf.Clamp01((folded - .65f) / .35f); return x * x * (3 - 2 * x); }

        /// <summary>The leg's turn from folded out (0) to folded in (1).</summary>
        Turn Folded(float share)
        {
            if (!size.folds || share <= 0) return Turn.None;
            return Turn.Round(hinge, swing * share).After(Turn.Round(way, twist * share));
        }

        /// <summary>Where every piece is. folded: 0 out, 1 in. squeeze: metres the wheel is pushed up. steer and roll in degrees. The place called
        /// "Ground" is the middle of the wheels without steering or rolling, looking the way they roll.</summary>
        public List<Place> Pose(float folded, float squeeze, float steer, float roll)
        {
            var places = new List<Place>();
            folded = Mathf.Clamp01(folded); squeeze = Mathf.Clamp(squeeze, 0, travel);
            Turn turn = Folded(folded);
            Vector3 push = size.style == GearSize.Struts ? up * squeeze : -way * (squeeze * slide / travel);
            places.Add(new Place { name = "Base", at = Vector3.zero, turn = Turn.None });
            if (size.folds) places.Add(new Place { name = "Tucked", at = folded > .97f ? Vector3.zero : Vector3.up * .02f, turn = Turn.None });       // else out of sight inside the well's plate
            places.Add(new Place { name = "Leg", at = pivot, turn = turn });
            places.Add(new Place { name = "LegSkin", at = pivot, turn = turn });
            // the lower part slides along the leg and steers round it
            Turn steered = turn.After(Turn.Round(size.style == GearSize.Struts ? up : -way, steer * Mathf.Deg2Rad));
            Vector3 low = pivot + turn.On(foot + push - pivot);
            places.Add(new Place { name = "Lower", at = low, turn = steered });
            places.Add(new Place { name = "LowerSkin", at = low, turn = steered });
            Turn level = steered.After(Cant(folded)), beam = level.After(Turn.Round(side, rock * folded));
            Vector3 hubs = low + turn.On(stowed * Late(folded));
            if (size.axles > 1) places.Add(new Place { name = "Bogie", at = hubs, turn = beam });
            Turn spun = level.After(Turn.Look(forward, up)).After(Turn.Round(Vector3.right, roll * Mathf.Deg2Rad));
            for (int i = 0; i < wheels.Count; i++)
                places.Add(new Place { name = "Wheel" + i, at = hubs + beam.On(wheels[i] - foot), turn = spun });
            places.Add(new Place { name = "Ground", at = pivot + turn.On(middle + push - pivot), turn = turn.After(Turn.Look(forward, up)) });
            if (braces)
            {
                Vector3 b = pivot + turn.On(way * braceLow);
                Bend(places, "Brace", braceHigh, b, brace, across, Vector3.up);
            }
            if (links)
                Bend(places, "Link", pivot + turn.On(linkUp), low + turn.On(linkDown + pivot - foot), link, turn.On(elbow), turn.On(side));
            return places;
        }

        // two bars of the same length between two points, their joint out to one side
        static void Bend(List<Place> places, string name, Vector3 from, Vector3 to, float bar, Vector3 aside, Vector3 flat)
        {
            Vector3 line = to - from;
            float half = line.magnitude / 2;
            Vector3 dir = half < 1e-4f ? Vector3.Cross(aside, flat).normalized : line / (2 * half);
            aside = aside - dir * Vector3.Dot(aside, dir);
            aside = aside.sqrMagnitude < 1e-6f ? Vector3.Cross(dir, flat).normalized : aside.normalized;
            Vector3 joint = (from + to) / 2 + aside * Mathf.Sqrt(Mathf.Max(0, bar * bar - half * half));
            places.Add(new Place { name = name + "A", at = from, turn = Turn.Look(joint - from, flat) });
            places.Add(new Place { name = name + "B", at = joint, turn = Turn.Look(to - joint, flat) });
        }

        // ---- on the ground

        /// <summary>What KSP's wheel is told the wheel weighs, in tonnes. It only uses that for the wheel's spin, but below 0.01 it switches the wheel off,
        /// and the bare wheel left behind has a spring thousands of times too hard: a light tail wheel threw the whole craft into the air.</summary>
        public float SpinMass { get { return Mathf.Max(.012f, wheelMass); } }

        /// <summary>The spring (kN per metre) and damper (kN per metre a second) of all wheels together. The rated weight presses it in by Sag of its way, and
        /// it comes to rest without much bouncing. KSP works it out once in every step of the game, so a gear rated for far more than the craft weighs
        /// would push it off the ground harder than it came down: it is made no harder than a fifth of the craft (what a wheel far from the middle has
        /// to push up) can follow.</summary>
        public void Spring(float softness, float craft, float step, out float rate, out float damper)
        {
            float held = .2f * Mathf.Max(.05f, craft);
            rate = Mathf.Min(size.rating * 9.81f / (Sag * travel) / Mathf.Clamp(softness, .3f, 3), .25f * held / (step * step));
            damper = Mathf.Min(.8f * Mathf.Sqrt(rate * size.rating), .45f * held / step);
        }

        // ---- weight

        void Weigh()
        {
            float d = size.tire, w = size.width, r = size.rating;
            wheelMass = size.Wheels * .048f * Mathf.Pow(d / .7f, 2) * Mathf.Pow(w / .18f, .7f) * (size.old ? .5f : 1);
            wheelMass *= Mathf.Min(1, Mathf.Pow(GearSize.TireFor(r, size.Wheels) * 1.3f / d, 2.2f));             // a big tire for a small load is a light one
            float legs = .022f * Mathf.Pow(r, .75f) * leg * (size.style == GearSize.Struts ? .3f : size.folds ? 1.15f : .75f) + .004f * size.axle * Mathf.Sqrt(r);
            float skin = 0;
            foreach (Piece p in pieces) if (p.name.EndsWith("Skin")) skin += Area(p.mesh) * (size.folds ? .004f : .006f);
            mass = wheelMass + legs + skin;
            cost = 40 + 600 * mass;
            centre = (middle * wheelMass + (pivot + way * leg * .45f) * (legs + skin)) / mass;
            Turn all = Folded(1);
            inside = pivot.y + 1.2f * radius;
            if (!size.folds) { inside = 0; return; }
            Vector3 pin = all.On(Cant(1).On(side));
            foreach (Vector3 c in wheels)
                inside = Mathf.Max(inside, (pivot + all.On(Rocked(c, 1) - pivot)).y + d / 2 * Mathf.Sqrt(Mathf.Max(0, 1 - pin.y * pin.y)) + w / 2 * Mathf.Abs(pin.y));
        }

        static float Area(MeshData m)
        {
            float a = 0;
            for (int i = 0; i < m.triangles.Count; i += 3) a += Vector3.Cross(m.vertices[m.triangles[i + 1]] - m.vertices[m.triangles[i]], m.vertices[m.triangles[i + 2]] - m.vertices[m.triangles[i]]).magnitude / 2;
            return a;
        }

        /// <summary>How a craft standing on its wheels shares its weight among them, as if on equal springs on level ground. Points and centre of mass
        /// seen from above, in metres. A negative share = the craft tips over that way.</summary>
        public static float[] Loads(IList<Vector2> points, Vector2 centre, float tonnes)
        {
            int n = points.Count;
            var loads = new float[n];
            if (n == 0) return loads;
            Vector2 mean = Vector2.zero;
            foreach (Vector2 p in points) mean += p / n;
            double xx = 1e-6, xy = 0, yy = 1e-6;                                // the tiny bit keeps wheels all in one line from dividing by nothing
            foreach (Vector2 p in points) { Vector2 q = p - mean; xx += q.x * q.x; xy += q.x * q.y; yy += q.y * q.y; }
            Vector2 m = centre - mean;
            double det = xx * yy - xy * xy, a = (m.x * yy - m.y * xy) / det, b = (m.y * xx - m.x * xy) / det;
            for (int i = 0; i < n; i++) { Vector2 q = points[i] - mean; loads[i] = (float)(tonnes * (1.0 / n + a * q.x + b * q.y)); }
            return loads;
        }

        // ---- meshes. The picture kerbach_gear.png has the faces of two wheels in its upper half and bands of material below; the skin pieces use the
        // fuselage's skins, 1 m to a picture

        const float Chrome = .465f, Steel = .40f, Dark = .335f, Rubber = .27f, Well = .205f, Band = .02f;       // the middle of each band, and half of what is used

        MeshData Add(string name) { var m = new MeshData(); pieces.Add(new Piece { name = name, mesh = m }); return m; }

        void Meshes(bool lying)
        {
            float d = size.tire, r = d / 2, w = size.width, k = radius;
            MeshData root = Add("Base"), arm = Add("Leg"), door = Add("LegSkin"), low = Add("Lower"), spat = Add("LowerSkin");
            if (size.style == GearSize.Struts)
            {
                float spread = Mathf.Clamp(.55f * leg, .15f, 1.2f), chord = Mathf.Max(.035f, 1.5f * k);
                foreach (int e in new[] { 1, -1 })
                {
                    Vector3 top = Vector3.forward * e * spread / 2 + Vector3.up * .03f, bottom = way * leg + forward * e * k;
                    Rod(door, top, bottom, chord, chord * .42f, forward, -1);
                    Rod(root, new Vector3(top.x, -.012f, top.z), new Vector3(top.x, .03f, top.z), chord * 1.5f, chord * 1.1f, forward, Steel);
                }
                Vector3 inner = -outward * size.axle;
                Rod(low, side * offset + outward * (hub + .015f), inner, .6f * k + .008f, .6f * k + .008f, forward, Steel);
                Block(arm, way * (leg - travel / 2) + outward * .012f, new Vector3(.03f, travel + .06f, .05f), Steel);
                if (size.cover > 0 && size.axle > .05f) Rod(spat, -outward * .02f, inner, Mathf.Max(.12f, .2f * d), .022f, forward, -1);
                if (size.cover > 1) foreach (Vector3 c in wheels) Spat(spat, c - foot);
            }
            else
            {
                float thin = .72f * k;
                Rod(arm, way * -.2f * k, way * upper, k, k, forward, Steel);
                Rod(arm, way * (upper - .9f * k), way * upper, 1.2f * k, 1.2f * k, forward, Dark);
                Vector3 crown = way * (size.style == GearSize.Fork ? -(r * 1.1f + .02f + k) : 0);
                Rod(low, way * (upper - leg - .12f * leg), crown, thin, thin, forward, Chrome);
                float pin = .55f * k;
                if (size.style == GearSize.Fork)
                {
                    float half = w / 2 + .015f + .35f * k;
                    Rod(low, crown - side * (half + .3f * k), crown + side * (half + .3f * k), .8f * k, .8f * k, forward, Steel);
                    foreach (int e in new[] { 1, -1 }) Rod(low, crown + side * e * half, side * e * half, .5f * k, .35f * k, forward, Steel);
                    Rod(low, -side * (half + .4f * k), side * (half + .4f * k), pin, pin, forward, Dark);
                }
                else if (size.axles > 1)
                {
                    MeshData low2 = Add("Bogie");
                    float reach = spacing * (size.axles - 1) / 2;
                    foreach (int e in size.abreast == 2 ? new[] { 0 } : new[] { 1, -1 })
                    {
                        Vector3 at = side * e * (w / 2 + .02f + .5f * k);
                        Rod(low2, at + forward * reach, at - forward * reach, e == 0 ? .95f * k : .5f * k, e == 0 ? .95f * k : .5f * k, up, Steel);
                    }
                    if (size.abreast == 1) Rod(low2, side * (w / 2 + .02f + k), -side * (w / 2 + .02f + k), .8f * k, .8f * k, forward, Steel);
                    foreach (Vector3 c in wheels)
                    {
                        Vector3 at = c - foot, mid = size.abreast == 1 ? at : at - side * Vector3.Dot(at, side), out1 = size.abreast == 1 ? side * (w / 2 + .02f + k) : at - mid;
                        Rod(low2, mid - (size.abreast == 1 ? out1 : Vector3.zero), mid + out1, pin, pin, forward, Dark);
                    }
                }
                else
                {
                    Rod(low, way * -1.5f * k, way * .6f * k, 1.05f * k, 1.05f * k, forward, Steel);
                    if (size.abreast == 2) Rod(low, side * gap, -side * gap, pin, pin, forward, Dark);
                    else Rod(low, Vector3.zero, side * (offset - Mathf.Sign(offset) * .8f * hub), pin, pin, forward, Dark);          // no further than the wheel's near face, as it slides
                }
                foreach (string name in new[] { "LinkA", "LinkB" }) Bar(Add(name), link, .75f * k, .22f * k, Steel);
                if (braces) foreach (string name in new[] { "BraceA", "BraceB" }) Rod(Add(name), Vector3.zero, Vector3.forward * brace, .42f * k, .42f * k, Vector3.up, Steel);

                if (size.folds)
                {
                    Panel(root, 0, -.003f, .025f, .015f, true);
                    Tucked(Add("Tucked"));
                    if (size.cover > 0) Door(door, arm);
                }
                else
                {
                    Rod(root, Vector3.up * .03f, Vector3.down * .012f, 2 * k, 2 * k, forward, Steel);
                    if (size.cover > 0) Rod(door, way * .01f, way * upper, 2.6f * k, 1.35f * k, forward, -1);
                    if (size.cover > 1) foreach (Vector3 c in wheels) Spat(spat, c - foot);
                }
            }
            MeshData wheel = null;
            for (int i = 0; i < wheels.Count; i++)
            {
                if (wheel == null) Tire(wheel = new MeshData());
                pieces.Add(new Piece { name = "Wheel" + i, mesh = wheel });
            }
            // collision: a plate at the surface and a box round the leg down to where the axle comes up to
            float plate = Mathf.Max(.05f, 2 * k);
            Box(baseHull, new Vector3(-plate, -.02f, -plate), new Vector3(plate, .02f, plate), Turn.None);
            Turn stand = Turn.Look(forward - way * Vector3.Dot(forward, way), -way);
            Box(legHull, new Vector3(-1.3f * k, -Mathf.Max(.3f * leg, leg - slide), -1.3f * k), new Vector3(1.3f * k, 0, 1.3f * k), stand);
        }

        // the outline of what lies in the surface when folded, or the part of it that a door covers: for places along the folded leg, the edges to either side
        void Outline(List<float> at, List<Vector2> edges, float margin, bool all)
        {
            Turn turn = Folded(1);
            Vector3 pin = turn.On(Cant(1).On(side));
            float r = size.tire / 2 * 1.03f, strip = size.cover == 0 ? Mathf.Max(.035f, 1.7f * radius) : Mathf.Max(.05f, 2.3f * radius, .17f * size.tire);
            float first = float.MaxValue, last = 0;
            var spots = new List<Vector2>();
            foreach (Vector3 c in wheels)
            {
                Vector3 p = turn.On(Rocked(c, 1) - pivot);
                spots.Add(new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, across)));
                first = Mathf.Min(first, spots[spots.Count - 1].x - r); last = Mathf.Max(last, spots[spots.Count - 1].x + r);
            }
            bool flat = Mathf.Abs(pin.y) > .7f;
            // a door hangs on the leg while the wheel moves up beside it: it must stay off the ground with the spring pressed together
            float from = -1.6f * radius - margin, axleAt = leg * Mathf.Cos(tilt * Mathf.Deg2Rad);
            float to = all ? last + margin : size.cover == 1 ? Mathf.Max(first - .01f, .3f * leg) : axleAt + Mathf.Max(-.4f * r, size.tire / 2 - slide - .07f);
            const int steps = 40;
            for (int i = 0; i <= steps; i++)
            {
                float s = Mathf.Lerp(from, to, i / (float)steps), lo = -strip, hi = strip;
                if (all && s > axleAt + 2 * radius) { lo = float.MaxValue; hi = -float.MaxValue; }
                foreach (Vector2 c in spots)
                {
                    float x = Mathf.Abs(s - c.x);
                    if (size.cover == 1 && !all || x > r + margin) continue;
                    float half = flat ? Mathf.Sqrt(Mathf.Max(0, (r + margin) * (r + margin) - x * x)) : size.width / 2 + .012f;
                    lo = Mathf.Min(lo, c.y - half); hi = Mathf.Max(hi, c.y + half);
                }
                if (lo > hi) { lo = edges.Count > 0 ? edges[edges.Count - 1].x : -strip; hi = edges.Count > 0 ? edges[edges.Count - 1].y : strip; }
                if (all && size.cover > 0)                                      // rounded where the door's end is
                {
                    float corner = Mathf.Min(.42f * (hi - lo), Mathf.Max(.03f, .1f * size.tire)), left = Mathf.Max(0, corner - (s - from)), cut = corner - Mathf.Sqrt(corner * corner - left * left);
                    lo += cut; hi -= cut;
                }
                at.Add(s); edges.Add(new Vector2(lo, hi));
            }
        }

        // a flat sheet with that outline, from one height to another, in the part's axes
        void Panel(MeshData m, float shift, float low, float high, float margin, bool all)
        {
            var at = new List<float>(); var edges = new List<Vector2>();
            Outline(at, edges, margin, all);
            Vector2 dark = new Vector2(.5f, Well);
            Sheet(m, at, edges, low, high, p => dark, v => v, v => v);
        }

        // the face of each wheel that lies flat in the well, drawn on the well: the surface the gear hangs on has no hole in it, and hides the wheel itself
        void Tucked(MeshData m)
        {
            Turn turn = Folded(1);
            if (Mathf.Abs(turn.On(side).y) <= .7f) return;
            var lying = new List<Vector3>();
            float lowest = float.MaxValue;
            foreach (Vector3 c in wheels) { Vector3 p = pivot + turn.On(Rocked(c, 1) - pivot); lying.Add(p); lowest = Mathf.Min(lowest, p.y); }
            const int around = 28;
            float r = size.tire / 2, face = size.old ? .75f : .25f;
            foreach (Vector3 p in lying)
            {
                if (p.y > lowest + size.width * .6f) continue;                  // the one of a pair that lies behind the other
                int start = m.vertices.Count;
                m.Vertex(new Vector3(p.x, -.008f, p.z), Vector3.down, Vector3.right, Vector3.forward, new Vector2(face, .75f));
                for (int i = 0; i <= around; i++)
                {
                    float t = 2 * Mathf.PI * i / around, c = Mathf.Cos(t), s = Mathf.Sin(t);
                    m.Vertex(new Vector3(p.x + r * s, -.008f, p.z + r * c), Vector3.down, Vector3.right, Vector3.forward, new Vector2(face + .245f * s, .75f + .245f * c));
                    if (i > 0) { m.triangles.Add(start); m.triangles.Add(start + i + 1); m.triangles.Add(start + i); }
                }
            }
        }

        // the door: made as it lies in the surface when folded, and brought back to where the leg is folded out. A crowned outer skin, a rounded edge as
        // thick as a real door's, and inside it a rim round a hollow back with ribs. It is bolted to the leg in two places.
        void Door(MeshData m, MeshData arm)
        {
            var at = new List<float>(); var edges = new List<Vector2>();
            Outline(at, edges, 0, false);
            Turn turn = Folded(1);
            System.Func<Vector3, Vector3> place = v => turn.Back(v - pivot), back = v => turn.Back(v);
            // one wide stretch for all wheels, not a notch between each two; and where it widens it does so in a slope, not in a step
            for (int i = 0; i < edges.Count; i++)
            {
                Vector2 before = edges[i], after = edges[i];
                for (int k = 0; k <= i; k++) before = new Vector2(Mathf.Min(before.x, edges[k].x), Mathf.Max(before.y, edges[k].y));
                for (int k = i; k < edges.Count; k++) after = new Vector2(Mathf.Min(after.x, edges[k].x), Mathf.Max(after.y, edges[k].y));
                edges[i] = new Vector2(Mathf.Max(before.x, after.x), Mathf.Min(before.y, after.y));
            }
            var sloped = new List<Vector2>();
            for (int i = 0; i < at.Count; i++)
            {
                Vector2 e = edges[i];
                for (int k = 0; k < at.Count; k++) { float less = .8f * Mathf.Abs(at[i] - at[k]); e = new Vector2(Mathf.Min(e.x, edges[k].x + less), Mathf.Max(e.y, edges[k].y - less)); }
                sloped.Add(e);
            }
            edges = sloped;
            float start = at[0], end = at[at.Count - 1], narrow = float.MaxValue;
            foreach (Vector2 e in edges) narrow = Mathf.Min(narrow, e.y - e.x);
            float corner = Mathf.Min(.42f * narrow, .4f * (end - start), Mathf.Max(.03f, .1f * size.tire));

            // its places along the leg, closer together at the rounded corners
            var spots = new List<float>();
            for (int i = 0; i <= 6; i++) spots.Add(start + corner * (1 - Mathf.Cos(Mathf.PI / 12 * i)));
            for (int i = 1; i < 30; i++) spots.Add(Mathf.Lerp(start + corner, end - corner, i / 30f));
            for (int i = 6; i >= 0; i--) spots.Add(end - corner * (1 - Mathf.Cos(Mathf.PI / 12 * i)));
            int n = spots.Count, all = 2 * n;
            var ring = new Vector2[all];                                        // x across, y along: up one side and down the other
            // the edges at any place along the leg: x on one side, y on the other
            System.Func<float, Vector2> width = q =>
            {
                // both sides run straight through the rounded corners, so they can't meet there
                float f = Mathf.Clamp01((Mathf.Clamp(q, start + corner, end - corner) - start) / (end - start)) * (at.Count - 1);
                int k = Mathf.Min((int)f, at.Count - 2);
                Vector2 e = Vector2.Lerp(edges[k], edges[k + 1], f - k);
                float left = Mathf.Clamp(corner - Mathf.Min(q - start, end - q), 0, corner), cut = corner - Mathf.Sqrt(corner * corner - left * left);
                return new Vector2(e.x + cut, e.y - cut);
            };
            for (int i = 0; i < n; i++) { Vector2 e = width(spots[i]); ring[i] = new Vector2(e.y, spots[i]); ring[all - 1 - i] = new Vector2(e.x, spots[i]); }
            var away = new Vector2[all];                                        // straight out from the edge
            for (int i = 0; i < all; i++)
            {
                Vector2 run = ring[(i + 1) % all] - ring[(i + all - 1) % all];
                away[i] = i == 0 || i == all - 1 ? new Vector2(0, -1) : i == n - 1 || i == n ? new Vector2(0, 1) : new Vector2(run.y, -run.x).normalized;
            }
            // the same edge so far inside it, everywhere: each place takes the narrowest that a disc of that size round it allows
            var inner = new Dictionary<float, Vector2[]>();
            System.Func<int, float, float, Vector3> on = (i, inset, high) =>
            {
                Vector2[] line;
                if (!inner.TryGetValue(inset, out line))
                {
                    inner[inset] = line = new Vector2[all];
                    for (int k = 0; k < n; k++)
                    {
                        float q = Mathf.Lerp(start + inset, end - inset, (spots[k] - start) / (end - start));
                        Vector2 e = new Vector2(-float.MaxValue, float.MaxValue);
                        for (int j = -8; j <= 8; j++)
                        {
                            float off = j / 8f; Vector2 there = width(q + off * inset); float reach = inset * Mathf.Sqrt(1 - off * off);
                            e = new Vector2(Mathf.Max(e.x, there.x + reach), Mathf.Min(e.y, there.y - reach));
                        }
                        line[k] = new Vector2(e.y, q); line[all - 1 - k] = new Vector2(e.x, q);
                    }
                }
                return across * line[i].x + along * line[i].y + Vector3.up * high;
            };

            float bend = Mathf.Min(.3f * door, .35f * corner), rim = Mathf.Min(Mathf.Max(.016f, .5f * door), .8f * corner), top = DoorFace + door, floor = DoorFace + .4f * door;
            // the edge, from the outer skin round to the rim: inset, height, and how far its normal leans up (radians)
            var section = new[] { new Vector3(bend, DoorFace, -1.5f), new Vector3(.3f * bend, DoorFace + .3f * bend, -.78f), new Vector3(0, DoorFace + bend, 0), new Vector3(0, top - .5f * bend, 0), new Vector3(.5f * bend, top, .9f) };
            Bands(m, section, on, away, across, along, place, back, -1);
            Bands(m, new[] { new Vector3(.5f * bend, top, Mathf.PI / 2), new Vector3(rim, top, Mathf.PI / 2) }, on, away, across, along, place, back, -1);
            Bands(arm, new[] { new Vector3(rim, top, Mathf.PI), new Vector3(rim, floor, Mathf.PI) }, on, away, across, along, place, back, Steel);

            // the outer skin, a little rounded across; and the hollow's floor
            float crown = Mathf.Min(.012f, .3f * door);
            foreach (bool outside in new[] { true, false })
            {
                MeshData to = outside ? m : arm;
                int columns = outside ? 8 : 1, first = to.vertices.Count;
                for (int i = 0; i < n; i++)
                {
                    float inset = outside ? bend : rim, share = 2f * i / (n - 1) - 1, high = crown * (1 - share * share * share * share);
                    Vector3 a = on(all - 1 - i, inset, outside ? DoorFace : floor), b = on(i, inset, outside ? DoorFace : floor);
                    float wide = Mathf.Max(.01f, (b - a).magnitude);
                    for (int c = 0; c <= columns; c++)
                    {
                        float t = c / (float)columns, slope = -high * 4 * (1 - 2 * t) / wide;
                        Vector3 p = Vector3.Lerp(a, b, t) - (outside ? Vector3.up * high * 4 * t * (1 - t) : Vector3.zero);
                        Vector3 normal = outside ? (across * slope - Vector3.up).normalized : Vector3.up;
                        to.Vertex(place(p), back(normal), back((across + normal * -Vector3.Dot(across, normal)).normalized), back(along), outside ? new Vector2(Vector3.Dot(p, across), Vector3.Dot(p, along)) : new Vector2(Vector3.Dot(p, along), Steel + Band * (2 * t - 1)));
                    }
                }
                for (int i = 0; i < n - 1; i++)
                    for (int c = 0; c < columns; c++)
                    {
                        int k = first + i * (columns + 1) + c;
                        Quad(to, k, k + 1, k + columns + 2, k + columns + 1, back(outside ? Vector3.down : Vector3.up));
                    }
            }
            // ribs across the hollow
            int ribs = Mathf.Clamp(Mathf.RoundToInt((end - start) / Mathf.Max(.13f, .26f * size.tire)), 2, 9);
            float thick = .3f * door;
            for (int r = 1; r <= ribs; r++)
            {
                int i = 6 + Mathf.RoundToInt(30f * r / (ribs + 1));
                Rod(m, place(on(all - 1 - i, rim * .9f, floor + thick * .6f)), place(on(i, rim * .9f, floor + thick * .6f)), .9f * thick, thick, back(along), -1);
            }
            // what holds it on the leg: a clamp and two bolts
            foreach (float share in new[] { .25f, .8f })
            {
                Vector3 hold = way * upper * share, below = pivot + turn.On(hold);
                Rod(arm, hold - way * .35f * radius, hold + way * .35f * radius, 1.16f * radius, 1.16f * radius, forward, Dark);
                foreach (int e in new[] { 1, -1 })
                {
                    Vector3 from = below + across * e * .6f * radius;
                    Rod(arm, place(from), place(new Vector3(from.x, floor, from.z)), .3f * radius, .3f * radius, back(along), Steel);
                }
            }
        }

        static bool Facing(MeshData m, int a, int b, int c, Vector3 normal) { return Vector3.Dot(Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]), normal) >= 0; }

        // strips that run round an edge, one between each two of a row of lines: inset, height, lean of the normal
        static void Bands(MeshData m, Vector3[] section, System.Func<int, float, float, Vector3> on, Vector2[] away, Vector3 across, Vector3 along, System.Func<Vector3, Vector3> place, System.Func<Vector3, Vector3> back, float band)
        {
            int all = away.Length, first = m.vertices.Count, count = section.Length;
            for (int i = 0; i <= all; i++)
            {
                int k = i % all;
                foreach (Vector3 s in section)
                {
                    // straight out from this line, which further in runs differently from the edge itself
                    Vector3 outward = across * away[k].x + along * away[k].y, line = on((k + 1) % all, s.x, 0) - on((k + all - 1) % all, s.x, 0);
                    if (k != 0 && k != all - 1 && k != all / 2 - 1 && k != all / 2 && line.sqrMagnitude > 1e-10f) outward = across * Vector3.Dot(line, along) - along * Vector3.Dot(line, across);
                    outward = outward.normalized;
                    Vector3 p = on(k, s.x, s.y), normal = (outward * Mathf.Cos(s.z) + Vector3.up * Mathf.Sin(s.z)).normalized;
                    Vector2 uv = band < 0 ? new Vector2(p.x + p.y, p.z + p.y) : new Vector2(.1f * (i % 8), band + (s == section[0] ? Band : -Band));
                    Vector3 run = Vector3.Cross(Vector3.up, outward);
                    m.Vertex(place(p), back(normal), back(run), back(Vector3.Cross(normal, run)), uv);
                }
            }
            for (int i = 0; i < all; i++)
                for (int k = 0; k < count - 1; k++)
                {
                    int a = first + i * count + k;
                    Vector3 normal = m.normals[a] + m.normals[a + 1] + m.normals[a + count] + m.normals[a + count + 1];
                    // four corners that make a dart are split at the inner one
                    bool dart = Facing(m, a, a + 1, a + count + 1, normal) != Facing(m, a, a + count + 1, a + count, normal);
                    if (dart) Quad(m, a + 1, a + count + 1, a + count, a, normal); else Quad(m, a, a + 1, a + count + 1, a + count, normal);
                }
        }

        void Sheet(MeshData m, List<float> at, List<Vector2> edges, float low, float high, System.Func<Vector2, Vector2> uv, System.Func<Vector3, Vector3> place, System.Func<Vector3, Vector3> turn)
        {
            int n = at.Count;
            foreach (bool top in new[] { false, true })
            {
                int start = m.vertices.Count;
                for (int i = 0; i < n; i++)
                    foreach (float e in new[] { edges[i].x, edges[i].y })
                        m.Vertex(place(along * at[i] + across * e + Vector3.up * (top ? high : low)), turn(top ? Vector3.up : Vector3.down), turn(across), turn(along), uv(new Vector2(e, at[i])));
                for (int i = 0; i < n - 1; i++) Quad(m, start + 2 * i, start + 2 * i + 1, start + 2 * i + 3, start + 2 * i + 2, turn(top ? Vector3.up : Vector3.down));
            }
            // the rim
            var ring = new List<Vector2>();
            for (int i = 0; i < n; i++) ring.Add(new Vector2(edges[i].y, at[i]));
            for (int i = n - 1; i >= 0; i--) ring.Add(new Vector2(edges[i].x, at[i]));
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Count], line = b - a;
                if (line.sqrMagnitude < 1e-10f) continue;
                Vector3 normal = turn((across * line.y - along * line.x).normalized), run = turn((across * line.x + along * line.y).normalized);
                int s = m.vertices.Count;
                foreach (Vector2 q in new[] { a, b })
                    foreach (float h in new[] { low, high }) m.Vertex(place(across * q.x + along * q.y + Vector3.up * h), normal, run, turn(Vector3.up), uv(q));
                Quad(m, s, s + 1, s + 3, s + 2, normal);
            }
        }

        // four corners in order round the edge, wound so that the face looks along the normal
        static void Quad(MeshData m, int a, int b, int c, int d, Vector3 normal)
        {
            Vector3 n = Vector3.Cross(m.vertices[b] - m.vertices[a], m.vertices[c] - m.vertices[a]) + Vector3.Cross(m.vertices[c] - m.vertices[a], m.vertices[d] - m.vertices[a]);
            if (Vector3.Dot(n, normal) > 0) { m.Triangle(a, b, c); m.Triangle(a, c, d); }
            else { m.Triangle(a, c, b); m.Triangle(a, d, c); }
        }

        // a round or oval bar between two points, closed at both ends. wide is its half width along a direction, thick square to that.
        // band: which strip of the picture, or -1 for a skin
        static void Rod(MeshData m, Vector3 from, Vector3 to, float wide, float thick, Vector3 along, float band)
        {
            Vector3 line = to - from;
            float length = line.magnitude;
            if (length < 1e-4f) return;
            Turn t = Turn.Look(line, along);                                    // y along the width, x along the thickness
            int sides = Mathf.Max(wide, thick) > .02f ? 14 : 8;
            float round = Mathf.PI * (wide + thick), pull = band < 0 && wide > 1.5f * thick ? .5f : 0;        // a skin's section: a round nose and a thin tail
            int start = m.vertices.Count;
            var ring = new List<Vector3>();
            for (int i = 0; i <= sides; i++)
            {
                float a = 2 * Mathf.PI * i / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                Vector3 p = t.x * s * thick * (1 + pull * c) + t.y * (c * wide - pull * .4f * wide), n = (t.x * s * wide + t.y * (c * thick - pull * s * s * thick)).normalized;
                ring.Add(p);
                foreach (int e in new[] { 0, 1 })
                    m.Vertex((e == 0 ? from : to) + p, n, t.x * c - t.y * s, t.z, band < 0 ? new Vector2(round * i / sides, e * length) : new Vector2(Mathf.Repeat(e * length, 100), band + Band * (2f * i / sides - 1)));
            }
            for (int i = 0; i < sides; i++) Quad(m, start + 2 * i, start + 2 * i + 1, start + 2 * i + 3, start + 2 * i + 2, m.normals[start + 2 * i] + m.normals[start + 2 * i + 2]);
            foreach (int e in new[] { 0, 1 })
            {
                Vector3 n = e == 0 ? -t.z : t.z;
                int mid = m.vertices.Count;
                m.Vertex(e == 0 ? from : to, n, t.x, t.y, new Vector2(.1f, Mathf.Max(0, band)));
                for (int i = 0; i <= sides; i++) m.Vertex((e == 0 ? from : to) + ring[i], n, t.x, t.y, new Vector2(.1f + Vector3.Dot(ring[i], t.x), band < 0 ? Vector3.Dot(ring[i], t.y) : band));
                for (int i = 0; i < sides; i++) Quad(m, mid, mid + 1 + i, mid + 2 + i, mid, n);
            }
        }

        // a flat bar along +Z that narrows towards its far end
        static void Bar(MeshData m, float length, float wide, float thick, float band)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++) { float z = i < 4 ? 0 : length, s = i < 4 ? 1 : .7f; c[i] = new Vector3((i % 4 == 1 || i % 4 == 2 ? 1 : -1) * wide * s, (i % 4 >= 2 ? 1 : -1) * thick, z); }
            Faces(m, c, band);
        }

        static void Block(MeshData m, Vector3 at, Vector3 whole, float band)
        {
            var c = new Vector3[8];
            for (int i = 0; i < 8; i++) c[i] = at + new Vector3((i % 4 == 1 || i % 4 == 2 ? .5f : -.5f) * whole.x, (i % 4 >= 2 ? .5f : -.5f) * whole.y, (i < 4 ? -.5f : .5f) * whole.z);
            Faces(m, c, band);
        }

        static readonly int[][] Sides = { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 3, 2, 6, 7 }, new[] { 1, 2, 6, 5 }, new[] { 0, 3, 7, 4 } };

        static void Faces(MeshData m, Vector3[] c, float band)
        {
            Vector3 mid = Vector3.zero;
            foreach (Vector3 p in c) mid += p / 8;
            foreach (int[] f in Sides)
            {
                Vector3 n = Vector3.Cross(c[f[1]] - c[f[0]], c[f[2]] - c[f[0]]).normalized;
                if (Vector3.Dot(n, c[f[0]] - mid) < 0) n = -n;
                int s = m.vertices.Count;
                for (int i = 0; i < 4; i++) m.Vertex(c[f[i]], n, c[f[1]] - c[f[0]], c[f[3]] - c[f[0]], new Vector2(.1f * (i % 2), band + Band * (i < 2 ? -1 : 1)));
                Quad(m, s, s + 1, s + 2, s + 3, n);
            }
        }

        static void Box(MeshData m, Vector3 low, Vector3 high, Turn turn)
        {
            for (int i = 0; i < 8; i++) m.vertices.Add(turn.On(new Vector3(i % 4 == 1 || i % 4 == 2 ? high.x : low.x, i % 4 >= 2 ? high.y : low.y, i < 4 ? low.z : high.z)));
            Vector3 mid = turn.On((low + high) / 2);
            foreach (int[] f in Sides) Quad(m, f[0], f[1], f[2], f[3], (m.vertices[f[0]] + m.vertices[f[2]]) / 2 - mid);
        }

        // one wheel round its own middle, axle along X
        void Tire(MeshData m)
        {
            float r = size.tire / 2, w = size.width;
            const int around = 28;
            // half of its section from the axle outwards: share of the width, share of the radius
            Vector2[] half = size.old ? new[] { new Vector2(.75f, 0), new Vector2(.35f, .82f), new Vector2(.42f, .86f), new Vector2(.5f, .92f), new Vector2(.36f, .98f), new Vector2(.14f, 1) }
                                      : new[] { new Vector2(.30f, 0), new Vector2(.30f, .16f), new Vector2(.24f, .2f), new Vector2(.27f, .5f), new Vector2(.42f, .57f), new Vector2(.5f, .74f), new Vector2(.47f, .88f), new Vector2(.34f, .965f), new Vector2(.14f, 1) };
            if (size.old) half[0].x = hub / w;
            float face = size.old ? .75f : .25f;
            foreach (int hand in new[] { 1, -1 })
            {
                int n = half.Length, start = m.vertices.Count;
                for (int k = 0; k < n; k++)
                {
                    Vector2 a = half[Mathf.Max(0, k - 1)], b = half[Mathf.Min(n - 1, k + 1)];
                    var run = new Vector2((b.x - a.x) * w, (b.y - a.y) * r);
                    var normal = new Vector2(run.y, -run.x).normalized;                 // x: outwards along the axle, y: away from it
                    if (k == n - 1) normal = new Vector2(0, 1);
                    if (k == 0) normal = new Vector2(1, 0);
                    for (int i = 0; i <= around; i++)
                    {
                        float t = 2 * Mathf.PI * i / around, c = Mathf.Cos(t), s = Mathf.Sin(t);
                        m.Vertex(new Vector3(hand * half[k].x * w, half[k].y * r * c, half[k].y * r * s), new Vector3(hand * normal.x, normal.y * c, normal.y * s), new Vector3(0, -s, c), new Vector3(0, c, s),
                            new Vector2(face + .245f * half[k].y * s, .75f + .245f * half[k].y * c));
                    }
                }
                for (int k = 0; k < n - 1; k++)
                    for (int i = 0; i < around; i++)
                    {
                        int a = start + k * (around + 1) + i;
                        Quad(m, a, a + 1, a + around + 2, a + around + 1, m.normals[a] + m.normals[a + around + 2] + new Vector3(hand * .01f, 0, 0));
                    }
            }
            // the tread between the two halves
            int first = m.vertices.Count;
            float edge = half[half.Length - 1].x * w;
            for (int i = 0; i <= around; i++)
            {
                float t = 2 * Mathf.PI * i / around, c = Mathf.Cos(t), s = Mathf.Sin(t);
                foreach (int hand in new[] { 1, -1 }) m.Vertex(new Vector3(hand * edge, r * c, r * s), new Vector3(0, c, s), new Vector3(0, -s, c), Vector3.right, new Vector2(4f * i / around, Rubber + hand * Band));
            }
            for (int i = 0; i < around; i++) Quad(m, first + 2 * i, first + 2 * i + 1, first + 2 * i + 3, first + 2 * i + 2, m.normals[first + 2 * i] + m.normals[first + 2 * i + 2]);
        }

        // a teardrop over a wheel, cut off flat at the bottom. at: the wheel's middle, from the foot of the leg
        void Spat(MeshData m, Vector3 at)
        {
            float r = size.tire / 2, front = 1.18f * r, back = 2.0f * r, wide = size.width / 2 + .03f + .05f * r, floor = -.52f * r;
            const int rings = 18, around = 20;
            var grid = new Vector3[rings + 1, around + 1];
            for (int i = 0; i <= rings; i++)
            {
                float a = Mathf.PI * i / rings, z = Mathf.Lerp(front, -back, (1 - Mathf.Cos(a)) / 2);
                float q = z > 0 ? z / front : -z / back, fat = z > 0 ? Mathf.Sqrt(Mathf.Max(0, 1 - q * q)) : Mathf.Pow(Mathf.Max(0, 1 - Mathf.Pow(q, 1.7f)), .9f);
                for (int k = 0; k <= around; k++)
                {
                    float b = 2 * Mathf.PI * k / around, c = Mathf.Cos(b), s = Mathf.Sin(b), fuller = Mathf.Pow(Mathf.Abs(s), .75f) * Mathf.Sign(s);
                    grid[i, k] = side * fuller * wide * Mathf.Pow(fat, .8f) + up * Mathf.Max(floor * Mathf.Min(1, fat * 2.5f), c * 1.13f * r * fat) + forward * z;
                }
            }
            int start = m.vertices.Count;
            float ring = 2 * Mathf.PI * r;
            for (int i = 0; i <= rings; i++)
                for (int k = 0; k <= around; k++)
                {
                    Vector3 u = grid[i, k == around ? 1 : k + 1] - grid[i, k == 0 ? around - 1 : k - 1], v = grid[Mathf.Min(rings, i + 1), k] - grid[Mathf.Max(0, i - 1), k];
                    Vector3 n = Vector3.Cross(u, v), mid = forward * Mathf.Clamp(Vector3.Dot(grid[i, k], forward), -back * .8f, front * .5f);
                    n = i == 0 ? forward : i == rings ? -forward : n.sqrMagnitude < 1e-14f ? (grid[i, k] - mid).normalized : n.normalized;
                    if (Vector3.Dot(n, grid[i, k] - mid) < 0) n = -n;
                    m.Vertex(at + grid[i, k], n, side, forward, new Vector2(ring * k / around, Vector3.Dot(grid[i, k], forward)));
                }
            for (int i = 0; i < rings; i++)
                for (int k = 0; k < around; k++)
                {
                    int a = start + i * (around + 1) + k;
                    Quad(m, a, a + 1, a + around + 2, a + around + 1, m.normals[a] + m.normals[a + 1] + m.normals[a + around + 2] + m.normals[a + around + 1]);
                }
        }
    }
}
