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

## Open, for the owner

1. The districts: keep, cut, rename, add?
2. The Outskirts (two-floor buildings with green between, 2% of the city): make them housing or industrial like the rest, or keep a few
   low edges?
3. The Residential size (28 m, about four floors, on average): raise it so living districts are as big as the rest?
