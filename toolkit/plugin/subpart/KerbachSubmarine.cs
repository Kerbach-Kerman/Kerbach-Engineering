// The captain's orders for a designed submarine: how deep, crash dive, periscope depth, up again, and every bottle open. What she does with them is in Diving.cs; this module only passes orders on and shows how she stands.
// It sits on the same part as KerbachShip (../shippart/ShipPart.cs) and keeps quiet when the design is another kind of ship. Depths are those of the keel.
using System.Collections;
using KerbachEngineering.Ships;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachSubmarine : PartModule
    {
        const string Group = "KerbachSubmarine", Title = "Submarine";
        [KSPField(guiActive = true, guiName = "Depth ordered", guiUnits = " m", groupName = Group, groupDisplayName = Title), UI_FloatRange(minValue = 0, maxValue = 200, stepIncrement = 1)] public float ordered;
        [KSPField(guiActive = true, guiName = "Depth", groupName = Group, groupDisplayName = Title)] public string depthText = "";
        [KSPField(guiActive = true, guiName = "Running on", groupName = Group, groupDisplayName = Title)] public string engineText = "";
        [KSPField(guiActive = true, guiName = "Battery", groupName = Group, groupDisplayName = Title)] public string batteryText = "";
        [KSPField(guiActive = true, guiName = "Compressed air", groupName = Group, groupDisplayName = Title)] public string airText = "";
        [KSPField(guiActive = true, guiName = "Diving tanks", groupName = Group, groupDisplayName = Title)] public string tankText = "";
        [KSPField(guiActive = true, guiName = "Pressure hull", groupName = Group, groupDisplayName = Title)] public string hullText = "";
        // a battery that lasts a day would never run low in a game; air bottles fill as much faster
        [KSPField(isPersistant = true, guiActive = true, guiName = "Battery, times real speed", groupName = Group, groupDisplayName = Title), UI_FloatRange(minValue = 1, maxValue = 60, stepIncrement = 1)] public float pace = 10;

        static readonly string[] Shown = { "ordered", "depthText", "engineText", "batteryText", "airText", "tankText", "hullText", "pace" }, Orders = { "Periscope", "Crash", "Surface", "Blow" }, Keys = { "PeriscopeAction", "CrashAction", "SurfaceAction", "BlowAction" };
        KerbachShip ship; SubBody sub; float last; bool warnedDeep, warnedEmpty, warnedAir, crushed;

        public SubBody Sub { get { return sub; } }
        public Diving Dive { get { return sub == null ? null : sub.dive; } }

        public override void OnStart(StartState state) { ship = part.FindModuleImplementing<KerbachShip>(); Show(false); if (HighLogic.LoadedSceneIsFlight) StartCoroutine(Begin()); }
        // the ship's own module makes her body in its OnStart, which may come after ours
        IEnumerator Begin()
        {
            yield return null; sub = ship == null ? null : ship.Body as SubBody; if (sub == null) { enabled = false; yield break; }
            Show(true); last = ordered = sub.dive.order; var range = Fields["ordered"].uiControlFlight as UI_FloatRange; if (range != null) range.maxValue = Mathf.Floor(sub.dive.collapse);
        }
        void Show(bool on) { foreach (string f in Shown) if (Fields[f] != null) Fields[f].guiActive = on; foreach (string e in Orders) if (Events[e] != null) Events[e].guiActive = on; foreach (string a in Keys) if (Actions[a] != null) Actions[a].active = on || HighLogic.LoadedSceneIsEditor; }

        // ---- orders
        /// <summary>To this depth of the keel; less than half the depth at which the periscope sees means: to the surface.</summary>
        public void Order(float depth, bool crash = false)
        {
            if (sub == null) return; Diving q = sub.dive; depth = depth < q.peri * .5f ? 0 : Mathf.Clamp(depth, q.peri, q.collapse); q.order = depth; q.crash = crash && depth > 0; if (depth > 0) q.blow = false; last = ordered = depth;
        }
        [KSPEvent(guiActive = true, guiName = "Periscope depth", groupName = Group, groupDisplayName = Title)] public void Periscope() { if (sub != null) Order(sub.dive.peri); }
        [KSPEvent(guiActive = true, guiName = "Crash dive!", groupName = Group, groupDisplayName = Title)] public void Crash() { if (sub == null) return; Order(Mathf.Max(Mathf.Min(sub.dive.safe * .5f, 80), sub.dive.peri + 10), true); Say("Alarm! Diving to " + ordered.ToString("0") + " m"); }
        [KSPEvent(guiActive = true, guiName = "Surface", groupName = Group, groupDisplayName = Title)] public void Surface() { Order(0); }
        [KSPEvent(guiActive = true, guiName = "Blow all tanks", groupName = Group, groupDisplayName = Title)] public void Blow() { if (sub == null) return; Order(0); sub.dive.blow = true; Say("Every bottle open"); }
        [KSPAction("Periscope depth")] public void PeriscopeAction(KSPActionParam p) { Periscope(); }
        [KSPAction("Crash dive")] public void CrashAction(KSPActionParam p) { Crash(); }
        [KSPAction("Surface")] public void SurfaceAction(KSPActionParam p) { Surface(); }
        [KSPAction("Blow all tanks")] public void BlowAction(KSPActionParam p) { Blow(); }

        void Say(string text) { if (vessel != null && vessel.isActiveVessel) ScreenMessages.PostScreenMessage(text, 5, ScreenMessageStyle.UPPER_CENTER); }

        void Update()
        {
            if (sub == null || vessel == null || !HighLogic.LoadedSceneIsFlight) return; Diving q = sub.dive; sub.Pace = pace;
            // the slider was moved, or she acts on her own: comes up with an empty battery
            if (Mathf.Abs(ordered - last) > .4f) { if (!Input.GetMouseButton(0)) Order(ordered, q.crash); } else if (Mathf.Abs(q.order - last) > .4f) last = ordered = q.order;
            if (Time.frameCount % 15 != 0) return; float gone = Mathf.Max(0, q.Depth - q.middle), safe = q.safe * q.strength, kw = q.hotel + (sub.Electric ? Mathf.Abs(sub.drive.now) * q.motorKw / .87f : 0);
            depthText = q.Depth < q.deck - .3f ? q.Tanks < .1f ? "on the surface" : "decks awash" : q.Depth.ToString("0") + " m, safe to " + safe.ToString("0"); engineText = sub.Electric ? "motors" : q.Depth > q.deck - .3f ? "diesels, through the snorkel" : "diesels";
            float share = q.kwh / Mathf.Max(1, q.kwhFull), hours = q.Hours(kw) * share / Mathf.Max(1, pace); batteryText = (share * 100).ToString("0") + " %" + (sub.Electric ? ", lasts " + (hours < 2 ? (hours * 60).ToString("0") + " min" : hours.ToString("0.0") + " h") : share < .995f ? ", charging" : "");
            airText = (q.bottles / Mathf.Max(1, q.bottlesFull) * 100).ToString("0") + " %"; tankText = (q.Tanks * 100).ToString("0") + " % full of water"; hullText = q.crushed ? "crushed" : (q.strength * 100).ToString("0") + " %" + (sub.Holed > 0 ? ", " + sub.Holed + " rooms holed" : "") + (gone > safe ? ", leaks under the pressure" : "");
            if (gone > safe != warnedDeep) { warnedDeep = gone > safe; if (warnedDeep) Say("Too deep: her hull creaks at " + gone.ToString("0") + " m"); } if (q.empty != warnedEmpty) { warnedEmpty = q.empty; if (q.empty) Say("The battery is empty, she comes up"); } if (q.lowAir != warnedAir) { warnedAir = q.lowAir; if (q.lowAir) Say("Little compressed air left"); } if (q.crushed && !crushed) { crushed = true; Say("The pressure hull is crushed"); }
        }
    }
}
