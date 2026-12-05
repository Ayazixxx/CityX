# Expressways: corridors, cloverleafs and exits (rebuilt 2026-10-13)

Asked first (2026-10-12): "highways with exits ... study how real life cities utilize highways and how their exits work"; "highways dont
just connect cities they often times flow through them or around them".

Then, of that first version (2026-10-13): "a four way intersection on a bridge/highway section which is very glitched and doesnt work in
real life. it also goes downward and sinks into a street blocking the street below. it seems all the highways are above streets parallel to
them which doesnt happen that often in real life, and if it does then it is higher not typically right above ... the exits and entrances need
to curve and slope into the highway fully, the ones i came across were cut off"; "the highway exits and entrances should come from and go
lead to a street"; "research the highways on the saints row and gta maps"; "research how highways are efficiently placed throughout cities in
real life too"; "research highway exits and entrances too. they are sometimes elevated sometimes not sometimes curved sometimes straight".

And of the rebuild (2026-10-13, with screenshots): "the highway entrances/exits are not connecting to the highways properly. there is an
edge where it is clearly cut off instead of transitioning into the major freeway"; "it seems like the highway entrances/exits only connect
to other highways. you should mostly be entering the highway from a street and exiting onto one as well".

The first version laid a deck over the boulevard each district centre grew along, so every expressway hung right over a street of its own,
two met on one flat plate (the "four way intersection"), an end came down onto the road under it, and the ramps were two straight pieces.
Everything below replaced it.

## What the research found

**Where cities put them.** Urban freeways are laid in their own right-of-way, not on top of the street grid: along rivers, rail lines and
waterfronts, through cheaper fringe land and round the edge of downtown, crossing the streets at whatever angle that gives (Horwood, *The
Nature of Urban Freeway Systems*, HRB Bulletin 230, 1959). A city's system is radials plus an inner loop and an outer ring a few kilometres
apart. Elevated where the ground or the land below demands it, depressed or at grade where it can be (TxDOT Roadway Design Manual 8-4, urban
design elements). A viaduct right over a street does exist (Shanghai's Yan'an and North-South elevated roads over their boulevards, Tokyo's
Shuto over canals and avenues) but it is the exception, and stands high when it does.

**Games.** GTA V's Los Santos: a handful of freeways (Del Perro, Olympic, La Puerta, Elysian Fields, Los Santos/Palomino) cut through the city
in their own corridors, elevated downtown and on embankments outside, meeting each other only at big system interchanges, with exits every
kilometre or so (the GTA wiki's highway map). Saints Row: The Third's Steelport: one highway looping the islands along their shores plus a
cross link. Both compress a real system into a game map and keep its rules: no flat crossings, ramps that peel off and curve down to a street.

**Interchanges and exits.** "All connections to freeways are by traffic interchanges" (Caltrans Highway Design Manual 501.2): two freeways
never meet on the flat. Urban interchanges are about a mile apart, two miles from a freeway-to-freeway one (HDM 501.3). Local-street
interchanges come in a few families (HDM 502.2; WSDOT Design Manual 1360; TxDOT 15-7 ramp types; the kurumi.com interchange glossary):
- **Diamond** (WSDOT: "the most generally applicable and serviceable"): one ramp per quadrant, leaving in the direction of travel, running
  alongside as a deceleration lane, then angling to meet the cross street square at a junction. Mostly straight with a curve at the end.
  A **split diamond** (Caltrans L-3) lands its ramps on the next streets along in a tight grid.
- **Loop** ramps (a partial cloverleaf, parclo): a left turn made by turning right three quarters of a circle; the loop merges alongside the
  cross street. Curved all the way.
- **Slip** ramps onto a street running alongside the freeway (a Texas frontage road). Straight.
- Ramps stand on a viaduct where they are high and come down on fill where they are low; grades at most 8% (HDM 504.2), 5-7% usual.
- Where two freeways cross: a **cloverleaf** (four loops for the left turns, four outer connectors for the right turns) or a **stack** of
  flyovers (Practical Engineering on Texas's tall stacks). Every movement is served; the connectors weave round each other at levels.

**The lore.** Terraplex 9 was emptied by the rapture (`docs/GAME_DESIGN.md`): the decks are empty, the routes run out of the district into
the rest of the endless city and are closed there by barriers.

## What was built

### The plan (`World/Plan`, pure and deterministic; harness `tools/cityplan`)
The expressways are their own layer over the finished street network (`ExpresswayPlanner`, `.Ramps`, `.Furniture`; data in
`Expressways.cs`). The growth spines are now `RoadClass.Boulevard`, plain wide streets with no deck. Trig comes only from `DMath` (plain
arithmetic, the same on every machine) and every curve is a `DubinsPath` (`Dubins.cs`), so server and clients lay the same roads.

1. **Corridors.** A ring round the centre at `PlanConfig.RingRadius` (1100 m x scale^2, swelling with two hashed harmonics) and
   `PlanConfig.ThroughRoutes` (2) routes right across the region at spread-out angles, offset off the centre. Each control point picks one of
   9 positions sideways (Viterbi, `Choose`): a cost for water, steep ground, the very centre and population (`PlaceCost`), for jumping
   sideways, and three times the share of the stretch that would run ALONG a street (`AlongStreetShare`). A centripetal Catmull-Rom spline,
   resampled every 6 m, clipped to the region; the ends get barriers. Result: under 2% of main line runs along a street.
2. **Height.** Every sample needs: an embankment (0.9 m) in open country, a viaduct in the city (population >= 0.22), `StreetClearance`
   9.5 m under the slab over a street it crosses, `ParallelClearance` 12.5 m over one it runs along, a bridge over water, `LevelGap` 9 m over
   an earlier route; then `SmoothProfile` (a cone envelope at 4% and rounding), so it climbs gently and never dips into a street.
3. **Cloverleafs** where two routes cross (`SystemInterchanges`): the later passes over the earlier. The four loops first (radius 58-88 m,
   sized to the corner's angle: `TangentReach`), then the four outer connectors swinging round the loops through a point just beyond each
   (`RoundTheLoop`; a single curve on the same tangents would take a square kilometre). A connector that cannot be laid without a clash is left
   out. Each connector: a taper beside its main line, the curve, a taper beside the other; level with each line to its gore nose, sloping
   between. The land inside is the interchange's (`Infields`, a hull): no lots.
4. **Exits** (`Exits`, `BuildExit`): where a street passes under a route at 50 degrees or more in built-up country; best streets first; no two
   within `ExitSpacing` (450 m x road scale: a downtown freeway's ramps every few blocks) on a route, none within `SystemSpacing` (400) of a
   cloverleaf, and their ramps' tapers clear of the cloverleaf's loops (0.35 of that). So most ramps a player meets come from and lead to a
   street: in the game's city street ramps outnumber the connectors about two to one. For each direction an off-ramp and an on-ramp, in a
   hashed order of shapes, each falling back to the next:
   - **diamond**: the off-ramp leaves before the street, curves down and meets the street square at its kerb (`Landing` 14 m straight across
     the pavement); the on-ramp the mirror image after it. Split: if the exit's own street has no room, the next street along (within
     `SplitReach` 450 m).
   - **loop**: the off-ramp leaves after the street and turns right about 250 degrees round the corner beyond it to run back along the street
     toward the expressway, merging at 20 degrees; the on-ramp peels off the lanes heading away and loops up into the main line before the street.
   - **slip**: onto a street running alongside the expressway at 20 degrees, where there is one.
   Every ramp: a 45 m TAPER that grows out of the main line's edge from a tip -- next to nothing wide where it meets the main line, widening
   (eased) to a whole lane where it curves away, its inner edge on the main line's edge throughout (`TaperSamples`; the first version stood
   a full-width square end against the main line) -- then the gore paved until 3 m wide, the main line's parapet opened where the lane is
   wide enough to drive; a Dubins curve; the landing. Level with the main line to the nose, then a smooth slope (no grade at either end, at
   most `RampGrade` 8%, Caltrans's limit).
   Where that even slope would pass low over another street, or through a deck laid before it at about its height, the ramp stays up over
   it and drops after it (`LiftOverRoads`: cones at 90% of the ramp grade round the clearance needed, rounded; a flyover where connectors
   cross). `Clear` then turns down anything that leaves the region, runs low over a road, comes down in a river, passes within
   `RampClearance` 5.3 m of another deck (US 16.5 ft is 5.0 m), or is too steep over any 12 m. Kerb cuts where ramps land.
5. **Land.** A lot beside a deck is cut back to `LotMargin` (5 m) from its edge rather than lost (`ExpresswayNetwork.CutBack`: a cut along each
   segment that reaches in, the lot keeping its own side; the cut edge is not a street front; a lot left with no street front is dropped); a lot
   reaching into an interchange's land is cut along that land's nearest side. So the city lines the motorway, as it does along Shanghai's and
   Tokyo's elevated roads, and only the land inside the interchanges stays open.
6. **Furniture** (`.Furniture`): piers every 36 m (24 on ramps), shifted up to 12 m to stand clear of roads and lower decks, twin columns under
   a wide deck; a gantry sign before every diverge; barriers where a route leaves the region.

### The mesh (`View/Streets/CitySurfaceBuilder.Expressways.cs`)
Every deck kind is drawn by the same code: per segment two planar triangles (`PlaneThrough`, so a curve's pieces share their edges), the
slab's underside and sides (straight down to the ground where it is low: an embankment), parapets (`DeckParapet` 1.1 m, off where a ramp
abuts), a median barrier on main lines, lane paint (dashes by distance along; a ramp's outer edge line follows its taper in to the tip, its
inner line only where it has left the main line), piers built by the chunk holding their centre (none under a taper's narrow tip), gantry
signs and barriers. Under a deck lying low the ground and the pavement are cut away ("A ramp's foot", below); the plan's kerb cuts keep
lamps and street furniture off a ramp's landing.

**The lines where roads cross and meet** (2026-12-03). A deck's paint lies on the deck and a street's on the street, never on both
(docs/SUBVERSION_CITY.md, "only on the road it marks"). At a ramp's foot the ramp's own lines run on its surface down to the kerb line,
and the street's lanes run past in front of it: in the game's city a ramp that comes in at 20 degrees (a loop) reaches in its plan as far
as 4.5 m over the road from the kerb, and the street's nearest lane line is 5.3 m from it (an arterial's). The parking stalls are the only
marks nearer the kerb; none is marked where a ramp lies over the kerb, at its foot or too low to park under (`CitySurfaceBuilder.StallMarked`).

**A ramp's foot** (2026-12-03, `CitySurfaceBuilder.RampFeet.cs`). The owner found a block's slabs and earth lying over a ramp's roadway
where it comes down to its street, and the parapets of a ramp that comes in at a slant standing out in the carriageway (ramp 65 of the
game's city, the loop `RoadLinesCapture` shoots). The causes were all in the drawing:
- Under a deck lying low only the paving was cut (since 2026-12-01), never the ground; inside a block the ground is laid in its paving's
  looks, and the yards with their bays, fences and things, and the drives out of the car parks, were laid over the deck too.
- And the ground did stand over the ramps there. `ExpresswayFooting.Settle` lifts a ramp onto the graded ground everywhere but its first
  `FootRunMetres` (26 m), which keep the heights they were laid out on, the foot set on its street: ramp 65 lay half a metre under the
  ground 24 m up, then kicked up 0.77 m within 6 m where the lifting starts.
- The paving was cut by the plan's kerb cut, a landing a little wider and longer than the ramp, so earth showed in a slot beside it.
- A slanted ramp reaches over the road's edge, up to 4.5 m from the kerb. Its surface was laid there on its own heights, centimetres over
  or under the road's, its parapets began there, and each parapet's first end was open.

Drawn now:
- `RampDecksHere` finds the segments in a chunk lying low (`LyingLow`: a corner of the running surface within `LowDeckOverPaving`, 0.6 m,
  of the paving's height, or under it). The ground, the paving and its kerb, the yards' ground and the drives are cut away under each,
  exactly along its edges, and the yards' lines, fences and things and the street's lamps and furniture are kept off it (things 1 m, lines
  and fences 0.1 m: `StandClear`, `LineClear`; lamps and furniture also off the plan's kerb cut and the pavement past a slanted ramp's end:
  `StandClearOf`).
- A ramp's first 26 m are lifted onto the graded ground where that stands over them, as the footing lifts the rest (a road's lift over the
  ground at the foot, the ramp's 5 cm more by 26 m up), the foot's sideways tilt kept. (Drawn only, in `RampFoot`, until 2026-12-04; now
  `ExpresswayFooting.Settle` does it in the plan: see "The feet on a new world".)
- A segment with a corner within `MouthEase` (4 m) of the kerb line is laid by `BuildRampMouth`: in cells (`MouthCell` 2.4 m, four
  across) beyond the kerb line only, its surface eased onto the road's edge as drawn there (`RoadGrading.Fade` of the distance out), so it
  leaves the road at the very edge whatever the two heights. Its sides, parapets and lines begin where it leaves the carriageway, each
  parapet closed by an end (`ParapetEnd`). A cell's corner on the kerb line between two of its own is dropped (`Straightened`): a square
  ramp's end lies along the kerb line a hair across it, and a fan stood a triangle of no width upright along the road's edge (ramp 77 of
  the game's city).
- A mouth comes down to the road's edge however high its deck stands: where a street falls away under a slanted ramp's mouth the surface
  is eased down below the paving beside it, so the paving, the kerb and the drives are cut from every cell of a mouth that lies low
  (`LowMouthCells`; the ground under it stays, lower still), and things are kept off the whole mouth.
- Across the mouth (`RampFoot.Mouth`) no kerb is drawn, and the road's skirt rises only to the road, faces it, and runs straight from one
  end of the road's edge to the other (over a crest it stood up through the ramp: classic ramp 35).
- An edge lying low gets a face up to what is laid beside it, seen from both sides (`RetainingFace`): the paving, a drive's slope or the
  bare ground, piece by piece along the edge (`LaidAt`), from the parapet's top where there is one (a ramp in a cutting deeper than its
  parapet showed the sky under the bank) and from the edge where there is none (a distant chunk draws none). Block 13's paved inside
  reaches past the kerb line by ramp 47's foot, and ramp 48 ends across bare ground with a drive on it, where a face to the paving's
  height stood over nothing. A slanted ramp's end, out across the pavement, gets the same.

All of it comes from the plan alone, so chunks agree at their borders (the feet near a chunk are looked up in its neighbours' lists too).
A chunk by a foot takes about 0.1 ms longer to build (0.80 to 0.90 ms in .NET, the fastest rounds over the 781 chunks round the game's
feet), the others no longer (the 625 round the spawn, 3.9 ms either way). The plan is unchanged (Not done, below).

The game's city, its 97 ramps that meet a street, each over its first 40 m (`RampFootSurvey`), before and after: something laid on the
roadway at 50 ramps (2413 square metres) and at none; a parapet in the street at all 30 slanted ones (457 m) and at none; a ray from above
through the ground or onto a face's back at 93 (428 of 682,566 rays) and at none; a parapet open at its end at all 97 and at none;
something in the way up from the street at 48 (a step at 4) and at none; two grounds lying together, flickering, at 76 and at none;
things standing on the roadway in its first 60 m, 22 at 15 ramps, and none. Distant chunks alike, but 5 ramps keep the holes along their
edges they had before, ray for ray, and 3 a single ray at a corner. The classic city (34 ramps): laid on the
roadway 18 and 1 (ramp 33: a pier's cap through its deck), parapets in the street 7 and none, open ends 34 and none; ramps 36 and 40
now show a step on the way up, their plan's own climb there (53 % and 37 %, the classic hills), hidden before under the ground. Seed
45678679 (80 ramps): laid on the roadway 40 and 1 (ramp 77, Not done), parapets in the street 17 and none, open ends 80 and none, holes
77 and 3 (the same rays as before), steps 1 and 3 (ramp 56's own plan, and the mouths of ramps 84 and 88, Not done). Of the street's 189
lamps and 663 pieces of furniture within 40 m of the game's feet, 4 lamps, 6 parking meters, 3 trees and a mailbox are no longer drawn:
12 stood within a metre of a ramp's mouth, 2 on the pavement just past its end.

**The feet on a new world** (2026-12-04). Every new world seed tried for the monorail failed `RampFootTests` and most failed
`GroundFlickerTests`: the game's seed passed them by what it happened not to hold. On seed 33294469 six ramps and 38 points of ground were
at fault, of five causes, each mended where it arose:
- **A ramp that runs in beside a steep street** (ramp 44, a loop at 20 degrees to an avenue falling 27 in 100). `SettleFoot` set only the
  foot's end on the road; the ramp stayed level for the 25 m it runs beside the street, which fell four metres away under it, and the mouth
  eased that down onto the road's edge within 4 m, a cliff across the lane. Now every sample with an edge within
  `ExpresswayFooting.BesideTheStreet` (4 m, the mouth's own ease) of the kerb line lies in the road's surface carried out level across
  from the kerb (`RoadOpposite`), the deck tilting to it; from the last of them (`LastBesideStreet`) the tilt runs out over 26 m and the
  change of height over its longer run, as from a square ramp's end before. A square ramp has only its end there, and is set as it was.
  The lift onto the ground of a ramp's first 26 m is done there too (the view's copy is gone: `RampFoot` draws the plan's heights), and a
  ramp's pier carries its deck where the footing leaves it (`Underside`), or is taken out where the deck has come down to the ground.
- **No ramp to a street too steep for it.** `ExpresswayPlanner.Ramp` passes over a foot where its street climbs more than
  `FootMostStreetGrade` (12 in 100, over 12 m either way, on the land as it was) and tries the next place along the street, the next shape
  or the next street. Ramps 53 and 54 met a street at 61 in 100, their decks twisted that far sideways; the old seed had one at 59. (The
  streets themselves are that steep: 65 of the game's 5625 climb more than 40 in 100 somewhere. Not touched here.)
- **A ramp along a hillside** (ramp 54). The ground is cut away under a deck lying low at any corner, but a deck was an embankment or a
  viaduct by its middle alone: on the ground at its upper edge and six metres over it at its lower, it stood over a hole with nothing down
  its lower side. `IsViaduct` now needs no corner lying low, so such a deck is solid down both edges; and an embankment's end is closed
  across where the deck goes on as a viaduct (`EmbankmentEnds`), where one looked in between its sides and out through the roadway's back.
- **A parapet's pieces at a bend.** Each piece's inner face was set in square to itself, leaving a wedge open at every bend of every deck
  (the 31 slits noted below, and two rays through one on the new seed). The inner face now stands in from the edge across each sample
  (`ParapetInset`), so the pieces either side of a sample come to one point. `RampFootSurvey` no longer lets a ray through a joint.
- **A distant chunk's paving on a steep hill** (ramps 80 to 83). Its cells are 8 m across; the terrain's mesh folds along each cell's
  diagonal, the paving and the yards were fanned from whichever corner came first at the ground's own height, and on a twisted cell the two
  crossed. A distant chunk's paving and yards are laid on the terrain's mesh (`PavingHeight`), cut along the same diagonal
  (`AcrossTheDiagonal`); and a terrain cell with a cut in it, once laid as one bent sheet, folds as the whole cells do where it twists.
- **A car park's drive under the road** (35 of the 38 points). The strip that runs on 30 cm under the road's edge lay a centimetre and a
  half under the ground there, and a road's 5 m piece runs straight between its corners: over a crest the strip lay in the road's surface.
  It is laid 6 cm under the road as drawn (`DrawnRoadAt`), the drive meeting the road's edge as drawn, in pieces a metre wide.

Two things were the survey's own: a parapet's end was looked for at the roadway's height a little in from the edge, and on a foot tilted
to a steep street the ray went over it (it is aimed by the parapet's top now); and a ray that lands on the very line where a ramp's end
meets its road's edge meets neither mesh (`DownASeam`: rays 4 mm either side both meet a face). After: all 61 ramps of seed 33294469 with
nothing noted near, nothing asked of them distant, 3 points of ground together (a kerb corner's own piece of road on a junction's plate by
block 229, within the test's allowance). The old seed 88522927 likewise clean. Other seeds tried still show what is listed under Not done.

### Numbers (seed 74102958, the game's varied 10 km)
Seed 70485213 after the 2026-10-15 rework (routes aimed at the outlying centres, loops one exit in eight): 32 km of main line (ring 13.7, a route through the city 11.5, a bypass 7.1), 2 cloverleafs, 24 exits with 66 diamond ramps, 21 loop ramps and 1 slip; the earlier hashed routes gave 5 cloverleafs and 20 exits on this seed. The 2026-10-13 numbers follow.

34 km of main line (ring 14 km, routes 10 and 10 km), 35% of it over a road, 0.8% along one; 5 cloverleafs (all 20 loops and all 20 outer
connectors); 25 exits with 80 ramps to and from streets (38 diamond, 35 loop, 7 slip) against those 40 connectors; steepest ramp 7.8%;
2770 piers. The tests' classic city (seed 61839025), five cloverleafs crowded inside a small ring: 13 exits. The world seed was rerolled to
72604913 for the rebuild and to 74102958 for the tapers and the denser exits.

## Tests and pictures
`CityFeaturesTests` (EditMode, classic seed 61839025): a ring and routes across; no flat crossing and every crossing a cloverleaf; main decks
clear every road (higher over one they run along) and climb gently; every ramp meets a street at its kerb and its main line beside it, level;
ramps curve and slope smoothly, come in at least two shapes, loops turn most of the way round; every ramp and connector grows out of its
main line from a taper tip; no deck runs low over a street or through another; exits spaced and clear of the cloverleafs; in the game's own
city street ramps outnumber connectors 1.6 to 1 or more; no lot under a deck or in an interchange's land, and many cut back beside one; no pier in a
road; the spawn in the open; mesh checks for the deck chunk, a pier and an exit. `ExpresswayGeometryTests`: DMath, Dubins words, splines,
profiles, and `CutBack` on a straight deck and an infield.
`ExpresswayCapture` (PlayMode, Explicit, `-Graphics`) renders `Logs/CityShots/xw-*.png` in the game's own varied city: on the deck, under
it, every ramp shape from the air, the deck, the street and close to its taper tip, a cloverleaf and where its connectors leave and join, the
ring and a closed end. The lines: `PaintLevelTests` (EditMode), and `RoadLinesCapture` (PlayMode, Explicit, `-Graphics`) to
`Logs/RoadLines/`: a street under a deck and the deck over it, a car park's bays under a deck, the foot of a ramp that comes in along its
street and of one square to it, each from over it, the street, up it, down it and both sides (`3-ramp-along-its-street-*`,
`4-ramp-square-to-its-street-*`). A ramp's foot: `RampFootTests` (EditMode, the game's own city: `RampFootSurvey` builds the chunks round
every foot, near and distant, and casts rays over them: nothing on the roadway, no parapet in the street, every parapet closed where it
begins, no hole, no step or thing on the way up, no two grounds together) and
`PlanChunkMeshTests.AtEveryRampsFootEveryFaceOfTheSurfaceIsWoundTheWayItsNormalClaims`. The footing: `RoadGradingTests` (every sample
beside its street in the road's surface, level across again 26 m on, never under the ground, each ramp's pier under its deck; no ramp on a
street too steep). The decks away from their feet: `ExpresswayDeckMeshTests` (the game's city: a parapet's pieces meet at every bend, an
embankment is closed where its deck goes on as a viaduct). `ExpresswayCapture` also shoots the feet on the steepest streets, one beside
its street and one square to it (`xw-foot-*`), a bank's end from under its viaduct (`xw-bank-end`) and a parapet round a bend
(`xw-parapet-bend-*`). Map views: `dotnet run -c Release
--project tools/cityplan -- <seed> 0 <px> out.png <x> <z> <half>` (0 = the game's region), `interchanges <seed>` lists them,
`CITYX_XW_DEBUG=1` prints why connectors were lost.

## Not done / next
- Cars and traffic (there are none: the rapture).
- Stacks and direct connectors where two expressways cross at a tight angle (a 35-degree crossing gets its four loops but few of its outer
  connectors, the others finding no way past the long loops). Collector-distributor lanes.
- The land inside interchanges is the city's plain paving; grass or wasteland would read better.
- Sound: wind on the deck, the hum under it.
- In the plan, a seed reroll: lay no car park's drive out across a deck lying low (`BlockGrounds.TryWayIn`; the view cuts it away). (Done
  2026-12-04: the lift of a ramp's first 26 m, a pier's underside set with its deck, a slanted ramp's mouth on its street all along.)
- Seen on other seeds with the 2026-12-04 mending in, not looked into: a ramp laid across a steep hill follows it at 31 in 100, the lift
  onto the ground being all that shapes it there (ramp 63 of seed 85226322); rays from the street meeting the back of the roadway just
  beyond the kerb line (ramp 90 of 85226322, ramp 36 of 87250893); paving in the way up a ramp (ramp 127 of 96267246), and 19 points of
  ground together on that seed. A new seed is still to be measured before it goes in (`RampFootTests`, `GroundFlickerTests`).
- Seen while measuring the feet, not of them: holes along the edges of a few ramps in distant chunks (9 of seed 33294469's 61); a block's
  paving laid over a dead-end street inside it (classic streets 987 and 1660); a road's skirt standing over a steep or cresting street
  (classic ramp 42); an open ground's dumpster under a ramp 1.4 m over the ground, its lid 16 cm up through the roadway (42 m up ramp 77
  of seed 45678679), which `BlockGrounds`' 3.6 m headroom should have kept out (why it did not is not found); a kerb corner's piece of road
  laid in the very plane of its junction's plate (block 229 of seed 33294469).

## Sources
- Caltrans Highway Design Manual, chapter 500 (traffic interchanges): https://dot.ca.gov/-/media/dot-media/programs/design/documents/chp0500-032020.pdf
- TxDOT Roadway Design Manual 8-4 (urban freeway design elements): https://www.txdot.gov/manuals/des/rdw/chapter-8--freeways--4r-/8-4-urban-design-elements.html
- TxDOT 15-7 ramps and direct connectors, types of ramps: https://www.txdot.gov/manuals/des/rdw/chapter-15-grade-separations-and-interchanges-/15-7-ramps---direct-connectors-/15-7-1-types-of-ramps.html
- WSDOT Design Manual 1360 (interchanges): https://wsdot.wa.gov/publications/manuals/fulltext/M22-01/1360.pdf
- Horwood, The Nature of Urban Freeway Systems (HRB Bulletin 230): https://onlinepubs.trb.org/Onlinepubs/hrbbulletin/230/230-003.pdf
- Practical Engineering, why Texas interchanges are so tall: https://practical.engineering/blog/2024/8/19/why-are-texas-interchanges-texas-so-tall
- Interchange glossary: https://www.kurumi.com/roads/interchanges/gloss.html
- Elevated highways: https://en.wikipedia.org/wiki/Elevated_highway ; https://en.wikipedia.org/wiki/Yan%27an_Elevated_Road ; https://en.wikipedia.org/wiki/Expressways_of_Shanghai
- GTA V: https://gta.fandom.com/wiki/Numbered_Highways_in_GTA_V ; https://gta.fandom.com/wiki/Los_Santos_Freeway_(HD_Universe)

## How highways flow through cities (research, 2026-10-15)

Owner, of the plan maps: "whats up with these highway clusters where they just spin around eachother and go nowhere is this common in real
life? ... this is why i want you to research how humans utilize highways and when they are used ... also research how highways flow
throughout cities."

**What the circles were.** Two things: cloverleafs (a loop for each of the four left turns) where two expressways crossed, and loop exit
ramps (a partial cloverleaf's). Both are real. The cloverleaf is the 1930s-70s American answer to a freeway crossing; its loops put merging
and leaving traffic in the same lane (weaving), so cities stopped building them and rebuild old ones as stacks and turbines (flyovers), or
"cloverstacks" (two loops kept, two replaced by flyovers), or raindrop diamonds. Exits are mostly diamonds: about six in ten of a state's
interchanges (Alabama's inventory, NCHRP), partial cloverleafs one in six, and a city of ten kilometres has two or three freeway-to-freeway
interchanges, two miles apart (Caltrans HDM 501.3). Our first version had nine of them and loops on half the exits: too many of both.

**How a system is shaped.** Radials bring the intercity roads to the city; an inner loop (a distributor) rings the downtown and the
radials end on it or pass through it; an outer belt a few kilometres out carries through traffic round the city and ties the radials
together, each radial passing a suburb or a satellite town with an exit about every mile (the 1944 US interregional plan's belt lines;
Horwood 1959; the TRB's radial/circumferential/distributor studies). Paris: the autoroutes end at the Périphérique's gates; Tokyo's Shuto:
the C1 loop round the centre and radials out to the C2 and the outer ring; Houston: the I-610 loop, Beltway 8 outside it and the radials
through both; Beijing: rings two to six and the radials.

**How a freeway ends.** On another freeway with a trumpet (one loop and three direct ramps), a directional T (all direct, the "New England
Y") or a triangle; or by coming down to grade and becoming an arterial. One that just stops is a cancelled freeway.

**Changed today:** the routes across are aimed at the outlying centres (two on opposite sides share one route; a lone one well outside the
ring gets a bypass along its tangent; nearer in, none), so the crossings with the ring are few; exits beside those centres come first; loops
lead on one exit in eight. **Next:** a radial that ENDS on the ring with a trumpet or a directional T instead of crossing it, and flyovers
(a stack) in place of the loops at the busiest crossing.

Sources: Interchange and Cloverleaf interchange (Wikipedia); kurumi.com's cloverleaf and trumpet pages; TxDOT RDM 15-3 (types of
interchanges); IDOT's I-57/IL-16 raindrop diamond; TRB Circular 430 and NAP 27198 chapter 6 (Alabama's 63 % diamonds); roads.org.uk on
triangle junctions; the FHWA's interregional-highways history; Horwood, HRB Bulletin 230.
