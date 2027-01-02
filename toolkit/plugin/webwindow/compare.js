// The browser's version against .NET: node compare.js H5DIR NET.txt [SHARE OF]. NET.txt: what the .NET version prints. Lists the lines that differ.
const fs=require('fs'),vm=require('vm'),[,,dir,net,share=0,of=1]=process.argv;
for(const f of['h5.js','h5.meta.js','ships.js','ships.meta.js'])vm.runInThisContext(fs.readFileSync(dir+'/'+f,'utf8'),f);
const txt=fs.readFileSync(net,'utf8').split('\n');let cur=null,kind;const want=[],dmg=[];
for(const l of txt){if(l.startsWith('## ')||l.startsWith('#D ')){cur={d:l.slice(3),lines:[]};(l[1]=='#'?want:dmg).push(cur)}else if(cur)cur.lines.push(l)}
Designer.Start('');let bad=0,lines=0;const kinds={};
function check(c,got,what){got=got.split('\n');while(c.lines.length&&c.lines[c.lines.length-1]=='')c.lines.pop();while(got.length&&got[got.length-1]=='')got.pop();
 for(let i=0;i<Math.max(got.length,c.lines.length);i++){lines++;if(got[i]!==c.lines[i]){bad++;const k=what+(c.lines[i]||'').slice(0,18);kinds[k]=(kinds[k]||0)+1;if(kinds[k]<2)console.log('DIFF',c.d.slice(0,30),'\n  net '+(c.lines[i]||'').slice(0,400),'\n  web '+(got[i]||'').slice(0,400))}}}
want.forEach((c,i)=>{if(i%(of-1||1)==share)check(c,Designer.Tell(c.d),'')});// the damage tests keep the clock of the one before, so one process runs them all, in .NET's order
for(const c of want)if(share==of-1)Designer.Tell(c.d);dmg.forEach((c,i)=>{if(share==of-1)check(c,Designer.Damage(c.d),'damage ')});
console.log(want.length+' designs, '+dmg.length+' damage tests, share '+share+': '+lines+' lines, '+bad+' differ',JSON.stringify(kinds).slice(0,600));
