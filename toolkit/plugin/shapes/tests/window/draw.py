# Paints what Stub.cs writes down as a picture, with the pictures and fonts of WindowStyle.cs: draw.py OUT.png LIST.txt...
# Says which texts are wider than their place.
import sys,os,math,functools
from PIL import Image,ImageDraw,ImageFont
im=Image.new('RGB',(int(os.environ.get('WIDE',2560)),int(os.environ.get('HIGH',1500))),(110,112,118)); d=ImageDraw.Draw(im,'RGBA'); styles={}
font=functools.lru_cache(None)(lambda path,size:ImageFont.truetype(path,size))
def look(t):
    p=t.split(','); c=tuple(round(255*float(q)) for q in p[:3])
    return c,Image.frombytes('RGBA',(int(p[3]),int(p[4])),bytes.fromhex(p[5])).transpose(Image.FLIP_TOP_BOTTOM) if len(p)>3 else None
def style(l):
    name,path,size,anchor,pad,edge,fixed,usual,on=l.split('\t')[1:]
    styles[name]=dict(font=font(path,int(size)),anchor=int(anchor),pad=[*map(int,pad.split(','))],edge=[*map(int,edge.split(','))],fixed=float(fixed),looks=(look(usual),look(on)))
def nine(p,edge,x,y,w,h):               # stretched as Unity does it: the borders keep their size
    a,b,c,e=edge; W,H=p.size; x,y,w,h=map(round,(x,y,w,h))
    for sx,sw,tx,tw in((0,a,0,a),(a,W-a-b,a,w-a-b),(W-b,b,w-b,b)):
        for sy,sh,ty,th in((0,c,0,c),(c,H-c-e,c,h-c-e),(H-e,e,h-e,e)):
            if min(sw,sh,tw,th)>0: q=p.crop((sx,sy,sx+sw,sy+sh)).resize((tw,th),Image.NEAREST); im.paste(q,(x+tx,y+ty),q)
def put(name,x,y,w,h,text='',on=0,tint=None):
    s=styles[name]; color,p=s['looks'][1 if on==1 and s['looks'][1][1] else 0]; l,r,t,b=s['pad']
    if p: nine(p,s['edge'],x,y,s['fixed'] or w,h)
    if not text: return
    text=text.replace('\v','\n')       # a button with two lines
    f=s['font']; color=tint or color; wide=max(map(f.getlength,text.split('\n'))); room=w-l-r
    if wide>room and not(name=='label' and h>26*styles['thumb']['fixed']/12): print('too wide by',round(wide-room),name,text.replace('\n',' / '))
    if s['anchor']==2: d.text((x+l+room/2,y+t+(h-t-b)/2),text,font=f,fill=color,anchor='mm',align='center')
    elif s['anchor']==1: d.text((x+l,y+t+(h-t-b)/2),text,font=f,fill=color,anchor='lm')
    else: d.text((x+l,y+t),text,font=f,fill=color)
for fn in sys.argv[2:]:
    W=[0,0]; f=1
    for l in open(fn):
        l=l.rstrip('\n')
        if l.startswith('style\t'): style(l); f=styles.get('thumb',{}).get('fixed',12)/12; continue
        k,x,y,w,h,a,c,v,t=l.split('\t'); x,y,w,h,a,v=map(float,(x,y,w,h,a,v)); c=tuple(int(255*float(q)) for q in c.split(','))
        if k=='window': W=[x,y]; put('window',x,y,w,h,t); continue
        if k=='tri': q=list(map(float,t.split())); d.polygon([(x,y),(w,h),tuple(q)],fill=c); continue
        x+=W[0];y+=W[1]
        if k=='clip': kept,frame=im.copy(),(round(x),round(y),round(x+w),round(y+h)); continue
        if k=='unclip': kept.paste(im.crop(frame),frame[:2]); im.paste(kept,(0,0)); continue     # only what lies inside a scrolled frame is seen
        if k=='rect':
            q=math.radians(a)
            if w==h and w>9*f: d.rectangle([x,y,x+w,y+h],fill=c)
            elif abs(w-8*f)<.6 and abs(h-8*f)<.6: d.rectangle([x,y,x+w,y+h],fill=c)
            elif not a and h>=3*f: d.rectangle([x,y,x+max(0,w-1),y+h-1],fill=c)
            elif w>9*f or a or h<3*f: d.line([x,y+h/2,x+w*math.cos(q),y+h/2+w*math.sin(q)],fill=c,width=max(1,round(h)))
            else: d.line([x,y,x+w,y+h/2],fill=c)
        elif k=='pixels': q=t.split(','); p=Image.frombytes('RGBA',(int(q[0]),int(q[1])),bytes.fromhex(q[2])).transpose(Image.FLIP_TOP_BOTTOM).resize((round(w),round(h)),Image.BILINEAR); im.paste(p,(round(x),round(y)),p)
        elif k=='image': p=Image.open(t).convert('RGBA').resize((round(w),round(h)),Image.LANCZOS); im.paste(p,(round(x),round(y)),p)
        elif k=='part': q,u,v,n,m=t.split('|'); p=Image.open(q).convert('RGBA'); u,n=(round(float(z)*p.width) for z in(u,n)); v,m=(round(float(z)*p.height) for z in(v,m)); p=p.crop((u,p.height-v-m,u+n,p.height-v)).resize((round(w),round(h)),Image.BILINEAR); im.paste(p,(round(x),round(y)),p)
        elif k=='slider': put('slider',x,y,w,h); put('thumb',x+(w-12*f)*min(1,max(0,v)),y-f,12*f,h+2*f)
        else: put({'tab':'button'}.get(k,k),x,y,w,h,t,v,(120,122,116) if v==2 else c if k=='label' and c[:3]!=(255,255,255) else None)
im.save(sys.argv[1])
