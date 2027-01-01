// Which mark a hit leaves and how big it is. Without KSP, so tests/marks.sh can run it.
using UnityEngine;

namespace KerbachEngineering.Marks
{
    /// <summary>The rows of the picture sheet, from the bottom up (toolkit/hit_marks.py paints them in this order).</summary>
    public enum Mark { Hole, Torn, PlateHole, Dent, Scrape, Burst, Exit, Jet }

    public static class MarkStyle
    {
        public const int Kinds = 8, Looks = 4;

        /// <summary>burst: the shell goes off as it strikes. bounced and pierced both false: the skin held.</summary>
        public static Mark Kind(bool pierced, bool bounced, bool burst, bool outward, bool plate)
        {
            if (bounced) return Mark.Scrape;
            if (!pierced) return burst ? Mark.Burst : Mark.Dent;
            return outward ? Mark.Exit : plate ? Mark.PlateHole : burst ? Mark.Torn : Mark.Hole;
        }

        /// <summary>Side of the mark's square in m. Holes in thin skin are drawn about 1.7 times too wide, or a rifle's would not be seen.</summary>
        public static float Size(Mark kind, float caliber)
        {
            float m = Mathf.Max(caliber, 5) / 1000;
            switch (kind)
            {
                case Mark.Hole: return Mathf.Max(.07f, 7 * m);
                case Mark.Exit: return Mathf.Max(.09f, 8 * m);
                case Mark.Torn: return Mathf.Clamp(17 * m, .12f, 1.5f);
                case Mark.PlateHole: return Mathf.Max(.07f, 5 * m);
                case Mark.Dent: return Mathf.Max(.06f, 5 * m);
                case Mark.Scrape: return Mathf.Max(.1f, 8 * m);
                case Mark.Burst: return Mathf.Clamp(14 * m, .15f, 1.6f);
                default: return Mathf.Clamp(8 * m, .2f, 1.2f);                      // Jet
            }
        }

        public static Rect Place(Mark kind, int look) { return new Rect(look / (float)Looks, (int)kind / (float)Kinds, 1f / Looks, 1f / Kinds); }

        /// <summary>A weaker mark on the same spot adds nothing: at distance d from a mark of size old, is a new one of size next hidden?</summary>
        public static bool Hidden(Mark was, float old, Mark kind, float next, float d) { return was == kind && next <= old * 1.05f && d < .2f * old; }
    }
}
