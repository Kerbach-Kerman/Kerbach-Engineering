// Draws the designer window outside KSP and presses its buttons: see designer.sh. The stand-ins for KSP are ../../shapes/tests/window/Stub.cs and the few below.
using System;using System.Collections.Generic;using System.IO;using System.Linq;using KerbachEngineering.Design;using UnityEngine;
public static class Click{public static string On;public static bool Hit(string t){if(On==null||!UnityEngine.GUI.enabled||t!=On&&!t.StartsWith(On+"\n"))return false;On=null;return true;}}
namespace KerbachEngineering{
static class DesignerPreview{
 static int failed;static string design;static readonly List<string> past=new List<string>();static HashSet<string> shut=new HashSet<string>();static readonly Dictionary<string,string> saved=new Dictionary<string,string>();
 static void Check(bool good,string what){if(!good){failed++;Console.Error.WriteLine("FAILED: "+what);}}
 static readonly DesignerWindow W=new DesignerWindow(0x4B454447,"x"){family=EngineFamily.One,now=()=>design,take=t=>{past.Add(design);design=t;return null;},stuck=(k,v)=>null,locked=p=>shut.Contains(p)?"Not available yet":null,
  undo=()=>{design=past.Last();past.RemoveAt(past.Count-1);},readyMade=()=>{},presets=()=>saved.Keys.ToList(),save=(n,d)=>saved[n]=d,delete=n=>saved.Remove(n)};
 static void Press(string text){var o=Console.Out;Console.SetOut(TextWriter.Null);Click.On=text;W.Draw();if(Click.On!=null){Console.SetOut(o);Console.Error.WriteLine("FAILED: no button "+text);failed++;}Click.On=null;W.Update();Console.SetOut(o);}
 static float Volume(PartMesh m){float v=0;for(int i=0;i<m.triangles.Count;i+=3)v+=Vector3.Dot(m.vertices[m.triangles[i]],Vector3.Cross(m.vertices[m.triangles[i+1]],m.vertices[m.triangles[i+2]]));return v;}
 static string G(string k){return EngineFamily.One.Get(design,k);}
 // ends that take the shape of the part next to them: the skin must meet a random oval outline to the millimetre, and nothing may become infinite
 static void Fitted(EngineDesign d,System.Random rnd){
  var to=new KerbachEngineering.Shapes.Radii[2];for(int n=0;n<2;n++){to[n]=new KerbachEngineering.Shapes.Radii();double w=.3+rnd.NextDouble(),h=.3+rnd.NextDouble();for(int i=0;i<96;i++){double a=Math.PI*i/48;to[n].r[i]=(float)(w*h/Math.Sqrt(Math.Pow(h*Math.Cos(a),2)+Math.Pow(w*Math.Sin(a),2)));}}
  var m=EngineBuilder.Build(d,to[0],to[1]);foreach(var x in m.meshes)foreach(var p in x.Value.vertices.Concat(x.Value.normals))if(float.IsNaN(p.x+p.y+p.z)||p.magnitude>50){Check(false,"fitted "+x.Key+" of "+d);break;}
  Action<PartMesh,float,KerbachEngineering.Shapes.Radii,string>ends=(mesh,y,want,name)=>{int hits=0;foreach(var p in mesh.vertices)if(Mathf.Abs(p.y-y)<2e-4f&&Mathf.Abs(new Vector2(p.x,p.z).magnitude-want.At(Mathf.Atan2(p.z,p.x)))<1e-3f)hits++;Check(hits>=40,name+" fits, "+hits+" points: "+d);};
  if(d.HasRing){ends(m.meshes["Skin"],0,to[0],"ring ahead");ends(m.meshes["Skin"],m.bottom.y,to[1],"ring behind");return;}
  if(d.cover==2&&EngineBuilder.Fits(d))ends(m.meshes["Skin"],0,to[0],"cowling");if(d.at=="mid")ends(m.meshes["Skin"],m.bottom.y,to[1],"tail");}
 // the paint lies on the skin in metres, whatever the design: area of skin on which the picture is stretched by more than a third or squeezed to less than half, as a share of all
 static float worst;
 static void RealSize(EngineModel m,string of){
  foreach(var x in m.meshes)Check(x.Value.paint==null,"painted faces left in "+x.Key+" of "+of);
  PartMesh k=m.meshes["Skin"];float all=0,far=0;Check(k.uv.All(q=>!float.IsNaN(q.x+q.y)&&q.magnitude<40),"paint of "+of);
  for(int i=0;i<k.triangles.Count;i+=3){int a=k.triangles[i],b=k.triangles[i+1],c=k.triangles[i+2];Vector3 p=k.vertices[b]-k.vertices[a],q=k.vertices[c]-k.vertices[a],n=Vector3.Cross(p,q);float area=n.magnitude/2;if(area<1e-7f)continue;all+=area;
   // the picture's metres for each metre of skin, at least and at most
   Vector3 e=p/p.magnitude,f=Vector3.Cross(n/n.magnitude,e);float px=p.magnitude,qx=Vector3.Dot(q,e),qy=Vector3.Dot(q,f);Vector2 u=k.uv[b]-k.uv[a],w=k.uv[c]-k.uv[a],g=u/px,h=(w-g*qx)/qy;
   float E=(g.sqrMagnitude+h.sqrMagnitude)/2,D=Mathf.Abs(g.x*h.y-g.y*h.x),r=Mathf.Sqrt(Mathf.Max(0,E*E-D*D)),most=Mathf.Sqrt(E+r),least=D/Mathf.Max(1e-6f,most);if(least<.75f||most>2)far+=area;}
  float share=all>0?far/all:0;worst=Mathf.Max(worst,share);Check(share<.25f,"paint stretched on "+(100*share).ToString("0")+" % of "+of);}
 static int Main(string[] a){Console.OutputEncoding=new System.Text.UTF8Encoding(false);design=EngineDesign.Parse(a[1]).ToString();W.Open();if(a[0]!="")W.tab=a[0];
  foreach(string p in (Environment.GetEnvironmentVariable("SHUT")??"").Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries))shut.Add(p);
  if(a[0]!="test"){foreach(string b in a.Skip(2))Press(b);W.Draw();WindowStyle.Skin.Write();return failed;}
  W.tab="cyl";
  Press("Layout");Press("Early WWII");Check(G("era")=="2","era");Press("Undo");Check(G("era")=="3"&&W.changes==0,"undo");
  Press("Cooling");Press("Liquid");Check(G("liquid")=="1"&&G("cool")=="ring","liquid takes a radiator");Press("Under the chin");Check(G("cool")=="chin","chin");Press("Air");Check(G("cool")=="open","air");
  Press("Propeller");Press("Two, contra-rotating");Press("6");Check(G("blades")=="6"&&G("contra")=="1","propeller");
  Press("Cowling");Press("Bullet");Check(G("shape")!="-1"&&G("mouth")=="0.36","start shape");Press("Red");Check(G("lip")=="3"&&G("shape")=="-1","front color");Press("Spinner");
  Press("Drivetrain");Press("In the middle");Check(G("at")=="mid"&&G("midlook")=="2","middle");Press("Spinner ring");Press("Ahead of the ring");Check(G("inside")=="1","engine ahead");Press("Spinner");Press("Its own color");Press("Orange");Check(G("spincolor")=="4","ring color");Press("Drivetrain");Press("In front");Check(G("at")=="front","in front again");
  design=EngineDesign.Parse("at:mid midlook:1 cover:2").ToString();Press("Spinner ring");Check(G("midlook")=="1","an older look stays");
  // V engines: a radial becomes one and back, with its own cowlings and choices
  design=EngineDesign.Parse("cover:2").ToString();Press("Layout");Press("V");Check(G("layout")=="V"&&G("liquid")=="1"&&G("banks")=="2"&&G("shape")=="0","V: "+design);Press("Upside-down V");Check(G("layout")=="InvV"&&G("shape")=="0","upside down");
  Press("Cowling");Press("Shark");Check(G("shape")=="1"&&G("deep")=="0.6","V shape");Press("Cylinders");Press("Orange");Check(G("tint")=="4","covers");Press("Exhausts, scoops");Press("Fishtails");Check(G("stacks")=="3","V exhausts");
  Press("Layout");Press("Radial");Check(G("layout")=="Radial"&&G("liquid")=="0"&&G("per")=="9"&&G("shape")=="0","back to a radial: "+design);
  // research: three choices in use and one era of cowling can't be had
  design=EngineDesign.Parse("sup:2 blades:5 cover:2").ToString();foreach(string p in new[]{"kerbachOption_supercharger2","kerbachOption_supercharger1","kerbachOption_blades5","kerbachDesign_radial_interwar"})shut.Add(p);System.Threading.Thread.Sleep(10);
  UnityEngine.Time.realtimeSinceStartup+=5;Press("<color=#ff9955>3 choices not researched, show</color>");Press("Swap them all for researched ones");Check(G("sup")=="0"&&G("blades")=="4"&&G("cover")=="0","swapped: "+design);
  Press("Supercharger, turbo");string was=design;Click.On="One stage";Console.SetOut(TextWriter.Null);W.Draw();Click.On=null;W.Update();Check(design==was,"a locked choice can be clicked");
  Press("Save as my preset");Press("Save");Check(saved.Count==1&&saved.Values.First()==design,"preset");
  Check(EngineDesign.Parse("cowl:4 spin:2").cover==1&&EngineDesign.Parse("cowl:4 spin:2").spinround==2,"a design of the first version");
  foreach(var p in EnginePreset.All)Check(EngineFamily.One.Name(p.design)==p.name&&File.Exists(Environment.GetEnvironmentVariable("MODROOT")+"GameData/KerbachEngineering/Parts/"+p.part.Substring(8)+".cfg"),"preset "+p.name);
  foreach(var p in EnginePreset.All){RealSize(EngineBuilder.Build(EngineDesign.Parse(p.design)),p.name);}Console.Error.WriteLine("paint off its size on at most "+(100*worst).ToString("0.0")+" % of a real engine's skin");
  // every design can be drawn, survives being saved, and stays within its bounds
  int n=0;var rnd=new System.Random(5);string[][] v={new[]{"open","flaps","fan","ring","chin","away","sides","flat","pod"},new[]{"front","rear","mid"}};
  for(int i=0;i<1500;i++){string t="layout:"+EngineDesign.Layouts[i%3]+" cool:"+v[0][rnd.Next(9)]+" at:"+v[1][rnd.Next(3)];foreach(var k in new[]{"era 5","per 11","banks 6","sup 3","turbo 3","liquid 2","blades 8","contra 2","spin 2","cover 3","scoop 5","stacks 4","bumps 2","tint 8","lip 7","spincolor 7","nacelle 3","midlook 3","radcore 4"}){var q=k.Split(' ');t+=" "+q[0]+":"+rnd.Next(int.Parse(q[1]));}
   foreach(var k in new[]{"mouth .3 .95","reach .2 1.6","curve .1 1.8","round 1 4","wide 1 1.5","rear .6 1.5","tail 0 2","deep 0 .7","scoopsize .5 2.5","spinwide .8 2.6","spinlong .2 2","spinround 1 3","boost .5 2","chord .6 1.8","radsize .5 2","radwide .5 2","radlong .5 2","radround 2 5","radflap 0 1","radplace 0 1","vee 35 95","gearup 0 .35","square 2 6","naclong .4 2","naclift -1.5 1.5","nacround 1.3 4","midring .45 1.1","midlong .3 3","midrear .4 1.3"}){var q=k.Split(' ');Func<int,float>z=j=>float.Parse(q[j],System.Globalization.CultureInfo.InvariantCulture);double u=rnd.NextDouble();if(u<.2)u=0;if(u>.8)u=1;t+=" "+q[0]+":"+(z(1)+u*(z(2)-z(1))).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);}
   t+=" lit:"+(rnd.NextDouble()*5).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" shaft:"+(rnd.Next(3)*rnd.NextDouble()*2.5).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)+" dia:"+(1+rnd.NextDouble()*6).ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
   var d=EngineDesign.Parse(t);string s=d.ToString();Check(EngineDesign.Parse(s).ToString()==s&&!s.Contains("="),"saved text "+s);var sk=EngineFamily.One.Draw(s);
   foreach(var view in new[]{sk.side,sk.front})foreach(var p in view.pieces)foreach(var l in p.outlines)foreach(var x in l)if(float.IsNaN(x.x)||float.IsNaN(x.y)||x.magnitude>2000){Check(false,"drawing, "+p.tab+" "+x.x+" "+x.y+" of "+s);break;}
   foreach(var l in sk.labels)Check(l.at.x>=sk.side.frame.xMin-5&&l.at.x<=sk.side.frame.xMax+5,"label "+l.text+" off the drawing: "+s);
   // every fifth one: the model itself, its collision shapes (KSP takes 255 faces at most) and the curves for KSP's engine module
   if(i%5==0){if(i%10==0)Fitted(d,rnd);var m=EngineBuilder.Build(d);RealSize(m,s);Check(m.hulls.Count>0&&m.hasTop|m.hasBottom&&m.length>.2f,"model of "+s);
    foreach(var h in m.hulls){Check(h.triangles.Count<=255*3&&h.triangles.Count>0,"collision shape with "+h.triangles.Count/3+" faces: "+s);Check(Volume(h)>0,"collision shape inside out: "+s);}
    foreach(var h in m.meshes.Values.Concat(m.hulls))Check(h.triangles.All(q=>q>=0&&q<h.vertices.Count)&&h.vertices.All(q=>q.magnitude<20),"a mesh of "+s);
    var g=d.Figures();foreach(var c in new[]{EnginePower.Air(g),EnginePower.Speed(g)}){Check(c.Length>1,"curve");for(int j=0;j<c.Length;j++)Check(!c[j].Any(q=>float.IsNaN(q)||float.IsInfinity(q))&&c[j][1]>=0&&(j==0||c[j][0]>c[j-1][0]),"curve of "+s);}
    float isp=g.thrust*1000/(g.fuel*9.80665f);Check(isp>300&&isp<90000,"efficiency "+isp+" of "+s);Check(EnginePower.Intake(g)>0,"intake");}
   foreach(Dial f in EngineFamily.One.Figures(s))Check(f.value>0&&f.value<1e6||f.title.EndsWith("height")&&f.value>=0,f.title+" "+f.value+" in "+s);n++;}
  Console.Error.WriteLine(failed==0?"Designer window: all checks passed, "+n+" designs drawn":failed+" checks failed");return failed==0?0:1;}
}}
