// Checks ReadyShapes.cs outside KSP with the list that ships: ReadyTests ready_shapes.cfg
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KerbachEngineering;
using KerbachEngineering.Shapes;
using UnityEngine;

static class ReadyTests
{
    static int failed;
    static void Check(bool ok, string what) { if (!ok) { failed++; Console.WriteLine("FAILED: " + what); } }

    static int Main(string[] args)
    {
        var all = new List<ReadyShape>();
        foreach (string block in File.ReadAllText(args[0]).Split(new[] { "KERBACH_READY_SHAPE" }, StringSplitOptions.None).Skip(1))
        {
            var values = block.Split('\n').Where(l => l.Contains(" = ")).Select(l => new KeyValuePair<string, string>(l.Substring(0, l.IndexOf(" = ")).Trim(), l.Substring(l.IndexOf(" = ") + 3).Trim())).ToList();
            ReadyShape shape = ReadyShape.Read(n => values.Where(v => v.Key == n).Select(v => v.Value).FirstOrDefault(), values.Where(v => v.Key == "station").Select(v => v.Value).ToArray());
            Check(shape != null, "readable: " + block.Substring(0, Math.Min(60, block.Length)));
            if (shape != null) all.Add(shape);
        }
        Check(all.Count > 0 && all.Select(s => s.title).Distinct().Count() == all.Count, "titles differ");
        foreach (ReadyShape shape in all)
        {
            int count = shape.isWing ? shape.ribs.Count : shape.stations.Count;
            Check(count <= 10, shape.title + ": more than 8 cuts");
            Check(shape.entry.era >= 0 && shape.entry.countries.Count > 0, shape.title + ": no era or country");
            List<float> at = shape.isWing ? shape.ribs.ConvertAll(r => r.at) : shape.stations.ConvertAll(s => s.at);
            Check(at[0] == 0 && at[count - 1] == 1, shape.title + ": doesn't run from 0 to 1");
            // more room between cuts than Tidy in the modules asks for, or it would move them
            float room = shape.isWing ? Math.Min(Math.Max(.01f, .03f / shape.size), .5f / count) : Math.Min(.02f, .5f / count);
            for (int i = 1; i < count; i++) Check(at[i] - at[i - 1] >= room - 1e-4f, shape.title + ": cuts " + i + " and " + (i + 1) + " too close, " + (at[i] - at[i - 1]) + " of " + room);
            float area;
            if (shape.isWing) area = new WingShape { span = shape.size, smooth = shape.smooth, roundTip = shape.roundTip, stations = shape.ribs.ConvertAll(r => r.Clone()) }.Ready().Build().area;
            else area = new SectionSize { length = shape.size, smooth = shape.smooth, wall = shape.wall, stations = shape.stations.ConvertAll(s => s.Clone()) }.Build().skinArea;
            Check(area > .1f && area < 200, shape.title + ": area " + area);
            float[] picture = shape.Paint(300, 104); float full = picture.Average();
            Check(full > .02f && full < .95f && picture.All(p => p >= 0 && p <= 1), shape.title + ": picture " + full);
            Console.WriteLine(shape.title + ": " + shape.figures + ", area " + area.ToString("0.0") + " m2, " + shape.Origin);
            Check(shape.Has(shape.title.ToUpperInvariant()) && shape.Has("") && !shape.Has("zeppelin"), shape.title + ": search");
        }
        Func<string, int> found = text => all.Count(s => s.Has(text));
        Check(found("lancaster wing") == 1 && found("wing lanc") == 1 && found("spit") == 5 && found("bomber nacelle") == 2 && found("britain fin") == 3, "search finds what it should");
        Console.WriteLine(failed == 0 ? "all ready-made shape checks passed" : failed + " ready-made shape checks failed");
        return failed == 0 ? 0 : 1;
    }
}
