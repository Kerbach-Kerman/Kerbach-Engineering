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
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            if (node.HasValue("part")) yield return All(node, summary, report, alive);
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

        static IEnumerator Seat(Part cockpit, string name, Report report, Report.Result result, Action check = null)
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
