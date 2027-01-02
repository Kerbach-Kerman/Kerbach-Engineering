// The rounds of designed guns in BDArmory's own list. A round's caliber, weight and speed depend on the gun, so each is added when a gun needs it.
using System;
using System.Reflection;
using BDArmory.Bullets;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public static class Shells
    {
        /// <summary>The name of this round in BDArmory's list, where it stands after the call. The same figures always have the same name.</summary>
        public static string Name(GunDesign d, string kind)
        {
            GunRound r = d.Round(kind);
            string name = (d.Ship ? "KerbachShip_" : "Kerbach_") + Mathf.RoundToInt(d.cal * 10) + "_" + kind + "_" + Mathf.RoundToInt(r.speed) + "_" + Mathf.RoundToInt(r.filling * 1e5f);
            if (BulletInfo.bullets == null) BulletInfo.Load();
            if (BulletInfo.bulletNames.Contains(name)) return name;
            string color = r.filling > 0 ? "255, 60, 10, 160" : r.burns ? "255, 190, 40, 160" : "255, 235, 170, 140";
            var info = new BulletInfo(name, GunDesign.CaliberName(d.cal) + " " + r.title, d.cal, r.speed, r.kg, r.filling > 0 ? "Standard" : "None", r.burns, r.filling, false, false, false, "None", 0, 0, r.filling > 0 ? "Impact" : "None",
                0, 0, r.pierces, 1, -1, -1, "AnalyticEstimate", color, color, false);
            foreach (string step in new[] { "ParseTypes", "PreCalcData" }) typeof(BulletInfo).GetMethod(step, BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(info, null);
            BulletInfo.bullets.Add(info); BulletInfo.bulletNames.Add(name);
            return name;
        }

        /// <summary>The finished guns' sounds by caliber. True: one sound for each shot, not a loop.</summary>
        public static bool Sound(GunDesign d, out string shot, out string end)
        {
            const string At = "KerbachEngineering/Sounds/gun_";
            if (d.cal >= 34) { shot = At + (d.cal < 45 ? "m4_shot" : d.cal < 66 ? "big57_shot" : "big75_shot"); end = "BDArmory/Parts/50CalTurret/sounds/turretOverheat"; return true; }
            string gun = d.cal < 10 ? d.era == 0 ? "lmg0815" : "browning303" : d.cal < 14 ? "anm2" : d.cal < 22 ? "hispano" : d.era == 4 ? "aden" : "mk108";
            shot = At + gun + "_loop"; end = At + gun + "_end"; return false;
        }
    }
}
