// What a battle costs: the time KSP needs for one physics step and one picture with more and more craft, and how much of it is BDArmory's.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class CrowdTests
    {
        // craft (several) = path from KSP's folder, only read, taken in turn; count (several, rising) = how many craft; seconds = length of each measurement
        // mode = standing: set down on the grass, more and more; at the end once more with Physics Range Extender's range at range km
        // rounds (with fighting, needs KerbachBattle.dll) = how often to compare that add-on off, on, and on with nothing drawn, seconds each; screen = e.g. 5120x2160; view = fighter: seen from a craft in the fight
        // mode = fighting: in the air with BDArmory's AI, first just flying, then two teams against each other with their guns
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int[] counts = node.GetValues("count").Select(int.Parse).ToArray();
            if (counts.Length == 0) throw new Exception("the test names no count");
            float seconds = FlightTests.Number(node, "seconds", 15), range = FlightTests.Number(node, "range", 0);
            List<string> crafts = Crowd.Copies(node, report);
            Type pre = Crowd.Named("PhysicsRangeExtender.PreSettings"), extender = Crowd.Named("PhysicsRangeExtender.PhysicsRangeExtender");
            object oldRange = Reach.Static(pre, "GlobalRange");
            int oldSync = QualitySettings.vSyncCount, oldRate = Application.targetFrameRate;
            // detail = bytes: times every method of BDArmory at least that long instead of BDArmory as a whole
            int detail = (int)FlightTests.Number(node, "detail", 0);
            Meter meter = null;
            profile = null;
            Tests.Afterwards = () =>
            {
                if (meter != null) meter.Stop();
                if (profile != null) profile.Stop();
                if (compare) { Force(-1); Cameras(true); Screen.SetResolution(1280, 720, false); }
                compare = false;
                profile = null;
                QualitySettings.vSyncCount = oldSync;
                Application.targetFrameRate = oldRate;
                Crowd.Put(pre, "GlobalRange", oldRange);
                Reach.CallStatic(extender, "UpdateRanges", false);
            };
            int errors = report.ErrorCount;
            yield return Scenes.Runway(crafts[0], 1);
            compare = node.HasValue("rounds");
            rounds = (int)FlightTests.Number(node, "rounds", 0);
            fromFighter = node.GetValue("view") == "fighter";
            string[] size = (node.GetValue("screen") ?? "").Split('x');
            if (size.Length == 2) { Screen.SetResolution(int.Parse(size[0]), int.Parse(size[1]), false); yield return Wait(2, alive); }
            result.Notes.Add("window " + Screen.width + " x " + Screen.height);
            // the measurement must not wait for the screen
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            if (compare) Force(0);
            meter = Meter.Start(detail == 0);
            if (detail > 0) { profile = Profile.Start("BDArmory", detail, alive); result.Notes.Add(profile.Counted); }
            result.Notes.Add(string.Format("{0}, {1} threads; physics range {2} km; methods timed: {3}", SystemInfo.processorType, SystemInfo.processorCount, oldRange, meter.Counted));
            Vessel anchor = FlightGlobals.ActiveVessel;
            anchor.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            yield return Wait(5, alive);
            yield return Measure(meter, report, result.Name + ": 1 standing", seconds, alive);
            if (node.GetValue("mode") == "fighting") yield return Fighting(anchor, crafts, counts, seconds, meter, result, report, alive);
            else yield return Standing(anchor, crafts, counts, seconds, meter, result, report, alive);

            if (range > 0)
            {
                Crowd.Put(pre, "GlobalRange", (int)range);
                Reach.CallStatic(extender, "UpdateRanges", false);
                yield return Wait(5, alive);
                yield return Measure(meter, report, result.Name + ": the same with a physics range of " + range + " km", seconds, alive);
            }
            Tests.LogProblems(report, errors, result);
        }

        static Profile profile;
        static bool compare, fromFighter;
        static int rounds;

        // KerbachBattle.dll: 0 = off, 1 = on, -1 = as KSP's settings say
        static void Force(int on) { Crowd.Put(Crowd.Named("KerbachEngineering.Battle"), "Force", on); }

        static readonly List<Camera> dark = new List<Camera>();
        static void Cameras(bool on)
        {
            if (!on) foreach (Camera c in Camera.allCameras) { c.enabled = false; dark.Add(c); }
            else { foreach (Camera c in dark) if (c != null) c.enabled = true; dark.Clear(); }
        }

        class Sum { public double Step, Mod, Took, Game, Frames, Fired; public int Steps, Lit; }

        // The same fight by turns with the add-on off, on, and on with no camera drawing, so that what changes in the fight hits all three alike.
        static IEnumerator Compare(Meter meter, Report report, string name, List<Vessel> all, float seconds, Action alive)
        {
            Report.Result own = report.Add(name);
            string[] names = { "add-on off", "add-on on", "on, nothing drawn" };
            var sums = names.Select(n => new Sum()).ToArray();
            var each = names.Select(n => new List<string>()).ToArray();
            float began = Time.realtimeSinceStartup;
            string told = "";
            for (int round = 0; round < rounds; round++)
                for (int k = 0; k < 3; k++)
                {
                    int way = (round + k) % 3;
                    Force(way == 0 ? 0 : 1);
                    Cameras(way != 2);
                    yield return Wait(1, alive);
                    meter.Clear();
                    float real = Time.realtimeSinceStartup, game = Time.time;
                    int frames = 0;
                    double full = all.Sum(v => Rounds(v));
                    while (Time.realtimeSinceStartup - real < seconds) { alive(); yield return null; frames++; }
                    Sum s = sums[way];
                    double took = Time.realtimeSinceStartup - real, went = Time.time - game;
                    s.Took += took; s.Game += went; s.Frames += frames;
                    s.Steps += meter.Steps.Count; s.Step += meter.Steps.Sum(); s.Mod += meter.InStep(0);
                    s.Lit = Math.Max(s.Lit, Camera.allCamerasCount);
                    s.Fired += full - all.Sum(v => Rounds(v));
                    each[way].Add(string.Format("{0:0}%", 100 * went / took));
                    if (way == 1) told = (string)Reach.CallStatic(Crowd.Named("KerbachEngineering.Battle"), "Told");
                }
            Cameras(true);
            Force(0);
            own.Seconds = Time.realtimeSinceStartup - began;
            for (int way = 0; way < 3; way++)
            {
                Sum s = sums[way];
                if (s.Steps == 0 || s.Frames == 0) { own.Fail("test: no physics step was timed"); continue; }
                own.Notes.Add(string.Format("{0}: game speed {1:0}% (by turns {2}), {3:0.0} pictures a second; physics step {4:0.00} ms, of it BDArmory {5:0.00}; not physics {6:0.0} ms a picture; cameras {7}; {8:0} rounds fired and lost for each second of the game",
                    names[way], 100 * s.Game / s.Took, string.Join(", ", each[way].ToArray()), s.Frames / s.Took, s.Step / s.Steps, s.Mod / s.Steps, (s.Took * 1000 - s.Step) / s.Frames, s.Lit, s.Game > 0 ? s.Fired / s.Game : 0));
            }
            own.Notes.Add(told);
            if (!told.StartsWith("patched True")) own.Fail("test: the add-on did not get hold of BDArmory");
            report.Write();
        }

        static IEnumerator Standing(Vessel anchor, List<string> crafts, int[] counts, float seconds, Meter meter, Report.Result result, Report report, Action alive)
        {
            CelestialBody body = anchor.mainBody;
            double metre = 1 / (body.Radius * Math.PI / 180), south = anchor.latitude - 200 * metre, west = anchor.longitude + 100 * metre;
            var all = new List<Vessel>();
            int made = 0;
            foreach (int count in counts)
            {
                var fresh = new List<Vessel>();
                // the craft on the runway counts too
                for (; made < count - 1; made++)
                {
                    double la = south - made / 8 * 60 * metre, lo = west + made % 8 * 60 * metre;
                    yield return Crowd.Bring(crafts[(made + 1) % crafts.Count], la, lo, Math.Max(0, body.TerrainAltitude(la, lo, true)) + 60, fresh, result, alive);
                }
                Crowd.Lean(fresh);
                yield return Crowd.Hold(fresh, 1, alive);
                int waiting = fresh.Count;
                foreach (Vessel v in fresh) Crowd.Place(v, () => waiting--);
                for (float from = Time.time; waiting > 0 && Time.time - from < 40;) { alive(); yield return null; }
                all.AddRange(fresh);
                yield return Wait(8, alive);
                string name = result.Name + ": " + count + " standing";
                yield return Measure(meter, report, name, seconds, alive);
                int left = all.Count(v => v != null && v.state != Vessel.State.DEAD);
                if (left < count - 1) result.Fail("test: only " + (left + 1) + " of " + count + " craft stand");
            }
            yield return FlightTests.Screen(report, result, "crowd_standing");
        }

        static IEnumerator Fighting(Vessel anchor, List<string> crafts, int[] counts, float seconds, Meter meter, Report.Result result, Report report, Action alive)
        {
            CelestialBody body = anchor.mainBody;
            Type teams = Crowd.Named("BDArmory.Competition.BDTeam");
            object[] sides = { Reach.CallStatic(teams, "Get", "A"), Reach.CallStatic(teams, "Get", "B") };
            double metre = 1 / (body.Radius * Math.PI / 180);
            foreach (int count in counts)
            {
                var all = new List<Vessel>();
                // two lines 4 km apart over the sea, nose to nose
                for (int i = 0; i < count; i++)
                {
                    double la = anchor.latitude + (i % 2 == 0 ? -2000 : 2000) * metre, lo = anchor.longitude + (4000 + i / 2 * 80) * metre;
                    yield return Crowd.Bring(crafts[i / 2 % crafts.Count], la, lo, 1500 + i % 4 * 40, all, result, alive);
                }
                foreach (Vessel v in all) if (Vector3.Dot(v.transform.position - body.position, body.transform.up) > Vector3.Dot(anchor.transform.position - body.position, body.transform.up))
                    v.SetRotation(Quaternion.AngleAxis(180, v.upAxis) * v.transform.rotation);
                foreach (Vessel v in all)
                {
                    v.ActionGroups.SetGroup(KSPActionGroup.Gear, false);
                    v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
                    v.ctrlState.mainThrottle = 1;
                    foreach (ModuleEngines e in v.FindPartModulesImplementing<ModuleEngines>()) if (!e.EngineIgnited) e.Activate();
                }
                yield return Crowd.Hold(all, 6, alive);
                for (int i = 0; i < all.Count; i++)
                {
                    Vessel v = all[i];
                    if (v == null) continue;
                    PartModule pilot = First(v, "BDModulePilotAI"), manager = First(v, "MissileFire");
                    if (pilot == null || manager == null) { result.Fail("test: " + v.vesselName + " has no AI pilot or weapon manager"); continue; }
                    bool north = Vector3.Dot(v.transform.position - body.position, body.transform.up) > Vector3.Dot(anchor.transform.position - body.position, body.transform.up);
                    Reach.Call(manager, "SetTeam", sides[north ? 1 : 0]);
                    if ((bool)Reach.Get(manager, "guardMode")) Reach.Call(manager, "ToggleGuardMode");
                    v.IgnoreGForces(20);
                    Aloft.Go(v, v.ReferenceTransform.up * 110);
                    Reach.Call(pilot, "ActivatePilot");
                    Reach.Call(pilot, "CommandTakeOff");
                }
                yield return Wait(3, alive);
                yield return Measure(meter, report, result.Name + ": " + count + " flying", Math.Min(seconds, 10), alive);

                double rounds = all.Sum(v => Rounds(v));
                foreach (Vessel v in all)
                {
                    PartModule manager = v == null || v.state == Vessel.State.DEAD ? null : First(v, "MissileFire");
                    if (manager != null && !(bool)Reach.Get(manager, "guardMode")) Reach.Call(manager, "ToggleGuardMode");
                }
                // to meet first: 4 km at twice 110 m/s and more, less what they flew already; counted as fighting from the first shot
                for (float from = Time.time; Time.time - from < 40 && all.Sum(v => Rounds(v)) > rounds - 1;) { alive(); yield return null; }
                double before = all.Sum(v => Rounds(v));
                if (before > rounds - 1) result.Fail("test: " + count + " craft fired no gun within 40 s, so what follows is no fight");
                if (compare && fromFighter && all[0] != null) { FlightGlobals.ForceSetActiveVessel(all[0]); yield return Wait(2, alive); }
                if (compare) yield return Compare(meter, report, result.Name + ": " + count + " fighting", all, seconds, alive);
                else yield return Measure(meter, report, result.Name + ": " + count + " fighting", seconds, alive);
                Report.Result last = report.Results.Last();
                last.Notes.Add(string.Format("{0} of {1} craft left at the end", all.Count(v => v != null && v.state != Vessel.State.DEAD && v.parts.Count > 0), count));
                last.Notes.Add(string.Format("rounds fired and lost while measuring: {0:0}", before - all.Sum(v => Rounds(v))));
                // the camera may have followed the fight
                if (anchor != null && FlightGlobals.ActiveVessel != anchor) { FlightGlobals.ForceSetActiveVessel(anchor); yield return null; }
                Crowd.Clear(new List<Vessel>());
                yield return Wait(4, alive);
            }
        }

        static PartModule First(Vessel v, string name) { return v.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName == name); }

        // what lies in all guns' kinds of ammunition; a craft that is shot down takes its rounds with it
        static double Rounds(Vessel v)
        {
            if (v == null || v.state == Vessel.State.DEAD) return 0;
            var kinds = new HashSet<string>(v.parts.SelectMany(p => p.Modules.Cast<PartModule>()).Where(m => m.moduleName == "ModuleWeapon").Select(m => (string)Reach.Get(m, "ammoName")));
            return v.parts.Sum(p => p.Resources.Cast<PartResource>().Where(r => kinds.Contains(r.resourceName)).Sum(r => r.amount));
        }

        static IEnumerator Wait(float seconds, Action alive)
        {
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < seconds;) { alive(); yield return null; }
        }

        // Real seconds, for in a big crowd the game itself runs slower.
        static IEnumerator Measure(Meter meter, Report report, string name, float seconds, Action alive)
        {
            Report.Result own = report.Add(name);
            List<Vessel> loaded = FlightGlobals.Vessels.Where(v => v != null && v.loaded).ToList();
            int crafts = loaded.Count(v => v.parts.Count > 1), parts = loaded.Sum(v => v.parts.Count), alivePhysics = loaded.Count(v => !v.packed), garbage = GC.CollectionCount(0);
            var frames = new List<double>();
            yield return null;
            meter.Clear();
            if (profile != null) Profile.Clear();
            float began = Time.realtimeSinceStartup, game = Time.time;
            while (Time.realtimeSinceStartup - began < seconds)
            {
                alive();
                yield return null;
                frames.Add(Time.unscaledDeltaTime * 1000);
            }
            float took = Time.realtimeSinceStartup - began;
            own.Seconds = took;
            int steps = meter.Steps.Count;
            if (steps == 0 || frames.Count == 0) { own.Fail("test: no physics step was timed"); yield break; }
            double step = meter.Steps.Average(), scripts = meter.Scripts / steps;
            own.Notes.Add(string.Format("{0} craft of more than one part, {1} parts, {2} of {3} vessels in physics", crafts, parts, alivePhysics, loaded.Count));
            own.Notes.Add(string.Format("physics step: mean {0:0.00} ms, 95% under {1:0.00}, longest {2:0.0}; of the mean {3:0.00} are programs (KSP and mods) and {4:0.00} are Unity's joints and collisions",
                step, High(meter.Steps), meter.Steps.Max(), scripts, step - scripts));
            if (profile != null) own.Notes.AddRange(profile.Told(steps, 25));
            else own.Notes.Add(string.Format("within a step: BDArmory {0:0.00} ms ({1:0}%), KSP's air and heat (FlightIntegrator) {2:0.00} ms ({3:0}%), our own plugins {4:0.00} ms ({5:0}%)",
                meter.InStep(0) / steps, 100 * meter.InStep(0) / steps / step, meter.InStep(2) / steps, 100 * meter.InStep(2) / steps / step, meter.InStep(1) / steps, 100 * meter.InStep(1) / steps / step));
            double frame = frames.Average();
            own.Notes.Add(string.Format("picture: mean {0:0.0} ms ({1:0} a second), 95% under {2:0.0}; {3:0.0} steps in each, {4:0.0} ms are not physics, of these BDArmory {5:0.0} and our own plugins {6:0.0}",
                frame, 1000 / frame, High(frames), steps / (double)frames.Count, frame - step * steps / frames.Count, meter.Outside(0) / frames.Count, meter.Outside(1) / frames.Count));
            own.Notes.Add(string.Format("the game ran at {0:0}% of real time; {1} garbage collections in {2:0} s", 100 * (Time.time - game) / took, GC.CollectionCount(0) - garbage, took));
            report.Write();
        }

        static double High(List<double> all) { return all.OrderBy(x => x).ElementAt((int)(all.Count * .95)); }
    }

    // Times each physics step from KSP's first program to the end of Unity's physics, and in it the methods of some plugins.
    // Those are wrapped with Harmony, which KSP's mods bring along, by name; BDArmory's coroutines are not seen, so its share is a little low.
    public class Meter : MonoBehaviour
    {
        class Clock
        {
            public long Ticks, InStep;
            long began, atStart;
            int depth;
            public void Begin() { if (depth++ == 0) began = Stopwatch.GetTimestamp(); }
            public void End() { if (depth > 0 && --depth == 0) Ticks += Stopwatch.GetTimestamp() - began; }
            public void StepBegins() { atStart = Ticks; }
            public void StepEnds() { InStep += Ticks - atStart; }
            public void Clear() { Ticks = InStep = 0; atStart = 0; }
        }

        static readonly Clock[] clocks = { new Clock(), new Clock(), new Clock() };
        static void Begin0() { clocks[0].Begin(); }
        static void End0() { clocks[0].End(); }
        static void Begin1() { clocks[1].Begin(); }
        static void End1() { clocks[1].End(); }
        static void Begin2() { clocks[2].Begin(); }
        static void End2() { clocks[2].End(); }

        // what Unity, KSP's parts and KSP's TimingManager call by themselves
        static readonly string[] Called = { "FixedUpdate", "OnFixedUpdate", "Update", "OnUpdate", "LateUpdate", "OnGUI", "UpdateModules", "UpdateVesselType", "GetVesselName", "RunChecks", "PointDefence", "AimAndFire", "CameraTracking", "BetterLateThanNever", "CheckActiveVessel" };
        const string Id = "KerbachQA.Meter";
        static readonly double ms = 1000.0 / Stopwatch.Frequency;

        public readonly List<double> Steps = new List<double>();
        public double Scripts;
        public string Counted;
        long began, scriptsEnd;
        object harmony;

        public double InStep(int group) { return clocks[group].InStep * ms; }
        public double Outside(int group) { return (clocks[group].Ticks - clocks[group].InStep) * ms; }

        public static Meter Start(bool wrap)
        {
            var meter = new GameObject("KerbachQA meter").AddComponent<Meter>();
            if (wrap) meter.Wrap();
            else meter.Counted = "none by the step clock";
            TimingManager.FixedUpdateAdd(TimingManager.TimingStage.ObscenelyEarly, meter.First);
            TimingManager.FixedUpdateAdd(TimingManager.TimingStage.BetterLateThanNever, meter.Last);
            meter.StartCoroutine(meter.AfterPhysics());
            return meter;
        }

        public void Stop()
        {
            TimingManager.FixedUpdateRemove(TimingManager.TimingStage.ObscenelyEarly, First);
            TimingManager.FixedUpdateRemove(TimingManager.TimingStage.BetterLateThanNever, Last);
            if (harmony != null) harmony.GetType().GetMethod("UnpatchAll", new[] { typeof(string) }).Invoke(harmony, new object[] { Id });
            harmony = null;
            if (this != null) Destroy(gameObject);
        }

        public void Clear()
        {
            Steps.Clear();
            Scripts = 0;
            began = 0;
            foreach (Clock c in clocks) c.Clear();
        }

        void First() { began = Stopwatch.GetTimestamp(); scriptsEnd = 0; foreach (Clock c in clocks) c.StepBegins(); }
        void Last() { scriptsEnd = Stopwatch.GetTimestamp(); }

        IEnumerator AfterPhysics()
        {
            var wait = new WaitForFixedUpdate();
            while (true)
            {
                yield return wait;
                if (began == 0 || scriptsEnd == 0) continue;
                Steps.Add((Stopwatch.GetTimestamp() - began) * ms);
                Scripts += (scriptsEnd - began) * ms;
                foreach (Clock c in clocks) c.StepEnds();
                began = 0;
            }
        }

        void Wrap()
        {
            Assembly[] loaded = AppDomain.CurrentDomain.GetAssemblies();
            Type of = loaded.Select(a => a.GetType("HarmonyLib.Harmony")).FirstOrDefault(t => t != null), method = loaded.Select(a => a.GetType("HarmonyLib.HarmonyMethod")).FirstOrDefault(t => t != null);
            if (of == null || method == null) throw new Exception("Harmony is not loaded");
            harmony = Activator.CreateInstance(of, Id);
            MethodInfo patch = of.GetMethods().First(m => m.Name == "Patch" && m.GetParameters().Any(p => p.Name == "finalizer"));
            var counts = new int[3];
            var failed = new List<string>();
            foreach (Assembly a in loaded)
            {
                string name = a.GetName().Name;
                int group = name == "BDArmory" ? 0 : name.StartsWith("Kerbach") && name != "KerbachQA" ? 1 : name == "Assembly-CSharp" ? 2 : -1;
                if (group < 0) continue;
                Type[] types;
                try { types = group == 2 ? new[] { typeof(FlightIntegrator) } : a.GetTypes(); }
                catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); }
                foreach (Type t in types.Where(t => t.IsClass && !t.ContainsGenericParameters))
                    foreach (MethodInfo m in t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        if (m.IsAbstract || m.IsGenericMethod || m.ReturnType != typeof(void) || m.GetParameters().Length > 0 || !Called.Contains(m.Name)) continue;
                        try
                        {
                            patch.Invoke(harmony, patch.GetParameters().Select(p => p.Name == "original" ? m : p.Name == "prefix" ? Hook(method, "Begin" + group) : p.Name == "finalizer" ? Hook(method, "End" + group) : null).ToArray());
                            counts[group]++;
                        }
                        catch (Exception e) { failed.Add(t.Name + "." + m.Name + " (" + (e.InnerException ?? e).Message + ")"); }
                    }
            }
            Counted = string.Format("BDArmory {0}, our plugins {1}, FlightIntegrator {2}{3}", counts[0], counts[1], counts[2], failed.Count == 0 ? "" : "; not timed: " + string.Join(", ", failed.Take(8).ToArray()));
        }

        static object Hook(Type method, string name)
        {
            return Activator.CreateInstance(method, typeof(Meter).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static));
        }
    }
}
