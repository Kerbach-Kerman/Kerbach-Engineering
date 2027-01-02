#!/bin/sh
# ships.sh OUT.json "DESIGN" ...: builds designed destroyers without KSP for ../../shipdesign/tests/ship_preview.py; DESIGN: a ready-made ship's name, also with changes ("Fletcher sty:jp").   ships.sh - test: checks shapes, places and how they float. Needs Mono.
set -e; H=$(cd "$(dirname "$0")" && pwd); T=$(mktemp -d); trap 'rm -r "$T"' EXIT; S="$H/../../shipdesign"
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;}/' "$H/../../../drawing_overlays/unity_stub.cs" > "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659 -out:"$T/s.exe" "$T/stub.cs" "$H/ShipDump.cs" "$H"/../DestroyerDesign.cs "$H"/../DestroyerPlan.cs "$H"/../DestroyerBuilder.cs "$H"/../Antisub.cs "$H/../../water/ShipFigures.cs" "$S/ShipDesign.cs" "$S/ShipDamage.cs" "$S/ShipKit.cs" "$S/HullForm.cs" "$S/../designer/MeshKit.cs"
if [ "$2" = test ]; then for i in 0 1 2 3; do mono "$T/s.exe" - test $i 4 < /dev/null > "$T/$i.txt" || touch "$T/bad" & done; wait; cat "$T"/[0-3].txt; [ ! -e "$T/bad" ]; else mono "$T/s.exe" "$@" < /dev/null; fi
