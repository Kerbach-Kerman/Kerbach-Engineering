"""Clerget 9B rotary with the Sopwith Camel's two-blade wooden propeller. Usage: python clerget9b.py OUTDIR
Needs kerbach_clerget.png (clerget_sheet.py) next to the shared sheet. x = 0 is the front of the propeller hub.
Engine 1.02 m across and 1.10 m long, propeller 2.56 m across with 2.40 m pitch. x = 1.10 is the firewall, where it bolts to the aircraft.
A rotary: crankcase and cylinders turn with the propeller round a fixed crankshaft, so they all hang under PropSpin.
Objects that swap for a blur as the throttle opens: Blades for Blur (propkit), Cylinders and CylParts for CylBlur (spin_engine() below)."""
import sys
from propkit import *
L, XP, RP = 1.10, .10, 1.28; XC = .475                    # XC: the ring of cylinders
root, mat = start('clerget9b')
def own(name, shader): m = radial_mat(name, shader); m.mumatprop.texture.properties[0].tex = 'kerbach_clerget'; return m
cylmat = own('kerbach_clerget', 'KSP/Specular'); blurmat = own('kerbach_clerget_blur', 'KSP/Alpha/Translucent')
CYL = [90+40*k for k in range(9)]

# ---- turning: cylinders with painted fins
y = Mesh(L)
for a in CYL:
    ribbed(y, XC, a, [(.195, .060), (.232, .064), (.236, .078)], (0, 14), 14); ribbed(y, XC, a, [(.236, .080), (.435, .080)], (0, 128), 14)
    ribbed(y, XC, a, [(.435, .080), (.437, .085), (.474, .085), (.486, .060), (.488, 0)], (128, 256), 14)
# ---- turning with them: push rods in front, bronze rockers, valves, plugs, intake pipes behind
k = Mesh(L); deg = lambda s, r: math.degrees(s/r)
for a in CYL:
    for o in (-1, 1):
        k.pipe('iron', [(.362, .195, a+o*deg(.026, .195)), (.372, .503, a+o*deg(.036, .503))], .0065, 5, 1)
        k.box('copper', .425, .506, a+o*deg(.036, .506), (.017, .020, .125), .005); k.cyl('copper', .372, .503, a+o*deg(.036, .503), .013, .022, 'out', 6)
        k.cyl('steel', .478, .492, a+o*deg(.036, .492), .015, .024, 'out', 8); k.cyl('steel', .425, .492, a+o*deg(.036, .492), .010, .026, 'out', 6)
        k.cyl('brass', XC+o*.022, .452, a+deg(.098, .452), .0085, .036, 'around', 6)
    k.pipe('iron', [(.588, .185, a), (.592, .26, a), (.592, .43, a), (.545, .474, a)], .021, 7, 2)
    k.pipe('brass', [(.606, .150, a+8), (.590, .250, a+15), (XC+.022, .452, a+deg(.114, .452))], .003, 4, 1)      # ignition wire
# ---- turning: crankcase, nose and propeller hub. Round, so it stays as it is at speed.
h = Mesh(L)
h.lathe('steel', [(.012, 0), (.012, .030), (.004, .034), (.004, .050), (.020, .052), (.020, .094), (.032, .096)], 24)
h.bolts(.020, .073, 8, .011, h=.014)
for i in range(8): h.cyl('dark', .0195, .074, 22.5+45*i, .009, .002, 'along', 8)
h.lathe('steel', [(.168, .096), (.180, .096), (.182, .060), (.235, .062), (.250, .080)], 24)
h.lathe('alu', [(.250, .080), (.262, .118), (.285, .140), (.335, .165), (.366, .205), (.380, .212)], 36)
h.lathe('steel', [(.380, .212), (.380, .222), (.396, .222), (.398, .208), (.552, .208), (.554, .222), (.572, .222), (.576, .205), (.600, .190), (.604, .165), (.622, .165), (.624, .052)], 36)
h.bolts(.380, .214, 27, .0075); h.bolts(.258, .098, 12, .0075)
for a in CYL:
    for o in (-1, 1): h.cyl('steel', .350, .190, a+o*deg(.026, .195), .012, .035, 'out', 8)                       # tappet guides
    h.cyl('brass', .6235, .145, a+8, .007, .006, 'along', 6)                                                     # ignition contacts
# ---- the wooden boss between the hub plates
w0 = Mesh(L); W = lambda q: rv(256+128*q)
for (x0, r0), (x1, r1), v0, v1 in (((.032, .096), (.036, .104), .5, .55), ((.036, .104), (.164, .104), .1, .9), ((.164, .104), (.168, .096), .45, .5)):
    for j in range(24):
        q0, q1 = 360*j/24, 360*(j+1)/24; f = lambda t: .16*abs((t/12) % 2-1)
        w0.quad([w0.p(x0, r0, q0), w0.p(x1, r1, q0), w0.p(x1, r1, q1), w0.p(x0, r0, q1)], [(f(j), W(v0)), (f(j), W(v1)), (f(j+1), W(v1)), (f(j+1), W(v0))])
p = Mesh(L); pitch = lambda r: math.degrees(math.atan(2.40/(2*math.pi*r)))
blades(p, XP, RP, 2, [(r, c, t, w or pitch(r)) for r, c, t, w in ((.04, .150, .122, 12), (.13, .128, .112, 28), (.22, .138, .088, 44), (.32, .160, .066, 0), (.45, .192, .048, 0),
    (.62, .222, .034, 0), (.80, .232, .026, 0), (.96, .214, .020, 0), (1.10, .172, .015, 0), (1.20, .124, .011, 0), (1.26, .078, .008, 0), (RP, .030, .005, 0))], tex=(.001, .999, 261, 389, 118))
q = Mesh(L); disc(q, XP, RP, tex=(256, 768, 250))
# ---- the cylinders as a blur: front and back disc and the rim between them
z = Mesh(L); RB = .520; cu, cv, cr = 704/R_SIZE, rv(704), 188/R_SIZE; seg = 40; pol = lambda r, a: (cu+cr*r/RB*math.cos(math.radians(a)), cv-cr*r/RB*math.sin(math.radians(a)))
def sheet(P, T):
    z.quad(P, T); z.quad(P[::-1], T[::-1])
for j in range(seg):
    a0, a1 = 360*j/seg, 360*(j+1)/seg
    for x in (.590, .385): sheet([z.p(x, r, a) for r, a in ((.200, a0), (RB, a0), (RB, a1), (.200, a1))], [pol(r, a) for r, a in ((.200, a0), (RB, a0), (RB, a1), (.200, a1))])
    sheet([z.p(x, .508, a) for x, a in ((.385, a0), (.590, a0), (.590, a1), (.385, a1))], [pol(r, a) for r, a in ((.42, a0), (.47, a0), (.47, a1), (.42, a1))])

# ---- fixed: crankshaft, distributor, magnetos, oil pump, carburettor
c = Mesh(L)
c.lathe('steel', [(.600, .046), (.800, .046), (.802, .060), (.880, .060), (.882, .042), (.960, .042)], 18)
c.lathe('alu', [(.640, .046), (.642, .145), (.690, .145), (.700, .120), (.704, .046)], 28)
for a in (50, 130): c.cyl('black', .760, .115, a, .042, .11, 'along', 12); c.cyl('brass', .700, .115, a, .020, .02, 'along', 8); c.pipe('black', [(.815, .115, a), (.84, .13, a), (.70, .165, a+8), (.672, .147, a+8)], .005, 5, 1)
c.cyl('brass', .765, .110, 270, .036, .12, 'along', 10); c.pipe('copper', [(.82, .11, 270), (.86, .12, 270), (.97, .15, 262), (1.08, .15, 258)], .009, 5, 2); c.pipe('copper', [(.765, .145, 270), (.78, .17, 285), (.90, .13, 300), (.94, .045, 300)], .008, 5, 2)
c.cyl('brass', .995, 0, 90, .058, .075, 'along', 16); c.box('cast', 1.04, .0, 90, (.13, .10, .06), .012)          # block-tube carburettor on the end of the hollow shaft
for s in (0, 180): c.pipe('iron', [(1.04, .05, s), (1.04, .17, s), (1.04, .30, s)], .034, 8, 1); c.cyl('dark', 1.04, .301, s, .028, .004, 'out', 10)
c.pipe('copper', [(1.04, .05, 90), (1.05, .10, 90), (1.09, .13, 80)], .007, 5, 2)

# ---- shown without the cowl: the engine mount
b = Mesh(L)
b.lathe('cast', [(.800, .060), (.800, .110), (.815, .112), (.820, .060)], 24); b.bolts(.800, .088, 8, .009)
b.pipe('black', [(.845, .285, a) for a in range(0, 361, 12)], .017, 6, 1)
for i in range(4):
    e = 45+90*i
    b.box('iron', .815, .195, e, (.038, .19, .018), .004); b.cyl('iron', .845, .285, e, .026, .05, 'along', 8)
    for o in (-22, 22): b.pipe('black', [(.845, .285, e+o), (1.075, .40, e)], .014, 6, 1)
    b.box('iron', 1.085, .40, e, (.08, .08, .03), .008)

# ---- shown with the cowl: the Camel's deep round lip, open underneath for exhaust and oil
CUT = (249, 291); XCUT = .60; XE = .745
def front(w):
    prof = [(.290, .338), (.262, .340), (.243, .352), (.236, .372), (.243, .402), (.264, .442), (.298, .482), (.345, .516), (.405, .540), (.480, .553), (XCUT, .557), (.70, .557), (XE, .555)]; seg = 60; n = len(prof)-1
    for i in range(n):
        (x0, r0), (x1, r1) = prof[i], prof[i+1]
        for j in range(seg):
            a0, a1 = 360*j/seg, 360*(j+1)/seg
            if x0 >= XCUT and CUT[0] < (a0+a1)/2 < CUT[1]: continue
            w.quad([w.p(x0, r0, a0), w.p(x1, r1, a0), w.p(x1, r1, a1), w.p(x0, r0, a1)], [(j/seg, w.bv('paint', i/n)), (j/seg, w.bv('paint', (i+1)/n)), ((j+1)/seg, w.bv('paint', (i+1)/n)), ((j+1)/seg, w.bv('paint', i/n))])
    IN = [(XE, .552), (XCUT, .547), (.480, .543), (.405, .530), (.345, .506), (.298, .472), (.264, .434), (.250, .400), (.262, .340)]
    for (x0, r0), (x1, r1) in zip(IN, IN[1:]):               # inside of the cowl, with the same opening
        for j in range(seg):
            a0, a1 = 360*j/seg, 360*(j+1)/seg
            if x1 >= XCUT and CUT[0] < (a0+a1)/2 < CUT[1]: continue
            w.quad([w.p(x0, r0, a0), w.p(x1, r1, a0), w.p(x1, r1, a1), w.p(x0, r0, a1)], [w.sw('iron', *t) for t in ((.3, .3), (.3, .6), (.6, .6), (.6, .3))])
    w.lathe('dark', [(XE-.001, .06), (XE-.001, .556)], 40)                                                              # firewall behind the engine
    a0, a1 = CUT                                                                                                   # rolled edge round the opening underneath
    for e in (a0+3, a1-3): w.pipe('iron', [(XE, .556, e), (XCUT-.004, .557, e)], .006, 5, 1)
    w.pipe('iron', [(XCUT, .557, e) for e in range(a0+3, a1-2, 6)], .006, 5, 1)
    w.lathe('steel', [(.744, .554), (.744, .562), (.760, .562), (.760, .552)], 60)                                # tension band that holds the cowl
    for s in (0, 180): w.box('steel', .752, .562, s, (.05, .016, .022), .004)
    for s in (0, 180): w.cyl('steel', 1.04, .545, s, .042, .03, 'out', 14); w.cyl('dark', 1.04, .561, s, .034, .003, 'out', 14)      # carburettor air
def bolts_out(w, x, r, n):
    for i in range(n): w.cyl('iron', x, r, 360*(i+.5)/n, .006, .006, 'out', 6)
w = Mesh(L); front(w)                                       # standard: flat end that bolts to a fuselage
w.lathe('paint', [(.758, .552), (.90, .552), (1.10, .552)], 40, uo=.3); w.lathe('steel', [(1.10, .552), (1.101, 0)], 40); bolts_out(w, 1.075, .552, 20)

# ---- nacelles: the same front with a long tail, to hang on a wing
TAIL = 2.62
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .25 keeps the top straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n)
    def size(x): t = max(0, (x-1.10)/(TAIL-1.10)); return .552*math.sqrt(max(0, 1-t**2.3))*(1-.12*t), lift*t**1.6
    def ring(x, m=40): r, l = size(x); return [V((r*math.cos(2*math.pi*j/m), l+r*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                l = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][l], R[i][l]]; T = [(.3+j/40, v0), (.3+j/40, v1), (.3+(j+1)/40, v1), (.3+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([.758, .93, 1.10, 1.28, 1.48, 1.68, 1.86, 2.03, 2.17], (0, 1)); skin([2.17, 2.30, 2.42, 2.51, 2.57, 2.60, TAIL], (.72, .97)); bolts_out(n, 1.075, .552, 20)
    return n, ring
n, ring = nacelle(.25); s, ring0 = nacelle(0)

O = {}
for m, name in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (s, 'StraightCowl')): O[name] = m.obj(name, mat, root)
hold = empty('PropAnim', parent=root); spin = empty('PropSpin', parent=hold)
for m, name, t in ((h, 'Hub', mat), (w0, 'Boss', cylmat), (p, 'Blades', cylmat), (q, 'Blur', blurmat), (y, 'Cylinders', cylmat), (k, 'CylParts', mat), (z, 'CylBlur', blurmat)): O[name] = m.obj(name, t, spin)
for name, o in O.items(): print(name, len(o.data.polygons), 'tris')
# attachment surfaces, all fixed. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(.0, .05), (.02, .096), (.18, .096), (.26, .118), (.37, .205)], L, 16)
hull(O['Bare'], 'BareHull1', [(.365, .50), (.60, .50)], L); hull(O['Bare'], 'BareHull2', [(.60, .20), (.845, .30), (1.10, .42)], L)
FR = [(.236, .372), (.264, .442), (.345, .516), (.480, .553), (.758, .557)]
hull(O['Cowl'], 'CowlHull1', FR, L); hull(O['Cowl'], 'CowlHull2', [(.758, .552), (1.10, .552)], L)
for o, name, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], name+'1', FR, L)
    hull(O[o], name+'2', [v for x in (.758, 1.101, 1.48, 1.86) for v in g(x, 18)], L); hull(O[o], name+'3', [v for x in (1.86, 2.17, 2.42, 2.57, TAIL) for v in g(x, 18)], L)
empty('exhaustTransform', (0, -.50, L/2-.66), 180, root)

def spin_engine(path, name, swap=(.05, .08)):
    """Add the cylinders to the clip in which the blades swap for their blur."""
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); s0, s1 = swap
    clip = next(c for c in hold.animation.clips if c.name == name+'Swap')
    for o, v0, v1 in (('Cylinders', 1, .001), ('CylParts', 1, .001), ('CylBlur', .001, 1)):
        clip.curves += [curve('PropSpin/'+o, 'm_LocalScale.'+a, [(0, v0, 0), (s0, v0, 0), (s1, v1, 0), (1, v1, 0)]) for a in 'xyz']
    next(o for o in hold.children[0].children if o.transform.name == 'CylBlur').transform.localScale = (.001,)*3
    mu.write(path)
f = sys.argv[1]+'/clerget9b.mu'; finish(root, L, f, XP)
animate(f, 'clerget9b'); spin_engine(f, 'clerget9b')
