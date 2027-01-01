"""Puts the real ship designer window on a web page: build.py TOOLKIT/plugin WORKDIR [OUT.html]. TOOLKIT/plugin: of the branch that has the ships.
Needs the .NET SDK and "dotnet tool install h5-compiler" (C# to JavaScript) on the PATH. Without OUT.html it builds only the .NET version, for comparing."""
import base64, glob, os, re, shutil, subprocess, sys
H = os.path.dirname(os.path.abspath(__file__)); P, W = map(os.path.abspath, sys.argv[1:3]); rd = lambda p: open(p, encoding='utf-8-sig').read()
src = [*glob.glob(P + '/shipdesign/*.cs'), *glob.glob(P + '/destroyerdesign/*.cs'), *glob.glob(P + '/subdesign/*.cs')] + [P + '/' + f for f in ('shippart/Flooding.cs shippart/Fire.cs designer/DesignerWindow.cs designer/DesignFamily.cs designer/Sketch.cs designer/MeshKit.cs catalog/Catalog.cs catalog/Choices.cs water/ShipFigures.cs drawing_overlays/unity_stub.cs').split()]
def fill(to):
    shutil.rmtree(to, ignore_errors=True); os.makedirs(to)
    for f in src + [H + '/Shim.cs', H + '/Host.cs']:
        if not os.path.exists(f): f = f.replace('/plugin/drawing_overlays', '/drawing_overlays')
        t = rd(f); n = os.path.basename(f)
        if n == 'Sketch.cs': t = re.sub(r'\bPainter\b', 'PixelPainter', t)
        if n == 'unity_stub.cs': t = t.replace('public static class Mathf {', 'public static class Mathf { public static float DeltaAngle(float a,float b){float d=(b-a)%360;if(d>180)d-=360;if(d<-180)d+=360;return d;}')
        if to.endswith('web'):      # what H5's library lacks
            t = re.sub(r'NumberStyles\.\w+, ?', '', t); t = t.replace('ToLowerInvariant', 'ToLower').replace('ToUpperInvariant', 'ToUpper').replace('using System.Reflection;', 'using System.Reflection; using H5;')
            t = re.sub(r'\.ToString\((Plain|CultureInfo\.InvariantCulture|System\.Globalization\.CultureInfo\.InvariantCulture)\)', '.ToPlain()', t)
            t = t.replace('public static float Abs(float a){return ', 'public static float Abs(float a){return (float)').replace('in st.Reverse()', 'in Enumerable.Reverse(st)').replace('tubes.Take(1))', 'tubes.Take(1).ToArray())').replace('tubes.Skip(tubes.Length - 1))', 'tubes.Skip(tubes.Length - 1).ToArray())')
            if 'static readonly FieldInfo[] Fields' in t:      # H5 lists fields by the alphabet, .NET as they are written; and it can't copy an object
                names = [x for line in re.findall(r'public (?:double|string|int) ([^;(){]*);', t[t.index('public partial class'):t.index('static readonly FieldInfo[] Fields')]) for x in re.findall(r'(\w+) = ', line)]
                t = re.sub(r'(static readonly FieldInfo\[\] Fields = .*?)\.ToArray\(\);', lambda m: m[1] + '.OrderBy(f => Array.IndexOf(new[] { "' + '", "'.join(names) + '" }, f.Name)).ToArray();', t)
            t = t.replace('MemberwiseClone()', 'PlainText.Twin(this)')
        open(to + '/' + n, 'w', encoding='utf8').write(t)
proj = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework><NoWarn>$(NoWarn);CS0660;CS0661;CS0659;CS0414;CS0649;CS0169;CS8632</NoWarn><InvariantGlobalization>true</InvariantGlobalization></PropertyGroup></Project>'
web = '<Project Sdk="h5.Target/26.3.64912"><PropertyGroup><TargetFramework>netstandard2.0</TargetFramework><DefineConstants>H5</DefineConstants><LangVersion>7.2</LangVersion></PropertyGroup><ItemGroup><PackageReference Include="h5" Version="26.2.64514" /></ItemGroup></Project>'
if len(sys.argv) < 4: fill(W + '/net'); open(W + '/net/ships.csproj', 'w').write(proj); sys.exit(subprocess.call(['dotnet', 'build', '-c', 'Release', '-v', 'q', '--nologo'], cwd=W + '/net'))
page = len(sys.argv) > 4      # a fourth argument: only the page has changed, take the script as built before
if not page:
    fill(W + '/web'); open(W + '/web/Plain.cs', 'w').write('public static class PlainText { public static string ToPlain(this double v) { return v.ToString(System.Globalization.CultureInfo.InvariantCulture); } public static string ToPlain(this float v) { return ((double)v).ToPlain(); } public static string ToPlain(this int v) { return v.ToString(); } public static object Twin(object o) { return H5.Script.Write<object>("Object.assign(Object.create(Object.getPrototypeOf({0})), {0})", o); } }'); open(W + '/web/ships.csproj', 'w').write(web); open(W + '/web/h5.json', 'w').write('{"reflection":{"disabled":false,"memberAccessibility":["All"]},"html":{"disabled":true},"sourceMap":{"enabled":false}}')
    if subprocess.call(['dotnet', 'build', '-c', 'Release', '-v', 'q', '--nologo'], cwd=W + '/web'): sys.exit(1)
J = W + '/web/bin/Release/netstandard2.0/h5/'; js = lambda *f: '\n'.join(rd(J + x) for x in f).replace('</script', '<\\/script')
font = base64.b64encode(open(P + '/../RacingSansOne-Regular.ttf', 'rb').read()).decode(); t = rd(H + '/page.html')
for a, v in (('@RACE@', font), ('@H5@', js('h5.min.js', 'h5.meta.min.js')), ('@SHIPS@', js('ships.min.js', 'ships.meta.min.js'))): t = t.replace(a, v)
open(sys.argv[3], 'w', encoding='utf8').write(t); print(len(t) // 1024, 'kB')
