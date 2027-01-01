// The kinds of ship behind the one part and the one window. A saved design that begins with "kind:sub" belongs to the kind of that key; one without a kind is a carrier.
// To add a kind: a class that inherits ShipKind, one that inherits ShipPlan, and (../shippart/ShipAfloat.cs) one for the ship at sea. They are found by themselves; nothing here is changed. No calls into the game.
using System;
using System.Collections.Generic;
using System.Linq;

namespace KerbachEngineering.Design
{
    public abstract class ShipKind
    {
        /// <summary>After "kind:" in a saved design, never changed once released. "" only for carriers.</summary>
        public abstract string Key { get; }
        public abstract string Title { get; }                   // on the button: "Submarine"
        public virtual int Place { get { return 9; } }          // of the button among the others
        /// <summary>The window's tabs, drawing and figures. Its first tab is called "real". It gets and gives whole lines, kind and all.</summary>
        public abstract DesignFamily Family { get; }
        public abstract string First { get; }                   // the design a player begins with
        public abstract ShipPlan Plan(string design);
        /// <summary>The player's own presets of this kind, and the saved aircraft, for a window that lists them.</summary>
        public virtual void Lists(Func<List<KeyValuePair<string, string>>> own, Func<List<Plane>> craft) { }

        static List<ShipKind> all;
        public static List<ShipKind> All { get { return all ?? (all = typeof(ShipKind).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(ShipKind)) && !t.IsAbstract).Select(t => (ShipKind)Activator.CreateInstance(t)).OrderBy(k => k.Place).ToList()); } }
        public static string KeyOf(string design) { if (design == null || !design.StartsWith("kind:", StringComparison.Ordinal)) return ""; int end = design.IndexOf(' '); return end < 0 ? design.Substring(5) : design.Substring(5, end - 5); }
        /// <summary>The kind of a saved design; null if this version of the mod doesn't know it, for example a craft from a newer one.</summary>
        public static ShipKind Of(string design) { string key = KeyOf(design); return All.FirstOrDefault(k => k.Key == key); }
    }

    public class CarrierKind : ShipKind
    {
        public override string Key { get { return ""; } }
        public override string Title { get { return "Aircraft carrier"; } }
        public override int Place { get { return 0; } }
        public override DesignFamily Family { get { return ShipFamily.One; } }
        public override string First { get { return ShipDesign.Of("Essex").ToString(); } }
        public override ShipPlan Plan(string design) { return new CarrierPlan(design); }
        public override void Lists(Func<List<KeyValuePair<string, string>>> own, Func<List<Plane>> craft) { ShipFamily.One.Own = own; ShipFamily.One.Hangared = craft; }
    }

    /// <summary>What the window sees: hands every question on to the kind of the design in hand, and adds the choice of a kind to the first tab.</summary>
    public class ShipKinds : DesignFamily
    {
        public static readonly ShipKinds One = new ShipKinds();
        ShipKind now; readonly Dictionary<string, string> before = new Dictionary<string, string>();      // the last design of each kind, so that a look at another kind loses nothing
        ShipKind Of(string design) { return now = ShipKind.Of(design) ?? ShipKind.All[0]; }
        DesignFamily Now { get { return (now ?? ShipKind.All[0]).Family; } }

        public override string Header { get { return "SHIP DESIGNER"; } }
        public override string FirstTab { get { return "real"; } }
        public override string Name(string design) { return Of(design).Family.Name(design); }
        public override string Get(string design, string key) { return key == "kind" && Kinds ? "of:" + Of(design).Key : Of(design).Family.Get(design, Own(key)); }
        public override string Set(string design, string key, string value)
        {
            ShipKind was = Of(design); if (key != "kind" || !Kinds || !value.StartsWith("of:", StringComparison.Ordinal)) return was.Family.Set(design, Own(key), value);
            ShipKind to = ShipKind.All.FirstOrDefault(k => "of:" + k.Key == value); if (to == null || to == was) return design;
            before[was.Key] = design; now = to; string last; return before.TryGetValue(to.Key, out last) ? last : to.First;
        }
        static bool Kinds { get { return ShipKind.All.Count > 1; } }
        // carriers call the weapon of their damage test "kind" as well
        static string Own(string key) { return key == "weapon" ? "kind" : key; }
        public override List<DesignTab> Tabs(string design)
        {
            List<DesignTab> tabs = Of(design).Family.Tabs(design); if (!Kinds) return tabs; foreach (DesignTab t in tabs) foreach (Row r in t.rows) if (r.key == "kind") r.key = "weapon";
            tabs[0].rows.Insert(0, new Row { key = "kind", title = "Kind of ship", options = ShipKind.All.Select(k => new Option("of:" + k.Key, k.Title)).ToList() }); return tabs;
        }
        public override Sketch Draw(string design) { return Of(design).Family.Draw(design); }
        public override List<Dial> Figures(string design) { return Of(design).Family.Figures(design); }
        public override string Note(string design) { return Of(design).Family.Note(design); }
        public override string Warning(string design) { return Of(design).Family.Warning(design); }
        public override List<RoomBar> Bars(string design) { return Of(design).Family.Bars(design); }
        public override List<Trouble> Troubles(string design) { return Of(design).Family.Troubles(design); }
        public override string Lit(string design, string tab) { return Of(design).Family.Lit(design, tab); }
        public override int Seen { get { return Now.Seen; } }
        public override void Show(string tab) { Now.Show(tab); }
        public override float High { get { return Now.High; } }
        public override float NameWide { get { return Now.NameWide; } }
        public override float SlideWide { get { return Now.SlideWide; } }
    }
}
