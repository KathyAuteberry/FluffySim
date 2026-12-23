# Dancing Mad: tank mitigation, Kitten's guide and the logs

2026-12-25. Source: Kitten's guide, `https://kitten-erp-guides.moe/ultimates/dmu/`, read that day. "Secondary" is the
guide's word; it doesn't list the actions. Read here as Bulwark, Thrill of Battle, Dark Mind and Camouflage.

## What the guide asks for

| Hit | Who presses what | Reprisal | Page |
|---|---|---|---|
| P1 Revolting Ruin III, first | MT takes both with every mitigation | not named | `p1/graven_image_1` |
| P1 Hyperdrives after GI1 | ST, all personal mitigations | not named | `p1/graven_image_1` |
| P1 Revolting Ruin III, second | One tank takes both, preferably with an invuln | not named | `p1/graven_image_2` |
| P1 Hyperdrives after GI2 | Page is silent; the overview's order ends with an MT invuln | not named | `p1/graven_image_2` |
| P2 Ultimate Embrace, first | Both tanks, everything, unless a WAR invulns | not named | `p2/forsaken` |
| P2 Trine, Wings then Ultimate Embrace | All strong mitigations timed over both, short one kept for Embrace | not named | `p2/trine` |
| P3 Elements, Thunder III | Exdeath tank invulns both hits | not named | `p3/bowels_of_agony` |
| P3 after Limit Cut, first Thunder III | Each tank on its hit: secondary, short, Rampart; Rampart late enough to cover the next one too | Chaos tank, "should use" | `p3/bowels_of_agony`, Tankbuster strategy |
| P3 after Limit Cut, second Thunder III | Each tank: the 40% with Rampart still up; ISISS: Chaos tank invulns | Exdeath tank, "should use" | same |
| P3 Black Hole, first Thunder III | ISSIS: Chaos tank invulns both; otherwise a swap, **mitigation not named** | **silent** | `p3/black_hole` |
| P3 Black Hole, last Thunder III | **Not named there.** The Limit Cut section says Rampart, secondary and short must go early enough to be back for it | **silent** | `p3/black_hole` |
| P5 Fell Forces, first | Shared: the 40% and short | not named | `p5/flood` |
| P5 Maddening Orchestra, first | Flare tank: Rampart and short; Holy tank: invuln | not named | `p5/maddening_orchestra` |
| P5 Fell Forces after Celestriad | Secondary and short | not named | `p5/celestriad` |
| P5 Maddening Orchestra, second | Other tank invulns; both mitigate the third auto, the 40% over the flare | not named | `p5/stray_apocalypse` |

No tank mitigation is given for P4 Kefka Says or P5 Forsaken.

## What the sim does

- After Limit Cut, Learn Mode asks for exactly the plan above. The short mitigation is asked for again on the second
  buster where it is back in time, which the guide only implies (it calls ISSIS dangerous for WAR and GNB because theirs
  isn't).
- Black Hole's shared sets ask for Rampart, secondary and short. That is an inference from the Limit Cut section and from
  the logs below; no Reprisal is asked for.
- Reprisal on Exdeath takes 10% off either fight's shared hits. No tank needs it to live.
- Every other hit in the table is a plain tankbuster in the sim: no mitigation is checked or asked for, except Elements'
  invuln, and the Orchestra invuln, which is asked for but not checked.

## What the logs say (Thunder III, BB0C, tanks without a shield)

Damage with the known reductions divided out, already after the tanks' own passive. Tanks had 325k HP.

| Set | Hits | Before mitigation |
|---|---|---|
| Elements | 11 | 554k to 595k |
| After Limit Cut, first | 4 | 538k to 587k |
| After Limit Cut, second | 3 | 494k to 582k |
| Black Hole, last | 1 | 580k |
| Any second hit on the same tank | 41 | 1.34M to 1.57M |

The guide's estimate is about 580k. A full-HP tank alone would need about 34 to 45%. The sim asks for 40%, the owner's
Limit Cut figure, because healers cover the rest. Rampart, secondary and short together give 48 to 54%.
All six tank hits logged at Black Hole's last buster, four pulls, had Rampart, the secondary and a short mitigation up (one Dark
Knight used Oblation instead of The Blackest Night). Reprisal was on Exdeath for five of the six.
