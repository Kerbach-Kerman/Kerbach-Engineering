// Puts a kerbal in every seat of a cockpit on the runway: are all aboard, what do they wear, what is seen from outside and from each seat.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class SeatTests
    {
        // part = pattern; parts without seats are left out
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            List<AvailablePart> parts = Tests.Matching(node).Where(p => p.partPrefab.CrewCapacity > 0).ToList();
            summary.Notes.Add(parts.Count + " parts with seats");
            foreach (AvailablePart info in parts)
            {
                alive();
                Report.Result result = report.Add("seats: " + info.name);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount, lines = report.CrewLines.Count, seats = info.partPrefab.CrewCapacity;
                string file = Path.Combine(report.Folder, "seats.craft");
                // lying level: nose along the runway, roof up
                Tests.OnePartCraft(info, Quaternion.Euler(90, 0, 0)).Save(file);
                yield return Scenes.Runway(file, seats);
                Vessel vessel = FlightGlobals.ActiveVessel;
                Part part = vessel.rootPart;
                foreach (Part p in vessel.parts) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                part.highlightType = Part.HighlightType.Disabled;       // the mouse may lie on it, and then KSP paints it green
                part.SetHighlight(false, false);
                yield return new WaitForSecondsRealtime(3);      // KSP's own interior and the mod's figures appear

                List<ProtoCrewMember> crew = part.protoModuleCrew.OrderBy(c => c.seatIdx).ToList();
                if (crew.Count != seats) result.Fail(crew.Count + " kerbals aboard instead of " + seats);
                if (part.internalModel == null) result.Fail("the interior did not load");
                else if (part.internalModel.seats.Count != seats) result.Fail("the interior has " + part.internalModel.seats.Count + " seats, the part " + seats);

                yield return new WaitForEndOfFrame();
                // front left, straight ahead, front right; left side, above, below
                Picture(part, report, result, "outside", new[] { new Vector3(-0.7f, 0.9f, -0.4f), Vector3.up, new Vector3(0.7f, 0.9f, -0.4f),
                    Vector3.left, new Vector3(0, 0.05f, -1), new Vector3(-0.2f, 0.5f, 1) }.Select(d => new Photo.View { From = d }));
                // the windscreen close by: half a metre ahead of the first seat's eyes, from the front left, above and the front right
                Transform pilot = crew.Count == 0 ? null : part.transform.Find("KerbachCrew " + crew[0].name);
                if (pilot != null)
                    Picture(part, report, result, "windscreen", new[] { new Vector3(-0.8f, 0.5f, -0.4f), new Vector3(0, 0.2f, -1), new Vector3(0.8f, 0.5f, -0.4f) }
                        .Select(d => new Photo.View { From = d, At = new Vector3(0, pilot.localPosition.y + 0.5f, pilot.localPosition.z), Distance = 3 }));

                GameEvents.onHideUI.Fire();
                foreach (ProtoCrewMember c in crew)
                {
                    alive();
                    string seat = "seat " + (c.seatIdx + 1) + (c.seat == null ? "" : " (" + c.seat.displayseatName + ")");
                    if (c.KerbalRef == null || c.seat == null) { result.Fail(seat + ": " + c.name + " is not in the interior"); continue; }
                    if (!CameraManager.Instance.SetCameraIVA(c.KerbalRef, true)) { result.Fail(seat + ": no view from here"); continue; }
                    yield return new WaitForSecondsRealtime(1);
                    yield return new WaitForEndOfFrame();
                    string view = "seats_" + info.name + "_" + (c.seatIdx + 1) + ".jpg";
                    Photo.Screen(Path.Combine(report.Folder, view));
                    result.Pictures.Add(view);
                    result.Notes.Add(seat + ": " + c.name);
                }
                CameraManager.Instance.SetCameraFlight();
                GameEvents.onShowUI.Fire();

                List<string> said = report.CrewLines.Skip(lines).ToList();
                foreach (ProtoCrewMember c in crew)
                {
                    int times = said.Count(l => l == "[KerbachCrew] " + c.name + " sits in " + info.title);
                    if (times != 1) result.Fail(c.name + " was seated " + times + " times as a figure seen from outside");
                }
                List<string> wears = said.Where(l => l.Contains(" wears ")).ToList();
                result.Notes.AddRange(wears);
                if (wears.Count == 0) result.Notes.Add("no line about the uniform: chosen by name in the .cfg, or already chosen earlier in this run");
                if (wears.Any(l => l.EndsWith("KSP's own suit"))) result.Fail("the crew wears KSP's own suit, no uniform");
                foreach (string l in said.Where(l => !l.Contains(" wears ") && !l.Contains(" sits in ") && !l.Contains("neck ring"))) result.Fail(l);
                Tests.LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        static void Picture(Part part, Report report, Report.Result result, string what, IEnumerable<Photo.View> views)
        {
            string file = "seats_" + part.partInfo.name + "_" + what + ".jpg";
            Photo.Views(new List<Part> { part }, Path.Combine(report.Folder, file), views.ToList());
            result.Pictures.Add(file);
        }
    }
}
