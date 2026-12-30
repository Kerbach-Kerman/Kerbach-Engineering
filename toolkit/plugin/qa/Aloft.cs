// Takes a craft from the runway up into the air, level and heading east over the sea, and holds it there as if on a string.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace KerbachQA
{
    public static class Aloft
    {
        // along: metres to the east on the way up, negative to the west, where land is
        // free: parts that may move on their joints and fall, such as bombs
        public static IEnumerator Lift(Vessel vessel, float height, float pitch, Func<Part, bool> free, Report.Result result, Action alive, float bank = 0, float along = 3000)
        {
            CelestialBody body = vessel.mainBody;
            double latitude = vessel.latitude, longitude = vessel.longitude, from = vessel.altitude, east = along / (body.Radius * Math.PI / 180);
            const int steps = 150;
            int parts = vessel.parts.Count;
            // a jump of 100 m looks like a crash to KSP when the ground lies in between, and like great speed to its heat
            // (its own switch, bypass, did not help; KSPCommunityFixes has its own version of that code)
            bool heat = CheatOptions.IgnoreMaxTemperature;
            CheatOptions.IgnoreMaxTemperature = true;
            List<CollisionEnhancer> guards = vessel.parts.SelectMany(p => p.GetComponents<CollisionEnhancer>()).Where(g => g.enabled).ToList();
            foreach (CollisionEnhancer g in guards) g.enabled = false;
            try
            {
            for (int i = 1; i <= steps; i++)
            {
                alive();
                if (vessel == null || vessel.state == Vessel.State.DEAD) { result.Fail("test: the craft broke up on its way up"); yield break; }
                // first up, clear of the hills, then along
                double t = i / (double)steps, high = Math.Min(1, t * 2), far = Math.Max(0, t * 2 - 1);
                vessel.IgnoreGForces(10);
                vessel.SetRotation(Level(vessel, pitch, bank));
                vessel.SetPosition(body.GetWorldSurfacePosition(latitude, longitude + far * east, from + high * height));
                Still(vessel);
                yield return new WaitForFixedUpdate();
            }
            vessel.Landed = false;
            foreach (Part p in vessel.parts) if (p.rb != null && (free == null || !free(p))) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            }
            finally
            {
                CheatOptions.IgnoreMaxTemperature = heat;
                foreach (CollisionEnhancer g in guards) if (g != null) { Reach.Set(g, "lastPos", g.transform.position); g.enabled = true; }
            }
            if (vessel == null || vessel.parts.Count != parts) { result.Fail("test: parts were lost on the way up; left: " + (vessel == null ? "none" : string.Join(", ", vessel.parts.Select(p => p.partInfo.name).ToArray()))); yield break; }
            result.Notes.Add(string.Format("held {0:0} m up", vessel.altitude));
        }

        public static void Release(Vessel vessel, float speed)
        {
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.constraints = RigidbodyConstraints.None;
            vessel.IgnoreGForces(20);
            Still(vessel);
            vessel.SetWorldVelocity(vessel.ReferenceTransform.up * speed);
        }

        // back to level flight, nose to the east
        public static void Straighten(Vessel vessel)
        {
            Quaternion level = Level(vessel, 0, 0);
            if (Quaternion.Angle(level, vessel.transform.rotation) > .2f) vessel.SetRotation(level);
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }

        static void Still(Vessel vessel)
        {
            vessel.SetWorldVelocity(Vector3d.zero);
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }

        // nose +y to the east and up by pitch degrees, roof -z up; bank in degrees
        static Quaternion Level(Vessel vessel, float pitch, float bank)
        {
            Vector3 up = vessel.upAxis, north = Vector3.ProjectOnPlane(vessel.mainBody.transform.up, up).normalized, east = Vector3.Cross(up, north);
            float a = pitch * Mathf.Deg2Rad;
            Quaternion level = Quaternion.LookRotation(-(up * Mathf.Cos(a) - east * Mathf.Sin(a)), east * Mathf.Cos(a) + up * Mathf.Sin(a));
            return Quaternion.AngleAxis(bank, level * Vector3.up) * level;
        }
    }
}
