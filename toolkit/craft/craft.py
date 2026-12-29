"""Writes a layout made by Craft.cs as a KSP .craft file.   python3 craft.py layout.json "Name" out.craft ["description"]
The layout's axes are the cockpit's: x right, y forward, z to the belly, metres. The hangar's: x right, y up, z forward."""
import json, sys
import numpy as np

HEIGHT = 2.5            # of the cockpit's middle over the hangar floor
SURFACE = {'wing': '-1|0|0', 'control': '0|1|0', 'retract': '0|1|0', 'fixed': '0|1|0', 'fuselage': '0|0|-1',
           'hercules': '0|0|1', 'hispano': '0|0|-1', 'rp3': '0|1|0', 'mark12': '0|1|0', '20mm': '0|-1|0',
           'bay': '0|0|-1', 'hc4000': '0|1|0', 'gp500': '0|1|0', 'turret': '0|-1|0'}     # node_attach of each part's .cfg
PLACE = {'hercules': '0|-1.04|-0.64', 'hispano': '0|0|-0.55', 'rp3': '0|0.215|0', 'mark12': '0|0.225|0', 'hc4000': '0|0.4318|0', 'gp500': '0|0.199|0'}      # where node_attach is, if not 0,0,0 (hispano: its gun port look)
NODES = {'kerbachCockpit_spitfire': {'top': (0, 1.335, 0), 'bottom': (0, -1.335, -.084)}, 'kerbach_merlin': {'bottom': (0, -1.475, .12)},
         'kerbachCockpit_beaufighter': {'bottom': (0, -1.4, -.347)}, 'kerbach_hercules': {'bottom': (0, -3.25, 0)},      # hercules: its nacelle looks
         'kerbachTorpedo_mark12': {'top': (0, .225, 0)}, 'kerbachRocket_rp3': {'top': (0, .215, 0)},
         'kerbachCockpit_lancaster': {'bottom': (0, -3.167, -.21), 'turret': (0, 2.202, -.6)}, 'kerbach_defiant_turret': {'bottom': (0, 0, 0)},
         'kerbachBomb_hc4000': {'top': (0, .4318, 0)}, 'kerbachBomb_gp500': {'top': (0, .199, 0)}}
RESOURCES = {'kerbachCockpit_spitfire': [('ElectricCharge', 50), ('LiquidFuel', 56)], 'kerbach_merlin': [('IntakeAir', 1)],
             'kerbachCockpit_beaufighter': [('ElectricCharge', 50)], 'kerbach_hercules': [('IntakeAir', 1)], 'kerbachRocket_rp3': [('RP3Rocket', 1)], 'kerbachAmmo_20mm': [('20mmWW2Ammo', 120)],
             'kerbachCockpit_lancaster': [('ElectricCharge', 250)], 'kerbach_defiant_turret': [('303BritishAmmo', 2400)]}
ENGINES = ('kerbach_merlin', 'kerbach_hercules')        # started together by the first press of the space bar
ORDER = ['ModulePartVariants', 'KerbachFittedCowl', 'KerbachBayDoors', 'KerbachProceduralFuselage', 'KerbachProceduralWing', 'KerbachLandingGear', 'KerbachProceduralControl', 'ModuleControlSurface',
         'ModuleWheelSteering', 'ModuleWheelBrakes', 'ModuleAnimateGeneric']      # as in the .cfg files
TO_HANGAR = np.array([[1., 0, 0], [0, 0, -1], [0, 1, 0]])


def quaternion(m):      # x, y, z, w of a matrix whose columns are the axes
    k = np.array([[m[0, 0]-m[1, 1]-m[2, 2], 0, 0, 0], [m[0, 1]+m[1, 0], m[1, 1]-m[0, 0]-m[2, 2], 0, 0],
                  [m[0, 2]+m[2, 0], m[1, 2]+m[2, 1], m[2, 2]-m[0, 0]-m[1, 1], 0], [m[2, 1]-m[1, 2], m[0, 2]-m[2, 0], m[1, 0]-m[0, 1], np.trace(m)]])
    q = np.linalg.eigh(k, 'L')[1][:, -1]
    return q if q[3] >= 0 else -q


def matrix(q):
    x, y, z, w = q
    return np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)], [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)], [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])


def text(v, by=','): return by.join('%.9g' % (0 if abs(c) < 1e-9 else c) for c in v)


def upright(p): return 'upright' in p['modules'].get('part', {})


def nodes(p):
    if p['part'] in NODES: return NODES[p['part']]
    if 'KerbachProceduralFuselage' in p['modules'] and (p['node'] or upright(p)):
        f = {k: float(v) for k, v in p['modules']['KerbachProceduralFuselage'].items() if k in ('length', 'frontSide', 'frontUp', 'rearSide', 'rearUp')}
        return {'top': (f['frontSide'], f['length']/2, -f['frontUp']), 'bottom': (f['rearSide'], -f['length']/2, -f['rearUp'])}
    return {}


def modules(p):
    """Only what differs from the .cfg: KSP keeps a part's own values for the rest."""
    found = {k: dict(v) for k, v in p['modules'].items() if not k.startswith(('resource ', 'fuel', 'part'))}
    flap = found.pop('flap', None); out = []
    for name, fields in sorted(found.items(), key=lambda f: ORDER.index(f[0])):
        actions = {}
        if name == 'KerbachProceduralFuselage' and p['node']: fields['frontJoined'] = 'True'
        if name == 'ModuleAnimateGeneric': actions = {'ToggleAction': fields.pop('group')}
        if name == 'KerbachLandingGear':
            for k in ('craftUp', 'craftForward'): fields[k] = '(' + fields[k].replace(',', ', ') + ')'
        if name == 'ModuleControlSurface':
            # KSP takes the left one for a part turned by half a turn; ours is not, so its flap needs the other sign to go down too
            left = p['id'].endswith(' left')
            fields.update(mirrorDeploy=left, usesMirrorDeploy=True)
            if flap:
                fields.update(deploy=False, deployInvert=False, partDeployInvert=left, deployAngle=p['modules']['KerbachProceduralControl']['travel'])
                actions = {'ActionToggle': 'Custom01'}
        out.append((name, fields, actions))
    return out


def write(layout, name, path, about='Sample made by Claude. Flaps: action group 1.'):
    parts = json.load(open(layout)); by = {p['id']: p for p in parts}; number = {p['id']: 4294400000 - 1000*i for i, p in enumerate(parts)}
    link = lambda i: '%s_%d' % (by[i]['part'].replace('_', '.'), number[i])
    for p in parts:
        axes = np.array([p['x'], p['y'], p['z']], float).T
        if p['part'].endswith('fuselage') and not p['node'] and not upright(p): axes = axes @ np.diag([-1, 1, -1])      # attached by its belly
        p['turn'] = TO_HANGAR @ axes; p['pos'] = TO_HANGAR @ np.array(p['at'], float) + (0, HEIGHT, 0)
    skin = np.array([v for p in parts for m in p['meshes'] for v in m['verts'][::7]], float); size = np.ptp(skin, axis=0)[[0, 2, 1]].round(2)
    out = ['ship = ' + name, 'version = 1.12.5', 'description = ' + about, 'type = SPH', 'size = '+text(size),
           'steamPublishedFileId = 0', 'persistentId = 1914052801', 'rot = 0,0,0,0', 'missionFlag = Squad/Flags/default', 'vesselType = Plane',
           'OverrideDefault = False,False,False,False', 'OverrideActionControl = 0,0,0,0', 'OverrideAxisControl = 0,0,0,0', 'OverrideGroupNames = ,,,']
    for i, p in enumerate(parts):
        up = by.get(p['parent']); q = quaternion(p['turn']); engine = p['part'] in ENGINES; own = p['modules'].get('part', {})
        at0, turn0 = (p['pos'], p['turn']) if not up else (up['turn'].T @ (p['pos']-up['pos']), up['turn'].T @ p['turn'])
        out += ['PART', '{', '\tpart = ' + link(p['id']), '\tpartName = Part', '\tpersistentId = %d' % (1914052900+i), '\tpos = ' + text(p['pos']),
                '\tattPos = 0,0,0', '\tattPos0 = ' + text(at0), '\trot = ' + text(q), '\tattRot = 0,0,0,1', '\tattRot0 = ' + text(quaternion(turn0)),
                '\tmir = ' + ('1,1,-1' if p['insideOut'] else '1,1,1'), '\tsymMethod = Mirror', '\tautostrutMode = ' + own.get('autostrut', 'Off'), '\trigidAttachment = False',
                '\tistg = %d' % (0 if engine else -1), '\tresPri = 0', '\tdstg = 0', '\tsidx = %d' % (0 if engine else -1), '\tsqor = %d' % (0 if engine else -1),
                '\tsepI = -1', '\tattm = %d' % (0 if p['node'] or not up else 1), '\tsameVesselCollision = False', '\tmodCost = 0', '\tmodMass = 0', '\tmodSize = 0,0,0']
        out += ['\tlink = ' + link(c['id']) for c in parts if c['parent'] == p['id']]
        if p['sym']: out.append('\tsym = ' + link(p['sym']))
        joined = {}
        if p['node']: joined[p['node'].split(',')[0]] = p['parent']
        for c in parts:
            if c['parent'] == p['id'] and c['node']: joined[c['node'].split(',')[1]] = c['id']
        if up and not p['node']:
            kind = p['part'].split('_')[-1]
            out.append('\tsrfN = srfAttach,%s,%s,%s,%s,%s' % (link(p['parent']), 'SkinHull' if up['part'].startswith('kerbachCockpit') else 'Hull', PLACE.get(kind, '0|0|0'), SURFACE[kind], PLACE.get(kind, '0|0|0')))
        for n, at in nodes(p).items():
            place = '_'+text(at, '|')+'_'+{'top': '0|1|0', 'turret': '0|0|-1'}.get(n, '0|-1|0')
            out.append('\tattN = %s,%s%s%s' % (n, link(joined[n]) if n in joined else 'Null_0', place, place))
        for empty in ('EVENTS', 'ACTIONS', 'PARTDATA'): out += ['\t'+empty, '\t{', '\t}']
        for m, fields, actions in modules(p):
            out += ['\tMODULE', '\t{', '\t\tname = '+m, '\t\tisEnabled = True'] + ['\t\t%s = %s' % f for f in fields.items()] + ['\t\tstagingEnabled = True', '\t\tEVENTS', '\t\t{', '\t\t}', '\t\tACTIONS', '\t\t{']
            for a, g in actions.items(): out += ['\t\t\t'+a, '\t\t\t{', '\t\t\t\tactionGroup = '+g, '\t\t\t}']
            out += ['\t\t}', '\t\tUPGRADESAPPLIED', '\t\t{', '\t\t}', '\t}']
        for r, a, most in [(r, a, a) for r, a in RESOURCES.get(p['part'], [])] + [(m.split()[1], float(f['amount']), float(f['maxAmount'])) for m, f in p['modules'].items() if m.startswith('resource ')]:
            shown = str(r != 'IntakeAir')
            out += ['\tRESOURCE', '\t{', '\t\tname = '+r, '\t\tamount = %g' % a, '\t\tmaxAmount = %g' % most, '\t\tflowState = True', '\t\tisTweakable = '+shown,
                    '\t\thideFlow = False', '\t\tisVisible = '+shown, '\t\tflowMode = Both', '\t}']
        out.append('}')
    open(path, 'w', encoding='utf-8', newline='\r\n').write('\n'.join(out)+'\n')


if __name__ == '__main__': write(*sys.argv[1:5])
