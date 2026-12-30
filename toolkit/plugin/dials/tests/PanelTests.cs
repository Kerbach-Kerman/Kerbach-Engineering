// Runs the real dials.cfg through Panel.cs without KSP: needle angles, corner order, reach. With a third argument it writes the moved panels as text for tests/panel_view.py.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using KerbachEngineering;

static class PanelTests
{
    class Node { public string name; public List<KeyValuePair<string, string>> values = new List<KeyValuePair<string, string>>(); public List<Node> nodes = new List<Node>();
        public string Get(string k) { return values.First(v => v.Key == k).Value; } public IEnumerable<string> All(string k) { return values.Where(v => v.Key == k).Select(v => v.Value); } }
    static Node Read(string file)
    {
        Stack<Node> on = new Stack<Node>(); on.Push(new Node()); string last = null;
        foreach (string raw in File.ReadAllLines(file))
        {
            string l = raw.Split(new[] { "//" }, StringSplitOptions.None)[0].Trim(); if (l == "") continue;
            if (l == "{") { Node n = new Node { name = last }; on.Peek().nodes.Add(n); on.Push(n); }
            else if (l == "}") on.Pop();
            else if (l.Contains("=")) { int i = l.IndexOf('='); on.Peek().values.Add(new KeyValuePair<string, string>(l.Substring(0, i).Trim(), l.Substring(i + 1).Trim())); }
            else last = l;
        }
        return on.Pop();
    }
    static int bad;
    static void Check(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("WRONG: " + what); } }

    static int Main(string[] a)
    {
        Node all = Read(a[0]); DialFaces f = new DialFaces();
        foreach (Node n in all.nodes.Where(x => x.name == "KERBACH_DIAL_FACES"))
        {
            f.texture = n.Get("texture");
            foreach (string c in n.All("colour")) f.Colour(c);
            foreach (Node q in n.nodes) f.Add(q.Get("name"), q.Get("place"), q.All("part"));
        }
        Func<string, string, string> face = (cockpit, kind) => all.nodes.First(x => x.name == "KERBACH_DIALS" && x.Get("cockpit") == "kerbachCockpit_" + cockpit).All("dial").Select(d => d.Split(',')[0]).First(d => d.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9') == kind);
        // a dial at the origin, its radius 1, as in a cockpit: right = x, up = -z, the eye on the -y side
        string place = ", 0, 0, 0, 1, 0, 0, 0, 0, -1, 1, 0, 1";
        Func<string, string, Readings, int, float> angle = (cockpit, kind, now, first) => { Panel p = new Panel(f, new[] { face(cockpit, kind) + place }); p.Move(now); Vector3 t = p.vertices[first]; return Mathf.Atan2(t.x, -t.z) * Mathf.Rad2Deg; };
        const int Needle = 32;                                                          // the first corner after the round face is the needle's tip
        Action<string, string, Readings, float> tip = (cockpit, kind, now, want) => { float got = angle(cockpit, kind, now, Needle); Check(Mathf.Abs(Mathf.DeltaAngle(got, want)) < 0.05f, cockpit + " " + kind + ": " + got + ", not " + want); };
        tip("spitfire", "airspeed", new Readings { airspeed = 250 * 0.44704f }, 180f);
        tip("spitfire", "airspeed", new Readings { airspeed = 900 }, 324f);                    // stops at the end of the scale
        tip("bf109g", "airspeed", new Readings { airspeed = 400 / 3.6f }, 162f);
        tip("camel", "airspeed", new Readings { airspeed = 80 * 0.44704f }, 0f);
        tip("spitfire", "altimeter", new Readings { altitude = 2500 * 0.3048f }, 90f);
        tip("camel", "altimeter", new Readings { altitude = 10000 * 0.3048f }, 0f);
        tip("spitfire", "climb", new Readings { climb = 0 }, -90f);
        tip("spitfire", "climb", new Readings { climb = 2000 * 0.3048f / 60f }, -15f);
        tip("bf109g", "climb", new Readings { climb = -10 }, -165f);
        tip("spitfire", "rpm", new Readings { revs = new[] { 1f } }, 30f);
        tip("spitfire", "fuel", new Readings { fuel = 0.5f }, 0f);
        tip("spitfire", "turn", new Readings { turn = 3f }, 20f);
        tip("lancaster", "airspeed", new Readings { airspeed = 200 * 0.44704f }, 162f);
        tip("f4u", "airspeed", new Readings { airspeed = 225 * 1852f / 3600f }, 162f);
        tip("a6m2", "airspeed", new Readings { airspeed = 200 * 1852f / 3600f }, 162f);
        tip("mig15", "airspeed", new Readings { airspeed = 500 / 3.6f }, 162f);
        tip("p51", "boost", new Readings { revs = new[] { 1f }, power = new[] { 1f } }, -150f + 300f * (1.42f * 29.92f - 10f) / 60f);
        tip("i16", "level", new Readings { pitch = 15 }, 75f);
        // the Lancaster's four rpm dials follow its four engines, a single dial shows the mean, the B-17's two show engines 1 and 3
        Readings four = new Readings { revs = new[] { 0f, 0.2f, 0.4f, 1f } };
        for (int i = 0; i < 4; i++) Check(four.Get("rpm", i, 4) == four.revs[i] * 3000f, "engine " + i);
        Check(Mathf.Abs(four.Get("rpm", 0, 1) - 1200f) < 0.01f && four.Get("rpm", 1, 2) == 1200f, "shared rpm dials");
        tip("spitfire", "clock", new Readings { clock = 3 * 3600 }, 90f);
        // the compass: its corner that carries N points up when flying north, and to the left when flying east
        Check(Mathf.Abs(Mathf.DeltaAngle(angle("spitfire", "compass", new Readings { heading = 90 }, Needle), -90f)) < 0.05f, "compass");
        // the horizon in a climbing right turn: more sky than ground, the higher side of the ground on the right
        Panel h = new Panel(f, new[] { face("spitfire", "horizon") + place }); h.Move(new Readings { pitch = 10, sky = new Vector2(-0.5f, 0.866f) });
        Vector3 l = h.vertices[Needle], r = h.vertices[Needle + 20]; Check(l.x < 0 && r.x > 0 && -r.z > -l.z, "horizon leans the wrong way " + l + r); Check(-(l.z + r.z) < 0, "horizon should sink in a climb");
        foreach (string q in f.all.Keys) new Panel(f, new[] { q + place }).Move(new Readings());
        foreach (float pitch in new[] { -90f, -60f, 0f, 60f, 90f }) { h.Move(new Readings { pitch = pitch, sky = Vector2.down }); Check(h.vertices.All(v => !float.IsNaN(v.x + v.y + v.z)), "NaN at pitch " + pitch); }
        foreach (Node n in all.nodes.Where(x => x.name == "KERBACH_DIALS"))
        {
            string[] dials = n.All("dial").ToArray(); Panel p = new Panel(f, dials); System.Random dice = new System.Random(1); float reach = 0;
            for (int go = 0; go < 200; go++)
            {
                double turn = dice.NextDouble() * 6.3; Func<float, float, float> any = (x, y) => x + (y - x) * (float)dice.NextDouble();
                p.Move(new Readings { airspeed = any(0, 300), altitude = any(-50, 20000), climb = any(-99, 99), heading = any(0, 360), turn = any(-20, 20), slip = any(-40, 40), fuel = any(0, 1), volts = any(0, 28), clock = any(0, 21600), pitch = any(-90, 90),
                    sky = new Vector2((float)Math.Sin(turn), (float)Math.Cos(turn)), power = new[] { any(0, 1) }, revs = new[] { any(0, 1) }, heat = new[] { any(-60, 130) }, oil = new[] { any(0, 1) } });
                for (int i = 0; i < p.triangles.Length; i += 3)
                {
                    Vector3 A = p.vertices[p.triangles[i]], B = p.vertices[p.triangles[i + 1]], C = p.vertices[p.triangles[i + 2]], N = p.normals[p.triangles[i]];
                    float facing = Vector3.Dot(Vector3.Cross(B - A, C - A), N); Check(facing > -1e-9f, n.Get("cockpit") + ": a triangle shows its back " + facing);
                }
            }
            foreach (Vector3 v in p.vertices) reach = Mathf.Max(reach, dials.Select(Panel.Split).Min(d => (v - new Vector3(Panel.Number(d[1]), Panel.Number(d[2]), Panel.Number(d[3]))).magnitude / Panel.Number(d[10])));
            Check(reach < 1.03f, n.Get("cockpit") + ": something leaves its dial, " + reach); Check(p.uv.All(u => u.x >= 0 && u.x <= 1 && u.y >= 0 && u.y <= 1), "uv");
            Console.WriteLine(n.Get("cockpit") + ": " + dials.Length + " dials, " + p.vertices.Length + " corners, " + p.triangles.Length / 3 + " triangles");
            System.Diagnostics.Stopwatch w = System.Diagnostics.Stopwatch.StartNew(); Readings some = new Readings(); for (int i = 0; i < 2000; i++) p.Move(some); Console.WriteLine("  one move of all needles: " + (w.Elapsed.TotalMilliseconds / 2000).ToString("F4") + " ms here (Mono)");
            if (a.Length < 2) continue;
            Readings fly = new Readings { airspeed = 290 * 0.44704f, altitude = 3780, climb = 9, heading = 62, turn = 3, slip = 3, fuel = 0.68f, volts = 26, oxygen = 0.9f, clock = 4 * 3600 + 1000, pitch = 8, sky = new Vector2(-0.47f, 0.88f), power = new[] { 0.7f }, revs = new[] { 0.87f }, heat = new[] { 92f }, oil = new[] { 0.6f }, fullRevs = Panel.Number(n.Get("rpm")) };
            if (f.all.Count > 0 && dials.Any(d => d.StartsWith("rpm") && f.all[d.Split(',')[0]].parts[0][3] == "2400")) { fly.airspeed = 95 * 0.44704f; fly.altitude = 1900; }
            p.Move(fly);
            using (StreamWriter o = new StreamWriter(a[1] + "/" + n.Get("cockpit") + ".txt")) { o.WriteLine(f.texture); for (int i = 0; i < p.vertices.Length; i++) o.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "v {0:F6} {1:F6} {2:F6} {3:F6} {4:F6}", p.vertices[i].x, p.vertices[i].y, p.vertices[i].z, p.uv[i].x, p.uv[i].y)); for (int i = 0; i < p.triangles.Length; i += 3) o.WriteLine("t " + p.triangles[i] + " " + p.triangles[i + 1] + " " + p.triangles[i + 2]); }
        }
        Console.WriteLine(bad == 0 ? "dials: all right" : "dials: " + bad + " wrong"); return bad == 0 ? 0 : 1;
    }
}
