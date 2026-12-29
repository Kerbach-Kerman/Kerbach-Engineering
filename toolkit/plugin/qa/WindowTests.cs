// Opens the mod's own windows in the hangar and takes a picture of the whole screen of each.
// The windows are reached by name, so this builds without the mod's plugins.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KSP.UI;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachQA
{
    public static class WindowTests
    {
        // screen = own: at the size of the player's own screen instead of the small test window
        // sizes = 0.5, 3: also at these sizes, as if dragged by the corner
        // open = part, class with a static Open that takes the part or one of its modules
        // open = part, class, path of a craft: the same on the first such part of that craft (only read)
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            bool own = node.GetValue("screen") == "own";
            if (own)
            {
                Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
                yield return new WaitForSecondsRealtime(2);
            }
            yield return Scenes.Editor();
            summary.Notes.Add("screen: " + Screen.width + " x " + Screen.height);
            foreach (string line in node.GetValues("open"))
            {
                alive();
                string[] words = line.Split(',').Select(w => w.Trim()).ToArray();
                Report.Result result = report.Add("window: " + words[1] + " on " + words[0]);
                int errors = report.ErrorCount;
                AvailablePart info = PartLoader.getPartInfoByName(words[0].Replace('_', '.'));
                if (info == null) { result.Fail("no such part"); continue; }
                if (words.Length < 3) yield return Tests.LoadAlone(info, report, result);
                else
                {
                    // KSP's craft files write the root part first
                    ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), words[2]));
                    if (craft == null) { result.Fail("no such craft: " + words[2]); continue; }
                    string first = craft.GetNode("PART").GetValue("part");
                    AvailablePart root = PartLoader.getPartInfoByName(first.Substring(0, first.LastIndexOf('_')).Replace('_', '.'));
                    if (root == null) { result.Fail("the craft starts with an unknown part: " + first); continue; }
                    yield return Tests.Load(craft, root, craft.GetNodes("PART").Length, report, result);
                }
                if (result.Problems.Count > 0) continue;
                Part part = EditorLogic.fetch.ship.parts.FirstOrDefault(p => p.partInfo.name == info.name);
                if (part == null) { result.Fail("the craft has no such part"); continue; }

                Type window = Find(words[1]);
                MethodInfo open = window == null ? null : window.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Open" && m.GetParameters().Length == 1);
                if (open == null) { result.Fail("no " + words[1] + ".Open"); continue; }
                Type wants = open.GetParameters()[0].ParameterType;
                object with = wants == typeof(Part) ? (object)part : part.Modules.Cast<PartModule>().FirstOrDefault(wants.IsInstanceOfType);
                if (with == null) { result.Fail("the part has no " + wants.Name); continue; }
                open.Invoke(null, new[] { with });
                yield return Shoot(report, result, words[1] + "_" + words[0], errors);
                if (node.HasValue("sizes")) yield return Sizes(window, node.GetValue("sizes"), words[1] + "_" + words[0], report, result);
                Invoke(window, "Close");
            }
            if (node.GetValue("filter") == "true")
            {
                Report.Result result = report.Add("window: parts filter");
                int errors = report.ErrorCount;
                // the window follows the open tab, so open our last one, the tab with every era
                Type tab = Find("KerbachPartsTab"), window = Find("FilterWindow");
                UnityEngine.Object live = tab == null ? null : UnityEngine.Object.FindObjectOfType(tab);
                FieldInfo list = tab == null ? null : tab.GetField("buttons", BindingFlags.NonPublic | BindingFlags.Instance);
                var buttons = live == null || list == null ? null : list.GetValue(live) as List<PartCategorizer.Category>;
                if (window == null || buttons == null || buttons.Count == 0) result.Fail("our tab in the parts list was not found");
                else
                {
                    buttons[buttons.Count - 1].button.activeButton.SetState(UIRadioButton.State.True, UIRadioButton.CallType.APPLICATION, null);
                    yield return Shoot(report, result, "FilterWindow", errors);
                    FieldInfo shown = window.GetField("shown", BindingFlags.NonPublic | BindingFlags.Static);
                    if (shown != null && !(bool)shown.GetValue(null)) result.Fail("the window did not open with our tab");
                    NoEmptyTypes((bool[])Reach.Static(tab, "UsedTypes"), result);
                }
            }
            if (own)
            {
                Screen.SetResolution(1280, 720, false);
                yield return new WaitForSecondsRealtime(2);
            }
        }

        // Artillery and anti-aircraft guns have no part yet, so neither window may have a button for them.
        public static void NoEmptyTypes(bool[] used, Report.Result result)
        {
            var titles = (string[])Reach.Static(Find("Catalog"), "Types");
            result.Notes.Add("type buttons: " + string.Join(", ", titles.Where((t, i) => used[i]).ToArray()));
            foreach (string t in titles.Where((t, i) => used[i] && (t == "Artillery" || t == "Anti-aircraft guns"))) result.Fail("there is a button " + t);
        }

        // The window at each size, then at its normal size again. Every plugin has a Resize of its own.
        static IEnumerator Sizes(Type window, string sizes, string name, Report report, Report.Result result)
        {
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            Type resize = window.Assembly.GetTypes().FirstOrDefault(t => t.Name == "Resize");
            MethodInfo set = resize == null ? null : resize.GetMethod("Set", any, null, new[] { typeof(int), typeof(float) }, null);
            FieldInfo id = window.GetField("Id", any);
            if (set == null || id == null) { result.Fail("the window can't be resized"); yield break; }
            foreach (string size in sizes.Split(',').Select(s => s.Trim()))
            {
                int errors = report.ErrorCount;
                set.Invoke(null, new object[] { (int)id.GetValue(null), float.Parse(size) });
                yield return Shoot(report, result, name + "_size " + size, errors);
            }
            set.Invoke(null, new object[] { (int)id.GetValue(null), 1f });
        }

        public static IEnumerator Shoot(Report report, Report.Result result, string name, int errors)
        {
            yield return new WaitForSecondsRealtime(1);
            yield return new WaitForEndOfFrame();
            Photo.Screen(Path.Combine(report.Folder, name + ".jpg"));
            result.Pictures.Add(name + ".jpg");
            Tests.LogProblems(report, errors, result);
            report.Write();
        }

        static void Invoke(Type type, string method)
        {
            MethodInfo m = type.GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
            if (m != null) m.Invoke(null, null);
        }

        public static Type Find(string name)
        {
            foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
                if (a.name.StartsWith("Kerbach") && a.assembly != typeof(WindowTests).Assembly)
                {
                    Type t = a.assembly.GetTypes().FirstOrDefault(x => x.Name == name);
                    if (t != null) return t;
                }
            return null;
        }
    }
}
