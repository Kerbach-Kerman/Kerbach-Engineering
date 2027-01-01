// The few members of KSP that the trial uses, empty: lets the compiler check it without KSP's libraries. Written from memory and from how the mod's other plugins use them.
using System; using System.Collections.Generic; using UnityEngine;
[AttributeUsage(AttributeTargets.Assembly)] public class KSPAssembly : Attribute { public KSPAssembly(string n, int a, int b) { } }
[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)] public class KSPAssemblyDependency : Attribute { public KSPAssemblyDependency(string n, int a, int b) { } }
[AttributeUsage(AttributeTargets.Field)] public class KSPField : Attribute { public bool isPersistant, guiActive, guiActiveEditor; public string guiName, groupName, groupDisplayName, guiFormat, guiUnits; }
[AttributeUsage(AttributeTargets.Method)] public class KSPEvent : Attribute { public bool guiActive, guiActiveEditor; public string guiName; }
[AttributeUsage(AttributeTargets.Class)] public class KSPAddon : Attribute { public enum Startup { MainMenu, Flight } public KSPAddon(Startup s, bool once) { } }
[AttributeUsage(AttributeTargets.Field)] public class UI_FloatRange : Attribute { public float minValue, maxValue, stepIncrement; }
public struct Vector3d { public double x, y, z; public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; } public static Vector3d zero; public static implicit operator Vector3(Vector3d v) { return new Vector3(); } public static implicit operator Vector3d(Vector3 v) { return new Vector3d(); } public double magnitude { get { return 0; } } }
public enum ModifierStagingSituation { CURRENT } public enum ModifierChangeWhen { FIXED, CONSTANTLY }
public interface IPartMassModifier { float GetModuleMass(float defaultMass, ModifierStagingSituation sit); ModifierChangeWhen GetModuleMassChangeWhen(); }
public interface IPartCostModifier { float GetModuleCost(float defaultCost, ModifierStagingSituation sit); ModifierChangeWhen GetModuleCostChangeWhen(); }
public class PartModule : MonoBehaviour { public enum StartState { None } public Part part; public Vessel vessel { get { return null; } } public string moduleName; public BaseFieldList Fields; public virtual void OnStart(StartState s) { } }
public class PartModuleList : List<PartModule> { } public class BaseField { public bool guiActive; } public class BaseFieldList { public BaseField this[string n] { get { return null; } } }
public class AvailablePart { public string name, title; public Part partPrefab; }
public class Part : MonoBehaviour { public string name; public PartModuleList Modules; public bool angularDragByFI, ShieldedFromAirstream; public double submergedPortion; public Rigidbody rb; public Vector3 CoMOffset; public Vessel vessel; public AvailablePart partInfo; public float buoyancy; public Transform FindModelTransform(string n) { return null; } public T FindModuleImplementing<T>() where T : class { return null; } public void AddForce(Vector3d f) { } public void AddForceAtPosition(Vector3d f, Vector3d at) { } public void AddTorque(Vector3d t) { } }
public class FlightCtrlState { public float mainThrottle, yaw; }
public enum KSPActionGroup { Gear, Brakes, SAS } public class ActionGroupList { public void SetGroup(KSPActionGroup g, bool on) { } }
public class CelestialBody { public bool ocean; public double oceanDensity, Radius; public double TerrainAltitude(double lat, double lon, bool sea) { return 0; } }
public class Vessel : MonoBehaviour { public enum State { DEAD } public enum Situations { SPLASHED } public State state; public Situations situation; public bool packed, loaded, Splashed; public CelestialBody mainBody; public FlightCtrlState ctrlState; public List<Part> parts; public Part rootPart; public float waterOffset; public Vector3d srf_velocity; public Vector3d GetSrfVelocity() { return Vector3d.zero; } public double altitude, latitude, longitude, srfSpeed; public Vector3 vesselSize, CoM; public Transform vesselTransform, ReferenceTransform; public ActionGroupList ActionGroups;
 public float GetTotalMass() { return 0; } public string GetName() { return ""; } public void SetRotation(Quaternion q) { } public void SetPosition(Vector3d p) { } public void SetWorldVelocity(Vector3d v) { } public void IgnoreGForces(int n) { } }
public static class FlightGlobals { public static Vessel ActiveVessel; public static double getAltitudeAtPos(Vector3d p, CelestialBody b) { return 0; } public static Vector3d getUpAxis(CelestialBody b, Vector3d p) { return Vector3d.zero; } public static Vector3d getGeeForceAtPosition(Vector3d p) { return Vector3d.zero; } }
public static class HighLogic { public static bool LoadedSceneIsFlight; public static Game CurrentGame; }
public class Game { public GameParameters Parameters; } public class GameParameters { public DifficultyParams Difficulty; public class DifficultyParams { public bool IndestructibleFacilities; } }
public class EventVoid { public delegate void OnEvent(); public void Add(OnEvent e) { } public void Remove(OnEvent e) { } } public static class GameEvents { public static EventVoid onFlightReady; }
public static class TimingManager { public enum TimingStage { FashionablyLate } public delegate void UpdateAction(); public static void FixedUpdateAdd(TimingStage s, UpdateAction a) { } public static void FixedUpdateRemove(TimingStage s, UpdateAction a) { } }
public static class TimeWarp { public static float fixedDeltaTime; } public static class Krakensbane { public static Vector3 GetFrameVelocityV3f() { return Vector3.zero; } }
public static class PartLoader { public static AvailablePart getPartInfoByName(string n) { return null; } }
public class ConfigNode { public void Save(string f) { } public string GetValue(string n) { return null; } public string[] GetValues(string n) { return null; } }
