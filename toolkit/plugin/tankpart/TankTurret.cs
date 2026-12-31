// The turret or casemate with its gun: fills the frame Parts/tank_turret.mu, and gives BDArmory's turret and weapon their figures. A casemate's walls stand still and only its gun swings.
// Each kind of shell is a bullet of its own in BDArmory; how many of each are left is kept here, because BDArmory counts one kind of ammunition for a gun.
// This module must stand BEFORE ModuleTurret and ModuleWeapon in the .cfg: KSP starts them in that order.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BDArmory.Bullets;
using BDArmory.WeaponMounts;
using BDArmory.Weapons;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachTankTurret : TankPiece
    {
        [KSPField(isPersistant = true)] public string limits = "";          // the aim that the design allowed when the player last set the turret's sliders
        [KSPField(isPersistant = true)] public string named = "";           // the name we gave the weapon; another one is the player's own
        [KSPField(isPersistant = true)] public string rounds = "";          // left of each kind of shell, in flight
        [KSPField(isPersistant = true)] public int loaded;                  // which kind is in the gun
        [KSPField(guiActive = true, guiName = "In the gun")] public string shell = "";
        [KSPField(guiActive = true, guiActiveEditor = true, guiName = "Shell"), UI_ChooseOption(scene = UI_Scene.All)] public string choice = "0";      // the place of the kind among those carried

        TurretModelT model; List<Shell> shells = new List<Shell>(); List<string> kinds = new List<string>(); int[] left; double had = -1; Blast blast; float ran = -9; bool away; Transform slide;
        ModuleWeapon Weapon { get { return part.FindModuleImplementing<ModuleWeapon>(); } }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Design tank")]
        public void DesignTank() { if (part.parent != null) TankDesigner.Open(part.parent); }

        [KSPEvent(guiActive = true, guiActiveEditor = false, guiName = "Next shell")]
        public void NextShell() { Next(); }

        [KSPAction("Next shell")]
        public void NextShellAction(KSPActionParam param) { Next(); }

        public override void OnStart(StartState state) { base.OnStart(state); Before(Weapon); Aim(); }

        // ModuleWeapon takes its rate of fire from the .cfg in its own OnStart, so this comes after it. In the hangar its Unity Start(), which sets rate and spread once more, runs later still
        public override void OnStartFinished(StartState state)
        {
            After(Weapon); Events["NextShell"].guiActive = shells.Count > 1; Offer();
            if (HighLogic.LoadedSceneIsFlight)
            {
                int[] kept = rounds.Split(',').Select(w => { int n; return int.TryParse(w, out n) ? n : -1; }).ToArray(); left = kept.Length == shells.Count && !kept.Contains(-1) ? kept : shells.Select(s => s.count).ToArray();
                Count(); blast = new Blast(part, Weapon, (float)made.cal, made.brake == 1); Say();
            }
            if (HighLogic.LoadedSceneIsEditor) StartCoroutine(Again());
        }

        IEnumerator Again() { yield return null; yield return null; Change(Weapon); }
        internal override void Settled() { base.Settled(); Change(Weapon); Aim(); Offer(); }
        protected override void OnDestroy() { if (blast != null) blast.Gone(); base.OnDestroy(); }

        // barrels are turned smooth, whatever the turret is made of
        protected override bool Rough(Transform skin) { return made.armt == "cast" && skin.parent != slide; }

        protected override void Build()
        {
            model = TankBuilder.Turret(made); shells = made.Carried; loaded = Mathf.Clamp(loaded, 0, Mathf.Max(0, shells.Count - 1));
            Transform stands = One("turretBase"), yaw = One("yawTransform"), pitch = One("pitchTransform"), body = One("Body"), mantlet = One("Mantlet"); slide = One("Slide"); stands.localRotation = Upright; stands.localPosition = Vector3.zero;
            // a turret turns round the middle of its ring, a casemate's gun round its own mount
            Hang(body, made.Turret ? yaw : stands); yaw.localPosition = made.Turret ? Vector3.zero : model.pivot; pitch.localPosition = made.Turret ? model.pivot : Vector3.zero;
            Wear(In(body, "Core"), Shape("Core", model.metal)); Wear(In(body, "Skin"), Shape("Skin", model.skin)); Wear(In(mantlet, "MantletMetal"), Shape("MantletMetal", model.mantletMetal)); Wear(In(mantlet, "Skin"), Shape("MantletSkin", model.mantletSkin));
            Wear(In(slide, "Tube"), Shape("Tube", model.barrelMetal)); Wear(In(slide, "Skin"), Shape("TubeSkin", model.barrelSkin));
            Solid(In(body, "Hull"), "Hull", model.solid); Solid(One("GunHull"), "GunHull", model.barrelSolid); One("Barrel").localPosition = model.muzzle;
            One("shellEject").localPosition = new Vector3(0, (float)made.th * .5f + .1f, -.3f);
            Transform door = In(body, "airlock"); float back = model.solid.Min(v => v.z); door.localPosition = new Vector3(0, (float)made.th * .5f, back - .1f); door.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
            SetNode("bottom", Vector3.zero, Vector3.forward); Plates = new PlateSet(this, Tracker, body, model.plates, made, plateLeft);
            part.CoMOffset = new Vector3(0, 0, -(float)made.th * .45f);
            // KSP gives a flash or puff its material only on its second frame. If the pointer lies on the gun before that, the highlighter of KSPCommunityFixes stumbles over the missing one
            foreach (KSPParticleEmitter puff in part.FindModelComponents<KSPParticleEmitter>()) { Renderer look = puff.GetComponent<Renderer>(); if (look != null && look.sharedMaterial == null) look.sharedMaterial = puff.material; }
        }

        protected override void Load() { Fill(made.Total > 0 ? new Dictionary<string, float> { { TankShells.Ammo(made.cal), (float)made.Total } } : new Dictionary<string, float>()); }
        protected override float Tonnes { get { return Mathf.Max(.05f, TowerTonnes(figures)); } }
        protected override float Cost { get { return (float)figures.cost * .35f; } }
        protected override float Hits { get { return (float)figures.hits * .35f; } }

        // ---- the weapon

        float Rate { get { return 60 / Mathf.Max(.05f, (float)figures.reload); } }

        void Before(ModuleWeapon weapon)
        {
            // a gun without shells still needs one for BDArmory
            List<Shell> all = shells.Count > 0 ? shells : new List<Shell> { made.Round(0) }; kinds = all.Select(s => TankShells.Name(made, s)).ToList();
            weapon.bulletType = string.Join("; ", kinds.ToArray()); weapon.useCustomBelt = false; weapon.ammoBelt = "def"; weapon.AmmoTypeNum = loaded + 1; weapon.ammoName = TankShells.Ammo(made.cal);
            weapon.maxDeviation = .05f; weapon.tracerInterval = 0; weapon.shellScale = .463f * Mathf.Pow((float)made.cal / 12.7f, .78f); weapon.maxHeat = 3600; weapon.heatPerShot = 1; weapon.heatLoss = 1000;     // it is the loader who sets the pace, not the heat
            string shot, end; weapon.oneShotSound = TankShells.Sound((float)made.cal, made.Era, Rate, out shot, out end); weapon.fireSoundPath = shot; weapon.overheatSoundPath = end;
            string name = Mathf.RoundToInt((float)made.cal) + " mm tank gun"; if (string.IsNullOrEmpty(weapon.shortName) || weapon.shortName == part.partInfo.title || weapon.shortName == "Tank Gun" || weapon.shortName == named) weapon.shortName = name; named = name;
        }

        void After(ModuleWeapon weapon)
        {
            weapon.baseRPM = weapon.roundsPerMinute = Rate; weapon.useRippleFire = weapon.canRippleFire = false; Hide(weapon.Fields["useRippleFire"]); Hide(weapon.Events["ToggleRipple"]);
            foreach (string field in new[] { "AmmoTypeNum", "advancedAmmoOption" }) Hide(weapon.Fields[field]);
            foreach (string button in new[] { "ToggleAmmoConfig", "ConfigAmmo" }) Hide(weapon.Events[button]);
        }

        static void Hide(BaseField field) { if (field != null) field.guiActive = field.guiActiveEditor = false; }
        static void Hide(BaseEvent button) { if (button != null) button.guiActive = button.guiActiveEditor = false; }

        // in the hangar the weapon has already started with the old design, so what it worked out then is replaced
        void Change(ModuleWeapon weapon)
        {
            Before(weapon); After(weapon); weapon.baseDeviation = weapon.maxDeviation; weapon.WeaponDisplayName = weapon.shortName;
            typeof(ModuleWeapon).GetField("bulletInfoList", Any).SetValue(weapon, kinds.Select(t => BulletInfo.bullets[t]).ToArray()); weapon.ammoList = kinds.ToList(); weapon.SetupAmmo(null, null, false);
            MonoUtilities.RefreshPartContextWindow(part);
        }

        /// <summary>What BDArmory's turret may do. The player's own narrower limits stay for as long as the design allows the same aim.</summary>
        void Aim()
        {
            ModuleTurret t = part.FindModuleImplementing<ModuleTurret>(); if (t == null || model == null) return;
            t.yawSpeedDPS = made.Turret ? Mathf.Max(2, (float)figures.turn) : 8; t.pitchSpeedDPS = 12;
            string now = string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#},{2:0.#}", model.least, model.most, model.yaw);
            if (now != limits) { t.minPitch = model.least; t.maxPitch = model.most; t.yawRange = model.yaw; limits = now; }
            t.minPitchLimit = model.least; t.maxPitchLimit = model.most; t.yawRangeLimit = model.yaw;
            Slider(t, "minPitch", model.least, 0); Slider(t, "maxPitch", 0, model.most); Slider(t, "yawRange", 0, model.yaw); Slider(t, "yawStandbyAngle", -t.yawRange / 2, t.yawRange / 2);
        }

        static void Slider(PartModule module, string name, float least, float most)
        {
            BaseField field = module.Fields[name]; var range = field == null ? null : field.uiControlEditor as UI_FloatRange; if (range == null) return;
            range.minValue = least; range.maxValue = most; field.guiActiveEditor = most > least;
        }

        // ---- in flight: shells of each kind

        PartResource Store { get { return part.Resources.Get(TankShells.Ammo(made.cal)); } }

        // fewer in the part than the kinds add up to, because the player took some out in the hangar: all kinds give up the same share
        void Count()
        {
            PartResource r = Store; had = r == null ? 0 : r.amount; int sum = left.Sum(), now = (int)Math.Floor(had + .01); if (sum <= now || sum == 0) return;
            for (int i = 0; i < left.Length; i++) left[i] = left[i] * now / sum; for (int i = 0; left.Sum() < now; i = (i + 1) % left.Length) left[i]++;
        }

        void Next()
        {
            if (left == null || shells.Count < 2) return;
            for (int i = 1; i <= shells.Count; i++) { int to = (loaded + i) % shells.Count; if (left[to] <= 0) continue; if (to != loaded) Ram(to); break; }
            Say();
        }

        // ---- the shell is chosen on the gun's menu or on the hull's

        KerbachTankHull Hull { get { return part.parent == null ? null : part.parent.FindModuleImplementing<KerbachTankHull>(); } }

        internal void Offer()
        {
            choice = loaded.ToString(CultureInfo.InvariantCulture); string[] titles = shells.Select(s => TankShells.Title(s.kind) + ", pierces " + s.pen.ToString("0") + " mm").ToArray();
            Choices(Fields["choice"], titles, () => Choose(choice)); KerbachTankHull hull = Hull; if (hull == null) return;
            hull.shell = choice; Choices(hull.Fields["shell"], titles, () => Choose(hull.shell)); MonoUtilities.RefreshPartContextWindow(hull.part);
        }

        static void Choices(BaseField field, string[] titles, Action chosen)
        {
            field.guiActive = field.guiActiveEditor = titles.Length > 1; if (titles.Length < 2) return;
            foreach (UI_Control control in new[] { field.uiControlEditor, field.uiControlFlight }) { var pick = control as UI_ChooseOption; if (pick == null) continue; pick.options = Enumerable.Range(0, titles.Length).Select(i => i.ToString(CultureInfo.InvariantCulture)).ToArray(); pick.display = titles; pick.onFieldChanged = (f, o) => chosen(); }
        }

        void Choose(string wanted)
        {
            int to; if (!int.TryParse(wanted, out to) || to < 0 || to >= shells.Count) to = loaded;
            if (left != null && left[to] <= 0) { ScreenMessages.PostScreenMessage("No " + TankShells.Title(shells[to].kind) + " shells left", 4, ScreenMessageStyle.UPPER_CENTER); to = loaded; }
            if (to != loaded) Ram(to); Show(); if (left != null) Say();
        }

        void Show() { choice = loaded.ToString(CultureInfo.InvariantCulture); KerbachTankHull hull = Hull; if (hull != null) hull.shell = choice; }

        void Ram(int kind) { loaded = kind; Show(); ModuleWeapon weapon = Weapon; if (weapon == null) return; weapon.AmmoTypeNum = kind + 1; weapon.SetupAmmo(null, null, false); }

        void Say() { rounds = string.Join(",", left.Select(n => n.ToString(CultureInfo.InvariantCulture)).ToArray()); shell = shells.Count == 0 ? "none" : TankShells.Title(shells[loaded].kind) + ", " + left[loaded] + " left"; }

        void Update()
        {
            if (!HighLogic.LoadedSceneIsFlight || left == null || shells.Count == 0) return;
            PartResource r = Store; double now = r == null ? 0 : r.amount; if (Math.Abs(now - had) < .5) return;
            int change = (int)Math.Round(now - had); had = now; left[loaded] = Mathf.Max(0, left[loaded] + change);           // fired, or filled up from an ammo box
            if (left[loaded] == 0 && now >= 1) { int to = Enumerable.Range(1, shells.Count).Select(i => (loaded + i) % shells.Count).FirstOrDefault(i => left[i] > 0); if (left[to] > 0) Ram(to); }
            Say();
        }

        // ---- a shot: flash, smoke, and the barrel runs back in its cradle

        void LateUpdate()
        {
            if (blast == null || slide == null) return;
            if (blast.Fired()) ran = Time.time;
            if (model.slide <= 0 || !away && ran < 0) return;
            // back in three hundredths of a second, home again in at most .9, sooner if the next shot is due
            float t = Time.time - ran, home = Mathf.Min(.35f + 4 * (float)made.cal / 1000, 45 / Rate), at = t < .03f ? t / .03f : 1 - Mathf.SmoothStep(0, 1, (t - .03f) / home); bool done = t > home + .03f; if (done) ran = -9;
            slide.localPosition = new Vector3(0, 0, done ? 0 : -at * model.slide); away = !done;
        }
    }
}
