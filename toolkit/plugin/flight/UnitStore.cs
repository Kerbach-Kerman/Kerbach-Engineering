// Where the chosen units are kept between games: PluginData/speed.cfg, which is the player's own file and not part of the mod.
using System;
using System.IO;
using UnityEngine;

namespace KerbachEngineering
{
    static class UnitStore
    {
        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/speed.cfg"); } }

        static ConfigNode Read() { return (File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null) ?? new ConfigNode(); }

        public static string Load(string name) { return Read().GetValue(name); }

        public static void Save(string name, string unit)
        {
            try
            {
                ConfigNode file = Read();                   // the other unit stays as it is
                file.SetValue(name, unit, true);
                Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
                file.Save(SavedFile);
            }
            catch (Exception e) { Debug.LogWarning("[Kerbach Engineering] The unit could not be saved: " + e.Message); }
        }
    }
}
