"""Puts the ship designer's mock-up into one page: python3 build.py OUT.html   (title letters: toolkit/RacingSansOne-Regular.ttf, SIL Open Font License)"""
import base64, os, sys
H = os.path.dirname(os.path.abspath(__file__)); rd = lambda p: open(os.path.join(H, p), encoding='utf8').read()
font = base64.b64encode(open(os.path.join(H, '../../../RacingSansOne-Regular.ttf'), 'rb').read()).decode()
t = rd('window.html').replace('@RACE@', font).replace('@RULES@', rd('ship-rules.js')).replace('@WINDOW@', rd('ship-window.js'))
open(sys.argv[1], 'w', encoding='utf8').write(t); print(len(t) // 1024, 'kB')
