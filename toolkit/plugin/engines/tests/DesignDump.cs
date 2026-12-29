// Writes designed engines as .json for design_preview.py: mono dump.exe OUT.json "choices" ["choices" ...]. Choices as EngineDesign writes them ("per=7 banks=1"); what is left out keeps its usual value.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using KerbachEngineering.Design;using UnityEngine;
static class DesignDump{
 static string N(float f){return f.ToString("0.#####",CultureInfo.InvariantCulture);}
 static string L(IEnumerable<string> l){return "["+string.Join(",",l.ToArray())+"]";}
 static string P(Vector3 v){return "["+N(v.x)+","+N(v.y)+","+N(v.z)+"]";}
 static int Main(string[] a){var all=new List<string>();
  foreach(string text in a.Skip(1)){var d=EngineDesign.Parse(text);var w=System.Diagnostics.Stopwatch.StartNew();EngineModel m=EngineBuilder.Build(d);long ms=w.ElapsedMilliseconds;EngineFigures f=d.Figures();
   Console.WriteLine(d.Name+": "+N(f.horsepower)+" hp, "+N(f.thrust)+" kN, "+N(f.tonnes)+" t, "+N(f.cost)+" funds, "+N(f.hitPoints)+" hit points, best "+N(f.best)+" km, top "+N(f.top)+" km, "+N(m.length)+" m long, "+N(2*m.radius)+" m wide, "+m.meshes.Values.Sum(x=>x.triangles.Count/3)+" triangles ("+string.Join(" ",m.meshes.Select(x=>x.Key+" "+x.Value.triangles.Count/3).ToArray())+"), "+ms+" ms");
   all.Add("{\"text\":\""+d+"\",\"name\":\""+d.Name+"\",\"meshes\":{"+string.Join(",",m.meshes.Select(x=>{Vector3 at=x.Key.StartsWith("Hub")||x.Key.StartsWith("Bl")?(x.Key.EndsWith("2")?m.hub2:m.hub):Vector3.zero;return "\""+x.Key+"\":{\"v\":"+L(x.Value.vertices.Select(v=>P(v+at)))+",\"n\":"+L(x.Value.normals.Select(P))+",\"uv\":"+L(x.Value.uv.Select(v=>"["+N(v.x)+","+N(v.y)+"]"))+",\"t\":"+L(Enumerable.Range(0,x.Value.triangles.Count/3).Select(i=>"["+x.Value.triangles[3*i]+","+x.Value.triangles[3*i+1]+","+x.Value.triangles[3*i+2]+"]"))+"}";}).ToArray())+"}}");}
  File.WriteAllText(a[0],"["+string.Join(",\n",all.ToArray())+"]");return 0;}}
