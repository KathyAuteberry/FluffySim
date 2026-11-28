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
