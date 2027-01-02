// A designed destroyer without KSP: the same DestroyerBody that the part uses, on the simulated sea of ../../shippart/tests/SeaTests.cs.   d.exe sail|sink|hits "SHIP"
// sail: depth, steadiness, speed, turn against the window. sink: torpedoes one after the other, against the window's damage test. hits: bombs, saving, mending. Ends with exit code 1 if a check fails.
using System;
using System.Linq;
using KerbachEngineering.Design;
using KerbachEngineering.Ships;
using UnityEngine;

public static partial class SeaTests
{
    static DestroyerBody Dd(string name) { DestroyerDesign d = DestroyerDesign.Ships.Any(s => s.title == name) ? DestroyerDesign.Of(name) : DestroyerDesign.Parse(name); var p = new DestroyerShipPlan(d.ToString()); var b = (DestroyerBody)ShipAfloat.Of(p, p.Model()); b.Sea(Salt); return b; }
    static void Fish(ShipAfloat x, double at, float tnt) { x.Struck("Torpedo", x.Side(true, (float)at * x.Long / 2), tnt, 0, 0, 0, true); x.Torpedoed(tnt); }

    public static class Destroyers
    {
        public static int Main(string[] a)
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false); string name = a[1]; DestroyerBody b = Dd(name); Sea s;
            if (a[0] == "sail")
            {
                float gm = b.Steady(1.025f), draft = b.Floats(1.025f); s = Sail(b, 700, 30, null, 1, 35, 350); float kn = s.out_ / .5144f;
                Check(Mathf.Abs(gm - (float)b.r.gm) < .03f && Mathf.Abs(draft / (float)b.r.T - 1) < .015f, F("{0}: draft {1:0.00} m, metacentric height {2:0.00} m; the window {3:0.00} and {4:0.00}", name, draft, gm, b.r.T, b.r.gm));
                Check(Mathf.Abs(kn / (float)b.r.kn - 1) < .04f && Mathf.Abs(s.trim) < 3, F("{0}: {1:0.0} knots at full power, the window {2:0.0}; trim {3:0.00}; propellers at {4:0.00} of their usual work", name, kn, b.r.kn, s.trim, b.Tuned));
                Check(s.turned > 180 && Mathf.Abs(s.tactical / (float)b.r.turn - 1) < .25f && s.mostList < 25, F("{0}: turns about in {1:0} m, the window {2:0}; leans out at most {3:0.0}°, the window {4:0.0}; {5:0.00} ms a step", name, s.tactical, b.r.turn, s.mostList, b.r.lean, s.ms));
            }
            if (a[0] == "sink")
            {
                double[] places = { -.05, .45, -.5, .2, -.25, .7, -.75, .1 }; int held = 0; string how = "", with = ""; for (int n = 1; n <= 8; n++)
                {
                    b = Dd(name); int m = n; s = Sail(b, 450, 60, x => { for (int i = 0; i < m; i++) Fish(x, places[i], 300); }, 0, 0, 1e9f); if (s.gone || Mathf.Abs(s.list) > 50) { how = F("{0}: {1}{2} {3}", n, b.Broke ? "back broken, " : "", s.gone ? "gone after " + s.goneAt.ToString("0") + " s" : "on her side", s.track); break; } held = n; with = F("{0:0} t, list {1:0.0}°", s.water, s.list);
                }
                int says = DestroyerTrial.Survives(b.d, b.r); Check(held < 8 && Mathf.Abs(held - says) <= 1, F("{0}: stays up with {1} torpedoes to one side ({2}), {3} in the window. {4}", name, held, with, says, how));
                foreach (double at in new[] { .8, -.85 }) { b = Dd(name); s = Sail(b, 450, 60, x => Fish(x, at, 300), 0, 0, 1e9f); Check(!s.gone && Mathf.Abs(s.list) < 20, F("{0}: one {1}: {2:0} t, list {3:0.0}°, trim {4:0.0}°, {5} of {6} propellers left", name, at > 0 ? "at the bow" : "at the stern", s.water, s.list, s.trim, b.drive.Left, b.d.shafts)); }
            }
            if (a[0] == "hits")
            {
                BombHit h = b.Bombed(BombKind.HighExplosive, 0, 110, (float)(-.05 * b.Long / 2), false); float p = b.Power; Check(h.where == "machinery" && p == (b.d.units > 0 ? .5f : 0) && b.blaze.left > 0, F("{0}: a bomb amidships bursts in the {1}; {2:0} % of the power and {3:0} of {4:0} hit points left", name, h.where, p * 100, b.blaze.left, b.blaze.full));
                Fish(b, -.9, 300); Fish(b, 0, 600); Fish(b, 0, 600); Check(b.Broke && b.drive.Left == b.d.shafts - 1, name + ": 1,200 kg under her middle break her back; one propeller lost at the stern"); for (int i = 0; i < 100; i++) b.Flood(new Vector3(0, 0, -1), -b.Draft, 1, 1);
                string text = b.Write(); var home = System.Threading.Thread.CurrentThread.CurrentCulture; System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE"); DestroyerBody c = Dd(name); c.Read(text);  System.Threading.Thread.CurrentThread.CurrentCulture = home;
                Check(Mathf.Abs(c.flooding.Water - b.flooding.Water) < 1 && c.Holed == b.Holed && c.Broke && Mathf.Abs(c.Power - b.Power) < .01f && c.flooding.ship == b.flooding.ship && text.IndexOfAny("={}".ToCharArray()) < 0, F("{0}: saved in {1} letters and read back", name, text.Length)); foreach (string bad_ in new[] { null, "", "x~y", "~;;", "1:2|~a;b;c", "|~1" }) c.Read(bad_);
                DestroyerBody far = Dd(name); int seen = 0; for (float off = 0; off < 4; off += .01f) { var hole = far.Struck("Explosion", new Vector3(5, 25, -9), 31, off, 0, 0, false); if (hole.Opened > 0 && hole.Told.Contains("0.0")) seen++; if (off == 0 && hole.Opened == 0 && far.form.top > 9) seen = -99; } Check(seen == 0, name + ": a 250 lb bomb opens her when it touches, and never with a hole of 0.0 m");
                // as in ../../qa/ShipTests.cs, Burning: 3 % of her hit points left and all ablaze, at 30 times speed. KSP, 2027-01-01: with 900 left Fletcher did not burn out in 120 s
                DestroyerBody w = Dd(name); w.blaze.left = w.blaze.full * .03f; w.blaze.fire = 1; float t = 0; while (!w.blaze.BurntOut && t < 120) { w.Flood(new Vector3(0, 0, -1), -w.Draft, .02f, 30); t += .02f; } Check(t < 60 && w.Power == 0, F("{0}: with {1:0} of {2:0} hit points left she burns out after {3:0} s at 30 times speed, without engines", name, w.blaze.full * .03f, w.blaze.full, t));
                b.Mend(); Check(b.Power == 1 && !b.Broke && b.flooding.Water == 0 && b.blaze.left == b.blaze.full && b.drive.Left == b.d.shafts, name + ": mended"); b.Struck("Shot", b.Side(true, 0), 0, 0, 127, 150, true); Check(b.Holed > 0 && !b.Broke, name + ": a shell of 127 mm makes a hole");
            }
            return bad ? 1 : 0;
        }
    }
}
