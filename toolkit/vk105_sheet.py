"""Paints kerbach_vk105.png, the VK-105PF's own picture. Usage: python vk105_sheet.py OUTDIR
Block, castings, stubs and blurred disc come from v12_sheet.py (same layout); this adds the Soviet blade: bare metal in front, black behind, no coloured tip."""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
import v12_sheet as T
FRONT, BACK = (146, 149, 151), (30, 31, 33)
def paint(out):
    T.paint(out, 'kerbach_vk105', enamel=(25, 26, 28), metal=(128, 141, 144), ink=(196, 199, 198), blade=(FRONT, BACK), tip=(66, 68, 70), blades=3, stencil=False, seed=105)
    f = out+'/kerbach_vk105.png'; im = Image.open(f); a = im.getchannel('A'); im = im.convert('RGB'); D = ImageDraw.Draw(im); F = lambda n: ImageFont.truetype(T.here+'/SairaStencilOne-Regular.ttf', n)
    for y, c in ((512, FRONT), (576, BACK)):                 # cover the coloured tip with the blade's own finish
        t = im.crop((512+406, y, 512+466, y+64)).transpose(Image.FLIP_LEFT_RIGHT); im.paste(t.crop((0, 0, 46, 64)), (512+466, y))
    for i, t in enumerate(('KERBACH ENGINEERING', 'PROPELLER DWG NO 105', 'DIA 3.0 M')): D.text((664, 528+i*11), t, font=F(9), fill=(52, 54, 56)); D.text((664, 592+i*11), t, font=F(9), fill=(176, 170, 140))
    im.putalpha(a); im.save(f)
if __name__ == '__main__': paint(sys.argv[1])
