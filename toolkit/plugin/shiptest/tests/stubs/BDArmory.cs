// As much of BDArmory 1.13.1 as ShipHits.cs names, empty. ExplosionFx is only read by name.
using UnityEngine;
namespace BDArmory.Bullets { public struct BulletHit { public RaycastHit hit; public bool isReverseHit; } public class PooledBullet : MonoBehaviour { public float caliber; public bool BulletHitAnalysis(BulletHit bulletHit, float period) { return true; } } public class PooledRocket : MonoBehaviour { public float caliber; public bool HitAnalysis(RaycastHit hit, float period) { return true; } } }
namespace BDArmory.Damage { public class HitpointTracker : PartModule { public float Hitpoints, armorMass, HullMassAdjust, armorCost, HullCostAdjust; public float GetMaxHitpoints() { return 0; } } }
namespace BDArmory.FX { public class ExplosionFx : MonoBehaviour { public float Power { get; set; } public Vector3 Position { get; set; } void ExecutePartBlastEvent(object eventToExecute) { } } }
