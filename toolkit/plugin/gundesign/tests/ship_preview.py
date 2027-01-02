"""Draws ships' gun mounts without KSP or Blender. Usage: python ship_preview.py DUMP.json OUT.png     (DUMP.json from: guns.sh MANAGED DUMP.json ships "DESIGN" ...)
AIM="0;40;85": how far up each one aims, degrees. TURN=-55: from where it is seen, degrees round it."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw
D = json.load(open(sys.argv[1])); aims = [float(a) for a in os.environ.get('AIM', '0').split(';')]; turn = math.radians(float(os.environ.get('TURN', '-50'))); S = 2; W, H = 640*S, 420*S; C = 3
COLOR = [(92, 98, 103), (132, 141, 148), (92, 98, 103), (34, 36, 38), (92, 98, 103), (104, 110, 114), (34, 36, 38)]; rows = -(-len(D)//C); sheet = Image.new('RGB', (W*min(C, len(D)), H*rows), (226, 231, 234)); ink = ImageDraw.Draw(sheet)
eye = np.array([math.sin(turn)*.92, .38, math.cos(turn)*.92]); eye /= np.linalg.norm(eye); right = np.cross((0, 1, 0), eye)*-1; right /= np.linalg.norm(right); up = np.cross(eye, right)*-1; up = up if up[1] > 0 else -up; sun = np.array([-.5, .8, .45]); sun = sun/np.linalg.norm(sun)
for i, one in enumerate(D):
    a = math.radians(aims[i % len(aims)]); pivot = np.array(one['pivot']); depth = np.full((H, W), -1e9); pic = np.array(sheet.crop((0, 0, 1, 1))).repeat(H, 0).repeat(W, 1).astype(float); scale = W/10.5
    for k, part in enumerate(one['parts']):
        v = np.array(part['v']).reshape(-1, 3); n = np.array(part['n']).reshape(-1, 3)
        if not len(v): continue
        if k > 3: R = np.array([[1, 0, 0], [0, math.cos(a), math.sin(a)], [0, -math.sin(a), math.cos(a)]]); v = v@R.T+pivot; n = n@R.T
        p = np.stack([v@right*scale+W*.5+W*.12*(1 if right[2] < 0 else -1), H*.80-v@up*scale, v@eye], 1)
        for t in part['t']:
            q = p[t]; u = np.cross(v[t[1]]-v[t[0]], v[t[2]]-v[t[0]])
            if u@eye <= 0: continue          # seen from behind: as in the game, nothing shows
            x0, x1, y0, y1 = max(0, int(q[:, 0].min())), min(W-1, int(q[:, 0].max())+1), max(0, int(q[:, 1].min())), min(H-1, int(q[:, 1].max())+1); d = (q[1, 1]-q[2, 1])*(q[0, 0]-q[2, 0])+(q[2, 0]-q[1, 0])*(q[0, 1]-q[2, 1])
            if x1 < x0 or y1 < y0 or abs(d) < 1e-9: continue
            Y, X = np.mgrid[y0:y1+1, x0:x1+1]; b0 = ((q[1, 1]-q[2, 1])*(X-q[2, 0])+(q[2, 0]-q[1, 0])*(Y-q[2, 1]))/d; b1 = ((q[2, 1]-q[0, 1])*(X-q[2, 0])+(q[0, 0]-q[2, 0])*(Y-q[2, 1]))/d; b2 = 1-b0-b1; z = b0*q[0, 2]+b1*q[1, 2]+b2*q[2, 2]; on = (b0 >= 0) & (b1 >= 0) & (b2 >= 0) & (z > depth[y0:y1+1, x0:x1+1])
            light = .45+.6*np.clip((b0[..., None]*n[t[0]]+b1[..., None]*n[t[1]]+b2[..., None]*n[t[2]])@sun, 0, 1); depth[y0:y1+1, x0:x1+1][on] = z[on]; pic[y0:y1+1, x0:x1+1][on] = (light[..., None]*COLOR[k])[on]
    sheet.paste(Image.fromarray(np.clip(pic, 0, 255).astype('u1')), (i % C*W, i//C*H)); w = dict(x.split(':') for x in one['text'].split()); ink.text((i % C*W+14*S, i//C*H+10*S), f"{w['cal']} mm x {w['nx']}, {w['house']}, up {aims[i % len(aims)]:.0f}", fill=(40, 46, 50), font_size=17*S)
sheet.resize((sheet.width//S, sheet.height//S), Image.LANCZOS).save(sys.argv[2])
