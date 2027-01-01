// What kind of part something is, and which era and country it belongs to, read from the fixed words in its tags (toolkit/strategy_tags.py).
// The parts tab, the gun mount window (../guns) and the engine window (../engines) all sort with this and draw their buttons with Choices.cs, so a new type of part belongs here once.
// Nothing in here needs KSP, so tests/CatalogTests.cs can sort the real parts without the game.
using System;
using System.Collections.Generic;

namespace KerbachEngineering
{
    /// <summary>One button: the word in the tags and what the button says.</summary>
    public class Choice
    {
        public readonly string word, title;
        public Choice(string word, string title) { this.word = word; this.title = title; }
    }

    /// <summary>Where a part belongs.</summary>
    public class Entry
    {
        public int era = -1, type;                  // places in Catalog.Eras and Catalog.Types; era -1: no era in its tags
        public List<int> countries = new List<int>();
        public bool lasting;                        // goes with any later aircraft too: procedural parts, ammo boxes, the empty gun mount
    }

    public static class Catalog
    {
        public const int All = -1;

        public static readonly Choice[] Eras = {
            new Choice("ke_ww1", "WWI"), new Choice("ke_interwar", "Interwar"), new Choice("ke_ww2early", "Early WWII"), new Choice("ke_ww2late", "Late WWII"), new Choice("ke_postwar", "Postwar") };
        public static readonly Choice[] Countries = {
            new Choice("ke_us", "USA"), new Choice("ke_uk", "Britain"), new Choice("ke_de", "Germany"), new Choice("ke_ussr", "USSR"), new Choice("ke_jp", "Japan"), new Choice("ke_it", "Italy"), new Choice("ke_fr", "France") };

        const int Cockpits = 0, Propellers = 1, Jets = 2, Airframe = 3, Guns = 4, Turrets = 5, Tank = 6, Bombs = 7, Ammo = 8, Radars = 9, Artillery = 10, Flak = 11, Ships = 12;
        // Bombs and rockets: torpedoes and missiles too. Short names, because the window's buttons are narrow.
        public static readonly string[] Types = {
            "Cockpits", "Propeller engines", "Jets and rockets", "Airframe and gear", "Aircraft guns", "Turrets and mounts", "Tank guns", "Bombs and rockets", "Ammo", "Radars", "Artillery", "Anti-aircraft guns", "Ships" };

        /// <summary>The types that have any part at all. The others get no button, so a type can wait here for its first part.</summary>
        public static bool[] Used(IEnumerable<Entry> entries)
        {
            var used = new bool[Types.Length];
            foreach (Entry entry in entries) used[entry.type] = true;
            return used;
        }

        /// <summary>name and tags as in the part's .cfg; KSP writes a dot for each _ in a name, so only the front of it counts.</summary>
        public static Entry Sort(string name, string tags)
        {
            var words = new HashSet<string>((tags ?? "").Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            var entry = new Entry { type = Type(name ?? "", words) };
            entry.era = Array.FindIndex(Eras, e => words.Contains(e.word));
            for (int i = 0; i < Countries.Length; i++) if (words.Contains(Countries[i].word)) entry.countries.Add(i);
            entry.lasting = entry.countries.Count == 0 || entry.type == Ammo;
            return entry;
        }

        static int Type(string name, HashSet<string> words)
        {
            if (words.Contains("ke_cockpit")) return Cockpits;
            if (words.Contains("ke_ship")) return Ships;
            if (words.Contains("ke_engine")) return words.Contains("jet") || words.Contains("rocket") ? Jets : Propellers;
            if (words.Contains("ke_artillery")) return Artillery;       // these two stand beside ke_gun or ke_turret
            if (words.Contains("ke_antiair")) return Flak;
            if (words.Contains("ke_turret")) return Turrets;
            if (words.Contains("ke_gun")) return name.StartsWith("kerbachTank") ? Tank : Guns;
            if (words.Contains("ke_ammo")) return Ammo;
            if (words.Contains("ke_radar") || name.StartsWith("kerbachRadar")) return Radars;       // an aerial that only goes with a radar has no role word
            if (words.Contains("ke_bomb") || words.Contains("ke_rocket") || words.Contains("ke_torpedo") || words.Contains("ke_missile")) return Bombs;
            return Airframe;
        }

        /// <summary>Whether a part shows with these choices; All leaves one open. older: parts of earlier eras too.
        /// Parts of no one country show for every country, and lasting parts in every era from their own on.</summary>
        public static bool Fits(Entry entry, int era, int type, int country, bool older)
        {
            if (type != All && entry.type != type) return false;
            if (country != All && entry.countries.Count > 0 && !entry.countries.Contains(country)) return false;
            return era == All || entry.era < 0 || entry.era == era || (older || entry.lasting) && entry.era < era;
        }
    }
}
