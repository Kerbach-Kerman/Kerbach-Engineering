#!/bin/sh
# run.sh REPO [OUTDIR]: builds the trial against the mod's own water code and runs all cases side by side, without KSP
set -e
H=$(cd "$(dirname "$0")"; pwd); O=${2:-$(mktemp -d)}; mkdir -p "$O"
sed 's/public static class Mathf {/& public static float Log10(float a){return (float)Math.Log10(a);}/' "$1/toolkit/drawing_overlays/unity_stub.cs" > "$O/stub.cs"
mcs -optimize+ -nowarn:0660,0661,0659 -out:"$O/trial.exe" "$O/stub.cs" "$1/toolkit/plugin/water/WaterFigures.cs" "$1/toolkit/plugin/water/ShipFigures.cs" "$1/toolkit/plugin/water/WaterHull.cs" "$H/SinkingTrial.cs"
for c in ${CASES:-power still ark ark-slow shinano essex1 essex-side essex-both essex-bow}; do timeout 110 mono "$O/trial.exe" $c "$O" > "$O/$c.txt" 2>&1 & done; wait
for c in ${CASES:-power still ark ark-slow shinano essex1 essex-side essex-both essex-bow}; do cat "$O/$c.txt"; done
