// The sums behind a track, without KSP: what one track pushes at each of its road wheels. Metres, seconds, tonnes, kilonewtons, as in KSP.
using UnityEngine;

namespace KerbachEngineering
{
    public class TrackDrive
    {
        public float maxSpeed = 12, kilowatts = 240, pull = .55f;   // m/s; at the sprockets of both tracks; largest pull of both tracks as a share of the weight
        public float belt;                                          // m/s, a result: the track's own speed over the ground
        public float turnRate = 35;                                 // degrees a second on the spot
        public float along = .9f, across = .5f, rolling = .034f;     // friction with the ground
        public float sink = .1f;                                    // how far the springs give under the craft's weight

        public class Wheel
        {
            public bool grounded, held;     // held: parked, on its own spring to the spot where it stopped
            public float squeeze;           // m
            public Vector3 normal, speed;   // of the ground; of the craft over the ground at this wheel
            public Vector3 off;             // where it stands now, seen from the spot where it was parked
            public float load;              // kN, a result
            public Vector3 force;           // kN, a result
        }

        // mass: of the craft; wheels: on all its tracks; gravity: m/s2 now (KSP lets it grow slowly after loading)
        // offset: metres of this track to the right of the craft's middle; speed: the craft's, forward
        // throttle -1..1, steer -1..1 with + to the left; brake: hold still
        public void Work(Wheel[] own, int wheels, float mass, float gravity, float dt, Vector3 forward, Vector3 up, float offset, float speed, float throttle, float steer, bool brake)
        {
            float share = mass / wheels, stiff = share * 9.81f / sink, damp = 1.2f * Mathf.Sqrt(stiff * share), total = 0, power = kilowatts / Mathf.Max(.1f, mass), top = throttle * speed < 0 || throttle >= 0 ? maxSpeed : maxSpeed * .35f; belt = 0;
            // BDArmory's ground pilot brakes at the smallest speed backwards, and would stand there at full throttle: a driver who gives gas lets go of the brake
            if (brake && Mathf.Abs(throttle) > .5f && Mathf.Abs(speed) < 1.5f) brake = false;
            foreach (Wheel w in own)
            {
                w.load = 0; w.force = Vector3.zero;
                if (!w.grounded) continue;
                w.load = Mathf.Clamp(stiff * w.squeeze * Mathf.Min(1, gravity / 9.81f) - damp * Vector3.Dot(w.speed, w.normal), 0, 8 * share * 9.81f);
                total += w.load;
                belt += w.load * Vector3.Dot(w.speed, forward);
            }
            if (total <= 0) return;
            belt /= total;

            float tracks = wheels / (float)own.Length, weight = mass * gravity / tracks, part = mass / tracks;
            bool park = brake && Mathf.Abs(speed) < .4f && Mathf.Abs(belt) < .4f;
            float drive;
            if (brake) drive = -Mathf.Clamp(belt * part * .3f / dt, -along * weight, along * weight);
            else
            {
                drive = throttle * Mathf.Min(pull * weight, power * part / Mathf.Max(.1f, Mathf.Abs(belt)));
                if (throttle * speed > 0) drive *= Mathf.Clamp01(top * Mathf.Abs(throttle) + 1 - Mathf.Abs(speed));
                drive -= Mathf.Clamp(belt * part * .3f / dt, -rolling * weight, rolling * weight);
                // the two tracks are geared together: steering sets how much faster one runs than the other, and without it they run alike
                float wanted = speed + steer * turnRate * Mathf.Deg2Rad * offset;
                drive += Mathf.Clamp((wanted - belt) * part * 20, -along * weight, along * weight);
            }
            foreach (Wheel w in own)
            {
                if (w.load <= 0) { w.held = false; continue; }
                float most = along * w.load, m = w.load / Mathf.Max(1, gravity);
                Vector3 ahead = Vector3.ProjectOnPlane(forward, w.normal).normalized, side = Vector3.Cross(w.normal, ahead);
                Vector3 push;
                if (park)
                {
                    // springs to the spot where it stopped; when they pull harder than friction allows, it slides and takes a new spot
                    push = -(w.off * 60 + w.speed * 15) * m;
                    push -= w.normal * Vector3.Dot(push, w.normal);
                    w.held = push.magnitude < most;
                    if (!w.held) push *= most / push.magnitude;
                }
                else
                {
                    w.held = false;
                    float a = Mathf.Clamp(drive * w.load / total, -most, most), free = Mathf.Sqrt(Mathf.Max(0, 1 - a * a / (most * most)));
                    float limit = across * w.load * Mathf.Max(.4f, free), slide = Vector3.Dot(w.speed, side);
                    push = ahead * a - side * Mathf.Clamp(slide * m * .4f / dt, -limit, limit);
                }
                w.force = w.normal * w.load + push;
            }
        }
    }
}
