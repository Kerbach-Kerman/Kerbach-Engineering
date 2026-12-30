// The report: report.json, written again after every step so that a crash still leaves what was found.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace KerbachQA
{
    public class Report
    {
        public class Result
        {
            public string Name;
            public float Seconds;
            public readonly List<string> Problems = new List<string>();
            public readonly List<string> Notes = new List<string>();
            public readonly List<string> Pictures = new List<string>();
            public void Fail(string why) { Problems.Add(why); }
        }

        public readonly string Folder;
        public readonly List<Result> Results = new List<Result>();
        public string State = "running", Phase = "";
        public float LoadSeconds;
        readonly string started = DateTime.Now.ToString("s");
        readonly Dictionary<string, int> log = new Dictionary<string, int>();   // error text -> how often
        readonly List<string> order = new List<string>();

        public Report(string folder)
        {
            Folder = folder;
            Directory.CreateDirectory(folder);
        }

        public Result Add(string name)
        {
            var r = new Result { Name = name };
            Results.Add(r);
            return r;
        }

        // How many log errors so far; a test compares before and after.
        public int ErrorCount { get; private set; }
        public IEnumerable<string> ErrorsSince(int count) { return recent.Skip(count); }
        readonly List<string> recent = new List<string>();

        // What the mod's crew figures wrote to the log.
        public readonly List<string> CrewLines = new List<string>();

        // What the cockpit dials wrote to the log.
        public readonly List<string> DialLines = new List<string>();

        public void OnLog(string message, string trace, LogType type)
        {
            if (message.StartsWith("[KerbachCrew]")) CrewLines.Add(message);
            if (message.StartsWith("[KerbachDials]") && type == LogType.Log) DialLines.Add(message);
            // the runner's own name is on the stack of everything it sets off, so it does not count
            bool ours = (message + (trace ?? "")).Replace("KerbachQA", "").IndexOf("kerbach", StringComparison.OrdinalIgnoreCase) >= 0;
            bool bad = type == LogType.Exception || type == LogType.Error || type == LogType.Assert;
            if (!bad && !(ours && type == LogType.Warning)) return;
            string text = "[" + type + (ours ? ", ours] " : "] ") + message;
            if (type == LogType.Exception && !string.IsNullOrEmpty(trace)) text += " | " + trace.Trim().Split('\n')[0];
            if (recent.Count < 20000) { recent.Add(text); ErrorCount = recent.Count; }
            if (log.ContainsKey(text)) log[text]++;
            else if (log.Count < 1000) { log[text] = 1; order.Add(text); }
        }

        public void Write()
        {
            var s = new StringBuilder("{\n");
            s.Append(" \"state\": ").Append(Q(State)).Append(",\n \"phase\": ").Append(Q(Phase));
            s.Append(",\n \"started\": ").Append(Q(started)).Append(",\n \"written\": ").Append(Q(DateTime.Now.ToString("s")));
            s.Append(",\n \"loadSeconds\": ").Append(LoadSeconds.ToString("0", CultureInfo.InvariantCulture));
            s.Append(",\n \"passed\": ").Append(Results.Count(r => r.Problems.Count == 0));
            s.Append(",\n \"failed\": ").Append(Results.Count(r => r.Problems.Count > 0));
            s.Append(",\n \"results\": [");
            s.Append(string.Join(",", Results.Select(r =>
                "\n  {\"name\": " + Q(r.Name) + ", \"ok\": " + (r.Problems.Count == 0 ? "true" : "false") +
                ", \"seconds\": " + r.Seconds.ToString("0.0", CultureInfo.InvariantCulture) +
                ", \"problems\": " + L(r.Problems) + ", \"notes\": " + L(r.Notes) + ", \"pictures\": " + L(r.Pictures) + "}").ToArray()));
            s.Append("\n ],\n \"log\": [");
            // our own errors first
            s.Append(string.Join(",", order.OrderBy(t => t.Contains(", ours]") ? 0 : 1)
                .Select(t => "\n  {\"times\": " + log[t] + ", \"text\": " + Q(t) + "}").ToArray()));
            s.Append("\n ]\n}\n");
            File.WriteAllText(Path.Combine(Folder, "report.json"), s.ToString());
        }

        static string L(List<string> items) { return "[" + string.Join(", ", items.Select(Q).ToArray()) + "]"; }

        static string Q(string text)
        {
            var s = new StringBuilder("\"");
            foreach (char c in text ?? "")
                if (c == '"' || c == '\\') s.Append('\\').Append(c);
                else if (c < ' ' || c > '~') s.Append("\\u").Append(((int)c).ToString("x4"));
                else s.Append(c);
            return s.Append('"').ToString();
        }
    }
}
