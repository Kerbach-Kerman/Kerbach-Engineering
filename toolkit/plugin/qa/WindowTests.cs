// Opens the mod's own windows in the hangar and takes a picture of the whole screen of each.
// The windows are reached by name, so this builds without the mod's plugins.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class WindowTests
    {
        // open = part, class with a static Open that takes the part or one of its modules
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            yield return Scenes.Editor();
            foreach (string line in node.GetValues("open"))
            {
                alive();
                string[] words = line.Split(',').Select(w => w.Trim()).ToArray();
                Report.Result result = report.Add("window: " + words[1] + " on " + words[0]);
                int errors = report.ErrorCount;
                AvailablePart info = PartLoader.getPartInfoByName(words[0].Replace('_', '.'));
                if (info == null) { result.Fail("no such part"); continue; }
                yield return Tests.LoadAlone(info, report, result);
                if (result.Problems.Count > 0) continue;
                Part part = EditorLogic.fetch.ship.parts[0];

                Type window = Find(words[1]);
                MethodInfo open = window == null ? null : window.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Open" && m.GetParameters().Length == 1);
                if (open == null) { result.Fail("no " + words[1] + ".Open"); continue; }
                Type wants = open.GetParameters()[0].ParameterType;
                object with = wants == typeof(Part) ? (object)part : part.Modules.Cast<PartModule>().FirstOrDefault(wants.IsInstanceOfType);
                if (with == null) { result.Fail("the part has no " + wants.Name); continue; }
                open.Invoke(null, new[] { with });
                yield return Shoot(report, result, words[1] + "_" + words[0], errors);
                Invoke(window, "Close");
            }
            if (node.GetValue("filter") == "true")
            {
                Report.Result result = report.Add("window: parts filter");
                int errors = report.ErrorCount;
                Type window = Find("FilterWindow"), catalog = Find("Catalog");
                MethodInfo show = window == null ? null : window.GetMethod("Show", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                if (show == null) result.Fail("no FilterWindow.Show");
                else
                {
                    FieldInfo all = catalog == null ? null : catalog.GetField("All", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                    show.Invoke(null, new object[] { all == null ? -1 : all.GetValue(null), true });
                    yield return Shoot(report, result, "FilterWindow", errors);
                    Invoke(window, "Hide");
                }
            }
        }

        static IEnumerator Shoot(Report report, Report.Result result, string name, int errors)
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

        static Type Find(string name)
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
