"""Bomber turrets with a glazed dome: one builder for all of them. The dome turns, the guns swing up and down through its slots.
Pictures: kerbach_domes.png (dome_sheet.py) for ring and dome, the guns' picture for barrels. Inside view: dome_iva.py, from the same figures.
Usage: python dome_turrets.py OUTDIR [id]   writes <id>.mu and <id>.cfg.
New turret = one DOMES line; its place on the pictures follows from its position in the table, so add new ones at the END (room for 12).
Never move H, P or the guns of a finished turret: saved craft depend on them. Heights are metres above the aircraft's skin."""
from ball_turrets import *
import numpy as np, glazing
from scipy.interpolate import PchipInterpolator
from shapely.geometry import Point, Polygon
from shapely.ops import unary_union
# prof = outline of the dome, (height, radius) from the edge of its roof down; roof = height of its middle; H = height of the guns' axis; P = axis to muzzles; guns = (sideways, up) of each, left is +
# slot = half width of the slots; panes = (from, to, from, to): degrees round the dome (0 ahead, left is +), part of the way down; both = mirrored to the other side; cap = roof of glass or metal
# shroud = (x, radius) stations of the cover round each barrel; eye = (ahead, up) of the gunner's eyes from the axis; kg without ammunition, my estimates unless noted
Dome = namedtuple('Dome', 'title short gun prof roof H P guns slot panes both cap shroud eye pitch kg rounds cost tags text speed look', defaults=(None,))      # look = (name of this look, the other look's id, its name)
DOMES = dict(
 defiant_turret=Dome('Boulton Paul Turret', 'Boulton Paul', 'browning303', ((.50, .22), (.455, .36), (.37, .455), (.24, .50), (.02, .50)), .52, .22, .98, ((.30, .055), (.30, -.055), (-.30, .055), (-.30, -.055)), .042,
  ((-25, 25, .08, .66),), ((50, 92, .08, .66), (97, 136, .08, .66), (141, 175, .08, .66)), 'glass', (), (-.10, .10), (-5, 80), 260, 2400, 850, 'boulton paul defiant halifax browning 303 7.7mm machinegun british',
  "The powered turret of the Defiant fighter, with four .303 Brownings. Each one does little damage, but together they fire 4,600 rounds a minute. Switch to the Lancaster's taller tail turret, which carried the same four guns.", (60, 60), ('Defiant', 'fn20_look', 'Lancaster Tail')),
 hdl151_turret=Dome('HDL 151 Turret', 'HDL 151', 'mg151', ((.60, .20), (.55, .36), (.44, .46), (.30, .50), (.02, .50)), .62, .26, 1.15, ((-.17, 0),), .055,
  ((-5, 42, .05, .70), (-62, -36, .05, .70)), ((66, 102, .05, .70), (107, 142, .05, .70), (147, 176, .05, .70)), 'glass', ((.56, .050), (.62, .074), (.80, .078)), (-.10, .10), (-5, 80), 240, 500, 650, 'hdl151 mauser mg151 20mm cannon german fw200 condor do24 bv138',
  "The dorsal turret of the Fw 200 Condor and of German flying boats, with one MG 151/20 beside the gunner. A single gun, but every hit counts.", (60, 60)),
 mv3_turret=Dome('MV-3 Turret', 'MV-3', 'ubt', ((.47, .16), (.42, .28), (.32, .38), (.18, .435), (.02, .44)), .49, .18, 1.00, ((0, 0),), .045,
  (), ((14, 50, .06, .40), (14, 50, .45, .78), (55, 98, .06, .40), (55, 98, .45, .78), (103, 140, .06, .40), (103, 140, .45, .78)), 'metal', ((.52, .026), (.56, .048), (.70, .050)), (-.12, .16), (-5, 80), 130, 200, 450, 'mv3 berezin ubt 12.7mm machinegun soviet russian il4 li2 pe8',
  "The light dorsal turret of the Il-4 bomber, with one fast-firing Berezin. The gunner turns it by hand, so it is slower to follow a target than a powered turret.", (45, 50)),
 g4m_turret=Dome('G4M Dorsal Turret', 'G4M Dorsal', 'type99', ((.45, .18), (.39, .32), (.28, .43), (.15, .49), (.02, .50)), .47, .17, .90, ((-.17, 0),), .055,
  tuple((a, b, c, d) for a, b in ((-9, 22), (27, 60), (65, 102), (107, 140), (145, 175), (-66, -36), (-104, -71), (-140, -109), (-175, -145)) for c, d in ((.05, .38), (.44, .76))), (), 'glass', ((.36, .044), (.40, .064), (.56, .066)), (-.12, .12), (-5, 80), 170, 360, 500, 'type99 20mm cannon japanese navy g4m betty h8k',
  "The dorsal turret of the later G4M bombers, with one short 20 mm Type 99 cannon. Light for a cannon turret, but its shells are slow, so hold your fire until they get close.", (50, 50)),
 delta_turret=Dome('Caproni-Lanciani Delta Turret', 'Delta', 'breda', ((.41, .20), (.35, .36), (.25, .48), (.13, .55), (.02, .57)), .43, .13, 1.00, ((-.16, 0),), .050,
  ((-3, 92, .10, .88), (97, 176, .10, .88), (-176, -102, .10, .88)), (), 'metal', ((.44, .030), (.48, .055), (.64, .058)), (-.12, .10), (-3, 80), 150, 350, 400, 'caproni lanciani delta breda safat 12.7mm machinegun italian cant z1007 ca311',
  "The low, almost flat turret on the back of the CANT Z.1007 and many Caproni bombers, with one 12.7 mm Breda. No other turret here sits lower on the aircraft.", (50, 50)),
 bristol_turret=Dome('Bristol B.17 Turret', 'Bristol B.17', 'hispano', ((.49, .24), (.43, .42), (.32, .56), (.18, .645), (.02, .66)), .52, .20, 1.75, ((.36, 0), (-.36, 0)), .070,
  ((-24, 24, .05, .78),), ((46, 90, .05, .78), (95, 176, .05, .78)), 'glass', ((.735, .036), (.78, .054), (1.25, .070)), (-.10, .12), (-5, 70), 650, 600, 1450, 'bristol b17 hispano 20mm cannon british lincoln shackleton',
  "The heavy turret of the Lincoln bomber, with two 20 mm Hispano cannons. It weighs as much as a small car, and little that flies into its fire comes home.", (55, 55)),
 pe8_turret=Dome('Pe-8 Cannon Turret', 'Pe-8 Turret', 'shvak', ((.66, .22), (.59, .40), (.44, .53), (.24, .58), (.02, .58)), .69, .28, 1.25, ((0, 0),), .060,
  (), ((13, 50, .05, .30), (13, 50, .35, .58), (13, 50, .63, .85), (55, 96, .05, .30), (55, 96, .35, .58), (55, 96, .63, .85), (101, 138, .05, .30), (101, 138, .35, .58), (101, 138, .63, .85), (143, 175, .05, .30), (143, 175, .35, .58), (143, 175, .63, .85)), 'glass', ((.49, .024), (.54, .052), (.74, .055)), (-.12, .17), (-5, 75), 280, 400, 700, 'tat ken petlyakov pe8 shvak 20mm cannon soviet russian',
  "The tall glass turret of the four-engined Pe-8, with one ShVAK. It fires fast for a cannon, and the gunner has the best view of any turret here.", (50, 50)))
# Second looks: same axis and guns as the first (looks share them), another dome in the same .mu file. The view from inside stays the first look's.
DOMES['fn20_look'] = DOMES['defiant_turret']._replace(prof=((.66, .24), (.61, .38), (.48, .47), (.28, .50), (.02, .50)), roof=.69, look=None,
  panes=((-27, -10, .05, .40), (-7, 7, .05, .40), (10, 27, .05, .40), (-27, 27, .45, .74)), both=tuple((a, b, c, d) for a, b in ((47, 76), (80, 108), (112, 140), (144, 175)) for c, d in ((.05, .25), (.29, .49), (.53, .74))))
DOMES['edl131_turret'] = Dome('EDL 131 Turret', 'EDL 131', 'mg131', ((.46, .16), (.42, .28), (.32, .38), (.18, .435), (.02, .44)), .48, .18, .86, ((-.15, 0),), .050,
  ((-6, 46, .05, .78), (-62, -38, .05, .78)), ((62, 112, .05, .78), (118, 175, .05, .78)), 'glass', ((.36, .034), (.42, .050), (.62, .052)), (-.10, .12), (-5, 80), 150, 500, 480, 'edl131 mauser rheinmetall mg131 13mm machinegun german do217 ju188 he177 he111',
  "The electric dorsal turret of the Do 217 and the Ju 188, with one fast 13 mm MG 131 beside the gunner. Small and light, and quicker to turn than the turrets that gunners had to push around by hand.", (60, 70))
PARTS = [q for q in DOMES if q.endswith('_turret')]
CELL, INNER, COLS = 612, 392, 4                         # places on the picture: outsides in four columns at the left, linings in four at the right, collar and plain paint below; both seen from above, unrolled from the middle of the roof, ahead at the top
SIZE_D = (4096, 2048)
def spot(id):
    i = list(DOMES).index(id); assert i < 3*COLS, 'the picture is full'; return (8+i % COLS*(CELL+8), 8+i//COLS*(CELL+8), CELL, CELL), (2492+i % COLS*(INNER+8), 8+i//COLS*(CELL+8), INNER, INNER)
RECT_D = dict(collar=(12, 1892, 1800, 140), plain=(1840, 1892, 140, 140), metal=(2000, 1892, 140, 140), dark=(2160, 1892, 140, 140), trim=(2320, 1892, 140, 140), deck=(2492, 1880, 160, 160))
for q in DOMES: RECT_D[q+'_out'], RECT_D[q+'_in'] = spot(q)
RIM, CUP = .030, .170                                   # how far the ring stands out from the dome, and how deep the cup under it is; Fittings.cs builds the fairings of turret spots round them
def area(uv): return abs(sum(uv[i-1][0]*uv[i][1]-uv[i][0]*uv[i-1][1] for i in range(len(uv))))      # twice a face's area on the picture; make() refuses faces without one
class C(S):
    """S on the domes' picture."""
    rects = RECT_D
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_D[name]; return (x+u*w)/SIZE_D[0], 1-(y+v*h)/SIZE_D[1]
    def face(s, pts, uv, out):
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        if n.length > 1e-10 and area(uv) > 1.2e-9: super().face(pts, uv, out)
def way(k):
    """How far down the wall each station of the outline is, from 0 to 1."""
    d = [0]
    for a, b in zip(k.prof, k.prof[1:]): d.append(d[-1]+math.dist(a, b))
    return [q/d[-1] for q in d]
def along(k, v):
    """(height, radius) at part v of the way down."""
    w = way(k); i = max(j for j in range(len(w)-1) if w[j] <= v+1e-9); t = (v-w[i])/(w[i+1]-w[i]); return tuple(a+(b-a)*t for a, b in zip(k.prof[i], k.prof[i+1]))
def panes(k): return list(k.panes)+[(s*a if s > 0 else -b, b if s > 0 else -a, c, d) for a, b, c, d in k.both for s in (1, -1)]
def slots(k):
    """The slots the guns move through: outlines on the wall [(degrees, part of the way down)] and on the roof [(sideways, ahead)], from the lowest to the highest aim and a little more."""
    lo, hi = k.pitch[0]-7, k.pitch[1]+5; out = []
    for q in sorted({g[0] for g in k.guns}):
        ups = [u for g, u in k.guns if g == q]; L_, R_, roof = [], [], []
        for i in range(61):
            v = i/60; h, r = along(k, v)
            if abs(q) >= r: continue
            f = max(1e-6, math.sqrt(r*r-q*q)); a = math.degrees(math.atan2(h-k.H, f)); e = math.degrees(math.asin(min(1, max(map(abs, ups))/max(f, 1e-6))))
            if lo-e <= a <= hi+e: L_.append((math.degrees(math.asin(max(-1, (q-k.slot)/r))), v)); R_.append((math.degrees(math.asin(min(1, (q+k.slot)/r))), v))
        h, r = k.prof[0]
        if L_ and L_[0][1] == 0: b = (h-k.H)/math.tan(math.radians(hi)); x0, x1 = max(-r, q-k.slot), min(r, q+k.slot); roof = [(x, math.sqrt(r*r-x*x)) for x in (x0+(x1-x0)*i/6 for i in range(7))]; roof += [(roof[-1][0], min(b, roof[-1][1])), (roof[0][0], min(b, roof[0][1]))]
        out.append((L_+R_[::-1], roof))
    return out
class Shell(glazing.Chart):
    """The dome as one smooth skin, unrolled from the middle of its roof: chart = distance along the skin from there, in the direction seen from above (left +, ahead +)."""
    def __init__(s, k):
        s.k = k; P = np.array([(0, k.roof)]+[(r, h) for h, r in k.prof]); d = np.r_[0, np.cumsum(np.hypot(*np.diff(P, axis=0).T))]; f = PchipInterpolator(np.r_[-d[:0:-1], d], np.r_[P[:0:-1]*(-1, 1), P]); t = np.linspace(0, d[-1], 400); q = f(t)
        l = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; s.l, s.q, s.S = l, q, l[-1]; s.stations = np.interp(d, t, l); s.v = way(k); n = 60; super().__init__(s.at_, s.normal_, [(s.S*math.sin(2*math.pi*i/n), s.S*math.cos(2*math.pi*i/n)) for i in range(n)])
    def rh(s, d): return float(np.interp(d, s.l, s.q[:, 0])), float(np.interp(d, s.l, s.q[:, 1]))
    def at_(s, x, z): d = math.hypot(x, z); r, h = s.rh(min(d, s.S)); return (x/d*r, h, z/d*r) if d > 1e-9 else (0, h, 0)
    def normal_(s, x, z):
        d = math.hypot(x, z)
        if d < 1e-6: return (0, 1, 0)
        a, b = max(0, min(d, s.S)-.008), min(s.S, d+.008); (r0, h0), (r1, h1) = s.rh(a), s.rh(b); n = math.hypot(r1-r0, h1-h0); return ((h0-h1)/n*x/d, (r1-r0)/n, (h0-h1)/n*z/d)
    def down(s, v): return float(np.interp(v, s.v, s.stations[1:]))      # part of the way down the wall -> distance along the skin
    def wall(s, t, v): d, t = s.down(v), math.radians(t); return d*math.sin(t), d*math.cos(t)
    def roof(s, x, z): r = math.hypot(x, z); d = float(np.interp(r, s.q[:, 0], s.l)); return (x/r*d, z/r*d) if r > 1e-9 else (0., 0.)
    def cuts(s):
        """Windows and slots as polygons on the chart."""
        k = s.k; gaps = []; top = s.stations[1]
        for w, r in slots(k):
            p = [Polygon([s.wall(*q) for q in w]).buffer(0)]+([Polygon([s.roof(*q) for q in r]).buffer(0)] if r else []); gaps.append(glazing.rounded(unary_union([q.buffer(.004) for q in p]).buffer(-.004), .015))
        clear = unary_union([g.buffer(.026) for g in gaps]); out = [(g, 'open') for g in gaps]; row = []
        for a, b, c, d in panes(k): n = max(2, math.ceil((b-a)/4)); row.append(Polygon([s.wall(a+(b-a)*i/n, c) for i in range(n+1)]+[s.wall(b+(a-b)*i/n, d) for i in range(n+1)]))
        if k.cap == 'glass': row += glazing.parts(Point(0, 0).buffer(top*.86, quad_segs=9).difference(unary_union([glazing.box(-.011, -1, .011, 1), glazing.box(-1, -.011, 1, .011)])))
        for p in row: out += [(q, 'glass') for q in glazing.parts(glazing.rounded(p.difference(clear)))  if q.area > .0012]
        return out
    def uv(s, id, part): return lambda x, z: C.at(id+part, .5+x/s.S/2*.98, .5-z/s.S/2*.98)
def shell(b, k, id, panes=None, inside=False):
    """Skin, lining, window edges and glass; inside = only what the gunner sees of it."""
    s = Shell(k); s.build(s.cuts(), None if inside else b, b, b, panes, s.uv(id, '_out'), s.uv(id, '_in'), lambda u, v: b.at('trim', u, v), None if inside else (.006, 5)); return s

def barrels(k):
    L = 2*k.P; g = S(L); d = DRAW[k.gun]
    for q, u in k.guns:
        n = len(g.v)
        if k.gun == 'browning303':                      # four of them, so simpler than the single gun, with the cone that hides the flash
            g.cap('disc', 0, .0215, 6, k=.42); g.tube('t_dark', [(0, .0215), (.075, .0125), (.085, .0178)], 6); g.tube('jacket303', [(.085, .0178), (k.P-.20, .0180)], 8)
        elif k.gun == 'hispano': g.barrel('t_dark', [(0, .0195), (.085, .0195), (.088, .0155), (.430, .0160)], .010, 8); g.tube('spring', [(.430, .0255), (.640, .0265)], 8); g.tube('t_steel', [(.640, .0320), (.760, .0320)], 8)
        else: d.muzzle(g, d.front)
        if k.gun == 'type99': g.tube('t_cast', [(.319, .0190), (.322, .0365)], 8); g.tube('jacket99', [(.322, .0365), (.50, .0365)], 8)
        if k.shroud: g.tube('t_dark', [(k.shroud[0][0], .010)]+list(k.shroud)+[(k.P-.20, k.shroud[-1][1])], 10)      # far enough in to meet the dome at every angle
        for i in range(n, len(g.v)): g.v[i] = g.v[i]+V((q, u, 0))
    return g, L

# ---- what stands inside: seen through the glass and from the gunner's seat (dome_iva.py, which paints its picture)
LABEL = dict(mg131='KAL .50', browning303='KAL .303', ubt='KAL .50', breda='KAL .50', mg151='KAL 20MM', hispano='KAL 20MM', shvak='KAL 20MM', type99='KAL 20MM')
SIZE_V = (2048, 512)
RECT_V = dict(tub=(12, 12, 600, 170), pad=(632, 12, 128, 128), belt=(780, 12, 180, 100), reticle=(980, 12, 256, 256), green=(1256, 12, 64, 64), dark=(1340, 12, 64, 64), frame=(1424, 12, 64, 64))
for i_, q_ in enumerate(('KAL .303', 'KAL .50', 'KAL 20MM')): RECT_V[q_] = (12+i_*276, 202, 256, 128)
class I(S):
    """S on the picture of the furniture, kerbach_dome_iva.png."""
    rects = RECT_V
    @staticmethod
    def at(name, u, v): x, y, w, h = RECT_V[name]; return (x+u*w)/SIZE_V[0], 1-(y+v*h)/SIZE_V[1]
def furniture():
    from turret_iva import material; return material('kerbach_dome_iva', 'KSP/Alpha/Cutoff', 'kerbach_dome_iva', cut=.5)
def breeches(k):
    """The guns behind their barrels and the cradles that carry them; they swing up and down."""
    L = 2*k.P; g, n = S(L), I(L)
    for q, h in k.guns:
        n0 = len(g.v); g.gun = k.gun; DRAW[k.gun].body(g); g.gun = None
        for i in range(n0, len(g.v)): g.v[i] = g.v[i]+V((q, h, 0))
        d = VIEW[k.gun]; n.blk('frame', d[0]+.05, d[0]+.45, h+d[2]-.034, h+d[2], .026, q, own=True)       # cradle
    r = k.prof[-1][1]; side = max(abs(q) for q, h in k.guns)+.075; back = -min(r-.07, math.sqrt((r-.022)**2-side**2))      # the pivot is at ahead = 0
    [cut_off(m, back) for m in (g, n)]; return g, n
def cut_off(m, z):
    """Pushes what lies behind the plane ahead = z onto it, so that the end stays closed: a long gun (Bristol) would reach out through the back of the dome."""
    if min(p.z for p in m.v) >= z: return
    m.v = [V((p.x, p.y, max(p.z, z))) for p in m.v]; F, T, i = [], [], 0
    for f in m.f:
        t = m.uv[i:i+len(f)]; i += len(f); n = sum((m.v[f[j-1]].cross(m.v[f[j]]) for j in range(len(f))), V((0, 0, 0)))
        if n.length > 1e-7: F.append(f); T += t
    m.f, m.uv = F, T
def fittings(k):
    """Gunsight on its bar across the dome, with grips, and the glass its ring glows on."""
    L = 2*k.P; w, t = I(L), I(L); ex, ey = k.eye; sx = k.P-.34; bar = min(.24, math.sqrt(max(.01, along(k, .5)[1]**2-.34**2))*.8)
    w.blk('dark', sx-.02, sx+.05, ey-.135, ey-.060, .050, own=True); w.bar('frame', sx+.02, 0, ey-.120, .010, bar, 6, '')
    for z in (1, -1): w.blk('dark', sx-.004, sx+.004, ey-.060, ey+.060, .004, z*.056, own=True, skip='b'); w.blk('dark', sx+.008, sx+.034, ey-.250, ey-.115, .013, z*bar*.75, own=True)
    w.blk('dark', sx-.004, sx+.004, ey+.060, ey+.068, .060, own=True); t.face([t.p(sx, a, ey+u) for a, u in ((-.052, -.052), (.052, -.052), (.052, .052), (-.052, .052))], [t.at('reticle', *q) for q in ((0, 1), (1, 1), (1, 0), (0, 0))], V((0, 0, -1)))
    return w, t

def dome(out, id):
    k = DOMES[id]; H, P, R_ = k.H, k.P, k.prof[-1][1]; root, mat = begin(id); skin = mat.copy(); skin.name = 'kerbach_domes'
    for i in skin.mumatprop.texture.properties: i.tex = i.tex.replace('kerbach_guns', 'kerbach_domes')
    base = empty('turretBase', (0, 0, 0), 0, root); base.rotation_euler = (0, 0, math.pi); yaw = empty('yawTransform', (0, 0, 0), 0, base); pitch = empty('pitchTransform', (0, 0, H), 0, yaw)
    y = C(0); n = 40; c = [(math.sin(2*math.pi*j/n), math.cos(2*math.pi*j/n)) for j in range(n+1)]                                       # a low ring in the aircraft's skin, and under it a cup that draws in: nothing stands out below the ring (User 2026-12-29)
    E_ = R_+RIM
    for (h0, r0), (h1, r1), v0, v1, up in (((.034, R_-.004), (.034, E_-.015), 0, .10, 9), ((.034, E_-.015), (.012, E_), 0, .10, 1), ((.012, E_), (-.012, E_), .02, .14, 0), ((-.012, E_), (-.016, R_-.004), 0, .10, -9), ((-.016, R_-.004), (-CUP, .72*R_), .12, .98, -1)):
        for j in range(n):
            (p0, q0), (p1, q1) = c[j], c[j+1]; u0, u1 = (j % 10)/10, (j % 10+1)/10; y.face([V((r*a, h, r*b)) for h, r, a, b in ((h0, r0, p0, q0), (h1, r1, p0, q0), (h1, r1, p1, q1), (h0, r0, p1, q1))], [y.at('collar', *q) for q in ((u0, v0), (u0, v1), (u1, v1), (u1, v0))], V((p0+p1, up, q0+q1)))
    y.face([V((.72*R_*p, -CUP, .72*R_*q)) for p, q in c[:-1]], [y.at('dark', .5+.4*p, .5+.4*q) for p, q in c[:-1]], V((0, -1, 0)))       # closed underneath; seen from inside it is invisible, so it never blocks the gunner's view
    for r0, r1, m in ((R_+.002, .27, 'deck'), (.27, 0, 'dark')):      # the floor round the gunner, just above the aircraft's skin, which would cut through anything deeper; he sits in the dark opening
        for (p0, q0), (p1, q1) in zip(c, c[1:]): f = [(r0, p0, q0), (r0, p1, q1), (r1, p1, q1), (r1, p0, q0)][:4 if r1 else 3]; y.face([V((r*p, .022 if m == 'deck' or r else .020, r*q)) for r, p, q in f], [y.at(m, .5+.49*r*p/R_, .5+.49*r*q/R_) for r, p, q in f], V((0, 1, 0)))
    b, w_ = C(0), S(0); shell(b, k, id, w_); g, L = barrels(k); pane = glazing.glass(); inner, furn = breeches(k), fittings(k); paint = furniture()
    O = [y.make('TurretRing', skin, yaw, AIM), b.make('TurretDome', skin, yaw, AIM), g.make('Cowl', mat, pitch, AIM)]; O.append(w_.make('DomeGlass', pane, O[1], AIM)); O.append(inner[0].make('Breech', mat, pitch, AIM)); O.append(inner[1].make('Mounting', paint, pitch, AIM))
    sight = empty('SightMount', (0, 0, H), 0, yaw); O.append(furn[0].make('Sight', paint, sight, AIM)); total = sum(len(o.data.polygons) for o in O); print(id, 'total', total, 'triangles'); assert total <= 9400      # as much as a fighter's cockpit
    if k.look: b2, w2 = C(0), S(0); k2 = DOMES[k.look[1]]; assert (k2.H, k2.P, k2.guns) == (H, P, k.guns); shell(b2, k2, k.look[1], w2); o2 = b2.make('TurretDome2', skin, yaw, AIM); w2.make('DomeGlass2', pane, o2, AIM)
    circle = [(math.cos(math.pi/6*j), math.sin(math.pi/6*j)) for j in range(12)]
    hull(O[0], 'RingHull', [AIM@V((r*p, h, r*q)) for h, r in ((-.10, .8*R_), (-.012, E_), (.02, E_)) for p, q in circle], 0)
    hull(O[1], 'DomeHull', [AIM@V((r*p, h, r*q)) for h, r in k.prof for p, q in circle], 0)
    if k.look: hull(o2, 'DomeHull2', [AIM@V((r*p, h, r*q)) for h, r in k2.prof for p, q in circle], 0)
    for i, (q, u) in enumerate(k.guns): hull(O[2], f'GunHull{i+1}', [AIM@g.p(x, q+.028*a, u+.028*z) for x in (0, P-R_*.8) for a, z in circle[::2]], L)
    for q, u in k.guns:
        for n_, x in (('fireTransform', 0), ('muzzleTransform', -.16), ('muzzleTransform', -.30)): empty(n_, (q, P-x, u), 0, pitch)
    e = empty('shellEject', (k.guns[0][0], .15, -.10), 0, pitch); e.rotation_euler = (math.radians(-90), 0, 0)
    hatch(yaw, .10, 25, R_); export(root, f'{out}/{id}.mu', len(k.guns))

LOOKS = '''	MODULE
	{{
		name = ModulePartVariants
		baseVariant = {2}
		useMultipleDragCubes = false
		VARIANT
		{{
			name = {2}
			displayName = {0}
			primaryColor = #e8e8ea
			secondaryColor = #26303a
			GAMEOBJECTS
			{{
				TurretDome = true
				TurretDome2 = false
			}}
		}}
		VARIANT
		{{
			name = {3}
			displayName = {1}
			primaryColor = #26303a
			secondaryColor = #e8e8ea
			GAMEOBJECTS
			{{
				TurretDome = false
				TurretDome2 = true
			}}
		}}
	}}
'''
def dome_config(id, here):
    k = DOMES[id]; n = len(k.guns); real = next((g for g in GUNS if g.title and k.gun in (g.sound, g.id) and g.id.startswith(k.gun)), None); a = 'ammunition boxes'; kind = {'303': '.303', '50C': '.50 cal', '20m': '20 mm'}[real.ammo[:3]]
    text = f"{k.text} There is room for one kerbal, who climbs in at the back; the {'guns also fire' if n > 1 else 'gun also fires'} without one. It holds {k.rounds:,} rounds and also draws from other {kind} {a}."
    g = real._replace(id=id+('303' if kind == '.303' else ''), title=k.title, short=k.short, port=None, kg=k.kg, rpm=real.rpm*n, heat=round(real.heat/n, 1), cost=k.cost, tags=k.tags+' turret bomber', text=text); t = config(g, here).replace(id+'303', id)
    for u, v in (('yawSpeedDPS = 90', f'yawSpeedDPS = {k.speed[1]}'), ('pitchSpeedDPS = 70', f'pitchSpeedDPS = {k.speed[0]}'), ('minPitch = -22', f'minPitch = {k.pitch[0]}'), ('maxPitch = 50', f'maxPitch = {k.pitch[1]}'), ('\tdragModelType', '\tCrewCapacity = 1\n\tdragModelType')): assert t.count(u) == 1, (id, u); t = t.replace(u, v)
    import re
    t, c = re.subn(r'(?m)^(\t\t(?:amount|maxAmount) = ).*$', rf'\g<1>{k.rounds}', t); assert c == 2; i = t.rindex('}')
    if k.look: t = t[:i]+LOOKS.format(k.look[0], k.look[2], *(q.lower().replace(' ', '') for q in (k.look[0], k.look[2])))+t[i:]; i = t.rindex('}')
    import turret_fairing
    return turret_fairing.added(t[:i]+f'\tINTERNAL\n\t{{\n\t\tname = kerbachTurret_{id.removesuffix("_turret")}\n\t}}\n'+t[i:], 'dome')      # built by dome_iva.py

if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2: print('==', sys.argv[2]); dome(*sys.argv[1:3]); open(f'{sys.argv[1]}/{sys.argv[2]}.cfg', 'w').write(tagged(snap(dome_config(sys.argv[2], os.path.dirname(os.path.abspath(__file__))))))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in PARTS]
