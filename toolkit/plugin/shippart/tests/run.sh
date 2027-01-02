#!/bin/sh
# run.sh REPO: sails, floods and sinks the eleven ready-made ships without KSP (needs Mono; about three minutes). CASES="sail sink figures wake anchor" and SHIPS="Essex;Yorktown" choose. TRACE=Essex HITS=3 shows one sinking step by step.
set -e; P=$1/toolkit/plugin; H=$(cd "$(dirname "$0")" && pwd); T=${KEEP:-$(mktemp -d)}; mkdir -p "$T"; [ -n "$KEEP" ] || trap 'rm -r "$T"' EXIT
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;} public static float Log10(float a){return (float)Math.Log10(a);} public static float MoveTowards(float a,float b,float d){return Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d;}/' "$1/toolkit/drawing_overlays/unity_stub.cs" > "$T/stub.cs"
echo "namespace UnityEngine { public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; } } }" >> "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659,0414 -out:"$T/s.exe" "$T/stub.cs" "$H/SeaTests.cs" "$H/../ShipAfloat.cs" "$H/../ShipBody.cs" "$H/../Flooding.cs" "$H/../Drive.cs" "$H/../Fire.cs" "$H/../Stow.cs" "$H/../Lashing.cs" "$H/../Wake.cs" "$H/../Anchor.cs" "$P"/shipdesign/Ship[DBK]*.cs "$P/shipdesign/HullForm.cs" "$P/shipdesign/ShipPlan.cs" "$P/designer/MeshKit.cs" "$P/water/WaterFigures.cs" "$P/water/ShipFigures.cs" "$P/water/WaterHull.cs"
[ -z "$TRACE" ] || { mono "$T/s.exe" trace "$TRACE" ${HITS:-2} ${EVERY:-20}; exit; }
n=0; for c in ${CASES:-figures wake anchor sail sink}; do
 if [ $c = figures ] || [ $c = wake ] || [ $c = anchor ]; then mono "$T/s.exe" $c || touch "$T/bad"; continue; fi
 echo "${SHIPS:-Casablanca;Independence;Ark Royal;Yorktown;Illustrious;Shōkaku;Essex;Lexington;Shinano;Midway;Forrestal}" | tr ';' '\n' > "$T/list"
 while read -r s; do n=$((n+1)); { timeout 1500 mono "$T/s.exe" $c "$s" > "$T/$n.log" 2>&1 < /dev/null || touch "$T/bad"; } & [ $((n%4)) != 0 ] || wait; done < "$T/list"; wait
 done; i=1; while [ $i -le $n ]; do cat "$T/$i.log"; i=$((i+1)); done; [ ! -e "$T/bad" ]
