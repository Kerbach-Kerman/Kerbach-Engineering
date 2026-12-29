// Draws the gun mount window outside KSP with the mod's real guns, and presses its buttons: see preview.sh. The stand-ins for KSP are ../../shapes/tests/window/Stub.cs and the few below.
using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Reflection;using System.Text.RegularExpressions;using UnityEngine;
public class AvailablePart{public string name="",title,tags;public float cost;public Part partPrefab;public ConfigNode partConfig;}
public class Variant{public string Name="shield";} public class Variants{public Variant SelectedVariant=new Variant();}
public static class Click{public static string On;public static bool Hit(string t){return On!=null&&UnityEngine.GUI.enabled&&t==On;}}
namespace KerbachEngineering{
public class KerbachGunMount{public string family="tank",shells="",boxes="",pictures="";public float caliber;public int picture=-1,pictureRows=8;}
public static class GunRack{public static List<GunInfo> guns=new List<GunInfo>();public static KerbachGunMount On(Part p){return new KerbachGunMount();}public static List<GunInfo> Guns(string f){return guns;}
 public static void Look(Part p,string l){}public static Part Exchange(Part p,GunInfo g,out string m){m="";p.partInfo.name=g.name;return p;}}
static class GunPreview{
 const BindingFlags F=BindingFlags.NonPublic|BindingFlags.Static;static int failed;
 static object Get(string n){return typeof(GunWindow).GetField(n,F).GetValue(null);}static void Set(string n,object v){typeof(GunWindow).GetField(n,F).SetValue(null,v);}
 static int Seen(){return ((List<GunInfo>)typeof(GunWindow).GetMethod("Shown",F).Invoke(null,null)).Count;}
 static void Check(bool good,string what){if(!good){failed++;Console.Error.WriteLine("FAILED: "+what);}}
 static void Press(string text){var o=Console.Out;Console.SetOut(TextWriter.Null);Click.On=text;GunWindow.Draw();Click.On=null;GunWindow.Update();Console.SetOut(o);}
 // MORE=1 adds a made-up howitzer and anti-aircraft gun, to see the row of types
 static int Main(string[] a){Console.OutputEncoding=new System.Text.UTF8Encoding(false);
  foreach(string file in Directory.GetFiles(a[0],"*.cfg")){string t=File.ReadAllText(file);if(!t.Contains("KerbachGunMount")||t.Contains("empty = "))continue;
   Func<string,string> v=k=>Regex.Match(t,@"(?m)^\s*"+k+@"\s*=[ \t]*(.*?)\s*$").Groups[1].Value;Func<string,float> n=k=>{float x;float.TryParse(v(k),NumberStyles.Float,CultureInfo.InvariantCulture,out x);return x;};
   GunRack.guns.Add(Make(v("name").Replace('_','.'),v("title"),v("tags"),n("caliber"),n("roundsPerMinute"),n("minPitch"),n("maxPitch"),n("mass"),n("cost"),v("shells"),v("pictures"),(int)n("picture")));}
  int real=GunRack.guns.Count;Check(real>10,"only "+real+" guns read");
  bool more=Environment.GetEnvironmentVariable("MORE")!=null;
  if(more){GunRack.guns.Add(Make("x1","Test Howitzer","ke_ww2early ke_us ke_gun ke_artillery",105,4,-5,60,2,2000,"HE","",-1));GunRack.guns.Add(Make("x2","Test Anti-Aircraft Gun","ke_ww2early ke_de ke_gun ke_antiair",37,160,-5,85,1,1500,"HE","",-1));}
  GunRack.guns=GunRack.guns.OrderBy(g=>g.caliber).ToList();
  var part=new Part{craftID=1,partInfo=new AvailablePart{name="kerbachTank.f34"},variants=new Variants()};EditorLogic.fetch.ship.parts.Add(part);GunWindow.Open(part);
  if(a[1]=="test"){Console.SetOut(TextWriter.Null);int all=GunRack.guns.Count;Check(Seen()==all,"not all guns at first");
   int sum=0;foreach(Choice e in Catalog.Eras){Press(e.title);Check(Seen()>0,"no gun in "+e.title);sum+=Seen();}Check(sum==all,"the eras hold "+sum+" of "+all+" guns");
   Press(" Also show guns from earlier eras");Check(Seen()==all,"Postwar with earlier eras lacks guns");Press(" Also show guns from earlier eras");
   Press("All eras");foreach(Choice c in Catalog.Countries){bool some=GunRack.guns.Any(g=>g.country.Contains(c.title));Press(c.title);Check(((string)Get("country")==c.title)==some,c.title+": the button should "+(some?"":"not ")+"work");Press("All");Check(Seen()==all,"All countries");}
   Press("USSR");int ussr=Seen();Press("Early WWII");int both=Seen();Check(both>0&&both<ussr,"era and country together");
   Set("small",true);var seen=new HashSet<string>();for(int i=0;i<both;i++){Press(">");seen.Add(part.partInfo.name);}Check(seen.Count==both&&seen.All(x=>GunRack.guns.Find(g=>g.name==x).country.Contains("USSR")),"the arrows leave the choices");Set("small",false);
   Press("Show all");Check(Seen()==all&&(int)Get("era")==-1&&(string)Get("country")=="","Show all");
   if(more){Press("Artillery (1)");Check(Seen()==1,"Artillery");Press("Tank guns ("+real+")");Check(Seen()==real,"Tank guns");}
   Console.Error.WriteLine(failed==0?"Gun window: all checks passed":failed+" checks failed");return failed==0?0:1;}
  foreach(string b in a.Skip(2))Press(b);Set("small",a[1]=="small");
  GunWindow.Draw();WindowStyle.Skin.Write();return failed;}
 static GunInfo Make(string name,string title,string tags,float cal,float rate,float low,float high,float t,float cost,string shells,string pics,int pic){var e=Catalog.Sort(name,tags);
  return new GunInfo{name=name,title=title,entry=e,era=Catalog.Eras[e.era].title,country=string.Join(", ",e.countries.Select(c=>Catalog.Countries[c].title)),caliber=cal,rate=rate,low=low,high=high,tonnes=t,cost=cost,shells=shells,pictures=pics,picture=pic,pictureRows=8};}
}}
