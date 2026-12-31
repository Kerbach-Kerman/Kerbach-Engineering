// Puts the turret and the tracks on a hull in a saved craft. Works on the craft's ConfigNode alone, so tests/AssemblyTests.cs can run it without the game.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>One part to add: part and module name, which joint of the hull and of the part itself, where (in the hull's axes), and the values its module starts with.</summary>
    public class NewPiece { public string part, module, hullNode, node; public Vector3 at, nodeAt, nodeWay; public uint id, persistent; public Dictionary<string, string> values = new Dictionary<string, string>(); }

    public static class TankAssembly
    {
        /// <summary>Returns null, or why it can't be done; the craft is then unchanged.</summary>
        public static string Add(ConfigNode craft, int hull, List<NewPiece> pieces)
        {
            ConfigNode on = craft.GetNodes("PART")[hull]; string[] joints = on.GetValues("attN");
            foreach (NewPiece p in pieces) if (!joints.Any(j => j.StartsWith(p.hullNode + ",Null_0"))) return "Something else is attached where the " + (p.node == "bottom" ? "turret" : "track") + " belongs. Take that off first.";
            Vector3 origin = Vector(on.GetValue("pos")); Quaternion turn = Turn(on.GetValue("rot"));
            foreach (NewPiece p in pieces)
            {
                string name = p.part + "_" + p.id; ConfigNode one = on.CreateCopy();
                foreach (string gone in new[] { "link", "sym", "srfN", "attN", "cData" }) one.RemoveValues(gone);
                foreach (string gone in new[] { "MODULE", "RESOURCE", "VESSELNAMING", "ACTIONS", "EVENTS", "PARTDATA" }) one.RemoveNodes(gone);
                one.SetValue("part", name); one.SetValue("persistentId", p.persistent.ToString(CultureInfo.InvariantCulture), true);
                one.SetValue("pos", Text(origin + turn * p.at)); one.SetValue("attPos", "0,0,0", true); one.SetValue("attPos0", Text(p.at), true); one.SetValue("attRot", "0,0,0,1", true); one.SetValue("attRot0", "0,0,0,1", true); one.SetValue("mir", "1,1,1", true);
                foreach (string size in new[] { "modCost", "modMass" }) one.SetValue(size, "0", true); one.SetValue("modSize", "0,0,0", true); one.SetValue("attm", "0", true);
                string place = "_" + Text(p.nodeAt, "|") + "_" + Text(p.nodeWay, "|"); one.AddValue("attN", p.node + "," + on.GetValue("part") + place + place);
                foreach (string empty in new[] { "EVENTS", "ACTIONS", "PARTDATA" }) one.AddNode(empty);
                ConfigNode module = one.AddNode("MODULE"); module.AddValue("name", p.module); module.AddValue("isEnabled", "True"); foreach (var v in p.values) module.AddValue(v.Key, v.Value);
                foreach (ConfigNode.Value v in on.values) if (v.name == "attN" && v.value.StartsWith(p.hullNode + ",Null_0")) v.value = p.hullNode + "," + name + v.value.Substring((p.hullNode + ",Null_0").Length);
                on.AddValue("link", name); craft.AddNode(one);
            }
            return null;
        }

        static float[] Numbers(string text) { return (text ?? "").Split(',').Select(w => { float n; float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out n); return n; }).ToArray(); }
        static Vector3 Vector(string text) { float[] n = Numbers(text); return n.Length < 3 ? Vector3.zero : new Vector3(n[0], n[1], n[2]); }
        static Quaternion Turn(string text) { float[] n = Numbers(text); return n.Length < 4 ? Quaternion.identity : new Quaternion(n[0], n[1], n[2], n[3]); }
        static string Text(Vector3 v, string between = ",") { return string.Join(between, new[] { v.x, v.y, v.z }.Select(n => n.ToString("R", CultureInfo.InvariantCulture)).ToArray()); }
    }
}
