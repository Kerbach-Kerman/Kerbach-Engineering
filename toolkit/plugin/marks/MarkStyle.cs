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

        /// <summary>m between collision shape and skin: a designed ship's few collision shapes only roughly follow her.</summary>
        public const float FarShip = 6;
        /// <summary>Surfaces of a ship that lie on others: a mark on a painted stripe would be cut to the stripe.</summary>
        public static bool Over(string skin) { return skin == "Ship_mark" || skin == "Ship_wire"; }

        public static Rect Place(Mark kind, int look) { return new Rect(look / (float)Looks, (int)kind / (float)Kinds, 1f / Looks, 1f / Kinds); }

        public const int Top = 12; public const float Step = .0012f;                // layers, m from one to the next

        /// <summary>The paint also hides what lies behind it, so two marks at the same height cut each other into splinters. Each mark therefore lies one layer above every older one that it touches. at: in m, oldest first.</summary>
        public static int[] Layers(Vector3[] at, float[] size)
        {
            var on = new int[at.Length];
            for (int i = 1; i < on.Length; i++) for (int k = 0; k < i; k++) if (on[k] >= on[i] && Touch(at[i], size[i], at[k], size[k])) on[i] = on[k] + 1;
            return on;
        }

        // corner to corner at worst
        static bool Touch(Vector3 a, float p, Vector3 b, float q) { float r = .71f * (p + q); return (a - b).sqrMagnitude < r * r; }

        /// <summary>Which mark goes when the newest would lie higher than Top: the smallest of the pile under it. -1: none has to.</summary>
        public static int Spare(Vector3[] at, float[] size)
        {
            int[] on = Layers(at, size); int i = on.Length - 1; if (i < 0 || on[i] <= Top) return -1; int least = -1;
            while (on[i] > 0) { int k = 0; while (on[k] != on[i] - 1 || k >= i || !Touch(at[i], size[i], at[k], size[k])) k++; i = k; if (least < 0 || size[i] < size[least]) least = i; }
            return least;
        }

        /// <summary>A weaker mark on the same spot adds nothing: at distance d from a mark of size old, is a new one of size next hidden?</summary>
        public static bool Hidden(Mark was, float old, Mark kind, float next, float d) { return was == kind && next <= old * 1.05f && d < .2f * old; }
    }
}
