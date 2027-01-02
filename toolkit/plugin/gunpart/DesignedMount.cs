// A designed gun as a ship's mount (GunFamily.Kind 5): fills the frame Parts/ship_gun.mu (gun_designer_parts.py) with the mount that ../gundesign/ShipMount.cs made, gives BDArmory the longer reach of a ship's gun,
// lets the barrels run back, and keeps the mount from turning into its own ship. The ship's window puts these parts on deck and sets the fields here; a mount can stand on anything else too, then it turns all the way round.
// BDArmory counts a turret's turning evenly to both sides of its zero. So where one side is narrower, the base is turned to the middle of what is free, and the gun rests turned back from there.
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.Damage;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachDesignedGun
    {
        [KSPField(isPersistant = true)] public float port = 180, starboard = 180;      // degrees that the mount may turn to each side of where it rests; 180 and 180: all the way round
        [KSPField(isPersistant = true)] public string coat = "";            // "house|steel", each "r,g,b" from 0 to 1: the ship's paint. Empty: haze gray
        [KSPField(isPersistant = true)] public string picture = "";         // another picture for house and steel, "name|metres": a ship's camouflage
        [KSPField(isPersistant = true)] public int place = -1;              // which of the ship's gun places it stands on; -1: not put there by a ship
        ShipMountModel mount; Transform slide; readonly Dictionary<string, Material> coats = new Dictionary<string, Material>();
        /// <summary>For a ship: what it put on deck.</summary>
        public bool OnShip { get { return kind == 5; } }
        bool Round { get { return port + starboard >= 359.5f; } }
        float Turned { get { return Round ? 0 : (starboard - port) / 2; } }

        void ShowMount(GunDesign d)
        {
            mount = ShipMountBuilder.Build(d); Transform root = One("turretBase"), pitch = One("pitchTransform"); slide = One("GunSlide"); if (root == null || pitch == null || slide == null) { mount = null; return; }
            root.localRotation = Quaternion.Euler(0, Turned, 0); pitch.localPosition = mount.pivot; slide.localPosition = Vector3.zero;
            // in the hangar it stands as it rests; in flight BDArmory's turret brings it there
            if (!HighLogic.LoadedSceneIsFlight) { Transform yaw = One("yawTransform"); if (yaw != null) yaw.localRotation = Quaternion.Euler(0, -Turned, 0); }
            Fill("ShipStand", mount.stand); Fill("ShipHouse", mount.house); Fill("ShipSteel", mount.steel); Fill("ShipDark", mount.dark); Fill("ShipCradle", mount.cradle); Fill("ShipGuns", mount.guns); Fill("ShipBores", mount.bores);
            Transform body = One("HouseHull"), guns = One("GunHull"); if (body != null) Solid(body, "HouseHull", mount.body, false); if (guns != null) Solid(guns, "GunHull", mount.barrels, false);
            Coat(); part.CoMOffset = new Vector3(0, 1.1f * d.Size, 0);
        }

        /// <summary>From the ship: which way the mount may turn and how it is painted.</summary>
        public void Settle(float left, float right, string colors, string look)
        {
            bool turned = !Mathf.Approximately(left, port) || !Mathf.Approximately(right, starboard); port = left; starboard = right; coat = colors; picture = look; if (made == null || !OnShip) return;
            if (turned) { ShowMount(made); part.ResetModelRenderersCache(); Aim(); } else Coat();
        }

        static float[] Numbers(string text) { return text.Split(',').Select(w => { float n; return float.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? n : .5f; }).ToArray(); }

        void Coat()
        {
            string[] colors = coat.Split('|'), look = picture.Split('|'); Color house = new Color(.455f, .493f, .523f), steel = new Color(.379f, .407f, .428f);
            if (colors.Length == 2) { float[] a = Numbers(colors[0]), b = Numbers(colors[1]); if (a.Length == 3 && b.Length == 3) { house = new Color(a[0], a[1], a[2]); steel = new Color(b[0], b[1], b[2]); } }
            Texture2D other = look.Length == 2 ? GameDatabase.Instance.GetTexture("KerbachEngineering/Parts/" + look[0], false) : null, plain = GameDatabase.Instance.GetTexture("KerbachEngineering/Parts/kerbach_ship_plate", false); float metres = 12; if (other != null) metres = Mathf.Max(1, Numbers(look[1])[0]);
            foreach (string name in new[] { "ShipStand", "ShipHouse", "ShipSteel", "ShipCradle", "ShipGuns" })
            {
                Transform t = part.FindModelTransform(name); Renderer r = t == null ? null : t.GetComponent<Renderer>(); if (r == null) continue; string key = name == "ShipHouse" ? "house" : "steel"; Material m;
                if (!coats.TryGetValue(key, out m) || m == null) coats[key] = m = new Material(r.sharedMaterial) { name = "KerbachShipGun_" + key };
                m.color = key == "house" ? house : steel; Texture2D now = other ?? plain; if (now != null) { m.mainTexture = now; m.mainTextureScale = Vector2.one / metres; } r.sharedMaterial = m;
            }
        }

        // before BDArmory's weapon starts: it cuts its range to the distance at which it looks for targets, and its shells live as long as they need for that distance
        void Reach(ModuleWeapon weapon) { if (!OnShip) return; weapon.maxTargetingRange = GunDesign.NavalSight; weapon.maxEffectiveDistance = GunDesign.NavalReach; }

        void AimMount(ModuleTurret t)
        {
            Vector2 swing = made.Swing; t.yawSpeedDPS = swing.x; t.pitchSpeedDPS = swing.y; float yaw = Round ? 360 : port + starboard;
            string now = string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#},{2:0.#},{3:0.#}", mount.least, made.tilt, yaw, Turned);
            if (now != limits) { t.minPitch = mount.least; t.maxPitch = made.tilt; t.yawRange = yaw; t.yawStandbyAngle = -Turned; limits = now; }
            t.minPitchLimit = mount.least; t.maxPitchLimit = made.tilt; t.yawRangeLimit = yaw;
            Slider(t, "minPitch", mount.least, 0); Slider(t, "maxPitch", 0, made.tilt); Slider(t, "yawRange", 0, yaw); Slider(t, "yawStandbyAngle", -yaw / 2, yaw / 2);
        }

        // BDArmory adds weight for the plates it thinks every part has, by the size of its box: many tonnes on a mount. The design's weight is all there is, so that is taken off again, as on the hulls of tanks and ships
        HitpointTracker tracker; bool lookedFor;
        float Plates(bool cost) { if (!OnShip) return 0; if (!lookedFor) { lookedFor = true; tracker = part.FindModuleImplementing<HitpointTracker>(); } return tracker == null ? 0 : cost ? tracker.armorCost + tracker.HullCostAdjust : tracker.armorMass + tracker.HullMassAdjust; }

        // A mount is bolted to the deck. KSP's usual joint for a part on a surface is a spring without damping, on which 18 to 34 t swing for a long time after each shot. The part's node asks for a rigid joint (the last number of
        // node_attach); this makes sure of it once physics has begun, and lets Unity work the joint out more exactly. It breaks no later than before, and a mount shot away by BDArmory goes as any part does.
        IEnumerator Fasten()
        {
            while (vessel == null || vessel.packed) yield return new WaitForFixedUpdate();
            Part on = part.parent; if (on == null || on.rb == null || part.rb == null) yield break; int loose = 0;
            foreach (ConfigurableJoint j in part.GetComponents<ConfigurableJoint>().Where(j => j.connectedBody == on.rb).Concat(on.GetComponents<ConfigurableJoint>().Where(j => j.connectedBody == part.rb)))
            {
                if (j.xMotion == ConfigurableJointMotion.Locked && j.yMotion == ConfigurableJointMotion.Locked && j.zMotion == ConfigurableJointMotion.Locked && j.angularXMotion == ConfigurableJointMotion.Locked && j.angularYMotion == ConfigurableJointMotion.Locked && j.angularZMotion == ConfigurableJointMotion.Locked) continue;
                j.xMotion = j.yMotion = j.zMotion = j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Locked; loose++;
            }
            part.rb.solverIterations = Mathf.Max(part.rb.solverIterations, 30); if (loose > 0) Debug.Log("[KerbachGunDesigner] " + part.name + ": joint to the deck locked");
        }

        // a shot: back in five hundredths of a second, home again within a second
        void RunBack()
        {
            if (slide == null || mount == null || !away && ran < 0) return;
            float t = Time.time - ran, home = Mathf.Min(1.1f, 40 * made.Guns / Mathf.Max(1, Figures.rate)), at = t < .05f ? t / .05f : 1 - Mathf.SmoothStep(0, 1, (t - .05f) / home); bool done = t > home + .05f; if (done) ran = -9;
            slide.localPosition = new Vector3(0, 0, done ? 0 : -at * mount.recoil); away = !done;
        }
    }
}
