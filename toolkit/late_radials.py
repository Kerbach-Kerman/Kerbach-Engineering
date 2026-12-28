"""The late big radials, one adjustable model for all. Usage: python late_radials.py ENGINE OUTDIR   (centaurus, hercules, r3350)
Uses kerbach_radial.png (radial_sheet.py) unchanged and kerbach_<engine>_cowl.png (late_cowl_sheet.py) for cowls and spinner, whose shapes are in late_cowl.py.
x = 0 is the tip of the spinner, L the flat end where it bolts to the aircraft. Looks are the same as the R-1830's.
The two Bristol engines have sleeve valves: no rocker boxes or pushrods, a deep well in each cylinder head, two exhaust ports in front of or behind each cylinder."""
import sys
from late_cowl import *
E, OUT = sys.argv[1:3]; K = Late(E); from late_cowl_data import ENGINES; assert all(getattr(K, k) == ENGINES[E][k] for k in ('L', 'TAIL', 'XF', 'RP')), 'late_cowl_data.py differs'; L, XP, RP = K.L, K.XP, K.RP
root, mat = start(E); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); cowlmat = own_mat(f'kerbach_{E}_cowl', 'KSP/Bumped Specular', f'kerbach_{E}_cowl', True); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')
y, c, b, h, sp, p, q = Mesh(L), Mesh(L), Mesh(L), Mesh(L), Skin(K), Mesh(L), Mesh(L)
ang = lambda a: (a+180) % 360-180

# ---- pieces that several of them share
def rows(n, front, rear, first=90): return [(x, a0+360*k/n) for x, a0 in ((front, first), (rear, first+180/n)) for k in range(n)]
def sleeve(x, a, base, top, bore):
    """Sleeve-valve cylinder: finned barrel, wider finned head with a well that holds the two plugs."""
    s = top-base; ribbed(y, x, a, [(base, bore), (base+.62*s, bore)], (0, 128)); ribbed(y, x, a, [(base+.62*s, bore), (base+.635*s, bore+.020), (top-.030, bore+.020), (top, bore-.004)], (128, 256))
    f = c.frame(x, 0, a); T = lambda n: [c.sw(n, *q) for q in ((.3, .3), (.3, .7), (.7, .7), (.7, .3))]
    W = [(top, bore-.004, 'iron'), (top, bore-.022, 'black'), (top-.050, bore-.030, 'iron'), (top-.050, 0, 'iron')]
    for (r0, w0, n0), (r1, w1, _) in zip(W, W[1:]):
        for j in range(12):
            t0, t1 = 2*math.pi*j/12, 2*math.pi*(j+1)/12; P = lambda r, w, t: f@V((w*math.cos(t), r, w*math.sin(t))); Q = [P(r0, w0, t0), P(r1, w1, t0), P(r1, w1, t1), P(r0, w0, t1)]; U = T(n0)
            if w1 < 1e-6: Q.pop(2); U.pop(2)
            c.quad(Q, U)
    for o in (-1, 1): c.cyl('brass', x+o*.018, top-.034, a+o*1.2, .010, .034, 'out', 6)
def mount(ring, rr, feet, n=4, tube=.021):
    """Engine mount: a ring behind the cylinders, struts, feet at the flat end."""
    b.pipe('black', [(ring, rr, a) for a in range(0, 361, 18)], tube+.004, 7, 1)
    for k in range(n):
        e = 45+90*k
        for o in (-26, 26): b.pipe('black', [(ring, rr, e+o), (L-.03, feet, e)], tube, 6, 1)
        b.box('iron', L-.025, feet, e, (.11, .11, .05), .008); b.cyl('iron', ring-.02, rr, e, .034, .07, 'along', 8)
def shut(w, x, r, r0, back=True):                         # dark ring that closes the gap at the cowl's rear edge
    w.lathe('iron', [(x, r), (x+.0005, r-.009)]); w.lathe('dark', [(x-.02, r0), (x-.03, r-.004)][::1 if back else -1])

def scoop(w, S, mouth=.80, lean=0., sink=.012, side=1):
    """Air intake that stands on the cowl: S = (x, height of its crest, half width) from its mouth back; it sinks into the skin behind. side = -1: under the belly."""
    N = 18; X0 = S[0][0]; R = []
    base = lambda x, s_: math.sqrt(max(1e-6, (K.nose(x) if x <= K.X1 else K.ring(x)[12][1])**2-s_*s_))-sink
    for x, top, hw in S:
        P_ = []
        for i in range(N+1): c_, s_ = math.cos(math.pi*i/N), math.sin(math.pi*i/N); u = hw*math.copysign(abs(c_)**.55, c_); P_.append((u, base(x, u)+max(0, top-base(x, u))*s_**.55))
        R.append((x, P_))
    G = run(R[len(R)//3][1]); D = lambda *q: pt(w, q[0], q[1], side*q[2]); at_ = lambda x, u: x+lean*(u-S[0][1]); front = lambda x, u: at_(x, u) if x == X0 else x; tex = lambda i, x: K.uv('scoop', G[i]*PX, (x-X0)*PX)
    def f(P_, T, out):                                    # a face that looks out
        n_ = (P_[1]-P_[0]).cross(P_[-1]-P_[0]) if (P_[1]-P_[0]).length > 1e-9 else (P_[2]-P_[1]).cross(P_[3]-P_[1]); w.quad(P_ if n_.dot(out) > 0 else P_[::-1], T if n_.dot(out) > 0 else T[::-1])
    for (xa, A), (xb, B_) in zip(R, R[1:]):
        for i in range(N): m_ = (A[i][0]+A[i+1][0])/2; f([D(front(xa, A[i][1]), *A[i]), D(xb, *B_[i]), D(xb, *B_[i+1]), D(front(xa, A[i+1][1]), *A[i+1])], [tex(i, xa), tex(i, xb), tex(i+1, xb), tex(i+1, xa)], V((m_, side*(.12*(1 if 2 < i < N-3 else .1)), 0)))
    A = R[0][1]; mid = (A[0][1]+S[0][1])/2; I = [(u*mouth, mid+(z_-mid)*mouth) for u, z_ in A]; c_ = V((0, 0, 1)); sq_ = ((.3, .3), (.7, .3), (.7, .7), (.3, .7))
    A, I = A+[A[0]], I+[I[0]]
    for i in range(N+1):
        f([D(at_(X0, A[i][1]), *A[i]), D(at_(X0, A[i+1][1]), *A[i+1]), D(at_(X0, I[i+1][1])+.004, *I[i+1]), D(at_(X0, I[i][1])+.004, *I[i])], [w.sw('paint', *q_) for q_ in sq_], c_)
        o_ = V((-(I[i][0]+I[i+1][0])/2, side*(mid-(I[i][1]+I[i+1][1])/2), 0)); f([D(at_(X0, I[i][1])+.004, *I[i]), D(at_(X0, I[i+1][1])+.004, *I[i+1]), D(X0+.16, *I[i+1]), D(X0+.16, *I[i])], [w.sw('dark', *q_) for q_ in sq_], o_)
    q_ = [D(X0+.15, *p_) for p_ in I[:-1]]; f(q_, [w.sw('black', .5+.3*math.cos(i), .5+.3*math.sin(i)) for i in range(len(q_))], c_)
def flaps(w):
    """The cowl with its cooling flaps, a little open."""
    a, b_, up = K.FLAPS; w.ring(None, a); w.ring(a, b_, lift=up); return K.RC+up

# ---- the engines
if E == 'centaurus':
    FRONT, REAR, TOP, BASE = 1.36, 1.67, .702, .36; CYL = rows(9, FRONT, REAR); [sleeve(x, a, BASE, TOP, .088) for x, a in CYL]
    c.lathe('steel', [(.70, .075), (.86, .075)], 18)
    c.lathe('cast', [(.82, .07), (.82, .150), (.85, .172), (.90, .182), (.94, .235), (1.02, .300), (1.10, .335), (1.15, .345)], 36)
    c.lathe('steel', [(1.15, .345), (1.15, .375), (1.18, .375), (1.185, .355), (1.27, .365), (1.52, .372), (1.77, .365)], 36)
    c.lathe('alu', [(1.77, .365), (1.79, .47), (1.84, .500), (1.95, .500), (1.99, .46)], 36)
    c.lathe('cast', [(1.99, .46), (2.02, .37), (2.05, .40), (2.24, .40), (2.28, .33), (2.38, .28), (2.40, .22), (2.52, .20), (2.525, 0)], 36)
    c.bolts(1.148, .360, 27, .011); c.bolts(.818, .125, 12, .010); c.bolts(1.788, .455, 27, .010)
    for a in (60, 120): c.cyl('black', 1.02, .33, a, .060, .16, 'along', 14); c.cyl('cast', .955, .33, a, .072, .04, 'along', 14); c.cyl('brass', .925, .33, a, .024, .03, 'along', 8)      # the two magnetos stand on the reduction gear
    c.box('cast', .93, .245, 270, (.13, .13, .12), .016); c.cyl('steel', .92, .235, 90, .042, .13, 'along', 10)                      # oil sump and governor
    IG = .43; c.pipe('iron', [(1.19, IG, a) for a in range(0, 361, 12)], .015, 5, 1); [c.pipe('iron', [(1.10, .35, a), (1.15, .40, a+4*o), (1.19, IG, a+9*o)], .015, 5, 1) for a, o in ((60, -1), (120, 1))]
    for x, a in CYL:
        fr = x == FRONT; g = a+(8.5 if fr else 0)
        for o in (-1, 1): c.pipe('copper', [(1.19, IG, g+o*1.5), (1.205, .60, g+o*1.5)]+[(x-.10, .712, a+o*1.2), (x-.03, .705, a+o*1.0)], .0065, 4, 1)
        for o in (-1, 1): c.pipe('white', [(1.86, .48, a+o*(5.5 if fr else 7)), (x+.17, .545, a+o*(8.2 if fr else 7.5)), (x+.06, .545, a+o*7.0)], .026, 6, 1)      # two inlet pipes to each cylinder
    c.box('cast', 2.12, .47, 270, (.27, .19, .20), .02); c.box('dark', 2.12, .57, 270, (.21, .012, .14), .003)                      # injector and air inlet underneath
    c.cyl('steel', 2.58, .07, 90, .066, .17, 'along', 12); c.cyl('black', 2.55, .16, 200, .060, .15, 'along', 12); c.cyl('red', 2.53, .16, 330, .045, .12, 'along', 10)
    for s in (1, -1): c.pipe('copper', [(2.25, .38, 90+s*50), (2.40, .33, 90+s*44), (2.50, .19, 90+s*36)], .013, 5, 2)
    # nine exhaust pipes a side, stacked in the step behind the cowl
    EXH = []
    for side in (0, 180):
        mine = sorted((ang(a-side), x, a) for x, a in CYL if abs(ang(a-side)) < 90-1e-6 or (abs(abs(ang(a-side))-90) < 1e-6 and (x == FRONT) == (side == 0))); assert len(mine) == 9, len(mine); m = 1 if side == 0 else -1
        for i, (d, x, a) in enumerate(mine):
            e = (6 if side == 0 else -6)+(i-4)*5.7; e_ = side+e; dd = 7 if d < e else -7
            c.pipe('iron', [(x+.085, .60, a+dd), (1.86, .615, side+d*.93+dd*.6), (1.97, .612, side+(d*.35+e*.65)), (2.07, .648, e_), (2.185, .700, e_)], .034, 8, 2); c.cyl('dark', 2.183, .6995, e_, .029, .012, 'along', 8); EXH.append((side, e))
    mount(1.99, .53, .56)
    def front(w):
        w.ring(); w.lathe('paint', K.INNER[::-1]); w.lathe('dark', K.THROAT[::-1]); shut(w, K.X1, K.RC, .60)
    BLADES = ((r, ch, t, 62-(r-.4)*27) for r, ch, t in ((.30, .13, .12), (.44, .165, .095), (.62, .225, .064), (.90, .285, .042), (1.20, .305, .030), (1.50, .295, .021), (1.72, .262, .015), (1.86, .205, .011), (RP, .110, .007)))
    NHULL = (2.09, 2.48)

if E == 'hercules':
    FRONT, REAR, TOP, BASE = 1.02, 1.29, .660, .335; CYL = rows(7, FRONT, REAR); [sleeve(x, a, BASE, TOP, .088) for x, a in CYL]
    c.lathe('steel', [(.45, .075), (.56, .075)], 18)
    c.lathe('cast', [(.52, .07), (.52, .135), (.55, .160), (.60, .172), (.66, .225), (.74, .285), (.80, .310), (.835, .318)], 32)
    c.lathe('steel', [(.835, .318), (.835, .346), (.865, .346), (.87, .330), (.94, .338), (1.15, .345), (1.38, .338)], 32)
    c.lathe('alu', [(1.38, .338), (1.40, .43), (1.45, .455), (1.54, .455), (1.58, .42)], 32)
    c.lathe('cast', [(1.58, .42), (1.61, .34), (1.64, .36), (1.76, .36), (1.80, .29), (1.86, .22), (1.94, .20), (1.945, 0)], 32)
    c.bolts(.833, .332, 21, .010); c.bolts(.518, .112, 10, .009); c.bolts(1.398, .415, 21, .010)
    c.box('cast', .65, .235, 270, (.12, .12, .12), .016); c.cyl('steel', .64, .225, 90, .040, .12, 'along', 10)                      # oil sump and governor
    # the exhaust ports face forwards: a short pipe from each cylinder, two from the rear ones, to the collector ring that forms the cowl's nose
    XR, RR = .660, .556; c.pipe('copper', [(XR, RR, a) for a in range(0, 361, 10)], .058, 10, 1)
    for x, a in CYL:
        fr = x == FRONT
        for o in (-1, 1): c.pipe('copper', [(x-.080, .555, a+o*4.5)]+([] if fr else [(x-.16, .560, a+o*5.5), (FRONT+.02, .565, a+o*4.2)])+[(FRONT-.17, .560, a+o*(6.0 if fr else 3.6)), (XR+.03, RR, a+o*(6.0 if fr else 3.6))], .030, 6, 1)
        for o in (-1, 1): c.pipe('white', [(1.50, .44, a+o*(7 if fr else 9)), (x+.17, .50, a+o*(10.5 if fr else 9.5)), (x+.06, .505, a+o*8.8)], .026, 6, 1)      # inlet pipes
        for o in (-1, 1): c.pipe('copper', [(.875, .40, a+o*1.6), (.885, .47, a+o*1.6)]+[(x-.10, .672, a+o*1.2), (x-.03, .664, a+o*1.0)], .0065, 4, 1)
    c.pipe('iron', [(.875, .40, a) for a in range(0, 361, 12)], .015, 5, 1)
    c.pipe('copper', [(XR+.01, RR, 306), (.74, .625, 306), (.90, .725, 306), (1.60, .735, 306), (1.78, .765, 306)], .066, 12, 2); c.cyl('dark', 1.782, .766, 306, .056, .012, 'along', 12)      # one outlet, low on the left side and along the outside of the cowl
    for a in (60, 120): c.cyl('black', 1.88, .27, a, .058, .15, 'along', 14); c.cyl('brass', 1.965, .27, a, .022, .02, 'along', 8)     # magnetos
    c.box('cast', 1.70, .41, 90, (.25, .16, .17), .02); c.box('dark', 1.70, .494, 90, (.20, .012, .12), .003)                        # carburettor on top
    c.cyl('steel', 1.98, .07, 270, .060, .13, 'along', 12); c.cyl('red', 1.96, .16, 215, .042, .10, 'along', 10)
    mount(1.60, .50, .54)
    def front(w):
        r = flaps(w); w.lathe('copper', K.INNER[::-1]); w.lathe('dark', K.THROAT[::-1]); shut(w, K.X1, r, .56)
        scoop(w, [(1.325, .885, .165), (1.36, .895, .178), (1.45, .900, .186), (1.62, .897, .186), (1.78, .870, .176), (1.92, .815, .150), (2.03, .745, .110), (2.09, .690, .070)], lean=.10)
    BLADES = ((r, ch, t, 60-(r-.4)*27) for r, ch, t in ((.22, .13, .13), (.36, .165, .105), (.56, .250, .068), (.85, .320, .044), (1.15, .335, .031), (1.45, .315, .022), (1.70, .265, .015), (1.86, .195, .011), (RP, .100, .007)))

if E == 'r3350':
    FRONT, REAR, TOP, BASE = 1.42, 1.72, .705, .345; CYL = rows(9, FRONT, REAR, 110)
    for x, a in CYL:
        ribbed(y, x, a, [(BASE, .088), (.535, .088)], (0, 128)); ribbed(y, x, a, [(.535, .088), (.54, .114), (.655, .114), (.690, .084), (.695, 0)], (128, 256), sx=1.05); [rocker(y, x, .676, a, o*.072, (.066, .085, .140)) for o in (-1, 1)]
    c.lathe('steel', [(.44, .085), (.62, .085)], 18)
    c.lathe('cast', [(.58, .08), (.58, .150), (.61, .172), (.68, .185), (.74, .245), (.84, .300), (.96, .335), (1.06, .350), (1.12, .355)], 36)
    c.lathe('steel', [(1.12, .355), (1.12, .385), (1.155, .385), (1.16, .360), (1.30, .366), (1.57, .372), (1.84, .366)], 36)
    c.lathe('alu', [(1.84, .366), (1.86, .43), (1.91, .455), (2.12, .455), (2.16, .42)], 36)
    c.lathe('cast', [(2.16, .42), (2.19, .37), (2.34, .37), (2.38, .30), (2.50, .26), (2.56, .20), (2.565, 0)], 36)
    c.bolts(1.118, .370, 27, .011); c.bolts(.578, .125, 12, .010); c.bolts(1.858, .415, 27, .010)
    for a in (55, 125): c.cyl('cast', .90, .33, a, .070, .05, 'out', 14); c.cyl('black', .90, .40, a, .062, .10, 'out', 14)          # distributors on the nose
    c.box('cast', .82, .315, 270, (.17, .14, .20), .022); c.cyl('steel', .78, .285, 90, .042, .13, 'along', 10)                      # oil sump and governor
    IG = .43; c.pipe('iron', [(1.17, IG, a) for a in range(0, 361, 12)], .015, 5, 1); [c.pipe('iron', [(.90, .43, a), (1.08, .44, a), (1.17, IG, a)], .015, 5, 1) for a in (55, 125)]
    for x, a in CYL:
        fr = x == FRONT; top = x-.12
        for o in (-1, 1): c.pipe('copper', [(1.17, IG, a+o*2.2), (1.185, .52, a+o*2.6), (top if fr else 1.55, .610, a+o*(4.0 if fr else 1.2)), (x-.06, .640, a+o*(4.2 if fr else 2))], .0070, 4, 1)
        for o in (-1, 1): c.pipe('black', [(1.18, .35, a+o*(3.4 if fr else 4.6)), (top+.03 if fr else 1.60, .650, a+o*6.0)], .014, 6, 1)      # pushrod tubes
        c.pipe('white', [(1.96, .445, a+7), (1.965, .52, a+7), (x+.15, .610, a+6.5), (x+.075, .600, a+5.5)], .032, 6, 1)                  # inlet pipes
    # the three turbines: exhaust of six cylinders each drives a wheel whose shaft runs down to the crankshaft; what is left leaves through a hood
    for t in (90, 210, 330):
        mine = [(ang(a-t), x, a) for x, a in CYL if -60+1e-6 < ang(a-t) < 60+1e-6]; assert len(mine) == 6, mine
        for d, x, a in mine: c.pipe('iron', [(x+.085, .600, a-5.5), (x+.16 if x == FRONT else 1.88, .640, a-7 if x == FRONT else a-5), (1.93, .640, t+d*.86-3), (2.03, .600, t+d*.55), (2.115, .555, t+d*.24)], .034, 8, 2)
        c.cyl('steel', 2.13, .470, t, .060, .16, 'out', 12); c.cyl('iron', 2.13, .545, t, .138, .085, 'out', 18); c.cyl('copper', 2.13, .600, t, .118, .040, 'out', 18); c.cyl('steel', 2.13, .625, t, .050, .03, 'out', 10)
        c.pipe('iron', [(2.13, .600, t), (2.22, .665, t), (2.40, .690, t), (2.56, .750, t)], .088, 12, 3); c.cyl('dark', 2.561, .751, t, .076, .012, 'along', 14)
    c.cyl('steel', 2.62, .08, 90, .066, .15, 'along', 12); c.cyl('black', 2.60, .17, 205, .060, .15, 'along', 12); c.cyl('red', 2.59, .17, 335, .045, .12, 'along', 10)
    for s in (1, -1): c.pipe('copper', [(2.25, .38, 90+s*62), (2.42, .32, 90+s*52), (2.52, .20, 90+s*40)], .013, 5, 2)
    mount(2.03, .50, .58, tube=.023)
    def front(w):
        r = flaps(w); w.lathe('paint', K.INNER[::-1]); w.lathe('dark', K.THROAT[::-1]); shut(w, K.X1, r, .62)
        scoop(w, [(.930, .880, .200), (.965, .893, .215), (1.06, .902, .224), (1.30, .905, .226), (1.55, .898, .222), (1.78, .870, .205), (1.96, .825, .170), (2.07, .780, .120), (2.11, .745, .070)], lean=.16)
    BLADES = ((r, ch, t, 62-(r-.4)*24) for r, ch, t in ((.15, .15, .14), (.30, .16, .115), (.50, .235, .072), (.80, .345, .048), (1.15, .375, .034), (1.50, .365, .024), (1.82, .325, .016), (2.04, .250, .011), (RP, .140, .007)))

# ---- cowls: standard with a round flat end (the Match button carries the body on to a cockpit), and two nacelles to hang on a wing
w = Skin(K); front(w); XS = [x for x, _ in K.BODY]; near = XS[:-1] if XS[-1] > K.XF else XS; near = [x for x in near if x < K.XF]+[K.XF]
w.wrap('body', near, K.ring); w.wrap('body', [lerp(K.XF, L, i/6) for i in range(7)], K.flare, K.ring); cap(w, L, K.flare(L), K.patch('end'), False)
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .29 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Skin(K); sec = K.tail(lift); front(n); n.wrap('nacelle', near, K.ring); n.wrap('nacelle', [lerp(K.XF, K.TAIL, t) for t in (0, .14, .28, .42, .54, .66, .76, .85, .92, .96, .988, .99995)], sec); return n, sec
n, ring1 = nacelle(.29); z, ring0 = nacelle(0)

# ---- propeller. Both Bristols turn to the left (anticlockwise seen from the cockpit)
LEFT = E != 'r3350'; sp.spinner(); S = K.SPIN[-1]; A0 = 45 if K.NB == 4 else 90
h.lathe('steel', [(S[0], S[1]), (S[0]+.004, S[1]-.012), (S[0]+.006, .06)], 36)
for i in range(K.NB): r_ = table(K.SPIN, XP)[0]; h.cyl('dark', XP, r_-.012, A0+360*i/K.NB, .100, .034, 'out', 14); h.cyl('steel', XP, r_-.004, A0+360*i/K.NB, .072, .050, 'out', 12)
blades(p, XP, RP, K.NB, list(BLADES), A0, mirror=LEFT); disc(q, XP, RP)

G = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): G[k] = m.obj(k, mat if k in ('Core', 'Bare') else cowlmat, root)
G['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
G['Hub'] = h.obj('Hub', mat, spin); G['Spinner'] = sp.obj('Spinner', cowlmat, spin); G['Blades'] = p.obj('Blades', cylmat, spin); G['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in G.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(G['Core'], 'CoreHull1', [(0, .02)]+K.SPIN[2::2], L, 12); hull(G['Core'], 'CoreHull2', [(FRONT-.52, .16), (FRONT-.40, .26), (FRONT-.20, .36)], L)
hull(G['Bare'], 'BareHull1', [(FRONT-.11, TOP), (REAR+.11, TOP)], L); hull(G['Bare'], 'BareHull2', [(REAR+.11, .60), (REAR+.34, .60)], L); hull(G['Bare'], 'BareHull3', [(REAR+.34, .54), (L, .60)], L)
R = lambda f, *X, n=16: [pt(w, x, *p) for x in X for p in f(x)[::48//n]]
for o, k, g in (('Cowl', 'CowlHull', K.flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(G[o], k+'1', [w.p(x, r, 18*j) for x, r in K.NOSE[::2]+[K.NOSE[-1]] for j in range(20)], L)
    if o == 'Cowl': hull(G[o], k+'2', R(K.ring, K.X1+.01, K.XF)+R(g, lerp(K.XF, L, .4), L), L)
    else: hull(G[o], k+'2', R(K.ring, K.X1+.01)+R(g, *[lerp(K.XF, K.TAIL, t) for t in (0, .2, .42)]), L); hull(G[o], k+'3', R(g, *[lerp(K.XF, K.TAIL, t) for t in (.42, .66, .85, .96, .99995)]), L)
for s in (1, -1): empty('exhaustTransform', (s*.70, .08, L/2-K.X1-.1), 180, root)
f = f'{OUT}/{E}.mu'; finish(root, L, f, XP); animate(f, E)
if LEFT:                                                  # turn the spin clip the other way round, as in hispano8be.py
    mu = Mu().read(f); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); clip = next(k for k in hold.animation.clips if k.name.endswith('Spin'))
    for cu in clip.curves:
        if cu.property.endswith('.y'):
            for k in cu.keys: k.value = -k.value; k.tangent = tuple(-t for t in k.tangent)
    mu.write(f)
