# Falenas batch 3 (recorded 2026-12-16 to 2026-12-20)

Two ACT logs, five RaidTraces and five Duty Recorder replays from one party. The traces and replays are the same
evening. Game build 2026.11.25. Times below are seconds from the scenario's own zero unless said otherwise.

## Inventory

| Recording | Duty | Pulls | Furthest | Clear | New |
|---|---|---|---|---|---|
| ACT `…1215.log` | — | 0 | empty file | — | — |
| ACT `…1216.log` | FRU | 4 (4:43, 10:55, 10:00, 8:04) | P4 Darklit Dragonsong (pull 1), the others P1 to P3 | no | nothing |
| ACT `…1219.2026.12.20.log` | DMU | 7 (1:03 to 17:39) | P5, Forsaken Null's first set (pull 4); pulls 2 and 6 reach P4 Kefka Says | no | nothing |
| Trace `131240-duty280`, replay 21.02.29 | UCoB | 7 (22 to 964 s) | the kill | **pull 6, 964 s** | first UCoB clear: Seventh Umbral Era, P4's second busters, the end of P5 |
| Trace `140851-duty539`, replay 21.33.22 | UWU | 5 (8 to 604 s) | Ultimate Annihilation | no | — |
| Trace `143505-duty539`, replay 21.38.19 | UWU | 3 (12, 37, 37 s) | Garuda | no | — |
| Trace `144017-duty539`, replay 22.36.50 | UWU | 9 (7 to 799 s) | the kill | **pull 8, 799 s** | Primal Roulette, second recording |
| Trace `154343-duty694`, replay 23.23.26 | TEA | 11 (11 to 986 s) | the kill; the next best is 497 s, into P3's Wormhole Formation | **pull 11, 986 s** | first TEA recording; not compared here |

Strategies: the UWU party plays the Tuufless roulette (north-west/north, orbs 2-2-1-1). The bots keep following the
guide wherever the party did something else.

## Comparison with the native scenarios

| Duty | Result |
|---|---|
| UWU | Every timed cast within 0.1 to 0.4 s; the rest depends on damage (gaol, nails, plumes). **One error, fixed:** Ultimate Annihilation's Crimson Cyclone lacked the cross (11104) it leaves behind, 19,000 to 24,000 on a non-tank. |
| UCoB | P1, Heavensfall, Nael and the trios within 0.1 s, P5 within 0.12 to 0.36 s. **One error, fixed:** P4's second pair of tank busters comes at 113.70 s. (Corrected 2026-12-30: only Twintania's; Nael's follows 0.7 s later, see `lime-batch-6.md`.) |
| FRU | Everything reached within about 0.1 s. Nothing to fix. |
| DMU | Everything reached within about 0.1 s, up to Forsaken Null's first set. Only the autos drift, and Black Hole's late 47856 hits up to 0.1 to 0.5 s later than in the sim. Nothing to fix. |

### UWU details

- Ultimate Suppression came from reference code until now. The traces confirm it: Mistral Song, eruptions 3, 3, 2, 2,
  six Light Pillars, and a random laser order.
- **Mistral Song is a cone (C15 closed).** In 22 songs of Garuda's sisters it hit players up to 54 degrees off the line to
  its target and 16 y to the side of it, which a 10 y wide charge cannot. Garuda's own missed everyone from 86 degrees out.
  The sim's 150 degree cone (75 each side) lies between the two; nobody stood from 54 to 86.
- The Full Phase's spacing is right as long as Ultima is pushed under half health in time. Otherwise 92 more seconds
  are played: Homing Lasers, Eye of the Storm, Radiant Plume, Diffractive Laser and two Vulcan Bursts. Not simulated.
- Primal Roulette is recorded twice: here in the order Garuda, Ifrit, Titan, and in batch 1's `20261127-162539-duty539`, whose last
  pull is a clear too (780 s; missed at first), in the order Titan, Ifrit, Garuda. That one matches the times extrapolated
  from this one within 0.15 s, with the clones on the same two cardinals. Only the order Ifrit, Garuda, Titan and the push speed stay UNVERIFIED.
- Cosmetic only, left alone: the second Weight of the Land set shows a boss cast (11108) in the sim that retail doesn't,
  and 11136 isn't in the sim.

### UCoB details

- Seventh Umbral Era, four pulls, counted from its hit: Nael untargetable -5.3 and gone -5.2, weather 30 and P3's music
  -4.1, Bahamut lands -1.0, the hit 0 (an 11 y push), Calamitous Flame 2.97, 3.99 and 5.08, Calamitous Blaze 7.94,
  Bahamut targetable 11.0. All within 0.1 s of each other. The party stands in the south Neurolink and is pushed from 8.3
  to 19.3 y. The tank limit break was pressed from 1.1 to 0.4 s before the hit; two were level 3 and two level 2, and
  all four parties lived.
- P4: Twintania died 114.0 s and Nael 116.2 s after Bahamut's Favor, before the second Megaflare, which is still unrecorded.
- P5: Bahamut died at 175.8 s, during the fourth Akh Morn. The fourth Exaflare and the fifth Morn Afah are still unrecorded.
  One tank took the second Akh Morn alone, the other took the third under invulnerability; the first and fourth were shared.
- Grand Octet: Bahamut north, dives anticlockwise; Nael north-east; Twintania west, 90 degrees from Bahamut.
- The intermission before P5 is recorded in full (battle talks 18102 to 18107, Teraflare, the Phoenix, weather 30 to 32).

## New scenarios

| Mechanic | Evidence | Certainty | Value | State |
|---|---|---|---|---|
| UWU Primal Roulette | two clears | two orders recorded, the third extrapolated | high: the last missing UWU row | built |
| UCoB Seventh Umbral Era | four pulls | high | medium: the last missing UCoB row, one limit break to time | built |
| UWU Titan after Mario Kart's Mountain Buster | four pulls | high up to 13 s, low after | low: Tuufless says most groups kill him first, and two of the four did within 8 s | not built |
| UWU Ultima not pushed in time | one long pull | medium | low: a party that needs it is behind on damage | not built |
| UCoB intermission before P5 | the clear | high | low: nothing to solve | not built |
| TEA, any phase | one clear and one pull into P3 | not looked at | high | left to the TEA work |

Titan's ending, from Mountain Buster (11107): boulders in the centre from 4.3 s, one every 2 s, each bursting 6 s
later; two Weights of the Land at 4.2, 7.2 and 10.2 s; woken Landslides at 10.5 and 12.8 s; four Weights at 27.2 s.
