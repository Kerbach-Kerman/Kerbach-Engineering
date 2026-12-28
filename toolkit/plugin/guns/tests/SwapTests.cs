// Runs GunSwap on a small craft with a mirrored pair of guns, without the game.
using System;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering;

static class SwapTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FAILED: " + what); } }

    static ConfigNode Node(string name, params string[] values)
    {
        var node = new ConfigNode(name);
        for (int i = 0; i < values.Length; i += 2) node.AddValue(values[i], values[i + 1]);
        return node;
    }

    static ConfigNode Gun(string id, string twin)
    {
        ConfigNode part = Node("PART", "part", "kerbachTank.f34_" + id, "pos", "1,2,3", "istg", "0", "modMass", "0.3", "sym", "kerbachTank.f34_" + twin, "srfN", "srfAttach,hull_1,COL,0|0|0|0|-1|0|0|0|0");
        part.AddNode(Node("ACTIONS")); part.AddNode(Node("PARTDATA"));
        ConfigNode weapon = part.AddNode(Node("MODULE", "name", "ModuleWeapon", "roundsPerMinute", "8", "WeaponName", "old"));
        weapon.AddNode("ACTIONS").AddNode("AGFire").AddValue("actionGroup", "Custom01");
        part.AddNode(Node("MODULE", "name", "ModuleTurret", "maxPitch", "30"));
        part.AddNode(Node("MODULE", "name", "ModulePartVariants", "selectedVariant", "bare"));
        part.AddNode(Node("MODULE", "name", "HitpointTracker", "Hitpoints", "900"));
        part.AddNode(Node("MODULE", "name", "KSPTextureSwitch", "currentTextureSet", "Kerbach_Tank_Olive"));
        part.AddNode(Node("RESOURCE", "name", "75mmWW2Ammo", "amount", "3", "maxAmount", "12"));
        return part;
    }

    static int Main()
    {
        var craft = new ConfigNode(); craft.AddValue("ship", "Test");
        craft.AddNode(Node("PART", "part", "hull_1", "link", "kerbachTank.f34_22", "link", "kerbachTank.f34_23", "link", "kerbachTank.f34_2", "attN", "top,Null_0_0|1|0_0|1|0"));
        craft.AddNode(Gun("22", "23")); craft.AddNode(Gun("23", "22"));
        craft.AddNode(Node("PART", "part", "kerbachTank.f34_2", "srfN", "srfAttach,hull_1,COL,0|0|0"));     // another gun of the same kind, not to be touched
        var config = Node("PART", "name", "kerbachTank_l1"); config.AddNode(Node("RESOURCE", "name", "120mmTankAmmo", "amount", "6", "maxAmount", "6"));

        GunSwap.Exchange(craft, new List<int> { 1, 2 }, "kerbachTank.l1", config);
        ConfigNode[] parts = craft.GetNodes("PART");
        Check(parts.Select(p => p.GetValue("part")).SequenceEqual(new[] { "hull_1", "kerbachTank.l1_22", "kerbachTank.l1_23", "kerbachTank.f34_2" }), "names, and the order of the parts");
        Check(parts[0].GetValues("link").SequenceEqual(new[] { "kerbachTank.l1_22", "kerbachTank.l1_23", "kerbachTank.f34_2" }), "links: " + string.Join(" ", parts[0].GetValues("link")));
        Check(parts[1].GetValue("sym") == "kerbachTank.l1_23" && parts[2].GetValue("sym") == "kerbachTank.l1_22", "symmetry");
        Check(parts[1].GetValue("srfN").StartsWith("srfAttach,hull_1,COL") && parts[1].GetValue("pos") == "1,2,3", "place");
        Check(!parts[1].HasValue("modMass"), "old weight");
        string[] modules = parts[1].GetNodes("MODULE").Select(m => m.GetValue("name")).ToArray();
        Check(modules.SequenceEqual(new[] { "ModuleWeapon", "ModulePartVariants", "KSPTextureSwitch" }), "modules: " + string.Join(" ", modules));
        ConfigNode weapon = parts[1].GetNodes("MODULE")[0];
        Check(!weapon.HasValue("roundsPerMinute") && weapon.GetNode("ACTIONS").GetNode("AGFire").GetValue("actionGroup") == "Custom01", "action groups");
        Check(parts[1].GetNodes("RESOURCE").Length == 1 && parts[1].GetNode("RESOURCE").GetValue("name") == "120mmTankAmmo" && parts[1].GetNode("RESOURCE").GetValue("amount") == "6", "rounds");
        Check(parts[3].CountNodes == 0 && parts[3].GetValue("srfN") == "srfAttach,hull_1,COL,0|0|0", "the third gun is untouched");

        // the empty mount has nothing to keep
        var bare = new ConfigNode(); bare.AddNode(Node("PART", "part", "kerbachTank.mount_7")).AddNode(Node("MODULE", "name", "KerbachGunMount"));
        GunSwap.Exchange(bare, new List<int> { 0 }, "kerbachTank.l1", config);
        Check(bare.GetNode("PART").GetValue("part") == "kerbachTank.l1_7" && bare.GetNode("PART").GetNodes("MODULE").Length == 0 && bare.GetNode("PART").GetNodes("RESOURCE").Length == 1, "a gun on the empty mount");
        Console.WriteLine(failed == 0 ? "Gun exchange: all checks passed" : failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }
}
