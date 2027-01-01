// Engines and propellers of the test ship: no calls into the game; tests/ShipTests.cs runs it without KSP. The thrust itself is in ../water/ShipFigures.cs.
using System;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachShipTest
{
    public class Drive
    {
        public float horsepower = 150000, wide = 4.6f;      // at the shafts, all together; metres across one propeller
        public int shafts = 4;
        public float astern = .35f;                         // share of the power there is for going astern: warships have small turbines of their own for it. ESTIMATE
        public float change = 60;                           // seconds the engines take from stop to full power. ESTIMATE
        public float now;                                   // share of the full power at the propellers, minus: astern
        public float thrust;                                // kN, all propellers, the last time

        /// <summary>ask: -1 to 1. power: false when the machinery is drowned.</summary>
        public void Step(float ask, bool power, float seconds)
        {
            now = power ? Mathf.MoveTowards(now, Mathf.Clamp(ask, -1, 1) * (ask < 0 ? astern : 1), seconds / change) : Mathf.MoveTowards(now, 0, seconds / 5);
        }

        /// <summary>Gives every propeller's push: where, and kN along the ship. up and height as in WaterState; speed: of the ship, forward.</summary>
        public void Push(ShipForm form, Vector3 up, float height, float speed, float density, Action<Vector3, float> add)
        {
            thrust = 0; if (now == 0) return;
            for (int i = 0; i < shafts; i++)
            {
                Vector3 at = At(form, i);
                float deep = -(Vector3.Dot(at, up) + height) / (wide / 2), share = Mathf.Clamp((deep + 1) / 2, 0, 1);       // of the disc that is in the water
                if (share <= 0) continue;
                float push = Mathf.Sign(now) * (float)ShipFigures.Thrust(Mathf.Abs(now) * horsepower * .7457f / shafts * share, speed * Mathf.Sign(now), Mathf.PI / 4 * wide * wide * share, density);
                thrust += push; add(at, push);
            }
        }

        /// <summary>How much more the rudder gets from the water that the propellers throw at it.</summary>
        public float Wash(float speed, float density) { return (float)ShipFigures.Wash(thrust, speed, shafts * Mathf.PI / 4 * wide * wide, density); }

        public Vector3 At(ShipForm form, int i) { return new Vector3(shafts == 1 ? 0 : form.beam * .3f * (2f * i / (shafts - 1) - 1), -form.length * .45f, -form.draft * .3f); }
    }
}
