# Handoff (2026-11-30)

The owner is moving the work to another model. CLAUDE.md, `docs/CODE_STYLE.md` and the memory folder hold the standing rules; this page
is where things stand today.

## State of the repo

- Branch `main`, nothing pushed since the owner last asked. Last commits: `4ae340d4` hoodie, `a2f76bb3` coat front clears a raised knee
  (green parka, bo staff), `c74f1374` jetpack 1.1x with re-fitted straps.
- The playtest zip `CityX/Builds/CityX-playtest-2026-11-28.zip` was rebuilt after all three.
- Uncommitted on purpose: about 56 asset files Unity re-saved with no real change (glass shards, hobo and NPC prefabs, `PlayerHud.prefab`,
  ...) and a leftover `InitTestScene*.unity` from an interrupted test run. Not work; leave them out of commits.
- Known failing test, not from recent work: `SteadyFrameTime` flags `LoadAndSelectBench.cs` (committed 2026-11-26, sets
  `captureFramerate = 0`). Full PlayMode now needs `-TimeoutMinutes 75`.

## Working on now: building types, districts, the train

1. **Building types** (`docs/BUILDING_TYPES.md`). Decided 2026-11-30: every type on the list can occur; rooms mostly left as they were with
   some ransacked; types spread by **districts**, and the city stays a megacity everywhere (living areas are big buildings, never suburbs).
   My district proposal is in that doc (a use layer over the existing size zones, measured shares included). **Waiting on the owner's three
   answers**: the district list, the low Outskirts, raising the Residential height.
2. **The train** (`docs/LAYERED_CITY_PLAN.md` L4, photos in `docs/research/railway_2026_11_30/`). The owner wants it, going through
   buildings like Chongqing's Liziba. Proposed order: districts, then the line and stations (with the through-building station), then
   trains on a world-clock timetable, then building variants and furniture. **Open**: monorail beam as in the photos or a walkable metro
   deck; the order.
3. After that: variants of each building type, then the furniture each spawns (`docs/LOOT_AND_BUILDING_LEVELS.md` 4.2, the kit), then
   loot, claimable rooms, trading and quests (the owner's 2026-11-27 list).

Both the districts and the line change city generation: reroll `CitySeed.Default` once for both, rebuild the scenes.

## Smaller things left open

- Hoodie (`docs/HOODIE.md`): no hood-up yet; a fold under the arm when the arms are raised high.
- Item icons: 32 px or finer, asked 2026-11-28, no answer yet.
- Bat swings, step 3: waits for clips recorded by the owner.
