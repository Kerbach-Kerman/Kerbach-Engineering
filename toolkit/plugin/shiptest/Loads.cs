// The stability trial: an Essex as the ship designer's window weighs her, then with more beam, ballast or big guns. No calls into the game.
// Weights, height of the centre of mass and the window's own answers come from ../shipdesign/mockup/ship-rules.js of the designer (pull request 4).
using UnityEngine;

namespace KerbachShipTest
{
    public class Load
    {
        public string name; public float beam, weight, mass;        // m; t; the centre of mass over the keel, m
        public float steady, lean, found;                           // what the window says: metacentric height m, degrees in a turn at full speed; found: the same outside KSP, at most
        public static readonly Load[] All =
        {
            new Load { name = "Essex", beam = 28.3f, weight = 42003, mass = 11.15f, steady = 1.10f, lean = 11.2f, found = 7.1f },
            new Load { name = "4 m wider", beam = 32.3f, weight = 47257, mass = 11.25f, steady = 3.23f, lean = 4.0f, found = 2.8f },
            new Load { name = "ballast", beam = 28.3f, weight = 47282, mass = 10.16f, steady = 1.92f, lean = 4.6f, found = 2.9f },
            new Load { name = "4 twin 203 mm beside the island", beam = 28.3f, weight = 43462, mass = 11.72f, steady = .46f, lean = 26.7f, found = 13.2f },
            new Load { name = "2 triple 356 mm beside the island", beam = 28.3f, weight = 49833, mass = 13.03f, steady = -.97f, lean = 60, found = 90 },
        };
        /// <summary>The hull the window draws: watertight up to the hangar deck, 19 m over the keel. Ballast and guns push the same hull deeper.</summary>
        public static ShipForm Form(float beam)
        {
            bool wide = beam > 30; var f = new ShipForm { vee = 1.74f, beam = beam, draft = wide ? 9.41f : 9.55f, depth = 19, weight = wide ? 47257 : 42003, deckHeight = 26.2f };
            f.Solve(1); return f;
        }
    }
}
