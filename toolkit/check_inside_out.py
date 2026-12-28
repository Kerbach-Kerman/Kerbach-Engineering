"""Usage: check_inside_out.py FILE.mu ... Lists closed pieces whose faces point inwards (KSP would show their far inside wall).
Blades and cylinders must show none; ducts and other hollows seen from inside are meant to be listed."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from io_object_mu.mu import Mu
import numpy as np
def pieces(me):
    V=np.array(me.verts,float); key={}; idx=np.array([key.setdefault(tuple(np.round(v,5)),len(key)) for v in V]); P=list(range(len(key)))
    def f(a):
        while P[a]!=a: P[a]=P[P[a]]; a=P[a]
        return a
    T=np.array([t for s in me.submeshes for t in s])
    for t in T:
        a,b,c=(f(idx[i]) for i in t); P[b]=a; P[f(c)]=f(a)
    lab=np.array([f(idx[t[0]]) for t in T]); out=[]
    for l in np.unique(lab):
        t=T[lab==l]; A,B,C=V[t[:,0]],V[t[:,1]],V[t[:,2]]; o=A.mean(0); out.append((float(np.einsum('ij,ij->i',A-o,np.cross(B-o,C-o)).sum()/6*1e6),len(t)))
    return out
def walk(o,d):
    m=getattr(o,'shared_mesh',None)
    if m and hasattr(o,'renderer'): d[o.transform.name]=m
    for c in o.children: walk(c,d)
    return d
if __name__=='__main__':
    for p in sys.argv[1:]:
        d=walk(Mu().read(p).obj,{}); r=[]
        for n,m in d.items():
            if n.startswith(('Blur','CylBlur')): continue
            q=pieces(m); neg=[x for x in q if x[0]<-20]
            if n.startswith('Blades') or neg: r.append(f"{n}: {len(neg)}/{len(q)} neg {[(round(v),k) for v,k in sorted(neg)[:3]]}"+(f" vol {[round(v) for v,_ in q][:4]}" if n.startswith('Blades') else ''))
        print(p.split('/')[-1],'|',' ; '.join(r))
