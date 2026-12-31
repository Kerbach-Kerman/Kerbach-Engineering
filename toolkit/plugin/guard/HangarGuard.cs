// Safety check, hangar only. On 2026-12-30 a loose turret's position became "not a number" there and Unity's physics crashed a few frames later; what wrote it was not found.
// After every frame this looks at the parts of the craft, the part in hand and loose ones. One with an impossible position, turn or size goes back to where it last was all right,
// before the physics sees it, and KSP.log gets what is needed to name the cause (search for KerbachGuard). It changes nothing else. To take it out: delete Plugins/KerbachGuard.dll.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

[assembly: System.Reflection.AssemblyTitle("KerbachGuard")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace KerbachEngineering
{
    [KSPAddon(KSPAddon.Startup.EditorAny, false)]
    [DefaultExecutionOrder(30000)]                                      // after everybody else
    public class HangarGuard : MonoBehaviour
    {
        class Was { public Vector3 at, size = Vector3.one; public Quaternion turn = Quaternion.identity; }

        const int Told = 5;                                             // full reports in one visit to the hangar
        readonly Dictionary<Part, Was> parts = new Dictionary<Part, Was>();                  // in the world
        readonly Dictionary<Transform, Was> pieces = new Dictionary<Transform, Was>();       // inside parts that are not on the craft, from their own parent
        readonly List<Part> gone = new List<Part>(), loose = new List<Part>();
        readonly List<Transform> inside = new List<Transform>();
        int caught; float swept; bool broken; string last = "nothing yet"; Part held;

        void Start()
        {
            GameEvents.onEditorPartEvent.Add(Happened);
            Debug.Log("[KerbachGuard] watching part positions in the hangar");
        }

        void OnDestroy() { GameEvents.onEditorPartEvent.Remove(Happened); }

        void Happened(ConstructionEventType what, Part part)
        {
            if (what == ConstructionEventType.PartDragging) return;     // every frame
            last = what + " " + (part == null ? "nothing" : part.name) + " at " + Time.realtimeSinceStartup.ToString("F2") + " s, frame " + Time.frameCount;
        }

        void LateUpdate() { Look("after the frame"); }
        void FixedUpdate() { Look("before the physics"); }

        void Look(string when)
        {
            if (broken || EditorLogic.fetch == null || EditorLogic.fetch.ship == null) return;
            try
            {
                List<Part> craft = EditorLogic.fetch.ship.parts;
                for (int i = 0; i < craft.Count; i++) if (craft[i] != null) Check(craft[i], when);
                held = EditorLogic.SelectedPart;
                if (held != null)
                {
                    Loose(held, when);
                    for (int i = 0; i < held.symmetryCounterparts.Count; i++) if (held.symmetryCounterparts[i] != null) Loose(held.symmetryCounterparts[i], when);
                }
                // those put down beside the craft: known from when they were on it or in hand
                gone.Clear(); loose.Clear();
                foreach (Part p in parts.Keys) if (p == null) gone.Add(p); else if (p != held && p.parent == null && !craft.Contains(p)) loose.Add(p);
                foreach (Part p in gone) parts.Remove(p);
                foreach (Part p in loose) Loose(p, when);
                if (Time.realtimeSinceStartup - swept > 30) { swept = Time.realtimeSinceStartup; inside.Clear(); foreach (Transform t in pieces.Keys) if (t == null) inside.Add(t); foreach (Transform t in inside) pieces.Remove(t); }      // parts that were thrown away
            }
            catch (Exception e) { broken = true; Debug.LogError("[KerbachGuard] stopped by its own fault: " + e); }
        }

        // a part that hangs on nothing, and all that hangs on it
        void Loose(Part part, string when)
        {
            Check(part, when);
            part.GetComponentsInChildren(true, inside);
            for (int i = 0; i < inside.Count; i++)
            {
                Transform t = inside[i]; if (t == part.transform) continue;
                Vector3 at = t.localPosition, size = t.localScale; Quaternion turn = t.localRotation;
                Was was; bool known = pieces.TryGetValue(t, out was);
                if (Good(at, turn, size)) { if (!known) pieces[t] = was = new Was(); was.at = at; was.turn = turn; was.size = size; continue; }
                if (!known) was = new Was();
                Report(part, "its piece " + Path(t, part.transform), at, turn, size, was, known, when);
                t.localPosition = was.at; t.localRotation = was.turn; t.localScale = was.size;
            }
        }

        void Check(Part part, string when)
        {
            Transform t = part.transform; Vector3 at = t.position, size = t.localScale; Quaternion turn = t.rotation;
            Was was; bool known = parts.TryGetValue(part, out was);
            if (Good(at, turn, size)) { if (!known) parts[part] = was = new Was(); was.at = at; was.turn = turn; was.size = size; return; }
            if (!known) was = new Was { at = EditorLogic.fetch.initialPodPosition };
            Report(part, "the part itself", at, turn, size, was, known, when);
            t.localScale = was.size; t.rotation = was.turn; t.position = was.at;
            Free(part);
        }

        static bool Good(Vector3 at, Quaternion turn, Vector3 size)
        {
            return Sound.Place(at.x, at.y, at.z) && Sound.Turn(turn.x, turn.y, turn.z, turn.w) && Sound.Place(size.x, size.y, size.z);
        }
        static bool Good(Vector3 v) { return Sound.Place(v.x, v.y, v.z); }

        // KSP works out the next place of a dragged part from these, so one bad number would come back every frame
        static void Free(Part part)
        {
            EditorLogic e = EditorLogic.fetch;
            if (!Good(e.selPartGrabOffset)) e.selPartGrabOffset = Vector3.zero;
            if (!Good(e.dragPlaneCenter)) e.dragPlaneCenter = new Vector3(part.transform.position.x, 0, part.transform.position.z);
            if (!Sound.Turn(part.attRotation.x, part.attRotation.y, part.attRotation.z, part.attRotation.w)) part.attRotation = Quaternion.identity;
        }

        void Report(Part part, string what, Vector3 at, Quaternion turn, Vector3 size, Was was, bool known, string when)
        {
            caught++;
            if (caught > Told) { if (caught % 500 == 0) Debug.LogWarning("[KerbachGuard] caught " + caught + " times by now, last " + part.name + ", " + what); return; }
            var s = new StringBuilder("[KerbachGuard] IMPOSSIBLE POSITION caught, number " + caught + "\n");
            // each piece by itself, so that a fault in one doesn't lose the others
            Add(s, "part", () => part.name + " id " + part.persistentId + ", " + what + ", found " + when + ", frame " + Time.frameCount + ", " + Time.realtimeSinceStartup.ToString("F2") + " s");
            Add(s, "now", () => "position " + N(at) + " turn " + N(turn) + " size " + N(size));
            Add(s, known ? "put back to" : "never seen all right, put to", () => "position " + N(was.at) + " turn " + N(was.turn) + " size " + N(was.size));
            Add(s, "state", () => (part == held ? "in hand" : EditorLogic.fetch.ship.parts.Contains(part) ? "on the craft" : "loose") + ", parent " + (part.parent == null ? "none" : part.parent.name) + ", might attach to " + (part.potentialParent == null ? "nothing" : part.potentialParent.name) + ", in hand is " + (held == null ? "nothing" : held.name));
            Add(s, "last event", () => last);
            Add(s, "part's turns", () => "attRotation " + N(part.attRotation) + " attRotation0 " + N(part.attRotation0) + " initRotation " + N(part.initRotation) + " attPos0 " + N(part.attPos0));
            Add(s, "model", () => { Transform m = part.transform.Find("model"); return m == null ? "none" : "position " + N(m.localPosition) + " turn " + N(m.localRotation) + " size " + N(m.localScale); });
            EditorLogic e = EditorLogic.fetch;
            Add(s, "hangar", () => "state " + State(e) + ", " + e.EditorConstructionMode + ", angle snap " + GameSettings.VAB_USE_ANGLE_SNAP + ", symmetry " + e.symmetryMode + ", vesselRotation " + N(e.vesselRotation));
            Add(s, "dragging", () =>
            {
                // as in EditorLogic.dragOverPlane, which takes Acos of the last number without a check: over 1 gives NaN
                Transform eye = e.editorCamera.transform; Ray ray = e.editorCamera.ScreenPointToRay(Input.mousePosition); Vector3 c = e.dragPlaneCenter, from = eye.position;
                float heading = Mathf.Atan2(c.x - from.x, c.z - from.z) * 57.29578f, dot = Vector3.Dot(ray.direction, Quaternion.Euler(0, heading, 0) * Vector3.forward);
                return "mouse " + N(Input.mousePosition) + " camera " + N(from) + " turn " + N(eye.rotation) + " ray " + N(ray.direction) + " dragPlaneCenter " + N(c) + " selPartGrabOffset " + N(e.selPartGrabOffset) + " dot " + dot.ToString("R") + (dot > 1 ? " OVER 1: KSP's own dragging gives NaN here" : "");
            });
            Add(s, "attachment", () => Fields(Hidden(e, "attachment")));
            Add(s, "modules", () => { var names = new List<string>(); foreach (PartModule m in part.Modules) { BaseField f = m.moduleName == "TweakScale" ? m.Fields["currentScaleFactor"] : null; names.Add(m.moduleName + (f == null ? "" : " " + f.GetValue(m))); } return string.Join(", ", names.ToArray()); });
            Debug.LogError(s.ToString());
            if (caught == 1) ScreenMessages.PostScreenMessage("Kerbach Engineering: " + (part.partInfo == null ? part.name : part.partInfo.title) + " had an impossible position and was put back. Details are in KSP.log.", 8, ScreenMessageStyle.UPPER_CENTER);
        }

        static void Add(StringBuilder s, string name, Func<string> tell)
        {
            string text; try { text = tell(); } catch (Exception e) { text = "could not be read: " + e.Message; }
            s.Append("  ").Append(name).Append(": ").Append(text).Append('\n');
        }

        // KSP keeps these to itself
        static object Hidden(object of, string name)
        {
            for (Type t = of.GetType(); t != null; t = t.BaseType) { FieldInfo f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); if (f != null) return f.GetValue(of); }
            return null;
        }
        static string State(EditorLogic e) { var fsm = Hidden(e, "fsm") as KerbalFSM; return fsm == null || fsm.CurrentState == null ? "unknown" : fsm.CurrentState.name; }
        static string Fields(object of)
        {
            if (of == null) return "none";
            var all = new List<string>();
            foreach (FieldInfo f in of.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                object v = f.GetValue(of); var node = v as AttachNode; var part = v as Part;
                all.Add(f.Name + " " + (node != null ? node.id + " at " + N(node.position) + " towards " + N(node.orientation) : part != null ? part.name : v is Vector3 ? N((Vector3)v) : v is Quaternion ? N((Quaternion)v) : v == null ? "none" : v.ToString()));
            }
            return string.Join(", ", all.ToArray());
        }

        static string N(Vector3 v) { return "(" + v.x.ToString("R") + ", " + v.y.ToString("R") + ", " + v.z.ToString("R") + ")"; }
        static string N(Quaternion q) { return "(" + q.x.ToString("R") + ", " + q.y.ToString("R") + ", " + q.z.ToString("R") + ", " + q.w.ToString("R") + ")"; }
        static string Path(Transform t, Transform top) { string s = t.name; while (t.parent != null && t.parent != top) { t = t.parent; s = t.name + "/" + s; } return s; }
    }
}
