// KerbachDials.dll: lays working faces and needles over the painted dials of our cockpits, in flight, in the view from the seat and in the part itself (seen through the glass).
// No model is changed: Dials/dials.cfg says where the painted dials are. A cockpit without an entry there keeps its painted dials. Needs no other plugin.
// Real flight data: airspeed, altitude, climb, heading, horizon, turn, slip, fuel (share of the craft's liquid fuel), clock (KSP's universal time).
// Estimated from the engine's power: rpm, boost, oil pressure, coolant. Volts follow the electric charge. Oxygen stands still.
using System;
using System.Collections.Generic;
using UnityEngine;

[assembly: System.Reflection.AssemblyTitle("KerbachDials")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    class Cockpit
    {
        public DialFamily family; public string[] dials; public float revs;
        static Dictionary<string, Cockpit> all;
        public static Cockpit Of(Part part)
        {
            if (all == null) Read();
            if (part.partInfo == null || part.partInfo.internalConfig == null) return null;
            string name = part.partInfo.internalConfig.GetValue("name");
            Cockpit c;
            return name != null && all.TryGetValue(name, out c) ? c : null;
        }
        static void Read()
        {
            all = new Dictionary<string, Cockpit>();
            Dictionary<string, DialFamily> families = new Dictionary<string, DialFamily>();
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("KERBACH_DIAL_FAMILY"))
            {
                DialFamily f = new DialFamily { texture = node.GetValue("texture") };
                foreach (string c in node.GetValues("colour")) f.Colour(c);
                foreach (ConfigNode face in node.GetNodes("FACE")) f.Face(face.GetValue("name"), face.GetValue("cell"), face.GetValues("part"));
                families[node.GetValue("name")] = f;
            }
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("KERBACH_DIALS"))
            {
                DialFamily f;
                if (!families.TryGetValue(node.GetValue("family") ?? "", out f)) { Debug.LogWarning("[KerbachDials] no family for " + node.GetValue("cockpit")); continue; }
                all[node.GetValue("cockpit")] = new Cockpit { family = f, dials = node.GetValues("dial"), revs = Panel.Number(node.GetValue("rpm")) };
            }
            Debug.Log("[KerbachDials] " + all.Count + " cockpits with working dials");
        }
    }

    /// <summary>The mesh of one panel in the scene.</summary>
    class Shown
    {
        readonly GameObject made; readonly Mesh mesh; readonly Panel panel; readonly Material material;
        public bool Alive { get { return made != null; } }
        public Vector3 Place { get { return made.transform.TransformPoint(mesh.bounds.center); } }
        public Shown(Cockpit cockpit, Transform office)
        {
            Texture2D picture = GameDatabase.Instance.GetTexture(cockpit.family.texture, false);
            if (picture == null) throw new Exception("no picture " + cockpit.family.texture);
            panel = new Panel(cockpit.family, cockpit.dials);
            mesh = new Mesh { name = "KerbachDials" };
            mesh.MarkDynamic();
            mesh.vertices = panel.vertices; mesh.normals = panel.normals; mesh.uv = panel.uv; mesh.triangles = panel.triangles;
            mesh.RecalculateBounds();                                                    // the faces hold all needles, so it stays right
            Shader shader = Shader.Find("KSP/Diffuse");
            Renderer painted = office.GetComponent<Renderer>();
            material = new Material(shader != null ? shader : painted.sharedMaterial.shader) { mainTexture = picture };
            made = new GameObject("KerbachDials");
            made.layer = office.gameObject.layer;                                        // KSP lights and draws interiors in a layer of their own
            made.transform.SetParent(office, false);
            made.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = made.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        public void Move(Readings now) { panel.Move(now); mesh.vertices = panel.vertices; }
        public void Remove() { if (made != null) UnityEngine.Object.Destroy(made); UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(material); }
    }

    /// <summary>One cockpit of a loaded craft: its panel in the part and, while KSP keeps the interior, the one there.</summary>
    class Instruments
    {
        readonly Part part; readonly Cockpit cockpit; readonly Readings now = new Readings();
        readonly List<ModuleEngines> engines = new List<ModuleEngines>();
        Shown outside, inside; bool noOutside; InternalModel inFor;
        float lastRead;
        static int liquid, charge;

        public Instruments(Part part, Cockpit cockpit)
        {
            this.part = part; this.cockpit = cockpit; now.fullRevs = cockpit.revs; now.oxygen = 0.9f;
            if (liquid == 0) { liquid = PartResourceLibrary.Instance.GetDefinition("LiquidFuel").id; charge = PartResourceLibrary.Instance.GetDefinition("ElectricCharge").id; }
        }
        static Shown Put(Cockpit cockpit, Transform office, Part part, string where)
        {
            if (office == null) { Debug.LogWarning("[KerbachDials] " + part.partInfo.title + ": no panel " + where); return null; }
            try { Shown s = new Shown(cockpit, office); Debug.Log("[KerbachDials] " + part.partInfo.title + ": " + cockpit.dials.Length + " dials " + where); return s; }
            catch (Exception e) { Debug.LogException(e); return null; }
        }

        /// <summary>Twice a second: new interior, engines gained or lost, slow readings.</summary>
        public void Look()
        {
            if (outside == null && !noOutside) { outside = Put(cockpit, part.FindModelTransform("Office"), part, "outside"); noOutside = outside == null; }
            InternalModel model = part.internalModel;
            if (model != inFor || inside != null && !inside.Alive)
            {
                if (inside != null) { inside.Remove(); inside = null; }
                inFor = model;
                if (model != null) inside = Put(cockpit, model.FindModelTransform("Office"), part, "inside");
            }
            int before = engines.Count; engines.Clear();
            foreach (Part p in part.vessel.parts)
            {
                ModuleEngines best = null;                                              // an engine with several modes counts once, as the mode that runs
                foreach (PartModule m in p.Modules)
                {
                    ModuleEngines e = m as ModuleEngines;
                    if (e != null && e.propellants.Exists(q => q.id == liquid) && (best == null || e.EngineIgnited && !best.EngineIgnited)) best = e;
                }
                if (best != null) engines.Add(best);
            }
            Vector3 right = part.partTransform.right, middle = part.partTransform.position;
            engines.Sort((a, b) => Vector3.Dot(a.part.transform.position - middle, right).CompareTo(Vector3.Dot(b.part.transform.position - middle, right)));
            int n = Mathf.Max(1, engines.Count);
            if (n != before || now.revs.Length != n)
            {
                float air = Air();
                Array.Resize(ref now.power, n); Array.Resize(ref now.revs, n); Array.Resize(ref now.oil, n);
                int had = now.heat.Length; Array.Resize(ref now.heat, n);
                for (int i = lastRead == 0f ? 0 : had; i < n; i++) now.heat[i] = air;
            }
            double amount, most;
            part.vessel.GetConnectedResourceTotals(liquid, out amount, out most); now.fuel = most > 0 ? (float)(amount / most) : 0f;
            part.vessel.GetConnectedResourceTotals(charge, out amount, out most); now.volts = most > 0 && amount > 0 ? 20f + 7f * (float)(amount / most) : 0f;
        }
        float Air() { return part.vessel.atmDensity > 0 ? Mathf.Clamp((float)part.vessel.atmosphericTemperature - 273f, -60f, 60f) : 0f; }

        /// <summary>Whether the panel is worth moving, and how many seconds it may wait.</summary>
        float Wait(Kerbal looking, bool interior)
        {
            if (looking != null && looking.InPart == part || interior && part.vessel == FlightGlobals.ActiveVessel) return 0f;
            Camera camera = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null;
            if (outside == null || camera == null) return -1f;
            float far = (outside.Place - camera.transform.position).sqrMagnitude;
            return far > 40f * 40f ? -1f : far > 12f * 12f ? 0.1f : 0.03f;
        }
        public void Update(Kerbal looking, bool interior)
        {
            Engines(Time.deltaTime);                                                    // these need time to warm up, seen or not
            float wait = Wait(looking, interior);
            if (wait < 0f || Time.time - lastRead < wait) return;
            Read(Time.time - lastRead); lastRead = Time.time;
            if (outside != null && outside.Alive) outside.Move(now);
            if (interior && inside != null && inside.Alive) inside.Move(now);
        }
        void Engines(float dt)
        {
            for (int i = 0; i < now.revs.Length; i++)
            {
                ModuleEngines e = i < engines.Count ? engines[i] : null;
                bool runs = e != null && e.part != null && e.EngineIgnited && !e.flameout;
                float power = runs ? Mathf.Clamp01(e.currentThrottle) : 0f;
                now.power[i] = power;
                now.revs[i] = Mathf.MoveTowards(now.revs[i], runs ? 0.22f + 0.78f * Mathf.Sqrt(power) : 0f, dt * 0.5f);
                now.oil[i] = Mathf.Lerp(now.oil[i], now.revs[i] > 0.05f ? 0.40f + 0.25f * now.revs[i] : 0f, dt * 0.8f);
                now.heat[i] = Mathf.Lerp(now.heat[i], runs ? 72f + 32f * power : Air(), dt * (runs ? 0.03f : 0.008f));
            }
        }
        void Read(float dt)
        {
            Vessel vessel = part.vessel;
            Transform body = part.partTransform;                                        // our cockpits: +Y is the nose, -Z the roof
            Vector3 nose = body.up, roof = -body.forward, right = Vector3.Cross(roof, nose), up = vessel.upAxis;
            now.airspeed = (float)vessel.indicatedAirSpeed;
            now.altitude = (float)vessel.altitude;
            now.climb = (float)vessel.verticalSpeed;
            now.pitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(nose, up), -1f, 1f)) * Mathf.Rad2Deg;
            Vector2 sky = new Vector2(Vector3.Dot(right, up), Vector3.Dot(roof, up));
            if (sky.sqrMagnitude > 1e-4f) now.sky = sky.normalized;                     // straight up or down: keeps the last one
            Vector3 north = vessel.north, east = vessel.east;
            now.heading = Mathf.Repeat(Mathf.Atan2(Vector3.Dot(nose, east), Vector3.Dot(nose, north)) * Mathf.Rad2Deg, 360f);
            float soft = Mathf.Clamp01(dt * 4f);
            Rigidbody rb = part.rb != null ? part.rb : vessel.rootPart.rb;
            now.turn = Mathf.Lerp(now.turn, rb == null || vessel.packed ? 0f : Vector3.Dot(rb.angularVelocity, up) * Mathf.Rad2Deg, soft);
            Vector3 felt = (Vector3)(vessel.graviticAcceleration - vessel.acceleration);
            float down = Vector3.Dot(felt, -roof), side = Vector3.Dot(felt, right);
            if (vessel.packed || felt.sqrMagnitude < 0.01f) { down = Vector3.Dot(-up, -roof); side = Vector3.Dot(-up, right); }
            now.slip = Mathf.Lerp(now.slip, Mathf.Clamp(Mathf.Atan2(side, Mathf.Max(0.01f, down)) * Mathf.Rad2Deg, -24f, 24f), soft);
            now.clock = (float)(Planetarium.GetUniversalTime() % KSPUtil.dateTimeFormatter.Day);
        }
        public void Remove() { if (outside != null) outside.Remove(); if (inside != null) inside.Remove(); }
    }

    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class KerbachDials : MonoBehaviour
    {
        readonly Dictionary<Part, Instruments> all = new Dictionary<Part, Instruments>();
        readonly List<Part> gone = new List<Part>();
        readonly HashSet<Part> broken = new HashSet<Part>();
        float next;

        void LateUpdate()
        {
            if (!FlightGlobals.ready) return;
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + 0.5f; Look(); }
            CameraManager cameras = CameraManager.Instance;
            CameraManager.CameraMode mode = cameras != null ? cameras.currentCameraMode : CameraManager.CameraMode.Flight;
            bool interior = mode == CameraManager.CameraMode.IVA || mode == CameraManager.CameraMode.Internal;
            Kerbal looking = mode == CameraManager.CameraMode.IVA ? cameras.IVACameraActiveKerbal : null;
            foreach (KeyValuePair<Part, Instruments> pair in all) if (pair.Key != null && pair.Key.vessel != null) Try(pair.Key, () => pair.Value.Update(looking, interior));
            Clear();
        }
        void Look()
        {
            foreach (Vessel vessel in FlightGlobals.VesselsLoaded) if (vessel != null && vessel.parts != null) foreach (Part part in vessel.parts)
            {
                if (part == null || broken.Contains(part)) continue;
                Instruments i;
                if (!all.TryGetValue(part, out i))
                {
                    Cockpit c = Cockpit.Of(part);
                    if (c == null) continue;
                    all[part] = i = new Instruments(part, c);
                }
                Try(part, i.Look);
            }
            foreach (Part part in all.Keys) if (part == null || part.State == PartStates.DEAD) gone.Add(part);
            Clear();
        }
        /// <summary>A panel that fails once is taken away, so that it can't fill the log.</summary>
        void Try(Part part, Action what)
        {
            try { what(); }
            catch (Exception e) { Debug.LogException(e); broken.Add(part); gone.Add(part); }
        }
        void Clear()
        {
            foreach (Part part in gone) { Instruments i; if (all.TryGetValue(part, out i)) { i.Remove(); all.Remove(part); } }
            gone.Clear();
        }
        void OnDestroy() { foreach (Instruments i in all.Values) i.Remove(); all.Clear(); }
    }
}
