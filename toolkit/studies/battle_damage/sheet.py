# damage atlas 4x4: row 0 = rifle/.50 holes, row 1 = 20 mm explosive, row 2 = 37 mm; uv v up. Painted by code only.
import sys; sys.path.insert(0,'/tmp/pk')
import numpy as np; from PIL import Image
C=512; S=C*4; rng=np.random.default_rng(5); sheet=np.zeros((S,S,4),'f4'); high=np.zeros((S,S),'f4')
Y,X=np.mgrid[0:C,0:C]; x=(X+.5)/C*2-1; y=(Y+.5)/C*2-1; r=np.hypot(x,y); a=np.arctan2(y,x)
def ring(seed,n0,n1,sharp=0):
    g=np.random.default_rng(seed); o=np.zeros_like(a)
    for k in range(n0,n1): o+=np.cos(k*a+g.uniform(0,6.28))*g.normal()/k**.6
    o/=np.abs(o).max(); return np.sign(o)*np.abs(o)**(1-.5*sharp)
def tri(p): return 1-4*np.abs((p/6.283185)%1-.5)
def jag(seed,n0,n1):
    g=np.random.default_rng(seed); o=np.zeros_like(a)
    for k in range(n0,n1,2): o+=tri(k*a+g.uniform(0,6.28))*g.uniform(.4,1)/k**.5
    return o/np.abs(o).max()
def noise(seed,f):
    g=np.random.default_rng(seed); o=np.zeros((C,C),'f4'); amp=1
    while f<200: 
        t=Image.fromarray(g.random((f+1,f+1)).astype('f4')).resize((C,C),Image.BICUBIC); o+=amp*(np.asarray(t)-.5); f*=2; amp*=.55
    return o/np.abs(o).max()
step=lambda e,w: np.clip(.5-e/w,0,1)
def over(col,al,rgb,k): 
    n=k+al*(1-k); out=(np.asarray(rgb)*k[...,None]+col*(al*(1-k))[...,None])/np.maximum(n,1e-6)[...,None]; return out,n
for row,(hole,torn,chip,soot,teeth) in enumerate([(.24,.05,.52,.0,.03),(.27,.10,.44,.98,.15),(.36,.13,.55,.98,.2)]):
    for i in range(4):
        s=row*10+i+1; col=np.zeros((C,C,3),'f4'); al=np.zeros((C,C),'f4'); n1=noise(s,6); n2=noise(s+50,24)
        if soot:
            k=np.clip((soot-r)/(soot-.25),0,1)**1.5*(.75+.5*n1); col,al=over(col,al,(.035,.032,.03),np.clip(k,0,.88))
        edge=chip*(1+.16*ring(s+9,2,14)+.14*ring(s+5,9,40)); k=step(r-edge,.02)*(1 if row==0 else step(-(n2+.55),.3))
        metal=(.40+.16*n2)[...,None]*np.array((1,1.0,1.02)); 
        if row: metal=metal*(.55+.45*np.clip(r/chip,0,1))[...,None]
        col,al=over(col,al,metal,k)
        out=hole*(1+teeth*2*jag(s+3,3,14)); lip=out+torn*(1+.5*jag(s+4,5,20)); k=step(r-lip,.012); petals=.30+.32*np.cos(a-2.2)+.12*np.cos(a*9+s)+.1*n2
        col,al=over(col,al,(np.clip(petals,.05,.9))[...,None]*np.ones(3),k*.95)
        k=step(r-out,.012); col,al=over(col,al,(.012,.012,.014),k)
        if row:   # a rib shows in the dark
            rib=step(np.abs(x*np.cos(s)+y*np.sin(s)-.04)-.022,.01)*k*.8; col,al=over(col,al,(.075,.08,.07),rib)
        al*=step(np.maximum(np.abs(x),np.abs(y))-.97,.03)
        sheet[row*C:(row+1)*C,i*C:(i+1)*C,:3]=col; sheet[row*C:(row+1)*C,i*C:(i+1)*C,3]=al
im=Image.fromarray((np.clip(sheet,0,1)[::-1]*255).astype('u1')); im.save('/tmp/trial/out/atlas.png'); b=Image.new('RGBA',im.size,(120,130,100,255)); b.alpha_composite(im); b.convert('RGB').resize((800,800)).save('/tmp/trial/out/atlas.jpg')
