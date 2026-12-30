# Open issues

Known inaccuracies, unresolved source conflicts and approaches not to retry, as of the
2026-11-11 handover. Encounter-level detail and checklists remain in `docs/encounters/*/ROADMAP.md`,
`docs/research/fru-native-playtest.md`, `docs/research/dsr-progress.md`, `docs/tea/IMPLEMENTATION.md`
and `docs/verification/PLAYTEST-CORRECTIONS-2026-11-11.md`. Add new conflicts here; never resolve
one silently.

## 1. Open source conflicts

| # | Topic | Sources | Current code | What would settle it |
|---|---|---|---|---|
| C2 | **ActorCast byte 3**: omen delay or base cast time | Codex read it as omen delay (tenths). BossMod `ServerIPC.cs` names it `BaseCastTime100ms` | DSR Spiral Thrust `OmenDelay = 5.0f` (byte 50 in 123 casts, cast 5.7 s); DSR P3 Geirskogul `OmenDelay = 3.5f` (byte 35, cast 4.2 s → 0.7 s warning). TEA casts show 0 and no TEA value depends on it | Watch either telegraph in a Duty Recorder replay: does the omen appear ~0.7 s before cast end? |
| C13 | **TOP P2 Optimized Bladedance cone width** | BossMod guesses 90° (`AOEShapeCone(100, 45.Degrees())`). Retail (2026-11-17, pull 44): a tank 31° off the clone-to-centre line missed the party standing in the middle, so the cone is at most ~62° wide | Native Limitless Synergy uses a 60° cone, UNVERIFIED; the bots hold tethers 56° clockwise so either width misses the party | RaidTrace visualisation of a Bladedance, or a retail pull where someone stands 31–45° off its axis |
| C26 | **DMU P1 Graven Image 3, Elemental Megabin: the last Mystery Magic** | Megabin's sheet names Yan Flash without changes, and its cheat sheet image doesn't show the mechanic. Kitten says Elemental parties play it for uptime instead: the stacks share the lane next to Kefka, and a melee or tank whose spot is struck stands on Kefka | Both versions can be picked (owner's decision, 2026-12-25). Two of the four uptime spread patterns are inferred by mirroring, UNVERIFIED | A log or video of an Elemental party in the two patterns Kitten doesn't draw |
| C18 | **Aloalo Statice Present Box: missile spots in the two "hard" patterns** (lit east with south-west, or south-east with west) | BossMod (`C033Statice/Fireworks.cs`): missile spots 150° apart on the rim (30° and −120°, mirrored −30° and 120°), only 36.7 y apart at 19 y. Retail 2026-11-27 (6 pulls with those patterns): the pulls whose missile players stood about 180° apart broke the chains, while one at 37 y and one at 32 y failed | `StaticePresentBoxState.Patterns`: 50° and −130° (mirrored −50° and 130°), 38 y apart, still outside every ring and burst; the other six patterns use BossMod's spots, which retail matches | The exact Burning Chains break distance (retail breaks came at 36–39 y; `ChainsBreakAt` = 37 y is UNVERIFIED) |
| C21 | **DMU P3 Limit Cut: where Exdeath stands for Thunder III and the Decisive Battle** | Retail 2026-11-29 (clear, and an earlier wipe at Limit Cut): the party stays on its Ultima Blaster charge spots through Thunder III and Exdeath ends up with the tank on an east charge spot (~11 y east) in both pulls (a third pull on 2026-12-02 shows the same: Exdeath about 11.5 y east), whichever crystal layout; both bosses are ~9–11 y east for the Decisive Battle. **Not always east (2026-12-22):** the first Thunder III after Limit Cut landed west, north-east and north-west in three pulls, probably on the holding tank's own charge spot (not matched to numbers yet). Cast timings already match | Owner's decision, 2026-12-30: Exdeath stays at the edge for all four Thunder IIIs, everyone else waits across the middle from him. The clear of 2026-12-27 moved him about 4.6 y between the second and the third (from 11.2 y to 8.9 y out) and not after that. Kitten's page names the tanks' order but no place; Yan Flash's text names neither | Yan Flash's text for the Limit Cut Thunder III positions, or more retail pulls showing which tank/charge number carries Exdeath east |
| C22 | **FRU Crystallize Time: the second Maelstrom pair against a red Ice running north** | Action sheet / BossMod: a 12 y circle on each hourglass, cast 1.2 s from about 27.05 s. Retail 2026-12-02 to 12-08 (43 CTs reaching it): about 25 red Ices with nobody north and no gap closer waited at their east/west waymark until the dragon cleansed them (26.0–26.3 s), then sprinted north along their own side past their hourglass to the north edge (about ∓6, −17 by 28.5 s). Nearly all survived, several logged 8–11 y from a Maelstrom hourglass at its snapshot; two were hit (8.4 y and 9.6 y), both having cut inward. No pull, including the Japanese PF ones (probably Mana), had one sprint north before the cleanse, unlike the Mana bots | Kept the 12 y circle. Both strategies: the red Ice waits on the dragons' circle 2.5 y north of her waymark, pre-casts Sprint at 24.5 s, and once cleansed sprints to (∓7.75, −17.85) as her Dark Blizzard pops (25.9 s; earlier, the donut reaches the Fragment), clearing the circle about 0.3 s before the snapshot | A RaidTrace or Duty Recorder replay of a dash-less red Ice running north (server positions at the snapshot), or the owner's choice of a smaller radius or later snapshot |
| C23 | **DMU P3 Elements: do the crystal shots clear a wind?** Reopens C14 | Owner's decision of 2026-12-09, following BossMod: any knockback clears it, the crystal shots as well as Vacuum Wave. Retail logs up to 2026-12-22: nobody was seen clearing a wind with the crystal shots; survivors kept theirs until about 1 s after Vacuum Wave. A wind lost early, also by dying, sets off a Cyclone about 1.7 s later, and one that runs out kills its holder (0xBAF7, seen once) | `DmuElementsActions.WindExposure` clears winds on the crystal shots | Owner, 2026-12-23: not sure. The Mana / Yan Flash TLB3 strategy itself ignores the winds and lets Exdeath's knockback clear them, so it doesn't depend on the shots. Kept as is until a pull shows a player knocked back by a crystal shot in the right direction |
| C24 | **DMU P3 Elements, TLB3: sides of the phys ranged and the caster** | Falenas' clear and the 2026-11-27 pull match the scenario. The owner's group has stood the other way round in its clean sets since early December 2026 | `DmuElementsAi.Tlb3Spot`: phys ranged on the side away from the wind, caster towards it | Owner, 2026-12-23: not sure, the group probably learned it the wrong way round. The scenario keeps the strategy's sides |

The 2026-11-19/25 contributor Duty Recorder replays (build 14251429) are the first retail P3–P7
evidence: P3 in 10 pulls, P4 in 9, P5 in 8, P6 in 7, P7 in 2 (one through Morn Afah's Edge). Every
cast anchor checked in P3, P4, the rescue, P5 Wrath, P5 Death, P6 and P7 already matches the
scenarios within about 0.2 s, except the two items resolved below. Hot Wing/Tail: retail Nidhogg bars are 5.2 s and the
helper bars 6.2 s (sheet less 0.3 s), and the scenario's impact time matches.

A second pass (2026-11-28) compared every boss action effect, the statuses the bosses apply and the
cast positions. Hit times match within about 0.2 s in every phase (P7 Trinity, Gigaflare and the
second Akh Morn hit land 0.05–0.15 s later in retail; left as is). Status durations agree once the
EffectResult delay (0.2–0.8 s after the hit) is counted: P3 dive and tower Fire Resistance Down and
vulnerability, the In Line removals at each dive, P4 orb and Mirage Dive debuffs, P5 Thunderstruck
(ends 58.54), Doom (26 s), Trinity (37 s / 60 s). Positions agree: P3 four towers (±8, ±8), P5 knights
and dragons on 23 y, P6 dragons at ±22 and Cauterize from 34 y on ±11 lanes, P7 Gigaflare 14 y and
Exaflare 7 y steps from 8 y. Player positions at each hit put Gnashing Wheel between 6.7 and 8.2 y and the
Lashing Wheel hole between 8.2 and 8.4 y (8 y, as the sheet says), and the 5 y towers. The one mismatch,
P6 Boiling/Freezing turning one second early, is resolved below.

Resolved by the owner on 2026-12-25:

- **C25, DMU P1 Graven Image 3, Elemental Megabin: the third trap knockback goes west/east.** Supports west, DPS
  east, as built. Yan and Kitten say so, and Megabin's cheat sheet image says it for every trap pass. Only the box
  plan Megabin links as an extra resource has north/south.

Resolved 2026-11-28 from the contributor Duty Recorder replays (owner: trust the logs). Times are from
the cast named in each item:

- **C19, DSR P4 rescue Shockwave cadence.** Retail (8 rescue pulls): Haurchefant's Shockwave 25368 lands
  at Pure of Heart cast start + 11.25 s, then every 1.07 s, 27 times, the last at +39.05 s just before
  Pierce (+40.11 s). The scenario cast it from +10.1 s every 1.1 s until +35 s. Now 27 casts from +11.25 s
  every 1.07 s. Not checked in game.
- **C20, DSR P5 Death eye.** Retail (8 pulls), in the eye's bearing slot, from the Death of the Heavens
  cast: `0x00020001` at +10.84 s, `0x00100001` at +34.30 s, `0x00400020` at +35.23 s. The scenario sent
  the first at +24.81 s; the other two already matched (+34.22 s with Dragon's Gaze, +35.16 s). The eye
  now appears at +10.84 s. Not checked in game.
- **DSR P6 element turn.** Retail (3 pulls): Boiling and Freezing land 0.6 s after the second breaths and
  drop, turning into Pyretic/Deep Freeze, 11.0 s after the breaths (scenario 153.17 s). The scenario used
  the guide's 12 s and turned them at 154.17 s. Now 153.17 s. Not checked in game.

Resolved 2026-11-22 from every FRU capture with a Crystallize Time (ACT logs 2026-10-24 to 2026-11-21: 66 CT
starts inside territory 1238, 60 reaching Akh Morn, 51 reaching Morn Afah; 32 dragon tracks from the 11-11 to
11-21 RaidTraces, server-timed). Times are scenario time, where the Usurper's Crystallize Time cast starts at 1.0 s:

- **Crystallize Time timeline.** Debuffs (11.8), hourglasses, Edge of Oblivion, tethers and Speed (15.1–15.2),
  Quicken/Slow (20.8), the three Maelstroms (21.5/27.0/32.0), Dark Water (23.9), Eruption/Blizzard/Aero
  (25.9), Unholy Darkness (28.8), both Tidal Light waves (29.3/35.7), Quietus (42.9), Return (44.8), Spirit
  Taker (45.1), Hallowed Wings (47.5), the stun (51.8–60.8), both Wings knockbacks (53.7/58.3), Akh Morn's
  cast (64.0) and its four hits (69.0 + 1.05 s steps; retail 68.9/69.9/71.0/72.1) already matched the retail
  medians within about 0.15 s. Retail's 9D37/9D6E resolution at 68.0 s targets the bosses themselves and
  deals no damage.
- **Dragons.** RaidTrace `actor_move`: they start moving at 20.1 s (20.06–20.14), from 0.1526 rad off north,
  on a 12.55 y radius, at 0.2275 rad/s, reaching south at 33.2 s. The scenario used 20.2 s and 0.237 rad/s,
  which put the heads about 1 y ahead of retail by the end of the run. Now 20.1 s and 0.2275 rad/s; the
  radius stays 12.6 y. (ACT's own position polls lag by about 0.45 s and would suggest 20.56 s.)
- **Morn Afah.** Retail starts the casts at 72.2 s and the stack hits at 79.0 s; the scenario had 72.9 s and
  79.8 s. Moved to match.

Resolved 2026-11-16:

- **C11, DSR visual cast plus carrier.** Retail sends one effect per cast. Owner, 2026-11-17: fix it.
  Heavensblaze, Pure of Heart (P1 and the P4 rescue), P5 Faith Unmoving and Steep in Rage are now a
  single cast that carries its own effects; Spear of the Fury no longer sends a second effect.
  Who is hit is now decided at bar end, 0.25–0.3 s earlier than the old carrier; damage, deaths and
  the Faith Unmoving knockback still show at the effect. The helper-cast carriers (Empty/Full
  Dimension, P1 Faith Unmoving, Cauterize, Akh Morn, Hot Wing/Tail) are unchanged. Not checked in game.
- **C12, DSR Spear of the Fury timing.** Retail (3 intermission pulls): the cast starts 0.54 s before
  Pure of Heart and hits at Pure of Heart + 9.44 s. Owner, 2026-11-17: fix it. P1 now starts the cast
  at 112.30 instead of at the hit time. The P4 rescue starts it at +19.46 and lands the impact at
  +29.44 (was +27.5). Haurchefant's appearance and the bot tank LB moved with it (+28.55, +28.84),
  keeping P1's 0.89 s lead, and the first Spear follow-up tick at +29.0 was dropped. The rescue's
  times, carried over from P1, were confirmed by the 2026-11-19/25 replays (see C19).

- **C10, FRU Fall of Faith cast length.** Retail: bar 8.70 s, hit 8.94–9.02 s after cast start (472
  casts, 27 logs). The scenario counted its bar down from 9.0 s, so the effect landed at reveal +
  9.3 s. Owner, 2026-11-17: fix it. The bar now counts down from the sheet's cast time less the
  0.3 s effect offset (8.7 s). The tethers, Fetters, charges and impacts run on their own timeline
  and did not move. Not checked in game.

- **C9, `CastSecondsOverride = 0`.** Retail sends no cast for sheet-instant actions and shows the
  effect at the hit, while an overridden bar of 0 still sent the ActionEffect 0.3 s later. Owner,
  2026-11-16: fix it. `EnemyActionHandler` now treats a 0 override as an instant, so every such site
  (DSR, DMU) sends its effect at once. This includes the sites that suppress a real cast bar or
  carry the effects of a separate visual cast (C11); their effect also moved 0.3 s earlier.
  Not checked in game.

- **C4, ACT timestamps.** They are the packet header time, not receive time: in the DMU capture they
  equal RaidTrace `server_time` to the millisecond across about 4,700 records. They are still not the
  server's snapshot time, so positions and headings in `21/22` rows can be stale. `workflow.md` §3.2
  and §3.3 are reworded.

Resolved 2026-11-14 from the 2026-11-13 DMU capture (ACT log and RaidTrace `20261113-150916-duty1094`):

- **C5, Revolting Ruin III cone. Conflicts with Yan's 「90度扇範囲」.** With positions from the trace's
  server-timed `actor_move` and the facing in the hit's own `action` record, a player standing still 58°
  off the axis at 4.2 y was hit, and players standing still 78–79° off it (5–8 y) were missed in three
  pulls. A dancer walking in was hit 36–54° off it. Treating players as points bounds the cone at
  116–156°; with a 0.5 y hitbox, 102–146°. 90° is ruled out either way. RaidTrace's drawing of the
  hit measures about 130°. The code uses BossMod's 120°, inside both bounds. ACT's client-side
  positions lag behind for players who are moving (ACT put the same dancer at 61°), so use the trace
  for edge cases like this.
- **C7, simulator captures.** Owner: ignore every log, trace, replay or recording made at the inn
  or in The Roost; they are FluffySim/AnoMech runs, not retail.

Resolved 2026-11-14:

- **C3, `tools/rtrace.py` row alignment.** For kinds with an `actor`/`caster` key the key column is
  in arrival order and the other columns are stably sorted by key. The decoder now realigns them;
  its output equals the ACT-validated scratch remap on every record of the 2026-11-13 DMU trace. The
  DMU and FRU RaidTrace analyses already used that remap, so no conclusion changes.

Resolved by the owner on 2026-11-14 from RaidTrace's visualisation of a retail hit:

- **C1, Wings Dark and Light.** The drawn cleave measures 225° (edges 9.3° and 35.8° above the
  horizontal through Pandora, ±1°), as Tuufless says. Shape as the owner describes it: the full half
  on the wing's side plus 45° past the main-threat side. `WingsCleaveLight/Dark` now use a 112.5°
  half-angle rotated ±67.5° off the facing. The axis is not re-checked against traces; in the
  2026-11-10/13 traces the cleave's caster is not where Pandora stands, so its facing cannot be
  read off directly.

Resolved from the 2026-11-11 DMU RaidTrace (2026-11-12, scratch analysis in the evidence snapshot's
`analysis/`, decoded with the C3 remap):

- **C6, DMU knockback distances.** The hit packets name Knockback rows 72 and 240, so the sheet's 13 y
  and 14 y are what the server applies. Standing trap targets travel 13.9–14.05 y. Pulse Wave targets
  show 10–14 y only because they were still walking when it hit. The push starts about 0.8 s after
  the hit packet and ends about 1.5 s after it. The Pulse Wave caster stands at (100, 56).
- **GI3 Tele-portent teleports.** A paddle warps its rider with ActorControl 241 to exactly 6 y from
  the paddle's centre in its direction (31 warps: 5.97–6.03 y), wherever the rider entered. Each warp
  applies Bind (2518) for about 1 s. A landing inside another paddle chains to it as the Bind ends,
  every 0.98–1.04 s. A confused rider whose chain ends stands still about 2.6 s after the last warp
  (2.45–3.00 s, the 4 rides that ended mid-confusion). The warp comes at least 0.3 s after the rider
  is first seen inside; position updates are too sparse to pin the exact delay. `DmuGravenImage3Scenario`
  now uses 6 y, a 1.6 s hold after the Bind and a 0.3 s entry delay (the last still UNVERIFIED).

Resolved from the 2026-11-11/12/13 FRU captures (2026-11-13, `docs/research/fru-retail-audit-2026-11-13.md`):

- **FRU phase music.** Codex chose 800/230/802/801 by track name. Retail's director sends the FRU
  arrangements 20134/20135/20105/20137 (plus 20136 for the intermission and 1 for silence before P4/P5).
- **Where phase music starts.** From retail recordings, every native scenario against its track: `docs/research/native-music-timing.md`
  (2026-12-25). Still open:
  - The track starts at the reset, so retail has no fixed second: DSR Strength and Sanctity, TOP Program Loop and Pantokrator, UWU
    Garuda, FRU Fall of Faith, TEA Living Liquid, and the first track of UWU Infernal Nails and TEA Limit Cut and BJ/CC. Ours
    start from the top, except TEA's.
  - No recording: DSR P1. Nothing to line up: FRU Pandora's Box.
  - TEA Temporal Stasis starts 193.87 s in, the slowest kill; the five recorded pulls had 151 to 181 s.
  - Follow a kill, set to the middle of the recordings: DMU Kefka Says, TOP Transition and Blue Screen, DSR P7's opening.
  - From one pull each: TOP Sigma, Omega and Wave Cannon 2. Music was checked against packets, not by ear.
- **FRU P3 weather and stage.** Time-stop (weather 106, stage slot 40 `0x00200010`) lasts only from the
  Ultimate Relativity cast to 61.25 s after it; Apocalypse runs in weather 105 with the normal stage.
- **Darklit water head marker.** A Codex test asserted none; retail shows head marker 62 on both water
  targets just before the Darklit cast.
- **C8, upstream FRU zone-in snapshot.** Every retail snapshot has all 54 slots hidden; the platform
  (slot 23) appears with P2. Owner, 2026-11-14: trust our evidence over upstream. The upstream zone now
  starts all hidden and its P2 phase shows the platform, as the custom zone does.

Resolved by the owner at handover: FRU Ultimate Relativity has nothing at true south. Everything is
relative to the hourglasses and their tethers, so the guide macro's "South" for Bind 3 is wrong and
the tether-relative code is correct. DSR P7 environment 45 vs 47 was already fixed (`5912cef5`).
DSR Lash/Gnash uses BossMod's 8 y, not AsuMech's 6 y; retail hits confirm 8 y (2026-11-28 replays).

Resolved by the owner on 2026-12-09:

- **C14, DMU P3: what clears a wind.** The knockback clears it: the crystal shots and Vacuum Wave, as
  BossMod models it. The tank LB3 cheese cleanses winds the same way, by taking the knockback. The
  code already follows this (`DmuElementsActions.WindExposure` only on the crystal shots).
- **C16, UWU Crimson Cyclone #2.** The real (blue) Ifrit dashes first, and the order follows the order
  the nails were destroyed in, as in the three retail pulls. `UwuCrimsonCyclone2Scenario` already does this.
- **C17, UWU Titan arena shrink.** The 16 y and then 12 y lethal rings are right as they are.

Settled by recordings on 2026-12-23:

- **C15, UWU Mistral Song shape.** A cone, as Tuufless says: it hits players 54 degrees off the line to its target and
  16 y beside it, too wide for BossMod's 10 y charge, and misses from 86 degrees out. The sim's 150 degree cone stays.
  See `docs/research/falenas-batch-3.md`.
Still between sources, recorded on 2026-12-30:

- **FRU P5 Paradise Regained, Elemental: who shares the side towers.** The Evansith deck mixes a melee and
  a ranged per tower; Kanabin fixes ranged left and melee right. Kanabin is used (owner's rule for FRU).
  The deck also keeps the DPS beside Pandora and the off tank about 10 yalms out when light comes first; a
  recorded Elemental party stood 4 yalms out with its tank 17 yalms out. The deck is used.
- **FRU P5 Paradise Regained: where the main tank takes the first wing.** Mana (Tuufless) has the main tank
  opposite the first tower; the Elemental sources send them into the left tower for dark and the right one
  for light. Each strategy keeps its own. No source gives departure times, spots before the first tower
  shows, or spots for Pandora's Box; those are ours.

## 2. Known inaccuracies and unverified behaviour

Headless tests prove the practice model, not what the client draws. Almost every native
presentation detail added since October still awaits an in-game check. The highest-value items:

- **FRU**
  - Light Rampant:
    - Tangled topology is unsupported.
    - Chain/Bleed cutoffs and the House cone edge are unverified.
    - Hammer puddle grace: appears +0.83 s, hurts from +2.5 s after the hit (was +1.5 s). In 64 retail
      Light Rampants and 70 Diamond Dusts the earliest bleed that fits a fresh puddle came at +2.63 s (receive times); players
      stood within 5 y unharmed up to +2.0 to +2.5 s. Diamond Dust uses the same +2.5 s
      (was +2.4 s); the owner chose it for the hammer on 2026-12-24. Retail bleeds, the sim kills outright.
    - Bot pace, from the same pulls (median after the cue): leave for the towers +2.2 s, leave the towers for
      the stacks +0.95 s (10th to 90th percentile +0.75 to +1.95 s), arrive at the stacks 1.5 s before they
      resolve. Before 2026-12-23 Hard only delayed the opening spots, the tower run and the final clocks.
      The Mana player beside the fourth puddle cannot wait: the hammer itself hits 1.4 s after the towers, whatever the puddle grace.
    - Missed-tower damage-down is not simulated.
  - Ultimate Relativity: ice donut inner radius is provisional (3); the Return ground trace is unresolved.
    - Laser bait: any aim 60–89° off outward, on the side the hourglass turns away from, misses everyone at 2 y.
      The lower limit is the next hourglass's own baiter, hit by the last shot; the upper one is the next Fire
      runners, hit by the first. Players in the logs stand 2.0 y out (median) at about 77°; the bots use 2 y at 75°.
    - The mid-Fire support saves Return 0.8 y inside their hourglass (it was 0.5), clear of its own laser after the rewind.
  - Apocalypse: the lights are the game's own ten objects (EObj 0x1EB0FF), driven by ActorControl 413 as in retail: five beats,
    22.1 to 30.1 s. Their positions, headings, times, beat pattern and turning-direction masks match 40 recorded sequences,
    all four first axes included. In game they still need the owner's look. ACT's source position for the explosions (40297)
    lags a wave or two in about half the pulls, because the helpers are reused: don't read the axis from it.
    - Darkest Dance's jump (and Spirit Taker's, and both of Darklit's): the sim used to put the boss on her landing spot
      at the hit and then play the jump from there, so she jumped twice. In retail the server sends only the action; the
      client plays the leap from where she stands, homing in on the target, and her position changes once, as she lands:
      1.07 s after the hit for Darkest Dance (40) and Somber Dance's first (32), 0.71 s for Spirit Taker (89), 7.54 y
      short of where the target then is. She stays put for a target already within that reach, as at Somber Dance's
      second hit. Receive times. How the leap looks in our client is not checked in game.
    - Native Crystallize Time's Spirit Taker leaps the same way; it used to end on the target.
    - Darkest Dance's knockback uses its sheet row (201: 21 y at speed 40), as the hit packets do, and slides everyone
      0.75 s after the hit (39 retail hits on the recording player; receive times). It ignores Arm's Length and
      Surecast because BossMod does; no logged player had either up in 309 hits.
      The groups then stack for the third Water 10.6 y from the boss, the median of 39 retail pulls (was 7.8 y, which
      the later slide leaves no time to reach).
  - Darklit: built from a single partial recording; tether bounds, Somber vulnerability and
    Fragment memory poses are unresolved. Native cones are validated.
  - Elemental (Kanabin PF: Evansith P2–P4, Run Y UR): the owner checked P1 and P2 in game on
    2026-12-02. UR pairs follow Kana B's chart (H1 H2 MT ST / D1 D2 D3 D4, the earlier one west);
    Apocalypse groups follow the A-1-D-4 / B-2-C-3 waymarks.
    P3 and P4 still need an in-game check.
    Checked against one retail Elemental clear (2026-12-04): Diamond Dust, UR and Apocalypse match.
    Mirror, Mirror did not: healers and ranged stood the wrong way round at the mirrors (reported by a player,
    fixed 2026-12-30). Elemental lines up H1 D3 D4 H2 and MT D1 D2 ST, left to right facing the wall, at every
    mirror (Evansith deck; the healers and ranged in all five logged Elemental pulls). Mana's DPS swap sides
    with the other red mirror; Elemental's never do.
    - Lineup, **conflict between sources**: the Evansith Light Rampant deck draws ranged west and
      melee east ("H/R West – T/M East"). The Kanabin PF macro (`H1H2MTST / D1D2D3D4`, reused for
      UR and Darklit) and the recorded party put melee west: D1 D2 D3 D4 west to east. The bots now
      follow the macro in Light Rampant and Darklit. Earlier they followed the deck.
      - Light Rampant: chains link players in standing order, so the lineup decides who is chained
        to whom. With the macro's lineup, the recorded clear matches on every chain link, tower and
        puddle side (puddles on D1 and D3: D4 takes the north tower, the D1 puddle goes west).
      - Darklit: with the macro's lineup, the bots' corners match the recorded pull (healer NW,
        D1 NE, tank SE, D2 SW).
  - Diamond Dust: Thin Ice sliding for the human is inferred.
    - Heavenly Strike knockback, **the owner's impression and retail disagree** (2026-12-24): the bots slid at the
      hit, the player about 0.8 s later, and the bots' timing felt more right. In 66 retail hits on the
      recording player's own character the slide starts about 0.8 s after the hit and never before 0.7 s
      (receive times), so the bots now wait 0.78 s as well. Arm's Length stops it (one retail case).
      Resolved: the owner checked the new timing and Arm's Length/Surecast in game the same day; both look correct.
    - Same comparison elsewhere, not changed: native Death of the Heavens' Faith Unmoving slides bots about 0.24 s
      before the player, going by upstream's delay (no retail sample).
    - Darkest Dance bait, who: PLD > ST in both strategies (Tuufless; for Elemental settled by the owner,
      2026-12-26). The Evansith Apocalypse deck names "T1" on one line and "T2" on two others, never Paladin.
      Retail (46 pulls with a readable baiter, strategies not separated): the PLD baited 39 of the 40 with a PLD/DRK
      pair (the other hit a DPS) and the GNB all 5 with a GNB/DRK pair. In the one PLD/WAR pull the WAR baited.
    - Darkest Dance bait, where: next to the baiter's own second Water stack, an eighth of a turn further against the
      lights. The owner, Tuufless ("nearest position 2") and the Evansith deck ("Bait Closest always") agree, and so do
      all 37 retail pulls with readable positions; the second stack is on the side the group spread on in all of them.
    - Elemental safe spots, checked 2026-12-26: the bots keep T/H's *safe spot* on A/1/D/4, as the Kanabin PF material
      does ("safe spots coloured group", and its linked "P3 reading safe spots [Elemental]" plan: A 1 D 4 = G1).
      The Evansith deck still says otherwise: T/H take the *starting light* on red/purple and turn against the lights,
      which is Mana's method. A change to "locked colors" was made and reverted there on 12/7; the deck doesn't say
      what it was, and its pictures did not load. The two readings differ only for NE/SW clockwise (deck: T/H south,
      bots: north) and N/S counterclockwise (deck: north-east, bots: south-west). Kanabin's worked examples are both
      SE/NW, where they agree.
      Retail, Elemental parties recognised by waymark 1 in the north-west, two pulls: N/S counterclockwise
      (2026-12-16) sent T/H south-west, as the bots do; the clear checked on 2026-12-04 (recorded 2026-12-02) was
      NE/SW counterclockwise, where both readings say west, so it proves nothing here. NE/SW clockwise: no pull yet.
    - Somber Dance bait: Tuufless gives it to the MT, or the ST if the MT is a PLD. The Evansith deck gives it to
      T1 and never to a PLD alone, who would lack Hallowed Ground in P5. In 35 of 36 retail pulls it was the tank
      who had not taken Darkest Dance; the other is that same PLD/WAR pull. So the two dances have opposite rules
      (settled by the owner, 2026-12-25: one invulnerability per tank).
  - Mirror: colours and orb tells are unverified.
  - Crystallize Time (timeline checked against retail on 2026-11-22, see §1):
    - The Wings mitigation model approximates the Mana plan.
    - Wind/Return/Tidal visual onset is unverified.
    - Rewind: ACT's position polls see players settle at their Return spots at about 53.6 s (scenario time),
      which fits the scenario's carry from 52.8 s; ACT cannot time the carry's start more closely.
    - Retail shows the Usurper's two Return II timers ending at 51.8 s (the one applied at 28.8 s) and 56.8 s
      (the one applied at 34.8 s); the scenario has the same end times on the opposite applications.
      Display only.
  - P5: no full threat swaps, mitigation budgets, exaline resistance or DPS race.
  - Crystallize Time, Fulgent Blade and Paradise Regained are native copies (`FruNative/CrystallizeTime`,
    `FulgentBlade`, `ParadiseRegained`) of the upstream scenarios, offering Mana and Elemental only.
    They still read the upstream `FruConstants` and `FruActions`. The upstream copies stay in the
    upstream FRU duty: Crystallize Time with NA only on the upstream P4, Fulgent Blade and Paradise
    Regained on the upstream P5 (which no longer aliases the native P5).
  - Elemental Crystallize Time and P5 (Evansith decks, Kanabin macro) are unverified in game:
    Crystallize Time red debuffs follow H1 H2 MT ST D1 D2 D3 D4, no number markers, 4-4 Akh Morn;
    Paradise towers are fixed (healers first, ranged left, melee right).
  - FRU waymarks follow the strategy (feedback from an Elemental raider, 2026-12-08). Elemental uses the
    Mana ring with the numbers turned: 1 NW, 2 NE, 3 SE, 4 SW (Kanabin cheatsheet, Evansith CT deck and
    the waymarks Falenas' group placed in the 2026-12-02 clear). The FRU zone used to offer only the
    Mana layout, so Elemental CT's "Ice cleanses at 4 (SW)" pointed at Mana's 4 (NW) and a human
    following the markers walked into a bot's puddle. Picking a strategy now selects the zone layout
    named by `IScenarioAi.WaymarkPreset` (its `Group` by default); the dropdown still overrides it.
    Elemental CT bot cleanses already matched the deck and the clear: Eruption at D, Darkness at B,
    Ice at 4, Water at 3, red Ice pops east/west, red Aero pops by 3/4.
  - Elemental Ultimate Relativity places no markers (priority-based); Mana keeps its local markers.
  - Every native scenario marks with the game's own party signs; the drawn soft markers and their
    multiplayer message are gone (owner's call, 2026-12-11, after CT was checked in game: the native
    sign follows the head). Signs reach peers as relayed sign packets. Unlike the soft markers, a sign
    stays on a hidden bot and on a dead member; Double Dragons and Ultimate Relativity still clear all
    signs as soon as anyone dies. Still to check in game for the other six scenarios.
  - CT red Ice with nobody north (checked 2026-12-09 against every CT pull): she waits for the dragon at her
    waymark, then sprints north along her own side to the north edge; nobody ran north before the cleanse.
    The owner's call (2026-12-09) for both strategies: wait about a yalm north of the waymark, pre-cast
    Sprint, run as soon as the dragon cleanses her. Early Mana sprinters cause wipes, so the old Mana
    intercept and the Elemental wall dodge are gone (conflict C22 keeps the hitbox question).
  - Fragment of Fate hitbox 3.5 y (BossMod `R3.500`; RaidTraces 2026-11-13 to 12-08: Dark Eruption, 6 y,
    hit it from 8.99 and 9.30 y and missed from 9.77 and 9.86 y; Akh Morn, 4 y, hit from 6.9 y; Longing of
    the Lost, 12 y, hit from 14.4 and 14.8 y and missed from 16.9 y). The CT sim now adds it to every
    player-placed attack. Dark Blizzard looks smaller (one miss from 14.2 y), but its holders were running,
    so their logged positions trail the snapshot; not used. The 2.5 y wait spot is the limit: farther
    north, the head that catches her casts Longing of the Lost within 15.5 y of the Fragment.
  - Both tanks used their 40% cooldowns (Guardian, Damnation) about 4 s before the first CT Hallowed Wings in
    the same clear, matching the sim's Learn Mode prompt.
  - Elemental CT red pairs, resolved by the owner on 2026-12-08 (Kanabin wins over Evansith wherever they
    differ): the Evansith deck says supports west / DPS east and, for two supports or two DPS, "adjust like
    Apoc" (T1 > T2 > H1 > H2 adjusts east). The Kanabin PF page says CT follows the HTD priority
    `<-W: H1H2MTSTD1D2D3D4 :E->`. They disagree for MT+ST and H1+H2 red pairs; the bots follow Kanabin.
  - Elemental P1 towers, order of the flexible players, unresolved: the Kanabin list and one logged party
    fill D1, D3, D2; another logged Elemental party fills D1, D2, D3.
  - The same raider said a sim uses "D4 D3 D2 D1" in Light Rampant and Darklit where the PF pastebin uses
    D1 D2 D3 D4. FluffySim's Elemental lineups already stand D1 D2 D3 D4 west to east; ask which sim and
    which priority they meant before changing anything.
  - Native particles keep animating during Pause (logical time is frozen).
- **DSR**
  - Strength P2: secondary Bash cone geometry is unknown (visual only); no verified Lightning head-marker ID.
  - Sanctity P1: jump falloff is a practice model.
  - P5 Death meteors: Ancient Quaga starts 21.3 to 25.0 s after the Heavensflame cast in nine retail pulls
    (2026-12-03), about 2.2 s after the last meteor dies; the sim uses the median, 22.9 s. UNVERIFIED: the
    meteors' own deadline (no pull let one through), so the sim allows until just before Quaga.
  - Meteors:
    - Retail hazard cutoff, activation frames and comet capture time are inferred.
    - The fire visual lead (5.5 s) is provisional.
    - Tower pillar height `(3,6,3)` is uncalibrated.
  - P3: dive animation unverified; a tiny stationary flash before the slam remains (see §3).
  - P1: Empty/Full Dimension omen suppression is supported only by AsuMech.
  - P4: Eye environment, Mirage and rescue presentation unverified.
  - P5: human ST Provoke from the physical hotbar is unconfirmed; the 20% minimum mitigation is a practice abstraction.
  - P6: puddle bleed timing is provisional.
  - P7:
    - Retail P7 timing (two pulls, 2026-11-19 replays) matches, including Gigaflare spacing and
      Exaflare cadence; the 18 y Gigaflare falloff and Trinity thresholds are still inherited.
    - Rotation lock and Exaflare presentation need a check.
- **TEA**
  - Hand of Pain 35% threshold is unverified.
  - P2 Nisi contact model (~1 y), Stasis House Arrest threshold (5 y) and P3 Flarethrower width (90°, inherited) are unconfirmed.
  - P3 Flarethrower targets: the scenario takes the closest player each time. In both 2026-12-20 pulls that reach it the
    third flame went to a DPS while an already burnt tank was still slightly closer, so he may skip whoever he has hit.
    Not certain: the flame starts with a turn, and the gap is 0.5–1.3 y. The bots stay safe either way.
  - P3 Inception: Tuufless's guide says Brute Justice and Cruise Chaser take east or west at random. Both recorded pulls
    have Brute Justice west, as the scenario always does. Needs more pulls.
  - P2 Super Jump and Apocalyptic Ray are not in the 2026-12-20 data: that party killed Brute Justice first.
  - P4 jails are not in the 2026-12-20 clear either: it ends during Temporal Prison's cast.
  - Elemental, answered by the owner on 2026-12-24 from memory ("pretty sure"): who takes which Inception crystal and
    where each player stands for the Fate Calibration β spread have no assigned order; players improvise ("YOLO/body
    language"). The bots keep Mana's corners and spots as a default, not as part of the strategy.
  - P4 Optical target distribution (one support / one DPS) is inferred; the 2026-12-20 clear marked H2 and D4, which fits.
  - P4 late jail cadence is uncertain.
  - The fixed barrier budget and level-80 defensive upgrades are practice choices.
  - Prison order is a fixed practice order, **not established as universal Mana**.
  - Deliberate guide-over-capture choices: marker 1 at cardinal north, inner B for the third water.
  - Native warp, jump, omen and impact timing need client observation. Pending playtest items:
    P1 buster facing, Limit Cut outward facing, P3 baits, P4 Motion visibility.
  - Reproducibility: `tools/tea_evidence.py` does not regenerate `docs/tea/evidence-summary.json`;
    part of it came from scratch scripts (recovered, see `tools.md` §3).
  - P3 music (track 725) carries two stereo layers. Entries that start mid-track (Wormhole) play only
    the first layer through FluffySim's own player; which layer retail plays at that point is
    UNVERIFIED.
- **DMU**
  - P1, seen in the logs up to 2026-12-22 but not simulated:
    - A Gravitas puddle wipes the party if someone is still within about 6 y of it roughly 2.7 s after it lands.
    - Vitrophyre sets off any puddle within about 10 y, the other set's included.
    - An empty Wave Cannon tower gives everyone Damage Down instead of killing.
    - Tele-trouncing arrows nobody rides disappear about 18.9 s after they appear.
  - P2 Forsaken (native, Mana/Yan): checked on 2026-11-21 against the 2026-11-20 session (ACT
    `Network_30305_20261120.log`, ten Forsaken pulls; RaidTraces `20261120-120759` and `-144808`).
    Upstream's tower, lockon, End and All Things Ending times, the weather (79 → 89 → 79), the BGM
    (20292), the P2 arena slot and the shapes all match retail within about 0.1 s. Fixed from the logs:
    clones land 4 y short of the player they jump on (they used to stay at the centre); each All Things
    Ending aims at one party member's spot at cast start (random per caster, not the End target and not
    always the human); the hidden shape statuses 0x13DC/0x13DD/0x13DE follow each player's lockon
    (everyone used to get 0x13DC); two auto-attacks moved. With clones landing off-centre, two Yan bot
    spots near the centre were inside the shifted cleave; they moved about 1.5 y deeper. **Check against
    Kitten's figures** that the moved helper spot (−1.0, −3.6) and the second stack soaker (−5.0, −3.6)
    still read as the strat.
    - Kefka's autos target the off-tank (upstream's choice); in retail they hit whoever holds aggro.
    - The lineup and the final-tower self-marks still follow Kitten and the owner as before.
  - P2 Trine (native, Yan Flash = Elemental since 2026-11-19): built 2026-11-21 from three retail Trines
    (pulls at 22:27, 22:42 and 23:56 JST on 2026-11-20). Observed: the seven telegraph positions never
    change (six outer triangles alternating direction plus a centre one), waves of 3/1/3 triangles burst
    15.87/17.88/19.88 s after Trine's cast starts, the centre triangle bursts in wave 3 and points either
    way, Wings of Destruction (either wing, about equally often) resolves at 10.11 s, the closest and farthest
    players take r7 busters at 20.37 s, Ultimate Embrace follows at 22.55 s. Bots follow BossMod Reborn's
    and the owner's rule: party to the first wave-1 triangle clockwise from north, tanks to the first one
    counter-clockwise from north-west, off-tank at the edge. Main tank (owner, 2026-11-25): out from Kefka
    at right angles to a side of the centre triangle, the first such direction counter-clockwise from
    north-west (SW when it points west, W when it points east), at the closest spot within 45° clear of
    the third wave and the busters, never clockwise of north-west; the bot waits beside Kefka until the
    second wave bursts.
    - Old version (旧トライン, Yan's before 2026-11-19), never in the simulator: tanks take
      the northernmost triangle of the first wave, everyone else the southernmost. Kitten's text says the
      same; its picture is a zigzag N, NW, NE, W, E, SW, SE, S by waymark. For the tanks the eastern triangle
      comes before the western one, and for the others the western before the eastern: one party playing
      the old version on 2026-12-23 stood that way in all five Trines. The main tank's spot (9 y out, on the
      side of the centre triangle nearest the tanks') comes from those five Trines only.
    - UNVERIFIED: when the third wave covers that whole side (centre pointing west with S and W in wave
      3), the main tank takes the next direction counter-clockwise; the owner's rule names only the
      first direction, and no retail pull has shown this pattern.
    - UNVERIFIED: the wave distribution (any split is rolled; three pulls showed three different ones),
      Ultimate Embrace's damage split, and the arena
      map-effect states before Trine (slot 0x13 turns off 6.5 s before Trine in retail; not reproduced).
    - Native presentation needs an in-game look: the telegraph EObjs (2015154/2015155) and their beats,
      Kefka's wing animation state (ActorControl 0x3E 0/2/3), burst VFX.
  - P3 Elements (native, Yan Flash TLB3式, owner's choice 2026-11-27): built 2026-11-27 from the three P3 pulls of
    2026-11-26 (ACT `Network_30305_20261126.log`, pulls 7, 13 and 25; RaidTraces `20261126-111546` and `-132632`). Every
    pull wiped at the second elements, so the timeline is retail but no clean execution was seen. Observed, relative to
    Bowels of Agony's cast: Definition of Insanity −24.6 s, Decisive Battle −17.4 s (Hero statuses −14.4 s), elements
    and winds at 5.0 s (Entropy or Dynamic Fluid 19 s and the other 46 s, one tank or healer and one DPS each, winds
    68 s on everyone), crystals at 5.2 s on intercardinals 14 y out, Thunder III circle 17.2 s (hit 24.1 s), first
    bursts 24.07 s, crystal shots 25.1 s, buster 28.3 s (hits 33.3 s and 36.3 s on the player closest to Exdeath),
    Latitudinal Implosion 41.2 s (cones 47.0 s and 49.0 s), second bursts 51.1 s, shots 52.1 s. The Decisive Battle
    split goes by distance to Chaos in the sim (Yan: closeness).
    - Retail 2026-11-28 (`Network_30305_20261127.log` pull 69, RaidTrace `20261127-152346`, the first pull to reach
      Limit Cut) matched every Elements time above within 0.05 s, including the 1.7 s Cyclone delay, and showed fire
      NW / water SE / wind SW and Longitudinal Implosion, so both diagonals and both Implosions are now seen.
    - UNVERIFIED: the knockback distances (10/20/40 y from the status text, 20 y base), the Cyclone's
      delay (1.7 s; retail 1.0 to 3.5 s) and target rule (BossMod: one per cleared wind on the players nearest the
      wind crystal), Exdeath's buster simplified to two plain tankbusters.
    - Bot spots read off Yan's TLB3 figures (fire start, water NW, wind NE): tanks and healers stack 6 y toward the
      wind crystal, D1/D2 18 y out past it, D3/D4 flank the water crystal; Exdeath sits in the empty corner for Thunder
      III, Chaos at the wind crystal. Needs the owner's in-game look against the figures.
    - Exdeath's tank and the Implosion side (2026-12-30): from 41 pulls in the owner's RaidTraces of 2026-12-04 to
      2026-12-29, on the line from the empty corner to the wind crystal: tank at the edge (-18.5 y) from 40.5 s, inside
      Exdeath (-8.2 y) from about 43.6 s, at the stack by 47.5 s, back at -8.2 y by 54 s for both busters, behind Chaos by
      68 s. Exdeath stands at -12.4 y from 41 s until after the second buster, then follows at about 9 y/s. In nearly
      every pull the tanks and healers dodge to the side that is clockwise from behind Chaos, wherever the water crystal
      is. The scenario sent them towards water before, with no source noted; Yan's figures were not checked for the side.
    - Not included: Umbra Smash, Ultima Blaster, Vacuum Wave with tank LB3, the final Cyclones.
  - P3 Limit Cut (copied from upstream): retimed 2026-11-28 to the same pull, which wiped at Limit Cut 37 s. Limit Cut 0
    is 80.45 s into Elements (Umbra Smash and Vacuum Wave both cast at 8.0 s). Clones fire every 2.012 s from 8.895 s,
    charges every 0.223 s from 31.033 s, Chaos teleports to the Umbra impact at 14.53 s and holds until 17.08 s,
    Cyclones 19.86 s, Aetherlinks 21.19/21.24 s, director 0x80000027 at 1.87/8.91/31.03 s, Kefka's trance refresh
    6.78 s, autos up to 32.4 s from the pull. Upstream had these up to 0.27 s off. Later events (Thunder III busters,
    Decisive Battle, 50.7 s Thunder III) are still upstream's: UNVERIFIED.
  - P3 Limit Cut Thunder III mitigation: upstream asks 60% for a hit and an invuln for the second hit on the same
    tank. Owner's criteria (2026-11-28) used instead: a hit passes on Rampart and two short mitigations (40%), the
    second hit on the same tank, through Lightning Resistance Down II, on Rampart and a 40% cooldown (52%). Retail
    (2026-11-26 and pull 69, both under Living Dead) agrees in shape: first hit 295-391k against 325k HP, second hit on
    the same tank 1.0M. Black Hole kept
    upstream's 60% until 2026-12-25; its shared sets now take the same 40% (owner: "healers adjust"). It is the same hit
    in the logs, and there every tank had Rampart, the secondary and the short mitigation up for it. Reprisal on Exdeath
    counts, and nothing requires it. A second hit on the same tank still needs an invuln in Black Hole and 52% in Limit
    Cut; retail's 1.4 to 1.5M would need about 78%. The threshold itself is UNVERIFIED, since party shields and healer
    mitigation aren't simulated. What Kitten asks for at each tank hit, and the measurements:
    `docs/research/dmu-tank-mitigation.md`.
- **UCoB, native scenarios** (2026-12-04; evidence: two parties' Duty Recorder replays, traces and ACT logs, 2026-12-03;
  32 pulls, one of which reached Tenstrike Trio; rechecked 2026-12-09 against a further 25-pull ACT log from 2026-12-08,
  best Blackfire Trio, which agreed with everything below; rechecked 2026-12-20 against a third party's ACT logs and
  traces from 2026-12-15 to 12-17, 30 ACT pulls plus 6 traced, 12 of them reaching Tenstrike Trio and 11 Grand Octet;
  rechecked 2026-12-23 against the same party's trace and Duty Recorder replay from 2026-12-22, 10 pulls, three
  reaching P4 and one P5, which agreed with everything below except Twintania's Octet slot. That batch's ACT log is
  a longer copy of the 2026-12-03 one, not a log of 2026-12-22. Rechecked the same day against a fourth party's trace and
  replay from 2026-12-20, 7 pulls with the first recorded clear: `docs/research/falenas-batch-3.md`; and 2026-12-30
  against the third party's 22 pulls from 2026-12-24 and 12-29, one a clear: `docs/research/lime-batch-6.md`.)
  Nothing has been checked in game yet.
  Measured, and followed by the sim:
  - P1: Liquid Hell baits from 18 y. Source conflict: Tuufless says 15 y, but players at rest at 16 to 17.5 y were
    never picked while someone else was past 18 y. The one set nobody can bait never picked a tank (23 of 23).
    Twisters go off from 0.67 s after they are placed. The push off the second Neurolink came before the second Hatch
    in 4 pulls, before the second Twister in 16 and after it in 7; the sim rolls the three evenly.
  - Nael: Dooms, Lightnings and Wings of Salvation each go once round the party, and the four Fireballs to four
    different players. The Iceball order is rolled once and repeated, and retail skips dead players in it (not
    simulated: a death ends the run). All eight two-part lines have been recorded.
    Divebomb dragons dive clockwise from north, two, one, two (10 of 10), from any five of the eight slots.
  - Heavensfall: the first cone set is random, and the second always fills the gaps between the first (123 of 123
    traced pulls, 85 of 85 in seven ACT logs, 15 of 15 in replays). Until 2026-12-30 this said that the second repeated the
    first in 11 of 20 and the sim rolled both: that count read headings from ACT type 20 lines, which are stale. Lines
    263 and 264 carry the right ones.
    The tanks stood in the north-west and north-east Neurolinks and everyone else in the south one.
    Source conflict (2026-12-06): the owner remembers Heavensfall killing anyone outside a Neurolink.
    In the recordings one player stood 2 to 5 y outside every Neurolink in 13 pulls and took about 5,000
    damage each time, so the sim keeps it survivable. Tuufless does not mention the Neurolinks here.
  - Quickmarch: Nael is clockwise from Bahamut (13 of 13); the Megaflare spreads are both healers and two DPS;
    the stack icons go on three DPS and the Earth Shakers on both healers and the fourth DPS.
    Tempest Wing tethers can start on tanks.
  - Blackfire: the boss triangle had one shape in all ten pulls, only turned; the stack icons go on one tank, one
    healer and two DPS. A mirror or a layout with another boss at
    the point was never recorded.
  - Fellruin (16 pulls): the three bosses take the three Neurolinks in any order; Twintania was south in only 4.
    Nael vanishes 19.7 s and Twintania 24.5 s after the trio cast. Tempest Wing tethers can land on tanks.
  - Tenstrike (8 ACT, 4 traced): Generate twice on the same three players; the first Hatches hit their targets in
    the Neurolinks and the second hit whoever stands in them. Meteor Streams go one a second, four DPS, then
    healers, then tanks. The first Earth Shakers go on four players of any role and the second on the other four
    living ones (all pulls; with three of them dead only the fourth was marked). The cones are 90 degrees wide.
  - Grand Octet (7 ACT, 2 traced): the dragons dive clockwise from a Bahamut on an intercardinal and anticlockwise
    from one on a cardinal, starting next to Bahamut (9 of 9); dragon types are random. Each dive is aimed where
    its bait stands as the cast begins. The four towers are any four of the eight slots 11 y out. The Megaflare
    stack icons go on one tank, one healer and two DPS and the stack lands on one of them. Twintania's dive goes on
    the one player without a dive. Bahamut comes back untargetable at the north edge. The recorded party used
    tank LB3 as the towers appeared in most pulls; without it the stack did about 48,000 to one player.
    The run (12 traced pulls, 2026-12-15 to 12-22): the party leaves the middle for the rim as Nael's dive starts, circles
    20 y out at about 6 y/s from about 1 s after her dive hits, Sprints once near Bahamut (median 26 s after the trio cast) and
    turns into the middle with his marker, about 220 degrees on. Trace times count from the trio's action effect, about 3.9 s after its
    cast begins; the simulator counts from the cast.
    Twintania takes any slot but Bahamut's. Over 26 pulls, clockwise from him: 45 degrees 2, 90 5, 135 1, 180 1, 225 4,
    270 8, 315 5. This closes the 2026-12-20 source conflict: the owner was right that her slot is random. Nael's looks random too.
  - Megaflare puddles (Quickmarch, Heavensfall Trio; 79 hits): 6 y, and the only two players caught, both DPS with about 15,900 HP,
    took 21,680 and 20,157 and died. The sim kills anyone but a tank; whether a tank lives is UNVERIFIED.
  - Tenstrike opening: recorded parties go round the middle on their own side. In one pull a player stood in the middle, took
    all three Hatches as the orbs began to move, and the party wiped.
  - Heavensfall Trio: any eight of the sixteen tower slots (about 59 recorded sets; neither parity nor opposite pairs
    differ from chance). Towers appear 14.34 to 14.39 s after the trio cast starts (sim 14.38 s).
  - Meteor Stream is cast by four Nael Geminus helpers, and Earth Shaker by four Bahamut ones turned 0.1 s ahead.
  - Music, from the director's BGM commands in five traces (2026-12-15 to 12-22; 44 P2s, 42 P3s, 12 P4s, 2 P5s): 173 from the reset
    through P1, 199 from 3.1 s before Heavensfall, 238 from 4.1 s before Seventh Umbral Era to the end of P4, 517 as P4 ends, and
    499 35.1 s later, 7.5 s before the first Morn Afah. From 199 to Nael's divebombs and from 238 to the end of P4 the fight is on
    a fixed clock, so each scenario starts its track where retail has reached: 238 is 354 s in at P4. Nael's death is not on that
    clock; Seventh Umbral Era takes the median (199 ran 121 to 192 s). P1's position depends on when the party pulls.
  - P4 Adds (one ACT pull through the second rotation's last Twister, five shorter ones, two traced, four replays
    with quotes): times count from Bahamut's Favor reaching both bosses; they spawn at (-5.5, -11) and (5.5, -11)
    and are targetable 1.43 s later. Rotation one: Plummet and the first of five Claws at 9.6, five Liquid Hells
    from 12.9, Hatches on three DPS at 18.6, Twisters cast at 23.9 and 41.0, Nael's line 2.7 s after the first
    Twister hits with its attacks 5.1, 8.2 and 11.3 s after the quote, Megaflare at 49.0 and both tank busters at
    58.15. Rotation two (medians of up to twelve pulls): Plummet and Claws at 66.3,
    Liquid Hells from 75.6, Hatches at 81.4, Twisters cast at 86.7 and 103.7, the quote at 91.4 with its attacks at 96.5, 99.5 and
    102.7, Death Sentence at 114.04 and Ravensbeak at 114.78 (two pulls; in rotation one they start together). Nael's P4 lines are
    NpcYell 6504 to 6507; the second always opens with the other of Dynamo and Chariot (4 of 4). Raven Dive and
    Thermionic Beam targets and the unmarked DPS look random. The one pull that finished P4 matched both rotations
    within 0.15 s; Twintania died 104.9 s and Nael 109.3 s after Favor, during the second loop. P4 has weather 31
    from about 9 s before Favor, with the arena object's beat 4/8, and Nael speaks BattleTalk 18100 3.6 s before
    Favor and 18101 a second after she falls.
  - P5 Golden Bahamut (three pulls, one through to the enrage; times from the first Morn Afah cast): Bahamut takes Lohs
    Daih (status 1437, param 73) 7.8 s before it and is targetable 0.1 s before; action 9991, 14.2 s before it, plays the
    model's "hide" animation, and the server brings him back with its "show" one (ActionTimeline 4562) 10.9 to 11.0 s
    after 9991 (two clears); Akh Morn 8.2 (3 hits), Exaflare
    20.4, Akh Morn 39.6 (4 hits), Morn Afah 55.0, Exaflare 69.2, Morn Afah 88.5, Akh Morn 102.6 (5 hits), Exaflare
    119.1, Morn Afah 138.2, Akh Morn 152.4 (6 hits), Exaflare 169.7, Morn Afah 189.0 and the
    enrage, Morn Afah 9965 on the main tank, at 197.1 with a 9.7 s bar, all within 0.2 s of BossMod's chain. The second and third Akh
    Morn were taken by one tank alone under invulnerability; tank autos move to the off tank about 4 s after the
    second and back about 4 s after the third. Morn Afah targets look random (once a tank). Exaflares hit 3.97 s
    after the telegraph, then 1.6 s later, then every 1.47 s, in lanes 4, 12 and 20 y either side of the centre
    line starting 20 y back, in pairs about 3 s apart; recorded directions E, NW and N. P5 has weather 32 and
    BGM 499, with the P5 arena object's beat 4/8.
  UNVERIFIED:
  - Arena: the 23 y edge; whether the scripted map states (Neurolinks, the Heavensfall pillar, P3 weather) look right.
  - Heavensfall: whether touching the pillar kills. Players stood 3.5 y from its centre unharmed, and nobody
    was recorded closer, so the sim kills inside 3.4 y. Nael: how few players survive a shared Thermionic Beam.
  - Nael's lines use the client's own NpcYell handler (bubble and chat, 4 s); not yet seen in game.
  - Seventh Umbral Era: how close to the centre its hit kills (the sim: 4 y; the recorded party stood at 8 y). Retail
    parties lived on a tank limit break 2 as well; the sim fills three bars, and only a level 3 counts.
  - Pushes on the third Neurolink after another Generate (9 pulls) are not simulated.
  - Grand Octet, tank LB3: only Tuufless's LB3 version is simulated (the owner, 2026-12-20: nobody plays without it).
    Tuufless names no tower takers for it; the bots send DPS first, then healers, then tanks, never the Twintania
    bait, which the owner accepted.
  - Earth Shaker cones: that Meteor Stream's animation hides its caster, and with it the cones the same helper casts later, is inferred
    from which cones went missing (owner, 2026-12-24). Meteor Stream now has its own casters; not yet seen in game.
  - Tenstrike, source conflict (2026-12-20): the 2026-12-10 log was read as giving the 25.35 s Earth Shaker icons
    to three of the four first-set players. Every 2026-12-15 to 12-17 pull gives them to the other four living
    players, as Tuufless says, and the sim follows that. The earlier reading was likely thrown off by that pull's
    deaths. Told the owner.
  - P4 Adds: no recording reached the second rotation's Megaflare. The
    sim takes BossMod's delay for the Megaflare (7.1 s after the busters end), which matches the first rotation. Twintania and Nael fall together at 132 s, after that Megaflare; retail kills them whenever the
    party's damage does, often during the second loop's last Twisters. When one falls first, the other starts Twin Fury (9907) or
    White Fury (9924) almost at once, a 2.7 s bar; the sim leaves this out. The bosses stay
    on fixed spots north of the centre instead of following their tanks, and the tanks swap places after each
    pair of busters, so Plummet always points north. Liquid Hell is baited by whoever stands past 18 y, as in P1.
  - P5 Golden Bahamut: the sim has him fall 4 s into the enrage, about where the one recorded clear did. What the enrage does
    when it lands was never recorded. Teraflare, the Phoenix
    and the countdown battle talks before P5 are left out: the scenario starts as Bahamut turns golden. Morn Afah is
    a stack of eight in the guide; the smallest stack that survives is unknown, and the sim kills unless all eight
    share it. Bots dodge the Exaflares as one group from under the boss; Tuufless shows the path only roughly.
- **UCoB Elemental strategy**: Tuufless, which builds on clees. Bots follow the guide even where the recorded party
  did something else.
- **UWU Ultimate Annihilation** (2026-12-02): retail's main tank provokes Ultima (or the other tank
  shirks) within about 3 s of Annihilation in 6 of 7 pulls (4 provokes, 2 shirks, one neither), and Homing Lasers lands on the other tank.
  The sim kills a main tank who hasn't provoked by the first Weight of the Land; that retail kills them
  is UNVERIFIED. The opening stacks were moved closer to Ultima on the owner's say-so, not from
  retail positions.
- **UWU Woken Titan** (2026-12-06): a player's feedback, confirmed by the owner, has the party gather
  north-west of Titan, reading Titan as north, for the woken Weights of the Land, and the gaoled healer
  wait on waymark 1 (the centre). Tuufless says "stacked on Titan's left"; the 2026-11-28 pull with Titan
  north stacked north-west of him, which fits both. Tuufless's Mario Kart picture puts Titan near the
  north edge for the second Landslides, while that pull has him within 2.6 y of the centre; the sim
  follows the pull, and the bots step out of each Landslide set by reading where Titan faces.
  Its two later pulls jailed the healer at the centre and broke the gaol 6.5 s and 8.7 s after it spawned.
  The sim breaks it 6.0 s after spawning, as the Landslide cast starts, so the freed healer still clears it.
  That is the owner's request, not a retail measurement.
- **UWU Waking Titan gaols** (2026-12-26): the prisoners stand on the waymarks (Titan's side, 1, far side), as Tuufless's index and the
  recorded clears have it; Tuufless's diagrams draw a slanted line to the hole instead. Open: the Japanese macro ranks the prisoners
  D1 > D2 > ST > D3 > D4 > H1 > H2, while the sim hands out attack 1-2-3 in the order ST, H1, H2, D1, D2, D3, D4. See `docs/research/uwu-elemental.md`.
- **DMU P5 Forsaken and Forsaken Null** (2026-12-02, three recorded layouts: the 2026-11-28 and
  2026-11-29 traces and upstream's log):
  - Holes: centre + a number, two numbers, the last number + a cardinal, two cardinals; which ones is
    random. An earlier rule fitted to two pulls was disproved by the 2026-11-28 pull.
  - Forsaken lands on the gap or hole-free cardinal nearest its stack target (12 of 12 recorded landings).
  - Source conflict: Yan stacks in the gaps, NE then 90° clockwise per marker, last into the safe side.
    The recorded parties took other spots. The bots follow Yan. When the third round's hole blocks the
    way north the bots turn back to SW; Yan does not say what to do there.
  - UNVERIFIED: hole radius (6.75 y). Yan crosses where two holes 13.5 y apart meet; the one recorded
    victim was hit between 8.3 y and 5.7 y from the centre; survivors came no closer than 8.16 y.
  - UNVERIFIED: Forsaken Bonds needing six people (a recorded one was shared by seven).
  - Forsaken Null lands 26.0 s after its cast starts for about 9.9 million each (2026-11-28). The sim
    ends at the cast bar instead.
- **TOP (native Elemental, P1–P4)**: built 2026-11-18 from a friend's Elemental lockouts on 2026-11-17
  (ACT log, two RaidTraces, two replays in `~/Stažené/top`); evidence, simplifications and the in-game
  checklist are in `docs/encounters/top/elemental-p1-p3.md`. Owner's first in-game pass 2026-11-18:
  Party Synergy, Limitless Synergy and Hello World looked right; bot movement fixes followed. Pantokrator
  showed telegraphs only on the first run (helper lists were never cleared between runs; also fixed in
  Limitless Synergy and the P3 transition) and needs another pass. Zone-in flashes every phase's arena for a
  second or two, as FRU does.
  - Program Loop: a bot only intercepts a Blaster tether when its number is due; the human always can.
    Bots take a wrongly held tether back in time or not at all; not yet checked in game.
  - Hello World: a Nisi passes only to a player without one, bots accept it only in their strat's
    receiving window, and touching is 1.2y. One retail sample per loop shape; tether break distance 10y
    is upstream's P5 value.
  - Oversampled Wave Cannon: five retail samples since the 2026-11-20 log; spots follow its four pulls.
    Automarker added 2026-12-23. Line-up conflict: Falenas' 2026-12-02 party had its signs ordered by a
    different job priority (WHM SGE RPR DRK DRG DRK MCH SCH) than the guide's H1 H2 MT ST D1 D2 D3 D4. The
    sign-to-spot mapping is the same in both; the scenario keeps the guide's order.
  - P4 Blue Screen (2026-11-21, three retail pulls from 2026-11-20): ends with Blue Screen's cast, the DPS
    check is not simulated. UNVERIFIED: the delayed Wave Cannon lines are lethal; the line-stack marker is
    retail's helper action 22393 and its look in the sim is unchecked; MapEffect slot 20's look; P3's BGM
    continuing.
  - UNVERIFIED: Flame Thrower and Ballistic Impact damage, the Sagittarius Arrow aiming at the closest
    player at cast start, Bladedance width (C13), and every native presentation detail.
- **TOP P5–P6 Elemental (native), added 2026-12-05** from Falenas' batch 2 (TOP log of
  2026-12-02, RaidTrace `20261202-152624-duty908`). Delta was reached in 4 pulls; Sigma, Omega and P6
  in one pull each. The native scenarios (`Scenarios/TopNative/Delta`, `Sigma`, `Omega`, `WaveCannon2`)
  started as copies of the upstream ones, with the boss timelines unchanged and one "Elemental – Tuufless"
  strat each. They still read the upstream `TopConstants`, `TopActions` and `HelloWorld` helpers and
  reuse the upstream multiplayer replay messages, without editing them.
  - Boss timing: Delta, Sigma, Omega and P6 events land within 0.1–0.25 s of the recorded pull. One
    exception: P6's Wild Charge stack hits 25.0 s after the second Cosmo Arrow cast in retail, about
    0.5 s before the sim's. Not changed: one sample.
  - Delta (re-audited 2026-12-06 against every guide diagram): blue tethers split inner to the middle,
    outer to the beetle-side arms; green inner to the side arms, outer to the final-side arms. For
    Hello, World, Near stands on the cardinal three rings out, Distant on the edge, and the spare blue
    three notches towards the beetle. The greens resolve by which of them is on the safe side. The
    recorded pull matches.
  - Sigma (re-audited 2026-12-06): the lineup is by stroke count (circle, cross, triangle, square)
    away from Omega-M. Players then take the tower named after the waymark they stood beside. In
    Remote Glitch they stand at the tower's outer edge, each on the side away from their partner. The
    recorded pull matches every tower and side.
    The three players by Omega-F follow H1 MT ST D1 D2 D3 D4 H2, skip the Hello, World holders,
    and take at most one player without a Dynamis stack. Tanks with a stack bait the arms first. The
    strat ignores the settings window's pinned hand baits and jump order.
  - Omega (re-audited 2026-12-06): the first Near World holder steps north, away from Distant. After
    the second set's tethers resolve, the tether holders step in and Distant moves towards the centre
    (guide step 8). In the first Hello, World the Distant World player stands one ring in, just south of
    the centre. The guide and the recorded pull agree on this; upstream puts them north.
  - Markers in Sigma and Omega follow the guide's automarker pictures (attack for arm baits or monitor
    and tether takers, ignore for the far edges, bind for the Near World jumps).
  - P6 Cosmo Arrow and Wave Cannon: pairs MT+D3 NW, H2+D4 NE, H1+D1 SW, ST+D2 SE; D3, H2, H1 and ST step
    clockwise onto the cardinals for the beams; the stack is east with tanks in front. The recorded
    party matched this exactly. The dodge timing is upstream's, mirrored.
  - Simplification: Delta only puts the eye north or south; retail also puts it east or west.
  - Not built yet: P6 Cosmo Memory, the first Cosmo Arrow and Cosmo Dive, Unlimited Wave Cannon, Cosmo
    Meteor and Magic Number. The one P6 pull wiped soon after the second Unlimited Wave Cannon.
- **Zone-in arena flicker (FRU, native TOP), open since 2026-11-18.** Every phase's arena shows and flashes
  for a second or two after zone-in. The cause is not confirmed.
  - Measured on TOP (two stays, Dalamud log of 2026-11-18): layout ready at +0.7 s, run start at +2.7 s, and
    11 arena layers still fully active at +3.7 to +4.3 s (layer `0x2304` 97/97). They settle by +5.5 to +6.0 s
    (19/97). The dumps are too sparse to show what triggers the change.
  - Ruled out: the `CanApplyMapEffects` territory gate (FRU has it and flickers; TOP's snapshot already waits for
    `IsTerritoryReady`) and FRU's layer holds (native TOP has none and flickers).
  - Retail (both TOP replays of 2026-11-17) sends one zone-in snapshot, header 5, 1.7 s into the recording, and
    its first reset, header 1, only after a wipe. On a cold start the simulator sent two more snapshots, from run
    preparation and run start, inside the flicker window. Local first runs now skip both when the client already
    rests in the same states.
    Host and peer runs keep it, because a peer's zone can finish loading after the zone-in snapshot.
  - Owner's in-game pass with that change (2026-11-18): FRU P1 under 0.5 s; FRU P2 several arenas for over 1 s;
    FRU P3 to P5 several arenas under 0.5 s, then a P1-like arena for about 1 s, then the right one; TOP P1
    unchanged at 1 to 2 s. The trace shows a single snapshot on every first run, so the resends were not the main cause.
  - FRU: the phase's layer holds were registered at zone-in, but only the world tick applied them, and the world does
    not tick during the roughly 2 s of run preparation. P1 hid this because its layers are the zone's default. Holds are
    now applied during preparation. UNVERIFIED in game.
    Owner's in-game pass: every FRU phase now clears in under 0.1 s, which the owner accepts.
  - TOP: the zone has no holds. In the traced stays nine layers drop at snapshot +4.6 s (`0x2304` 97 to 19) and two at
    +3.6 s, at different frame counts, so the change follows a timer. No scenario event is due then (Program Loop's
    first cast is at 10.4 s). The trigger is unknown. The temporary layer trace, removed before 3.4.5.0, could not see the first 2 s after the
    snapshot, because it ran from the world tick.
  - TOP now hides the 128 instances that are off once P1 has settled, from the first layout frame until 6 s after the
    layout is ready, then hands them back to the client. The list comes from one settled P1 arena snapshot.
    Owner's in-game pass (2026-11-18): the TOP P1 flash is much shorter but not gone, and not down to FRU's 0.1 s. The
    owner accepts this for now. UNVERIFIED: whether P2 and P3 entries settle to the same set.
- **Another Aloalo Island, back to plain game8 (2026-12-08).** The replays' contributor said the bots followed
  their static's tweaks. Compared against game8 (573544, 573819, 574133) and changed:
  - Fluke Gale: each bubble starts beside its half's lying crystal in the first-gale quadrant, fetters follow
    game8's per-pattern tiles, and in stacks a bubble lands on the other pair's fetter. Hydrofall now marks the two
    bubble players: the one stack-first retail run did, and game8's diagrams show it. The third crystal layout
    (the first mirrored east–west) has no lying crystal in those quadrants; there the bots keep the older solver.
  - Fluke Typhoon: T and D2 west, H and D1 east; D2 rides the bubble, then the towers go north to south by priority.
  - Symmetric Surge: T with D1 on the golems' left, H with D2 on their right; the DPS swap when both stacks would
    land in one pair.
  - Dartboard: tank blue, healer yellow, DPS red; D1 covers the tank's or healer's colour when they have no dart.
  - Not changed, for the owner to check in game: Trick Reload spreads on the cardinals at 9 y and stacks 4 y north
    (game8: diagonals near the boss, stack on it); the balloon Trapshooting spread puts each role in the corner
    opposite game8's (T NW, D2 NE, H SW, D1 SE), possibly an orientation slip; Spatial Tactics' 2-stack takes an
    outer column (game8's sketch, on another font layout, uses the centre); Pinwheel's east/west chain side follows
    seat order; Angry Seas and Blowing Bubbles were not compared against the code.
- **Cross-cutting**
  - **Client game time stopped during a stay (4.2.0 report, 2026-12-28, offline mode).** The fatal log shows frames
    running at about 100 fps while no scenario event ran for 100 s, idle animations stood at 0.00, and the inn reload
    never finished, so the guard stopped the game after 3 s, as designed. Not specific to JESUS TAKE THE WHEEL: a DSR
    P3 Practice run froze too. All of it follows from `Framework.FrameDeltaTime` being about 0. **What stops it is
    unknown.** In the client only four fields can: the freeze count at 0x17D0 (raised around the client's own error
    boxes), `FrameDeltaTimeOverride`, `NextFrameDeltaTimeOverride` and a tiny `FrameDeltaFactor`. None was logged.
    `ClientClock` now logs all four every 30 s of a stay and, after 30 stopped frames, drives the clock through
    `NextFrameDeltaTimeOverride` until the lift. UNVERIFIED in game. The next report's `[ClientClock]` lines name the
    cause.
  - Spectator camera POV and HUD/DelvUI are unverified.
  - Offline party consumers (native HUD names, Dalamud party list, DelvUI) are separate checkpoints and were never all confirmed.
  - Discord Chat Bridge is suspended through Dalamud internals by reflection (fragile).
  - Changing debug sim speed while a latency-delayed action is pending changes its wall-clock delay.
- **Upstream AnoMech 0.5.2.0 merge (2026-12-08).** Decisions taken while merging the tag; each needs the owner's
  confirmation and the UNVERIFIED ones an in-game check.
  - Not adopted: upstream's ZoneControl `gameClosing` guard skip (safety: the guard keeps its shutdown branch),
    upstream's 15 s zone-load auto-leave (our pending-start/preparation gating stays), and upstream's MainWindow
    layout (ours restored). Its features are ported onto ours: run status (Cleared, Cleared with mistakes, Failed,
    Stopped) with an issue tooltip in our right-aligned status slot, "— Failed" in the title, auto-expand only from
    Frozen on, Stop while a local run is live and Leave otherwise, Start reading "Restart" for the loaded scenario.
    UNVERIFIED in game. Upstream's graceful async unload is adopted, using our static
    `ZoneControl.GuardArmed`.
  - BattleTalk now passes speaker entity 0 instead of our `0xE0000000` for lines no actor says, as upstream does.
    UNVERIFIED in game.
  - Upstream scenarios carry only upstream strategies, with our names. Our strategy code that had leaked into them is
    removed: Fulgent Blade and Paradise Regained "Mana – Nukemaru" (back to upstream's NA AIs), the Crystallize Time
    and Paradise Regained strategy/settings edits (practice invulnerability, polarizing-only, cleanse checks, the
    anti-knockback and invulnerability practice buttons), the Diamond Dust Mana/continuation variant (now native
    `FruDiamondDustContinuationAi`), the 225° wings cleave (now native `FruActions.WingsCleaveLight/Dark`; upstream
    keeps its 240°) and the Elemental waymarks on the upstream UWU zone. The native copies are unaffected.
    Upstream Crystallize Time, Fulgent Blade and Paradise Regained keep our `SupportsMultiplayer => true`, like the
    other upstream FRU scenarios. The multiplayer test that bots leave spread room around human seats in Crystallize
    Time is removed: that behaviour was our edit to upstream's AI, and the native Crystallize Time AI does not have
    it.
  - Upstream's Sage Eukrasia gauge entries for Eukrasian Diagnosis/Prognosis reused the keys of our barrier entries in
    the same `JobActions` table and silently replaced them; both now apply the barrier and spend the gauge.
  - Upstream's Mesohigh now removes Thermal Low on impact. Native UWU counts the stacks in `UwuThermalLow.Cleanse`
    after the hit, so it uses `MesohighNative` (no removal); otherwise Garuda never wakes.
  - Upstream hits NPCs anywhere on their hitbox; that query is reported to `AoeQuery.Evaluated` again so the NPC-hit
    timeline tests still see it.
  - Upstream's new strategies are renamed to the naming convention (FRU JP AIs "Mana – Standard", TOP Delta/Sigma
    "NA – Standard" and "Elemental – Tuufless", DSR Nidhogg "NA – Westhogg"/"EU – Easthogg", TEA "NA – 1256" and
    "NA – NAUR", UWU "NA – Zeal (The Balance)" and "NA – NAUR"). Upstream's own NA AIs are renamed "NA – Partner Swap" (Diamond Dust), "NA – Priority (7-1 Akh Morn, MT solo)"
    (Crystallize Time), "NA – Standard" (Fulgent Blade) and "NA – H first (M1-R1 NW, M2-R2 NE, lines T-M-R-H)"
    (Paradise Regained).
  - The new upstream scenarios (DSR P3 Nidhogg, TEA I1 Limit Cut and P3 Wormhole, UWU P3 Titan Gaols and Ultimate
    Annihilation) are registered under the "(upstream)" zones. They overlap native TEA/UWU scenarios.
  - The multiplayer discriminator of upstream's TEA Limit Cut replay state is `teaUpstreamI1LimitCutAiReplayState`,
    because ours already uses `teaI1LimitCutAiReplayState`. Peers on plain upstream builds cannot share that run.
  - Native zones spawn no upstream helper pool (`HelperPool(0, 0)`, or `with { HelperPool = default }` where they
    reuse upstream's replay data): native scenarios spawn their own helpers.
  - Native copies kept where upstream changed shared code natives use: `UwuNativeUtils` (old UwuUtils),
    `HelloWorldNative` and `HelloWorldHolderDeaths` (TOP), `FruNativeHolyPuddles` (instant death; upstream now
    applies a Bleeding DoT that kills 1.5 s later, which may be more retail-like), and UWU native actions renamed
    `*Native` where upstream added the same names with other timings (upstream's are measured; ours are UNVERIFIED
    and could adopt them). UWU native `Aetheroplasm` layout and `SistersArrive` timeline differ from upstream's
    values and were renamed `AnnihilationAetheroplasm` and `GarudaSistersArrive`.
  - Upstream tethers now end on their own when an end dies. Native scenarios that checked `SimTether.IsAnyDead`
    themselves keep `Resolved`/`IsAnyDead`, but now see the tether already inactive.
  - Upstream gated every `JobActions.ApplyEffects` call on the local-actions setting and resolved limit breaks
    there. Kept ours: bots always resolve their actions and limit breaks (`SimParty.UseLimitBreak`), the player's
    limit break resolves in `LimitBreakHandler.OnAction`, and only the player's own presses honour the setting
    (`JobActionHandler`, with upstream's always-resolved Sprint, Arm's Length, Surecast and Provoke).
  - Upstream removed `EventObjectSpawnConfig.ObjectIndex` (every EObj takes a free slot); UWU native arena floors
    that asked for slot 1 now take a free slot. UNVERIFIED in game.
- **Upstream AnoMech 0.5.3.0 merge (2026-12-09).** Merged tag `v0.5.3.0` (`75bbf5ed`) under its original hash, as
  0.5.2.0 was. Decisions taken; each needs the owner's confirmation and the UNVERIFIED ones an in-game check.
  - No safety code changed upstream (ZoneControl, packet filter, pending-start gating untouched). Upstream's
    `InstanceSession` entry path (`AddRsData`, entering at `DutyInitData.PlayerSpawn`) is not adopted; ours stays.
    Our MainWindow and ConfigWindow keep their layout; upstream's "Disable auto-restart on failure" setting and the
    matching Auto-restart tooltip are ported onto them. UNVERIFIED in game.
  - Root `AGENTS.md` stays our pointer file. Upstream's two new authoring rules ("EnemyActions are static", "Hidden
    server picks" as `Designation`) are not copied into `docs/development/AGENTS.md`.
  - `DamageKind` is gone upstream in favour of `DamageType` (the sheet's attack type and aspect). Native scenarios
    use a new `DamageType.Magic` (attack type 5, aspect 0) and `DamageType.Typeless` where they had `Unique` (both
    are only mitigation checks there). Our `ForceMitigation`/`CheckBotMitigation`, HP-scaled shields and
    `Mitigation.DamageTaken` are kept on the new type. `Severity.FlyTextAmount` takes upstream's 9,999,999 for
    instant deaths and keeps our `ShownAmount` for survived hits.
  - `EnemyActionHandler`: upstream now resolves every cast, effectless visual ones included (they list whoever the
    area catches), so our `EnemyActionCast` handle resolves for them too. Kept: our presentation wait
    (`RequireAnimationReady`), `AnimationTargetsCaster`, interruptible casts, instant `CastSecondsOverride = 0`,
    cancel removing queued steps, `DamageBudget` remaining HP and God Mode in every EffectResult (now also the ones
    carrying status slots), impact shield updates, `ctx.Hits`, `AfterResolve`. Not adopted: upstream's
    ActionEffect position (world origin for a character-targeted action); ours still sends the aim point or the
    caster's position, since native presentations were checked with it. UNVERIFIED which one retail sends.
  - Upstream dropped `OnTarget`, `OnOthers`, `OnNearest`, `OnHavingStatus`, `OnFront`, `Damage(kindOverride)` and
    `AreaSpec.ExcludeCaster`, and made `AdjustTargets` an `ITargetAdjustment`. Our helpers stay for the native
    scenarios beside upstream's `On(ITargetAdjustment)`; native `OnFront(4, …)` became `On(Targets.Front(4), …)`,
    native `ExcludeCaster` became a new `Targets.ExceptOnCasterSpot` (the same 0.01y rule), and native
    `AdjustTargets` lambdas are wrapped in a new `Targets.Custom`.
  - `TimingSpec.DamageDelay` is renamed `ImpactDelay` everywhere; no value changed.
  - Status API unified upstream into `AddStatus(statusId, duration, statusParam)`. Native ports: `AddStatusParam` →
    `statusParam:`; `overrideStacks` → a new `SimCharacter.SetStatusStacks` for real stack counts, or `statusParam:`
    for param statuses (TOP Omega forms, DMU Kefka visuals, Aloalo bubbles); `stacks: -1` → `RemoveStatus(stacks: 1)`;
    `hidden: true` (Aloalo movement locks) → a new `AddHiddenStatus`. Behaviour changes that come with upstream's
    model and are UNVERIFIED for native scenarios in game: a plain `AddStatus` gives a non-stacking status param 0
    (was 1); re-adding a held status refreshes it in place and announces the gain again, where some native and
    job-action code removed and re-added it (party-radius job buffs now refresh).
  - `IZone.PlayerSpawn` defaults to upstream's new `DutyInitData.PlayerSpawn` when a zone has duty data. Only UCoB
    and UWU native, which reuse upstream's duty data, move (by under 0.25y); our own duty data files (Aloalo, DMU,
    FRU, TEA) got their barrier position as `PlayerSpawn`, and TOP/DSR/FRU/Aloalo native override it anyway.
  - New upstream scenarios DSR P5 Wrath of the Heavens, P5 Death of the Heavens, P6 Wroth Flames and P7 Exaflare's
    Edge are registered under "Dragonsong's Reprise (upstream)". They overlap native DSR scenarios. Strategies
    renamed "NA – Standard (stack on Vedrfolnir's side, blue NW, Altar Flare kited south)" (upstream wrote
    "Vidofnir"), "NA – NAUR (HRMTTMRH lineup, Dooms north, Dooms plant)", "NA – Automarker (Attack spreads,
    Bind/Ignore pairs)" and "NA – Standard (in or out beside the safe exaflare, then into it)". The region of the
    Wrath and Exaflare's Edge strategies is a guess (upstream's author plays NA).
  - Upstream made `UmadActions.MagicVulns` private; native DMU uses its own `DmuActions.MagicVulns` copy. The new
    upstream DSR scenarios needed `using AnoMech.Core.Native.Interfaces` and our `MainhandWeaponModel` name for
    `NpcAppearance`, the only edits to upstream files beyond the merge.
  - Evernow's Light Rampant spot fixes change only upstream's Light Rampant; native Light Rampant is untouched.
  - `tools/replay_export_duty_init.py` keeps our `--barrier-near` and gains upstream's pooled player spawn.
  - An effectless cast's bar now stays interruptible until it goes off: upstream's always-on resolve cleared it
    0.3s early, so TEA BJ/CC's enrage went off on robots killed in that window (real pulls show it cancelled).
    Casts with effects keep the old rule.
  - Upstream's self-destruct (`DefeatCaster`) marks the enemy dead only at its death animation, one animation lock
    after the blast, so other actions still hit it. TEA Living Liquid's fed dolls follow this; their tests now time
    the blast from the `Dead (2)` mode. UNVERIFIED whether retail treats the doll as dead in that window.
  - ActionEffects now list a cast's target only when its area hit them (upstream rule); a FRU Darklit test that
    expected the opposite was updated.

- **UCoB Nael quote explanations in Learn Mode (2026-12-09).** `UcobNaelQuotes` decodes all fourteen lines the native
  scenarios roll (NpcYell 6492–6497, 6500–6507); keywords and order follow Tuufless's Elemental UCoB doc
  (`_elemental/ucob/02_nael`, `03_bahamut`) and agree with BossmodReborn's `UCOB/Quote.cs` mapping and the NpcYell
  text. Learn Mode pauses on each Lines 1–3 quote with a `LearnNote`; a note pause waits until no guidance deadline
  is within 2 s instead of being skipped (the old sheet rows at quote time never paused because of that rule), so
  it lands 0.4–1.9 s after the quote. UNVERIFIED in game: the panel layout of the note, and how the deferred pause
  feels mid-movement. Fellruin Trio and Divebombs carry quotes too but do not offer Learn Mode (their strats give
  no deadlines), so they have no quote pause yet. The adds-phase quotes (6504–6507) have no native scenario.

## 3. Do not retry

| Approach | Why it failed |
|---|---|
| Capturing FRU arena init through IINACT's OverlayPlugin WebSocket during replay playback | No MapEffect, Director or ImportedLogLines arrive. Use `.dat` parsing plus snapshot diffs |
| Running `tools/parser.py` (or any pipe-split) on `Replaye/*.log` | They are BossMod `BLCB` binary; the parser silently returns nothing |
| Holding DSR layers every frame (offline) | Competes with native environment selection and causes flicker. One verified weather-manager transition per layout generation works |
| A weather-slot write without the full weather-manager transition | Slot reaches 45 while the rendered weather stays 2 |
| Blanket "every actor has a draw object" readiness guards | Meshless helpers never get one, so the scenario aborts (Diamond Dust shelved on 10-10 for this) |
| Readiness checks on CharacterBase's transient loading flag | Blocked every DSR P3 dive; use draw readiness |
| DSR P3 dive: extending clone lifetime or preloading timelines | Model suppression left `DrawObject=null`. Load hidden and dispatch the real ActionEffect instead |
| DSR P3 dive: "keep hidden until the native timeline reveals it" (`msszqs`) | Worse in game; reverted. A reveal delay also risks hiding part of the dive |
| Tower visuals via cast/omen-only helpers (DSR Meteors) | No persistent visual. The native Conviction AVFX from Omen 90 is now used; the projected-ring overlay was removed |
| Pause through the old input lock | It invoked a real auto-attack cancel action. Pause now freezes sim time and lets native animation run |
| Faking a lobby login or patching other plugins for offline mode | Rejected. Bridge is suspended and restored instead |
| Wholesale conflict resolution (`jj restore --from` over integrations, broad `jj abandon`, loops rewriting many revisions) | Discards concurrent work; Codex's reviewer denied it 7 times. Resolve hunk by hunk |
| FFLogs as a raw-log source | No raw ACT log via the API; archived reports locked |
| Sparse pose interpolation for TEA 1211 Limit Cut routes | Unreliable; a procedural clockwise pack with measured lanes is used |
| Splatoon "Full Toolers" script as an Exaline timing source | Its action IDs drive Polarizing Strikes, not Exalines |
| Copying bot movement-command times into wall-clock cue schedules | Mixes AI wait time with encounter timing and drifts with replay speed |
| Slowing the client through `Framework.GameSpeedMultiplier` | The client recomputes it every frame (1 outside replay playback); writes have little or no effect, also for freezing a pause. Use `FrameDeltaFactor` |
| Freezing a pause with a near-zero `FrameDeltaFactor` | Also slows the camera; pause leaves native idle animation running |

## 4. Repository and environment state at handover

- `v3.3.0.0` points at a commit that failed packaging. By design it stays unreleased forever;
  `v3.3.1.0` superseded it.
- `docs/NEXT-UPSTREAM-AUDIT.md` is a local, git-ignored file; its public version is
  `docs/integration/POST-3.0.2-UPSTREAM-AUDIT.md`.
- `~/Projekty/PunishXIV/Splatoon` holds the owner's local Fulgent Blade script change (jj
  `unkuny`, script v9; not upstreamed). FluffySim does not depend on it.
- The earliest FluffySim work (2026-10-09 to 10-12) was done inside `~/Projekty/anomek/AnoMech`,
  which is now treated as a read-only reference; that checkout is clean.
- Codex built Release locally on 2026-10-09/10 before the Debug-only rule existed (2026-10-11).
- The FRU arena-diagnostic scenarios were removed on 2026-11-13 and `Dsr/DsrArenaDiagnosticScenario.cs`
  on 2026-11-16.
- RaidTrace captures are readable with `tools/rtrace.py` (`tools.md`), but **only tracer 0.3.1+
  captures are trustworthy**. The owner reports older captures fail on raidtrace.com. Local checks agree:
  tracer 0.2.6 captures hold no actions; most 0.3.0 captures hold none either; and 0.3.0 has
  `server_time` = 0. The one FRU capture (`20261110-141323-duty1006`, 0.3.0) was checked against the same
  pull's ACT log. Individual field values match (cleave facings 3.14/1.02 vs ACT 3.12/1.02), but
  timing and grouping are scrambled (four cleaves over two minutes in ACT become two pairs 2.4 s
  apart). C1 was settled on 2026-11-14 from a tracer 0.3.1 capture (section 1).
- `docs/encounters/dsr-sanctity-meteors-events.json` lacks the Eternal Conviction (25568) rows the
  current analyzer adds. **Owner decision (2026-11-12): leave it.** The Meteors implementation is
  considered essentially accurate and needs no further evidence work.
- Evidence attrition: logs and replays age out (`workflow.md` §3.1). On 2026-11-12 every then-existing
  ACT log, the FRU replays in `replay/deleted/` and the ultimate replays in `autorenamed/` were copied
  to `~/Dokumenty/Final Fantasy XIV/FluffySim-evidence/{logs,replays}/`. Older sources were already gone.
