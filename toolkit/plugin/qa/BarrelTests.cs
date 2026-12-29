// Several guns in one part: does every barrel fire, how fast, with which shell, sound and group name; does a caliber chosen
// in the hangar survive save, reload and launch; and how many hits does the whole part take?
// BDArmory is reached by name, so this builds without it.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class BarrelTests
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        class Line { public string Part, Choice, Shell; public int Slot, Barrels; public float Rate; }

        // on = a cockpit with its own weapon manager; choice = module, field that holds the caliber
        // gun = part, caliber or -, place on the ammo slider, barrels, rounds a minute of all together, shell that must come out
        // ammo = part of an ammunition box (several); hits = shell, velocity: struck until each gun part is gone
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int errors = report.ErrorCount;
            AvailablePart root = Info(node.GetValue("on"));
            List<Line> lines = node.GetValues("gun").Select(Read).ToList();
            string[] choice = node.HasValue("choice") ? node.GetValue("choice").Split(',').Select(c => c.Trim()).ToArray() : null;

            yield return Scenes.Editor();
            ConfigNode craft = Tests.OnePartCraft(root);
            // the guns' barrels (-Z) forward (+Y of a cockpit), their tops to its roof (-Z), side by side and clear of the cockpit
            Quaternion ahead = Quaternion.LookRotation(Vector3.down, Vector3.back);
            for (int i = 0; i < lines.Count; i++) Tests.Hang(craft, Info(lines[i].Part), new Vector3((i % 2 == 0 ? 2f : -2f) * (1 + i / 2), 0, 0), ahead, null, null);
            string[] boxes = node.GetValues("ammo");
            for (int i = 0; i < boxes.Length; i++) Tests.Hang(craft, Info(boxes[i]), new Vector3(0, -2 - 0.5f * i, 0), Quaternion.identity, null, null);
            int count = craft.GetNodes("PART").Length;
            yield return Tests.Load(craft, root, count, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);

            // choose, as the part menu does
            for (int i = 0; i < lines.Count; i++)
            {
                Part part = EditorLogic.fetch.ship.parts[i + 1];
                PartModule gun = Reach.Module(part, "ModuleWeapon");
                if (lines[i].Choice != "-")
                {
                    PartModule holder = Reach.Module(part, choice[0]);
                    if (holder == null) { result.Fail(part.partInfo.name + " has no " + choice[0]); yield break; }
                    BaseField field = holder.Fields[choice[1]];
                    object old = field.GetValue(holder);
                    field.SetValue(lines[i].Choice, holder);
                    field.uiControlEditor.onFieldChanged(field, old);
                }
                gun.Fields["AmmoTypeNum"].SetValue((float)lines[i].Slot, gun);
                Reach.Call(gun, "SetupAmmo", null, null, false);
                Same(gun, lines[i], choice, "in the hangar", result);
            }
            yield return ShapeTests.Settle(alive);
            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return ShapeTests.Again(saved, report, result);
            yield return ShapeTests.Settle(alive);
            if (EditorLogic.fetch.ship.parts.Count != count) { result.Fail("parts are missing after save and reload"); yield break; }
            for (int i = 0; i < lines.Count; i++) Same(Reach.Module(EditorLogic.fetch.ship.parts[i + 1], "ModuleWeapon"), lines[i], choice, "after save and reload", result);

            string file = Path.Combine(report.Folder, "barrels.craft");
            EditorLogic.fetch.ship.SaveShip().Save(file);
            yield return Scenes.Runway(file, 1);
            alive();
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != count) { result.Fail("only " + vessel.parts.Count + " of " + count + " parts are on the runway"); yield break; }
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);
            List<Part> parts = vessel.parts.Skip(1).Take(lines.Count).ToList();
            result.Notes.Add("weapon groups: " + string.Join(", ", parts.Select(p => (string)Reach.Get(Reach.Module(p, "ModuleWeapon"), "shortName")).Distinct().ToArray()));
            for (int i = 0; i < lines.Count; i++)
            {
                PartModule gun = Reach.Module(parts[i], "ModuleWeapon");
                Same(gun, lines[i], choice, "on the runway", result);
                yield return Fire(gun, lines[i], (i + 1) + " ", report, result, alive);
            }
            if (node.HasValue("hits")) yield return Hit(node.GetValue("hits"), parts, result, alive);
            Tests.LogProblems(report, errors, result);
        }

        static Line Read(string text)
        {
            string[] w = text.Split(',').Select(x => x.Trim()).ToArray();
            return new Line { Part = w[0], Choice = w[1], Slot = int.Parse(w[2]), Barrels = int.Parse(w[3]), Rate = float.Parse(w[4]), Shell = w[5] };
        }

        static AvailablePart Info(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no such part: " + name);
            return info;
        }

        static void Same(PartModule gun, Line line, string[] choice, string when, Report.Result result)
        {
            string name = gun.part.partInfo.name + " " + when + ": ";
            string shell = (string)Reach.Get(gun, "currentType");
            if (shell != line.Shell) result.Fail(name + "loads " + shell + " instead of " + line.Shell);
            if (line.Choice == "-") return;
            PartModule holder = Reach.Module(gun.part, choice[0]);
            string has = (string)holder.Fields[choice[1]].GetValue(holder);
            if (has != line.Choice) result.Fail(name + "caliber " + has + " instead of " + line.Choice);
        }

        // Two seconds of fire. Every shell that is less than 20 m out is given to the barrel whose line it is nearest to.
        static IEnumerator Fire(PartModule gun, Line line, string number, Report report, Report.Result result, Action alive)
        {
            alive();
            string name = number + gun.part.partInfo.name + " (" + Reach.Get(gun, "shortName") + "): ";
            Type type = gun.GetType(), shell = type.Assembly.GetType("BDArmory.Bullets.PooledBullet");
            if (shell == null) { result.Fail("test: no class PooledBullet"); yield break; }
            var barrels = (Transform[])Reach.Get(gun, "fireTransforms");
            if (barrels.Length != line.Barrels) result.Fail(name + barrels.Length + " barrels instead of " + line.Barrels);
            Reach.Call(gun, "EnableWeapon", false);
            for (float from = Time.time; Time.time - from < 6 && Reach.Get(gun, "weaponState").ToString() != "Enabled";) yield return null;
            Reach.Set(gun, "turret", null);     // it would follow the mouse
            int ammo = PartResourceLibrary.Instance.GetDefinition((string)Reach.Get(gun, "ammoName")).id;
            double before, room;
            gun.vessel.GetConnectedResourceTotals(ammo, out before, out room);
            var seen = new int[barrels.Length];
            var calibers = new HashSet<float>();
            var sound = false;
            double first = before, last = before;
            float start = -1, end = -1;
            MethodInfo trigger = type.GetMethod("AGFireToggle", Any);
            trigger.Invoke(gun, new object[] { new KSPActionParam(KSPActionGroup.None, KSPActionType.Activate) });
            for (float from = Time.time; Time.time - from < 2;)
            {
                yield return new WaitForFixedUpdate();
                double now;
                gun.vessel.GetConnectedResourceTotals(ammo, out now, out room);
                if (now < last - 0.5) { if (start < 0) { start = Time.fixedTime; first = now; } last = now; end = Time.fixedTime; }
                object voice = Reach.Get(gun, "audioSource");      // by name, so that the build needs no audio library
                if (voice != null && (bool)Reach.Get(voice, "isPlaying")) sound = true;
                foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(shell))
                {
                    Vector3 at = ((Component)o).transform.position;
                    int best = -1;
                    float least = 0.12f;
                    for (int i = 0; i < barrels.Length; i++)
                    {
                        Vector3 way = at - barrels[i].position;
                        float along = Vector3.Dot(way, barrels[i].forward);
                        if (along < 0 || along > 20) continue;
                        float off = (way - along * barrels[i].forward).magnitude;
                        if (off < least) { least = off; best = i; }
                    }
                    if (best < 0) continue;
                    seen[best]++;
                    calibers.Add((float)Reach.Get(o, "caliber"));
                }
            }
            yield return FlightTests.Screen(report, result, "barrels_" + number.Trim() + "_" + gun.part.partInfo.name);
            trigger.Invoke(gun, new object[] { new KSPActionParam(KSPActionGroup.None, KSPActionType.Deactivate) });
            Reach.Call(gun, "DisableWeapon");
            if ((bool)Reach.Get(gun, "pointingAtSelf")) result.Fail(name + "points at its own craft");
            float rate = end > start ? (float)((first - last) / (end - start) * 60) : 0;
            var clip = Reach.Get(gun, "fireSound") as UnityEngine.Object;
            result.Notes.Add(name + string.Format("{0:0} rounds used, {1:0} a minute, shells seen per barrel {2}, caliber {3} mm, sound {4}{5}, barrage {6}",
                before - last, rate, string.Join(" / ", seen.Select(s => s.ToString()).ToArray()), string.Join(" and ", calibers.Select(c => c.ToString("0.0")).ToArray()),
                clip == null ? "none" : clip.name, sound ? "" : " (silent)", Reach.Get(gun, "useRippleFire")));
            if (before - last < 1) result.Fail(name + "did not fire (" + before + " rounds on board)");
            else if (Mathf.Abs(rate - line.Rate) > 0.07f * line.Rate) result.Fail(name + string.Format("fires {0:0} a minute instead of {1:0}", rate, line.Rate));
            if (seen.Any(s => s == 0)) result.Fail(name + "only " + seen.Count(s => s > 0) + " of " + seen.Length + " barrels fire");
            if (clip == null || !sound) result.Fail(name + "no firing sound");
            yield return new WaitForSeconds(1);
        }

        // BDArmory's own sum for a bullet that strikes, again and again. The shot itself is not flown.
        static IEnumerator Hit(string text, List<Part> parts, Report.Result result, Action alive)
        {
            string[] w = text.Split(',').Select(x => x.Trim()).ToArray();
            Assembly bda = Reach.Module(parts[0], "ModuleWeapon").GetType().Assembly;
            object all = Reach.Static(bda.GetType("BDArmory.Bullets.BulletInfo"), "bullets");
            object shell = all.GetType().GetProperty("Item", new[] { typeof(string) }).GetValue(all, new object[] { w[0] });
            float mass = (float)Reach.Get(shell, "bulletMass"), caliber = (float)Reach.Get(shell, "caliber"), speed = float.Parse(w[1]);
            Type strike = bda.GetTypes().First(t => t.Name == "PartExtensions");
            object bullet = Enum.Parse(bda.GetTypes().First(t => t.Name == "ExplosionSourceType"), "Bullet");
            foreach (Part part in parts)
            {
                alive();
                string name = part.partInfo.name;
                PartModule life = Reach.Module(part, "HitpointTracker");
                if (life == null) { result.Fail(name + " has no hit points"); continue; }
                float full = (float)Reach.Get(life, "Hitpoints"), one = 0;
                int hits = 0;
                while (hits < 500 && part != null && part.State != PartStates.DEAD && (float)Reach.Get(life, "Hitpoints") > 0)
                {
                    Reach.CallStatic(strike, "AddBallisticDamage", part, mass, caliber, 1f, 2f, 1f, speed, bullet, false);
                    if (++hits == 1) one = full - (float)Reach.Get(life, "Hitpoints");
                }
                yield return new WaitForSeconds(0.5f);
                bool gone = part == null || part.State == PartStates.DEAD;
                result.Notes.Add(string.Format("{0}: {1:0} hit points, one {2} takes {3:0.0}, {4} hits {5}", name, full, w[0], one, hits, gone ? "destroy the whole part" : "do NOT destroy it"));
            }
        }
    }
}
