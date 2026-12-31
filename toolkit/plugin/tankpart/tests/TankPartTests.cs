// Outside KSP: putting a tank together in a saved craft, finding the plate that was hit, the five presets on their tracks, the shells' figures, and BDArmory's methods that are wrapped.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using KerbachEngineering;
using KerbachEngineering.Design;
using UnityEngine;

static class TankPartTests
{
    static int failed;
    static void Check(string what, bool ok, string found = "") { Console.WriteLine((ok ? "ok    " : "WRONG ") + what + (found == "" ? "" : ": " + found)); if (!ok) failed++; }

    // ---- a block on two tracks, driven at KSP's 50 steps a second on ground tilted by "slope"
    class Block
    {
        const float Dt = .02f, G = 9.81f; public Vector3 at, speed, spin, x = new Vector3(1, 0, 0), y = new Vector3(0, 1, 0), z = new Vector3(0, 0, 1);
        readonly TrackDrive drive; readonly TrackDrive.Wheel[][] w; readonly Vector3[,] spot; readonly Vector3 pull; readonly float mass, side, rest, sink = .1f, L; readonly float[] place;
        public Block(TankDesign d, float slope)
        {
            TankFigures r = d.Run(); TrackModel m = TankBuilder.Track(d, 1); HullModel h = TankBuilder.Hull(d); mass = (float)r.t; side = h.trackRight.x + (float)d.tw / 200; rest = m.rest; place = m.wheels.Select(v => v.y).ToArray(); L = (float)d.len;
            drive = new TrackDrive { maxSpeed = (float)r.top / 3.6f, sink = sink, pull = Mathf.Sin((float)r.climb * Mathf.Deg2Rad) + .05f, kilowatts = (float)(d.hp * .7457 * TankDesign.Of(TankDesign.Boxes, d.box)[0]) };
            w = Enumerable.Range(0, 2).Select(q => place.Select(i => new TrackDrive.Wheel()).ToArray()).ToArray(); spot = new Vector3[2, place.Length]; float a = slope * Mathf.Deg2Rad; pull = new Vector3(0, -Mathf.Cos(a), -Mathf.Sin(a)) * G; at = new Vector3(0, rest, 0);
        }
        public float Rest { get { return rest; } }
        public void Step(float throttle, float steer, bool brake)
        {
            Vector3 force = pull * mass, torque = Vector3.zero, com = at + y * .3f;
            for (int s = 0; s < 2; s++)
            {
                float q = s == 0 ? -side : side;
                for (int i = 0; i < place.Length; i++)
                {
                    TrackDrive.Wheel k = w[s][i]; Vector3 hub = at + x * q + z * place[i]; float far = hub.y / y.y; k.grounded = far < rest + sink; if (!k.grounded) { k.held = false; k.squeeze = 0; continue; }
                    Vector3 p = hub - y * far; k.squeeze = rest + sink - far; k.normal = new Vector3(0, 1, 0); k.speed = speed + Vector3.Cross(spin, p - com); if (!k.held) spot[s, i] = p; k.off = p - spot[s, i];
                }
                drive.Work(w[s], 2 * place.Length, mass, G, Dt, z, y, q, Vector3.Dot(speed, z), throttle, steer, brake);
                for (int i = 0; i < place.Length; i++) if (w[s][i].load > 0) { Vector3 p = at + x * q + z * place[i] - y * (rest + sink - w[s][i].squeeze); force += w[s][i].force; torque += Vector3.Cross(p - com, w[s][i].force); }
            }
            speed += force / mass * Dt; float W = side * 2.4f, H = 1.6f; Vector3 t = new Vector3(Vector3.Dot(torque, x) / (mass * (L * L + H * H) / 12), Vector3.Dot(torque, y) / (mass * (L * L + W * W) / 12), Vector3.Dot(torque, z) / (mass * (W * W + H * H) / 12));
            spin += (x * t.x + y * t.y + z * t.z) * Dt; at += (speed + Vector3.Cross(spin, at - com)) * Dt;
            x += Vector3.Cross(spin, x) * Dt; y += Vector3.Cross(spin, y) * Dt; z += Vector3.Cross(spin, z) * Dt; z = z.normalized; x = Vector3.Cross(y, z).normalized; y = Vector3.Cross(z, x);
        }
        public void For(float seconds, float throttle, float steer, bool brake) { for (float t = 0; t < seconds; t += Dt) Step(throttle, steer, brake); }
        public float Kmh { get { return Vector3.Dot(speed, z) * 3.6f; } }
    }

    static void Drive(TankPreset p)
    {
        TankDesign d = TankDesign.Parse(p.design); TankFigures r = d.Run(); float top = (float)r.top;
        // in the part's axes: nose +y, roof -z. The belt lies along the hull and on the ground, and the collision shape reaches nearly as low
        TrackModel k = TankBuilder.Track(d, 1); float along = k.belts[0].vertices.Max(v => v.y) - k.belts[0].vertices.Min(v => v.y), low = k.belts[0].vertices.Max(v => v.z), shape = k.solid.Max(v => v.z);
        Check(p.name + " belt", along > .8f * d.len && along < 1.1f * d.len && Mathf.Abs(low - k.rest) < .05f, along.ToString("0.00") + " m long, down to " + low.ToString("0.00") + ", ground at " + k.rest.ToString("0.00"));
        Check(p.name + " track's collision shape", shape < k.rest - .05f && shape > k.rest - .25f, "down to " + shape.ToString("0.00") + ", " + k.solid.Length + " corners");
        var b = new Block(d, 0); b.For(4, 0, 0, true); Vector3 at = b.at; float lean = Mathf.Asin(b.z.y) * Mathf.Rad2Deg; b.For(8, 0, 0, true); Check(p.name + " stands", (b.at - at).magnitude < .01f && Mathf.Abs(b.at.y - b.Rest) < .04f && Mathf.Abs(lean) < 2, (b.at.y - b.Rest).ToString("0.000") + " m off, leans " + lean.ToString("0.0"));
        b.For(20, 1, 0, false); float after = b.Kmh; b.For(70, 1, 0, false); Check(p.name + " drives", b.Kmh > top * .9f && b.Kmh < top * 1.12f, b.Kmh.ToString("0") + " km/h, the window says " + top.ToString("0") + "; " + after.ToString("0") + " after 20 s");
        float from = b.at.z; for (int i = 0; i < 1000 && b.Kmh > .5f; i++) b.Step(0, 0, true); Check(p.name + " stops", b.Kmh < 1 && b.at.z - from < 40, (b.at.z - from).ToString("0.0") + " m");
        b.For(15, -1, 0, false); Check(p.name + " backs up", -b.Kmh < top * .35f + 5 && -b.Kmh > 4, (-b.Kmh).ToString("0") + " km/h");
        b = new Block(d, 0); b.For(3, 0, 0, false); Vector3 z = b.z; b.For(2, 0, 1, false); float turned = Mathf.Atan2(b.z.x, b.z.z) * Mathf.Rad2Deg; Check(p.name + " turns left on the spot", turned < -20 && turned > -90, turned.ToString("0") + " degrees in 2 s");
        b = new Block(d, 0); b.For(3, 0, 0, true); b.For(4, 1, 0, true); Check(p.name + " sets off with the brake on", b.Kmh > 3, b.Kmh.ToString("0") + " km/h");
        b = new Block(d, (float)r.climb - 3); b.For(4, 0, 0, true); from = b.at.z; b.For(20, 1, 0, false); Check(p.name + " climbs", b.at.z > from + 5, (b.at.z - from).ToString("0") + " m up a slope of " + (r.climb - 3).ToString("0") + " degrees in 20 s");
    }

    static void Plates(TankPreset p)
    {
        TankDesign d = TankDesign.Parse(p.design); int wrong = 0, all = 0; string which = ""; TurretModelT t = TankBuilder.Turret(d); HullModel h = TankBuilder.Hull(d);
        foreach (var set in new[] { h.plates, t.plates }) for (int i = 0; i < set.Count; i++) if (set[i].area > .02f) { all++; int found = PlateSet.Find(set, set[i].n, set[i].mid); if (set[found].tag != set[i].tag) { wrong++; which += " " + set[i].tag + ">" + set[found].tag; } }
        Check(p.name + " plates", wrong == 0, all + " plates" + which + ", areas " + string.Join(" ", h.plates.Concat(t.plates).GroupBy(q => q.tag).Select(g => g.Key + " " + g.Sum(q => q.area).ToString("0.0")).ToArray()));
        foreach (var set in new[] { h.plates, t.plates }) { string e = ""; try { e = new PlateSet(null, null, null, set, d, "").ToString(); } catch (Exception x) { e = "WRONG " + x.Message; } Check(p.name + " thickness", !e.StartsWith("WRONG"), string.Join(" ", e.Split(',').Zip(set, (a, q) => q.tag + ":" + a).Distinct().ToArray())); }
        float nose = h.skin.vertices.Max(v => v.y), tail = h.skin.vertices.Min(v => v.y); Check(p.name + " lies along +y", Mathf.Abs(nose - tail - (float)d.len) < .8f && Vector3.Dot(h.turret, new Vector3(0, 0, -1)) > 0, (nose - tail).ToString("0.00") + " m, ring at " + h.turret + ", tracks " + h.trackLeft + h.trackRight);
    }

    // one wheel on a bump, the next over a hole: the belt under each goes along, the ends and the upper run stay, and nothing reaches the hull
    static void Follows(TankPreset p)
    {
        TankDesign d = TankDesign.Parse(p.design); TrackModel m = TankBuilder.Track(d, 1); var f = new TrackFlex(m); int n = m.wheels.Count; Check(p.name + " flat ground", f.BeltShape(0) == null && f.ArmShape() == null);
        var up = new float[n]; int a = n / 2; up[a] = f.Most; up[a - 1] = -.1f; f.Set(up); Vector3[] belt = f.BeltShape(0), arms = f.ArmShape(); List<Vector3> rest = m.belts[0].vertices; float under = 0, hole = 0, ends = 0, top = float.MaxValue, was = rest.Min(v => v.z);
        for (int i = 0; i < belt.Length; i++)
        {
            float moved = rest[i].z - belt[i].z; if (rest[i].z > m.wheels[a].z && Mathf.Abs(rest[i].y - m.wheels[a].y) < .03f) under = Mathf.Max(under, moved); if (rest[i].z > m.wheels[a].z && Mathf.Abs(rest[i].y - m.wheels[a - 1].y) < .03f) hole = Mathf.Min(hole, moved);
            if (rest[i].y > Mathf.Max(m.drive.y, m.idler.y) || rest[i].y < Mathf.Min(m.drive.y, m.idler.y)) ends = Mathf.Max(ends, Mathf.Abs(moved)); top = Mathf.Min(top, belt[i].z);
        }
        float arm = 0; for (int i = 0; i < arms.Length; i++) if (m.armWheel[i] == a) arm = Mathf.Max(arm, m.arms.vertices[i].z - arms[i].z);
        Check(p.name + " belt follows the wheels", under > f.Most * .95f && hole < -.095f && ends == 0 && Mathf.Abs(arm - f.Most) < .002f && f.Most > .06f, "a wheel rises up to " + f.Most.ToString("0.00") + " m, belt under it " + under.ToString("0.00") + ", over a hole " + hole.ToString("0.00") + ", arm " + arm.ToString("0.00"));
        Check(p.name + " upper run stays under the hull", was - top < .035f, (was - top).ToString("0.000") + " m higher"); Check(p.name + " drawn once", f.BeltShape(0) == null); f.Set(new float[n]); belt = f.BeltShape(0); Check(p.name + " goes back", belt.Select((v, i) => (v - rest[i]).magnitude).Max() < 1e-5f);
    }

    // what is said after a hit, with the two tanks of the playtest of 2026-12-31: each side of the one is pierced, no side of the other
    static void Hits()
    {
        Check("BDArmory's penetration", TankPlatesPatch.Sum != null); string s = HitReport.Text("Upper sides", 161, 30, 101, false); Check("held", s == "Upper sides, 161 mm hit at 30°, counts as 186 mm: held, shell pierces 101 mm", s);
        s = HitReport.Text("Rear", 40, 3, 218, false); Check("pierced", s == "Rear, 40 mm: pierced, shell pierces 218 mm", s); s = HitReport.Text("Front", 45, 20, -1, false); Check("shaped charge", !s.Contains("shell"), s);
    }

    static ConfigNode Node(string name, params string[] values) { var n = new ConfigNode(name); for (int i = 0; i < values.Length; i += 2) n.AddValue(values[i], values[i + 1]); return n; }

    static void Assembly()
    {
        var craft = new ConfigNode(); ConfigNode hull = Node("PART", "part", "kerbachTankDesign.hull_42", "persistentId", "7", "pos", "0,2,1", "attPos", "0,0,0", "attPos0", "0,2,1", "rot", "0.70710678,0,0,0.70710678", "attRot", "0,0,0,1", "attRot0", "0.7,0,0,0.7", "mir", "1,1,1",
            "link", "gun_9", "attN", "turret,Null_0_0|0|-0.7_0|0|-1_0|0|-0.7_0|0|-1", "attN", "trackL,Null_0_-0.9|0|0.3_-1|0|0_-0.9|0|0.3_-1|0|0", "attN", "trackR,Null_0_0.9|0|0.3_1|0|0_0.9|0|0.3_1|0|0"); hull.AddNode(Node("MODULE", "name", "KerbachTankHull")); hull.AddNode(Node("RESOURCE", "name", "LiquidFuel")); craft.AddNode(hull); craft.AddNode(Node("PART", "part", "gun_9"));
        var pieces = new List<NewPiece> { new NewPiece { part = "kerbachTankDesign.turret", module = "KerbachTankTurret", hullNode = "turret", node = "bottom", at = new Vector3(0, .5f, -.7f), nodeWay = new Vector3(0, 0, 1), id = 100, persistent = 5 }, new NewPiece { part = "kerbachTankDesign.track", module = "KerbachTankTrack", hullNode = "trackL", node = "side", at = new Vector3(-1.1f, 0, .3f), nodeAt = new Vector3(.2f, 0, 0), nodeWay = new Vector3(1, 0, 0), id = 101, persistent = 6 } };
        pieces[0].values["design"] = "len:5"; string no = TankAssembly.Add(craft, 0, pieces); ConfigNode[] parts = craft.GetNodes("PART"); ConfigNode t = parts[2];
        Check("assembly", no == null && parts.Length == 4 && hull.GetValues("link").SequenceEqual(new[] { "gun_9", "kerbachTankDesign.turret_100", "kerbachTankDesign.track_101" }), no ?? "");
        Check("hull's joint", hull.GetValues("attN")[0] == "turret,kerbachTankDesign.turret_100_0|0|-0.7_0|0|-1_0|0|-0.7_0|0|-1" && hull.GetValues("attN")[2].StartsWith("trackR,Null_0"), hull.GetValues("attN")[0]);
        Check("turret's node", t.GetValue("attN") == "bottom,kerbachTankDesign.hull_42_0|0|0_0|0|1_0|0|0_0|0|1" && !t.HasValue("link") && t.GetNodes("MODULE").Length == 1 && t.GetNode("MODULE").GetValue("design") == "len:5" && !t.HasNode("RESOURCE") && t.GetValue("persistentId") == "5" && t.GetValue("attPos0") == "0,0.5,-0.7", t.GetValue("attN"));
        // in the spaceplane hangar the nose (+y) lies along +z and the roof (-z) looks up
        float[] n = t.GetValue("pos").Split(',').Select(w => float.Parse(w, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); Check("turret on the roof", Mathf.Abs(n[1] - 2.7f) < .001f && Mathf.Abs(n[2] - 1.5f) < .001f, t.GetValue("pos"));
        Check("no second turret", TankAssembly.Add(craft, 0, pieces.Take(1).ToList()) != null && craft.GetNodes("PART").Length == 4);
    }

    static void Shells()
    {
        foreach (TankPreset p in TankPreset.All) foreach (Shell s in TankDesign.Parse(p.design).Carried)
        {
            TankDesign d = TankDesign.Parse(p.design); float steel = TankShells.Steel((float)d.cal, (float)s.speed, (float)s.shot), f = (float)s.pen / steel; Check(p.name + " " + s.kind, f > .05f && f < 6, string.Format("{0:0} m/s, {1:0.0} kg, {2:0} mm, factor {3:0.00}", s.speed, s.shot, s.pen, f));
        }
    }

    static int Main(string[] args)
    {
        if (args.Length > 0) return Wrap(int.Parse(args[0]));
        foreach (var t in TankPlatesPatch.Targets()) foreach (ParameterInfo p in typeof(TankPlatesPatch).GetMethod(t.Value, BindingFlags.NonPublic | BindingFlags.Static).GetParameters().Where(p => !p.Name.StartsWith("__")))
        { ParameterInfo at = t.Key.GetParameters().FirstOrDefault(q => q.Name == p.Name); Check(t.Key.DeclaringType.Name + "." + t.Key.Name + " " + p.Name, at != null && p.ParameterType.IsAssignableFrom(at.ParameterType)); }
        Assembly(); Shells(); Hits(); foreach (TankPreset p in TankPreset.All) { Plates(p); Follows(p); Drive(p); }
        Console.WriteLine(failed == 0 ? "all checks passed" : failed + " FAILED"); return failed;
    }

    // Harmony builds its wrapper, and then Unity is missing here: getting that far is a pass. One method for each start, ended at once, because Unity's objects can't be cleaned up here.
    static int Wrap(int which)
    {
        var t = TankPlatesPatch.Targets().ElementAt(which); string end = "wrapped";
        try { TankPlatesPatch.Wrap(new Harmony("test"), t.Key, t.Value); } catch (Exception e) { end = e.ToString().Split('\n')[0]; if (end.Contains("type initializer") || end.Contains("ECall")) end = "wrapped as far as it goes without Unity"; }
        Console.WriteLine((end.StartsWith("wrapped") ? "ok    " : "WRONG ") + t.Key.Name + ": " + end); Console.Out.Flush(); System.Diagnostics.Process.GetCurrentProcess().Kill(); return 0;
    }
}
