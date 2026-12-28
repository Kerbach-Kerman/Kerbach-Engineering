// One mount, many guns. The parts list shows only the empty mount; its window (GunWindow.cs) puts any gun of the same family on it, or changes the one there.
// Every gun stays a part of its own, with its own name, tags, cost, weight and research, so BDArmory, strategy mods and saved craft see ordinary parts.
// Without this plugin the parts list simply shows every gun by itself. Build: build.sh.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KSP.UI.Screens;
using UnityEngine;

[assembly: AssemblyTitle("KerbachGuns")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    /// <summary>On the empty mount and on every gun that fits it. The fields are what the window shows; none of them changes the gun.</summary>
    public class KerbachGunMount : PartModule
    {
        [KSPField] public string family = "";           // guns and mounts with the same word belong together
        [KSPField] public bool empty;                   // the mount without a gun
        [KSPField] public float caliber;                // mm
        [KSPField] public string shells = "", boxes = "";
        [KSPField] public string pictures = "";         // a sheet of side views, two across
        [KSPField] public int picture = -1, pictureRows = 8;

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Choose gun")]
        public void ChooseGun() { GunWindow.Open(part); }
    }

    /// <summary>What the window needs to know about one gun.</summary>
    public class GunInfo
    {
        public string name, title, era = "", country = "", shells, boxes, pictures, blocked;    // blocked: why it can't be had now, or null
        public float caliber, rate, turns, low, high, tonnes, cost;
        public int rounds, picture, pictureRows;
        public AvailablePart part;

        static readonly string[,] Eras = { { "ke_ww1", "WWI" }, { "ke_interwar", "Interwar" }, { "ke_ww2early", "WWII, early" }, { "ke_ww2late", "WWII, late" }, { "ke_postwar", "Postwar" } };
        static readonly string[,] Countries = { { "ke_us", "USA" }, { "ke_uk", "Britain" }, { "ke_de", "Germany" }, { "ke_ussr", "USSR" }, { "ke_fr", "France" }, { "ke_it", "Italy" }, { "ke_jp", "Japan" } };

        public GunInfo() { }
        public GunInfo(AvailablePart part, KerbachGunMount mount)
        {
            this.part = part; name = part.name; title = part.title; cost = part.cost; tonnes = part.partPrefab.mass;
            caliber = mount.caliber; shells = mount.shells; boxes = mount.boxes; pictures = mount.pictures; picture = mount.picture; pictureRows = mount.pictureRows;
            // the part's own field: in KSP (2026-12-28) partConfig gave no country
            string[] words = (part.tags ?? "").Split(' ');
            era = Words(Eras, words); country = Words(Countries, words);
            foreach (ConfigNode module in part.partConfig.GetNodes("MODULE"))
            {
                string kind = module.GetValue("name");
                if (kind == "ModuleWeapon") module.TryGetValue("roundsPerMinute", ref rate);
                if (kind == "ModuleTurret") { module.TryGetValue("yawSpeedDPS", ref turns); module.TryGetValue("minPitch", ref low); module.TryGetValue("maxPitch", ref high); }
            }
            float amount = 0;
            ConfigNode ammo = part.partConfig.GetNode("RESOURCE");
            if (ammo != null) ammo.TryGetValue("amount", ref amount);
            rounds = Mathf.RoundToInt(amount);
        }

        static string Words(string[,] table, string[] words)
        {
            var found = new List<string>();
            for (int i = 0; i < table.GetLength(0); i++) if (words.Contains(table[i, 0])) found.Add(table[i, 1]);
            return string.Join(", ", found.ToArray());
        }
    }

    /// <summary>The guns known to the game, and changing one for another on the craft in the editor.</summary>
    public static class GunRack
    {
        const string FilterName = "KerbachGunMounts";
        static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        static EditorPartListFilter<AvailablePart> filter;
        static Dictionary<string, AvailablePart> mounts;            // by family
        static Dictionary<string, string> hidden;                   // gun to its family

        public static KerbachGunMount On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachGunMount>(); }

        static KerbachGunMount In(AvailablePart part) { return part == null || part.partPrefab == null || part.partConfig == null ? null : On(part.partPrefab); }

        /// <summary>All guns of a family, smallest first, with those that can't be had yet marked.</summary>
        public static List<GunInfo> Guns(string family)
        {
            var guns = new List<GunInfo>();
            foreach (AvailablePart part in PartLoader.LoadedPartsList)
            {
                KerbachGunMount mount = In(part);
                if (mount == null || mount.empty || mount.family != family) continue;
                guns.Add(new GunInfo(part, mount) { blocked = Blocked(part) });
            }
            return guns.OrderBy(g => g.caliber).ThenBy(g => g.tonnes).ToList();
        }

        // Asks the parts list itself, so that research, money and any other mod's rules count for a gun as for every part.
        static string Blocked(AvailablePart part)
        {
            if (EditorPartList.Instance == null) return null;
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters)
                if (rule.ID != FilterName && !rule.FilterCriteria(part)) return "Not available yet";
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.GreyoutFilters)
                if (!rule.FilterCriteria(part)) return string.IsNullOrEmpty(rule.criteriaFailMessage) ? "Not available yet" : rule.criteriaFailMessage;
            return null;
        }

        /// <summary>Takes the single guns out of the parts list. A gun stays there if its mount can't be had, so none is ever out of reach.</summary>
        public static void Tidy()
        {
            mounts = new Dictionary<string, AvailablePart>(); hidden = new Dictionary<string, string>();
            foreach (AvailablePart part in PartLoader.LoadedPartsList)
            {
                KerbachGunMount mount = In(part);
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
            return part == null || !hidden.TryGetValue(part.name, out family) || !mounts.TryGetValue(family, out mount) || Blocked(mount) != null;
        }

        public static void Untidy()
        {
            if (filter != null && EditorPartList.Instance != null) EditorPartList.Instance.ExcludeFilters.RemoveFilter(filter);
            filter = null;
        }

        /// <summary>Puts another gun in the place of this part and its symmetry copies. Returns what stands there now, or null with the reason in message.
        /// The craft is written down, changed and read again, the way the editor's own undo does it, so Ctrl+Z brings the old gun back.</summary>
        public static Part Exchange(Part part, GunInfo gun, out string message)
        {
            EditorLogic editor = EditorLogic.fetch;
            message = "";
            if (EditorLogic.SelectedPart != null) { message = "Put down the part you are holding first."; return null; }
            int place = editor.ship.parts.IndexOf(part);
            if (place < 0) { message = "Attach the mount to your craft first."; return null; }
            FieldInfo level = typeof(EditorLogic).GetField("undoLevel", Private);
            MethodInfo restore = typeof(EditorLogic).GetMethod("RestoreState", Private);
            if (level == null || restore == null) { message = "This version of KSP can't change the gun here."; return null; }

            var places = new List<int> { place };
            foreach (Part copy in part.symmetryCounterparts) { int at = editor.ship.parts.IndexOf(copy); if (at >= 0 && !places.Contains(at)) places.Add(at); }
            ConfigNode before = editor.ship.SaveShip(), after = before.CreateCopy();
            GunSwap.Exchange(after, places, gun.name, gun.part.partConfig);

            List<ConfigNode> steps = ShipConstruction.backups;
            int now = (int)level.GetValue(editor);
            if (now < 1 || now > steps.Count) { editor.SetBackup(); now = (int)level.GetValue(editor); }
            steps[now - 1] = before;                                                    // with what was set in menus since the last step
            if (steps.Count > now) steps.RemoveRange(now, steps.Count - now);
            if (now > 1 && now >= GameSettings.EDITOR_UNDO_REDO_LIMIT) { steps.RemoveAt(0); level.SetValue(editor, now - 1); }
            steps.Add(after);
            restore.Invoke(editor, new object[] { 1 });
            return place < editor.ship.parts.Count ? editor.ship.parts[place] : null;
        }

        /// <summary>Shield or bare, on the gun and its symmetry copies.</summary>
        public static void Look(Part part, string look)
        {
            foreach (Part one in new List<Part>(part.symmetryCounterparts) { part }) if (one.variants != null && one.variants.HasVariant(look)) one.variants.SetVariant(look);
            if (EditorLogic.fetch.ship.parts.Contains(part)) EditorLogic.fetch.SetBackup();
        }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachGunButton : MonoBehaviour
    {
        const string Picture = "KerbachEngineering/Parts/gun_button";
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
            GunWindow.Close(); GunWindow.Forget();
            GunRack.Untidy();
            if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button);
            button = null;
        }

        void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null) return;
            Texture2D picture = GameDatabase.Instance.GetTexture(Picture, false);
            pressed = false;
            button = ApplicationLauncher.Instance.AddModApplication(() => GunWindow.Open(null), GunWindow.Close, null, null, null, null,
                ApplicationLauncher.AppScenes.VAB | ApplicationLauncher.AppScenes.SPH, picture != null ? picture : Texture2D.whiteTexture);
        }

        void Forget() { button = null; }

        void Follow(ConstructionEventType what, Part part)
        {
            KerbachGunMount mount = GunRack.On(part);
            if (mount == null) return;
            // a new, empty mount asks for its gun; otherwise an open window follows the part in hand
            if ((mount.empty && what == ConstructionEventType.PartAttached) || (GunWindow.IsOpen && (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped))) GunWindow.Open(part);
        }

        void Update()
        {
            if (!tidy && EditorPartList.Instance != null && PartLoader.Instance != null) { tidy = true; GunRack.Tidy(); }
            GunWindow.Update();
            if (button == null || pressed == GunWindow.IsOpen) return;
            pressed = GunWindow.IsOpen;
            if (pressed) button.SetTrue(false); else button.SetFalse(false);
        }

        void OnGUI() { GunWindow.Draw(); }
    }
}
