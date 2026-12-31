// Draws the tank designer window outside KSP and presses its buttons: see window.sh. The stand-ins for KSP are ../../shapes/tests/window/Stub.cs.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using KerbachEngineering.Design;using UnityEngine;
public static class Click{public static string On;public static bool Hit(string t){if(On==null||!UnityEngine.GUI.enabled||t!=On&&!t.StartsWith(On+"\n"))return false;On=null;return true;}}
namespace KerbachEngineering{
static class TankWindowPreview{
 static int failed;static string design;static readonly List<string> past=new List<string>();static readonly Dictionary<string,string> saved=new Dictionary<string,string>();
 static void Check(bool good,string what){if(!good&&failed++<20)Console.Error.WriteLine("FAILED: "+what);}
 static readonly DesignerWindow W=new DesignerWindow(0x4B455441,"x"){family=TankFamily.One,now=()=>design,take=t=>{past.Add(design);design=t;return null;},stuck=(k,v)=>null,locked=p=>null,
  undo=()=>{design=past.Last();past.RemoveAt(past.Count-1);},presets=()=>saved.Keys.ToList(),save=(n,d)=>saved[n]=d,delete=n=>saved.Remove(n)};
 static string Seen(){var o=Console.Out;var t=new StringWriter();Console.SetOut(t);W.Draw();W.Draw();Console.SetOut(o);return t.ToString();}
 static void Press(string text){var o=Console.Out;Console.SetOut(TextWriter.Null);Click.On=text;W.Draw();Console.SetOut(o);if(Click.On!=null)Check(false,"no button "+text);Click.On=null;W.Update();}
 static string G(string k){return TankFamily.One.Get(design,k);}
 static int Main(string[] a){CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;Console.OutputEncoding=new System.Text.UTF8Encoding(false);var named=TankPreset.All.FirstOrDefault(p=>p.name==a[1]);design=TankDesign.Parse(named!=null?named.design:a[1]).ToString();W.Open();if(a[0]!="")W.tab=a[0];
  if(a[0]!="test"){Seen();foreach(string b in a.Skip(2)){if(b.Contains("="))design=TankFamily.One.Set(design,b.Split('=')[0],b.Split('=')[1]);else Press(b);}var o=Console.Out;Console.SetOut(TextWriter.Null);W.Draw();Console.SetOut(o);W.Draw();WindowStyle.Skin.Write();return failed;}
  // the presets have no faults, and their names are found again
  foreach(var p in TankPreset.All){design=p.design;Check(TankFamily.One.Name(design)==p.name,"name of "+p.name);Check(TankFamily.One.Troubles(design).Count==0,p.name+" has faults: "+string.Join(", ",TankFamily.One.Troubles(design).Select(t=>t.title).ToArray()));}
  // a plate and a shell are looked at without changing the design
  design=TankPreset.All[1].design;string was=design;Press("Armor");Press("Lower sides");Check(design==was&&G("face")=="hd","plate chosen");Check(Seen().Contains("Lower sides"),"its slider");design=TankFamily.One.Set(design,"hd","60");Check(G("hd")=="60","its thickness");
  Press("Ammo");int kinds=Enumerable.Range(0,4).Count(i=>G("a"+i+"n")!="0");Press("Add");Check(Enumerable.Range(0,4).Count(i=>G("a"+i+"n")!="0")==kinds+1&&G("slot")=="2","a third shell: slot "+G("slot"));Press("HEAT");Check(G("a2k")=="heat","its kind");design=TankFamily.One.Set(design,"a2n","0");Check(G("slot")=="0","back to the first shell");
  // hull and turret are made separately
  design=TankPreset.All[1].design;design=TankFamily.One.Set(design,"armt","cast");Check(G("armk")=="welded"&&G("armt")=="cast","own construction");
  // a gun that doesn't fit is refused with the reason; faults can be cured from their list
  Press("Gun");design=TankPreset.All[0].design;Seen();was=design;Press("152 mm");Check(design==was&&Seen().Contains("needs a ring"),"152 mm refused");design=TankPreset.All[1].design;design=TankFamily.One.Set(design,"cal","122");Check(TankFamily.One.Troubles(design).Count>0,"122 mm in a T-34 is a fault");
  int n=TankFamily.One.Troubles(design).Count;for(int i=0;i<12&&n>0;i++){Press("<color=#ff9955>"+n+(n==1?" fault":" faults")+", show</color>");var first=TankFamily.One.Troubles(design)[0];Check(first.cures.Count>0,"no cure for "+first.title);if(first.cures.Count==0)break;Press(first.cures[0][0]);n=TankFamily.One.Troubles(design).Count;W.Draw();if(n>0)Press("<color=#ff9955>Back to the tab</color>");}Check(n==0,"cured: "+n+" left in "+design);
  {var clock=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<40;i++){string x=TankFamily.One.Set(design,"len",i%2==0?"6":"6.1");TankFamily.One.Tabs(x);}long tabs_=clock.ElapsedMilliseconds;clock=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<40;i++)TankFamily.One.Draw(design);Console.Error.WriteLine("ms for the tabs "+tabs_/40f+", the drawing "+clock.ElapsedMilliseconds/40f);clock=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<10;i++)Seen();Console.Error.WriteLine("ms for the window twice "+clock.ElapsedMilliseconds/10f);}
  var rnd=new System.Random(3);int count=0;string[] tabs={"real","hull","arm","mnt","gun","ammo","crew","eng","trk"};
  foreach(string t in tabs)for(int i=0;i<12;i++){design=TankPreset.All[rnd.Next(5)].design;for(int j=0;j<7;j++){var rows=TankFamily.One.Tabs(design).SelectMany(x=>x.rows).Where(r=>r.key!=null&&r.key!="preset").ToList();var row=rows[rnd.Next(rows.Count)];if(row.options!=null)design=TankFamily.One.Set(design,row.key,row.options[rnd.Next(row.options.Count)].value);else design=TankFamily.One.Set(design,row.key,(row.least+rnd.NextDouble()*(row.most-row.least)).ToString("0.##",CultureInfo.InvariantCulture));}
   Check(TankDesign.Parse(design).ToString()==design,"saved text");W.tab=t;string seen=Seen();Check(!seen.Contains("NaN")&&!seen.Contains("Infinity"),"figures of "+design);var s=TankFamily.One.Draw(design);foreach(var v in new[]{s.side,s.front})foreach(var p in v.pieces)foreach(var o in p.outlines)foreach(var x in o)Check(!float.IsNaN(x.x+x.y)&&Mathf.Abs(x.x)<3000&&Mathf.Abs(x.y)<3000,"drawing "+p.tab+" of "+design);
   foreach(Dial f in TankFamily.One.Figures(design))Check(f.value>=0&&f.value<1e6,f.title+" "+f.value+" in "+design);count++;}
  Console.Error.WriteLine(failed==0?"Tank designer window: all checks passed, "+count+" designs drawn":failed+" checks failed");return failed==0?0:1;}
}}
