"""End-of-day check: is everything that was made also on GitHub main?

python3 toolkit/check_github.py SHARED [PC_LIST.json]   (run inside an up-to-date clone; it fetches by itself)
SHARED is the project's kerbach-engineering folder. PC_LIST.json is the saved answer of a recursive
device_list_dir on GameData/KerbachEngineering. Only reads; prints NEW TODAY, then one line per problem.
Files are compared with every version main ever had, so an older copy is not reported as missing.
Left out on purpose: reference drawings and photos, rejected logo options, trial scripts, sound tests, PC backups."""
import glob, json, os, subprocess, sys, time

SHARED = sys.argv[1].rstrip('/') + '/'
MOD = 'GameData/KerbachEngineering/'
LABEL = range(5000, 6500)                 # bytes the shared folder adds to every picture and sound
MEDIA = ('.png', '.wav', '.jpg')
DAY = 86400
# checked by hand on 2026-12-27: superseded pictures, harmless leftovers on the PC, drawings that stay private
# The repository is public: look at every picture and note before adding it. The shared zips are retired.
KNOWN = set('''agency_crest_preview.png anm2_preview.jpg bf109_db605_preview.jpg browning303-turret_preview.jpg
cockpit_spitfire_redo_preview.jpg cowl-shapes_preview.jpg engines-upright_preview.jpg flags_preview.png
merlin_bare_preview.jpg merlin_preview_rebuilt.jpg new-turrets_preview.jpg nose-covers_preview.jpg
sabre_donut_preview.jpg shvak_preview.jpg sperry-ball_v2_preview.jpg spitfire_merlin_intake_preview.jpg
spitfire_merlin_length_preview.jpg spitfire_merlin_rebuilt_preview.jpg turrets_olive_preview.jpg
winged-k-logo_preview.png Ammo/ammo_127x81.mu Parts/kerbach_cockpit_iva.png PluginData/profiles.cfg
PluginData/windows.cfg UI/B612-OFL.txt UI/B612-Regular.ttf UI/RacingSansOne-Regular.ttf
handoff-sbd-p51.md qa-bomber-cockpits.md cockpit-sections-19-aircraft.md 
Dials/de.png Dials/uk.png Dials/uk_ww1.png PluginData/engines.cfg PluginData/speed.cfg
koi/plan.md koi/wishlist-v8.md research/pusher-versions-19-engines.md mockup-source/build.py
designer-round2-window.png designer-window-engine-3.png designer-window-gun-3.png designer-window-ksp.png designer-window-mockup-2.png
designer-window-mockup-ready-made.png designer-window-mockup.html designer-window-mockup.png designer-windows-4.png designer-windows-5.png
tank-window-mockup.html tank-designer/scope.md front-page_preview.jpg qa-turret-faults.jpg qa-turrets-in-ksp.jpg
cockpit-kerbals_preview.jpg explosions-preview.jpg explosions-preview.mp4 jet-cockpits_preview.jpg r1820_match-dauntless_preview.jpg
uniform_raf_preview.jpg uniforms_all_preview.jpg gun-window_categories_preview.jpg koi-1950s-jets_preview.jpg g4m_preview.jpg
window-looks_preview.jpg b17g_chin-spot.jpg bomber_mosquito.jpg early_radials_over_drawings.jpg lancaster_turret-spot.jpg
me163_wall_before-after.jpg pe2_cockpit_sheet.jpg tb3_nose-spot.jpg turrets-clear-glass.jpg'''.split())


def git(*a):
    return subprocess.run(('git',) + a, check=True, capture_output=True, text=True).stdout


def blob(data):
    import hashlib
    return hashlib.sha1(b'blob %d\0' % len(data) + data).hexdigest()


def read(p):
    with open(p, 'rb') as f:
        return f.read()


if git('rev-parse', '--is-shallow-repository').strip() == 'true':
    git('fetch', '-q', '--unshallow', 'origin')      # a cloud clone lacks the older versions
git('fetch', '-q', '--prune', 'origin', '+refs/heads/*:refs/remotes/origin/*')
MAIN = 'origin/main'
tree = {}
for line in git('ls-tree', '-r', '-l', MAIN).splitlines():
    meta, path = line.split('\t')
    tree[path] = (meta.split()[2], int(meta.split()[3]))
ever = {l.split(' ')[0] for l in git('rev-list', '--objects', MAIN).splitlines()}
mod = {p[len(MOD):]: v for p, v in tree.items() if p.startswith(MOD)}
now, bad = time.time(), []

commits = git('log', '--since=24 hours ago', '--format=%h %s', MAIN).splitlines()
print('NEW TODAY: %d commits on main' % len(commits))

# 1. branches with work of the last two days that main lacks
for line in git('for-each-ref', '--format=%(refname) %(committerdate:unix)', '--no-merged', MAIN, 'refs/remotes/origin/').splitlines():
    ref, when = line.split()
    if now - int(when) < 2*DAY and not ref.endswith('/HEAD') and '/mailbox/' not in ref:   # mailbox/: messages between the two projects, never merged
        lost = [l.split('\t')[1] for l in git('ls-tree', '-r', ref).splitlines() if l.split()[2] not in ever]
        base = git('merge-base', MAIN, ref).strip()
        own = set(git('diff', '--name-only', base, ref).splitlines())
        lost = [p for p in lost if p in own]
        if lost:
            bad.append('BRANCH %s: %d files not on main: %s' % (ref.split('origin/')[1], len(lost), ', '.join(lost[:8])))

# 2. sizes every picture and sound of the mod ever had on main, so an outdated copy in pc-sync is not reported
past = {}
pairs = [l.split(' ', 1) for l in git('rev-list', '--objects', MAIN).splitlines() if MOD in l and l.endswith(MEDIA)]
sizes = subprocess.run(['git', 'cat-file', '--batch-check=%(objectsize)'], input='\n'.join(h for h, _ in pairs), check=True, capture_output=True, text=True).stdout.split()
for (h, p), size in zip(pairs, sizes):
    past.setdefault(p[len(MOD):], set()).add(int(size))


# 3. pc-sync, 4. the PC: pictures and sounds by size without the label, the rest exactly
def compare(tag, files, content=None):
    for n, size in sorted(files.items()):
        if n in KNOWN or '@thumbs' in n:
            continue
        if n not in mod:
            bad.append('%s ONLY %s' % (tag, n))
        elif size != mod[n][1] and not (n.endswith(MEDIA) and any(size - old in LABEL for old in ({mod[n][1]} | (past.get(n, set()) if tag != 'PC' else set())))):
            if not (content and blob(content(n)) in ever):
                bad.append('%s DIFFERS %s' % (tag, n))


sync = SHARED + 'pc-sync/KerbachEngineering/'
compare('PC-SYNC', {os.path.relpath(os.path.join(d, f), sync): os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(sync) for f in fs},
        lambda n: read(sync + n))
if len(sys.argv) > 2:
    doc = json.load(open(sys.argv[2]))
    if isinstance(doc, list):
        doc = json.loads(doc[0]['text'])
    pc = {e['name'].replace('\\', '/'): e['size'] for e in doc['entries'] if e['type'] == 'file'}
    if doc.get('truncated') or not pc:
        bad.append('PC list is cut short or empty: list its folders one by one')
    compare('PC', pc)
    bad += ['PC LACKS ' + n for n in mod if n not in pc]
else:
    print('PC NOT CHECKED (no list given)')

# 5. toolkit sources, notes and previews in the shared folder
SKIP = ('pc-', 'sound-tests', 'logo-options', 'ammo-boxes', 'light-guns', 'logs', 'repo-check')
for d, dirs, fs in os.walk(SHARED):
    if 'cockpit-research/bombers' in d:       # one-off measuring scripts beside the private drawings
        continue
    if d == SHARED:
        dirs[:] = [x for x in dirs if not x.startswith(SKIP)]
    for f in fs:
        p = os.path.join(d, f)
        if f.endswith(('.py', '.cs', '.js', '.sh', '.md', '.craft')) and f not in KNOWN and p[len(SHARED):] not in KNOWN and blob(read(p)) not in ever:
            bad.append('SHARED ONLY ' + p[len(SHARED):])
previews = {os.path.basename(p) for p in tree if p.startswith('previews/')}
for p in glob.glob(SHARED + '*preview*') + glob.glob(SHARED + '*/*_preview.*') + glob.glob(SHARED + 'previews/*.*'):
    n = os.path.basename(p)
    if os.path.isfile(p) and n not in previews and n not in KNOWN and 'over' not in n and '/pc-' not in p:
        bad.append('PREVIEW ONLY ' + p[len(SHARED):])

print('\n'.join(bad) if bad else 'ALL ON GITHUB')
