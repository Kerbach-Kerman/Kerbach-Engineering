// The shape windows of the procedural parts, one kind of part each. Only one is open at a time; the toolbar button (ShapeButton.cs) opens the one that
// fits the craft. A new kind of part adds a ShapeTool to the list below, and nothing else in the shared files.
using UnityEngine;

namespace KerbachEngineering
{
    public abstract class ShapeTool
    {
        public abstract bool IsOpen { get; }
        /// <summary>Whether this window shapes this part.</summary>
        public abstract bool Takes(Part part);
        /// <summary>Opens the window for this part, or turns it to it; null = the part shown last, or the first on the craft.</summary>
        public abstract void Open(Part part);
        public abstract void Close();
        /// <summary>Called from OnGUI, also while the window is closed.</summary>
        public abstract void Draw();
        /// <summary>A part of its kind was attached a frame ago.</summary>
        public virtual void Attached(Part part) { }
    }

    public static class ShapeTools
    {
        static readonly ShapeTool[] All = { new FuselageTool(), new WingTool(), new ControlTool(), new GearTool(), new FloatTool() };
        static ShapeTool last;

        public static bool IsOpen { get { return System.Array.Exists(All, t => t.IsOpen); } }
        public static ShapeTool For(Part part) { return part == null ? null : System.Array.Find(All, t => t.Takes(part)); }

        /// <summary>From the toolbar: the window used last if the craft has such a part, else that of the first procedural part on it.</summary>
        public static void OpenAny()
        {
            ShapeTool first = null;
            if (EditorLogic.fetch != null && EditorLogic.fetch.ship != null)
                foreach (Part part in EditorLogic.fetch.ship.parts)
                {
                    ShapeTool tool = For(part);
                    if (tool == null) continue;
                    if (first == null) first = tool;
                    if (tool == last) { first = tool; break; }
                }
            (first ?? last ?? All[0]).Open(null);
        }

        public static void Close() { foreach (ShapeTool tool in All) if (tool.IsOpen) tool.Close(); }

        public static void Draw()
        {
            // the settings as they are before this window changes one, for Ctrl+Z
            if (ProfileEditor.Target != null) ProfileEditor.Target.Undo.Remember();
            if (WingEditor.Target != null) WingEditor.Target.Undo.Remember();
            if (ControlEditor.Target != null) ControlEditor.Target.Undo.Remember();
            if (GearEditor.Target != null) GearEditor.Target.Undo.Remember();
            if (FloatEditor.Target != null) FloatEditor.Target.Undo.Remember();
            foreach (ShapeTool tool in All) tool.Draw();
        }

        /// <summary>Every frame: when a second window opens, the first one closes.</summary>
        public static void Update()
        {
            foreach (ShapeTool tool in All)
            {
                if (!tool.IsOpen || tool == last) continue;
                if (last != null && last.IsOpen) last.Close();
                last = tool;
            }
        }
    }

    class FuselageTool : ShapeTool
    {
        public override bool IsOpen { get { return ProfileEditor.IsOpen; } }
        public override bool Takes(Part part) { return part.Modules.GetModule<KerbachProceduralFuselage>() != null; }
        public override void Open(Part part) { if (part == null) ProfileEditor.OpenAny(); else ProfileEditor.Open(part.Modules.GetModule<KerbachProceduralFuselage>()); }
        public override void Close() { ProfileEditor.Close(); }
        public override void Draw() { ProfileEditor.Draw(); }
        public override void Attached(Part part)
        {
            var module = part.Modules.GetModule<KerbachProceduralFuselage>();
            // a new mirrored copy arrives with the same sideways offsets as its original: turn them round
            if (part.symMethod == SymmetryMethod.Mirror && part.symmetryCounterparts.Count > 0 && module.IsSideways) module.Edited();
            ProfileEditor.Attached(module);
        }
    }
}
