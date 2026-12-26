# UWU Elemental: Garuda to Titan

Native scenarios for The Weapon's Refrain (Ultimate), Elemental strategy (Tuufless,
`https://ffxiv.tuufless.com/elemental/uwu/`, local mirror `~/Projekty/Tuufless/FFXIV-Elemental-raid-macros/_elemental/uwu/`),
one per guide heading from the pull to Titan's "Mario Kart", except that Spiny Plume plays as part of
Friction, both Crimson Cyclones as part of Infernal Nails (so the nails the party saw decide the second
Cyclone's dashes) and Mario Kart as part of Woken Titan. Built 2026-11-28/29.

## Evidence

Contributed retail captures, one Japanese static, 2026-11-28 (UTC+7 clock in the log):

| File | Reader | Content |
| --- | --- | --- |
| `Network_30305_20261128.log` | `tools/parser.py` | 23 UWU pulls, 18:04-19:55; the furthest reach Titan's Mario Kart (pulls 9, 22, 23; pull 23 woke Titan) |
| `20261128-110132-duty539.rtrace`, `20261128-115626-duty539.rtrace` | `tools/rtrace.py` | Same session (tracer 0.4.0.0, game 2026.11.03): BGM/weather, arena EObjs, spawn layout IDs, waymarks |
| `the Weapon's Refrain (Ultimate) 2026.11.28 18.34.45.dat`, `… 20.01.54.dat` | `replay_inspector.py`, main checkout's `replay_decode.py` | Game build 14251429 (the decoder's), content 539; pull structure decodes. Not used for any value: the log and traces already cover these pulls |

All files stay in `~/Stažené/uwu/`; nothing from them is committed.

Pull coverage (log): Garuda in 18 pulls past Friction, Waking Garuda's Wicked Tornado in one (pull 18),
I1 in 16, Infernal Nails in 15, Crimson Cyclone #1 in 13, Crimson Cyclone #2 in 3 (pulls 4, 13, 14), Waking
Titan's gaols in 13, Woken Titan's sequence in 3 (woken landslides only in pull 23), Mario Kart in 3.

Phase identity (RaidTrace director BGM change and weather): Garuda BGM 544 / weather 28, Ifrit 545 / 26
(set after Ifrit's first Hellfire), Titan 546 / 29. I1 keeps Garuda's. Arena EObjs 2007457 at zone-in and
every reset: layouts 7538913 (state 1), 7401498-7401501, 7376536, 7372736 (state 4). Waymarks in the traces:
A/B/C/D at 6.7 y, 1 at the centre, 2 (7.3,7.3), 3 (0,-19), 4 (-13,-13); added as the zone's "Elemental" preset.

## Timelines

Times were taken from one representative pull and checked against every pull that reaches the mechanic;
the spread is about ±0.1 s unless noted. Each scenario's own fight time 0 is stated in its source.

**Garuda** (from the pull; identical in every pull until Mesohigh). Mistral Song marker 4.94, Slipstream
5.13, Mistral Song 10.13, Great Whirlwind at the first hit 13.26 recast 19.42 and 25.59 on the same spot,
plumes 18.50 (Spiny always (-10,0); four Satin Plumes from 12 spots: (±12,±12), (±16,±4), (±4,±16)),
Slipstream 20.45, Spiny tether 21.39, Downburst 26.40, Cyclones 26.53 and 35.66 (one Thermal Low each),
Feather Rain 35.34, Gigastorm cast 35.3-39.1 (when the party kills the plume), Mistral Shriek 38.11,
shield EObj 2002792 ~5.4 s after Gigastorm starts, Frictions 48.48 and 54.60, Feather Rain 70.24,
Aerial Blast 73.02; sisters 87.54-91.83 (any two of the four cardinals at 19.5 y), Feather Rain 91.21,
markers 93.89 on two non-tanks, Eye of the Storm 96.40 and Wicked Wheel 96.58, songs 99.04, tornadoes on
the first hits 102.17, Feather Rain 102.66; Satin Plumes 110.6, sisters at (±15,0) 117.29, Slipstream 118.59,
Mesohigh tethers 119.39, Eye of the Storm 119.44, Mesohigh 124.44 with its Super Cyclone 1.03 s later,
Downburst 124.58, Feather Rain 128.06, Slipstream 139.06, Wicked Wheel 147.01, Wicked Tornado 152.11.

The Spiny shield cleanses up to 6.0 y from its centre: every logged cleanse happened at 1.1-6.0 y (the
helper sits where the cleansed player stood). Cleansing *n* stacks fires Super Cyclone 11079/11189/11190.

**I1.** Ifrit appears (warp end) 2.1 s before Crimson Cyclone, on any cardinal. Ten Radiant Plumes at the
cast: the four cardinals at 7 y, the four intercardinals at 11√2 y, and two *neighbouring* cardinals at
18 y — independent of Ifrit's side (16 of 16 pulls), so exactly one cardinal perpendicular to the dash
is free.

**Ifrit** (from the first Hellfire, ±0.05 s over 13 pulls). Vulcan Burst 11.16, Incinerates 13.96 /
17.09 / 21.18, nails 27.4-27.8, Fetters 33.5, Inferno Howl 33.6 / 72.4 / 90.5 (Searing Wind 18 s, then
30 s, 30 s; pulses 5.07 s after it lands and every 6.0 s), Eruptions 38.8 and 77.5 (four pairs 1.96-2.0 s
apart), second Hellfire 63.0 (time-locked), Crimson Cyclone #1 84.55 from S and E (13 of 13), Flaming Crush
marker 97.53 and hit 102.63 (never on a Searing Wind holder, 12 of 12), Crimson Cyclone #2 111.04 / 112.52
/ 113.90 / 115.32, afterburn 2.15 s after the real Ifrit's dash. Nails always form one isosceles trapezium
(bearings θ, θ+45, θ+135, θ+270, θ a multiple of 45°; cardinal nails at 10 y, intercardinal at 7√2 y).
The four dashes start from the nails' bearings in the order the nails died (3 of 3), the real Ifrit first.

**Titan** (from the landing Geocrush). Earthen Fury 5.43, Rock/Mountain Buster 16.57 / 19.69, Weight of
the Land 21.78 and 24.81 (four puddles each), jumping Geocrush 30.38 (to any cardinal, 14 y), Upheaval 37.91,
bomb boulders 38.28 (pattern below), Rock Throw 44.01, Landslides 46.19 and 50.60, hole boulder 46.28
(burst 52.43), gaols 50.31, Freefire chain +0.36 then ~0.75 s per gaol, Tumults from 54.8 (±0.4, 6
pulls), Weight of the Land 67.7 (two puddles per set in every logged pull), woken Landslides 73.72 and
75.94; Mario Kart: Geocrush 84.68, Rock Throw on a healer 90.11, gaol 96.40, woken Landslides 102.37 and
104.60, Tumults 109.72, Rock/Mountain Buster 117.43 / 121.52 (pull 23). Boulders, Titan landing north at
(0,-14): (±11,11), (±5,5), one of (±5,12), the other being the hole (all 13 pulls). Mario Kart's jump never
reuses the previous cardinal (4 of 4).

Geocrush falloff, from damage vs distance in the log: the landing Geocrush is lethal inside about 16 y
(6.5× HP at 10 y, ≤1.15× at 16-18 y), the jumping one inside about 22 y (2.2× HP at 20-22 y, ≤0.4× beyond 24 y).

## Strategy choices (Elemental, Tuufless)

- Spiny Plume: healers east, ST intercepts Mistral Song, MT drags Garuda west, ST takes the Spiny tether.
- Friction: inside MT/ST/H1/H2/D3/D4, outside D1/D2; D1 then D2 cleanse two stacks each.
- Feather Rain lands where its targets stood at the screech (ActionTimeline 7738, 1.5 s before the rain
  appears): every retail rain is within 0.6 y of a player's position then, and 2-4 y from it at the cast.
- Midruda: south bait, SE stack in the Wicked Wheel / Eye of the Storm ring; each tank blocks its sister
  on her cardinal about 10 y out, where retail's tornadoes spawn (8-10.6 y, every logged pull); MT takes the first sister from
  N anticlockwise, ST from E clockwise.
- Waking Garuda: ST takes the west Mesohigh, D4 the east one, MT baits Slipstreams.
- I1: everyone sprints to the free cardinal.
- Infernal Nails: Ifrit stays central; D3 bottom-left and D4 bottom-right bait their eruptions towards the
  top nails; reverse-Z kill order (bottom-right, bottom-left, top-right, top-left).
- Crimson Cyclone #1: party at the last nail's intercardinal; D3/D4 bait anticlockwise into the stack.
- Crimson Cyclone #2: wait beside the real Ifrit's line, then run anticlockwise opposite it.
- Waking Titan: automarker 1-2-3 on the gaol targets; they wait between the first Landslide lines and step onto
  the waymarks before the gaols land (see "Where the gaols go").
- Woken Titan and Mario Kart: the ST holds Titan, the party steps into the first lines for the second.

Waking Garuda starts from the Thermal Lows Elemental's Friction leaves (ST 2, MT/H1/H2/D3/D4 1).

## Ultimate Predation and Ultimate Suppression

Native copies of upstream's NAUR scenarios (`Uwu/UltimatePredation`, `Uwu/UltimateSuppression`, left
untouched), menu "Ultima". Timeline, spawns and rolls are upstream's. Traces of 2026-12-20 later confirmed both to
within 0.4 s (see `falenas-batch-3.md`). Only the bots changed.

- Predation follows Tuufless's Method 1, the Japanese standard. The bots go to the cardinal diagonally
  opposite Garuda's quadrant and away from Titan, then sidestep along the rim to dodge Ifrit's dash and
  Titan's first Landslides. They come back between the runes, inside Ifrit's afterburn line, on the side
  away from Ultima. The afterburn (`CrimsonCycloneAfterburn`) never kills: the shields and three party
  mitigations it needs are not modelled. Every one of the 128 boss layouts leaves such a spot.
- The rest of Predation follows Tuufless's Pre-Annihilation steps, which upstream's NAUR positions already
  match: D3/D4 bait the Violent Eruptions from the south, the party waits at the north edge for the boulders,
  and the MT stands clockwise of the party for Viscous Aetheroplasm.
- Suppression's NAUR moves already match Tuufless step by step:
  - Tanks start south-west and the others fan along the north-west edge.
  - Light Pillar and Mistral Song players go behind the tanks; the eruption baits finish behind the
    south-east sister.
  - For the Feather Rains, Light Pillar dodges clockwise and everyone else anticlockwise.
  - The party stacks east of the centre while the MT takes Mesohigh.
  The Elemental AI keeps those coordinates.
- Ceruleum Vent is an 8 y circle on Ultima plus Ultima's hitbox, so the bots keep 15 y from Ultima.

## Ultimate Annihilation: corrections of 2026-12-24

- Garuda's shriek (timeline 7738) comes at 22.0 to 22.2 and 39.5 to 39.6 after Annihilation's cast (one second set at 37.4). The sim
  had it 1 s early, inside Mesohigh's animation lock, so players were marked before they could hear it.
- Fitted over 45 sharp sets of all UWU recordings, the feathers mark players about 0.3 s (median) before the log shows the shriek. The sim marks
  at the shriek itself.
- The third orb appears 1.0 s before Crimson Cyclone's cross, whose north-south arm (10 y wide) covers it. The logged main tanks took it 1.6 to
  4.7 s after the cross. The cross hit tanks for 11,000 to 16,000 (they lived) and others for 19,000 to 25,000.
- Searing Wind (14 y) pulses at 26.8, 32.9, 38.9, 44.9 and 50.9. For the last orbs the logged healers mostly stood 9 to 12 y south of the centre, 14 to 24 y from the
  tank. The bot stood at (4, 11), 15.7 y; it now stands at (-2, 11), 16.2 y.

## When bosses can be targeted, and Crimson Cyclone's telegraph (2026-12-24)

- Every jump follows one sequence: untargetable at 0, WarpStart +0.1, new position +2.15, WarpEnd +2.2, targetable again +4.24.
  Titan's jumping Geocrush leaves 2.24 s before its cast, casts from the landing spot, and can be targeted 5.36 s after the cast starts.
- Garuda is away 4.37 s before Mistral Shriek and before Aerial Blast; Ifrit 4.37 s before his second Hellfire and from 4.4 s before
  the four dashes until 7.2 s after the last one starts. Suparna, Chirada and Ifrit's clones are never targetable.
- In Ultima's phase no recorded pull ever makes Garuda, Ifrit or Titan targetable. Ultima itself leaves 7.5 s after Predation,
  Annihilation and Suppression are cast, and returns 27.2, 11.7 and 47.8 s after; in Annihilation it leaves again from 44.3 to 48.6 s.
- Crimson Cyclone (11103) is a 3 s cast, a 44 x 18 y line from Ifrit, with Omen 0: retail draws nothing on the ground. The warning is
  Ifrit standing at the edge and his cast bar. The cross (11104) has no cast time and no omen either.

## Awakening: Aetherially Charged and Woken (2026-12-25)

Measured in five retail traces of 2026-11-27, 2026-11-28 and 2026-12-20 (two hold a clear). Aetherially Charged is status 1528, Woken 1529.

| | Garuda | Ifrit | Titan | Ultima |
| --- | --- | --- | --- | --- |
| A stack comes from | a Super Cyclone from a cleanse of two Thermal Lows (11189); the one-stack 11079 gives none | an Infernal Surge (11096) of a nail | a gaol's sludge (EObj 2009480) reaching him | none |
| Delay | about 0.53 s (0.4 to 0.8) after the action | about 0.5 s (0.25 to 0.85) after the action | first 4.6 to 5.2 s after the sludge appears, then every 3.0 s | |
| Usual times from the pull | 46.5, 61.5, 65, Woken 127.05 | first about 193 to 206, Woken 196 to 216 | Woken 13.6 to 14.2 s after the near sludge | Woken 454 to 478, as its phase starts |
| Line spoken (4 s) | 19304 | 19309 | 19314 | none |
| Woken param | 0 | 0 | 0 | 97 |

- Stacks 1, 2 and 3 have no duration. The fourth charge removes them and gives Woken at the same instant, with ActorControl 62 (0, 1), the
  woken look. Woken has no duration either, and no recording shows it lost. The same actors return in Ultima's phase.
- No boss spawns with either status. A pull whose Garuda got too few two-stack cleanses kept 2 stacks and never woke.
- In all 14 of Titan's awakenings the nearest sludge lay 6.3 to 9.2 y from his centre. Sludge 11.2 y away or more never charged him. A sludge stays on the floor for
  18.0 s (17.6 to 18.2) but fades after 14.8 s. He follows the off tank again about 8.7 s after the near sludge appears, mostly by less than 1.5 y.
- Titan's first woken Weights of the Land start 12.5 to 13.1 s after the near sludge appears, before the fourth charge: he wakes during that cast.
  Woken Titan therefore starts with two charges and the sludge on the floor, not awake.

In the sim, the charges come from the same events. Titan is charged while a sludge reaches him, so an off tank who drags him out in time keeps him asleep, and he then
fires no second Landslide set. In Ultima's phase all four bosses spawn with Woken and its look.

Not shown by any recording: whether a three-stack Super Cyclone counts for Garuda (the sim says yes), the exact reach of the sludge (the sim uses a 5 y radius plus
Titan's hitbox, 9.55 y), and what happens when Titan leaves a sludge and returns (the sim keeps the charges and restarts the 3 s).

### The boulder in the hole

Bury (11113) hits 3 y around a boulder 0.5 to 0.7 s after it appears, with no ground marker. It dealt 21,800 to 35,800 to players with 15,000 to 19,000 HP:
11 of the 90 boulders in the network log of 2026-11-28 caught somebody. The simulator's boulder has the same reach and hits 0.57 s after it appears.

### Titan's tell before a jump

All 40 jumping Geocrushes in the traces of 2026-11-27, 2026-11-28 and 2026-12-20. Times are before the Geocrush cast starts at the landing spot.

| When | What |
| --- | --- |
| about 2.9 to 2.6 s | he starts turning towards his landing spot, whatever he faced before (up to 180 degrees) |
| 2.24 s | untargetable |
| 2.14 s | the jump animation (ActorControl 407, 7737); by now he faces the landing spot within a few degrees |
| 0.1 s | he appears at the landing spot, facing the centre |

He never turned away again before leaving. Only the jumps of Waking Titan and Woken Titan are of this kind.

### The automarker on the gaols

In the network log of 2026-11-28 the party's automarker placed the three signs 0.49 to 0.85 s, 0.67 to 1.16 s and 0.89 to 1.34 s after Rock Throw, always
about 5 s before the gaols. The simulator places all three 0.1 s after it.

### Where the gaols go

Attack 1 takes the waymark on Titan's side, attack 2 waymark 1 in the centre, attack 3 the waymark opposite Titan: B-1-D when he lands
east, D-1-B west, A-1-C north, C-1-A south. Tuufless's index says "`ABCD` and `1`: Titan Gaols", and the Japanese macro puts the smaller number nearer Titan.

In the traces of 2026-11-27 and 2026-12-20, all 13 chains that went off completely kept that order and broke 3, 2, 1. In the six of 2026-12-20, attack 1 stood
0.2 to 1.6 y from its waymark, attack 2 0 to 0.4 y and attack 3 0.1 to 2.5 y, when off then mostly towards the hole. Waymarks 6.7 y apart are inside the
simulator's 7.8 y chain reach, and the far one lies 7.3 y from the hole's boulder, inside its 8.1 y.

Two differences between sources, neither resolved here:

- Tuufless's diagrams draw the three gaols on a slanted line from Titan to the hole, not on the waymarks. The simulator follows the index and the logs.
- The Japanese macro ranks the prisoners D1 > D2 > ST > D3 > D4 > H1 > H2. The simulator numbers them ST, H1, H2, D1, D2, D3, D4. The recorded parties
  numbered them differently again (healers before ranged). With an automarker the number on the head decides, so this was left alone.

### Sludge and players

From the same five traces and the network log of 2026-11-28: 57 sludges, five players caught.

| What | Retail |
| --- | --- |
| Gaol falls, prisoner freed | 1.0 s (0.9 to 1.2) after the gaol's Freefire |
| Sludge appears | about 0.8 s (0.6 to 1.1) after the Freefire, so 0 to 0.6 s before the prisoner is free |
| Starts to harm | 1.65 to 2.2 s after it appears |
| Status | Sludge (287), no duration, while the player stands inside |
| Damage | one tick of 30,018, 30,564 or 30,267 on 16,800 to 19,000 HP, 0.3 to 0.9 s after the status in the three logged ticks. Four of the five died; the fourth death shows no tick line |
| Leaving | the fifth, a freed prisoner, ran out and lost the status 1.6 s after gaining it, without a tick |
| Stops | EObj control 106 (7) 14.5 to 15.0 s after it appears (mean 14.8); the object goes at 18.0 s. Tanks and melee ran over sludges aged 16.1 s and more unharmed |
| Reach | a player 4.4 y from the centre was caught; a living one 5.9 y away was not |

A tick is worth 1.6 to 1.8 times a full health bar, so no healing saves anyone and the sim needs no simplification: the next tick kills, and stepping out before it lifts the
status. Ticks come every 3 s, so the first falls at a random moment up to 3 s after the status. TEA's native puddles share the lethal tick but keep the status after
stepping out. FRU's Sinbound Holy and Light Rampant puddles kill on their own rules.

Not shown: the exact edge between 4.4 and 5.9 y (the sim uses 5 y to the player's centre, UNVERIFIED), and whether an invulnerable tank survives a tick (the sim says yes).
Woken Titan opens with the sludges already on the floor and the party in the centre, where nobody would stand in the real fight, so there they spare players for the first 4 s.

## Primal Roulette

Built 2026-12-23 from one clear (`20261220-144017-duty539.rtrace`, last pull, Garuda first) and checked on 2026-12-24 against a
second (`20261127-162539-duty539.rtrace`, last pull, Titan first): every slot time agrees within 0.15 s. It runs from the second
Ultima to the kill, and the Full Phase now ends with it. Times count from the Ultima cast; "+" counts from the
primal's own Prepare cast (11475 Garuda, 11476 Ifrit, 11477 Titan).

- Ultima hits at 4.87 and needs tank LB3. Aetheric Boom is cast at 11.16 and pushes 10 y from the centre.
- Four tethered orb pairs appear at 17.43 around (±8, ±8). Each orb sits 0.75 y per soaker of the matching
  Annihilation orb from the pair's middle (NW first, then NE, SE, SW), so Elemental's 2-2-1-1 gives 1.5 y and
  0.75 y. They start to close 2.9 s later at 0.6 y/s: the southern pairs meet about 4.5 s and the northern
  ones about 6.2 s after they appear. Touching one bursts it in 8 y and removes its partner. A burst shares about
  50,000 damage: a lone tank lived (19,000), a lone caster died (79,000). An orb bursts as early as 0.77 s after it appears if
  someone stands on it. The two clears took the southern pairs after 0.8 to 1.2 s and the northern ones after 3.8 to 5.3 s.
- Viscous Aetheroplasm goes on three random players at 36.32 and goes off at 49.16, 69.12 and 89.11.
  Its damage (11130, Predation's too) is one hit split evenly. Without mitigation seven players took 8,800 to 9,800 each, about
  62,000 to 69,000 in all, on 17,300 (healers, casters) to 19,300 HP. Five take about 12,400 to 13,700, four 15,500 to 17,200, which
  leaves a full-health healer or caster 100 to 1,800 HP. The sim asks for five. An invulnerable Warrior took it alone every time.
- Prepares at 38.36, 58.51 and 78.63. Garuda: Wicked Wheel +6.28, Wicked Tornado +11.42, Aerial Blast +13.25, screech
  +21.41, Feather Rain +22.86. Ifrit: two clones on neighbouring cardinals dash +6.22, three Eruptions +6.30,
  Hellfire +14.29. Titan: four Weights of the Land each at +4.11, +7.17 and +10.19, Earthen Fury +13.28.
- Ultima leaves at 98.70, returns at (0, -12) at 100.93 and starts filling its gauge at 103.15. 1.5 s later it
  takes ModelState 5 and arena piece 7376536 lights up (state 1). Without the ModelState the sim's Ultima froze. It died 7 to 7.6 s after it started.

UNVERIFIED: the order Ifrit, Garuda, Titan (Tuufless, BossMod), which gets the same slot times; whether the clones ever take
other cardinals than south and east (both clears had these); the push speed. Simplified: the sim always spaces the orbs for 2-2-1-1, and
Ultima falls at the recorded time whatever the party did. Its enrage is not played.

## UNVERIFIED and reference-derived values

- Severities: Slipstream, Feather Rain, Eruption, Weight of the Land, Landslide, Gigastorm, Eye of the
  Storm and Radiant Plume are Lethal as a practice signal; retail single hits are 20-60 % of HP. Searing
  Wind (~97 %), Wicked Tornado and Freefire (up to 2.1×) are close to lethal in retail.
- Damage delays of most new actions, Vulcan Burst / Upheaval push speeds, Rock/Mountain Buster cone width
  (45°), Slipstream/Downburst half-angle (45°, BossMod's 90° cone).
- Mistral Song's exact width: 150° in the sim, retail between 108° and 172°.
- Bubble lifetime beyond the logged 22 s; Satin Plume movement (they follow a target at 1.5 y/s and die
  on the logged times; Thermal Tumult is not modelled).
- Nail, Spiny Plume, gaol (Mario Kart) and Satin Plume deaths are scheduled at logged times; the real ones
  depend on the party's damage. Woken Titan's gaol break at 38.0 s is a choice, not a measurement.
- Which players the Weight of the Land sets target, and that the second Waking set is the other four.
- Titan's arena shrink to 16 y and 12 y (BossMod, open issue C17). The ring EObj (layout 7372736) gets
  PlayBeat (0x19D) 1/2 as the first jumping Geocrush starts and 16/32 at the second, as in retail;
  4/8 resets it at a wipe.
- Waking Titan starts 8 s before the first Weight of the Land: the landing Geocrush, Earthen Fury and
  Rock Buster happen while the arena is still Ifrit's, which the sim can't show.
- Garuda and Ifrit follow their tank (6 y/s, stopping 0.5 y past touching hitboxes) instead of walking to
  the logged spots; the MT bots drag them there. Ifrit picks up his tank at the first Hellfire.
- Incinerate gives its target Fire Resistance Down II (1255, 5 s) after each hit. The ST Provokes Ifrit
  before the first Hellfire and the MT Provokes him back after the third Incinerate (retail +2.5 s); a
  MT who doesn't by the nails dies.
- Searing Wind: the first goes to either healer; the two around the first Crimson Cyclone always go to
  different healers (9 of 9 pulls).
- Director data byte 0 is 64 at zone-in; the Ultima scenarios change it, so the primal phases reset it.
- Infernal Nails: an Eruption gives a nail a stack of Damage Up (1544) and Vulnerability Down (1545), up
  to two, as in retail; their effect on damage is not modelled. Each nail with both stacks charges Ifrit
  0.53 s after its Infernal Surge, and the fourth charge wakes him. With each stack the server resizes the nail (ModelScale row 6, then
  8: 1.5× and 2×), and the sim scales its model the same way.
- Garuda gains Aetherially Charged (1528) whenever someone cleanses two or more Thermal Lows and wakes on
  the fourth (Tuufless). Friction kills anyone who ends it without the stacks Waking Garuda starts from.
- Vulcan Burst knockback is skipped only for Arm's Length / Surecast; shields don't stop it in the sim.
- Real Ifrit dashing first (open issue C16).

## Needs an in-game check

Native visuals: arena EObj states, warp timelines on Garuda/sisters/Ifrit/Titan, the Spiny shield and
gaol sludge EObjs (2002792, 2009480), Satin/Spiny Plume and Infernal Nail models, the blue glow of the
woken Ifrit, omens of Eye of the Storm (donut override) and Mistral Song, Woken statuses.

## Not built

I2 and I3 by request; Ultima's extra attacks when the party does not push it in time after Ultimate Annihilation; and
Titan after Mario Kart's Mountain Buster (centre boulders, three Weights of the Land, more Landslides).
