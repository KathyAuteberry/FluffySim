# Learn Mode: missing, late and wrong hints

2026-12-25. Every native scenario with Learn Mode, every strategy, all eight roles. Worst first: what a player
in that role would get wrong.

How it was checked, all headless:

- **Moves** (6 seeds per role): the bot's path for a role was recorded, then walked again by a player's character with
  Learn Mode on, and every move compared with what was shown. "Spare" is the time left after walking to the circle at
  normal speed from the moment the hint appears; the player still has to react within it.
- **Actions** (3 seeds per role): the same walk with damage and local actions on, pressing only what Learn Mode asks
  for, when it asks. Whoever dies was missing a hint or was asked for too little.

Not covered: UWU and Aloalo (no Learn Mode), DSR P4 Eyes (no Learn Mode, another session's work), settings other than
the defaults except the ones named below, and how anything looks in the game.

## 1. The player dies or wipes the party without having been told

| Where | Who | What happens | Status |
|---|---|---|---|
| DSR Nidhogg, Soul Tethers (91.1 s) | Both tanks | Only an invulnerability survives the tether, and nothing asked for one | Fixed: asked 4.9 s before the hit |
| FRU Apocalypse, jump bait | The baiting tank | No Sprint hint, bait spot shown 2 s ahead with 13 y to run; no invulnerability hint | Sprint and spot: the FRU session's change `nqyqvm`. Invulnerability: fixed, asked 5 s before the hit |
| DMU Limit Cut, invulnerability plans (a setting) | The tank who invulns | Asked 0.7 s before the hit, with no text | Fixed: asked 5 s before |
| TOP Hello, World, loops 1-3 | Remote tether, now and then Local | On the shown path the player brushes a Nisi carrier and picks up a second Nisi, which later kills others. 16 of 24 runs. Bots only take the one they are meant to; a player takes any | Text now says to touch nobody with a Nisi. Decision 1 |
| TOP Program Loop | Anyone waiting | A player takes any tether they cross; bots only their own. 6 of 24 runs ended in a double explosion | Texts now say not to cross a tether. Decision 1 |
| DMU Black Hole, second shared Thunder III (83.9 s) | Both tanks | With tank mitigation checks on, pressing everything asked gives about 35-42%, but the hit needs 60% | Fixed: the secondary is asked for too, and the hit takes 40% |
| DMU Limit Cut, first shared Thunder III (38.6 s) | First tank on Warrior or Dark Knight | Same: Rampart and the short mitigation give about 35%, the hit needs 40%. Reprisal is asked for, but does not count | Fixed: the secondary is asked for too, and Reprisal counts |
| DMU Limit Cut, shared Thunder III with Exdeath near the wall | First tank | After the swap the order to stay clear of Exdeath held the tank at the wall, 1.5 y from the co-tank, and the second hit's 5 y splash killed them | Fixed: the swap is no longer interrupted and ends 10 y from Exdeath |

## 2. Shown too late to act on (spare below 0.4 s)

Fixed by showing the step as "Next" as soon as the fight has given the information:

| Scenario | Steps |
|---|---|
| DMU Graven Image 1 | Final Mystery Magic spot |
| DMU Graven Image 2 | Second safe half, into the puddles |
| DMU Graven Image 3 | Teleport spread |
| DMU Forsaken | All Things Ending baits, gather at A, last bait |
| DMU Limit Cut | D3's bait out and back |
| DMU Elements | Tanks to the middle, both tanks back to the stack, Exdeath to Chaos, second Implosion half, back to the TLB3 spots |
| DMU Trine | Off tank joins the main tank |
| DSR Nidhogg | Baiters back north, party north behind the main tank, line-up for Drachenlance |
| TOP Transition | Inside the first arms |
| TOP Delta | Tether resolve, monitor positions |
| TOP Sigma | Hello, World spots |
| TOP Pantokrator | Stepping out ahead of the flames, rejoining the stack |
| TOP Blue Screen | Every gather, from the moment the markers show |
| TOP Program Loop | First tethers carried out |
| UCoB Adds | D3's Liquid Hell legs, gather for Nael's line |
| UCoB Nael Lines | Recentring Nael for Ravensbeak |

Left, because the fight shows nothing earlier:

| Scenario | Step | Spare |
|---|---|---|
| DMU Graven Image 1 | Before Mystery Magic (30.0 s); tethers appear at 29.9 s | -0.6 s |
| DMU Graven Image 1 | Mystery Magic approach (32.4 s) | 0.39 s |
| DMU Limit Cut | Stack for the Cyclones (17.5 s), depends on where Exdeath stands | -0.34 s |
| DSR Nidhogg | Third towers, waiting for the wheel (59.1 s) | 0 s |
| TOP Delta | Hyper Pulse dodge (36.2 s) | 0.03 s |
| TOP Limitless Synergy | Grab the Bladedance tether | 0.36 s |
| TOP Hello, World | Local steps into the tower | 0.37 s |
| UCoB Nael Lines | Second and third wing dodges | 0.16 s |
| UCoB Adds | Nael's line, first part | 0.28 s |
| UCoB Adds | Healers gathering for Nael's line: shown as soon as they leave the Twisters, still 17 y | 0 s |
| TOP Blue Screen | D3 crossing to the other stack after the second proteans; the strategy's own path only just makes it | about 0 s |

Left, a decision or more work:

| Scenario | Step | Spare |
|---|---|---|
| DSR Sanctity 2 | First two moves at 0.1 s and 1.6 s; the run starts with 17-24 y to go. Decision 4 | -2.45 s, -0.68 s |
| FRU Crystallize Time, Mana | Tanks to the recording arms (40.6 s): up to 18 y in 1.9 s. Bots miss it too | -1.05 s |
| FRU Crystallize Time | Sprint north (25.9 s; Sprint is asked for in time) | -0.17 s |
| FRU Crystallize Time | Regroup after Aero, second hourglasses, Unholy Darkness, third and last Tidal Light, rewind spot. The routes are known earlier, but showing them ahead needs the route code to answer without moving anyone | 0.33-0.39 s |

## 3. Wrong or unclear

- **UCoB Adds, D3 after Liquid Hell and the gather before Nael's line:** marked "wrong place" even for a player who did
  exactly as told, because the time allowed was shorter than the walk. Fixed: such short legs are no longer graded.
- **No text of their own**, only the automatic title and position: UCoB Adds and Nael Lines, FRU Crystallize Time, TEA
  Wormhole and the tank swap after the second spears. Fixed: every step to stand on now has its own text.
- **Sprint is only written in the panel.** The owner likes it there: no icon in the arena.
- **Buttons to press stayed on screen** until their deadline after the press, and DMU Elements asked for the
  invulnerability until 0.3 s after the hit. Fixed: they go away once pressed or too late.

## 4. Short warnings that still work (listed only)

- DMU Black Hole: tank mitigation 1.7-2.5 s ahead. TEA: second Provoke 2.9 s ahead (others get 5 s).
- Spare of 0.4-0.8 s: DMU Black Hole Implosion (117.0 s) and corners (147.0 s), most of FRU Crystallize Time,
  DSR Sanctity 2 meteors, TEA Incinerating Heat.

## 5. Decisions for the owner

1. **Hello, World and Program Loop:** keep strict pick-ups for players, or only let them take the Nisi or tether meant
   for them, as bots do?
2. **Black Hole, second shared Thunder III:** decided 2026-12-25, eased to Limit Cut's 40%.
3. **Reprisal:** decided 2026-12-25, follow Kitten: it counts and is asked for where Kitten asks, but is never needed.
   See `dmu-tank-mitigation.md`.
4. **Sanctity 2:** start players at their quadrant, start later, or leave it?
5. **Own texts** for the steps in section 3? Answered: yes, done.
6. **Sprint icon** in the arena beside the circle? Answered: no. Invulnerability reminders show with the mitigations to press.

No pause was added, moved or removed.
