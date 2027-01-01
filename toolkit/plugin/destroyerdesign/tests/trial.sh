#!/bin/sh
# trial.sh: torpedoes and bombs on the twelve, as the window's damage test works them out (needs Mono).
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); trap 'rm -r "$T"' EXIT
sed 's/public static class Mathf {/& public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;} /' "$P/../drawing_overlays/unity_stub.cs" > "$T/stub.cs"
mcs -codepage:utf8 -optimize+ -nowarn:0660,0661,0659 -out:"$T/t.exe" "$T/stub.cs" "$H/TrialTests.cs" "$H"/../Destroyer[DPBT]*.cs "$H/../Antisub.cs" "$P/shippart/Flooding.cs" "$P/shippart/Fire.cs" "$P/water/ShipFigures.cs" "$P"/shipdesign/ShipD[ea]*.cs "$P/shipdesign/ShipKit.cs" "$P/shipdesign/HullForm.cs" "$P/designer/MeshKit.cs"; mono "$T/t.exe" < /dev/null
