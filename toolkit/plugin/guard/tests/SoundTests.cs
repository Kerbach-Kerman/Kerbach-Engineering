using System;
using KerbachEngineering;

static class SoundTests
{
    static int bad;
    static void Is(bool wanted, bool got, string what) { if (wanted != got) { bad++; Console.WriteLine("WRONG: " + what); } }
    static int Main()
    {
        float nan = float.NaN, inf = float.PositiveInfinity;
        Is(true, Sound.Place(0, 9.05f, 1.17f), "a turret under the nose");
        Is(true, Sound.Place(0, 0, 0), "a scale of 0 hides a mesh and is no fault");
        foreach (float f in new[] { nan, inf, -inf, 1e30f, -1e30f }) { Is(false, Sound.Place(f, 0, 0), "x " + f); Is(false, Sound.Place(0, f, 0), "y " + f); Is(false, Sound.Place(0, 0, f), "z " + f); Is(false, Sound.Turn(f, 0, 0, 1), "turn " + f); Is(false, Sound.Turn(0, 0, 0, f), "turn w " + f); }
        Is(true, Sound.Turn(1.00000012f, 0, 0, 0), "the turn in the B-17's file");
        Is(true, Sound.Turn(.7071068f, 0, 0, .7071068f), "a quarter turn");
        Is(false, Sound.Turn(0, 0, 0, 0), "no turn at all");
        Console.WriteLine(bad == 0 ? "guard: all tests passed" : bad + " failed"); return bad;
    }
}
