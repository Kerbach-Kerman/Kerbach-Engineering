"""Checks that the kerbals fit in a finished cockpit. Usage: python crew_check.py PARTSDIR id [id ...]; exit code 1 if a fault is found.
For every seat it puts a head of a kerbal's size (crew_fit.py) and a simple body where Crew.cs will put them, and reports a head or body that comes through the skin, the glass or the frames, two kerbals inside each other,
and a number of seats, places and crew that doesn't agree. A body inside its own seat is normal and not reported. It does not replace a look in KSP."""
import sys, re, math
import crew_fit as c
from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree
def body(n=20):
    P = [(.17*math.sin(math.pi*j/n)*math.cos(2*math.pi*i/n), -.42+.21*math.cos(math.pi*j/n), -.09+.13*math.sin(math.pi*j/n)*math.sin(2*math.pi*i/n)) for j in range(n+1) for i in range(n)]
    return P, [t for j in range(n) for i in range(n) for p, q in [(j*n+i, j*n+(i+1) % n)] for t in ((p, q, q+n), (p, q+n, p+n))]
def check(d, id):
    c.SPARE = 0.; out, _ = c.read(f'{d}/cockpit_{id}.mu', Matrix()); _, place = c.read(f'{d}/cockpit_iva_{id}.mu', c.HANG); s = open(f'{d}/../Spaces/cockpit_iva_{id}.cfg').read(); bad = []
    seats = re.findall(r'seatTransformName\s*=\s*(\S+)', s); at = [tuple(map(float, x.split(','))) for x in re.findall(r'kerbachCrewPlace = (.*)', s)]; crew = int(re.search(r'CrewCapacity\s*=\s*(\d+)', open(f'{d}/cockpit_{id}.cfg').read())[1])
    if not len(seats) == len(at) == crew: bad.append(f'{len(seats)} seats, {len(at)} places, CrewCapacity {crew}')
    figures = []; shell = {n: c.tree([m]) for n, m in out.items() if n in ('Skin', 'Glass', 'Canopy')}
    for q, (up, ahead) in zip(seats, at):
        p = place[q].translation; e = min((w.translation for n, w in place.items() if n.startswith('Eyes')), key=lambda e: (e-p).length); way = 1 if (place[q].to_3x3()@V((0, 1, 0))).z > 0 else -1
        put = lambda P, T: BVHTree.FromPolygons([(e.x+x*way, e.y-up-y, e.z+way*(ahead+z)) for x, y, z in P], T); f = {'head': put(*c.head()), 'body': put(*body())}; figures.append((q, f))
        bad += [f'{q}: the {k} comes through {n}' for k, b in f.items() for n, t in shell.items() if b.overlap(t)]
    bad += [f'{a} and {b} are inside each other' for i, (a, f) in enumerate(figures) for b, g in figures[i+1:] if any(x.overlap(y) for x in f.values() for y in g.values())]
    print(id, f'{crew} kerbals:', '; '.join(bad) or 'all fit'); return bad
if __name__ == '__main__': sys.exit(any([check(sys.argv[1], i) for i in sys.argv[2:]]))
