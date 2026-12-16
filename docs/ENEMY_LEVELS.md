# Enemy levels (2026-12-07)

Owner, 2026-12-06: "enemies that [are] way higher level than you, their number just turns into a skull like world of warcraft".
Owner, 2026-12-07: "the level comes from where it is. make the level visible when you lock onto an enemy".

## What it does

- **A place has a level** (`World/Mobs/AreaLevels`): level 1 within 300 m of where every character starts (Old Guy's house), then one
  more every 150 m further out, up to level 30 on the surface (about 4.7 km out). The zones below and above (Sewers and on,
  `docs/GAME_DESIGN.md`) are meant to take over from there; nothing spawns in them yet.
- **Each enemy rolls its own level in its place's band**: the place's level or up to 2 above, as a World of Warcraft zone holds a range.
  The world's enemies get one when they appear (`MobSpawner`). `/spawn`'s enemies get none and show none.
- **A level makes an enemy as strong as a player of that level** (`Character/NPC/EnemyLevels`): a player gets 5 stat points a level, so
  an enemy gets 2 in Max Health (+20 health), 1 in Armor (+5) and 2 in its blows (+4% damage) for every level past 1, and beside them 1.5
  penetration (2026-12-16: armour has no cap any more, docs/STATS.md, and without it enemies of your own level stopped hurting). Level 1 is the
  enemy as it always was. The Wraith and the Crimson Claw have no stats: their health grows 25% a level instead (the health points plus
  a little for the armour they cannot have), and their blows as everyone's.
- **A kill pays its XP times the level** (a level-6 Shoota: 360). The XP a level takes grows with the level too, so fighting your own
  level takes about as many kills a level all the way up (`docs/GAME_DESIGN.md`: cost and reward grow at the same rate).
- **Locked on (Tab), each enemy's plate shows its level** at the left of its health bar (`UI/Hud/FocusNameplates`), and **a skull instead
  when it is 10 or more levels above you** (`EnemyLevels.SkullLevelsAbove`). The number's colour (mine, from World of Warcraft): white
  about your level, green 3 or more below, orange 3-4 above, red 5-9 above.
- **The same on every screen**: the machine that runs an enemy gives it its level and tells every other machine
  (`NetworkedEnemy.ShareLevel`, kept for players who join later); the copies show the number and are told the health.

## The numbers to tune

| Number | Now | Where |
|---|---|---|
| Level 1 within | 300 m of the start | `AreaLevels.StartMetres` |
| One level more every | 150 m | `AreaLevels.MetresPerLevel` |
| Highest on the surface | 30 | `AreaLevels.SurfaceTop` |
| An enemy's band | its place's level to 2 above | `AreaLevels.Spread` |
| Points a level: health / armour / blows | 2 / 1 / 2 | `EnemyLevels.*PointsPerLevel` |
| Penetration a level | 1.5 | `EnemyLevels.PenetrationPerLevel` |
| Health a level, no stats (Wraith, Claw) | +25% | `EnemyLevels.BodyHealthPerLevel` |
| Skull from | 10 levels above you | `EnemyLevels.SkullLevelsAbove` |

## How it is built

- `AreaLevels` (World, pure): `ForDistance`, `At(plan, x, z)` (distance from the plan's start), `Roll` (the band).
- `EnemyLevels` (Character, pure): the points, the multipliers, the XP, the skull.
- `EnemyLevel` (Character, a component added when the level is given): `Give` on the machine that runs the enemy (points to its stats
  once, XP, the number shared), `Show` on a copy (the number; a body without stats scales its own health bar, `ILevelledBody`),
  `DamageTimesOf` and `PenetrationOf` for `DamageContext.Strike`, which every blow an enemy strikes goes through. The Claw's swipes and
  throws hit their target directly, so it does both itself (`CrimsonClaw.Hurt`).

## Tests

- `EnemyLevelsTests` (EditMode): a place's level from the start outwards and its cap; the start of the real plan is level 1; the band;
  what a level gives and that level 1 changes nothing; the skull.
- `EnemyLevelPlayTests`: a body with stats gets its points, full health and more XP, once; an enemy's blow lands harder, a player's
  does not; the Wraith's and the Claw's health grow.
- `LockOnRealInputPlayTests.LockedOnAnEnemyShowsItsLevelOrASkullWhenItIsFarAboveYou`: the number, the skull, none on a body without a
  level, and the skull turning back into a number when you level up. `FocusNameplatesCapture` shows a level and a skull.
- `NetworkedPlayerStateSyncPlayTests.AnEnemysLevelIsShownOnTheOtherPlayersCopyWithItsHealth`: a Shoota and a Claw, two machines.

## Not done

- **The enemy kit** (shared behaviours and loot tables picked in a settings file): next, if the owner wants it.
- **Districts and depth** do not change the level yet: only the distance from the start. The Sewers have no enemies yet.
- **`/spawn`** puts down enemies with no level (they are as they always were).
- **Players' own plates** (another player, in PvP) show no level: the owner asked for enemies.
- **With server authority** the server should pick the level (today the machine that spawns the enemy does, as it runs it).
