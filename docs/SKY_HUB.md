# The sky hub

Owner, 2026-11-02: "lets make the hub. start with a giant circular sky island as high as the clouds. with a giant spiral staircase leading up to it
that is the size of the circumference of the round island and spirals around as it leads between the island and floor."

**Owner, 2026-11-30: "remove the giant staircase from the hub for now just have the floating island in the sky you teleport to at the end of
tutorial."** The stair, its landing on the ground and everything that made room for them are gone; the island floats alone. The stair as it
was built (30 m wide, 1.5 turns, 6667 steps, its landing on a lot near the spawn, the buildings under it left out of the plan) is in the
history up to commit `8109ad5d`, for the day it comes back.

What the hub is for, and the guards, the safe zone and the rest still to come: `GAME_DESIGN.md`, "The sky hub". This is the shape only: nothing
on the island yet, no safe zone, no guards.

## The numbers (`World/Plan/SkyHubPlan`)

| | |
|---|---|
| Island | round, 600 m across (`IslandRadius` 300), its top 1500 m over the ground at the spawn: `CloudLayer.HeightMetres`, where the game's clouds are (a test holds them together) |
| Wall | waist high (1.3 m on a 2.6 m body) all the way round the island's edge. A body can jump it: nothing stops that |
| Rock | 380 m deep under the top: a 22 m cliff at the edge, then tapering to a rough point |

## Where it floats

A pure function of the world seed (`SkyHubPlan.Find`, run from `PlanWorld`), so every machine puts it in the same place and nothing is sent.
Its middle is straight out from Old Guy's house through the spawn, 355 m from the spawn: the island's edge is 15 m (`ClearOfTheFall`) past
the furthest the new character's fall can land (`LandingReach`, 40 m, the intro's own), and no corner of the house's land is under it, so the
fall from the sky never meets it. Nothing of the city is moved for it: no building is left out, no footbridge is refused.

## How you get there

The tutorial's ending (`UI/Story/TutorialDirector.Ending`): the screen fades to black and the player stands in the middle of the island
(`TryHubSpot`). There is no other way up but flying.

## How it is built (`View/Buildings/SkyHubBuilder`, `SkyHubSite`)

`CityStreamer.Rebuild` stands it (`SkyHubSite.PlaceOn`) when the world is made, built whole and kept, as Old Guy's house is: not streamed by
chunk. Two pieces, about 3,300 triangles: the top (a green middle, a 14 m stone walk round it, the wall) and the rock. Both collide, the rock
too, for whoever flies into it. The site's transform is at the middle of the island's top.

The rock's rings stay level, craggy only in how far out each point stands, and each face looks the way its corners run: with uneven heights,
or a guess at each face's way, rings folded and faces turned away, and the sky showed through (seen in the first renders).

## Seen in the renders

`SkyHubCapture` (`Logs/CityShots/skyhub-*.png`). At this height the game's distance haze reaches the island: from the street its underside
is a pale disc, and the rock's shape is mostly lost until you are up there. From the island the city below goes into haze the same way.

## Tests

`SkyHubPlanTests` (cloud height; the spawn, the fall's landing and the house out from under the island; nothing of the city moved for it;
every machine the same), `SkyHubPlayTests` (a body set down in the middle stands on it, the wall keeps a walking body on, the rock's faces
look outward, both pieces collide and there is no stair), `TutorialEndingPlayTests` (the ending sets the player down on it).
