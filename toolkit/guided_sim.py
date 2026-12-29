"""Rough 2D check of BDArmory's in-game steering modes for a falling bomb part (game formulas, game units)."""
import numpy as np, sys
xs=np.linspace(0,90,901)
def herm(P):
    def f(x):
        for (a,ya,_,ta),(b,yb,tb,_) in zip(P,P[1:]):
            if x<=b:
                h=b-a;t=(x-a)/h;return (2*t**3-3*t*t+1)*ya+(t**3-2*t*t+t)*h*ta+(-2*t**3+3*t*t)*yb+(t**3-t*t)*h*tb
        return P[-1][1]
    return np.array([f(x) for x in xs])
L=herm([(0,0,.04375,.04375),(8,.35,.04801,.04801),(30,1.5,0,0),(65,.6,0,0),(90,.7,0,0)])
D=herm([(0,.00215,0,0),(5,.00285,.0002775,.0002775),(30,.01,.000214,.01115),(55,.3,.0084,.0084),(90,.5,.0057,.0057)])
rot=lambda v,a:np.array([v[0]*np.cos(a)-v[1]*np.sin(a),v[0]*np.sin(a)+v[1]*np.cos(a)])
ang=lambda a,b:np.arctan2(a[0]*b[1]-a[1]*b[0],a@b)
def run(mode,T,lift,drag,aoa,alt=6000,v0=120,m=1.57,N=3,clos=.3,dt=.04,free=False):
    p=np.array([0.,alt]);v=np.array([v0,0.]);tgt=np.array([T,0.]);cam=p.copy();t=0
    while p[1]>0 and t<120:
        s=np.hypot(*v);n=v/s;rho=1.225*np.exp(-p[1]/8000);q=.5*rho*s*s;want=0.
        if t>1 and not free:
            cam=np.array([v0*t,alt]);R=tgt-p
            if mode=='pursuit': want=ang(n,R/np.hypot(*R))
            elif mode=='agm': # BDArmory's glide aim point: above the target, dropping as it closes
                a=np.clip((abs(R[0])-s*1.85)*.22,0,p[1]);r=R+np.array([0,a]);want=ang(n,r/np.hypot(*r))
            elif mode=='pn':
                w=(R[0]*-v[1]-R[1]*-v[0])/(R@R);acc=N*s*w;lead=np.clip((R@R)/max(v@R,1e-3),0,8);perp=np.array([-n[1],n[0]]);r=lead*v+.5*lead**2*acc*perp;want=ang(n,r)
            elif mode=='clos':
                b=(tgt-cam);b/=np.hypot(*b);on=cam+b*((p-cam)@b);e=p-on;c=-clos*e+np.array([v0,0]);S=max(s,200);k=1-(c@c)/S**2;c=c/np.hypot(*c) if k<0 else c/S+np.sqrt(k)*b;ac=N*S*(c-(c@n)*n);r=4*v+16*ac;want=ang(n,r)
        al=np.clip(want,-np.radians(aoa),np.radians(aoa));i=int(abs(np.degrees(al))*10)
        f=q*lift*.25*L[i]*np.sign(al)*np.array([-n[1],n[0]])-q*drag*6*D[i]*n
        v=v+dt*(f/m+np.array([0,-9.81]));p=p+dt*v;t+=dt
    x=p[0]+v[0]/v[1]*-p[1] if v[1] else p[0];return x-T,np.hypot(*v),t
if __name__=='__main__':
    for lift in (.0015,.003,.006):
        for alt in (3000,6000):
            x0=run('',0,lift,.0172,15,alt,free=True);print('lift',lift,'alt',alt,'free fall lands',round(x0[0]),'m, speed',round(x0[1]),'time',round(x0[2]))
            for mode in ('pursuit','agm','pn','clos'): print('  ',mode.ljust(8),[round(run(mode,x0[0]+e,lift,.0172,15,alt)[0]) for e in (-800,-400,-200,0,200,400,800)])
