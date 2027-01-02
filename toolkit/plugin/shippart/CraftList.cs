// The player's saved aircraft, as the ship designer's window needs them: size and weight, read from the lines of a .craft file. No calls into the game; tests/ has a craft to read.
using System;
using System.Collections.Generic;
using System.Globalization;
using KerbachEngineering.Design;

namespace KerbachEngineering.Ships
{
    public static class CraftList
    {
        /// <summary>lines: of a craft from the spaceplane hangar. mass: t of a part by its name, without what it holds; density: t a unit. Null if it isn't an aircraft that could ever come aboard.</summary>
        public static Plane Read(IEnumerable<string> lines, string file, Func<string, float> mass, Func<string, float> density)
        {
            string name = file, resource = null; float[] size = null; double tons = 0; int parts = 0, depth = 0;
            foreach (string raw in lines)
            {
                string line = raw.Trim(); if (line == "{") { depth++; continue; } if (line == "}") { depth--; resource = null; continue; }
                int at = line.IndexOf(" = ", StringComparison.Ordinal); if (at < 0) { if (line.EndsWith(" =")) at = line.Length - 2; else continue; } string key = line.Substring(0, at), value = at + 3 <= line.Length ? line.Substring(at + 3) : "";
                if (depth == 0 && key == "ship" && value != "") name = value;
                else if (depth == 0 && key == "size") { string[] w = value.Split(','); size = new float[3]; if (w.Length != 3) return null; for (int i = 0; i < 3; i++) if (!Number(w[i], out size[i])) return null; }
                else if (depth == 1 && key == "part") { parts++; int cut = value.LastIndexOf('_'); tons += mass(cut > 0 ? value.Substring(0, cut) : value); }
                else if (depth == 1 && key == "modMass") { float more; if (Number(value, out more)) tons += more; }
                else if (depth == 2 && key == "name") resource = value;
                else if (depth == 2 && key == "amount" && resource != null) { float units; if (Number(value, out units)) tons += units * density(resource); }
            }
            if (size == null || parts < 2 || tons <= 0 || size[0] < 1 || size[2] < 1 || size[0] > 60 || size[2] > 60 || size[1] > 20 || tons > 200) return null;
            return ShipDesign.Craft(name, Math.Round(size[0], 1), Math.Round(size[1], 1), Math.Round(size[2], 1), Math.Max(.1, Math.Round(tons, 1)));      // the hangar's axes: x across, y up, z along
        }
        static bool Number(string s, out float f) { return float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out f); }
    }
}
