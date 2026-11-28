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
players in three inner segments, or spread 8 y out on three colours. They take the first Pop under
knockback immunity while standing in the safe slice, take the second, walk to a point 12 y from their
Trapshooting spot, and face so the march ends on it.
