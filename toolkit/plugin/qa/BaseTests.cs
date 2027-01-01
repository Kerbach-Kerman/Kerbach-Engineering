// The trial of our own bases (../basetrial, reached by name): launch sites, buildings that fall to shells and stay fallen, and what fifty of them cost.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class BaseTests
    {
        const string Runway = "KerbachTrialRunway", Water = "KerbachTrialWater", Save = "KerbachQA";
        static Type late;                                // the plugin, if the test loaded it by itself
        static Type Trial { get { return late ?? AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType("KerbachEngineering.BaseTrial.Bases")).FirstOrDefault(t => t != null); } }
        static string Home { get { return Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "KerbachQA"); } }
        static List<DestructibleBuilding> Bunkers { get { return (List<DestructibleBuilding>)Reach.Static(Trial, "Bunkers"); } }

        // check = hangar | stand | damage | speed | water | load
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            string check = node.GetValue("check");
            int errors = report.ErrorCount;
            if (check != "load") yield return Placed(result, alive);
            if (result.Problems.Count > 0) yield break;
            switch (check)
            {
                case "hangar": yield return Hangar(node, result, report, alive); break;
                case "stand": yield return Stand(node, result, report, alive); break;
                case "damage": yield return Damage(result, report, alive); break;
                case "speed": yield return Speed(node, result, report, alive); break;
                case "water": yield return Afloat(node, result, report, alive); break;
                case "load": yield return Load(node, result, report, alive); break;
                default: throw new Exception("no such check: " + check);
            }
            Tests.LogProblems(report, errors, result);
        }

        static IEnumerator Placed(Report.Result result, Action alive)
        {
            if (Trial == null) { result.Fail("test: KerbachBaseTrial.dll is not loaded"); yield break; }
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < 60 && !(bool)Reach.Static(Trial, "Ready") && (string)Reach.Static(Trial, "Problem") == "";) { alive(); yield return null; }
            if ((string)Reach.Static(Trial, "Problem") != "") result.Fail("the bases were not placed: " + Reach.Static(Trial, "Problem"));
            else if (!(bool)Reach.Static(Trial, "Ready")) result.Fail("the bases were not placed in 60 s");
        }

        static IEnumerator Wait(float seconds, Action alive)
        {
            for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < seconds;) { alive(); yield return null; }
        }

        // Everything within 10 cm of the place in the file. In flight only: elsewhere KSP moves the planet about.
        static void Places(string when, Report.Result result)
        {
            var said = new List<string>(); var ground = new List<string>();
            foreach (object p in (IEnumerable)Reach.Static(Trial, "Places"))
            {
                double off = (double)Reach.Get(p, "Off");
                string name = ((string)Reach.Get(p, "Name")).Replace("KerbachTrial", "");
                said.Add(name + " " + (off * 100).ToString("0.0"));
                double beside = (double)Reach.Get(p, "OnGround");
                ground.Add(name + " " + (beside * 100).ToString("0.0"));
                if (!(beside < .1)) result.Fail(string.Format("{0}: {1} stands {2:0.00} m off its place on the ground", when, name, beside));
            }
            result.Notes.Add(when + ", cm off the place on the ground: " + string.Join(", ", ground.ToArray()) + "; against KSP's exact sums: " + string.Join(", ", said.ToArray()));
            CelestialBody home = FlightGlobals.GetHomeBody();
            result.Notes.Add(when + ": KSP draws the whole planet " + (((Vector3d)home.pqsController.transform.position - home.position).magnitude * 100).ToString("0.0") + " cm off its exact place");
        }

        static Transform Root(string name)
        {
            foreach (object p in (IEnumerable)Reach.Static(Trial, "Places")) if ((string)Reach.Get(p, "Name") == name) return ((PQSCity2)Reach.Get(p, "City")).transform;
            throw new Exception("no place " + name);
        }

        // A picture with a camera of its own beside KSP's: from and to are in the runway's directions, x north or south, y up, z east.
        static IEnumerator Shot(Report report, Report.Result result, string name, Transform frame, Vector3 from, Vector3 to)
        {
            yield return new WaitForEndOfFrame();
            var holder = new GameObject("KerbachQA camera");
            var target = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
            var picture = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            RenderTexture before = RenderTexture.active;
            try
            {
                Camera camera = holder.AddComponent<Camera>();
                camera.enabled = false;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(.5f, .65f, .8f);
                camera.cullingMask = 1 << 0 | 1 << 1 | 1 << 4 | 1 << 15;           // craft, water, ground and buildings
                camera.fieldOfView = 50;
                camera.nearClipPlane = .5f; camera.farClipPlane = 5000;
                holder.transform.position = frame.TransformPoint(from);
                holder.transform.LookAt(frame.TransformPoint(to), frame.up);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                picture.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                camera.targetTexture = null;
                File.WriteAllBytes(Path.Combine(report.Folder, name + ".jpg"), ImageConversion.EncodeToJPG(picture, 80));
                result.Pictures.Add(name + ".jpg");
            }
            finally
            {
                RenderTexture.active = before;
                UnityEngine.Object.DestroyImmediate(holder);
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(picture);
            }
        }

        // ---- the hangar's launch list

        // as a player does it: a craft in the hangar (without one KSP locks the launch button and hides the list), the list, its button for our runway
        static IEnumerator Hangar(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            // KSP's greeting for a new player locks the button too
            ScenarioNewGameIntro intro = UnityEngine.Object.FindObjectOfType<ScenarioNewGameIntro>();
            if (intro != null) { intro.editorComplete = true; Reach.Call(intro, "CloseTutorialWindow"); }
            InputLockManager.RemoveControlLock("intro_Editor");
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            int count = EditorLogic.fetch.ship.parts.Count;
            result.Notes.Add("KSP allows from this hangar: " + string.Join(", ", EditorDriver.ValidLaunchSites.ToArray()) + "; launch button locked: " + InputLockManager.IsLocked(ControlTypes.EDITOR_LAUNCH));
            foreach (string site in new[] { Runway, Water }) if (!EditorDriver.ValidLaunchSites.Contains(site)) result.Fail("KSP does not allow a launch from " + site);

            KSP.UI.UILaunchsiteController list = UnityEngine.Object.FindObjectsOfType<KSP.UI.UILaunchsiteController>().FirstOrDefault();
            if (list == null)
            {
                list = Resources.FindObjectsOfTypeAll<KSP.UI.UILaunchsiteController>().FirstOrDefault(l => l.gameObject.scene.IsValid());
                string way = "";
                for (Transform t = list == null ? null : list.transform; t != null; t = t.parent) way += " < " + t.name + (t.gameObject.activeSelf ? "" : " (off)");
                result.Fail("KSP does not show its launch list by itself: " + (list == null ? "there is none" : way));
                for (Transform t = list == null ? null : list.transform; t != null && !t.gameObject.activeInHierarchy; t = t.parent) t.gameObject.SetActive(true);
                yield return new WaitForSecondsRealtime(1);
            }
            MonoBehaviour ours = null;
            if (list != null)
            {
                var shown = new List<string>();
                foreach (MonoBehaviour item in (IEnumerable)Reach.Get(list, "launchPadItems")) { string name = (string)Reach.Get(item, "siteName"); shown.Add(name); if (name == Runway) ours = item; }
                result.Notes.Add("the launch list shows: " + string.Join(", ", shown.ToArray()));
                foreach (string site in new[] { Runway, Water }) if (!shown.Contains(site)) result.Fail("the launch list does not show " + site);
                list.OnPointerEnter(null);
            }
            yield return new WaitForSecondsRealtime(2);
            yield return new WaitForEndOfFrame();
            Photo.Screen(Path.Combine(report.Folder, "bases_hangar.jpg"));
            result.Pictures.Add("bases_hangar.jpg");

            bool pressed = ours != null;                                            // the button is gone after the change of scene, and then equals null
            if (pressed) Reach.Call(ours, "MouseInput_Launch"); else EditorLogic.fetch.launchVessel(Runway);
            for (float from = Time.realtimeSinceStartup; !HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null || FlightGlobals.ActiveVessel.packed;)
            {
                if (Time.realtimeSinceStartup - from > 90) { result.Fail("no launch within 90 s of the button, scene " + HighLogic.LoadedScene); yield break; }
                alive(); yield return null;
            }
            yield return Wait(5, alive);
            Vessel v = FlightGlobals.ActiveVessel;
            Vector3 at = Root(Runway).InverseTransformPoint(v.transform.position);
            result.Notes.Add(string.Format("launched with {0}: {1} of {2} parts, from {3}, {4:0.0} m beside the runway's middle, {5:0} m from its west end", pressed ? "the list's own button" : "a call of ours", v.parts.Count, count, v.launchedFrom, at.x, at.z + 300));
            if (v.parts.Count != count) result.Fail((count - v.parts.Count) + " parts lost at the launch");
            if (Mathf.Abs(at.x) > 3 || Mathf.Abs(at.z + 280) > 10) result.Fail("the craft is not at the start of our runway");
            yield return FlightTests.Screen(report, result, "bases_launched");
        }

        // ---- a craft on our runway, the runway on the ground, twice with a change of scene in between

        static string Copy(ConfigNode node, Report report, string name)
        {
            string file = Path.Combine(report.Folder, name);
            File.Copy(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")), file, true);
            return file;
        }

        static IEnumerator Stand(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            string file = Copy(node, report, "stand.craft");
            int count = ConfigNode.Load(file).GetNodes("PART").Length;
            for (int turn = 1; turn <= 2; turn++)
            {
                string when = turn == 1 ? "first launch" : "after leaving the scene";
                yield return Scenes.Runway(file, 1, false, Runway);
                Vessel v = FlightGlobals.ActiveVessel;
                v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
                yield return Wait(6, alive);
                if (v == null || v.state == Vessel.State.DEAD) { result.Fail(when + ": the craft is gone"); yield break; }
                if (v.parts.Count != count) result.Fail(string.Format("{0}: {1} of {2} parts are left", when, v.parts.Count, count));
                Places(when, result);
                Transform way = Root(Runway);
                Vector3 at = way.InverseTransformPoint(v.transform.position);
                result.Notes.Add(string.Format("{0}: the craft stands {1:0.0} m beside the middle, {2:0} m from the west end, its nose {3:0.0} degrees off the runway; landed at \"{4}\", situation {5}",
                    when, at.x, at.z + 300, Vector3.Angle(Vector3.ProjectOnPlane(v.ReferenceTransform.up, way.up), way.forward), v.landedAt, v.situation));
                if (Mathf.Abs(at.x) > 3 || Mathf.Abs(at.z + 280) > 10) result.Fail(when + ": the craft is not at the start of the runway");
                Lies(way, when, result);
                if (turn == 2) yield break;
                yield return Shot(report, result, "bases_runway", way, new Vector3(-60, 25, -340), new Vector3(0, 0, -200));
                yield return Shot(report, result, "bases_far_end", way, new Vector3(30, 4, 320), new Vector3(0, 0, 270));
                yield return Shot(report, result, "bases_all", way, new Vector3(-220, 150, -420), new Vector3(-40, 0, -100));
            }
        }

        // how far the top is above the ground beside it, and whether the ground comes through
        static void Lies(Transform way, string when, Report.Result result)
        {
            float low = float.MaxValue, high = float.MinValue;
            int through = 0, none = 0;
            for (int z = -295; z <= 295; z += 10)
            {
                RaycastHit hit;
                for (int x = -14; x <= 14; x += 7)
                    if (!Physics.Raycast(way.TransformPoint(new Vector3(x, 50, z)), -way.up, out hit, 100, 1 << 15) || hit.collider.name != "slab") through++;
                foreach (int x in new[] { -16, 16 })
                    if (Physics.Raycast(way.TransformPoint(new Vector3(x, 50, z)), -way.up, out hit, 100, 1 << 15)) { float h = hit.distance - 50; low = Mathf.Min(low, h); high = Mathf.Max(high, h); }
                    else none++;
            }
            result.Notes.Add(string.Format("{0}: the runway's top is {1:0.00} to {2:0.00} m above the ground beside it ({3} places without solid ground)", when, low, high, none));
            if (through > 0) result.Fail(when + ": the ground comes through the runway at " + through + " of 300 places");
        }

        // ---- a tank gun against the two bunkers, then the save

        static IEnumerator Damage(Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = Tests.OnePartCraft(Named("kerbachCockpit_spitfire"), Quaternion.AngleAxis(90, Vector3.right));      // with a pilot: BDArmory switches the guns of a craft without control off
            Tests.Hang(craft, Named("kerbachTank_kwk36"), new Vector3(0, 0, -1.5f), Quaternion.LookRotation(Vector3.down, Vector3.back), null, null);
            Tests.Hang(craft, Named("missileController"), new Vector3(0, -1, -1.2f), Quaternion.FromToRotation(Vector3.up, Vector3.back), null, null);
            string file = Path.Combine(report.Folder, "bunkers.craft");
            craft.Save(file);
            yield return Scenes.Runway(file, 1, false, Runway);
            Vessel own = FlightGlobals.ActiveVessel;
            Quaternion stood = own.transform.rotation;      // at once: a cockpit with a gun on its back falls over
            foreach (Part p in own.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return Wait(4, alive);
            PartModule gun = own.parts.Select(p => Reach.Module(p, "ModuleWeapon")).FirstOrDefault(m => m != null);
            PartModule turret = own.parts.Select(p => Reach.Module(p, "ModuleTurret")).FirstOrDefault(m => m != null);
            if (gun == null || turret == null) { result.Fail("test: the gun is missing"); yield break; }
            if (!own.IsControllable) { result.Fail("test: nobody controls the craft, so the gun stays off"); yield break; }
            DestructibleBuilding weak = Bunkers[0], strong = Bunkers[1];
            foreach (DestructibleBuilding b in new[] { weak, strong }) if (!b.gameObject.activeInHierarchy || !b.IsIntact) { result.Fail(b.name + " is not there or not whole at the start"); yield break; }
            Transform way = Root(Runway);
            Vector3 spot = way.InverseTransformPoint(own.transform.position);
            Hang(own, way.TransformPoint(spot + Vector3.up * 3), stood, true);
            Reach.Call(gun, "EnableWeapon");
            for (float from = Time.time; Time.time - from < 6 && Reach.Get(gun, "weaponState").ToString() != "Enabled";) { alive(); yield return null; }
            Reach.Set(gun, "turret", null);                 // else it would follow the mouse
            PartResource rounds = gun.part.Resources[(string)Reach.Get(gun, "ammoName")];
            gun.Fields["AmmoTypeNum"].SetValue(1f, gun);
            Reach.Call(gun, "SetupAmmo", null, null, false);

            var needed = new int[2];
            bool explosive = false;
            for (int i = 0; i < 2; i++)
            {
                DestructibleBuilding b = i == 0 ? weak : strong;
                Transform whole = b.CollapsibleObjects[0].collapseObject.transform, muzzle = ((Transform[])Reach.Get(gun, "fireTransforms"))[0];
                // the gun turns itself, 6 degrees a second; the craft hangs fast
                for (float from = Time.time; Time.time - from < 45 && Vector3.Angle(muzzle.forward, whole.position + whole.up - muzzle.position) > .15f;)
                { alive(); Reach.Call(turret, "AimToTarget", whole.position + whole.up); yield return new WaitForFixedUpdate(); }
                if (Vector3.Angle(muzzle.forward, whole.position + whole.up - muzzle.position) > .5f) result.Fail("test: the gun does not come round to " + b.name);
                result.Notes.Add(string.Format("{0}: strength {1:0}, falls above {2:0}, {3:0} m away, the barrel {4:0.0} degrees off it", b.name, b.impactMomentumThreshold, b.impactMomentumThreshold * 2, Vector3.Distance(muzzle.position, whole.position), Vector3.Angle(muzzle.forward, whole.position + whole.up - muzzle.position)));
                if (result.Problems.Count > 0) yield break;
                if (i == 0) yield return Shot(report, result, "bases_bunker_before", b.transform, new Vector3(14, 8, -18), new Vector3(0, 1, 0));
                var steps = new List<string>();
                int shots = 0, hits = 0;
                while (b.IsIntact && shots < 30)
                {
                    float before = b.FacilityDamageFraction;
                    rounds.amount = rounds.maxAmount;
                    double had = rounds.amount;
                    Reach.Set(gun, "agHoldFiring", true);
                    for (float from = Time.time; Time.time - from < 20 && rounds.amount > had - .5;) { alive(); yield return null; }
                    Reach.Set(gun, "agHoldFiring", false);
                    if (rounds.amount > had - .5) { result.Fail(b.name + ": the gun did not fire at shot " + (shots + 1) + "; " + string.Join(", ", new[] { "weaponState", "pointingAtSelf", "isReloading", "isOverheated", "ammoCount" }.Select(n => n + " " + Reach.Get(gun, n)).ToArray()) + ", controllable " + own.IsControllable + ", packed " + own.packed); yield break; }
                    shots++;
                    yield return new WaitForSeconds(1);
                    if (!b.IsIntact || b.FacilityDamageFraction > before + .01f) hits++;
                    steps.Add(b.FacilityDamageFraction.ToString("0.0"));
                    if (shots == 1)
                    {
                        float after = b.FacilityDamageFraction;
                        if (after <= 0 && b.IsIntact && !explosive)
                        {
                            explosive = true; shots = 0; steps.Clear();
                            result.Notes.Add(b.name + ": the armor-piercing shell did no damage, high explosive from here on");
                            gun.Fields["AmmoTypeNum"].SetValue(2f, gun);
                            Reach.Call(gun, "SetupAmmo", null, null, false);
                            continue;
                        }
                        if (after <= 0 && b.IsIntact) { result.Fail(b.name + ": the first shell did no damage"); yield return Shot(report, result, "bases_miss", b.transform, new Vector3(14, 8, -18), new Vector3(0, 1, 0)); yield break; }
                        yield return new WaitForSeconds(12);
                        result.Notes.Add(string.Format("{0}: damage {1:0.0} after the first hit, {2:0.0} twelve seconds later; KSP's own damage {3:0.0}", b.name, after, b.FacilityDamageFraction, b.Damage));
                        if (b.FacilityDamageFraction < after - .01f) result.Notes.Add(b.name + " HEALS by itself");
                        // a strength that one shell breaks, or thirty don't, says nothing: then set both to what five and ten hits need
                        if (i == 0 && (b.impactMomentumThreshold * 2 / after < 3 || b.impactMomentumThreshold * 2 / after > 12))
                        {
                            weak.impactMomentumThreshold = after * 4.5f / 2; strong.impactMomentumThreshold = weak.impactMomentumThreshold * 2;
                            result.Notes.Add(string.Format("strengths changed to {0:0} and {1:0} to suit the gun", weak.impactMomentumThreshold, strong.impactMomentumThreshold));
                        }
                    }
                }
                needed[i] = hits;
                result.Notes.Add(string.Format("{0}: {1} shots, {2} hits, damage after each: {3}", b.name, shots, hits, string.Join(", ", steps.ToArray())));
                if (b.IsIntact) { result.Fail(b.name + " still stands after " + shots + " shots"); yield break; }
                yield return Wait(2, alive);
                GameObject rubble = b.CollapsibleObjects[0].replacementObject;
                if (whole.gameObject.activeInHierarchy || !rubble.activeInHierarchy || !b.IsDestroyed) result.Fail(b.name + " counts as fallen but does not look it");
                if (i == 0)
                {
                    if (!strong.IsIntact || strong.FacilityDamageFraction > 0) result.Fail("the strong bunker took damage from shells at the weak one");
                    yield return Shot(report, result, "bases_bunker_after", b.transform, new Vector3(14, 8, -18), new Vector3(0, 1, 0));
                    // only the weak one is down in the save, and the craft stands on the runway in it
                    Hang(own, way.TransformPoint(spot + Vector3.up * .05f), stood, false);
                    yield return Wait(3, alive);
                    Keep(result);
                    Hang(own, way.TransformPoint(spot + Vector3.up * 3), stood, true);
                }
            }
            float ratio = needed[1] / (float)Mathf.Max(1, needed[0]);
            result.Notes.Add("the strong one took " + ratio.ToString("0.0") + " times as many hits");
            if (ratio < 1.5f || ratio > 2.5f) result.Fail("twice the strength took " + ratio.ToString("0.0") + " times the hits");

            yield return Back(result, alive);
            if (result.Problems.Count > 0) yield break;
            Down("loaded save", result);
            Places("after loading the save", result);

            // the new game is checked in "load": KSP sets buildings back on the way through the main menu, which the tests' own new save skips
            yield return Menu(alive);
            result.Notes.Add("damage BDArmory would have carried on without our clearing: " + ((float)Reach.Static(Trial, "CarriedOver")).ToString("0.0"));
        }

        static IEnumerator Menu(Action alive)
        {
            HighLogic.LoadScene(GameScenes.MAINMENU);
            while (HighLogic.LoadedScene != GameScenes.MAINMENU) { alive(); yield return null; }
            yield return Wait(3, alive);
        }

        static void Hang(Vessel v, Vector3 at, Quaternion turned, bool fast)
        {
            v.IgnoreGForces(20);
            v.SetRotation(turned);
            v.SetPosition(at);
            foreach (Part p in v.parts)
            {
                if (p.rb == null) continue;
                p.rb.constraints = RigidbodyConstraints.None;
                p.rb.velocity = p.rb.angularVelocity = Vector3.zero;
                if (fast) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            }
        }

        static AvailablePart Named(string name)
        {
            AvailablePart info = PartLoader.getPartInfoByName(name.Replace('_', '.'));
            if (info == null) throw new Exception("no part " + name);
            return info;
        }

        static string Kept { get { return Path.Combine(Home, "bases.sfs"); } }
        static string Persistent { get { return Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "saves", Save, "persistent.sfs"); } }

        // The save with the fallen bunker, for the next start of KSP too. Deleted with the trial.
        static void Keep(Report.Result result)
        {
            GamePersistence.SaveGame("persistent", Save, SaveMode.OVERWRITE);
            File.Copy(Persistent, Kept, true);
            string text = File.ReadAllText(Kept);
            result.Notes.Add("the save has the weak bunker: " + text.Contains("KerbachBaseTrial/weak") + "; names of our own classes in it: " + text.Contains("KerbachEngineering.BaseTrial"));
        }

        static void Down(string when, Report.Result result)
        {
            DestructibleBuilding weak = Bunkers[0], strong = Bunkers[1];
            result.Notes.Add(string.Format("{0}: weak {1}, strong {2}", when, weak.IsDestroyed ? "down" : "whole", strong.IsDestroyed ? "down" : "whole"));
            if (!weak.IsDestroyed || weak.CollapsibleObjects[0].collapseObject.activeInHierarchy || !weak.CollapsibleObjects[0].replacementObject.activeInHierarchy) result.Fail(when + ": the weak bunker is not down");
            if (!strong.IsIntact || !strong.CollapsibleObjects[0].collapseObject.activeInHierarchy) result.Fail(when + ": the strong bunker is not whole");
        }

        // Opens the kept save and waits for the craft in it.
        static IEnumerator Back(Report.Result result, Action alive)
        {
            if (!File.Exists(Kept)) { result.Fail("test: no save from the damage check"); yield break; }
            if (!File.Exists(Path.Combine(Path.GetDirectoryName(Persistent), "made-by-kerbach-qa.txt"))) { result.Fail("test: the tests' own save folder is missing"); yield break; }
            Vessel old = HighLogic.LoadedSceneIsFlight ? FlightGlobals.ActiveVessel : null;
            File.Copy(Kept, Persistent, true);
            Game game = GamePersistence.LoadGame("persistent", Save, true, false);
            if (game == null || game.flightState == null) { result.Fail("the save can't be read"); yield break; }
            HighLogic.CurrentGame = game;
            HighLogic.SaveFolder = Save;
            GamePersistence.UpdateScenarioModules(game);
            FlightDriver.StartAndFocusVessel(game, game.flightState.activeVesselIdx);
            for (float from = Time.realtimeSinceStartup; ;)
            {
                yield return null;
                alive();
                Vessel now = FlightGlobals.fetch == null ? null : FlightGlobals.ActiveVessel;
                if (HighLogic.LoadedSceneIsFlight && FlightGlobals.ready && now != null && now != old && !now.packed) break;
                if (Time.realtimeSinceStartup - from > 90) { result.Fail("the save did not come to life in 90 s"); yield break; }
            }
            yield return Wait(4, alive);
        }

        // ---- a new start of KSP: the kept save without the bases (not placed yet, or the plugin gone), then with them

        static IEnumerator Load(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            // with the plugin installed as for a player it goes straight to the second half
            bool there = Trial != null && ((ICollection)Reach.Static(Trial, "Places")).Count > 0;
            if (there) yield return Placed(result, alive); else yield return Without(result, report, alive);
            if (result.Problems.Count > 0 || Trial == null) yield break;
            yield return Back(result, alive);
            if (result.Problems.Count > 0) yield break;
            Down("after a restart of KSP", result);
            Places("after a restart of KSP", result);
            yield return Shot(report, result, "bases_restart", Root(Runway), new Vector3(-90, 20, -200), new Vector3(0, 0, -80));

            yield return Menu(alive);
            yield return Scenes.Runway(Copy(node, report, "new.craft"), 1, false, Runway);
            yield return Wait(4, alive);
            foreach (DestructibleBuilding b in Bunkers.Take(2))
            {
                bool whole = b.IsIntact && b.FacilityDamageFraction == 0 && b.CollapsibleObjects[0].collapseObject.activeInHierarchy && !b.CollapsibleObjects[0].replacementObject.activeInHierarchy;
                result.Notes.Add("new game: " + b.name + (whole ? " whole" : " NOT whole"));
                if (!whole) result.Fail("new game: " + b.name + " is not whole");
            }
            Places("in a new game", result);
        }

        static IEnumerator Without(Report.Result result, Report report, Action alive)
        {
            yield return Back(result, alive);
            if (result.Problems.Count > 0) yield break;
            Vessel v = FlightGlobals.ActiveVessel;
            result.Notes.Add(string.Format("without the bases{0}: the save opens, \"{1}\" has {2} parts, {3:0.0} m above the ground", Trial == null ? " and their plugin" : "", v.vesselName, v.parts.Count, v.radarAltitude));
            if (v.parts.Count != 3) result.Fail("without the bases: " + v.parts.Count + " of 3 parts are left");
            GamePersistence.SaveGame("persistent", Save, SaveMode.OVERWRITE);
            result.Notes.Add("saved again without them, the fallen bunker is still noted: " + File.ReadAllText(Persistent).Contains("KerbachBaseTrial/weak"));
            yield return FlightTests.Screen(report, result, "bases_without");
            if (Trial == null)
            {
                string spare = Path.Combine(Home, "KerbachBaseTrial.dll");          // kept outside GameData, so that KSP itself never saw it
                if (!File.Exists(spare)) yield break;
                late = System.Reflection.Assembly.LoadFrom(spare).GetType("KerbachEngineering.BaseTrial.Bases");
            }

            yield return Menu(alive);
            yield return (IEnumerator)Reach.CallStatic(Trial, "Put");
            yield return Placed(result, alive);
            if (result.Problems.Count > 0) yield break;
        }

        // ---- fifty bunkers in view, off and on by turns

        static IEnumerator Speed(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int rounds = (int)FlightTests.Number(node, "rounds", 4);
            float seconds = FlightTests.Number(node, "seconds", 5);
            string file = Copy(node, report, "speed.craft");
            int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
            Meter meter = null;
            GameObject many = (GameObject)Reach.Static(Trial, "Many");
            Tests.Afterwards += () =>
            {
                if (meter != null) meter.Stop();
                many.SetActive(false);
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = rate;
            };
            yield return Scenes.Runway(file, 1, false, Runway);
            FlightGlobals.ActiveVessel.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            QualitySettings.vSyncCount = 0;             // the measurement must not wait for the screen
            Application.targetFrameRate = -1;
            meter = Meter.Start(false);
            yield return Wait(5, alive);
            FlightCamera camera = FlightCamera.fetch;
            many.SetActive(true);
            yield return Wait(1, alive);
            MeshRenderer[] walls = Bunkers.Skip(2).Select(b => b.CollapsibleObjects[0].collapseObject.GetComponent<MeshRenderer>()).ToArray();
            // turn KSP's own camera until it sees the most of them
            float best = 0; int most = -1;
            for (float heading = 0; heading < 2 * Mathf.PI; heading += Mathf.PI / 8)
            {
                Turn(camera, heading);
                yield return Wait(.2f, alive);
                int seen = Seen(camera, walls);
                if (seen > most) { most = seen; best = heading; }
            }
            Turn(camera, best);
            yield return Wait(.5f, alive);
            result.Notes.Add(string.Format("{0} of 50 bunkers in view, the nearest {1:0} m away; window {2} x {3}", Seen(camera, walls), walls.Min(w => Vector3.Distance(w.transform.position, camera.transform.position)), Screen.width, Screen.height));
            if (Seen(camera, walls) < 50) result.Notes.Add("NOT all of them are in view");
            yield return FlightTests.Screen(report, result, "bases_fifty");
            Turn(camera, best);

            var frame = new List<double>[] { new List<double>(), new List<double>() };
            var step = new List<double>[] { new List<double>(), new List<double>() };
            for (int i = 0; i < rounds * 2; i++)
            {
                int on = (i + i / 2) % 2;               // off on on off, so that a slow drift weighs on both alike
                many.SetActive(on == 1);
                yield return Wait(1.5f, alive);
                meter.Clear();
                var frames = new List<double>();
                for (float from = Time.realtimeSinceStartup; Time.realtimeSinceStartup - from < seconds;) { alive(); yield return null; frames.Add(Time.unscaledDeltaTime * 1000); }
                frame[on].Add(Middle(frames)); step[on].Add(Middle(meter.Steps));
            }
            string[] what = { "picture", "physics step" };
            List<double>[][] both = { frame, step };
            for (int k = 0; k < 2; k++)
            {
                double off = both[k][0].Average(), with = both[k][1].Average(), more = k == 0 ? 100 * (1 - off / with) : 100 * (with / off - 1);
                result.Notes.Add(string.Format("{0}: {1:0.00} ms without, {2:0.00} ms with, {3}; each round without {4}, with {5}", what[k], off, with,
                    k == 0 ? more.ToString("0.0") + "% fewer pictures a second" : more.ToString("0.0") + "% more time",
                    string.Join(" ", both[k][0].Select(x => x.ToString("0.00")).ToArray()), string.Join(" ", both[k][1].Select(x => x.ToString("0.00")).ToArray())));
                if (more >= 5) result.Fail("50 bunkers cost " + more.ToString("0.0") + "% of the " + what[k] + (k == 0 ? "s a second" : " time"));
            }
        }

        static double Middle(List<double> all) { if (all.Count == 0) return double.NaN; return all.OrderBy(x => x).ElementAt(all.Count / 2); }
        static void Turn(FlightCamera camera, float heading) { camera.SetDistanceImmediate(60); camera.camHdg = heading; camera.camPitch = .35f; }
        static int Seen(FlightCamera camera, MeshRenderer[] walls)
        {
            Plane[] edges = GeometryUtility.CalculateFrustumPlanes(camera.mainCamera);
            return walls.Count(w => GeometryUtility.TestPlanesAABB(edges, w.bounds));
        }

        // ---- a craft on floats at the site on the sea

        static IEnumerator Afloat(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            string file = Path.Combine(report.Folder, "floats.craft");
            Report.Result hangar = report.Add(result.Name + ": putting the floats on");
            yield return FloatTests.Hangar(node, file, u => { }, hangar, report, alive);
            if (!File.Exists(file)) { result.Fail("test: no craft on floats came out of the hangar"); yield break; }
            int count = ConfigNode.Load(file).GetNodes("PART").Length, errors = report.ErrorCount;
            yield return Scenes.Runway(file, 1, false, Water);
            Vessel v = FlightGlobals.ActiveVessel;
            Transform site = Root(Water);
            result.Notes.Add(string.Format("when physics takes hold: {0:0.00} m high, situation {1}, {2:0.0} m from the site", v.altitude, v.situation, Vector3.Distance(v.transform.position, site.position)));
            var heights = new List<double>();
            for (float from = Time.time; Time.time - from < 30;)
            {
                alive();
                if (v == null || v.state == Vessel.State.DEAD) { result.Fail("the craft was lost after " + (Time.time - from).ToString("0") + " s"); yield break; }
                if (v.parts.Count < count) { result.Fail((count - v.parts.Count) + " parts lost after " + (Time.time - from).ToString("0") + " s"); yield break; }
                if (Time.time - from > 20) heights.Add(v.altitude);
                yield return new WaitForFixedUpdate();
            }
            Places("at sea", result);
            float leans = Vector3.Angle(-v.ReferenceTransform.forward, v.upAxis);
            result.Notes.Add(string.Format("after 30 s: {0} of {1} parts, {2:0.00} to {3:0.00} m high in the last 10 s, leaning {4:0.0} degrees, situation {5}, {6:0.0} m from the site, water {7:0} m deep",
                v.parts.Count, count, heights.Min(), heights.Max(), leans, v.situation, Vector3.Distance(v.transform.position, site.position), -v.terrainAltitude));
            if (!v.Splashed) result.Fail("KSP does not count it as on the water");
            if (heights.Min() < -1 || heights.Max() - heights.Min() > .5) result.Fail("it does not lie quietly on the water");
            if (leans > 15) result.Fail("it leans " + leans.ToString("0") + " degrees");
            yield return Shot(report, result, "bases_water", site, new Vector3(-12, 6, -14), new Vector3(3, 1, 3));
        }
    }
}
