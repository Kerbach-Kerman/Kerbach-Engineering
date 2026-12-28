// Bends a mesh with CowlFit outside KSP, for fit_preview.py. Standard input: "sides under chin jx jy jz bellyx bellyz", then the cowl's and the other part's faces as
// "n" and n lines "x y z", then the points to bend as "n" and n lines "x y z nx ny nz". Writes the bent points in the same form.
using System;
using System.Collections.Generic;
using System.Globalization;
using KerbachEngineering.Shapes;
using UnityEngine;

static class BendTool
{
    static float[] Line() { return Array.ConvertAll(Console.ReadLine().Split(' '), s => float.Parse(s, CultureInfo.InvariantCulture)); }
    static List<Vector3> Points() { var l = new List<Vector3>(); for (int n = (int)Line()[0]; n > 0; n--) { float[] f = Line(); l.Add(new Vector3(f[0], f[1], f[2])); } return l; }
    static void Main()
    {
        float[] f = Line();
        var fit = new CowlFit { sides = f[0], under = f[1], chin = f[2], joint = new Vector3(f[3], f[4], f[5]), belly = new Vector2(f[6], f[7]) };
        fit.Read(Points());
        List<Vector2> cloud = Outline.AtJoint(Points(), fit.joint.y, -1);
        for (int i = 0; i < cloud.Count; i++) cloud[i] -= new Vector2(fit.joint.x, fit.joint.z);
        fit.target = Radii.Parse(Radii.Of(cloud).ToString());
        if (!fit.Ready) throw new Exception("no skin found");
        for (int n = (int)Line()[0]; n > 0; n--)
        {
            f = Line();
            Vector3 p = new Vector3(f[0], f[1], f[2]), normal = new Vector3(f[3], f[4], f[5]), tangent = Vector3.up, q = fit.Move(p);
            fit.Turn(p, ref normal, ref tangent);
            Console.WriteLine(string.Join(" ", Array.ConvertAll(new[] { q.x, q.y, q.z, normal.x, normal.y, normal.z }, v => v.ToString("R", CultureInfo.InvariantCulture))));
        }
    }
}
