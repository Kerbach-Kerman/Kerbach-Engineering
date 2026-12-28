"""Shape of the Sopwith Camel F.1's cockpit, for the camel line in cockpits.py. x = metres behind the seam in front of the cockpit, where the metal panels end: .5425 behind the real firewall and 1.10 behind the propeller hub's front, so exactly where the Clerget part ends. Heights from the propeller line.
Lengths, widths and heights measured off the dimensioned drawing of a captured Camel in Flight, 1918 (side view and plan), and the F.1 three-view on airwar.ru (side and front view, 133 points a metre), good to about a centimetre.
There is only one real cross-section, behind the tank; the swell of the side fairings between box and cowl is worked out from side view, plan and front view."""
import math
FW = .5425                                               # the real firewall is this far in front of x = 0
WIDE = ((0, .530), (.536, .450), (.92, .394), (1.26, .335), (1.87, .322))              # half width over the side fairings, by distance behind the firewall
BOX = ((0, .359), (.5425, .350), (1.26, .335), (1.87, .322))                            # half width of the wooden box
BELLY = ((0, .390), (.5425, .418), (1.10, .4275), (1.60, .422), (1.87, .4075))
TOP = ((0, .630), (.78, .630), (1.2175, .6300), (1.87, .535))
LONG = .3875                                             # the upper longerons run level
HUMP = ((.345, .3875), (.320, .440), (.288, .495), (.253, .550), (.222, .596), (.200, .617), (.168, .6265), (.090, .6295), (0, .632))      # deck over the guns' breeches: nearly flat on top; its height must keep growing to the crown, or the builder cannot place the rim on it
def table(T, x):
    for a, b in zip(T, T[1:]):
        if x <= b[0]: t = max(0, (x-a[0])/(b[0]-a[0])); return a[1]+(b[1]-a[1])*t
    return T[-1][1]
def section(x):
    """25 points (half width, up) from the belly over the lower corner, the 5th, to the crown; 17 to 25 are the deck."""
    f = x+FW; w, c, b, t = (table(T, f) for T in (WIDE, BOX, BELLY, TOP)); low = b-.0185; q = min(1, max(0, (f-.80)/.38)); q = q*q*(3-2*q); P = [(c*i/4, -b+.0185*(i/4)**3) for i in range(5)]
    for i in range(1, 12): u = i/12; z = -low+(LONG+low)*u; n = (z+low)/(LONG+low)*2-1; P.append((c+(w-c)*(1-n*n), z))
    for i, (y, z) in enumerate(HUMP): a = math.pi/2*i/8; r = (y*c/.345, LONG+(z-LONG)*(t-LONG)/(.630-LONG)); o = (c*math.cos(a) if i < 8 else 0, LONG+(t-LONG)*math.sin(a)); P.append(tuple(m+(n-m)*q for m, n in zip(r, o)))
    return tuple(P)
STATIONS = (0, .10, .19, .30, .42, .55, .675, .7175, .90, 1.10, 1.3275)
CUTS = tuple((x, section(x)) for x in STATIONS)
def body(x): f = x+FW; return x, max(p[0] for p in section(x)), 0, table(TOP, f), -table(BELLY, f), 4, 2.4
BODY = tuple(body(x) for x in (0, .30, .675, .90, 1.10, 1.3275))
# rim of the opening: straight across the top of the hump, down its sides almost to the longerons, up again behind the pilot
SILL = ((.226, .012, None), (.2275, .09, None), (.231, .17, None), (.240, None, .600), (.255, None, .545), (.278, None, .495), (.32, None, .462), (.42, None, .450), (.53, None, .458), (.59, None, .485), (.63, None, .525), (.655, None, .570), (.667, .13, None), (.672, .06, None), (.675, .012, None))
