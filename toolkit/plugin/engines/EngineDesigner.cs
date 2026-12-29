// Ties the designer window (../designer/DesignerWindow.cs) to the engine on the craft, and keeps the player's own presets.
// Any choice but the era changes the part where it stands (DesignedEngine.cs). Another era is another part, so there the parts are exchanged, as in the
// window with the finished engines.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public static class EngineDesigner
    {
        static Part target;
        static uint craftId;
        static float looked = -1;
        static string last;                                     // the design shown last, for the next empty mount

        public static readonly DesignerWindow Window = new DesignerWindow(0x4B454447, "KerbachDesignerWindow") {
            family = EngineFamily.One, now = () => { KerbachDesignedEngine e = On(target); return e == null ? null : e.design; }, take = Take,
            stuck = (key, value) => { KerbachDesignedEngine e = key == "at" ? On(target) : null; return e == null ? null : e.Stuck(value); },
            locked = EngineRack.Blocked, undo = Undo, readyMade = () => { Part part = target; Rect place = Window.Place; Window.Close(); EngineWindow.Show(part, place); },
            presets = () => Presets().ConvertAll(p => p.Key), save = Save, delete = name => Save(name, null) };

        public static KerbachDesignedEngine On(Part part) { return part == null ? null : part.Modules.GetModule<KerbachDesignedEngine>(); }

        /// <summary>Opens the window for an engine that was designed.</summary>
        public static void Open(Part part)
        {
            if (part != target) Window.changes = 0;
            target = part; craftId = part.craftID;
            Window.Open();
        }

        /// <summary>From the window with the finished engines: puts an engine to design in the place of this part. Returns why it can't be done, or null.</summary>
        public static string Start(Part part, string design)
        {
            if (design == null)
            {
                design = Begin(part) ?? last ?? new EngineDesign().ToString();
                // the usual design in the latest era that can be had, with researched choices only
                EngineDesign d = EngineDesign.Parse(design);
                int era = Enumerable.Range(0, 5).OrderBy(e => Math.Abs(e - d.era)).FirstOrDefault(e => EngineRack.Blocked(EngineFamily.PartName(d.layout, e)) == null);
                if (EngineRack.Blocked(EngineFamily.PartName(d.layout, era)) != null) return "No engine can be designed yet";
                d.era = era; design = Window.Swapped(d.ToString());
            }
            Part now; string problem = Put(part, design, out now);
            if (problem != null) return problem;
            Window.Forget(); Open(now); Window.changes = 1;     // Undo brings the finished engine back
            return null;
        }

        static string Take(string design)
        {
            KerbachDesignedEngine engine = On(target);
            if (engine == null) return null;
            last = design;
            if (EngineDesign.Parse(design).era == engine.era) { engine.Take(design); return null; }
            Part now; string problem = Put(target, design, out now);
            if (now != null) { target = now; craftId = now.craftID; }
            return problem;
        }

        // the part of that era, with the joints where this design has them
        static string Put(Part part, string design, out Part now)
        {
            now = null;
            EngineDesign d = EngineDesign.Parse(design); string name = EngineFamily.PartName(d.layout, d.era).Replace('_', '.');
            AvailablePart kind = PartLoader.getPartInfoByName(name);
            if (kind == null || kind.partConfig == null) return "The part " + name + " is missing";
            ConfigNode config = kind.partConfig.CreateCopy();
            foreach (string old in new[] { "node_stack_top", "node_stack_bottom", "node_attach" }) config.RemoveValues(old);
            EngineModel model = EngineBuilder.Build(d);
            if (model.hasTop) config.AddValue("node_stack_top", Text(model.top) + ", 0, 1, 0, 1");
            if (model.hasBottom) config.AddValue("node_stack_bottom", Text(model.bottom) + ", 0, -1, 0, 1");
            config.AddValue("node_attach", Text(model.mount) + ", 0, 0, 1, 1");
            var settings = new ConfigNode("MODULE");
            settings.AddValue("name", "KerbachDesignedEngine"); settings.AddValue("design", d.ToString());
            string message;
            now = EngineRack.Exchange(part, name, config, settings, out message);
            return now == null ? message : null;
        }

        static string Text(Vector3 v) { return string.Join(", ", new[] { v.x, v.y, v.z }.Select(n => n.ToString("0.#####", CultureInfo.InvariantCulture)).ToArray()); }

        static void Undo() { EditorUndo.Back(); Find(); }

        // the target may be gone: deleted, or made anew by an undo; or an undo has put a finished engine back
        static void Find()
        {
            if (target != null || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                if (part.craftID != craftId || EngineRack.On(part) == null) continue;
                if (On(part) != null) { target = part; return; }
                Rect place = Window.Place; Window.Close(); EngineWindow.Show(part, place);
                return;
            }
        }

        public static void Update()
        {
            if (!Window.open) return;
            if (Time.realtimeSinceStartup - looked > .5f) { looked = Time.realtimeSinceStartup; Find(); }
            Window.Update();
        }

        public static void Forget() { target = null; craftId = 0; Window.Forget(); }

        // ---- where to begin: a design like the finished engine that is there now. Its figures then come from the choices, not from the real engine

        static readonly Dictionary<string, string> Like = new Dictionary<string, string> {
            { "jupiter7", "era:1 per:9 banks:1 lit:3.2 sup:0 cool:open blades:2 dia:2.7 cowl:0" }, { "r1340", "era:1 per:9 banks:1 lit:2.4 sup:0 cool:open blades:2 dia:2.7 cowl:4" }, { "m62", "era:2 per:9 banks:1 lit:3.3 sup:1 blades:3 dia:2.8 cowl:6" },
            { "bmw132", "era:2 per:9 banks:1 lit:3.1 sup:1 blades:3 dia:3.2 cowl:4" }, { "mercury", "era:2 per:9 banks:1 lit:2.8 sup:1 blades:3 dia:3.2 cowl:5" }, { "r1820", "era:2 per:9 banks:1 lit:3.3 sup:1 blades:3 dia:3.4 cowl:1" },
            { "a74", "era:1 per:7 banks:2 lit:2.2 sup:1 blades:3 dia:2.8 cowl:5" }, { "sakae12", "era:2 per:7 banks:2 lit:2 sup:1 blades:3 dia:2.9 cowl:7" }, { "r1830", "era:2 per:7 banks:2 lit:2.1 sup:1 blades:3 dia:3 cowl:1" }, { "hercules", "era:3 per:7 banks:2 lit:2.8 sup:1 blades:4 dia:3.9 cowl:3" },
            { "bmw801", "era:2 per:7 banks:2 lit:3 sup:2 cool:fan blades:3 dia:3.3 cowl:2" }, { "ash82", "era:3 per:7 banks:2 lit:2.9 sup:2 blades:3 dia:3.1 cowl:6" }, { "r2800", "era:2 per:9 banks:2 lit:2.6 sup:2 blades:3 dia:4.1 cowl:1" }, { "r2800.four", "era:3 per:9 banks:2 lit:2.6 sup:2 blades:4 dia:4 cowl:1" },
            { "centaurus", "era:3 per:9 banks:2 lit:3 sup:2 blades:5 dia:3.9 cowl:3" }, { "r3350", "era:4 per:9 banks:2 lit:3 sup:2 blades:4 dia:4.1 cowl:3" } };

        static string Begin(Part part)
        {
            string design, name = part.partInfo == null ? "" : part.partInfo.name.Replace('_', '.');
            return name.StartsWith("kerbach.") && Like.TryGetValue(name.Substring(8), out design) ? EngineDesign.Parse(design).ToString() : null;
        }

        // ---- the player's own presets, in a file beside the plugin's other settings

        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/designs.cfg"); } }
        static ConfigNode Saved() { return (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode(); }

        /// <summary>Name and design of each engine preset.</summary>
        public static List<KeyValuePair<string, string>> Presets()
        {
            if (presets == null) presets = Saved().GetNodes("ENGINE").Select(n => new KeyValuePair<string, string>(n.GetValue("name") ?? "", n.GetValue("design") ?? "")).Where(p => p.Key != "").ToList();
            return presets;
        }
        static List<KeyValuePair<string, string>> presets;

        // design null: takes it away
        static void Save(string name, string design)
        {
            name = new string(name.Where(c => "{}=/\\".IndexOf(c) < 0).ToArray()).Trim();       // these would break the file
            if (name == "") return;
            ConfigNode old = Saved(), file = new ConfigNode();
            foreach (ConfigNode n in old.GetNodes()) if (n.name != "ENGINE" || n.GetValue("name") != name) file.AddNode(n);
            if (design != null) { ConfigNode n = file.AddNode("ENGINE"); n.AddValue("name", name); n.AddValue("design", design); }
            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
            file.Save(SavedFile);
            presets = null;
        }
    }
}
