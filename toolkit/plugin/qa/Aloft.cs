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
        // steps: how many jumps; exact: every part goes to its own place on the craft at every jump. Without it KSP left a guided bomb a jump behind and its joint broke.
        public static IEnumerator Lift(Vessel vessel, float height, float pitch, Func<Part, bool> free, Report.Result result, Action alive, float bank = 0, float along = 3000, int steps = 150, bool exact = false)
        {
            CelestialBody body = vessel.mainBody;
            double latitude = vessel.latitude, longitude = vessel.longitude, from = vessel.altitude, east = along / (body.Radius * Math.PI / 180);
            int parts = vessel.parts.Count;
            // a jump of 100 m looks like a crash to KSP when the ground lies in between, and like great speed to its heat
            // (its own switch, bypass, did not help; KSPCommunityFixes has its own version of that code)
            bool heat = CheatOptions.IgnoreMaxTemperature;
            CheatOptions.IgnoreMaxTemperature = true;
            List<CollisionEnhancer> guards = vessel.parts.SelectMany(p => p.GetComponents<CollisionEnhancer>()).Where(g => g.enabled).ToList();
            foreach (CollisionEnhancer g in guards) g.enabled = false;
            List<PartJoint> joints = exact ? vessel.parts.Select(p => p.attachJoint).Where(j => j != null).ToList() : new List<PartJoint>();
            foreach (PartJoint j in joints) j.SetUnbreakable(true, false);
            float worst = 0;
            string off = "";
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
                Vector3d place = body.GetWorldSurfacePosition(latitude, longitude + far * east, from + high * height);
                if (exact) vessel.SetPosition(place, true); else vessel.SetPosition(place);
                Still(vessel);
                if (exact) Cool(vessel);
                yield return new WaitForFixedUpdate();
                if (exact && vessel != null) foreach (Part p in vessel.parts)
                {
                    float strays = (p.transform.position - (vessel.vesselTransform.position + vessel.vesselTransform.rotation * p.orgPos)).magnitude;
                    if (strays > worst) { worst = strays; off = string.Format("{0} strayed {1:0.00} m at jump {2} (significance {3}, moves with {4})", p.partInfo.name, strays, i, p.physicalSignificance, p.transform.parent == null ? "nothing" : p.transform.parent.name); }
                }
            }
            vessel.Landed = false;
            foreach (Part p in vessel.parts) if (p.rb != null && (free == null || !free(p))) p.rb.constraints = RigidbodyConstraints.FreezeAll;
            for (int i = 0; i < 10; i++) yield return new WaitForFixedUpdate();
            }
            finally
            {
                CheatOptions.IgnoreMaxTemperature = heat;
                foreach (PartJoint j in joints) if (j != null) j.SetUnbreakable(false, false);
                if (worst > .05f) result.Notes.Add("test: on the way up " + off);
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
            Go(vessel, vessel.ReferenceTransform.up * speed);
        }

        // back to level flight, nose to the east
        public static void Straighten(Vessel vessel)
        {
            Quaternion level = Level(vessel, 0, 0);
            if (Quaternion.Angle(level, vessel.transform.rotation) > .2f) vessel.SetRotation(level);
            foreach (Part p in vessel.parts) if (p.rb != null) p.rb.angularVelocity = Vector3.zero;
        }

        // A true speed over the ground. Above 750 m/s KSP moves the world past the craft instead (Krakensbane) and SetWorldVelocity sets only the rest:
        // one jerk of a joint on the way up was enough, and the craft that seemed to stand still flew on at that speed until it burnt or broke.
        public static void Go(Vessel vessel, Vector3d speed) { vessel.SetWorldVelocity(speed - Krakensbane.GetFrameVelocity()); }

        // the jumps look like a flight at 1000 m/s, which leaves the skin glowing when they end
        public static void Cool(Vessel vessel)
        {
            foreach (Part p in vessel.parts) p.temperature = p.skinTemperature = p.skinUnexposedTemperature = 280;
        }

        internal static void Still(Vessel vessel)
        {
            Go(vessel, Vector3d.zero);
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
