# Another Aloalo Island: Ketuduke

Normal criterion (ContentFinderCondition 979, territory 1179; Savage is 980). Four players: tank,
healer, melee, ranged (`PartyLayout.LightParty`). Strategy: game8's Ketuduke guide
(https://game8.jp/ff14/573544), with the contributing group's own adjustments rolled back.

## Evidence

Two retail runs recorded with the Duty Recorder on 2026-11-27 (build 14251429), one Ketuduke kill
each, decoded with `tools/replay_decode.py`. No IINACT or RaidTrace capture exists. Reference code:
BossMod `Endwalker/Criterion/C03AAI/C031Ketuduke` (action, status and shape IDs).

The three boss rooms share the territory: Ketuduke at (0, 0, 0), Lala at (200, -300, 0), Statice at
(-200, -200, 0). `tools/replay_export_duty_init.py --barrier-near 0,0` picks Ketuduke's entrance
barrier (EObj 2007457 at z 23.75), which stands outside the 40 y square, so the party starts at z 16.

## Spring Crystals to Fluke Gale

Times from Tidal Roar's cast start (identical in both runs within 0.1 s); the scenario adds 2 s.

| Retail | Event |
| --- | --- |
| 5.98 | Tidal Roar raidwide, Dropsy (12 s) |
| 14.46 | Spring Crystals; four rect crystals spawn |
| 19.58 | Bubble Net (raidwide at 24.56) |
| 25.05 | Bubble Weave on one player of each half, Foamy Fetters on the other, 24 s; every crystal gets the bubble status (param 200) |
| 26.7 | Hydrobullet (spread, 15 y) or Hydrofall (stack, 6 y) cast; target statuses at 31.5 |
| 36.89 | Fluke Gale; order markers 336/337 at 41.90; the four squares cast at 41.99 |
| 49.05 | Bubble Weave turns into Bubble Net (floating), Foamy Fetters into Bind |
| 49.99, 51.98 | First and second gales |
| 54.03 | The crystals fire (Saturate, 76 × 10 rect), hitting at 55.02 |
| 55.15 | Hydrobullet or Hydrofall resolves; Bubble Net and Bind end at 55.27 |

- The gales were the same in all four retail instances (both runs, opening and repeat): the
  south-east and north-west 20 y squares push west and east, then the south-west and north-east
  squares push north and south, 20 y (Knockback row 78) along the caster's facing.
- A gale carries every crystal and every floating player inside its square 20 y. Bound players stay.
- NpcSpawn gives the crystals' spawn tile (+512) and facing (+114): −π/2 fires along the row,
  0 along the column. Saturate is cast 38 y behind the crystal's final tile along its facing.
- Every observed layout has one crystal per row and two of each facing: (−15,−5 col, −5,5 row,
  5,−15 row, 15,15 col), its 180° turn, (−5,−5 col, −5,15 row, 15,−15 row, 15,5 col) and
  (−15,15 col, −5,−15 row, 5,5 row, 15,−5 col). UNVERIFIED: other layouts.
- Each half (tank and ranged north, healer and melee south) always had one bubble and one fetter.
  Every player finished on one of the four tiles the lines leave safe: fetters walk there, bubbles
  start where the gales carry them onto a safe tile. In the stack run each half's bubble landed on
  its own fetter's tile: the recorded party's own variation, not game8's.
- Hydrofall marked the two bubble players in the one stack-first run, as game8's diagrams show.
- UNVERIFIED: weather and BGM; whether leaving the square kills; the order markers' actors (placed at
  the squares' origins).

The bots play game8: each pair takes its half's first-gale quadrant (tank and D2 north-west, healer
and D1 south-east). The bubble starts beside the lying crystal (one firing along its column), in the
quadrant's other column. With two crystals in one column the fetter stands a row away from the bubble
for stacks, and that tile shifted two columns towards the arena's far side for spreads. With one crystal per
column the fetter stands on the lying crystal's tile for stacks, and at the far end of the bubble's row
for spreads. In stacks each bubble lands on the other pair's fetter. The third layout has no lying
crystal in those quadrants; there the bots fall back to solving safe tiles, each bubble landing on its
own half's fetter for stacks.

## Blowing Bubbles and Hydrobomb

Times from Tidal Roar's cast start; the scenario starts Hydrobullet's cast at 2 s (retail 60.09).

| Retail | Event |
| --- | --- |
| 64.86 | Hydrobullet Target on everyone (spread, resolves 86.53) |
| 67.97 | Hydrofall Target on two players (stack, resolves 92.60) |
| 78.63 | Sixteen airy bubbles spawn, four per edge; they roll at 3.03 y/s from 81.62 |
| 79.44, 87.60 | Hydrobomb: puddles (5 y, 3 s) drop under every player at 82.74, 84.75, 86.75 and 90.90, 92.91, 94.92 |

- The bubbles were the same in both runs and cover every 5 y lane between the grid lines once;
  the set looks the same after a quarter turn. UNVERIFIED: a mirrored set; what touching one does
  (the scenario binds for 5 s, following BossMod's reading of its Fetters).
- The two Hydrofall targets were in different halves in one run and in the same half in the other;
  there the stacks re-paired across the halves.
- No retail player stood in a puddle. UNVERIFIED: its damage; here two in a row kill.

The bots spread to game8's cardinals (tank north, D2 east, healer south, D1 west), then stack in
pairs at the corner between two neighbouring cardinals, each pair with one target, preferring game8's
tank-and-D2 and healer-and-D1 pairs. Grid lines (multiples of 5 y) stay 2.5 y from every bubble
rolling along them, so the routes run along them and cross a lane only after its bubble has passed.

## Strewn Bubbles and Twintides

Times from Tidal Roar's cast start; the scenario starts Hydrofall's cast at 2 s (retail 99.78).

| Retail | Event |
| --- | --- |
| 104.55 | Hydrofall Target on one player of each half (stacks resolve at 124.19) |
| 106.92 | Strewn Bubbles |
| 115.58 | Receding Twintides (14 y circle) or Encroaching Twintides (8 y safe centre), landing at 120.58 |
| 121.11 | First Sphere Shatter: four 20 × 10 y half columns from the north and south edges |
| 122.68 | Far Tide (donut) after Receding, Near Tide (circle) after Encroaching, landing at 123.65 |
| 124.14 | Second Sphere Shatter on the columns the first spared |

- Each wave fires two columns per half, one centre and one outer, and the halves take complementary
  columns. The two runs were mirror images. game8 also shows the lines coming from east and west;
  UNVERIFIED in retail.
- UNVERIFIED: how retail shows the lines in advance (the scenario stands the bubble-strewer EObj at
  the coming wave's origins); that the tides kill.

The bots follow game8's order (away from Ketuduke for the circle, in for the donut, stacks together),
each pair on its own side beside the centre line: in the column the first wave spares, then in the
one it hit. For east-west lines they turn a quarter counter-clockwise, as game8 says.

## Roar and Hundred Lashings

Times from Tidal Roar's cast start; the scenario starts Hydrobullet's cast at 2 s (retail 129.85).

| Retail | Event |
| --- | --- |
| 135.2 | Hydrobullet Target on everyone, resolving at 167.26 |
| 136.97 | Roar; four zaratans spawn at 141.25, 10 y north, east, south and west |
| 142.63 | Spring Crystals; the crystals do not move in this block and fire at 166.95 (hit 167.95) |
| 150.77 | Bubble Net: Bubble Weave and Foamy Fetters (14 s) at 156.24; two neighbouring zaratans get bubbles |
| 168.99 | Updraft; floating and bound from 170.24 |
| 172.54 | Hundred Lashings: each zaratan cleaves 180° (60 y) toward the player closest to it, landing at 175.74 |

- Two layouts seen: rows ±5 with the outer or the inner columns. Each quadrant then holds exactly one
  safe tile. UNVERIFIED: mirrored layouts; opposite bubbled zaratans.
- In both runs every zaratan turned to a handler standing about 1 y outside it: floating players
  took the plain zaratans, bound players the bubbled ones, as game8 says.

The bots follow game8: each debuff's players take its zaratans clockwise from north in T, D1, D2, H
priority, spread on the safe tile one quadrant clockwise of their zaratan, and step out behind it
once the crystals have fired.

## Angry Seas

Times from Tidal Roar's cast start; the scenario starts Hydrobullet's cast at 2 s (retail 185.91).

| Retail | Event |
| --- | --- |
| 190.66 | Hydrobullet Target on everyone, resolving at 202.36 |
| 193.77 | Hydrofall Target on one player of each half, resolving at 207.4 |
| 196.09 | Angry Seas: a 46 × 50 y rect from (0, −23) lands at 201.07, pushing 12 y (row 171) to the side of the centre line |

In both runs everyone stood 6 y beside the centre line, was pushed to the edge and spread there.
The bots do the same (tank and D2 north, healer and D1 south, west and east), then regroup in their
halves for the stacks. UNVERIFIED: one Hydrofall target per half (both runs had that).

## Fluke Typhoon towers

Times from Tidal Roar's cast start; the scenario starts Spring Crystals' cast at 2 s (retail 203.21).
Both runs had the same layout:

| Retail | Event |
| --- | --- |
| 203.26 | Four sphere crystals (8 y bursts) at (−15, 15), (−15, −5), (−10, −15), (−10, 0) |
| 213.81 | Bubble Net bubbles the crystals at (−10, −15) and (−10, 0) |
| 214.08 | Eight airy bubbles at fixed spots; touching one pulls you in (Riptide) and you float |
| 219.59 | Fluke Typhoon from (−20, 0): everything floating goes 20 y east at 224.58 |
| 226.19 | The crystals burst where they are (hit 227.16) |
| 229.52 | Four towers (4 y) at (10, 15), (14, 0), (10, −15), (−14, 0); an unsoaked one bursts across the arena |

- In both runs one player rode the (−7.5, 12.5) bubble to the (10, 15) tower. The towers' visuals are
  MapEffect slots 7, 9, 10 and 11, replayed as recorded.
- UNVERIFIED: game8's mirrored layout (not built: its slots are unknown); when a rider is let go.

The bots follow game8: tank and D2 west, healer and D1 east. D2, the DPS on the crystals' side, rides the
(−7.5, 12.5) bubble to the south-east tower; the tank takes the west tower, and the east towers go north to
south by T, D1, D2, H (D1 north, healer middle). Each waits clear of the bursts and the bubbles.

## Time of day

Territory 1179's TerritoryType has FixedTime 1200: the duty is always at noon, whatever the Eorzea
clock says. A client-side load does not apply it, so the zone lit by the real clock (night on some
zone-ins); `ZoneControl` now pins the clock to a territory's FixedTime on entry and restores any
earlier override on revert. Not checked in game.
