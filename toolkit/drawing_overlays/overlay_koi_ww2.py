"""overlay_koi_ww2.py GRIDS OUT : side views OUT/<cockpit>_p0.jpg (cockpit_view.py ... engine:<fitted engine> photo:-.3,-14,0,-.3,0,0,80) over metre grids GRIDS/g_*.png of the drawings.
Per pair: cockpit, length, grid, pixel of the cockpit's front end, pixels a metre, pixel row of the joint's height."""
import sys
GRIDS, OUT = sys.argv[1:3]
from PIL import Image
s=900*80/36/14.0
for n,L,g,px0,pxm,y0 in (('fw190',2.6,'fw',462,513,590),('f4u',3.2,'f4u',657,365.5,493),('typhoon',2.3,'ty',973,335.6,369+.03*335.6)):
    r=Image.open(f'{OUT}/{n}_p0.jpg').convert('RGB'); k=pxm/s; r=r.resize((round(900*k),round(640*k)),1)
    D=Image.open(f'{GRIDS}/g_{g}.png').convert('RGB'); x=px0+(-.3)*pxm-r.width/2; y=y0-r.height/2
    c=Image.new('RGB',D.size,'white'); c.paste(r,(round(x),round(y))); d=D.convert('L').point(lambda v:255 if v>150 else v); c.paste(Image.new('RGB',D.size,(220,0,0)),(0,0),d.point(lambda v:round((255-v)*.75))); c.save(f'{OUT}/{n}_over.jpg',quality=88)
