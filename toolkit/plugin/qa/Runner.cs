// Automatic tests inside KSP. Does nothing at all unless KSP was started with -kerbachqa (see Run QA test.bat).
// Never part of the released mod: it lives in GameData/KerbachQA.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KerbachQA
{
    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class Runner : MonoBehaviour
    {
        public const string Argument = "-kerbachqa";

        Report report;
        float lastStep;       // when the run last made progress
        float stepLimit = 1800;
        bool closing;

        static bool IsArgument(string a) { return a.Equals(Argument, StringComparison.OrdinalIgnoreCase) || a.StartsWith(Argument + "=", StringComparison.OrdinalIgnoreCase); }

        void Start()
        {
            if (!Environment.GetCommandLineArgs().Any(IsArgument))
            {
                Destroy(gameObject);
                return;
            }
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true;
            string home = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "KerbachQA");
            // -kerbachqa=run2.cfg takes that list instead of run.cfg, and leaves the pictures of the run before it alone
            string asked = Environment.GetCommandLineArgs().First(IsArgument), list = asked.Length > Argument.Length ? Path.GetFileName(asked.Substring(Argument.Length + 1)) : "run.cfg";
            if (list == "run.cfg") CleanUp(Path.Combine(home, "reports"));
            report = new Report(Path.Combine(home, "reports", DateTime.Now.ToString("yyyy-MM-dd_HHmmss")));
            Application.logMessageReceived += report.OnLog;
            Step("start", 1800);
            StartCoroutine(Run(Path.Combine(home, list)));
        }

        // Only the newest run keeps its pictures and craft; of older ones report.json stays (a few hundred KB at most).
        // Also removes the thumbnails KSP makes of the test craft. Touches nothing but folders named like a run.
        static void CleanUp(string reports)
        {
            if (!Directory.Exists(reports)) return;
            string thumbs = Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "Ships", "@thumbs");
            foreach (string folder in Directory.GetDirectories(reports))
            {
                string run = Path.GetFileName(folder);
                if (!Regex.IsMatch(run, @"^\d{4}-\d\d-\d\d_\d{6}$")) continue;
                Delete(folder, thumbs, true);
            }
        }

        static void Delete(string folder, string thumbs, bool pictures)
        {
            string run = Path.GetFileName(folder);
            try
            {
                foreach (string file in Directory.GetFiles(folder))
                    if (pictures && file.EndsWith(".jpg") || file.EndsWith(".craft") || file.EndsWith(".loadmeta")) File.Delete(file);
                string made = Path.Combine(thumbs, run);
                if (Directory.Exists(made)) Directory.Delete(made, true);
            }
            catch (Exception e) { Debug.LogWarning("[KerbachQA] could not clean up " + run + ": " + e.Message); }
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
            // the pictures stay until someone has looked at them; the next run deletes those
            Delete(report.Folder, Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "Ships", "@thumbs"), false);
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
                try { Tests.Afterwards(); } catch (Exception e) { result.Fail("test: the settings were not put back: " + e.Message); }
                Tests.Afterwards = () => { };
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
            if (report.Results.Count == 0) report.Add("run.cfg").Fail("no TEST in " + configFile);
            Close("finished");
        }

        // Waits for the main menu. Each test then opens the scene it needs (Scenes.cs).
        IEnumerator Prepare()
        {
            Step("loading KSP", 1800);
            while (HighLogic.LoadedScene != GameScenes.MAINMENU) { KeepAlive(); yield return null; }
            report.LoadSeconds = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(5);

            Screen.SetResolution(1280, 720, false);   // a window, for this run only; KSP's settings are not saved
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
