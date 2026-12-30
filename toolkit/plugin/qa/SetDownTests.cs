// How craft come through being set down for a battle by BDArmory's own lowering (Vessel Mover, vessel spawner, Kerbals of Iron): parts lost, turned over, thrown about.
// Nothing here is a cure; it counts, so that a cure can be compared with today.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachQA
{
    public static class SetDownTests
    {
        class Set
        {
            public Vessel Craft;
            public List<string> Parts;
            public Vector3 Roof;                 // the craft's own direction that points up while it hangs level
            public bool Placed, Touched, Gone;
            public float Lean;
            public List<string> Lost = new List<string>();
            public float Took;
            public double TouchedAt, Hop;        // height at the first touch, and how far it rose above that later
            public float Fastest, After;         // fastest part from the first touch on, and once BDArmory had let go
        }

        // craft (several) = path from KSP's folder, only read; place = runway | slope; degrees = steepness of the slope; speed (several) = BDArmory's "Min lower speed"
        // times = how often each craft is set down at each speed; abreast = how many at once, gap metres apart
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            int times = (int)FlightTests.Number(node, "times", 10), abreast = (int)FlightTests.Number(node, "abreast", 5);
            float gap = FlightTests.Number(node, "gap", 60), degrees = FlightTests.Number(node, "degrees", 8);
            string place = node.GetValue("place") ?? "runway";
            float[] speeds = node.GetValues("speed").Select(s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture)).DefaultIfEmpty(1).ToArray();
            List<string> crafts = Crowd.Copies(node, report);
            Type settings = Crowd.Named("BDArmory.Settings.BDArmorySettings");
            object old = Reach.Static(settings, "VESSEL_MOVER_MIN_LOWER_SPEED");
            Tests.Afterwards = () => Crowd.Put(settings, "VESSEL_MOVER_MIN_LOWER_SPEED", old);
            result.Notes.Add(string.Format("the player's own settings: Min lower speed {0}, brakes {1}, SAS {2}, lower fast {3}", old,
                Reach.Static(settings, "VESSEL_MOVER_ENABLE_BRAKES"), Reach.Static(settings, "VESSEL_MOVER_ENABLE_SAS"), Reach.Static(settings, "VESSEL_MOVER_LOWER_FAST")));
            int errors = report.ErrorCount;

            yield return Scenes.Runway(crafts[0], 1);
            Vessel first = FlightGlobals.ActiveVessel;
            CelestialBody body = first.mainBody;
            double metre = 1 / (body.Radius * Math.PI / 180);
            // a line of spots, east along the runway or level across a slope
            double latitude = first.latitude, longitude = first.longitude + 200 * metre, north = 0, east = 1;
            if (place == "slope")
            {
                double fromLatitude = first.latitude, fromLongitude = first.longitude;
                if (!Slope(body, ref latitude, ref longitude, ref north, ref east, degrees, abreast, gap)) { result.Fail("test: no slope of " + degrees + " degrees within 12 km"); yield break; }
                double far = Math.Sqrt(Math.Pow(latitude - fromLatitude, 2) + Math.Pow(longitude - fromLongitude, 2)) / metre;
                result.Notes.Add(string.Format("the slope lies {0:0.0} km away, {1:0.000} north, {2:0.000} east", far / 1000, latitude, longitude));
                // there in steps, so that KSP makes the ground solid and Physics Range Extender sees no far landed craft
                int hops = (int)Math.Ceiling(far / 2000);
                for (int i = 1; i <= hops; i++)
                {
                    double t = i / (double)hops, la = fromLatitude + (latitude - fromLatitude) * t, lo = fromLongitude + (longitude - fromLongitude) * t;
                    var one = new List<Vessel>();
                    yield return Crowd.Bring(crafts[0], la, lo, Math.Max(0, body.TerrainAltitude(la, lo, true)) + 120, one, result, alive);
                    if (one.Count == 0) yield break;
                    FlightGlobals.ForceSetActiveVessel(one[0]);
                    yield return null;
                    Crowd.Clear(one);
                    yield return Crowd.Hold(one, 3, alive);
                }
            }

            foreach (string craft in crafts)
                foreach (float speed in speeds)
                {
                    Report.Result own = report.Add(result.Name + ": " + Path.GetFileNameWithoutExtension(craft) + ", " + place + ", speed " + speed);
                    float began = Time.realtimeSinceStartup;
                    Crowd.Put(settings, "VESSEL_MOVER_MIN_LOWER_SPEED", speed);
                    var all = new List<Set>();
                    int missing = 0;
                    for (int done = 0; done < times; done += abreast)
                    {
                        var fresh = new List<Vessel>();
                        for (int i = 0; i < Math.Min(abreast, times - done); i++)
                        {
                            double la = latitude + north * i * gap * metre, lo = longitude + east * i * gap * metre;
                            int before = fresh.Count;
                            // higher than what still stands there from the last time
                            yield return Crowd.Bring(craft, la, lo, Math.Max(0, body.TerrainAltitude(la, lo, true)) + 80, fresh, own, alive);
                            if (fresh.Count == before) missing++;
                        }
                        if (fresh.Count == 0) break;
                        FlightGlobals.ForceSetActiveVessel(fresh[fresh.Count / 2]);
                        yield return null;
                        Crowd.Clear(fresh);
                        yield return Crowd.Hold(fresh, 1, alive);
                        fresh.RemoveAll(v => v == null || v.state == Vessel.State.DEAD);
                        var sets = fresh.Select(v => new Set { Craft = v, Parts = v.parts.Select(p => p.partInfo.name).ToList(), Roof = Quaternion.Inverse(v.transform.rotation) * (Vector3)v.upAxis }).ToList();
                        Crowd.Lean(fresh);        // as BDArmory's spawner does: level with the ground below
                        yield return Crowd.Hold(fresh, 1, alive);
                        yield return Place(sets, alive);
                        foreach (Set s in sets) End(s);        // now, for the next five replace these
                        if (done == 0) yield return FlightTests.Screen(report, own, "setdown_" + place + "_" + speed + "_" + Path.GetFileNameWithoutExtension(craft));
                        all.AddRange(sets);
                    }
                    if (missing > 0) own.Fail("test: " + missing + " could not be made");
                    Judge(all, own);
                    own.Seconds = Time.realtimeSinceStartup - began;
                    report.Write();
                }
            Tests.LogProblems(report, errors, result);
        }

        // All at once, as Kerbals of Iron does it, and then five seconds of looking on.
        static IEnumerator Place(List<Set> sets, Action alive)
        {
            foreach (Set s in sets)
            {
                Set set = s;
                float from = Time.time;
                Crowd.Place(set.Craft, () => { set.Placed = true; set.Took = Time.time - from; });
            }
            float began = Time.time, last = began;
            while (Time.time - last < 5 && Time.time - began < 45)
            {
                alive();
                foreach (Set s in sets) if (s.Craft != null && s.Craft.state != Vessel.State.DEAD) Look(s);
                if (sets.Any(s => !s.Placed && s.Craft != null && s.Craft.state != Vessel.State.DEAD)) last = Time.time;
                yield return new WaitForFixedUpdate();
            }
        }

        static void Look(Set s)
        {
            if (!s.Touched && (s.Placed || s.Craft.LandedOrSplashed)) { s.Touched = true; s.TouchedAt = s.Craft.altitude; }
            if (!s.Touched) return;
            s.Hop = Math.Max(s.Hop, s.Craft.altitude - s.TouchedAt);
            foreach (Part p in s.Craft.parts)
            {
                if (p.rb == null) continue;
                float speed = p.rb.velocity.magnitude;
                s.Fastest = Mathf.Max(s.Fastest, speed);
                if (s.Placed) s.After = Mathf.Max(s.After, speed);
            }
        }

        static void End(Set s)
        {
            s.Gone = s.Craft == null || s.Craft.state == Vessel.State.DEAD;
            if (s.Gone) return;
            s.Lost = s.Parts.ToList();
            foreach (Part p in s.Craft.parts) s.Lost.Remove(p.partInfo.name);
            s.Lean = Vector3.Angle(s.Craft.transform.rotation * s.Roof, Crowd.Normal(s.Craft));
        }

        static void Judge(List<Set> sets, Report.Result own)
        {
            if (sets.Count == 0) { own.Fail("test: nothing was set down"); return; }
            int gone = 0, broken = 0, over = 0, late = 0;
            var lost = new List<string>();
            var leans = new List<float>();
            foreach (Set s in sets)
            {
                if (s.Gone) { gone++; continue; }
                if (s.Lost.Count > 0) { broken++; lost.AddRange(s.Lost); }
                leans.Add(s.Lean);
                if (s.Lean > 45) over++;
                if (!s.Placed || s.Took > 30) late++;
            }
            float[] fast = sets.Select(s => s.Fastest).OrderBy(x => x).ToArray(), after = sets.Select(s => s.After).OrderBy(x => x).ToArray(), took = sets.Where(s => s.Placed).Select(s => s.Took).OrderBy(x => x).ToArray();
            own.Notes.Add(string.Format("{0} set down: {1} destroyed, {2} lost parts, {3} turned over, {4} not down in 30 s", sets.Count, gone, broken, over, late));
            own.Notes.Add(string.Format("fastest part from the first touch on: middle {0:0.00}, worst {1:0.00} m/s; after BDArmory let go: middle {2:0.00}, worst {3:0.00} m/s", fast[fast.Length / 2], fast.Last(), after[after.Length / 2], after.Last()));
            own.Notes.Add(string.Format("seconds until let go: middle {0}, longest {1}; hop after the first touch at most {2:0.00} m; lean to the ground at the end at most {3:0} degrees",
                took.Length == 0 ? "none" : took[took.Length / 2].ToString("0.0"), took.Length == 0 ? "none" : took.Last().ToString("0.0"), sets.Max(s => s.Hop), leans.Count == 0 ? 0 : leans.Max()));
            if (lost.Count > 0) own.Notes.Add("lost: " + string.Join(", ", lost.GroupBy(n => n).Select(g => g.Count() + " x " + g.Key).ToArray()));
            if (gone > 0) own.Fail(gone + " of " + sets.Count + " destroyed");
            if (broken > 0) own.Fail(broken + " of " + sets.Count + " lost parts");
            if (over > 0) own.Fail(over + " of " + sets.Count + " turned over");
            if (late > 0) own.Fail(late + " of " + sets.Count + " not down in 30 s, where Kerbals of Iron gives up the battle");
        }

        // The nearest line of spots across a slope on which each is within 3 degrees of what is asked.
        static bool Slope(CelestialBody body, ref double latitude, ref double longitude, ref double north, ref double east, float degrees, int spots, float gap)
        {
            double metre = 1 / (body.Radius * Math.PI / 180), la0 = latitude, lo0 = longitude;
            for (double far = 800; far <= 12000; far += 200)
                for (int way = 0; way < 24; way++)
                {
                    double la = la0 + Math.Cos(way * Math.PI / 12) * far * metre, lo = lo0 + Math.Sin(way * Math.PI / 12) * far * metre, n, e;
                    if (Math.Abs(Steep(body, la, lo, metre, out n, out e) - degrees) > 3) continue;
                    double g = Math.Sqrt(n * n + e * e), alongN = -e / g, alongE = n / g, x, y;
                    bool fits = true;
                    for (int i = 0; i < spots && fits; i++)
                    {
                        double a = la + alongN * i * gap * metre, o = lo + alongE * i * gap * metre;
                        fits = body.TerrainAltitude(a, o, true) > 20 && Math.Abs(Steep(body, a, o, metre, out x, out y) - degrees) <= 3;
                    }
                    if (!fits) continue;
                    latitude = la; longitude = lo; north = alongN; east = alongE;
                    return true;
                }
            return false;
        }

        // degrees, measured over 30 m; near the equator, where a degree is as long to the east as to the north
        static double Steep(CelestialBody body, double la, double lo, double metre, out double north, out double east)
        {
            double d = 15 * metre;
            north = (body.TerrainAltitude(la + d, lo, true) - body.TerrainAltitude(la - d, lo, true)) / 30;
            east = (body.TerrainAltitude(la, lo + d, true) - body.TerrainAltitude(la, lo - d, true)) / 30;
            return Math.Atan(Math.Sqrt(north * north + east * east)) * 180 / Math.PI;
        }
    }

    // Many craft at once, made and set down by BDArmory. Its classes are reached by name.
    public static class Crowd
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        public static Type Named(string name)
        {
            Type t = AssemblyLoader.loadedAssemblies.Select(a => a.assembly.GetType(name)).FirstOrDefault(x => x != null);
            if (t == null) throw new Exception("no loaded plugin has the class " + name);
            return t;
        }

        public static void Put(Type of, string name, object value)
        {
            FieldInfo f = of.GetField(name, Any);
            if (f != null) { f.SetValue(null, value); return; }
            PropertyInfo p = of.GetProperty(name, Any);
            if (p == null) throw new Exception(of.Name + " has no " + name);
            p.SetValue(null, value, null);
        }

        // Copies in the report's folder; the files themselves are only read.
        public static List<string> Copies(ConfigNode node, Report report)
        {
            var files = new List<string>();
            foreach (string craft in node.GetValues("craft"))
            {
                string to = Path.Combine(report.Folder, Path.GetFileName(craft));
                File.Copy(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), craft), to, true);
                files.Add(to);
            }
            if (files.Count == 0) throw new Exception("the test names no craft");
            return files;
        }

        // Makes one more craft in the air, level and heading north, and holds it and those before it until physics has hold of it.
        public static IEnumerator Bring(string file, double latitude, double longitude, double height, List<Vessel> into, Report.Result result, Action alive)
        {
            MethodInfo spawn = Named("BDArmory.VesselSpawning.VesselSpawner").GetMethod("SpawnVesselFromCraftFile");
            var made = spawn.Invoke(null, new object[] { file, new Vector3d(latitude, longitude, height), 0f, 0f, 0f, null, null }) as Vessel;
            if (made == null) { result.Fail("test: BDArmory could not make " + Path.GetFileName(file)); yield break; }
            made.Landed = false;
            CelestialBody body = made.mainBody;
            var places = into.Where(v => v != null).ToDictionary(v => v, v => Where(v));
            for (float from = Time.time; made != null && (!made.loaded || made.packed || made.parts.Count == 0);)
            {
                alive();
                if (Time.time - from > 30) { result.Fail("test: " + Path.GetFileName(file) + " was not ready after 30 s"); made.Die(); yield break; }
                foreach (var p in places) Pin(p.Key, p.Value);
                yield return new WaitForFixedUpdate();
            }
            if (made == null) { result.Fail("test: " + Path.GetFileName(file) + " vanished while it was made"); yield break; }
            made.SetPosition(body.GetWorldSurfacePosition(latitude, longitude, height));
            into.Add(made);
        }

        static Vector3d Where(Vessel v) { return (Vector3d)v.vesselTransform.position - v.mainBody.position; }

        static void Pin(Vessel v, Vector3d place)
        {
            if (v == null || v.state == Vessel.State.DEAD || !v.loaded || v.packed) return;
            v.IgnoreGForces(5);
            v.SetPosition(v.mainBody.position + place);
            Aloft.Go(v, Vector3d.zero);
            foreach (Part p in v.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }

        // Hangs them where they are; the ground below becomes solid in the meantime.
        public static IEnumerator Hold(List<Vessel> craft, float seconds, Action alive)
        {
            var places = craft.Where(v => v != null).ToDictionary(v => v, v => Where(v));
            for (float from = Time.time; Time.time - from < seconds;)
            {
                alive();
                foreach (var p in places) Pin(p.Key, p.Value);
                yield return new WaitForFixedUpdate();
            }
        }

        // Everything goes but these; one of them must have the view.
        public static void Clear(List<Vessel> keep)
        {
            foreach (Vessel v in FlightGlobals.Vessels.ToList())
                if (v != null && v.loaded && v != FlightGlobals.ActiveVessel && !keep.Contains(v)) v.Die();
        }

        // which way the ground below really points
        public static Vector3 Normal(Vessel v)
        {
            RaycastHit hit;
            Vector3 up = v.upAxis;
            return Physics.Raycast(v.transform.position + up * 50, -up, out hit, 1000, 1 << 15) ? hit.normal : up;
        }

        public static void Lean(List<Vessel> craft)
        {
            foreach (Vessel v in craft) if (v != null) v.SetRotation(Quaternion.FromToRotation(v.upAxis, Normal(v)) * v.transform.rotation);
        }

        // BDArmory's own way, as its spawner and Kerbals of Iron call it: SAS and brakes off, then the Vessel Mover's lowering.
        public static void Place(Vessel v, Action done)
        {
            Type settings = Named("BDArmory.Settings.BDArmorySettings");
            var mover = (MonoBehaviour)Reach.Static(Named("BDArmory.VesselSpawning.VesselMover"), "Instance");
            if ((bool)Reach.Static(settings, "VESSEL_MOVER_ENABLE_SAS")) v.ActionGroups.SetGroup(KSPActionGroup.SAS, false);
            if ((bool)Reach.Static(settings, "VESSEL_MOVER_ENABLE_BRAKES")) v.ActionGroups.SetGroup(KSPActionGroup.Brakes, false);
            mover.StartCoroutine(Then((IEnumerator)Reach.Call(mover, "PlaceVessel", v, true), done));
        }

        static IEnumerator Then(IEnumerator work, Action done) { yield return work; done(); }
    }
}
