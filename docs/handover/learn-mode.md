# Learn Mode handover

Owner request (2026-12-06): a third run mode between Normal Practice and JESUS TAKE THE WHEEL.

    Normal Practice → Learn Mode → JESUS TAKE THE WHEEL

In Learn Mode the player controls their own character and the bots play exactly as in Normal
Practice. Two new UI elements tell the player what their strat wants from them next:

1. **In-world 3D hint:** a ring on the ground where to stand next, an arrow from the player to
   it, and a countdown until they must be there.
2. **2D panel:** a plain instruction for the next step. It can be "go there", but also "Provoke
   Kefka", "use Reprisal" or another mitigation, with the action's name and icon.

First target: **DMU P3 Black Hole** (`AnoMech/Scenarios/DmuNative/BlackHole`). The owner thinks we
already have the data to generate this for every FSN scenario, but wants to start with one.

## Owner decisions

- Instruction text is **auto-generated, with hand-written overrides** where the generated text is
  poor.
- **No slow motion.** It would break animations and music. Pausing automatically at strategic
  moments, so the player can read and then unpause, may be discussed later; don't build it yet.
- **Grading is welcome** (on time, late, wrong place, failed).
- **Full-screen confetti** when the player completes the mechanic. The owner thinks it would be
  funny.
- FSN scenarios only (see CLAUDE.md). Japanese strats first.

## Where the guidance can come from in FluffySim

The human player's seat already receives every order the strat gives it; the orders just do
nothing unless JESUS TAKE THE WHEEL (`DebugBotControl`) is on:

- Movement: `AnoMech/Core/Game/Motion/PlayerMotion.cs` (`MoveTo`, `Follow`, `Intercept` run the
  navigator only under `DebugBotControl.Enabled`).
- Actions: `AnoMech/Core/SimObjects/SimPlayer.cs` (`UseAction`, `UseSprint`).
- Orders are issued by `AnoMech/Core/Game/Ai/AiManager.cs`. `Move(time, positions, …,
  arrivalTime, …, hardArrivalTime)` carries a deadline only when the strat passes one, and
  `UseAction(time, role, …)` carries the action. Scenario AIs also call `MoveTo` directly in
  places; Black Hole does this a lot. Those calls have no deadline, so the countdown needs one:
  add explicit deadlines in the Black Hole AI as part of the change.

Intercepting at that boundary covers every strat without per-scenario lesson files. Respect the
`*Ai.cs` rule: no comments, intent in method names.

## Reference implementation: AsuMech

`~/Projekty/Asunnya/AsuMech` (read-only, AGPL like FluffySim, so code may be borrowed with
attribution in `docs/legal/THIRD-PARTY-NOTICES.md`). Checked out at release 0.6.1.4.

- `AsuMech/Learn/`: `LessonDirector.cs` (levels Observe / Guided / Assisted / Exam; Guided slows
  the sim to 0.25, which the owner does not want), `StepEvaluation.cs` (OnTime / Late /
  WrongPlace / MechanicFailed), `Lesson.cs` and `LessonLoader.cs`.
- Lessons are hand-written JSON keyed by strat class, time literal and source line, e.g.
  `AsuMech/Learn/Lessons/Umad/UmadP3BlackHole.black-hole-d-s-a.json`. Upstream Black Hole there
  is the upstream scenario, not our DMU native one.
- `AsuMech/Windows/Learn/GuidanceOverlay.cs`: ImGui `WorldToScreen` ring, arrow, countdown arc and
  top panel. `MitOverlay.cs` handles mitigation prompts.
- Guidance orders are produced in their `AiManager` (`GuidanceOrder` / `GuidanceKey`) and passed
  to an `IPlayerGuidanceSink` on `SimWorld`.

AsuMech's version is about 10k lines and leans on the JSON lessons. Prefer the simpler hook above
and borrow only the overlay drawing and the grading idea.

## Constraints

- Debug builds only; tests in `tests/AnoMech.Tests` (headless logic: order capture, deadlines,
  grading). The overlay itself needs an in-game check by the owner.
- Learn Mode is local to the player. Keep it out of multiplayer for now.
- Commit with jj on a child of `master@origin` and add it to the unpublished
  `chore: integration commit` at once (see `workflow.md`).

## Status (2026-12-06): first version built for DMU P3 Black Hole

What exists:

- **Capture.** `Core/Game/Learn/PlayerGuidance` lives on `SimWorld.Guidance` only during a Learn
  run (`RunScenarioParams.Learn`, local, strat selected, no spectator). `PlayerMotion.MoveTo /
  Follow / Intercept` and `SimPlayer.UseAction / UseSprint` report every order before the
  `DebugBotControl` gate. `BotActions.UseInvulnerability` reports the invuln it can't press for a
  human (`SimPlayer.Expect`).
- **Label and deadline** come from the strat order in effect: `AiManager.Move(..., deadline:)`
  (`arrivalTime`/`hardArrivalTime` stand in) and the new `AiManager.Order(time, deadline, action)`.
  The label is the method the order calls (`[CallerArgumentExpression]`, `GuidanceText.Label`).
  An order issued outside any strat order (retries, `HoldOnTo`, polling) refines the open step.
- **Grading** at the deadline, 2 y tolerance, 1.5 s grace: OnTime / Late / WrongPlace / Failed
  (player died, god mode included); a step replaced before its deadline is Skipped.
- **Facing** (2026-12-24, TOP Oversampled Wave Cannon): `AiManager.Face` orders a step that needs the spot and
  the right facing. An arrow shows the strat's facing, any facing that does the job counts, and a miss is
  graded WrongFacing the moment the mechanic goes off. Gazes (`AiManager.Gaze`) still only show an arrow.
- **Text**: generated (`GuidanceText`), overridden per label through `ILearnTexts` on the `*Ai`.
- **UI** (`Windows/Learn/`): ground ring + arrow + countdown arc and number, the instruction panel
  (action icons from the Action sheet), the timeline bar (`IScenario.LearnTimeline`, next two
  mechanics labelled), the end report, and confetti on a clean clear (player never went down).
  `IScenario.LearnSheet` is a per-run table of the seat's debuffs and what they mean (rows appear
  when handed out, brighten as they near, pulse in the last 5 s; Kefka Says builds one in
  `DmuKefkaSaysLearnSheet`). `IScenario.DrawLearnPanel` is the hook for anything more bespoke.
- **Tests**: `PlayerGuidanceTests`, `GuidanceTextTests`, `DmuBlackHoleLearnTests` (a student who
  follows every order is OnTime in every seat over three seeds each; every order has a deadline; a
  student who never moves is graded and doesn't clear).

To add Learn Mode to another FSN scenario: give every player-relevant order in its `*Ai` a
deadline (`deadline:` on `Move`, `ai.Order` instead of bare `world.Events.Add`), add
`SupportsLearnMode` and `LearnTimeline` to the scenario, optionally `ILearnTexts` and a
`LearnSheet` (fight truth only: what each debuff means, never where the strat stands), and copy the
`DmuBlackHoleLearnTests` / `DmuKefkaSaysLearnTests` tests. Use `previewAt:` on moves in fast chains
so the next two spots show early.

Scenarios with Learn Mode: DMU P1 Graven Image 1, 2 and 3, DMU P2 Forsaken, DMU P2 Trine, DMU P3 Elements, DMU P3 Limit Cut, DMU P3 Black Hole, DMU P4 Kefka Says, DSR P3 Dive from Grace, TEA P3 Wormhole, UCoB P2 Nael Lines 1–3, DSR P2 Sanctity of the Ward 2, FRU P3 Ultimate Relativity, FRU P3 Apocalypse, FRU P4 Crystallize Time, FRU P5 Fulgent Blade, TOP P1 Program Loop, TOP P1 Pantokrator, TOP P2 Party Synergy, TOP P2 Limitless Synergy, TOP P3 Transition, TOP P3 Hello World, TOP P3 Oversampled Wave Cannon, TOP P4 Blue Screen, TOP P5 Delta, Sigma and Omega.

Needs the owner in game: ring/arrow/arc placement and readability, panel layout and position,
timeline-bar label legibility, action icon, confetti look and performance.

## Client slow-down and fast-forward (2026-12-07, owner-tested)

`Framework.FrameDeltaFactor` (ClientStructs offset 0x16CC; 0 means unused) multiplies the client's
`FrameDeltaTime`. Set to 0.5 inside a stay, it slowed boss animations, cast bars and the player's
own movement (3 y/s instead of 6) with no visible camera, UI or other side effects. The sim ticks on
`FrameDeltaTime` (`Plugin.OnFrameworkUpdate`), so it slows with the client by itself:
`EventTimeScale` stays 1 and no cast or status needs re-sending.

- It is true slow motion: the player slows too, so it buys thinking time, not movement time. A
  "slow while the player is behind" trigger (AsuMech's Guided level) therefore can't help a late
  player; trigger on decision moments instead (from an order appearing until the player is moving
  the right way, or fixed windows around a mechanic).
- `Framework.GameSpeedMultiplier` is not a control: the client recomputes it every frame (1
  outside replay playback), so writes are overwritten. See open-issues, Do not retry.
- Values above 1 work the same way (owner-tested at 1.5x and 2x).
- Not for freezing a pause: a near-zero factor (0.001) also slows the camera. Pause keeps the
  bosses' native idle animation running.
- Still to check in game: HUD status timers and timed VFX (lock-on markers, bomb visuals) under
  the factor.
- Writing it is client-wide: allow it only inside a local stay and restore the original value on
  run end, Reset, Leave, zone exit, exceptions and unload.

Built on it (2026-12-07):

- `IClientClock` (`Natives.ClientClock`, `ClientClock`) writes the factor only inside a stay and
  hands it back every frame outside one, at run end and on unload. `Game.ApplyClientClock` picks
  the rate each frame: a scenario's `SimWorld.ClockSpeed` first, then Learn Mode's slow motion; 1
  while paused, outside a run and in multiplayer. The fake (`FakeClientClock`) scales the test frame
  time the same way, so headless runs exercise it.
- `LearnAssist` (Learn Mode, two options under the Learn mode button; the pause is on by default,
  slow motion off, because the owner found it takes a while to get used to): pauses
  0.3 s after new debuffs are out (not within 2 s of a deadline) and runs at 0.5x around the moments
  the player must move. A scenario names those moments in `IScenario.LearnPacing` (pause times and
  slow windows in scenario seconds); without one, pauses follow its `LearnSheet` rows and slow
  motion runs from 5 s before each open Stand/Follow step's deadline until the player first reaches
  it. Speed changes ease out (cubic, 0.8 s to slow, 0.6 s back, real time): most of the change at
  once, settling into the target. The Learn panel shows the pause and a Resume button. Countdowns
  stay in sim seconds, which is what the slowed player experiences.
- Pacing chosen for DMU (owner left the choice to Claude; not yet owner-tested):
  - P4 Kefka Says: a pause at each debuff hand-out (the LearnSheet default), slow windows for every
    Simon Says resolution that asks for a move out of the middle or to a spot.
  - P3 Black Hole: one pause, when the debuffs land (8.37 s). Slow windows for getting out from
    under Kefka (Slap Happy 1-3, Look Upon Me and Despair 1-2), the Thunder III clearance, Damning
    Edict, Implosion, the Blizzard III / Knock Down towers and Knock Down 2. Tether moves are left
    at full speed on purpose.
- Black Hole tank mitigation hints, from retail logs: Thunder III set 1 is the Chaos tank's
  invuln (pressed about 2-3 s before); set 2 hits MT then ST about 3 s apart, each with Rampart and
  a short mitigation, plus Reprisal about 4 s before the first hit. Which tank presses Reprisal is
  UNVERIFIED (the hint asks the first-hit tank).
- Limit Cut tank mitigation hints, from the same logs: Limit Cut has two shared sets, MT-ST-MT-ST,
  the second 17.2 s after the first ("SS" in ISSIS; Black Hole's sets are the final "IS"). Each
  tank presses Rampart within about 3 s before its first hit, so the 20 s Rampart still covers its
  hit in the next set; a short mitigation goes with it, and the MT adds Reprisal (seen in one of
  two pulls). The second set gets each tank's 40% cooldown, plus the short mitigation where it is
  back after 17 s (Holy Sheltron, The Blackest Night; not Bloodwhetting or Heart of Corundum).
- Limit Cut now runs through the second set: hits at 55.75 s and 58.78 s (retail, relative to the
  first set). Exdeath stays at the edge where the first set hit (owner's decision, 2026-12-30; see
  C21 in `open-issues.md`), and everyone else waits across the middle from him, the Chaos tank 11 y
  away for the swap. A human tank may move him; no step grades where he is. A plan with an
  invuln on the first set gives the second set to the other tank's invuln (`NextThunderPlan`).
- Music pauses and resumes with every pause (`IBgm.Pause`/`Resume`); a track on the game's own
  output resumes on ours from the estimated position.
- Multiplayer: the clock is not shared, so a multiplayer run never changes it.

**TOP P2 Limitless Synergy:** the retail 60 s Laser Shower bar runs about 28 s past Cosmo Memory
with nothing left to do. It used to be recast as a 3 s bar (`HurryLaserShower`); now the scenario
keeps the retail cast and sets `ClockSpeed` to 4x from 1 s after Cosmo Memory until the bar ends
(`FastForwardFrom`/`FastForwardSpeed`). Speeds above 2x are not yet owner-tested.
