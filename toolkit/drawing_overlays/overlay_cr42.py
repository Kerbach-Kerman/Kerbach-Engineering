"""Lays the CR.42 pair over the three-view (cr42_3view.gif). Usage: python overlay_cr42.py TOOLKIT PARTS BENT_ENGINE.mu cr42_3view.gif OUT.png"""
import bpy,sys; sys.path.insert(0,sys.argv[1])
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np, math
P,ENG,GIF,OUT=sys.argv[2:6]; Z=4; S=121.9*Z
def tris(f,hide=()):
    o={}
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o[t.name]=[[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c,w,off)
    walk(Mu().read(f).obj,Matrix(),False); return o
g=Image.open(GIF).convert('L'); a=math.degrees(math.atan2(1415-688,1027-338))
side=g.crop((85,1550,785,1880)); top=g.rotate(a,3,center=(338,688),fillcolor=255).crop((330,560,1030,816))
E=tris(ENG,('Bare','AltCowl','StraightCowl','Blur')); C=tris(P+'/cockpit_cr42.mu')
def view(d,fx,fy,k):                                     # k: 0 side, 1 top
    d=d.resize((d.width*Z,d.height*Z),3); im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
    def put(T,x0,sg,c):
        T=sorted(T,key=lambda t:sum((abs(p.x) if k==0 else sg*p.y) for p in t))
        for t in T: D.polygon([(fx*Z+(x0-p.z)*S, fy*Z-(sg*p.y if k==0 else -p.x*sg)*S) for p in t],fill=c)
    c=1.90+1.525
    put(C['Office'],c,-1,(150,110,80)); put(C['Canopy'],c,-1,(150,200,150)); put(C['Skin'],c,-1,(200,225,200)); put(C['Glass'],c,-1,(200,235,240))
    for n in ('Canopy','Office'): put([t for t in C[n] if min(-p.y for p in t)>.72],c,-1,(150,200,150) if n=='Canopy' else (150,110,80))
    put(E['Core'],.95,1,(170,170,170)); put(E['Blades'],.95,1,(225,225,225)); put(E['Hub'],.95,1,(245,210,160)); put(E['Cowl'],.95,1,(175,203,240)); put([t for t in E['Core'] if max(math.hypot(p.x,p.y) for p in t)>.62],.95,1,(170,170,170))
    return Image.fromarray(np.minimum(np.array(im),np.array(d)[:,:,None]))
A,B=view(side,97.25-85,1734.3-1550,0),view(top,8,688-560,1)
o=Image.new('RGB',(A.width,A.height+B.height),'white'); o.paste(A,(0,0)); o.paste(B,(0,A.height)); o=o.resize((o.width//2*1,o.height//2*1),1); o.save(OUT); print(o.size)
