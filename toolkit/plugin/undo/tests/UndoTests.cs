// Ctrl+Z after a change of shape or gun, without KSP: a small stand-in for KSP's undo (the same steps as EditorLogic.SetBackup and RestoreState in 1.12.5),
// with and without a patch that does what KSPCommunityFixes' BetterEditorUndoRedo does, put on by the real Harmony.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KerbachEngineering;

public class KSPField : Attribute { public bool isPersistant; }
public class PartModule { }
public class Part { public List<PartModule> Modules = new List<PartModule>(); }
public class ConfigNode { public string text; }
public class ShipConstruct { public List<Part> parts = new List<Part>(); }
public static class HighLogic { public static bool LoadedSceneIsEditor = true; }
public static class GameSettings { public static int EDITOR_UNDO_REDO_LIMIT = 20; }
public class EventData { public int fired; public void Fire(ShipConstruct s) { fired++; } }
public static class GameEvents { public static EventData onEditorShipModified = new EventData(); }
public static class ShipConstruction { public static List<ConfigNode> backups = new List<ConfigNode>(); }
namespace ModuleWheels { public class ModuleWheelSteering : PartModule { public bool steeringEnabled; } public class ModuleWheelBrakes : PartModule { public float brakeTweakable; } }
namespace UnityEngine
{
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { Console.WriteLine(o); Tests.failed = true; } }
    public static class Mathf { public static int Clamp(int a, int l, int h) { return Math.Max(l, Math.Min(h, a)); } }
}

public class Shape : PartModule
{
    [KSPField(isPersistant = true)] public string form = "round";
    public UndoStep undo;
    public Shape(Part part) { undo = new UndoStep(part); part.Modules.Add(this); undo.Remember(); }
}

public class EditorLogic
{
    public static EditorLogic fetch;
    public static Part SelectedPart;
    public ShipConstruct ship = new ShipConstruct();
    private int undoLevel;

    public static ConfigNode Save() { return new ConfigNode { text = Tests.Form }; }

    public void Keep()
    {
        List<ConfigNode> b = ShipConstruction.backups;
        if (undoLevel < b.Count) b.RemoveRange(undoLevel, b.Count - undoLevel);
        if (b.Count >= GameSettings.EDITOR_UNDO_REDO_LIMIT) b.RemoveAt(0);
        b.Add(Save()); undoLevel = b.Count;
    }

    public void SetBackup() { Keep(); GameEvents.onEditorShipModified.Fire(ship); }

    private void RestoreState(int offset)
    {
        if (offset == 0 || ShipConstruction.backups.Count == 0) return;
        int num = Math.Max(1, Math.Min(ShipConstruction.backups.Count, undoLevel + offset));
        if (num == undoLevel) return;
        undoLevel = num;
        Load(ShipConstruction.backups[num - 1].text);                   // every part is made anew
    }

    public void Load(string form)
    {
        var part = new Part(); var shape = new Shape(part);
        shape.form = form; shape.undo.Remember();
        ship.parts = new List<Part> { part };
    }

    public int Level { get { return undoLevel; } }
}

public static class BetterEditorUndoRedo
{
    static void EditorLogicSetBackupNoShipModifiedEvent() { EditorLogic.fetch.Keep(); }
    public static void Prefix(EditorLogic __instance, int offset) { if (offset < 0 && __instance.Level >= ShipConstruction.backups.Count) __instance.SetBackup(); }
}

public static class Tests
{
    public static bool failed;
    static Shape Now { get { return (Shape)EditorLogic.fetch.ship.parts[0].Modules[0]; } }
    public static string Form { get { return Now.form; } }
    static void Is(string wanted, string when) { if (Form == wanted) return; failed = true; Console.WriteLine("FAILED " + when + ": " + Form + " instead of " + wanted); }
    static void Press(int way) { typeof(EditorLogic).GetMethod("RestoreState", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(EditorLogic.fetch, new object[] { way }); }

    // as the windows do it: the fields first, then Begin, more of the same drag, End
    static void Change(string to) { Now.form = to + " half"; Now.undo.Begin(); Now.undo.Remember(); Now.form = to; Now.undo.Begin(); Now.undo.Remember(); Now.undo.End(); }

    static void Swap(string to) { EditorUndo.Exchange(EditorLogic.Save(), new ConfigNode { text = to }); }

    static void Run(string game)
    {
        foreach (Action<string> make in new Action<string>[] { Change, Swap })
        {
            string how = game + (make == Change ? ", shape: " : ", gun: ");
            ShipConstruction.backups.Clear();
            EditorLogic.fetch = new EditorLogic(); EditorLogic.fetch.Load("round");
            EditorLogic.fetch.SetBackup();                              // the craft as KSP kept it when it was loaded
            make("square"); Is("square", how + "changed");
            make("flat"); Is("flat", how + "changed again");
            Press(-1); Is("square", how + "first undo");
            Press(-1); Is("round", how + "second undo");
            Press(1); Is("square", how + "redo");
            Press(1); Is("flat", how + "second redo");
            Press(-1);
            if (EditorUndo.KeepsBefore) { Is("flat", how + "undo after redo"); Press(-1); }          // that mod's own habit, with every part: after a redo the first undo does nothing
            Is("square", how + "undo after redo");
            make("oval"); Is("oval", how + "changed after an undo");
            Press(-1); Is("square", how + "undo of that");
            for (int i = 0; i < 30; i++) make("n" + i);
            for (int i = 28; i > 15; i--) { Press(-1); Is("n" + i, how + "many steps"); }
            if (ShipConstruction.backups.Count > GameSettings.EDITOR_UNDO_REDO_LIMIT + 1) { failed = true; Console.WriteLine("FAILED " + how + ShipConstruction.backups.Count + " steps kept"); }
        }
        // attached and matched: that belongs to the step before, so nothing may be kept in between
        int kept = ShipConstruction.backups.Count;
        UndoStep.Joined = true; Now.form = "matched"; Now.undo.Begin(); UndoStep.Joined = false;
        if (ShipConstruction.backups.Count != kept) { failed = true; Console.WriteLine("FAILED " + game + ": a joined change kept a step"); }
        // in the hand: not on the craft
        var loose = new Part(); var other = new Shape(loose) { form = "x" }; other.undo.Begin();
        if (ShipConstruction.backups.Count != kept || other.form != "x") { failed = true; Console.WriteLine("FAILED " + game + ": a part in the hand kept a step"); }
    }

    static int Main(string[] args)
    {
        bool patched = args.Length > 0;
        if (patched)
        {
            Assembly harmony = Assembly.LoadFrom(args[0]);
            Type type = harmony.GetType("HarmonyLib.Harmony"), method = harmony.GetType("HarmonyLib.HarmonyMethod");
            object own = Activator.CreateInstance(type, "test"), prefix = Activator.CreateInstance(method, typeof(BetterEditorUndoRedo).GetMethod("Prefix"));
            type.GetMethods().First(m => m.Name == "Patch").Invoke(own, new object[] { typeof(EditorLogic).GetMethod("RestoreState", BindingFlags.Instance | BindingFlags.NonPublic), prefix, null, null, null }.Take(type.GetMethods().First(m => m.Name == "Patch").GetParameters().Length).ToArray());
        }
        if (EditorUndo.KeepsBefore != patched) { failed = true; Console.WriteLine("FAILED: the patch was " + (patched ? "not found" : "found where there is none")); }
        Run(patched ? "with KSPCommunityFixes" : "plain KSP");
        Console.WriteLine("Undo, " + (patched ? "with KSPCommunityFixes" : "plain KSP") + ": " + (failed ? "FAILED" : "all checks passed"));
        return failed ? 1 : 0;
    }
}
