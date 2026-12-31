// The gun designer: one gun in the parts list, each design in the hangar against its own figures, undo, a mirrored pair that changes era,
// the box that fills itself, and then every design firing together on the runway. Our plugin and BDArmory are reached by name.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KSP.UI.Screens;
using UnityEngine;

namespace KerbachQA
{
    public static class GunDesignTests
    {
        internal const string Module = "KerbachDesignedGun", Usual = "kerbachDesign.gun.ww2late", Box = "kerbachAmmo.auto";
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        // the guns' barrels (-Z) forward (+Y of a cockpit), their tops to its roof (-Z)
        static readonly Quaternion Ahead = Quaternion.LookRotation(Vector3.down, Vector3.back);

        internal static Type Designer { get { return WindowTests.Find("GunDesigner"); } }
        internal static object Window { get { return Reach.Static(Designer, "Window"); } }
        internal static string Now { get { return ((Func<string>)Reach.Get(Window, "now"))(); } }
        internal static object Read(string design) { return Reach.CallStatic(WindowTests.Find("GunDesign"), "Parse", design); }
        static string[] Rounds(object d) { return ((string[])Reach.Get(d, "Order")).Select(k => (string)Reach.CallStatic(WindowTests.Find("Shells"), "Name", d, k)).ToArray(); }
        internal static AvailablePart PartOf(string design) { object d = Read(design); return Info((string)Reach.CallStatic(WindowTests.Find("GunFamily"), "PartName", (int)Reach.Get(d, "era"), Reach.CallStatic(WindowTests.Find("GunFamily"), "Kind", d))); }
        internal static string Text(Part gun) { return (string)Reach.Get(Reach.Module(gun, Module), "design"); }
        static List<Part> Guns(IEnumerable<Part> parts) { return parts.Where(p => p != null && Reach.Module(p, Module) != null).ToList(); }
        static List<Part> Ship { get { return EditorLogic.fetch.ship.parts; } }

        internal static AvailablePart Info(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (info == null) throw new Exception("no such part: " + name);
            return info;
        }

        // on = a cockpit with its own weapon manager; design = name | choices (several); load = kg in the box on the runway; seconds = longest burst
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            AvailablePart cockpit = Info(node.GetValue("on"));
            string[] names = node.GetValues("design").Select(d => d.Split('|')[0].Trim()).ToArray();
            string[] designs = node.GetValues("design").Select(d => Read(d.Split('|')[1].Trim()).ToString()).ToArray();
            yield return Scenes.Editor();
            Report.Result result = report.Add("gun designer: parts list");
            List(result);
            report.Write();
            // only = firing: leaves out what passed before
            if (node.GetValue("only") != "firing") yield return Timed("gun designer: designs in the hangar", report, r => Hangar(cockpit, names, designs, r, report, alive));
            if (node.GetValue("only") != "firing") yield return Timed("gun designer: mirrored pair and eras", report, r => Pair(cockpit, designs[0], r, report, alive));
            string file = Path.Combine(report.Folder, "designed_guns.craft");
            yield return Timed("gun designer: ammo box, save and reload", report, r => Boxed(cockpit, designs, float.Parse(node.GetValue("load")), file, r, report, alive));
            if (File.Exists(file)) yield return Timed("gun designer: firing", report, r => Firing(file, names, designs, float.Parse(node.GetValue("seconds")), r, report, alive));
        }

        static IEnumerator Timed(string name, Report report, Func<Report.Result, IEnumerator> work)
        {
            Report.Result result = report.Add(name);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            yield return work(result);
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        // ---- parts list

        static void List(Report.Result result)
        {
            Func<AvailablePart, bool> shown = p => { foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters) if (!rule.FilterCriteria(p)) return false; return true; };
            List<AvailablePart> ours = PartLoader.LoadedPartsList.Where(p => p.partPrefab != null && (p.name.StartsWith("kerbachDesign") && Reach.Module(p.partPrefab, Module) != null || p.name.StartsWith("kerbachOption.gun"))).ToList();
            List<string> seen = ours.Where(shown).Select(p => p.name).ToList();
            result.Notes.Add("loaded: " + string.Join(", ", ours.Select(p => p.name).ToArray()) + "; the list shows " + string.Join(", ", seen.ToArray()));
            if (ours.Count(p => p.name.StartsWith("kerbachDesign")) != 25) result.Fail("not all 25 designed guns and turrets are loaded");
            string[] both = { Usual, "kerbachDesign.ww2late.turret" };
            if (seen.Count != 2 || both.Except(seen).Any()) result.Fail("the parts list should show " + string.Join(" and ", both) + " alone");
            // in an empty hangar KSP's rule rootPartsOnly greys out every part that can't be a root, guns too: a filter of ours that asks "can it be had" must leave it out
            Func<AvailablePart, string> against = p =>
            {
                var ids = new List<string>();
                foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.ExcludeFilters) if (!rule.FilterCriteria(p)) ids.Add(rule.ID);
                foreach (EditorPartListFilter<AvailablePart> rule in EditorPartList.Instance.GreyoutFilters) if (!rule.FilterCriteria(p)) ids.Add(rule.ID + " (grey)");
                return ids.Count == 0 ? "none" : string.Join(", ", ids.ToArray());
            };
            foreach (AvailablePart p in ours.Where(p => p.name.StartsWith("kerbachDesign"))) result.Notes.Add(p.name + ": rules against it: " + against(p));
            if (!shown(Info(Box))) result.Fail("the self-filling box is not in the parts list");
            foreach (AvailablePart p in ours.Where(p => p.name.StartsWith("kerbachDesign")))
            {
                int corners = p.iconPrefab == null ? 0 : p.iconPrefab.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => f.sharedMesh.vertexCount);
                result.Notes.Add(p.name + ": its picture in the list has " + corners + " corners");
                if (corners < 100) result.Fail(p.name + ": nothing to see in the parts list");
            }
        }

        // ---- one gun, every design

        static IEnumerator Hangar(AvailablePart cockpit, string[] names, string[] designs, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = Tests.OnePartCraft(cockpit);
            Tests.Hang(craft, Info(Usual), new Vector3(2, 0, 0), Ahead, null, null);
            Tests.Hang(craft, Info(Box), new Vector3(0, -2, 0), Quaternion.identity, null, null);
            yield return Tests.Load(craft, cockpit, 3, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            List(result);           // the same with a first part in the hangar, when KSP drops rootPartsOnly
            Part gun = Guns(Ship).First();
            Reach.CallStatic(Designer, "Open", gun);
            yield return null;
            if (!(bool)Reach.Get(Window, "open")) { result.Fail("the window did not open"); yield break; }
            string start = Now;
            Matches(gun, "as it comes", start, result);
            yield return WindowTests.Shoot(report, result, "gun_window_start", report.ErrorCount);

            var sheet = new Photo.Sheet(3, (designs.Length + 2) / 3);
            for (int i = 0; i < designs.Length; i++)
            {
                string from = Now;
                yield return Take(designs[i], result, alive);
                gun = Guns(Ship).FirstOrDefault();
                if (gun == null) { result.Fail(names[i] + ": the gun is gone"); yield break; }
                Matches(gun, names[i], designs[i], result);
                Filled(names[i], result);
                for (int k = 0; k < 3; k++) yield return null;
                yield return new WaitForEndOfFrame();
                Photo.Look look = sheet.Take(gun, i % 3, i / 3);
                foreach (string p in look.Problems) result.Fail(names[i] + ": " + p);
                if (look.Share < .005f) result.Fail(names[i] + ": nothing to see in the picture");
                yield return Undo(alive);
                if (Now != from) result.Fail(names[i] + ": one undo gives " + (Now ?? "no gun") + " instead of " + from);
                yield return Take(designs[i], result, alive);
            }
            sheet.Save(Path.Combine(report.Folder, "designed_guns.jpg"));
            result.Pictures.Add("designed_guns.jpg");
            result.Notes.Add("three in a row: " + string.Join(", ", names));
            yield return Take(designs[1], result, alive);
            foreach (string tab in new[] { "real", "bar", "cool", "belt", "arr", "mnt" })
            {
                Reach.Set(Window, "tab", tab);
                yield return WindowTests.Shoot(report, result, "gun_window_" + tab, report.ErrorCount);
            }
            Reach.Set(Window, "tab", "cal");
            Reach.CallStatic(Designer, "Forget");
        }

        // The gun on the craft against what its design says.
        internal static void Matches(Part gun, string name, string design, Report.Result result)
        {
            name += ": ";
            if (Text(gun) != design) { result.Fail(name + "the craft has " + Text(gun) + " instead of " + design); return; }
            object d = Read(design), f = Reach.Call(d, "Figures");
            PartModule weapon = Reach.Module(gun, "ModuleWeapon");
            if (weapon == null) { result.Fail(name + "no weapon module"); return; }
            int guns = (int)Reach.Get(d, "Guns"), barrels = gun.FindModelTransforms("fireTransform").Length;
            if (barrels != guns) result.Fail(name + barrels + " fireTransforms instead of " + guns);
            var used = Reach.Get(weapon, "fireTransforms") as Transform[];
            if (used != null && used.Length != guns) result.Fail(name + "BDArmory uses " + used.Length + " barrels instead of " + guns);
            Transform bare = gun.FindModelTransform("Bare");
            MeshFilter mesh = bare == null ? null : bare.GetComponent<MeshFilter>();
            int corners = mesh == null || mesh.sharedMesh == null ? 0 : mesh.sharedMesh.vertexCount;
            if (corners < 100) result.Fail(name + "its mesh has " + corners + " corners");
            // which way: every barrel must point as the part does
            bool turns = (bool)Reach.Get(d, "Turns");
            if (!turns) foreach (Transform t in gun.FindModelTransforms("fireTransform")) if (Vector3.Angle(t.forward, -gun.transform.forward) > .1f) { result.Fail(name + "a barrel points " + Vector3.Angle(t.forward, -gun.transform.forward).ToString("0.0") + " degrees off"); break; }

            string[] order = Rounds(d), kinds = order.Distinct().ToArray();
            var loaded = Reach.Get(weapon, "bulletInfoList") as Array;
            string[] has = loaded == null ? new string[0] : loaded.Cast<object>().Select(b => b == null ? "nothing" : (string)Reach.Get(b, "name")).ToArray();
            if (!has.SequenceEqual(kinds)) result.Fail(name + "rounds " + string.Join(", ", has) + " instead of " + string.Join(", ", kinds));
            if (order.Length > 1)
            {
                var belt = Reach.Get(weapon, "customAmmoBelt") as IEnumerable;
                string[] inside = belt == null ? new string[0] : belt.Cast<object>().Select(b => b.ToString()).ToArray();
                if (!inside.SequenceEqual(order)) result.Fail(name + "belt " + string.Join(", ", inside) + " instead of " + string.Join(", ", order));
            }
            string ammo = (string)Reach.Get(weapon, "ammoName");
            if (ammo != (string)Reach.Get(d, "Ammo")) result.Fail(name + "takes " + ammo + " instead of " + Reach.Get(d, "Ammo"));
            Near(name + "rounds a minute", Number(weapon, "roundsPerMinute"), Number(f, "rate"), result);
            Near(name + "maxDeviation", Number(weapon, "maxDeviation"), Number(d, "Deviation"), result);
            Near(name + "baseDeviation", Number(weapon, "baseDeviation"), Number(d, "Deviation"), result);
            var heat = new object[] { 0f, 0f, 0f };
            d.GetType().GetMethod("Heat", Any).Invoke(d, heat);
            Near(name + "maxHeat", Number(weapon, "maxHeat"), (float)heat[0], result);
            Near(name + "heatLoss", Number(weapon, "heatLoss"), (float)heat[1], result);
            Near(name + "heatPerShot", Number(weapon, "heatPerShot"), (float)heat[2], result);
            bool drum = (string)Reach.Get(d, "feed") == "drum";
            // KSP adds the kerbals aboard, about 94 kg each, to the part's own mass
            float crew = new[] { "kerbalMass", "kerbalInventoryMass", "kerbalResourceMass" }.Sum(m => (float)Reach.Get(gun, m));
            if (HighLogic.LoadedSceneIsFlight) crew += gun.protoModuleCrew.Sum(c => c.InventoryMass()) - (float)Reach.Get(gun, "kerbalInventoryMass");       // in flight KSP keeps what they carry elsewhere
            float kg = (gun.mass - crew + gun.Resources.Cast<PartResource>().Sum(r => (float)r.amount * r.info.density)) * 1000;
            // a dome or ball holds rounds of its own, which the window's weight leaves out
            int rounds = turns ? (int)Reach.Get(f, "rounds") : 0;
            float should = Number(f, "kg") + (rounds > 0 && gun.Resources.Contains(ammo) ? (float)gun.Resources[ammo].amount * gun.Resources[ammo].info.density * 1000 : 0);
            if (Mathf.Abs(kg - should) > .03f * should) result.Fail(name + "weighs " + kg.ToString("0.0") + " kg with its rounds instead of " + should.ToString("0.0"));
            if (rounds > 0 && (gun.Resources.Get(ammo) == null || Math.Abs(gun.Resources.Get(ammo).maxAmount - rounds) > .5)) result.Fail(name + "holds " + (gun.Resources.Get(ammo) == null ? 0 : gun.Resources.Get(ammo).maxAmount) + " rounds instead of " + rounds);
            if (drum)
            {
                PartResource own = gun.Resources.Get(ammo);
                int most = (int)Reach.Get(d, "drum") * guns;
                if (own == null || Math.Abs(own.maxAmount - most) > .5) result.Fail(name + "the drum holds " + (own == null ? 0 : own.maxAmount) + " rounds instead of " + most);
            }
            else if (rounds == 0 && gun.Resources.Count > 0) result.Fail(name + "holds rounds although it is belt-fed");
            result.Notes.Add(name + string.Format("{0} barrels, {1} corners, {2:0} a minute, {3}, {4}, {5:0} kg, spread {6:0.000}, sound {7}", barrels, corners, Number(weapon, "roundsPerMinute"), string.Join(" ", kinds), ammo, kg, Number(weapon, "maxDeviation"), Reach.Get(weapon, "fireSoundPath")));
        }

        internal static float Number(object from, string field)
        {
            object v = Reach.Get(from, field);
            if (v == null) throw new Exception("test: " + from.GetType().Name + " has no " + field);
            return Convert.ToSingle(v);
        }

        static void Near(string what, float is_, float wanted, Report.Result result)
        {
            if (Mathf.Abs(is_ - wanted) > .002f * Mathf.Abs(wanted) + 1e-4f) result.Fail(what + " is " + is_.ToString("0.###") + " instead of " + wanted.ToString("0.###"));
        }

        // ---- the box

        static SortedDictionary<string, float> Wanted(IEnumerable<Part> craft) { return (SortedDictionary<string, float>)Reach.CallStatic(WindowTests.Find("AmmoStore"), "Wanted", craft); }

        // Every caliber that needs a box, in the shares of AmmoStore.Wanted; the rounds weigh what the slider says, but for the last round of each.
        static void Filled(string when, Report.Result result, bool full = true)
        {
            Part box = Ship.FirstOrDefault(p => p.partInfo.name == Box);
            if (box == null) { result.Fail(when + ": no box"); return; }
            SortedDictionary<string, float> wanted = Wanted(Ship);
            float load = Number(Reach.Module(box, "KerbachAmmoBox"), "load");
            List<PartResource> has = box.Resources.Cast<PartResource>().ToList();
            result.Notes.Add(when + ": box " + string.Join(", ", has.Select(r => r.resourceName + " " + r.amount.ToString("0")).ToArray()) + "; box itself " + (box.mass * 1000).ToString("0.0") + " kg");
            if (wanted.Count == 0) return;      // it keeps what it has
            if (!has.Select(r => r.resourceName).OrderBy(n => n, StringComparer.Ordinal).SequenceEqual(wanted.Keys)) { result.Fail(when + ": the box holds " + string.Join(", ", has.Select(r => r.resourceName).ToArray()) + " instead of " + string.Join(", ", wanted.Keys.ToArray())); return; }
            float each = wanted.Sum(w => w.Value * PartResourceLibrary.Instance.GetDefinition(w.Key).density * 1000);
            foreach (PartResource r in has)
            {
                float should = Mathf.Max(1, Mathf.Floor(load / each * wanted[r.resourceName]));
                if (Math.Abs(r.maxAmount - should) > 1 || full && r.amount != r.maxAmount) result.Fail(when + ": " + r.amount + " of " + r.maxAmount + " " + r.resourceName + " instead of " + should);
            }
            double kg = has.Sum(r => r.maxAmount * r.info.density) * 1000, slack = has.Sum(r => r.info.density) * 1000;
            if (kg > load + slack || kg < load - slack) result.Fail(when + ": the rounds weigh " + kg.ToString("0.0") + " kg, the slider says " + load);
        }

        // All designs side by side with one box; saved, loaded, compared, and kept for the runway.
        static IEnumerator Boxed(AvailablePart cockpit, string[] designs, float load, string file, Report.Result result, Report report, Action alive)
        {
            // lying down, nose level: standing on its tail it would fire into the sky, and no shell would ever explode
            ConfigNode craft = Tests.OnePartCraft(cockpit, Quaternion.Euler(90, 0, 0));
            for (int i = 0; i < designs.Length; i++) Settings(Tests.Hang(craft, PartOf(designs[i]), Place(i), Ahead, null, null), designs[i]);
            Tests.Hang(craft, Info(Box), new Vector3(0, -2, 0), Quaternion.identity, null, null);
            int count = designs.Length + 2;
            yield return Tests.Load(craft, cockpit, count, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            GameEvents.onEditorShipModified.Fire(EditorLogic.fetch.ship);
            yield return null;
            Filled("all guns", result);
            Part box = Ship.First(p => p.partInfo.name == Box);
            PartModule store = Reach.Module(box, "KerbachAmmoBox");
            BaseField slider = store.Fields["load"];
            object old = slider.GetValue(store);
            slider.SetValue(load, store);
            slider.uiControlEditor.onFieldChanged(slider, old);
            yield return ShapeTests.Settle(alive);
            Filled("slider at " + load + " kg", result);
            string before = Holds(box);
            yield return ShapeTests.Look(report, result, "designed_guns_craft", new[] { new Photo.View { From = new Vector3(.5f, .6f, -.8f) }, new Photo.View { From = Vector3.back }, new Photo.View { From = new Vector3(0, 1, -.05f) } });

            yield return ShapeTests.Again(EditorLogic.fetch.ship.SaveShip(), report, result);
            yield return ShapeTests.Settle(alive);
            if (Ship.Count != count) { result.Fail("after save and reload the craft has " + Ship.Count + " parts instead of " + count); yield break; }
            List<Part> guns = Guns(Ship);
            for (int i = 0; i < designs.Length; i++) Matches(guns[i], "reloaded " + (i + 1), designs[i], result);
            Filled("after save and reload", result);
            Transform shape = Ship.First(p => p.partInfo.name == Box).transform.Find("model"); float size = Mathf.Pow(load / 23, 1 / 3f);     // KSP puts the model back to its usual size after OnStart
            if (Mathf.Abs(Mathf.Abs(shape.localScale.x) - size) > .01f) result.Fail("after save and reload the box is drawn " + shape.localScale.x + " times its usual size instead of " + size);
            string after = Holds(Ship.First(p => p.partInfo.name == Box));
            if (after != before) result.Fail("after save and reload the box holds " + after + " instead of " + before);
            EditorLogic.fetch.ship.SaveShip().Save(file);
        }

        static Vector3 Place(int i) { return new Vector3((i % 2 == 0 ? 2f : -2f) * (1 + i / 2), 0, 0); }
        static string Holds(Part box) { return string.Join(", ", box.Resources.Cast<PartResource>().Select(r => r.resourceName + " " + r.amount + "/" + r.maxAmount).OrderBy(s => s).ToArray()); }

        internal static void Settings(ConfigNode part, string design)
        {
            ConfigNode m = part.AddNode("MODULE");
            m.AddValue("name", Module); m.AddValue("isEnabled", "True"); m.AddValue("design", design); m.AddValue("asked", "True");
        }

        // ---- a mirrored pair through all eras

        static IEnumerator Pair(AvailablePart cockpit, string design, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = Tests.OnePartCraft(cockpit);
            var two = new[] { 1f, -1f }.Select(x => Tests.Hang(craft, PartOf(design), new Vector3(x, 0, 0), Ahead, null, null)).ToArray();
            for (int i = 0; i < 2; i++) { Settings(two[i], design); two[i].AddValue("sym", two[1 - i].GetValue("part")); }
            yield return Tests.Load(craft, cockpit, 3, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            List<Part> guns = Guns(Ship);
            if (guns.Count != 2 || guns[0].symmetryCounterparts.Count != 1) { result.Fail("test: the two guns did not load as a mirrored pair"); yield break; }
            Vector3[] places = guns.Select(At).ToArray();
            Quaternion[] turns = guns.Select(g => Quaternion.Inverse(Ship[0].transform.rotation) * g.transform.rotation).ToArray();
            Reach.CallStatic(Designer, "Open", guns[0]);
            yield return null;
            foreach (int era in new[] { 0, 1, 2, 4 })
            {
                string from = Now, to = Read(from + " era:" + era).ToString();
                yield return Take(to, result, alive);
                Twins(to, "era " + era, places, turns, result);
                yield return Undo(alive);
                Twins(from, "undo of era " + era, places, turns, result);
                if (Now != from) result.Fail("undo of era " + era + ": the window shows " + (Now ?? "no gun"));
                yield return Take(to, result, alive);
            }
            // within one era both follow
            string last = Now, wide = Read(last + " nx:2 cal:20").ToString();
            yield return Take(wide, result, alive);
            Twins(wide, "20 mm pair", places, turns, result);
            Reach.CallStatic(Designer, "Forget");
        }

        static Vector3 At(Part p) { return Ship[0].transform.InverseTransformPoint(p.transform.position); }

        static void Twins(string design, string when, Vector3[] places, Quaternion[] turns, Report.Result result)
        {
            List<Part> guns = Guns(Ship);
            if (Ship.Count != 3 || guns.Count != 2) { result.Fail(when + ": " + Ship.Count + " parts with " + guns.Count + " guns"); return; }
            if (guns[0].symmetryCounterparts.Count != 1 || guns[0].symmetryCounterparts[0] != guns[1]) result.Fail(when + ": no mirrored pair any more");
            string part = PartOf(design).name;
            foreach (Part g in guns)
            {
                if (g.partInfo.name != part) result.Fail(when + ": the part is " + g.partInfo.name + " instead of " + part);
                Matches(g, when, design, result);
                int i = Vector3.Distance(At(g), places[0]) < Vector3.Distance(At(g), places[1]) ? 0 : 1;
                float off = Vector3.Distance(At(g), places[i]) * 1000, turned = Quaternion.Angle(Quaternion.Inverse(Ship[0].transform.rotation) * g.transform.rotation, turns[i]);
                if (off > 1 || turned > .1f) result.Fail(when + string.Format(": moved {0:0.0} mm and turned {1:0.0} degrees", off, turned));
            }
        }

        // ---- the window, as a click would

        internal static IEnumerator Take(string design, Report.Result result, Action alive)
        {
            alive();
            if (Now == design) yield break;
            Reach.Set(Window, "message", "");
            Reach.Set(Window, "wanted", design);
            for (int i = 0; i < 300 && (Reach.Get(Window, "wanted") != null || Now != design && (string)Reach.Get(Window, "message") == ""); i++) yield return null;
            string said = (string)Reach.Get(Window, "message");
            if (!string.IsNullOrEmpty(said)) result.Fail("the window says: " + said);
            yield return ShapeTests.Settle(alive);
        }

        internal static IEnumerator Undo(Action alive)
        {
            ((Action)Reach.Get(Window, "undo"))();
            yield return ShapeTests.Settle(alive);
        }

        // ---- on the runway: all of them at once, each measured by its own rounds, heat and shells

        class Shot { public int Barrel; public string Round; public bool Tracer; public float At; }

        class Firing1
        {
            public string Name, Ammo; public Part Gun; public PartModule Weapon; public object Design, Figures; public Transform[] Barrels;
            public double Before, Last, First; public float Start = -1, End = -1, Hot = -1, Ready = -1, Stopped = -1; public bool Dry, Held, Sound; public List<Shot> Shots = new List<Shot>();
        }

        static double Left(Vessel v, string ammo) { return v.parts.Where(p => p.Resources.Contains(ammo)).Sum(p => p.Resources[ammo].amount); }

        internal static void Trigger(PartModule weapon, bool on)
        {
            weapon.GetType().GetMethod("AGFireToggle", Any).Invoke(weapon, new object[] { new KSPActionParam(KSPActionGroup.None, on ? KSPActionType.Activate : KSPActionType.Deactivate) });
        }

        static IEnumerator Firing(string file, string[] names, string[] designs, float most, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Runway(file, 1);
            alive();
            Vessel vessel = FlightGlobals.ActiveVessel;
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(8);         // hit points are set again and again in the first seconds
            List<Part> parts = Guns(vessel.parts);
            if (parts.Count != designs.Length) { result.Fail(parts.Count + " guns on the runway instead of " + designs.Length); yield break; }
            Part store = vessel.parts.FirstOrDefault(p => p.partInfo.name == Box);
            if (store != null)
            {
                List<string> holds = store.Resources.Cast<PartResource>().Select(r => r.resourceName).OrderBy(n => n, StringComparer.Ordinal).ToList();
                result.Notes.Add("on the runway the box holds " + Holds(store));
                SortedDictionary<string, float> wanted = Wanted(vessel.parts);
                if (wanted.Count > 0 && !holds.SequenceEqual(wanted.Keys)) result.Fail("on the runway the box holds " + string.Join(", ", holds.ToArray()) + " instead of " + string.Join(", ", wanted.Keys.ToArray()));
            }
            var guns = new List<Firing1>();
            for (int i = 0; i < parts.Count; i++)
            {
                Matches(parts[i], names[i] + " on the runway", designs[i], result);
                object d = Read(designs[i]);
                var g = new Firing1 { Name = names[i] + ": ", Gun = parts[i], Design = d, Figures = Reach.Call(d, "Figures"), Ammo = (string)Reach.Get(d, "Ammo"), Weapon = Reach.Module(parts[i], "ModuleWeapon") };
                g.Barrels = (Transform[])Reach.Get(g.Weapon, "fireTransforms");
                if (guns.Any(o => o.Ammo == g.Ammo)) result.Fail("test: two designs share " + g.Ammo);
                guns.Add(g);
                PartModule life = Reach.Module(parts[i], "HitpointTracker");
                if (life == null) result.Fail(g.Name + "no hit points");
                else
                {
                    float wanted = Mathf.Round(Number(g.Figures, "hits")), max = Number(life, "maxHitPoints"), has = Number(life, "Hitpoints");
                    result.Notes.Add(g.Name + has.ToString("0") + " of " + max.ToString("0") + " hit points, the window says " + wanted.ToString("0"));
                    if (Mathf.Abs(max - wanted) > 1 || Mathf.Abs(has - wanted) > 1) result.Fail(g.Name + has.ToString("0") + " of " + max.ToString("0") + " hit points instead of " + wanted.ToString("0"));
                }
                Reach.Call(g.Weapon, "EnableWeapon", false);
            }
            for (float from = Time.time; Time.time - from < 8 && guns.Any(g => Reach.Get(g.Weapon, "weaponState").ToString() != "Enabled");) yield return null;
            foreach (Firing1 g in guns)
            {
                if (Reach.Get(g.Weapon, "weaponState").ToString() != "Enabled") result.Fail(g.Name + "can't be switched on");
                Reach.Set(g.Weapon, "turret", null);
                g.Before = g.Last = Left(vessel, g.Ammo);
                Trigger(g.Weapon, true);
            }
            Assembly bda = guns[0].Weapon.GetType().Assembly;
            Type bullets = bda.GetType("BDArmory.Bullets.PooledBullet"), blasts = bda.GetType("BDArmory.FX.ExplosionFx");
            if (bullets == null || blasts == null) { result.Fail("test: BDArmory's classes were not found"); yield break; }
            var ages = new Dictionary<int, float>();        // a shell's object is used again and again: younger than before = a new round
            var starts = new Dictionary<int, float>();
            var exploded = new Dictionary<float, int>();
            float began = Time.fixedTime, pictureAt = began + 1.5f, longest = guns.Max(g => Number(g.Figures, "hot") * 1.3f + Number(g.Figures, "ready") * 1.3f) + 3;
            bool pictured = false;
            while (Time.fixedTime - began < longest && guns.Any(g => g.Ready < 0 && !g.Dry && !(g.Held && g.Hot < 0)))
            {
                yield return new WaitForFixedUpdate();
                float now = Time.fixedTime;
                alive();
                foreach (Firing1 g in guns)
                {
                    double left = Left(vessel, g.Ammo);
                    if (left < g.Last - .5) { if (g.Start < 0) { g.Start = now; g.First = left; } g.Last = left; g.End = now; }
                    bool hot = (bool)Reach.Get(g.Weapon, "isOverheated");
                    if (!g.Sound) { object voice = Reach.Get(g.Weapon, "audioSource"); g.Sound = voice != null && (bool)Reach.Get(voice, "isPlaying"); }
                    if (g.Hot < 0 && hot) { g.Hot = now; Trigger(g.Weapon, false); }
                    if (g.Hot > 0 && g.Ready < 0 && !hot) g.Ready = now;
                    if (g.Hot < 0 && !g.Held && left < g.Barrels.Length) { g.Dry = true; Trigger(g.Weapon, false); }
                    if (g.Hot < 0 && !g.Held && !g.Dry && g.Start > 0 && now - g.Start > Mathf.Max(most, Number(g.Figures, "hot") * 1.3f)) { g.Held = true; Trigger(g.Weapon, false); }
                }
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(bullets))
                {
                    int id = o.GetInstanceID();
                    float age = (float)Reach.Get(o, "timeAlive"), old;
                    bool fresh = !ages.TryGetValue(id, out old) || TurretDesignTests.Fresh(age, old);
                    ages[id] = age;
                    if (!fresh) continue;
                    Firing1 g = guns.FirstOrDefault(x => x.Gun == (Part)Reach.Get(o, "sourceWeapon"));
                    if (g == null) continue;
                    Vector3 at = ((Component)o).transform.position;
                    int best = -1; float least = .5f;
                    for (int i = 0; i < g.Barrels.Length; i++)
                    {
                        Vector3 way = at - g.Barrels[i].position;
                        float off = (way - Vector3.Dot(way, g.Barrels[i].forward) * g.Barrels[i].forward).magnitude;
                        if (off < least) { least = off; best = i; }
                    }
                    object kind = Reach.Get(o, "bullet");
                    g.Shots.Add(new Shot { Barrel = best, Round = kind == null ? "?" : (string)Reach.Get(kind, "name"), Tracer = (float)Reach.Get(o, "tracerLuminance") > 1, At = now });
                }
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(blasts))
                {
                    float at = (float)Reach.Get(o, "StartTime"), old;
                    int id = o.GetInstanceID();
                    if (starts.TryGetValue(id, out old) && old == at) continue;
                    starts[id] = at;
                    float mm = (float)Reach.Get(o, "Caliber");
                    exploded[mm] = (exploded.ContainsKey(mm) ? exploded[mm] : 0) + 1;
                }
                if (pictured || now < pictureAt) continue;
                pictured = true;
                yield return FlightTests.Screen(report, result, "designed_guns_firing");
            }
            foreach (Firing1 g in guns) { Trigger(g.Weapon, false); Reach.Call(g.Weapon, "DisableWeapon"); }
            result.Notes.Add("explosions by caliber: " + string.Join(", ", exploded.OrderBy(e => e.Key).Select(e => e.Key.ToString("0.0") + " mm " + e.Value).ToArray()));
            foreach (Firing1 g in guns) Judge(g, exploded, result);
            int lost = designs.Length + 2 - vessel.parts.Count;
            if (lost > 0) result.Fail(lost + " parts were lost while firing");
        }

        static void Judge(Firing1 g, Dictionary<float, int> exploded, Report.Result result)
        {
            float rate = Number(g.Figures, "rate"), hot = Number(g.Figures, "hot"), ready = Number(g.Figures, "ready"), cal = Number(g.Design, "cal");
            double used = g.Before - g.Last;
            float measured = g.End > g.Start ? (float)((g.First - g.Last) / (g.End - g.Start) * 60) : 0;
            int[] each = Enumerable.Range(0, g.Barrels.Length).Select(i => g.Shots.Count(s => s.Barrel == i)).ToArray();
            var clip = Reach.Get(g.Weapon, "fireSound") as UnityEngine.Object;
            string heat = g.Hot > 0 ? string.Format("overheated after {0:0.0} s (window {1:0.0}), ready after {2} (window {3:0.0})", g.Hot - g.Start, hot, g.Ready > 0 ? (g.Ready - g.Hot).ToString("0.0") + " s" : "more than the test waited", ready)
                : g.Dry ? "ran dry before it overheated (window " + hot.ToString("0.0") + " s)" : "did not overheat (window " + hot.ToString("0.0") + " s)";
            result.Notes.Add(g.Name + string.Format("{0:0} of {1:0} rounds in {2:0.0} s, {3:0} a minute (window {4:0}), shells seen per barrel {5}, {6}, sound {7}{8}", used, g.Before, g.End - g.Start, measured, rate, string.Join("/", each.Select(n => n.ToString()).ToArray()), heat, clip == null ? "none" : clip.name, g.Sound ? "" : " (silent)"));
            if (g.Start < 0) { result.Fail(g.Name + "did not fire (" + g.Before + " rounds on board, pointing at itself: " + Reach.Get(g.Weapon, "pointingAtSelf") + ")"); return; }
            if (Mathf.Abs(measured - rate) > .05f * rate) result.Fail(g.Name + string.Format("fires {0:0} a minute instead of {1:0}", measured, rate));
            if (each.Any(n => n == 0)) result.Fail(g.Name + "only " + each.Count(n => n > 0) + " of " + each.Length + " barrels fire");
            if (clip == null || !g.Sound) result.Fail(g.Name + "no firing sound");
            if (g.Hot > 0 && Mathf.Abs(g.Hot - g.Start - hot) > .15f * hot) result.Fail(g.Name + string.Format("overheats after {0:0.0} s, the window says {1:0.0}", g.Hot - g.Start, hot));
            if (g.Hot > 0 && (g.Ready < 0 || Mathf.Abs(g.Ready - g.Hot - ready) > .15f * ready)) result.Fail(g.Name + "cools in " + (g.Ready < 0 ? "?" : (g.Ready - g.Hot).ToString("0.0")) + " s, the window says " + ready.ToString("0.0"));
            if (g.Held) result.Fail(g.Name + "did not overheat, the window says after " + hot.ToString("0.0") + " s");
            // All barrels fire the same round at the same moment, and a shell may be credited to the barrel beside its own: so the belt is judged volley by volley.
            // Only shells first seen at a muzzle count: a shell already far away can look new too. BDArmory moves the belt on without a shot
            // when a gun comes due less than 0.0001 s before a step, so a round may now and then be left out; the shares of the rounds must stay right.
            string[] order = Rounds(g.Design);
            List<Shot> shots = g.Shots.Where(s => s.Barrel >= 0).ToList();
            List<List<Shot>> volleys = shots.GroupBy(s => s.At).OrderBy(v => v.Key).Select(v => v.ToList()).ToList();
            int mixed = volleys.Count(v => v.Any(s => s.Round != v[0].Round)), at = 0, skipped = 0;
            foreach (List<Shot> v in volleys)
            {
                int ahead = 0;
                while (ahead < order.Length && order[(at + ahead) % order.Length] != v[0].Round) ahead++;
                if (ahead > 0) skipped++;
                at = (at + ahead + 1) % order.Length;
            }
            result.Notes.Add(g.Name + "belt " + string.Join(" ", volleys.Take(8).Select(v => v[0].Round + (v.Any(s => s.Tracer) ? "*" : "") + " x" + v.Count).ToArray()) + " (* = tracer); a round left out before " + skipped + " of " + volleys.Count + " volleys, " + mixed + " mixed, " + (g.Shots.Count - shots.Count) + " shells first seen away from the muzzles");
            if (mixed > 0) result.Fail(g.Name + mixed + " of " + volleys.Count + " volleys are mixed");
            if (skipped > volleys.Count / 3) result.Fail(g.Name + "a round of the belt is left out before " + skipped + " of " + volleys.Count + " volleys");
            foreach (string kind in order.Distinct())
            {
                float want = order.Count(o => o == kind) / (float)order.Length, got = volleys.Count(v => v[0].Round == kind) / (float)Mathf.Max(1, volleys.Count);
                if (volleys.Count >= 12 && Mathf.Abs(got - want) > .1f) result.Fail(g.Name + string.Format("{0} is {1:0} % of the rounds instead of {2:0} %", kind, 100 * got, 100 * want));
            }
            int trace = (int)Reach.Get(g.Design, "trace"), lit = shots.Count(s => s.Tracer), should = trace == 0 ? 0 : shots.Count / trace;
            result.Notes.Add(g.Name + lit + " tracers among " + shots.Count + " rounds, one in " + trace + " wanted");
            if (Mathf.Abs(lit - should) > g.Barrels.Length) result.Fail(g.Name + lit + " tracers instead of " + should);
            bool explosive = ((string[])Reach.Get(g.Design, "Order")).Any(k => k == "HE" || k == "MINE");
            int bangs = exploded.Where(e => Mathf.Abs(e.Key - cal) < .3f).Sum(e => e.Value);
            if (explosive && bangs == 0) result.Fail(g.Name + "no explosion of a " + cal + " mm round was seen");
        }
    }
}
