// The self-filling ammo box outside KSP: the sums of ../AmmoMix.cs, and its window with pretended guns. See ammo.sh.
using System;using System.Collections.Generic;using System.Linq;using UnityEngine;
public static class Click{public static string On;public static float To=float.NaN;public static int Slider=-1,Count;public static bool Hit(string t){if(On==null||!UnityEngine.GUI.enabled||t!=On)return false;On=null;return true;}
 public static float Move(float v){return Count++==Slider&&UnityEngine.GUI.enabled?To:v;}}
namespace KerbachEngineering{
public class KerbachAmmoBox{public const float Least=10,Most=500,Step=10;public float load;public string mix;public Part part;public void Take(float a,string b){}}
static class AmmoStore{public static List<AmmoNeed> Needs(IEnumerable<Part> p){return null;}}
static class AmmoTests{
 static int failed;static float load=300;static string mix="";static List<AmmoNeed> guns;
 static void Check(bool good,string what){if(!good){failed++;Console.Error.WriteLine("FAILED: "+what);}}
 static AmmoNeed N(string name,string title,float kg,float rate,float all,double own,params string[] g){return new AmmoNeed{name=name,title=title,kg=kg,rate=rate,all=all,own=own,guns=g.ToList()};}
 static bool Near(float a,float b){return Mathf.Abs(a-b)<.002f;}
 static string Text(float[] s){return string.Join(" ",s.Select(v=>v.ToString("0.000")).ToArray());}
 static void Quiet(Action a){var o=Console.Out;Console.SetOut(System.IO.TextWriter.Null);try{a();}finally{Console.SetOut(o);}}
 static void Step(){Quiet(()=>{Click.Count=0;AmmoWindow.Draw();});UnityEngine.Time.realtimeSinceStartup+=1;AmmoWindow.Update();}
 static void Press(string b){Click.On=b;Step();if(Click.On!=null)Check(false,"no button "+b);Click.On=null;}
 static void Slide(int which,float to){Click.Slider=which;Click.To=to;Step();Click.Slider=-1;}
 static int Main(string[] a){Console.OutputEncoding=new System.Text.UTF8Encoding(false);
  // as on the craft of 2026-12-30: a ball turret with rounds of its own and .50 waist guns; and a third gun with a drum
  var ball=N("Kerbach210Ammo","21 mm Ammo",.25f,42.1f,42.1f,410,"2 x 2, 21 mm ball turret");var fifty=N("50CalAmmo",".50 Cal Ammo",.12f,26.6f,26.6f,0,"AN/M2 .50 Browning","AN/M2 .50 Browning");var drum=N("303BritishAmmo",".303 Ammo",.024f,0,10,0,"7.7 mm");
  guns=new List<AmmoNeed>{ball,fifty,drum};
  AmmoWindow.there=()=>true;AmmoWindow.attached=()=>true;AmmoWindow.load=()=>load;AmmoWindow.mix=()=>mix;AmmoWindow.needs=()=>guns.ToList();AmmoWindow.take=(k,m)=>{load=k;mix=m;};AmmoWindow.Open(null);
  if(a[0]!="test"){if(a[0]=="own"){Press("My own mix");Slide(2,40);Slide(3,10);}if(a[0]=="own")Press(" Hold");AmmoWindow.Draw();WindowStyle.Skin.Write();return failed;}
  // the usual shares: equal time, whole box, drums get none
  var r=AmmoMix.Rounds(guns,"",300);Check(Mathf.Abs(r[0]/42.1f-r[1]/26.6f)<.1f&&r[2]==0,"equal time "+r[0]+" "+r[1]+" "+r[2]);Check(r[0]*.25f+r[1]*.12f<=300.01f&&r[0]*.25f+r[1]*.12f>299.5f,"full box");
  Check(AmmoMix.Rounds(new List<AmmoNeed>{ball},"",300)[0]==1200,"a turret alone fills the box");Check(AmmoMix.Rounds(new List<AmmoNeed>{drum},"",300)[0]==0,"a drum alone fills nothing");Check(AmmoMix.Rounds(new List<AmmoNeed>(),"",300).Length==0,"no guns");
  // the window
  Press("My own mix");Check(mix!=""&&Near(AmmoMix.Shares(guns,mix)[2],0),"own mix starts from the usual one: "+mix);
  Slide(1,50);var s=AmmoMix.Shares(guns,mix);Check(Near(s[0],.5f)&&Near(s.Sum(),1)&&Near(s[1],.5f),"half: "+Text(s));
  Slide(3,20);s=AmmoMix.Shares(guns,mix);Check(Near(s[2],.2f)&&Near(s[0],.4f)&&Near(s[1],.4f),"the others make room: "+Text(s));Check(AmmoMix.Rounds(guns,mix,300)[2]==2500,"2500 rounds of .303");
  Press(" Hold");Slide(2,10);s=AmmoMix.Shares(guns,mix);Check(Near(s[0],.4f)&&Near(s[1],.1f)&&Near(s[2],.5f),"held: "+Text(s));Slide(1,90);Check(Near(AmmoMix.Shares(guns,mix)[0],.4f),"a held one can't be moved");Slide(2,100);s=AmmoMix.Shares(guns,mix);Check(Near(s[1],.6f)&&Near(s[2],0)&&Near(s[0],.4f),"no more than there is room: "+Text(s));Slide(2,20);s=AmmoMix.Shares(guns,mix);Check(Near(s[2],.4f),"from nothing again: "+Text(s));
  string keep=mix;guns.Remove(fifty);s=AmmoMix.Shares(guns,mix);Check(Near(s.Sum(),1)&&mix==keep,"a gun taken off");guns.Insert(1,fifty);Check(Near(AmmoMix.Shares(guns,mix)[1],.2f),"and put back keeps its share");
  var big=N("120mmTankAmmo","120 mm Ammo",30,.1f,.1f,0,"120 mm");guns.Add(big);s=AmmoMix.Shares(guns,mix);Check(s[3]>0&&Near(s.Sum(),1),"a new gun gets some: "+Text(s));Check(AmmoMix.Rounds(new List<AmmoNeed>{big},AmmoMix.Start(new List<AmmoNeed>{big}),10)[0]==1,"one shell at least");guns.Remove(big);
  Slide(0,480);Check(load==480,"the room");Press("All guns fire equally long");Check(mix=="","back to the usual shares");Slide(1,30);Check(mix!=""&&Near(AmmoMix.Shares(guns,mix)[0],.3f),"a slider alone starts a mix");
  foreach(string bad in new[]{"x","x:","::::"," : ","50CalAmmo:NaN","50CalAmmo:-3"})Check(!AmmoMix.Shares(guns,bad).Any(v=>float.IsNaN(v)||v<0),"bad text "+bad);
  var rnd=new System.Random(5);for(int i=0;i<3000;i++){var g=Enumerable.Range(0,rnd.Next(1,6)).Select(k=>N("a"+k,"",.01f+(float)rnd.NextDouble()*9,rnd.Next(3)==0?0:(float)rnd.NextDouble()*50+.02f,60,0,"")).ToList();string m="";for(int k=0;k<4;k++)m=AmmoMix.Set(g,m==""?AmmoMix.Start(g):m,g.Where(q=>rnd.Next(4)==0).Select(q=>q.name).ToList(),"a"+rnd.Next(g.Count),(float)rnd.NextDouble()*1.2f-.1f);
   s=AmmoMix.Shares(g,m);float kg=AmmoMix.Rounds(g,m,300).Select((q,j)=>q*g[j].kg).Sum();Check(Mathf.Abs(s.Sum()-1)<.002f&&s.All(v=>v>=0)&&kg<=300.2f,"random "+Text(s)+" "+kg+" "+m);if(failed>9)break;}
  Console.Error.WriteLine(failed==0?"Ammo box: all checks passed":failed+" checks failed");return failed==0?0:1;}
}}
