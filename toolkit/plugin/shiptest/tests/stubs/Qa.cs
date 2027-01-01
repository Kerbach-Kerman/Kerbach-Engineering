// The signatures of ../../../qa that ShipTests.cs calls, so that it can be compiled by itself without KSP.
using System; using System.Collections; using System.Collections.Generic; using UnityEngine;
namespace KerbachQA {
public class Report { public class Result { public readonly List<string> Problems = new List<string>(), Notes = new List<string>(), Pictures = new List<string>(); public void Fail(string why) { } } public readonly string Folder = ""; public int ErrorCount { get; private set; } public void Write() { } }
public static class Reach { public static object CallStatic(Type t, string n, params object[] w) { return null; } public static PartModule Module(Part p, string n) { return null; } public static object Get(object f, string n) { return null; } public static void Set(object o, string n, object v) { } public static object Call(object o, string n, params object[] w) { return null; } }
public static class Tests { public static ConfigNode OnePartCraft(AvailablePart i, Quaternion t) { return null; } public static ConfigNode Hang(ConfigNode c, AvailablePart i, Vector3 at, Quaternion t, string r, string p) { return null; } public static void LogProblems(Report r, int s, Report.Result x) { } }
public static class Scenes { public static IEnumerator Runway(string c, int seats = 0, bool every = false) { return null; } }
public static class FlightTests { public static IEnumerator Screen(Report r, Report.Result x, string n) { return null; } public static float Number(ConfigNode n, string a, float o) { return o; } }
public static class TankTests { internal static float Heading(Vessel v) { return 0; } }
public static class Aloft { public static IEnumerator Lift(Vessel v, float height, float pitch, Func<Part, bool> free, Report.Result r, Action alive, float bank = 0, float along = 3000, int steps = 150, bool exact = false) { return null; } public static void Release(Vessel v, float s) { } }
public static class Crowd { public static List<string> Copies(ConfigNode n, Report r) { return null; } public static IEnumerator Bring(string f, double lat, double lon, double h, List<Vessel> into, Report.Result r, Action alive) { return null; } public static IEnumerator Hold(List<Vessel> c, float s, Action alive) { return null; } }
}
