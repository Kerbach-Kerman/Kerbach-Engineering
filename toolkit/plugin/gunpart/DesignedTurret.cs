// The turret half of a designed gun: fills the frame Parts/turret_design.mu (gun_designer_parts.py) with the mount that TurretBuilder made, and gives BDArmory's own turret module
// its limits and speed. A ball's shell hangs under the transform that tilts, a dome's under the one that only turns, and a ball mount's socket stands still.
// KSP reads from the .cfg whether a part has a seat, so a turret with a gunner and a mount without one are two parts: kind.
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.WeaponMounts;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachDesignedGun
    {
        [KSPField] public int kind;                                         // GunFamily.Kind: 0 fixed guns, 1 a mount with nobody in it, 2 a turret with its gunner, 3 fixed guns with a loader, 4 a turret with both, 5 a ship's mount (DesignedMount.cs); the part's own
        [KSPField(isPersistant = true)] public string limits = "";          // the aim that the design allowed when the player last set the turret's sliders
        [KSPField] public string crew = "";                                 // where the gunner is seen from outside: read by KerbachCrew.dll
        [KSPField(isPersistant = true)] public int ringOn;                  // RingOn: how an open ring is mounted, which decides how its gunner's seat hangs
        [KSPField(isPersistant = true)] public float ringLean;              // on a side: where the aircraft's top is, degrees round the ring
        TurretModel turret;
        readonly Dictionary<string, Mesh> filled = new Dictionary<string, Mesh>();

        /// <summary>For the view from inside.</summary>
        public TurretModel Turret { get { return turret; } }
        public Mesh Filled(string name) { Mesh m; return filled.TryGetValue(name, out m) ? m : null; }

        // the design must go with the part: a craft file edited by hand could ask for anything
        void OfMyKind(GunDesign d)
        {
            if (kind == 5) { d.mount = "ship"; return; }
            bool two = kind >= 3; if (!two) d.feed = d.feed == "hand" ? "auto" : d.feed;        // no seat for a loader
            if (kind == 0 || kind == 3) d.mount = "fixed";
            else if (kind == 4) { if (!d.Closed) d.mount = "dome"; d.inside = true; }
            else if (kind == 2) { if (!d.Ringed) d.mount = "dome"; d.inside = true; }
            else { if (!d.Turns || d.Ship) d.mount = "ring"; if (d.mount != "sock") d.inside = false; }      // a ball mount has nobody either way, and remembers the gunner for the next dome
        }

        Transform One(string name) { Transform t = part.FindModelTransform(name); if (t == null) Debug.LogError("[KerbachGunDesigner] " + part.name + " has nothing called " + name); return t; }

        void Fill(string name, PartMesh data)
        {
            Transform t = One(name); MeshFilter filter = t == null ? null : t.GetComponent<MeshFilter>(); if (filter == null) return;
            Mesh to; if (!filled.TryGetValue(name, out to) || to == null) filled[name] = to = new Mesh { name = "Kerbach" + name };
            to.Clear(); to.indexFormat = data.vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            to.SetVertices(data.vertices); to.SetNormals(data.normals); to.SetUVs(0, data.uv); to.SetTriangles(data.triangles, 0); if (data.vertices.Count > 0) to.RecalculateTangents(); to.RecalculateBounds();
            filter.sharedMesh = to; Renderer look = t.GetComponent<Renderer>(); if (look != null) look.enabled = data.triangles.Count > 0;
        }

        static void Hang(Transform one, Transform on) { if (one.parent != on) one.SetParent(on, false); one.localPosition = Vector3.zero; one.localRotation = Quaternion.identity; }

        void ShowTurret(GunDesign d)
        {
            RingOn on = (RingOn)Mathf.Clamp(ringOn, 0, 2); turret = TurretBuilder.Build(d, on, ringLean); crew = turret.crew; var shape = new TurretShape(d, on);
            Transform root = One("turretBase"), yaw = One("yawTransform"), pitch = One("pitchTransform"), ring = One("TurretRing"), shell = One("TurretDome"), seat = One("GunnerSeat"), spot = One("SpotRing");
            if (root == null || yaw == null || pitch == null || ring == null || shell == null || seat == null || spot == null) return;
            // a ball mount looks away from the skin it sits on, everything else along it
            root.localPosition = turret.sideways ? new Vector3(0, shape.H, 0) : Vector3.zero; root.localRotation = turret.sideways ? Quaternion.LookRotation(Vector3.up, Vector3.back) : Quaternion.Euler(0, 180, 0);
            Hang(ring, turret.sideways ? root : yaw); Hang(shell, turret.shellTilts ? pitch : turret.seatStands ? root : yaw); pitch.localPosition = turret.pivot;
            Fill("TurretRing", turret.ring); Fill("TurretDome", turret.shell); Fill("DomeGlass", turret.glass); Fill("Bare", turret.guns);
            if (d.mount == "ball") seat.localPosition = new Vector3(turret.eyes.x, 0, 0);
            if (d.mount == "ring" && d.inside) { Transform place = part.FindModelTransform("RingSeat"); if (place == null) place = new GameObject("RingSeat").transform; Hang(place, shell); place.localPosition = turret.eyes; place.localRotation = turret.seat; }
            spot.localPosition = new Vector3(0, 0, turret.spot);
            // the way in, at the back
            foreach (string name in new[] { "airlock", "ladder" })
            {
                Transform t = part.FindModelTransform(name); if (t == null) continue;
                float a = 25 * Mathf.Deg2Rad; t.localPosition = new Vector3(0, .10f + shape.R * Mathf.Sin(a), -shape.R * Mathf.Cos(a)); Collider c = t.GetComponent<Collider>(); if (c != null) c.enabled = kind == 2 || kind == 4;
            }
            string[] names = { "RingHull", "DomeHull", "GunHull" };
            for (int i = 0; i < 3; i++)
            {
                List<Vector3[]> shapes = turret.hulls.Where(h => h.Key == i).Select(h => h.Value).ToList(); List<Transform> all = Copies(names[i], Mathf.Max(1, shapes.Count));
                for (int k = 0; k < all.Count; k++) { all[k].gameObject.SetActive(k < shapes.Count); if (k < shapes.Count) Solid(all[k], names[i] + k, shapes[k], k > 0); }
            }
            Fairing(!turret.sideways);
            part.CoMOffset = new Vector3(0, shape.H * .6f, 0);
        }

        // ---- a ball's round window is where its gunner's eyes are, and he hangs lower under a belly. An open ring's seat is upright on top of an aircraft, under its belly and on its side

        void Rehang(ShipConstruct craft) { if (craft != null && craft.parts.Contains(part)) Rehang(); }

        /// <summary>Looks how the ring is mounted, and builds it anew when that has changed. In the hangar whenever the craft changes, in flight once.</summary>
        bool Rehang()
        {
            if (made == null || made.mount != "ring" && made.mount != "ball" || !made.inside) return false;
            // in flight the same rule as in Crew.cs: the back of the control point is up. In the spaceplane hangar craft stand as they fly
            Vector3 top; Transform control = part.vessel != null ? part.vessel.ReferenceTransform : null;
            if (HighLogic.LoadedSceneIsFlight) { if (control == null) return false; top = -control.forward; }
            else top = EditorDriver.editorFacility == EditorFacility.SPH || EditorLogic.RootPart == null ? Vector3.up : -EditorLogic.RootPart.transform.forward;
            Transform root = part.FindModelTransform("turretBase"); if (root == null) return false;
            float high = Vector3.Dot(part.transform.up, top); RingOn on = high > .7f ? RingOn.Top : high < -.7f ? RingOn.Belly : RingOn.Side; float lean = 0; if (made.mount == "ball" && on == RingOn.Side) on = RingOn.Top;
            if (on == RingOn.Side) { Vector3 flat = root.InverseTransformDirection(top); lean = Mathf.Round(Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg); }
            if ((int)on == ringOn && Mathf.Abs(Mathf.DeltaAngle(lean, ringLean)) < 1.5f) return false;
            ringOn = (int)on; ringLean = lean; ShowTurret(made); part.ResetModelRenderersCache(); return true;
        }

        void Solid(Transform t, string name, Vector3[] corners, bool copy)
        {
            var c = t.GetComponent<MeshCollider>(); if (c == null) return;
            Mesh to; if (!filled.TryGetValue(name, out to) || to == null) filled[name] = to = new Mesh { name = "Kerbach" + name };
            to.Clear(); to.vertices = corners; to.triangles = Enumerable.Range(0, corners.Length - 2).SelectMany(i => new[] { i, i + 1, i + 2 }).ToArray(); to.RecalculateBounds();     // Unity makes the convex shape from the corners alone
            if (copy) c.isTrigger = false; c.sharedMesh = null; c.convex = true; c.sharedMesh = to;
        }

        // the fairing under the ring is another plugin's module; a ball mount has none
        void Fairing(bool on)
        {
            PartModule module = null; foreach (PartModule one in part.Modules) if (one.moduleName == "KerbachTurretFairing") module = one;
            if (module == null || module.enabled == on) return;
            module.enabled = on; BaseField text = module.Fields["fairing"], follow = module.Fields["follow"]; if (follow != null) follow.guiActiveEditor = on;
            if (on || text == null) return;
            text.SetValue("", module); Transform old = part.FindModelTransform("TurretFairing"); if (old != null) old.gameObject.SetActive(false);
        }

        /// <summary>What BDArmory's turret may do. The player's own narrower limits stay for as long as the design allows the same aim.</summary>
        void Aim()
        {
            ModuleTurret t = part.FindModuleImplementing<ModuleTurret>(); if (t != null && mount != null && made.Ship) { AimMount(t); return; } if (t == null || turret == null) return;
            t.yawSpeedDPS = t.pitchSpeedDPS = Figures.turn;
            string now = string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#},{2:0.#}", turret.least, turret.most, turret.yaw);
            if (now != limits) { t.minPitch = turret.least; t.maxPitch = turret.most; t.yawRange = turret.yaw; limits = now; }
            t.minPitchLimit = turret.least; t.maxPitchLimit = turret.most; t.yawRangeLimit = turret.yaw;
            Slider(t, "minPitch", turret.least, 0); Slider(t, "maxPitch", 0, turret.most); Slider(t, "yawRange", 0, turret.yaw); Slider(t, "yawStandbyAngle", -t.yawRange / 2, t.yawRange / 2);
        }

        static void Slider(PartModule module, string name, float least, float most)
        {
            BaseField field = module.Fields[name]; var range = field == null ? null : field.uiControlEditor as UI_FloatRange; if (range == null) return;
            range.minValue = least; range.maxValue = most; field.guiActiveEditor = most > least;
        }
    }

    /// <summary>In the interior of a designed turret: the same meshes as outside, and the gunner's eyes where this design has them. KerbachTurretView then turns it with the guns.</summary>
    public class KerbachDesignedView : InternalModule
    {
        KerbachDesignedGun gun; Transform eyes, seat, gunner, tilting, turning, stands, shell, eyes2, seat2; Quaternion shellRest; bool ready; Kerbal second; float since;

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || internalModel == null || part == null) return;
            if (!ready)
            {
                gun = part.FindModuleImplementing<KerbachDesignedGun>(); if (gun == null || gun.Turret == null) return;
                ready = true; tilting = part.FindModelTransform("pitchTransform"); turning = part.FindModelTransform("yawTransform"); stands = part.FindModelTransform("turretBase"); shell = internalModel.FindModelTransform("YawShell"); if (shell != null) shellRest = shell.localRotation; eyes = internalModel.FindModelTransform("Eyes"); seat = internalModel.FindModelTransform("Seat"); eyes2 = internalModel.FindModelTransform("Eyes2"); seat2 = internalModel.FindModelTransform("Seat2"); gunner = internalModel.FindModelTransform("Gunner"); bool tilts = gun.Turret.shellTilts;
                Wear("YawRing", "TurretRing", true); Wear("YawShell", "TurretDome", !tilts); Wear("PitchShell", "TurretDome", tilts); Wear("PitchGuns", "Bare", true);
            }
            if (eyes == null || gunner == null || tilting == null) return;
            // the gunner is turned over on top of an aircraft, but sits at the same side of the guns either way
            if (gun.Turret.crew.StartsWith("RingSeat")) Upright();
            Place(gun.Turret.eyes, eyes, seat); if (gun.Turret.mate != Vector3.zero && eyes2 != null && seat2 != null) { Place(gun.Turret.mate, eyes2, seat2); Settle(); }
            placed = true;
        }
        bool placed;

        // an open ring's gunner sits as he is seen from outside. On an aircraft's side neither he nor his seat turns with the guns
        void Upright()
        {
            TurretModel t = gun.Turret; if (!t.seatStands) { gunner.localRotation = t.seat; return; }
            if (turning == null || stands == null) return;
            gunner.localRotation = Quaternion.Inverse(tilting.rotation) * stands.rotation * t.seat; if (shell != null) shell.localRotation = Quaternion.Inverse(turning.localRotation) * shellRest;
        }

        // KerbachTurretView brings the first kerbal's eyes to their place; this does the same for the loader
        void Settle()
        {
            if (internalModel.seats == null || internalModel.seats.Count < 2) return; Kerbal kerbal = internalModel.seats[1].kerbalRef; if (kerbal != second) { second = kerbal; since = Time.time; }
            if (kerbal != null && kerbal.eyeTransform != null && Time.time - since < 2) seat2.position += eyes2.position - kerbal.eyeTransform.position;
        }

        void Place(Vector3 at, Transform eyes, Transform seat)
        {
            if (gun.Turret.seatStands) { at -= gun.Turret.seat * new Vector3(0, 0, .05f); if (turning != null) at = Quaternion.Inverse(turning.localRotation) * at; } else at.z -= .05f;
            if (!gun.Turret.shellTilts) at = Quaternion.Inverse(tilting.localRotation) * (at - gun.Turret.pivot);       // only a ball lifts its gunner with the guns
            Vector3 to = Quaternion.Inverse(gunner.localRotation) * at; if (seat != null) seat.localPosition = placed ? seat.localPosition + to - eyes.localPosition : to + new Vector3(0, -.42f, -.02f); eyes.localPosition = to;
        }

        void Wear(string name, string outside, bool on)
        {
            Transform t = internalModel.FindModelTransform(name); if (t == null) return;
            MeshFilter filter = t.GetComponent<MeshFilter>(); Mesh mesh = gun.Filled(outside); if (!on || mesh == null || filter == null) { t.gameObject.SetActive(false); return; }
            filter.sharedMesh = mesh;
        }
    }
}
