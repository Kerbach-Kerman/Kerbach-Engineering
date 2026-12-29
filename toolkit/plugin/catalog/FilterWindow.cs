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
        const float Wide = 396, Pad = 10, Inner = Wide - 2 * Pad, Line = Choices.Line, Step = Choices.Step;

        public static int Era = Catalog.All, Type = Catalog.All, Country = Catalog.All;      // Era: only in the tab with everything
        public static bool Older;

        static bool shown, small, moved, everything, refresh;
        static int section;                                 // the era button that is open, or All
        static List<Entry> parts = new List<Entry>();
        const int Id = 0x4B455054;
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
            Vector2 edge;
            if (PartsList.Edge(out edge)) window.position = edge;
        }

        /// <summary>From OnGUI.</summary>
        public static void Draw()
        {
            if (!shown) return;
            GUI.skin = WindowStyle.Skin;
            window.height = Height();
            Resize.Keep(Id, ref window);
            Rect before = window;
            window = GUI.Window(Id, window, Window, "");
            if ((window.position - before.position).magnitude > 1) moved = true;
            // while the pointer is over the window, clicks must not reach the craft behind it
            if (Resize.Over(Id, window)) InputLockManager.SetControlLock(ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, Lock);
            else InputLockManager.RemoveControlLock(Lock);
        }

        static float Height()
        {
            float top = 34 + Step + Pad;
            if (small) return top;
            return top + Step * (Choices.Rows(Choices.Buttons(Catalog.Types.Length, KerbachPartsTab.UsedTypes), 2) + Choices.Rows(Catalog.Countries.Length + 1, 4) + 1 + (everything ? Choices.Rows(Catalog.Eras.Length + 1, 3) : 0)) + 2 * Pad + (everything ? Pad : 0);
        }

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
                Era = Choose(ref y, "All eras", Choices.Titles(Catalog.Eras), null, 3, Era, i => Count(i, Type, Country));
                y += Pad;
            }
            Type = Choose(ref y, "All types", new List<string>(Catalog.Types), KerbachPartsTab.UsedTypes, 2, Type, i => Count(EraNow, i, Country));
            y += Pad;
            Country = Choose(ref y, "All", Choices.Titles(Catalog.Countries), null, 4, Country, i => Count(EraNow, Type, i));
            y += Pad;
            bool older = GUI.Toggle(new Rect(Pad, y, Inner, Line), Older, " Also show parts from earlier eras");
            if (older != Older) { Older = older; Changed(); }
            GUI.DragWindow();
        }

        static int Choose(ref float y, string all, List<string> titles, bool[] used, int across, int chosen, System.Func<int, int> count)
        {
            int now = Choices.Draw(Pad, ref y, Inner, all, titles, used, across, across == 2, chosen, count);
            if (now != chosen) Changed();
            return now;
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
