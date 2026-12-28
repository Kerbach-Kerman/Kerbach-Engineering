import bpy,sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P='/tmp/W/Parts/'; Z=2; S=490/3*Z; FX,TY=582*Z,342.5*Z
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return o
H=('Bare','AltCowl','StraightCowl','Blur'); d=Image.open('/mnt/project-files/kerbach-engineering/cockpit-research/8side.gif').convert('L').resize((3600,2560))
C=tris('cockpit_spitfire.mu')
for n in ('fit',):
    im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im); ex=[]; low={}
    for nm,T in C:
        for t in T: D.polygon([(FX+(1.335-p.z)*S, TY-(-p.y-.12)*S) for p in t],fill=(205,222,205))
    for nm,T in sorted(tris(f'merlin_{n}.mu',H),key=lambda q:{'Cylinders':2,'Cowl':1}.get(q[0],0)):
        for t in T: D.polygon([(FX+(-1.475-p.z)*S, TY-p.y*S) for p in t],fill={'Cylinders':(200,120,60),'Cowl':(170,200,240),'Spinner':(240,200,150),'Blades':(230,230,230)}.get(nm,(240,200,150)))
        if nm=='Cowl' : low=T
    a=np.minimum(np.array(im),np.array(d)[:,:,None]); Image.fromarray(a).crop((230,380,1800,1040)).save(f'/tmp/o_{n}.png')
f=Image.new('RGB',(1570,660))
for i,n in enumerate(('fit',)): f.paste(Image.open(f'/tmp/o_{n}.png'),(0,i*660))
f.save('/tmp/o.png')

import numpy as np
E=[(1.475-p.z,p) for n,T in tris('merlin.mu',H+('Cowl','Blades','Hub','Spinner')) for t in T for p in t]; print('engine from',min(x for x,_ in E),'to',max(x for x,_ in E))
