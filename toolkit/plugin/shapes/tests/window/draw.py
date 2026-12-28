# Paints what Stub.cs writes down as a picture: draw.py OUT.png LIST.txt...
import sys,math
from PIL import Image,ImageDraw,ImageFont
F=lambda z:ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',z)
f=F(12); im=Image.new('RGB',(2560,1500),(110,112,118)); d=ImageDraw.Draw(im,'RGBA')
for n,fn in enumerate(sys.argv[2:]):
    ox=oy=0; W=[0,0]
    for l in open(fn):
        k,x,y,w,h,a,c,v,t=l.rstrip('\n').split('\t'); x,y,w,h,a,v=map(float,(x,y,w,h,a,v)); c=tuple(int(255*float(q)) for q in c.split(','))
        if k=='window': W=[x,y]; d.rectangle([x,y,x+w,y+h],fill=(62,66,74)); d.text((x+w/2,y+13),t,font=f,fill=(190,240,40),anchor='mm'); continue
        if k=='tri': q=list(map(float,t.split())); d.polygon([(x,y),(w,h),tuple(q)],fill=c); continue
        x+=W[0];y+=W[1]
        if k=='rect':
            q=math.radians(a); X,Y=x,y+ (h/2 if a else 0)
            if w==h and w>9: d.rectangle([x,y,x+w,y+h],fill=c)
            elif w>9 or a or h<3: d.line([x,y+h/2,x+w*math.cos(q),y+h/2+w*math.sin(q)],fill=c,width=max(1,round(h)))
            elif w==8: d.rectangle([x,y,x+w,y+h],fill=c)
            else: d.line([x,y,x+w,y+h/2],fill=c)
            continue
        g=(190,240,40) if c[:3]==(255,255,255) else c
        if k in('button','tab'): d.rectangle([x,y,x+w,y+h],fill=(35,38,44) if v else (112,124,142)); d.text((x+w/2,y+h/2),t,font=f,fill='white',anchor='mm')
        if k=='box': d.rectangle([x,y,x+w,y+h],fill=(48,52,60))
        if k=='label': d.text((x+3,y+5),t,font=f,fill=g)
        if k=='toggle': d.ellipse([x+4,y+5,x+18,y+19],fill=(90,230,90) if v else (30,30,30)); d.text((x+26,y+5),t,font=f,fill='white')
        if k=='slider': d.rectangle([x,y,x+w,y+h],fill=(30,30,34)); p=x+(w-24)*min(1,max(0,v)); d.rectangle([p,y,p+24,y+h],fill=(130,145,165))
        if k=='field': d.rectangle([x,y,x+w,y+h],fill=(25,25,28)); d.text((x+6,y+5),t,font=f,fill=(250,190,40))
im.save(sys.argv[1])
