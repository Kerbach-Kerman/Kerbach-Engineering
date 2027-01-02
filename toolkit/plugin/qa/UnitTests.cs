// The two unit tabs of KerbachFlight.dll: the navball's speed in m/s, km/h, mph or knots, and the altimeter in metres or feet. Read as the player sees them, at the end of a frame.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using KSP.UI.Screens;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace KerbachQA
{
    public static class UnitTests
    {
        static Type Speeds { get { return WindowTests.Find("SpeedUnits"); } }
        static Type Heights { get { return WindowTests.Find("AltitudeUnits"); } }

        internal static void Choose(Type of, string value)
        {
            Type kind = of.GetProperty("Current").PropertyType;
            of.GetProperty("Current").SetValue(null, Enum.Parse(kind, value), null);
        }

        // on = cockpit; heights = metres above the runway, rising; the last may be in space
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            string speed = Reach.Static(Speeds, "Current").ToString(), height = Reach.Static(Heights, "Current").ToString();
            // the player's own choice is kept in a file: put it back whatever happens
            Tests.Afterwards = () => { Choose(Speeds, speed); Choose(Heights, height); };
            AvailablePart cockpit = PartLoader.getPartInfoByName(node.GetValue("on").Replace('_', '.'));
            string file = Path.Combine(report.Folder, "units.craft");
            Tests.OnePartCraft(cockpit, Quaternion.Euler(90, 0, 0)).Save(file);
            yield return Scenes.Runway(file, 1);
            Vessel vessel = FlightGlobals.ActiveVessel;
            foreach (Part p in vessel.parts) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(3);

            Report.Result high = report.Add("altimeter in metres and feet"), fast = report.Add("navball in m/s, km/h, mph and knots");
            int errors = report.ErrorCount;
            AltitudeTumbler altimeter = AltitudeTumbler.Instance;
            KSP.UI.Screens.Tumbler drums = altimeter.tumbler;
            Choose(Heights, "Feet");
            yield return null; yield return new WaitForEndOfFrame();
            if (drums == null) drums = Reach.Get(UnityEngine.Object.FindObjectOfType(WindowTests.Find("AltitudeSwitch")), "drums") as KSP.UI.Screens.Tumbler;
            if (drums == null) { high.Fail("the altimeter's drums were not found"); yield break; }
            if (Tab("KerbachAltitudeUnit", altimeter.altitudeModeBtn.transform.parent) == null) high.Fail("no tab under the altimeter");
            altimeter.SetModeTumbler(AltimeterDisplayState.ASL);
            yield return Height(drums, vessel, "feet on the runway", false, high);
            yield return Still(drums, high);
            yield return WindowTests.Shoot(report, high, "units_feet", report.ErrorCount);
            Choose(Heights, "Metres");
            // the drums show the new unit one frame later
            yield return null; yield return null; yield return null;
            yield return Height(drums, vessel, "metres on the runway", false, high);
            if (altimeter.tumbler != drums) high.Fail("KSP did not get its drums back with metres");
            yield return WindowTests.Shoot(report, high, "units_metres", report.ErrorCount);

            float[] heights = node.GetValue("heights").Split(',').Select(h => float.Parse(h, CultureInfo.InvariantCulture)).ToArray();
            double ground = vessel.altitude;
            for (int i = 0; i < heights.Length; i++)
            {
                yield return Aloft.Lift(vessel, (float)(ground + heights[i] - vessel.altitude), 0, null, high, alive);
                if (high.Problems.Any(p => p.StartsWith("test:"))) yield break;
                Choose(Heights, "Feet");
                yield return new WaitForSeconds(.5f);
                foreach (bool above in new[] { false, true })
                {
                    altimeter.SetModeTumbler(above ? AltimeterDisplayState.AGL : AltimeterDisplayState.ASL);
                    yield return null;
                    yield return Height(drums, vessel, "feet at " + heights[i] + " m", above, high);
                }
                altimeter.SetModeTumbler(AltimeterDisplayState.ASL);
                if (i == heights.Length - 1) yield return WindowTests.Shoot(report, high, "units_high", report.ErrorCount);
                Choose(Heights, "Metres");
                yield return null; yield return null; yield return null;
                yield return Height(drums, vessel, "metres at " + heights[i] + " m", false, high);
                if (i == 0) yield return Speed(vessel, report, fast, alive);
            }
            Tests.LogProblems(report, errors, high);
            report.Write();

            // another flight: the same units
            errors = report.ErrorCount;
            Choose(Heights, "Feet"); Choose(Speeds, "MilesPerHour");
            yield return Scenes.Runway(file, 1);
            yield return new WaitForSeconds(2);
            yield return new WaitForEndOfFrame();
            if (Reach.Static(Heights, "Current").ToString() != "Feet") high.Fail("another flight begins without feet");
            if (Reach.Static(Speeds, "Current").ToString() != "MilesPerHour") fast.Fail("another flight begins without mph");
            FlightGlobals.SetSpeedMode(FlightGlobals.SpeedDisplayModes.Surface);
            yield return null; yield return new WaitForEndOfFrame();
            string says = Says();
            fast.Notes.Add("in another flight: " + says);
            if (!says.EndsWith("mph")) fast.Fail("in another flight the navball says " + says);
            Tests.LogProblems(report, errors, high);
            Tests.Afterwards();
        }

        // TextMeshPro by name, so that the build needs no library for it
        static string Says() { return (string)Reach.Get(Reach.Get(SpeedDisplay.Instance, "textSpeed"), "text") ?? ""; }

        static Transform Tab(string name, Transform under) { return under.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name); }

        static IEnumerator Height(KSP.UI.Screens.Tumbler drums, Vessel vessel, string when, bool above, Report.Result result)
        {
            bool feet = when.StartsWith("feet");
            double worst = 0, shown = 0, right = 0;
            string unit = "";
            for (int i = 0; i < 10; i++)
            {
                yield return new WaitForEndOfFrame();
                double metres = above ? vessel.radarAltitude : vessel.altitude, wanted = !feet ? metres : metres / .3048 >= 1000000 ? metres / 1609.344 : metres / .3048;
                double off = Math.Abs(drums.Value - wanted);
                if (off >= worst) { worst = off; shown = drums.Value; right = wanted; }
                unit = string.Join(" ", ((string[])Reach.Get(drums.unitTumbler, "Values")).Take(2).ToArray());
            }
            result.Notes.Add(string.Format("{0}{1}: shows {2:0.0}, should be {3:0.0}; names on the drum {4}", when, above ? ", above the ground" : "", shown, right, unit));
            if (worst > 1.5) result.Fail(string.Format("{0}{1}: shows {2:0.0} instead of {3:0.0}", when, above ? ", above the ground" : "", shown, right));
            string first = unit.Split(' ')[0];
            bool miles = feet && (above ? vessel.radarAltitude : vessel.altitude) / .3048 >= 1000000;
            if (feet && first != (miles ? "mi" : "ft")) result.Fail(when + ": the drum begins with " + first);
            if (!feet && (first == "ft" || first == "mi")) result.Fail(when + ": the drum still begins with " + first);
        }

        // on the ground no drum may spin
        static IEnumerator Still(KSP.UI.Screens.Tumbler drums, Report.Result result)
        {
            yield return new WaitForSeconds(2);
            var turning = (Transform[])Reach.Get(drums, "tumblerTransforms");
            if (turning == null) { result.Notes.Add("the drums themselves could not be watched"); yield break; }
            var before = turning.Select(t => t == null ? Quaternion.identity : t.localRotation).ToArray();
            float most = 0;
            for (int i = 0; i < 60; i++)
            {
                yield return new WaitForEndOfFrame();
                for (int k = 0; k < turning.Length; k++) if (turning[k] != null) { most = Mathf.Max(most, Quaternion.Angle(before[k], turning[k].localRotation)); before[k] = turning[k].localRotation; }
            }
            result.Notes.Add("standing still, a drum turned by at most " + most.ToString("0.00") + " degrees in a frame");
            if (most > 5) result.Fail("standing still, a drum turns by " + most.ToString("0") + " degrees in a frame");
        }

        // let go and falling, so that the speed changes from frame to frame
        static IEnumerator Speed(Vessel vessel, Report report, Report.Result result, Action alive)
        {
            Aloft.Release(vessel, 60);
            FlightGlobals.SetSpeedMode(FlightGlobals.SpeedDisplayModes.Surface);
            string[] units = { "MetresPerSecond", "KilometresPerHour", "MilesPerHour", "Knots" }, ends = { "m/s", "km/h", "mph", "kt" };
            double[] times = { 1, 3.6, 2.23694, 1.94384 };
            for (int u = 0; u < units.Length; u++)
            {
                alive();
                Choose(Speeds, units[u]);
                yield return null;
                double worst = 0;
                string says = "";
                for (int i = 0; i < 30; i++)
                {
                    yield return new WaitForEndOfFrame();
                    says = Says();
                    double number;
                    if (!says.EndsWith(ends[u]) || !double.TryParse(says.Substring(0, says.Length - ends[u].Length).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out number)) { result.Fail("in " + ends[u] + " the navball says \"" + says + "\""); break; }
                    worst = Math.Max(worst, Math.Abs(number - FlightGlobals.ship_srfSpeed * times[u]));
                }
                result.Notes.Add(string.Format("{0}: the last of 30 frames says {1}, at most {2:0.00} off", ends[u], says, worst));
                if (worst > .1) result.Fail(ends[u] + ": off by " + worst.ToString("0.00"));
                Photo.Screen(Path.Combine(report.Folder, "units_speed_" + u + ".jpg"));
                result.Pictures.Add("units_speed_" + u + ".jpg");
            }
            Transform box = SpeedDisplay.Instance.button.transform.parent;
            int tabs = box.GetComponentsInChildren<Transform>(true).Count(t => t.name == "KerbachSpeedUnit");
            if (tabs != 1) result.Fail(tabs + " tabs at the navball instead of 1");
            FlightGlobals.SetSpeedMode(FlightGlobals.SpeedDisplayModes.Orbit);
            yield return null; yield return null;
            yield return new WaitForEndOfFrame();
            result.Notes.Add("orbit: " + Says() + "; the target's speed was not tried, it needs a second craft");
            if (!Says().EndsWith("m/s")) result.Fail("the orbit speed says " + Says());
            Transform tab = Tab("KerbachSpeedUnit", box);
            if (tab != null && tab.gameObject.activeSelf) result.Fail("the tab is shown for the orbit speed");
            FlightGlobals.SetSpeedMode(FlightGlobals.SpeedDisplayModes.Surface);
            result.Notes.Add("Ferram Aerospace is " + (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "FerramAerospaceResearch") ? "loaded" : "not installed, so not tried"));
        }
    }
}
