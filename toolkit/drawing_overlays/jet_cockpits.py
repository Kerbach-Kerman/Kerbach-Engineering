# lays the side render over the drawing: over.py id
import sys; from PIL import Image, ImageOps, ImageChops; import numpy as np
D='/home/user/dl/'; T=dict(me262=('me262_2.gif',103,201,93.2,6.02),p80=('covered_p80-cross-section.png',8,489,90.3,5.34),meteor=('meteor4_2.gif',50,1370,73.1,3.64),p59=('p59_p59a-1.gif',145,1671,78.8,4.92),me163=('me163_5.gif',98,707,360,3.41))
for id in sys.argv[1:]:
    f,x0,y0,s,L=T[id]; r=Image.open(f'/home/user/out/s_{id}_0.jpg').convert('RGB'); W,H=r.size; g=W/(L*1.12); up=.1; q=s/g   # centre of picture: x = L/2, up .1
    d=Image.open(D+f).convert('L').transform((W,H),Image.AFFINE,(q,0,x0+(L/2)*s-W/2*q,0,q,y0-up*s-H/2*q),Image.BICUBIC,fillcolor=255)
    a=np.asarray(r).astype('f4'); m=(255-np.asarray(d))[...,None]/255.; o=a*(1-m)+np.array((215,0,0))*m; Image.fromarray(o.astype('u1')).save(f'/home/user/out/o_{id}.jpg',quality=92)
