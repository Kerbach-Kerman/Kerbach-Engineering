// The rows of buttons that choose an era, a type or a country, the same in the parts tab's filter and in the gun mount window.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KerbachEngineering
{
    internal static class Choices
    {
        public const float Line = 25, Step = 28, Gap = 4;

        public static List<string> Titles(Choice[] choices)
        {
            var titles = new List<string>();
            foreach (Choice choice in choices) titles.Add(choice.title);
            return titles;
        }

        public static int Rows(int count, int across) { return (count + across - 1) / across; }

        /// <summary>How many buttons Draw makes: one for all, and one for each title that is used.</summary>
        public static int Buttons(int titles, bool[] used)
        {
            int count = 1;
            for (int i = 0; i < titles; i++) if (used == null || used[i]) count++;
            return count;
        }

        /// <summary>Rows of buttons, the first for all; the ones that would show nothing are grey. Returns the choice and moves y below the rows.
        /// used: titles without a true get no button; null: all have one. numbers: write how many there are on each button.</summary>
        public static int Draw(float x, ref float y, float inner, string all, List<string> titles, bool[] used, int across, bool numbers, int chosen, Func<int, int> count)
        {
            float width = (inner - Gap * (across - 1)) / across;
            int before = chosen, place = 0;
            for (int i = Catalog.All; i < titles.Count; i++)
            {
                if (i != Catalog.All && used != null && !used[i]) continue;
                int number = i == Catalog.All ? 0 : count(i);
                var button = new Rect(x + place % across * (width + Gap), y + place / across * Step, width, Line);
                GUI.enabled = i == Catalog.All || i == before || number > 0;
                string text = i == Catalog.All ? all : numbers ? titles[i] + " (" + number + ")" : titles[i];
                if (GUI.Toggle(button, i == before, text, GUI.skin.button) && i != before) chosen = i;
                place++;
            }
            GUI.enabled = true;
            y += Rows(place, across) * Step;
            return chosen;
        }
    }
}
