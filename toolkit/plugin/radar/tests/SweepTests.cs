using System;
using KerbachEngineering;

static class SweepTests
{
    static int bad;
    static void Check(string what, bool ok) { Console.WriteLine((ok ? "ok      " : "PROBLEM ") + what); if (!ok) bad++; }

    static int Main()
    {
        Check("bearings across north", Sweep.Between(350, 10) == 20 && Sweep.Between(10, 350) == -20 && Math.Abs(Sweep.Between(0, 180)) == 180);
        const float dt = .02f;
        foreach (float speed in new[] { 24f, 30f })
            for (int start = 0; start < 360; start += 15)
            {
                float line = start, heading = 0, rate = 0, turned = 0, fastest = 0, slowest = 0;
                for (int i = 0; i < 3000; i++)
                {
                    line = (line + speed * dt) % 360;
                    rate = Sweep.Next(rate, true, speed, Sweep.Between(heading, line), dt);
                    heading = (heading + rate * dt) % 360; turned += rate * dt; fastest = Math.Max(fastest, rate); slowest = Math.Min(slowest, rate);
                }
                if (Math.Abs(Sweep.Between(heading, line)) > 2 || Math.Abs(rate - speed) > 1 || slowest < 0 || fastest > 2 * speed + .01f || turned < 700)
                    Check("speed " + speed + ", line starts at " + start + ": ends " + Sweep.Between(heading, line) + " behind at " + rate + " a second", false);
                float still = 0;
                while (rate > 0 && still < 10) { rate = Sweep.Next(rate, false, speed, 90, dt); still += dt; }
                if (rate != 0 || still > 3.1f) Check("stops after a lock: " + still + " s", false);
            }
        Check("follows the line on the screen from any start, only forwards, and stops after a lock", bad == 0);
        return bad;
    }
}
