#!/bin/sh
# window.sh MANAGED OUT.png TAB "DESIGN" [BUTTON...]: draws the ship designer window without KSP. TAB: real hull deck hangar planes craft isl arm comp mach guns air dmg. DESIGN: a ready-made ship or "lwl:250 bwl:30".
# window.sh MANAGED - test ""      presses buttons and draws some 100 designs; fails if something is wrong. Nothing here proves that KSP does the same.
set -e; export MODROOT="$(cd "$(dirname "$0")/../../../.." && pwd)/"
P=$(cd "$(dirname "$0")/../.." && pwd); S=$P/shapes; T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; OUT=$2; shift 2
sed -e 's/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return false;}/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return Click.Hit(t);}/' \
 -e 's/O("tab",r,t,contentColor,b?1:0);return b;/O("tab",r,t,contentColor,b?1:0);return b||Click.Hit(t);/' \
 -e 's/v.ToString("R"),t}));}/((k=="button"||k=="tab"\&\&v==0)\&\&!enabled?2:v).ToString("R"),t.Replace("\\n","\\v")}));}/' "$S/tests/window/Stub.cs" > "$T/Stub.cs"
mcs -codepage:utf8 -nowarn:436,1701,649,414,169,219 -main:KerbachEngineering.ShipWindowPreview -out:"$T/g.exe" -r:"$T/UnityEngine.CoreModule.dll" "$T/Stub.cs" "$P/shipdesign/tests/ShipWindowPreview.cs" "$P/designer/DesignerWindow.cs" "$P/designer/DesignFamily.cs" "$P/designer/Sketch.cs" "$P/designer/MeshKit.cs" "$P/shipdesign/ShipFamily.cs" "$P/shipdesign/ShipSketch.cs" "$P/shipdesign/ShipDesign.cs" "$P/shipdesign/ShipDamage.cs" \
 "$P/catalog/Catalog.cs" "$P/catalog/Choices.cs" "$S/CowlFit.cs" "$S/tests/window/KeyTests.cs" "$S/Airfoil.cs" "$S/WingBuilder.cs" "$S/RootFit.cs" "$S/WingEditor.cs" "$S/WingHandles.cs" "$S/ShapeBuilder.cs" "$S/Fittings.cs" "$S/BayBuilder.cs" "$S/EndDoorBuilder.cs" "$S/PointKeys.cs" "$S/ProfileEditor.cs" "$S/SolidHandles.cs" "$S/ShapeHandles.cs" "$S/FittingEditor.cs" "$S/ReadyShapes.cs" "$S/ReadyWindow.cs" "$S/tests/window/FloatWindow.cs" "$S/FloatEditor.cs" "$S/FloatShape.cs" "$P/water/WaterFigures.cs" "$P/water/ShipFigures.cs" "$P/water/WaterHull.cs" "$P/ui/WindowStyle.cs" "$P/ui/Scaled.cs" "$P/ui/Resize.cs"
if [ "$1" = test ]; then mono "$T/g.exe" "$@" < /dev/null > /dev/null
else mono "$T/g.exe" "$@" < /dev/null > "$T/raw.txt"; { grep '^style' "$T/raw.txt"; grep -v '^style' "$T/raw.txt"; } | sed -e 's/<[^>]*>//g' > "$T/list.txt"; python3 "$S/tests/window/draw.py" "$OUT" "$T/list.txt"; fi
rm -r "$T"
