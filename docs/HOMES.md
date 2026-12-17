# Rooms of one's own, and furniture (first version, 2026-12-02)

The owner: "ok make the claiming rooms system with all the necessary parts, we can refine it later just make something to start with". Before it: "we
would have to make beds", and "the storage should be furniture. we can reuse the ones in the tutorial house and make a bunch more". From 2026-10-18: "first
you have to claim a room ... you must place a bed in it or something", and furniture is found in buildings and brought home.

## In the game
- **What can be claimed:** a floor's walled corner room (the one with a doorway of its own). Nearly every ordinary building has one on every floor; they go
  from a bedroom's size to 25 m across.
- **A bed claims it:** one put down from the bag, or one already standing there (E on it), which brings the room's other found furniture with it. One room
  for each character. The bed leaves last; taking it up gives the room up.
- **Found furniture:** 60 rooms in 100 have some, what suits the building (beds and wardrobes in flats and hotels, desks and filing cabinets in offices,
  crates and lockers in sheds), more in a big room. Hold E takes a piece into the bag, unless somebody is sitting on it. Gone is gone for everybody until the world is started again.
- **Putting down:** click the furniture in the bag; it is a ghost before you, green where it can stand and red with the reason where it cannot. E puts it
  down, R turns it, Esc stops. You go on walking and fighting. A piece with a back goes to the wall by itself.
- **Storage:** what has doors, drawers or a lid keeps things: E opens it and its window. Only the owner can. Empty it before taking it up (hold E).
- **Others:** anybody may walk in and see it all; nobody else can open, take or add anything. No enemies appear in somebody's room.
- **Finding it again:** a green house on the map and the minimap. `/home` goes there (a developer command until teleport crystals exist).
- `/furniture` lists the 25 pieces, `/furniture bed` gives one. `/claim` only says how claiming works now: the Godot prototype (a whole building at once,
  with a cutscene) is gone.

## How it is made
| Part | Where |
|---|---|
| The room, what fits, where a piece settles | `World/Homes/HomeRoom` |
| The pieces: size on the floor, height, back | `World/Homes/HomeFurniture`; the items and their slots are `Items/FurnitureItems` (a test keeps the two alike) |
| What stands in a room before anybody came | `World/Homes/FoundFurniture` (a function of the building's seed: never sent), `TakenFurniture` (what is gone, in memory) |
| Every rule, and the homes | `Character/Homes/HomeBook` |
| The file: `homes.json` beside the saves of characters, for each world seed | `Core/HomeSave` |
| What the player does, with the bag kept right on the way | `Character/Homes/Homes`, `HomeStorage`, `FurniturePlacing`, `HomeThing` |
| Online | `Character/Network/HomesNetwork` |
| What is seen | `View/Homes/*`, drawn by the Old Guy's `FurnitureKit`; `UI/Hud/StorageWindowView`, `HomePromptView` |

**A new piece:** its shape in `FurnitureKit` (and `FurnitureKind`), a line in `HomeFurniture.All`, a line in `FurnitureItems.All`. `HomeBookTests` says if its
size on the floor is not the drawn one. To be found in the city it also goes in a list of `FoundFurniture`.

**Online:** a player asks, the server's `HomeBook` decides and keeps the file, the asker is answered and everybody is told the home as it now is, without
what is kept in it. The server checks that the body is by the room (8 m), whose character it is (its own record), how often they ask, and every rule again.
A piece given, or refused and coming back, to a bag that has filled up meanwhile takes the place of a thing that can lie in the street, which is set down
(`Inventory.PutStackMakingRoom`, 2026-12-03).

**Another world seed:** the homes of other seeds stay in the file, hidden, with what is kept in them. A reroll of the city therefore loses nobody's things
from the disk, but they cannot be reached. Something for the real launch: the seed must stop changing, or the things be given back.

`HomesCapture` (Explicit, `-Graphics`) renders the rooms, the ghost, the storage window, the map and every piece.

## Not done
- Doors that lock; raiding; a whole building (cleared, with electricity); a limit of beds and followers sleeping in them.
- Dragging or carrying big furniture, alone or with a friend (owner, 2026-11-01): for now every piece goes in the bag.
- Loot inside found furniture: it opens only once it is yours.
- Pictures of the furniture in the bag: its name stands there.
- The server takes the player's word that a thing they put in was in their bag (dropping a thing has the same hole, docs/DROPPED_ITEMS.md).
- Teleport crystals to the bed, and waking up there.

## Flats (2026-12-03)

In a building laid out by a floor plan (blocks of flats; docs/BUILDING_TYPES.md, step 3) there is no corner room: **a home is a whole
flat**. `HomeRoom.Of(site, floor, number)` gives the flat that goes by the number of its first room (`InteriorPlan.RoomNumber`), with
its rooms as `HomeRoom.Rooms` (`RoomShell`); `HomeRoom.At` finds it from any of its rooms. A bed anywhere in it claims all of it, with
everything found in all its rooms; furniture goes down in any of its rooms, on one room's floor (not across a wall), off the floor
kept clear inside its doorways. The found furniture is each room's own (`RoomFurnishing`): a piece's number is its place in the flat's
list, room after room. A corridor, an entrance hall, a mail room or a store is a `HomeRoom` too, so what is found there can be carried
off, but `Claimable` is false: "Nobody can live here." `HomeRequest.Room` and the furniture-taken message carry the room number (1,
the corner room, when it is left out).

## Seen from the street (2026-12-11)

Owner: "instead of furniture just appearing in a room that was seemingly empty before breaking the window and entering, how can we make
furniture in the rooms be visible from the outside looking in without any major repercussion for performance".

**What was wrong.** The pieces a player uses (`HomeFurnitureView`) are whole objects: a mesh, a collider, a door or drawer each with its
own, the thing E works. A storey has 50 to 150 of them, so they are made only for the one building the player is in or within 10 m of,
a flat a frame. From across the street every room was bare, and filled as one walked up to its window.

**What is drawn now.** Wherever a storey's inside walls are built (`StoreyDetailRules`: within 45 m of the building, the storey level
with the viewer and one up and down), everything found on it is drawn as ONE mesh (`View/Homes/StoreyFurniture`, stood by
`StoreyFurnitureView`): every piece whole and shut, in the building's frame, in the buildings' own material, with no collider and
nothing to open. A building with no floor plan has its corner rooms' pieces the same way. The same boxes in the same places as the
pieces a player uses, so the change of hands is not seen: rendered from the same spot the two pictures are the same to the pixel
(`StoreyFurnitureCapture` logs how far apart they are; a bathroom cabinet's mirror is the one thing that differs: from afar it is a
pale pane).

- **A room changes hands within a frame.** Each piece keeps its own run of the mesh's triangles. While a room's own pieces stand
  (`HomeFurnitureView.ShownChanged`), its run is left out; as they go it is put back; a piece somebody carried off
  (`TakenFurniture`) is left out alone; a room that is somebody's home is left out whole (its own pieces are stood from 90 m).
  Only the index list is written again, in `LateUpdate`, after everything that stands or drops a room that frame.
- **What it costs** (classic city by the spawn): a storey is about 54 pieces, 5,500 triangles, 11,000 vertices (the most 15,400
  triangles); at the busiest spot looked at 22 storeys were drawn, 121,000 triangles in 22 objects. A storey is worked out on a
  worker thread (5.8 ms the first time, plans and all) and stood one a frame (under 0.6 ms on the main thread); the look round
  for what is wanted is 0.2 ms every 0.3 s. No frame rate was measured in a built game.
- **Where it stops.** Past 45 m, and two storeys and more over or under the viewer, a storey has neither walls nor furniture. By day
  the glass hides that (docs/DOORS_AND_WINDOWS.md, "One way by day").

Code: `View/Homes/StoreyFurniture` (the mesh and its runs), `StoreyFurnitureView` (made by `CityStreamer` as it wakes),
`FurnitureKit.AddShut`, `StoreyDetailRules.BuildingsRound` / `Storeys` (shared with the walls), `HomeRoom.HasCornerRooms`.
Tests: `StoreyFurnitureTests`, `StoreyFurniturePlayTests`. Pictures: `StoreyFurnitureCapture` (`-Graphics`; `CITYX_SHOT_TAG` names
the set): a flat from the street and level with it, with nothing drawn from afar and with it; the room from just outside its window
both ways; the glass from 50 m as it was and one way; and out of the room's window.
