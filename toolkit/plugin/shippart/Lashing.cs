// Holds a parked aircraft on its place, as chocks and lashings do on a real carrier. In KSP a braked Spitfire crept 30 m along the deck in five minutes while the ship gained speed.
// Why it creeps is not known for sure: a wheel's grip in the game probably grows with its slip, so any steady push (wind, a slope) makes it creep slowly. No calls into the game.
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public static class Lashing
    {
        // a spring that gives 1 cm for each m/s2, damped so that it does not swing; more than Most and the lashings part. ESTIMATE: Most is a little more than half a g, a lean of about 30 degrees
        public const float Stiff = 100, Damp = 20, Most = 6;

        /// <summary>Acceleration that brings a part back, in the hull's axes, along the deck only: the wheels carry the weight. off: how far it is from its place; slip: its speed over the deck.</summary>
        public static Vector3 Pull(Vector3 off, Vector3 slip)
        {
            var a = new Vector3(-Stiff * off.x - Damp * slip.x, -Stiff * off.y - Damp * slip.y, 0); float m = a.magnitude; return m > Most ? a * (Most / m) : a;
        }
        /// <summary>So far off its place that it has torn loose.</summary>
        public static bool Parted(Vector3 off) { return off.x * off.x + off.y * off.y > .25f; }
    }
}
