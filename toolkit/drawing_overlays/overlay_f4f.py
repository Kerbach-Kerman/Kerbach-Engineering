import bpy,sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P='/tmp/W/KE/Parts/'; Z=2; S=246.06*Z; FX,TY=(288-.763*246.06)*Z,622.5*Z
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return o
H=('Bare','AltCowl','StraightCowl','ExtraCowl','Blur'); d=Image.open('/tmp/ref/cross.png').convert('L').crop((0,0,2480,920)); d=d.resize((d.width*Z,d.height*Z),3)
im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
def put(T,x0,sg,c):
    for t in T: D.polygon([(FX+(x0-p.z)*S, TY-(sg*p.y)*S) for p in t],fill=c)
C=dict(tris('cockpit_f4f.mu')); E=dict(tris('r18fit.mu',H)); X=2.15+2.271/2
put(E['Blades'],1.075,1,(225,225,225)); put(E['Core'],1.075,1,(225,225,225)); put(E['Hub'],1.075,1,(245,210,160)); put(E['Cowl'],1.075,1,(175,203,240))
put(C['Canopy'],X,-1,(150,200,150)); put(C['Skin'],X,-1,(200,225,200)); put(C['Glass'],X,-1,(200,235,240)); put([t for t in C['Canopy'] if min(-p.y for p in t)>.69],X,-1,(150,200,150))
a=np.minimum(np.array(im),np.array(d)[:,:,None]); o=Image.fromarray(a).crop((90*Z,270*Z,1400*Z,920*Z)); o.save('/tmp/W/ov.png'); print(o.size)
