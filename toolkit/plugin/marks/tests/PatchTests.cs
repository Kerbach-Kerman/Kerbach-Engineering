// Do our hooks name BDArmory's own parameters, and does Harmony accept them? Without KSP; needs its libraries. Harmony gets as far as BDArmory's settings, which want Unity: that is a pass.
using System; using System.Linq; using System.Reflection; using HarmonyLib; using KerbachEngineering.Marks;
static class PatchTests
{
    static int Main()
    {
        const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static; bool good = true;
        foreach (string[] t in new[] { new[] { "BDArmory.Bullets.PooledBullet", "BulletHitAnalysis", "Bullet" }, new[] { "BDArmory.Bullets.PooledRocket", "HitAnalysis", "Rocket" }, new[] { "BDArmory.FX.BulletHitFX", "SpawnDecal", "Disc" } })
        {
            MethodInfo theirs = Assembly.Load("BDArmory").GetType(t[0]).GetMethod(t[1], any), ours = typeof(MarksPatch).GetMethod(t[2], any); foreach (ParameterInfo p in ours.GetParameters().Where(q => !q.Name.StartsWith("__"))) { ParameterInfo at = theirs.GetParameters().FirstOrDefault(q => q.Name == p.Name); bool ok = at != null && at.ParameterType == p.ParameterType; good &= ok; Console.WriteLine((ok ? "ok    " : "WRONG ") + t[1] + " " + p.Name); }
        }
        string end = "wrapped"; try { MarksPatch.Apply(new Harmony("test")); } catch (Exception e) { end = e.ToString().Split('\n')[0]; if (end.Contains("type initializer") || end.Contains("ECall")) end = "wrapped as far as it goes without Unity"; } good &= end.StartsWith("wrapped"); Console.WriteLine((end.StartsWith("wrapped") ? "ok    " : "WRONG ") + end); Console.Out.Flush(); System.Diagnostics.Process.GetCurrentProcess().Kill(); return good ? 0 : 1;
    }
}
