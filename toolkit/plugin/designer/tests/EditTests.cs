// Runs CraftEdit on small craft and on the mod's real engine .cfg files, without the game. Usage: edit.exe PARTSFOLDER
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering;
using UnityEngine;

static class EditTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FAILED: " + what); } }
    static readonly Dictionary<string, string[]> Carried = new Dictionary<string, string[]> {
        { "ModulePartVariants", new[] { "selectedVariant" } }, { "KerbachFittedCowl", new[] { "outline" } }, { "ModuleEnginesFX", new string[0] } };

    static ConfigNode Node(string name, params string[] values)
    {
        var node = new ConfigNode(name);
        for (int i = 0; i < values.Length; i += 2) node.AddValue(values[i], values[i + 1]);
        return node;
    }

    // a .cfg read without the game's own loader
    static ConfigNode Read(string file)
    {
        var top = new ConfigNode(); var stack = new Stack<ConfigNode>(); stack.Push(top); string last = "";
        // a brace may share its line with something else
        foreach (string raw in File.ReadAllLines(file).SelectMany(l => (l + "//").Substring(0, (l + "//").IndexOf("//")).Replace("{", "\n{\n").Replace("}", "\n}\n").Split('\n')))
        {
            string line = raw.Trim();
            if (line == "") continue;
            if (line == "{") { var n = new ConfigNode(last); stack.Peek().AddNode(n); stack.Push(n); }
            else if (line == "}") stack.Pop();
            else { int e = line.IndexOf('='); if (e < 0) last = line; else stack.Peek().AddValue(line.Substring(0, e).Trim(), line.Substring(e + 1).Trim()); }
        }
        return top.nodes[0];
    }

    static float[] N(string t) { return t.Split(',', '|').Select(w => float.Parse(w, CultureInfo.InvariantCulture)).ToArray(); }
    static Vector3 V(string t) { float[] n = N(t); return new Vector3(n[0], n[1], n[2]); }
    static string T(Vector3 v, string b) { return string.Join(b, new[] { v.x, v.y, v.z }.Select(n => n.ToString("R", CultureInfo.InvariantCulture)).ToArray()); }
    static Quaternion Q(ConfigNode p) { float[] n = N(p.GetValue("rot")); return new Quaternion(n[0], n[1], n[2], n[3]); }
    static Quaternion Back(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
    static string AttN(string id, string link, CraftEdit.Joint j) { string p = "_" + T(j.at, "|") + "_" + T(j.way, "|"); return id + "," + link + p + p; }
    static Vector3 World(ConfigNode part, Vector3 local) { return V(part.GetValue("pos")) + Q(part) * Vector3.Scale(local, part.HasValue("mir") ? V(part.GetValue("mir")) : Vector3.one); }

    static ConfigNode Place(string name, ConfigNode config, string look)
    {
        var part = Node("PART", "part", name, "pos", "1,10,3", "attPos", "0,0,0", "attPos0", "0,0,0", "rot", "0.707106829,0,0,0.707106829", "mir", "1,1,1", "istg", "0", "modMass", "0.3");
        var looks = Node("MODULE", "name", "ModulePartVariants", "selectedVariant", look);
        part.AddNode(looks);
        return part;
    }

    // hung on a cockpit by a node, or on a wing by its side: where is the joint before and after?
    static void Pair(string from, ConfigNode a, string to, ConfigNode b, string look, string end)
    {
        var ja = CraftEdit.Joints(a, look); if (!ja.ContainsKey(end)) return;
        if (!CraftEdit.Module(a, "ModulePartVariants").GetNodes("VARIANT").Any(v => v.GetValue("name") == look)) return;
        var craft = new ConfigNode();
        var parent = Node("PART", "part", "hold_1", "pos", "1,10,0", "rot", "0.5,0.5,0.5,0.5", "link", from + "_4", "link", from + "_42", "attN", "top," + from + "_4_0|1|0_0|1|0_0|1|0_0|1|0");
        ConfigNode engine = Place(from + "_4", a, look), third = Place(from + "_42", a, look), child = Node("PART", "part", "gun_9", "pos", "1,10.5,3", "attPos0", "0,0,0", "srfN", "srfAttach," + from + "_4,Hull,0|0|0,0|1|0,0|0|0");
        if (end == "srfAttach") { engine.SetValue("mir", "1,1,-1"); engine.AddValue("srfN", "srfAttach,hold_1,Hull," + T(ja[end].at, "|") + "," + T(ja[end].way, "|") + "," + T(ja[end].at, "|")); }
        else foreach (var j in ja) if (j.Key != "srfAttach") engine.AddValue("attN", AttN(j.Key, j.Key == end ? "hold_1" : "Null_0", j.Value));
        engine.AddValue("link", "gun_9");
        engine.SetValue("attPos0", T(Back(Q(parent)) * (V(engine.GetValue("pos")) - V(parent.GetValue("pos"))), ","));
        child.SetValue("attPos0", T(Back(Q(engine)) * (V(child.GetValue("pos")) - V(engine.GetValue("pos"))), ","));
        foreach (ConfigNode p in new[] { parent, engine, third, child }) craft.AddNode(p);
        Vector3 before = World(engine, ja[end].at);
        string problem = CraftEdit.Exchange(craft, new List<int> { 1 }, to, b, Carried);
        string what = from + " > " + to + " " + look + " by " + end + ": ";
        if (problem != null)
        {
            bool turned = CraftEdit.Joints(b, CraftEdit.Look(engine, b))[end].way != ja[end].way;
            Check(end == "srfAttach" && turned, what + problem); Check(engine.GetValue("part") == from + "_4", what + "changed although refused"); return;
        }
        string now = CraftEdit.Module(engine, "ModulePartVariants") == null || !CraftEdit.Module(engine, "ModulePartVariants").HasValue("selectedVariant") ? CraftEdit.Look(Node("PART"), b) : CraftEdit.Module(engine, "ModulePartVariants").GetValue("selectedVariant");
        var jb = CraftEdit.Joints(b, now);
        Check((World(engine, jb[end].at) - before).magnitude < 1e-4f, what + "the joint moved by " + (World(engine, jb[end].at) - before).magnitude);
        Check((V(engine.GetValue("attPos0")) - Back(Q(parent)) * (V(engine.GetValue("pos")) - V(parent.GetValue("pos")))).magnitude < 1e-4f, what + "place against its parent");
        Check(child.GetValue("pos") == "1,10.5,3" && (V(child.GetValue("attPos0")) - Back(Q(engine)) * (V(child.GetValue("pos")) - V(engine.GetValue("pos")))).magnitude < 1e-4f, what + "the gun on it moved");
        Check(engine.GetValue("part") == to + "_4" && parent.GetValues("link").SequenceEqual(new[] { to + "_4", from + "_42" }) && third.GetValue("part") == from + "_42", what + "names");
        Check(parent.GetValue("attN").StartsWith("top," + to + "_4_0|1|0") && child.GetValue("srfN").StartsWith("srfAttach," + to + "_4,Hull"), what + "names in the attachments");
        if (end != "srfAttach") Check(engine.GetValues("attN").Any(v => v.StartsWith(end + ",hold_1_" + T(jb[end].at, "|"))), what + "attN " + string.Join(" ", engine.GetValues("attN")));
        Check(engine.GetNodes("RESOURCE").Length == b.GetNodes("RESOURCE").Length, what + "resources");
    }

    static int Main(string[] args)
    {
        var engines = new Dictionary<string, ConfigNode>(); var families = new Dictionary<string, string>();
        foreach (string file in Directory.GetFiles(args[0], "*.cfg"))
        {
            if (!File.ReadAllText(file).Contains("KerbachEngineMount")) continue;
            ConfigNode part = Read(file); string name = part.GetValue("name").Replace('_', '.');
            engines[name] = part; families[name] = CraftEdit.Module(part, "KerbachEngineMount").GetValue("family");
        }
        Check(engines.Count == 52, "47 engines, 2 mounts and three designed ones expected, " + engines.Count + " found");
        int pairs = 0;
        foreach (var a in engines) foreach (var b in engines)
        {
            if (families[a.Key] != families[b.Key] || a.Key == b.Key || CraftEdit.Module(b.Value, "ModuleEnginesFX") == null) continue;
            ConfigNode looks = CraftEdit.Module(a.Value, "ModulePartVariants");
            if (looks == null) continue;
            foreach (string look in looks.GetNodes("VARIANT").Select(v => v.GetValue("name")))
                foreach (string end in new[] { families[a.Key] == "jet" ? "top" : "bottom", "srfAttach" }) { Pair(a.Key, a.Value, b.Key, b.Value, look, end); pairs++; }
        }

        // from the empty mount; the cowl's bend and the action groups go along; two that mirror each other; an end that is taken
        ConfigNode merlin = engines["kerbach.merlin"], r2800 = engines["kerbach.r2800"], mount = engines["kerbachEngine.propeller"];
        var craft = new ConfigNode();
        ConfigNode one = Place("kerbach.r2800_7", r2800, "Standard"), two = Place("kerbach.r2800_8", r2800, "Standard");
        one.AddValue("sym", "kerbach.r2800_8"); two.AddValue("sym", "kerbach.r2800_7");
        var cowl = Node("MODULE", "name", "KerbachFittedCowl", "outline", "1 2 3", "isEnabled", "True"); one.AddNode(cowl);
        one.AddNode(Node("MODULE", "name", "ModuleEnginesFX", "thrustPercentage", "50")).AddNode("ACTIONS").AddNode("OnAction").AddValue("actionGroup", "Custom03");
        one.AddNode(Node("MODULE", "name", "KSPTextureSwitch", "currentTextureSet", "Kerbach_Default"));
        craft.AddNode(one); craft.AddNode(two);
        Check(CraftEdit.Exchange(craft, new List<int> { 0, 1 }, "kerbach.merlin", merlin, Carried) == null, "a pair");
        Check(one.GetValue("sym") == "kerbach.merlin_8" && two.GetValue("sym") == "kerbach.merlin_7", "symmetry");
        Check(CraftEdit.Module(one, "KerbachFittedCowl").GetValue("outline") == "1 2 3", "the cowl's bend");
        Check(CraftEdit.Module(one, "ModuleEnginesFX").GetNode("ACTIONS").GetNode("OnAction").GetValue("actionGroup") == "Custom03" && !CraftEdit.Module(one, "ModuleEnginesFX").HasValue("thrustPercentage"), "action groups");
        Check(CraftEdit.Module(one, "KSPTextureSwitch") == null && !one.HasValue("modMass"), "the old engine's paint and weight");

        craft = new ConfigNode();
        ConfigNode hold = Node("PART", "part", "hold_1", "pos", "0,0,0", "rot", "0,0,0,1", "link", "kerbachEngine.propeller_5"), bare = Node("PART", "part", "kerbachEngine.propeller_5", "pos", "0,1,0", "attPos0", "0,1,0", "rot", "0,0,0,1");
        bare.AddValue("attN", AttN("bottom", "hold_1", CraftEdit.Joints(mount, null)["bottom"])); craft.AddNode(hold); craft.AddNode(bare);
        Check(CraftEdit.Exchange(craft, new List<int> { 1 }, "kerbach.merlin", merlin, Carried) == null && Math.Abs(V(bare.GetValue("pos")).y - 1 - (1.475f + CraftEdit.Joints(mount, null)["bottom"].at.y)) < 1e-4f, "an engine on the empty mount: " + bare.GetValue("pos"));

        ConfigNode yj = engines["kerbach.yj93"];
        craft = new ConfigNode(); ConfigNode jet = Place("kerbach.yj93_3", yj, "x"); var jy = CraftEdit.Joints(yj, null);
        jet.AddValue("attN", AttN("top", "hold_1", jy["top"])); jet.AddValue("attN", AttN("left", "thing_2", jy["left"]));
        craft.AddNode(Node("PART", "part", "hold_1", "link", "kerbach.yj93_3")); craft.AddNode(jet);
        Check(CraftEdit.Exchange(craft, new List<int> { 1 }, "kerbach.j33", engines["kerbach.j33"], Carried) != null && jet.GetValue("part") == "kerbach.yj93_3", "an end that is taken");
        Console.WriteLine(failed == 0 ? "Part exchange: " + pairs + " exchanges, all checks passed" : failed + " checks failed");
        return failed == 0 ? 0 : 1;
    }
}
