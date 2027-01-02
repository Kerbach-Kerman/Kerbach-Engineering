"""Writes the parts list on the front page (README.md, between the two parts-list marks) from the parts' own .cfg files. Needs nothing but Python.
Usage: python3 toolkit/parts_list.py            after adding or renaming a part, then commit README.md
       python3 toolkit/parts_list.py --check    only says whether the list is current
Type, era and country come from the ke_ words in a part's tags (strategy_tags.py), the text is the first sentence of its description."""
import glob, os, re, sys
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); START, END = '<!-- parts-list: written by toolkit/parts_list.py -->', '<!-- parts-list end -->'
ERAS = dict(ke_ww1='WWI', ke_interwar='Interwar', ke_ww2early='WWII, to 1942', ke_ww2late='WWII, from 1943', ke_postwar='Postwar')
COUNTRIES = dict(ke_us='USA', ke_uk='UK', ke_de='Germany', ke_ussr='USSR', ke_jp='Japan', ke_it='Italy', ke_fr='France')
# a heading, and which parts go there: by the start of the name, or else by the role word in the tags
KINDS = [('Ship designer', ('kerbachShipDesign_',)), ('Tank designer', ('kerbachTankDesign_',)), ('Gun designer', ('kerbachDesign_gun_', 'kerbachShipGun_', *(f'kerbachDesign_{e}_'+k for e in ('ww1', 'interwar', 'ww2early', 'ww2late', 'postwar') for k in ('turret', 'remote_turret', 'loader_turret')))), ('Engine designer', ('kerbachDesign_',)), ('Procedural parts', ('kerbachShape_', 'kerbachGear_')), ('Tank and anti-tank guns', ('kerbachTank_',)), ('Radars', ('kerbachRadar_',)), ('Jet, turboprop and rocket engines', '#jet'), ('Propeller engines', 'ke_engine'), ('Cockpits', 'ke_cockpit'), ('Aircraft guns', 'ke_gun'),
         ('Turrets and flexible mounts', 'ke_turret'), ('Bombs', 'ke_bomb'), ('Rockets', 'ke_rocket'), ('Guided weapons', 'ke_missile'), ('Torpedoes', 'ke_torpedo'), ('Ammunition boxes', 'ke_ammo'), ('Other parts', '')]
ORDER = ['Engine designer', 'Gun designer', 'Tank designer', 'Ship designer', 'Propeller engines', 'Jet, turboprop and rocket engines', 'Cockpits', 'Procedural parts', 'Aircraft guns', 'Turrets and flexible mounts', 'Tank and anti-tank guns', 'Bombs', 'Rockets', 'Guided weapons', 'Torpedoes', 'Radars', 'Ammunition boxes', 'Other parts']


def parts():
    for f in glob.glob(ROOT+'/GameData/KerbachEngineering/**/*.cfg', recursive=True):
        for one in re.split(r'(?m)^(?=PART\b(?!:HAS|\[))', open(f, encoding='utf-8-sig').read())[1:]:
            get = lambda key: (re.search(r'(?m)^\s*'+key+r'\s*=\s*(.*?)\s*$', one) or ['', ''])[1]
            if get('name').startswith('kerbachOption_'): continue              # nothing to build with
            tags = get('tags').split(); about = re.split(r'(?<=[^.\s][^.\s]|\s\d)(?<! No)\.\s+(?=[A-Z0-9"])', get('description'))[0].rstrip('.')+'.'
            jet = 'ke_engine' in tags and re.search(r'Turbojet|Turboprop|Turbofan|Rocket|Jet Engine', get('title')); role = '#jet' if jet else next((t for t in tags if t in {k for _, k in KINDS}), '')
            kind = next(h for h, k in KINDS if (get('name').startswith(k) if isinstance(k, tuple) else k == role or not k))
            yield kind, min((list(ERAS).index(t) for t in tags if t in ERAS), default=len(ERAS)), get('title'), ', '.join(COUNTRIES[t] for t in tags if t in COUNTRIES), about.replace('|', '/').replace('<', '&lt;')


def text():
    every = sorted(parts(), key=lambda p: p[1:3]); out = [START, '', f'**{len(every)} parts** so far. Click a heading to open its list.', '']
    for kind in ORDER:
        some = [p for p in every if p[0] == kind]
        if not some: continue
        plain = kind in ('Procedural parts', 'Ammunition boxes')          # of no country and any era
        out += ['<details>', f'<summary><b>{kind}</b> ({len(some)})</summary>', '', '| Part | About |' if plain else '| Part | Country | Era | About |', '| --- | --- |' if plain else '| --- | --- | --- | --- |']
        out += [f'| {t} | {about} |' if plain else f'| {t} | {land} | {[*ERAS.values(), ""][era]} | {about} |' for _, era, t, land, about in some]+['', '</details>', '']
    return '\n'.join(out+[END])


if __name__ == '__main__':
    file = ROOT+'/README.md'; old = open(file, encoding='utf-8').read(); new = old[:old.index(START)]+text()+old[old.index(END)+len(END):]
    if '--check' in sys.argv: print('parts list: current' if new == old else 'parts list: OUT OF DATE, run python3 toolkit/parts_list.py'); sys.exit(new != old)
    open(file, 'w', encoding='utf-8', newline='\n').write(new); print('parts list:', len(list(parts())), 'parts', '(unchanged)' if new == old else 'written')
