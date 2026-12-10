# The Sewers: flood tunnels, old sewers and the ways in

Started 2026-11-09. The owner's words, the research and the plan; "Built so far" at the end says what exists.

## What the owner asked for

- 2026-11-09, the entrances: "the manholes in the ground will be an obvious entrance but those will be harder to utilize because it will
  require explosives to destroy or a high strength stat to just lift it up yourself. maybe telekinetic powers can also raise it which we will
  add later. but I also think there should be other entrances you can find" (a gated round stone arch in an old wall), and "there should be
  different types of sewer entrances".
- Flood tunnels "should lead to the sewers zone and be semi part of it"; they "need to be built into an elevated terrain or something like
  that they cant just be on surface level it wouldnt make sense"; remembered as "under bridges or beside train tracks".
- The city: "im planning to eliminate the large gaps between neighborhoods it should be a giant megacity"; "it needs to make sense on a grand
  scale dont focus on the current seed"; "im planning on adding a train and maybe subway system later"; "i want the city to feel very layered
  ... you may have to make changes to the city structure to make this all work".
- The look (refs in `docs/research/sewers_2026_11_09/refs/`): "all of this looks good to me. i think its a mixture of both flood tunnels and
  sewers".
- Answers to seven questions: tunnel size is mine to choose; **one world**, no loading screen; colour mine for now; "mostly pitch black aside
  from lights from encampments, maybe some rare hidden rooms down there with electricity that feel kind of like the hatch from the show lost
  but its like the organization has a hidden operating room in the sewer"; water "ankle deep mostly, up to waist deep in some areas", sludge
  effects undecided; inhabitants later ("lizard people will have encampments in the sewers and sometimes you can seem them on the surface and
  they run away from you and crawl into storm drains", and other enemies and NPCs not made yet); where to start is mine.
- First to build: "make the manhole ladder entrances ... i guess you will have to make ladder climbing so make that look good with hand ik.
  also make the flood tunnel entrances too". And: "variety is good this is an infinitely generating world needs lots of variety study the
  references images for inspiration".

- 2026-12-09, with six of the reference pictures again (the vaulted cistern, the stone sewer with a camp, the vault with light shafts and
  stairs, the caged store, the round gate with pipes, the round tunnel with a channel): "lets work on the sewer, make it look more like
  these images and make a plan for how it should be organized it shouldnt just be a giant round walkway right beneath the street it
  should go deeper at some point and have random rooms and stuff (the rooms we can add later). but start making it so we can later have
  people living down here with their own sewer people societies".

`docs/GAME_DESIGN.md` already had: the Sewers are the first zone below the surface, a tunnel maze with an enemy family and a dungeon; every
way down is found, behind a gate that takes curiosity or knowledge; the street's gutters and manholes are built with the Sewers.

## What the research found

Four sets of notes, each fact with its source and a list of what could not be verified, in `docs/research/sewers_2026_11_09/`:
`real_cities.md`, `game_craft.md`, `ladders_and_entrances.md` (and the Las Vegas notes below, gathered first).

- **Las Vegas has flood tunnels, not sewers**: open concrete channels behind fences that dive underground where they meet roads, through a
  flat headwall with a row of square mouths; no gates; people live in them; a storm fills them about a foot a minute; floods blow manhole
  lids off and people have climbed out through them.
- **Paris lays a gallery under every street, sized by the street**: 1.3 m ovoids under small streets, 3 m collectors with a 1.2 m channel,
  5 to 6 m collectors with a 3.5 m channel under the boulevards, a walkway each side, and the street's name on a plate at every corner
  underground.
- **Hill cities send water down a level through shafts**: Hong Kong's West Drainage Tunnel takes the runoff off the Mid-Levels through 34
  intakes and drop shafts up to 195 m deep; Genoa's drops 42 m into a chamber. Vortex shafts, plunge pools and stepped cascades are how.
- **The big rooms are real**: Tokyo's pillared tank (177 x 78 x 25 m, 59 pillars) and silos (65 m deep, 32 m across), Hong Kong's tanks
  under sports pitches, Istanbul's cistern (336 columns 9 m tall).
- **Chongqing buried its streams** (channels tens of metres wide became sewers a few metres wide) and has over 1,600 air-raid tunnels in
  its hillsides, some reused as walkways joining a road to another 30 m lower; its riverside street levels flood 8 to 9 m deep.
- **Ladders**: rungs 25 to 36 cm apart and at least 18 cm off the wall (OSHA); one run up to 7.3 m, a landing for deeper; climbers keep
  their arms nearly straight and always three points of contact. Games' recurring faults: no clear way on at the top, players walking past
  ladders that do not stand out, being pushed off the bottom by a held stick.
- **Game craft**: a third-person corridor wants at least two body widths, and for our camera about 5 m wide and 4.5 m high; a camera that
  cannot fit should come in close, not go through the wall; dark games keep scenery faintly readable and use light as the landmark;
  flowing water shows the way; build the maze as a graph with loops; a kit of pieces on one footprint; no plain stretch past about 150 m.

## The design

**One network under the real streets, in three sizes, plus a deep level later.** The sewers are a pure function of the city plan (as the
city is of the seed), so every machine builds the same tunnels and nothing is sent.

| Layer | What | Where | State |
|---|---|---|---|
| Street | manholes, kerb drains big enough for a lizard person, grates | every junction; along streets later | manholes built (see below) |
| Galleries | old brick: a channel down the middle, a walkway each side, a barrel vault | under every ordinary street | built; lamps, pipes, railings, ribs 2026-12-09 |
| Collectors | the same, larger | under arterials | built |
| Flood tunnels | plain concrete trunks | under boulevards, and out to the channels | built |
| Chambers | a room where tunnels meet, a shaft and ladder up to the street | under every junction | built |
| Mouths | a headwall and a gate where a tunnel comes out of a bank, an open cut beyond it | where a road meets a dry channel (under its bridge) | built |
| Deep level | cisterns, pillared halls, drop shafts and waterfalls, hidden lit rooms of the Organization, the dungeon, the way down to the Caves | below the galleries, on its own layout | not built |

- **Depth.** The floor is `SewerPlan.Depth` under the ground all along a road, so a tunnel climbs and falls with its street. The subway,
  when it comes, goes below the channels' floors; the deep level below that.
- **Sizes** are for the camera (5 m behind a 2.6 m body): the smallest gallery is 5.6 m wide and 5.2 m to its crown.
- **Darkness.** Owner, 2026-11-09: "the sewers need to be darker more pitch black like night time in minecraft with barely any visibility
  and the flashlight/ other light sources need to light up the darkness". Below ground the sky gives nothing, and neither do the city's
  own lamps over the street or in the rooms above. What lights a tunnel is what is carried or lit down there: a flashlight, a fire, a
  spell, a muzzle flash, and later the camps' lamps.
- **Variety** comes from families picked by the seed: the tunnel's section (brick barrel vault, stone arch, round concrete pipe, concrete
  box), the gate at a mouth (none, bars with a door ajar, bars with a gap), the ladder (step irons, a railed ladder), the manhole (lid on,
  lid lying beside the hole).
- **Manholes for now.** A share of them (`SewerPlan.OpenShare`) have their lid off, chosen by the seed, and those are the ways in. The rest
  are shut. Opening a shut one (explosives, Strength, later telekinesis) is shared world state and is the next step.

## How the sewers are organised (the plan, 2026-12-09)

The owner asked for a plan (above). **Everything in this section is mine, for the owner to change**, except where their words are quoted.

What was wrong: one level, every tunnel the same bare walkway under a street, nothing to find and nowhere to live.

**Three depths, each for something else.**

| Depth | What it is | What it is for | State |
|---|---|---|---|
| The drains, 8.6 m down | the tunnels under the streets, a room under every junction | the way in and the way about: they follow the streets, so the street over your head says where you are | built; fitted out 2026-12-09 |
| The old works, about 25 m down | big old collectors on a layout of their own, which pays no heed to the streets, joining **halls**: cisterns, pillared tanks, pump halls | where people live: a hall is a village's ground | built 2026-12-09 (halls, old tunnels, the ladder way down; below) |
| Below | the dungeon, the Organization's hidden lit rooms, the way down to the Caves | the end of the zone | later |

**The ways down** are in a share of the drains' junction rooms, each a thing to find: a drop shaft with a ladder (water falling down it),
a stairwell of doubled-back flights, a floor fallen in (one way: you jump). The owner: "it should go deeper at some point".

**Quarters** (`SewerPlan.QuarterAt`, 240 m squares today). Everything that is true of a neighbourhood of the sewers hangs on its quarter:

- whether its lamps have **power** (built: `PoweredAt`, 45% of them). Light is the landmark down there: a lit quarter is one somebody keeps;
- whether it is **flooded** waist deep (built 2026-11-13: one in five, on a grid of its own for now);
- its **hall** in the old works (next): one a quarter, some whole, some flooded, some fallen in;
- its **holder** (later): nobody, or a people. The owner's so far: lizard people with encampments (2026-11-09), the Plastivores
  (2026-12-08), the Organization's hidden rooms. Where two holders' quarters meet, the tunnel between has a gate or a barricade.

**Halls** are what makes a society possible: dry platforms over the water big enough for a camp or a market, pillars, their own lamps,
and doors in their walls.

**Rooms** (the owner: "the rooms we can add later") hang off **doors**: places marked in a tunnel's or a hall's wall where a room can
be built behind (a caged store, a pump room, sleeping cells, a lit operating room). The plan marks the doors first, as niches; the
rooms come after, kind by kind.

**What a people will need from the plan** (so it is laid now, used later): a quarter to hold, a hall to live in, doors for its rooms,
dry ground for its camp, gates on its borders, and its lamps (a people keeps its own quarter lit).

**The order to build it in:** 1. what is in a tunnel (done, below); 2. the old works: halls, the tunnels between them, the ways down (done, below: the ladder; the stairwell and the fallen floor not yet);
3. doors, and the first kinds of room; 4. holders, gates and barricades; 5. the people themselves.

**One thing changed that the owner should know of.** On 2026-11-09 they said "mostly pitch black aside from lights from encampments".
The pictures sent again on 2026-12-09 are all lit by lamps, so now the quarters with power have burning lamps on their walls (sparse:
one every 17 m or so, a fifth of them dead, some flickering) and the rest are as black as before. If that is too much light, the
share of quarters with power is one number (`SewerPlan.PoweredShare`).

## The city above (not built; the order matters)

Removing the gaps between neighbourhoods, narrowing the dry channels (today a few hundred metres wide at the game's scale, with gentle
banks) into sunk concrete channels with straight walls, and keeping a strip for the railway beside them each reshape the plan, and each is
a new world seed. Corridors first (channels and rail), then fill the rest with city. The sewers follow whatever the streets become. The
owner has not yet said whether sunk channels as the city's main lines feel right.

## Built so far

### The network, the ways in, the ladder and the dark (2026-11-09)

**The plan** (`World/Sewers/SewerPlan.cs`, pure, one per city plan, cached):

- **A tunnel under every road** but a bridge and a step street (`SewerTube`): Gallery under a street, Collector under an arterial, Trunk
  under a boulevard (`SewerSection.HalfWidthOf`: 3.0, 3.6, 4.6 m each side). Its rings are about 6 m apart, each `Depth` (8.6 m) under the
  ground there, so it climbs and falls with its street.
- **Its section** (`World/Sewers/SewerSection.cs`) is one of four styles, shared by a neighbourhood of about 320 m with one tunnel in five
  its own: a brick barrel vault, a stone arch on taller walls, a round concrete pipe, a concrete box (boulevards: box or pipe). All have
  the channel and two walkways; the smallest floor is 4.7 m wide and the lowest crown 4.9 m.
- **Its colour** (`SewerPlan.ToneAt`) is its neighbourhood's too, of four: the brick is old brick, grey, blue, grey-yellow or
  green-black (four slices added to the facade textures, `FacadeTextures`: the houses' brick drawn in other colours, the joints dark with
  damp), and the stone is tinted cool grey, green-grey, blue-grey or dark. Owner, 2026-11-09, of the first pictures, whose vaults were the
  houses' red brick: "the red brick texture in the sewers really doesnt look right make them grey or something".
- **A room under every junction** (`SewerRoom`): the junction's own outline at the tunnels' widths (`PlanGeometry.Build` with a width per
  road and a least trim of 1.5 m, so even a straight-through junction is a room), its floor and ceiling following the ground, 7.4 m high.
  Each tunnel comes in through its own mouth in a wall.
- **A shaft** over the room's middle where there is 1.7 m clear round it and the street is level within 0.3 m (`SewerShaft`): an
  eight-sided neck 1.24 m across through the road's slab and a free-standing ladder from the floor to the street, facing down one of the
  tunnels. Three lids in ten are off (`OpenShare`); the rest are shut for now.
- **A mouth** (`SewerOutfall`) from each bank room of a road's bridge over a dry channel, where the bank falls far enough: the tunnel runs
  level from the room, the headwall stands where the bank has come down to 0.6 m over the crown, and an open cut between two wing walls
  goes on to where the bank meets the floor. A third are open, the rest barred: a door ajar in a yellow frame, or bars rusted through.
- `DarknessAt` says how far out of the sky's light a place is.

**The mesh** (`View/Streets/CitySurfaceBuilder.Sewers.cs`, `.SewerRooms.cs`, `.SewerMouths.cs`): written into the chunk's own mesh, so it
collides as the street does, near chunks only (a far chunk is still cut for a mouth, so the bank keeps its shape). Every face looks into
the tunnel: physics does not strike a face from behind and the shader does not draw one. An open manhole is a hole cut in its junction's
asphalt (`BuildPlate`), with a yellow ring painted round it and its lid lying beside it; a shut one is a lid in the road.

**The ladder** (anyone can climb one; no stamina):

- `Character/Movement/LadderGait.cs` (pure): which rung each hand and foot is on, from how high the body is and nothing else. Each limb
  takes every other rung, the diagonal pairs step together and one pair at a time, the hand a moment before its foot. Rungs are a real
  30 cm apart, not 1.3 times it: this body is 2.6 m tall on the legs of a 1.8 m one.
- `PlayerLocomotion.Ladder.cs`: two-bone IK after the Animator, each hand closed round its rung and turned to it, each foot on the ball
  on its rung, the hips swaying over the foot that carries the weight.
- `PlayerLadder.cs`: on at the foot by walking into it or with E; from the top with E, which turns the body round and backs it down (the
  pull-up's own path run backwards); W and S climb at 1.5 and 1.8 m/s and the body finishes its step when they are let go; Shift with S
  slides at 6.5 m/s; Space hops off backwards, Control drops; at an open top the body pulls up out onto the street (`PlayerClimbing.MantleOnto`:
  the same pull-up a wall's top gets); under a shut lid it stops.
- `Character/Interaction/LadderPrompt.cs`: the prompt, "[E] Climb" or "[E] Climb down" at an open manhole.
- Other players: `PlayerLadder` is an `IReplicatedAbility` ("ladder"). It says which ladder the body is on, again every second, and the
  copy poses its own limbs from its own height.

**The dark** (`View/Lighting/SewerAir.cs`, `DayNightCycle.Underground`, `Shaders/CityXToonLighting.hlsl`):

- **The tunnels' own surfaces** are marked under the ground in their vertex colour (`SurfaceLook.PackUnderground`: the indoor bit with
  the filthy half of the wear). The facade shader gives such a surface nothing of the sun, the moon or the sky, and none of the city's
  lamps (lights marked inside or outside, `CityLightLayers`): a street lamp casts no shadows, so it lit the tunnel under its road.
- **Bodies and props** have no such mark, so they go by the eye: as the camera goes down a neck or in at a mouth
  (`CurrentSewers.DarknessAt`, faded over about half a second by `SewerAir`), `_CityXUnderground` takes the sun, the moon, the sky and
  the city's lamps off them, and the sky's reflections, the haze and the sunbeams out of the air.
- **No daylight at the end of a tunnel** (owner, 2026-11-12: "you can see the light at the end of the tunnels when in the sewers, from the cutoff of the render distance ... make it pitch back dark in there"): past the draw distance, or into streets not built yet, a tunnel ends in what is behind everything. Underground the sky dome is black (`CityXProceduralSky` reads `_CityXUnderground`), and so are the fog colour and the camera's clear colour (`DayNightCycle`), fading with the rest of the dark. `SewerCapture` shoots a tunnel with the draw distance cut short (`sewer-6-dark-past-the-draw-distance.png`) and fails if any pixel is brighter than 40 of 255 (before: the sky, 206).
- **Barely any visibility, not none** (`CityXDarkTrace`, `DayNightCycle.DarkTrace` and `DarkTraceReach`): a faint cold light as if from
  the eye itself, strongest on what faces it, gone 14 m off. A wall an arm's length away is a shape, the tunnel beyond is black. Measured
  on `sewer-6-dark-without.png`: brightest pixel 20 of 255, mean 4 (before: 42 and 21).
- **What does light it**: a light nobody marked (a fire, a spell, a muzzle flash) lights everything as it always did, and a carried
  light (the flashlight's beam and the glow round it, `CityLightLayers.Beam`, docs/FLASHLIGHT.md) is as bright on the far end of a tunnel
  as on the wall beside the hand.
- **A light's mark only reaches the shaders if its rendering layer has a name** (Project Settings, Tags and Layers: `Interior Lights`,
  `Exterior Lights`, `Carried Beams`). URP strips a mark on a layer the project does not name and says nothing: until 2026-11-09 no
  mark did anything, and a lit room shone through its walls. `LightMarksPlayTests` renders a wall under each mark to prove it.
- Under the ground the camera comes in as close as 0.3 m to stay inside the walls, and the body is not drawn within 0.95 m of it.

Known limits: a body goes by the camera's darkness, not its own, so one in a tunnel seen from the street is sunlit and one outside seen
from deep within is dark; the dark has a hard edge at a mouth; no daylight falls down an open manhole or in at a mouth (a shaft of
daylight there is offered to the owner, not built); with cel shading off a body is still sunlit underground.

### The water (2026-11-13)

Owner, 2026-11-09: water "ankle deep mostly, up to waist deep in some areas"; 2026-11-13: "add water to the sewers right now there isnt
any".

- **Where and how deep** (`World/Sewers/SewerPlan.Water.cs`, pure, poured with the plan): a room's water stands `AnkleDeep` (0.14 m) over
  its floor, or `WaistDeep` (0.95 m) in a flooded neighbourhood (`FloodedShare`: one 240 m square in five, by the seed). A tunnel's
  water runs from the depth in the room at one end to the depth in the room at the other (`WaterStart`, `WaterEnd`), so it deepens along
  the tunnels into a flooded quarter and never steps where a tunnel meets a room; a tunnel walled at an end takes its own square's depth
  there. The channel holds the walkways' depth plus its own (0.4 to 0.6 m more). A mouth's tunnel drains: by the headwall its water is
  under the walkways, in the channel alone (`DrainedAtMouth`). The surface follows the floor, as water running down a sloping street's
  tunnel does. Measured on the classic city: 379 of 2,227 rooms (17%) waist deep.
- **In the game** (`SewerWaterSource`, an `IWaterSource` in `CurrentWater` beside the boxes of `/water`): every body wades in it as in any
  water (docs/WATER.md): ankle deep barely slows, waist deep slows to about two thirds and weakens a jump, splashes (`WaterSplashes`) and
  soaks. Nothing floats: the deepest channel in a flooded tunnel is 1.55 m, under the 1.66 m a 2.6 m body floats at. The current
  (`SewerPlan.CurrentSpeed`, 0.9 m/s downhill, out of a mouth; a room's water is still) carries a wader by the depth
  (`Wading.FlowCarry`): hardly at all on an ankle-deep walkway, about half a metre a second waist deep, the most in a flooded
  channel, where walking against it still keeps half a wading walk; the ripples run with it. Owner, 2026-11-13: "no poison water yet and
  yes if theres a current make it so you can feel it but not to a point where its just annoying".
- **Drawn** (`View/Water/SewerWaterMesh`, `SewerWaterSurface` on the city scene's "Water" object): one sheet over every tunnel and room
  within 90 m of the camera, built again when the camera has moved 20 m. A tunnel's sheet reaches 8 cm into its walls (they hide the
  rest) and, where it is under the walkways, lies under them, so only the channel shows. Each vertex carries its water's run (TEXCOORD1).
- **The look** (`CityXWater.shader` with `_Buried`, `SewerWater.mat` set by `CityMassingSceneBuilder.EnsureSewerWaterMaterial`): murky
  grey-green, the floor gone under half a metre of it, a dull scum where something breaks the surface, no veins of sunlight. Under the
  ground nothing of the sun, the sky or the city's lamps reaches it; the water now takes the lamps near it (a torch's beam keeping its
  strength down the tunnel as on the walls), each with a hard glint off the ripples, and the dark's trace round the eye.

**Tests**: `SewerPlanTests`, `SewerMeshTests`, `LadderGaitTests`, `SewerWaterTests` (EditMode); `SewerPlayTests` (a body falls down an open
manhole and walks 25 m of tunnel; the street holds over a shut one; the player's body climbs the real ladder and out), `LadderPlayTests`,
`LightMarksPlayTests` (under the ground a carried light lights the wall and the city's lamps do not; needs `-Graphics`),
`SewerWaterPlayTests` (the player's body ankle deep in one room and waist deep in a flooded one, dry on the street over them) (PlayMode).
Pictures: `SewerCapture` (`sewer-*.png`; `sewer-6-dark-*` the dark alone and with a lamp, `sewer-7-flashlight-*` the torch off and on,
`sewer-8-water-*` ankle and waist deep, by a lamp and by a flashlight as played), `LadderCapture` (`ladder-*.png`).

**Not built yet**: anything the dirty water does (owner, 2026-11-13: "no poison water yet"); drips, falls from pipes
and the floating rubbish the research suggests; camps and their lamps; the deep level; opening a shut manhole; kerb drains; manholes along a street between junctions; mouths in hillsides and
retaining walls; step streets' cascades; street names underground; sound.

### What is in a tunnel (2026-12-09)

Owner, with the reference pictures: "make it look more like these images". Until now a tunnel was its bare walls. What the pictures
share and the tunnels lacked is what hangs in them, and light.

**Where** (`World/Sewers/SewerPlan.Fittings.cs`, pure, hung with the plan; `SewerTube.Fittings`, `SewerRoom.Lamp`):

- **Ribs.** A brick vault and a stone arch stand on a rib every 12 m, a concrete box has a frame every 18 m, a round pipe a collar at
  every joint.
- **Lamps on a cable** down one wall, about 17 m apart, 3 m up, the cable drooping from hook to hook. In a quarter with power
  (`PoweredAt`) about four in five burn; in one without, half the tunnels still have their dead lamps on the wall. A room under a
  junction has a bulkhead on its ceiling (three in four).
- **Pipes** along the other wall (none in a fifth of the tunnels, up to three): a main at about two thirds of the tunnel's height, a
  smaller one over it, a thin one hung under the crown; each in one of four paints (rust, old green, grey iron, a faded red main), with a
  collar and a bracket at every ring, turning up into the vault at the tunnel's ends. Nothing hangs lower than a 2.6 m head.
- **Railings** in under half the tunnels, along the lamps' walkway over the channel, in 13 m runs with a gap between (to step down into
  the channel) and stopping short of the tunnel's ends.

**Built** (`View/Streets/CitySurfaceBuilder.SewerFittings.cs`) into the chunk's own mesh, so all of it collides, each piece by the
chunk its middle is in.

**Lit** (`View/Lighting/SewerLampDirector.cs`): a burning lamp is told to `SewerLampSites`. Every one within 150 m of the eye is drawn,
a bright lens and a soft glow round it (quads turned to the eye, one small mesh a frame), so a row of lamps is seen far down a tunnel;
the nearest eight cast real light (a point light, 20 m, no shadows), lent to them as the street lights are. A failing lamp flickers
(one in seven). Warm bulbs in the brick and stone, cold tubes in the concrete.

**A light of the sewers' own** (`CityLightLayers.MarkSewer`, rendering layer "Sewer Lamps"): it casts no shadows and the street is a
few metres over it, so it lights only what is under the ground: the tunnels' own surfaces, the water, and a body as an eye that is
itself under the ground sees it. `LightMarksPlayTests` renders a tunnel's wall, a street's, a room's and a body under it.

**On the water** (`CityXWater.shader`): under the ground each lamp lies on the water as a streak the ripples break up.

Tests: `SewerFittingsTests` (the same fittings whenever the plan is made; everything inside its tunnel and over a head; only a
powered quarter's lamps burn; a burning lamp is built on its wall and told to the director); `SewerMeshTests`' "every face looks into
the tunnel" now reads the tunnel's shell alone. Pictures: `SewerLookCapture` (`sewer-look-*.png`): each style by its own lamps, a room, a
body as the game's camera has it, and a quarter without power.

Not yet: lamps in the dark quarters' camps; shadows from a lamp (railings would throw good ones; a cost to measure); haze in a lamp's
light; valve wheels, fuse boxes, barrels, rubble; pipes carried on across a room; niches and doors.

### The old works: halls, old tunnels and the ways down (2026-12-09)

The second depth of the plan above, built the same night the owner said "go ahead" to it. **Every number and shape here is mine.**

**The plan** (`World/Sewers/SewerPlan.Deep.cs`, pure, laid with the rest of the sewers' plan):

- **A hall** (`SewerHall`) in three quarters of the quarters (`HallShare`) that have a junction room with floor for a hole. Round, a
  cistern: 15 to 21 m to its wall, 9 to 12 m high, its floor level and 25 m under the lowest ground over it (`DeepDepth`), so its
  ceiling is 5 m or more under the drains' beds. A basin of water in its middle (40% of its radius, 1.5 m deep, its water 0.4 m under
  the floor), a ring of pillars round the basin, and the dry floor between the pillars and the wall: 8 to 11 m wide all the way
  round, the ground a camp or a market stands on.
- **The way down** (`SewerRoom.Drop`, a `SewerShaft`): the hall hangs under the quarter's junction room nearest its middle, placed so
  that a hole in that room's floor comes down midway across the hall's dry floor. The hole is 2 m from the room's middle, on the
  side furthest from the tunnels' mouths; a ladder runs from the hall's floor up the neck to the room's (16 m and more). A room that
  is flooded has none.
- **Old tunnels** (`SewerTube.Old`): straight from a hall's wall to the wall of the hall in the quarter east and in the quarter
  north, wherever both have one. Trunk size, brick or stone (the old works are older than the concrete), their walkways dry and
  water only in the channel, their floors from one hall's to the other's (and down under a dip in the ground). They pay no heed to
  the streets. Two tunnels leave a hall no nearer than 40 degrees of each other (`Wants`); a hall may have none, and is then
  reached only by its way down.
- **Its wall** is a ring of flat sides (`Plate`), as a junction room's is: one square across each tunnel that leaves it, the rest
  22.5 degrees or less each. **Half the whole sides have a door** (`Door`): a shut iron door with a yellow frame, standing back in
  the wall. These are the places a room is built behind, later (the owner: "the rooms we can add later").
- **Its lamps** burn if its quarter has power (`PoweredAt`): one on the outside of every second pillar.
- **Water runs to the way down**: the room over a hall is dry (its water goes down the hole), the channels of the tunnels into it
  are full to the brim, and their current runs toward it whatever their slope (`SewerTube.DrainsTo`). No falling water is drawn in
  the neck yet.

**Built** (`View/Streets/CitySurfaceBuilder.SewerHalls.cs`): the hall into the chunk its middle is in; the old tunnels piece by
piece with the drains' own code, fittings and all (ribs, pipes, lamps on a cable); the neck, its collar under the hall's ceiling and
the ladder; in the room above, the hole and a yellow ring round it. `SewerWaterMesh` draws the basin and the old tunnels' channels.
`Ladders.TryNearest` finds the ladder, `SewerPlan.TryWaterAt` and `DarknessAt` know the old works (a point in a hall is under the
hall's water or none, never the drain's that passes overhead).

**Two things found by rendering it**, both true of the drains as well:

- The **sun's lens flare** is drawn on the screen where the sun would be, and shone on a hall's ceiling as a pale disc. It goes out
  under the ground now (`DayNightCycle.FadeTheSunsFlare`).
- **A lamp's real light has no shadow**, so the drains' lamps over a hall took its few lights. The director lights and draws only
  the lamps of the level the eye is on (`SewerLampDirector.KeepToTheEyesLevel`, by `SewerPlan.InTheOldWorksAt`).

**Not built, not checked:**

- Nothing has been walked by hand: the long ladder, dropping down the hole (a fall of 16 m and more: whatever a fall that far does
  to a body today), the camera in a hall.
- The other two ways down of the plan (a stairwell, a fallen floor); only the ladder exists.
- Rooms behind the doors; halls that are flooded or fallen in; anything living down there; gates between holders' quarters.
- Nothing appears down there (the mob spawner knows the streets and the buildings only).
- The game's own city (`CityScale.Default`) was not rendered, only the classic one the tests use; the plan is the same code.

Tests: `SewerOldWorksTests` (EditMode: the same halls whenever the plan is made, each far under the drains with its way down on its
dry floor, old tunnels from wall to wall under the drains, the water, the ladder found, the hall built with the hole over it, the
sun's flare), `SewerLampLevelPlayTests`. Pictures: `SewerLookCapture.RenderTheOldWorks` (Explicit, `-Graphics`) writes
`Logs/CityShots/sewer-hall-*.png`, `sewer-way-down-from-the-room.png`, `sewer-old-tunnel.png`.

### 2026-11-30: no channels in the game's city, so no mouths

The game's city lost its dry channels (owner: "no rivers yet", "leave the water in the sewer"; `docs/BUILDING_TYPES.md`, the map remade),
and with them its bridges and the walk-in mouths under them (`SewerOutfall`). The tunnels' own water is as it was. The ways in are the
open manholes until mouths are given a new place: a gated arch in a wall, planned with the alleys (`docs/OPEN_SPACE.md`, section 10). The
classic city the tests run on keeps its channels, so the mouths' code and tests still run.
