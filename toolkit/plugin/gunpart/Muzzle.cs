using BDArmory.Weapons;

namespace KerbachEngineering
{
    /// <summary>For the finished guns; Parts/gun_blast.cfg puts it on them. A design has its own.</summary>
    public class KerbachMuzzle : PartModule
    {
        [KSPField] public bool brake;
        Blast blast;
        public override void OnStartFinished(StartState state)
        {
            ModuleWeapon weapon = part.FindModuleImplementing<ModuleWeapon>(); if (weapon == null || weapon.eWeaponType != ModuleWeapon.WeaponTypes.Ballistic || weapon.caliber <= 0) return;
            blast = new Blast(part, weapon, weapon.caliber, brake);
        }
        void LateUpdate() { if (blast != null && HighLogic.LoadedSceneIsFlight) blast.Fired(); }
        void OnDestroy() { if (blast != null) blast.Gone(); }
    }
}
