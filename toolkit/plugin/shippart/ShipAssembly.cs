// Puts guns on a ship's deck in a saved craft, and takes them off. Works on the craft's ConfigNode alone, so tests/guns.sh can run it without the game. The guns hang on the hull by its surface: it has no joint for each of them.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    /// <summary>A gun to add. at, turn: in the hull part's axes.</summary>
    public class NewGun { public DeckGun gun; public uint id, persistent; public Vector3 at; public Quaternion turn; public string coat = "", picture = ""; }

    public static class ShipAssembly
    {
        /// <summary>How a gun is turned that looks so many degrees to starboard of ahead. Its own axes: y up, z along the barrels; the hull part's: y ahead, z down.</summary>
        public static Quaternion Facing(float way) { float a = way * Mathf.Deg2Rad; return Quaternion.LookRotation(new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0), new Vector3(0, 0, -1)); }

        /// <summary>hull: which of the craft's parts; off: craft ids of the guns that go. Returns null, or why it can't be done; the craft is then unchanged.</summary>
        public static string Change(ConfigNode craft, int hull, List<uint> off, List<NewGun> guns)
        {
            ConfigNode[] parts = craft.GetNodes("PART"); if (hull < 0 || hull >= parts.Length) return "The ship isn't in the saved craft."; ConfigNode on = parts[hull];
            List<string> gone = parts.Select(p => p.GetValue("part")).Where(n => off.Any(id => n.EndsWith("_" + id.ToString(CultureInfo.InvariantCulture)))).ToList(); if (gone.Count != off.Count) return "A gun isn't in the saved craft."; if (parts.Any(p => gone.Contains(p.GetValue("part")) && p.GetValues("link").Length > 0)) return "Something stands on a gun. Take that off first.";
            List<ConfigNode> stay = parts.Where(p => !gone.Contains(p.GetValue("part"))).ToList(); craft.RemoveNodes("PART");
            foreach (ConfigNode p in stay)
            {
                foreach (string key in new[] { "link", "sym" }) { string[] all = p.GetValues(key); if (!all.Any(gone.Contains)) continue; p.RemoveValues(key); foreach (string one in all) if (!gone.Contains(one)) p.AddValue(key, one); } craft.AddNode(p);
            }
            Vector3 origin = Vector(on.GetValue("pos")); Quaternion turn = Turn(on.GetValue("rot"));
            foreach (NewGun g in guns)
            {
                string name = g.gun.part.Replace('_', '.') + "_" + g.id.ToString(CultureInfo.InvariantCulture); ConfigNode one = on.CreateCopy();
                foreach (string old in new[] { "link", "sym", "srfN", "attN", "cData" }) one.RemoveValues(old); foreach (string old in new[] { "MODULE", "RESOURCE", "VESSELNAMING", "ACTIONS", "EVENTS", "PARTDATA" }) one.RemoveNodes(old);
                one.SetValue("part", name); one.SetValue("persistentId", g.persistent.ToString(CultureInfo.InvariantCulture), true); one.SetValue("pos", Text(origin + turn * g.at)); one.SetValue("rot", Text(turn * g.turn));
                one.SetValue("attPos", "0,0,0", true); one.SetValue("attPos0", Text(g.at), true); one.SetValue("attRot", "0,0,0,1", true); one.SetValue("attRot0", Text(g.turn), true); one.SetValue("mir", "1,1,1", true);
                foreach (string size in new[] { "modCost", "modMass" }) one.SetValue(size, "0", true); one.SetValue("modSize", "0,0,0", true); one.SetValue("attm", "1", true);
                one.AddValue("srfN", "srfAttach," + on.GetValue("part") + ",Hull,0|0|0,0|-1|0,0|0|0"); foreach (string empty in new[] { "EVENTS", "ACTIONS", "PARTDATA" }) one.AddNode(empty);
                ConfigNode module = one.AddNode("MODULE"); foreach (var v in Values(g)) module.AddValue(v.Key, v.Value); on.AddValue("link", name); craft.AddNode(one);
            }
            return null;
        }

        // what KerbachDesignedGun (../gunpart) keeps. asked: its own window stays shut
        static IEnumerable<KeyValuePair<string, string>> Values(NewGun g)
        {
            yield return P("name", "KerbachDesignedGun"); yield return P("isEnabled", "True"); yield return P("design", g.gun.design); yield return P("asked", "True"); yield return P("place", g.gun.place.ToString(CultureInfo.InvariantCulture)); yield return P("port", N(g.gun.port)); yield return P("starboard", N(g.gun.starboard)); yield return P("coat", g.coat); yield return P("picture", g.picture);
        }
        static KeyValuePair<string, string> P(string key, string value) { return new KeyValuePair<string, string>(key, value); }

        static string N(float n) { return n.ToString("R", CultureInfo.InvariantCulture); }
        static float[] Numbers(string text) { return (text ?? "").Split(',').Select(w => { float n; float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out n); return n; }).ToArray(); }
        static Vector3 Vector(string text) { float[] n = Numbers(text); return n.Length < 3 ? Vector3.zero : new Vector3(n[0], n[1], n[2]); }
        static Quaternion Turn(string text) { float[] n = Numbers(text); return n.Length < 4 ? Quaternion.identity : new Quaternion(n[0], n[1], n[2], n[3]); }
        static string Text(Vector3 v) { return N(v.x) + "," + N(v.y) + "," + N(v.z); }
        static string Text(Quaternion q) { return N(q.x) + "," + N(q.y) + "," + N(q.z) + "," + N(q.w); }
    }
}
