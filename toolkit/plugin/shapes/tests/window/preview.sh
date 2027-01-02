#!/bin/sh
# preview.sh MANAGED OUT.png [full|small] [STATION] [SHELF]: draws the fuselage's Shape window and handles without KSP. It shows the pictures and fonts that ../../../ui/WindowStyle.cs makes. STATION 0 = rear end, 1 = the
# cut, 2 = front end; SHELF 0 = ready-made shapes, 1 = my shapes, 2 = hollow and fuel, 4 = windows and turret spots (FITTED the picked one), 3 = a bay's doors (with BAY=1 set, which
# makes the part a bay, or BAY=end for doors at the rear end). Only the look: nothing here proves that KSP does the same.
# WIDE and HIGH in the environment set the screen's pixels, which set the window's scale; FONT a .ttf to stand in for Bahnschrift.
# preview.sh MANAGED - drag pulls every handle and writes how far it ends up from the pointer; corner instead of drag pulls the window's own
# corner; keys picks and moves corners and wing nodes with mouse and keys (KeyTests.cs) and fails if one ends up elsewhere. With WING=1 set the
# picture is the wing's window; with FLOAT=0 to 3 the float's, with that group of settings, and PRESET a ready-made float's name. With READY=1 set the list of ready-made shapes is open beside it. SIZE in the environment draws the window at that many times its usual size. Needs Mono and Python with Pillow.
set -e; export MODROOT="$(cd "$(dirname "$0")/../../../../.." && pwd)/"
S=$(cd "$(dirname "$0")/../.." && pwd); T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"
mcs -codepage:utf8 -nowarn:436,1701,649,414,169,219 -out:"$T/w.exe" -r:"$T/UnityEngine.CoreModule.dll" "$S/tests/window/Stub.cs" "$S/tests/window/KeyTests.cs" "$S/Airfoil.cs" "$S/WingBuilder.cs" "$S/RootFit.cs" "$S/WingEditor.cs" "$S/WingHandles.cs" "$S/ShapeBuilder.cs" "$S/Fittings.cs" "$S/BayBuilder.cs" "$S/EndDoorBuilder.cs" "$S/PointKeys.cs" "$S/ProfileEditor.cs" "$S/../ui/WindowStyle.cs" "$S/../ui/Scaled.cs" "$S/../ui/Resize.cs" "$S/SolidHandles.cs" "$S/ShapeHandles.cs" "$S/FittingEditor.cs" "$S/ReadyShapes.cs" "$S/ReadyWindow.cs" "$S/../catalog/Catalog.cs" "$S/../catalog/Choices.cs" "$S/tests/window/FloatWindow.cs" "$S/FloatEditor.cs" "$S/FloatShape.cs" "$S/../water/WaterFigures.cs" "$S/../water/ShipFigures.cs" "$S/../water/WaterHull.cs"
if [ "$3" = drag ] || [ "$3" = corner ] || [ "$3" = keys ]; then mono "$T/w.exe" 1 full "$3" < /dev/null
else SHELF=${5:-0} mono "$T/w.exe" "${4:-1}" "${3:-full}" -1 all < /dev/null | sed 's/?$/°/' > "$T/list.txt"; python3 "$S/tests/window/draw.py" "$2" "$T/list.txt"; fi
rm -r "$T"
