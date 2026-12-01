# Handoff (2026-11-30)

The owner is moving the work to another model. CLAUDE.md, `docs/CODE_STYLE.md` and the memory folder hold the standing rules; this page
is where things stand today.

## State of the repo

- Branch `main`, nothing pushed since the owner last asked. 2026-11-30: hoodie, coat fix, jetpack 1.1x, then the map remade (a
  continuous megacity, districts, building types, seed 50401637, the hub without its stair: `docs/BUILDING_TYPES.md`, `docs/SKY_HUB.md`).
- The playtest zip `CityX/Builds/CityX-playtest-2026-11-28.zip` was rebuilt after all three.
- Uncommitted on purpose: about 56 asset files Unity re-saved with no real change (glass shards, hobo and NPC prefabs, `PlayerHud.prefab`,
  ...) and a leftover `InitTestScene*.unity` from an interrupted test run. Not work; leave them out of commits.
- Known failing test, not from recent work: `SteadyFrameTime` flags `LoadAndSelectBench.cs` (committed 2026-11-26, sets
  `captureFramerate = 0`). Full PlayMode now needs `-TimeoutMinutes 75`.

## Working on now: building types, districts, the train

1. **The map is remade** (step 1, built): `docs/BUILDING_TYPES.md` has what was built, the chain from type to floors to rooms (a draft
   the owner has not edited), and the plans for the lifts and stairwells.
2. **Next, step 2: alleys, courts, plazas and walkways** (`docs/OPEN_SPACE.md` section 10; the owner: "we need much more variation all
   around"), the sewer mouths as gated arches with them. Then step 3: apartments built fully, every storey entered, a stairwell and a
   lift in the core. The monorail after that (`docs/LAYERED_CITY_PLAN.md`: decided and proposed, with the Chongqing research).
3. After that: variants of each building type, then the furniture each spawns (`docs/LOOT_AND_BUILDING_LEVELS.md` 4.2, the kit), then
   loot, claimable rooms, trading and quests (the owner's 2026-11-27 list).

Both the districts and the line change city generation: reroll `CitySeed.Default` once for both, rebuild the scenes.

## Smaller things left open

- Hoodie (`docs/HOODIE.md`): no hood-up yet; a fold under the arm when the arms are raised high.
- Item icons: 32 px or finer, asked 2026-11-28, no answer yet.
- Bat swings, step 3: waits for clips recorded by the owner.
