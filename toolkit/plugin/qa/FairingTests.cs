// Turrets fixed to a skin by hand, not on a turret spot: does each get its own fairing down to that skin, and does the fairing follow every change?
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class FairingTests
    {
        const string Module = "KerbachTurretFairing";
        class Line { public AvailablePart Part; public Vector3 Way; public float Along; public int Twin = -1; }

        // on = the part that carries them; turret = several; at = place along the part, metres from its middle, for a part that is no fuselage: then one turret on top and the same below, a craft for each
        // On a procedural fuselage: all on top, then all below, on one craft with a mirrored pair (pair = turret) on the sides. tail = true: a fuselage that tapers from 1.7 to 1.1 m.
        // launch = true: also after a launch; frame = true: also the time of a frame
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            AvailablePart on = Find(node.GetValue("on"));
            List<AvailablePart> turrets = node.GetValues("turret").Select(Find).ToList();
            yield return Scenes.Editor();
            if (node.HasValue("at"))
            {
                float at = FlightTests.Number(node, "at", 0);
                for (int i = 0; i < turrets.Count; i++)
                    yield return One(node, on, new[] { -1, 1 }.Select(z => new Line { Part = turrets[i], Way = new Vector3(0, 0, z), Along = at }).ToList(), 0, on.name + " with " + turrets[i].name, i == turrets.Count - 1, report, alive);
                yield break;
            }
            foreach (int z in new[] { -1, 1 })
                for (int from = 0; from < turrets.Count; from += 5)
                {
                    const float apart = 2.4f;
                    List<AvailablePart> now = turrets.Skip(from).Take(5).ToList();
                    var lines = now.Select((t, i) => new Line { Part = t, Way = new Vector3(0, 0, z), Along = ((now.Count - 1) / 2f - i) * apart }).ToList();
                    if (node.HasValue("pair") && from == 0)
                    {
                        AvailablePart pair = Find(node.GetValue("pair"));
                        lines.Add(new Line { Part = pair, Way = new Vector3(1, 0, 0), Along = apart / 2, Twin = lines.Count + 1 });
                        lines.Add(new Line { Part = pair, Way = new Vector3(-1, 0, 0), Along = apart / 2, Twin = lines.Count - 1 });
                    }
                    yield return One(node, on, lines, now.Count * apart + 1, (node.GetValue("tail") == "true" ? "tapered tail" : "fuselage") + (z < 0 ? ", on top: " : ", below: ") + now[0].name + " to " + now.Last().name, node.GetValue("launch") == "true", report, alive);
                }
        }

        static IEnumerator One(ConfigNode node, AvailablePart on, List<Line> lines, float length, string name, bool launch, Report report, Action alive)
        {
            Report.Result result = report.Add("fairings: " + name);
            float began = Time.realtimeSinceStartup;
            int errors = report.ErrorCount;
            alive();
            yield return Tests.LoadAlone(lines[0].Part, report, result);
            yield return Tests.Load(Tests.OnePartCraft(on, Quaternion.Euler(90, 0, 0)), on, 1, report, result);
            if (result.Problems.Count > 0) yield break;
            Part body = EditorLogic.fetch.ship.parts[0];
            PartModule shape = length > 0 ? Reach.Module(body, "KerbachProceduralFuselage") : null;
            if (shape != null)
            {
                Reach.Set(shape, "length", length);
                int i = 0, last = (int)Reach.Get(shape, "StationCount") - 1;
                bool tail = node.GetValue("tail") == "true";
                ShapeTests.Each(shape, s => { float wide = tail ? Mathf.Lerp(1.1f, 1.7f, i / (float)last) : 1.7f; i++; Reach.Set(s, "width", wide); Reach.Set(s, "height", wide); });
                yield return ShapeTests.Settle(alive);
            }
            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            var nodes = new List<ConfigNode>();
            foreach (Line line in lines)
            {
                Vector3 far = line.Way * 5 + Vector3.up * line.Along;
                Vector3? skin = null;
                foreach (RaycastHit hit in Physics.RaycastAll(body.transform.TransformPoint(far), -body.transform.TransformDirection(line.Way), 10).OrderBy(h => h.distance))
                    if (skin == null && hit.collider.GetComponentInParent<Part>() == body) skin = body.transform.InverseTransformPoint(hit.point);
                if (skin == null) { result.Fail("test: no skin found for " + line.Part.name); yield break; }
                AttachNode own = line.Part.partPrefab.srfAttachNode;
                Quaternion turn = Quaternion.FromToRotation(own.orientation.normalized, -line.Way);
                // guns to the nose
                Vector3 ahead = turn * Vector3.forward;
                turn = Quaternion.AngleAxis(Vector3.SignedAngle(Vector3.ProjectOnPlane(ahead, line.Way), Vector3.up, line.Way), line.Way) * turn;
                nodes.Add(Tests.Hang(craft, line.Part, skin.Value - turn * own.position, turn, null, null));
            }
            for (int i = 0; i < lines.Count; i++) if (lines[i].Twin >= 0) nodes[i].AddValue("sym", nodes[lines[i].Twin].GetValue("part"));
            yield return Tests.Load(craft, on, lines.Count + 1, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return new WaitForSecondsRealtime(1.2f);
            List<Part> made = EditorLogic.fetch.ship.parts.Skip(1).ToList();
            body = EditorLogic.fetch.ship.parts[0];
            foreach (Part p in made) Shown(p, "in the hangar", result);
            string sheet = "fairings_" + (length > 0 ? node.GetValue("tail") == "true" ? "tail" : "fuselage" : on.name) + "_" + lines[0].Part.name + (lines[0].Way.z < 0 ? "_top" : "_below");
            yield return ShapeTests.Look(report, result, sheet, made.SelectMany(p => Views(body, p)));

            // every one 0.2 m to the side, and back
            Dictionary<Part, string> before = made.ToDictionary(p => p, Text);
            var stood = made.ToDictionary(p => p, p => p.transform.position);
            foreach (Part p in made) p.transform.position += Mathf.Abs(body.transform.InverseTransformPoint(p.transform.position).x) > .5f ? -body.transform.forward * .2f : body.transform.right * .2f;
            yield return new WaitForSecondsRealtime(1);
            foreach (Part p in made) if (Text(p) == before[p]) result.Fail(p.partInfo.name + ": the fairing did not change when the turret moved 0.2 m to the side");
            foreach (Part p in made) p.transform.position = stood[p];
            yield return new WaitForSecondsRealtime(1);
            before = made.ToDictionary(p => p, Text);

            foreach (Part p in made) Reach.Set(Reach.Module(p, Module), "follow", false);
            yield return new WaitForSecondsRealtime(1);
            foreach (Part p in made) if (Meshes(p).Any(m => m.gameObject.activeInHierarchy)) result.Fail(p.partInfo.name + ": switched off, the fairing is still shown");
            foreach (Part p in made) Reach.Set(Reach.Module(p, Module), "follow", true);
            yield return new WaitForSecondsRealtime(1);
            foreach (Part p in made) Shown(p, "switched on again", result);

            // another paint: the fairing wears what the ring wears
            int painted = 0;
            foreach (Part p in made)
            {
                var paint = new Paint(p);
                Material was = Ring(p) == null ? null : Ring(p).sharedMaterial;
                string now = paint.Now;
                int other = paint.Names.FindIndex(n => n != now);
                if (other < 0) { result.Notes.Add(p.partInfo.name + ": no other paint"); continue; }
                paint.Set(other);
                yield return new WaitForSecondsRealtime(.6f);
                painted++;
                if (Ring(p) != null && Ring(p).sharedMaterial == was && was.mainTexture == Ring(p).sharedMaterial.mainTexture) result.Notes.Add(p.partInfo.name + ": the ring kept its material in the other paint");
                Shown(p, "in " + paint.Names[other], result);
                if (paint.Names.IndexOf(now) >= 0) paint.Set(paint.Names.IndexOf(now));
            }
            result.Notes.Add(painted + " of " + made.Count + " tried in another paint");

            if (node.GetValue("frame") == "true")
            {
                float with = 0, without = 0;
                yield return DesignerTests.FrameTime(t => with = t, alive);
                foreach (Part p in made) Reach.Module(p, Module).enabled = false;
                yield return DesignerTests.FrameTime(t => without = t, alive);
                foreach (Part p in made) Reach.Module(p, Module).enabled = true;
                result.Notes.Add(string.Format("{0} turrets: {1:0.00} ms a frame, {2:0.00} without the fairings' module", made.Count, with * 1000, without * 1000));
                if (with - without > .002f) result.Fail("the fairings cost " + ((with - without) * 1000).ToString("0.0") + " ms a frame in the hangar");
            }

            // saved, loaded and launched as it stands now
            alive();
            yield return new WaitForSecondsRealtime(.6f);
            List<string> texts = made.Select(Text).ToList();
            ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
            string file = Path.Combine(report.Folder, "fairings.craft");
            saved.Save(file);

            if (shape != null)
            {
                shape = Reach.Module(body, "KerbachProceduralFuselage");
                before = made.ToDictionary(p => p, Text);
                ShapeTests.Each(shape, s => Reach.Set(s, "width", (float)Reach.Get(s, "width") + .5f));
                yield return ShapeTests.Settle(alive);
                yield return new WaitForSecondsRealtime(1);
                foreach (Part p in made) { if (Text(p) == before[p]) result.Fail(p.partInfo.name + ": the fairing did not change when the fuselage got 0.5 m wider"); Shown(p, "on the wider fuselage", result); }
            }

            yield return Tests.LoadAlone(lines[0].Part, report, result);
            yield return Tests.Load(saved, on, lines.Count + 1, report, result);
            yield return new WaitForSecondsRealtime(1.2f);
            Same(EditorLogic.fetch.ship.parts.Skip(1).ToList(), texts, "after save and reload", result);
            if (launch)
            {
                alive();
                yield return Scenes.Runway(file, 20, true);
                Vessel vessel = FlightGlobals.ActiveVessel;
                foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                yield return new WaitForSeconds(2.5f);
                Same(vessel.parts.Where(p => p != vessel.rootPart).ToList(), texts, "after launch", result);
                yield return Scenes.Editor();
            }
            Tests.LogProblems(report, errors, result);
            result.Seconds = Time.realtimeSinceStartup - began;
            report.Write();
        }

        static void Same(List<Part> parts, List<string> texts, string when, Report.Result result)
        {
            if (parts.Count != texts.Count) { result.Fail(when + ": " + parts.Count + " turrets instead of " + texts.Count); return; }
            int same = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (Text(parts[i]) == texts[i]) same++; else result.Fail(parts[i].partInfo.name + ": another fairing " + when);
                Shown(parts[i], when, result);
            }
            result.Notes.Add(when + ": " + same + " of " + texts.Count + " fairings the same");
        }

        static string Text(Part p) { return (string)Reach.Get(Reach.Module(p, Module), "fairing") ?? ""; }
        static List<MeshRenderer> Meshes(Part p) { return p.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name == "TurretFairing" || r.name == "TurretSkirt").ToList(); }
        static Renderer Ring(Part p) { Transform t = p.FindModelTransform((string)Reach.Get(Reach.Module(p, Module), "ring")); return t == null ? null : t.GetComponent<Renderer>(); }

        internal static void Shown(Part p, string when, Report.Result result)
        {
            string what = p.partInfo.name + " " + when + ": ";
            if (Reach.Module(p, Module) == null) { result.Fail(what + "no " + Module); return; }
            if (Text(p) == "") { result.Fail(what + "no fairing was worked out"); return; }
            MeshRenderer one = Meshes(p).FirstOrDefault(m => m.name == "TurretFairing" && m.gameObject.activeInHierarchy);
            Mesh mesh = one == null ? null : one.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || mesh.vertexCount == 0) { result.Fail(what + "the fairing is not shown"); return; }
            if (Ring(p) == null) result.Fail(what + "the ring is missing");
            else if (one.sharedMaterial != Ring(p).sharedMaterial) result.Fail(what + "the fairing does not wear the ring's material");
        }

        // from the front right and from behind on the left, a little outside the turret's level
        static IEnumerable<Photo.View> Views(Part root, Part turret)
        {
            Vector3 at = root.transform.InverseTransformPoint(turret.transform.position + turret.transform.up * .2f), way = root.transform.InverseTransformDirection(turret.transform.up);
            Vector3 side = Mathf.Abs(way.x) > .7f ? Vector3.forward : Vector3.right;
            return new[] { side * .8f + Vector3.up * .7f + way * .3f, -side * .8f - Vector3.up * .7f + way * .3f }.Select(d => new Photo.View { From = d, At = at, Distance = 3 });
        }

        static AvailablePart Find(string name)
        {
            AvailablePart part = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (part == null) throw new Exception("no loaded part is called " + name);
            return part;
        }
    }
}
