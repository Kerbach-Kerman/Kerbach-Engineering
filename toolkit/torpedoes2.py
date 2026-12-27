"""Type 91 Mod 2 (Japan, Pearl Harbor) and 18-inch Mark XII (Britain, Swordfish) aircraft torpedoes. Usage: python torpedoes2.py OUTDIR type91 (or mark12)
Writes id.mu and id.cfg (made from mark13.cfg). Shapes and tools come from torpedo.py; both share kerbach_torpedo2.png from torpedoes2_sheet.py.
x = metres behind the nose. Type 91 measured off the photo of two on the Akagi's deck, November 1941; Mark XII off paintings and a model kit."""
import torpedo as t
from torpedo import *
from strategy_tags import tagged
TEX = 'kerbach_torpedo2'
SMALL = dict(fin=(12, 926, 380, 86), blade=(412, 926, 240, 86), bronze=(672, 926, 150, 86), steel=(842, 926, 150, 86), dark=(1012, 926, 150, 86))
KIND = dict(
    type91=dict(r=.225, length=5.486, cg=2.60, body=(12, 12, 2024, 436), hull=[(0, 0), (.02, .090), (.07, .155), (.16, .205), (.28, .225), (3.55, .225), (4.10, .200), (4.55, .155), (4.95, .105), (5.25, .065)], props=(5.33, 5.42)),
    mark12=dict(r=.225, length=4.953, cg=2.35, body=(12, 470, 2024, 436), hull=[(.10, .035), (.13, .125), (.24, .200), (.42, .225), (3.25, .225), (3.75, .205), (4.15, .160), (4.45, .100), (4.62, .062)], props=(4.70, 4.79)))
# figures: navweaps.com. Arming run: not found for either, so the Mark 13's. TNT equivalent: Type 97 explosive (205 kg) x 1.07, my estimate; the Mark XII's 176 kg is TNT.
CFG = dict(
    type91=dict(title='Type 91 Torpedo', short='Type 91', mass=.835, speed=21.6, rng=2000, tnt=219, cost=1800, time=103,
        text='The torpedo of the B5N Kate, in the Mod 2 version that was dropped in Pearl Harbor. It is light and fast, with a 205 kg warhead and no homing head: it runs straight ahead at 42 knots, for 2,000 m, at the depth you set in the editor.', tags='type 91 kai 2 torpedo japanese japan b5n kate g4m betty pearl harbor'),
    mark12=dict(title='18-inch Mark XII Torpedo', short='Mark XII', mass=.702, speed=20.6, rng=1370, tnt=176, cost=1600, time=77,
        text='The torpedo of the Swordfish and the Beaufort, the lightest of the three, with 176 kg of TNT and no homing head: it runs straight ahead at 40 knots, for 1,370 m, at the depth you set in the editor.', tags='18 inch mark 12 xii mk12 torpedo british uk royal navy swordfish beaufort bismarck taranto'))
TAIL_TEXT = ' Point the aircraft at where the ship is going to be, fly level and let go. It explodes on contact, but only after its first 180 m through the water, so do not drop it too close. It dives before it settles at its depth, so it needs deep water under it.'

def use(name):          # point torpedo.py's helpers at this torpedo
    k = KIND[name]; t.CG, t.TAIL, t.R = k['cg'], k['hull'][-1][0], k['r']; t.RECT = dict(SMALL, body=k['body']); return k

def flat(s, name, pts, a):      # plate in the plane of the axis at angle a; pts = (x, r)
    x0, x1 = min(p[0] for p in pts), max(p[0] for p in pts); r0, r1 = min(p[1] for p in pts), max(p[1] for p in pts)
    s.sheet([P(x, r, a) for x, r in pts], [at(name, (x-x0)/(x1-x0), 1-(r-r0)/(r1-r0)) for x, r in pts])

def tail91(s):          # broad fins with a sloped front, ahead of the propellers; the side ones are wider (0.66 m across) and carry the roll rudders
    for a, r in ((90, .235), (270, .235), (0, .330), (180, .330)): flat(s, 'fin', [(4.62, .13), (4.80, r), (5.20, r), (5.20, .05)], a)

def tail12(s):          # fins run past the propellers to rudders behind them, joined by a rail
    for a in (0, 90, 180, 270):
        flat(s, 'fin', [(4.22, .14), (4.40, .228), (4.64, .228), (4.64, .05)], a); flat(s, 'dark', [(4.64, .212), (4.64, .228), (4.84, .228), (4.84, .212)], a); flat(s, 'fin', [(4.84, .03), (4.84, .228), (4.93, .228), (4.93, .03)], a)
    s.spin([(4.80, .048), (4.92, .036), (4.953, 0)], 6, lambda x, v: at('dark', (x-4.8)/.153, v))
    s.spin([(0, 0), (.012, .018), (.075, .022), (.105, .036)], 6, lambda x, v: at('bronze', x/.105, v))         # pistol, armed by a fan that the water turns
    for i in range(3): flat(s, 'steel', [(.030, -.190), (.030, .190), (.045, .190), (.045, -.190)], 60*i+30)

def build(name, out):
    k = use(name); root, mat = start(name); mat.name = TEX
    for i in mat.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach', TEX)
    s = T(); s.spin(k['hull'], SEG, lambda x, v: at('body', x/t.TAIL, v)); (tail91 if name == 'type91' else tail12)(s)
    n = [len(o.data.polygons) for o in (s.obj('Torpedo', mat, root), propeller(k['props'][0], .060, 1, 'Prop1', mat, root), propeller(k['props'][1], .048, -1, 'Prop2', mat, root, name == 'type91'))]; print(name, 'triangles', n, sum(n)); assert sum(n) <= 420
    h = k['hull']; hull(root, 'Hull', [P(x, r, 36*j) for x, r in h[1:5]+[h[-4], h[-2], (k['length']-.02, .04)] for j in range(10)], 0)
    empty('exhaustTransform', (0, k['cg']-k['length'], 0), 0, root).rotation_euler = (0, 0, math.pi)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/{name}.mu'))

def config(name, out):
    c = CFG[name]; s = open(os.path.dirname(os.path.abspath(__file__))+'/mark13.cfg').read()
    def put(key, value):
        nonlocal s; s, n = re.subn(rf'(?m)^(\s*{key} = ).*$', lambda m: m[1]+str(value), s); assert n == 1, (key, n)
    node = f"0.0, {KIND[name]['r']}, 0.0, 0.0, 1.0, 0.0, "
    for key, v in dict(name_=0, model=f'KerbachEngineering/Parts/{name}', node_attach=node+'0', node_stack_top=node+'1', cost=c['cost'], title=c['title'], description=c['text']+TAIL_TEXT, tags=c['tags']+' aerial ship naval bomb weapon ww2 kerbach', mass=c['mass'], runSpeed=c['speed'], runRange=c['rng'],
                       shortName=c['short'], cruiseTime=c['time'], optimumAirspeed=c['speed'], maxStaticLaunchRange=c['rng'], tntMass=c['tnt']).items():
        if key != 'name_': put(key, v)
    s = s.replace('kerbachTorpedo_mark13', 'kerbachTorpedo_'+name); assert 'ark13' not in s and 'Mark 13' not in s; open(f'{out}/{name}.cfg', 'w').write(tagged(s))

if __name__ == '__main__':
    import re
    build(sys.argv[2], sys.argv[1]); config(sys.argv[2], sys.argv[1])
