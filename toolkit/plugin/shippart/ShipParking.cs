// Every craft that stands still on the flight deck with its brakes on is lashed down (Lashing.cs). Brakes off, and it is free at once.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachShipParking : PartModule
    {
        [KSPField] public float still = .3f, wait = 1;                       // m/s over the deck at most, for so many seconds, before it is lashed
        [KSPField(guiActive = true, guiName = "Lashed on deck")] public string shown = "none";
        public bool off;                                                     // for the tests: no lashings

        class Spot { public float Calm; public bool Held; public Dictionary<Part, Vector3> At = new Dictionary<Part, Vector3>(); }
        readonly Dictionary<Vessel, Spot> spots = new Dictionary<Vessel, Spot>(); KerbachShip ship;

        public int Count { get { return spots.Values.Count(s => s.Held); } }
        public bool Holds(Vessel v) { Spot s; return v != null && spots.TryGetValue(v, out s) && s.Held; }
        public override void OnStart(StartState state) { ship = part.FindModuleImplementing<KerbachShip>(); if (HighLogic.LoadedSceneIsFlight) StartCoroutine(Quiet()); }
        IEnumerator Quiet() { yield return null; if (ship != null && ship.Body != null && !ship.FlightDeck) Fields["shown"].guiActive = enabled = false; }      // no flight deck, nothing to lash
        public void Free(Vessel v) { spots.Remove(v); }

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || ship == null || ship.HullFrame == null || vessel == null || vessel.packed || part.rb == null) return;
            foreach (Vessel gone in spots.Keys.Where(v => v == null || v.state == Vessel.State.DEAD || !v.loaded || v.packed).ToList()) spots.Remove(gone);
            foreach (Vessel v in FlightGlobals.VesselsLoaded)
            {
                if (v == null || v == vessel || v.packed || v.rootPart == null || v.rootPart.rb == null) continue;
                if (off || !v.ActionGroups[KSPActionGroup.Brakes] || !ship.OnDeck(v)) { spots.Remove(v); continue; }
                Spot s; if (!spots.TryGetValue(v, out s)) spots[v] = s = new Spot();
                if (!s.Held)
                {
                    s.Calm = (v.rootPart.rb.velocity - part.rb.GetPointVelocity(v.rootPart.rb.worldCenterOfMass)).magnitude < still ? s.Calm + TimeWarp.fixedDeltaTime : 0; if (s.Calm < wait) continue;
                    s.Held = true; s.At.Clear(); foreach (Part p in v.parts) if (p.rb != null) s.At[p] = Place(p);
                }
                Hold(v, s);
            }
            shown = Count == 0 ? "none" : Count + " aircraft";
        }

        Vector3 Place(Part p) { return ship.HullFrame.InverseTransformPoint(p.rb.worldCenterOfMass); }

        void Hold(Vessel v, Spot s)
        {
            Transform f = ship.HullFrame; float mass = 0; Vector3 off = Vector3.zero;
            foreach (Part p in v.parts)
            {
                Vector3 at; if (p == null || p.rb == null || !s.At.TryGetValue(p, out at)) continue; Vector3 gap = Place(p) - at;
                p.AddForce((Vector3d)(f.TransformDirection(Lashing.Pull(gap, f.InverseTransformDirection(p.rb.velocity - part.rb.GetPointVelocity(p.rb.worldCenterOfMass)))) * p.rb.mass));
                mass += p.rb.mass; off += gap * p.rb.mass;
            }
            if (mass <= 0 || Lashing.Parted(off / mass)) { spots.Remove(v); Debug.Log("[KerbachShips] the lashings of " + v.vesselName + " parted"); }
        }
    }
}
