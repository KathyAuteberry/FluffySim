# Another Aloalo Island: Lala

Normal criterion, Lala's room at (200, −300, 0) of territory 1179 (floor height −300); entrance
barrier EObj 2002872 at (200.28, −300, 25.77). Lala is BNpcBase 16446, BNpcName 12639. Evidence: the
same two Duty Recorder runs as Ketuduke (2026-11-27), five Lala pulls, two kills. Strategy: game8
(https://game8.jp/ff14/573819). Reference: BossMod `C03AAI/C032Lala`.

## Angular Addition and Arcane Blight

Times from Inferno Theorem's cast start; the scenario adds 2 s.

| Retail | Event |
| --- | --- |
| 0 | Inferno Theorem (raidwide) |
| 9.3 | Angular Addition: Times Three (34953, status 3938) or Times Five (36142, 3939) on Lala |
| 14.4 | Headmarker 484 (clockwise) or 485 (counter-clockwise) on Lala; Arcane Blight: Lala's cast names the side (34955 front, 34956 back, 34957 left, 34958 right), a helper casts the 270° cone (34959, no omen), landing at 20.4 |

The cone faces the named side turned a quarter per multiplier step in the marker's direction. All
eleven retail blights fit; ×3 clockwise ends a quarter counter-clockwise, ×5 clockwise a quarter
clockwise, as game8 puts it. The bots stand 8 y out in the quarter the cone spares.

## Analysis and Targeted Light

Times from Inferno Theorem's cast start; the scenario starts Analysis' cast at 2 s (retail 25.8).

| Retail | Event |
| --- | --- |
| 29.7 | Front, Back, Left and Right Unseen (3726–3729), one each |
| 30.9 | Arcane Array: two arcane globes, and Bright Pulse squares (8 × 8 y) from 39.7, one tile every 1.2 s |
| 36.1 | Angular Addition; Times Three or Five (3721/3790) on every player at 39.8, their turn markers (493 clockwise, 494 counter-clockwise) at 44.7 |
| 41.2 | The second Arcane Blight, landing at 47.2 |
| 41.0 and 49.5 / 50.7 | Each globe radiates 0.18 s after a pulse crosses its tile |
| 50.4 | Targeted Light from Lala on every player, landing at 55.85; the unseen sides turn at 55.5 |

- The pulses snake through the two outer rows from opposite corners, the same in both runs; the
  middle row is never hit. Two globe layouts were seen (an early globe on one path's second tile, a
  late one on the other path's eighth or ninth).
- A light is harmless to whoever has its source in their unseen quarter; anyone else takes extra
  damage and Damage Down (2911), and Targeted Light also knocks them back (Knockback row 1). The
  unseen side turns like Arcane Blight: a quarter per multiplier step in the marker's direction (all
  four retail turns fit).
- UNVERIFIED: that a pulse kills; the knockback's distance (8 y here).

The bots wait in the middle row, step 4.5 y into the blight's safe quarter, come back, and before each
light turn so its source sits square in their unseen quarter.
