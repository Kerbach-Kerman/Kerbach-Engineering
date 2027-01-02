// Which kind of bomb struck, how deep it went, and how the fire then wears the ship down. No calls into the game.
// The rules are those of the ship designer's window (bomb and track in ship-rules.js, pull request 4); tests/run.sh compares them with its figures. All of them are GUESSES there too.
using System;

namespace KerbachShipTest
{
    public enum BombKind { HighExplosive, ArmorPiercing }

    public class BombHit { public BombKind kind; public string where; public float hitPoints, fire, burnt; }      // burnt: share of the aircraft below that are lost at once

    public static class Bomb
    {
        /// <summary>A bomb says itself what armor it goes through (kerbachPierces in its .cfg, mm), or its weight tells: a bomb made to pierce armor is mostly steel.
        /// Explosive, in kg of TNT, over the whole weight: Type 99 No. 80 .04, Fritz X .20; general purpose .27 to .31; the others .36 and more. Small fragmentation bombs
        /// are mostly steel too (.10 and .17), so nothing under 100 kg counts as armor-piercing by its weight.</summary>
        public const float Steel = .23f, Small = 100;
        public static BombKind Kind(float pierces, float tnt, float kilograms) { return pierces > 0 ? (pierces >= 70 ? BombKind.ArmorPiercing : BombKind.HighExplosive) : kilograms >= Small && tnt / kilograms < Steel ? BombKind.ArmorPiercing : BombKind.HighExplosive; }

        /// <summary>mm of deck: flight deck, hangar deck, armor deck. hangar: is there one below this place? engines: is the machinery? middle: inside the armored middle of the ship?</summary>
        public static BombHit Strike(BombKind kind, float pierces, float tnt, float flightDeck, float hangarDeck, float armorDeck, bool hangar, bool engines, bool middle, bool parked, bool closed)
        {
            bool ap = kind == BombKind.ArmorPiercing; float left = (pierces > 0 ? pierces : ap ? 100 : 45) - flightDeck, hot = ap ? .12f : .42f; var h = new BombHit { kind = kind };
            if (left <= 0) { h.where = "flight deck"; h.hitPoints = ap ? 100 : 400; h.fire = parked && !ap ? .15f : 0; }
            else if (hangar && (!ap || (left -= middle ? hangarDeck : 0) <= 0)) { h.where = "hangar"; h.hitPoints = ap ? 600 : 1000; h.fire = hot * (closed ? 1.2f : 1); h.burnt = ap ? .08f : .2f; }
            else if (!hangar && !ap || (left -= middle ? armorDeck : 0) <= 0 || !middle || !engines) { h.where = "hull"; h.hitPoints = 1300; h.fire = hot * .6f; h.burnt = hangar ? .05f : 0; }
            else { h.where = "machinery"; h.hitPoints = 1800; h.fire = hot; h.burnt = .05f; }
            // the window knows bombs of 500 kg only: 220 kg of TNT, 70 if armor-piercing. Others by their charge. ESTIMATE
            float size = Size(tnt, ap ? 70 : 220); h.hitPoints *= size; h.fire *= size; h.burnt = Math.Min(1, h.burnt * size); return h;
        }
        public static float Size(float tnt, float usual) { return (float)Math.Min(2.5, Math.Pow(Math.Max(0, tnt) / usual, .67)); }
    }

    public class Blaze
    {
        public float full = 30800, left = 30800;                            // the ship's own hit points, not BDArmory's
        public float feed = .032f, fight = .0386f;                          // a minute: what aviation fuel, aircraft and closed sides give the fire, and what crew and pumps take
        public float fire, lost;                                            // 1: the hangar burns from end to end; lost: share of the aircraft below
        public bool BurntOut { get { return left <= 0; } }

        public void Hit(BombHit h) { left = Math.Max(0, left - h.hitPoints); fire = Math.Min(1.2f, fire + h.fire); lost = Math.Min(1, lost + h.burnt); }
        public void Hit(float hitPoints) { left = Math.Max(0, left - hitPoints); }

        /// <summary>minutes of the fire's own time. power: share of it that the pumps still have.</summary>
        public void Step(float minutes, float power)
        {
            for (float done = 0; done < minutes - 1e-6f && fire > 0;)
            {
                float d = Math.Min(.5f, minutes - done), fought = fight * (.6f + .4f * power); done += d;
                left = Math.Max(0, left - fire * full * .0045f * d); lost = Math.Min(1, lost + fire * .004f * d);
                fire = fire < .02f ? 0 : Math.Min(2, Math.Max(0, fire * (1 + d * (feed * (1 - fire / 3) - fought * (1 + .5f * Math.Max(0, .5f - fire))))));
            }
        }
    }
}
