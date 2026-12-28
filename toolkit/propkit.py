"""Propeller for piston engines: blades, blurred disc and the two animations. Needs no other mod in KSP:
the .cfg spins it with the game's own FXModuleAnimateThrottle.
Objects: root > PropAnim (holds the Animation) > PropSpin (turns) > Hub, Blades, Blur.
Clip <name>Spin: one turn a second, looped, played at (base + throttle * mult) turns a second.
Clip <name>Swap: time = throttle; blades shrink away and the blurred disc grows in at about 6 %.
Contra-rotating pair: a second PropSpin2 > Hub2, Blades2, Blur2 beside PropSpin turns the other way in the same clips.
Both clips sit in ONE Animation on different layers, because KSP only reads the first Animation of a part."""
import math
from jetkit import *
from io_object_mu.mu import Mu, MuAnimation, MuClip, MuCurve, MuKey
R_SIZE = 1024
def rv(y): return 1-y/R_SIZE                             # pixel row on kerbach_radial.png -> v

def radial_mat(name, shader, tex='kerbach_radial'):
    m = bpy.data.materials.new(name); p = m.mumatprop; p.shaderName = shader
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    i = p.texture.properties.add(); i.name, i.tex, i.type = '_MainTex', tex, 0
    i = p.color.properties.add(); i.name, i.value = '_Color', (1, 1, 1, 1)
    if 'Specular' in shader:
        i = p.color.properties.add(); i.name, i.value = '_SpecColor', (.5, .5, .5, 1)
        i = p.float3.properties.add(); i.name, i.value = '_Shininess', .3
    return m

def blades(m, x, R, n, stations, a0=90, tex=(0, 1, 258, 258, 124), mirror=False):
    """stations: (radius, chord, thickness, pitch in degrees). Turns clockwise seen from the cockpit, leading edge forwards.
    tex: place on kerbach_radial.png: u at the root and tip, pixel row of the front and of the back face, height of a row.
    mirror: for a propeller that turns the other way."""
    sec = [(.5, 0), (.28, .42), (-.12, .5), (-.5, 0), (-.12, -.32), (.28, -.34)]; k = len(sec); o, side = (-1, -1) if mirror else (1, 1)      # o keeps the faces outwards; along the chord (+ = leading edge), forwards
    for b in range(n):
        f = m.frame(x, 0, a0+360*b/n); rings = []
        for r, c, t, w in stations:
            w = math.radians(w); lead = V((-side*math.cos(w), 0, math.sin(w))); up = V((side*math.sin(w), 0, math.cos(w)))
            rings.append([f@(V((0, r, 0))+lead*c*s+up*t*q) for s, q in sec])
        U = lambda r: tex[0]+(tex[1]-tex[0])*r/R; W = lambda s, j=0: rv(tex[2 if j < 3 else 3]+tex[4]*(.5-sec[s % k][0]))
        for i in range(len(rings)-1):
            for j in range(k):
                l = (j+1) % k; q = [rings[i][j], rings[i][l], rings[i+1][l], rings[i+1][j]]; u = [(U(stations[i][0]), W(j, j)), (U(stations[i][0]), W(l, j)), (U(stations[i+1][0]), W(l, j)), (U(stations[i+1][0]), W(j, j))]
                m.quad(q[::o], u[::o])
        m.quad(rings[-1][::o], [(U(.99*R), W(j)) for j in range(k)][::o])

def disc(m, x, R, seg=48, tex=(256, 768, 249.856)):        # tex: centre and radius on kerbach_radial.png, in pixels
    cu, cv, cr = (tex[0]/R_SIZE, rv(tex[1]), tex[2]/R_SIZE)
    for z, o in ((x-.002, 1), (x+.002, -1)):             # one face forwards, one backwards
        for j in range(seg):
            q = [(0, 0)]+[(R*1.0, 360*(j+i)/seg) for i in (0, 1)]
            P = [m.p(z, r, a) for r, a in q]; T = [(cu+cr*r/R*math.cos(math.radians(a)), cv-cr*r/R*math.sin(math.radians(a))) for r, a in q]
            m.quad(P[::o], T[::o])

# ---- cylinders of a radial engine
def ribbed(m, x, a, pts, rows, seg=12, sx=1.):
    """Lathe standing on the engine: pts = (distance from centre line, radius), textured from the fin rows. sx widens it across."""
    f = m.frame(x, 0, a); (y0, y1) = rows; d = [0]
    for p, q in zip(pts, pts[1:]): d.append(d[-1]+math.dist(p, q))
    for i in range(len(pts)-1):
        for j in range(seg):
            P = lambda k, t: f@V((pts[k][1]*sx*math.cos(t), pts[k][0], pts[k][1]*math.sin(t))); t0, t1 = 2*math.pi*j/seg, 2*math.pi*(j+1)/seg
            q = [P(i, t0), P(i+1, t0), P(i+1, t1), P(i, t1)]; w = [rv(y0+(y1-y0)*d[k]/d[-1]) for k in (i, i+1)]; u = [j/seg, (j+1)/seg]
            m.quad(q, [(u[0], w[0]), (u[0], w[1]), (u[1], w[1]), (u[1], w[0])])
def rocker(m, x, r, a, off, size):                       # rounded cover over each valve
    f = m.frame(x, r, a); w, h, l = (s/2 for s in size); g = [V((off+sx*w*k, yy, sz*l*k)) for yy, k in ((-h, 1), (h*.4, 1), (h, .6)) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for i in (0, 4):
        for j in range(4):
            q = [i+j, i+(j+1) % 4, i+4+(j+1) % 4, i+4+j]; b = 384 if i == 0 else 392; u0 = (j % 2)*.125
            m.quad([f@g[k] for k in q][::-1], [(u0+u, rv(b+v)) for u, v in ((.01, 118), (.115, 118), (.115, 4), (.01, 4))][::-1])
    m.quad([f@g[k] for k in (8, 9, 10, 11)][::-1], [(u, rv(v)) for u, v in ((.005, 508), (.12, 508), (.12, 388), (.005, 388))][::-1])

def curve(path, prop, keys):
    c = MuCurve(); c.path, c.property, c.type, c.wrapMode, c.keys = path, prop, 0, (8, 8), []
    for t, v, s in keys: k = MuKey(); k.time, k.value, k.tangent, k.tangentMode = t, v, (s, s), 0; c.keys.append(k)
    return c

def animate(path, name, swap=(.05, .08)):
    """Add the animations to an exported .mu (the add-on's own animation export does not work in Blender 5)."""
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); A = MuAnimation(); A.autoPlay = 0
    def clip(n, wrap, curves): c = MuClip(); c.name, c.lbCenter, c.lbSize, c.wrapMode, c.curves = n, (0, 0, 0), (0, 0, 0), wrap, curves; A.clips.append(c)
    N = 16; pairs = [('PropSpin', '', -math.pi)]+[('PropSpin2', '2', math.pi)]*any(o.transform.name == 'PropSpin2' for o in hold.children)
    # h = half angle after one turn; negative = clockwise seen from behind
    rot = lambda h: {'x': lambda t: (0, 0), 'y': lambda t: (math.sin(h*t), h*math.cos(h*t)), 'z': lambda t: (0, 0), 'w': lambda t: (math.cos(h*t), -h*math.sin(h*t))}
    clip(name+'Spin', 2, [curve(p, 'm_LocalRotation.'+a, [(i/N, *g(i/N)) for i in range(N+1)]) for p, _, h in pairs for a, g in rot(h).items()])
    s0, s1 = swap; C = []
    for o, v0, v1 in ((f'{p}/{b}{n}', *v) for p, n, _ in pairs for b, *v in (('Blades', 1, .001), ('Blur', .001, 1))):
        ks = [(0, v0, 0), (s0, v0, 0), (s1, v1, 0), (1, v1, 0)]; C += [curve(o, 'm_LocalScale.'+a, ks) for a in 'xyz']
    clip(name+'Swap', 1, C); A.clip = name+'Spin'; hold.animation = A
    for spin in hold.children: next(o for o in spin.children if o.transform.name.startswith('Blur')).transform.localScale = (.001,)*3
    mu.write(path)
