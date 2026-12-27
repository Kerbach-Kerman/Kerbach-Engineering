"""Paints the cockpits' pictures, kerbach_cockpits<n>.png (alpha = shine) with _NRM, _MASK and _MET, and writes KerbachEngineering_Recolor_Cockpits.cfg.
Usage: python cockpit_sheet.py OUTDIR [n | recolor]   (OUTDIR is GameData/KerbachEngineering/Parts; without n it paints every picture, then the recolor file)
What goes where comes from the COCKPITS table in cockpits.py; brushes come from turret_sheet.py. Each picture is painted in a run of its own.
Both sides of a cockpit share one half, so nothing painted here may have a left and a right (no lettering)."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cockpits as ck

def paint(n):
    from turret_sheet import fill, seam, bolt, between, glass, shade, worn, save, D, K, COLOR, np
    for id in ck.PARTS:
        k = ck.COCKPITS[id]; m, r = ck.rects(id); s = ck.scale(k)
        if m != n: continue
        x0, y0, w, h = r['skin']; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), 'paint'); X = lambda u: x0+w*u; Y = lambda x: y0+x*s
        for x in k.seams: seam((x0-6, Y(x)), (x0+w+6, Y(x))); [bolt(a, Y(x)+q, 1.25, 'paint') for q in (-4, 4) for a, _ in between((x0, 0), (x0+w, 0), 11)]
        for u in k.lines: seam((X(u), y0), (X(u), y0+h)); [bolt(X(u)+4, b, 1.25, 'paint') for _, b in between((0, y0), (0, y0+h), 11)]
        for a, b, u0, u1 in k.doors:                                                                     # door: sunk edge, hinges below, latch above
            q = (X(u0), Y(a), X(u1), Y(b)); D['hi'].rounded_rectangle([v*K for v in q], 7*K, outline=30, width=4*K); D['col'].rounded_rectangle([v*K for v in q], 7*K, outline=(120, 122, 126), width=2*K)
            [fill('rectangle', (X(u0)-7, Y(a+(b-a)*t)-9, X(u0)+5, Y(a+(b-a)*t)+9), 'metal', 190) for t in (.22, .78)]; fill('rounded_rectangle', (X(u1)-16, Y((a+b)/2)-5, X(u1)-6, Y((a+b)/2)+5), 'iron', 190, 3)
        for x, u in k.caps: fill('ellipse', (X(u)-11, Y(x)-11, X(u)+11, Y(x)+11), 'metal', 175); fill('ellipse', (X(u)-6, Y(x)-6, X(u)+6, Y(x)+6), 'red', 200); [bolt(X(u)+9*np.cos(t), Y(x)+9*np.sin(t), 1.3, 'iron') for t in np.linspace(0, 2*np.pi, 6, False)]
        if k.canopy:
            x0, y0, w, h = r['can']; c0 = k.canopy[0][0]; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), 'paint', 160); X = lambda u: x0+w*u; Y = lambda x: y0+(x-c0)*s; e = 6.5
            for a, b, edges, ridge in k.bays:
                for u0, u1 in zip(edges, edges[1:]):
                    q = [(X(u0)+e, Y(a)+e), (X(u1)-(e if u1 < 1 or ridge else -8), Y(a)+e), (X(u1)-(e if u1 < 1 or ridge else -8), Y(b)-e), (X(u0)+e, Y(b)-e)]
                    shade([(x+d, y+d2) for (x, y), (d, d2) in zip(q, ((-3, -3), (3, -3), (3, 3), (-3, 3)))], 150, 'polygon'); glass(q); D['hi'].line([(x*K, y*K) for x, y in q+q[:1]], fill=60, width=3*K)
                    [bolt(*z, 1.3, 'paint') for p, p2 in zip(q, q[1:]+q[:1]) for z in between((p[0]+np.sign(p[0]-(q[0][0]+q[1][0])/2)*4, p[1]+np.sign(p[1]-(q[0][1]+q[2][1])/2)*4), (p2[0]+np.sign(p2[0]-(q[0][0]+q[1][0])/2)*4, p2[1]+np.sign(p2[1]-(q[0][1]+q[2][1])/2)*4), 16)]
            fill('rectangle', (x0-6, y0+h, x0+w+6, y0+h+6), 'paint'); fill('rectangle', (x0+w, y0-6, x0+w+6, y0+h+6), 'paint')
        x0, y0, w, h = r['end']; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), 'metal'); cx, cy = x0+w/2, y0+h/2                                    # bulkhead on the flat ends
        fill('ellipse', (cx-52, cy-52, cx+52, cy+52), 'metal', 110); [bolt(cx+56*np.cos(t), cy+56*np.sin(t), 2.2, 'iron') for t in np.linspace(0, 2*np.pi, 16, False)]
        for q in (-1, 1): seam((cx-50, cy+q*18), (cx+50, cy+q*18)); seam((cx+q*18, cy-50), (cx+q*18, cy+50))
        for t in ('dark', 'metal'): x0, y0, w, h = r[t]; fill('rectangle', (x0-6, y0-6, x0+w+6, y0+h+6), t)
    save(sys.argv[1], f'kerbach_cockpits{n}', False)

SET = '''KSP_TEXTURE_SET:NEEDS[TexturesUnlimited]
{{
	name = Kerbach_Cockpit{n}_{name}
	title = {title}
	recolorable = {rec}
	MATERIAL
	{{
		mode = create
		shader = {shader}
		mesh = Skin
		mesh = Canopy
{body}	}}
{colors}}}
'''
def recolor(out):
    """Main = painted skin and canopy frames, Second = bare metal; the glass keeps its color. Needs Textures Unlimited and Module Manager."""
    import numpy as np
    from PIL import Image
    t = '// Recolor support for the cockpits, whose pictures are their own. Needs Textures Unlimited and Module Manager; ignored without them.\n// Main = painted skin and canopy frames, Second = bare metal. The colors to pick from are in KerbachEngineering_Recolor.cfg. Written by cockpit_sheet.py.\n'
    for n in sorted({ck.tile(id)[0] for id in ck.PARTS}):
        T = f'{out}/kerbach_cockpits{n}'; P = f'KerbachEngineering/Parts/kerbach_cockpits{n}'; a = np.asarray(Image.open(T+'.png').resize((1024, 1024), Image.BOX), 'f4')/255; mask = np.asarray(Image.open(T+'_MASK.png').convert('RGB'), 'f4')/255; met = np.asarray(Image.open(T+'_MET.png'), 'f4')[..., 0]/255
        mean = lambda v: ','.join(f'{float((v*mask[..., i]).sum()/max(1e-6, mask[..., i].sum())):.3f}' for i in range(3)); tex = f'\t\ttexture = _MainTex,{P}\n\t\ttexture = _BumpMap,{P}_NRM\n'
        names = '|'.join('kerbachCockpit_'+id for id in ck.PARTS if ck.tile(id)[0] == n)
        t += f'@PART[{names}]:FOR[KerbachEngineering]:NEEDS[TexturesUnlimited]\n{{\n\tMODULE\n\t{{\n\t\tname = KSPTextureSwitch\n\t\tsectionName = Appearance\n\t\tcurrentTextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Default\n\t\ttextureSet = Kerbach_Cockpit{n}_Paint\n\t}}\n\t%MODULE[SSTURecolorGUI]\n\t{{\n\t\t%name = SSTURecolorGUI\n\t}}\n}}\n'
        t += SET.format(n=n, name='Default', title='Original', rec='false', shader='KSP/Bumped Specular', colors='', body=tex+'\t\tPROPERTY\n\t\t{\n\t\t\tname = _Shininess\n\t\t\tfloat = 0.35\n\t\t}\n\t\tPROPERTY\n\t\t{\n\t\t\tname = _SpecColor\n\t\t\tcolor = 0.5,0.5,0.5,1.0\n\t\t}\n')
        t += SET.format(n=n, name='Paint', title='Recolorable', rec='true', shader='TU/Metallic', colors='\tCOLORS\n\t{\n\t\tmainColor = kerbach_offwhite\n\t\tsecondColor = kerbach_steel\n\t\tdetailColor = kerbach_casting\n\t}\n',
            body=f'\t\tkeyword = TU_RECOLOR\n\t\tvector = _DiffuseNorm,{mean(a[..., :3]@np.array((.299, .587, .114), "f4"))}\n\t\tvector = _MetalNorm,{mean(met)}\n\t\tvector = _SmoothnessNorm,{mean(a[..., 3])}\n'+tex+f'\t\ttexture = _MetallicGlossMap,{P}_MET\n\t\ttexture = _MaskTex,{P}_MASK\n')
    open(out+'/../KerbachEngineering_Recolor_Cockpits.cfg', 'w').write(t)

if __name__ == '__main__':
    import subprocess
    if len(sys.argv) > 2: recolor(sys.argv[1]) if sys.argv[2] == 'recolor' else paint(int(sys.argv[2]))
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], str(q)], check=True) for q in [*sorted({ck.tile(id)[0] for id in ck.PARTS}), 'recolor']]
