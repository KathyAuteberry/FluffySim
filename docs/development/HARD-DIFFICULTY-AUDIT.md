# Easy and Hard bots

Every native scenario plays the same fight on both difficulties: the same state, spots, order of steps and resolution times.
Only the moment a bot starts to move differs.

## How it works

- A bot that has something to react to waits first (`Core/Game/Ai/BotReaction.cs`). Hard waits longer and varies more.

| Preset | Easy (s) | Hard (s) | Used for |
|---|---|---|---|
| `Read` | 0.6 to 1.2 | 1.0 to 1.7 | something to read first: a debuff, a marker, a safe spot |
| `Prepared` | 0.3 to 0.8 | 0.6 to 1.2 | a dodge or follow-up the bot is ready for |
| `Tight` | 0.15 to 0.35 | 0.3 to 0.6 | a step with too little time for more |
| `Quick` | 0.1 to 0.2 | 0.2 to 0.3 | a dodge with a second or so to spare |
| `None` | 0 | 0 | the next leg of a route already being walked |

- Retail players who stand still and then move start a median of 1.0 to 1.1 s after the hit they waited for; half of them take 0.5 to 1.7 s.
- `new AiManager(world, BotReaction.Read)` sets a scenario's default. A single order overrides it with `reaction:`.
- With a `deadline`, the wait is cut short where the bot would arrive late.
- With an `arrivalTime`, bots leave as late as they can. Easy leaves 0.6 to 1.4 s before that moment, Hard up to 0.4 s, and never before they have reacted.
- A bot already walking turns at once, and a new order does not restart a reaction. The seat a human plays never waits.
- `BotMovement.Move`, `React` and `LeaveInTime` do the same for strats that move bots without `AiManager`.
- Reactions come from their own random stream, so the fight's own rolls are the same on both difficulties.

## Where bots do not differ

| Scenario | Why |
|---|---|
| FRU Fall of Faith | Mana needs tether sorting and swaps at once (owner's correction, 2026-10-15) |

Single orders that stay at `None`, in scenarios that otherwise differ:

| Order | Why |
|---|---|
| FRU Crystallize Time, walk to the Rewind spot | 25 m with no time to spare |
| FRU Apocalypse, out of the burnt corridor to the second Water | next leg of the same route |
| FRU Apocalypse, tank baiting Darkest Dance | the tank sprints to the edge with no time to spare |
| DSR Wrath of the Heavens, later Eruption drops | next leg of the same route |
| DSR Nidhogg, main tank to the north-west and the stack collapse once under way | next leg of the same route |
| DSR Dragon King, tanks going round the side after the Exaflares | the walk is longer than for the rest, and Trinity follows |
| Aloalo Angry Seas, step after the line | the bots know the push is coming, and the half stacks follow at once |
| Aloalo Present Box, later legs of the route | next leg of the same route |
| TEA Living Liquid, tank feeding a doll or moving it off a boss | the tank is already steering that doll |
| TOP Pantokrator, rotating with the stack | a leg every 2 s, and each already starts 0.6 s after the drop |
| TOP Sigma, Hello World spots | leaving early runs into Rear Lasers, so they keep their arrival time |
| TOP Wave Cannon 2, second split when the first ring is out | 2 s between the rings |
| DMU Black Hole, tether holders returning to the middle | the next hit lands 2 s after the tether is taken over; they sprint |
| DMU Black Hole, back to the middle before the first two tether sets (`Quick`, not `None`) | a bot still walking through the group loses its tether to it |
| TEA Brute Justice and Cruise Chaser, while anyone holds a Nisi | every walk is timed so that no two different Nisis touch |
| TEA Perfect Alexander, shuffles through Ordained Motion | the shuffle is timed to the check |
| UWU Annihilation, Mesohigh holder and Eye of the Storm | the hits leave no time for the walk |
| UWU Waking Garuda, off-tank and caster taking the Mesohighs | the tethers are 14 yalms away and hit 1.9 s after Eye of the Storm lets them leave |
| UWU Suppression, leaving the second Eruption and the Light Pillar's last step | next leg of the same route |
| UCoB Twintania, tank pulls and Liquid Hell legs | the Neurolink drops where the tank has pulled her, and the runner never stops |
| UCoB Nael divebombs, bait to the Hypernova spot | next leg of the bait's route |
| UCoB Grand Octet, first run to the towers | the dive follows at once |
| UCoB Blackfire, out of the towers | the puddle appears under them |

FRU Diamond Dust's ice slides follow 11 recorded retail slide pairs: players start the first one a median of 1.3 s after Twin Stillness or
Silence begins, and slide back a median of 0.4 s after the first hit. Bots react to the cast like any other cue. For the slide back only 2 s
are left, 1 s of it sliding, so Easy starts 0.2 to 0.4 s after the hit and Hard 0.6 to 0.95 s.

UWU's Feather Rain is dodged from the moment its spots are fixed, 1.5 s before the puddles show: after they show, only 0.7 s is left.

## Tests

`NativeBotDifficultyTests` plays every native strat on both difficulties, requires both to clear and requires Hard bots to wait longer.
`HardAuditTests` checks that assignments stay the same and that Easy bots are already walking while Hard ones still stand.

The sections below describe the older rule that Hard bots leave as late as a deadline allows (`arriveBy`). It still applies on top of the reactions.

## Deadlines from FluffySim 1.0

Easy kept the existing requests, routes, speeds, assignments and resolution schedule. Hard uses the same requests with eligible absolute arrival deadlines: `departure = deadline - distance/current speed - 0.45s`. Requested movement starts immediately when there is insufficient slack, a route is already in progress, movement is locked, or an active obstacle makes a straight-line travel estimate unsafe. These guards are safety exemptions, not proof that a delayed route through hazards is possible. No RNG, extra movement speed, immunity, teleport or soak exemption is introduced.

Every movement path in the eight AI classes was traced. Shared helper calls without a deadline intentionally remain immediate. Direct MoveTo bypasses are listed explicitly below. The paused Diamond Dust scenario is outside this audit.

| Scenario | Delayed eligible movement and arrival deadlines | Prompt movement/exemptions |
|---|---|---|
| FRU Light Rampant | Initial lineup by 8.0; initial towers/puddle preparation by 14.6; final clocks by 45.4 before House of Light at 46.0 | Hammer drop trajectory, chain arcs, orb camps, central tower, Banish and non-soaker exits remain prompt: overlapping explosions, live chains, puddles and snapshot transitions constrain routes. All calls use BotMovement. |
| FRU Ultimate Relativity | First Fire by 24.6, second Fire by 34.6 | Center/laser bait/record/return/gaze-facing and intermediate Fire movement preserve preparation. Third Fire cannot wait: second-wave laser resolution at 42.12 intersects a late escape. All position requests use BotMovement; facing remains explicit. |
| FRU Apocalypse | Initial box by 12; permanent group swap by 19; spread by 30.1 | Water stacks, Spirit Taker return, active-wave corridor, second stack, knockback and final stack preserve tightly timed routes/snapshots. Direct tank bait uses the existing legitimate Sprint at 42.04; the 43.7 defensive action and subsequent boss snapshots leave no safe generalized extra travel delay. |
| FRU Darklit | Initial lineup by 7; final Water-adjusted tower/cone formation by 14.4 | Side adjustment and intermediate formation must finish in sequence. Spirit spread, Wings/Water and Dance regrouping preserve live tether/damage constraints. Direct tank bait at 26.5 and return at 30.2 preserve farthest/closest Dance targeting; the two hits require these timed transitions. |
| DSR Strength Part 1 | Elemental triangle by 19.2 | Heavy Impact radial escape, inward movement and Mercy dodge remain prompt under expanding pulses/snapshot constraints. All calls use BotMovement. |
| DSR Strength Part 2 | Leap/stack/tank preparation by 6.6/6.5/6.8; towers by 15.3 | Tether pickup and crossing, visible fixed tower communication and stack collapse retain original timing. Leap positioning must finish before tether application, rather than delaying until Leap damage. Tower deadline uses the 15.52 cast snapshot, not the later 17.93 failure event. All calls use BotMovement. |
| DSR Sanctity Part 1 | Initial sword groups by 17.1 | Double-gaze facing is explicitly set. Final orb rotation directly uses MoveTo at the established safe opening; delaying beyond that window threatens consecutive jumps/orbs. |
| DSR Sanctity Part 2 | Pair preparation by 3.4; return for ice by 8.25; first towers by 12.35, additionally capped by the safe ice-exit deadline; final outer towers by 22.6 | Initial cardinal arrangement, visible tower commitment, meteor arcs/drop cadence, inner knockback setup and landing exits remain prompt. Existing Sprint remains part of the meteor trajectory. All calls use BotMovement. |

Scenario-level position changes were also inspected: they belong to bosses/helper actors, encounter knockbacks or Return/rewind effects, rather than an additional ordinary bot-navigation path. These mechanics are unaffected by difficulty.

These exemptions preserve communication and validated continuous movement; Hard is not intended to obscure a required mechanic cue or intentionally make bots late.

### Automated evidence

`HardAuditTests` compares full Easy/Hard runs using identical seeds and human seats across all eight scenarios. It asserts identical authoritative state, observes a specific Hard actor still waiting while the Easy counterpart has actually walked toward the same destination, and requires both executions to finish without deaths. Movement telemetry includes source, destination and the actual actor to distinguish real movement from passing a setting flag.

`SharedPracticeTests` covers all seats/seeds in Hard with invisible bots and checks speed/deadline limits. `HardPatternTests` covers all 1,152 Darklit assignment graphs and 810 Meteor outer patterns without God Mode. Existing scenario tests retain damage/failure, communication and cleanup coverage. Native animation and human cue readability still require manual testing; passing these tests is not a native rendering claim.


### P1 Fall of Faith exception (2026-10-15)

The ninth scenario intentionally has identical Easy/Hard movement. Mana requires prompt tether sorting, element adjustments and first/third + second/fourth swaps once Fetters expires. Delaying these would teach the wrong strategy. Every movement still uses BotMovement at normal speed, without late-departure deadlines. Dedicated tests compare complete departure requests across all eight seats and all sixteen elements; existing late-movement assertions remain intact for the original eight scenarios.
