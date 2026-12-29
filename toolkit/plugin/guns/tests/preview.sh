#!/bin/sh
# preview.sh MANAGED OUT.png [full|small] [BUTTON...]: draws the gun mount window without KSP, after pressing these buttons ("Early WWII" USSR).
# preview.sh MANAGED - test: presses the buttons and fails if the wrong guns are shown. MORE=1 adds a made-up howitzer and anti-aircraft gun.
# WIDE, HIGH and FONT as in ../../shapes/tests/window/preview.sh, whose stand-ins for KSP this uses. Nothing here proves that KSP does the same.
set -e; export MODROOT="$(cd "$(dirname "$0")/../../../.." && pwd)/"
P=$(cd "$(dirname "$0")/../.." && pwd); S=$P/shapes; T=$(mktemp -d); cp "$1/UnityEngine.CoreModule.dll" "$1/UnityEngine.SharedInternalsModule.dll" "$T"; OUT=$2; shift 2
# what the stand-ins lack for this window: a part's own data, single buttons that can be pressed, numbers in a ConfigNode
sed -e 's/public class Part{/public class Part{public AvailablePart partInfo;public Variants variants;public float mass;/' -e 's/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return false;}/public static bool Button(Rect r,string t){O("button",r,t,contentColor);return Click.Hit(t);}/' \
 -e 's/O("tab",r,t,contentColor,b?1:0);return b;/O("tab",r,t,contentColor,b?1:0);return b||Click.Hit(t);/' -e 's/O("toggle",r,t.text,contentColor,b?1:0);return b;/O("toggle",r,t.text,contentColor,b?1:0);return b!=Click.Hit(t.text);/' \
 -e 's/public class ConfigNode{/public class ConfigNode{public bool TryGetValue(string k,ref float v){return false;}public ConfigNode GetNode(string s){return null;}/' "$S/tests/window/Stub.cs" > "$T/Stub.cs"
{ echo 'using System;using System.Collections.Generic;using System.Linq;using UnityEngine;namespace KerbachEngineering{'; sed -n '/What the window needs to know/,/The guns known to the game/p' "$P/guns/GunMount.cs" | sed '$d'; echo '}'; } > "$T/GunInfo.cs"
mcs -codepage:utf8 -nowarn:436,1701,649,414,169,219 -main:KerbachEngineering.GunPreview -out:"$T/g.exe" -r:"$T/UnityEngine.CoreModule.dll" "$T/Stub.cs" "$T/GunInfo.cs" "$P/guns/tests/GunPreview.cs" "$P/guns/GunWindow.cs" "$P/catalog/Catalog.cs" "$P/catalog/Choices.cs" \
 "$S/tests/window/KeyTests.cs" "$S/Airfoil.cs" "$S/WingBuilder.cs" "$S/RootFit.cs" "$S/WingEditor.cs" "$S/WingHandles.cs" "$S/ShapeBuilder.cs" "$S/Fittings.cs" "$S/BayBuilder.cs" "$S/EndDoorBuilder.cs" "$S/PointKeys.cs" "$S/ProfileEditor.cs" "$S/SolidHandles.cs" "$S/ShapeHandles.cs" "$S/FittingEditor.cs" "$S/ReadyShapes.cs" "$S/ReadyWindow.cs" "$P/ui/WindowStyle.cs" "$P/ui/Scaled.cs" "$P/ui/Resize.cs"
if [ "$1" = test ]; then mono "$T/g.exe" "$MODROOT/GameData/KerbachEngineering/Parts" test < /dev/null
else [ $# -gt 0 ] || set -- full; mono "$T/g.exe" "$MODROOT/GameData/KerbachEngineering/Parts" "$@" < /dev/null > "$T/raw.txt"; { grep '^style' "$T/raw.txt"; grep -v '^style' "$T/raw.txt"; } | sed -e 's/<[^>]*>//g' > "$T/list.txt"; python3 "$S/tests/window/draw.py" "$OUT" "$T/list.txt"; fi
rm -r "$T"
