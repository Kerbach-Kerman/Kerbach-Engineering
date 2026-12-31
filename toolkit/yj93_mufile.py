"""Reader and writer for KSP 1 .mu model files, written for this part.
Everything is kept in Unity's own axes (left handed, Y up); callers convert."""
import struct, io

MAGIC, VERSION = 76543, 5
(CHILD_START, CHILD_END, ANIM, MESHCOL, SPHCOL, CAPCOL, BOXCOL, FILTER, RENDERER, SKINNED,
 MATERIALS, MATERIAL, TEXTURES, M_START, M_VERTS, M_UV, M_UV2, M_NORM, M_TAN, M_TRI, M_BONEW,
 M_BIND, M_END, LIGHT, TAGLAYER, MESHCOL2, SPHCOL2, CAPCOL2, BOXCOL2, WHEELCOL, CAMERA,
 PARTICLES, M_COL) = range(33)


class W:
    def __init__(s): s.b = io.BytesIO()
    def i(s, *v): s.b.write(struct.pack('<%di' % len(v), *v))
    def f(s, *v): s.b.write(struct.pack('<%df' % len(v), *v))
    def y(s, *v): s.b.write(struct.pack('<%dB' % len(v), *v))
    def s(s, t):
        d = t.encode('utf8'); n = len(d)
        while n > 127: s.y((n & 127) | 128); n >>= 7
        s.y(n); s.b.write(d)


class R:
    def __init__(s, data): s.d, s.p = data, 0
    def _u(s, fmt):
        n = struct.calcsize(fmt)
        if s.p + n > len(s.d): raise EOFError
        v = struct.unpack_from(fmt, s.d, s.p); s.p += n
        return v
    def i(s, n=None): return s._u('<i')[0] if n is None else list(s._u('<%di' % n))
    def f(s, n=None): return s._u('<f')[0] if n is None else list(s._u('<%df' % n))
    def y(s): return s._u('<B')[0]
    def s(s):
        n = sh = 0
        while True:
            b = s.y(); n |= (b & 127) << sh; sh += 7
            if b < 128: break
        t = s.d[s.p:s.p+n]; s.p += n
        return t.decode('utf8')


# ---- writing: nodes are plain dicts -------------------------------------------------
def w_mesh(w, m):
    w.i(M_START, len(m['verts']), 1)
    w.i(M_VERTS); [w.f(*v) for v in m['verts']]
    if m.get('uv'): w.i(M_UV); [w.f(*v) for v in m['uv']]
    if m.get('normals'): w.i(M_NORM); [w.f(*v) for v in m['normals']]
    if m.get('tangents'): w.i(M_TAN); [w.f(*v) for v in m['tangents']]
    w.i(M_TRI, len(m['tris']) * 3); [w.i(*t) for t in m['tris']]
    w.i(M_END)

def w_node(w, n):
    w.s(n['name']); w.f(*n.get('pos', (0, 0, 0))); w.f(*n.get('rot', (0, 0, 0, 1))); w.f(*n.get('scale', (1, 1, 1)))
    w.i(TAGLAYER); w.s(n.get('tag', 'Untagged')); w.i(n.get('layer', 0))
    if 'collider' in n: w.i(MESHCOL2); w.y(n.get('trigger', 0)); w.y(1); w_mesh(w, n['collider'])   # convex
    if 'mesh' in n:
        w.i(FILTER); w_mesh(w, n['mesh'])
        w.i(RENDERER); w.y(1, 1); w.i(len(n['materials']), *n['materials'])
    if 'light' in n: w.i(LIGHT); w.b.write(n['light'])
    if 'particles' in n: w.i(PARTICLES); w.b.write(n['particles'])      # as read from another file; it holds the number of its material
    if 'anim' in n:
        w.i(ANIM, len(n['anim']))
        for c in n['anim']:
            w.s(c['name']); w.f(0, 0, 0, 0, 0, 0); w.i(c.get('wrap', 1), len(c['curves']))
            for cv in c['curves']:
                w.s(cv['path']); w.s(cv['prop']); w.i(cv['type'], 8, 8, len(cv['keys']))      # clamp for ever, as PartTools writes it
                for t, v, ti, to in cv['keys']: w.f(t, v, ti, to); w.i(10)
        w.s(n['anim'][0]['name']); w.y(0)
    for c in n.get('children', []):
        w.i(CHILD_START); w_node(w, c); w.i(CHILD_END)

def write(path, name, root, materials, textures):
    w = W(); w.i(MAGIC, VERSION); w.s(name); w_node(w, root)
    w.i(MATERIALS, len(materials))
    for m in materials:
        w.s(m['name']); w.s(m['shader']); w.i(len(m['props']))
        for k, t, v in m['props']:
            w.s(k); w.i(t)
            if t in (0, 1): w.f(*v)
            elif t in (2, 3): w.f(v)
            else: w.i(v[0] if type(v) is tuple else v); w.f(*((v[1], v[1]) if type(v) is tuple else (1, 1)), 0, 0)       # (texture, scale) or texture
    w.i(TEXTURES, len(textures))
    for t, k in textures: w.s(t); w.i(k)
    open(path, 'wb').write(w.b.getvalue())


# ---- reading ------------------------------------------------------------------------
def r_mesh(r):
    assert r.i() == M_START
    nv, ns = r.i(2); m = {'tris': []}
    while True:
        t = r.i()
        if t == M_END: return m
        if t == M_VERTS: m['verts'] = [r.f(3) for _ in range(nv)]
        elif t == M_UV: m['uv'] = [r.f(2) for _ in range(nv)]
        elif t == M_UV2: m['uv2'] = [r.f(2) for _ in range(nv)]
        elif t == M_NORM: m['normals'] = [r.f(3) for _ in range(nv)]
        elif t == M_TAN: m['tangents'] = [r.f(4) for _ in range(nv)]
        elif t == M_TRI:
            n = r.i(); a = r.i(n); m['tris'] += [a[i:i+3] for i in range(0, n, 3)]
        elif t == M_BONEW: r._u('<%dx' % (32 * nv))
        elif t == M_BIND: r._u('<%dx' % (64 * r.i()))
        elif t == M_COL: r._u('<%dx' % (4 * nv))
        else: raise ValueError('mesh tag %d at %d' % (t, r.p))

def r_node(r, F):
    n = {'name': r.s(), 'pos': r.f(3), 'rot': r.f(4), 'scale': r.f(3), 'children': []}
    while True:
        try: t = r.i()
        except EOFError: return n
        if t == CHILD_START: n['children'].append(r_node(r, F))
        elif t == CHILD_END: return n
        elif t == TAGLAYER: n['tag'] = r.s(); n['layer'] = r.i()
        elif t in (MESHCOL, MESHCOL2):
            if t == MESHCOL2: n['trigger'] = r.y()
            n['convex'] = r.y(); n['collider'] = r_mesh(r)
        elif t in (SPHCOL, SPHCOL2): r._u('<%dx' % (16 + (t == SPHCOL2)))
        elif t in (CAPCOL, CAPCOL2): r._u('<%dx' % (24 + (t == CAPCOL2)))
        elif t in (BOXCOL, BOXCOL2): r._u('<%dx' % (24 + (t == BOXCOL2)))
        elif t == FILTER: n['mesh'] = r_mesh(r)
        elif t == RENDERER: n['shadows'] = (r.y(), r.y()); n['materials'] = r.i(r.i())
        elif t == LIGHT: n['light'] = r.d[r.p:r.p+36]; r._u('<%dx' % 36)
        elif t == PARTICLES: n['particles'] = r.d[r.p:r.p+290]; r._u('<290x')      # one emitter, kept as it is
        elif t == ANIM:
            n['anim'] = []
            for _ in range(r.i()):
                c = {'name': r.s(), 'bounds': r.f(6), 'wrap': r.i(), 'curves': []}
                for _ in range(r.i()):
                    cv = {'path': r.s(), 'prop': r.s(), 'type': r.i(), 'wrap': r.i(2), 'keys': []}
                    for _ in range(r.i()): cv['keys'].append((*r.f(4), r.i()))
                    c['curves'].append(cv)
                n['anim'].append(c)
            n['anim_default'] = r.s(); n['autoplay'] = r.y()
        elif t == MATERIALS:
            for _ in range(r.i()):
                if F['version'] < 4:      # old fixed layouts, only the ones met so far
                    m = {'name': r.s(), 'shader': r.i(), 'props': {}}
                    tex = lambda: (4, (r.i(), r.f(4)))
                    P, sh = m['props'], m['shader']; P['_MainTex'] = tex()
                    if sh in (3, 4, 7): P['_BumpMap'] = tex()
                    if sh in (2, 4, 6, 7): P['_SpecColor'] = (0, r.f(4)); P['_Shininess'] = (3, r.f())
                    if sh in (5, 6, 7): P['_Emissive'] = tex(); P['_EmissiveColor'] = (0, r.f(4))
                    if sh in (12, 13, 14, 15): P['_Color'] = (0, r.f(4))
                    if sh in (14, 15): P['_InvFade'] = (3, r.f())
                    F['materials'].append(m); continue
                m = {'name': r.s(), 'shader': r.s(), 'props': {}}
                for _ in range(r.i()):
                    k = r.s(); ty = r.i()
                    m['props'][k] = (ty, r.f(4) if ty < 2 else r.f() if ty < 4 else (r.i(), r.f(4)))
                F['materials'].append(m)
        elif t == TEXTURES:
            for _ in range(r.i()): F['textures'].append((r.s(), r.i()))
        else: raise ValueError('tag %d at %d' % (t, r.p))

def read(path):
    r = R(open(path, 'rb').read()); F = {'materials': [], 'textures': []}
    magic, F['version'] = r.i(2); assert magic == MAGIC
    F['name'] = r.s(); F['root'] = r_node(r, F); F['leftover'] = len(r.d) - r.p
    return F

def walk(n, d=0):
    yield n, d
    for c in n['children']: yield from walk(c, d + 1)
