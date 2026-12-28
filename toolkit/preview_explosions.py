"""Moving preview of the explosions, read back from the .mu files. Usage: python preview_explosions.py EXPLOSIONSDIR OUT.mp4 [name ...]
A sketch, not KSP: it plays the emitters the way their numbers read (growth linear, random speeds even) in front of a flat field. White posts are 10 m apart and 2 m high."""
import subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from gunkit import Mu
from explosions import BLASTS, ON
D, OUT = sys.argv[1:3]; names = sys.argv[3:] or list(BLASTS); W, H, FPS = 480, 400, 30; VIEW = dict(blast_small=26, blast_medium=130, blast_cookie=330)
def turn(q, v): w, u = q[0], np.array(q[1:]); return v+2*np.cross(u, np.cross(u, v)+w*v)
def load(name):
    mu = Mu().read(f'{D}/{name}.mu'); rng = np.random.default_rng(3); parts = []
    pics = [np.asarray(Image.open(f'{D}/{t.name}').convert('RGBA')) for t in mu.textures]
    for o in mu.obj.children:
        p = o.particles; one = p.emission[0] == 1; n = 1 if one else round(p.emission[0]*ON); q = o.transform.localRotation
        for i in range(n):
            d = rng.normal(size=3); d *= rng.random()**(1/3)/np.linalg.norm(d)
            v = turn(q, np.array(p.localVelocity)+rng.uniform(-1, 1, 3)*p.rndVelocity); s = turn(q, d*p.shape3d); m = mu.materials[p.count]
            parts.append(dict(t0=0. if one else (i+rng.random())/p.emission[0], life=rng.uniform(*p.energy), size=rng.uniform(*p.size), v=v, s=s, col=np.array(p.colorAnimation), grow=p.sizeGrow, add='Additive' in m.shaderName, pic=Image.fromarray(pics[m.textureProperties['_MainTex'].index]), rot=rng.uniform(0, 360) if p.rndRotation else 0))
    return parts
def frame(parts, t, span, title):
    k = W/span; ground = int(H*.86); im = np.empty((H, W, 3), 'u1'); im[:ground] = (150, 178, 205); im[ground:] = (112, 122, 82); im = Image.fromarray(im); dr = ImageDraw.Draw(im)
    for j in range(-40, 41):
        if abs(j*10*k) < W/2: dr.line([(W/2+j*10*k, ground), (W/2+j*10*k, ground-2*k)], fill='white', width=max(1, int(.25*k)))
    for p in sorted(parts, key=lambda p: (p['add'], p['s'][2]+p['v'][2]*t)):
        a = t-p['t0']
        if not 0 <= a < p['life']: continue
        x, y = (p['s']+p['v']*a)[:2]; c = p['size']*(1+p['grow']*a)*k
        if y*k < -c*.5: continue
        f = a/p['life']*4; i = min(int(f), 3); col = p['col'][i]*(1-f+i)+p['col'][i+1]*(f-i); w = max(2, int(c)); s = p['pic'].resize((min(w, 1400),)*2, Image.BILINEAR)
        if p['rot'] and w > 6: s = s.rotate(p['rot'])
        px, py = int(W/2+x*k-s.width/2), int(ground-y*k-s.height/2); box = (max(px, 0), max(py, 0), min(px+s.width, W), min(py+s.height, ground+int(.06*H)))
        if box[2] <= box[0] or box[3] <= box[1]: continue
        s = np.asarray(s.crop((box[0]-px, box[1]-py, box[2]-px, box[3]-py)), 'f4')/255*col.astype('f4'); b = np.asarray(im.crop(box), 'f4')/255; al = s[..., 3:]
        b = b+s[..., :3]*al if p['add'] else b*(1-al)+s[..., :3]*al; im.paste(Image.fromarray((np.clip(b, 0, 1)*255).astype('u1')), box[:2])
    d = ImageDraw.Draw(im); d.text((10, 8), title, fill='black', font=ImageFont.load_default(17)); return im
if __name__ == '__main__':
    sets = [(load(n), VIEW[n], BLASTS[n]['end'], n) for n in names]; last = max(s[2] for s in sets)+.35; stills = []
    ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W*len(sets)}x{H}', '-r', str(FPS), '-i', '-', '-vf', 'setpts=2*PTS,fps=30', '-pix_fmt', 'yuv420p', '-crf', '20', OUT], stdin=subprocess.PIPE)
    for r in range(int(last*FPS)):
        t = r/FPS; im = Image.new('RGB', (W*len(sets), H))
        for j, (p, span, end, n) in enumerate(sets): im.paste(frame(p if t < end else [], t, span, f'{n}  {t:.2f} s'), (W*j, 0))
        ff.stdin.write(im.tobytes())
        if r in (3, 8, 15, 24, 36, 50): stills.append(im)
    ff.stdin.close(); ff.wait(); s = Image.new('RGB', (stills[0].width, H*len(stills))); [s.paste(i, (0, H*j)) for j, i in enumerate(stills)]; s.save(OUT.rsplit('.', 1)[0]+'.jpg', quality=88)
