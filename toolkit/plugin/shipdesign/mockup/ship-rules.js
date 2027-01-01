/* The rules and the ready-made ships of the ship designer's mock-up, without any window. Metres, tonnes, mm of armor, knots, shaft horsepower.
   Real figures and their sources: docs/research/carrier-figures.md. Everything marked GUESS is there to make the window move, not to be copied into KSP unchecked. */
const ERAS=['WWI','Interwar','Early WWII','Late WWII','Postwar'];
const clamp=(v,a,b)=>Math.min(b,Math.max(a,v)), rad=a=>a*Math.PI/180;
/* machinery: name, hint, tonnes for each horsepower, floor in m2 for each horsepower, fuel for each horsepower and hour in kg, era */
const ENGINE={recip:['Steam pistons','cheap, slow ships',.11,.05,.55,0],turb:['Geared turbines','the usual choice',.026,.0125,.40,1],high:['High-pressure turbines','smaller, postwar',.021,.011,.36,4]};
const CATAPULT={none:['None','aircraft roll off',0,0],hyd:['Hydraulic','propeller aircraft',60,1],steam:['Steam','jets',330,4]};
/* room for one aircraft in the hangar and on deck, m2, folded; weight with its fuel, bombs and spares in tonnes. GUESS */
const SPOT=[40,46,44,46,100], PLANE=[3,6,8,10,33];
/* ready-made carriers. d: the line in the list, r: real figures [weight t, draft m, knots, crew, range nm at 15 knots] */
const base={era:2,bow:'open',fd:0,ang:0,lev:1,sides:'open',hh:5.3,lc:2,le:0,side:'star',il:30,fun:'island',radar:1,belt:0,hdk:0,mdk:0,tb:0,lay:0,bulk:14,pump:1,skill:2,eng:'turb',shafts:4,units:0,range:10000,hc:127,h1:0,h2:0,mb:0,lb:0,cat:'none',nc:0,wires:9,barr:1,park:1,air:40,ball:0,str:10,h2p:'edge',bc:0,bt:2,bi:0,bo:0,bs:0};
const SHIPS=[
 {n:'Casablanca',c:'USA',y:1943,r:[11077,6.32,19,910,10240],set:{era:3,lwl:149.4,bwl:19.9,cb:.576,free:12.5,fl:144.5,fw:24.4,hl:78,hw:17.1,il:12,lc:2,fun:'side',bulk:10,eng:'recip',shp:9000,shafts:2,units:1,range:10240,h1:1,mb:16,lb:20,cat:'hyd',nc:1,wires:9,air:27}},
 {n:'Independence',c:'USA',y:1943,r:[14751,7.39,31.5,1461,13000],set:{era:3,lwl:182.9,bwl:21.8,cb:.488,free:13,fl:169.2,fw:22.3,hl:78.6,hw:16.7,il:12,lc:2,fun:'side',belt:127,mdk:51,bulk:14,shp:100000,units:1,range:13000,mb:26,lb:16,cat:'hyd',nc:1,wires:8,air:33}},
 {n:'Ark Royal',c:'UK',y:1938,r:[28164,8.47,31,1580,7600],set:{era:2,lwl:219.9,bwl:28.9,cb:.51,free:20.1,fl:243.8,fw:28.9,lev:2,sides:'closed',hh:4.9,hl:160,hw:18.3,lc:3,bow:'closed',belt:114,mdk:89,tb:38,lay:3,bulk:16,shp:102000,shafts:3,range:9500,hc:114,h2:8,mb:32,lb:32,cat:'hyd',nc:2,wires:8,barr:1,park:0,skill:1,air:60}},
 {n:'Yorktown',c:'USA',y:1937,r:[25900,7.9,32.5,2217,12500],set:{era:1,lwl:234.7,bwl:25.4,cb:.539,free:16.5,fl:244.6,fw:29.9,hl:166.4,hw:19.2,lc:3,belt:102,mdk:38,tb:19,lay:3,bulk:16,shp:120000,range:12500,h1:8,mb:16,lb:24,cat:'hyd',nc:3,wires:9,radar:0,air:90}},
 {n:'Illustrious',c:'UK',y:1940,r:[29465,8.8,30,1299,10700],set:{era:2,lwl:216.4,bwl:29.2,cb:.517,free:12,fl:229.5,fw:29,sides:'closed',hh:4.9,hl:139,hw:18.9,lc:2,bow:'closed',fd:76,belt:114,mdk:0,hdk:51,tb:38,lay:3,bulk:16,shp:111000,shafts:3,range:9000,hc:114,h2:8,mb:48,cat:'hyd',nc:1,wires:6,barr:1,park:0,air:36}},
 {n:'Shōkaku',c:'Japan',y:1941,r:[32105,8.87,34.5,1660,9700],set:{era:2,lwl:250,bwl:26,cb:.543,free:14.5,fl:242.2,fw:29,lev:2,sides:'closed',hh:4.8,hl:175,hw:20,lc:3,il:14,fun:'side',belt:46,mdk:90,tb:50,lay:3,bulk:18,shp:160000,range:13000,h2:8,lb:36,wires:10,radar:0,park:0,air:72}},
 {n:'Essex',c:'USA',y:1942,r:[36960,8.4,33,2631,20000],set:{era:3,lwl:249.9,bwl:28.3,cb:.607,free:16.8,fl:262.8,fw:32.9,hl:199.4,hw:21.3,lc:2,le:1,belt:102,hdk:64,mdk:38,tb:19,lay:4,bulk:20,shp:150000,units:1,range:20000,h1:4,h2:4,h2p:'isl',mb:32,lb:46,cat:'hyd',nc:1,wires:12,barr:1,air:91}},
 {n:'Lexington',c:'USA',y:1927,r:[43746,9.3,33.25,2791,10000],set:{era:1,lwl:259.1,bwl:32.1,cb:.55,free:17.5,fl:264,fw:32.3,sides:'closed',hh:6.1,hl:165,hw:22.6,lc:2,bow:'closed',il:34,belt:150,mdk:51,tb:19,lay:4,bulk:16,shp:180000,range:8000,h1:12,lb:8,cat:'hyd',nc:1,wires:8,barr:0,radar:0,air:78,bc:203,bt:2,bi:4}},
 {n:'Shinano',c:'Japan',y:1944,r:[73000,10.8,28,2400,10000],set:{era:3,lwl:256,bwl:36.3,cb:.709,free:14.5,fl:256,fw:40,sides:'closed',hh:5,hl:163.4,hw:29,lc:2,bow:'closed',fd:75,belt:300,mdk:190,tb:75,lay:3,bulk:16,shp:150000,range:14000,h2:8,lb:105,wires:15,barr:1,park:0,skill:1,pump:0,air:47}},
 {n:'Midway',c:'USA',y:1945,r:[60963,10.5,33,4104,15000],set:{era:3,lwl:274.6,bwl:34.4,cb:.60,free:15.5,fl:281.6,fw:34.4,hl:210.9,hw:28.9,hh:5.3,lc:2,le:1,fd:89,belt:185,hdk:51,mdk:51,tb:38,lay:5,bulk:24,shp:212000,units:1,range:15000,h1:18,mb:84,lb:28,cat:'hyd',nc:2,wires:12,barr:1,air:130}},
 {n:'Forrestal',c:'USA',y:1955,r:[82300,10.9,34,4378,12000],set:{era:4,lwl:301.7,bwl:39.4,cb:.62,free:18.6,fl:310.2,fw:73,ang:10.5,hl:225.5,hw:30.8,hh:7.6,lc:0,le:4,bow:'closed',fd:45,belt:150,hdk:37,mdk:37,tb:76,lay:5,bulk:28,eng:'high',shp:280000,units:1,range:12000,h1:8,cat:'steam',nc:4,wires:6,barr:1,radar:2,il:36,air:84}}];
for(const p of SHIPS)p.set={...base,...p.set};
/* research. Which era an option belongs to is a GUESS until the mod's owner confirms it */
const LOCKS={eng:{high:4},cat:{hyd:1,steam:4},bow:{closed:1},units:{1:2},radar:{1:2,2:4},pump:{2:3},le:{1:2,2:2,3:2,4:2}};
/* what an aircraft of each era needs: metres of deck to roll off (jets can't), height of the hangar. GUESS */
const RUN=[50,55,60,65,999], TALL=[4.4,4.5,4.7,4.9,6.5];
/* big guns beside the heavy anti-aircraft guns: [mm, hint]; gun settings of real ships and studies, for the Guns tab */
const BIG=[0,152,203,283,356,406];
const MIX=[['No big guns',{bc:0,bi:0,bo:0,bs:0}],['Lexington, 1927',{bc:203,bt:2,bi:4,bo:0,bs:0}],['Akagi, 1927',{bc:203,bt:2,bi:0,bo:2,bs:6}],['Flight-deck cruiser study, 1930',{bc:152,bt:3,bi:0,bo:3,bs:0}]];
/* caps by era, GUESS: length, horsepower, thickest plate */
const CAP={lwl:[200,260,270,290,310],shp:[90000,180000,180000,220000,290000],fd:[0,0,80,90,90]};

const Rules={
 base,SHIPS,LOCKS,CAP,MIX,BIG,
 /* speed from power: power = weight^(2/3) x knots^3 / c (the navies' own rule of thumb). c falls with the speed for the length, and a full hull is harder to push */
 coef(kn,l,cb=.56){const f=kn*.5144/Math.sqrt(9.81*l);return clamp(640-1130*f,150,390)*(1-.7*(cb-.56))},
 speed(s,t,shp=s.shp){const w=Math.pow(t/1.016,2/3);let a=1,b=60;for(let i=0;i<40;i++){const m=(a+b)/2;w*m**3/Rules.coef(m,s.lwl,s.cb)>shp?b=m:a=m}return a},
 /* one big turret, tonnes: 190 for the twin 203 mm of Lexington (NavWeaps). With its armored shaft, magazine, shells and stiffer deck 2.5 times that, GUESS */
 turret:(c,n)=>190*Math.pow(c/203,2.7)*Math.pow(n/2,.85)*2.5,
 run(s){
  const E=ENGINE[s.eng],P={},st=7.85e-3,cit=.6*s.lwl,q=s.bc/203;
  /* what the big guns take away. On the bow: the flight deck ends behind them. Beside the island: their shafts go through the hangar. In the side: they narrow it */
  const front=s.bo?.86*s.lwl/2-s.bo*20*q:1e9,cut=clamp(s.fl/2-front,0,s.fl-30),fl=s.fl-cut;
  const hl=Math.max(20,s.hl-s.bi*9*q-Math.max(0,s.hl/2-s.lwl*.03-front+4)),area=Math.max(100,hl*s.hw*s.lev-s.bs*40*q);
  P.Armor=st*(fl*Math.min(s.fw,40)*.4*s.fd+2*cit*4.5*s.belt+cit*s.bwl*(.85*s.hdk+.8*s.mdk))+st*2*cit*10*s.tb;
  P.Machinery=s.shp*E[2]*(s.units?1.05:1)*(1+(s.shafts-4)*.01);
  const mount=(n,b)=>n*Math.pow(b,.85)*22*Math.pow(s.hc/127,3)*1.9,one=s.bc?Rules.turret(s.bc,s.bt):0,cas=s.bc?Rules.turret(s.bc,1)*.5:0;
  const big=(s.bi+s.bo)*one+s.bs*cas,h1=mount(s.h1,1),h2=mount(s.h2,2),light=s.mb*4.2+s.lb*1.1,gear=(s.nc?s.nc*CATAPULT[s.cat][2]:0)+(s.lc+s.le)*90;
  P.Guns=big+h1+h2+light+gear;
  const stores=s.air*PLANE[s.era]*.07*s.str;P.Aircraft=s.air*PLANE[s.era]*.3+stores+250;
  /* bare hull: fitted to the real ships, see check_presets.js */
  const bare=.0505*Math.sqrt(s.cb)*Math.pow(s.lwl*s.bwl,1.5)*(1+(s.bulk-16)*.004+(s.lay-3)*.006)+.2*Math.max(0,fl*(s.fw-s.bwl))+(s.bow==='closed'?.01:0)*s.lwl*s.bwl;
  P.Hull=bare;
  let t=bare*1.5,T=8;for(let i=0;i<40;i++){P.Fuel=Math.pow(t/1.016,2/3)*3375/385*s.range/15*E[4]*1.2/1000;P.Ballast=t*s.ball/100;t=P.Hull+P.Armor+P.Machinery+P.Guns+P.Aircraft+P.Fuel+P.Ballast}
  T=t/(1.025*s.lwl*s.bwl*s.cb);
  const kn=Rules.speed(s,t),dep=T+s.free,floor=s.free-s.lev*(s.hh+.9)-.8;                     // floor: lowest hangar floor above the water
  /* height of each weight over the keel; what: the ones a player can move, for the stability bar */
  const high=[['the armored flight deck',st*fl*Math.min(s.fw,40)*.4*s.fd,dep],['the turrets beside the island',s.bi*one,dep+1],['the guns on the bow',s.bo*one,T+Math.max(2,floor)+2],['the guns in the side',s.bs*cas,T+Math.max(1,floor)],['the heavy anti-aircraft guns',h1+h2,dep*.9+(s.h2p==='isl'?2:0)],['the light guns',light,dep*.9],['the hangar deck armor',st*cit*s.bwl*.85*s.hdk,T+floor],['the aircraft',P.Aircraft-stores,T+floor+4]];
  const low=P.Hull*.50*dep+st*(2*cit*4.5*s.belt*T+cit*s.bwl*.8*s.mdk*(T+.5)+2*cit*10*s.tb*T*.5)+P.Machinery*.4*T+gear*dep*.85+stores*.4*T+P.Fuel*.3*T+P.Ballast*.6;
  const kg=(low+high.reduce((a,h)=>a+h[1]*h[2],0))/t,gm=.53*T+.052*s.bwl**2/(T*s.cb)-kg;
  const worst=high.map(h=>[h[0],h[1]*(h[2]-kg)/t]).filter(h=>h[1]>.03).sort((a,b)=>b[1]-a[1]).slice(0,2);
  const turn=Math.round(s.lwl*3*(1+(s.lwl/s.bwl-8.8)*.05)*[0,1.2,1.05,1.05,1][s.shafts]/10)*10,lean=Math.min(60,Math.atan((kn*.5144*.7)**2/(9.81*turn/2)*Math.max(1,kg-.53*T)/Math.max(.1,gm))*180/Math.PI);
  /* room for aircraft: hangar, and the deck ahead of the wires */
  const below=Math.floor(area*.88/SPOT[s.era]),deck=s.park?Math.max(0,Math.floor((fl*Math.min(s.fw,45)*.36-s.wires*30-s.bi*13*q*(8*q+3)-(s.h2p==='isl'?s.h2*25:0)-(s.fun==='island'&&s.side!=='none'?s.il*5:0))/SPOT[s.era])):0,room=below+deck;
  const plant=s.shp*E[3]*(s.units?1.15:1)/(s.bwl*.85),mags=(s.bi+s.bo)*2.6*q*s.bt+s.bs*1.2*q;
  const bat=s.mb+s.lb?clamp(Math.round((s.mb+s.lb/2)/8)+2,2,10):0,parts=1+s.h1+s.h2+bat+s.bi+s.bo+s.bs,barrels=(s.bi+s.bo)*s.bt+s.bs;
  /* people: from what they have to serve; space for them: the decks below the hangar without machinery and magazines, and the gallery under the flight deck */
  const jet=s.era>3,crew=Math.round((150+.008*t+s.air*(jet?28:12)+5*(s.mb+s.lb)+25*(s.h1+2*s.h2)+35*barrels*Math.max(1,q)+4*s.shp/1000)/10)*10;
  const space=Math.max(.5,(s.lwl*s.bwl*.78*(T+Math.max(0,floor))/2.7+fl*s.fw*.3-(plant+mags)*s.bwl*3-s.lay*s.lwl*3-stores*1.5-P.Fuel*.35)/crew),ease=clamp(.55+.45*space/14,.6,1.1),eff=[0,.8,1,1.15][s.skill]*ease;
  /* minutes until half the aircraft are in the air: rolling off or catapults, lifts for those that don't stand on deck, engines warmed up in an open hangar. GUESS */
  const run=fl*.5,rolls=run>=RUN[s.era],strike=Math.ceil(Math.min(s.air,room)/2),cats=s.nc*({none:0,hyd:jet?.6:1,steam:1.5})[s.cat],ro=rolls?2:0,rate=Math.max(ro,cats)+.3*Math.min(ro,cats),rest=Math.max(0,strike-deck),lifts=s.lc*.6+s.le;
  const launch=rate?(strike?5:0)/eff+(strike/rate+(rest?rest/Math.max(.1,lifts)*.6+(s.sides==='closed'?8:2):0))/eff:Infinity;
  /* minutes until that strike is down again, and from the sighting of attackers to their arrival. GUESS */
  const land=strike?strike*.75*(s.wires?1/(1-Math.pow(.72,s.wires)):2.6)*(s.ang?.6:s.barr?1:1.4)*(s.le?.9:1)/eff:0,warn=[5,20,30][s.radar];
  const hp=Math.round((P.Hull+1.5*P.Armor)/100)*100,shell=118*q**3;
  const flak=Math.round((s.h1+2*s.h2)*25*(s.hc/127)**3*15*(127/s.hc)**.7+s.mb*110+s.lb*50);
  const r={P,t,T,kn,floor,gm,room,below,deck,plant,mags,parts,bat,area,fl,hl,cut,crew,ease,eff,space,launch,land,warn,rolls,run,strike,turn,lean,worst,hp,big,barrels,broad:(s.bi+s.bo)*s.bt*shell+Math.ceil(s.bs/2)*shell,flak,
   cost:Math.round((P.Hull*3+P.Armor*7+P.Machinery*22+P.Guns*18+P.Aircraft*6+crew*[0,.5,1,3][s.skill])/1000)*1e4};
  r.torps=Rules.survive(s,r);return r},
 /* the same ship with just enough beam to be as steady as this one without big guns; null if 45 m don't do it */
 widen(s){const g=Rules.run(Rules.fix({...s,bc:0})).gm;for(let b=s.bwl;b<=45;b=Math.round(b*10+1)/10){const n={...s,bwl:b},r=Rules.run(n);if(r.gm>=g-.01)return{b,r}}return null},
 /* one torpedo of 300 kg: which rooms it opens. at: -1 stern to 1 bow. Much simpler than toolkit/studies/one_part_sinking. GUESS, it only has to show how the choices pull */
 hole(s,r,h){const l=s.lwl/(s.bulk+1),n=Math.ceil(9/l)+(s.bulk<12?1:0),half=s.bwl/2*(1-.75*Math.abs(h.at)**2.4),stop=s.lay>=3?1.1*s.lay:s.lay*.6,deep=Math.min(half,(stop+(s.lay>=3?half*.12:half*.75))*(1-s.tb/300));
  return{x0:h.at*s.lwl/2-n*l/2,x1:h.at*s.lwl/2+n*l/2,z0:half-deep,z1:half,v:n*l*deep*Math.min(r.T+1.5,11)*.72*1.025}},
 /* the ship so many minutes after the hits. Water comes through the holes at once, then leaks on through torn walls; the crew stops leaks, pumps throw water out, and with power she is also leveled */
 afloat(s,r,holes,min=Infinity){
  const f=T=>min===Infinity?1:1-Math.exp(-min/T),seen={};let v0=0,m=0,x=0,hitM=0,hitS=0;const L=s.lwl;
  for(const h of holes)if(!h.bomb){const q=Rules.hole(s,r,h),k=h.side+Math.round(h.at*8),c=(h.at*L/2),n=seen[k]=(seen[k]||0)+1;
   if(Math.abs(c+.1*L)<r.plant/2&&(s.lay<3||n>1))hitM++;if(h.at<-.75)hitS++;
   const v=q.v/Math.pow(n,.6)*(1-.008*(s.bulk-16));v0+=v;m+=h.side*v*(q.z0+q.z1)/2;x+=v*(q.x0+q.x1)/2}
  const B=holes.filter(h=>h.bomb).map(h=>Rules.bomb(s,r,h));hitM+=B.filter(b=>b.where==='machinery').length;
  const power=hitM?(s.units?Math.max(0,1-.5*hitM):0):1,a=[0,.15,.42,.6][s.skill]*clamp(r.ease,.7,1.05),b=[.05,.2,.4][s.pump]*power;
  const leak=2.2*v0*f(60),stopped=leak*a,pumped=(leak-stopped)*b,through=v0*f(4),w=through+leak-stopped-pumped,share=v0?w/v0:0;
  const keep=1-([0,.2,.38][s.pump]*power+(s.skill>2?.1:0))*f(25),gm=Math.max(.15,.9+.6*r.gm);
  const list=Math.atan(m*share*keep/((r.t+w)*gm))*180/Math.PI,trim=Math.atan(x*share/((r.t+w)*L*.95))*180/Math.PI,sink=w/(1.025*L*s.bwl*.78);
  const edge=Math.max(.5,r.floor)+(s.sides==='closed'?2.5:0)-(s.bs?1:0)-sink-Math.tan(rad(Math.abs(list)))*s.bwl/2-Math.tan(rad(Math.abs(trim)))*L*.45;
  const lost=edge<-1||Math.abs(list)>28||w>.36*r.t?(Math.abs(list)>16?'capsizes':'sinks'):'',why=Math.abs(list)>28?'the water lay on one side and pulled her over':w>.36*r.t?'there was more water than she can carry':edge<-1?'the water reached the hangar':'';
  const shafts=Math.max(0,1-hitS/s.shafts),hp=Math.max(0,r.hp-holes.filter(h=>!h.bomb).length*1500-B.reduce((q,b)=>q+b.hp,0));
  return{w,list,trim,sink,edge,lost,why,through,leak,stopped,pumped,power,hitM,hitS,fill:f(4),hp,burnt:Math.min(s.air,B.reduce((q,b)=>q+b.burnt,0)),bombs:B,kn:power*shafts>0?Rules.speed(s,r.t+w,s.shp*power*shafts)*(1-Math.min(.5,Math.abs(list)/40)):0}},
 /* a 500 kg bomb that goes through 75 mm of armor in all: which deck stops it. GUESS */
 bomb(s,r,h){let p=75;const mid=Math.abs(h.at)<.6,hg=Math.abs(h.at*s.lwl/2+s.lwl*.03)<r.hl/2,below=Math.min(s.air,r.below);p-=s.fd;
  if(p<=0)return{where:'deck',hp:200,burnt:0,text:`Flight deck armor of ${s.fd} mm stops the bomb. Flying goes on.`,min:5};
  const fix=Math.round(60/r.eff);
  if(hg&&(p-=mid?s.hdk:0)<=0)return{where:'hangar',hp:800,burnt:Math.round(below*(s.sides==='closed'?.5:.3)),text:`The bomb goes through the flight deck and bursts in the hangar. ${s.sides==='closed'?'Closed sides hold the blast in.':'Open sides let the blast out.'} The deck is mended after ${fix} minutes.`,min:fix};
  if((p-=mid?s.mdk:0)<=0||!mid||Math.abs(h.at*s.lwl/2+.1*s.lwl)>=r.plant/2)return{where:'hull',hp:1300,burnt:hg?Math.round(below*.2):0,text:`The bomb bursts ${p<=0?'on the armor deck, which saves the machinery':'below the hangar'}. The deck is mended after ${fix} minutes.`,min:fix};
  return{where:'machinery',hp:1800,burnt:Math.round(below*.2),text:`No deck stops the bomb: it bursts in the machinery. ${s.units?'The other unit keeps running.':'All power is gone.'}`,min:fix}},
 /* minutes until she is lost, or 0 */
 lostAt(s,r,holes){if(!Rules.afloat(s,r,holes).lost)return 0;let a=0,b=2000;for(let i=0;i<24;i++){const m=(a+b)/2;Rules.afloat(s,r,holes,m).lost?b=m:a=m}return b},
 survive(s,r){const at=[0,.35,-.35,.6,-.6,.15,-.15,.45,-.45,.25,-.25,.7];const h=[];for(const a of at){h.push({at:a,side:1});if(Rules.afloat(s,r,h).lost)return h.length-1}return at.length},
 /* lost: which single change would have saved her, or else kept her up longest. afloat: which single thing saved her. Every line is tried with the same hits. ok: may this option be used? */
 lessons(s,hits,ok=()=>true){const r=Rules.run(s),lost=Rules.lostAt(s,r,hits),t=(k,v,x)=>({k,v,x}),go=c=>{const n=Rules.fix({...s,[c.k]:c.v}),q=Rules.run(n);return{...c,at:Rules.lostAt(n,q,hits),w:Rules.afloat(n,q,hits).w}};
  if(lost){const o=[];if(s.lay<5)o.push(t('lay',Math.max(3,s.lay+1),`${Math.max(3,s.lay+1)} side layers`));if(s.bulk<30)o.push(t('bulk',Math.min(30,s.bulk+6),`${Math.min(30,s.bulk+6)} bulkheads`));if(s.pump<2)o.push(t('pump',s.pump+1,s.pump?'many pumps':'normal pumps'));if(s.skill<3)o.push(t('skill',s.skill+1,s.skill>1?'a veteran crew':'a trained crew'));if(!s.units)o.push(t('units',1,'machinery in separate units'));if(s.bwl<43)o.push(t('bwl',Math.round(s.bwl*10+20)/10,'2 m more beam'));if(s.free<20)o.push(t('free',Math.round(s.free*10+20)/10,'a flight deck 2 m higher'));if(s.sides==='open')o.push(t('sides','closed','closed hangar sides'));if(s.tb<50)o.push(t('tb',50,'a torpedo bulkhead of 50 mm'));
   const a=o.filter(c=>ok(c.k,c.v)).map(go),yes=a.filter(c=>!c.at).sort((p,q)=>p.w-q.w);return{lost,saved:!!yes.length,list:(yes.length?yes:a.filter(c=>c.at>lost*1.1).sort((p,q)=>q.at-p.at)).slice(0,3)}}
  const o=[];if(s.lay)o.push(t('lay',Math.min(1,s.lay-1),'her side layers'));if(s.bulk>10)o.push(t('bulk',8,'her many bulkheads'));if(s.pump)o.push(t('pump',0,'her pumps'));if(s.skill>1)o.push(t('skill',1,'her trained crew'));if(s.units)o.push(t('units',0,'her separate machinery units'));
  return{lost:0,list:o.map(go).filter(c=>c.at)}},
 /* faults: tab, text, cures [title, key, value] */
 bad(s,r){const o=[],up=v=>Math.ceil(v*10)/10;
  if(r.floor<1.95)o.push(['hangar',`The hangar floor is ${r.floor<0?'under water':'only '+r.floor.toFixed(1)+' m above the water'}`,[[`Flight deck ${up(s.free+2-r.floor)} m high`,'free',up(s.free+2-r.floor)],...(s.lev>1?[['One hangar level','lev',1]]:[])]]);
  if(r.gm<.8)o.push(['hull',`Top-heavy: she would roll over${r.worst[0]?`. Most of it comes from ${r.worst[0][0]}`:''}`,[[`Beam ${Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))} m`,'bwl',Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))],...(s.bi?[['No turrets beside the island','bi',0]]:[]),...(s.fd?[['No armor on the flight deck','fd',0]]:[]),...(s.ball<10&&r.T<11.5?[['10 % ballast','ball',10]]:[])]]);
  if(r.T>12.5){const l=Math.min(330,Math.ceil(s.lwl*r.T/11.8)),b=Math.min(45,up(s.bwl*r.T/11.8+.5));o.push(['hull',`Too heavy: she lies ${r.T.toFixed(1)} m deep, 12.5 at most`,[...(l>s.lwl?[[`Hull ${l} m long`,'lwl',l]]:[]),...(b>s.bwl?[[`Beam ${b} m`,'bwl',b]]:[]),...(s.ball?[['No ballast','ball',0]]:[]),...(s.bi+s.bo?[['No big guns','bc',0]]:[]),...(s.belt>20?[['Half the belt armor','belt',Math.round(s.belt/2)]]:[]),...(s.cb<.7?[['Fuller hull','cb',.72]]:[]),...(s.range>6000?[['Less fuel: 6,000 nm','range',6000]]:[])]])}
  if(s.air>r.room)o.push(['hangar',`Room for ${r.room} aircraft, not ${s.air}`,[[`Carry ${r.room}`,'air',r.room],...(s.park?[]:[['Park on deck too','park',1]])]]);
  if(s.hh<TALL[s.era])o.push(['hangar',`The aircraft are ${TALL[s.era].toFixed(1)} m high and don't fit in`,[[`${TALL[s.era]} m high`,'hh',TALL[s.era]]]]);
  if(s.air&&r.launch===Infinity)o.push(['air',s.era>3?'Jets need a catapult to take off':`${Math.round(r.run)} m of deck to roll off, the aircraft need ${RUN[s.era]}`,[[s.era>3?'Steam catapult':'Hydraulic catapult','cat',s.era>3?'steam':'hyd'],...(s.bo?[['One turret less on the bow','bo',s.bo-1]]:[])]]);
  if(s.bi&&s.side==='none')o.push(['guns','No island for the turrets to stand beside',[['None there','bi',0],['Island to starboard','side','star']]]);
  if(r.fl<80)o.push(['guns',`The bow guns leave only ${Math.round(r.fl)} m of flight deck`,[[`${s.bo-1} on the bow`,'bo',Math.max(0,s.bo-1)]]]);
  if(s.hl>.82*s.lwl)o.push(['hangar',`The hangar is too long for the hull`,[[`${Math.floor(.82*s.lwl)} m long`,'hl',Math.floor(.82*s.lwl)]]]);
  if(s.hw>.96*s.bwl)o.push(['hangar',`The hangar is wider than the hull`,[[`${Math.floor(.96*s.bwl)} m wide`,'hw',Math.floor(.96*s.bwl)]]]);
  if(s.fl>1.12*s.lwl)o.push(['deck','The flight deck hangs too far over bow and stern',[[`${Math.floor(1.12*s.lwl)} m long`,'fl',Math.floor(1.12*s.lwl)]]]);
  if(s.fw>s.bwl*1.35&&!s.ang)o.push(['deck','A straight deck this wide needs more beam',[[`${Math.floor(s.bwl*1.35)} m wide`,'fw',Math.floor(s.bwl*1.35)]]]);
  if(s.ang&&s.fw<s.bwl*1.45)o.push(['deck','An angled deck must reach out to port',[[`${Math.ceil(s.bwl*1.45)} m wide`,'fw',Math.ceil(s.bwl*1.45)],['Straight deck','ang',0]]]);
  if(s.fw<s.hw+1)o.push(['deck','The flight deck is narrower than the hangar',[[`${Math.ceil(s.hw+1)} m wide`,'fw',Math.ceil(s.hw+1)]]]);
  const may=Math.min(.44*s.lwl,.5*s.lwl-r.mags),hp=Math.floor(s.shp*may/r.plant/1000)*1000;
  if(r.plant>may)o.push(['mach',`Machinery${r.mags>1?' and big-gun magazines take':' takes'} ${Math.round(r.plant+r.mags)} m of the hull, ${Math.round(may+r.mags)} at most`,[...(hp>=5000?[[`${hp.toLocaleString('en-US')} horsepower`,'shp',hp]]:[]),...(r.mags>1?[['No big guns','bc',0]]:[])]]);
  const edge=(s.h1+(s.h2p==='isl'?0:s.h2))*9+r.bat*8+s.le*21;if(edge>1.55*r.fl)o.push(['guns','Not enough deck edge for these guns and lifts',[...(s.h1?[['Fewer single mounts','h1',Math.max(0,Math.floor(s.h1-(edge-1.55*r.fl)/9))]]:[]),...(s.h2&&s.h2p==='edge'&&s.side!=='none'?[['Twins beside the island','h2p','isl']]:[]),...(s.le?[['One edge lift less','le',s.le-1]]:[]),...(s.h2?[['Fewer twins','h2',s.h2-1]]:[]),...(s.mb+s.lb?[['Half the light guns','mb',s.mb>1?Math.floor(s.mb/4)*2:0]]:[])]]);
  return o},
 fix(s){if(s.cat==='none')s.nc=0;else if(!s.nc)s.nc=1;if(s.lc+s.le<1)s.lc=1;if(!s.bc)s.bi=s.bo=s.bs=0;if(s.bc>203)s.bs=0;if(s.side==='none'){s.h2p='edge';s.radar=0;s.fun='side'}return s},
 line:s=>Object.keys(base).concat(['lwl','bwl','cb','free','fl','fw','hl','hw','shp']).map(k=>k+':'+s[k]).join(' ')
};
if(typeof module!=='undefined')module.exports={Rules,ERAS,ENGINE,CATAPULT,SPOT,BIG,RUN};
