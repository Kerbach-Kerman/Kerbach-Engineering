import numpy as np
from PIL import Image
a=np.asarray(Image.open('/tmp/8cross.png').convert('RGB'),int)[840:1100,60:830]
S=163.3
# colour families; section centre columns in crop px
C={'10':((196/2.5),lambda r,g,b:(r-b>30)&(g<120)&(r<200)),'25':((643/2.5),lambda r,g,b:(r>200)&(g>110)&(g<215)&(b<g-20)),'41':((1140/2.5),lambda r,g,b:(g>200)&(r<200)&(b<200)&(g-b>40)),'60':((1636/2.5),lambda r,g,b:(g-r>25)&(r<190)&(abs(r-b)<40))}
zy=281/2.5
out={}
for k,(cx,f) in C.items():
    m=f(a[...,0],a[...,1],a[...,2]); yy,xx=np.nonzero(m); s=(abs(xx-cx)<82); x=(xx[s]-cx)/S; z=(zy-yy[s])/S
    x0=(x.min()+x.max())/2; x=x-x0; print(k,len(x),'cx',round(x0,4),'w',x.max(),'z',z.min(),z.max())
    ang=np.degrees(np.arctan2(z+.12,abs(x))); r=np.hypot(x,z+.12); R=[]
    for d in np.arange(90,-91,-7.5):
        for tol in (1,2,3,5):
            q=abs(ang-d)<tol
            if q.sum()>=2: break
        rr=r[q]; R.append(round(float(np.median(rr)),3))
    print(R); out[k]=R
