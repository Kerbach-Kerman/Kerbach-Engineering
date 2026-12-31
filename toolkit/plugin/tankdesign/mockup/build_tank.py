"""Tank window mock-up: takes the template (window, look) from the other designers' source and puts the tank in as its only family.
Usage: python3 build_tank.py designer-template.html whole-mock-up.html tank-family.js out.html"""
import re,sys
t,whole,fam=(open(p,encoding='utf8').read() for p in sys.argv[1:4])
f=[re.search(r"Race;src:url\(data:font/woff2;base64,([^)]*)",whole)[1]]+re.findall(r"Barlow;font-weight:\d00;src:url\(data:font/woff2;base64,([^)]*)",whole)
for k,v in zip(('@RACE@','@B4@','@B6@'),f): t=t.replace(k,v)
def swap(a,b):
    global t
    assert t.count(a)>=1,a
    t=t.replace(a,b)
swap("@SHEET@","")
# three small additions to the template: a drawing may differ by tab, a piece may name a choice inside its tab, a piece may refuse the outline
swap("F.draw(s)","F.draw(s,tab)")
swap('<g data-p="${x.p}">','<g data-p="${x.p}" data-f="${x.face||\'\'}">')
swap("tab=g.dataset.p;","tab=g.dataset.p;if(tab==='arm'&&g.dataset.f)s.face=g.dataset.f;")
swap("on=mode==='own'&&x.p===tab","on=mode==='own'&&(x.on??x.p===tab)")
# the orange line becomes a button that lists every fault with its cures, and marks the tabs concerned
swap("return w?span(w,1):","return w?(F.cures&&F.bad(s).length?`<button class=\"no\" data-mend>${listing===2?'Back to the tab':w+', fix'}</button>`:span(w,1)):")
swap("listing?listed():","listing===2?F.cures(s):listing?listed():")
swap("if(!bad.size)listing=0;","if(mode==='own'&&F.bad)F.bad(s).forEach(b=>bad.add(b[0]));if(!bad.size&&listing!==2)listing=0;")
swap('title="Not researched"','title="Needs a look"')
swap("if('list' in d){","if('mend' in d){listing=listing===2?0:2;paint()}else if('list' in d){")
# while a slider is dragged, rows may come and go: the one in hand stays, all others are drawn anew round it
m=re.search(r"const A=\[\.\.\.el\.querySelectorAll\('\.body>\.g'\)\].*?\}\);return\}",t,re.S); assert m
t=t.replace(m[0],"const me=document.activeElement,a=me.closest('.g'),z=n.querySelector('#'+me.id)?.closest('.g'),B=el.querySelector('.body');if(!z)return;a.querySelector('span').replaceWith(z.querySelector('span'));[...B.children].forEach(c=>c!==a&&c.remove());const Z=[...z.parentNode.children],at=Z.indexOf(z);Z.forEach((c,i)=>i<at?a.before(c):i>at&&B.append(c));return}")
# a row above the tabs that picks the gun; a gun in the drawing can be clicked too; ten dials in two rows
swap("${mode==='own'?`<div class=\"tabs\">","${mode==='own'&&F.picker?F.picker(s):'<div class=\"gunsel\"></div>'}${mode==='own'?`<div class=\"tabs\">")
swap("else if(d.set)act(()=>s[d.set]=isNaN(d.v)?d.v:+d.v,d.set);","else if(d.set){act(()=>s[d.set]=isNaN(d.v)?d.v:+d.v,d.set);if(d.set==='sel'&&!['gun','ammo','crew'].includes(tab)){tab='gun';paint();show()}}")
swap("data-f=\"${x.face||''}\">","data-f=\"${x.face||''}\" ${x.g!==undefined?`data-g=\"${x.g}\"`:''}>")
swap("s.face=g.dataset.f;","s.face=g.dataset.f;if(tab==='gun'&&g.dataset.g!==undefined)s.sel=g.dataset.g;")
swap("grid-template-columns:repeat(auto-fit,minmax(72px,1fr));gap:6px","grid-template-columns:repeat(5,1fr);gap:6px")
# a strip above the drawing that every tab shows: the space used
swap('  <div class="draw">${F.view3d','  ${mode==="own"&&F.strip?F.strip(s):\'<div class="strip"></div>\'}<div class="draw">${F.view3d')
swap("['.draw','.dials'","['.strip','.draw','.gunsel','.dials'")
swap(">Front</text>",">Front, top</text>")
swap("bar(496,","bar(520,")
a=t.index("/* ---- the engine: its drawing"); b=t.index("const bar2=document")
t=t[:a]+fam+"\nWin(K);\n"+t[b:]
swap("repeat(auto-fit,minmax(min(100%,600px),1fr))","1fr")
t=re.sub(r"<title>.*?</title>","<title>Tank designer mock-up</title>",t)
t=re.sub(r'<meta name="claude:search"[^>]*>','<meta name="claude:search" content="Clickable mock-up of an in-game tank designer window, a tank builder like Sprocket but with tabs and sliders. A side, front and top drawing shows hull, armor, gun mount or turret, gun, ammo, crew, engine and tracks and changes with every choice. Dark green instrument panel with yellow buttons.">',t)
t=re.sub(r"<header><h1>.*?</p>","<header><h1>Tank designer</h1><p>Click a piece of the drawing or a tab. In the Armor tab, click a plate. Mock-up: figures are rough, and the designer isn't in the game yet.</p>",t,flags=re.S)
open(sys.argv[4],'w',encoding='utf8').write(t); print(len(t))
