# The Shoota

## 2026-10-15: built to the owner's ask

> "create an npc called "shoota" and he is just a white playermodel and he wields the ak47 and make him a smart hostile npc so if you are
> nearby and in sight of him he starts shooting at you but also runs to cover if he is getting damaged and when he needs to reload and stuff
> like that."

`/spawn shoota` puts one 14 m in front of you, facing you.

## What he is

- **The player's own body** (`Shoota.prefab`, built by `ShootaBuilder` from `Player.prefab`): white skin, and without the parts only the
  player's body needs (the input reader, the saved character's look, the voice capture). His `ShootaBrain` decides each frame what a
  player would press and hands it to `PlayerLocomotion`, so he walks, runs, crouches and shoulders the rifle with the player's own animation
  and hands-on-the-gun posing.
- **The real AK-47** (`AK47.prefab`), mounted in his hands the way another player's copy holds one (`PistolWeapon.MountCosmetic`): the
  two-handed rifle hold and the AK's own reload motion.
- **The player's health and ragdoll** (`PlayerVitals`, `Ragdoll`): he can be hit by anything, knocked down (Self Smite's burst, finishers),
  and dies limp; the body goes after 25 s. Killing him is worth **60 XP** (`PlayerVitals.XpRewardOnDeath`; guns now pay kill XP too).

## How he fights (`Character/NPC/ShootaMind.cs`, pure)

| State | What he does | Leaves it when |
|---|---|---|
| Idle | stands | he sees you (45 m, 75 degrees either side of where he faces; all round once alerted) or is hit |
| Engage | faces you, rifle shouldered, fires in bursts of 3 to 7 rounds with 0.35-0.85 s pauses, after a 0.55 s beat to react | dry, hurt with cover near, or you out of sight 2.5 s |
| TakeCover | runs (sprints) for cover, round a corner if need be | there: reloads if short of rounds, else stays down 2 s and leans back out |
| Reload | changes the magazine (crouched in cover, or where he stands if there is none) | full again, and 2 s down in cover |
| Chase | walks to where you were last seen | sees you, or gives up after 15 s more |

- He will not run for cover again for 4 s after leaving it (no ducking at every hit); with no cover anywhere he fights on.
- **His aim**: hitscan from the muzzle like the player's; the spread grows with range, your speed and the length of the burst
  (`ShootaMind.SpreadDegrees`: about 1.7 degrees on a standing target at 15 m, up to 9). A round that meets a window cracks it; one
  that meets a body hurts it as a **bullet** (armour counts), **17.5** a round (`ShootaMind.RoundDamage`), with blood.
  The tracer is drawn along the true path, with the flash, the crack, the brass and the bolt.
- **Never through a wall**: he only shoots what he can see.

## Killed, he drops his rifle (2026-10-17)

His AK-47 falls from his hands to the street for the player to pick up with E (docs/DROPPED_ITEMS.md), on this machine alone, as he is.

## Against a sword (2026-12-06)

Owner: "even with 80% block chance im having a hard time defeating a shoota with the combat sword ... once i get close even if ive got him
in a "combo" he just shoots me while im hitting him", and "with 80% block chance vs a npc i feel like i should be able to have some chance
of defeating it". The AK stays strong; his damage stays 17.5 a round (the owner's pick of three; since the guns were lowered, 2026-12-16, it is 70% of a player's AK).

What was wrong: a sword hit staggers him about half a second, the Combat Sword's hits come 0.55 to 0.75 s apart within a combo and about 1.2 s
across a finisher's recovery, and he fired the instant a stagger ran out. Measured with the real sword and the real Shoota, 3 rounds went off
between a combo's first hit and its third, at full damage, the player's guard being down while swinging (Block Chance only works on a held guard).

| | |
|---|---|
| A beat after a stagger | once a stagger ends he needs **0.35 s** to bring the rifle back on you before he fires (`ShootaMind.RecoverAfterHitSeconds`). A combo kept up keeps him off the trigger (0 rounds from first hit to third); a pause, or a finisher's long recovery, gives him his shots back |
| Backing away | closer than **5 m** he backs away as he shoots, until you are **7.5 m** off (`ShootaMind.BacksAway`), round what is behind him (the civilians' steering), and not off an edge: with no ground a step behind, he stands his ground (`ShootaBrain.BackAway`). He backs off at about 2 m/s; walking through your swings you keep up with him, and he cannot move while staggered |

The numbers are mine. Not changed: his damage, his aim, his bursts, his cover rules.

## Cover (`Character/NPC/CoverPicker.cs`)

Rings of spots round him (2.5 to 20 m, 16 each): a spot is cover when the lines from your eye to a crouching body there (head and chest) both
hit something solid, it does not take him more than 1.5 m closer to you, and he can run to it in a straight line or by way of one turn
(round the corner of a building). Indoor spots (a ceiling over them) are not tried for a way round. Nearest wins, tucked in close behind what
hides it preferred. The search is spread over frames, 48 rays a frame (about 0.2 ms in the city; one search at once cost 4 ms), and the spot
is rechecked every half second against where you are now.

## Multiplayer

**Shared in a session** (2026-10-27, docs/MULTIPLAYER_STATE.md "Enemies"): the machine that spawned him runs him; every other player sees a
copy whose rifle flashes, cracks and throws brass at each shot and plays his reloads (`gun_fire` and the reload names, announced as a
player's are). He shoots whoever hurt him for as long as he sees them, else the nearest player he sees, another player's copy too; his rounds reach that player's own body through it.

## 2026-10-17: he had no animation

Found while building the swordsman: `Shoota.prefab` had no animator controller (the builder copies `Player.prefab` in the same run that rebuilds
the player rig, and the reference came out empty), so he stood in his bind pose with nothing playing. `ShootaBuilder` now sets the controller
by path; `EnemyPrefabAnimatorTests` guards it.

## Tests

`ShootaMindTests` (EditMode: the reaction beat and bursts, cover and reload, no ducking at every hit, chase and give up, spread, cover behind
a crate and round a block's corner, the beat after a stagger, backing away), `ShootaPlayTests` (the real prefab: hits a player in sight, never
through a wall, runs behind a crate when hurt and reloads in cover; the real Combat Sword's combo kept up gets no round off him; too close he
backs away shooting until well clear; he does not back off an edge). `ShootaCapture` (Explicit, `-Graphics`) renders him in the city.
