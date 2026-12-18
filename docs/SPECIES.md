# Species

What a character is: chosen on the creator's SPECIES page, kept in its save, shown to every other player. It changes the body, and what that
body is good and bad at: one species at a time (owner, 2026-12-16: "yes start on the abilities"), the robot, the plastivore and the lizard so far. The plan for the rest and
for starter factions is in `GAME_DESIGN.md`.

Owner, 2026-12-15: "make the species select in the creator with the lizard people, humans, and plastivores. leave the rest as coming soon", and the
same day a robot: "our playermodel but the joints and limbs are connected with robotics ... defaulted as metallic and shiny." Then a cyclops: an eyeball for a head, on a body of bare meat.

| Species | What is different | Before anybody paints it |
|---|---|---|
| Human | nothing: the body as it is built | plain white |
| Lizard person | pointed fingertips, a tail with eight bones, scales under the paint | green, a pale belly |
| Plastivore | the same body starved to its bones: ribs, a drawn in belly, a knobbly spine, elbows and knees (the enemies wear it too) | pink plastic |
| Robot | smooth shells and joints round a thin dark core, our own hands | shiny bare metal, darker joints |
| Cyclops | an eyeball for a head, held by veins; bare muscles, slimy | red all over, a white eye, its iris blue or the colour picked |
| Cactarian | a ribbed cactus the size of a human: grooves between its ribs under the paint, clusters of spines all over, the head too (none under an eye or a mouth, a hat or clothes) | cactus green, pale spines |
| Phantom | no legs: the trunk runs on into a tail that parts into tongues and thins away to nothing, and it floats (`PHANTOM.md`); trousers and shoes are worn and not drawn | pale all over, the tail a little bluer to its tip |
| Beast | a coat of fur all over but the face, the belly (the lizard's own patch, with a human's chest and belly lines), the hands and the feet; none under clothes or a hat (`SourceArt/BeastPerson/README.md`) | dark brown, paler where it is bare |
| Angel, demon | greyed in the list: COMING SOON | |

A cyclops's head is all eye: no mouth and no other eyes fit it. None of the others comes with a face: the player gives it premade eyes and a mouth (`FACE_PARTS.md`; the grin, the lizard person's own, is for all but a robot), or draws one, as on a human.

## How it works

- **The list** is `Core/Species.All`. A save holds the key (`CharacterSave.Species`); one from before there were species, or with a key nobody knows, is
  human. The server passes on only a species that can be played (`NetworkedPlayerIdentity.AppearanceIsSane`).
- **`SpeciesBody.Wear(body, species)`** puts it on: the body played, another player's copy, the figures on the belt, the creator's. It swaps the skin's
  mesh for the species' one and grows its **parts** (the tail; the robot's shells and joints) as a second skinned mesh beside it, `SpeciesParts`.
  Whoever paints, cuts, burns or hides "the body's surface" goes by `BodySurface`, which counts the parts in.
- **The same triangles.** A species' skin has our body's triangles in our body's order, only its points are moved. So the masks by which clothes hide the
  skin hold for every species. Each triangle of the robot's shells knows which of the skin's it lies by and goes with it (`BodyCover.CutParts`).
- **Whoever keeps the whole skin by** (what clothes cut, a cape, the cloak) is told when it changes: `IKeepsWholeSkin`. A cape and a pack's straps
  are fitted to the human shape on a robot (`SpeciesBody.ShapeOf`): its own skin is only the core.
- **The files** are `Character/Resources/Species`, made by `SourceArt/LizardPerson`, `RobotPerson`, `CyclopsPerson`, `CactarianPerson`, `PhantomPerson` and `BeastPerson` (their READMEs). They name our body's points and
  triangles by number: after a change to `FusedBody.asset` all three have to be made again, or the game says so and shows a human.
- **A human** has no file of points: only a picture under the paint, the soft lines of chest, belly, collarbones, back and limbs (`SourceArt/HumanSkin`,
  owner 2026-12-17), put on by `SpeciesBody.Wear` without the component. No point moves, so clothes fit as they did.
- **Scales, and a cyclops's slimy meat,** are in the body's shader (`CityXScales.hlsl`, keyword `_CITYX_SCALES`), over any paint: one picture each, whose
  alpha says how dry it is. Where it is wet the shader lays two glints on as paint before the light, so they are dark in the dark. `LizardScales.mat` keeps that version of the shader in
  the built game; its other keywords must stay `PlayerSkin.mat`'s.
- **The tail** (`TailSway`, `TailSwing`, `HangingChain`) lags behind turns and steps and is kept off the floor. Nothing of it is sent.
- **The eyeball** (`EyeBall` on the head's object, `EyeTurn`) turns to where the player looks: from the eye to what the crosshair is on, at any angle to
  the body. Only the veins stop it: looking down, the iris halts just above them while the camera goes on (owner: "it just stops there"). They lie on
  the ball from under it, where the neck hides them, and never turn with it (in the game's poses the head sits 7 cm further back than in the model, so
  they follow the ball's middle, not the neck). `PlayerGaze` reads the look and tells other players' copies. In the creator and on the belt nobody looks out
  of it, so it looks straight ahead, at the height of the camera (`LookOutAt`; level, it seemed to look up, being seen from below: owner, 2026-12-16), and so it
  does for the HUD's portrait; dead, it stays as it was. The veins are drawn without the game's black lines, which were wider than they are.

## What each can do

Every rule is asked of `Core/SpeciesTraits`, and the creator's SPECIES page shows its lines beside the rows (no panel for a species with nothing of its own
yet). Healing spells and the slow healing everybody has work on every species.

**The robot** (owner, 2026-12-14: "immune to poison, bleeding and burning", water and electricity do more to it, it heals with fuel and oil):

- **Poison never takes hold** of it (`PoisonEffect.Apply`) and **it never catches fire**, nor burns standing in one (`FireScene.Bodies`). What lasts is
  what it is immune to: a fireball, a burning sword or the venom staff's own spray still hurts as it lands (mine, so nobody's weapon is useless
  against one). Acid rain burns it: acid is no poison (mine).
- **Water and electricity hurt it 25% more** (mine, the owner has picked no number): the water staff, and Self Smite's lightning. Whatever strikes says
  what its blow is made of (`DamageContext.MadeOf`); it travels with a hit on another player (`NetworkedDamage.Flags`), whose own machine does the sum.
- **Oil heals it, food and soda do not.** The **Oil Can** (`/give oil`) is the PHIZZ can painted red, opened and drunk the same way, and heals as much. It does
  nothing for anybody else. Drinking the wrong one works, heals nothing and says so. What a thing is to whoever swallows it is `HeldDrink.Nourishes`.

**The plastivore** (owner, 2026-12-14 to 16: plastic heals it and no other food does; double damage with plastic weapons):

- **Eating plastic heals it, food, soda and oil do not.** See "Eating" below.
- **A plastic weapon hits twice as hard from its hand** (`SwordWeapon.PlasticTimes`): the fork, spoon and knife do 6 a blow in place of 3, the Plastivores in the
  street too. They snap as soon as in anybody's hand.
- **It has a tenth less health** (mine, for how thin it is; the owner has not been asked), its Max Health stat's share too (`PlayerVitals.BecameSpecies`).

**The lizard** (owner, 2026-12-14 to 16: claws that bleed, the tail as a shield, healed by insects alone; no weakness to frost):

- **What its bare claws hit goes on bleeding** (`Bleeding`): 1 health a second for 4 seconds after the last blow (mine: small, and the same at every level). Another
  blow begins the 4 seconds again; it does not bleed faster. Only a blow that got through opens one, with nothing in the hand. No armour stops it, nobody flinches
  from it, and **it never takes the last of the health** (mine), so that a kill is always somebody's blow. Players, everybody who fights as one, and civilians bleed; a
  robot, a Phantom and the Crimson Claw do not. A wound drips, and the drips are seen by everybody: the wound goes along with a forwarded hit (`NetworkedDamage.Flags`), the
  struck player's own machine runs it, and says so with its health.
- **Crouched, its tail is a shield** (owner: "they can be shooting an ak47 and if they hold ctrl the tail comes in front", "they would have to crouch i guess thats
  the idea"; `TailShield`): it comes round the left side in a quarter of a second and lies across the front, under a gun, both hands free,
  swelling as it comes (each bone 8% bigger than the last, `TailSway.SwellsByBone`, mine: as it hangs it is too short to reach across, and thin there). It stops **everything from
  the front** (75 degrees to either side, as a guard does), whole: bullets, blows and spells, and a blade bounces off it. It takes 60% of the lizard's own health, sagging as it is
  worn down; then it **gives out**, goes back behind, and cannot be raised for 8 seconds. Left alone for 3 it mends, whole again in 8. A raised shield or a block goes
  before it, so it is not worn down by what they stop. The walk is the crouch's. (That it blocks everything and only from the front, and every number, is mine.)
- How it lies is `TailCoil` (plain, tested), which `TailSway` lays the bones along in place of its swing. Other players' machines know that the body is crouched already; what
  the tail took, and that it gave out, is sent (`IReplicatedAbility`, "tail-shield").
- **It climbs from the start** (owner, 2026-12-16: "lizards start with climbing"): the Climb skill, learnt without a point. See "By level" below.
- **Ordinary food still heals it**: there are no insects in the game to eat yet. Which ones, and where they are found, is the owner's to say.

Tests: `SpeciesTraitsTests`, `RobotPlayTests`, `EaterPlayTests`, `EdiblesTests`, `LizardPlayTests`, `SpeciesSkillsTests`, `TailCoilTests`, `NetworkedPlayerStateSyncPlayTests.WaterThroughTheRelayHurtsAnotherPlayersRobotMore` and
`.Lizard`.
Pictures: `PhizzCanCapture.RenderTheOilCanDrink`, `EatCapture.RenderAPlastivoreEating`, `TailShieldCapture`, `SpeciesCapture.RenderTheSpeciesInTheCreator`.

## By level

Owner, 2026-12-16: "instead of it being a point you spend, every 10 levels or whatever, it just unlocks but itself and is available in you skillbook and if its a
hotbar spell you can set it that way". `SpeciesSkills` lists what each species learns by itself and at what level (1: from birth). Every tenth level brings one.
Its stars stand in a constellation of the species' own on the skill map, seen by nobody else, the level written under each. When one comes the game says so, and one
that is cast goes on the first empty place of the bar. No point is paid, a reset neither pays it back nor takes it away, and it is not in the save: species and level say it (`SkillBook.IsGiven`). Somebody who had paid a
point for it before has the point back. What stands above it in the skill tree (Wall Stick over Climb) can be learnt at once, and the server knows (`ProgressRules`).
Tests: `SpeciesSkillsTests`, `SpeciesUnlockTests`, `SkillMenuPlayTests.ASpeciesSeesItsOwnStarsAndNobodyElseDoes`, `SpeciesAbilityPlayTests`; pictures: `SpeciesAbilityCapture`.

| Level | Cyclops | Lizard | Robot |
|---|---|---|---|
| 1 | | Climb | |
| 10 | Glowing Eye | Thick Scales | Rocket Boosters |
| 20 | | Camouflage | Laser Eyes |

What they are is the owner's; how each works, every number and the levels are mine. Those that are cast hear of their key through `IKeyedAbility`; those on for some
seconds and then waiting are a `TimedAbility`, told to other players again every 3 seconds, so that somebody who has just joined sees it too.

- **Glowing Eye** (owner: "his pupil gets like a red flame aura and people through walls and hidden individuals are visible with a red aura outline"): for 8 seconds, every
  40, the pupil burns red (`EyeFlame`, the game's own fire), which everybody sees, and the cyclops's player sees everyone alive within 40 m through anything, outlined in red, the
  camouflaged and the Phantoms too (`SeenThroughWalls`, drawn by `SeenThroughWallsFeature` before post-processing; nothing of it is drawn while it is off).
- **Thick Scales** (owner: "the lizard tree being able to have defense upgrades"): 25 armour of its own, against blows and bullets and not magic, and half a point more every level after.
  It adds to worn armour's rating, so it stops a smaller share the more there is of both (`ArmourRules`).
- **Camouflage** (owner: "some type of camouflage invisible mode type thing"): for 12 seconds, every 45, the body with what it wears and holds is drawn in what stands behind
  it (`CamouflageLook`, `CityXCamouflage.shader`), with no shadow and no black lines; its own player sees it a little better. Nobody finds it from further than 3.5 m: enemies lose it and
  look for somebody else, and it can be neither locked onto nor read a name over (`PlayerVitals.IsHiddenFrom`). Landing a blow or being hurt ends it.
- **Rocket Boosters** (owner: "rocket boosters and robotlike upgrades laser eyes or some shit"): held, fire from the feet lifts it at 8 m/s for 1.2 seconds, some 12 m, off the ground or out
  of a fall; three seconds of standing fill them again. Its own height does not hurt the landing. A jetpack is still what flies.
- **Laser Eyes**: for 2.5 seconds, every 20, a red beam from each eye to what the crosshair is on, up to 24 m, 24 damage a second between them, more with Spell Power. The body faces there and the
  head turns to it; the hands stay free.

## Eating

`Character/Stats/Edibles` lists every thing that is eaten out of the hand, what it is (`Nourishment`) and how much it heals; only plastic so far. All numbers are
mine: over 10 s, snapped cutlery 25, whole cutlery 40, the plastic bag 40, a small bottle 60, the litre water bottle 80, the two-litre 120 (a can of PHIZZ heals anybody
else 80). Full or empty a bottle is the same: what is in it splashes out at the first bite.

- **How:** a click in the bag on a thing nothing can hold (an empty bottle, the bag, a snapped fork); **E** with the mouse over any of them (a click takes a fork or
  a full bottle in the hand); or its hotbar key, put there as a drink is. Whoever it does not heal cannot eat it and is told whose food it is.
- **What is seen** (`Weapons/Food/Eater`): what is in the hand goes away, the thing comes out of the hip pocket, goes to this face's own mouth wherever it is
  (`PlayerLocomotion.BringToMouth`, as a drink does), and is bitten off in three goes, really shorter after each (`BittenMesh`), the jaw opening for each bite,
  shutting on it and chewing. 2.3 s; then the hand has back what it held. One walks on through it.
- **It is used up and begins to heal at the first bite** (0.64 s). Left off before that (another weapon taken in the hand), nothing is lost.
- **The clip** is one full-body one made in Blender (`SourceArt/Eat`: `eat_build.py -- --render <folder> --export <json>`, into `Character/Resources/Eat`), on a
  stick 42 cm long; `EatenThing` stands any item's own model up out of the fist, crumpled if it is too wide for a hand, and the game moves the arm by the difference.
- **Other players** are told what is being eaten (`IReplicatedAbility` "eat"), and their copy of the body eats the same and heals nobody.

## In the creator

`CharacterCreator.SetSpecies` changes the body in whatever pose it stands. **What has been drawn stays**; only what nobody has painted takes the new species'
colours (`BodyPaint.StandOn`), in the undo history too. The eraser brings the species' own colours back. The brush, bucket and select tool work on
the tail, the shells and the joints.

**The lizard's belly and the bucket** (owner, 2026-12-16: "have whatever color you put as the tummy gradient blend into whatever color you select as the outer
scales color", "make the gradient fade distance the same as it is now ..., no longer or shorter"; `BodyPaint.Belly.cs`). The belly and the scales are two patches:
a fill of one stops at the other, even when both are one colour, and mixes the fade between them again from the two colours there are now.
`LizardBelly.bytes` (made by `game_data.py` with the paint) says how far each place is belly, which is what the green and the pale were mixed by, so the fade is as wide as
it was. The finish fades with the colour. The tail's underside is a patch of its own with its own fade: what is poured on the belly goes on it too (owner: "yes fill the tail strip too"), what
is poured on it stays there. What is drawn over the fade is filled flat, as anywhere.
The select tool still picks one colour only, so a picked belly is without its fade. Tests: `BellyBucketTests`,
`SpeciesPlayTests.TheBucketFillsALizardsBellyAndItsScalesAndMixesTheFadeBetweenThem`; pictures: `SpeciesCapture.RenderTheLizardsBellyPoured`.

ReDraw has no SPECIES page: what somebody is was settled when they were made (my choice; the owner has not been asked).

## Not done

- A robot shows blood like everybody else when it is hit; it only does not go on bleeding.
- The gas can cannot be drunk from: only the oil can heals a robot (the owner's words are "fuel and oil").
- Nothing in the city carries or holds an oil can yet.
- Rain does nothing more to a robot than to anybody.
- The human has only its looks, and the plastivore learns nothing by level. The lizard eats what everybody eats until there are insects.
- The Plastivores in the street do not eat.
- Nobody in the city is a lizard person, a robot or a cyclops.
- A cyclops's iris is blue until its player picks another colour on the FACE tab's EYES page (PUPIL COLOUR, `FACE_PARTS.md`).
- A cyclops can have hair or a beard, as anybody can; nothing was made to suit it.
- A Beast can do nothing of its own yet, and has one hair pattern (the owner: more later, and one furred all over).
- A Phantom floats instead of walking (no walk or run, no footsteps), and can do nothing else of its own yet (phasing is the owner's plan): `PHANTOM.md`.
- A Cactarian can do nothing of its own yet (its bleeding punches, its touch and its charge, its healing by water are the owner's plan; abilities are paused), and has no flowers yet. Its spines stand through hair and a beard. `SourceArt/CactarianPerson/README.md`.
