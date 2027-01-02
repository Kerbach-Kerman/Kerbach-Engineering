// The guns on a designed ship's deck. Each is a part of its own, a ship mount of the gun designer (../gunpart/DesignedMount.cs), so BDArmory fires it and it can be shot away. Which places she has comes from her design (ShipPlan.DeckGuns).
// The hull draws a plain gun where no such part stands, and gives up the weight and price of those that do. Shells lie in her magazine, a resource of the hull. ShipDesigner.cs puts the guns on deck.
// KerbachShips.dll doesn't hold the gun designer's classes: the gun's module is reached by name.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public partial class KerbachShip
    {
        [KSPField(isPersistant = true)] public string mounted = "";         // places where guns stand, "0,1,4". In flight they stay as they were at the start: a gun that was shot away doesn't come back as a shape
        const string GunModule = "KerbachDesignedGun", Stores = "KerbachShip"; const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        static PartModule Gun(Part p) { foreach (PartModule m in p.Modules) if (m.moduleName == GunModule) return m; return null; }
        static T Read<T>(PartModule m, string field, T other) { FieldInfo f = m.GetType().GetField(field, Any); return f != null && f.GetValue(m) is T ? (T)f.GetValue(m) : other; }
        static void Write(PartModule m, string field, object value) { FieldInfo f = m.GetType().GetField(field, Any); if (f != null) f.SetValue(m, value); }
        static void Order(PartModule m, string method, params object[] with) { MethodInfo f = m.GetType().GetMethod(method, Any, null, with.Select(w => w.GetType()).ToArray(), null); if (f == null) Debug.LogError("[KerbachShips] the gun designer has no " + method); else f.Invoke(m, with); }

        List<int> Apart { get { return mounted.Split(',').Select(w => { int n; return int.TryParse(w, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : -1; }).Where(n => n >= 0).Distinct().ToList(); } }
        IEnumerable<DeckGun> Real { get { List<int> places = Apart; return plan == null ? Enumerable.Empty<DeckGun>() : plan.DeckGuns.Where(g => places.Contains(g.place)); } }

        /// <summary>Where a gun's foot stands, in the part's axes.</summary>
        public Vector3 Foot(DeckGun g) { return g.at + new Vector3(0, 0, plan.keel); }
        public string Coat { get { Color a = ShipPaint.Of(paint, "house"), b = ShipPaint.Of(paint, "steel"); return string.Format(CultureInfo.InvariantCulture, "{0:0.###},{1:0.###},{2:0.###}|{3:0.###},{4:0.###},{5:0.###}", a.r, a.g, a.b, b.r, b.g, b.b); } }
        public string CoatPicture { get { string name; float size; ShipPaint.Picture(paint, "house", out name, out size); return name + "|" + size.ToString("0.###", CultureInfo.InvariantCulture); } }

        // ---- in the hangar

        Dictionary<int, Part> Standing()
        {
            var at = new Dictionary<int, Part>(); foreach (Part p in part.children)
            {
                PartModule m = Gun(p); int place = m == null ? -1 : Read(m, "place", -1); if (place < 0) continue;
                // a copy of a gun that she has already is the player's own: it stays where it was put and turns as it likes
                if (at.ContainsKey(place)) { Write(m, "place", -1); Order(m, "Settle", 180f, 180f, Coat, CoatPicture); } else at[place] = p;
            }
            return at;
        }
        // notes which places are taken; true if that has changed
        bool Count() { string now = string.Join(",", Standing().Keys.OrderBy(k => k).Select(k => k.ToString(CultureInfo.InvariantCulture)).ToArray()); if (now == mounted) return false; mounted = now; return true; }
        /// <summary>A gun was taken off or put on by hand: its place gets the plain gun back, or loses it.</summary>
        public void Recount() { if (settling || !ready || !Count()) return; Rebuild(); Arrange(); Undo.Remember(); }

        /// <summary>What the design wants and isn't there, and what stands there and doesn't belong. Returns why some can't be had yet, or null.</summary>
        public string Compare(out List<DeckGun> missing, out List<Part> surplus)
        {
            Dictionary<int, Part> have = Standing(); List<DeckGun> want = plan.DeckGuns; string locked = null; missing = new List<DeckGun>(); surplus = new List<Part>();
            foreach (var h in have) { DeckGun g = want.FirstOrDefault(w => w.place == h.Key); if (g == null || h.Value.partInfo.name.Replace('.', '_') != g.part) surplus.Add(h.Value); }
            foreach (DeckGun g in want)
            {
                if (have.ContainsKey(g.place) && !surplus.Contains(have[g.place])) continue; string name = g.part.Replace('_', '.'), no = PartLoader.getPartInfoByName(name) == null ? "the part " + g.part + " is missing" : new[] { g.part }.Concat(g.locks).Select(l => Research.Blocked(l)).FirstOrDefault(b => b != null);
                if (no != null) locked = "Her guns are only shapes until ships' guns are researched: " + no; else missing.Add(g);
            }
            return locked;
        }

        /// <summary>Gives every gun on deck its place, design and paint.</summary>
        void Arrange()
        {
            if (!HighLogic.LoadedSceneIsEditor) return;
            foreach (var h in Standing())
            {
                DeckGun g = plan.DeckGuns.FirstOrDefault(w => w.place == h.Key); Part p = h.Value; PartModule m = Gun(p); if (g == null) continue; Vector3 at = Foot(g); Quaternion turn = ShipAssembly.Facing(g.way);
                p.attPos0 = at; p.attPos = Vector3.zero; p.attRotation0 = turn; p.attRotation = Quaternion.identity; p.transform.position = part.transform.TransformPoint(at); p.transform.rotation = part.transform.rotation * turn;
                if (Read(m, "design", "") != g.design && p.partInfo.name.Replace('.', '_') == g.part) Order(m, "Take", g.design, false); Order(m, "Settle", g.port, g.starboard, Coat, CoatPicture);
            }
        }

        // ---- weight, price, shells

        // the magazine's shells are a resource, which KSP weighs by itself; their price stays in the ship's, where KSP expects a part's full tanks to be
        float GunTonnes { get { float t = 0; foreach (DeckGun g in Real) t += g.tonnes + g.rounds * ShellTonnes(g.ammo); return t; } }
        float GunCost { get { return Real.Sum(g => g.cost); } }
        static float ShellTonnes(string ammo) { PartResourceDefinition d = PartResourceLibrary.Instance == null ? null : PartResourceLibrary.Instance.GetDefinition(ammo); return d == null ? 0 : d.density; }

        // fills the magazine for the guns that stand on deck. In flight it holds what was left
        void Stock()
        {
            if (!HighLogic.LoadedSceneIsEditor) return; var want = Real.GroupBy(g => g.ammo).ToDictionary(g => g.Key, g => (float)g.Sum(x => x.rounds)); bool changed = false;
            foreach (PartResource old in part.Resources.Cast<PartResource>().Where(r => r.resourceName.StartsWith(Stores, StringComparison.Ordinal) && !want.ContainsKey(r.resourceName)).ToList()) { part.RemoveResource(old.resourceName); changed = true; }
            foreach (var w in want)
            {
                PartResource now = part.Resources.Get(w.Key); if (now != null && Mathf.Abs((float)now.maxAmount - w.Value) < .5f) continue; if (PartResourceLibrary.Instance.GetDefinition(w.Key) == null) { Debug.LogError("[KerbachShips] KSP knows no resource called " + w.Key); continue; }
                float share = now == null || now.maxAmount < 1 ? 1 : (float)(now.amount / now.maxAmount); if (now != null) part.RemoveResource(w.Key); var node = new ConfigNode("RESOURCE"); node.AddValue("name", w.Key); node.AddValue("amount", Mathf.Round(w.Value * share).ToString(CultureInfo.InvariantCulture)); node.AddValue("maxAmount", w.Value.ToString(CultureInfo.InvariantCulture)); part.AddResource(node); changed = true;
            }
            if (!changed) return; part.ResetSimulationResources(); GameEvents.onPartResourceListChange.Fire(part); MonoUtilities.RefreshPartContextWindow(part);
        }

        // ---- in flight

        // a burnt-out ship's magazine is shut, and then her guns are silent
        void Supply() { foreach (PartResource r in part.Resources) if (r.resourceName.StartsWith(Stores, StringComparison.Ordinal) && r.flowState == BurntOut) r.flowState = !BurntOut; }

        // Hull and guns together have their centre of mass where the design says. The guns are heavy and stand high, so the hull's own lies lower, and fore or aft of the middle if they stand unevenly
        Vector3 Balance()
        {
            Vector3 sum = new Vector3(0, 0, -body.mass) * plan.weight; float rest = plan.weight; foreach (DeckGun g in Real) { sum -= (g.at + new Vector3(0, 0, -g.high)) * g.tonnes; rest -= g.tonnes; }
            return sum / rest + new Vector3(0, 0, plan.keel);
        }

        // BDArmory's pilot for ships must know how fast this one is. Its own figures are for tanks
        void Pilot()
        {
            if (!HighLogic.LoadedSceneIsEditor || plan == null || plan.speed <= 0) return; foreach (PartModule m in part.Modules) if (m.moduleName == "BDModuleSurfaceAI") { Write(m, "MaxSpeed", Mathf.Round(plan.speed)); Write(m, "CruiseSpeed", Mathf.Round(plan.speed * .7f)); }
        }
    }
}
