// Draws the gun designer window outside KSP and presses its buttons: see window.sh. The stand-ins for KSP are ../../shapes/tests/window/Stub.cs.
using System;using System.Collections.Generic;using System.IO;using System.Linq;using KerbachEngineering.Design;using UnityEngine;
public static class Click{public static string On;public static bool Hit(string t){if(On==null||!UnityEngine.GUI.enabled||t!=On&&!t.StartsWith(On+"\n"))return false;On=null;return true;}}
namespace KerbachEngineering{
static class GunWindowPreview{
 static int failed;static string design;static readonly List<string> past=new List<string>();static readonly HashSet<string> shut=new HashSet<string>();static readonly Dictionary<string,string> saved=new Dictionary<string,string>();
 static void Check(bool good,string what){if(!good&&failed++<20)Console.Error.WriteLine("FAILED: "+what);}
 static string Locked(string p){return shut.Contains(p)?"Not available yet":null;}
 static readonly DesignerWindow W=new DesignerWindow(0x4B454755,"x"){family=GunFamily.One,now=()=>design,take=t=>{past.Add(design);string said;t=GunFamily.One.Allowed(t,Locked,out said);string no=GunFamily.One.Refuse(design,t);if(no!=null){past.RemoveAt(past.Count-1);return no;}design=t;return said;},stuck=(k,v)=>null,locked=Locked,
  undo=()=>{design=past.Last();past.RemoveAt(past.Count-1);},presets=()=>saved.Keys.ToList(),save=(n,d)=>saved[n]=d,delete=n=>saved.Remove(n)};
 static string Seen(){var o=Console.Out;var t=new StringWriter();Console.SetOut(t);W.Draw();Console.SetOut(o);return t.ToString();}
 static void Press(string text){var o=Console.Out;Console.SetOut(TextWriter.Null);Click.On=text;W.Draw();Console.SetOut(o);if(Click.On!=null)Check(false,"no button "+text);Click.On=null;W.Update();}
 static string G(string k){return GunFamily.One.Get(design,k);}
 static int Main(string[] a){Console.OutputEncoding=new System.Text.UTF8Encoding(false);design=GunDesign.Parse(a[1]).ToString();W.Open();if(a[0]!="")W.tab=a[0];
  foreach(string p in (Environment.GetEnvironmentVariable("SHUT")??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))shut.Add(p);
  if(a[0]!="test"){foreach(string b in a.Skip(2))Press(b);W.Draw();WindowStyle.Skin.Write();return failed;}
  W.tab="cal";Press("Early WWII");Check(G("era")=="2","era");Press("Undo");Check(G("era")=="3"&&W.changes==0,"undo");Press("20 mm");Check(G("cal")=="20","20 mm");
  Press("Barrel");Press("Brake");Check(G("muz")=="brake","brake");Press("Cooling");Press("Water jacket");Check(G("cool")=="water","water");
  Press("Belt");int n=G("belt").Split(',').Length;Press("Mine");Check(G("belt").EndsWith("MINE")&&G("belt").Split(',').Length==n+1,"add a round: "+G("belt"));design=GunDesign.Parse(design+" belt:AP,HE").ToString();Press("AP");Check(G("belt")=="HE","take a round out: "+G("belt"));Press("HE");Press("Drum, no box needed");Check(G("feed")=="drum","drum");Press("None");Check(G("trace")=="0","tracers");
  // a refused mount says why, below the buttons, and changes nothing
  design=GunDesign.Parse("cal:57 bar:50 nx:3 gx:.6").ToString();Press("Mount");string was=design;Press("Gun ring");Check(design==was,"refused mount changes nothing");string seen=Seen();Check(seen.Contains("The guns weigh"),"says by how much");Press("Ball mount");Check(Seen().Contains("too wide"),"ball mount says why");Press("Array");Press("Mount");Check(!Seen().Contains("too wide"),"forgets it");
  // turrets: the mount can be chosen, the ring follows the guns, remote control needs a motor
  design=GunDesign.Parse("nx:2 gx:.6").ToString();W.tab="mnt";Press("Dome turret");Check(G("mount")=="dome"&&GunFamily.PartName(GunDesign.Parse(design))=="kerbachDesign_ww2late_turret","dome: "+design);Press("By hand");Check(G("drive")=="hand","by hand");Press("Remote control");Check(G("drive")=="elec"&&G("crew")=="out"&&GunFamily.PartName(GunDesign.Parse(design))=="kerbachDesign_ww2late_remote_turret","remote: "+design);
  Press("Hydraulic");Check(G("drive")=="hyd","hydraulic");design=GunFamily.One.Set(design,"ring","1");Check(float.Parse(G("ring"),System.Globalization.CultureInfo.InvariantCulture)>60,"ring never too small "+G("ring"));was=design;W.tab="cal";design=GunFamily.One.Set(design,"nx","5");Press("102 mm");Check(G("cal")=="12.7","guns too large for the turret are refused: "+design);
  shut.Add("kerbachOption_gunRemote");string why;Check(GunDesign.Parse(GunFamily.One.Allowed(was,Locked,out why)).inside&&why!=null,"locked remote control puts a gunner in");shut.Clear();design=was;W.tab="mnt";Press("Ball turret");Check(G("mount")=="ball","ball");Press("Fixed");Check(G("mount")=="fixed","fixed");
  Press("Real guns");Check(W.tab=="real","tab");foreach(var p in GunPreset.All){Check(GunFamily.One.Name(p.design)==p.name,"preset "+p.name);{var q=GunDesign.Parse(p.design);Check(q.Stuck(q.mount)==null,"preset fits "+p.name);}}
  Press("Save as my preset");Press("Save");Check(saved.Count==1,"preset saved");
  // research
  shut.Add("kerbachOption_gunRoundsMine");string said;Check(GunFamily.One.Allowed("cal:30 belt:MINE",Locked,out said).Contains("belt:HE")&&said!=null,"locked rounds are replaced");shut.Add("kerbachOption_gunBrake");System.Threading.Thread.Sleep(10);UnityEngine.Time.realtimeSinceStartup+=5;
  design=GunDesign.Parse("muz:brake").ToString();Press("<color=#ff9955>1 choice not researched, show</color>");Press("Swap them all for researched ones");Check(G("muz")=="cone","swapped: "+design);
  // every option part and every ammunition exists
  string root=Environment.GetEnvironmentVariable("MODROOT")+"GameData/KerbachEngineering/",parts=File.ReadAllText(root+"Parts/designed_guns.cfg"),ammo=File.ReadAllText(root+"Ammo/designed_ammo.cfg")+File.ReadAllText(root+"Ammo/ammo_types.cfg");
  for(int e=0;e<5;e++)for(int k=0;k<3;k++)Check(parts.Contains("name = "+GunFamily.PartName(e,k)+"\n"),"part of era "+e+" "+k);
  foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(parts,@"design = (.*)"))Check(GunDesign.Parse(m.Groups[1].Value).ToString().Contains(m.Groups[1].Value.Split(' ').Last()),"starting design "+m.Value);
  foreach(string u in GunFamily.One.Used("muz:cone cal:20 cool:heavy belt:AP,API,MINE").Concat(GunFamily.One.Used("muz:brake mount:dome drive:hyd crew:out")).Concat(GunFamily.One.Used("mount:ball drive:elec")))Check(parts.Contains("name = "+u+"\n"),"option part "+u);
  for(float c=7.5f;c<=120;c+=.1f){var d=GunDesign.Parse("cal:"+c.ToString(System.Globalization.CultureInfo.InvariantCulture));var m=System.Text.RegularExpressions.Regex.Match(ammo,"name = "+d.Ammo+@"\s+title = .*\s+density = (\S+)");
   if(d.Ammo=="50CalAmmo"||d.Ammo=="23x152Ammo")continue;Check(m.Success,"ammunition "+d.Ammo);if(m.Success&&d.Ammo.StartsWith("Kerbach"))Check(Mathf.Abs(float.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)*1000-d.RoundWeight)<.002f,"weight of "+d.Ammo+" "+d.RoundWeight);}
  // random designs: the drawing, the rows, BDArmory's figures
  var rnd=new System.Random(3);int count=0;foreach(string t in new[]{"real","cal","bar","cool","belt","arr","mnt"})for(int i=0;i<200;i++){Func<double,double,string>r=(x,y)=>(x+rnd.NextDouble()*(y-x)).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
   design=GunDesign.Parse("era:"+rnd.Next(5)+" cal:"+r(7,124)+" bar:"+r(10,115)+" muz:"+GunDesign.Muzzles[rnd.Next(4)]+" cool:"+GunDesign.Coolings[rnd.Next(5)]+" feed:"+GunDesign.Feeds[rnd.Next(2)]+" drum:"+rnd.Next(300)+" nx:"+rnd.Next(1,7)+" ny:"+rnd.Next(1,5)+" gx:"+r(0,.9)+" gy:"+r(0,.9)+" trace:"+rnd.Next(6)+(t=="mnt"||i%3==0?" mount:"+GunDesign.Mounts[rnd.Next(5)]+" ring:"+r(.5,3)+" drive:"+GunDesign.Drives[rnd.Next(3)]+" crew:"+(rnd.Next(2)==0?"in":"out"):"")+" belt:"+string.Join(",",Enumerable.Range(0,rnd.Next(1,11)).Select(q=>GunDesign.Rounds[rnd.Next(6)]).ToArray())).ToString();
   Check(GunDesign.Parse(design).ToString()==design,"saved text");if(i%40==0){W.tab=t;Seen();}
   var s=GunFamily.One.Draw(design);foreach(var v in new[]{s.side,s.front}){Check(v.frame.width>1&&v.frame.height>1,"frame");foreach(var p in v.pieces)foreach(var o in p.outlines)foreach(var x in o)if(float.IsNaN(x.x+x.y)||x.x<v.frame.xMin-3||x.x>v.frame.xMax+3||x.y<v.frame.yMin-3||x.y>v.frame.yMax+3){Check(false,"outside the drawing, "+v.title+" "+p.tab+" "+x.x+" "+x.y+" of "+v.frame.xMin+" "+v.frame.yMin+" "+v.frame.xMax+" "+v.frame.yMax+": "+design);goto next;}}next:
   foreach(Dial f in GunFamily.One.Figures(design))Check((f.value>0||f.value==0&&f.title=="Overheats")&&f.value<1e6,f.title+" "+f.value+" in "+design);
   var g=GunDesign.Parse(design);float most,loss,shot;g.Heat(out most,out loss,out shot);var fig=g.Figures();// shot by shot, as BDArmory counts it. The two may part by one shot where the heat ends just at the limit
   float wait=60*g.Guns/fig.rate,heat=shot*g.Guns,hot=0;while(heat<=most){hot+=wait;heat+=shot*g.Guns-wait*loss;}float cool=(heat-most/3)/loss;Check(Mathf.Abs(hot-fig.hot)<wait*1.02f+.01f&&Mathf.Abs(cool-fig.ready)<wait*1.02f+.01f,"heat "+hot+" "+fig.hot+" "+cool+" "+fig.ready+" "+design);
   foreach(string k in g.Order)Check(!float.IsNaN(g.Round(k).steel)&&g.Round(k).steel>0&&g.Round(k).damage>0,"round "+k+" of "+design);count++;}
  Console.Error.WriteLine(failed==0?"Gun designer window: all checks passed, "+count+" designs drawn":failed+" checks failed");return failed==0?0:1;}
}}
