// Engines and propellers of a designed ship: no calls into the game; tests/SeaTests.cs runs it without KSP. The thrust itself is in ../water/ShipFigures.cs.
using System;
using System.Linq;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering.Ships
{
    public class Drive
    {
        public float horsepower = 150000, wide = 4.6f;      // at the shafts, all together; metres across one propeller
        public Vector3[] screws; public bool[] lost;        // their places in the hull's axes; shot away
        public float astern = .35f;                         // share of the power there is for going astern: warships have small turbines of their own for it. ESTIMATE
        public float change = 60;                           // seconds the engines take from stop to full power. ESTIMATE
        public float now;                                   // share of the full power at the propellers, minus: astern
        public float thrust;                                // kN, all propellers, the last time

        /// <summary>ask: -1 to 1. power: share of the machinery that still runs.</summary>
        public void Step(float ask, float power, float seconds)
        {
            ask = Mathf.Clamp(ask, -1, 1) * (ask < 0 ? astern : 1); if (Mathf.Abs(now) > power) now = Mathf.MoveTowards(now, Mathf.Sign(now) * power, seconds / 5);
            now = Mathf.MoveTowards(now, Mathf.Clamp(ask, -power, power), seconds / change);
        }
        public int Left { get { return lost.Count(x => !x); } }
        /// <summary>A torpedo at the stern takes the propeller nearest to it.</summary>
        public void Lose(Vector3 at) { int best = -1; for (int i = 0; i < screws.Length; i++) if (!lost[i] && (best < 0 || (screws[i] - at).sqrMagnitude < (screws[best] - at).sqrMagnitude)) best = i; if (best >= 0) lost[best] = true; }

        /// <summary>Gives every propeller's push: where, and kN along the ship. up and height as in WaterState; speed: of the ship, forward.</summary>
        public void Push(Vector3 up, float height, float speed, float density, Action<Vector3, float> add)
        {
            thrust = 0; if (now == 0) return;
            for (int i = 0; i < screws.Length; i++)
            {
                if (lost[i]) continue; Vector3 at = screws[i];
                float deep = -(Vector3.Dot(at, up) + height) / (wide / 2), share = Mathf.Clamp((deep + 1) / 2, 0, 1);       // of the disc that is in the water
                if (share <= 0) continue;
                float push = Mathf.Sign(now) * (float)ShipFigures.Thrust(Mathf.Abs(now) * horsepower * .7457f / screws.Length * share, speed * Mathf.Sign(now), Mathf.PI / 4 * wide * wide * share, density);
                thrust += push; add(at, push);
            }
        }

        /// <summary>How much more the rudder gets from the water that the propellers throw at it.</summary>
        public float Wash(float speed, float density) { return (float)ShipFigures.Wash(thrust, speed, Mathf.Max(1, Left) * Mathf.PI / 4 * wide * wide, density); }
    }
}
