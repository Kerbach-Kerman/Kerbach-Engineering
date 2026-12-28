# He 111 H cockpit: measurements, paused before noses/he111.py was written (delete this file when it is built)
Done: big_shapes.py, big_cockpits.py, big_cockpit_sheet.py can take a lopsided nose (q['port'] = second body, Patch.sides, wide/fit with m=-1). NOT RUN YET: rebuild the other noses first and check they stay byte for byte the same.
Drawings: cockpit-research/bombers/he111/He111-1.gif and -2.gif (82.5 px/m). Crew in this piece by the cabin drawing: 2 (pilot left, observer/bombardier right). io_object_mu is in jet-kit.zip.

SHAPE, metres (x from tip, z=0 at the widest line of sections E and Zh), L 2.88 (station E, bulkhead behind the seats), station Zh x 1.73.
- Plan: write own nets (superellipses), not body(). Right half side = h+c, left half = h-c (c = offset of the nose to starboard, may make left values negative at the crown).
- c: .138 to the ring, .127@.47 .10@.75 .04@1.09 .015@1.62 0@1.76. h: .467@.45 .595@.75 .695@1.09 .78@1.62 .805@1.73 .86@2.85.
- Ball: circle sections, centre z -.111, r = .467*sqrt(1-(1-s/.456)^2), ring at s=.456 (a grid row of 241). Ring leans: x = s - .153*w*(z+.111), w 0 at the tip, 1 at the ring, 0 from s 1.1.
- Crown after the ring (x,z): .378 .354, .436 .40, .509 .448, .582 .497, .655 .545, .727 .582, .8 .63, .945 .691, 1.091 .752, 1.236 .80, 1.382 .848, 1.527 .873, 1.745 .921, 2.1 .975, 2.5 1.01, 2.88 1.03
- Belly: .52 -.576, .655 -.642, .727 -.679, .8 -.715, 1.03 -.804, 1.32 -.895, 1.53 -.96, 1.745 -1.018, 2.27 -1.087, 2.88 -1.131
- Widest height -.111 at the ring to 0 at Zh. Roundness n: 2 at the ring, top 2.6 / bottom 2.5 at Zh, top 2.4 at E.
- Hatch (left roof, own raised patch, .055 high): x 1.806-2.824, side .015-.67, window x 1.94-2.57 side .087-.596; two rails x 2.72-2.88 at side 0 and .66.
- Bomb sight pod: x .81-1.28, .145 to the right, half width .11, bottom z -1.056. No nose gun: boss at the ball, front view .155 below its centre.

WINDOWS, enlarged-pixel polygons.
Ball, front view, offsets from its centre in px at 577/m: upper ribs (+-172,182) (142,82) (97,-8) (37,-83); lower ribs (+-157,-183) (37,-118); 4 panes.
RIGHT, side: x=(1512-X)/495, z=(612-Y)/495
 roof front, stringer (1300,447)-(990,330) up to a centre bar | (990,352)(1300,475)(1292,520)(990,502) | (990,530)(1290,545)(1270,688)(990,722) | (965,352)(965,498)(683,490)(683,275) | (965,530)(965,728)(795,745)(795,518) | (765,532)(765,712)(688,712)(688,535)
 (632,197)(632,275)(365,250)(365,165) | (632,300)(632,462)(370,432)(370,270) | (315,160)(315,240)(125,220)(125,145) | (315,265)(315,428)(125,408)(125,245)
 roof (x, side): 1.50-1.70 x .10-.55; 1.83-2.39 x .165-.28; 2.47-2.83 x .165-.28
 below, x=(X-110)/495, side=(Y-453)/495: (460,605)(560,600)(645,650)(645,735)(460,735) | (675,660)(835,540)(835,730)(675,730)
LEFT, side: x=(X-248)/412.5, z=(395-Y)/412.5
 roof front, stringer (410,295)-(690,195) | (425,315)(685,208)(685,395)(440,398) | (450,412)(543,412)(543,550)(465,512) | (555,415)(688,415)(688,600)(555,560) | (705,410)(900,410)(900,645)(705,610) | (703,200)(955,135)(955,292)(703,305) | (703,322)(955,312)(955,390)(703,395)
LEFT, side behind Zh: x=(X-50)/495, z=(613-Y)/495: (930,315)(1080,300)(1080,470)(930,485) | (1102,300)(1320,272)(1320,450)(1102,465) | (1368,265)(1445,260)(1445,430)(1368,437)
LEFT, below: x=(X-110)/495, side=(453-Y)/495: (378,300)(472,268)(472,348)(392,375) | (492,250)(645,205)(645,305)(492,348) | (667,195)(898,140)(898,255)(667,300) | (400,395)(470,370)(470,440)(395,440) | (490,362)(645,322)(645,435)(490,437) | (665,318)(895,275)(895,360)(880,385)(815,390)(775,430)(665,435)
LEFT roof (x, side): (1.55,.04)(1.71,.04)(1.71,.50)(1.68,.55)(1.55,.52)

FURNITURE: pilot's eyes (2.45, -.37, .52), observer's (2.55, .34, .52); floor -.73 behind x 1.62; couch x .98-2.17, side .02-.55, top z -.42; roof instrument panel x 1.46, z .54-.82, 1.13 wide; small panel x 1.46, side -.37, z -.02-.25, .36 wide; wheel x 1.78 z .12; pedals x 1.25-1.4, z -.4; throttle box on the left wall x 1.7-2.3, z -.1-.1. The way in must be on the left, above the wing root: x 2.3, z .55.
