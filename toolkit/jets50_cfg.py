"""Writes the .cfg of the jets50.py engines from derwent5.cfg (plain) or yj93.cfg (afterburner), so that curves, effects and modules stay alike. Called by jets50.py.
Sources: thrust, weight and fuel use from Wikipedia (Klimov VK-1, Rolls-Royce Welland, J47, Avon and Nene pages). Estimates are marked e."""
import os, re
from strategy_tags import tagged
HERE = os.path.dirname(os.path.abspath(__file__))
# title, kN dry, kN wet, t bare, t cowl, fuel lb/lbf/h dry, wet, cost, entry cost, tech node, look name, sounds of, tags, text
E = dict(
 rd45f=('RD-45F Turbojet', 22.26, 0, .808, .30, 1.06, 0, 1050, 6000, 'aerodynamics', 'Samovar', 'derwent5', 'rd-45 rd45 klimov nene rolls-royce mig-15 mig15 fagot centrifugal soviet russian fuselage tail',
  "The Soviet copy of the Rolls-Royce Nene: one big two-sided compressor wheel and nine combustion cans. Britain sold forty of the originals, and this is what came of it. The Samovar look is the MiG-15's own rear fuselage, from the wing frame to the jet pipe: put it straight behind the MiG-15 cockpit and nothing is missing but wings and tail."),
 vk1f=('VK-1F Afterburning Turbojet', 25.5, 33.1, .978, .36, 1.07, 2.0, 1500, 9000, 'supersonicFlight', 'Samovar', 'derwent5', 'vk-1 vk1 klimov mig-17 mig17 mig-15 mig15 fresco afterburner afterburning reheat centrifugal soviet russian fuselage tail',
  "The RD-45 grown up: bigger cans, more air, and an afterburner behind it with a nozzle that opens when it lights. The Samovar look is the longer tail that the MiG-17F wrapped around it. Its front end is the same as the RD-45F's, so it also fits straight behind the MiG-15 cockpit."),
 j47=('J47 Afterburning Turbojet', 24.1, 32.7, 1.36, .38, 1.10, 2.2, 1500, 9000, 'supersonicFlight', 'Kennel', 'j33', 'j47 general electric ge f-86 f86 f-86d sabre sabre dog afterburner afterburning reheat axial american usaf fuselage tail',
  "Twelve compressor stages, eight combustion cans and a long afterburner: the engine of the all-weather Sabre, and one of the most built jets ever. The nozzle closes down for dry thrust and opens when the afterburner is lit. The Kennel look is the F-86D's own rear fuselage, from behind the cockpit to the nozzle."),
 avon=('Avon Turbojet', 33.8, 0, 1.116, .42, .93, 0, 1400, 9000, 'aerodynamics', 'Foxhole', 'j33', 'avon rolls royce rolls-royce ra.7 hunter hawker canberra axial british raf fuselage tail',
  "Rolls-Royce's first big axial jet: slimmer than the old round engines and a good deal stronger. This is the early kind that the first Hunters flew with. The Foxhole look is the Hunter's rear fuselage with its very long jet pipe. On the real aircraft about 2.5 m of centre section, with the wings and air intakes, sits between it and the cockpit."),
 welland=('Welland Turbojet', 7.1, 0, .386, .11, 1.12, 0, 480, 2700, 'aviation', 'Gulper', 'j31', 'welland w.2b whittle rolls royce rolls-royce meteor centrifugal early nacelle british raf',
  "The first British jet engine to go to war. Its ten white combustion cans point backwards, so the air goes forth and back again before it leaves. Two of them pushed the first Meteors, fast enough to catch flying bombs. The Gulper look is the Meteor's round nacelle."))
def write(out, name, g):
    title, dry, wet, mass, cowl, sd, sw, cost, entry, tech, look, snd, tags, text = E[name]
    t = open(f'{HERE}/{"yj93" if wet else "derwent5"}.cfg').read(); L = g['L']; f = lambda v: f'{round(v, 4)+0:.4g}' if abs(v) >= .0001 else '0.0'
    def sub(pat, new, count=1):
        nonlocal t; t, n = re.subn(pat, lambda m: new, t, count=count, flags=re.S | re.M); assert n, pat
    sub(r'kerbach_(yj93|derwent5)$', 'kerbach_'+name); sub(r'Parts/(yj93|derwent5)$', 'Parts/'+name)
    # after the half turn in MODEL: the model's up is -Z
    front, bare = (f'node_stack_top = 0.0, {f(L/2-g["front"])}, {f(-g["mid"])}, 0.0, 1.0, 0.0, 1', f'node_stack_top = 0.0, {f(L/2)}, 0.0, 0.0, 1.0, 0.0, 1')
    if wet: t = re.sub(r'\tnode_stack_(left|right).*\n', '', t); sub(r'CoMOffset = [^\n]*', f'CoMOffset = 0.0, {f(L/2-(1.45 if name == "j47" else 1.1))}, 0.0')
    sub(r'^\tnode_stack_top = [^\n]*', '\t'+front); sub(r'^\tnode_attach = [^\n]*', f'\tnode_attach = 0.0, {f(L/2-g["xm"])}, {f(-g["top"])}, 0.0, 0.0, 1.0, 1')
    for k, v in (('TechRequired', tech), ('entryCost', entry), ('cost', cost), ('title', title), ('description', text+' It brings its own intake air, whichever look you pick.'), ('mass', mass), ('tags', 'aircraft jet turbojet '+tags+' cowl plane propuls')): sub(rf'^\t{k} = [^\n]*', f'\t{k} = {v}')
    objs = lambda on: '\n'.join(f'\t\t\t\t{n} = {str(v).lower()}' for n, v in [('Cowl', on), ('Bare', not on)]+[(n, on) for n in g['cowl']]+[(n, not on) for n in g['bare']])
    var = lambda n, d, a, b, m, node, on: f'\t\tVARIANT\n\t\t{{\n\t\t\tname = {n}\n\t\t\tdisplayName = {d}\n\t\t\tprimaryColor = {a}\n\t\t\tsecondaryColor = {b}\n{m}\t\t\tNODES\n\t\t\t{{\n\t\t\t\t{node}\n\t\t\t}}\n\t\t\tGAMEOBJECTS\n\t\t\t{{\n{objs(on)}\n\t\t\t}}\n\t\t}}\n'
    a = t.index('\t\tVARIANT'); b = t.index('\n\t}\n', a)+1
    t = t[:a]+var('Cowled', look, '#dddee0', '#969692', f'\t\t\tmass = {cowl}\n', front, True)+var('Uncowled', 'Bare', '#969692', '#96603e', '', bare, False)+t[b:]
    T = [dry, wet] if wet else [dry]; S = [sd, sw]; i = iter(T); t = re.sub(r'maxThrust = \S+', lambda m: f'maxThrust = {next(i)}', t)
    j = iter(S); t = re.sub(r'(atmosphereCurve\s*\{\s*key = 0 )\S+', lambda m: m[1]+str(round(3600/next(j))), t)
    base = 97.9*.70/.06 if wet else 15.57*1.02/.0105; sub(r'area = \S+', f'area = {dry*sd/base:.4f}')
    if wet:                                                       # subsonic compressor: strongest near the speed of sound, gone at Mach 2
        a = [m.start() for m in re.finditer(r'\t\tvelCurve\n', t)]; keys = (('0 1 0 -0.5', '0.35 0.9 0 0', '0.95 0.98 0 0', '1.4 0.7 -0.9 -0.9', '1.9 0 0 0'), ('0 1 0 -0.3', '0.3 0.95 0 0', '0.95 1.14 0 0', '1.4 0.95 -0.9 -0.9', '2 0 0 0'))
        for p, K in list(zip(a, keys))[::-1]: e = t.index('}', p)+1; t = t[:p]+'\t\tvelCurve\n\t\t{\n'+''.join(f'\t\t\tkey = {k}\n' for k in K)+'\t\t}'+t[e:]
        t = re.sub(r'machLimit = \S+', 'machLimit = 1.6', t); t = re.sub(r'rate = 6', 'rate = 3', t)
        t = re.sub(r'YJ93(NozzleDry|NozzleWet|Heat)', name.upper()+r'\1', t)
        # dry sounds of a closer relative; the afterburner keeps the YJ93's
        t = re.sub(r'yj93_(roar_loop|whine_loop|startup|shutdown)', snd+r'_\1', t)
    else: t = re.sub(r'derwent5_(roar_loop|whine_loop|startup|shutdown)', snd+r'_\1', t)
    t = tagged(t)
    for p in (out, HERE): open(f'{p}/{name}.cfg', 'w').write(t)
