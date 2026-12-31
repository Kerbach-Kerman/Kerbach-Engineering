#!/bin/sh
# ammo.sh MANAGED OUT.png usual|own: draws the ammo box's window without KSP, with three pretended guns. ammo.sh MANAGED - test: the sums and the buttons; fails if something is wrong.
# Nothing here proves that KSP does the same.
set -e; export MODROOT="$(cd "$(dirname "$0")/../../../.." && pwd)/"
P=$(cd "$(dirname "$0")/../.." && pwd); S=$P/shapes; T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; OUT=$2; shift 2
sed -e 's/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return false;}/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return Click.Hit(t);}/' \
 -e 's/O("tab",r,t,contentColor,b?1:0);return b;/O("tab",r,t,contentColor,b?1:0);return b||Click.Hit(t);/' -e 's/O("toggle",r,t.text,contentColor,b?1:0);return b;/O("toggle",r,t.text,contentColor,b?1:0);return b!=Click.Hit(t.text);/' \
 -e 's/O("slider",r,"",color,(v-a)\/(b-a));return v;/O("slider",r,"",color,(v-a)\/(b-a));return Click.Move(v);/' "$S/tests/window/Stub.cs" > "$T/Stub.cs"
mcs -codepage:utf8 -nowarn:436,1701,649,414,169,219 -main:KerbachEngineering.AmmoTests -out:"$T/a.exe" -r:"$T/UnityEngine.CoreModule.dll" "$T/Stub.cs" "$P/gunpart/tests/AmmoTests.cs" "$P/gunpart/AmmoMix.cs" "$P/gunpart/AmmoWindow.cs" "$P/catalog/Catalog.cs" "$P/catalog/Choices.cs" \
 "$S/CowlFit.cs" "$S/tests/window/KeyTests.cs" "$S/Airfoil.cs" "$S/WingBuilder.cs" "$S/RootFit.cs" "$S/WingEditor.cs" "$S/WingHandles.cs" "$S/ShapeBuilder.cs" "$S/Fittings.cs" "$S/BayBuilder.cs" "$S/EndDoorBuilder.cs" "$S/PointKeys.cs" "$S/ProfileEditor.cs" "$S/SolidHandles.cs" "$S/ShapeHandles.cs" "$S/FittingEditor.cs" "$S/ReadyShapes.cs" "$S/ReadyWindow.cs" "$P/ui/WindowStyle.cs" "$P/ui/Scaled.cs" "$P/ui/Resize.cs"
if [ "$1" = test ]; then mono "$T/a.exe" "$@" < /dev/null > /dev/null
else mono "$T/a.exe" "$@" < /dev/null > "$T/raw.txt"; { grep '^style' "$T/raw.txt"; grep -v '^style' "$T/raw.txt"; } | sed -e 's/<[^>]*>//g' > "$T/list.txt"; python3 "$S/tests/window/draw.py" "$OUT" "$T/list.txt"; fi
rm -r "$T"
