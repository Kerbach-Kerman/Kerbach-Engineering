"""Shapes of the three jet noses of the 1950s for cockpits.py: F-86D, MiG-15 and Hunter. No bpy here.
Each fuselage section is two half ovals (row: x, half width, top, bottom, height of the widest place, roundness above, roundness below; 2 = circle or oval, more = boxier), the same form as TAILS in jets50.py,
so that a cockpit's rear end is exactly the front end of its engine's tail. The canopy's hump stands on it (row: x, half width at its foot, crown).
x = metres behind the tip of the nose, up = metres above the centre of the nose. The drawings are named in jets50.py."""
import math

def curve(rows, x):
    """Row at x, on a smooth line through the rows (cubic, with slopes that never overshoot)."""
    X = [r[0] for r in rows]; i = min(len(X)-2, max(0, next((j-1 for j, v in enumerate(X) if v >= x), len(X)-2))); h = X[i+1]-X[i]; t = min(1, max(0, (x-X[i])/h)); o = []
    for k in range(1, len(rows[0])):
        d = [(b[k]-a[k])/(b[0]-a[0]) for a, b in zip(rows, rows[1:])]
        def m(j): return d[0] if j == 0 else d[-1] if j == len(X)-1 else 0 if d[j-1]*d[j] <= 0 else 2*d[j-1]*d[j]/(d[j-1]+d[j])
        a, b = rows[i][k], rows[i+1][k]; o.append(a*(2*t**3-3*t*t+1)+b*(3*t*t-2*t**3)+h*(m(i)*(t**3-2*t*t+t)+m(i+1)*(t**3-t*t)))
    return o
def oval(row, n=40):
    """Half a section as (side, up): the lower half from the belly to the widest place, the upper from there to the crown."""
    w, t, b, c, p, q = row; e = lambda v, r: max(0, v)**(2/r); A = [math.pi/2*i/n for i in range(n+1)]
    return [(w*e(math.sin(a), q), c-(c-b)*e(math.cos(a), q)) for a in A], [(w*e(math.cos(a), p), c+(t-c)*e(math.sin(a), p)) for a in A]
def even(P, n):
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    o = []
    for i in range(n+1):
        s = d[-1]*i/n; j = min(len(P)-2, next(q for q in range(len(P)-1) if d[q+1] >= s-1e-9)); f = (s-d[j])/max(1e-12, d[j+1]-d[j]); o.append((P[j][0]+(P[j+1][0]-P[j][0])*f, P[j][1]+(P[j+1][1]-P[j][1])*f))
    return o
def raw(rows, hump, x):
    low, up = oval(curve(rows, x))
    if hump and hump[0][0] < x < hump[-1][0]:                         # everything inside the hump's foot is replaced by the hump
        w, t = curve(hump, x); j = next(i for i, p in enumerate(up) if p[0] <= w); a, b = up[j-1], up[j]; z = a[1]+(b[1]-a[1])*(a[0]-w)/max(1e-9, a[0]-b[0])
        if t > up[-1][1]: up = up[:j]+[(w*math.cos(math.pi/2*i/24), z+(t-z)*math.sin(math.pi/2*i/24)**1.15) for i in range(25)]
    return low, up
def section(rows, hump, x):
    """25 points from the belly to the crown, the 5th on the lower corner, as cockpits.py wants its cuts."""
    low, up = raw(rows, hump, x); k = max(range(len(low)), key=lambda i: low[i][0]*.7-low[i][1]) ; P = low[:k+1]; Q = low[k:]+up[1:]
    return tuple((round(y, 4), round(z, 4)) for y, z in even(P, 4)+even(Q, 20)[1:])
def shape(rows, hump, xs):
    """cuts and body for cockpits.py."""
    C = tuple((x, section(rows, hump, x)) for x in xs); B = []
    for x, p in C: r = curve(rows, x); B.append((x, r[0], r[3], p[-1][1], r[2], r[5], r[4]))
    return C, tuple(B)
def hoop(rows, hump, x, foot, off=0.):
    """The hood's outline at x, from the height foot to the crown, a little outside the hump."""
    up = [p for p in raw(rows, hump, x)[1]]; j = next(i for i, p in enumerate(up) if p[1] >= foot); a, b = up[j-1], up[j]; f = (foot-a[1])/(b[1]-a[1]); P = [(a[0]+(b[0]-a[0])*f, foot)]+up[j:]
    return (tuple((x, y+off*(y > .03), z+off*min(1, 4*(z-foot))) for y, z in even(P, 16)),)

# ---- F-86D: three-view at 152.6 px/m (side), front view 396 px/m, sections B, C and D of a 1:72 sheet. The last row is the first of TAILS['f86d'], .16 higher because the jet pipe lies that much above the nose's centre
F_LIP = 1.0
F_ROWS = ((0, .012, .012, -.012, 0, 2, 2), (.015, .066, .070, -.062, .004, 2, 2), (.05, .122, .130, -.114, .008, 2, 2), (.12, .186, .200, -.170, .015, 2, 2), (.25, .252, .270, -.222, .024, 2, 2), (.40, .306, .330, -.262, .034, 2, 2), (.60, .358, .393, -.306, .043, 2, 2), (.85, .404, .450, -.350, .050, 2, 2), (F_LIP, .425, .478, -.370, .054, 2, 2))
F_BODY = ((F_LIP, .500, .482, -.765, -.42, 2.6, 2.6), (1.10, .520, .505, -.795, -.41, 2.5, 2.65), (1.50, .565, .582, -.848, -.38, 2.2, 2.8), (2.25, .635, .690, -.888, -.33, 2.15, 3.0), (3.07, .690, .735, -.914, -.22, 2.15, 3.1), (4.0, .716, .762, -.926, -.10, 2.15, 3.1), (5.80, .716, .770, -.930, -.06, 2.15, 3.1))
F_HUMP = ((2.34, .13, .700), (2.65, .30, .885), (3.07, .400, 1.140), (3.35, .425, 1.215), (3.70, .430, 1.250), (4.06, .420, 1.200), (4.40, .370, 1.110), (4.72, .290, .996), (5.0, .200, .915), (5.42, .060, .771))
# ---- MiG-15bis: side view 174.8 px/m, front view 407 px/m; round sections
M_ROWS = ((0, .425, .470, -.385, .043, 2, 2), (.03, .452, .497, -.412, .042, 2, 2), (.21, .485, .530, -.448, .040, 2, 2), (.60, .565, .602, -.518, .040, 2, 2), (1.0, .630, .640, -.580, .030, 2, 2), (1.60, .686, .675, -.640, .018, 2, 2), (2.2, .713, .702, -.685, .008, 2, 2), (2.7, .722, .716, -.708, .004, 2, 2), (4.12, .725, .725, -.725, 0, 2, 2))
M_HUMP = ((1.155, .11, .652), (1.40, .26, .820), (1.70, .360, .985), (2.0, .372, 1.050), (2.15, .372, 1.064), (2.40, .350, 1.035), (2.66, .315, .967), (2.90, .240, .885), (3.09, .170, .807), (3.40, .060, .730))
# ---- Hunter F.6: Temma's sections, 163.7 px/m
H_ROWS = ((0, .012, .010, -.014, -.002, 2, 2), (.012, .058, .056, -.060, -.002, 2, 2), (.05, .112, .110, -.116, -.003, 2, 2), (.174, .192, .189, -.201, -.004, 2, 2), (.40, .280, .290, -.296, -.002, 2, 2), (.71, .363, .397, -.385, .006, 2, 2), (1.15, .450, .505, -.474, .015, 2, 2), (1.65, .519, .599, -.544, .027, 2, 2), (2.38, .599, .650, -.593, .029, 2, 2), (2.93, .635, .668, -.605, .031, 2, 2), (3.65, .647, .680, -.617, .031, 2, 2), (4.51, .660, .695, -.625, .035, 2, 2))
H_HUMP = ((1.64, .18, .601), (2.0, .30, .815), (2.38, .354, 1.015), (2.62, .354, 1.075), (2.93, .354, 1.052), (3.30, .350, .992), (3.65, .342, .935), (4.17, .287, .874), (4.51, .240, .842), (4.70, .225, .835))

def px(scale, x0, y0): return lambda *P: [(round((x-x0)/scale, 3), round((y0-y)/scale, 3)) for x, y in P]
def noses(Cockpit):
    top = lambda rows, hump, x, y: max(z for (a, z), (c, _) in zip(raw(rows, hump, x)[1], raw(rows, hump, x)[1][1:]) if a >= y >= c)      # the windscreen's lower edge is straight, from the skin in front to its hoop
    D = {}; F0, M0, H0 = top(F_BODY, F_HUMP, 2.36, .13), top(M_ROWS, M_HUMP, 1.17, .115), top(H_ROWS, H_HUMP, 1.66, .185)
    # ---- F-86D
    x1 = 4.70; a, A = shape(F_ROWS, None, [r[0] for r in F_ROWS]); b, B = shape(F_BODY, F_HUMP, (F_LIP+.003, 1.10, 1.30, 1.50, 1.85, 2.25, 2.34, 2.65, 3.07, 3.35, 3.70, 4.06, 4.40, x1, 5.0, 5.42, 5.80)); p = px(152.6, 70, 524)
    D['f86d'] = Cockpit('North American F-86D Sabre Dog Cockpit', 'postwar', 'us', 5.80, A+B,
      ((2.36, .13, F0), (3.07, .400, .640), (3.35, None, .670), (3.70, None, .720), (4.06, None, .780), (4.40, None, .870), (x1, None, .965)),
      (2.36, .13, F0), (2.985, .120, 1.090), ((3.07, .400, .640), (3.07, .368, .820), (3.07, .275, .985), (3.07, .185, 1.075), (3.07, .095, 1.126), (3.07, 0, 1.140)),
      ((3.07, 0, .006), hoop(F_BODY, F_HUMP, 3.35, .675, .004), hoop(F_BODY, F_HUMP, 3.70, .725, .006), hoop(F_BODY, F_HUMP, 4.06, .785, .006), hoop(F_BODY, F_HUMP, 4.40, .875, .006), hoop(F_BODY, F_HUMP, x1, .967, .010)), None,
      ((p((200, 456), (200, 577)), 1), (p((228, 470), (232, 560), (236, 640)), 2), (p((299, 437), (299, 652)), 2), (p((420, 418), (410, 520), (409, 660)), 2), (p((530, 434), (530, 664)), 2), (p((715, 420), (718, 445), (745, 545), (762, 600)), 1), (p((955, 440), (955, 664)), 1),
       (p((200, 474), (299, 466), (420, 455), (530, 434), (715, 420)), 1), (p((228, 502), (299, 502), (415, 483)), 0), (p((415, 500), (735, 503)), 1), (p((232, 563), (690, 563), (745, 545)), 1), (p((299, 608), (530, 600)), 1), (p((715, 438), (955, 440)), 1), (p((898, 409), (898, 438)), 1),
       (p((281, 511), (292, 511), (292, 526), (281, 526), (281, 511)), 0), (p((299, 617), (328, 617), (328, 638), (299, 638)), 0), (p((376, 612), (408, 612)), 0), (p((376, 612), (376, 646), (408, 646)), 0), (p((492, 515), (500, 515), (500, 537), (492, 537), (492, 515)), 0), (p((539, 504), (565, 504), (565, 518), (539, 518), (539, 504)), 0),
       (p((478, 565), (478, 601)), 1), (p((505, 570), (522, 570), (522, 594), (505, 594), (505, 570)), 0), (p((605, 570), (630, 570), (630, 583), (605, 583), (605, 570)), 0), (p((615, 611), (641, 611), (641, 633), (615, 633), (615, 611)), 0), (p((700, 563), (700, 596), (762, 600)), 1), (p((813, 442), (813, 476), (850, 476)), 1), (p((850, 442), (850, 491), (955, 491)), 1)),
      (p((250, 480), (250, 640)), p((355, 470), (355, 650)), p((470, 450), (470, 655)), p((590, 440), (590, 655)), p((655, 435), (655, 655)), p((820, 500), (820, 655)), p((888, 500), (888, 655)), p((232, 590), (690, 590)), p((545, 535), (735, 535))),
      tuple(p((212, 500), (212, 540), (212, 480), (218, 560))), (), (('nose',), ('grip',), ('spine',)), 3.17, (3.74, .960), 900, 500, 420,
      'f-86 f86 f-86d sabre dog north american j47 fighter interceptor radar american usaf nose intake cockpit canopy pilot command',
      "The nose of the F-86D Sabre Dog: a black-box radar under the round nose cone, the air intake as a chin below it, and one very busy pilot behind. The forward fuel tank behind the seat comes with it. The rear end is the Sabre's own fuselage: attach the General Electric J47 in its cowled look, and the two make a whole aircraft without wings.",
      'grey', cuts=a+b, mouth=dict(lip=F_LIP, back=.75, area=.20))
    # ---- MiG-15
    c, C = shape(M_ROWS, M_HUMP, (0, .03, .10, .21, .40, .60, 1.0, 1.155, 1.40, 1.70, 2.0, 2.30, 2.66, 2.90, 3.09, 3.40, 3.76, 4.12)); p = px(174.8, 60, 457)
    D['mig15'] = Cockpit('Mikoyan-Gurevich MiG-15 Cockpit', 'postwar', 'ussr', 4.12, C,
      ((1.17, .115, M0), (1.70, .358, .655), (2.18, .368, .660), (2.66, .312, .680), (2.80, .270, None), (2.94, .205, None), (3.03, .140, None), (3.09, .045, None)),
      (1.17, .115, M0), (1.625, .118, .945), ((1.70, .358, .655), (1.695, .290, .815), (1.685, .185, .925), (1.68, .125, .963), (1.68, .062, .981), (1.68, 0, .987)),
      ((1.70, 0, .006), hoop(M_ROWS, M_HUMP, 2.0, .660, .004), hoop(M_ROWS, M_HUMP, 2.35, .668, .006), (2.655, .012)), (2.66, 3.09),
      ((p((95, 364), (95, 535)), 2), (p((95, 372), (240, 374), (400, 376), (527, 370)), 1), (p((245, 345), (245, 374)), 1), (p((247, 347), (365, 347), (380, 356), (398, 356), (400, 349), (527, 340)), 0), (p((527, 340), (527, 579)), 2), (p((527, 357), (780, 354)), 1),
       (p((95, 497), (125, 524), (240, 526), (425, 534), (522, 552)), 1), (p((527, 558), (780, 556)), 1), (p((431, 450), (436, 432), (455, 422), (500, 416), (620, 413), (780, 424)), 1), (p((431, 450), (436, 468), (455, 480), (500, 488), (640, 493), (780, 486)), 1), (p((490, 488), (490, 530), (517, 530), (517, 488)), 1),
       (p((640, 335), (650, 340), (702, 340), (707, 334)), 0)),
      (p((165, 380), (165, 522)), p((250, 382), (250, 524)), p((335, 382), (335, 528)), p((420, 380), (420, 530)), p((610, 365), (610, 410)), p((695, 365), (695, 415)), p((610, 500), (610, 555)), p((695, 498), (695, 555))),
      tuple(p((573, 344), (628, 367), (628, 534))), (), (('nose',), ('grip',), ('glassbrow',), ('mast', 2.99, .20, -.12), ('keel', (.27, .24, .20, -.470), (.32, .27, .22, -.545), (.42, .30, .23, -.590), (.62, .32, .24, -.638), (.90, .32, .24, -.665), (1.37, .31, .22, -.682), (1.80, .26, .17, -.688), (2.30, .18, .10, -.688))),
      1.76, (2.18, .820), 750, 780, 400,
      'mig mig-15 mig15 mig-17 mikoyan gurevich fagot fresco klimov rd-45 vk-1 fighter soviet russian vvs nose intake cockpit canopy pilot command',
      "The nose of the MiG-15: one big round intake split in the middle, the housing of the cannons under the chin, and a small, hard seat between the air ducts. The main fuel tank behind the pilot comes with it. The guns are left to you. The rear end is the MiG's own round fuselage: attach the RD-45F in its cowled look, or the VK-1F for the longer tail of a MiG-17.",
      'green', cuts=c, mouth=dict(lip=0, back=.62, inner=.345, wall=True, area=.30))
    # ---- Hunter
    x1 = 3.52; c, C = shape(H_ROWS, H_HUMP, (0, .012, .05, .10, .174, .28, .40, .55, .71, .92, 1.15, 1.40, 1.64, 2.0, 2.38, 2.65, 2.93, 3.25, x1, 3.85, 4.17, 4.51)); p = px(115.2, 0, 293)
    D['hunter'] = Cockpit('Hawker Hunter Cockpit', 'postwar', 'uk', 4.51, C,
      ((1.66, .185, H0), (2.38, .354, .548), (2.95, .354, .562), (x1, .345, .578)),
      (1.66, .185, H0), (2.205, .100, .965), ((2.38, .354, .548), (2.35, .335, .730), (2.305, .245, .885), (2.275, .155, .958), (2.255, .075, .992), (2.25, 0, 1.000)),
      ((2.38, 0, .006), (((2.62, .358, .553), (2.61, .345, .72), (2.60, .30, .87), (2.59, .22, .985), (2.585, .12, 1.055), (2.58, 0, 1.080)),), hoop(H_ROWS, H_HUMP, 2.93, .562, .006), hoop(H_ROWS, H_HUMP, 3.25, .572, .006), hoop(H_ROWS, H_HUMP, x1, .580, .010)), None,
      ((p((20, 271), (20, 316)), 1), (p((82, 248), (82, 315), (77, 336)), 1), (p((157, 230), (157, 352)), 1), (p((82, 263), (157, 251), (240, 245)), 0), (p((238, 233), (248, 280), (248, 358)), 1), (p((248, 327), (334, 330), (445, 333), (519, 337)), 1), (p((302, 330), (302, 362)), 1), (p((334, 330), (334, 362)), 1), (p((274, 231), (395, 228), (460, 226), (519, 217)), 1), (p((434, 187), (434, 222)), 2),
       (p((148, 330), (160, 327), (200, 327), (235, 334), (245, 340), (235, 342), (190, 340), (155, 335), (148, 330)), 0), (p((122, 343), (135, 338), (170, 341), (197, 347), (190, 351), (150, 348), (122, 343)), 0),
       (p((108, 272), (121, 272), (121, 279), (108, 279), (108, 272)), 0), (p((135, 267), (151, 267), (151, 283), (135, 283), (135, 267)), 0), (p((283, 308), (295, 308), (295, 318), (283, 318), (283, 308)), 0)),
      (p((120, 262), (120, 322)), p((200, 252), (200, 322)), p((290, 238), (290, 303)), p((345, 238), (345, 325)), p((400, 238), (400, 325)), p((460, 235), (460, 330)), p((90, 293), (240, 293)), p((255, 290), (515, 290)), p((275, 335), (275, 355)), p((400, 340), (400, 358))),
      tuple(p((115, 326), (260, 342), (421, 284), (378, 295))), (), (('nose',), ('grip',), ('spine',), ('glassbrow',)), 2.46, (2.96, .800), 800, 0, 420,
      'hawker hunter f.6 avon fighter british raf nose cockpit canopy pilot command',
      "The nose of the Hawker Hunter: a clean pointed cone, a thick curved windscreen and a hood that slides back over the spine. The troughs for its four cannons are marked under the floor; the guns are left to you. The air intakes sit in the wing roots, so put your own there. The rear end is the Hunter's own fuselage: a stretch of procedural fuselage carries it on to the Rolls-Royce Avon in its cowled look.",
      'grey', cuts=c, mouth=dict())
    return D
