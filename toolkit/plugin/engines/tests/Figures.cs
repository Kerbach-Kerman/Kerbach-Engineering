// Prints what designs come to, one line each with tabs between: see figures.py.
using System;using System.Globalization;using System.Linq;using KerbachEngineering.Design;
static class FiguresTable{
 static void Row(string name,string part,string text){var d=EngineDesign.Parse(text);var f=d.Figures();var n=new[]{f.horsepower,f.thrust,f.bare*1000,f.tonnes*1000,f.cost,f.hitPoints,f.full,f.best,f.top,f.fuel*3600/.4536f/f.horsepower,d.Litres,f.most,f.least};
  Console.WriteLine(name+"\t"+part+"\t"+string.Join("\t",n.Select(x=>x.ToString("0.####",CultureInfo.InvariantCulture)).ToArray()));}
 static void Main(string[] a){foreach(var p in EnginePreset.All)Row(p.name,p.part,p.design);foreach(string s in a){int i=s.IndexOf('=');Row(s.Substring(0,i),"-",s.Substring(i+1));}}}
