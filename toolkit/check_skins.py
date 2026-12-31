"""Checks KerbachEngineering_Skins.cfg and KerbachEngineering_Skins_Weapons.cfg against the files and the other recolor files. Usage: python check_skins.py GameData/KerbachEngineering"""
import sys, re, os, glob
d = sys.argv[1]; t = ''.join(open(f).read() for f in glob.glob(d+'/KerbachEngineering_Skins*.cfg')); rest = ''.join(open(f).read() for f in glob.glob(d+'/*Recolor*.cfg')); bad = []
if t.count('{') != t.count('}'): bad.append('braces')
for x in set(re.findall(r'texture = \w+,(\S+)', t)): os.path.exists(f'{d}/../{x}.png') or bad.append('no picture '+x)
names = lambda s, w: re.findall(w+r'[^{\n]*\n?\{\s*name = (\S+)', s)
for w in ('KSP_TEXTURE_SET', 'KSP_COLOR_PRESET'):
    n = names(t, w)+names(rest, w); bad += [f'{w} twice: {x}' for x in {x for x in n if n.count(x) > 1}]
sets, colors = set(names(t, 'KSP_TEXTURE_SET')), set(names(t+rest, 'KSP_COLOR_PRESET'))
bad += [f'unknown set {x}' for x in re.findall(r'textureSet = (\S+)', t) if x not in sets]+[f'set never offered {x}' for x in sets if f'textureSet = {x}\n' not in t]+[f'unknown color {x}' for x in re.findall(r'(?<!texture)Color = (\S+)', t) if x not in colors]
black = r'PROPERTY\s*\{\s*name = \S+\s+color = ([\d, ]+)\n'          # no decimal point: read as bytes, 1,1,1,1 is black
bad += [f'color without a decimal point: {x}' for x in re.findall(black, t+rest)]
print(len(sets), 'sets,', 'FAULTS: '+'; '.join(bad) if bad else 'all in order'); sys.exit(bool(bad))
