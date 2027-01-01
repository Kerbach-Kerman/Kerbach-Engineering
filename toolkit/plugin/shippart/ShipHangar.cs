// Takes an aircraft that stands on deck below, as lines in the ship's own saved data, and brings it back onto the moving, leaning deck.
// It is written down the way KSP writes a craft into a saved game. Below deck it costs no parts and no physics; the ship carries its weight.
// Went below and came back whole five times in KSP as part of ../shiptest. Size of lifts and hangar come from the ship's design here.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachShipHangar : PartModule, IPartMassModifier
    {
        // her largest lift, the hangar's height and the floor that is left, as the designer's window counts them
        ShipDesign D { get { return ship.Made; } } float LiftWide { get { return (float)D.lsz * .9f; } } float LiftLong { get { return (float)D.lsz + (D.le > 0 ? 3 : .4f); } }
        float Floor { get { return (float)ship.Figures.roomH - below.Sum(b => b.Note.Floor); } }
        [KSPField(guiActive = true, guiName = "Next from below")] public string nextText = "none";
        int next; int burnt;
        [KSPField(guiActive = true, guiName = "Below deck")] public string shown = "empty";

        class Below { public Stowed Note; public ConfigNode Craft; }
        readonly List<Below> below = new List<Below>();
        KerbachShip ship;

        // for the tests
        public int Count { get { return below.Count; } }
        public string Problem = "";                                     // why the last order was not carried out
        public bool Busy; public Vessel Brought; public float Woke, Ran;   // seconds until KSP had hold of it; metres the ship ran meanwhile
        public float Stored { get { return below.Sum(b => b.Note.tons); } }

        public float GetModuleMass(float defaultMass, ModifierStagingSituation sit) { return ship == null || ship.Figures == null ? Stored : Mathf.Max(0, Stored - (float)ship.Figures.planes); }      // the aircraft she is designed for are in her own weight already
        public ModifierChangeWhen GetModuleMassChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }

        public override void OnSave(ConfigNode node)
        {
            foreach (Below b in below)
            {
                ConfigNode n = node.AddNode("STOWED"); foreach (var line in b.Note.Write()) n.AddValue(line.Key, line.Value);
                n.AddNode("VESSEL", b.Craft.CreateCopy());
            }
        }
        public override void OnLoad(ConfigNode node)
        {
            if (!HighLogic.LoadedSceneIsFlight && !node.HasNode("STOWED")) return;
            below.Clear(); foreach (ConfigNode n in node.GetNodes("STOWED")) { ConfigNode n0 = n; below.Add(new Below { Note = Stowed.Read(w => n0.GetValue(w)), Craft = n.GetNode("VESSEL").CreateCopy() }); }
        }
        public override void OnStart(StartState state)
        {
            ship = part.FindModuleImplementing<KerbachShip>(); Show(); if (!HighLogic.LoadedSceneIsFlight) return; StartCoroutine(Quiet());
            // KSP finds these kerbals in no craft when it loads the game and would send them home, free to board another
            foreach (Below b in below) Aboard(b.Note, ProtoCrewMember.RosterStatus.Assigned);
        }
        // a ship without a flight deck shows none of this. A frame later: the ship's own module may start after this one
        IEnumerator Quiet()
        {
            yield return null; if (ship == null || ship.Body == null || ship.FlightDeck) yield break;
            foreach (string f in new[] { "shown", "nextText" }) Fields[f].guiActive = false; foreach (string e in new[] { "TakeEvent", "OtherEvent", "BringEvent" }) Events[e].guiActive = false;
        }
        static void Aboard(Stowed s, ProtoCrewMember.RosterStatus status)
        {
            foreach (string name in s.crew.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) { ProtoCrewMember c = HighLogic.CurrentGame.CrewRoster[name]; if (c != null) c.rosterStatus = status; }
        }
        void Show() { shown = below.Count == 0 ? "empty" : below.Count + " aircraft, " + Stored.ToString("0.0", CultureInfo.InvariantCulture) + " t: " + string.Join(", ", below.Select(b => b.Note.name).ToArray()); next = below.Count == 0 ? 0 : (next % below.Count + below.Count) % below.Count; nextText = below.Count == 0 ? "none" : below[next].Note.name; }

        // ---- taking it below

        [KSPEvent(guiActive = true, guiName = "Take the nearest aircraft on deck below")]
        public void TakeEvent()
        {
            Vessel v = FlightGlobals.Vessels.Where(x => x != null && x != vessel && x.loaded && !x.packed && ship.OnDeck(x)).OrderBy(x => (x.CoM - ship.HullFrame.position).magnitude).FirstOrDefault();
            if (v == null) Problem = "no aircraft stands on deck"; else Take(v);
            if (Problem != "") ScreenMessages.PostScreenMessage("Can't take it below: " + Problem, 5, ScreenMessageStyle.UPPER_CENTER);
        }

        /// <summary>Writes the craft down and takes it out of the world. False: nothing was changed, and Problem says why.</summary>
        public bool Take(Vessel v)
        {
            Problem = ""; Transform f = ship.HullFrame;
            if (Busy) Problem = "the lift is busy";
            else if (v == null || !v.loaded || v.packed || !ship.OnDeck(v)) Problem = "it is not on deck";
            else if ((v.rootPart.rb.velocity - part.rb.GetPointVelocity(v.CoM)).magnitude > .5f) Problem = "it is still moving";
            if (Problem != "") return false;
            var s = new Stowed { name = v.vesselName, tons = v.GetTotalMass(), crew = string.Join(",", v.GetVesselCrew().Select(c => c.name).ToArray()) };
            s.Stands(f.InverseTransformPoint(v.vesselTransform.position), f.InverseTransformDirection(v.vesselTransform.up), f.InverseTransformDirection(v.vesselTransform.forward), ship.deck);
            s.size = Size(v); Problem = Stowed.Refused(s.size, s.tons, Floor, LiftWide, LiftLong, (float)D.hh, (float)ship.Figures.liftCap) ?? ""; if (Problem != "") return false;
            // the player looks at it: the view goes to the ship first
            if (FlightGlobals.ActiveVessel == v) FlightGlobals.ForceSetActiveVessel(vessel);
            var node = new ConfigNode("VESSEL"); v.BackupVessel().Save(node);
            if (node.GetNodes("PART").Length != v.parts.Count) { Problem = "KSP wrote down " + node.GetNodes("PART").Length + " of its " + v.parts.Count + " parts"; return false; }
            below.Add(new Below { Note = s, Craft = node });
            // out of their seats before the craft goes, or KSP would count them as killed
            foreach (Part p in v.parts) foreach (ProtoCrewMember c in p.protoModuleCrew.ToList()) p.RemoveCrewmember(c);
            Aboard(s, ProtoCrewMember.RosterStatus.Assigned); v.Die(); Show();
            Debug.Log("[KerbachShips] " + s.name + " taken below, " + s.tons.ToString("0.00") + " t"); return true;
        }

        // the box round its collision shapes along its own axes, as it stands
        static Vector3 Size(Vessel v)
        {
            Transform t = v.ReferenceTransform; Vector3 low = new Vector3(999, 999, 999), high = new Vector3(-999, -999, -999);
            foreach (Collider c in v.parts.SelectMany(p => p.GetComponentsInChildren<Collider>()))
            {
                if (!c.enabled || c.isTrigger) continue; var mesh = c as MeshCollider; Bounds b = mesh != null && mesh.sharedMesh != null ? mesh.sharedMesh.bounds : c.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)), p = t.InverseTransformPoint(mesh != null && mesh.sharedMesh != null ? c.transform.TransformPoint(corner) : corner);
                    low = Vector3.Min(low, p); high = Vector3.Max(high, p);
                }
            }
            return high - low;
        }

        // ---- bringing it back

        [KSPEvent(guiActive = true, guiName = "Choose another from below")]
        public void OtherEvent() { next++; Show(); }

        [KSPEvent(guiActive = true, guiName = "Bring it on deck")]
        public void BringEvent() { Problem = ""; if (below.Count == 0) Problem = "nothing is below"; else if (Busy) Problem = "the lift is busy"; else { Vector2 at; if (Spot(below[next].Note, out at)) Bring(next, at.x, at.y); else Problem = "no lift is free, and no other place on deck"; } if (Problem != "") ScreenMessages.PostScreenMessage("Can't bring it up: " + Problem, 5, ScreenMessageStyle.UPPER_CENTER); }

        /// <summary>Puts number i on this place of the deck, metres to starboard and ahead of her middle. Busy is true until it stands by itself; Brought is the craft.</summary>
        public bool Bring(int i, float x, float y)
        {
            Problem = ""; Brought = null;
            if (Busy) Problem = "the lift is busy"; else if (i < 0 || i >= below.Count) Problem = "nothing is below"; else if (!Free(below[i].Note, x, y)) Problem = "something stands there";
            if (Problem != "") return false;
            Busy = true; StartCoroutine(Up(below[i], x, y)); return true;
        }

        // beside the lifts first, then any free place along the middle line from ahead to astern
        bool Spot(Stowed s, out Vector2 at)
        {
            var b = (ShipBody)ship.Body; foreach (Vector3 l in b.lifts.Where(l => b.Over(l.x, l.y))) { at = new Vector2(l.x, l.y); if (Free(s, at.x, at.y)) return true; }
            for (float y = ship.length * .38f; y > -ship.length * .42f; y -= 6) { at = new Vector2(0, y); if (b.Over(0, y) && Free(s, 0, y)) return true; } at = Vector2.zero; return false;
        }

        // the fire takes aircraft below one by one, as large a share as the ship counts; their crews get out
        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || ship == null || ship.Body == null || Busy) return; if (ship.lost <= 0) { burnt = 0; return; } if (below.Count == 0) return;
            if (burnt >= Mathf.FloorToInt(ship.lost * (below.Count + burnt) + .001f)) return;
            Below gone = below[below.Count - 1]; below.Remove(gone); burnt++; Aboard(gone.Note, ProtoCrewMember.RosterStatus.Available); Show(); ScreenMessages.PostScreenMessage(gone.Note.name + " burns in the hangar", 5, ScreenMessageStyle.UPPER_CENTER); Debug.Log("[KerbachShips] " + gone.Note.name + " burnt in the hangar");
        }

        bool Free(Stowed s, float x, float y)
        {
            Transform f = ship.HullFrame; var half = new Vector3(s.size.x / 2, s.size.y / 2, s.size.z / 2 - .15f);
            return !Physics.OverlapBox(f.TransformPoint(new Vector3(x, y, -(ship.deck + .3f + half.z))), half, f.rotation).Any(c => !c.isTrigger && c.GetComponentInParent<Part>() != part);
        }

        const int Held = 25;                                    // physics steps it is held on its place, half a second, while joints and wheels settle. ESTIMATE
        const float Clear = .03f, Above = 60;                   // m over the deck when let go; m over the deck while KSP makes it, where nothing is in the way

        IEnumerator Up(Below b, float x, float y)
        {
            Transform f = ship.HullFrame; CelestialBody body = vessel.mainBody; Vector3 place = b.Note.Place(x, y, ship.deck, Clear), high = place + new Vector3(0, 0, -Above); float began = Time.time;
            ConfigNode node = b.Craft.CreateCopy(); Vector3d at = f.TransformPoint(high); Quaternion turn = Lies(f, b.Note);
            // as BDArmory's spawner makes a craft: written down as landed at a place in the air, and told right after that it is not, before KSP sets it on the ground
            node.SetValue("sit", "LANDED", true); node.SetValue("landed", "True", true); node.SetValue("splashed", "False", true); node.SetValue("skipGroundPositioning", "True", true);
            node.SetValue("lat", body.GetLatitude(at).ToString("R", CultureInfo.InvariantCulture), true); node.SetValue("lon", body.GetLongitude(at).ToString("R", CultureInfo.InvariantCulture), true); node.SetValue("alt", body.GetAltitude(at).ToString("R", CultureInfo.InvariantCulture), true);
            Quaternion own = Quaternion.Inverse(body.bodyTransform.rotation) * turn; node.SetValue("rot", KSPUtil.WriteQuaternion(own), true);
            Vessel v = null;
            try { ProtoVessel made = HighLogic.CurrentGame.AddVessel(node); v = made == null ? null : made.vesselRef; } catch (Exception e) { Debug.LogException(e); }
            if (v == null) { Problem = "KSP could not make it"; Aboard(b.Note, ProtoCrewMember.RosterStatus.Assigned); Busy = false; yield break; }
            v.Landed = false; Vector3d from = body.GetRelSurfacePosition(f.position);
            while (v != null && (!v.loaded || v.packed || v.parts.Count == 0))
            {
                // given up: it is still below, so what KSP made of it goes again, and its crew with it back into the hangar
                if (Time.time - began > 20) { Problem = "KSP did not wake it in 20 s"; foreach (Part p in v.parts) foreach (ProtoCrewMember c in p.protoModuleCrew.ToList()) p.RemoveCrewmember(c); v.Die(); Aboard(b.Note, ProtoCrewMember.RosterStatus.Assigned); Busy = false; yield break; }
                yield return new WaitForFixedUpdate();
            }
            if (v == null) { Problem = "it vanished while KSP made it"; Aboard(b.Note, ProtoCrewMember.RosterStatus.Assigned); Busy = false; yield break; }
            Woke = Time.time - began; Ran = (float)(body.GetRelSurfacePosition(f.position) - from).magnitude;
            below.Remove(b); Show();                            // from here on it is a craft again and no longer the ship's weight
            v.ActionGroups.SetGroup(KSPActionGroup.Brakes, true);
            for (int i = 0; i < Held && v != null && v.state != Vessel.State.DEAD; i++)
            {
                v.IgnoreGForces(20); v.SetRotation(Lies(f, b.Note)); v.SetPosition(f.TransformPoint(place));
                v.SetWorldVelocity(part.rb.GetPointVelocity(f.TransformPoint(place)));
                foreach (Part p in v.parts) if (p.rb != null) { p.rb.angularVelocity = part.rb.angularVelocity; p.rb.velocity = part.rb.GetPointVelocity(p.rb.worldCenterOfMass); }
                yield return new WaitForFixedUpdate();
            }
            if (v != null) Damaged(v, b.Craft);
            Brought = v; Busy = false; if (v == null) Problem = "it was lost on deck";
        }

        // BDArmory gives every part its full hit points whenever KSP makes a craft (HitpointTracker.SetupPrefab), so the hangar would repair it for nothing. Seen 2026-12-31: an engine went below with 615 and came back with 1025
        static void Damaged(Vessel v, ConfigNode craft)
        {
            ConfigNode[] parts = craft.GetNodes("PART"); if (parts.Length != v.parts.Count) return;
            for (int i = 0; i < parts.Length; i++)
            {
                var tracker = v.parts[i].FindModuleImplementing<BDArmory.Damage.HitpointTracker>(); ConfigNode saved = parts[i].GetNodes("MODULE").FirstOrDefault(m => m.GetValue("name") == "HitpointTracker"); float left;
                if (tracker != null && saved != null && float.TryParse(saved.GetValue("Hitpoints"), NumberStyles.Float, CultureInfo.InvariantCulture, out left) && left > 0) tracker.Hitpoints = Mathf.Min(left, tracker.GetMaxHitpoints());
            }
        }

        static Quaternion Lies(Transform f, Stowed s) { return Quaternion.LookRotation(f.TransformDirection(s.roof), f.TransformDirection(s.nose)); }

        public static List<string> Compare(List<string> before, Vessel v) { return Stowed.Differ(before, Tally(v)); }

        /// <summary>All that must come back as it was: parts, what is in their tanks and belts, hit points, side, crew.</summary>
        public static List<string> Tally(Vessel v)
        {
            var all = new List<string> { "parts = " + v.parts.Count, "crew = " + string.Join(",", v.GetVesselCrew().Select(c => c.name).OrderBy(n => n).ToArray()) };
            for (int i = 0; i < v.parts.Count; i++)
            {
                Part p = v.parts[i]; string who = p.partInfo.name + " " + p.craftID;
                foreach (PartResource r in p.Resources) if (r.resourceName != "ElectricCharge") all.Add(who + " " + r.resourceName + " = " + r.amount.ToString("R", CultureInfo.InvariantCulture));
                foreach (PartModule m in p.Modules)
                {
                    if (m.moduleName == "HitpointTracker") all.Add(who + " hit points = " + Convert.ToSingle(m.Fields.GetValue("Hitpoints")).ToString("R", CultureInfo.InvariantCulture));
                    if (m.moduleName == "MissileFire") all.Add(who + " team = " + m.Fields.GetValue("teamString"));
                }
            }
            return all;
        }
    }
}
