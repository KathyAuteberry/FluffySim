# Another Aloalo Island: Statice

Normal criterion, Statice's room at (−200, −200, 0) of territory 1179 (floor height −200), a circle of
radius 20; entrance barrier EObj 2002872 (layout 0x9A0E26 / 0x9A0E28) at (−200, −200, 25.5). Statice
is BNpcBase 16477, BNpcName 12506. Evidence: the same two Duty Recorder runs as Ketuduke and Lala
(2026-11-27), fifteen Statice pulls, none a kill. Strategy: game8 (https://game8.jp/ff14/574133).
Reference: BossMod `C03AAI/C033Statice`.

## Trick Reload and Trigger Happy

Times from Aero IV's cast start; the scenario starts it at 2 s. Fifteen retail pulls.

| Retail | Event |
| --- | --- |
| 0 | Aero IV, raidwide; map slot 42 → 0x00020001 at 5.6 |
| 10.7 | Trick Reload; eight loads (Locked and Loaded 35109 / Misload 35110) from 16.7, every 1.07 s |
| 25.3 | Trapshooting; 6 y spreads on everyone (35163) or a 6 y stack (35162) at 33.4 |
| 35.4 | Headmarkers 390–395 number six slices (BNpc 16582 at 12 y, 1 north, then clockwise); Trigger Happy: five 60° cones (35148) and a harmless one (35207) over the safe slice, landing at 40.4 |
| 44.6 | Ring a Ring o' Explosions; six bombs (BNpc 16481) at 48.6: the centre and a pentagon of radius 15 |
| 57.8 | Trapshooting again, the other of stack and spread, at 65.9 |
| 64.3 | The lit bomb and the two tethered with it burst (35165, 12 y), landing at 65.8 |

- Exactly two of the eight loads misload. A misload on the first load means stack first, and the other
  misload's place (1–6) numbers the safe slice; otherwise spreads come first, the first misload numbers
  the slice and the last load misloads. All fifteen pulls fit.
- The bombs tether (54) in two directed triangles; one holds the centre bomb and any two corners. The lit
  bomb arrives lit in its spawn packet (byte 149, read here as animation state 0). Any bomb can be lit.
- UNVERIFIED: that the cones and bursts kill; how many the stack needs (all four took it).

The bots spread on the cardinals at 9 y or stack north of Statice, then stand 9 y into the safe slice,
then take spots at least 13 y from every bursting bomb (one stack spot, or four at least 7.5 y apart).

## Dartboard and Surprise Balloon

The second Trick Reload. Times from its cast start; the scenario starts it at 2 s (retail 74.5 after
the first Aero IV). Fifteen retail pulls.

| Retail | Event |
| --- | --- |
| 0 | Trick Reload; loads as in the first, from 6.1 |
| 14.7 | Ring a Ring o' Explosions; bombs at 18.4, unlit; the lit one gets animation state 0 = 1 (ActorControl 62) at 20.8 |
| 19.8 | Dartboard of Dancing Explosives; map slot 39 → 0x00020001 and Bull's-eye (3742, 18 s) on three players at 23.4 |
| 23.8 | The dance: 3 or 4 rounds 1.1 s apart; each moves every corner bomb one corner clockwise (MoveBomb 35434, Knockback row 62) |
| 32.5 | Trapshooting, landing at 40.6; the bombs burst at 38.3 |
| 41.7 | Uncommon Ground: a raidwide (35156) if the Bull's-eye players stand on three colours, else 36034 on them |
| 50.1 | Surprise Balloon; balloons at (−10, 0) and (10, 0) (slots 40, 41) at 54.7; four needles from 55.0, 1.6 s apart |
| 57.3 | Beguiling Glitter; Forward March / About Face / Left Face / Right Face (3538–3541, 16 s) at 61.8 |
| 64.4 | Trigger Happy, landing at 69.4 |
| 64.8 | The first balloon pops (Pop 35150, Knockback row 185: 13 y) at 67.1; the second at 71.9 |
| 72.6 | Trapshooting, the other kind, at 80.7; the marches (Forced March 1257, 2 s, 12 y) at 77.7 |

- Burst positions in every pull fit the dance: a corner bomb ends `rounds` corners clockwise of its spawn.
  Fifteen MoveBomb hits mean three rounds and twenty mean four.
- Dartboard colours (BossMod's reading): twelve 30° segments from south, counter-clockwise on the map,
  red, blue, yellow outside 12 y; inside, one segment behind.
- The needles fire in spawn order, west to east when the east balloon goes first and east to west
  otherwise; the first and last needles' lines run through the balloons.
- In every retail pull most players used Arm's Length or Surecast for the first Pop and took the second.
- UNVERIFIED: that a failed Uncommon Ground kills (the one failure hit the three Bull's-eye players).

The bots dodge the bursts near their colour spot, then stack around the middle with the Bull's-eye
players in three inner segments, or spread 8 y out on three colours. Colours follow game8: tank blue, healer
yellow, DPS red, with D1 taking the tank's or healer's colour when that player has no Bull's-eye. They take the first Pop under
knockback immunity while standing in the safe slice, take the second, walk to a point 12 y from their
Trapshooting spot, and face so the march ends on it.

## Present Box and Fireworks

The scenario starts Ring a Ring o' Explosions at 2 s, so Present Box casts at 7.1. Fourteen retail pulls.
Times from Present Box's cast start (retail 177.1 after the first Aero IV, 18.7 after the second Aero IV).

| Retail | Event |
| --- | --- |
| −5.1 | Ring a Ring o' Explosions; bombs at −1.3, the lit one by ActorControl 62 at 0.45 |
| 0 | Present Box; at 4.0 two surprising claws (16484) at 8 y on one axis, two surprising missiles (16482) at 20 y on either axis, four surprising staffs (16483) at (±8, 0) and (0, ±8) |
| 4.6 | Follow tethers (17): missiles to two players, claws to the other two |
| 5.1 | Fireworks; Faerie Ring donuts (35158, 6–12 y UNVERIFIED inner) from the staffs at 7.2, landing at 18.2 |
| 8.7 | Headmarker 97 (20 y spread) on the missile players; 347 (3 y pair stack) on a claw player at 9.7 |
| 8.8 / 12.8 | Claws start walking to their players at about 2.9 y/s, missiles at about 3.9 y/s |
| 12.7 | Burning Chains between the missile players (tether 9, headmarker 220); unbroken chains hit both (36030) at 17.8 |
| 16.6 | The lit triangle bursts, landing at 18.1 |
| 17.8 | Fireworks: the spreads (35168) and the pair stack (35167) |

- A claw or missile that reaches its player kills them (Death by Claw 35160, Missile Burst 35159); one
  retail pull lost a player to a claw at 19.6, after the stack.
- Safe from every donut: within 6 y of a staff, or more than 12 y from all of them (the diagonals near
  the edge).
- Claws spawn on one axis and missiles on one axis, each chosen independently; the staffs are always the
  four cardinals.
- The lit triangle always holds the centre bomb. Its two corners are never east with west or south-east
  with south-west, which leaves eight patterns.
- Burning Chains broke (status 769 lost) at 16.8–17.3, with the pair 36–39 y apart. Four pulls failed, one
  of them at 37 y.
- Claws and missiles stop moving 19.4–19.7 after the cast. A claw 7 y behind its player at the Fireworks
  never caught up; one 6 y behind caught its player at 19.6.

Safe rim spots per pattern come from BossMod's `Fireworks1Hints`; retail end positions agree in all eight
patterns. The two exceptions are the missile spots of the hard patterns: BossMod's sit 150° apart, but the
retail pairs that broke their chains stood about 180° apart (see open issue C18).

The missile players stand in the middle until the chains appear, then run to the rim spot away from their
own missile. Each claw player lures their claw toward one rim point, then runs along the rim to the shared
claw spot for the pair stack. The bot picks the lure point and departure time that keep its claw farthest
away, simulating the claw's pursuit.

## Pinwheeling Dartboard

Times from Pinwheeling Dartboard's cast start; the scenario starts it at 2 s (retail 12.2 after Shocking
Abandon, the tank buster after Present Box). Twelve retail pulls; Shocking Abandon itself is not built.

| Retail | Event |
| --- | --- |
| 0 | Pinwheeling Dartboard (36028) |
| 2.7 | Ball of Fire (16480) at the centre |
| 3.6 | Dartboard on (slot 39 → 0x00020001); Bull's-eye (3742, 18 s) on two players |
| 3.9 | Homing Pattern (16478) in the inner ring on the cancelled colour: (6.4, 6.4) red, (2.3, −8.7) blue, (−8.7, 2.3) yellow |
| 5.5 | Headmarker 156 (clockwise) or 157 (counter-clockwise) on the ball; Fire Spread: three walls (35154, 12 y × 5 y from 8 y out) 120° apart, landing at 13.5 |
| 13.5 + 1.1·k | Eleven more walls (35321), each turned 10° further |
| 8.7 | Fireworks; headmarker 97 on two players at 12.3, 347 on one other at 13.2 |
| 16.2 | Burning Chains between the 97 players (tether 9, headmarker 220) |
| 21.3 | Spreads (35168) and the pair stack (35167); chains judged with them |
| 21.85 | Uncommon Ground: 35156 if the two Bull's-eye players stand on two colours, neither the cancelled one; otherwise 36034 |
| 24.8 | Dartboard off (slot 39 → 0x00080004) |

- Walls start on a multiple of 30°: one of four offsets (0°, 30°, 60°, 90° modulo 120°). A counter-clockwise
  marker turns them +10° per step on the map angle from south: a player at 148° was hit by the wall at 150°
  nine steps after it started at 60°.
- Every judged pull fits the colour rule (one pull passed with both players within 5° of a segment boundary).
  The pull that failed with two different colours had one
  Bull's-eye player on the cancelled colour.
- Walls are not lethal in normal mode: hit players lived through the next Aero IV.
- Bull's-eye, spread and pair roles are rolled independently; any overlap occurs.

The bots use the method game8 credits (BossMod `Fireworks2Hints`). Relative north is the wall whose two sides
are both allowed colours. The spread players stand 95° to either side of it on the rim, which keeps them on
those two colours. The others gather at relative north, with Bull's-eye players 5° to either side of the wall's
line. Everyone waits in the middle, which the walls never reach, and leaves when the path is clear. After the
resolution they return to the middle, or sidestep along the rim ahead of a wall when the middle is out of reach.
