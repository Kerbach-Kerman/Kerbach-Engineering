#!/bin/sh
# kinds.sh: all kinds of ship behind the one window (needs Mono, not KSP).
set -e; H=$(cd "$(dirname "$0")" && pwd); P=$H/../..; T=$(mktemp -d); trap 'rm -r "$T"' EXIT; sh "$P/designer/tests/stand_in.sh" "$T"
set --; for f in "$P"/destroyerdesign/*.cs "$P"/subdesign/*.cs; do [ ! -e "$f" ] || set -- "$@" "$f"; done
mcs -codepage:utf8 -nowarn:0660,0661,0659,0414,0169,0649 -r:"$T/UnityEngine.CoreModule.dll" -out:"$T/k.exe" "$@" "$H/KindTests.cs" "$P"/shipdesign/*.cs "$P/shippart/Flooding.cs" "$P/shippart/Fire.cs" "$P/water/ShipFigures.cs" "$P/designer/DesignFamily.cs" "$P/designer/Sketch.cs" "$P/designer/MeshKit.cs"; mono "$T/k.exe" < /dev/null
