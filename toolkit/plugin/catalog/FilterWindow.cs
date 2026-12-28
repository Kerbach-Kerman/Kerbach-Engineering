// The small window beside the part list while Kerbach Engineering is open there: type, country, and era in the tab that holds every era.
// Its choices stay when another era is opened. "Small" folds it to one line.
using System.Collections.Generic;
using KSP.UI;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachEngineering
{
    public static class FilterWindow
    {
        const string Lock = "KerbachPartsFilter";
        const float Wide = 396, Pad = 10, Inner = Wide - 2 * Pad, Line = 25, Step = 28, Gap = 4;

        public static int Era = Catalog.All, Type = Catalog.All, Country = Catalog.All;      // Era: only in the tab with everything
        public static bool Older;

        static bool shown, small, moved, everything, refresh;
        static int section;                                 // the era button that is open, or All
        static List<Entry> parts = new List<Entry>();
        static Rect window = new Rect(300, 80, Wide, 100);

        static int EraNow { get { return everything ? Era : section; } }

        /// <summary>Every frame while one of our buttons is open. withEras: the tab with everything, which chooses the era in the window.</summary>
        public static void Show(int era, bool withEras)
        {
            if (shown && era == section && withEras == everything) return;
            if (!shown && !moved) Place();
            shown = true; section = era; everything = withEras;
            parts = KerbachPartsTab.Available();
        }

        public static void Hide()
        {
            if (!shown) return;
            shown = false;
            InputLockManager.RemoveControlLock(Lock);
        }

        // right of the part list, level with its top
        static void Place()
        {
            RectTransform list = EditorPartList.Instance.partListScrollRect == null ? null : EditorPartList.Instance.partListScrollRect.GetComponent<RectTransform>();
            if (list == null || UIMasterController.Instance == null) return;
            var corners = new Vector3[4];
            list.GetWorldCorners(corners);
            Vector3 corner = RectTransformUtility.WorldToScreenPoint(UIMasterController.Instance.uiCamera, corners[2]);
            window.x = corner.x / Scaled.Factor + 30; window.y = Screen.height - corner.y / Scaled.Factor;
        }

        /// <summary>From OnGUI.</summary>
        public static void Draw()
        {
            if (!shown) return;
            GUI.skin = WindowStyle.Skin;
            window.height = Height();
            window.x = Mathf.Clamp(window.x, 60 - Wide, Screen.width - 60); window.y = Mathf.Clamp(window.y, 0, Mathf.Max(0, Screen.height - 60));
            Rect before = window;
            window = GUI.Window(0x4B455054, window, Window, "");
            if ((window.position - before.position).magnitude > 1) moved = true;
            // while the pointer is over the window, clicks must not reach the craft behind it
            if (window.Contains(Event.current.mousePosition)) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static float Height()
        {
            float top = 34 + Step + Pad;
            if (small) return top;
            return top + Step * (Rows(Catalog.Types.Length + 1, 2) + Rows(Catalog.Countries.Length + 1, 4) + 1 + (everything ? Rows(Catalog.Eras.Length + 1, 3) : 0)) + 2 * Pad + (everything ? Pad : 0);
        }

        static int Rows(int count, int across) { return (count + across - 1) / across; }

        static void Window(int id)
        {
            WindowStyle.Header("Kerbach Engineering");
            if (GUI.Button(new Rect(Wide - Pad - 54, 5, 54, 22), small ? "Full" : "Small")) small = !small;
            float y = 34;
            int found = Count(EraNow, Type, Country);
            GUI.Label(new Rect(Pad, y, Inner - 90, Line), "<b>" + (EraNow == Catalog.All ? "All eras" : Catalog.Eras[EraNow].title) + "</b>: " + (found == 1 ? "1 part" : found + " parts"));
            bool narrowed = Type != Catalog.All || Country != Catalog.All || everything && Era != Catalog.All;
            GUI.enabled = narrowed;
            if (GUI.Button(new Rect(Wide - Pad - 80, y, 80, Line), "Show all")) { Type = Country = Catalog.All; if (everything) Era = Catalog.All; Changed(); }
            GUI.enabled = true;
            y += Step;
            if (small) { GUI.DragWindow(); return; }

            if (everything)
            {
                var eras = new List<string>();
                foreach (Choice era in Catalog.Eras) eras.Add(era.title);
                Era = Choose(ref y, "All eras", eras, 3, Era, i => Count(i, Type, Country));
                y += Pad;
            }
            Type = Choose(ref y, "All types", new List<string>(Catalog.Types), 2, Type, i => Count(EraNow, i, Country));
            y += Pad;
            var countries = new List<string>();
            foreach (Choice country in Catalog.Countries) countries.Add(country.title);
            Country = Choose(ref y, "All", countries, 4, Country, i => Count(EraNow, Type, i));
            y += Pad;
            bool older = GUI.Toggle(new Rect(Pad, y, Inner, Line), Older, " Also show parts from earlier eras");
            if (older != Older) { Older = older; Changed(); }
            GUI.DragWindow();
        }

        // rows of buttons, the first for all; the ones that would show nothing are grey
        static int Choose(ref float y, string all, List<string> titles, int across, int chosen, System.Func<int, int> count)
        {
            float width = (Inner - Gap * (across - 1)) / across;
            int before = chosen;
            for (int i = Catalog.All; i < titles.Count; i++)
            {
                int place = i + 1, number = i == Catalog.All ? 0 : count(i);
                var button = new Rect(Pad + place % across * (width + Gap), y + place / across * Step, width, Line);
                GUI.enabled = i == Catalog.All || i == chosen || number > 0;
                string text = i == Catalog.All ? all : across == 2 ? titles[i] + " (" + number + ")" : titles[i];
                if (GUI.Toggle(button, i == before, text, GUI.skin.button) && i != before) chosen = i;
            }
            GUI.enabled = true;
            y += Rows(titles.Count + 1, across) * Step;
            if (chosen != before) Changed();
            return chosen;
        }

        /// <summary>Every frame: the list is drawn anew here, after the choice has been stored.</summary>
        public static void Update()
        {
            if (!refresh) return;
            refresh = false;
            if (shown && EditorPartList.Instance != null) EditorPartList.Instance.Refresh();
        }

        static void Changed() { refresh = true; }

        static int Count(int era, int type, int country)
        {
            int count = 0;
            foreach (Entry part in parts) if (Catalog.Fits(part, era, type, country, Older)) count++;
            return count;
        }
    }
}
