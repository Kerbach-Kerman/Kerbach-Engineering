// How fast a searching aerial turns, without KSP, so that tests/SweepTests.cs can run it.
namespace KerbachEngineering
{
    public static class Sweep
    {
        // Difference between two bearings in degrees, -180 to 180.
        public static float Between(float from, float to)
        {
            float d = (to - from) % 360;
            return d > 180 ? d - 360 : d < -180 ? d + 360 : d;
        }

        // The turning speed one step later. behind = degrees from the aerial to the line on the radar's screen.
        // Searching, it follows that line, only ever forwards and never faster than twice its speed; otherwise it runs down. It takes about 1.5 s to start or stop.
        public static float Next(float rate, bool searching, float speed, float behind, float seconds)
        {
            float wanted = !searching ? 0 : speed + behind * .5f;
            wanted = wanted < 0 ? 0 : wanted > 2 * speed ? 2 * speed : wanted;
            float most = speed / 1.5f * seconds, change = wanted - rate;
            return rate + (change > most ? most : change < -most ? -most : change);
        }
    }
}
