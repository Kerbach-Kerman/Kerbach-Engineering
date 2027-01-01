// Trial of our own base system: plain blocks, a runway and two launch sites, put into the world by our code. Written from scratch against KSP's own classes.
// A test plugin: it lives in GameData/KerbachBaseTrial of a test copy of KSP and never goes into the mod. What is checked: ../qa/BaseTests.cs.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace KerbachEngineering.BaseTrial
{
    // At the first main menu, when KSP has set up its planets. "wait = True" in places.cfg leaves it to the test.
    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class Starter : MonoBehaviour
    {
        void Start()
        {
            DontDestroyOnLoad(gameObject);
            GameEvents.onLevelWasLoaded.Add(Loaded);
            GameEvents.OnVesselRollout.Add(Rollout);
            if (Bases.File_().GetValue("wait") != "True") Put();
        }

        void OnDestroy() { GameEvents.onLevelWasLoaded.Remove(Loaded); GameEvents.OnVesselRollout.Remove(Rollout); }

        // KSP sets every new craft on solid ground before physics starts, and at sea that is the sea bed: run 1 went down 291 m and broke up.
        // These three are what KSP sets itself for a craft that starts in the water.
        void Rollout(ShipConstruct ship)
        {
            Vessel v = FlightGlobals.ActiveVessel;
            if (v == null || v.launchedFrom != Bases.Water || !v.packed) return;
            v.Landed = false;
            v.Splashed = true;
            v.skipGroundPositioning = true;
            Debug.Log("[KerbachBaseTrial] " + v.vesselName + " starts on the water");
        }

        public void Put() { StartCoroutine(Bases.Put()); }

        // BDArmory adds up its damage in a field that KSP neither saves nor sets back, so without this a new game would start with the hits of the last one.
        void Loaded(GameScenes scene)
        {
            float most = 0;
            foreach (DestructibleBuilding b in Bases.Bunkers.Where(b => b != null)) { most = Mathf.Max(most, b.FacilityDamageFraction); b.FacilityDamageFraction = 0; }
            if (most > 0) Debug.Log("[KerbachBaseTrial] damage carried into " + scene + " and cleared: " + most.ToString("0.0"));
            Bases.CarriedOver = Mathf.Max(Bases.CarriedOver, most);
        }
    }

    // KSP writes its own rounded place back into lat, lon and alt each time it sets a building down, so the error would grow with every scene. Ours starts from the file each time.
    public class City : PQSCity2
    {
        public double Latitude, Longitude, Height;
        [NonSerialized] public LaunchSite Own;       // null for a place without a launch site
        // In run 3 one of these held a launch site without start points: KSP's planet setup broke off in it, and KSP crashed soon after. So ours is set each time too.
        public override void Orientate() { lat = Latitude; lon = Longitude; alt = Height; launchSite = Own; base.Orientate(); }
    }

    public class Place
    {
        public string Name;
        public double Latitude, Longitude, Height;   // where it has to stand
        public PQSCity2 City;

        // metres beside its place on the ground. Ground and KSP's own buildings hang on the same planet, so this is what a player can see.
        public double OnGround
        {
            get
            {
                var zero = default(Planetarium.CelestialFrame);
                Planetarium.CelestialFrame.SetFrame(0, 0, 0, ref zero);
                return (LatLon.GetSurfaceNVector(zero, Latitude, Longitude) * (City.sphere.radius + Height) - (Vector3d)City.transform.localPosition).magnitude;
            }
        }

        // The same against KSP's exact sums. Differs from scene to scene: the planet's middle is 600 km away, where Unity's numbers go in steps of 6 cm.
        public double Off
        {
            get { return ((Vector3d)City.transform.position - City.celestialBody.GetWorldSurfacePosition(Latitude, Longitude, Height)).magnitude; }
        }
    }

    public static class Bases
    {
        public const string Runway = "KerbachTrialRunway", Water = "KerbachTrialWater";
        public const float Length = 600, Width = 30;
        const int Scenery = 15;                      // the layer of KSP's own buildings and ground
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        public static readonly List<Place> Places = new List<Place>();
        public static readonly List<DestructibleBuilding> Bunkers = new List<DestructibleBuilding>();   // weak, strong, then the 50
        public static GameObject Many;               // the 50, switched off until they are wanted
        public static bool Ready;
        public static string Problem = "";
        public static float CarriedOver;

        static string Folder { get { return Path.Combine(Path.GetFullPath(KSPUtil.ApplicationRootPath), "GameData", "KerbachBaseTrial", "PluginData"); } }
        static string FileName { get { return Path.Combine(Folder, "places.cfg"); } }
        public static ConfigNode File_() { return ConfigNode.Load(FileName) ?? new ConfigNode(); }

        public static IEnumerator Put()
        {
            if (Places.Count > 0) yield break;
            CelestialBody body = FlightGlobals.GetHomeBody();
            PQS sphere = body.pqsController;
            try
            {
                ConfigNode file = File_();
                if (!file.HasNode("RUNWAY")) { Search(sphere, file); Directory.CreateDirectory(Folder); file.Save(FileName); }
                Build(sphere, file);
                // the planet must call them like its own; if it was running already, it has its list
                typeof(PQS).GetMethod("ResetModList", Hidden).Invoke(sphere, null);
            }
            catch (Exception e) { Problem = (e.InnerException ?? e).ToString(); Debug.LogError("[KerbachBaseTrial] " + Problem); yield break; }
            // PQSCity2 takes its place in Start, one picture later
            for (int i = 0; i < 5; i++) yield return null;
            foreach (Place p in Places) Debug.Log(string.Format("[KerbachBaseTrial] {0}: placed {1}, {2:0.000} m off", p.Name, p.City.PositioningCompleted, p.Off));
            Ready = true;
        }

        // ---- where

        static readonly MethodInfo height = typeof(PQS).GetMethod("GetSurfaceHeight", Hidden, null, new[] { typeof(Vector3d), typeof(bool) }, null);

        static double Ground(PQS sphere, double latitude, double longitude)
        {
            return (double)height.Invoke(sphere, new object[] { LatLon.GetRelSurfaceNVector(latitude, longitude), true }) - sphere.radius;
        }

        // The flattest strip near the space center for the runway and 400 m beyond it, clear of KSP's buildings; and water deeper than 30 m off the coast.
        static void Search(PQS sphere, ConfigNode file)
        {
            double metre = 180 / (Math.PI * sphere.radius), best = double.MaxValue, la = 0, lo = 0;
            for (double a = -.36; a <= .24; a += .02)
            {
                if (a > -.2 && a < .05) continue;
                for (double o = -74.95; o <= -74.55; o += .02)
                {
                    double low = double.MaxValue, high = double.MinValue;
                    for (int x = -350; x <= 750 && high - low < best; x += 50)
                        for (int z = -60; z <= 200; z += 65) { double h = Ground(sphere, a + z * metre, o + x * metre); low = Math.Min(low, h); high = Math.Max(high, h); }
                    if (low > 5 && high - low < best) { best = high - low; la = a; lo = o; }
                }
            }
            if (best == double.MaxValue) throw new Exception("no flat place found");
            // the top lies a hand above the highest ground under it; the ground falls away from a flat slab by x * x / 2R
            double bottom = double.MaxValue, top = double.MinValue;
            for (int x = -300; x <= 300; x += 10)
                for (int z = -15; z <= 15; z += 5)
                { double h = Ground(sphere, la + z * metre, lo + x * metre) - (x * x + z * z) / (2 * sphere.radius); bottom = Math.Min(bottom, h); top = Math.Max(top, h); }
            ConfigNode n = file.AddNode("RUNWAY");
            n.AddValue("latitude", la.ToString("R")); n.AddValue("longitude", lo.ToString("R"));
            n.AddValue("height", (top + .25).ToString("R")); n.AddValue("thick", (top - bottom + 1.5).ToString("R")); n.AddValue("rough", best.ToString("0.00"));

            for (double o = -74.4; o < -73; o += .02)
            {
                double shallow = double.MinValue;
                for (int x = -300; x <= 300; x += 100) for (int z = -300; z <= 300; z += 100) shallow = Math.Max(shallow, Ground(sphere, -.05 + z * metre, o + x * metre));
                if (shallow > -30) continue;
                n = file.AddNode("WATER");
                n.AddValue("latitude", "-0.05"); n.AddValue("longitude", o.ToString("R")); n.AddValue("depth", (-shallow).ToString("0"));
                return;
            }
            throw new Exception("no deep water found");
        }

        // ---- what

        static void Build(PQS sphere, ConfigNode file)
        {
            double metre = 180 / (Math.PI * sphere.radius);
            ConfigNode n = file.GetNode("RUNWAY"), w = file.GetNode("WATER");
            double la = double.Parse(n.GetValue("latitude")), lo = double.Parse(n.GetValue("longitude")), height = double.Parse(n.GetValue("height"));
            float thick = float.Parse(n.GetValue("thick")), strength = float.Parse(file.GetValue("strength") ?? "150");

            // heading east; the craft starts at the west end
            GameObject model;
            City city = Town(sphere, Runway, la, lo, height, out model);
            Block(model.transform, "slab", new Vector3(0, -thick / 2, 0), new Vector3(Width, thick, Length), new Color(.45f, .45f, .47f));
            Site(sphere, city, "Kerbach trial runway", new Vector3(0, .05f, -Length / 2 + 20), EditorFacility.SPH);
            city.gameObject.SetActive(true);

            // 200 m in front of the craft, one on each side; KSP sets them on the ground by itself
            string[] names = { "weak", "strong" };
            for (int i = 0; i < 2; i++)
            {
                double a = la + (i == 0 ? 45 : -45) * metre, o = lo - 80 * metre;
                city = Town(sphere, "KerbachTrialBunker_" + names[i], a, o, Ground(sphere, a, o), out model);
                city.snapToSurface = true;
                Bunker(model.transform, names[i], Vector3.zero, strength * (i + 1));
                city.gameObject.SetActive(true);
            }

            // ten rows of five, north of the runway
            double ma = la + 130 * metre, mo = lo - 130 * metre;
            city = Town(sphere, "KerbachTrialMany", ma, mo, Ground(sphere, ma, mo), out model);
            city.snapToSurface = true;
            Many = new GameObject("fifty");
            Many.SetActive(false);
            Many.transform.SetParent(model.transform, false);
            for (int i = 0; i < 50; i++) Bunker(Many.transform, "many_" + i, new Vector3((i % 5 - 2) * 14, 0, (i / 5 - 4.5f) * 14), strength);
            city.gameObject.SetActive(true);

            // a launch site on the sea, with a post beside it to see where it is
            double wa = double.Parse(w.GetValue("latitude")), wo = double.Parse(w.GetValue("longitude"));
            city = Town(sphere, Water, wa, wo, 0, out model);
            city.setOnWaterSurface = true;
            Block(model.transform, "post", new Vector3(20, 0, 20), new Vector3(1, 8, 1), new Color(.8f, .3f, .1f));
            Site(sphere, city, "Kerbach trial water", new Vector3(0, .2f, 0), EditorFacility.SPH);
            city.gameObject.SetActive(true);
        }

        // Left switched off, so that nothing in it wakes before it is complete. Its own z points east.
        static City Town(PQS sphere, string name, double latitude, double longitude, double height, out GameObject model)
        {
            var root = new GameObject(name);
            root.SetActive(false);
            root.transform.SetParent(sphere.transform, false);
            model = new GameObject("model");
            model.transform.SetParent(root.transform, false);
            model.SetActive(false);
            City city = root.AddComponent<City>();
            city.sphere = sphere;
            city.objectName = city.displayobjectName = name;
            city.lat = city.Latitude = latitude; city.lon = city.Longitude = longitude; city.alt = city.Height = height;
            city.up = Vector3.up;
            city.objects = new[] { new PQSCity2.LodObject { visibleRange = 25000, objects = new[] { model } } };
            city.launchSite = null;
            city.spaceCenterFacility = null;
            // KSP turns it upright first and then by "rotation" round its own y
            Vector3 up = (Vector3)LatLon.GetRelSurfaceNVector(latitude, longitude);
            Vector3 east = Vector3.ProjectOnPlane((Vector3)(LatLon.GetRelSurfaceNVector(latitude, longitude + 1) - LatLon.GetRelSurfaceNVector(latitude, longitude)), up).normalized;
            city.rotation = Vector3.SignedAngle(Vector3.forward, Quaternion.Inverse(Quaternion.FromToRotation(Vector3.up, up)) * east, Vector3.up);
            Places.Add(new Place { Name = name, Latitude = latitude, Longitude = longitude, Height = height, City = city });
            return city;
        }

        static void Site(PQS sphere, City city, string title, Vector3 spawn, EditorFacility hangar)
        {
            var start = new GameObject("Spawn");
            start.transform.SetParent(city.transform, false);
            start.transform.localPosition = spawn;
            // the point a craft starts from must bear the site's own name, or KSP doesn't find it
            var point = new LaunchSite.SpawnPoint { name = city.name, spawnTransformURL = "Spawn" };
            var site = new LaunchSite(city.name, sphere.gameObject.name, title, new[] { point }, city.name, hangar);
            // KSP skips a site whose BundleName is null, in the list and at launch; "" counts as an ordinary one
            typeof(LaunchSite).GetField("BundleName", Hidden).SetValue(site, "");
            typeof(LaunchSite).GetField("prefabPath", Hidden).SetValue(site, "");
            typeof(LaunchSite).GetField("additionalprefabPaths", Hidden).SetValue(site, new string[0]);
            if (!site.Setup(city, new[] { sphere })) throw new Exception("KSP did not take the launch site " + city.name);
            city.launchSite = city.Own = site;
            if (!PSystemSetup.Instance.AddLaunchSite(site)) throw new Exception("KSP did not add the launch site " + city.name);
        }

        static void Bunker(Transform parent, string name, Vector3 at, float strength)
        {
            var host = new GameObject(name);
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            host.transform.localPosition = at;
            GameObject whole = Block(host.transform, "whole", new Vector3(0, 1, 0), new Vector3(8, 6, 8), new Color(.55f, .53f, .48f));    // 4 m above the ground, 2 m in it
            GameObject rubble = Block(host.transform, "rubble", new Vector3(0, -.6f, 0), new Vector3(9, 2.4f, 9), new Color(.25f, .23f, .2f));
            rubble.SetActive(false);
            DestructibleBuilding b = host.AddComponent<DestructibleBuilding>();
            b.id = "KerbachBaseTrial/" + name;       // what the save calls it; made from its place among KSP's objects if left to KSP
            b.preCompiledId = true;
            b.impactMomentumThreshold = strength;
            b.FxTarget = host.transform;
            b.CollapsibleObjects = new[] { new DestructibleBuilding.CollapsibleObject {
                collapseObject = whole, replacementObject = rubble, collapseBehaviour = DestructibleBuilding.CollapsibleObject.Behaviour.Disable, collapseDuration = .3f, repairDuration = .3f } };
            Bunkers.Add(b);
            host.SetActive(true);
        }

        static readonly Dictionary<Color, Material> paints = new Dictionary<Color, Material>();

        static GameObject Block(Transform parent, string name, Vector3 at, Vector3 size, Color color)
        {
            Material paint;
            if (!paints.TryGetValue(color, out paint)) paints[color] = paint = new Material(Shader.Find("KSP/Diffuse")) { color = color, mainTexture = Texture2D.whiteTexture };
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.layer = Scenery;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = at;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = paint;
            return block;
        }
    }
}
