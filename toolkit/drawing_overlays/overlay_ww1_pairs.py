"""Lays the Albatros, DH-4 and Bristol Fighter pairs, matched, over their side views. Usage: python overlay_ww1_pairs.py TOOLKIT PARTS RESEARCHDIR OUTPREFIX
PARTS holds the cockpits and fit_<engine>.mu from fit_preview.py; RESEARCHDIR the drawings albd5-1.gif, dh4-3.gif, f2b_3view_sections.png."""
import bpy, sys; sys.path.insert(0, sys.argv[1])
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P, R, OUT = sys.argv[2:5]
def tris(f, hide=()):
    o = {}
    def walk(m, up, off):
        t = m.transform; off = off or t.name in hide; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s = getattr(m, 'shared_mesh', None)
        if s and not off and hasattr(m, 'renderer') and not hasattr(m, 'collider'): v = [w@V(p) for p in s.verts]; o[t.name] = [[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c, w, off)
    walk(Mu().read(f).obj, Matrix(), False); return o
HIDE = ('Bare', 'AltCowl', 'StraightCowl', 'ExtraCowl', 'PlainHub', 'Blur')
# engine, cockpit, drawing, front of the hub on it (x, y), points a metre, engine's length and shift, flat end's height, cockpit's length, zoom, metres shown (x, x, up, down)
for eng, cock, pic, fx, fy, s, L, shift, ze, Lc, Z, box in (('mercedes_d3a', 'albatros', 'albd5-1.gif', 143.9, 1648, 126.8, 2.05, .07, -.12, 1.74, 4, (-.15, 4.1, 1.1, .85)), ('liberty', 'dh4', 'dh4-3.gif', 78, 766, 284, 2.05, 0, .14, 3.16, 2, (-.15, 5.45, 1.1, .8)), ('falcon', 'bristolf2b', 'f2b_3view_sections.png', 655, 1603, 316, 2.15, 0, .12, 2.15, 2, (-.15, 4.6, 1.0, .75))):
    x0, x1, up, dn = box; im = Image.open(f'{R}/{pic}').convert('L'); d = im.crop((round(fx+x0*s), round(fy-up*s), round(fx+x1*s), round(fy+dn*s))); ox, oy = fx-round(fx+x0*s), fy-round(fy-up*s); d = d.resize((d.width*Z, d.height*Z), 3); S = s*Z; a = Image.new('RGB', d.size, 'white'); D = ImageDraw.Draw(a)
    def put(T, X, zero, sg, c):
        for t in sorted(T, key=lambda t: sum(abs(p.x) for p in t)): D.polygon([(ox*Z+(X-p.z)*S, oy*Z-(sg*p.y+zero)*S) for p in t], fill=c)
    E, C = tris(f'{P}/fit_{eng}.mu', HIDE), tris(f'{P}/cockpit_{cock}.mu'); e, c = L/2-shift, L-shift+Lc/2
    for n, col in (('Core', (190, 190, 200)), ('Cylinders', (170, 170, 185)), ('Blades', (225, 225, 225)), ('Boss', (245, 210, 160)), ('Hub', (245, 210, 160)), ('Cowl', (175, 203, 240)), ('LongPipe', (150, 160, 180))): put(E.get(n, []), e, 0, 1, col)
    put(C['Office'], c, ze, -1, (170, 130, 95)); put(C['Skin'], c, ze, -1, (200, 225, 200)); put(C['Canopy'], c, ze, -1, (150, 200, 150))
    if eng == 'falcon': put(E['LongPipe'], e, 0, 1, (150, 160, 180))
    if eng == 'mercedes_d3a': put(E['Cylinders'], e, 0, 1, (170, 170, 185)); put(E['Cowl'], e, 0, 1, (175, 203, 240))
    Image.fromarray(np.minimum(np.array(a), np.array(d)[:, :, None])).save(f'{OUT}_{cock}.png')
