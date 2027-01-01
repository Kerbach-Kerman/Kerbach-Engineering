/* The rules and the ready-made ships of the ship designer's mock-up, without any window. Metres, tonnes, mm of armor, knots, shaft horsepower.
   Real figures and their sources: docs/research/carrier-figures.md. Everything marked GUESS is there to make the window move, not to be copied into KSP unchecked. */
const ERAS=['WWI','Interwar','Early WWII','Late WWII','Postwar'];
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v)), rad=a=>a*Math.PI/180;
/* machinery: name, hint, tonnes for each horsepower, floor in m2 for each horsepower, fuel for each horsepower and hour in kg, era */
const ENGINE={recip:['Steam pistons','cheap, slow ships',.11,.05,.55,0],turb:['Geared turbines','the usual choice',.026,.0125,.40,1],high:['High-pressure turbines','smaller, postwar',.021,.011,.36,4]};
const CATAPULT={none:['None','aircraft roll off',0,0],hyd:['Hydraulic','propeller aircraft',60,1],steam:['Steam','jets',330,4]};
/* typical aircraft, until the player picks saved craft: wingspan, span folded, length, height as stowed in m; loaded weight in t; deck to roll off in m with the ship under way (0: only from a catapult).
   Rounded from memory after the type in brackets, ESTIMATE. Spans of the two small ones lie between folding and fixed wings of the time */
const TYPES=[
 {k:'pbi',n:'Biplane fighter',span:9.1,fold:9.1,len:6.2,high:2.9,t:1.4,run:30},
 {k:'psw',n:'Biplane torpedo bomber',span:13.9,fold:5.3,len:10.9,high:3.8,t:3.5,run:45},
 {k:'psf',n:'Small fighter',span:11.6,fold:5.5,len:8.9,high:3.6,t:3.3,run:55},
 {k:'pbf',n:'Large fighter',span:13.1,fold:4.9,len:10.2,high:4.1,t:5.7,run:65},
 {k:'ptb',n:'Torpedo bomber',span:16.5,fold:5.8,len:12.2,high:4.7,t:7.7,run:75},
 {k:'ptw',n:'Twin-engined fighter',span:15.7,fold:9.8,len:13.8,high:5.1,t:11.7,run:100},
 {k:'pjt',n:'Jet fighter',span:10.9,fold:6.9,len:16.5,high:4.8,t:12.3,run:0},
 {k:'phj',n:'Heavy jet bomber',span:22.1,fold:15,len:22.4,high:4.9,t:31.7,run:0}];
/* saved craft the player has picked; c0, c1, ... count them. KSP writes their size into the first lines of the file: size = span,height,length */
const CRAFT=[];
const fleet=s=>[...TYPES,...CRAFT].filter(t=>s[t.k]>0),kinds=()=>[...TYPES,...CRAFT];
/* ready-made carriers. d: the line in the list, r: real figures [weight t, draft m, knots, crew, range nm at 15 knots] */
const base={era:2,bow:'open',fd:0,ang:0,lev:1,sides:'open',hh:5.3,lc:2,le:0,side:'star',il:30,fun:'island',sty:'us',radar:1,belt:0,hdk:0,mdk:0,tb:0,lay:0,bulk:14,pump:1,skill:2,eng:'turb',shafts:4,units:0,range:10000,hc:127,h1:0,h2:0,mb:0,lb:0,cat:'none',nc:0,wires:9,barr:1,park:1,lsz:14,pbi:0,psw:0,psf:0,pbf:0,ptb:0,ptw:0,pjt:0,phj:0,ball:0,str:10,h2p:'edge',bc:0,bt:2,bi:0,bo:0,bs:0};
const SHIPS=[
 {n:'Casablanca',c:'USA',y:1943,r:[11077,6.32,19,910,10240],set:{era:3,lwl:149.4,bwl:19.9,cb:.576,hgt:18.1,fl:144.5,fw:24.4,hl:78,hw:17.1,il:12,lc:2,fun:'side',bulk:10,eng:'recip',shp:9000,shafts:2,units:1,range:10240,h1:1,mb:16,lb:20,cat:'hyd',nc:1,wires:9,psf:16,ptb:11,lsz:13}},
 {n:'Independence',c:'USA',y:1943,r:[14751,7.39,31.5,1461,13000],set:{era:3,lwl:182.9,bwl:21.8,cb:.488,hgt:21.2,fl:169.2,fw:22.3,hl:78.6,hw:16.7,il:12,lc:2,fun:'side',belt:127,mdk:51,bulk:14,shp:100000,units:1,range:13000,mb:26,lb:16,cat:'hyd',nc:1,wires:8,pbf:24,ptb:9,lsz:13.4}},
 {n:'Ark Royal',c:'UK',y:1938,r:[28164,8.47,31,1580,7600],set:{sty:'uk',era:2,lwl:219.9,bwl:28.9,cb:.51,hgt:28.9,fl:243.8,fw:28.9,lev:2,sides:'closed',hh:4.9,hl:160,hw:18.3,lc:3,bow:'closed',belt:114,mdk:89,tb:38,lay:3,bulk:16,shp:102000,shafts:3,range:9500,hc:114,h2:8,mb:32,lb:32,cat:'hyd',nc:2,wires:8,barr:1,park:0,skill:1,psf:24,psw:36,lsz:13.7}},
 {n:'Yorktown',c:'USA',y:1937,r:[25900,7.9,32.5,2217,12500],set:{era:1,lwl:234.7,bwl:25.4,cb:.539,hgt:24.9,fl:244.6,fw:29.9,hl:166.4,hw:19.2,lc:3,belt:102,mdk:38,tb:19,lay:3,bulk:16,shp:120000,range:12500,h1:8,mb:16,lb:24,cat:'hyd',nc:3,wires:9,radar:0,psf:67,ptb:23,lsz:14.6}},
 {n:'Illustrious',c:'UK',y:1940,r:[29465,8.8,30,1299,10700],set:{sty:'uk',era:2,lwl:216.4,bwl:29.2,cb:.517,hgt:20.9,fl:229.5,fw:29,sides:'closed',hh:4.9,hl:139,hw:18.9,lc:2,bow:'closed',fd:76,belt:114,mdk:0,hdk:51,tb:38,lay:3,bulk:16,shp:111000,shafts:3,range:9000,hc:114,h2:8,mb:48,cat:'hyd',nc:1,wires:6,barr:1,park:0,psf:12,psw:24,lsz:13.7}},
 {n:'Shōkaku',c:'Japan',y:1941,r:[32105,8.87,34.5,1660,9700],set:{sty:'jp',era:2,lwl:250,bwl:26,cb:.543,hgt:23.7,fl:242.2,fw:29,lev:2,sides:'closed',hh:4.8,hl:175,hw:20,lc:3,il:14,fun:'side',belt:46,mdk:90,tb:50,lay:3,bulk:18,shp:160000,range:13000,h2:8,lb:36,wires:10,radar:0,park:0,psf:45,ptb:27,lsz:13}},
 {n:'Essex',c:'USA',y:1942,r:[36960,8.4,33,2631,20000],set:{era:3,lwl:249.9,bwl:28.3,cb:.607,hgt:26.2,fl:262.8,fw:32.9,hl:199.4,hw:21.3,lc:2,le:1,belt:102,hdk:64,mdk:38,tb:19,lay:4,bulk:20,shp:150000,units:1,range:20000,h1:4,h2:4,h2p:'isl',mb:32,lb:46,cat:'hyd',nc:1,wires:12,barr:1,pbf:55,ptb:36,lsz:14.6}},
 {n:'Lexington',c:'USA',y:1927,r:[43746,9.3,33.25,2791,10000],set:{era:1,lwl:259.1,bwl:32.1,cb:.55,hgt:26.7,fl:264,fw:32.3,sides:'closed',hh:6.1,hl:181,hw:22.6,lc:2,bow:'closed',il:50,fun:'apart',belt:150,mdk:51,tb:19,lay:4,bulk:16,shp:180000,range:8000,h1:12,lb:8,cat:'hyd',nc:1,wires:8,barr:0,radar:0,pbi:42,psw:36,lsz:13.7,bc:203,bt:2,bi:4}},
 {n:'Shinano',c:'Japan',y:1944,r:[73000,10.8,28,2400,10000],set:{sty:'jp',era:3,lwl:256,bwl:36.3,cb:.709,hgt:24.0,fl:256,fw:40,sides:'closed',hh:5,hl:163.4,hw:29,lc:2,bow:'closed',fd:75,belt:300,mdk:190,tb:75,lay:3,bulk:16,shp:150000,range:14000,h2:8,lb:105,wires:15,barr:1,park:0,skill:1,pump:0,psf:20,pbf:27,lsz:14.5}},
 {n:'Midway',c:'USA',y:1945,r:[60963,10.5,33,4104,15000],set:{era:3,lwl:274.6,bwl:34.4,cb:.60,hgt:26.3,fl:281.6,fw:34.4,hl:210.9,hw:28.9,hh:5.3,lc:2,le:1,fd:89,belt:185,hdk:51,mdk:51,tb:38,lay:5,bulk:24,shp:212000,units:1,range:15000,h1:18,mb:84,lb:28,cat:'hyd',nc:2,wires:12,barr:1,pbf:97,ptb:33,lsz:17}},
 {n:'Forrestal',c:'USA',y:1955,r:[82300,10.9,34,4378,12000],set:{era:4,lwl:301.7,bwl:39.4,cb:.62,hgt:29.6,fl:310.2,fw:73,ang:10.5,hl:225.5,hw:30.8,hh:7.6,lc:0,le:4,bow:'closed',fd:45,belt:150,hdk:37,mdk:37,tb:76,lay:5,bulk:28,eng:'high',shp:280000,units:1,range:12000,h1:8,cat:'steam',nc:4,wires:6,barr:1,radar:2,il:36,pjt:76,phj:8,lsz:19}}];
for(const p of SHIPS)p.set={...base,...p.set};
/* research. Which era an option belongs to is a GUESS until the mod's owner confirms it */
const LOCKS={eng:{high:4},cat:{hyd:1,steam:4},bow:{closed:1},units:{1:2},radar:{1:2,2:4},pump:{2:3},le:{1:2,2:2,3:2,4:2}};
/* real calibers the two sliders catch at, mm; gun settings of real ships and studies, for the Guns tab */
const BIG=[0,152,203,234,254,283,305,356,381,406,457], FLAK=[76,88,100,105,114,120,127,133];
const MIX=[['No big guns',{bc:0,bi:0,bo:0,bs:0}],['Lexington, 1927',{bc:203,bt:2,bi:4,bo:0,bs:0}],['Akagi, 1927',{bc:203,bt:2,bi:0,bo:2,bs:6}],['Flight-deck cruiser study, 1930',{bc:152,bt:3,bi:0,bo:3,bs:0}]];
/* caps by era, GUESS: length, horsepower, thickest plate */
const CAP={lwl:[200,260,270,290,310],shp:[90000,180000,180000,220000,290000],fd:[0,0,80,90,90]};

const Rules={
 base,SHIPS,LOCKS,CAP,MIX,BIG,FLAK,
 /* speed from power: power = weight^(2/3) x knots^3 / c (the navies' own rule of thumb). c falls with the speed for the length, and a full hull is harder to push */
 coef(kn,l,cb=.56){const f=kn*.5144/Math.sqrt(9.81*l);return clamp(640-1130*f,150,390)*(1-.7*(cb-.56))},
 speed(s,t,shp=s.shp){const w=Math.pow(t/1.016,2/3);let a=1,b=60;for(let i=0;i<40;i++){const m=(a+b)/2;w*m**3/Rules.coef(m,s.lwl,s.cb)>shp?b=m:a=m}return a},
 /* one big gun mount: weights in t, sizes in m. Turret: 190 t for the twin 203 mm of Lexington, 1,730 t for the triple 406 mm of Iowa (NavWeaps). Ring and armored shaft (barbette) from the caliber, GUESS. 130 rounds a gun, in a magazine with armored sides and roof */
 mount(c,n){const q=c/203,turret=190*q**2.7*(n/2)**.85,ring=5.2*q**.95*[0,.8,1,1.15][n],wall=.9*c*clamp((c-150)/250,.1,1);return{turret,ring,wall,shaft:h=>Math.PI*ring*h*wall*7.85e-3,ammo:24*q**3*n,hoist:.35*turret,stiff:.25*turret,mag:3.2*q**1.2*n,box:(b,T)=>3.2*q**1.2*n*(.6*b+1.3*T)*.38*c*7.85e-3}},
 /* can this aircraft be stowed in the hangar, stand on deck, take off? '' or the reason why not. clear: deck beside the island. Folded wings count where the type has them; KSP craft don't fold */
 fits(s,r,t){const w=t.fold,l=t.len,lw=s.lsz*.9,f=v=>(Math.round(v*10)/10).toFixed(1)+' m';let hangar='',deck='',fly='';
  const through=(W,L)=>w<=W&&l<=L||l<=W&&w<=L;
  if(t.high>s.hh-.05)hangar=`${f(t.high)} high, the hangar ${f(s.hh)}`;
  else if(!through(lw,s.lsz+(s.le?3:.4)))hangar=`folded to ${f(w)} by ${f(l)}, too big for lifts of ${f(lw)} by ${f(s.lsz)}`.replace(t.fold===t.span?'folded to ':'@','');
  else if(t.t>r.liftCap)hangar=`${t.t.toFixed(1)} t, the lifts carry ${r.liftCap.toFixed(0)} t`;
  else if(!through(s.hw-.6,r.hl-.6))hangar='too big for the hangar floor';
  if(!through(s.fw-1,r.fl*.5))deck=`too wide for a deck of ${f(s.fw)}`;else if(!s.park)deck='aircraft are parked in the hangar only';
  if(t.span>r.clear)fly=`its wings are ${f(t.span)} wide, the deck has ${f(r.clear)} free${s.side==='none'?'':' beside the island'}`;
  else if(s.cat==='none'||!r.catCap||t.t>r.catCap){if(!t.run)fly=s.cat==='none'?'needs a catapult':`too heavy for this catapult, which throws ${r.catCap} t`;else if(t.run>r.run)fly=`needs ${t.run} m to roll off, she has ${Math.round(r.run)} m`}
  return{hangar,deck,fly,spot:(w+.5)*(l+.5),wide:fly?0:Math.max(1,Math.min(3,Math.floor(r.clear/(t.span+1))))}},
 run(s){
  const E=ENGINE[s.eng],P={},st=7.85e-3,cit=.6*s.lwl,M=s.bc?Rules.mount(s.bc,s.bt):null,C=s.bc?Rules.mount(s.bc,1):null;
  /* what the big guns take away. On the bow: the flight deck ends behind them. Everywhere: shaft and handling rooms go through the hangar or narrow it, magazines fill the hull below */
  const pitch=M?6+3*M.ring:0,front=s.bo?.86*s.lwl/2-s.bo*pitch:1e9,cut=clamp(s.fl/2-front,0,s.fl-30),fl=s.fl-cut;
  const eat=M?1.3*M.ring+3+.5*M.mag:0,side=C?C.ring*.9+1:0,mags=M?(s.bi+s.bo)*(M.mag+1.25*M.ring)+s.bs*(C.mag*.5):0;
  const hl=Math.max(15,s.hl-s.bi*eat-Math.max(0,s.hl/2-s.lwl*.03-front+4+s.bo*(M?M.mag*.5:0))),area=Math.max(60,hl*s.hw*s.lev-s.bs*side*(C?C.ring+4:0)*1.1);
  /* aircraft: all aboard, fueled and armed */
  const F=fleet(s),air=F.reduce((a,t)=>a+s[t.k],0),planes=F.reduce((a,t)=>a+s[t.k]*t.t,0),liftCap=.0046*s.lsz**3.1,liftT=(s.lc+s.le)*90*(s.lsz/14)**2;
  const big=M?(s.bi+s.bo)*(M.turret+M.hoist+M.stiff+M.ammo)+s.bs*(C.turret*.45+C.hoist*.5+C.stiff+C.ammo):0;
  const mount=(n,b)=>n*Math.pow(b,.85)*22*Math.pow(s.hc/127,3)*1.9,h1=mount(s.h1,1),h2=mount(s.h2,2),light=s.mb*4.2+s.lb*1.1,gear=(s.nc?s.nc*CATAPULT[s.cat][2]:0)+liftT;
  P.Machinery=s.shp*E[2]*(s.units?1.05:1)*(1+(s.shafts-4)*.01);
  const stores=planes*.13*s.str;P.Aircraft=planes+stores+250;
  /* hangar: a stronger floor, its sides, fire curtains and sprinklers */
  const bay=s.hl*s.hw*s.lev*.2+2*s.hl*s.hh*s.lev*(s.sides==='closed'?.2:.06),isle=s.side==='none'?0:60+s.il*14;
  /* bare hull: fitted to the real ships, see check_presets.js. Grows with its height too */
  const bare=.1135*Math.sqrt(s.cb)*Math.pow(s.lwl*s.bwl,1.4)*(.7+.3*s.hgt/(.088*s.lwl+3))*(1+(s.bulk-16)*.004+(s.lay-3)*.006)+.25*Math.max(0,fl*(s.fw-s.bwl))+(s.bow==='closed'?.01:0)*s.lwl*s.bwl;
  const range=s.range*(1-clamp((mags-30)/(.6*s.lwl),0,.6));
  let t=bare*1.6,T=8,shafts=0,box=0;for(let i=0;i<50;i++){T=t/(1.025*s.lwl*s.bwl*s.cb);P.Fuel=Math.pow(t/1.016,2/3)*3375/385*range/15*E[4]*1.2/1000;P.Ballast=t*s.ball/100;
   shafts=M?s.bi*M.shaft(Math.max(4,s.hgt-.5*T))+s.bo*M.shaft(Math.max(4,s.hgt-.5*T-5))+s.bs*C.shaft(5)*.6:0;box=M?(s.bi+s.bo)*M.box(s.bwl,T)+s.bs*C.box(s.bwl,T)*.25:0;
   P.Armor=st*(fl*Math.min(s.fw,40)*.4*s.fd+2*cit*4.5*s.belt+cit*s.bwl*(.85*s.hdk+.8*s.mdk))+st*2*cit*10*s.tb;
   P.Hull=bare+bay+isle;P.Guns=big+shafts+box+h1+h2+light+gear;t=P.Hull+P.Armor+P.Machinery+P.Guns+P.Aircraft+P.Fuel+P.Ballast}
  const free=s.hgt-T,kn=Rules.speed(s,t),dep=s.hgt,floor=free-s.lev*(s.hh+.9)-.8;             // free: flight deck over the water; floor: lowest hangar floor over the water
  /* height of each weight over the keel; what: the ones a player can move, for the stability bar */
  const isleGun=M?s.bi*(M.turret+M.stiff):0,bowGun=M?s.bo*(M.turret+M.stiff):0,sideGun=C?s.bs*(C.turret*.45+C.stiff):0,lift=M?M.ring*.35:0;
  const high=[['the armored flight deck',st*fl*Math.min(s.fw,40)*.4*s.fd,dep],['the turrets beside the island',isleGun+(M?s.bi*M.shaft(Math.max(4,dep-.5*T)):0),dep*.9+lift+(s.bi>2?lift:0)],['the guns on the bow',bowGun+(M?s.bo*M.shaft(Math.max(4,dep-.5*T-5)):0),T+Math.max(2,floor)+1+lift+(s.bo-1)*lift*.7],['the guns in the side',sideGun+(C?s.bs*C.shaft(5)*.6:0),T+Math.max(1,floor)],['the heavy anti-aircraft guns',h1+h2,dep*.9+(s.h2p==='isl'?2:0)],['the light guns',light,dep*.9],['the hangar deck armor',st*cit*s.bwl*.85*s.hdk,T+floor],['the hangar',bay,T+floor+s.hh*.4*s.lev],['the aircraft',planes,T+floor+4],['the island',isle,dep+5]];
  const ammo=big?big-isleGun-bowGun-sideGun:0,low=bare*.50*dep+st*(2*cit*4.5*s.belt*T+cit*s.bwl*.8*s.mdk*(T+.5)+2*cit*10*s.tb*T*.5)+P.Machinery*.4*T+gear*dep*.85+(stores+250)*.4*T+ammo*.45*T+box*.5*T+P.Fuel*.3*T+P.Ballast*.6;
  const kg=(low+high.reduce((a,h)=>a+h[1]*h[2],0))/t,gm=.53*T+.052*s.bwl**2/(T*s.cb)-kg;
  const worst=high.map(h=>[h[0],h[1]*(h[2]-kg)/t]).filter(h=>h[1]>.03).sort((a,b)=>b[1]-a[1]).slice(0,2);
  const turn=Math.round(s.lwl*3*(1+(s.lwl/s.bwl-8.8)*.05)*[0,1.2,1.05,1.05,1][s.shafts]/10)*10,lean=Rules.lean((kn*.5144*.56)**2/(9.81*turn/2)*Math.max(1,kg-.53*T),gm,.052*s.bwl**2/(T*s.cb));
  /* people: from what they have to serve; space for them: the decks below the hangar without machinery and magazines, and the gallery under the flight deck */
  const bat=s.mb+s.lb?clamp(Math.round((s.mb+s.lb/2)/8)+2,2,10):0,parts=1+s.h1+s.h2+bat+s.bi+s.bo+s.bs,barrels=(s.bi+s.bo)*s.bt+s.bs,q=s.bc/203;
  const crew=Math.round((150+.008*t+F.reduce((a,t)=>a+s[t.k]*(6+1.3*t.t),0)+5*(s.mb+s.lb)+25*(s.h1+2*s.h2)+35*barrels*Math.max(1,q)+4*s.shp/1000)/10)*10,plant=s.shp*E[3]*(s.units?1.15:1)/(s.bwl*.85);
  const space=Math.max(.5,(s.lwl*s.bwl*.78*(T+Math.max(0,floor))/2.7+fl*s.fw*.3-(plant+mags)*s.bwl*3-s.lay*s.lwl*3-stores*1.5-P.Fuel*.35)/crew),ease=clamp(.55+.45*space/14,.6,1.1),eff=[0,.8,1,1.15][s.skill]*ease;
  /* the deck: width beside the island, sizes of aircraft, room to stand */
  const big1=s.side==='none'?0:5+s.il*.03,clear=Math.max(0,s.fw-big1),run=fl*.5,catCap={none:0,hyd:13,steam:32}[s.cat];
  const standing=fl*Math.min(s.fw,60)*.44-s.wires*30-(M?s.bi*(M.ring*1.5+3)*(M.ring*1.5+1):0)-(s.h2p==='isl'?s.h2*25:0)-(s.side==='none'?0:s.il*big1*.7)-(s.fun!=='side'&&s.side!=='none'?40:0);
  const r={t,T,free,floor,hl,fl,clear,run,liftCap,catCap};
  /* stowing: the hangar first, largest aircraft first, then the deck */
  let inH=area*.9,inD=Math.max(0,s.park?standing:0);const roomH=inH,roomD=inD,group=F.map(t=>({t,n:s[t.k],...Rules.fits(s,r,t)})).sort((a,b)=>b.spot-a.spot);
  for(const g of group){g.below=g.hangar?0:Math.min(g.n,Math.floor(inH/g.spot));inH-=g.below*g.spot;g.on=g.deck?0:Math.min(g.n-g.below,Math.floor(inD/g.spot));inD-=g.on*g.spot;g.over=g.n-g.below-g.on}
  const sum=f=>group.reduce((a,g)=>a+f(g),0),below=sum(g=>g.below),deck=sum(g=>g.on),over=sum(g=>g.over),spot=air?sum(g=>g.n*g.spot)/air:60,room=Math.floor((roomH+roomD)/spot);
  /* minutes until two thirds of the aircraft are in the air. Side by side or from catapults; those on deck behind the first ones and all in the hangar wait for lifts and arming. No flight control without an island. GUESS */
  const able=sum(g=>g.fly?0:g.n),strike=Math.ceil(able*2/3),ctrl=s.side==='none'?1.3:1.14-.14*Math.min(1,Math.max(0,s.il-8)/25),cats=s.nc*({none:0,hyd:1,steam:1.5})[s.cat];
  const fly=able?sum(g=>{if(g.fly)return 0;const ro=g.t.run&&g.t.run<=run?2+1.1*(g.wide-1):0,ca=g.t.t<=catCap?cats:0;return g.n/able*strike/Math.max(.1,Math.max(ro,ca)+.3*Math.min(ro,ca))}):0;
  const bring=Math.max(0,strike-deck*.45),lifts=Math.max(.1,s.lc*.62+s.le),up=bring/lifts*1.5+(s.sides==='closed'?7:2)*(bring?1:0);
  const launch=able?(5+Math.hypot(fly,up))*ctrl/eff:air?Infinity:0;
  const land=strike?strike*.75*ctrl*(s.wires?1/(1-Math.pow(.72,s.wires)):2.6)*(s.ang?.6:s.barr?1:1.4)*(.75+.25/Math.max(.5,lifts/2))*(clear<20?1.15:1)/eff:0,warn=[4,18,28][s.radar]+(s.side==='none'?0:2+Math.round(s.il*.1));
  const hp=Math.round((P.Hull+1.5*(P.Armor+shafts))/100)*100,shell=118*q**3;
  const flak=Math.round((s.h1+2*s.h2)*25*(s.hc/127)**3*15*(127/s.hc)**.7+s.mb*110+s.lb*50);
  Object.assign(r,{P,kn,gm,room,roomH,roomD,usedH:roomH-inH,usedD:roomD-inD,below,deck,over,air,planes,stores,group,able,plant,mags,parts,bat,area,cut,range,crew,ease,eff,space,launch,land,warn,strike,turn,lean,worst,hp,big:big+shafts+box,
   guns:M?{turrets:(s.bi+s.bo)*M.turret+s.bs*C.turret*.45,armor:shafts,box,mags:ammo-.35*(s.bi+s.bo)*M.turret-.5*s.bs*C.hoist,stiff:(s.bi+s.bo)*M.stiff+s.bs*C.stiff,ring:M.ring,len:mags}:null,barrels,broad:(s.bi+s.bo)*s.bt*shell+Math.ceil(s.bs/2)*shell,flak,
   cost:Math.round((P.Hull*3+P.Armor*7+P.Machinery*22*(s.units?1.45:1)+P.Guns*18+P.Aircraft*6+crew*[0,.5,1,3][s.skill])/1000)*1e4});
  r.torps=Rules.survive(s,r);return r},
 /* most degrees of lean in a hard turn. On the circle she keeps 56 % of her speed, and the further she leans the harder her sides push back (half of bm x tan^2). Within a degree of four hulls measured in KSP, pull request 6.
    Without any steadiness of her own she rolls over: 60 */
 lean(pull,gm,bm){if(gm<=0)return 60;let a=0,b=Math.tan(Math.PI/3);for(let i=0;i<40;i++){const t=(a+b)/2;t*gm+.5*bm*t**3<pull?a=t:b=t}return Math.atan(a)*180/Math.PI},
 /* the same ship with just enough beam to be as steady as this one without big guns; null if 45 m don't do it */
 widen(s){const g=Rules.run(Rules.fix({...s,bc:0})).gm;for(let b=s.bwl;b<=45;b=Math.round(b*10+1)/10){const n={...s,bwl:b},r=Rules.run(n);if(r.gm>=g-.01)return{b,r}}return null},
 /* one torpedo of 300 kg: which rooms it opens. at: -1 stern to 1 bow. Much simpler than toolkit/studies/one_part_sinking. GUESS, it only has to show how the choices pull */
 hole(s,r,h){const l=s.lwl/(s.bulk+1),n=Math.ceil(9/l)+(s.bulk<12?1:0),half=s.bwl/2*(1-.75*Math.abs(h.at)**2.4),stop=s.lay>=3?1.1*s.lay:s.lay*.6,deep=Math.min(half,(stop+(s.lay>=3?half*.12:half*.75))*(1-s.tb/300));
  return{x0:h.at*s.lwl/2-n*l/2,x1:h.at*s.lwl/2+n*l/2,z0:half-deep,z1:half,v:n*l*deep*Math.min(r.T+1.5,11)*.72*1.025}},
 /* what the hits break, before any time has passed */
 struck(s,r,holes){const seen={},L=s.lwl;let v0=0,m=0,x=0,hitM=0,hitS=0;
  for(const h of holes)if(!h.bomb){const q=Rules.hole(s,r,h),k=h.side+Math.round(h.at*8),c=(h.at*L/2),n=seen[k]=(seen[k]||0)+1;
   if(Math.abs(c+.1*L)<r.plant/2&&(s.lay<3||n>1))hitM++;if(h.at<-.75)hitS++;
   const v=q.v/Math.pow(n,.6)*(1-.008*(s.bulk-16));v0+=v;m+=h.side*v*(q.z0+q.z1)/2;x+=v*(q.x0+q.x1)/2}
  const B=holes.filter(h=>h.bomb).map(h=>Rules.bomb(s,r,h));hitM+=B.filter(b=>b.where==='machinery').length;
  return{v0,m,x,hitM,hitS,B,fire:Math.min(1.2,B.reduce((q,b)=>q+b.fire,0)),power:hitM?(s.units?Math.max(0,1-.5*hitM):0):1,torps:holes.filter(h=>!h.bomb).length}},
 /* a fire minute by minute: aviation fuel, loaded aircraft and closed sides feed it, crew and pumps fight it. It wears down hit points, and keeps people from the leaks. 1 is a burning hangar */
 track(s,r,holes){const key=JSON.stringify(holes);if(r.trackKey===key)return r.trackOf;const S=Rules.struck(s,r,holes),feed=.030*(s.sides==='closed'?1.35:1)*(.6+.4*Math.min(2.5,(r.planes+.6*r.stores)/900)),fight=.046*r.eff*(.6+.4*[.5,1,1.5][s.pump]*S.power);
  let f=S.fire,leak=0,stopped=0,pumped=0,hp=Math.max(0,r.hp-S.torps*1500-S.B.reduce((q,b)=>q+b.hp,0)),burnt=0;const a0=[0,.15,.42,.6][s.skill]*clamp(r.ease,.7,1.05),b0=[.05,.2,.4][s.pump]*S.power,out=[];
  for(let i=0;i<=1000;i++){const busy=Math.min(1,f);out.push({f,leak,stopped,pumped,hp,burnt});const d=2.2*S.v0*(Math.exp(-i*2/60)-Math.exp(-(i+1)*2/60)),a=a0*(1-.6*busy),b=b0*(1-.4*busy);leak+=d;stopped+=d*a;pumped+=d*(1-a)*b;
   hp=Math.max(0,hp-f*r.hp*.0045*2);burnt+=f*r.below*.004*2;f=f<.02?0:clamp(f*(1+2*(feed*(1-f/3)-fight*(1+.5*Math.max(0,.5-f)))),0,2)}
  r.trackKey=key;return r.trackOf=Object.assign(out,{S})},
 /* the ship so many minutes after the hits. Water comes through the holes at once, then leaks on through torn walls; the crew stops leaks, pumps throw water out, and with power she is also leveled */
 afloat(s,r,holes,min=Infinity){
  const f=T=>min===Infinity?1:1-Math.exp(-min/T),L=s.lwl,S=holes.some(h=>h.bomb)?Rules.track(s,r,holes).S:Rules.struck(s,r,holes),{v0,m,x,power,hitM,hitS,B}=S;
  let leak=2.2*v0*f(60),stopped=leak*[0,.15,.42,.6][s.skill]*clamp(r.ease,.7,1.05),pumped=(leak-stopped)*[.05,.2,.4][s.pump]*power,hp=Math.max(0,r.hp-S.torps*1500),fire=0,burnt=0;
  if(B.length){const T=r.trackOf,i=Math.min(1000,min===Infinity?1000:min/2),j=Math.floor(i),u=i-j,A=T[j],Z=T[Math.min(1000,j+1)],mix=k=>A[k]+(Z[k]-A[k])*u;leak=mix('leak');stopped=mix('stopped');pumped=mix('pumped');hp=mix('hp');fire=mix('f');burnt=Math.min(r.air,Math.round(mix('burnt')+B.reduce((q,b)=>q+b.burnt,0)))}
  const through=v0*f(4),w=through+leak-stopped-pumped,share=v0?w/v0:0;
  const keep=1-([0,.2,.38][s.pump]*power+(s.skill>2?.1:0))*(1-.5*Math.min(1,fire))*f(25),gm=Math.max(.15,.9+.6*r.gm);
  const list=Math.atan(m*share*keep/((r.t+w)*gm))*180/Math.PI,trim=Math.atan(x*share/((r.t+w)*L*.95))*180/Math.PI,sink=w/(1.025*L*s.bwl*.78);
  const edge=Math.max(.5,r.floor)+(s.sides==='closed'?2.5:0)-(s.bs?1:0)-sink-Math.tan(rad(Math.abs(list)))*s.bwl/2-Math.tan(rad(Math.abs(trim)))*L*.45;
  const wet=edge<-1||Math.abs(list)>28||w>.36*r.t,lost=wet?(Math.abs(list)>16?'capsizes':'sinks'):hp<=0?'burns out':'',why=Math.abs(list)>28?'the water lay on one side and pulled her over':w>.36*r.t?'there was more water than she can carry':edge<-1?'the water reached the hangar':hp<=0?'the fire ate all her hit points':'';
  const shafts=Math.max(0,1-hitS/s.shafts);
  return{w,list,trim,sink,edge,lost,why,through,leak,stopped,pumped,power,hitM,hitS,fill:f(4),hp,fire,burnt,bombs:B,kn:power*shafts>0&&hp>0?Rules.speed(s,r.t+w,s.shp*power*shafts)*(1-Math.min(.5,Math.abs(list)/40)):0}},
 /* a 500 kg bomb. Armor-piercing: goes through 100 mm in all, little explosive. High-explosive: 45 mm, and it sets things alight. GUESS */
 bomb(s,r,h){const ap=h.kind==='ap';let p=ap?100:45;const mid=Math.abs(h.at)<.6,hg=Math.abs(h.at*s.lwl/2+s.lwl*.03)<r.hl/2,below=Math.min(r.air,r.below),hot=ap?.12:.42,name=ap?'The armor-piercing bomb':'The high-explosive bomb',vent=s.sides==='closed'?'Closed sides hold blast and heat in.':'Open sides let the blast out.',fix=Math.round(60/r.eff);p-=s.fd;
  if(p<=0)return{where:'deck',hp:ap?100:400,burnt:0,fire:r.deck&&!ap?.15:0,text:`Flight deck armor of ${s.fd} mm stops ${name.toLowerCase().replace('the ','the ')}.${r.deck&&!ap?' Parked aircraft catch fire.':' Flying goes on.'}`};
  if(hg&&(!ap||(p-=mid?s.hdk:0)<=0))return{where:'hangar',hp:ap?600:1000,burnt:Math.round(below*(ap?.08:.2)),fire:hot*(s.sides==='closed'?1.2:1),text:`${name} bursts in the hangar. ${vent} The deck is mended after ${fix} minutes.`};
  if(!hg&&!ap||(p-=mid?s.mdk:0)<=0||!mid||Math.abs(h.at*s.lwl/2+.1*s.lwl)>=r.plant/2)return{where:'hull',hp:1300,burnt:hg?Math.round(below*.05):0,fire:hot*.6,text:`${name} bursts ${p<=0?'on the armor deck, which saves the machinery':hg?'below the hangar':'in the crew\'s quarters'}. The deck is mended after ${fix} minutes.`};
  return{where:'machinery',hp:1800,burnt:Math.round(below*.05),fire:hot,text:`No deck stops ${name.toLowerCase()}: it bursts in the machinery. ${s.units?'The other unit keeps running.':'All power is gone, for the pumps too.'}`}},
 /* minutes until she is lost, or 0 */
 lostAt(s,r,holes){if(holes.some(h=>h.bomb)){for(let m=0;m<=1990;m+=2)if(Rules.afloat(s,r,holes,m).lost)return Math.max(1,m);return 0}
  if(!Rules.afloat(s,r,holes).lost)return 0;let a=0,b=2000;for(let i=0;i<24;i++){const m=(a+b)/2;Rules.afloat(s,r,holes,m).lost?b=m:a=m}return b},
 survive(s,r){const at=[0,.35,-.35,.6,-.6,.15,-.15,.45,-.45,.25,-.25,.7];const h=[];for(const a of at){h.push({at:a,side:1});if(Rules.afloat(s,r,h).lost)return h.length-1}return at.length},
 /* lost: which single change would have saved her, or else kept her up longest. afloat: which single thing saved her. Every line is tried with the same hits. ok: may this option be used? */
 lessons(s,hits,ok=()=>true){const r=Rules.run(s),lost=Rules.lostAt(s,r,hits),t=(k,v,x)=>({k,v,x}),go=c=>{const n=Rules.fix({...s,[c.k]:c.v}),q=Rules.run(n);return{...c,at:Rules.lostAt(n,q,hits),w:Rules.afloat(n,q,hits).w}};
  if(lost){const o=[];if(s.lay<5)o.push(t('lay',Math.max(3,s.lay+1),`${Math.max(3,s.lay+1)} side layers`));if(s.bulk<30)o.push(t('bulk',Math.min(30,s.bulk+6),`${Math.min(30,s.bulk+6)} bulkheads`));if(s.pump<2)o.push(t('pump',s.pump+1,s.pump?'many pumps':'normal pumps'));if(s.skill<3)o.push(t('skill',s.skill+1,s.skill>1?'a veteran crew':'a trained crew'));if(!s.units)o.push(t('units',1,'machinery in separate units'));if(s.bwl<43)o.push(t('bwl',Math.round(s.bwl*10+20)/10,'2 m more beam'));if(s.hgt<33)o.push(t('hgt',Math.round(s.hgt*10+20)/10,'2 m more height'));if(r.trackOf&&hits.some(h=>h.bomb)){if(s.fd<50)o.push(t('fd',50,'50 mm on the flight deck'));if(s.fd<80)o.push(t('fd',80,'80 mm on the flight deck'));if(s.hdk<60)o.push(t('hdk',60,'60 mm on the hangar deck'));if(s.sides==='closed')o.push(t('sides','open','open hangar sides'));if(s.str>4)o.push(t('str',4,'less fuel and bombs aboard'))}if(s.sides==='open')o.push(t('sides','closed','closed hangar sides'));if(s.tb<50)o.push(t('tb',50,'a torpedo bulkhead of 50 mm'));
   const a=o.filter(c=>ok(c.k,c.v)).map(go),yes=a.filter(c=>!c.at).sort((p,q)=>p.w-q.w);return{lost,saved:!!yes.length,list:(yes.length?yes:a.filter(c=>c.at>lost*1.1).sort((p,q)=>q.at-p.at)).slice(0,3)}}
  const o=[];if(s.lay)o.push(t('lay',Math.min(1,s.lay-1),'her side layers'));if(s.bulk>10)o.push(t('bulk',8,'her many bulkheads'));if(s.pump)o.push(t('pump',0,'her pumps'));if(s.skill>1)o.push(t('skill',1,'her trained crew'));if(s.units)o.push(t('units',0,'her separate machinery units'));if(hits.some(h=>h.bomb)){if(s.fd>=15)o.push(t('fd',0,'her armored flight deck'));if(s.hdk)o.push(t('hdk',0,'her hangar deck armor'));if(s.sides==='open')o.push(t('sides','closed','her open hangar sides'))}
  return{lost:0,list:o.map(go).filter(c=>c.at)}},
 /* faults: tab, text, cures [title, key, value] */
 bad(s,r){const o=[],up=v=>Math.ceil(v*10)/10;
  if(r.floor<1.95)o.push(['hangar',`The hangar floor is ${r.floor<0?'under water':'only '+r.floor.toFixed(1)+' m above the water'}`,[[`${up(s.hgt+2.2-r.floor)} m high`,'hgt',up(s.hgt+2.2-r.floor)],...(s.lev>1?[['One hangar level','lev',1]]:[])]]);
  if(r.gm<.8)o.push(['hull',`Top-heavy: she would roll over${r.worst[0]?`. Most of it comes from ${r.worst[0][0]}`:''}`,[[`Beam ${Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))} m`,'bwl',Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))],...(s.bi?[['No turrets beside the island','bi',0]]:[]),...(s.fd?[['No armor on the flight deck','fd',0]]:[]),...(s.ball<10&&r.T<11.5?[['10 % ballast','ball',10]]:[]),...(s.bc?[['No big guns','bc',0]]:[]),...(r.floor>4?[['2 m less height','hgt',Math.round(s.hgt*10-20)/10]]:[])]]);
  if(r.T>12.5){const l=Math.min(330,Math.ceil(s.lwl*r.T/11.8)),b=Math.min(45,up(s.bwl*r.T/11.8+.5));o.push(['hull',`Too heavy: she lies ${r.T.toFixed(1)} m deep, 12.5 at most`,[...(l>s.lwl?[[`Hull ${l} m long`,'lwl',l]]:[]),...(b>s.bwl?[[`Beam ${b} m`,'bwl',b]]:[]),...(s.ball?[['No ballast','ball',0]]:[]),...(s.bc?[['No big guns','bc',0]]:[]),...(s.belt>20?[['Half the belt armor','belt',Math.round(s.belt/2)]]:[]),...(s.range>6000?[['Less fuel: 6,000 nm','range',6000]]:[]),...(s.shp>20000?[['Two thirds of the power','shp',Math.round(s.shp/1500)*1000]]:[]),...(s.hgt>20?[['2 m less height','hgt',Math.round(s.hgt*10-20)/10]]:[])]])}
  if(r.over){const g=r.group.find(g=>g.over),none=g.hangar&&g.deck;o.push(['planes',none?`${g.t.n}: ${g.hangar}, and ${g.deck}`:`No room for ${r.over} of ${r.air} aircraft`,none?[[`Leave them ashore`,g.t.k,0]]:[[`Carry ${Math.min(r.room,r.air-1)}`,'group',Math.min(.97,(r.air-r.over)/r.air)],...(s.park?[]:[['Park on deck too','park',1]])]])}
  const no=r.group.find(g=>g.fly&&!g.over&&!g.t.saved);if(no)o.push(['planes',`${no.t.n} can't take off: ${no.fly}`,[...(no.t.span<=r.clear&&no.t.t<=32&&!(s.cat==='steam')?[[no.t.t>13||!no.t.run?'Steam catapult':'Hydraulic catapult','cat',no.t.t>13||!no.t.run?'steam':'hyd']]:[]),...(s.bo?[['One turret less on the bow','bo',s.bo-1]]:[]),['Leave them ashore',no.t.k,0]]]);
  if(s.bi&&s.side==='none')o.push(['guns','No island for the turrets to stand beside',[['None there','bi',0],['Island to starboard','side','star']]]);
  if(r.fl<80)o.push(['guns',`The bow guns leave only ${Math.round(r.fl)} m of flight deck`,[[`${s.bo-1} on the bow`,'bo',Math.max(0,s.bo-1)]]]);
  if(s.hl>.82*s.lwl)o.push(['hangar',`The hangar is too long for the hull`,[[`${Math.floor(.82*s.lwl)} m long`,'hl',Math.floor(.82*s.lwl)]]]);
  if(s.hw>.96*s.bwl)o.push(['hangar',`The hangar is wider than the hull`,[[`${Math.floor(.96*s.bwl)} m wide`,'hw',Math.floor(.96*s.bwl)]]]);
  if(s.fl>1.12*s.lwl)o.push(['deck','The flight deck hangs too far over bow and stern',[[`${Math.floor(1.12*s.lwl)} m long`,'fl',Math.floor(1.12*s.lwl)]]]);
  if(s.fw>s.bwl*1.35&&!s.ang)o.push(['deck','A straight deck this wide needs more beam',[[`${Math.floor(s.bwl*1.35)} m wide`,'fw',Math.floor(s.bwl*1.35)]]]);
  if(s.ang&&s.fw<s.bwl*1.45)o.push(['deck','An angled deck must reach out to port',[[`${Math.ceil(s.bwl*1.45)} m wide`,'fw',Math.ceil(s.bwl*1.45)],['Straight deck','ang',0]]]);
  if(s.fw<s.hw+1)o.push(['deck','The flight deck is narrower than the hangar',[[`${Math.ceil(s.hw+1)} m wide`,'fw',Math.ceil(s.hw+1)]]]);
  const may=Math.min(.44*s.lwl,.58*s.lwl-r.mags),hp=Math.floor(s.shp*may/r.plant/1000)*1000;
  if(r.plant>may)o.push(['mach',`Machinery${r.mags>1?' and big-gun magazines take':' takes'} ${Math.round(r.plant+r.mags)} m of the hull, ${Math.round(may+r.mags)} at most`,[...(hp>=5000?[[`${hp.toLocaleString('en-US')} horsepower`,'shp',hp]]:[]),...(r.mags>1?[['No big guns','bc',0]]:[])]]);
  const edge=(s.h1+(s.h2p==='isl'?0:s.h2))*9+r.bat*8+s.le*21;if(edge>1.55*r.fl)o.push(['guns','Not enough deck edge for these guns and lifts',[...(s.h1?[['Fewer single mounts','h1',Math.max(0,Math.floor(s.h1-(edge-1.55*r.fl)/9))]]:[]),...(s.h2&&s.h2p==='edge'&&s.side!=='none'?[['Twins beside the island','h2p','isl']]:[]),...(s.le?[['One edge lift less','le',s.le-1]]:[]),...(s.h2?[['Fewer twins','h2',s.h2-1]]:[]),...(s.mb+s.lb?[['Half the light guns','mb',s.mb>1?Math.floor(s.mb/4)*2:0]]:[])]]);
  return o},
 /* sets one thing; 'group' makes every kind of aircraft fewer by this share */
 set(s,k,v){if(k==='group')for(const t of kinds())s[k=t.k]=Math.floor((s[k]||0)*v);else s[k]=v;return s},
 fix(s){for(const t of CRAFT)s[t.k]=s[t.k]||0;if(s.cat==='none')s.nc=0;else if(!s.nc)s.nc=1;if(s.lc+s.le<1)s.lc=1;if(!s.bc)s.bi=s.bo=s.bs=0;if(s.side==='none'){s.h2p='edge';s.radar=0;s.fun='side'}return s},
 line:s=>Object.keys(base).concat(['lwl','bwl','cb','hgt','fl','fw','hl','hw','shp']).map(k=>k+':'+s[k]).join(' ')
};
/* reads what the window needs from a saved craft: name and size. The weight isn't in the file; here it is guessed from the size, in KSP the game adds it up */
const readCraft=text=>{const g=k=>(new RegExp('^\\s*'+k+'\\s*=\\s*(.+?)\\s*$','m').exec(text)||[])[1],v=(g('size')||'').split(',').map(Number);if(v.length!==3||!v.every(x=>x>0&&x<200))return null;const[span,high,len]=v,t=Math.round(.0105*(span*len)**1.25*10)/10;return{n:(g('ship')||'Saved craft').replace(/ \(Claude sample\)/,''),span,fold:span,len,high,t,run:Math.round(35+4*t),saved:1}};
const addCraft=c=>{const old=CRAFT.find(t=>t.n===c.n);if(old)return Object.assign(old,c,{k:old.k});c.k='c'+CRAFT.length;CRAFT.push(c);return c};
if(typeof module!=='undefined')module.exports={Rules,ERAS,ENGINE,CATAPULT,BIG,FLAK,TYPES,CRAFT,readCraft,addCraft};
