"""The Fiat A.74's cowls: shapes, and where each piece lies on their own picture kerbach_a74_cowl.png. Used by a74.py (model) and a74_cowl_sheet.py (paint). First radial made like merlin_cowl.py.
x = metres behind the spinner's tip, L = the flat end. Measured off the CR.42 three-view on airwar.ru (122 points a metre, good to about a centimetre).
The skin is painted true to scale: along the engine, and round it from the crown down. Left and right share one half."""
from v12kit import *
L, X0, XR, XF, TAIL = 1.90, .517, 1.50, 1.67, 3.55       # flat end, lip, front edge of the skin behind the flaps (hidden under them), where the flare to the round end starts, tip of the nacelles
RB = .605                                               # radius of the round end
PROF = [(X0, .468), (.525, .478), (.545, .488), (.589, .508), (.66, .546), (.732, .576), (.79, .592), (.818, .597), (.855, .602), (.95, .604), (1.10, .604), (1.283, .604), (1.315, .604), (1.52, .602)]      # the cowl itself is round
FLAPS = [-39.6+18.6*i for i in range(6)]                # edges of the five cowl flaps a side, degrees up from the horizontal
KEEL = .70                                              # the intake's fairing runs on along the belly as far as the cockpit's section
STEPS = ((0, 1), (3.75, .995), (7.5, .97), (9.5, .83), (11.5, .56), (13.3, .25), (15, 0))      # its shape across: degrees from the lowest line, share of its depth
def ease(t): t = min(1, max(0, t)); return t*t*(3-2*t)
def lerp(a, b, t): return a+(b-a)*t
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: return lerp(a[1], b[1], max(0, (x-a[0])/(b[0]-a[0])))
    return T[-1][1]
def cowl_r(x): return table(PROF, x)
def ring(x): r = cowl_r(x); return [(r*math.cos(math.radians(7.5*j)), r*math.sin(math.radians(7.5*j))) for j in range(48)]
def flare(x):
    """Skin behind the flaps: round, with the fairing under the belly, which the round flat end swallows."""
    t = ease((x-XF)/(L-XF)); r = lerp(lerp(.584, .589, (x-XR)/(XF-XR)), RB, t); P = []
    for j in range(48): a = 7.5*j; q = r+(KEEL-.002-r)*(1-t)*table(STEPS, abs(a-270)); P.append((q*math.cos(math.radians(a)), q*math.sin(math.radians(a))))
    return P
def tail(lift):
    """Section of a nacelle; lift = height of the tail tip: .27 keeps the top straight and sweeps the belly up, 0 is straight."""
    def sec(x):
        t = max(0, (x-1.72)/(TAIL-1.72)); h = RB*math.sqrt(max(0, 1-t**2.3))*(1-.12*t) if t else RB-.018*max(0, (1.66-x)/.16)**2
        return [(h*math.cos(math.radians(7.5*j)), lift*t**1.6+h*math.sin(math.radians(7.5*j))) for j in range(48)]
    return sec

# ---- the picture: rows run along the engine
SIZE_M, PX = 2048, 400                                  # pixels a metre
RECT = dict(cowl=(10, 10, 780, round((L-X0)*PX)), nacelle=(806, 10, 770, round((TAIL-XR)*PX)), end=(10, 600, 500, 500))
START = dict(cowl=X0, nacelle=XR)
SWATCH_M = 'iron black dark steel paint'.split()
RECT.update({n: (1590+(i % 3)*150, 10+i//3*150, 120, 120) for i, n in enumerate(SWATCH_M)})
def uv(name, px, py): x, y, w, h = RECT[name]; return (x+min(w, max(0, px)))/SIZE_M, 1-(y+min(h, max(0, py)))/SIZE_M
def on(x, a, r=None): return uv('cowl', (r or .604)*math.radians(abs((a-90+180) % 360-180))*PX, (x-X0)*PX)      # a place on the cowl by its angle: 0 right, 90 crown
def down(P):
    """Distance from the crown round to each point of a 48-point section, metres."""
    d = [0]*48
    for s in (1, -1):
        for k in range(1, 25): a, b = P[(12+s*(k-1)) % 48], P[(12+s*k) % 48]; d[(12+s*k) % 48] = max(d[(12+s*k) % 48], d[(12+s*(k-1)) % 48]+math.dist(a, b))
    return d
class Skin(Mesh):                                        # like Mesh, but its plain colours come from the cowls' picture
    @staticmethod
    def sw(n, u, t): return uv(n, 120*min(1, max(0, u)), 120*min(1, max(0, t)))
    def wrap(w, name, X, sec):
        for x0, x1 in zip(X, X[1:]):
            A, B = sec(x0), sec(x1); a, b = down(A), down(B); P = lambda x, d: uv(name, d*PX, (x-START[name])*PX)
            for j in range(48): k = (j+1) % 48; w.quad([pt(w, x0, *A[j]), pt(w, x1, *B[j]), pt(w, x1, *B[k]), pt(w, x0, *A[k])], [P(x0, a[j]), P(x1, b[j]), P(x1, b[k]), P(x0, a[k])])
def patch(name): x, y, w, h = RECT[name]; return x/SIZE_M, (x+w)/SIZE_M, 1-y/SIZE_M, 1-(y+h)/SIZE_M
