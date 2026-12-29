"""ov.py sbd|p51 [engine]: side silhouettes over the drawing"""
import sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
import bpy
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P='/tmp/B/KE/Parts/'; R='/mnt/project-files/kerbach-engineering/cockpit-research/'; Z=3
C={'sbd':('sbd5_3view.gif',65.1,666,170,-.13,0,(-2.1,3.9,-1.2,1.45)),'p51':('p51k_3view.gif',104.4,69,1563,2.75,-.12,(-.1,6.1,-1.25,1.05))}
id=sys.argv[1]; f,S,ox,oy,J,ZE,(x0,x1,z0,z1)=C[id]; S*=Z; ox*=Z; oy*=Z
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return o
d=Image.open(R+f).convert('L'); d=d.resize((d.width*Z,d.height*Z),3); im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
T=tris(f'cockpit_{id}.mu'); top=max(p.z for n,t in T for q in t for p in q); COL={'Skin':(175,215,175),'Glass':(190,215,240),'Canopy':(250,190,120),'Office':(225,225,225)}
print({n:len(t) for n,t in T}, 'length', top-min(p.z for n,t in T for q in t for p in q))
for n in ('Office','Glass','Skin','Canopy'):
    for nm,t in T:
        if nm==n:
            for q in t: D.polygon([(ox+(J+top-p.z)*S, oy-(-p.y+ZE)*S) for p in q],fill=COL[n])
if len(sys.argv)>2:
    e,hide,off,zoff,flip=eval(sys.argv[2])
    for nm,t in tris(e,hide):
        for q in t: D.polygon([(ox+(off-p.z)*S, oy-(flip*p.y+zoff)*S) for p in q],fill={'ExtraCowl':(175,200,245),'Blades':(235,235,235)}.get(nm,(245,215,160)))
a=np.minimum(np.array(im),np.array(d)[:,:,None]); g=Image.fromarray(a).crop((int(ox+x0*S),int(oy-z1*S),int(ox+x1*S),int(oy-z0*S))); g.thumbnail((1800,1800),3); g.save(f'/tmp/W/ov_{id}.png')
