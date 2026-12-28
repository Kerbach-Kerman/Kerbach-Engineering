// Stand-ins for the parts of Unity and KSP that the fuselage's Shape window uses, so preview.sh can draw the window and its handles outside the game.
// The window calls a member that is missing here: add it to the class KerbachProceduralFuselage near the end.
using System;using System.Collections.Generic;using System.Linq;using UnityEngine;using KerbachEngineering;using KerbachEngineering.Shapes;using Event=UnityEngine.Event;using GUI=UnityEngine.GUI;using Screen=UnityEngine.Screen;
namespace UnityEngine{
public enum EventType{Layout,Repaint,MouseDown,MouseDrag,MouseUp} public enum FocusType{Passive}
public class Event{public static Event current=new Event();public EventType type=EventType.Repaint;public Vector2 mousePosition;public int button,clickCount=1;public EventType GetTypeForControl(int c){return type;}public void Use(){}}
public class GUIContent{public static GUIContent none=new GUIContent("");public string text,tooltip;public GUIContent(string t,string h=""){text=t;tooltip=h;}}
public class GUIStyleState{public Texture2D background;public Color textColor;} public enum TextAnchor{UpperLeft,MiddleLeft,MiddleCenter} public enum TextClipping{Overflow,Clip}
public class RectOffset{public int left,right,top,bottom;public RectOffset(){}public RectOffset(int l,int r,int t,int b){left=l;right=r;top=t;bottom=b;}}
// stands in for the computer's fonts: FONT, a .ttf of about the width of Bahnschrift
public static class Debug{public static void Log(object o){}public static void LogError(object o){Console.Error.WriteLine(o);}public static void LogWarning(object o){}}
public class Font{public string name;public string path;public bool dynamic=true;public HideFlags hideFlags;public static string[] GetOSInstalledFontNames(){return new[]{"Bahnschrift"};}public static Font CreateDynamicFontFromOSFont(string n,int s){return new Font{path=Environment.GetEnvironmentVariable("FONT")??"/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"};}} public class Object{public static T Instantiate<T>(T t){return t;}public static void Destroy(object o){}}
public class GUIStyle{public Font font;public int fontSize;public TextAnchor alignment;public RectOffset padding=new RectOffset(),border=new RectOffset(),margin=new RectOffset();public bool richText,wordWrap;public TextClipping clipping;public float fixedWidth;
public GUIStyleState normal=new GUIStyleState(),hover=new GUIStyleState(),active=new GUIStyleState(),focused=new GUIStyleState(),onNormal=new GUIStyleState(),onHover=new GUIStyleState(),onActive=new GUIStyleState(),onFocused=new GUIStyleState();
public Vector2 CalcSize(GUIContent c){return new Vector2(99,9);}public GUIStyle(){}public GUIStyle(GUIStyle s){foreach(var f in typeof(GUIStyle).GetFields())f.SetValue(this,f.GetValue(s));}}
public class GUISettings{public Color cursorColor,selectionColor;}
public class GUISkin{public HideFlags hideFlags;public Font font;public GUISettings settings=new GUISettings();public GUIStyle button,window,label,box,toggle,textField,horizontalSlider,horizontalSliderThumb,verticalScrollbar,verticalScrollbarThumb,verticalScrollbarUpButton,verticalScrollbarDownButton,scrollView;
// each style for draw.py: name, font, size, anchor, padding, border, fixed width, then the usual and the switched-on picture with their text colors
public void Write(){var all=new Dictionary<string,GUIStyle>{{"button",button},{"window",window},{"label",label},{"box",box},{"toggle",toggle},{"field",textField},{"slider",horizontalSlider},{"thumb",horizontalSliderThumb},{"picture",WindowStyle.Picture},{"row",WindowStyle.Row}};
foreach(var p in all){var s=p.Value;Console.WriteLine(string.Join("\t",new object[]{"style",p.Key,s.font.path,s.fontSize,(int)s.alignment,Four(s.padding),Four(s.border),s.fixedWidth,Look(s.normal),Look(s.onNormal)}));}}
static string Four(RectOffset r){return r.left+","+r.right+","+r.top+","+r.bottom;}static string Look(GUIStyleState s){return s.textColor.r+","+s.textColor.g+","+s.textColor.b+(s.background==null?"":","+s.background.Text());}}
public class Transform{public Vector3 position,right=Vector3.right,up=Vector3.up,forward=Vector3.forward;
public Vector3 TransformDirection(Vector3 v){return right*v.x+up*v.y+forward*v.z;}public Vector3 TransformVector(Vector3 v){return TransformDirection(v);}public Vector3 TransformPoint(Vector3 v){return position+TransformDirection(v);}}
public class Camera{public Transform transform=new Transform();public float f=1600;
public Vector3 WorldToScreenPoint(Vector3 w){Vector3 d=w-transform.position;float z=Vector3.Dot(d,transform.forward);return new Vector3(Screen.width/2+f*Vector3.Dot(d,transform.right)/z,Screen.height/2+f*Vector3.Dot(d,transform.up)/z,z);}
public Ray ScreenPointToRay(Vector3 p){return new Ray(transform.position,transform.forward+transform.right*(p.x-Screen.width/2)/f+transform.up*(p.y-Screen.height/2)/f);}}
public enum HideFlags{HideAndDontSave} public class Shader{public static Shader Find(string s){return null;}} public class Material{public HideFlags hideFlags;public Material(Shader s){}public void SetInt(string a,int b){}public void SetPass(int i){}}
public static class GL{public const int TRIANGLES=4;static Color c;static List<string> v=new List<string>();public static void PushMatrix(){}public static void PopMatrix(){}public static void LoadPixelMatrix(){}public static void Begin(int i){v.Clear();}public static void Color(Color k){c=k;}
public static void Vertex3(float x,float y,float z){v.Add(x.ToString("R"));v.Add((Screen.height-y).ToString("R"));if(v.Count==6){Console.WriteLine(string.Join("\t",new[]{"tri",v[0],v[1],v[2],v[3],"0",c.r+","+c.g+","+c.b+","+c.a,"0",v[4]+" "+v[5]}));v.Clear();}}public static void End(){}}
public enum KeyCode{LeftShift,RightShift}
public static class Input{public static Vector3 mousePosition;public static bool down,shift;public static bool GetMouseButton(int i){return i==0&&down;}public static bool GetKey(KeyCode k){return shift;}}
public static class GUIUtility{public static int keyboardControl;public static int hotControl;public static int GetControlID(FocusType f){return 7;}public static void RotateAroundPivot(float a,Vector2 p){GUI.angle=a;}}
public enum TextureFormat{RGBA32} public enum FilterMode{Point} public enum TextureWrapMode{Clamp}
public class Texture2D:Object{public static Texture2D whiteTexture=new Texture2D(1,1);public string file;int w,h;Color32[] all;public HideFlags hideFlags;public FilterMode filterMode;public TextureWrapMode wrapMode;public Texture2D(int a,int b){}public Texture2D(int a,int b,TextureFormat f,bool m){w=a;h=b;}public void SetPixels32(Color32[] c){all=c;}
public string Text(){return w+","+h+","+string.Join("",all.Select(c=>c.r.ToString("x2")+c.g.ToString("x2")+c.b.ToString("x2")+c.a.ToString("x2")));}public void SetPixel(int a,int b,Color c){}public void Apply(){}}
public static class Time{public static int frameCount=1;public static float realtimeSinceStartup=5;} public static class Screen{public static int width=int.Parse(Environment.GetEnvironmentVariable("WIDE")??"2560"),height=int.Parse(Environment.GetEnvironmentVariable("HIGH")??"1500");}
public static class GUI{public static bool enabled=true;public static GUISkin skin=new GUISkin();public static string tooltip="";public static Color color=Color.white,contentColor=Color.white;public static float angle;static Matrix4x4 m;public static Matrix4x4 matrix{get{return m;}set{angle=0;}}
static Vector2 off;static void O(string k,Rect r,string t,Color c,float v=0){Console.WriteLine(string.Join("\t",new[]{k,(r.x+off.x).ToString("R"),(r.y+off.y).ToString("R"),r.width.ToString("R"),r.height.ToString("R"),angle.ToString("R"),c.r+","+c.g+","+c.b+","+c.a,v.ToString("R"),t}));}
public static bool Button(Rect r,string t){O("button",r,t,contentColor);return false;}public static bool Button(Rect r,GUIContent t){return Button(r,t.text);}public static bool Button(Rect r,GUIContent t,GUIStyle s){O("picture",r,t.text,contentColor);return false;}
public static void Label(Rect r,string t){O("label",r,t,contentColor);}public static void Label(Rect r,GUIContent t){Label(r,t.text);}
public static void Box(Rect r,GUIContent t){O("box",r,t.text,color);}
public static bool Toggle(Rect r,bool b,GUIContent t){O("toggle",r,t.text,contentColor,b?1:0);return b;}public static bool Toggle(Rect r,bool b,string t){return Toggle(r,b,new GUIContent(t));}public static bool Toggle(Rect r,bool b,GUIContent t,GUIStyle s){return Toggle(r,b,t.text,s);}public static bool Toggle(Rect r,bool b,string t,GUIStyle s){O("tab",r,t,contentColor,b?1:0);return b;}
public static float HorizontalSlider(Rect r,float v,float a,float b){O("slider",r,"",color,(v-a)/(b-a));return v;}
public static string TextField(Rect r,string t,int n){O("field",r,t,color);return t;}
public static void DrawTextureWithTexCoords(Rect r,Texture2D t,Rect u){O("part",r,t.file+"|"+u.x+"|"+u.y+"|"+u.width,color);}public static void DrawTexture(Rect r,Texture2D t){O(t.file!=null?"image":"rect",r,t.file??"",color);}
public static Vector2 BeginScrollView(Rect a,Vector2 s,Rect b){off=a.position;return s;}public static void EndScrollView(){off=Vector2.zero;}
public delegate void WindowFunction(int id);public static Rect Window(int i,Rect r,WindowFunction f,string t){O("window",r,t,color);Vector2 was=Event.current.mousePosition;Event.current.mousePosition=was-r.position;f(i);Event.current.mousePosition=was;return r;}public static void DragWindow(){}}}
public enum ControlTypes{ALLBUTCAMERAS=3,EDITOR_UNDO_REDO=1} public enum ConstructionMode{Place,Move} namespace UnityEngine.EventSystems{public class EventSystem{public static EventSystem current;public bool IsPointerOverGameObject(){return false;}}} public static class InputLockManager{public static void SetControlLock(ControlTypes c,string s){}public static void RemoveControlLock(string s){}}
public class GameDatabase{public static GameDatabase Instance=new GameDatabase();public Texture2D GetTexture(string s,bool b){return new Texture2D(1,1){file=KSPUtil.ApplicationRootPath+"GameData/"+s+".png"};}}
public static class HighLogic{public static GUISkin Skin=new GUISkin();} public static class KSPUtil{public static string ApplicationRootPath=Environment.GetEnvironmentVariable("MODROOT")??"/tmp/";}
public class ConfigNode{public static ConfigNode Load(string s){return null;}public ConfigNode[] GetNodes(string s){return new ConfigNode[0];}public ConfigNode AddNode(string s){return this;}public void AddValue(string a,object b){}public string GetValue(string s){return "";}public void SetValue(string a,string b,bool c){}public bool HasValue(string s){return false;}public void Save(string f){}}
public class Mods{public object m;public T GetModule<T>(){return (T)m;}}
public class Part{public Transform transform=new Transform();public Part parent;public uint craftID;public Mods Modules=new Mods();public List<Part> symmetryCounterparts=new List<Part>();public void SetHighlight(bool a,bool b){}}
public class Ship{public List<Part> parts=new List<Part>();} public class EditorLogic{public static Part SelectedPart;public UnityEngine.Camera editorCamera=new UnityEngine.Camera();public ConstructionMode EditorConstructionMode;public static EditorLogic fetch=new EditorLogic();public Ship ship=new Ship();}
namespace KerbachEngineering{public class KerbachBayDoors{public bool atEnd=Environment.GetEnvironmentVariable("BAY")=="end";public float split=.6f,opensTop=110;public float place,width=.26f,rear=.06f,front=.06f,opens=95,seconds=1.8f;public int kind=Environment.GetEnvironmentVariable("BAY")=="end"?2:0,rows=2;public bool IsMoving,IsOpen;public void SetSeconds(float s){seconds=s;}public void Toggle(){}}
public class Fuel{public string name,title,hint;public static readonly Fuel[] All={new Fuel{name="a",title="Gasoline"},new Fuel{name="b",title="Oxidizer"},new Fuel{name="c",title="Monoprop"}};}
public class KerbachProceduralFuselage{public KerbachBayDoors Bay=Environment.GetEnvironmentVariable("BAY")!=null?new KerbachBayDoors():null;public float Around=5;public bool hollow=true,openRear=true,openFront=false,tank=true;public bool rearJoined=true,frontJoined=false;public bool IsOpen(bool f){return !f;}public void OpenEnd(bool f,bool o){}public float wall=.12f,TankVolume=12.345f;public float Share(string n){return n=="a"?.8f:0;}public void SetShare(string n,float v){}public string FillForEngines(){return "";}public const int MaxCuts=8;public const float MaxOffset=10;public Part part=new Part();public float length=15;public bool smooth;public SectionSize s;
public List<Vector2[]> Side{get{s.length=length;s.smooth=smooth;return s.Build().side;}} public string WeightText{get{return "5.126 t";}} public int StationCount{get{return s.stations.Count;}}
public Station GetStation(int i){return s.stations[i].Clone();}public void SetStation(int i,Station t){s.stations[i]=t.Clone();}public void Edited(bool b=true){}public int AddCut(int i){return -1;}public void RemoveCut(int i){} public bool IsShown{get{return true;}} public string AutoMatch(){return "";} public void Stretch(float to,bool front){float was=length;length=to;part.transform.position+=part.transform.up*((front?1:-1)*(to-was)/2);}public string Match(bool b){return "";}}}
class P{static void Main(string[] a){var f=new KerbachProceduralFuselage();f.part.Modules.m=f;f.part.craftID=1;f.smooth=true;
f.s=SectionSize.Simple(15,new Station{width=10,height=10,outline=Outline.Parse("0,-1,0 1,-1,0.4 1,1,1 0,1,0")},new Station{width=.5f,height=8,rake=25,up=1.5f,outline=Outline.Parse("0,-1,0 0.45,-1,0 0,1,0")});
f.s.stations.Insert(1,new Station{at=.6f,width=8,height=9.5f,rake=10,outline=Outline.Parse("0,-1,0 1,-1,0.1 0.7,0.2,0.6 0,1,0")});
EditorLogic.fetch.ship.parts.Add(f.part);var g=new KerbachProceduralFuselage();g.part.Modules.m=g;g.part.craftID=2;g.s=f.s;EditorLogic.fetch.ship.parts.Add(g.part);
ProfileEditor.OpenAny();var F=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;Action<string,object> set=(n,v)=>typeof(ProfileEditor).GetField(n,F).SetValue(null,v);Func<string,object> get=n=>typeof(ProfileEditor).GetField(n,F).GetValue(null);
typeof(ProfileEditor).GetMethod("Show",F).Invoke(null,new object[]{int.Parse(a[0])});int shelf=int.Parse(Environment.GetEnvironmentVariable("SHELF")??"0");set("shelf",shelf);set("inside",shelf==2);set("doors",shelf==3);set("small",a[1]=="small");if(a.Length==4){set("selected",int.Parse(a[2]));set("only",a[3]=="only");}
var cam=EditorLogic.fetch.editorCamera;var t=cam.transform;Vector3 look=new Vector3(-.75f,-.35f,1).normalized;
// the part lies along world x-like axis: forward = +x, belly = down
f.part.transform.up=Vector3.right;f.part.transform.forward=Vector3.down;f.part.transform.right=Vector3.Cross(f.part.transform.up,f.part.transform.forward);
t.forward=look;t.right=Vector3.Cross(Vector3.up,look).normalized;t.up=Vector3.Cross(look,t.right);t.position=-look*32;
Action<EventType> ev=k=>{Event.current.type=k;Event.current.button=0;ProfileEditor.Draw();};
Action<Vector2> mouse=m=>{Event.current.mousePosition=m;Input.mousePosition=new Vector3(m.x,Screen.height-m.y,0);};
const int Id=0x4B455348;Resize.Set(Id,float.Parse(Environment.GetEnvironmentVariable("SIZE")??"1",System.Globalization.CultureInfo.InvariantCulture));
if(a.Length==3&&a[2]=="corner"){ // drags the window's corner, and says how large the window is then and how far the corner is from the pointer
 var say=Console.Out;foreach(var by in new[]{new Vector2(200,150),new Vector2(-150,-160),new Vector2(-2000,-2000),new Vector2(9000,9000)}){Console.SetOut(System.IO.TextWriter.Null);Resize.Set(Id,1);mouse(new Vector2(5,5));ev(EventType.Layout);
  Func<Vector2> end=()=>{var w=(Rect)get("window");return (w.position+w.size*Resize.Of(Id,w))*Scaled.Whole;};
  Vector2 from=end()-new Vector2(7,7);mouse(from);ev(EventType.MouseDown);for(int i=1;i<=5;i++){mouse(from+by*i/5);ev(EventType.MouseDrag);}Vector2 off=end()-new Vector2(7,7)-(from+by);bool over=Resize.Over(Id,(Rect)get("window"));ev(EventType.MouseUp);
  Console.SetOut(say);var r=(Rect)get("window");Console.WriteLine("corner by "+by+": size "+Resize.Of(Id,r)+", "+r.width+" x "+r.height+" units, corner off pointer by "+off+", busy "+over+", let go "+(GUIUtility.hotControl==0));}
 // wherever a window was left, however large and on whatever screen, all of it must be on the screen
 int bad=0,tried=0;foreach(var scr in new[]{new Vector2(5120,2160),new Vector2(1920,1080),new Vector2(1280,720),new Vector2(1024,768),new Vector2(800,600)})foreach(float z in new[]{.5f,1,1.4f,3})foreach(bool little in new[]{true,false})
 foreach(float x in new[]{-900f,0,300,5000})foreach(float y in new[]{-900f,0,120,5000}){Screen.width=(int)scr.x;Screen.height=(int)scr.y;Resize.Set(Id,z);set("small",little);set("window",new Rect(x,y,700,690));
  Console.SetOut(System.IO.TextWriter.Null);mouse(new Vector2(5,5));ev(EventType.Layout);Console.SetOut(say);var w=(Rect)get("window");float f1=Scaled.Whole,s1=f1*Resize.Of(Id,w);tried++;
  if(w.x*f1<-1||w.y*f1<-1||w.x*f1+w.width*s1>scr.x+1||w.y*f1+w.height*s1>scr.y+1){bad++;Console.WriteLine("off the screen: "+scr+" size "+z+" at "+x+","+y+" -> "+w);}}
 Console.WriteLine(tried+" places tried, "+bad+" off the screen");
 return;}
if(a.Length==3){ // drags every handle and says how far it ends up from the pointer
 var real=Console.Out;var ht=typeof(ProfileEditor).GetNestedType("Handle",F);Func<object,string,object> G=(h,n)=>ht.GetField(n).GetValue(h);
 int nn=0;var kinds=new List<string>();Console.SetOut(System.IO.TextWriter.Null);mouse(new Vector2(5,5));ev(EventType.Layout);foreach(object h in (System.Collections.IEnumerable)get("shown"))nn++;
 var s0=f.s;float len0=f.length;
 for(int q=0;q<nn;q++){f.s=new SectionSize();f.s.stations=s0.stations.Select(z=>z.Clone()).ToList();f.length=len0;f.part.transform.position=Vector3.zero;typeof(ProfileEditor).GetMethod("Show",F).Invoke(null,new object[]{int.Parse(a[0])});Input.down=false;mouse(new Vector2(5,5));ev(EventType.Layout);
  object h=((System.Collections.IList)get("shown"))[q];string w=G(h,"what").ToString();float fac=Scaled.Factor;Vector2 at=(Vector2)G(h,"at")*fac;Vector2[] ring=(Vector2[])G(h,"ring");
  if(w=="Corner"){if(!(bool)G(h,"faces"))continue;}if(w=="Ring"){bool[] near=(bool[])G(h,"near");int k=Array.IndexOf(near,true);if(k<0)continue;at=ring[k]*fac;}
  mouse(at);ev(EventType.Layout);object hv=get("hover");string got=hv==null?"nothing":G(hv,"what").ToString()+G(hv,"station");
  ev(EventType.MouseDown);Input.down=true;Vector3 wo=(Vector3)G(h,"origin"),wy=(Vector3)G(h,"way");Vector3 p=cam.WorldToScreenPoint(wo+wy*1.0f);Vector3 p0=cam.WorldToScreenPoint(wo);Vector2 mv=new Vector2(p.x-p0.x,-(p.y-p0.y));
  int st=(int)get("station");var c0=((Station)get("current")).Clone();
  if(w=="Corner"){mv=new Vector2(37,-22);}mouse(at+mv);ev(EventType.Layout);ev(EventType.Layout);var c1=(Station)get("current");object pl=get("pulled");string lab=pl==null?"-":(string)typeof(ProfileEditor).GetMethod("Label",F).Invoke(null,new[]{pl});
  Vector2 best=new Vector2(9999,0);foreach(object z in (System.Collections.IEnumerable)get("shown"))if(G(z,"what").ToString()==w&&w!="Ring"){Vector2 dd=(Vector2)G(z,"at")*fac-(at+mv);if(dd.magnitude<best.magnitude)best=dd;}
  real.WriteLine(w+G(h,"station")+" hovered="+got+" now station "+st+" "+lab+" | "+(w.StartsWith("Corner")?c0.outline.points[(int)G(h,"corner")]+">"+c1.outline.points[(int)G(h,"corner")]:"")+" w "+c0.width+">"+c1.width+" h "+c0.height+">"+c1.height+" at "+c0.at+">"+c1.at+" len "+f.length+" | handle off pointer by "+best.magnitude.ToString("0.0")+" px of "+mv.magnitude.ToString("0"));}
 return;}
var tw=Console.Out;Console.SetOut(System.IO.TextWriter.Null);mouse(new Vector2(5,5));ev(EventType.Layout);Console.SetOut(tw);GUI.skin=WindowStyle.Skin;WindowStyle.Skin.Write();ev(EventType.Repaint);}}
namespace KerbachEngineering{internal static class PartsList{public static void Beside(int id,ref UnityEngine.Rect window,ref UnityEngine.Vector2 put){}}}
