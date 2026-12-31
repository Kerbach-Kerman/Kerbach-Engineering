// Writes designed engines as .json for design_preview.py: mono dump.exe OUT.json "choices" ["choices" ...]. Choices as EngineDesign writes them ("per=7 banks=1"); what is left out keeps its usual value.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using KerbachEngineering.Design;using KerbachEngineering.Shapes;using UnityEngine;
static class DesignDump{
 static string N(float f){return f.ToString("0.#####",CultureInfo.InvariantCulture);}
 static string L(IEnumerable<string> l){return "["+string.Join(",",l.ToArray())+"]";}
 static string P(Vector3 v){return "["+N(v.x)+","+N(v.y)+","+N(v.z)+"]";}
 // FIT="width height squareness" (2 = oval, 5 = boxy): the outline of the part at the main joint; FITTAIL: at the tail of an engine with its propeller in the middle
 static Radii Box(string name){string t=Environment.GetEnvironmentVariable(name);if(string.IsNullOrEmpty(t))return null;var f=t.Split(' ').Select(x=>float.Parse(x,CultureInfo.InvariantCulture)).ToArray();var c=new List<Vector2>();
  for(int i=0;i<720;i++){double a=Math.PI*i/360,s=Math.Cos(a),u=Math.Sin(a);c.Add(new Vector2((float)(f[0]/2*Math.Sign(s)*Math.Pow(Math.Abs(s),2/f[2])),(float)(f[1]/2*Math.Sign(u)*Math.Pow(Math.Abs(u),2/f[2]))));}return Radii.Of(c);}
 static int Main(string[] a){var all=new List<string>();
  foreach(string text in a.Skip(1)){var d=EngineDesign.Parse(text);var w=System.Diagnostics.Stopwatch.StartNew();EngineModel m=EngineBuilder.Build(d,Box("FIT"),Box("FITTAIL"));long ms=w.ElapsedMilliseconds;EngineFigures f=d.Figures();
   Console.WriteLine(d.Name+": "+N(f.horsepower)+" hp, "+N(f.thrust)+" kN, "+N(f.tonnes)+" t, "+N(f.cost)+" funds, "+N(f.hitPoints)+" hit points, best "+N(f.best)+" km, top "+N(f.top)+" km, "+N(m.length)+" m long, "+N(2*m.radius)+" m wide, "+m.meshes.Values.Sum(x=>x.triangles.Count/3)+" triangles ("+string.Join(" ",m.meshes.Select(x=>x.Key+" "+x.Value.triangles.Count/3).ToArray())+"), "+ms+" ms");
   all.Add("{\"text\":\""+d+"\",\"name\":\""+d.Name+"\",\"meshes\":{"+string.Join(",",m.meshes.Select(x=>{Vector3 at=x.Key.StartsWith("Hub")||x.Key.StartsWith("Bl")||x.Key.StartsWith("Spin")?(x.Key.EndsWith("2")?m.hub2:m.hub):Vector3.zero;return "\""+x.Key+"\":{\"v\":"+L(x.Value.vertices.Select(v=>P(v+at)))+",\"n\":"+L(x.Value.normals.Select(P))+",\"uv\":"+L(x.Value.uv.Select(v=>"["+N(v.x)+","+N(v.y)+"]"))+",\"t\":"+L(Enumerable.Range(0,x.Value.triangles.Count/3).Select(i=>"["+x.Value.triangles[3*i]+","+x.Value.triangles[3*i+1]+","+x.Value.triangles[3*i+2]+"]"))+"}";}).ToArray())+"}}");}
  File.WriteAllText(a[0],"["+string.Join(",\n",all.ToArray())+"]");return 0;}}
