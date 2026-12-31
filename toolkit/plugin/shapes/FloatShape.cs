// The shape of a seaplane's float as plain mathematics, testable without KSP: hull with V bottom, chines and step, what carries it (struts or a pylon), and
// a water rudder. The skin comes from ShapeBuilder like a fuselage's. How it swims is not here: the water physics take the finished mesh (../water).
// Axes as on the fuselage: +Y forward, X sideways, +Z down. The origin is the middle of the hull.
using System.Collections.Generic;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Shapes
{
    public class FloatSize
    {
        public const int Flush = 0, Struts = 1, Pylon = 2, Side = 3;        // Flush: its deck on the craft's belly. Side: beside a hull, as a sponson
        public const int Stays = 0, Out = 1, In = 2, Up = 3;                // folding: swings outwards or inwards about the top of its struts, or is pulled up

        public float length = 6, beam = .8f, height = .7f;      // height: from the keel at the step to the deck
        public float step = .53f, stepHeight = .06f;            // where the step is, share of the length from the bow; how high, share of the beam. 0 = no step
        public float dead = 22, bowDead = 48;                   // degrees the bottom rises from keel to chine, at the step and at the bow
        public float bowRise = .72f, bluntness = .5f;           // how far the keel comes up to the bow, share of the height; how full the bow is from above
        public float tail = 6, tailWidth = .12f;                // degrees the keel rises behind the step; the width of the stern, share of the beam
        public float deck = .8f;                                // how round the deck is, 0 to 1
        public int mount = Struts;
        public float stand = .9f, spread, gap = 1.6f, place = .06f;     // deck to the attachment; how far that is to the side of it, and ahead of the step (share of the length); between the struts
        public float sunk;                                      // Flush, Side: how far it reaches into the craft, so that a round belly leaves no gap
        public int fold; public float turn = 90;                // how it folds, and by how many degrees
        public bool bars; public float reach;                   // bars between two floats, each builds its half: metres to the craft's middle
        public bool rudder = true;
        public float hand = 1;                                  // which side of the craft it is on, +1 or -1 along x. spread leans the struts towards the craft

        public FloatSize Clone() { return (FloatSize)MemberwiseClone(); }

        public void Tidy()
        {
            length = Mathf.Clamp(length, .6f, 30); beam = Mathf.Clamp(beam, .1f, 6); height = Mathf.Clamp(height, .1f, 5);
            step = Mathf.Clamp(step, .35f, .75f); stepHeight = Mathf.Clamp(stepHeight, 0, .15f);
            dead = Mathf.Clamp(dead, 0, 40); bowDead = Mathf.Clamp(bowDead, dead, 65);
            bowRise = Mathf.Clamp(bowRise, .1f, .85f); bluntness = Mathf.Clamp01(bluntness);
            tail = Mathf.Clamp(tail, 0, 14); tailWidth = Mathf.Clamp(tailWidth, .05f, 1); deck = Mathf.Clamp01(deck);
            stand = Mathf.Clamp(stand, 0, 5); spread = Mathf.Clamp(spread, -4, 4); gap = Mathf.Clamp(gap, .1f, .8f * length); place = Mathf.Clamp(place, -.35f, .35f);
            reach = Mathf.Clamp(reach, 0, 10); mount = Mathf.Clamp(mount, 0, 3);
            sunk = Mathf.Clamp(sunk, 0, mount == Side ? .45f * beam : .9f * height); fold = Mathf.Clamp(fold, 0, 3); turn = Mathf.Clamp(turn, 10, 180);
        }

        /// <summary>All of it larger or smaller, but for what it stands on.</summary>
        public void Scale(float by) { length *= by; beam *= by; height *= by; gap *= by; sunk *= by; }
    }

    public class FloatShape
    {
        public readonly FloatSize size;
        public MeshData skin, ends, blade = new MeshData();     // the hull; its end plates with struts and bars; the rudder about its hinge
        public readonly List<MeshData> hulls = new List<MeshData>();        // collision shapes, none with a hollow
        public WaterHull water;
        public float stepAt;                                    // y of the step
        public Vector3 hinge, bladeMiddle, node, nodeWay = Vector3.forward, centre;        // of the rudder, and the middle of its blade from there; where the part is attached, and which way that looks, into the part; centre of mass
        public float bladeArea, across, hullArea, strutArea;
        public List<Vector2[]> side;                            // for the window: top and keel along the hull, as Body.side

        // one slice of the hull
        struct Slice { public float y, half, deck, keel, chine; }

        public FloatShape(FloatSize given, bool withWater = true)
        {
            size = given.Clone(); size.Tidy();
            FloatSize s = size;
            stepAt = (.5f - s.step) * s.length;

            var slices = new List<Slice>();
            foreach (float a in new[] { 1, .8f, .55f, .28f, 0 }) slices.Add(Behind(a));
            foreach (float b in new[] { 0, .2f, .4f, .57f, .71f, .82f, .9f, .95f, .985f, 1 }) slices.Add(Ahead(b));
            var section = new SectionSize { length = s.length, smooth = true, stations = new List<Station>() };
            foreach (Slice c in slices)
            {
                float middle = (c.keel + c.deck) / 2, tall = (c.keel - c.deck) / 2;
                var outline = new Outline().Add(0, -1, 0).Add(1, -1, s.deck).Add(1, (c.chine - middle) / tall, 0).Add(0, 1, 0);
                section.stations.Add(new Station { at = c.y / s.length + .5f, width = 2 * c.half, height = 2 * tall, up = -middle, outline = outline });
            }
            Body body = section.Build(true);
            skin = body.skin; ends = body.ends; across = body.across; side = body.side; hullArea = body.skinArea;

            if (withWater)
            {
                var vertices = new List<Vector3>(skin.vertices); var triangles = new List<int>(skin.triangles);
                foreach (int t in ends.triangles) triangles.Add(t + skin.vertices.Count);
                vertices.AddRange(ends.vertices);
                water = WaterHull.From(vertices, triangles, 36, stepAt);
            }

            // two collision shapes: before and behind the step
            hulls.Add(Solid(slices.GetRange(5, slices.Count - 5))); hulls.Add(Solid(slices.GetRange(0, 5)));
            centre = body.skinCentre;

            float deckAt = -s.height / 2, y = stepAt + s.place * s.length, front = y + s.gap / 2, rear = y - s.gap / 2, lean = -s.hand * s.spread;
            node = new Vector3(0, y, deckAt + (s.mount == FloatSize.Flush ? s.sunk : 0));
            if (s.mount == FloatSize.Side) { Slice there = At(y); node = new Vector3(-s.hand * (there.half - s.sunk), y, (there.deck + there.chine) / 2); nodeWay = Vector3.right * s.hand; }
            else if (s.mount != FloatSize.Flush && s.stand > .01f)
            {
                node = new Vector3(lean, y, deckAt - s.stand);
                float thick = .05f + .07f * s.beam;             // a strut's chord
                if (s.mount == FloatSize.Pylon) Bar(new Vector3(0, y, Deck(y) + .04f), new Vector3(lean, y, node.z - .02f), s.gap * 1.12f, s.gap, .15f, false);
                else
                {
                    Bar(new Vector3(0, front, Deck(front) + .04f), new Vector3(lean, front, node.z - .02f), thick, thick, .38f, false);
                    Bar(new Vector3(0, rear, Deck(rear) + .04f), new Vector3(lean, rear, node.z - .02f), thick, thick, .38f, false);
                    if (s.stand > .25f) Bar(new Vector3(0, rear + thick * .3f, Deck(rear) + .04f), new Vector3(lean, front - thick * .3f, node.z - .02f), thick * .8f, thick * .8f, .38f, false);
                }
                centre = (body.skinCentre * hullArea + (node + new Vector3(0, y, deckAt)) / 2 * strutArea) / (hullArea + strutArea);
            }
            if (s.bars && s.reach > s.beam / 2 + .02f)
                foreach (float at in new[] { front, rear })
                {
                    float z = Deck(at) + .1f * s.height, thick = .05f + .06f * s.beam;
                    Bar(new Vector3(-s.hand * Half(at) * .8f, at, z), new Vector3(-s.hand * s.reach, at, z), thick, thick, .38f, true);
                }

            if (s.rudder)
            {
                Slice stern = slices[0];
                float chord = .036f * s.length, deep = Mathf.Max(.12f, s.height / 2 - stern.keel + .035f * s.length), top = stern.keel - .75f * (stern.keel - stern.deck);
                hinge = new Vector3(0, .01f - s.length / 2, 0);
                bladeArea = chord * deep;
                bladeMiddle = new Vector3(0, -chord / 2, stern.keel + deep * .6f);
                Blade(chord, top, stern.keel + deep, .012f + .002f * s.length);
            }
        }

        /// <summary>Where the whole float goes when it folds, about the place it is held at. far: 0 down, 1 folded.</summary>
        public void Fold(float far, out Vector3 at, out Quaternion turned)
        {
            at = Vector3.zero; turned = Quaternion.identity;
            if (size.fold == FloatSize.Up) { at = Vector3.back * (Lift * far); return; }
            if (size.fold == FloatSize.Stays) return;
            float half = size.hand * (size.fold == FloatSize.Out ? 1 : -1) * size.turn * far * Mathf.Deg2Rad / 2;
            turned = new Quaternion(0, Mathf.Sin(half), 0, Mathf.Cos(half));            // about y; written out, because Quaternion.AngleAxis needs the running game
            at = node - turned * node;
        }
        /// <summary>How far it is pulled up: the deck comes to the craft's belly, a flush one goes in by three quarters of its height.</summary>
        public float Lift { get { return size.mount == FloatSize.Struts || size.mount == FloatSize.Pylon ? size.stand : .75f * (size.height - size.sunk); } }

        // ---- the hull's lines

        Slice Ahead(float b)
        {
            FloatSize s = size;
            float u = Mathf.Clamp01((b - .3f) / .7f), rise = Mathf.Clamp01((b - .35f) / .65f), half = s.height / 2;
            var c = new Slice { y = Mathf.Lerp(stepAt + .01f, s.length / 2, b) };
            c.half = Mathf.Max(.02f * s.beam, s.beam / 2 * Mathf.Pow(1 - Mathf.Pow(u, 1.8f + 1.4f * s.bluntness), .6f));
            c.keel = half - s.bowRise * s.height * Mathf.Pow(rise, 2.8f);
            c.deck = -half + .06f * s.height * b * b * b;
            // the nose itself is round: deck and keel run together over the last bit
            float end = Mathf.Clamp01((b - .84f) / .16f), open = Mathf.Max(.06f, Mathf.Sqrt(1 - end * end)), meet = Mathf.Lerp(c.deck, c.keel, .45f);
            c.deck = Mathf.Lerp(meet, c.deck, open); c.keel = Mathf.Lerp(meet, c.keel, open);
            return Chine(c, Mathf.Lerp(s.dead, s.bowDead, Mathf.Pow(b, 1.4f)));
        }

        Slice Behind(float a)
        {
            FloatSize s = size;
            float along = a * (stepAt - .01f + s.length / 2), half = s.height / 2;
            var c = new Slice { y = Mathf.Lerp(stepAt - .01f, -s.length / 2, a) };
            c.half = s.beam / 2 * Mathf.Lerp(1, s.tailWidth, Mathf.Pow(a, 1.8f));
            c.deck = -half + .08f * s.height * a * a;
            c.keel = Mathf.Max(half - s.stepHeight * s.beam - Mathf.Tan(s.tail * Mathf.Deg2Rad) * along, c.deck + s.height * Mathf.Lerp(.5f, .2f, a));
            return Chine(c, s.dead);
        }

        static Slice Chine(Slice c, float dead)
        {
            c.chine = Mathf.Max(c.keel - c.half * Mathf.Tan(dead * Mathf.Deg2Rad), c.deck + .3f * (c.keel - c.deck));
            c.chine = Mathf.Min(c.chine, c.keel - .002f);
            return c;
        }

        Slice At(float y) { return y > stepAt ? Ahead((y - stepAt - .01f) / (size.length / 2 - stepAt - .01f)) : Behind(Mathf.Clamp01((stepAt - .01f - y) / (stepAt - .01f + size.length / 2))); }
        /// <summary>One cut across the hull, for the window: half its width, then z of deck, keel and chine.</summary>
        public Vector4 Cut(float y) { Slice c = At(y); return new Vector4(c.half, c.deck, c.keel, c.chine); }
        float Deck(float y) { return At(y).deck; }
        float Half(float y) { return At(y).half; }

        MeshData Solid(List<Slice> slices)
        {
            var mesh = new MeshData();
            const int n = 10;
            foreach (Slice c in slices)
            {
                float r = .95f * size.deck, x = r * c.half, z = r * (c.chine - c.deck);
                foreach (Vector2 p in new[] { new Vector2(0, c.keel), new Vector2(c.half, c.chine), new Vector2(c.half, c.deck + z), new Vector2(c.half - .29f * x, c.deck + .29f * z), new Vector2(c.half - x, c.deck),
                                              new Vector2(x - c.half, c.deck), new Vector2(.29f * x - c.half, c.deck + .29f * z), new Vector2(-c.half, c.deck + z), new Vector2(-c.half, c.chine) })
                    mesh.vertices.Add(new Vector3(p.x, c.y, p.y));
                mesh.vertices.Add(new Vector3(-c.half / 2, c.y, (c.chine + c.keel) / 2));
            }
            for (int k = 0; k + 1 < slices.Count; k++)
                for (int i = 0; i < n; i++) { int a = k * n + i, b = k * n + (i + 1) % n; mesh.Triangle(a, b, b + n); mesh.Triangle(a, b + n, a + n); }
            int last = (slices.Count - 1) * n;
            for (int i = 1; i + 1 < n; i++) { mesh.Triangle(0, i + 1, i); mesh.Triangle(last, last + i, last + i + 1); }
            return mesh;
        }

        // a streamlined strut, bar or pylon, its long way (chord) along y. lies: it runs sideways, else up
        void Bar(Vector3 from, Vector3 to, float chordFrom, float chordTo, float thick, bool lies)
        {
            const int n = 14;
            Vector3 way = (to - from).normalized, flat = lies ? Vector3.forward : Vector3.right;
            float run = (to - from).magnitude; int first = ends.vertices.Count;
            for (int end = 0; end < 2; end++)
            {
                float chord = end == 0 ? chordFrom : chordTo; Vector3 at = end == 0 ? from : to;
                for (int i = 0; i <= n; i++)
                {
                    // round in front, thin behind
                    float angle = 2 * Mathf.PI * i / n, x = (Mathf.Cos(angle) + 1) / 2, y = Mathf.Sin(angle) * Mathf.Sqrt(x) * .62f * Mathf.Sqrt(Mathf.Max(0, 2 - x)) * thick;
                    Vector3 normal = (Vector3.up * Mathf.Cos(angle) * thick * 1.4f + flat * (Mathf.Sin(angle) + (Mathf.Abs(Mathf.Sin(angle)) < .01f ? 0 : .15f * Mathf.Sign(Mathf.Sin(angle))))).normalized;
                    normal = (normal - way * Vector3.Dot(normal, way)).normalized;
                    ends.Vertex(at + Vector3.up * ((x - .5f) * chord) + flat * (y * chord), normal, Vector3.Cross(way, normal), way, new Vector2(i * chord * 2.1f / n, end * run));
                }
            }
            bool turned = Vector3.Dot(Vector3.Cross(Vector3.up, flat), way) > 0;
            for (int i = 0; i < n; i++)
            {
                int a = first + i, b = a + 1, c = a + n + 1, d = c + 1;
                if (turned) { ends.Triangle(a, b, d); ends.Triangle(a, d, c); } else { ends.Triangle(a, d, b); ends.Triangle(a, c, d); }
            }
            strutArea += (chordFrom + chordTo) * 1.05f * run;
        }

        void Blade(float chord, float top, float bottom, float thick)
        {
            // from the hinge back; narrow at the top, its lower rear corner cut off
            var line = new[] { new Vector2(0, top), new Vector2(-.45f * chord, top), new Vector2(-chord, Mathf.Lerp(top, bottom, .45f)), new Vector2(-chord, bottom - .3f * chord), new Vector2(-.65f * chord, bottom), new Vector2(0, bottom) };
            for (int k = 0; k < 2; k++)
            {
                float x = k == 0 ? thick / 2 : -thick / 2; int first = blade.vertices.Count;
                foreach (Vector2 p in line) blade.Vertex(new Vector3(x, p.x, p.y), new Vector3(k == 0 ? 1 : -1, 0, 0), Vector3.up, Vector3.forward, p);
                for (int i = 1; i + 1 < line.Length; i++) {
                    bool right = Vector3.Cross(blade.vertices[first + i] - blade.vertices[first], blade.vertices[first + i + 1] - blade.vertices[first]).x > 0;
                    if (right == (k == 0)) blade.Triangle(first, first + i, first + i + 1); else blade.Triangle(first, first + i + 1, first + i);
                }
            }
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 p = line[i], q = line[(i + 1) % line.Length], d = (q - p).normalized; int first = blade.vertices.Count;
                var normal = new Vector3(0, -d.y, d.x);
                foreach (Vector2 e in new[] { p, q }) foreach (float x in new[] { thick / 2, -thick / 2 }) blade.Vertex(new Vector3(x, e.x, e.y), normal, Vector3.right, new Vector3(0, d.x, d.y), e);
                Vector3 facing = Vector3.Cross(blade.vertices[first + 1] - blade.vertices[first], blade.vertices[first + 2] - blade.vertices[first]);
                if (Vector3.Dot(facing, normal) > 0) { blade.Triangle(first, first + 1, first + 3); blade.Triangle(first, first + 3, first + 2); }
                else { blade.Triangle(first, first + 3, first + 1); blade.Triangle(first, first + 2, first + 3); }
            }
        }
    }

    /// <summary>Ready-made floats. The sizes are estimates: hulls that carry about 1.8 times their share of that aircraft's weight, in its proportions.</summary>
    public class FloatPreset
    {
        public const int Floats = 0, Wing = 1, Boat = 2, Real = 3;
        public string name, note; public int kind; public FloatSize size;

        static FloatPreset Make(int kind, string name, string note, float length, float beam, float height, int mount, float stand, float gap)
        { return new FloatPreset { kind = kind, name = name, note = note, size = new FloatSize { length = length, beam = beam, height = height, mount = mount, stand = stand, gap = gap, bars = false } }; }
        FloatPreset With(System.Action<FloatSize> change) { change(size); return this; }
        // the bottom of a flying boat: flat sides, a sharp bow, a long tail that rises
        static System.Action<FloatSize> Hull(float sunk) { return s => { s.sunk = sunk; s.deck = .15f; s.dead = 20; s.bowDead = 52; s.bowRise = .8f; s.bluntness = .65f; s.step = .5f; s.tail = 5; s.tailWidth = .15f; s.place = 0; }; }
        const int F = FloatSize.Flush, S = FloatSize.Struts, P = FloatSize.Pylon, D = FloatSize.Side;

        public static readonly List<FloatPreset> All = new List<FloatPreset>
        {
            Make(Floats, "Light, pair", "Two of them carry an aircraft of 1 t", 5.2f, .70f, .55f, S, .8f, 1.3f),
            Make(Floats, "Fighter, pair", "Two of them carry an aircraft of 3.5 t", 7.6f, .95f, .85f, S, 1, 1.8f),
            Make(Floats, "Bomber, pair", "Two of them carry an aircraft of 10 t", 10.4f, 1.45f, 1.25f, S, 1.6f, 2.6f),
            Make(Floats, "Single, under the belly", "One carries an aircraft of 3 t. It needs a small float under each wing", 7.6f, 1.2f, 1.05f, P, .7f, 2),
            Make(Wing, "Wing tip float", "Keeps a wing out of the water", 2.1f, .45f, .42f, S, .6f, .55f).With(s => { s.rudder = false; s.step = .55f; s.tailWidth = .1f; }),
            Make(Floats, "Flat pontoon", "As on the first floatplanes: a box without a step", 3.4f, .8f, .42f, S, .6f, 1.1f).With(s => { s.dead = 0; s.bowDead = 6; s.stepHeight = 0; s.tail = 3; s.tailWidth = .9f; s.deck = .1f; s.bowRise = .6f; s.bluntness = 1; s.rudder = false; }),
            Make(Wing, "Wing tip float, large", "For a flying boat of 10 t and more", 3.6f, .75f, .7f, P, 1.1f, .8f).With(s => { s.rudder = false; s.step = .55f; s.tailWidth = .1f; s.deck = 1; }),
            Make(Wing, "Folds out to the tip", "Swings outwards in flight and becomes the wing's tip. Hang it a strut's length in from the tip", 2.6f, .55f, .55f, S, .9f, .8f).With(s => { s.rudder = false; s.deck = 1; s.fold = FloatSize.Out; }),
            Make(Wing, "Folds in under the wing", "Swings inwards and lies along the wing's underside", 2.4f, .5f, .46f, P, .7f, .45f).With(s => { s.rudder = false; s.deck = 1; s.fold = FloatSize.In; s.turn = 70; }),
            Make(Boat, "Boat hull, small", "Goes under a fuselage and makes it a flying boat of 3 t. It needs a small float under each wing", 9, 1.35f, .95f, F, 0, 1).With(Hull(.35f)),
            Make(Boat, "Boat hull, medium", "Goes under a fuselage, for a flying boat of 9 t", 13.5f, 2, 1.35f, F, 0, 1).With(Hull(.5f)),
            Make(Boat, "Boat hull, large", "Goes under a fuselage, for a flying boat of 25 t", 19.5f, 2.9f, 1.8f, F, 0, 1).With(Hull(.65f)),
            Make(Boat, "Sponson", "A stub on each side of a boat hull, which keeps it upright in place of wing floats", 3.6f, 1.5f, .5f, D, 0, 1).With(s => { s.rudder = false; s.dead = 6; s.bowDead = 20; s.stepHeight = .03f; s.tailWidth = .55f; s.sunk = .25f; s.deck = .7f; s.bowRise = .6f; s.bluntness = .8f; }),
            Make(Boat, "Hull pulled up in flight", "A belly float that is drawn up against the fuselage", 9, 1.4f, 1.1f, P, .8f, 2.6f).With(s => { s.deck = .3f; s.fold = FloatSize.Up; }),
            Make(Real, "Spitfire floatplane", "Pair on faired pylons", 7.8f, .95f, .92f, P, 1.1f, 1.5f).With(s => { s.deck = 1; }),
            Make(Real, "Supermarine S.6B", "Racer, pair of slim floats", 7.3f, .72f, .74f, S, 1.05f, 2).With(s => { s.deck = 1; s.bluntness = .2f; s.rudder = false; s.dead = 26; }),
            Make(Real, "Arado Ar 196", "Pair on struts", 7.9f, .95f, .8f, S, 1.05f, 1.9f),
            Make(Real, "Heinkel He 115", "Pair on struts", 10.3f, 1.5f, 1.25f, S, 1.7f, 2.8f),
            Make(Real, "Junkers Ju 52 See", "Pair on struts", 11, 1.6f, 1.25f, S, 1.4f, 3),
            Make(Real, "Nakajima A6M2-N", "One big float on a leaning pylon. Add its wing floats", 7.2f, 1.15f, 1.02f, P, .65f, 1.5f).With(s => { s.deck = 1; s.bluntness = .35f; }),
            Make(Real, "A6M2-N wing float", "One under each wing, on a slim pylon", 2.3f, .42f, .42f, P, .75f, .4f).With(s => { s.rudder = false; s.deck = 1; }),
            Make(Real, "Vought Kingfisher", "One big float. Add its wing floats", 7.9f, 1.2f, .98f, P, .8f, 2.2f),
            Make(Real, "Brandenburg W.29", "First war, pair of plain floats", 5, .78f, .66f, S, .9f, 1.7f).With(s => { s.dead = 4; s.bowDead = 12; s.deck = .2f; s.tailWidth = .5f; s.rudder = false; s.bluntness = .9f; }),
            Make(Real, "Consolidated Catalina hull", "Goes under a fuselage. Add its folding tip floats", 18.5f, 3, 1.9f, F, 0, 1).With(Hull(.7f)),
            Make(Real, "Catalina tip float", "Swings out and becomes the wing's tip. Hang it a strut's length in from the tip", 2.9f, .62f, .62f, S, 1.15f, .9f).With(s => { s.rudder = false; s.deck = 1; s.fold = FloatSize.Out; }),
            Make(Real, "Supermarine Walrus hull", "Goes under a fuselage. Add its wing floats", 10.8f, 1.5f, 1.15f, F, 0, 1).With(Hull(.4f)),
            Make(Real, "Dornier Wal sponson", "One on each side of the hull", 4, 2.1f, .6f, D, 0, 1).With(s => { s.rudder = false; s.dead = 5; s.bowDead = 18; s.stepHeight = .02f; s.tailWidth = .6f; s.sunk = .3f; s.deck = .7f; s.bowRise = .6f; s.bluntness = .85f; }),
            Make(Real, "Grumman Duck", "One long float set into the belly. Add its wing floats", 8.8f, 1.15f, 1.15f, F, 0, 1).With(s => { s.sunk = .3f; s.deck = .4f; }),
            Make(Real, "Blackburn B-20", "The bottom of the hull is let down on a pylon for the water, and drawn up in flight", 14, 2.1f, 1.4f, P, 1.4f, 4.5f).With(s => { s.deck = .3f; s.bluntness = .7f; s.fold = FloatSize.Up; }),
        };
    }
}
