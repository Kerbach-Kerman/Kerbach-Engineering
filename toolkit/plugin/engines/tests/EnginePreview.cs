// Draws the engine window outside KSP with the mod's real engines, and presses its buttons: see preview.sh. The stand-ins for KSP are ../../shapes/tests/window/Stub.cs and the few below.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text.RegularExpressions;using UnityEngine;
public class AvailablePart{public string name="",title,tags;public float cost;public Part partPrefab;public ConfigNode partConfig;}
public class Variants{}
public static class Click{public static string On;public static bool Hit(string t){return On!=null&&UnityEngine.GUI.enabled&&t==On;}}
namespace KerbachEngineering{
// the designer window has its own test: DesignerPreview.cs
public class KerbachDesignedEngine{public string shown="",design="";}
public static class EngineDesigner{public class W{public bool open;public Rect Place;public void Close(){}public void Draw(){}}public static W Window=new W();public static KerbachDesignedEngine On(Part p){return null;}public static void Open(Part p){}public static string Start(Part p,string d){return null;}public static void Update(){}}
public class KerbachEngineMount{public string family="propeller";}
public static class EngineRack{public static List<PartChoice> engines=new List<PartChoice>();public static KerbachEngineMount On(Part p){return new KerbachEngineMount();}public static List<PartChoice> Engines(string f){return EngineWindow.Sorted(engines);}public static bool Single{get;set;}
 public static List<PartLook> Looks(Part p){return p.partInfo.name==""?new List<PartLook>():new[]{"Stubby","Bare","Stretcher","Sloucher"}.Select(l=>new PartLook{name=l,title=l}).ToList();}public static string Look(Part p){return "Stubby";}public static void SetLook(Part p,string l){}
 public static Part Exchange(Part p,PartChoice g,out string m){m="";p.partInfo.name=g.name;return p;}}
static class EnginePreview{
 static int failed;static PartChooser W{get{return EngineWindow.Chooser;}}static int Seen(){return W.Shown().Count;}
 static void Check(bool good,string what){if(!good){failed++;Console.Error.WriteLine("FAILED: "+what);}}
 static void Press(string text){var o=Console.Out;Console.SetOut(TextWriter.Null);Click.On=text;EngineWindow.Draw();Click.On=null;EngineWindow.Update();Console.SetOut(o);}
 static void Read(string folder,string family){EngineRack.engines.Clear();
  foreach(string file in Directory.GetFiles(folder,"*.cfg")){string t=File.ReadAllText(file);int at=t.IndexOf("name = KerbachEngineMount");if(at<0||t.Contains("empty = true")||t.Contains("designed = true")||!t.Contains("family = "+family))continue;string own=t.Substring(at);
   Func<string,string,string> v=(s,k)=>Regex.Match(s,@"(?m)^\s*"+k+@"[ \t]*=[ \t]*(.*?)\s*$").Groups[1].Value;Func<string,string,float> n=(s,k)=>{float x;float.TryParse(v(s,k),NumberStyles.Float,CultureInfo.InvariantCulture,out x);return x;};
   float thrust=Regex.Matches(t,@"(?m)^\s*maxThrust\s*=\s*([\d.]+)").Cast<Match>().Max(m=>float.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture));
   EngineRack.engines.Add(EngineWindow.Describe(v(t,"name").Replace('_','.'),v(t,"title"),v(t,"tags"),v(own,"layout"),(int)n(own,"cylinders"),v(own,"cooling"),n(own,"power"),thrust,n(t,"mass"),n(t,"cost"),(int)n(own,"picture")));}}
 static int Main(string[] a){Console.OutputEncoding=new System.Text.UTF8Encoding(false);bool jet=Environment.GetEnvironmentVariable("JET")!=null;
  Read(a[0],jet?"jet":"propeller");var part=new Part{craftID=1,partInfo=new AvailablePart{name=a[1]=="empty"?"":jet?"kerbach.j33":"kerbach.r2800"}};EditorLogic.fetch.ship.parts.Add(part);EngineWindow.Open(part);
  if(a[1]=="test"){Console.SetOut(TextWriter.Null);int all=EngineRack.engines.Count;Check(all==35&&Seen()==all,"35 propeller engines, "+Seen()+" of "+all+" shown");
   foreach(PartChoice e in EngineRack.engines){Check(e.entry.era>=0&&e.entry.countries.Count>0,e.name+" has no era or country");Check(e.kinds[0]>=0&&(e.kinds[1]>=0||e.name=="kerbach.nk12"),e.name+" is in no row");Check(!e.figures.StartsWith("0 ")&&e.strength>100,e.name+": "+e.figures);}
   Check(EngineRack.engines.Select(e=>e.picture).Distinct().Count()==all,"two engines share a picture");
   int sum=0;foreach(Choice e in Catalog.Eras){Press(e.title);Check(Seen()>0,"no engine in "+e.title);sum+=Seen();}Check(sum==all,"the eras hold "+sum);Press("All eras");
   sum=0;foreach(string l in new[]{"Rotary","Inline","V","H","Radial","Turboprop"}){Press(l);Check(Seen()>0,"no "+l);sum+=Seen();}Check(sum==all,"the types hold "+sum);
   Press("Radial");Press("18");int two=Seen();Check(two==4,"18-cylinder radials: "+two);Press("Britain");Check(Seen()==1,"British ones: "+Seen());
   W.typed="r-";Check(Seen()==0,"search and buttons together");Press("Show all");Check(Seen()==all&&W.typed=="","Show all");
   W.typed="r-2";Check(Seen()>0&&W.Shown().All(e=>e.title.Contains("R-2")),"search: "+Seen());W.typed="";
   Press("USSR");int ussr=Seen();W.small=true;var seen=new HashSet<string>();for(int i=0;i<ussr;i++){Press(">");seen.Add(part.partInfo.name);}Check(seen.Count==ussr,"the arrows leave the choices");W.small=false;Press("Show all");
   Read(a[0],"jet");EngineWindow.Open(part);Check(Seen()==12,"11 jets and a rocket: "+Seen());foreach(string l in new[]{"Centrifugal","Axial","Rocket"}){Press(l);Check(Seen()>0,"no "+l);}
   Read(a[0],"propeller");EngineWindow.Open(part);Check(Seen()>0,"an empty list after changing mounts");
   Console.Error.WriteLine(failed==0?"Engine window: all checks passed":failed+" checks failed");return failed==0?0:1;}
  foreach(string b in a.Skip(2))Press(b);W.typed=Environment.GetEnvironmentVariable("SEARCH")??"";W.small=a[1]=="small";
  EngineWindow.Draw();WindowStyle.Skin.Write();return failed;}
}}
