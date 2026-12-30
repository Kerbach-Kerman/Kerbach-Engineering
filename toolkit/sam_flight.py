"""Rough check of the flight values in sams.py: flies a missile in two dimensions with BDArmory Plus 1.13.1's own lift and drag curves and torque limit.
Usage: python sam_flight.py [missile ...]. Left out: how fast the body swings round, the third dimension, Ferram, radar and fuze. Good for speed, reach and turning ability, not for hit chances."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from sams import SAMS
LIFT, DRAG, G = .25, 6, 9.81                                                # BDArmory's global multipliers
def curve(P):
    x = np.linspace(0, 90, 901); y = []
    for v in x:
        for (a, ya, _, ta), (b, yb, tb, _) in zip(P, P[1:]):
            if v <= b: h = b-a; t = (v-a)/h; y.append((2*t**3-3*t*t+1)*ya+(t**3-2*t*t+t)*h*ta+(-2*t**3+3*t*t)*yb+(t**3-t*t)*h*tb); break
    return np.array(y)
CL = curve([(0, 0, .04375, .04375), (8, .35, .04801, .04801), (30, 1.5, 0, 0), (65, .6, 0, 0), (90, .7, 0, 0)])
CD = curve([(0, .00215, 0, 0), (5, .00285, .0002775, .0002775), (30, .01, .000214, .01115), (55, .3, .008434, .008434), (90, .5, .005714, .005714)])
def two(v): k = [float(x) for x in str(v).split(',')]; return k[0], k[-1]
def fly(b, far, high, closing=150, dt=.02):
    """Target starts far m away at a height of high m and flies towards the launcher. Returns nearest pass, time, top speed, speed at the pass, hardest turn in g."""
    a = math.radians(b.get('pitch', 90)); p = np.array([0., 3.]); v = np.array([math.cos(a), math.sin(a)]); q = np.array([float(far), float(high)]); u = np.array([-float(closing), 0.]); t = 0; best = 1e9; top = pull = 0; cr = b.get('cruise', (0, 0, 0))
    while t < b['burn']+cr[1]+30:
        i = int(t >= b['burn'] and 'cruise' in b); s = math.hypot(*v); n = v/s; rho = 1.225*math.exp(-max(p[1], 0)/8000); dyn = .5*rho*s*s; S, D, T = two(b['lift'])[i], two(b['drag'])[i], two(b['torque'])[i]
        m = (b['kg']-b['fuel']*min(1, t/b['burn'])-(i and b['booster_kg']+cr[2]*min(1, (t-b['burn'])/cr[1])))/1000; F = b['thrust'] if t < b['burn'] else cr[0] if t < b['burn']+cr[1] else 0
        r = q-p; gap = math.hypot(*r)
        if gap < best: best, hit = gap, (t, s)
        elif gap > best+300 and t > 8: break
        if p[1] < 0: break
        ang = 0.
        want = None
        if t > b['wait']:                                                   # proportional navigation, as an aim point ahead of the missile
            w = u-v; rate = (r[0]*w[1]-r[1]*w[0])/(r@r); perp = np.array([-n[1], n[0]]); acc = 4*max(-(r@w)/gap, 0)*rate; lead = min(max(gap/max(s, 1), 0), 8); aim = lead*v+.5*lead**2*acc*perp; 
            if gap > b.get('final', 1e9): c = max(s, b['speed'])*n; k = -(r@r)/((u-c)@r); aim = r+u*(min(k, 8) if k > 0 else 8)              # aamlead: straight at a point up to 8 s ahead of the target
            ang = math.atan2(n[0]*aim[1]-n[1]*aim[0], n@aim)
            if b.get('glimit') and gap <= b.get('final', 1e9): g = min(abs(acc)/G, b['glimit']); want = math.copysign((g+min(.15*g, 2))*G, acc)      # with a gLimit BDArmory picks the angle that gives the commanded pull
        lim = b['aoa']                                                      # the torque has to hold the lift, which works 1 m behind the middle
        while lim > .5 and dyn*S*LIFT*CL[int(lim*10)]*math.cos(math.radians(lim))+dyn*D*DRAG*CD[int(lim*10)]*math.sin(math.radians(lim)) > .9*T: lim -= .5
        if want is not None: ang = math.copysign(next((k/10 for k in range(int(lim*10)) if dyn*S*LIFT*CL[k]+F*math.sin(math.radians(k/10)) >= abs(want)*m), lim), want); ang = math.radians(ang)
        al = max(-lim, min(lim, math.degrees(ang))); k = int(abs(al)*10); side = np.array([-n[1], n[0]])*math.copysign(1, al); al_ = math.radians(al)
        nose = n*math.cos(al_)+np.array([-n[1], n[0]])*math.sin(al_); L = dyn*S*LIFT*CL[k]; f = F*nose+L*side-dyn*D*DRAG*CD[k]*n; pull = max(pull, L/m/G)
        v = v+dt*(f/m+np.array([0, -G])); p = p+dt*v; q = q+dt*u; t += dt; top = max(top, s)
    return best, *hit, top, pull
if __name__ == '__main__':
    for name in sys.argv[1:] or SAMS:
        b = SAMS[name]; print(name, 'km away, km high: nearest pass m, seconds, speed there, top speed, hardest turn g')
        for far in (4000, 8000, 15000, 25000, b['far']):
            for high in (500, 1500, 3000, 5000, 8000): r = fly(b, far, high); print(f'  {far/1000:5.0f} {high/1000:4.1f}: {r[0]:7.0f} {r[1]:6.0f} {r[2]:6.0f} {r[3]:6.0f} {r[4]:6.1f}')
