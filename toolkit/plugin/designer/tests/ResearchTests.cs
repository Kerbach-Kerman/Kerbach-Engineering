// Locks of the designer windows, with KSP's own filter class: which filters lock an option in career, in sandbox and in a Kerbals of Iron campaign.
using System;
using System.Runtime.Serialization;
using KSP.UI.Screens;
using KerbachEngineering;

static class ResearchTests
{
    static int failed;
    static void Check(string what, bool good) { if (!good) { failed++; Console.WriteLine("FAILED: " + what); } }
    static EditorPartListFilter<AvailablePart> Rule(string id, Func<AvailablePart, bool> passes, string says = "") { return new EditorPartListFilter<AvailablePart>(id, passes, says); }
    static EditorPartListFilterList<AvailablePart> List(params EditorPartListFilter<AvailablePart>[] rules) { var list = new EditorPartListFilterList<AvailablePart>(); foreach (var rule in rules) list.AddFilter(rule); return list; }

    static int Main()
    {
        // no constructor: it asks the running game
        var part = (AvailablePart)FormatterServices.GetUninitializedObject(typeof(AvailablePart)); part.name = "kerbachOption.radiatorChin";
        var none = List();
        Func<string, EditorPartListFilterList<AvailablePart>> hides = id => List(Rule("other", p => true), Rule(id, p => !p.name.StartsWith("kerbachOption")));
        foreach (bool sandbox in new[] { true, false })
        {
            string mode = sandbox ? "sandbox: " : "career: ";
            Check(mode + "nothing against it", Research.Reason(part, none, none, sandbox) == null);
            foreach (string own in new[] { "KerbachEngineMounts", "KerbachGunMounts", "KerbachGunDesigner" }) Check(mode + own + " locks an option", Research.Reason(part, hides(own), none, sandbox) == null);
            Check(mode + "rootPartsOnly locks", Research.Reason(part, none, hides("rootPartsOnly"), sandbox) == null);
            Check(mode + "Kerbals of Iron doesn't lock", Research.Reason(part, hides("KerbalsOfIron.Research"), none, sandbox) != null);
            Check(mode + "KSP's research", Research.Reason(part, hides("Unresearched"), none, sandbox) == (sandbox ? null : "Not available yet"));
            var grey = List(Rule("money", p => false, "Too expensive"));
            Check(mode + "a reason is passed on", Research.Reason(part, none, grey, sandbox) == (sandbox ? null : "Too expensive"));
        }
        Check("a part that isn't installed", Research.Reason(null, hides("KerbalsOfIron.Research"), none, false) == null);
        Console.WriteLine(failed == 0 ? "Research locks: all checks passed" : failed + " checks failed");
        return failed;
    }
}
