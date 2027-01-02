// A designed destroyer read and worked out, for the part. No calls into the game.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace KerbachEngineering.Design
{
    public class DestroyerShipPlan : ShipPlan
    {
        public readonly DestroyerDesign d; public readonly DestroyerFigures r; List<DeckGun> guns;
        public DestroyerShipPlan(string design) { d = DestroyerDesign.Parse(design); r = d.Figures(); line = d.ToString(); weight = (float)r.t; keel = (float)r.kg; cost = (float)r.cost; horsepower = (float)d.shp; caliber = (float)d.mc; length = (float)d.lwl; beam = (float)d.bwl; deck = (float)d.hgt; speed = (float)r.kn * .5144f; }
        public override ShipModel Model() { return DestroyerBuilder.Build(d, r); }
        public override ShipModel Model(ICollection<int> apart) { return DestroyerBuilder.Build(d, r, apart); }

        // ---- her main guns as the gun designer's mounts. This plugin doesn't hold the gun designer, so the line is written here; tests/mounts.sh reads it with the real one and compares weight, price, size and shells

        const int Least = 100, Most = 150;                      // mm, the gun designer's limits for ships: GunDesign.SmallestNaval, LargestNaval. Other calibers stay shapes
        static readonly string[] Eras = { "ww1", "interwar", "ww2early", "ww2late", "postwar" };
        bool Old { get { return d.sty == "us1" || d.sty == "uk1"; } }
        /// <summary>Which of the five parts: the time in which such mounts came up.</summary>
        int Era { get { return Old ? 0 : d.dp > 0 && d.enc > 0 ? 3 : d.dp > 0 || d.enc > 0 || d.mk > 1 ? 2 : 1; } }
        string House { get { return d.enc > 0 ? DestroyerPlan.American(d) ? "box" : d.sty == "jp" ? "slope" : "round" : Old ? "bare" : "shield"; } }
        string Drive { get { return d.dp > 0 && DestroyerPlan.American(d) ? "hyd" : d.sty == "jp" || d.mk < 2 && d.enc == 0 ? "hand" : "elec"; } }
        // degrees up. 80 and more: made against aircraft. The others after Fubuki's Type C and the British CP Mk XIX; the rest ESTIMATE
        int Tilt { get { return d.dp > 0 ? 85 : Old ? 20 : d.sty == "jp" ? 55 : d.sty == "uk" ? 40 : d.sty == "de" ? 30 : 35; } }

        public override List<DeckGun> DeckGuns
        {
            get
            {
                if (guns != null) return guns; guns = new List<DeckGun>(); int cal = (int)Math.Round(d.mc); if (cal < Least || cal > Most) return guns; float size = cal / 127f; List<DestroyerPlan.Arc> arcs = r.plan.Arcs(); double t = DestroyerDesign.Mount(cal, d.mk, d.enc > 0, d.dp > 0);
                string line = string.Format(CultureInfo.InvariantCulture, "era:{0} cal:{1} bar:{2:0.#} muz:plain cool:bare feed:hand belt:HE drum:10 trace:4 nx:{3} ny:1 gx:{4:0.###} gy:0.2 mount:ship ring:1 drive:{5} crew:in tilt:{6} side:both house:{7}", Era, cal, DestroyerPlan.Calibers(d), d.mk, size, Drive, Tilt, House);
                for (int i = 0; i < arcs.Count; i++)
                {
                    DeckItem g = arcs[i].gun; guns.Add(new DeckGun { place = i, part = "kerbachShipGun_" + Eras[Era], design = line, ammo = "KerbachShip" + cal + "Ammo", locks = cal > 120 ? new[] { "kerbachOption_gunShipMount", "kerbachOption_gunShipLarge" } : new[] { "kerbachOption_gunShipMount" },
                        at = new Vector3((float)g.x, (float)g.z, -(float)g.foot), way = (float)g.way, port = arcs[i].Port, starboard = arcs[i].Starboard, tonnes = (float)t, cost = (float)t * 180, high = 1.1f * size, rounds = d.mk * d.rnd });
                }
                return guns;
            }
        }
    }
}
