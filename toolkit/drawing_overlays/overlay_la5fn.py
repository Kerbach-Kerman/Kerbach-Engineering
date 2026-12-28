import bpy,sys; sys.path.insert(0,'/home/user/kerbach-engineering/toolkit')
from io_object_mu.mu import Mu
from mathutils import Vector as V, Quaternion as Q, Matrix
from PIL import Image, ImageDraw
import numpy as np
P='/tmp/W/KE/Parts/'; S=117.5*6
def tris(f,hide=()):
    o=[]
    def walk(m,up,off):
        t=m.transform; off=off or t.name in hide; w=up@Matrix.Translation(t.localPosition)@Q(t.localRotation).to_matrix().to_4x4(); s=getattr(m,'shared_mesh',None)
        if s and not off and hasattr(m,'renderer') and not hasattr(m,'collider'): v=[w@V(p) for p in s.verts]; o.append((t.name,[[v[i] for i in q] for sub in s.submeshes for q in sub]))
        for c in m.children: walk(c,w,off)
    walk(Mu().read(P+f).obj,Matrix(),False); return dict(o)
C=tris('cockpit_la5fn.mu'); E=tris('la5fit.mu',('Bare','AltCowl','StraightCowl','Blur','Core','Cylinders'))
src=Image.open('/tmp/ref/l1.png').convert('L'); im0=Image.open('/tmp/ref/s6.png') if 0 else src
def lay(d,FX,FY,top):
    im=Image.new('RGB',d.size,'white'); D=ImageDraw.Draw(im)
    def put(T,x0,sg,c,k=lambda t:True):
        for t in T:
            if k(t): D.polygon([(FX+(x0-p.z)*S, FY-((p.x if top else sg*p.y))*S) for p in t],fill=c)
    X=2.365+1.425; e=1.1825
    put(C['Skin'],X,-1,(200,225,200)); put(C['Glass'],X,-1,(200,235,240)); put(C['Canopy'],X,-1,(150,200,150),lambda t:min(-p.y for p in t)>.49)
    top or put(E['Blades'],e,1,(228,228,228))
    for n,c in (('Spinner',(245,210,160)),('Hub',(190,170,150)),('Cowl',(175,203,240))): put(E[n],e,1,c)
    return Image.fromarray(np.minimum(np.array(im),np.array(d)[:,:,None]))
s=src.crop((75,1540,655,1790)); s=s.resize((s.width*6,s.height*6),3); a=lay(s,5*6,(1470+604/3-1540)*6,False)
t=src.crop((250,520,900,1200)); t=t.resize((t.width*6,t.height*6),3); tip=((336-250)*6,(612-520)*6); t=t.rotate(45.08,center=tip,translate=(120-tip[0],1400-tip[1]),fillcolor=255,resample=3).crop((60,900,60+s.width,1920)); b=lay(t,40,1408-900,True)
o=Image.new('RGB',(s.width,a.height+b.height),'white'); o.paste(a,(0,0)); o.paste(b,(0,a.height)); o.save('/tmp/W/ov.png'); o.resize((o.width//2,o.height//2)).save('/tmp/W/ov2.png'); print(o.size)
