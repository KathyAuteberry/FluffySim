# P5 Wrath / Death — implementation and native checks

2026-10-20. Existing anonymous change `koonkp`, parent shared native infrastructure `ozrvwr`. Resumed without resetting after usage interruption; the change was empty when recovered. P2/P3/P4 integration remains `xwtnow`.

Primary strategy: [Elemental Alternate Thordan](https://ffxiv.tuufless.com/elemental/dsr/05_alternate_thordan/). Reviewed Wrath and Death diagrams from the local Tuufless source. Reference implementation pinned to AsuMech `b7a31b630ebae5e1076f65ed069f3a50dda64272`, P5Wrath/P5Death. BossMod DSW2 P5 components corroborate geometry (6y Empty Dimension safe hole, 8y Spiral Pierce half-width, 6y persistent Liquid Heaven, Heavy Impact rings, gaze/knockback). Reference clocks are not local IINACT measurements.

## Entries

- **Wrath of the Heavens (Elemental)**: opener/dragons, two frontal autos, native trio, crossed dragoon tethers, NW blue jump, clockwise marked movement, twisters, individual Mercy cones, four eruption baits, five Liquid Heaven baits with persistent pools, random green-target Cauterize, Empty Dimension, two Lightning bursts, Quaga and tank-buster connection.
- **Death of the Heavens (Elemental)**: warrior-relative role order MT/ST/H1/H2/D1/D2/D3/D4, Dooms North 2-2 spread, fixed dives/lightning and expanding earthquakes, twisters, four non-Doom cleansing puddles, anchored Doom Playstation allocation, both gazes, knockback/chains, Heavensflame and Doom cleansing, eight targetable meteors and LB2/deadline, Quaga/tank-buster tail and scripted sub-3% yield.

Seven bots/all eight human slots, Easy/Hard, pause, God Mode, restarts and world-owned teardown use the established engine. Human caster LB2 resolution is observed through the same local action event used by the P4 rescue; no fabricated server-bound actions.

## Reference corrections

- Lightning cannot also be an eruption/Liquid Heaven target. Green dive target can receive eruptions; its route holds the Cauterize bait until the cast locks, then moves.
- Marked players dodge clockwise by mechanic assignment, not an arbitrary role order. Dooms use Elemental conga order and the non-Doom marker line is west-to-east north of center.
- Removed an unverified restriction forbidding all four Dooms in one light party; primary strategy describes four random players. Gaze sources are constrained to 135/180 degrees apart.
- Circles select the farthest **pair of Doom players**, using their actual positions; they are not simply the two players farthest from center. Circle holders move inward after baiting symbols. Cross priority follows conga order.
- Liquid Heaven pools persist and punish Magic Vulnerability, unlike the reference's cosmetic-only pool. Native effect helpers are pre-spawned before use.
- Meteors do not auto-fade as success. Bot caster/ranged LB2 destroys a three-meteor arc, bounded bot DPS clears the remaining five, and surviving meteors fail at the deadline. Human caster must supply LB2 or enough targeted actions. The deadline and Quaga follow retail (see open-issues.md); bots finish the meteors 12 to 20 s after the Heavensflame cast, as the recorded parties did. This is a qualitative practice budget, not a potency/DPS simulation.

## Arena and evidence limitations

Territory968/origin(100,0,100), native weather46/BGM925, director layout0x64/map765. Weather46 now uses the readiness-gated native weather finalization already established for P3/P4. Phase slots are cleared and director/MapEffects wait for readiness. Dark-Thordan scenery expectations derive from weather-keyed bg_07 selectors and sanitized IDs from the existing P2 arena snapshot; collision selectors retain the native floor. SharedGroup roots can remain active independent of selected descendants, so the P5 signature checks BgPart instances and loaded collision state rather than assuming every root toggles. Fixture is **derived**, not a captured P5 native success.

Absolute mechanic clocks, twister activation/1.5y touch radius, Mercy cone angle, pool pulse intervals and the additional chain-stretch threshold are inherited or simplified estimates. The post-Meteor connection/yield uses a practice schedule and scripted HP. Gaze is a drill failure rather than a full Hysteria movement simulation. Meteor damage is simplified. Some native departure/jump/yield animations still require capture and user comparison. No P5 native fidelity claim before owner playtesting.

## Validation / recovery

Debug build passed. Initial Wrath4 seeds703ms; initial Death4 seeds1.9s. Bounded mechanics/restart20 cases8.6s (includes48 randomized executions). Assignment/seat/difficulty/pause/human-failure/native-policy set48 passed6.0s. Integrated P5/native contracts212 passed13.6s. Both safety backends308 passed/3Windows-only skips each18s against fresh ordinary and optimized Debug artifacts. No Release builds/push/tag/version/plogons/FRU edits.

`koonkp` is integrated into existing `xwtnow`, preserving `ktmmtz`, `suprns`, `kltull`; catalog count is eight DSR entries. Native startup and packet-isolation checks pass. Continue P6, then P1.

## Native playtest

1. Direct inn/offline entry into each entry: weather46 scenery/collision, no stale P1/P3/P4 state, correct boss/knight/dragon models and BGM.
2. Wrath: native jump/charge/tethers, twisters and spread geometry, clockwise routes for all marked roles, green eruption bait, Lightning exclusion, native Mercy/eruption/pool/dive visuals and safe final donut/Lightning placement.
3. Death: every Doom pattern, north-relative spread and quake safe lanes, dives/twisters, actual puddle/PS marker placement, farthest Doom circles, both gazes and real knockback/chains. Deliberately miss a cleanse and overlap Heavensflame.
4. Meteors: LB gauge/targeting/arc presentation, human caster LB2, ranged fallback, missed deadline and final boss departure. Confirm tail timings from capture before treating them as retail measurements.
5. Pause/Restart/Leave during each mechanic; re-enter P2/P3/P4/P5 and check actors, statuses, VFX, collision, input and packet isolation.

## Lower-priority P3 visual investigation

Recovered native feedback: Dive from Grace jump/tower presentation feels incomplete. Action data confirms native Dark High Jump/Spineshatter/Elusive animations (26382-4, animation-end4574) and Darkdragon Dive (26385, animation-end4562). P3 already sends these actions, but hides divers after0.57s and keeps tower casters hidden through their cast/release until2.85s afterward. This is a plausible presentation issue, not native proof. Compare render state/animation delivery before changing it; preserve all mechanics and snapshots. Handle as a separate follow-up after P5 validation, without blocking P6/P1.

## Native playtest repair follow-up

Both invisible Thordan spawns now share the installed Dark Thordan body/weapon appearance; other knights reuse working P2 configurations. See [root causes, validation and retest checklist](dsr-native-repairs.md). Native rendering/results await owner confirmation.

## Focused assignment practice — 2026-10-21

Wrath offers Random (default), Blue marker, Dragoon tether, Green marker, Thunderstruck, Eruption bait, Liquid Heaven bait and No trio assignment (no initial blue/tether; later green/Lightning remain possible). These are assignment preferences, not invented debuffs. A normal valid roll is generated first; a randomly chosen eligible holder is exchanged with the human across **all** assignments. Role symmetry in the existing encounter permits every seat. This keeps two distinct tethers, one blue/one green, two Lightning targets, Liquid Heaven restricted to plain non-Lightning players and Eruption restricted to marked/green non-Lightning players. Single selection prevents requesting incompatible late assignments. Random retains the original RNG path; forced rolls remain seed-reproducible and bots read the resulting state normally.

Death offers Random (default), Doom and No Doom, independently of its existing relative-North conga slot control. A swap between eligible Doom/non-Doom roles preserves exactly four Dooms and four cleansing-puddle players. Playstation preferences are intentionally not exposed: circles depend on the farthest actual Doom pair, and forcing a marker independently would violate targeting. Both preferences persist in configuration and survive retries; per-run assignment state is rebuilt. No stable scenario IDs or names changed.

Owner has confirmed both Thordans now render. Retest each preference, especially Liquid Heaven/Eruption versus Lightning, Doom cleansing and repeated practice after reopening the menu. No new native timing/appearance claim is made by headless checks.

## Mandatory conventional tank swap — 2026-10-21

The native-playtest Ascalon's Might failure had a direct source cause: both standalone entries explicitly targeted MT for Heel and every Might. `SimEnemy.SetTarget` was visual-only; there was no encounter aggro state or usable local Provoke transition. The MT retained15s Slashing Resistance Down, so human mitigation checks required100% mitigation for each cleave. Bot-driven test seats bypass the general human mitigation check and concealed this targeting defect. The old invulnerability-only regression asserted that mistaken behavior and has been replaced.

Both entries now use a shared local `TankSwapSequence` in Core. It starts Heel on MT, applies the existing vulnerability at the hit, then opens a Provoke window. A bot ST executes a simulation-local Provoke notification immediately; a human ST must target Thordan and press Provoke after the hit. Chat feedback announces preparation, the open window and successful ST aggro. Provoke is dispatched even with the optional UserActions module disabled, exactly once; no server action, native threat table or Shirk operation is fabricated. The local holder drives actual cleave targets, boss facing and native target presentation. Bot MT never reclaims after a valid swap. Both entry timelines retain their original Heel/three Might times and native action shapes; Death's following auto retains the new ST holder.

AI preparation places tanks south and party north; after Heel MT steps west out of the cleave while ST holds south. Strategy coordinates remain in each Ai, not in Core. Actual AoE-recipient snapshots—not scheduled intentions—verify one MT Heel and three ST cleaves. An absent/invalid Provoke is an explicit missed-swap failure for a vulnerable bot MT too, preventing generic bot mitigation assumptions from masking it. Wrong-holder targeting remains fatal even under invulnerability: **all four tank jobs always swap**, with no WAR exception. Status-based mitigation is evaluated only after choosing the actual recipient. Bot tanks apply ordinary Rampart; humans supply their own mitigation. Provoke's recast is included in the existing scoped Start/Restart/Leave allowlist.

Minimum20% mitigation for correct human tank recipients is an explicitly UNVERIFIED practice budget, not a captured HP/healing simulation or the full Elemental mitigation plan. Original wrong-holder vulnerability still requires100% mitigation and the mandatory-swap check independently rejects that strategy. Neither base geometry nor damage amounts were reduced. Existing action/mitigation diagnostics plus snapshots identify current target, hit recipients and active statuses at damage resolution; missing swaps and expired mitigation have distinct failures. The primary mitigation guide's first-sequence WAR exception is deliberately excluded per owner instruction.

Native acceptance: inn and offline direct entry to each scenario, human MT survives Heel with mitigation and watches bot ST take all three; human ST uses actual local Provoke after the prompt and mitigates all three; verify boss target/facing and no MT reclaim. Test missing/wrong-target/early Provoke, expired mitigation and stepping into the cleave. Retry after Provoke cooldown use, Pause/Resume, Restart and Leave. Native hotbar execution and feedback timing remain client-only checks; headless adapter/snapshot tests do not prove those.

Final aggro edge case: human MT can deliberately Provoke back after a successful ST swap. This changes the actual holder and the next cleave correctly fails on MT; no silent target correction hides that mistake. Bot MT never performs this reclaim. Regression checks validate ST on the first hit and MT on the next after deliberate reclaim, independently in Wrath and Death. Provoke window/default holder is reconstructed for every run; initial/native visual targeting cannot carry over into standalone Death.

Validation results and final topology are recorded in [DSR progress](dsr-progress.md): integrated affected395 passed35.15s, final tank-target14 passed4.35s, non-Extended routine7,122 passed9m28s, and both packet-safety backends313 passed with3Windows-only skips each. Counts overlap. Native client playtesting is still required for these new gameplay repairs.
