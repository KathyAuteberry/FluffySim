# Lime batch 6 (recorded 2026-12-24 and 2026-12-29)

UCoB only: one ACT log with 14 pulls, five RaidTraces and five Duty Recorder replays. A second ACT log, from 2026-12-28, holds
no encounter, and no ACT log covers 2026-12-29. The traces hold 22 pulls: 15 reach P3, 13 Tenstrike Trio, 12 Grand Octet,
11 P4 and 3 P5. Pull 5 is a clear (16:16) and the first recording of P5 up to the enrage.

The random patterns were counted over all 175 traced pulls from both parties, not only these.

## Compared with the native scenarios

| Phase | Result |
|---|---|
| P1, Heavensfall, Nael's lines, Seventh Umbral Era, the six trios | Every time within about 0.1 s. Nael's divebombs were not reached. |
| Heavensfall cones | **Error, fixed:** the second set always fills the gaps of the first. |
| Grand Octet | **Error, fixed:** Twintania can also stand opposite Bahamut. |
| P4, second rotation | **Fixed:** 0.1 to 0.3 s late from the Liquid Hells on, and Ravensbeak comes 0.74 s after Death Sentence. |
| P5 | The fourth Exaflare and fifth Morn Afah, until now BossMod's, are right within 0.2 s. **Added:** the start of the enrage cast. |

## Random patterns

| Mechanic | Seen |
|---|---|
| Heavensfall, first cones | either set (65 and 58) |
| Heavensfall, second cones | always the other set (123 of 123) |
| Heavensfall, Meteor Streams | four, then the other four (120 of 123; three pulls had one player twice) |
| Grand Octet, dive direction | anticlockwise from a cardinal Bahamut, clockwise from an intercardinal (25 of 25) |
| Grand Octet, stack | one tank, one healer, two DPS (24 of 24) |
| Heavensfall Trio, bursts | step 22.5 degrees one way, 27 clockwise and 25 anticlockwise |
| Fellruin, Heavensfall Trio | the three bosses in all six orders |
| Tenstrike, second Earth Shakers | the other four players (34 of 36; the two exceptions are probably deaths) |
| Nael's Iceballs | one order, repeated; dead players are skipped (inferred, since deaths were not read directly) |
| P4, second line | opens with the other of Dynamo and Chariot (every pull with two lines) |
| P4, Hatches | three DPS (31 of 33) |

Too few to call: Morn Afah took the same target twice running in 6 of 16 (chance is about 2), and no Exaflare direction repeated
within a pull (5 pulls, 16 Exaflares; chance is about 8%). The sim keeps both random.

## Left out of the sim

- P1's pushes depend on damage. The second came before the second Hatch in 17 of 19 pulls. The third came before the last Liquid
  Hells in 6 pulls and after them in 10; the sim always plays it after.
- P4: once one add dies, the other casts its Fury almost at once.
- P4's second Megaflare is still unrecorded: nothing up to 123.04 s, and the sim plays it at 125.88 s.

## Reading ACT logs

Type 20 lines carry a stale heading. Take cast headings from types 263 and 264.
