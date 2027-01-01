#!/bin/sh
# boats.sh OUT.json "Type VIIC" ...: builds submarines without KSP for ../../shipdesign/tests/ship_preview.py.   boats.sh - test: checks the shapes of real and random boats. Needs Mono.
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); trap 'rm -r "$T"' EXIT
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;}/' "$P/../drawing_overlays/unity_stub.cs" > "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659,0414 -out:"$T/s.exe" "$T/stub.cs" "$H/SubDump.cs" "$H/../SubDesign.cs" "$H/../SubForm.cs" "$H/../SubBuilder.cs" "$H/../Torpedoes.cs" "$P"/shipdesign/Ship[DBK]*.cs "$P/shipdesign/HullForm.cs" "$P/designer/MeshKit.cs"; mono "$T/s.exe" "$@" < /dev/null
