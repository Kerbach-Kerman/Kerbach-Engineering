// Bomb bays: do the folding doors move as they should, and does every bomb fall clear once BDArmory has opened the bay?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class BayTests
    {
        const string BayPart = "kerbachShape.procedural.bomb.bay", Fuselage = "KerbachProceduralFuselage", Doors = "KerbachBayDoors";

        // kind = 5 or 6 (several allowed), cockpit = part with a weapon manager for the front, bomb = what hangs in it
        public static IEnumerator Folding(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            foreach (string kind in node.GetValues("kind"))
            {
                alive();
                Report.Result result = report.Add("folding doors, kind " + kind + (kind == "5" ? " (outwards)" : " (inwards)"));
                float began = Time.realtimeSinceStartup;
                yield return Fold(int.Parse(kind), Find(node.GetValue("cockpit")), Find(node.GetValue("bomb")), report, result, alive);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static IEnumerator Fold(int kind, AvailablePart cockpit, AvailablePart bomb, Report report, Report.Result result, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart info = Find(BayPart);
            yield return Tests.Load(Tests.OnePartCraft(info, Quaternion.Euler(90, 0, 0)), info, 1, report, result);
            if (result.Problems.Count > 0) yield break;
            Part part = EditorLogic.fetch.ship.parts[0];
            PartModule shape = Reach.Module(part, Fuselage), doors = Reach.Module(part, Doors);
            Reach.Set(shape, "length", 5f);
            ShapeTests.Each(shape, s => { Reach.Set(s, "width", 1.5f); Reach.Set(s, "height", 1.7f); });
            Reach.Set(doors, "width", .36f);
            Reach.Set(doors, "kind", 0);
            Reach.Call(shape, "Edited");
            yield return ShapeTests.Settle(alive);
            List<MeshFilter> panels = Panels(part);
            result.Notes.Add("kind 0: " + panels.Count + " doors");
            Matrix4x4 toPart = part.transform.worldToLocalMatrix;
            float[] slices = { -1.5f, 0.3f, 1.5f };
            float[][] plain = slices.Select(y => MountTests.Outline(panels, toPart, Vector3.zero, y)).ToArray();
            float half = Points(part, panels).Max(p => Mathf.Abs(p.x));

            Reach.Set(doors, "kind", kind);
            Reach.Set(doors, "opens", 170f);
            Reach.Call(shape, "Edited");
            yield return ShapeTests.Settle(alive);
            Closed(part, slices, plain, "in the hangar, shut", result);
            yield return Picture(part, "bay_" + kind + "_shut", report, result);

            Reach.Call(doors, "Toggle");
            float from = Time.realtimeSinceStartup;
            yield return null;
            while ((bool)Reach.Get(doors, "IsMoving") && Time.realtimeSinceStartup - from < 6) yield return null;
            float took = Time.realtimeSinceStartup - from;
            yield return ShapeTests.Settle(alive);
            result.Notes.Add("open after " + took.ToString("0.00") + " s");
            if (!(bool)Reach.Get(doors, "IsOpen")) result.Fail("the doors did not open");
            else if (took > 2.1f) result.Fail("took " + took.ToString("0.0") + " s to open; BDArmory waits 2");
            Opened(part, kind, half, result);
            yield return Picture(part, "bay_" + kind + "_open", report, result);

            Reach.Call(doors, "Toggle");
            from = Time.realtimeSinceStartup;
            yield return null;
            while ((bool)Reach.Get(doors, "IsMoving") && Time.realtimeSinceStartup - from < 6) yield return null;
            yield return ShapeTests.Settle(alive);
            Closed(part, slices, plain, "shut again", result);

            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            yield return ShapeTests.Again(saved, report, result);
            if (result.Problems.Count > 0) { Tests.LogProblems(report, errors, result); yield break; }
            yield return ShapeTests.Settle(alive);
            part = EditorLogic.fetch.ship.parts[0];
            doors = Reach.Module(part, Doors);
            if ((int)Reach.Get(doors, "kind") != kind || (float)Reach.Get(doors, "opens") != 170) result.Fail("after save and reload: kind " + Reach.Get(doors, "kind") + ", opens to " + Reach.Get(doors, "opens"));
            Closed(part, slices, plain, "after save and reload", result);

            // a cockpit in front, for its weapon manager; the bomb hangs from the middle of the roof (the skin is .85 m up there, the wall 6 cm)
            AttachNode front = part.FindAttachNode("top"), hook = bomb.partPrefab.srfAttachNode;
            Tests.Snap(saved, cockpit, "top", front.position, front.orientation, "bottom");
            Quaternion lies = Quaternion.Inverse(Quaternion.Euler(90, 0, 0));
            Tests.Hang(saved, bomb, new Vector3(0, 0, -.78f) - lies * hook.position, lies, null, null);
            string file = Path.Combine(report.Folder, "bay.craft");
            saved.Save(file);
            yield return Scenes.Runway(file, 1);
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != 3) result.Fail("runway: " + vessel.parts.Count + " parts instead of 3");
            else yield return Drop(vessel, "bay_" + kind, report, result, alive);
            Tests.LogProblems(report, errors, result);
        }

        static AvailablePart Find(string name)
        {
            AvailablePart part = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (part == null) throw new Exception("no loaded part is called " + name);
            return part;
        }

        static List<MeshFilter> Panels(Part part)
        {
            return part.FindModelTransforms("BayDoor").Where(t => t.gameObject.activeInHierarchy).Select(t => t.GetComponent<MeshFilter>()).ToList();
        }

        static List<Vector3> Points(Part part, IEnumerable<MeshFilter> meshes)
        {
            return meshes.SelectMany(f => f.sharedMesh.vertices.Select(v => part.transform.InverseTransformPoint(f.transform.TransformPoint(v)))).ToList();
        }

        // The doors, shut, against the plain doors of the same opening: the same skin except where a hinge stands out.
        static void Closed(Part part, float[] slices, float[][] plain, string when, Report.Result result)
        {
            List<MeshFilter> panels = Panels(part);
            if (panels.Count != 4) { result.Fail(when + ": " + panels.Count + " doors instead of 4"); return; }
            float turned = panels.Max(p => Quaternion.Angle(p.transform.localRotation, Quaternion.identity));
            if (turned > 0.1f) result.Fail(when + ": a door is turned by " + turned.ToString("0.0") + " degrees");
            Matrix4x4 toPart = part.transform.worldToLocalMatrix;
            int off = 0, seen = 0;
            float most = 0;
            for (int i = 0; i < slices.Length; i++)
            {
                float[] now = MountTests.Outline(panels, toPart, Vector3.zero, slices[i]);
                for (int d = 0; d < now.Length; d++)
                {
                    if (plain[i][d] <= 0) continue;
                    seen++;
                    float by = Mathf.Abs(now[d] - plain[i][d]);
                    most = Mathf.Max(most, by);
                    if (by > 0.015f) off++;
                }
            }
            result.Notes.Add(string.Format("{0}: 4 doors, more than 15 mm from the plain doors' skin in {1} of {2} directions, at most {3:0} mm", when, off, seen, most * 1000));
            if (seen == 0) result.Fail("test: the plain doors were not found");
            else if (off > seen / 4) result.Fail(when + ": the doors do not lie where the skin was");
        }

        static void Opened(Part part, int kind, float half, Report.Result result)
        {
            List<MeshFilter> panels = Panels(part);
            if (panels.Count != 4) return;
            List<Vector3>[] points = panels.Select(p => Points(part, new[] { p })).ToArray();
            // the way out: nothing may be nearer to the middle than this
            float free = points.SelectMany(p => p).Min(p => Mathf.Abs(p.x)), wide = points.SelectMany(p => p).Max(p => Mathf.Abs(p.x));
            float low = points.SelectMany(p => p).Max(p => p.z);
            result.Notes.Add(string.Format("open: {0:0.00} m free in the middle of {1:0.00}; the doors reach {2:0.00} m to the side and {3:0.00} below the middle (the body: 0.75 and 0.85)", 2 * free, 2 * half, wide, low));
            for (int i = 0; i < 4; i++)
            {
                float near = Enumerable.Range(0, 4).Where(j => j != i).Min(j => points[i].Min(a => points[j].Min(b => (a - b).sqrMagnitude)));
                if (Mathf.Sqrt(near) > 0.04f) result.Fail(string.Format("open: half door {0} hangs {1:0} mm away from every other one", i + 1, Mathf.Sqrt(near) * 1000));
            }
            if (kind == 5 && free < 0.85f * half) result.Fail("open: the doors stand in the way");
            if (kind == 6 && free < 0.35f * half) result.Fail("open: less than a third of the opening is free");
            if (kind == 6 && wide > 0.77f) result.Fail("open: the doors reach out of the body's side");
        }

        static IEnumerator Picture(Part part, string name, Report report, Report.Result result)
        {
            // from below, below and in front, straight ahead
            yield return ShapeTests.Look(report, result, name, new[] { new Photo.View { From = new Vector3(0, 0.05f, 1) }, new Photo.View { From = new Vector3(0.6f, 0.8f, 0.9f) }, new Photo.View { From = Vector3.up },
                new Photo.View { From = new Vector3(0.5f, 0.6f, 0.8f), At = new Vector3(0.5f, 1.5f, 0.7f), Distance = 2.5f } });
        }

        // craft = path from KSP's folder (a copy is used, the file is only read): every bomb in its bay is dropped by the craft's own weapon manager
        // place = parts that must be where the file has them (several allowed); rudders = numbers of two control surfaces that must swing the same way
        public static IEnumerator Craft(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            SolidTests.Shut(craft, BayPart);
            string file = Path.Combine(report.Folder, "drops.craft");
            craft.Save(file);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 12, true);
            Vessel vessel = FlightGlobals.ActiveVessel;
            ConfigNode[] parts = craft.GetNodes("PART");
            if (vessel.parts.Count != parts.Length) { result.Fail("only " + vessel.parts.Count + " of " + parts.Length + " parts are there"); yield break; }
            Quaternion lies = Quaternion.Inverse(KSPUtil.ParseQuaternion(parts[0].GetValue("rot")));
            Vector3 middle = KSPUtil.ParseVector3(parts[0].GetValue("pos"));
            foreach (string name in node.GetValues("place"))
                foreach (ConfigNode p in parts.Where(p => p.GetValue("part").StartsWith(name.Replace('_', '.') + "_")))
                {
                    string id = p.GetValue("part");
                    uint number = uint.Parse(id.Substring(id.LastIndexOf('_') + 1));
                    Part now = vessel.parts.FirstOrDefault(x => x.craftID == number);
                    float off = now == null ? 99 : Vector3.Distance(lies * (KSPUtil.ParseVector3(p.GetValue("pos")) - middle), vessel.rootPart.transform.InverseTransformPoint(now.transform.position));
                    result.Notes.Add(id + ": " + (off * 1000).ToString("0") + " mm from its place in the file");
                    if (off > 0.08f) result.Fail(id + " is " + (off * 1000).ToString("0") + " mm from its place");
                }
            yield return Drop(vessel, "drops", report, result, alive, node.HasValue("rudders") ? node.GetValue("rudders").Split(',').Select(n => uint.Parse(n.Trim())).ToArray() : null);
            Tests.LogProblems(report, errors, result);
        }

        static IEnumerator Rudders(Vessel vessel, uint[] pair, Report.Result result, Action alive)
        {
            List<ModuleControlSurface> surfaces = pair.Select(id => vessel.parts.First(p => p.craftID == id).FindModuleImplementing<ModuleControlSurface>()).ToList();
            Transform root = vessel.rootPart.transform;
            float[] before = surfaces.Select(s => FlapTests.Middle(s, root).x).ToArray();
            FlightInputCallback yaw = s => s.yaw = 1;
            vessel.OnFlyByWire += yaw;
            for (float from = Time.time; Time.time - from < 2;) { alive(); yield return new WaitForFixedUpdate(); }
            float[] moved = surfaces.Select((s, i) => FlapTests.Middle(s, root).x - before[i]).ToArray();
            vessel.OnFlyByWire -= yaw;
            result.Notes.Add(string.Format("full right rudder: the two rudders swing {0:0} and {1:0} mm to the right", moved[0] * 1000, moved[1] * 1000));
            if (moved.Any(m => Mathf.Abs(m) < 0.005f)) result.Fail("a rudder does not move");
            else if (moved[0] * moved[1] < 0) result.Fail("the two rudders turn opposite ways");
            else if (moved[0] < 0) result.Fail("both rudders turn to the left for right rudder");
        }

        // Held in the air: choosing the bombs must open the bay, and then each one must fall clear.
        static IEnumerator Drop(Vessel vessel, string name, Report report, Report.Result result, Action alive, uint[] rudders = null)
        {
            Part bay = vessel.parts.First(p => p.partInfo.name == BayPart);
            List<Part> bombs = vessel.parts.Where(p => p.partInfo.name.StartsWith("kerbachBomb")).ToList();
            PartModule manager = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName == "MissileFire");
            if (manager == null || bombs.Count == 0) { result.Fail("test: " + (manager == null ? "no weapon manager" : "no bombs")); yield break; }
            for (float from = Time.time; Time.time - from < 3;) { alive(); yield return new WaitForFixedUpdate(); }
            yield return Aloft.Lift(vessel, 1500, 0, p => bombs.Contains(p), result, alive);
            if (vessel == null || result.Problems.Any(p => p.StartsWith("test:"))) yield break;
            if (rudders != null) yield return Rudders(vessel, rudders, result, alive);

            var mover = bay.FindModuleImplementing<ModuleAnimateGeneric>();
            if (mover.animTime > 0.01f) result.Fail("the doors were not shut at the start");
            int bare = bombs.Count(b => !b.ShieldedFromAirstream), all = vessel.parts.Count, total = bombs.Count;
            result.Notes.Add((total - bare) + " of " + total + " bombs shielded with the doors shut");
            if (bare > 0) result.Fail(bare + " bombs are not shielded with the doors shut");
            foreach (PartModule b in bombs.SelectMany(b => b.Modules.Cast<PartModule>()).Where(m => m.moduleName == "MissileLauncher"))
                if (!(bool)Reach.Get(b, "inCargoBay")) result.Notes.Add(b.part.partInfo.name + ": BDArmory did not note that it is in a bay");

            for (int dropped = 0; dropped < total; dropped++)
            {
                alive();
                if (!Choose(manager)) { result.Fail("BDArmory lists no more bombs, " + bombs.Count + " are left"); yield break; }
                // choosing another kind of bomb may move the doors again, so look each time
                for (int i = 0; i < 5; i++) yield return new WaitForFixedUpdate();
                float since = Time.time;
                while (Time.time - since < 4 && (mover.IsMoving() || mover.animSwitch)) { alive(); yield return new WaitForFixedUpdate(); }
                if (mover.animSwitch)
                {
                    result.Fail(dropped == 0 ? "BDArmory did not open the bay" : "BDArmory shut the bay again when the next kind of bomb was chosen, with " + bombs.Count + " bombs left");
                    mover.Toggle();
                    for (since = Time.time; Time.time - since < 3;) { alive(); yield return new WaitForFixedUpdate(); }
                }
                if (dropped == 0)
                {
                    result.Notes.Add("a bomb was chosen; doors open after " + (Time.time - since).ToString("0.0") + " s");
                    for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
                    yield return FlightTests.Screen(report, result, name + "_open_in_flight");
                }
                Dictionary<Part, Vector3> at = bombs.ToDictionary(b => b, b => bay.transform.InverseTransformPoint(b.transform.position));
                Part loose = null;
                for (float from = Time.time; ReferenceEquals(loose, null) && Time.time - from < 4;)
                {
                    // BDArmory threw an error of its own after the Lancaster's last bomb: note it and see whether the bomb went
                    try { Reach.Call(manager, "FireMissile"); }
                    catch (System.Reflection.TargetInvocationException e) { result.Notes.Add("BDArmory's own error while bomb " + (dropped + 1) + " went: " + e.InnerException.Message); }
                    for (int i = 0; i < 10 && ReferenceEquals(loose, null); i++)
                    {
                        yield return new WaitForFixedUpdate();
                        loose = bombs.FirstOrDefault(b => b == null || b.vessel != vessel);
                    }
                    alive();
                }
                if (ReferenceEquals(loose, null)) { result.Fail("BDArmory did not let go of bomb " + (dropped + 1) + " of " + total + " (its clearance check, or still shielded)"); yield break; }
                Vector3 start = at[loose];
                string what = "bomb " + (dropped + 1) + " (" + loose.partInfo.name + ", " + start.y.ToString("+0.00;-0.00") + " m ahead of the bay's middle): ";
                if (loose == null) { bombs.Remove(loose); result.Fail(what + "was destroyed at once"); continue; }
                Quaternion stood = loose.transform.rotation;
                bool clear = false;
                float aside = 0, turned = 0, let = Time.time;
                while (!clear && Time.time - let < 3 && loose != null)
                {
                    alive();
                    Vector3 off = bay.transform.InverseTransformPoint(loose.transform.position) - start;
                    aside = Mathf.Max(aside, new Vector2(off.x, off.y).magnitude);
                    turned = Mathf.Max(turned, Quaternion.Angle(stood, loose.transform.rotation));
                    clear = off.z > 5;
                    yield return new WaitForFixedUpdate();
                }
                bombs.Remove(loose);
                if (!clear) result.Fail(what + (loose == null ? "was destroyed" : "did not fall clear in 3 s"));
                else result.Notes.Add(what + string.Format("5 m below after {0:0.0} s, {1:0.00} m aside, turned {2:0} degrees", Time.time - let, aside, turned));
                if (clear && (aside > 0.5f || turned > 25)) result.Fail(what + "touched something on its way out");
            }
            if (vessel.parts.Count != all - total) result.Fail("the craft has " + vessel.parts.Count + " parts instead of " + (all - total));
        }

        // The first kind of bomb in BDArmory's own list, as the player chooses it.
        internal static bool Choose(PartModule manager, string kind = "Bomb")
        {
            var weapons = (IList)Reach.Get(manager, "weaponArray");
            for (int i = 1; i < weapons.Count; i++)
                if (weapons[i] != null && Reach.Call(weapons[i], "GetWeaponClass").ToString() == kind)
                {
                    if ((int)Reach.Get(manager, "weaponIndex") != i) Reach.Call(manager, "CycleWeapon", i);
                    return true;
                }
            return false;
        }
    }
}
