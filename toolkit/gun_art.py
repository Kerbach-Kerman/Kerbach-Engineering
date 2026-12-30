"""Writes plugin/gundesign/GunArt.cs: where the designed guns' pieces are on kerbach_guns.png. Usage: python gun_art.py   (after gun_bands.py changed)"""
import os
from gun_bands import RECT, SIZE
want = [k for k in RECT if k.split('_')[0] in ('browning303', 'anm2', 'mg151', 'mk108', 'm4', 't') or k in ('disc', 'jacket50', 'jacket303', 'jacket99', 'belt', 'drum', 'spring', 'steel', 'iron', 'black', 'cast', 'dark', 'brass', 'plate', 'castplate', 'red', 'olive')]
rows = '\n'.join('            { "%s", new float[] { %s } },' % (k, ', '.join(map(str, RECT[k]))) for k in want)
open(os.path.dirname(os.path.abspath(__file__))+'/plugin/gundesign/GunArt.cs', 'w').write(f'''// WRITTEN BY gun_art.py from gun_bands.py: where things are on kerbach_guns.png (left, top, width, height in pixels). Do not edit.
using System.Collections.Generic;

namespace KerbachEngineering.Design
{{
    public static class GunArt
    {{
        public const float Size = {SIZE};
        public static readonly Dictionary<string, float[]> At = new Dictionary<string, float[]> {{
{rows}
        }};
    }}
}}
''')
