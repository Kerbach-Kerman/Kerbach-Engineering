// Gives the mod a tab of its own in the editor's part list, beside the stock ones and BDArmory's, showing every part made by Kerbach Engineering.
// The parts also stay in their usual tabs. Build: see the toolkit README. Without this plugin only the tab is missing.
using System.Collections;
using System.Reflection;
using KSP.UI.Screens;
using RUI.Icons.Selectable;
using UnityEngine;

[assembly: AssemblyTitle("KerbachPartsTab")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachPartsTab : MonoBehaviour
    {
        const string Manufacturer = "Kerbach Engineering";                  // as in every part's .cfg
        const string IconUrl = "KerbachEngineering/Agencies/kerbach_tab";
        const string FilterByFunction = "#autoLOC_453547";                  // the stock group of tabs

        void Awake() { GameEvents.onGUIEditorToolbarReady.Add(Begin); }

        void OnDestroy() { GameEvents.onGUIEditorToolbarReady.Remove(Begin); }

        void Begin() { StartCoroutine(AddTab()); }

        IEnumerator AddTab()
        {
            // BDArmory adds its tab after three frames; coming later puts ours below it.
            for (int i = 0; i < 5; i++) yield return null;

            PartCategorizer.Category tabs = PartCategorizer.Instance.filters.Find(f => f.button.categorydisplayName == FilterByFunction);
            if (tabs == null)
            {
                Debug.LogWarning("[KerbachPartsTab] the stock part tabs were not found, so the Kerbach Engineering tab is missing");
                yield break;
            }
            if (tabs.subcategories.Exists(c => c.button.categoryName == Manufacturer)) yield break;

            Texture2D picture = GameDatabase.Instance.GetTexture(IconUrl, false);
            if (picture == null) Debug.LogWarning("[KerbachPartsTab] " + IconUrl + " is missing");
            Icon icon = new Icon("KerbachEngineering", picture, picture, false);
            PartCategorizer.AddCustomSubcategoryFilter(tabs, Manufacturer, Manufacturer, icon, p => p.manufacturer == Manufacturer);
        }
    }
}
