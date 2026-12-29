from PIL import Image,ImageDraw,ImageFont
Image.MAX_IMAGE_PIXELS=None
D='/mnt/project-files/kerbach-engineering/cockpit-research/'
def grid(f,S,ox,oy,x0,x1,z0,z1,out,W=1900,sx=1,rot=0):
    """ox,oy = px of x=0,up=0; sx=-1 if the nose is to the right"""
    im=Image.open(f if f.startswith('/') else D+f).convert('L').convert('RGB')
    if rot: im=im.rotate(rot,center=(ox,oy),fillcolor=(255,255,255),resample=3)
    if sx<0: im=im.transpose(0); ox=im.width-1-ox
    b=(ox+x0*S,oy-z1*S,ox+x1*S,oy-z0*S); k=W/(b[2]-b[0]); im=im.transform((W,int((b[3]-b[1])*k)),Image.EXTENT,b,Image.BICUBIC); d=ImageDraw.Draw(im,'RGBA'); F=ImageFont.truetype('/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf',15)
    n=round(x0*10)
    while n/10<=x1: X=(n/10-x0)*S*k; d.line([(X,0),(X,im.height)],fill=(255,0,0,110 if n%5==0 else 45),width=1); d.text((X+2,2),f'{n/10:g}',fill=(220,0,0,255),font=F); n+=1
    n=round(z0*10)
    while n/10<=z1: Y=(z1-n/10)*S*k; d.line([(0,Y),(W,Y)],fill=(0,0,255,110 if n%5==0 else 45),width=1); d.text((2,Y-16),f'{n/10:g}',fill=(0,0,220,255),font=F); n+=1
    im.save(out)
