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
import crew_seat
import a6m2_shape as zero, camel_shape as sop, dr1_shape as tri, koi_shapes as koi, radial9_shapes as early, ww1_shape as ww1, jet_shapes as jet, jets50_nose
import seafury_shape as fury, beaufighter_shape as beau
SIZE_C, TILE, PER = 2048, 1016, 4                      # picture, one cockpit's square on it, cockpits a picture
NS, NT, NH = 16, 6, 11                                  # faces from belly to sill, from sill to crown, round half a hood
# body = (x, half width, height of the widest place, top, bottom, roundness below, roundness above: 2 = oval, more = boxier, less = peaked) per station.
#   The first is the real firewall's section, x = 0 and the front attach point at height 0 (an engine's flat end is centred there); the last is the rear section and the rear attach point sits at its middle.
# sill = (x, half width, up or None) edge of the opening, front to back; None = on the body's own skin. The windscreen's side panes and the hood stand on it.
# foot, brow = (x, half width, up) of the flat front pane's lower and upper edge; arch = the windscreen's rear hoop from sill to crown [(x, side, up)], its third point is where the side pane ends
# hood = hoops of the sliding part: (x at the sill, x at the top, half width at the sill, up there, greatest half width, up there, top, roundness); the first one, (x, how far behind, how far outside), follows the windscreen's hoop so that no gap opens between them; a short one, (x, how far outside), follows the spine's outline like the glazing behind it
# tail = (from x, to x) of fixed rear glazing that follows the body's outline, or None
# lines = panel joints on the skin: (points [(x, up)], rivets: 0 none, 1 one side, 2 both); rivets = rows of rivets alone; studs = fasteners (x, up); caps = (x, up) of filler caps
# bits = ('ribs',) more wall sections where the opening starts, for strongly curved skins, ('gunner', x, height of the eyes, x of the plate behind the pilot, x of the gun) a second seat facing back under the same hood, ('mirror',) on the windscreen, ('glassbrow',) glass instead of metal above the windscreen's panes, ('scoop', (x, half width, bottom) ...) a radiator housing under the belly, open in front ('lean', m per m) with its upper lip that far forward, ('mast', x, height, how far its top leans forward or nothing) on the spine, ('brace',) a narrow turnover brace in place of the back armour, ('breeches', side, up) two machine guns reaching into the cockpit, ('rail', x, x) under the hood, ('step', (x, side, up) ...) a stirrup on one side, ('spine',) closes a solid spine's front behind the hood, ('keel', (x, half width at the belly, half width below, bottom) ...) a closed fairing under the belly
# cuts = measured sections in place of the ovals, or None: (x, 25 points (half width, up) from the belly over the lower corner, the 5th, to the crown). body then only gives the overall sizes. With it, a sill point may be (x, None, up): the skin's own width at that height.
# panes = a hood of flat panes instead of foot, brow, arch, hood and tail: (curves of (x, side, up) for one side or right across, frame widths as in pane(), glass or not, mirrored to the left or not, faces along a curve or nothing). foot[0] and hood[-1][0] are still where the panel's hood starts and where the back armour stands; hood hoops are then (x, ((side, up), ...)).
# ('blister', x, x, side, half width, height): a teardrop bump on both sides of the upper skin, blunt in front; keep its start 10 mm behind the joint
# ('shelf', n, d): the level shelf under the rear glazing in n pieces, ending d ahead of the glazing's end
# ('headplate', up): how high the plate behind the head reaches, under a bubble hood
# bits for these: ('bulge', reach) the rear halves of the bumps over the gun breeches, whose front halves are on the engine's cowl (BULGE)
# panel = x of the instrument panel; eye = (x, up) of the pilot's eyes; kg = empty weight, fuel = kg of fuel in the real tank of this stretch (0 = none), both my estimates unless noted
# real, window, crest and curve are for shapes that ovals don't fit, and may be left out:
# real = (x, 25 distances from side 0, up 0 to the skin, every 7.5 degrees from the crown to the belly) per station, measured off cross-sections; it replaces body's ovals (body still gives the ends' top and bottom)
# window = (x, up, up) lower and upper edge of glazing let into the skin on both sides of a metal spine, with (x, depth) of the hollow behind it: (edges, hollow, bays' x)
# crest = (x, half width, up) up the rounded upper end of the flat front pane from brow to its top; above it the brow is glass too
# curve = x of the bends of windscreen side panes that are not flat
# ('nose',): the front end is the aircraft's own closed nose, so there is no attach point
# ('armour', x): the plate behind the pilot stands there, under a bubble hood that runs on well behind it; a deck closes the opening behind the plate
# pit = open cockpit, no hood: hood is then ((x of the opening's rear edge, ()),), brow, arch and tail None, sill the rim right round to the rear edge, and panes only the windscreen's (or None). A dictionary, any entry may be left out:
#   roll = radius of the leather padding on the rim, start = x where it begins; arch = padded hoop behind the windscreen, (x, side, up) from its foot to the crown; sight = how far the gun sight stands (behind, above) its usual place; stick = how far the stick stands ahead of the eyes, if not .33;
#   shield = thickness of a plate that closes the arch, keep = points of the measured sections (of 25) that are corners and must stay, dials = the few instruments of an early aircraft in place of the usual panel: (name, side, up from the panel's edge, radius) or (name, side, side, up, up);
#   cover = True if the deck runs on over the instrument panel, which then fills the fuselage up to it (dials are then measured from its top); board = its material;
#   second = a gunner behind the pilot, facing aft: sill = the rim of the second opening like sill, ring = (x, up, inner, outer radius, height) of the Scarff ring round it, eye = (x, up), drums = Lewis drums on the wall as (x, up, side +1 or -1). The aircraft then has two seats
#   rest = headrest fairing on the spine, (x, half width, top) from its face to its end; its leather pad sits on the face
# A hood hoop may also be measured: (((x, side, up), ...), ) from sill to crown.
# mouth = a complete nose, with no joint in front (jets50_nose.py): {} for a closed one, whose first section is a small dot; with an intake: lip = x of its front edge, back = depth of the duct, area = what it takes in, m2. inner = radius of a round opening right at the front, wall = a partition in it. Without inner the intake is a chin:
#   the sections up to lip are the nose cone's, the next one, 3 mm behind it, is the fuselage with its chin, and the space between them is open.
Cockpit = namedtuple('Cockpit', 'title era country L body sill foot brow arch hood tail lines rivets studs caps bits panel eye kg fuel cost tags text wall real window crest curve cuts panes pit mouth', defaults=(None,)*8)
def even(P, n):
    """n+1 points spread evenly along a line of points."""
    d = [0]
    for a, b in zip(P, P[1:]): d.append(d[-1]+math.dist(a, b))
    o = []
    for t in (d[-1]*i/n for i in range(n+1)): i = min(len(P)-2, next(j for j in range(len(P)-1) if d[j+1] >= t-1e-9)); f = (t-d[i])/(d[i+1]-d[i]); o.append((P[i][0]+(P[i+1][0]-P[i][0])*f, P[i][1]+(P[i+1][1]-P[i][1])*f))
    return o
# SPAD S.XIII: half sections as drawn, (side, up from the propeller line) from the belly to the lower corner, and on from there to the crown
SPAD = tuple((x, tuple((round(y, 4), round(z+.13, 4)) for y, z in even(low, 4)+even(up, 20)[1:])) for x, low, up in (
 (0, ((0, -.590), (.18, -.572), (.34, -.514), (.437, -.424)), ((.437, -.424), (.454, -.350), (.471, -.240), (.482, -.120), (.485, 0), (.475, .160), (.453, .272), (.420, .338), (.38, .380), (.33, .414), (.28, .438), (.24, .452), (.19, .461), (.10, .469), (0, .470))),
 (.13, ((0, -.588), (.18, -.569), (.34, -.510), (.433, -.422)), ((.433, -.422), (.450, -.348), (.467, -.240), (.478, -.120), (.481, 0), (.472, .160), (.451, .270), (.419, .334), (.38, .374), (.33, .406), (.28, .428), (.24, .441), (.19, .452), (.10, .464), (0, .468))),
 (.40, ((0, -.584), (.17, -.565), (.33, -.503), (.427, -.417)), ((.427, -.417), (.443, -.340), (.458, -.230), (.468, -.110), (.471, .010), (.464, .150), (.447, .262), (.418, .320), (.38, .355), (.33, .381), (.28, .400), (.24, .412), (.19, .424), (.10, .436), (0, .440))),
 (.87, ((0, -.558), (.15, -.537), (.30, -.482), (.410, -.396)), ((.410, -.396), (.423, -.300), (.434, -.180), (.438, -.060), (.438, .050), (.430, .180), (.416, .272), (.396, .312), (.34, .347), (.28, .375), (.20, .404), (.12, .425), (.06, .434), (0, .437))),
 (1.668, ((0, -.468), (.12, -.455), (.24, -.412), (.325, -.330)), ((.325, -.330), (.336, -.240), (.345, -.140), (.350, -.040), (.350, .060), (.344, .170), (.332, .262), (.312, .304), (.27, .343), (.22, .376), (.16, .405), (.10, .424), (.05, .433), (0, .436)))))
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
 # La-5FN: lengths, heights, widths and panel lines off H. Leonard's three-view (117.5 points a metre); it has no cross-sections, so the ovals are fitted to the lines that both its side and top views show. The hoops' shape is his front view's.
 # Height 0 is the propeller line; x = 0 is 2.365 m behind the tip of the starter dog, between the exhausts' heat plate and the cannons' bumps. The front section is the last one of BODY in ash82_cowl.py: change both together.
 la5fn=Cockpit('Lavochkin La-5FN Cockpit', 'ww2late', 'ussr', 2.85,
  ((0, .535, 0, .667, -.638, 2.3, 2.6), (.655, .500, 0, .675, -.633, 2.4, 2.5), (1.135, .474, 0, .939, -.614, 2.4, 1.95), (1.79, .437, 0, .926, -.590, 2.4, 1.95), (2.25, .415, 0, .863, -.556, 2.4, 2.45), (2.69, .385, 0, .803, -.524, 2.4, 2.5), (2.85, .374, 0, .800, -.508, 2.4, 2.5)),
  ((.655, .170, None), (1.135, .400, .500), (1.79, .368, .505), (1.815, .358, .585), (2.25, .350, .590), (2.36, .335, None), (2.48, .290, None), (2.56, .235, None), (2.62, .170, None), (2.66, .110, None), (2.685, .045, None)),
  (.656, .170, None), (.880, .110, .850), ((1.135, .400, .500), (1.135, .305, .660), (1.135, .196, .826), (1.135, .130, .893), (1.135, .065, .930), (1.135, 0, .939)),
  ((1.135, 0, .006), (((1.45, .386, .503), (1.45, .299, .660), (1.45, .196, .828), (1.45, .130, .898), (1.45, .065, .936), (1.45, 0, .945)),), (1.795, .012)),
  (1.79, 2.69),
  (([(0, .432), (.655, .437)], 1), ([(.655, .72), (.655, -.062)], 1), ([(0, .72), (.655, .72)], 2),
   ([(.67, .430), (2.30, -.187), (2.36, -.27), (2.372, -.36), (2.33, -.400), (2.19, -.414)], 0), ([(1.31, -.153), (1.71, -.187), (2.02, -.250), (2.372, -.318)], 0),
   ([(0, -.216), (.05, -.165), (.117, -.136), (.316, -.085), (.659, -.062), (1.00, -.096), (1.39, -.180), (1.85, -.315), (2.19, -.414)], 0),
   ([(1.15, .490), (1.815, .500), (2.378, .500), (2.378, .580), (2.30, .580)], 0), ([(.733, .570), (.826, .542), (.733, .508), (.733, .570)], 0)),
  ([(.575, .385), (.575, .335)], [(.575, .185), (.575, .125)], [(.575, -.005), (.575, -.045)]),
  tuple((x, u) for x in (.015, .305, .625) for u in (.462, .402))+((.625, .224), (.625, .040)), (), (('glassbrow',), ('mast', 2.745, .74), ('rail', 1.80, 2.25), ('blister', .012, .605, .300, .140, .044),
   ('bar', ((1.145, .198, .834), (1.45, .192, .834), (1.785, .200, .849))), ('bar', ((2.245, 0.350, 0.593), (2.245, 0.343, 0.611), (2.245, 0.323, 0.656), (2.245, 0.291, 0.713), (2.245, 0.248, 0.769), (2.245, 0.195, 0.815), (2.245, 0.134, 0.846), (2.245, 0.068, 0.863), (2.245, 0.000, 0.867)))), .90, (1.57, .812), 300, 0, 265,
  'la-5 la5 la-5fn la5fn la-7 lavochkin shvetsov ash-82 fighter soviet russian vvs cockpit canopy pilot command',
  "The pilot's office of the La-5FN: an armoured front pane, a sliding hood and a long glazed tail over a cut-down spine. The two bumps in front of the windscreen cover the breeches of the cannons. The fuel sits in the wings, so this part carries none. Both ends are the real wooden fuselage: attach an ASh-82FN and press its Match button, and the round cowl runs straight into it.",
  'grey',
  crest=((.905, .086, .872), (.925, .048, .889), (.932, 0, .894))),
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
  dict(roll=.017, start=1.64, arch=((1.632, .256, .672), (1.622, .248, .760), (1.614, .218, .840), (1.606, .165, .905), (1.599, .095, .950), (1.595, 0, .966)), sight=(.10, -.075), rest=((2.165, .100, .893), (2.30, .104, .872), (2.45, .100, .843), (2.62, .086, .802), (2.80, .060, .750), (2.95, .032, .705), (3.04, .008, .682)))),
 # SPAD S.XIII: lines, sections and top view off the three-view on drawingdatabase.com (333 points a metre). The drawing shows no firewall: x = 0 is the Hispano-Suiza 8Be's flat end, 1.55 m behind the front of its propeller hub. Height 0 is that flat end's middle, .13 below the propeller line.
 # The front section is the last one of HALF in hispano8be_cowl.py: change both together. The one at .87 is the drawing's section BB. The rear end lies where the headrest runs out.
 spad13=Cockpit('SPAD S.XIII Cockpit', 'ww1', 'fr', 1.668,
  ((0, .485, .13, .600, -.460, 2.7, 2.5), (.55, .465, .13, .582, -.450, 2.7, 2.5), (.87, .437, .13, .567, -.428, 2.7, 2.5), (1.668, .350, .13, .566, -.340, 2.7, 2.5)),
  ((.135, .160, None), (.165, .215, None), (.21, .255, None), (.28, .288, None), (.36, .308, None), (.45, .313, None), (.53, .295, None), (.585, .255, None), (.62, .205, None), (.637, .150, None)),
  (.135, .160, None), None, None, ((.637, ()),), None,
  (([(0, .414), (1.668, .412)], 1), ([(0, .388), (1.668, .392)], 0), ([(.628, .55), (.628, .414)], 1), ([(.622, .388), (.555, -.274)], 1), ([(.872, .56), (.872, .388)], 2), ([(1.082, .388), (1.082, -.248)], 2),
   ([(.09, -.032), (.575, -.032)], 1), ([(1.082, .198), (1.668, .213)], 0), ([(1.082, -.032), (1.668, .004)], 0), ([(0, -.294), (.558, -.276), (1.082, -.248), (1.668, -.200)], 1),
   ([(.558, -.362), (1.668, -.285)], 0), ([(.558, -.400), (1.668, -.310)], 0), ([(.872, .455), (1.668, .452)], 0), ([(.872, .488), (1.668, .486)], 0), ([(.872, .520), (1.668, .518)], 0),
   ([(1.07, -.250), (1.085, -.325), (1.215, -.322), (1.225, -.240)], 0)),
  ([(.02, .36), (.02, -.25)], [(.60, .36), (.545, -.24)], [(.66, .54), (.85, .54)]),
  tuple((x, u) for x in (.18, .30, .42, .54) for u in (.356,)), (), (('bar', ((.078, 0, .600), (.128, 0, .732))),), .150, (.470, .760), 130, 80, 150,
  'spad xiii s.xiii 13 hispano suiza biplane fighter french france wwi ww1 great war open cockpit windscreen pilot command',
  "The pilot's office of the SPAD S.XIII: a small V windscreen, a leather rim, a rounded headrest that runs out into the spine, and the whole sky. The front is sheet metal, the rear is doped fabric over stringers. The belly tank under the pilot's feet comes with it. Both ends are the SPAD's own fuselage: attach a Hispano-Suiza 8Be and press its Match button, and the cowl runs straight into it, with the long exhausts down both sides.",
  'grey', None, None, None, None,
  SPAD,
  # two panes that meet in a V
  ((((.158, .250, .568), (.140, .190, .584), (.118, .125, .596), (.078, 0, .600)), ((.192, .200, .682), (.174, .150, .710), (.154, .090, .727), (.128, 0, .732)), (.022, .014, .016, 0), True, 'across'),),
  dict(roll=.016, start=.180, stick=.27, rest=((.640, .150, .684), (.87, .155, .684), (1.05, .155, .659), (1.25, .154, .624), (1.42, .148, .596), (1.55, .110, .580), (1.65, .020, .569)))),
 # A6M2 Model 21: measured in a6m2_shape.py. Height 0 is the Sakae's propeller line.
 a6m2=Cockpit('Mitsubishi A6M2 Zero Cockpit', 'ww2early', 'jp', 2.77, zero.BODY, zero.SILL,
  (.345, .130, .703), (.685, .120, .938), ((.836, .348, .563), (.836, .200, .934), (.836, 0, 1.040)),
  tuple((h[0][0][0], tuple(q[1:] for q in h[0]+h[1][1:])) for h in zero.HOOD), (1.562, 2.75),
  (([(.012, .640), (.012, -.550)], 2), ([(.012, .550), (.225, .550)], 1), ([(.225, .672), (.225, .530), (.250, .504), (.500, .504), (.532, .535), (.532, .690)], 1), ([(.665, .560), (.665, -.100)], 2), ([(1.463, .565), (1.463, -.150)], 2), ([(2.565, .660), (2.565, -.480)], 2),
   ([(.012, .060), (2.77, .060)], 1), ([(1.829, .060), (1.829, -.220)], 1), ([(2.565, .384), (2.77, .384)], 1), ([(2.565, -.217), (2.77, -.217)], 1),
   ([(0, -.300), (.15, -.215), (.35, -.150), (.60, -.115), (.90, -.105), (1.20, -.125), (1.50, -.175), (1.80, -.245), (2.10, -.320), (2.35, -.375), (2.565, -.400), (2.77, -.412)], 0),
   ([(.38, .333), (.38, .372), (.40, .392), (.49, .392), (.51, .372), (.51, .333), (.49, .313), (.40, .313), (.38, .333)], 0), ([(1.78, .338), (1.78, .376), (1.80, .396), (1.93, .396), (1.95, .376), (1.95, .338), (1.93, .318), (1.80, .318), (1.78, .338)], 0), ([(1.345, .560), (1.345, .500), (1.435, .500), (1.435, .560)], 0),
   ([(.35, -.150), (.35, -.560)], 2), ([(1.20, -.125), (1.20, -.540)], 2), ([(2.10, -.320), (2.10, -.510)], 2)),
  tuple([(x, .53), (x, -.10)] for x in (.12, .34, .56, .86, 1.06, 1.27, 1.65, 2.02, 2.20, 2.38))+tuple([(.03, u), (2.76, u)] for u in (.46, .27, .17))+tuple([(2.58, u), (2.76, u)] for u in (.56, .30, -.05, -.12))+([(.70, .535), (2.30, .545)], [(1.50, -.03), (2.55, -.05)], [(.05, -.42), (2.55, -.47)], [(2.67, .62), (2.67, -.47)]),
  ((2.00, .504), (2.67, .504), (.30, .600), (.45, .610), (.05, .30), (.05, -.10))+tuple((x, u-.022) for x, u in ((.08, -.25), (.22, -.187), (.45, -.135), (.75, -.108), (1.05, -.113), (1.35, -.148), (1.65, -.210), (1.95, -.283), (2.22, -.348), (2.46, -.388), (2.67, -.406))),
  (), (('brace',), ('breeches', .185, .600), ('mast', 2.385, .84, .12), *zero.bars()), .72, (1.24, .870), 215, 104, 230,
  'a6m a6m2 zero reisen zeke mitsubishi nakajima sakae fighter japanese navy cockpit canopy pilot command',
  "The pilot's office of the A6M2 Zero: a long hood of many small panes with a clear view all round, and the breeches of two machine guns beside the instrument panel. There is no armour anywhere; the designers were proud of the weight they saved. The fuel tank between engine and panel holds 145 litres. Both ends are the Zero's own slim fuselage: attach a Sakae 12, press its Match button, and the cowl runs straight into it.",
  'green', None, None, None, None, zero.CUTS, zero.panes()),
 # Fokker Dr.I: measured in dr1_shape.py. Height 0 is the propeller line; x = 0 is .33 m behind the real firewall, where the Oberursel's part ends.
 dr1=Cockpit('Fokker Dr.I Dreidecker Cockpit', 'ww1', 'de', 1.97, tri.BODY, tri.SILL,
  (tri.SILL[0][0], tri.SILL[0][1], None), None, None, ((tri.SILL[-1][0], ()),), None,
  (([(0, .387), (1.97, .372)], 1), ([(0, .318), (1.57, .012)], 1), ([(0, -.300), (1.57, -.012)], 1), ([(.62, .387), (.62, .522)], 2), ([(1.15, .418), (1.15, .378)], 0), ([(1.425, .53), (1.425, .378)], 0),
   ([(.11, -.31), (.11, -.42)], 0), ([(0, -.345), (.75, -.345), (1.455, -.400)], 0), ([(1.02, -.352), (1.02, -.45)], 0), ([(1.455, .372), (1.455, .05)], 0), ([(1.455, -.05), (1.455, -.40)], 0)),
  ([(1.47, .40), (1.95, .40)],), (), ((.045, .002),), (('step', ((1.335, -.17, -.40), (1.345, -.17, -.495), (1.475, -.17, -.487), (1.480, -.17, -.40))),), .965, (1.215, .775), 95, 54, 130,
  'fokker dr.i dr1 triplane dreidecker red baron richthofen oberursel fighter german luftstreitkraefte wwi great war open cockpit pilot command',
  "The pilot's office of the Dr.I: a leather-padded hole behind two gun butts, and as much fresh air as three wings can spare. There is no windscreen. A low fairing runs back from the rim. The fuel tank ahead of the pilot's knees holds 72 litres, good for an hour and a half. Both ends are the triplane's own fuselage: attach an Oberursel UR.II and press its Match button, and the round cowl runs into the flat sides. The guns and the wings are up to you.",
  'canvas', None, None, None, None, tri.CUTS, None,
  dict(roll=.019, start=.925, arch=((.925, .212, .492), (.912, .226, .532), (.898, .200, .582), (.888, .145, .612), (.884, .075, .626), (.883, 0, .630)), shield=.006, keep=(10, 16),
   dials=(('rpm', 0, -.075, .047), ('compass', -.118, -.085, .040), ('altimeter', .115, -.085, .036), ('fuel', -.060, -.185, .028), ('oilpress', .058, -.185, .028), ('switches', .13, .25, -.235, -.165)))),
 # F4F-4: sections, panel lines, wheel wells and canopy off Jumpei Temma's sheets (1/48, 246 points a metre), checked against the Duet table (width 1.39, 1.39; height 1.72). Height 0 is the propeller line.
 # The R-1830 ends 1.387 m behind its cowl's lip, .52 m ahead of the real firewall, so this part starts there and brings the bay over the wheels with it.
 f4f=Cockpit('Grumman F4F Wildcat Cockpit', 'ww2early', 'us', 2.271,
  ((0, 0.720, -.10, 0.806, -0.775, 2.3, 2.1), (0.592, 0.710, -.10, 0.878, -0.816, 2.3, 2.1), (1.07, 0.698, -.10, 0.941, -0.817, 2.3, 2.1), (1.511, 0.698, -.10, 1.237, -0.805, 2.3, 2.1), (1.873, 0.699, -.10, 1.229, -0.784, 2.3, 2.1), (2.035, 0.696, -.10, 1.217, -0.771, 2.3, 2.1), (2.271, 0.694, -.10, 1.158, -0.752, 2.3, 2.1)),
  ((.767, .147, None), (.816, None, .853), (.877, None, .813), (.938, None, .787), (1.06, None, .768), (1.25, .330, .757), (2.035, .325, .701)),
  (.767, .147, None), (1.000, .131, 1.172), ((1.250, .330, .757), (1.264, .262, .957), (1.277, .190, 1.160), (1.279, .171, 1.198), (1.281, .146, 1.2325), (1.283, .106, 1.270), (1.284, .060, 1.2935), (1.285, 0, 1.302)),
  ((1.25, 0, .006), (((1.639, .336, .731), (1.648, .266, .930), (1.657, .194, 1.125), (1.661, .160, 1.180), (1.666, .125, 1.219), (1.670, .070, 1.249), (1.672, 0, 1.262)), ), (((2.035, .334, .703), (2.036, .314, .765), (2.040, .260, .915), (2.045, .185, 1.108), (2.047, .163, 1.142), (2.048, .127, 1.180), (2.049, .070, 1.211), (2.050, 0, 1.224)), )),
  None,
  (([(0.523, 0.876), (0.523, 0.27)], 1), ([(1.076, 0.735), (1.076, 0.262)], 2), ([(1.076, -0.341), (1.076, -0.812)], 2), ([(1.527, 0.715), (1.527, 0.215)], 2), ([(1.527, -0.252), (1.527, -0.8)], 2), ([(1.986, 0.695), (1.893, 0.165)], 1), ([(1.866, -0.185), (1.866, -0.775)], 2), ([(0, 0.662), (0.523, 0.713)], 0), ([(0, 0.557), (0.523, 0.605)], 0), ([(0.523, 0.713), (1.047, 0.713), (1.047, 0.597), (0.785, 0.518), (0.617, 0.518), (0.523, 0.605)], 0), ([(0.012, 0.764), (0.22, 0.797), (0.22, 0.719), (0.012, 0.69), (0.012, 0.764)], 0), ([(0.891, 0.447), (1.035, 0.447), (1.035, 0.295), (0.891, 0.295), (0.891, 0.447)], 0), ([(2.025, 0.339), (2.163, 0.339), (2.163, 0.199), (2.025, 0.199), (2.025, 0.339)], 0), ([(1.435, -0.473), (1.473, -0.489), (1.488, -0.526), (1.488, -0.638), (1.473, -0.675), (1.435, -0.691), (1.153, -0.691), (1.116, -0.675), (1.1, -0.638), (1.1, -0.526), (1.116, -0.489), (1.153, -0.473), (1.435, -0.473)], 0), ([(1.429, -0.486), (1.461, -0.499), (1.474, -0.53), (1.474, -0.634), (1.461, -0.666), (1.429, -0.679), (1.159, -0.679), (1.128, -0.666), (1.114, -0.634), (1.114, -0.53), (1.128, -0.499), (1.159, -0.486), (1.429, -0.486)], 0), ([(0.665, -0.427), (0.654, -0.507), (0.619, -0.581), (0.564, -0.645), (0.493, -0.694), (0.409, -0.725), (0.32, -0.736), (0.23, -0.725), (0.147, -0.694), (0.076, -0.645), (0.021, -0.581), (-0.014, -0.507), (-0.026, -0.427), (-0.014, -0.347), (0.021, -0.272), (0.076, -0.208), (0.147, -0.159), (0.23, -0.128), (0.32, -0.118), (0.409, -0.128), (0.493, -0.159), (0.564, -0.208), (0.619, -0.272), (0.654, -0.347), (0.665, -0.427)], 0), ([(0.517, -0.465), (0.51, -0.51), (0.49, -0.552), (0.459, -0.587), (0.417, -0.615), (0.369, -0.632), (0.318, -0.638), (0.266, -0.632), (0.218, -0.615), (0.177, -0.587), (0.145, -0.552), (0.125, -0.51), (0.119, -0.465), (0.125, -0.421), (0.145, -0.379), (0.177, -0.343), (0.218, -0.316), (0.266, -0.299), (0.318, -0.293), (0.369, -0.299), (0.417, -0.316), (0.459, -0.343), (0.49, -0.379), (0.51, -0.421), (0.517, -0.465)], 0), ([(0.501, -0.465), (0.494, -0.506), (0.476, -0.544), (0.447, -0.576), (0.409, -0.601), (0.365, -0.616), (0.318, -0.622), (0.27, -0.616), (0.226, -0.601), (0.188, -0.576), (0.159, -0.544), (0.141, -0.506), (0.135, -0.465), (0.141, -0.425), (0.159, -0.387), (0.188, -0.355), (0.226, -0.33), (0.27, -0.314), (0.318, -0.309), (0.365, -0.314), (0.409, -0.33), (0.447, -0.355), (0.476, -0.387), (0.494, -0.425), (0.501, -0.465)], 0), ([(0, 0.173), (0.035, 0.185), (0.09, 0.215), (0.18, 0.241), (0.33, 0.264), (0.52, 0.27), (0.63, 0.285), (1.08, 0.262), (1.547, 0.213), (1.893, 0.165), (2.271, 0.098)], 0), ([(0.673, -0.423), (1.076, -0.341), (1.866, -0.185), (2.271, -0.085)], 0), ([(0.673, -0.482), (1.861, -0.449)], 0), ([(2.255, 0.7), (2.255, 0.1)], 1), ([(2.255, -0.1), (2.255, -0.745)], 1), ([(2.255, 0.78), (2.255, 1.158)], 1), ([(1.03, 0.285), (1.03, 0.264)], 0), ([(0.555, -0.74), (0.555, -0.8)], 0)),
  ([(1.055, 0.24), (0.7, 0.255)], [(1.2, 0.62), (1.2, 0.28)], [(1.62, 0.6), (1.62, 0.24)], [(1.14, 0.02), (2.24, 0.02)], [(0.6, -0.6), (1.05, -0.6)], [(1.56, -0.6), (2.24, -0.57)], [(1.56, 0.43), (1.85, 0.42)], [(1.11, 0.43), (1.5, 0.43)], [(2.03, 0.49), (2.24, 0.485)], [(2.06, 0.9), (2.24, 0.885)], [(1.09, -0.4), (1.84, -0.38)]),
  ((0.503, 0.811), (0.503, 0.746), (0.503, 0.563), (0.503, 0.439), (0.503, 0.313), (0.543, 0.612), (0.625, 0.532), (0.783, 0.532), (0.907, 0.569), (1.033, 0.608), (0.043, 0.683), (0.172, 0.695), (0.304, 0.709), (0.432, 0.723), (0.043, 0.541), (0.172, 0.555), (0.304, 0.567), (0.432, 0.581), (0.96, 0.293), (2.092, 0.197), (0.172, 0.24), (0.328, 0.274), (0.474, 0.287), (0.378, 0.242), (0.473, 0.245), (0.743, 0.255), (0.968, 0.244), (1.197, 0.226), (1.43, 0.201), (1.633, 0.177), (1.806, 0.153), (1.988, 0.124), (2.176, 0.091), (0.774, -0.382), (0.975, -0.342), (1.274, -0.282), (1.669, -0.204), (1.967, -0.14), (2.17, -0.09)),
  (), (('grip',), ('spine',), ('keel', (.014, .180, .060, -.815), (.030, .185, .085, -.838), (.075, .188, .100, -.858), (.160, .190, .108, -.874), (.537, .190, .110, -.939), (.700, .185, .108, -.954), (.860, .170, .095, -.934), (.980, .140, .070, -.876), (1.070, .100, .040, -.812)),
   ('bar', ((1.25, .334, .762), (2.035, .336, .706))), ('bar', ((1.28, .192, 1.166), (1.655, .203, 1.112), (2.044, .200, 1.082))), ('bar', ((1.639, .336, .731), (1.648, .266, .930), (1.657, .194, 1.125), (1.661, .160, 1.180), (1.666, .125, 1.219), (1.670, .070, 1.249), (1.672, 0, 1.262)))), 1.20, (1.74, 1.055), 320, 318, 260,
  'f4f f-4f wildcat martlet grumman r-1830 fighter carrier american navy marines cockpit canopy pilot command',
  "The pilot's office of the F4F-4 Wildcat: high up on a barrel of a fuselage, with a framed sliding hood and a solid spine behind the pilot's head. The wheels' bay in front of the pilot comes with it, and so does the 117 gallon tank under the seat. Both ends are the Wildcat's real fuselage: attach an R-1830, press its Match button, and the cowl runs straight into it.",
  'zinc', None, None, ((1.027, .126, 1.207), (1.047, .106, 1.232), (1.065, .065, 1.255), (1.071, 0, 1.263)), (.79, .816, .877, .938, 1.06, 1.20),
  ((0, ((.0, -.775), (.101, -.77), (.202, -.755), (.3, -.724), (.391, -.678), (.487, -.599), (.57, -.509), (.637, -.408), (.684, -.298), (.711, -.183), (.72, -.067), (.716, .047), (.702, .16), (.673, .271), (.629, .379), (.566, .478), (.487, .565), (.395, .641), (.293, .708), (.249, .734), (.203, .757), (.154, .775), (.104, .79), (.052, .8), (.0, .806))),
   (0.31, ((0, -.795), (.104, -.792), (.208, -.778), (.309, -.747), (.402, -.696), (.5, -.614), (.582, -.52), (.646, -.414), (.69, -.301), (.71, -.183), (.712, -.067), (.71, .047), (.703, .16), (.681, .275), (.638, .384), (.577, .487), (.498, .579), (.404, .657), (.301, .726), (.256, .755), (.209, .781), (.16, .803), (.108, .822), (.055, .834), (.0, .842))),
   (0.592, ((0, -.816), (.107, -.813), (.215, -.801), (.318, -.769), (.413, -.714), (.512, -.63), (.594, -.531), (.656, -.421), (.696, -.304), (.71, -.183), (.704, -.066), (.704, .046), (.704, .161), (.689, .278), (.646, .39), (.587, .496), (.51, .592), (.414, .673), (.308, .744), (.263, .776), (.216, .805), (.165, .831), (.112, .854), (.057, .868), (.0, .878))),
   (1.07, ((0, -.817), (.107, -.809), (.211, -.788), (.313, -.755), (.407, -.705), (.507, -.624), (.588, -.526), (.651, -.417), (.687, -.3), (.698, -.18), (.698, -.065), (.698, .046), (.696, .159), (.682, .275), (.647, .39), (.588, .497), (.511, .594), (.421, .685), (.32, .772), (.276, .812), (.228, .849), (.176, .884), (.12, .915), (.061, .93), (.0, .941))),
   (1.511, ((0, -.805), (.105, -.801), (.21, -.782), (.308, -.744), (.4, -.692), (.497, -.612), (.573, -.512), (.632, -.405), (.676, -.295), (.695, -.179), (.697, -.065), (.698, .046), (.697, .159), (.679, .274), (.642, .387), (.584, .494), (.509, .592), (.416, .677), (.305, .736), (.297, .798), (.234, .961), (.17, 1.127), (.125, 1.191), (.068, 1.226), (0, 1.237))),
   (1.873, ((0, -.784), (.102, -.776), (.201, -.751), (.297, -.716), (.386, -.668), (.48, -.591), (.56, -.501), (.623, -.4), (.667, -.291), (.692, -.178), (.698, -.065), (.699, .046), (.694, .158), (.679, .274), (.642, .387), (.581, .491), (.504, .586), (.411, .668), (.302, .73), (.297, .79), (.234, .953), (.17, 1.119), (.125, 1.183), (.068, 1.218), (0, 1.229))),
   (2.035, ((0, -.771), (.1, -.763), (.198, -.74), (.292, -.704), (.379, -.657), (.473, -.582), (.553, -.494), (.616, -.395), (.661, -.289), (.688, -.177), (.696, -.065), (.696, .046), (.691, .158), (.672, .271), (.632, .381), (.571, .482), (.494, .574), (.402, .653), (.297, .718), (.297, .778), (.234, .941), (.17, 1.107), (.125, 1.171), (.068, 1.206), (0, 1.217))),
   (2.271, ((0, -.752), (.098, -.744), (.194, -.723), (.285, -.687), (.371, -.642), (.463, -.569), (.543, -.485), (.606, -.389), (.653, -.285), (.682, -.176), (.693, -.065), (.694, .045), (.686, .157), (.662, .267), (.617, .372), (.556, .469), (.48, .557), (.389, .632), (.29, .7), (.289, .745), (.226, .9), (.155, 1.06), (.112, 1.115), (.06, 1.148), (0, 1.158))))))
# Sopwith Camel F.1: measured in camel_shape.py. Height 0 is the Clerget's propeller line.
COCKPITS['camel'] = Cockpit('Sopwith Camel F.1 Cockpit', 'ww1', 'uk', 1.3275, sop.BODY, sop.SILL, (.20, .17, None), None, None, ((.675, ()),), None,
  (([(0, .3875), (1.3275, .3875)], 1), ([(.012, .3875), (.012, -.41)], 1), ([(.012, .3875), (.012, .628)], 0), ([(.7125, .3875), (.7125, -.42)], 2), ([(.7125, .3875), (.7125, .60)], 1), ([(1.312, .3875), (1.312, .54)], 1), ([(0, -.352), (.7125, -.352)], 1),
   ([(.79, .3875), (.79, -.40)], 0), ([(.13, .3875), (.13, .624)], 1)),
  ([(.805, .375), (.805, -.38)], [(.775, .375), (.775, -.38)]), tuple((x, .355) for x in (.06, .20, .34, .48, .62))+tuple((x, -.318) for x in (.06, .20, .34, .48, .62)), ((.8115, .611), (1.11, .567)),
  (), .1575, (.555, .715), 95, 120, 110,
  'sopwith camel f.1 clerget rotary biplane fighter british rfc rnas first world war great war wwi open cockpit windscreen pilot command',
  "The pilot's office of the Sopwith Camel: a hole in a wooden box with a leather rim, a knee-high windscreen and a wooden board with a handful of dials. The hump in front of it once covered two machine guns and gave the aircraft its name. The petrol tanks sit right behind the seat, which nobody liked to think about. Both ends are the Camel's own fuselage: attach a Clerget 9B and press its Match button, and the round cowl runs straight into the square box.",
  'wood', cuts=sop.CUTS, panes=((((.198, .175, .626), (.198, .09, .629), (.198, 0, .629)), ((.243, .150, .705), (.243, .08, .712), (.243, 0, .714)), (.010, .012, .012, 0), True, 'across'),),
  pit=dict(roll=.017, sight=None, cover=True, board='wood', dials=(('rpm', -.15, -.115, .058), ('compass', 0, -.085, .05), ('airspeed', .15, -.115, .058), ('altimeter', .02, -.205, .05), ('oilpress', .185, -.225, .036), ('clock', -.215, -.225, .034), ('switches', -.14, -.05, -.235, -.19), ('card', -.055, .0, -.315, -.265))))
# Fw 190 A-8: measured in koi_shapes.py off Jumpei Temma's sheets, whose sizes are printed on them. Height 0 is the BMW 801's propeller line, 10 mm below the fuselage's reference line; the front end is 85 mm ahead of frame 1.
COCKPITS['fw190'] = Cockpit('Focke-Wulf Fw 190 A-8 Cockpit', 'ww2late', 'de', 2.60, koi.body(koi.FW190), koi.FW_SILL, (.560, .130, None), (1.030, .1265, 1.008), ((1.10, .311, .500), (1.03, .1265, 1.008), (1.03, 0, 1.008)), koi.FW_HOOD, (1.98, 2.245),
  (([(.08, .488), (.08, -.10)], 1), ([(.41, .455), (.41, -.03)], 1), ([(2.215, .56), (2.215, -.315)], 2), ([(.08, -.03), (2.215, -.03)], 1), ([(0, .485), (.08, .488)], 0), ([(.08, .445), (.50, .468), (1.085, .492)], 1), ([(.50, .468), (.55, .50), (.575, .56), (.575, .72)], 1), ([(1.14, .497), (2.215, .562), (2.60, .583)], 0),
   ([(2.215, .388), (2.60, .383)], 1), ([(1.575, .02), (1.705, .02), (1.705, .155), (1.575, .155), (1.575, .02)], 0), ([(2.085, .385), (2.195, .385), (2.195, .44), (2.085, .44), (2.085, .385)], 0),
   ([(0, -.103), (.08, -.105), (.50, -.128), (1.03, -.165), (1.60, -.235), (2.21, -.315), (2.42, -.355)], 0), ([(.215, -.115), (.215, -.50)], 0), ([(1.03, -.165), (1.03, -.50)], 0), ([(2.265, -.34), (2.265, -.47)], 0)),
  ([(.10, .42), (.10, -.01)], [(.39, .43), (.39, -.01)], [(.43, .43), (.43, -.01)], [(.72, .44), (.72, -.02)], [(1.10, .46), (1.10, -.02)], [(1.45, .48), (1.45, -.02)], [(1.80, .50), (1.80, -.02)], [(2.195, .37), (2.195, -.02)], [(2.24, .36), (2.24, -.30)], [(.10, .24), (2.19, .24)], [(2.24, .16), (2.58, .16)], [(.10, -.06), (2.19, -.06)], [(2.24, .60), (2.58, .61)]),
  ((1.60, .135), (1.68, .135), (1.60, .04), (1.68, .04), (.16, .41), (.33, .418), (.60, .44), (.85, .453)),
  (), (('mast', 2.46, .30), ('bar', tuple((x, y+.004, z) for x, y, z in ((1.135, .311, .506), (1.43, .293, .521), (1.74, .2715, .538), (1.98, .2715, .551))))), 1.095, (1.60, .815), 340, 388, 300,
  'fw190 fw 190 focke wulf focke-wulf wurger a-8 bmw801 fighter german luftwaffe cockpit canopy pilot command',
  "The pilot's office of the Fw 190 A-8: a thick sloping armoured pane, a sliding hood that runs far back over the fuselage and more switches than any other fighter of its day. The two fuel tanks lie under the floor, as on the real aircraft, and hold 524 litres. Both ends are the 190's own fuselage: attach a BMW 801 and press its Match button, and the cowl runs straight into it.",
  'grey', None, None, None, None, koi.FW190, koi.fw_panes())
# F4U-1A: measured in koi_shapes.py off Jumpei Temma's sheets (station s of the drawing is at x = .0254 s - 1.829). Height 0 is the propeller line, which is the fuselage's reference line. The R-2800 ends half a metre ahead of the firewall.
COCKPITS['f4u'] = Cockpit('Vought F4U Corsair Cockpit', 'ww2late', 'us', 3.20, koi.body(koi.F4U), koi.F4U_SILL, (1.612, .030, None), (2.14, .140, 1.150), ((2.17, .416, .605), (2.17, .28, 1.0), (2.17, 0, 1.189)), koi.F4U_HOOD[1:], None,
  (([(.49, .765), (.49, .38), (.71, -.14)], 1), ([(0, .665), (.49, .695)], 1), ([(.38, .265), (.38, .535), (.49, .535)], 0), ([(.38, .265), (.53, .265)], 0), ([(.49, .475), (.87, .475), (.87, .42), (1.57, .487), (2.17, .545)], 1), ([(1.57, .487), (1.57, .82)], 2), ([(1.89, .515), (1.89, .665)], 1),
   ([(1.69, .492), (1.69, -.24)], 1), ([(2.90, .63), (2.90, -.60)], 1), ([(0, -.105), (.70, -.105)], 1), ([(.50, .345), (.605, .345), (.605, .415), (.50, .415)], 0), ([(2.90, .63), (3.0, .64), (3.05, .675), (3.065, .72), (3.055, .83), (3.0, 1.12)], 0), ([(2.91, .62), (3.20, .60)], 1),
   ([(0, -.20), (.12, -.150), (.40, -.120), (.71, -.120), (1.10, -.160), (1.69, -.250), (2.20, -.345), (2.53, -.410)], 0), ([(.71, -.125), (.71, -.60)], 1), ([(1.69, -.255), (1.69, -.56)], 0), ([(1.92, -.50), (1.92, -.565), (2.09, -.565), (2.09, -.48)], 0)),
  ([(.92, .39), (.92, -.12)], [(1.15, .42), (1.15, -.14)], [(1.40, .44), (1.40, -.18)], [(1.72, .47), (1.72, -.23)], [(1.95, .49), (1.95, -.28)], [(2.20, .53), (2.20, -.32)], [(2.45, .56), (2.45, -.37)], [(2.87, .60), (2.87, -.55)], [(.72, .15), (1.67, .15)], [(1.72, .15), (2.87, .15)], [(2.93, .30), (3.18, .30)], [(2.93, -.10), (3.18, -.10)], [(2.93, .95), (3.18, .93)]),
  ((.04, .55), (.04, .40), (.04, .25), (.04, .10), (.04, -.05), (.545, .235), (.60, .13), (.65, .01), (.55, .38)),
  (), (('grip',), ('spine',), ('mast', 3.12, .42), ('bar', ((1.775, .262, .748), (1.96, .200, .955), (2.15, .142, 1.170)))), 2.02, (2.50, .985), 380, 640, 300,
  'f4u f4u-1 corsair vought chance vought r-2800 bent wing whistling death fighter bomber carrier american navy marines cockpit canopy pilot command',
  "The pilot's office of the F4U-1A Corsair, a long way behind the propeller, because the 237 gallon fuel tank sits between the engine and the instrument panel. That is why landing one on a carrier was an adventure. The blown hood gives a good view of everything except what is straight ahead. Both ends are the Corsair's own round fuselage: attach an R-2800 with either propeller and press its Match button, and the cowl runs straight into it.",
  'zinc', None, None, None, None, koi.F4U, koi.f4u_panes())
# Typhoon IB, late, with the sliding bubble hood: measured in koi_shapes.py off a scale three-view and two model plans. Height 0 is the Sabre's flat end, .03 below the propeller line; the front end is 2.85 m behind the spinner's tip.
COCKPITS['typhoon'] = Cockpit('Hawker Typhoon IB Cockpit', 'ww2late', 'uk', 2.30, koi.body(koi.TY), koi.TY_SILL, (.212, .125, None), (.510, .108, .914), ((.562, .287, .55), (.562, .20, .85), (.562, 0, .928)), koi.TY_HOOD, (1.55, 2.055),
  (([(.012, .148), (.012, .61)], 1), ([(0, .148), (1.085, .148)], 1), ([(.42, .148), (.475, .56)], 0), ([(1.085, .148), (1.145, .55)], 0), ([(1.085, .148), (1.085, -.54)], 2), ([(1.09, .372), (2.30, .372)], 1), ([(1.09, .030), (1.65, .030), (1.70, .050), (2.30, .055)], 1), ([(1.09, -.272), (2.30, -.245)], 1),
   ([(0, -.200), (.40, -.245), (.90, -.320), (1.40, -.420), (1.98, -.555)], 0), ([(.35, .60), (.80, .575), (1.60, .545), (2.10, .535)], 0), ([(.53, .175), (.64, .175), (.64, .255), (.53, .255), (.53, .175)], 0), ([(.735, -.180), (.81, -.130), (.89, -.180), (.81, -.230), (.735, -.180)], 0), ([(1.10, -.02), (1.22, 0), (1.245, -.135), (1.13, -.165), (1.10, -.02)], 0), ([(.88, .49), (.985, .49), (.96, .345), (.915, .345), (.88, .49)], 0)),
  ([(.05, .12), (1.05, .12)], [(.05, .42), (.40, .42)], [(.36, .12), (.36, -.20)], [(.72, .12), (.72, -.12)], [(1.12, .34), (2.28, .34)], [(1.12, -.24), (2.28, -.215)], [(1.45, .52), (1.45, -.38)], [(1.85, .50), (1.85, -.48)], [(2.18, .50), (2.18, -.50)], [(1.12, -.50), (1.12, -.78)]),
  ((.07, .085), (.38, .085), (.60, .085), (.96, .085), (1.055, .05), (1.055, -.25), (1.055, -.48), (.43, .30)),
  (), (('mirror',), ('headplate', .845)), .690, (1.170, .795), 330, 0, 280,
  'typhoon hawker mk ib napier sabre fighter bomber ground attack rocket british raf cockpit canopy pilot command',
  "The pilot's office of a late Typhoon IB: a thick flat windscreen and the one-piece bubble hood that replaced the early car doors. A deep, slab-sided fuselage with a lot of engine in front of it. All its fuel is in the wings, as on the real aircraft, so bring tanks. Both ends are the Typhoon's own fuselage: attach a Sabre and press its Match button, and the cowl runs straight into it.",
  'green', None, None, None, None, koi.TY, koi.ty_panes())
COCKPITS.update({id: early.cockpit(id, Cockpit) for id in early.DETAIL})      # Bulldog, P-12E, I-16, Hs 123 and Gladiator: radial9_shapes.py, beside the cowls of their engines
# ---- noses of jets and of the Komet: a whole nose with a closed, blunt tip (bit 'nose': no attach point in front) and one joint behind. Sections in jet_shapes.py.
# More bits for these: ('tub', d) keeps the cockpit's walls d outside the sill where the fuselage is much wider; ('bubble',) no frame between hood and rear glazing; ('dark', ((x, up), ...)) and ('port', x, up, half length, half height), near the crown ('topport', x, side, half length, half width), painted on both sides: windows and gun ports;
# ('barrel', x, x, side, up, radius); ('intake', (x, up, half height, how far out) ...); ('windmill', x, radius); ('joint', height) the rear attach point where it is not the section's middle; ('oxidizer',) the tank holds oxidizer too, 11 to 9, and fuel in the table is the liquid fuel alone
def nose(title, era, country, L, N, R, more=(), **k): body, cuts = jet.shape(N, R, L, more); return Cockpit(title, era, country, L, body, cuts=cuts, **k)
H = jet.hoop
COCKPITS['me262'] = nose('Messerschmitt Me 262 A Cockpit', 'ww2late', 'de', 6.02, jet.ME262, jet.ME262R, (3.47, 4.02, 4.9, 5.1, 5.3, 5.5, 5.75),
  sill=((3.47, .165, None), (4.02, .36, .478), (4.72, .36, .478), (4.9, .355, .485), (5.1, None, .565), (5.3, None, .645), (5.42, None, .690), (5.49, None, .715)),
  foot=(3.47, .165, None), brow=(3.86, .150, .868), arch=tuple(jet.hoop(4.02, 3.885, .36, .478, .893, 1.9)[0][i] for i in (0, 4, 8, 10, 12, 14)),
  hood=((4.02, 0, .006), H(4.25, 4.22, .362, .478, .962, 1.9), H(4.50, 4.55, .362, .478, .950, 1.9), H(4.72, 4.88, .36, .478, .898, 1.9)), tail=(4.725, 5.485),
  lines=(([(.13, -.15), (.13, .3)], 1), ([(.45, -.28), (.45, .4)], 2), ([(.45, 0), (2.38, -.03)], 1), ([(.93, -.39), (.93, .19)], 1), ([(1.5, -.47), (1.5, .6)], 2), ([(.45, .18), (1.5, .285)], 1), ([(2.38, -.54), (2.38, .7)], 2), ([(3.26, -.59), (3.26, .75)], 2), ([(3.26, .468), (3.99, .468)], 1), ([(4.02, .462), (4.9, .455), (6.02, .525)], 1),
   ([(4.88, .455), (4.88, -.60)], 2), ([(5.35, .47), (5.35, -.59)], 2), ([(5.75, .50), (5.75, -.58)], 2), ([(1.9, -.03), (1.9, -.50)], 1), ([(3.6, -.27), (4.7, .04), (5.0, .09), (5.55, .02)], 0), ([(3.6, -.30), (6.02, -.33)], 0)),
  rivets=([(1.95, .50), (1.95, 0)], [(2.8, .58), (2.8, -.55)], [(3.7, .44), (3.7, -.2)], [(4.3, .44), (4.3, 0)], [(5.1, .45), (5.1, -.3)], [(5.55, .48), (5.55, -.3)], [(5.98, .5), (5.98, -.5)], [(2.42, .1), (6.0, .15)], [(2.42, -.35), (6.0, -.36)]),
  studs=((1.55, .05), (2.33, .05), (1.55, -.10), (2.33, -.10), (2.45, .21), (3.2, .20), (4.94, .19), (5.69, .19), (3.42, -.13), (3.75, .16), (3.83, .16)), caps=((2.62, .55),),
  bits=(('nose',), ('tub', .10), ('grip',), ('topport', .91, .19, .21, .042), ('port', .89, .195, .21, .040), ('bar', ((4.05, 0, .930), (4.22, 0, .965), (4.55, 0, .953), (4.86, 0, .903)))),
  panel=3.97, eye=(4.45, .775), kg=720, fuel=1490, cost=380, tags='me262 me 262 messerschmitt schwalbe jumo 004 jet fighter german luftwaffe nose cockpit canopy pilot command', wall='grey',
  text="The whole nose of the Me 262 A: a rounded triangle that is widest at the bottom, four gun ports, and the pilot under a small framed canopy a long way back. Two armoured tanks in front of and behind the pilot hold 900 litres each. The guns are not in it, only their ports. It ends just behind the canopy; the engines, two Jumo 004s, hang under the wings.")
COCKPITS['p80'] = nose('Lockheed P-80A Shooting Star Cockpit', 'ww2late', 'us', 5.34, jet.P80, jet.P80R, (2.62, 3.1, 3.72, 4.2, 4.5, 4.66),
  sill=((2.62, .150, None), (2.86, .255, None), (3.10, .333, .668), (3.40, .380, .672), (3.72, .378, .690), (3.95, None, .722), (4.2, None, .752), (4.42, None, .772), (4.58, None, .781), (4.65, None, .785)),
  foot=(2.62, .150, None), brow=(2.985, .128, 1.000), arch=tuple(jet.hoop(3.10, 3.02, .333, .668, 1.035, 2.0)[0][i] for i in (0, 4, 8, 10, 12, 14)),
  hood=((3.10, 0, .006), H(3.38, 3.35, .383, .672, 1.075, 2.0), H(3.72, 3.72, .378, .690, 1.049, 2.1)), tail=(3.72, 4.645),
  lines=(([(.13, -.29), (.13, .3)], 1), ([(.80, -.54), (.80, .6)], 2), ([(1.70, -.63), (1.95, .1), (2.20, .9)], 2), ([(.80, -.04), (1.90, -.04)], 1), ([(2.35, .73), (2.35, .52), (3.05, .60)], 1), ([(2.35, .52), (2.25, .3)], 0), ([(3.12, .655), (3.72, .675)], 0), ([(3.72, .66), (3.72, -.66)], 2), ([(3.72, .62), (5.34, .62)], 1), ([(5.31, 1.0), (5.31, -.70)], 2), ([(4.40, .74), (4.40, .68), (4.56, .68), (4.56, .76)], 0),
   ([(.55, -.35), (2.2, -.42)], 1), ([(1.2, -.44), (1.2, -.60)], 0), ([(3.72, .10), (5.34, .10)], 1), ([(4.55, .61), (4.55, .11)], 1)),
  rivets=([(1.25, .55), (1.25, -.38)], [(2.6, .50), (2.6, .15)], [(3.2, .62), (3.2, .3)], [(4.1, .60), (4.1, .14)], [(4.95, .60), (4.95, .14)], [(3.76, .40), (5.30, .40)]),
  studs=tuple((x, .44) for x in (.85, 1.1, 1.35, 1.6, 1.85))+((.85, -.08), (1.2, -.08), (1.55, -.08), (1.80, -.08), (3.32, .20), (3.55, .20)), caps=((4.05, .70),),
  bits=(('nose',), ('tub', .12), ('grip',), ('bubble',), ('port', .42, -.30, .07, .028), ('port', .52, -.20, .08, .028), ('port', .74, -.11, .09, .028), ('dark', ((3.28, .14), (3.52, .14), (3.52, .055), (3.28, .055))),
   ('intake', (3.02, -.27, .270, .17), (3.35, -.27, .285, .215), (3.9, -.26, .28, .195), (4.5, -.23, .22, .105), (5.1, -.20, .10, .0))),
  panel=3.02, eye=(3.42, .885), kg=850, fuel=620, cost=400, tags='p80 p-80 f-80 lockheed shooting star allison j33 jet fighter american usaaf usaf nose cockpit canopy pilot command', wall='green',
  text="The whole front half of the P-80A Shooting Star: a smooth nose with ports for six heavy machine guns, a bubble canopy, an air intake on each side, and the 207 gallon tank behind the pilot. The guns are not in it, only their ports. The J33 in its P-80 tail attaches straight to its back: together they are the whole fuselage. The J33 brings its own air, so the intakes are for the looks.")
COCKPITS['meteor'] = nose('Gloster Meteor F.4 Cockpit', 'postwar', 'uk', 3.64, jet.METEOR, jet.METEORR, (1.39, 1.98, 2.55, 2.9, 3.2, 3.45, 3.6),
  sill=((1.39, .155, None), (1.98, .39, .700), (2.55, .39, .745), (2.8, None, .775), (3.05, None, .795), (3.25, None, .815), (3.42, None, .840), (3.53, None, .863), (3.58, None, .876)),
  foot=(1.39, .155, None), brow=(1.875, .150, 1.075), arch=tuple(jet.hoop(1.98, 1.925, .39, .700, 1.110, 2.2)[0][i] for i in (0, 4, 8, 10, 12, 14)),
  hood=((1.98, 0, .006), H(2.20, 2.18, .392, .717, 1.152, 2.2), H(2.40, 2.38, .392, .733, 1.140, 2.2), H(2.55, 2.53, .39, .745, 1.098, 2.2)), tail=(2.555, 3.575),
  lines=(([(.10, -.19), (.10, .3)], 1), ([(1.06, -.45), (1.06, .7)], 2), ([(.10, .115), (.5, .21), (1.06, .27)], 0), ([(.10, -.13), (.5, -.215), (1.06, -.25)], 0), ([(1.06, .285), (2.02, .285)], 1), ([(1.06, .055), (2.02, .055)], 1), ([(1.06, -.03), (2.02, -.03)], 1), ([(1.06, -.25), (2.02, -.25)], 1), ([(2.02, .69), (2.02, -.535)], 2), ([(2.02, .55), (2.62, .58), (2.62, .73)], 1), ([(3.60, 1.0), (3.60, -.55)], 2),
   ([(1.14, .57), (1.59, .62), (1.59, .46), (1.14, .43), (1.14, .57)], 0), ([(1.25, .29), (1.25, .355), (1.66, .355), (1.66, .29)], 0), ([(2.11, .13), (2.40, .13), (2.40, -.07), (2.11, -.07), (2.11, .13)], 1), ([(2.66, .59), (2.80, .59), (2.80, .49), (2.66, .49), (2.66, .59)], 0), ([(2.88, .68), (3.02, .68), (3.02, .52), (2.88, .52), (2.88, .68)], 0), ([(3.08, .68), (3.21, .68), (3.21, .53), (3.08, .53), (3.08, .68)], 0), ([(2.62, .46), (3.60, .50)], 1), ([(.30, -.28), (1.68, -.49)], 0)),
  rivets=([(.55, .36), (.55, -.32)], [(1.55, .40), (1.55, -.48)], [(2.05, -.30), (3.55, -.30)], [(2.60, .40), (2.60, -.50)], [(3.15, .40), (3.15, -.50)], [(2.05, .38), (3.55, .40)]),
  studs=((1.80, .47), (2.39, .37), (1.12, .24), (1.96, .24), (1.12, .015), (1.96, .015), (1.12, -.21), (1.96, -.21)), caps=(),
  bits=(('nose',), ('tub', .06), ('port', 1.09, .185, .17, .032), ('port', 1.10, -.13, .18, .034)),
  panel=1.94, eye=(2.31, .950), kg=700, fuel=0, cost=330, tags='gloster meteor f.4 derwent welland jet fighter british raf nose cockpit canopy pilot command', wall='green',
  text="The whole nose of the Gloster Meteor F.4: a short, blunt nose with two cannon ports on each side, a windscreen of thick flat panes, a sliding hood and a clear fairing over the ammunition bay behind it. The cannons are not in it, only their ports. The fuel sits in the fuselage behind, so this part carries none. It ends where the centre section begins; the two Derwents belong in the wings.")
COCKPITS['p59'] = nose('Bell P-59A Airacomet Cockpit', 'ww2late', 'us', 4.92, jet.P59, (), (2.65, 2.8, 3.0, 3.27, 4.12, 4.4),
  sill=((2.65, .120, None), (2.80, .270, .560), (3.0, .375, .500), (3.27, .424, .475), (4.12, .420, .485)),
  foot=(2.65, .120, None), brow=(3.17, .118, .962), arch=tuple(jet.hoop(3.27, 3.24, .424, .475, 1.000, 2.0)[0][i] for i in (0, 4, 8, 10, 12, 14)), curve=(2.80, 3.0),
  hood=((3.27, 0, .006), H(3.67, 3.67, .426, .478, 1.005, 2.0), H(3.98, 3.98, .424, .482, .995, 2.0), H(4.12, 4.12, .420, .485, .940, 2.1)), tail=None,
  lines=(([(.43, -.36), (.43, .4)], 2), ([(.93, -.54), (.93, .6)], 2), ([(1.46, -.68), (1.46, .7)], 2), ([(2.51, -.795), (2.51, .8)], 2), ([(.43, -.155), (2.95, -.19)], 1), ([(2.51, .48), (2.18, -.13), (2.05, -.185), (2.03, -.70)], 1), ([(.53, .21), (.77, .21), (.77, .05), (.53, .05), (.53, .21)], 0), ([(.47, -.225), (.68, -.225), (.68, -.42), (.47, -.35), (.47, -.225)], 0), ([(1.77, -.52), (1.77, -.68), (2.03, -.71)], 0), ([(1.77, -.52), (2.03, -.55)], 0), ([(.75, -.50), (2.18, -.735)], 0),
   ([(4.17, 1.1), (4.17, .49)], 1), ([(4.88, 1.1), (4.88, -.80)], 2), ([(3.27, .46), (4.17, .465)], 1), ([(3.67, .45), (3.67, -.80)], 2), ([(4.3, .45), (4.3, -.80)], 1), ([(2.7, .2), (4.92, .25)], 1)),
  rivets=([(1.2, .48), (1.2, -.6)], [(1.75, .57), (1.75, -.15)], [(2.25, .62), (2.25, .1)], [(3.1, .42), (3.1, -.75)], [(4.55, .50), (4.55, -.78)], [(2.55, -.45), (4.85, -.45)], [(4.2, .905), (4.86, .885)]),
  studs=((2.38, .06), (2.38, -.03), (.48, .13), (.82, .13)), caps=(),
  bits=(('nose',), ('tub', .03), ('grip',), ('spine',), ('dark', ((4.215, .56), (4.215, .84), (4.23, .855), (4.72, .845), (4.80, .82), (4.83, .77), (4.80, .725), (4.72, .695), (4.235, .55))),
   ('barrel', -.13, .30, -.24, .05, .026), ('barrel', .05, .30, .14, .095, .016), ('barrel', .04, .30, .035, .165, .016), ('barrel', .30, .62, .245, .165, .016), ('bar', H(3.67, 3.67, .426, .478, 1.005, 2.0)[0]), ('bar', ((3.27, .300, .850), (3.67, .300, .855), (4.10, .285, .820)))),
  panel=3.20, eye=(3.66, .800), kg=720, fuel=0, cost=320, tags='p59 p-59 bell airacomet general electric j31 i-16 jet fighter american usaaf nose cockpit canopy pilot command', wall='green',
  text="The whole nose of the P-59A Airacomet, America's first jet fighter: a tall egg of a fuselage with a framed hood and a small window behind it on each side. The muzzles of a 37 mm cannon and three heavy machine guns stick out of the nose, but only the muzzles: they do not shoot. The fuel sits in the wings, so this part carries none. It ends behind the canopy; two J31s go under the wing roots, one on each side.")
_X = ((.72, .035, .423), (.80, .165, .520), (.90, .230, .585), (1.02, .285, .640), (1.22, .345, .715), (1.45, .388, .772), (1.70, .412, .803), (1.90, .424, .811), (2.02, .428, .812))
COCKPITS['me163'] = nose('Messerschmitt Me 163 B Komet Cockpit', 'ww2late', 'de', 3.41, jet.ME163, jet.ME163R, (.71, .8, 1.02, 1.22, 1.45, 1.83, 2.03, 2.43),
  sill=((.71, .030, None), *((x, y, .420) for x, y, _ in _X[1:]), (2.03, .430, .420)), foot=(.72, .045, .42), brow=None, arch=None,
  hood=((2.02, tuple(q[1:] for q in H(2.02, 2.02, .428, .420, .812, 2.2)[0])),), tail=None,
  panes=((*(H(x+.0, x, y, .420, c, 2.2)[0] for x, y, c in _X), (.020, .030, .026, 0), True, 'across', 24),),
  lines=(([(.25, -.19), (.25, .3)], 1), ([(.71, -.41), (.71, .42)], 2), ([(1.13, .41), (1.13, -.53)], 2), ([(1.7, .41), (2.03, .41)], 0), ([(2.03, .95), (2.03, -.60)], 2), ([(2.43, .9), (2.43, .39)], 2), ([(2.03, .40), (3.41, .33)], 1), ([(2.86, .9), (2.86, .37)], 2), ([(3.28, .8), (3.28, -.56)], 2), ([(1.13, -.44), (3.41, -.42)], 1), ([(2.47, -.44), (2.47, -.59)], 1),
   ([(3.41, -.18), (2.3, -.26), (1.7, -.19), (1.42, -.08), (1.36, .02), (1.42, .14), (1.7, .27), (2.1, .31), (2.6, .28), (3.41, .15)], 0)),
  rivets=([(.45, .29), (.45, -.29)], [(1.4, .40), (1.4, .2)], [(2.2, .38), (2.2, .32)], [(2.65, .72), (2.65, .40)], [(3.05, .62), (3.05, .37)]),
  studs=((1.21, -.37), (1.57, -.37), (2.52, .43), (2.80, .43), (2.95, .42), (3.22, .42), (2.75, .33)), caps=((2.25, .74), (1.57, -.36)),
  bits=(('nose',), ('oxidizer',), ('joint', 0), ('grip',), ('spine',), ('windmill', .055, .185), ('port', 1.70, .04, .10, .030), ('dark', ((2.075, .45), (2.075, .735), (2.10, .755), (2.20, .72), (2.32, .62), (2.385, .50), (2.375, .455), (2.35, .44), (2.09, .435))),
   ('keel', (.86, .10, .05, -.50), (.93, .16, .08, -.575), (1.10, .24, .11, -.665), (1.35, .30, .125, -.77), (1.65, .31, .130, -.825), (2.20, .31, .130, -.850), (2.70, .30, .125, -.865), (2.88, .27, .115, -.805), (3.15, .20, .09, -.742), (3.40, .15, .083, -.701))),
  panel=1.09, eye=(1.66, .650), kg=480, fuel=608, cost=330, tags='me163 me 163 messerschmitt komet walter hwk 109-509 rocket fighter interceptor german luftwaffe nose cockpit canopy pilot command', wall='grey',
  text="The whole front of the Me 163 B Komet: a barrel with a clear blown hood, a little propeller on the nose that drives the generator, and the landing skid's housing under the belly. The great tank right behind the seat holds 1.35 tonnes of propellant, liquid fuel and oxidizer in the right mixture for the rocket. An HWK 109-509 with its Komet tail attaches straight to its back.")
COCKPITS.update(jets50_nose.noses(Cockpit))
# Sea Fury FB.11: everything off Jumpei Temma's sheets (seafury_shape.py). Height 0 is the Centaurus' propeller line at the firewall, 2.84 behind the spinner's tip; the hood runs out to a point on the spine.
COCKPITS['seafury'] = Cockpit('Hawker Sea Fury Cockpit', 'ww2late', 'uk', fury.L, fury.BODY, fury.SILL,
  (1.04, .0915, None), (1.373, .130, 1.172), fury.ARCH, fury.HOOD, None, fury.LINES, fury.RIVETS, fury.STUDS, ((.24, .84), (.51, .86)), (('mirror',), ('armour', 2.10)), 1.24, (1.80, 1.00), 330, 317, 270,
  'sea fury hawker centaurus fleet air arm royal navy fighter british cockpit canopy pilot command',
  "The pilot's office of the Sea Fury: a flat armoured windscreen and a blown bubble hood, set high on a hump so that the pilot can look down over the big engine onto a carrier's deck. The main fuel tank sits between the engine and the instrument panel, as on the real aircraft. Both ends are the Sea Fury's own deep fuselage: attach a Centaurus, press its Match button, and the cowl runs straight into it.",
  'green', fury.REAL, curve=(1.10, 1.20))
COCKPITS['beaufighter'] = Cockpit('Bristol Beaufighter Cockpit', 'ww2late', 'uk', beau.L, beau.BODY, beau.SILL,
  (1.22, .170, .841), (1.66, .170, 1.236), ((1.66, .565, .645), (1.66, .365, 1.05), (1.66, .170, 1.236), (1.66, 0, 1.270)), beau.HOOD, None, beau.LINES, beau.RIVETS, beau.STUDS, (), (('nose',), ('spine',)), 1.40, (1.92, 1.00), 420, 0, 300,
  'beaufighter beau bristol hercules raf coastal command night fighter strike twin nose british cockpit canopy pilot command',
  "The whole nose of the Beaufighter, blunt and closed, with the pilot high up behind a flat armoured windscreen and a roomy glazed cabin. It has no engine in front of it: the two big Hercules hang on the wings beside it, a little ahead of the pilot. Put a wide fuselage behind it, and guns under its floor, where the real aircraft carried four cannons.",
  'green', panes=beau.PANES)
PARTS = list(COCKPITS)
# Places on the pictures, four a picture, fixed for all planned cockpits: never reorder. Aircraft made at the same time stand on different pictures, so their threads don't overwrite each other's paint.
PLACES = 'spitfire f4f camel p80  bf109g la5fn dr1 me262  p40e a6m2 spad13 ki43  yak9 cr42 nieuport17 d520  meteor kikka tu95 p59'
PLACES += '  me163 mig15 f86d hunter  fw190 f4u typhoon sbd  p51 albatros dh4 bristolf2b  bulldog p12e i16 hs123  gladiator he51 hurricane fury  ju87 il2 seafury beaufighter'      # reserved for the KoI batches (2026-12-28); a cockpit under another id goes at the end
PLACES = PLACES.split()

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
# Albatros D.Va, DH-4, Bristol F.2B: shapes in ww1_shape.py, which their engines' cowls use too. Height 0 is the middle of each engine's flat end; x = 0 is its joint.
def lines_at(J, zero, L): return tuple(([(round(x-J, 4), round(z-zero, 4)) for x, z in p], r) for p, r in L)
def shield(A, zero, x0, half, x1, top, h1):
    """Small windscreen standing on the deck: foot from the middle to `half` at x0, upper edge at x1, `top` up."""
    J = A.JOINT; C = ww1.cuts(A, (x0,), zero, sharp=True)[0][1] if A is not ww1.albatros else ww1.cuts(A, (x0,), zero, opening=False)[0][1]; z = lambda y: on_cut(C, find(C, y, 0))[1]-.004
    return ((tuple((x0-J, half*i, z(half*i)) for i in (1, .5, 0)), ((x1-J, h1, top-zero-.012), (x1-J, h1*.5, top-zero-.003), (x1-J, 0, top-zero)), (.010, .012, .012, 0), True, 'across'),)
def wood_dials(*more): return (('rpm', -.15, -.115, .055), ('compass', 0, -.085, .05), ('altimeter', .15, -.115, .055))+more
COCKPITS['albatros'] = Cockpit('Albatros D.Va Cockpit', 'ww1', 'de', 1.74, ww1.body(ww1.ALBATROS, (1.98, 2.43, 2.80, 3.13, 3.42, 3.72), 1.98),
  ww1.sill(1.98, -.12, ((2.425, .012, None), (2.428, .08, None), (2.436, .150, None), (2.452, None, .585), (2.475, None, .535), (2.51, None, .488), (2.55, None, .448), (2.60, None, .413), (2.66, None, .385), (2.73, None, .369), (2.80, None, .365), (2.87, None, .372), (2.94, None, .390), (3.00, None, .418), (3.05, None, .456), (3.085, None, .498), (3.11, .165, None), (3.123, .09, None), (3.13, .012, None))),
  (.40, .15, None), None, None, ((1.15, ()),), None,
  lines_at(1.98, -.12, (([(1.98, .253), (2.30, .270), (3.00, .270), (3.72, .262)], 2), ([(1.98, -.39), (2.50, -.40), (3.20, -.38), (3.72, -.355)], 2), ([(2.43, .270), (2.43, -.58)], 2), ([(3.18, .270), (3.18, -.52)], 2), ([(3.18, .270), (3.18, .57)], 1), ([(2.05, .28), (2.05, .60)], 1))),
  ([(.012, .70), (.012, -.44)], [(1.725, .60), (1.725, -.33)]), tuple((x, .44) for x in (.12, .24, .36)), (), (('step', ((.93, -.29, -.36), (.93, -.31, -.50), (1.06, -.31, -.49), (1.06, -.28, -.35))),), .40, (.80, .865), 120, 0, 140,
  'albatros d.v d.va d5 d5a mercedes fighter biplane shark german luftstreitkraefte jasta wwi great war open cockpit windscreen pilot command',
  "The pilot's office of the Albatros D.Va: a leather rim, a small windscreen and a plywood shell as smooth as a fish. The real one kept its fuel behind the engine, so bring a tank. Both ends are the Albatros's own oval fuselage: attach a Mercedes D.IIIa, press its Match button, and the spinner, the cowl and the cockpit make one line.",
  'wood', cuts=ww1.ALBATROS, panes=shield(ww1.albatros, -.12, 2.355, .125, 2.415, .752, .085),
  pit=dict(roll=.018, sight=None, cover=True, board='wood', stick=.30, dials=wood_dials(('fuel', .02, -.205, .040), ('oilpress', .185, -.225, .034), ('switches', -.17, -.08, -.255, -.205))))
COCKPITS['dh4'] = Cockpit('Airco DH-4 Two-Seat Cockpit', 'ww1', 'us', 3.16, ww1.body(ww1.DH4, (2.05, 2.885, 3.96, 4.10, 4.52, 4.93, 5.21), 2.05),
  ww1.sill(2.05, .14, ((2.25, .012, None), (2.254, .09, None), (2.265, .165, None), (2.285, None, .665), (2.32, None, .615), (2.36, None, .570), (2.41, None, .520), (2.47, None, .473), (2.54, None, .445), (2.61, None, .438), (2.68, None, .452), (2.74, None, .485), (2.79, None, .535), (2.825, None, .592), (2.85, None, .645), (2.866, None, .690), (2.876, .13, None), (2.882, .07, None), (2.885, .012, None))),
  (.17, .165, None), None, None, ((.835, ()),), None,
  lines_at(2.05, .14, (([(2.05, .385), (4.00, .385), (4.90, .360), (5.21, .350)], 2), ([(2.05, -.42), (2.50, -.445), (3.00, -.445), (3.60, -.42), (4.0, -.395), (4.5, -.35), (5.21, -.29)], 1), ([(2.51, .385), (2.51, -.50)], 2), ([(2.93, .385), (2.93, -.50)], 1), ([(3.62, .385), (3.62, -.47)], 2), ([(4.31, .375), (4.31, -.42)], 1), ([(4.88, .36), (4.88, -.37)], 1),
   ([(2.95, .385), (2.95, .74)], 1), ([(3.60, .385), (3.60, .74)], 2), ([(3.90, .385), (3.90, .74)], 1), ([(4.96, .36), (4.96, .58)], 1), ([(2.62, -.10), (2.78, -.10), (2.78, -.22), (2.62, -.22), (2.62, -.10)], 0))),
  ([(.015, .58), (.015, -.59)], [(3.145, .40), (3.145, -.46)]), tuple((x, .275) for x in (.10, .26, .60, .74)), ((1.20, .52),), (('step', ((1.90, -.33, -.55), (1.90, -.35, -.68), (2.03, -.35, -.67), (2.03, -.33, -.54))),), .115, (.545, .745), 210, 180, 230,
  'airco dh-4 dh.4 de havilland liberty two seat bomber reconnaissance biplane american army air service aef wwi great war open cockpit gunner observer scarff ring pilot command',
  "The two cockpits of the American DH-4: the pilot up front, the observer far behind under a gun ring, and the main fuel tank between them. That is why the crew had to shout, and why the aircraft got its unkind nickname. The ring takes any gun you attach to it; turn it to face the tail. Both ends are the DH-4's own fuselage: attach a Liberty L-12, press its Match button, and the tall cowl runs straight into it.",
  'wood', cuts=ww1.DH4, panes=shield(ww1.dh4, .14, 2.165, .150, 2.225, .868, .115),
  pit=dict(roll=.018, sight=None, cover=True, board='wood', keep=(14,), dials=wood_dials(('airspeed', .02, -.210, .05), ('temp', .185, -.235, .034), ('oilpress', -.185, -.235, .034), ('switches', -.13, -.05, -.250, -.200), ('card', -.055, 0, -.330, -.275)),
   rest=((.880, .125, .722), (1.05, .110, .700), (1.25, .080, .668), (1.45, .035, .630)), second=dict(sill=ww1.hole(2.05, 4.185, 4.865, .335), ring=(2.475, .462, .342, .405, .048), eye=(2.44, .80), deck=2.0, drums=((2.62, .16, 1), (2.62, .16, -1), (2.40, .16, 1)))))
COCKPITS['bristolf2b'] = Cockpit('Bristol F.2B Two-Seat Cockpit', 'ww1', 'uk', 2.15, ww1.body(ww1.BRISTOL, (2.15, 2.42, 2.72, 2.76, 3.0, 3.83, 4.30), 2.15),
  ww1.sill(2.15, .12, ((2.42, .012, None), (2.423, .09, None), (2.430, .165, None), (2.445, None, .625), (2.465, None, .580), (2.49, None, .535), (2.52, None, .498), (2.56, None, .460), (2.60, None, .436), (2.65, None, .414), (2.70, None, .402), (2.72, None, .400), (2.742, .350, .409), (2.765, .318, None), (2.80, .288, None), (2.84, .268, None), (2.88, .252, None), (2.92, .230, None), (2.95, .195, None), (2.97, .140, None), (2.981, .080, None), (2.985, .012, None))),
  (.18, .165, None), None, None, ((.835, ()),), None,
  lines_at(2.15, .12, (([(2.15, .15), (2.50, .29), (2.72, .355), (3.00, .43), (3.83, .43), (4.30, .405)], 2), ([(2.15, -.395), (4.0, -.40), (4.30, -.392)], 1), ([(2.40, .25), (2.40, -.45)], 2), ([(2.985, .42), (2.94, -.45)], 1), ([(3.83, .43), (3.90, -.45)], 1), ([(4.27, .40), (4.27, -.44)], 1), ([(2.40, .25), (2.40, .66)], 1), ([(2.20, .18), (2.20, .66)], 0))),
  ([(.015, .50), (.015, -.55)], [(2.135, .27), (2.135, -.54)]), tuple((x, .30) for x in (.08, .19)), (), (('step', ((.98, -.33, -.56), (.98, -.35, -.68), (1.11, -.35, -.68), (1.11, -.33, -.56))),), .175, (.550, .725), 170, 125, 220,
  'bristol f.2b fighter brisfit falcon rolls-royce two seat fighter biplane british rfc raf wwi great war open cockpit gunner observer scarff ring pilot command',
  "The two cockpits of the Bristol Fighter: pilot and observer sit back to back, so close that a nudge is enough to give an order. The observer has a gun ring that takes any gun you attach to it; turn it to face the tail. The main fuel tank sits between the engine and the pilot's feet. Both ends are the Bristol's own fuselage: attach a Falcon III, press its Match button, and the tall cowl runs straight into it.",
  'wood', cuts=ww1.BRISTOL, panes=shield(ww1.bristol, .12, 2.335, .140, 2.395, .805, .105),
  pit=dict(roll=.018, sight=None, cover=True, board='wood', keep=(14,), dials=wood_dials(('airspeed', .02, -.210, .05), ('oilpress', .185, -.235, .034), ('clock', -.185, -.235, .034), ('switches', -.13, -.05, -.250, -.200)),
   second=dict(sill=ww1.hole(2.15, 3.095, 3.745, .325), ring=(1.27, .352, .334, .400, .048), eye=(1.29, .66), deck=.59, drums=((1.14, .10, 1), (1.36, .10, 1), (1.36, .10, -1)))))
import koi_v12_cockpits                                 # Il-2, Hurricane, Ju 87, He 51, Fury
COCKPITS.update(koi_v12_cockpits.entries(Cockpit))
import us_cockpits                                      # SBD Dauntless, P-51D
COCKPITS.update(us_cockpits.entries(Cockpit))
PARTS = list(COCKPITS)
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
def second(k): return (k.pit or {}).get('second')
def aft(k): q = next((q for q in k.bits if q[0] == 'gunner'), None); return second(k)['eye'] if second(k) else q[1:3] if q else None      # eyes of whoever sits behind the pilot and looks back, in a cockpit of their own or under the same hood
def rim_at(k, x):
    """The rim that counts at x: the pilot's, or the gunner's from halfway between the two openings."""
    q = second(k); return q['sill'] if q and x > (k.sill[-1][0]+q['sill'][0][0])/2 else k.sill
EDGES = {}
def edge(k, x):
    if (id(k), x) not in EDGES: EDGES[id(k), x] = edge_(k, x)      # asked for thousands of times
    return EDGES[id(k), x]
def edge_(k, x):
    """(half width, up) of the opening's edge; before and behind the opening the point of the skin that carries on from it."""
    s = rim_at(k, x); pts = [(a, on_cut(cut_at(k, a), find(cut_at(k, a), z, 1))[0] if y is None else y, upat(k, a, y) if z is None else z) for a, y, z in s]
    if k.window and x >= s[-1][0]-1e-9: return sideat(k, x, pane_at(k, x)[0])
    if x < s[0][0]-1e-9 and ('nose',) in k.bits: y = pts[0][1]*lerp(k.body, x)[0]/lerp(k.body, s[0][0])[0]; return y, upat(k, x, y)      # towards a pointed nose the lines close in
    if x <= s[0][0]+1e-9 or x >= s[-1][0]-1e-9: y = pts[0 if x <= s[0][0]+1e-9 else -1][1]; return y, upat(k, x, y)
    if not k.real and any(p[2] is None and q[2] is None and p[0] <= x <= q[0] for p, q in zip(s, s[1:])): y = lerp(pts, x)[0]; return y, upat(k, x, y)      # between two points on the skin it stays on the skin
    return lerp(pts, x)
def opened(k, x): s = rim_at(k, x); return s[0][0]+1e-6 < x < s[-1][0]-1e-6
def outline(k, x, grow=0.):
    """The section at x as (side, up): from the belly over the right side to the sill, then on to the crown (as if there were no opening). grow moves it outwards."""
    if k.cuts:                                                                             # the lower corner stays a corner; above it the points are spread evenly up to the sill
        p = cut_at(k, x); e = edge(k, x); u = find(p, e[1], 1); T_ = [i if i <= 4 else 4+(u-4)*(i-4)/(NS-4) for i in range(NS)]
        for c in (k.pit or {}).get('keep', ()):
            if c < u-.6 or not second(k): T_[min(range(5, NS), key=lambda i: abs(T_[i]-c))] = c
        q = [on_cut(p, i) for i in T_]+[e]+[on_cut(p, u+(len(p)-1-u)*i/NT) for i in range(1, NT+1)]; o = []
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
    if k.mouth is not None: xs = {x for x in xs if x > .75}; own = {s[0] for s in k.cuts}; return sorted(own|{x for x in xs if all(abs(x-q) > .03 for q in own)}|{s[0] for s in k.sill})
    more = {s[0] for s in second(k)['sill']} if second(k) else set(); xs |= more
    xs = sorted(xs); return [x for i, x in enumerate(xs) if i == 0 or x-xs[i-1] > .012 or x in more|{s[0] for s in k.sill}|{s[0] for s in (k.window[0] if k.window else ())}|{k.L}]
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
    """One framed piece of glazing through curves of points (vectors, all in the same direction). margins = frame widths at the first curve, the last curve, the curves' beginnings and their ends, metres; below 0 = no frame at that curve.
    fr takes the frame (raised, with edges, seen from both sides), gl the glass."""
    a, b, lo, hi = margins; n = len(curves); W = lambda c: max(1e-6, sum((p-q).length for p, q in zip(c, c[1:])))
    rows = [resample(c, [0]+[lo/W(c)*(1-t)+(1-hi/W(c))*t for t in (i/steps for i in range(steps+1))]+[1]) for c in curves]
    def between(c, d, w): return [p.lerp(q, min(.42, max(0, w)/max(1e-6, (p-q).length))) for p, q in zip(c, d)]
    G = [rows[0], between(rows[0], rows[1], a)]+rows[1:-1]+[between(rows[-1], rows[-2], b), rows[-1]]; I, J = len(G), len(G[0]); N = []
    for i in range(I):
        N.append([])
        for j in range(J):
            u = G[min(i+1, I-1)][j]-G[max(i-1, 0)][j]; v = G[i][min(j+1, J-1)]-G[i][max(j-1, 0)]; m = u.cross(v); m = m.normalized() if m.length > 1e-9 else V((0, -1, 0)); N[i].append(m if m.dot(G[i][j]-centre) > 0 else -m)
    isfr = lambda i, j: solid or i == 0 and a >= 0 or i == I-2 and b >= 0 or j in (0, J-2); mid = lambda q: sum(q, V((0, 0, 0)))/len(q); U = ((.1, .1), (.9, .1), (.9, .9), (.1, .9))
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
        steps = None
        if isinstance(p[-1], int): *p, steps = p         # faces along each curve
        *C, m, glass, how = p; c = [[b.at(*q) for q in w] for w in C]; mid = b.at((C[0][0][0]+C[-1][0][0])/2, 0, .25)
        if how in ('across', 'top'): pane(fr, gl if glass else None, inn, [full(w) for w in c], (m[0], m[1], m[2], m[2]), mid, sw, 2*steps if steps else 6, solid=not glass)
        else: [pane(fr, gl if glass else None, inn, [[V((e*q.x, q.y, q.z)) for q in w] for w in c], m, mid, sw, steps or 2, solid=not glass) for e in (1, -1)]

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

def blisters(k, id, b, x0, x1, side, half, high):
    n, m_ = 12, 10; wide = lambda t: min(1, max(0, math.sin(math.pi*t**.62)))**.7
    def P(i, j, m):
        t = i/n; q = -1+2*j/m_; w = wide(t); x = x0+(x1-x0)*t; y = side+half*w*q; z = upat(k, x, y); e = .004; s = (upat(k, x, y+e)-upat(k, x, y-e))/(2*e); r = math.hypot(1, s); h = high*w*(1-q*q)-.003
        return b.at(x, m*(y-s/r*h), z+h/r)
    for m in (1, -1):
        for i in range(n):
            for j in range(m_): q = [P(i, j, m), P(i+1, j, m), P(i+1, j+1, m), P(i, j+1, m)]; b.face(q, [uv(id, 'plain', .1+.8*(i+e)/n, .1+.8*(j+d)/m_) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((m*.5, -.8, 0)))

def canopy(k, id, fr, gl, off):
    if k.panes or k.pit: return flat_panes(k, id, fr, gl, off)
    sw = lambda u, v: uv(id, 'plain', u, v); b = fr; mir = lambda c: [V((-p.x, p.y, p.z)) for p in c]
    fx, fy, fz = k.foot; fz = edge(k, fx)[1] if fz is None else fz; bx, by, bz = k.brow; A = [b.at(*p) for p in k.arch]; C = b.at(k.arch[0][0], 0, .30)
    inn = (off, k.wall); F0, F1 = b.at(fx, fy, fz+.004), b.at(bx, by, bz); L0, L1 = mir([F0])[0], mir([F1])[0]
    mid = [b.at(fx, 0, max(fz, upat(k, fx, 0))+.004)] if ('nose',) in k.bits else []                                                         # a jet's skin is so round that the pane's foot has to rise to the middle
    pane(fr, gl, inn, [[F0, *mid, L0], [F1, *([(F1+L1)/2] if mid else []), L1]], (.045, .030, .026, .026), C, sw, 2)                                                            # flat front pane
    top = [b.at(*p) for p in k.crest or ()]; bend = []
    for x in k.curve or ():                                                                                                                 # from the sill up to the front pane's edge
        t = min(1, (x-fx)/(bx-fx)); y, z = edge(k, x); p, q = b.at(x, y*.995, z-.005), F0.lerp(F1, t); r = resample(A[:3], (0, .5, 1)); u = min(1, max(0, (x-fx)/(k.arch[0][0]-fx))); bulge = (r[1]-(r[0]+r[2])/2)*u; bend.append([p, (p+q)/2+bulge, q])
    for m in (lambda c: c, mir): pane(fr, gl, inn, [m([F0, F1])]*(not bend)+[m(c) for c in bend]+[m(resample(A[:3], (0, .5, 1)))], (.012, .034, .030, .020), C, sw, 3)         # side panes, from the front pane to the hoop
    if top: pane(fr, gl, inn, [[F1, *top, *mir(top[-2::-1]), L1], full(A[2:])], (.016, .020, .016, .016), C, sw, 10); pane(fr, gl, inn, [[F1, L1], [F1, *top, *mir(top[-2::-1]), L1]], (.012, .018, .012, .012), C, sw, 10)
    else: glass = ('glassbrow',) in k.bits; pane(fr, gl if glass else None, inn, [[F1, L1], full(A[2:])], (.026, .030, .022, .022) if glass else (.01, .01, .01, .01), C, sw, 5, solid=not glass)                                                 # metal brow
    H = [resample(full(hoop(b, k, h)), [i/48 for i in range(49)]) for h in k.hood]; D = b.at((k.hood[0][0]+rear(k))/2, 0, k.arch[0][2]+.1)
    M_ = []
    for p, q in zip(H, H[1:]): M_ += [p, [(u+v)/2 for u, v in zip(p, q)]] if (p[0]-q[0]).length > .2 else [p]
    one = ('bubble',) in k.bits; pane(fr, gl, inn, M_+[H[-1]], (.024, -1 if one else .034, .030, .030), D, sw, 2*NH)
    if k.tail:
        x0, x1 = k.tail; T = []
        for x in sorted({x0, (x0+x1)/2, x1, *(q[0] for q in k.sill if x0+.01 < q[0] < x1)}): p = outline(k, x)[NS:]; s = max(0, p[0][1]); T.append(full([b.at(x, y, z) for y, z in tail_curve(k, x)]) if ('nose',) not in k.bits else full(leaning(k, b, x)))
        pane(fr, gl, inn, T, (-1 if one else .022, .030, .030, .030), b.at((x0+x1)/2, 0, .3), sw, 2*NH, thick=.006)
def leaning(k, b, x):
    """A curve of the rear glazing of a jet: it leans as the hood's last hoop does and straightens up towards its end."""
    x0, x1 = k.tail; h = k.hood[-1][0]; lean = (h[-1][0]-h[0][0])*(1-(x-x0)/(x1-x0)) if isinstance(h, tuple) else 0; p = tail_curve(k, x); z0, c = p[0][1], p[-1][1]; o = []
    for i, (y, z) in enumerate(p): q = min(x1, x+lean*((z-z0)/max(1e-6, c-z0))**1.2); y, z = tail_curve(k, q)[i] if i else (y, z); o.append(b.at(q, y, z))
    return o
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
    if 'shield' in p:                                    # a plate closes the arch
        A = both(list(p['arch'])); fr.sheet(sw, A, (-1, 0, .2)); off.sheet(S('leather'), [(x+p['shield'], y, z) for x, y, z in A], (1, 0, 0))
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
def collar(k, id, fr, off, skin_at, apart=0.):
    """Closes the slit between the hood's last hoop and the spine; skin_at takes a point of the hoop to the skin. apart = distance between its outer and inner side."""
    sw = lambda u, v: uv(id, 'plain', u, v); H = hoop(fr, k, k.hood[-1]); inn = lambda u, v: office(k.wall, .1+.15*u, .1+.14*v); G = [skin_at(p) for p in H]
    for m in (1, -1):
        for p, q, u, v in zip(H, H[1:], G[1:], G):
            f = [V((m*c.x, c.y, c.z)) for c in (p, q, u, v)]; fr.face(f, [sw(.1, .1), sw(.9, .1), sw(.9, .9), sw(.1, .9)], V((0, 0, -1))); off.face([p+V((0, 0, apart)) for p in f], [inn(.1, .1), inn(.9, .1), inn(.9, .9), inn(.1, .9)], V((0, 0, 1)))
def spine(k, id, fr, off):
    """The solid spine's front: a wall across it just behind the sill's end, which the pilot sees behind the head rest."""
    x1 = k.sill[-1][0]; up = outline(k, x1)[NS:]; H = [(h.x, -h.y) for h in hoop(fr, k, k.hood[-1])]; T = lengths(H); S_ = lengths(up)
    def skin_at(p): d = min(range(len(H)), key=lambda i: math.dist(H[i], (p.x, -p.y))); t = T[d]/T[-1]*S_[-1]; i = min((j for j in range(NT) if S_[j+1] >= t-1e-9), default=NT-1); f = (t-S_[i])/max(1e-9, S_[i+1]-S_[i]); return fr.at(x1+.004, up[i][0]+(up[i+1][0]-up[i][0])*f, up[i][1]+(up[i+1][1]-up[i][1])*f-.004)
    collar(k, id, fr, off, skin_at, .003); w = lambda u, v: office(k.wall, u, v); off.sheet(w, [(x1+.003, y, z-.001) for y, z in up+[(-y, z) for y, z in up[-2::-1]]], (-1, 0, 0))
def keel(k, id, fr, I):
    """Closed fairing under the belly: a trough with rounded lower corners, blunt in front, running out into the belly behind."""
    def ring(x, a, c, z):
        o = outline(k, x); b = o[0][1]; top = b+.035
        if ('nose',) in k.bits: top = next((p[1]+(q[1]-p[1])*(a-p[0])/(q[0]-p[0]) for p, q in zip(o, o[1:]) if p[0] <= a < q[0]), b)+.03       # a wide housing meets a round belly well above its lowest line
        p = [(a, top), (a-.25*(a-c), b+(z-b)*.45), (c+.25*(a-c), b+(z-b)*.90), (c, z)]
        return [fr.at(x, y, u) for y, u in p+[(-y, u) for y, u in p[::-1]]]
    R = [ring(*q) for q in I]; n = len(R[0]); sw = lambda u, v: uv(id, 'plain', u, v)
    for i in range(len(R)-1):
        for j in range(n-1): q = [R[i][j], R[i+1][j], R[i+1][j+1], R[i][j+1]]; c = sum(q, V((0, 0, 0)))/4; fr.face(q, [sw(.1+.8*(i+e)/len(R), .1+.8*(j+d)/n) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((c.x, c.y-fr.at(0, 0, I[4][3]+.14 if ('nose',) not in k.bits else (outline(k, I[i][0])[0][1]+.06+I[i][3])/2).y, 0)))
    fr.face(R[0], [sw(.1+.8*j/n, .5) for j in range(n)], V((0, 0, 1)))
    if ('nose',) in k.bits: fr.face(R[-1], [sw(.1+.8*j/n, .5) for j in range(n)], V((0, 0, -1)))
def mouth(k, id, b, fr):
    """Air intake of a nose: rounded lip, dark duct and what stands in it."""
    q = k.mouth; x0 = q['lip']; x1 = x0+q['back']; ring = lambda p: p+[(-y, z) for y, z in p[-2:0:-1]]; P = lambda n: (lambda u, v: uv(id, n, u, v))
    def shrunk(p, d): n = len(p); return [(y-d*(p[(i+1) % n][1]-p[i-1][1])/max(1e-9, math.dist(p[(i+1) % n], p[i-1])), z+d*(p[(i+1) % n][0]-p[i-1][0])/max(1e-9, math.dist(p[(i+1) % n], p[i-1]))) for i, (y, z) in enumerate(p)]
    def strip(x, A, u, C, sw, inwards, front=0.):
        n = len(A)
        for i in range(n):
            j = (i+1) % n; f = [b.at(x, *A[i]), b.at(u, *C[i]), b.at(u, *C[j]), b.at(x, *A[j])]; o = V((A[i][0]+A[j][0], -(A[i][1]+A[j][1]-2*mid), 0))*(-1 if inwards else 1); fr.face(f, [sw(.1+.8*(i+e)/n, .1+.8*d) for e, d in ((0, 0), (0, 1), (1, 1), (1, 0))], o.normalized()*(1-front)+V((0, 0, front)))
    if 'inner' in q:
        A = ring(outline(k, x0)); mid = (max(z for _, z in A)+min(z for _, z in A))/2; r = [(math.hypot(y, z-mid), y, z-mid) for y, z in A]; at = lambda s: [(y/h*s, mid+z/h*s) for h, y, z in r]; R = q['inner']; w = sum(h for h, *_ in r)/len(r)
        S = [(x0, A), (x0-.014, at(w*.72+R*.28)), (x0-.016, at(w*.42+R*.58)), (x0-.004, at(w*.12+R*.88)), (x0+.035, at(R))]
        for i, ((x, a), (u, c)) in enumerate(zip(S, S[1:])): strip(x, a, u, c, P('plain'), i > 1, (.7, 1, .8, .3)[i])
        D = at(R*.96); strip(S[-1][0], S[-1][1], x1, D, P('metal'), True); fr.sheet(P('dark'), [(x1, *p) for p in D], (-1, 0, 0)); half = R*.98
        if q.get('wall'):                                             # partition between the two ducts: a thin edge in front, wider behind and towards the bottom, and the lamp's housing at the top
            for z_a, z_b, w_a, w_b in ((-.98, -.45, .165, .075), (-.45, .15, .075, .050), (.15, .97, .050, .115)):
                ya, yb = min(w_a, math.sqrt(max(0, half**2-(z_a*R)**2))*.98+.004), min(w_b, math.sqrt(max(0, half**2-(z_b*R)**2))*.98+.004)
                for m in (1, -1): fr.sheet(P('metal'), [(x0+.10, m*.012, mid+z_a*R), (x0+.30, m*ya, mid+z_a*R), (x0+.30, m*yb, mid+z_b*R), (x0+.10, m*.012, mid+z_b*R)], (-.4, m, 0)); fr.sheet(P('metal'), [(x0+.30, m*ya, mid+z_a*R), (x1, m*ya, mid+z_a*R), (x1, m*yb, mid+z_b*R), (x0+.30, m*yb, mid+z_b*R)], (0, m, 0))
                fr.sheet(P('metal'), [(x0+.10, -.012, mid+z_a*R), (x0+.10, .012, mid+z_a*R), (x0+.10, .012, mid+z_b*R), (x0+.10, -.012, mid+z_b*R)], (-1, 0, 0))
        return b.at(x0, 0, mid)
    A, C = ring(outline(k, x0)), ring(outline(k, x0+.003)); mid = sum(z for _, z in C)/len(C); lip = [(x0+.003, C), (x0-.009, shrunk(C, .010)), (x0-.006, shrunk(C, .024)), (x0+.030, shrunk(C, .034))]
    for i, ((x, a), (u, c)) in enumerate(zip(lip, lip[1:])): strip(x, a, u, c, P('plain'), i > 0, (.7, 1, .4)[i])
    D = shrunk(C, .045); strip(*lip[-1], x1, D, P('dark'), True); fr.sheet(P('dark'), [(x1, *p) for p in D], (-1, 0, 0)); strip(x0, A, x1, A, P('dark'), False)      # the duct; the nose cone's bottom is its roof
    E = lip[2][1]; n = len(E); near = lambda p: min(A, key=lambda c: math.dist(c, p))                                                                        # closes the ring round the nose cone above the open part
    for i in range(n):
        j = (i+1) % n
        if min(E[i][1], E[j][1]) > -.17: fr.sheet(P('plain'), [(lip[2][0], *E[i]), (lip[2][0], *E[j]), (x0-.02, *near(E[j])), (x0-.02, *near(E[i]))], (-1, 0, 0))
    return b.at(x0, 0, (min(z for _, z in A)+min(z for _, z in C))/2)
def windows(k, id, fr, gl, off):
    sw = lambda u, v: uv(id, 'plain', u, v); E, _, bays = k.window; X = sorted({e[0] for e in E}|set(bays))
    def skin_at(p): x, y, z = fr.L/2-p.z, p.x, -p.y; a = math.atan2(z, y); q = skin_r(radii(k, max(x, E[0][0])), a)-.006; return fr.at(x, q*math.cos(a), q*math.sin(a))
    collar(k, id, fr, off, skin_at)
    for m in (1, -1):
        for x0, x1 in zip(bays, bays[1:]):
            c = [[fr.at(x, m*y, z) for y, z in outline(k, x)[NS:NS+NT-1]] for x in X if x0-1e-9 <= x <= x1+1e-9]
            pane(fr, gl, (off, k.wall), c, (.012 if x0 > bays[0] else .03, .012 if x1 < bays[-1] else .020, .022, .018), fr.at((x0+x1)/2, 0, .5), sw, 5, thick=.005)
        for x0, x1 in zip(X, X[1:]):
            p, q = hollow(k, x0), hollow(k, x1)
            for i in range(len(p)-1): fr.sheet(sw, [(x0, m*p[i][0], p[i][1]), (x1, m*q[i][0], q[i][1]), (x1, m*q[i+1][0], q[i+1][1]), (x0, m*p[i+1][0], p[i+1][1])], (0, m, .35))
def tail_curve(k, x):
    """The spine's own outline from sill to crown, for glazing that follows it."""
    if k.cuts: p = cut_at(k, x); y0, z0 = edge(k, x); u = find(p, z0, 1); return [(y0, z0)]+[on_cut(p, u+(len(p)-1-u)*i/24) for i in range(1, 25)]
    st = lerp(k.body, x); y0, z0 = edge(k, x); n = 24; p = [(y0*math.cos(math.pi/2*i/n), 0) for i in range(n+1)]; h0 = height(st, y0); t = st[2]; return [(y, z0+(height(st, y)-h0)*(t-z0)/(t-h0)) for y, _ in p]

# ---- inside
def inner(k, b):
    """Everything round the pilot, on the shared office picture: used for the view through the glass and for the view from the seat."""
    S = lambda n: (lambda u, v: office(n, u, v)); wall = S(k.wall); ex, ez = k.eye; xp = k.panel; ar = next((q[1] for q in k.bits if q[0] == 'armour'), None); xk = ar or rear(k)-.025; fl = ez-.98; t = .022
    cover = k.pit and k.pit.get('cover'); tub = next((q[1] for q in k.bits if q[0] == 'tub'), None)
    def outline(k, x, grow=0.): p = globals()['outline'](k, x, grow); w = edge(k, x)[0]+tub if tub else 9; return [(min(y, w), z) for y, z in p]        # a wide fuselage has a narrower cockpit inside
    xs = [max(.02 if cover else .015, xp-.30), max(.09 if cover else .045, xp-.14)]+[xp+(xk-xp)*i/6 for i in range(7)]; NW = 7
    if ('ribs',) in k.bits: a, c = xs[:2]; m = k.sill[0][0]; xs[1:1] = [x for x in (m, m+(c-m)*.33, m+(c-m)*.66) if a+.01 < x < c-.01]; NW = len(xs)-1
    def rib(x): p = [(y-t*.8, z) for y, z in outline(k, x)[:NS+1]] if not cover or x > k.sill[0][0] else outline(k, x, -t*.8)[:NS+1]; i = next(j for j, q in enumerate(p) if q[1] > fl); (y0, z0), (y1, z1) = p[i-1], p[i]; f = (fl-z0)/(z1-z0); return resample([b.at(x, y, z) for y, z in [(y0+(y1-y0)*f, fl)]+p[i:]], [j/7 for j in range(8)])
    rb = [rib(x) for x in xs]
    for i, (p, q) in enumerate(zip(rb, rb[1:])):
        for j in range(7):
            for m in (1, -1):
                f = [V((m*v.x, v.y, v.z)) for v in (p[j], q[j], q[j+1], p[j+1])]; b.face(f, [office(k.wall, .02+.96*((i+e)/NW), .98-.96*(j+d)/7) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((-m, 0, 0)))
        b.sheet(S('dark'), [(x, y, fl) for x, y in ((xs[i], -p[0].x), (xs[i+1], -q[0].x), (xs[i+1], q[0].x), (xs[i], p[0].x))], (0, 0, 1))
    f = [(p.x, -p.y) for p in rb[0]]; b.sheet(S('dark'), [(xs[0], y, z) for y, z in f+[(-y, z) for y, z in f[::-1]]], (1, 0, 0))
    sx = sorted({s[0] for s in k.sill if s[0] < xk}|set(xs[2:])|{xk}); sx = [x for x in sx if x <= xk]                                 # padded edge of the opening, over the gap between skin and wall
    for x0, x1 in zip(sx, sx[1:]):
        if x0 < (k.sill[0][0] if cover else xp-.14): continue
        for m in (1, -1): (y0, z0), (y1, z1) = edge(k, x0), edge(k, x1); b.sheet(S('leather'), [(x0, m*(y0+.004), z0+.004), (x1, m*(y1+.004), z1+.004), (x1, m*(y1-.034), z1-.004), (x0, m*(y0-.034), z0-.004)], (0, 0, 1)); b.sheet(S('leather'), [(x0, m*(y0-.034), z0-.004), (x1, m*(y1-.034), z1-.004), (x1, m*(y1-.030), z1-.035), (x0, m*(y0-.030), z0-.035)], (0, -m, 0))
    # instrument panel: a board that fits the fuselage, with a hood over it that runs forward to the windscreen
    bot = edge(k, xp)[1]-.40; o = [(y-t, z) for y, z in outline(k, xp)[:NS+1] if z > bot]; sy, sz = edge(k, xp); top_ = [(sy*.93*math.cos(a), sz-.012+.050*math.sin(a)) for a in (math.pi/2*i/5 for i in range(1, 6))]; half = [(o[0][0], bot)]+o+top_
    if cover: half = [q for q in outline(k, xp, -t) if q[1] > bot]; half = [(half[0][0], bot)]+half; sz = upat(k, xp, 0)-.03
    lo = [q for q in half]; ring_ = lo+[(-y, z) for y, z in lo[::-1] if y > 1e-6]; b.sheet(S(k.pit['board'] if cover else 'crackle'), [(xp, y, z) for y, z in ring_], (1, 0, 0))
    few = (k.pit or {}).get('dials'); bw = .27; few or b.block(S('black'), xp+.001, xp+.012, -bw/1.75, bw/1.75, sz-.215, sz-.012, skip='f')                                     # the blind flying panel stands out a little
    def dial(name, y, z, r, x=xp+.012):
        n = 14; c = [(r*math.cos(2*math.pi*i/n), r*math.sin(2*math.pi*i/n)) for i in range(n)]; d = .010
        for (p, q), (u, v) in zip(c, c[1:]+c[:1]):
            o_ = (0, p+u, q+v); b.sheet(S('black'), [(x, y+p, z+q), (x+d, y+p, z+q), (x+d, y+u, z+v), (x, y+u, z+v)], o_); g = .86; b.sheet(S('steel'), [(x+d, y+p, z+q), (x+d, y+u, z+v), (x+d, y+u*g, z+v*g), (x+d, y+p*g, z+q*g)], (1, 0, 0))
        b.face([b.at(x+d*.4, y+p*.9, z+q*.9) for p, q in c], [office(name, .5+.49*p/r, .5-.49*q/r) for p, q in c], V((0, 0, -1)))
    for i, n in enumerate(('airspeed', 'horizon', 'climb', 'altimeter', 'compass', 'turn')): few or dial(n, (i % 3-1)*.098, sz-.062-(i//3)*.100, .044)
    X = xp+.002
    for n, y, z, r in [q for q in few if len(q) == 4] if few else (('clock', -.190, -.066, .030), ('oxygen', -.250, -.130, .026), ('volts', -.188, -.150, .026), ('rpm', .196, -.066, .036), ('boost', .272, -.138, .033), ('oilpress', .196, -.150, .028), ('temp', .238, -.212, .027), ('fuel', .305, -.212, .026)): dial(n, y, sz+z, r, X)
    for n, y0, y1, z0, z1 in [q for q in few if len(q) == 5] if few else (('switches', -.32, -.17, -.270, -.190), ('switches', .17, .33, -.345, -.255), ('card', -.13, -.05, -.32, -.24)): b.face([b.at(xp+.006, y, sz+z) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))], [office(n, u, v) for u, v in ((.03, .8), (.97, .8), (.97, .2), (.03, .2))], V((0, 0, -1)))
    fx = k.foot[0]; r = [(xp+.025, y, z) for y, z in [(sy*.985, sz-.004)]+top_]; r = r+[(x, -y, z) for x, y, z in r[-2::-1]]; cover or b.tube(S('leather'), r, .013, 6); rows = []
    X = [fx+(xp+.025-fx)*i/4 for i in range(5)] if not k.curve else sorted({fx, xp+.025, *(x for x in k.curve if x < xp)}); w_ = 1.004 if k.panes or ('nose',) in k.bits else 1. if k.curve else .985
    for x in () if cover else X:                                                                                                                        # top of the panel's hood, from the windscreen's foot to the padded edge
        u = (x-fx)/(xp+.025-fx); y, z = edge(k, x); rows.append([(x, y*w_*(q[1]/r[0][1]), z-.004*(not k.curve)+(q[2]-r[0][2])*u) for q in r])
    for p, q in zip(rows, rows[1:]):
        for i in range(len(p)-1): b.sheet(S('crackle'), [p[i], q[i], q[i+1], p[i+1]], (0, 0, 1))
    if k.panes and not cover:                                                                                                           # closes the space between the front pane's foot and the panel's hood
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
    gx, gz = ex-((k.pit or {}).get('stick') or .33), ez-.42; b.tube(S('green' if k.wall == 'green' else 'steel'), [(gx+.02, 0, fl), (gx+.01, 0, gz-.30), (gx, 0, gz-.06)], .021, 8)
    ring = [(gx+.012*math.sin(a), .074*math.sin(a), gz+.012+.074*math.cos(a)) for a in (2*math.pi*i/16 for i in range(16))]
    if ('grip',) in k.bits: b.tube(S('black'), [(gx, 0, gz-.07), (gx-.004, 0, gz-.01), (gx-.022, 0, gz+.075)], .019, 8); b.block(S('red'), gx-.045, gx-.030, -.006, .006, gz+.045, gz+.060)
    else: b.tube(S('black'), ring, .0125, 7, True); b.block(S('brass'), gx+.006, gx+.030, -.075, -.045, gz+.030, gz+.065); b.block(S('steel'), gx-.018, gx+.018, -.018, .018, gz-.085, gz-.055)
    # seat: pan with sides, back, cushion and straps
    col = S('green' if k.wall == 'green' else 'steel'); crew_seat.seat(b, S, (ex, 0, ez), sits(0), 'green' if k.wall == 'green' else 'steel', w=.200, top=ez-.30, behind=xk)
    # armour and head rest in front of the rear glazing
    side_ = [(v.x, -v.y) for v in rb[-1]]; mirror = lambda P: [(-y, z) for y, z in P[::-1]]          # the wall behind the seat follows the side walls: a body that bulges below the sill would leave gaps beside a straight one (check_holes.py)
    q = next((q for q in k.bits if q[0] == 'gunner'), None)
    if q: aft_gunner(k, b, q, wall, col, xk, fl, side_, [(v.x, -v.y) for v in rib(q[3])])
    elif ('brace',) in k.bits:                                                                                                            # no plate: a bulkhead up to the sill and a narrow turnover brace with a small pad
        y, z = edge(k, xk); pl = side_+mirror(side_); [b.sheet(wall, [(x, *p) for p in pl], (o_, 0, 0)) for x, o_ in ((xk, -1), (xk+.012, 1))]
        for m in (1, -1): b.tube(S('steel'), [(xk-.012, m*.150, z-.02), (xk-.012, m*.090, ez+.02), (xk-.012, m*.045, ez+.10), (xk-.012, 0, ez+.115)], .014, 6); b.tube(S('steel'), [(xk+.30, m*.11, z-.02), (xk, m*.060, ez+.08)], .010, 6)
        b.block(S('leather'), xk-.060, xk-.022, -.075, .075, ez-.06, ez+.03); b.block(S('steel'), xk+.10, xk+.34, -.13, .13, z-.02, z+.09)
    else:
        y, z = edge(k, xk); ht = next((q[1] for q in k.bits if q[0] == 'headplate'), None) or (ez+.05 if ar else min([q for q in k.body if q[0] > xk][1][3]-.05, ez+.05)); top = [(.165, z+(ht-z)*.55), (.125, ht)]; pl = side_+top+mirror(side_+top)
        if k.pit: o = list(side_); o += [(o[-1][0]*(1-i/4), upat(k, k.sill[-1][0], o[-1][0]*(1-i/4))-.006) for i in range(1, 5)]; pl = o+[(-y, z) for y, z in o[-2::-1]]       # a wall across the fuselage
        if k.pit:                                                                                                                      # lid over the slot between that wall and the rear edge of the opening
            for (y0, z0), (y1, z1) in zip(o[-5:], o[-4:]): [b.sheet(wall, [(xk, m*y0, z0-.004), (xk+.06, m*y0, z0-.004), (xk+.06, m*y1, z1-.004), (xk, m*y1, z1-.004)], (0, 0, 1)) for m in (1, -1)]
        for x, o_ in ((xk, -1), (xk+.012, 1)): b.sheet(wall if o_ > 0 else S('steel') if False else wall, [(x, *p) for p in pl], (o_, 0, 0))
        if not k.pit and ('spine',) in k.bits and k.mouth is not None: b.block(S('leather'), xk-.055, xk, -.085, .085, ez-.095, ez-.01)
        elif not k.pit: b.block(S('leather'), xk-.055, xk, -.085, .085, ez-.095, ez+.045); b.block(S('steel'), xk+.02, xk+.06, -.12, -.04, z+.05, z+.13); b.block(S('steel'), xk+.02, xk+.06, .04, .12, z+.05, z+.13)      # oxygen or radio behind it
    x1 = k.sill[-1][0]
    if q and not k.tail and x1 > xk+.004: up = outline(k, x1)[NS:]; up = [(up[0][0], up[0][1]-.02)]+up; b.sheet(wall, [(x1+.003, y, z-.001) for y, z in up+[(-y, z) for y, z in up[-2::-1]]], (-1, 0, 0))      # the spine's front, behind a gunner
    if not (ar or k.tail or k.pit) and x1 > xk+.004:                                                                                 # closes the slot between that wall and the spine's front
        X = [xk]+[q_[0] for q_ in k.sill if xk+.004 < q_[0] < x1-.004 and q and q[0]]+[x1]; E = [(x+(.004 if x == x1 else 0), edge(k, x)[0], edge(k, x)[1]+(.003 if x == x1 else -.002)) for x in X]
        for e, f in zip(E, E[1:]): b.sheet(wall, [e, f, (f[0], -f[1], f[2]), (e[0], -e[1], e[2])], (0, 0, 1))
    if ar:                                                                                                                              # deck under the hood's tail, behind the armour
        X = [xk]+[q[0] for q in k.sill if q[0] > xk+.01]
        for p, q in zip(X, X[1:]): (y0, z0), (y1, z1) = edge(k, p), edge(k, q); low = .012 if q < X[-1] else -.003; [b.sheet(wall, [(p, m*(y0-.004), z0-.013), (q, m*(y1-.004), z1-.013), (q, m*(y1-.004), z1+.006), (p, m*(y0-.004), z0+.006)], (0, -m, 0)) for m in (1, -1)]; b.sheet(wall, [(p, y0, z0-.012), (q, y1, z1-low), (q, -y1, z1-low), (p, -y0, z0-.012)], (0, 0, 1))
    for q_ in k.bits:                                                                                                                   # rear ends of the machine guns, either side of the sight
        if q_[0] == 'breeches':
            for m in (1, -1): y, z = m*q_[1], q_[2]; b.block(S('black'), xp-.16, xp+.075, y-.030, y+.030, z-.040, z+.045); b.block(S('steel'), xp+.075, xp+.105, y-.016, y+.016, z-.012, z+.020); b.tube(S('steel'), [(xp+.02, y+m*.030, z+.01), (xp+.02, y+m*.062, z+.012)], .008, 6)
    if k.window:                                                                                                                       # the spine's front, scooped on both sides
        x1 = k.window[0][0][0]; s = hollow(k, x1+.002); s += [p for p in outline(k, x1+.002)[NS+NT-1:]]; b.sheet(wall, [(x1+.002, y, z_-.003) for y, z_ in s+[(-y, z_) for y, z_ in s[-2::-1]]], (-1, 0, 0))
    if k.tail:                                                                                                                         # shelf under the rear glazing
        x1 = k.sill[-1][0]; along = lambda e, n: (lambda X: [x for i, x in enumerate(X) if i == 0 or x-X[i-1] > .004])(sorted({xk+(e-xk)*i/n for i in range(n+1)}|{q[0] for q in k.sill if xk < q[0] < e}))       # with the sill's own corners
        if k.panes:                                                                                                                    # level shelf, and the skin's inside from there up to the slanted frame
            z = edge(k, xk)[1]-.012; n_, d_ = next((q[1:] for q in k.bits if q[0] == 'shelf'), (6, .15 if ('brace',) in k.bits else .02)); x2_ = x1-d_; X = along(x2_, n_); c = [[b.at(x, y-t*.6*(1-j/4), u) for j, (y, u) in enumerate((lambda p: [on_cut(p, find(p, z+(max(z, edge(k, x)[1])-z)*j/4, 1)) for j in range(5)])(cut_at(k, x)))] for x in X]
            for p, x in zip(c, X): y, u = edge(k, x); p.append(b.at(x, y-.004, max(z, u)+.006))
            for p, r_, x_, x2 in zip(c, c[1:], X, X[1:]):
                b.sheet(wall, [(x_, -p[0].x, z), (x2, -r_[0].x, z), (x2, r_[0].x, z), (x_, p[0].x, z)], (0, 0, 1))
                for j in range(5):
                    for m in (1, -1): b.face([V((m*v.x, v.y, v.z)) for v in (p[j], r_[j], r_[j+1], p[j+1])], [office(k.wall, .1+.2*e, .1+.2*d) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((-m, 0, 0)))
            q = [(v.x, -v.y) for v in c[-1][:5]]; q += [(y, u-.003) for y, u in tail_curve(k, x2_)[4::4]]; b.sheet(wall, [(x2_, y, u) for y, u in q+[(-y, u) for y, u in q[::-1]]], (-1, 0, 0))      # up to the crown, or the rounded end of the glazing looks over it
        else:
            c = [(x, *edge(k, x)) for x in along(x1, 3)]
            for p, r_ in zip(c, c[1:]):                                                                                                     # upright strips close the slit between shelf and frame
                for m in (1, -1): b.sheet(wall, [(p[0], m*(p[1]-.004), p[2]-.013), (r_[0], m*(r_[1]-.004), r_[2]-.013), (r_[0], m*(r_[1]-.004), r_[2]+.006), (p[0], m*(p[1]-.004), p[2]+.006)], (0, -m, 0))
            for p, r_ in zip(c, c[1:]): b.sheet(wall, [(p[0], -p[1], p[2]-.012), (r_[0], -r_[1], r_[2]-.012), (r_[0], r_[1], r_[2]-.012), (p[0], p[1], p[2]-.012)], (0, 0, 1))
            s = tail_curve(k, x1-.004); s = [(s[0][0], s[0][1]-.02)]+s; b.sheet(wall, [(x1-.002, y, z_-.004) for y, z_ in s+[(-y, z_) for y, z_ in s[-2::-1]]], (-1, 0, 0))
    # left: throttle box with its levers; right: undercarriage lever and a bottle
    ys = lambda x, z: min(o_[0] for o_ in outline(k, x)[:NS+1] if z-.05 < o_[1] < (z+.18 if k.pit else 9))-t; xq = xp+.17; zq = edge(k, xq)[1]-(.36 if k.pit else .23); y = -ys(xq+.1, zq)+.012
    b.block(S('black'), xq, xq+.20, y, y+.055, zq-.05, zq+.055)
    for d, h, c in ((.05, .15, 'black'), (.10, .125, 'red')): b.tube(S('steel'), [(xq+d, y+.03, zq+.03), (xq+d-.02, y+.045, zq+h)], .006, 6); b.tube(S(c), [(xq+d-.022, y+.028, zq+h), (xq+d-.022, y+.062, zq+h)], .013, 8)
    y = -y; b.block(S('black'), xq+.02, xq+.17, y-.065, y, zq-.09, zq+.03); b.tube(S('steel'), [(xq+.09, y-.06, zq-.02), (xq+.07, y-.085, zq+.09)], .008, 6); b.tube(S('red'), [(xq+.07, y-.105, zq+.10), (xq+.07, y-.070, zq+.10)], .014, 8)
    b.tube(S('brass'), [(ex-.02, y-.045, zq-.30), (ex-.02, y-.045, zq-.05)], .035, 10)

def gunner(k, fr, b):
    """The second cockpit: a tub with a stool, drums for the gun on its walls, and the Scarff ring round the opening. The ring takes a gun like any other surface."""
    q = second(k); S = lambda n: (lambda u, v: office(n, u, v)); s = q['sill']; ex, ez = q['eye']; x0, x1 = s[0][0]-.07, s[-1][0]+.07; fl = ez-1.05; t = .018; roof = upat(k, q['ring'][0], q['ring'][2])-.03; X = [x0+(x1-x0)*i/8 for i in range(9)]; rb = []
    for x in X:
        p = outline(k, x, -t)[:NS+1]; j = next((j for j, c in enumerate(p) if c[1] > roof), len(p)); (y0, z0), (y1, z1) = p[j-1], p[min(j, len(p)-1)]; p = p[:j]+[(y0+(y1-y0)*(roof-z0)/max(1e-6, z1-z0), roof)]*(j < len(p)); i = next(j for j, c in enumerate(p) if c[1] > fl); (y0, z0), (y1, z1) = p[i-1], p[i]; f = (fl-z0)/(z1-z0); rb.append(resample([b.at(x, y, z) for y, z in [(y0+(y1-y0)*f, fl)]+p[i:]], [j/7 for j in range(8)]))
    for i, (p, r) in enumerate(zip(rb, rb[1:])):
        for j in range(7):
            for m in (1, -1): b.face([V((m*v.x, v.y, v.z)) for v in (p[j], r[j], r[j+1], p[j+1])], [office(k.wall, .02+.96*((i+e)/8), .98-.96*(j+d)/7) for e, d in ((0, 0), (1, 0), (1, 1), (0, 1))], V((-m, -.2, 0)))
        b.sheet(S('dark'), [(X[i], -p[0].x, fl), (X[i+1], -r[0].x, fl), (X[i+1], r[0].x, fl), (X[i], p[0].x, fl)], (0, 0, 1))
    for r, x, o in ((rb[0], x0, 1), (rb[-1], x1, -1)): p = [(v.x, -v.y) for v in r]; b.sheet(S(k.wall), [(x, y, z) for y, z in p+[(-y, z) for y, z in p[::-1]]], (o, 0, 0))
    # ring: three flat rails one above the other, with rollers between them
    xc, zr, ri, ro, h = q['ring']; n = 40; A = [2*math.pi*i/n for i in range(n+1)]; P = lambda r, a, z: (xc+r*math.cos(a), r*math.sin(a), z); sw = lambda u, v: uv_of(k, 'metal', u, v); low = min(upat(k, x, y) for x, y in ((xc-ro, .02), (xc+ro, .02), (xc, min(ro, max(c[0] for c in cut_at(k, xc))-.012))))-.02
    for a0, a1 in zip(A, A[1:]):
        am = (a0+a1)/2; o = (math.cos(am), math.sin(am), 0); inw = (-o[0], -o[1], 0)
        def wall(r, z0, z1, out, tex=sw): fr.sheet(tex, [P(r, a0, z0), P(r, a1, z0), P(r, a1, z1), P(r, a0, z1)], out)
        def flat(r0, r1, z, up): fr.sheet(sw, [P(r0, a0, z), P(r0, a1, z), P(r1, a1, z), P(r1, a0, z)], (0, 0, up))
        dark = lambda u, v: uv_of(k, 'dark', u, v); d = .010; flat(ri, ro, zr+h, 1); wall(ro, zr+h*.62, zr+h, o); flat(ro-d, ro, zr+h*.62, -1); wall(ro-d, zr+h*.38, zr+h*.62, o, dark); flat(ro-d, ro, zr+h*.38, 1); wall(ro, low, zr+h*.38, o); wall(ri, roof-.012, zr+h, inw)
    for i in range(12): a = 2*math.pi*(i+.5)/12; fr.tube(lambda u, v: uv_of(k, 'dark', u, v), [P((ri+ro)/2, a, zr+h-.002), P((ri+ro)/2, a, zr+h+.005)], .008, 6)      # studs
    # folding stool on a post, belt and drums
    up, ahead = sits(1); z = ez+up-crew_seat.SOLE; x = ex+ahead; b.tube(S('steel'), [(x-.05, 0, fl), (x-.05, 0, z-.06)], .022, 8); b.tube(S('steel'), [(x-.05, 0, z-.075), (x-.05, 0, z-.04)], .185, 16); b.tube(S('leather'), [(x-.05, 0, z-.04), (x-.05, 0, z)], .180, 16); b.block(S('leather'), x-crew_seat.BACK, x-crew_seat.HEEL, -.12, .12, z, ez+up-crew_seat.SIT)       # a cushion behind his boots carries him (crew_seat.py)
    for x, up, m in q.get('drums', ()):
        y = m*(min(c[0] for c in outline(k, x)[:NS+1] if up-.10 < c[1] < up+.10)-.030); b.tube(S('black'), [(x, y, up), (x, y-m*.045, up)], .105, 18); b.tube(S('steel'), [(x, y-m*.045, up), (x, y-m*.058, up)], .034, 10)
def uv_of(k, name, u, v): return uv(next(i for i, c in COCKPITS.items() if c is k), name, u, v)

def aft_gunner(k, b, q, wall, col, xk, fl, back, front):
    """Second seat, facing backwards. q = (name, x and height of the gunner's eyes, x of the bulkhead behind the pilot, x of the gun's mount), back and front = the side walls' outlines at the two bulkheads."""
    S = lambda n: (lambda u, v: office(n, u, v)); _, gx, gz, xp, xm = q; w = .20
    y, z = edge(k, xp); pl = front+[(.17, k.eye[1]-.06), (.13, k.eye[1]+.06)]; pl += [(-y, z) for y, z in pl[::-1]]      # armour between the two
    for x, o_ in ((xp, -1), (xp+.012, 1)): b.sheet(wall, [(x, *p) for p in pl], (o_, 0, 0))
    b.block(S('leather'), xp-.055, xp, -.085, .085, k.eye[1]-.095, k.eye[1]+.045)
    y, z = edge(k, xk); pl = back+[(-y, z) for y, z in back[::-1]]; [b.sheet(wall, [(x, *p) for p in pl], (o_, 0, 0)) for x, o_ in ((xk, -1), (xk+.012, 1))]
    zs = gz-.80; crew_seat.seat(b, S, (gx, 0, gz), sits(1), 'green' if k.wall == 'green' else 'steel', True, .20, gz-.38, behind=xp+.012)
    zg = edge(k, xm-.12)[1]+.085; b.tube(S('steel'), [(xm-.12, -edge(k, xm-.12)[0]+.03, zg-.085), (xm-.10, -.12, zg-.045), (xm-.10, .12, zg-.045), (xm-.12, edge(k, xm-.12)[0]-.03, zg-.085)], .012, 6); b.tube(S('steel'), [(xm-.10, 0, zg-.045), (xm-.10, 0, zg)], .012, 6)
    b.tube(S('black'), [(xm-.42, 0, zg-.005), (xm-.05, 0, zg+.02)], .030, 8); b.tube(S('steel'), [(xm-.05, 0, zg+.02), (xm+.34, 0, zg+.048)], .013, 8); b.tube(S('black'), [(xm-.22, .0, zg+.05), (xm-.12, 0, zg+.056)], .058, 10); b.tube(S('black'), [(xm-.40, 0, zg-.02), (xm-.43, 0, zg-.10)], .014, 6)      # machine gun, for show
    for i, m in ((0, 1), (1, 1), (2, -1), (3, -1)): x = xp+.10+.10*(i % 2); y = min(o_[0] for o_ in outline(k, x)[:NS+1] if zs < o_[1] < edge(k, x)[1])-.075; b.tube(S('black'), [(x, m*y, zs+.10), (x, m*y, zs+.16)], .058, 12)      # spare drums

# ---- parts
def shader(name, kind, tex, nrm=True, shine=.35):
    mat = bpy.data.materials.new(name); p = mat.mumatprop; p.shaderName = kind
    for g in (p.texture, p.color, p.float2, p.float3, p.vector): g.properties.clear()
    for n, t, q in (('_MainTex', tex, 0),)+((('_BumpMap', tex+'_NRM', 1),) if nrm else ()): i = p.texture.properties.add(); i.name, i.tex, i.type = n, t, q
    for n, c in (('_Color', (1, 1, 1, 1)), ('_SpecColor', (.5, .5, .5, 1))): i = p.color.properties.add(); i.name, i.value = n, c
    i = p.float3.properties.add(); i.name, i.value = '_Shininess', shine
    if 'Translucent' in kind: i = p.float3.properties.add(); i.name, i.value = '_Fresnel', 0
    return mat

SITS = []                                               # the kerbals' places, (up, ahead) from the pilot's eyes, read before a cockpit is built
def sits(i): return SITS[i] if i < len(SITS) else (0, 0)
def build(out, id):
    SITS[:] = crew_seat.places(out, id)
    k = COCKPITS[id]; L = k.L; root, mat = start('cockpit_'+id); n, _ = rects(id); mat = shader(f'kerbach_cockpits{n}', 'KSP/Bumped Specular', f'kerbach_cockpits{n}')
    b = B(L); s = scale(k); g = girth(k); xs = stations(k); O = [outline(k, x) for x in xs]; D_ = [lengths(o) for o in O]; op = [opened(k, (a+c)/2) for a, c in zip(xs, xs[1:])]
    for i in range(len(xs)-1):
        if k.mouth and xs[i] == k.mouth['lip'] > 0: continue        # the open chin
        for j in range(NS if op[i] else NS+NT):
            if NS <= j < NS+NT-2 and glazed(k, (xs[i]+xs[i+1])/2): continue
            for m in (1, -1):
                c = [(i, j), (i+1, j), (i+1, j+1), (i, j+1)]; f = [b.at(xs[p], m*O[p][q][0], O[p][q][1]) for p, q in c]; ctr = sum(f, V((0, 0, 0)))/4
                b.face(f, [uv(id, 'skin', D_[p][q]/g, xs[p]/L) for p, q in c], V((ctr.x, ctr.y+((O[i][0][1]+O[i][-1][1])/2 if ('nose',) in k.bits else 0), 0)))
    for x, o, nm in ((0, 1, 'end'), (L, -1, 'back')):
        if x == 0 and k.mouth: continue
        p = outline(k, x); p = p+[(-y, z) for y, z in p[-2:0:-1]]; b.face([b.at(x, y, z) for y, z in p], [uv(id, 'plain', .5+y, .5+z) if x == 0 and k.mouth is not None else uv(id, nm, .5+y/1.36, .5-(z-sum(k.body[0 if x == 0 else -1][3:5])/2)/1.36) for y, z in p], V((0, 0, o)))
    fr, gl, off = B(L), B(L), B(L); canopy(k, id, fr, gl, off); mouth_at = mouth(k, id, b, fr) if k.mouth else None; k.pit and pit(k, id, fr, off); k.window and windows(k, id, fr, gl, off); inner(k, off); second(k) and gunner(k, fr, off); P = lambda n: (lambda u, v: uv(id, n, u, v))
    for bit in k.bits:
        if bit[0] == 'blister': blisters(k, id, fr, *bit[1:])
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
        if bit[0] == 'step': fr.tube(P('metal'), bit[1], .011, 6)                                             # a stirrup, on one side only
        if bit[0] == 'mast':
            x, h, *lean = bit[1:]; z = upat(k, x, 0)-.01; tilt = lambda u: (u-z)/h*(lean[0] if lean else 0)
            for (z0, w0, t0), (z1, w1, t1) in zip(((z, .055, .014), (z+h*.95, .024, .007)), ((z+h*.95, .024, .007), (z+h, .006, .003))):
                for m in (1, -1):
                    for a, c in ((-1, 0), (0, 1)): e = lambda w, t, u: (u*w, m*t*(1-abs(u))); (p0, q0), (p1, q1), (p2, q2), (p3, q3) = e(w0, t0, a), e(w0, t0, c), e(w1, t1, c), e(w1, t1, a); fr.sheet(P('plain'), [(x+p0-tilt(z0), q0, z0), (x+p1-tilt(z0), q1, z0), (x+p2-tilt(z1), q2, z1), (x+p3-tilt(z1), q3, z1)], (a+c, m*3, 0))
        if bit[0] == 'scoop': scoop(k, id, b, fr, bit[1:])
        if bit[0] == 'intake': intake(k, id, fr, *bit[1:])
        if bit[0] == 'barrel':                                                                             # one gun barrel, on its own side only
            x0, x1, y, z, q = bit[1:]; fr.tube(P('metal'), [(x0, y, z), (x1, y, z)], q, 8); fr.tube(P('dark'), [(x0-.002, y, z), (x0+.01, y, z)], q*.6, 8)
        if bit[0] == 'windmill':                                                                           # small propeller that drives a generator
            x, q = bit[1:]
            for m in (1, -1):
                for t, x in ((1, x+.003), (-1, x)): fr.sheet(P('metal'), [(x-.012, m*.015-.016, m*.03), (x+.012, m*.015+.016, m*.03), (x+.008, m*q*.5+.022, m*q*.88), (x-.008, m*q*.5-.022, m*q*.88)], (t, 0, 0))
        if bit[0] == 'spine': spine(k, id, fr, off)
        if bit[0] == 'keel': keel(k, id, fr, bit[1:])
        if bit[0] == 'rail':
            x0, x1 = bit[1:]; X = [x0+(x1-x0)*i/6 for i in range(7)]
            for m in (1, -1): fr.tube(P('plain'), [(x, m*(edge(k, min(x, k.sill[-1][0]))[0]+.012), edge(k, min(x, k.sill[-1][0]))[1]-.010) for x in X], .011, 6)
    glass, of = shader('kerbach_cockpit_glass', 'KSP/Alpha/Translucent Specular', 'kerbach_cockpit_glass', False, .9), shader('kerbach_office', 'KSP/Bumped Specular', 'kerbach_office', True, .25)
    # a seat's view shows the same frames and furniture, so the interior is written from the same meshes
    skin, frames, panes_, inside = b.obj('Skin', mat, root, 40), fr.obj('Canopy', mat, root, 40), gl.obj('Glass', glass, root, 30), off.obj('Office', of, root, 40); tri = [len(o.data.polygons) for o in (skin, frames, panes_, inside)]; print(id, 'skin, frames, glass, inside', tri, sum(tri), 'triangles'); assert sum(tri) <= 9400
    if IVA: [bpy.data.objects.remove(o) for o in (skin, panes_)]; return interior(out, id, root, (frames, inside))
    solid = lambda name, S_: hull(skin, name, [b.at(s_[0], m*y, z) for s_ in S_ for y, z in outline(k, s_[0])[::2] for m in (1, -1) if not opened(k, s_[0]) or z <= edge(k, s_[0])[1]+1e-6], 0)
    if k.mouth is not None:                                                # a long nose gets two hulls that share the section in the middle
        half = min((q[0] for q in k.body), key=lambda x: abs(x-L*.42))
        for nm, part in (('NoseHull', [q[0] for q in k.body if q[0] <= half]), ('SkinHull', [q[0] for q in k.body if q[0] >= half])):
            pick = [part[round(i*(len(part)-1)/3)] for i in range(4)]; hull(skin, nm, [b.at(x, m*y, z) for x in pick for y, z in outline(k, x)[::3] for m in (1, -1) if not opened(k, x) or z <= edge(k, x)[1]+1e-6], 0)
    elif second(k):                                        # two boxes, so that the lower deck behind the pilot stays free for the ring
        x, z, _, r, h_ = second(k)['ring']; cut = second(k)['deck']; solid('SkinHull', [s_ for s_ in k.body if s_[0] < cut]); solid('SkinHull2', [s_ for s_ in k.body if s_[0] > cut])
        hull(frames, 'RingHull', [b.at(x+r*math.cos(a), r*math.sin(a), u) for a in (2*math.pi*i/16 for i in range(16)) for u in (z-.03, z+h_)], 0)
    else: hull(skin, 'SkinHull', [b.at(s_[0], m*y, z) for s_ in (k.body[::2 if len(k.body) > 10 else 1] if ('nose',) not in k.bits else [k.body[i] for i in (0, 4, 7, 10, len(k.body)*2//3, len(k.body)-1)]) for y, z in outline(k, s_[0])[::3 if ('nose',) in k.bits else 2] for m in (1, -1) if not opened(k, s_[0]) or z <= edge(k, s_[0])[1]+1e-6], 0)
    if k.pit:
        if k.panes: hull(frames, 'CanopyHull', [b.at(x, m*y, z) for p in k.panes for c in p if isinstance(c, tuple) and isinstance(c[0], tuple) for x, y, z in c for m in (1, -1)], 0)
        if 'rest' in k.pit: hull(frames, 'RestHull', [b.at(x, m*w, z) for x, w, t in k.pit['rest'] for m in (1, -1) for z in (t, k.body[-1][3]-.02)], 0)
    else: hull(frames, 'CanopyHull', [p*1.0 for h in k.hood[::2] for p in full(hoop(b, k, h))[::6]]+[b.at(k.foot[0], m*k.foot[1], edge(k, k.foot[0])[1]) for m in (1, -1)]+[b.at(k.sill[-1][0], y, z) for y, z in ((0, k.body[-2][3]), (.2, .55), (-.2, .55))], 0)
    for q in k.bits:
        if q[0] == 'scoop': hull(frames, 'ScoopHull', [b.at(*p) for c in (q[1], q[4], q[6], q[-1]) for p in tub(k, *c)[::2]], 0)
    if mouth_at: empty('Intake', mouth_at, 90, root)                # looks forwards, as KSP wants it
    # way in and out on the left, beside the seat: KSP looks for trigger boxes with these tags on layer 21. Local Z (Blender Y) points into the part, local Y (Blender Z) to the roof
    ex = k.eye[0]; z = edge(k, ex)[1]; side = lerp(k.body, ex)[0]; d, u = V((1, 0, 0)), V((0, -1, 0))
    for t in ('Airlock', 'Ladder'):
        e = empty(t.lower(), b.at(ex, -side-.20, z-.05), 0, root); e.rotation_euler = M((d.cross(u), d, u)).transposed().to_euler(); p = e.muproperties; p.tag, p.layer = t, 21; p.collider = 'MU_COL_BOX'; p.isTrigger = True; p.size = (.60, .45, .50)
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_{id}.mu'))

def tub(k, x, a, z, n=5., N=16, lean=.18):
    """Section of the radiator housing, from the left edge (inside the belly) round below to the right one; its upper part leans forward at the mouth."""
    t = lerp(k.body, x)[3]+.20; P = []; low = next(q for q in k.bits if q[0] == 'scoop')[1][2]; x0 = .475
    if (m := next((q[1] for q in k.bits if q[0] == 'lean'), 0)): lean, x0 = m, next(q for q in k.bits if q[0] == 'scoop')[1][0]
    for i in range(N+1): c, s = math.cos(math.pi*i/N), math.sin(math.pi*i/N); u = t-(t-z)*s**(2/n); P.append((x-lean*max(0, 1-(x-x0)/.4)*(min(u-low, .17) if m else u-low), -a*math.copysign(abs(c)**(2/n), c), u))
    return P
def scoop(k, id, b, fr, I):
    x0 = I[0][0]; T = [tub(k, *q) for q in I]; g = lengths([p[1:] for p in T[4]]); N = len(g)-1; run = I[-1][0]-x0
    def strip(A, B, tex, inwards=False):
        for i in range(N): q = [b.at(*A[i]), b.at(*B[i]), b.at(*B[i+1]), b.at(*A[i+1])]; c = sum(q, V((0, 0, 0)))/4; o = V((c.x, c.y-b.at(0, 0, I[0][2]+.10).y, 0)); fr.face(q, [tex(i, 0), tex(i, 1), tex(i+1, 1), tex(i+1, 0)], -o if inwards is True else inwards or o)
    for r in range(len(T)-1): strip(T[r], T[r+1], lambda i, e, r=r: uv(id, 'scoop', (I[r+e][0]-x0)/run, abs(2*g[i]/g[-1]-1)))
    _, a, z = I[0]; lip, deep = tub(k, x0-.004, a-.014, z+.014), tub(k, x0+.16, a-.02, z+.02); strip(T[0], lip, lambda i, e: uv(id, 'plain', i/N, e), V((0, 0, 1))); strip(lip, deep, lambda i, e: uv(id, 'dark', i/N, e), True)
    x = x0+.15; w = a-.012; t = z+.36; fr.face([b.at(x, y, u) for y, u in ((-w, z+.012), (w, z+.012), (w, t), (-w, t))], [uv(id, 'grille', *q) for q in ((0, 1), (1, 1), (1, 0), (0, 0))], V((0, 0, 1)))
    x, a, z = I[-1]; fr.sheet(lambda u, v: uv(id, 'dark', u, v), T[-1], (1, 0, 0))
def intake(k, id, fr, *I):
    """An air intake on each side: (x, middle height, half height, how far it stands out) from its lip to where it has run into the skin. Its duct is short and dark."""
    def ring(q, inset=0., x=None):
        x_, zc, hh, w = q; x = x_ if x is None else x; o = []; n = 14
        for i in range(n+1):
            a = math.pi*i/n; z = zc+(hh-inset)*math.cos(a)*abs(math.cos(a))**-.25 if 0 < i < n and i != n/2 else zc+(hh-inset)*(1 if i == 0 else -1 if i == n else 0); p = cut_at(k, x); y = max(on_cut(p, min(find(p, z, 1), 24))[0] if z > p[4][1] else min((math.dist((0, z), (0, q_[1])), q_[0]) for q_ in p[:5])[1], 0); o.append((x, y-.006+max(0, w-inset)*math.sin(a)**.55, z))
        return o
    sw = lambda u, v: uv(id, 'plain', u, v); dk = lambda u, v: uv(id, 'dark', u, v); D = [i/40 for i in range(41)]; T = [(I[0][0]+(I[-1][0]-I[0][0])*(i/12),) for i in range(13)]
    T = [ring((x, *(jet.pchip([q[0] for q in I], [q[j] for q in I], x) for j in (1, 2, 3)))) for x, in T]; lip = ring(I[0], .028, I[0][0]+.004); deep = ring(I[0], .05, I[0][0]+.45)
    for m in (1, -1):
        M_ = lambda c: [(x, m*y, z) for x, y, z in c]
        def strip(A, B, tex, sign, g=0):
            for i in range(len(A)-1): q = [fr.at(*p) for p in M_([A[i], B[i], B[i+1], A[i+1]])]; c = sum(q, V((0, 0, 0)))/4; f = fr.at(I[0][0], m*(A[0][1]-.05), I[0][1]); o = V((c.x-f.x, c.y-f.y, 0)); fr.face(q, [tex(.1+.8*(i+e)/len(A), .1+.27*abs((g+d+3) % 6-3)) for e, d in ((0, 0), (0, 1), (1, 1), (1, 0))], o*sign if sign else V((0, 0, 1)))
        for g, (A, B) in enumerate(zip(T, T[1:])): strip(A, B, sw, 1, g)
        strip(T[0], lip, sw, 0); strip(lip, deep, dk, -1); fr.sheet(dk, M_(deep), (-1, 0, 0))
def interior(out, id, root, objs):
    k = COCKPITS[id]; b = B(k.L); root.name = 'cockpit_iva_'+id
    # KSP hangs an interior in its part turned half round the line between the part's Y and -Z; undo that, so that everything below is in the part's own measures
    pivot = empty('Pivot', (0, 0, 0), 0, root); pivot.rotation_euler = M(((-1, 0, 0), (0, 0, -1), (0, -1, 0))).to_euler()
    for o in objs: o.parent = pivot
    ex, ez = k.eye
    for n, p in (('Eyes', b.at(ex, 0, ez)), ('Seat', b.at(ex, 0, ez-.42))): empty(n, p, 90, pivot)                          # a kerbal sits with his head to local Unity Y and looks along local Z: roof and nose
    for x, z in [aft(k)] if aft(k) else ():                                                                    # the gunner, who looks aft
        for n, p in (('Eyes2', b.at(x, 0, z)), ('Seat2', b.at(x, 0, z-.42))): e = empty(n, p, 90, pivot); e.rotation_euler = (e.rotation_euler.to_matrix()@M.Rotation(math.pi, 3, 'Z')).to_euler()
    l = bpy.data.lights.new('Lamp', 'POINT'); l.color = (1, .95, .86); l.energy = 450; l.use_custom_distance = True; l.cutoff_distance = 1.6
    for i in range(32): l.mulightprop.cullingMask[i] = i in (16, 20)                                                        # kerbals and interiors only
    lamp = bpy.data.objects.new('Lamp', l); bpy.context.collection.objects.link(lamp); lamp.parent = pivot; lamp.location = b.at(ex-.20, 0, ez+.03)
    if aft(k): l2 = l.copy(); o2 = bpy.data.objects.new('Lamp2', l2); bpy.context.collection.objects.link(o2); o2.parent = pivot; o2.location = b.at(aft(k)[0], 0, aft(k)[1]+.03)
    for q in bpy.data.objects: q.muproperties.layer = 20
    bpy.context.view_layer.update(); bpy.context.view_layer.objects.active = root; print(bpy.ops.export_object.ksp_mu(filepath=f'{out}/cockpit_iva_{id}.mu')); os.makedirs(out+'/../Spaces', exist_ok=True)
    open(f'{out}/../Spaces/cockpit_iva_{id}.cfg', 'w').write(f'// Interior of a cockpit. Written by toolkit/cockpits.py.\nINTERNAL\n{{\n\tname = kerbachCockpit_{id}\n\tMODEL\n\t{{\n\t\tmodel = KerbachEngineering/Parts/cockpit_iva_{id}\n\t}}\n\tMODULE\n\t{{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat\n\t\tallowCrewHelmet = false\n\t}}\n'+('\tMODULE\n\t{\n\t\tname = InternalSeat\n\t\tseatTransformName = Seat2\n\t\tallowCrewHelmet = false\n\t}\n' if aft(k) else '')+'}\n')

# The three modules with NEEDS are BDArmory's Weapon Manager, as in its own part: every cockpit brings one (big_cockpits.py takes them from here). Module Manager drops them without BDArmory; without Module Manager KSP passes over such a node.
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
{front}	node_stack_bottom = 0.0, -{h:.3f}, {back:.3f}, 0.0, -1.0, 0.0, 1
	attachRules = 1,0,1,1,0
	TechRequired = aviation
	entryCost = 2400
	cost = {cost}
	category = Pods
	subcategory = 0
	title = {k.title}
	manufacturer = Kerbach Engineering
	description = {k.text} {room}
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
	CrewCapacity = {crew}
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
	MODULE:NEEDS[BDArmory]
	{{
		name = MissileFire
	}}
	MODULE:NEEDS[BDArmory]
	{{
		name = RadarWarningReceiver
	}}
	MODULE:NEEDS[BDArmory]
	{{
		name = ModuleWingCommander
	}}
	MODULE:NEEDS[BDArmory]
	{{
		name = BDModulePilotAI
	}}
	RESOURCE
	{{
		name = ElectricCharge
		amount = 50
		maxAmount = 50
	}}
{intake}{fuel}}}
'''
INTAKE = '''	MODULE
	{{
		name = ModuleResourceIntake
		resourceName = IntakeAir
		checkForOxygen = true
		area = {0}
		intakeSpeed = 15
		intakeTransformName = Intake
		machCurve
		{{
			key = 1 1 0 0
			key = 1.5 0.9 -0.4 -0.4
			key = 2.5 0.4 -0.6 -0.6
			key = 3.5 0 0 0
		}}
	}}
	RESOURCE
	{{
		name = IntakeAir
		amount = 2
		maxAmount = 2
	}}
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
    e = k.body[-1]; return tagged(CFG.format(id=id, k=k, intake=INTAKE.format(k.mouth['area']) if k.mouth else '', crew=2 if aft(k) else 1, room='Room for two kerbals, who climb in on the left.' if aft(k) else 'Room for one kerbal, who climbs in on the left.', h=k.L/2, front='' if ('nose',) in k.bits else f'\tnode_stack_top = 0.0, {k.L/2:.3f}, 0.0, 0.0, 1.0, 0.0, 1\n', back=-next((b[1] for b in k.bits if b[0] == 'joint'), (e[3]+e[4])/2), mass=k.kg/1000, cost=k.cost+round(units*.8), fuel=TANK.format(units)+(TANK.format(round(units*11/9)).replace('LiquidFuel', 'Oxidizer') if ('oxidizer',) in k.bits else '') if units else ''))

IVA = 'iva' in sys.argv[3:]
if __name__ == '__main__':                              # the .mu add-on can only be started once per run
    import subprocess
    if len(sys.argv) > 2:
        before = crew_seat.places(*sys.argv[1:3]); build(*sys.argv[1:3])
        if not IVA: open(f'{sys.argv[1]}/cockpit_{sys.argv[2]}.cfg', 'w').write(config(sys.argv[2])); subprocess.run([sys.executable, __file__, *sys.argv[1:3], 'iva'], check=True); subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'crew_fit.py'), *sys.argv[1:3]], check=True); crew_seat.again(*sys.argv[1:3], before)          # and the place of the kerbal seen from outside, which the seat follows
    else: [subprocess.run([sys.executable, __file__, sys.argv[1], q], check=True) for q in PARTS]
