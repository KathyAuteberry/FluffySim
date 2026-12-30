# FluffySim 4.2.1.0 — release prepared

## Added

- **Play with friends who use the browser.** [FluffySim Web](https://play.fluffysim.net) plays Futures Rewritten and Dancing Mad without the plugin, and its players can join your multiplayer sessions. Fights the browser version doesn't have are greyed out in the host's list.
- **Chat in multiplayer.** Everyone in a session can write to each other in the **FluffySim Chat** window, in the inn and during a run. Nothing you write there goes into the game's own chat. You can mute someone for yourself.

## Changed

- **Everyone in a session needs the same version.** If someone has an older one, FluffySim now says who has to update.
- **FRU P5 Paradise Regained.** Bots wait around Pandora and move one mechanic at a time, the way each strategy describes it, instead of stacking in the first tower early.
- **FRU P5 Full Phase.** Pandora speaks and hits the tank between mechanics, and faces her main tank as in the real fight.
- **FRU Darklit Dragonsong and Crystallize Time** go on through Edge of Oblivion.
- **DMU Limit Cut.** You start on the opening stack. Exdeath stays at the edge for all four Thunder IIIs, and Learn Mode shows tanks which way to face before it asks for tank LB3.
- **DMU Elements.** Exdeath's tank now moves the way raiders do: Exdeath goes all the way to the edge, the tank waits on his inner side until Thunder III is cast, takes the busters between Exdeath and the middle, then runs through Chaos to the melee spot and joins H1, H2 and ST clockwise during the Implosion. Exdeath no longer walks off before his busters are done.
- **Player names** in multiplayer can be as long as the game's own, and no longer.

## Fixed

- **A frozen game after entering a fight.** For some players the game's clock stopped, so nothing moved and leaving closed the game. FluffySim now keeps it running.
- **FRU Mirror, Mirror and Diamond Dust** no longer stop with "Native mirror setup incomplete" while the game is still hiding the boss.
- **FRU Mirror, Mirror.** With Elemental, everyone lines up left to right at every mirror. Pair stacks can fall on DPS too.
- **FRU Fall of Faith.** The tethered player is held in the air inside the bubble until the image charges.
- **FRU Apocalypse at 30 fps or lower.** Bots no longer run out of the arena after Darkest Dance.
- **FRU details.** Fall of Faith's images appear before their tethers, Light Rampant's puddles fade, Thin Ice has no countdown, the Apocalypse boss teleports back to the middle, and Ultimate Relativity leaves its debuffs.
- **DMU P1.** Kefka turns the way he does in the real fight, and a passed Double-Trouble Trap shows a moment after the burst. In Graven Image 1, Learn Mode's tower circles are as big as the space you can stand in.
- **DMU Black Hole.** The last Blizzard III freezes whoever stands still, so bots keep running and Learn Mode tells you to. Each spent crust is followed by an Earthquake.
- **DMU Forsaken Null.** Black holes kill on touch.
- **DMU Celestriad.** The same tower no longer lights up twice in a row.
- **DMU timings.** Kefka Says' true-or-lie marks and Beyond Death, Forsaken's facing after All Things Ending, and when Chaos and Exdeath become targetable. Maddening Orchestra tells each tank which last hit is theirs.
- **UCoB.** Heavensfall, Grand Octet, P4 Adds and P5 match newly recorded pulls.
- **Multiplayer guests** see the markers on characters, and can follow the host from one duty straight into another.
- **Dropped connections in multiplayer.** After a short break, a debuff that has run out no longer comes back, and a boss line shows who says it.

## Known issues

- Pause, Learn Mode and JESUS TAKE THE WHEEL don't work in multiplayer.
- Playing with friends in the browser is new. If something looks different on the two sides, please report it with both players' view.

# FluffySim 4.2.0.0 — release prepared

**There is a secret feature in FluffySim, and Kath is looking for testers.** If you'd like to help, please reach out to Kath directly.

## Added

- **Multiplayer.** Practice together with up to seven friends, with bots in the empty seats. Open `/fluffysim` in an inn, pick **Multiplayer**, press **Host** and send your friends the code. There is nothing to set up: sessions run on FluffySim's own server in Japan, `mp.fluffysim.net`. Everyone needs the same version of FluffySim, and scenarios that don't support multiplayer yet are greyed out in a session. The user guide has the details.
- **TEA with the Elemental strategy.** Every TEA scenario from Living Liquid to Perfect Alexander can now be played with Elemental as well as Mana, and Living Liquid now runs to its end, with the dolls fed.
- **DMU P1 with the Elemental Megabin strategy.** Graven Image 1, 2 and 3 can be played with Megabin as well as Yan Flash.
- **UCoB Seventh Umbral Era and P5 Golden Bahamut.** Golden Bahamut has a Full Phase and separate Exaflares practice. P4 Adds now runs to its end.
- **UWU Primal Roulette.** It has its own scenario and also ends the P4 Full Phase.
- **UWU Titan Gaols.** You can choose to be one of the gaoled players in Waking Titan. The sludge a gaol leaves behind now kills anyone who stays in it.
- **Learn Mode explains more.** FRU Crystallize Time, TEA Wormhole, UCoB Adds and Nael's lines now tell you what to do and why. TOP Oversampled Wave Cannon teaches which way to face with a monitor.

## Changed

- **Your multiplayer server is reset once.** Everyone starts 4.2.0 on the FluffySim Default Server, and any server address or password saved earlier is cleared. If you run your own server, choose **Custom server** in Settings and enter its address again.
- **All your cooldowns are ready at every start.** Every Start and Restart now resets all of them, so healers and damage dealers can practise their mitigation on every pull too. Before, only the tanks' defensive cooldowns, Sprint and knockback immunity came back. Your real cooldowns return when you leave.
- **Smaller circles in Learn Mode.** The circles that show where to stand now cover only the part of the floor that is safe.
- **Learn Mode warns earlier.** Moves that used to appear at the last moment in DSR, DMU, TOP and UCoB are now shown ahead of time. Reminders for mitigations and invulnerabilities disappear once you have pressed the button.
- **FRU Apocalypse.** The arena shows the game's own lights instead of drawn ones. Learn Mode guides whoever baits the jump: when to sprint, when to turn towards the bait side, and when to run out.
- **DSR P2 starts with you in place.** You begin on the ring around the centre, so Strength of the Ward 1 and 2 and Sanctity of the Ward 1 no longer wait three seconds. Sanctity of the Ward 2 waits 1.5 seconds.
- **DSR bots react like people.** Their reaction times now differ between Easy and Hard.
- **DSR P3 Nidhogg tanks.** Learn Mode asks the tanks to use their invulnerabilities on the Soul Tethers, and the main tank stays north-west until the four towers.
- **DMU Black Hole.** Shared Thunder III needs less mitigation, and the tanks' cooldowns follow the plan on Kitten.
- **TOP Oversampled Wave Cannon.** Monitors get Bind 1–3 and everyone else Attack 1–5.
- **TOP bots and tethers.** Bots take back a stolen tether in time and keep clear of other players' tethers and Nisis.
- **JESUS TAKE THE WHEEL is chosen in the inn.** You can't switch to or from it inside an arena any more, because your own character could stay in the party. Press **Leave** first.
- **Buttons stay in place.** Start or Restart always comes first and Stop second, so you can click without looking.
- **Music starts where the fight is.** Each scenario starts its track at the point the real fight has reached, on every restart.
- **God Mode stops a lost run.** If the whole party would have been knocked out, the run stops five seconds later.

## Fixed

- **Party list in JESUS TAKE THE WHEEL.** The game's own party list was hidden while you watched the bots, so you couldn't see their debuffs.
- **DSR P4 Eyes.** The soul circles follow their players, and the right group lines up as D4, ST, H2, D3.
- **DSR P3 Nidhogg.** The main tank side-steps Drachenlance instead of leaving melee range.
- **FRU bosses.** The Oracle leaps instead of teleporting, and the Spirit Taker in Crystallize Time lands just short of its target.
- **FRU timing.** The knockback of Darkest Dance in Apocalypse and the clock over players in Ultimate Relativity follow the real fight. In Diamond Dust, bots are knocked back at the same moment as you.
- **FRU P2.** Diamond Dust's puddles leave more room, and Light Rampant's bots react at a human speed.
- **DMU Trine.** Bots set off for their first spot a little earlier, so the second wave no longer clips them.
- **UWU Ultimate Annihilation.** The cross that Crimson Cyclone leaves is there now.
- **UWU bosses.** They can't be targeted while they are away, and Titan turns to his landing spot before he jumps.
- **UCoB trios.** Puddles, cones and the run in Grand Octet match the real fight.
- **TOP debuff choice.** You can pick your own debuff when practising alone too, not only as a multiplayer host.
- **Another Aloalo Island.** In Ketuduke's Roar and Fluke Gale, the bubble and the bind sometimes never caught anyone, depending on your frame rate.

## Known issues

- Multiplayer has been played by one group so far. Dropping out and rejoining in the middle of a run, very long sessions and several full groups at once are little tested.
- Pause, Learn Mode and JESUS TAKE THE WHEEL don't work in multiplayer.
- The new Elemental strategies and the new UCoB and UWU scenarios are in alpha.

## Internal

- `/fluffysim replay <scenario>` plays a scenario with bots and a fixed camera, for recordings.
- The multiplayer server's container image is published when its code changes.

# FluffySim 4.0.6.0 — release prepared

## Added

- **UCoB P4 Adds.** A new "P4 Adds › Full Phase" runs both rotations of Twintania and Nael with Tuufless's Elemental strategy: Liquid Hell, Hatches and Twisters, Nael's four P4 lines (in Learn Mode too), Megaflare and the tank swap. The second rotation's tank busters and Megaflare are not in any recording yet, so their timing may still change.
- **UCoB Tenstrike Trio and Grand Octet.** Both are back, rebuilt from new recordings of the real fight. Grand Octet uses tank LB3 for the Megaflare stack, as in Tuufless's guide.

## Changed

- **UCoB Fellruin Trio.** The three bosses can take any of the Neurolinks, and Nael and Twintania leave when they do in the real fight.
- **Head markers are the game's own.** Every native scenario, including the FRU Crystallize Time numbers, now places the game's party signs instead of drawn markers, so they follow the character's head like in the real fight. In multiplayer, peers see them through the existing sign relay.
- **DMU Thunder III plan.** The Thunder III plan in the Black Hole and Limit Cut settings fits inside the main window.

## Fixed

- **UWU Ultimate Annihilation as the first run.** Started straight after entering from the inn, Annihilation showed no arena floor and looked as if the bosses did nothing; it only worked after another Ultima scenario had run. It now sets up its own arena.

## Internal

- `/fluffysim dump <scenario> [strat]` and `/fluffysim record start|stop` capture what the client shows (objects, casts, statuses, tethers, effects, loaded files and arena snapshots) for FluffySimWeb. They only observe and send nothing.
- The relay accepts browser connections from origins named with `--allow-origin`; connections from the plugin are unchanged.

# FluffySim 4.0.5.0 — release prepared

## Added

- **Upstream AnoMech 0.5.3.0.** New upstream scenarios: DSR P5 Wrath of the Heavens (NA – Standard) and Death of the Heavens (NA – NAUR), P6 Wroth Flames (NA – Automarker) and P7 Exaflare's Edge (NA – Standard), under the "(upstream)" duty. Upstream also adds a setting to stop a run from restarting itself after a failure.
- **UCoB Nael's quotes in Learn Mode.** The run pauses on each of Nael's quotes in Lines 1–3 and explains which word names which attack, in the order they come.

## Changed

- **UWU Woken Titan.** The off tank stacks with the party for both sets of Weight of the Land, as in Tuufless's guide, instead of standing apart in front of Titan.
- **UWU Ultimate Annihilation.** The main tank starts on Ultima. The forced Provoke at the start, its announcement and the death for missing it are gone: the swap happens before Annihilation.

## Fixed

- **UWU scenarios stopping at the start.** In 4.0.4.0, most native UWU scenarios, including Woken Titan and every Ultima scenario, stopped as soon as they started: the arena did not load, bots wandered and no attacks came out.

# FluffySim 4.0.4.0 — release prepared

## Added

- **Upstream AnoMech 0.5.2.0.** New upstream scenarios: DSR P3 Nidhogg (NA – Westhogg, EU – Easthogg), TEA Limit Cut (NA – 1256) and Wormhole (NA – NAUR), and UWU Titan Gaols (NA – Zeal (The Balance)) and Ultimate Annihilation (NA – NAUR). They sit under the "(upstream)" duties, beside the native TEA and UWU scenarios. The upstream FRU scenarios also get the upstream Mana – Standard strategy, and upstream TOP Delta and Sigma get Elemental – Tuufless.
- **Run status in the collapsed title bar.** While the main window is collapsed, the title bar shows how the run is going, so you can see it without expanding the window.
- **Run results.** When a run ends, the main window says whether you cleared it, cleared it with mistakes, failed or stopped it, and a tooltip lists what went wrong.

## Changed

- **Main window.** The window has a fixed size and scrolls when the content does not fit. A long scenario title is cut short rather than widening the window. Restart collapses the window, the same as Start.
- **FRU waymarks follow the strategy.** Picking an Elemental strategy places the Elemental waymarks (1 NW, 2 NE, 3 SE, 4 SW); Mana keeps its own. Elemental Ultimate Relativity places no markers, because it uses a priority.
- **Another Aloalo Island follows plain game8.** Fluke Gale, Fluke Typhoon, Symmetric Surge and Dartboard now follow game8 rather than the replay contributor's static.

## Fixed

- **FRU Crystallize Time, red Ice with nobody north.** The lone red Ice waits just north of her waymark, presses Sprint early and runs north as soon as the dragon cleanses her, instead of setting off early.
- **FRU Crystallize Time, the Fragment of Fate's hitbox.** The Fragment now has a hitbox of about 3.5 yalms, measured from retail hits, so an attack that only clips its edge breaks it.
- **FRU Crystallize Time Learn Mode.** The run pauses for your debuffs only, not again for Return.
- **UWU Garuda.** Midruda and Waking Garuda start with the three Aetherially Charged stacks Friction gives her.

## Known issues

- The run results, the new title-bar status and the Crystallize Time red Ice route have not been tested in game.
- Some Aloalo positions still differ from game8 and wait for an in-game check: Trick Reload, the balloon Trapshooting spread, the Spatial Tactics two-stack and Pinwheel's chain side.

## Internal

- 4.0.3.0 was tagged but never published: the release package left out the Japanese documentation that the English documentation links to.

# FluffySim 4.0.2.0 — release prepared

## Added

- **Learn Mode pauses when your debuffs are handed out.** The run stops a moment after your new debuffs appear, so you can read them before you have to act, and the Learn panel has its own Resume button. On by default; turn it off under the Learn mode button.
  - Dancing Mad Black Hole pauses once, when the debuffs land; Kefka Says pauses at each hand-out.
- **Learn Mode slow motion.** An option under the Learn mode button, off by default: the game slows to half speed, easing in and out, around the moments you have to move. Everything slows together, you included, so it buys thinking time rather than reach. Kefka Says and Black Hole pick their own moments: getting out from under Kefka, the Thunder III clearance, Damning Edict, Implosion and the towers.
- **Music pauses with the run.** Any pause, by hand or by Learn Mode, holds the music; resuming carries on from the same spot.
- **Tank mitigation hints in Dancing Mad Limit Cut and Black Hole.** Learn Mode asks each tank for Rampart, Reprisal, a short mitigation and their 40% cooldown at the shared Thunder III sets, timed from retail clears, and for LB3 before Limit Cut's Cyclones.
- **Dancing Mad Limit Cut plays its second shared Thunder III.** Limit Cut has two shared sets 17 seconds apart, so a well-timed Rampart covers both. The scenario now runs through the second set: Exdeath is taken east, everyone else waits in the middle and the tanks swap again.

## Changed

- **TOP Limitless Synergy.** Laser Shower keeps its full 60-second cast bar from the game; once Cosmo Memory has landed, the rest of the bar is fast-forwarded at 4x.

## Fixed

- **Dancing Mad Limit Cut Learn Mode.** The Headwind/Tailwind facing appears 3 seconds before Vacuum Wave and goes with it, and both tanks open in the stack under Chaos with everyone else.

## Known issues

- Slow motion and fast-forward are solo-only: a multiplayer run never changes speed, so multiplayer Limitless Synergy waits out the whole Laser Shower bar.
- Learn Mode's pauses and slow motion in Kefka Says and Black Hole, and the new Limit Cut tank hints, have not been tested in game. Which tank presses Reprisal in the shared Thunder III sets is our guess.

# FluffySim 4.0.1.0 — release prepared

## Added

- **Learn Mode.** A third mode beside Practice and JESUS TAKE THE WHEEL. You play your own seat while the strategy tells you what to do next: a ring on the ground shows where to go, with a timer ring that closes as the deadline nears; an arrow shows where to walk, round any hazards on the way; and a panel shows the instruction, the fight's timeline and, where it helps, a table of your own debuffs and what they mean. Each step is graded on time, late, wrong place or failed. A clean clear ends in confetti.
  - Gazes show an eye on the ring with the way to face; "stand still" and "keep moving" debuffs show their own icon.
  - Actions the strategy wants you to press (invulns, mitigation) appear as large icons with a countdown, warned ahead.
  - Forsaken's tower and standing spots get rings a quarter of the usual size, because they are that precise; the Past/Future baits keep the usual rings.
  - Available in DMU Graven Image 1–3, Forsaken, Trine, Elements, Limit Cut, Black Hole and Kefka Says; UCoB Nael Lines 1–3; TEA Wormhole; DSR Sanctity of the Ward 2 and Dive from Grace; FRU Ultimate Relativity, Apocalypse, Crystallize Time and Fulgent Blade; TOP Program Loop, Pantokrator, Party Synergy, Limitless Synergy, P3 Transition, Hello World, Oversampled Wave Cannon, Blue Screen and Delta, Sigma and Omega.
- **The Unending Coil of Bahamut (Ultimate), Elemental alpha.** FluffySim Native scenarios from Twintania to the Bahamut Prime trios, built from 19 retail pulls: Twintania follows her tank between Neurolinks, Nael lands her Raven Dive short of her target as in retail, and Nael's lines, Liquid Hell, Twisters and the trios follow the recorded layouts.
- **TOP P5 and P6, Elemental.** Delta, Sigma and Omega, and P6 Exasquares and Wave Cannon 2, are now FluffySim Native with the Elemental strategy.
- **FRU P4 and P5, native.** Crystallize Time, Fulgent Blade and Paradise Regained are FluffySim Native with Mana and Elemental strategies. The upstream FRU duty keeps its own versions.
- **Multiplayer for native UCoB and UWU.** All native UCoB and UWU scenarios accept multiplayer sessions.

## Changed

- **Main window.** Practice, Learn and JESUS TAKE THE WHEEL are now buttons, as are Easy and Hard bots. The build appears in the title bar.
- **Dancing Mad Flare.** Flare is one tankbuster per tank, and Chaotic Flare is the tank stack.
- **DSR P5 meteors.** The meteors get the time they have in game.

## Fixed

- **UWU Woken Titan.** The party stacks north-west of Titan, reading Titan as north, for the woken Weights of the Land. The gaoled healer waits on waymark 1 in the centre, and the gaol breaks early enough for them to get out of the Landslides. The bots now step out of every Landslide set by watching where Titan faces.
- **FRU Crystallize Time.** Red Ice sprints north for its dragon when nobody else is north.
- **FRU Elemental Light Rampant and Darklit.** The bots follow the macro's melee-west lineup.

## Known issues

- Most Learn Modes have had little or no testing in game; the newest (Elements, Limit Cut, Ultimate Relativity and Apocalypse) have had none.
- Native UCoB is an alpha: Tenstrike Trio and Grand Octet are left out until there are recordings of them.
- In Woken Titan, the gather spot and when the gaol breaks follow the owner's request and one retail pull, not a measured average.

## Internal

- 4.0.0.0 was tagged but never published: the publish check still listed native scenarios under their names from before the folder refactor.

# FluffySim 3.5.2.0 — release prepared

## Added

- **Futures Rewritten, Elemental strategies.** Fall of Faith, Diamond Dust, Mirror, Mirror, Light Rampant, Ultimate Relativity, Apocalypse and Darklit Dragonsong now offer the Elemental party finder strategy (Kanabin, Evansith) beside Mana's. Fall of Faith is verified and all of P2 is playable; P3 and P4 are alphas.
- **Dancing Mad P4 and P5, Mana alpha.** Kefka Says, Ultima Repeater, Flood, Maddening Orchestra, Celestriad and Exaflares are now FluffySim Native scenarios timed to a retail clear. P5 also has a Full Phase.
- **Dancing Mad P5 Forsaken Null.** Practise the black-hole dodge before the enrage. The bots follow Yan Flash, stepping clockwise on each stack marker. The run ends when Forsaken Null's cast bar fills.
- **UWU Ultimate Annihilation, Elemental alpha.** Built from seven retail pulls. A Full Phase plays Ultimate Predation, Annihilation and Suppression in a row.
- **DSR P7, one Edge at a time.** Exaflare's, Akh Morn's, Gigaflare's and Morn Afah's Edge each have their own entry. Morn Afah's Edge now plays out its towers instead of ending the run.
- **TEA mechanics in the scenario list.** Alexander Prime is split into Inception and Wormhole; Perfect Alexander adds Fate Calibration α, Fate Calibration β and Exatrines. They replace the Practice dropdown.

## Changed

- **One format for strategy names.** Every strategy reads data centre – author or strategy (details). Your saved strategy choices reset once.
- **Full Phase.** The run through a whole last phase is now always called Full Phase and comes first in its phase.
- **Dancing Mad waymarks.** The Yan Flash preset now uses the 13.5 y markers.
- **Main window.** A scenario is always selected, and the window can no longer shrink until the scenario list is unusable.

## Fixed

- **Dancing Mad P3 Black Hole.** After the first tether, its holder takes the black hole right beside them instead of running across the arena. Exdeath also holds the centre, as in retail.
- **DSR P7 tanks.** After Exaflare's Edge the tank bots run around the side, so Trinity no longer hits the player baiting in the middle.
- **TEA Wormhole music.** Two layers of the track no longer play at once.

## Known issues

- Dancing Mad P4 and P5 and most of the FRU Elemental P3 and P4 bots have had little or no testing in game. Forsaken Null has had none.
- In Forsaken Null, the size of the black holes and how many players the stack needs are estimates.
- In UWU Ultimate Annihilation, a main tank who doesn't Provoke Ultima dies; we don't know that retail does this, and the off tank's Shirk doesn't count as a swap.
- Which layer of the TEA Wormhole music retail plays there is unconfirmed.

# FluffySim 3.5.1.0 — release prepared

## Changed

- **Dancing Mad P1–P3 checked against a retail clear.** Every boss cast from Graven Image 1 to Black Hole's Stomp-a-Mole now matches a retail clear within a third of a second, including the parts of Limit Cut and Black Hole that still used upstream's timings. No timing needed to change, and Black Hole moves from alpha to playable.

## Fixed

- **Chaos stays put in Black Hole.** As in retail, Chaos now holds the centre of the arena for the whole of Black Hole and only turns to face its tank, instead of being dragged across the arena by the Chaos tank on every dodge. Damning Edict and Implosion now come from the centre, which leaves the party room to dodge them. The Chaos tank bot stays close to Chaos throughout, including the Implosion dodge and both Look upon Me and Despairs.

## Known issues

- Where the bots put Exdeath for Limit Cut's Thunder III is still our own extrapolation; retail parties carry it to the east side.

# FluffySim 3.5.0.0 — release prepared

## Added

- **The Weapon's Refrain (Ultimate), Elemental alpha.** A new FluffySim Native UWU duty follows Tuufless's translation of the Elemental guide, from the opening to Ultimate Suppression: Friction (from the pull, through Spiny Plume), Midruda and Waking Garuda; the Ifrit Dash intermission; Ifrit from Infernal Nails through both Crimson Cyclones, so the second Cyclone follows the nails you saw; Waking Titan and Woken Titan (through Mario Kart); then Ultimate Predation and Ultimate Suppression. Garuda to Titan is built from 23 retail pulls. Ultimate Predation and Ultimate Suppression are copies of upstream's scenarios with Elemental positions and keep upstream's timings until retail logs cover them. The duty is listed under FluffySim Native; upstream's NAUR scenarios are now listed as The Weapon's Refrain (upstream).
  - Garuda and Ifrit follow their tank, so the main tank drags them to the guide's spots and keeps them there.
  - An Infernal Nail hit by an Eruption gains a stack of Damage Up and Vulnerability Down and grows, to 1.5× and then 2×. Each nail with both stacks gives Ifrit a stack of Aetherially Charged as it bursts, and the fourth wakes him.
  - Incinerate leaves the ST with Fire Resistance Down II. After the third, the MT has to Provoke Ifrit back; a MT who doesn't dies when the nails appear.
  - Feather Rain lands where you stood when Garuda or her sisters screech, as in retail, so you can dodge it.
  - In Midruda each tank blocks its sister on her own cardinal, and the party spreads away from both tornadoes.
  - Garuda gains a stack of Aetherially Charged whenever a player cleanses two or more Thermal Lows, and wakes on the fourth. Friction fails if you end it with the wrong number of Thermal Low stacks.
  - In Waking Titan the bots step out of the Landslides wherever the MT aims Titan; the gaoled ones are safe from the second.
  - Titan's arena visibly shrinks at each jumping Geocrush. Waking Titan starts at Titan's first Weight of the Land, since his landing happens while the arena is still Ifrit's.
- **Another Aloalo Island (normal), game8 alpha.** The first criterion dungeon, played as a four-player light party with three bots. It covers Ketuduke's six mechanics, Lala's five and four of Statice's five, timed from two retail runs recorded with the Duty Recorder. The bots follow game8's Japanese guides, and each boss plays the duty's music. All three bosses are listed under one FluffySim Native header.
- **Light party seats.** Four-player duties seat a tank, a healer and two DPS (T, H, D1, D2); you take the seat for your job, and JESUS TAKE THE WHEEL works with the light party too, showing only the four bots in the party list.

## Changed

- **JESUS TAKE THE WHEEL in every scenario.** Every scenario with a strategy for the bots can now be watched, not only the validated ones. In upstream's Dancing Mad P2 Forsaken, All Things Ending now aims at the watched seat, since there is no player to aim at.
- **Upstream duties are labelled.** Upstream's Dancing Mad, The Omega Protocol and Futures Rewritten are listed with "(upstream)", like The Weapon's Refrain, so they can't be mistaken for the FluffySim Native ones.
- **Scrollable duty list.** When the duties don't fit, the list scrolls instead of stretching the main window to its full length.
- **Japanese seat names.** Seats are now labelled MT, ST, H1, H2 and D1–D4, as on Japanese Data Centres, instead of OT, M1, M2, R1 and R2.
- **DSR P3–P7 verified.** Our first retail recordings of DSR P3–P7 (18 pulls, through Morn Afah's Edge) confirmed the boss timings, debuffs, cast positions and hit sizes in all five phases, so they are now marked verified. Three timings changed to match retail:
  - The P4 rescue's Shockwaves now hit 27 times every 1.07 s, from about a second later than before, until just before Pierce.
  - In P5 Death of the Heavens the eye now appears 14 seconds earlier, as in retail.
  - In P6, Boiling and Freezing now turn into Pyretic and Deep Freeze one second earlier, 11 seconds after the breaths, so you have to stop moving sooner.
- **Dancing Mad P3 Elements and Limit Cut are playable.** Only Black Hole remains an alpha.

## Fixed

- **Time of day.** A duty with a fixed time of day in the game now shows it, as a real zone-in does. Your own time override comes back when you leave. If the game's clock can't be read or set, the duty simply keeps the current time: entering and leaving the duty, and the packet filter, carry on unaffected.
- **UWU arena between scenarios.** Starting a Garuda, Ifrit or Titan scenario after an Ultima one restores the duty's starting arena instead of keeping Ultima's floor, and an Ultima scenario after Titan no longer keeps his shrunken arena's edge.

## Known issues

- UWU and Aloalo are alphas and nobody has played them in game yet. UWU's Mistral Song shape, the real Ifrit dashing first and Titan's arena shrink follow the best available sources but are unconfirmed. Ultimate Predation's afterburn never kills, because the mitigation it needs isn't modelled.
- UWU and Aloalo don't support multiplayer yet.
- Not yet included: UWU's intermissions after Titan, Ultimate Annihilation and Primal Roulette, and Statice's Beguiling Glitter with the last Trick Reload.
- The DSR timing changes above are not yet checked in game.

## Internal

- `tools/replay_decode.py` turns a Duty Recorder replay into an event timeline: casts, headmarkers, tethers, map effects, spawns, positions, hits and debuffs.
- Duty exports can pick a room's entrance barrier in multi-arena duties.
- A zone or scenario declares its party layout; seats outside it stay empty and are disabled in the multiplayer Party panel.
- The safety tests cover the time-of-day pin: it restores the earlier clock override, and a failing clock still returns you to the inn with the packet filter down.
- Another Aloalo Island's territory is reviewed for the safety tests' list of zones the sim may load.

# FluffySim 3.4.11.0 — release prepared

## Added

- **Time to walk in before the fight starts.** Limit Cut and the four DSR P2 scenarios (Strength of the Ward 1 and 2, Sanctity of the Ward 1 and 2) now give you three seconds before anything happens, so you can reach your opening spot. In Limit Cut the bosses already stand at their spot, so the tank can walk to them before they start following anyone; in DSR P2 the arena stays empty until the fight begins. The start message in chat says when the fight begins.

## Changed

- **Limit Cut timed to retail.** Limit Cut now follows our first retail pull that reached it. The clone appearances, the charges, Chaos landing after Umbra Smash, the Cyclones and Aetherlink were up to a quarter of a second off. Chaos now waits where it lands for about two and a half seconds before turning back to its tank. Events after the Thunder III that follows the charges still use upstream's timings.
- **Limit Cut Thunder III asks for realistic mitigation.** Its first hit now passes on Rampart and two short mitigations instead of needing a 40% cooldown on top. A tank can also take the second hit on Rampart and a 40% cooldown, where it used to need an invulnerability. Black Hole's Thunder III sets are unchanged.

## Known issues

- P3 is still an alpha. Elements matched the same retail pull closely, but its bot spots and wind knockback distances are still estimates. Black Hole and the end of Limit Cut keep upstream's timings.

## Internal

- CI runs the scenario test suite split across three Linux jobs, and releases reuse that run instead of repeating it.
- Scenarios can declare a lead-in (`IScenario.LeadInSeconds`, with `RunLeadIn` for what already stands in the arena). The event clock holds at zero during it, so fight timings stay as written.

# FluffySim 3.4.10.0 — release prepared

## Changed

- **Elements boss positions.** Once the Epic and Fated Heroes are assigned, the tanks hold both bosses in the middle. When the crystals appear, they wait about two seconds before dragging the bosses to their edges, instead of reacting to crystals nobody can see yet.
- **Limit Cut needs a tank LB3.** The Cyclones after Vacuum Wave now kill the party unless a tank LB3 covers them. The party stacks tightly before Vacuum Wave, so everyone lands together for the Cyclones.
- **Black Hole follows Yan's tethers and Stomp-a-Mole.** With Kefka as north, Attack 1 now pulls the first tether counter-clockwise; the second set stays clockwise, Attack 1 first. Stomp-a-Mole now starts with everyone in the middle.

## Fixed

- **ISSIS invulns are enforced.** In Elements the Exdeath tank must invuln the Thunder III buster, and in Black Hole (and in Limit Cut, if chosen) the tank a Thunder III plan names must invuln its set. Missing the invuln now fails the run, whatever the mitigation setting. Bot tanks press theirs in time. Swapping which tank holds Chaos in Black Hole moves the invuln with the boss.

# FluffySim 3.4.9.0 — release prepared

## Added

- **Dancing Mad P3: Elements** (Mana "Yan", alpha). Runs from Definition of Insanity to the second elements' Cyclones, built from three retail pulls. The crystal layout is random (any of eight), and the bots play Yan Flash's TLB3 method on spots set by the wind and water crystals. The Chaos tank pulls Chaos to the edge facing the middle; the Exdeath tank invulns the Thunder III buster. Ultima Blaster and Vacuum Wave are not included yet. Supports multiplayer.
- **Dancing Mad P3: Limit Cut** (Mana, alpha). A native copy of the upstream scenario with multiplayer and JESUS TAKE THE WHEEL. Thunder III defaults to a shared buster, main tank first.
- **Dancing Mad P3: Black Hole** (Mana "Selfmark", alpha). A native copy of the upstream scenario with multiplayer and JESUS TAKE THE WHEEL. Beams follow self-markers: first in each line presses Attack (1–3), second Bind (1–3), third Ignore (1–2). Thunder III defaults to an off-tank invuln for the first set and a shared buster, main tank first, for the second. Needs a full party.
- **Choose who tanks Chaos.** Every P3 scenario has a Tanks setting: main tank on Exdeath and off-tank on Chaos (default), or the reverse.

## Fixed

- **Trine main tank spot.** The main tank now steps out from Kefka square to the first side of the centre triangle counter-clockwise from north-west.

## Known issues

- P3 is an alpha. The Elements bot spots were read off Yan Flash's figures, and its wind knockback distances, Cyclone delay and Longitudinal Implosion are estimates. Limit Cut and Black Hole keep upstream's timings, not yet checked against retail.

## Internal

- The RaidTrace reader accepts the format 3 captures written by tracer 0.4.0.0.

# FluffySim 3.4.8.0 — release prepared

## Added

- **Supported encounters page.** A new [supported encounters](../user-guide/SUPPORTED-ENCOUNTERS.md) page lists every Ultimate's major mechanics by phase, with their Elemental and Mana status (verified, playable or not implemented) and where to find each one in the menu. Every missing mechanic links to a fight data form, already filled in. The user guide now points to it.

## Fixed

- **Crystallize Time matches retail.** FRU P4 Crystallize Time is now checked against 60 retail sequences; nearly all of its timeline already matched. The dragon heads now start moving 0.1 s earlier and fly slightly slower, as in retail. Before, they ran about a yalm ahead by the end of their path. Morn Afah now starts and lands about 0.75 s earlier.

# FluffySim 3.4.7.0 — release prepared

## Added

- **Dancing Mad P2: Trine** (Mana "Yan", beta). Built from three retail pulls: three waves of Trine, Wings of Destruction, the tankbusters on the closest and farthest player, and Ultimate Embrace. The bots play Yan Flash's current strat, the same as Elemental since 2026-11-19. The party takes the first safe triangle clockwise from north, and the tanks the first counter-clockwise from north-west. The main tank turns toward Kefka so the two busters never clip. Supports multiplayer.
- **The Omega Protocol P4: Blue Screen** (Elemental, beta). Built from three retail pulls. You can force who gets each wave's stack marker. The scenario ends when Omega casts Blue Screen: the DPS check is not simulated. Supports multiplayer.

## Changed

- **No headgear on the party.** Simulated party members no longer wear hats, so each seat's hair and ears stay visible.

## Fixed

- **Forsaken matches retail.** Dancing Mad P2 Forsaken is now checked against ten retail pulls; its tower, debuff and End timings already matched. The clones now land just short of the player they hit and face them, as in retail. All Things Ending now aims at a random party member instead of always at you. Each player's hidden stack, AoE or cone status now follows their marker. Two Yan bot spots moved slightly deeper to stay clear of the clones' new positions.
- **Oversampled Wave Cannon positions.** In TOP P3, the bot positions now follow four retail pulls instead of the guide's diagram.

## Known issues

- Trine: retail showed a different burst pattern in each of three pulls, so which triangles burst in which wave is random. The telegraph and wing animations have not been checked in game yet.

# FluffySim 3.4.6.0 — release prepared

## Changed

- **Catgirl party.** Solo bots and every multiplayer seat now appear as female Miqo'te, each with a distinct look, instead of Lalafell. Your own character is unchanged.

## Fixed

- **Local markers in multiplayer.** Every player now sees the markers the host's run places, including the Dancing Mad Forsaken self-marks. Before, they showed only on the host's screen.
- **Apocalypse overlay in multiplayer.** The local light and trail overlay in FRU P3 Apocalypse now works for every player, not just the host.

# FluffySim 3.4.5.0 — release prepared

## Added

- **The Omega Protocol P1 to P3** (Elemental, beta). Seven native scenarios: Program Loop, Pantokrator, Party Synergy, Limitless Synergy, the P3 transition, Hello World and Oversampled Wave Cannon. They are built from retail combat logs and support multiplayer. Oversampled Wave Cannon rests on a single retail sample, so its timing and positions are provisional.
- **Choose your number.** Program Loop and Pantokrator can now set your number from the solo scenario settings.
- **Pantokrator adjusting pairs.** Each numbered pair can be forced to adjust sides or stay put.

## Fixed

- **Zone-in arena flash.** Every FRU phase now settles on the right arena in under 0.1 s, instead of showing other arenas for a second or more.

## Known issues

- The Omega Protocol P1 still shows a short arena flash at zone-in. P2 and P3 entries have not been checked for it yet.

# FluffySim 3.4.4.0 — release prepared

## Added

- **Dancing Mad P2: Forsaken** (Mana "Yan"). The party lines up in four columns of partners south of Kefka and uses the P1 waymarks. After the third tower, the tower group self-marks with Chain 1/2 (cone) or Ignore 1/2 (AoE) at random: 1s take the left tower and 2s the right one in the last set. Timings and positions are provisional until retail logs are available. Supports multiplayer; the self-marks show only on the host's screen.

## Fixed

- **Instant attacks land on time.** In Dragonsong's Reprise and Dancing Mad, attacks that retail fires without a cast bar now play their animation and show their damage at the hit, instead of 0.3 s after it.
- **One hit animation per cast.** Dragonsong Heavensblaze, Pure of Heart, the Death of the Heavens Faith Unmoving and Steep in Rage no longer play their effect twice. Who is hit is now decided when the cast bar ends.
- **Spear of the Fury.** In Dragonsong P1 the cast now starts just before Pure of Heart, as in retail, instead of at the moment of the hit. In the Haurchefant rescue the spear lands 1.9 s later than before, so the tank limit break window is longer by the same amount.
- FRU Fall of Faith cast bars now run 8.7 s instead of 9 s, matching retail.
- Entering a FRU arena no longer shows every arena variant until the entrance barrier opens.

## Internal

- Every scenario action, status and NPC name ID is now checked against the game's data sheets by the test suite.
- Geometry and bot-positioning helpers that were copied between TEA, Dragonsong, Dancing Mad and FRU scenarios are shared.
- The unused Dragonsong arena diagnostic scenario was removed.
- A cast-time audit against retail logs was added to the repository's verification notes.

# FluffySim 3.4.3.0 — release prepared

3.4.2.0 was tagged but never published; this release carries all of its changes.

## Improved

- **FRU music.** Every FRU phase now plays the fight's own arrangement, switching where retail does (including the intermission and the P4 and P5 transitions), and each scenario joins its track at the point retail would be playing when the mechanic starts.
- **FRU arenas.** Zone entry and every phase now set the arena from one snapshot, as retail does. Ultimate Relativity enters and leaves time-stop itself, so Apocalypse now plays on the normal P3 floor. Hourglass sand follows each wave, Light Rampant and Darklit Dragonsong towers light up as players step in, and Pandora's Box shows its arena transitions.
- Darklit Dragonsong marks both Dark Water targets with the stack marker as the cast starts.
- Small FRU timing corrections of 0.3 s or less in Diamond Dust, Light Rampant, Ultimate Relativity, Apocalypse, Darklit Dragonsong and the Pandora sequence.
- Contribution guide and issue templates for bug reports and fight data.

## Fixed

- Diamond Dust no longer cancels a few seconds in with "Native actor setup incomplete": Oracle's Reflection now loads its model while hidden.
- Entering an arena no longer shows every phase's arena for a second or two before the right one appears.
- FRU Paradise Regained Wings Dark and Light now cover 225° (the wing's half plus 45° past the facing) instead of 240°.
- Dancing Mad Revolting Ruin III is now a 120° cone instead of 90°, matching what retail hits and misses.
- The upstream FRU zone hides the P2 platform at zone entry and shows it only in P2.
- The release archive includes the FRU retail audit that the documentation links to.

# FluffySim 3.4.1.0 — release prepared

## Fixed

- **Dancing Mad (Ultimate) P1, Graven Image 3.** Tele-portent paddles now behave as recorded in retail: a paddle carries its rider 6 y from its centre (it was 6.5 y), fires a moment after the rider steps on, and binds them for 1 s; a rider who lands on the next paddle is carried again when the bind ends. A confused rider whose chain ends now waits 1.6 s after the bind instead of 2 s before the chase resumes.
- TEA P2 Brute Justice and Cruise Chaser: the bots now keep clear of the ice puddle at its grown size from the moment it drops, so an ice dropped a little short no longer gives a bot Frostbite at the west Nisi pass spot.

# FluffySim 3.4.0.0 — release prepared

## Added

- **Dancing Mad (Ultimate) P1, Mana beta.** A new FluffySim Native Dancing Mad duty adds three entries that follow Yan Flash's strategy. Graven Image 1 covers the Revolting Ruin III tank swap, Mystery Magic, the Pulse Wave knockback, Wave Cannon towers and Double Trouble Trap. Graven Image 2 covers the second tank swap, Gravitas puddles, Vitrophyre knockbacks, half-room cleaves and the Gravity soak. Graven Image 3 covers Tele-portents, the confused teleport chase and the Ave Maria / Indolent Will gaze. Each entry starts from the recorded state left by the previous one and switches to its own phase music.
- Tank swaps grade the incoming tank's Provoke against the tankbuster cast bar as on time, early, late or missing. A missing or early Provoke fails the run. Tank stance is not required.
- Graven Image 1 and 2 support multiplayer. All three support role selection and JESUS TAKE THE WHEEL spectator practice.

## Fixed

- A human tank's local Provoke now registers in the TEA Living Liquid, Alexander Prime and Perfect Alexander tank swaps, which previously responded only to bot Provokes.
- Safety test hook history formats its times with the invariant culture, so the suite passes on non-English system locales.

## Beta feedback

- Graven Image 3 is solo-only for now. When the player is confused, each paddle carries them along their own chain. The chase pauses briefly at the end of a chain; that pause and the exact teleport distance were never observed in recordings and are approximations.
- Timings, positions and knockbacks were taken from combat logs and Duty Recorder captures. Community beta testing will help confirm native animations, markers, omen timing and the strategy details where guides disagree.

# FluffySim 3.3.1.0 — release prepared

## Added

- **The Epic of Alexander (Ultimate), Mana beta.** Six practice entries cover Living Liquid with Doll Skip, 1211 Limit Cut, Brute Justice and Cruise Chaser, fixed Temporal Stasis, Alexander Prime with fixed 3/4 Wormhole, and Perfect Alexander. All six support role selection and eight-bot spectator practice.
- **DSR Dragon-king Thordan practice** with Elemental assignments, Exaflares, Akh Morn, Gigaflares, and enrage. Thordan tracks the player holding aggro and locks the facing used for Exaflares and towers at cast start.

## Improved

- The sidebar groups duties under always-visible FluffySim Native and Upstream headings. Each group lists duties newest first by FFXIV release order.
- TEA playback corrections cover the opening Living Liquid and Hand cleaves, outward-facing Limit Cut baits, Mana's south-side Alexander Prime opener, and sustained back-and-forth bot movement for Ordained Motion. Inception flames choose the nearest living player on each bait.
- DSR Gigaflare markers appear in sequence. Exaflare death messages include the distance to the explosion center and its hit radius.
- Documentation is organized under `docs`, with a dedicated TEA evidence and timing ledger.

## Fixed

- The TEA P2 off-tank starts the Spin Crusher dodge on schedule when Nisi routes cross.
- Release archives include the tracked upstream audit, so the documentation index works from a clean checkout.

## Beta feedback

- Mana assignments were cross-checked against the strategy guides and supplied combat logs and Duty Recorder captures. Community beta testing will help verify native animations, markers, and omen timing. Practice damage and some presentation timings are approximations.

# FluffySim 3.2.2.0 — release prepared

## Fixed

- FRU continuous P5 practice now lets the remaining Fulgent Blade exalines finish during the transition into Paradise Regained, preserving their effects and collision checks.
- FRU Paradise Lost now uses the recorded 21.2-second helper cast bar. Enabling terminal enrage resolves the lethal strike 0.3 seconds earlier, at the intended practice time.
- Practice entry now keeps its safety hold through later Teleport or Return casts that share an earlier cast's completion state, waiting for the pending zone change or a full timeout after the last observed cast.

## Verification and practice limitations

- Compared the FRU clear's combat log and native Duty Recorder capture with the simulation, including both Paradise cycles, Polarizing Strikes, Pandora's Box and all three Fulgent sequences. Added regressions for late exalines, helper cleanup and the terminal enrage bar/time.
- The corrected overlap and cast bar have headless coverage; their native rendering has not yet been retested in game. The clear interrupts enrage, so it does not establish the lethal damage delay. Boss HP and the final DPS race remain outside the practice model.

# FluffySim 3.2.1.0 — release prepared

## Fixed

- Auto Restart now rolls a fresh seed for each run when the Seed field is blank, including runs started after entering an arena. An explicitly entered seed continues to repeat the same pattern.

# FluffySim 3.2.0.0 — release prepared

## Added

- **Simulated Ping (RTT)** in Settings: optional local practice latency from 0–300 ms, saved between sessions and disabled by default. Changes apply on the next run or Restart.
- Movement and facing snapshots use an estimated server view delayed by half the configured RTT. Local action effects, including Provoke and mitigation, use the same outgoing delay. At 150 ms RTT, that means approximately 75 ms of added receipt delay; your controls remain immediate and the encounter timeline stays unchanged.
- Available in inn and title-screen offline practice. The seven bots, JESUS TAKE THE WHEEL and multiplayer are unaffected.

## Fixed

- DSR Dive from Grace numbered statuses now clear at their own dives instead of remaining until the end of the sequence. Dive placement, damage, tower timing and bot routes are unchanged.

## Verification and practice limitations

- Reviewed fresh FRU and DSR combat logs and native recordings, including FRU P5 and DSR P3. Existing Fulgent strip omen delay and P3 Geirskogul cast/omen timing match the recorded fields; no speculative encounter timing changes were made.
- The new latency model is experimental and has not yet been verified in game. It approximates outgoing movement and action receipt, without reproducing server ticks, incoming presentation delay, jitter or latency-dependent animation lock. Use a fixed simulation speed when comparing deadlines.

# FluffySim 3.1.1.0 — release prepared

## Fixed

- Minor fixes to scenario AI and practice behavior.

# FluffySim 3.1.0.0 — release prepared

## Added

- **JESUS TAKE THE WHEEL**: watch your selected role perform any currently selectable FRU or DSR practice scenario automatically. All eight simulated party members use the existing bot AI and normal mechanic/failure rules, with the native camera following the watched actor and mouse camera control retained.
- Uses the existing Role selector, including job-based Auto selection. Pause/Resume, Restart and Leave remain available in both inn and title-screen offline practice. This mode is local-only; it does not automate the real player's server actions.

## Improved

- DSR P3 Easthogg now randomizes initial West/South/East claims within valid Elemental configurations instead of assigning them by party order. Arrow overrides, role restrictions and forced assignments remain intact; fixed seeds reproduce assignments.
- Spectator coverage includes all 28 selectable FRU/DSR entries and 30 strategies, including continuous practice. Bot tank swaps show a simulated Provoke, and strict Paradise practice requires actual simulated tank invulnerability actions and statuses across both continuous stages. Existing LB3 actions consume the shared gauge and apply their normal protection.

## Fixed

- Spectator party presentation now uses the watched bot in the existing self slot, with the other seven bots filling the remaining slots. Shared party data and native HUD membership show all eight simulated roles without the parked real player displacing D4; the real player actor remains intact.
- Leaving spectator mode stops queued actions, casts, movement and steering before camera restoration, including while paused.

Thanks to Yura Ri and Izulle for the spectator-mode request and to the community for native testing. Existing incomplete-scenario labels and practice approximations still apply. Multiplayer participants should use matching plugin builds.

# FluffySim 3.0.3.0 — release prepared

## Fixed

- Offline practice now initializes native recast haste correctly, fixing normal Paladin weaponskills and other ordinary GCD actions being reduced to 1.5 seconds. Permanent Monk and Ninja attack-speed traits follow the simulated level; legitimate shorter actions and active speed effects retain their native recasts. Inn-mode recasts and native cooldown restoration are preserved.
- DSR Dive from Grace now plays the native Nidhogg clone dive and landing presentation for Dark High Jump, Dark Spineshatter Dive and Dark Elusive Jump across all three numbered waves. The visible landing cue accompanies the position/facing snapshot, before the later tower appears.
- P3 clone Geirskogul line warnings now appear only during the final 0.7 seconds of their casts, preserving their original bait selection, locked direction and damage timing in both Dive from Grace and the later four-tower sequence.
- Wrath bots now route around the actual snapshotted Twister locations during their clockwise dodge, preserving the original bait timing and subsequent spread assignments. Human-controlled players remain responsible for their own movement.

## Improved

- Integrates AnoMech upstream revision `250b9539`, including default TLS relays, relay group discovery, ping/server status and host selection, while preserving FluffySim's packet isolation and native state-restoration safeguards.

Native retesting confirmed the clone dive animation. A brief stationary clone flash may remain just before the dive starts. Multiplayer participants should use matching plugin builds.

# FluffySim 3.0.2.0 — release prepared

## Fixed

- FRU Darklit Dragonsong now shows native overhead Dark Water indicators on both assigned players, including bots, with cleanup on resolution, Restart and Leave.
- FRU Crystallize Time now calculates Hallowed Wings damage by actual hit order, including Magic Vulnerability Up, active mitigation, shields and remaining HP. The full simulated Mana party-support plan covers both Wings; correctly positioned DPS and healers do not need extra personal mitigation. The reported D3 fourth-to-third hit order no longer causes an automatic vulnerability death, while genuinely lethal damage and mechanic failures remain punishable.
- DSR Wrath and Death of the Heavens now show Vedrfolnir's Twisting Dive cast in the native Enemy List while preserving the dragon's untargetability and existing attack timing.
- Both P5 tankbuster sequences accept local human Provoke during Heavenly Heel without requiring tank stance. MT takes Heavenly Heel and a valid ST swap controls all three Ascalon's Might hits; missed swaps, cleave positioning and mitigation requirements remain meaningful.
- Wrath's former Skyward Leap and Spiral Pierce targets now follow a clockwise Twister dodge relative to the white dragon, starting after their attacks resolve and continuing into their spreads. Human-controlled assignments retain responsibility for their own movement.

## Improved

- Integrates upstream multiplayer improvements for action, cast, interruption and auto-attack presentation; remote walking and jumps; spawn appearance; status-source retention; shared limit-break gauge; and party result marks.
- Improves peer startup ordering, connection-lag handling and delayed Black Hole tether acquisition.
- Registers upstream duty text before zone loading, preserving FluffySim's native environment readiness, FRU arena setup and JP Mana/Elemental defaults.

Thanks to Adodo [DOZY] and the community testers for the reports and native retesting. Damage budgets and some presentation remain simulation approximations. Multiplayer participants should use matching plugin builds.

# FluffySim 3.0.1.0 — release prepared

## Fixed

- FRU Paradise Regained now uses the correct Mana DPS tower assignments: D1/D2 cross to the far tower that was just cleaved, while D3/D4 take the near tower. Both wing orders, rotating tower patterns and continuous P5 use the corrected assignment; H1/H2 retain the first tower.
- DSR Wroth Flames now follows the primary Elemental L-shaped dodge: three horizontal Akh Morn drops, then an inward curve for the fourth, mirrored for the safe side and Sable Price pattern.
- Wroth Flames now assigns all eight players local-only automarkers using the existing practice marker renderer. Purple spreads use Attack 1–4 West; Bind 1/2 form the inner East stack pair, and Ignore 1/2 form the East-wall pair. Bots follow those marker identities while encounter debuffs remain randomized.
- Wroth markers clear on completion, failure, Restart and Leave. Overlapping Flames stacks now enforce Fire Resistance Down, while persistent puddles, bleed punishment and the quick Mortal Vow handoff remain intact.

## Verification and practice limitations

- Added deterministic tower occupancy/recipient checks, complete mirrored Wroth clears, all 420 valid marker configurations, and human movement checks with reaction delay and position slack. Thanks to Adodo [DOZY] for reporting the strategy discrepancies.
- Wroth event timings and puddle exposure behavior remain provisional. Native marker rendering and movement readability still need in-game confirmation; headless clears do not replace those client checks.

# FluffySim 3.0.0.0 — release prepared

## Added

- Seven new Dragonsong's Reprise practice entries: The Holy See, Dive from Grace, Eyes with Haurchefant rescue, Wrath and Death of the Heavens, and both Double Dragons halves. DSR now has eleven entries in phase order; Dragonking Thordan is not included.
- Elemental assignments and seven-bot choreography across the new phases, with role selection, Easy/Hard movement and mechanic-specific practice preferences, including P5 assignment selection.
- Native DSR actors, phase environments and readiness-gated initialization for inn and title-screen offline practice.

## Improved

- Existing P2 drills retain their measured timelines and Elemental assignments with improved native presentation and lifecycle handling.
- Nidhogg choreography, Eyes orb handoffs and North-relative Mirage Dive swaps, scenario feedback and event-level orb diagnostics.
- Central local practice cooldown restoration for supported defensive actions, tank invulnerability, anti-knockback and relevant interrupts, with restoration on exit.
- Short chronological DSR menu names and repeated-entry/retry reliability.

## Fixed

- Invisible P1/P5 bosses and incorrect P4 story NPC appearances.
- P1 Faith Unmoving displacement, distance-based Playstation chain breaks, artificial Dimension floor warnings and the Pure of Heart prison pull.
- P4 duplicate orb hits, support interception and delayed handoffs that left blue orbs uncollected; rescue now physically carries the party into Planar Prison before enforcing its boundary.
- Both P5 Heavenly Heel/Ascalon's Might sequences use conventional MT → ST swaps with simulation-local Provoke and damage checks on actual recipients.
- P6 Akh Morn puddle exposure no longer kills correctly moving players immediately; lingering remains lethal.

## Branding and documentation

- New FluffySim artwork, with a 512×512 plugin icon and 64×64 title-screen icon.
- Rewritten player-facing README with custom-repository installation, current encounter coverage, offline setup and troubleshooting.

Native testing confirmed the preceding DSR repairs, including the complete Eyes orb sequence. The final P4 prison-pull correction still needs native confirmation. Some effects, damage budgets and timing remain approximations; leave simulations cleanly before normal play.

# FluffySim 2.2.0.0 — release prepared

## More Futures Rewritten practice

- Adds Mana Diamond Dust and Mirror, Mirror to the standard FRU practice menu,
  including Banish III pairs/spreads, role assignments and seven strategy-aware bots.
- Expands Crystallize Time with Mana/Nukemaru movement, dragon catches, cleansing,
  Tidal Light, Return, Spirit Taker, Hallowed Wings and the ending sequence.
- Gives the four blue Wyrmfang players unique local 1–4 cleansing markers, ordered
  East to West. Bots follow their numbered assignments and avoid other players' puddles.
- Corrects tank crossings and outer-edge Return recording positions while preserving
  the later spreads and knockbacks.
- Adds Mana Fulgent Blade with its Akh Morn follow-up, Paradise Regained,
  standalone Polarizing Strikes, Pandora's Box and continuous P5 sequence practice.
- Corrects Paradise wing-facing, tank/tether handling and rotating tower formations,
  and keeps Mirror supports on their proper flanks while DPS adjust for reflections.

## Smoother local practice

- Defaults new configurations to JP region and Mana strategy, with Mana listed first;
  saved explicit strategy choices remain respected.
- Adds optional Crystallize Time tank-mitigation checks, disabled by default. Strict
  practice uses an approximate mitigation model and restores supported local tank
  defensive recasts at Start/Restart, without changing server cooldowns.
- Improves native P2/P5 arena and actor initialization, helper casts, and shared P4
  Crystal of Fate presentation. Startup diagnostics identify missing native dependencies.
- Strengthens Pause, Restart and Leave cleanup, deterministic bot/failure regressions
  and packet-isolation checks. Extensive stress tests remain available separately from
  the bounded routine suite. Existing FRU and DSR drills are preserved.

## Practice limitations

- Some CT/P5 timings and damage models remain inferred or inherited rather than
  combat-log measured. Strict mitigation is a training approximation.
- Continuous P5 practice joins mechanic fragments; a full threat table, DPS/enrage
  damage race and exact retail transitions are not simulated. Diamond Dust bot slides
  are simulated locally; human Thin Ice behavior and native presentation depend on
  the game client.

# FluffySim 2.1.3.0 — release prepared

## DSR Sanctity tower fixes

- Replaces the immediate wipe on a failed first-wave tower with the separate Eternal
  Conviction punishment, released at T+14.15 with HP loss about 0.22 seconds later.
- Preserves the T+11.75 soak check. Entering after that check cannot undo a missed tower;
  the later punishment does not extend the entry deadline.
- Keeps failed tower helpers alive for the punishment and cancels pending failures on
  Stop/Restart. Adds regressions for late entry, Pause, failure timing and cleanup.
- Includes Eternal Conviction in the combat-log analyzer so future timing audits retain
  failed-tower punishment separately from tower soak effects.
- Raises both Sanctity tower pillars from height scale 1 to 6 while keeping their radius
  unchanged. The separate height feature retains native omen ownership and cleanup.

# FluffySim 2.1.2.0 — release prepared

## DSR Sanctity meteor routes

- Makes meteor bots weave and stagger their movement on short and forced-cursed routes,
  adding travel distance around Fire/Ice edges and pausing between comet drops.
- Spaces drops around the other runner's starting position while retaining the opposite
  N/S second-wave tower assignments and the existing forced-cursed practice selector.
- Checks all 810 tower patterns on Easy and Hard, including both meteor runners' capture
  positions, stop intervals, puddle clearance and tower completion.
- Native movement appearance and stagger pacing still require in-game verification.

# FluffySim 2.1.1.0 — release prepared

## Upstream integration

- Integrates AnoMech 0.5.1.0 through `6aec4a59`, retaining upstream attribution,
  published history and both staged FluffySim feature branches.
- Adds multiplayer session-stream recovery after dropped links and corrects peer clock
  synchronization. Mechanic result marks now come from a helper so they do not interrupt
  the player's cast.
- Keeps peer status sources stable after their caster despawns, avoiding repeated
  removal and reapplication of persistent statuses.
- Adds TOP Party Synergy LPDU and UMAD Forsaken Yan, with Yan's sixth-tower movement
  delayed until peers can read its markers.
- Adds a separate Futures Rewritten (Upstream) scenario group with Light Rampant,
  Ultimate Relativity, Apocalypse, Darklit Dragonsong, Crystallize Time, Fulgent Blade
  and Paradise Regained. All nine existing FluffySim scenarios remain available with
  their saved identities; Diamond Dust remains shelved.
- Preserves native appearance support for custom DSR/FRU actors while adding upstream
  spawn equipment, customization, statuses and model state/scale. Crystallize Time's
  per-frame movement checks that the practice instance is active.
- Native rendering, new mechanics and multiplayer recovery still require in-client testing.

## Practice settings and commands

- Streamlines DSR and FRU practice labels and settings, removing obsolete Fall of Faith
  and Darklit overlay controls while retaining native mechanic presentation.
- Removes the obsolete `arena-p3` and `arena-dsr-p2` diagnostic entry subcommands.

# FluffySim 2.1.0.0 — release prepared

## DSR Sanctity Meteors reconstruction

- Reconstructs Meteor impact timing and geometry from real combat-log evidence, with
  corrected outer/inner towers, fixed Fire positions, pair-baited Ice and native knight placement.
- Brings the seven paired comet releases forward to their observed cadence and separates
  comet appearance from impact. Updates bot routes, Sprint, tower deadlines and knockback
  alignment while preserving all 810 supported tower patterns and Easy/Hard practice.
- Keeps tower presentation visible through its soak resolution. Separates puddle
  object presence from danger so the knockback path is traversable before the objects disappear.
- Adds repeatable, sanitized encounter analysis, source-event references and regression coverage
  for geometry, sequence, pause, delayed initialization and Stop/Restart.
- Renders both Meteor tower waves using the game’s native Conviction omen AVFX, resolved from
  each action’s Omen data and explicitly owned through resolution and cleanup. The obsolete projected tower
  overlay and diagnostic switches have been removed.
- Sends first-wave CW/CCW tower bots along curved diagonal routes after the ice drop,
  skirting fire puddles and reaching their towers before the soak snapshot.
- Native tower appearance/scale, Ice primary-target category and Fire/Ice hazard frames still
  require client testing. Native particle animation can continue during Pause even while logical
  ownership freezes. See docs/encounters/dsr-sanctity-meteors-evidence.md.

## Development workflow

- Documents feature bookmarks, successor integration changes and separate release preparation
  while preserving published Jujutsu ancestry. Publication remains a separate owner action.

# FluffySim 2.0.2.0 — release prepared

## Offline plugin compatibility

- Fixes the offline-entry crash when Discord Chat Bridge is enabled. FluffySim temporarily
  unloads Bridge before entering offline practice and reloads it after returning to the
  title screen. Bridge itself is unchanged; plugins that were already disabled stay disabled.
- Refuses offline entry if an incompatible plugin cannot be suspended, and attempts to restore
  suspended plugins if startup fails. Restoration failures are reported with manual recovery
  instructions. Discord Chat Bridge is the first entry in the incompatible-plugin list.
- Offline entry with Discord Chat Bridge enabled has been verified in game.

## Release pipeline

- Runs tag-triggered scenario tests in optimized Debug builds to shorten release validation.
  These artifacts use separate output and intermediate directories, preserving the ordinary
  Debug and safety-test builds.

# FluffySim 2.0.1.0 — release prepared

## Upstream integration

- Integrates AnoMech through `d576199a` (PR #56), retaining original upstream and Evernow
  attribution and the published 2.0.0.0 ancestry.
- Incorporates upstream's host-driven multiplayer packet recording/replay, reset handling,
  deterministic targeting improvements, named scenario layout IDs and refreshed game-data snapshot.
- Reconciles multiplayer preparation with FluffySim's native arena-readiness gate and local
  visibility/cooldown controls. Buffered and live host packets share an explicit peer-run guard.
  Native multiplayer remains experimental and needs in-client validation.

## Mechanic and test fixes

- Matches the three knights' late dash telegraphs in DSR Strength of the Ward Part 1 to
  native recordings: the omen starts 5.0 seconds into the cast, about one second before
  the dash effect. Action animations, timing and lethal hit detection are unchanged.
  Native appearance still needs playtesting.
- Fixes defensive-practice UI assertions on systems that format decimals with a comma, and
  reports scenario failures before secondary observation failures.
- Reduces Fall of Faith's repeated full simulations by 24× while retaining all 16 element patterns,
  all four-role target sets and every role/tether position; the inexpensive model checks still
  cover all 1,680 ordered assignments.
- Push/PR checks use optimized Debug builds. The simulation tests advance a fake clock;
  they do not wait for mechanics to run in real time.
- Extends entry-lifecycle and safety architecture checks for multiplayer preparation and
  the new native wrappers. Local development and validation remain Debug-only.

All nine existing FRU/DSR scenarios remain available. Diamond Dust remains shelved;
Sanctity of the Ward Part 2 and title-screen offline mode remain experimental.

# FluffySim 2.0.0.0 — release prepared

FluffySim 2.0 brings Evernow's title-screen offline simulator, packet-filter safety work
and client-state restoration into the FRU/DSR practice environment. This is a major runtime
integration over 1.2, with follow-up repairs for native arenas, actors, party UI and timing.
The release pipeline is supporting infrastructure, not the reason for the major version.

## Title-screen offline practice

- Start a local inn from the title screen without establishing a live game-server session.
  Select a locally saved character, appearance and equipment; optional hotbar, HUD and
  keybind imports are applied to the offline client state.
- Connection and file guards are checked before offline state changes and during the session.
  Unexpected login attempts or loss of required isolation trigger a safety stop. Offline
  choices and diagnostics are stored separately from the source character configuration.
- The existing nine FRU Mana / DSR Elemental scenarios use the same mechanics and practice
  controls in the offline inn. Load FluffySim before using its title-screen entry; see
  [installation and offline usage](https://github.com/KathyAuteberry/FluffySim/blob/v2.0.0.0/INSTALLATION.md).

## Packet filtering and lifecycle safety

- Integrates Evernow's offline, firewall/test and consistency branches while preserving their
  original authored history and AnoMech attribution.
- Verifies filtering before virtual-zone changes and checks it throughout the stay. Through
  the hooked send path, only the detected heartbeat is allowed; gameplay and unreadable
  packets are dropped, without a deferred queue to replay after leaving.
- Leaving blocks new input, clears queued/ground-target actions and local auto-attack state,
  restores the inn and position, and verifies native restoration before lowering filtering.
  Unsafe unload or failed restoration stops the client rather than continuing unprotected.
- Adopts the upstream session lifecycle and packet-backed actor, party, status and enemy-HUD
  handling instead of maintaining a parallel legacy runtime.

## Cooldowns, actions and Pause

- Adds whole-session preservation of all 80 recast groups and both action-sequence counters,
  restoring their pre-entry state with real elapsed time accounted for on exit.
- Retains 1.2's scoped native defensive practice: normal hotbar invulnerability and
  anti-knockback practice reset only the applicable actions. Unrelated cooldowns are not
  automatically cleared. The low-level `/fluffysim antikb` fallback remains available.
- Adapts Pause to the new actor/session lifecycle, retaining frozen simulation poses,
  movement, status durations and owned defensive cooldowns. Resume refreshes the owned
  presentation without cleansing debuffs or granting a fresh defensive window.

## FRU/DSR native integration repairs

- Restores recorded entrance-object bindings so native arena barriers open correctly.
  Party spawning and phase setup wait for native layout readiness; phase changes invalidate
  obsolete callbacks and presentation holds.
- Repairs offline bot representation visibility for FluffySim-owned actors while preserving
  native culling, delayed model loading and Show Simulated Party, including during Pause.
- Restores lost native party membership and uses current native territory data when rebuilding
  the eight-member roster.
- Resets the authoritative run scheduler at every scenario start. Waiting in the instance
  before starting no longer shortens Sanctity Meteors tower windows or offsets bot deadlines;
  the recorded mechanic timings and assignments remain unchanged.
- Replaces competing offline DSR scenery holds with a bounded native weather-manager
  transition per ready layout generation and checks actual P2 object activation afterward.
- Aligns offline spawn and roster identities using the existing reserved virtual IDs, then
  publishes all eight actor associations and names to the native party HUD data used by
  consumers such as DelvUI. No authenticated server identities or party traffic are fabricated.
- Improves optional Offline Trace with bounded environment/identity diagnostics, the exact
  active file path, archive location and a working Flush control.

## Release and compatibility

- Preserves all nine scenarios, Mana/Elemental strategies, seven simulated companions,
  Easy/Hard bots, God Mode, visibility controls, Pause/Resume, BGM and local ability practice.
  Diamond Dust remains experimental and unregistered.
- Adds tag-driven tests, an isolated CI Release build, validated packaging and publication,
  followed by a conflict-aware update of the separate custom-plugin repository. GitHub
  release notes come from this reviewed changelog entry.
- FluffySim remains the public plugin identity; AnoMech source namespaces, scenario IDs and
  relay protocol identity remain compatible. Existing FluffySim settings are retained.

## Validation and remaining client checks

The prepared integrated runtime passed 13,668 plugin tests, 44 relay tests and 305 safety
checks per modeled hook backend; three Windows-native hook tests are skipped on Linux.
These are separate suites, not additive evidence of native-client correctness.

The user confirmed offline FRU, visible offline bots, arena movement, inn-based scenarios
and the Meteors clock repair during integration. The latest cold offline DSR P2 scenery
and eight-name native/DelvUI publication repairs still need in-game confirmation. Offline
mode remains experimental; third-party plugin assumptions and native Windows/Wine behavior
are not fully covered by headless tests. Isolation improvements are not an account-safety
guarantee. Leave the simulator and wait for restoration before unloading or reloading.
See [integration details](https://github.com/KathyAuteberry/FluffySim/blob/v2.0.0.0/UPSTREAM-INTEGRATION.md) and [offline repair notes](https://github.com/KathyAuteberry/FluffySim/blob/v2.0.0.0/OFFLINE-DSR-REPAIR.md).

# FluffySim 1.2.0.0 — 2026-10-15

- Adds normal hotbar defensive practice with scoped client-local cooldown resets for tank invulnerability in Darklit/Apocalypse and anti-knockback in Sanctity Meteors.
- Preserves pre-entry cooldowns and restores them on Leave with elapsed real time accounted for. Pause/Resume preserves owned practice recasts without refreshing them.
- Hides the dedicated virtual defensive buttons when native practice is ready. Low-level Meteor players retain `/fluffysim antikb`, an explicit six-second, once-per-run local substitute requiring no unlocked ability.
- Hardens packet-filter restoration and unload ordering, clears pending local action intent, and adds `/fluffysim firewall` diagnostics without packet payload logging.

Leave and wait for the inn to finish restoring before disabling or reloading the plugin. An unverified unload now fails closed by stopping the client. Native reset/restore integration still requires client validation; this release does not guarantee account safety. See docs/safety/PACKET-FILTER-AUDIT.md for evidence, limitations and manual checks.

Validation: full Debug plugin regression 13,009 passed; final focused safety/Pause checks 75 passed; relay 41 passed; tooling 65 passed. Runs overlap and are not additive totals.

# FluffySim 1.1.0.0 — 2026-10-15

- Adds independently playable FRU P1 Fall of Faith (Mana), including all four Fire/Lightning tethers, assignment practice options and post-resolution repositioning.
- Keeps Fatebreaker stationary for the correctly positioned first tether, preserving melee uptime; distant targets retain charge behavior.
- Adds shared Pause/Resume controls for solo practice across all nine FRU/DSR scenarios. Simulation time, movement, statuses and local defensive durations remain frozen without refreshing buffs or removing debuffs.
- Pause uses local input restrictions, preserves existing death/Fetters restrictions, and releases its restrictions on Resume, Stop, Leave and teardown. Native animations and cast displays may continue while paused; multiplayer Pause is unavailable.

Fall of Faith and Pause have been manually playtested by the owner. Additional native presentation limitations remain documented in the roadmaps and docs/safety/PAUSE-INVESTIGATION.md.

# FluffySim 1.0.0.0

First versioned Fluffy community release, extending AnoMech 0.4.2.0. This is not an upstream AnoMech release history.

- Eight FRU Mana / DSR Elemental practice scenarios, including experimental Sanctity Meteors.
- Shared Easy/Hard movement, simulated-party visibility, God Mode and fully local practice defensive controls.
- Audited Hard integration across all eight scenarios; final Light Rampant clock spread also departs late in Hard.
- FluffySim branding, versioned DLL/manifest, non-destructive legacy settings import and repeatable dependency-aware ZIP packaging.

Native presentation and timing limitations remain recorded in docs/encounters/fru/ROADMAP.md and docs/encounters/dsr/ROADMAP.md. Credits and upstream functionality are retained in docs/user-guide/README.md; license remains AGPL-3.0-or-later.
