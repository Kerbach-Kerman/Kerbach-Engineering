// How the self-filling ammo box shares its room: every caliber by what its guns fire, or as the player set it in the box's window (AmmoWindow.cs).
// Shares are shares of the WEIGHT in the box. Nothing in here needs KSP, so tests/AmmoTests.cs can run it without the game.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KerbachEngineering
{
    /// <summary>One kind of ammunition that guns on the craft fire.</summary>
    public class AmmoNeed
    {
        public string name, title;
        public float kg;                                    // of one round
        public float rate, all;                             // rounds a second: of the guns that count for the usual shares, and of all of them. Guns with a drum need no box, so they only count in the second
        public double own;                                  // rounds in the guns and turrets themselves
        public List<string> guns = new List<string>();
    }

    public static class AmmoMix
    {
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        /// <summary>"name:share name:share", as the box saves it. "" = the usual shares.</summary>
        public static Dictionary<string, float> Read(string mix)
        {
            var all = new Dictionary<string, float>();
            foreach (string one in (mix ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int at = one.LastIndexOf(':'); float share;
                if (at > 0 && float.TryParse(one.Substring(at + 1), NumberStyles.Float, Plain, out share) && share >= 0 && share <= 1000) all[one.Substring(0, at)] = share;
            }
            return all;
        }

        static string Write(Dictionary<string, float> all) { return string.Join(" ", all.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + ":" + p.Value.ToString("0.####", Plain)).ToArray()); }

        /// <summary>The usual shares: all guns fire equally long. All 0 when only guns with drums are there.</summary>
        static float[] Usual(List<AmmoNeed> needs) { return Whole(needs.Select(n => n.rate * n.kg).ToArray()); }

        static float[] Whole(float[] parts) { float sum = parts.Sum(); return sum <= 0 ? parts : parts.Select(p => p / sum).ToArray(); }

        /// <summary>The share of each, together 1. A caliber that is new on the craft gets its usual share, and the others make room; one that is gone for a while keeps its own in the text.</summary>
        public static float[] Shares(List<AmmoNeed> needs, string mix)
        {
            float[] usual = Usual(needs); Dictionary<string, float> set = Read(mix);
            if (!needs.Any(n => set.ContainsKey(n.name))) return usual;
            float known = needs.Where(n => set.ContainsKey(n.name)).Sum(n => set[n.name]), rest = needs.Select((n, i) => set.ContainsKey(n.name) ? 0 : usual[i]).Sum();
            // known : rest as (1 - rest) : rest. With nothing in the known ones, the new ones get it all
            float more = known <= 0 || rest >= .9999f ? 1 : known / (1 - rest);
            float[] all = needs.Select((n, i) => set.ContainsKey(n.name) ? set[n.name] : usual[i] * more).ToArray();
            if (all.Sum() > 0) return Whole(all);
            return usual.Sum() > 0 ? usual : Whole(needs.Select(n => n.all * n.kg).ToArray());
        }

        /// <summary>Rounds of each. In the usual shares every caliber gets one at least.</summary>
        public static int[] Rounds(List<AmmoNeed> needs, string mix, float load)
        {
            float[] shares = Shares(needs, mix); bool own = needs.Any(n => Read(mix).ContainsKey(n.name));
            int[] all = needs.Select((n, i) => shares[i] <= 0 ? 0 : Math.Max(own ? 0 : 1, (int)Math.Floor(load * shares[i] / n.kg + .001f))).ToArray();
            if (own && all.Length > 0 && all.All(r => r == 0)) all[Array.IndexOf(shares, shares.Max())] = 1;       // a shell that weighs more than the box should hold
            return all;
        }

        /// <summary>One share moved to a value from 0 to 1. The others give or take in proportion, but for those that are held.</summary>
        public static string Set(List<AmmoNeed> needs, string mix, ICollection<string> held, string name, float share)
        {
            float[] now = Shares(needs, mix); int at = needs.FindIndex(n => n.name == name); if (at < 0) return mix;
            List<int> free = Enumerable.Range(0, needs.Count).Where(i => i != at && !held.Contains(needs[i].name)).ToList();
            float fixedOnes = Enumerable.Range(0, needs.Count).Where(i => i != at && !free.Contains(i)).Sum(i => now[i]), room = Math.Max(0, 1 - fixedOnes);
            share = free.Count == 0 ? room : Math.Max(0, Math.Min(room, share));
            float had = free.Sum(i => now[i]), left = room - share;
            float[] by = had > .0001f ? now : needs.Select(n => (n.rate > 0 ? n.rate : n.all) * n.kg).ToArray(); float sum = free.Sum(i => by[i]);
            foreach (int i in free) now[i] = sum > 0 ? left * by[i] / sum : left / free.Count;
            now[at] = share;
            Dictionary<string, float> all = Read(mix);
            for (int i = 0; i < needs.Count; i++) all[needs[i].name] = now[i];
            return Write(all);
        }

        /// <summary>The usual shares written down, to start a mix of one's own from.</summary>
        public static string Start(List<AmmoNeed> needs)
        {
            float[] shares = Usual(needs); if (shares.Sum() <= 0) shares = Whole(needs.Select(n => n.all * n.kg).ToArray());
            var all = new Dictionary<string, float>(); for (int i = 0; i < needs.Count; i++) all[needs[i].name] = shares[i];
            return Write(all);
        }
    }
}
