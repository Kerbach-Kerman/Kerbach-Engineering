"""Lays the SPAD XIII pair over the three-view (spad13_3view.gif). Usage: python overlay_spad13.py TOOLKIT PARTS BENT_ENGINE.mu spad13_3view.gif OUT.png"""
import bpy,sys; sys.path.insert(0,sys.argv[1])
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np, math
P,ENG,GIF,OUT=sys.argv[2:6]; Z=2; S=333.3*Z
def tris(f,hide=()):
    o={}
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o[t.name]=[[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c,w,off)
    walk(Mu().read(f).obj,Matrix(),False); return o
# height 0 of the cockpit lies .13 below the propeller line
g=Image.open(GIF).convert('L'); side=g.crop((440,1380,1740,1960)); top=g.rotate(-.27,3,center=(552,3841),fillcolor=255).crop((440,3560,1740,4120))
E=tris(ENG,('Bare','AltCowl','StraightCowl','Blur')); C=tris(P+'/cockpit_spad13.mu')
def view(d,fx,fy,k):                                     # k: 0 side, 1 top
    d=d.resize((d.width*Z,d.height*Z),3); im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
    def put(T,x0,sg,c):
        T=sorted(T,key=lambda t:sum((abs(p.x) if k==0 else sg*p.y) for p in t))
        for t in T: D.polygon([(fx*Z+(x0-p.z)*S, fy*Z-(sg*p.y-.13*(sg<0) if k==0 else -p.x*sg)*S) for p in t],fill=c)
    c=1.55+.834
    put(C['Office'],c,-1,(150,110,80)); put(C['Canopy'],c,-1,(150,200,150)); put(C['Skin'],c,-1,(200,225,200)); put(C['Glass'],c,-1,(200,235,240))
    for n in ('Canopy','Office'): put([t for t in C[n] if min(-p.y for p in t)>.56],c,-1,(150,200,150) if n=='Canopy' else (150,110,80))
    put(E['LongPipe'],.775,1,(170,170,170)); put(E['Core'],.775,1,(170,170,170)); put(E['Blades'],.775,1,(225,225,225)); put(E['Hub'],.775,1,(245,210,160)); put(E['Cowl'],.775,1,(175,203,240)); put([t for t in E['Core'] if max(abs(p.x) for p in t)>.47],.775,1,(170,170,170))
    return Image.fromarray(np.minimum(np.array(im),np.array(d)[:,:,None]))
A,B=view(side,41/1.5,486/1.5,0),view(top,41/1.5,3841-3560,1)
o=Image.new('RGB',(A.width,A.height+B.height),'white'); o.paste(A,(0,0)); o.paste(B,(0,A.height)); o=o.resize((o.width*3//4,o.height*3//4),1); o.save(OUT); print(o.size)
