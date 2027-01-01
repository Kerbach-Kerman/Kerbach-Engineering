#!/bin/sh
# ships.sh OUT.json "DESIGN" ...: builds designed ships without KSP for ship_preview.py; DESIGN: a ready-made ship's name, or "lwl:250 bwl:30".   ships.sh - test: checks shapes, triangles and how they float.
# Needs Mono, for the test node too. A stand-in takes Unity's place.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -r "$T"' EXIT
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;}/' "$H/../../../drawing_overlays/unity_stub.cs" > "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659 -out:"$T/s.exe" "$T/stub.cs" "$H/ShipDump.cs" "$H"/../Ship[DBK]*.cs "$H/../HullForm.cs" "$H/../../designer/MeshKit.cs"
[ "$2" = test ] && { node "$H/reference.js" > "$T/ref.txt"; set -- - test "$T/ref.txt"; }
mono "$T/s.exe" "$@" < /dev/null
