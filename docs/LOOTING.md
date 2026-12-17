# Looting: looking into drawers and cupboards

Owner, 2026-10-30: "i want the looting to be detailed like skyrim or project zomboid, you have look it cabinets and drawers and stuff". This is step 4 of
docs/LOOT_AND_BUILDING_LEVELS.md (closed containers: search, open, list), done first in Old Guy's house (docs/OLD_GUYS_HOUSE.md), the one interior
that has furniture so far.

## How it plays

- **Look at a drawer, a cupboard door, the fridge, the wardrobe, a chest or the toolbox and tap E.** It opens: a drawer slides out, a door swings on its
  hinge, a lid lifts, the oven door drops. The **loot window** shows what is inside: the container's name, its items one to a row, the picked one marked.
- **While the window is open the keys are its own**, as Skyrim's container menu takes them: W and S (or the arrows) pick, E takes the picked item, R takes
  everything, Escape closes (a controller's B; Tab or Space before 2026-11-28: every menu closes with Escape and the key that opened it, and E here takes); a click on a row takes that item. E on an empty container closes it. What does not fit in the inventory stays inside.
  With more than ten things in it the window shows the ten around the pick. It closes by itself if the body searched is cleared away or the searcher dies.
- **A searched container stays open**, as a ransacked room does in Zomboid: you can see what you have already looked through.
- **Only what can be seen**: a cupboard on the far side of a wall is never in reach, whichever way the camera points (a ray from the body's eyes to
  the container must meet nothing else first). Upper cabinets over head height are in reach (3.2 m from the feet).
- **E means one thing at a time**: an item lying in the open (the Kitchen Knife in its block) that is looked at more directly than a drawer is picked up;
  otherwise the drawer opens.

## How it is built

| Piece | What |
|---|---|
| `Character/Interaction/LootContainer` | a part that opens, on its hinge: how it opens (`ContainerKind`: drawer, door hinged left or right, lid, flap), what it is called, what is in it (item ids), open or shut |
| `Character/Interaction/ContainerMotion` (pure) | the open pose of each kind; nothing ever swings back into the wall behind it (a lid stops short of upright for that reason) |
| `Character/Interaction/LootList` (pure) | the items while looked into: picking, taking one, taking all; taking removes from the container itself |
| `Character/Interaction/LootSearcher` | on every player body (added by the input reader): finds the container looked at, in reach and in sight; opens it; runs the window's keys; gives the controls back |
| `UI/Hud/LootWindowView` | the window, built in code on its own canvas (in the scene, `CityMassingSceneBuilder`) |
| `View/Buildings/FurnitureKit.Containers.cs` | which pieces open and how: counters (a drawer and two cupboard doors), the sink's cupboard, the oven, the fridge, wall cabinets, the sideboard, the dresser (three drawers), bedside drawers, desk drawers, the wardrobe (two doors, coats hanging inside), the toy chest, crates, the toolbox, the bathroom cabinet behind the mirror; their carcasses are hollow where a door opens on them, with shelves |
| `World/Tutorial/OldGuysHouse` | what is inside each piece (`Furniture.Stash`, in a numbered part) |

## What is in Old Guy's house (my picks, for the owner to change)

| Where | What |
|---|---|
| The kitchen drawer nearest the dining room | Flashlight |
| The fridge | Glass Bottle |
| The garage workbench's toolbox | Spray Can |
| Old Guy's wardrobe (left door) | T-Shirt, Blue Jeans (the tutorial's basic clothing) |
| Old Guy's dresser (middle drawer) | White Sneakers |
| His bedside drawer | Farmer Hat |
| A crate at the back of the cellar | **the Baseball Bat** (hidden twice: in the cellar, inside a crate; it was in the tree house's crate until the backyard went, 2026-10-31) |

Every other drawer and cupboard is there to be opened and is empty for now: the game has few small items yet (Zomboid's houses are full of junk
items: tins, tools, books). The starter weapons stay in the open where the owner put them (the knife block, the counter, the desk, the glass case).

## Other players

The house's containers, like its weapons, are this machine's own: the tutorial is played alone (docs/GAME_DESIGN.md). When containers come to the shared
city, the owner's rule applies (docs/LOOT_AND_BUILDING_LEVELS.md 4.6: whoever gets it first): the server decides who takes what and every machine sees a
container open and empty, as the doors and the glass are shared today.

## Tests

`LootingTests` (EditMode: taking one or all, a full inventory keeps the item inside, picking comes round, every kind opens outward and far enough, every
piece that opens has its parts), `LootingPlayTests` (the real body opens Old Guy's wardrobe, its door swings open and the clothes go into the inventory; a
bathroom cabinet behind a wall is never in reach but is from in front of it; the bat is in a crate in the cellar), `OldGuysHousePlanTests` (what is inside
is real items, in parts the pieces have). `OldGuysHouseCapture` renders `house-loot-kitchen.png`, `house-loot-bedroom.png` and `house-loot-window.png`.

## Bodies (2026-11-06)

Owner, 2026-11-06: "i want enemies to be lootable like skyrim how you can grab the armor and weapons off of them".

- **A fallen enemy wearing something can be searched like a drawer.** It might wear a helmet, a hat, shoes or a shield. Look at the body and tap E. The loot window opens with the enemy's name ("Swordsman") and lists what it wears. Taking a piece puts it in the inventory and takes it off the body: the Knight Helmet leaves the swordsman's head.
- **The weapon in its hand** already falls to the ground when it dies (docs/DROPPED_ITEMS.md), so it is picked up there and not listed.
- **Not loot:**
  - A player's own fallen body. Their gear is theirs, and death's rules are in docs/GAME_DESIGN.md.
  - A body wearing nothing. It gets no prompt.
- **How:**
  - `Character/Interaction/CorpseLoot` is on every body made from the player's (PlayerRigBuilder), so it is on every enemy.
  - At death it lists the body's worn pieces. Each piece is an `Items.IWornItem`, which every `GroundWearable` is, and every `SkinnedGarment` (shirts, coats, trousers: 2026-11-26, owner: "make it so players can grab the shirt jacket and pants" off a hobo). A body whose torso bursts throws its clothes off as items, as it does a helmet.
  - It puts a `LootContainer` of the new kind `Body` on the hips, so the container follows the ragdoll and never moves the bone itself.
  - `LootContainer.Taken` tells it which piece to take off.
- **In a session** (`Character/Network/NetworkedCorpseLoot`, on every networked enemy):
  - The take is asked of the server.
  - The server gives each piece to the first player to ask. It checks that the item is known, not taken yet, still worn by its own copy of the body, and that the asker is within 12 m.
  - It tells every machine, so the piece comes off every copy of the body and goes into the taker's inventory alone. What no longer fits there by then ("take all" asks for each thing that fits by itself) lies at the taker's feet (2026-12-03: it was lost).
  - The message is buffered, so a later arrival finds the body as it is now.

- **What a body carries** (2026-11-24, `CarriedLoot`): a hobo's spare bottles are listed with what he wears; the same item may be listed, and taken, more than once (the server counts the takes). Since 2026-12-03 that list is everything he has, his weapon and clothes too, each thing with its state (`Items/ItemToken`, docs/HOBO_TALK.md): a broken bottle is taken broken.

Tests: `CorpseLootPlayTests` (the swordsman's helmet listed, in reach from beside him, taken into the inventory and off his head; a player's body and a bare body are not loot), `NetworkedPlayerStateSyncPlayTests.AFallenEnemysHelmetIsTakenOnceAndComesOffOnEveryScreen` (real sockets). Pictures: `CorpseLootCapture` (`corpse-loot-window.png`, `corpse-loot-taken.png`).

Next (queued, owner 2026-11-06, docs/ARMOUR.md): armour on a part makes it harder to cut off, and a part that comes off anyway drops its armour as the real item.

## The prompt

Since 2026-10-31 a container looked at in reach names itself under the crosshair with `[E] Search`, as an item lying in the open names itself with
`[E] Take  [F] Inspect` (docs/ITEM_INSPECT.md).

## Not done

Searching time (instant now; docs/LOOT_AND_BUILDING_LEVELS.md asks whether a few seconds of risk is wanted), locked containers and keys, putting things
back in, loot tables by room and furniture (the Zomboid distributions, for the generated buildings), sounds for drawers and doors, a gamepad's buttons.

**Putting things in** is built for one's own furniture (2026-12-02, docs/HOMES.md), in its own window; the Old Guy's furniture is still only searched.
