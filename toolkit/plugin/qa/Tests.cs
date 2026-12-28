// The tests a run.cfg can ask for. A new kind of test: one more case in Start and one coroutine.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KerbachQA
{
    public static class Tests
    {
        public static IEnumerator Start(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            switch (node.GetValue("type"))
            {
                case "parts": return Parts(node, result, report, alive);
                default: throw new Exception("unknown test type: " + node.GetValue("type"));
            }
        }

        // Puts each matching part alone in the SPH, in every look, and takes a picture of it.
        // part = pattern with * (several allowed); looks = false for the first look only
        static IEnumerator Parts(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            string pattern = "^(" + string.Join("|", node.GetValues("part")
                .Select(p => Regex.Escape(p.Replace('_', '.')).Replace("\\*", ".*")).ToArray()) + ")$";
            List<AvailablePart> parts = PartLoader.LoadedPartsList
                .Where(p => p.partPrefab != null && Regex.IsMatch(p.name.Replace('_', '.'), pattern)).OrderBy(p => p.name).ToList();
            if (parts.Count == 0) throw new Exception("no loaded part matches " + pattern);
            summary.Notes.Add(parts.Count + " parts");
            bool allLooks = node.GetValue("looks") != "false";

            foreach (AvailablePart info in parts)
            {
                alive();
                Report.Result result = report.Add(info.name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;

                string craft = Path.Combine(report.Folder, "test.craft");
                OnePartCraft(info).Save(craft);
                EditorLogic.LoadShipFromFile(craft);
                for (int i = 0; i < 300 && !Loaded(info); i++) yield return null;
                if (!Loaded(info)) { result.Fail("did not load in the SPH"); continue; }
                Part part = EditorLogic.fetch.ship.parts[0];
                for (int i = 0; i < 30; i++) yield return null;

                List<string> looks = part.variants == null || !allLooks
                    ? new List<string> { null } : part.variants.variantList.Select(v => v.Name).ToList();
                foreach (string look in looks)
                {
                    if (look != null)
                    {
                        part.variants.SetVariant(look);
                        for (int i = 0; i < 5; i++) yield return null;
                    }
                    yield return new WaitForEndOfFrame();
                    string name = info.name + (look == null ? "" : "_" + look) + ".jpg";
                    foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '-');
                    Photo.Look seen = Photo.Take(part, Path.Combine(report.Folder, name));
                    result.Pictures.Add(name);
                    string where = look == null ? "" : look + ": ";
                    if (seen.Share < 0.005f) result.Fail(where + "nothing to see in the picture");
                    else if (seen.Brightness < 0.04f) result.Fail(where + "the picture is black");
                    foreach (string m in seen.Problems) result.Fail(where + m);
                    result.Notes.Add(where + string.Format("fills {0:P0} of the picture, brightness {1:0.00}", seen.Share, seen.Brightness));
                }
                foreach (string e in report.ErrorsSince(errors).Distinct().Take(10))
                    if (e.Contains(", ours]") || e.StartsWith("[Exception")) result.Fail(e); else result.Notes.Add(e);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static bool Loaded(AvailablePart info)
        {
            ShipConstruct ship = EditorLogic.fetch.ship;
            return ship != null && ship.parts.Count == 1 && ship.parts[0] != null
                && ship.parts[0].partInfo != null && ship.parts[0].partInfo.name == info.name;
        }

        public static ConfigNode OnePartCraft(AvailablePart info)
        {
            var craft = new ConfigNode();
            craft.AddValue("ship", "KerbachQA");
            craft.AddValue("version", Versioning.GetVersionString());
            craft.AddValue("description", "");
            craft.AddValue("type", "SPH");
            craft.AddValue("size", "1,1,1");
            ConfigNode part = craft.AddNode("PART");
            string[] values = {
                "part", info.name + "_4290000001", "partName", "Part", "persistentId", "4290000001",
                "pos", "0,10,0", "attPos", "0,0,0", "attPos0", "0,10,0",
                "rot", "0,0,0,1", "attRot", "0,0,0,1", "attRot0", "0,0,0,1", "mir", "1,1,1",
                "symMethod", "Mirror", "autostrutMode", "Off", "rigidAttachment", "False",
                "istg", "0", "resPri", "0", "dstg", "0", "sidx", "-1", "sqor", "-1", "sepI", "-1",
                "attm", "0", "modCost", "0", "modMass", "0", "modSize", "0,0,0" };
            for (int i = 0; i < values.Length; i += 2) part.AddValue(values[i], values[i + 1]);
            foreach (string n in new[] { "EVENTS", "ACTIONS", "PARTDATA" }) part.AddNode(n);
            return craft;
        }
    }
}
