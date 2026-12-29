// Ctrl+Z after a change that one of this mod's windows made. SHARED by KerbachShapes.dll, KerbachGuns.dll and KerbachEngines.dll.
// KSP keeps a craft for undo right AFTER every change. The mod KSPCommunityFixes (its patch BetterEditorUndoRedo) turns that round: the craft is kept
// BEFORE a change, and once more when the player presses undo. A plugin that keeps on storing afterwards then loses the old shape: the first Ctrl+Z
// brings back what is there already. So: Begin() before the change, End() when it has come to rest; each does its work only in the game it is for.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachEngineering
{
    public static class EditorUndo
    {
        const string Patch = "BetterEditorUndoRedo";
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static bool looked, before;
        static MethodInfo store;

        /// <summary>Whether the craft is to be kept before a change (KSPCommunityFixes, with that patch switched on) and not after it.</summary>
        public static bool KeepsBefore
        {
            get
            {
                if (looked) return before;
                looked = true;
                try
                {
                    // asks Harmony which patches are really in place: the player may have switched this one off
                    Assembly harmony = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "0Harmony");
                    Type type = harmony == null ? null : harmony.GetType("HarmonyLib.Harmony");
                    MethodInfo ask = type == null ? null : type.GetMethod("GetPatchInfo", Any, null, new[] { typeof(MethodBase) }, null);
                    object found = ask == null ? null : ask.Invoke(null, new object[] { typeof(EditorLogic).GetMethod("RestoreState", Any) });
                    if (found != null)
                        foreach (object patch in (System.Collections.IEnumerable)found.GetType().GetField("Prefixes", Any).GetValue(found))
                        {
                            var method = (MethodInfo)patch.GetType().GetProperty("PatchMethod", Any).GetValue(patch, null);
                            if (method == null || method.DeclaringType == null || method.DeclaringType.Name != Patch) continue;
                            before = true;
                            store = method.DeclaringType.GetMethod("EditorLogicSetBackupNoShipModifiedEvent", Any, null, Type.EmptyTypes, null);
                        }
                }
                catch (Exception e) { Debug.LogWarning("[KerbachEngineering] could not ask for undo patches: " + e.Message); }
                Debug.Log("[KerbachEngineering] undo steps are kept " + (before ? "before a change, as KSPCommunityFixes does" : "after a change, as KSP does"));
                return before;
            }
        }

        static bool CanStore(Part part)
        {
            return EditorLogic.fetch != null && EditorLogic.fetch.ship != null && EditorLogic.SelectedPart == null && EditorLogic.fetch.ship.parts.Contains(part);
        }

        /// <summary>Call it while the craft is still as it was. Returns whether it was kept.</summary>
        public static bool Before(Part part)
        {
            if (!KeepsBefore || !CanStore(part)) return false;
            if (store != null) store.Invoke(null, null); else EditorLogic.fetch.SetBackup();
            return true;
        }

        /// <summary>Call it when the change is done: tells everyone that the craft changed, and keeps it if that is due now.</summary>
        public static void After(Part part)
        {
            if (EditorLogic.fetch == null) return;
            if (!KeepsBefore && CanStore(part)) EditorLogic.fetch.SetBackup();
            else GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
        }

        static readonly FieldInfo level = typeof(EditorLogic).GetField("undoLevel", Any);
        static readonly MethodInfo restore = typeof(EditorLogic).GetMethod("RestoreState", Any);

        /// <summary>As if the player pressed Ctrl+Z.</summary>
        public static void Back() { if (EditorLogic.fetch != null && restore != null) restore.Invoke(EditorLogic.fetch, new object[] { -1 }); }

        public static bool CanExchange { get { return level != null && restore != null; } }

        /// <summary>Puts a craft that was changed as text in the place of the one in the editor, by way of KSP's own undo, so that Ctrl+Z brings the old one
        /// back. before: the craft as it stands, with what was set in menus since the last step.</summary>
        public static void Exchange(ConfigNode before, ConfigNode after)
        {
            EditorLogic editor = EditorLogic.fetch;
            List<ConfigNode> steps = ShipConstruction.backups;
            int now = (int)level.GetValue(editor);
            if (KeepsBefore)
            {
                now = Mathf.Clamp(now, 0, steps.Count);
                steps.RemoveRange(now, steps.Count - now);
                if (now > 0 && now >= GameSettings.EDITOR_UNDO_REDO_LIMIT) steps.RemoveAt(0);
                steps.Add(before);
            }
            else
            {
                if (now < 1 || now > steps.Count) { editor.SetBackup(); now = (int)level.GetValue(editor); }
                steps[now - 1] = before;
                if (steps.Count > now) steps.RemoveRange(now, steps.Count - now);
                if (now > 1 && now >= GameSettings.EDITOR_UNDO_REDO_LIMIT) steps.RemoveAt(0);
            }
            level.SetValue(editor, steps.Count);
            steps.Add(after);
            restore.Invoke(editor, new object[] { 1 });
            if (!KeepsBefore) return;
            steps.RemoveAt(steps.Count - 1);                        // the craft as it is now is kept when undo is pressed
            level.SetValue(editor, steps.Count);
        }
    }

    /// <summary>One procedural part's undo steps. Its windows write into the module's fields first and then say that something was edited, so the old
    /// values must be known: Remember() them whenever the part is at rest, and Begin() puts them back for the moment in which the craft is kept.</summary>
    public class UndoStep
    {
        struct Value { public object owner; public FieldInfo field; public object value; }

        /// <summary>While this is on, changes belong to a step that KSP itself keeps (a part was just attached or moved) and get none of their own.</summary>
        public static bool Joined;

        static readonly Dictionary<Type, FieldInfo[]> saved = new Dictionary<Type, FieldInfo[]>();
        readonly Part part;
        List<Value> known;
        bool begun;

        public UndoStep(Part part) { this.part = part; }

        // the saved settings that a class of this plugin declares; those it has from KSP are changed in KSP's own menu
        static FieldInfo[] Saved(Type type)
        {
            FieldInfo[] fields;
            if (saved.TryGetValue(type, out fields)) return fields;
            var all = new List<FieldInfo>();
            for (Type t = type; t != null && t.Assembly == typeof(UndoStep).Assembly; t = t.BaseType)
                foreach (FieldInfo field in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
                    if (field.GetCustomAttributes(typeof(KSPField), true).Any(a => ((KSPField)a).isPersistant)) all.Add(field);
            return saved[type] = all.ToArray();
        }

        /// <summary>Notes the settings as they are now. Cheap enough for every frame of the one part whose window is open.</summary>
        public void Remember()
        {
            if (!HighLogic.LoadedSceneIsEditor || !EditorUndo.KeepsBefore) return;
            if (known == null) known = new List<Value>(); else known.Clear();
            foreach (PartModule module in part.Modules)
            {
                foreach (FieldInfo field in Saved(module.GetType())) Note(module, field);
                // two settings of KSP's own that the landing gear's window changes as well
                if (module is ModuleWheels.ModuleWheelSteering) Note(module, typeof(ModuleWheels.ModuleWheelSteering).GetField("steeringEnabled"));
                if (module is ModuleWheels.ModuleWheelBrakes) Note(module, typeof(ModuleWheels.ModuleWheelBrakes).GetField("brakeTweakable"));
            }
        }

        void Note(object owner, FieldInfo field) { if (field != null) known.Add(new Value { owner = owner, field = field, value = field.GetValue(owner) }); }

        /// <summary>The settings may have changed, but nothing has been rebuilt or moved yet. Only the first call of a step does anything.</summary>
        public void Begin()
        {
            if (begun || Joined || known == null || !EditorUndo.KeepsBefore) return;
            var now = known.ConvertAll(v => v.field.GetValue(v.owner));
            foreach (Value v in known) v.field.SetValue(v.owner, v.value);
            try { begun = EditorUndo.Before(part); }
            finally { for (int i = 0; i < now.Count; i++) known[i].field.SetValue(known[i].owner, now[i]); }
        }

        /// <summary>The change has come to rest.</summary>
        public void End()
        {
            begun = false;
            EditorUndo.After(part);
        }
    }
}
