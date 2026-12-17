# The layered city (Chongqing) and the railway: a plan (2026-10-15)

**Nothing in here is built yet.** The owner asked for it on 2026-10-15: *"I want to make our city more chongqing like with layers to stand out
from the other mass amount of procedurally generated city games being made right now with claude code. research chongqing city architecture
and how they utilized the layered city approach. also start planning for the railway/train system."* And the rule that governs all of it:
*"make everything walkable and functionable as a pedestrian not just look good."*

Seven reference images came with it: four of a dark, foggy concrete city seen from below (stairs climbing between towers, footbridges at
several heights, a catwalk along a slab, cables across the gap); a photo of a footbridge between two apartment blocks at mid height landing
on a stair tower, a playground in the courtyard under it; and two of Liziba, the monorail on its viaduct threading between hillside towers
and through one of them. The earlier direction (`docs/` history, 2026-08-10) said of the dark concept art: *"the architecture not the
lighting"*; this plan keeps to the architecture and asks about the fog at the end.

## 1. What Chongqing actually does

Chongqing stands on ridges between two rivers; the ground drops hundreds of metres within a few hundred metres sideways, so there is no single
ground level and the grid never worked there. What came of that, from the research:

- **A building has front doors on several floors**, one per road it touches. The plaza at Kuixing Lou looks like ground and is the roof of a
  22-storey building, with the other road 22 floors below ("the plaza that doesn't know which floor it is on").
- **Hongya Dong** is an 11-storey stilt complex down a river cliff: you walk in from the upper road, down through it, and out onto the lower
  road 75 m below; a 12 m steel stair joins it to the bridge beside it.
- **Stair streets.** Shibati (the Eighteen Steps) and its lanes drop several storeys in 400 m: stairs that are streets, with shops on them,
  and walkways that pass through buildings.
- **Footbridges between apartment blocks** at the third or fourth floor, landing on a stair tower or on a block's open walkway (the owner's
  photo): the bridge is the street for those floors; the ground under it is a courtyard.
- **Escalators as streets.** The Huangguan escalator is 112 m long and climbs 53 m, from the railway station up to the metro; the Wushan
  network stacks 21 escalators, 8 lifts, 4 moving walkways and footbridges up a 242 m hillside.
- **The monorail (Line 2):** 30 km, 25 stations, 2.4 km of it underground under the downtown, the rest on a viaduct along the Jialing river's
  cliff and between the hillside towers. **Liziba** station is inside floors six to eight of a 19-storey block (built round the line, with
  sound-absorbing walls); the Niujiaotuo interchange is an open-sided corridor from one line to the other above it. Four- to eight-car
  straddle-type trains. Line 3 crosses it, elevated too.
- **Green on every slope.** Retaining walls and embankments are overgrown (the owner left nature out of the World Gacha pass, see section 5).

Sources: Hongya Cave (Wikipedia), parametric-architecture.com on the "8D city", Liziba station (Wikipedia; the Chongqing municipal site),
Line 2 (Wikipedia; urbanrail.net), Huangguan Escalator (Wikipedia), elevatorworld.com on the Wushan escalators, the Shibati guides.

## 2. What we already have, and what is missing

Have: hillside terrain with streets that tilt and terrace (`docs/HILLSIDE`, `CITY_SCALE`), stairs in every building up to a roof hatch,
climbing and mantling onto any ledge, window vaults, apartment blocks with open walkways along one side and balconies on the other, the
expressways on viaducts with piers (`ExpresswayPlanner`: a pure layer over the street plan, which is exactly the shape a railway needs), a
streamer that draws near chunks in full and far ones as shells.

Missing, in Chongqing's terms: a second ground level anywhere; stairs that are streets; footbridges between buildings; outside stairs on
buildings; any rail.

## 3. The plan, in phases (each one walkable, each with a test that walks it)

Every phase is pure plan data first (a function of the seed, so every machine lays the same thing), then mesh and collider, then a PlayMode
test that puts the 2.6 m body on it and walks it end to end, then a capture to look at.

**L1. Two grounds (the terrace street).** Where the ground is steep enough (a drop of 8 m or more across a block), the plan lays an UPPER
street and a LOWER street on either side of a retaining wall instead of one tilted street. The buildings between them get a door on both: the
lower street's door at their ground floor, the upper street's at whatever floor meets it (a short building's roof becomes the upper street's
pavement: Kuixing Lou). Between the two streets every 120-180 m, a **stair street** 4-5 m wide with landings every 3 m of rise, handrails,
shops' doors onto its landings (Shibati). This is the signature; it is also the hardest: the lot planner, the door planner and the stairs
inside the buildings all have to agree about which floor meets which street.

**L2. Footbridges.** Between two blocks facing each other across a street or a courtyard, at a floor both have (an apartment block's walkway
floor, an office floor's corridor), a concrete bridge 2.6-3 m wide with 1.2 m parapets, 6-10 m up; at each end either a door into the
building's floor or a stair tower down to the pavement, so a bridge is never a dead end. Pure: `FootbridgePlan.For(siteA, siteB)` from the
two seeds, only where both sides have a floor at that height, never across an expressway's line. Several heights in one view where the
blocks are tall (the concept art's "three or four levels of bridges"). Rail-free rooftops joined by short bridges where two roofs are within
a metre of each other.

**L3. Outside stairs.** Zigzag switchback stairs on the blank side walls of slabs (the concept art): street to roof, a landing at every
floor with a door into that floor's corridor or walkway. The same stair kit as inside (`BuildingStairs`), outdoors, with railings.

**L4. The railway.** An elevated line in its own corridor, laid like the expressways (ring and radials, in the plan, pure): a twin-track
viaduct 10-14 m up on piers (Line 2's viaduct), with a 1.2 m maintenance walkway and railing along it so the whole line can be walked
(the owner's rule; a bare monorail beam cannot be walked, so this is a metro-style deck carrying the beam). **Stations** every 700-900 m:
a 4 m platform each side, a roof, stairs down and a long escalator (walkable as a stair, moving later) to the street, a footbridge from the
platform into the nearest tall block's floor (every station is also an L2 bridge). **One Liziba every few kilometres:** where the line and a
tower of 12 floors or more share a chunk, the line passes through the tower at its 3rd-4th floor, the station inside it, the floors above and
below untouched. Trains come later: a timetable that is a pure function of the world clock (so every client sees the same train in the same
place without sending it), 4-car straddle trains you can board, which is the game's fast travel. First the line, the stations and the walk.

**Owner, 2026-11-30**, with four photos of Chongqing's monorail (`docs/research/railway_2026_11_30/`: Liziba from above, from below, at
night, and a curve between housing towers): "would it make sense to make the train system right now. it would be cool if it could go through
buildings like chongqing". My answer: yes, right after the districts (`docs/BUILDING_TYPES.md`), in one world-seed reroll with them, because
stations belong in district centres; the through-building station is a building type of its own. Order proposed: districts, the line and
stations (Liziba included), trains, then building variants and furniture. Open: monorail beam as in the photos (a parkour balance beam) or
a walkable metro deck (question 2 below); the order.

**L5. Green slopes.** Retaining walls and embankments overgrown; the owner left nature out of the World Gacha pass, so this waits for a yes.

## 4. Order and cost

L2 first (a few days: it is additive, cheap to generate, and reads as Chongqing at once), then L4's line and stations (the expressway code is
most of it), then L1 (the big one; a week or more, it changes the lot planner), L3 alongside L1, L5 last. Each is a world-seed reroll.
Performance: a footbridge is a few hundred triangles; the rail deck about the cost of an expressway (there are already 35 km of those);
stations a building's worth each.

## 5. Questions for the owner

1. **The fog.** The four concept images are dark and foggy; the earlier instruction was "the architecture not the lighting". Keep the game's
   current light and air, or go darker and foggier in the layered districts?
2. **Monorail or metro?** A straddle monorail's beam is not walkable; the plan above puts the monorail's beam on a walkable deck. Or a plain
   elevated metro with two tracks and a walkway, which is what you can walk along.
3. **How much of the city is layered?** Only the steep districts (Chongqing is layered where it is steep, flat where it is flat), or
   everywhere?
4. **Green slopes** (section 3, L5): yes or no.

## Built so far

**L2 footbridges (2026-10-15, `World/Bridges/Footbridges.cs`, `View/Buildings/CityMeshBuilder.Footbridges.cs`).** Between two ordinary blocks of three floors or more
facing each other across a street 5-34 m wide (not round towers, sealed blocks, wings or set pieces; never on a wall of balconies or a walkway,
a party wall, or where an expressway runs): a 2.8 m concrete deck with 1.25 m solid parapets and a handrail, from a doorway in a floor of one
into a doorway in the matching floor of the other (the floors within 1.6 m of each other, the deck sloping between at no more than 1 in 10;
floor 1 at the lowest; its underside at least 5.2 m over the street). The doorway takes the window's place and is a pair of glazed doors (or one
door where the column is narrow) that opens like a balcony door, onto a floor clear of the stairs. Blocks of eight floors or more get a second
bridge three or more floors higher 40 % of the time. Shares of facing pairs: downtown 55 %, busy streets 50 %, homes 40 %, old town 35 %.
The lower-numbered block of a pair decides and draws the deck; the other finds it among its neighbours, so both agree. Near the spawn on seed
91736402: 193 bridges (71 downtown, 109 on the busy streets). Tests: `FootbridgeTests` (placement, floors, clearance, both ends agreeing, the
doorways, the deck drawn), `FootbridgeWalkPlayTests` (a body walks a deck end to end), `FootbridgeCapture`.

**Bridge doors fixed (2026-10-16, owner: "doesnt let me open sliding glass doors bridges connecting buildings", and the door "being blocked by the
buildings decals/architecture make those go away around the glass door").** The door interactor (`View/BalconyDoorInteractor.FindNear`) only asked
buildings whose BACK wall was near for their doors (the flats' balcony doors are all there), so a bridge's door on a front or side wall was never
found: neither E nor walking into it did anything. A building with a bridge is now asked whenever any of its walls is within reach. And a bridge's
LANDING on its wall -- the deck's width (or the door's, if wider) and 0.35 m either side, from under the deck to 0.35 m over the door's head
(`CityMeshBuilder.BridgeLanding`) -- is kept clear of everything the facade hangs out from the wall: the piers (`FacadeOrnament`) and the cast fins
(`BuildingDecor` ribs) stop under the deck and start again over the door (`NextBridgeLanding`), and the lit blade
signs, placed by their own dice, are left off where they would stand in it (a blade sign stood beside one door; the random single balconies, whose rail
stood across another, were removed altogether on 2026-10-16).
Tests: `FootbridgeDoorwayTests` (197 bridge doors near the spawn looked at from their decks, 115 on facades with piers or fins: rays across each
doorway from 1.5 m out reach the wall), `FootbridgeDoorPlayTests` (E opens and shuts a bridge door on a front or side wall; walking down the
deck opens it and the body walks into the building), `FootbridgeCapture` (`bridge-door-shut` and `bridge-door-open`, from the deck).

**Footbridges, second pass (2026-10-16): shapes, flights, rails, higher, and stairs down to the street.** Owner, with four reference images (dark
concrete towers, catwalks with post-and-rail railings crossing on the slant, zig-zag stairs climbing between buildings, a curved catwalk): *"ive
noticed the sky bridges are often times very low, make these have a lower chance of appearing closer to the surface and a higher chance of
appear on taller buildings. I also want to make the sky bridges more intricate ... more variety in angles/curves/turns, make them have different
types of guard rails ... make more staircases throughout the city overall, and have some of them connect to the sky bridges."*

- **Higher.** A pair's chance is the district's share times `TallFactor` of the shorter block's floors (rising as the floors over two to the
  power 1.5 since 2026-10-16: three or four floors a twelfth of it, eight two thirds, ten the whole, twelve and up 1.4 times; it rose in a
  straight line before, and on seed 45678679 fewer than half the bridges near the spawn joined blocks of eight floors; now 52 of 82); a bridge's floor is drawn weighted by its deck's clearance over the street (`HeightWeight`: 8 m clear a
  fifth as likely as 30 m and up). Pairs of eight floors or more get a second bridge half the time, of sixteen a third a third of the time,
  each three or more floors above the last. Near the spawn: mean clearance 30.5 m, 8 % of bridges under 12 m.
- **Shapes** (`BridgeShape`, by district): STRAIGHT across; ANGLED to a doorway along the other wall, 10-40 degrees off square, the deck's ends
  cut along the walls; DOG-LEG out square onto a landing by each wall and across between them on the slant (20-70 degrees), mitred at the
  turns, a PIER under each landing where the ground there is not a road; S-CURVE square out of one doorway and square into the other (a cubic
  sampled every 1.6 m). A straight or curved span over 24 m gets a pier in its middle the same way. Any shape that will not fit falls back to
  straight. The path (`BridgePath`: points along the walking surface, per stretch deck or a flight) is what is drawn, walked and tested.
- **Flights.** Two floors more than 1.6 m apart (up to 9 m, about two storeys) are joined by steps in the bridge's straight part (the dog-leg's
  middle): risers at most 0.22 m, treads 0.36 m, a landing every 18 steps (4 m; the building code's 12 ft between landings is 4.75 m at the
  game's 1.3x), level deck either side. 36 of the 108 bridges near the spawn have them.
- **Rails** (`BridgeRail`, by district): a concrete PARAPET with a handrail; a catwalk's RAILS (posts every 1.6 m, top and middle rail, toe
  board); PICKETS (balusters every 0.14 m between a top and a bottom rail); MESH panels between posts; industrial PIPE rails (three pipes,
  posts every 2 m). Far off the open kinds are a plain panel. **Decks** (`BridgeDeck`): a concrete slab, or a STEEL catwalk plate on two beams
  (often downtown with open rails, most of the time in the industrial districts).
- **Street stairs** (`StreetStair`): the pair's lowest bridge, where it leaves its wall square, often gets a stair from the deck's side down
  along that wall to the paving: a STRAIGHT RUN of flights hugging the wall where the deck is 16 m or less over the paving and the wall has
  room; else a ZIG-ZAG TOWER against the wall (flights doubling back on two lanes, a landing across both at each end, rails between the lanes,
  along the outside and round the landings' ends, posts to the ground), up to 45 m (its steps counted for the paving at its foot as finally placed: a 0.226 m riser once slipped past the 0.22 m limit). Never over a road or into another building, never into the
  ground on the way down, clear of a wall's corners; on a front only where the street storey is plain (no shop front, no entrance stairs) and a
  good stride clear of the door. The bridge's rail on that side is open where the stair leaves it. 8 near the spawn, 7 of them towers.
- **The facade keeps clear** of each bridge's landing on its wall (as wide as the deck meets the wall: wider on the slant) and of each street
  stair's run (`Footbridges.ClearingsOn`; the piers, fins and blade signs stop and start again round them).
- Tests: `FootbridgeShapeTests` (every shape, rail and deck built near the spawn; every path walkable in plan: ends on the walls, decks no
  steeper than 1 in 10, steps no higher than a riser and a tread deep, turns only at landings, clear of every other building and of the
  street, piers off the roads; the bridges high and favouring the tall blocks, against the share of tall blocks round about (seed 19077151: 47 % of the bridges join blocks of eight floors where 34 % of the blocks are that tall); the street stairs along their walls onto the paving, off the roads, the facade clear of
  them), `FootbridgePathWalkPlayTests` (a body walks a dog-leg, a curve, a slanted bridge and a bridge's flight door to door, and climbs a
  straight street stair and a 19.6 m tower from the paving onto the deck), `FootbridgeTests` and `FootbridgeDoorwayTests` updated (stairs may
  join floors further apart; the doorway is looked at along the deck), `FootbridgeVarietyCapture` (bridges-*.png: each shape, each rail, the
  flights, a street stair and a tower).

**Footbridges, third pass (2026-10-23): three kinds, and the enclosed ones make their two buildings one.** Owner, with a photo of Chongqing's
bridges between two grey apartment blocks (walled, roofed, long window slots with no glass): *"make it so the sky bridges can also be connected
by building like in the image attached. make multiple types of sky bridges that can occur. I want the ones that exist now to occur sometimes,
but i want more that are fully indoor like the buildings they stem from and have windows too, as they apart of the indoor rooms they stem from.
No entry door needed in between these types ... the other type i want still have roofs and long window like spaces similar to the image
attached ... no glass in the windows they are kind of a hybrid"*, and then *"if they are going to be the 2 or 3 type then the buildings
connected should be the same color"*.

- **Kinds** (`BridgeKind`, drawn by district from the pair's dice): OPEN, the deck and rails above (downtown 35 %, busy streets 40 %, homes
  35 %, old town 50 %, works 60 %); ENCLOSED, a corridor walled and roofed with a long glazed window down each side (downtown 45 %, busy
  streets 30 %, homes 25 %, old town and works 15 %); BREEZEWAY, the same corridor with its long windows open to the air between concrete
  piers, the photo (homes 40 %, old town 35 %, busy streets 30 %, works 25 %, downtown 20 %). A corridor keeps the bridge's shape, flights and
  piers; a street stair still leaves it where it would leave the deck, through a gap in its wall.
- **The corridor** (`Footbridges.Corridor*`): the 2.8 m deck with a 0.16 m wall on each edge (2.48 m clear between them), a 0.25 m roof slab,
  headroom the lower of the two buildings' window rows less the door head (3.1 m or so, 3.6 at most; a row too low for 2.75 m gets the open
  deck); the window from a 1 m sill up to 0.45 m under the roof, in 1.8 m bays between 8 cm mullions (glazed, each bay its own clear pane, in
  the dark glass buffer so it is in the collider: a body cannot walk through it; it breaks like a window, docs/DOORS_AND_WINDOWS.md) or 35 cm piers (open). An enclosed corridor's floor,
  walls and ceiling inside are the pale of the rooms it joins (`InteriorLooks`), lit as the outdoors is (its windows are all round it; a room's
  indoor shade would leave it dark by day); a breezeway is concrete inside like out. Far off, plain walls and the roof.
- **The mouth.** A corridor is part of the rooms it joins: its end in each wall is an open doorway its own clear width and headroom
  (`BalconyDoorKind.Opening`: the wall is cut and its reveals drawn, nothing hangs in it, the door interactor passes it by, the glass counts
  every cell it passes through as a door cell), where an open bridge keeps its pair of glazed doors. An air conditioner under the window above
  a mouth would have hung into it (a mouth is nearly a row tall): nothing is hung in a bridge's landing (`CityMeshBuilder.InABridgeLanding`),
  and the facade's piers and fins keep clear up to the corridor's roof (`Footbridges.ClearingsOn`).
- **One look.** A building joined by a corridor to a lower-numbered building wears that building's look -- wall and base materials and tints,
  bands, trim, roof, frames, glass tint (`BuildingLook.For(world, site, style)`, `Footbridges.SharesLookOf`): the lowest-numbered such
  neighbour decides, and what it wears in turn, so a chain of corridors is one colour from end to end; the corridor itself is drawn in it. A
  building with no corridor keeps its own.
- **The world seed was rerolled** to **80469103**, chosen with `tools/cityplan -- hillseeds` and `stairlanes` among the hilliest seeds for
  the stairs near the spawn (21 stairways and 21 step streets within 1 km; the old seed had 27 and 22). Near the spawn: 52 bridges, 24 open, 21 enclosed, 7 breezeways; 26 buildings wearing a corridor neighbour's look.
- Tests: `FootbridgeKindTests` (every kind near the spawn, a corridor's headroom; its mouth an open doorway the corridor's width and headroom
  at both ends, every cell it takes a door cell, and both buildings in one look; a building with no corridor in its own look and a chain in
  the first building's; built with a roof at the headroom and a wall either side at the clear half width, the enclosed one's window band glass
  all along and the breezeway's open; the facade clearing up to the roof), `FootbridgeTests` and `FootbridgeDoorwayTests` updated (an open
  bridge's door opens, a corridor's mouth is an Opening; `MeshRays` is the shared ray helper), `FootbridgePathWalkPlayTests` (a body walks an
  enclosed corridor and a breezeway mouth to mouth), `FootbridgeVarietyCapture` (`bridges-kind-{enclosed,breezeway}[-turning|-flight]-{up,side,inside,mouth}.png`).

**Stairways, step streets and hills (2026-10-16): the stairs that are streets, a first part of L1.** Owner, the same message: *"make
more staircases throughout the city overall ... san francisco has a lot of randoms staircases that go up hills and stuff in intricate ways
study how they do it, maybe make the terrain more hilly overall."* What San Francisco and Pittsburgh do (Wikipedia, "Step street"; KQED's
Bay Curious on the city's 600-900 public stairways; the Pittsburgh city steps guides, some 700 sets, about 450 on structures and 350 set
into sidewalks): where a street would be too steep, or a block too long to walk round, a stair takes its place -- a flight of its own
between two streets at different levels, straight up the slope with landings where it eases (the Lyon Street Steps, 332 steps in paired
flights with clipped hedges; the Filbert and Greenwich Steps through gardens; the mosaic 16th Avenue steps), or the pavement itself built
as steps on a steep street (22nd Street at Vicksburg, a 31.5 % block). Concrete or stone, a handrail on posts down the middle.

- **Hills** (`PlanFields.Hillock`, SUBVERSION_CITY.md): the game's own city was almost flat (its rolling ground stretched with the varied
  scale's footprint: half the streets under 1 %); it now has San Francisco's hills, 90 m high about 900 m apart in the hilly districts.
  The world seed was rerolled to **45678679**, chosen among 3,000 (`tools/cityplan -- hillseeds`) for hills round the spawn: 37 % of the land
  within 1.5 km of it on a hill.
- **Stairways through steep blocks** (`World/Plan/StairLanes`, chosen after the malls and plazas, before any lot is cut): a block whose paving
  climbs 5 m or more straight across it, at 8-48 %, gets (three times in four, none within 90 m times the square root of the district's scale
  of another) a stairway 4.4 m wide straight across from the lot line on its low side to the lot line on its high side: the steepest square
  crossing from points along each side, the far side within about 12 degrees of square, the whole corridor and its lots' clearance inside the
  block, clear of the expressways. The block's land either side is cut into lots on its own (`LotSubdivider.PushBesideStairway`: the lot line
  clipped 0.6 m beyond each edge, the cut facing the stairway), so it runs between the buildings from one street's pavement to the other's.
  Its steps follow the ground (`StairLanes.Profile`): a step up of 0.2 m where the ground at a tread's far edge has climbed half a riser, a
  step down where it has fallen as much, a level 0.36 m tread where it is flat (0.28 m where the flight has fallen a riser and a half behind
  a steep slope), a 1.8 m landing after every 18 steps up, a level pad at each end; the pads climb nothing, so what the flights end short of
  the top is made up from the top down, a level tread turned into a step at a time without making a flight longer. Drawn
  (`CitySurfaceBuilder.StairLanes.cs`): concrete treads, each a block down past the ground, the ground and the block's paving cut away under
  the corridor; a retaining face up to the paving either side where the stairs sink into the slope; a handrail on posts every 2.4 m down the
  middle; a concrete planter of bare earth either side of each landing (the planting waits for the owner's yes on green); a parapet 0.9 m
  over the paving along a side where the paving stands more than 0.6 m over the stairs (cut into a slope across it). The sidewalk's bins,
  hydrants and cabinets keep out of its ends. A stairway whose treads would stray more than 1 m from the paving along its middle (too steep
  for its flights: one sank 5 m into a trench) is not taken. On seed 45678679: 177 in the game's region (18 within 1 km of the spawn, mean
  118 m long and 19 m up, the middle at most 0.3 m under the paving), 118 in the classic test region.
- **Stepped sidewalks: built and taken out the same day.** For a few hours a sidewalk beside a street whose kerb climbs 14 % or more was laid
  as steps (22nd Street at Vicksburg); the owner, with two screenshots of one beside a steep road at the spawn: *"the along side the road
  stairs look like shit and serve no purpose get rid of them"*. The sidewalks beside steep roads are sloping paving again, as before
  (`StepStreetTests` checks the sidewalks of the steepest streets near the spawn are the smooth slope).
- **Step streets** (`World/Streets/StepStreets`): an ordinary street (not an arterial, a boulevard or a bridge) climbing 21 % or more from junction to
  junction over 15 m or more -- where the car stalls, and steeper than San Francisco built streets to be driven -- is steps from the junction
  plate at one end to the plate at the other, the Vallejo, Filbert and Lyon Street way: the carriageway's width of concrete treads on the
  stairways' profile (pads of 1 m at the ends), a row of bollards across each end's pad closing it to cars, and on a wide street a terraced
  concrete planter of bare earth down the middle splitting it into two flights, each with a handrail (`CitySurfaceBuilder.StepStreets.cs`);
  no asphalt, paint or barricades. Its sidewalks stay sloping paving; the steps close their sides against them (a retaining face up to the
  paving where it stands over a tread, a parapet on the sidewalk's edge where the drop passes 0.6 m) and the kerb is not drawn along the
  steps (`CitySurfaceBuilder.OffTheSteps`). Not a street an expressway ramp or exit lands on, and not one steeper than any flight climbs (its
  stair must meet the road at both junctions and keep within 0.75 m of it all the way: a street down a river bank sank 13 m under its own
  road; such streets stay roads). A steep street is no pedestrian street (tables and trees on a slope); no garage or car park is put on a lot
  whose front is a steep street (`PlanBuildings.FrontsSteepStreet`).
- **The world seed was rerolled again**, to **19077151** with the stepped sidewalks' removal: the most stairs near the spawn of the hilliest
  seeds (`tools/cityplan -- stairlanes`): 134 stairways in the game's region (27 within 1 km of the spawn) and 101 step streets (22 within
  1 km); in the classic test region 125 stairways and 146 step streets.
- Tests: `HillTests` (31 % of the land within 2.5 km of the origin on a hill at the game's scale, 17 % of it 14 % or steeper; no hill by the
  water; the ground never near the fall-through rescue), `StairLaneTests` (every stairway on its block's lot line at both ends, inside its
  block, steep enough; its treads contiguous, a riser at most apart, no flight over 18 steps, within 1 m of the paving; no lot or building on
  one; the treads built and nothing of the ground over them), `StepStreetTests` (every step street steep, none a pedestrian street; its
  treads plate to plate, a riser apart, within 0.75 m of the road and meeting it at both ends; built as steps with bollards and no asphalt;
  the sidewalks beside the steepest streets smooth sloping paving; no garage or car park opening onto one), `StairLaneWalkPlayTests` (the
  real player controller climbs the stairway nearest the spawn and walks back down, and climbs a step street between its bollards),
  `StairLaneCapture` (stairs-*.png: three stairways from below, above and their tops, the view from the spawn up the steepest road leaving it,
  a step street from its foot and its top, the steepest street near the spawn that is still a road, and the folded entrance stair near the
  spawn with the most lanes).
- **What the hills did to the buildings' own stairs and the garages** (found by the new seed's tests): a front door on the downhill side can
  stand 10-17 m over its street, and its one flight down along the wall ran up to 20 m, past the end of its own front and across a stairway's
  foot. Entrance stairs now fold back along their own front, a lane further out each time, railed, as many lanes as fit before the road, tight
  ones where broad ones would not reach (BUILDING_EXTERIORS.md, "entrance stairs fold back on the hills"). And the garages' drives meet the
  road as drawn all across their mouths, their lanes inside clear of columns (CITY_LIFE.md, "Getting a car in").

**Outside stairs up to the roofs (2026-11-09): L3, a first pass.** Owner: *"improve upon the ... layered chongqing look"*. Until now the
only outside stairs were the few that come down from a footbridge (8 near the spawn). A block now often has one of its own
(`World/Buildings/RoofStairs.cs`): a zig-zag tower against a side or back wall from the paving up to the roof, where an opening in the parapet lets
it onto the roof. It is the bridges' own tower (`Footbridges.TowerOn`: flights of 18 steps doubling back on two lanes, a landing across
both at each end, rails, posts to the ground), with a landing at the top outside the opening, level with the roof.

- **Which blocks**: one the bridges would take (`Footbridges.Eligible`) with a flat roof behind a parapet, the roof no more than 60 m over
  the paving at the stair's foot (`RoofStairs.MaxRise`: seventeen flights). A block with another standing on its roof has one too, **up
  onto the podium's terrace** round the upper block, where the opening comes onto open roof: downtown nearly every block is a tower, and
  it is the podiums the stairs climb (19 of the 21 near the spawn). Shares by district (`ShareFor`): downtown 85 %, busy streets and old
  town 80 %, works 75 %, homes 65 %; fewer than half of those find a wall it fits.
- **Which wall**: a side wall first (which one by the dice), then the back. Never the front (the door, the shop, the billboard over it),
  a party wall, a wall of balconies or a walkway, a stretch another block of the building stands against, or where a footbridge or a
  bridge's stair of the building is in the way. Clear of the wall's corners; off the roads with 1.5 m left to walk past its outer side;
  out of every other building. Of two blocks facing each other across a gap too narrow for both their towers, only the lower-numbered
  has one there (each looks 9.3 m out from its wall for a lower-numbered block), so every machine agrees without asking the neighbour.
- **Drawn** with the bridges' kit (`CityMeshBuilder.AddRoofStair`, `DrawStreetStair`): the rail by district (parapet, rails, pickets,
  mesh, pipe), a steel deck with the open rails half the time (most of the time in the works). The roof's parapet and coping are built in
  two parts either side of the opening (`AddParapetSide`), a cornice stops either side of it too (`AddBand`'s gap: across the opening it
  was a bar across a doorway), the roof's plant keeps off the roof just inside it, and what hangs on the wall (piers, fins, signs,
  air conditioners) keeps clear of the tower as it does of a bridge's stair (`Footbridges.ClearingsOn`).
- **The posts** (`World/Bridges/StairPosts`, 2026-11-12; owner: "walking up this staircase is super glitchy and barely works", "the camera should
  ignore the support beams"): a post under each flight's middle and each landing's outer corners went from the ground up through every
  flight and landing under it, so a tower's steps had columns standing in them, and a body stuck on them. A tower's posts now stand just
  outside its open side, one column from the ground to the highest landing in each place, and none stands in a flight or a landing at
  any height (a straight run's are as they were: nothing is under it). The following camera goes through them as through air
  (`StairPosts.IsPostAt`, from the world's own plan: no collider of their own). Tests: `StairPostsTests`, `RoofStairWalkPlayTests`.
- **Not yet**: doors from the tower's landings into the floors it passes (the plan's "a landing at every floor with a door into that
  floor's corridor": the flights are 3.96 m, a storey is 3.2 m, so the landings do not meet the floors as they are); stairs on the towers
  over 60 m (they would need those doors to go anywhere); the windows behind a tower are left as they are.
- The plan is as it was (the same roads, lots and buildings: a stair is built on a building that was already there), so there is no new
  world seed, as with the rounded kerb corners (docs/AMERICAN_STREETS.md) and the sewers.
- Tests: `RoofStairTests` (which blocks and walls; every flight's steps a riser high and a tread deep, the walking line unbroken from the
  roof to the paving; no stair on a road, in another building or in another stair; the parapet open where it comes onto the roof and
  whole beside it, the landing and the first flight drawn, the facade told to keep clear; the same stair in the same place worked out
  again from nothing, far blocks first), `FootbridgePathWalkPlayTests.ARoofStairIsClimbedFromThePavingOntoTheRoof` (a body climbs one
  from the paving and walks through the opening onto the roof), `RoofStairCapture` (`roofstairs-*.png`, in the game's own city: from the
  street, along the wall, from the roof, down the tower, and one street without the stairs and with them).

**Owner, 2026-11-30:** "for the monorails, have you determined how the stops will look and work and how often they will be? also will there
be ends to the monorails or are they just infinite?" Proposed (mine, not decided, nothing built):

- **The lines.** One loop round the downtown, which has no ends, and two or three lines across the city through it. A line across has an
  **end station** at each end near the city's edge (the city is a region 10 km across today): the track stops at a buffer past the platform
  and the train goes back the way it came. If the world is ever made endless, those lines carry on into the next region.
- **How often.** A station every 700 to 900 m of line: about forty in the city, one in every district centre, one where two lines cross.
  A train about every three minutes, stopping at every station for some fifteen seconds.
- **Three kinds of station**, for variety: a **street station** (a roofed platform on the piers over the boulevard, stairs and an escalator
  down to each pavement, a footbridge into the building beside it); a **station in a tower** (the line goes through the 3rd or 4th storey,
  the platform inside, reached from the tower's own lobby, stairwell and lift); a **crossing station** where two lines meet, their
  platforms one over the other with stairs between, on a plaza.
- **How it works.** The trains run to a timetable worked out from the world clock, so every player sees the same train. Doors open at a
  platform, players walk on, stand or sit, and walk off at any stop; the roof can be ridden too. A board at each station shows the lines.
- Open: the bare beam of the photos or a walkable deck; whether trains run everywhere from the start or a line has to be given power.

Owner, on the lines (2026-11-30): "around the downdown could work but shouldnt it take you to other districts?" Yes: the loop is only the
middle of it. The lines across the city are laid from one district centre to the next (`CityPlanData.Centres`), through the downtown, so
every district has a station at its centre and any district is reached from any other with one change at most (at the loop).

**Decided by the owner, 2026-11-30:** "there should be atleast one connecting districts. maybe not every chunk of the megacity has a
monorail, idk il let you figure it out" (the network is mine to lay out: the districts linked, not every street covered); "players should
be able to walk on it , it would be funny getting hit with the train" (the track is walked on, and a train that meets a body on it hits
it); "the trains should just run no turning on elec needed". So: the photos' beam, made wide enough to walk (1.1 m, the real 85 cm at the
game's 1.3 times; a body needs 0.9 m), with real collision and a way on and off at every station; a train knocks a body off the beam
(damage and a fling, the same for every player since the timetable is the world clock); trains run everywhere from the start.

**The inside of a car** (owner, 2026-11-30, with a cartoon frame of a train car: "have the inside of the monorail look something like this
(ignore the sleeping dude maybe we will add homeless people sleeping on the monorail later) and the advertisements make them images i can
upload myself but just use some filler images for now"). The frame was pasted into the chat and is not on disk; what it shows: pale grey
walls and ceiling, one long white light strip in the ceiling, black hand straps hanging from a rail, yellow poles from floor to ceiling, a
bench of rounded blue seats along the side wall under a band of dark windows, a strip of advertisement panels over the windows (a green one
with white and red lettering, a cream "no smoking" one with the red sign), pale grey sliding double doors each with a dark rounded window,
a mid-grey floor. Flat colours, as the game's cel look draws them. The advertisement panels are textures in a folder the owner can drop
pictures into (filler pictures until then). Later, maybe: homeless people asleep on the seats.

**Chongqing's stations researched** (owner, 2026-11-30: "research the monorail stops in chongqing and maybe try to replicate how they do
it"): `docs/research/railway_2026_11_30/chongqing_stations.md`. What changes in the proposal above: an ordinary station is three levels
(street, a concourse deck over the street, two side platforms under one high open-sided roof, with platform gates); stations are 700 m to
1.2 km apart in the middle and up to 2 km toward a line's ends; a station in a tower takes two storeys (concourse below, platforms above);
a crossing has one line's platforms over the other's with an open-sided corridor between; trains of four cars every 3 to 6 minutes.

**No bridge through another building's bridge (2026-12-01).** Two buildings side by side each decided a bridge to the block facing them, one
curved and one on the slant, and the two corridors went through each other at one height (seed 88522927, buildings 2128 and 2129 of the
classic city; found by `BridgeGlassTests`: a blow inside one corridor found the other's glass). Where two bridges of different buildings
come closer in plan than their decks side by side, at heights where one's corridor is in the other's (`Footbridges.PassThrough`), the one
decided by the higher-numbered building gives way (`RemoveCrossed`). It is judged on the bridges as their buildings decided them, before
any gives way, so every chunk says the same of each. One building's own bridges are laid out together, floors apart, and are not judged.
Test: `FootbridgeTests.NoBridgePassesThroughAnotherBuildingsBridge`.

## The monorail, built: the line, the stations, the walk (2026-12-03, night)

What the owner decided above (districts joined, the beam walked on, trains that just run), first stage: everything but the trains.

- **A pure function of the plan** (`World/Plan/MonorailPlanner.cs`, `MonorailPlan.For(plan)`), like the sewers: nothing stored, nothing
  sent, no new world seed (the streets, lots and buildings are as they were).
- **One line through every district centre**, the shortest way round them (every order tried: there are a handful), along the streets:
  a search over (junction, the road arrived by) that counts each turn, a metre of boulevard cheapest, then arterial, then street.
  Corners are rounded with parabolas (no trigonometry in the plan). In the game's city: 10.6 km, 9.7 of it along boulevards.
- **Height**: the top of the beam 15 m over the street (over the first storey's footbridges and the lamps, under the fourth's);
  over an expressway's deck, 8.5 m over the deck. Never steeper than 10 in 100, which is twice what a real one takes: this city's
  streets climb three in ten in places, and held to five the beam stood 75 m over the valleys' streets, stations and all. It still
  bridges the valleys (up to 60 m over the street in the game's city).
- **Stations** at every centre and about every 850 m between (14 in the game's city, 500 to 1,050 m apart), each slid up to 230 m
  along the line to where the line is straightest and nearest the street, off the junctions, clear of the decks; level for 76 m.
  Twelve of the fourteen are 15 to 24 m over their street; two are 29 and 38 m (a valley either side).
- **A station as built** (`MonorailStations.cs`: `StationShape`; `CitySurfaceBuilder.Monorail.cs`): a platform either side of the beams,
  level with a car's floor (1.15 m over the beam's top), 56 m long under a canopy (3.6 m wide; down to 2.2 m where the street is
  narrow, so the stair beside it still lands on the pavement: none in the game's city, four in the tests'); from the end of each a gangway out over the
  carriageway to a stair that comes down along the pavement, flights of sixteen steps and landings, to the street. Columns on the
  street's centreline carry it on wide caps. Each piece is the chunk's it starts in, so a station is whole whichever chunks are loaded.
- **Two beams, one for each way** (since the trains: one beam had them pass through each other), each 1.1 m wide and walked on, their
  middles 2.2 m either side of the line's (`MonorailLine.BeamAt/Out/Spread`; a train keeps to the right, `SideOf`). At the line's two
  end stations they come together into one over 48 m, where a train stands and goes back out along the other beam.
  Piers every 24 m on the centreline with a cap under both, none in a junction (at its edge where junctions come one after
  another), none under a deck, none in a station.
- Tools: `tools/cityplan -- monorail [seed] [out.png]` (measures and draws it; `CITYX_CITY_SCALE=classic` for the tests' city).
  Tests: `MonorailTests`, `MonorailPlayTests`. Pictures: `MonorailCapture` (Logs/CityShots/monorail-*.png).

**Not done:** a second line (the north of
the region has no district centre and so no monorail); stations inside towers and crossing stations; lifts at the two tall
stations; a way across between a station's two platforms other than the street; a footbridge of the first storey that crosses a
street the line runs along passes under the beam with 5 m to spare, one of the fourth storey over a train with 6 m, but where the
beam climbs over a deck it can meet a bridge: not checked.

(Since 2026-12-04 the line runs beside its streets, not down their middle, and its stations and piers are other than this
section says: see "The monorail beside its streets" below. The route, the heights, the two beams and the trains are as here.)

## The monorail's trains (2026-12-03/04)

- **A pure function of the clock** (`World/Plan/MonorailTimetable.cs`): every train runs the line end to end and back, stopping at
  every station; the trains are spread evenly round that trip. Where a train is comes from `SignalClock.Seconds` alone, so every
  machine of a session sees every train in the same place and nothing of them is sent. No power needed (owner: "the trains should
  just run"). In the game's city: 12 trains, there and back in 33 minutes, one every 2 min 45 s each way at a station.
  17 m/s between stations, 1.1 m/s² pulling away and braking, 14 s at a station (24 s at the ends), doors open 0.8 s after it stops
  and shut 1.2 s before it leaves.
- **A train** (`View/Streets/MonorailTrains.cs`, on the city's streamer; `MonorailCarKit.cs`): four cars of 12 m astride the beam (3.6 m wide, 3.7 m of room inside, doors 2 m wide and 3.3 m high: sized for the 2.6 m body with a weapon on its back, after the owner found the first ones cramped), stood
  on it within 420 m of the viewer. Inside as the owner's picture: pale grey walls and ceiling, one long light strip (always lit, with
  lamps on the trains within 110 m), yellow poles at the doors, blue benches along the sides under the windows, a strip of
  advertisement panels over them (plain colours until the owner's pictures), pale grey sliding doors, a mid-grey floor. Two doors a
  side; only the platform's side opens (both at an end station, which has a platform either side of its one beam).
- **Riding**: whoever is in a car, or on its roof, goes with it: each machine moves its own player by what the car moved, set down
  where the car has gone. A moving car is boarded only from above; through its doors only while it stands. The riding place of a
  car reaches halfway over the joint to the next one and 4 m over its roof (a jump on the roof comes down on the roof); over the
  roof it is the car's only with nothing of the city between the body and the roof (a ball cast down from the feet), so whoever
  stands on a bridge or a floor over the line is not dragged along by the train under them. A roof rider whom the car would carry
  into something of the city (a capsule cast along the frame's move, moving things not counted) is not carried that frame: the roof
  runs on from under them.
- **Carried, not moving** (`PlayerLocomotion.CarriedBy` / `NoteCarried`, `PlayerLocomotion.Carried.cs`; owner, 2026-12-04: "my body
  kind of spazzing out a bit when standing inside the monorail while moving"): the body's lean, foot placement, planted feet,
  stair and glide trackers and the fists' pose all work from where the body was a frame ago, and a vault, a climb, a pull-up and
  a step up hold on to spots in the world. In a car at 17 m/s every one of them read the car's speed as the body's own sprint
  (feet moved up to 4 cm a frame standing still; 0.2 cm now), and a vault's path stayed in the world while the car left (which is
  how a body came out through a wall and was "hit"). Whatever carries a body says by how much each frame; everything above is
  shifted by it (`WasCarried` for the other components: `PlayerVaulting`, `PlayerClimbing`, `FistPoseDriver`). It is not moved
  with a step of the controller's: that says "not on the ground" every frame, and on the roofs the body then could not run.
- **The joints between the cars** (`MonorailCarKit.BuildJoint`): a dark bellows from each car to the next, solid, its top level
  with the roofs. Before it a foot went down into the 0.6 m gap on a run along the roofs, the body was then "in the way" of the
  next car and was hit by its own train (owner, 2026-12-04).
- **Being hit** (owner: "it would be funny getting hit with the train"): a body in a moving car's way (on the beam, or stepping in
  front of it) takes 45 and is knocked the way the train is going and off to the side; again no sooner than 1.5 s later. A train
  hits what it comes AT: not a body a step behind its last car, and not whoever it was carrying 0.6 s ago (they slipped off it), nor one
  already lying limp. A limp body rides only while its torso is in or on the car, and never on the grapple's rope.
- **The session's clock runs on within a tick** (`NetworkedSignalClock.Seconds` adds FishNet's time into the tick): the tick alone
  stood still for a frame and then leapt, and a train run by it moved in 28 cm jerks, its riders with it.
- **The stations' lamps** (`View/Lighting/MonorailStationLamps.cs`): under each canopy one long glowing strip and a lamp every 14 m
  shining down, lit from dusk to dawn like a doorway's lamp, on the stations within 200 m of the viewer. No power needed.
  Test: `MonorailPlayTests.AStationsPlatformsAreLitFromDuskToDawn`.
- **"Next train" signs** (`View/Lighting/MonorailStationSigns.cs`, `MonorailTimetable.NextTrain`): over each platform's edge a dark
  board with the minutes and seconds until the next train of that platform's way stands there, in lit strokes (boxes: no text
  that shows through walls), counting down by the shared clock; on the stations within 160 m of the viewer.
  Test: `MonorailPlayTests.AStationsSignsCountDown...`, `MonorailTimetableTests.TheWaitForTheNextTrain...`.
- **Glass in the cars' windows** (`MonorailCarKit.BuildGlass`, the city's glass material).
- **Doors opened from inside, on the move** (owner, 2026-12-04: "make it so i can press E to open the doors on the monorail cars
  from the inside while its moving"): inside a car, looking at one of its sides within reach of a doorway, E opens that car's doors
  on that side (`View/Interactables/MonorailDoorInteractor`); they slide open, stand open 6 s and shut by themselves, wherever the
  train is (`World/Plan/MonorailDoors`, by the shared clock); E again keeps them open. Every player in the session sees the same doors
  open (`Character/Network/MonorailDoorsNetwork`: client -> server -> every client, the server checking the train, car, side and time;
  a joining player is told nothing, the doors being shut again within seconds). Whoever steps out falls. Tests: `MonorailDoorsTests`,
  `MonorailTrainPlayTests`, `NetworkedMonorailDoorsPlayTests`; picture: `MonorailCapture` 31.
- **Doors do not shut on whoever stands in the doorway** (owner, 2026-12-06: "if im standing in the way blocking the monorail doors
  from closing then they wont close until i have moved out the way"): while a player stands in a car's doorway (within 0.55 m either
  side of its wall, between the jambs) and the doors there are open, at the platform or released, they are held open
  (`MonorailTrains.HoldForWhoIsInTheWay`): released again as E does, so every machine sees it, renewed 2 s before they would begin to
  shut. The train still leaves on time (the timetable is everyone's clock), with those doors open; once the doorway is clear they shut
  6 s later. Test: `MonorailDoorHoldPlayTests`.
- Tests: `MonorailTimetableTests` (stops at every station there and back, never jumps, doors only standing, no two trains ever on one
  stretch of beam), `MonorailTrainPlayTests` (stands at a station level with the platform, platform doors open and the others shut,
  carries a rider out of the station, hits a body on the beam, leaves a body on a deck over the line and one a step behind its
  last car alone, one level from roof to roof), `MonorailRidePlayTests` (the game's own player by the keyboard at full speed:
  stands with still feet and no lean, jumps on the spot and into the walls without leaving the car or being hit, runs along the
  roofs from car to car over the joint), `VaultPlayTests.AVaultOnAFloorThatIsCarriedAlong...`, `TrafficPlayTests` (the clock moves
  on every frame). Pictures: `MonorailCapture` 8 to 15.

- **Other players' riders** (`Character/Network/MonorailRiderSync`, an `IReplicatedAbility` on every player body;
  `MonorailTrains.PlaceCopies`): a body's place reaches the other machines late and is shown a little in the past, while every
  machine stands the trains where its own clock has them now, so a rider's copy stood about 3 m behind its place at speed (through
  the car's end, or in the next car). The owner's body says which car it rides (line, train, car as one number) and how far the
  session's clock is ahead of its own (two floats: so many thousand seconds and the rest), when it changes and every 2 s; shown
  in step with the copy like any ability. Each frame the copy is put where it was IN ITS CAR at the moment it is shown at
  (`NetworkedBodyMotion.TryShown`, the timetable at that moment), in the car as it stands now, and told it was carried
  (`NoteCarried`), so it does not lean or skate either. A place the clocks' disagreement would put outside the car is brought
  back into it; a copy not told again for 6 s rides no more. `MonorailTrains` runs at -190 for this: after the network has put
  the copies (-200), before the bodies move (-100). Tests: `MonorailRiderSyncTests`, `MonorailTrainPlayTests`.

**Not done:** no sound (no hum, no door chime, no announcement); NPCs do not ride; most of the advertisements are plain colours;
a rider's copy is not tested over a real connection end to end (the words go by the abilities' own tested path).

## The monorail beside its streets (2026-12-04): stage 1 of the rebuild

**Owner, 2026-12-04**, after the blocks and towers over the street were built and taken out again ("i didnt want a floating building in
the middle of the street"): "I think the monorail cant just be in the center of a street below it with supports going down into the
street like that"; "supports almost never go into the street they always have an efficient placement. like along side the road, into
sidewalks not fully blocking walkways, connected to buildings in a way that makes sense"; "the monorail doesnt have to be parallel to
the street below it it can curve and go in other directions"; "variation is good"; "use chongqing's actual monorail as a guide"
(what that is: `docs/research/railway_2026_11_30/chongqing_alignment.md`). Agreed in two stages. **Stage 1 (this, no new world):**
the same route, moved to one side of each street. **Stage 2 (not built, needs a new world seed):** the line leaves the roads and
crosses blocks on a strip of its own, with real towers standing across it and stations inside them.

What stage 1 built (`World/Plan/MonorailPlanner.Beside.cs`, `MonorailStations.cs`, `CitySurfaceBuilder.Monorail.cs`):

- **The line runs along one side of its street**, its outer beam over the kerb. Through a corner it is on the corner's outside (on
  the inside its curve would cut the building on the corner); between two corners that turn opposite ways it crosses the street,
  easing over about 70 m. In the game's city: 6.9 km on the left of its streets, 3.7 km on the right, 80 m crossing.
  `MonorailLine.Off` / `RoadHalf` say where the street's middle and kerbs are at every point.
- **Piers stand on the pavement** (`MonorailPier.Feet`): one column 1.2 m in from the kerb with a one-sided head out under both
  beams; where the line is crossing and neither pavement is near enough (a head reaches 8.6 m), a frame, a column on each pavement
  and a beam across the street. 367 columns and 3 frames in the game's city. `MonorailPlanner.FreeGround` is the rule for every
  foot: on a pavement, none of it on a carriageway, and not within 8 m of a junction's plate (`CornerClear`, the same as
  `StreetFurniture.CornerClear`: the rounded kerb, the signals and the signs have that stretch).
- **Two kinds of pier**, by stretch from one station to the next (`MonorailPier.Steel`, one stretch in three): concrete with a
  haunched head, or a concrete column with a pair of steel girders for a head and a steel brace up to them.
- **Arch spans** (`MonorailLine.Arches`): keeping off the corners leaves no place for a column across a wide junction or an
  interchange, so a span longer than 56 m hangs from a steel arch that stands between the two beams (in the gap between two passing
  cars), a hanger and a crossbeam every 6 m. Ten in the game's city, 52 to 119 m.
- **A station stands against the fronts of one side**: the platform on the line's side is over that pavement, 0.3 m off the
  building line; the other is out over the road. Five frames carry it (a column on each pavement, a beam across), so nothing of it
  stands in the carriageway.
- **Stair towers** (`StationShape.BuildTower`): each platform has one on its own side's pavement, by the kerb, between two frames
  and inside the station's own length (a short block has no pavement to spare beyond it). Flights double back over each other, two
  abreast (1.4 m each); every landing is 3 m over the one under it and the lowest 3 m over the street, so a body walks along the
  pavement under them (`Headroom`; flights get a seventeenth or eighteenth step where that keeps a step under 0.2 m). The tower
  under its own platform comes up through an opening in the platform's floor; the other platform's is across the road, at the end
  of a gangway. This also ended the 100 to 200 m stairs of the two tall stations.
- **What else stands on the pavements keeps off** (`MonorailNetwork.Takes`, the columns and towers by chunk): a street lamp moves
  a few metres along its kerb or across the street (`StreetLights.Along`), street furniture is left out (`StreetFurniture.Stand`),
  a footbridge whose path meets a column or a tower is not built, nor one whose deck would cross the beams, the piers' heads or
  the cars (`Footbridges.ThroughTheMonorail`, `ThroughTheBeams`: the gap noted under "Not done" above, closed).
- **Fronts beside it** (`World/Bridges/MonorailFronts.cs`, given with a footbridge's clearings by `Footbridges.ClearingsOn`): balconies,
  fixtures and ornament keep off the stretch of a wall a platform, a stair tower or a passing car is within 1.8 m of.
- No new world seed: roads, lots and buildings are as they were. Lamps and furniture beside the line moved, and some footbridges
  across its streets are gone.
- Tool: `tools/cityplan -- monorail` now reports the sides, the kinds of pier, every long span and whether it has its arch, and
  any column or stair off the pavement. Tests: `MonorailTests` (the line beside its streets, every foot on a pavement, the towers,
  the arches, lamps / furniture / footbridges off the monorail), `MonorailPlayTests` (towers solid and walked under, frames'
  columns there, the carriageway under a station clear). Pictures: `MonorailCapture` 1 to 26.

**Known and left:** in the tests' (classic) city the pavements are 3 m, so a tower fills its pavement and is passed only under its
flights; the game's are 4.2 m. A span that comes where the two beams are coming together by an end station has no arch (one in the
tests' city, 63 m). The station's frames span the whole street, which is heavy on a 28 m boulevard: stage 2 puts stations in
buildings instead.

### Stage 2, how it is to be built (mine, 2026-12-04; nothing of it built yet)

The owner's words for it: the line "can curve and go in other directions", through real buildings, stations joined to the buildings
round them; Chongqing's Line 2 is the guide (its own planted strip beside the roads and across the hillsides, one column with a
crosshead and two beams, a station inside a tower that stands on the ground).

- **The line's place is decided before the lots are cut**, as the expressways' is (`CityPlan.Generate`): the route and the
  stations from the roads and the graded ground alone, kept in the plan's data; `MonorailPlan.For` then only adds the heights, the
  piers and the stations' shapes. So the lots can keep off it.
- **A strip of its own**: along a street the line stands not over the kerb but on a strip behind that side's pavement, about
  11 m wide, and every lot on that side is cut back to the strip's far edge (`Expressways.CutBack` is the pattern: one cut along
  each stretch of the line, the lot keeps its own side). At a corner the line takes a curve of a real monorail's radius (100 m)
  through the block inside the corner, lots cut either side of it. What the strip takes of a block is kept as its leftover ground
  with a use of its own (planted: grass, shrubs, dead trees), not the yards an expressway's underside is let out in.
- **Columns on the strip**, under the line's middle, a crosshead under both beams: no pavement is used at all, the corner rule and
  most of the arch spans go (a side street is one span).
- **Stations on the strip**, the strip wider there; their stairs come down onto the strip. **Through a tower**: at some stations a
  tower stands across the strip, on the ground, the line through an opening in it at its own height and the platforms inside; a
  door of the tower at the platforms' level joins the station to the floor it is on, and footbridges of that level to the
  buildings beside it.
- **A new world seed** (the lots along the line change, so the buildings do), the scenes rebuilt, the seed-bound tests looked
  through (`tools/cityplan -- tutorialseeds` chooses one that works in both cities).

### Stage 2, first part built (2026-12-04): corners through the blocks

- **The line is laid with the plan** (`MonorailPlanner.LayLine`, called by `CityPlan.Generate` after the roads are graded and before
  the lots are cut; kept in `CityPlanData.Monorail`): its route and stations need only the roads, the expressways and the graded
  ground. `MonorailPlan.For(world)` copies it and adds the piers and arches, which stand among the finished buildings.
- **A real turn with room is taken through the block inside the corner** (`MonorailLine.Corners`, `ThroughReach` 110 m,
  `ThroughApart` 400 m, `ThroughCosine` 45 degrees): the line leaves its street's kerb 110 m before the junction, crosses the
  corner block on a curve of about 65 m radius and comes back to the next street's kerb 110 m after. It never crosses the junction,
  so those corners need no arch. Only a corner 400 m from the corners before and after it (and that turns 45 degrees or more) is
  taken so: between two such the line has room to cross its street and a station to stand on the straight; the others are rounded
  close to the junction on its outside, as in stage 1. Four of the five corners in the game's city, one in the tests'.
- **The lots keep off it** (`MonorailNetwork.CutBack`, called by `EmitLot` after the expressways' own): a lot the line's strip
  (4.8 m either side of its middle) reaches into is cut along the line and keeps the side its middle is on; one left with no
  street front is given up whole. What the lots give up is the block's `Strips`, and `BlockGrounds` makes each a dead garden
  (earth, bare trees, a bench): the corner block becomes a small park with the line curving over it. No mall is put on a block
  the line goes through (`CrossesOnItsStrip`).
- **Columns on the strip**: where the line is over a block's own ground (`MonorailPlanner.OwnGround`: off every street and its
  pavements) a pier is one column under the line's middle with a head either way under the two beams, the crosshead of
  Chongqing's Line 2. What stands on the open ground keeps off them (`BlockGrounds.ClearOfTheExpressway` asks `Takes` too).
- **The line eases from side to side** (`SideEase`): the side it is on is smoothed along its length, so corners that come close
  together are passed near the street's middle instead of the line jumping across; a station is held wholly on one side.
- **World seed 88522927 -> 33294469** (the lots changed). Chosen with `tools/cityplan -- tutorialseeds` (the landing in the sun, flat,
  by the house, in both cities) and `-- monorail` on both cities (nothing wrong in either): four district centres, a line of
  11.7 km with 15 stations.
- Tests: `MonorailTests.TheLineTakesACornerWithRoomThroughTheBlockOnGroundTheLotsKeepClear`. Pictures: `MonorailCapture` 27 to 30.

### Stage 2, second part built (2026-12-04/05): the strip beside the streets, stations on their own ground, stairs for running

- **The line runs on a strip of ground of its own behind the pavement** of one side of its street (`MonorailPlanner.Beside.cs`:
  its middle `roadHalf + pavement + Half` from the street's; `MonorailLine.Half`, 4.8 m either side, `MonorailNetwork.StripHalf`).
  Every lot on that side is cut back to the strip's far edge (`MonorailNetwork.CutBack`, now along the whole line; the strip's
  stretches are found by a 96 m grid). Where a cut takes a lot's street side, the edge it makes is the lot's front now
  (`KeepBeyond`'s `cutFlag`): its door opens onto the strip, which is the block's ordinary paving there. What the line takes
  through the inside of a block, and any lot it leaves nothing of, is planted (`PlanBlock.Strips`, a dead garden) as before.
  In the game's city 376 of 416 piers are one column in the middle of the strip (`OwnGround`), a crosshead under both beams.
- **Where the ground behind the pavement is taken, the line keeps to the kerb** as in stage 1 (outer beam over the kerb, columns
  on the pavement): an expressway's deck, ramp or interchange land (`Expressways.Covers`), or another street beside this one (a
  block too thin to hold the strip; `RoadGrid.OnAStreet`, the line's own streets left out). Held `KerbHold` 6 m either side, eased
  back onto the strip over `KerbEase` 60 m and rounded; a free stretch shorter than 160 m between two taken ones is not left the
  kerb for. About 1.8 km of 11.6 in the game's city (round the interchanges).
- **A station stands wholly on its own ground** (`StationShape`): the strip is as wide as the station there
  (`StationShape.StripHalf`: 8.6 m either side of the line, 6.4 at an end station with its one beam) from 20 m past either end of
  the platforms (`StationStairs`), eased over 45 m. Frames of two columns, one under each platform. No gangways, no openings in
  the platforms' floors, nothing of it on a pavement or over a carriageway.
- **Which side of the street** (`StationSideCost`, used by `Slide` and by the laying): the side with less of its ground taken, the
  beam lower over it, the ground nearer the street's own level, and no corner near that has the line on the other side. Where
  one side is the better by more than a hair the station is fixed to it and the line comes across to it.
- **Stairs for running** (owner, 2026-12-04: "some of those outdoor ones that lead up to the monorail are way too small and you
  cant run up and down them properly"): each platform runs straight on past one of its ends onto its stair's head. Flights 2 m
  wide (they were 1.4), steps 0.19 by 0.40 (0.20 by 0.36), landings 2.6 m long (1.4), and as few flights as rise no more than
  5.8 m each: three for an ordinary 16 m station where there were five. The left platform's stair is past the station's back
  end, the right one's past its front; past the other end where a street or a building is in its way.
  `MonorailStairRunPlayTests`: the game's own player, by the keyboard, sprints both stairs of a station up to the platform and
  back down (64 m of stair up in 8.3 s, 7.7 m/s), never limp, never climbing or vaulting, never off the stair.
- **A station that finds no ground is slid further, then left out**: where no place within `StationSlide` (230 m) has ground of
  its own on either side, the search goes on to 2.5 times that (`FurtherSlide`); a station that still has none (an interchange
  has it all) is not built, a centre's and an end's too. A centre without a station of its own is served by the next along the
  line (`MonorailTests.OneLineJoinsEveryDistrictCentre` allows one such, with a station within a walk).
- **No station stands higher than 26 m over its ground** (`MostStationHeight`, `StationHeight`: five flights): where the line has
  to clear an interchange's top deck and cannot come down in the distance, a station was 48 m up (eleven flights) and another
  35 m. Such a station is not built either; in the game's city the line now ends one station short of its fourth centre,
  before the interchange (10.6 km, 13 stations, the highest 23 m).
- **Old Guy's lot keeps off the strip** (`TutorialLot.Fits`, `OffTheMonorail` 6 m): a lot's front is on the street's lot line,
  which on the line's side of a street is where the strip now runs, and in the game's city the house had landed under the
  beams (the tests' city, where it had not, said nothing; `OldGuysHouseCityPlayTests` found the beam in the lot). It lands
  on another side of the spawn's junction now, 44 m from the spawn, the line 42 m off. `tools/cityplan -- tutoriallot` says
  how far the line is and whether its strip crosses the lot.
- **The line ends just past its end stations** (`TrimToItsEndStations`): an end station slid along to better ground leaves no
  stub of dead track; nothing is built up against the end of the track (`PastTheEnds`).
- `ThroughReach` 110 -> 135 m (the curve through a corner block is as wide as it was, the line being further into the block);
  the beams come together over 42 m (`Taper`, 48).
- Tool: `tools/cityplan -- monorail` (how much of the line is on its strip, each station's ground against its street's, every
  stair that is off the strip, any building on the strip) and `-- monorailat <seed> <station | s<metres> | x y> [half] [png]`, a
  close plan to scale of the line's strip, the lots, the decks, a station's platforms, frames and stairs.
- Tests: `MonorailTests` (the strip, the stations' ground, the stairs' shape), `MonorailPlayTests` (the platform's end onto the
  stair, the street's pavement clear all along a station), `MonorailStairRunPlayTests`. Pictures: `MonorailCapture` 4, 18 to 20,
  25, 32.

- **The world seed is kept (33294469); the plan's revision is 1** (`CitySeed.PlanRevision`, `CitySeed.SavedKey`). The lots along
  the line changed, so buildings are renumbered and a home saved by seed and building would be found in another building: the
  reason a change to the city rerolls the seed. A reroll was tried first. Of some sixty seeds, about one in ten has a landing
  as good as this one's and about one in five a monorail with nothing wrong in both cities; the best of them (57517992: four
  centres, 16 stations, none over 24 m, the landing in full sun) failed fifteen older tests on its first full run, four of
  them real flaws in that world's expressway ramps (an open parapet end, two grounds together, a hole), the day of mending the
  last reroll took. So the seed stays and a home is kept under the seed AND the revision (`HomeBook`, `HomeSave.Seed` holds
  `SavedKey`): homes of the old laying-out are set aside in the file, exactly as another seed's are. `tools/cityplan --
  tutoriallot` now says the landing's sun and how flat it is, for the next search.

**Known and left:** the game's fourth district centre has no station of its own (the line ends a kilometre short of it, before
the interchange it would have to climb over): a lift there, or a station joined to a building, would bring it back. A route
that jogs (two opposite corners within a block's length) is rounded tightly at each, as it was before the
strip (other seeds have curves of 7 to 15 m there; this world's tightest is 46 m). In the tests' city, of short blocks and
corner after corner, the line is on its strip for half its way only.

### A district centre's station is a hall (2026-12-05, a first version)

- `StationShape.Hall` (the station of a district centre): enclosed, as the ordinary stations of Chongqing's Line 2 are, a box
  on its frames. Either side a wall with a sill (1.15 m), a long window open to the air between piers a panel apart, and a head
  up to the roof; one roof over both platforms and the beams (5.4 m over the platforms); at either end a wall over each
  platform's end (a doorway where the platform runs on onto its stair) and over the beams a portal the trains come in through,
  its head 4.5 m over the platforms (a car's roof is 3.9 m over them, so whoever rides a roof is swept off at the portal).
  Lit by day too (`MonorailStationLamps`: a hall's lamps hang under its roof and are always on). The other stations stay open
  platforms under canopies ("variation is good"). View only (`CitySurfaceBuilder.Monorail.cs`, `HallBox`): no lot changes.
- Tests: `MonorailPlayTests.ADistrictCentresStationIsAHall...` (which stations, roof, sill, head, open window, clear portal and
  its head, lamps on by day). Pictures: `MonorailCapture` 33 to 36.
- Not shown to the owner before it was built; `Hall => false` gives the open platforms back.

### A station's lifts (2026-12-05)

- **Every platform has a lift as well as its stair** (`StationShape.PlaceLift`, `HasLift`, `LiftAlong`, `LiftGround`): a shaft of
  its own on the strip beyond the end of the platform its stair does NOT leave from, under the platform's own width (2.96 m
  outside, the platform 3.6 m), a railed gangway's length (1.6 m) beyond the platform's end: hard against the end, the frame
  under that end (a 1.2 m column, 2 m in) stood 1.65 m before its doorway at the street. Its doorway is in the same wall on
  both levels, toward the platform. Left out where that end's strip is not free; in this world all 26 platforms have one
  (`tools/cityplan -- monorail` says how many, which have none, and the steepest apron).
- **At the street its floor is over all the ground under its shaft** (ground showing through a cabin's floor is the worst of
  it; nothing cuts a hole in the terrain), which on a strip that falls across leaves it up to 0.9 m over the ground before the
  doorway. So an apron slopes from the doorway down to the ground: level with the floor at the door, at the ground's own height
  at each corner of its foot (a twisted quad), 1.6 m long or as long as keeps it to 20 in 100, 2.8 m at the most (the frame
  is 3 m off). The hilliest station of the game's city has 32 in 100; the body walks 50 degrees.
- **It is a building's lift standing on its own** (`World/Interiors/StationLifts.cs`: `LiftPlan.ForStation`). A `LiftPlan` now
  has its own number (`Id`: a building's, or `StationId(station, platform)` from `FirstStationId` up), its own levels (two: the
  street and the platform), its own frame (the shaft's middle, +z on away from the platform) and `Powered` (a station's always:
  the trains just run and so do their stations). So the shared state (`Lifts`), the cabin, the doors, the buttons, the music and
  the session (`LiftsNetwork`, whose message carries the lift's number; `LiftPlan.ById`) are the ones the buildings have: a
  lift sent up by one player is up for all, and a joining player is told. No ladder: its shaft is never open.
- **Two storeys, so its panel asks nothing**: E in the cabin sends it to the other one ("[E] Up" / "[E] Down",
  `LiftInteractor.Press`). `LiftInteractor.TryFind` looks for a station's lift (`LiftPlan.StationLiftAt`) where no building's
  is at hand.
- **Built**: the shaft, its footing, the apron, the threshold, the call buttons and a roof with a band in the line's red are the
  chunk's (`CitySurfaceBuilder.BuildStationLift`, with the buildings' `AddLiftShaft`); the platform's end parapet is open as
  wide as the shaft, a hall's end wall has an opening as wide instead of its window. The cabin and the three pairs of doors
  are made as a station comes within 160 m and dropped beyond 210 m (`LiftView.Stations.cs`).
- Tests: `StationLiftTests` (where each stands in both cities, the rules, the buttons found, what the server lets through),
  `StationLiftPlayTests` (the game's player walks in at the street, is carried up, walks out onto the platform, and back).
  Pictures: `MonorailCapture` 37 to 42.

### A station joined to the building beside it (2026-12-05)

- **What was measured first** (`tools/cityplan -- joins <seed>`): of the game's 26 platforms 8 have a building's wall along
  them, 2.5 to 3.4 m beyond the platform's outside (the fronts stand back a little from the strip's edge); the other platform of
  each station is the street's side. A storey is some 6.4 m and the platforms stand about 16.5 m up, half way between two
  floors as a rule: the nearest floor is 2 to 3 m over or under the platform nearly everywhere. So a join is a stair, and the
  gap is wide enough to hold one along the wall.
- **The join** (`World/Bridges/StationJoins.cs`, `StationJoin`; one for a platform at the most, one to a building): a doorway in the
  building's wall on the storey nearest the platform's height, in the middle of a window column clear of the corners; a
  landing before it (2.4 m) at that storey's floor; a flight along the wall up or down (steps of 0.19 m at the most, 0.36 m
  treads, 3.6 m of rise at the most) to a landing at the platform's level, which the platform's parapet (a hall's wall under
  its window) is opened onto. As wide as the gap. All of it beside the platform, clear of a canopy's posts and a hall's piers
  (`StationShape.PlatformPanel`), nothing else in its air, the wall the same building's all along it. The building is one a
  footbridge could land on (`Footbridges.Eligible`), the wall not blank nor a wall of balconies. 7 platforms have one in the
  game's city, 7 in the tests'.
- **The doorway is one of its building's doors** (`BalconyDoor`, unit `StationJoins.DoorUnit`), by the footbridges' own way:
  noted when the building's bridges are worked out (`Footbridges.For` -> `StationJoins.Note`), then given with theirs to the
  wall's builder, the door's glass and a hand at the door (`Footbridges.DoorsOf`), to the windows (`Footbridges.IsDoorCell`: no
  window in its cell) and to the facade (`Footbridges.ClearingsOn`: nothing hung on the wall where the join stands). It opens
  and shuts as a balcony door does, for everyone in a session (`BalconyDoorState`). No footbridge lands there: one from that
  wall would go through the station (`ThroughTheMonorail`).
- **Found on the way:** the session's server refused every footbridge's door (`BalconyDoorsNetwork.Acceptable` looked among
  the flats' balcony doors only), so a bridge's door opened by one player in a session stayed shut for the others. It now
  looks among the bridges' doors and the joins' too.
- **Built** with the station (`CitySurfaceBuilder.BuildStationJoin`): the two landings and the steps between the platform's
  outside and the wall, which carry them; railed along the door's landing and the flight on the side away from the wall and
  across the two far ends.
- Tests: `StationJoinTests` (where each stands in both cities, its steps, its doorway among its building's doors, windows,
  clearings and what the server lets through), `StationJoinPlayTests` (the game's player walks it from the platform through
  the opened door). Pictures: `MonorailCapture` 43 to 46.

### Through the buildings we have (the owner, 2026-12-05)

**Tried and turned down the same day:** a station inside a tower made for it: the hall's walls carried down to the street as a
concrete base, open at street level, and a sealed block of storeys (a building of the plan, `Shell` and `OnRoof`, put after
every lot's building so none changed its number) on the hall's roof, all on the station's own strip. The owner, on its
picture: "this doesnt really look right imo, we should just place an extra building in the middle of the sidewalk i want to
make it go through the buildings we have how can we achieve this" (read: we should NOT just place an extra building). Never
committed. With the two blocks over the street of 2026-12-04 that is three made-up buildings turned down: **nothing is built
for the line to go through. It goes through the city's own lot buildings.**

**What that takes** (Chongqing's Liziba: the line runs lengthwise through a long block that stands on its lot, parallel to the
street, in through one end wall and out through the other, the front along the street whole):

1. **The plan.** On chosen stretches the lots are not cut back for the line's strip (`MonorailNetwork.CutBack` in
   `CityPlan.EmitLot`): the buildings stand to the pavement and the line runs through the row of them some 5 m behind their
   fronts (the strip's middle is `StripHalf` behind the pavement), in the open only in the gaps between them. No column of
   the line stands inside a building. A building is pierced only if it is deep enough to keep a corridor behind the tunnel,
   its stair core and its lift are clear of the tunnel's band, and its roof is well over the cars; one whose roof is under
   the beams is passed over; otherwise the stretch keeps its strip. Building numbers change: `CitySeed.PlanRevision` goes
   up and saved homes are set aside.
2. **The walls.** A portal in each end wall (a party wall too, where two pierced buildings touch): an opening over several
   window columns and rows (a corridor's mouth, `BalconyDoorKind.Opening`, is one row high today), and a tunnel of concrete
   through the building at the cars' heights, about two storeys of it (a storey is 6.4 m; the beams' underside to a car's
   roof is some 7.5 m, wherever that falls against the floors).
3. **The rooms.** `InteriorPlan` has three plans (`Ground`, `Typical`, `Top`); the storeys the tunnel takes need a fourth,
   the typical one with the rooms of the street side taken by the tunnel and the rest kept.
4. **A station inside a building** after that: a long building, a wider tunnel for the platforms, in place of a district
   centre's hall on its frames.

**Built so far (2026-12-05/06, branch `through-buildings`; `CitySeed.PlanRevision` 2):**

- **Where** (`MonorailPlanner.ThreadThroughTheBlocks`, `MonorailLine.Inside`): a block's face at a time, from one junction of the
  line's street to the next: a face the line runs straight along on its strip, 40 m long or more, clear of every station, no
  curve through a corner's block at either end; of those 4 in 10, by the street's own number. In the game's city 6 faces, 760 m
  of the 10.6 km; in the tests' city of short blocks one, with nothing on it to go through (so the tunnels' tests run on the
  game's city).
- **The lots** (`CityPlan.EmitLot`, `MonorailNetwork.GoesThrough`): a lot such a stretch reaches is left whole (a strip's cut
  takes a lot's whole front, so the rule is the lot's, not the stretch's), its street edges with no setback, and its building
  FACES the edge the line runs along (`RunsInsideAlong`): the line is 4.6 m behind its front wall, a car's side 0.6 m. A lot none
  of whose street edges the line runs along (its building would stand askew) and one on ground so high the line would be in its
  ground floor (a hillside) is cut back like any lot beside the strip, and the line is in the open before it.
- **The building** (`PlanBuildings.Resolve`): the shape it would have had anyway where the tunnel's band lies well inside one of
  its blocks and clear of the rest (`TakesTheTunnel`, `TunnelIn`): a block 34 m or more across the tunnel
  (`LeastAcrossATunnel`: a floor plan keeps its stair and lift about its middle, and a block 25 m deep had its lift shaft in the
  cars' way), a whole storey under the tunnel and one over. Where its own shape does not take it, one plain block that does
  (60 m at the most before the height scale, not the lot's 400 m as one slab); where no block can (too shallow, too low), a
  building kept under the beams with a plain parapet roof, and the line goes over it. No set piece (mall, car park) there.
- **The tunnel is the building's own** (`BuildingSite.Tunnel`, a `SiteTunnel`: which way, its two sides, its first and last
  storey), so every system sees the same one with no cache to be ahead of: whole storeys (`MonorailNetwork.TunnelStoreys`),
  its floor the storey's the beams' undersides are in, or the next up where they are within 0.7 m under it (the beams lie in
  that floor); two storeys as a rule, 12.8 m.
- **The walls** (`World/Bridges/MonorailTunnels.cs`): each mouth is rows of openings in the wall (`BalconyDoor`, kind `Opening`, unit
  `MouthUnit`, the whole row high, given with the footbridges' doorways by `Footbridges.DoorsOf`), so the near wall is cut on
  both faces by the builder that cuts every doorway, no window is hung in a mouth (`IsMouthCell`) and the facade is kept clear
  before it. The distant building and a tall one's upper part are one panel a wall: four round a mouth
  (`AddWallPanelRoundAMouth`). The floors inside the tunnel are cut to either side of it; a lining wall stands along each side
  that is not the building's own outer wall (`AddTunnelLining`; the distant shell gets a floor and a ceiling too). The street
  front stays whole: its windows on those storeys look into the tunnel.
- **The rooms** (`World/Interiors/FloorPlanCut.cs`, `InteriorPlan.Tunnelled`): the storeys a tunnel takes have the typical plan
  without what the tunnel's band reaches: those rooms gone, and the rest of a flat that loses one; a doorway into a room that
  is gone walled up; no wall left standing in the band. What the band leaves of a room that is gone is dead space.
- Tests: `MonorailTunnelTests` (every building on the line's way has it through a tunnel that holds the cars or stands under
  it; a tunnel's storeys, sides, stair and lift; its mouths; the storeys laid out round it), `MonorailTunnelPlayTests` (a car's
  body swept along both beams through a building meets nothing; the walls round the mouths; the floor and the lining).
  Pictures: `MonorailTunnelCapture` (`tunnel-*.png`). `tools/cityplan -- monorail` lists each stretch and what the line meets.
- **In a tunnel the beams stand on plinths** (`CitySurfaceBuilder.BuildTunnelPlinth`): a concrete block across under both
  beams every 12 m, from the tunnel's floor up to their undersides; none where the beams lie in the floor itself.
- On `main` since 2026-12-06 (aeee724e). Full EditMode green (3202); full PlayMode red only on the four known.
- **Not built: a station inside a building.** What it would take, as far as it was thought through: a district centre's
  station on a face the line goes through the buildings of, the band as wide as the platforms (16 m, not 9) and as high as a
  hall, through however many buildings stand along the platforms (their party walls open between them); every building there
  made to take it (tall enough, one plain block, and sealed where it is too shallow to keep its stair and lift clear, since a
  sealed block has no core to be in the way); and the way in from the street, which is the real work: the station's own
  stairs and lifts have no strip to stand on there, so either a hall cut for them out of a building's lower storeys with a
  doorway in its street front, or the buildings' own lifts and stairs with doors from a landing into the tunnel. The line's
  columns next to a mouth are wherever the open-air rule put them.

### The new seed goes in (2026-12-04): what it took

Cutting the lots under the line changes which building has which number, so the seed had to be rerolled (a home is kept by seed and
building). Seven candidate seeds were tried; every one failed older systems that had only ever been green on 88522927, each test
having met one lucky world. On 33294469 they were gone through one by one, the real faults mended where they arose and the tests
that had leaned on their sample made to stand on their own:

- **Mended in the game.** A floor plan that broke its own rules (`ApartmentLayout.Sound`); a car park's fence across its way in at
  a sharp corner; a sewer room with a tunnel passing by its junction; a garage drive 1.2 cm proud of the road. The expressways'
  ramps and the ground by them (docs/HIGHWAYS.md, "The feet on a new world": a ramp running in beside a steep street, no ramp to a
  street too steep for it, a ramp along a hillside closed down its sides, a parapet's pieces meeting at a bend, a distant chunk's
  paving on the terrain's mesh, a car park's drive under the road as drawn). A point near the end of a very long building was in
  no building (`PlanWorld.BuildingAtHeight` searched three chunks round the point: a 396 m row of flats lost the homes in its outer
  two thirds; `_longBuildingsByChunk`). A stair up the outside to a roof led into the hatch of the stair inside (`RoofStairs.
  OverTheHatch`). A garage's opening was too low to walk in under where its drive falls into the garage (`GarageOpeningClear`).
- **Tests that leaned on their sample.** The window test's first building was a round tower (its north wall is no wall); the
  footbridges' share between tall blocks was held against the tall blocks' own share, not the chance of two (and the rule itself
  had no test: `APairOfBlocksIsBridgedTheMoreOftenTheTallerItsShorterOneIs`); the bridge glass test looked 30 chunks round the
  spawn; the storey test wanted a wall on one side of the first corridor; the rain test took a bridge with 2.1 m under it for one
  to stand under; the window vault test counted a hop over a yard's wall beside a window as going through it; the car test took
  a drive of 20 in 100, which a garage too shallow for its climb has and no car gets up; the coat tests walked the scene's
  player forward from wherever the world lands them (`ClearFloor`: a floor of their own in the sky).
- **Left red, and not of the world:** `CoatCrouchPlayTests("midnight_coat")` (3.7 cm, as since 12-01), `SwordsmenAtAWallPlayTests`
  (as before), and `CoatLegsPlayTests("green_fur_hooded_parka")`: a thigh through the parka for 4 or 5 frames in the bat's and the
  bo staff's walking swings, where 3 frames passed on the old landing spot by one frame.

A new seed is still to be measured before it goes in: `tools/cityplan -- tutorialseeds` and `-- monorail` on both cities, then both
full suites. Other seeds tried still show ramp faults of kinds this one has none of (docs/HIGHWAYS.md, Not done).
