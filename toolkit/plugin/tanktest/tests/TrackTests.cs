// A 20 t block on two tracks, driven outside KSP: does it stand, drive, steer, turn on the spot, stop, and hold on a slope?
// Two rigid tracks on one body; gravity and flat ground tilted by "slope". Same 50 steps a second as KSP.
using System;
using System.Linq;
using UnityEngine;
using KerbachTankTest;

static class TrackTests
{
    const float Dt = .02f, Mass = 20, Side = 1.13f, Rest = .45f, Travel = .15f, Length = 3.8f, G = 9.81f;
    const int N = 6;
    static int failed;

    class Block
    {
        public Vector3 at, speed, spin, x = new Vector3(1, 0, 0), y = new Vector3(0, 1, 0), z = new Vector3(0, 0, 1);  // right, up, forward
        public readonly TrackDrive drive = new TrackDrive { sink = Travel };
        readonly TrackDrive.Wheel[][] w = { Make(), Make() };
        readonly Vector3[,] spot = new Vector3[2, N];
        readonly Vector3 pull;
        public Block(float slope) { float a = slope * Mathf.Deg2Rad; pull = new Vector3(0, -Mathf.Cos(a), -Mathf.Sin(a)) * G; at = new Vector3(0, Rest, 0); }
        static TrackDrive.Wheel[] Make() { return Enumerable.Range(0, N).Select(i => new TrackDrive.Wheel()).ToArray(); }

        public void Step(float throttle, float steer, bool brake)
        {
            Vector3 force = pull * Mass, torque = Vector3.zero;
            // KSP moves everything after all forces are known, so both tracks see the same state
            for (int s = 0; s < 2; s++)
            {
                float side = s == 0 ? -Side : Side;
                for (int i = 0; i < N; i++)
                {
                    TrackDrive.Wheel k = w[s][i];
                    Vector3 hub = at + x * side + z * (Length * (i / (N - 1f) - .5f));
                    float far = hub.y / y.y;
                    k.grounded = far < Rest + Travel;
                    if (!k.grounded) { k.held = false; k.squeeze = 0; continue; }
                    Vector3 p = hub - y * far;
                    k.squeeze = Rest + Travel - far; k.normal = new Vector3(0, 1, 0);
                    k.speed = speed + Vector3.Cross(spin, p - at);
                    if (!k.held) spot[s, i] = p;
                    k.off = p - spot[s, i];
                }
                drive.Work(w[s], 2 * N, Mass, G, Dt, z, y, side, Vector3.Dot(speed, z), throttle, steer, brake);
                for (int i = 0; i < N; i++) if (w[s][i].load > 0)
                {
                    Vector3 p = at + x * side + z * (Length * (i / (N - 1f) - .5f)) - y * (Rest + Travel - w[s][i].squeeze);
                    force += w[s][i].force; torque += Vector3.Cross(p - at, w[s][i].force);
                }
            }
            speed += force / Mass * Dt; at += speed * Dt;
            // a block of 5.2 x 2.7 x 1.4 m
            Vector3 t = new Vector3(Vector3.Dot(torque, x) / (Mass * 2.42f), Vector3.Dot(torque, y) / (Mass * 2.86f), Vector3.Dot(torque, z) / (Mass * .77f));
            spin += (x * t.x + y * t.y + z * t.z) * Dt;
            foreach (int i in new[] { 0 }) { x += Vector3.Cross(spin, x) * Dt; y += Vector3.Cross(spin, y) * Dt; z += Vector3.Cross(spin, z) * Dt; }
            z = z.normalized; x = Vector3.Cross(y, z).normalized; y = Vector3.Cross(z, x);
        }
        public void For(float seconds, float throttle, float steer, bool brake) { for (float t = 0; t < seconds; t += Dt) Step(throttle, steer, brake); }
        public float Heading { get { return Mathf.Atan2(z.x, z.z) * Mathf.Rad2Deg; } }
    }

    static void Check(string what, bool ok, string found) { Console.WriteLine((ok ? "ok    " : "WRONG ") + what + ": " + found); if (!ok) failed++; }

    static int Main()
    {
        var b = new Block(0); b.For(5, 0, 0, true); Vector3 p = b.at; b.For(20, 0, 0, true);
        Check("stands still", (b.at - p).magnitude < .005f && Mathf.Abs(b.at.y - Rest) < .02f, string.Format("moved {0:0.0000} m, middle {1:0.000} m up", (b.at - p).magnitude, b.at.y));

        b = new Block(0); b.at.y += .4f; float top = 0; b.For(1, 0, 0, true); for (int i = 0; i < 200; i++) { b.Step(0, 0, true); top = Mathf.Max(top, b.at.y); }
        Check("dropped from 0.4 m", top < Rest + .1f, string.Format("bounced to {0:0.00} m, rest is {1:0.00}", top, Rest));

        b = new Block(0); b.For(5, 1, 0, false); float five = b.speed.z; b.For(15, 1, 0, false);
        Check("drives", b.speed.z > 9 && b.speed.z < 13.1f, string.Format("{0:0.0} m/s after 5 s, {1:0.0} after 20 s", five, b.speed.z));
        Check("straight", Mathf.Abs(b.Heading) < .5f && Mathf.Abs(b.at.x) < .5f, string.Format("{0:0.00} degrees, {1:0.00} m aside", b.Heading, b.at.x));
        float h = b.Heading; b.For(2, 1, .5f, false);
        Check("steers left at speed", b.Heading < h - 10, string.Format("turned {0:0.0} degrees in 2 s, {1:0.0} m/s left, up is {2:0.00}", b.Heading - h, b.speed.magnitude, b.y.y));
        p = b.at; float s = b.speed.magnitude; int n = 0; while (b.speed.magnitude > .05f && n++ < 1000) b.Step(0, 0, true);
        Check("stops", n < 300, string.Format("from {0:0.0} m/s in {1:0.0} s and {2:0.0} m", s, n * Dt, (b.at - p).magnitude));

        b = new Block(0); b.For(2, 0, 0, false); p = b.at; b.For(1, 0, -1, false); h = b.Heading; b.For(2, 0, -1, false);
        Check("turns right on the spot", b.Heading - h > 40 && (b.at - p).magnitude < .5f, string.Format("{0:0.0} degrees a second, moved {1:0.00} m", (b.Heading - h) / 2, (b.at - p).magnitude));

        b = new Block(0); b.For(6, -1, 0, false);
        Check("reverses", b.speed.z < -4 && Mathf.Abs(b.Heading) < 1, string.Format("{0:0.0} m/s", b.speed.z));

        foreach (float slope in new[] { 10f, 25f })
        {
            b = new Block(slope); b.For(5, 0, 0, true); p = b.at; b.For(20, 0, 0, true);
            Check("parked on " + slope + " degrees", (b.at - p).magnitude < .05f, string.Format("moved {0:0.000} m in 20 s", (b.at - p).magnitude));
            b = new Block(slope); b.For(15, 1, 0, false);
            Check("climbs " + slope + " degrees", b.speed.z > 1.5f, string.Format("{0:0.0} m/s", b.speed.z));
        }
        return failed;
    }
}
