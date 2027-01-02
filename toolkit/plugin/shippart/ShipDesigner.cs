// Ties the designer window (../designer/DesignerWindow.cs) to the ship on the craft, keeps the player's presets, and lists the saved aircraft for the hangar tabs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KerbachEngineering.Design;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public static class ShipDesigner
    {
        static Part target; static uint craftId; static float looked = -1, asked = -1, counted = -1; static ShipConstruct ship; static int since;

        public static readonly DesignerWindow Window = new DesignerWindow(0x4B455356, "KerbachShipDesigner") {
            family = ShipKinds.One, now = () => { KerbachShip s = On(target); return s == null ? null : s.design; }, take = Take, stuck = (key, value) => null, locked = name => Research.Blocked(name), undo = Undo,
            presets = () => Presets().ConvertAll(p => p.Key), save = Save, delete = name => Save(name, null),
            action = "Put the guns on deck", act = () => { KerbachShip s = On(target); return s == null ? null : Assemble(s, false) ?? Window.message; } };

        // each kind sees only the presets of its own
        static ShipDesigner() { foreach (ShipKind k in ShipKind.All) { string key = k.Key; k.Lists(() => Presets().FindAll(p => ShipKind.KeyOf(p.Value) == key), () => Aircraft); } }

        public static KerbachShip On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachShip>(); }
        public static void Open(Part part)
        {
            if (On(part) == null) return; if (part != target) Window.changes = 0; target = part; craftId = part.craftID; Window.Open();
        }
        static string Take(string design) { KerbachShip s = On(target); if (s != null) s.Take(design, s.paint); return null; }
        static void Undo() { EditorUndo.Back(); Find(); }

        // ---- her guns: parts of their own, which the window puts on deck and takes off again. Works on the craft's text and lets KSP load that, as the tank designer does (../tankpart/TankDesigner.cs)

        static readonly FieldInfo level = typeof(EditorLogic).GetField("undoLevel", BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        /// <summary>After a change of the design: are other guns needed? Then the craft is loaded anew with them, and one Ctrl+Z takes back both. False: nothing was done.</summary>
        public static bool Refit(KerbachShip s)
        {
            EditorLogic editor = EditorLogic.fetch; if (editor == null || editor.ship == null || level == null || ShipConstruction.backups == null) return false; string no = Assemble(s, true); if (no == null) return true; if (no != "") Debug.LogWarning("[KerbachShips] the guns were not changed: " + no); return false;
        }

        /// <summary>Puts on deck what the design wants and takes off what it doesn't. Returns null, or why it can't be done; "": nothing to do (after a change only).</summary>
        static string Assemble(KerbachShip s, bool change)
        {
            EditorLogic editor = EditorLogic.fetch; int place = editor.ship.parts.IndexOf(s.part); if (place < 0) return "Put the ship down first."; uint her = s.part.craftID; List<DeckGun> missing; List<Part> surplus; string locked = s.Compare(out missing, out surplus);
            if (missing.Count == 0 && surplus.Count == 0) { if (change) return ""; if (locked != null) return locked; Window.message = s.Plan.DeckGuns.Count > 0 ? "All her guns are on deck." : ""; return null; }
            if (EditorLogic.SelectedPart != null) return "Put down the part you are holding first."; if (!EditorUndo.CanExchange) return "This version of KSP can't add parts here.";
            // after a change the craft as it was before is the last one kept: that is where Ctrl+Z has to lead
            List<ConfigNode> kept = ShipConstruction.backups; int now = change ? (int)level.GetValue(editor) : 0; bool known = change && now > 0 && now <= kept.Count; ConfigNode craft = editor.ship.SaveShip(), before = known ? kept[now - 1] : craft, after = craft.CreateCopy(); var ids = new HashSet<uint>(editor.ship.parts.Select(p => p.craftID)); var guns = new List<NewGun>();
            foreach (DeckGun g in missing) { uint id; do id = (uint)UnityEngine.Random.Range(100000000, 2000000000); while (!ids.Add(id)); guns.Add(new NewGun { gun = g, id = id, persistent = FlightGlobals.GetUniquepersistentId(), at = s.Foot(g), turn = ShipAssembly.Facing(g.way), coat = s.Coat, picture = s.CoatPicture }); }
            string no = ShipAssembly.Change(after, place, surplus.Select(p => p.craftID).ToList(), guns); if (no != null) return no; EditorUndo.Exchange(before, after);
            if (known && EditorUndo.KeepsBefore) { int last = (int)level.GetValue(editor); if (last > 1 && last <= kept.Count && ReferenceEquals(kept[last - 1], kept[last - 2])) { kept.RemoveAt(last - 1); level.SetValue(editor, last - 1); } }       // it was kept twice
            Part new_ = editor.ship.parts.FirstOrDefault(p => p.craftID == her && On(p) != null); if (new_ != null && (target == null || craftId == her || !change)) { target = new_; craftId = her; }
            if (!change) Window.message = locked ?? ""; return null;
        }

        // the target may have been made anew by an undo
        static void Find()
        {
            if (target != null || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return; foreach (Part part in EditorLogic.fetch.ship.parts) if (part.craftID == craftId && On(part) != null) { target = part; return; }
        }

        public static void Update()
        {
            EditorLogic editor = EditorLogic.fetch; float now = Time.realtimeSinceStartup; if (editor == null || editor.ship != ship) { ship = editor == null ? null : editor.ship; since = Time.frameCount; }
            // the window comes up by itself once, when a new ship has been put down
            if (Time.frameCount - since > 10 && now - asked > .3f && editor != null && editor.ship != null && EditorLogic.SelectedPart == null && !Input.GetMouseButton(0))
            {
                asked = now; Part fresh = editor.ship.parts.FirstOrDefault(p => { KerbachShip s = On(p); return s != null && !s.opened && s.Plan != null; }); if (fresh != null) { On(fresh).opened = true; string no = Assemble(On(fresh), false); if (no != null) { Debug.LogWarning("[KerbachShips] the guns were not put on deck: " + no); target = fresh; } Open(target ?? fresh); if (no != null) Window.message = no; }
            }
            // a gun that the player took off, or put back
            if (now - counted > .3f && editor != null && editor.ship != null) { counted = now; foreach (Part p in editor.ship.parts) { KerbachShip s = On(p); if (s != null && s.Plan != null) s.Recount(); } }
            if (!Window.open) return; if (now - looked > .5f) { looked = now; Find(); } Window.Update();
        }
        public static void Forget() { target = null; craftId = 0; Window.Close(); Window.Forget(); }

        // ---- the player's own presets, in the same file as those of the engines, guns and tanks

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/designs.cfg"); } }
        static ConfigNode Saved() { return (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode(); }
        static List<KeyValuePair<string, string>> presets;
        static List<KeyValuePair<string, string>> Presets() { return presets ?? (presets = Saved().GetNodes("SHIP").Select(n => new KeyValuePair<string, string>(n.GetValue("name") ?? "", n.GetValue("design") ?? "")).Where(p => p.Key != "").ToList()); }

        // design null: takes it away
        static void Save(string name, string design)
        {
            name = new string(name.Where(c => "{}=/\\".IndexOf(c) < 0).ToArray()).Trim(); if (name == "") return;       // these would break the file
            ConfigNode old = Saved(), file = new ConfigNode(); foreach (ConfigNode n in old.GetNodes()) if (n.name != "SHIP" || n.GetValue("name") != name) file.AddNode(n);
            if (design != null) { ConfigNode n = file.AddNode("SHIP"); n.AddValue("name", name); n.AddValue("design", design); }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile)); file.Save(SavedFile); presets = null; Window.Forget();
        }

        // ---- the aircraft saved in this game, read one file a frame while the window is open

        static readonly List<Design.Plane> Aircraft = new List<Design.Plane>(); static bool read;
        public static IEnumerator ReadCraft()
        {
            while (!Window.open) yield return null; if (read) yield break; read = true; Aircraft.Clear(); string folder = Path.Combine(KSPUtil.ApplicationRootPath, "saves/" + HighLogic.SaveFolder + "/Ships/SPH"); if (!Directory.Exists(folder)) yield break;
            foreach (string file in Directory.GetFiles(folder, "*.craft").OrderBy(f => f).Take(300))
            {
                try
                {
                    Design.Plane p = CraftList.Read(File.ReadAllLines(file), Path.GetFileNameWithoutExtension(file), name => { AvailablePart info = PartLoader.getPartInfoByName(name); return info == null || info.partPrefab == null ? 0 : info.partPrefab.mass; }, name => { PartResourceDefinition d = PartResourceLibrary.Instance.GetDefinition(name); return d == null ? 0 : d.density; });
                    if (p != null && !Aircraft.Any(a => a.title == p.title)) Aircraft.Add(p);
                }
                catch (Exception e) { Debug.LogWarning("[KerbachShips] " + Path.GetFileName(file) + " can't be read: " + e.Message); }
                yield return null;
            }
            Window.Forget();
        }
        public static void Reread() { read = false; }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachShipDesignerHost : MonoBehaviour
    {
        void Start() { GameEvents.onEditorPartEvent.Add(Follow); ShipDesigner.Reread(); StartCoroutine(ShipDesigner.ReadCraft()); }
        void OnDestroy() { GameEvents.onEditorPartEvent.Remove(Follow); ShipDesigner.Forget(); }
        // an open window follows the ship in hand
        void Follow(ConstructionEventType what, Part part) { KerbachShip s = ShipDesigner.On(part); if (s != null && s.opened && ShipDesigner.Window.open && (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped)) ShipDesigner.Open(part); }
        void Update() { ShipDesigner.Update(); }
        void OnGUI() { ShipDesigner.Window.Draw(); }
    }
}
