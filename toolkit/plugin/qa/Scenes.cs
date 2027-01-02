// Moves between KSP's scenes, always in the tests' own save. Every launch, and the first visit to the hangar, starts from a fresh save.
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class Scenes
    {
        const string Save = "KerbachQA";                 // the User's own saves are never opened
        const string Marker = "made-by-kerbach-qa.txt";  // proves that the save is ours

        static IEnumerator FreshSave()
        {
            string folder = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "saves", Save);
            string marker = Path.Combine(folder, Marker);
            if (Directory.Exists(folder) && !File.Exists(marker))
                throw new Exception("saves/" + Save + " exists but was not made by the tests, so it was left alone");
            Directory.CreateDirectory(folder);
            File.WriteAllText(marker, "Made by KerbachQA, overwritten by every test run.");

            // KSP takes craft that stand in the flight it leaves into the next save, where their crews don't exist: that broke every one of them
            if (HighLogic.LoadedSceneIsFlight) { Remove(v => v != FlightGlobals.ActiveVessel); yield return null; }

            Game game = GamePersistence.CreateNewGame(Save, Game.Modes.SANDBOX,
                GameParameters.GetDefaultParameters(Game.Modes.SANDBOX, GameParameters.Preset.Normal),
                "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.SPH);
            HighLogic.CurrentGame = game;
            // no welcome windows in the pictures; must be off before the scene opens
            GameSettings.TUTORIALS_EDITOR_ENABLE = false;
            GameSettings.TUTORIALS_FLIGHT_ENABLE = false;
            HighLogic.SaveFolder = Save;
            GamePersistence.UpdateScenarioModules(game);
            GamePersistence.SaveGame("persistent", Save, SaveMode.OVERWRITE);
            GameEvents.onGameNewStart.Fire();
            game.Start();
            while (HighLogic.LoadedScene != GameScenes.SPACECENTER || HighLogic.LoadedSceneIsFlight) yield return null;
            yield return new WaitForSecondsRealtime(3);
            Remove(v => true);
            yield return null;
            // a save fresh from the main menu has no flight state yet
            if (HighLogic.CurrentGame.flightState != null) HighLogic.CurrentGame.flightState.protoVessels.RemoveAll(p => p.vesselType != VesselType.SpaceObject);
            GamePersistence.SaveGame("persistent", Save, SaveMode.OVERWRITE);
            ClearPopups();
        }

        static void Remove(Func<Vessel, bool> which)
        {
            if (FlightGlobals.fetch == null) return;
            foreach (Vessel v in FlightGlobals.Vessels.ToList())
                if (v != null && v.vesselType != VesselType.SpaceObject && which(v)) v.Die();
        }

        // Toolbar Controller's welcome window would stand in the pictures too.
        static void ClearPopups()
        {
            foreach (MonoBehaviour b in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>())
                if (b.GetType().Name == "IntroWindowClass") UnityEngine.Object.Destroy(b);
        }

        // Stays in the hangar if the test before was there too: loading a craft replaces the one that is open.
        public static IEnumerator Editor()
        {
            if (HighLogic.LoadedSceneIsEditor && HighLogic.SaveFolder == Save && EditorLogic.fetch != null && EditorLogic.fetch.ship != null) yield break;
            yield return FreshSave();
            EditorDriver.StartEditor(EditorFacility.SPH);
            while (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) yield return null;
            yield return new WaitForSecondsRealtime(3);
            // KSP greets a new player in the hangar, TUTORIALS_EDITOR_ENABLE or not: its window covered the ships in every picture of 2027-01-01
            ScenarioNewGameIntro intro = UnityEngine.Object.FindObjectOfType<ScenarioNewGameIntro>();
            if (intro != null) { intro.editorComplete = true; Reach.Call(intro, "CloseTutorialWindow"); }
            InputLockManager.RemoveControlLock("intro_Editor");
        }

        // site: the launch site, by KSP's name for it
        // seats: hire until so many kerbals are there; every: one in every seat, turrets too
        // Puts a craft file on the runway and returns as soon as physics has taken hold of it.
        public static IEnumerator Runway(string craft, int seats = 0, bool every = false, string site = "Runway")
        {
            yield return FreshSave();
            // a new save has four kerbals; hire until every seat can be filled
            KerbalRoster roster = HighLogic.CurrentGame.CrewRoster;
            while (roster.GetAvailableCrewCount() < seats) roster.GetNewKerbal(ProtoCrewMember.KerbalType.Crew);
            VesselCrewManifest crew = HighLogic.CurrentGame.CrewRoster.DefaultCrewForVessel(ConfigNode.Load(craft), null, true, false);
            // KSP seats nobody in turrets by itself
            if (every)
                foreach (PartCrewManifest part in crew.PartManifests)
                    for (int i = 0; i < part.PartInfo.partPrefab.CrewCapacity; i++)
                    {
                        if (part.GetPartCrew()[i] != null) continue;
                        ProtoCrewMember free = roster.Kerbals(ProtoCrewMember.KerbalType.Crew, ProtoCrewMember.RosterStatus.Available).FirstOrDefault(k => !crew.Contains(k));
                        if (free != null) part.AddCrewToSeat(free, i);
                    }
            FlightDriver.StartWithNewLaunch(craft, "Squad/Flags/default", site, crew);
            float began = Time.realtimeSinceStartup;
            while (!HighLogic.LoadedSceneIsFlight || !FlightGlobals.ready || FlightGlobals.ActiveVessel == null
                   || FlightGlobals.ActiveVessel.packed)
            {
                if (Time.realtimeSinceStartup - began > 180) throw new Exception("test: the craft on the runway did not come to life in 180 s");
                yield return null;
            }
            int others = FlightGlobals.Vessels.Count(v => v != null && v != FlightGlobals.ActiveVessel && v.vesselType != VesselType.SpaceObject);
            if (others > 0) Debug.LogWarning("[KerbachQA] " + others + " vessels besides the craft on the runway");
        }
    }
}
