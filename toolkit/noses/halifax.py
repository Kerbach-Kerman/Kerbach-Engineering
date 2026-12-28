"""Handley Page Halifax B.II Series IA (the same nose as on the B.III): shape off the drawing, furniture and data. Loaded by big_shapes.py and big_cockpits.py; see toolkit/README.md, Medium and heavy cockpits."""
from big_shapes import *
from shapely.geometry import LineString, Point
from shapely.ops import unary_union

# ---- Handley Page Halifax. A. Granger's 1:72 sheet 2 of 3 (halifax-3.jpg, airwar.ru), 116.4 pixels a metre by its own scale bar; side and top view of the B.II Series IA, sections A to E of the B.I. Numbers below are pixels of that scan: X = side view, Y = its height, half = distance from the middle.
# The windscreen and the big windows differ from side to side, so there are two bodies, 'body' for the right half and 'port' for the left, and two windscreens. From the hoop behind the windscreen on, the canopy is the fuselage itself.
PX, X0, Y0 = 116.4, 106.5, 1300; L = 757/PX-X0/PX; R = 481; K = 311; XK, HOOP = K*L/(R-1), (K+1)*L/(R-1)      # end = the frame behind the astrodome; the deck ends at one row of points, the full fuselage starts at the next
mx, mz = lambda X: (X-X0)/PX, lambda Y: (Y0-Y)/PX
def root(*t): a = np.array(t, float); f = PchipInterpolator(np.sqrt(np.maximum(0, a[:, 0]-X0)), a[:, 1]); return lambda X: float(f(math.sqrt(max(0, X-X0))))
HALF = root((X0, 0), (107, 6), (110, 13), (115, 19), (120, 23.5), (134, 31.5), (160, 42.5), (180, 50), (200, 56), (247, 67), (302, 77), (340, 83.5), (386, 89.5), (440, 93.5), (500, 97), (560, 98), (760, 98.5))
DECK = root((X0, 1300), (107, 1283), (110, 1267), (115, 1257), (120, 1250), (134, 1238), (160, 1221), (180, 1209.5), (200, 1200), (247, 1186), (302, 1174), (340, 1167), (386, 1159), (440, 1151), (466, 1146), (500, 1141), (530, 1137)); ROOF = root((X0, 1095.5), (528, 1095.5), (545, 1093), (596, 1091), (760, 1091))
BELLY = root((X0, 1300), (107, 1317), (110, 1325), (120, 1338), (134, 1351), (160, 1370), (180, 1382), (200, 1391), (247, 1407), (302, 1414), (386, 1419), (440, 1421), (538, 1423), (642, 1425), (760, 1426)); MID = root((X0, 1300), (134, 1293), (200, 1302), (302, 1307), (386, 1283), (440, 1270), (530, 1264), (760, 1262))
LOW = root((X0, 2), (134, 2.3), (200, 3.6), (302, 4.3), (440, 4.2), (530, 4.5), (760, 4.5)); UP = {1: root((X0, 2), (134, 2.3), (200, 2.4), (302, 2.6), (327, 3.3), (375, 4.5), (433, 6), (500, 8), (760, 8)), -1: root((X0, 2), (134, 2.3), (200, 2.4), (302, 2.6), (327, 3.2), (375, 4), (433, 5), (500, 8), (760, 8))}
ARCH = {1: root((X0, 0), (302, 0), (327, .12), (375, .17), (433, .15), (530, .16), (760, .16)), -1: root((X0, 0), (302, 0), (327, .08), (375, .12), (433, .06), (530, .10), (760, .10))}      # how far the deck falls from the middle to the side; more on the right
T = np.linspace(0, math.pi/2, 200)
def half(m, x):
    """Half section at x, belly to crown, as (side, up) in metres: two rounded quarters off the sections of the drawing."""
    X = X0+max(x, 1e-6)*PX; full = x > (XK+HOOP)/2; h, zw, bot = HALF(X)/PX, mz(MID(X)), mz(BELLY(X)); top = mz(ROOF(X) if full else DECK(X)); b = LOW(X); a, c = (3.5, 0) if full else (UP[m](X), ARCH[m](X))
    s, k = np.sin(T), np.cos(T); y = np.r_[h*s**(2/b), h*k[1:]**(2/a)]; z = np.r_[zw-(zw-bot)*k**(2/b), zw+(top-zw)*s[1:]**(2/a)*(1-c*k[1:]**(2/a))]; y[-1] = 0
    if 440 < X and not full:                             # up to the canopy's sill the deck's sides run over into those of the full fuselage behind the hoop
        q = SIDE; g = (X-440)/(XK*PX+X0-440)*np.clip((z-mz((1166, 1150)[m < 0]))/(mz((1178, 1161)[m < 0])-mz((1166, 1150)[m < 0])), 0, 1); y += g*(np.interp(z, q[:, 1], q[:, 0])*h/(98/PX)-y)*(z > zw)
    return np.stack([y, z], 1)
SPLIT = root((X0, 1300), (134, 1290), (200, 1290), (302, 1255), (440, 1200), (500, 1182), (530, 1180), (760, 1180))      # the points of the net are shared out below and above this height, which doesn't jump at the hoop; so lines and windows run straight through it
SIDE = half(1, HOOP+.001)
def steps(r, x): d = np.r_[0, np.cumsum(np.linalg.norm(np.diff(r, axis=0), axis=1))]; c = float(np.interp(mz(SPLIT(X0+max(x, 1e-6)*PX)), r[:, 1], d)); return np.where(d < c, d/c*.66, .66+(d-c)/(d[-1]-c)*.34)      # where each point of a half section lies across the net, 0 to 1
def spaced(r, x): d = steps(r, x); return np.stack([np.interp(np.linspace(0, 1, 97), d, r[:, i]) for i in (0, 1)], 1)

def shape():
    S = np.linspace(0, L, R); rows = {m: [half(m, x) for x in S] for m in (1, -1)}; long = {m: [length(r) for r in rows[m]] for m in rows}; W = max(max(v) for v in long.values())
    us = [0, .012, .024, .047, .08, .12, .17, .236, .33, .43, .54, .66, .785, .92, 1.10, 1.32, 1.50, 1.68, 1.95, 2.25, 2.55, 2.87, 3.15, 3.40, XK, HOOP, 3.80, 4.0, 4.215, 4.45, 4.7, 4.95, 5.22, 5.42, L]; N = {}
    for m, name in ((1, 'body'), (-1, 'port')): N[m] = Patch(name, [np.c_[np.full(97, x), spaced(r, x)] for x, r in zip(S, rows[m])], L, W, us, list(np.linspace(0, W, 19))); N[m].sides = (m,)
    b, o = N[1], N[-1]
    def share(m, view, X, q):
        """A point of the side view (X, Y) or of the top or bottom view (X, half) as shares of the net, straight from the section there."""
        x = min(max(mx(X), 0), L); i = min(range(R), key=lambda i: abs(S[i]-x)); r = rows[m][i]; d = steps(r, S[i]); w = 200
        return x/L, float(np.interp(mz(q), r[:, 1], d) if view == 'side' else np.interp(-q/PX, -r[w-1:, 0], d[w-1:]) if view == 'top' else np.interp(q/PX, r[:w, 0], d[:w]))
    def dense(P, step=13, closed=True):
        o_ = []
        for p, q in zip(P, [*P[1:], P[0]] if closed else P[1:]): n = max(1, math.ceil(math.dist(p, q)/step)); o_ += [(p[0]+(q[0]-p[0])*i/n, p[1]+(q[1]-p[1])*i/n) for i in range(n)]
        return o_ if closed else o_+[P[-1]]
    pane = lambda m, view, P, r=.02: ('net', [share(m, view, *p) for p in dense(P)], r, 'glass'); line = lambda m, view, P, n: ('net', [share(m, view, *p) for p in dense(P, 9, False)], n); disc = lambda x, y, r: [(x+r*math.cos(2*math.pi*i/20), y+r*math.sin(2*math.pi*i/20)) for i in range(20)]
    # the clear nose: bars, rims and the closed gun mount drawn as seen from ahead (pixels from the middle and from Y0, upwards), then laid on the net; everything between them is glass
    I = [i for i in range(1, R) if S[i] < mx(204)]; F = LinearNDInterpolator(np.concatenate([[(0., 0.)], *(b.P[i, :, 1:] for i in I)]), np.concatenate([[(0., .5)], *(np.c_[np.full(97, S[i]/L), np.linspace(0, 1, 97)] for i in I)]))
    oval = lambda x, y, a, c, t=0: Polygon([(x+a*math.cos(q)*math.cos(t)-c*math.sin(q)*math.sin(t), y+a*math.cos(q)*math.sin(t)+c*math.sin(q)*math.cos(t)) for q in np.linspace(0, 2*math.pi, 25)[:-1]])
    ring = lambda *q: oval(*q).difference(oval(q[0], q[1], q[2]-3.5, q[3]-3.5, *q[4:])); bars = unary_union([box(-1, -1.5, 80, 3.5), LineString([(0, -4), (10, -4), (20, -6.5), (32, -11.5), (44, -19), (60, -30)]).buffer(1.8), box(-1, -52, 9.5, 0), Point(0, 0).buffer(12), ring(0, -66, 22.5, 17), ring(33.5, -47, 11.5, 20, .12), *(LineString(q).buffer(1.6) for q in (((13, -80), (13, -100)), ((32, -28), (32, -11)), ((26, -57), (19, -61))))])
    out = Polygon([(0, -96), *((HALF(X)*0+q[0]*PX, q[1]*PX) for X in (196,) for q in rows[1][int(round(mx(196)/L*(R-1)))][::8]), (0, 104)]).buffer(0); tip = []
    for g in out.difference(bars).geoms:
        if g.area < 25: continue
        q = []
        for y, z in list(g.exterior.segmentize(6).coords)[:-1]:
            u, v = F([(max(y, 0)/PX, z/PX)])[0]
            if np.isnan(u): continue
            q.append((u, (1.02 if z > 0 else -.02) if y < .3 else v))
        q = Polygon(q).buffer(0); tip += [('net', list(p.exterior.coords)[:-1], 0, 'glass') for p in (q.geoms if hasattr(q, 'geoms') else [q]) if p.area > 2e-4]
    wedge = ((398.5, 1303), (404, 1297), (452, 1275), (461.5, 1275), (461.5, 1317), (405, 1317), (398.5, 1312)); round_ = rect(566, 594, 1121.5, 1157); belly = (rect(207, 245, 0, 12))
    around = Polygon(rect(614, 712, 0, 29)).difference(Point(684, 0).buffer(31)); front = max(getattr(around, 'geoms', [around]), key=lambda g: g.area); front = list(front.exterior.coords)[:-1]
    for m in (1, -1):
        w = [*tip, pane(m, 'side', wedge, .035), pane(m, 'side', disc(225, 1280, 12), 0), pane(m, 'side', rect(534, 561.5, 1122, 1157)), pane(m, 'side', round_), pane(m, 'top', rect(533.5, 593, -1, 16), 0), pane(m, 'top', rect(533.5, 593, 19.5, 72)), pane(m, 'bottom', rect(207, 245, -1, 12), 0), pane(m, 'top', front, 0), (lambda q: (q[0], q[1], 0, 'hole'))(pane(m, 'top', [(684+29*math.cos(a), 29*math.sin(a)) for a in np.linspace(0, math.pi, 25)]+[(655, -1), (713, -1)], 0))]
        if m > 0:                                        # right: the windscreen comes down further, with a window below it; glass beside the astrodome starts further forward
            w += [pane(m, 'side', ((476, 1185), (531.5, 1185), (531.5, 1221), (498, 1239.5), (476, 1239.5)), .05), pane(m, 'side', rect(533.5, 594, 1163, 1175), .01), pane(m, 'bottom', disc(318, 20, 11), 0), pane(m, 'top', ((614, 34.5), (614, 40), (704, 76), (712, 76), (712, 34.5)), .008), pane(m, 'top', ((614, 45), (614, 78), (697, 78)), .008)]
        else: w += [pane(m, 'side', rect(345.5, 377, 1231, 1262), .035), pane(m, 'side', rect(475.5, 532, 1267, 1317), .04), pane(m, 'top', ((636, 34.5), (636, 41), (703, 74), (712, 74), (712, 34.5)), .008), pane(m, 'top', ((636, 46), (636, 77), (698, 77)), .008)]
        N[m].windows = w; Q = lambda n, *p: line(m, 'side', [(p[i], p[i+1]) for i in range(0, len(p), 2)], n)
        N[m].lines = [Q(1, 302, 1180, 302, 1300), Q(1, 302, 1300, 247, 1322, 247, 1405), Q(1, 201, 1245, 302, 1245), Q(2, 302, 1188, 440, 1188), Q(1, 440, 1188, 440, 1156), Q(1, 440, 1185, 597, 1185, 597, 1176, 756, 1176), Q(1, 302, 1213, 756, 1213), Q(1, 302, 1247, 756, 1247), Q(1, 302, 1294, 393, 1294, 393, 1287, 756, 1287),
            Q(1, 247, 1321, 470, 1321), Q(1, 470, 1321, 540, 1321, 598, 1310, 756, 1310), Q(1, 247, 1331, 756, 1331), Q(2, 201, 1365, 756, 1365), Q(1, 386, 1365, 386, 1418), Q(1, 538, 1365, 538, 1422), Q(2, 642, 1365, 642, 1424), Q(1, 602, 1176, 602, 1310), Q(1, 247, 1398, 340, 1407, 642, 1414, 756, 1411), Q(0, 530, 1161, 598, 1161, 598, 1100), Q(1, 600, 1121, 752, 1121, 752, 1096), Q(0, 530, 1179, 598, 1179) if m > 0 else Q(0, 474, 1161, 530, 1161),
            line(m, 'top', ((302, 36), (460, 56)), 1), line(m, 'top', ((302, 0), (302, 70)), 1), line(m, 'top', ((440, 0), (440, 80)), 1), line(m, 'top', ((718, 31), (752, 31)), 1), line(m, 'top', ((752, 0), (752, 80)), 1), line(m, 'bottom', ((390, 0), (390, 41 if m > 0 else 29), (466, 41 if m > 0 else 29), (466, 0)), 0), line(m, 'bottom', ((247, 0), (247, 52)), 1)]
        N[m].rivets = [Q(0, X, a, X, c)[:2] for X, a, c in ((270, 1190, 1400), (340, 1178, 1410), (420, 1170, 1412), (500, 1192, 1262), (500, 1325, 1412), (565, 1190, 1412), (650, 1125, 1412), (690, 1125, 1405), (725, 1100, 1405))]
    # windscreen: from its foot on the deck over the sill to the line above the panes, round to the hoop; the brow above it. One pair for each side, given in the same steps from the middle outwards
    t = np.linspace(0, 1, 41); up = lambda m, x, y: (lambda r: float(np.interp(-y, -r[199:, 0], r[199:, 1])))(rows[m][min(K, max(0, int(round(x/L*(R-1)))))])
    def spread(keys, m=None):                            # rows of (X, half, Y) in equal steps between the keys; m = lay it on the deck
        a = np.array(keys, float); k = np.linspace(0, 1, len(a)); q = np.stack([np.interp(t, k, a[:, i]) for i in range(3)], 1); p = np.stack([(q[:, 0]-X0)/PX, q[:, 1]/PX, (Y0-q[:, 2])/PX], 1)
        if m: p[:, 2] = [z*g+up(m, x, y)*(1-g) for (x, y, z), g in zip(p, np.clip((t-.85)/.15, 0, 1))]
        return p
    X1 = X0+HOOP*PX; e = lambda Y: float(np.interp(mz(Y), rows[1][K+1][:, 1], rows[1][K+1][:, 0]))*PX           # half width of the hoop at a height
    hoop = [(X1, y, Y) for Y in np.linspace(1116, 1095.6, 2)[:1] for y in (e(Y),)]; crown = even(rows[1][K+1][rows[1][K+1][:, 1] >= mz(1116)], 40)[::-1]; crown = np.c_[np.full(41, HOOP), crown]
    head = {1: [(491, 0, 1115.5), (491.5, 18, 1115.5), (498, 40, 1116), (505, 60, 1116), (513, 71, 1116), (X1, e(1116), 1116)], -1: [(491, 0, 1115.5), (491.5, 18, 1115.5), (500, 38, 1116), (510, 60, 1116), (517, 70, 1116), (X1, e(1116), 1116)]}
    foot = {1: spread([(468, 0, 1146), (469, 2, 1146), (476, 33, 1152), (482, 60, 1160), (490, 83, 1170), (X1, e(1178), 1178)], 1), -1: spread([(468, 0, 1146), (469, 2, 1146), (484, 37, 1150), (501, 72, 1155), (512, 83, 1158), (X1, e(1161), 1161)], -1)}
    sill = spread([(469.5, 0, 1141.5), (470.5, 2.2, 1141.5), (485, 36, 1141), (502.5, 68, 1141), (512.5, 79, 1141), (X1, e(1141), 1141)]); P = []; cum = lambda rows_: (lambda c: c/c[-1])(np.mean([np.r_[0, np.cumsum(np.linalg.norm(np.diff(r, axis=0), axis=1))] for r in rows_], axis=0)); bend = lambda c, *k: [float(np.interp(i, t, c)) for i in k]
    def between(a, b):                                   # a row halfway up, which takes the hoop's bulge at its rear end
        q = (a+b)/2; e_ = q[-1]; q[:, 1] += np.clip((t-.6)/.4, 0, 1)**1.5*(e(Y0-e_[2]*PX)/PX-e_[1]); return q
    for m in (1, -1):
        A = foot[m]; H = spread(head[m]); low = [A, between(A, H), H] if m > 0 else [A, sill, between(sill, H), H]; c = cum(low); k0, k1, k2, k3, k4, _ = bend(c, 0, .2, .4, .6, .8, 1); w = net('screenR' if m > 0 else 'screenL', low, 2, [0, k1/2, k1, (k1+k2)/2, k2, (k2+k3)/2, k3, (k3+k4)/2, k4, (k4+1)/2, 1])
        g, f = .018/w.W, .02/w.U; at = lambda s_: float(s_/w.U); s0 = 0 if m > 0 else at(np.linalg.norm(sill-A, axis=1).mean()); d0 = s0+f
        # the bar of the middle pane runs from the apex of the V to the ends of the short top edge, which is a line of the net
        w.windows = [('net', ((-.01, d0+.0), (-.01, 1-f), (k1-g, 1-f), (k1-g, d0+.25))[:0] or ((d0+.12, -.01), (1-f, -.01), (1-f, k1-g), (d0+.12, k1-g)), 0, 'glass'), ('net', ((d0, k1+g), (1-f, k1+g), (1-f, k3-g), (d0, k3-g)), .012, 'glass')]
        if m > 0:
            q = LinearNDInterpolator(w.P[..., (0, 2)][:, 28:].reshape(-1, 2), np.stack(np.meshgrid(np.linspace(0, 1, 61), np.linspace(0, 1, 49)[28:], indexing='ij'), 2).reshape(-1, 2)); E = [(mx(503+9.5*math.cos(a)-4.5*math.sin(a)), mz(1145+15*math.sin(a)+2*math.cos(a))) for a in np.linspace(0, 2*math.pi, 25)[:-1]]; w.windows.append(('net', [tuple(q([p])[0]) for p in E], 0, 'glass'))
        else: w.windows.append(('net', ((d0, k3+g), (1-f, k3+g), (1-f, 1-1.3*g), (d0, 1-1.3*g)), .012, 'glass')); w.lines = [('net', ((s0-.01, k1), (s0-.01, 1)), 0)]
        B = [H, (H+crown)/2+np.outer(np.sin(math.pi*np.linspace(1, 0, 41)/2), (-.022, 0, .024)), crown]; c = cum(B); q = float(np.interp(18/PX, H[:, 1], c)); br = net('browR' if m > 0 else 'browL', B, 3, [0, q/2, q, .3, .45, .6, .72, .84, .93, 1]); g, f = .018/br.W, .02/br.U
        br.windows = [('net', ((f, -.01), (1-f, -.01), (1-f, q-g), (f, q-g)), 0, 'glass'), ('net', ((f*1.2, q+g), (1-f, q+g), (1-f, .80), (.45, .80), (f*1.2, .66)), .012, 'glass')]
        for i in range(len(w.P)): d = e(Y0-w.P[i, -1, 2]*PX)/PX-w.P[i, -1, 1]; w.P[i, -12:, 1] += d*np.linspace(0, 1, 12)      # its rear end lies on the hoop
        w.__init__(w.name, w.P, w.U, w.W, w.us, w.vs, w.windows, w.lines)
        for p in (w, br): p.sides = (m,); p.short = .03
        P += [w, br]; e_ = [(float(x)/L, share(m, 'top', X0+x*PX, y*PX)[1]) for x, y, z in A[:-3]]; z1 = 1178 if m > 0 else 1161; v1 = share(m, 'side', X1+.2, z1)[1]; e_ += [(XK/L, share(m, 'side', X0+XK*PX-.1, z1)[1]), (HOOP/L, v1)]; N[m].windows.append(('net', [(e_[0][0], 1.1), *e_[:-1], ((HOOP+.0101)/L, v1), ((HOOP+.0101)/L, 1.1)], 0, 'opening'))
    c = mz(ROOF(756)); fr = [tuple((foot[1][i]+foot[-1][i])/2) for i in range(0, 41, 8)]; return dict(L=L, body=b, port=o, patches=P, sill=None, foot=fr, feet=foot, rear=[(.02, c), (0, c)], node=.35, dome=None, cut=2.2, spots=[('nose', -.02, mz(1300), (-1, 0), 0)])


def furnish(s):
    """Furniture; returns the seats: (name, eyes (x, side, up), looks aft?). As many as the real crew of this piece."""
    from big_cockpits import S, office, V
    b = s.off; low, op, deck, aft = -.77, -.90, .34, -.09; xp = 3.50; py, ex, ez = -.39, 3.95, 1.47
    # floors: the nose, the wireless operator's a step lower, the pilot's above him, and the one over the bomb bay behind
    wide = s.wide; s.wide = lambda x, up, m=1: max(0, wide(x, up-.035, m)-.006); s.floor(.98, 2.90, low, n=12); s.floor(2.90, 4.58, op, n=8); s.wide = wide      # near the belly the skin slopes in so fast that a floor's lower edge would come out through it
    s.wall(.97, -.80, low); w = s.wide(2.9, op-.03)-.02; b.sheet(S('dark'), [(2.9, -w, op), (2.9, w, op), (2.9, w, low), (2.9, -w, low)], (1, 0, 0)); s.floor(4.58, L-.03, aft, n=4); s.wall(4.57, -.98, aft)
    w = s.fit(3.22, 4.46, deck-.04, deck, -1); b.block(S('green'), 3.22, 4.46, -w, .125, deck-.04, deck); [b.tube(S('steel'), [(x, .10, op), (x, .10, deck-.04)], .018, 6) for x in (3.26, 4.42)]
    w = s.fit(4.46, 4.60, .02, .06, -1); b.block(S('green'), 4.46, 4.70, -w+.02, .125, .10, .13)
    # panel off the drawing: its hood, the blind flying panel on the left, four throttles in the middle, the second pilot's side on the right
    top = lambda y: float(np.interp(y, (-.80, -.72, -.45, 0, .5, .76, .80), (1.20, 1.22, 1.315, 1.36, 1.25, 1.13, 1.10))); wl, wr = s.wide(xp, 1.24, -1)-.035, s.wide(xp, 1.16)-.035; Y = np.linspace(-wl, wr, 15)
    b.sheet(S('crackle'), [(xp, y, top(y)) for y in Y]+[(xp, wr, .86), (xp, .13, .84), (xp, -.20, .84), (xp, -.28, .87), (xp, -wl, .87)], (1, 0, 0)); b.tube(S('leather'), [(xp+.012, y, top(y)) for y in Y], .015, 7)
    for m in (1, -1):
        f = [p for p in s.q['feet'][m][::4] if p[0] < xp-.03]; f = [(p[0]+.012, m*p[1], p[2]-.014) for p in f]; g = [(xp, p[1], top(p[1])) for p in f]
        for i in range(len(f)-1): b.sheet(S('crackle'), [f[i], f[i+1], g[i+1], g[i]], (0, 0, 1))
    for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): s.dial(n, xp+.002, py+(i % 3-1)*.112, 1.185-(i//3)*.115, .048)
    for n, y in (('clock', -.62), ('oxygen', -.53), ('volts', -.44), ('temp', -.27)): s.dial(n, xp+.002, y, .935, .034)
    for i in range(4): s.dial('rpm', xp+.002, -.135+.09*i, 1.235, .038); s.dial('boost', xp+.002, -.135+.09*i, 1.145, .038)
    for n, y, z, r in (('fuel', .33, 1.12, .040), ('fuel', .43, 1.12, .040), ('oilpress', .33, .94, .040), ('oilpress', .43, .94, .040), ('temp', .53, .94, .040), ('compass', .63, 1.03, .055)): s.dial(n, xp+.002, y, z, r)
    s.card('switches', xp+.006, .29, .47, 1.0, 1.08); b.block(S('black'), xp, xp+.05, .57, .74, .88, .95)
    b.block(S('crackle'), xp+.005, 3.72, -.115, .115, deck, 1.03, lean=-.06); s.levers(3.55, 0, 1.03, ('black',)*4, .048, .17); s.levers(3.64, 0, 1.03, ('red',)*4, .048, .09); [b.tube(S(c), [(3.735, -.07+.07*i, .62), (3.765, -.07+.07*i, .66)], .018, 8) for i, c in enumerate(('yellow', 'green', 'red'))]
    s.yoke(3.70, py, 1.05, deck)
    for y in (-.13, .13): b.block(S('steel'), 3.38, 3.41, py+y-.055, py+y+.055, deck+.08, deck+.24, lean=-.03); b.tube(S('steel'), [(3.38, py+y, deck), (3.38, py+y, deck+.10)], .012, 6)
    s.seat(ex, py, ez, 'green', floor=deck, high=.62); b.block(S('green'), 4.20, 4.22, py-.24, py+.24, .86, 1.44, lean=.04)      # and the armour behind him
    w = s.fit(3.62, 4.30, .72, 1.0, -1); b.block(S('crackle'), 3.62, 4.30, -w, -w+.075, .72, 1.0); [b.tube(S(c), [(3.72+.1*i, -w+.075, .92), (3.72+.1*i, -w+.10, .92)], .020, 8) for i, c in enumerate(('red', 'yellow', 'black', 'black', 'green'))]
    # the folding seat of the second pilot stands against the right wall
    w = s.fit(3.85, 4.25, .45, .95); b.block(S('green'), 3.85, 4.25, w-.05, w, .45, .95); b.block(S('leather'), 3.88, 4.22, w-.085, w-.05, .48, .92)
    # wireless operator, below the pilot: receiver and transmitter ahead of him, his window on the left
    w = s.fit(2.95, 3.30, -.60, .12, -1); b.block(S('wood'), 2.95, 3.34, -w, .02, -.30, -.26); [b.tube(S('steel'), [(3.32, y, op), (3.32, y, -.30)], .014, 6) for y in (-.02, -w+.12)]
    b.block(S('black'), 2.95, 3.14, -w+.01, -.02, -.26, -.05); b.block(S('crackle'), 2.95, 3.12, -w+.01, -.02, -.04, .20); s.dial('compass', 3.142, -.36, -.15, .060); [b.tube(S('black'), [(3.14, y, -.17), (3.165, y, -.17)], .024, 10) for y in (-.23, -.50)]
    for i, c in enumerate(('red', 'yellow', 'brass', 'red', 'yellow')): b.tube(S(c), [(3.12, -w+.09+.11*i, .06+.05*(i % 2)), (3.145, -w+.09+.11*i, .06+.05*(i % 2))], .028, 8)
    b.block(S('black'), 3.24, 3.31, -.16, -.08, -.26, -.23); s.seat(3.66, -.36, -.02, 'green', floor=op, high=.34, w=.19)
    # navigator: table along the nose ahead of him with chart, lamp and three instruments, the small window beside it
    w = s.fit(1.72, 2.18, -.22, -.18, -1); b.block(S('wood'), 1.70, 2.20, -w, .04, -.22, -.18); b.face([b.at(x, y, -.176) for x, y in ((1.80, -w+.10), (1.80, -.02), (2.17, -.02), (2.17, -w+.10))], [office('card', *q) for q in ((.05, .2), (.05, .8), (.95, .8), (.95, .2))], V((0, -1, 0))); [b.tube(S('steel'), [(x, y, -.22), (x, y, low)], .015, 6) for x, y in ((1.74, 0), (2.16, 0), (1.74, -w+.08), (2.16, -w+.08))]
    b.block(S('black'), 1.66, 1.76, -.56, -.06, -.18, .06); [s.dial(n, 1.762, y, -.05, .052) for n, y in (('airspeed', -.46), ('altimeter', -.31), ('compass', -.16))]; b.tube(S('steel'), [(1.76, -.02, -.18), (1.77, -.02, .10), (1.88, -.05, .16)], .008, 6); b.tube(S('black'), [(1.87, -.05, .17), (1.93, -.07, .12)], .030, 8); s.seat(2.50, -.32, .28, 'green', floor=low, high=.40)
    # bomb aimer: couch, bomb sight over the oval pane, his switches on the right
    s.seat(1.20, 0, .10, 'green', high=.32, floor=low, w=.19); b.tube(S('steel'), [(.80, .10, -.66), (.66, 0, -.42)], .020, 8); b.tube(S('steel'), [(.80, -.10, -.66), (.66, 0, -.42)], .020, 8); b.block(S('black'), .56, .74, -.085, .085, -.42, -.31); b.tube(S('steel'), [(.40, 0, -.30), (.70, 0, -.30)], .010, 6); b.block(S('black'), .44, .54, -.05, .05, -.30, -.25); b.tube(S('brass'), [(.65, .085, -.36), (.65, .12, -.36)], .034, 10)
    w = s.fit(.90, 1.10, -.34, -.08); b.block(S('crackle'), .90, 1.10, w-.13, w, -.34, -.08); [s.dial(n, 1.103, w-.065, z, .036) for n, z in (('altimeter', -.14), ('airspeed', -.23))]; s.levers(1.0, w-.075, -.08, ('red', 'black'), tall=.07)
    w = s.fit(1.5, 2.6, low, -.45); b.block(S('green'), 1.5, 2.6, w-.26, w, low, -.45); w = s.fit(3.0, 3.8, op, -.3); [b.tube(S('yellow'), [(3.1+.15*i, w-.09, op), (3.1+.15*i, w-.09, -.32)], .062, 8) for i in range(2)]
    # flight engineer: his panel fills the left half of the rear bulkhead under the astrodome, as section E shows it, so he looks aft
    e = [(max(0, y-.022), z-.012) for y, z in s.outline(L-.006) if z > 1.0]; s.wall(L-.006, aft-.02, .98, False, top=e); xq = L-.06; f = lambda z: s.wide(xq, z, -1)-.01; Z = np.linspace(.62, 1.66, 9); P = [(-f(z), z) for z in Z]+[(-.03, 1.66), (-.03, .62)]; b.sheet(S('crackle'), [(xq, y, z) for y, z in P], (-1, 0, 0)); b.tube(S('steel'), [(xq, y, z) for y, z in P], .010, 6, True)
    def dial(n, y, z, r):                                # a dial that looks forward
        k = 8; c = [(r*math.cos(2*math.pi*i/k), r*math.sin(2*math.pi*i/k)) for i in range(k)]; b.tube(S('steel'), [(xq-.008, y+p, z+q) for p, q in c], .006, 3, True); b.face([b.at(xq-.010, y+p, z+q) for p, q in c], [office(n, .5-.49*p/r, .5-.49*q/r) for p, q in c], V((0, 0, 1)))
    for j, (z, n, names) in enumerate(((1.56, 4, ('fuel',)), (1.45, 6, ('rpm', 'boost')), (1.34, 6, ('temp',)), (1.23, 6, ('oilpress',)), (1.06, 5, ('fuel', 'volts')), (.94, 5, ('oxygen', 'temp')))): [dial(names[i % len(names)], -.10-.098*i, z, .040) for i in range(n)]
    for i in range(6): b.tube(S(('red', 'yellow', 'black')[i % 3]), [(xq, -.12-.10*i, .78), (xq-.035, -.12-.10*i, .78)], .020, 8)
    s.seat(4.98, -.34, 1.12, 'green', aft=True, floor=aft, high=.40); b.block(S('green'), L-.035, L-.012, .10, .62, aft+.02, 1.42, skip='k'); b.block(S('dark'), L-.041, L-.034, .15, .57, aft+.08, 1.36, skip='k'); b.tube(S('steel'), [(L-.05, .20, .60), (L-.05, .20, .76)], .010, 6)
    return [('Pilot', (ex, py, ez), False), ('FlightEngineer', (4.98, -.34, 1.12), True), ('Navigator', (2.50, -.32, .28), False), ('WirelessOperator', (3.66, -.36, -.02), False), ('BombAimer', (1.20, 0, .05), False)]


def outside(s, P):
    """What stands on the outside besides the skin and frames; P(name) is a plain material of the cockpit's own picture."""
    b, o = s.body, s.port
    def rib(X, r, mat, lo=0, hi=1): x = mx(X); s.fr.tube(P(mat), [(q[0], m*q[1], q[2]) for m, k in ((1, b), (-1, o)) for v in (np.linspace(lo, hi, 15) if m > 0 else np.linspace(hi, lo, 15)[1:]) for q in (k.at(x, v*k.W)+k.normal(x, v*k.W)*.002,)], r, 5)
    rib(198, .012, 'plain'); rib(134, .004, 'metal', .52)                                                                      # rim of the clear nose and the joint in it
    s.fr.tube(P('plain'), [(.09, 0, 0), (-.006, 0, 0)], .092, 18); s.fr.tube(P('plain'), [(.0, 0, 0), (-.018, 0, 0)], .060, 14); s.fr.tube(P('dark'), [(.0, 0, 0), (-.022, 0, 0)], .034, 12)      # the closed mount of the nose gun, where the attach point is
    q = np.array([p for p in SIDE if p[1] > mz(1177)])[::9]; q = np.r_[q, [(0, mz(1095.5))]]      # the bow between windscreen and canopy, outside and in
    for g, sw, k, rr in ((s.fr, P('plain'), 1.0, .017), (s.lining, s.sw('inner'), .972, .021)): g.tube(sw, [(HOOP+.004, m*y*k, z-(1-k)*max(0, z-1.2)*1.6) for m, c in ((1, q), (-1, q[::-1][1:])) for y, z in c if m > 0 or z > mz(1163)], rr, 5)
    # the low astrodome, which stands right on the glass
    x0, r, z0, z1, n = mx(684), 29/PX, mz(1090), mz(1073), 24; A = [2*math.pi*i/n for i in range(n)]; s.fr.tube(P('plain'), [(x0+(r+.004)*math.cos(a), (r+.004)*math.sin(a), z0-.003) for a in A], .013, 6, True); D = [[(x0+r*math.cos(t)*math.cos(a), r*math.cos(t)*math.sin(a), z0+(z1-z0)*math.sin(t)) for a in A] for t in np.linspace(0, math.pi/2, 7)]
    for u, w in zip(D, D[1:]):
        for i in range(n): j = (i+1) % n; f = [u[i], u[j], w[j], w[i]]; c = np.mean(f, axis=0); s.gl.face([s.fr.at(*p) for p in f], [(.2, .2), (.8, .2), (.8, .8), (.2, .8)], s.fr.at(c[0]-x0, c[1], c[2]-z0+.05)-s.fr.at(0, 0, 0))
    z = lambda X: mz(BELLY(X)); s.fr.tube(P('metal'), [(mx(259), -.24, z(259)+.02), (mx(259), -.24, z(259)-.46), (mx(232), -.24, z(259)-.47)], .012, 6)          # pitot head
    s.fr.tube(P('metal'), [(mx(360), -.60, z(400)-.03), (mx(634), -.60, z(630)-.03)], .011, 6); [s.fr.tube(P('metal'), [(mx(X), -.60, z(X)+.06), (mx(X), -.60, z(X)-.03)], .014, 6) for X in (386, 495, 603)]      # the blind approach aerial
    s.fr.tube(P('metal'), [(mx(611), -.42, mz(1096)), (mx(611), -.42, mz(1012))], .006, 5)                                  # whip aerial
    for X, y in ((408, .22), (436, -.23)): u = float((b if y > 0 else o).at(*(b if y > 0 else o).find('top', (mx(X), abs(y))))[2]); s.fr.tube(P('metal'), [(mx(X)-.02, y, u-.01), (mx(X), y, u+.045), (mx(X)+.05, y, u+.055)], .009, 6)      # two small vents on the deck

# what the .cfg needs; weight and cost are estimates. hatch = (x, up) of the way in on the left, lamps = (x, side, up, reach), wall = color of the lining
CREW = dict(title='Handley Page Halifax Cockpit', kg=1450, cost=900, entry=5800, size='size2', hatch=(4.25, .6), lamps=((4.0, .1, 1.62, 1.8), (5.1, .1, 1.55, 1.8), (2.4, .1, .75, 1.9), (3.5, .2, .15, 1.6)),
  tags='halifax handley page rolls-royce merlin bristol hercules heavy bomber british raf bomber command glass nose cockpit canopy pilot',
  text="The nose of the Handley Page Halifax B.II Series IA, the clear one that the B.III kept, from its tip to the frame behind the astrodome. The bomb aimer lies behind the glass with the navigator at the chart table just after. The pilot sits up on the left with the wireless operator right underneath, and the flight engineer faces a wall of gauges at the back. Windows and windscreen differ from side to side, as on the real aircraft. The nose gun is left off; its mount is an attach point.", crew='Room for five kerbals: pilot, flight engineer, navigator, wireless operator and bomb aimer.', wall=(92, 104, 82))
