"""Lays the outlines of the a6m2 cockpit and the fitted Sakae 12 over the three-view's side and top. Usage: overlay_a6m2.py OUT.jpg"""
import sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
import bpy, numpy as np
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
P='/tmp/W/KE/Parts/'; Z=6; S=97.8
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return o
# (d behind the spinner's tip, side, up)
E=[(n,[[(1.0-p.z-.082,p.x,p.y) for p in t] for t in T]) for n,T in tris('zfit.mu',('Bare','AltCowl','StraightCowl','Blur','Core','Cylinders','Blades'))]
C=[(n,[[(1.385-p.z+1.918,p.x,-p.y) for p in t] for t in T]) for n,T in tris('cockpit_a6m2.mu',('Office',))]
im=Image.open('/tmp/ref/a.png').convert('L')
def view(box,org,ax,rot=0,cen=None):
    g=im.rotate(rot,center=cen,resample=3,fillcolor=255) if rot else im
    g=g.crop(box).resize(((box[2]-box[0])*Z,(box[3]-box[1])*Z),3).convert('RGB'); a=np.asarray(g).astype(float)
    for objs,col in ((E,(255,150,40)),(C,(60,150,255))):
        for n,T in objs:
            m=Image.new('L',g.size); d=ImageDraw.Draw(m)
            for t in T: d.polygon([((org[0]+p[0]*S-box[0])*Z,(org[1]-p[ax]*S-box[1])*Z) for p in t],fill=255)
            k=np.asarray(m)[...,None]/255*(.30 if n!='Glass' else .22); a=a*(1-k)+np.array(col)*k*(1 if 1 else 0)
            e=np.asarray(m).astype(int); ed=(abs(np.diff(e,axis=0,prepend=0))+abs(np.diff(e,axis=1,prepend=0)))>0
            if n in('Cowl','Skin','Spinner','Canopy'): a[ed]=np.array(col)*.75
    return Image.fromarray(a.clip(0,255).astype('u1'))
s=view((170,1385,660,1610),(177.7,1521.2),2)
t=view((305,680,795,850),(325,763.5),1,48.5,(570,760))
o=Image.new('RGB',(s.width,s.height+t.height),'white'); o.paste(s,(0,0)); o.paste(t,(0,s.height)); o=o.resize((o.width*2//3,o.height*2//3),3); o.save(sys.argv[1],quality=92)
