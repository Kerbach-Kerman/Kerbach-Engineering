"""A rough picture of a designed gun's shot without KSP: the emitters of Blast.cs drawn by hand over a render. Usage: blast_preview.py DUMP.json OUT.jpg CALIBER BRAKE(0/1)     (DUMP.json from ../../gundesign/tests/guns.sh, one gun)
Three pictures: BDArmory's flash as it was, the new one at the shot, and half a second later in an aircraft that stands still. The numbers are copied from Blast.cs; KSP's own shader may look a little different."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE+'/../../../showcase')
import kit, bpy, numpy as np
from bpy_extras.object_utils import world_to_camera_view
from mathutils import Vector as V, Matrix as M
from PIL import Image, ImageDraw, ImageFont
j = json.load(open(sys.argv[1]))[0]; cal = float(sys.argv[3]); c = cal/1000; brake = sys.argv[4] == '1'; W, H = 1100, 620; P = kit.PARTS; ax = lambda p: (p[2], -p[0], p[1])
kit.start(W, H, 24); kit.mesh('Gun', [ax(p) for p in j['v']], [ax(p) for p in j['n']], j['uv'], [(a, c_, b) for a, b, c_ in j['t'] if len({a, b, c_}) == 3], kit.painted('kerbach_guns', P+'/kerbach_guns.png', P+'/kerbach_guns_NRM.png'))
S = kit.S; S.render.film_transparent = True; S.view_settings.exposure = .3
for d, p in (((-.6, -.6, .8), 2.6), ((-.3, .9, .4), 1.1)): kit.sun(d, p)
z0 = min(p[2] for p in j['v']); y0 = np.mean([p[1] for p in j['v'] if p[2] < z0+.02]); mouth = V(ax((0, y0, z0)))
bpy.ops.mesh.primitive_cube_add(size=.01, location=mouth+V((-30*c, 0, 12*c))); bpy.context.object.hide_render = False; kit.camera(None, (-.35, -1, .25), 85, [o for o in bpy.data.objects if o.type == 'MESH']); cam = S.camera; bpy.data.objects['Cube'].hide_render = True
f = kit.TMP+'/g.png'; S.render.filepath = f; bpy.ops.render.render(write_still=True); gun = Image.open(f).convert('RGBA').resize((W, H)); tex = {k: np.asarray(Image.open(f'{P}/kerbach_{k}.png').convert('RGBA'), 'f4')/255 for k in ('flash', 'smoke')}; rng = np.random.default_rng(3)
def pix(p): q = world_to_camera_view(S, cam, V(p)); return q.x*W, (1-q.y)*H, q.z
def size(p, s): a, b = pix(p), pix(V(p)+cam.matrix_world.to_3x3()@V((s, 0, 0))); return abs(b[0]-a[0])
def sprite(img, kind, at, s, color, a, add):
    n = max(3, int(size(at, s))); x, y, _ = pix(at); t = np.asarray(Image.fromarray((tex[kind]*255).astype('u1')).resize((n, n)).rotate(rng.uniform(0, 360)), 'f4')/255; x0, y0_ = int(x-n/2), int(y-n/2); X0, Y0, X1, Y1 = max(0, x0), max(0, y0_), min(W, x0+n), min(H, y0_+n)
    if X1 <= X0 or Y1 <= Y0: return
    t = t[Y0-y0_:Y1-y0_, X0-x0:X1-x0]; al = t[..., 3:]*a; q = img[Y0:Y1, X0:X1]; q[:] = q+t[..., :3]*np.array(color)*al if add else q*(1-al)+t[..., :3]*np.array(color)*al
def grow(g, life, u): e = (1+g)**life; k = u*u*(3-2*u); return 1+(e-1)*k
def key(cols, u): i = min(3, int(u*4)); k = u*4-i; return [a+(b-a)*k for a, b in zip(cols[i], cols[i+1])]
def burst(img, kind, at, turn, shape, s, life, n, speed, stray, g, cols, t, dim, add):
    out = []
    for _ in range(n):
        d = rng.normal(size=3); d *= rng.uniform()**(1/3)/np.linalg.norm(d); l = rng.uniform(*life)
        if t > l: continue
        p = np.array(shape)*d+np.array((0, 0, speed))*t+rng.uniform(-stray, stray, 3)*t; p = M.Rotation(math.radians(turn), 3, 'Y')@V(p)+V(at); col = key(cols, t/l); out.append((mouth+V((-p[2], p[0], p[1])), rng.uniform(*s)*grow(g, l, t/l), col))
    for p, z, col in out: sprite(img, kind, p, z, np.clip(np.array(col[:3])*dim, 0, 1), min(1, col[3]*dim), add)
FIRE = [(1, 1, .92, 1), (1, .86, .55, .9), (1, .62, .26, .6), (.9, .38, .12, .28), (.5, .2, .08, 0)]; SMOKE = [(.95, .86, .74, .85), (.92, .88, .82, .62), (.96, .95, .92, .38), (1, 1, 1, .16), (1, 1, 1, 0)]; WHITE = [(1, 1, 1, 1), (1, 1, 1, .7), (1, 1, 1, .55), (1, 1, 1, .4), (1, 1, 1, 0)]
def scene(t, new, lit=0):
    top, low = np.array((.42, .55, .70)), np.array((.72, .78, .82)); k = np.linspace(0, 1, H)[:, None, None]; img = np.broadcast_to(top*(1-k)+low*k, (H, W, 3)).copy()
    def smoke():
        if new:
            burst(img, 'smoke', (0, 0, 13*c), 0, (3*c, 3*c, 13*c), (8*c, 17*c), (1.1, 2.8), 17, 25*c, 14*c, .75, SMOKE, t, .5, False)
            if brake: [burst(img, 'smoke', (q*7*c, 0, -4*c), q*110, (2*c, 2*c, 6*c), (6*c, 12*c), (.9, 2.2), 7, 30*c, 10*c, .75, SMOKE, t, .5, False) for q in (-1, 1)]
        else: burst(img, 'smoke', (0, 0, .16), 0, (.04, .04, .2), (.2, .45), (.8, 1.5), 1, 0, .4, .6, [(.35,)*3+(.3,), (.45,)*3+(.2,), (.6,)*3+(.12,), (.65,)*3+(.06,), (.7,)*3+(0,)], t, .5, False)
    smoke(); g = np.asarray(gun, 'f4')/255; img[:] = img*(1-g[..., 3:])+np.clip(g[..., :3]*(1+lit), 0, 1)*g[..., 3:]
    if new:
        burst(img, 'flash', (0, 0, 9*c), 0, (1.2*c, 1.2*c, 9*c), (5*c, 11*c), (.07, .16), 15, 150*c, 40*c, 150, FIRE, t, 1, True); burst(img, 'flash', (0, 0, 2.5*c), 0, (c, c, c), (11*c, 16*c), (.04, .09), 4, 0, 0, 20, FIRE, t, 1, True)
        if brake: [burst(img, 'flash', (q*6*c, 0, -3.5*c), q*110, (c, c, 5*c), (3.5*c, 7.5*c), (.06, .13), 9, 100*c, 25*c, 100, FIRE, t, 1, True) for q in (-1, 1)]
    else: burst(img, 'flash', (0, 0, .16), 0, (.03, .03, .2), (.22, .5), (.02, .04), 14, 0, 0, 0, WHITE, t, 1, True)
    return Image.fromarray((np.clip(img, 0, 1)*255).astype('u1'))
pics = [('Before', scene(.012, False)), ('Now, at the shot', scene(.03, True, .35)), ('Now, half a second later', scene(.5, True))]; sheet = Image.new('RGB', (W, H*3)); d = ImageDraw.Draw(sheet); font = ImageFont.truetype(HERE+'/../../../RacingSansOne-Regular.ttf', 40)
for i, (t, p) in enumerate(pics): sheet.paste(p, (0, H*i)); d.text((18, H*i+12), t, (250, 250, 240), font, stroke_width=2, stroke_fill=(20, 22, 20))
sheet.save(sys.argv[2], quality=90)
