"""Propeller for piston engines: blades, blurred disc and the two animations. Needs no other mod in KSP:
the .cfg spins it with the game's own FXModuleAnimateThrottle.
Objects: root > PropAnim (holds the Animation) > PropSpin (turns) > Hub, Blades, Blur.
Clip <name>Spin: one turn a second, looped, played at (base + throttle * mult) turns a second.
Clip <name>Swap: time = throttle; blades shrink away and the blurred disc grows in at about 6 %.
Both clips sit in ONE Animation on different layers, because KSP only reads the first Animation of a part."""
import math
from jetkit import *
from io_object_mu.mu import Mu, MuAnimation, MuClip, MuCurve, MuKey
R_SIZE = 1024
def rv(y): return 1-y/R_SIZE                             # pixel row on kerbach_radial.png -> v

def radial_mat(name, shader):
    m = bpy.data.materials.new(name); p = m.mumatprop; p.shaderName = shader
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    i = p.texture.properties.add(); i.name, i.tex, i.type = '_MainTex', 'kerbach_radial', 0
    i = p.color.properties.add(); i.name, i.value = '_Color', (1, 1, 1, 1)
    if 'Specular' in shader:
        i = p.color.properties.add(); i.name, i.value = '_SpecColor', (.5, .5, .5, 1)
        i = p.float3.properties.add(); i.name, i.value = '_Shininess', .3
    return m

def blades(m, x, R, n, stations, a0=90):
    """stations: (radius, chord, thickness, pitch in degrees). Turns clockwise seen from the cockpit, leading edge forwards."""
    sec = [(.5, 0), (.28, .42), (-.12, .5), (-.5, 0), (-.12, -.32), (.28, -.34)]; k = len(sec)      # along the chord (+ = leading edge), forwards
    for b in range(n):
        f = m.frame(x, 0, a0+360*b/n); rings = []
        for r, c, t, w in stations:
            w = math.radians(w); lead = V((-math.cos(w), 0, math.sin(w))); up = V((math.sin(w), 0, math.cos(w)))
            rings.append([f@(V((0, r, 0))+lead*c*s+up*t*q) for s, q in sec])
        U = lambda r: r/R; W = lambda s: rv(258+124*(.5-sec[s % k][0]))
        for i in range(len(rings)-1):
            for j in range(k):
                l = (j+1) % k; q = [rings[i][j], rings[i][l], rings[i+1][l], rings[i+1][j]]; u = [(U(stations[i][0]), W(j)), (U(stations[i][0]), W(l)), (U(stations[i+1][0]), W(l)), (U(stations[i+1][0]), W(j))]
                m.quad(q[::-1], u[::-1])
        m.quad(rings[-1][::-1], [(.99, W(j)) for j in range(k)][::-1])

def disc(m, x, R, seg=48):
    for z, o in ((x-.002, 1), (x+.002, -1)):             # one face forwards, one backwards
        for j in range(seg):
            q = [(0, 0)]+[(R*1.0, 360*(j+i)/seg) for i in (0, 1)]
            P = [m.p(z, r, a) for r, a in q]; T = [(.25+.244*r/R*math.cos(math.radians(a)), rv(768)-.244*r/R*math.sin(math.radians(a))) for r, a in q]
            m.quad(P[::o], T[::o])

def curve(path, prop, keys):
    c = MuCurve(); c.path, c.property, c.type, c.wrapMode, c.keys = path, prop, 0, (8, 8), []
    for t, v, s in keys: k = MuKey(); k.time, k.value, k.tangent, k.tangentMode = t, v, (s, s), 0; c.keys.append(k)
    return c

def animate(path, name, swap=(.05, .08)):
    """Add the animations to an exported .mu (the add-on's own animation export does not work in Blender 5)."""
    mu = Mu().read(path); hold = next(o for o in mu.obj.children if o.transform.name == 'PropAnim'); A = MuAnimation(); A.autoPlay = 0
    def clip(n, wrap, curves): c = MuClip(); c.name, c.lbCenter, c.lbSize, c.wrapMode, c.curves = n, (0, 0, 0), (0, 0, 0), wrap, curves; A.clips.append(c)
    N = 16; h = -math.pi                                 # half angle after one turn; negative = clockwise seen from behind
    rot = {'x': lambda t: (0, 0), 'y': lambda t: (math.sin(h*t), h*math.cos(h*t)), 'z': lambda t: (0, 0), 'w': lambda t: (math.cos(h*t), -h*math.sin(h*t))}
    clip(name+'Spin', 2, [curve('PropSpin', 'm_LocalRotation.'+a, [(i/N, *g(i/N)) for i in range(N+1)]) for a, g in rot.items()])
    s0, s1 = swap; C = []
    for o, v0, v1 in (('Blades', 1, .001), ('Blur', .001, 1)):
        ks = [(0, v0, 0), (s0, v0, 0), (s1, v1, 0), (1, v1, 0)]; C += [curve('PropSpin/'+o, 'm_LocalScale.'+a, ks) for a in 'xyz']
    clip(name+'Swap', 1, C); A.clip = name+'Spin'; hold.animation = A
    spin = hold.children[0]; next(o for o in spin.children if o.transform.name == 'Blur').transform.localScale = (.001,)*3
    mu.write(path)
