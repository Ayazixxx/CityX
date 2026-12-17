# Stats: the Stats page and what every stat does

## 2026-12-17: sorted, searched, and one stat fewer

The owner, 2026-12-16: keep the stats, in "a more user friendly menu where they are categorized and easily searchable"; of Accuracy and Recoil Control: "im not against
combining" them.

- **By kind**: All, Vitals, Melee, Guns, Magic, Movement, Defense, a button each over the list. The first headings (Vitals, Offense, Precision, Mobility, Defense) had nine stats of three ways
  to fight under one; the new kinds are mine. Armor Penetration goes with every attack: it stands under Melee and shows under Guns and Magic too.
- **Typed for**: the box at the top right finds a stat by its name, by what it does, or by its kind ("gun", "mana reg", "hp"), whichever kind was picked (`StatSearch`). While it has the keys
  no letter opens another menu and C does not close the page (`TypingFocus.HasTheKey`).
- **Accuracy** now does what Recoil Control did as well: 2% less spread and 2% less recoil a point, whole at 50. An older save's points in both are added up in it, and what is more
  than 50 comes back to be spent again (`CharacterStats.Load`).

Tests: `StatSearchTests`, `StatsPanelViewTests.AKindOrWhatIsTypedSiftsTheRowsAndTheOtherPutsItAway`; pictures: `StatsPageCapture` (stats-page-guns, stats-page-search).

## 2026-12-16: endless stats

The owner, 2026-12-15: "uncap anything that isnt unbeatable this game is an infinite grind and i want the grind to be worth it, it should feel op
but someone who also put the same amount of hours in should be a reasonable opponent"; "everyone should be able to reach the highest possible
accuracy, block chance, etc. that we can make without it being unbeatable"; "why couldnt we make block chance go to 99? there would still be ways
to counter"; "well shouldnt armor penetration be able to go higher than 50%? why are so many of these stats capped?"; then "go ahead and start on
#1". How it is done, and every number, is mine.

**The rule that keeps it fair** (for any stat added later): an endless stat that attacks has an endless one that answers it, and no two endless
attack stats are ever multiplied with each other: they are added. If speed or cooldowns grew for ever beside damage, two equals at level 1,000
would kill each other in one blow.

- **Damage, health, stamina, mana and their regeneration** were endless already, and are as they were.
- **A stat that can only go so far hands its further points on.** Melee Speed, Fire Rate and Cast Speed stop at +60% (faster cannot be seen, or
  answered); every point past that counts as a point of Melee Damage, Firearm Damage or Spell Power. Cooldown Reduction the same past 75%. The
  page says so beside the stat ("+60% melee speed, +20% melee damage"). In the code: `StatDefinition.Then`, `StatSheet.Worth`; a weapon asks for
  `PlayerVitals.MeleePower`, `FirearmPower` or `SpellPower`, never for the stat's own points.
- **A few creep on towards a most they never reach**, each point worth a little less than the last: Reload Speed, Movement Speed, Flight Speed,
  Stability (`StatDefinition.Most`).
- **Armour, magic resistance, penetration and block chance are ratings**, with no cap on any (`Character/Stats/ArmourRules`): what is stopped is
  A / (A + P + 100), A the defender's rating and P the attacker's penetration. Equal ones settle just under half however high they climb.
- **One ends**: Accuracy, at a whole 100% (a perfect aim, no recoil). The "+" goes grey there, so no point is lost in it.

How long a fight lasts (two players who spread their points alike, bare fists, nobody blocking; `EndlessStatsTests` holds this): about 7 s at
level 1, 12 at level 10, 21 at level 100, and about 22 at any level after that. Twice the level wins in under half the time the other would need.

## 2026-10-14: the owner's list, built

The owner: "I want to add all of these stats to the stats page ... and make them actually effect the character as the stat describes, atleast for
the game functions that exist right now"; then "might as well just add the stagger effect and stuff now too. if the stat describes something that
isnt in the game just add it"; Dodge Efficiency taken back out ("that doesnt work in our game"); Flight Speed and Vehicle Handling added, "dont
worry about implement the mechanics of those stats just put them on the list" (wings and the car rework come later).

**Points**: five stat points a level (Godot's `STAT_POINTS_PER_LEVEL`), a separate pool from the skill points. The Stats page (C, Player, Stats)
lists every stat by its kind, scrolling; "+" spends one, Shift and "+" five. What each point is worth
and how far it goes are mine, first values to tune (`Character/Stats/StatCatalog.cs`).

| Stat | A point | How far it goes | What it does in the game |
|---|---|---|---|
| Max Health | +10 health | - | the ceiling (the old Vitality) |
| Health Regen | +0.25 a second | - | **new**: health comes back on its own, 1 a second plus this, once 5 s have passed without a blow (`TickHealthRegen`) |
| Max Stamina | +10 stamina | - | the ceiling (the old Endurance) |
| Stamina Regen | +4% | - | the rate stamina comes back (the sword's own rate too) |
| Max Mana | +10 mana | - | the ceiling |
| Mana Regen | +5% | - | the rate mana comes back |
| Melee Damage | +2% | - | fists, blades, the bottle (and thrown), the sword's techniques (the old Strength) |
| Melee Speed | +1.5% | +60%, then Melee Damage | every swing runs faster -- wind-up, cut, recovery, the lunge and the pose, unarmed and sword -- and other players see the faster swing |
| Firearm Damage | +2% | - | guns and the flamethrower (they scaled with Strength, the melee stat, before) |
| Reload Speed | +2% | +75% whole, then towards +200% | the reload motion, its sounds (pitched up with it) and its timer; other players see the faster reload |
| Fire Rate | +1.5% | +60%, then Firearm Damage | the wait between shots |
| Spell Power | +2% | - | the fireball, ice shards, poison gas and acid rain (they scaled with Strength before); healing when spells heal |
| Cast Speed | +1.5% | +60%, then Spell Power | the poison scream's wind-up and the ice volley; the fireball and acid rain go at once |
| Cooldown Reduction | over 2% sooner | 75% shorter (150 points), then Spell Power | every spell's and technique's cooldown (fireball, ice, poison, acid rain, sword wave, Octaslash, the sword spin) |
| Armor Penetration | +5 penetration | - | set against the target's armour, magic resistance and block rating (above); travels with the blow to another player |
| Accuracy | -2% spread and recoil | 100%, there it ends | narrows the gun's cone (below); less camera climb, shake and gun kick, and the kick settles faster |
| Movement Speed | +1% | +40% whole, then towards +100% | walking and running (the city has to stream in ahead of you); the steps quicken past the pace the clips are made for (`QuickSteps`, docs/FOOT_IK.md) |
| Flight Speed | +1% | +50% whole, then towards +100% | flying with the wings or the jetpack: every speed (climb, sink, cruise, Shift) scaled (`FlightGear.SpeedScale`; 2026-10-28) |
| Vehicle Handling | +2% | +100% | **not in the game yet** (the cars are to be redone) |
| Armor | +5 armour | - | **new**: stops rating/(rating + 100) of melee blows and bullets (100 armour: half), never all; worn armour adds to the rating (docs/ARMOUR.md) |
| Magic Resistance | +5 resistance | - | **new**: the same against spells, poison included |
| Stability | +3% | 75% whole, then towards 99% | **new**: that chance to shrug off a blow that would stagger (no hitstun, nothing cut short); a deeper poise pool in a hyper-armoured swing; a cheaper guard to hold (harder to break) |
| Block Chance | +5 block rating | towards 99% in all: 38% at 10 points, 72% at 50, 90% at 200 | **new**: while blocking, a chance to stop a blow from in front outright -- no damage, a quarter of the stamina soaking it would cost (docs/SOULSLIKE_COMBAT.md, 2026-12-16), a bullet glances off with sparks and a ting and flies off somewhere safe (docs/BULLET_DEFLECTION.md). Everyone starts at 10% (the owner: "it starts at a lower chance and lets you upgrade it") |

## What was added for them

- **Damage kinds** (`Character/Combat/DamageContext.cs`): every blow says what it is -- Physical (fists, blades, thrown things, a claw, the sword's
  wave), Bullet (guns; armour stops it, a block can deflect it) or Magic (spells) -- and how much armour it ignores. `IDamageable` is unchanged:
  the attacker opens a scope around the hit and the target reads it, as poise damage was already said.
- **The stagger cuts things short** (`PlayerVitals.Staggered`): a blow that puts the body in hitstun stops the poison scream before the gas
  leaves, the rest of an ice volley, Octaslash's wind-up and a charging sword spin. A shrugged-off blow does not.
- **Bullet spread, CS:GO's way** (`PistolWeapon.SpreadDegrees`): a standing (or creeping) first shot is still exact on the crosshair -- the owner's
  CS:GO ask -- but running opens the cone up to 2.5 degrees, the air 4, and each shot of a held trigger after the first 0.4 more (up to 3). Aiming
  halves it; Accuracy takes its share off.
- **Health regeneration**: none existed (see Health Regen).
- **Deflection sparks and ting** (`Character/Combat/BlockDeflectEffect.cs`): drawn and voiced in code.

## Multiplayer

The stats are the owner's own; what they change travels as before. New on the wire: a hit relayed to another player carries its kind and the
attacker's penetration (that player's own armour answers it); a player's Max Health is shared with their health, so a copy's bar is right; a
deflection is announced by name (`block_deflect`) and the copy throws the same sparks; a faster swing or reload is sent with its speed and the
copy plays it at that pace. Tested over real sockets (`NetworkedPlayerStateSyncPlayTests`).

## Setting the level (console)

`/level <n>` (owner, 2026-10-17) sets the level outright with the points the levels in between bring, exactly as earning them would: 5 stat
points per level and a skill point on every even level (`PlayerVitals.SetLevel`). Going down takes those points back from what is unspent,
never below zero. The XP toward the next level starts over.

## Saving

`CharacterSave.Stats` keeps every stat by key. A save from before has only Vitality, Endurance and Strength, which become Max Health, Max
Stamina and Melee Damage (`CharacterStats.Load`); those three are still written for the character list (which now shows the three stats with
the most points) and older builds.

## Tests

`EndlessStatsTests` (every point does something, what is handed on, a stat that is whole takes no more, block chance from 10% towards 99%, the
fights between equals at levels 1 to 100,000, twice the level), `StatsTests` (the list and groups, a point's worth, the save and the old three, spending, health regen, stamina and mana regen,
armour and magic resistance and penetration, block chance, stability, the 2%-a-point agreement, the spread cone), `StatsPanelViewTests` (every
row, spending, Block Chance's whole chance), `StatEffectsPlayTests` (movement speed, melee speed, a stagger cutting a charging spin short and
Stability shrugging it off, a deflection's sparks here and from another player, spell power not melee damage on the fireball, cooldown
reduction), `GunFeelRealInputPlayTests.TheGunStatsMakeShotsHurtMoreComeFasterReloadSoonerAndKickLess` (firearm damage, fire rate, recoil,
reload speed: 1.42 s to 0.95 s at +50%), `NetworkedPlayerStateSyncPlayTests.TheRealBodysStatsAnswerAHitThroughTheRelayAndItsDeflectionShowsOnTheCopy`.
`StatsPageCapture` (Explicit, -Graphics) renders `Logs/CityShots/stats-page-*.png`.

## Fixed on the way

The Stats page sat on its own hidden object, so the first time it opened it woke up and closed itself (and gave the controls back): it now
opens on the first click. The Loadout page, a book's page, the "coming soon" page and the C-menu's Player fly-out had the same pattern, and
since 2026-10-17 have the same guard (`MenuFirstOpenPlayTests` shows each once, as its builder leaves it).

## Not done

- Vehicle Handling does nothing until the new cars exist (Flight Speed works since 2026-10-28, with the wings).
- Enemies have no magic resistance or block chance of their own yet (those with a level have armour and penetration, docs/ENEMY_LEVELS.md).
- A stat respec; healing spells (Spell Power is ready for them).
