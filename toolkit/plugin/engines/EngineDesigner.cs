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
            stuck = (key, value) => { KerbachDesignedEngine e = On(target); return e == null || key != "at" && key != "setup" && key != "cover" && key != "shape" && key != "real" ? null : e.Stuck(key, value); },
            act = () => { KerbachDesignedEngine e = On(target); if (e == null) return null; string was = e.fit + e.fitTail, problem = e.MatchEnds(); if (e.fit + e.fitTail != was) Window.changes++; return problem; }, action = "Match attached parts",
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
                if (d.era != era) { d.era = era; design = d.ToString(); }
                design = Window.Swapped(design);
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
            EngineDesign wanted = EngineDesign.Parse(design); if (wanted.era == engine.era && wanted.layout == engine.layout) { engine.Take(design); return null; }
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
            KerbachDesignedEngine before = On(part); if (before != null && (before.Wanted.at == "front") == (d.at == "front")) { settings.AddValue("fit", before.fit); settings.AddValue("fitTail", before.fitTail); }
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

        // ---- where to begin: a design like the finished engine that is there now (EnginePresets.cs). Its figures then come from the choices

        static string Begin(Part part)
        {
            string name = part.partInfo == null ? "" : part.partInfo.name.Replace('_', '.');
            EnginePreset like = EnginePreset.All.FirstOrDefault(p => p.part.Replace('_', '.') == name);
            return like == null ? null : like.design;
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
