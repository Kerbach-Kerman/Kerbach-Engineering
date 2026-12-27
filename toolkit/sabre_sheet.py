"""Paints the extra picture of the Napier Sabre (1024 px), kerbach_sabre.png. Usage: python sabre_sheet.py OUTDIR
Starts from v12_sheet.py (propeller blade, blurred disc, exhaust stub, end of a block, round casting) and replaces:
rows 0-352 the outer face of a cylinder block (upper bank, exhaust band, lower bank), 352-416 top of a block, columns 312-712 the lettering on the mixture pipe, 416-512 columns 256-512 the radiator core."""
import os, sys, numpy as np
from PIL import Image, ImageDraw, ImageFont
import v12_sheet
def paint(out):
    v12_sheet.paint(out, 'kerbach_sabre', enamel=(30, 31, 33), blades=3, seed=24, title='')
    f = f'{out}/kerbach_sabre.png'; im = Image.open(f); T = Image.new('RGBA', (1024, 416), (31, 32, 34, 120)); D = ImageDraw.Draw(T); here = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(3)
    def bolt(x, y, r=4): D.ellipse((x-r-2, y-r-2, x+r+2, y+r+2), fill=(16, 16, 18, 90)); D.ellipse((x-r, y-r, x+r, y+r), fill=(172, 173, 175, 170)); D.ellipse((x-r+1, y-r+1, x, y), fill=(224, 225, 227, 200))
    p = 1024/6
    for i in range(6):
        c = p*(i+.5)
        for y in (72, 280):                                    # cylinder heads: grey plates with a well for the two plugs
            D.rounded_rectangle((c-74, y-58, c+74, y+58), 14, fill=(150, 152, 155, 130), outline=(196, 197, 199, 150), width=4)
            D.ellipse((c-40, y-34, c+40, y+34), fill=(22, 22, 24, 60), outline=(92, 94, 97, 120), width=5)
            for s in (-1, 1): D.ellipse((c+s*17-9, y-9, c+s*17+9, y+9), fill=(176, 150, 92, 170))
            for a, b in ((-62, -46), (62, -46), (-62, 46), (62, 46), (0, -48), (0, 48), (-62, 0), (62, 0)): bolt(c+a, y+b, 5)
        D.rounded_rectangle((c-56, 144, c+56, 208), 8, fill=(62, 54, 50, 60), outline=(120, 112, 104, 90), width=4)      # exhaust flange
        for a in (-68, 68): bolt(c+a, 158); bolt(c+a, 194)
    for y in (5, 137, 215, 346): D.line((0, y, 1024, y), fill=(84, 86, 89, 130), width=3); D.line((0, y+3, 1024, y+3), fill=(12, 12, 14, 70), width=2)
    D.rectangle((0, 352, 1024, 416), fill=(31, 32, 34, 120)); font = ImageFont.truetype(here+'/SairaStencilOne-Regular.ttf', 46)
    for x in [*range(20, 305, 41)]: bolt(x, 360, 3); bolt(x, 408, 3)
    w = D.textlength('KERBACH', font=font); L = Image.new('L', (int(w)+4, 60)); ImageDraw.Draw(L).text((2, 0), 'KERBACH', font=font, fill=255); L = L.crop(L.getbbox()).resize((380, 34)); T.paste((186, 48, 38, 120), (322, 367), L)
    a = np.asarray(T).astype('f4'); a[..., :3] *= (1+.05*rng.standard_normal((416, 1024)))[..., None]; T = Image.fromarray(np.clip(a, 0, 255).astype('u1'), 'RGBA'); im.paste(T, (0, 0))
    R = Image.new('RGBA', (256, 96), (24, 24, 26, 80)); D = ImageDraw.Draw(R)      # radiator: brass honeycomb in two frames
    for r in range(12):
        for c in range(33): x, y = 8*c+4*(r % 2)-2, 8*r+1; D.ellipse((x, y, x+6, y+6), fill=(8, 8, 9, 40), outline=(134, 112, 74, 150))
    im.paste(R, (256, 416)); im.save(f)
if __name__ == '__main__': paint(sys.argv[1])
