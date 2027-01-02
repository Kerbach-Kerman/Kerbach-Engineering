# A designer window on a web page

Runs the real `designer/DesignerWindow.cs` with the real rules, drawings and damage tests in a browser, so that a window can be tried without KSP. Nothing is written a second time: H5 turns the C# into JavaScript, `Shim.cs` stands in for Unity and KSP, `page.html` paints the drawing orders on a canvas.

Needs the .NET 10 SDK and `dotnet tool install h5-compiler --tool-path ...`, both on the PATH; comparing also needs Node.

- `python3 build.py SHIPS/toolkit/plugin WORK OUT.html` makes the page, one file of 3 MB. SHIPS: a checkout of the branch that has the ships. A fourth argument (any word) puts in only a changed `page.html`.
- `python3 build.py SHIPS/toolkit/plugin WORK` builds the same code for .NET; `WORK/net/bin/Release/net10.0/ships > WORK/net.txt` writes down what it says about 1,404 designs and 25 damage tests.
- `sh check.sh WORK` compares the browser's version with that. On 1 January 2027 only last digits differed, because JavaScript has no single-precision numbers, and once the order of two equal cures.

For another family of parts: change the list of files in `build.py` and the family in `Host.cs`. What H5's library lacks (number styles, order of fields, copying an object) is replaced in `build.py`.

It doesn't show: our window's own font and resizing, research locks, saved aircraft for a carrier's hangar. It says nothing about KSP itself.
