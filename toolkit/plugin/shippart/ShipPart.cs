// A designed ship as one part in KSP: her shape, weight and price from the design, and in flight her water, engines, holes and fire. Rules and shapes: ../shipdesign; what needs no game: ShipBody.cs.
// KerbachWater (KerbachWater.dll) does the water outside. The part: toolkit/ship_designer_parts.py. The part's origin is her centre of mass; its child HullFrame stands on the keel amidships.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BDArmory.Damage;
using KerbachEngineering.Design;
using KerbachEngineering.Ships;
using KerbachEngineering.Water;
using UnityEngine;
using ShipFigures = KerbachEngineering.Design.ShipFigures;

[assembly: AssemblyTitle("KerbachShips")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssemblyDependency("BDArmory", 1, 0)]             // without BDArmory KSP doesn't load this plugin, and Module Manager drops the part
[assembly: KSPAssemblyDependency("KerbachWater", 1, 0)]

namespace KerbachEngineering
{
    public partial class KerbachShip : PartModule, IPartMassModifier, IPartCostModifier, IWaterHull
    {
        [KSPField(isPersistant = true)] public string design = "";          // ShipDesign.ToString
        [KSPField(isPersistant = true)] public string paint = "Haze gray";
        [KSPField(isPersistant = true)] public bool opened;                 // the window has come up by itself once
        // plain figures for strategy mods, which read them from the craft file
        [KSPField(isPersistant = true)] public float tonnes, horsepower, caliber, meters;
        // in flight: what is left of her, the fire, the share of aircraft it took, and the water in her rooms
        [KSPField(isPersistant = true)] public float left = -1, fire = 0, lost = 0; [KSPField(isPersistant = true)] public string rooms = "", screwsLost = "";

        [KSPField(guiActiveEditor = true, guiName = "Design")] public string shown = "";
        [KSPField(guiActiveEditor = true, guiName = "Paint"), UI_ChooseOption(scene = UI_Scene.Editor)] public string color = "Haze gray";
        [KSPField(isPersistant = true, guiActive = true, guiName = "Flooding and fire, times real speed"), UI_FloatRange(minValue = 1, maxValue = 60, stepIncrement = 1)] public float hurry = 30;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Engines"), UI_Toggle(enabledText = "Astern", disabledText = "Ahead")] public bool astern;
        [KSPField(isPersistant = true, guiActive = true, guiName = "Anchor"), UI_Toggle(enabledText = "Down: stops and holds her", disabledText = "Up")] public bool anchored;
        [KSPField(guiActive = true, guiName = "Saving the game")] public string saveText = "";
        [KSPField(guiActive = true, guiName = "List")] public string listText = "";
        [KSPField(guiActive = true, guiName = "Water inside")] public string waterText = "";
        [KSPField(guiActive = true, guiName = "Power")] public string engineText = "";
        [KSPField(guiActive = true, guiName = "Hit points")] public string leftText = "";
        [KSPField(guiActive = true, guiName = "Fire")] public string fireText = "";
        [KSPField(guiActive = true, guiName = "Last hit")] public string struck = "none";

        // for the tests; throttle and steer below -5: the player's own keys count
        public float throttle = -10, steer = -10;
        public readonly List<ShipAfloat.Strike> Strikes = new List<ShipAfloat.Strike>();
        public class Burst { public string Name, Kind, Where, From; public float Tnt, Kilograms, Along, HitPoints, Fire; }      // From: how the bomb was recognized
        public readonly List<Burst> Bursts = new List<Burst>();

        ShipPlan plan; ShipModel model; ShipAfloat body; Transform frame; readonly Dictionary<string, Mesh> filled = new Dictionary<string, Mesh>(); readonly List<Material> coats = new List<Material>();
        bool listening, settling, ready; float settleTime, ahead, inside, due, angle; Vector3 moment; double spent; int spentSteps; HitpointTracker tracker; bool looked; UndoStep undoStep;
        const float Every = .2f, Least = .01f;                              // seconds between two steps of flooding and fire; share of BDArmory's hit points that always stays

        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }
        public static string First { get { return ShipKind.All[0].First; } }
        public ShipPlan Plan { get { return plan; } } public ShipAfloat Body { get { return body; } }
        // of a carrier; null for other kinds
        public ShipDesign Made { get { var c = plan as CarrierPlan; return c == null ? null : c.d; } } public ShipFigures Figures { get { var c = plan as CarrierPlan; return c == null ? null : c.r; } } public bool FlightDeck { get { return body == null ? plan is CarrierPlan : body.FlightDeck; } }
        HitpointTracker Tracker { get { if (!looked) { looked = true; tracker = part.FindModuleImplementing<HitpointTracker>(); } return tracker; } }

        // ---- the water outside
        public WaterHull Hull { get { return body == null ? null : body.hull; } }
        public Transform HullFrame { get { return frame; } }
        public Vector3 RudderAt { get { return body.RudderAt; } }
        public float RudderArea { get { return body.RudderArea * body.drive.Wash(ahead, body.Density); } }
        public float RudderAngle { get { return angle; } }

        // ---- her state, also for the tests
        public float WaterInside { get { return inside; } }                             // t
        public float Thrust { get { return body.drive.thrust; } }                       // kN
        public float EnginesAt { get { return body.drive.now; } }                       // share of full power, minus: astern
        public float Power { get { return body.Power; } }
        public double StepCost { get { return spentSteps == 0 ? 0 : spent / spentSteps; } }     // ms of our own code in a physics step, without KerbachWater
        public float Fire { get { return body.blaze.fire; } } public float Left { get { return body.blaze.left; } } public bool BurntOut { get { return body.blaze.BurntOut; } }
        public float Share { get { return body == null ? 1 : Mathf.Clamp(body.blaze.left / body.blaze.full, Least, 1); } }
        public float BarShows { get { return Tracker.Hitpoints / Tracker.GetMaxHitpoints(); } }
        public void Try(float hitPointsLeft, float burning) { body.blaze.left = hitPointsLeft; body.blaze.fire = burning; }
        /// <summary>How fast she makes way, m/s, minus: astern.</summary>
        public float Ahead { get { return ahead; } }
        Vector3 Up { get { return frame.InverseTransformDirection(FlightGlobals.getUpAxis(vessel.mainBody, frame.position)); } }
        float Height { get { return (float)FlightGlobals.getAltitudeAtPos((Vector3d)frame.position, vessel.mainBody); } }
        public float List { get { Vector3 u = Up; return Mathf.Atan2(-u.x, -u.z) * Mathf.Rad2Deg; } }              // plus: to starboard
        public float Trim { get { return -Mathf.Asin(Mathf.Clamp(Up.y, -1, 1)) * Mathf.Rad2Deg; } }                // plus: by the bow
        public float DraftHere { get { return body.Floats((float)vessel.mainBody.oceanDensity); } }                // how deep she should lie in this planet's sea
        public float DraftNow { get { return -Height; } }
        public float SteadyHere { get { return body.Steady((float)vessel.mainBody.oceanDensity); } }
        public float length { get { return plan.length; } } public float weight { get { return plan.weight; } } public float deck { get { return plan.deck; } } public float beam { get { return plan.beam; } } public float depth { get { return body == null ? plan.deck : body.Top; } } public float keel { get { return plan.keel; } }

        // ---- the design

        [KSPAction("Anchor up or down")]
        public void TurnAnchor(KSPActionParam p) { anchored = !anchored; }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Design ship")]
        public void DesignShip() { ShipDesigner.Open(part); }

        // while the game loads: the copy in the parts list gets its shape too, for its picture
        public override void OnLoad(ConfigNode node)
        {
            if (HighLogic.LoadedScene != GameScenes.LOADING) return;
            try { Rebuild(); } catch (Exception e) { Debug.LogError("[KerbachShips] " + part.name + ": " + e); }
        }

        public override void OnStart(StartState state)
        {
            Rebuild(); color = paint; Pilot(); StartCoroutine(Toughen());
            var choose = Fields["color"].uiControlEditor as UI_ChooseOption; if (choose != null) { choose.options = choose.display = ShipPaint.Names; choose.onFieldChanged = (f, o) => { if (color != paint) Take(design, color); }; }
            if (HighLogic.LoadedSceneIsEditor) StartCoroutine(Late());
            if (!HighLogic.LoadedSceneIsFlight) return;
            body = ShipAfloat.Of(plan, model); part.CoMOffset = Balance();
            if (vessel != null && vessel.mainBody != null && vessel.mainBody.ocean) body.Sea((float)vessel.mainBody.oceanDensity);
            if (left >= 0) { body.blaze.left = Mathf.Min(left, body.blaze.full); body.blaze.fire = fire; body.blaze.lost = lost; } body.Read(rooms); for (int i = 0; i < screwsLost.Length && i < body.drive.lost.Length; i++) body.drive.lost[i] = screwsLost[i] == '1';
            inside = body.Weigh(out moment); StartCoroutine(DragCube()); TimingManager.FixedUpdateAdd(TimingManager.TimingStage.FashionablyLate, Sail); listening = true; ShipEffects.Of(this);
        }
        IEnumerator Late() { yield return null; yield return null; if (Count()) Rebuild(); Arrange(); Undo.Remember(); }

        public override void OnSave(ConfigNode node)
        {
            if (body == null || !HighLogic.LoadedSceneIsFlight) return; Note();
            foreach (var one in new Dictionary<string, string> { { "left", F(left) }, { "fire", F(fire) }, { "lost", F(lost) }, { "rooms", rooms }, { "screwsLost", screwsLost } }) node.SetValue(one.Key, one.Value, true);
        }
        static string F(float x) { return x.ToString("R", CultureInfo.InvariantCulture); }
        void Note() { left = body.blaze.left; fire = body.blaze.fire; lost = body.blaze.lost; rooms = body.Write(); screwsLost = string.Join("", body.drive.lost.Select(x => x ? "1" : "0").ToArray()); }

        void OnDestroy()
        {
            if (listening) TimingManager.FixedUpdateRemove(TimingManager.TimingStage.FashionablyLate, Sail);
            foreach (Mesh one in filled.Values) if (one != null) Destroy(one); foreach (Material one in coats) if (one != null) Destroy(one);
        }

        /// <summary>From the window or the menu: another design or paint.</summary>
        public void Take(string wanted, string coat)
        {
            Undo.Begin(); float was = plan.deck - plan.keel; design = wanted; paint = color = coat; Rebuild(); Shift(plan.deck - plan.keel - was); Arrange(); Pilot(); Undo.Remember();
            settleTime = .3f; if (!settling) StartCoroutine(Settle());
        }
        // what stands on her deck moves with it: the part's origin is her centre of mass
        void Shift(float higher)
        {
            if (Mathf.Abs(higher) < 1e-4f) return; var move = new Vector3(0, 0, -higher);
            foreach (Part child in part.children) { child.attPos0 += move; child.transform.position += part.transform.TransformDirection(move); }
        }
        IEnumerator Settle()
        {
            settling = true; while (settleTime > 0 || Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }     // one drag is one step to undo
            settling = false; part.SendMessage("GeometryPartModuleRebuildMeshData", SendMessageOptions.DontRequireReceiver); if (!ShipDesigner.Refit(this)) Undo.End();
        }

        void Rebuild()
        {
            if (design == "") design = First; ShipKind kind = ShipKind.Of(design); string shape = design; if (kind == null) { Debug.LogError("[KerbachShips] this version knows no ship of the kind \"" + ShipKind.KeyOf(design) + "\"; a carrier stands in for her"); kind = ShipKind.All[0]; shape = kind.First; }      // the saved line stays as it is
            plan = kind.Plan(shape); if (shape == design) design = plan.line; model = plan.Model(Apart);
            frame = One("HullFrame"); frame.localPosition = new Vector3(0, 0, plan.keel);
            foreach (string skin in ShipPaint.Skins) { PartMesh data; model.skins.TryGetValue(skin, out data); Transform t = One("Ship_" + skin); Mesh m = Shape(skin, data); t.GetComponent<MeshFilter>().sharedMesh = m; t.gameObject.SetActive(m.vertexCount > 0); }
            List<Transform> solids = Copies("Hull", model.solids.Count); for (int i = 0; i < solids.Count; i++) Solid(solids[i], i, model.solids[i].Select(ShipBuilder.Ready).ToArray());
            Dress(); part.ResetModelRenderersCache(); shown = kind.Family.Name(plan.line); tonnes = Mathf.Round(plan.weight); horsepower = plan.horsepower; caliber = plan.caliber; meters = plan.length; ready = true; Stock();
            if (HighLogic.LoadedScene != GameScenes.LOADING) part.UpdateMass();
        }

        Transform One(string name) { Transform t = part.FindModelTransform(name); if (t == null) throw new Exception(part.name + " has nothing called " + name); return t; }
        // one mesh for each part: the model's own is shared by all copies
        Mesh Fresh(string key) { Mesh to; if (!filled.TryGetValue(key, out to) || to == null) filled[key] = to = new Mesh { name = "KerbachShip_" + key }; to.Clear(); return to; }
        Mesh Shape(string key, PartMesh data)
        {
            Mesh to = Fresh(key); if (data == null || data.triangles.Count == 0) return to;
            to.SetVertices(data.vertices); to.SetNormals(data.normals); to.SetUVs(0, data.uv); to.SetTriangles(data.triangles, 0); to.RecalculateBounds(); return to;
        }
        List<Transform> Copies(string name, int count)
        {
            List<Transform> all = part.FindModelTransforms(name).ToList(); if (all.Count == 0) throw new Exception(part.name + " has nothing called " + name);
            while (all.Count < count) { GameObject copy = Instantiate(all[0].gameObject, all[0].parent, false); copy.name = name; all.Add(copy.transform); }
            while (all.Count > count) { Transform last = all[all.Count - 1]; all.RemoveAt(all.Count - 1); last.name = "gone"; last.SetParent(null, false); last.gameObject.SetActive(false); Destroy(last.gameObject); } return all;
        }
        void Solid(Transform t, int i, Vector3[] corners)
        {
            var c = t.GetComponent<MeshCollider>(); if (c == null) throw new Exception(t.name + " has no collision shape"); Mesh to = Fresh("Hull" + i);
            to.vertices = corners; to.triangles = Enumerable.Range(0, corners.Length - 2).SelectMany(k => new[] { k, k + 1, k + 2 }).ToArray(); to.RecalculateBounds();     // Unity makes the convex shape from the corners alone
            if (i > 0) c.isTrigger = false;                                 // KSP makes a part's first one a trigger until its modules have started; a copy would stay one
            c.sharedMesh = null; c.convex = true; c.sharedMesh = to;
        }

        void Dress()
        {
            foreach (string skin in ShipPaint.Skins)
            {
                var look = One("Ship_" + skin).GetComponent<Renderer>(); if (look == null) continue; string name = "KerbachShip_" + skin; Material coat = coats.FirstOrDefault(c => c.name == name);
                if (coat == null) coats.Add(coat = new Material(look.sharedMaterial) { name = name }); coat.color = ShipPaint.Of(paint, skin);
                // the picture too: a copied part comes with the coat of the one it was copied from
                string picture; float size; ShipPaint.Picture(paint, skin, out picture, out size); Texture2D image = GameDatabase.Instance.GetTexture(ShipPaint.Folder + picture, false);
                if (image != null) { coat.mainTexture = image; coat.mainTextureScale = Vector2.one / size; } else Debug.LogWarning("[KerbachShip] no picture " + ShipPaint.Folder + picture); look.sharedMaterial = coat;
            }
        }

        // Before a launch KSP asks how low every part reaches. It has measured the shapes from the parts list, before this design was built. KSP calls this by its name (as in LandingGear.cs)
        public void OnPutToGround(PartHeightQuery query)
        {
            if (!ready) Rebuild(); query.lowestOnParts[part] = model.solids.SelectMany(s => s).Min(c => frame.TransformPoint(ShipBuilder.Ready(c)).y); query.lowestPoint = query.lowestOnParts.Values.Min();
        }

        IEnumerator DragCube()
        {
            yield return null; while (!FlightGlobals.ready) yield return null;
            DragCube cube = DragCubeSystem.Instance.RenderProceduralDragCube(part); part.DragCubes.ClearCubes(); part.DragCubes.Cubes.Add(cube); part.DragCubes.ResetCubeWeights();
        }

        // ---- weight and price. Her armor is in her weight already, so what BDArmory adds by the part's box is taken off again. KSP adds the water at her centre of mass; Sail turns her to where it really is

        float Extra(bool cost) { HitpointTracker t = Tracker; return t == null ? 0 : cost ? t.armorCost + t.HullCostAdjust : t.armorMass + t.HullMassAdjust; }
        public float GetModuleMass(float defaultMass, ModifierStagingSituation situation) { return plan == null ? 0 : plan.weight - GunTonnes - defaultMass - Extra(false) + inside; }
        public ModifierChangeWhen GetModuleMassChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }
        public float GetModuleCost(float defaultCost, ModifierStagingSituation situation) { return plan == null ? 0 : plan.cost - GunCost - defaultCost - Extra(true); }
        public ModifierChangeWhen GetModuleCostChangeWhen() { return ModifierChangeWhen.CONSTANTLY; }

        IEnumerator Toughen()
        {
            for (int i = 0; i < 3; i++)
            {
                yield return i == 0 ? null : new WaitForSeconds(1); HitpointTracker t = Tracker; if (t == null) yield break;
                // her plates are set in our window
                foreach (string name in new[] { "Armor", "ArmorTypeNum", "HullTypeNum", "guiArmorTypeString", "guiHullTypeString", "armorMass", "armorCost" }) { BaseField f = t.Fields[name]; if (f != null) f.guiActive = f.guiActiveEditor = false; }
            }
        }

        // ---- at sea

        void Sail()
        {
            if (part == null || part.rb == null || vessel == null || vessel.packed || !vessel.loaded || frame == null || body == null || !vessel.mainBody.ocean) return;
            var watch = System.Diagnostics.Stopwatch.StartNew(); float step = TimeWarp.fixedDeltaTime; Vector3 up = Up; float height = Height;
            due += step;
            if (due >= Every)
            {
                body.Flood(up, height, due, hurry); due = 0; lost = body.blaze.lost; Keep(); Supply();
            }
            inside = body.Weigh(out moment); float g = KerbachWater.Gravity(frame.position, vessel.mainBody);
            if (inside > 0) part.AddTorque(frame.TransformDirection(Vector3.Cross(moment / inside - frame.InverseTransformPoint(part.rb.worldCenterOfMass), up * (-inside * g))));
            Moor(part.rb.velocity + Krakensbane.GetFrameVelocityV3f(), frame.TransformDirection(up));
            float ask = anchored ? 0 : throttle > -5 ? throttle : vessel.ctrlState.mainThrottle * (astern ? -1 : 1), turn = steer > -5 ? steer : vessel.ctrlState.yaw; angle = Mathf.MoveTowards(angle, Mathf.Clamp(turn, -1, 1) * 35, 5 * step);
            Vector3 move = frame.InverseTransformDirection(part.rb.velocity + Krakensbane.GetFrameVelocityV3f()), spin = frame.InverseTransformDirection(part.rb.angularVelocity); ahead = move.y;
            // velocity: of the centre of mass; its difference to the keel is too small for engines and planes
            body.Push(new WaterState { up = up, height = height, velocity = move, spin = spin, gravity = g, density = (float)vessel.mainBody.oceanDensity, step = step, mass = part.rb.mass }, ask, (at, push) => part.AddForceAtPosition(frame.TransformDirection(push), frame.TransformPoint(at)));
            spent += watch.Elapsed.TotalMilliseconds; spentSteps++;
        }

        // the anchor: first she stops, then the place where she has nearly stopped is hers. Near the ground KSP holds the planet still and moves only the world's origin, so a place seen from the planet's middle stays
        void Moor(Vector3 speed, Vector3 up)
        {
            if (!anchored) { held = false; return; } Vector3d here = (Vector3d)part.rb.worldCenterOfMass - vessel.mainBody.position; if (!held && Vector3.ProjectOnPlane(speed, up).magnitude < Anchor.Slow) { held = true; place = here; }
            Vector3 off = held ? (Vector3)(here - place) : Vector3.zero; if (off.magnitude > 200) { held = false; return; }       // moved by someone else
            part.rb.AddForce(Anchor.Hold(up, speed, off, held), ForceMode.Acceleration); part.rb.AddTorque(Anchor.Still(part.rb.angularVelocity), ForceMode.Acceleration);
        }
        bool held; Vector3d place;
        /// <summary>Does she lie so still that KSP saves? It refuses while a craft moves over the ground or water.</summary>
        public bool Steady { get { return vessel.srfSpeed < .1; } }

        // flight only: the thin lines on deck, by the camera's distance
        void Fade()
        {
            Camera eye = FlightCamera.fetch == null ? null : FlightCamera.fetch.mainCamera; if (eye == null || !FlightDeck) return; Vector3 at = frame.InverseTransformPoint(eye.transform.position), near = new Vector3(Mathf.Clamp(at.x, -beam / 2, beam / 2), Mathf.Clamp(at.y, -length / 2, length / 2), -deck), way = near - at; float far = Mathf.Max(1, way.magnitude);
            float dots = eye.pixelHeight / (2 * Mathf.Tan(eye.fieldOfView * Mathf.Deg2Rad / 2)) / far;
            foreach (string skin in ShipPaint.Skins)
            {
                if (ShipPaint.Thin(skin) <= 0) continue; float show = ShipPaint.Shown(skin, way / far, dots), was; if (shows.TryGetValue(skin, out was) && Mathf.Abs(was - show) < .01f && (show > 0) == (was > 0)) continue; shows[skin] = show;
                string name = "KerbachShip_" + skin; Material coat = coats.FirstOrDefault(c => c.name == name); if (coat != null) coat.color = Color.Lerp(ShipPaint.LikeDeck(paint), ShipPaint.Of(paint, skin), show); var look = One("Ship_" + skin).GetComponent<Renderer>(); if (look != null) look.enabled = show > 0;
            }
        }
        readonly Dictionary<string, float> shows = new Dictionary<string, float>();

        // KSP goes on calling her "on the launch pad" until she has moved, and other mods and the map believe it. Once she has floated freely for three seconds she counts as splashed down; KSP keeps that by itself
        void Afloat()
        {
            if (vessel.situation != Vessel.Situations.PRELAUNCH || vessel.packed || !vessel.Splashed || Height >= 0) { afloat = 0; return; }
            if (Mathf.Abs(DraftNow - DraftHere) > 1.5f || Mathf.Abs((float)vessel.verticalSpeed) > 1) { afloat = 0; return; } afloat += Time.deltaTime; if (afloat < 3) return;
            Vessel.Situations was = vessel.situation; vessel.situation = Vessel.Situations.SPLASHED; GameEvents.onVesselSituationChange.Fire(new GameEvents.HostedFromToAction<Vessel, Vessel.Situations>(vessel, was, Vessel.Situations.SPLASHED)); Debug.Log("[KerbachShips] " + vessel.vesselName + " floats: no longer before launch");
        }
        float afloat;

        void Update()
        {
            if (listening && frame != null && body != null && vessel != null && vessel.mainBody != null) { Afloat(); if (Time.frameCount % 3 == 0) Fade(); }
            if (!listening || frame == null || vessel == null || vessel.mainBody == null || Time.frameCount % 15 != 0) return; float list = List, trim = Trim; Blaze b = body.blaze;
            listText = Mathf.Abs(list).ToString("0.0") + "° to " + (list >= 0 ? "starboard" : "port") + ", " + Mathf.Abs(trim).ToString("0.0") + "° by the " + (trim >= 0 ? "bow" : "stern");
            waterText = inside.ToString("N0") + " t, " + body.Holed + " compartments holed"; saveText = Steady ? "lies still" : "moves, " + vessel.srfSpeed.ToString("0.0") + " m/s" + (anchored ? ", stopping" : ": drop the anchor"); engineText = anchored && Power > 0 ? "stopped, the anchor is down" : Power <= 0 ? "none" : (Mathf.Abs(body.drive.now) * 100).ToString("0") + " % " + (body.drive.now < 0 ? "astern" : "ahead") + (Power < 1 ? ", half the machinery is out" : "") + (body.drive.Left < body.drive.screws.Length ? ", " + body.drive.Left + " propellers left" : "");
            leftText = b.left.ToString("N0") + " of " + b.full.ToString("N0") + (b.BurntOut ? ", burnt out" : ""); fireText = b.fire <= 0 ? "none" : (b.fire * 100).ToString("0") + " %";
        }

        // ---- hits (ShipHits.cs)

        /// <summary>BDArmory's bar shows what is left of the ship.</summary>
        public void Keep() { if (Tracker != null) Tracker.Hitpoints = Tracker.GetMaxHitpoints() * Share; }
        public Vector3 Nearest(Vector3 point) { return body == null ? point : frame.TransformPoint(body.Nearest(frame.InverseTransformPoint(point))); }
        public float Away(Vector3 point) { return body == null ? 999 : body.Away(frame.InverseTransformPoint(point)); }
        public bool Within(Vector3 point) { return body != null && body.Within(frame.InverseTransformPoint(point)); }
        /// <summary>Stands it on the flight deck?</summary>
        public bool OnDeck(Vessel v) { if (body == null || v == null) return false; Vector3 p = frame.InverseTransformPoint(v.CoM); return -p.z > body.deck && -p.z < body.deck + 12 && body.FlightDeck && body.Over(p.x, p.y, 1); }

        /// <summary>An explosion or a shot at this point of the world. away: metres between the charge and the hull; tnt: kg. caliber, pierces: mm, for a shot that only makes a small hole.</summary>
        public ShipAfloat.Strike Struck(string kind, Vector3 point, float tnt, float away, float caliber, float pierces = 0)
        {
            if (body == null) return null; ShipAfloat.Strike s = body.Struck(kind, frame.InverseTransformPoint(point), tnt, away, caliber, pierces, FlightGlobals.getAltitudeAtPos((Vector3d)point, vessel.mainBody) < 0);
            if (Strikes.Count < 500) { Strikes.Add(s); Debug.Log("[KerbachShips] " + s.Told + string.Format(" ({0:0} kg TNT, {1:0.0} m away)", tnt, away)); } struck = s.Told; return s;
        }

        /// <summary>An explosion on or in her, above water. y: metres ahead of her middle; info: the bomb's part, if it is known.</summary>
        public BombKind Explodes(AvailablePart info, string from, float tnt, float y)
        {
            float kilograms = 0, pierces = 0, own = Charge(info);
            if (info != null) { if (info.partPrefab != null) kilograms = info.partPrefab.mass * 1000; if (info.partConfig != null && info.partConfig.HasValue("kerbachPierces")) float.TryParse(info.partConfig.GetValue("kerbachPierces"), NumberStyles.Float, CultureInfo.InvariantCulture, out pierces); }
            BombKind kind = Bomb.Kind(pierces, own > 0 ? own : tnt, kilograms); var lashed = part.FindModuleImplementing<KerbachShipParking>(); BombHit h = body.Bombed(kind, pierces, tnt, y, lashed != null && lashed.Count > 0);
            // not Keep() yet: BDArmory takes its own damage after this, and with 1 % on the bar that destroyed the burnt-out wreck. ShipHits.After does it
            var b = new Burst { Name = info == null ? "unknown" : info.title, Kind = kind == BombKind.ArmorPiercing ? "armor-piercing" : "high-explosive", Where = h.where, From = from, Tnt = tnt, Kilograms = kilograms, Along = y, HitPoints = h.hitPoints, Fire = h.fire }; if (Bursts.Count >= 500) return kind; Bursts.Add(b);
            Debug.Log(string.Format("[KerbachShips] {0} ({1}, known by {2}, {3:0} kg with {4:0} kg TNT) bursts in the {5} {6:0} m ahead: {7:0} hit points, fire {8:0.00}", b.Name, b.Kind, from, kilograms, tnt, b.Where, y, b.HitPoints, b.Fire)); return kind;
        }
        /// <summary>kg of TNT in the bomb's own .cfg, 0 if unknown. What kind it is must not depend on the blast BDArmory reports: a 500 kg bomb that burst with 1 kg was taken for armor-piercing.</summary>
        static float Charge(AvailablePart info)
        {
            if (info == null || info.partPrefab == null) return 0;
            foreach (PartModule m in info.partPrefab.Modules) if (m.moduleName == "BDExplosivePart") { object tnt = m.Fields.GetValue("tntMass"); if (tnt is float) return (float)tnt; }
            return 0;
        }
        public void Torpedoed(float tnt) { body.Torpedoed(tnt); }

        /// <summary>Without a weapon, for the tests: a torpedo at this place of the side.</summary>
        public void Torpedo(bool starboard, float y) { Vector3 at = frame.TransformPoint(body.Side(starboard, y)); Struck("Torpedo", at, 300, 0, 0); Torpedoed(300); ShipScars.Torpedo(this, at, 300); }
        public void Mend() { body.Mend(); struck = "none"; }
    }

    /// <summary>The surfaces of the model, and their colors. Real paints, mixed by eye; no paint chips were measured. ESTIMATE.</summary>
    public static class ShipPaint
    {
        public static readonly string[] Skins = { "bottom", "band", "side", "house", "deck", "dark", "steel", "line", "mark", "wire", "bronze" }, Names = { "Haze gray", "Navy blue", "Light gray", "Arctic camouflage" };
        public const string Folder = "KerbachEngineering/Parts/";
        static bool Camouflaged(string paint, string skin) { return paint == "Arctic camouflage" && (skin == "side" || skin == "house" || skin == "deck" || skin == "steel"); }
        /// <summary>A surface's picture and how many metres it shows; the sizes are those of SKINS in ship_designer_parts.py.</summary>
        public static void Picture(string paint, string skin, out string name, out float size)
        {
            bool camo = Camouflaged(paint, skin); name = camo ? "kerbach_ship_arctic" : skin == "deck" ? "kerbach_ship_deck" : "kerbach_ship_plate"; size = camo ? 128 : skin == "house" || skin == "deck" || skin == "steel" ? 12 : 24;
        }
        // the lines on a flight deck are thinner than a dot of the screen from a few hundred metres, and then only dots here and there hit them: they sparkle. So they fade into the deck before that
        /// <summary>How wide the stripes of this surface are, in metres; 0 if it isn't one that fades.</summary>
        public static float Thin(string skin) { return skin == "mark" ? .45f : skin == "wire" ? .25f : 0; }
        /// <summary>1: the stripe shows in full, 0: not at all. way: from the eye to the deck, in the hull's axes, length 1; dots: of the screen for a metre at that distance.</summary>
        public static float Shown(string skin, Vector3 way, float dots)
        {
            float run = skin == "mark" ? way.y : way.x, wide = Thin(skin) * Mathf.Abs(way.z) / Mathf.Sqrt(Mathf.Max(1e-4f, 1 - run * run)) * dots; return Mathf.Clamp01((wide - .25f) / .75f);
        }
        /// <summary>The color a stripe needs to look like the deck round it: its own picture is a little lighter than the deck's. Measured as the mean of each picture.</summary>
        public static Color LikeDeck(string paint) { Color c = Of(paint, "deck"); return Camouflaged(paint, "deck") ? new Color(c.r * .65f, c.g * .70f, c.b * .73f) : new Color(c.r * .94f, c.g * .94f, c.b * .94f); }
        static Color C(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f); }
        public static Color Of(string paint, string skin)
        {
            switch (skin) { case "bottom": return C(118, 46, 38); case "band": return C(36, 38, 40); case "dark": case "wire": return C(30, 32, 34); case "line": case "mark": return C(228, 228, 218); case "bronze": return C(176, 130, 68); }
            if (Camouflaged(paint, skin)) return skin == "deck" ? C(176, 182, 190) : skin == "steel" ? C(208, 212, 218) : Color.white;      // over a picture with colors: darker on deck, so that the lines show
            if (skin == "deck") return paint == "Light gray" ? C(150, 128, 98) : C(88, 96, 106);      // stained wood, or plain in peacetime
            Color side = paint == "Navy blue" ? C(66, 78, 98) : paint == "Light gray" ? C(176, 182, 186) : C(124, 133, 140); return skin == "steel" ? side * .78f + new Color(0, 0, 0, .22f) : skin == "house" ? side * 1.06f - new Color(0, 0, 0, .06f) : side;
        }
    }
}
