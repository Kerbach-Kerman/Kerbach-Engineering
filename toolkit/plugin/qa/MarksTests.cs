// The marks that shots leave (../marks): laid on a whole craft from one side, their look in KSP's own light, and the time they take. Our plugin is reached by name.
// What a real shot leaves is checked by the two shots of TankDesignTests.Plates.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class MarksTests
    {
        static Type Queue { get { return WindowTests.Find("MarkQueue"); } }
        static int Number(string name) { return Convert.ToInt32(Reach.Static(Queue, name)); }

        /// <summary>The marks a part wears, in words, or "none".</summary>
        public static string On(Part part)
        {
            Component marks = part == null ? null : part.gameObject.GetComponents<Component>().FirstOrDefault(c => c != null && c.GetType().Name == "HitMarks"); if (marks == null) return "none";
            var count = (int[])Reach.Get(marks, "Count"); string[] names = Enum.GetNames(WindowTests.Find("Mark"));
            string all = string.Join(", ", Enumerable.Range(0, count.Length).Where(i => count[i] > 0).Select(i => count[i] + " " + names[i]).ToArray()); return all == "" ? "none" : all;
        }

        static bool Shoot(Vessel v, Vector3 from, Vector3 way, int kind, float mm, List<Vector3> at)
        {
            foreach (RaycastHit hit in Physics.RaycastAll(from, way, 100).OrderBy(h => h.distance))
            {
                Part p = hit.collider.gameObject.GetComponentInParent<Part>(); if (p == null || p.vessel != v || hit.collider.isTrigger) continue;
                object did = Reach.CallStatic(Queue, "Add", p, hit.collider.transform, hit.point, way, hit.normal, Enum.ToObject(WindowTests.Find("Mark"), kind), mm); if (at != null) at.Add(hit.point); return (bool)did;
            }
            return false;
        }

        // craft = path from KSP's folder (only read); marks = how many
        public static IEnumerator Run(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft"))); string file = Path.Combine(report.Folder, "marks.craft"); craft.Save(file); int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 1); yield return new WaitForSeconds(6); Vessel v = FlightGlobals.ActiveVessel; Transform root = v.rootPart.transform; float[] guns = { 7.7f, 12.7f, 20, 37, 75 }; var dice = new System.Random(3);
            var box = new Bounds(); bool any = false; foreach (Part p in v.parts) { Vector3 q = root.InverseTransformPoint(p.transform.position); if (!any) box = new Bounds(q, Vector3.zero); any = true; box.Encapsulate(q); } box.Expand(2);
            Func<Vector3> from = () => root.TransformPoint(new Vector3(box.max.x + 20, Mathf.Lerp(box.min.y, box.max.y, (float)dice.NextDouble()), Mathf.Lerp(box.min.z, box.max.z, (float)dice.NextDouble()))); Vector3 way = -root.right; var at = new List<Vector3>(); int want = (int)FlightTests.Number(node, "marks", 60);
            for (int i = 0; i < 6000 && at.Count < want; i++) { int kind = at.Count % 8; { Vector3 slant = (way + .15f * root.up * (kind == 4 ? 4 : 1)).normalized; Shoot(v, from() + (way - slant) * 20, slant, kind, kind == 1 || kind == 5 ? guns[2 + at.Count % 2] : guns[at.Count % 5], at); } if (i % 200 == 0) yield return null; }
            yield return new WaitForSeconds(1); alive(); int laid = Number("Laid"), flat = Number("Flat"), dropped = Number("Dropped"); result.Notes.Add(string.Format("{0} hits: {1} on the skin, {2} flat, {3} dropped; slowest picture {4:0.0} ms", at.Count, laid, flat, dropped, Reach.Static(Queue, "Slowest")));
            foreach (Part p in v.parts) { string on = On(p); if (on != "none") result.Notes.Add(p.partInfo.name + ": " + on); }
            if (laid == 0) result.Fail("no mark was laid"); if (at.Count < want) result.Fail("test: only " + at.Count + " shots met the craft"); if (flat > .1f * (laid + flat)) result.Fail(flat + " marks found no skin"); if (dropped > 0) result.Fail(dropped + " marks were dropped");
            // whole craft from that side and from above ahead, then close to some of the marks
            var views = new List<Photo.View> { new Photo.View { From = new Vector3(1, .1f, -.1f) }, new Photo.View { From = new Vector3(1, .8f, -.6f) }, new Photo.View { From = new Vector3(-1, .1f, -.1f) } };
            foreach (int i in new[] { 1, 2, 3, 4, 5, 6, 8, 13, 20 }) if (i < at.Count) views.Add(new Photo.View { From = new Vector3(1, .3f, -.2f), At = root.InverseTransformPoint(at[i]), Distance = 1.8f });
            Photo.Views(v.parts, Path.Combine(report.Folder, "marks_close.jpg"), views); result.Pictures.Add("marks_close.jpg"); yield return FlightTests.Screen(report, result, "marks_game");
            // a long burst from many guns at once
            float worst = 0; for (int i = 0; i < 60; i++) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } int more = 0; for (int i = 0; i < 4000 && more < 250; i++) if (Shoot(v, from(), way, more % 8, guns[more % 5], null)) more++;
            float burst = 0, began = Time.realtimeSinceStartup; int frames = 0; for (; Time.realtimeSinceStartup - began < 3; frames++) { yield return null; if (frames > 0) burst = Mathf.Max(burst, Time.unscaledDeltaTime); }
            result.Notes.Add(string.Format("{0} hits at once: longest picture {1:0} ms, {2:0} ms before; laying took at most {3:0.0} ms a picture; {4} laid, {5} dropped", more, burst * 1000, worst * 1000, Reach.Static(Queue, "Slowest"), Number("Laid") - laid, Number("Dropped") - dropped));
            if (burst > worst + .02f) result.Fail("a burst of hits holds the game up"); Tests.LogProblems(report, errors, result);
        }
    }
}
