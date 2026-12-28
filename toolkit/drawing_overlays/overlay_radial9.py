"""Lays the Bulldog, P-12E, I-16, Hs 123 and Gladiator pairs over their three-views, side view above plan. Usage: python overlay_radial9.py TOOLKIT PARTS BENT_ENGINE.mu ENGINE DRAWINGS OUT.png
DRAWINGS holds the airwar.ru pictures named in D; places (tip of the spinner, tilt) and scales were read off them."""
import sys, math; sys.path.insert(0, sys.argv[1])
import bpy, numpy as np
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import radial9_shapes as rs
P, ENG, NAME, DR, OUT = sys.argv[2:7]; g = rs.ENGINES[NAME]; id = g['cockpit']; L = g['L']; Lc = rs.BODY[id][-1][0]-L; Z = 3
# picture, points a metre, side view: tip and tilt; plan: picture already turned level, tip
D_ = dict(bulldog=('fww2_bulldog_bulldog-1', 113.6, (175, 1642, 0), 'top_bulldog', (509, 778)), p12e=('fww1_p12_p12-2', 117, (197, 1541, 0), 'top_p12', (416, 754)), i16=('fww2_i16-24_i16-24-1', 147.7, (235, 1572, 15.5), 'top_i16', (480, 731)),
          hs123=('aww2_hs123_hs123-1', 107.3, (169, 1830, 0), 'top_hs', (420, 742)), gladiator=('fww2_sgladiator_sgladiator-1', 115.6, (129, 1721, 0), 'top_glad', (446, 776)))[id]
def tris(f, hide=()):
    o = {}
    def walk(m, up, off):
        t = m.transform; off = off or t.name in hide; w = up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s = getattr(m, 'shared_mesh', None)
        if s and not off and hasattr(m, 'renderer') and not hasattr(m, 'collider'): v = [w@V(p) for p in s.verts]; o[t.name] = [[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c, w, off)
    walk(Mu().read(f).obj, Matrix(), False); return o
E, C = tris(ENG, ('Bare', 'AltCowl', 'StraightCowl', 'Blur')), tris(f'{P}/cockpit_{id}.mu')
def view(pic, tip, tilt, top):
    S = D_[1]; g_ = Image.open(f'{DR}/{pic}.gif').convert('L')
    if tilt: g_ = g_.rotate(tilt, 3, center=tip, fillcolor=255)
    x0, x1 = -.25, max(4.6, L+Lc+.25); u0, u1 = (-1.05, 1.25) if not top else (-.85, .85); d = g_.crop((round(tip[0]+x0*S), round(tip[1]-u1*S), round(tip[0]+x1*S), round(tip[1]-u0*S))); d = d.resize((d.width*Z, d.height*Z), 3); K = S*Z; im = Image.new('RGB', d.size, 'white'); A = ImageDraw.Draw(im)
    def put(T, c0, sg, c):
        for t in sorted(T, key=lambda t: sum((abs(p.x) if not top else sg*p.y) for p in t)):
            n = (t[1]-t[0]).cross(t[2]-t[0]); n = n.normalized() if n.length > 1e-12 else V((0, 0, 1)); l = .80+.2*abs(n.x if not top else n.y); A.polygon([((c0-p.z-x0)*K, (u1-(sg*p.y if not top else p.x))*K) for p in t], fill=tuple(int(q*l) for q in c))
    c = L+Lc/2; e = L/2
    put(C['Office'], c, -1, (170, 130, 95)); put(C['Skin'], c, -1, (198, 228, 198)); put(C['Glass'], c, -1, (205, 238, 245)); put(C['Canopy'], c, -1, (150, 200, 150))
    put(E['Blades'], e, 1, (225, 225, 225)); put(E['Core'], e, 1, (190, 190, 190)); put(E['Cylinders'], e, 1, (190, 190, 190)); put(E['Hub'], e, 1, (248, 214, 165)); put(E['Cowl'], e, 1, (175, 203, 240)); NAME == 'jupiter7' and put([t for t in E['Cylinders'] if max(math.hypot(p.x, p.y) for p in t) > .5], e, 1, (190, 190, 190))
    return Image.fromarray(np.minimum(np.array(im), np.array(d)[:, :, None]))
A, B = view(D_[0], D_[2][:2], D_[2][2], False), view(D_[3], D_[4], 0, True); o = Image.new('RGB', (A.width, A.height+B.height), 'white'); o.paste(A, (0, 0)); o.paste(B, (0, A.height)); o.save(OUT); print(o.size)
