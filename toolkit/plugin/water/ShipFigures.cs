// What water costs a ship that never planes: wave drag and the drag of its shape, and what a propeller makes of an engine's power. Plain numbers in and out.
// Waves and shape: J. Holtrop and G. G. J. Mennen, An Approximate Power Prediction Method, International Shipbuilding Progress 29 (1982), a fit to some 330
// model tests and ship trials at a Dutch towing tank. Over a Froude number of 0.4 it goes over into Holtrop's fit for fast ships of 1984.
// ../water/tests/ShipFiguresTests.cs runs the worked example of the paper and real carriers. The fit holds for prismatic coefficients from 0.55 to 0.85 and
// lengths of 3.9 to 15 times the beam; a ship on its side or under water is none of these, so the figures going in are held inside those limits.
// Units: metres, seconds, tonnes, kilonewtons, kilowatts.
using System;

namespace KerbachEngineering.Water
{
    /// <summary>The part of a hull that is under water.</summary>
    public struct ShipShape
    {
        public double length, beam, draft, volume;
        public double prismatic, middle, plane;         // shares: volume of length x largest cross-section, that section of beam x draft, water plane of length x beam
        public double centre;                           // of the volume, ahead of the middle, in % of the length

        public ShipShape Held()
        {
            ShipShape s = this;
            s.beam = Hold(beam, length / 15, length / 3.9); s.draft = Hold(draft, s.beam / 5, s.beam / 2);
            s.prismatic = Hold(prismatic, .5, .85); s.middle = Hold(middle, .6, 1); s.plane = Hold(plane, .55, .95); s.centre = Hold(centre, -5, 5);
            return s;
        }
        static double Hold(double x, double low, double high) { return Math.Max(low, Math.Min(high, double.IsNaN(x) ? low : x)); }
    }

    public static class ShipFigures
    {
        // shafts, struts, rudders and bilge keels drag too: this share of the hull's friction. ESTIMATE, real warships lie between 5 and 12 %
        public static double Fittings = .08;
        // of the power at the shafts, what is left after the wake, blade friction and swirl, before the loss every propeller must have. One number for all
        // ships, chosen so that the twelve figures in ShipFiguresTests.cs lie as much above as below the real speeds
        public static double Propeller = .60;

        const double Most = .2;                             // no hull at any speed drags more than this share of its weight by waves; holds the fits outside their range

        static double Run(ShipShape s) { return s.length * (1 - s.prismatic + .06 * s.prismatic * s.centre / (4 * s.prismatic - 1)); }

        /// <summary>Half the angle, in degrees, at which the water line meets at the bow.</summary>
        public static double Entrance(ShipShape s)
        {
            double inner = Math.Max(.01, 1 - s.prismatic - .0225 * s.centre);
            return 1 + 89 * Math.Exp(-Math.Pow(s.length / s.beam, .80856) * Math.Pow(1 - s.plane, .30484) * Math.Pow(inner, .6367) * Math.Pow(Run(s) / s.beam, .34574) * Math.Pow(100 * s.volume / Math.Pow(s.length, 3), .16302));
        }

        /// <summary>How many times the friction of a flat plate the hull's shape makes it.</summary>
        public static double Form(ShipShape s)
        {
            double t = s.draft / s.length, c = t > .05 ? Math.Pow(t, .2228446) : t > .02 ? 48.2 * Math.Pow(t - .02, 2.078) + .479948 : .479948;
            return .93 + c * Math.Pow(s.beam / Run(s), .92497) * Math.Pow(.95 - s.prismatic, -.521448) * Math.Pow(1 - s.prismatic + .0225 * s.centre, .6906);
        }

        /// <summary>Wave drag as a share of the weight of water pushed aside. froude: speed / sqrt(g x length). calm: 1, or less for a bulb at the bow or a wide transom.</summary>
        public static double Waves(ShipShape s, double froude, double calm = 1)
        {
            if (froude < .05) return 0;
            if (froude <= .4) return Math.Min(Most, calm * Slow(s, froude));
            if (froude >= .55) return Math.Min(Most, calm * Fast(s, froude));
            double slow = Slow(s, .4), fast = Fast(s, .55);
            return Math.Min(Most, calm * (slow + (fast - slow) * (froude - .4) / .15));
        }

        static double Ripple(ShipShape s)
        {
            double slender = Math.Pow(s.length, 3) / s.volume;
            return slender < 512 ? -1.69385 : slender > 1727 ? 0 : -1.69385 + (s.length / Math.Pow(s.volume, 1 / 3.0) - 8) / 2.36;
        }
        static double Crests(ShipShape s, double froude) { double l = s.length / s.beam; return Math.Cos((1.446 * s.prismatic - (l < 12 ? .03 * l : .36)) / (froude * froude)); }

        static double Slow(ShipShape s, double froude)
        {
            double b = s.beam / s.length, cp = s.prismatic;
            double c7 = b < .11 ? .229577 * Math.Pow(b, .33333) : b > .25 ? .5 - .0625 / b : b;
            double c1 = 2223105 * Math.Pow(c7, 3.78613) * Math.Pow(s.draft / s.beam, 1.07961) * Math.Pow(90 - Entrance(s), -1.37565);
            double c16 = cp < .8 ? 8.07981 * cp - 13.8673 * cp * cp + 6.984388 * cp * cp * cp : 1.73014 - .7067 * cp;
            double m1 = .0140407 * s.length / s.draft - 1.75254 * Math.Pow(s.volume, 1 / 3.0) / s.length - 4.79323 * b - c16;
            double m2 = Ripple(s) * cp * cp * Math.Exp(-.1 / (froude * froude));
            return c1 * Math.Exp(m1 * Math.Pow(froude, -.9) + m2 * Crests(s, froude));
        }

        static double Fast(ShipShape s, double froude)
        {
            double c17 = 6919.3 * Math.Pow(s.middle, -1.3346) * Math.Pow(s.volume / Math.Pow(s.length, 3), 2.00977) * Math.Pow(Math.Max(.5, s.length / s.beam - 2), 1.40692);
            double m3 = -7.2035 * Math.Pow(s.beam / s.length, .326869) * Math.Pow(s.draft / s.beam, .605375);
            double m4 = Ripple(s) * .4 * Math.Exp(-.034 * Math.Pow(froude, -3.29));
            return c17 * Math.Exp(m3 * Math.Pow(froude, -.9) + m4 * Crests(s, froude));
        }

        /// <summary>What the water does to a hull that drifts and turns while it goes ahead: kN to starboard amidships, and kNm that turn the bow to starboard. ahead, drift: m/s
        /// forward and to starboard; turn: radians a second to starboard. Clarke, Gedling and Hine's fit to model tests (1983), as textbooks give it; the paper itself was not read.
        /// The bow is pushed harder than the stern, so a hull wants to turn broadside: that is why ships turn in three to four lengths with a small rudder.</summary>
        public static void Steering(ShipShape s, double ahead, double drift, double turn, double density, out double side, out double yaw)
        {
            double l = s.length, t = s.draft / l, b = s.beam / l, flat = s.beam / s.draft, block = s.prismatic * s.middle, k = -Math.PI * t * t * .5 * density * l * l * Math.Abs(ahead);
            double way = ahead < 0 ? -1 : 1;             // going astern, the stern is the end that is pushed harder
            side = k * ((1 + .40 * block * flat) * drift + way * (-.5 + 2.2 * b - .080 * flat) * turn * l);
            yaw = k * l * (way * (.5 + 2.4 * t) * drift + (.25 + .039 * flat - .56 * b) * turn * l);
        }

        // drag of a ship's side pushed square through the water: less than a float's flat side, because a ship's bottom is round. Published values lie between 0.3 and 0.9; this
        // one and the rudder's highest lift are set so that Essex turns as she really did, in 700 m at 30 knots. ESTIMATE
        public static double SideDrag = .3, RudderMost = 1.3;

        // the hull and the propellers ahead of a rudder straighten the water: of the sideways flow as the stern swings out, the rudder feels only this share. Ship handling
        // models use 0.3 to 0.6. ESTIMATE
        public static double Straight = .3;

        /// <summary>How much harder the water strikes a rudder that stands behind a propeller, against one in open water.</summary>
        public static double Wash(double thrust, double speed, double area, double density)
        {
            // the jet behind the disc is faster: speed squared + 2 x thrust / (density x area). It covers most of the blade: .7 of it, ESTIMATE
            double v = Math.Max(1, speed * speed); return thrust <= 0 || speed < 0 || area <= 0 ? 1 : 1 + .7 * Math.Min(8, 2 * thrust / (density * area) / v);
        }

        /// <summary>Thrust of propellers that pass this power on, kN. area: of all their discs together, m2. A propeller that pushes much water slowly loses less, and it still
        /// pulls when the ship stands still. speed: of the ship, along its way.</summary>
        public static double Thrust(double kilowatts, double speed, double area, double density)
        {
            if (kilowatts <= 0 || area <= 0 || density <= 0) return 0;
            // the water in the disc moves at speed + half of what the propeller adds: power = thrust x that. Solved by halving, because it always rises
            double power = kilowatts * Propeller, v = Math.Max(0, speed), low = 0, high = v + Math.Pow(4 * power / (density * area), 1 / 3.0) + 1;
            for (int i = 0; i < 40; i++) { double add = (low + high) / 2; if (density * area * (v + add / 2) * (v + add / 2) * add > power) high = add; else low = add; }
            return density * area * (v + low / 2) * low;
        }
    }
}
