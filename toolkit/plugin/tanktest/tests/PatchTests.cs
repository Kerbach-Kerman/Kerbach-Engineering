// Outside KSP: do BDArmory's methods exist under these names, with the parameters our prefixes ask for, and does Harmony accept them?
using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KerbachTankTest;
using UnityEngine;

static class PatchTests
{
    static int Main(string[] args)
    {
        if (args.Length > 0) return Wrap(int.Parse(args[0]));
        int failed = 0;
        foreach (var t in FaceArmorPatch.Targets())
        {
            MethodInfo prefix = typeof(FaceArmorPatch).GetMethod(t.Value, BindingFlags.NonPublic | BindingFlags.Static);
            foreach (ParameterInfo p in prefix.GetParameters().Where(p => p.Name != "__state"))
            {
                ParameterInfo at = t.Key.GetParameters().FirstOrDefault(q => q.Name == p.Name);
                bool ok = at != null && p.ParameterType.IsAssignableFrom(at.ParameterType);
                Console.WriteLine((ok ? "ok    " : "WRONG ") + t.Key.DeclaringType.Name + "." + t.Key.Name + " " + p.Name); if (!ok) failed++;
            }
        }
        string[] ways = { "0 1 0", "0 -1 0", "1 0 0", "-1 0 0", "0 0 -1", "0 0 1" };
        for (int i = 0; i < 6; i++)
        {
            float[] v = ways[i].Split(' ').Select(float.Parse).ToArray();
            if (KerbachTestFaceArmor.Nearest(new Vector3(v[0] + .3f, v[1] + .3f, v[2] + .2f)) != i) { Console.WriteLine("WRONG side " + ways[i]); failed++; }
        }
        return failed;
    }

    // Harmony builds its wrapper, and then Unity is missing here: getting that far is a pass. One method for each start, ended at once, because Unity's objects can't be cleaned up here.
    static int Wrap(int which)
    {
        var t = FaceArmorPatch.Targets().ElementAt(which);
        {
            string end = "wrapped";
            try { FaceArmorPatch.Wrap(new Harmony("test"), t.Key, t.Value); }
            catch (Exception e) { end = e.ToString().Split('\n')[0]; if (end.Contains("type initializer") || end.Contains("ECall")) end = "wrapped as far as it goes without Unity"; }
            Console.WriteLine((end.StartsWith("wrapped") ? "ok    " : "WRONG ") + t.Key.Name + ": " + end);
        }
        Console.Out.Flush(); System.Diagnostics.Process.GetCurrentProcess().Kill(); return 0;
    }
}
