// Shows the kerbals of a cockpit from outside, sitting in their seats. KSP itself draws its crew only for the view from the seat and for the portraits.
// Nothing is modelled: each figure is a copy of the kerbal KSP keeps for its own interiors, made when a craft is loaded in flight. Empty seats stay empty.
// It works for every part whose INTERNAL name starts with kerbachCockpit_. The seats are those of the interior's InternalSeat modules; next to each stands an empty named Eyes...
// The interior's kerbachCrewPlace = up, ahead (one line per seat, written by toolkit/crew_fit.py) says how far the kerbal's eyes are from there, so that the big head stays under the glass.
// Turrets: an INTERNAL whose name starts with kerbachTurret_ says kerbachCrewAt = transform, side, up, ahead: the gunner's eyes, measured from a transform of the part that turns with him
// (yawTransform in a dome, GunnerSeat in a ball turret). A GunnerSeat is built with his head towards the aircraft, and is turned over when the turret sits on top of one.
// Under a belly a dome's gunner sits upright too, in a place of his own: kerbachCrewBelow = side, up, ahead, lean, legs (turret_crew.py): up is still away from the aircraft,
// lean and legs are degrees by which he bends forward and his legs swing about the hips. Only this turret's own figure turns; its guns, its interior and other turrets stay as they are.
// Uniforms: a KERBACH_UNIFORM node (Crew/uniforms.cfg) names a picture and the cockpits whose crew wears it instead of KSP's standard suit. A kerbal who was given another suit in KSP keeps that one.
// Build: see the toolkit README.
using System;
using System.Collections.Generic;
using UnityEngine;

[assembly: System.Reflection.AssemblyTitle("KerbachCrew")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    /// <summary>Where a cockpit's kerbals sit, in the part's own axes. Read once per interior.</summary>
    class CrewSeats
    {
        public struct Seat { public Vector3 eyes; public Quaternion turn; public string on; public Vector3 top; public Place below; }     // top = how much further up and ahead he and his chair sit in a ball turret on top of an aircraft; on = the part's transform that he turns with, or null for the part itself
        /// <summary>Where a dome's gunner sits when the turret hangs under its aircraft.</summary>
        public class Place { public Vector3 eyes; public Quaternion turn; public float legs; }
        public const string Prefix = "kerbachCockpit_", Turret = "kerbachTurret_", Gunner = "GunnerSeat", Chair = "GunnerChair";
        static readonly Vector2 Usual = new Vector2(-0.18f, 0.08f);                     // when the interior doesn't say: right for a tight closed hood
        static readonly Quaternion Hang = Quaternion.Euler(90f, 180f, 0f);              // how KSP hangs an interior in its part (InternalModel.OnUpdate)
        static readonly Dictionary<string, List<Seat>> known = new Dictionary<string, List<Seat>>();

        /// <summary>The seats of a part, or null if it isn't one of our cockpits.</summary>
        public static List<Seat> Of(Part part)
        {
            if (part.CrewCapacity <= 0 || part.partInfo == null || part.partInfo.internalConfig == null) return null;
            string name = part.partInfo.internalConfig.GetValue("name");
            if (name == null || !name.StartsWith(Prefix) && !name.StartsWith(Turret)) return null;
            List<Seat> seats; string own = name.StartsWith(Turret) ? Told(part) : null;
            if (own != null)
            {
                if (!known.TryGetValue(own, out seats)) { known[own] = seats = new List<Seat>(); foreach (string one in own.Split(';')) { string[] lines = (one + "||").Split('|'); Turning(seats, lines[0], lines[1], lines[2]); } }
                return seats.Count > 0 ? seats : null;
            }
            if (!known.TryGetValue(name, out seats)) known[name] = seats = Read(name);
            return seats.Count > 0 ? seats : null;
        }

        /// <summary>A turret of the gun designer has its gunner wherever its design leaves room: its module says so in a field named crew, with the three lines below parted by |, and a ; before the next kerbal's.</summary>
        static string Told(Part part)
        {
            foreach (PartModule m in part.Modules) if (m.moduleName == "KerbachDesignedGun") { BaseField f = m.Fields["crew"]; return f == null ? null : f.GetValue(m) as string ?? ""; }
            return null;
        }

        static void Turning(List<Seat> seats, string where, string onTop, string under)
        {
            string[] at = where.Split(','), above = onTop.Split(','), hung = under.Split(',');
            float side, high, front, more, fore, x, y, z, lean, legs;
            float across = 0f; Vector3 top = above.Length >= 2 && Number(above[0], out more) && Number(above[1], out fore) && (above.Length == 2 || Number(above[2], out across)) ? new Vector3(across, more, fore) : Vector3.zero;
            Place below = hung.Length == 5 && Number(hung[0], out x) && Number(hung[1], out y) && Number(hung[2], out z) && Number(hung[3], out lean) && Number(hung[4], out legs)
                ? new Place { eyes = new Vector3(-x, y, z), turn = Quaternion.Euler(0f, 0f, 180f) * Quaternion.Euler(lean, 0f, 0f), legs = legs } : null;
            if (at.Length == 4 && Number(at[1], out side) && Number(at[2], out high) && Number(at[3], out front))
                seats.Add(new Seat { eyes = new Vector3(-side, high, front), turn = Quaternion.identity, on = at[0].Trim(), top = top, below = below });      // + is left in the turrets' tables
        }

        static List<Seat> Read(string name)
        {
            List<Seat> seats = new List<Seat>();
            InternalModel inside = PartLoader.GetInternalPart(name);
            ConfigNode config = null;
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("INTERNAL")) if (node.GetValue("name") == name) config = node;
            if (config != null && name.StartsWith(Turret))
            {
                Turning(seats, config.GetValue("kerbachCrewAt") ?? "", config.GetValue("kerbachCrewTop") ?? "", config.GetValue("kerbachCrewBelow") ?? "");
                return seats;                                                           // none without that line: an older turret has painted windows
            }
            if (inside == null || config == null) { Debug.LogWarning("[KerbachCrew] no interior " + name); return seats; }
            string[] places = config.GetValues("kerbachCrewPlace");
            List<Transform> eyes = new List<Transform>();
            foreach (Transform t in inside.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith("Eyes")) eyes.Add(t);
            Quaternion straight = Quaternion.Inverse(inside.transform.rotation);
            foreach (ConfigNode module in config.GetNodes("MODULE"))
            {
                if (module.GetValue("name") != "InternalSeat") continue;
                Transform seat = inside.FindModelTransform(module.GetValue("seatTransformName") ?? "");
                if (seat == null) { Debug.LogWarning("[KerbachCrew] " + name + ": a seat is missing"); seats.Add(new Seat { turn = new Quaternion(0f, 0f, 0f, 0f) }); continue; }     // keeps the numbers of the others right
                Vector3 look = seat.position + seat.up * 0.42f;
                float best = float.MaxValue;
                foreach (Transform t in eyes)
                {
                    float far = (t.position - seat.position).sqrMagnitude;
                    if (far < best && far < 1f) { best = far; look = t.position; }
                }
                Vector2 place = Usual;
                if (seats.Count < places.Length)
                {
                    string[] p = places[seats.Count].Split(',');
                    float up, ahead;
                    if (p.Length >= 2 && Number(p[0], out up) && Number(p[1], out ahead)) place = new Vector2(up, ahead);
                }
                look += seat.up * place.x + seat.forward * place.y;
                seats.Add(new Seat { eyes = Hang * (straight * (look - inside.transform.position)), turn = Hang * (straight * seat.rotation) });
            }
            return seats;
        }

        static bool Number(string s, out float f)
        {
            return float.TryParse(s.Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f);
        }
    }

    /// <summary>Which picture the crew of a cockpit wears over KSP's standard suit.</summary>
    static class Uniforms
    {
        class Choice { public string[] words; public string url; }
        static List<Choice> choices;                                                    // by the words among the part's tags, most words first
        static readonly Dictionary<string, string> worn = new Dictionary<string, string>();                     // by the name of the interior

        public static Texture2D For(Part part, ProtoCrewMember crew)
        {
            if (crew.suit != ProtoCrewMember.KerbalSuit.Default) return null;
            char[] gaps = { ' ', ',', '\t' };
            if (choices == null)
            {
                choices = new List<Choice>();
                foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("KERBACH_UNIFORM"))
                {
                    foreach (string cockpit in node.GetValues("cockpit")) worn[cockpit.Trim()] = node.GetValue("texture");
                    foreach (string wear in node.GetValues("wear")) choices.Add(new Choice { words = wear.ToLowerInvariant().Split(gaps, StringSplitOptions.RemoveEmptyEntries), url = node.GetValue("texture") });
                }
                choices.Sort((a, b) => b.words.Length.CompareTo(a.words.Length));
            }
            string inside = part.partInfo.internalConfig.GetValue("name"), url;
            if (inside == null) return null;
            if (!worn.TryGetValue(inside, out url))
            {
                HashSet<string> tags = new HashSet<string>((part.partInfo.tags ?? "").ToLowerInvariant().Split(gaps, StringSplitOptions.RemoveEmptyEntries));
                Choice choice = choices.Find(c => c.words.Length > 0 && Array.TrueForAll(c.words, tags.Contains));
                worn[inside] = url = choice == null ? null : choice.url;
                Debug.Log("[KerbachCrew] " + inside + " wears " + (url ?? "KSP's own suit"));
            }
            if (string.IsNullOrEmpty(url)) return null;
            Texture2D picture = GameDatabase.Instance.GetTexture(url, false);
            if (picture == null) { Debug.LogWarning("[KerbachCrew] no uniform " + url); worn[inside] = null; }
            return picture;
        }

        /// <summary>Puts a picture on the suit; the kerbal's textureTargets are the meshes that KSP itself dresses.</summary>
        public static void Put(Kerbal kerbal, Texture2D picture)
        {
            if (kerbal.textureTargets == null) return;
            foreach (Renderer r in kerbal.textureTargets) if (r != null) r.material.mainTexture = picture;
        }

        /// <summary>A uniform has no helmet, so the ring the helmet sits on goes too.</summary>
        public static void TakeRingOff(Kerbal kerbal)
        {
            if (kerbal.textureTargets == null) return;
            foreach (Renderer r in kerbal.textureTargets)
            {
                SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
                if (s == null || s.sharedMesh == null) continue;
                Mesh bare;
                if (!ringless.TryGetValue(s.sharedMesh, out bare)) ringless[s.sharedMesh] = bare = Ringless(s.sharedMesh, Array.FindIndex(s.bones, b => b != null && b.name == "bn_helmet01"));
                if (bare != null) s.sharedMesh = bare;
            }
        }
        static readonly Dictionary<Mesh, Mesh> ringless = new Dictionary<Mesh, Mesh>();

        /// <summary>A copy of a suit without the pieces that hang on the helmet's bone alone, or null if there are none. The suit's opening round the neck gets an inside, because one can look into it now.</summary>
        static Mesh Ringless(Mesh suit, int bone)
        {
            if (bone < 0 || !suit.isReadable) return null;
            BoneWeight[] w = suit.boneWeights;
            int[] all = suit.triangles, root = new int[w.Length];
            float[] held = new float[w.Length];
            for (int i = 0; i < w.Length; i++)
            {
                root[i] = i;
                held[i] = (w[i].boneIndex0 == bone ? w[i].weight0 : 0f) + (w[i].boneIndex1 == bone ? w[i].weight1 : 0f) + (w[i].boneIndex2 == bone ? w[i].weight2 : 0f) + (w[i].boneIndex3 == bone ? w[i].weight3 : 0f);
            }
            Func<int, int> top = i => { while (root[i] != i) i = root[i] = root[root[i]]; return i; };
            for (int i = 0; i < all.Length; i += 3) { root[top(all[i + 1])] = top(all[i]); root[top(all[i + 2])] = top(all[i]); }
            bool[] other = new bool[w.Length];                                          // pieces that hang on something else too
            for (int i = 0; i < w.Length; i++) if (held[i] < 0.8f) other[top(i)] = true;
            List<int> kept = new List<int>(), inner = new List<int>();
            for (int i = 0; i < all.Length; i += 3)
            {
                if (!other[top(all[i])]) continue;
                kept.Add(all[i]); kept.Add(all[i + 1]); kept.Add(all[i + 2]);
                if (held[all[i]] + held[all[i + 1]] + held[all[i + 2]] > 0.01f) { inner.Add(all[i]); inner.Add(all[i + 2]); inner.Add(all[i + 1]); }
            }
            if (kept.Count == all.Length) return null;
            kept.AddRange(inner);
            Mesh bare = UnityEngine.Object.Instantiate(suit);
            bare.name = suit.name + " without ring";
            bare.triangles = kept.ToArray();
            Debug.Log("[KerbachCrew] " + suit.name + ": neck ring left out, " + all.Length / 3 + " to " + kept.Count / 3 + " triangles");
            return bare;
        }
    }

    /// <summary>One kerbal seen from outside.</summary>
    class CrewFigure
    {
        static readonly Vector3 EyesAt = new Vector3(0f, 0.565f, 0.08f);                // between the eyes of KSP's seated kerbals, from the figure's origin
        const float Settle = 2f, Reach = 0.25f;                                         // seconds in which the figure is moved so that its head is where it should be; at most this far

        public readonly ProtoCrewMember crew;
        public readonly int seat;
        public readonly ProtoCrewMember.KerbalSuit suit;
        readonly GameObject holder;
        readonly Texture2D uniform;                                                     // or null: KSP's own suit
        readonly Part part;
        Kerbal inside;                                                                  // KSP's own copy, for portraits and the view from the seat, once it wears the uniform too
        float insideSince;
        readonly Transform body, head;
        readonly Vector3 rest;                                                          // the head's place in the pose it was built in
        readonly Animator animator;
        readonly float legs;                                                            // degrees that the legs are swung about the hips, 0 = as KSP seats him
        readonly List<KeyValuePair<Transform, Quaternion>> hips = new List<KeyValuePair<Transform, Quaternion>>();     // and how they stood in the body
        readonly Renderer[] skins;
        readonly HashSet<int> has = new HashSet<int>();
        readonly float seed;
        float age, mood;
        bool shown = true, dressed;

        static readonly int Expression = Animator.StringToHash("Expression"), Variance = Animator.StringToHash("Variance"), Variance2 = Animator.StringToHash("SecondaryVariance"),
            Idle = Animator.StringToHash("isIdle"), IdleKind = Animator.StringToHash("IdleFloatController"), Helmet = Animator.StringToHash("hasHelmet");

        public bool Alive { get { return holder != null; } }

        CrewFigure(Part part, ProtoCrewMember crew, int seat, GameObject holder, Transform body, float legs)
        {
            this.legs = legs;
            this.part = part; uniform = Uniforms.For(part, crew);
            this.crew = crew; this.seat = seat; this.holder = holder; this.body = body; suit = crew.suit;
            seed = Mathf.Abs(crew.name.GetHashCode() % 1000);
            Kerbal kerbal = body.GetComponent<Kerbal>();
            if (kerbal != null)
            {
                Texture2D cloth = uniform != null ? uniform : crew.veteran ? kerbal.textureVeteran : kerbal.textureStandard;                    // as Kerbal.SetupKerbalModel does
                if (cloth != null) Uniforms.Put(kerbal, cloth);
                if (uniform != null) Uniforms.TakeRingOff(kerbal);
                if (kerbal.helmetTransform != null) UnityEngine.Object.DestroyImmediate(kerbal.helmetTransform.gameObject);     // too big for these cockpits
            }
            // only the picture stays: no portrait, no camera, no ears, nothing that KSP could take for a second crew member. The holder is still switched off, so none of it has ever run
            foreach (Camera c in body.GetComponentsInChildren<Camera>(true)) if (c != null) UnityEngine.Object.DestroyImmediate(c.gameObject);
            foreach (MonoBehaviour m in body.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null) UnityEngine.Object.DestroyImmediate(m);
            foreach (Collider c in body.GetComponentsInChildren<Collider>(true)) if (c != null) UnityEngine.Object.DestroyImmediate(c);
            foreach (Light l in body.GetComponentsInChildren<Light>(true)) if (l != null) UnityEngine.Object.DestroyImmediate(l);
            foreach (Transform t in body.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = 0;                                                 // the layer of parts: seen by the outside cameras, lit by the sun
                if (t.name == "bn_headPivot_b01") head = t;
                if (legs != 0f && (t.name == "bn_l_hip01" || t.name == "bn_r_hip01")) hips.Add(new KeyValuePair<Transform, Quaternion>(t, Quaternion.Inverse(body.rotation) * t.rotation));
            }
            if (head != null) rest = body.InverseTransformPoint(head.position);
            skins = Array.FindAll(body.GetComponentsInChildren<Renderer>(true), r => r.enabled);
            foreach (Renderer r in skins)
            {
                SkinnedMeshRenderer s = r as SkinnedMeshRenderer;
                if (s != null) s.updateWhenOffscreen = true;                            // its stored bounds are for an interior; without this it can vanish near the edge of the picture
            }
            animator = body.GetComponent<Animator>();
        }

        public static CrewFigure Make(Part part, ProtoCrewMember crew, int number, CrewSeats.Seat seat, float legs)
        {
            GameObject source = Source(crew);
            if (source == null) { Debug.LogWarning("[KerbachCrew] KSP has no figure for " + crew.name); return null; }
            GameObject holder = new GameObject("KerbachCrew " + crew.name);
            try
            {
                holder.SetActive(false);                                                // so that the copy's own scripts never wake up
                float size = Size(part);
                Transform on = seat.on == null ? part.transform : part.FindModelTransform(seat.on);
                if (on == null) { Debug.LogWarning("[KerbachCrew] " + part.partInfo.title + " has no " + seat.on); UnityEngine.Object.Destroy(holder); return null; }
                holder.transform.SetParent(on, false);
                holder.transform.localPosition = seat.on == null ? seat.eyes * size : seat.eyes;     // inside the model TweakScale's change is already in the transform
                holder.transform.localRotation = seat.turn;
                holder.transform.localScale = Vector3.one * (seat.on == null ? Mathf.Min(1f, size) : Mathf.Min(1f, size) / size);         // a cockpit made larger keeps a kerbal of the usual size
                Transform body = UnityEngine.Object.Instantiate(source, holder.transform).transform;
                body.localPosition = -EyesAt; body.localRotation = Quaternion.identity;
                CrewFigure figure = new CrewFigure(part, crew, number, holder, body, legs);
                holder.SetActive(true);
                figure.Wake();
                return figure;
            }
            catch (Exception e)
            {
                UnityEngine.Object.Destroy(holder);
                Debug.LogException(e);
                return null;
            }
        }

        /// <summary>KSP's own seated kerbal in this crew member's suit, found the way ProtoCrewMember.Spawn does.</summary>
        static GameObject Source(ProtoCrewMember crew)
        {
            string name = crew.GetKerbalIVAName();
            GameObject found = null;
            try
            {
                found = name.Contains("Vintage") ? Expansions.Missions.MissionsUtils.MEPrefab("Kerbals/IVA/" + name + ".prefab")
                    : name.Contains("Future") ? Expansions.Serenity.SerenityUtils.SerenityPrefab("Kerbals/IVA/" + name + ".prefab") : AssetBase.GetPrefab(name);
            }
            catch (Exception e) { Debug.LogWarning("[KerbachCrew] " + name + ": " + e.Message); }
            return found != null ? found : AssetBase.GetPrefab(crew.gender == ProtoCrewMember.Gender.Female ? "kerbalFemale" : "kerbalMale");
        }

        /// <summary>How much TweakScale has changed the part.</summary>
        static float Size(Part part)
        {
            Transform now = part.transform.Find("model"), was = part.partInfo.partPrefab != null ? part.partInfo.partPrefab.transform.Find("model") : null;
            return now == null || was == null || was.localScale.x < 1e-4f ? 1f : Mathf.Clamp(now.localScale.x / was.localScale.x, 0.05f, 20f);
        }

        void Wake()
        {
            if (animator == null) return;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (AnimatorControllerParameter p in animator.parameters) has.Add(p.nameHash);
            if (animator.layerCount > 1) animator.SetLayerWeight(1, 1f);                // as kerbalExpressionSystem does for a kerbal in a seat
            if (has.Contains(Helmet)) animator.SetBool(Helmet, false);
            if (has.Contains(Idle)) animator.SetBool(Idle, false);                      // the long idle gestures reach through the sides of a narrow cockpit
            if (has.Contains(IdleKind)) animator.SetFloat(IdleKind, 0f);
        }

        public void Show(bool on)
        {
            if (on == shown) return;
            shown = on;
            foreach (Renderer r in skins) if (r != null) r.enabled = on;
        }

        /// <summary>Takes over the faces and suits of KSP's own copy once there is one: texture mods dress only that.</summary>
        void Dress()
        {
            if (uniform != null)
            {
                Kerbal theirs = crew.KerbalRef;                                          // a new one is made whenever the player comes back to this craft
                if (theirs == null || theirs == inside || theirs.InPart != part) { insideSince = age; return; }
                if (age - insideSince < 0.5f) return;                                   // KSP puts its own suit on when the copy starts
                inside = theirs;
                Uniforms.Put(theirs, uniform);
                Uniforms.TakeRingOff(theirs);
                return;
            }
            if (dressed || crew.KerbalRef == null || age < 1f) return;
            dressed = true;
            foreach (Renderer theirs in crew.KerbalRef.GetComponentsInChildren<Renderer>(true))
                foreach (Renderer mine in skins)
                    if (mine != null && mine.name == theirs.name && theirs.sharedMaterial != null && theirs.sharedMaterial.HasProperty("_MainTex") && theirs.sharedMaterial.mainTexture != null)
                        mine.material.mainTexture = theirs.sharedMaterial.mainTexture;
        }

        public void Update(Vessel vessel)
        {
            float dt = Time.deltaTime;
            age += dt;
            Dress();
            if (animator != null && shown)
            {
                float g = (float)vessel.geeForce, spin = vessel.angularVelocity.magnitude;
                float fear = Mathf.Clamp01((Mathf.Abs(g) - 4f) / 6f + spin / 8f) * (crew.isBadass ? 0.2f : 1f - 0.6f * crew.courage);
                float joy = Mathf.Clamp01((float)vessel.srfSpeed / 400f + (1f - Mathf.Clamp01(Mathf.Abs(g))) * 0.5f) * (0.4f + 0.6f * crew.stupidity);
                mood = Mathf.Lerp(mood, Mathf.Clamp(joy - 2f * fear, -1f, 1f), dt);
                if (has.Contains(Expression)) animator.SetFloat(Expression, mood);
                if (has.Contains(Variance)) animator.SetFloat(Variance, Mathf.PerlinNoise(Time.time * 0.4f, seed));
                if (has.Contains(Variance2)) animator.SetFloat(Variance2, Mathf.PerlinNoise(Time.time * 0.4f, seed + 7f));
            }
        }

        /// <summary>After the animation: its pose may hold the head somewhere else than the pose the seat was measured with.</summary>
        public void Straighten()
        {
            if (shown) foreach (KeyValuePair<Transform, Quaternion> hip in hips) if (hip.Key != null) hip.Key.rotation = body.rotation * Quaternion.Euler(legs, 0f, 0f) * hip.Value;
            if (head == null || age > Settle || !shown) return;
            Vector3 off = Vector3.ClampMagnitude(rest - body.InverseTransformPoint(head.position), Reach);
            off.x = 0f;
            body.localPosition = Vector3.Lerp(body.localPosition, off - EyesAt, age < 0.2f ? 1f : 4f * Time.deltaTime);
        }

        public void Remove() { if (holder != null) UnityEngine.Object.Destroy(holder); }
    }

    /// <summary>The background of the portraits at the bottom right. KSP's portrait camera draws only the layer of kerbals (16). KSP's own interiors are on it too; ours are on the layer
    /// of interiors (20), so behind our crew the picture was black. Here the camera of everyone who sits in one of our parts is told to draw both. It stands .65 m in front of the kerbal,
    /// in a narrow cockpit behind the gun sight or inside the panel, so it leaves out what is nearer to it than a hand's breadth before his face. Behind the glass it shows a sky.
    /// toolkit/portrait_view.py draws all portraits without KSP: run it for a new cockpit.</summary>
    static class Portraits
    {
        const int Inside = 1 << 20;
        const float Before = 0.268f;                                                    // metres ahead of the kerbal's origin, where the picture begins; his face ends at about .17

        public static void Look(Vessel craft)
        {
            if (craft == null || craft.parts == null) return;
            Color sky = Sky(craft);
            foreach (Part part in craft.parts)
            {
                if (part == null || part.protoModuleCrew.Count == 0 || part.partInfo == null || part.partInfo.internalConfig == null) continue;
                string name = part.partInfo.internalConfig.GetValue("name");
                if (name == null || !name.StartsWith(CrewSeats.Prefix) && !name.StartsWith(CrewSeats.Turret)) continue;
                foreach (ProtoCrewMember crew in part.protoModuleCrew)
                {
                    Kerbal kerbal = crew == null ? null : crew.KerbalRef;               // a new one, with KSP's own settings, whenever the player comes back to this craft
                    if (kerbal == null || kerbal.InPart != part || kerbal.kerbalCam == null) continue;
                    Camera camera = kerbal.kerbalCam;
                    if ((camera.cullingMask & Inside) == 0)
                    {
                        camera.cullingMask |= Inside;
                        camera.nearClipPlane = Mathf.Max(camera.nearClipPlane, kerbal.transform.InverseTransformPoint(camera.transform.position).z - Before);
                        Debug.Log("[KerbachCrew] portrait of " + crew.name + " shows " + name + ", from " + camera.nearClipPlane.ToString("F2") + " m");
                    }
                    camera.backgroundColor = sky;                                       // KSP sets black once, when the kerbal starts
                }
            }
        }

        /// <summary>Blue by day, dark by night and high up.</summary>
        static Color Sky(Vessel craft)
        {
            CelestialBody body = craft.mainBody;
            if (body == null || !body.atmosphere || body.atmDensityASL <= 0d || Sun.Instance == null) return Color.black;
            float air = Mathf.Sqrt(Mathf.Clamp01((float)(craft.atmDensity / body.atmDensityASL) * 2f));
            float sun = (float)Vector3d.Dot(-Sun.Instance.sunDirection, FlightGlobals.getUpAxis(body, craft.GetWorldPos3D()));       // sine of its height
            return Color.Lerp(Color.black, Color.Lerp(new Color(0.03f, 0.04f, 0.08f), new Color(0.42f, 0.58f, 0.78f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.12f, 0.2f, sun))), air);
        }
    }

    /// <summary>Looks after the figures of all loaded craft.</summary>
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class KerbachCrew : MonoBehaviour
    {
        const float Every = 0.5f;                                                       // seconds between two looks at who sits where; boarding, leaving, moving over and dying all show up here
        readonly Dictionary<Part, List<CrewFigure>> crews = new Dictionary<Part, List<CrewFigure>>();
        readonly List<Part> gone = new List<Part>();
        readonly HashSet<Part> turned = new HashSet<Part>();                            // ball turrets whose gunner's seat has been put the right way up
        readonly HashSet<Part> above = new HashSet<Part>();                             // those of them that sit on top of their aircraft
        readonly Dictionary<Part, bool> hanging = new Dictionary<Part, bool>();         // dome turrets: does this one sit under its aircraft?
        readonly HashSet<ProtoCrewMember> failed = new HashSet<ProtoCrewMember>();
        float next;

        void Update()
        {
            if (!FlightGlobals.ready) return;
            if (Time.unscaledTime >= next) { next = Time.unscaledTime + Every; Look(); }
            CameraManager cameras = CameraManager.Instance;
            CameraManager.CameraMode mode = cameras != null ? cameras.currentCameraMode : CameraManager.CameraMode.Flight;
            Kerbal looking = mode == CameraManager.CameraMode.IVA ? cameras.IVACameraActiveKerbal : null;
            foreach (KeyValuePair<Part, List<CrewFigure>> pair in crews)
            {
                if (pair.Key == null || pair.Key.vessel == null) continue;
                // from the seat KSP draws its own crew of that cockpit in the same place
                bool show = !(looking != null && looking.InPart == pair.Key || mode == CameraManager.CameraMode.Internal && pair.Key.vessel == FlightGlobals.ActiveVessel);
                foreach (CrewFigure f in pair.Value) if (f.Alive) { f.Show(show); f.Update(pair.Key.vessel); }
            }
        }

        void LateUpdate()
        {
            foreach (KeyValuePair<Part, List<CrewFigure>> pair in crews) if (pair.Key != null) foreach (CrewFigure f in pair.Value) if (f.Alive) f.Straighten();
        }

        void Look()
        {
            Portraits.Look(FlightGlobals.ActiveVessel);                                 // KSP keeps interiors and portraits only for the craft being flown
            foreach (Vessel vessel in FlightGlobals.VesselsLoaded) if (vessel != null && vessel.parts != null) foreach (Part part in vessel.parts)
            {
                if (part == null) continue;
                List<CrewSeats.Seat> seats = CrewSeats.Of(part);
                if (seats == null) continue;
                if (seats[0].on == CrewSeats.Gunner && turned.Add(part)) if (TurnOver(part, seats[0].top)) above.Add(part);
                if (seats[0].below != null && !hanging.ContainsKey(part) && part.vessel.ReferenceTransform != null) hanging[part] = Up(part) < -0.3f;
                Seat(part, seats);
            }
            gone.Clear();
            foreach (Part part in crews.Keys) if (part == null || part.State == PartStates.DEAD) gone.Add(part);
            foreach (Part part in gone) { foreach (CrewFigure f in crews[part]) f.Remove(); crews.Remove(part); hanging.Remove(part); }
            turned.RemoveWhere(p => p == null); above.RemoveWhere(p => p == null);
        }

        /// <summary>1 for a turret on top of its aircraft, -1 for one under it. Measured against the aircraft, not the ground, so flying upside down changes nothing.</summary>
        static float Up(Part part) { return Vector3.Dot(part.transform.up, -part.vessel.ReferenceTransform.forward); }

        /// <summary>The same rule as in TurretView.cs: on top of an aircraft the gunner sits with his head away from it. There he has more room above him,
        /// so his chair moves up, and he with it.</summary>
        static bool TurnOver(Part part, Vector3 top)
        {
            Transform seat = part.FindModelTransform(CrewSeats.Gunner);
            if (seat != null && part.vessel.ReferenceTransform != null && Up(part) > 0.3f) seat.localRotation *= Quaternion.Euler(0f, 0f, 180f); else return false;
            Transform chair = part.FindModelTransform(CrewSeats.Chair);
            if (chair == null) return false;                                            // an older model: its chair can't move
            chair.localPosition += top;
            return true;
        }

        void Seat(Part part, List<CrewSeats.Seat> seats)
        {
            List<CrewFigure> figures;
            if (!crews.TryGetValue(part, out figures)) { if (part.protoModuleCrew.Count == 0) return; crews[part] = figures = new List<CrewFigure>(); }
            // seat numbers: KSP's own, and for a craft whose interior was never loaded the first free one
            ProtoCrewMember[] sits = new ProtoCrewMember[seats.Count];
            foreach (ProtoCrewMember c in part.protoModuleCrew) if (c != null && c.seatIdx >= 0 && c.seatIdx < sits.Length && sits[c.seatIdx] == null) sits[c.seatIdx] = c;
            foreach (ProtoCrewMember c in part.protoModuleCrew)
            {
                if (c == null || Array.IndexOf(sits, c) >= 0) continue;
                int free = Array.IndexOf(sits, null);
                if (free >= 0) sits[free] = c;
            }
            for (int i = figures.Count - 1; i >= 0; i--)
            {
                CrewFigure f = figures[i];
                if (f.Alive && sits[f.seat] == f.crew && f.crew.suit == f.suit) { sits[f.seat] = null; continue; }
                f.Remove(); figures.RemoveAt(i);
            }
            for (int i = 0; i < sits.Length; i++)
            {
                if (sits[i] == null || seats[i].turn.w == 0f && seats[i].turn.x == 0f && seats[i].turn.y == 0f && seats[i].turn.z == 0f || failed.Contains(sits[i])) continue;
                CrewSeats.Seat seat = seats[i];
                if (above.Contains(part)) seat.eyes += seat.top;
                bool hangs; float legs = 0f;
                if (seat.below != null && hanging.TryGetValue(part, out hangs) && hangs) { seat.eyes = seat.below.eyes; seat.turn = seat.below.turn; legs = seat.below.legs; }
                CrewFigure f = CrewFigure.Make(part, sits[i], i, seat, legs);
                if (f == null) { failed.Add(sits[i]); continue; }
                figures.Add(f);
                Debug.Log("[KerbachCrew] " + sits[i].name + " sits in " + part.partInfo.title);
            }
        }

        void OnDestroy() { foreach (List<CrewFigure> l in crews.Values) foreach (CrewFigure f in l) f.Remove(); crews.Clear(); }
    }
}
