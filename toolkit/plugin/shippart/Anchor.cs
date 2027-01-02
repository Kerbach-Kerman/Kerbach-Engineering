// Brings a ship to a stop and holds her on her place, so that KSP lets the player save, and so that she lies where she lay after loading. No calls into the game.
// A real anchor does neither this fast nor this far out; it is a help for the player. Numbers by eye: GUESSES, tried with tests/run.sh (CASES=anchor).
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public static class Anchor
    {
        public const float Most = .6f, Slow = .3f;              // m/s2: gentle enough for aircraft on deck; m/s from which on she is held on her place
        const float Brake = .25f, Spring = .02f, Damp = .32f, Calm = .5f, MostTurn = .02f;

        /// <summary>m/s2, level. velocity: in any axes; off: from her place, zero while she has none yet.</summary>
        public static Vector3 Hold(Vector3 up, Vector3 velocity, Vector3 off, bool held)
        {
            Vector3 a = held ? off * -Spring - velocity * Damp : velocity * -Brake; a -= up * Vector3.Dot(a, up); float m = a.magnitude; return m > Most ? a * (Most / m) : a;
        }
        /// <summary>1/s2 against her turning and rolling.</summary>
        public static Vector3 Still(Vector3 spin) { Vector3 a = spin * -Calm; float m = a.magnitude; return m > MostTurn ? a * (MostTurn / m) : a; }
    }
}
