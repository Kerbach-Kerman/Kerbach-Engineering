// The camouflage that does not repeat (../shapes/SkinPaint.cs): does each part wear one painted picture, how long does it take, and is it the same after saving and in flight.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class CamouflageTests
    {
        const string Own = "KerbachCamouflage", Shader = "KSP/Bumped Specular";

        // part = shapes, each alone in the hangar; set = texture sets, the first of them is the one it goes back to; the last _Paint set also gets another main color
        // craft = path (only read): every skin of it in the set "wear", then saved, loaded and launched
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            string[] sets = node.GetValues("set");
            foreach (AvailablePart info in Tests.Matching(node))
            {
                alive();
                Report.Result result = report.Add("camouflage: " + info.name);
                float began = Time.realtimeSinceStartup;
                yield return Scenes.Editor();
                int errors = report.ErrorCount;
                yield return Tests.LoadAlone(info, report, result);
                if (result.Problems.Count > 0) continue;
                Part part = EditorLogic.fetch.ship.parts[0];
                var paint = new Paint(part);
                float first = 0;
                var sheet = new Photo.Sheet(sets.Length + 2, 1);
                for (int i = 0; i <= sets.Length; i++)
                {
                    bool recolored = i == sets.Length;
                    string set = recolored ? sets.Last(s => s.EndsWith("_Paint")) : sets[i];
                    if (!paint.Names.Contains(set)) { result.Fail("no such paint: " + set); continue; }
                    paint.Set(paint.Names.IndexOf(set));
                    if (recolored) Recolor(part, "0.6,0.1,0.1", result);
                    float longest = 0, worn = -1, from = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - from < 2)
                    {
                        alive();
                        yield return null;
                        longest = Mathf.Max(longest, Time.unscaledDeltaTime);
                        if (worn < 0 && Dressed(part)) worn = Time.realtimeSinceStartup - from;
                    }
                    string name = recolored ? set + " in red" : set;
                    if (i == 0) { if (worn >= 0) result.Fail(name + " wears the camouflage"); }
                    else Worn(part, name, result);
                    result.Notes.Add(string.Format("{0}: longest frame {1:0} ms{2}", name, longest * 1000, worn < 0 ? "" : ", painted after " + worn.ToString("0.00") + " s"));
                    if (longest > .25f) result.Fail(string.Format("{0}: one frame took {1:0} ms", name, longest * 1000));
                    yield return new WaitForEndOfFrame();
                    Photo.Look seen = sheet.Take(part, i, 0);
                    if (i == 0) first = seen.Brightness;
                    foreach (string p in seen.Problems) result.Fail(name + ": " + p);
                    result.Notes.Add(string.Format("{0}: brightness {1:0.00}", name, seen.Brightness));
                    if (i > 0 && (seen.Brightness > .75f || seen.Brightness < .04f)) result.Fail(name + ": much too bright or black");
                }
                // and back
                paint.Set(paint.Names.IndexOf(sets[0]));
                yield return new WaitForSecondsRealtime(1);
                if (Dressed(part)) result.Fail("back in " + sets[0] + " it still wears the camouflage");
                yield return new WaitForEndOfFrame();
                float again = sheet.Take(part, sets.Length + 1, 0).Brightness;
                result.Notes.Add("back in " + sets[0] + ": brightness " + again.ToString("0.00") + ", at first " + first.ToString("0.00") + "; picture " + (Skin(part).sharedMaterial.mainTexture == null ? "none" : Skin(part).sharedMaterial.mainTexture.name));
                if (Mathf.Abs(again - first) > .03f) result.Fail("back in " + sets[0] + " it does not look as before");
                string file = "camo_" + info.name + ".jpg";
                sheet.Save(Path.Combine(report.Folder, file));
                result.Pictures.Add(file);
                result.Notes.Add("from the left: " + string.Join(", ", sets) + ", the last _Paint set in red, back to the first");
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            if (node.HasValue("craft")) yield return Craft(node.GetValue("craft"), node.GetValue("wear"), report, alive);
        }

        static IEnumerator Craft(string path, string set, Report report, Action alive)
        {
            Report.Result result = report.Add("camouflage: " + Path.GetFileNameWithoutExtension(path));
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path));
            if (craft == null) { result.Fail("no such craft: " + path); yield break; }
            yield return Scenes.Editor();
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return new WaitForSecondsRealtime(1);
            List<Part> parts = Shapes(EditorLogic.fetch.ship.parts);
            foreach (Part p in parts) { var paint = new Paint(p); if (paint.Names.Contains(set)) paint.Set(paint.Names.IndexOf(set)); }
            float from = Time.realtimeSinceStartup, longest = 0;
            while (Time.realtimeSinceStartup - from < 8 && parts.Any(p => !Dressed(p))) { alive(); yield return null; longest = Mathf.Max(longest, Time.unscaledDeltaTime); }
            result.Notes.Add(string.Format("{0} parts painted after {1:0.0} s, longest frame {2:0} ms, {3} of them in mirrored pairs", parts.Count, Time.realtimeSinceStartup - from, longest * 1000, parts.Count(p => p.symmetryCounterparts.Count > 0)));
            yield return new WaitForSecondsRealtime(1);
            foreach (Part p in parts) Worn(p, "hangar, " + p.partInfo.name, result, false);
            Dictionary<uint, string> places = Places(parts);
            yield return ShapeTests.Look(report, result, "camo_craft_hangar", new[] { new Photo.View { From = new Vector3(-.7f, .6f, -.6f) }, new Photo.View { From = new Vector3(0, .05f, -1) }, new Photo.View { From = Vector3.right } });

            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return ShapeTests.Again(saved, report, result);
            yield return new WaitForSecondsRealtime(3);
            parts = Shapes(EditorLogic.fetch.ship.parts);
            foreach (Part p in parts) Worn(p, "after save and reload, " + p.partInfo.name, result, false);
            Compare(places, Places(parts), "after save and reload", result);
            string file = Path.Combine(report.Folder, "camo.craft");
            saved.Save(file);
            alive();
            yield return Scenes.Runway(file);
            yield return new WaitForSeconds(4);
            parts = Shapes(FlightGlobals.ActiveVessel.parts);
            foreach (Part p in parts) Worn(p, "on the runway, " + p.partInfo.name, result, false);
            Compare(places, Places(parts), "on the runway", result);
            yield return FlightTests.Screen(report, result, "camo_craft_runway");
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static PartModule Shape(Part part) { return part.Modules.Cast<PartModule>().FirstOrDefault(m => m.Fields["paintPlace"] != null); }
        static List<Part> Shapes(IEnumerable<Part> parts) { return parts.Where(p => p != null && Shape(p) != null && Skin(p) != null).ToList(); }
        // Textures Unlimited goes on with a copy of the material before, name and all, so only the picture tells
        static bool Dressed(Part part) { Texture t = Skin(part).sharedMaterial.mainTexture; return t != null && t.name == Own; }
        static Renderer Skin(Part part) { Transform t = part.FindModelTransform("Skin"); return t == null ? null : t.GetComponent<Renderer>(); }

        // a craft may hold two parts with one number only if it is broken, so the number names the part
        static Dictionary<uint, string> Places(List<Part> parts) { return parts.ToDictionary(p => p.craftID, p => (string)Reach.Get(Shape(p), "paintPlace") ?? ""); }

        static void Compare(Dictionary<uint, string> was, Dictionary<uint, string> now, string when, Report.Result result)
        {
            int same = was.Count(p => now.ContainsKey(p.Key) && now[p.Key] == p.Value);
            result.Notes.Add(string.Format("{0}: {1} of {2} parts have their patches in the same place", when, same, was.Count));
            if (same < was.Count)
            {
                var bad = was.First(p => !now.ContainsKey(p.Key) || now[p.Key] != p.Value);
                result.Fail(when + ": patches have moved, first " + bad.Value + " became " + (now.ContainsKey(bad.Key) ? now[bad.Key] : "nothing"));
            }
        }

        static void Worn(Part part, string name, Report.Result result, bool tell = true)
        {
            Renderer skin = Skin(part);
            Material[] all = skin.sharedMaterials;
            MeshFilter mesh = skin.GetComponent<MeshFilter>();
            int pieces = mesh == null || mesh.sharedMesh == null ? 0 : mesh.sharedMesh.subMeshCount;
            if (pieces != 1 || all.Length != 1) result.Fail(name + ": the skin has " + pieces + " pieces and " + all.Length + " materials instead of one");
            Material m = all.FirstOrDefault();
            if (m == null) { result.Fail(name + ": no material"); return; }
            if (!m.name.StartsWith(Own)) { result.Fail(name + ": wears " + m.name + " with " + (m.mainTexture == null ? "no picture" : m.mainTexture.name)); return; }
            if (m.shader.name != Shader) result.Fail(name + ": shader " + m.shader.name);
            if (m.mainTexture == null || m.mainTexture.name != Own) result.Fail(name + ": its picture is " + (m.mainTexture == null ? "missing" : m.mainTexture.name));
            // the doors of a bay
            List<Renderer> doors = part.FindModelComponents<Renderer>().Where(r => r != skin && r.enabled && r.gameObject.activeInHierarchy && r.name.Contains("Door")).ToList();
            int dressed = doors.Count(r => r.sharedMaterials.Any(x => x == m));
            if (tell || dressed < doors.Count) result.Notes.Add(name + ": picture " + m.mainTexture.width + " x " + m.mainTexture.height + (doors.Count == 0 ? "" : ", " + dressed + " of " + doors.Count + " door meshes wear it: " + string.Join(", ", doors.Select(r => r.name).ToArray())));
            if (doors.Count > 0 && dressed == 0) result.Fail(name + ": no door wears the skin's paint");
        }

        // Textures Unlimited keeps the picked colors as text: red, green, blue, shine, metal, detail; one group for each zone
        static void Recolor(Part part, string color, Report.Result result)
        {
            foreach (PartModule m in part.Modules)
            {
                if (m.moduleName != "KSPTextureSwitch" || m.Fields["persistentData"] == null) continue;
                string old = m.Fields["persistentData"].GetValue(m) as string ?? "";
                string[] zones = old.Split(';');
                string[] first = zones[0].Split(',');
                if (first.Length < 4) { result.Fail("test: no colors to change in \"" + old + "\""); return; }
                zones[0] = color + "," + string.Join(",", first.Skip(3).ToArray());
                m.Fields["persistentData"].SetValue(string.Join(";", zones), m);
                result.Notes.Add("colors " + old + " became " + string.Join(";", zones));
            }
        }
    }
}
