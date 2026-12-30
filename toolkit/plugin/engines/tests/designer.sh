#!/bin/sh
# designer.sh MANAGED OUT.png TAB "DESIGN" [BUTTON...]: draws the engine designer window without KSP. TAB: layout cyl sup cool drive prop cowl. DESIGN as in EngineDesign.cs ("banks:1 per:7").
# designer.sh MANAGED - test ""            presses buttons, draws 1,500 designs and builds 300 models; fails if something is wrong. SHUT="kerbachOption_turbo1 ...": parts that can't be had.
# WIDE, HIGH and FONT as in ../../shapes/tests/window/preview.sh, whose stand-ins for KSP this uses. Nothing here proves that KSP does the same.
set -e; export MODROOT="$(cd "$(dirname "$0")/../../../.." && pwd)/"
P=$(cd "$(dirname "$0")/../.." && pwd); S=$P/shapes; T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; OUT=$2; shift 2
sed -e 's/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return false;}/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return Click.Hit(t);}/' \
 -e 's/O("tab",r,t,contentColor,b?1:0);return b;/O("tab",r,t,contentColor,b?1:0);return b||Click.Hit(t);/' \
 -e 's/v.ToString("R"),t}));}/((k=="button"||k=="tab"\&\&v==0)\&\&!enabled?2:v).ToString("R"),t.Replace("\\n","\\v")}));}/' "$S/tests/window/Stub.cs" > "$T/Stub.cs"
mcs -codepage:utf8 -nowarn:436,1701,649,414,169,219 -main:KerbachEngineering.DesignerPreview -out:"$T/g.exe" -r:"$T/UnityEngine.CoreModule.dll" "$T/Stub.cs" "$P/engines/tests/DesignerPreview.cs" "$P/designer/DesignerWindow.cs" "$P/designer/DesignFamily.cs" "$P/designer/Sketch.cs" "$P/designer/MeshKit.cs" \
 "$P/engines/EngineFamily.cs" "$P/engines/EngineDesign.cs" "$P/engines/EngineBuilder.cs" "$P/engines/EngineV.cs" "$P/engines/EngineRadiators.cs" "$P/engines/EngineBodies.cs" "$P/engines/EngineFit.cs" "$S/CowlFit.cs" "$P/engines/EnginePower.cs" "$P/engines/EnginePresets.cs" "$P/catalog/Catalog.cs" "$P/catalog/Choices.cs" \
 "$S/tests/window/KeyTests.cs" "$S/Airfoil.cs" "$S/WingBuilder.cs" "$S/RootFit.cs" "$S/WingEditor.cs" "$S/WingHandles.cs" "$S/ShapeBuilder.cs" "$S/Fittings.cs" "$S/BayBuilder.cs" "$S/EndDoorBuilder.cs" "$S/PointKeys.cs" "$S/ProfileEditor.cs" "$S/SolidHandles.cs" "$S/ShapeHandles.cs" "$S/FittingEditor.cs" "$S/ReadyShapes.cs" "$S/ReadyWindow.cs" "$P/ui/WindowStyle.cs" "$P/ui/Scaled.cs" "$P/ui/Resize.cs"
if [ "$1" = test ]; then mono "$T/g.exe" "$@" < /dev/null > /dev/null
else mono "$T/g.exe" "$@" < /dev/null > "$T/raw.txt"; { grep '^style' "$T/raw.txt"; grep -v '^style' "$T/raw.txt"; } | sed -e 's/<[^>]*>//g' > "$T/list.txt"; python3 "$S/tests/window/draw.py" "$OUT" "$T/list.txt"; fi
rm -r "$T"
