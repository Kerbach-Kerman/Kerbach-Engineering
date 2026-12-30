// The bomb sight and the bombs that follow it: does the sight find the ground ahead, below and behind, and does a bomb let go from under a wing come down on the locked point?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class GuidedTests
    {
        const float Speed = 120, Aside = 150;               // m/s; the target lies this many metres beside the way a plain bomb would fall

        // sight = the camera part; drop = bomb, height in km (several), each on its own craft; near = metres from the locked point that still pass
        // The craft: a cockpit with its weapon manager, the sight under the belly, a new procedural wing, the bomb under it. It is flown level by the test, over the land west of the space centre.
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            float near = FlightTests.Number(node, "near", 30);
            bool looked = false;
            // the lift leaves the parts hot for a moment; heat is not what is tested here
            bool heat = CheatOptions.IgnoreMaxTemperature;
            CheatOptions.IgnoreMaxTemperature = true;
            try
            {
            foreach (string line in node.GetValues("drop"))
            {
                string[] words = line.Split(',').Select(w => w.Trim()).ToArray();
                float km = float.Parse(words[1], System.Globalization.CultureInfo.InvariantCulture);
                Report.Result result = report.Add("guided: " + words[0] + " from " + words[1] + " km");
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;
                yield return One(Named(node.GetValue("sight")), Named(words[0]), km * 1000, near, !looked, report, result, alive);
                looked = true;
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            }
            finally { CheatOptions.IgnoreMaxTemperature = heat; }
        }

        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no loaded part is called " + name);
            return info;
        }

        static IEnumerator One(AvailablePart sight, AvailablePart bomb, float height, float near, bool look, Report report, Report.Result result, Action alive)
        {
            // where the skin is: measured in the hangar from below, on the cockpit and 1.5 m out on the wing
            AvailablePart cockpit = Named("kerbachCockpit_spitfire"), wing = Named("kerbachShape_procedural_wing");
            ConfigNode craft = Tests.OnePartCraft(cockpit, Quaternion.Euler(90, 0, 0));
            Tests.Hang(craft, wing, new Vector3(.3f, 0, .4f), Quaternion.identity, null, null);
            yield return Scenes.Editor();
            yield return Tests.Load(craft, cockpit, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            Part root = EditorLogic.fetch.ship.parts[0], plane = EditorLogic.fetch.ship.parts[1];
            float belly = Skin(root, root, 0, 0), under = Skin(root, plane, 1.8f, 0);
            if (float.IsNaN(belly) || float.IsNaN(under)) { result.Fail("test: no skin found from below"); yield break; }
            Quaternion lies = Quaternion.Inverse(Quaternion.Euler(90, 0, 0));       // nose ahead, back up
            Tests.Hang(craft, sight, new Vector3(0, 0, belly) - lies * sight.partPrefab.srfAttachNode.position, lies, null, null);
            Tests.Hang(craft, bomb, new Vector3(1.8f, 0, under) - lies * bomb.partPrefab.srfAttachNode.position, lies, null, null);
            string file = Path.Combine(report.Folder, "guided.craft");
            craft.Save(file);
            yield return Scenes.Runway(file, 1);
            Vessel vessel = FlightGlobals.ActiveVessel;
            Part own = vessel.parts.FirstOrDefault(p => p.partInfo == sight), load = vessel.parts.FirstOrDefault(p => p.partInfo == bomb);
            PartModule manager = vessel.parts.SelectMany(p => p.Modules.Cast<PartModule>()).FirstOrDefault(m => m.moduleName == "MissileFire");
            PartModule camera = own == null ? null : Reach.Module(own, "ModuleTargetingCamera");
            if (load == null || manager == null || camera == null) { result.Fail("test: the craft has no " + (load == null ? "bomb" : manager == null ? "weapon manager" : "bomb sight")); yield break; }
            yield return new WaitForSeconds(3);
            yield return Aloft.Lift(vessel, height, 0, null, result, alive, 0, -12000, 1200, true);
            if (vessel == null || result.Problems.Count > 0) yield break;
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.None;
            Aloft.Cool(vessel);
            int whole = vessel.parts.Count;
            float hottest = 0, load_g = 0, frame = (float)Krakensbane.GetFrameVelocity().magnitude, fastest = 0;
            for (int i = 0; i < 100 && vessel != null && vessel.parts.Count == whole; i++)
            {
                Fly(vessel); yield return new WaitForFixedUpdate();
                if (vessel == null) break;
                hottest = Mathf.Max(hottest, (float)vessel.parts.Max(p => Math.Max(p.temperature, p.skinTemperature)));
                if (i > 5) fastest = Mathf.Max(fastest, (float)vessel.srfSpeed);
                load_g = Mathf.Max(load_g, (float)vessel.geeForce_immediate);
            }
            result.Notes.Add(string.Format("first 2 s of flight: hottest part {0:0} K, up to {1:0.0} g, {2:0} m/s; the world moved at {3:0} m/s after the lift", hottest, load_g, fastest, frame));
            if (vessel == null || own == null || load == null || vessel.parts.Count != whole) { result.Fail("test: the craft broke up when it was let go to fly; left: " + (vessel == null ? "none" : string.Join(", ", vessel.parts.Select(p => p.partInfo.name).ToArray()))); yield break; }

            Reach.Call(camera, "EnableCamera");
            for (int i = 0; i < 50; i++) { Fly(vessel); yield return new WaitForFixedUpdate(); }
            if (!(bool)Reach.Get(camera, "cameraEnabled")) { result.Fail("the bomb sight does not switch on"); yield break; }
            if (look)
                foreach (float angle in new[] { 45f, 0f, -60f })
                {
                    string where = angle > 0 ? angle + " degrees ahead" : angle < 0 ? -angle + " degrees behind" : "straight down";
                    float ground = (float)(vessel.altitude - Math.Max(0, vessel.terrainAltitude));
                    Vector3 way = Ahead(vessel) * Mathf.Tan(angle * Mathf.Deg2Rad) - (Vector3)vessel.upAxis;
                    yield return Aim(vessel, camera, own.transform.position + way * ground, alive);
                    Vector3 seen = (Vector3)Reach.Get(camera, "targetPointPosition") - own.transform.position;
                    bool found = (bool)Reach.Get(camera, "surfaceDetected"), held = (bool)Reach.Get(camera, "groundStabilized");
                    float to = Vector3.Angle(-(Vector3)vessel.upAxis, seen) * Mathf.Sign(Vector3.Dot(seen, Ahead(vessel)));
                    result.Notes.Add(string.Format("{0}: ground {1}, {2:0} m away, {3:0} degrees from straight down, {4}", where, found ? "found" : "not found", seen.magnitude, to, held ? "locked" : "not locked"));
                    if (!found) result.Fail(where + ": the sight finds no ground");
                    else if (!held) result.Fail(where + ": the sight does not stay locked");
                    var tube = Reach.Get(camera, "eyeHolderTransform") as Transform;
                    if (tube == null) { result.Fail("the sight has no turning tube"); continue; }
                    if (angle == 0) continue;
                    Vector3 axis = tube.parent.up;
                    float off = Vector3.Angle(Vector3.ProjectOnPlane(tube.forward, axis), Vector3.ProjectOnPlane(seen, axis));
                    result.Notes.Add(where + ": the tube points " + off.ToString("0") + " degrees beside the view");
                    if (off > 10) result.Fail(where + ": the tube points " + off.ToString("0") + " degrees beside the view");
                }

            // the target: 8 s of flight before the place to let go, and to the left, so that only steering can hit it
            float drop = (float)(vessel.altitude - Math.Max(0, vessel.terrainAltitude)), reach = Speed * Mathf.Sqrt(2 * drop / 9.81f) * .9f;
            Vector3 side = Vector3.Cross(vessel.upAxis, Ahead(vessel)).normalized;
            yield return Aim(vessel, camera, own.transform.position + Ahead(vessel) * (reach + 8 * Speed) - side * Aside - (Vector3)vessel.upAxis * drop, alive);
            if (!(bool)Reach.Get(camera, "groundStabilized")) { result.Fail("the sight does not lock the target"); yield break; }
            yield return new WaitForEndOfFrame();
            string picture = "guided_" + load.partInfo.name + "_" + (height / 1000).ToString("0") + "km";
            Photo.Screen(Path.Combine(report.Folder, picture + "_sight.jpg"));
            result.Pictures.Add(picture + "_sight.jpg");
            Seen(result);
            yield return Hidden(vessel, report, result, picture);
            float left = float.MaxValue;
            for (float from = Time.time; left > reach && Time.time - from < 25;)
            {
                alive(); Fly(vessel);
                left = Vector3.Dot(Target(camera) - vessel.CoM, Ahead(vessel));
                yield return new WaitForFixedUpdate();
            }
            if (!BayTests.Choose(manager)) { result.Fail("BDArmory does not list the bomb"); yield break; }
            for (int i = 0; i < 5; i++) { Fly(vessel); yield return new WaitForFixedUpdate(); }

            Vector3 start = Seen(vessel, load);
            Quaternion stood = Quaternion.Inverse(vessel.rootPart.transform.rotation) * load.transform.rotation;
            Reach.Call(manager, "FireMissile");
            for (int i = 0; i < 100 && load != null && load.vessel == vessel; i++) { Fly(vessel); yield return new WaitForFixedUpdate(); }
            if (load == null || load.vessel == vessel) { result.Fail(load == null ? "the bomb blew up at once" : "BDArmory did not let go of the bomb"); yield break; }
            PartModule launcher = Reach.Module(load, "MissileLauncher");
            float let = Time.time, turned = 0, sideways = 0, below = 0;
            bool touched = false, clear = false, asleep = false, lost = false;
            CelestialBody body = vessel.mainBody;
            Vector3d last = Vector3d.zero;                  // latitude, longitude, height
            Vector3 speed = Vector3.zero;
            float miss = float.NaN, best = float.MaxValue, fell = 0;
            while (load != null && load.State != PartStates.DEAD && Time.time - let < 100)
            {
                alive(); Fly(vessel);
                float since = Time.time - let;
                if (!clear)
                {
                    Vector3 now = Seen(vessel, load) - start;
                    below = now.z;
                    sideways = Mathf.Max(sideways, Mathf.Abs(now.x));
                    turned = Mathf.Max(turned, Quaternion.Angle(stood, Quaternion.Inverse(vessel.rootPart.transform.rotation) * load.transform.rotation));
                    if (since > .1f && load.currentCollisions.Count > 0) touched = true;
                    if (below > 3 || since > 3)
                    {
                        clear = true;
                        result.Notes.Add(string.Format("3 m below the wing after {0:0.0} s, {1:0.00} m to the side, turned {2:0} degrees{3}", since, sideways, turned, touched ? ", touched something" : ""));
                        if (below < 3) result.Fail("the bomb did not fall clear in 3 s");
                        else if (touched || sideways > .3f || turned > 25) result.Fail("the bomb touched the wing on its way out");
                    }
                }
                if (!asleep && (!load.vessel.loaded || load.vessel.packed) && since > 1) { asleep = true; result.Fail("KSP stopped the bomb's flight " + since.ToString("0") + " s after the drop, " + Vector3.Distance(load.transform.position, vessel.CoM).ToString("0") + " m from the craft: the range is too short"); }
                if (!lost && since > 3 && since < 15 && !(bool)Reach.Get(launcher, "TargetAcquired")) { lost = true; result.Fail("the bomb lost its target " + since.ToString("0") + " s after the drop"); }
                last = new Vector3d(load.vessel.latitude, load.vessel.longitude, load.vessel.altitude);
                if (load.rb != null) speed = load.vessel.srf_velocity;
                Vector3 aim = Target(camera);
                Vector3 gap = body.GetWorldSurfacePosition(last.x, last.y, last.z) - aim;
                // on from the last frame to the ground
                float down = Vector3.Dot(gap, vessel.upAxis), sink = -Vector3.Dot(speed, vessel.upAxis);
                Vector3 hit = gap + speed * (sink > 1 ? Mathf.Clamp(down / sink, 0, .1f) : 0);
                miss = Vector3.ProjectOnPlane(hit, vessel.upAxis).magnitude;
                best = Mathf.Min(best, gap.magnitude);
                fell = since;
                yield return new WaitForFixedUpdate();
            }
            bool still = (bool)Reach.Get(camera, "groundStabilized");
            float high = (float)(last.z - Math.Max(0, body.TerrainAltitude(last.x, last.y)));
            result.Notes.Add(string.Format("dropped from {0:0} m above the ground, {1:0} m short of the target; down after {2:0.0} s at {3:0} m/s, {4:0} m from the locked point ({5:0} m above the ground in the last frame), nearest {6:0} m", drop, left, fell, speed.magnitude, miss, high, best));
            if (!still) result.Fail("the sight lost its lock while the bomb fell");
            if (load != null && load.State != PartStates.DEAD) result.Fail("the bomb did not go off");
            if (high > 60) result.Fail("the bomb went off " + high.ToString("0") + " m above the ground");
            if (!(miss <= near)) result.Fail(string.Format("the bomb came down {0:0} m from the locked point, more than {1:0}", miss, near));
        }

        // Does the sight's window show a picture? Dark and even means that BDArmory draws nothing.
        static void Seen(Report.Result result)
        {
            Type type = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("BDArmory.Targeting.TargetingCamera")).FirstOrDefault(t => t != null);
            var texture = type == null ? null : Reach.Get(type.GetField("Instance").GetValue(null), "targetCamRenderTexture") as RenderTexture;
            if (texture == null) { result.Fail("the bomb sight's window has no picture at all"); return; }
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = texture;
            var copy = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
            RenderTexture.active = before;
            Color32[] pixels = copy.GetPixels32();
            UnityEngine.Object.Destroy(copy);
            double mean = pixels.Average(p => (double)p.g), spread = Math.Sqrt(pixels.Average(p => (p.g - mean) * (p.g - mean)));
            result.Notes.Add(string.Format("the sight's picture: brightness {0:0} of 255, spread {1:0.0}", mean, spread));
            if (mean < 8) result.Fail("the bomb sight's window is black");
        }

        static Vector3 Seen(Vessel vessel, Part part) { return vessel.rootPart.transform.InverseTransformPoint(part.transform.position); }
        static Vector3 Ahead(Vessel vessel) { return Vector3.ProjectOnPlane(vessel.ReferenceTransform.up, vessel.upAxis).normalized; }
        static Vector3 Target(PartModule camera) { return (Vector3)Reach.Get(camera, "groundTargetPosition"); }

        // Level and straight at one speed, whatever wings and weight want.
        static void Fly(Vessel vessel)
        {
            if (vessel == null || vessel.packed) return;
            vessel.IgnoreGForces(5);                    // from rest to full speed in one step
            Aloft.Straighten(vessel);
            Aloft.Go(vessel, Ahead(vessel) * Speed);
        }

        // The height of a part's skin below the root, seen from below, in the root's own z (down).
        static float Skin(Part root, Part part, float x, float y)
        {
            Vector3 from = root.transform.TransformPoint(new Vector3(x, y, 5)), up = -root.transform.forward;
            foreach (RaycastHit hit in Physics.RaycastAll(from, up, 10).OrderBy(h => h.distance))
                if (hit.collider.GetComponentInParent<Part>() == part) return root.transform.InverseTransformPoint(hit.point).z;
            return float.NaN;
        }

        static IEnumerator Aim(Vessel vessel, PartModule camera, Vector3 at, Action alive)
        {
            // BDArmory's own way to turn the camera to a place and lock it there; it needs a few frames, in which the craft must be kept flying
            camera.StartCoroutine((IEnumerator)Reach.Call(camera, "PointToPositionRoutine", at, 6f, null, true, null));
            for (int i = 0; i < 10; i++) { Fly(vessel); yield return new WaitForFixedUpdate(); }
            for (float from = Time.time; Time.time - from < 7 && (bool)Reach.Get(camera, "slewingToPosition");) { alive(); Fly(vessel); yield return new WaitForFixedUpdate(); }
            for (int i = 0; i < 25; i++) { Fly(vessel); yield return new WaitForFixedUpdate(); }
        }

        static IEnumerator Hidden(Vessel vessel, Report report, Report.Result result, string name)
        {
            IEnumerator shot = FlightTests.Screen(report, result, name + "_craft");
            while (shot.MoveNext()) { Fly(vessel); yield return shot.Current; }
        }
    }
}
