"""Klimov VK-105PF with the Yak-9's three-blade propeller and hollow spinner. Usage: python vk105.py OUTDIR
Needs kerbach_vk105.png (vk105_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner, heights are measured from the propeller line.
Cowl, spinner, stubs, oil cooler and blade are measured from V. Kondratyev's Yak-9 drawings. Engine about 2.03 m long, propeller 3.00 m.
The propeller shaft runs above the crankcase, between the banks, so a cannon can fire through it. x = 2.50 is the firewall. Looks are the same as the R-1830's."""
import sys
from v12kit import *
L, XP, RP, X0, TAIL = 2.50, .40, 1.50, 2.10, 4.25
root, mat = start('vk105'); mymat = own_mat('kerbach_vk105', 'KSP/Specular', 'kerbach_vk105'); blurmat = own_mat('kerbach_vk105_blur', 'KSP/Alpha/Translucent', 'kerbach_vk105')
e = V12(L, x0=.86, pitch=.17, crank=-.28, wide=.095); e.COVER_PTS = [(.095, .545), (.091, .562), (.058, .582), (-.058, .582), (-.091, .562), (-.095, .545)]
BOX, ROUND = own(416, 512, 256, 512), own(416, 512, 512, 768)

# ---- the cowl's outline: distance behind the spinner tip, half width, height, depth, height of the widest place, squareness above and below
ST = [(.525, .305, .305, .305, 0, 2, 2), (.60, .325, .322, .360, .01, 2.15, 2), (.70, .350, .342, .425, .02, 2.4, 2.05), (.82, .380, .362, .490, .03, 2.7, 2.1), (.95, .402, .378, .545, .05, 2.8, 2.1), (1.10, .415, .391, .585, .05, 2.8, 2.15),
      (1.30, .428, .402, .625, .05, 2.8, 2.2), (1.50, .436, .411, .655, .05, 2.7, 2.2), (1.70, .443, .419, .680, .04, 2.7, 2.2), (1.90, .450, .427, .695, .03, 2.6, 2.2), (X0, .455, .435, .705, .02, 2.6, 2.2), (L, .460, .450, .710, 0, 2.5, 2.2)]
def shape(x):
    x = min(max(x, ST[0][0]), ST[-1][0])
    for p, q in zip(ST, ST[1:]):
        if x <= q[0]: t = (x-p[0])/(q[0]-p[0]); return [a+(b-a)*t for a, b in zip(p[1:], q[1:])]
def lerp(a, b, t): return a+(b-a)*t
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def egg(W, T, B, m, nu, nl, n=48):
    P = []
    for j in range(n):
        a = 2*math.pi*j/n; c, s = math.cos(a), math.sin(a); k = 2/(nu if s > 0 else nl); P.append((math.copysign(abs(c)**k, c)*W, m+math.copysign(abs(s)**k, s)*((T-m) if s > 0 else (B+m))))
    return P
def ring(x, n=48): return egg(*shape(x), n)
def side(x, u, o=.004):                                  # half width of the skin at height u
    W, T, B, m, nu, nl = shape(x); d, k = ((u-m)/(T-m), nu) if u > m else ((m-u)/(B+m), nl); return W*(1-min(1, d)**k)**(1/k)+o
def height(x, s, o=.004):                                # height of the skin at half width s, upper side
    W, T, B, m, nu, nl = shape(x); return m+(T-m)*(1-min(1, abs(s)/W)**nu)**(1/nu)+o

# ---- the engine on its own picture. All of the engine is in the Bare look, because the cowl is closed all round
y = Mesh(L); e.blocks(y)
def stubs(m):                                            # six pipes a side in groups of 1, 2, 2, 1, as on the Yak
    cyl = e.cyl
    for i, x in enumerate(cyl):
        d = (0, .042, -.042, .042, -.042, 0)[i]; w = side(x+.08, .11, 0)-e.bp(1, e.wide, e.port)[0]
        e.cyl = [x]; e.stubs(m, path=((-.02, 0, 0), (.6*w, .012+.4*d, 0), (w+.028, .062+.85*d, -.012), (w+.085, .150+d, -.040)))
    e.cyl = cyl
stubs(y)
e.crankcase(y, .85, 1.95, [(.85, .30), (1.00, .50), (1.35, .92), (1.50, 1), (1.85, 1), (1.95, .8)], pan=((.175, -.10), (.13, -.23), (.05, -.29)))
G = [(.675, .105, .105, .105), (.682, .155, .150, .24), (.72, .195, .190, .36), (.80, .222, .212, .425), (.86, .230, .215, .44)]                             # tall reduction gear case: round above, reaching down to the crankshaft
skin(y, [(x, egg(w, t, b, 0, 2, 2.3, 28)) for x, w, t, b in G], V12.SUMP, True); cap(y, .675, egg(.105, .105, .105, 0, 2, 2, 28), ROUND)
cap(y, .86, egg(*G[-1][1:], 0, 2, 2.3, 28), V12.SUMP, False)
# ---- the rest of it on the shared sheet
c, b = Mesh(L), Mesh(L)
b.lathe('steel', [(.53, .0), (.53, .058), (.675, .058)], 14); b.lathe('steel', [(.64, .058), (.645, .092), (.677, .092)], 20); b.bolts(.644, .076, 10, .007); b.bolts(.700, .165, 12, .008)
for a in (30, 90, 150): b.box('cast', .74, .185, a, (.022, .05, .13), .006)                                                                                 # ribs on the gear case
for s in (1, -1): b.cyl('cast', .76, *sq(s*.13, -.40), .042, .13, 'along', 12); b.cyl('black', .685, *sq(s*.13, -.40), .030, .03, 'along', 10)               # pump and compressor under the nose
b.pipe('iron', at((.86, 0, 0), (2.20, 0, 0)), .036, 14, 1); b.pipe('black', at((2.19, 0, 0), (2.202, 0, 0)), .030, 14, 1); b.cyl('iron', 2.08, 0, 0, .055, .16, 'along', 16)     # the cannon's tube between the banks
SU = -.22; sc = off(b, SU)
b.lathe('cast', [(1.94, .16), (1.97, .185), (2.03, .215), (2.10, .218), (2.105, .232), (2.130, .232), (2.135, .212), (2.18, .19), (2.21, .13), (2.24, .12)], 30, at=sc)              # supercharger
for k in range(22): t = 2*math.pi*k/22; b.box('iron', 2.104, *sq(.224*math.cos(t), SU+.224*math.sin(t)), (.013, .013, .014), .002)
b.pipe('iron', at((2.22, 0, SU), (2.31, 0, SU-.02), (2.31, 0, SU-.18)), .092, 14, 3); b.box('cast', 2.31, *sq(0, -.47), (.22, .13, .15), .02); b.box('dark', 2.31, *sq(0, -.537), (.18, .012, .11), .003)       # intake elbow opening downwards
CARB = [(e.cyl[i]+e.cyl[i+1])/2 for i in (0, 2, 4)]
for s in (1, -1):
    b.pipe('iron', at((2.04, s*.13, -.36), (2.03, s*.27, -.31), (1.90, s*.300, -.155), (.98, s*.295, -.140)), .046, 12, 4); b.cyl('iron', .975, *sq(s*.295, -.140), .050, .03, 'along', 12)                      # air from the supercharger along each side
    for x in CARB:                                       # three carburettors a side, each feeding two cylinders
        b.box('cast', x, *sq(s*.300, -.045), (.085, .095, .115), .012); b.cyl('brass', x+.03, *sq(s*.335, -.035), .020, .035, 'along', 8); b.box('steel', x, *sq(s*.300, -.098), (.10, .012, .12), .003)
        for d in (-1, 1): b.pipe('iron', at((x+d*.02, s*.285, .0), (x+d*.055, s*.275, .035), (x+d*.085, s*.245, .062)), .026, 9, 2)
        b.pipe('copper', at((x+.02, s*.345, -.055), (x+.04, s*.355, -.10), (x+.08, s*.352, -.185)), .006, 5, 2)
    b.pipe('copper', at((1.02, s*.352, -.190), (1.95, s*.352, -.190)), .008, 6, 1)                                                                          # fuel rail
    p = e.bp(s, 0, .50); b.cyl('steel', 1.935, *sq(*p), .062, .07, 'along', 14); b.cyl('black', 1.995, *sq(*p), .056, .07, 'along', 14)                     # camshaft drive with the ignition distributor
    for k in range(6): t = math.pi*k/3; q = (p[0]+.036*math.cos(t), p[1]+.036*math.sin(t)); b.pipe('black', at((2.02, *q), (2.06, *q), (2.07, q[0]*.93, q[1]-.05), (1.95, *e.bp(s, e.skirt+.03, .42))), .005, 4, 2)
    b.cyl('steel', .845, *sq(*p), .040, .04, 'along', 12)
    b.pipe('red', at((2.05, s*.10, -.42), (1.95, s*.215, -.36), (1.89, s*.232, -.15), (1.87, s*.225, -.02)), .020, 8, 3)                                     # coolant in at the back
    b.pipe('iron', at((.84, *e.bp(s, -.02, .43)), (.79, *e.bp(s, -.02, .43)), (.77, s*.10, .235), (.84, s*.03, .235)), .020, 8, 3)                           # coolant out at the front
    b.pipe('iron', at((.98, s*.055, .055), (1.86, s*.055, .055)), .010, 6, 1)
    for x in e.cyl[::2]: b.pipe('iron', at((x, s*.055, .055), (x, s*.115, .105)), .007, 5, 1)
b.pipe('iron', at((.84, 0, .235), (1.02, 0, .235), (1.06, 0, .16), (1.86, 0, .13)), .022, 8, 3); b.cyl('steel', .84, *sq(0, .235), .045, .07, 'along', 14)
b.cyl('black', 1.72, *sq(0, .105), .062, .24, 'along', 16)              # generator in the V
b.cyl('steel', 1.86, *sq(0, .105), .050, .05, 'along', 14); b.cyl('cast', 2.03, *sq(0, -.45), .070, .11, 'along', 14); b.cyl('iron', 2.03, *sq(0, -.53), .030, .06, 'out', 10)                                      # coolant pump
b.cyl('brass', 2.24, *sq(.16, -.42), .030, .09, 'out', 10); e.leads(b)
# engine mount
for s in (1, -1):
    b.pipe('iron', at((L-.04, s*.36, -.27), (2.10, s*.325, -.285), (1.80, s*.262, -.285), (1.02, s*.255, -.285)), .022, 8, 2)
    b.pipe('iron', at((L-.04, s*.32, -.58), (1.78, s*.262, -.30)), .019, 8, 1); b.pipe('iron', at((L-.04, s*.36, -.27), (2.12, s*.29, -.44)), .014, 6, 1)
    for x in (1.10, 1.78): b.box('iron', x, *sq(s*.245, -.275), (.06, .07, .09), .01)
    for u, w_ in ((-.27, .36), (-.58, .32)): b.box('iron', L-.025, *sq(s*w_, u), (.09, .09, .05), .008)
    b.pipe('iron', at((L-.06, s*.36, -.27), (L-.06, s*.32, -.58)), .014, 6, 1)
b.pipe('iron', at((L-.06, .32, -.58), (L-.06, -.32, -.58)), .014, 6, 1)
c.lathe('dark', [(.527, .28), (.5275, 0)], 24)           # always there, hidden behind the spinner

# ---- cowl
SL = .11                                                 # height of the exhaust slot
def paintskin(w, X, sec, v, n=48):                       # wraps the paint sheet once around
    for (x0, v0), (x1, v1) in zip(zip(X, v), zip(X[1:], v[1:])):
        A, B = sec(x0), sec(x1); a, z = w.bv('paint', v0), w.bv('paint', v1)
        for j in range(n):
            k = (j+1) % n; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [(.25+j/n, a), (.25+j/n, z), (.25+(j+1)/n, z), (.25+(j+1)/n, a)])
FRONT = [p[0] for p in ST[:-1]]
def front(w):
    paintskin(w, FRONT, ring, [(x-.525)/(L-.525) for x in FRONT]); cap(w, .5255, ring(.525), flat('iron'))
    X = [.855, .87, .90]+[.90+1.12*i/7 for i in range(1, 8)]+[2.05, 2.065]; H = [.35, .75, 1]+[1]*7+[.75, .35]
    for s in (1, -1):                                    # dark slot with a raised rim, stubs come out of it
        skin(w, [(x, [(s*side(x, SL+z*h), SL+z*h) for z in (-.044, 0, .044)]) for x, h in zip(X, H)], flat('black'))
        for z in (.047, -.047): w.pipe('iron', at(*[(x, s*side(x, SL+z*h, .002), SL+z*h) for x, h in zip(X, H)]), .006, 4, 1)
    X = [.70, .72, .76, .90, 1.05, 1.17, 1.20]; H = [.3, .8, 1, 1, 1, .8, .3]; S = .215                                                                     # groove of the machine gun, left side only, its blast tube in it
    skin(w, [(x, [(S+z*h, height(x, S+z*h)) for z in (-.032, 0, .032)]) for x, h in zip(X, H)], flat('black'))
    for z in (-.034, .034): w.pipe('iron', at(*[(x, S+z*h, height(x, S+z*h, .001)) for x, h in zip(X, H)]), .005, 4, 1)
    w.pipe('iron', at((.86, S, height(.86, S, -.004)), (1.19, S, height(1.19, S, -.004))), .016, 8, 1); w.cyl('black', .858, *sq(S, height(.86, S, -.004)), .010, .006, 'along', 8)
    n, m = 8, 8; bx = lambda i: 1.56+.46*(i/n); bw = lambda i: .055*(math.sin(math.pi*(i/n)**.6))**.8 if 0 < i < n else 0                                  # teardrop over the gun's breech
    skin(w, [(bx(i), [(S+bw(i)*q, height(bx(i), S+bw(i)*q, -.004)+.034*(bw(i)/.055)*(1-q*q)) for q in (-1+2*j/m for j in range(m+1))]) for i in range(n+1)], main('paint', .5, .7, .1))
    # oil cooler under the nose
    I = [(.905, .185, .665), (.92, .200, .690), (.98, .212, .708), (1.15, .220, .722), (1.40, .220, .730), (1.55, .210, .730), (1.68, .195, .722)]
    P = lambda a, z, t=-.36: [(a, t), (a, -(z-.075)), (a-.022, -(z-.022)), (a-.075, -z), (-a+.075, -z), (-a+.022, -(z-.022)), (-a, -(z-.075)), (-a, t)]
    skin(w, [(x, P(a, z)) for x, a, z in I], main('paint', .55, .95, .4))
    cap(w, .905, P(.185, .665, -.46)[::-1], main('paint', .60, .64, .1)); cap(w, .9035, P(.170, .650, -.505)[::-1], (.4, .6, Mesh.bv('dark', .3), Mesh.bv('dark', .7)))
    cap(w, 1.68, P(.195, .722, -.60), flat('black'), False)
w = Mesh(L); front(w); ZE, RE = -.125, .625               # centre and radius of the flat end: a 1.25 m circle
def flare(x):
    t = max(0, (x-X0)/(L-X0)); t = .55*t**1.6+.45*ease(t); W, T, B, m, nu, nl = shape(X0); return egg(lerp(W, RE, t), lerp(T, ZE+RE, t), lerp(B, RE-ZE, t), lerp(m, ZE, t), lerp(nu, 2, t), lerp(nl, 2, t))
X = [X0, 2.17, 2.24, 2.31, 2.38, 2.44, L]; paintskin(w, X, flare, [(x-.525)/(L-.525) for x in X]); cap(w, L, flare(L), (.2, .5, w.bv('steel', .1), w.bv('steel', .9)), False)

# ---- nacelles: the same front with a long tail, to hang on a wing
def nacelle(lift):
    """lift = height of the tail tip: .27 keeps the top nearly straight and sweeps the belly up, -.13 is straight."""
    n = Mesh(L); front(n)
    def sec(x):
        t = max(0, (x-X0)/(TAIL-X0)); W, T, B, m, nu, nl = shape(X0); h = math.sqrt(max(0, 1-t**2.2))*(1-.10*t); k, H = (T-B)/2, (T+B)/2; z = lerp(k, lift, ease(t)*.35+.65*t**1.5); q = min(1, 1.5*t)
        return egg(W*h, z+H*h, H*h-z, z+(m-k)*h, lerp(nu, 2, q), lerp(nl, 2, q))
    X = [X0, 2.42, 2.74, 3.04, 3.28]; paintskin(n, X, sec, [i/4 for i in range(5)]); X = [3.28, 3.54, 3.76, 3.94, 4.08, 4.17, 4.23, TAIL-.0001]; paintskin(n, X, sec, [.72+.25*i/7 for i in range(8)])
    return n, sec
n, ring1 = nacelle(.27); z, ring0 = nacelle(-.135)

# ---- propeller: hollow spinner, a cannon muzzle can sit just behind the hole
h = Mesh(L); BORE = .040
h.lathe('paint', [(.004, BORE+.005), (0, BORE+.010), (.006, .060), (.04, .092), (.10, .138), (.17, .182), (.24, .219), (.31, .252), (.38, .279), (.45, .297), (.515, .305)], 36, v=(.05, .28))
h.lathe('steel', [(.02, BORE), (.004, BORE+.005)], 18); h.lathe('dark', [(.34, 0), (.34, BORE-.004), (.02, BORE)], 18); h.lathe('steel', [(.515, .305), (.521, .296), (.523, .05)], 36)
for k in range(3): h.cyl('dark', XP, .262, 90+120*k, .088, .040, 'out', 16); h.cyl('steel', XP, .275, 90+120*k, .066, .05, 'out', 14)
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(.75*RP*math.tan(math.radians(27))/r))
blades(p, XP, RP, 3, [(r, ch, t, min(60, pitch(r))) for r, ch, t in ((.24, .110, .100), (.36, .128, .082), (.50, .168, .060), (.68, .220, .044), (.88, .250, .032), (1.08, .243, .023), (1.25, .212, .017), (1.38, .162, .012), (1.46, .098, .009), (RP, .030, .006))], tex=(.501, .999, 513, 577, 62))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 249.856))

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
O['Cylinders'] = y.obj('Cylinders', mymat, root)         # always shown: the stubs belong to every look, the cowl hides the rest
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
O['Hub'] = h.obj('Hub', mat, spin); O['Blades'] = p.obj('Blades', mymat, spin); O['Blur'] = q.obj('Blur', blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# what is always shown must fit inside the cowl, except the stubs
out = {}
for v in y.v:
    x = L/2-v.z; W, T, B, m, nu, nl = shape(x); k = nu if v.y > m else nl; f = (abs(v.x)/W)**k+(abs(v.y-m)/((T-m) if v.y > m else (B+m)))**k
    if f > .97: out[(round(x, 1), round(v.x, 2), round(v.y, 2))] = round(f, 2)
print('sticks out', len(out), {k: f for k, f in out.items() if not (.02 < k[2] < .14)})
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
R = lambda f, *X, n=16: [pt(c, x, *p) for x in X for p in f(x)[::48//n]]
hull(O['Core'], 'CoreHull1', [(.0, .05), (.10, .138), (.24, .219), (.38, .279), (.525, .305)], L, 14)
hull(O['Bare'], 'BareHull1', [pt(c, x, *p) for x, w_, t, d in G[1:] for p in egg(w_, t, d, 0, 2, 2.3, 16)], L)
top = [e.bp(s, *a) for s in (1, -1) for a in ((.095, .505), (.091, .562), (.058, .582), (-.058, .582))]+[(s*.355, -.06) for s in (1, -1)]+[(s*.35, -.19) for s in (1, -1)]
hull(O['Bare'], 'BareHull2', [pt(c, x, *a) for x in (.86, 1.95) for a in top]+[pt(c, x, s*a, u) for x, a, u in ((.90, .13, -.45), (1.45, .06, -.57), (1.90, .06, -.57)) for s in (1, -1)], L)
hull(O['Bare'], 'BareHull3', [pt(c, x, s*a, u) for x, a, u in ((1.95, .30, .22), (2.05, .30, .20), (L, .36, -.23), (L, .32, -.62), (1.95, .30, -.32), (1.95, .06, -.56)) for s in (1, -1)], L)
for o, k, g in (('Cowl', 'CowlHull', flare), ('AltCowl', 'AltHull', ring1), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', R(ring, .525, .70, .95, 1.50, X0), L)
    if o == 'Cowl': hull(O[o], k+'2', R(g, X0, 2.24, 2.38, L), L)
    else: hull(O[o], k+'2', R(g, X0, 2.74, 3.28), L)
    if o != 'Cowl': hull(O[o], k+'3', R(g, 3.28, 3.76, 4.08, 4.23, TAIL-.0001), L)
for s in (1, -1): empty('exhaustTransform', (s*.52, .07, L/2-1.97), 180, root)
f = sys.argv[1]+'/vk105.mu'; finish(root, L, f, XP); animate(f, 'vk105')
