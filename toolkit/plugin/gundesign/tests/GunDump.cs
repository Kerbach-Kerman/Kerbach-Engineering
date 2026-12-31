// Writes designed guns as .json for gun_preview.py and prints their figures: mono dump.exe OUT.json "cal:20 nx:2" ["..." ...]
// mono dump.exe - test: builds 1,200 random designs; fails if a number is not finite, a face has no area on the picture, or guns overlap.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using KerbachEngineering.Design;using UnityEngine;
static class GunDump{
 static string N(float f){return f.ToString("0.#####",CultureInfo.InvariantCulture);}
 static string L(IEnumerable<string> l){return "["+string.Join(",",l.ToArray())+"]";}
 static string P(Vector3 v){return "["+N(v.x)+","+N(v.y)+","+N(v.z)+"]";}
 static bool Bad(float f){return float.IsNaN(f)||float.IsInfinity(f);}
 static string Check(GunDesign d,GunModel m){PartMesh q=m.mesh;GunFigures f=d.Figures();
  foreach(Vector3 v in q.vertices)if(Bad(v.x+v.y+v.z)||v.magnitude>9)return "vertex "+P(v);foreach(Vector3 n in q.normals)if(Bad(n.x+n.y+n.z)||Mathf.Abs(n.magnitude-1)>.01f)return "normal "+P(n);
  if(q.vertices.Min(v=>v.y)<-.001f)return "below the attach point "+N(q.vertices.Min(v=>v.y));
  int flat=0;for(int i=0;i<q.triangles.Count;i+=3){Vector2 a=q.uv[q.triangles[i]],b=q.uv[q.triangles[i+1]],c=q.uv[q.triangles[i+2]];if(Mathf.Abs((b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x))<1e-10f)flat++;}if(flat>0)return flat+" triangles without a place on the picture";
  foreach(float x in new[]{f.rate,f.hot+.001f,f.ready,f.share,f.spread,f.kg,f.cost,f.hits})if(Bad(x)||x<=0)return "figures";if(d.nx>1&&d.gx<2*d.HalfWidth)return "overlap";if(GunDesign.Parse(d.ToString()).ToString()!=d.ToString())return "text changes when read again";
  if(q.vertices.Count>65000)return "too many corners";return null;}
 static PartMesh[] All(TurretModel m){return new[]{m.ring,m.shell,m.glass,m.guns};}
 static string Json(PartMesh q){return "{\"v\":"+L(q.vertices.Select(P))+",\"n\":"+L(q.normals.Select(P))+",\"uv\":"+L(q.uv.Select(v=>"["+N(v.x)+","+N(v.y)+"]"))+",\"t\":"+L(Enumerable.Range(0,q.triangles.Count/3).Select(i=>"["+q.triangles[3*i]+","+q.triangles[3*i+1]+","+q.triangles[3*i+2]+"]"))+"}";}
 static int Main(string[] a){
  if(a[1]=="turrets"){var list=new List<string>();foreach(string text in a.Skip(2)){var d=GunDesign.Parse(text);var w=System.Diagnostics.Stopwatch.StartNew();var m=TurretBuilder.Build(d);long ms=w.ElapsedMilliseconds;var s=new TurretShape(d);GunFigures f=d.Figures();
    Console.WriteLine(d+"\n  triangles ring "+m.ring.triangles.Count/3+", shell "+m.shell.triangles.Count/3+", glass "+m.glass.triangles.Count/3+", guns "+m.guns.triangles.Count/3+"; "+ms+" ms; R "+N(s.R)+" H "+N(s.H)+" roof "+N(s.roof)+" back "+N(s.back)+" P "+N(s.P)+" slot "+N(s.slot)+"; needs "+N(d.Need(d.mount))+", kg "+N(f.kg)+", turn "+N(f.turn)+", hits "+N(f.hits)+", crew "+m.crew);
    list.Add("{\"text\":\""+d+"\",\"tilts\":"+(m.shellTilts?1:0)+",\"sideways\":"+(m.sideways?1:0)+",\"pivot\":"+P(m.pivot)+",\"eyes\":"+P(m.eyes)+",\"crew\":\""+m.crew+"\",\"parts\":"+L(All(m).Select(Json))+"}");}
   File.WriteAllText(a[0],"["+string.Join(",\n",list.ToArray())+"]");return 0;}
  if(a[1]=="test"){var r=new System.Random(4);int failed=0,most=0;string worst="";for(int i=0;i<1200;i++){Func<string[],string> any=l=>l[r.Next(l.Length)];
    var d=GunDesign.Parse(string.Format(CultureInfo.InvariantCulture,"era:{0} cal:{1} bar:{2} muz:{3} cool:{4} feed:{5} drum:{6} nx:{7} ny:{8} gx:{9} gy:{10} mount:{11} ring:{12} crew:{13} drive:{14} belt:{15},{16}",r.Next(5),7+55*r.NextDouble(),15+95*r.NextDouble(),any(GunDesign.Muzzles),any(GunDesign.Coolings),any(GunDesign.Feeds),r.Next(240),1+r.Next(6),1+r.Next(4),r.NextDouble()*.6,r.NextDouble()*.6,any(GunDesign.Mounts),r.NextDouble()*2,r.Next(2)==0?"in":"out",any(GunDesign.Drives),any(GunDesign.Rounds),any(GunDesign.Rounds)));
    foreach(string on in GunDesign.Mounts)if((d.Why(on)==null)!=(d.Stuck(on)==null)&&failed++<10)Console.WriteLine("FAILED why: "+d);
    var m=GunBuilder.Build(d);string e=Check(d,m);if(e!=null&&failed++<10)Console.WriteLine("FAILED "+e+": "+d);int t=m.mesh.triangles.Count/3/d.Guns;if(t>most){most=t;worst=d.ToString();}}
   Console.WriteLine("1200 designs, "+failed+" failed, at most "+most+" triangles a gun: "+worst);return failed==0?0:1;}
  var all=new List<string>();foreach(string text in a.Skip(1)){var d=GunDesign.Parse(text);foreach(string on in GunDesign.Mounts)if(d.Why(on)!=null)Console.WriteLine("  "+on+": "+d.Why(on));var w=System.Diagnostics.Stopwatch.StartNew();var m=GunBuilder.Build(d);long ms=w.ElapsedMilliseconds;GunFigures f=d.Figures();PartMesh q=m.mesh;
   Console.WriteLine(d+"\n  "+N(d.Length)+" m long, "+N(d.Wide)+" wide, "+q.triangles.Count/3+" triangles, "+ms+" ms; rate "+N(f.rate)+", hot "+N(f.hot)+", ready "+N(f.ready)+", spread "+N(f.spread)+", kg "+N(f.kg)+", cost "+N(f.cost)+", hits "+N(f.hits)+(d.Turns?", turn "+N(f.turn)+", rounds "+f.rounds+", needs "+N(d.Need(d.mount)):"")+(Check(d,m)==null?"":"  FAILED "+Check(d,m)));
   all.Add("{\"text\":\""+d+"\",\"v\":"+L(q.vertices.Select(P))+",\"n\":"+L(q.normals.Select(P))+",\"uv\":"+L(q.uv.Select(v=>"["+N(v.x)+","+N(v.y)+"]"))+",\"t\":"+L(Enumerable.Range(0,q.triangles.Count/3).Select(i=>"["+q.triangles[3*i]+","+q.triangles[3*i+1]+","+q.triangles[3*i+2]+"]"))+"}");}
  File.WriteAllText(a[0],"["+string.Join(",\n",all.ToArray())+"]");return 0;}}
