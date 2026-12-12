# The size of things beside the player

Owner, 2026-12-10: "make all the "furniture", chairs, tables, tents, etc. make it all proportionately sized compaired to our
playermodel's size. right now a lot of these objects im encountering feel a bit small".

## The body things are sized to

2.6 m tall (`BodyRig`), but not a real person scaled up: the legs are a 1.8 m person's (the hip at 0.9 m, the knee near 0.5), the
torso is a metre long (shoulders at 1.9 m, 0.7 m across), the hands hang at 0.88 m. So:

| Thing | Sized to | Height |
|---|---|---|
| A seat's top | the knee | 0.6 to 0.65 m |
| A table's top | a little over the hip | 1.0 to 1.1 m |
| A counter, a dumpster's lid | the chest | 1.4 to 1.8 m |
| Anything walked under (an umbrella, a pergola) | over the head with room | 2.8 m and more |
| Anything lain in (a bed, a tent) | the whole body and a bit | 3.3 m and more long |

## What was found

- **Indoors** (`FurnitureKit`: the sofa, beds, dining chairs and tables, shelves, the car) was made 1.3 times life from the start.
  The chair's seat is at 0.64 m, the dining table at 0.98. Left as it is.
- **The street's furniture** (hydrants, meters, mailboxes, bins, benches, kiosks, bollards) was made to the player too. Left as it is.
- **What stands in the open spaces and yards was drawn at life size**: a cafe chair's seat at 0.46 m and 0.44 across (narrower than the
  body's hips), its table at 0.78, the umbrella's rim at 2.0 m (under the player's head), a picnic table at 0.77, cube seats and
  seat blocks at 0.45, a tent 2.6 m long and 1.5 high (the body's own height, and it could not sit up in it), a dumpster 1.3 m
  high, an oil drum 0.9.

## What was done

`World/Ground/OpenPropSizes.cs` says how much bigger than life each kind is made; `CitySurfaceBuilder.DrawPiece` draws it at life size and
grows it about its foot (`CityProps.Grow`), and the room it is given on the ground (`OpenPiece.HalfX`, `HalfZ`) grows with it, so
things keep clear of each other, of the kerbs and of the ways through as before (where one no longer fits, it is not put down).

| Times life | Kinds | Now |
|---|---|---|
| 1.4 | tent; cafe chair; cafe table with its umbrella and chairs | tent 3.6 m long, 2.8 wide, about 2 m high; seat at 0.64; table at 1.09; umbrella rim at 2.8 |
| 1.3 | picnic table, cube seat, seat block, round bench, bike rack, chess piece, dumpster, pallets, barrel | table 1.0, seats 0.6, dumpster 1.73 high, drum 1.17 (the indoor one is 1.2) |
| 1.2 | bollard light | 1.1 m |
| 1.15 | pergola | slats at 3.5 m |
| 1.0 | park bench, bin, kiosk, bollard, tower, dead tree, shade sail, chessboard, and what is drawn to the room it is given (planter, fountain, hoarding, rubble, name wall) | as they were |

**Mine, for the owner to change:** every factor in that table.

## Not done

- Nothing was walked up to by hand; the sizes were judged from pictures of each thing beside the body (`PropSizeCapture`, before and
  after).
- The shade sail's posts and the giant chessboard's squares were left; the tree in a round bench grows with its bench.
- Indoors was not touched. If a particular indoor piece feels small, it is one number in `FurnitureKit`.

Tests: `OpenPropSizesTests`; `OpenSpaceTests`, `OpenGroundTests`, `PedestrianStreetTests`, `BlockInteriorTests` (everything still
stands inside its ground, clear of the rest). Pictures: `PropSizeCapture` (Explicit, `-Graphics`) writes
`Logs/CityShots/prop-sizes-*-before.png` and `-after.png`.
