// The working cockpit dials (KerbachDials.dll): does every cockpit have all of its dials, outside and inside, and do the needles say what the aircraft does?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class DialTests
    {
        // part = cockpits, "each" of them together on one runway, a grid 7 m wide; cockpits = how many KERBACH_DIALS there must be
        // craft = aircraft with several engines (only read): see Fly
        // engines = cockpit | engine | how many: see Engines; level = cockpit with a level dial: see Level; look = cockpits (several) to photograph from the seat: see Look
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            if (node.HasValue("part")) yield return All(node, summary, report, alive);
            foreach (string line in node.GetValues("engines")) yield return Engines(line, report, alive);
            foreach (string name in node.GetValues("level")) yield return Level(name, report, alive);
            if (node.HasValue("look")) yield return Look(node.GetValues("look"), report, alive);
            if (node.HasValue("craft")) yield return Fly(node.GetValue("craft"), report, alive);
        }

        static IEnumerator All(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            List<AvailablePart> parts = Tests.Matching(node);
            int each = (int)FlightTests.Number(node, "each", 18), wanted = (int)FlightTests.Number(node, "cockpits", parts.Count);
            var dials = new Dictionary<string, int>();
            foreach (ConfigNode n in GameDatabase.Instance.GetConfigNodes("KERBACH_DIALS")) dials[n.GetValue("cockpit")] = n.GetValues("dial").Length;
            summary.Notes.Add(parts.Count + " cockpits, dials.cfg has " + dials.Count + " with " + dials.Values.Sum() + " dials");
            if (dials.Count != wanted) summary.Fail("dials.cfg has " + dials.Count + " cockpits instead of " + wanted + (dials.Count < 5 ? ": the trial is still installed" : ""));
            for (int from = 0; from < parts.Count; from += each)
            {
                alive();
                List<AvailablePart> now = parts.Skip(from).Take(each).ToList();
                Report.Result result = report.Add("dials: " + now[0].name + " to " + now.Last().name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount, lines = report.DialLines.Count, good = 0;
                // all level, nose along the runway
                ConfigNode craft = Tests.OnePartCraft(now[0], Quaternion.Euler(90, 0, 0));
                for (int i = 1; i < now.Count; i++) Tests.Hang(craft, now[i], new Vector3(i % 5 * 7 - (i % 5 > 2 ? 35 : 0), -(i / 5) * 9, 0), Quaternion.identity, null, null);
                string file = Path.Combine(report.Folder, "dials.craft");
                craft.Save(file);
                yield return Scenes.Runway(file, now.Sum(p => p.partPrefab.CrewCapacity), true);
                Vessel vessel = FlightGlobals.ActiveVessel;
                foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                if (vessel.parts.Count != now.Count) result.Fail("test: only " + vessel.parts.Count + " of " + now.Count + " cockpits are on the runway");
                yield return new WaitForSecondsRealtime(3);
                foreach (Part p in vessel.parts) if (p.internalModel == null) p.SpawnIVA();
                yield return new WaitForSecondsRealtime(2);
                foreach (Part p in vessel.parts)
                {
                    string room = p.partInfo.internalConfig == null ? null : p.partInfo.internalConfig.GetValue("name"), name = p.partInfo.name + ": ";
                    int count;
                    if (room == null || !dials.TryGetValue(room, out count)) { result.Fail(name + "no entry in dials.cfg"); continue; }
                    bool fine = true;
                    foreach (string where in new[] { "outside", "inside" })
                    {
                        int said = report.DialLines.Skip(lines).Count(l => l == "[KerbachDials] " + p.partInfo.title + ": " + count + " dials " + where);
                        Transform office = where == "outside" ? p.FindModelTransform("Office") : p.internalModel == null ? null : p.internalModel.FindModelTransform("Office");
                        MeshFilter mesh = office == null ? null : office.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "KerbachDials");
                        if (where == "inside" && p.internalModel == null) { fine = false; result.Fail(name + "test: KSP made no interior"); continue; }
                        if (said < 1 || mesh == null) { fine = false; result.Fail(name + "not all " + count + " dials " + where + (mesh == null ? ", there is no panel" : "")); continue; }
                        if (!mesh.gameObject.activeInHierarchy || mesh.sharedMesh == null || mesh.sharedMesh.vertexCount == 0) { fine = false; result.Fail(name + "the panel " + where + " is empty or hidden"); }
                    }
                    if (fine) good++;
                }
                result.Notes.Add(good + " of " + now.Count + " cockpits have all their dials outside and inside");
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            string first = report.DialLines.FirstOrDefault(l => l.EndsWith("cockpits with working dials"));
            summary.Notes.Add("the log says: " + (first ?? "nothing"));
            if (first != "[KerbachDials] " + wanted + " cockpits with working dials") summary.Fail("the log does not speak of " + wanted + " cockpits");
        }

        // One dial with a hand, read off the drawn mesh.
        class Hand { public string Face, Source; public int I, N; public float Angle, Value; }

        // The hands as they are drawn: the point farthest from the middle in the layer just above the face.
        static List<Hand> Hands(Part part)
        {
            var found = new List<Hand>();
            string room = part.partInfo.internalConfig.GetValue("name");
            ConfigNode entry = GameDatabase.Instance.GetConfigNodes("KERBACH_DIALS").First(n => n.GetValue("cockpit") == room);
            var faces = GameDatabase.Instance.GetConfigNodes("KERBACH_DIAL_FACES").SelectMany(n => n.GetNodes("FACE")).ToDictionary(f => f.GetValue("name"));
            MeshFilter mesh = part.internalModel.FindModelTransform("Office").GetComponentsInChildren<MeshFilter>(true).First(m => m.name == "KerbachDials");
            Vector3[] all = mesh.sharedMesh.vertices;
            foreach (string line in entry.GetValues("dial"))
            {
                string[] p = Words(line);
                string[] hand = faces[p[0]].GetValues("part").Select(Words).FirstOrDefault();
                if (hand == null || hand[0] != "hand") continue;
                Func<string, float> number = t => float.Parse(t, System.Globalization.CultureInfo.InvariantCulture);
                Func<int, Vector3> vector = i => new Vector3(number(p[i]), number(p[i + 1]), number(p[i + 2]));
                Vector3 middle = vector(1), right = vector(4), up = vector(7), front = -Vector3.Cross(right, up);
                float r = number(p[10]), v0 = number(hand[2]), v1 = number(hand[3]), a0 = number(hand[4]), a1 = number(hand[5]);
                Vector3 tip = Vector3.zero;
                foreach (Vector3 v in all)
                {
                    Vector3 d = v - middle;
                    if (Mathf.Abs(Vector3.Dot(d, front) - .0018f) > .0002f) continue;       // 1.2 mm over the painted dial, the first layer .6 mm above that
                    d = Vector3.ProjectOnPlane(d, front);
                    if (d.magnitude < r && d.magnitude > tip.magnitude) tip = d;
                }
                float angle = a0 + Mathf.Repeat(Mathf.Atan2(Vector3.Dot(tip, right), Vector3.Dot(tip, up)) * Mathf.Rad2Deg - a0 + 10, 360) - 10;
                found.Add(new Hand { Face = p[0], Source = hand[1], I = (int)number(p[11]), N = (int)number(p[12]), Angle = angle, Value = v0 + (angle - a0) / (a1 - a0) * (v1 - v0) });
            }
            return found;
        }
        static string[] Words(string line) { return line.Split(',').Select(w => w.Trim()).ToArray(); }
        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (info == null) throw new Exception("no part " + name);
            return info;
        }
        static string Say(IEnumerable<Hand> hands) { return string.Join(", ", hands.OrderBy(h => h.I).Select(h => h.Value.ToString("0.#")).ToArray()); }
        static IEnumerator Pass(float seconds, Action alive) { for (float from = Time.time; Time.time - from < seconds;) { alive(); yield return null; } }

        static IEnumerator Sit(ConfigNode craft, int seats, Report report)
        {
            string file = Path.Combine(report.Folder, "dials_seat.craft");
            craft.Save(file);
            yield return Scenes.Runway(file, seats, true);
            foreach (Part p in FlightGlobals.ActiveVessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);
        }

        // A cockpit with engines side by side, read from the seat: all off, all at full power, then the leftmost alone off, then the second alone.
        static IEnumerator Engines(string line, Report report, Action alive)
        {
            string[] words = line.Split('|').Select(w => w.Trim()).ToArray();
            int count = int.Parse(words[2]);
            Report.Result result = report.Add("dials: " + words[0] + " with " + count + " " + words[1]);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            ConfigNode craft = Tests.OnePartCraft(Named(words[0]), Quaternion.Euler(90, 0, 0));
            for (int i = 0; i < count; i++) Tests.Hang(craft, Named(words[1]), new Vector3((i - (count - 1) / 2f) * 4, 0, 0), Quaternion.identity, null, null);
            yield return Sit(craft, Named(words[0]).partPrefab.CrewCapacity, report);
            Vessel vessel = FlightGlobals.ActiveVessel;
            Part cockpit = vessel.rootPart;
            List<ModuleEngines> engines = vessel.parts.Where(p => p != cockpit).OrderBy(p => Vector3.Dot(p.transform.position - cockpit.transform.position, cockpit.transform.right)).Select(p => p.FindModuleImplementing<ModuleEngines>()).ToList();
            if (engines.Count != count || engines.Any(e => e == null)) { result.Fail("test: " + engines.Count + " engines instead of " + count); yield break; }
            string name = "dials_" + words[0].Substring(words[0].IndexOf('_') + 1);
            string room = cockpit.partInfo.internalConfig.GetValue("name");
            float full = float.Parse(GameDatabase.Instance.GetConfigNodes("KERBACH_DIALS").First(n => n.GetValue("cockpit") == room).GetValue("rpm"), System.Globalization.CultureInfo.InvariantCulture);
            bool cheat = CheatOptions.InfinitePropellant;
            CheatOptions.InfinitePropellant = true;
            try
            {
                yield return Seat(cockpit, name + "_off", report, result);
                List<Hand> off = Hands(cockpit), before = null;
                foreach (ModuleEngines e in engines) { e.independentThrottle = true; e.independentThrottlePercentage = 100; e.Activate(); }
                yield return Pass(15, alive);
                yield return Shot(name + "_full", report, result);
                for (int dead = 0; dead < Mathf.Min(2, count); dead++)
                {
                    before = Hands(cockpit);
                    if (dead == 0)
                    {
                        foreach (string source in before.Select(h => h.Source).Distinct())
                            result.Notes.Add(source + ": off " + Say(off.Where(h => h.Source == source)) + "; full power " + Say(before.Where(h => h.Source == source)));
                        foreach (Hand h in off.Where(h => h.Source == "exhaust")) if (h.Value > 100) result.Fail("jet pipe " + h.Value.ToString("0") + " degrees with the engines off");
                        foreach (Hand h in before.Where(h => h.Source == "exhaust")) if (h.Value < 500) result.Fail("jet pipe only " + h.Value.ToString("0") + " degrees after 15 s of full power");
                        if (!before.Any(h => h.Source == "rpm")) result.Fail("no rpm dial with a hand");
                    }
                    engines[dead].Shutdown();
                    yield return Pass(15, alive);
                    yield return Shot(name + "_off" + (dead + 1), report, result);
                    List<Hand> after = Hands(cockpit);
                    for (int k = 0; k < after.Count; k++)
                    {
                        Hand h = after[k]; Hand was = before[k];
                        if (h.Source != "rpm" && h.Source != "boost" && h.Source != "exhaust") continue;
                        string what = "engine " + (dead + 1) + " off, " + h.Source + " dial " + (h.I + 1) + " of " + h.N + ": ";
                        result.Notes.Add(what + was.Value.ToString("0.#") + " became " + h.Value.ToString("0.#") + string.Format(", turned by {0:0.0} degrees", Mathf.Abs(h.Angle - was.Angle)));
                        if (h.N == 1)
                        {
                            // each engine by its own power, worked out here again
                            float mean = engines.Average(e => e.EngineIgnited && !e.flameout ? .22f + .78f * Mathf.Sqrt(e.currentThrottle) : 0) * full;
                            if (h.Source == "rpm" && Mathf.Abs(h.Value - mean) > .02f * full) result.Fail(what + h.Value.ToString("0") + " is not the mean of all engines, " + mean.ToString("0"));
                        }
                        else if (h.N == count && h.I == dead)
                        {
                            if (h.Source != "exhaust" && Mathf.Abs(h.Value) > (h.Source == "rpm" ? 30 : .2f)) result.Fail(what + "still shows " + h.Value.ToString("0.#"));
                        }
                        else if (h.N == count && Mathf.Abs(h.Angle - was.Angle) > 2) result.Fail(what + "moved though its engine runs");
                    }
                    engines[dead].Activate();
                    yield return Pass(10, alive);
                }
            }
            finally { CheatOptions.InfinitePropellant = cheat; }
            CameraManager.Instance.SetCameraFlight();
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }
        static IEnumerator Shot(string name, Report report, Report.Result result)
        {
            yield return new WaitForEndOfFrame();
            Photo.Screen(Path.Combine(report.Folder, name + ".jpg"));
            result.Pictures.Add(name + ".jpg");
        }

        // The fore-and-aft level: its hand turns five degrees for one degree of the nose, to the right for nose up.
        static IEnumerator Level(string name, Report report, Action alive)
        {
            Report.Result result = report.Add("dials: level of " + name);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            yield return Sit(Tests.OnePartCraft(Named(name), Quaternion.Euler(90, 0, 0)), 1, report);
            Vessel vessel = FlightGlobals.ActiveVessel;
            Part cockpit = vessel.rootPart;
            Quaternion level = vessel.transform.rotation;
            Vector3 up = vessel.upAxis, across = cockpit.transform.right;
            vessel.SetPosition(vessel.transform.position + up * 3);
            yield return Seat(cockpit, "dials_level", report, result);
            foreach (float turn in new[] { 0f, -10f, 10f, -20f })
            {
                alive();
                vessel.SetRotation(Quaternion.AngleAxis(turn, across) * level);
                yield return new WaitForSeconds(.5f);
                yield return new WaitForEndOfFrame();
                Hand hand = Hands(cockpit).FirstOrDefault(h => h.Source == "pitch");
                if (hand == null) { result.Fail("no level dial"); break; }
                float pitch = 90 - Vector3.Angle(cockpit.transform.up, vessel.upAxis);
                result.Notes.Add(string.Format("nose {0:0.0} degrees up: the hand points {1:0.0} degrees to the right, should be {2:0.0}", pitch, hand.Angle, pitch * 5));
                if (Mathf.Abs(hand.Angle - pitch * 5) > 2) result.Fail(string.Format("nose {0:0.0} degrees up: the hand points to {1:0.0} instead of {2:0.0}", pitch, hand.Angle, pitch * 5));
                if (Mathf.Abs(Mathf.Abs(pitch) - Mathf.Abs(turn)) > 4) result.Fail("test: the cockpit did not turn by " + turn);
            }
            CameraManager.Instance.SetCameraFlight();
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        // Pictures at the screen's own size, as the pilot sees them: straight ahead, and down at the panel. With the height of the numbers on the airspeed dial and the altimeter.
        static IEnumerator Look(string[] names, Report report, Action alive)
        {
            List<AvailablePart> infos = names.Select(Named).ToList();
            ConfigNode craft = Tests.OnePartCraft(infos[0], Quaternion.Euler(90, 0, 0));
            for (int i = 1; i < infos.Count; i++) Tests.Hang(craft, infos[i], new Vector3(i % 4 * 7, -(i / 4) * 9, 0), Quaternion.identity, null, null);
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            yield return new WaitForSecondsRealtime(2);
            yield return Sit(craft, infos.Sum(p => p.partPrefab.CrewCapacity), report);
            foreach (string name in names)
            {
                alive();
                Report.Result result = report.Add("dials from the seat: " + name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                Part cockpit = FlightGlobals.ActiveVessel.parts.FirstOrDefault(p => p.partInfo.name == name.Replace('_', '.'));
                if (cockpit == null || cockpit.protoModuleCrew.Count == 0) { result.Fail("test: nobody sits in it"); continue; }
                string room = cockpit.partInfo.internalConfig.GetValue("name");
                string[] dials = GameDatabase.Instance.GetConfigNodes("KERBACH_DIALS").First(n => n.GetValue("cockpit") == room).GetValues("dial");
                result.Notes.Add(dials.Count(d => !d.StartsWith("blank")) + " dials, " + dials.Count(d => d.StartsWith("blank")) + " covers, " + dials.Count(d => d.StartsWith("horizon")) + " horizons, " + dials.Count(d => d.StartsWith("level")) + " levels");
                yield return Seat(cockpit, "seat_" + name.Substring(name.IndexOf('_') + 1), report, result, null, () =>
                {
                    result.Notes.Add("screen " + Screen.width + " x " + Screen.height);
                    var camera = Reach.Get(InternalCamera.Instance, "_camera") as Camera;
                    Transform office = cockpit.internalModel.FindModelTransform("Office");
                    if (camera == null) { result.Fail("test: no camera"); return; }
                    // heights of the figures as toolkit/dials.py draws them, in radii of the dial: .062 and .092 of the face, .78 of that is the figure
                    foreach (var kind in new[] { new { Name = "airspeed", Size = .097f }, new { Name = "altimeter", Size = .144f } })
                    {
                        float best = 0;
                        foreach (string[] p in dials.Where(d => d.StartsWith(kind.Name)).Select(Words))
                        {
                            Func<int, float> f = i => float.Parse(p[i], System.Globalization.CultureInfo.InvariantCulture);
                            Vector3 middle = new Vector3(f(1), f(2), f(3)), high = new Vector3(f(7), f(8), f(9)) * f(10);
                            Vector3 a = camera.WorldToScreenPoint(office.TransformPoint(middle + high)), b = camera.WorldToScreenPoint(office.TransformPoint(middle - high)), m = (a + b) / 2;
                            if (m.z <= 0 || m.x < 0 || m.x > Screen.width || m.y < 0 || m.y > Screen.height) continue;
                            best = Mathf.Max(best, ((Vector2)(a - b)).magnitude / 2 * kind.Size);
                        }
                        result.Notes.Add(best == 0 ? kind.Name + ": not in the picture" : kind.Name + ": the numbers are " + best.ToString("0.0") + " pixels high");
                        if (best == 0) result.Fail("the " + kind.Name + " dial is not in the picture down at the panel");
                    }
                });
                CameraManager.Instance.SetCameraFlight();
                yield return new WaitForSecondsRealtime(1);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            Screen.SetResolution(1280, 720, false);
            yield return new WaitForSecondsRealtime(2);
        }

        // From the pilot's seat: level on the ground, engines running, the left one off; then a banked climb; the seat left and taken again; frame time; and the cockpit blown up.
        static IEnumerator Fly(string path, Report report, Action alive)
        {
            Report.Result result = report.Add("dials at work: " + Path.GetFileNameWithoutExtension(path));
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), path));
            if (craft == null) { result.Fail("no such craft: " + path); yield break; }
            SolidTests.Shut(craft, "kerbachShape.procedural.bomb.bay");
            string file = Path.Combine(report.Folder, "dials_flight.craft");
            craft.Save(file);
            yield return Scenes.Runway(file, 8);
            Vessel vessel = FlightGlobals.ActiveVessel;
            yield return new WaitForSeconds(4);
            var panels = UnityEngine.Object.FindObjectOfType(WindowTests.Find("KerbachDials")) as MonoBehaviour;
            Part cockpit = vessel.parts.FirstOrDefault(p => p.partInfo.name.StartsWith("kerbachCockpit") && p.protoModuleCrew.Count > 0);
            if (panels == null || cockpit == null) { result.Fail(panels == null ? "the dials' plugin is not running" : "test: nobody sits in a cockpit"); yield break; }
            object now = Readings(panels, cockpit);
            if (now == null) { result.Fail(cockpit.partInfo.name + " has no working dials"); yield break; }
            float slip = (float)Reach.Get(now, "slip");
            result.Notes.Add("on the ground the slip ball is " + slip.ToString("0.0") + " degrees from the middle");
            if (Mathf.Abs(slip) > 3) result.Fail("the slip ball is " + slip.ToString("0.0") + " degrees from the middle on level ground");

            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            Vector3 right = cockpit.transform.right;
            List<ModuleEngines> engines = vessel.parts.SelectMany(p => p.FindModulesImplementing<ModuleEngines>()).OrderBy(e => Vector3.Dot(e.part.transform.position - cockpit.transform.position, right)).ToList();
            foreach (ModuleEngines e in engines) { e.independentThrottle = true; e.independentThrottlePercentage = 50; if (!e.EngineIgnited) e.Activate(); }
            for (float from = Time.time; Time.time - from < 7;) { alive(); yield return null; }
            var before = (float[])((float[])Reach.Get(now, "revs")).Clone();
            result.Notes.Add(engines.Count + " engines, revs as shares of full: " + string.Join(", ", before.Select(r => r.ToString("0.00")).ToArray()));
            if (before.Length != engines.Count) result.Fail("the dials know " + before.Length + " engines instead of " + engines.Count);
            if (before.Any(r => r < .25f)) result.Fail("not all rpm needles rise with their engines");
            engines[0].Shutdown();
            for (float from = Time.time; Time.time - from < 4;) { alive(); yield return null; }
            var after = (float[])Reach.Get(now, "revs");
            result.Notes.Add("the left outer engine off: " + string.Join(", ", after.Select(r => r.ToString("0.00")).ToArray()));
            for (int i = 0; i < after.Length; i++)
                if (i == 0 ? after[i] > .05f : after[i] < .25f) result.Fail("engine " + (i + 1) + " from the left: its rpm needle is " + (i == 0 ? "still up" : "down too"));

            yield return Seat(cockpit, "dials_ground", report, result);
            float on = 0, off = 0;
            yield return DesignerTests.FrameTime(t => on = t, alive);
            panels.enabled = false;
            yield return DesignerTests.FrameTime(t => off = t, alive);
            panels.enabled = true;
            result.Notes.Add(string.Format("from the seat {0:0.00} ms a frame with the dials, {1:0.00} ms without", on * 1000, off * 1000));
            if (on - off > .002f) result.Fail("the dials cost " + ((on - off) * 1000).ToString("0.0") + " ms a frame");
            CameraManager.Instance.SetCameraFlight();
            yield return new WaitForSecondsRealtime(1);

            engines[0].Activate();
            yield return Aloft.Lift(vessel, 1500, 12, null, result, alive, 30);
            if (result.Problems.Any(p => p.StartsWith("test:"))) yield break;
            Aloft.Release(vessel, 110);
            for (int i = 0; i < 25; i++) yield return new WaitForFixedUpdate();
            yield return Seat(cockpit, "dials_climb", report, result, () => Agree(vessel, cockpit, now, result));
            GameEvents.onHideUI.Fire();
            CameraManager.Instance.SetCameraFlight();
            yield return new WaitForSecondsRealtime(.5f);
            yield return new WaitForEndOfFrame();
            // through the glass, from the front left and from above
            Transform office = cockpit.FindModelTransform("Office");
            if (office != null)
            {
                Vector3 at = cockpit.transform.InverseTransformPoint(office.GetComponent<Renderer>().bounds.center);
                Photo.Views(new List<Part> { cockpit }, Path.Combine(report.Folder, "dials_glass.jpg"), new[] { new Vector3(-.5f, -.8f, -.7f), new Vector3(0, -.6f, -1), new Vector3(.5f, -.8f, -.7f) }.Select(d => new Photo.View { From = d, At = at, Distance = 1.6f }).ToList());
                result.Pictures.Add("dials_glass.jpg");
            }
            GameEvents.onShowUI.Fire();
            Tests.LogProblems(report, errors, result);
            report.Write();

            errors = report.ErrorCount;
            if (cockpit != null) cockpit.explode();
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 3;) { alive(); yield return null; }
            result.Notes.Add("the cockpit was blown up at the end");
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        // what the plugin has read for this cockpit
        static object Readings(MonoBehaviour panels, Part cockpit)
        {
            var all = Reach.Get(panels, "all") as IDictionary;
            object one = all == null || !all.Contains(cockpit) ? null : all[cockpit];
            return one == null ? null : Reach.Get(one, "now");
        }

        static IEnumerator Seat(Part cockpit, string name, Report report, Report.Result result, Action check = null, Action down = null)
        {
            ProtoCrewMember pilot = cockpit.protoModuleCrew.OrderBy(c => c.seatIdx).First();
            if (pilot.KerbalRef == null || !CameraManager.Instance.SetCameraIVA(pilot.KerbalRef, true)) { result.Fail("test: no view from the pilot's seat"); yield break; }
            GameEvents.onHideUI.Fire();
            yield return new WaitForSecondsRealtime(1);
            yield return new WaitForEndOfFrame();
            if (check != null) check();
            Photo.Screen(Path.Combine(report.Folder, name + ".jpg"));
            result.Pictures.Add(name + ".jpg");
            // and down at the panel
            Reach.Set(InternalCamera.Instance, "currentPitch", 35f);
            yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            // the whole panel in the middle of the picture
            MeshFilter dials = cockpit.internalModel.FindModelTransform("Office").GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "KerbachDials");
            var eye = Reach.Get(InternalCamera.Instance, "_camera") as Camera;
            if (down != null && dials != null && eye != null)
            {
                Vector3 to = eye.transform.InverseTransformPoint(dials.transform.TransformPoint(dials.sharedMesh.bounds.center));
                Reach.Set(InternalCamera.Instance, "currentPitch", Mathf.Clamp(35 - Mathf.Atan2(to.y, to.z) * Mathf.Rad2Deg, 0, 70));
                yield return null; yield return null;
                yield return new WaitForEndOfFrame();
            }
            if (down != null) down();
            Photo.Screen(Path.Combine(report.Folder, name + "_panel.jpg"));
            result.Pictures.Add(name + "_panel.jpg");
            GameEvents.onShowUI.Fire();
        }

        static void Agree(Vessel vessel, Part cockpit, object now, Report.Result result)
        {
            Func<string, float> read = f => (float)Reach.Get(now, f);
            // worked out in another way than the plugin does: from the cockpit's own turn against the ground
            Vector3 nose = cockpit.transform.up, roof = -cockpit.transform.forward, up = vessel.upAxis;
            float bank = Vector3.SignedAngle(Vector3.ProjectOnPlane(up, nose), roof, nose);
            var sky = (Vector2)Reach.Get(now, "sky");
            float shown = Mathf.Atan2(sky.x, sky.y) * Mathf.Rad2Deg;
            Action<string, double, double, double> same = (what, dial, real, room) =>
            {
                result.Notes.Add(string.Format("in the climb, {0}: the dial has {1:0.0}, the aircraft {2:0.0}", what, dial, real));
                if (Math.Abs(dial - real) > room) result.Fail(string.Format("{0}: the dial has {1:0.0}, the aircraft {2:0.0}", what, dial, real));
            };
            same("indicated airspeed", read("airspeed"), vessel.indicatedAirSpeed, 1);
            same("altitude", read("altitude"), vessel.altitude, 5);
            same("climb", read("climb"), vessel.verticalSpeed, 1);
            float heading = Mathf.Repeat(Vector3.SignedAngle(Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up), Vector3.ProjectOnPlane(nose, up), up), 360);
            same("heading", heading + Mathf.DeltaAngle(heading, read("heading")), heading, 2);
            same("nose above the horizon", read("pitch"), 90 - Vector3.Angle(nose, up), 1);
            same("bank, without its side", Mathf.Abs(shown), Mathf.Abs(bank), 2);
            result.Notes.Add(string.Format("bank {0:0} degrees, the horizon is drawn turned by {1:0}: the picture must show whether it leans the right way", bank, shown));
            if (Mathf.Abs(bank) < 5) result.Fail("test: only " + bank.ToString("0") + " degrees of bank, too little to judge the horizon");
        }
    }
}
