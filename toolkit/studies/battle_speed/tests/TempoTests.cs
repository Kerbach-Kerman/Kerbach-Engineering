using System;
using KerbachEngineering;

static class TempoTests
{
    static int bad;
    static void Check(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("FAILED: " + what); } }

    static int Main()
    {
        // 30 owners asked in each of 500 steps
        foreach (int every in new[] { 1, 2, 5, 10 })
        {
            var answers = new Answers<object, long>();
            var owners = new object[30];
            for (int i = 0; i < 30; i++) owners[i] = new Owner(i * 7);
            int anew = 0, most = 0; long oldest = 0;
            for (long now = 0; now < 500; now++)
            {
                int here = 0;
                foreach (object o in owners)
                {
                    long found;
                    if (answers.Find(o, now, every, out found)) oldest = Math.Max(oldest, now - found);
                    else { answers.Keep(o, now, every, now); here++; }
                }
                anew += here;
                if (now >= 50) most = Math.Max(most, here);
            }
            Check(oldest == every - 1, every + ": oldest answer " + oldest);
            Check(anew <= 30 * (500 / every + 2) && anew >= 30 * 500 / every, every + ": asked " + anew);
            Check(most <= 30 / every + 3, every + ": " + most + " in one step");
        }
        var one = new Answers<object, bool>(); var gun = new Owner(3); bool b;
        one.Keep(gun, 100, 5, true); one.Drop(gun);
        Check(!one.Find(gun, 101, 5, out b), "a dropped answer is still there");
        one.Keep(gun, 100, 5, true);
        Check(!one.Find(gun, 200, 5, out b), "an old answer is given again");
        Check(!one.Find(gun, 50, 5, out b), "an answer from the future");
        Console.WriteLine(bad == 0 ? "tempo: all right" : bad + " failed");
        return bad;
    }

    class Owner { readonly int id; public Owner(int i) { id = i; } public override int GetHashCode() { return id; } }
}
