# Real aircraft engine figures, about 1935 to 1950

For an aircraft engine designer in a Kerbal Space Program part mod. Researched 29 December 2026.

## The answer in short

1. **Size sets the cost and weight.** American engines cost about $9 to $13 per takeoff horsepower and weighed about 0.50 to 0.56 kg per horsepower (the small, old R-1340: 0.65). Prices are in 1943 dollars, with each engine at the same production stage. A second row of cylinders changes cost and weight per litre by only about 10%.
2. **The turbocharger matters most for altitude power.** At 25,000 ft it gives about 1.8 times the power of the baseline supercharger, for about 25% more engine weight. A two-stage supercharger gives about 1.5 times for 11 to 15% more weight. A second supercharger speed gives about 1.15 times for 1 to 2%.
3. **The H-24 layout is the most expensive engine choice,** about 2.6 times the baseline cost per litre, and it gives the most power per litre. The cost rests on one weakly sourced British price list.
4. **Liquid cooling is not lighter once installed.** The cooling system adds about 22% of the bare engine weight, or 36 to 40% when the engine also has an aftercooler.
5. **Contra-rotating propellers are the most expensive propeller choice,** about 3.5 times a three-blade propeller, for 0 to 6% more efficiency.
6. **Production run changes price as much as most design choices.** Price fell about 10% each time the number built doubled.

**Weakest parts:** all of Table 6 (combat damage), the prices of single features in Table 2, contra-rotating and one-blade propellers in Table 3, and drivetrain cost in Table 4. Where nothing reliable was found, the tables say so.

## How to read this

- **documented** = the source states the figure. **calculated** = arithmetic on documented figures, with the inputs shown. **estimate** = a reasoned guess by this document, with its basis. **WEAK** after a mark means the figure was seen only second-hand, for example quoted on a forum.
- Every row has an ID, such as 2.5. Table 7 names the rows that each multiplier rests on.
- Weights are dry. For American engines they come from the US Air Force list *Model Designations of USAF Aircraft Engines*, whose column is headed "weight (dry) without accessories". Power is takeoff power unless a row says otherwise. 1 lb = 0.4536 kg.
- "Range" is the spread between real examples, or between sources, not a statistical error.

## How the prices were put on one footing

**1. Same money.** Every price is shown as printed, then in **1943 US dollars**.

- American prices are divided by the US wholesale price index for metals and metal products for the same fiscal year ([source][WPIM]). A fiscal year runs from July to June.
- British and German prices are first turned into dollars **of the same year** at a purchasing power rate for engineering goods, not at the official exchange rate. The same US index then brings them to 1943. British or German inflation is not applied again afterwards, so inflation is not counted twice.

| Fiscal year | 1940 | 1941 | 1942 | 1943 | 1944 | 1945 | 1946 |
|---|---|---|---|---|---|---|---|
| US metals index, 1943 = 100 (used) | 91.5 | 93.6 | 98.6 | 100.0 | 99.9 | 100.2 | 102.9 |
| US all goods, 1943 = 100 (check only) | 75.8 | 78.3 | 91.8 | 98.4 | 100.3 | 101.6 | 104.5 |

| Foreign money | Purchasing power rate, typical | Low to high | Official rate | One pound or mark in 1943 dollars, typical (low to high) |
|---|---|---|---|---|
| Pound, 1941 | $2.87 | 2.34 to 4.03 | $4.03 | $3.00 (2.44 to 4.21) |
| Pound, 1942 | $2.92 | 2.46 to 4.03 | $4.03 | $2.92 (2.46 to 4.03) |
| Pound, 1945-46 | $2.77 | 2.46 to 4.03 | $4.03 | $2.61 (2.24 to 3.80) |
| Reichsmark, 1941 | $0.246 | 0.19 to 0.40 | $0.40 | $0.257 (0.20 to 0.42) |

All of these rates are **calculated**. They start from a 1935-36 comparison of factory prices for engineering goods ($3.90 per pound; 17.6 marks per pound; [source][PPP], [German detail][PPPG]) and are carried forward with each country's price index: Britain [1938][BOT38], [1941][BOT41], [1945][BOT45], [check][UKW]; [Germany][DEW]; United States [metals][WPIM], [all goods][WPIA]. Official rates: [pound][BOE], [mark][RMFX]. The high end of each range is the official rate.

To redo it: price x rate of that year / US index of that year x 100. Example: £1,480 x 2.765 / 105.95 x 100 = $3,862, where 105.95 is the 1945-46 average of the calendar-year index.

**2. Same point in production.** The point chosen is **about the 10,000th engine built, counting all makers**. It is late enough to be past prototypes and early enough that most of these engines reached it. Each price row shows how many had been built. When a price comes from another point, it is moved with a learning rule of **10% cheaper each time the number built doubles** (row 1.34) and marked **estimate**, with the raw price beside it. Engines that cannot be matched are listed in Table 1E and left out of the comparison.

**3. How far off this could be (estimate).** American prices for 1942 to 1945: about 10% either way. For 1939 to 1941 the true American figure could be up to 20% higher. British: 20% either way, or up to 45% higher if the official rate is the right one. German: from 25% lower to 60% higher.

**Warning.** The bigger problem is that the lists do not cover the same things. Near the end of the war a Packard-built Merlin was $17,558 on the American list. A comparable British one was £1,840, or about $4,800. No exchange rate explains a gap of 3.6 times. **Compare engines inside one country's list, never across lists.** The multipliers in Table 7 do that.

## Table 1. Cost of real engines

### 1A. American engines, same money and same production point

Price source: [AAF Statistical Digest 1946, Table 68, p. 112][D68], average unit cost of engines on Army Air Forces contracts, by fiscal year. It does not say whether accessories or spares are included. It averages all versions of a type, so the price per horsepower and per kg use one common version, named in the row. Built counts are **calculated** from [Digest Table 69][D69], [Pratt & Whitney][PWP] and [Wright][WRP] lists. The range covers the price one year earlier or later, because contracts were signed months before engines arrived. The two Packard rows come from [R. J. Neal][NEAL].

Marks: printed prices are **documented**; everything in 1943 dollars, per hp and per kg is **calculated**, except the R-4360, which is an **estimate**.

| ID | Engine | Price as printed | Built by then (against 10,000) | 1943 $, typical | 1943 $, range | Version, hp, dry kg | $ per hp | $ per kg | Mark |
|---|---|---|---|---|---|---|---|---|---|
| 1.1 | **P&W R-1340** | $6,322, FY1941 | 8,700 (0.9x) | $6,754 | $6,168 to $6,754 | R-1340-AN-1, [I19][M19]: 600 hp, 392 kg | 11.26 | 17.2 | calculated |
| 1.2 | **Wright R-1820** | $10,073, FY1941 | 9,200 to 11,500 (1.0x) | $10,762 | $9,633 to $10,762 | R-1820-97, [I39][M39]: 1,200 hp, 596 kg | 8.97 | 18.0 | calculated |
| 1.3 | **P&W R-1830** | $12,320, FY1941 and $9,629, FY1942 | 7,000 and 13,300 (1.0x) | $11,464 | $9,766 to $13,162 | R-1830-92, [I41 to I43][M43]: 1,200 hp, 665 kg | 9.55 | 17.2 | calculated |
| 1.4 | **Wright R-2600** | $14,540, FY1942 | 9,800 (1.0x) | $14,746 | $14,746 to $17,632 | R-2600-13, [I48][M48]: 1,700 hp, 898 kg | 8.67 | 16.4 | calculated |
| 1.5 | **P&W R-2800** | $20,885, FY1943 | 13,600 (1.4x) | $20,885 | $20,885 to $23,067 | R-2800-43, [I50 to I52][M51]: 2,000 hp, 1,043 kg | 10.44 | 20.0 | calculated |
| 1.6 | **Wright R-3350** | $24,496, FY1945 | 12,300 (1.2x) | $24,447 | $24,274 to $24,465 | R-3350-23, [I55][M55]: 2,200 hp, 1,210 kg | 11.11 | 20.2 | calculated |
| 1.7 | **P&W R-4360** | $40,638, FY1942 to FY1946 | 0 to 539 (under 0.05x) | about $26,000 | $21,500 to $32,700 | R-4360-4, [I60][M60]: 3,000 hp, 1,544 kg | 8.67 | 16.8 | estimate |
| 1.8 | **Allison V-1710** | $12,239, FY1942 | 7,600 (0.8x) | $12,413 | $12,413 to $17,234 | V-1710-81, [I30 to I33][M30]: 1,200 hp, 613 kg | 10.34 | 20.2 | calculated |
| 1.9 | **Packard V-1650, all versions** | $16,919, FY1943 | 7,300 (0.7x) | $16,919 | $16,919 to $21,314 | V-1650-1, [I25][M25]: 1,300 hp, 689 kg | 13.01 | 24.5 | calculated |
| 1.10 | **Packard V-1650, single-stage, without Rolls-Royce royalty** | $14,332, June 1943 | 12,000 single-stage (1.2x) | $14,332 | $13,299 to $18,360 | V-1650-1, [I25][M25]: 1,300 hp, 689 kg | 11.02 | 20.8 | calculated |
| 1.11 | **Packard V-1650, two-stage with aftercooler, without royalty** | $14,665, June 1944 | 10,650 two-stage (1.1x) | $14,680 | $12,523 to $15,867 | V-1650-7, [I25][M25]: 1,490 hp, 767 kg | 9.85 | 19.1 | calculated |

- **R-1820 is the baseline engine for Table 7.** It is a single-row, air-cooled radial with a single-stage, single-speed supercharger. The -97 also fed from a separate turbocharger, which is not in this weight. The two-speed R-1820-87 has the same weight and takeoff power.
- **R-4360:** 10,000 were not built until 1952. The Digest shows one price in three different years, for only a few hundred engines. $26,000 moves it to the 10,000th engine with the learning rule: 40,638 x (10,000/539) to the power -0.152. The raw price is $40,638, or $13.55 per hp. The low end counts from 152 built by the end of 1945. The high end uses a flatter rule of 5% per doubling.
- The versions named for the R-2600, R-2800 and V-1650-1 have two-speed superchargers, which adds about 1 to 2% to their weight.
- **V-1650, all versions** probably includes a Rolls-Royce royalty of $3,000 to $4,000, because Neal's price plus that royalty matches the Digest (inference). The two Packard rows are better for comparing designs.
- The R-1340 dates from 1926, so its price is that of a mature design.

### 1B. The same engines in their busiest wartime year

A second common point, for a game set in full wartime production. Prices **documented** ([Digest Table 68][D68]; [Neal][NEAL]), 1943 dollars **calculated**. The R-4360 had no such year before 1946.

| Engine | Printed price | Year | 1943 $ | $ per hp (same hp as above) |
|---|---|---|---|---|
| R-1340 | $5,927 | FY1943 | $5,927 | 9.88 |
| R-1820 | $8,920 | FY1944 | $8,929 | 7.44 |
| R-1830 | $8,558 | FY1944 | $8,567 | 7.14 |
| R-2600 | $15,704 | FY1944 | $15,720 | 9.25 |
| R-2800 | $18,226 | FY1944 | $18,244 | 9.12 |
| R-3350 | $24,496 | FY1945 | $24,447 | 11.11 |
| V-1710 | $11,268 | FY1943 | $11,268 | 9.39 |
| V-1650, all versions | $17,555 | FY1944 | $17,573 | 13.52 |
| Packard single-stage, no royalty | $13,286 | FY1944 | $13,299 | 10.23 |
| Packard two-stage, no royalty | $14,600 | FY1945 | $14,571 | 9.78 |

**All years as printed** (nominal dollars, documented, [Digest Table 68][D68]):

| Engine | Before FY1941 | 1941 | 1942 | 1943 | 1944 | 1945 | 1946 |
|---|---|---|---|---|---|---|---|
| R-1340 | - | 6,322 | 6,082 | 5,927 | 6,143 | 5,862 | 6,586 |
| R-1820 | 8,814 | 10,073 | 9,901 | 9,004 | 8,920 | - | - |
| R-1830 | 11,151 | 12,320 | 9,629 | 8,429 | 8,558 | 8,751 | - |
| R-2600 | 15,590 | 16,504 | 14,540 | 13,451 | 15,704 | 15,831 | - |
| R-2800 | 18,370 | 24,923 | 22,744 | 20,885 | 18,226 | 20,441 | - |
| R-3350 | - | - | 24,467 | 24,274 | 24,441 | 24,496 | - |
| R-4360 | - | - | 40,638 | - | 40,638 | - | 40,638 |
| V-1710 | 17,698 | 16,131 | 12,239 | 11,268 | 10,561 | 13,176 | 26,824 |
| V-1650 | - | 20,185 | 21,016 | 16,919 | 17,555 | 17,558 | - |
| V-3420 (twin V-12) | - | - | - | - | 29,748 | - | - |

### 1C. British engines

Price source: [National Archives file AVIA 15/2389, as quoted by G. Sinclair][AVIA], prices of 1945-46. **documented, WEAK**: one archive list, seen only through a forum post, with no second source. The post does not say what the prices cover. Built counts: [Merlin][UKM], [others][UKP]. Moving a price to the 10,000th engine makes it an **estimate**; the raw price is beside it.

"American-list equivalent" is an **estimate** for the game: the British price ratio to the Merlin 25, times the Packard single-stage price in row 1.10. For the Sabre the ratio is 2.4 at the same stage, 2.0 from manufacturing time (row 2.37) and 3.75 as printed.

| ID | Engine | Price as printed | Built by then (against 10,000) | Pounds at the 10,000th | 1943 $, typical (range) | hp, dry kg | 1943 $ per hp | 1943 $ per kg | American-list equivalent | Mark |
|---|---|---|---|---|---|---|---|---|---|---|
| 1.12 | **RR Merlin 24 and 25, single-stage, two-speed** | £1,460 and £1,480 | 105,000 (10.5x) | about £2,100 (1,870 to 2,380) | $5,480 ($4,186 to $9,053) | 1,620 takeoff (Merlin 24), 658 kg [AEW][AEWM] | 3.38 | 8.3 | $14,300 | estimate |
| 1.13 | **RR Merlin 67, 72, 76, two-stage, aftercooled** | £1,840 | 105,000 family; 30,300 at Derby | about £2,400 (2,170 to 2,630) | $6,263 ($4,857 to $10,004) | 1,705 at 5,750 ft (Merlin 66, not takeoff), 746 kg [AEW][AEWM], [manual][MAN] | 3.67 | 8.4 | $16,200 (14,700 to 17,800) | estimate |
| 1.14 | **RR Griffon, mark not given** | £2,300 | 5,800 (0.6x) | about £2,115 (2,000 to 2,300) | $5,520 ($4,477 to $8,748) | 2,035 at 7,000 ft (Griffon 61, not takeoff), 898 kg [source][GRIF] | 2.71 | 6.1 | $14,300 to $18,300 | estimate |
| 1.15 | **Napier Sabre II, H-24** | £5,550 | 5,000 (0.5x) | about £4,995 (4,700 to 5,550) | $13,036 ($10,520 to $21,110) | 2,200 takeoff, 1,070 kg [source][SABW] | 5.93 | 12.2 | about $33,800 (28,700 to 53,700) | estimate |
| 1.16 | **Bristol Hercules XVII, 14-cylinder sleeve-valve radial** | £3,180 | 60,700 family; 2,650 of this mark | left as printed | $8,299 ($7,118 to $12,096) | about 1,675, about 907 kg, class figures [Banks][BANKS] | 4.95 | 9.1 | not worked out | calculated |
| 1.17 | **Bristol Hercules 100** | £3,830 | 60,700 family; 4,250 of this mark | left as printed | $9,995 ($8,573 to $14,568) | same class figures | 5.97 | 11.0 | not worked out | calculated |
| 1.18 | **Bristol Pegasus XVIII, 9-cylinder single-row radial** | £1,596 | 15,700 or more (1.6x) | left as printed | $4,165 ($3,572 to $6,071) | 965 takeoff, 504 kg, Pegasus family [source][PEG] | 4.32 | 8.3 | not worked out | calculated |
| 1.19 | Merlin built by Ford in Britain | £5,640 (June 1941), £2,484 (March 1942), £1,180 (end of war) | about 0, 700 and 29,000 at Ford | not used, see row 1.34 | $16,896, $7,253, $3,079 | - | - | - | - | documented, WEAK (Ritchie, quoted in [same post][AVIA]) |

### 1D. German engines

Price source: [German aircraft prices with and without engines, 1941][JU88], quoted on a forum from Groehler. Engine price is the difference divided by the number of engines, so it is **calculated, WEAK**. Whether propellers are included is not stated. No American-list equivalent is offered, because nothing links the two lists.

| ID | Engine | Price as printed | Built by then (against 10,000) | 1943 $, typical (range) | hp, dry kg | 1943 $ per hp | 1943 $ per kg | Mark |
|---|---|---|---|---|---|---|---|---|
| 1.20 | **Daimler-Benz DB 601, V-12** | RM 27,170 to 27,970, 1941 | 1,900 to 19,000, probably near [source][GENS] | $7,182 ($5,547 to $11,678) | 1,159 takeoff (DB 601 Aa; version not stated in the price list), 600 kg [source][DB601] | 6.20 | 12.0 | calculated, WEAK |
| 1.21 | **Junkers Jumo 211, V-12** | RM 30,875, 1941 | 9,200 (0.9x) [source][J211P] | $7,928 ($6,123 to $12,891) | 1,184 takeoff (B to H versions), 640 kg [source][J211] | 6.70 | 12.4 | calculated, WEAK |
| 1.22 | **BMW 132, 9-cylinder single-row radial** | RM 12,400, 1941 | not found; an old design | $3,184 ($2,459 to $5,177) | 720 takeoff (132T; version not stated in the price list), 525 kg [source][B132] | 4.42 | 6.1 | calculated, WEAK |
| 1.23 | **Daimler-Benz DB 605** | **No price found** | - | Nothing reliable. The DB 601 above is its predecessor. Do not present that price as the DB 605's | 1,455 takeoff, 756 kg [source][DB605] | - | - | - |
| 1.24 | **BMW 801** | RM 40,000, undated, described as materials cost | unknown | Left out of the comparison: no date, and it may not be a price | 1,677 takeoff, 1,012 kg [source][B801] | - | - | documented, WEAK [source][BMW003] |
| 1.25 | Labour for these two, from class figures at the 20,000th engine | In-line engines 1.25 to 1.9 hours per hp; radials 1.7 to 2.1 | 20,000 | DB 605: 1,820 to 2,760 hours. BMW 801: 2,850 to 3,520 hours | as above | - | - | class figures documented [source][CRAN]; the two engines estimate |

### 1E. Prices left out, and how price falls with production

| ID | Item | Price or figure | Why it is here | Mark and source |
|---|---|---|---|---|
| 1.26 | V-1710, single engine for France, April 1939 | $25,000 to $30,000; about $20,000 in quantity | Under about 100 built: prototype stage | documented [source][FRUS] |
| 1.27 | R-2600, first experimental, 1936 | $40,000 | Prototype | documented [source][R26CH] |
| 1.28 | R-2600-3, first 467 on contract | $10,402 each | Early, yet cheaper than later engines, so it must cover less | calculated, 4,857,582.70 / 467 [source][R26CH] |
| 1.29 | Packard Merlin, British order, Sept 1940 | $20,833 each | Order before production. Tooling not stated | calculated, 125,000,000 / 6,000 [source][OTAGO] |
| 1.30 | Merlin XX, Ford (US) offer, June 1940 | $14,500 each, tooling of $23,000,000 extra | Never built | calculated from a documented estimate [source][PM01] |
| 1.31 | Price per doubling of engines built, US | V-1710 0.92, R-1830 0.91, R-1820 0.95, R-2800 0.95, Packard Merlin 0.89 to 0.94; R-1340, R-2600 and R-3350 hardly fell | Learning rule | calculated from [Digest Table 68][D68], [Neal][NEAL] |
| 1.32 | Same, Britain | Ford Merlin 0.87 | Learning rule | calculated, WEAK [source][AVIA] |
| 1.33 | Labour hours per doubling | 0.85 German engines, 1944; 0.87 British engines | Learning rule | documented [source][CRAN] |
| 1.34 | **Rule used: price x 0.90 per doubling (0.87 to 0.95)** | Against 10,000 engines = 1.00: 1,000 = 1.42; 5,000 = 1.11; 50,000 = 0.78; 100,000 = 0.70 | Ready for the game | estimate from the three rows above |

## Table 2. Cost and weight of each feature

Percentages are of the basic engine of the same size, dry. "Pair" means two versions of one engine that differ mainly in that feature; what else differed is stated.

**No document was found that prices a supercharger stage, a second speed, a turbocharger, an intercooler, a radiator, a cowling after 1930, or a water injection kit on its own.** The cost column says so. If the game needs a placeholder, charge the same percentage as the weight. That is a game choice, not a finding.

### 2A. Superchargers, turbochargers, injection and water

| ID | Feature | Weight, typical | Weight, range | Cost | Real engines and what else differed | Mark | Source |
|---|---|---|---|---|---|---|---|
| 2.1 | Single-stage, single-speed supercharger | 0 (baseline, built into the engine) | - | 0 | R-1820-97, R-1830-92 | documented | [I39][M39], [I41 to I43][M43] |
| 2.2 | Single-stage, **two-speed** | +1.5%, about +10 kg | 0 to +1.9% on US radials; +4.7% Merlin | nothing found | R-1830-90C against -92, both 1,200 hp: +13 kg (+1.9%). R-3350 745 against 739, both 2,200 hp: +17 kg (+1.4%). R-1820-87 against -97: 0. Merlin 24 against 45 also differs in boost | calculated | [I41 to I43][M43], [E-218][E218], [I39][M39], [AEW][AEWM] |
| 2.3 | **Two-stage, two-speed**, no aftercooler, against two-speed | +9%, about +93 kg on an R-2800 | +8.6% to +9.0% | nothing found | R-2800-65 against -43, both 2,000 hp: +94 kg (+9.0%). R-2800-18 against -22, both 2,100 hp: +92 kg (+8.6%). Any radial intercooler sat in the airframe (inference) and is not counted | calculated | [I50 to I52][M51] |
| 2.4 | Same, on a V-12, against single-speed | +13% | +12.9% to +13.9% | nothing found | V-1710-93 against -85: +84 kg (+12.9%). V-1710-101 against -81: +85 kg (+13.9%). Takeoff power 1,325 against 1,200 | calculated | [I30 to I33][M30] |
| 2.5 | **Two-stage, two-speed with liquid aftercooler**, against two-speed | +11%, about +77 kg | +11.2% to +16.8% | **+10%** (+2% to +24%) | V-1650-3 against -1: +77 kg (+11.2%); takeoff 1,380 against 1,300. Merlin 66 against 24: +88 kg (+13.4%). Griffon 65 against VI: +16.8%. Cost: Packard single-stage and two-stage at the same dates, $14,332 and $15,867, then $13,286 and $14,665. The British list gives +24% | calculated | [I25][M25], [AEW][AEWM], [Griffon][AEWG], cost [Neal][NEAL], [British][AVIA] |
| 2.6 | Aftercooler or intercooler core alone | 24 kg per 1,200 hp engine | 16 to 46 kg | nothing found | Light alloy cores in Lockheed's turbo schemes; the high end is a copper core for 1,000 hp in a NACA example | documented | [Lockheed][L4217], [NACA][E102] |
| 2.7 | **Turbocharger, unit only**, GE B type (800 to 1,400 hp) | 61 kg, 10% of the engine | 60 to 66 kg | see next rows | B-2 on the B-17 (R-1820-97): 135 / 1,315 = 10.3% | weight documented, % calculated | [GE chart][TURBO], [I39][M39] |
| 2.8 | Same, GE C type (about 2,000 hp) | 107 to 111 kg, 11% | 107 to 120 kg | see next row | C-23 on the P-47 (R-2800-21): 245 / 2,265 = 10.8% | weight documented, % calculated | [GE chart][TURBO], [Lockheed][L4217] |
| 2.9 | **Turbocharger, whole installation** with ducts and intercooler | **+25%** | +14% to +29% | **about +$2,500, +20%** ($1,300 to $3,100; +13% to +24%) | P-47. High end: P-47D engine accessories 977 lb less F6F-5 318 lb. Low end: turbo and intercooler core with no ducts. Cost: turbo fighters carried that much more government-supplied equipment than others in July 1944. Ducts are probably not in it | estimate | [weights][P47A], [prices][RG18] |
| 2.10 | **Fuel injection** instead of a carburetor | +2% | +0.4% to +3.3% | nothing found | V-1710-69 against -51: +2 kg (+0.4%). R-3350-41 against -39: +25 kg (+2.1%). R-3350-57 against -23: +40 kg (+3.3%). Rated power is the same in each pair | calculated | [I30 to I33][M30], [I55 to I56][M55] |
| 2.11 | **Water or methanol injection** | +2.5% empty, +5.6% with fluid | 0 to +3.3% on the engine itself | nothing found | DC-6A: 111 kg of equipment and 132 kg of fluid for four engines. V-1650-9 against -3: +25 kg (+3.3%). R-2800-63 against -21: 0 | calculated | [DC-6A][DC6], [I25][M25], [I50 to I52][M51] |

### 2B. Cooling

"Cooling system" means radiator, coolant, pipes and shutters. Oil cooling is separate, because both kinds of engine need it.

| ID | Feature | Weight, typical | Weight, range | Cost | Real aircraft and conditions | Mark | Source |
|---|---|---|---|---|---|---|---|
| 2.12 | Air cooling | 0 (baseline) | - | 0 | Fins are part of the engine. Fan and cowling are in 2D | - | - |
| 2.13 | **Liquid cooling, chin or belly radiator**, one-stage engine | **+22%, about +135 kg** | +21.5% to +23.4%; 132 to 158 kg | nothing found | P-40E 294 lb on 1,310 lb; P-39D 322 on 1,375; P-63A 347 on 1,613; Lancaster Merlin XX 320.5 on 1,430. Coolant alone is close to half (149 of 322 lb, P-39) | weight documented, % calculated | [P-40][P40W], [P-39][P39W], [P-63][P63W], [Lancaster][LANC] |
| 2.14 | Same, two-stage engine with aftercooler | +38%, 274 to 301 kg | +36% to +40% | nothing found | P-51D 604 lb on 1,692; P-51B 663 on 1,670. Includes the aftercooler's own radiator and coolant | weight documented, % calculated | [P-51][P51W] |
| 2.15 | Same, turbocharged and aftercooled, large engine | +44%, 466 kg | one aircraft | nothing found | P-47H, Chrysler XIV-2220: 1,027 lb on 2,335 lb | weight documented, % calculated | [weight table][P47H] |
| 2.16 | Wing radiators | as chin, about +22% | +23.4% on the P-39 | nothing found | P-39 radiator in the wing centre section. No separate figure for radiators out in the wings (Bf 109, Mosquito, Spitfire) | estimate | [P-39][P39W] |
| 2.17 | Ring (annular) radiator | chin + about 82 kg | one test | nothing found | Tempest with Napier Sabre, whole power plant against chin radiator | documented, WEAK | [Napier, forum quote][ANN] |
| 2.18 | Whole installation, liquid against air, per hp, engine + cooling + cowling | +3% to +4% | -3% to +30% | nothing found | Lancaster, one document: Merlin XX 1.482 lb/hp, Hercules VI 1.434, Twin Wasp 1.425. Taylor, citing Schlaifer, says +30% at sea level for fighters and equal at 25,000 ft. **These sources disagree** | calculated; Taylor documented | [Lancaster][LANC], [Taylor p. 56][TAY] |
| 2.19 | Cooling power, either type, well designed | 2% to 2.5% of engine power | 2% to 5% | - | NACA found no marked advantage for either type. Share of whole-aircraft drag: Fw 190A-8 radial with fan 15%, Fw 190D-9 ring radiator 8.8% (WEAK) | documented | [NACA][L316], [Fw 190][MERE] |

### 2C. Engine layouts at similar power

Weight and power are for the bare engine. **The liquid-cooled rows leave out the cooling system, so add 2B.** Cost is from Table 1, at the same production point. Baseline is the R-1820 in row 1.2.

| ID | Layout | kg per hp (against baseline) | hp per litre | kg per litre | 1943 $ per hp (against baseline) | Real engine | Mark | Source |
|---|---|---|---|---|---|---|---|---|
| 2.20 | **Single-row radial** | 0.50 (1.00) | 40.2 | 20.0 | 8.97 (1.00) | R-1820-97, 1,200 hp | calculated | [I39][M39], row 1.2 |
| 2.21 | Single-row radial, small | 0.65 (1.32) | 27.3 | 17.9 | 11.26 (1.26) | R-1340, 600 hp, direct drive | calculated | [I19][M19], row 1.1 |
| 2.22 | **Two-row radial**, same power | 0.55 (1.12) | 40.0 | 22.2 | 9.55 (1.07) | R-1830-92, 1,200 hp. Also 14 cylinders for 9, and another maker | calculated | [I41 to I43][M43], row 1.3 |
| 2.23 | Two-row radial | 0.53 (1.06) | 39.8 | 21.0 | 8.67 (0.97) | R-2600-13, 1,700 hp | calculated | [I48][M48], row 1.4 |
| 2.24 | Two-row radial | 0.52 (1.05) | 43.6 | 22.7 | 10.44 (1.16) | R-2800-43, 2,000 hp | calculated | [I50 to I52][M51], row 1.5 |
| 2.25 | Two-row radial | 0.55 (1.11) | 40.1 | 22.0 | 11.11 (1.24) | R-3350-23, 2,200 hp | calculated | [I55][M55], row 1.6 |
| 2.26 | **Four-row radial** | 0.51 (1.04) | 42.0 | 21.6 | 8.67 (0.97) | R-4360-4, 3,000 hp. At the raw price of $40,638 the cost ratio is 1.51 | weight calculated, cost estimate | [I60][M60], row 1.7 |
| 2.27 | Four-row radial, later | 0.50 (1.00) | 49.0 | 24.4 | no price | R-4360 of 1948, 3,500 hp | calculated | [Taylor p. 48][TAY] |
| 2.28 | **Inline 6**, air-cooled (small only) | 0.84 (1.70) | 27.7 | 23.4 | no safe price: the Digest row that seems to be this engine is labelled R-440 | Ranger 6-440C-5, 200 hp | calculated | [Aero Digest][AD45] |
| 2.29 | Single-row radial of like size, for that row | 0.78 (1.57) | 26.9 | 21.0 | 12.15 (Digest, FY1942 $3,594) | Lycoming R-680-E3, 300 hp; R-680-B4B gives 215 hp at 223 kg | calculated | [Aero Digest][AD45] |
| 2.30 | **V-12, liquid** | 0.51 (1.03) | 42.8 | 21.9 | 10.34 (1.15) | V-1710-81, 1,200 hp | calculated | [I30 to I33][M30], row 1.8 |
| 2.31 | V-12, liquid | 0.53 (1.07) | 48.1 | 25.5 | 11.02 (1.23) | V-1650-1, 1,300 hp, two-speed | calculated | [I25][M25], row 1.10 |
| 2.32 | V-12, liquid, 1945 rating | 0.42 (0.85) | 53.5 | 22.6 | no price | V-1710-F30, 1,500 hp | calculated | [Aero Digest][AD45] |
| 2.33 | **H-24, liquid, sleeve valves** | 0.49 (0.98) | 59.9 | 29.2 | about 15.4 (1.7) by the American-list equivalent | Napier Sabre II, 2,200 hp. Cost: 2.4 times a Griffon or Merlin on the British list at the same stage | calculated | [Sabre][SABW], rows 1.12 to 1.15 |
| 2.34 | H-24, later | 0.43 (0.86) | 70.8 | 30.4 | no price | Napier Sabre VA, 2,600 hp | calculated | [Flight][FL45] |
| 2.35 | **Rotary** (First World War) | 1.23 (2.47) | 8.7 | 10.7 | no price | Bentley BR1, 150 hp; Clerget 9B: 1.33 kg/hp, 8.0 hp per litre. A different era: do not read this as layout alone | calculated | [BR1][BR1], [Clerget][CL9] |
| 2.36 | Labour, radial against in-line, per hp | - | - | - | 1.21 radial / in-line (0.89 to 1.68) | German class figures at the 20,000th engine. **This disagrees with the American prices,** where the radials are cheaper | calculated | [Cranfield][CRAN] |
| 2.37 | Labour, twin-crankshaft H-24 against V-12 | - | - | - | **more than 2** times the manufacturing time | Independent support for the Sabre price | documented | [Banks p. 440][BANKS] |

### 2D. Cowlings

| ID | Cowling | Weight, typical | Weight, range | Cost | Effect on drag or speed | Mark | Source |
|---|---|---|---|---|---|---|---|
| 2.38 | None | 0 | - | 0 | The engine added 85 lb of drag at 100 mph to a small cabin fuselage that had 40 lb without it | documented | [NACA TR 313][TR313] |
| 2.39 | **Townend ring** | 18 kg | 9.5 to 40 kg | nothing found | +6% to +11% speed over no cowling, on aircraft of about 130 to 150 mph | weight documented, % calculated | [NACA TR 414][TR414] |
| 2.40 | **NACA cowl** with gills (baseline) | 77 kg, 11% of the engine | 77 to 84 kg, 10% to 11% | about $25 in 1929, for a small aircraft | Engine drag cut by 59%. Speed 118 to 137 mph (+16%). A B-10 went from 195 to 225 mph when NACA cowls replaced rings | documented; per engine calculated | [Lancaster, Twin Wasp and Hercules][LANC], [TR 313][TR313], [NASA history][SP4219] |
| 2.41 | **Close cowl with fan**, fan only | +18 kg on top of the cowl | one maker's fan | nothing found | 2% to 5% less aircraft drag than a normal cowl (XP-42). The fan takes 1.5% to 4.5% of power, and over 200 hp (5.7%) on the B-36's R-4360. Weight of a complete installation was not found | documented; fan weight WEAK | [XP-42][TR771], [Rotol fan][ROTF], [R-4360][WHITE] |
| 2.42 | Cowling of a liquid-cooled engine | 59 kg, 9% | one aircraft | nothing found | Radiator not included | documented | [Lancaster, Merlin XX][LANC] |

## Table 3. Propellers

Baseline: a three-blade, constant-speed metal propeller for about 1,200 hp. Prices are from [US Archives RG18][RG18], a per-aircraft cost table transcribed on a newsgroup, divided by the number of propellers. The dates are July 1944 to February 1945, so the money is already 1943 dollars within 1% ([index][WPIM]). **No production counts for propellers were found, so they cannot be matched at the 10,000th unit.** Prices of the same date are compared instead, which puts them all at the same point of the war.

One of the RG18 lists is headed 28 February 1943, but it includes aircraft of 1945. It is treated here as February 1945 (inference).

### 3A. Type of propeller

| ID | Type | Cost, typical | Cost, range | Weight, typical | Weight, range | Real propeller | Mark | Source |
|---|---|---|---|---|---|---|---|---|
| 3.1 | **Wood, fixed-pitch**, 165 to 200 hp | $150 | $27 (40 hp) to $150 | 14 kg | 5 kg (85 hp) to 14.5 kg | PT-19 and UC-61 price; Fairchild 24 weight. The small one is a Sensenich | documented | [RG18][RG18], [Fairchild][F24], [Cessna][C140], [AOPA][AOPA] |
| 3.2 | **Metal, fixed-pitch** | $357 | $357 to $645 | 24 kg at 200 hp | 10 kg (85 hp) to 24 kg | PT-17 and PT-13 price; those may be ground-adjustable. Weight from a Curtiss propeller on the Widgeon | price documented, type uncertain; weight calculated | [RG18][RG18], [Widgeon][WIDG], [Cessna][C140] |
| 3.3 | **Two-position**, two-blade, 450 hp | $900 | $900 to $901 | 58.5 kg | one propeller of 1931, 500 hp | BT-13, Hamilton Standard 2D30; weight from a Lockheed Vega | documented | [RG18][RG18], [HS list][HSL], [Vega][VEGA] |
| 3.4 | **Constant-speed**, two-blade, 450 hp | $1,000 | $853 to $1,068 | 71 kg + 2.3 kg governor | one specification | AT-11 (2D30) and AT-6 (12D40) | price calculated, weight documented | [RG18][RG18], [AT-11][AT11] |
| 3.5 | **Constant-speed (Hydromatic), three-blade, about 1,200 hp. BASELINE** | **$1,550** | $850 to $2,939 | **207 kg** | 202 to 212 kg | Hamilton Standard 23E50 on B-17, C-47, B-25, C-54. In Nov 1944 they were $1,622, $1,514, $1,536 and $1,572 | price calculated; weight documented, WEAK | [RG18][RG18], [HS list][HSL], [weight][E50] |
| 3.6 | **Full-feathering**, three-blade | $2,134 in 1937 | one contract | 232 kg at 2,200 to 2,500 hp | 232 to 236 kg | Curtiss, 240 for the Army, 1937, so $2,317 in 1943 dollars (index 92.1). Weights: 33E60 on the Constellation and Martin 202. **No price of feathering alone was found** | price documented, weight calculated | [Time][TIME37], [Constellation][CONN], [Martin][M202] |
| 3.7 | Feathering and reversing | nothing found | - | 255 kg | 251 to 259 kg | 43E60 on the same two aircraft | calculated | [Constellation][CONN], [Martin][M202] |
| 3.8 | What constant speed buys | - | - | - | - | Spitfire I, June 1940, against two-position: takeoff run 30% shorter, climb to 20,000 ft in 7 min 42 s instead of 11 min 8 s | documented | [Smithsonian][COOKE] |

### 3B. Number of blades and diameter

| ID | Blades | Cost against 3 blades | Weight against 3 blades | Peak efficiency against 3 blades | Power it can absorb at the same diameter | Real example or basis | Mark | Source |
|---|---|---|---|---|---|---|---|---|
| 3.9 | 1 | see 3D | nothing found | **nothing found** | 0.4 (0.35 to 0.45) | Power figure extended from the rows below | estimate | [TR 640][TR640] |
| 3.10 | 2 | no price at equal power found | 0.67 | 1.00 (0.99 to 1.01) | 0.72 (0.70 to 0.75) | NACA full-scale 10 ft propellers. Weight from a rule that weight rises in line with blade count | efficiency documented; weight calculated | [TR 640][TR640], [weight rule][PWT] |
| 3.11 | 3 | 1.00 | 1.00 | 1.00 | 1.00 | baseline | - | - |
| 3.12 | 4 | 1.6 (1.3 to 1.9) | 1.33 | 0.985 (0.98 to 0.99) | 1.31 | Cost: P-51 24D50 against 23E50 on the same dates gives 1.64 to 1.87 for a more powerful engine. B-29 $3,100 and P-47 $6,000 each are far larger propellers | efficiency documented; rest calculated; cost estimate | [TR 640][TR640], [RG18][RG18], [weight rule][PWT] |
| 3.13 | 5 | no price found; 2.2 if it keeps rising as from 3 to 4 blades | 1.67 | 0.98 to 0.99 | 1.6 | No five-blade test or price found | estimate | [TR 640][TR640], [weight rule][PWT] |
| 3.14 | Diameter +15% | nothing found | +3% (0 to +3%) | see below | - | 43E60 at 13 ft 1 in and 15 ft 1 in: 553 and 571 lb. 33E60: no growth. At fixed power the hub dominates | calculated | [Constellation][CONN], [Martin][M202] |

More blades do not make a propeller more efficient. They let it absorb more power without a larger diameter.

Best possible efficiency by diameter at sea level for 1,000 hp (**calculated** from momentum theory; real propellers do worse):

| Diameter | 100 mph | 170 mph | 350 mph |
|---|---|---|---|
| 9 ft (2.74 m) | 0.75 | 0.91 | 0.99 |
| 11 ft (3.35 m) | 0.80 | 0.94 | 0.99 |
| 13 ft (3.96 m) | 0.84 | 0.95 | 0.99 |
| 15 ft (4.57 m) | 0.87 | 0.96 | 1.00 |

Formula: P = T(V + w) and T = 2 x air density x disc area x (V + w) x w; efficiency = V / (V + w).

### 3C. Contra-rotating against single

| ID | Item | Typical | Range | Real example and what else differed | Mark | Source |
|---|---|---|---|---|---|---|
| 3.15 | Propeller weight against a three-blade single | 1.45 | 1.33 to 1.55 | Six-blade Aeroproducts on the P-75A 355 kg, Curtiss C(57)615SP 335 kg, against single 33E60 232 kg and 43E60 251 kg. All for 2,000 to 2,800 hp; makers differ | calculated | [P-75A][AD7], [Curtiss][CEC], [single][CONN] |
| 3.16 | Extra engine weight for the two-shaft gear | +4% | +1.6% to +4.8% | R-2800-61 against -57: +39 kg (+3.7%). R-4360-31 against -37: +73 kg (+4.8%). XI-1430-5 against -3: +1.6% | calculated | [I50 to I52][M51], [I60 to I61][M60], [I19][M19] |
| 3.17 | Propeller cost against a four-blade single | 2.2 | 1.8 to 2.8 | P-75 $9,083 to $9,500 against P-63 $3,282 to $5,238, both Aeroproducts, same dates. The P-75 was more powerful and few were built, so this is too high as a pure design effect | calculated | [RG18][RG18] |
| 3.18 | Efficiency gain | +3% | 0 to +6% | 0% in climb and about +5% at very high speed for four blades. A wing behind the propeller already recovers about half the swirl | documented | [NACA TR 747][TR747] |
| 3.19 | Power absorbed at takeoff | +10% | +5% to +17%; up to +30% with six blades | Same tests | documented | [NACA TR 747][TR747] |
| 3.20 | Loss in the mechanism | about 135 hp | one report | Spitfire F.21 trials, 1945: no speed gain, climb slightly worse, much better handling | documented, WEAK | [forum quote][SPIT21] |
| 3.21 | Remote gearbox for two engines | 177 kg | one design | XB-42. It also joins two engines, so it is not the cost of contra-rotation alone | documented | [XB-42][XB42P] |
| 3.22 | Reliability | clearly worse, no rate found | - | XB-35: only 19 flights before the propellers were replaced. XP-56: repeated shaft breakage. XF-11: a seal failure caused a crash. **No failure rate or overhaul life in hours was found** | documented | [XB-35, XF-11][HS35], [XP-56][CEC] |

### 3D. One-blade propellers (Everel)

**No efficiency measurement was found: no NACA test and no published figure.**

| ID | Item | Figure | Conditions | Mark | Source |
|---|---|---|---|---|---|
| 3.23 | Largest certified use | 40 hp | Taylor and Piper Cub with Continental A-40 | documented | [Smithsonian][EVSI] |
| 3.24 | Largest power tried | 145 hp | Cessna Airmaster, 1937; certified but never produced | documented | [AOPA][AOPA] |
| 3.25 | Price | about $270, against about $27 for a two-blade wooden one | 1930s dollars; 10 times the price. About 100 were sold | documented | [AOPA][AOPA] |
| 3.26 | Maker's claim | 25% more thrust | Advertising, not a test | documented as a claim | [maker][EVCL] |
| 3.27 | Test in 2018 | The two-blade propeller pulled more at every power setting | Tail scale, standing still, an 80-year-old Everel. No numbers printed | documented | [AOPA][AOPA] |
| 3.28 | Weight | heavier than a two-blade wooden one | No figure found | documented | [AOPA][AOPA] |

## Table 4. Drivetrains

Weight pairs share the same maker and basic engine, and the same rating unless stated. The maker's own sheet for the V-1710-85 gives 1,452 lb **including** the shaft and gearbox ([Allison specification 165-B][A165], read directly), which agrees with the table used here.

### 4A. Weight by length

| ID | Drivetrain | Shaft length | Added weight, typical | Range | Real engines and what else differed | Mark | Source |
|---|---|---|---|---|---|---|---|
| 4.1 | Direct drive, no reduction gear | 0 | -8% against a geared engine | -8% to -15% | R-1340 geared 938 lb, direct 865 lb, both 600 hp. Small Lycoming and Continental engines differ more | calculated | [Aero Digest][AD45] |
| 4.2 | Nose reduction gear (baseline) | 0 | 0 | - | R-1820, V-1710-81 | - | - |
| 4.3 | Short extension shaft, gear still on the engine | 1.5 m | +1.9%, 11 kg | +1.5% to +3.1% | Bell YFM-1 pusher: V-1710-41 against -33, 1,350 and 1,325 lb | calculated | [Allison table][ASPEC], [length][YFM] |
| 4.4 | **P-39 type: shaft and remote gearbox** | 3 m | **+6%, 41 kg** | +4.5% to +8.3%, 29 to 52 kg | Eight Allison pairs. V-1710-85 against -81: 1,452 and 1,352 lb, both 1,200 hp. The remote version also has a larger propeller shaft | calculated | [Allison table][ASPEC], [165-B][A165], [length][P39K] |
| 4.5 | **XB-42 pusher**, per engine | 8.8 m | +16%, 116 kg | +9% (against a P-39 type drive) to +16% | V-1710-125 1,811 lb against -121 1,555 lb. Includes half of a shared contra-rotating gearbox, and a higher takeoff rating | calculated | [Allison table][ASPEC], [shaft][XB42P] |
| 4.6 | P-75: double engine, two shafts, contra-rotating box | 4.6 m each | +19%, 239 kg | +19% to +23% | V-3420-B 3,275 lb complete, 2,750 lb with no gear at all | calculated | [V-3420][OMP34] |
| 4.7 | B-36 pusher | **nothing found** | **nothing found** | - | Gear ratio 2.667 and a 19 ft propeller are documented; shaft length and weight are not | - | [B-36 propellers][B36P] |
| 4.8 | **Shaft alone, per metre** | per metre | **about 7 kg/m** | 6 to 12 kg/m | From the YFM-1, P-75 and XB-42 rows, for 1,000 to 1,700 hp at crankshaft speed, bearings included | estimate | rows above |
| 4.9 | Remote gearbox, extra over a nose gear | - | +20 kg single-rotation; 177 kg total for a two-engine contra box | - | P-39 total less 3 m x 7 kg; XB-42 | estimate; XB-42 documented | [XB-42][XB42P] |
| 4.10 | Two engines coupled to one gearbox | - | +2% against two single engines | -1% to +11% | V-3420-11 -1%; DB 610 +2%; Arsenal 24H tandem +11% | calculated | [Allison table][ASPEC], [DB 610][OMPDB] |

### 4B. Power loss, cost and reliability

| ID | Item | Typical | Range | Real example | Mark | Source |
|---|---|---|---|---|---|---|
| 4.11 | Rated power lost to a 3 m shaft and remote gearbox | 0 | 0 in all pairs | V-1710-85 and -81 have the same 1,200 hp takeoff and 1,125 hp military ratings. Rated power hides any small loss | documented | [I30 to I33][M30] |
| 4.12 | Loss in shaft bearings | 0.5% per 3 m | 0 to 1% | No measurement found | estimate | next row |
| 4.13 | Loss in a reduction gear | 1% to 2% | 1.1% to 5% | 5% was assumed by NACA in 1924. A 1980s test of a T56 turboprop gearbox measured 1.1%. No measurement from 1935 to 1950 was found | ends documented, typical estimate | [NACA 1924][TR178], [T56][T56] |
| 4.14 | Cost of a P-39 type drive | +15% on the engine | -3% to +63% | P-39 engine $13,518 against a P-38 engine $10,548 on one July 1944 list (+28%), and against a P-40 engine $13,905 (-3%). Versions and order dates differ. **No price for a shaft or gearbox alone was found** | prices documented, typical estimate | [RG18][RG18] |
| 4.15 | Reliability, in-line engine with a long shaft | good | - | P-39: no shaft failures reported. XB-42: over 600 test hours without serious trouble, but vibration in flight | documented, secondary | [P-39][P39K], [XB-42][OMP42] |
| 4.16 | Reliability, large radial with a remote contra-rotating gearbox | poor | - | XB-35: constant heavy vibration and frequent gearbox failures; grounded after 19 flights, the second aircraft after 8 | documented, secondary | [YB-35][YB35] |

## Table 5. Performance effects

### 5A. Power at sea level and at altitude

| ID | Supercharging | Engine and aircraft | Sea level, hp | Critical altitude | At 25,000 ft, hp | Kept at 25,000 ft | Mark | Source |
|---|---|---|---|---|---|---|---|---|
| 5.1 | **Single-stage, single-speed** | V-1710-81, P-51A, climb | 1,240 | 15,500 ft (1,125 hp) | 760 | 61% | documented | [flight test][P51A], [maker's sheet][A163] |
| 5.2 | Same | R-1820 of the R-1820-71 class | 1,200 | 6,900 ft (1,000 hp continuous) | 551 | 46% | altitude calculated | [E-219][E219] |
| 5.3 | Same | P&W Twin Wasp, geared supercharger only | 850 | about 8,000 ft | - | 47% (at 26,000 ft) | documented | [test][LP40] |
| 5.4 | **Single-stage, two-speed** | R-1820-87 class | 1,200 | 14,000 ft (1,000 hp) | 689 | 57% | altitude calculated | [E-219][E219] |
| 5.5 | Same | Merlin 24 | 1,610 | 9,500 ft (1,500 hp) | 896 | 56% | altitude calculated | [AEW][AEWM] |
| 5.6 | Same | Napier Sabre VA | 2,300 | 12,750 ft (2,300 hp) | 1,523 | 66% | altitude calculated | [AEW][AEWS] |
| 5.7 | **Two-stage, two-speed**, no aftercooler | V-1710-93, P-63 | 1,325 | 22,400 ft (1,150 hp) | 1,045 | 79% | altitude calculated | [I30 to I33][M30] |
| 5.8 | **Two-stage, two-speed**, with intercooler | R-2800-10W, F6F-5 | 1,905 | 23,100 ft (1,655 hp) | 1,548 | 81% | altitude calculated | [flight test][F6F] |
| 5.9 | Same, liquid aftercooler | V-1650-3, P-51B | 1,500 | 26,000 ft (1,260 hp) | 1,260 | 84% | documented | [flight test][P51B] |
| 5.10 | Same | Merlin 66 (low-altitude gears) | 1,320 | 16,000 ft (1,580 hp) | 1,163 | 88% | altitude calculated | [AEW][AEWM] |
| 5.11 | **Turbocharger** | V-1710-51/-55, P-38G | 1,200 | 22,600 ft (1,225 hp) | 1,090 | 91% | documented | [flight test][P38T] |
| 5.12 | Same | R-2800-21, P-47, climb | 2,000 | 23,800 ft (2,000 hp); 27,000 ft in level flight | 1,915 | 96% | documented | [flight test][P47T] |
| 5.13 | Same | P&W Twin Wasp, same engine as 5.3 with a turbo | 850 | about 20,000 ft | 820 (at 26,000 ft) | 96.5% | documented | [test][LP40] |

Where altitude power is calculated: power at critical altitude x air density at 25,000 ft (0.448 of sea level) / density at critical altitude. Checked against seven flight test points, this was off by -4% to +8%.

**Summary at 25,000 ft:** single-speed keeps 46% to 62% of sea-level power, two-speed 56% to 66%, two-stage 79% to 88%, turbo 91% to 97%.

### 5B. Horsepower per litre by era

| ID | Period | Air-cooled, hp per litre | Engines | Liquid-cooled, hp per litre | Engines | Mark | Source |
|---|---|---|---|---|---|---|---|
| 5.14 | About 1918 | 8.0 to 8.7 | Clerget 9B, Bentley BR1 (rotaries) | - | - | calculated | [BR1][BR1], [Clerget][CL9] |
| 5.15 | 1936 | 29.8 to 33.5 | Wright R-1820 F52 and G2 | 32.6 | Merlin I and II, 880 hp | calculated | [Wright][W36], [Banks p. 434][BANKS] |
| 5.16 | About 1941 to 1943 | 37.8 to 43.6 | BMW 801A 37.8; R-1820-97 40.2; R-1830-92 40.0; R-2600-13 39.8; R-2800-43 43.6 | 42.8 to 48.1 | V-1710-81 42.8; V-1650-1 48.1 | calculated | [BMW 801A][BMWA], Table 1 |
| 5.17 | 1945 | 37.6 to 45.0 | R-1820, R-1830, R-2600, R-2800, R-3350 | 53.5 to 70.9 | V-1710-F30 53.5; V-1710-G3R 57.1; Sabre VA 70.9 | calculated | [Aero Digest][AD45], [Flight][FL45] |
| 5.18 | 1946 to 1950 | 49.0 to 50.1 | R-4360 (1948) 49.0; R-2800-32W without water 50.1 | 65.2 to 83.3 | Merlin 65.2; Griffon 57 with water-methanol 66.5; Packard Merlin (1948) 83.3 | calculated | [Taylor][TAY], [Navy][AEL], [Banks][BANKS] |

### 5C. Specific fuel consumption, lb per hp per hour (g per kWh)

| ID | Type | Cruise, best normal | Full power | Real engine and condition | Mark | Source |
|---|---|---|---|---|---|---|
| 5.19 | Single-row radial | 0.44 (268) | no good figure | R-1820-97, 600 hp on a test stand | documented | [NACA][E5B01] |
| 5.20 | Two-row radial | 0.45 (274); range 0.43 to 0.46 | 0.78 (474) | R-1830-43 at 660 hp; B-24 at 490 to 720 hp each, and at 980 hp | documented; B-24 calculated | [NACA][L570], [B-24][B24] |
| 5.21 | Four-row radial | 0.43 (262) | 0.92 (560) dry; 0.71 (432) with water, fuel only | Cruise is from an unattributed page. Full power: R-4360-59B at 3,250 and 3,500 hp | cruise documented, WEAK; full power calculated | [cruise][R4SFC], [full power][R4360O] |
| 5.22 | V-12, liquid | 0.46 (280); range 0.43 to 0.47 | 0.70 (426) | V-1710-89/-91 in the P-38. The maker's sheet for the V-1710-81 agrees: 0.43 at best, 0.46 at 700 hp, 0.70 military, 0.75 takeoff | calculated; maker's sheet documented | [P-38 chart][P38C], [maker's sheet][A163] |
| 5.23 | H-24 | 0.52 (318) at high-power cruise | 0.56 (343) with water-methanol, fuel only | Napier Sabre VII. **Not its best economy, so do not compare it with the rows above** | calculated | [Flight][FL45] |
| 5.24 | Inline 6 | **nothing reliable found** | - | - | - | - |
| 5.25 | Rotary | 0.67 (408) | - | Clerget 9B. It also burned oil at about a fifth of its fuel weight | calculated, secondary | [Vintage Aviator][CLG] |
| 5.26 | Turbo against geared, same engine | 0.93 times | 0.91 times | P&W Twin Wasp, about 1940. **Disputed:** NACA calculated that the geared engine is 11% better at 10,000 ft once exhaust jet thrust is counted, and equal at 30,000 ft | documented; NACA calculated | [test][LP40], [NACA][E5K28] |
| 5.27 | High supercharger gear against low | 1.05 times | 1.05 times | Merlin XX at full rpm; R-2800-E +4% to +8% | calculated | [Merlin XX][MXX], [R-2800-E][CMP] |
| 5.28 | Turbo-compound (after 1945) | 0.38 (231) | - | Wright 981TC18EA at 75% power | documented | [R-3350 article][TC] |

Layout hardly changes cruise economy. Every radial and V-12 found lies between 0.43 and 0.47. Full power burns about 1.5 to 1.75 times as much fuel per horsepower as cruise, on the V-1710 and R-1830.

### 5D. Injection and water

| ID | Feature | Power gain, typical | Range | Real engine | Mark | Source |
|---|---|---|---|---|---|---|
| 5.29 | Fuel injection | 0 | 0 to +5.7% | 0 in the production pairs in row 2.10. +5.7% on a NACA test cylinder in 1932, with valve timing made for injection. **No fuel saving measured on the same engine was found** | calculated | [NACA TN 406][TN406], [I30 to I33][M30] |
| 5.30 | Water or methanol, a few minutes at low altitude | +12% | +7.5% to +17% | V-1710-75 against -51: 1,425 and 1,325 hp. R-4360-59B: +8%. R-2600-8: +11%. Banks: 2,400 to 2,800 hp | calculated | [I30 to I33][M30], [R-4360][R4360O], [R-2600][E5A29], [Banks p. 441][BANKS] |
| 5.31 | Same, turbocharged engine at 25,000 ft | +13% | one comparison | P-47 R-2800-63 with water 2,265 hp, R-2800-21 without 2,000 hp, both in level flight. The turbo also differs | calculated | [flight tests][P47T] |
| 5.32 | Same, fuel use while on | petrol per hp -13% | -13% to -23% | R-2600-8: 0.75 to 0.65; with the water counted, about 0.91 | calculated | [R-2600][E5A29], [R-4360][R4360O] |

## Table 6. Damage resistance

**This is the weakest table.** Most sources say that air-cooled engines took damage better, though row 6.3 points the other way for whole aircraft. None that could be opened gives a primary figure for how much better. The best study, [RAND RM-402, Aircraft Vulnerability in World War II (1950)][RM402], has no download, and only forum descriptions of it were read.

### 6A. Air-cooled against liquid-cooled

| ID | Comparison | Figure | What it controls for, and what it does not | Mark | Source |
|---|---|---|---|---|---|
| 6.1 | Engine lost to enemy action, Merlin against Hercules, night bombers | Merlin **more than twice** as vulnerable; over half its coolant failures were radiator hits | Said to compare Wellingtons, Halifaxes and Lancasters on the same operations. No document name, date or counts given | documented, WEAK | [forum post][V37] |
| 6.2 | Same engines, 6 Group report, July to Nov 1944 | Hercules "better protected"; Merlin cooling "notoriously prone to battle damage". No number | Same group, period and role. **Different airframes** | documented by a historian | [Harris p. 23][HARRIS] |
| 6.3 | Aircraft lost, January 1944 letter | Halifax III (Hercules) 10%; Halifax II (Merlin) 8.8%; Lancaster (Merlin) 4.2% | Whole aircraft, not engines. Only 181 Halifax III sorties; targets not stated. **It points the other way,** which shows that airframe, height and speed can outweigh the engine | documented | [Harris pp. 21-22][HARRIS] |
| 6.4 | P-47 against P-51 and P-38 under anti-aircraft fire | P-47 "much more resistant". No number | Different size, structure and missions. How the study allowed for that is not known | documented, WEAK | [forum on RAND][RAD8] |
| 6.5 | Power plant's share of US Navy losses | 22% | All air-cooled. Other posts give another order of causes | documented, WEAK | [forum on RAND][E31] |
| 6.6 | Aircraft lost once the power plant was hit | 70% (anti-aircraft); 62% (fighters) | US Navy single-engine aircraft, Sept 1944 to Aug 1945, all air-cooled. Light hits went unreported, so it is too high | documented, WEAK | [forum table][FLAK] |

### 6B. Same kind of engine, different airframe

US Navy, whole war, anti-aircraft hits only. All are air-cooled radials. **The spread shows why two aircraft types cannot prove a difference between engine types.** The report warns that uses differed and damage was under-reported.

| ID | Aircraft (engine) | Lost, of those hit | Mark | Source |
|---|---|---|---|---|
| 6.7 | SBD (R-1820) | 12% | documented | [Navy report][NACS], [yearly counts][NACS29] |
| 6.8 | TBF and TBM (R-2600) | 19% | documented | [Navy report][NACS], [yearly counts][NACS29] |
| 6.9 | F6F (R-2800) | 24% | documented | [Navy report][NACS], [yearly counts][NACS29] |
| 6.10 | SB2C (R-2600) | 27% | documented | [Navy report][NACS], [yearly counts][NACS29] |
| 6.11 | F4U and FG (R-2800) | 29% | documented | [Navy report][NACS], [yearly counts][NACS29] |

### 6C. Running after damage, protection and wear

| ID | Item | Figure | Conditions | Mark | Source |
|---|---|---|---|---|---|
| 6.12 | **How long an engine runs after losing its coolant** | **Nothing reliable found** | Forum opinions run from "a few minutes" to 15 to 20 minutes at low power. Any timer in the game is a game choice | - | [opinions][V37] |
| 6.13 | **How long an engine runs after losing its oil** | **No clean test found** | One modern R-2800 seized about 1 minute after the distress call, but a bearing had already broken up | documented, one case | [AAIB][SEAF] |
| 6.14 | P-51 losses put down to coolant loss | 3 of about 66 (4.5%) | 332nd Fighter Group, July 1944 to April 1945. Most causes were unknown | calculated | [AFHRA][332] |
| 6.15 | Protection used | Fw 190: 5 mm and 3 mm cowl rings. Bf 109G-2: radiator shut-off valves | How much they helped was not found | documented | [Fw 190][FW190], [Bf 109][G2] |

**Hours between overhauls, 1945.** This is wear, not battle damage, but it is official ([Digest Tables 103 and 104, p. 172][D104]; hours and man-hours **documented**, averages and ratios **calculated**). Aircraft in the continental US. It could drive a separate reliability value.

| Engine | Hours, average of 1945 quarters | Range | Against R-1820 | Man-hours per overhaul, early 1945 |
|---|---|---|---|---|
| R-1340 | 812 | 775 to 852 | 1.35 | 64 |
| R-1820 | 604 | 591 to 611 | 1.00 | 104 |
| R-1830 | 596 | 559 to 663 | 0.99 | 147 |
| R-2600 | 564 | 508 to 649 | 0.93 | 206 |
| R-2800 | 494 | 464 to 544 | 0.82 | 242 |
| R-3350 | 230 | 180 to 247 | 0.38 | 253 |
| V-1710 | 391 | 362 to 425 | 0.65 | 134 |
| V-1650 | 304 | 200 to 411 | 0.50 | 251 |

## Table 7. Summary multipliers

**Baseline = 1.00:** a single-row, air-cooled radial with a single-stage, single-speed supercharger, a NACA cowl, a nose reduction gear and a three-blade, constant-speed propeller. In real terms that is a Wright R-1820:

| Part of the baseline | Cost, 1943 $ | Weight | Per litre (29.8 L) |
|---|---|---|---|
| Engine | $10,762 (row 1.2) | 596 kg | $361 and 20.0 kg per litre; 40.2 hp per litre |
| NACA cowl | no price found | 66 kg (11%, row 2.40) | - |
| Propeller | $1,550 (row 3.5) | 207 kg | - |

**How to use it**

- Multipliers are for the **same displacement**, because the player chooses displacement. Cost, weight and power then scale with litres.
- **7A to 7C multiply the engine. 7D multiplies the propeller.** Work out the two separately and add them. The figure in brackets in 7D is the effect on the whole baseline set.
- "High altitude" is power at 25,000 ft against the baseline engine at 25,000 ft.
- "Fuel" is fuel per horsepower at cruise. Full power is 1.5 to 1.75 times that, on the two engines with good data (V-1710 and R-1830).
- "Toughness" is resistance to combat damage. **"no data" means leave it at 1.00, or set it as a game choice.**
- "no price" means nothing reliable was found.
- Ranges are in brackets. The multipliers are **estimates** rounded from the rows named. Confidence is given as cost / weight / power where they differ.

### 7A. Engine layout, bare engine (add the cooling system from 7C)

| ID | Choice | Cost | Weight | Sea-level power | High-altitude power | Fuel use | Toughness | Confidence | From rows |
|---|---|---|---|---|---|---|---|---|---|
| 7.1 | **Single-row radial** | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | baseline | 1.2 |
| 7.2 | **Two-row radial** | 1.10 (0.96 to 1.26) | 1.10 (1.05 to 1.14) | 1.02 (0.99 to 1.08) | 1.02 (0.99 to 1.08) | 1.00 (0.97 to 1.05) | no data | medium / high / high | 1.3, 1.4, 1.5, 1.6, 2.22, 5.20 |
| 7.3 | **Four-row radial** | 1.05 (0.83 to 1.58) | 1.10 (1.08 to 1.22) | 1.05 (1.04 to 1.22) | 1.05 (1.04 to 1.22) | 1.00 | no data | low / medium / medium | 1.7, 2.26, 2.27, 5.21 |
| 7.4 | **Inline 6**, air-cooled (against a small radial of the same displacement) | no price | 1.15 (1.12 to 1.17) | 1.20 (1.03 to 1.44) | 1.20 | no data | no data | low; small engines only | 2.28, 2.29 |
| 7.5 | **V-12, liquid** | 1.35 (0.88 to 1.47) | 1.15 (1.09 to 1.28) | 1.20 (1.06 to 1.33) | 1.20 (1.06 to 1.33) | 1.02 (0.98 to 1.07) | **0.50 engine alone, or 0.82 whole aircraft** (use one, not both) | medium / high / medium; toughness low | 1.8, 1.10, 2.30, 2.31, 2.32, 2.36, 5.22, 6.1, 6.5 |
| 7.6 | **H-24, liquid** | 2.60 (2.17 to 4.06) | 1.46 (1.46 to 1.52) | 1.55 (1.49 to 1.76) | 1.55 (1.49 to 1.76) | no data | as V-12; nothing on the H-24 itself | medium-low / medium / medium | 1.15, 1.12, 2.33, 2.34, 2.37 |
| 7.7 | **Rotary** (1918 technology) | no price | 0.53 | 0.21 (0.20 to 0.22) | no supercharger; nothing found | 1.50 | no data | low: mostly era, not layout | 2.35, 5.14, 5.25 |

How 7A was worked out: each engine's cost, weight and power per litre from Table 1 or 2C, divided by the R-1820's in the box above. The low end of the V-12 cost is the German labour ratio instead (1 / 1.21 x 1.06 for power = 0.88). The H-24 cost is the American-list equivalent in row 1.15, divided by 36.7 litres.


### 7B. Supercharging, fuel system and water

| ID | Choice | Cost | Weight | Sea-level power | High-altitude power | Fuel use | Toughness | Confidence | From rows |
|---|---|---|---|---|---|---|---|---|---|
| 7.8 | **Single-stage, single-speed** | 1.00 | 1.00 | 1.00 | 1.00 (keeps 54% of sea-level power) | 1.00 | 1.00 | baseline | 2.1, 5.1, 5.2 |
| 7.9 | **Single-stage, two-speed** | no price | 1.02 (1.00 to 1.05) | 1.00 | 1.15 (1.10 to 1.25) | 1.00 in low gear, 1.05 in high | no data | - / high / medium | 2.2, 5.4, 5.5, 5.6, 5.27 |
| 7.10 | **Two-stage, two-speed**, no aftercooler | no price | 1.11 (1.09 to 1.14) | 1.00 | 1.45 (1.35 to 1.60) | 1.05 in high gear | no data | - / high / medium | 2.2, 2.3, 2.4, 5.7 |
| 7.11 | **Two-stage, two-speed, with aftercooler** | 1.10 (1.02 to 1.24) | 1.14 (1.11 to 1.19) | 1.00 | 1.55 (1.35 to 1.70) | 1.05 in high gear | no data | medium-high / high / medium | 2.5, 1.10, 1.11, 5.8, 5.9, 5.10 |
| 7.12 | **Turbocharger**, complete with ducts and intercooler | 1.20 (1.13 to 1.24) | 1.25 (1.14 to 1.29) | 1.00 | 1.80 (1.45 to 2.05) | 0.95 (0.93 to 1.05), disputed | no data | low / low / high | 2.7, 2.8, 2.9, 5.3, 5.11, 5.12, 5.13, 5.26 |
| 7.13 | **Fuel injection** | no price | 1.02 (1.00 to 1.03) | 1.00 (1.00 to 1.06) | 1.00 | 1.00; no saving found | no data | - / high / medium | 2.10, 5.29 |
| 7.14 | **Water or methanol injection**, a few minutes only | no price | 1.03 empty, 1.06 filled | 1.12 (1.08 to 1.17) | 1.00 geared; 1.13 turbo | 1.00 at cruise; petrol 0.87 while on | no data | - / medium / medium | 2.11, 5.30, 5.31, 5.32 |
| 7.15 | Turbo-compound (after 1945) | no price | no pair used | - | - | 0.86 | no data | low | 5.28, 5.19 |

The two-speed gain of 1.15 is measured on the R-1820 at one continuous rating. The turbo figure of 1.80 sits between flight tests of the same basic V-1710 (1.43) and a controlled test on one engine (96.5 / 47 = 2.05).

### 7C. Cooling, cowling and drivetrain

| ID | Choice | Cost | Weight | Sea-level power | High-altitude power | Fuel use | Toughness | Confidence | From rows |
|---|---|---|---|---|---|---|---|---|---|
| 7.16 | **Air-cooled, NACA cowl** | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | baseline | 2.12, 2.40 |
| 7.17 | **Liquid, chin or belly radiator** (with its own cowling) | no price | 1.18 (1.17 to 1.20) | 1.00 | 1.00 | 1.00 | in the V-12 row | - / high / - | 2.13, 2.42, 2.19 |
| 7.18 | Same, with an aftercooler | no price | 1.32 (1.31 to 1.34) | 1.00 | 1.00 | 1.00 | in the V-12 row | - / medium / - | 2.14, 2.42 |
| 7.19 | **Liquid, wing radiators** | no price | 1.18 | 1.00 | 1.00 | 1.00 | no data; larger exposed area is worse | - / low / - | 2.16 |
| 7.20 | **Liquid, ring radiator** | no price | 1.25 | 1.00 | 1.00 | 1.00 | no data | - / low / - | 2.17 |
| 7.21 | **No cowling** | about 1.00 | 0.90 | 1.00 | 1.00 | 1.00 | no data | - / medium / -. Drag up by about half on a small aircraft | 2.38, 2.40 |
| 7.22 | **Townend ring** | no price | 0.93 (0.91 to 0.96) | 1.00 | 1.00 | 1.00 | no data | - / medium / -. Slower than a NACA cowl | 2.39 |
| 7.23 | **Close cowl with fan** | no price | 1.03 (fan only) | 0.98 (0.94 to 0.99) | 0.98 | 1.02 | no data | - / low / medium. Aircraft drag 0.95 to 0.98 | 2.41 |
| 7.24 | Direct drive, no gear | no price | 0.92 (0.85 to 0.92) | 1.00 | 1.00 | 1.00 | no data | - / high / - | 4.1 |
| 7.25 | **Short shaft, 1.5 m** | no price | 1.02 (1.02 to 1.03) | 1.00 | 1.00 | 1.00 | no data | - / medium / medium | 4.3 |
| 7.26 | **3 m shaft and remote gearbox** (P-39) | 1.15 (1.00 to 1.30) | 1.06 (1.05 to 1.08) | 1.00 (0.99 to 1.00) | 1.00 | 1.00 | no data | low / high / medium | 4.4, 4.11, 4.12, 4.14 |
| 7.27 | **Long pusher shaft, 9 m**, with a share of a contra box (XB-42) | no price | 1.16 (1.09 to 1.16) | 0.99 (0.97 to 1.00) | 0.99 | 1.01 | no data | - / medium / low | 4.5, 4.12 |

The cooling and cowling weights are worked out as (engine + cooling system + its cowling) / (engine + NACA cowl). For example (1 + 0.22 + 0.09) / 1.11 = 1.18.

### 7D. Propellers (multiply the propeller, not the engine)

Here "sea-level power" is thrust power in takeoff and climb, and "high-altitude power" is thrust power at cruise and high speed.

| ID | Choice | Cost | Weight | Sea-level power | High-altitude power | Fuel use | Toughness | Confidence | From rows |
|---|---|---|---|---|---|---|---|---|---|
| 7.28 | **Three-blade, constant-speed** | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | baseline | 3.5 |
| 7.29 | **Wood, fixed-pitch**, two-blade | 0.35 (0.32 to 0.42) [set 0.92] | 0.35 (0.17 to 0.60) [set 0.85] | nothing found; should be below two-position | nothing found | as power | no data | medium / medium / - | 3.1, 3.4, 3.8 |
| 7.30 | **Metal, fixed-pitch** | 0.70 (0.50 to 0.85) [set 0.96] | 0.75 (0.50 to 1.00) [set 0.94] | nothing found; should be below two-position | nothing found | as power | no data | low / medium / - | 3.2 |
| 7.31 | **Two-position** | 0.88 (0.84 to 1.00) [set 0.98] | 0.95 (0.80 to 1.00) [set 0.99] | no power figure; climb to 20,000 ft took 1.45 times as long | 1.00 | as power | no data | medium / medium / medium | 3.3, 3.4, 3.8 |
| 7.32 | **Full-feathering** | no price of its own | no paired figure; about 1.1 for a larger engine | 1.00 | 1.00 | 1.00 | no data; it cuts drag after an engine failure | - / low / high | 3.6 |
| 7.33 | **One blade** (Everel), under 100 hp only | 3.00 for its power [no set figure] | no data | no data; not better than two blades | no data | no data | no data | low | 3.23, 3.24, 3.25, 3.27 |
| 7.34 | **Two blades** | no price | 0.67 [set 0.92] | 0.99 | 1.00 | 1.00 | no data | - / medium / high | 3.10 |
| 7.35 | **Four blades** | 1.60 (1.30 to 1.90) [set 1.08] | 1.33 [set 1.08] | 0.99 (0.98 to 0.99) | 0.99 | 1.00 | no data | low / medium / high | 3.12 |
| 7.36 | **Five blades** | 2.20 [set 1.15] | 1.67 [set 1.16] | 0.98 | 0.98 | 1.00 | no data | low | 3.13 |
| 7.37 | **Contra-rotating, 3 + 3** | 3.50 (2.30 to 5.30) [set 1.31] | 1.45 (1.33 to 1.55) [set 1.11], and 1.04 on the engine | 1.00 (0.95 to 1.05) | 1.03 (1.00 to 1.06) | as power | no data; reliability clearly worse | low / medium / medium | 3.15, 3.16, 3.17, 3.18, 3.20, 3.22 |

Wood, metal, two-position and one-blade costs are compared with a constant-speed propeller for the same small power (row 3.4, about $2.25 per hp), not with the $1,550 one. Metal fixed-pitch assumes about 220 hp for the PT-17. No blade-count price exists for the same engine, so the four-blade figure is part size, part blade count.

Fewer blades absorb less power at the same diameter: 2 blades 0.72, 3 blades 1.00, 4 blades 1.31, 5 blades about 1.6 (Table 3B). If the engine makes more than the propeller can absorb, the player needs more blades or a larger diameter. That limit matters more than the small efficiency differences.

### Avoiding double counting

- **Turbo:** the 1.25 weight already includes ducts and intercooler. Do not add an intercooler. Do not combine a turbo with a two-stage supercharger.
- **Aftercooler:** use 1.14 on the engine and the heavier cooling system, 1.32 instead of 1.18.
- **V-12 and H-24:** the weight is for a bare engine. Always add one of the liquid cooling rows.
- **Toughness of liquid cooling** is in the V-12 row only. Use 0.50 if the engine is damaged as its own part, or 0.82 if toughness covers the whole aircraft. 0.82 comes from 1 / (0.78 + 2 x 0.22).
- **H-24 cost** already includes sleeve valves and a second crankshaft.
- **Contra-rotation:** the cost is 1.6 (four blades) x 2.2 (contra against four-blade single).

### If the game fixes power instead of displacement

Bare engine, same takeoff power, against the baseline. Divide the cost or weight multiplier by the power multiplier in 7A.

| Layout | Cost | Weight |
|---|---|---|
| Two-row radial | 1.08 | 1.08 |
| Four-row radial | 1.00 | 1.05 |
| V-12, bare | 1.13 | 0.96 |
| V-12 with chin radiator | as above, radiator not priced | 1.13 |
| H-24, bare | 1.68 | 0.94 |

### Check against real engines

The multipliers were run forward for engines with known figures (**calculated**). The V-12 and H-24 multipliers were partly set from these engines, so those rows are not independent tests.

| Real engine | Choices | Weight, predicted / real | Cost, predicted / real (1943 $) |
|---|---|---|---|
| R-1340 | single-row | 439 / 392 kg (+12%) | $7,923 / $6,754 (+17%) |
| R-1830-92 | two-row | 660 / 665 kg (-1%) | $11,903 / $11,464 (+4%) |
| R-2600-13 | two-row, two-speed | 958 / 898 kg (+7%) | $16,937 / $14,746 (+15%) |
| R-2800-65 | two-row, two-stage | 1,120 / 1,138 kg (-2%) | no price |
| R-3350-23 | two-row, geared part only | 1,208 / 1,210 kg (-0%) | $21,790 / $24,447 (-11%) |
| V-1710-85 | V-12, 3 m shaft | 683 / 659 kg (+4%) | no price |
| V-1650-7 | V-12, two-stage, aftercooler | 709 / 767 kg (-8%) | $14,480 / $14,680 (-1%) |
| Sabre II | H-24 | 1,072 / 1,070 kg (+0%) | no price |

## What was not found

- A price for the DB 605, and a dated price for the BMW 801. Searched in German, English and other languages, including works histories and licence production.
- A second source for the British engine prices.
- Prices of superchargers, turbochargers, intercoolers, radiators, cowlings after 1930, water kits, shafts or gearboxes on their own.
- The length and weight of the B-36's shafts. The Do 335's rear shaft was also not found.
- Any measured running time after loss of coolant or oil, and US Army firing tests on engines.
- Any efficiency test of a one-blade propeller.
- Overhaul life or failure rate of contra-rotating propellers.
- Best cruise fuel use of the Merlin, Griffon, Sabre at economy settings, R-2600, R-3350 and small inline engines.
- Whether turbochargers, more cylinder rows, sleeve valves or shafts make an engine easier to knock out.

## Not opened, or not read in full

- **RAND RM-402**, the main study for Table 6: no download is offered.
- **Cranfield Report 158:** the text was read, but its charts were not seen. They may show labour hours for the DB 605 and BMW 801.
- **AVIA 15/2389, Groehler, the RG18 cost tables, Dean and the Napier radiator tests** were read only as quoted or transcribed by others.
- **Read directly from page images:** the AAF Digest tables, the Model Designations weights, the GE turbo chart, the P-47 weight table and the two Allison specifications. Other sources were read as extracted text, where a scan can hide a wrong digit.


## Sources

- [AAF Statistical Digest 1946, Table 68, p. 112](https://archive.org/details/DTIC_ADA542521)
- [same Digest, Table 69, pp. 113-115](https://archive.org/details/DTIC_ADA542521)
- [same Digest, Tables 103 and 104, p. 172](https://archive.org/details/DTIC_ADA542521)
- [R. J. Neal, The Packard Merlin, pp. 9-10](https://enginehistory.org/members/articles/PackardMerlin.pdf)
- [Pratt & Whitney engine production by year](https://enginehistory.org/Piston/P&W/P&WProduction/P&WProduction.shtml)
- [Wright shipments list](https://mail.enginehistory.org/Piston/Wright/WrightShipments1920-1930.pdf)
- [National Archives file AVIA 15/2389, as quoted by G. Sinclair](https://ww2aircraft.net/forum/threads/cost-of-british-military-aircraft-and-engines.47947/latest)
- [UK Merlin production by factory, G. Sinclair](https://ww2aircraft.net/forum/threads/uk-merlin-production-figures.53485)
- [British engine production 1936-45, G. Sinclair](https://groups.google.com/d/msg/soc.history.war.world-war-ii/bKl5k9rxPSs/_emjQvqWAwAJ)
- [German aircraft prices with and without engines, citing Groehler](https://ww2aircraft.net/forum/threads/1942-ju-88-production-cost.37476/)
- [Jumo 211 production](https://www.geocities.ws/hjunkers/ju_jumo211_p1.htm)
- [Genshagen engine works history](https://themator.museum-digital.de/dokumente/20190033809.pdf)
- [Christopher, as cited on Wikipedia, BMW 003](https://en.wikipedia.org/wiki/BMW_003)
- [Cranfield CoA Report 158, 1963](https://dspace.lib.cranfield.ac.uk/bitstream/1826/8864/1/COA_Report_158_February_1963.pdf)
- [US wholesale prices, metals, monthly](https://fred.stlouisfed.org/data/M0466AUSM336NNBR)
- [US wholesale prices, all goods, monthly](https://fred.stlouisfed.org/data/M0448CUSM350NNBR)
- [Fremdling, de Jong and Timmer, Censuses Compared, slides 8 and 22](https://cei.ier.hit-u.ac.jp/Japanese/events/documents/Tokyo2007.pdf)
- [GGDC memo GD-90, p. 35](https://core.ac.uk/download/519167714.pdf)
- [Bank of England Statistical Summary 1938](https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1938-part1.pdf)
- [Bank of England Statistical Summary 1941](https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1941.pdf)
- [Bank of England Statistical Summary 1945](https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1945.pdf)
- [British wholesale prices](https://fred.stlouisfed.org/data/WPPIUKA.txt)
- [German price indexes, Statistisches Jahrbuch 1954, p. 441](https://digi.bib.uni-mannheim.de/fileadmin/statjahrb/514402342_1954/pdf/514402342_0487.pdf)
- [Bank of England war history](https://www.bankofengland.co.uk/-/media/boe/files/archive/ww/boe-1939-1945-partii-chapterii.pdf)
- [Officer, tabulated by Marcuse](https://marcuse.faculty.history.ucsb.edu/projects/currency.htm)
- [US State Department telegram 268, April 1939](https://history.state.gov/historicaldocuments/frus1939v02/d455)
- [Air Force R-2600 case history](https://www.enginehistory.org/Piston/Wright/R-2600/R-2600CaseHx.shtml)
- [Otago Daily Times, 18 Sept 1940](https://dynamic-rsnz.natlib.govt.nz/newspapers/ODT19400918.2.63)
- [Wright Field papers on the Packard Merlin](https://enginehistory.org/Piston/Packard/PM/PM01.shtml)
- [Model Designations of USAF Aircraft Engines, I19](https://enginehistory.org/References/ModDesig/I19.jpg)
- [Model Designations, I25](https://enginehistory.org/References/ModDesig/I25.jpg)
- [Model Designations of USAF Aircraft Engines, pages I30 to I33](https://enginehistory.org/References/ModDesig/moddesig.shtml)
- [Model Designations, I39](https://enginehistory.org/References/ModDesig/I39.jpg)
- [Model Designations of USAF Aircraft Engines, pages I41 to I43](https://enginehistory.org/References/ModDesig/moddesig.shtml)
- [Model Designations, I48](https://enginehistory.org/References/ModDesig/I48.jpg)
- [Model Designations of USAF Aircraft Engines, pages I50 to I52](https://enginehistory.org/References/ModDesig/moddesig.shtml)
- [Model Designations of USAF Aircraft Engines, pages I55 to I56](https://enginehistory.org/References/ModDesig/moddesig.shtml)
- [Model Designations of USAF Aircraft Engines, pages I60 to I61](https://enginehistory.org/References/ModDesig/moddesig.shtml)
- [Allison specification 165-B, V-1710-85](https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpec165-B,V-1710-E19%28V-1710-85%29.pdf)
- [Allison specification 163-E, V-1710-81, pp. 14-15](https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpec163-E,V-1710-F20R%28V-1710-81%29.pdf)
- [Allison specifications table, D. Whitney](https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpecs.shtml)
- [Aero Digest engine table, 15 Nov 1945](https://mail.enginehistory.org/Piston/USEngineDetails.pdf)
- [FAA engine specification E-219, Wright Cyclone 9](https://corpora.tika.apache.org/base/docs/govdocs1/956/956721.pdf)
- [FAA engine specification E-218, Wright Cyclone 18](https://enginehistory.org/BBimages/E-218.pdf)
- [Rolls-Royce Merlin manual, 1946](https://airpages.ru/eng/mt/merlin02.shtml)
- [Aircraft Engines of the World, Merlin pages](http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Rolls-Royce_Merlin.pdf)
- [same, Griffon](http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Rolls-Royce_Griffon.pdf)
- [same, Sabre](http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Napier_Sabre.pdf)
- [Lumsden, as cited on Wikipedia, Griffon](https://en.wikipedia.org/wiki/Griffon_engine)
- [Napier Sabre, Wikipedia](https://en.wikipedia.org/wiki/Napier_Sabre)
- [Air Cdre Banks, The Aviation Engine, 1951](https://engineersatwar.ww2.imeche.org/wp-content/uploads/2019/08/imeche_proceedings_banks_aviation_engine.pdf)
- [Flight, 22 Nov 1945, Napier Sabre VII](https://forum.il2sturmovik.com/applications/core/interface/file/attachment.php?id=38550)
- [Jane's, as cited on Wikipedia, DB 605](https://en.wikipedia.org/wiki/Daimler-Benz_DB_605)
- [Schneider 1944, as cited on Wikipedia, DB 601](https://en.wikipedia.org/wiki/Daimler-Benz_DB_601)
- [Kay and Schneider, as cited on Wikipedia, Jumo 211](https://en.wikipedia.org/wiki/Junkers_Jumo_211)
- [Schneider 1944, as cited on Wikipedia, BMW 132](https://en.wikipedia.org/wiki/BMW_132)
- [BMW 801 C/D manual, as cited on Wikipedia](https://en.wikipedia.org/wiki/BMW_801)
- [Lumsden, as cited on Wikipedia, Bristol Pegasus](https://en.wikipedia.org/wiki/Bristol_Pegasus)
- [GE turbosupercharger data chart](https://enginehistory.org/Turbochargers/GETurbochargerData.jpg)
- [Lockheed Report 4217, 1943](https://enginehistory.org/Piston/P&W/R-4360/Lockheed89TS/4217/4217.shtml)
- [NACA ARR E-102, intercoolers](https://ntrs.nasa.gov/citations/19930093256)
- [Dean, as quoted in forum thread on turbochargers](https://ww2aircraft.net/forum/threads/ge-turbochargers.42572/)
- [P-47D and P-47H weight table](http://www.enginehistory.org/BBimages/P-47Weights.jpg)
- [US Archives RG18 aircraft unit costs, transcribed by G. Sinclair](https://groups.google.com/g/rec.aviation.military/c/J-s_arUkVFE)
- [Lester and Paulson, turbosupercharged Twin Wasp test](https://apps.dtic.mil/sti/pdfs/ADA800999.pdf)
- [P-40 weights, citing Dean and SAWE 3174](https://www.mnvdet.com/PAOWWIIACWTS/Curtiss_P-40.html)
- [P-39 weights, same series](https://www.mnvdet.com/PAOWWIIACWTS/Bell_P-39_P-400.html)
- [P-63 weights, same series](https://mail.mnvdet.com/PAOWWIIACWTS/Bell_P-63.html)
- [P-51 weights, same series](https://www.mnvdet.com/PAOWWIIACWTS/North_American_P-51.html)
- [Avro weight document for the Lancaster, transcribed](https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/)
- [Napier tests on ring radiators, forum quote](https://ww2aircraft.net/forum/threads/drag-of-annular-drum-radiator.36444/)
- [C. F. Taylor, Aircraft Propulsion](https://repository.si.edu/bitstreams/f97cd020-b8db-4804-8fe8-5e87d9e527da/download)
- [NACA ARR L-316, cooling power](https://core.ac.uk/download/71101698.pdf)
- [Widerstandsdaten von Flugzeugen 1944, forum quote](https://ww2aircraft.net/forum/threads/meredith-effect-and-the-p-51.16845/page-4?amp=1)
- [NACA TR 313, cowling tests](https://ntrs.nasa.gov/api/citations/19930091383/downloads/19930091383.pdf)
- [NACA TR 414, Townend rings](https://digital.library.unt.edu/ark:/67531/metadc66071/m2/1/high_res_d/19930091488.pdf)
- [NASA SP-4219, chapter 1](https://www.nasa.gov/history/SP-4219/Chapter1.html)
- [NACA TR 771, XP-42 cowlings and fan](https://apps.dtic.mil/sti/pdfs/ADA301210.pdf)
- [Rotol cooling fans, forum quote of maker's literature](https://mail.enginehistory.org/phpbb/viewtopic.php?p=3691)
- [Graham White, R-4360 paper](https://fredstarr.com/wp-content/uploads/13.-Pratt-and-Whitney-R4360-White.pdf)
- [Aircraft specification 6A3, DC-6A](https://www.enginehistory.org/Operations/WaterInjServErrors/6A3Rev28.pdf)
- [NACA ARR E5A29, R-2600 with water](https://ntrs.nasa.gov/api/citations/19930093213/downloads/19930093213.pdf)
- [NACA TN 406, injection and valve overlap](https://ntrs.nasa.gov/citations/19930081165)
- [Smithsonian, Bentley BR1](https://si.edu/object/bentley-r-1-rotary-9-engine:nasm_A19270007000)
- [Smithsonian, Clerget 9B](https://si.edu/object/clerget-9b-rotary-9-engine:nasm_A19670083000)
- [The Vintage Aviator, Clerget 9B](https://thevintageaviator.co.nz/projects/engines/clerget-9b-engine/history)
- [Wright announcement 1936, reproduced](https://pilotfriend.com/aero_engines/aero_cyclone.htm)
- [Navy report AEL-1122, R-2800-32W](https://apps.dtic.mil/sti/pdfs/ADA800142.pdf)
- [Aviation, 1942, BMW 801A](https://mail.enginehistory.org/Piston/BMW/BMW801.pdf)
- [Aircraft specification A-768, Cessna 120/140](https://corpora.tika.apache.org/base/docs/govdocs1/871/871101.pdf)
- [Aircraft specification A-706, Fairchild 24](https://corpora.tika.apache.org/base/docs/govdocs1/289/289105.pdf)
- [Aircraft specification, AT-11](https://corpora.tika.apache.org/base/docs/govdocs1/325/325121.pdf)
- [Aircraft specification A-734, Widgeon](https://mail.enginehistory.org/Operations/MagnumWidgeon/A-734_Rev_19.pdf)
- [Smithsonian, two-position Hamilton Standard, 1931](https://airandspace.si.edu/collection-objects/propeller-controllable-pitch-two-blade-hamilton-standard-metal-ruth-nichols/nasm_A19400027000)
- [23E50 specification, forum quote](https://www.tapatalk.com/groups/kurfurst/prop-weights-t607.html)
- [Aircraft specification A-763, Constellation](https://enginehistory.org/BBimages/A-763%20REV19.pdf)
- [Aircraft specification A-795, Martin 202](https://corpora.tika.apache.org/base/docs/govdocs1/211/211145.pdf)
- [Hamilton Standard propeller applications](https://www.enginehistory.org/Propellers/HamStd/hamstd.shtml)
- [Time, 6 Sept 1937](https://time.com/archive/6757419/transport-full-feathering)
- [Smithsonian, constant-speed trial, June 1940](https://airandspace.si.edu/stories/editorial/better-propellers-few-desmond-cookes-legacy-battle-britain)
- [NACA TR 640, 2, 3 and 4 blades](https://ntrs.nasa.gov/api/citations/19930091715/downloads/19930091715.pdf)
- [NACA TR 747, single and dual propellers](https://ntrs.nasa.gov/api/citations/19930091825/downloads/19930091825.pdf)
- [Hamilton Standard weight rule, TR 73-34B, p. 33](https://apps.dtic.mil/sti/tr/pdf/AD0774836.pdf)
- [Aeroproducts AD7562, P-75A](https://www.enginehistory.org/Propellers/HamStdSH/HamStdSH01.shtml)
- [Curtiss contra-rotating propellers](https://enginehistory.org/Propellers/Curtiss/CEContra/CEContra.shtml)
- [XB-42 propeller and gearbox](https://enginehistory.org/Propellers/Curtiss/XB-42Prop/XB-42Prop.shtml)
- [Spitfire contra-propeller trials, forum quote of Caygill](https://ww2aircraft.net/forum/threads/performance-growth-of-the-spitfire-with-contra-rotating-propellers.65293)
- [XB-35 and XF-11 propellers](https://enginehistory.org/Propellers/HamStdSH/HamStdSH03.shtml)
- [AOPA Pilot, Nov 2018, the Everel](https://aopa.org/news-and-media/all-news/2018/november/pilot/singular-sensation)
- [Smithsonian, Everel one-blade propeller](https://airandspace.si.edu/collection-objects/sensenich-and-everel-propeller-variable-pitch-one-blade-wood-and-metal)
- [Everel maker's claim](https://notplanejane.com/aeromatic-aeromaster-everel-info.htm)
- [Old Machine Press, V-3420](https://oldmachinepress.com/2017/04/20/allison-v-3420-24-cylinder-aircraft-engine)
- [P-39, Wikipedia](https://en.wikipedia.org/wiki/Bell_P-39_Airacobra)
- [YFM-1, Wikipedia](https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda)
- [Old Machine Press, XB-42](https://oldmachinepress.com/2017/08/05/douglas-xb-42-mixmaster-attack-bomber)
- [YB-35, Wikipedia](https://en.wikipedia.org/wiki/Northrop_YB-35)
- [B-36 propellers](https://enginehistory.org/Propellers/Curtiss/B-36/B-36.shtml)
- [NACA TR 178, 1924, p. 341](https://ntrs.nasa.gov/api/citations/19930091243/downloads/19930091243.pdf)
- [NASA TM-83716, gearbox losses](https://ntrs.nasa.gov/api/citations/19840017538/downloads/19840017538.pdf)
- [Old Machine Press, DB 606 and 610](https://oldmachinepress.com/2021/07/20/daimler-benz-db-606-db-610-and-db-613-doppelmotoren/)
- [P-51A flight tests](http://www.wwiiaircraftperformance.org/mustang/mustang-I.html)
- [P-51B flight tests](http://www.wwiiaircraftperformance.org/mustang/mustangtest.html)
- [P-38 flight tests](http://www.wwiiaircraftperformance.org/p-38/p-38.html)
- [P-47 flight tests](http://www.wwiiaircraftperformance.org/p-47/p-47.html)
- [F6F flight tests](http://www.wwiiaircraftperformance.org/f6f/f6f.html)
- [P-38 flight operating instructions, 1944](https://data.pacificeagles.net/doc/IS7qqZhcZFVPflVpWtnKeL29U1E2qXthB0VyvyhV.pdf)
- [B-24 pilot training manual, pp. 248-259](https://emmasplanes.com/wp-content/uploads/information/library/Maintainance%20manuals/Pilots%20Training%20Manual%20for%20the%20B-24%20Liberator%20Part%207.pdf)
- [NACA MR L-570, R-1830-43](https://ntrs.nasa.gov/api/citations/19930093192/downloads/19930093192.pdf)
- [NACA ARR E5B01, R-1820-97](https://ntrs.nasa.gov/api/citations/19930093114/downloads/19930093114.pdf)
- [USAAF compound engine project](https://enginehistory.org/Piston/Compound/Compound.shtml)
- [NACA ARR E5K28](https://mail.enginehistory.org/Piston/Compound/194512ARR-E5K28_19930093113.pdf)
- [Merlin XX test, March 1941](https://mail.enginehistory.org/members/articles/ACEnginePerfAnalysisR-R.pdf)
- [Operating the R-4360-59B](https://mail.enginehistory.org/Operations/R-4360Ops/r-4360ops1.shtml)
- [unattributed R-4360 page](https://www.oocities.org/Pentagon/Quarters/4980/engine9.html)
- [Wright R-3350 article, turbo-compound](https://mail.enginehistory.org/Piston/Wright/WrightR-3350.pdf)
- [forum post citing a Bomber Command document, unnamed](https://ww2aircraft.net/forum/threads/vulnerability-of-liquid-cooled-engines.36595/page-2)
- [Harris, Canadian Military History 15/3, pp. 21-23](https://core.ac.uk/download/143680101.pdf)
- [Naval Aviation Combat Statistics: World War II](https://generalstaff.org/WW2/USN_NACS/NACS-WW2.htm)
- [same, Table 29](https://generalstaff.org/WW2/USN_NACS/NACS_WW2_Table_29.htm)
- [RAND RM-402, catalogue page only](https://www.rand.org/pubs/research_memoranda/RM402.html)
- [forum post describing RAND RM-402](https://ww2aircraft.net/forum/threads/radial-vs-liquid-cooled-engines.33738/page-8)
- [forum table recreated from RAND study](https://ww2aircraft.net/forum/threads/location-of-flak-damage.56909/)
- [forum post on RAND study](https://ww2aircraft.net/forum/threads/which-country-designed-the-best-engines-for-wwii.8253/page-31?amp=1)
- [332nd Fighter Group losses, Haulman](https://www.tuskegee.edu/legacy/332dFighterGroupMissingCrew.pdf)
- [AAIB report, Sea Fury G-INVN](https://assets.publishing.service.gov.uk/media/612f8f04d3bf7f0387e8aa37/Hawker_Sea_Fury_T_Mk.20_G-INVN_10-21.pdf)
- [Tactical and Technical Trends 27, June 1943](https://lonesentry.com/articles/ttt07/fw190.html)
- [AAIB report, Bf 109G-2](https://assets.publishing.service.gov.uk/media/542302aeed915d1371000bdb/dft_avsafety_pdf_501760.pdf)

[D68]: https://archive.org/details/DTIC_ADA542521
[D69]: https://archive.org/details/DTIC_ADA542521
[D104]: https://archive.org/details/DTIC_ADA542521
[NEAL]: https://enginehistory.org/members/articles/PackardMerlin.pdf
[PWP]: https://enginehistory.org/Piston/P&W/P&WProduction/P&WProduction.shtml
[WRP]: https://mail.enginehistory.org/Piston/Wright/WrightShipments1920-1930.pdf
[AVIA]: https://ww2aircraft.net/forum/threads/cost-of-british-military-aircraft-and-engines.47947/latest
[UKM]: https://ww2aircraft.net/forum/threads/uk-merlin-production-figures.53485
[UKP]: https://groups.google.com/d/msg/soc.history.war.world-war-ii/bKl5k9rxPSs/_emjQvqWAwAJ
[JU88]: https://ww2aircraft.net/forum/threads/1942-ju-88-production-cost.37476/
[J211P]: https://www.geocities.ws/hjunkers/ju_jumo211_p1.htm
[GENS]: https://themator.museum-digital.de/dokumente/20190033809.pdf
[BMW003]: https://en.wikipedia.org/wiki/BMW_003
[CRAN]: https://dspace.lib.cranfield.ac.uk/bitstream/1826/8864/1/COA_Report_158_February_1963.pdf
[WPIM]: https://fred.stlouisfed.org/data/M0466AUSM336NNBR
[WPIA]: https://fred.stlouisfed.org/data/M0448CUSM350NNBR
[PPP]: https://cei.ier.hit-u.ac.jp/Japanese/events/documents/Tokyo2007.pdf
[PPPG]: https://core.ac.uk/download/519167714.pdf
[BOT38]: https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1938-part1.pdf
[BOT41]: https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1941.pdf
[BOT45]: https://www.bankofengland.co.uk/-/media/boe/files/archive/statistical-summary/1945.pdf
[UKW]: https://fred.stlouisfed.org/data/WPPIUKA.txt
[DEW]: https://digi.bib.uni-mannheim.de/fileadmin/statjahrb/514402342_1954/pdf/514402342_0487.pdf
[BOE]: https://www.bankofengland.co.uk/-/media/boe/files/archive/ww/boe-1939-1945-partii-chapterii.pdf
[RMFX]: https://marcuse.faculty.history.ucsb.edu/projects/currency.htm
[FRUS]: https://history.state.gov/historicaldocuments/frus1939v02/d455
[R26CH]: https://www.enginehistory.org/Piston/Wright/R-2600/R-2600CaseHx.shtml
[OTAGO]: https://dynamic-rsnz.natlib.govt.nz/newspapers/ODT19400918.2.63
[PM01]: https://enginehistory.org/Piston/Packard/PM/PM01.shtml
[M19]: https://enginehistory.org/References/ModDesig/I19.jpg
[M25]: https://enginehistory.org/References/ModDesig/I25.jpg
[M30]: https://enginehistory.org/References/ModDesig/moddesig.shtml
[M39]: https://enginehistory.org/References/ModDesig/I39.jpg
[M43]: https://enginehistory.org/References/ModDesig/moddesig.shtml
[M48]: https://enginehistory.org/References/ModDesig/I48.jpg
[M51]: https://enginehistory.org/References/ModDesig/moddesig.shtml
[M55]: https://enginehistory.org/References/ModDesig/moddesig.shtml
[M60]: https://enginehistory.org/References/ModDesig/moddesig.shtml
[A165]: https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpec165-B,V-1710-E19%28V-1710-85%29.pdf
[A163]: https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpec163-E,V-1710-F20R%28V-1710-81%29.pdf
[ASPEC]: https://enginehistory.org/Piston/Allison/AllisonSpecs/AllisonSpecs.shtml
[AD45]: https://mail.enginehistory.org/Piston/USEngineDetails.pdf
[E219]: https://corpora.tika.apache.org/base/docs/govdocs1/956/956721.pdf
[E218]: https://enginehistory.org/BBimages/E-218.pdf
[MAN]: https://airpages.ru/eng/mt/merlin02.shtml
[AEWM]: http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Rolls-Royce_Merlin.pdf
[AEWG]: http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Rolls-Royce_Griffon.pdf
[AEWS]: http://www.wwiiaircraftperformance.org/Aircraft_Engines_of_the_World_Napier_Sabre.pdf
[GRIF]: https://en.wikipedia.org/wiki/Griffon_engine
[SABW]: https://en.wikipedia.org/wiki/Napier_Sabre
[BANKS]: https://engineersatwar.ww2.imeche.org/wp-content/uploads/2019/08/imeche_proceedings_banks_aviation_engine.pdf
[FL45]: https://forum.il2sturmovik.com/applications/core/interface/file/attachment.php?id=38550
[DB605]: https://en.wikipedia.org/wiki/Daimler-Benz_DB_605
[DB601]: https://en.wikipedia.org/wiki/Daimler-Benz_DB_601
[J211]: https://en.wikipedia.org/wiki/Junkers_Jumo_211
[B132]: https://en.wikipedia.org/wiki/BMW_132
[B801]: https://en.wikipedia.org/wiki/BMW_801
[PEG]: https://en.wikipedia.org/wiki/Bristol_Pegasus
[TURBO]: https://enginehistory.org/Turbochargers/GETurbochargerData.jpg
[L4217]: https://enginehistory.org/Piston/P&W/R-4360/Lockheed89TS/4217/4217.shtml
[E102]: https://ntrs.nasa.gov/citations/19930093256
[P47A]: https://ww2aircraft.net/forum/threads/ge-turbochargers.42572/
[P47H]: http://www.enginehistory.org/BBimages/P-47Weights.jpg
[RG18]: https://groups.google.com/g/rec.aviation.military/c/J-s_arUkVFE
[LP40]: https://apps.dtic.mil/sti/pdfs/ADA800999.pdf
[P40W]: https://www.mnvdet.com/PAOWWIIACWTS/Curtiss_P-40.html
[P39W]: https://www.mnvdet.com/PAOWWIIACWTS/Bell_P-39_P-400.html
[P63W]: https://mail.mnvdet.com/PAOWWIIACWTS/Bell_P-63.html
[P51W]: https://www.mnvdet.com/PAOWWIIACWTS/North_American_P-51.html
[LANC]: https://ww2aircraft.net/forum/threads/tare-weight-data-lancaster-x-kb-721.56134/
[ANN]: https://ww2aircraft.net/forum/threads/drag-of-annular-drum-radiator.36444/
[TAY]: https://repository.si.edu/bitstreams/f97cd020-b8db-4804-8fe8-5e87d9e527da/download
[L316]: https://core.ac.uk/download/71101698.pdf
[MERE]: https://ww2aircraft.net/forum/threads/meredith-effect-and-the-p-51.16845/page-4?amp=1
[TR313]: https://ntrs.nasa.gov/api/citations/19930091383/downloads/19930091383.pdf
[TR414]: https://digital.library.unt.edu/ark:/67531/metadc66071/m2/1/high_res_d/19930091488.pdf
[SP4219]: https://www.nasa.gov/history/SP-4219/Chapter1.html
[TR771]: https://apps.dtic.mil/sti/pdfs/ADA301210.pdf
[ROTF]: https://mail.enginehistory.org/phpbb/viewtopic.php?p=3691
[WHITE]: https://fredstarr.com/wp-content/uploads/13.-Pratt-and-Whitney-R4360-White.pdf
[DC6]: https://www.enginehistory.org/Operations/WaterInjServErrors/6A3Rev28.pdf
[E5A29]: https://ntrs.nasa.gov/api/citations/19930093213/downloads/19930093213.pdf
[TN406]: https://ntrs.nasa.gov/citations/19930081165
[BR1]: https://si.edu/object/bentley-r-1-rotary-9-engine:nasm_A19270007000
[CL9]: https://si.edu/object/clerget-9b-rotary-9-engine:nasm_A19670083000
[CLG]: https://thevintageaviator.co.nz/projects/engines/clerget-9b-engine/history
[W36]: https://pilotfriend.com/aero_engines/aero_cyclone.htm
[AEL]: https://apps.dtic.mil/sti/pdfs/ADA800142.pdf
[BMWA]: https://mail.enginehistory.org/Piston/BMW/BMW801.pdf
[C140]: https://corpora.tika.apache.org/base/docs/govdocs1/871/871101.pdf
[F24]: https://corpora.tika.apache.org/base/docs/govdocs1/289/289105.pdf
[AT11]: https://corpora.tika.apache.org/base/docs/govdocs1/325/325121.pdf
[WIDG]: https://mail.enginehistory.org/Operations/MagnumWidgeon/A-734_Rev_19.pdf
[VEGA]: https://airandspace.si.edu/collection-objects/propeller-controllable-pitch-two-blade-hamilton-standard-metal-ruth-nichols/nasm_A19400027000
[E50]: https://www.tapatalk.com/groups/kurfurst/prop-weights-t607.html
[CONN]: https://enginehistory.org/BBimages/A-763%20REV19.pdf
[M202]: https://corpora.tika.apache.org/base/docs/govdocs1/211/211145.pdf
[HSL]: https://www.enginehistory.org/Propellers/HamStd/hamstd.shtml
[TIME37]: https://time.com/archive/6757419/transport-full-feathering
[COOKE]: https://airandspace.si.edu/stories/editorial/better-propellers-few-desmond-cookes-legacy-battle-britain
[TR640]: https://ntrs.nasa.gov/api/citations/19930091715/downloads/19930091715.pdf
[TR747]: https://ntrs.nasa.gov/api/citations/19930091825/downloads/19930091825.pdf
[PWT]: https://apps.dtic.mil/sti/tr/pdf/AD0774836.pdf
[AD7]: https://www.enginehistory.org/Propellers/HamStdSH/HamStdSH01.shtml
[CEC]: https://enginehistory.org/Propellers/Curtiss/CEContra/CEContra.shtml
[XB42P]: https://enginehistory.org/Propellers/Curtiss/XB-42Prop/XB-42Prop.shtml
[SPIT21]: https://ww2aircraft.net/forum/threads/performance-growth-of-the-spitfire-with-contra-rotating-propellers.65293
[HS35]: https://enginehistory.org/Propellers/HamStdSH/HamStdSH03.shtml
[AOPA]: https://aopa.org/news-and-media/all-news/2018/november/pilot/singular-sensation
[EVSI]: https://airandspace.si.edu/collection-objects/sensenich-and-everel-propeller-variable-pitch-one-blade-wood-and-metal
[EVCL]: https://notplanejane.com/aeromatic-aeromaster-everel-info.htm
[OMP34]: https://oldmachinepress.com/2017/04/20/allison-v-3420-24-cylinder-aircraft-engine
[P39K]: https://en.wikipedia.org/wiki/Bell_P-39_Airacobra
[YFM]: https://en.wikipedia.org/wiki/Bell_YFM-1_Airacuda
[OMP42]: https://oldmachinepress.com/2017/08/05/douglas-xb-42-mixmaster-attack-bomber
[YB35]: https://en.wikipedia.org/wiki/Northrop_YB-35
[B36P]: https://enginehistory.org/Propellers/Curtiss/B-36/B-36.shtml
[TR178]: https://ntrs.nasa.gov/api/citations/19930091243/downloads/19930091243.pdf
[T56]: https://ntrs.nasa.gov/api/citations/19840017538/downloads/19840017538.pdf
[OMPDB]: https://oldmachinepress.com/2021/07/20/daimler-benz-db-606-db-610-and-db-613-doppelmotoren/
[P51A]: http://www.wwiiaircraftperformance.org/mustang/mustang-I.html
[P51B]: http://www.wwiiaircraftperformance.org/mustang/mustangtest.html
[P38T]: http://www.wwiiaircraftperformance.org/p-38/p-38.html
[P47T]: http://www.wwiiaircraftperformance.org/p-47/p-47.html
[F6F]: http://www.wwiiaircraftperformance.org/f6f/f6f.html
[P38C]: https://data.pacificeagles.net/doc/IS7qqZhcZFVPflVpWtnKeL29U1E2qXthB0VyvyhV.pdf
[B24]: https://emmasplanes.com/wp-content/uploads/information/library/Maintainance%20manuals/Pilots%20Training%20Manual%20for%20the%20B-24%20Liberator%20Part%207.pdf
[L570]: https://ntrs.nasa.gov/api/citations/19930093192/downloads/19930093192.pdf
[E5B01]: https://ntrs.nasa.gov/api/citations/19930093114/downloads/19930093114.pdf
[CMP]: https://enginehistory.org/Piston/Compound/Compound.shtml
[E5K28]: https://mail.enginehistory.org/Piston/Compound/194512ARR-E5K28_19930093113.pdf
[MXX]: https://mail.enginehistory.org/members/articles/ACEnginePerfAnalysisR-R.pdf
[R4360O]: https://mail.enginehistory.org/Operations/R-4360Ops/r-4360ops1.shtml
[R4SFC]: https://www.oocities.org/Pentagon/Quarters/4980/engine9.html
[TC]: https://mail.enginehistory.org/Piston/Wright/WrightR-3350.pdf
[V37]: https://ww2aircraft.net/forum/threads/vulnerability-of-liquid-cooled-engines.36595/page-2
[HARRIS]: https://core.ac.uk/download/143680101.pdf
[NACS]: https://generalstaff.org/WW2/USN_NACS/NACS-WW2.htm
[NACS29]: https://generalstaff.org/WW2/USN_NACS/NACS_WW2_Table_29.htm
[RM402]: https://www.rand.org/pubs/research_memoranda/RM402.html
[RAD8]: https://ww2aircraft.net/forum/threads/radial-vs-liquid-cooled-engines.33738/page-8
[FLAK]: https://ww2aircraft.net/forum/threads/location-of-flak-damage.56909/
[E31]: https://ww2aircraft.net/forum/threads/which-country-designed-the-best-engines-for-wwii.8253/page-31?amp=1
[332]: https://www.tuskegee.edu/legacy/332dFighterGroupMissingCrew.pdf
[SEAF]: https://assets.publishing.service.gov.uk/media/612f8f04d3bf7f0387e8aa37/Hawker_Sea_Fury_T_Mk.20_G-INVN_10-21.pdf
[FW190]: https://lonesentry.com/articles/ttt07/fw190.html
[G2]: https://assets.publishing.service.gov.uk/media/542302aeed915d1371000bdb/dft_avsafety_pdf_501760.pdf
