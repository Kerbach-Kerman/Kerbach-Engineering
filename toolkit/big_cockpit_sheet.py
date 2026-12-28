"""Paints the picture of a medium or heavy cockpit, kerbach_nose_<id>.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Noses.cfg for all of them.
Usage: python big_cockpit_sheet.py OUTDIR id | recolor   (OUTDIR is GameData/KerbachEngineering/Parts)
What goes where comes from big_shapes.py; brushes come from turret_sheet.py. Both sides share one half, so nothing painted here may have a left and a right (no lettering)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import big_shapes as shapes

def paint(out, id):
    from turret_sheet import fill, seam, bolt, save, D, K, np
    q = shapes.NOSES[id](); r, s = shapes.layout(q); wall = shapes.nose(id).CREW['wall']      # color of the lining, from CREWS
    def rivet(x, y, r_=1.0): D['hi'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], fill=150); D['col'].ellipse([(x-r_)*K, (y-r_)*K, (x+r_)*K, (y+r_)*K], fill=(194, 196, 199))
    def rivets(l, side=0, gap=8.5):
        d = np.r_[0, np.cumsum([np.hypot(b[0]-a[0], b[1]-a[1]) for a, b in zip(l, l[1:])])]
        for t in np.arange(gap/2, d[-1], gap):
            i = min(len(l)-2, int(np.searchsorted(d, t))-1); u = (t-d[i])/max(1e-6, d[i+1]-d[i]); dx, dy = l[i+1][0]-l[i][0], l[i+1][1]-l[i][1]; e = max(1e-6, np.hypot(dx, dy)); rivet(l[i][0]+dx*u-dy/e*side, l[i][1]+dy*u+dx/e*side)
    for p in [*q['patches'], q['body'], *([q['port']] if 'port' in q else [])]:
        x0, y0, w, h = r[p.name]; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), 'paint'); at = lambda c, x0=x0, y0=y0: (x0+c[1]*s, y0+c[0]*s)
        for l, h in getattr(p, 'waves', ()): l = [(x*K, y*K) for x, y in map(at, l)]; D['hi'].polygon(l, fill=128+round(62*h)); D['ao'].polygon(l, fill=round(236+19*h))      # corrugated skin (tb3.py): narrow strips and their heights
        for view, pts in p.rivets: rivets([at(c) for c in p.trace(view, pts)])
        for view, pts, sides in p.lines: l = [at(c) for c in p.trace(view, pts)]; seam(*l, c=(118, 120, 124)); [rivets(l, d) for d in ((), (4,), (4, -4))[sides]]
        for c, kind in p.cuts():                         # frames: a slightly brighter band round each window, a line and rivets
            if kind != 'opening' and c.centroid.x < getattr(p, 'bare', 0): continue      # a tip that is all panes (ju88.py) has only narrow bars, and its net is squeezed there
            if kind == 'opening': band, line = .030, .030
            elif c.area > 1: band, line = .035, .035
            else: band, line = .034, .034
            o = [at(v) for v in c.buffer(band, join_style=1).exterior.coords]; i = [at(v) for v in c.buffer(band*.45).exterior.coords]
            fill('polygon', o, (229, 230, 232), 150); D['mask'].polygon([(x*K, y*K) for x, y in o], fill=(255, 0, 0)); D['gl'].polygon([(x*K, y*K) for x, y in o], fill=54); seam(*o, c=(122, 124, 128)); rivets(i, 0, 9)
        D['col'].rectangle([0, 0, 1, 1], fill=(222, 223, 225))
    x0, y0, w, h = r['lining']; fill('rectangle', (x0-7, y0-7, x0+w+7, y0+h+7), wall); lit = lambda f: tuple(min(255, int(v*f)) for v in wall)                    # inside: hoops and stringers
    for i in range(1, round(q['L']/.28)): y = y0+h*i/round(q['L']/.28); D['ao'].rectangle([(x0-7)*K, (y+2.2)*K, (x0+w+7)*K, (y+5)*K], fill=165); fill('rectangle', (x0-7, y-2.2, x0+w+7, y+2.2), lit(1.14), 200)
    for i in range(1, 12): x = x0+w*i/12; D['ao'].rectangle([(x+1.2)*K, (y0-7)*K, (x+3)*K, (y0+h+7)*K], fill=180); fill('rectangle', (x-1.2, y0-7, x+1.2, y0+h+7), lit(1.09), 180)
    x0, y0, w, h = r['inner']; fill('rectangle', (x0-7, y0-7, x0+w+7, y0+h+7), wall)
    x0, y0, w, h = r['back']; fill('rectangle', (x0-5, y0-5, x0+w+5, y0+h+5), 'metal', 140); cx, cy = x0+w/2, y0+h/2
    for i in range(-3, 4): seam((cx+i*38, y0), (cx+i*38, y0+h)); [bolt(cx+i*38+5, y0+5+j*10, 1.4, 'iron') for j in range(29)]
    for i in (-70, 70): seam((x0, cy+i), (x0+w, cy+i))
    for t in ('plain', 'metal', 'dark'): x0, y0, w, h = r[t]; fill('rectangle', (x0-7, y0-7, x0+w+7, y0+h+7), 'paint' if t == 'plain' else t)
    save(out, 'kerbach_nose_'+id, False)

def recolor(out):
    """Main = painted skin and window frames, Second = bare metal; glass, furniture and lining keep their colors."""
    import numpy as np
    from PIL import Image
    from cockpit_sheet import SET
    t = '// Recolor support for the medium and heavy cockpits, whose pictures are their own. Needs Textures Unlimited and Module Manager; ignored without them.\n// Main = painted skin and window frames, Second = bare metal. The colors to pick from are in KerbachEngineering_Recolor.cfg. Written by big_cockpit_sheet.py.\n'
    for id in shapes.NOSES:
        T, P, n = f'{out}/kerbach_nose_{id}', f'KerbachEngineering/Parts/kerbach_nose_{id}', 'Nose_'+id
        if not os.path.exists(T+'.png'): continue
        a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB').resize((1024, 1024), Image.BOX), 'f4')/255; m = np.asarray(Image.open(T+'_MET.png').resize((1024, 1024), Image.BOX), 'f4')/255; m = m if m.ndim == 2 else m[..., 0]
        mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3)); tex = f'\t\ttexture = _MainTex,{P}\n\t\ttexture = _BumpMap,{P}_NRM\n'
        t += f'@PART[kerbachCockpit_{id}]:FOR[KerbachEngineering]:NEEDS[TexturesUnlimited]\n{{\n\tMODULE\n\t{{\n\t\tname = KSPTextureSwitch\n\t\tsectionName = Appearance\n\t\tcurrentTextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Paint\n\t}}\n\t%MODULE[SSTURecolorGUI]\n\t{{\n\t\t%name = SSTURecolorGUI\n\t}}\n}}\n'
        t += SET.format(n=n, name='Default', title='Original', rec='false', shader='KSP/Bumped Specular', colors='', body=tex+'\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n')
        t += SET.format(n=n, name='Paint', title='Recolorable', rec='true', shader='TU/Metallic', colors='\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n',
            body=f'\t\tkeyword = TU_RECOLOR\n\t\tvector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}\n\t\tvector = _MetalNorm,{mean(m)}\n\t\tvector = _SmoothnessNorm,{mean(a[..., 3])}\n'+tex+f'\t\ttexture = _MetallicGlossMap,{P}_MET\n\t\ttexture = _MaskTex,{P}_MASK\n')
    open(out+'/../KerbachEngineering_Recolor_Noses.cfg', 'w').write(t)

if __name__ == '__main__': recolor(sys.argv[1]) if sys.argv[2] == 'recolor' else paint(*sys.argv[1:3])
