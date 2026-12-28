"""Rolls-Royce Merlin 61 with the Spitfire IX's four-blade propeller and spinner. Usage: python merlin.py OUTDIR
Needs kerbach_merlin.png (v12_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner, heights are measured from the propeller line.
Engine 2.25 m long, 0.78 m wide; propeller 3.28 m (10 ft 9 in). x = 2.95 is the firewall. Looks are the same as the R-1830's."""
import sys
from v12kit import *
L, XP, RP, TAIL = 2.95, .55, 1.6385, 4.70
root, mat = start('merlin'); mymat = own_mat('kerbach_merlin', 'KSP/Specular', 'kerbach_merlin'); blurmat = own_mat('kerbach_merlin_blur', 'KSP/Alpha/Translucent', 'kerbach_merlin')
e = V12(L, x0=1.07, pitch=.154, crank=-.17)
BOX, ROUND = own(416, 512, 256, 512), own(416, 512, 512, 768)

# ---- always shown, on the engine's own picture: block, crankcase, stubs, intercooler
y = Mesh(L); e.blocks(y); e.stubs(y)
e.crankcase(y, 1.00, 2.10, [(1.00, .45), (1.20, .62), (1.55, .95), (1.70, 1), (2.02, 1), (2.10, .7)])
Q = [(.15, .20), (.15, .455), (-.15, .455), (-.15, .20)]
for a, b_ in zip(Q, Q[1:]): e.wall(y, 2.085, 2.30, [a, b_], (0, .33), BOX)
cap(y, 2.085, Q, BOX); cap(y, 2.30, Q, BOX, False)
for s in (1, -1): block(y, 2.045, 2.12, [e.bp(s, a, h) for a, h in ((.075, .34), (.075, .57), (-.075, .57), (-.075, .34))], V12.SUMP, V12.END)                # camshaft drives behind the heads

# ---- always shown, on the shared sheet: gear case, supercharger, plumbing
c = Mesh(L); shaft = off(c, 0); sc = off(c, -.08)
c.lathe('steel', [(.60, 0), (.60, .058), (.85, .058)], 14)
G = [(.835, .115, 0), (.840, .165, 0), (.875, .205, 0), (.94, .212, -.015), (1.01, .222, -.05)]                                                             # reduction gear case, sagging towards the crankshaft
skin(c, [(x, oval(r, r+u, r-u-u*.6, u, 2, 28)) for x, r, u in G], main('steel'), True); cap(c, .835, oval(.115, .115, .115, 0, 2, 28), flat('iron'))
c.bolts(.868, .188, 18, .009); c.bolts(.838, .135, 10, .008)
for s, u in ((.15, -.25), (-.16, -.24)): c.cyl('cast', .93, *sq(s, u), .048, .13, 'along', 12)                                                              # governor and pump under the nose
c.cyl('black', .86, *sq(-.16, -.24), .034, .10, 'along', 10)
c.lathe('steel', [(2.09, .16), (2.15, .215), (2.24, .262), (2.29, .270), (2.295, .292), (2.325, .292), (2.33, .268), (2.42, .262), (2.425, .280), (2.45, .280), (2.455, .245), (2.52, .225), (2.555, .15), (2.60, .14), (2.605, 0)], 30, at=sc)       # two-stage supercharger
for x, r, n in ((2.294, .281, 26), (2.424, .271, 24)):
    for k in range(n): t = 2*math.pi*k/n; f = c.frame(x, *sq(r*math.cos(t), -.08+r*math.sin(t))); q = [f@V((.008*a, .008*b, .008)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; c.quad(q, [c.sw('iron', .5+.1*a, .5+.1*b) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
c.pipe('iron', at((2.40, .10, .13), (2.42, .06, .28), (2.40, 0, .37), (2.28, 0, .37)), .068, 12, 3)                                                       # air trunk up to the intercooler
c.pipe('iron', at((2.57, 0, -.08), (2.66, 0, -.12), (2.66, 0, -.34)), .085, 12, 3); c.box('cast', 2.62, *sq(0, -.40), (.24, .14, .17), .02); c.box('dark', 2.62, *sq(0, -.475), (.19, .012, .12), .003)      # intake elbow and carburettor
for s in (1, -1):
    c.cyl('black', 2.10, *sq(s*.235, .035), .058, .13, 'along', 14); c.cyl('black', 2.02, *sq(s*.255, .02), .040, .06, 'along', 12)                           # magnetos
    c.cyl('steel', 1.055, *sq(s*.155, .345), .030, .07, 'along', 12); c.cyl('black', 1.018, *sq(s*.155, .345), .022, .02, 'along', 10)                        # covers in front of the camshafts
    c.pipe('iron', at((2.07, s*.10, -.38), (1.92, s*.20, -.32), (1.84, s*.245, -.10), (1.80, s*.232, .03)), .020, 7, 3)                                       # coolant into the blocks
    c.pipe('iron', at((1.05, s*.10, .33), (1.00, s*.12, .26), (1.00, s*.19, .12), (.97, s*.20, .04)), .011, 6, 2)
    c.pipe('copper', at((1.10, s*.062, .335), (2.03, s*.062, .335)), .012, 6, 1)                                                                              # coolant rail in the V
    for x in e.cyl[::2]: c.pipe('copper', at((x, s*.062, .335), (x, s*.13, .372)), .008, 5, 1)
    for x in (1.30, 1.92): c.box('cast', x, *sq(s*.215, -.165), (.10, .05, .09), .01)                                                                         # engine feet
c.cyl('cast', 2.08, *sq(0, -.40), .070, .10, 'along', 14); c.cyl('iron', 2.08, *sq(0, -.475), .030, .06, 'out', 10)                                          # coolant pump
skin(c, [(1.08, [(.075, .10), (.075, .215), (.045, .245), (-.045, .245), (-.075, .215), (-.075, .10)]), (2.09, [(.075, .10), (.075, .225), (.045, .255), (-.045, .255), (-.075, .225), (-.075, .10)])], main('alu')); cap(c, 1.08, [(.075, .10), (.075, .215), (.045, .245), (-.045, .245), (-.075, .215), (-.075, .10)], flat('iron'))      # inlet trunk in the V
c.cyl('blue', 1.40, *sq(.262, -.085), .062, .26, 'along', 16); c.cyl('steel', 1.575, *sq(.262, -.085), .054, .09, 'along', 14); c.cyl('iron', 1.68, *sq(.250, -.085), .032, .13, 'along', 10)            # generator, on the left
c.cyl('steel', 1.98, *sq(-.265, -.10), .042, .16, 'along', 12); c.pipe('brass', at((1.95, -.25, -.20), (1.75, -.24, -.27), (1.40, -.20, -.30), (1.20, -.17, -.26)), .010, 6, 2)
c.pipe('red', at((2.13, .10, -.36), (2.30, .22, -.36), (2.52, .20, -.36), (2.60, .11, -.38)), .018, 7, 3)
e.leads(c)

# ---- shown without the cowl: the engine mount
b = Mesh(L)
for s in (1, -1):
    b.pipe('iron', at((L-.04, s*.40, -.19), (2.20, s*.335, -.20), (1.92, s*.272, -.20), (1.28, s*.255, -.20)), .022, 8, 2)
    b.pipe('iron', at((L-.04, s*.36, -.52), (1.93, s*.272, -.21)), .019, 8, 1); b.pipe('iron', at((L-.04, s*.40, -.19), (2.35, s*.36, -.355)), .014, 6, 1)
    for x in (1.30, 1.92): b.box('iron', x, *sq(s*.25, -.19), (.07, .07, .09), .01)
    for u, w in ((-.19, .40), (-.52, .36)): b.box('iron', L-.025, *sq(s*w, u), (.09, .09, .05), .008)
b.pipe('iron', at((L-.06, .36, -.52), (L-.06, -.36, -.52)), .014, 6, 1); b.pipe('iron', at((L-.06, .40, -.19), (L-.06, .36, -.52)), .014, 6, 1); b.pipe('iron', at((L-.06, -.40, -.19), (L-.06, -.36, -.52)), .014, 6, 1)

# ---- cowl: round behind the spinner, slim along the engine with a deep chin; the flat end is a 1.25 m circle
ZE, RE = -.12, .625                                     # centre and radius of the flat end
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
FRONT = [.775, .80, .85, .92, 1.00, 1.10, 1.22, 1.36, 1.55, 1.75, 1.95, 2.10]
def shape(x):                                            # half width, top, depth, widest height, squareness
    t = min(1, max(0, (x-.775)/.42)); q = math.sin(math.pi/2*t); d = ease((x-.775)/1.25)**.8
    return [lerp(.345, .440, q), lerp(.345, .475, q), lerp(.345, .600, d), lerp(0, .10, t), lerp(2, 2.75, q)]
def ring(x, n=48): return oval(*shape(x), n)
def paintskin(w, X, sec, v, n=48):                      # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = sec(x0), sec(x1); a, z = w.bv('paint', v0), w.bv('paint', v1); mid = sum((V(p) for p in A+B), V((0, 0)))/(2*n)
        for j in range(n):
            k = (j+1) % n; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
def front(w):
    v = [(x-.775)/(L-.775) for x in FRONT]; paintskin(w, FRONT, ring, v)
    cap(w, .7755, ring(.775), flat('iron'))
    for s in (1, -1):                                    # dark slot the stubs come out of, lying on the skin
        up = e.bp(s, e.wide, e.port)[1]; X = [1.095, 1.12]+[1.12+.94*i/6 for i in range(1, 7)]+[2.085]
        def edge(x, u, o=.004):
            W, T_, B_, m, k = shape(x); return s*(W*(1-min(1, abs((u-m)/(T_-m)))**k)**(1/k)+o), u
        S_ = [(x, [edge(x, up-.047*h), edge(x, up, .007), edge(x, up+.040*h)]) for x, h in zip(X, [.45]+[1]*7+[.45])]; skin(w, S_, flat('black'))
        for z in (.052, -.058): w.pipe('iron', at(*[(x, *edge(x, up+z, .002)) for x in X]), .006, 4, 1)
    # air intake under the belly
    I = [(1.90, .15, .63), (1.93, .17, .655), (2.05, .18, .68), (2.30, .18, .68), (2.58, .15, .60), (2.86, .11, .42)]
    skin(w, [(x, [(a, -.30), (a, -(z-.05)), (a-.045, -z), (-a+.045, -z), (-a, -(z-.05)), (-a, -.30)]) for x, a, z in I], main('paint', .55, .95, .4))
    x, a, z = I[0]; cap(w, x, [(a, -.56), (a, -(z-.05)), (a-.045, -z), (-a+.045, -z), (-a, -(z-.05)), (-a, -.56)][::-1], (.4, .6, Mesh.bv('dark', .3), Mesh.bv('dark', .7)))
w = Mesh(L); front(w)
def flare(x):
    t = max(0, (x-2.10)/(L-2.10)); t = .55*t**1.6+.45*ease(t); W, T_, B_, m, k = shape(x); return oval(lerp(W, RE, t), lerp(T_, ZE+RE, t), lerp(B_, RE-ZE, t), lerp(m, ZE, t), lerp(k, 2, t), 48)
X = [2.10, 2.25, 2.40, 2.55, 2.70, 2.83, L]; paintskin(w, X, flare, [(x-.775)/(L-.775) for x in X]); cap(w, L, flare(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .30 keeps the top nearly straight and sweeps the belly up, -.06 is straight."""
    n = Mesh(L); front(n)
    def sec(x):
        t = max(0, (x-2.10)/(TAIL-2.10)); W, T_, B_, m, k = shape(x); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); c = (T_-B_)/2; H = (T_+B_)/2; z = lerp(c, lift, ease(t)*.35+.65*t**1.5)
        return oval(W*h, z+H*h, H*h-z, z+(m-c)*h, lerp(k, 2, min(1, 1.5*t)), 48)
    X = [2.10, 2.40, 2.72, 3.04, 3.36, 3.64]; paintskin(n, X, sec, [i/5 for i in range(6)]); X = [3.64, 3.92, 4.16, 4.36, 4.52, 4.62, 4.68, 4.6999]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)])
    return n, sec
n, ring1 = nacelle(.30); z, ring0 = nacelle(-.06)

# ---- propeller
h = Mesh(L)
SPIN = [(0, 0), (.006, .024), (.03, .062), (.08, .112), (.16, .168), (.26, .222), (.36, .264), (.47, .302), (.58, .329), (.68, .342), (.755, .345)]
h.lathe('paint', SPIN, 36, v=(.04, .27)); h.lathe('steel', [(.755, .345), (.760, .335), (.762, .06)], 36)
for k in range(4): h.cyl('dark', XP, .305, 90+90*k, .098, .036, 'out', 16); h.cyl('steel', XP, .325, 90+90*k, .064, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 4, [(r, ch, t, min(62, pitch(r))) for r, ch, t in ((.27, .105, .100), (.40, .150, .078), (.56, .215, .055), (.78, .258, .040), (1.02, .272, .029), (1.24, .255, .021), (1.42, .212, .015), (1.55, .150, .011), (1.61, .090, .009), (RP, .030, .006))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# everything always shown must fit inside the cowl, except the stubs
for name, m in (('Core', c), ('Cylinders', y)):
    out = {}
    for v in m.v:
        x = L/2-v.z
        if x < .80: continue
        W, T_, B_, mm, k = shape(x); u = (v.y-mm)/((T_-mm) if v.y > mm else (B_+mm)); f = (abs(v.x)/W)**k+abs(u)**k
        if f > .97: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
    print('sticks out', name, len(out), dict(list(out.items())[:400 if name == 'Core' else 12]))
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=18: [pt(c, x, *p) for x in X for p in f(x)[::max(1, 48//n)]]
hull(O['Core'], 'CoreHull1', [(.0, .02), (.16, .168), (.36, .264), (.58, .329), (.755, .345)], L, 14); hull(O['Core'], 'CoreHull2', [(.835, .165), (.875, .205), (1.01, .222)], L)
top = [e.bp(s, *a) for s in (1, -1) for a in ((.105, .505), (.102, .575), (.072, .600), (-.072, .600))]+[(s*.205, -.17) for s in (1, -1)]+[(s*.12, -.36) for s in (1, -1)]
hull(O['Bare'], 'BareHull1', [pt(c, x, *a) for x in (1.02, 2.10) for a in top], L); hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (2.10, 2.31) for a in ((.15, .455), (-.15, .455), (.28, .0), (-.28, .0), (.2, -.36), (-.2, -.36))], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, *a) for x in (2.31, L) for a in ((.28, .16), (-.28, .16), (.40, -.19), (-.40, -.19), (.36, -.52), (-.36, -.52))], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, .775, .92, 1.10, 1.36, 2.10), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, 2.02, 2.34, 2.64, L), L)
    else: hull(O[o], k+'2', R(g, 2.10, 2.72, 3.36), L); hull(O[o], k+'3', R(g, 3.36, 3.92, 4.36, 4.62, 4.6999, n=16), L)
for s in (1, -1): empty('exhaustTransform', (s*.50, .20, L/2-1.95), 180, root)
f = sys.argv[1]+'/merlin.mu'; finish(root, L, f, XP)
animate(f, 'merlin')
