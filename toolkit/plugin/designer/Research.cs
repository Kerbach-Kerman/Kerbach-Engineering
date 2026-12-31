// Whether a part, or an option of a designer window, can be had yet. One rule for the engine, gun and turret windows.
// It asks the parts list's own filters, so career research and a strategy mod's rules count for an option's hidden part (kerbachOption_*) as for every part.
using KSP.UI.Screens;

namespace KerbachEngineering
{
    public static class Research
    {
        /// <summary>Kerbals of Iron's filters start like this. Its campaigns can run in a sandbox save, so its rules count there too.</summary>
        public const string Campaign = "KerbalsOfIron";
        const string Ours = "Kerbach";                          // our plugins' filters only tidy the parts list: they hide what belongs in a window, and lock nothing

        /// <summary>Why the part can't be had yet, or null. A part that isn't installed blocks nothing.</summary>
        public static string Blocked(string name) { return Blocked(PartLoader.getPartInfoByName(name.Replace('_', '.'))); }

        public static string Blocked(AvailablePart part)
        {
            EditorPartList list = EditorPartList.Instance;
            return list == null ? null : Reason(part, list.ExcludeFilters, list.GreyoutFilters, HighLogic.CurrentGame != null && HighLogic.CurrentGame.Mode == Game.Modes.SANDBOX);
        }

        /// <summary>The rule itself, without the game, for ../designer/tests/ResearchTests.cs.</summary>
        public static string Reason(AvailablePart part, EditorPartListFilterList<AvailablePart> hiding, EditorPartListFilterList<AvailablePart> greying, bool sandbox)
        {
            if (part == null) return null;
            foreach (EditorPartListFilter<AvailablePart> rule in hiding) if (Counts(rule.ID, sandbox) && !rule.FilterCriteria(part)) return "Not available yet";
            foreach (EditorPartListFilter<AvailablePart> rule in greying) if (Counts(rule.ID, sandbox) && !rule.FilterCriteria(part)) return string.IsNullOrEmpty(rule.criteriaFailMessage) ? "Not available yet" : rule.criteriaFailMessage;
            return null;
        }

        // rootPartsOnly: in an empty hangar KSP greys out every part that can't come first
        static bool Counts(string id, bool sandbox)
        {
            id = id ?? "";
            if (id.StartsWith(Campaign)) return true;
            return !sandbox && id != "rootPartsOnly" && !id.StartsWith(Ours);
        }
    }
}
