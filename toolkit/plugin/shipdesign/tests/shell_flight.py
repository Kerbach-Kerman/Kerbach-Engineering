"""How long ship guns' shells fly, and how steeply the gun points: python3 shell_flight.py. Air resistance grows with the square of the speed and is fitted to each gun's published longest range; the air thins by a factor e every 8 km.
An estimate outside BDArmory, whose own air resistance may differ. life: BDArmory keeps a shell for maxTargetingRange / speed * 1.1 seconds (read in its code by the owner's side), so the last column is the maxTargetingRange that lets it arrive, with a fifth to spare."""
import math
# m/s, longest range in m at degrees of elevation: navweaps.com, see docs/research/ship-gun-figures.md
GUNS = {'American 127 mm, 38 calibers': (792, 16642, 43.3), 'Japanese 127 mm, 50 calibers': (915, 18380, 45), 'British 120 mm, 45 calibers': (808, 15545, 40), 'British 102 mm, 45 calibers': (811, 18150, 45), 'German 150 mm, 48 calibers': (835, 21950, 30)}
def fly(v, up, drag, step=.02):
    a = math.radians(up); x = y = t = 0; u, w = v*math.cos(a), v*math.sin(a)
    while y >= 0 and t < 200:
        f = drag*math.exp(-y/8000)*math.hypot(u, w); u -= f*u*step; w -= (9.81+f*w)*step; x += u*step; y += w*step; t += step
    return x, t
def solve(good, a, b):                                  # good(a) is true, good(b) false
    for _ in range(36): m = (a+b)/2; a, b = (m, b) if good(m) else (a, m)
    return a
if __name__ == '__main__':
    for name, (v, far, at) in GUNS.items():
        drag = solve(lambda k: fly(v, at, k)[0] > far, 1e-7, 1e-3); print(name)
        for r in (4000, 8000, 12000):
            up = solve(lambda e: fly(v, e, drag)[0] < r, .05, at); t = fly(v, up, drag)[1]; print(f'  {r/1000:4.0f} km: {up:4.1f} degrees, {t:4.1f} s, maxTargetingRange {math.ceil(t*1.2*v/1.1/500)*500}')
