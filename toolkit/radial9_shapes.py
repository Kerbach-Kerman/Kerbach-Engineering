"""Measurements of the five early nine-cylinder radials and of the aircraft around them: Bristol Jupiter VII (Bulldog), R-1340 Wasp (P-12E), M-62 (I-16), BMW 132 (Hs 123), Mercury (Gladiator).
Used by radial9.py (engines), radial9_sheet.py (picture of the cowls) and cockpits.py. x = metres behind the tip of the propeller hub or spinner, heights from the propeller line.
Lengths, widths and heights come from the three-views on airwar.ru (107 to 148 points a metre, good to about a centimetre; their scale agrees with the real span and length within one per cent).
None of them shows a cross-section (only the I-16's frames are known): how round or square the ovals are is an estimate."""
import math
def lerp(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: t = max(0, (x-a[0])/((b[0]-a[0]) or 1)); return tuple(p+(q-p)*t for p, q in zip(a[1:], b[1:]))
    return T[-1][1:]

# ---- engines. L = flat end, xc = middle of the cylinders, xp, rp = propeller, head = distance to the rocker covers, bore = size of the cylinders against the R-1820's
# cowl = outline of the cowl's skin from its lip to its rear edge; inner = its dark inside, back to front; skin = the skin behind it, round, up to the joint; bend = where the Match button starts to bend it
ENGINES = dict(
 jupiter7=dict(L=1.53, xc=.80, xp=.32, rp=1.35, n=2, head=.692, bore=.94, bristol=True, nose='white', cockpit='bulldog',
  cowl=((.455, .215), (.449, .245), (.460, .285), (.50, .313), (.56, .341), (.625, .361)), inner=((.625, .350), (.56, .33), (.50, .30), (.455, .215)),
  skin=((.60, .345), (.70, .385), (.82, .412), (.95, .448), (1.08, .497), (1.16, .520), (1.25, .538), (1.34, .550), (1.43, .555), (1.53, .555)), bend=1.25),
 r1340=dict(L=1.36, xc=.50, xp=.12, rp=1.37, n=2, head=.642, bore=.93, bristol=False, nose='blue', cockpit='p12e',
  cowl=((.278, .598), (.270, .611), (.276, .626), (.300, .642), (.345, .656), (.41, .664), (.48, .665), (.56, .654), (.63, .632), (.690, .604)), inner=((.690, .598), (.62, .624), (.55, .642), (.46, .647), (.38, .636), (.31, .612), (.278, .598)),
  skin=((.64, .36), (.69, .425), (.80, .438), (.92, .449), (1.05, .460), (1.12, .467), (1.20, .474), (1.28, .479), (1.36, .480)), bend=1.05),
 m62=dict(L=1.55, xc=.82, xp=.30, rp=1.35, n=2, head=.655, bore=1., bristol=False, nose='iron', cockpit='i16',
  cowl=((.405, .545), (.391, .560), (.392, .585), (.410, .612), (.450, .638), (.52, .658), (.62, .672), (.75, .682), (.95, .684), (1.15, .677), (1.28, .667), (1.37, .656)), inner=((1.37, .645), (1.15, .665), (.95, .672), (.75, .670), (.60, .658), (.50, .635), (.43, .59), (.415, .545)),
  skin=((1.30, .628), (1.37, .642), (1.40, .643), (1.44, .642), (1.48, .641), (1.52, .640), (1.55, .640)), bend=1.40),
 bmw132=dict(L=1.66, xc=.70, xp=.19, rp=1.52, n=2, head=.680, bore=1., bristol=False, nose='black', cockpit='hs123',
  cowl=((.405, .470), (.365, .488), (.350, .525), (.362, .565), (.400, .600), (.48, .632), (.60, .648), (.75, .646), (.90, .627), (1.05, .598), (1.15, .575), (1.23, .555)), inner=((1.23, .546), (1.05, .586), (.90, .615), (.75, .634), (.60, .636), (.48, .615), (.42, .56), (.405, .470)),
  skin=((1.16, .47), (1.23, .505), (1.30, .525), (1.38, .540), (1.46, .550), (1.54, .556), (1.60, .559), (1.66, .560)), bend=1.30),
 mercury=dict(L=1.62, xc=.81, xp=.25, rp=1.63, n=3, head=.648, bore=.94, bristol=True, nose='black', cockpit='gladiator',
  cowl=((.640, .637), (.70, .646), (.80, .653), (.92, .653), (1.02, .646), (1.11, .634)), inner=((1.11, .626), (.92, .643), (.75, .640), (.60, .620), (.48, .585), (.41, .52), (.402, .465)),
  skin=((1.04, .50), (1.11, .540), (1.22, .575), (1.30, .595), (1.38, .608), (1.46, .616), (1.54, .620), (1.62, .620)), bend=1.22))
RING = ((.402, .465), (.384, .490), (.381, .520), (.393, .552), (.43, .586), (.50, .615), (.57, .629), (.642, .637))      # the Mercury's exhaust collector is the front edge of its cowl
TAIL = 2.10                                             # every nacelle's tail, from the front of the skin to its tip

# ---- fuselages: (x, half width, height of the widest place, top, bottom, roundness below, above), as body in cockpits.py
BODY = dict(
 bulldog=((1.53, .503, .02, .597, -.552, 2.5, 2.3), (2.0, .505, .02, .690, -.580, 2.5, 2.3), (2.42, .505, .02, .793, -.597, 2.6, 2.3), (2.62, .505, .02, .790, -.600, 2.6, 2.3), (2.85, .505, .02, .745, -.560, 2.6, 2.3), (3.10, .502, .03, .690, -.528, 2.6, 2.4), (3.40, .490, .03, .675, -.490, 2.6, 2.4), (3.73, .475, .03, .660, -.455, 2.6, 2.4), (4.10, .455, .04, .645, -.420, 2.6, 2.4)),
 p12e=((1.36, .424, .02, .560, -.500, 2.2, 2.2), (1.90, .430, .02, .648, -.500, 2.2, 2.2), (2.62, .422, .02, .680, -.500, 2.2, 2.2), (2.95, .388, .02, .650, -.498, 2.2, 2.2), (3.20, .360, .02, .625, -.468, 2.2, 2.2), (3.41, .338, .02, .610, -.432, 2.2, 2.2), (3.75, .300, .03, .585, -.385, 2.2, 2.2), (4.10, .255, .04, .560, -.335, 2.2, 2.2)),
 i16=((1.55, .608, -.10, .620, -.675, 2.2, 2.2), (2.0, .600, -.10, .610, -.672, 2.2, 2.2), (2.42, .583, -.10, .603, -.670, 2.2, 2.2), (2.90, .560, -.09, .600, -.666, 2.2, 2.2), (3.41, .530, -.08, .600, -.648, 2.2, 2.2), (3.80, .500, -.06, .600, -.622, 2.2, 2.2), (4.10, .468, -.05, .595, -.597, 2.2, 2.2)),
 hs123=((1.66, .497, -.02, .550, -.655, 2.3, 2.2), (2.35, .490, -.02, .635, -.720, 2.3, 2.2), (3.00, .480, -.02, .668, -.735, 2.3, 2.2), (3.36, .472, -.02, .685, -.735, 2.3, 2.2), (3.73, .447, -.02, .650, -.730, 2.3, 2.2), (4.23, .409, -.01, .590, -.698, 2.3, 2.2), (4.55, .388, 0, .565, -.665, 2.3, 2.2), (4.80, .368, 0, .550, -.635, 2.3, 2.2)),
 gladiator=((1.62, .545, .05, .712, -.612, 2.5, 2.4), (1.90, .545, .05, .738, -.615, 2.5, 2.4), (2.70, .545, .05, .785, -.605, 2.5, 2.4), (3.00, .545, .06, .800, -.595, 2.5, 2.3), (3.35, .540, .08, .90, -.583, 2.5, 1.8), (3.67, .534, .10, .985, -.570, 2.5, 1.47), (4.10, .515, .10, .972, -.550, 2.5, 1.47), (4.40, .505, .10, .935, -.523, 2.5, 1.5)))
def skin_up(id, x, side): hw, zc, t, _, _, n = lerp(BODY[id], x); return zc+(t-zc)*max(0, 1-(abs(side)/hw)**n)**(1/n)

# rim of the opening, (x, half width, up); None = on the skin
SILL = dict(
 bulldog=((2.42, .110, None), (2.47, .205, None), (2.53, .255, None), (2.59, .285, None), (2.65, .285, .675), (2.73, .290, .632), (2.82, .305, .595), (2.92, .312, .580), (3.00, .300, .590), (3.055, .260, .622), (3.10, .150, None)),
 p12e=((2.62, .085, None), (2.69, .150, None), (2.76, .195, None), (2.83, .228, None), (2.88, .245, .600), (2.95, .262, .555), (3.05, .283, .485), (3.13, .290, .435), (3.22, .290, .415), (3.31, .272, .445), (3.37, .230, .520), (3.41, .140, None)),
 i16=((2.42, .070, None), (2.50, .150, None), (2.60, .205, None), (2.72, .245, .540), (2.86, .262, .530), (2.90, .350, .440), (2.95, .420, .355), (3.05, .432, .338), (3.23, .425, .338), (3.32, .375, .400), (3.37, .285, .500), (3.41, .150, None)),
 hs123=((3.36, .080, None), (3.42, .145, None), (3.49, .195, None), (3.56, .225, .612), (3.62, .250, .555), (3.68, .300, .465), (3.735, .340, .380), (3.90, .345, .372), (4.06, .335, .372), (4.15, .300, .405), (4.20, .230, .490), (4.23, .140, None)),
 gladiator=((2.70, .130, None), (2.79, .205, None), (2.89, .260, None), (2.97, .292, .645), (3.30, .300, .660), (3.55, .298, .682), (3.67, .288, None)))
def rim(id, x):
    P = [(a, y, skin_up(id, a, y) if z is None else z) for a, y, z in SILL[id]]; return (x, *lerp(P, x))
def windscreen(id, foot, top, sides, frames=(.022, .016, .016), roof=None, strip=(.010, .030, .018)):
    """Panes as in cockpits.py. foot, top = (x, half width, up) of the front pane's corners; sides = (x on the rim, corner above it) from front to back; roof = rear corner of a glass roof, strip = widths of its frame."""
    x0, y0, _ = foot; F = rim(id, x0); F = (x0, y0, F[2]); mid = lambda t: tuple(p+(q-p)*t for p, q in zip(F, top)); a, b, c = frames
    P = [((F, (x0, 0, skin_up(id, x0, 0)+.004)), (top, (top[0], 0, top[2]+.006)), (a, b, c, 0), True, 'across')]
    if roof: P.append(((top, (top[0], 0, top[2]+.006)), (roof, (roof[0], 0, roof[2]+.008)), (*strip, 0), True, 'across'))
    P.append(((F, tuple(v+.0001*(i-1) for i, v in enumerate(F))), *((rim(id, x), mid(t) if not isinstance(t, tuple) else t) for x, t in sides), (.004, .026, .020, .012), True, 'both')); return tuple(P)
PANES = dict(
 bulldog=windscreen('bulldog', (2.42, .110, 0), (2.545, .100, .975), ((2.47, .4), (2.53, .75), (2.59, (2.545, .100, .975)))),
 p12e=windscreen('p12e', (2.62, .085, 0), (2.735, .085, .828), ((2.69, .4), (2.77, .8), (2.87, (2.735, .085, .828)))),
 i16=windscreen('i16', (2.42, .070, 0), (2.60, .115, .770), ((2.50, .4), (2.60, .75), (2.72, (2.70, .140, .785)), (2.86, (2.865, .175, .800))), roof=(2.865, .175, .800)),
 hs123=windscreen('hs123', (3.36, .080, 0), (3.560, .090, .830), ((3.42, .35), (3.49, .7), (3.60, (3.640, .130, .785))), roof=(3.640, .130, .785), strip=(.006, .012, .012)))
def seen(id):
    """The fuselage as cockpits.py wants it: x from the joint. body, sill, panes."""
    L = next(e['L'] for e in ENGINES.values() if e['cockpit'] == id); s = lambda P: (round(P[0]-L, 4), *P[1:])
    return L, tuple(map(s, BODY[id])), tuple(map(s, SILL[id])), tuple((*(tuple(map(s, c)) for c in p[:-3]), *p[-3:]) for p in PANES.get(id, ())) or None

# ---- the cowls' picture, kerbach_radial9.png: rows run along the engine, each row from the crown down to the belly; left and right share one half
SIZE_M, PX, GAP = 2048, 396, 12
RECT = {}
def _pack():
    for col, names in enumerate((('jupiter7', 'r1340', 'm62', 'bmw132'), ('mercury', 'tail', 'end'))):
        x, y = 12+col*900, 12
        for n in names:
            if n == 'tail': R = ((n, TAIL*PX, 2.02*PX),)
            elif n == 'end': R = ((n, 480, 480),)
            else: e = ENGINES[n]; R = ((n+'_cowl', (e['cowl'][-1][0]-e['cowl'][0][0]+.03)*PX, 870), (n+'_skin', (e['L']-e['skin'][0][0])*PX, 870))
            for m, h, w in R: RECT[m] = (x, y, round(w), round(h)); y += round(h)+GAP
        assert y <= SIZE_M, (col, y)
_pack()
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1836, 12+150*i, 130, 130) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M

# ---- what else cockpits.py needs, x still from the tip of the spinner; cockpit() moves it to the joint. Empty weights and tank contents are my estimates.
box = lambda x0, x1, z0, z1: [(x0, z0), (x1, z0), (x1, z1), (x0, z1), (x0, z0)]
DETAIL = dict(
 bulldog=dict(title='Bristol Bulldog Cockpit', era='interwar', country='uk', panel=2.50, eye=(2.87, .865), kg=260, fuel=0, cost=230,
  lines=(([(1.53, .48), (4.10, .47)], 1), ([(1.53, -.34), (4.10, -.27)], 1), ([(2.12, .72), (2.12, -.58)], 2), ([(3.12, .68), (3.12, .47)], 1), ([(3.73, .64), (3.73, -.44)], 2), (box(3.0, 3.67, .20, .45), 0), (box(2.18, 2.62, -.30, .12), 0), ([(1.53, .19), (2.10, .19)], 0), ([(1.53, .31), (2.10, .31)], 0))
   +tuple(([(3.76, a), (4.10, a*.97)], 0) for a in (.36, .24, .12, 0, -.12)),
  rivets=([(1.56, .46), (1.56, -.32)], [(2.70, .44), (2.70, -.32)], [(1.56, .52), (2.40, .52)]), studs=tuple((x, z) for x in (3.03, 3.33, 3.64) for z in (.225, .425))+tuple((x, .45) for x in (1.62, 1.82, 2.02)), caps=(), bits=(('post', 2.24, .16),),
  pit=dict(roll=.017, start=2.60, sight=None, stick=.25, rest=((3.10, .105, .800), (3.20, .110, .800), (3.40, .100, .775), (3.65, .075, .730), (3.88, .040, .685), (4.05, .010, .650))),
  tags='bulldog bristol jupiter biplane fighter british raf open cockpit windscreen pilot command',
  text="The pilot's office of the Bristol Bulldog, the RAF's fighter of the early thirties: a small windscreen, a leather-padded rim and a great deal of fresh air. Both ends are the Bulldog's own fuselage: attach a Jupiter VII and press its Match button, and the skin behind the cylinders runs straight into it. The real one kept its fuel in the upper wing, so this part carries none."),
 p12e=dict(title='Boeing P-12E Cockpit', era='interwar', country='us', panel=2.76, eye=(3.14, .750), kg=230, fuel=150, cost=235,
  lines=(([(1.40, .39), (3.38, .39)], 1), ([(1.36, -.25), (4.10, -.18)], 1), ([(3.40, .60), (3.40, .35), (3.20, -.45)], 1), ([(2.40, .67), (2.40, -.49)], 2), ([(2.48, .52), (2.60, .39)], 0), (box(2.70, 2.84, .435, .49), 0), (box(1.55, 2.10, -.18, .28), 0)),
  rivets=([(1.39, .52), (1.39, -.46)], [(1.90, .60), (1.90, .42)], [(1.45, .365), (3.30, .365)], [(3.45, .20), (4.08, .20)], [(3.70, .55), (3.70, -.36)], [(4.02, .52), (4.02, -.32)]), studs=tuple((x, z) for x in (1.58, 1.82, 2.07) for z in (-.15, .25)), caps=((2.15, .57),), bits=(('post', 2.42, .13),),
  pit=dict(roll=.016, start=2.89, sight=None, stick=.27, rest=((3.41, .130, .850), (3.52, .128, .845), (3.68, .105, .795), (3.85, .070, .705), (3.98, .038, .625), (4.07, .010, .572))),
  tags='p12 p-12 p12e boeing f4b wasp r-1340 biplane fighter american army open cockpit windscreen pilot command',
  text="The pilot's office of the P-12E, the last word in biplane fighters for the Army of 1931, with an all-metal body when most others still wore fabric. It is a snug fit: the rim dips low at the elbows and the headrest stands as high as the windscreen. The fuel tank ahead of the instrument panel comes with it. Both ends are the real fuselage: attach an R-1340 Wasp and press its Match button, and the skin behind the ring runs straight into it."),
 i16=dict(title='Polikarpov I-16 Cockpit', era='ww2early', country='ussr', panel=2.74, eye=(3.14, .735), kg=250, fuel=190, cost=250,
  lines=(([(1.60, .60), (1.60, -.66)], 2), ([(1.60, .27), (2.88, .27)], 0), ([(2.43, .59), (2.43, .27)], 0), ([(2.88, .50), (2.92, .39), (2.98, .27), (3.24, .27), (3.33, .39), (3.40, .52)], 0), ([(1.60, -.42), (3.10, -.42), (3.60, -.36)], 0), (box(3.55, 3.86, .02, .28), 0)),
  rivets=([(1.63, .25), (1.63, -.40)], [(2.98, .245), (3.24, .245)]), studs=tuple((x, z) for x in (3.58, 3.83) for z in (.05, .25))+tuple((1.64, z) for z in (.50, .38, .05, -.25, -.55)), caps=((2.15, .52),), bits=(),
  pit=dict(roll=.016, start=2.90, sight=(.02, .035), stick=.28, rest=((3.41, .150, .765), (3.60, .145, .748), (3.80, .120, .715), (3.95, .080, .672), (4.07, .020, .615))),
  tags='i16 i-16 polikarpov rata ishak mosca m-62 fighter soviet russian vvs open cockpit windscreen pilot command',
  text="The pilot's office of the I-16, first of the fast monoplanes and one of the shortest: a glazed windscreen, half-doors that fold down at the pilot's elbows, and a smooth wooden body round everything. The fuel tank ahead of the instrument panel comes with it. Both ends are the I-16's own barrel of a fuselage: attach an M-62 and press its Match button, and the cowl runs straight into it."),
 hs123=dict(title='Henschel Hs 123 Cockpit', era='ww2early', country='de', panel=3.53, eye=(3.95, .770), kg=310, fuel=200, cost=265,
  lines=(([(1.66, .38), (4.80, .36)], 1), ([(1.66, -.42), (4.80, -.38)], 1), ([(2.73, .64), (2.73, -.72)], 2), ([(3.02, .65), (3.02, -.72)], 1), ([(4.25, .57), (4.25, -.68)], 2), (box(1.80, 2.60, -.32, .28), 0), (box(4.32, 4.60, .39, .52), 0), (box(3.16, 3.52, -.30, .10), 0)),
  rivets=([(1.69, .52), (1.69, -.63)], [(2.20, .36), (2.20, -.40)], [(3.60, .34), (3.60, -.40)], [(3.90, .34), (3.90, -.40)], [(4.52, .34), (4.52, -.36)], [(1.70, .02), (2.70, .02)], [(3.05, .15), (4.22, .15)], [(4.28, .10), (4.78, .10)]), studs=tuple((x, z) for x in (1.83, 2.20, 2.57) for z in (-.29, .25)), caps=((2.55, .15),), bits=(('post', 3.18, .13),),
  pit=dict(roll=.017, start=3.63, sight=None, stick=.30, rest=((4.23, .130, .805), (4.36, .130, .795), (4.50, .112, .745), (4.63, .078, .670), (4.77, .018, .565))),
  tags='hs123 hs 123 henschel bmw132 bmw 132 biplane dive bomber german luftwaffe open cockpit windscreen pilot command',
  text="The pilot's office of the Hs 123, a dive bomber that was meant to retire in 1937 and was still being asked for in 1943. All metal, with a deep cut-out so that the pilot can look straight down at trouble. The fuel tank ahead of the instrument panel comes with it. Both ends are the real fuselage: attach a BMW 132 Dc and press its Match button, and the skin behind the cowl runs straight into it."),
 gladiator=dict(title='Gloster Gladiator Cockpit', era='ww2early', country='uk', panel=2.98, eye=(3.42, .905), kg=300, fuel=270, cost=265,
  lines=(([(1.62, .32), (4.40, .32)], 1), ([(1.62, -.04), (4.40, -.04)], 0), ([(2.55, .74), (2.55, -.60)], 2), ([(3.68, .93), (3.68, -.56)], 2), ([(4.15, .92), (4.15, -.54)], 1), (box(3.05, 3.55, -.03, .60), 0), (box(1.72, 2.48, -.42, -.10), 0), ([(1.62, .05), (2.50, .05)], 0))
   +tuple(([(3.72, a), (4.40, a-.02)], 0) for a in (.80, .70, .60, .50, .41, .20, .10, -.16, -.27, -.38)),
  rivets=([(1.65, .66), (1.65, -.57)], [(2.10, .68), (2.10, .35)], [(2.95, .30), (2.95, -.55)]), studs=tuple((x, z) for x in (1.75, 2.10, 2.45) for z in (-.39, -.13))+((3.08, .28), (3.52, .28), (3.08, 0), (3.52, 0)), caps=((2.30, .60),), bits=(('spine',), ('glassbrow',), ('rail', 2.99, 4.10), ('mast', 4.15, .55)),
  foot=(2.70, .130, None), brow=(2.975, .105, .985), arch=((2.97, .292, .645), (3.005, .282, .790), (3.045, .225, .940), (3.070, .130, 1.030), (3.080, 0, 1.062)),
  hood=((2.97, 0, .006), (3.20, 3.25, .297, .655, .297, .74, 1.070, 2.3), (3.58, 3.60, .296, .690, .294, .76, 1.068, 2.2), (3.68, .012)),
  tags='gladiator gloster mercury biplane fighter british raf closed cockpit canopy hood pilot command',
  text="The pilot's office of the Gladiator, the last British biplane fighter and the first with a roof over the pilot: a framed windscreen, a sliding hood and doors in both sides. The main fuel tank sits between the engine and the instrument panel, as on the real aircraft. Both ends are the real fuselage: attach a Mercury and press its Match button, and the skin behind the cowl runs straight into it."))
WALL = dict(bulldog='green', p12e='green', i16='grey', hs123='grey', gladiator='green')
def cockpit(id, Cockpit):
    """The finished line of COCKPITS in cockpits.py."""
    d = DETAIL[id]; L, body, sill, panes = seen(id); m = lambda x: round(x-L, 4); s = lambda P: (m(P[0]), *P[1:]); pit = d.get('pit')
    if pit: pit = {k: m(v) if k == 'start' else tuple(map(s, v)) if k == 'rest' else v for k, v in pit.items()}
    hoop = lambda h: h if len(h) == 1 else (m(h[0]), m(h[1]), *h[2:]) if len(h) > 3 else s(h)
    return Cockpit(d['title'], d['era'], d['country'], body[-1][0], body, sill, s(d['foot']) if 'foot' in d else (*sill[0][:2], None), s(d['brow']) if 'brow' in d else None, tuple(map(s, d['arch'])) if 'arch' in d else None,
        tuple(map(hoop, d['hood'])) if 'hood' in d else ((sill[-1][0], ()),), None, tuple(([s(p) for p in P], n) for P, n in d['lines']), tuple([s(p) for p in P] for P in d['rivets']), tuple(map(s, d['studs'])), tuple(map(s, d['caps'])),
        tuple((b[0], m(b[1]), m(b[2])) if b[0] == 'rail' else (b[0], m(b[1]), *b[2:]) if len(b) > 1 else b for b in d['bits']), m(d['panel']), s(d['eye']), d['kg'], d['fuel'], d['cost'], d['tags'], d['text'], WALL[id], panes=panes, pit=pit)
