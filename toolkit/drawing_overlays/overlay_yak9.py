import bpy,sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P='/tmp/W/KE/Parts/'; Z=4; S=119.67*Z; FX,TY=61.5*Z,220.2*Z
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return o
H=('Bare','AltCowl','StraightCowl','Blur','Core'); d=Image.open('/tmp/ref/k/4s.jpg').convert('L').crop((0,0,1174,480)); d=d.resize((d.width*Z,d.height*Z),3)
im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
def put(T,x0,y0,sg,c):
    for t in T: D.polygon([(FX+(x0-p.z)*S, TY-(sg*p.y+y0)*S) for p in t],fill=c)
C=dict(tris('cockpit_yak9.mu')); E=dict(tris('vkfit.mu',H))
put(C['Canopy'],2.5+1.355,-.125,-1,(150,200,150)); put(C['Skin'],2.5+1.355,-.125,-1,(200,225,200)); put(C['Glass'],2.5+1.355,-.125,-1,(200,235,240))
for t in C['Canopy']:
    if min(-p.y for p in t)>.45: put([t],2.5+1.355,-.125,-1,(150,200,150))
put(E['Blades'],1.25,0,1,(225,225,225)); put(E['Cylinders'],1.25,0,1,(215,140,90)); put(E['Spinner'],1.25,0,1,(245,210,160)); put(E['Cowl'],1.25,0,1,(175,203,240))
for t in E['Cylinders']:
    if max(abs(p.x) for p in t)>.43: put([t],1.25,0,1,(215,140,90))
a=np.minimum(np.array(im),np.array(d)[:,:,None]); o=Image.fromarray(a).crop((30*Z,120*Z,720*Z,345*Z)); o.save('/tmp/W/ov.png'); print(o.size)
