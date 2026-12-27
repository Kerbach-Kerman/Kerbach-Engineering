"""American AN-M64 500 lb general purpose bomb: model and its own picture. Usage: python bomb_anm64.py OUTDIR (OUTDIR = GameData/KerbachEngineering/Bombs)
Writes bomb_anm64.mu and kerbach_bomb_anm64.png; the .cfg is written by hand and lives in the mod folder.
Shape from Navy bomb data drawing 82-0-74 (August 1942). All measurements here are inches behind the front of the case; a = degrees from the top, over the left side.
BDArmory bombs point along Unity +Z with +Y towards the aircraft (guns point the other way). The part's origin is the real centre of gravity, midway between the lugs."""
from jetkit import *
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
IN, CG, S, PX = .0254, 22.6, 1024, 18                   # PX = pixels per inch
CASE = [(0, 1.45), (2, 3.95), (5.5, 5.95), (11, 7.09), (36.3, 7.09), (43.1, 4.35), (46.2, 4.2)]        # outline (x, radius)
FIN = [(43.1, 4.2), (47.5, 9.47), (56.3, 9.47), (57.06, 8.7), (57.06, 5.4), (49.0, 5.4), (46.0, 4.0)]
SEG, BOX, X0 = 16, 5.6, 48.3                            # sides of the case; box struts: distance from the axis at the fins, front edge
A = dict(case=(8, 8, 832, 802), fin=(8, 822, 254, 101), strut=(274, 822, 158, 143), base=(444, 822, 156, 156), vane=(612, 822, 90, 90), steel=(856, 8, 60, 60), dark=(856, 80, 60, 60), brass=(856, 152, 60, 60), olive=(856, 224, 60, 60), eye=(856, 296, 60, 60))
def uv(n, u, v): x, y, w, h = A[n]; return (x+u*w)/S, 1-(y+v*h)/S
def P(x, r, a, off=0):
    """Point at x, r, a; off = sideways."""
    a = math.radians(a); return V((-r*math.sin(a)-off*math.cos(a), CG-x, r*math.cos(a)-off*math.sin(a)))*IN

class B(Mesh):
    def face(s, pts, uvs, out):                         # turned so that it faces out
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        if n.dot(out) < 0: pts, uvs = pts[::-1], uvs[::-1]
        s.quad(pts, uvs)
    def round(s, name, pts, seg, whole=False, at=0):
        for (x0, r0), (x1, r1) in zip(pts, pts[1:]):
            for j in range(seg):
                a0, a1 = 360*j/seg, 360*(j+1)/seg; t = lambda x, a: uv(name, x/46.2, a/360) if whole else uv(name, .2+.6*(a/360), .2+.6*(x-pts[0][0])/(pts[-1][0]-pts[0][0]+1e-9))
                q = [(P(x0, r0, a0), t(x0, a0)), (P(x1, r1, a0), t(x1, a0)), (P(x1, r1, a1), t(x1, a1)), (P(x0, r0, a1), t(x0, a1))]
                m = math.radians((a0+a1)/2); s.face([p for p, _ in q], [w for _, w in q], V((-math.sin(m), (r1-r0)/(x1-x0) if x1 != x0 else 0, math.cos(m))))
    def cap(s, name, x, r, seg, front):
        s.face([P(x, r, 360*j/seg) for j in range(seg)], [uv(name, .5+.5*math.sin(2*math.pi*j/seg), .5-.5*math.cos(2*math.pi*j/seg)) for j in range(seg)], V((0, 1 if front else -1, 0)))
    def lug(s, x, a, h, l=1.5):
        """Suspension lug: a tapered block with a painted eye."""
        q = lambda dx, r, w: P(x+dx, r, a, w); r0, r1 = 6.95, 7.09+h; U = lambda n, k: [uv(n, .3, .3), uv(n, .7, .3), uv(n, .7, .7), uv(n, .3, .7)][:k]; o = P(0, 1, a)-P(0, 0, a); t = P(0, 0, a, 1)-P(0, 0, a)
        for i in (1, -1):
            s.face([q(-l, r0, i*.45), q(l, r0, i*.45), q(.55, r1, i*.35), q(-.55, r1, i*.35)], [uv('eye', *k) for k in ((0, 1), (1, 1), (.68, 0), (.32, 0))], t*i)
            s.face([q(i*l, r0, -.45), q(i*l, r0, .45), q(i*.55, r1, .35), q(i*.55, r1, -.35)], U('steel', 4), V((0, -i, 0)))
        s.face([q(-.55, r1, .35), q(.55, r1, .35), q(.55, r1, -.35), q(-.55, r1, -.35)], U('steel', 4), o)

def build(out):
    root, _ = start('bomb_anm64'); mat = bpy.data.materials.new('kerbach_bomb_anm64'); p = mat.mumatprop; p.shaderName = 'KSP/Diffuse'
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    t = p.texture.properties.add(); t.name, t.tex, t.type = '_MainTex', 'kerbach_bomb_anm64', 0; t = p.color.properties.add(); t.name, t.value = '_Color', (1, 1, 1, 1)
    m = B(0); m.round('case', CASE, SEG, True); m.cap('base', 46.2, 4.2, SEG, False)
    x_ = lambda x, r: uv('fin', (x-43)/14.1, (9.6-r)/5.6)
    for a in (45, 135, 225, 315):                       # fins stand at 45 degrees to the lugs, clear of the wing
        side = P(0, 0, a, 1)-P(0, 0, a); up = P(0, 1, a)-P(0, 0, a)
        for i in (1, -1): m.face([P(x, r, a, i*.1) for x, r in FIN], [x_(x, r) for x, r in FIN], side*i)
        for (x0, r0), (x1, r1), o in ((FIN[0], FIN[1], up+V((0, IN, 0))), (FIN[1], FIN[2], up), (FIN[2], FIN[3], up), (FIN[3], FIN[4], V((0, -1, 0)))):
            m.face([P(x0, r0, a, .1), P(x1, r1, a, .1), P(x1, r1, a, -.1), P(x0, r0, a, -.1)], [uv('olive', *q) for q in ((.3, .3), (.7, .3), (.7, .5), (.3, .5))], o)
        o = P(0, 1, a+45)-P(0, 0, a+45); q = [P(X0, BOX, a), P(57.06, BOX, a), P(57.06, BOX, a+90), P(X0, BOX, a+90)]; w = [uv('strut', *k) for k in ((0, 0), (1, 0), (1, 1), (0, 1))]
        m.face(q, w, o); m.face(q[:], w[:], -o)
    m.lug(15.55, 0, 1.29); m.lug(29.58, 0, 1.29); m.lug(22.6, 180, 1.7)
    m.round('brass', [(-1.15, 1.1), (0, 1.45)], 8); m.cap('steel', -1.15, 1.1, 8, True); m.round('dark', [(-2.1, .35), (-1.15, .35)], 4); m.cap('dark', -2.1, .35, 4, True)      # nose fuze AN-M103
    for a in (90, 270):                                 # its arming vane, two blades
        q = [P(-1.95, .3, a, -.35), P(-1.95, 3.2, a, -.55), P(-1.55, 3.2, a, .55), P(-1.55, .3, a, .35)]; w = [uv('steel', *k) for k in ((.2, .2), (.8, .2), (.8, .8), (.2, .8))]
        m.face(q, w, V((0, 1, 0))); m.face(q[:], w[:], V((0, -1, 0)))
    m.round('steel', [(46.2, .5), (55.2, .5)], 5); m.cap('vane', 55.2, 2.2, 8, True); m.cap('vane', 55.3, 2.2, 8, False)      # tail fuze AN-M101A2
    o = m.obj('Bomb', mat, root); n = len(o.data.polygons); print(n, 'triangles', [round(d, 3) for d in o.dimensions]); assert n <= 400
    hull(o, 'CaseHull', [P(x, r, 360*j/10) for x, r in (CASE[0], CASE[2], CASE[3], CASE[4], CASE[6]) for j in range(10)], 0)
    hull(o, 'TailHull', [P(x, r, a) for x, r in (FIN[0], FIN[1], FIN[3]) for a in (45, 135, 225, 315)], 0)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=out+'/bomb_anm64.mu'))

def paint(out):
    Q = 3; N = S*Q; rng = np.random.default_rng(64); q = lambda *a: [round(v*Q) for v in a]; OLIVE, YELLOW, LIT, DARK = (84, 86, 56), (206, 166, 48), (116, 118, 84), (44, 46, 30)
    im = Image.new('RGB', (N, N), OLIVE); D = ImageDraw.Draw(im); shade = Image.new('L', (N, N), 0); H = ImageDraw.Draw(shade); mark = Image.new('RGBA', (N, N), (0, 0, 0, 0)); T = ImageDraw.Draw(mark)
    x, y, w, h = A['case']; X = lambda i: x+i*w/46.2
    for i in (11, 36.3, 43.1): D.rectangle(q(X(i)-1.5, y-6, X(i)+.5, y+h+6), fill=DARK); D.rectangle(q(X(i)+.5, y-6, X(i)+1.7, y+h+6), fill=LIT)      # where the case is formed, and the fin sleeve
    H.rectangle(q(X(43.1)-8, y-6, X(43.1), y+h+6), fill=110); H.rectangle(q(x-6, y-6, X(1), y+h+6), fill=120)
    for i, wide in ((1.3, 1), (39.5, 1), (22.6, .25)): T.rectangle(q(X(i-wide/2), y-6, X(i+wide/2), y+h+6), fill=YELLOW+(255,))      # 1 inch bands at nose and tail, 1/4 inch at the centre of gravity
    for i, at, half in ((15.55, 0, 2.3), (29.58, 0, 2.3), (22.6, .5, 2.6)):                                                       # welded lug plates
        for k in ((0, 1) if at == 0 else (.5,)): cy = y+k*h; H.ellipse(q(X(i-half)-5, cy-26, X(i+half)+5, cy+26), fill=130); D.rounded_rectangle(q(X(i-half), cy-19, X(i+half), cy+19), 8*Q, fill=(94, 96, 64), outline=DARK, width=Q)
    font = lambda z: ImageFont.truetype(os.path.dirname(os.path.abspath(__file__))+'/SairaStencilOne-Regular.ttf', round(z*Q))
    tag = Image.new('RGBA', q(X(35)-X(12), 150), (0, 0, 0, 0)); G = ImageDraw.Draw(tag); K = (20, 20, 17, 255); c1, c2 = (X(17)-X(12))*Q, (X(29.4)-X(12))*Q      # black stencils either side of the thin band
    G.text((c1, 48*Q), 'G.P. 500 LB', K, font(27), anchor='mm'); G.text((c1, 90*Q), 'AN-M64A1', K, font(33), anchor='mm'); G.text((c2, 42*Q), 'COMP B', K, font(33), anchor='mm'); G.text((c2, 78*Q), 'KERBACH ENGINEERING', K, font(16), anchor='mm'); G.text((c2, 102*Q), 'LOT 0064-1944', K, font(12), anchor='mm')
    mark.alpha_composite(tag, tuple(q(X(12), y+h*.25-75)))          # left side; the right side is the same, turned over
    cut = round((X(22.6)-X(12))*Q); front, back = tag.crop((0, 0, cut-6*Q, tag.height)), tag.crop((cut+6*Q, 0, *tag.size))
    for part, i in ((front, 12), (back, 23)): mark.alpha_composite(part.rotate(180), tuple(q(X(i), y+h*.75-75)))
    x, y, w, h = A['fin']; F = lambda i, r: (x+(i-43)/14.1*w, y+(9.6-r)/5.6*h)
    D.line([v*Q for p in FIN[:4] for v in F(*p)], fill=LIT, width=3*Q); H.rectangle(q(*F(43, 5.0), *F(57.2, 3.9)), fill=110)
    for i in np.linspace(48.8, 56.6, 9): cx, cy = F(i, 6.0); D.ellipse(q(cx-2.6, cy-2.2, cx+3.2, cy+3.4), fill=DARK); D.ellipse(q(cx-2.6, cy-2.6, cx+2.6, cy+2.6), fill=(100, 102, 70)); D.ellipse(q(cx-1.6, cy-1.8, cx+.4, cy+.2), fill=LIT)
    x, y, w, h = A['strut']; H.rectangle(q(x-4, y-4, x+w+4, y+h+4), fill=90); H.rectangle(q(x+8, y+10, x+w-6, y+h-10), fill=0); D.rectangle(q(x+w-2, y, x+w+3, y+h), fill=LIT); D.rectangle(q(x-3, y, x+2, y+h), fill=LIT)
    for k in (.05, .95): D.line(q(x, y+k*h, x+w, y+k*h), fill=DARK, width=Q)
    x, y, w, h = A['base']; c = (x+w/2, y+h/2); H.ellipse(q(x, y, x+w, y+h), fill=130)
    for r, col in ((60, (62, 64, 44)), (44, (112, 114, 112)), (30, (58, 60, 60)), (20, (134, 136, 136))): D.regular_polygon((c[0]*Q, c[1]*Q, r*Q), 6 if r == 44 else 40, fill=col)
    x, y, w, h = A['vane']; D.rectangle(q(x-5, y-5, x+w+5, y+h+5), fill=(24, 24, 24)); c = (x+w/2, y+h/2)
    for k in range(8):
        t = math.pi*k/4; f = lambda r, s_: ((c[0]+r*math.cos(t+s_))*Q, (c[1]+r*math.sin(t+s_))*Q); D.polygon([f(8, -.4), f(44, -.21), f(44, .21), f(8, .4)], fill=(132, 134, 134)); D.line([f(8, -.4), f(44, -.21)], fill=(188, 190, 190), width=Q)
    D.ellipse(q(c[0]-14, c[1]-14, c[0]+14, c[1]+14), fill=(98, 100, 100)); D.ellipse(q(c[0]-6, c[1]-6, c[0]+6, c[1]+6), fill=(160, 140, 84))
    for n, col in dict(steel=(124, 126, 122), dark=(58, 60, 60), brass=(164, 138, 78), olive=(98, 100, 68)).items(): x, y, w, h = A[n]; D.rectangle(q(x-5, y-5, x+w+5, y+h+5), fill=col)
    x, y, w, h = A['eye']; D.rectangle(q(x-5, y-5, x+w+5, y+h+5), fill=(124, 126, 122)); D.ellipse(q(x+21, y+12, x+39, y+40), fill=(22, 23, 20)); D.arc(q(x+20, y+11, x+40, y+41), 20, 160, fill=(170, 172, 168), width=2*Q)
    small = lambda i: np.asarray(i.resize((S, S), Image.BOX), 'f4'); noise = lambda n: (lambda a: (a-a.mean())/a.std()*.2)(np.asarray(Image.fromarray((rng.random((n, n))*255).astype('u1')).resize((S, S), Image.BICUBIC), 'f4'))
    blot, mid, fine = noise(14), noise(120), noise(700); rgb = small(im); b = small(mark); al = b[..., 3:]/255; wear = np.clip(1.2-np.clip((mid+.5*fine-.42)*5, 0, 1), .15, .94)[..., None]; col = np.where(al > 0, b[..., :3]/np.maximum(al, 1e-3), 0)
    rgb = rgb*(1-al*wear)+np.minimum(col, 255)*al*wear; rgb *= (1+.22*blot+.14*mid+.08*fine)[..., None]; rgb *= (1-.42*np.asarray(shade.resize((S, S), Image.BOX).filter(ImageFilter.GaussianBlur(4)), 'f4')/255)[..., None]
    chip = np.clip((mid*.8+fine*.7+blot*.4-.42)*7, 0, 1)[..., None]*.55; rgb = rgb*(1-chip)+np.array((122, 122, 112), 'f4')*chip                  # scuffs down to bare metal
    Image.fromarray(np.clip(rgb, 0, 255).astype('u1')).save(out+'/kerbach_bomb_anm64.png')

if __name__ == '__main__': paint(sys.argv[1]); build(sys.argv[1])
