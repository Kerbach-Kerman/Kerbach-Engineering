// CatalogTests.exe GameData/KerbachEngineering: sorts the mod's real parts and stops if one would be missing from its era or in the wrong place.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using KerbachEngineering;

static class CatalogTests
{
    static int failed;
    static void Check(bool good, string what) { if (!good) { failed++; Console.WriteLine("FAILED: " + what); } }

    static int Main(string[] args)
    {
        var parts = new Dictionary<string, Entry>();
        var folders = new Dictionary<string, string>();
        foreach (string file in Directory.GetFiles(args[0], "*.cfg", SearchOption.AllDirectories))
            foreach (string part in Regex.Split(File.ReadAllText(file), @"(?m)^PART(?=[:\s{])").Skip(1))
            {
                Func<string, string> value = key => Regex.Match(part, @"(?m)^\s*" + key + @"\s*=[ \t]*(.*?)\s*$").Groups[1].Value;
                Check(value("manufacturer") == "Kerbach Engineering", value("name") + " has another manufacturer");
                string name = value("name").Replace('_', '.');                      // as KSP does
                parts.Add(name, Catalog.Sort(name, value("tags")));
                folders[name] = value("category") + value("bdacategory");
            }
        Check(parts.Count > 200, "only " + parts.Count + " parts read");

        var expected = new Dictionary<string, string[]> {                           // KSP's or BDArmory's own category for each type
            { "Pods", new[] { "Cockpits" } }, { "Engine", new[] { "Propeller engines", "Jets and rockets" } },
            { "Structural", new[] { "Airframe and gear" } }, { "Aero", new[] { "Airframe and gear" } }, { "Ground", new[] { "Airframe and gear" } },
            { "noneGuns", new[] { "Aircraft guns" } }, { "noneGun turrets", new[] { "Turrets and mounts", "Tank guns", "Artillery", "Anti-aircraft guns" } }, { "noneAmmo", new[] { "Ammo" } },
            { "noneBombs", new[] { "Bombs and rockets" } }, { "noneRocket pods", new[] { "Bombs and rockets" } }, { "noneTorpedoes", new[] { "Bombs and rockets" } },
            { "noneMissiles", new[] { "Bombs and rockets" } }, { "noneRadars", new[] { "Radars" } } };
        foreach (KeyValuePair<string, Entry> part in parts)
        {
            string[] types;
            Check(part.Value.era >= 0, part.Key + " has no era");
            Check(expected.TryGetValue(folders[part.Key], out types) && types.Contains(Catalog.Types[part.Value.type]), part.Key + " (" + folders[part.Key] + ") is under " + Catalog.Types[part.Value.type]);
            Check(Catalog.Fits(part.Value, part.Value.era, Catalog.All, Catalog.All, false), part.Key + " is missing from its own era");
        }

        Func<string, int, int, int, bool, bool> shows = (name, era, type, country, older) => Catalog.Fits(parts[name], era, type, country, older);
        Check(!shows("kerbach.merlin", 3, -1, -1, false), "the early WWII Merlin shows among late WWII parts");
        Check(shows("kerbach.merlin", 3, -1, -1, true), "the Merlin is missing with earlier eras on");
        Check(!shows("kerbach.jumo004", 2, -1, -1, true), "a later engine shows with earlier eras on");
        Check(shows("kerbach.merlin", 2, 1, 0, false) && shows("kerbach.merlin", 2, 1, 1, false), "the Merlin belongs to the USA and Britain");
        Check(!shows("kerbach.merlin", 2, 1, 2, false), "the Merlin shows for Germany");
        Check(shows("kerbachShape.procedural.fuselage", 4, 3, 2, false), "the procedural fuselage is missing from a later era");
        Check(!shows("kerbachShape.procedural.cargo.bay", 0, -1, -1, false), "the cargo bay shows in WWI");
        Check(Catalog.Types[parts["kerbach.hwk509"].type] == "Jets and rockets" && Catalog.Types[parts["kerbach.nk12"].type] == "Propeller engines", "rocket motor or turboprop in the wrong place");

        // the gun mount window chooses among the tank guns with the same rules
        Entry[] tank = parts.Where(p => p.Key.StartsWith("kerbachTank.") && p.Key != "kerbachTank.mount").Select(p => p.Value).ToArray();
        Func<int, int, bool, int> guns = (era, country, older) => tank.Count(g => Catalog.Fits(g, era, Catalog.All, country, older));
        Check(tank.Length > 0 && Enumerable.Range(0, Catalog.Eras.Length).Sum(era => guns(era, Catalog.All, false)) == tank.Length, "a tank gun is in no era or in two");
        Check(tank.All(g => g.countries.Count > 0) && guns(Catalog.Eras.Length - 1, Catalog.All, true) == tank.Length, "a tank gun has no country, or is missing with earlier eras on");
        Check(Catalog.Types[Catalog.Sort("kerbachTank.x", "ke_gun ke_artillery").type] == "Artillery" && Catalog.Types[Catalog.Sort("kerbachTank.x", "ke_ww1 ke_turret ke_antiair").type] == "Anti-aircraft guns", "artillery or anti-aircraft guns in the wrong place");
        bool[] used = Catalog.Used(parts.Values);
        Check(Catalog.Types[Catalog.Sort("kerbachShipDesign.x", "ke_ww1 ke_ship").type] == "Ships", "ships in the wrong place");
        Check(used.Length == Catalog.Types.Length && used[0] && Catalog.Used(tank).Count(u => u) == 1, "wrong types for the buttons");

        for (int era = 0; era < Catalog.Eras.Length; era++)
            Console.WriteLine(Catalog.Eras[era].title.PadRight(11) + string.Join(", ", Catalog.Types.Select((type, i) => type + " " + parts.Values.Count(p => Catalog.Fits(p, era, i, Catalog.All, false))).ToArray()));
        Console.WriteLine(parts.Count + " parts, " + failed + " mistakes");
        return failed == 0 ? 0 : 1;
    }
}
