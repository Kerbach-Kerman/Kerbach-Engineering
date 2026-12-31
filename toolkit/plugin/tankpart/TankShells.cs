// The shells of designed tanks in BDArmory's own list. Weight, speed and charge depend on the design, so each is added when a gun needs it.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BDArmory.Bullets;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public static class TankShells
    {
        /// <summary>The name of this shell in BDArmory's list, where it stands after the call. The same figures always have the same name.</summary>
        public static string Name(TankDesign d, Shell s)
        {
            float mm = (float)d.cal, kg = (float)s.shot, speed = (float)s.speed, filler = (float)s.filler;
            string name = string.Format(CultureInfo.InvariantCulture, "KerbachTank_{0:0}_{1}_{2:0}_{3:0}_{4:0}_{5:0}_{6}", mm, s.kind, speed, kg * 1000, s.pen, filler * 1e4, s.slot);
            if (BulletInfo.bullets == null) BulletInfo.Load();
            if (BulletInfo.bulletNames.Contains(name)) return name;
            bool shaped = s.kind == "heat", bursts = filler > 0;
            // a shaped charge goes through by its charge, everything else by its weight and speed: the factor makes BDArmory's figure at the muzzle the window's
            float factor = shaped ? 1 : Mathf.Clamp((float)s.pen / Mathf.Max(1, Steel(mm, speed, kg)), .05f, 6); string fuze = !bursts ? "None" : shaped || s.kind == "he" ? "Impact" : "Penetrating";
            string color = s.kind == "he" || shaped ? "255, 90, 20, 200" : "255, 225, 150, 200";
            var info = new BulletInfo(name, d.cal.ToString("0", CultureInfo.InvariantCulture) + " mm " + Title(s.kind), mm, speed, kg, shaped ? "Shaped" : bursts ? "Standard" : "None", false, filler, false, false, false, "None", 0, 0, fuze, 0, 0, factor, 1, -1, -1, "AnalyticEstimate", color, color, false);
            foreach (string step in new[] { "ParseTypes", "PreCalcData" }) typeof(BulletInfo).GetMethod(step, BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null).Invoke(info, null);
            BulletInfo.bullets.Add(info); BulletInfo.bulletNames.Add(name); return name;
        }

        public static string Title(string kind) { return TankDesign.The(TankDesign.Shells, kind).title; }

        /// <summary>mm of steel that BDArmory 1.13.1 lets a shot go through at this speed, with a factor of 1 (as in ../gundesign/GunRounds.cs).</summary>
        public static float Steel(float mm, float speed, float kg)
        {
            float length = (kg * 4e5f / (mm * mm * Mathf.PI * 11.34f) + 1) * 10, f = 9.4776185184e-7f * speed * speed, p = (length - mm) * (1 - Mathf.Exp(-f * .656060636f)) * 1.2019093f + mm * 1.77791929f * Mathf.Log(1 + f);
            return length < mm ? p * length / mm : p;
        }

        static readonly Dictionary<int, string> Shared = new Dictionary<int, string> { { 20, "20mmWW2Ammo" }, { 23, "23x152Ammo" }, { 30, "30x90Ammo" }, { 37, "37x145Ammo" }, { 40, "57mmWW2Ammo" }, { 50, "57mmWW2Ammo" }, { 57, "57mmWW2Ammo" }, { 75, "75mmWW2Ammo" }, { 102, "75mmWW2Ammo" }, { 120, "120mmTankAmmo" } };
        /// <summary>What the gun takes: the finished guns' ammunition where the caliber is theirs, else one for each millimetre (Ammo/designed_ammo.cfg and tank_ammo.cfg).</summary>
        public static string Ammo(double cal) { int mm = Mathf.RoundToInt((float)cal); string name; return Shared.TryGetValue(mm, out name) ? name : "Kerbach" + mm * 10 + "Ammo"; }

        /// <summary>The finished guns' sounds by caliber. True: one sound for each shot, not a loop.</summary>
        public static bool Sound(float cal, int era, float rate, out string shot, out string end)
        {
            const string At = "KerbachEngineering/Sounds/gun_";
            if (cal >= 34 || rate < 150) { shot = At + (cal < 45 ? "m4_shot" : cal < 66 ? "big57_shot" : "big75_shot"); end = "BDArmory/Parts/50CalTurret/sounds/turretOverheat"; return true; }
            string gun = cal < 10 ? era == 0 ? "lmg0815" : "browning303" : cal < 14 ? "anm2" : cal < 22 ? "hispano" : era == 4 ? "aden" : "mk108"; shot = At + gun + "_loop"; end = At + gun + "_end"; return false;
        }
    }
}
