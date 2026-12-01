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
