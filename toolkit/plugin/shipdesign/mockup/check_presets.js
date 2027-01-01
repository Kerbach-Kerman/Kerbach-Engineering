/* node check_presets.js: every ready-made carrier beside the real one, and 20,000 random designs without a broken figure */
const {Rules:R}=require('./ship-rules.js');let bad=0;const pc=(a,b)=>((a/b-1)*100).toFixed(0).padStart(4)+' %';
console.log('ship          weight t   real       draft real   knots real   crew  real  balance parts  torps  hull armor mach guns air fuel');
for(const p of R.SHIPS){const s=R.fix({...p.set}),r=R.run(s),f=R.bad(s,r),q=p.r;if(f.length)bad++;
console.log(p.n.padEnd(13),Math.round(r.t),q[0],pc(r.t,q[0]),' ',r.T.toFixed(1),q[1],' ',r.kn.toFixed(1),q[2],' ',r.crew,q[3],' ',r.gm.toFixed(1),' ',r.parts,' ',r.torps,' ',Object.values(r.P).map(Math.round).join(' '),'room',r.room,'/',s.air,'floor',r.floor.toFixed(1),f.length?'FAULT '+f.map(x=>x[1]):'')}
const u=(a,b)=>a+Math.random()*(b-a),pick=a=>a[Math.floor(Math.random()*a.length)];let none=0,nan=0,fit=0,left=0;
for(let i=0;i<20000;i++){const s={...pick(R.SHIPS).set};for(const[k,a,b]of[['lwl',120,330],['bwl',16,45],['cb',.45,.72],['free',8,22],['fl',100,350],['fw',18,80],['hl',40,260],['hw',12,38],['shp',5000,300000],['air',0,140],['fd',0,90],['belt',0,400],['ang',0,11],['h1',0,20],['range',4000,20000]])if(Math.random()<.3)s[k]=k==='cb'?u(a,b):Math.round(u(a,b));R.fix(s);
 let r=R.run(s),f=R.bad(s,r);if(![r.t,r.T,r.kn,r.gm,r.room,r.cost,r.crew,r.torps].every(Number.isFinite))nan++;if(!f.length)fit++;if(f.some(x=>!x[2].length))none++;
 for(let n=0;n<25&&f.length;n++){const c=f[0][2][n%f[0][2].length];s[c[1]]=c[2];R.fix(s);r=R.run(s);f=R.bad(s,r)}if(f.length)left++}
console.log(`random designs: ${fit} of 20000 without a fault, ${nan} with a broken figure, ${none} faults without a cure, ${left} that its own buttons can't put right`);
process.exit(bad||nan||none?1:0)
