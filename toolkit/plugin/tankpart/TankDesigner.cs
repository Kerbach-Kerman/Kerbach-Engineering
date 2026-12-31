// Ties the designer window (../designer/DesignerWindow.cs) to the tank on the craft, puts turret and tracks on a new hull, and keeps the player's presets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbachEngineering.Design;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachEngineering
{
    public static class TankDesigner
    {
        static Part target; static uint craftId; static float looked = -1, asked = -1; static ShipConstruct ship; static int since;

        public static readonly DesignerWindow Window = new DesignerWindow(0x4B455454, "KerbachTankDesigner") {
            family = TankFamily.One, now = () => { KerbachTankHull hull = On(target); return hull == null ? null : hull.design; }, take = Take, stuck = (key, value) => null, locked = name => Research.Blocked(name), undo = Undo,
            action = "Put missing parts back", act = () => { KerbachTankHull hull = On(target); return hull == null ? null : hull.Missing.Count == 0 ? "Turret and both tracks are on." : Assemble(hull); },
            presets = () => Presets().ConvertAll(p => p.Key), save = Save, delete = name => Save(name, null) };

        static TankDesigner() { TankFamily.One.Own = Presets; }

        public static KerbachTankHull On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachTankHull>(); }

        public static void Open(Part part)
        {
            if (On(part) == null) return; if (part != target) Window.changes = 0;
            target = part; craftId = part.craftID; Window.Open();
        }

        static string Take(string design)
        {
            KerbachTankHull hull = On(target); if (hull == null) return null;
            hull.Take(design, hull.paint); return null;
        }

        /// <summary>Puts on what the hull lacks. Returns null, or why it can't be done.</summary>
        static string Assemble(KerbachTankHull hull)
        {
            EditorLogic editor = EditorLogic.fetch; int place = editor.ship.parts.IndexOf(hull.part); if (place < 0) return "Attach the hull to your craft first.";
            if (EditorLogic.SelectedPart != null) return "Put down the part you are holding first.";
            if (!EditorUndo.CanExchange) return "This version of KSP can't add parts here.";
            hull.assembled = true;                                          // also in the step that Ctrl+Z goes back to, or the parts would return at once
            ConfigNode before = editor.ship.SaveShip(), after = before.CreateCopy(); var pieces = new List<NewPiece>(); float half = (float)hull.Made.tw / 200;
            foreach (int side in hull.Missing)
            {
                string part = side == 0 ? "kerbachTankDesign.turret" : "kerbachTankDesign.track"; if (PartLoader.getPartInfoByName(part) == null) return "The part " + part + " is missing";
                uint id; do id = (uint)UnityEngine.Random.Range(100000000, 2000000000); while (editor.ship.parts.Any(p => p.craftID == id) || pieces.Any(p => p.id == id));
                var piece = new NewPiece { part = part, module = side == 0 ? "KerbachTankTurret" : "KerbachTankTrack", hullNode = side == 0 ? "turret" : side > 0 ? "trackR" : "trackL", node = side == 0 ? "bottom" : "side", at = hull.Place(side), id = id, persistent = FlightGlobals.GetUniquepersistentId(),
                    nodeAt = side == 0 ? Vector3.zero : new Vector3(-side * half, 0, 0), nodeWay = side == 0 ? Vector3.forward : new Vector3(-side, 0, 0) };
                piece.values["design"] = hull.design; piece.values["paint"] = hull.paint; if (side != 0) piece.values["side"] = side.ToString(); pieces.Add(piece);
            }
            string no = TankAssembly.Add(after, place, pieces); if (no != null) return no;
            EditorUndo.Exchange(before, after);
            Part now = place < editor.ship.parts.Count ? editor.ship.parts[place] : null; if (On(now) != null) { target = now; craftId = now.craftID; }
            return null;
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
            EditorLogic editor = EditorLogic.fetch; float now = Time.realtimeSinceStartup;
            // KSP takes the thumbnail of a craft that was just loaded a frame later, from the parts it loaded: none of them may be made anew before that
            if (editor == null || editor.ship != ship) { ship = editor == null ? null : editor.ship; since = Time.frameCount; }
            // a new hull gets its turret and tracks as soon as it has been put down
            if (Time.frameCount - since > 10 && now - asked > .3f && editor != null && editor.ship != null && EditorLogic.SelectedPart == null && !Input.GetMouseButton(0))
            {
                asked = now; Part fresh = editor.ship.parts.FirstOrDefault(p => { KerbachTankHull h = On(p); return h != null && !h.assembled && h.Made != null; });
                if (fresh != null) { KerbachTankHull hull = On(fresh); string no = Assemble(hull); hull.assembled = true; if (no != null) { Debug.LogWarning("[KerbachTanks] turret and tracks were not put on: " + no); target = fresh; } Open(target); if (no != null) Window.message = no; }
            }
            if (!Window.open) return;
            if (now - looked > .5f) { looked = now; Find(); }
            Window.Update();
        }

        public static void Forget() { target = null; craftId = 0; Window.Close(); Window.Forget(); }

        /// <summary>A turret or track that is put on another hull takes that one's design.</summary>
        public static void Joined(Part part)
        {
            var piece = part.FindModuleImplementing<TankPiece>(); if (piece == null || piece is KerbachTankHull) return; KerbachTankHull hull = On(part.parent); if (hull == null) return;
            var track = piece as KerbachTankTrack; if (track != null) { AttachNode node = hull.part.FindAttachNodeByPart(part); if (node != null && node.id.StartsWith("track")) { int side = node.id == "trackL" ? -1 : 1; if (side != track.side) { track.side = side; track.design = ""; } } }
            hull.Arrange(); var turret = piece as KerbachTankTurret; if (turret != null) turret.Offer();
        }

        // ---- the parts list shows the hull only

        static EditorPartListFilter<AvailablePart> filter;
        public static void Tidy()
        {
            filter = new EditorPartListFilter<AvailablePart>("KerbachTankDesigner", part => part == null || part.name != "kerbachTankDesign.turret" && part.name != "kerbachTankDesign.track");
            EditorPartList.Instance.ExcludeFilters.AddFilter(filter); EditorPartList.Instance.Refresh();
        }
        public static void Untidy() { if (filter != null && EditorPartList.Instance != null) EditorPartList.Instance.ExcludeFilters.RemoveFilter(filter); filter = null; }

        // ---- the player's own presets, in the same file as those of the engines and guns

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/designs.cfg"); } }
        static ConfigNode Saved() { return (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode(); }
        static List<KeyValuePair<string, string>> presets;

        static List<KeyValuePair<string, string>> Presets() { return presets ?? (presets = Saved().GetNodes("TANK").Select(n => new KeyValuePair<string, string>(n.GetValue("name") ?? "", n.GetValue("design") ?? "")).Where(p => p.Key != "").ToList()); }

        // design null: takes it away
        static void Save(string name, string design)
        {
            name = new string(name.Where(c => "{}=/\\".IndexOf(c) < 0).ToArray()).Trim(); if (name == "") return;       // these would break the file
            ConfigNode old = Saved(), file = new ConfigNode(); foreach (ConfigNode n in old.GetNodes()) if (n.name != "TANK" || n.GetValue("name") != name) file.AddNode(n);
            if (design != null) { ConfigNode n = file.AddNode("TANK"); n.AddValue("name", name); n.AddValue("design", design); }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile)); file.Save(SavedFile); presets = null; Window.Forget();
        }
    }

    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    public class KerbachTankDesignerHost : MonoBehaviour
    {
        bool tidy;
        void Start() { GameEvents.onEditorPartEvent.Add(Follow); }
        void OnDestroy() { GameEvents.onEditorPartEvent.Remove(Follow); TankDesigner.Forget(); TankDesigner.Untidy(); }

        void Follow(ConstructionEventType what, Part part)
        {
            if (what == ConstructionEventType.PartAttached) TankDesigner.Joined(part);
            // an open window follows the hull in hand
            KerbachTankHull hull = TankDesigner.On(part); if (hull != null && hull.assembled && TankDesigner.Window.open && (what == ConstructionEventType.PartPicked || what == ConstructionEventType.PartAttached || what == ConstructionEventType.PartDropped)) TankDesigner.Open(part);
        }

        void Update()
        {
            if (!tidy && EditorPartList.Instance != null && PartLoader.Instance != null) { tidy = true; TankDesigner.Tidy(); }
            TankDesigner.Update();
        }

        void OnGUI() { TankDesigner.Window.Draw(); }
    }
}
