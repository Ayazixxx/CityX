# Code style: keeping CityX tidy

## Why this exists

The owner asked on 2026-10-17: "ive heard ai tends to write very sloppy code ... research what that means and try to improve upon and
organize the code we've made so far". Studies of AI-assisted code keep finding the same problems:

- Copy-paste instead of reuse. GitClear's 2026 report counts 81% more duplicated blocks than in 2023, and copied code now outnumbers
  refactored code about 5 to 1 (it was 1 to 2 in 2022). New code also calls existing functions less often (35% fewer calls per changed line).
- Leftovers: debugging code, half-used helpers, dead branches.
- Very large files and functions that do many jobs.
- About 1.7 times as many problems as human-written code (CodeRabbit, cited by Shiplight), readability problems most of all.

The 2026-10-17 review found all four in this project, removed what could be removed without changing the game (see "The 2026-10-17
review" below), and wrote down these rules so new code stays clean. Unity's own guidance boils down to the same thing: write the project's
conventions down and apply them every time.

## The rules

1. **Reuse before you write.** Before adding a helper, search the code for one that already does the job. If you are about to paste a
   function into a second file, move it to a shared place and call it from both. Shared helpers so far:
   - `Core/TransformSearch.FindDeep`: a part of a model by name, anywhere under a root (inactive parts too).
   - `UI/UiKit`: `EnsureEventSystem`, `Stretch`, `MakeText` for panels built in code, by an editor builder or at runtime.
   - `UI/Buttons/ArrowButtons`: the new button style (owner, 2026-11-10): `Straight` and `Curled` arrows drawn with no texture (`ArrowGraphic`),
     black-edged white italics, a yellow band and a little growth when pointed at or selected (`ArrowButtonLook`). Every button is to move to it.
   - `UI/Creator/CreatorKit`: the character creator's tool column, prompts and stage lights. The title screen's creator and ReDraw are both built
     from it, so they can no longer drift apart. They had drifted, which is how ReDraw's tools came to do nothing (fixed in fa8cefc).
     Its `MakeSidePanel` is a panel beside the column (the finish, the pupil).
   - `UI/Creator/SquarePicker`: a colour square, its hue strip and code bar as one picker; say what is coloured (`Worn`, `Use`) and it is done (the hair,
     the pupil, the brush a pupil is drawn with). `CreatorKit.Show` shows or hides a card without switching it off.
   - `Character/Body/PackedPixels`: a small drawing packed into few bytes and back, nothing taken that is not one (graffiti, drawn pupils).
   - `UI/Menus/PixelShot` and `UI/Editor/PixelIconImport`: a camera's picture made pixel art (rendered big, halved down, hard blocks) and imported sharp; the hair icons and the item icons (docs/ITEM_ICONS.md) both use them.
   - `Wearables/Fitting/BodyPoints`: the nearest of a body's (or its clothes') points, where a line crosses a face, and the faces in a box; for what is fitted onto a body (the cape, the back straps).
   - `Items/ItemColourway`: one colour of a wearable made in several (its id, name, console name, colour) and the console-name lookup; the cape's,
     the fingerless gloves' and the hoodie's lists are made of them. A new one-colour wearable's list uses it.
   - `Wearables/Printing/PrintableTop`: a top a heat-press design prints on (the T-Shirts, the Hoodies): its print fit and its design shown worn,
     on another player's copy and on the ground. A new printable top derives from it and lays its front and back out as `ShirtPrintLayout` says.
   - `Character/Posing/StillPose`: fixed poses for a body shown without its Animator.
   - `Character/Movement/PlantedFoot` and `Character/Posing/ClipFootfalls`: a clip's foot kept on the spot it came down on while the body moves over it, from the lifts and landings the clip names (`ev_lift_l`, `ev_plant_r` markers in Blender). Any clip whose feet should not be dragged names its footfalls and has them for free (`SwordPoseDriver` passes them on).
   - `PlayerLocomotion.FootLanded` (the pure rule is `Character/Movement/FootLandings`): a foot has just come down, left or right, off the body as it is
     posed. Whatever sounds or marks a step asks it, never a clock or the keys (docs/FOOT_IK.md). `Character/Player/FootstepCuts` cuts a recorded walk
     into its steps, to be played one a landing.
   - `Character/Posing/BakedBones`: a `BakedPose` put on the bones of a body that has no PlayerLocomotion (the ragdoll getting up, the creator's body), whole or part of the way.
   - `Core/LitShader`: the shader every lit material is made with (CityX/Lit, cel shaded); never ask for URP's Lit by name.
   - `Core/Overlaps`: everything a sphere, a capsule or a box touches, however short the list handed in (it grows). For whatever must not
     miss a thing in a crowd or over gore (a blow, a blast); a fixed NonAlloc list silently drops what does not fit.
   - `Character/Combat/SeeThroughMaterial.Apply`: a particle material made truly see-through (alpha or additive), so the cel lines skip it.
   - `Items/InertModel`: an item's model with nothing of the item acting (another player's copy holds one; a dead body drops one).
   - `Character/Interaction/InteractionReach.LookSource`, `CanReach`, `LocalPlayerBody` and `IsLeaving`: where a player looks from, whether a
     pickup is in reach, and which body entering or leaving its trigger is this machine's player.
   - `Wearables/Fitting/GroundWearable`: a rigid wearable lying on the ground, picked up with E (headwear and shoes derive from it).
   - `Wearables/Editor/ModelParts.Add`: one named part of an imported model, baked with its own material under a rigid wearable's prefab (the
     3D Glasses, the Squirrel Mask).
   - `Wearables/Fitting/WornBodyCover.Hide`/`Show`: hide the body under whatever is worn (garments, shoes), several at once.
   - `Character/Body/SpeciesBody`: shows any body as a species (`Wear`), says which it is (`Of`), and what worn things are shaped to (`ShapeOf`).
     `Character/Body/BodySurface` lists what is the body's own surface, a tail or a robot's shells included: ask it, never by the name "Skin".
   - `Character/Body/Ragdoll.PlaceOf` and `TryLimpTorso`: where a body is. A limp one's root stays where it went limp; its torso is where it is.
   - `Character/Body/HangingChain`: a chain of bones hung from one of the body's and the spring that swings it (the cape, the lizard person's tail).
   - `Character/Body/OutfitChange.Begin`/`End`: several things put on a body at once, what is made of all of them made once, at the end.
   - `Character/NPC/PlayerBodies`: every player's body here (the nearest, any within reach, this machine's own), from a list: never search the scene for one.
   - `Wearables/Editor/LongCoatBody`: what a long open-fronted coat hides of the body and how it lies on the ground (the Midnight Coat, the
     Fur Hooded Parka). In Blender, `SourceArt/garment_rig.py` holds the skinning steps every garment's build script shares.
   - `Tests/PlayMode/BuildingShapeCapture.Shoot` and `ShotsFolder`: render a camera to `Logs/CityShots/<name>.png` (20 captures use it).
   - `Tests/PlayMode/OpenRun.Face`: turn the player to look along an open, level run of street (the tests of moves that travel).
   - `Character/Editor/ClipAsset.Store`: save a generated animation clip into the one already at its path. Never delete and re-create an
     asset that prefabs or controllers hold: what still held the deleted one saves a blank.
   - `Character/NPC/KeyedMotion.Along`: one smooth curve through timed keys (the Crimson Claw's swipe and grab).
   - `Character/NPC/Sight.SolidBetween`: whether a wall, floor or glass stands between two points, for an enemy's eyes (the Shoota, the
     swordsman, Old Guy unseen).
   - `Character/Body/MaterialBlocks`: each material's own property block, for a copy of a renderer to look like it (a dye lives there).
   - `Character/Network/SessionRelay`: the base of everything kept the same between machines by broadcasts (light switches, balcony doors,
     glass, graffiti, dropped items, the weather, the enemies). It finds the session, hooks and unhooks what the relay hears as this
     machine becomes the server or a client (`HearAsServer`, `HearAsClient`, `Hear<T>`), and says when a joiner may ask for what it missed
     (`OnLetIn`). A new shared piece of the world derives from it.
   - `Character/Interaction/GroundPickup`: something on the ground picked up with E: who has walked into its trigger, whether they tapped
     E in range, and `Take` into the inventory. Every item and wearable uses it; a pickup that also needs to be looked at asks
     `InteractionReach.CanReach`.
   - `Character/Player/GameControls.Now`: every control the player uses, from the keyboard and mouse or a controller (docs/CONTROLLER.md).
     Ask it ("Jump.Pressed", "Move", "Slot(3)"), never `Keyboard.current` or `Mouse.current`: a key read straight from the keyboard
     is a thing the controller cannot do. `Key(...)` is for what only a keyboard has (typing, the console).
   - `UI/MenuFocus` and `FreedCursor`: what a page that takes over the screen does to the game (the pointer freed, the player's input held,
     the orbit camera resting) and gives back on closing. Thirteen views use one or the other.
   - `UI/Menus/SettingsPage`: the settings a player can change, shared by the pause menu and the title screen.
   - `UI/IconGeometry`: inside-a-polygon and distance-to-a-stroke for the three icon painters.
   - `World/CitySeed.Default`: the game's world seed, the one place it is written.
   - `Character/Posing/SwordElbow.Bow`: where a sword arm's elbow goes so the forearm runs into the hand as the grip wants it (the wrist
     stays a wrist; docs/SWORD_GRIP_SYSTEM.md).
   - Already shared before: `TwoBoneIK`, `DeterministicRandom`, `CaptureGuard` (tests), the `*Strikes` keyframe tables and others.
2. **One topic per file.** A file past about a thousand lines usually holds several topics. Split it into partial files by topic, named
   `Class.Topic.cs` (see `PlayerLocomotion.*.cs`), and where a topic can stand on its own, make it a class of its own. Pure logic in plain
   classes, thin MonoBehaviours around it (CLAUDE.md).
3. **Folders by topic.** Each area (`Character`, `View`, `UI`, ...) is one assembly. Inside `Character`, the runtime scripts sit in topic
   folders; put a new script in the folder of its topic:

   | Folder | What is in it |
   |---|---|
   | `Player` | the player's own body: input, camera, identity, inventory |
   | `Movement` | moving the body: locomotion (and its partial files), climbing, vaulting, wall stick, grapple swing, lean and posture |
   | `Posing` | poses on top of the Animator: the animation driver, baked moves, the fist and sword pose drivers, IK, hand grips |
   | `Combat` | hits and weapons: melee, the soulslike sword, damage, blocking, lock-on, gun feel |
   | `Abilities` | skills, the hotbar and every spell or special move |
   | `Stats` | vitals, stat points, the stat catalog |
   | `Body` | the body's mesh, shape, paint, hair and ragdoll |
   | `NPC` | civilians, enemies' minds, story NPCs, the sparring dummy |
   | `Network` | everything that sends state to other players |
   | `Voice` | proximity voice: the codec, the hearing, playback (sending it is `Network`'s `NetworkedVoice`) |
   | `Interaction` | picking things up and graffiti |
   | `Story` | the intro cutscene, the tutorial's steps and words, and the banner when a room is claimed |
   | `Homes` | claimed rooms: the rules, placing furniture, storage (`World/Homes` has the rooms and pieces, `View/Homes` what is seen) |

   `View`, `UI` and `Weapons` are sorted the same way (since 2026-10-20):

   | Area | Folders |
   |---|---|
   | `View` | `Streaming` (chunk streaming and mesh buffers), `Mobs` (the world's own enemies round the player: `MobSpawner`, `MobSpawnRules`), `Skyline`, `Buildings` (`CityMeshBuilder` and its partials, facades), `Streets` (`CitySurfaceBuilder`, props), `Glass`, `Interactables` (doors, switches, benches, books, the radio), `Lighting` (day and night, room lights, haze), `Weather` (rain, lightning, thunder), `Water` (water surfaces, splashes, rising water), `Tools` (the fly camera, the frame benchmark) |
   | `UI` | `Hud`, `Menus`, `Map`, `Title`, `Creator` (the character creator and ReDraw), `DevConsole`, `Story` (the tutorial's director); `UiKit` and `ButtonAction` at the root |
   | `Weapons` | `Melee`, `Drinks` (the PHIZZ can), `Firearms`, `Spells`, `Gear` (jetpack, parachute, grapple, spray can, flashlight), `Archery`, `Explosives` (the grenade and its explosion), `Thrown` (the boomerang), `NPC` (the enemies' minds); `GripMarker` at the root |
   | `World` (since 2026-12-12) | `Plan` (the roads, blocks and lots), `Buildings` (a building's site, type, stairs, roof, front, room lights), `Glass` (windows, balcony doors, panes and how they break), `Bridges` (footbridges, their glass and stair posts, where the monorail meets a building), `Streets` (pavements, kerbs, crossings, lamps, furniture, traffic and its signals), `Ground` (what lies inside a block and in the open: `BlockGrounds`, `OpenSpace`, the terrain), `Interiors`, `Homes`, `Sewers`, `Fire`, `Water`, `Mobs` (who lives where, how strong), `State` (what is so now: the weather, the hour, where the player has been, what was changed), `Tutorial`; the world itself at the root (`CityWorld`, `CityLayout`, `CitySeed`, `WorldHash`, `DeterministicRandom`, `ZoneKind`) |
   | `Wearables` (since 2026-12-12) | `Garments` (each thing worn on the body, shoes and gloves with them), `Headwear`, `Shields`, `Fitting` (what every skinned garment shares: `SkinnedGarment`, the combiner, `WornBodyCover`, `GarmentSets`, the skirt's cloth), `Printing`, `Capes`, `Straps` |

   Move a script together with its `.meta` file (`git mv` both, or move it in the Unity editor). The `.meta` holds the GUID that prefabs
   and scenes use to find the script; lose it and every reference to the script breaks. Namespaces stay one per assembly
   (`CityX.Character`), not one per folder: a namespace change would break saved data that names the type.
4. **No leftovers.** One-off diagnostics, "temporary" renders and commented-out code are not committed. A check worth keeping becomes a
   test. Dead code is deleted; git keeps it. (The old grid city in the `~` folders is set aside on purpose, at the owner's request, and stays.)
5. **Comments say why, briefly.** A comment explains why the code is the way it is now, in a few lines. The story of how it got there
   (the bug report, the owner's words, the dates, what was tried first) goes in the commit message and in `docs/<FEATURE>.md`.
6. **No compiler warnings.** A warning is either a bug or noise that hides the next bug. The project compiled with 31 warnings before
   the review and with none after; keep it at none.
7. **Tests and multiplayer as in CLAUDE.md.** Run EditMode and PlayMode before every commit.
8. **No garbage in a hot path.** Anything that runs every frame, or once per chunk, group, door or enemy every frame, must allocate nothing:
   no `new` collections or arrays, no closures, no LINQ, no string building, no `foreach` over an interface-typed collection, and no
   `Mathf.Max`/`Mathf.Min` with more than two arguments (the three-argument form is the `params` overload and allocates an array per call: it
   was three quarters of all garbage while sprinting until 2026-10-31, docs/PERFORMANCE.md). The profile report's "Top by GARBAGE" table
   (`ProfileReport`) says where the garbage is made; a test can hold a helper to none with `Tests/EditMode/GarbageMeasure`
   (`SkylineTests.MeasuringAGroupsDistanceMakesNoGarbage`), never with `GC.GetAllocatedBytesForCurrentThread`, which reads nothing in Unity.
   A lambda that names a parameter or a local costs its method an object at every call, used or not: keep it in a method of its own
   that is only called when it is needed (`MonorailTimetable.For`).
9. **No Vec2 operators in the plan's hottest loops.** The game runs on Mono, which turns each Vec2 `+`, `-`, `*` into a call that copies
   structs: `PlanMath.DistanceToSegment` was seven times slower than written out in doubles (docs/PERFORMANCE.md, 2026-11-26). A helper
   the plan asks millions of times is written out, doing the Vec2 form's sums in the same order (the city must stay the same to the last
   bit), with a test holding the two equal (`PlanMathFastPathTests`). Measure in Mono, not CoreCLR: `tools/plan_time_mono.ps1`.

## The 2026-10-17 review

What was changed. None of it changes what the game does. The full EditMode and PlayMode suites gave the same result for every test before
and after each step. The scenes and prefabs regenerated by the changed builders came out identical, compared object by object.

- **Removed about 2,000 lines of leftovers:** fourteen one-off "DIAGNOSTIC, NOT A PERMANENT TOOL" methods parked in
  `GrapplingHookBuilder` (from the grapple saga; most had nothing to do with the grapple), a "TEMPORARY DIAGNOSTIC" render, helpers nothing
  called any more, the lit tower crowns that went with the lit windows (2026-10-09), and constants nothing read.
- **Merged copy-pasted helpers** into the shared ones listed above. Before the review:
  - `FindDeep` had 12 copies, one of them under another name.
  - `EnsureEventSystem` had 15 copies.
  - `MakeText` had 7 copies and `Stretch` 5.
  - The arms-down pose had 3 copies.
  - The title screen's creator and ReDraw's had about 500 lines in common, copied by hand.
- **Fixed all 31 compiler warnings:**
  - 25 tests whose `[UnityTearDown]` method was named `TearDown`, which hid the base class's own method of that name.
  - 5 calls to an obsolete physics call (`Physics.BakeMesh` by instance ID; now by `EntityId`).
  - 1 unused local function.
- **Split the two biggest scripts into topic files:**
  - `PlayerLocomotion` went from 3,488 to about 1,560 lines, with ten new topic files: support hand, sword spin, climbing, fists, baked
    pose, arm-snap guard, seated, casting, gun aim, lean.
  - `PlayerInputReader` went from 2,142 to about 1,230 lines, with five topic files: spells, emotes, seats, combat, jump and dash.
- **Sorted `Character`'s 147 flat runtime scripts** (162 with the new topic files) into the eleven folders above.
- **The body-shape preview tool (`tools/bodyshape`) builds again.** Its stand-in for Unity's bone list had no finger bones since the hands
  got fingers.

## The 2026-10-20 review

Before the code went to GitHub for another programmer to read (owner: "clean up the code if needed, fix any amateur mistakes ... and
organize the code professionally ... and dont mess anything up"). Proven the same way as the first review: full suites before and after,
the regenerated scene and prefabs compared object by object.

- **Retired items removed** at the owner's request: the default sword, the farmer hat, the Midnight Patchwork Coat, the Black Puffer Jacket,
  with everything that served only them (`GeometryRig`, `BlackPufferDiagnostic`, `/jacket`).
- **The dev console's twelve copy-pasted item spawn blocks** and their prefab fields replaced by the generic `SpawnItem`; `DevConsoleView`
  (1,630 lines) split into partial files by topic: the console itself, `World`, `Player`, `Spawning`, `Tuning`.
- **`View`, `UI` and `Weapons` sorted into topic folders** (145 scripts moved with their `.meta` files; see rule 3).
- **23 stranded doc comments** (one member's comment left above another's, or above nothing after its member was deleted) moved to their
  members, merged or removed.
- **Unity's template leftovers** (`Readme.asset`, `TutorialInfo/`, an empty `SampleScene` that was still in the build) removed; a README
  added; the Blender scripts find the repository from their own place instead of one machine's folder.

Looked for and not found: logging in game code (two calls, both meant), silently swallowed exceptions, scene-wide searches every frame
(the few per-frame lookups are `Camera.main`, which Unity caches, or are throttled and cached).

## The 2026-11-14 review

Owner: "do a general overview of all existing code and refine it, simplify it, make everything run better ... remove redundancies ...
clean up anything that is poorly made or haphazardly put together that can create problems in the future". Proven as the others were:
the full PlayMode suite before (1,357 passed, none failed) and after, EditMode after each step (2,494 passed).

How it was looked for, since 220,000 lines cannot be read through in a sitting: a script that finds every block of seven or more lines
repeated in more than one place; one that finds members nothing else names; one that finds fields only ever written; one that lists what
each per-frame method (`Update`, `LateUpdate`, `FixedUpdate` and what they call) allocates or searches for; and the profiler, recorded in
the real city with the world's enemies alive (`MobCostBench`, `ProfileReport`).

- **Repeated code was under 2% of the game's code** (1,725 of 103,000 lines in blocks of seven or more), in a handful of clusters. Merged:
  - the eight network relays' session hook-up, into `SessionRelay`;
  - the nine pickups' E-to-take code, into `GroundPickup` (two bugs in it had each been fixed copy by copy);
  - thirteen views' pointer, input and camera hand-over, into `MenuFocus` / `FreedCursor`;
  - the pause menu's settings and the title screen's, two hand-kept copies of one page, into `SettingsPage` (733 lines to 502);
  - the three icon painters' geometry, into `IconGeometry`.
- **Leftovers removed:** 71 public members nothing in the project named, not even a test (373 lines: accessors, constants, whole
  methods); five fields that were written and never read; four doc comments stranded above the wrong member; stale claims in comments
  (the pause menu's "voice chat does not exist yet", the mob spawner's "the monster is not put into a session").
- **The world seed is one constant** (`CitySeed.Default`). It was written out in 117 files, to be changed together by hand at each reroll.
- **Less work a frame**, measured (docs/PERFORMANCE.md, 2026-11-14): the idle monster's every-frame scene search, the sword-combat lookup
  every swordless body made two or three times a frame, the ragdoll's fifteen arrays a physics step, the flashlight's search of the whole
  body every frame, the camera's array a frame. Ten enemies cost 2.95 ms of a frame before and 1.34 ms after.

Net: about 1,150 lines fewer in 230 files, with six small shared files added.

Looked at and left, each for a reason:

- **The old grid city** (`World/LegacyGrid~`, `Tests/LegacyGrid~`, and the editor diagnostics switched off behind
  `CITYX_LEGACY_GRID_DIAGNOSTICS`: `CityMassingCapture`, `StreetAnomalyScan`, a third of `GrapplingHookBuilder`), about 11,500 lines
  that are never compiled. Set aside at the owner's request ("just set them aside for now"); deleting it is theirs to say.
- **The editor builders' copy-paste** (below): their output is the scene and the prefabs, so merging them means regenerating and
  comparing those object by object. Not done in a pass that also changed runtime code.
- **The tests' own repetition** (2,675 of 82,000 lines; mostly the first ten lines of each `*Capture`).
- **Doors asleep when nobody is near** (67 to 83 `BuildingDoor.Update` calls a frame, 0.03 ms): a door can be opened by more than the
  player at its sill, so every way in would have to wake it. Not worth a door that fails to swing.
- **Posing skipped for bodies nobody can see**: the largest cost left in an enemy is its posing (0.08 ms a body), and most of the
  world's enemies are behind walls. It would change what is simulated, and a headless test sees nothing at all; a design decision.
  (Decided by the owner on 2026-12-03: `NpcDetail`, docs/CROWD_TEST.md.)

## The 2026-12-12 review

Owner: "work on bug fixes, performance, and look at the code and make sure it is organized and with no obvious flaws in it that an
experienced coder would be able to point out upon viewing". The code had grown from 220,000 lines to 307,000 since the last review
(interiors, the monorail, the sewers, homes, the hobos). Proven as the others were: the full EditMode and PlayMode suites after.

**The scripts that look are kept this time**, in `tools/codehealth/` (Git Bash, `perl tools/codehealth/<name>.pl`, a few seconds
each). Each prints a list for a person to read, not a verdict:

| Script | What it lists |
|---|---|
| `repeated.pl` | blocks of eight or more lines that stand in more than one place (rule 1) |
| `unused.pl` | names that stand nowhere but where they are declared, and names only tests use (rule 4) |
| `hooks.pl` | listeners put on an event and never taken off; classes that make a material, mesh or texture and never destroy one |
| `perframe.pl` | what `Update`, `LateUpdate`, `FixedUpdate`, `Tick` and everything they call in their class make or search for (rule 8) |
| `size.pl` | files past a thousand lines and methods past 150 (rule 2) |

What they said, and what was done:

- **Repeated code: 0.7%** of the game's own code (865 of 122,000 counted lines in blocks of eight or more). The four colour pickers
  each had their own way of changing the square under the hue slider; they share `CreatorControls.ShowSquare` now. The largest left
  is listed under "Known debts".
- **Dead code: 22 members removed** that nothing named, not even a test: `MeleeAttacker.HeavySwingSeconds` (a tuning number in the
  inspector that nothing read, under seventeen lines on why it was 0.6), `BodyPaint.ShrinkForWearing` (replaced by `Worn` on
  2026-12-02 and left behind), two bottle constants, `_blockIndex`, and seventeen properties "for tests" no test used. The other
  105 names the script lists are meant: menu entries, the fields of a Windows structure, what Unity calls by name.
- **Listeners left on: none.** Nine are put on and not taken off, each between two things that live and die together.
- **Made and never destroyed: one fault.** The paint picker made a new 128 by 128 texture at every step of its hue slider and let
  go of none (the hair picker, the graffiti menu and the heat press each destroyed theirs, in three hand-written copies). The
  other sixteen classes the script lists make pictures once and keep them for the game (icons, glows, the fire's sprites).
- **Every frame: nothing new by reading.** 343 lines listed, all read: built once, or on an event. What the profiler showed instead
  is in docs/PERFORMANCE.md (2026-12-12): the streamer listing the whole ring again for every chunk that landed, and a closure made
  for every monorail line every frame.
- **Kept until full, then all thrown out**: eleven stores worked that way (a building's balcony doors, stairs, floor plan, roof
  stair, stair posts, monorail fronts and station join; a storey's room doors and lights; a home; a lift). All are `KeptInUse`
  now, as the footbridges became the night before: what is asked for stays. It also all but closes a hole: a building's entry could be
  thrown out by another worker between being worked out and being read back for the same building's walls.
- **Two areas had never been sorted into folders**: 76 scripts lay loose in `World` and 42 in `Wearables` (`Character`, `View`, `UI`
  and `Weapons` were sorted in October). 109 scripts moved with their `.meta` files into the folders rule 3 now lists; the docs',
  the tools' and the comments' 207 mentions of them follow.
- **`tools/floorplan` had not built since 2026-12-10** (a file added to the game that day was never added to its list, and
  `KeptInUse` was needed after this review's own change). It builds, and its survey of all 34,708 buildings with a floor plan finds
  nothing wrong. A tool that lists the game's files by hand breaks without a sound: build `tools/cityplan` and `tools/floorplan`
  after moving or adding a file under `World`.
- **Four tests could not fail.** "Makes no garbage" was measured with `GC.GetAllocatedBytesForCurrentThread`, which always answers
  the same number in Unity's Mono. They count with Unity's own recorder now (`Tests/EditMode/GarbageMeasure`, which has a test that
  it sees a hundred arrays made), and all five claims held (the fifth in play mode, `FireSpellLookPlayTests`).

Looked at and left, each for a reason:

- **The oldest files read worst**, and are what a programmer opening the project sees first. `PlayerInputReader.Update` is one
  method of 1,046 lines (it was 900), `PlayerLocomotion.Tick` 422, `TickCombat` 379; `PlayerLocomotion.cs` is half comments, many
  of them the story of a bug with the owner's words in it (rule 5 came after them). One line in six of the whole code is a comment.
  Splitting those methods is real work on the code every key press goes through, and wants the owner playing between steps: not
  done blind in a pass like this. See "Known debts".
- **A worn paint texture** (`CharacterIdentity.WearPaint`) is not destroyed with its body. What was cut off that body, or copied
  from it, may still be showing it; Unity lets go of it at the next change of scene. One texture a player who joins.
- **`?.` on a component** skips Unity's own check for a destroyed object, and the code uses it freely. Not gone through one by
  one: it is right as long as whatever destroys the thing (an item unequipped) clears the field that held it in the same breath.
- **The menus still read the keyboard themselves** (26 places): the controller work's own list (docs/CONTROLLER.md).

## Known debts (not fixed yet)

These are bigger than a tidy-up, so each would go in as a careful change of its own, with tests.

- `PlayerInputReader.Update` is one method of 1,046 lines, `PlayerLocomotion.Tick` 422 and `TickCombat` 379 (2026-12-12,
  `tools/codehealth/size.pl`). They should be broken into steps: `Update` is a row of states that each own the frame and return,
  then some 640 lines of the free body sharing two dozen locals. The two main files are still over a thousand lines
  (`PlayerLocomotion.cs` 1,749, `PlayerInputReader.cs` 1,487), and 23 files are in all.
- `PlayerLocomotion` is still one class with many jobs, now spread over its topic files. Some topics (the support hand, the arm-snap guard,
  the lean) could become components or plain classes of their own.
- Copy-paste remains between:
  - some panel builders (`LoadoutPanelBuilder` and `StatsPanelBuilder`, `PauseMenuBuilder` and `TitleScreenBuilder`,
    `BookPanelBuilder` and `PlaceholderPanelBuilder`), and the first-open guard (`_opening`) in the five views that sit on their own
    hidden root (Stats, Loadout, Book, Placeholder, the Player fly-out)
  - the three icon painters (`MenuIcons`, `ToolIcons`, `SkillIcons`): each still has its own `Shape` with its own kinds; only the
    geometry under them is shared (`IconGeometry`)
  - the item models' "into the right hand" on equip (four items), and the creator's list of what a preview body is stripped of (three places)
  - a thrown one-handed weapon's equip, hold and release (`BottleWeapon` and `ThrowingStone`, 28 lines; the stone was built on the bottle)
  - the render tests (`*Capture`), which each carry their own copy of the shoot-and-save code
- Older files carry long history comments: bug reports, dates and the owner's words inside the code (their shouted "EXPLICIT ASK" /
  "EXPLICIT BUG REPORT" labels became plain "Requested:" / "Bug report:" on 2026-10-20). Rule 5 applies to new code; old comments get
  trimmed when the code around them is touched.
- Large files remain where splitting needs more than moving whole methods: `CityMeshBuilder.cs` (about 2,500 lines, already with 14
  partial topic files), `CityMassingSceneBuilder.cs` and `PlayerRigBuilder.cs` (about 2,100 and 2,000).

## Sources

- GitClear, [The AI code quality maintainability gap](https://www.gitclear.com/the_ai_code_quality_maintainability_gap) (2026)
- LeadDev, [Code maintainability plummets in the AI coding era](https://leaddev.com/ai/code-maintainability-plummets-in-the-ai-coding-era),
  [How AI-generated code accelerates technical debt](https://leaddev.com/technical-direction/how-ai-generated-code-accelerates-technical-debt)
- Shiplight, [AI-generated code has more bugs](https://www.shiplight.ai/blog/ai-generated-code-has-more-bugs) (citing CodeRabbit's report)
- Sawada et al., [To what extent does agent-generated code require maintenance?](https://arxiv.org/abs/2605.06464) (EASE 2026)
- DevClass, [AI is eroding code quality](https://devclass.com/2025/02/20/ai-is-eroding-code-quality-states-new-in-depth-report/)
- InfoWorld, [Why AI-generated code isn't good enough](https://www.infoworld.com/article/3844363/why-ai-generated-code-isnt-good-enough-and-how-it-will-get-better.html)
- Unity, [Organizing your project](https://unity.com/how-to/organizing-your-project) and
  [Programming best practices](https://docs.unity3d.com/6000.5/Documentation/Manual/programming-best-practices.html)
- Angry Shark Studio, [Unity component organization](https://www.angry-shark-studio.com/blog/unity-component-organization-monobehaviour-best-practices/)
