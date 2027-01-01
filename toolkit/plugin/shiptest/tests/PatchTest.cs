// Does Harmony accept ShipHits' wrappers for methods with these parameters? Run with the real BDArmory it also proves that the methods exist.
using System; using HarmonyLib;
public static class PatchTest { public static int Main() { try { int n = KerbachShipTest.ShipHits.Apply(new Harmony("test")); Console.WriteLine((n == 3 ? "ok     " : "WRONG  ") + n + " of 3 methods of BDArmory wrapped"); return n == 3 ? 0 : 1; } catch (Exception e) { Console.WriteLine("WRONG  " + e.Message + " " + (e.InnerException == null ? "" : e.InnerException.Message)); return 1; } } }
