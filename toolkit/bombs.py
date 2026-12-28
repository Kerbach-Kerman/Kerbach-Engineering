"""The bomb series: ten WWII bombs of 50 to 5000 kg around the AN-M64. Usage: python bombs.py OUTDIR (OUTDIR = GameData/KerbachEngineering/Bombs)
Writes bomb_<name>.mu and .cfg for every entry of BOMBS, and kerbach_bombs.png, the picture they all share. New bomb = one more entry (the sheet holds ten; make a second one after that).
Measurements are inches behind the tip of the nose; r = distance from the axis; a = degrees from the top, over the left side.
BDArmory bombs point along Unity +Z with +Y towards the aircraft. The origin is the centre of gravity, under the lug.
Sources: OP 1664 (US), OP 1665 (British), OP 1666 (German), OP 1667 (Japanese), all US Navy handbooks on bulletpicker.com. The two Soviet bombs: see their notes."""
import subprocess
from jetkit import *
from strategy_tags import tagged
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
IN, S, SHEET = .0254, 2048, 'kerbach_bombs'
OLIVE, SKY, GREY, JGREY, GREEN, SOVIET = (84, 86, 56), (112, 142, 160), (92, 98, 92), (128, 132, 130), (52, 66, 48), (78, 86, 74)
YELLOW, RED, LIME, BLUE, JGREEN = (206, 166, 48), (158, 44, 34), (122, 166, 96), (44, 74, 134), (50, 92, 62)
BLACK, WHITE = (20, 20, 17), (206, 206, 196)

# case: outline (x, r), all of it wrapped in one strip of the sheet. body: where the filled part ends, used for the centre of gravity when cg is not given.
# fin: outline of one of the four fins. brace: ('box' or 'ring', distance from the axis, front, back). bands: (x, width, colour). text: (x, line 1, line 2, colour).
# lugs: (x offset from the centre of gravity) with lug = (length, height). kg = whole bomb, tnt = blast in kg of TNT, cd = drag coefficient (an estimate; the AN-M64's is 0.3); no bomb falls faster than 380 m/s, because drag climbs steeply near the speed of sound.
BOMBS = dict(
    sc50=dict(title='SC 50 Bomb', short='SC 50', kg=55.5, tnt=24, cd=.3, seg=12, colour=GREY, body=30, lug=(1.0, 1.0), lugs=(0,), end='tip',
        case=[(0, .7), (1.2, 1.7), (4, 3.05), (7.5, 3.9), (9, 4), (27.2, 4), (28, 3.7), (41.5, .5)], fin=[(28.5, 3.5), (32, 5.5), (43.3, 5.5), (43.3, .5), (41, .5)], brace=('box', 4.6, 39.6, 40.8),
        cone=(29, YELLOW), pocket=((-4, 35),), text=(12.5, 'SC 50', 'KERBACH ENGINEERING', BLACK), nose='plug',
        source='OP 1666: 43.3 in long, 8 in wide, tail 11 in; 55.5 kg with 24.4 kg of TNT.', tags='sc50 50 kg german germany luftwaffe stuka ju87 bf109 fw190',
        text_='The smallest of the Luftwaffe\'s standard bombs, and the one it used most. A Stuka carried four under its wings beside the big one in the middle.'),
    type97=dict(title='Type 97 60 kg Bomb', short='Type 97 60 kg', kg=56, tnt=23, cd=.3, seg=12, colour=JGREY, body=21.4, lug=(1.0, 1.0), lugs=(0,), end='tip',
        case=[(0, 1.1), (1.5, 2.1), (4.5, 3.3), (8.5, 3.94), (21.4, 3.94), (22.3, 3.6), (31.6, 1.0)], fin=[(24.5, 3.0), (33.5, 5.3), (40, 5.3), (40, 3.4), (31.6, .9)], brace=('box', 3.9, 32.1, 40),
        bands=((2.6, 2, JGREEN), (15, 1, BLUE)), stripe=RED, second=JGREEN, text=(9.6, '6', '', BLACK), nose='vane',
        source='OP 1667: 40 in long, 7 7/8 in wide, 124 lb with 50 lb of picric acid.', tags='type 97 60 kg japanese japan navy zero a6m val',
        text_='The Japanese Navy\'s light bomb, called No. 6 because the Navy counted in tens of kilograms. The Zero carried one under each wing.'),
    fab100=dict(title='FAB-100 Bomb', short='FAB-100', kg=100, tnt=36, cd=.3, seg=12, colour=SOVIET, body=26, lug=(1.2, 1.1), lugs=(0,), end='tip',
        case=[(0, 1.2), (1.2, 2.6), (4, 4.2), (8, 5.1), (10.5, 5.26), (24.5, 5.26), (26, 5.0), (36, 1.2)], fin=[(26.5, 4.7), (30, 6.8), (37.95, 6.8), (37.95, 1), (35, 1.3)], brace=('box', 6.6, 31.5, 37.95),
        text=(11.5, 'ФАБ-100', 'KERBACH ENGINEERING', BLACK), nose='vane',
        source='964 mm long, 267 mm wide (Wikipedia, Soviet and Russian aerial bombs); 36 kg of TNT (War Thunder wiki). Fins, colour and marking are guesses: no drawing found.', tags='fab100 fab-100 100 kg soviet russian ussr il2 pe2 yak9 lagg',
        text_='The everyday bomb of the Soviet Air Force, hung under the Il-2 and the Pe-2 by the million and dropped by wood and canvas biplanes at night.'),
    sc250=dict(title='SC 250 Bomb', short='SC 250', kg=249, tnt=130, cd=.3, seg=16, colour=GREY, body=47, lug=(1.7, 1.5), lugs=(0,), end='tip',
        case=[(0, .9), (1.8, 2.5), (6, 5.0), (11, 6.75), (15, 7.25), (39.5, 7.25), (41, 6.8), (62.5, .7)], fin=[(43, 6.1), (47.5, 10), (64.5, 10), (64.5, .7), (62, .8)], brace=('box', 8.4, 60, 62),
        cone=(42.5, YELLOW), pocket=((-6, 35), (8, 35)), text=(20, 'SC 250', 'KERBACH ENGINEERING', BLACK), nose='plug',
        source='OP 1666: 64.5 in long, 14.5 in wide, tail 20 in; 548 lb with 287 lb of TNT.', tags='sc250 250 kg german germany luftwaffe stuka ju87 ju88 bf109 fw190 he111',
        text_='The Luftwaffe\'s medium bomb, the usual load of a Bf 109 fighter-bomber and of the He 111 and Ju 88.'),
    anm65=dict(title='AN-M65 1000 lb Bomb', short='AN-M65', kg=472, tnt=300, cd=.3, seg=16, colour=OLIVE, body=53.1, lug=(1.5, 1.4), lugs=(-7, 7), under=True, end='base',
        case=[(0, 1.6), (2.3, 5.2), (6.3, 7.9), (12.6, 9.4), (41.7, 9.4), (48.8, 5.8), (53.1, 5.5)], fin=[(48.8, 5.6), (54.5, 12.7), (66, 12.7), (67.1, 11.6), (67.1, 7.2), (56.5, 7.2), (52.5, 5.4)], brace=('box', 7.4, 55.8, 67.1),
        bands=((1.6, 1, YELLOW), (45, 1, YELLOW), ('cg', .3, YELLOW)), text=(13.6, 'G.P. 1000 LB', 'AN-M65A1', BLACK), text2=('COMP B', 'KERBACH ENGINEERING'), nose='vane',
        source='OP 1664: 67.1 in long, 18.8 in wide, tail 25.4 in; 1,040 lb with 595 lb of Composition B, counted as 1.11 x TNT.', tags='anm65 m65 an-m65 1000 lb pound american usa b17 b24 b25 dauntless avenger corsair p47',
        text_='The big brother of the AN-M64. Dive bombers used it against ships, and heavy bombers against anything made of concrete.'),
    type99=dict(title='Type 99 800 kg Armor-Piercing Bomb', short='Type 99 800 kg', kg=780, tnt=30, cd=.22, seg=16, colour=JGREY, body=53, lug=(2.4, 1.8), lugs=(0,), end='tip',
        case=[(0, .3), (3, 1.9), (8, 4.1), (16, 6.4), (25, 7.75), (31, 8.06), (52.4, 8.06), (53.2, 7.5), (83, 1.6)], fin=[(64, 5.3), (79.5, 11.44), (95.5, 11.44), (95.5, 6.5), (83, 1.5)], brace=('box', 7.8, 80.2, 95.5),
        bands=((5, 4, JGREEN), (9, 2, WHITE)), strap=(0,), text=(16.5, '80', '', BLACK), nose=None,
        source='OP 1667: 95.5 in long, 16 1/8 in wide, tail 22 7/8 in; 1,641 lb without its tail (36 kg guessed), 66 lb of Type 91 explosive.', tags='type 99 800 kg no 80 japanese japan navy kate b5n armour armor piercing ap ship',
        text_='A battleship\'s shell turned down on a lathe and given a tail, made to go through deck armor. Nearly all of it is solid steel, so the blast is small for its weight.'),
    sc1000=dict(title='SC 1000 Bomb', short='SC 1000', kg=1002, tnt=600, cd=.3, seg=16, colour=SKY, body=75, lug=(2.6, 2.0), lugs=(0,), end='tip',
        case=[(0, .6), (4, 3.7), (9, 6.8), (16, 9.9), (24, 12), (30, 12.8), (61.5, 12.8), (65, 12.2), (99, 3)], fin=[(76, 9.2), (90, 12), (109.5, 12), (109.5, 3), (99, 3)], brace=('ring', 12, 102.5, 109.5), kopfring=(9, 6.8, 1.6),
        cone=(68, YELLOW), pocket=((-8, 0),), strap=(0,), text=(44.8, 'SC 1000', 'KERBACH ENGINEERING', BLACK), nose=None,
        source='OP 1666, SC 1000 L2: 109.5 in long, 25.6 in wide, tail 24 in; 1,002 kg with 600 kg of explosive.', tags='sc1000 1000 kg hermann german germany luftwaffe stuka ju87 ju88 he111 do217',
        text_='Nicknamed Hermann, after a certain stout Reichsmarschall. The ring around the nose keeps it from digging in too deep or skipping off water.'),
    hc4000=dict(title='HC 4000 lb Bomb "Cookie"', blast='KerbachEngineering/Explosions/blast_cookie', short='4000 lb HC', kg=1783, tnt=1343, cd=.6, seg=20, colour=GREEN, body=83, cg=43, lug=(2.8, 2.0), lugs=(0,), end='flat',
        case=[(0, 5), (1.6, 9), (4, 12.6), (7, 14.6), (9, 15), (82.6, 15), (83, 14.5), (110, 14.5)], fin=None, brace=None,
        bands=((3, 2, LIME), (8.3, .7, RED)), seams=(46,), text=(12, 'H.C. 4000 LB', 'MK IV', WHITE), text2=('AMATOL 60/40', 'KERBACH ENGINEERING'), nose='pistols',
        source='OP 1665, Mark IV: 110 in long, 30 in wide; 3,930 lb with 2,960 lb of Amatol, counted as TNT.', tags='hc4000 4000 lb pound hc cookie blockbuster british britain raf lancaster mosquito halifax wellington high capacity',
        text_='A thin steel drum full of explosive with no fins at all, made to blow the roofs off so that the firebombs could do the rest. It tumbles and falls slowly, so don\'t expect to hit anything small.'),
    sc2500=dict(title='SC 2500 Bomb', short='SC 2500', kg=2400, tnt=2040, cd=.3, seg=20, colour=SKY, body=94.75, lug=(3.4, 2.4), lugs=(0,), end='tip',
        case=[(0, 3), (3, 7.6), (9, 12), (17, 15), (24, 16), (87.75, 16), (92, 15.2), (139, 4)], fin=[(104, 12.6), (128, 16.5), (154.25, 16.5), (154.25, 4), (139, 4)], brace=('ring', 16.5, 138, 154.25), kopfring=(7, 10.8, 1.7),
        bands=((106, 1.6, YELLOW), (112, 1.6, YELLOW)), pocket=((-14, 30), (8, 0)), strap=(-4, 4), text=(58, 'SC 2500', 'KERBACH ENGINEERING', BLACK), nose=None,
        source='OP 1666: 154.25 in long, 32 in wide, tail 33 in; 2,400 kg. Its filling is not given: about 1,700 kg of Trialen 105 fits inside, counted as 1.2 x TNT.', tags='sc2500 2500 kg max german germany luftwaffe he111 he177 do217',
        text_='Nicknamed Max, and nearly the biggest bomb the Luftwaffe dropped. The case is aluminum and most of the weight is explosive.'),
    fab5000=dict(title='FAB-5000 Bomb', short='FAB-5000', kg=5400, tnt=3840, cd=.3, seg=20, colour=SOVIET, body=150, lug=(5, 3.2), lugs=(0,), end='tip',
        case=[(0, 1.4), (4.5, 1.8), (5, 3.4), (14, 9), (28, 14.2), (46, 18.3), (62, 19.68), (95, 19.68), (125, 18), (143, 15.2), (150, 12.6), (190, 4.2)], fin=[(154, 11.8), (172, 19.4), (204.7, 19.4), (204.7, 4), (190, 4.2)], brace=('box', 18.6, 178, 204.7),
        strap=(-1, 14), plugs=((14, 62), (36, 62), (56, 62)), text=(27, 'ФАБ-5000', 'KERBACH ENGINEERING', BLACK), nose=None,
        source='FAB-5000NG: 5.2 m long, 1.0 m wide, 5,400 kg with 3,200 kg of TNT, RDX and aluminum, counted as 1.2 x TNT (Wikipedia, armedconflicts.com). Shape from two photos; the tail is mostly a guess.', tags='fab5000 fab-5000 5000 kg soviet russian ussr pe8 heavy biggest',
        text_='The heaviest bomb of the Soviet Union in the war. Only the four-engined Pe-8 could lift it, and it had to fly with the bomb doors open. The six plugs on its sides hold fuzes, in case some of them fail.'))

CELL = {n: ((i % 2)*1024+8, (i//2)*396+8) for i, n in enumerate(BOMBS)}
TILE = dict(case=(0, 0, 756, 372), fin=(774, 0, 232, 184), sheet=(774, 202, 104, 104), second=(896, 202, 104, 104), cap=(774, 322, 50, 50))      # inside a bomb's cell
SWATCH_ = {n: (10+60*i, 1992, 40, 40) for i, n in enumerate(('steel', 'dark', 'brass', 'eye', 'shiny'))}                                    # shared by all, bottom row

class Bomb(Mesh):
    def __init__(s, name):
        super().__init__(0); s.name, s.b = name, BOMBS[name]; s.end = s.b['case'][-1][0]; s.cg = centre(s.b)
    def rect(s, n):
        if n in SWATCH_: return SWATCH_[n]
        (cx, cy), (x, y, w, h) = CELL[s.name], TILE[n]; return cx+x, cy+y, w, h
    def t(s, n, u, v): x, y, w, h = s.rect(n); return (x+u*w)/S, 1-(y+v*h)/S
    def P(s, x, r, a, off=0):
        a = math.radians(a); return V((-r*math.sin(a)-off*math.cos(a), s.cg-x, r*math.cos(a)-off*math.sin(a)))*IN
    def face(s, pts, uvs, out):                         # turned so that it faces out
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        if n.dot(out) < 0: pts, uvs = pts[::-1], uvs[::-1]
        s.quad(pts, uvs)
    def flat(s, n, pts, out): s.face(pts, [s.t(n, *k) for k in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))][:len(pts)], out)
    def round(s, n, pts, seg, inside=False):
        """Surface of revolution. The case is unrolled over its strip, everything else takes a patch of its tile."""
        x0, x1 = pts[0][0], pts[-1][0]
        for (xa, ra), (xb, rb) in zip(pts, pts[1:]):
            for j in range(seg):
                a0, a1 = 360*j/seg, 360*(j+1)/seg; m = math.radians((a0+a1)/2)
                u = lambda x, a: s.t(n, x/s.end, a/360) if n == 'case' else s.t(n, .1+.8*(x-x0)/(x1-x0+1e-9), .1+.8*(4*a/360 % 1 if a < 360 else 1))
                q = [(xa, ra, a0), (xb, rb, a0), (xb, rb, a1), (xa, ra, a1)]; o = V((-math.sin(m)*(xb-xa), rb-ra, math.cos(m)*(xb-xa)))
                s.face([s.P(*k) for k in q], [u(k[0], k[2]) for k in q], -o if inside else o)
    def disc(s, n, x, r, seg, front):
        s.face([s.P(x, r, 360*j/seg) for j in range(seg)], [s.t(n, .5+.5*math.sin(2*math.pi*j/seg), .5-.5*math.cos(2*math.pi*j/seg)) for j in range(seg)], V((0, 1 if front else -1, 0)))
    def slab(s, pts, a, half, n='sheet'):               # flat plate through the axis, seen from both sides, with its outer edges
        side = s.P(0, 0, a, 1)-s.P(0, 0, a); xs, rs = [p[0] for p in pts], [p[1] for p in pts]; u = lambda x, r: s.t('fin', (x-min(xs))/(max(xs)-min(xs)), (max(rs)-r)/(max(rs)-min(rs)))
        a_ = lambda x: a+s.b.get('twist', 0)*(x-min(xs))/(max(xs)-min(xs))                    # twist: degrees the fin turns round the axis towards its rear end
        for i in (1, -1): s.face([s.P(x, r, a_(x), i*half) for x, r in pts], [u(x, r) for x, r in pts], side*i)
        k = max(range(len(pts)), key=lambda i: pts[i][0]*1000+pts[i][1])                    # rear outer corner
        for (xa, ra), (xb, rb) in zip(pts[:k+2], pts[1:k+2]):
            s.flat(n, [s.P(xa, ra, a_(xa), half), s.P(xb, rb, a_(xb), half), s.P(xb, rb, a_(xb), -half), s.P(xa, ra, a_(xa), -half)], (s.P(0, 1, a)-s.P(0, 0, a))*(xb-xa)+V((0, IN, 0))*(rb-ra))
    def lug(s, x, a, l, h):
        r = max(s.radius(x-l), s.radius(x+l)); r0, r1, w = min(s.radius(x-l), s.radius(x+l))-.2, r+h, .3*l; k = .38
        q = lambda dx, r, z: s.P(x+dx, r, a, z); o = s.P(0, 1, a)-s.P(0, 0, a); t = s.P(0, 0, a, 1)-s.P(0, 0, a)
        for i in (1, -1):
            s.face([q(-l, r0, i*w), q(l, r0, i*w), q(k*l, r1, i*w*.8), q(-k*l, r1, i*w*.8)], [s.t('eye', *c) for c in ((0, 1), (1, 1), (.68, 0), (.32, 0))], t*i)
            s.flat('steel', [q(i*l, r0, -w), q(i*l, r0, w), q(i*k*l, r1, w*.8), q(i*k*l, r1, -w*.8)], V((0, -i, 0)))
        s.flat('steel', [q(-k*l, r1, w*.8), q(k*l, r1, w*.8), q(k*l, r1, -w*.8), q(-k*l, r1, -w*.8)], o); return r1
    def radius(s, x):
        for (xa, ra), (xb, rb) in zip(s.b['case'], s.b['case'][1:]):
            if xa <= x <= xb: return ra+(rb-ra)*(x-xa)/(xb-xa)
    def plug(s, x, a, rad, h):                          # screwed-in fuze on the side of the case
        r = s.radius(x); c = lambda t, d: s.P(x+rad*math.cos(t), math.sqrt((r+d)**2-(rad*math.sin(t))**2) if d < 0 else r+d, a, rad*math.sin(t)); T = [2*math.pi*k/6 for k in range(7)]; o = s.P(0, 1, a)-s.P(0, 0, a)
        for p, q in zip(T, T[1:]):
            m = (p+q)/2; s.flat('steel', [c(p, -.6), c(q, -.6), c(q, h), c(p, h)], (s.P(math.cos(m), 0, a, math.sin(m))-s.P(0, 0, a)))
        s.face([c(t, h) for t in T[:6]], [s.t('shiny', .5+.4*math.cos(t), .5+.4*math.sin(t)) for t in T[:6]], o)

    def build(s):
        b, seg = s.b, s.b['seg']; case = b['case']; tip = case[0][1]; s.round('case', case, seg)
        if b['end'] == 'tip': s.disc('sheet', s.end, case[-1][1], 8 if seg < 20 else 10, False)
        else: s.disc('cap', s.end, case[-1][1], seg, False)
        if b['nose'] is None: s.disc('steel', 0, tip, 8, True)
        elif b['nose'] == 'plug': s.disc('steel', 0, tip, seg, True); s.round('steel', [(-.9, .35), (0, .4)], 5); s.disc('steel', -.9, .35, 5, True)      # eye bolt for hanging it upright
        elif b['nose'] == 'vane':                        # nose fuze with its two-bladed arming vane
            s.round('brass', [(-1.1, tip*.75), (0, tip)], 8); s.disc('steel', -1.1, tip*.75, 8, True); s.round('dark', [(-2, .3), (-1.1, .3)], 4); s.disc('dark', -2, .3, 4, True)
            for a in (90, 270):
                q = [s.P(-1.9, .25, a, -.3), s.P(-1.9, 2.4, a, -.5), s.P(-1.5, 2.4, a, .5), s.P(-1.5, .25, a, .3)]
                for o in (1, -1): s.flat('steel', q[:], V((0, o, 0)))
        elif b['nose'] == 'pistols':
            s.disc('sheet', 0, tip, seg, True)
            for a, r in ((0, 0), (90, 7.6), (270, 7.6)):    # three nose pistols in a row
                x0 = 0 if r == 0 else .9; o = s.P(0, r, a)-s.P(0, 0, 0); T = [s.P(0, 1, 60*k)-s.P(0, 0, 0) for k in range(7)]; z = lambda x: s.P(x, 0, 0)+o
                for p, q in zip(T, T[1:]): s.flat('brass', [z(x0)+p*1.3, z(x0)+q*1.3, z(-2)+q*1.1, z(-2)+p*1.1], p+q)
                s.flat('steel', [z(-2)+T[k]*1.1 for k in (0, 1, 2, 3)], V((0, 1, 0))); s.flat('steel', [z(-2)+T[k]*1.1 for k in (3, 4, 5, 0)], V((0, 1, 0)))
        if 'kopfring' in b:
            x, r, d = b['kopfring']; s.round('sheet', [(x-d*.9, r+d), (x+d*1.3, s.radius(x+d*1.3)-.1)], seg); s.round('sheet', [(x-d*.9, s.radius(x-d*.9)-.1), (x-d*.9+.01, r+d)], seg)      # blunt side to the front
        if b['fin']:
            for a in (45, 135, 225, 315): s.slab(b['fin'], a, .06+.004*s.end)               # at 45 degrees to the lug, clear of the wing
            kind, r, x0, x1 = b['brace'] or (None, 0, 0, 0)                                 # brace may be None
            if not kind: pass
            elif kind == 'ring': s.round('second', [(x0, r), (x1, r)], seg); s.round('second', [(x0, r-.02), (x1, r-.02)], seg, True)
            else:
                for a in (45, 135, 225, 315):
                    q = [s.P(x0, r, a), s.P(x1, r, a), s.P(x1, r, a+90), s.P(x0, r, a+90)]; o = s.P(0, 1, a+45)-s.P(0, 0, a+45)
                    for i in (1, -1): s.flat('second', q[:], o*i)
        tops = [s.lug(s.cg+x, 0, *b['lug']) for x in b['lugs']]
        if b.get('under'): s.lug(s.cg, 180, *b['lug'])                                      # single lug underneath, for British racks
        for x, a in b.get('plugs', ()): s.plug(s.cg+x, a, 2.6, 1.6); s.plug(s.cg+x, -a, 2.6, 1.6)
        return max(tops)*IN

def centre(b):
    """Centre of gravity: that of the filled body, unless the source gives it."""
    if 'cg' in b: return b['cg']
    x = np.linspace(0, b['body'], 2000); r = np.interp(x, *zip(*b['case'])); return round(float((x*r*r).sum()/(r*r).sum()), 2)

def model(name, out):
    root, _ = start('bomb_'+name); mat = bpy.data.materials.new(SHEET); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', SHEET, 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1)
    m = Bomb(name); top = m.build(); o = m.obj('Bomb', mat, root); n = len(o.data.polygons); assert n <= 640, n; b = m.b
    solid = [q for q in b['case'] if q[0] <= b['body']+1]; solid = [solid[0]]+[q for q in solid[1:-1]][::max(1, len(solid)//5)]+[solid[-1]]
    hull(o, 'CaseHull', [m.P(x, r, 36*j) for x, r in solid for j in range(10)], 0)
    if b['fin']: hull(o, 'TailHull', [m.P(x, r, a) for x, r in b['fin'] for a in (45, 135, 225, 315)], 0)
    elif b['end'] == 'flat': hull(o, 'TailHull', [m.P(x, 14.5, 36*j) for x in (b['body'], m.end) for j in range(10)], 0)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; bpy.ops.export_object.ksp_mu(filepath=f'{out}/bomb_{name}.mu')
    print(name, n, 'triangles, size', [round(d, 3) for d in o.dimensions], 'cg', m.cg, 'in'); return top, m

def config(name, top, m, out):
    b = m.b; width = 2*max(r for _, r in b['case'])*IN; length = m.end*IN if not b['fin'] else max(x for x, _ in b['fin'])*IN; t = b['kg']/1000
    drag = max(b['cd']*math.pi*width**2/4/(8*t), 2*9.81*1000/(1.225*8*380**2)); fall = math.sqrt(2*9.81/(1.225*8*drag/1000)); blast = 14.8*b['tnt']**(1/3); size = 0 if t < .3 else 1 if t < 1.5 else 2; node = f'0.0, {top:.4f}, 0.0, 0.0, 1.0, 0.0, {size}'
    open(f'{out}/bomb_{name}.cfg', 'w').write(tagged(f"""// Written by toolkit/bombs.py: change it there. Needs BDArmory Plus and Module Manager; skipped without them.
// {b['source']}
PART:NEEDS[BDArmory]
{{
	name = kerbachBomb_{name}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Bombs/bomb_{name}
	}}
	rescaleFactor = 1
	// both points sit on top of the suspension lug, over the centre of gravity
	node_attach = {node}
	node_stack_top = {node}
	attachRules = 1,1,0,0,1
	TechRequired = precisionEngineering
	entryCost = {round(200+b['kg'], -1):.0f}
	cost = {round(min(40, 10+b['kg']*.6)+b['kg']*.25, -1):.0f}
	category = none
	bdacategory = Bombs
	subcategory = 0
	bulkheadProfiles = srf
	title = {b['title'].replace('"', '')}
	manufacturer = Kerbach Engineering
	description = {b['text_']} The fuze arms a set time after release, 1 second unless you change it in the part's menu. The blast reaches about {round(blast, -1 if blast > 99 else 0):.0f} m.
	tags = {b['tags']} general purpose gp bomb unguided dumb iron ww2 kerbach
	mass = {t:.4f}
	dragModelType = default
	maximum_drag = 0.02
	minimum_drag = 0.02
	angularDrag = 1
	crashTolerance = 5
	breakingForce = {200 if t < .7 else 2000}
	breakingTorque = {200 if t < .7 else 2000}
	maxTemp = 3600
	// Arms the warhead: Plugins/KerbachFuze.dll
	MODULE
	{{
		name = KerbachFuze
		armDelay = 1
	}}
	MODULE
	{{
		name = MissileLauncher
		shortName = {b['short']}
		missileType = bomb
		homingType = none
		guidanceActive = false
		thrust = 0
		cruiseThrust = 0
		dropTime = 0.2
		boostTime = 2.2
		cruiseTime = 80
		maxTurnRateDPS = 20
		// falls at up to about {round(fall, -1):.0f} m/s near the ground; the tail turns it into the wind, slower the longer the bomb
		useSimpleDrag = true
		simpleDrag = {drag:.4f}
		simpleCoD = 0,0,{-1.33*length:.2f}
		simpleStableTorque = {4*length:.1f}
		rndAngVel = 0.5
		liftArea = 0
		explModelPath = {b.get('blast', 'BDArmory/Models/explosion/explosionLarge')}
		explSoundPath = BDArmory/Sounds/explode1
		engageAir = false
		engageMissile = false
		engageGround = true
		engageSLW = false
	}}
	MODULE
	{{
		name = BDExplosivePart
		tntMass = {b['tnt']}
	}}
}}
""")); print('   ', round(fall), 'm/s, blast', round(blast), 'm, simpleDrag', round(drag, 4))

def paint(out):
    Q = 2; N = S*Q; rng = np.random.default_rng(50); im = Image.new('RGB', (N, N), (90, 92, 90)); D = ImageDraw.Draw(im); shade = Image.new('L', (N, N), 0); H = ImageDraw.Draw(shade)
    mark = Image.new('RGBA', (N, N), (0, 0, 0, 0)); T = ImageDraw.Draw(mark); q = lambda *a: [round(v*Q) for v in a]; dim = lambda c, k: tuple(min(255, int(v*k)) for v in c)
    here = os.path.dirname(os.path.abspath(__file__)); stencil = here+'/SairaStencilOne-Regular.ttf'
    def font(text, z): return ImageFont.truetype(stencil if text.isascii() else CYRILLIC, round(z*Q))
    for name, b in BOMBS.items():
        m = Bomb(name); C = b['colour']; dark, lit = dim(C, .55), dim(C, 1.32); second = b.get('second', C); x, y, w, h = m.rect('case'); X = lambda i: x+i*w/m.end; A_ = lambda a: y+(a % 360)/360*h; cx, cy = CELL[name]; pi = w/m.end
        D.rectangle(q(cx-7, cy-7, cx+1015, cy+386), fill=C); D.rectangle(q(*(v+d for v, d in zip(m.rect('second')[:2], (-6, -6))), m.rect('second')[0]+110, m.rect('second')[1]+110), fill=second)
        for i, (r0, r1) in [(p[0], (p[1], k[1])) for p, k in zip(b['case'][1:], b['case'][2:])]:     # a seam where the outline changes
            if i < 3 or i > m.end-2 or abs(r0-max(r for _, r in b['case'])) > .5 and i < b['body']-12: continue
            D.rectangle(q(X(i)-1.2, y-6, X(i)+.6, y+h+6), fill=dark); D.rectangle(q(X(i)+.6, y-6, X(i)+1.8, y+h+6), fill=lit)
        for i in b.get('seams', ()): D.rectangle(q(X(i)-1.2, y-6, X(i)+.6, y+h+6), fill=dark)
        H.rectangle(q(X(b['body'])-8, y-6, X(b['body']), y+h+6), fill=100); H.rectangle(q(x-6, y-6, X(.8), y+h+6), fill=120)
        for i, wide, c in b.get('bands', ()): i = m.cg if i == 'cg' else i; T.rectangle(q(X(i-wide/2), y-6, X(i+wide/2), y+h+6), fill=c+(255,))
        if 'stripe' in b:                                 # two thin lines along the case, one each side
            for a in (90, 270): T.rectangle(q(X(4), A_(a)-1.2, X(b['body']), A_(a)+1.2), fill=b['stripe']+(255,))
        if 'cone' in b:                                   # German colour code: a stripe on each quarter of the tail cone, between the fins
            i, c = b['cone']; e = m.end-(m.end-i)*.35
            for a in (0, 90, 180, 270, 360): T.rectangle(q(X(i), max(y-6, y+a/360*h-9), X(e), min(y+h+6, y+a/360*h+9)), fill=c+(255,))
        for i in b.get('strap', ()):                      # suspension band round the case
            z = X(m.cg+i); hw = max(1.1*pi, 4); H.rectangle(q(z-hw-4, y-6, z+hw+4, y+h+6), fill=150); H.rectangle(q(z-hw, y-6, z+hw, y+h+6), fill=20); D.rectangle(q(z-hw, y-6, z+hw, y+h+6), fill=dim(C, .82), outline=dark, width=Q)
            for a in (90, 270): D.rectangle(q(z-hw-3, A_(a)-5, z+hw+3, A_(a)+5), fill=(112, 114, 110), outline=dark, width=Q)
        rim = lambda i, a, s_: (s_*pi, s_/(2*math.pi*m.radius(i))*h)                                # s_ inches at that place on the strip, along and around
        for d, a in b.get('pocket', ()):                  # head of the electric fuze, set in the side of the case
            i = m.cg+d; u, v = rim(i, a, 1.7 if m.end < 70 else 2.1)
            for yy in ((A_(a),) if a else (y, y+h)):      # on the top line it is half at each edge of the strip
                H.ellipse(q(X(i)-u*1.5, yy-v*1.5, X(i)+u*1.5, yy+v*1.5), fill=140); D.ellipse(q(X(i)-u, yy-v, X(i)+u, yy+v), fill=(120, 122, 118), outline=dark, width=2*Q); D.ellipse(q(X(i)-u*.5, yy-v*.5, X(i)+u*.5, yy+v*.5), fill=(156, 132, 78), outline=(50, 48, 40), width=Q)
        for i in b['lugs']:                               # welded plate under each lug
            u, v = rim(m.cg+i, 0, b['lug'][0]*1.5)
            for ya, yb in ((y-10, y+v*.7), (y+h-v*.7, y+h+10)): H.rectangle(q(X(m.cg+i)-u-5, max(ya-5, y-8), X(m.cg+i)+u+5, min(yb+5, y+h+8)), fill=120); D.rectangle(q(X(m.cg+i)-u, ya, X(m.cg+i)+u, yb), fill=dim(C, 1.1), outline=dark, width=Q)      # half at each edge of the strip
        for i, a in b.get('plugs', ()):
            for a in (a, -a): u, v = rim(m.cg+i, a, 4.4); H.ellipse(q(X(m.cg+i)-u, A_(a)-v, X(m.cg+i)+u, A_(a)+v), fill=150)
        i, one, two, ink = b['text']; big = {1: 58, 2: 50}.get(len(one), 34)
        def words(at, l1, l2, z1):                       # left side, and the same turned over on the right
            f1, f2 = font(l1, z1), font(l2 or 'x', 15 if l2.startswith('KERBACH') else 28); wide = max(f1.getlength(l1), f2.getlength(l2)); room = (X(b['case'][-3][0] if b['end'] == 'tip' else b['body']-10)-X(at))*Q-8*Q
            if 'text2' in b: room = min(room, (X(m.cg)-X(b['text'][0]))*Q-8*Q)
            if wide > room: k = room/wide; f1, f2 = font(l1, z1*k), font(l2 or 'x', f2.size/Q*k); wide = room
            tag = Image.new('RGBA', (int(wide)+4, 96*Q), (0, 0, 0, 0)); G = ImageDraw.Draw(tag); G.text((0, 34*Q), l1, ink+(255,), f1, anchor='lm'); G.text((0, 72*Q), l2, ink+(255,), f2, anchor='lm')
            mark.alpha_composite(tag, tuple(q(X(at), A_(100)-48))); mark.alpha_composite(tag.rotate(180), tuple(q(X(at), A_(260)-48)))
        words(i, one, two, big)
        if 'text2' in b: words(m.cg+1.5, *b['text2'], 30)
        if b['fin']:
            fx, fy, fw, fh = m.rect('fin'); xs, rs = zip(*b['fin']); F = lambda i, r: ((fx+(i-min(xs))/(max(xs)-min(xs))*fw)*Q, (fy+(max(rs)-r)/(max(rs)-min(rs))*fh)*Q); D.rectangle(q(fx-7, fy-7, fx+fw+7, fy+fh+7), fill=C)
            D.line([F(*p) for p in b['fin'][:3]], fill=lit, width=4*Q); root_ = [b['fin'][0]]+b['fin'][3:][::-1]
            H.line([F(*p) for p in root_], fill=150, width=14*Q); (xa, ra), (xb, rb) = b['fin'][0], b['fin'][-1]
            for k in np.linspace(.08, .95, 9): px, py = F(xa+(xb-xa)*k, ra+(rb-ra)*k+.07*(max(rs)-min(rs))); D.ellipse((px-3*Q, py-3*Q, px+3*Q, py+3*Q), fill=dark); D.ellipse((px-2*Q, py-2.6*Q, px+2*Q, py+1.4*Q), fill=lit)      # spot welds and rivets along the root
        for n in ('sheet', 'second'):
            a, c, e, f = m.rect(n); k = dim(C if n == 'sheet' else second, 1.25); D.rectangle(q(a, c, a+e, c+3), fill=k); D.rectangle(q(a, c+f-3, a+e, c+f), fill=k)
        a, c, e, f = m.rect('cap'); H.ellipse(q(a, c, a+e, c+f), fill=90); D.ellipse(q(a+14, c+14, a+e-14, c+f-14), fill=dim(C, .75), outline=dark, width=Q); D.ellipse(q(a+21, c+21, a+e-21, c+f-21), fill=(130, 130, 124))
    D.rectangle(q(0, SWATCH_['steel'][1]-10, S, S), fill=(110, 112, 108))
    for n, c in dict(steel=(124, 126, 122), dark=(58, 60, 60), brass=(164, 138, 78), eye=(124, 126, 122), shiny=(116, 118, 112)).items(): x, y, w, h = SWATCH_[n]; D.rectangle(q(x-8, y-8, x+w+8, y+h+8), fill=c)
    x, y, w, h = SWATCH_['eye']; D.ellipse(q(x+13, y+8, x+27, y+28), fill=(22, 23, 20)); D.arc(q(x+12, y+7, x+28, y+29), 20, 160, fill=(170, 172, 168), width=2*Q)
    x, y, w, h = SWATCH_['shiny']; D.ellipse(q(x+8, y+8, x+32, y+32), fill=(150, 130, 84), outline=(46, 46, 42), width=2*Q); D.line(q(x+13, y+20, x+27, y+20), fill=(40, 40, 36), width=2*Q)
    noise = lambda n: (lambda a: ((a-a.mean())/a.std()*.2).astype('f4'))(np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4'))
    small = lambda i: np.asarray(i.resize((S, S), Image.BOX), 'f4'); blot, mid, fine = noise(28), noise(240), noise(1400); rgb = small(im); g = small(mark); al = g[..., 3:]/255
    wear = np.clip(1.2-np.clip((mid+.5*fine-.42)*5, 0, 1), .15, .94)[..., None]; col = np.where(al > 0, g[..., :3]/np.maximum(al, 1e-3), 0); rgb = rgb*(1-al*wear)+np.minimum(col, 255)*al*wear
    rgb *= (1+.2*blot+.12*mid+.07*fine)[..., None]; rgb *= (1-.42*np.asarray(shade.resize((S, S), Image.BOX).filter(ImageFilter.GaussianBlur(4)), 'f4')/255)[..., None]
    chip = np.clip((mid*.8+fine*.7+blot*.4-.46)*7, 0, 1)[..., None]*.5; rgb = rgb*(1-chip)+np.array((122, 122, 112), 'f4')*chip                          # scuffs down to bare metal
    Image.fromarray(np.clip(rgb, 0, 255).astype('u1')).save(f'{out}/{SHEET}.png')

CYRILLIC = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'      # the stencil font has no Russian letters
if __name__ == '__main__':
    if len(sys.argv) > 2: config(sys.argv[2], *model(sys.argv[2], sys.argv[1]), sys.argv[1])          # one bomb: bombs.py OUTDIR sc50
    else:                                                                                           # a fresh Blender for each, because the .mu add-on loads only once
        paint(sys.argv[1])
        for n in BOMBS: subprocess.run([sys.executable, __file__, sys.argv[1], n], check=True)
