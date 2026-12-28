"""Paints the large skins of the procedural parts: one picture is 4 m square (2048 px), repeats both ways, and has its own irregular layout of panels,
so nothing repeats within 4 m. The plugin fits a whole number of pictures round each part (ProceduralFuselage.cs, LateUpdate). Used by shape_sheet.py.
x runs round the part, y along it with the front at the top, so dirt streaks run down the picture.
Try out: python skin_paint.py OUTDIR"""
import sys, numpy as np
from PIL import Image, ImageDraw, ImageFilter
S, M = 2048, 512                        # pixels in a picture, and in a metre
rng = np.random.default_rng(1917)
FY, FX = np.meshgrid(np.fft.fftfreq(S)*S, np.fft.rfftfreq(S)*S, indexing='ij')
def spread(a, sx, sy):                  # a blur that runs on over the edges, in pixels
    return np.fft.irfft2(np.fft.rfft2(a)*np.exp(-2*(np.pi/S)**2*((FX*sx)**2+(FY*sy)**2)), s=(S, S)).astype('f4')
def noise(sx, sy=None):                 # repeating noise with blots of about this many pixels, mean 0, deviation 1
    n = spread(rng.standard_normal((S, S)).astype('f4'), sx, sy or sx); return (n-n.mean())/n.std()
def step(a, at, soft): t = np.clip((a-at)/soft+.5, 0, 1); return t*t*(3-2*t)
def trail(a, length):                   # a smear towards the back of the part
    k = np.exp(-np.arange(S)/length); k = (k/k.sum())[:, None]; return np.fft.irfft(np.fft.rfft(a, axis=0)*np.fft.rfft(k, axis=0), n=S, axis=0).astype('f4')


class Panels:
    """An irregular riveted skin: seams, rivets, hatches, and a number for each sheet."""
    def __init__(s):
        rows = [0, 430, 830, 1290, 1650, S]; s.sheets = []; r = np.random.default_rng(44)
        for a, b in zip(rows, rows[1:]):
            x = int(r.integers(40, 300)); first = x
            while x < first+S:
                w = int(r.integers(250, 620)); w = first+S-x if first+S-x-w < 240 else w
                s.sheets.append((x, a, x+w, b)); x += w
        big = [Image.new('L', (S+80, S+80), 0) for _ in range(3)]; seam, rivet, hatch = (ImageDraw.Draw(i) for i in big); o = 40
        s.tone = np.zeros((S, S), 'f4'); s.sheet = np.zeros((S, S), 'i4')
        for i, (x0, y0, x1, y1) in enumerate(s.sheets):
            t = float(r.normal()); s.tone[y0:y1, np.arange(x0, x1) % S] = t; s.sheet[y0:y1, np.arange(x0, x1) % S] = i
            for d in (-S, 0, S):
                a, b = x0+d+o, x1+d+o
                seam.line((a, y0+o, a, y1+o), fill=255, width=2)
                for y in (y0, y1): seam.line((a, y+o, b, y+o), fill=255, width=2); seam.line((a, y+o-S, b, y+o-S), fill=255, width=2)
                dot = lambda x, y: rivet.ellipse((x-1.6, y-1.6, x+1.6, y+1.6), fill=255)
                ny, nx = max(2, round((y1-y0-16)/15)), max(2, round((x1-x0-16)/15))
                for k in range(ny+1):
                    y = y0+8+(y1-y0-16)*k/ny+o; dot(a+8, y); dot(b-8, y)
                    for m in range(1, max(1, round((x1-x0)/190))):                      # a stringer behind the sheet
                        if k % 2 == 0: dot(a+(x1-x0)*m/max(1, round((x1-x0)/190)), y)
                for k in range(nx+1): x = a+8+(x1-x0-16)*k/nx; dot(x, y0+8+o); dot(x, y1-8+o)
                if i % 5 == 2:                                                          # an access hatch, screwed on
                    cx, cy, w, h = (a+b)/2+23, (y0+y1)/2+o, 46, 62
                    hatch.rounded_rectangle((cx-w, cy-h, cx+w, cy+h), 14, outline=255, width=2)
                    for u in (-1, -.33, .33, 1):
                        for v in (-1, 1): dot(cx+u*(w-9), cy+v*(h-9)); dot(cx+v*(w-9), cy+u*(h-9))
                if i % 7 == 4:                                                          # a filler cap
                    cx, cy = a+(x1-x0)*.7, y0+(y1-y0)*.4+o; hatch.ellipse((cx-24, cy-24, cx+24, cy+24), outline=255, width=2); hatch.line((cx-9, cy, cx+9, cy), fill=255, width=3)
        get = lambda im: np.asarray(im, 'f4')[o:o+S, o:o+S]/255
        s.seam, s.rivet, s.hatch = (get(i.filter(ImageFilter.GaussianBlur(.6))) for i in big)
        s.lines = np.clip(s.seam+s.hatch, 0, 1); s.near = spread(s.lines, 9, 9); s.near /= s.near.max()
        s.oil = noise(150, 150)*.6                                                       # sheets buckle a little between their rivets
        s.height = -2.0*s.lines+.5*s.rivet+s.tone*.05


def normal(H, name):
    dx, dy = np.roll(H, -1, 1)-np.roll(H, 1, 1), np.roll(H, -1, 0)-np.roll(H, 1, 0)
    n = np.dstack([-dx, dy, np.full_like(H, 2)]); n /= np.linalg.norm(n, axis=2, keepdims=True); keep(n*.5+.5, name+'_NRM')
def keep(a, name): Image.fromarray((np.clip(a, 0, 1)*255+.5).astype('u1')).save(f'{OUT}/{name}.png')
c = lambda *v: np.array(v, 'f4')/255


def worn(P, colors, zones, name, chips=1., dirt=1., fade=1.):
    """Paint on a riveted skin: a bit of fading, dirt that gathers at the seams and is blown back, bare metal at some edges."""
    rgb = sum(z[..., None]*k for z, k in zip(zones, colors))
    big, mid, fine = noise(170), noise(28), noise(1.2)
    light = 1+.060*fade*big+.030*mid+.012*fine+.035*P.tone
    light += .11*fade*step(noise(70, 190), .5, 2.4)                                     # sun-bleached streaks
    rgb = rgb*light[..., None]; rgb = rgb+(rgb.mean(2, keepdims=True)*1.08-rgb)*np.clip(.10*fade*(1+big), 0, .35)[..., None]
    grime = np.clip(trail(P.lines*np.clip(.6+.7*noise(14, 5), 0, 2), 70)*9, 0, 1)*.16+P.near*.13+.05*step(mid+big, .8, 2)
    rgb = rgb*(1-dirt*grime)[..., None]+c(46, 40, 33)*(dirt*grime*.35)[..., None]
    rgb *= (1-.55*P.lines-.10*P.rivet)[..., None]
    lit = np.roll(P.lines, 2, 0)*(1-P.lines); rgb *= (1+.10*lit)[..., None]
    edge = spread(P.lines+.25*P.rivet, 3, 3); chip = step(edge*3.2+.40*noise(2)+.42*noise(45, 25), 2.35, .3)*(edge > .1)*(P.lines < .4)*chips*.85
    chip = np.clip(chip, 0, 1)
    rgb = rgb*(1-chip[..., None])+c(148, 150, 150)*(.92+.08*fine)[..., None]*chip[..., None]
    shine = np.clip(.16+.03*mid-.05*grime+.35*chip, .03, 1)
    keep(np.dstack([rgb, shine]), name); return rgb, shine, chip


def bare(P):
    fine = noise(1, 26); cross = noise(26, 1); way = (P.sheet*7 % 3 == 0); grain = np.where(way, cross, fine); mid, big = noise(30), noise(200)
    smear = noise(70, 9)*.5+noise(8, 60)*.5
    light = .665+.040*P.tone+.013*grain+.016*mid+.016*big+.012*smear
    grime = np.clip(trail(P.lines*np.clip(.5+.8*noise(14, 5), 0, 2), 90)*9, 0, 1)*.13+P.near*.09
    light = light*(1-grime)*(1-.6*P.lines-.16*P.rivet)*(1+.10*np.roll(P.lines, 2, 0)*(1-P.lines))
    warm = (.006*P.tone+.01*big)[..., None]*c(255, 60, -200)*.45
    rgb = light[..., None]*np.array((.985, 1, 1.02), 'f4')+warm*.5
    shine = np.clip(.66+.05*P.tone+.03*mid+.015*grain-.9*grime-.3*P.lines, .1, .9)
    keep(np.dstack([rgb, shine]), 'kerbach_skin_bare'); return rgb, shine


def corrugated():
    """Sheets with 5 cm waves, overlapping here and there, dull metal with a grey bloom."""
    n = 80; x = np.arange(S); wave = np.cos(x*2*np.pi*n/S).astype('f4')[None, :].repeat(S, 0); r = np.random.default_rng(5)
    im = Image.new('L', (S, S), 0); D = ImageDraw.Draw(im); tone = np.zeros((S, S), 'f4')
    cols = [0, 460, 1000, 1434, S]                                                     # sheets side by side, their ends staggered
    for a, b in zip(cols, cols[1:]):
        cut = sorted((r.integers(0, S)+np.array([0, 640, 1330])) % S)
        for i, y in enumerate(cut):
            nxt = cut[(i+1) % 3]; span = np.arange(y, nxt if nxt > y else nxt+S) % S; tone[np.ix_(span, np.arange(a, b))] = r.normal()
            D.line((a, int(y), b, int(y)), fill=255, width=3)
            for k in range(a//26, b//26): D.ellipse((k*25.6+11, y+7, k*25.6+15, y+11), fill=150)
        D.line((a, 0, a, S), fill=130, width=2)
    line = np.asarray(im.filter(ImageFilter.GaussianBlur(.7)), 'f4')/255
    mid, big, fine = noise(30, 60), noise(180), noise(1.2)
    grime = np.clip(trail(line, 120)*8, 0, 1)*.16*np.clip(1+.6*noise(12, 40), 0, 2)
    light = (.60+.028*tone+.018*mid+.02*big+.010*fine)*(.86+.14*wave)*(1-.5*line)*(1-grime)
    rgb = light[..., None]*np.array((.99, 1, 1.0), 'f4'); shine = np.clip(.42+.03*mid+.03*tone-.6*grime+.05*wave, .1, .8)
    keep(np.dstack([rgb, shine]), 'kerbach_skin_corrugated'); return rgb, shine, wave*3.4-line*2


def hexes():
    """Printed fabric of 1917: uneven six-sided patches in five colors, laid so that no two alike touch. Returns the color of each point."""
    nx, ny = 20, 20; r = np.random.default_rng(8); yy, xx = np.mgrid[0:S, 0:S].astype('f4')
    # a warp gives the sides their uneven lengths, the same for every fourth patch, as in the print
    xx = xx+26*np.sin(2*np.pi*(yy*ny/2/S)+1)+7*np.sin(2*np.pi*yy*ny/4/S); yy = yy+20*np.sin(2*np.pi*xx*nx/4/S)
    best = np.full((S, S), 1e9, 'f4'); second = best.copy(); which = np.zeros((S, S), 'i4')
    j0 = np.floor(yy/S*ny).astype('i4')
    for dj in (-1, 0, 1, 2):
        j = j0+dj; off = .5*(j % 2)
        i0 = np.floor(xx/S*nx-off).astype('i4')
        for di in (0, 1):
            i = i0+di; d = ((xx/S*nx-(i+off))*S/nx)**2+((yy/S*ny-j)*S/ny)**2; near = d < best
            second = np.where(near, best, np.minimum(second, d)); best = np.where(near, d, best); which = np.where(near, (i % nx)+2*(j % ny), which)
    # neighbours are 1 along a row and 2 or 3 between rows apart: never a multiple of 5
    return which % 5, np.sqrt(second)-np.sqrt(best)


def fabric(rgb, name, bright=1.):
    """Doped linen over ribs and stringers: a weave, tapes over the ribs, light coming through a little less where wood is behind it."""
    yy, xx = np.mgrid[0:S, 0:S]; weave = (np.sin(xx*np.pi*.5)*np.sin(yy*np.pi*.5)).astype('f4')
    im = Image.new('L', (S, S), 0); st = Image.new('L', (S, S), 0); D = ImageDraw.Draw(im); Q = ImageDraw.Draw(st)
    for y in range(180, S, 410):
        D.rectangle((0, y-13, S, y+13), fill=255)
        for x in range(0, S, 20): Q.line((x, y-3, x+7, y+3), fill=255, width=2)
    tape = np.asarray(im, 'f4')/255; edge = np.clip(np.abs(np.roll(tape, 1, 0)-tape), 0, 1); stitch = np.asarray(st.filter(ImageFilter.GaussianBlur(.8)), 'f4')/255
    x = np.arange(S); ridge = np.exp(-(((x+S/20) % (S/10)-S/20)/7.)**2).astype('f4')[None, :].repeat(S, 0); sag = np.cos(x*2*np.pi*10/S).astype('f4')[None, :]
    big, mid = noise(170), noise(24); dirt = .06*step(noise(50, 160)+.5*big, .5, 2)+np.clip(trail(edge, 60)*7, 0, 1)*.05
    k = bright*(1+.04*big+.02*mid+.016*noise(1)+.012*weave+.05*ridge-.05*tape-.10*edge-.12*stitch)*(1-dirt)
    out = np.clip(rgb*k[..., None], 0, 1); shine = np.clip(.10+.02*mid+.02*ridge, .02, 1)
    if name: keep(np.dstack([out, shine]), name)
    return out, shine, ridge*2.2+sag*2.5+tape*1.0+weave*.12+stitch*.8


def zones_of(kind):
    if kind == 'olive': return [np.ones((S, S), 'f4')], [c(92, 88, 66)]
    if kind == 'disruptive':            # RAF: dark earth and dark green in broad waves with a soft edge
        a = step(noise(150, 190)+.10*noise(30), 0, .10); return [1-a, a], [c(126, 106, 80), c(76, 84, 66)]
    # Luftwaffe: pale blue-grey, uneven clouds of two greys from a spray gun, thicker in some places than in others
    thick = .55*noise(210); a = np.clip(step(noise(19)+.45*noise(8)+thick, 1.15, 1.7), 0, .85); b = np.clip(step(noise(26)+.4*noise(10)+thick, .85, 1.9), 0, .8)
    return [(1-a)*(1-b), a, (1-a)*b], [c(150, 161, 163), c(88, 95, 90), c(112, 114, 114)]


FABRIC = [c(68, 71, 82), c(98, 80, 84), c(134, 118, 88), c(84, 94, 80), c(98, 108, 114)]
WHITE = c(222, 223, 225)


def small(*bands):                      # the maps for recoloring at half the size, which is plenty
    a = np.dstack([np.broadcast_to(np.asarray(b, 'f4'), (S, S)) for b in bands]); return a.reshape(S//2, 2, S//2, 2, -1).mean((1, 3))


def group(kinds):
    """Paints these skins, always the same ones together and in this order, because they draw on the same row of random numbers."""
    global rng
    rng = np.random.default_rng(1917); P = Panels(); done = {}; one, none = np.ones((S, S), 'f4'), np.zeros((S, S), 'f4')
    def maps(name, rgb, shine, metal, zones, base=None):
        """The mask, and the metal map unless a base skin's is used; returns the picture's mean brightness, metal and shine in each zone, for TU."""
        zones = [np.clip(z, 0, 1) for z in zones]+[none]*(3-len(zones)); keep(small(*zones), name+'_MASK')
        if base is None: keep(small(metal, one, none, shine), name+'_MET')
        full = lambda a: [float((a*z).sum()/z.sum()) if z.any() else float(a.mean()) for z in zones]
        return [','.join(f'{v:.3f}' for v in full(a)) for a in (np.clip(rgb, 0, 1)@np.array((.299, .587, .114), 'f4'), np.broadcast_to(metal, (S, S)), shine)]
    normal(P.height+P.oil, 'kerbach_skin_bare')
    for k in kinds:
        n = 'kerbach_skin_'+k
        if k == 'bare': rgb, shine = bare(P); done[k] = maps(n, rgb, shine, .92*one, [one])
        elif k == 'corrugated':
            rgb, shine, h = corrugated(); normal(h, n); done[k] = maps(n, rgb, shine, .5*one, [one])
        elif k == 'lozenge':
            w, d = hexes(); fade = 1-.10*(1-step(d, 4, 6)); normal(fabric(np.stack(FABRIC)[w]*fade[..., None], n)[2], n)
            done[k] = ([(w == 2)*one, ((w == 1) | (w == 3))*one, ((w == 0) | (w == 4))*one], n, 'linen')
        elif k == 'linen':              # the same fabric undyed, for recoloring
            rgb, shine, h = fabric(np.broadcast_to(WHITE, (S, S, 3)), n); done[k] = (rgb, shine, none); keep(small(none, one, none, shine), n+'_MET')
        elif k == 'worn':               # the same paint in white, for recoloring
            rgb, shine, chip = worn(P, [WHITE], [one], n, chips=.8); done[k] = (rgb, shine, chip); keep(small(chip, one, none, shine), n+'_MET')
        else:
            z, col = zones_of(k); worn(P, col, z, n, chips=1 if k != 'mottle' else .7); done[k] = (z, n, 'worn')
    done['maps'] = maps; return done


def paint_all(folder):
    """Paints every large skin. Returns for each the mean values that Textures Unlimited needs."""
    global OUT
    OUT = folder; result = {}; bases = {}
    for kinds in (['worn', 'linen'], ['bare', 'olive', 'disruptive'], ['mottle', 'corrugated', 'lozenge']):
        done = group(kinds); maps = done.pop('maps')
        for k, v in done.items():
            if k in ('worn', 'linen'): bases[k] = v
            elif isinstance(v, list): result[k] = v
            else: zones, n, base = v; rgb, shine, metal = bases[base]; result[k] = maps(n, rgb, shine, metal, [z*(1-metal) for z in zones], base)
    return result


if __name__ == '__main__': print(paint_all(sys.argv[1]))
