# Building types: proposal (2026-11-29)

Owner, 2026-11-29: "we should start figuring out building types so when we add furniture to all the interiors it knows the right type of furniture
to put". Part of the 2026-11-27 list (building types and their look first, then furniture, loot, claimable rooms).

**Nothing here is built.** Decided so far (owner, 2026-11-30, see "Decided" and "Districts" below): every type on the list can occur; rooms are
mostly left as they were, with some mix; the types are spread by districts, and the city stays a megacity in all of them.

## The rule: what a building is follows from what it looks like

The city already decides each building's outside from its seed (`WindowGrid.PlanFor`): its window style (`FacadeStyle`), whether the ground floor
is a shopfront (`WindowPlan.Storefront`), balconies and walkways (`ApartmentFront`), its size (`BuildingMass`) and its district (`ZoneKind`). The
type must agree with that, or a glass office tower opens into a flat. So the type is read off the outside, not rolled separately:

| Outside (exists today) | Inside (proposed type) |
|---|---|
| Glass from floor to ceiling (`Curtain`), towers, downtown | Office tower, or a hotel |
| Bands of glass (`Ribbon`) | Office block, or apartments |
| Separate windows in a solid wall (`Punched`), balconies or walkways | Apartments |
| Small punched windows, low, old quarter | Old walk-up flats |
| Irregular windows on a long concrete slab (`Scattered`, `Slab`) | Housing block |
| High strip of windows over a blank wall (`HighBand`), sheds | Warehouse or workshop |
| Nearly blank (`Blank`) | Storage, cold store, power substation |
| Shopfront on the ground floor | A business downstairs; flats or offices above |
| Mall, car parks | Already their own buildings |

A building can have more than one type **by floor**: the ground floor of a shopfront building is the shop, the floors above are flats. Each piece of a
stacked building is already its own building (`Massing`), so a podium of shops can carry an office tower.

## Proposed types (mine)

**Homes**
- **Apartments**: a lobby with mailboxes; each floor split into flats (kitchen, living room, bedroom, bathroom).
- **Old walk-up**: small, cramped flats; a shared bathroom per floor; no elevator.
- **Housing block**: long corridors of tiny flats; a likely place for a gang hideout.
- **Hotel**: lobby and reception desk; corridors of rooms (bed, wardrobe, bathroom); a suite at the top.

**Work**
- **Office tower**: lobby with a security desk; open-plan desks, meeting rooms, a break room; an executive floor at the top with a safe.
- **Office block**: the same, smaller and older.
- **Warehouse**: one big hall of shelving racks and crates, a loading dock, a small office.
- **Workshop**: workbenches, tools, machinery.

**Ground-floor businesses** (one per shopfront building): corner store, noodle bar or restaurant, bar, pharmacy, clothes shop, electronics shop,
pawn shop, gun shop. Each has a front (counter, shelves, till) and a back room (storage, a small office).

**Rare buildings** (one-offs, kept apart, like the malls): police station, hospital, bank, power substation (fits getting electricity back on), and
anything the lore wants. `WindowGrid` already gives "hospital", "bank" and "supermarket" a look; nothing in the plan hands them out yet.

## Elevators (decided by the owner, 2026-11-29)

- **Every building of more than three floors has one**, except an old walk-up. Floors are 6.4 m tall (two window rows): four floors is about 25 m,
  a real eight-storey block, and real buildings that tall always have lifts; three floors (19 m) is a climb people accept in old buildings.
- **It runs only where the building has power** (`PowerGrid`, one building in ten today). In the rest it is dead: its doors can be pried open and
  the empty shaft is a way up (a ladder) or down (a drop). A reason to get a building's power back on, which claiming a whole building needs too.
- **Every building keeps its stairs.** The elevator is only ever an extra way up; a dead one never traps anyone.

## How it carries into furniture (the next steps)

Type, then the floor's programme (lobby / flats / office floor / shop), then typed rooms, then each room's furniture from the kit in
`docs/LOOT_AND_BUILDING_LEVELS.md` (4.2), then the loot in that furniture. All of it a pure function of the building's seed, like the city, so every
player sees the same rooms with nothing sent.

## Decided (owner, 2026-11-30)

"ideally pretty much all of these places would have a possibility of occurring and the state the rooms were left it should be generally not
ransacked but somewhat of a mix. what we need to figure out is how to separate building types in a way that makes sense with by making
'neighborhoods' or whatever we want to called it, districts maybe. but I want to maintain the megacity theme like the mostly residential areas
arent going to look like a suburban neighborhood it will still be larger buildings."

- Every type above can occur.
- Rooms: mostly as they were left (furniture in place), some ransacked: a mix.
- Types are spread by **districts**; a living district is still big buildings, never a suburb.

## Districts (my proposal, 2026-11-30, not decided)

The city already has districts, but they say only how BIG the buildings are (`ZoneKind`, from population). Measured on the game's city
(seed 48398181): Urban 12,813 buildings (half the city, 60 m on average), Core 6,312 (81 m), Residential 4,856 (28 m), Old town 719 (31 m),
Outskirts 544 (14 m, two floors, the only suburb-like part), Industrial 540 (18 m).

The proposal: a second layer, what a district is FOR, laid over the size layer by its own smooth noise about 1.5 km across, so a living
district can be as tall as downtown (Hong Kong's housing estates) and downtown's size of building can hold flats. Each district is a mix
weighted toward its use, never one type only, and its edges blend into the next:

| District | Mostly | Also | Ground floors |
|---|---|---|---|
| Downtown (the Core) | office towers, hotels | luxury apartment towers, the bank | clothes, electronics, restaurants, bars |
| Business | office towers and blocks | hotels, apartments | restaurants, bars, corner stores |
| Housing | apartment towers, housing blocks | old walk-ups, small offices | corner stores, noodle bars, pharmacies, pawn shops |
| Market | shops on every ground floor, walk-ups above | hotels, workshops | every kind of shop, bars, street food |
| Old quarter (Old town) | old walk-ups | workshops, small offices | noodle bars, pawn shops, corner stores |
| Industrial | warehouses, workshops | housing blocks for the workers | gun shops, pawn shops, corner stores |

Rare buildings are spread by distance, not chance: a police station and a hospital every so many districts, banks downtown and in business
districts, power substations in industrial ones and spaced out across the city (the grid needs them everywhere).

The district then decides the type, and the type the outside (a housing tower gets balconies and punched windows, an office tower glass):
the reverse of "the rule" above. A city-generation change, so the world seed is rerolled.

## More from the owner, 2026-11-30 (later)

- "we are prepping this megacity for the next level of the interiors being filled with stuff but i want to get the layouts and buildings
  types and districts figured out first".
- **A continuous megacity**: "the large empty gaps im speaking of are like the ingame districts separating themselves from eachother not
  like building on the same street. i want to it to look like a giant continuous megacity". Today the built-up parts are clumps round the
  downtown and the satellite centres with unbuilt wedges between, bare riverbanks and bare ground round the interchanges (seen on the plan
  map, `tools/cityplan`; the cause of each gap not yet traced in the code).
- "work on improving pedestrian plazas and walkways" (what bothers them about today's is not yet said).
- **Furniture waits** until the types are settled: "or else it will just be random stuff out of theme for the buildings they are in".

- **Answers (2026-11-30):** the unbuilt wedges on the plan map are the gaps meant; **no rivers** ("no rivers yet im not sure if there
  will be much water if any at all in the city"); apartments first; a tall tower can be entered on **every floor**, "with a walkable way
  of getting there".
- **Shops wait** (2026-11-30): "hold off on the shops dont focus on that they are not going to be super common they will mostly be in the
  hub some blackmarket shops on ground or like homeless encampments selling stolen stuff". So the ground-floor businesses in the table
  below are not to be built now, and places to buy things are the hub's, black-market shops and encampments ("maybe a few robot run shops
  but not really something we need to focus on right now"). Not yet asked: whether a dead shop (a pharmacy to loot) still exists as a place.
- **Continuous city, first try (2026-11-30, not in the game):** on the game's scale only, in `PlanConfig.For`: `RiverBand = 0` and
  `LakeLevel = -2` (no water; `Hillock`'s `wet` must then be 1, it divides by the band), and a floor under `PlanFields.Population`
  (`pop = floor + (1 - floor) * pop`, floor 0.30). On the plan map the wedges between the centres are gone and the sites go from about
  25,800 to 27,900 with the same 16,000 road nodes. Left: the bare corridors and interchange insides along the expressways, and the unbuilt
  middles of big blocks. Not kept in the code: it needs the seed rerolled and the full test run, with the districts in the same pass.

Order proposed to them: this paper pass; one remake of the map (continuous city, districts, taller living areas, no Outskirts, the
monorail's route reserved); plazas and walkways; one type built fully (apartments proposed); the other types; then furniture and loot.

## The chain: type, floors, rooms (my draft, 2026-11-30, for the owner to edit)

Furniture will hang on the ROOM type, not the building type (a kitchen is a kitchen in a cheap flat or a hotel suite): the type decides which
rooms a building has and where. Variety comes from two dials on every building rather than a long list of variants: **how rich** (cheap,
normal, luxury: the size of the rooms and the quality of what is in them) and **what happened to it** (left as it was, most of them;
ransacked; taken over).

| Type | Ground floor | Floors above | Top and below |
|---|---|---|---|
| Apartments | lobby with mailboxes, manager's office | a corridor of flats: living room, kitchen, bedrooms, bathroom | bigger flats or a penthouse at the top; storage cages and the boiler below |
| Old walk-up | a stair hall (or a shop) | a landing of small flats: one main room, a bedroom; one shared bathroom a floor | washing lines and sheds on the roof |
| Housing block | an open hall with a wall of mailboxes, the caretaker's room | a long corridor or outside walkway of one-room flats; a shared laundry | the same to the top |
| Hotel | lobby, reception, luggage room, a restaurant or bar with its kitchen | a corridor of guest rooms, each with a bathroom; a housekeeping closet | suites at the top; laundry and staff rooms below |
| Office tower | lobby with a security desk, mail room | open-plan desks, meeting rooms, a break room, toilets, a server room | the executive floor: the boss's office, a boardroom, a safe; archive below |
| Office block | reception | small offices off a corridor, a break room, toilets | an archive |
| Warehouse | one hall of racks, a loading dock, a small office, a locker room | a gallery or none | none |
| Workshop | the workshop floor, a tool store, an office | storage | none |
| Police station | front desk, waiting room, cells | the offices, interview rooms, locker room | the armoury and evidence room, locked |
| Hospital | reception and waiting, emergency room | wards, examination rooms, an operating theatre, a pharmacy | staff rooms at the top; the morgue below |
| Bank | the banking hall, tellers, the manager's office | offices | the vault and safe-deposit room below |
| Power substation | the switch hall, a control room, a battery room | none | the transformer yard outside |
| Station tower (the train goes through it) | as its host (apartments or offices) | the station on the 3rd or 4th floor: platforms, a ticket hall | as its host |

Malls and car parks are already their own buildings.

| Ground-floor business | Front | Back |
|---|---|---|
| Corner store | shelves, a counter | stock room |
| Noodle bar or restaurant | dining room | kitchen, cold store, toilets |
| Bar | the bar room | keg cellar, a small office, toilets |
| Pharmacy | shop floor | the dispensary (locked), stock room |
| Clothes shop | shop floor, fitting rooms | stock room |
| Electronics shop | shop floor | repair bench, stock room |
| Pawn shop | a counter behind a grille | the back store (locked) |
| Gun shop | shop floor, a counter | the armoury (locked) |

**The room types this makes** (each gets one furniture list later): lobby, corridor, living room, kitchen, bedroom, bathroom, laundry,
storage, boiler room, hotel room, suite, reception, small office, open-plan office, meeting room, break room, toilets, server room, archive,
executive office, dining room, restaurant kitchen, bar room, shop floor, stock room, warehouse hall, loading dock, workshop floor, locker
room, cells, armoury, evidence room, ward, examination room, operating theatre, morgue, banking hall, vault, control room, switch hall,
platform, ticket hall.

Found in the code while drafting: every floor of every building is one open room with one carved corner room (`BuildingInterior`), and a
building is fitted out only up to `MaxFloors` = 10 storeys (64 m), sealed above. The floor-plan generator is the big job; how much of a tall
tower can be entered is open.

## Open, for the owner

0. The chain above: types, floors and rooms to keep, cut, rename, add. How much of a tall tower can be entered (every floor; the first ten
   as now; the bottom floors and special top floors). Apartments as the first type built. Rivers kept, built up to their banks?
1. The districts: keep, cut, rename, add?
2. The Outskirts (two-floor buildings with green between, 2% of the city): make them housing or industrial like the rest, or keep a few
   low edges?
3. The Residential size (28 m, about four floors, on average): raise it so living districts are as big as the rest?

## Built 2026-11-30: the map remade (step 1)

Owner: "go ahead with step 1 but leave the water in the sewer". World seed 48398181 -> **50401637** (`tools/cityplan -- tutorialseeds`: a flat,
sunny landing by the tutorial house). On the game scale only; the classic city the tests run on keeps its water and open country.

- **No surface water** (`PlanConfig.SurfaceWater`, off for every scale but the classic): no dry channels, no bridges over them. The sewers
  keep their water (`SewerPlan.Water.cs`, untouched). **Lost with the channels: the sewers walk-in mouths**, which came out under the
  bridges (`SewerOutfall`); the open manholes are the ways in until mouths are given a new place (a gated arch in a wall, with the alleys).
- **No open country between the centres** (`PlanConfig.PopulationFloor` 0.35, `PlanFields.FloorSlope`): low land is lifted to the floor, the
  centres stay the size they were. No Outskirts district is left.
- **Built up to the expressways** (a fix): an interchange kept clear one hull round ALL its ramps, up to 4.5 km2 at one crossing and
  11.7 km2 in all, and every lot inside was dropped: whole street blocks beside the expressways stood bare. Now only the inside of each
  loop and the sliver beside each ramp is kept (`ExpresswayPlanner.Ramps`); the rest is cut back from each deck by the usual 5 m. Street
  blocks with no building at all: 6.3 km2 -> 0.7 km2 of 94.
- **Districts** (`PlanWorld.ZoneFor`): dense land is a business district (`ZoneKind.Urban`) or a living one (`ZoneKind.Residential`) by a
  noise 1.4 km across, so living districts are as tall as business ones; an old quarter and an industrial district are pockets that can lie
  in among them (up to population 0.68 and 0.62), the old quarter held low (8-20 m at the classic scale). Mid-density buildings are taller
  (`PlanConfig.MidRiseLow/Span` 16 + up to 48 m, was 10 + 28). On the new seed: Downtown 26 % of buildings (89 m on average), Business
  26 % (59 m), Living 40 % (58 m), Old quarter 5 % (19 m), Industrial 3 % (22 m).
- **Every building has a type** (`World/Buildings/BuildingType.cs`, `BuildingTypes.For(site)`): from its district, size and seed. Apartments 35 %,
  office blocks 19 %, housing blocks 17 %, office towers 17 %, hotels 8 %, old walk-ups 1.5 %, warehouses and workshops 1.6 %; car parks
  and malls keep theirs. A walk-up is four storeys at most, an office tower 60 m at least, a hotel 25 m at least. **The outside follows
  the type** (`WindowGrid.PickStyle`): homes mostly separate windows in a wall, offices mostly glass; balconies and walkways only on homes
  (`ApartmentFront`). Not yet handed out: the rare buildings (police station, hospital, bank, substation) and the station tower.
- **The lift rule** (`BuildingTypes.HasLift`): over three storeys, not a walk-up, a shed or a car park. Nothing is built from it yet.
- `tools/cityplan`: `CITYPLAN_TYPES=1` colours the map by type; the report counts districts and types.
- Tests: `BuildingTypeTests`, `MegacityPlanTests`.
- Not in this step: the unbuilt middles of big blocks (they become courts and alleys in step 2).

## Planning round the monorail and the lifts (owner, 2026-11-30: "start planning around monorails and elevators as well")

**Monorail** (`docs/LAYERED_CITY_PLAN.md` L4; nothing built). It needs no land of its own: the line runs on piers down the middle of the
boulevards and arterials, 12-16 m up, as much of Chongqing Line 2 does, so it is a pure function of the plan (`MonorailPlan.For(plan)`, like
the sewers) and can be added without remaking the map. Planned shape: a loop round the downtown and lines out to the district centres
(`CityPlanData.Centres`), a station every 700-900 m at a junction, one in every district centre. Where the line passes a tower of twelve
storeys or more that fronts its street, the station is inside the tower on its 3rd or 4th storey (the station tower): that building keeps its
type and its other floors, so the floor-plan generator needs a station floor it can put into any tall type. The trains run to a timetable
worked out from the world clock, so nothing about them is sent. Open with the owner: the bare beam of their photos (a balance beam for
parkour) or a walkable deck.

**Lifts.** The floor-plan generator places a building core first: the stairs and, where `HasLift` says so, a lift shaft through every
storey, opening onto each floor lobby or corridor. Every storey of a tower is entered ("everyfloor with a walkable way of getting there"),
so the stairs go to the top as well (today a building is fitted out to ten storeys and sealed above: `BuildingInterior.MaxFloors`); a
tower repeats one typical floor, and its floors are only meshed near the player. A lift runs where the building has power (`PowerGrid`); a
dead one has doors that can be pried open and a ladder up the shaft. A station tower lift stops at the station floor.

**Owner, 2026-11-30, on the lifts:** "buildings with elevators should still have a stairway option to go up and down buildings of that
height will likely need a stairwell". So: every building with a lift has stairs as well (already the rule), and a tall one has them as a
**stairwell**: an enclosed stair shaft with a door on every storey, beside the lift in the core, not open flights standing in the rooms.
Proposed line: a building over four storeys has the stairwell; a lower one keeps open stairs in its rooms as today.

### Found on the new city and mended with it (2026-11-30)

- **Roof stairs on two arms of one L** stood in each other at the inner corner (classic seed 50401637, buildings 8658 and 8659): a tower
  now also looks past each end of its stretch along the wall's own line for a lower-numbered block (`RoofStairs.RoomRoundIt`).
- Tests that leaned on the old map: the sword's real-input walks now head down an open street (`OpenRun.Face`); the garage walk no longer
  fails when the unusable opening is the first of the two, and ends a stride onto the deck; the balcony climb skips a start that has
  something standing in it; the pedestrian street's height is read on one no expressway crosses; the fall's landing is tested in the
  game's own city; the stair-less floors' allowance is 0.4 % (to be none with the floor plans).
- **Open:** the green parka's front lets the knee through for 4 frames in the bo staff's first light swing (the test allows 3). The
  ground at the spawn is flat: it is the coat, not the map. The point is 63 % on the hips, so the panel cannot carry it far enough; to
  be mended in the parka's skinning or the solver. `SteadyFrameTime` still flags `LoadAndSelectBench.cs`, as before.

## Step 3, first part: the floor plan of a block of flats (2026-12-03; the plan only, not yet built in the game)

Owner, 2026-12-03, as the step began: the stairwell and the lift "dont need to be beside eachother i mean they can be but it shouldnt be
a requirement we want variation in the building layouts"; no mail room in every entrance ("maybe different types of 'mailrooms' some not
even being mailrooms just a mailbox"); "make sure apartments with balconies make sense"; and, with three plans of real blocks of flats,
"every room shouldnt just be a square or rectangle".

**What there is** (`World/Interiors`): `InteriorPlan.For(site)` gives a block of flats every storey (no ten-storey cap, no sealed space
under the roof), one stair core in the same place on each (`BuildingStairs.CoreAt`), a lift where the lift rule asks for one, and three
floor plans: the ground floor's (round its entrance), a typical floor's, and the top floor's (fewer, bigger flats). A `FloorPlan` is its
rooms by type (`RoomType`), the walls and doorways between them, its flats, and the back wall's balconies flat by flat. Nothing in the
game reads it yet: the mesh, the lights, the claimable rooms and the balcony doors still build the old one open room a floor.

**How a floor is laid out** (`ApartmentLayout`): strips and slots.
- The floor is cut along its long side into a corridor with a band of rooms either side; a floor too deep for that (a band over 16.5 m)
  gets several such spines with links through the bands between them; one too shallow gets one band with its corridor along an outer wall.
- Each band is cut across into slots: the stairwell (end on to the corridor in a band deep enough, else along it with a recess for its
  doorway), the lift (across the end of a corridor, beside the stairs, facing them, or somewhere else along the floor), the links, the
  ground floor's entrance hall, and flats in what is left. Too short a leftover for a flat is a store room; too narrow for a door, a duct.
- Every line that runs out to an outer wall stands on one of that wall's window column lines, so no wall ends in a window. A wall that is
  glass from end to end (a curtain wall, ribbon windows: panes up to 7.7 m) is met on lines within its panes too, 2.4 m apart at most
  (`InteriorPlan.WallLines`): columns that wide left a floor with a 7 m corridor and 3,500 m2 flats. A flat at the
  end of a band is turned so that what stands against the end wall is a bedroom the band's whole depth or the living room with its
  kitchen open to it.
- A flat: the living room and the bedrooms (none, one or two) out at the windows; along the corridor a strip with the hall inside the
  front door, the bathroom and the kitchen. What the strip leaves over belongs to the room beyond it, so a living room is an L round its
  kitchen and a bedroom an L round its closet or its own bathroom; one flat in five has no hall, and its front door opens into the living
  room's leg. A room is one rectangle or several that touch (`PlannedRoom.More`).
- The entrance: a hall through the front band, a corridor that ends at the street door, or a lobby along the front wall, by the floor's
  shape; and by the dice no mailbox, one mailbox, mailboxes on the hall's wall, or a mail room beside the hall (`EntranceKind`; the
  mailboxes themselves come with the furniture).
- Balconies (`FloorPlan.Balconies`): one for each flat with a room against the back wall, its door in the stretch of the living room,
  else a bedroom, else the kitchen: never a bathroom's or a closet's, never across two flats.

**Measured on the game's city** (seed 88522927, `tools/floorplan -- survey`): 10,080 of 10,699 blocks of flats have a plan (the rest are
floors under about 500 m2, half of them under 156), 85,508 storeys, 1.49 million flats of 24 to 331 m2 (half under 97); on typical
floors 46,000 studios, 63,000 one-bedroom and 7,500 two-bedroom flats, and 70,000 living rooms and bedrooms that are not one rectangle. `FloorPlanFaults` finds nothing
wrong with any of them (every room walked to, no doorway under a metre, no wall ending in a window, the street door into the hall).
`tools/floorplan -- sheet` and `-- draw <id>` draw them.

**Not done:** building any of it in the game (the mesh, lights, claimable rooms, enemies indoors, balcony doors following the plan); the
lift itself; the second kind of floor the owner's pictures show (flats round a landing in the middle, for compact floors); a hallway
inside the bigger flats; the walkways on the street wall (no doors onto them); footbridges' doors (they open into whatever room is
there); doors with leaves between rooms; the other building types.

## Step 3, second part: the plan built in the game (2026-12-03)

A building with a floor plan (`InteriorPlan.For(site)`, blocks of flats so far) is now built from it:
- **Every storey**: `BuildingInterior.FloorCountFor(site)` is the plan's count (the height-only form still stops at ten, for buildings
  with no plan and for the footbridges, which were laid out against it); `BuildingStairs.PlanFor(site)` is the plan's one stair core. So
  the chunk's mesh has a floor and a flight on every storey of a tower of flats, clear glass and inside wall faces all the way up, and no
  corner room.
- **The rooms' walls are not in the chunk's mesh.** A block has forty rooms a storey and a tower thousands. `StoreyDetailStreamer` (on
  the city's streamer, which makes it as it wakes) builds the walls, the lintels over the doorways and the lift's shut doors of the
  storeys level with the viewer, give or take one, in buildings within 45 m (`StoreyDetailRules`), one storey a frame, each its own
  object with its collider; they are dropped beyond 60 m or two storeys. `CityMeshBuilder.BuildStorey` makes one storey's.
  `StoreyDetailStreamer.BuildAround` makes them at once for a capture or a test.
- **Balconies**: the band's edges are worked out storey by storey from the plan (`ApartmentFront.RowEdges`): a balcony for each flat with
  a room against the back wall, none where the stairwell, a corridor's end or a store meets it; `BalconyDoors` puts each one's door in
  the stretch of the flat's living room (else a bedroom, else the kitchen), and every one opens.
- **Lights**: `RoomLighting.PlansFor(site)` gives a planned building its stairwell's lights only. The rooms have none yet.
- **Claimable rooms**: `HomeRoom.Of` gives a planned building none (it has no corner room), so no found furniture either, until flats
  can be claimed.
- **Enemies indoors** stand along a corridor (`MobHabitats.TryIndoorSpot`), which is clear of walls on every storey.
- **A block with another volume on its roof** (a tower on a podium) puts its stairwell where its top flight comes out beside that
  volume, the way into it (`ApartmentLayout.Input.RoofObstacle`); where it cannot (646 volumes of the game's city), the block has no
  plan and keeps stairs that change from floor to floor. So 9,434 of the 10,699 blocks of flats are planned.
- **Cost** (game city, the 441 chunks round the spawn, `ChunkCostBench`): a full-detail chunk 23.9 ms before, 24.2 ms after on average
  (median 1.9 both), a far one 1.0 ms both: the plans and the extra storeys of towers are in the noise. A storey's walls are 0.7 ms
  to make and cook (`StoreyDetailPlayTests` prints it), one a frame.
- Pictures: `ApartmentInteriorCapture` (Logs/CityShots/flats-*.png). Tests: `StoreyDetailTests`, `StoreyDetailPlayTests`.

**Not done (in order):** an enemy on a storey whose walls are not built yet walks
where they will stand; a footbridge's mouth opens into whatever room is there; the walkway on the street wall has no doors; the other building types.

## Step 3, third part: the rooms lit and furnished, a flat a home (2026-12-03)

Owner, 2026-12-03: "keep working until you get rooms furnished with proper furniture for their room types."

- **A room as what goes in it sees it** (`World/Interiors/RoomShell`): the floor between its walls (its legs too: `Floors`), which
  stretches of each of its four sides are solid wall and which side is an outer wall with the windows, the floor kept clear inside
  every doorway, open side, balcony door and the street door, and where its light switch is (beside its doorway; on the nearest
  inner wall in a room with no doorway of its own).
- **Lights** (`RoomLighting.PlansFor(site, floor)`, `RoomLighting.Storeys.cs`): every room of a storey has its own fitting and its own
  switch, by what the room is: a warm centre fitting or pendants in a living room and a bedroom, tubes or downlights over a kitchen,
  downlights in a bathroom, and the shared parts (corridor, entrance, mail room) alike through the building. A leg of an L-shaped
  room big enough gets a fitting of its own. A room's key is its number on the floor (`InteriorPlan.RoomNumber`, 16 and up; 0, 1 and 2
  stay the hall, the corner room and the stairwell of a building with no plan, and a planned building's stairwell is still room 2).
  The fittings and the switch plates are drawn with the storey's walls (`CityMeshBuilder.BuildStorey`); in a building with power
  the storey's object carries the rooms' glow and lamps (`ChunkRoomLights`, the same as a chunk's). `LightSwitchInteractor` looks
  among the rooms of the storey the player is on. `RoomLightsNetwork` carries the new room numbers.
  **Not done:** a lit flat's windows do not glow from the street once its storey's walls are dropped (60 m).
- **Furniture by room type** (`World/Interiors/RoomFurnishing`): a bed (a double in a big room), nightstands, a wardrobe, a dresser in
  a bedroom; a sofa with a television across from it over a coffee table, a dining table and chairs, bookcases in a living room (a
  studio's bed there too, and a kitchen run along one wall where the flat has no kitchen of its own); fridge, sink, stove and
  counters side by side with wall cupboards hung over them in a kitchen; a toilet, a bath and a basin in a bathroom; a coat rack in
  the hall; shelves, crates and lockers in a store; mailboxes where the building takes its post (`EntranceKind`: a bank on the
  entrance wall, one box, or a mail room of banks); a radiator or a plant in a corridor. Everything stands against a solid stretch
  of wall or in the open floor, tall things off the window walls, nothing on floor kept clear, and whatever would shut a doorway
  off from another is taken out again (a flood over a 10 cm grid, a body's width).
- **How a flat was left** (`RoomFurnishing.StateOf`; owner, 2026-11-30: "generally not ransacked but somewhat of a mix"): 70 in 100
  lived in, 20 half empty (what is plumbed in, and under half of the rest), 10 bare (what is plumbed in only).
- **New pieces**: toilet, washbasin, bathtub, kitchen sink, stove, wall cupboard, shelves, radiator, workbench, mailbox, mailboxes
  (`HomeFurniture.All`, `FurnitureItems`): all can be carried off and put down like the rest. One that hangs on a wall
  (`HomeFurniture.Hung`, `MountHeight`) goes to a wall when it is put down and other things stand under it.
- **A flat is one home** (`HomeRoom.Flats.cs`, docs/HOMES.md): all its rooms go by the number of its first, a bed anywhere in it
  claims all of it with everything found in it, and its owner's furniture goes in any of its rooms. A corridor, an entrance hall, a
  mail room and a store hold what is found in them (it can be carried off) and are nobody's to claim.
- **Shown near the player only** (`HomeFurnitureView`): the flats and shared rooms within 28 m on the player's storey, and those right
  by them on the storeys above and below, one a frame, nearest first; a room whose furniture changes is built again in place.
  Further off than that every storey near the viewer has its furniture drawn as one mesh, nothing of it to use (2026-12-11;
  docs/HOMES.md, "Seen from the street").
- **Measured** (`tools/floorplan -- furnish`, the game's city, the three storeys of each block whose plans differ: 27,662 storeys,
  291,459 flats): nothing off its floor, in a doorway or in another thing; 94% of the flats somebody lived in have a bed, 99% of
  kitchens a sink, 98% of bathrooms a toilet; a living room 7.7 pieces, a bedroom 3.9, a kitchen 3.6, a bathroom 2.8; every room
  lit, 1.7 fittings and 1.3 lamps a room; 2.3 ms to furnish and light a whole storey.
- Tools: `tools/floorplan -- furnish [seed]`; `draw` and `sheet` now show the furniture, the fittings (gold) and the switches (pink).
  Tests: `FlatFurnishingTests`, `StoreyDetailPlayTests`. Pictures: `ApartmentInteriorCapture`.

## Step 3, fourth part: the lift (2026-12-03, night)

What the owner decided (above, "Elevators"), built:

- **The shaft is real** (`World/Interiors/Lifts.cs`: `LiftPlan`; `CityMeshBuilder.Lifts.cs`): a hole through every floor but the
  roof, with its own walls from the street to the roof and a doorway on every storey, in the chunk's mesh (whoever is in it sees all
  of it; a storey's own mesh leaves those walls out). The pit is the ground floor.
- **The cabin does not travel** (`World.Lifts`, the rules; `View/Buildings/LiftView.cs`, what is seen). It shuts its doors, waits as
  long as the ride would take (1.6 s and 0.7 s a storey), and half way through it is at the other storey: each machine carries its
  own player there in the same moment (`Lifts.Carried`). Nothing can be seen of that from inside a shut cabin or from a landing, and
  no body rides a moving floor, which a body that owns its own movement does badly. One cabin a building, made while any of its
  storeys is built (and kept while others are on their way: a long ride leaves every one that was built), and a pair of sliding doors on
  every landing that is built.
- **With power** (`PowerGrid`): E on the button beside the doors calls it; it comes, opens for five seconds and shuts. E on the panel
  inside opens the board of storeys (`UI/Hud/LiftPanelView`: arrows or the D-pad, E or Enter, a click; G is the street); the storey
  it stands at opens the doors again. Calls made while it is busy are served after that, in the order they came. It stays where it was
  last sent. **Its doors do not shut on a player** (2026-12-17, as a monorail car's: the owner's word of 2026-12-06): while this machine's
  living player stands in the doorway it asks that they be held (`LiftAsk.Hold`), and the storey picked meanwhile is kept.
- **Without power** (nine buildings in ten today: nothing in the game turns the power back on yet): the cabin is stuck at the top
  floor and the buttons only click. E on a landing's doors forces them apart for good; behind them is the shaft: a drop to the pit,
  and **a ladder** on its side wall beside the doorways (`World/Buildings/LiftLadder.cs`), from the pit to under the cabin. Jump while level
  with a forced doorway steps off onto its landing (`Ladder.Landings`, `PlayerLadder.LandingAt`); at a shut one it hops back as on
  any ladder. So a dead tower is climbed from the street by forcing the ground floor's doors, and each storey wanted on the way.
- **In a session** (`Character/Network/LiftsNetwork`): only the presses are sent (call, send, force, hold), each machine runs the same
  rules on them; a joining player is told where the cabins stand, who waits and which doors were forced. Another rider's copy is shown in the
  cabin as it stands here, whichever machine's changed storey first (`Lifts.InItsCabin`). With each press the server says where its own
  cabin goes now and who waits (`Lifts.ErrandOf`), and a lift gone elsewhere follows it (`Lifts.Hear`): two calls to one lift in the same
  moment left its cabin at different storeys for different players (2026-12-17).
- The cabin leaves 0.3 m beside it for the ladder (`LiftPlan.Cabin`).
- Tests: `LiftTests`, `LiftPlayTests`. Pictures: `ApartmentInteriorCapture` (flats-10 to flats-14).

**Not done:** a sound for the ride and a bell; a light over the landing's doors saying where the cabin is; enemies do not use it;
a climber on the ladder is not stopped by a live cabin (a live lift's doors cannot be forced, so only one forced before the power
came back lets anybody in).

**The lift's music** (owner, 2026-12-04, with a song: "make this song constantly playing in the elevator on repeat. make the sound
confined to the elevator and just outside it while the door is opened"): `World/Interiors/LiftMusic.cs` says how loud it is to an
ear from where the ear is (all of it in the cabin; out of the open doorway only, to 4 m, less the further off and the less open
the doors; nothing through shut doors, behind the shaft or on another storey) and where in the song the shared clock is, so it never
starts over and every player hears the same bar. `View/Buildings/LiftMusicPlayer.cs` plays it to this machine's own player, one
source for all the cabins, at the player's music volume; only a lift with power plays. The song is
`View/Resources/Lift/ElevatorMusic.mp3` (the owner's, 5 MB, compressed in memory). Tests: `LiftTests.ALiftsMusicIsHeard...`, `LiftPlayTests`.

**Always playing, a tad quieter** (owner, 2026-12-04: "when its a powered elevator, when you open the door, the music should already be
playing as if its playing on loop in the elevator 24/7"; "make the music a tad quieter"). The song runs, silent, from the moment a lift
is built near the player, in step with the shared clock, and is set back to the clock's place only while nobody hears it (so it never
jumps under the ear); opening the doors fades it up from wherever it is. It was begun only when first heard, from a streamed file: the
seek into the song came late, and the first notes heard were its start. At its loudest it is 0.7 of the player's music volume
(`LiftMusicPlayer.Level`).

**Bigger cabins** (owner, 2026-12-04, from inside a cabin 1.8 m across: "make it so the smallest elevators can be is a bit bigger, this is
pretty tight"). A shaft is 3.7 m both ways at the least (`ApartmentLayout.LiftShaft`; 2.6 at first, 3.1 until 2026-12-14: "make the minimum elevator size a bit larger, as it is right now feels too small"; about 230 of the game's 23,600 buildings with a lift lost it to that). A station's is 3.0 m across its platform, all there is between the cars and the platform's outside, and 3.7 m along it; a lift across a corridor's end, as wide
as the corridor, goes only where the corridor is that wide (the 2.3 m corridors gave the tight ones). A cabin's floor is 2.5 m across
and more. Where the column line behind the shaft or beside it is less than half a metre off, the shaft reaches it, so the room behind
never has its wall against the shaft's. Test: `LiftTests.EveryLiftHasACabinABodyTurnsRoundIn`.

## Step 3, fifth part: doors in the doorways (2026-12-03, night)

- **A door in every doorway between two rooms** but the stairwell's and the lift's (`World/Interiors/RoomDoors.cs`): hinged at the jamb
  nearer a corner of the room it opens into, swinging into the more private of the two (a flat from the corridor, a bedroom from the
  living room, a bathroom from the hall). Front doors are left shut 85 in 100, bathroom doors half, the other doors inside a flat a
  quarter: from the building's seed, so every machine finds them the same.
- **E opens and shuts it** (named "Door" under the crosshair), and **walking into a shut one opens it**, as a balcony's door does
  (`View/Interactables/RoomDoorInteractor`). It is not shut on a player standing in its doorway.
- **Drawn in the storey's own mesh**, open or shut (`CityMeshBuilder.RoomDoors.cs`: a slab and a handle each side; a building's front
  doors one colour, the doors inside its flats another). One that is moved is left out of the mesh for the quarter second it swings,
  shown as a leaf of its own turning on its hinge, and built back in where it stops (`RoomDoorSwings`,
  `StoreyDetailStreamer.Remesh`: the storey's object is kept, so its lights stay lit). The new mesh is made and cooked on a worker, so the
  leaf starts as the mesh without it lands, some four frames after E, and goes as the one with it lands.
- **Shared** (`RoomDoorState`: the doors that are not as they were left; `Character/Network/RoomDoorsNetwork`): a door moved goes to
  every machine, and a joining player is told which have been.
- The floor kept clear inside a doorway is as deep as its door is wide (`RoomShell`), so an open leaf stands in no furniture.
- Tests: `RoomDoorTests`, `RoomDoorPlayTests`.

**Not done:** locks (a home's owner cannot keep others out); enemies do not open doors (a shut front door keeps them in the
corridor); the stairwell's doorway and the street door are as they were.

## Step 3, sixth part: landings and hallways (2026-12-03, night)

Owner, 2026-12-03, with plans of real flats: flats round a landing rather than strung along a corridor, and a hallway inside the
bigger flats. Both come from one step (`ApartmentLayout.Builder.ShortenCorridors`, after a storey's flats are laid):

- **The end of a corridor past its last door is nobody's way to anywhere but that door**, so it is given to that flat. The corridor
  ends short of the end wall, in a wall with the flat's front door in it; what lay beyond is a leg of the flat's hall (or of its
  living room, where the flat has no hall): its own hallway, from its front door past its rooms to the window at the end. Where its
  front door was is the open way from the hallway into the flat.
- More often the shorter the corridor (8 in 10 ends under 26 m, 5 in 10 under 45 m, 1 in 4 beyond), each end by its own throw. On a
  short floor cut at both ends the corridor is a landing in the middle, with the stairs, the lift and a few front doors round it.
- **Never** past the next way off the corridor (another flat's door, the stairwell's and the floor before it, a link, the entrance
  hall, the street door where it opens straight into the corridor), nor where the last way off is no flat's door (a store's), nor
  at an end a lift or the ground floor's lobby stands across. At least 3.2 m of corridor is left. Along an outer wall the new end
  wall stands on one of that wall's column lines.
- Each storey's plan is cut for itself (the ground floor's doors differ), so a corridor is not the same length on every storey:
  enemies indoors are put where every storey has corridor (`MobHabitats.SharedCorridor`).
- Measured (game city): rooms of a typical floor that are not one rectangle 66,166 -> 69,851: about four blocks in ten have a
  corridor ending in a hallway. `tools/floorplan -- survey`: nothing wrong with any plan.
- Test: `ApartmentLayoutTests.ACorridorsEndPastItsLastDoorIsThatFlatsOwnHallway`.

**Not done:** where the last two front doors of a corridor face each other neither flat gets the end (most symmetric floors keep
their full corridor); the small blocks with no plan at all (too narrow for a corridor and a band of rooms: about 620 of the city's
10,699) still have one open room a floor: a plan of one or two flats round the stair would suit them.

## Step 4: office buildings (2026-12-03, night)

Owner, 2026-12-03: "once apartments are furnished start on offices". Office blocks and office towers are laid out by the same
strips-and-slots generator as the flats (`InteriorPlan.HasProgramme`, `ApartmentLayout.Input.Programme`, `FloorProgramme`), so they have
everything the flats got: every storey fitted out, one stairwell, a lift, storey walls streamed near the viewer, lights and switches,
doors, furniture that can be carried off. What differs is what stands in the bands (`ApartmentLayout.Offices.cs`, `LayOfficeRun`):

- **An office block** (`FloorProgramme.Offices`): offices side by side off the corridor, each the band's whole depth with its door,
  wider in a deep band; one of every few is a meeting room.
- **An office tower** (`FloorProgramme.OpenOffices`): the band is left open to the aisle as one room of desks (`RoomType.OpenOffice`,
  no wall on the corridor's side), with a meeting room walled off one end and a manager's office off the other where it is long
  enough. A stretch under 9 m is offices with doors. **The top floor is the directors'**: big offices with doors.
- **Once a storey**: a washroom and a break room (a smaller one where the floor is short), in the first stretch with room for them.
- **The entrance** is plain (no mailboxes): its hall is the reception.
- New room types: `Office`, `OpenOffice`, `MeetingRoom`, `BreakRoom`, `Washroom`. Lit by panels or tubes, alike through the building.
  An office's door is left shut a little over half the time, a washroom's mostly.
- **Furniture** (`RoomFurnishing`): an office has a desk with its chair (a big one has it out in the room on a rug, two chairs before
  it, a sofa and a low table, a meeting table from 48 m2), filing cabinets, a bookcase, a coat rack; an open floor a block of desks
  in rows, each with its chair, at most 24 (a desk has drawers that open: hundreds would be thousands of parts), cabinets and plants
  round the walls; a meeting room a table with chairs (two in a long one) and a screen; a break room a kitchen's run, tables, a
  sofa; a washroom toilets and basins; the reception a desk, sofas, plants.
- **Nobody lives in one**: every room is a shared room (what is in it can be carried off; a bed cannot claim it).
- Measured (`tools/floorplan -- survey` and `furnish`, the game's city): 3,559 of 3,798 office towers and 3,155 of 3,891 office blocks
  have a plan (the rest too narrow, or with a volume on the roof their stairs cannot come out beside); a typical office floor: 55,292
  offices, 15,639 open floors, 19,894 meeting rooms, 6,333 washrooms and 5,898 break rooms over 6,714 buildings; nothing wrong with any
  plan, nothing off its floor or in another thing.
- A flat's room behind the stairwell or the lift (`LayRemainders`) is now one of its home's rooms (`HomeRoom.Of`): it was furnished by
  nobody and stood in by nobody before.
- Tests: `OfficeLayoutTests`. Pictures: `OfficeInteriorCapture` (Logs/CityShots/offices-*.png).

**Not done:** the other types (housing blocks, hotels, old walk-ups, warehouses, workshops, shops on ground floors) keep one open room
a floor; a safe on the directors' floor and a security desk (docs above); glass walls to the meeting rooms; desks in an open floor are
capped, so a very large one is mostly empty floor.

## Bigger small rooms, and rooms that are walked freely (2026-12-04)

Owner: "some of the apartment rooms i found felt too cramped and werent really even traversable in a way where you can walk around it
freely you have to like step over furniture to get around. make it so the smallest rooms are a bit larger."

- **Sizes** (`ApartmentLayout.Flats.cs`): the strip of small rooms 3.8 m deep (was 3.0), the rooms with windows at least 3.4 (2.6);
  hall 2.6 wide (2.2), bathroom 3.6 and 3.2 (3.0 and 2.6), kitchen 3.6 to 5.4 (2.6 to 4.8), closet 1.9 (1.5), bedroom at least 3.9
  and 4.5 wanted (3.2 and 3.9), living room at least 4.8 (4.0); a flat at least 5.8 wide (4.6) and 9 to 15.5 wanted (7.5 to 12.5), so
  the share of studios, one and two bedrooms is as it was. In the game's city a flat's floor: one in ten under 72 m2 (was 61), half
  under 118 (98). Fewer flats: 241,000 (291,000).
- **Walking a room** (`RoomFurnishing.Fitter.KeepTheWaysOpen`): the old rule let a body through wherever its 0.64 m fitted between two
  things, and counted a gap of any width between a thing and a wall as a way. Now a way is 0.9 m wide and 0.3 m off the walls, it
  joins every doorway, and nine tenths of the floor nothing stands on has to be reached from the door; what is in the way is taken
  out, last put in first. What a room cannot do without (toilet, bath, basin, sink, stove, fridge, bed) is only taken out if a
  body cannot get past it at all.
- A store room's door keeps to the stretch of its wall the corridor runs along (three buildings had it past the corridor's end
  once flats under 5.8 m became store rooms).
- **No new world seed yet**: the plan's roads, lots and buildings are as they were, but every flat's rooms are different, so a home
  claimed before this may now be another room. The seed is to be rerolled with the next change to the plan.

## Step 5: hotels, housing blocks and old walk-ups (2026-12-04)

Three more types laid out by the same strips-and-slots builder (`FloorProgramme.Hotel/SmallFlats/WalkUp`, `FloorProgrammes`):

- **Hotel**: corridors of guest rooms 4.8 to 6.4 m wide (`ApartmentLayout.Flats.cs`, `LayHotelRoom`): a bedroom out at the windows
  that comes down to the corridor as the room's own entry, its bathroom beside the entry. No mailboxes: the entrance hall is a
  reception. A guest room is a "flat" of one bedroom, so it can be claimed as a home like any other.
- **Housing block**: one-room flats 6 to 8.2 m wide (a living room with its bed, kitchen where there is room, bathroom).
- **Old walk-up**: flats 7 to 10.5 m wide, a bedroom at most, no lift (`BuildingTypes.HasLift`).
- In the game's city: 1,580 of 1,815 hotels, 5,073 of 5,676 housing blocks and 1,660 of 1,778 walk-ups have a plan (the rest are
  too small or an odd shape); 24,408 buildings with a plan in all, 563,000 homes. `tools/floorplan survey` and `furnish`: nothing
  wrong with any of them.
- A tight room that cannot keep all its fixtures gives up the bath first, then the fridge, the basin or stove, and the toilet,
  sink and bed last (`RoomFurnishing.Fitter.Worth`): 95 bathrooms in 100 have a toilet.
- Enemies indoors: a ground-floor corridor that is not a corridor upstairs holds nobody (`MobHabitats.SharedCorridor`).
- Tests: `HousingKindsLayoutTests`. Pictures: `HousingKindsInteriorCapture` (hotel-*, housing-*, walkup-*.png);
  `OfficeInteriorCapture.Render` is the shared routine.

**Not laid out yet:** car parks, malls, round and many-sided buildings, sealed blocks. A walk-up's shared bathroom a floor (its
flats have their own). (Warehouses and workshops: step 6 below.)


**Balconies** (found by the full EditMode run, 27015692): the housing blocks, walk-ups and hotels that `ApartmentFront` draws with
balconies plan them as the flats do (`InteriorPlan`: `FloorProgrammes.IsHomes`); and no layout is taken whose balcony wall has only
stairs and store rooms behind it (`ApartmentLayout.Builder`: tried again, and failing every try the block keeps its old fit-out).

## Step 6: warehouses and workshops (2026-12-05)

Owner, 2026-12-05, of what was left for interiors: "dont worry about police station, hospital, or bank also dont worry about any
stores. we can implement all of that later", and of power: "dont worry about powering buildings yet either". So of the building types
with one open room a floor, the two ordinary ones left:

- **Laid out by the same strips-and-slots builder** (`FloorProgramme.Warehouse`, `Workshop`; `ApartmentLayout.Sheds.cs`,
  `LayShedRun`): the band either side of the aisle is the HALL, left open to the aisle as one room (`RoomType.WarehouseHall`,
  `WorkshopFloor`), as an office tower's open floor is. Walled off its end: a washroom on every storey, and on the ground floor an
  office and a locker room (a warehouse, `RoomType.LockerRoom`) or a tool store (a workshop: a `Storage`). The floors above are the
  hall and the washroom alone. A stretch under 6 m is a store room. No lift (`BuildingTypes.HasLift`), a plain entrance.
- **Furniture** (`RoomFurnishing`): a warehouse's hall has rows of pallet racks down it with a way between the rows (at most 16:
  each can be carried off), pallets, crates and drums set down along its walls; a workshop's floor has lathes out on the floor (at
  most 8) and benches along its walls, shelves, drums, lockers; a locker room lockers and a basin; inside the street door is the
  dock: a desk to sign at, pallets not yet put away. New pieces, boxes like the rest of the kit (`FurnitureKit`): `PalletRack`,
  `Pallet`, `Lathe`; an `OilDrum` can be carried off now too. What a room is for goes in first (`Fitter.Rows`): what stands in a
  way is taken out last put in first, and a workshop that lost its machines to a badly placed crate was an empty floor.
- **Lit** by rows of tubes.
- **Measured** (`tools/floorplan -- survey`, the game's city, seed 33294469): 1,226 of 1,247 warehouses and 1,171 of 1,211
  workshops have a plan; nothing wrong with any plan. (`furnish`, run on the seed before: a hall has 11 racks on average, a
  workshop floor 4 lathes and 3 benches, nothing off its floor or in another thing.)

- **The tool**: `tools/floorplan` built again (it had not since the monorail's tunnels: `MonorailTunnels.cs` linked, two more
  stand-ins in `Stubs.cs`), reads the game's own seed (`CitySeed.Default`; it still had the one before), and
  `sheet [seed] [count] [type]` draws one type of building alone.
- Tests: `ShedLayoutTests`. Pictures: `ShedInteriorCapture` (warehouse-*, workshop-*.png).

**Not done:** a small room in a deep band is as deep as the band (a washroom 4 m by 14); the hall is a storey high like every
room (no double-height hall, no gallery, no roller door: the street door is a door); only one kind of machine.

## Step 7: a building with another volume on its roof (2026-12-05)

The largest group of buildings still with one open room a floor was not a type but a shape: 2,005 of the game's city's buildings
that have another volume standing on their roof (a tower on its podium, a set-back top), most with a strip of open roof 4 to 6 m
wide round it. Their one stairwell stood along the corridor, under the volume, so its top flight could not come out on the roof,
which is the way into the volume: such a building was given no plan (`InteriorPlan.Make`).

- **The stairwell along the outer wall** (`ApartmentLayout.Builder`: `_stairFar`, `CanStandAtTheFarSide`, `LayStair`): where a
  volume stands on the roof, the stairwell may lie along the far side of an outer band, in the strip of roof beside the volume. The
  way to it is a piece of corridor across the band from the main corridor, its doorway in the end that faces that way; between the
  corridor and the stair is a store off the corridor (a nook of it where shallow). Elsewhere a stair stays at the corridor's side.
- **A throw that puts the stairwell under the volume is passed over** while another throw may not (`ApartmentLayout.Plan`), and
  taken only if none of the twelve does better.
- **Measured** (`tools/floorplan -- survey`): 30,619 of 33,765 buildings have a plan (was 29,610); of those with a volume on
  their roof and no plan, 996 are left (was 2,005): the strip beside the volume is under 4.2 m (a stair's own width and its
  walls), or is at the ends of the floor only. Nothing wrong with any plan.

**Not done:** those 996; a stair's end wall along the outer wall meets it wherever the stair ends, not on a window column line (a
stair's own walls are the stair's, `BuildingStairs`); the windows along a stairwell there have its wall behind them, as a lift's
shaft against an outer wall has.

**What still has no plan, and why (measured 2026-12-05, 3,146 of 33,765; a diagnostic that named the step that failed):** 996
with a volume on their roof and too narrow a strip beside it; about 820 where no stairwell fits (a stair core for a 6.4 m storey
is 8.3 by 3.8 m with its walls, and with the way to its door it needs 10.4 m of free band: a floor 9 m across and 18 long has
its entrance hall in the way), about 590 where the lift then finds no 3.1 m, about 360 where nothing is left for a flat, about
210 too narrow for a corridor and a band, about 140 whose balconies would have no home behind them. Tried and dropped: the
stairwell across the END of a corridor that runs along an outer wall (only four buildings took it: at 8.3 m it is half a small
floor, and the hall is at the other half). These are small buildings, and one open room a floor with a stair in it suits them:
left so on purpose.
