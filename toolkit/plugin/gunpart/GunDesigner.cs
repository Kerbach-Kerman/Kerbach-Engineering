// Ties the designer window (../designer/DesignerWindow.cs) to the gun on the craft, keeps the player's presets, and shows only one gun part in the parts list.
// Another era, or a mount instead of fixed guns, is another part (one set of tags and one place in the tech tree for each), so there the part is exchanged, as with the engines (../engines/EngineDesigner.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbachEngineering.Design;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachEngineering
{
    public static class GunDesigner
    {
        static Part target;
        static uint craftId;
        static float looked = -1;

        public static readonly DesignerWindow Window = new DesignerWindow(0x4B454755, "KerbachGunDesigner") {
            family = GunFamily.One, now = () => { KerbachDesignedGun gun = On(target); return gun == null ? null : gun.design; }, take = Take, stuck = (key, value) => null, locked = Blocked, undo = Undo,
            presets = () => Presets().ConvertAll(p => p.Key), save = Save, delete = name => Save(name, null) };

        static GunDesigner() { GunFamily.One.Own = Presets; }

        public static KerbachDesignedGun On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachDesignedGun>(); }

        public static void Open(Part part)
        {
            if (On(part) == null) return;
            if (part != target) Window.changes = 0;
            target = part; craftId = part.craftID;
            foreach (Part one in new List<Part>(part.symmetryCounterparts) { part }) if (On(one) != null) On(one).asked = true;
            Window.Open();
        }

        static string Take(string design)
        {
            KerbachDesignedGun gun = On(target);
            if (gun == null) return null;
            string said; design = GunFamily.One.Allowed(design, Blocked, out said); GunDesign d = GunDesign.Parse(design);
            string no = GunFamily.One.Refuse(gun.design, design); if (no != null) return no;
            if (d.era == gun.era && GunFamily.Kind(d) == gun.kind) { gun.Take(design); return said; }
            string message; Part now = Exchange(target, d, out message);
            if (now == null) return message;
            target = now; craftId = now.craftID; return said;
        }

        // what BDArmory's weapon keeps that still makes sense: the player's own choices, not the figures
        static readonly Dictionary<string, string[]> Carried = new Dictionary<string, string[]> { { "ModuleWeapon", new[] { "shortName", "weaponChannel", "useThisWeaponForAim", "BurstOverride", "FireAngleOverride" } }, { "ModuleTurret", new[] { "yawStandbyAngle" } }, { "KerbachTurretFairing", new[] { "follow" } } };

        static Part Exchange(Part part, GunDesign d, out string message)
        {
            EditorLogic editor = EditorLogic.fetch; message = null; string name = GunFamily.PartName(d).Replace('_', '.');
            AvailablePart kind = PartLoader.getPartInfoByName(name);
            if (kind == null || kind.partConfig == null) { message = "The part " + name + " is missing"; return null; }
            if (EditorLogic.SelectedPart != null) { message = "Put down the part you are holding first."; return null; }
            int place = editor.ship.parts.IndexOf(part);
            if (place < 0) { message = "Attach the gun to your craft first."; return null; }
            if (!EditorUndo.CanExchange) { message = "This version of KSP can't exchange the gun here."; return null; }
            var places = new List<int> { place };
            foreach (Part copy in part.symmetryCounterparts) { int at = editor.ship.parts.IndexOf(copy); if (at >= 0 && !places.Contains(at)) places.Add(at); }
            ConfigNode before = editor.ship.SaveShip(), after = before.CreateCopy();
            message = CraftEdit.Exchange(after, places, name, kind.partConfig, Carried);
            if (message != null) return null;
            var settings = new ConfigNode("MODULE"); settings.AddValue("name", "KerbachDesignedGun"); settings.AddValue("design", d.ToString()); settings.AddValue("asked", "True"); settings.AddValue("named", On(part).named);
            ConfigNode[] parts = after.GetNodes("PART"); foreach (int at in places) parts[at].AddNode(settings.CreateCopy());
            EditorUndo.Exchange(before, after);
            return place < editor.ship.parts.Count ? editor.ship.parts[place] : null;
        }

        static void Undo() { EditorUndo.Back(); Find(); }

        // the target may have been made anew by an undo
        static void Find()
        {
            if (target != null || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts) if (part.craftID == craftId && On(part) != null) { target = part; return; }
        }

        public static void Update()
        {
            if (!Window.open) return;
            if (Time.realtimeSinceStartup - looked > .5f) { looked = Time.realtimeSinceStartup; Find(); }
            Window.Update();
        }

        public static void Forget() { target = null; craftId = 0; Window.Close(); Window.Forget(); }

        // ---- research, and the parts list

        const string FilterName = "KerbachGunDesigner";
        static EditorPartListFilter<AvailablePart> filter;

        /// <summary>Why a part can't be had yet, or null. Asks the parts list itself, so research and any other mod's rules count. Two kinds don't: our own filters, which only tidy the list, and KSP's rootPartsOnly, which in an empty hangar greys out every part that can't come first.</summary>
        public static string Blocked(string name)
        {
            AvailablePart part = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (part == null || EditorPartList.Instance == null) return null;
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters) if (!rule.ID.StartsWith("Kerbach") && !rule.FilterCriteria(part)) return "Not available yet";
            foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.GreyoutFilters) if (rule.ID != "rootPartsOnly" && !rule.FilterCriteria(part)) return string.IsNullOrEmpty(rule.criteriaFailMessage) ? "Not available yet" : rule.criteriaFailMessage;
            return null;
        }

        /// <summary>Of the five eras' parts the list shows one, Late WWII or the nearest that can be had: a gun, and a turret with a gunner. The mounts without one come from the window.</summary>
        public static void Tidy()
        {
            var names = new Dictionary<string, int>(); for (int e = 0; e < 5; e++) for (int k = 0; k < 5; k++) names[GunFamily.PartName(e, k).Replace('_', '.')] = 10 * k + e;
            filter = new EditorPartListFilter<AvailablePart>(FilterName, part => {
                int which; if (part == null) return true; if (part.name.StartsWith("kerbachOption")) return false; if (!names.TryGetValue(part.name, out which)) return true;
                int kind = which / 10; return (kind == 0 || kind == 2) && which % 10 == Enumerable.Range(0, 5).OrderBy(e => Math.Abs(e - 3)).ThenBy(e => e).Where(e => Blocked(GunFamily.PartName(e, kind)) == null).DefaultIfEmpty(3).First(); });
            EditorPartList.Instance.ExcludeFilters.AddFilter(filter); EditorPartList.Instance.Refresh();
        }

        public static void Untidy() { if (filter != null && EditorPartList.Instance != null) EditorPartList.Instance.ExcludeFilters.RemoveFilter(filter); filter = null; }

        // ---- the player's own presets, in the same file as the engines'

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/designs.cfg"); } }
        static ConfigNode Saved() { return (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode(); }
        static List<KeyValuePair<string, string>> presets;

        static List<KeyValuePair<string, string>> Presets()
        {
            return presets ?? (presets = Saved().GetNodes("GUN").Select(n => new KeyValuePair<string, string>(n.GetValue("name") ?? "", n.GetValue("design") ?? "")).Where(p => p.Key != "").ToList());
        }

        // design null: takes it away
        static void Save(string name, string design)
        {
            name = new string(name.Where(c => "{}=/\\".IndexOf(c) < 0).ToArray()).Trim();       // these would break the file
            if (name == "") return;
            ConfigNode old = Saved(), file = new ConfigNode();
            foreach (ConfigNode n in old.GetNodes()) if (n.name != "GUN" || n.GetValue("name") != name) file.AddNode(n);
            if (design != null) { ConfigNode n = file.AddNode("GUN"); n.AddValue("name", name); n.AddValue("design", design); }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile)); file.Save(SavedFile); presets = null; Window.Forget();
        }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachGunDesignerHost : MonoBehaviour
    {
        bool tidy;
        void Start() { GameEvents.onEditorPartEvent.Add(Follow); }
        void OnDestroy() { GameEvents.onEditorPartEvent.Remove(Follow); GunDesigner.Forget(); GunDesigner.Untidy(); }

        void Follow(ConstructionEventType what, Part part)
        {
            KerbachDesignedGun gun = GunDesigner.On(part); if (gun == null) return;
            // a new gun asks for its design; otherwise an open window follows the gun in hand
            if (what == ConstructionEventType.PartAttached && !gun.asked || GunDesigner.Window.open && (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped)) GunDesigner.Open(part);
        }

        void Update()
        {
            if (!tidy && EditorPartList.Instance != null && PartLoader.Instance != null) { tidy = true; GunDesigner.Tidy(); }
            GunDesigner.Update();
        }

        void OnGUI() { GunDesigner.Window.Draw(); }
    }
}
