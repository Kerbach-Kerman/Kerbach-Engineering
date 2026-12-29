// The window that chooses an engine: ../designer/PartChooser.cs with the rows and words for engines.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering
{
    public static class EngineWindow
    {
        public static readonly string[] Layouts = { "Rotary", "Inline", "V", "H", "Radial", "Turboprop", "Centrifugal", "Axial", "Rocket" };
        static readonly int[] Cylinders = { 6, 8, 9, 12, 14, 18, 24 };
        static readonly CultureInfo Plain = CultureInfo.InvariantCulture;

        static Part target;
        static uint craftId;                                // the target's, to find it again after an undo, which makes every part anew
        static float looked = -1;

        public static readonly PartChooser Chooser = new PartChooser(0x4B45454E, "KerbachEngineWindow") {
            header = "Engines", one = "engine", many = "engines", sheet = "KerbachEngineering/Parts/kerbach_enginemenu", tileHigh = 170f / 1024,
            nothing = "Place an engine mount, or right-click an engine on your craft and press Choose engine.", empty = "Empty mount: choose an engine",
            hint = "Click an engine to put it here. Ctrl+Z brings the last one back.", extra = "Show every engine in the parts list too",
            rows = new[] { new ChoiceRow { all = "All types", titles = Layouts, across = 7 },
                new ChoiceRow { all = "Cylinders", titles = Cylinders.Select(c => c.ToString()).ToArray(), across = 8 } },
            ready = () => target != null, now = () => target.partInfo.name,
            looks = () => EngineRack.Looks(target), look = () => EngineRack.Look(target), setLook = name => EngineRack.SetLook(target, name),
            getExtra = () => EngineRack.Single, setExtra = on => EngineRack.Single = on };

        public static bool IsOpen { get { return Chooser.open; } }

        /// <summary>One line of the list, from what the part says about itself.</summary>
        public static PartChoice Describe(string name, string title, string tags, string layout, int cylinders, string cooling, float power, float thrust, float tonnes, float cost, int picture)
        {
            Entry entry = Catalog.Sort(name, tags);
            var about = new List<string>();
            if (entry.countries.Count > 0) about.Add(string.Join(", ", entry.countries.Select(c => Catalog.Countries[c].title).ToArray()));
            if (entry.era >= 0) about.Add(Catalog.Eras[entry.era].title);
            about.Add(cylinders > 0 ? layout + " " + cylinders : layout);
            if (cooling != "") about.Add(cooling);
            return new PartChoice { name = name, title = title, entry = entry, picture = picture, kinds = new[] { Array.IndexOf(Layouts, layout), Array.IndexOf(Cylinders, cylinders) },
                about = string.Join(" · ", about.ToArray()), strength = power > 0 ? power : thrust,
                figures = (power > 0 ? power.ToString("#,0", Plain) + " hp · " : "") + thrust.ToString("0.#", Plain) + " kN · " + tonnes.ToString("0.00", Plain) + " t · " + cost.ToString("#,0", Plain) + " funds" };
        }

        public static List<PartChoice> Sorted(List<PartChoice> engines) { return engines.OrderBy(e => e.strength).ThenBy(e => e.title).ToList(); }

        /// <summary>Opens the window for this mount or engine. Null: the one shown last, or the first on the craft.</summary>
        public static void Open(Part part)
        {
            Chooser.Open();
            if (part == null) Find(true); else Turn(part);
        }

        static void Turn(Part part)
        {
            target = part; craftId = part.craftID;
            Chooser.Take(EngineRack.Engines(EngineRack.On(part).family));       // again each time: another engine may have been unlocked
        }

        public static void Close() { Chooser.Close(); }

        public static void Forget() { target = null; craftId = 0; }

        // the target may be gone: deleted, or made anew by an undo
        static void Find(bool any)
        {
            if (target != null || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            Part first = null;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                if (EngineRack.On(part) == null) continue;
                if (part.craftID == craftId) { Turn(part); return; }
                if (first == null) first = part;
            }
            if (any && first != null) Turn(first);
        }

        /// <summary>Every frame.</summary>
        public static void Update()
        {
            if (!Chooser.open) return;
            if (Time.realtimeSinceStartup - looked > .5f) { looked = Time.realtimeSinceStartup; Find(false); }
            PartChoice engine = Chooser.wanted;
            Chooser.wanted = null;
            if (engine == null || target == null) return;
            string message;
            Part now = EngineRack.Exchange(target, engine, out message);
            Chooser.message = message;
            if (now != null) Turn(now);
        }

        /// <summary>From OnGUI.</summary>
        public static void Draw() { Chooser.Draw(); }
    }
}
