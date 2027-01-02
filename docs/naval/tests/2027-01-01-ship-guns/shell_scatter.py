# Estimate without KSP: how far from a V class do shells pass, and how many strike, if nothing but BDArmory's own spread is at work? python3 shell_scatter.py (needs numpy)
# BDArmory's shot: no air drag on the way, spread maxDeviation/2 per axis, aimed at the target's centre of mass
import numpy as np
rng=np.random.default_rng(1)
# deckhouses are rough. 'KSP' at the end of a line: what the run of 2027-01-01 reported; * = spoiled by shells counted again
T,top,keel,hb,hl=3.31*1.025,5.3,3.09,4.5,46.8   # V class; draft in Kerbin's sea 1.000
solids=[(-21,-13,8,12,2.5),(-27,-21.5,8,11,2),(-12,-7,5,8,2),(-7,-2,5,8,2),(19.5,26,5,8,3),(-10.5,-8,8,15,1),(-5.4,-3.1,8,15,1),(21,25,8,10,1.5),(-47,-32,5,7.5,3)] # rough deckhouses: along, height, half width
def run(r,v,aim,n=40000,dev=.2):
    s=r*np.radians(dev/2); y=rng.normal(0,s,n); z=aim+rng.normal(0,s,n)   # height over keel at the ship's middle plane
    th=.5*np.arcsin(9.81*r/v**2)+r/2/600000; t=np.tan(th)
    near=np.empty(n); hit=np.zeros(n,bool)
    zs=z+hb*t                                   # at the near side
    dy=np.maximum(np.abs(y)-hl,0)
    short=zs<T
    x=(T-zs)/t; near[short]=np.hypot(x,dy)[short]
    inside=(~short)&(dy==0)&(z-hb*t<top); hit|=inside; near[inside]=0
    for a,b,lo,hi,w in solids: hit|=(~short)&(y>a)&(y<b)&(z+w*t>lo)&(z-w*t<hi)
    over=(~short)&~inside; near[over]=np.hypot(np.maximum(z-hb*t-top,0),dy)[over]; near[hit]=0
    return near,hit,short,np.degrees(th)
for name,r,v,n,seen in (('Fletcher',2000,792,85,'67 m, 23 hits'),('Fletcher',4000,792,85,'58 m*, 16 hits'),('Fletcher',8000,792,85,'*, 14 hits'),('Fubuki',4000,908,42,'88 m, 9 hits')):
  for lab,aim in (('CoM',keel),('2 m over the sea',T+2)):
    near,hit,short,th=run(r,v,aim); k=near[:len(near)//n*n].reshape(-1,n); m=np.sort(k,1)[:,n//2]; h=hit[:len(near)//n*n].reshape(-1,n).sum(1)
    print(f'{name} {r} {lab:17s} falls at {th:.1f} deg, short {short.mean():.0%}, middle {np.median(m):.0f} m (5-95%: {np.percentile(m,5):.0f}-{np.percentile(m,95):.0f}), hits of {n}: {h.mean():.0f} ({np.percentile(h,5):.0f}-{np.percentile(h,95):.0f})   KSP: {seen}')