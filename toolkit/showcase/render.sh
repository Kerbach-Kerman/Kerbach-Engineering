#!/bin/sh
# render.sh WORK [picture...]: renders the front page's pictures into docs/showcase (about 15 minutes for all on 4 cores; FAST=1 = small and rough).
# Pictures: flying ground parts (aircraft.py), pistons jets fighters bombers guns stores radars bays gears skins (parts.py). WORK: a folder for what is worked out on the way.
# Needs Mono (mcs, mono), pip install bpy numpy scipy pillow, and io_object_mu on PYTHONPATH.
set -e
W=$(mkdir -p "$1/gear" && cd "$1" && pwd); shift; cd "$(dirname "$0")/.."; P=plugin/shapes; OUT=../docs/showcase; mkdir -p $OUT
if [ ! -e "$W/aircraft.json" ]; then
    mcs -target:library -out:"$W/UnityEngine.CoreModule.dll" drawing_overlays/unity_stub.cs; cp "$W/UnityEngine.CoreModule.dll" "$W/UnityEngine.SharedInternalsModule.dll"      # fit_preview.py wants both
    B="$P/ShapeBuilder.cs $P/BayBuilder.cs $P/EndDoorBuilder.cs"; R="-optimize+ -r:$W/UnityEngine.CoreModule.dll"
    mcs $R -out:"$W/bay.exe" $B $P/tests/BayTests.cs; mcs $R -out:"$W/gear.exe" $B $P/GearShape.cs $P/GearPresets.cs $P/tests/GearTests.cs
    mcs $R -out:"$W/aircraft.exe" $B $P/Airfoil.cs $P/WingBuilder.cs $P/ControlBuilder.cs $P/GearShape.cs $P/GearPresets.cs showcase/Aircraft.cs
    SHAPE_PART=1 mono "$W/bay.exe" "$W" "$W"; mono "$W/gear.exe" "$W" "$W/gear"
    python3 -c "import sys; sys.path.insert(0, 'showcase'); import kit; kit.corner_file('spitfire', sys.argv[1])" "$W/cockpit.txt"
    mono "$W/aircraft.exe" "$W/cockpit.txt" "$W/aircraft.json"
fi
for n in ${@:-flying ground parts pistons jets fighters bombers guns stores bays gears skins}; do
    case $n in flying|ground|parts) s=aircraft;; *) s=parts;; esac; python3 showcase/$s.py "$W" $OUT $n | grep KB
done
