"""Kuznetsov NK-12MV with the Tu-95's AV-60 propellers: two of four blades, turning opposite ways. Usage: python nk12.py OUTDIR
Needs kerbach_nk12.png (nk12_sheet.py) next to the shared sheet. x = 0 is the tip of the spinner.
Engine about 6 m long and 1.15 m across, propellers 5.60 m. x = 6.60 is the flat end. Looks are the same as the R-1830's."""
import sys
from propkit import *
L, X1, X2, RP = 6.60, .92, 1.50, 2.80                    # front and rear propeller
root, mat = start('nk12'); bladem = radial_mat('kerbach_nk12', 'KSP/Specular', 'kerbach_nk12'); blurmat = radial_mat('kerbach_nk12_blur', 'KSP/Alpha/Translucent', 'kerbach_nk12')
def panels(m, prof, seg=40, step=1.2, uo=0.):
    """Painted skin of a long body: the panel picture starts again about every step metres, so that it is not stretched."""
    P = [prof[0]]
    for a, b in zip(prof, prof[1:]):
        n = max(1, math.ceil((b[0]-a[0])/step-1e-6)); P += [(a[0]+(b[0]-a[0])*i/n, a[1]+(b[1]-a[1])*i/n) for i in range(1, n+1)]
    s = 0; k = 0
    for i in range(1, len(P)):
        if i == len(P)-1 or P[i][0]-P[s][0] >= step*.8: m.lathe('paint', P[s:i+1], seg, uo=uo+.37*k); s = i; k += 1

# ---- always shown: the round fairing behind the propellers and the intake with its struts
c = Mesh(L)
c.lathe('cast', [(1.79, .30), (1.79, .445), (2.20, .455), (2.66, .455), (3.02, .400)], 32)
c.lathe('dark', [(3.00, .575), (3.00, .30)], 32)                                                        # darkness where the compressor starts
for k in range(6):                                                                                    # struts carrying the gearbox
    f = c.frame(2.84, 0, 90+60*k); S = [(.020, .16), (.034, .05), (.030, -.08), (.010, -.16)]
    ring = [(sx*w, z) for sx, q in ((1, S), (-1, S[::-1])) for w, z in q]; m = len(ring)
    for j in range(m):
        (u0, z0), (u1, z1) = ring[j], ring[(j+1) % m]
        c.quad([f@V((u0, .40, z0)), f@V((u0, .575, z0)), f@V((u1, .575, z1)), f@V((u1, .40, z1))][::-1], [(z0+.5, c.bv('cast', .1)), (z0+.5, c.bv('cast', .5)), (z1+.5, c.bv('cast', .5)), (z1+.5, c.bv('cast', .1))][::-1])
c.bolts(1.788, .36, 18, .012)

# ---- shown without the cowl
b = Mesh(L)
b.lathe('dark', [(3.00, .560), (2.62, .562)], 40); b.lathe('cast', [(2.62, .562), (2.60, .568), (2.60, .592), (2.65, .592), (2.66, .575), (2.98, .575), (2.99, .600), (3.04, .600), (3.05, .570), (3.26, .545)], 40)
b.bolts(2.599, .580, 36, .010); b.bolts(2.988, .588, 36, .010)
R = lambda x: .500-.075*(x-3.26)/1.24                                                                     # compressor case, 14 stages
prof = [(3.26, .545), (3.27, .52), (3.30, R(3.30))]
for k in range(14):
    x = 3.32+k*.084; prof += [(x, R(x)), (x+.004, R(x)+.012), (x+.022, R(x)+.012), (x+.026, R(x))]
b.lathe('alu', prof+[(4.50, .425), (4.51, .465), (4.55, .465)], 32)
b.lathe('steel', [(4.55, .465), (4.56, .450), (4.72, .478), (5.10, .478), (5.12, .455), (5.14, .500), (5.19, .500)], 32)      # combustion chamber
tb = [(5.19, .500), (5.20, .480)]
for k in range(5): x = 5.22+k*.142; r = .480+.011*k; tb += [(x, r), (x+.012, r+.024), (x+.045, r+.024), (x+.057, r), (x+.142, r+.011)]      # five turbine stages
b.lathe('heat', tb+[(5.95, .54), (5.96, .565), (6.00, .565), (6.01, .535), (6.30, .520), (6.60, .505)], 40)
b.lathe('dark', [(6.60, .490), (6.10, .505), (6.02, .20)], 32); b.lathe('heat', [(6.60, .505), (6.602, .4975), (6.60, .490)], 40); b.lathe('heat', [(6.02, .27), (6.12, .25), (6.32, .15), (6.44, 0)], 20)
for x, r, n in ((4.508, .452, 30), (5.138, .488, 30), (5.958, .552, 36)): b.bolts(x, r, n, .009)
for k in range(12):                                                                                   # burners and their fuel pipes
    a = 15+30*k; b.cyl('brass', 4.66, .475, a, .026, .07, 'out', 8); b.pipe('copper', [(4.66, .515, a), (4.60, .525, a), (4.545, .505, a)], .009, 5, 2)
b.pipe('copper', [(4.545, .505, a) for a in range(0, 361, 15)], .012, 5, 1)
b.cyl('iron', 4.90, .475, 60, .035, .10, 'out', 10); b.cyl('iron', 4.90, .475, 120, .035, .10, 'out', 10)                                       # igniters
# turbine starter lying on top, with its own exhaust; generators and pumps round the intake case
b.cyl('steel', 3.62, .700, 90, .150, .62, 'along', 20); b.cyl('iron', 3.27, .700, 90, .115, .12, 'along', 18); b.cyl('dark', 3.206, .700, 90, .085, .012, 'along', 16)
b.cyl('heat', 3.97, .700, 90, .125, .12, 'along', 18); b.pipe('iron', [(4.00, .700, 90), (4.14, .72, 88), (4.22, .72, 72)], .072, 10, 3); b.cyl('dark', 4.215, .725, 71, .058, .012, 'around', 10)
for x in (3.42, 3.82): b.lathe('steel', [(-.02, .1), (-.02, .163), (.02, .163), (.02, .1)], 18, at=b.frame(x, .700, 90)); b.box('iron', x, .555, 90, (.16, .12, .05), .01)
for a, sw, r, l in ((38, 'black', .085, .34), (142, 'black', .085, .34), (12, 'steel', .070, .26), (168, 'steel', .070, .26)): b.cyl(sw, 3.24+l/2, .62, a, r, l, 'along', 14); b.box('cast', 3.19, .60, a, (.15, .12, .12), .02)
b.box('cast', 3.22, .640, 270, (.42, .20, .34), .035); b.box('cast', 3.62, .610, 270, (.30, .20, .40), .03)                                          # pump and oil box underneath
for o in (-14, 0, 14): b.cyl('iron', 3.02, .650, 270+o, .045, .10, 'along', 10)
b.cyl('red', 3.90, .60, 262, .050, .22, 'along', 12); b.cyl('blue', 3.90, .60, 280, .050, .22, 'along', 12)
for a in (212, 328): b.cyl('steel', 3.80, .555, a, .080, .55, 'along', 14); b.pipe('iron', [(4.05, .555, a), (4.25, .56, a), (4.45, .51, a), (4.52, .47, a)], .030, 7, 3)  # air bleed valves
for k, (a, sw) in enumerate(((25, 'copper'), (55, 'black'), (125, 'black'), (155, 'copper'), (190, 'iron'), (235, 'copper'), (305, 'copper'), (350, 'iron'))):
    b.pipe(sw, [(3.10, .59, a), (3.35, .56, a+4), (3.90, .52, a+4), (4.42, .49, a-3), (4.60, .463, a-3)], .012+.003*(k % 3), 6, 2)
for k, a in enumerate((70, 110, 200, 340)): b.pipe('black', [(4.60, .465, a), (4.70, .51, a), (5.05, .52, a), (5.17, .53, a+6), (5.38, .50, a+6)], .010, 5, 2)
for a in (0, 180): b.box('iron', 3.12, .610, a, (.16, .09, .16), .015); b.cyl('iron', 3.12, .665, a, .045, .07, 'out', 12)                               # engine mounts
for a in (45, 135): b.box('iron', 5.98, .575, a, (.10, .05, .07), .008)

# ---- shown with the cowl: long round nacelle, oil cooler under the belly, one exhaust low on each side
RC = .75; EX = (218, 322); EXX = 6.22
def front(w, end):
    """Everything of the cowl as far back as x = end."""
    w.lathe('dark', [(3.00, .575), (2.40, .585), (1.94, .600)], 40); w.lathe('steel', [(1.94, .600), (1.86, .606), (1.815, .620), (1.80, .636), (1.812, .652), (1.86, .668)], 40)       # bare metal lip
    panels(w, [(1.86, .668), (2.05, .696), (2.35, .723), (2.75, .742), (3.15, RC), (end, RC)])
    # oil cooler: scoop, duct and outlet flap
    n = 12; ST = [(3.02, .02, .72, .74), (3.02, .26, .71, .93), (3.10, .29, .70, .955), (3.45, .31, .70, .965), (4.00, .30, .70, .955), (4.45, .26, .70, .91), (4.70, .23, .70, .86)]
    def sec(x, hw, r0, r1): return [V((hw*math.copysign(abs(math.cos(t))**.55, math.cos(t)), -r0-(r1-r0)*abs(math.sin(t))**.55, L/2-x)) for t in (math.pi*j/n for j in range(n+1))]
    Q = [sec(*q) for q in ST[1:]]
    for i in range(len(Q)-1):
        v0, v1 = i/(len(Q)-1), (i+1)/(len(Q)-1)
        for j in range(n): w.quad([Q[i][j], Q[i][j+1], Q[i+1][j+1], Q[i+1][j]], [(.1+.02*j, w.bv('paint', v0)), (.12+.02*j, w.bv('paint', v0)), (.12+.02*j, w.bv('paint', v1)), (.1+.02*j, w.bv('paint', v1))])
    w.box('dark', 3.018, .840, 270, (.40, .150, .014), .004); w.box('steel', 3.035, .835, 270, (.50, .215, .034), .012); e = Q[-1]; [w.quad([e[0], e[j], e[j+1]], [w.sw('black', *q) for q in ((.4, .4), (.6, .4), (.5, .6))]) for j in range(1, n)]
    for a in (22, 158):                                                                               # louvres on both sides
        for k in range(4): w.box('dark', 3.50+k*.085, RC+.001, a, (.19, .012, .045), .003)
    for a in (62, 118): w.box('dark', 4.95, RC+.001, a, (.16, .012, .12), .003)
    w.cyl('dark', 4.05, .755, 72, .070, .016, 'out', 12)                                                  # exhaust of the starter
    for a in (8, 172): w.cyl('steel', 2.95, .752, a, .030, .012, 'out', 8)
    for e in EX:                                                                                      # the jet pipe splits in two
        w.pipe('iron', [(5.10, .52, e), (5.55, .62, e), (5.95, .74, e), (EXX, .765, e)], .185, 16, 4); w.cyl('dark', EXX-.004, .765, e, .168, .012, 'along', 16)
        w.lathe('heat', [(-.03, .185), (-.03, .196), (.012, .196), (.012, .166)], 16, at=w.frame(EXX, .765, e))
w = Mesh(L); front(w, L); w.lathe('steel', [(L, RC), (L+.001, 0)], 40)                                   # standard: flat end that bolts to a fuselage

TAIL = 9.60
def nacelle(lift):
    """lift = how far the tail tip sits above the centre line: .36 keeps the top nearly straight and sweeps the belly up, 0 is straight."""
    n = Mesh(L); front(n, 6.30); X0 = 6.30
    def size(x): t = max(0, (x-X0)/(TAIL-X0)); return RC*math.sqrt(max(0, 1-t**2.1))*(1-.10*t), lift*t**1.6
    def ring(x, m=40): h, l = size(x); return [V((h*math.cos(2*math.pi*j/m), l+h*math.sin(2*math.pi*j/m), L/2-x)) for j in range(m)]
    def skin(X, v, uo):
        R = [ring(x) for x in X]
        for i in range(len(X)-1):
            v0, v1 = (n.bv('paint', v[0]+(v[1]-v[0])*(x-X[0])/(X[-1]-X[0])) for x in X[i:i+2])
            for j in range(40):
                k = (j+1) % 40; P = [R[i][j], R[i+1][j], R[i+1][k], R[i][k]]; T = [(uo+j/40, v0), (uo+j/40, v1), (uo+(j+1)/40, v1), (uo+(j+1)/40, v0)]
                if X[i+1] == TAIL: P.pop(2); T.pop(2)
                n.quad(P, T)
    skin([6.30, 6.70, 7.05, 7.40], (0, 1), .3); skin([7.40, 7.75, 8.08, 8.40], (0, 1), .6); skin([8.40, 8.68, 8.94, 9.16, 9.34, 9.47, 9.56, TAIL], (.05, .97), .9)
    return n, ring
n, ring = nacelle(.36); z, ring0 = nacelle(0)

# ---- propellers: each turns with its own part of the spinner
h1, h2 = Mesh(L), Mesh(L)
h1.lathe('alu', [(0, 0), (.008, .030), (.04, .075), (.11, .132), (.22, .196), (.36, .258), (.54, .318), (.74, .366), (.94, .402), (1.12, .424), (1.19, .430)], 32); h1.lathe('dark', [(1.19, .430), (1.20, .20)], 32)
h2.lathe('dark', [(1.205, .20), (1.215, .431)], 32); h2.lathe('alu', [(1.215, .431), (1.40, .441), (1.60, .447), (1.765, .447)], 32); h2.lathe('steel', [(1.765, .447), (1.775, .435), (1.777, .20)], 32)
RH = {X1: .398, X2: .444}
for h, x, a0 in ((h1, X1, 90), (h2, X2, 90)):
    for k in range(4): a = a0+90*k; h.cyl('dark', x, RH[x]-.012, a, .135, .040, 'out', 16); h.cyl('steel', x, RH[x]+.012, a, .108, .09, 'out', 14)
ST = [(.40, .165, .165), (.62, .215, .135), (.90, .310, .098), (1.25, .375, .066), (1.65, .390, .046), (2.05, .365, .034), (2.38, .310, .026), (2.62, .240, .019), (2.74, .170, .014), (RP, .070, .009)]
pitch = lambda r: min(66, math.degrees(math.atan(.75*RP*math.tan(math.radians(36))/r)))
p1, p2 = Mesh(L), Mesh(L)
for p, x, mir in ((p1, X1, False), (p2, X2, True)): blades(p, x, RP, 4, [(r, ch, t, pitch(r)) for r, ch, t in ST], tex=(0, 1, 258 if mir else 2, 130, 124), mirror=mir)
q1, q2 = Mesh(L), Mesh(L); disc(q1, X1, RP); disc(q2, X2, RP)

O = {}
for m, k in ((c, 'Core'), (b, 'Bare'), (w, 'Cowl'), (n, 'AltCowl'), (z, 'StraightCowl')): O[k] = m.obj(k, mat, root)
hold = empty('PropAnim', parent=root)
for i, h, p, q in (('', h1, p1, q1), ('2', h2, p2, q2)):
    spin = empty('PropSpin'+i, parent=hold); O['Hub'+i] = h.obj('Hub'+i, mat, spin); O['Blades'+i] = p.obj('Blades'+i, bladem, spin); O['Blur'+i] = q.obj('Blur'+i, blurmat, spin)
for k, o in O.items(): print(k, len(o.data.polygons), 'tris')
# attachment surfaces. The propeller blades have none, so they cannot hit anything.
hull(O['Core'], 'CoreHull1', [(0, .02), (.22, .196), (.74, .366), (1.77, .447)], L, 12)
hull(O['Bare'], 'BareHull1', [(1.80, .447), (2.60, .592), (3.05, .595)], L); hull(O['Bare'], 'BareHull2', [(3.05, .52), (4.50, .47)], L); hull(O['Bare'], 'BareHull3', [(4.50, .47), (5.95, .55), (6.60, .505)], L)
FR = [(1.80, .636), (1.86, .668), (2.35, .723), (3.15, RC)]
hull(O['Cowl'], 'CowlHull1', FR+[(L, RC)], L); hull(O['Cowl'], 'CowlHull2', [V((x*.30, -y, L/2-s)) for x in (-1, 1) for y in (.70, .93) for s in (3.03, 4.45)], L)
for o, k, g in (('AltCowl', 'AltHull', ring), ('StraightCowl', 'StraightHull', ring0)):
    hull(O[o], k+'1', FR+[(6.30, RC)], L); hull(O[o], k+'2', [v for x in (6.30, 7.05, 7.75, 8.40) for v in g(x, 18)], L); hull(O[o], k+'3', [v for x in (8.40, 8.94, 9.34, 9.56, TAIL) for v in g(x, 18)], L)
    hull(O[o], k+'4', [V((x*.30, -y, L/2-s)) for x in (-1, 1) for y in (.70, .93) for s in (3.03, 4.45)], L)
empty('exhaustTransform', (0, -.47, L/2-EXX), 180, root)
f = sys.argv[1]+'/nk12.mu'; finish(root, L, f, (X1+X2)/2)
animate(f, 'nk12')
mu = Mu().read(f)                                        # both halves of the spinner are called Hub in KSP, so that the recolor file finds them
for s in next(o for o in mu.obj.children if o.transform.name == 'PropAnim').children:
    for o in s.children: o.transform.name = 'Hub' if o.transform.name == 'Hub2' else o.transform.name
mu.write(f)
