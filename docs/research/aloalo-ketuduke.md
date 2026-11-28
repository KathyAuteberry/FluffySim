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
  start where the gales carry them onto a safe tile. For stacks, a half's bubble lands on its
  fetter's tile.
- UNVERIFIED: which players Hydrofall marks (the scenario marks one per half); weather and BGM;
  whether leaving the square kills; the order markers' actors (placed at the squares' origins).

The bots solve the spots from the rule above rather than copying game8's diagrams, which are images.
They use game8's opening split; their exact tiles are not yet checked against the guide.
