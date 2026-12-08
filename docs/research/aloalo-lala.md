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

## Planar Tactics

Times from Planar Tactics' cast start; the scenario starts it at 2 s. Four retail pulls, all cleared.

| Retail | Event |
| --- | --- |
| 5.9 | Forward March (3715, 16 s), Times Three or Five (3721/3790), Subtractive Suppressor Alpha (3724, 22 s) with 1, 2, 2 and 3 stacks, Surge Vector (3723, 22 s) on two players |
| 7.1 | Arcane Mine: Lala (34969) and eight helpers (34970), each casting an 8 × 8 y square from its tile's north edge |
| 11.9 | Turn markers (493 clockwise, 494 counter-clockwise) |
| 20.1 | The mines arm |
| 21.9 | Forced March (3719, 6 s): 24 y at 4 y/s, along the facing turned a quarter per multiplier step in the marker's direction |
| 22.9 | Headmarker 62 on the Surge Vector players |
| 27.3 | Inferno Theorem |
| 27.96 | Symmetric Surge (34974): a 6 y stack on each Surge Vector player, shared by two |

- The mines fill a 3 × 3 block of 8 y tiles around Lala, minus one corner: south-west, north-west and
  north-east each missing once or twice; the south-east corner was never missing.
- The first player to enter a mine sets it off: Arcane Combustion (34971) on them about 0.45 s later,
  taking one Subtractive stack. Stepping on a mine with none left is Massive Explosion (34972).
- UNVERIFIED: that leftover stacks at 27.9 set off Massive Explosion 34973, and that both explosions kill.

The bots follow the cleared retail lanes, turned to the missing corner (shown with north-west missing):
3 stacks march south down the far column from its north edge; 1 stack east along the near row; one
2-stack east along the middle row and the other along the far row. The middle row's 2-stack pairs with
the 1-stack and the far row's with the 3-stack, chosen so each pair holds one Surge Vector. Each bot
faces so the turned march runs down its lane.

## Spatial Tactics

Times from Spatial Tactics' cast start; the scenario starts it at 2 s. Three retail pulls.

| Retail | Event |
| --- | --- |
| 5.9 | Subtractive Suppressor Beta (3725, 23 s) with 1, 2, 3 and 4 stacks |
| 7.1 | Arcane Array: the same two Bright Pulse snakes as Analysis, from 15.9, one tile every 1.21 s |
| 11.1 | Six arcane fonts and one arcane globe on the pulse paths |
| 17.3 | The globe's Radiance (36127) hits everyone 0.19 s after its tile's pulse |
| 17.3 to 27.0 | Each font's Inferno Divide (34963): a cross 8 y wide over the whole arena, 0.19 s after its tile's pulse |
| 21.3 | Angular Addition; the third Arcane Blight from 26.4, landing at 32.35 |

- Every hit (Radiance or a cross) takes one Beta stack: the globe takes one from everyone, and the
  crosses must take the rest. The two retail layouts are one layout turned half a circle.
- UNVERIFIED: that a hit with no stacks left, or stacks left at 28.9, is a lethal Massive Explosion.

The bots stay in the middle row, which no pulse crosses, and step between columns between crosses:
a 1-stack bot dodges every cross; a 2-stack bot stands in the outer column whose only font fires last;
3- and 4-stack bots stand in the column with two fonts, and the 4-stack bot then steps into the opposite
outer column for its font's cross.

## Symmetric Surge and Arcane Plot

Times from Symmetric Surge's cast start; the scenario starts it at 2 s. Two retail pulls, both cleared.

| Retail | Event |
| --- | --- |
| 5.9 | Surge Vector (3723, 37 s) on two players |
| 7.1 | Constructive Figure: three golems at x 22.5, rows 16, 0 and -16, facing across; Aero II (8 y wide lines) from 16.0, landing at 29.94 |
| 12.2 | Arcane Plot: two pulse lines from 16.0, the first squares landing at 21.0, one step every 1.2 s, seven steps |
| 24.3 | Arcane Point: headmarker 23 on everyone, Lala's cast landing at 29.4; Powerful Light (34982) on each occupied square at 30.2 lights it |
| 33.5 | Explosive Theorem: 8 y spreads on everyone (34984) and headmarker 229, landing at 38.5 |
| 39.1 | Telluric Theorem: 8 y puddles where the spreads landed, at 43.6 |
| 42.97 | Symmetric Surge pair stacks (headmarker 62 at 37.9) |
| 45.4 | Every lit square clears |

- Map slots number the 5 × 5 squares row by row from the north-west: slot = 13 + 5 × row + column.
- Arcane Plot pulses the west column north from its south end, and a line east along the south row
  from its second square that turns north down the second column from the east. The other retail
  layout is the same turned half a circle, golems on the west.
- UNVERIFIED: that Aero II and the puddles kill, and that a lit square burns whoever stands on it
  as the spreads land; in retail everyone stayed off them until they cleared.

The bots play game8's pairs with the golems as north: tank and D1 on the left (north here, mirrored for the
half-turned layout), healer and D2 on the right, the DPS swapping when both Surge Vectors fall in one pair.
They stand on the cleared retail pull's squares: the right pair on the two unlit middle squares of the south
row, the left pair on the north row's, the DPS farther from the golems. Each player then steps one square
out (south pair into the middle row, north pair to the north edge) for the spreads, and the pairs
stack between the puddles.
