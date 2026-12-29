"""Takes the wings and fuselages out of finished craft files and writes the list of ready-made shapes that the Shape windows offer:
    python3 toolkit/craft/ready_shapes.py CRAFTFOLDER
writes GameData/KerbachEngineering/Shapes/ready_shapes.cfg. The table below says which part of which craft becomes what; to see a craft's
procedural parts with their numbers: ready_shapes.py CRAFTFOLDER list. A new aircraft needs lines here and no change to the plugin."""
import math, os, re, sys

# aircraft: craft file, fixed tags of era and country as in the parts' .cfg files, words to search by
CRAFT = {
    'Spitfire IX': ('Spitfire IX (Claude sample).craft', 'ke_ww2early ke_uk', 'supermarine fighter british raf'),
    'Beaufighter': ('Beaufighter TF Mk X (Claude sample).craft', 'ke_ww2late ke_uk', 'bristol beau heavy fighter torpedo strike twin british raf'),
    'Lancaster': ('Lancaster B.I (Claude sample).craft', 'ke_ww2late ke_uk', 'avro lanc heavy bomber british raf'),
}
# aircraft, kind, which procedural wing or fuselage in the craft file (counted from 0), title, degrees that the craft tilts the whole wing up (put
# into the ribs here, because the player's wing starts out level), note
SHAPES = [
    ('Spitfire IX', 'Wing', 'wing', 0, 'Spitfire IX wing', 6, ''),
    ('Spitfire IX', 'Tailplane', 'wing', 2, 'Spitfire IX tailplane', 0, ''),
    ('Spitfire IX', 'Fin', 'wing', 4, 'Spitfire IX fin', 0, ''),
    ('Spitfire IX', 'Rear fuselage', 'fuselage', 0, 'Spitfire IX rear fuselage', 0, 'Fits our Spitfire cockpit'),
    ('Spitfire IX', 'Radiator', 'fuselage', 1, 'Spitfire IX radiator', 0, 'A hollow duct, under the wing'),
    ('Beaufighter', 'Wing', 'wing', 0, 'Beaufighter wing', 0, ''),
    ('Beaufighter', 'Tailplane', 'wing', 2, 'Beaufighter tailplane', 10.9, ''),
    ('Beaufighter', 'Fin', 'wing', 4, 'Beaufighter fin', 0, ''),
    ('Beaufighter', 'Rear fuselage', 'fuselage', 0, 'Beaufighter rear fuselage', 0, 'Fits our Beaufighter cockpit'),
    ('Lancaster', 'Wing', 'wing', 0, 'Lancaster wing', 0, ''),
    ('Lancaster', 'Tailplane', 'wing', 2, 'Lancaster tailplane', 0, 'A fin goes on each tip'),
    ('Lancaster', 'Fin', 'wing', 4, 'Lancaster fin', 0, 'One on each tip of the tailplane'),
    ('Lancaster', 'Middle', 'fuselage', 0, 'Lancaster deck above the bomb bay', 0, 'Fits our Lancaster cockpit'),
    ('Lancaster', 'Middle', 'fuselage', 1, 'Lancaster bomb bay', 0, 'Use it on a Procedural Bomb Bay'),
    ('Lancaster', 'Rear fuselage', 'fuselage', 2, 'Lancaster rear fuselage', 0, 'Fits behind deck and bomb bay'),
    ('Lancaster', 'Nacelle', 'fuselage', 4, 'Lancaster inner nacelle', 0, 'For a Merlin, with room for the wheel'),
    ('Lancaster', 'Nacelle', 'fuselage', 6, 'Lancaster outer nacelle', 0, 'For a Merlin'),
]
MOST = 10                                                       # ribs of a wing: 8 between root and tip (MaxCuts in ProceduralWing.cs)
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'GameData', 'KerbachEngineering', 'Shapes', 'ready_shapes.cfg')
num = lambda f: ('%.5f' % f).rstrip('0').rstrip('.') if abs(f) > 5e-6 else '0'


def parts(path):
    """The fields of every procedural wing and fuselage (a bay is one too), in the order of the craft file."""
    found = {'wing': [], 'fuselage': []}
    for text in open(path, encoding='utf-8-sig').read().replace('\r', '').split('\nPART\n')[1:]:
        for kind, module in (('wing', 'KerbachProceduralWing'), ('fuselage', 'KerbachProceduralFuselage')):
            m = re.search(r'\n\t\tname = %s\n(.*?)\n\t\tEVENTS' % module, text, re.S)
            if m: found[kind].append(dict(re.findall(r'^\t\t(\w+) = ?(.*)$', m.group(1), re.M)))
    return found


def fewer(ribs):
    """Leaves out the ribs whose neighbours say nearly the same, until the wing may have them all."""
    while len(ribs) > MOST:
        def loss(i):
            (a, _), (b, _), (c, _) = ribs[i-1:i+2]; t = (b[0]-a[0]) / (c[0]-a[0])
            return sum(abs(b[k] - a[k] - (c[k]-a[k])*t) for k in (1, 2, 3))
        i = min(range(1, len(ribs)-1), key=loss); ribs = ribs[:i] + ribs[i+1:]
    return ribs


def wing(f, tilt):
    span = float(f['span']); ribs = []
    for rib in f['ribs'].split(';'):
        numbers, foil = rib.split('|', 1); ribs.append(([float(n) for n in numbers.split(',')], foil))
    ribs = fewer(ribs); level = span * math.cos(math.radians(tilt))
    for n, _ in ribs: n[3] = n[3] * math.cos(math.radians(tilt)) + n[0] * span * math.sin(math.radians(tilt))
    return [('span', num(level)), ('smooth', f.get('smooth', 'False')), ('roundTip', f.get('roundTip', 'True')), ('ribs', ';'.join(','.join(map(num, n)) + '|' + foil for n, foil in ribs))]


def fuselage(f):
    end = lambda name, at: ':'.join([at, f[name+'Width'], f[name+'Height'], f[name+'Profile'], f[name+'Rake'], f[name+'Side'], f[name+'Up']])
    out = [('length', f['length']), ('smooth', f.get('smooth', 'False')), ('station', end('rear', '0'))]
    out += [('station', s) for s in f.get('cuts', '').split('|') if s] + [('station', end('front', '1'))]
    # a bay is hollow by itself, so only a duct says how thick its wall is
    return out + ([('wall', f['wall'])] if f.get('hollow') == 'True' and float(f['wall']) < .03 else [])


if __name__ == '__main__':
    crafts = {name: parts(os.path.join(sys.argv[1], c[0])) for name, c in CRAFT.items()}
    if sys.argv[2:] == ['list']:
        for name, found in crafts.items():
            for kind, all in found.items():
                for i, f in enumerate(all): print(name, kind, i, {k: v[:60] for k, v in f.items() if k in ('span', 'length', 'frontWidth', 'rearWidth', 'hollow', 'wall', 'ribs')})
        sys.exit()
    text = ['// The ready-made shapes in the windows of the procedural wing and fuselage. Written by toolkit/craft/ready_shapes.py: change that, not this.']
    for craft, kind, what, number, title, tilt, note in SHAPES:
        f = crafts[craft][what][number]
        lines = [('title', title), ('aircraft', craft), ('kind', kind), ('tags', CRAFT[craft][1]), ('words', CRAFT[craft][2])] + ([('note', note)] if note else [])
        text += ['KERBACH_READY_SHAPE', '{'] + ['\t%s = %s' % line for line in lines + (wing(f, tilt) if what == 'wing' else fuselage(f))] + ['}']
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(text) + '\n')
    print(len(SHAPES), 'shapes written')
