#!/bin/sh
# compile.sh REPO: compiles KerbachWater, the trial and its KSP tests against the empty stand-ins in stubs/, as three plugins that depend on each other like the real ones.
# Finds wrong names and types where KSP's libraries are missing. The stand-ins are written by hand, so the real build can still find more. Never use what comes out.
set -e
H=$(cd "$(dirname "$0")"; pwd); O=$(mktemp -d); W=$1/toolkit/plugin/water; N="-codepage:utf8 -target:library -nowarn:0660,0661,0659,0414,0649,0169"
sed 's/public static class Mathf {/& public static float Log10(float a){return (float)Math.Log10(a);} public static float MoveTowards(float a,float b,float d){return Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d;} public static float DeltaAngle(float a,float b){return 0;}/' "$1/toolkit/drawing_overlays/unity_stub.cs" | sed "s/public struct Bounds {}/public struct Bounds { public Vector3 center, extents; }/; s/public struct Vector3 {/& public static Vector3 Scale(Vector3 a, Vector3 b) { return a; }/" > "$O/stub.cs"
mcs $N -out:"$O/Game.dll" "$O/stub.cs" "$H/stubs/Unity.cs" "$H/stubs/Ksp.cs" "$H/stubs/BDArmory.cs"
mcs $N -r:"$O/Game.dll" -out:"$O/KerbachWater.dll" "$W"/*.cs; echo "ok     KerbachWater.dll"
mcs $N -r:"$O/Game.dll" -r:"$O/KerbachWater.dll" -out:"$O/KerbachShipTest.dll" "$H"/../*.cs; echo "ok     KerbachShipTest.dll"
mcs $N -r:"$O/Game.dll" -out:"$O/KerbachQA.dll" "$H/stubs/Qa.cs" "$1/toolkit/plugin/qa/ShipTests.cs"; echo "ok     ShipTests.cs of KerbachQA.dll"
rm -r "$O"
