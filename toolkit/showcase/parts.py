"""Group pictures of the parts for the front page. Usage: python parts.py WORK OUTDIR name...     (names: the functions below; WORK is filled by render.sh)"""
import sys, json, glob
from kit import *
import kit
work, out = sys.argv[1:3]
VIEW = (-.62, -.8, .3)                   # from the left front, a little above
P = lambda n, look=None, at=GUN, **k: part(n if '/' in n else 'Parts/'+n, at, look, **k)
def light(): sun((-.5, -.75, 1.25), 3); sun((.8, -.5, .25), .8, .6)
def finish(name, view=VIEW, lens=75, margin=1.07): light(); floor(); camera(None, view, lens, margin=margin); shoot(f'{out}/{name}.jpg')


def pistons():
    start(1400, 700); low = (-.72, -.7, .2); row([P(n, 'Bare', ENGINE) for n in ('clerget9b', 'mercedes_d3a', 'merlin', 'r2800')], low, 0); finish('engines-propeller', low)


def jets():
    start(1400, 700); E = lambda n, look='Uncowled', **k: P(n, look, ENGINE, **k); aft = (.5, -.86, .3)
    row([E('nk12', 'Bare'), E('yj93', glow=1.3)], aft, .3); row([E('hwk509'), E('derwent5'), E('jumo004'), E('avon')], aft, .5, depth=4.4); finish('engines-jet', aft)


def fighters():
    start(1400, 640)
    row([pair(work, *a) for a in (('v1710', 'p40e', 'Olive'), ('r2800', 'f4u', 'Bare'), (None, 'mig15', 'Bare'))], VIEW, .1)
    row([pair(work, *a) for a in (('db605', 'bf109g', 'Mottle'), ('mercedes_d3a', 'albatros', 'Lozenge'), ('sakae12', 'a6m2', 'Olive'))], VIEW, .1, depth=5.4); finish('cockpits-fighters')


def bombers():
    start(1400, 640); N = lambda *names: [pair(work, None, n, s) for n, s in names]
    row(N(('b17g', 'Bare'), ('b26', 'Olive'), ('tu2', 'Olive')), VIEW, .3); row(N(('mosquito', 'Disruptive'), ('beaufighter', 'Olive'))+[pair(work, 'jumo211', 'ju87', 'Mottle')], VIEW, .4, depth=4.6); finish('cockpits-bombers')


def guns():
    start(1400, 640)
    row([P('kwk36', yaw=-8, pitch=6), P('big_bk75', 'Bare'), P('f34', pitch=4)], VIEW, .2)
    row([P('anm2_turret', pitch=20), P('twin50_turret', pitch=10), P('defiant_turret', pitch=25), P('hdl151_turret', pitch=20), P('ww1_lewis_turret', pitch=25)], VIEW, .25, depth=2.6); finish('guns')


def stores():
    start(1400, 640); B = lambda n: P(n, at=STORE)
    row([B('Bombs/bomb_fab5000'), B('Parts/mark13'), B('Guided/fritzx')], VIEW, .25)
    row([B('Bombs/bomb_sc1000'), B('Bombs/bomb_anm64'), B('Bombs/bomb_type99'), B('Bombs/bomb_hc4000')], VIEW, .3, depth=2.6)
    row([B('Parts/hvar'), B('Parts/rp3'), B('Parts/s5'), B('Parts/rs132'), B('Bombs/bomb_sc50'), B('Bombs/bomb_cooper')], VIEW, .3, depth=4.6); finish('stores')


def radars():
    start(1400, 800); row([P('Radars/radar_'+n, yaw=y) for n, y in (('scr270', 20), ('freya', 25), ('fansong', 20))], VIEW, 1.5); finish('radars')


# ---- procedural
def bay(name, skin, angle, at, k=lambda d: 1):
    d = json.load(open(f'{work}/{name}.json')); g = []
    for n, l in (('Skin', 0), ('Ends', .0015)): g.append(piece({**d[n]}, skin, at, lift=l))
    for w in d['doors']:
        p = V(ksp(w['pivot'])); a = V(ksp(w['axis'])); g.append(piece(w['Door'], skin, at@Matrix.Translation(p)@Matrix.Rotation(math.radians(-angle*k(w)), 4, a)@Matrix.Translation(-p)))
    return [o for o in g if o]


def bays():
    start(1400, 640); aft = (.55, -.8, .1); low, high = turn(-68, 'X'), turn(24, 'X')
    a = bay('bay_curved', 'olive', 95, low)
    for x in (-1.25, 1.35):
        for y in (-.24, .24): a += P('Bombs/bomb_anm64', at=low@move(x, y, .1)@STORE)
    b = bay('rear_door', 'bare', 95, Matrix(), lambda d: 1.16 if d['second'] else .8); c = bay('cargo_bay', 'disruptive', 110, high)
    row([a, c, b], aft, .5); light(); sun((.2, -.6, -.8), 1.2, .8); camera(None, aft, 75); shoot(out+'/procedural-bays.jpg')


def gears():
    start(1400, 640); names = ['Spitfire IX', 'Bomber', 'Airliner, six wheels', 'Tu-95', 'Dive bomber with spats', 'Sopwith Camel']; found = {}
    for f in sorted(glob.glob(work+'/gear/*.json')): d = json.load(open(f)); found[d['name']] = d
    items = []
    for n in names:
        d = found[n]; g = []; axes = lambda p: (-p[2], p[0], p[1])
        for k, m in d['pieces'].items():
            if not m['verts'] or k == 'Tucked': continue
            p, x, y, z = (V(axes(q)) for q in d['poses'][0][k]); w = Matrix.Translation(p)@Matrix((-z, x, y)).transposed().to_4x4(); g.append(piece({**m, 'look': 'skin' if k.endswith('Skin') else 'gear'}, 'plain', w, axes))
        items.append(g)
    view = (-.7, -.72, .12); row(items, view, .45); finish('procedural-gear', view)


def skins():
    start(1400, 640); items = []
    for s in ('bare', 'olive', 'disruptive', 'mottle', 'corrugated', 'lozenge'): items.append(bay('cargo_bay', s, 0, Matrix()))
    row(items[:3], VIEW, .3); row(items[3:], VIEW, .3, depth=3.4); finish('procedural-skins')


if __name__ == '__main__':
    for n in sys.argv[3:]: globals()[n]()
