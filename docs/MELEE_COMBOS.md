# Melee combos: what Dark Souls does, and ours

Owner, 2026-11-03: "lets make combos", "no i dont want to use the same animations as everyone else", "make the fists balanced right now they are too op and i dont like the animations either", "research dark souls pvp and the dark souls combos for 1 handed two handeded etc". Earlier: Dark Souls style fits the game best, with combos in it; guns and magic feel decent, melee does not.

## Dark Souls PvP: why a duel feels fair (research, 2026-11-03)

Community guides and the wikis agree on what a Souls duel is made of; none of it is secret, all of it is rules the player can read off the screen:

- **Spacing is the whole game.** You stand just outside the other's reach to bait a swing, and punish the miss ("whiff punishing"). Every attack has a wind-up and a recovery you cannot cancel, so a swing is a promise: throw it at nothing and you are open ([Steam PvP guide](https://steamcommunity.com/sharedfiles/filedetails/?id=2103327069), [part 2](https://steamcommunity.com/sharedfiles/filedetails/?id=2306866874)).
- **Stamina is the clock.** The pool is about 160 and refills at about 45 a second, so about 3.6 s from empty ([Fextralife, stamina](https://darksouls3.wiki.fextralife.com/Stamina)). A light attack costs less than a heavy; a heavy weapon runs dry after about three swings. The strong player waits until the other has spent theirs, then goes. Never swing on empty.
- **The roll is the dodge, and it can be caught.** It has invulnerable frames at its start and a recovery at its end; a panicked roll after a hit is punished by a delayed follow-up ("roll catching"): the straight sword's R1, R1, R2 works because the R2's delay matches a medium roll ([Fextralife, Longsword](https://darksouls3.wiki.fextralife.com/Longsword)).
- **Trades are decided by hyper armour.** Big weapons cannot be interrupted during part of their swing (the end of it), so a greatsword takes the small weapon's hit and lands its own; a light weapon's whole plan is to never be where that lands ([Fextralife, combat](https://darksouls3.wiki.fextralife.com/Combat), [Claymore](https://darksouls3.wiki.fextralife.com/Claymore)). Poise is the health of that armour; broken, you can be staggered mid-swing.
- **Parry, backstab, guard break, riposte.** A parry window of a few frames, then a free critical; a backstab from behind with a delay before it; a kick drains a shield's stamina and can break the guard. Dead-angling: hitting with the side of the arc so it cannot be parried, unlocked and stepping sideways.
- **Nothing reads your inputs.** Every tell is in the animation. That is why a loss feels like your own fault. (The owner's own rule for enemies, docs/SWORDSMAN.md.)

## The chains (Dark Souls 3, the moveset templates)

From the [moveset templates](http://darksouls3.wikidot.com/move-sets-template). Every class has a two-hit R1 chain, a two-hit R2 chain (the first R2 chargeable), a fast rolling attack and a running attack; the templates give no frame data.

| Class | One-handed R1 | Two-handed R1 | R2 | Rolling | Running |
|---|---|---|---|---|---|
| Straight sword | left slash, right slash | right-down slash, left-up slash | thrust, right upward slash (2H: left slash, right slash) | fast thrust | right slash (2H: downward) |
| Greatsword | left-down, right-down | left-down, right-up (hyper armour on every 2H attack) | down, right-down (2H: left, right) | fast downward | right-down |
| Fists | left-down strike, right strike | (none given) | strong strike, uppercut | fast right-up strike | right strike |

PvP strings: straight sword R1, R1, R2 (the R2 catches the roll); some weapons' R1, weapon art, R1 are true combos (the target cannot escape). Fist weapons: the shortest range in the game, so the whole build leans on stamina and being light; a two-punch combo is guaranteed, after it the other player escapes every time; great stagger and shield damage; the off-hand fist parries ([Fextralife, fist weapons](https://darksouls.wiki.fextralife.com/Fist+Weapons), [forum](https://steamcommunity.com/app/374320/discussions/0/361787186435643128)).

## Ours, measured against that

The rules we already have (`SoulsSwordCombat`, docs/SOULSLIKE_COMBAT.md): stamina per swing, a parry in the guard's first 0.2 s, the dash with i-frames, hyper armour on heavies, a guard break by holding, backstab crits. The sword's numbers: one-handed lights 8, 8.5 and 10 damage for 16, 16 and 18 stamina (hitstun 0.45 s), heavy 16 for 30; two-handed lights 10, 10.5, 13 for 22, 22, 26, heavy 20 for 40; the knife 5.6 for 11. A player has 100 health and 130 stamina, regained at 15.6 a second (8.3 s from empty: a slower clock than Souls' 3.6).

**The fists break every one of those rules** (`ComboChain.Unarmed`, `CombatTuning`, `MeleeAttacker`, from Godot's player.gd):

| | Fists now | The one-handed sword | Souls' fists |
|---|---|---|---|
| Damage a hit | 10 (haymaker 15) | 8 to 10 (heavy 16) | the lowest class |
| Hits a second | up to 4 (the last 35% of each cancels into the next) | about 2 | fast |
| Stamina a hit | **none** | 16 | low but paid |
| Reach | **2.5 m, a 120 degree cone** | 2.2 m | the shortest in the game |
| Hitstun a hit | 0.45 s, longer than the gap to the next punch: a chain is a lock | 0.45 s | two hits guaranteed, then you escape |

So bare hands out-damage a sword per hit, swing twice as fast, reach further, cost nothing and lock the target for the chain: 55 damage in 1.7 s, a player dead in under three seconds with nothing to answer. That is the "too op".

## The fist balance (BUILT 2026-11-03: `FIST_COMBAT.md`)

Souls' logic for fists: fast and cheap, but short and weak, and only two hits guaranteed. The chain became Souls' own two-hit string rather than the
four-punch plan below, so the numbers moved with it; the plan is kept for the reasoning:

| | Right straight | Left straight | Overhand (hold) | Uppercut (hold again) |
|---|---|---|---|---|
| Damage | 5 | 5 | 10, and the knockdown | 8 |
| Stamina | 8 | 8 | 16 | 12 |
| Hitstun | 0.33 s | 0.25 s | none (the knockdown) | 0.4 s |

- The string does 10 (one sword blow) and must then be recovered from; the overhand 10: against the sword chain's 26.5 plus a 16 heavy, and the fists
  must be a metre closer to land any of it.
- **Reach 1.4 m** (an arm and the step into the blow) in a **90 degree cone**: the sword's 2.2 m keeps you off.
- Two punches are guaranteed (the first's stun outlasts the gap to the second), the third is not: as in Souls (the test proves the timings).
- No stamina, no punch (as the sword).

## The fist animations (BUILT 2026-11-03, our own: `FIST_COMBAT.md`)

Owner: not store packs, and then "make the fists animations like dark souls unarmed punching". Not a boxer's: a brawler's. What Souls' bare hands look like, from the game and the [moveset templates](http://darksouls3.wikidot.com/move-sets-template):

- **No guard.** The body stands as it always stands, arms down, fists closed, a little crouched: the first pass's boxing guard (fists up at the face, `FistStrikes.GuardOffset`) goes.
- **Lights are alternating straight punches, right then left**, each a committed lunge: the fist drawn back to the hip in a short wind-up, a step forward with the rear foot as it goes out, the torso leaning well into it, the arm straight at full reach at the contact, a hold there, then a slow pull back to the sides. Two punches look alike mirrored; that is the point.
- **The heavy (hold) is the big one**: the fist wound back and high over the shoulder for a long moment (the tell), then brought down and across with the whole body; our knockdown finisher. Held again in the window: **the uppercut**, from a dip, driven up.
- **Weight and feet carry it.** The step into each punch is a real step (the stance's feet planted, one steps: `SwordFootwork`, which the sword already uses, with a square stance for the fists), the rear heel coming up as the weight goes forward. Each punch is a half second of commitment, not a snap, and the recovery is where you are open.

Built as planned (`FistStrikes`, the renders in `Logs/CityShots/fist-sheet*.png`): right straight, left straight (the string; the left closes it and is
recovered from in full), the overhand on a hold with the uppercut on a second hold, no guard (the ready stance has the arms down), and the legs step
in the stance with `SwordFootwork`. All procedural, so other players' copies show it with nothing new sent.

## Then: the sword combos

**One-handed chain built 2026-11-04 (`SOULSLIKE_COMBAT.md`): slash, backhand, diagonal finisher.** Still to do: the heavy's place in it, a steer at the nearest enemy, the two-handed sword.

The same treatment for the one-handed sword (3 lights into a heavy, full-body, feet planted, a roll-catching delay on the heavy), with a steer at the nearest enemy, then the two-handed sword, then one system for every melee weapon. Owner's picks: Dark Souls pacing with combos.

## The sledgehammer (2026-11-06)

Owner, 2026-11-05: "make a sledgehammer (two handed) and its still a 3 hit combo but the third one he smashes it straight down vertically. make a low effort model i will replace later", then "use hand ik for the grip".

- **A two-handed blunt weapon on the greatsword's moves** (`ItemRegistry.Sledgehammer`, `SwordWeapon` with `OneHanded` off and `Hammer` on). The same forehand and backhand, guard, dash and heavy slam, and the two-handed hold, the left hand set on the grip by hand IK as on every two-handed weapon.
- **Its third light is the overhead smash** (`SwordStrikeKind.Smash2H`, `SoulsSwordCombat.HammerLight3`, "sword2h_smash"): both hands raised above the brow and in front of it, then down the middle onto whatever is in front, the hips sinking. A light, landing 0.34 s after the click, with a longer recovery than the diagonal; 1.45x damage, 0.75 s stun, 40 poise: my numbers. The greatsword keeps its diagonal.
- **The stand-in model** (`SledgehammerBuilder`, rebuilt with the scene): a turned wooden handle 1.7 m long (owner, 2026-11-06: "make the sledgehammer model a bit longer": 30 cm more, the head moved up with it) and an octagonal steel head across its top, in the greatsword's frame. Replace the model with a real one and keep the frame: the handle down the root's -Y, the head's top `Reach` above it.
- Equipped with /equip sledgehammer (or sledge, hammer); Common, my placement (not on GAME_DESIGN's rarity list); its card says "Hammer".

- **Out of the head** (owner, 2026-11-06, of the smash's wind-up: "looks like its clipping through the head"): the hands went to the crown, so the handle ran through the head and, from the camera behind, the hands were hidden. The smash and the heavy slam (shared with the greatsword) now raise the hands above the brow, a little right of it and in front, and the slam tips the handle back 140 degrees, not 150: tipped further, it brushed the brow on the way up. `SledgehammerTests.TheOverheadHandleStaysOutOfTheHead` sweeps the handle through both wind-ups against the head; `SwordStrikesTests` keeps the left hand's grip in reach.

Tests: `SledgehammerTests` (two-handed, blunt, a handle and a head, the third light the smash and the greatsword's still the diagonal, straight down the middle, listed and carded, built for other players' copies, the console names), `SwordStrikesTests` (every strike, the smash among them), `SoulsCombatRhythmTests` (the backhand holds the victim until the smash lands). Pictures: `SwordStrikeCapture` (`strike-hammer-*.png`, `grip-hammer.png`).

## The tournament: every melee weapon against every other (2026-12-02)

Owner: "do a melee weapons balance test too make all the melee weapons 1v1 eachother with dash on and blocks and see which ones are the strongest and usually win".

`MeleeTournament` (PlayMode, Explicit, needs no graphics) sets two of the swordsman's bodies on each other, 8 m apart on flat ground: 100 health, no armour, dashes and guards on, alike but for the weapon and the way it is fought with. They fight until one is dead or 120 s are up (then whoever has more health left has won), by the game's own combat: its staggers, guards, parries, backstabs and stamina. It is for choosing numbers by; it changes none.

- **Who:** everything swung as a blade is (`MeleeRanking`), a new one by itself once it is in that list; of the empty bottles one kind. Fifteen now, so 105 pairs.
- **How often:** six duels a pair, in twos, the second with the places and the dice swapped. That tells a weapon's share of wins overall to about 5 %; for a single pair it is a hint (give it 24 or more).
- **How they fight:** as their weapon is fought with in the game (`DuelistStyle.ForWeapon`: the knives and the chain their own way, the rest the swordsman's), with one change: the swordsman waits for the other to come into his reach, and two of him would circle each other till the time was up, so here he steps in to cut, from as far off as his weapon reaches.
- **So it measures a weapon in an enemy's hands**, his style with it, and with an enemy's tells before his blows. A player's swings have none: `CITYX_TOURNAMENT_TELLS=0` leaves them out, which favours the quick weapons.

Run it (half an hour or so, my estimate): `powershell -ExecutionPolicy Bypass -File tools/unity_tests.ps1 -Platform PlayMode -Filter CityX.Tests.MeleeTournament -TimeoutMinutes 90`, with any of these set before it:

| `$env:` | What |
|---|---|
| `CITYX_TOURNAMENT_ROUNDS` | duels a pair (6; 2 for a quick look) |
| `CITYX_TOURNAMENT_WEAPONS` | only these item ids, with commas between (its files get `-some`) |
| `CITYX_TOURNAMENT_TELLS` | `0`: no tells (its files get `-no-tells`) |
| `CITYX_TOURNAMENT_ARENAS` | duels side by side (8), 80 m apart |

It writes `CityX/Logs/Benchmark/melee-tournament.txt` as it goes, so a run cut short leaves what it had: each weapon's share of wins, the seconds to a kill, the health left, its damage by kind of blow (light, heavy, backstab, jump, fists), how often it dashed, dashed past, guarded, blocked and parried; then who beat whom, the one-sided pairs, and any errors the log showed meanwhile. `melee-tournament.csv` has a line for every duel (`MeleeTournamentReport`).

### Results (2026-12-03: 630 duels, 6 a pair, the enemy's tells on, 21 minutes)

| | weapon | won | kept all its health in | kill, s |
|---|---|---|---|---|
| 1 | chain | 100 % | 68 of its 84 wins | 67 |
| 2 | spear | 93 % | 51 of 78 | 54 |
| 3 | bo staff | 86 % | 35 of 72 | 58 |
| 4 | combat sword | 61 % | 5 of 51 | 68 |
| 5 | machete | 57 % | 2 of 48 | 63 |
| 6 | spike sword | 57 % | 2 of 48 | 51 |
| 7 | baseball bat | 52 % | 2 of 44 | 63 |
| 8 | wood plank | 46 % | 1 of 39 | 63 |
| 9 | metal crowbar | 45 % | 3 of 38 | 81 |
| 10 | sledgehammer | 38 % | 2 of 32 | 63 |
| 11 | rock | 38 % | 2 of 32 | 66 |
| 12 | kitchen knife | 29 % | 1 of 24 | 68 |
| 13 | brick | 27 % | 2 of 23 | 76 |
| 14 | empty bottle | 19 % | 1 of 16 | 83 |
| 15 | butter knife | 1 % | 0 of 1 | - |

`MeleeRanking` takes this order (the sledgehammer above the rock: level on 38 %, it beat the rock in 4 of their 6). 40 duels (6 %) ran to the 120 s.

What it says:
- **Reach decides it.** The top three are the three weapons that reach further than a sword, in the order of their reach (the chain 1.6 times a sword's, `ChainRules.ReachShare`; the spear 1.35; the staff 1.25), and each beat every weapon below it in every duel, the chain mostly without being touched. Everyone steps in to his own reach (`DuelistMind.StrikeMetres`), which is inside theirs. In a player's hands the shorter weapons could dash in under a long swing; nobody here does.
- **The rest are close.** From the combat sword (61 %) to the crowbar (45 %) the one-handed and two-handed weapons beat each other by turns; no pair among them is one-sided but for the combat sword over the plank and the crowbar and the spike sword over the crowbar (5 of 6 each).
- **The sledgehammer wins less than its weight would say** (38 %, level with a rock).
- **The knife's backstab hardly happened**: about four dashes past a duel, and a backstab in 3 of the kitchen knife's 84 duels (7 of the butter knife's). The other fighter turns at 540 degrees a second (`SwordsmanBrain.TurnDegreesPerSecond`) and faced him again by the time he cut. Out of a slow blow he now dashes past it to its back instead of round it, since its swinger cannot turn then (docs/KNIFE.md): against five of the others his backstabs came in 5 duels of 30 instead of none, his wins the same within chance.
- The junk (rock, brick, bottles, butter knife) is at the bottom, as it should be.

Nothing here changed a number (owner's rule); the proposals are in the report of the day.
