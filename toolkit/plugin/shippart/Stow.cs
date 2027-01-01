// What the ship writes down of an aircraft below deck, where it comes back, and whether it came back whole. No calls into the game.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    /// <summary>One aircraft below deck. Its parts are in a ConfigNode beside this. How it stood on its wheels is kept too, so that it comes back standing the same way: nose up if it has a tail wheel.</summary>
    public class Stowed
    {
        public string name = "", crew = "";                  // crew: names, comma between them
        public float tons, high;                             // high: its origin over the deck, as it stood
        public Vector3 size;                                 // across, along, up as it stood, m
        public Vector3 nose, roof;                           // its own +y and +z in the hull's axes, with the heading taken out: nose dead ahead

        static string F(float x) { return x.ToString("R", CultureInfo.InvariantCulture); }
        static string F(Vector3 v) { return F(v.x) + "," + F(v.y) + "," + F(v.z); }
        static Vector3 V(string s) { float[] f = s.Split(',').Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray(); return new Vector3(f[0], f[1], f[2]); }

        /// <summary>As lines for a saved game. Points in the figures whatever language Windows speaks.</summary>
        public Dictionary<string, string> Write() { return new Dictionary<string, string> { { "name", name }, { "crew", crew }, { "tons", F(tons) }, { "high", F(high) }, { "size", F(size) }, { "nose", F(nose) }, { "roof", F(roof) } }; }
        public static Stowed Read(System.Func<string, string> line)
        {
            return new Stowed { name = line("name") ?? "", crew = line("crew") ?? "", tons = float.Parse(line("tons"), CultureInfo.InvariantCulture), high = float.Parse(line("high"), CultureInfo.InvariantCulture), size = V(line("size")), nose = V(line("nose")), roof = V(line("roof")) };
        }

        /// <summary>at, y, z: its origin and its own +y and +z, in the hull's axes (z down). deck: top of the flight deck over the keel.</summary>
        public void Stands(Vector3 at, Vector3 y, Vector3 z, float deck)
        {
            high = -at.z - deck; float s = y.x, c = y.y, l = Mathf.Sqrt(s * s + c * c); if (l < 1e-4f) { nose = y; roof = z; return; }
            s /= l; c /= l; nose = Turned(y, s, c); roof = Turned(z, s, c);
        }
        static Vector3 Turned(Vector3 v, float s, float c) { return new Vector3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }

        /// <summary>Where its origin goes, in the hull's axes, to stand on this place of the deck, so much above it.</summary>
        public Vector3 Place(float x, float y, float deck, float clear) { return new Vector3(x, y, -(deck + high + clear)); }

        /// <summary>m2 of hangar floor it takes, as the designer's window counts it.</summary>
        public float Floor { get { return (size.x + .5f) * (size.y + .5f); } }

        /// <summary>Why it can't go below, or null. Sizes in m; free: m2 of hangar floor that is left.</summary>
        public static string Refused(Vector3 size, float tons, float free, float liftWide, float liftLong, float tall, float liftTons)
        {
            if ((size.x + .5f) * (size.y + .5f) > free) return string.Format(CultureInfo.InvariantCulture, "the hangar is full: {0:0} m2 left, it needs {1:0}", Mathf.Max(0, free), (size.x + .5f) * (size.y + .5f));
            // it may stand either way round on the lift
            if (!(size.x <= liftWide && size.y <= liftLong || size.y <= liftWide && size.x <= liftLong)) return string.Format(CultureInfo.InvariantCulture, "{0:0.0} x {1:0.0} m is too large for the lift of {2:0.0} x {3:0.0} m", size.x, size.y, liftWide, liftLong);
            if (size.z > tall) return string.Format(CultureInfo.InvariantCulture, "{0:0.0} m is too tall for the hangar of {1:0.0} m", size.z, tall);
            return tons > liftTons ? string.Format(CultureInfo.InvariantCulture, "{0:0.0} t is too heavy for the lift, which carries {1:0.0} t", tons, liftTons) : null;
        }

        /// <summary>Two lists of "what = figure or word": the lines that differ. Figures may be off by a thousandth, or by .01.</summary>
        public static List<string> Differ(IList<string> before, IList<string> after)
        {
            var bad = new List<string>(); var left = after.ToList();
            foreach (string line in before)
            {
                int at = line.LastIndexOf(" = "); string what = line.Substring(0, at + 3); int i = left.FindIndex(l => l.StartsWith(what));
                if (i < 0) { bad.Add(line + ", now missing"); continue; }
                string was = line.Substring(at + 3), now = left[i].Substring(at + 3); left.RemoveAt(i); double a, b;
                bool same = double.TryParse(was, NumberStyles.Float, CultureInfo.InvariantCulture, out a) && double.TryParse(now, NumberStyles.Float, CultureInfo.InvariantCulture, out b) ? System.Math.Abs(a - b) <= System.Math.Max(.01, System.Math.Abs(a) * .001) : was == now;
                if (!same) bad.Add(line + ", now " + now);
            }
            bad.AddRange(left.Select(l => l + ", was not there before")); return bad;
        }
    }
}
