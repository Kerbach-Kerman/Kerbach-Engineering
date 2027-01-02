"""Moving pictures of fire and smoke, from a small simulation of hot gas (numpy only). Every picture is our own.
  python3 fire_frames.py sim flame|smoke CACHE.npz       about 3 to 5 minutes each
  python3 fire_frames.py draw CACHE_FOLDER OUT_FOLDER     kerbach_fire.png
One sheet of 8 x 8 pictures. The upper half: a flame, 32 pictures in a loop, its foot on the picture's lower edge. The lower half: 32 pictures of one puff of smoke from young to old. First picture top left, then to the right.
Straight alpha. How a fire uses them: plugin/fire/. Model: a box of cells, gas pushed up by its heat, swirls made stronger by hand, no walls. By eye: a GUESS, not a measured fire."""
import sys, numpy as np
F = np.float32

def sample(a, x, y, z):                                 # a at the places x, y, z (cells), linear between cells; round the sides, not round top and foot
    nx, ny, nz = a.shape[-3:]; z = np.clip(z, 0, nz-1.001); i, j, k = np.floor(x).astype(np.int32), np.floor(y).astype(np.int32), z.astype(np.int32); u, v, w = (x-i).astype(F), (y-j).astype(F), (z-k).astype(F)
    i0, i1, j0, j1 = i % nx, (i+1) % nx, j % ny, (j+1) % ny; f = a.reshape(a.shape[0], -1); row = lambda i, j: (i*ny+j)*nz+k; out = np.zeros((a.shape[0],)+x.shape, F)
    for ii, wi in ((i0, 1-u), (i1, u)):
        for jj, wj in ((j0, 1-v), (j1, v)):
            q = row(ii, jj); p = wi*wj; out += f[:, q]*(p*(1-w)); out += f[:, q+1]*(p*w)
    return out

def sim(kind, out):
    flame = kind == 'flame'; nx, nz = (72, 112) if flame else (88, 104); rng = np.random.default_rng(5 if flame else 8); X = np.meshgrid(np.arange(nx), np.arange(nx), np.arange(nz), indexing='ij'); X = [x.astype(F) for x in X]; c = (nx-1)/2; r = np.hypot(X[0]-c, X[1]-c)/nx
    vel = np.zeros((3, nx, nx, nz), F); q = np.zeros((2, nx, nx, nz), F)                    # q: heat, soot
    kx = np.fft.fftfreq(nx)[:, None, None]; ky = np.fft.fftfreq(nx)[None, :, None]; kz = np.fft.rfftfreq(nz)[None, None, :]; K = [2*np.pi*k.astype(F) for k in (kx, ky, kz)]; k2 = K[0]**2+K[1]**2+K[2]**2; k2[0, 0, 0] = 1
    waves = [(rng.normal(size=3)*[1, 1, .6]*2*np.pi/nx*f, rng.uniform(0, 6.3), rng.uniform(.5, 1.5)) for f in (2, 2, 3, 3, 4, 5, 6, 7) for _ in (0, 1)]
    def rough(t): return sum(np.sin(k[0]*X[0]+k[1]*X[1]+k[2]*X[2]+p+t*s) for k, p, s in waves)/4
    side = np.clip((.5-np.maximum(abs(X[0]-c), abs(X[1]-c))/nx)*14, 0, 1)*np.clip((nz-1-X[2])/10, 0, 1); steps, warm, every = (152, 72, 2) if flame else (96, 0, 1); frames = []; dt = 1.
    for s in range(steps):
        back = [X[i]-dt*vel[i] for i in range(3)]; all_ = np.concatenate([vel, q]); one = sample(all_, *back)
        if s % 1 == 0:                                      # a second look takes away most of the smearing (MacCormack), held between the neighbours by a clip
            again = sample(one, *[X[i]+dt*vel[i] for i in range(3)]); fix = one+.5*(all_-again); lo, hi = np.minimum(one*.8, one*1.2), np.maximum(one*.8, one*1.2); one = np.clip(fix, lo-.01, hi+.01)
        vel, q = one[:3], np.clip(one[3:], 0, 3)
        if flame:
            n = rough(s*.22); src = np.clip((.19-r)*13+n*1.5-.2, 0, 1)*(X[2] < 4+9*np.clip(1-r/.17, 0, 1)); q[0] = np.maximum(q[0], src*(1+.25*n.clip(-1, 1))); q[0] -= dt*(.0115+.014*q[0]**2); q[1] = q[1]*.985+.02*q[0]; lift = .075
        else:
            if s < 22: src = np.clip((.15-np.sqrt(r**2+((X[2]-20)/nx)**2))*16+rough(s*.1)*.9, 0, 1); q[0] = np.maximum(q[0], src); q[1] = np.maximum(q[1], src)
            q[0] *= .982; q[1] *= .9985; lift = .05
        q = np.clip(q, 0, 3)*side; vel[2] += dt*lift*q[0]; vel *= .997
        g = lambda a: np.gradient(a); d = [g(vel[i]) for i in range(3)]; w = np.stack([d[2][1]-d[1][2], d[0][2]-d[2][0], d[1][0]-d[0][1]]); m = np.sqrt((w**2).sum(0))+1e-5; e = np.stack(g(m)); e /= np.sqrt((e**2).sum(0))+1e-4
        vel += dt*(.17 if flame else .13)*np.cross(e, w, axis=0).astype(F)*(q[0]+q[1] > .02); vel *= side*.15+.85; vel[2][..., 0] = np.maximum(vel[2][..., 0], 0)
        h = [np.fft.rfftn(vel[i], axes=(0, 1, 2)) for i in range(3)]; div = (K[0]*h[0]+K[1]*h[1]+K[2]*h[2])/k2; vel = np.stack([np.fft.irfftn(h[i]-K[i]*div, s=(nx, nx, nz), axes=(0, 1, 2)) for i in range(3)]).astype(F)
        if s >= warm and (s-warm) % every == 0 and (flame or s in SMOKE): frames.append((q*255/1.5).clip(0, 255).astype('u1'))
        if s % 25 == 0: print(kind, s, 'heat to cell', int(np.nonzero(q[0].max((0, 1)) > .15)[0].max(initial=0)), 'speed', round(float(vel[2].max()), 2), flush=True)
    np.savez_compressed(out, q=np.stack(frames))

SMOKE = [int(16+79*i/31) for i in range(32)]

def tile(a, n, wide, high):                             # a side view (x, z up) as a square picture of n points: wide, high = the part of the box that is shown, in cells; the foot stays at the lower edge
    from PIL import Image
    cx = a.shape[0]/2; ys = (np.arange(n)+.5)/n*high-.5; xs = cx+((np.arange(n)+.5)/n-.5)*wide-.5; xs = np.clip(xs, 0, a.shape[0]-1.001); ys = np.clip(ys, 0, a.shape[1]-1.001); i, j = xs.astype(int), ys.astype(int); u, v = (xs-i)[:, None, None], (ys-j)[None, :, None]
    s = lambda p: p*p*(3-2*p); u, v = .5*u+.5*s(u), .5*v+.5*s(v); g = a[i][:, j]*(1-u)*(1-v)+a[i+1][:, j]*u*(1-v)+a[i][:, j+1]*(1-u)*v+a[i+1][:, j+1]*u*v; return g.transpose(1, 0, 2)[::-1]

def soft(q):                                            # takes the grain of single cells away
    q = q.astype(F)
    for ax in (2, 3, 4): q = .25*np.roll(q, 1, ax)+.5*q+.25*np.roll(q, -1, ax)
    return q

def flames(q, n=256):
    pics = []; q = soft(q)
    for f in q.astype(F)/170:
        T, soot = f[0], f[1]; col = np.zeros(T.shape[0:1]+T.shape[2:]+(3,), F); clear = np.ones(col.shape[:2], F)
        for y in range(T.shape[1]):                         # from the eye into the fire: each layer glows and hides a little of those behind it
            t = T[:, y]; on = np.clip((t-.10)*3.2, 0, 1); k = 1-np.exp(-(.13*on+.05*soot[:, y]*(t > .03))); h = np.clip(t*1.05, 0, 1)
            col += (clear*k)[..., None]*np.stack([np.clip(.25+2.0*h, 0, 1), np.clip(2.0*h**1.45-.02, 0, 1), np.clip(1.35*h**3.2, 0, 1)], -1); clear *= 1-k
        pics.append(np.dstack([col, 1-clear]))
    k = len(pics)-32; loop = [pics[i+k] if i < 32-k else pics[i+k]*(1-(i-32+k+1)/(k+1))+pics[i-32+k]*((i-32+k+1)/(k+1)) for i in range(32)]      # the end runs over into what came before the beginning
    return [tile(p[:, 3:], n, 72, 100) for p in loop]

def puffs(q, n=256):
    pics = []; q = soft(q)
    for m, f in enumerate(q.astype(F)/170):
        d = f[1]; d = d/max(.25, float(np.quantile(d[d > .05], .9)) if (d > .05).any() else 1); w = d.sum((0, 1)); z = (w*np.arange(len(w))).sum()/w.sum(); px = d.sum((1, 2)); cx = (px*np.arange(len(px))).sum()/px.sum()
        above = np.cumsum(d[..., ::-1], -1)[..., ::-1]-d; side = np.cumsum(d, 0)-d; lit = .65*np.exp(-above*.16)+.35*np.exp(-side*.16); col = np.zeros((d.shape[0], d.shape[2]), F); clear = np.ones_like(col)
        for y in range(d.shape[1]): k = 1-np.exp(-.30*d[:, y]); col += clear*k*lit[:, y]; clear *= 1-k
        a = 1-clear; spread = np.sqrt((d.sum(1)*((np.arange(d.shape[0])[:, None]-cx)**2+(np.arange(d.shape[2])[None]-z)**2)).sum()/d.sum()); size = min(86., spread*4.3)
        pad = 60; P = np.pad(np.dstack([col, col, col, a]), ((pad, pad), (pad, pad), (0, 0))); i0, j0 = int(round(cx+pad-size/2)), int(round(z+pad-size/2)); k = int(round(size)); P = tile(P[i0:i0+k+1, j0:j0+k+1], n, k, k)
        y, x = np.mgrid[-1:1:n*1j, -1:1:n*1j]; pics.append(P*np.clip((1-np.hypot(x, y))*5, 0, 1)[..., None])
    return pics

def sheet(pics, across, dark=0., bright=1.):
    n = pics[0].shape[0]; down = len(pics)//across; out = np.zeros((n*down, n*across, 4), F)
    for i, p in enumerate(pics):
        a = p[..., 3:]; rgb = p[..., :3]/np.maximum(a, .004); e = np.clip(np.minimum(np.minimum(np.arange(n), np.arange(n)[::-1]), 8)/8, 0, 1); a = a*e[None, :, None]; top = np.clip(np.arange(n)/10, 0, 1)[:, None, None]; a = a*top       # no picture may touch its neighbour
        out[i//across*n:(i//across+1)*n, i % across*n:(i % across+1)*n] = np.dstack([np.clip(dark+(bright-dark)*rgb, 0, 1), a])
    low = out[..., 3] < .012; out[low, :3] = out[~low, :3].mean(0); return out

if __name__ == '__main__':
    if sys.argv[1] == 'sim': sim(sys.argv[2], sys.argv[3])
    else:
        from PIL import Image
        both = np.vstack([sheet(flames(np.load(sys.argv[2]+'/flame.npz')['q']), 8), sheet(puffs(np.load(sys.argv[2]+'/smoke.npz')['q']), 8, .25, 1.)]); Image.fromarray((both*255+.5).astype('u1'), 'RGBA').save(sys.argv[3]+'/kerbach_fire.png')
