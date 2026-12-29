// The Kerbach Engineering section of the editor's part list, with a button for each era, and one tab with everything among the stock tabs.
// While one of them is open, a small window beside the list (FilterWindow.cs) narrows it by type and country.
// The parts also stay in their usual tabs. Without this plugin only the section and the tab are missing. Build: build.sh.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using KSP.UI.Screens;
using RUI.Icons.Selectable;
using UnityEngine;

[assembly: AssemblyTitle("KerbachPartsTab")]
[assembly: AssemblyVersion("1.1.0.0")]

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachPartsTab : MonoBehaviour
    {
        const string Manufacturer = "Kerbach Engineering";                  // as in every part's .cfg
        const string Pictures = "KerbachEngineering/Agencies/";
        const string FilterByFunction = "#autoLOC_453547";                  // the stock group of tabs
        static readonly string[] EraPictures = { "era_ww1", "era_interwar", "era_ww2early", "era_ww2late", "era_postwar" };     // in the order of Catalog.Eras

        static Dictionary<string, Entry> entries;                           // our parts by name; the same until the game is restarted
        public static bool[] UsedTypes { get; private set; }                // types without any part yet get no button
        readonly List<PartCategorizer.Category> buttons = new List<PartCategorizer.Category>();     // the five eras, then the tab with everything

        void Awake() { GameEvents.onGUIEditorToolbarReady.Add(Begin); }

        void OnDestroy()
        {
            GameEvents.onGUIEditorToolbarReady.Remove(Begin);
            FilterWindow.Hide();
        }

        void Begin() { StartCoroutine(AddButtons()); }

        IEnumerator AddButtons()
        {
            // BDArmory adds its tab after three frames; coming later puts ours below it.
            for (int i = 0; i < 5; i++) yield return null;
            if (buttons.Count > 0) yield break;
            if (entries == null) ReadParts();

            PartCategorizer.Category section = PartCategorizer.AddCustomFilter(Manufacturer, Manufacturer, Picture("kerbach_tab"), new Color(.35f, .55f, .85f));
            for (int i = 0; i < Catalog.Eras.Length; i++)
            {
                int era = i;
                buttons.Add(PartCategorizer.AddCustomSubcategoryFilter(section, Catalog.Eras[i].title, Catalog.Eras[i].title, Picture(EraPictures[i]), p => Shown(p, era)));
            }

            PartCategorizer.Category tabs = PartCategorizer.Instance.filters.Find(f => f.button.categorydisplayName == FilterByFunction);
            if (tabs == null) Debug.LogWarning("[KerbachPartsTab] the stock part tabs were not found, so the tab with all Kerbach Engineering parts is missing");
            else buttons.Add(PartCategorizer.AddCustomSubcategoryFilter(tabs, Manufacturer, Manufacturer, Picture("kerbach_tab"), p => Shown(p, FilterWindow.Era)));
        }

        static void ReadParts()
        {
            entries = new Dictionary<string, Entry>();
            foreach (AvailablePart part in PartLoader.LoadedPartsList)
                if (part != null && part.manufacturer == Manufacturer) entries[part.name] = Catalog.Sort(part.name, part.tags);
            UsedTypes = Catalog.Used(entries.Values);
            Debug.Log("[KerbachPartsTab] " + entries.Count + " parts sorted by era");
        }

        static Icon Picture(string name)
        {
            Texture2D picture = GameDatabase.Instance.GetTexture(Pictures + name, false);
            if (picture == null) Debug.LogWarning("[KerbachPartsTab] " + Pictures + name + " is missing");
            return new Icon("Kerbach_" + name, picture, picture, false);
        }

        static bool Shown(AvailablePart part, int era)
        {
            Entry entry;
            return part != null && entries.TryGetValue(part.name, out entry) && Catalog.Fits(entry, era, FilterWindow.Type, FilterWindow.Country, FilterWindow.Older);
        }

        /// <summary>Our parts that the game would list now: without those that research, the tank gun mount or another mod keeps out.</summary>
        public static List<Entry> Available()
        {
            var found = new List<Entry>();
            Entry entry;
            foreach (AvailablePart part in EditorPartList.Instance.ExcludeFilters.GetFilteredList(PartLoader.LoadedPartsList))
                if (part != null && entries.TryGetValue(part.name, out entry)) found.Add(entry);
            return found;
        }

        void Update()
        {
            EditorPartList list = EditorPartList.Instance;
            if (buttons.Count == 0 || list == null || EditorLogic.fetch == null) return;
            int open = -1;
            if (EditorLogic.fetch.editorScreen == EditorScreen.Parts)
                foreach (EditorPartListFilter<AvailablePart> filter in list.CategorizerFilters)
                {
                    int at = buttons.FindIndex(b => b.exclusionFilter == filter);
                    if (at >= 0) open = at;
                }
            if (open < 0) FilterWindow.Hide();
            else FilterWindow.Show(open < Catalog.Eras.Length ? open : Catalog.All, open >= Catalog.Eras.Length);
            FilterWindow.Update();
        }

        void OnGUI() { FilterWindow.Draw(); }
    }
}
