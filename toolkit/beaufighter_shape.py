"""Shape of the Beaufighter's nose with its cockpit, for the beaufighter line in cockpits.py. x = metres behind the tip of the nose, heights from the engines' propeller line.
Lengths, heights and the canopy are measured off a side profile (44.5 points a metre), widths off a three-view (68 points a metre), so good to two or three centimetres. No cross-sections were found:
the sections are ovals that pass through the front view's outline. The nose is hidden behind the engine in every side view, so its profile from the tip to the windscreen is an estimate that meets the front view."""
import math
# x, half width, height of the widest place, top, bottom, roundness below, above
_N = ((0, .008, .03, .038, .022, 2, 2), (.03, .110, .03, .145, -.090, 2, 2), (.10, .200, .03, .255, -.195, 2, 2), (.22, .300, .03, .375, -.305, 2.1, 2), (.40, .395, .02, .505, -.415, 2.3, 2), (.60, .472, .02, .612, -.500, 2.5, 2),
      (.96, .570, 0, .765, -.580, 2.9, 2.05), (1.22, .625, 0, .867, -.612, 3.2, 2.1), (1.50, .672, 0, 1.060, -.630, 3.5, 2.05))
def _at(x):
    """Smooth curve through the stations, drawn over the root of x because the tip is round."""
    T = [math.sqrt(s[0]) for s in _N]; t = math.sqrt(x); i = min(len(T)-2, max(j for j in range(len(T)) if T[j] <= t+1e-9)); h = T[i+1]-T[i]; u = (t-T[i])/h; o = []
    for c in range(1, 7):
        s = lambda j: 0 if not 0 <= j < len(T)-1 else (_N[j+1][c]-_N[j][c])/(T[j+1]-T[j]); m0 = (s(i-1)+s(i))/2 if i else s(0); m1 = (s(i)+s(i+1))/2 if i < len(T)-2 else s(i)
        o.append(_N[i][c]*(2*u**3-3*u*u+1)+m0*h*(u**3-2*u*u+u)+_N[i+1][c]*(3*u*u-2*u**3)+m1*h*(u**3-u*u))
    return (x, *o)
L = 2.80
BODY = (_N[0], *(_at(x) for x in (.008, .03, .10, .155, .22, .30, .40, .50, .60, .78, .96, 1.22, 1.36, 1.50)), (2.20, .700, 0, 1.344, -.645, 3.6, 1.95), (L, .712, 0, 1.344, -.650, 3.6, 1.95))
def side(up): return .70*(1-(up/1.344)**1.95)**(1/1.95)
SILL = ((1.22, .170, None), (1.30, .300, .795), (1.445, .455, .715), (1.66, .565, .645), (2.20, side(.62), .62), (2.204, side(.62), None))
F0, F1, F2 = ((1.22, .170, .841), (1.208, .09, .860), (1.204, 0, .866)), ((1.66, .170, 1.236), (1.66, .09, 1.262), (1.66, 0, 1.270)), ((2.20, .185, 1.300), (2.20, .09, 1.336), (2.20, 0, 1.346))
def _bow(a, b, x, k=.03): return ((x, *a), (x, (a[0]+b[0])/2+k, (a[1]+b[1])/2+k*.6), (x, *b))
_s, _bar = (side(.62), .62), (side(1.05)-.004, 1.05)
HOOD = ((1.66, ((.565, .645), (.365, 1.05), (.170, 1.236), (0, 1.270))), (2.20, (_s, _bar, (.185, 1.300), (0, 1.346))))
_low = [_bow((.455, .715), (.170, 1.043), 1.445, .035), _bow((.565, .645), (.365, 1.05), 1.66), _bow(_s, _bar, 2.20, .028)]
_up = [_bow((.365, 1.05), (.170, 1.236), 1.66, .012), _bow(_bar, (.185, 1.300), 2.20, .028)]
# flat front pane; two panes over the pilot's head; the lower side panes, one ahead of the upright and one behind it; the upper side pane above the long bar
PANES = ((F0, F1, (.034, .024, .026, 0), True, 'across'), (F1, F2, (.024, .034, .026, 0), True, 'across'),
         (((1.22, .170, .841), (1.2205, .170, .8415), (1.221, .170, .842)), ((1.30, .300, .795), (1.31, .250, .870), (1.32, .170, .932)), _low[0], _low[1], (.004, .016, .030, .018), True, 'both'), (_low[1], _low[2], (.016, .034, .030, .018), True, 'both'),
         (((1.445, .170, 1.043), (1.4455, .1702, 1.0435), (1.446, .1704, 1.044)), _up[0], _up[1], (.004, .034, .018, .020), True, 'both'))
def _loop(x0, x1, up, h): return [(x0, up), (x0+.05, up+h), (x1-.10, up+h*.7), (x1, up), (x1-.10, up-h*.7), (x0+.05, up-h), (x0, up)]
LINES = (([(.60, .611), (.60, -.499)], 2), ([(1.12, .824), (1.12, -.603)], 1), ([(2.25, 1.343), (2.25, -.645)], 2), ([(2.25, 1.03), (L, 1.03)], 1), ([(2.25, .62), (L, .62)], 0), ([(.60, .10), (2.25, .10)], 1), ([(1.68, .62), (1.68, -.62)], 1), ([(.60, -.38), (L, -.42)], 1),
         (_loop(.70, 1.20, -.455, .035), 0), ([(1.80, .52), (2.16, .52), (2.16, .22), (1.80, .22), (1.80, .52)], 0))
RIVETS = ([(.66, .35), (1.66, .38)], [(1.74, -.15), (2.20, -.15)], [(2.31, .35), (L-.05, .35)], [(2.31, -.15), (L-.05, -.15)], [(2.31, .85), (L-.05, .85)], [(2.31, 1.20), (L-.05, 1.20)], [(1.40, .60), (1.40, -.60)], [(1.96, .18), (1.96, -.62)], [(2.52, 1.30), (2.52, -.62)], [(.86, .70), (.86, -.55)], [(.68, -.15), (1.62, -.15)])
STUDS = tuple((x, u) for x, u in [(.575, v) for v in (-.40, -.24, -.08, .08, .24, .40, .54)]+[(1.84, .48), (2.12, .48), (1.84, .26), (2.12, .26)])
