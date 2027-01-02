#!/bin/sh
# rules.sh [parts]: real submarines against the rules, and cures that cure (needs Mono, not KSP). "parts" also lists what each boat weighs, piece by piece.
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); trap 'rm -r "$T"' EXIT
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;}/' "$P/../drawing_overlays/unity_stub.cs" > "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659,0414 -out:"$T/r.exe" "$H/SubRules.cs" "$H/../SubDesign.cs" "$H/../SubForm.cs" "$H/../Torpedoes.cs" "$P"/shipdesign/Ship[DBK]*.cs "$P/shipdesign/HullForm.cs" "$P/designer/MeshKit.cs" "$T/stub.cs"; mono "$T/r.exe" "$@" < /dev/null
