// Automatic tests inside KSP. Does nothing at all unless KSP was started with -kerbachqa (see Run QA test.bat).
// Never part of the released mod: it lives in GameData/KerbachQA.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Runner : MonoBehaviour
    {
        public const string Argument = "-kerbachqa";
        const string Save = "KerbachQA";                 // the tests' own save; User's saves are never opened
        const string Marker = "made-by-kerbach-qa.txt";  // proves that the save is ours

        Report report;
        float lastStep;       // when the run last made progress
        float stepLimit = 1800;
        bool closing;

        void Start()
        {
            if (!Environment.GetCommandLineArgs().Any(a => a.Equals(Argument, StringComparison.OrdinalIgnoreCase)))
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            string home = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "KerbachQA");
            report = new Report(Path.Combine(home, "reports", DateTime.Now.ToString("yyyy-MM-dd_HHmmss")));
            Application.logMessageReceived += report.OnLog;
            Step("start", 1800);
            StartCoroutine(Run(Path.Combine(home, "run.cfg")));
        }

        void OnDestroy()
        {
            if (report != null) Application.logMessageReceived -= report.OnLog;
        }

        void Update()
        {
            if (report == null || closing || Time.realtimeSinceStartup - lastStep < stepLimit) return;
            Close("stopped: no progress for " + stepLimit + " seconds in: " + report.Phase);
        }

        void Step(string phase, float limit)
        {
            lastStep = Time.realtimeSinceStartup;
            stepLimit = limit;
            report.Phase = phase;
            report.Write();
        }

        void Close(string state)
        {
            if (closing) return;
            closing = true;
            report.State = state;
            report.Phase = "closed";
            report.Write();
            Application.Quit();
        }

        IEnumerator Run(string configFile)
        {
            Exception error = null;
            yield return Guard(Prepare(), e => error = e);
            if (error != null) { report.Add("prepare").Fail(error.ToString()); Close("failed"); yield break; }

            ConfigNode config = ConfigNode.Load(configFile) ?? new ConfigNode();
            foreach (ConfigNode node in config.GetNodes("TEST"))
            {
                Report.Result result = report.Add(node.GetValue("name") ?? "unnamed");
                Step(result.Name, 600);
                float began = Time.realtimeSinceStartup;
                yield return Guard(Tests.Start(node, result, report, () => lastStep = Time.realtimeSinceStartup),
                                   e => result.Fail(e.ToString()));
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            if (report.Results.Count == 0) report.Add("run.cfg").Fail("no TEST in " + configFile);
            Close("finished");
        }

        // Waits for the main menu, makes a fresh sandbox save and opens the SPH.
        IEnumerator Prepare()
        {
            Step("loading KSP", 1800);
            while (HighLogic.LoadedScene != GameScenes.MAINMENU) { KeepAlive(); yield return null; }
            report.LoadSeconds = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(5);

            Step("making the test save", 300);
            Screen.SetResolution(1280, 720, false);   // a window, for this run only; KSP's settings are not saved
            string folder = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "saves", Save);
            string marker = Path.Combine(folder, Marker);
            if (Directory.Exists(folder) && !File.Exists(marker))
                throw new Exception("saves/" + Save + " exists but was not made by the tests, so it was left alone");
            Directory.CreateDirectory(folder);
            File.WriteAllText(marker, "Made by KerbachQA, overwritten by every test run.");

            Game game = GamePersistence.CreateNewGame(Save, Game.Modes.SANDBOX,
                GameParameters.GetDefaultParameters(Game.Modes.SANDBOX, GameParameters.Preset.Normal),
                "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.SPH);
            HighLogic.CurrentGame = game;
            HighLogic.SaveFolder = Save;
            GamePersistence.UpdateScenarioModules(game);
            GamePersistence.SaveGame("persistent", Save, SaveMode.OVERWRITE);
            GameEvents.onGameNewStart.Fire();
            game.Start();
            while (HighLogic.LoadedScene != GameScenes.SPACECENTER) yield return null;
            yield return new WaitForSecondsRealtime(5);

            Step("opening the SPH", 300);
            EditorDriver.StartEditor(EditorFacility.SPH);
            while (!HighLogic.LoadedSceneIsEditor || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) yield return null;
            yield return new WaitForSecondsRealtime(3);
        }

        // A heavily modded KSP can take long to load; only a standstill of the loaded parts counts as stuck.
        int partsSeen = -1;
        void KeepAlive()
        {
            int parts = PartLoader.LoadedPartsList == null ? 0 : PartLoader.LoadedPartsList.Count;
            if (parts == partsSeen) return;
            partsSeen = parts;
            lastStep = Time.realtimeSinceStartup;
        }

        // Runs a coroutine (and those it yields) so that an exception ends that one test, not the run.
        static IEnumerator Guard(IEnumerator work, Action<Exception> failed)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(work);
            while (stack.Count > 0)
            {
                object next;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    next = stack.Peek().Current;
                }
                catch (Exception e) { failed(e); yield break; }
                if (next is IEnumerator inner && !(next is CustomYieldInstruction)) { stack.Push(inner); continue; }
                yield return next;
            }
        }
    }
}
