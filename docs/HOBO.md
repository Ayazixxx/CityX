# Hobos (2026-11-24)

Owner, 2026-11-24, before a playtest with a friend: "make an enemy called hobo and it spawns as either the character i made named hobo2 with
the saem outfit white shirt green parka khakis, blackgloves, blacksneakers. and then the other type that can spawn is just hobo. with his outfit
he has on blackjean and short and bwsneakers and black gloves. make it so they spawn with either a metal pole, broken glass bottle. or a chain,
or a machete as their weapon. its random which one and which skin they get. make them not hostile until hit they jus walk around. and make it so
they throw a bottle at you if you are distanced from them and they have a bottle in hand. if they spawn with the broken bottle make it so they
have 3 not broken but empty glass bottles in their inventory they can throw and are lootable upon death."

Then, the same day: "also make wood plank one of the weapons hobos can spawn with", and of the first build: "the hobos dont have their beards or walking animations".

The first slice of the design in `docs/GAME_DESIGN.md` (Hobos). Not in it yet: other hobos joining in, running from guns and magic, karma.

## How it plays

- **`/spawn hobo`** puts one down: any of the eleven looks ("hobo9": owner, 2026-12-02, "add the hobo9 character i just made as a white hobo in the rotation", `NpcLooks/Hobo9.json`, skin, blond hair and spiky beard only, named from the white names; "hobo8": owner, 2026-12-02, "make the hobo8 character i made one of the possible white hobos that spawn", `NpcLooks/Hobo8.json`, skin and brown dreads only, named from the white names; Hobo, hobo2, "brack guy", "hobo4", "hobo7", "Brows", and "asian1", "Asian2" and "asian3": owner, 2026-12-01, "make the asian1 asian2 and asian3 characters i made able to spawn as hobos", `NpcLooks/Asian1.json` to `Asian3.json`, skins, hair and beards only like hobo7, named from the Asian names; hobo7 and Brows: owner, 2026-12-01, "add the characters i made \"hobo7\" and \"brows\" as possible hobo skins", "hobo7 being black brows being white", `NpcLooks/Hobo7.json` and `Brows.json`, their skins, hair and beards only: random outfits stay drawn from the first four looks, as hobo7 wears nothing; hobo4: owner, 2026-11-27, "make \"hobo4\" one of the hobos that can spawn", in his own black coat, black fingerless gloves, black jeans and black sneakers, his bob cut and full beard, `NpcLooks/Hobo4.json`; brack guy: owner, 2026-11-24, "add my character "brack guy" as one of the hobos that can spawn"; dressed by the owner the same day: "make him wearing a brown coat, black gloves ,sneakers and shirt. and grey jeans. and put the hood on": the Brown Coat with its hood up, black fingerless gloves, black sneakers, a black T-shirt, grey jeans, written into his look, `NpcLooks/BrackGuy.json`), any of the five weapons (metal pole, broken bottle, chain, machete, wood plank), at random.
  `/spawn hobopole`, `hobobottle`, `hobochain`, `hobomachete`, `hoboplank` pick the weapon (to try each).
- **In the streets**: hobos appear out of doors with the ghosts and the monsters (`docs/MOB_SPAWNING.md`): of the outdoor ones, a quarter
  monsters, 40% hobos (mine), the rest ghosts. The outdoor budget (4 alive round a player) is unchanged.
- **Weapon put away** (owner, 2026-11-24: "make it so homeless guys dont usually walk around with weapon in hand maybe 20 percent of them do. they
  usually only pull it out when attacked"): one in five (`HoboKinds.CalmArmedShare`, rolled when he is spawned) walks about with it in hand; the
  rest have nothing in hand until hit or in a fight, when it is in his hand at once (no drawing move yet). Other screens' copies start
  empty-handed and are told when it comes out (`PlayerAnimationDriver.WeaponDrawnName`, told again every 4 s so a late arrival sees it).
  `SwordsmanBrain.Sheathing`; every other enemy keeps his weapon in hand (`CalmArmedShare` 1).
- **Down the street** (owner, 2026-12-02: "make them walk down the sidewalks and wait for traffic lights to turn green to cross streets"): calm, he
  walks the pavements from corner to corner, round the block or over a painted crossing, at lights only on the white walking figure, standing at the
  kerb till then, and stops to stand about now and then (`Character/NPC/StreetStroll`, pure, for any NPC; `World/Streets/StreetCrossings` gives the pavements and
  crossings, and decides the zebras `CitySurfaceBuilder` paints). He keeps to his own line along the pavement and comes back to it round a lamp post. Put
  down out of doors he appears on the pavement. Where there is no street (indoors, a roof, a test's floor) he wanders as below. `HoboStreetCapture`: ten
  of them, 150 s in the real city, none stuck, 5 s in all in a road outside a crossing.
- **Round what is in his way** (owner, 2026-12-02: "make it so hobos avoid walls and street poles, or not avoid them per se but walk around them if they
  are in their path"): calm, running or after somebody, his whole body's width is felt ahead (3 m walking, 4.5 m running), and he takes the way nearest
  his own that it fits down: a small turn before a post, along a wall to its end, kept to one side till the way is clear (`Character/NPC/WalkRound`, pure,
  for any NPC; `WalkRoundProbe` asks the physics: kerbs, slopes and stairs are no obstacle, anything over 0.45 m is). On the pavement he passes a post on
  the side away from the road where he can. After somebody further off than 5 m he turns and runs the way round; nearer he faces them. It is not a path:
  a pocket deeper than he sees can hold him. Measured by `HoboStreetCapture` (ten hobos, the real city), seconds pushing against something, before and
  after: calm 5.5 of 1143, then 0.9 of 1206; hostile 87 of 138, then 1.3 of 104. A crossing whose end is on another road is not used (two waited there).
- **Gunfire** (owner, the same day: "make them run away from gunshot except for a rare few that will turn hostile when the another hobo is shot ... also make
  most hobos run away if shot with a gun"): every gun, any player's or enemy's, is heard (`StreetNews`; a crossbow is quiet) and a calm hobo within 60 m
  runs, 9 to 14 s, the most open way from the shooter. One in ten is bold: he does not run, and turns on whoever shoots another hobo within 40 m. Shot
  himself, four in five run (dropping a fight they were in) and one in five, the bold among them, fights. The shares are mine (`HoboNerves`), by his persona.
- **Another hobo attacked** (the same day: "each have a chance of either turning hostile against you or just staring and watching the fight. most of the
  time they just watch"): within 20 m of one struck (not shot), each rolls once a fight: one in five joins in, the rest stand and stare till 8 s after the
  last blow, stepping away if it comes within 4 m.
- **No talk once he is hostile** (the same day), nor while he runs; a talk going on closes (`NpcTalk.Busy`).
- All of it is run by his own machine; the others are told by name that he was hurt and whether he can be talked to.
- **They wander** and leave everyone alone, even standing right beside them. Wandering, every enemy now walks at a full walking pace, its legs in the walk: at under half a walk (as before) the walk was blended half with the standing pose, and the body glided with its legs nearly still.
- **Beards**: each wears its character's beard (Hobo spiky, hobo2 full, brack guy spiky, hobo4 full, hobo7 clean-shaven, Brows spiky, asian1, asian3 and hobo8 clean-shaven, Asian2 a circle beard, hobo9 spiky), put on with the hair by the scene builder.
- **hobo7's hair** (owner, 2026-12-02: "make hobo7 have the dreads hairstyle in his rotation for hairstyles"): the bob or the dreads, as the Asian looks' below.
- **hobo9's hair** (owner, 2026-12-02: "make his hairstyle selection these: kick, shane, spikes, idk, dreads, hyde"): any of the six, his own (idk) among them.
- **The Asian looks' hair** (owner, 2026-12-02): asian1 his spikes, the kick hair or the Shane hair; Asian2 his own (idkneedswork), the kick hair or the
  Shane hair; asian3 the bob, the Shane hair, the hyde hair or the kick hair; each as likely, picked by his persona as his clothes are, so every screen shows the same (`HoboBuilder.HairStylesOf`).
- **Brows' hair colour** (owner, 2026-12-02: "a random color from a gradient scale of the dark grey it is now, all the way to white"): any shade
  between the two, each as likely, his beard with it (`HoboBuilder.HairColoursOf`), and his eyebrows
  (owner, 2026-12-02: "can you make the eyebrows change with it"): whatever is painted on the skin in exactly the hair's saved colour (`HairPaint`, found
  by the builder; `Recipe.DyesHairPaint` switches it on for any NPC). Its black outlines stay. Each of the 33 shades is one skin all its NPCs share.
- **Random hair is for any NPC** (owner, 2026-12-02: "we are making theses sytems to be reused"): `RandomHair` takes a list of hairstyles, a gradient of
  one or more evenly spaced colours, or both, and rolls them from the NPC's persona, so nothing is sent and every screen shows the same. A character
  built by `DuelistBuilder` gets it by `Recipe.HairStyles` / `HairColours`; a hobo look by a line in `HairStylesOf` / `HairColoursOf`.
- **Hit one** and he fights back, at those who hit him and nobody else: with them dead or gone he goes for no bystander, though he stays in his mood (no
  talk) and turns on them again should they come back. Other machines are told who hit him (`HoboHurtNews`). He fights with the swordsman's mind (guards, dashes, punishes) and the weapon's own moves, as the player swings it.
- **As the weapon in his hand is fought with** (owner, 2026-12-02: "make chain users use jump attacks and also add that to the chain users movesets
  ingame", "make knife users go for backstabs if the opportunity is open"): the weapon he holds decides his style (`DuelistStyle.ForWeapon`), so one who
  trades his changes it. With a **chain** he keeps further off, has no guard, and now and then jumps in from a little outside his reach and brings the
  chain down out of the air, held and glinting first (`docs/CHAIN.md`); with a **knife** he fights close and takes an open back, on foot only, having no
  dash (`docs/KNIFE.md`); with anything else as before.
- **With the broken bottle** he carries three whole empty ones. When the one he fights is 6 to 24 m off, in front of him and in sight,
  he stops and throws one (a whole bottle shows in his hand while the arm goes back), lobbed to land on them, every 2.5 s at most.
  Nearer, he fights with the broken one. Thrown, a bottle does what a player's does (10).
- **Every hobo carries empty bottles** (owner, 2026-11-26: "make it so each hobo carries 1-3 empty bottles in inventory. make it random how
  many they carry but 3 max"), one to three rolled when he is spawned, and throws them as the bottle hobo does: with the one he fights
  6 to 24 m off, in front of him and in sight, a whole bottle shows in his hand in place of what he holds, is lobbed, and his weapon is back.
  Other screens see the bottle in the hand and its flight, and how many he carries is kept the same on every screen.
- **No dash** (owner, 2026-11-26: "make it so hobos dont have dash"): they guard and cut as the swordsman does, but never dash out of the way.
- **Beaten**: his weapon falls from his hand (the bottle still broken), and his body can be searched: all his clothes (shirt, coat and trousers too since 2026-11-26, not only gloves and shoes) and **the bottles he
  did not throw**.
- Worth 40 XP (the swordsman's 80: mine).

## Talking, trading, random outfits (2026-11-27)

E on a hobo talks to him, asks his story or trades; every hobo is dressed at random from all the hobos' clothes, the same on every screen: `docs/HOBO_TALK.md`.
The fixed outfits above (each look in its own clothes, brack guy's hood always up) are replaced by that.
Since 2026-12-03 his weapon and clothes are in his list too: he fights with the strongest weapon he has, or his fists, and wears what he has
(`docs/HOBO_TALK.md`, "His weapon and clothes are his to trade").

## Online

- Each look with each weapon is a prefab of its own (fifteen, `Character/Hobos/Hobo_1_Pole` ... `Hobo_3_Plank`, and a networked
  copy of each), so every machine spawns the same hobo without being told which. `"hobo"` is rolled where it is asked for.
- The machine that runs him decides; the others see his walk, swings, guard (as every enemy's), and the throw: the arm, the whole bottle
  in the hand, the bottle flying (`BottleThrower`, the player's own). Their copy of him carries one fewer with each throw, so his body
  lists the same bottles on every screen.
- Taking from his body: the server gives each bottle to the first to ask, as many times as he carried them (before, an item could be
  taken off a body only once).

## How it is built

| Piece | What |
|---|---|
| `Character/NPC/HoboKinds` | the eight makes, their names, the roll |
| `Weapons/Editor/HoboBuilder` | the prefabs: `DuelistBuilder` with the owner's looks (`NpcLooks/Hobo.json`, `Hobo2.json`, `BrackGuy.json`, `Hobo4.json`), each weapon, calm until hurt, the broken bottle and three spares |
| `Weapons/NPC/SwordsmanBrain` | now takes anything swung the sword's way (`ISwordBlade`), its state at spawn, and `PeacefulUntilHurt` |
| `Weapons/NPC/SwordsmanBrain.Throwing` | the throw from a distance |
| `Weapons/NPC/BottleLob` | the arc that lands on the target |
| `Weapons/NPC/SwordsmanBrain.Arming` | fights with the strongest weapon he carries, or his fists, and by that weapon's style |
| `Weapons/NPC/SwordsmanBrain.StyleMoves` | the moves only some styles have: the chain's leap, the knife's dash past (not a hobo's) |
| `Character/NPC/NpcDetail` | less of him worked out far off or out of sight, never while he fights a player or has one near (`docs/CROWD_TEST.md`) |
| `Character/Interaction/CarriedLoot` | everything he has, his weapon and clothes too; listed on the fallen body (`CorpseLoot`) |
| `BottleWeapon.ShowSpare`, `BottleThrower` | the whole bottle in the hand for a spare's throw, told to other screens |

## Tests

`HoboTests` (the makes and the roll, the name on a fallen one, the lob lands on its mark, hobos out of doors, every prefab's weapon,
spares, throw and networked copy, the outfits, the put-away share and the hood), `HoboPlayTests` (calm beside a player until hurt, then fights; the weapon out when hit, on the copy too; brack guy's hood up; each weapon in the hand,
the bottle broken; from 14 m he throws and hits, a copy carries one fewer and shows the whole bottle, the rest are on his body),
`ChainHoboPlayTests` (the chain hobo's leap: it lands, and can be dashed out of; his style follows his weapon).
