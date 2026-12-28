"""Cockpits, one builder for all of them: a stretch of the real aircraft's fuselage, with a framed canopy of clear glass and a furnished cockpit under it.
Usage: python cockpits.py OUTDIR [id]   writes cockpit_<id>.mu, cockpit_iva_<id>.mu (the same cockpit seen from the seat), cockpit_<id>.cfg and ../Spaces/cockpit_iva_<id>.cfg. OUTDIR is GameData/KerbachEngineering/Parts.
Pictures come from cockpit_sheet.py: kerbach_cockpits<n>.png (skins, four a picture), kerbach_office.png (dials, leather, walls: shared by every cockpit) and kerbach_cockpit_glass.png.
New cockpit = one COCKPITS line under its id from PLACES (which fixes its place on the pictures), and a line in strategy_tags.py.
Measurements are metres: x = distance behind the front end, side = to the pilot's right, up = above the centre of the round front end.
KSP takes a part's -Z for the roof of an aircraft (the navball rolls by it), so the roof is Unity -Z here. The engines were built the other way up, and bend their cowling to the front end (plugin/shapes/CowlFit.cs).
Never move the ends of a finished cockpit: saved craft depend on them."""
from jetkit import *
from collections import namedtuple
from strategy_tags import tagged
SIZE_C, TILE, PER = 2048, 1016, 4                      # picture, one cockpit's square on it, cockpits a picture
NS, NT, NH = 16, 6, 11                                  # faces from belly to sill, from sill to crown, round half a hood
# body = (x, half width, height of the widest place, top, bottom, roundness below, roundness above: 2 = oval, more = boxier, less = peaked) per station.
#   The first is the real firewall's section, x = 0 and the front attach point at height 0 (an engine's flat end is centred there); the last is the rear section and the rear attach point sits at its middle.
# sill = (x, half width, up or None) edge of the opening, front to back; None = on the body's own skin. The windscreen's side panes and the hood stand on it.
# foot, brow = (x, half width, up) of the flat front pane's lower and upper edge; arch = the windscreen's rear hoop from sill to crown [(x, side, up)], its third point is where the side pane ends
# hood = hoops of the sliding part: (x at the sill, x at the top, half width at the sill, up there, greatest half width, up there, top, roundness); the first one, (x, how far behind, how far outside), follows the windscreen's hoop so that no gap opens between them; a short one, (x, how far outside), follows the spine's outline like the glazing behind it
# tail = (from x, to x) of fixed rear glazing that follows the body's outline, or None
# lines = panel joints on the skin: (points [(x, up)], rivets: 0 none, 1 one side, 2 both); rivets = rows of rivets alone; studs = fasteners (x, up); caps = (x, up) of filler caps
# bits = ('mirror',) on the windscreen, ('glassbrow',) glass instead of metal above the windscreen's panes, ('scoop', (x, half width, bottom) ...) a radiator housing under the belly, open in front, ('mast', x, height) on the spine, ('rail', x, x) under the hood
# cuts = measured sections in place of the ovals, or None: (x, 25 points (half width, up) from the belly over the lower corner, the 5th, to the crown). body then only gives the overall sizes. With it, a sill point may be (x, None, up): the skin's own width at that height.
# panes = a hood of flat panes instead of foot, brow, arch, hood and tail: (curves of (x, side, up) for one side or right across, frame widths as in pane(), glass or not, mirrored to the left or not). foot[0] and hood[-1][0] are still where the panel's hood starts and where the back armour stands; hood hoops are then (x, ((side, up), ...)).
# bits for these: ('bulge', reach) the rear halves of the bumps over the gun breeches, whose front halves are on the engine's cowl (BULGE)
# panel = x of the instrument panel; eye = (x, up) of the pilot's eyes; kg = empty weight, fuel = kg of fuel in the real tank of this stretch (0 = none), both my estimates unless noted
# real, window, crest and curve are for shapes that ovals don't fit, and may be left out:
# real = (x, 25 distances from side 0, up 0 to the skin, every 7.5 degrees from the crown to the belly) per station, measured off cross-sections; it replaces body's ovals (body still gives the ends' top and bottom)
# window = (x, up, up) lower and upper edge of glazing let into the skin on both sides of a metal spine, with (x, depth) of the hollow behind it: (edges, hollow, bays' x)
# crest = (x, half width, up) up the rounded upper end of the flat front pane from brow to its top; above it the brow is glass too
# curve = x of the bends of windscreen side panes that are not flat
# pit = open cockpit, no hood: hood is then ((x of the opening's rear edge, ()),), brow, arch and tail None, sill the rim right round to the rear edge, and panes only the windscreen's (or None). A dictionary, any entry may be left out:
#   roll = radius of the leather padding on the rim, start = x where it begins; arch = padded hoop behind the windscreen, (x, side, up) from its foot to the crown; sight = how far the gun sight stands (behind, above) its usual place;
#   rest = headrest fairing on the spine, (x, half width, top) from its face to its end; its leather pad sits on the face
# A hood hoop may also be measured: (((x, side, up), ...), ) from sill to crown.
Cockpit = namedtuple('Cockpit', 'title era country L body sill foot brow arch hood tail lines rivets studs caps bits panel eye kg fuel cost tags text wall real window crest curve cuts panes pit', defaults=(None,)*7)
COCKPITS = dict(
 # Spitfire: sections and panel lines measured off Jumpei Temma's drawings, checked against the Duet table (width .86, .83, .80; height 1.26, 1.10, 1.39). The Merlin's flat end sits .12 below its thrust line, and so does the zero here.
 spitfire=Cockpit('Supermarine Spitfire Mk IX Cockpit', 'ww2early', 'uk', 2.67,
  ((0, .430, -.13, .55, -.712, 3.2, 2.5), (.83, .430, -.14, .55, -.715, 3.3, 2.5),
   (1.41, .422, -.15, .55, -.710, 3.3, 2.5), (1.885, .408, -.05, .774, -.690, 3.0, 1.55), (2.31, .396, -.02, .762, -.632, 2.5, 1.55), (2.67, .380, .03, .748, -.580, 2.2, 1.6)),
  ((.83, .165, None), (1.10, .228, .476), (1.41, .300, .412), (1.885, .300, .400), (2.31, .285, None)),
  (.835, .165, None), (1.235, .105, .762), ((1.41, .300, .412), (1.355, .216, .575), (1.285, .112, .752), (1.272, .065, .783), (1.265, 0, .792)),
  ((1.41, 0, .006), (1.53, 1.455, .304, .407, .314, .47, .830, 1.65), (1.60, 1.57, .304, .406, .325, .52, .842, 2.0), (1.72, 1.71, .304, .404, .320, .51, .832, 1.95), (1.900, .012)),
  (1.886, 2.30),
  (([(.03, -.70), (.03, .65)], 2), ([(.92, .09), (.92, .56)], 1), ([(1.41, .095), (1.41, .42)], 2), ([(1.874, .095), (1.874, .42)], 2), ([(2.32, .09), (2.32, .78)], 2), ([(.835, .09), (.835, -.165)], 2), ([(2.33, .09), (2.33, -.20)], 2),
   ([(0, .09), (2.67, .09)], 1), ([(1.41, .108), (1.874, .108)], 0), ([(2.32, .615), (2.67, .615)], 1), ([(0, .30), (.03, .30)], 0),
   ([(0, -.275), (.16, -.24), (.45, -.205), (.80, -.170), (1.25, -.150), (1.80, -.143), (2.30, -.155), (2.67, -.19)], 0),                            # upper edge of the wing fillet
   ([(.16, -.24), (.16, -.70)], 2), ([(.89, -.165), (.89, -.70)], 2), ([(1.585, -.146), (1.585, -.70)], 2), ([(2.30, -.155), (2.30, -.66)], 2), ([(0, -.60), (2.67, -.52)], 1)),
  ([(1.16, .41), (1.16, .10)], [(1.195, .40), (1.195, .10)], [(1.56, .38), (1.56, .12)], [(1.58, .38), (1.58, .12)], [(1.71, .38), (1.71, .12)], [(1.73, .38), (1.73, .12)], [(1.93, .355), (2.31, .355)], [(1.93, .205), (2.31, .205)], [(2.33, .355), (2.66, .355)], [(2.33, .205), (2.66, .205)], [(2.33, .48), (2.66, .48)],
   [(.07, .03), (2.66, .03)], [(.24, .02), (.24, -.21)], [(.46, .02), (.46, -.19)], [(1.17, .02), (1.17, -.14)], [(1.55, .02), (1.55, -.13)], [(1.93, .02), (1.93, -.13)], [(.07, -.11), (.82, -.11)], [(1.20, -.115), (1.86, -.115)], [(1.93, -.09), (2.31, -.09)], [(2.50, .02), (2.50, -.16)], [(2.50, .30), (2.50, .60)]),
  tuple((.18+.225*i, .112) for i in range(4))+tuple((x, u-.022) for x, u in ((.10, -.255), (.26, -.226), (.40, -.211), (.54, -.197), (.68, -.182), (1.00, -.160), (1.14, -.154), (1.28, -.149), (1.42, -.147), (1.72, -.143), (1.88, -.143), (2.04, -.147), (2.20, -.151), (2.45, -.168), (2.58, -.180))),
  ((.36, .60),), (('mirror',), ('mast', 2.50, .60), ('rail', 1.42, 2.44)), 1.14, (1.665, .700), 290, 278, 260,
  'spitfire supermarine merlin fighter british raf cockpit canopy pilot command',
  "The pilot's office of the Spitfire Mk IX: flat armoured windscreen, blown sliding hood and the fixed glazing that runs into the spine. The fuel tank sits between the engine and the instrument panel, as on the real aircraft, and holds 85 gallons. Both ends are the Spitfire's own narrow, deep fuselage: attach a Merlin and press its Match button, and the cowl runs straight into it.",
  'green'),
 # Bf 109 G-6: sections G to K, 1 and 2, sill, panes and panel lines off Jumpei Temma's sheets, whose sizes are printed on them. Height 0 is the DB 605's thrust line at the firewall, .1165 below the fuselage's reference line. The rear end is frame 2.
 bf109g=Cockpit('Messerschmitt Bf 109 G Cockpit', 'ww2early', 'de', 2.011,
  ((0, .443, -.30, .667, -.516, 3, 2.2), (.55, .434, -.30, .687, -.517, 3, 2.2), (.821, .425, -.30, .876, -.517, 3, 2.2), (1.558, .403, -.10, .876, -.468, 3, 2.2), (2.011, .395, -.03, .865, -.425, 3, 2.2)),
  ((.55, .196, .611), (.808, .310, .486), (.835, .313, .4515), (1.10, .311, .4515), (1.545, .306, .4515), (1.556, None, .504), (1.66, None, .600), (1.76, None, .690), (1.85, None, .770), (1.91, None, .822), (1.955, None, .853)),
  (.56, .170, .640), (.645, .140, .835), ((.808, .310, .486), (.808, .1845, .8765), (.808, 0, .8765)),
  ((.8085, ((.313, .4515), (.1845, .8765), (0, .8765))), (1.18, ((.311, .4515), (.1845, .8765), (0, .8765))), (1.540, ((.306, .4515), (.1845, .8765), (0, .8765)))),
  (1.5415, 1.955),
  (([(.017, -.03), (.017, .665)], 1), ([(.459, .4515), (.459, .682)], 1), ([(.575, .4515), (.575, -.033)], 2), ([(.23, .436), (.459, .4515), (1.545, .4515), (1.575, .43), (2.011, .43)], 1),
   ([(0, -.062), (.575, -.033), (1.706, -.252), (1.815, -.266), (1.87, -.32), (1.90, -.394), (1.90, -.43)], 0), ([(.575, -.033), (.575, -.51)], 0), ([(1.695, -.25), (1.68, -.42)], 0),
   ([(.924, .198), (.984, .198), (.984, .286), (.924, .286), (.924, .198)], 0), ([(1.828, .693), (1.955, .733), (1.965, .690), (1.90, .640), (1.85, .642), (1.828, .693)], 0), ([(.206, .438), (.231, .438), (.231, .56), (.206, .56), (.206, .438)], 0)),
  ([(.51, .43), (.51, -.02)], [(.893, .425), (.893, .125)], [(.915, .425), (.915, .125)], [(.60, .123), (1.26, .123)], [(.765, .11), (.765, -.05)], [(1.38, .44), (1.164, -.12)], [(1.535, .43), (1.535, -.18)], [(1.755, .41), (1.755, -.24)], [(1.37, -.184), (2.0, -.160)], [(.50, .420), (1.52, .420)], [(1.58, .115), (1.99, .13)], [(1.995, .85), (1.995, -.41)], [(.24, .57), (.44, .58)], [(.24, -.07), (.24, -.40)], [(1.0, -.13), (1.0, -.46)], [(1.38, -.20), (1.38, -.44)], [(.60, -.06), (1.68, -.265)]),
  ((1.065, .053), (1.126, .053), (1.065, 0), (1.126, 0), (.954, .242)),
  (), (('bulge', .205), ('mast', 1.915, .52)), .755, (1.26, .745), 280, 296, 260,
  'bf109 bf 109 me109 messerschmitt gustav db605 fighter german luftwaffe cockpit canopy pilot command',
  "The pilot's office of the Bf 109 G-6: narrow and deep, under a heavy framed hood of flat panes that swings open to the side. The bumps in front of the windscreen cover the breeches of the two heavy machine guns. The fuel tank is under and behind the seat and holds 400 litres. Both ends are the 109's own narrow fuselage: attach a DB 605 and press its Match button, and the cowl runs straight into it.",
  'grey', None, None, None, None,
  ((0, ((0, -.516), (.111, -.513), (.222, -.504), (.334, -.494), (.445, -.484), (.436, -.417), (.436, -.349), (.433, -.281), (.431, -.213), (.428, -.145), (.425, -.077), (.42, -.009), (.411, .058), (.402, .126), (.389, .192), (.374, .259), (.356, .324), (.336, .39), (.311, .453), (.281, .514), (.244, .571), (.195, .617), (.134, .647), (.068, .662), (0, .667))),
   (.458, ((0, -.517), (.109, -.518), (.217, -.512), (.325, -.505), (.433, -.493), (.438, -.425), (.436, -.357), (.431, -.289), (.429, -.22), (.424, -.152), (.422, -.084), (.418, -.015), (.409, .052), (.4, .12), (.389, .187), (.374, .254), (.356, .32), (.335, .385), (.31, .449), (.269, .503), (.227, .557), (.188, .613), (.133, .652), (.068, .674), (0, .681))),
   (.55, ((0, -.517), (.109, -.518), (.216, -.512), (.324, -.504), (.431, -.492), (.436, -.421), (.433, -.351), (.428, -.28), (.427, -.209), (.422, -.138), (.419, -.067), (.414, .004), (.405, .074), (.394, .144), (.382, .213), (.365, .283), (.346, .351), (.324, .418), (.31, .449), (.269, .509), (.227, .563), (.188, .619), (.133, .658), (.068, .68), (0, .687))),
   (.821, ((0, -.517), (.107, -.518), (.213, -.512), (.319, -.501), (.425, -.489), (.428, -.41), (.424, -.331), (.42, -.252), (.419, -.173), (.414, -.094), (.41, -.015), (.403, .064), (.393, .142), (.377, .219), (.358, .296), (.337, .373), (.313, .448), (.289, .524), (.27, .6), (.246, .676), (.225, .752), (.205, .829), (.158, .876), (.079, .876), (0, .876))),
   (1.187, ((0, -.505), (.104, -.506), (.207, -.501), (.31, -.493), (.413, -.481), (.418, -.403), (.416, -.324), (.414, -.245), (.411, -.167), (.409, -.088), (.404, -.01), (.397, .068), (.386, .145), (.371, .223), (.353, .299), (.334, .375), (.311, .451), (.29, .526), (.268, .602), (.247, .677), (.226, .753), (.204, .829), (.157, .876), (.079, .876), (0, .876))),
   (1.558, ((0, -.468), (.098, -.465), (.195, -.461), (.293, -.453), (.39, -.445), (.399, -.369), (.4, -.292), (.404, -.216), (.402, -.139), (.403, -.062), (.398, .015), (.391, .091), (.378, .166), (.364, .242), (.348, .317), (.328, .391), (.308, .465), (.285, .538), (.264, .612), (.244, .687), (.222, .76), (.203, .835), (.154, .876), (.077, .876), (0, .876))),
   (2.011, ((0, -.425), (.088, -.421), (.175, -.414), (.262, -.401), (.345, -.377), (.379, -.316), (.386, -.245), (.389, -.174), (.393, -.103), (.395, -.032), (.394, .039), (.39, .11), (.38, .18), (.367, .25), (.35, .319), (.331, .387), (.309, .454), (.288, .522), (.267, .59), (.243, .657), (.223, .725), (.189, .787), (.137, .834), (.071, .859), (0, .865)))),
  # flat armoured front pane; metal roof behind it; side pane, from its front corner; hood: side and top, two panes each; fixed glazing back to the slanted frame
  ((((.480, .170, .640), (.507, .100, .672), (.520, 0, .688)), ((.645, .140, .835), (.645, .070, .835), (.645, 0, .835)), (.030, .028, .030, 0), True, 'across'),
   (((.645, .140, .835), (.645, 0, .835)), ((.672, .144, .858), (.672, 0, .858)), ((.715, .153, .872), (.715, 0, .872)), ((.808, .1845, .8765), (.808, 0, .8765)), (.01, .01, .01, 0), False, 'across'),
   (((.480, .170, .640), (.4801, .170, .6401)), ((.539, .195, .613), (.554, .1565, .728)), (0, 0, 0, 0), False, 'both'),
   (((.539, .195, .613), (.554, .1565, .728)), ((.600, .221, .585), (.645, .140, .835)), ((.690, .259, .543), (.690, .148, .865)), ((.808, .310, .486), (.808, .1845, .8765)), (.004, .024, .020, .040), True, 'both'),
   (((.8085, .313, .4515), (.8085, .1845, .8765)), ((1.176, .311, .4515), (1.176, .1845, .8765)), (.037, .008, .078, .046), True, 'both'), (((1.176, .311, .4515), (1.176, .1845, .8765)), ((1.540, .306, .4515), (1.540, .1845, .8765)), (.008, .037, .078, .046), True, 'both'),
   (((.8085, .1845, .8765), (.8085, 0, .8765)), ((1.176, .1845, .8765), (1.176, 0, .8765)), (.037, .008, .045, 0), True, 'across'), (((1.176, .1845, .8765), (1.176, 0, .8765)), ((1.540, .1845, .8765), (1.540, 0, .8765)), (.008, .037, .045, 0), True, 'across'),
   'rear')),
 # P-40E: sections off Jumpei Temma's P-40N sheet (same fuselage; the firewall's greatest width is the factory's .973), lengths, panel lines and canopy off his P-40E side and top views. The V-1710's flat end sits .20 below its propeller line, and so does the zero here.
 p40e=Cockpit('Curtiss P-40E Warhawk Cockpit', 'ww2early', 'us', 2.90,
  ((0, .487, .15, .688, -.720, 2.85, 2.1), (1.01, .466, .12, .688, -.700, 2.8, 2.1), (1.70, .446, .08, 1.007, -.660, 2.6, 1.6), (2.307, .424, .08, .993, -.615, 2.5, 1.6), (2.70, .409, .06, .975, -.560, 2.4, 1.6), (2.90, .398, .05, .957, -.516, 2.4, 1.6)),
  ((.35, .130, None), (.42, .212, None), (.52, .296, None), (.68, .369, .516), (1.00, .383, .514), (1.70, .365, .508)),
  (.35, .130, None), (.79, .128, .920), ((1.00, .383, .514), (1.00, .295, .690), (1.00, .205, .885), (1.00, .178, .934), (1.00, .107, .995), (1.00, .055, 1.016), (1.00, 0, 1.024)),
  ((1.00, 0, .006), (((1.383, 0.387, 0.52), (1.383, 0.356, 0.576), (1.383, 0.328, 0.635), (1.383, 0.3, 0.696), (1.383, 0.27, 0.757), (1.383, 0.243, 0.818), (1.383, 0.21, 0.891), (1.383, 0.183, 0.94), (1.383, 0.15, 0.974), (1.383, 0.112, 1.001), (1.383, 0.061, 1.022), (1.383, 0, 1.03)), ), (((1.711, 0.379, 0.52), (1.723, 0.349, 0.576), (1.736, 0.322, 0.635), (1.749, 0.294, 0.696), (1.763, 0.264, 0.757), (1.776, 0.238, 0.818), (1.792, 0.206, 0.891), (1.802, 0.18, 0.94), (1.81, 0.147, 0.974), (1.816, 0.11, 1.001), (1.82, 0.06, 1.022), (1.822, 0, 1.03)), )),
  None,
  (([(0, 0.485), (0.337, 0.485)], 1), ([(0.337, 0.485), (0.337, 0.687)], 1), ([(0, 0.378), (1.016, 0.378)], 1), ([(0, 0.103), (2.9, 0.103)], 1), ([(1.014, 0.378), (1.014, 0.51)], 1), ([(1.014, 0.41), (1.697, 0.41), (1.711, 0.508)], 0), ([(1.701, 0.447), (2.352, 0.431), (2.358, 0.465), (2.697, 0.465), (2.697, 0.585)], 1), ([(2.305, 0.431), (2.305, 0.042)], 1), ([(2.305, 0.284), (2.9, 0.28)], 1), ([(2.697, 0.921), (2.697, 0.971)], 0), ([(2.85, 0.898), (2.9, 0.89)], 1), ([(2.819, 0.599), (2.9, 0.599)], 1), ([(0, -0.066), (0.115, -0.037), (0.337, 0.002), (0.522, 0.024), (0.725, 0.04), (0.969, 0.054), (1.223, 0.061), (1.498, 0.061), (1.742, 0.056), (2.026, 0.05), (2.305, 0.042), (2.514, 0.032), (2.687, 0.022), (2.9, -0.011)], 0), ([(0.337, 0.002), (0.337, -0.472)], 2), ([(1.221, 0.061), (1.221, -0.452)], 2), ([(2.305, 0.042), (2.305, -0.401)], 2), ([(0.788, 0.459), (0.906, 0.459), (0.906, 0.41), (0.788, 0.41), (0.788, 0.459)], 0), ([(0.359, 0.605), (0.379, 0.612), (0.489, 0.555), (0.489, 0.502), (0.359, 0.502), (0.359, 0.605)], 0), ([(0, -.52), (2.9, -.40)], 1)),
  ([(0.026, 0.473), (0.026, 0.107)], [(0.146, 0.473), (0.146, 0.016)], [(0.17, 0.473), (0.17, 0.022)], [(0.329, 0.473), (0.329, 0.107)], [(0.756, 0.372), (0.756, 0.056)], [(1.213, 0.392), (1.213, 0.071)], [(1.644, 0.392), (1.571, 0.107)], [(1.669, 0.392), (1.595, 0.107)], [(1.9, 0.433), (1.9, 0.071)], [(2.687, 0.457), (2.687, 0.036)], [(0.026, 0.296), (2.291, 0.296)], [(0.026, 0.207), (0.318, 0.207)], [(0.026, 0.128), (2.291, 0.128)], [(2.331, 0.294), (2.911, 0.294)], [(2.331, 0.113), (2.911, 0.113)], [(2.718, 0.479), (2.911, 0.479)], [(1.05, 0.388), (1.61, 0.388)], [(1.843, 0.978), (2.677, 0.937)], [(0.024, -0.299), (0.318, -0.289)], [(0.379, -0.279), (1.193, -0.259)], [(1.254, -0.259), (2.27, -0.228)], [(2.331, -0.228), (2.901, -0.198)], [(0.756, 0.016), (0.756, -0.442)], [(1.762, 0.016), (1.762, -0.421)], [(2.687, -0.005), (2.687, -0.36)]),
  tuple((x, u-.022) for x, u in ((0.034, -0.057), (0.176, -0.027), (0.318, 0.002), (0.416, 0.012), (0.516, 0.024), (0.613, 0.032), (0.711, 0.04), (0.808, 0.046), (0.908, 0.052), (1.006, 0.056), (1.103, 0.058), (1.203, 0.061), (1.303, 0.061), (1.406, 0.061), (1.51, 0.061), (1.612, 0.058), (1.713, 0.058), (1.817, 0.056), (1.921, 0.054), (2.022, 0.05), (2.124, 0.048), (2.224, 0.044), (2.325, 0.042), (2.425, 0.036), (2.525, 0.032), (2.622, 0.026), (2.738, 0.016), (2.856, -0.003))),
  (), (('grip',), ('post', .314, .185), ('bar', ((1.00, .205, .889), (1.383, .204, .889), (1.78, .199, .889))), ('bar', ((1.01, 0, 1.030), (1.383, 0, 1.030), (1.815, 0, 1.029))), ('bar', ((1.383, 0.387, 0.52), (1.383, 0.356, 0.576), (1.383, 0.328, 0.635), (1.383, 0.3, 0.696), (1.383, 0.27, 0.757), (1.383, 0.243, 0.818), (1.383, 0.21, 0.891), (1.383, 0.183, 0.94), (1.383, 0.15, 0.974), (1.383, 0.112, 1.001), (1.383, 0.061, 1.022), (1.383, 0, 1.03)))), .84, (1.41, .800), 310, 170, 260,
  'p-40 p40 warhawk kittyhawk curtiss allison fighter american usaaf flying tigers cockpit canopy pilot command',
  "The pilot's office of the P-40E: a wide, framed sliding hood, a flat windscreen, and windows let into the spine, so that the pilot can look back over both shoulders. The 62 gallon tank behind the seat comes with it. Both ends are the real fuselage: attach a V-1710, press its Match button, and the cowl with its big chin runs straight into it.",
  'zinc',
  ((0, (.688, .682, .677, .667, .651, .631, .607, .584, .558, .530, .508, .493, .487, .489, .496, .512, .536, .566, .603, .644, .683, .712, .724, .723, .720)),
   (1.01, (.688, .680, .672, .658, .639, .619, .591, .562, .529, .505, .486, .471, .466, .469, .478, .493, .516, .546, .582, .622, .660, .689, .703, .703, .700)),
   (1.7, (1.007, .980, .860, .751, .679, .622, .584, .539, .501, .478, .452, .447, .446, .448, .456, .470, .490, .520, .552, .589, .622, .647, .660, .662, .660)),
   (2.307, (.993, .958, .838, .729, .657, .600, .556, .517, .481, .456, .434, .428, .423, .425, .432, .444, .462, .485, .513, .543, .573, .597, .612, .616, .615)),
   (2.7, (.975, .935, .824, .715, .643, .586, .538, .503, .468, .442, .422, .413, .408, .410, .416, .426, .441, .461, .483, .506, .529, .547, .557, .561, .560)),
   (3.157, (.935, .903, .799, .696, .616, .556, .504, .469, .440, .416, .398, .389, .385, .385, .389, .396, .405, .416, .428, .440, .450, .457, .461, .461, .460))),
  (((1.70, .508, .968), (1.742, .508, .964), (2.05, .522, .950), (2.47, .552, .921), (2.697, .592, .896), (2.76, .615, .878), (2.80, .645, .852), (2.83, .680, .820), (2.857, .735, .765)), ((1.70, .135), (2.307, .080), (2.70, .038), (2.857, .004)), (1.70, 2.05, 2.47, 2.857)),
  ((.85, .117, .955), (.895, .085, .981), (.925, .045, .996), (.935, 0, 1.000)), (.36, .42, .47, .52, .60, .68, .84)),
 # Yak-9: V. Kondratyev's drawings (sections and side view 1:50, cockpit 1:20), checked against the Duet table (width .85, .82, .78). Height 0 is the VK-105's flat end, .125 below the propeller line; x = 0 is 2.50 m behind the spinner's tip.
 yak9=Cockpit('Yakovlev Yak-9 Cockpit', 'ww2early', 'ussr', 2.71,
  ((0, .443, .102, .590, -.599, 2.75, 2.74), (.30, .446, .070, .596, -.604, 3.0, 2.7), (.735, .436, .055, .602, -.596, 3.3, 2.5), (1.335, .418, .050, .824, -.582, 3.7, 1.9), (1.60, .406, .040, .806, -.562, 4.0, 1.85),
   (1.80, .398, .020, .732, -.546, 4.0, 1.95), (1.92, .395, .005, .684, -.536, 4.0, 2.2), (2.00, .392, 0, .667, -.529, 4.0, 2.4), (2.10, .389, -.004, .664, -.520, 4.0, 2.42), (2.71, .372, -.030, .645, -.462, 4.0, 2.5)),
  ((.30, .150, None), (.735, .377, .500), (1.335, .348, .510), (1.60, .336, .515), (1.70, .318, .519), (1.80, .280, .533), (1.87, .240, None), (1.92, .200, None), (1.96, .152, None), (1.985, .100, None), (2.00, .045, None)),
  (.305, .150, None), (.490, .110, .775), ((.735, .377, .500), (.735, .320, .645), (.735, .270, .735), (.735, .200, .797), (.735, .115, .826), (.735, 0, .833)),
  ((.735, 0, .006), (.79, .79, .378, .501, .378, .501, .838, 1.95), (1.04, 1.04, .366, .505, .366, .505, .838, 1.95), (1.285, 1.285, .354, .509, .354, .509, .834, 1.93), (1.345, .012)),
  (1.336, 2.00),
  (([(0.000, 0.309), (1.350, 0.309)], 2),
   ([(0.105, 0.309), (0.105, -0.040)], 2),
   ([(0.355, 0.545), (0.355, 0.309)], 1),
   ([(1.350, 0.309), (1.350, -0.125)], 2),
   ([(0.000, -0.065), (0.105, -0.040), (0.220, 0.020), (0.350, 0.045), (0.500, 0.049), (0.750, 0.033), (1.000, -0.005), (1.200, -0.060), (1.350, -0.123), (1.550, -0.220), (1.750, -0.335), (1.900, -0.430), (2.000, -0.470), (2.120, -0.481)], 0),
   ([(1.430, -0.171), (1.700, -0.225), (2.000, -0.290), (2.300, -0.365), (2.430, -0.410), (2.475, -0.440), (2.485, -0.480)], 1),
   ([(2.090, 0.685), (2.090, 0.530), (2.710, 0.530)], 0),
   ([(2.130, 0.685), (2.130, 0.570), (2.660, 0.570), (2.660, 0.685)], 1),
   ([(2.710, 0.311), (1.500, 0.309), (1.465, 0.301), (1.439, 0.278), (1.430, 0.248), (1.439, 0.218), (1.465, 0.195), (1.500, 0.187), (2.710, 0.213)], 0),
   ([(2.710, 0.191), (1.500, 0.165), (1.465, 0.157), (1.439, 0.137), (1.430, 0.109), (1.439, 0.081), (1.465, 0.061), (1.500, 0.053), (2.710, 0.097)], 0),
   ([(2.710, 0.080), (1.500, 0.035), (1.465, 0.028), (1.439, 0.010), (1.430, -0.015), (1.439, -0.040), (1.465, -0.058), (1.500, -0.065), (2.710, -0.015)], 0),
   ([(2.500, -0.048), (1.500, -0.085), (1.465, -0.092), (1.439, -0.110), (1.430, -0.136), (1.439, -0.161), (1.465, -0.180), (1.500, -0.187), (2.500, -0.146)], 0)),
  ([(0.020, 0.283), (1.330, 0.283)], [(0.130, 0.255), (0.130, -0.005)], [(0.550, 0.255), (0.550, 0.075)], [(0.950, 0.255), (0.950, 0.025)], [(1.400, 0.465), (1.400, -0.115)], [(2.080, 0.505), (2.080, 0.335)], [(2.680, 0.505), (2.680, 0.335)]),
  ((0.14, 0.335), (0.32, 0.335), (0.32, 0.515), (0.135, 0.195), (0.135, 0.055), (1.32, 0.175), (1.32, -0.015), (1.57, -0.22), (1.72, -0.251), (1.86, -0.283), (2.01, -0.315), (2.15, -0.35), (2.29, -0.385), (2.42, -0.43)), (), (('glassbrow',), ('mast', 2.045, .62), ('rail', .75, 1.78),
   ('scoop', (.475, .350, -.785), (.478, .358, -.803), (.50, .366, -.820), (.62, .380, -.833), (.90, .385, -.838), (1.15, .380, -.832), (1.50, .372, -.800), (1.745, .366, -.768))), .52, (1.19, .712), 280, 0, 255,
  'yak yak-9 yakovlev klimov vk-105 fighter soviet russian vvs cockpit canopy pilot command',
  "The pilot's office of the Yak-9: a framed windscreen, a sliding hood and a long glazed tail that lets the pilot see behind. The radiator hangs under the floor, the fuel sits in the wings, so this part carries none. Both ends are the Yak's own deep, narrow fuselage: attach a VK-105 and press its Match button, and the cowl runs straight into it.",
  'grey'),
 # Fiat CR.42: side, top and front view off the three-view on airwar.ru (span 9.70 m, 122 points a metre, so good to about 1 cm), firewall 1.90 behind the spinner's tip from the manual's station figures in the Duet table. No measured sections exist in the open: widths and heights are the drawing's, the
 # roundness between them comes from the formers of T. Akery's CR.42 model plan (outerzone.co.uk 16588). Height 0 is the A.74's propeller line. The rear end lies where the headrest runs out.
 cr42=Cockpit('Fiat CR.42 Falco Cockpit', 'interwar', 'it', 3.05,
  ((0, .596, 0, .660, -.700, 2.0, 2.05), (1.25, .544, 0, .764, -.643, 2.7, 2.5), (2.165, .491, 0, .745, -.532, 2.7, 2.5), (3.05, .427, 0, .679, -.440, 2.7, 2.5)),
  ((1.278, .110, None), (1.35, .150, None), (1.45, .205, None), (1.55, .250, None), (1.625, .273, None), (1.645, .212, .735), (1.70, .222, .712), (1.78, .232, .688), (1.87, .235, .678), (2.00, .225, .688), (2.10, .190, .716), (2.165, .150, None)),
  (1.28, .110, None), None, None, ((2.165, ()),), None,
  (([(0, .597), (1.244, .609), (1.631, .632)], 1), ([(2.177, .660), (2.593, .672)], 1), ([(1.238, .764), (1.238, .609)], 2), ([(1.252, .609), (1.252, .396)], 2), ([(0, .419), (1.252, .396), (2.249, .385), (3.05, .382)], 1), ([(2.249, .660), (2.249, -.528)], 1),
   ([(.167, .425), (.167, -.135), (.928, -.135), (.928, .425)], 0), ([(.549, .425), (.549, -.135)], 0), ([(.98, -.365), (.98, -.144), (1.416, -.144), (1.416, -.590)], 0), ([(1.416, -.365), (2.249, -.327)], 1), ([(.807, -.451), (.807, -.605)], 1),
   ([(2.177, .744), (2.177, .660)], 0), ([(1.887, .152), (1.959, .152), (1.97, .089), (1.875, .089), (1.887, .152)], 0), ([(2.131, -.293), (2.203, -.293), (2.214, -.365), (2.12, -.365), (2.131, -.293)], 0))
   +tuple(([(2.266, a), (3.05, b)], 0) for a, b in ((.324, .332), (.224, .242), (.089, .112), (-.063, -.024), (-.207, -.165), (-.316, -.266), (-.422, -.359))),              # the ribs under the fabric of the rear fuselage
  ([(.02, .57), (.02, -.56)], [(.60, .57), (.60, .45)], [(1.05, .37), (1.05, -.12)], [(1.45, .36), (1.45, -.33)], [(1.85, .36), (1.85, -.31)], [(1.02, -.17), (1.38, -.17)]),
  tuple((x, u) for x in (.187, .535, .563, .908) for u in (.385, .258, .072, -.100)), (), (), 1.355, (1.90, .880), 300, 240, 250,
  'cr42 cr.42 fiat falco falcon a74 biplane fighter italian italy regia aeronautica open cockpit windscreen pilot command',
  "The pilot's office of the CR.42 Falco, last of the great biplane fighters: no hood, just a good windscreen, a leather-padded rim and the wind. The fairing behind the headrest runs out into the spine. The fuel tank between the engine and the instrument panel comes with it. Both ends are the Falco's own fuselage: attach a Fiat A.74 and press its Match button, and the cowl runs straight into it.",
  'green', None, None, None, None,
  ((0, ((0, -.700), (.100, -.696), (.140, -.598), (.273, -.547), (.406, -.450), (.482, -.361), (.540, -.260), (.581, -.138), (.596, 0), (.592, .074), (.582, .144), (.564, .212), (.540, .277), (.509, .339), (.473, .396), (.430, .448), (.382, .494), (.330, .535), (.322, .563), (.297, .589), (.258, .613), (.206, .633), (.143, .648), (.073, .657), (0, .660))),
   (0.3, ((0, -.692), (.100, -.688), (.140, -.604), (.275, -.558), (.411, -.462), (.481, -.378), (.534, -.279), (.571, -.156), (.585, 0), (.581, .089), (.571, .169), (.555, .244), (.531, .314), (.502, .380), (.467, .440), (.426, .494), (.380, .543), (.330, .585), (.321, .609), (.297, .632), (.258, .653), (.205, .670), (.143, .683), (.073, .691), (0, .694))),
   (0.6, ((0, -.685), (.100, -.681), (.140, -.609), (.276, -.568), (.413, -.474), (.478, -.393), (.527, -.296), (.560, -.173), (.573, 0), (.570, .099), (.560, .182), (.545, .258), (.523, .329), (.495, .394), (.461, .453), (.422, .506), (.378, .553), (.329, .593), (.321, .623), (.296, .651), (.257, .677), (.205, .698), (.143, .714), (.073, .724), (0, .727))),
   (0.9, ((0, -.674), (.100, -.670), (.140, -.611), (.276, -.574), (.412, -.482), (.473, -.405), (.518, -.311), (.548, -.188), (.560, 0), (.557, .109), (.548, .195), (.533, .272), (.513, .343), (.486, .407), (.455, .465), (.418, .517), (.376, .563), (.329, .602), (.320, .633), (.296, .663), (.257, .690), (.205, .713), (.143, .730), (.073, .740), (0, .744))),
   (1.25, ((0, -.643), (.100, -.639), (.140, -.596), (.275, -.565), (.410, -.478), (.465, -.406), (.506, -.318), (.534, -.199), (.544, 0), (.542, .121), (.534, .210), (.520, .288), (.501, .359), (.476, .422), (.447, .479), (.412, .530), (.373, .574), (.328, .612), (.320, .646), (.296, .678), (.256, .707), (.205, .731), (.142, .749), (.073, .761), (0, .764))),
   (1.63, ((0, -.599), (.100, -.595), (.140, -.572), (.267, -.542), (.393, -.459), (.447, -.390), (.486, -.306), (.512, -.192), (.522, 0), (.520, .127), (.511, .219), (.496, .301), (.476, .373), (.451, .439), (.420, .497), (.383, .549), (.342, .593), (.295, .630), (.288, .661), (.266, .691), (.231, .717), (.184, .739), (.128, .756), (.066, .766), (0, .770))),
   (1.87, ((0, -.567), (.100, -.563), (.140, -.553), (.261, -.523), (.383, -.444), (.434, -.377), (.472, -.296), (.498, -.185), (.508, 0), (.505, .132), (.496, .229), (.480, .313), (.458, .388), (.431, .455), (.397, .515), (.358, .566), (.313, .610), (.262, .645), (.255, .665), (.236, .684), (.205, .701), (.163, .715), (.114, .726), (.058, .733), (0, .735))),
   (2.165, ((0, -.532), (.100, -.528), (.140, -.524), (.255, -.495), (.370, -.421), (.419, -.358), (.456, -.280), (.481, -.176), (.491, 0), (.487, .138), (.477, .239), (.460, .326), (.437, .404), (.407, .473), (.371, .533), (.329, .585), (.281, .627), (.226, .660), (.220, .679), (.204, .697), (.177, .713), (.141, .726), (.098, .737), (.050, .743), (0, .745))),
   (2.61, ((0, -.485), (.100, -.482), (.140, -.478), (.243, -.451), (.346, -.385), (.393, -.327), (.427, -.256), (.451, -.161), (.459, 0), (.455, .153), (.442, .263), (.421, .358), (.391, .441), (.353, .512), (.307, .571), (.253, .618), (.191, .653), (.120, .675), (.117, .679), (.108, .682), (.094, .686), (.075, .688), (.052, .690), (.027, .692), (0, .692))),
   (3.05, ((0, -.440), (.100, -.437), (.140, -.432), (.231, -.407), (.322, -.349), (.365, -.297), (.397, -.232), (.419, -.146), (.427, 0), (.423, .163), (.408, .280), (.384, .380), (.351, .466), (.308, .538), (.257, .595), (.197, .638), (.127, .666), (.040, .678), (.039, .678), (.036, .678), (.031, .679), (.025, .679), (.017, .679), (.009, .679), (0, .679)))),
  # flat front pane, window above it, side pane from the front pane's edge to the padded arch
  ((((1.280, .110, .753), (1.278, .055, .762), (1.278, 0, .764)), ((1.416, .085, .905), (1.416, .045, .916), (1.416, 0, .919)), (.024, .016, .016, 0), True, 'across'),
   (((1.416, .085, .905), (1.416, .045, .916), (1.416, 0, .919)), ((1.590, .100, .962), (1.589, .052, .975), (1.588, 0, .979)), (.012, .045, .020, 0), True, 'across'),
   (((1.280, .110, .753), (1.2801, .1099, .7531)), ((1.35, .150, .745), (1.35, .0973, .833)), ((1.45, .205, .727), (1.442, .160, .835), (1.416, .085, .905)), ((1.55, .250, .701), (1.535, .195, .840), (1.505, .0925, .934)), ((1.625, .273, .667), (1.610, .225, .830), (1.590, .100, .962)), (.004, .040, .026, .014), True, 'both')),
  dict(roll=.017, start=1.64, arch=((1.632, .256, .672), (1.622, .248, .760), (1.614, .218, .840), (1.606, .165, .905), (1.599, .095, .950), (1.595, 0, .966)), sight=(.10, -.075), rest=((2.165, .100, .893), (2.30, .104, .872), (2.45, .100, .843), (2.62, .086, .802), (2.80, .060, .750), (2.95, .032, .705), (3.04, .008, .682)))))
PARTS = list(COCKPITS)
# Places on the pictures, four a picture, fixed for all planned cockpits: never reorder. Aircraft made at the same time stand on different pictures, so their threads don't overwrite each other's paint.
PLACES = 'spitfire f4f camel p80  bf109g la5fn dr1 me262  p40e a6m2 spad13 ki43  yak9 cr42 nieuport17 d520  meteor kikka tu95'.split()

# ---- pictures
def tile(id): i = PLACES.index(id); return i//PER+1, 4+(i % 2)*(TILE+8), 4+(i % PER)//2*(TILE+8)
def rects(id):
    """Where the pieces of one cockpit lie on its picture: half the skin (belly to crown, true to scale), the two ends and plain paint for the frames."""
    k = COCKPITS[id]; n, x, y = tile(id); s = scale(k)
    return n, dict(skin=(x+8, y+8, round(girth(k)*s), round(k.L*s)), end=(x+744, y+8, 264, 264), back=(x+744, y+290, 264, 264), plain=(x+744, y+572, 120, 120), metal=(x+880, y+572, 120, 120), dark=(x+744, y+710, 120, 120), scoop=(x+744, y+842, 264, 100), grille=(x+744, y+954, 264, 54))
def scale(k): return min(720/girth(k), 1000/k.L)        # picture points per metre
def uv(id, name, u, v): n, r = rects(id); x, y, w, h = r[name]; return (x+u*w)/SIZE_C, 1-(y+v*h)/SIZE_C
SIZE_O = 2048                                           # the shared office picture: 16 dials, then plain materials
DIALS = 'airspeed horizon climb altimeter compass turn rpm boost oilpress temp fuel clock oxygen volts switches card'.split()
SWATCH_O = 'crackle dark leather steel black red yellow belt green zinc grey blue wood canvas brass white'.split()
def office(name, u, v):
    if name in DIALS: i = DIALS.index(name); x, y, w = 8+i % 8*255, 8+i//8*255, 239
    else: i = SWATCH_O.index(name); x, y, w = 8+i % 8*255, 526+i//8*255, 239
    return (x+u*w)/SIZE_O, 1-(y+v*w)/SIZE_O

# ---- shapes
def lerp(table, x):
    for a, b in zip(table, table[1:]):
        if x <= b[0]+1e-9: t = max(0, (x-a[0])/(b[0]-a[0])); return tuple(p+(q-p)*t for p, q in zip(a[1:], b[1:]))
    return table[-1][1:]
def height(st, side):
    hw, zc, t, b, lo, hi = st; return zc+(t-zc)*(1-(min(abs(side), hw*.999)/hw)**hi)**(1/hi)
def cut_at(k, x):
    """The measured section at x: 25 points from the belly to the crown."""
    for a, b in zip(k.cuts, k.cuts[1:]):
        if x <= b[0]+1e-9: t = max(0, (x-a[0])/(b[0]-a[0])); return [(p[0]+(q[0]-p[0])*t, p[1]+(q[1]-p[1])*t) for p, q in zip(a[1], b[1])]
    return list(k.cuts[-1][1])
def on_cut(p, i): j = min(len(p)-2, int(i)); return tuple(a+(b-a)*(i-j) for a, b in zip(p[j], p[j+1]))
def find(p, v, n):
    """Where the upper part of a measured section reaches a height (n = 1) or, from the crown down, a half width (n = 0), as a place in its list."""
    r = range(4, len(p)-1) if n else range(len(p)-2, 3, -1)
    for j in r:
        a, b = p[j][n], p[j+1][n]
        if min(a, b)-1e-9 <= v <= max(a, b)+1e-9: return j+(v-a)/(b-a) if abs(b-a) > 1e-9 else j
    return len(p)-1
def radii(k, x): return lerp([(a, *r) for a, r in k.real], x)
def skin_r(R, a): f = (90-math.degrees(a))/7.5; i = min(23, max(0, int(f))); return R[i]+(R[i+1]-R[i])*(f-i)      # distance to the skin at an angle above the horizontal
def upat(k, x, side):
    """Height of the upper skin at a distance from the middle."""
    if k.cuts: p = cut_at(k, x); return on_cut(p, find(p, abs(side), 0))[1]
    if not k.real: return height(lerp(k.body, x), side)
    R = radii(k, x); lo, hi = 0, math.pi/2                 # the angle at which the skin is that far out
    for _ in range(30): m = (lo+hi)/2; lo, hi = (m, hi) if skin_r(R, m)*math.cos(m) > side else (lo, m)
    return skin_r(R, hi)*math.sin(hi)
def sideat(k, x, up):
    """(side, up) of the skin at a height, for measured sections."""
    R = radii(k, x); lo, hi = 0, math.pi/2
    for _ in range(30): m = (lo+hi)/2; lo, hi = (m, hi) if skin_r(R, m)*math.sin(m) < up else (lo, m)
    return skin_r(R, hi)*math.cos(hi), up
def pane_at(k, x): e = k.window[0]; return lerp(e, min(e[-1][0], max(e[0][0], x)))      # the window's lower and upper edge
def glazed(k, x): return bool(k.window) and k.window[0][0][0] < x < k.window[0][-1][0]
def edge(k, x):
    """(half width, up) of the opening's edge; before and behind the opening the point of the skin that carries on from it."""
    s = k.sill; pts = [(a, on_cut(cut_at(k, a), find(cut_at(k, a), z, 1))[0] if y is None else y, upat(k, a, y) if z is None else z) for a, y, z in s]
    if k.window and x >= s[-1][0]-1e-9: return sideat(k, x, pane_at(k, x)[0])
    if x <= s[0][0]+1e-9 or x >= s[-1][0]-1e-9: y = pts[0 if x <= s[0][0]+1e-9 else -1][1]; return y, upat(k, x, y)
    if not k.real and any(p[2] is None and q[2] is None and p[0] <= x <= q[0] for p, q in zip(s, s[1:])): y = lerp(pts, x)[0]; return y, upat(k, x, y)      # between two points on the skin it stays on the skin
    return lerp(pts, x)
def opened(k, x): return k.sill[0][0]+1e-6 < x < k.sill[-1][0]-1e-6
def outline(k, x, grow=0.):
    """The section at x as (side, up): from the belly over the right side to the sill, then on to the crown (as if there were no opening). grow moves it outwards."""
    if k.cuts:                                                                             # the lower corner stays a corner; above it the points are spread evenly up to the sill
        p = cut_at(k, x); e = edge(k, x); u = find(p, e[1], 1); q = [on_cut(p, i if i <= 4 else 4+(u-4)*(i-4)/(NS-4)) for i in range(NS)]+[e]+[on_cut(p, u+(len(p)-1-u)*i/NT) for i in range(1, NT+1)]; o = []
        for i, (y, z) in enumerate(q):
            (a, b), (c, d) = q[max(0, i-1)], q[min(len(q)-1, i+1)]; r = max(1e-9, math.hypot(c-a, d-b)); o.append((max(0, y+(d-b)/r*grow) if 0 < i < len(q)-1 else 0, z-(c-a)/r*grow))
        return o
    if k.real: return measured(k, x, grow)
    hw, zc, t, b, lo, hi = lerp(k.body, x); sy, sz = edge(k, x); up = (sz-zc)/(1-(sy/hw)**hi)**(1/hi) if opened(k, x) else t-zc; out = []
    end = math.atan2(sz-zc, sy)
    for i in range(NS+NT+1):
        a = -math.pi/2+(end+math.pi/2)*i/NS if i <= NS else end+(math.pi/2-end)*(i-NS)/NT; c, s = math.cos(a), math.sin(a); h, n, w = (up+grow, hi, hw+grow) if s >= 0 else (zc-b+grow, lo, hw+grow)
        r = ((abs(c)/w)**n+(abs(s)/h)**n)**(-1/n); out.append((max(0, r*c) if i < NS+NT else 0, zc+r*s))
    return out
def measured(k, x, grow):
    R = radii(k, x); sy, sz = edge(k, x); end = math.atan2(sz, sy); f = math.hypot(sy, sz)/skin_r(R, end); A = [-math.pi/2+(end+math.pi/2)*i/NS for i in range(NS+1)]
    if k.window and x >= k.sill[-1][0]-1e-9: y, z = sideat(k, x, pane_at(k, x)[1]); hi = math.atan2(z, y); A += [end+(hi-end)*i/(NT-2) for i in range(1, NT-1)]+[(hi+math.pi/2)/2, math.pi/2]
    else: A += [end+(math.pi/2-end)*i/NT for i in range(1, NT+1)]
    out = []
    for i, a in enumerate(A): r = skin_r(R, a)*(1+(f-1)*max(0, min(1, (a+.3)/(end+.3))))+grow; out.append((r*math.cos(a) if i < NS+NT else 0, r*math.sin(a)))
    return out
def lengths(p):
    d = [0]
    for a, b in zip(p, p[1:]): d.append(d[-1]+math.dist(a, b))
    return d
def girth(k): return max(lengths(outline(k, s[0]))[-1] for s in k.body)
def place(k, x, up):
    """Where a point of the skin lies round the section, in metres from the belly; used by the painter."""
    p = outline(k, x); d = lengths(p)
    for (y0, z0), (y1, z1), a, b in zip(p, p[1:], d, d[1:]):
        if z0 <= up <= z1: return a+(b-a)*(up-z0)/max(1e-9, z1-z0)
    return 0 if up < 0 else d[-1]
def stations(k):
    xs = {s[0] for s in k.body}|{s[0] for s in k.cuts or ()}|{s[0] for s in (k.window[0] if k.window else ())}|{s[0] for s in k.sill}|{.06, .21, .40, .58, .74}; o = [x for x in k.sill if 1]; xs |= {(a[0]+b[0])/2 for a, b in zip(o, o[1:])}
    xs = sorted(xs); return [x for i, x in enumerate(xs) if i == 0 or x-xs[i-1] > .012 or x in {s[0] for s in k.sill}|{s[0] for s in (k.window[0] if k.window else ())}|{k.L}]
def resample(p, ts):
    """Points of a polyline of vectors at fractions ts of its length."""
    d = [0]
    for a, b in zip(p, p[1:]): d.append(d[-1]+(a-b).length)
    out = []
    for t in ts:
        t *= d[-1]; i = min((j for j in range(len(p)-1) if d[j+1] >= t-1e-9), default=len(p)-2); out.append(p[i].lerp(p[i+1], min(1, max(0, (t-d[i])/max(1e-9, d[i+1]-d[i])))))
    return out

class B(Mesh):
    def __init__(s, L): super().__init__(L)
    def at(s, x, side, up): return V((side, -up, s.L/2-x))
    def face(s, pts, uvs, out):
        n = V((0, 0, 0))
        for p, q in zip(pts, pts[1:]+pts[:1]): n += p.cross(q)
        if n.length < 1e-9: return
        s.quad(pts if n.dot(out) > 0 else pts[::-1], uvs if n.dot(out) > 0 else uvs[::-1])
    def sheet(s, sw, pts, out, flip=False):
        """Flat face of (x, side, up) with a whole swatch on it; out is (x, side, up) too."""
        q = [s.at(*p) for p in pts]; o = V((out[1], -out[2], -out[0])); e = (q[1]-q[0]).normalized(); f = o.cross(e).normalized(); a, b = [(p-q[0]).dot(e) for p in q], [(p-q[0]).dot(f) for p in q]; w = max(max(a)-min(a), max(b)-min(b), .22)
        s.face(q, [sw(.04+.92*(u-min(a))/w, .04+.92*(v-min(b))/w) for u, v in zip(a, b)], o)
    def block(s, sw, x0, x1, y0, y1, z0, z1, lean=0, skip=''):
        """Box; lean moves its top backwards. skip: f k (front, back) l r t b."""
        P = lambda x, y, z: (x+(lean if z == z1 else 0), y, z)
        for n, c, o in (('f', ((x0, y0, z0), (x0, y1, z0), (x0, y1, z1), (x0, y0, z1)), (-1, 0, 0)), ('k', ((x1, y0, z0), (x1, y1, z0), (x1, y1, z1), (x1, y0, z1)), (1, 0, 0)), ('l', ((x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1)), (0, -1, 0)),
                        ('r', ((x0, y1, z0), (x1, y1, z0), (x1, y1, z1), (x0, y1, z1)), (0, 1, 0)), ('t', ((x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1)), (0, 0, 1)), ('b', ((x0, y0, z0), (x1, y0, z0), (x1, y1, z0), (x0, y1, z0)), (0, 0, -1))):
            if n not in skip: s.sheet(sw, [P(*p) for p in c], o)
    def tube(s, sw, pts, r, n=6, loop=False):
        """Round bar through (x, side, up) points."""
        P = [s.at(*p) for p in pts]; m = len(P); R_ = []; nrm = None
        for i, p in enumerate(P):
            t = (P[(i+1) % m if loop else min(i+1, m-1)]-P[(i-1) % m if loop else max(i-1, 0)]).normalized(); nrm = (t.orthogonal() if nrm is None else nrm-t*nrm.dot(t)).normalized(); b = t.cross(nrm); R_.append([p+(nrm*math.cos(a)+b*math.sin(a))*r for a in (2*math.pi*j/n for j in range(n))])
        for i in range(m if loop else m-1):
            for j in range(n):
                q = [R_[i][j], R_[(i+1) % m][j], R_[(i+1) % m][(j+1) % n], R_[i][(j+1) % n]]; s.face(q, [sw(.1+.8*j/n, .1), sw(.1+.8*j/n, .9), sw(.1+.8*(j+1)/n, .9), sw(.1+.8*(j+1)/n, .1)], sum(q, V((0, 0, 0)))/4-(P[i]+P[(i+1) % m])/2)
        if not loop:
            for i, e in ((0, P[0]-P[1]), (m-1, P[-1]-P[-2])): s.face(R_[i], [sw(.5+.3*math.cos(2*math.pi*j/n), .5+.3*math.sin(2*math.pi*j/n)) for j in range(n)], e)

# ---- canopy
def pane(fr, gl, inn, curves, margins, centre, sw, steps=6, both=True, thick=.009, solid=False):
    """One framed piece of glazing through curves of points (vectors, all in the same direction). margins = frame widths at the first curve, the last curve, the curves' beginnings and their ends, metres.
    fr takes the frame (raised, with edges, seen from both sides), gl the glass."""
    a, b, lo, hi = margins; n = len(curves); W = lambda c: max(1e-6, sum((p-q).length for p, q in zip(c, c[1:])))
    rows = [resample(c, [0]+[lo/W(c)*(1-t)+(1-hi/W(c))*t for t in (i/steps for i in range(steps+1))]+[1]) for c in curves]
    def between(c, d, w): return [p.lerp(q, min(.42, w/max(1e-6, (p-q).length))) for p, q in zip(c, d)]
    G = [rows[0], between(rows[0], rows[1], a)]+rows[1:-1]+[between(rows[-1], rows[-2], b), rows[-1]]; I, J = len(G), len(G[0]); N = []
    for i in range(I):
        N.append([])
        for j in range(J):
            u = G[min(i+1, I-1)][j]-G[max(i-1, 0)][j]; v = G[i][min(j+1, J-1)]-G[i][max(j-1, 0)]; m = u.cross(v); m = m.normalized() if m.length > 1e-9 else V((0, -1, 0)); N[i].append(m if m.dot(G[i][j]-centre) > 0 else -m)
    isfr = lambda i, j: solid or i in (0, I-2) or j in (0, J-2); mid = lambda q: sum(q, V((0, 0, 0)))/len(q); U = ((.1, .1), (.9, .1), (.9, .9), (.1, .9))
    for i in range(I-1):
        for j in range(J-1):
            c = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]; f = [G[p][q] for p, q in c]; o = sum((N[p][q] for p, q in c), V((0, 0, 0)))
            if isfr(i, j):
                up = [G[p][q]+N[p][q]*thick for p, q in c]; dn = [G[p][q]-N[p][q]*.004 for p, q in c]; fr.face(up, [sw(*z) for z in U], o); inn[0].face(dn, [office(inn[1], .10+.15*z[0], .10+.14*z[1]) for z in U], -o)
                for (p, q), (d, e) in zip(((0, 1), (1, 2), (2, 3), (3, 0)), ((0, -1), (1, 0), (0, 1), (-1, 0))):      # edges, where the glass or nothing follows
                    if not (0 <= i+d < I-1 and 0 <= j+e < J-1) or not isfr(i+d, j+e): fr.face([dn[p], dn[q], up[q], up[p]], [sw(*z) for z in U], (f[p]+f[q])/2-mid(f))
            elif gl: gl.face(f, [(.1+.8*(j+d)/J, .1+.8*(i+e)/I) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], o)
def hoop(b, k, h):
    """Right half of a hood hoop from the sill to the crown, as points."""
    if len(h) == 2 and k.panes: return [b.at(h[0], y, z) for y, z in h[1]]
    if len(h) == 1: return [b.at(*p) for p in h[0]]
    if len(h) == 2: x, g = h; c = tail_curve(k, x); return [b.at(x, y+g*min(1, y/.05), z+g*min(1, i/6)) for i, (y, z) in enumerate(c)]
    if len(h) == 3:
        P = [V((y, z)) for _, y, z in k.arch]; o = []
        for i, p in enumerate(P): d = P[min(i+1, len(P)-1)]-P[max(i-1, 0)]; n = V((d.y, -d.x)).normalized() if 0 < i < len(P)-1 else V((1, 0)) if i == 0 else V((0, 1)); o.append(b.at(k.arch[i][0]+h[1], p.x+n.x*h[2], p.y+n.y*h[2]))
        return o
    xb, xt, hw, zs, wm, zm, zt, n = h; p = [(hw+(wm-hw)*math.sin(math.pi/2*i/4), zs+(zm-zs)*i/4) for i in range(4)]+[(wm*max(0, math.cos(t))**(2/n), zm+(zt-zm)*math.sin(t)**(2/n)) for t in (math.pi/2*i/24 for i in range(25))]
    return [b.at(xb+(xt-xb)*((z-zs)/(zt-zs))**1.3, y, z) for y, z in p]
def full(p): return p+[V((-q.x, q.y, q.z)) for q in p[-2::-1]]      # right sill, crown, left sill
def flat_panes(k, id, fr, gl, off):
    sw = lambda u, v: uv(id, 'plain', u, v); b = fr; inn = (off, k.wall)
    for p in k.panes or ():
        if p == 'rear':                                  # from the hood's last hoop to the slanted frame, which follows the edge of the skin
            x0, x1 = k.tail; h = full([b.at(x0, y, z) for y, z in k.hood[-1][1]]); X = [s[0] for s in k.sill if s[0] > x0+.001]; r = full([b.at(x0, *k.hood[-1][1][0])]+[b.at(x, *edge(k, x)) for x in X]+[b.at(x1+.004, 0, upat(k, x1+.004, 0)+.002)])
            at = [0, .16]+[.16+.68*i/14 for i in range(1, 14)]+[.84, 1]; A, B_ = resample(h, at), resample(r, at); pane(fr, gl, inn, [A, [(u+v)/2 for u, v in zip(A, B_)], B_], (.022, .062, .02, .02), b.at((x0+x1)/2, 0, .3), sw, 16); continue
        *C, m, glass, how = p; c = [[b.at(*q) for q in w] for w in C]; mid = b.at((C[0][0][0]+C[-1][0][0])/2, 0, .25)
        if how == 'across': pane(fr, gl if glass else None, inn, [full(w) for w in c], (m[0], m[1], m[2], m[2]), mid, sw, 6, solid=not glass)
        else: [pane(fr, gl if glass else None, inn, [[V((e*q.x, q.y, q.z)) for q in w] for w in c], m, mid, sw, 2, solid=not glass) for e in (1, -1)]

# The bumps over the breeches of the Bf 109 G's two heavy machine guns: distance from the thrust line to their crest at the firewall, every 5 degrees from 27.5 to 87.5 up from the horizontal, and to the skin under it.
BULGE = ((.436, .437), (.480, .451), (.533, .468), (.570, .488), (.601, .512), (.629, .539), (.658, .569), (.684, .602), (.700, .631), (.701, .651), (.683, .662), (.669, .667), (.667, .667))
def bulge(t, s):
    """t = 0 to 1 over the bump from its lower outer edge to its inner one, s = 0 at the firewall to 1 at its end: (angle in degrees, height above the skin)."""
    i = min(11, int(t*12)); u = t*12-i; h = [a-b for a, b in BULGE]; h[0] = h[-1] = 0; return 27.5+60*t, max(0, h[i]+(h[i+1]-h[i])*u)*max(0, 1-s**3.2)**.5
def bulge_end(t): return max(0, 1-abs(2*t-1)**2.6)**.42       # how far the bump reaches, as a share of its full length
def bulges(k, id, b, reach):
    nt, ns = 16, 7; x0 = .0104                            # not at the joint itself: the engine reads the skin's section there, without the bumps
    def P(i, j, m):
        t = (i/nt); s = math.sin(math.pi/2*j/ns); a, h = bulge(t, s); x = x0+(reach-x0)*s*bulge_end(t); p = cut_at(k, x); a = math.radians(a); c, d = math.cos(a), math.sin(a)
        r = next(((q[0]*(e[1]-q[1])-q[1]*(e[0]-q[0]))/(c*(e[1]-q[1])-d*(e[0]-q[0])) for q, e in zip(p[4:], p[5:]) if math.atan2(q[1], q[0]) <= a+1e-9 <= math.atan2(e[1], e[0])+2e-9), p[-1][1]); r += h-(.004 if i in (0, nt) or j == ns else 0); return b.at(x, m*r*c, r*d)
    for m in (1, -1):
        G = [[P(i, j, m) for j in range(ns+1)] for i in range(nt+1)]; o = b.at(.1, m*.20, .30)
        for i in range(nt):
            for j in range(ns): q = [G[i][j], G[i+1][j], G[i+1][j+1], G[i][j+1]]; b.face(q, [uv(id, 'plain', .1+.8*(i+e)/nt, .1+.8*(j+d)/ns) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], sum(q, V((0, 0, 0)))/4-o)
        e = [G[i][0] for i in range(nt+1)]; f = [v-(v-o)*.16 for v in e]; f = [V((v.x, v.y, b.L/2-x0)) for v in f]
        for i in range(nt): b.face([e[i], e[i+1], f[i+1], f[i]], [uv(id, 'dark', *z) for z in ((.1, .1), (.9, .1), (.9, .9), (.1, .9))], V((0, 0, 1)))

def canopy(k, id, fr, gl, off):
    if k.panes or k.pit: return flat_panes(k, id, fr, gl, off)
    sw = lambda u, v: uv(id, 'plain', u, v); b = fr; mir = lambda c: [V((-p.x, p.y, p.z)) for p in c]
    fx, fy, fz = k.foot; fz = edge(k, fx)[1] if fz is None else fz; bx, by, bz = k.brow; A = [b.at(*p) for p in k.arch]; C = b.at(k.arch[0][0], 0, .30)
    inn = (off, k.wall); F0, F1 = b.at(fx, fy, fz+.004), b.at(bx, by, bz); L0, L1 = mir([F0])[0], mir([F1])[0]
    pane(fr, gl, inn, [[F0, L0], [F1, L1]], (.045, .030, .026, .026), C, sw, 2)                                                            # flat front pane
    top = [b.at(*p) for p in k.crest or ()]; bend = []
    for x in k.curve or ():                                                                                                                 # from the sill up to the front pane's edge
        t = min(1, (x-fx)/(bx-fx)); y, z = edge(k, x); p, q = b.at(x, y*.995, z-.005), F0.lerp(F1, t); r = resample(A[:3], (0, .5, 1)); u = min(1, max(0, (x-fx)/(k.arch[0][0]-fx))); bulge = (r[1]-(r[0]+r[2])/2)*u; bend.append([p, (p+q)/2+bulge, q])
    for m in (lambda c: c, mir): pane(fr, gl, inn, [m([F0, F1])]*(not bend)+[m(c) for c in bend]+[m(resample(A[:3], (0, .5, 1)))], (.012, .034, .030, .020), C, sw, 3)         # side panes, from the front pane to the hoop
    if top: pane(fr, gl, inn, [[F1, *top, *mir(top[-2::-1]), L1], full(A[2:])], (.016, .020, .016, .016), C, sw, 10); pane(fr, gl, inn, [[F1, L1], [F1, *top, *mir(top[-2::-1]), L1]], (.012, .018, .012, .012), C, sw, 10)
    else: glass = ('glassbrow',) in k.bits; pane(fr, gl if glass else None, inn, [[F1, L1], full(A[2:])], (.026, .030, .022, .022) if glass else (.01, .01, .01, .01), C, sw, 5, solid=not glass)                                                 # metal brow
    H = [resample(full(hoop(b, k, h)), [i/48 for i in range(49)]) for h in k.hood]; D = b.at((k.hood[0][0]+rear(k))/2, 0, k.arch[0][2]+.1)
    M_ = []
    for p, q in zip(H, H[1:]): M_ += [p, [(u+v)/2 for u, v in zip(p, q)]] if (p[0]-q[0]).length > .2 else [p]
    pane(fr, gl, inn, M_+[H[-1]], (.024, .034, .030, .030), D, sw, 2*NH)
    if k.tail:
        x0, x1 = k.tail; T = []
        for x in sorted({x0, (x0+x1)/2, x1, *(q[0] for q in k.sill if x0+.01 < q[0] < x1)}): p = outline(k, x)[NS:]; s = max(0, p[0][1]); T.append(full([b.at(x, y, z) for y, z in tail_curve(k, x)]))
        pane(fr, gl, inn, T, (.022, .030, .030, .030), b.at((x0+x1)/2, 0, .3), sw, 2*NH, thick=.006)
def bent(c):
    """Rounds off the corners of a line of points, keeping its ends."""
    o = [c[0]]
    for a, b in zip(c, c[1:]): o += [tuple(p*.75+q*.25 for p, q in zip(a, b)), tuple(p*.25+q*.75 for p, q in zip(a, b))]
    return o+[c[-1]]
def pit(k, id, fr, off):
    """What an open cockpit has in place of a hood: leather on the rim, a padded arch behind the windscreen, and the headrest with its fairing."""
    p = k.pit; S = lambda n: (lambda u, v: office(n, u, v)); sw = lambda u, v: uv(id, 'plain', u, v); x1 = k.sill[-1][0]; both = lambda c: c+[(x, -y, z) for x, y, z in c[-2::-1]]
    if 'roll' in p:
        x0 = p.get('start', k.sill[0][0]); rim = [(x, *edge(k, x)) for x in sorted({x0, *(q[0] for q in k.sill if q[0] > x0), *(x0+(x1-x0)*i/10 for i in range(11))})]; y = rim[-1][1]
        rim = rim+[(x1, y*(1-i/4), upat(k, x1, y*(1-i/4))) for i in range(1, 5)]; r = p['roll']; off.tube(S('leather'), [(x, y, z+r*.35) for x, y, z in both(rim)], r, 8, loop=x0 == k.sill[0][0] and edge(k, x0)[0] < .02)
    if 'arch' in p: off.tube(S('leather'), both(bent(p['arch'])), .017, 8)
    if 'rest' in p:
        N = 14; R = [[(w*abs(math.cos(a))**(2/2.4)*math.copysign(1, math.cos(a))*(1+.35*(1-math.sin(a))**3), min(upat(k, x, w*1.3)-.012, t-.004)+(t-min(upat(k, x, w*1.3)-.012, t-.004))*math.sin(a)**(2/2.4)) for a in (math.pi*i/N for i in range(N+1))] for x, w, t in p['rest']]; X = [q[0] for q in p['rest']]
        for i in range(len(R)-1):
            m = fr.at((X[i]+X[i+1])/2, 0, upat(k, X[i], 0)-.05)
            for j in range(N): q = [fr.at(X[i], *R[i][j]), fr.at(X[i+1], *R[i+1][j]), fr.at(X[i+1], *R[i+1][j+1]), fr.at(X[i], *R[i][j+1])]; o = sum(q, V((0, 0, 0)))/4-m; fr.face(q, [sw(.1+.8*(j+d)/N, .1+.8*(i+e)/len(R)) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((o.x, o.y, 0)))
        for i, m in ((0, -1), (-1, 1)): fr.sheet(sw, [(X[i], *q) for q in R[i]], (m, 0, 0))
        x, w, t = p['rest'][0]; z0, z1 = upat(k, x, 0)+.012, t-.004; c, h = (z0+z1)/2, (z1-z0)/2; n = 16; rings = [[(x-d, w*.92*f*abs(math.cos(a))**.8*math.copysign(1, math.cos(a)), c+h*f*abs(math.sin(a))**.8*math.copysign(1, math.sin(a))) for a in (2*math.pi*i/n for i in range(n))] for d, f in ((-.002, 1), (.022, 1), (.038, .82), (.045, .5))]
        for A, B_ in zip(rings, rings[1:]):
            for i in range(n): j = (i+1) % n; off.sheet(S('leather'), [A[i], B_[i], B_[j], A[j]], (-.35, A[i][1]+A[j][1], A[i][2]+A[j][2]-2*c))
        off.sheet(S('leather'), rings[-1], (-1, 0, 0))
def rear(k): h = k.hood[-1][0]; return h if not isinstance(h, tuple) else h[0][0]      # where the hood ends at the sill
def hollow(k, x):
    """The scooped metal behind a window let into the skin, from its lower to its upper edge."""
    p = outline(k, x)[NS:NS+NT-1]; d = lerp(k.window[1], x)[0]; (y0, z0), (y1, z1) = p[0], p[-1]; my, mz = (y0+y1)/2-2*d, (z0+z1)/2-d*.5; n = 6
    return [((1-t)**2*y0+2*t*(1-t)*my+t*t*y1, (1-t)**2*z0+2*t*(1-t)*mz+t*t*z1) for t in (i/n for i in range(n+1))]
def windows(k, id, fr, gl, off):
    sw = lambda u, v: uv(id, 'plain', u, v); E, _, bays = k.window; X = sorted({e[0] for e in E}|set(bays))
    H = hoop(fr, k, k.hood[-1]); inn = lambda u, v: office(k.wall, .1+.15*u, .1+.14*v)                    # closes the slit between the hood's last hoop and the spine
    def skin_at(p): x, y, z = fr.L/2-p.z, p.x, -p.y; a = math.atan2(z, y); q = skin_r(radii(k, max(x, E[0][0])), a)-.006; return fr.at(x, q*math.cos(a), q*math.sin(a))
    G = [skin_at(p) for p in H]
    for m in (1, -1):
        for p, q, u, v in zip(H, H[1:], G[1:], G):
            f = [V((m*c.x, c.y, c.z)) for c in (p, q, u, v)]; fr.face(f, [sw(.1, .1), sw(.9, .1), sw(.9, .9), sw(.1, .9)], V((0, 0, -1))); off.face(f, [inn(.1, .1), inn(.9, .1), inn(.9, .9), inn(.1, .9)], V((0, 0, 1)))
    for m in (1, -1):
        for x0, x1 in zip(bays, bays[1:]):
            c = [[fr.at(x, m*y, z) for y, z in outline(k, x)[NS:NS+NT-1]] for x in X if x0-1e-9 <= x <= x1+1e-9]
            pane(fr, gl, (off, k.wall), c, (.012 if x0 > bays[0] else .03, .012 if x1 < bays[-1] else .020, .022, .018), fr.at((x0+x1)/2, 0, .5), sw, 5, thick=.005)
        for x0, x1 in zip(X, X[1:]):
            p, q = hollow(k, x0), hollow(k, x1)
            for i in range(len(p)-1): fr.sheet(sw, [(x0, m*p[i][0], p[i][1]), (x1, m*q[i][0], q[i][1]), (x1, m*q[i+1][0], q[i+1][1]), (x0, m*p[i+1][0], p[i+1][1])], (0, m, .35))
def tail_curve(k, x):
    """The spine's own outline from sill to crown, for glazing that follows it."""
    st = lerp(k.body, x); y0, z0 = edge(k, x); n = 24; p = [(y0*math.cos(math.pi/2*i/n), 0) for i in range(n+1)]; h0 = height(st, y0); t = st[2]; return [(y, z0+(height(st, y)-h0)*(t-z0)/(t-h0)) for y, _ in p]

# ---- inside
def inner(k, b):
    """Everything round the pilot, on the shared office picture: used for the view through the glass and for the view from the seat."""
    S = lambda n: (lambda u, v: office(n, u, v)); wall = S(k.wall); ex, ez = k.eye; xp = k.panel; xk = rear(k)-.025; fl = ez-.98; t = .022
    xs = [xp-.30, xp-.14]+[xp+(xk-xp)*i/6 for i in range(7)]
    def rib(x): p = [(y-t*.8, z) for y, z in outline(k, x)[:NS+1]]; i = next(j for j, q in enumerate(p) if q[1] > fl); (y0, z0), (y1, z1) = p[i-1], p[i]; f = (fl-z0)/(z1-z0); return resample([b.at(x, y, z) for y, z in [(y0+(y1-y0)*f, fl)]+p[i:]], [j/7 for j in range(8)])
    rb = [rib(x) for x in xs]
    for i, (p, q) in enumerate(zip(rb, rb[1:])):
        for j in range(7):
            for m in (1, -1):
                f = [V((m*v.x, v.y, v.z)) for v in (p[j], q[j], q[j+1], p[j+1])]; b.face(f, [office(k.wall, .02+.96*((i+e)/7), .98-.96*(j+d)/7) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((-m, 0, 0)))
        b.sheet(S('dark'), [(x, y, fl) for x, y in ((xs[i], -p[0].x), (xs[i+1], -q[0].x), (xs[i+1], q[0].x), (xs[i], p[0].x))], (0, 0, 1))
    f = [(p.x, -p.y) for p in rb[0]]; b.sheet(S('dark'), [(xs[0], y, z) for y, z in f+[(-y, z) for y, z in f[::-1]]], (1, 0, 0))
    sx = sorted({s[0] for s in k.sill if s[0] < xk}|set(xs[2:])|{xk}); sx = [x for x in sx if x <= xk]                                 # padded edge of the opening, over the gap between skin and wall
    for x0, x1 in zip(sx, sx[1:]):
        if x0 < xp-.14: continue
        for m in (1, -1): (y0, z0), (y1, z1) = edge(k, x0), edge(k, x1); b.sheet(S('leather'), [(x0, m*(y0+.004), z0+.004), (x1, m*(y1+.004), z1+.004), (x1, m*(y1-.034), z1-.004), (x0, m*(y0-.034), z0-.004)], (0, 0, 1)); b.sheet(S('leather'), [(x0, m*(y0-.034), z0-.004), (x1, m*(y1-.034), z1-.004), (x1, m*(y1-.030), z1-.035), (x0, m*(y0-.030), z0-.035)], (0, -m, 0))
    # instrument panel: a board that fits the fuselage, with a hood over it that runs forward to the windscreen
    bot = edge(k, xp)[1]-.40; o = [(y-t, z) for y, z in outline(k, xp)[:NS+1] if z > bot]; sy, sz = edge(k, xp); top_ = [(sy*.93*math.cos(a), sz-.012+.050*math.sin(a)) for a in (math.pi/2*i/5 for i in range(1, 6))]; half = [(o[0][0], bot)]+o+top_
    lo = [q for q in half]; ring_ = lo+[(-y, z) for y, z in lo[::-1] if y > 1e-6]; b.sheet(S('crackle'), [(xp, y, z) for y, z in ring_], (1, 0, 0))
    bw = .27; b.block(S('black'), xp+.001, xp+.012, -bw/1.75, bw/1.75, sz-.215, sz-.012, skip='f')                                     # the blind flying panel stands out a little
    def dial(name, y, z, r, x=xp+.012):
        n = 14; c = [(r*math.cos(2*math.pi*i/n), r*math.sin(2*math.pi*i/n)) for i in range(n)]; d = .010
        for (p, q), (u, v) in zip(c, c[1:]+c[:1]):
            o_ = (0, p+u, q+v); b.sheet(S('black'), [(x, y+p, z+q), (x+d, y+p, z+q), (x+d, y+u, z+v), (x, y+u, z+v)], o_); g = .86; b.sheet(S('steel'), [(x+d, y+p, z+q), (x+d, y+u, z+v), (x+d, y+u*g, z+v*g), (x+d, y+p*g, z+q*g)], (1, 0, 0))
        b.face([b.at(x+d*.4, y+p*.9, z+q*.9) for p, q in c], [office(name, .5+.49*p/r, .5-.49*q/r) for p, q in c], V((0, 0, -1)))
    for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): dial(n, (i % 3-1)*.098, sz-.062-(i//3)*.100, .044)
    X = xp+.002
    for n, y, z, r in (('clock', -.190, -.066, .030), ('oxygen', -.250, -.130, .026), ('volts', -.188, -.150, .026), ('rpm', .196, -.066, .036), ('boost', .272, -.138, .033), ('oilpress', .196, -.150, .028), ('temp', .238, -.212, .027), ('fuel', .305, -.212, .026)): dial(n, y, sz+z, r, X)
    for n, y0, y1, z0, z1 in (('switches', -.32, -.17, -.270, -.190), ('switches', .17, .33, -.345, -.255), ('card', -.13, -.05, -.32, -.24)): b.face([b.at(xp+.006, y, sz+z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], [office(n, u, v) for u, v in ((.03, .8), (.97, .8), (.97, .2), (.03, .2))], V((0, 0, -1)))
    fx = k.foot[0]; r = [(xp+.025, y, z) for y, z in [(sy*.985, sz-.004)]+top_]; r = r+[(x, -y, z) for x, y, z in r[-2::-1]]; b.tube(S('leather'), r, .013, 6); rows = []
    X = [fx+(xp+.025-fx)*i/4 for i in range(5)] if not k.curve else sorted({fx, xp+.025, *(x for x in k.curve if x < xp)}); w_ = 1.004 if k.panes else 1. if k.curve else .985
    for x in X:                                                                                                                        # top of the panel's hood, from the windscreen's foot to the padded edge
        u = (x-fx)/(xp+.025-fx); y, z = edge(k, x); rows.append([(x, y*w_*(q[1]/r[0][1]), z-.004*(not k.curve)+(q[2]-r[0][2])*u) for q in r])
    for p, q in zip(rows, rows[1:]):
        for i in range(len(p)-1): b.sheet(S('crackle'), [p[i], q[i], q[i+1], p[i+1]], (0, 0, 1))
    if k.panes:                                                                                                                         # closes the space between the front pane's foot and the panel's hood
        A = [(x, y, z+.003) for x, y, z in k.panes[0][0]]; A += [(x, -y, z) for x, y, z in A[-2::-1]]; B0 = [(fx+.002, y*rows[0][0][1]/A[0][1], rows[0][0][2]) for _, y, _ in A]
        for p, q, p2, q2 in zip(A, B0, A[1:], B0[1:]): b.sheet(S('crackle'), [p, q, q2, p2], (1, 0, .3))
    # reflector sight on the panel's middle
    sight = k.pit.get('sight') if k.pit else (0, 0); xs_ = xp
    if sight and k.pit: b.block(S('steel'), xp, xp+sight[0]+.02, -.022, .022, sz+.036+sight[1]-.022, sz+.036+sight[1]-.008)       # arm that carries the sight
    if sight: xp += sight[0]; sz += sight[1]
    z = sz+.036
    if sight: b.block(S('black'), xp-.03, xp+.035, -.032, .032, z-.01, z+.055); b.tube(S('black'), [(xp, 0, z+.05), (xp, 0, z+.082)], .026, 10)
    for m in (1, -1) if sight else (): b.block(S('black'), xp-.045, xp-.030, m*.036-.003, m*.036+.003, z+.03, z+.160, lean=.055)
    if sight: b.block(S('steel'), xp-.0455, xp-.0425, -.034, .034, z+.075, z+.078, lean=.0, skip='')
    if sight: b.tube(S('leather'), [(xp+.045, -.06, z+.022), (xp+.045, .06, z+.022)], .018, 8)                                                   # crash pad
    xp = xs_
    # spade grip stick
    gx, gz = ex-.33, ez-.42; b.tube(S('green' if k.wall == 'green' else 'steel'), [(gx+.02, 0, fl), (gx+.01, 0, gz-.30), (gx, 0, gz-.06)], .021, 8)
    ring = [(gx+.012*math.sin(a), .074*math.sin(a), gz+.012+.074*math.cos(a)) for a in (2*math.pi*i/16 for i in range(16))]
    if ('grip',) in k.bits: b.tube(S('black'), [(gx, 0, gz-.07), (gx-.004, 0, gz-.01), (gx-.022, 0, gz+.075)], .019, 8); b.block(S('red'), gx-.045, gx-.030, -.006, .006, gz+.045, gz+.060)
    else: b.tube(S('black'), ring, .0125, 7, True); b.block(S('brass'), gx+.006, gx+.030, -.075, -.045, gz+.030, gz+.065); b.block(S('steel'), gx-.018, gx+.018, -.018, .018, gz-.085, gz-.055)
    # seat: pan with sides, back, cushion and straps
    q = ex+.115; zs = ez-.80; w = .200; col = S('green' if k.wall == 'green' else 'steel')
    b.block(col, q-.42, q+.02, -w, w, zs-.07, zs); b.block(S('leather'), q-.40, q-.02, -w+.025, w-.025, zs, zs+.045)
    for m in (1, -1): b.block(col, q-.36, q+.03, m*w-.008, m*w+.008, zs-.02, zs+.17)
    b.block(col, q, q+.022, -w, w, zs-.05, zs+.50, lean=.075); b.block(S('leather'), q-.028, q, -w+.03, w-.03, zs+.05, zs+.47, lean=.070, skip='k')
    for m in (1, -1): b.block(S('belt'), q-.034, q-.028, m*.085-.021, m*.085+.021, zs+.12, zs+.505, lean=.064, skip='k')
    # armour and head rest in front of the rear glazing
    y, z = edge(k, xk); ht = min([q for q in k.body if q[0] > xk][1][3]-.05, ez+.05); pl = [(y-.012, fl), (y-.012, z), (.165, z+(ht-z)*.55), (.125, ht), (-.125, ht), (-.165, z+(ht-z)*.55), (-y+.012, z), (-y+.012, fl)]
    if k.pit: o = [(y-.014, z) for y, z in outline(k, xk)[:NS+1] if z > fl]; o += [(o[-1][0]*(1-i/4), upat(k, k.sill[-1][0], o[-1][0]*(1-i/4))-.006) for i in range(1, 5)]; pl = o+[(-y, z) for y, z in o[-2::-1]]       # a wall across the fuselage
    for x, o_ in ((xk, -1), (xk+.012, 1)): b.sheet(wall if o_ > 0 else S('steel') if False else wall, [(x, *p) for p in pl], (o_, 0, 0))
    if not k.pit: b.block(S('leather'), xk-.055, xk, -.085, .085, ez-.095, ez+.045); b.block(S('steel'), xk+.02, xk+.06, -.12, -.04, z+.05, z+.13); b.block(S('steel'), xk+.02, xk+.06, .04, .12, z+.05, z+.13)      # oxygen or radio behind it
    if k.window:                                                                                                                       # the spine's front, scooped on both sides
        x1 = k.window[0][0][0]; s = hollow(k, x1+.002); s += [p for p in outline(k, x1+.002)[NS+NT-1:]]; b.sheet(wall, [(x1+.002, y, z_-.003) for y, z_ in s+[(-y, z_) for y, z_ in s[-2::-1]]], (-1, 0, 0))
    if k.tail:                                                                                                                         # shelf under the rear glazing
        x1 = k.sill[-1][0]
        if k.panes:                                                                                                                    # level shelf, and the skin's inside from there up to the slanted frame
            z = edge(k, xk)[1]-.012; X = [xk+(x1-.02-xk)*i/6 for i in range(7)]; c = [[b.at(x, y, u) for y, u in (lambda p: [on_cut(p, find(p, z+(max(z, edge(k, x)[1])-z)*j/4, 1)) for j in range(5)])([(q[0]-t*.6, q[1]) for q in cut_at(k, x)])] for x in X]
            for p, r_, x_, x2 in zip(c, c[1:], X, X[1:]):
                b.sheet(wall, [(x_, -p[0].x, z), (x2, -r_[0].x, z), (x2, r_[0].x, z), (x_, p[0].x, z)], (0, 0, 1))
                for j in range(4):
                    for m in (1, -1): b.face([V((m*v.x, v.y, v.z)) for v in (p[j], r_[j], r_[j+1], p[j+1])], [office(k.wall, .1+.2*e, .1+.2*d) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((-m, 0, 0)))
            q = [(v.x, -v.y) for v in c[-1]]; b.sheet(wall, [(x1-.02, y, u) for y, u in q+[(-y, u) for y, u in q[::-1]]], (-1, 0, 0))
        else:
            c = [(x, *edge(k, x)) for x in [xk+(x1-xk)*i/3 for i in range(4)]]
            for p, r_ in zip(c, c[1:]): b.sheet(wall, [(p[0], -p[1], p[2]-.012), (r_[0], -r_[1], r_[2]-.012), (r_[0], r_[1], r_[2]-.012), (p[0], p[1], p[2]-.012)], (0, 0, 1))
            s = tail_curve(k, x1-.004); b.sheet(wall, [(x1-.002, y, z_-.004) for y, z_ in s+[(-y, z_) for y, z_ in s[-2::-1]]], (-1, 0, 0))
    # left: throttle box with its levers; right: undercarriage lever and a bottle
    ys = lambda x, z: min(o_[0] for o_ in outline(k, x)[:NS+1] if z-.05 < o_[1] < (z+.18 if k.pit else 9))-t; xq = xp+.17; zq = edge(k, xq)[1]-(.36 if k.pit else .23); y = -ys(xq+.1, zq)+.012
    b.block(S('black'), xq, xq+.20, y, y+.055, zq-.05, zq+.055)
    for d, h, c in ((.05, .15, 'black'), (.10, .125, 'red')): b.tube(S('steel'), [(xq+d, y+.03, zq+.03), (xq+d-.02, y+.045, zq+h)], .006, 6); b.tube(S(c), [(xq+d-.022, y+.028, zq+h), (xq+d-.022, y+.062, zq+h)], .013, 8)
    y = -y; b.block(S('black'), xq+.02, xq+.17, y-.065, y, zq-.09, zq+.03); b.tube(S('steel'), [(xq+.09, y-.06, zq-.02), (xq+.07, y-.085, zq+.09)], .008, 6); b.tube(S('red'), [(xq+.07, y-.105, zq+.10), (xq+.07, y-.070, zq+.10)], .014, 8)
    b.tube(S('brass'), [(ex-.02, y-.045, zq-.30), (ex-.02, y-.045, zq-.05)], .035, 10)

# ---- parts
def shader(name, kind, tex, nrm=True, shine=.35):
    mat = bpy.data.materials.new(name); p = mat.mumatprop; p.shaderName = kind
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    for n, t, q in (('_MainTex', tex, 0),)+((('_BumpMap', tex+'_NRM', 1),) if nrm else ()): i = p.texture.properties.add(); i.name, i.tex, i.type = n, t, q
    for n, c in (('_Color', (1, 1, 1, 1)), ('_SpecColor', (.5, .5, .5, 1))): i = p.color.properties.add(); i.name, i.value = n, c
    i = p.float3.properties.add(); i.name, i.value = '_Shininess', shine
    if 'Translucent' in kind: i = p.float3.properties.add(); i.name, i.value = '_Fresnel', 0
    return mat

def build(out, id):
    k = COCKPITS[id]; L = k.L; root, mat = start('cockpit_'+id); n, _ = rects(id); mat = shader(f'kerbach_cockpits{n}', 'KSP/Bumped Specular', f'kerbach_cockpits{n}')
    b = B(L); s = scale(k); g = girth(k); xs = stations(k); O = [outline(k, x) for x in xs]; D_ = [lengths(o) for o in O]; op = [opened(k, (a+c)/2) for a, c in zip(xs, xs[1:])]
    for i in range(len(xs)-1):
        for j in range(NS if op[i] else NS+NT):
            if NS <= j < NS+NT-2 and glazed(k, (xs[i]+xs[i+1])/2): continue
            for m in (1, -1):
                c = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]; f = [b.at(xs[p], m*O[p][q][0], O[p][q][1]) for p, q in c]; ctr = sum(f, V((0, 0, 0)))/4
                b.face(f, [uv(id, 'skin', D_[p][q]/g, xs[p]/L) for p, q in c], V((ctr.x, ctr.y, 0)))
    for x, o, nm in ((0, 1, 'end'), (L, -1, 'back')):
        p = outline(k, x); p = p+[(-y, z) for y, z in p[-2:0:-1]]; b.face([b.at(x, y, z) for y, z in p], [uv(id, nm, .5+y/1.36, .5-(z-sum(k.body[0 if x == 0 else -1][3:5])/2)/1.36) for y, z in p], V((0, 0, o)))
    fr, gl, off = B(L), B(L), B(L); canopy(k, id, fr, gl, off); k.pit and pit(k, id, fr, off); k.window and windows(k, id, fr, gl, off); inner(k, off); P = lambda n: (lambda u, v: uv(id, n, u, v))
    for bit in k.bits:
        if bit[0] == 'bulge': bulges(k, id, fr, bit[1])
        if bit[0] == 'mirror':
            x, _, z = k.arch[-1]; x -= .03; z -= .012; fr.tube(P('metal'), [(x, 0, z), (x-.005, 0, z+.075)], .007, 6); c = [(x-.030, 0, z+.075), (x-.012, 0, z+.105)]
            q = [(.052*math.cos(2*math.pi*i/14), .052*math.sin(2*math.pi*i/14)) for i in range(14)]; f = lambda dx, r: [(x+dx, y*r, z+.115+h*r) for y, h in q]
            for A_, C_ in ((f(-.035, .35), f(-.022, .85)), (f(-.022, .85), f(0, 1))):
                for i in range(14): i2 = (i+1) % 14; fr.sheet(P('plain'), [A_[i], C_[i], C_[i2], A_[i2]], (-.3, q[i][0]+q[i2][0], q[i][1]+q[i2][1]))
            fr.sheet(P('plain'), f(-.035, .35), (-1, 0, 0)); fr.sheet(P('metal'), f(0, 1), (1, 0, 0))
        if bit[0] == 'post': x, h = bit[1:]; z = upat(k, x, 0); fr.tube(P('metal'), [(x, 0, z-.01), (x, 0, z+h)], .0035, 5)
        if bit[0] == 'bar':                                                                                # frame bar along the hood, or round it, on the measured hoops
            for m in (1, -1): fr.tube(P('plain'), [(x, m*y, z) for x, y, z in bit[1]], .010, 6)
        if bit[0] == 'mast':
            x, h = bit[1:]; z = upat(k, x, 0)-.01
            for (z0, w0, t0), (z1, w1, t1) in zip(((z, .055, .014), (z+h*.95, .024, .007)), ((z+h*.95, .024, .007), (z+h, .006, .003))):
                for m in (1, -1):
                    for a, c in ((-1, 0), (0, 1)): e = lambda w, t, u: (u*w, m*t*(1-abs(u))); (p0, q0), (p1, q1), (p2, q2), (p3, q3) = e(w0, t0, a), e(w0, t0, c), e(w1, t1, c), e(w1, t1, a); fr.sheet(P('plain'), [(x+p0, q0, z0), (x+p1, q1, z0), (x+p2, q2, z1), (x+p3, q3, z1)], (a+c, m*3, 0))
        if bit[0] == 'scoop': scoop(k, id, b, fr, bit[1:])
        if bit[0] == 'rail':
            x0, x1 = bit[1:]; X = [x0+(x1-x0)*i/6 for i in range(7)]
            for m in (1, -1): fr.tube(P('plain'), [(x, m*(edge(k, min(x, k.sill[-1][0]))[0]+.012), edge(k, min(x, k.sill[-1][0]))[1]-.010) for x in X], .011, 6)
    glass, of = shader('kerbach_cockpit_glass', 'KSP/Alpha/Translucent Specular', 'kerbach_cockpit_glass', False, .9), shader('kerbach_office', 'KSP/Bumped Specular', 'kerbach_office', True, .25)
    # a seat's view shows the same frames and furniture, so the interior is written from the same meshes
    skin, frames, panes_, inside = b.obj('Skin', mat, root, 40), fr.obj('Canopy', mat, root, 40), gl.obj('Glass', glass, root, 30), off.obj('Office', of, root, 40); tri = [len(o.data.polygons) for o in (skin, frames, panes_, inside)]; print(id, 'skin, frames, glass, inside', tri, sum(tri), 'triangles'); assert sum(tri) <= 9000
    if IVA: [bpy.data.objects.remove(o) for o in (skin, panes_)]; return interior(out, id, root, (frames, inside))
    hull(skin, 'SkinHull', [b.at(s_[0], m*y, z) for s_ in k.body for y, z in outline(k, s_[0])[::2] for m in (1, -1) if not opened(k, s_[0]) or z <= edge(k, s_[0])[1]+1e-6], 0)
    if k.pit:
        if k.panes: hull(frames, 'CanopyHull', [b.at(x, m*y, z) for p in k.panes for c in p[:-3] for x, y, z in c for m in (1, -1)], 0)
        if 'rest' in k.pit: hull(frames, 'RestHull', [b.at(x, m*w, z) for x, w, t in k.pit['rest'] for m in (1, -1) for z in (t, k.body[-1][3]-.02)], 0)
    else: hull(frames, 'CanopyHull', [p*1.0 for h in k.hood[::2] for p in full(hoop(b, k, h))[::6]]+[b.at(k.foot[0], m*k.foot[1], edge(k, k.foot[0])[1]) for m in (1, -1)]+[b.at(k.sill[-1][0], y, z) for y, z in ((0, k.body[-2][3]), (.2, .55), (-.2, .55))], 0)
    for q in k.bits:
        if q[0] == 'scoop': hull(frames, 'ScoopHull', [b.at(*p) for c in (q[1], q[4], q[6], q[-1]) for p in tub(k, *c)[::2]], 0)
    # way in and out on the left, beside the seat: KSP looks for trigger boxes with these tags on layer 21. Local Z (Blender Y) points into the part, local Y (Blender Z) to the roof
    ex = k.eye[0]; z = edge(k, ex)[1]; side = lerp(k.body, ex)[0]; d, u = V((1, 0, 0)), V((0, -1, 0))
    for t in ('Airlock', 'Ladder'):
        e = empty(t.lower(), b.at(ex, -side-.20, z-.05), 0, root); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = t, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.60, .45, .50)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_{id}.mu'))

def tub(k, x, a, z, n=5., N=16, lean=.18):
    """Section of the radiator housing, from the left edge (inside the belly) round below to the right one; its upper part leans forward at the mouth."""
    t = lerp(k.body, x)[3]+.20; P = []; low = next(q for q in k.bits if q[0] == 'scoop')[1][2]
    for i in range(N+1): c, s = math.cos(math.pi*i/N), math.sin(math.pi*i/N); u = t-(t-z)*s**(2/n); P.append((x-lean*max(0, 1-(x-.475)/.4)*(u-low), -a*math.copysign(abs(c)**(2/n), c), u))
    return P
def scoop(k, id, b, fr, I):
    x0 = I[0][0]; T = [tub(k, *q) for q in I]; g = lengths([p[1:] for p in T[4]]); N = len(g)-1; run = I[-1][0]-x0
    def strip(A, B, tex, inwards=False):
        for i in range(N): q = [b.at(*A[i]), b.at(*B[i]), b.at(*B[i+1]), b.at(*A[i+1])]; c = sum(q, V((0, 0, 0)))/4; o = V((c.x, c.y-b.at(0, 0, I[0][2]+.10).y, 0)); fr.face(q, [tex(i, 0), tex(i, 1), tex(i+1, 1), tex(i+1, 0)], -o if inwards is True else inwards or o)
    for r in range(len(T)-1): strip(T[r], T[r+1], lambda i, e, r=r: uv(id, 'scoop', (I[r+e][0]-x0)/run, abs(2*g[i]/g[-1]-1)))
    _, a, z = I[0]; lip, deep = tub(k, x0-.004, a-.014, z+.014), tub(k, x0+.16, a-.02, z+.02); strip(T[0], lip, lambda i, e: uv(id, 'plain', i/N, e), V((0, 0, 1))); strip(lip, deep, lambda i, e: uv(id, 'dark', i/N, e), True)
    x = x0+.15; w = a-.012; t = z+.36; fr.face([b.at(x, y, u) for y, u in ((-w, z+.012), (w, z+.012), (w, t), (-w, t))], [uv(id, 'grille', *q) for q in ((0, 1), (1, 1), (1, 0), (0, 0))], V((0, 0, 1)))
    x, a, z = I[-1]; fr.sheet(lambda u, v: uv(id, 'dark', u, v), T[-1], (1, 0, 0))
def interior(out, id, root, objs):
    k = COCKPITS[id]; b = B(k.L); root.name = 'cockpit_iva_'+id
    # KSP hangs an interior in its part turned half round the line between the part's Y and -Z; undo that, so that everything below is in the part's own measures
    pivot = empty('Pivot', (0, 0, 0), 0, root); pivot.rotation_euler = M(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_euler()
    for o in objs: o.parent = pivot
    ex, ez = k.eye
    for n, p in (('Eyes', b.at(ex, 0, ez)), ('Seat', b.at(ex, 0, ez-.42))): empty(n, p, 90, pivot)                          # a kerbal sits with his head to local Unity Y and looks along local Z: roof and nose
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = 1.6
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)                                                        # kerbals and interiors only
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = pivot; lamp.location = b.at(ex-.20, 0, ez+.03)
    for q in bpy.data.objects: q.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_iva_{id}.mu')); os.makedirs(out+'/../Spaces', exist_ok=True)
    open(f'{out}/../Spaces/cockpit_iva_{id}.cfg', 'w').write(f'// Interior of a cockpit. Written by toolkit/cockpits.py.\nINTERNAL\n{{\n\tname = kerbachCockpit_{id}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/cockpit_iva_{id}\n\t}}\n\tMODULE\n\t{{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat\n\t\tallowCrewHelmet = false\n\t}}\n}}\n')

CFG = '''// A cockpit of Kerbach Engineering. Written by toolkit/cockpits.py; change the COCKPITS table there, not this file.
PART
{{
	name = kerbachCockpit_{id}
	module = Part
	author = Kerbach Engineering
	MODEL
	{{
		model = KerbachEngineering/Parts/cockpit_{id}
	}}
	rescaleFactor = 1
	node_stack_top = 0.0, {h:.3f}, 0.0, 0.0, 1.0, 0.0, 1
	node_stack_bottom = 0.0, -{h:.3f}, {back:.3f}, 0.0, -1.0, 0.0, 1
	attachRules = 1,0,1,1,0
	TechRequired = aviation
	entryCost = 2400
	cost = {cost}
	category = Pods
	subcategory = 0
	title = {k.title}
	manufacturer = Kerbach Engineering
	description = {k.text} Room for one kerbal, who climbs in on the left.
	tags = {k.tags} cockpit aircraft plane kerbach
	mass = {mass:.3f}
	dragModelType = default
	maximum_drag = 0.1
	minimum_drag = 0.1
	angularDrag = 2
	crashTolerance = 40
	maxTemp = 2000
	skinMaxTemp = 2200
	vesselType = Plane
	CrewCapacity = 1
	bulkheadProfiles = size1
	INTERNAL
	{{
		name = kerbachCockpit_{id}
	}}
	MODULE
	{{
		name = ModuleCommand
		minimumCrew = 1
	}}
	MODULE
	{{
		name = ModuleScienceExperiment
		experimentID = crewReport
		experimentActionName = #autoLOC_502009
		resetActionName = #autoLOC_502010
		reviewActionName = #autoLOC_502200
		useStaging = False
		useActionGroups = True
		hideUIwhenUnavailable = True
		rerunnable = True
		xmitDataScalar = 1.0
		usageReqMaskInternal = 5
		usageReqMaskExternal = -1
	}}
	MODULE
	{{
		name = ModuleScienceContainer
		reviewActionName = #autoLOC_502201
		storeActionName = #autoLOC_502202
		evaOnlyStorage = True
		storageRange = 1.3
		canBeTransferredToInVessel = True
		canTransferInVessel = True
	}}
	RESOURCE
	{{
		name = ElectricCharge
		amount = 50
		maxAmount = 50
	}}
{fuel}}}
'''
TANK = '''	RESOURCE
	{{
		name = LiquidFuel
		amount = {0}
		maxAmount = {0}
	}}
'''
def config(id):
    k = COCKPITS[id]; units = round(k.fuel/5)          # a unit of liquid fuel weighs 5 kg
    e = k.body[-1]; return tagged(CFG.format(id=id, k=k, h=k.L/2, back=-(e[3]+e[4])/2, mass=k.kg/1000, cost=k.cost+round(units*.8), fuel=TANK.format(units) if units else ''))

IVA = 'iva' in sys.argv[3:]
if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2:
        build(*sys.argv[1:3])
        if not IVA: open(f'{sys.argv[1]}/cockpit_{sys.argv[2]}.cfg', 'w').write(config(sys.argv[2])); subprocess.run([sys.executable, __file__, *sys.argv[1:3], 'iva'], check=True)
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in PARTS]
