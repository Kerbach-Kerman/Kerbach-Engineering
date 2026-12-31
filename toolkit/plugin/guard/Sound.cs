// Is a position, turn or size one that Unity's physics can work with? Plain numbers, so that it can be tested without KSP.
namespace KerbachEngineering
{
    public static class Sound
    {
        public const float Far = 1e6f;          // m; the hangar is some hundred metres wide

        // NaN fails every comparison, so these say no to it too
        public static bool Length(float x) { return x > -Far && x < Far; }
        public static bool Place(float x, float y, float z) { return Length(x) && Length(y) && Length(z); }
        public static bool Turn(float x, float y, float z, float w) { float n = x * x + y * y + z * z + w * w; return n > .25f && n < 4; }
    }
}
