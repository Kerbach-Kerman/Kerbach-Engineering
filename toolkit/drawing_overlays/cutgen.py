import numpy as np,pickle
from prof import pts
def smooth(v,s):
    k=np.arange(-3*s,3*s+1); g=np.exp(-k*k/(2*s*s)); g/=g.sum(); return np.convolve(np.r_[2*v[0]-v[3*s:0:-1],v,2*v[-1]-v[-2:-3*s-2:-1]],g,'valid')
def even(p,n):
    d=np.r_[0,np.cumsum(np.hypot(*np.diff(p,axis=0).T))]; t=np.linspace(0,d[-1],n+1); return np.c_[np.interp(t,d,p[:,0]),np.interp(t,d,p[:,1])]
def split(p,keep,n):
    """n intervals over p, with sharp corners (indices) kept, intervals shared by length"""
    b=[0,*keep,len(p)-1]; L=[np.hypot(*np.diff(p[a:c+1],axis=0).T).sum() for a,c in zip(b,b[1:])]; m=[max(1,round(n*l/sum(L))) for l in L]
    while sum(m)!=n: i=int(np.argmax([l/k if sum(m)<n else -l/k if k>1 else -9e9 for l,k in zip(L,m)])); m[i]+=1 if sum(m)<n else -1
    o=[p[b[0]][None]]
    for a,c,k in zip(b,b[1:],m): o.append(even(p[a:c+1],k)[1:])
    return np.vstack(o)
def section(p,corner,tops=(),off=0.,s=3,soft=.0):
    """p: (half width, up) crown→belly 181 pts. corner=(side,up) lower corner nearest; tops = upper corners (side,up) kept. off added to up. Returns 25 pts belly→crown"""
    p=np.asarray(p)[::-1].copy(); near=lambda q: int(np.argmin(np.hypot(p[:,0]-q[0],p[:,1]-q[1])))
    c=near(corner); T=sorted(near(q) for q in tops); B=[0,c,*T,len(p)-1]; q=p.copy()
    for a,b in zip(B,B[1:]):
        if b-a>6*s:
            for j in (0,1): q[a:b+1,j]=smooth(p[a:b+1,j],s)
            q[a],q[b]=p[a],p[b]
    q[0,0]=q[-1,0]=0; q[1:4,1]=q[4,1]; q[0,1]=q[4,1]; q[-1,1]=p[-1,1]; q[-2:,1]=np.maximum(q[-2:,1],p[-1,1]-.001)
    r=np.vstack([even(q[:c+1],4),split(q[c:],[t-c for t in T],20)[1:]]); r[:,1]+=off; r[0,0]=r[-1,0]=0
    return [(round(float(a),3),round(float(b),3)) for a,b in r]
