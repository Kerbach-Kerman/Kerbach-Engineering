"""BMW 801 D-2 with the Fw 190A's three-blade VDM propeller. Usage: python bmw801.py OUTDIR
Uses kerbach_radial.png (radial_sheet.py) unchanged; blade and disc stop short of its yellow tips, because the VDM blades were plain. x = 0 is the tip of the spinner.
Engine 1.29 m across, propeller 3.30 m. x = 2.45 is the firewall, where it bolts to the aircraft. Looks are the same as the R-1830's.
The twelve-blade cooling fan turns three times for each turn of the propeller (3.17 on the real one; a loop needs a whole number)."""
import sys
from propkit import *
L, XP, RP = 2.45, .47, 1.65
root, mat = start('bmw801'); cylmat = radial_mat('kerbach_radial', 'KSP/Specular'); blurmat = radial_mat('kerbach_blur', 'KSP/Alpha/Translucent')

# ---- cylinders: two rows of seven, fins painted
y = Mesh(L); FRONT, REAR = 1.10, 1.34
CYL = [(x, a0+360*k/7) for x, a0 in ((FRONT, 90), (REAR, 90+360/14)) for k in range(7)]
for x, a in CYL:
    ribbed(y, x, a, [(.28, .086), (.445, .086)], (0, 128)); ribbed(y, x, a, [(.445, .086), (.45, .108), (.555, .108), (.594, .078), (.599, 0)], (128, 256), sx=1.05)
    for o in (-1, 1): rocker(y, x, .586, a, o*.066, (.064, .088, .135))

# ---- always shown: nose case, crankcase, blower, control box, the fourteen exhaust pipes
c = Mesh(L)
c.lathe('steel', [(.60, .056), (.80, .056)], 16)
c.lathe('cast', [(.78, .05), (.78, .150), (.80, .175), (.83, .200), (.86, .235), (.91, .268), (.94, .275)], 28)
c.lathe('steel', [(.94, .275), (.94, .305), (.965, .305), (.97, .290), (1.04, .300), (1.22, .306), (1.44, .300)], 28)
c.lathe('alu', [(1.44, .300), (1.45, .400), (1.51, .418), (1.58, .400), (1.63, .34)], 28)
c.lathe('cast', [(1.63, .34), (1.67, .32), (1.69, .355), (1.84, .355), (1.88, .31), (1.94, .23), (2.09, .21), (2.095, 0)], 28)
c.bolts(.938, .290, 21, .011)
IG = .47; c.pipe('iron', [(.955, IG, a) for a in range(0, 361, 12)], .013, 5, 1)                                                  # ignition ring
for a in (55, 125): c.pipe('iron', [(.90, .265, a), (.93, .37, a), (.955, IG, a)], .013, 5, 1)
for x, a in CYL:
    front = x == FRONT; top = x-.108
    c.pipe('iron', [(.965, IG, a+3), (.975, .55, a+3), (top if front else 1.24, .545, a+(3 if front else 1))], .007, 4, 1)
    for o in (-1, 1): c.pipe('black', [(.915, .262, a+o*(5 if front else 4)), (top+.03 if front else 1.23, .575, a+o*6.4)], .012, 6, 1)     # pushrods
    c.pipe('black', [(1.52, .395, a+9), (1.535, .475, a+9), (x+.14, .555, a+7), (x+.065, .53, a+6)], .031, 6, 1)                    # intake pipes
c.box('cast', 1.78, .42, 270, (.34, .20, .24), .02); c.box('iron', 1.78, .535, 270, (.24, .04, .17), .01)                           # the control box that set mixture, boost and pitch from one lever
for k in range(7): c.pipe('copper', [(1.78, .41, 90+(k-3)*4), (1.66, .47, 90+(k-3)*17), (1.57, .48, 90+(k-3)*26)], .006, 4, 1)      # fuel injection lines
c.box('cast', 1.78, .39, 90, (.18, .12, .16), .02)
for a in (60, 120): c.cyl('black', 2.03, .15, a, .060, .17, 'along', 12)                                                            # magnetos
c.cyl('steel', 2.14, .06, 270, .060, .16, 'along', 12); c.cyl('red', 2.11, .17, 200, .038, .12, 'along', 10); c.cyl('brass', 2.11, .17, 340, .034, .12, 'along', 10)
# four pipes in a row on each side, above the wing, and six underneath: cylinder angle -> angle where the pipe comes out
OUT = {90: 35, 64: 21, 39: 7, 13: -7, -13: -50, -39: -64, -64: -78, 116: 145, 141: 159, 167: 173, 193: 187, 219: 230, 244: 244, 270: 258}
for x, a in CYL:
    k, = [k for k in OUT if abs((a-k+180) % 360-180) < 1]; e = OUT[k]; m = (k+e)/2
    c.pipe('iron', [(x+.09, .54, k+(6 if e < k else -6)), (1.57, .575, k+(e-k)*.15), (1.74, .575, m), (1.89, .595, e), (2.02, .655, e)], .037, 8, 2)
    c.cyl('dark', 2.017, .654, e, .032, .012, 'along', 8)

# ---- shown without the cowl: engine mount and the two air ducts beside the cylinders
b = Mesh(L)
b.pipe('black', [(1.66, .44, a) for a in range(0, 361, 20)], .024, 6, 1)
for k in range(4):
    e = 45+90*k
    for o in (-26, 26): b.pipe('black', [(1.66, .44, e+o), (2.43, .54, e)], .018, 6, 1)
    b.box('iron', 2.425, .54, e, (.10, .10, .05), .008); b.cyl('iron', 1.64, .44, e, .031, .06, 'along', 8)
for a in (-6, 186): b.pipe('white', [(.93, .69, a), (1.20, .70, a), (1.52, .69, a), (1.68, .58, a), (1.76, .34, a)], .055, 10, 4); b.cyl('dark', .932, .69, a, .047, .012, 'along', 10)

# ---- shown with the cowl
RC, RB = .665, .635                                      # cowl, and the body behind the exhaust gap
def blister(w, a, st, seg=10):
    """Bulge lying on the cowl at angle a: st = (x, half width, height, radius it lies on)."""
    P = lambda s, j: w.p(s[0], s[3]-.003+(s[2]+.003)*math.cos(math.pi*(j/seg-.5))**1.2, a+math.degrees(s[1]*(2*j/seg-1)/s[3])); u = lambda j: .905+.075*j/seg
    for i, (s, t) in enumerate(zip(st, st[1:])):
        v0, v1 = (w.bv('paint', .08+.84*k/(len(st)-1)) for k in (i, i+1))
        for j in range(seg): w.quad([P(s, j), P(t, j), P(t, j+1), P(s, j+1)], [(u(j), v0), (u(j), v1), (u(j+1), v1), (u(j+1), v0)])
def rise(x, a):
    """How much higher the Fw 190's gun cover lies than the round body, falling to nothing at the flat end."""
    e = max(0, min(1, (50-abs((a-90+180) % 360-180))/25)); t = max(0, min(1, (x-2.03)/(L-2.03))); return .062*e*e*(3-2*e)*(1-t*t*(3-2*t))
def front(w, stub=0):
    w.lathe('paint', [(.66, .398), (.60, .400), (.572, .412), (.560, .435), (.566, .462), (.60, .500), (.67, .540), (.76, .583), (.90, .632), (1.02, .651), (1.10, .656), (1.40, .663), (1.55, RC)], 56, uo=-.395)     # armoured ring with the oil tank and cooler inside
    for x, r in ((.675, .543), (.905, .634)): w.lathe('dark', [(x, r+.0012), (x+.007, r+.0042)], 56)                                # its two joints
    w.lathe('paint', [(1.55, RC), (1.555, RC-.004), (1.56, RC), (1.89, RC)], 56, uo=-.395)
    w.lathe('dark', [(1.89, RC-.008), (1.30, RC-.010), (1.03, .643), (.90, .620), (.84, .47), (.66, .398)], 40)
    w.lathe('dark', [(1.85, .54), (1.90, .55), (1.99, .620)], 40)
    def arc(band, a0, a1, r0, r1, x0, x1, n=8, t=.008, v=(.70, .97), top=0):
        P = lambda i, k, d: S(i, k, d); u = lambda i: (a0+(a1-a0)*i/n)/360; m = max(1, round((x1-x0)/.06)); A = lambda i: a0+(a1-a0)*i/n; S = lambda i, c, d=0: w.p(x0+(x1-x0)*c, r0+(r1+rise(x1, A(i))*top-r0)*c-d, A(i))
        for i in range(n):
            for k in range(m): c, d = k/m, (k+1)/m; w.quad([S(i, c), S(i, d), S(i+1, d), S(i+1, c)], [(u(i), w.bv(band, v[0]+(v[1]-v[0])*c)), (u(i), w.bv(band, v[0]+(v[1]-v[0])*d)), (u(i+1), w.bv(band, v[0]+(v[1]-v[0])*d)), (u(i+1), w.bv(band, v[0]+(v[1]-v[0])*c))])      # short pieces, so that they bend with the skin
            w.quad([P(i, 1, 0), P(i, 1, t), P(i+1, 1, t), P(i+1, 1, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
            w.quad([P(i+1, 0, 0), P(i+1, 0, t), P(i, 0, t), P(i, 0, 0)], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
        for i, o in ((0, 1), (n, -1)): w.quad([P(i, 0, 0), P(i, 0, t), P(i, 1, t), P(i, 1, 0)][::o], [w.sw('iron', .5+.1*q, .5) for q in (0, 1, 1, 0)])
    for a0, a1, n in ((45, 135, 12), (197, 220, 4), (320, 343, 4)): arc('paint', a0, a1, RC, RB+.003, 1.89, 2.03, n, top=stub)                 # closed between the groups of pipes
    for m in (14, 166):                                   # three cooling slots behind the pipes on each side
        arc('steel', m-29, m+29, RB+.004, RB+.004, 2.05, 2.40, 8, .010)
        for k in range(3): x = 2.17+.062*k; arc('dark', m-22, m+22, RB+.0055, RB+.0055, x, x+.030, 8, .003, (.3, .7)); arc('paint', m-22, m+22, RB+.005, RB+.018, x+.030, x+.052, 8, .010)
    for a in (-8, 188): blister(w, a, [(.93, .01, 0, .628), (1.00, .070, .022, .640), (1.12, .110, .045, .652), (1.35, .125, .056, .660), (1.62, .120, .052, RC), (1.80, .095, .032, RC), (1.885, .06, .010, RC)])     # over the air ducts
w = Mesh(L); front(w, 1)                                          # standard: flat end that bolts to a fuselage
X = [1.95, 2.00, 2.03, 2.08, 2.14, 2.20, 2.26, 2.32, 2.38, L]
for x0, x1 in zip(X, X[1:]):                                      # in short rings, so that the Match button can bend it
    v0, v1 = (w.bv('paint', (x-X[0])/(L-X[0])) for x in (x0, x1)); R = lambda x, a: (RB if x > 2.00 else RB-.030*(2.00-x)/.05)+rise(x, a)
    for j in range(48): a, b_ = 7.5*j, 7.5*(j+1); w.quad([w.p(x0, R(x0, a), a), w.p(x1, R(x1, a), a), w.p(x1, R(x1, b_), b_), w.p(x0, R(x0, b_), b_)], [(.3+j/48, v0), (.3+j/48, v1), (.3+(j+1)/48, v1), (.3+(j+1)/48, v0)])
w.lathe('steel', [(L, RB), (L+.001, 0)], 48)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL, X0 = 4.30, 2.42
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .29 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x):
        t = max(0, (x-X0)/(TAIL-X0)); return (RB if x > 2.00 else RB-.030*(2.00-x)/.05)*math.sqrt(max(0, 1-t**2.3))*(1-.12*t), lift*t**1.6
    def ring(x, m=48): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v, m=48):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(m):
                k = (j+1) % m; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(.3+j/m, v0), (.3+j/m, v1), (.3+(j+1)/m, v1), (.3+(j+1)/m, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([1.95, 2.00, 2.20, 2.42, 2.62, 2.85, 3.08, 3.31, 3.54, 3.74], (0, 1)); skin([3.74, 3.90, 4.05, 4.17, 4.25, 4.285, TAIL], (.72, .97))
    return n, ring
n, ring = nacelle(.29); z, ring0 = nacelle(0)

# ---- propeller: black spinner with the white spiral, cannon hole at its tip
h = Mesh(L)
PRO = [(0, 0), (.004, .035), (.02, .075), (.05, .118), (.10, .165), (.16, .204), (.24, .240), (.33, .264), (.43, .278), (.545, .282)]
dist = [0]
for p0, p1 in zip(PRO, PRO[1:]): dist.append(dist[-1]+math.dist(p0, p1))
def on(t):                                                # point on the spinner's outline, t = 0 to 1 along its length
    d = t*dist[-1]; i = next(i for i in range(1, len(dist)) if d <= dist[i]+1e-9); k = (d-dist[i-1])/(dist[i]-dist[i-1]); return [p+(q-p)*k for p, q in zip(PRO[i-1], PRO[i])]
SEG, N, WHITE = 36, 22, 6                                 # the mesh twists with the spiral, so its edges stay sharp
for i in range(N):
    (x0, r0), (x1, r1) = on(i/N), on((i+1)/N); t0, t1 = 400*i/N, 400*(i+1)/N
    for j in range(SEG):
        s = 'white' if j < WHITE else 'black'; a = 10*j
        q = [h.p(x0, r0, a+t0), h.p(x1, r1, a+t1), h.p(x1, r1, a+10+t1), h.p(x0, r0, a+10+t0)]; u = [h.sw(s, *k) for k in ((.4, .4), (.4, .6), (.6, .6), (.6, .4))]
        if i == 0: q.pop(3); u.pop(3)
        h.quad(q, u)
h.lathe('steel', [(.545, .282), (.552, .272), (.554, .05)], 36); h.cyl('dark', .003, 0, 0, .024, .016, 'along', 12)
for k in range(3): h.cyl('dark', XP, .255, 90+120*k, .092, .040, 'out', 14); h.cyl('steel', XP, .285, 90+120*k, .068, .080, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.24, .10, .10), (.38, .125, .092), (.50, .185, .064), (.68, .270, .044), (.90, .312, .032), (1.12, .308, .024), (1.35, .262, .016), (1.53, .185, .011), (1.62, .110, .008), (RP, .040, .006))], tex=(0, .92, 258, 258, 124))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 226))
g = Mesh(L)                                               # cooling fan
g.lathe('steel', [(.61, .06), (.61, .245), (.625, .262), (.755, .270), (.765, .26), (.765, .06)], 28); g.blades(.69, .262, .388, 12, .125, 42, 8)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', cylmat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Fan'] = g.obj('Fan', mat, spin); O['Blades'] = p.obj('Blades', cylmat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .03), (.05, .118), (.16, .204), (.33, .264), (.545, .282)], L, 12); hull(O['Core'], 'CoreHull2', [(.61, .27), (.80, .27), (.94, .30)], L)
hull(O['Bare'], 'BareHull1', [(.99, .635), (1.47, .635)], L); hull(O['Bare'], 'BareHull2', [(1.47, .57), (1.69, .57)], L); hull(O['Bare'], 'BareHull3', [(1.69, .45), (L, .57)], L)
FH = [(.560, .435), (.60, .500), (.76, .583), (.90, .632), (1.10, .656), (1.89, RC), (2.03, .640)]
hull(O['Cowl'], 'CowlHull1', FH, L); hull(O["Cowl"], "CowlHull2", [(x, RB) for x in (2.03, 2.17, 2.31, L)], L)
for o, k, f in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FH, L)
    hull(O[o], k+'2', [v for x in (2.03, 2.42, 2.85, 3.31) for v in f(x, 18)], L); hull(O[o], k+'3', [v for x in (3.31, 3.74, 4.05, 4.25, TAIL) for v in f(x, 18)], L)
empty('exhaustTransform', (.66, 0, L/2-2.03), 180, root)
f = sys.argv[1]+'/bmw801.mu'; finish(root, L, f, XP)
animate(f, 'bmw801')
# the fan hangs under the propeller, so two extra turns of its own make three
mu = Mu().read(f); clip = next(o for o in mu.obj.children if o.transform.name == 'PropAnim').animation.clips[0]; K = 32; H = -2*math.pi
for a, fn in dict(x=lambda t: (0, 0), y=lambda t: (math.sin(H*t), H*math.cos(H*t)), z=lambda t: (0, 0), w=lambda t: (math.cos(H*t), -H*math.sin(H*t))).items():
    clip.curves.append(curve('PropSpin/Fan', 'm_LocalRotation.'+a, [(i/K, *fn(i/K)) for i in range(K+1)]))
mu.write(f)
