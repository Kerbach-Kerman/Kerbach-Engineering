// The hull: owns the tank's design, holds fuel, driver and engine, and brings the turret and the tracks to their places when the design changes.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using KerbachEngineering.Design;
using UnityEngine;

namespace KerbachEngineering
{
    public class KerbachTankHull : TankPiece
    {
        [KSPField(isPersistant = true)] public bool assembled;              // the turret and the tracks have been put on once
        // plain figures for strategy mods, which read them from the craft file
        [KSPField(isPersistant = true)] public string options = "";
        [KSPField(isPersistant = true)] public string era = "";
        [KSPField(isPersistant = true)] public float horsepower, caliber, tonnes;
        [KSPField(guiActiveEditor = true, guiName = "Design")] public string shown = "";
        [KSPField(guiActive = true, guiName = "Engine")] public string engine = "";
        [KSPField(guiActiveEditor = true, guiName = "Paint"), UI_ChooseOption(scene = UI_Scene.Editor)] public string color = "White";

        [KSPField(guiActive = false, guiActiveEditor = false, guiName = "Shell"), UI_ChooseOption(scene = UI_Scene.All)] public string shell = "0";       // the turret fills this in (TankTurret.cs, Offer)

        HullModel model; UndoStep undoStep; bool settling; float settleTime;
        internal UndoStep Undo { get { return undoStep ?? (undoStep = new UndoStep(part)); } }

        /// <summary>Flight: there is fuel, so the tracks pull.</summary>
        public bool Running { get; private set; }
        public TankFigures Figures { get { return figures; } }
        public TankDesign Made { get { return made; } }

        [KSPEvent(guiActive = false, guiActiveEditor = true, guiName = "Design tank")]
        public void DesignTank() { TankDesigner.Open(part); }

        public override void OnStart(StartState state)
        {
            base.OnStart(state); color = paint; Running = true;
            var choose = Fields["color"].uiControlEditor as UI_ChooseOption; if (choose != null) { choose.options = choose.display = Paints; choose.onFieldChanged = (f, o) => { if (color != paint) Take(design, color); }; }
            if (HighLogic.LoadedSceneIsEditor) StartCoroutine(Late());
        }

        IEnumerator Late() { yield return null; yield return null; Arrange(); Undo.Remember(); }

        protected override void Build()
        {
            model = TankBuilder.Hull(made); Transform core = One("Core"), skin = One("Skin");
            Wear(core, Shape("Core", model.metal)); Wear(skin, Shape("Skin", model.skin));
            List<Transform> solids = Copies("Hull", model.solids.Count); for (int i = 0; i < solids.Count; i++) Solid(solids[i], "Hull" + i, model.solids[i], i > 0);
            float half = (float)made.len / 2; Transform door = One("airlock"); door.localPosition = new Vector3(0, -half - .1f, 0); door.localRotation = Quaternion.LookRotation(Vector3.down, Vector3.back);
            SetNode("turret", model.turret, Vector3.back); SetNode("trackL", model.trackLeft, Vector3.left); SetNode("trackR", model.trackRight, Vector3.right);
            Plates = new PlateSet(this, Tracker, part.transform, model.plates, made, plateLeft);
            part.CoMOffset = new Vector3(0, 0, (float)(made.hl - made.hu) * .5f + .1f);
            shown = TankFamily.One.Name(design); horsepower = (float)made.hp; caliber = (float)made.cal; tonnes = Mathf.Round((float)figures.t * 10) / 10; era = made.era;
        }

        protected override IEnumerable<Vector3> Underside(TankDesign d) { return TankBuilder.Hull(d).solids.SelectMany(s => s); }

        protected override void Load() { Fill(new Dictionary<string, float> { { "LiquidFuel", Mathf.Round(Litres(made) * FuelUnits * 10) / 10 }, { "ElectricCharge", 200 } }); }

        protected override float Tonnes { get { return Mathf.Max(.3f, (float)(figures.t - figures.trk) - TowerTonnes(figures) - AmmoTonnes(made) - Weighs("LiquidFuel", Litres(made) * FuelUnits)); } }
        protected override float Cost { get { return (float)figures.cost * .5f; } }
        protected override float Hits { get { return (float)figures.hits * .65f; } }

        // ---- the other pieces

        public IEnumerable<TankPiece> Pieces { get { return part.children.Select(c => c.FindModuleImplementing<TankPiece>()).Where(p => p != null && !(p is KerbachTankHull)); } }

        /// <summary>Where a piece belongs, in the hull's axes. side: 0 the turret, 1 the right track, -1 the left one.</summary>
        public Vector3 Place(int side) { return side == 0 ? model.turret : (side > 0 ? model.trackRight : model.trackLeft) + new Vector3(side * (float)made.tw / 200, 0, 0); }

        public static int Side(TankPiece piece) { var track = piece as KerbachTankTrack; return track == null ? 0 : track.side; }

        public List<int> Missing { get { var have = new HashSet<int>(Pieces.Select(Side)); return new[] { 0, 1, -1 }.Where(s => !have.Contains(s)).ToList(); } }

        /// <summary>Gives every piece the hull's design and puts it where that has its joint. What the player moved with the offset tool stays moved.</summary>
        internal void Arrange()
        {
            foreach (TankPiece piece in Pieces.ToList())
            {
                if (piece.design != design || piece.paint != paint) piece.Put(design, paint);
                Vector3 at = Place(Side(piece)); Part p = piece.part; p.attPos0 = at; p.attRotation0 = Quaternion.identity;
                p.transform.position = part.transform.TransformPoint(at + p.attPos); p.transform.rotation = part.transform.rotation * p.attRotation;
            }
        }

        protected override bool Rough(Transform skin) { return made.armk == "cast"; }

        /// <summary>From the window or the menu: another design or paint.</summary>
        public void Take(string wanted, string coat)
        {
            Undo.Begin(); Put(wanted, coat); color = coat; Arrange(); Undo.Remember();
            settleTime = .3f; if (!settling) StartCoroutine(Settle());
        }

        IEnumerator Settle()
        {
            settling = true;
            while (settleTime > 0 || Input.GetMouseButton(0)) { settleTime -= Time.unscaledDeltaTime; yield return null; }     // one drag is one step to undo
            settling = false; Settled(); foreach (TankPiece piece in Pieces) piece.Settled();
            Undo.End();                                                     // tells everyone that the craft changed, and lets KSP keep it for Ctrl+Z
        }

        // ---- the engine: burns fuel, so that a full tank lasts for the designed range at top speed

        void FixedUpdate()
        {
            if (!HighLogic.LoadedSceneIsFlight || figures == null || vessel == null || part.packed) return;
            float gas = Mathf.Abs(Mathf.Clamp(vessel.ctrlState.wheelThrottle, -1, 1)), full = Litres(made) / Mathf.Max(1, (float)figures.range) * (float)figures.top / 3600 * FuelUnits, want = full * (.06f + .94f * gas) * Time.fixedDeltaTime;
            Running = CheatOptions.InfinitePropellant || part.RequestResource("LiquidFuel", (double)want) > want * .5;
            if (Running) part.RequestResource("ElectricCharge", -(double)(4 * Time.fixedDeltaTime));
            engine = !Running ? "no fuel" : Mathf.RoundToInt((float)vessel.srfSpeed * 3.6f) + " km/h, " + Mathf.RoundToInt(gas * 100) + " %";
        }
    }
}
