"""Hispano-Suiza 8Be (220 hp, geared V8) with the SPAD S.XIII's two-blade wooden propeller. Usage: python hispano8be.py OUTDIR
Needs kerbach_hispano8.png (hispano8be_sheet.py) next to the shared sheet. x = 0 is the front of the propeller hub, heights are measured from the propeller line.
Engine 1.36 m long, 0.86 m wide, 0.90 m high; propeller 2.50 m across with 2.15 m pitch. x = 1.55 is the firewall.
The reduction gear lifts the propeller above the crankshaft and turns it the other way round: clockwise seen from the FRONT, so the blades are
mirrored and reverse() turns the spin clip round. Radiator belongs to the three cowled looks."""
import sys
from v12kit import *
L, XP, RP, TAIL = 1.55, .10, 1.25, 3.00
CRANK, X0, PITCH = -.21, .60, .155; X1 = X0+4*PITCH+.02; CYL = [X0+.01+PITCH*(i+.5) for i in range(4)]; H45 = math.sqrt(.5)
root, mat = start('hispano8be'); mymat = own_mat('kerbach_hispano8', 'KSP/Specular', 'kerbach_hispano8'); blurmat = own_mat('kerbach_hispano8_blur', 'KSP/Alpha/Translucent', 'kerbach_hispano8')
def bp(s, across, h): return s*(h+across)*H45, CRANK+(h-across)*H45      # point of a bank (+1 left, -1 right): across > 0 is the outside of the V, h = distance from the crankshaft
SIDE, COVER, CASE, PLAIN, END, BARREL = own(0, 96), own(96, 160), own(160, 224), own(224, 256), own(960, 1024, 512, 640), own(960, 1024, 640, 768)
def wall(m, x0, x1, pts, ref, uv):
    """Open strip along the engine that faces away from ref."""
    d = [0]
    for a, b in zip(pts, pts[1:]): d.append(d[-1]+math.dist(a, b))
    for i, (a, b) in enumerate(zip(pts, pts[1:])):
        v0, v1 = (uv[2]+(uv[3]-uv[2])*d[k]/d[-1] for k in (i, i+1)); P = [pt(m, x0, *a), pt(m, x1, *a), pt(m, x1, *b), pt(m, x0, *b)]; T = [(uv[0], v0), (uv[1], v0), (uv[1], v1), (uv[0], v1)]
        f = (P[2]-P[0]).cross(P[3]-P[1]); c = pt(m, (x0+x1)/2, *ref); f.dot(sum(P, V((0, 0, 0)))/4-c) < 0 and (P.reverse(), T.reverse()); m.quad(P, T)

# ---- always shown, on the engine's own picture: cylinder blocks, cam covers, crankcase
y = Mesh(L)
ARC = [(.080, .488)]+[(.072*math.cos(t), .505+.072*math.sin(t)) for t in (math.pi*i/8 for i in range(9))]+[(-.080, .488)]
for s in (1, -1):
    B = lambda q: [bp(s, *p) for p in q]
    for k in (1, -1): wall(y, X0, X1, B([(k*.056, .285), (k*.082, .305), (k*.082, .488)]), bp(s, 0, .4), SIDE)
    wall(y, X0, X1, B([(-.056, .285), (.056, .285)]), bp(s, 0, .4), PLAIN)
    J = [(.056, .285), (.082, .305), (.082, .488), (-.082, .488), (-.082, .305), (-.056, .285)]
    for x, f in ((X0, True), (X1, False)): cap(y, x, B(J), END, f)
    uv = COVER if s > 0 else (COVER[1], COVER[0], COVER[2], COVER[3])                          # lettering upright on both sides
    wall(y, X0-.02, X1+.02, B(ARC), bp(s, 0, .48), (uv[0], uv[1], uv[3], uv[2]))
    wall(y, X0-.02, X1+.02, B([(-.08, .488), (.08, .488)]), bp(s, 0, .6), PLAIN)
    for x, f in ((X0-.02, True), (X1+.02, False)): cap(y, x, B(ARC), PLAIN, f)
    for x in CYL:                                        # steel barrels between crankcase and water jacket
        n = 14; up_ = V((s*H45, H45, 0)); si = V((s*H45, -H45, 0)); z_ = V((0, 0, 1)); o = pt(y, x, 0, CRANK)
        for (h0, r0, w0), (h1, r1, w1) in (((.165, .076, 1), (.182, .076, .8)), ((.182, .066, .75), (.300, .066, 0))):
            for j in range(n):
                P = [o+up_*h+(si*math.cos(t)+z_*math.sin(t))*r for h, r, t in ((h0, r0, 2*math.pi*j/n), (h1, r1, 2*math.pi*j/n), (h1, r1, 2*math.pi*(j+1)/n), (h0, r0, 2*math.pi*(j+1)/n))]
                T = [(BARREL[0]+(BARREL[1]-BARREL[0])*a, BARREL[2]+(BARREL[3]-BARREL[2])*w) for a, w in ((j/n, w0), (j/n, w1), ((j+1)/n, w1), ((j+1)/n, w0))]
                (P[2]-P[0]).cross(P[3]-P[1]).dot(sum(P, V((0, 0, 0)))/4-(o+up_*(h0+h1)/2)) < 0 and (P.reverse(), T.reverse()); y.quad(P, T)
C0, C1 = .575, 1.27; deck = [bp(1, .085, .170), bp(1, -.085, .170)]; roof = deck+[(-a, b) for a, b in deck[::-1]]
flank = [deck[0], (.195, CRANK+.02), (.205, CRANK), (.205, CRANK-.02), (.175, CRANK-.04)]; pan = [(.175, CRANK-.04), (.150, CRANK-.15), (.105, CRANK-.29), (0, CRANK-.315)]
for s in (1, -1): wall(y, C0, C1, [(s*a, b) for a, b in flank], (0, CRANK), CASE); wall(y, C0, C1, [(s*a, b) for a, b in pan], (0, CRANK), PLAIN)
wall(y, C0, C1, roof, (0, CRANK), PLAIN); half = flank+pan[1:]; full = half+[(-a, b) for a, b in half[-2::-1]]+[(-deck[1][0], deck[1][1]), deck[1]]
for x, f in ((C0, True), (C1, False)): cap(y, x, full, PLAIN, f)

# ---- always shown, on the shared sheet: reduction gear case, manifold, carburettor, magnetos, pumps, exhaust pipes
c = Mesh(L)
def egg(r0, r1, n=14):                                   # outline round the propeller shaft (radius r0) and the crankshaft (radius r1)
    b = math.asin((r1-r0)/-CRANK); return [(r0*math.cos(t), r0*math.sin(t)) for t in (-b+(math.pi+2*b)*i/n for i in range(n+1))]+[(r1*math.cos(t), CRANK+r1*math.sin(t)) for t in (math.pi+b+(math.pi-2*b)*i/n for i in range(n+1))]
G = [(.435, .070, .085), (.445, .100, .125), (.475, .118, .150), (.520, .122, .158), (.522, .134, .170), (.545, .134, .170), (.547, .122, .160), (.580, .122, .165)]
skin(c, [(x, egg(a, b)) for x, a, b in G], main('alu'), True); cap(c, .435, egg(.070, .085), main('alu', .3, .7, .2))
for i, (a, b) in enumerate(egg(.126, .162, 11)):
    f = c.frame(.522, *sq(a, b)); q = [f@V((.008*u, .008*v, .008)) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; c.quad(q, [c.sw('black', .5+.1*u, .5+.1*v) for u, v in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
c.lathe('steel', [(.170, .040), (.300, .040), (.302, .060), (.400, .064), (.436, .078)], 18)                                                            # propeller shaft and its bearing
c.lathe('cast', [(.425, 0), (.425, .045), (.437, .050)], 14, at=off(c, CRANK))
c.cyl('cast', .84, *sq(0, .070), .055, .17, 'out', 14); c.cyl('cast', .84, *sq(0, -.02), .075, .035, 'out', 14); c.box('cast', .84, *sq(0, .045), (.10, .10, .16), .02)      # carburettor low in the V
c.cyl('brass', .745, *sq(0, .045), .055, .055, 'along', 14); c.cyl('dark', .715, *sq(0, .045), .050, .006, 'along', 14)                                   # gauze over the air inlet
c.pipe('white', at((.84, 0, .12), (.84, 0, .195)), .036, 12, 1)
c.pipe('white', at((.84, .155, .165), (.84, .07, .195), (.84, -.07, .195), (.84, -.155, .165)), .036, 12, 3)                                             # trunk across the V, arms along each block
for s in (1, -1):
    a = [bp(s, -.082, .43), bp(s, -.125, .44), bp(s, -.135, .43)]; w = [bp(s, -.125, .435)]
    c.pipe('white', at((CYL[0]+.07, *a[0]), (CYL[0]+.07, *a[1]), (.84, *a[2]), (CYL[3]-.07, *a[1]), (CYL[3]-.07, *a[0])), .028, 10, 4)
    for x in (CYL[0]+.07, CYL[3]-.07): c.box('white', x, *sq(*bp(s, -.088, .43)), (.07, .012, .07), .003)
    c.pipe('black', at((X0+.03, *bp(s, -.105, .345)), (X1+.03, *bp(s, -.105, .345))), .008, 6, 1)                                                        # plug leads, inside and outside the V
    c.pipe('black', at((X0+.03, *bp(s, .105, .335)), (X1+.03, *bp(s, .105, .335))), .008, 6, 1)
    for x in CYL:
        for k in (-1, 1): c.pipe('brass', at((x+.03, *bp(s, k*.105, .345)), (x+.015, *bp(s, k*.115, .36)), (x, *bp(s, k*.086, .375))), .0045, 5, 1); c.cyl('white', x, *sq(*bp(s, k*.090, .378)), .010, .02, 'out', 6)
    c.pipe('black', at((X1+.045, *bp(s, 0, .17)), (X1+.045, *bp(s, 0, .49))), .022, 9, 1)                                                                # upright shafts that drive the cams
    c.pipe('iron', at((X0-.035, *bp(s, .02, .46)), (X0-.045, *bp(s, .03, .33)), (X0-.02, *bp(s, .05, .19))), .006, 5, 2)
    c.cyl('black', 1.330, *sq(s*.150, -.105), .048, .11, 'around', 12); c.cyl('brass', 1.330, *sq(s*.215, -.105), .030, .02, 'around', 10)                  # magnetos
    c.pipe('copper', at((1.335, s*.05, -.42), (1.31, s*.20, -.34), (1.27, s*.27, -.14), (1.22, *bp(s, .075, .32))), .018, 7, 3)                            # cooling water from the pump to the blocks
    for x in (.66, 1.18): c.box('cast', x, *sq(s*.225, CRANK-.01), (.05, .035, .11), .008)                                                                # engine feet
    # exhaust: four short stubs into one long black pipe
    P = lambda x: (s*(.500-.02*max(0, x-1.0)), .002-.10*max(0, x-CYL[0])); q0 = bp(s, .080, .405)
    for x in CYL: c.pipe('black', at((x-.005, *q0), (x, q0[0]+s*.07, q0[1]), (x+.05, *P(x+.05))), .026, 8, 3); c.box('iron', x, *sq(*bp(s, .086, .405)), (.075, .010, .075), .003)
    X = [CYL[0]+.03, .80, 1.00, 1.20, 1.40, 1.545]; c.pipe('black', at((CYL[0]-.065, s*.425, .004), *[(x, *P(x)) for x in X]), .040, 12, 2)
    c.cyl('black', CYL[0]-.066, *sq(s*.424, .004), .041, .02, 'along', 12); c.cyl('dark', 1.5455, *sq(*P(1.5455)), .033, .003, 'along', 12)
c.lathe('alu', [(1.27, .150), (1.31, .145), (1.345, .110), (1.375, .100), (1.388, .06), (1.389, 0)], 22, at=off(c, CRANK+.01))
c.cyl('cast', 1.325, *sq(0, -.46), .070, .09, 'along', 14); c.cyl('steel', 1.385, *sq(0, -.46), .032, .03, 'along', 10)                                     # water and oil pumps
c.box('cast', .90, *sq(0, -.535), (.17, .045, .30), .012); c.cyl('steel', 1.0, *sq(0, -.572), .034, .035, 'out', 10)                                         # oil strainer under the sump
c.pipe('copper', at((1.33, .05, -.48), (1.22, .10, -.545), (1.05, .09, -.545)), .010, 6, 2); c.pipe('copper', at((1.30, -.10, -.38), (1.0, -.19, -.36), (.62, -.185, -.33), (.55, -.13, -.28)), .008, 5, 2)

# ---- shown without the cowl: wooden-aircraft style bearers and struts
b = Mesh(L)
for s in (1, -1):
    b.pipe('iron', at((L-.03, s*.245, CRANK-.045), (.60, s*.245, CRANK-.045)), .022, 8, 1)
    b.pipe('iron', at((L-.03, s*.245, -.56), (1.0, s*.245, CRANK-.05)), .016, 7, 1); b.pipe('iron', at((L-.03, s*.245, .02), (1.30, s*.245, CRANK-.04)), .014, 6, 1)
    for x in (.66, 1.18): b.box('iron', x, *sq(s*.245, CRANK-.025), (.06, .06, .08), .008)
    b.pipe('iron', at((L-.045, s*.245, .02), (L-.045, s*.245, -.56)), .014, 6, 1)
    for u in (.02, CRANK-.045, -.56): b.box('iron', L-.018, *sq(s*.245, u), (.08, .08, .035), .006)
for u in (.02, -.56): b.pipe('iron', at((L-.045, .245, u), (L-.045, -.245, u)), .014, 6, 1)

# ---- cowl: round nose ring, belly with louvres, blisters over the cam covers, flat end 0.94 m across
ZE, RE = -.13, .469                                      # centre and radius of the flat end
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def shape(x):                                            # half width, top, depth, widest height, squareness
    t = min(1, max(0, (x-.165)/.275)); q = math.sin(math.acos(1-t)); k = ease((x-.44)/.35)
    return [lerp(.352, .460, q), lerp(.302, .330, q), lerp(.402, .590, q)+.105*k, lerp(-.05, -.13, q), 2+.35*k]
def ring(x, n=48): return oval(*shape(x), n)
def edge(s, x, u, o=.004):
    W, T_, B_, m, k = shape(x); d = (T_-m) if u > m else (B_+m); return s*(W*max(0, 1-min(1, abs(u-m)/d)**k)**(1/k)+o), u
def paintskin(w, X, sec, v, n=48):                      # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = sec(x0), sec(x1); a, z = w.bv('paint', v0), w.bv('paint', v1); mid = sum((V(p) for p in A+B), V((0, 0)))/(2*n)
        for j in range(n):
            k = (j+1) % n; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
PV = lambda t: Mesh.bv('paint', t)
FRONT = [.165, .167, .173, .186, .208, .240, .285, .345, .44, .53, .65, .79, .95, 1.12, 1.25]
def front(w):
    paintskin(w, FRONT, ring, [(x-.165)/(L-.165) for x in FRONT])
    LIP = [(.165, .352), (.168, .340), (.180, .331), (.215, .330), (.330, .334)]; n = 48                                  # rolled lip and the inside of the opening
    for (x0, r0), (x1, r1) in zip(LIP, LIP[1:]):
        for j in range(n):
            q = [(x, r*math.cos(t), -.05+r*math.sin(t)) for x, r, t in ((x0, r0, 2*math.pi*j/n), (x1, r1, 2*math.pi*j/n), (x1, r1, 2*math.pi*(j+1)/n), (x0, r0, 2*math.pi*(j+1)/n))]
            w.quad([pt(w, *p) for p in q[::-1]], [w.sw('white', *t) for t in ((.3, .3), (.3, .6), (.6, .6), (.6, .3))])
    for s in (1, -1):
        BL = [(.495, .034), (.497, .046), (.506, .064), (.522, .083), (.547, .101), (.580, .112), (.62, .117), (.95, .117), (1.26, .109), (1.36, .085), (1.45, .050), (1.52, .012)]      # blisters
        skin(w, [(x, [(s*(.335+r*math.cos(t)), .130+r*math.sin(t)) for t in (2*math.pi*j/20 for j in range(20))]) for x, r in BL], (.36, .47, PV(.72), PV(.83)), True)      # a plain stretch of the paint, without seams
        for x in CYL: patch(w, s, [(x-.045, .015, .035), (x-.03, -.005, .055), (x+.03, -.005, .060), (x+.055, .005, .045)])                      # slots for the exhaust stubs
        O_ = [(.800, -.20, -.13), (.815, -.25, -.105), (.86, -.33, -.10), (.95, -.375, -.10), (1.10, -.375, -.115), (1.20, -.345, -.13), (1.245, -.27, -.15), (1.255, -.23, -.18)]      # opening in the side panel
        patch(w, s, O_); hoop = [(x, *edge(s, x, u)) for x, u, _ in O_]+[(x, *edge(s, x, u)) for x, _, u in O_[::-1]]; w.pipe('iron', at(*hoop, hoop[0]), .006, 5, 1)
        for i in range(8):
            for u in (-.50, -.545, -.59): x = .60+.075*i; patch(w, s, [(x, u-.006, u+.006), (x+.045, u-.018, u-.006)], .003)      # louvres under the belly
def patch(w, s, P, o=.004):                              # dark patch lying on the skin: [(x, lower, upper), ...], in five strips so that it follows the curve
    P = [(x, a+(b-a)*i/5, a+(b-a)*(i+1)/5) for i in range(5) for x, a, b in P]; k = len(P)//5
    for (xa, a0, a1), (xb, b0, b1) in ((P[i], P[i+1]) for i in range(len(P)-1) if (i+1) % k): q = [pt(w, xa, *edge(s, xa, a0, o)), pt(w, xb, *edge(s, xb, b0, o)), pt(w, xb, *edge(s, xb, b1, o)), pt(w, xa, *edge(s, xa, a1, o))]; w.quad(q if s < 0 else q[::-1], [w.sw('black', *t) for t in ((.3, .3), (.6, .3), (.6, .6), (.3, .6))])
w = Mesh(L); front(w)
def flare(x):
    t = ease((x-1.25)/(L-1.25)); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), 48)
X = [1.25, 1.33, 1.41, 1.49, L]; paintskin(w, X, flare, [(x-.165)/(L-.165) for x in X]); cap(w, L, flare(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .22 keeps the top nearly straight and sweeps the belly up, -.10 is straight."""
    n = Mesh(L); front(n)
    def sec(x):
        t = max(0, (x-1.25)/(TAIL-1.25)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); c = (T_-B_)/2; H = (T_+B_)/2; z = lerp(c, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, z+H*h, H*h-z, z+(m-c)*h, lerp(k, 2, min(1, 1.5*t)), 48)
    X = [1.25, 1.45, 1.65, 1.86, 2.08, 2.28]; paintskin(n, X, sec, [i/5 for i in range(6)]); X = [2.28, 2.47, 2.63, 2.77, 2.88, 2.95, 2.988, 2.9999]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)])
    return n, sec
n, ring1 = nacelle(.22); z, ring0 = nacelle(-.13)

# ---- radiator behind the opening, with a gap in the middle for the propeller shaft and the gear case; shutters in front
g = Mesh(L); XR, RR = .315, .345; GAP = (.135, .085, -.265)
def face(s0, s1, f0, f1):                                # strip of the honeycomb between the heights f0 and f1
    P = [(s0, f0(s0)), (s1, f0(s1)), (s1, f1(s1)), (s0, f1(s0))]; g.quad([pt(g, XR, *p) for p in P], [((512+4+440*(a+RR)/(2*RR))/1024, rv(516+440*(RR-.05-b)/(2*RR))) for a, b in P])
top = lambda s: -.05+math.sqrt(max(0, RR**2-s*s)); low = lambda s: -.05-math.sqrt(max(0, RR**2-s*s)); cut = [-RR, -.33, -.29, -.235, -.18, -GAP[0], -.068, 0, .068, GAP[0], .18, .235, .29, .33, RR]
for s0, s1 in zip(cut, cut[1:]):
    if abs(s0+s1)/2 < GAP[0]: face(s0, s1, lambda s: GAP[1], top); face(s0, s1, low, lambda s: GAP[2])
    else: face(s0, s1, low, top)
wa = [(GAP[0], GAP[1]), (GAP[0], GAP[2]), (-GAP[0], GAP[2]), (-GAP[0], GAP[1]), (GAP[0], GAP[1])]
for p, q in zip(wa, wa[1:]): P = [pt(g, XR, *p), pt(g, XR, *q), pt(g, .43, *q), pt(g, .43, *p)]; T = [(PLAIN[0]+.1*a, PLAIN[2]+(PLAIN[3]-PLAIN[2])*v) for a, v in ((0, 0), (1, 0), (1, 1), (0, 1))]; inward = (P[2]-P[0]).cross(P[3]-P[1]).dot(pt(g, .37, 0, -.09)-sum(P, V((0, 0, 0)))/4) > 0; g.quad(P if inward else P[::-1], T if inward else T[::-1])
for i in range(7):                                       # shutters: thin upright slats
    s = -.243+.081*i; hi, lo = top(s)-.012, low(s)+.012
    for a, b_ in (((GAP[1]+.015, hi), (lo, GAP[2]-.01)) if abs(s) < GAP[0] else ((lo, hi),)):
        block(g, .262, .306, [(s-.004, a), (s+.004, a), (s+.004, b_), (s-.004, b_)], PLAIN)
for u in (GAP[1]+.012, GAP[2]-.012): r = math.sqrt(RR**2-(u+.05)**2)-.01; block(g, .246, .262, [(-r, u-.007), (r, u-.007), (r, u+.007), (-r, u+.007)], PLAIN)

# ---- propeller hub, wooden boss and blades
h = Mesh(L)
h.lathe('steel', [(-.045, 0), (-.045, .016), (-.048, .018), (-.048, .026), (-.040, .030), (-.022, .030), (-.020, .042), (-.004, .042), (-.002, .050), (.014, .054), (.018, .098), (.030, .100)], 24)
h.bolts(.018, .080, 8, .012, a0=22.5, h=.022)
for i in range(8): h.cyl('dark', .0165, .073, 45*i, .013, .002, 'along', 10)
h.lathe('steel', [(.170, .100), (.182, .100), (.184, .060), (.205, .050), (.206, .038)], 24)
w0 = Mesh(L); W = lambda q: rv(256+128*q)
for (x0, r0), (x1, r1), v0, v1 in (((.030, .100), (.034, .110), .5, .55), ((.034, .110), (.166, .110), .1, .9), ((.166, .110), (.170, .100), .45, .5)):
    for j in range(24):
        q0, q1 = 360*j/24, 360*(j+1)/24; f = lambda t: .16*abs((t/12) % 2-1)
        w0.quad([w0.p(x0, r0, q0), w0.p(x1, r1, q0), w0.p(x1, r1, q1), w0.p(x0, r0, q1)], [(f(j), W(v0)), (f(j), W(v1)), (f(j+1), W(v1)), (f(j+1), W(v0))])
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.15/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, c_, t, w_ or pitch(r)) for r, c_, t, w_ in ((.04, .160, .126, 12), (.13, .134, .116, 28), (.22, .134, .092, 42), (.32, .152, .070, 0), (.45, .182, .050, 0),
    (.62, .210, .035, 0), (.80, .218, .026, 0), (.96, .204, .020, 0), (1.08, .176, .015, 0), (1.17, .134, .011, 0), (1.225, .088, .008, 0), (RP, .036, .005, 0))], tex=(.001, .999, 261, 389, 118), mirror=True)
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 250))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root); O['Radiator'] = g.obj('Radiator', mymat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
for m, k, t in ((h, 'Hub', mat), (w0, 'Boss', mymat), (p, 'Blades', mymat), (q, 'Blur', blurmat)): O[k] = m.obj(k, t, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
E3 = [v for m in (c, y) for v in m.v]; print('engine: wide', 2*max(abs(v.x) for v in y.v), 'high', max(v.y for v in y.v)-min(v.y for v in E3), 'to x', max(L/2-v.z for v in c.v))
# everything always shown must fit inside the cowl or its blisters, except the exhaust
for name, m in (('Core', c), ('Cylinders', y)):
    bad = {}
    for v in m.v:
        x = L/2-v.z
        if x < .32 or (abs(v.x) > .40 and -.12 < v.y < .06): continue
        W_, T_, B_, mm, k = shape(x); u = (v.y-mm)/((T_-mm) if v.y > mm else (B_+mm))
        if (abs(v.x)/W_)**k+abs(u)**k > .98 and math.hypot(abs(v.x)-.335, v.y-.130) > .106: bad[(round(x, 2), round(v.x, 2), round(v.y, 2))] = 1
    print('sticks out', name, len(bad), list(bad)[:14])
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p_) for x in X for p_ in f(x)[::48//n]]
hull(O['Core'], 'CoreHull1', [(-.045, .02), (.018, .098), (.182, .100)], L, 14); hull(O['Core'], 'CoreHull2', [(.182, .06), (.436, .078)], L, 12)
top_ = [bp(s, *a) for s in (1, -1) for a in ((.082, .33), (.075, .52), (.03, .575), (-.05, .56))]+[(s*.205, CRANK) for s in (1, -1)]+[(s*.10, CRANK-.30) for s in (1, -1)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (.58, 1.26) for a in top_], L); hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (1.26, L) for a in ((.26, .03), (-.26, .03), (.26, -.57), (-.26, -.57))], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, *a) for x in (.44, .58) for a in egg(.12, .16, 6)], L)
BLIS = [pt(c, x, s*(.335+r*math.cos(t)), .130+r*math.sin(t)) for s in (1, -1) for x, r in ((.52, .06), (.60, .115), (1.26, .109)) for t in (-.4, .3, 1.0)]
for o, k, f in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, .165, .208, .285, .44, .60), L); hull(O[o], k+'2', R(ring, .53, .79, 1.25)+BLIS, L)
    if o == 'Cowl': hull(O[o], k+'3', R(f, 1.25, 1.41, L), L)
    else: hull(O[o], k+'3', R(f, 1.25, 1.65, 2.08), L); hull(O[o], k+'4', R(f, 2.08, 2.47, 2.77, 2.95, 2.9999), L)
for s in (1, -1): empty('exhaustTransform', (s*.489, -.085, L/2-1.55), 180, root)

def reverse(path):
    """Turn the spin clip the other way round: this gearbox makes a left-handed propeller."""
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); clip = next(k for k in hold.animation.clips if k.name.endswith('Spin'))
    for cu in clip.curves:
        if cu.property.endswith('.y'):
            for k in cu.keys: k.value = -k.value; k.tangent = tuple(-t for t in k.tangent)
    mu.write(path)
f = sys.argv[1]+'/hispano8be.mu'; finish(root, L, f, XP)
animate(f, 'hispano8be'); reverse(f)
