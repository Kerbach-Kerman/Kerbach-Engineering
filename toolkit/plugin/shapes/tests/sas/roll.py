# roll.py MODFOLDER CRAFTFOLDER. One-axis (roll) copy of KSP 1.12.5's Stability Assist, control surface and lift code, fed with real craft files.
import re,sys,glob,math
import numpy as np
G=sys.argv[1]        # the mod's folder, GameData/KerbachEngineering
D=sys.argv[2]+'/'    # the folder with the craft files
cf={}
for f in glob.glob(G+'/**/*.cfg',recursive=True):
    t=open(f,errors='ignore').read()
    for b in re.split(r'\n?PART\s*\n\{',t)[1:]:
        n=re.search(r'\bname = (\S+)',b); m=re.search(r'\n\tmass = ([\d.]+)',b)
        if n and m: cf[n[1].replace('_','.')]=float(m[1])
def rot(q,v):
    x,y,z,w=q; u=np.array([x,y,z]); v=np.array(v,float); return v+2*np.cross(u,np.cross(u,v)+w*v)
def fl(s): return [float(a) for a in s.split(',')]
def herm(K,x):
    if x<=K[0][0]: return K[0][1]
    for a,b in zip(K,K[1:]):
        if x<=b[0]:
            h=b[0]-a[0];t=(x-a[0])/h
            return (2*t**3-3*t*t+1)*a[1]+(t**3-2*t*t+t)*h*a[3]+(-2*t**3+3*t*t)*b[1]+(t**3-t*t)*h*b[2]
    return K[-1][1]
LIFT=[(0,0,0,1.965926),(.258819,.5114774,1.990092,1.905806),(.5,.9026583,.7074468,-.7074468),(.7071068,.5926583,-2.087948,-1.990095),(1,0,-2.014386,-2.014386)]
MACH=[(0,1,0,0),(.3,.5,-1.671345,-.8273422),(1,.125,0,0)]
def load(name):
    P=[]
    for p in open(D+name+'.craft').read().split('\nPART\n')[1:]:
        g=lambda k,d=None:(re.search(r'\n\t+'+k+r' = (.*)',p) or [0,d])[1]
        n=re.search(r'part = (\S+)_\d+',p)[1]; pos=np.array(fl(g('pos'))); q=fl(g('rot'))
        m=cf.get(n,.05)+float(g('modMass',0))
        for r in re.split(r'\n\tRESOURCE',p)[1:]:
            if 'LiquidFuel' in r: m+=.005*float(re.search(r'amount = ([\d.]+)',r)[1])
        e=dict(n=n,pos=pos,q=q,m=m,c=pos.copy(),I=0)
        if n.endswith('wing'):
            R=[fl(r.split('|')[0]) for r in g('ribs').split(';')]; S=float(g('span'))
            s=np.linspace(0,1,400); c=np.interp(s,[r[0] for r in R],[r[1] for r in R])
            sh=np.ones(400); e.update(S=S,s=s,ch=c,sh=sh,area=0)
        if n.endswith('control'):
            e.update(fr=float(g('from')),to=float(g('to')),inn=float(g('inner')),out=float(g('outer')),ws=float(g('wingSpan')),roll=g('ignoreRoll')=='False',R=[fl(r.split('|')[0]) for r in g('wingRibs').split(';')],rng=float(g('travel')))
        P.append(e)
    W=[e for e in P if 'S' in e]
    for e in P:
        if 'ws' in e:
            s=np.linspace(e['fr'],e['to'],200); c=np.interp(s,[r[0] for r in e['R']],[r[1] for r in e['R']]); h=np.interp(s,[e['fr'],e['to']],[e['inn'],e['out']])
            e['area']=np.mean(c*(1-h))*(e['to']-e['fr'])*e['ws']
            near=[w for w in W if abs(w['S']-e['ws'])<.01 and np.sign(round(w['pos'][0],3))==np.sign(round(e['pos'][0],3))]
            for w in near: 
                k=(w['s']>=e['fr'])&(w['s']<=e['to']); w['sh'][k]=np.interp(w['s'][k],[e['fr'],e['to']],[e['inn'],e['out']])
    for w in W:
        a=w['ch']*w['sh']; w['area']=a.mean()*w['S']; x=(a*w['s']).sum()/a.sum()*w['S']
        w['c']=w['pos']+rot(w['q'],[x,0,0])*1
        # mirrored wings (mir z -1) point outward along their own +x
        w['I']=w['m']*w['S']**2/16
        w['lx']=w['c'][0]; w['ns']=abs(rot(w['q'],[0,0,1])[1])
    M=sum(e['m'] for e in P); com=sum(e['m']*e['c'] for e in P)/M
    I=sum(e['m']*((e['c']-com)[0]**2+(e['c']-com)[1]**2)+e['I'] for e in P)
    return P,M,com,I
def run(name,V,scalar='game',damp=False,T=20,w0=.1,srate=40,flat=1.0,out=False,gainscale=1,rep=None,hold=False):
    P,M,com,I=load(name); dt=.02; q=.5*1.225*V*V/1000
    mach=herm(MACH,V/340); k0=q*1000*.036*mach/3.52   # kN per m2 at lift 1 (LiftMultiplier .036: result kN)
    hor=[e for e in P if e.get('ns',0)>.7]; ail=[e for e in P if e.get('roll')]
    A=[(e,e['pos'][0]-com[0]) for e in ail]
    def F(sn): return math.copysign(herm(LIFT,min(1,abs(sn))),sn)
    # true authority
    rngr=math.radians(ail[0]['rng'])
    tau=sum(k0*e['area']*F(math.sin(rngr))*abs(x) for e,x in A)
    acc=tau/I
    # what the game reports: pair of equal orientation cancels, and stock multiplies by the fore and aft distance
    lev=abs(np.mean([e['pos'][2]-com[2] for e,_ in A]))
    r={'game':1e-4,'stock':acc*lev,'true':acc}[scalar]
    ev=lambda a:10 if a<=0 else -90*a+10 if a<=.1 else 1 if a<=10 else -.0167*a+1.1667 if a<=50 else .5
    sc=ev(r)*gainscale
    cone=1-.5 # surface square to the flight direction: 1-(0*.5+.5)
    ph=0;w=w0;lock=0;last=0;el=0;dec=1;dl=False;defl=[0.]*len(A);H=[];resp=0;cool=0
    for i in range(int(T/dt)):
        d=ph-lock; u=0
        if abs(resp)<.02 and d<.1: dec=max(dec-.005,.1)
        else: dec=min(dec+.1,1)
        if dec==.1:
            if not dl: dl=True; lock=ph; w=0; el=0
        else: dl=False
        o=9000*sc*d+600*sc*(d-el)/dt; el=d; cl=2000/dec; o=max(-cl,min(cl,o)); resp=o/2000
        if abs(w)>.1: lock=last; el=0
        resp=max(-1,min(1,resp)); last=ph
        tq=0
        for j,(e,x) in enumerate(A):
            a=max(-1,min(1,x*cone*resp))*e['rng']; defl[j]+=max(-srate*dt,min(srate*dt,a-defl[j]))
            tq-=k0*e['area']*F(math.sin(math.radians(defl[j])+w*x/V))*x
        for e in hor:
            xl=e['lx']-com[0]; xv=(xl if damp else e['pos'][0]-com[0])
            tq-=k0*e['area']*F(w*xv/V)*xl
        for e in P:
            if 'ws' in e and not e['roll'] and abs(e['pos'][0])>.3:
                x=e['pos'][0]-com[0]; tq-=k0*e['area']*F(w*x/V)*x
        w+=tq/I*dt; ph+=w*dt; H.append((ph,w,resp,defl[0]))
    H=np.array(H); tail=H[len(H)//2:]
    amp=math.degrees(np.ptp(tail[:,0]))/2; z=np.sum(np.diff(np.sign(tail[:,1]))!=0)/2/(T/2)
    return dict(acc=acc,sc=sc,amp=amp,hz=z,wmax=math.degrees(abs(tail[:,1]).max()),de=np.ptp(tail[:,3])/2,I=I,M=M,lev=lev,x=max(abs(x) for _,x in A)),H
if __name__=='__main__':
    for n in sys.argv[3:]:  # names of craft, without .craft
        r,_=run(n,100); print(n,{k:round(v,2) for k,v in r.items() if k in('I','M','lev','x')})
        for V in (60,100,150):
            for lab,kw in [('now',{}),('right authority',dict(scalar='true')),('wing damping',dict(damp=True)),('both',dict(scalar='true',damp=True)),('stock parts',dict(scalar='stock')),('both, gain/3',dict(scalar='true',damp=True,gainscale=.33))]:
                r,_=run(n,V,**kw); print(f"{V:4} {lab:16} acc {r['acc']:6.2f} gain x{r['sc']:5.2f} rock ±{r['amp']:6.2f} deg {r['hz']:.2f} Hz rate {r['wmax']:5.1f} aileron ±{r['de']:5.1f}")
