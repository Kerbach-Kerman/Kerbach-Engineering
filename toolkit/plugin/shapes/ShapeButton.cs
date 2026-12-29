// The button on the editor's toolbar (KSP's application launcher, where other mods have theirs) that opens the shape window, and what draws it.
// Which window belongs to which part is in ShapeTools.cs. While one is open it follows the player: a procedural part that is placed or picked up is shown in it.
using System.Collections;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachShapeButton : MonoBehaviour
    {
        const string Picture = "KerbachEngineering/Shapes/shape_button";

        ApplicationLauncherButton button;
        bool pressed;

        void Start()
        {
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Add(Forget);
            GameEvents.onEditorPartEvent.Add(Follow);
            if (ApplicationLauncher.Ready) AddButton();
        }

        void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            GameEvents.onGUIApplicationLauncherDestroyed.Remove(Forget);
            GameEvents.onEditorPartEvent.Remove(Follow);
            ShapeTools.Close();
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            Texture2D picture = GameDatabase.Instance.GetTexture(Picture, false);
            if (picture == null) Debug.LogWarning("[KerbachShapes] " + Picture + " is missing");
            pressed = false;
            button = ApplicationLauncher.Instance.AddModApplication(ShapeTools.OpenAny, ShapeTools.Close, null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH, picture != null ? picture : Texture2D.whiteTexture);
        }

        void Forget() { button = null; }

        void Follow(ConstructionEventType what, Part part)
        {
            ShapeTool tool = ShapeTools.For(part);
            if (tool == null) return;
            if (what == ConstructionEventType.PartAttached) StartCoroutine(Attached(part));
            if (!ShapeTools.IsOpen) return;
            if (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped) tool.Open(part);
        }

        // a frame later, when KSP is done attaching it
        IEnumerator Attached(Part part)
        {
            yield return null;
            ShapeTool tool = ShapeTools.For(part);
            if (tool == null) yield break;
            UndoStep.Joined = true;                                         // what follows from attaching a part is undone together with it
            try { tool.Attached(part); } finally { UndoStep.Joined = false; }
        }

        // the window can also be opened from a part's menu and closed by its own X: the button shows which it is
        void Update()
        {
            ShapeTools.Update();
            if (button == null || pressed == ShapeTools.IsOpen) return;
            pressed = ShapeTools.IsOpen;
            if (pressed) button.SetTrue(false); else button.SetFalse(false);
        }

        void OnGUI() { ShapeTools.Draw(); }
    }
}
