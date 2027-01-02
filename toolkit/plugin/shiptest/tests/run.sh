#!/bin/sh
# run.sh REPO [OUT]: everything that can be tested without KSP, side by side (about a minute). OUT gets shape*.json for parts.py.
set -e
H=$(cd "$(dirname "$0")"; pwd); O=${2:-$(mktemp -d)}; mkdir -p "$O"; W=$1/toolkit/plugin/water
sed 's/public static class Mathf {/& public static float Log10(float a){return (float)Math.Log10(a);} public static float MoveTowards(float a,float b,float d){return Math.Abs(b-a)<=d?b:a+Math.Sign(b-a)*d;}/' "$1/toolkit/drawing_overlays/unity_stub.cs" > "$O/stub.cs"
mcs -optimize+ -nowarn:0660,0661,0659,0414 -out:"$O/ship.exe" "$O/stub.cs" "$W/WaterFigures.cs" "$W/ShipFigures.cs" "$W/WaterHull.cs" "$H/../ShipForm.cs" "$H/../Drive.cs" "$H/../Loads.cs" "$H/../Flooding.cs" "$H/../Stow.cs" "$H/../Lashing.cs" "$H/../Fire.cs" "$H/ShipTests.cs"
# name,tonnes,kg of TNT of every bomb of the mod, and the designer window's fires
BOMBS=$(awk '$1=="name"&&$3~/^kerbach(Bomb|Missile)_/{n=$3;m=""} $1=="mass"&&m==""{m=$3} $1=="tntMass"{printf "%s,%s,%s;",n,m,$3}' "$1"/GameData/KerbachEngineering/Bombs/*.cfg "$1"/GameData/KerbachEngineering/Guided/*.cfg | tr -d '\r'); WINDOW=$(grep -v '^#' "$H/window_fire.txt"); export BOMBS WINDOW
rm -f "$O/failed"; n=0
for c in ${CASES:-form form330 formessex formwide hole near stow lashed fire float float330 drive drive330 slow slow330 turn turn330 stop stop330 incline0 incline1 incline2 incline3 load0 load1 load2 load3 load4 one port port330 both bow}; do (timeout 170 mono "$O/ship.exe" $c "$O" > "$O/$c.log" 2>&1 || { echo "WRONG  $c ended with an error" >> "$O/$c.log"; touch "$O/failed"; }) & n=$((n+1)); [ $((n%4)) != 0 ] || wait; done; wait
for c in ${CASES:-form form330 formessex formwide hole near stow lashed fire float float330 drive drive330 slow slow330 turn turn330 stop stop330 incline0 incline1 incline2 incline3 load0 load1 load2 load3 load4 one port port330 both bow}; do cat "$O/$c.log"; done; [ ! -e "$O/failed" ]
