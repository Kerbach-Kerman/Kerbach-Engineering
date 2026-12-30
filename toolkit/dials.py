"""Working dials: draws all faces into one picture (GameData/KerbachEngineering/Dials/dials.png) and writes dials.cfg, which KerbachDials.dll reads (plugin/dials).
Usage: python dials.py GameData/KerbachEngineering        (needs numpy, pillow, bpy and io_object_mu)
A cockpit's painted dials are found in its finished models by their place on kerbach_office.png, so no cockpit has to be built again.
New cockpit: one line in COCKPITS. New country: its words in WORDS and a line in faces(). guide/cockpits.md, "Working dials"."""
import sys, os, math, collections
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
from PIL import Image, ImageDraw, ImageFont

MPH, KMH, KNOT, FT = .44704, 1/3.6, 1852/3600, .3048; UNIT = dict(mph=MPH, kmh=KMH, kt=KNOT)
LEVEL = dict(horizon='level')                               # no artificial horizon yet: a fore-and-aft level in its place
OLD = dict(horizon='compass', climb='altimeter', altimeter='rpm', compass='clock', turn='temp', clock='fuel', rpm='oilpress', oxygen='blank', volts='blank', boost='blank', oilpress='blank', temp='blank', fuel='blank')      # 1918: six instruments, the other holes closed
# cockpit: words, speed unit, end of the speed scale, engine (inline, radial, jet, rocket, ww1), full-power rpm, {painted dial: what is shown there instead}
COCKPITS = dict(
    spitfire=('uk', 'mph', 450, 'inline', 3000, {}), hurricane=('uk', 'mph', 450, 'inline', 3000, {}), typhoon=('uk', 'mph', 500, 'inline', 3700, {}), mosquito=('uk', 'mph', 450, 'inline', 3000, {}),
    lancaster=('uk', 'mph', 400, 'inline', 3000, {}), halifax=('uk', 'mph', 400, 'radial', 2800, {}), beaufighter=('uk', 'mph', 400, 'radial', 2900, {}), gladiator=('uk', 'mph', 300, 'radial', 2750, {}),
    bulldog=('uk', 'mph', 300, 'radial', 2200, LEVEL), fury=('uk', 'mph', 300, 'inline', 2900, LEVEL), seafury=('uk', 'kt', 450, 'radial', 2700, {}), meteor=('uk', 'kt', 600, 'jet', 14700, {}), hunter=('uk', 'kt', 700, 'jet', 8000, {}),
    camel=('uk', 'mph', 160, 'ww1', 1250, {}), bristolf2b=('uk', 'mph', 160, 'ww1', 2250, {}),
    p40e=('us', 'mph', 500, 'inline', 3000, {}), p51=('us', 'mph', 500, 'inline', 3000, {}), b17g=('us', 'mph', 400, 'radial', 2500, {}), b24j=('us', 'mph', 400, 'radial', 2700, {}), b25j=('us', 'mph', 400, 'radial', 2600, {}), b26=('us', 'mph', 400, 'radial', 2700, {}),
    p12e=('us', 'mph', 300, 'radial', 2200, LEVEL), f4f=('us', 'kt', 400, 'radial', 2700, {}), f4u=('us', 'kt', 450, 'radial', 2700, {}), sbd=('us', 'kt', 400, 'radial', 2350, {}),
    p59=('us', 'mph', 600, 'jet', 16500, {}), p80=('us', 'mph', 600, 'jet', 11750, {}), f86d=('us', 'kt', 700, 'jet', 7950, {}), dh4=('us', 'mph', 160, 'ww1', 1750, {}),
    bf109g=('de', 'kmh', 800, 'inline', 2800, {}), fw190=('de', 'kmh', 800, 'radial', 2700, {}), ju87=('de', 'kmh', 600, 'inline', 2400, {}), ju88=('de', 'kmh', 600, 'inline', 2600, {}), he111=('de', 'kmh', 600, 'inline', 2600, {}),
    he51=('de', 'kmh', 400, 'inline', 1700, LEVEL), hs123=('de', 'kmh', 400, 'radial', 2450, LEVEL), me262=('de', 'kmh', 1000, 'jet', 8700, {}), me163=('de', 'kmh', 1000, 'rocket', 14500, {}), albatros=('de', 'kmh', 250, 'ww1', 1500, {}), dr1=('de', 'kmh', 250, 'ww1', 1250, {}),
    yak9=('su', 'kmh', 800, 'inline', 2700, {}), la5fn=('su', 'kmh', 800, 'radial', 2500, {}), il2=('su', 'kmh', 600, 'inline', 2350, {}), i16=('su', 'kmh', 600, 'radial', 2200, LEVEL), pe2=('su', 'kmh', 800, 'inline', 2700, {}), tu2=('su', 'kmh', 800, 'radial', 2500, {}),
    tb3=('su', 'kmh', 400, 'inline', 1850, LEVEL), mig15=('su', 'kmh', 1000, 'jet', 11560, {}),
    a6m2=('jp', 'kt', 400, 'radial', 2550, {}), g4m=('jp', 'kt', 300, 'radial', 2450, {}),
    leo451=('fr', 'kmh', 600, 'radial', 2400, {}), spad13=('fr', 'kmh', 250, 'ww1', 2100, OLD), cr42=('it', 'kmh', 600, 'radial', 2520, LEVEL), sm79=('it', 'kmh', 600, 'radial', 2300, {}),
)
MICHROMA, WIDE, KANJI = HERE+'/Michroma-Regular.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/opentype/ipafont-gothic/ipagp.ttf'
Q = ['0', '¼', '½', '¾', '1']; R = lambda a, b, s: [str(q) for q in range(a, b+1, s)]
Words = collections.namedtuple('Words', 'font winds speed kmh height feet climb revs boost oil water head tail gas air volts oiltemp pump level pitch')
WORDS = dict(
    uk=Words(MICHROMA, 'NESW', 'AIR SPEED', 'km/h', 'ALTITUDE', 'FEET', 'CLIMB', 'R.P.M.', 'BOOST', 'OIL', 'RADIATOR', 'CYLINDER', 'JET PIPE', 'FUEL', 'OXYGEN', 'VOLTS', 'OIL TEMP', '', 'LEVEL', 'DIVE'),
    us=Words(MICHROMA, 'NESW', 'AIR SPEED', 'km/h', 'ALTITUDE', 'FEET', 'CLIMB', 'R.P.M.', 'MANIFOLD', 'OIL', 'COOLANT', 'CYLINDER', 'TAIL PIPE', 'FUEL', 'OXYGEN', 'VOLTS', 'OIL TEMP', '', 'LEVEL', 'DIVE'),
    de=Words(WIDE, 'NOSW', '', 'km/h', 'Höhe', 'km', 'Steigen', 'U/min', '', 'Öl', 'Kühlstoff', 'Zylinder', 'Abgas', 'Kraftstoff', 'Sauerstoff', 'Volt', 'Öl', 'Schub', 'Neigung', ''),
    su=Words(WIDE, 'СВЮЗ', 'СКОРОСТЬ', 'КМ/ЧАС', 'ВЫСОТА', 'КМ', 'М/СЕК', 'ОБ/МИН', 'НАДДУВ', 'МАСЛО', 'ВОДА', 'ЦИЛИНДР', 'ГАЗ', 'БЕНЗИН', 'КИСЛОРОД', 'ВОЛЬТ', 'МАСЛО', '', 'УКЛОН', ''),
    jp=Words(WIDE, 'NESW', '速度', 'km/h', '高度', 'km', '昇降', '回転', '吸気圧', '油圧', '水温', '筒温', '排気', '燃料', '酸素', '電圧', '油温', '', '傾斜', ''),
    fr=Words(WIDE, 'NESO', 'VITESSE', 'km/h', 'ALTITUDE', 'km', 'MONTÉE', 'tr/min', 'ADMISSION', 'HUILE', 'EAU', 'CYLINDRE', 'TUYÈRE', 'ESSENCE', 'OXYGÈNE', 'VOLTS', 'HUILE', '', 'PENTE', ''),
    it=Words(WIDE, 'NESO', 'VELOCITÀ', 'km/h', 'QUOTA', 'km', 'SALITA', 'giri/min', 'PRESSIONE', 'OLIO', 'ACQUA', 'CILINDRI', 'SCARICO', 'BENZINA', 'OSSIGENO', 'VOLT', 'OLIO', '', 'ASSETTO', ''),
)
def faces(words, unit, end, engine, rpm):
    """The faces of one cockpit. A scale: ('scale', font, name, unit, numbers, first and last value in the plugin's units, first and last angle clockwise from the top, ticks per number, reading)."""
    w = WORDS[words]; feet = words in ('uk', 'us'); jet = engine in ('jet', 'rocket'); S = lambda *a: ('scale', w.font)+a; ww1 = engine == 'ww1'
    step = 50 if end in (250, 300, 400, 450) else 20 if end == 160 else 100; sweep = (-150, 150) if ww1 else (0, 324)
    hot = ('°C', R(0, 120, 40), 0, 120, -130, 130, 4, 'coolant')
    f = dict(airspeed=S(w.speed, dict(mph='M.P.H.', kt='KNOTS', kmh=w.kmh)[unit], R(0, end, step), 0, end*UNIT[unit], *sweep, 10 if end == 500 else 5, 'airspeed'),
        altimeter=S(w.height, 'x 1000 FT', R(0, 20, 2), 0, 20000*FT, -150, 150, 4, 'altitude') if ww1 and feet else S(w.height, 'km', R(0, 8, 1), 0, 8000, -150, 150, 5, 'altitude') if ww1 else
            ('round', w.font, w.height, w.feet, ((10000*FT, .46, .075, .12), (1000*FT, .80, .035, .2), (100000*FT, .26, .05, .1)) if feet else ((10000, .46, .075, .12), (1000, .80, .035, .2))),
        climb=S(w.climb, 'x 1000 FT/MIN', ['4', '3', '2', '1', '0', '1', '2', '3', '4'], -4000*FT/60, 4000*FT/60, -240, 60, 5, 'climb') if feet else S('' if words == 'su' else w.climb, w.climb if words == 'su' else 'm/s', ['20', '15', '10', '5', '0', '5', '10', '15', '20'], -20, 20, -240, 60, 5, 'climb'),
        rpm=S(w.revs, 'x 100', R(0, 24, 4), 0, 2400, -150, 150, 4, 'rpm') if ww1 else S(w.revs, 'x 1000', *((R(0, 20, 4), 0, 20000) if rpm > 10000 else (R(0, 10, 2), 0, 10000)), -150, 150, 4, 'rpm') if jet else S(w.revs, 'x 100', *((R(0, 50, 10), 0, 5000, -150, 150, 5) if feet else (R(0, 36, 6), 0, 3600, -150, 150, 6)), 'rpm'),
        boost=S(w.pump, 'kg/cm²', R(0, 24, 6), 0, 1.2, -130, 130, 6, 'power') if engine == 'rocket' else S(w.tail, '°C', R(0, 800, 200), 0, 800, -130, 130, 4, 'exhaust') if jet else S(w.boost, 'LB/SQ IN', R(-8, 20, 4), -8, 20, -150, 150, 4, 'boost') if words == 'uk' else
            S(w.boost, 'IN. HG', R(10, 70, 10), 10/29.92, 70/29.92, -150, 150, 5, 'pressure') if words == 'us' else S('', 'ata', ['0,6', '0,8', '1,0', '1,2', '1,4', '1,6', '1,8'], .6, 1.8, -150, 150, 4, 'pressure') if words == 'de' else
            S(w.boost, 'cm', ['-40', '-20', '0', '+20', '+40'], 1-40/76, 1+40/76, -130, 130, 4, 'pressure') if words == 'jp' else S(w.boost, 'mm' if words != 'su' else 'ММ', R(400, 1200, 200), 400/760, 1200/760, -130, 130, 4, 'pressure'),
        oilpress=S(w.oil, 'LB/SQ IN', *((R(0, 60, 20), 0, 1.5, -130, 130, 4) if ww1 else (R(0, 150, 50), 0, 1.5, -130, 130, 5)), 'oilpress') if feet else S(w.oil, 'kg/cm²', R(0, 15, 5), 0, 1.5, -130, 130, 5, 'oilpress'),
        temp=S(w.oiltemp, *hot) if jet else S(w.head, '°C', R(0, 300, 100), 0, 300, -130, 130, 5, 'cylinder') if engine == 'radial' else S(w.water, *hot),
        fuel=S(w.gas, '', Q, 0, 1, -120, 120, 4, 'fuel'), oxygen=S(w.air, '', Q, 0, 1, -120, 120, 5, 'oxygen'), volts=S(w.volts, '', R(0, 40, 10), 0, 40, -120, 120, 5, 'volts'),
        horizon=('horizon',), turn=('turn', w.font), clock=('clock', w.font), compass=('compass', w.font, w.winds, not ww1), blank=('blank',),
        level=S(w.level, '°', ['30', '20', '10', '0', '10', '20', '30'], -30, 30, -150, 150, 5, 'pitch'))
    return f

BIG, SMALL, SIZE = 448, 224, 4096                           # 81 places on the picture: a main instrument gets one, the others a quarter
MAIN = 'airspeed altimeter climb horizon turn card'.split()       # a compass's own face is plain, its card is what is read
IVORY, FACE = (232, 229, 208), (17, 18, 20)
COLOURS = dict(needle=(246, 243, 226), hub=(58, 60, 63), sky=(92, 128, 150), ground=(52, 44, 36), gold=(236, 196, 92), red=(205, 60, 44), ball=(12, 12, 13), dark=(8, 8, 9))

def tidy(v): return f'{v:.5f}'.rstrip('0').rstrip('.') or '0'
class Face:
    """One face, drawn large."""
    def __init__(s, font=MICHROMA): s.Z = 1024; s.im = Image.new('RGB', (s.Z, s.Z), FACE); s.d = ImageDraw.Draw(s.im); s.f = font; s.c = s.r = s.Z/2
    def at(s, a, l): return s.c+s.r*l*math.sin(math.radians(a)), s.c-s.r*l*math.cos(math.radians(a))
    def tick(s, a, big, x=.94): s.d.line([s.at(a, .80 if big else .86), s.at(a, x)], fill=IVORY, width=round(s.Z*(.012 if big else .006)))
    def text(s, x, y, t, size, col=IVORY, widest=.62):
        name = KANJI if any(ord(q) > 0x3000 for q in t) else WIDE if any(ord(q) > 126 for q in t) else s.f; z = int(s.Z*size*(1.4 if name == KANJI else 1)); font = ImageFont.truetype(name, z)
        if font.getlength(t) > widest*s.r: font = ImageFont.truetype(name, int(z*widest*s.r/font.getlength(t)))
        s.d.text((x, y), t, font=font, fill=col, anchor='mm', stroke_width=2 if name == KANJI else 0, stroke_fill=col)

def draw(q):
    """A face without its needles, and the lines for the plugin."""
    kind = q[0]; f = Face(q[1] if len(q) > 1 else MICHROMA); c, r = f.c, f.r; hub = 'disc = 0, 0, .07, hub'
    if kind == 'scale':
        name, unit, nums, v0, v1, a0, a1, m, source = q[2:]; n = len(nums)-1; twin = source == 'climb'
        for j in range(n*m+1): f.tick(a0+(a1-a0)*j/(n*m), j % m == 0)
        for j, t in enumerate(nums): f.text(*f.at(a0+(a1-a0)*j/n, .63), t, (.062 if len(t) > 2 or n > 8 else .076)*(1.1 if f.f == WIDE else 1))
        side = r*.14 if twin else 0
        f.text(c+side, c-r*.29, name, .040); f.text(c+side, c+r*(.30 if a0 == 0 or twin else .80 if a0 == -150 else .62), unit, .040, widest=.5 if twin else .36 if a0 == -150 else .62)
        return f, [f'hand = {source}, {tidy(v0)}, {tidy(v1)}, {a0}, {a1}, .80, .040, .2', hub]
    if kind == 'round':
        name, unit, hands = q[2:]
        for j in range(50): f.tick(j*7.2, j % 5 == 0)
        for j in range(10): f.text(*f.at(j*36, .64), str(j), .092)
        f.text(c, c-r*.30, name, .040); f.text(c, c+r*.33, unit, .042)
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
    if kind == 'compass': return f, ['card = heading, .92, CARD', 'line = 0, .72, 0, .99, .03, red', 'aeroplane = .42' if q[3] else hub]
    if kind == 'blank':                                     # a cover plate with four screws
        f.d.ellipse([0, 0, f.Z, f.Z], fill=(34, 35, 37)); [(f.d.ellipse([x-34, y-34, x+34, y+34], fill=(104, 106, 108)), f.d.line([x-22, y-14, x+22, y+14], fill=(30, 30, 32), width=9)) for x, y in (f.at(a, .68) for a in (45, 135, 225, 315))]; return f, []
    if kind == 'card':
        for j in range(72): f.d.line([f.at(j*5, .84 if j % 6 == 0 else .90), f.at(j*5, .97)], fill=IVORY, width=round(f.Z*(.011 if j % 6 == 0 else .005)))
        for j in range(12):                                 # letters stand upright to the middle, as on a real card
            t = q[2][j//3] if j % 3 == 0 else str(j*3); font = f.f if ord(t[0]) < 127 else WIDE; g = Image.new('L', (f.Z, f.Z), 0); ImageDraw.Draw(g).text((c, c-r*.68), t, font=ImageFont.truetype(font, int(f.Z*(.085 if j % 3 == 0 else .060))), fill=255, anchor='mm')
            f.im.paste((240, 200, 96) if j == 0 else IVORY, (0, 0), g.rotate(-j*30, Image.BICUBIC))
        return f, []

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
                if kind in ('switches', 'card'): continue
                p = np.array([me.verts[i] for i in vs])[:, [0, 2, 1]]; q = (u-mid)/(ck.SIZE_O/2); q[:, 1] *= -1      # io_object_mu swaps y and z
                A, *_ = np.linalg.lstsq(np.c_[q, np.ones(len(q))], p, rcond=None); right, up = A[0]/np.linalg.norm(A[0]), A[1]/np.linalg.norm(A[1])
                assert abs(right@up) < .01, (path, kind, 'a crooked dial'); out.append((kind, p.mean(0), right, up, np.linalg.norm(p-p.mean(0), axis=1).max(), m.transform.name))
        for c in m.children: walk(c)
    walk(mu.obj); return out

def gauges(found):
    """Which of several dials of a kind a dial is: i of n, from the left as the reader sees them. Dials on one panel less than 30 cm apart belong together; the plugin shares the engines out among them."""
    n = len(found); group = list(range(n))
    for i in range(n):
        for j in range(i):
            a, b = found[i], found[j]; d = a[1]-b[1]
            if a[0] == b[0] and a[2]@b[2] > .9 and abs(np.cross(a[2], a[3])@d) < .05 and np.linalg.norm(d) < .30: old, new = group[i], group[j]; group = [new if g == old else g for g in group]
    out = []
    for i in range(n):
        same = sorted((k for k in range(n) if group[k] == group[i]), key=lambda k: (round(float(found[k][1]@found[k][2]), 2), -float(found[k][1]@found[k][3]))); out.append((same.index(i), len(same)))
    return out

def main(mod):
    os.makedirs(mod+'/Dials', exist_ok=True); used = {}; panels = ''            # used: a face's description and its name; equal faces are drawn once
    def name(kind, q):
        if q not in used: used[q] = f'{kind}{sum(1 for v in used.values() if v.rstrip("0123456789") == kind)+1}'
        return used[q]
    solid = lambda q: tuple(solid(v) if isinstance(v, (list, tuple)) else v for v in q)
    for id, (words, unit, end, engine, rpm, swap) in COCKPITS.items():
        inside, outside = (painted(f'{mod}/Parts/cockpit_{q}{id}.mu') for q in ('iva_', '')); assert len(inside) == len(outside) > 0
        for a, b in zip(inside, outside): assert a[0] == b[0] and a[5] == b[5] == 'Office' and all(np.abs(a[k]-b[k]).max() < 1e-4 for k in (1, 2, 3, 4)), (id, a, b)
        F = {k: solid(v) for k, v in faces(words, unit, end, engine, rpm).items()}
        panels += f'KERBACH_DIALS\n{{\n\tcockpit = kerbachCockpit_{id}\n\trpm = {rpm}\n'
        found = [(swap.get(kind, kind),)+tuple(rest) for kind, *rest in inside]
        for (kind, p, right, up, r, _), (i, n) in zip(found, gauges(found)):
            assert kind not in ('horizon', 'turn', 'level') or right[0] > .99, (id, kind, 'reads the wrong way round'); q = F[kind]
            if kind == 'compass': name('card', ('card',)+q[1:3])
            panels += f'\tdial = {name(kind, q)}, '+', '.join(tidy(v) for v in (*p, *right, *up, r))+f', {i}, {n}\n'
        panels += '}\n'
    im = Image.new('RGB', (SIZE, SIZE), FACE); grid = [(x, y) for y in range(0, SIZE-BIG+1, BIG) for x in range(0, SIZE-BIG+1, BIG)]; free = []; place = {}
    for q, nm in sorted(used.items(), key=lambda v: v[1].rstrip('0123456789') not in MAIN):
        size = BIG if nm.rstrip('0123456789') in MAIN else SMALL
        if size == SMALL and not free: x, y = grid.pop(0); free = [(x+a, y+b) for b in (0, SMALL) for a in (0, SMALL)]
        x, y = grid.pop(0) if size == BIG else free.pop(0); f, lines = draw(q); im.paste(f.im.resize((size, size), Image.LANCZOS), (x, y)); place[nm] = (f'{(x+size/2)/SIZE:.6f}, {1-(y+size/2)/SIZE:.6f}, {size/2/SIZE:.6f}', lines, q)
    t = '// Working dials of the cockpits. Written by toolkit/dials.py, read by KerbachDials.dll; without it the painted dials show.\nKERBACH_DIAL_FACES\n{\n\ttexture = KerbachEngineering/Dials/dials\n'
    x0, y0 = free.pop(0) if free else grid.pop(0)
    for i, (col, v) in enumerate(COLOURS.items()): x, y = x0+i % 4*56, y0+i//4*56; im.paste(v, (x, y, x+56, y+56)); t += f'\tcolour = {col}, {(x+28)/SIZE:.6f}, {1-(y+28)/SIZE:.6f}\n'
    for nm, (at, lines, q) in place.items():
        if q[0] == 'card': continue
        t += f'\tFACE\n\t{{\n\t\tname = {nm}\n\t\tplace = {at}\n'+''.join(f'\t\tpart = {l.replace(" = ", ", ", 1).replace("CARD", place[used[("card",)+q[1:3]]][0] if q[0] == "compass" else "")}\n' for l in lines)+'\t}\n'
    im.save(f'{mod}/Dials/dials.png', optimize=True); open(mod+'/Dials/dials.cfg', 'w', newline='\n').write(t+'}\n'+panels)
    print(len(COCKPITS), 'cockpits,', panels.count('dial ='), 'dials,', len(place), 'different faces,', len(grid), 'large places free')
if __name__ == '__main__': main(sys.argv[1])
