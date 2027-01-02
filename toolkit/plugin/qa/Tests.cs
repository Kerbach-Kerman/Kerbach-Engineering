// The tests a run.cfg can ask for. A new kind of test: one more case in Start and one coroutine.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

namespace KerbachQA
{
    public static class Tests
    {
        /// <summary>Puts back what a test changed of the player's settings. Done after the test, also if it failed.</summary>
        public static Action Afterwards = () => { };

        public static IEnumerator Start(ConfigNode node, Report.Result result, Report report, Action alive)
        {
            switch (node.GetValue("type"))
            {
                case "parts": return Parts(node, result, report, alive);
                case "bases": return BaseTests.Run(node, result, report, alive);
                case "stand": return FlightTests.Stand(node, result, report, alive);
                case "engines": return FlightTests.Engines(node, result, report, alive);
                case "mount": return MountTests.Run(node, result, report, alive);
                case "fire": return FireTests.Run(node, result, report, alive);
                case "seats": return SeatTests.Run(node, result, report, alive);
                case "flaps": return FlapTests.Run(node, result, report, alive);
                case "windows": return WindowTests.Run(node, result, report, alive);
                case "guns": return GunTests.Run(node, result, report, alive);
                case "radars": return RadarTests.Run(node, result, report, alive);
                case "modules": return ModuleTests.Run(node, result, report, alive);
                case "cowl": return CowlTests.Run(node, result, report, alive);
                case "solid": return SolidTests.Run(node, result, report, alive);
                case "corners": return ShapeTests.Corners(node, result, report, alive);
                case "roots": return ShapeTests.Roots(node, result, report, alive);
                case "flight": return PilotTests.Fly(node, result, report, alive);
                case "bay": return BayTests.Folding(node, result, report, alive);
                case "drops": return BayTests.Craft(node, result, report, alive);
                case "steady": return SteadyTests.Run(node, result, report, alive);
                case "turrets": return TurretTests.Run(node, result, report, alive);
                case "fittings": return FittingTests.Run(node, result, report, alive);
                case "ready": return ReadyTests.Run(node, result, report, alive);
                case "barrels": return BarrelTests.Run(node, result, report, alive);
                case "chooser": return EngineWindowTests.Run(node, result, report, alive);
                case "designer": return DesignerTests.Run(node, result, report, alive);
                case "designer places": return DesignerTests.Places(node, result, report, alive);
                case "designer fits": return DesignerTests.Fits(node, result, report, alive);
                case "designer runs": return DesignerTests.Works(node, result, report, alive);
                case "camouflage": return CamouflageTests.Run(node, result, report, alive);
                case "units": return UnitTests.Run(node, result, report, alive);
                case "fairings": return FairingTests.Run(node, result, report, alive);
                case "launches": return SamTests.Run(node, result, report, alive);
                case "guided": return GuidedTests.Run(node, result, report, alive);
                case "quickload": return QuickloadTests.Run(node, result, report, alive);
                case "setdown": return SetDownTests.Run(node, result, report, alive);
                case "crowd": return CrowdTests.Run(node, result, report, alive);
                case "gun designer": return GunDesignTests.Run(node, result, report, alive);
                case "turret weights": return TurretDesignTests.Weights(node, result, report, alive);
                case "turret window": return TurretDesignTests.Window(node, result, report, alive);
                case "turret designs": return TurretDesignTests.Fight(node, result, report, alive);
                case "climb": return ClimbTests.Run(node, result, report, alive);
                case "tank armor": return TankTests.Armor(node, result, report, alive);
                case "tank tracks": return TankTests.Tracks(node, result, report, alive);
                case "tank designer": return TankDesignTests.Run(node, result, report, alive);
                case "marks": return MarksTests.Run(node, result, report, alive);
                case "floats": return FloatTests.Run(node, result, report, alive);
                case "ship designer": return ShipTests.Designer(node, result, report, alive);
                case "ship dives": return ShipTests.Dives(node, result, report, alive);
                case "ship floats": return ShipTests.Floats(node, result, report, alive);
                case "ship stability": return ShipTests.Stability(node, result, report, alive);
                case "ship stowing": return ShipTests.Stowing(node, result, report, alive);
                case "ship looks": return ShipTests.Looks(node, result, report, alive);
                case "ship burning": return ShipTests.Burning(node, result, report, alive);
                case "ship speed": return ShipTests.Speed(node, result, report, alive);
                case "ship deck": return ShipTests.Deck(node, result, report, alive);
                case "ship guns": return ShipTests.Guns(node, result, report, alive);
                case "ship hits": return ShipTests.Hits(node, result, report, alive);
                case "spinner ring": return DesignerTests.Rings(node, result, report, alive);
                case "portraits": return HangarTests.Portraits(node, result, report, alive);
                case "bay lag": return HangarTests.BayLag(node, result, report, alive);
                case "ammo mix": return HangarTests.Mix(node, result, report, alive);
                case "rear end": return HangarTests.RearEnd(node, result, report, alive);
                case "gear plates": return HangarTests.Gear(node, result, report, alive);
                case "look": return HangarTests.See(node, result, report, alive);
                case "guard": return HangarTests.Guard(node, result, report, alive);
                case "dials": return DialTests.Run(node, result, report, alive);
                default: throw new Exception("unknown test type: " + node.GetValue("type"));
            }
        }

        // Puts each matching part alone in the SPH, in every look, and takes a picture of it.
        // part = pattern with * (several allowed); looks = false for the first look only
        // As if picked up and thrown away. EditorLogic.DeletePart alone fails while no part is in hand (KSP 1.12.5).
        internal static void TakeOff(Part part)
        {
            Reach.Call(EditorLogic.fetch, "detachPart", part);
            EditorLogic.fetch.SetBackup();
            GameEvents.onEditorPartEvent.Fire(ConstructionEventType.PartDeleted, part);
            Reach.Call(EditorLogic.fetch, "deletePart", part, false, false);
        }

        static IEnumerator Parts(ConfigNode node, Report.Result summary, Report report, Action alive)
        {
            List<AvailablePart> parts = Matching(node);
            yield return Scenes.Editor();
            summary.Notes.Add(parts.Count + " parts");
            bool allLooks = node.GetValue("looks") != "false";

            foreach (AvailablePart info in parts)
            {
                alive();
                Report.Result result = report.Add(info.name);
                ScreenMessages.PostScreenMessage("Test run: part " + (parts.IndexOf(info) + 1) + " of " + parts.Count + ". KSP closes itself at the end.", 4f);
                float began = Time.realtimeSinceStartup;
                int errors = report.ErrorCount;

                yield return LoadAlone(info, report, result);
                if (result.Problems.Count > 0) continue;
                Part part = EditorLogic.fetch.ship.parts[0];

                List<string> looks = part.variants == null || !allLooks
                    ? new List<string> { null } : part.variants.variantList.Select(v => v.Name).ToList();
                var paint = new Paint(part);
                List<string> paints = allLooks && paint.Names.Count > 0 ? paint.Names : new List<string> { null };
                var sheet = new Photo.Sheet(paints.Count + (paints.Count > 1 ? 1 : 0), looks.Count);
                result.Notes.Add("rows: " + string.Join(", ", looks.Select(l => l ?? "as it comes").ToArray()));
                result.Notes.Add("columns: " + string.Join(", ", paints.Select(l => l ?? "as it comes").ToArray()) + (paints.Count > 1 ? ", back to the first" : ""));
                for (int row = 0; row < looks.Count; row++)
                {
                    if (looks[row] != null) part.variants.SetVariant(looks[row]);
                    Photo.Look original = null;
                    for (int column = 0; column < paints.Count; column++)
                    {
                        alive();
                        if (paints[column] != null) paint.Set(column);
                        for (int i = 0; i < 3; i++) yield return null;
                        yield return new WaitForEndOfFrame();
                        Photo.Look seen = sheet.Take(part, column, row);
                        string where = (looks[row] ?? "") + (paints[column] == null ? "" : " / " + paints[column]);
                        if (where != "") where += ": ";
                        if (seen.Share < 0.005f) result.Fail(where + "nothing to see in the picture");
                        else if (seen.Brightness < 0.04f) result.Fail(where + "the picture is black");
                        foreach (string m in seen.Problems) result.Fail(where + m);
                        result.Notes.Add(where + string.Format("fills {0:0.0}% of the picture, brightness {1:0.00}", seen.Share * 100, seen.Brightness));
                        if (column == 0) original = seen;
                    }
                    if (paints.Count < 2) continue;
                    // the first paint again must look as it did
                    paint.Set(0);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return new WaitForEndOfFrame();
                    Photo.Look again = sheet.Take(part, paints.Count, row);
                    if (Mathf.Abs(again.Brightness - original.Brightness) > 0.01f || Mathf.Abs(again.Share - original.Share) > 0.005f)
                        result.Fail(string.Format("{0}: back in the first paint, brightness {1:0.00} instead of {2:0.00}", looks[row] ?? "", again.Brightness, original.Brightness));
                }
                if (paints.Count > 1)
                {
                    // the last paint is still there after save and reload
                    paint.Set(paints.Count - 1);
                    for (int i = 0; i < 3; i++) yield return null;
                    yield return Load(EditorLogic.fetch.ship.SaveShip(), info, 1, report, result, part);
                    Part back = EditorLogic.fetch.ship.parts.Count == 0 ? null : EditorLogic.fetch.ship.parts[0];
                    string kept = back == null || back == part ? "nothing" : new Paint(back).Now;
                    if (kept != paints[paints.Count - 1]) result.Fail("after save and reload the paint is " + kept + " instead of " + paints[paints.Count - 1]);
                    else result.Notes.Add("after save and reload still " + kept);
                }
                sheet.Save(Path.Combine(report.Folder, info.name + ".jpg"));
                result.Pictures.Add(info.name + ".jpg");
                LogProblems(report, errors, result);
                result.Seconds = Time.realtimeSinceStartup - began;
                report.Write();
            }
        }

        // The loaded parts whose name fits one of the test's "part" patterns.
        public static List<AvailablePart> Matching(ConfigNode node)
        {
            string pattern = "^(" + string.Join("|", node.GetValues("part")
                .Select(p => Regex.Escape(p.Replace('_', '.')).Replace("\\*", ".*")).ToArray()) + ")$";
            List<AvailablePart> parts = PartLoader.LoadedPartsList
                .Where(p => p.partPrefab != null && Regex.IsMatch(p.name.Replace('_', '.'), pattern)).OrderBy(p => p.name).ToList();
            if (parts.Count == 0) throw new Exception("no loaded part matches " + pattern);
            return parts;
        }

        // Log lines since a test began: our errors and every exception fail it; warnings and other mods' errors are noted.
        public static void LogProblems(Report report, int since, Report.Result result)
        {
            // KSP says this of the crew of the craft before, whenever the test save is made anew;
            // the rest of a craft file made without KSP, whose modules stand in another order; and BDArmory's false alarm for every gun on land or water about to fire at a target that it sees well
            foreach (string e in report.ErrorsSince(since).Where(l => !l.Contains("[Protocrewmember]") && !l.Contains("PartModule indexing mismatch") && !l.Contains("module found at index") && !l.Contains("staleTarget has null entry")).Distinct().Take(10))
                if (e.StartsWith("[Error, ours]") || e.StartsWith("[Exception")) result.Fail(e); else result.Notes.Add(e);
        }

        // Puts one part into the hangar and gives it time to settle.
        public static IEnumerator LoadAlone(AvailablePart info, Report report, Report.Result result)
        {
            yield return Load(OnePartCraft(info), info, 1, report, result);
        }

        public static IEnumerator Load(ConfigNode craft, AvailablePart root, int count, Report report, Report.Result result, Part old = null)
        {
            string file = Path.Combine(report.Folder, "test.craft");
            craft.Save(file);
            EditorLogic.LoadShipFromFile(file);
            for (int i = 0; i < 300 && (!Loaded(root, count) || (!ReferenceEquals(old, null) && EditorLogic.fetch.ship.parts[0] == old)); i++) yield return null;
            if (!Loaded(root, count)) { result.Fail("did not load in the SPH"); yield break; }
            for (int i = 0; i < 30; i++) yield return null;
        }

        static bool Loaded(AvailablePart info, int count)
        {
            ShipConstruct ship = EditorLogic.fetch.ship;
            return ship != null && ship.parts.Count == count && ship.parts[0] != null
                && ship.parts[0].partInfo != null && ship.parts[0].partInfo.name == info.name;
        }

        public static ConfigNode OnePartCraft(AvailablePart info) { return OnePartCraft(info, Quaternion.identity); }

        public static ConfigNode OnePartCraft(AvailablePart info, Quaternion turn)
        {
            ConfigNode craft = Craft();
            AddPart(craft, info, 1, new Vector3(0, 10, 0), turn, Vector3.zero);
            return craft;
        }

        // One part to join to a root: the root's node, the part, the part's own node.
        public class Mount { public string RootNode, PartNode; public AvailablePart Part; public Quaternion Turn; public float[] Aim; }

        // Each part turned as KSP's editor does when it snaps: the shortest turn that makes the two nodes face each other.
        public static ConfigNode MountCraft(AvailablePart root, List<Mount> mounts)
        {
            ConfigNode craft = Craft();
            var middle = new Vector3(0, 10, 0);
            ConfigNode first = AddPart(craft, root, 1, middle);
            for (int i = 0; i < mounts.Count; i++)
            {
                Mount m = mounts[i];
                AttachNode at = root.partPrefab.FindAttachNode(m.RootNode), own = m.Part.partPrefab.FindAttachNode(m.PartNode);
                if (at == null) throw new Exception(root.name + " has no node " + m.RootNode);
                if (own == null) throw new Exception(m.Part.name + " has no node " + m.PartNode);
                m.Turn = Quaternion.FromToRotation(own.orientation.normalized, -at.orientation.normalized);
                ConfigNode part = AddPart(craft, m.Part, i + 2, middle + at.position - m.Turn * own.position, m.Turn, middle);
                first.AddValue("link", Id(m.Part, i + 2));
                first.AddValue("attN", m.RootNode + "," + Id(m.Part, i + 2));
                part.AddValue("attN", m.PartNode + "," + Id(root, 1));
            }
            return craft;
        }

        // BDArmory's weapon manager on the first part's surface: without one on the craft no gun fires.
        public static void AddWeaponManager(ConfigNode craft, AvailablePart root)
        {
            AvailablePart manager = PartLoader.getPartInfoByName("missileController");
            if (manager == null) throw new Exception("BDArmory's weapon manager is not loaded");
            int number = craft.GetNodes("PART").Length + 1;
            var middle = new Vector3(0, 10, 0);
            ConfigNode part = AddPart(craft, manager, number, middle, Quaternion.identity, middle);
            part.SetValue("attm", "1");
            part.AddValue("srfN", "srfAttach," + Id(root, 1));
            craft.GetNode("PART").AddValue("link", Id(manager, number));
        }

        // One more part on the first part of a craft that KSP saved. at and turn are in the first part's own directions.
        // rootNode and partNode: the two nodes that are joined; null: it sits on the surface.
        public static ConfigNode Hang(ConfigNode craft, AvailablePart info, Vector3 at, Quaternion turn, string rootNode, string partNode)
        {
            ConfigNode root = craft.GetNode("PART");
            string id = root.GetValue("part");
            int number = craft.GetNodes("PART").Length + 1;
            Vector3 middle = KSPUtil.ParseVector3(root.GetValue("pos"));
            Quaternion lies = KSPUtil.ParseQuaternion(root.GetValue("rot"));
            ConfigNode part = AddPart(craft, info, number, middle + lies * at, lies * turn, Vector3.zero);
            part.SetValue("attPos0", KSPUtil.WriteVector(at));
            part.SetValue("attRot0", KSPUtil.WriteQuaternion(turn));
            root.AddValue("link", Id(info, number));
            if (rootNode == null)
            {
                part.SetValue("attm", "1");
                part.AddValue("srfN", "srfAttach," + id);
                return part;
            }
            // KSP writes a line for empty nodes too, with Null_0 for the part and then the node's place
            string[] nodes = root.GetValues("attN");
            root.RemoveValues("attN");
            string tail = "";
            foreach (string n in nodes)
                if (n.StartsWith(rootNode + ",")) { if (n.StartsWith(rootNode + ",Null_0")) tail = n.Substring((rootNode + ",Null_0").Length); }
                else root.AddValue("attN", n);
            root.AddValue("attN", rootNode + "," + Id(info, number) + tail);
            part.AddValue("attN", partNode + "," + id);
            return part;
        }

        // Turned as KSP turns a part when it snaps, so that both nodes meet.
        public static ConfigNode Snap(ConfigNode craft, AvailablePart info, string rootNode, Vector3 at, Vector3 way, string partNode, float twist = 0)
        {
            AttachNode own = info.partPrefab.FindAttachNode(partNode);
            if (own == null) throw new Exception(info.name + " has no node " + partNode);
            Quaternion turn = Quaternion.AngleAxis(twist, way) * Quaternion.FromToRotation(own.orientation.normalized, -way.normalized);
            return Hang(craft, info, at - turn * own.position, turn, rootNode, partNode);
        }

        // The second part below the first, joined at the first's bottom node and the second's top node.
        public static ConfigNode PairCraft(AvailablePart upper, AvailablePart lower)
        {
            AttachNode bottom = upper.partPrefab.FindAttachNode("bottom"), top = lower.partPrefab.FindAttachNode("top");
            if (bottom == null || top == null) throw new Exception(upper.name + " and " + lower.name + " have no nodes to join");
            ConfigNode craft = Craft();
            var above = new Vector3(0, 10, 0);
            ConfigNode first = AddPart(craft, upper, 1, above);
            ConfigNode second = AddPart(craft, lower, 2, above + bottom.position - top.position);
            first.AddValue("link", Id(lower, 2));
            first.AddValue("attN", "bottom," + Id(lower, 2));
            second.AddValue("attN", "top," + Id(upper, 1));
            return craft;
        }

        static string Id(AvailablePart info, int number) { return info.name + "_" + (4290000000u + number); }

        static ConfigNode Craft()
        {
            var craft = new ConfigNode();
            craft.AddValue("ship", "KerbachQA");
            craft.AddValue("version", Versioning.GetVersionString());
            craft.AddValue("description", "");
            craft.AddValue("type", "SPH");
            craft.AddValue("size", "1,1,1");
            return craft;
        }

        static ConfigNode AddPart(ConfigNode craft, AvailablePart info, int number, Vector3 at)
        {
            return AddPart(craft, info, number, at, Quaternion.identity, Vector3.zero);
        }

        static ConfigNode AddPart(ConfigNode craft, AvailablePart info, int number, Vector3 at, Quaternion turn, Vector3 parent)
        {
            ConfigNode part = craft.AddNode("PART");
            string position = KSPUtil.WriteVector(at), start = KSPUtil.WriteVector(at - parent), rotation = KSPUtil.WriteQuaternion(turn);
            string[] values = {
                "part", Id(info, number), "partName", "Part", "persistentId", (4290000000u + number).ToString(),
                "pos", position, "attPos", "0,0,0", "attPos0", start,
                "rot", rotation, "attRot", "0,0,0,1", "attRot0", rotation, "mir", "1,1,1",
                "symMethod", "Mirror", "autostrutMode", "Off", "rigidAttachment", "False",
                "istg", "0", "resPri", "0", "dstg", "0", "sidx", "-1", "sqor", "-1", "sepI", "-1",
                "attm", "0", "modCost", "0", "modMass", "0", "modSize", "0,0,0" };
            for (int i = 0; i < values.Length; i += 2) part.AddValue(values[i], values[i + 1]);
            foreach (string n in new[] { "EVENTS", "ACTIONS", "PARTDATA" }) part.AddNode(n);
            return part;
        }
    }

    // The paint choices of a part: Textures Unlimited's KSPTextureSwitch, used without needing that mod to build.
    class Paint
    {
        public readonly List<string> Names = new List<string>();
        readonly List<PartModule> switches = new List<PartModule>();

        public Paint(Part part)
        {
            foreach (PartModule m in part.Modules)
                if (m.moduleName == "KSPTextureSwitch") switches.Add(m);
            if (switches.Count > 0) Names.AddRange(Options(switches[0]));
        }

        static string[] Options(PartModule m)
        {
            var control = m.Fields["currentTextureSet"].uiControlEditor as UI_ChooseOption;
            return control == null || control.options == null ? new string[0] : control.options;
        }

        // The first section's paint.
        public string Now { get { return switches.Count == 0 ? "none" : (string)switches[0].Fields["currentTextureSet"].GetValue(switches[0]); } }

        // The same choice on every painted section of the part.
        public void Set(int index)
        {
            foreach (PartModule m in switches)
            {
                string[] options = Options(m);
                if (index >= options.Length) continue;
                m.Fields["currentTextureSet"].SetValue(options[index], m);
                m.GetType().GetMethod("enableTextureSet").Invoke(m, new object[] { options[index], false, true });
            }
        }
    }
}
