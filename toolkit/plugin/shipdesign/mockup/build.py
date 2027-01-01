"""Puts the ship designer's mock-up into one page: python3 build.py OUT.html   (title letters: toolkit/RacingSansOne-Regular.ttf, SIL Open Font License)"""
import base64, json, os, sys
H = os.path.dirname(os.path.abspath(__file__)); rd = lambda p: open(os.path.join(H, p), encoding='utf8').read()
font = base64.b64encode(open(os.path.join(H, '../../../RacingSansOne-Regular.ttf'), 'rb').read()).decode()
craft = os.path.join(H, '../../../craft/samples')      # only the first lines, with name and size
samples = [''.join(open(os.path.join(craft, f), encoding='utf8').readlines()[:12]) for f in sorted(os.listdir(craft), reverse=True) if f.endswith('.craft')]
t = rd('window.html').replace('@RACE@', font).replace('@RULES@', rd('ship-rules.js')).replace('@WINDOW@', rd('ship-window.js')).replace('@SAMPLES@', json.dumps(samples).replace('<', '\\u003c'))
open(sys.argv[1], 'w', encoding='utf8').write(t); print(len(t) // 1024, 'kB')
