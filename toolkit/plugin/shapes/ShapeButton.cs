// The button on the editor's toolbar (KSP's application launcher, where other mods have theirs) that opens the shape window, and what draws it.
// While the window is open it follows the player: a procedural part that is placed or picked up is shown in it.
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
            ProfileEditor.Close();
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            Texture2D picture = GameDatabase.Instance.GetTexture(Picture, false);
            if (picture == null) Debug.LogWarning("[KerbachShapes] " + Picture + " is missing");
            pressed = false;
            button = ApplicationLauncher.Instance.AddModApplication(ProfileEditor.OpenAny, ProfileEditor.Close, null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH, picture != null ? picture : Texture2D.whiteTexture);
        }

        void Forget() { button = null; }

        void Follow(ConstructionEventType what, Part part)
        {
            if (part == null) return;
            // a new mirrored copy arrives with the same sideways offsets as its original: turn them round
            if (what == ConstructionEventType.PartAttached && part.symMethod == SymmetryMethod.Mirror && part.symmetryCounterparts.Count > 0)
            {
                var placed = part.Modules.GetModule<KerbachProceduralFuselage>();
                if (placed != null && placed.IsSideways) placed.Edited();
            }
            if (!ProfileEditor.IsOpen) return;
            if (what != ConstructionEventType.PartPicked && what != ConstructionEventType.PartAttached && what != ConstructionEventType.PartDropped) return;
            var module = part.Modules.GetModule<KerbachProceduralFuselage>();
            if (module != null) ProfileEditor.Open(module);
        }

        // the window can also be opened from a part's menu and closed by its own X: the button shows which it is
        void Update()
        {
            if (button == null || pressed == ProfileEditor.IsOpen) return;
            pressed = ProfileEditor.IsOpen;
            if (pressed) button.SetTrue(false); else button.SetFalse(false);
        }

        void OnGUI() { ProfileEditor.Draw(); }
    }
}
