// node window_fire.js RULES: what the designer's window says of bombs on its Essex, as tests/ShipTests.cs wants it. RULES: ship-rules.js of toolkit/plugin/shipdesign/mockup (pull request 4).
const {Rules:R}=require(require('path').resolve(process.argv[2])),s=R.fix({...R.SHIPS.find(p=>/Essex/.test(p.n)).set}),r=R.run(s);
console.log(['H','A','HHH','HHHA'].map(n=>{const T=R.track(s,r,[...n].map((c,i)=>({bomb:1,kind:c=='A'?'ap':'he',at:0})));return n+':'+[0,30,60,120,240].map(m=>m+'/'+T[m/2].f.toFixed(4)+'/'+T[m/2].hp.toFixed(0)).join(' ')}).join(';'));
