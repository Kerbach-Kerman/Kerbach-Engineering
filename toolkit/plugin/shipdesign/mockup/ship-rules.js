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
const base={era:2,bow:'open',fd:0,ang:0,lev:1,sides:'open',hh:5.3,lc:2,le:0,side:'star',il:30,fun:'island',radar:1,belt:0,hdk:0,mdk:0,tb:0,lay:0,bulk:14,pump:1,skill:2,eng:'turb',shafts:4,units:0,range:10000,hc:127,h1:0,h2:0,mb:0,lb:0,bat:6,cat:'none',nc:0,wires:9,barr:3,park:1,air:40};
const SHIPS=[
 {n:'Casablanca',c:'USA',y:1943,r:[11077,6.32,19,910,10240],set:{era:3,lwl:149.4,bwl:19.9,cb:.576,free:12.5,fl:144.5,fw:24.4,hl:78,hw:17.1,il:12,lc:2,fun:'side',bulk:10,eng:'recip',shp:9000,shafts:2,units:1,range:10240,h1:1,mb:16,lb:20,bat:6,cat:'hyd',nc:1,wires:9,air:27}},
 {n:'Independence',c:'USA',y:1943,r:[14751,7.39,31.5,1461,13000],set:{era:3,lwl:182.9,bwl:21.8,cb:.488,free:13,fl:169.2,fw:22.3,hl:78.6,hw:16.7,il:12,lc:2,fun:'side',belt:127,mdk:51,bulk:14,shp:100000,units:1,range:13000,mb:26,lb:16,bat:6,cat:'hyd',nc:1,wires:8,air:33}},
 {n:'Ark Royal',c:'UK',y:1938,r:[28164,8.47,31,1580,7600],set:{era:2,lwl:219.9,bwl:28.9,cb:.51,free:20.1,fl:243.8,fw:28.9,lev:2,sides:'closed',hh:4.9,hl:160,hw:18.3,lc:3,bow:'closed',belt:114,mdk:89,tb:38,lay:3,bulk:16,shp:102000,shafts:3,range:9500,hc:114,h2:8,mb:32,lb:32,bat:6,cat:'hyd',nc:2,wires:8,barr:1,park:0,skill:1,air:60}},
 {n:'Yorktown',c:'USA',y:1937,r:[25900,7.9,32.5,2217,12500],set:{era:1,lwl:234.7,bwl:25.4,cb:.539,free:16.5,fl:244.6,fw:29.9,hl:166.4,hw:19.2,lc:3,belt:102,mdk:38,tb:19,lay:3,bulk:16,shp:120000,range:12500,h1:8,mb:16,lb:24,bat:6,cat:'hyd',nc:3,wires:9,radar:0,air:90}},
 {n:'Illustrious',c:'UK',y:1940,r:[29465,8.8,30,1299,10700],set:{era:2,lwl:216.4,bwl:29.2,cb:.517,free:12,fl:229.5,fw:29,sides:'closed',hh:4.9,hl:139,hw:18.9,lc:2,bow:'closed',fd:76,belt:114,mdk:0,hdk:51,tb:38,lay:3,bulk:16,shp:111000,shafts:3,range:9000,hc:114,h2:8,mb:48,bat:6,cat:'hyd',nc:1,wires:6,barr:1,park:0,air:36}},
 {n:'Shōkaku',c:'Japan',y:1941,r:[32105,8.87,34.5,1660,9700],set:{era:2,lwl:250,bwl:26,cb:.543,free:14.5,fl:242.2,fw:29,lev:2,sides:'closed',hh:4.8,hl:175,hw:20,lc:3,il:14,fun:'side',belt:46,mdk:90,tb:50,lay:3,bulk:18,shp:160000,range:13000,h2:8,lb:36,bat:6,wires:10,radar:0,park:0,air:72}},
 {n:'Essex',c:'USA',y:1942,r:[36960,8.4,33,2631,20000],set:{era:3,lwl:249.9,bwl:28.3,cb:.607,free:16.8,fl:262.8,fw:32.9,hl:199.4,hw:21.3,lc:2,le:1,belt:102,hdk:64,mdk:38,tb:19,lay:4,bulk:20,shp:150000,units:1,range:20000,h1:4,h2:4,mb:32,lb:46,bat:8,cat:'hyd',nc:1,wires:12,barr:5,air:91}},
 {n:'Shinano',c:'Japan',y:1944,r:[73000,10.8,28,2400,10000],set:{era:3,lwl:256,bwl:36.3,cb:.709,free:14.5,fl:256,fw:40,sides:'closed',hh:5,hl:163.4,hw:29,lc:2,bow:'closed',fd:75,belt:300,mdk:190,tb:75,lay:3,bulk:16,shp:150000,range:14000,h2:8,lb:105,bat:10,wires:15,barr:3,park:0,skill:1,pump:0,air:47}},
 {n:'Midway',c:'USA',y:1945,r:[60963,10.5,33,4104,15000],set:{era:3,lwl:274.6,bwl:34.4,cb:.60,free:15.5,fl:281.6,fw:34.4,hl:210.9,hw:28.9,hh:5.3,lc:2,le:1,fd:89,belt:185,hdk:51,mdk:51,tb:38,lay:5,bulk:24,shp:212000,units:1,range:15000,h1:18,mb:84,lb:28,bat:10,cat:'hyd',nc:2,wires:12,barr:5,air:130}},
 {n:'Forrestal',c:'USA',y:1955,r:[82300,10.9,34,4378,12000],set:{era:4,lwl:301.7,bwl:39.4,cb:.62,free:18.6,fl:310.2,fw:73,ang:10.5,hl:225.5,hw:30.8,hh:7.6,lc:0,le:4,bow:'closed',fd:45,belt:150,hdk:37,mdk:37,tb:76,lay:5,bulk:28,eng:'high',shp:280000,units:1,range:12000,h1:8,bat:0,cat:'steam',nc:4,wires:6,barr:1,radar:2,il:36,air:84}}];
for(const p of SHIPS)p.set={...base,...p.set};
/* research. Which era an option belongs to is a GUESS until the mod's owner confirms it */
const LOCKS={eng:{high:4},cat:{hyd:1,steam:4},bow:{closed:1},units:{1:2},radar:{1:2,2:4},pump:{2:3},le:{1:2,2:2,3:2,4:2}};
/* caps by era, GUESS: length, horsepower, thickest plate */
const CAP={lwl:[200,260,270,290,310],shp:[90000,180000,180000,220000,290000],fd:[0,0,80,90,90]};

const Rules={
 base,SHIPS,LOCKS,CAP,
 /* speed from power: power = weight^(2/3) x knots^3 / c (the navies' own rule of thumb). c falls with the speed for the length; the line through the ten real ships */
 coef(kn,l){const f=kn*.5144/Math.sqrt(9.81*l);return clamp(640-1130*f,150,390)},
 speed(s,t){const w=Math.pow(t/1.016,2/3);let a=3,b=60;for(let i=0;i<40;i++){const m=(a+b)/2;w*m**3/Rules.coef(m,s.lwl)>s.shp?b=m:a=m}return a},
 run(s){
  const E=ENGINE[s.eng],P={},st=7.85e-3,cit=.6*s.lwl;
  const area=s.hl*s.hw*s.lev;
  P.Armor=st*(s.fl*Math.min(s.fw,40)*.4*s.fd+2*cit*4.5*s.belt+cit*s.bwl*(.85*s.hdk+.8*s.mdk))+st*2*cit*10*s.tb;
  P.Machinery=s.shp*E[2]*(s.units?1.05:1);
  const mount=(n,b)=>n*Math.pow(b,.85)*22*Math.pow(s.hc/127,3)*1.9;
  P.Guns=mount(s.h1,1)+mount(s.h2,2)+s.mb*4.2+s.lb*1.1+(s.nc?s.nc*CATAPULT[s.cat][2]:0)+(s.lc+s.le)*90;
  P.Aircraft=s.air*PLANE[s.era]+250;
  /* bare hull: fitted to the ten real ships, see check_presets.js */
  const bare=.0505*Math.sqrt(s.cb)*Math.pow(s.lwl*s.bwl,1.5)*(1+(s.bulk-16)*.004)+.2*Math.max(0,s.fl*(s.fw-s.bwl));
  P.Hull=bare;
  let t=bare*1.5,T=8;for(let i=0;i<30;i++){P.Fuel=Math.pow(t/1.016,2/3)*3375/385*s.range/15*E[4]*1.2/1000;t=P.Hull+P.Armor+P.Machinery+P.Guns+P.Aircraft+P.Fuel}
  T=t/(1.025*s.lwl*s.bwl*s.cb);
  const kn=Rules.speed(s,t),dep=T+s.free,floor=s.free-s.lev*(s.hh+.9)-.8;                     // floor: lowest hangar floor above the water
  const kg=(P.Hull*.50*dep+st*(s.fl*Math.min(s.fw,40)*.4*s.fd*dep+2*cit*4.5*s.belt*T+cit*s.bwl*(.85*s.hdk*(T+floor)+.8*s.mdk*(T+.5))+2*cit*10*s.tb*T*.5)+P.Machinery*.4*T+P.Guns*dep*.85+P.Aircraft*(T+floor+4)+P.Fuel*.3*T)/t;
  const gm=.53*T+.052*s.bwl**2/(T*s.cb)-kg;
  const room=Math.floor(area*.88/SPOT[s.era]+(s.park?s.fl*Math.min(s.fw,45)*.33/SPOT[s.era]:0));
  const plant=s.shp*E[3]*(s.units?1.15:1)/(s.bwl*.85);
  const parts=1+s.h1+s.h2+((s.mb+s.lb)?s.bat:0);
  const r={P,t,T,kn,floor,gm,room,plant,parts,area,crew:Math.round(2.3*Math.pow(t/1.016,2/3)/10)*10,cost:Math.round((P.Hull*3+P.Armor*7+P.Machinery*22+P.Guns*18+P.Aircraft*6)/1000)*10};
  r.torps=Rules.survive(s,r);return r},
 /* one torpedo of 300 kg: which rooms it opens. at: -1 stern to 1 bow. Much simpler than toolkit/studies/one_part_sinking: no time; what leaks on is one factor for the crew. GUESS, it only has to show how the choices pull */
 hole(s,r,h){const l=s.lwl/(s.bulk+1),n=Math.ceil(9/l)+(s.bulk<12?1:0),half=s.bwl/2*(1-.75*Math.abs(h.at)**2.4),stop=s.lay>=3?1.1*s.lay+s.tb/40:s.lay*.6,deep=Math.min(half,stop+(s.lay>=3?half*.12:half*.75));
  return{x0:h.at*s.lwl/2-n*l/2,x1:h.at*s.lwl/2+n*l/2,z0:half-deep,z1:half,v:n*l*deep*Math.min(r.T+1.5,11)*.72*1.025}},
 afloat(s,r,holes){let w=0,m=0,x=0;const seen={};for(const h of holes){const q=Rules.hole(s,r,h),k=h.side+Math.round(h.at*8);seen[k]=(seen[k]||0)+1;const v=q.v/Math.pow(seen[k],.6)*[0,2.9,2,1.5][s.skill]*(1-.008*(s.bulk-16));w+=v;m+=h.side*v*(q.z0+q.z1)/2;x+=v*(q.x0+q.x1)/2}
  const keep=[1,.8,.62,.5][s.pump+(s.skill>2?1:0)],gm=Math.max(.15,.9+.6*r.gm),list=Math.atan(m*keep/((r.t+w)*gm))*180/Math.PI,trim=Math.atan(x/((r.t+w)*s.lwl*.95))*180/Math.PI,sink=w/(1.025*s.lwl*s.bwl*.78);
  const edge=Math.max(.5,r.floor)+(s.sides==='closed'?2.5:0)-sink-Math.tan(rad(Math.abs(list)))*s.bwl/2-Math.tan(rad(Math.abs(trim)))*s.lwl*.45;
  return{w,list,trim,sink,edge,lost:edge<-1||Math.abs(list)>28||w>.36*r.t?(Math.abs(list)>16?'capsizes':'sinks'):''}},
 survive(s,r){const at=[0,.35,-.35,.6,-.6,.15,-.15,.45,-.45,.25,-.25,.7];const h=[];for(const a of at){h.push({at:a,side:1});if(Rules.afloat(s,r,h).lost)return h.length-1}return at.length},
 /* faults: tab, text, cures [title, key, value] */
 bad(s,r){const o=[],up=v=>Math.ceil(v*10)/10;
  if(r.floor<1.95)o.push(['hangar',`The hangar floor is ${r.floor<0?'under water':'only '+r.floor.toFixed(1)+' m above the water'}`,[[`Flight deck ${up(s.free+2-r.floor)} m high`,'free',up(s.free+2-r.floor)],...(s.lev>1?[['One hangar level','lev',1]]:[])]]);
  if(r.gm<.8)o.push(['hull',`Top-heavy: balance ${(Math.round(r.gm*10)/10+0).toFixed(1)} m, she needs 0.8`,[[`Beam ${Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))} m`,'bwl',Math.min(45,up(s.bwl*Math.sqrt(1+(1-r.gm)*.9/(.052*s.bwl**2/(r.T*s.cb)))))],...(s.fd?[['No armor on the flight deck','fd',0]]:[])]]);
  if(r.T>12.5){const l=Math.min(330,Math.ceil(s.lwl*r.T/11.8)),b=Math.min(45,up(s.bwl*r.T/11.8+.5));o.push(['hull',`Too heavy: draft ${r.T.toFixed(1)} m, 12.5 at most`,[...(l>s.lwl?[[`Hull ${l} m long`,'lwl',l]]:[]),...(b>s.bwl?[[`Beam ${b} m`,'bwl',b]]:[]),...(s.belt>20?[['Half the belt armor','belt',Math.round(s.belt/2)]]:[]),...(s.cb<.7?[['Fuller hull','cb',.72]]:[]),...(s.range>6000?[['Less fuel: 6,000 nm','range',6000]]:[])]])}
  if(s.air>r.room)o.push(['hangar',`Room for ${r.room} aircraft, not ${s.air}`,[[`Carry ${r.room}`,'air',r.room],...(s.park?[]:[['Park on deck too','park',1]])]]);
  if(s.hl>.82*s.lwl)o.push(['hangar',`The hangar is too long for the hull`,[[`${Math.floor(.82*s.lwl)} m long`,'hl',Math.floor(.82*s.lwl)]]]);
  if(s.hw>.96*s.bwl)o.push(['hangar',`The hangar is wider than the hull`,[[`${Math.floor(.96*s.bwl)} m wide`,'hw',Math.floor(.96*s.bwl)]]]);
  if(s.fl>1.12*s.lwl)o.push(['deck','The flight deck hangs too far over bow and stern',[[`${Math.floor(1.12*s.lwl)} m long`,'fl',Math.floor(1.12*s.lwl)]]]);
  if(s.fw>s.bwl*1.35&&!s.ang)o.push(['deck','A straight deck this wide needs more beam',[[`${Math.floor(s.bwl*1.35)} m wide`,'fw',Math.floor(s.bwl*1.35)]]]);
  if(s.ang&&s.fw<s.bwl*1.45)o.push(['deck','An angled deck must reach out to port',[[`${Math.ceil(s.bwl*1.45)} m wide`,'fw',Math.ceil(s.bwl*1.45)],['Straight deck','ang',0]]]);
  if(s.fw<s.hw+1)o.push(['deck','The flight deck is narrower than the hangar',[[`${Math.ceil(s.hw+1)} m wide`,'fw',Math.ceil(s.hw+1)]]]);
  if(r.plant>.44*s.lwl)o.push(['mach',`The machinery takes ${Math.round(r.plant)} m of the hull, ${Math.round(.44*s.lwl)} at most`,[[`${Math.floor(s.shp*.44*s.lwl/r.plant/1000)*1000} horsepower`,'shp',Math.floor(s.shp*.44*s.lwl/r.plant/1000)*1000]]]);
  const edge=(s.h1+s.h2)*9+((s.mb+s.lb)?s.bat*8:0)+s.le*21;if(edge>1.55*s.fl)o.push(['guns','Not enough deck edge for these guns and lifts',[['Fewer mounts','h1',Math.max(0,Math.floor(s.h1-(edge-1.55*s.fl)/9))]]]);
  return o},
 fix(s){if(s.cat==='none')s.nc=0;else if(!s.nc)s.nc=1;if(s.lc+s.le<1)s.lc=1;return s},
 line:s=>Object.keys(base).concat(['lwl','bwl','cb','free','fl','fw','hl','hw','shp']).map(k=>k+':'+s[k]).join(' ')
};
if(typeof module!=='undefined')module.exports={Rules,ERAS,ENGINE,CATAPULT,SPOT};
