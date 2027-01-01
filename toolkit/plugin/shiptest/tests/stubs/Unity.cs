// The members of Unity and Harmony that the trial, its KSP tests and KerbachWater use, empty, on top of toolkit/drawing_overlays/unity_stub.cs. Only so that a compiler can read the sources.
using System; using System.Collections; using System.Collections.Generic;
namespace UnityEngine {
public class Object { public static implicit operator bool(Object o) { return o != null; } public static void DontDestroyOnLoad(Object o) { } }
public class Component : Object { public Transform transform { get { return null; } } public GameObject gameObject { get { return null; } } public T GetComponentInParent<T>() { return default(T); } public T[] GetComponentsInChildren<T>() { return null; } public T GetComponent<T>() { return default(T); } }
public class GameObject : Object { public T GetComponentInParent<T>() { return default(T); } }
public class MonoBehaviour : Component { public Coroutine StartCoroutine(IEnumerator e) { return null; } public bool enabled; }
public class Coroutine { } public class WaitForFixedUpdate { } public class WaitForSeconds { public WaitForSeconds(float s) { } }
public class Transform : Component { public Vector3 up, forward, right; public Vector3 position, localPosition; public Quaternion rotation; public Vector3 TransformPoint(Vector3 p) { return p; } public Vector3 InverseTransformPoint(Vector3 p) { return p; } public Vector3 TransformDirection(Vector3 p) { return p; } public Vector3 InverseTransformDirection(Vector3 p) { return p; } }
[Flags] public enum RigidbodyConstraints { None }
public class Rigidbody : Component { public Vector3 inertiaTensor; public float drag, angularDrag, mass; public Vector3 velocity, angularVelocity, worldCenterOfMass, position; public Quaternion rotation; public RigidbodyConstraints constraints; public Vector3 GetPointVelocity(Vector3 p) { return p; } }
public class Collider : Component { public bool enabled, isTrigger; public Bounds bounds; } public class Mesh : Object { public Bounds bounds; } public class MeshCollider : Collider { public Mesh sharedMesh; } public class WheelCollider : Collider { public Vector3 center; public float radius, suspensionDistance; }
public struct RaycastHit { public float distance; public Vector3 point; public Collider collider; }
public static class Physics { public static Collider[] OverlapBox(Vector3 a, Vector3 h, Quaternion q) { return null; } public static RaycastHit[] RaycastAll(Vector3 a, Vector3 b, float d) { return null; } }
public struct Quaternion { public static Quaternion LookRotation(Vector3 f, Vector3 u) { return identity; } public static Quaternion identity; public static Quaternion AngleAxis(float d, Vector3 a) { return identity; } public static Quaternion Inverse(Quaternion q) { return q; } public static Quaternion operator *(Quaternion a, Quaternion b) { return a; } public static Vector3 operator *(Quaternion a, Vector3 b) { return b; } }
public static class Time { public static float time, realtimeSinceStartup, unscaledTime, deltaTime, fixedDeltaTime; public static int frameCount; }
public static class Debug { public static void Log(object o) { } public static void LogException(Exception e) { } public static void LogError(object o) { } public static void LogWarning(object o) { } }
}
namespace HarmonyLib { public class Harmony { public Harmony(string id) { } public void Patch(System.Reflection.MethodBase m, HarmonyMethod a = null, HarmonyMethod b = null, HarmonyMethod c = null, HarmonyMethod d = null) { } } public class HarmonyMethod { public HarmonyMethod(Type t, string n) { } } public static class AccessTools { public static System.Reflection.MethodInfo Method(Type t, string n) { return null; } } }
