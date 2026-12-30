// Manned turrets on one fuselage in flight: is the gunner under the glass, upright, and does the kerbal turn with the guns; do they fire; how does the glass look.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class TurretTests
    {
        // fire = false: no shooting. A turret without a seat has no gunner and no glass to check
        // top, below = turrets, from the front; cockpit = part with a weapon manager for the front
        public static IEnumerator Run(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart info = Find("kerbachShape_procedural_fuselage"), cockpit = Find(node.GetValue("cockpit"));
            var turrets = node.GetValues("top").Select(n => new { Part = Find(n), Place = .5f }).Concat(node.GetValues("below").Select(n => new { Part = Find(n), Place = 0f })).ToList();
            const float apart = 3.2f;
            int most = Mathf.Max(node.GetValues("top").Length, node.GetValues("below").Length);
            float length = most * apart + 1;
            yield return Tests.Load(Tests.OnePartCraft(info, Quaternion.Euler(90, 0, 0)), info, 1, report, summary);
            if (summary.Problems.Count > 0) yield break;
            Part body = EditorLogic.fetch.ship.parts[0];
            PartModule shape = Reach.Module(body, "KerbachProceduralFuselage");
            Reach.Set(shape, "length", length);
            ShapeTests.Each(shape, s => { Reach.Set(s, "width", 1.7f); Reach.Set(s, "height", 1.7f); });
            var next = new Dictionary<float, int> { { .5f, 0 }, { 0, 0 } };
            foreach (var t in turrets) FittingTests.Add(shape, 2, t.Place, 1 - (.5f + apart * (next[t.Place]++ + .5f)) / length, false, false);
            yield return ShapeTests.Settle(alive);
            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            for (int i = 0; i < turrets.Count; i++)
            {
                AttachNode at = body.FindAttachNode("mount" + (i + 1));
                if (at.nodeType != AttachNode.NodeType.Stack) { summary.Fail("mount" + (i + 1) + " is not in use: no room for its turret spot"); yield break; }
                // below, KSP's shortest turn leaves a turret facing the tail
                Tests.Snap(craft, turrets[i].Part, "mount" + (i + 1), at.position, at.orientation, "bottom", turrets[i].Place == 0 ? 180 : 0);
            }
            AttachNode front = body.FindAttachNode("top");
            Tests.Snap(craft, cockpit, "top", front.position, front.orientation, "bottom");
            string file = Path.Combine(report.Folder, "turrets.craft");
            // once through the hangar, where every spot takes the width of its turret
            yield return Tests.Load(craft, info, turrets.Count + 2, report, summary);
            if (summary.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Fairings(turrets.Count, report);
            Skirts(EditorLogic.fetch.ship.parts, "in the hangar", summary);
            EditorLogic.fetch.ship.SaveShip().Save(file);

            int lines = report.CrewLines.Count;
            yield return Scenes.Runway(file, turrets.Count + 8, true);
            Vessel vessel = FlightGlobals.ActiveVessel;
            if (vessel.parts.Count != turrets.Count + 2) { summary.Fail("runway: " + vessel.parts.Count + " parts instead of " + (turrets.Count + 2)); yield break; }
            foreach (Part p in vessel.parts)
            {
                if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
                p.highlightType = Part.HighlightType.Disabled;
                p.SetHighlight(false, false);
            }
            yield return new WaitForSeconds(3);
            Tests.LogProblems(report, errors, summary);

            Part root = vessel.rootPart;
            List<Part> standing = vessel.parts.Where(p => turrets.Any(t => t.Part == p.partInfo)).ToList();
            var results = new Dictionary<Part, Report.Result>();
            var heads = new Dictionary<Part, Transform>();
            var before = new Dictionary<Part, Vector3>();
            foreach (Part p in standing)
            {
                bool under = root.transform.InverseTransformPoint(p.transform.position).z > 0;
                Report.Result result = report.Add("turret: " + p.partInfo.name + (under ? " under the fuselage" : " on top"));
                results[p] = result;
                heads[p] = null;
                if (p.CrewCapacity > 0) Look(p, under, vessel, report, lines, heads, before, result);
            }
            yield return new WaitForEndOfFrame();
            string sheet = "turrets_" + standing[0].partInfo.name + ".jpg";
            Photo.Views(new List<Part> { root }, Path.Combine(report.Folder, sheet), standing.SelectMany(p => Views(root, p)).ToList());
            summary.Pictures.Add(sheet);
            summary.Notes.Add("pictures, four for each: from the front right, the right side, from behind on the left, from ahead; " + string.Join(", ", standing.Select(p => p.partInfo.name).ToArray()));

            Skirts(vessel.parts, "in flight", summary);
            foreach (Part p in standing.Where(HasSkirt))
            {
                // the gap round the ball from above, or from below under a belly: guns level, then 45 degrees up
                Transform tilt = p.FindModelTransform("pitchTransform");
                Vector3 at = root.transform.InverseTransformPoint(p.transform.position), way = root.transform.InverseTransformDirection(p.transform.up);
                var views = new List<Photo.View> { new Photo.View { From = way + Vector3.up * .5f, At = at, Distance = 2.2f }, new Photo.View { From = way * .7f + Vector3.right, At = at, Distance = 2.2f } };
                foreach (float up in new[] { 0f, 45f })
                {
                    for (int i = 0; i < 10; i++) { if (tilt != null) tilt.localRotation = Quaternion.Euler(-up, 0, 0); yield return null; }
                    if (tilt != null) tilt.localRotation = Quaternion.Euler(-up, 0, 0);
                    yield return new WaitForEndOfFrame();
                    string skirt = "skirt_" + (way.z < 0 ? "top_" : "below_") + up.ToString("0") + ".jpg";
                    Photo.Views(new List<Part> { root }, Path.Combine(report.Folder, skirt), views);
                    summary.Pictures.Add(skirt);
                }
                if (tilt != null) tilt.localRotation = Quaternion.identity;
            }

            // guns to the side, away from each other
            Action aside = () => { foreach (Part p in standing) { Transform yaw = p == null ? null : p.FindModelTransform("yawTransform"); if (yaw != null) yaw.localRotation = Quaternion.Euler(0, 90, 0); } };
            for (int i = 0; i < 30; i++) { aside(); yield return null; }
            foreach (Part p in standing)
            {
                Transform who = heads[p];
                if (who == null) continue;
                // round the turret's own axis: under a belly the gunner looks up to 45 degrees down, so the plain angle between the two looks is smaller
                float turned = Mathf.Abs(Vector3.SignedAngle(Vector3.ProjectOnPlane(before[p], Vector3.up), Vector3.ProjectOnPlane(p.transform.InverseTransformDirection(who.forward), Vector3.up), Vector3.up));
                results[p].Notes.Add("turned by 90 degrees, the gunner turned by " + turned.ToString("0"));
                if (Mathf.Abs(turned - 90) > 6) results[p].Fail("the gunner turned by " + turned.ToString("0") + " degrees when the turret turned by 90");
            }
            aside();
            yield return new WaitForEndOfFrame();
            sheet = "turrets_" + standing[0].partInfo.name + "_turned.jpg";
            Photo.Views(new List<Part> { root }, Path.Combine(report.Folder, sheet), standing.Select(p => Views(root, p)[0]).ToList());
            summary.Pictures.Add(sheet);

            foreach (Part p in node.GetValue("fire") == "false" ? new List<Part>() : standing)
            {
                float began = Time.realtimeSinceStartup;
                errors = report.ErrorCount;
                PartModule gun = p.Modules.Cast<PartModule>().FirstOrDefault(m => m.moduleName == "ModuleWeapon");
                if (gun == null) results[p].Fail("has no gun");
                else yield return FireTests.One(gun, false, aside, report, results[p], alive, 1);
                Tests.LogProblems(report, errors, results[p]);
                results[p].Seconds = Time.realtimeSinceStartup - began;
            }
            report.Write();
        }

        static bool HasSkirt(Part p) { PartModule m = Reach.Module(p, "KerbachTurretFairing"); return m != null && (bool)Reach.Get(m, "skirt"); }

        // On a turret spot the fuselage makes the fairing: a turret adds none of its own, only the ball its skirt.
        static void Skirts(IEnumerable<Part> parts, string when, Report.Result result)
        {
            foreach (Part p in parts.Where(p => Reach.Module(p, "KerbachTurretFairing") != null))
            {
                Func<string, bool> shown = n => p.GetComponentsInChildren<MeshRenderer>(true).Any(m => m.name == n && m.gameObject.activeInHierarchy);
                if (shown("TurretFairing")) result.Fail(p.partInfo.name + " " + when + ": has a fairing of its own on a turret spot");
                if (shown("TurretSkirt") != HasSkirt(p)) result.Fail(p.partInfo.name + " " + when + ": " + (HasSkirt(p) ? "the skirt round the ball is missing" : "has a skirt"));
            }
        }

        // Is the ring of each turret spot just inside its turret's collar? Wider leaves a green gap, narrower lets the collar through the fairing.
        static void Fairings(int count, Report report)
        {
            Part body = EditorLogic.fetch.ship.parts[0];
            PartModule shape = Reach.Module(body, "KerbachProceduralFuselage");
            string[] spots = ((string)Reach.Get(shape, "fittings")).Split('|');
            for (int i = 0; i < count; i++)
            {
                AttachNode at = body.FindAttachNode("mount" + (i + 1));
                Report.Result result = report.Add("fairing on mount" + (i + 1) + ": " + (at.attachedPart == null ? "nothing" : at.attachedPart.partInfo.name));
                if (at.attachedPart == null) { result.Fail("no turret hangs there"); continue; }
                Transform t = at.attachedPart.FindModelTransform("TurretRing") ?? at.attachedPart.FindModelTransform("SperryRing") ?? at.attachedPart.FindModelTransform("Core");
                Transform told = at.attachedPart.FindModelTransform("SpotRing");
                float collar = told != null ? told.localPosition.magnitude : t.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x, ring = float.Parse(spots[i].Split(',')[3], System.Globalization.CultureInfo.InvariantCulture) / 2;
                float off = (at.attachedPart.transform.position - body.transform.TransformPoint(at.position)).magnitude;
                result.Notes.Add("collar " + collar.ToString("0.000") + " m, ring " + ring.ToString("0.000") + " m, turret " + off.ToString("0.000") + " m from its point");
                if (ring > collar || ring < collar - .02f) result.Fail("the ring's radius is " + ring.ToString("0.000") + " m, the collar's " + collar.ToString("0.000") + " m");
                if (off > .01f) result.Fail("the turret stands " + off.ToString("0.000") + " m off its point");
            }
        }

        static void Look(Part p, bool under, Vessel vessel, Report report, int lines, Dictionary<Part, Transform> heads, Dictionary<Part, Vector3> before, Report.Result result)
        {
            heads[p] = null;
            foreach (Renderer r in p.FindModelComponents<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy))
                foreach (Material m in r.sharedMaterials)
                    if (m == null || m.shader == null || m.shader.name.Contains("InternalError")) result.Fail("mesh " + r.name + " has no working material, so it shows pink");
            List<Renderer> glass = p.FindModelComponents<Renderer>().Where(r => (r.name.Contains("DomeGlass") || r.name.Contains("BallGlass")) && r.enabled && r.gameObject.activeInHierarchy).ToList();
            if (glass.Count == 0) result.Fail("no glass is shown");
            else result.Notes.Add("glass: " + string.Join(", ", glass.Select(g => g.name + " with " + g.sharedMaterial.shader.name).Distinct().ToArray()));
            if (p.protoModuleCrew.Count != 1) { result.Fail(p.protoModuleCrew.Count + " kerbals aboard instead of 1"); return; }
            string name = p.protoModuleCrew[0].name;
            int said = report.CrewLines.Skip(lines).Count(l => l == "[KerbachCrew] " + name + " sits in " + p.partInfo.title);
            if (said != 1) result.Fail(name + " was seated " + said + " times as a figure seen from outside");
            Transform holder = p.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "KerbachCrew " + name);
            if (holder == null) { result.Fail("no figure of " + name + " in the turret"); return; }
            heads[p] = holder;
            before[p] = p.transform.InverseTransformDirection(holder.forward);
            float tilt = Vector3.Angle(holder.up, -vessel.ReferenceTransform.forward);
            result.Notes.Add(name + ": the head is up within " + tilt.ToString("0") + " degrees");
            // in the ball the gunner lies back and tilts with the guns
            bool ball = p.FindModelTransform("GunnerSeat") != null;
            if (tilt > (ball ? 60 : 50)) result.Fail(name + " sits upside down or on the side: " + tilt.ToString("0") + " degrees");
            Transform head = holder.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "bn_headPivot_b01");
            if (head == null || glass.Count == 0) return;
            // a ball turret's window is in front of the gunner, so there the whole shell counts
            if (ball) glass = p.FindModelComponents<Renderer>().Where(r => r is MeshRenderer && r.enabled && r.gameObject.activeInHierarchy).ToList();
            // the box round the glass, in the turret's own directions
            Vector3 low = Vector3.one * 99, high = -low;
            foreach (Renderer g in glass)
            {
                Mesh mesh = g.GetComponent<MeshFilter>() == null ? null : g.GetComponent<MeshFilter>().sharedMesh;
                if (mesh == null) continue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = mesh.bounds.center + Vector3.Scale(mesh.bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    corner = p.transform.InverseTransformPoint(g.transform.TransformPoint(corner));
                    low = Vector3.Min(low, corner); high = Vector3.Max(high, corner);
                }
            }
            Vector3 at = p.transform.InverseTransformPoint(head.position);
            result.Notes.Add(string.Format("head at {0}, " + (ball ? "shell" : "glass") + " from {1} to {2} (metres in the turret's own directions, y away from the aircraft)", at.ToString("0.00"), low.ToString("0.00"), high.ToString("0.00")));
            if (at.x < low.x || at.x > high.x || at.z < low.z || at.z > high.z || at.y > high.y || at.y < low.y - 0.15f) result.Fail(name + "'s head is not inside the " + (ball ? "turret" : "glass"));
        }

        // 3 m from the turret's middle, in the fuselage's directions: nose +y, roof -z, right +x
        static Photo.View[] Views(Part root, Part turret)
        {
            Vector3 at = root.transform.InverseTransformPoint(turret.transform.position + turret.transform.up * 0.35f);
            float up = at.z > 0 ? 0.35f : -0.35f;
            return new[] { new Vector3(0.8f, 0.7f, up), new Vector3(1, 0, up / 3), new Vector3(-0.7f, -0.8f, up), new Vector3(0.15f, 1, up * 0.6f) }.Select(d => new Photo.View { From = d, At = at, Distance = 3 }).ToArray();
        }

        static AvailablePart Find(string name)
        {
            AvailablePart part = PartLoader.getPartInfoByName(name.Trim().Replace('_', '.'));
            if (part == null) throw new Exception("no loaded part is called " + name);
            return part;
        }
    }
}
