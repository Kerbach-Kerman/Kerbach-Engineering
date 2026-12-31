// Three small checks: the crew's portraits, bay doors that must not make the hangar stutter, and the safety check for impossible positions.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class HangarTests
    {
        // on = cockpit; part = others with seats, side by side with it; design = a designed turret as well. All seats taken; one picture with every portrait
        public static IEnumerator Portraits(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            AvailablePart root = GunDesignTests.Info(node.GetValue("on"));
            ConfigNode craft = Tests.OnePartCraft(root, Quaternion.Euler(90, 0, 0));
            int i = 0;
            foreach (string name in node.GetValues("part")) { i++; Tests.Hang(craft, GunDesignTests.Info(name), new Vector3((i % 2 == 0 ? 5f : -5f) * ((i + 1) / 2), 0, 0), name.Contains("turret") ? Quaternion.FromToRotation(Vector3.up, Vector3.back) : Quaternion.identity, null, null); }
            if (node.HasValue("design"))
            {
                i++; string design = GunDesignTests.Read(node.GetValue("design")).ToString();
                GunDesignTests.Settings(Tests.Hang(craft, GunDesignTests.PartOf(design), new Vector3((i % 2 == 0 ? 5f : -5f) * ((i + 1) / 2), 0, 0), Quaternion.FromToRotation(Vector3.up, Vector3.back), null, null), design);
            }
            string file = Path.Combine(report.Folder, "portraits.craft");
            craft.Save(file);
            int errors = report.ErrorCount;
            yield return Scenes.Runway(file, 24, true);
            alive();
            Vessel v = FlightGlobals.ActiveVessel;
            foreach (Part p in v.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            yield return new WaitForSeconds(4);
            yield return new WaitForEndOfFrame();
            var shots = new List<Color32[]>(); int wide = 0, high = 0;
            foreach (Part p in v.parts) foreach (ProtoCrewMember crew in p.protoModuleCrew)
            {
                Kerbal k = crew.KerbalRef;
                string who = p.partInfo.name + ", seat " + (crew.seatIdx + 1) + ": ";
                if (k == null || k.kerbalCam == null || k.avatarTexture == null) { result.Fail(who + "no kerbal, camera or portrait"); continue; }
                Camera camera = k.kerbalCam;
                bool sees = (camera.cullingMask & (1 << 20)) != 0 && (camera.cullingMask & (1 << 16)) != 0;
                if (!sees) result.Fail(who + "the portrait's camera leaves out layer 16 or 20");
                if (camera.nearClipPlane < .28f || camera.nearClipPlane > .42f) result.Fail(who + "the picture begins at " + camera.nearClipPlane.ToString("0.00") + " m instead of .3 to .4");
                RenderTexture was = RenderTexture.active, own = camera.targetTexture;
                camera.targetTexture = k.avatarTexture; camera.Render(); camera.targetTexture = own;
                RenderTexture.active = k.avatarTexture;
                var picture = new Texture2D(k.avatarTexture.width, k.avatarTexture.height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, picture.width, picture.height), 0, 0); picture.Apply();
                RenderTexture.active = was;
                Color32[] all = picture.GetPixels32(); int w = picture.width, h = picture.height, e = w / 10;
                float dark = 1;
                foreach (int x in new[] { 0, w - e }) foreach (int y in new[] { 0, h - e })
                { float sum = 0; for (int a = 0; a < e; a++) for (int b = 0; b < e; b++) { Color32 c = all[(y + b) * w + x + a]; sum += (c.r + c.g + c.b) / 765f; } dark = Mathf.Min(dark, sum / (e * e)); }
                result.Notes.Add("picture " + (shots.Count + 1) + ": " + who + "darkest corner " + dark.ToString("0.00") + ", from " + camera.nearClipPlane.ToString("0.00") + " m");
                if (dark < .02f) result.Fail(who + "a corner of the portrait is black");
                if (wide == 0) { wide = w; high = h; }
                if (w == wide && h == high) shots.Add(all);
                UnityEngine.Object.Destroy(picture);
            }
            if (shots.Count > 0)
            {
                int columns = Mathf.Min(6, shots.Count), rows = (shots.Count + columns - 1) / columns;
                var sheet = new Texture2D(columns * wide, rows * high, TextureFormat.RGB24, false);
                for (int n = 0; n < shots.Count; n++) sheet.SetPixels32(n % columns * wide, (rows - 1 - n / columns) * high, wide, high, shots[n]);
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(report.Folder, "portraits.jpg"), ImageConversion.EncodeToJPG(sheet, 85));
                result.Pictures.Add("portraits.jpg");
                UnityEngine.Object.Destroy(sheet);
            }
            Tests.LogProblems(report, errors, result);
        }

        // craft = path (only read) with a bay, wings and a turret on it: the doors move without a stutter, and neither a root nor a fairing is fitted anew
        public static IEnumerator BayLag(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return new WaitForSecondsRealtime(3);
            List<Part> ship = EditorLogic.fetch.ship.parts;
            PartModule doors = ship.Select(p => Reach.Module(p, "KerbachBayDoors")).FirstOrDefault(m => m != null);
            if (doors == null) { result.Fail("test: the craft has no bay"); yield break; }
            Func<string[]> fits = () => ship.SelectMany(p => new[] { Reach.Module(p, "KerbachProceduralWing"), Reach.Module(p, "KerbachTurretFairing") }).Where(m => m != null).Select(m => m.part.partInfo.name + "=" + (Reach.Get(m, m.moduleName == "KerbachProceduralWing" ? "rootFit" : "fairing") ?? "")).ToArray();
            string[] before = fits();
            float still = 0, moving = 0, worst = 0; int frames = 0;
            for (int i = 0; i < 60; i++) { yield return null; still += Time.unscaledDeltaTime / 60; }
            foreach (string way in new[] { "open", "shut" })
            {
                Reach.Call(doors, "Toggle");
                yield return null;
                for (float from = Time.realtimeSinceStartup; (bool)Reach.Get(doors, "IsMoving") && Time.realtimeSinceStartup - from < 8;) { alive(); yield return null; frames++; moving += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime); }
                yield return new WaitForSecondsRealtime(1.5f);
            }
            moving /= Mathf.Max(1, frames);
            result.Notes.Add(string.Format("{0} parts: a frame takes {1:0} ms at rest, {2:0} ms while the doors move, at most {3:0} ms, {4} frames", ship.Count, still * 1000, moving * 1000, worst * 1000, frames));
            if (moving > still * 1.5f + .01f || worst > .25f) result.Fail(string.Format("the doors slow the hangar down: {0:0} ms a frame instead of {1:0}, at most {2:0}", moving * 1000, still * 1000, worst * 1000));
            string[] after = fits();
            for (int i = 0; i < before.Length; i++) if (before[i] != after[i]) result.Fail("fitted anew when the doors moved: " + before[i].Split('=')[0]);

            foreach (Part p in ship.Where(p => p.partInfo.name.StartsWith("kerbachDesign") && Reach.Module(p, "KerbachTurretFairing") != null))
            {
                string text = (string)Reach.Get(Reach.Module(p, "KerbachTurretFairing"), "fairing") ?? "";
                float[][] places = text.Split(';').Where(t => t.Contains(",")).Select(t => t.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
                if (places.Length == 0) { result.Fail(p.partInfo.name + " has no fairing"); continue; }
                float jump = Enumerable.Range(0, places.Length).Max(i => Mathf.Abs(places[i][1] - places[(i + 1) % places.Length][1]));
                result.Notes.Add(string.Format("{0}: fairing reaches {1:0.000} to {2:0.000} m, neighbours at most {3:0.000} m apart in depth", p.partInfo.name, places.Min(x => x[0]), places.Max(x => x[0]), jump));
                if (jump > .05f) result.Fail(p.partInfo.name + ": a spike in its fairing, " + jump.ToString("0.000") + " m");
                Vector3 at = ship[0].transform.InverseTransformPoint(p.transform.position), up = ship[0].transform.InverseTransformDirection(p.transform.up);
                yield return ShapeTests.Look(report, result, "b17_turret_" + ship.IndexOf(p), new[] { new Photo.View { From = new Vector3(0, 1, 0) + up * .3f, At = at, Distance = 5 }, new Photo.View { From = new Vector3(1, .6f, 0) + up * .2f, At = at, Distance = 5 }, new Photo.View { From = new Vector3(1, 0, 0) - up * .3f, At = at, Distance = 5 } });
            }
            Tests.LogProblems(report, errors, result);
        }

        // turret = design of a ball or dome; gun = design of a gun of another caliber; rounds = the two kinds of the mix. The box keeps its size and the player's mix.
        public static IEnumerator Mix(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            const string Box = "kerbachAmmo.auto";
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart root = GunDesignTests.Info(node.GetValue("on"));
            string turret = GunDesignTests.Read(node.GetValue("turret")).ToString(), gun = GunDesignTests.Read(node.GetValue("gun")).ToString();
            string[] kinds = node.GetValues("rounds");
            Func<Part> box = () => EditorLogic.fetch.ship.parts.First(p => p.partInfo.name == Box);
            Func<Part, string> holds = b => string.Join(", ", b.Resources.Cast<PartResource>().OrderBy(r => r.resourceName, StringComparer.Ordinal).Select(r => r.resourceName + " " + r.amount.ToString("0")).ToArray());
            Func<Part, float> size = b => Mathf.Abs(b.transform.Find("model").localScale.x);
            float should = Mathf.Pow(300 / 23f, 1 / 3f);
            for (int round = 0; round < 2; round++)
            {
                string when = round == 0 ? "turret alone: " : "with a gun and a mix: ";
                ConfigNode craft = Tests.OnePartCraft(root, Quaternion.Euler(90, 0, 0));
                GunDesignTests.Settings(Tests.Hang(craft, GunDesignTests.PartOf(turret), new Vector3(2, 0, 0), Quaternion.FromToRotation(Vector3.up, Vector3.back), null, null), turret);
                if (round == 1) GunDesignTests.Settings(Tests.Hang(craft, GunDesignTests.PartOf(gun), new Vector3(-2, 0, 0), Quaternion.identity, null, null), gun);
                Tests.Hang(craft, PartLoader.getPartInfoByName(Box), new Vector3(0, -2, 0), Quaternion.identity, null, null);
                yield return Tests.Load(craft, root, 3 + round, report, result);
                if (result.Problems.Count > 0) yield break;
                yield return ShapeTests.Settle(alive);
                Reach.Call(Reach.Module(box(), "KerbachAmmoBox"), "Take", 300f, "");
                yield return ShapeTests.Settle(alive);
                string even = holds(box());
                if (round == 0 && (box().Resources.Count != 1 || !box().Resources.Contains(kinds[0]))) result.Fail(when + "the box holds " + even + " instead of " + kinds[0]);
                if (round == 1)
                {
                    Reach.Call(Reach.Module(box(), "KerbachAmmoBox"), "Take", 300f, kinds[0] + ":0.3 " + kinds[1] + ":0.7");
                    yield return ShapeTests.Settle(alive);
                    string mixed = holds(box());
                    Reach.Call(EditorLogic.fetch, "RestoreState", -1);
                    yield return ShapeTests.Settle(alive); yield return ShapeTests.Settle(alive);
                    if (holds(box()) != even) result.Fail(when + "one undo gives " + holds(box()) + " instead of " + even);
                    Reach.Call(Reach.Module(box(), "KerbachAmmoBox"), "Take", 300f, kinds[0] + ":0.3 " + kinds[1] + ":0.7");
                    yield return ShapeTests.Settle(alive);
                    if (holds(box()) != mixed) result.Fail(when + "set again it holds " + holds(box()) + " instead of " + mixed);
                    double all = box().Resources.Cast<PartResource>().Sum(r => r.amount * r.info.density), first = box().Resources.Contains(kinds[0]) ? box().Resources[kinds[0]].amount * box().Resources[kinds[0]].info.density : 0;
                    result.Notes.Add(when + string.Format("{0:0.0} % of the weight is {1}", 100 * first / all, kinds[0]));
                    if (Math.Abs(first / all - .3) > .01) result.Fail(when + "the shares are not 30 and 70 %");
                    Reach.CallStatic(WindowTests.Find("AmmoWindow"), "Open", box());
                    yield return WindowTests.Shoot(report, result, "ammo_window", errors);
                    Reach.CallStatic(WindowTests.Find("AmmoWindow"), "Forget");
                }
                string before = holds(box());
                ConfigNode saved = EditorLogic.fetch.ship.SaveShip();
                yield return ShapeTests.Again(saved, report, result);
                yield return ShapeTests.Settle(alive);
                result.Notes.Add(when + holds(box()) + ", drawn " + size(box()).ToString("0.00") + " times its usual size");
                if (holds(box()) != before) result.Fail(when + "after save and reload " + holds(box()) + " instead of " + before);
                if (Mathf.Abs(size(box()) - should) > .01f) result.Fail(when + "after save and reload it is drawn " + size(box()).ToString("0.00") + " times its usual size instead of " + should.ToString("0.00"));
                if (Reach.Module(box(), "TweakScale") != null) result.Fail("the box has a TweakScale module");
                if (round == 0) continue;
                string file = Path.Combine(report.Folder, "ammo_mix.craft");
                saved.Save(file);
                yield return Scenes.Runway(file, 4, true);
                yield return new WaitForSeconds(2);
                Part flying = FlightGlobals.ActiveVessel.parts.First(p => p.partInfo.name == Box);
                if (holds(flying) != before) result.Fail("on the runway " + holds(flying) + " instead of " + before);
                if (Mathf.Abs(size(flying) - should) > .01f) result.Fail("on the runway it is drawn " + size(flying).ToString("0.00") + " times its usual size");
            }
            Tests.LogProblems(report, errors, result);
        }

        // gun = ball mount. On the closed rear end of a hollow fuselage: a gun point that looks backward, and the joint there is free again without it.
        public static IEnumerator RearEnd(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            const string Module = "KerbachProceduralFuselage";
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            yield return Tests.LoadAlone(PartLoader.getPartInfoByName("kerbachShape.procedural.fuselage"), report, result);
            if (result.Problems.Count > 0) yield break;
            Part body = EditorLogic.fetch.ship.parts[0];
            PartModule shape = Reach.Module(body, Module);
            Reach.Set(shape, "length", 5f);
            ShapeTests.Each(shape, s => { Reach.Set(s, "width", 1.8f); Reach.Set(s, "height", 1.8f); });
            result.Notes.Add("CloseEnd(1): " + Reach.Call(shape, "CloseEnd", 1));
            int number = FittingTests.Add(shape, 1, .5f, .5f, false, true);
            object fitting = Reach.Call(shape, "GetFitting", number);
            Reach.Set(fitting, "end", 1);
            Reach.Call(shape, "SetFitting", number, fitting);
            yield return ShapeTests.Settle(alive);
            foreach (object s in (IEnumerable)Reach.Get(shape, "Spots")) if (!(bool)Reach.Get(s, "fits")) result.Fail("no room for the gun point on the end");
            fitting = Reach.Call(shape, "GetFitting", number);
            string mount = "mount" + Reach.Get(fitting, "mount");
            AttachNode at = body.FindAttachNode(mount), joint = body.FindAttachNode("bottom");
            if (at == null) { result.Fail("no attachment point on the end, " + mount); yield break; }
            result.Notes.Add(string.Format("{0} at {1}, looks {2}; joint of the end: {3}", mount, at.position.ToString("F2"), at.orientation.ToString("F2"), joint == null ? "none" : joint.nodeType.ToString()));
            if (Vector3.Angle(at.orientation, Vector3.down) > 5) result.Fail("the gun point does not look backward");
            if (joint != null && joint.nodeType != AttachNode.NodeType.Dock) result.Fail("the joint of that end can still be snapped to");
            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            Tests.Snap(craft, GunDesignTests.Info(node.GetValue("gun")), mount, at.position, at.orientation, "bottom");
            for (int round = 0; round < 2; round++)
            {
                yield return ShapeTests.Again(craft, report, result);
                if (result.Problems.Count > 0) yield break;
                yield return ShapeTests.Settle(alive);
                body = EditorLogic.fetch.ship.parts[0];
                at = body.FindAttachNode(mount);
                Part gun = at.attachedPart;
                if (gun == null) { result.Fail("the gun is not joined to the end"); yield break; }
                float gap = Vector3.Distance(body.transform.TransformPoint(at.position), gun.transform.TransformPoint(gun.FindAttachNode("bottom").position)), off = Vector3.Angle(gun.FindModelTransform("fireTransform").forward, -body.transform.up);
                result.Notes.Add(string.Format("{0}: gun {1:0.0} mm from its place, {2:0.0} degrees from straight back", round == 0 ? "joined" : "after save and reload", gap * 1000, off));
                if (gap > .01f || off > 5) result.Fail("the gun does not sit straight on the end");
                if (round == 0) { yield return ShapeTests.Look(report, result, "rear_end", new[] { new Photo.View { From = new Vector3(.5f, -1, -.4f) }, new Photo.View { From = Vector3.right } }); craft = EditorLogic.fetch.ship.SaveShip(); }
            }
            shape = Reach.Module(body, Module);
            EditorLogic.DeletePart(body.FindAttachNode(mount).attachedPart);
            yield return ShapeTests.Settle(alive);
            Reach.Call(shape, "RemoveFitting", number);
            yield return ShapeTests.Settle(alive);
            joint = body.FindAttachNode("bottom");
            if (joint == null || joint.nodeType != AttachNode.NodeType.Stack) result.Fail("without the gun point the joint of the end does not come back");
            Tests.LogProblems(report, errors, result);
        }

        // Retracting gear on a round belly: no plate against the skin, down or in.
        public static IEnumerator Gear(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            AvailablePart root = PartLoader.getPartInfoByName("kerbachShape.procedural.fuselage"), info = GunDesignTests.Info(node.GetValue("part"));
            yield return Tests.LoadAlone(root, report, result);
            if (result.Problems.Count > 0) yield break;
            ShapeTests.Each(Reach.Module(EditorLogic.fetch.ship.parts[0], "KerbachProceduralFuselage"), s => { Reach.Set(s, "width", 1.6f); Reach.Set(s, "height", 1.6f); });
            yield return ShapeTests.Settle(alive);
            ConfigNode craft = EditorLogic.fetch.ship.SaveShip();
            Vector3 own = info.partPrefab.srfAttachNode.position;
            Tests.Hang(craft, info, new Vector3(0, 0, .8f) - own, Quaternion.identity, null, null);
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return ShapeTests.Settle(alive);
            Part gear = EditorLogic.fetch.ship.parts[1];
            PartModule module = Reach.Module(gear, "KerbachLandingGear");
            for (int way = 0; way < 2; way++)
            {
                string[] shown = gear.FindModelComponents<MeshRenderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy && r.GetComponent<MeshFilter>() != null && r.GetComponent<MeshFilter>().sharedMesh != null && r.GetComponent<MeshFilter>().sharedMesh.vertexCount > 0).Select(r => r.name).ToArray();
                result.Notes.Add((way == 0 ? "down: " : "in: ") + string.Join(", ", shown));
                if (shown.Contains("Base") || way == 0 && shown.Contains("Tucked")) result.Fail((way == 0 ? "down" : "in") + ": a plate is shown on the skin");
                yield return ShapeTests.Look(report, result, way == 0 ? "gear_down" : "gear_in", new[] { new Photo.View { From = new Vector3(.8f, .3f, .7f) }, new Photo.View { From = Vector3.forward }, new Photo.View { From = Vector3.up } });
                if (way == 0) { Reach.Call(module, "PlayFold"); yield return new WaitForSecondsRealtime((float)Reach.Get(module, "seconds") + 1); }
            }
            Reach.Call(module, "StopPlaying");
            Tests.LogProblems(report, errors, result);
        }

        // craft = path (only read): loads and has its picture taken
        public static IEnumerator See(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            int errors = report.ErrorCount;
            ConfigNode craft = ConfigNode.Load(Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), node.GetValue("craft")));
            if (craft == null) throw new Exception("no such craft: " + node.GetValue("craft"));
            yield return ShapeTests.Again(craft, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return new WaitForSecondsRealtime(2);
            alive();
            yield return ShapeTests.Look(report, result, "look_" + Path.GetFileNameWithoutExtension(node.GetValue("craft")).Replace(' ', '_'), new[] { new Photo.View { From = new Vector3(.8f, .9f, -.5f) }, new Photo.View { From = new Vector3(0, 1, -.1f) }, new Photo.View { From = Vector3.right } });
            Tests.LogProblems(report, errors, result);
        }

        // on = cockpit; part = turret; piece = one of its moving pieces. A miss may end KSP, so this goes last in a run.
        public static IEnumerator Guard(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            yield return Scenes.Editor();
            if (UnityEngine.Object.FindObjectsOfType<MonoBehaviour>().All(b => b.GetType().Name != "HangarGuard")) { result.Fail("the safety check is not running"); yield break; }
            AvailablePart root = GunDesignTests.Info(node.GetValue("on")), info = GunDesignTests.Info(node.GetValue("part"));
            ConfigNode craft = Tests.OnePartCraft(root);
            Tests.Hang(craft, info, new Vector3(3, 0, 0), Quaternion.identity, null, null);
            yield return Tests.Load(craft, root, 2, report, result);
            if (result.Problems.Count > 0) yield break;
            yield return new WaitForSecondsRealtime(1);
            Part loose = EditorLogic.fetch.ship.parts[1];
            EditorLogic.fetch.ship.parts.Remove(loose);
            loose.parent.removeChild(loose);
            loose.parent = null;
            loose.transform.SetParent(null, true);
            yield return new WaitForSecondsRealtime(1);
            var heard = new List<string>();
            Application.LogCallback listen = (text, trace, type) => { if (text.Contains("[KerbachGuard]")) heard.Add(text); };
            Application.logMessageReceived += listen;
            Tests.Afterwards += () => { Application.logMessageReceived -= listen; };
            Transform piece = loose.FindModelTransform(node.GetValue("piece"));
            if (piece == null) result.Fail("test: no piece called " + node.GetValue("piece"));
            const float No = float.NaN;
            foreach (string what in new[] { "position", "turn", "piece's turn" })
            {
                if (what == "piece's turn" && piece == null) continue;
                Vector3 at = loose.transform.position; Quaternion turn = loose.transform.rotation, inside = piece == null ? Quaternion.identity : piece.localRotation;
                int before = heard.Count;
                if (what == "position") loose.transform.position = new Vector3(No, No, No); else if (what == "turn") loose.transform.rotation = new Quaternion(No, No, No, No); else piece.localRotation = new Quaternion(No, No, No, No);
                bool wrong = float.IsNaN(loose.transform.position.x) || float.IsNaN(loose.transform.rotation.x) || piece != null && float.IsNaN(piece.localRotation.x);
                yield return null;
                yield return null;
                float off = Vector3.Distance(at, loose.transform.position), turned = Mathf.Max(Quaternion.Angle(turn, loose.transform.rotation), piece == null ? 0 : Quaternion.Angle(inside, piece.localRotation));
                result.Notes.Add(string.Format("{0}: {1}; two frames later {2:0.000} m and {3:0.0} degrees off; {4} reports", what, wrong ? "became not a number" : "Unity refused the value itself", off, turned, heard.Count - before));
                if (!(off < .01f) || !(turned < .5f)) result.Fail(what + ": not put back");
                if (wrong && !heard.Skip(before).Any(h => h.Contains("IMPOSSIBLE POSITION"))) result.Fail(what + ": no report in the log");
            }
            foreach (string h in heard.Where(h => h.Contains("could not be read") || h.Contains("stopped by its own fault"))) result.Fail(h.Length > 600 ? h.Substring(0, 600) : h);
            if (heard.Count > 0) result.Notes.Add(heard[0]);
            UnityEngine.Object.Destroy(loose.gameObject);
            yield return new WaitForSecondsRealtime(1);
        }
    }
}
