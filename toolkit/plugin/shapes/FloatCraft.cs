// The craft on its floats, for the float's window: how much they lift, how deep it will lie, and where its weight is over the step.
using System.Collections.Generic;
using KerbachEngineering.Water;
using UnityEngine;

namespace KerbachEngineering
{
    static class FloatCraft
    {
        public static readonly List<KerbachProceduralFloat> all = new List<KerbachProceduralFloat>(), every = new List<KerbachProceduralFloat>();      // one of each symmetry group; every single one
        public static float weight, lift;                   // t; t of water the floats push aside when they are just under
        public static float under;                          // metres the middle of the float shown is under the water
        public static float ahead, above;                   // the craft's centre of mass before that float's step, and over its keel
        public static bool swims;

        public static void Look(KerbachProceduralFloat target)
        {
            all.Clear(); every.Clear(); swims = false;
            if (EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            Vector3 middle = Vector3.zero; weight = lift = 0;
            foreach (Part part in EditorLogic.fetch.ship.parts)
            {
                float mass = part.mass + part.GetResourceMass();
                weight += mass; middle += part.transform.TransformPoint(part.CoMOffset) * mass;
                var module = part.Modules.GetModule<KerbachProceduralFloat>();
                if (module == null || module.Shape == null) continue;
                every.Add(module); lift += module.Hull.volume;
                if (!all.Exists(m => m.part.symmetryCounterparts.Contains(part))) all.Add(module);
            }
            if (target == null || !every.Contains(target) || weight <= 0) return;
            middle /= weight;
            Vector3 up = KerbachLandingGear.CraftUp, forward = KerbachLandingGear.CraftForward;
            Transform t = target.HullFrame;
            ahead = Vector3.Dot(middle - t.TransformPoint(new Vector3(0, target.Shape.stepAt, 0)), forward);
            above = Vector3.Dot(middle - t.position, up) + target.height / 2;
            // how deep the craft lies, all floats together, kept level
            float low = float.MaxValue, high = float.MinValue;
            foreach (KerbachProceduralFloat f in every) { float h = Vector3.Dot(f.HullFrame.position, up); low = Mathf.Min(low, h - f.length); high = Mathf.Max(high, h + f.length); }
            swims = lift > weight && target.far < .01f;
            if (!swims) return;
            for (int i = 0; i < 14; i++)
            {
                float water = (low + high) / 2, holds = 0;
                foreach (KerbachProceduralFloat f in every)
                {
                    Transform at = f.HullFrame;
                    f.Hull.Push(new WaterState { up = at.InverseTransformDirection(up), height = Vector3.Dot(at.position, up) - water, gravity = 9.81f, density = 1, step = .02f, mass = weight }, still);
                    holds += still.volume;
                }
                if (holds < weight) low = water; else high = water;
            }
            under = (low + high) / 2 - Vector3.Dot(t.position, up);
        }
        static readonly WaterForce still = new WaterForce();
    }
}
