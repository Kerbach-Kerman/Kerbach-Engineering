"""Lays the side and top views of the B-17G and the Tu-2 (cockpit_view.py ... side top, saved as v_<id>_40.jpg and v_<id>_50.jpg) over their drawings. The numbers are where the tip lies on each scan and its pixels a metre; the scans (airwar.ru) are in cockpit-research/bombers."""
from PIL import Image, ImageDraw, ImageChops
def one(r,L,src,x0,y0,s,out,rot=0,mid=.1):
    a=Image.open(r).convert('RGB').resize((1800,1280)); z=1800/(L*1.12); d=Image.open(src).convert('L')
    X0=L/2-900/z; U1=mid+640/z
    c=d.crop((int(x0+X0*s),int(y0-U1*s),int(x0+(X0+1800/z)*s),int(y0-(U1-1280/z)*s))).resize((1800,1280),Image.BICUBIC)
    red=Image.new('RGB',a.size,(215,20,20)); m=c.point(lambda v:255 if v<140 else 0); a.paste(red,(0,0),m); a.save(out,quality=88)
one('/tmp/w/v_b17g_40.jpg',4.885,'/tmp/s/b_low.png',1011.6,485.6,218.7,'/tmp/w/o1.jpg')
one('/tmp/w/v_b17g_50.jpg',4.885,'/tmp/s/b_sec.png',632*1.6185,215*1.6185,218.7,'/tmp/w/o2.jpg',mid=0)
one('/tmp/w/v_tu2_40.jpg',3.83,'/tmp/s/t_side.png',37,352,157.6,'/tmp/w/o3.jpg')
one('/tmp/w/v_tu2_50.jpg',3.83,'/tmp/s/t_top.png',62,417,157.6,'/tmp/w/o4.jpg',mid=0)
one('/tmp/w/v_pe2_40.jpg',4.95,'/tmp/s/PE2-1.TIF',30,730,108,'/tmp/w/o5.jpg')
one('/tmp/w/v_pe2_50.jpg',4.95,'/tmp/s/PE2-1.TIF',1092,389.8,108,'/tmp/w/o6.jpg',mid=0)
# Lancaster: lanc-3.jpg, its nose cut out (20,205,400,400 and 20,30,400,140) and enlarged five times
one('/tmp/w/v_lancaster_40.jpg',6.334,'/tmp/s/lanc_side.png',62,622,272.5,'/tmp/w/o5.jpg')
one('/tmp/w/v_lancaster_50.jpg',6.334,'/tmp/s/lanc_top.png',62,238,272.5,'/tmp/w/o6.jpg',mid=0)
