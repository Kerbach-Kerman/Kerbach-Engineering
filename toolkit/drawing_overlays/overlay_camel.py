"""Lays the Camel pair over the three-view (camel_f1_3view.gif) and the 1918 sheet (camel_flight1918.jpg). Usage: python overlay_camel.py TOOLKIT PARTS BENT_ENGINE.mu RESEARCHDIR OUT.png"""
import bpy,sys; sys.path.insert(0,sys.argv[1])
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np, math
P,ENG,R,OUT=sys.argv[2:6]
def tris(f,hide=()):
    o={}
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o[t.name]=[[v[i] for i in q] for sub in s.submeshes for q in sub]
        for c in m.children: walk(c,w,off)
    walk(Mu().read(f).obj,Matrix(),False); return o
E=tris(ENG,('Bare','AltCowl','StraightCowl','Blur','CylBlur')); C=tris(P+'/cockpit_camel.mu')
def view(d,fx,fy,s,k,Z):                                 # fx, fy = the hub's front on the drawing; s = its points a metre; k: 0 side, 1 plan
    S=s*Z; d=d.resize((d.width*Z,d.height*Z),3); im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
    def put(T,x0,sg,c):
        for t in sorted(T,key=lambda t:sum((abs(p.x) if k==0 else sg*p.y) for p in t)): D.polygon([(fx*Z+(x0-p.z)*S, fy*Z-(sg*p.y if k==0 else -p.x*sg)*S) for p in t],fill=c)
    c=1.10+1.3275/2
    put(E['Blades'],.55,1,(225,225,225)); put(E['Boss'],.55,1,(245,210,160)); put(E['Hub'],.55,1,(245,210,160)); put(E['Cowl'],.55,1,(175,203,240))
    put(C['Office'],c,-1,(170,130,95)); put(C['Skin'],c,-1,(200,225,200)); put([t for t in C['Office'] if min(-p.y for p in t)>.44 and min(1.3275/2-p.z for p in t)>.20],c,-1,(170,130,95)); put(C['Canopy'],c,-1,(150,200,150))
    return Image.fromarray(np.minimum(np.array(im),np.array(d)[:,:,None]))
a=Image.open(R+'/camel_f1_3view.gif').convert('L').crop((230,1540,740,1940)); g=Image.open(R+'/camel_flight1918.jpg').convert('L')
A=view(a,35/3,592/3,133.4,0,3); B=view(g.crop((20,20,440,340)),(222/4)-.1825*140.6,832/4,140.6,0,4); F=view(g.crop((60,460,460,680)),(66/5)-.1825*140.6,525/5,140.6,1,4)
W=max(A.width,B.width,F.width); o=Image.new('RGB',(W,A.height+B.height+F.height),'white'); y=0
for i in (A,B,F): o.paste(i,(0,y)); y+=i.height
o.save(OUT); print(o.size)
