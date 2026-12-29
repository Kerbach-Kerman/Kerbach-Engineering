// Exchanges one part of a saved craft for another whose attachment points lie elsewhere, such as an engine for a longer one.
// The joint to the part it hangs on stays where it is, and the new part moves. Works on the craft's ConfigNode alone, so tests/EditTests.cs can run it without
// the game. The gun mount has its own simpler version (../guns/GunSwap.cs), because all its guns share one foot.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering
{
    public static class CraftEdit
    {
        /// <summary>One attachment point: where it is in the part, and which way it looks.</summary>
        public struct Joint { public Vector3 at, way; }

        const string Surface = "srfAttach";

        /// <summary>Puts another part in these places. config is the new part's own .cfg. carried: modules whose settings the new part takes over, with the names
        /// of the values that make sense on it. Returns null, or why it can't be done; the craft is then unchanged.</summary>
        public static string Exchange(ConfigNode craft, ICollection<int> places, string newName, ConfigNode config, Dictionary<string, string[]> carried)
        {
            ConfigNode[] parts = craft.GetNodes("PART");
            var above = new Dictionary<string, ConfigNode>();                           // each part's parent
            foreach (ConfigNode part in parts) foreach (string child in part.GetValues("link")) above[child] = part;
            // everything is checked before anything is changed
            var moves = new Dictionary<int, Vector3>();
            foreach (int place in places)
            {
                Vector3 move;
                string problem = Shift(parts[place], above, config, out move);
                if (problem != null) return problem;
                moves[place] = move;
            }
            var names = new Dictionary<string, string>();
            foreach (int place in places)
            {
                string old = parts[place].GetValue("part");
                names[old] = newName + "_" + old.Substring(old.LastIndexOf('_') + 1);
            }
            var inside = new HashSet<ConfigNode>(places.Select(p => parts[p]));
            foreach (int place in places) Move(parts[place], moves[place], above, parts, inside);
            foreach (int place in places) Refit(parts[place], names[parts[place].GetValue("part")], config, carried);
            foreach (ConfigNode part in parts)
                foreach (ConfigNode.Value value in part.values)
                    if (value.name == "link" || value.name == "sym" || value.name == "srfN" || value.name == "attN") value.value = Renamed(value.value, names);
            return null;
        }

        /// <summary>The look the new part will have: the old one's, if it has one of that name, or its usual one.</summary>
        public static string Look(ConfigNode part, ConfigNode config)
        {
            ConfigNode looks = Module(config, "ModulePartVariants");
            if (looks == null) return null;
            ConfigNode old = Module(part, "ModulePartVariants");
            string now = old == null ? null : old.GetValue("selectedVariant");
            if (looks.GetNodes("VARIANT").Any(v => v.GetValue("name") == now)) return now;
            string usual = looks.GetValue("baseVariant");
            ConfigNode first = looks.GetNode("VARIANT");
            return !string.IsNullOrEmpty(usual) ? usual : first == null ? null : first.GetValue("name");
        }

        /// <summary>A part's attachment points in one of its looks: "top", "bottom", ... and "srfAttach".</summary>
        public static Dictionary<string, Joint> Joints(ConfigNode config, string look)
        {
            var joints = new Dictionary<string, Joint>();
            Read(config, joints);
            ConfigNode looks = Module(config, "ModulePartVariants");
            if (looks != null)
                foreach (ConfigNode one in looks.GetNodes("VARIANT"))
                    if (one.GetValue("name") == look && one.HasNode("NODES")) Read(one.GetNode("NODES"), joints);
            return joints;
        }

        static void Read(ConfigNode from, Dictionary<string, Joint> joints)
        {
            foreach (ConfigNode.Value value in from.values)
            {
                string id = value.name == "node_attach" ? Surface : value.name.StartsWith("node_stack_") ? value.name.Substring(11) : null;
                if (id == null) continue;
                float[] n = Numbers(value.value, ',');
                if (n.Length >= 6) joints[id] = new Joint { at = new Vector3(n[0], n[1], n[2]), way = new Vector3(n[3], n[4], n[5]) };
            }
        }

        // how far the new part must move, in its own axes, for the joint in use to stay where it is
        static string Shift(ConfigNode part, Dictionary<string, ConfigNode> above, ConfigNode config, out Vector3 move)
        {
            move = Vector3.zero;
            Dictionary<string, Joint> joints = Joints(config, Look(part, config));
            ConfigNode parent;
            above.TryGetValue(part.GetValue("part"), out parent);
            string parentName = parent == null ? null : parent.GetValue("part");
            string held = null;
            Joint old = new Joint();
            var others = new List<string>();
            foreach (string text in part.GetValues("attN"))
            {
                string id, link; Joint joint;
                Parse(text, out id, out link, out joint);
                if (link == null) continue;
                // a part without a parent is held by the first thing on it
                if (held == null && (parent == null || link == parentName)) { held = id; old = joint; } else others.Add(id);
            }
            if (held == null && parent != null)
            {
                string[] words = (part.GetValue("srfN") ?? "").Split(',');
                if (words.Length < 5) return null;                                      // nothing to hold it by: it stays where it is
                held = Surface; old = new Joint { at = Vector(words[3]), way = Vector(words[4]) };
            }
            if (others.Count > 0) return "Something is attached to its other end. Take that off first.";
            if (held == null) return null;
            Joint now;
            if (!joints.TryGetValue(held, out now) || Vector3.Dot(now.way.normalized, old.way.normalized) < .9f)
                return held == Surface ? "This one hangs from its other side. Take the old one off and place it by hand." : "This one attaches by its other end.";
            move = old.at - now.at;
            return null;
        }

        static void Move(ConfigNode part, Vector3 move, Dictionary<string, ConfigNode> above, ConfigNode[] parts, HashSet<ConfigNode> inside)
        {
            if (move == Vector3.zero) return;
            Vector3 mirror = part.HasValue("mir") ? Vector(part.GetValue("mir")) : Vector3.one;
            move = Vector3.Scale(move, mirror);
            Vector3 world = Turn(part) * move;
            Add(part, "pos", world);
            ConfigNode parent;
            Add(part, "attPos0", above.TryGetValue(part.GetValue("part"), out parent) ? Back(Turn(parent)) * world : world);
            // what hangs on it stays where it is
            var children = new HashSet<string>(part.GetValues("link"));
            foreach (ConfigNode child in parts) if (children.Contains(child.GetValue("part")) && !inside.Contains(child)) Add(child, "attPos0", -move);
        }

        static void Refit(ConfigNode part, string name, ConfigNode config, Dictionary<string, string[]> carried)
        {
            string look = Look(part, config);
            Dictionary<string, Joint> joints = Joints(config, look);
            part.SetValue("part", name);
            foreach (string old in new[] { "modCost", "modMass", "modSize" }) part.RemoveValues(old);       // the game works them out again

            var links = new Dictionary<string, string>();
            foreach (string text in part.GetValues("attN")) { string id, link; Joint joint; Parse(text, out id, out link, out joint); links[id] = link; }
            part.RemoveValues("attN");
            foreach (var joint in joints)
            {
                if (joint.Key == Surface) continue;
                string link;
                links.TryGetValue(joint.Key, out link);
                string place = "_" + Text(joint.Value.at) + "_" + Text(joint.Value.way);
                part.AddValue("attN", joint.Key + "," + (link ?? "Null_0") + place + place);
            }
            Joint side;
            string[] words = (part.GetValue("srfN") ?? "").Split(',');
            if (words.Length >= 6 && joints.TryGetValue(Surface, out side))
            {
                words[3] = words[5] = Text(side.at); words[4] = Text(side.way);
                part.SetValue("srfN", string.Join(",", words));
            }

            var modules = new List<ConfigNode>();
            foreach (ConfigNode module in part.GetNodes("MODULE"))
            {
                string kind = module.GetValue("name");
                string[] values;
                if (!carried.TryGetValue(kind, out values) || Module(config, kind) == null) continue;
                var kept = new ConfigNode("MODULE");
                kept.AddValue("name", kind);
                foreach (string value in values)
                    if (module.HasValue(value) && (value != "selectedVariant" || module.GetValue(value) == look)) kept.AddValue(value, module.GetValue(value));
                if (module.HasNode("ACTIONS")) kept.AddNode(module.GetNode("ACTIONS").CreateCopy());
                modules.Add(kept);
            }
            part.RemoveNodes("MODULE");
            part.RemoveNodes("RESOURCE");
            foreach (ConfigNode module in modules) part.AddNode(module);
            foreach (ConfigNode resource in config.GetNodes("RESOURCE")) part.AddNode(resource.CreateCopy());
        }

        // "bottom,cockpit_42_0|-1|0_0|-1|0_0|-1|0_0|-1|0": the point's name, what is on it (Null_0: nothing), place and direction now, and as in the .cfg
        static void Parse(string text, out string id, out string link, out Joint joint)
        {
            int comma = text.IndexOf(',');
            id = text.Substring(0, comma);
            string[] words = text.Substring(comma + 1).Split('_');
            joint = new Joint();
            int name = Array.FindIndex(words, w => w.Contains("|"));
            if (name < 0) name = words.Length; else if (words.Length > name + 1) joint = new Joint { at = Vector(words[name]), way = Vector(words[name + 1]) };
            link = string.Join("_", words, 0, name);
            if (link == "Null_0" || link == "Null") link = null;
        }

        // the names in "bottom,NAME_0|1|0..." and "srfAttach,NAME,hull,...": whole ones only, engine_4 is not engine_42
        static string Renamed(string value, Dictionary<string, string> names)
        {
            foreach (var name in names)
                for (int at = value.IndexOf(name.Key, StringComparison.Ordinal); at >= 0; at = value.IndexOf(name.Key, at + 1, StringComparison.Ordinal))
                {
                    int end = at + name.Key.Length;
                    if ((at > 0 && value[at - 1] != ',') || (end < value.Length && value[end] != ',' && value[end] != '_')) continue;
                    return value.Substring(0, at) + name.Value + value.Substring(end);
                }
            return value;
        }

        public static ConfigNode Module(ConfigNode part, string name) { return part.GetNodes("MODULE").FirstOrDefault(m => m.GetValue("name") == name); }

        static float[] Numbers(string text, char between)
        {
            return text.Split(between).Select(w => { float n; float.TryParse(w.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out n); return n; }).ToArray();
        }

        static Vector3 Vector(string text) { float[] n = Numbers(text, text.Contains("|") ? '|' : ','); return n.Length < 3 ? Vector3.zero : new Vector3(n[0], n[1], n[2]); }
        static string Text(Vector3 v, string between = "|") { return string.Join(between, new[] { v.x, v.y, v.z }.Select(n => n.ToString("R", CultureInfo.InvariantCulture)).ToArray()); }
        static void Add(ConfigNode part, string name, Vector3 what) { if (part.HasValue(name)) part.SetValue(name, Text(Vector(part.GetValue(name)) + what, ",")); }
        static Quaternion Turn(ConfigNode part) { float[] n = Numbers(part.GetValue("rot") ?? "0,0,0,1", ','); return new Quaternion(n[0], n[1], n[2], n[3]); }
        static Quaternion Back(Quaternion q) { return new Quaternion(-q.x, -q.y, -q.z, q.w); }
    }
}
