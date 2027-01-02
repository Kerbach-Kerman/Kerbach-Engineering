#!/bin/sh
# stand_in.sh FOLDER: puts stand-ins for the two Unity files there that the window previews need, for a computer without KSP. Then give FOLDER as MANAGED:
# stand_in.sh /tmp/u && ../../tankdesign/tests/window.sh /tmp/u - test ""
set -e; H=$(cd "$(dirname "$0")" && pwd); mkdir -p "$1"; T=$(mktemp -d); trap 'rm -r "$T"' EXIT
sed -e 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;} public static float Log10(float a){return (float)Math.Log10(a);} public static float Ceil(float a){return (float)Math.Ceiling(a);}/' \
 -e 's/^public struct Vector2 {/& public static Vector2 Min(Vector2 a,Vector2 b){return new Vector2(Math.Min(a.x,b.x),Math.Min(a.y,b.y));} public static Vector2 Max(Vector2 a,Vector2 b){return new Vector2(Math.Max(a.x,b.x),Math.Max(a.y,b.y));} public string ToString(string f){return "("+x.ToString(f)+", "+y.ToString(f)+")";}/' \
 -e 's/^public struct Vector3 {/& public float this[int i]{get{return i==0?x:i==1?y:z;} set{if(i==0)x=value;else if(i==1)y=value;else z=value;}} public static float Angle(Vector3 a,Vector3 b){double d=Math.Sqrt((double)a.sqrMagnitude*b.sqrMagnitude);return d<1e-15?0:(float)(Math.Acos(Math.Max(-1,Math.Min(1,Dot(a,b)\/d)))*180\/Math.PI);} public string ToString(string f){return "("+x.ToString(f)+", "+y.ToString(f)+", "+z.ToString(f)+")";}/' "$H/../../../drawing_overlays/unity_stub.cs" > "$T/stub.cs"; echo "class Nothing{}" > "$T/none.cs"
mcs -codepage:utf8 -optimize+ -target:library -nowarn:0660,0661,0659 -out:"$1/UnityEngine.CoreModule.dll" "$T/stub.cs" "$H/stand_in.cs"
mcs -target:library -out:"$1/UnityEngine.SharedInternalsModule.dll" "$T/none.cs"
