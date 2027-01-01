// The window's view of all kinds of ship: carriers come through unchanged, every kind can be chosen and gives a whole design, and a look at another kind loses nothing.
using System; using System.Collections.Generic; using System.Linq; using KerbachEngineering.Design;
namespace UnityEngine { static class Time { public static float realtimeSinceStartup; } }
namespace KerbachEngineering.Design { class TryKind : ShipKind { class P : ShipPlan { public override ShipModel Model() { return null; } } class Fam : DesignFamily { public override string Header { get { return ""; } } public override string FirstTab { get { return "real"; } } public override string Name(string d) { return "Try"; } public override string Get(string d, string k) { return d; } public override string Set(string d, string k, string v) { return "kind:try x:" + v; } public override List<DesignTab> Tabs(string d) { return new List<DesignTab> { new DesignTab { id = "real", title = "Real" } }; } public override Sketch Draw(string d) { return null; } public override List<Dial> Figures(string d) { return new List<Dial>(); } public override string Note(string d) { return ""; } public override string Warning(string d) { return null; } }
    readonly Fam f = new Fam(); public override string Key { get { return "try"; } } public override string Title { get { return "Try"; } } public override int Place { get { return 99; } } public override DesignFamily Family { get { return f; } } public override string First { get { return "kind:try x:1"; } } public override ShipPlan Plan(string d) { return new P { line = d }; } } }
static class KindTests
{
    static bool bad; static void Check(bool good, string what) { if (!good) bad = true; Console.WriteLine((good ? "ok     " : "WRONG  ") + what); }
    static string Rows(List<DesignTab> t) { return string.Join("\n", t.SelectMany(x => x.rows.Select(r => x.id + r.key + r.title + r.text + r.below + (r.options == null ? "" : string.Join(",", r.options.Select(o => o.value + o.title + o.hint).ToArray())))).ToArray()); }
    static int Main()
    {
        var all = ShipKinds.One; var old = ShipFamily.One; int same = 0; string first = ShipKind.All[0].First;
        Check(ShipKind.All[0] is CarrierKind && ShipKind.All.Select(k => k.Key).Distinct().Count() == ShipKind.All.Count, "kinds: " + string.Join(", ", ShipKind.All.Select(k => k.Title).ToArray()) + "; each has its own key");
        foreach (var s in ShipDesign.Ships)
        {
            string d = ShipDesign.Parse(s.set).ToString(); var a = all.Tabs(d); if (a[0].rows[0].key != "kind") Check(false, "no choice of a kind"); a[0].rows.RemoveAt(0); foreach (var t in a) foreach (var r in t.rows) if (r.key == "weapon") r.key = "kind";
            if (Rows(a) != Rows(old.Tabs(d)) || all.Name(d) != s.title || ShipKind.Of(d).Plan(d).line != d || all.Set(d, "lwl", "222") != old.Set(d, "lwl", "222")) Check(false, s.title + " looks different through the common window"); else same++;
        }
        Check(same == ShipDesign.Ships.Length, same + " carriers: same rows, names, changes and saved lines as without other kinds");
        foreach (ShipKind k in ShipKind.All)
        {
            if (k.Key == "") continue; string mine = all.Set(first, "lwl", "211"), to = all.Set(mine, "kind", "of:" + k.Key), back = all.Set(to, "kind", "of:"), again = all.Set(back, "kind", "of:" + k.Key);
            Check(ShipKind.Of(to) == k && back == mine && again == to && all.Get(to, "kind") == "of:" + k.Key && k.Plan(to).line == to && k.Family.FirstTab == "real" && all.Tabs(to)[0].id == "real", k.Title + ": chosen, left and chosen again, nothing lost");
            Check(to.IndexOfAny(new[] { '=', '{', '}' }) < 0, k.Title + ": nothing in the saved line that breaks a craft file");
        }
        Check(all.Get(first, "weapon") == old.Get(first, "kind") && ShipKind.Of("kind:future a:1") == null && ShipKind.Of(null) != null && ShipKind.Of("") != null, "the carrier's choice of a weapon still works; an unknown kind is noticed");
        return bad ? 1 : 0;
    }
}
