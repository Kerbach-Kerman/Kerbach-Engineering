// WRITTEN BY gun_art.py from gun_bands.py: where things are on kerbach_guns.png (left, top, width, height in pixels). Do not edit.
using System.Collections.Generic;

namespace KerbachEngineering.Design
{
    public static class GunArt
    {
        public const float Size = 2048;
        public static readonly Dictionary<string, float[]> At = new Dictionary<string, float[]> {
            { "disc", new float[] { 1844, 8, 100, 100 } },
            { "mg151_side", new float[] { 8, 746, 760, 212 } },
            { "mg151_top", new float[] { 780, 746, 760, 188 } },
            { "mk108_side", new float[] { 1552, 746, 484, 214 } },
            { "mk108_top", new float[] { 8, 972, 484, 200 } },
            { "anm2_side", new float[] { 504, 972, 606, 165 } },
            { "anm2_top", new float[] { 1122, 972, 606, 84 } },
            { "browning303_side", new float[] { 8, 1184, 455, 145 } },
            { "browning303_top", new float[] { 475, 1184, 455, 68 } },
            { "jacket50", new float[] { 942, 1184, 590, 150 } },
            { "jacket303", new float[] { 8, 1346, 505, 120 } },
            { "t_steel", new float[] { 525, 1346, 512, 100 } },
            { "t_dark", new float[] { 1049, 1346, 512, 100 } },
            { "t_cast", new float[] { 8, 1478, 512, 100 } },
            { "t_iron", new float[] { 532, 1478, 256, 100 } },
            { "belt", new float[] { 800, 1478, 180, 100 } },
            { "steel", new float[] { 992, 1478, 64, 64 } },
            { "iron", new float[] { 1068, 1478, 64, 64 } },
            { "black", new float[] { 1144, 1478, 64, 64 } },
            { "cast", new float[] { 1220, 1478, 64, 64 } },
            { "dark", new float[] { 1296, 1478, 64, 64 } },
            { "brass", new float[] { 1448, 1478, 64, 64 } },
            { "red", new float[] { 1524, 1478, 64, 64 } },
            { "plate", new float[] { 1600, 1478, 64, 64 } },
            { "castplate", new float[] { 1676, 1478, 64, 64 } },
            { "m4_side", new float[] { 426, 1590, 515, 99 } },
            { "drum", new float[] { 953, 1590, 150, 150 } },
            { "jacket99", new float[] { 1115, 1590, 230, 149 } },
            { "spring", new float[] { 1512, 1590, 134, 60 } },
            { "m4_top", new float[] { 738, 1871, 515, 69 } },
            { "olive", new float[] { 1956, 352, 64, 64 } },
        };
    }
}
