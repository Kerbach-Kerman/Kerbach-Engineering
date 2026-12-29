// The gun mount window: does it list every gun there is a .cfg for, and does choosing each one put a whole gun on the mount?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class GunTests
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        // part = pattern of the empty mounts; eras = how many guns each era shows, from the first
        // undo = only: no pictures, just whether one undo brings back the gun before, and the shield
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            yield return Scenes.Editor();
            foreach (AvailablePart mount in Tests.Matching(node))
            {
                alive();
                Report.Result result = report.Add("gun mount window: " + mount.name);
                float began = Time.realtimeSinceStartup;
                yield return Mount(node, mount, result, report, alive);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator Mount(ConfigNode node, AvailablePart mount, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            string family = Family(mount.partConfig);
            if (family == null) { result.Fail("not a gun mount"); yield break; }
            // every gun that a .cfg promises, whether the game took it or not
            List<string> wanted = GameDatabase.Instance.GetConfigs("PART")      // the loaded nodes no longer have their name inside
                .Where(p => Family(p.config) == family && !Module(p.config).HasValue("empty")).Select(p => p.name.Replace('_', '.')).OrderBy(n => n).ToList();
            result.Notes.Add(wanted.Count + " guns in the .cfg files: " + string.Join(", ", wanted.ToArray()));

            yield return Tests.LoadAlone(mount, report, result);
            if (result.Problems.Count > 0) yield break;
            Type window = WindowTests.Find("GunWindow");
            FieldInfo list = window == null ? null : window.GetField("guns", Any), click = window == null ? null : window.GetField("wanted", Any),
                country = window == null ? null : window.GetField("country", Any), message = window == null ? null : window.GetField("message", Any);
            if (list == null || click == null || country == null || message == null) { result.Fail("the gun window is not built as this test expects"); yield break; }
            window.GetMethod("Open", Any).Invoke(null, new object[] { EditorLogic.fetch.ship.parts[0] });
            yield return null;

            List<object> guns = ((IEnumerable)list.GetValue(null)).Cast<object>().ToList();
            List<string> listed = guns.Select(g => (string)Get(g, "name")).ToList();
            foreach (string name in wanted.Except(listed)) result.Fail("not in the window: " + name);
            foreach (string name in listed.Except(wanted)) result.Fail("in the window without a .cfg: " + name);

            if (node.GetValue("undo") == "only")
            {
                yield return Undo(guns, click, result, alive);
                window.GetMethod("Close", Any).Invoke(null, null);
                Tests.LogProblems(report, errors, result);
                yield break;
            }

            FieldInfo era = window.GetField("era", Any);
            MethodInfo shown = window.GetMethod("Shown", Any);
            if (node.HasValue("eras"))
            {
                int[] counts = node.GetValue("eras").Split(',').Select(n => int.Parse(n.Trim())).ToArray();
                for (int i = 0; i < counts.Length; i++)
                {
                    era.SetValue(null, i);
                    int now = ((ICollection)shown.Invoke(null, null)).Count;
                    result.Notes.Add("era " + i + ": " + now + " guns");
                    if (now != counts[i]) result.Fail("era " + i + " shows " + now + " guns instead of " + counts[i]);
                }
                era.SetValue(null, -1);
                WindowTests.NoEmptyTypes((bool[])window.GetField("types", Any).GetValue(null), result);
            }

            // the whole list, and each country's
            var countries = new List<string> { "" };
            foreach (object gun in guns)
                foreach (string c in ((string)Get(gun, "country")).Split(',').Select(c => c.Trim()))
                    if (c == "") result.Fail(Get(gun, "name") + ": no country, so it shows under All only");
                    else if (!countries.Contains(c)) countries.Add(c);
            foreach (string c in countries)
            {
                country.SetValue(null, c);
                yield return WindowTests.Shoot(report, result, "GunWindow_" + (c == "" ? "All" : c), report.ErrorCount);
            }
            country.SetValue(null, "");

            // the same as a click on each, one after the other, so every gun also comes off again
            int columns = 4;
            var sheet = new Photo.Sheet(columns, Mathf.Max(1, (guns.Count + columns - 1) / columns));
            for (int i = 0; i < guns.Count; i++)
            {
                alive();
                object gun = guns[i];
                string name = (string)Get(gun, "name");
                if (Get(gun, "blocked") != null) { result.Fail(name + ": can't be chosen: " + Get(gun, "blocked")); continue; }
                foreach (string figure in new[] { "rate", "tonnes", "cost", "high" })
                    if (Convert.ToSingle(Get(gun, figure)) <= 0) result.Fail(name + ": the window shows no " + figure);
                string pictures = (string)Get(gun, "pictures");
                if (string.IsNullOrEmpty(pictures) || GameDatabase.Instance.GetTexture(pictures, false) == null || (int)Get(gun, "picture") < 0)
                    result.Fail(name + ": no picture in the window");
                click.SetValue(null, gun);
                Part part = null;
                for (int wait = 0; wait < 300 && part == null; wait++)
                {
                    yield return null;
                    List<Part> parts = EditorLogic.fetch.ship.parts;
                    if (parts.Count > 0 && parts[0] != null && parts[0].partInfo.name == name) part = parts[0];
                }
                if (part == null) { result.Fail(name + ": did not come onto the mount. The window says: " + message.GetValue(null)); continue; }
                for (int wait = 0; wait < 10; wait++) yield return null;
                yield return new WaitForEndOfFrame();
                if (EditorLogic.fetch.ship.parts.Count != 1) result.Fail(name + ": the craft has " + EditorLogic.fetch.ship.parts.Count + " parts instead of one");
                Photo.Look seen = sheet.Take(part, i % columns, i / columns);
                foreach (string problem in seen.Problems) result.Fail(name + ": " + problem);
                if (seen.Share < 0.005f) result.Fail(name + ": nothing to see in the picture");
                else if (seen.Brightness < 0.04f) result.Fail(name + ": the picture is black");
                bool shoots = part.Modules.Cast<PartModule>().Any(m => m.moduleName == "ModuleWeapon"), turns = part.Modules.Cast<PartModule>().Any(m => m.moduleName == "ModuleTurret");
                if (!shoots || !turns) result.Fail(name + ": has no " + (shoots ? "turret" : "weapon"));
                result.Notes.Add(string.Format("picture {0}: {1}, {2} corners, {3:0.00} t", i + 1, name,
                    part.FindModelComponents<MeshFilter>().Where(m => m.sharedMesh != null && m.gameObject.activeInHierarchy).Sum(m => m.sharedMesh.vertexCount), part.mass));
            }
            string file = "guns_" + mount.name + ".jpg";
            sheet.Save(Path.Combine(report.Folder, file));
            result.Pictures.Add(file);
            window.GetMethod("Close", Any).Invoke(null, null);
            Tests.LogProblems(report, errors, result);
        }

        static string Now { get { return EditorLogic.fetch.ship.parts.Count == 0 ? "nothing" : EditorLogic.fetch.ship.parts[0].partInfo.name; } }

        static string Look { get { Part p = EditorLogic.fetch.ship.parts[0]; return p.variants == null || p.variants.SelectedVariant == null ? "none" : p.variants.SelectedVariant.Name; } }

        // Two guns one after the other, then the look of the second, each taken back with one step; then on back to the empty mount.
        static IEnumerator Undo(List<object> guns, FieldInfo click, Report.Result result, Action alive)
        {
            string empty = Now;
            var chosen = new List<string>();
            foreach (object gun in new[] { guns.First(), guns.Last() })
            {
                string name = (string)Get(gun, "name");
                click.SetValue(null, gun);
                for (int wait = 0; wait < 300 && Now != name; wait++) yield return null;
                if (Now != name) { result.Fail(name + " did not come onto the mount"); yield break; }
                chosen.Add(name);
                yield return ShapeTests.Settle(alive);
            }
            string old = Look, other = old == "shield" ? "bare" : "shield";
            Reach.CallStatic(WindowTests.Find("GunRack"), "Look", EditorLogic.fetch.ship.parts[0], other);
            yield return ShapeTests.Settle(alive);
            if (Look != other) result.Fail("the look is " + Look + " instead of " + other);
            foreach (string[] wanted in new[] { new[] { chosen[1], old }, new[] { chosen[0], null }, new[] { empty, null } })
            {
                Reach.Call(EditorLogic.fetch, "RestoreState", -1);
                yield return ShapeTests.Settle(alive);
                string look = Now == "nothing" ? "none" : Look;
                result.Notes.Add("after an undo: " + Now + ", " + look);
                if (Now != wanted[0]) result.Fail("after an undo there is " + Now + " instead of " + wanted[0]);
                if (wanted[1] != null && look != wanted[1]) result.Fail("after an undo the look is " + look + " instead of " + wanted[1]);
            }
        }

        static ConfigNode Module(ConfigNode part) { return part.GetNodes("MODULE").FirstOrDefault(m => m.GetValue("name") == "KerbachGunMount"); }

        static string Family(ConfigNode part)
        {
            ConfigNode module = part == null ? null : Module(part);
            return module == null ? null : module.GetValue("family");
        }

        static object Get(object from, string field) { return from.GetType().GetField(field).GetValue(from); }
    }
}
