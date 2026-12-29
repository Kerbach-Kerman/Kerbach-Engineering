// A window that chooses among finished parts: rows of buttons narrow the list, a click takes one. Knows nothing about engines, so any family of parts can use it:
// give it the rows, the words and what a click does (../engines/EngineWindow.cs is the first). "Small" folds it to one line.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>One line of the list.</summary>
    public class PartChoice
    {
        public string name, title, about, figures, blocked;     // blocked: why it can't be had now, or null
        public Entry entry = new Entry();
        public int[] kinds = new int[0];                        // its place in each of the chooser's own rows; -1: in none
        public float strength;                                  // for sorting
        public int picture = -1;                                // on the chooser's sheet
        public AvailablePart part;
        public string design;                                   // one of the player's own designs, or null
    }

    /// <summary>One look of the part that is there now.</summary>
    public struct PartLook { public string name, title; }

    /// <summary>A row of buttons of the family's own, between era and country.</summary>
    public class ChoiceRow
    {
        public string all;
        public string[] titles;
        public int across = 8;
        public int chosen = Catalog.All;
    }

    public class PartChooser
    {
        const float Wide = 600, Pad = 12, Inner = Wide - 2 * Pad, High = 790, Row = 80, PictureWide = 114, PictureHigh = 76;

        // the family's own
        public string header, one, many, sheet, nothing, empty, hint, extra;
        public int sheetAcross = 8, sheetDown = 6;
        public float tileHigh = 1f / 6;                         // of the sheet
        public ChoiceRow[] rows = new ChoiceRow[0];
        public Func<string> now;                                // the part that is there, or null
        public Func<List<PartLook>> looks;
        public Func<string> look;
        public Action<string> setLook;
        public Func<bool> getExtra; public Action<bool> setExtra;      // a switch at the bottom
        public Action own;                                      // opens the family's designer window; null: it has none
        public Func<bool> ready;                                // false: nothing to choose for

        public List<PartChoice> choices = new List<PartChoice>();
        public PartChoice wanted;                               // clicked; the family takes it in its next Update, outside the drawing
        public bool design;                                     // "Design your own" was clicked; taken like wanted
        public string message = "";
        public bool open, small;
        public int era = Catalog.All, country = Catalog.All;
        public bool older;
        public string typed = "";                               // the search

        readonly int id;
        readonly string inputLock;
        Rect window = new Rect(140, 80, Wide, High);
        Vector2 put, scroll;
        Texture2D sheetPicture;

        public PartChooser(int id, string inputLock) { this.id = id; this.inputLock = inputLock; }

        public Rect Place { get { return window; } set { window.position = value.position; } }
        public void Open() { PartsList.Beside(id, ref window, ref put); open = true; message = ""; }
        public void Close() { open = false; wanted = null; design = false; InputLockManager.RemoveControlLock(inputLock); if (GUIUtility.keyboardControl != 0) GUIUtility.keyboardControl = 0; }

        /// <summary>The choices stay from part to part, but never leave an empty list.</summary>
        public void Take(List<PartChoice> list) { choices = list; if (Shown().Count == 0) ShowAll(); }

        public void ShowAll() { era = country = Catalog.All; foreach (ChoiceRow row in rows) row.chosen = Catalog.All; typed = ""; scroll = Vector2.zero; }

        bool Narrowed { get { return typed != "" || era != Catalog.All || country != Catalog.All || rows.Any(r => r.chosen != Catalog.All); } }

        public List<PartChoice> Shown() { return choices.FindAll(c => Fits(c, era, country, -1, 0)); }

        // row, value: one of the family's rows with another choice than the present one; row -1: none
        bool Fits(PartChoice choice, int era, int country, int row, int value)
        {
            if (!Catalog.Fits(choice.entry, era, Catalog.All, country, older) || !Has(choice)) return false;
            for (int i = 0; i < rows.Length; i++)
            {
                int chosen = i == row ? value : rows[i].chosen;
                if (chosen != Catalog.All && choice.kinds[i] != chosen) return false;
            }
            return true;
        }

        // each word typed must begin a word of the title or of the line below it: "r-2" finds R-2800, not "air-cooled"
        bool Has(PartChoice choice)
        {
            if (typed == "") return true;
            string text = " " + choice.title + " " + choice.about;
            foreach (string word in typed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                if (text.IndexOf(" " + word, StringComparison.OrdinalIgnoreCase) < 0) return false;
            return true;
        }

        int Count(int era, int country, int row = -1, int value = 0) { return choices.Count(c => Fits(c, era, country, row, value)); }

        /// <summary>From OnGUI.</summary>
        public void Draw()
        {
            if (!open) return;
            GUI.skin = WindowStyle.Skin;
            window.height = !ready() ? 72 : small ? 104 : Mathf.Min(High, Screen.height - 60);
            Resize.Keep(id, ref window);
            window = GUI.Window(id, window, Window, "");
            // while the pointer is over the window, clicks and letters typed into the search must not reach the craft; undo still works
            if (Resize.Over(id, window)) InputLockManager.SetControlLock(GUIUtility.keyboardControl != 0 ? ControlTypes.ALLBUTCAMERAS : ControlTypes.ALLBUTCAMERAS & ~ControlTypes.EDITOR_UNDO_REDO, inputLock);
            else InputLockManager.RemoveControlLock(inputLock);
        }

        void Window(int windowId)
        {
            WindowStyle.Header(header);
            if (GUI.Button(new Rect(Wide - 32, 5, 24, 22), new GUIContent("X", "Close this window"))) { Close(); return; }
            if (!ready()) { GUI.Label(new Rect(Pad, 34, Inner, 25), nothing); GUI.DragWindow(); return; }
            if (GUI.Button(new Rect(Wide - 90, 5, 54, 22), new GUIContent(small ? "Full" : "Small", small ? "Show the whole list" : "Show one line only"))) { small = !small; return; }

            string there = now();
            PartChoice current = choices.Find(c => c.name == there);
            float y = 34;
            if (small)
            {
                if (GUI.Button(new Rect(Pad, y, 30, 25), "<")) Step(current, -1);
                if (GUI.Button(new Rect(Pad + 34, y, 30, 25), ">")) Step(current, 1);
                GUI.Label(new Rect(Pad + 74, y, Inner - 74, 25), current == null ? empty : "<b>" + current.title + "</b>");
                y += 32;
                GUI.Label(new Rect(Pad, y, Inner - (Narrowed ? 150 : 0), 25), message != "" ? Warning(message) : current == null ? "" : current.figures);
                if (Narrowed) GUI.Label(new Rect(Wide - Pad - 140, y, 140, 25), "Among " + Shown().Count + " of " + choices.Count);
                GUI.DragWindow(); return;
            }
            if (own != null)
            {
                GUI.Toggle(new Rect(Pad, y, 120, 25), true, "Ready-made", GUI.skin.button);
                if (GUI.Toggle(new Rect(Pad + 125, y, 140, 25), false, "Design your own", GUI.skin.button)) design = true;
                y += Choices.Step + 2;
            }
            GUI.Label(new Rect(Pad, y, Inner, 25), current == null ? empty : "<b>" + current.title + "</b>");
            y += Choices.Step;
            if (current != null)
            {
                List<PartLook> all = looks();
                float wide = (Inner - Choices.Gap * (Mathf.Max(6, all.Count) - 1)) / Mathf.Max(6, all.Count);
                for (int i = 0; i < all.Count; i++)
                {
                    bool down = look() == all[i].name;
                    if (GUI.Toggle(new Rect(Pad + i * (wide + Choices.Gap), y, wide, 25), down, all[i].title, GUI.skin.button) && !down) setLook(all[i].name);
                }
                if (all.Count > 0) y += Choices.Step;
            }
            y += 4;

            // the same choices as in the parts tab, and the family's own
            int count = Shown().Count;
            GUI.Label(new Rect(Pad, y, 170, 25), "<b>" + (era == Catalog.All ? "All eras" : Catalog.Eras[era].title) + "</b>: " + count + " " + (count == 1 ? one : many));
            bool before = older;
            older = GUI.Toggle(new Rect(Pad + 180, y, 290, 25), older, " Also show earlier eras");
            GUI.enabled = Narrowed;
            if (GUI.Button(new Rect(Wide - Pad - 80, y, 80, 25), "Show all")) { ShowAll(); GUIUtility.keyboardControl = 0; }
            GUI.enabled = true;
            y += Choices.Step;
            string wasTyped = typed;
            GUI.Label(new Rect(Pad, y, 50, 25), "Search");
            typed = GUI.TextField(new Rect(Pad + 52, y, Inner - 52, 25), typed, 40);
            y += Choices.Step;
            int wasEra = era, wasLand = country;
            bool changed = older != before || typed != wasTyped;
            era = Choices.Draw(Pad, ref y, Inner, "All eras", Choices.Titles(Catalog.Eras), null, 6, false, era, i => Count(i, country));
            for (int r = 0; r < rows.Length; r++)
            {
                ChoiceRow row = rows[r];
                int which = r, was = row.chosen;
                var used = new bool[row.titles.Length];
                foreach (PartChoice choice in choices) if (choice.kinds[r] >= 0) used[choice.kinds[r]] = true;
                if (Choices.Buttons(used.Length, used) <= 2) continue;
                row.chosen = Choices.Draw(Pad, ref y, Inner, row.all, new List<string>(row.titles), used, row.across, false, row.chosen, i => Count(era, country, which, i));
                changed |= row.chosen != was;
            }
            country = Choices.Draw(Pad, ref y, Inner, "All", Choices.Titles(Catalog.Countries), null, 8, false, country, i => Count(era, i));
            if (changed || era != wasEra || country != wasLand) scroll = Vector2.zero;
            y += 4;

            List<PartChoice> shown = Shown();
            float foot = extra == null ? 40 : 66;
            var frame = new Rect(Pad, y, Inner, window.height - y - foot);
            scroll = GUI.BeginScrollView(frame, scroll, new Rect(0, 0, Inner - 22, shown.Count * Row));
            for (int i = 0; i < shown.Count; i++) DrawChoice(shown[i], i * Row, Inner - 24, shown[i] == current);
            GUI.EndScrollView();
            if (shown.Count == 0) GUI.Label(new Rect(Pad, y, Inner, 25), "No " + one + " fits these choices.");
            GUI.Label(new Rect(Pad, window.height - foot + 6, Inner, 25), message != "" ? Warning(message) : hint);
            if (extra != null)
            {
                bool on = getExtra();
                if (GUI.Toggle(new Rect(Pad, window.height - 34, Inner - 20, 25), on, " " + extra) != on) setExtra(!on);
            }
            GUI.DragWindow();
        }

        void DrawChoice(PartChoice choice, float y, float width, bool there)
        {
            GUI.enabled = choice.blocked == null;
            if (GUI.Toggle(new Rect(0, y, width, Row - 4), there, "", WindowStyle.Row) && !there) wanted = choice;
            GUI.enabled = true;
            Color before = GUI.color;
            if (choice.blocked != null) GUI.color = new Color(1, 1, 1, .4f);
            if (sheetPicture == null && !string.IsNullOrEmpty(sheet)) sheetPicture = GameDatabase.Instance.GetTexture(sheet, false);
            if (sheetPicture != null && choice.picture >= 0)
                GUI.DrawTextureWithTexCoords(new Rect(4, y, PictureWide, PictureHigh), sheetPicture,
                    new Rect(choice.picture % sheetAcross / (float)sheetAcross, 1 - (choice.picture / sheetAcross + 1) * tileHigh, 1f / sheetAcross, tileHigh));
            if (there) GUI.contentColor = new Color(.12f, .13f, .11f);          // dark words on the yellow row
            float x = PictureWide + 14, w = width - x - 4;
            GUI.Label(new Rect(x, y + 3, w, 24), "<b>" + choice.title + "</b>");
            GUI.Label(new Rect(x, y + 25, w, 24), choice.blocked != null ? Warning(choice.blocked) : choice.about);
            GUI.Label(new Rect(x, y + 47, w, 24), choice.figures);
            GUI.color = before; GUI.contentColor = Color.white;
        }

        static string Warning(string text) { return "<color=#ff9955>" + text + "</color>"; }

        // the next one that can be had, among those that the choices show
        void Step(PartChoice current, int way)
        {
            List<PartChoice> shown = Shown();
            int count = shown.Count, at = current == null ? -1 : shown.IndexOf(current);
            if (at < 0 && way < 0) at = 0;
            for (int i = 1; i <= count; i++)
            {
                at = (at + way + count) % count;
                if (shown[at].blocked == null) { if (shown[at] != current) wanted = shown[at]; return; }
            }
        }
    }
}
