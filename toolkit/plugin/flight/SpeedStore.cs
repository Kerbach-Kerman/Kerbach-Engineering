// Where the chosen unit is kept between games: PluginData/speed.cfg, which is the player's own file and not part of the mod.
using System;
using System.IO;
using UnityEngine;

namespace KerbachEngineering
{
    public static partial class SpeedUnits
    {
        static string SavedFile { get { return Path.Combine(KSPUtil.ApplicationRootPath, "GameData/KerbachEngineering/PluginData/speed.cfg"); } }

        static SpeedUnit Load()
        {
            ConfigNode file = File.Exists(SavedFile) ? ConfigNode.Load(SavedFile) : null;
            return Named(file == null ? null : file.GetValue("unit"));
        }

        static void Save(SpeedUnit unit)
        {
            try
            {
                var file = new ConfigNode();
                file.AddValue("unit", LabelOf(unit));
                Directory.CreateDirectory(Path.GetDirectoryName(SavedFile));
                file.Save(SavedFile);
            }
            catch (Exception e) { Debug.LogWarning("[Kerbach Engineering] The speed unit could not be saved: " + e.Message); }
        }
    }
}
