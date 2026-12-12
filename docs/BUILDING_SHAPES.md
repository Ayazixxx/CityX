# Building shapes

Asked 2026-10-08, after seeing a procedural "gigacity" and Unity's Megacity: "all sorts of different buildings shapes and sizes in my city some normal some wonky some round some square some L shaped you named it". No flying cars.

## What the references taught

- **Silhouette beats surface detail.** The cities that read as real from the air have towers on podiums, setbacks, blocks hanging over the street, and stacks of mismatched blocks, not just taller boxes. (Same lesson as `docs/FACADES.md`, Shamus Young's procedural city.)
- **Megacity / Megacity Metro** (Unity, Unity Companion License, URP + ECS, multi-gigabyte Git LFS repo) is hand-made modular sci-fi art: building = stacked modules plus thousands of props (signs, AC units, pipes, lights). Its assets are licensed for Unity projects only and are a different art style, so nothing was imported; the lesson taken is "many shapes and a dense, busy skyline".
- **Gigacity** (Ryan Sael, three.js/WebGPU, "100% code by Opus 5.5"): all procedural, no models or textures; tall stacked towers with overhanging blocks, heavy aerial haze, thousands of lit windows. The author states its code and look are his own; nothing was copied, only general techniques noted (haze, weathering, lit rooms) for a later look pass.

## How a shape is made (`World/Plan/Massing.cs` `Compose`)

Every building is still made of boxes, because the whole building generator (shootable windows, doors, stairs, rooms) works on a box. A lot's rectangle (width along the street, depth back) becomes one of:

| Form | What it is | Who gets it |
|---|---|---|
| Box | one box | most buildings |
| Stepped | tower on a podium and/or setbacks (the older `Split`) | towers, tall mid-rise |
| L / T / U | a bar on the street plus one or two **wings** going back, turned so their doors face the yard | low and mid-rise, ~half of them |
| Staggered | two blocks side by side, one set back and a different height | low and mid-rise |
| Twisted | a base you can enter, then 3-16 **sealed** stages each turned 4-9 degrees further, shrunk to stay in the lot | towers, tall mid-rise |
| Wonky | a base, then a pile of sealed blocks each turned up to 12 degrees and pushed off centre | same |
| Cantilever | a narrow shaft, and one big sealed block across it or slid off it, hanging out over the yard | same |
| Round | a 6, 8, 12, 16 or 20-sided tower you can enter, stood toward the street; half get one or two narrower sealed round crowns | same |

Rules, all tested in `BuildingShapeTests`:
- Every volume stays inside the lot rectangle (so nothing reaches a neighbour); every volume above the ground has its centre over the one it stands on.
- Blocks at street level touch but never overlap; they share one floor height so a wing meets the bar at the same level.
- **Contacts** (`BuildingSite.Contacts`, `PlanBuildings.ContactsBetween`): where one block stands against another, that stretch of wall, up to the other block's roof, has no windows (`WindowPlan.WithContacts`), balconies, fins or skyline lights.
- A wing's door never faces another block; it opens onto open ground (its yard, or the street for a staggered pair). Wings have no shopfront.
- **Sealed blocks** (`BuildingSite.Shell`): the turned, slid or overhanging blocks of sculpted towers are built as their outside only at every distance (no door, rooms, stairs or breakable panes), with a drawn underside. The base under them is a normal building you can enter.
- Deterministic: the turn angles come from literal tangent tables (no sin/cos), like the rest of the plan.

- A roof with a sealed block on it (`BuildingSite.RoofSealed`) has no stair up to it (`BuildingStairs.Layout.RoofCovered`): there would be nowhere to come out.

## Round towers (`World/Buildings/RoundFootprint.cs`, `View/Buildings/CityMeshBuilder.Round.cs`)

`BuildingSite.Sides` > 0: the outline is a regular polygon whose corners lie on the circle `Width` across (`Width == Depth`), side 0 facing the front with the door.
- **Every side is a short flat wall built by the ordinary wall code.** The buffers' frame is turned to each side (building turn, then side turn, out at the
  apothem), so `AddWindowedWall`, `AddDoorRow`, glass, frames, shopfronts and cracked panes work unchanged. A side's windows are window "wall"
  `WindowGrid.PolygonSide(i)` (side 0 = North, side i = 8 + i), so panes are keyed and shot like any other (`GlassDamage.TryRoundPaneAt`, `RoundAlong`).
- Floors: the middle square (`InnerHalf` = 0.70 x apothem, fits 6-20 sides) with the stair openings, plus a ring of quads cut along rays through every
  corner of square and polygon. Open plan (no partitions). Stairs are planned in the middle square. No basements.
- `cos(pi/N)` comes from literals (`BuildingSite.CosPiOver`) so the plan stays trig-free; drawing and hit-testing use Math.Cos/Sin.
- Approximations left on purpose: `BuildingAt`, the indoor trigger, rain cover and the map still treat a round building as its square (2R).

## Layout fix found by the new seed

`CityPlan.MarkEnclosing`: a block with another block (a stand-alone loop of road) inside its outline is left as open ground with its pavement, instead of one
huge plot laid over the island's buildings (seed 87650022, classic scale: a 432 m plot over six houses). `tools/cityplan -- overlaps [seed]` checks for
overlapping buildings and nested lots in seconds (run with `CITYX_CITY_SCALE=classic` to match the tests).

`BuildingShapeCapture` (Explicit, -Graphics) renders one of each near the spawn, in the city and alone ("studio" shots high above it), to
`Logs/CityShots/shape-*.png`.

## Rarer sculptures, and a box when a shape does not fit (2026-10-09)

- Twisted, wonky and cantilevered towers ("these weird stacked buildings") are now 1 in 100 buildings that could be sculpted
  (`Massing.OddStackChance`); round towers stay at 13% of the tall ones.
- `PlanBuildings.InsideLot`: if any block of a composed shape leaves the lot rectangle, the building falls back to a plain box. Found when downtown lots
  became street walls (no gap to absorb an overhang): a cantilever's shaft has a minimum width (`Massing.MinSide` 9 m x scale) that can exceed a narrow
  lot (whose own minimum is 8 m x scale), and poked 1 m into the next building. The shaft is now also clamped to the lot.
- `PlanBuildings.AnyBlockInWater`: a building is not built if any of its street-level blocks stands over a river channel the lot's corner checks missed.

## Next

- A filler for the open blocks (park, plaza) left by `MarkEnclosing`.
- Stronger weathering streaks, more lit rooms and signs at night. (Height haze is done: see `LIGHTING.md`.)

## Roof terraces (2026-12-10)

Owner, with pictures of a planted terrace on a setback, a rooftop lounge round a long fire table and a rooftop bar beside a lit pool:
"lets work on different rooftop/building types. make all of these roof types and building shapes possible to occur." Every flat roof was
a deck of air handlers behind a parapet. Some are terraces now (`World/Buildings/RoofTerrace.cs`, drawn by `CityMeshBuilder.RoofTerraces.cs` with
`CityProps.Terrace.cs`).

| Kind | What is on it |
|---|---|
| **Garden** | pale stone paving; beds of planting and small trees in planters along its edges; sofa nooks behind timber screens, cafe tables with chairs, a round tree bench |
| **Fire lounge** | a timber deck; a long fire table down the middle (stone plinth, timber top, a trough of fire); red-cushioned sofas along one side, cafe tables along the other |
| **Pool lounge** | stone paving; a long raised pool down the middle, lanterns along both its sides, sofas at the edges; downtown only |
| **Green roof** | a mat of growth over the deck with a gravel edge, nothing to sit on |

- **A pavilion** stands at one end of a furnished terrace with 13 x 7.5 m of clear deck: a glass room open all along its front, a flat
  roof on dark posts 3.8 m up (5.2 m beside a pool), a bar along its back wall, and a canopy of beams out in front on two posts.
- **Which roofs** (`RoofTerraces.KindFor`, every share mine): a flat roof behind a parapet, of an ordinary building that is no shed, with
  no mast or crown and nothing sealed on it. 20% of them in the core, 16% in the busy districts, 10% among the flats, 5% in the old
  town, none in the works or the outskirts; 2.2 times likelier where a block stands back on the roof (a tower on its podium, a set-back
  top: that strip of roof is what the first picture is). Of those: 40% gardens, 22% fire lounges, 18% pool lounges, 20% green roofs.
  Near the game's spawn: 424 of 3,146 roofs that could.
- **Where on the roof** (`RoofTerraces.Layout`, `LargestClear`): the biggest rectangle of deck clear of the stair's hatch, a
  billboard's legs, a tower top, the landing of the stair up the outside and the block standing on the roof; nothing if that is under
  8 x 6 m (a green roof: 5 m). The roof's plant keeps to the rest of the roof.
- **Decided from the building's seed on its own salt**: the plan is untouched (no seed reroll, no `PlanRevision`), only what is drawn
  on those roofs.
- **The world as it is**: nothing grows on Terraplex 9, so the beds hold dry twigs, the trees are the plazas' dead tree at half size and
  the green roof is straw-coloured; the fire, the pool, the lanterns and the pavilion's light glow only on a block with power, by night
  (the lit glass), and without power the fire is cold stones and the pool standing dark water. The pictures are lush and lit: this is
  my reading of the world, not the owner's ruling.
- **Sizes** are the player's (docs/PROP_SIZES.md): a sofa's seat 0.6 m up, a cafe table a metre, chairs and the round bench grown as
  in the plazas.
- **Far off**: the paving, the pavilion, the fire, the pool and the beds' boxes; the furniture only near.
- Not done: a glass or mesh rail in place of the parapet; people on them; the pool as water to wade in (it is a solid surface).

Tests: `RoofTerraceTests` (each kind's furniture; on 400 random roofs with things already on them nothing overlaps, hangs off or is laid
over what was there; the biggest clear rectangle; which roofs in the city, and more where a block stands back). `ExteriorDetailTests`
and `RoofBillboardTests` know a terrace's lights are on the roof. `RoofTerraceCapture` (PlayMode, `-Graphics`) renders one of each and a
setback's, by day and night, to `Logs/CityShots/roof-terrace-*.png`.

## Terraced and framed blocks (2026-12-10)

Owner, with the roof pictures, one of a tan stone office stepping up to a glass tower, and later one of a modern block at dusk ("another
image of a building shape i like its the one with the purple sunset"). Two more forms in `Massing.Compose`, and for the first time a shape
that says what its blocks are MADE OF.

| Form | What it is | Who gets it |
|---|---|---|
| **Terraced** | two to four stages of tan stone with small windows in a grid, each standing on the one under it and cut back from the SAME end by 3.5 to 7.5 m (the other end's wall runs straight up) and a little from the front, a glass box set in on the last. A stair seen from the street; every stage's roof a setback, so a terrace as often as not | a tenth (`TerracedChance`) of the taller blocks of the city proper (mid-rise, slab, tower; 38 to 120 m at the classic scale) that are neither sculpted nor winged |
| **Framed** | three blocks side by side filling the lot's width: a dark metal slab at one end, the lot's full depth and a storey taller, like a tower; the white main block with bands of glass, standing back 1.5 to 4 m; a low glass wing at the other end, a third of the height, coming forward to the street | 11 % (`FramedChance`) of the low and mid-rise blocks that have wings, in place of a staggered pair, where the lot takes three blocks and the building is four storeys or more (a staggered pair, as before, where not) |

- **A shape's facades** (`FacadeKinds`, carried on `MassVolume.Facade` into `BuildingParams.FacadeIndex`, which nothing used): stone
  grid, glass box, dark slab, white frame. `WindowGrid.PlanFor` gives the block that window style whatever its own roll (punched,
  curtain, punched, ribbon: never scattered, which the city has none of) and `BuildingLook.Dressed` those walls (tan stone, dark metal, white plaster); its glass, roof, trim and
  wear stay its building's own, and all the blocks of one building share one seed as the stages of a stepped tower do.
- **The plan changed** for the buildings that became these (and for no others: the framed block rolls its own dice, so a staggered pair
  that stays one is the pair it was), so `CitySeed.PlanRevision` is 3. The seed is the same.
- In the classic test city: 88 terraced and 47 framed blocks of 12,482 buildings. In the game's: 943 more volumes (37,013).
- **No balconies** on a block whose shape says what it is made of (`ApartmentFront`): the pictures have none.
- **The spawn**: the game's own city starts where it did (`tools/cityplan -- tutoriallot`: the same node, the same tutorial lot).
  The CLASSIC city's spawn moved about a hundred metres (the spawn is the junction with the most building volumes round it, and
  there are more), so every test that samples "near the spawn" looks at another neighbourhood. Three met something new there and
  were made to know it: an expressway's ramp lying on the ground is the ground under it (`BlockInteriorTests`); a window with the
  foot of an outside stair before it is not one to walk a body into (`RealCityWindowVaultPlayTests.ApproachClear`); and 31 % of
  balcony doors there have the stairs just inside, where 29 % had (`BalconyDoorsTests`, its bound a third now).
- Not built of the pictures: the chamfered corners and the glass atrium cut diagonally through the stone block (every shape is boxes);
  the louvres and the bridge of the framed one; its plaza of steps is the forecourts' (docs/OPEN_SPACE.md).

Tests: `BuildingShapeTests` (`ATerracedBlockStepsBackFromOneEndUnderAGlassBox`, `AFramedBlockIsADarkSlabAWhiteBlockAndALowGlassWing`,
`ABlockWearsTheFacadeItsShapeAsksFor`, `TheCityHasTerracedAndFramedBlocks`, and the rules every form keeps: inside the lot, standing on
what is under it, touching and not overlapping). `TerracedAndFramedCapture` (PlayMode, `-Graphics`) rebuilds three of each alone above the
city, `Logs/CityShots/shape-terraced-*.png`, `shape-framed-*.png`.
