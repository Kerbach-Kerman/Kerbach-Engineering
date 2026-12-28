# SM.79 cockpit: measured, NOT BUILT YET (paused 2026-12-28)
Turn this into noses/sm79.py, then delete it. Metres; x = behind the firewall (front joint), z = up from the nose engine's thrust line, y = side.
Drawing: airwar.ru/other/draw/sm79.zip, 1:72 at 600 dpi, 329 px a metre; scans, metre-grid pictures (gA side, gT top, gF front, gS sections) and grid.py/g2.py in the project files, cockpit-research/bombers/sm79/.

## Plan (Claude's choices)
- Length 3.87: firewall to just behind the rear gunner's opening in the hump. Front node (x 0, z 0), size 1, for the nose engine; rear node at z .25, size 2. Guns left off.
- 4 kerbals: two pilots side by side (sourced: Wikipedia), radio operator at the back of the hump (airpages.ru), flight engineer beside the operator behind the pilots (from memory, seat not sourced). The list said 2, for pilots only.
- One net, no patches: own strips as skin_of() in tb3.py: belly, corner, side, shoulder up to P2, top from P2 to the crown; creases at the strips' joints. Rows held at x 1.15 (foot of the windscreen).
- Needed in shared big_cockpits.py, only for noses with q['front']: no collapsing of the tip in patch(), a front face, node_stack_top; and CanopyHull points from the net when there are no patches. Then rebuild the other noses: must stay byte for byte the same. Z.1007 needs the same.
- Engine to show on it: the Mercury (the real Alfa Romeo 126 comes from Bristol's radials; from memory). Real cowl: radius .71, its rear edge at x -.25.

## Half sections: (y, z) read off side, top, front view and sections A, B, V, G
| x | crown | top strip, then P2 | shoulder | side: half width, from, to | belly: flat to y, z |
|---|---|---|---|---|---|
| 0 | .675 | (.15,.66) (.30,.61) P2 (.47,.505) | (.60,.35) | .69, .02, -.04 | .05, -.74 |
| .57 | .742 | (.15,.73) (.30,.675) P2 (.47,.565) | (.625,.44) | .705, .05, -.40 | .15, -.80 |
| 1.15 | .825 | (.15,.815) (.30,.795) P2 (.47,.765) | (.675,.59) | .715, .30, -.55 | .45, -.856 |
| 1.385 | 1.065 | nearly flat, P2 (.48,1.035) | (.655,.87) (.685,.78) | .72, .50, -.60 | .5, -.86 |
| 1.73 | 1.325 | flat to .16, straight to P2 (.52,1.11) | (.63,.95) (.69,.80) | .715, .60, -.72 | .58, -.87 |
| 2.05 | 1.487 | (.12,1.475) (.25,1.40) P2 (.43,1.26) | (.62,1.08) (.70,.92) | .725, .72, -.72 | .58, -.87 |
| 2.6 | 1.66 | (.15,1.64) (.30,1.55) (.40,1.44) P2 (.475,1.315) | (.64,1.19) (.71,1.05) | .73, .85, -.72 | .58, -.87 |
| 2.98 | 1.713 | (.15,1.70) (.30,1.63) (.40,1.53) P2 (.49,1.36) | (.62,1.27) (.70,1.13) | .73, .90, -.72 | .58, -.87 |
| 3.70 | 1.40 | flat, P2 (.49,1.40) | (.63,1.34) (.71,1.19) | .73, 1.0, -.72 | .58, -.87 |
| 3.87 | 1.38 | flat, P2 (.49,1.375) | as 3.70 | .73, 1.0, -.72 | .58, -.87 |

Crown between them: 1.2 .885, 1.3 1.0, 1.4 1.085, 1.5 1.17, 1.6 1.25, 1.8 1.37, 1.9 1.42, 2.2 1.55, 2.4 1.615, 2.8 1.695, 3.0 to 3.1 1.715. Hump and shoulder meet in a groove from x 2.03 on. The belly's lower corner is a chamfer.
Gunner's opening: from (3.10, crown) leaning to (3.05, 1.38), back to 3.70, sides at P2; three clear sliding hoops at 3.10 to 3.23.

## Windows
- top view (x, y): lower row (1.21 to 1.36, 0 to .19) and (1.21 to 1.36, .22 to .45); upper middle (1.40,0) (1.40,.18) (1.70,.10) (1.70,0); upper outer (1.40,.22) (1.70,.14) (1.70,.49) (1.40,.45)
- side view (x, z): (1.24,.82) (1.42,1.0) (1.46,.74); (1.24,.76) (1.45,.69) (1.26,.63); (1.50,1.03) (1.76,1.07) (1.81,.80) (1.56,.73); (1.80,1.07) (2.05,1.13) (2.10,.87) (1.85,.80); (2.81,1.25) (3.08,1.285) (3.12,1.04) (2.86,1.00); (3.20,1.31) (3.47,1.345) (3.50,1.10) (3.23,1.06)

## Panel lines, side view (x, z)
(0,.35)-(3.75,1.12); (1.53,.52)-(3.73,.85); (1.53,.35)-(3.73,.55); (0,.24)-(1.53,.36) riveted; (0,-.33)-(1.14,-.41); upright at .87 (.53 to .80), 1.14 (-.41 to -.84), 1.53 (0 to .65), 3.74 (.22 to 1.12); (2.04,1.48)-(2.18,.80); (2.71,1.68)-(2.51,.87); (2.76,1.30)-(2.79,.92); hatch .34 to .82, -.38 to .27. Rivets only, x 0 to 1.14: z .12, -.14, -.31, -.58, -.74; on the deck y .34 and .47. Deck panel x .83 to 1.17, y 0 to .30.

## Inside (cockpit sketch on the second sheet)
Floor z .16 from x .95; panel at x 1.24, z .40 to .80; middle panel .16 to each side with four rows of three instruments and three throttles; wheels on columns at y .36; pilots' eyes about (1.95, +-.36, 1.02); engineer (2.85, -.36, 1.08), radio operator (2.95, .36, 1.08), both my estimate. Wind-driven generator on the right side, x 2.0 to 2.6, y .87, z .40.
