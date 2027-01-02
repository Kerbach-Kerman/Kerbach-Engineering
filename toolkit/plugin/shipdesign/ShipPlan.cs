// A design of any kind, read and worked out: all that the part (../shippart) needs to know before she swims. Each kind has its own; carriers' is here. No calls into the game.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace KerbachEngineering.Design
{
    /// <summary>A gun that stands on deck as a part of its own, one of the gun designer's ship mounts (../gundesign/ShipMount.cs), so that it can fire and be shot away. Its weight and price are among the ship's and go over to it.</summary>
    public class DeckGun
    {
        public int place; public string part, design, ammo; public string[] locks;      // place: which of her main guns; design: a whole line of the gun designer's; locks: options that must be researched first
        public Vector3 at; public float way;                    // its foot in the hull's axes (x starboard, y ahead, z down, from the keel amidships); where it looks at rest, degrees to starboard of ahead
        public float port, starboard;                           // how far it may turn to each side from there
        public float tonnes, cost, high; public int rounds;     // high: centre of mass over its foot; rounds: its share of the magazine
    }

    /// <summary>A design read and worked out: what the part needs to know of it before she swims. Metres, tonnes, millimetres.</summary>
    public abstract class ShipPlan
    {
        public string line;                                     // the whole design as it is saved, tidied
        public float weight, keel, cost, horsepower, caliber, length, beam, deck;       // keel: centre of mass over the keel; cost in funds; deck: height over the keel on which other parts stand
        /// <summary>Her shapes, with plain guns on their places. Worked out when asked for.</summary>
        public abstract ShipModel Model();
        /// <summary>The same without the guns of these places: parts of their own stand there.</summary>
        public virtual ShipModel Model(ICollection<int> apart) { return Model(); }
        /// <summary>The guns that can be parts of their own. Empty where all guns are still only shapes.</summary>
        public virtual List<DeckGun> DeckGuns { get { return None; } }
        static readonly List<DeckGun> None = new List<DeckGun>();
        public float speed;                                     // m/s at full power, for BDArmory's pilot; 0: not told
    }

    public class CarrierPlan : ShipPlan
    {
        public readonly ShipDesign d; public readonly ShipFigures r;
        public CarrierPlan(string design)
        {
            d = ShipDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)Math.Max(d.bc, d.hc); length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt; speed = (float)r.kn * .5144f;
        }
        public override ShipModel Model() { return Seen(ShipBuilder.Build(d, r, true)); }
        public override ShipModel Model(ICollection<int> apart) { return Seen(ShipBuilder.Build(d, r, true, apart)); }

        // ---- her heavy guns against aircraft as the gun designer's mounts, as on destroyers (../destroyerdesign/DestroyerShipPlan.cs); ../shippart/tests/mounts.sh compares them with the real gun designer. Big guns and light ones stay shapes

        List<GunPlace> places; List<DeckGun> guns;
        // where they stand comes from the builder, which moves them clear of lifts and funnels. Its last model is asked, so that none is built only for this
        ShipModel Seen(ShipModel m) { if (places == null) places = m.guns.Where(g => g.Heavy).ToList(); return m; }
        /// <summary>Tonnes of a mount made against aircraft: the gun designer's rule (GunDesign.MountTonnes), and DestroyerDesign.Mount.</summary>
        static double Tonnes(double c, bool twin, bool closed) { return 9.5 * Math.Pow(c / 120, 3) * 1.25 * (closed ? 1.3 : 1) * (twin ? 2.35 : 1); }

        public override List<DeckGun> DeckGuns
        {
            get
            {
                if (guns != null) return guns; guns = new List<DeckGun>(); if (!d.Fires || d.h1 + d.h2 == 0) return guns; if (places == null) Model(); int cal = d.Mm;
                for (int i = 0; i < places.Count; i++)
                {
                    GunPlace g = places[i]; if (g.port + g.starboard < 20) continue;      // no room on a crowded deck edge: stays a shape
                    bool twin = g.kind == "twin", closed = (twin ? d.e2 : d.e1) > 0; float size = cal / 127f, t = (float)Tonnes(cal, twin, closed); string part = "kerbachShipGun_" + (closed ? "ww2late" : "ww2early"), house = !closed ? twin || d.sty != "us" ? "shield" : "bare" : d.sty == "us" ? "box" : d.sty == "jp" ? "slope" : "round";
                    string text = string.Format(CultureInfo.InvariantCulture, "era:{0} cal:{1} bar:{2} muz:plain cool:bare feed:hand belt:HE drum:10 trace:4 nx:{3} ny:1 gx:{4:0.###} gy:0.2 mount:ship ring:1 drive:{5} crew:in tilt:85 side:both house:{6}", closed ? 3 : 2, cal, d.Calibers(twin), twin ? 2 : 1, size, closed && d.sty == "us" ? "hyd" : "elec", house);
                    // the ship counts 41.8 t for a single 127 mm mount and 75.3 for a twin, shells and all: what the mount leaves goes to the shells
                    guns.Add(new DeckGun { place = i, part = part, design = text, ammo = "KerbachShip" + cal + "Ammo", locks = cal > 120 ? new[] { "kerbachOption_gunShipMount", "kerbachOption_gunShipLarge" } : new[] { "kerbachOption_gunShipMount" },
                        at = ShipKit.Ready(g.at), way = g.way, port = g.port, starboard = g.starboard, tonnes = t, cost = t * 180, high = 1.1f * size, rounds = (twin ? 2 : 1) * (closed ? 400 : 450) });
                }
                return guns;
            }
        }
    }
}
