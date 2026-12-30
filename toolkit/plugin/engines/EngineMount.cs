// One mount, many engines: the parts list shows an empty propeller engine mount and an empty jet engine mount, and their window (EngineWindow.cs) puts any engine there.
// Every engine stays a part of its own, with its own name, tags, cost, weight and research, so strategy mods and saved craft see ordinary parts.
// Without this plugin the parts list simply shows every engine by itself. Build: build.sh. The same idea for guns: ../guns.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KSP.UI.Screens;
using UnityEngine;

[assembly: AssemblyTitle("KerbachEngines")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    /// <summary>On the empty mounts and on every engine that fits them; toolkit/engine_choices.py writes it. The fields are what the window shows; none changes the engine.</summary>
    public class KerbachEngineMount : PartModule
    {
        [KSPField] public string family = "";           // propeller or jet: they attach by different ends
        [KSPField] public bool empty;
        [KSPField] public string layout = "";           // one of EngineWindow.Layouts
        [KSPField] public int cylinders;
        [KSPField] public string cooling = "";
        [KSPField] public float power;                  // horsepower for takeoff
        [KSPField] public int picture = -1;
        [KSPField] public bool designed;                // made in the designer window: never in the list of finished engines

        public override void OnStart(StartState state) { if (designed) Events["ChooseEngine"].guiName = "Design engine"; }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Choose engine")]
        public void ChooseEngine() { EngineWindow.Open(part); }
    }

    public static class EngineRack
    {
        const string FilterName = "KerbachEngineMounts";
        static EditorPartListFilter<AvailablePart> filter;
        static Dictionary<string, AvailablePart> mounts;            // by family
        static Dictionary<string, string> hidden;                   // engine to its family
        static HashSet<string> never;                               // the designer's own parts and those that only unlock its options

        // what a new engine takes over from the old one. The cowl's bend fits, because it is measured from the joint. Not the paint: every engine has its own.
        static readonly Dictionary<string, string[]> Carried = new Dictionary<string, string[]> {
            { "ModulePartVariants", new[] { "selectedVariant" } }, { "KerbachFittedCowl", new[] { "outline" } }, { "ModuleEnginesFX", new string[0] } };

        public static KerbachEngineMount On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachEngineMount>(); }

        static KerbachEngineMount In(AvailablePart part) { return part == null || part.partPrefab == null || part.partConfig == null ? null : On(part.partPrefab); }

        /// <summary>All engines of a family, weakest first, with those that can't be had yet marked.</summary>
        public static List<PartChoice> Engines(string family)
        {
            var engines = new List<PartChoice>();
            foreach (AvailablePart part in PartLoader.LoadedPartsList)
            {
                KerbachEngineMount mount = In(part);
                if (mount == null || mount.empty || mount.designed || mount.family != family) continue;
                float thrust = 0;
                foreach (ConfigNode module in part.partConfig.GetNodes("MODULE"))
                {
                    float one = 0;
                    if ((module.GetValue("name") ?? "").StartsWith("ModuleEngines") && module.TryGetValue("maxThrust", ref one)) thrust = Mathf.Max(thrust, one);
                }
                PartChoice engine = EngineWindow.Describe(part.name, part.title, part.tags, mount.layout, mount.cylinders, mount.cooling, mount.power, thrust, part.partPrefab.mass, part.cost, mount.picture);
                engine.part = part; engine.blocked = Blocked(part);
                engines.Add(engine);
            }
            engines = EngineWindow.Sorted(engines);
            // the player's own designs first
            int place = 0;
            if (family == "propeller")
                foreach (var preset in EngineDesigner.Presets())
                {
                    Design.EngineDesign d = Design.EngineDesign.Parse(preset.Value); Design.EngineFigures f = d.Figures(); string name = Design.EngineFamily.PartName(d.layout, d.era);
                    PartChoice own = EngineWindow.Describe("preset " + preset.Key, preset.Key, "ke_engine " + Catalog.Eras[d.era].word, d.layout, d.Cylinders, d.liquid == 1 ? "liquid-cooled" : "air-cooled", f.horsepower, f.thrust, f.tonnes, f.cost, -1);
                    own.about = "Your design · " + own.about; own.design = d.ToString(); own.blocked = Blocked(name);
                    engines.Insert(place++, own);
                }
            return engines;
        }

        /// <summary>The same by name, as in a .cfg. A part that isn't installed blocks nothing.</summary>
        public static string Blocked(string name)
        {
            AvailablePart part = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            return part == null ? null : Blocked(part);
        }

        // Asks the parts list itself, so that research, money and any other mod's rules count for an engine as for every part.
        // KSP's rootPartsOnly doesn't: in an empty hangar it greys out every part that can't come first.
        static string Blocked(AvailablePart part)
        {
            if (EditorPartList.Instance == null) return null;
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters)
                if (rule.ID != FilterName && !rule.FilterCriteria(part)) return "Not available yet";
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.GreyoutFilters)
                if (rule.ID != "rootPartsOnly" && !rule.FilterCriteria(part)) return string.IsNullOrEmpty(rule.criteriaFailMessage) ? "Not available yet" : rule.criteriaFailMessage;
            return null;
        }

        // ---- the parts list

        static bool? single;
        static string SettingsFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/engines.cfg"); } }

        /// <summary>The player wants every engine in the parts list as well.</summary>
        public static bool Single
        {
            get
            {
                if (single == null)
                {
                    ConfigNode file = File.Exists(SettingsFile) ? ConfigNode.Load(SettingsFile) : null;
                    bool on = false;
                    if (file != null) bool.TryParse(file.GetValue("singleEngines") ?? "", out on);
                    single = on;
                }
                return single.Value;
            }
            set
            {
                single = value;
                var file = new ConfigNode();
                file.AddValue("singleEngines", value);
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile));
                file.Save(SettingsFile);
                if (EditorPartList.Instance != null) EditorPartList.Instance.Refresh();
            }
        }

        /// <summary>Takes the single engines out of the parts list. An engine stays there if its mount can't be had, so none is ever out of reach.</summary>
        public static void Tidy()
        {
            mounts = new Dictionary<string, AvailablePart>(); hidden = new Dictionary<string, string>(); never = new HashSet<string>();
            foreach (AvailablePart part in PartLoader.LoadedPartsList)
            {
                KerbachEngineMount mount = In(part);
                if (part.name.StartsWith("kerbachOption") || mount != null && mount.designed) { never.Add(part.name); continue; }
                if (mount == null) continue;
                if (mount.empty) mounts[mount.family] = part; else hidden[part.name] = mount.family;
            }
            filter = new EditorPartListFilter<AvailablePart>(FilterName, Shown);
            EditorPartList.Instance.ExcludeFilters.AddFilter(filter);
            EditorPartList.Instance.Refresh();
        }

        static bool Shown(AvailablePart part)
        {
            string family; AvailablePart mount;
            if (part != null && never.Contains(part.name)) return false;
            return part == null || Single || !hidden.TryGetValue(part.name, out family) || !mounts.TryGetValue(family, out mount) || Blocked(mount) != null;
        }

        public static void Untidy()
        {
            if (filter != null && EditorPartList.Instance != null) EditorPartList.Instance.ExcludeFilters.RemoveFilter(filter);
            filter = null;
        }

        // ---- the craft

        /// <summary>Puts another engine in the place of this part and its symmetry copies. Returns what stands there now, or null with the reason in message.
        /// The craft is written down, changed and read again by way of the editor's own undo (../undo/UndoStep.cs), so Ctrl+Z brings the old engine back.</summary>
        public static Part Exchange(Part part, PartChoice engine, out string message) { return Exchange(part, engine.name, engine.part.partConfig, null, out message); }

        /// <summary>The same with a .cfg of its own and the settings of one of its modules.</summary>
        public static Part Exchange(Part part, string name, ConfigNode config, ConfigNode settings, out string message)
        {
            EditorLogic editor = EditorLogic.fetch;
            message = "";
            if (EditorLogic.SelectedPart != null) { message = "Put down the part you are holding first."; return null; }
            int place = editor.ship.parts.IndexOf(part);
            if (place < 0) { message = "Attach the mount to your craft first."; return null; }
            if (!EditorUndo.CanExchange) { message = "This version of KSP can't change the engine here."; return null; }

            var places = new List<int> { place };
            foreach (Part copy in part.symmetryCounterparts) { int at = editor.ship.parts.IndexOf(copy); if (at >= 0 && !places.Contains(at)) places.Add(at); }
            ConfigNode before = editor.ship.SaveShip(), after = before.CreateCopy();
            string problem = CraftEdit.Exchange(after, places, name, config, Carried);
            if (problem != null) { message = problem; return null; }
            if (settings != null) { ConfigNode[] parts = after.GetNodes("PART"); foreach (int at in places) parts[at].AddNode(settings.CreateCopy()); }

            EditorUndo.Exchange(before, after);
            return place < editor.ship.parts.Count ? editor.ship.parts[place] : null;
        }

        public static List<PartLook> Looks(Part part)
        {
            var looks = new List<PartLook>();
            if (part != null && part.variants != null) foreach (PartVariant one in part.variants.variantList) looks.Add(new PartLook { name = one.Name, title = one.DisplayName });
            return looks;
        }

        public static string Look(Part part) { return part == null || part.variants == null || part.variants.SelectedVariant == null ? "" : part.variants.SelectedVariant.Name; }

        public static void SetLook(Part part, string look)
        {
            bool onCraft = EditorLogic.fetch.ship.parts.Contains(part);
            if (onCraft) EditorUndo.Before(part);
            foreach (Part one in new List<Part>(part.symmetryCounterparts) { part }) if (one.variants != null && one.variants.HasVariant(look)) one.variants.SetVariant(look);
            if (onCraft) EditorUndo.After(part);
        }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachEngineButton : MonoBehaviour
    {
        const string Picture = "KerbachEngineering/Parts/engine_button";
        ApplicationLauncherButton button;
        bool pressed, tidy;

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
            EngineWindow.Close(); EngineWindow.Forget(); EngineDesigner.Forget();
            EngineRack.Untidy();
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            Texture2D picture = GameDatabase.Instance.GetTexture(Picture, false);
            pressed = false;
            button = ApplicationLauncher.Instance.AddModApplication(() => EngineWindow.Open(null), EngineWindow.Close, null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH, picture != null ? picture : Texture2D.whiteTexture);
        }

        void Forget() { button = null; }

        void Follow(ConstructionEventType what, Part part)
        {
            KerbachEngineMount mount = EngineRack.On(part);
            if (mount == null) return;
            // a new, empty mount asks for its engine; otherwise an open window follows the part in hand
            if ((mount.empty && what == ConstructionEventType.PartAttached) || (EngineWindow.IsOpen && (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped))) EngineWindow.Open(part);
        }

        void Update()
        {
            if (!tidy && EditorPartList.Instance != null && PartLoader.Instance != null) { tidy = true; EngineRack.Tidy(); }
            EngineWindow.Update();
            if (button == null || pressed == EngineWindow.IsOpen) return;
            pressed = EngineWindow.IsOpen;
            if (pressed) button.SetTrue(false); else button.SetFalse(false);
        }

        void OnGUI() { EngineWindow.Draw(); }
    }
}
