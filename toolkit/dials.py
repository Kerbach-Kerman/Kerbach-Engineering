"""Working dials: draws the faces (GameData/KerbachEngineering/Dials/<family>.png) and writes dials.cfg, which KerbachDials.dll reads (plugin/dials).
Usage: python dials.py GameData/KerbachEngineering        (needs numpy, pillow, bpy and io_object_mu)
A cockpit's painted dials are found in its finished models by their place on kerbach_office.png, so no cockpit has to be built again.
New cockpit: one line in COCKPITS. New kind of face: one entry in FAMILIES. guide/cockpits.md, "Working dials"."""
import sys, os, math, collections
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from PIL import Image, ImageDraw, ImageFont

MPH, KMH, FT = .44704, 1/3.6, .3048
# cockpit: family, full-power rpm, {painted dial: the dial shown there instead}
COCKPITS = dict(
    spitfire=('uk', 3000, {}),
    bf109g=('de', 2800, {}),
    camel=('uk_ww1', 1250, {}),
)
WIDE = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
# scale: name, unit, numbers, value of the first and last number (in the plugin's own units), angles (degrees from the top, clockwise), ticks per number, source
R = lambda a, b, s: [str(q) for q in range(a, b+1, s)]
QUARTERS = ['0', '¼', '½', '¾', '1']
FAMILIES = dict(
    uk=dict(font=HERE+'/Michroma-Regular.ttf', east='E',
        airspeed=('AIR SPEED', 'M.P.H.', R(0, 450, 50), 0, 450*MPH, 0, 324, 5, 'airspeed'),
        rpm=('R.P.M.', 'x 100', R(0, 50, 10), 0, 5000, -150, 150, 5, 'rpm'),
        boost=('BOOST', 'LB/SQ IN', R(-8, 20, 4), -8, 20, -150, 150, 4, 'boost'),
        oilpress=('OIL', 'LB/SQ IN', R(0, 150, 50), 0, 1.5, -130, 130, 5, 'oilpress'),
        temp=('RADIATOR', '°C', R(0, 120, 40), 0, 120, -130, 130, 4, 'coolant'),
        fuel=('FUEL', '', QUARTERS, 0, 1, -120, 120, 4, 'fuel'),
        oxygen=('OXYGEN', '', QUARTERS, 0, 1, -120, 120, 5, 'oxygen'),
        volts=('VOLTS', '', R(0, 40, 10), 0, 40, -120, 120, 5, 'volts'),
        climb=('CLIMB', 'x 1000 FT/MIN', ['4', '3', '2', '1', '0', '1', '2', '3', '4'], -4000*FT/60, 4000*FT/60, -240, 60, 5, 'climb'),
        altimeter=('ALTITUDE', 'FEET', ((10000*FT, .46, .075, .12), (1000*FT, .80, .035, .2), (100000*FT, .26, .05, .1)))),
    de=dict(font=WIDE, east='O',
        airspeed=('', 'km/h', R(0, 800, 100), 0, 800*KMH, 0, 320, 5, 'airspeed'),
        rpm=('', 'U/min x 100', R(0, 36, 6), 0, 3600, -150, 150, 6, 'rpm'),
        boost=('', 'ata', ['0,6', '0,8', '1,0', '1,2', '1,4', '1,6', '1,8'], .6, 1.8, -150, 150, 4, 'pressure'),
        oilpress=('Öl', 'kg/cm²', R(0, 15, 5), 0, 1.5, -130, 130, 5, 'oilpress'),
        temp=('Kühlstoff', '°C', R(0, 120, 40), 0, 120, -130, 130, 4, 'coolant'),
        fuel=('Kraftstoff', '', QUARTERS, 0, 1, -120, 120, 4, 'fuel'),
        oxygen=('Sauerstoff', '', QUARTERS, 0, 1, -120, 120, 5, 'oxygen'),
        volts=('Volt', '', R(0, 40, 10), 0, 40, -120, 120, 5, 'volts'),
        climb=('Steigen', 'm/s', ['20', '15', '10', '5', '0', '5', '10', '15', '20'], -20, 20, -240, 60, 5, 'climb'),
        altimeter=('Höhe', 'km', ((10000, .46, .075, .12), (1000, .80, .035, .2)))),
    uk_ww1=dict(font=HERE+'/Michroma-Regular.ttf', east='E',
        airspeed=('AIR SPEED', 'M.P.H.', R(0, 160, 20), 0, 160*MPH, -150, 150, 4, 'airspeed'),
        rpm=('REVS', 'x 100', R(0, 20, 4), 0, 2000, -150, 150, 4, 'rpm'),
        oilpress=('OIL', 'LB/SQ IN', R(0, 60, 20), 0, 1.5, -130, 130, 4, 'oilpress'),
        altimeter=('HEIGHT', 'x 1000 FT', R(0, 20, 2), 0, 20000*FT, -150, 150, 4, 'altitude')),
)
ORDER = 'airspeed horizon climb altimeter compass turn rpm boost oilpress temp fuel clock oxygen volts'.split()      # the cell of each face: four by four; 14 = the compass's turning card, 15 = plain colours
CELL, SIZE = 512, 2048; CARD, PLAIN = 14, 15
IVORY, FACE = (232, 229, 208), (17, 18, 20)
COLOURS = dict(needle=(246, 243, 226), hub=(58, 60, 63), sky=(92, 128, 150), ground=(52, 44, 36), gold=(236, 196, 92), red=(205, 60, 44), ball=(12, 12, 13), dark=(8, 8, 9))

def tidy(v): return f'{v:.5f}'.rstrip('0').rstrip('.') or '0'
class Face:
    """One face, drawn at twice its size."""
    def __init__(s, fam, colour=FACE): s.Z = CELL*2; s.im = Image.new('RGB', (s.Z, s.Z), colour); s.d = ImageDraw.Draw(s.im); s.f = fam['font']; s.fam = fam; s.c = s.r = s.Z/2
    def at(s, a, l): return s.c+s.r*l*math.sin(math.radians(a)), s.c-s.r*l*math.cos(math.radians(a))
    def tick(s, a, big, x=.94): s.d.line([s.at(a, .80 if big else .86), s.at(a, x)], fill=IVORY, width=round(s.Z*(.012 if big else .006)))
    def text(s, x, y, t, size, col=IVORY): s.d.text((x, y), t, font=ImageFont.truetype(WIDE if any(q in t for q in '¼½¾²°') else s.f, int(s.Z*size)), fill=col, anchor='mm')
    def small(s): return s.im.resize((CELL, CELL), Image.LANCZOS)

def draw(kind, fam):
    """The face without its needles, and the lines for the plugin."""
    f = Face(fam); c, r = f.c, f.r; hub = 'disc = 0, 0, .07, hub'; q = fam.get(kind)
    if q and len(q) > 3:
        name, unit, nums, v0, v1, a0, a1, m, source = q; n = len(nums)-1
        for j in range(n*m+1): f.tick(a0+(a1-a0)*j/(n*m), j % m == 0)
        for j, t in enumerate(nums): f.text(*f.at(a0+(a1-a0)*j/n, .63), t, (.062 if len(t) > 2 or n > 8 else .076)*(1.1 if fam['font'] == WIDE else 1))
        side = r*.14 if kind == 'climb' else 0
        f.text(c+side, c-r*.29, name, .038); f.text(c+side, c+r*(.30 if a0 == 0 or kind == 'climb' else .80 if a0 == -150 else .62), unit, .030 if len(unit) > 9 else .038)
        return f, [f'hand = {source}, {tidy(v0)}, {tidy(v1)}, {a0}, {a1}, .80, .040, .2', hub]
    if kind == 'altimeter':
        name, unit, hands = q
        for j in range(50): f.tick(j*7.2, j % 5 == 0)
        for j in range(10): f.text(*f.at(j*36, .64), str(j), .092)
        f.text(c, c-r*.30, name, .038); f.text(c, c+r*.33, unit, .042)
        return f, [f'round = altitude, {tidy(p)}, {l}, {w}, {t}' for p, l, w, t in hands]+[hub]
    if kind == 'clock':
        for j in range(60): f.tick(j*6, j % 5 == 0)
        for j in range(1, 13): f.text(*f.at(j*30, .64), str(j), .075)
        return f, ['round = clock, 43200, .45, .06, .15', 'round = clock, 3600, .78, .035, .2', hub]
    if kind == 'turn':
        for a in (-40, -20, 0, 20, 40): f.tick(a, True)
        f.text(c-r*.62, c-r*.1, 'L', .07); f.text(c+r*.62, c-r*.1, 'R', .07)
        f.d.arc([c-r*.75, c-r*.75, c+r*.75, c+r*.75], 58, 122, fill=(120, 124, 110), width=int(r*.17))
        for a in (171, 189): f.d.line([f.at(a, .56), f.at(a, .77)], fill=FACE, width=round(f.Z*.006))
        return f, ['hand = turn, -6, 6, -40, 40, .76, .05, 0', 'slide = slip, -24, 24, 204, 156, .665, .072, ball', 'disc = 0, 0, .09, hub']
    if kind == 'horizon':
        for a in (-60, -30, 0, 30, 60): f.tick(a, True)
        return f, ['horizon = .78, .017', 'pointer = .78, .10', 'wings = .5, .035, gold']
    if kind == 'compass': return f, [f'card = heading, .92, {CARD}', 'line = 0, .72, 0, .99, .03, red']+(['aeroplane = .42'] if fam is not FAMILIES['uk_ww1'] else [hub])
def card(fam):
    f = Face(fam)
    for j in range(72): f.d.line([f.at(j*5, .84 if j % 6 == 0 else .90), f.at(j*5, .97)], fill=IVORY, width=round(f.Z*(.011 if j % 6 == 0 else .005)))
    for j in range(12):                                     # letters stand upright to the middle, as on a real card
        t = {0: 'N', 3: fam['east'], 6: 'S', 9: 'W'}.get(j, str(j*3)); g = Image.new('L', (f.Z, f.Z), 0); ImageDraw.Draw(g).text((f.c, f.c-f.r*.68), t, font=ImageFont.truetype(fam['font'], int(f.Z*(.085 if j % 3 == 0 else .060))), fill=255, anchor='mm')
        f.im.paste((240, 200, 96) if j == 0 else IVORY, (0, 0), g.rotate(-j*30, Image.BICUBIC))
    return f

def swatch(name): i = list(COLOURS).index(name); return (3*CELL+CELL*(i % 4+.5)/4)/SIZE, 1-(3*CELL+CELL*(i//4+.5)/4)/SIZE

# ---- the painted dials of a finished cockpit
def painted(path):
    """Every painted dial of a model: kind, middle, right, up (Unity's axes, in the mesh's own space) and radius."""
    import bpy                                              # io_object_mu needs it
    from io_object_mu.mu import Mu
    import cockpits as ck
    mu = Mu().read(path); out = []
    def walk(m):
        me = getattr(m, 'shared_mesh', None)
        if me and hasattr(m, 'renderer') and 'office' in mu.textures[mu.materials[m.renderer.materials[0]].textureProperties['_MainTex'].index].name:
            top = list(range(len(me.verts)))
            def root(i):
                while top[i] != i: i = top[i]
                return i
            for s in me.submeshes:
                for a, b, c in s: top[root(a)] = root(b); top[root(c)] = root(b)
            g = collections.defaultdict(list); [g[root(i)].append(i) for i in range(len(me.verts))]
            for vs in g.values():
                u = np.array([me.uvs[i][:2] for i in vs])*ck.SIZE_O; u[:, 1] = ck.SIZE_O-u[:, 1]; lo, hi = u.min(0), u.max(0); mid = (lo+hi)/2
                if mid[1] > 510 or not 150 < hi[0]-lo[0] < 250: continue
                kind = ck.DIALS[int((mid[0]-8)//255)+8*int((mid[1]-8)//255)]
                if kind not in ORDER: continue
                p = np.array([me.verts[i] for i in vs])[:, [0, 2, 1]]; q = (u-mid)/(ck.SIZE_O/2); q[:, 1] *= -1      # io_object_mu swaps y and z
                A, *_ = np.linalg.lstsq(np.c_[q, np.ones(len(q))], p, rcond=None); right, up = A[0]/np.linalg.norm(A[0]), A[1]/np.linalg.norm(A[1])
                assert abs(right@up) < .01, (path, kind, 'a crooked dial'); out.append((kind, p.mean(0), right, up, np.linalg.norm(p-p.mean(0), axis=1).max(), m.transform.name))
        for c in m.children: walk(c)
    walk(mu.obj); return out

def main(mod):
    os.makedirs(mod+'/Dials', exist_ok=True); t = '// Working dials of the cockpits. Written by toolkit/dials.py, read by KerbachDials.dll; without it the painted dials show.\n'
    for name, fam in FAMILIES.items():
        im = Image.new('RGB', (SIZE, SIZE), FACE); put = lambda i, x: im.paste(x, (i % 4*CELL, i//4*CELL)); t += f'KERBACH_DIAL_FAMILY\n{{\n\tname = {name}\n\ttexture = KerbachEngineering/Dials/{name}\n'
        for i, (col, v) in enumerate(COLOURS.items()): im.paste(v, (3*CELL+i % 4*CELL//4, 3*CELL+i//4*CELL//4, 3*CELL+(i % 4+1)*CELL//4, 3*CELL+(i//4+1)*CELL//4)); x, y = swatch(col); t += f'\tcolour = {col}, {x:.5f}, {y:.5f}\n'
        put(CARD, card(fam).small())
        for i, kind in enumerate(ORDER):
            if name == 'uk_ww1' and kind not in fam and kind not in ('compass', 'clock'): continue
            f, lines = draw(kind, fam); put(i, f.small()); t += f'\tFACE\n\t{{\n\t\tname = {kind}\n\t\tcell = {i}\n'+''.join(f'\t\tpart = {q.replace(" = ", ", ", 1)}\n' for q in lines)+'\t}\n'
        im.save(f'{mod}/Dials/{name}.png', optimize=True); t += '}\n'
    for id, (fam, rpm, swap) in COCKPITS.items():
        inside, outside = (painted(f'{mod}/Parts/cockpit_{q}{id}.mu') for q in ('iva_', '')); assert len(inside) == len(outside) > 0
        for a, b in zip(inside, outside): assert a[0] == b[0] and a[5] == b[5] == 'Office' and all(np.abs(a[k]-b[k]).max() < 1e-4 for k in (1, 2, 3, 4)), (id, a, b)
        t += f'KERBACH_DIALS\n{{\n\tcockpit = kerbachCockpit_{id}\n\tfamily = {fam}\n\trpm = {rpm}\n'
        for kind, p, right, up, r, _ in inside:
            kind = swap.get(kind, kind); assert kind in FAMILIES[fam] or kind in ('compass', 'clock') or fam != 'uk_ww1', (id, kind); t += f'\tdial = {kind}, '+', '.join(tidy(v) for v in (*p, *right, *up, r))+'\n'
        t += '}\n'; print(id, len(inside), 'dials')
    open(mod+'/Dials/dials.cfg', 'w', newline='\n').write(t)
if __name__ == '__main__': main(sys.argv[1])
