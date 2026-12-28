"""Lays the Dr.I pair over the three-view (dr1_3view.gif). Usage: python overlay_dr1.py TOOLKIT PARTS BENT_ENGINE.mu dr1_3view.gif OUT.png"""
import bpy,sys; sys.path.insert(0,sys.argv[1])
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np, math
P,ENG,GIF,OUT=sys.argv[2:6]; Z=4; S=156.5*Z
def tris(f,hide=()):
    o={}
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o[t.name]=[[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c,w,off)
    walk(Mu().read(f).obj,Matrix(),False); return o
g=Image.open(GIF).convert('L'); a=math.degrees(math.atan2(950-295,968-320))
side=g.crop((130,1580,560,1880)); FX,FY=110,100; top=g.rotate(a,3,center=(380,835),fillcolor=255).crop((375,735,805,935))      # propeller line level, nose to the left
E=tris(ENG,('Bare','AltCowl','StraightCowl','Blur','CylBlur')); C=tris(P+'/cockpit_dr1.mu')
def view(d,fx,fy,k):                                     # k: 0 side, 1 top
    d=d.resize((d.width*Z,d.height*Z),3); im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
    def put(T,x0,sg,c):
        T=sorted(T,key=lambda t:sum((abs(p.x) if k==0 else sg*p.y) for p in t))
        for t in T: D.polygon([(fx*Z+(x0-p.z)*S, fy*Z-(sg*p.y if k==0 else -p.x*sg)*S) for p in t],fill=c)
    c=.33+.985
    put(C['Office'],c,-1,(150,110,80)); put(C['Canopy'],c,-1,(150,200,150)); put(C['Skin'],c,-1,(200,225,200)); None
    e=.33-.51                                                       # middle of the engine's model, x counted from the real firewall
    for n,q in (('Cylinders',(150,150,150)),('CylParts',(170,150,130)),('Core',(170,170,170)),('Blades',(235,215,180)),('Boss',(225,190,140)),('Hub',(245,210,160)),('Cowl',(175,203,240))): put(E[n],e,1,q)
    put([t for t in C['Office'] if min(-p.y for p in t)>.40],c,-1,(150,110,80)); put([t for t in C['Canopy'] if min(-p.y for p in t)>.52],c,-1,(150,200,150))
    return Image.fromarray(np.minimum(np.array(im),np.array(d)[:,:,None]))
A,B=view(side,253.3-130,1786-1580,0),view(top,FX,FY,1)
o=Image.new('RGB',(A.width,A.height+B.height),'white'); o.paste(A,(0,0)); o.paste(B,(0,A.height)); o.save(OUT); print(o.size)
