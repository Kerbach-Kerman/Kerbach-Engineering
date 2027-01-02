# the test's own rule for following a shell (Follow/End), fed with made-up perfect shells over a round Kerbin
import math,random
R=600000.;g=9.81;dt=.02;V=792.
def run(D,yaw,curved,h=8.,n=85,s=.1,fixed=False):
    random.seed(1); out=[];early=0
    for _ in range(n):
        T=D/V; ex,ez=random.gauss(0,s),random.gauss(0,s)
        sea=3.4; z0=sea+h-D*D/2/R   # muzzle in the target's upright frame
        vz=(3.1-z0+.5*g*T*T)/T+V*math.radians(ez); vy=V*math.radians(ex)
        way=None;went=None;t=0;res=None;y0=-0.
        while res is None and t<60:
            x=-D+V*t; y=vy*t; z=z0+vz*t-.5*g*t*t; a=yaw*t
            p=(x*math.cos(a)+y*math.sin(a),-x*math.sin(a)+y*math.cos(a),z)
            lim=sea-((x*x+y*y)/2/R if fixed else 0)
            if way is None: way=p; t+=dt; continue
            mv=tuple((p[i]-way[i])/dt for i in range(3))
            if p[2]>lim and way[0]*p[0]<=0:
                k=way[0]/(way[0]-p[0]); res=(way[1]+(p[1]-way[1])*k,way[2]+(p[2]-way[2])*k)
            elif p[2]<=lim:
                if x<-D*.9: early+=1
                w=went or mv; tt=-way[0]/w[0]; res=(way[1]+w[1]*tt,way[2]+w[2]*tt-4.9*tt*tt)
            else: way=p;went=mv
            t+=dt
        out.append(res)
    m=sum(o[0] for o in out)/n; sd=(sum((o[0]-m)**2 for o in out)/(n-1))**.5
    mz=sum(o[1] for o in out)/n-3.1; sz=(sum((o[1]-mz-3.1)**2 for o in out)/(n-1))**.5
    return f"side {m:6.1f} sd {sd:5.1f} | height {mz:5.1f} sd {sz:5.1f} | given up in the first tenth of the way {early}/{n}"
for D in (2000,4000,8000):
    for yaw in (0,.002):
        print(D,yaw,run(D,yaw,1)); 
    print(D,'corrected',run(D,.002,1,fixed=True))
