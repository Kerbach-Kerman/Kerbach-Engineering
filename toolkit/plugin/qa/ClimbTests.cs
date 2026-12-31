// The vertical speed dial: feet per minute while the altimeter shows feet (KerbachFlight.dll, ClimbSwitch), KSP's own metres per second otherwise.
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using KSP.UI.Screens;
using KSP.UI.Screens.Flight;
using UnityEngine;

namespace KerbachQA
{
    public static class ClimbTests
    {
        // on = cockpit; climbs = metres per second, below 0 for a dive
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            Type units = WindowTests.Find("AltitudeUnits");
            string before = Reach.Static(units, "Current").ToString();
            // the player's own choice is kept in a file: put it back whatever happens
            Tests.Afterwards = () => { UnitTests.Choose(units, before); if (Screen.width != 1280) Screen.SetResolution(1280, 720, false); };
            AvailablePart cockpit = PartLoader.getPartInfoByName(node.GetValue("on").Replace('_', '.'));
            string file = Path.Combine(report.Folder, "climb.craft");
            Tests.OnePartCraft(cockpit, Quaternion.Euler(90, 0, 0)).Save(file);
            yield return Scenes.Runway(file, 1);
            Vessel vessel = FlightGlobals.ActiveVessel;
            foreach (Part p in vessel.parts) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow);
            yield return new WaitForSeconds(3);
            int errors = report.ErrorCount;
            VerticalSpeedGauge dial = UnityEngine.Object.FindObjectsOfType<VerticalSpeedGauge>().FirstOrDefault();
            if (dial == null) { result.Fail("test: no vertical speed dial"); yield break; }
            UnitTests.Choose(units, "Metres");
            yield return null; yield return null;
            string own = Label(dial);
            RotationalGauge needle = dial.gauge;
            result.Notes.Add("in metres the dial says \"" + own.Replace("\n", "/") + "\", needle " + needle.GetType().Name + ", logarithm to " + needle.logarithmic + ", from " + needle.minValue + " to " + needle.maxValue);
            foreach (Part p in vessel.parts) p.rb.constraints = RigidbodyConstraints.None;
            yield return Aloft.Lift(vessel, 1500, 0, null, result, alive);
            if (result.Problems.Any(p => p.StartsWith("test:"))) yield break;
            Aloft.Release(vessel, 60);
            float[] climbs = node.GetValue("climbs").Split(',').Select(c => float.Parse(c, CultureInfo.InvariantCulture)).ToArray();
            foreach (string unit in new[] { "Feet", "Metres" })
            {
                bool feet = unit == "Feet";
                UnitTests.Choose(units, unit);
                foreach (float climb in climbs)
                {
                    // two seconds at that climb, in which the needle settles; then the worst of half a second
                    float worst = 0, shown = 0, wanted = 0, real = 0;
                    for (int i = 0; i < 125; i++)
                    {
                        if (vessel == null) { result.Fail("test: the craft was lost"); yield break; }
                        vessel.IgnoreGForces(5);
                        Aloft.Straighten(vessel);
                        Aloft.Go(vessel, (Vector3d)vessel.ReferenceTransform.up * 60 + (Vector3d)vessel.upAxis * climb);
                        yield return new WaitForFixedUpdate();
                        alive();
                        if (i < 100) continue;
                        float v = (float)vessel.verticalSpeed, size = Mathf.Abs(v) * (feet ? 1.9685f : 1), should = Mathf.Sign(v) * Mathf.Max(0, Mathf.Log(size, needle.logarithmic));
                        should = Mathf.Clamp(should, needle.minValue, needle.maxValue);
                        float off = Mathf.Abs(needle.CurrentValue - should);
                        if (off >= worst) { worst = off; shown = needle.CurrentValue; wanted = should; real = v; }
                    }
                    bool lamp = dial.sinkRateLED.IsOn, sink = climb < -15;
                    result.Notes.Add(string.Format("{0}, {1:0.0} m/s: needle at {2:0.00}, should be {3:0.00}, lamp {4}", unit, real, shown, wanted, lamp ? "on" : "off"));
                    if (Mathf.Abs(real - climb) > 1) result.Fail("test: flew " + real.ToString("0.0") + " m/s instead of " + climb);
                    if (worst > .1f) result.Fail(string.Format("{0}, {1:0.0} m/s: the needle stands at {2:0.00} instead of {3:0.00}", unit, real, shown, wanted));
                    if (lamp != sink) result.Fail(string.Format("{0}, {1:0.0} m/s: the sink rate lamp is {2}", unit, real, lamp ? "on" : "off"));
                    if (climb != climbs[0]) continue;
                    string says = Label(dial), name = "climb_" + unit;
                    result.Notes.Add(unit + ": the dial says \"" + says.Replace("\n", "/") + "\", worked by " + dial.gauge.GetType().Name);
                    if (says != (feet ? "X100\nFT/MIN" : own)) result.Fail(unit + ": the dial says \"" + says.Replace("\n", "/") + "\"");
                    if (feet == (dial.gauge == needle)) result.Fail(unit + ": the needle is worked by " + dial.gauge.GetType().Name);
                    yield return new WaitForEndOfFrame();
                    Photo.Screen(Path.Combine(report.Folder, name + ".jpg"));
                    result.Pictures.Add(name + ".jpg");
                }
            }
            if (!KSP.Localization.Localizer.Format(own).ToUpperInvariant().Contains("VERT")) result.Fail("KSP's own lettering reads \"" + own + "\"");
            Tests.LogProblems(report, errors, result);
        }

        // TextMeshPro by name, so that the build needs no library for it
        static string Label(VerticalSpeedGauge dial)
        {
            Component text = dial.GetComponentsInChildren<Component>(true).FirstOrDefault(c => c != null && c.GetType().Name == "TextMeshProUGUI");
            return text == null ? "" : ((string)Reach.Get(text, "text") ?? "").Replace("\r", "");
        }
    }
}
