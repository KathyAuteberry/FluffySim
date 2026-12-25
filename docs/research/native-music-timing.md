# Where retail's music is when the native scenarios start (2026-12-25)

Read only. UCoB was done on 2026-12-24 (`docs/handover/open-issues.md`).

**Method.** Each scenario ran headless once (`ExportTimeline`, strat 0, seed 0). Its boss action effects were lined up, by action id
and spacing, with every pull in the retail recordings that reaches the same stretch; the pull's last BGM command (director
command `0x80000001`) then says which track plays and for how long it had. Only the best alignment of each pull counts.
A command repeats at every wipe reset, so a phase that opens a pull has no fixed position.

**Recordings.** RaidTraces: 17 DMU, 9 FRU, 5 TOP, 5 UWU, 1 TEA and 1 DSR. ACT logs: 16 days each of DMU and FRU, 3 of TOP, 1 each of
UWU, TEA and DSR. Three contributor Duty Recorder files of DSR (opcode 0xA9 in build 14251429, command at byte 8, track at 12).
Logs and traces of one evening show the same pulls, so they check each other rather than add up. The pull count is that of the
source with most pulls. Times are when the client received the packets; the start of a track's audio was not measured.

"Before" is this repository before the change. A switch is written `track @ seconds after the scenario starts`.

| Scenario | Track | Before | Retail: seconds in, median (range) | Pulls | Track changes in retail | Result |
|---|---|---|---|---|---|---|
| DmuBlackHole | 20293 | 20293 from 0 | 163.41 (163.27 to 163.62) | 8 |  | set to 163.35 |
| DmuCelestriad | 20294 | 20294 from 0 | 73.94 (73.88 to 73.97) | 4 |  | set to 73.92 |
| DmuElements | 20293 | 20293 from 28 | 28.13 (28.06 to 28.20) | 44 |  | already right |
| DmuExaflares | 20294 | 20294 from 0 | 116.88 (116.87 to 117.03) | 3 |  | set to 116.87 |
| DmuFlood | 20294 | 20294 from 38.83 | 38.94 (38.90 to 38.96) | 4 |  | already right |
| DmuForsakenNull | 20294 | 20294 from 0 | 168.04 (167.96 to 168.14) | 3 |  | set to 168.03 |
| DmuForsaken | 20292 | 20292 from 0 | 26.01 (25.93 to 26.06) | 105 | 20293 @ 91.30 (75.2 to 114.0, 32 pulls) | set to 26.0 |
| DmuGodKefka | 20294 | 20294 from 0 | 21.41 (21.40 to 21.45) | 4 | 20293 @ 98.89 (98.9 to 98.9, 1 pulls) | set to 21.4 |
| DmuGravenImage1 | 20293 | 20293 from 0 20289 @ 10.10 | 37.15 (16.53 to 1579.05) | 293 | 20289 @ 10.01 (10.0 to 10.1, 293 pulls); 20293 @ 49.32 (42.5 to 52.8, 21 pulls) | already right |
| DmuGravenImage2 | 20290 | 20290 from 13.4 | 13.48 (13.37 to 13.71) | 224 | 20293 @ 42.07 (40.8 to 46.2, 5 pulls) | already right |
| DmuGravenImage3 | 20291 | 20291 from 17.6 | 17.74 (17.60 to 17.87) | 201 | 20293 @ 41.53 (40.2 to 42.1, 5 pulls) | already right |
| DmuKefkaSays | 20293 | 20293 from 0 | 343.95 (342.06 to 350.95) | 5 |  | set to 343.95; retail varies with the P3 kill |
| DmuLimitCut | 20293 | 20293 from 108.6 | 108.56 (108.46 to 108.63) | 37 |  | already right |
| DmuOrchestra | 20294 | 20294 from 0 | 143.23 (51.15 to 143.27) | 4 |  | set to 143.22 |
| DmuTrine | 20292 | 20292 from 147 | 147.04 (146.49 to 147.64) | 68 | 20293 @ 28.26 (28.2 to 28.3, 2 pulls) | already right |
| DmuUltimaRepeater | 20294 | 20294 from 0 | 21.43 (21.41 to 21.47) | 4 |  | set to 21.4 |
| DsrCauterize | 926 | 926 from 99 | 95.98 (95.97 to 96.06) | 3 |  | set to 95.92 |
| DsrDeathOfTheHeavens | 925 | 925 from 0 | 83.32 (83.21 to 83.45) | 8 | 1 @ 78.89 (78.9 to 78.9, 1 pulls); 921 @ 39.08 (39.1 to 39.1, 1 pulls) | set to 83.35 |
| DsrDoubleDragons | 1 | 926 from 0 | -0.06 (-0.07 to -0.01) | 6 | 926 @ 3.08 (3.0 to 3.1, 6 pulls); 921 @ 90.75 (90.8 to 90.8, 1 pulls) | set to silence, 926 @ 3.08 |
| DsrDragonKing | 926 | 907 from 0 | 210.04 (208.41 to 211.67) | 2 | 1 @ 1.77 (1.7 to 1.8, 2 pulls); 907 @ 15.00 (15.0 to 15.0, 2 pulls); 921 @ 151.65 (151.7 to 151.7, 1 pulls) | set to 926 from 208.4, silence @ 1.77, 907 @ 15.0 |
| DsrEyes | 1 | 923 from 0 | -0.00 (-0.09 to 0.10) | 9 | 923 @ 6.03 (5.9 to 6.1, 9 pulls); 1 @ 88.50 (84.0 to 90.7, 8 pulls); 924 @ 107.61 (103.1 to 109.8, 8 pulls); 921 @ 92.30 (92.3 to 92.3, 1 pulls) | set to silence, 923 @ 6.0, silence @ 91.82, 924 @ 110.92 |
| DsrHolySee | 920 | 920 from 0 | not found | 0 | | left: no recording of P1 |
| DsrNidhogg | 1 | 922 from 0 | -0.11 (-0.19 to -0.09) | 9 | 922 @ 3.15 (3.1 to 3.2, 9 pulls) | set to silence, 922 @ 3.15 |
| DsrSanctity1 | 921 | 921 from 0 | 179.28 (122.12 to 652.97) | 10 |  | left: the track starts at the reset, so the position varies by pull |
| DsrSanctity2 | 921 | 921 from 0 | 207.20 (150.00 to 680.87) | 10 |  | left: the track starts at the reset, so the position varies by pull |
| DsrStrength1 | 921 | 921 from 0 | 107.86 (51.16 to 581.16) | 10 |  | left: the track starts at the reset, so the position varies by pull |
| DsrStrength2 | 921 | 921 from 0 | 116.51 (74.86 to 411.27) | 10 |  | left: the track starts at the reset, so the position varies by pull |
| DsrWrathOfTheHeavens | 1 | 925 from 0 | 4.98 (4.92 to 5.03) | 8 | 925 @ 3.08 (3.0 to 3.1, 8 pulls) | set to silence, 925 @ 3.08 |
| FruApocalypse | 20105 | 20105 from 115.59 | 115.49 (115.15 to 115.84) | 49 | 20134 @ 45.38 (40.3 to 50.5, 2 pulls) | already right |
| FruCrystallizeTime | 20137 | 20137 from 0 | 80.79 (80.57 to 81.05) | 35 | 20134 @ 71.05 (55.9 to 76.8, 9 pulls) | set to 80.77 |
| FruDarklit | 20137 | 20137 from 23.22 | 23.19 (23.09 to 23.39) | 37 | 20134 @ 27.14 (27.1 to 27.1, 1 pulls) | already right |
| FruDiamondDust | 20135 | 20135 from 22.94 | 22.91 (22.81 to 23.13) | 86 | 20134 @ 45.97 (37.6 to 60.7, 10 pulls) | already right |
| FruFallOfFaith | 20134 | 20134 from 0 | 145.13 (108.12 to 6729.61) | 64 |  | left: the track starts at the reset, so the position varies by pull |
| FruFulgentBlade | 20099 | 20099 from 15.52 | 219.20 (15.47 to 219.49) | 23 |  | already right (the phase does it twice; ours is the first) |
| FruLightRampant | 20135 | 20135 from 124.82 | 124.82 (124.58 to 125.06) | 71 | 20134 @ 30.21 (30.2 to 30.2, 1 pulls) | already right |
| FruMirrorMirror | 20135 | 20135 from 89.05 | 89.04 (88.86 to 89.31) | 74 |  | already right |
| FruPandoraSequence | 20099 | 20099 from 15.52 | 15.46 (15.39 to 15.56) | 19 | 20134 @ 213.65 (187.3 to 255.6, 3 pulls) | already right |
| FruPandorasBox | 20099 | 20099 from 110.87 | not found | 0 | | left: nothing to line up; its start follows from the other P5 scenarios |
| FruParadiseRegained | 20099 | 20099 from 52.84 | 52.84 (52.73 to 52.94) | 20 |  | already right |
| FruPolarizingStrikes | 20099 | 20099 from 82.17 | 194.11 (82.04 to 194.35) | 20 |  | already right (the phase does it twice; ours is the first) |
| FruUltimateRelativity | 20105 | 20105 from 32.85 | 32.84 (32.79 to 32.92) | 59 | 20134 @ 45.68 (40.6 to 58.0, 4 pulls) | already right |
| TeaAlexanderPrime | 724 | 725 from 0 | 9.30 (9.24 to 9.36) | 3 | 725 @ 0.79 (0.7 to 0.9, 3 pulls) | already right (725 comes 0.8 s into the scenario; ours starts it at once) |
| TeaBjCc | 706 | 706 from 141.06 723 @ 2.02 | 244.59 (130.38 to 295.59) | 4 | 723 @ 2.02 (2.0 to 2.1, 4 pulls); 706 @ 101.70 (94.2 to 109.2, 2 pulls) | already right (the switch; the position before it varies by pull) |
| TeaLimitCut | 706 | 706 from 111.8 723 @ 31.27 | 118.64 (101.10 to 266.33) | 8 | 723 @ 31.26 (31.2 to 31.3, 2 pulls) | already right (the switch; the position before it varies by pull) |
| TeaLivingLiquid | 706 | 706 from 0 | 54.96 (38.27 to 203.54) | 8 |  | left: the track starts at the reset, so the position varies by pull |
| TeaPerfectAlexander | 726 | 726 from 49.94 | 49.95 (49.95 to 49.95) | 2 |  | already right |
| TeaTemporalStasis | 723 | 723 from 193.87 724 @ 15.58 725 @ 25.62 | 180.61 (180.58 to 180.88) | 3 | 724 @ 15.57 (15.6 to 15.6, 3 pulls) | left: varies with the P2 kill; ours is the slowest kill on purpose, longer than any here |
| TopBlueScreen | 950 | 950 from 0 | 176.69 (168.36 to 179.18) | 7 | 1 @ 56.92 (56.9 to 57.0, 6 pulls); 962 @ 55.54 (55.5 to 55.5, 1 pulls) | set to 176.7, silence @ 56.93 |
| TopDelta | 964 | 964 from 0 | 17.74 (17.71 to 17.93) | 4 | 962 @ 53.61 (46.2 to 61.0, 2 pulls) | set to 17.74 |
| TopHelloWorld | 950 | 950 from 0 | 19.29 (19.19 to 19.35) | 14 | 962 @ 105.70 (81.4 to 113.1, 4 pulls) | set to 19.29 |
| TopLimitlessSynergy | 963 | 963 from 0 | 71.08 (70.93 to 71.21) | 22 |  | set to 71.06 |
| TopOmega | 964 | 964 from 0 | 190.61 (190.61 to 190.61) | 1 |  | set to 190.6 (one pull) |
| TopOversampledWaveCannon | 950 | 950 from 0 | 141.23 (141.08 to 141.41) | 5 |  | set to 141.25 |
| TopPantokrator | 962 | 962 from 0 | 198.36 (76.64 to 1058.69) | 49 |  | left: the track starts at the reset, so the position varies by pull |
| TopPartySynergy | 963 | 963 from 0 | 26.09 (25.95 to 26.20) | 49 | 962 @ 28.84 (28.8 to 28.8, 1 pulls) | set to 26.08 |
| TopProgramLoop | 962 | 962 from 0 | 138.57 (16.83 to 998.93) | 49 |  | left: the track starts at the reset, so the position varies by pull |
| TopSigma | 964 | 964 from 0 | 98.35 (98.35 to 98.35) | 1 |  | set to 98.35 (one pull) |
| TopTransition | 963 | 950 from 0 | 147.32 (139.56 to 149.65) | 18 | 950 @ 10.73 (10.6 to 10.8, 18 pulls) | set to 963 from 147.3, 950 @ 10.73 |
| TopWaveCannon2 | 951 | 951 from 0 | 106.16 (106.16 to 106.16) | 1 |  | set to 106.16 (one pull) |
| UwuAnnihilation | 547 | 547 from 0 | 146.38 (146.20 to 146.66) | 10 |  | set to 146.38 |
| UwuFriction | 544 | 544 from 0 | 70.94 (22.25 to 398.34) | 26 |  | left: the track starts at the reset, so the position varies by pull |
| UwuIfritDash | 544 | 544 from 0 | 211.81 (156.00 to 537.55) | 26 |  | left: the track starts at the reset, so the position varies by pull |
| UwuInfernalNails | 544 | 545 from 0 | 225.35 (163.45 to 544.98) | 23 | 545 @ 8.42 (8.4 to 8.5, 23 pulls); 546 @ 112.82 (105.2 to 120.6, 18 pulls); 544 @ 88.62 (88.6 to 88.6, 1 pulls) | set to 544, 545 @ 8.42; how far 544 is varies by pull |
| UwuMidruda | 544 | 544 from 0 | 151.27 (102.36 to 478.33) | 26 |  | left: the track starts at the reset, so the position varies by pull |
| UwuPredation | 547 | 547 from 0 | 67.97 (67.80 to 68.07) | 11 |  | set to 67.97 |
| UwuPrimalRoulette | 547 | 547 from 0 | 251.42 (251.16 to 251.69) | 2 |  | set to 251.4 |
| UwuSuppression | 547 | 547 from 0 | 204.40 (204.20 to 214.41) | 9 | 544 @ 35.59 (35.6 to 35.6, 2 pulls) | set to 204.4 |
| UwuUltima | 547 | 547 from 0 | 67.98 (67.82 to 68.05) | 10 | 544 @ 188.84 (171.8 to 213.0, 8 pulls) | set to 67.97 |
| UwuWakingGaruda | 544 | 544 from 0 | 168.27 (129.40 to 505.38) | 26 | 545 @ 43.62 (39.9 to 44.3, 9 pulls) | left: the track starts at the reset, so the position varies by pull |
| UwuWakingTitan | 546 | 546 from 0 | 2.94 (2.47 to 3.20) | 27 |  | set to 2.9 |
| UwuWokenTitan | 546 | 546 from 0 | 52.00 (51.45 to 52.44) | 14 |  | set to 52.0 |

**Notes**
- DSR Eyes: the silence and 924 vary against the start of the phase (the kill) but not against the rescue. Lined up on the rescue
  alone, all ten pulls have silence at 91.75 to 91.87 and 924 at 110.87 to 110.98 on the scenario's clock.
- DSR P7: 926 had played 205.1, 208.4 and 211.7 s in the three pulls, depending on the P6 kill. The scenario takes the middle one.
- DMU Orchestra: the 51 s pull is a partial match with an earlier Ultima Repeater stretch; the six full matches agree on 143.2.
- FRU Fulgent Blade and Polarizing Strikes come twice in P5; the first time, retail is 15.48 and 82.1 s in.
- DMU Kefka Says, TOP Transition and Blue Screen, and UWU Suppression follow a kill, so the scenarios take the middle of a narrow
  range. Retail UWU, TOP P1, FRU P1, TEA P1 and DSR P2 openings vary by minutes.
- One evening only, and one or two pulls: TOP Sigma, Omega and Wave Cannon 2, UWU Primal Roulette, TEA Perfect Alexander.

