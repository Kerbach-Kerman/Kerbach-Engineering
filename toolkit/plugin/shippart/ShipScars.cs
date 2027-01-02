// What bombs and torpedoes leave on a ship's skin, drawn by the mod's hit marks (../marks, KerbachMarks.dll). Shots need nothing here: that plugin sees them by itself. Without it there are only no marks.
using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace KerbachEngineering
{
    public static class ShipScars
    {
        const float Least = 15;                                 // kg of TNT; the charge of a shell belongs to the shell's own mark
        static MethodInfo lay; static bool looked, told;

        // sides of the whole mark, soot and all, in m; the hole is a bit under half of it. A 500 lb bomb: 5 m; a torpedo with 300 kg: 12. ESTIMATE
        public static void Bomb(KerbachShip ship, Vector3 from, float tnt, bool pierces)
        {
            if (tnt < Least) return; Vector3 p = ship.HullFrame.InverseTransformPoint(from); bool over = -p.z > ship.deck - 2; float side = p.x < 0 ? 1 : -1;       // from above, or against her side; z points down
            Lay(ship, from, ship.HullFrame.TransformDirection(over ? new Vector3(0, 0, 1) : new Vector3(side, 0, 0)), pierces ? 2 : Mathf.Pow(tnt, 1 / 3f), !pierces);
        }
        public static void Torpedo(KerbachShip ship, Vector3 at, float tnt)
        {
            if (tnt < Least) return; float side = ship.HullFrame.InverseTransformPoint(at).x < 0 ? 1 : -1; Lay(ship, at, ship.HullFrame.TransformDirection(new Vector3(side, 0, 0)), 1.8f * Mathf.Pow(tnt, 1 / 3f), true);
        }
        static void Lay(KerbachShip ship, Vector3 at, Vector3 way, float size, bool torn)
        {
            try { if (!looked) { looked = true; Type t = AccessTools.TypeByName("KerbachEngineering.Marks.MarkQueue"); if (t != null) lay = t.GetMethod("Scar", BindingFlags.Public | BindingFlags.Static); } if (lay != null) lay.Invoke(null, new object[] { ship.part, at, way, size, torn }); }
            catch (Exception e) { if (!told) { told = true; Debug.LogWarning("[KerbachShips] a bomb's mark could not be laid: " + e); } }
        }
    }
}
